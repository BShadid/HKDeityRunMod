using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Blade's two favors (swapped round in 0.8.5).
    ///
    /// Left (parry stacks): each parry (nails clashing) makes nail attacks BladeParrySpeed faster
    /// (3%), up to BladeParryMaxStacks (10, so +30%). Taking damage keeps them; healing with Focus or
    /// resting at a bench clears them. They live in memory only, so quitting clears them too. The
    /// bonus adds to Quick Slash's (about +64% attack rate), it doesn't multiply it, and the swing's
    /// animation speeds up with it.
    ///
    /// Right (Deep Cut): while soul is full (the reserve vessels too), each nail hit that lands on
    /// an enemy that bleeds cuts that enemy (0.9.151: its own meter of 100, not the Knight's), more
    /// for a harder hit, draining faster the deeper it is. The deeper its wounds, the harder the
    /// nail hits that enemy, up to 60% of the nail's damage (0.9.158). See DeepCutWounds.
    ///
    /// Numbers are in the global settings (Blade…), so they can be tuned without a new build.
    /// </summary>
    internal static class BladeFavors
    {
        public static int Stacks { get; private set; }
        public static float Blood { get; private set; }

        private static float lastParry = -10f;
        private static float lastFocusSeen = -10f;
        private static int lastHealth = -1;
        private static bool loggedHeal;
        private static PlayMakerFSM spellControl;
        private static readonly Dictionary<string, string> effectByEnemy = new Dictionary<string, string>();
        private static readonly HashSet<string> noCut = new HashSet<string>();
        private static string Clean(string name)
        {
            int i = name.IndexOf(" (");
            return i > 0 ? name.Substring(0, i) : name;
        }

        // The hero's base attack timings, recorded the first time the hero is seen.
        private static HeroController timedHero;
        private static float baseCooldown, baseCooldownQuick, baseDuration, baseDurationQuick;
        private static float appliedBonus = -1f;

        private static bool InRun => BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight;
        private static bool IsBlade => InRun && BlessingRules.Current?.Id == "Blade";
        public static bool ParryActive => IsBlade && BlessingRules.LeftFavor;
        public static bool BloodActive => IsBlade && (BorrowedLightMod.LS.RightFavor || BorrowedLightMod.GS.TestRightFavor);

        /// <summary>The attack-speed bonus the parry stacks give right now (0.03 a stack, up to 0.30).</summary>
        public static float SpeedBonus => !ParryActive ? 0f : Stacks * Mathf.Max(0f, BorrowedLightMod.GS.BladeParrySpeed);

        /// <summary>The nail damage the blood meter adds right now: +1 per ninth of the meter, +9 when full.</summary>
        public static int BloodDamage
        {
            get
            {
                // The wounds are each enemy's own from 0.9.151 (DeepCutWounds): no bonus that goes everywhere.
                return 0;
            }
        }

        public static void Hook()
        {
            On.HeroController.NailParry += OnNailParry;
            On.HealthManager.Hit += OnHit;
            ModHooks.HeroUpdateHook += OnHeroUpdate;
            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value && Stacks > 0) Clear("rested at a bench");
                return value;
            };
            BladeHud.Install();
            BladeFeats.Hook();
            DeepCutWounds.Install();
        }

        // ---- Parry stacks ----

        private static void OnNailParry(On.HeroController.orig_NailParry orig, HeroController self)
        {
            orig(self);
            if (!ParryActive) return;
            if (Time.time - lastParry < 0.25f) return;   // one clash can report more than once
            lastParry = Time.time;
            int max = Mathf.Max(0, BorrowedLightMod.GS.BladeParryMaxStacks);
            if (Stacks >= max) return;
            Stacks++;
            BorrowedLightMod.Instance.Log($"Blade: parry, {Stacks} of {max} stacks (+{SpeedBonus * 100:0}% attack speed)");
        }

        private static void Clear(string why)
        {
            BorrowedLightMod.Instance.Log($"Blade: {Stacks} parry stacks cleared ({why})");
            Stacks = 0;
        }

        // ---- Hits: blood and its damage ----

        private static void OnHit(On.HealthManager.orig_Hit orig, HealthManager self, HitInstance hit)
        {
            bool nail = hit.AttackType == AttackTypes.Nail;
            if (!nail || !IsBlade)
            {
                orig(self, hit);
                return;
            }

            int hpBefore = self.hp;
            // What the hit was worth, not what the enemy had left: a killing blow on a nearly dead
            // enemy still counts in full, so more damage never means less blood. Measured before the
            // blood's own bonus is added, so a full meter doesn't refill itself faster.
            float dealt = hit.DamageDealt * (hit.Multiplier > 0f ? hit.Multiplier : 1f);

            int woundDamage = BloodActive ? DeepCutWounds.DamageFor(self) : 0;   // this enemy's own wounds (0.9.151)
            if (woundDamage > 0) hit.DamageDealt += woundDamage;
            orig(self, hit);

            if (!BloodActive || self.hp >= hpBefore) return;   // blocked, parried or invincible: no cut
            DeepCutWounds.Thud(woundDamage);   // the wounds made this hit heavier: it sounds it (0.9.157)
            // Why a hit didn't cut, once a foe and reason (0.9.154: marks showed on some foes, not others).
            // 0.9.155: any hit cuts, whatever the soul (the full-soul rule, left from the old meter, is gone).
            string why = !Bleeds(self) ? "it doesn't bleed" : null;
            if (why != null)
            {
                if (noCut.Count < 200 && noCut.Add($"{Clean(self.name)}|{why}"))
                    BorrowedLightMod.Instance.Log($"Deep Cut: no cut on {Clean(self.name)}: {why}");
                return;
            }
            DeepCutWounds.Add(self, BloodFor(dealt));
        }

        /// <summary>
        /// Blood for one hit: BladeWoundPerHit for a hit worth the Knight's own nail damage, more for
        /// a harder one (Fury, Strength, nail arts) in proportion. Measured against the
        /// nail's own damage, so a nail upgrade by itself doesn't change it.
        /// </summary>
        private static float BloodFor(float dealt)
        {
            int nail = Mathf.Max(1, PlayerData.instance != null ? PlayerData.instance.nailDamage : 5);
            return BorrowedLightMod.GS.BladeWoundPerHit * Mathf.Max(0.5f, dealt / nail);
        }

        /// <summary>
        /// Enemies that splatter when hit. The game gives each enemy a hit-effect component:
        /// InfectedEnemyEffects on husks, sentries and flies (0.8.2's log), and EnemyHitEffects…
        /// kinds on others. The infected and uninfected kinds splatter; armoured ones (sparks),
        /// shades and ghosts don't. 0.8.1 looked for the wrong name and 0.8.2 for an interface the
        /// components didn't report, so now it's the class names themselves, on the enemy or
        /// under it. Each enemy's is logged once.
        /// </summary>
        private static bool Bleeds(HealthManager enemy)
        {
            string name = enemy.gameObject.name;
            if (!effectByEnemy.TryGetValue(name, out string effect))
            {
                effect = enemy.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(c => c != null)
                    .Select(c => c.GetType().Name)
                    .FirstOrDefault(n => n == "InfectedEnemyEffects" || n.StartsWith("EnemyHitEffects")) ?? "none";
                effectByEnemy[name] = effect;
                if (effect == "none")
                    BorrowedLightMod.Instance.Log($"Blade: {name} has no hit effect; its components: " +
                        string.Join(", ", enemy.GetComponents<MonoBehaviour>().Where(c => c != null).Select(c => c.GetType().Name).Distinct()));
                else
                    BorrowedLightMod.Instance.Log($"Blade: {name}'s hit effect is {effect}: {(IsBleeding(effect) ? "bleeds" : "doesn't bleed")}");
            }
            return IsBleeding(effect);
        }

        private static bool IsBleeding(string effect)
        {
            if (effect == "none") return false;
            string e = effect.ToLower();
            if (e.Contains("armour") || e.Contains("armor") || e.Contains("shade") || e.Contains("ghost") || e.Contains("dream")) return false;
            return e.Contains("infected");   // InfectedEnemyEffects, EnemyHitEffectsInfected, EnemyHitEffectsUninfected
        }

        // ---- Every frame: Focus, drain, attack speed ----

        private static void OnHeroUpdate()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            if (!IsBlade)
            {
                // Another save loaded: put the attack timings back if this mod changed them.
                if (appliedBonus > 0f) ApplyAttackSpeed(hero);
                Stacks = 0;
                Blood = 0f;
                return;
            }
            WatchFocus(hero);
            MeasureSwings(hero);

            if (Blood > 0f)
                Blood = BloodActive ? Mathf.Max(0f, Blood - BorrowedLightMod.GS.BladeWoundDrain * Time.deltaTime) : 0f;
            ApplyAttackSpeed(hero);
        }

        /// <summary>
        /// Healing with Focus clears the stacks: health going up while the hero's Spell Control is (or
        /// was just) in one of its Focus states. Other healing (Hiveblood, say) doesn't.
        /// </summary>
        private static void WatchFocus(HeroController hero)
        {
            int health = PlayerData.instance.health;
            if (spellControl == null || spellControl.gameObject != hero.gameObject)
                spellControl = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spell Control");
            string state = spellControl != null ? spellControl.ActiveStateName : "";
            if (state.Contains("Focus")) lastFocusSeen = Time.time;

            if (lastHealth >= 0 && health > lastHealth)
            {
                bool focusing = Time.time - lastFocusSeen < 0.5f;
                if (!loggedHeal || (focusing && Stacks > 0))
                {
                    loggedHeal = true;
                    BorrowedLightMod.Instance.Log($"Blade: healed {lastHealth} -> {health} in Spell Control state \"{state}\" ({(focusing ? "Focus" : "not Focus")})");
                }
                if (focusing && Stacks > 0) Clear("healed with Focus");
            }
            lastHealth = health;
        }

        private static void ApplyAttackSpeed(HeroController hero)
        {
            if (timedHero != hero)
            {
                timedHero = hero;
                baseCooldown = hero.ATTACK_COOLDOWN_TIME;
                baseCooldownQuick = hero.ATTACK_COOLDOWN_TIME_CH;
                baseDuration = hero.ATTACK_DURATION;
                baseDurationQuick = hero.ATTACK_DURATION_CH;
                appliedBonus = -1f;
                BorrowedLightMod.Instance.Log($"Blade: base attack cooldown {baseCooldown:0.###} (Quick Slash {baseCooldownQuick:0.###}), duration {baseDuration:0.###} ({baseDurationQuick:0.###})");
            }

            float bonus = SpeedBonus;
            if (Mathf.Approximately(bonus, appliedBonus)) return;
            appliedBonus = bonus;

            // Attack rate is 1 / cooldown. Quick Slash's own bonus is the rate it adds; the blood
            // bonus is added to it rather than multiplied by it.
            float quick = baseCooldownQuick > 0f ? baseCooldown / baseCooldownQuick - 1f : 0f;
            hero.ATTACK_COOLDOWN_TIME = baseCooldown / (1f + bonus);
            hero.ATTACK_COOLDOWN_TIME_CH = baseCooldown / (1f + quick + bonus);
            hero.ATTACK_DURATION = baseDuration / (1f + bonus);
            hero.ATTACK_DURATION_CH = baseDurationQuick * (1f + quick) / (1f + quick + bonus);
            ScaleSlashAnimations(hero, 1f + bonus);
            if (ParryActive && !loggedSpeeds.Contains(bonus))
            {
                loggedSpeeds.Add(bonus);
                BorrowedLightMod.Instance.Log($"Blade: attack speed +{bonus * 100:0}% (cooldown {hero.ATTACK_COOLDOWN_TIME:0.###}, with Quick Slash {hero.ATTACK_COOLDOWN_TIME_CH:0.###}; swing {hero.ATTACK_DURATION:0.###})");
            }
        }

        private static readonly HashSet<float> loggedSpeeds = new HashSet<float>();

        // ---- The swing's own animation ----

        // A faster cooldown alone cut each swing's animation short and started the next one over it
        // (0.8.3: "+15% felt slower"). The Knight's swing and the slash effect play faster too.
        private static readonly string[] KnightSwings = { "Slash", "SlashAlt", "UpSlash", "DownSlash" };
        private static readonly Dictionary<tk2dSpriteAnimationClip, float> baseFps = new Dictionary<tk2dSpriteAnimationClip, float>();
        private static System.Reflection.FieldInfo slashAnimName;
        private static bool loggedClips;

        internal static void ScaleSlashAnimations(HeroController hero, float factor)
        {
            try
            {
                var clips = new List<tk2dSpriteAnimationClip>();
                tk2dSpriteAnimator knight = hero.GetComponent<tk2dSpriteAnimator>();
                if (knight != null)
                    foreach (string name in KnightSwings)
                    {
                        tk2dSpriteAnimationClip c = knight.GetClipByName(name);
                        if (c != null) clips.Add(c);
                    }
                if (slashAnimName == null) slashAnimName = typeof(NailSlash).GetField("animName", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                foreach (NailSlash slash in hero.GetComponentsInChildren<NailSlash>(true))
                {
                    tk2dSpriteAnimator a = slash.GetComponent<tk2dSpriteAnimator>();
                    string name = slashAnimName?.GetValue(slash) as string;
                    tk2dSpriteAnimationClip c = a != null && name != null ? a.GetClipByName(name) : null;
                    if (c != null && !clips.Contains(c)) clips.Add(c);
                }
                foreach (tk2dSpriteAnimationClip c in clips)
                {
                    if (!baseFps.ContainsKey(c)) baseFps[c] = c.fps;
                    c.fps = baseFps[c] * factor;
                }
                if (!loggedClips)
                {
                    loggedClips = true;
                    BorrowedLightMod.Instance.Log($"Nail: swing animations kept in step with the speed (Blade or Copper Nail): {string.Join(", ", clips.Select(c => $"{c.name} {baseFps[c]:0.#} fps"))}");
                }
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade: couldn't speed up the swing animations: {e.Message}");
            }
        }

        // ---- Measuring the swings, to check the speed in play ----

        private static bool wasAttacking;
        private static float lastSwing = -10f;
        private static readonly Dictionary<float, List<float>> swingGaps = new Dictionary<float, List<float>>();

        /// <summary>
        /// The time between swings started back to back (under a second apart, so mashing attack),
        /// logged every 10 at each speed with what the cooldown says it should be.
        /// </summary>
        private static void MeasureSwings(HeroController hero)
        {
            bool attacking = hero.cState.attacking;
            if (attacking && !wasAttacking)
            {
                float gap = Time.time - lastSwing;
                lastSwing = Time.time;
                if (gap < 1f && ParryActive)
                {
                    float bonus = SpeedBonus;
                    if (!swingGaps.TryGetValue(bonus, out var gaps)) swingGaps[bonus] = gaps = new List<float>();
                    gaps.Add(gap);
                    if (gaps.Count >= 10)
                    {
                        bool quick = PlayerData.instance.GetBool("equippedCharm_32");
                        float expected = quick ? hero.ATTACK_COOLDOWN_TIME_CH : hero.ATTACK_COOLDOWN_TIME;
                        BorrowedLightMod.Instance.Log($"Blade: 10 swings at +{bonus * 100:0}%{(quick ? " with Quick Slash" : "")}: {gaps.Average():0.000}s apart on average, fastest {gaps.Min():0.000}s (cooldown {expected:0.000}s, base {(quick ? baseCooldownQuick : baseCooldown):0.000}s)");
                        gaps.Clear();
                    }
                }
            }
            wasAttacking = attacking;
        }
    }

    /// <summary>
    /// The Blade's counter, at the left of the screen under the masks: the Knight's nail standing
    /// upright, with the parry stacks' attack speed beside it ("+12% speed") in a colour that heats
    /// up as the stacks grow. Shown only while there are stacks. (The damage number went in 0.9.183,
    /// nothing adds to the nail's damage now; the blood glass in 0.9.151, the wounds sit over the
    /// enemies instead.)
    /// </summary>
    internal sealed class BladeHud : MonoBehaviour
    {
        private static BladeHud instance;
        private CanvasGroup group;

        private RectTransform parryBlock;
        private Text speedLine;
        private Image nailIcon;
        private int shownStacks = -1;
        private const float NailHeight = 84f;
        private float pulse;

        // Hotter as the stacks grow: white, through gold and orange, to red at the top.
        private static readonly Color[] StackColors =
        {
            Color.white,
            new Color(1f, 1f, 1f), new Color(1f, 0.94f, 0.75f), new Color(1f, 0.85f, 0.45f),
            new Color(1f, 0.68f, 0.28f), new Color(1f, 0.48f, 0.18f), new Color(1f, 0.25f, 0.12f),
        };

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Blade HUD holder");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BladeHud>();
        }

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Blade HUD", 50, out group);
            float left = BorrowedLightMod.GS.BladeHudLeft, top = BorrowedLightMod.GS.BladeHudTop;

            // Parry: the nail standing upright, and beside it the speed bonus.
            parryBlock = new GameObject("Parry", typeof(RectTransform)).GetComponent<RectTransform>();
            parryBlock.SetParent(canvas.transform, false);
            parryBlock.anchorMin = parryBlock.anchorMax = new Vector2(0f, 1f);
            parryBlock.pivot = new Vector2(0f, 1f);
            parryBlock.anchoredPosition = new Vector2(left, top);
            parryBlock.sizeDelta = new Vector2(260f, NailHeight);
            var nail = new GameObject("Nail", typeof(RectTransform), typeof(Image));
            nail.transform.SetParent(parryBlock, false);
            var nrt = nail.GetComponent<RectTransform>();
            nrt.anchorMin = nrt.anchorMax = new Vector2(0f, 1f);
            nrt.pivot = new Vector2(0f, 1f);
            nrt.anchoredPosition = Vector2.zero;
            nrt.sizeDelta = new Vector2(NailHeight * 0.3f, NailHeight);   // the inventory's nail is about 1:3.8, upright
            nailIcon = nail.GetComponent<Image>();
            nailIcon.preserveAspect = true;
            // The sprite's own mesh, not its rectangle: the rectangle picked up a sliver of the
            // neighbouring picture in the atlas at the nail's top right (0.8.3).
            nailIcon.useSpriteMesh = true;
            Sprite sprite = NailSprite();
            nailIcon.sprite = sprite;
            nailIcon.enabled = sprite != null;
            speedLine = Hud.Label(parryBlock, "Speed", new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(NailHeight * 0.3f + 12f, -NailHeight * 0.45f), 30, TextAnchor.MiddleLeft);
        }

        /// <summary>
        /// The nail as the inventory draws it, at the Knight's current upgrade. Found by the
        /// inventory's own nail component (its sprites, one per level); logged, so a miss shows up.
        /// </summary>
        private static Sprite NailSprite()
        {
            try
            {
                System.Type t = typeof(HeroController).Assembly.GetType("InvNailSprite");
                Object holder = t != null ? Resources.FindObjectsOfTypeAll(t).FirstOrDefault() : null;
                if (holder != null)
                {
                    var sprites = t.GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                        .Where(f => f.FieldType == typeof(Sprite))
                        .OrderBy(f => f.Name)
                        .Select(f => (Sprite)f.GetValue(holder))
                        .Where(sp => sp != null).ToList();
                    if (sprites.Count > 0)
                    {
                        int level = Mathf.Clamp(PlayerData.instance != null ? PlayerData.instance.nailSmithUpgrades : 0, 0, sprites.Count - 1);
                        Sprite sp = sprites[level];
                        BorrowedLightMod.Instance.Log($"Blade HUD: nail icon {sp.name} ({sp.rect.width:0}x{sp.rect.height:0}), level {level} of {sprites.Count}");
                        return sp;
                    }
                }
                Sprite any = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name.ToLower().Contains("nail") && s.name.ToLower().Contains("inv"));
                BorrowedLightMod.Instance.Log(any != null
                    ? $"Blade HUD: no inventory nail component; using sprite {any.name}"
                    : "Blade HUD: no nail sprite found; the parry count shows without it");
                return any;
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Blade HUD: nail sprite lookup failed: {e.Message}");
                return null;
            }
        }

        private void Update()
        {
            // Built on first need, once the game's fonts and inventory are loaded.
            if (group == null)
            {
                if (!BladeFavors.ParryActive) return;   // the HUD is the parry speed now
                if (!Hud.Playing()) return;
                Build();
            }
            int stacks = BladeFavors.ParryActive ? BladeFavors.Stacks : 0;
            group.alpha = Hud.Visibility(group.alpha, stacks > 0);   // 0.9.183: shown with the parry speed bonus only
            if (group.alpha == 0f) return;

            UpdateNail(stacks);
        }

        /// <summary>The nail and the parry speed beside it.</summary>
        private void UpdateNail(int stacks)
        {
            int maxStacks = Mathf.Max(1, BorrowedLightMod.GS.BladeParryMaxStacks);

            if (stacks != shownStacks)
            {
                if (stacks > shownStacks && shownStacks > 0) pulse = 1f;   // a step up: a quick swell
                shownStacks = stacks;
                Color s = StackColors[Mathf.Clamp(Mathf.CeilToInt(6f * stacks / maxStacks), 1, 6)];
                speedLine.text = stacks > 0 ? $"+{BladeFavors.SpeedBonus * 100:0}% speed" : "";
                speedLine.color = Color.Lerp(s, Color.white, 0.3f);
                nailIcon.color = Color.Lerp(Color.white, s, 0.6f);
            }
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 4f);
            // At full stacks it keeps a slow glow.
            bool full = stacks >= maxStacks;
            float breathe = full ? 0.04f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
            parryBlock.localScale = Vector3.one * (1f + 0.25f * pulse + breathe);
        }
    }
}

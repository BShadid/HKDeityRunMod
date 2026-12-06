using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;
using UnityEngine.UI;

namespace DeityRun.Blessings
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
    /// Right (blood meter): while soul is full (the reserve vessels too), each nail hit that lands on
    /// an enemy that bleeds adds blood to a meter of 100, more for a harder hit, which drains
    /// BladeBloodDrain a second. The fuller the meter, the harder the nail hits: +1 for each ninth
    /// of the meter, +BladeBloodMaxDamage (9) when full.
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

        // The hero's base attack timings, recorded the first time the hero is seen.
        private static HeroController timedHero;
        private static float baseCooldown, baseCooldownQuick, baseDuration, baseDurationQuick;
        private static float appliedBonus = -1f;

        private static bool InRun => DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun;
        private static bool IsBlade => InRun && BlessingRules.Current?.Id == "Blade";
        public static bool ParryActive => IsBlade && BlessingRules.LeftFavor;
        public static bool BloodActive => IsBlade && (DeityRunMod.LS.RightFavor || DeityRunMod.GS.TestRightFavor);

        /// <summary>The attack-speed bonus the parry stacks give right now (0.03 a stack, up to 0.30).</summary>
        public static float SpeedBonus => !ParryActive ? 0f : Stacks * Mathf.Max(0f, DeityRunMod.GS.BladeParrySpeed);

        /// <summary>The nail damage the blood meter adds right now: +1 per ninth of the meter, +9 when full.</summary>
        public static int BloodDamage
        {
            get
            {
                if (!BloodActive) return 0;
                int max = Mathf.Max(0, DeityRunMod.GS.BladeBloodMaxDamage);
                return Mathf.Clamp(Mathf.FloorToInt(Blood / 100f * max + 0.0001f), 0, max);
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
        }

        // ---- Parry stacks ----

        private static void OnNailParry(On.HeroController.orig_NailParry orig, HeroController self)
        {
            orig(self);
            if (!ParryActive) return;
            if (Time.time - lastParry < 0.25f) return;   // one clash can report more than once
            lastParry = Time.time;
            int max = Mathf.Max(0, DeityRunMod.GS.BladeParryMaxStacks);
            if (Stacks >= max) return;
            Stacks++;
            DeityRunMod.Instance.Log($"Blade: parry, {Stacks} of {max} stacks (+{SpeedBonus * 100:0}% attack speed)");
        }

        private static void Clear(string why)
        {
            DeityRunMod.Instance.Log($"Blade: {Stacks} parry stacks cleared ({why})");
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

            bool soulFull = SoulFull();
            int hpBefore = self.hp;
            // What the hit was worth, not what the enemy had left: a killing blow on a nearly dead
            // enemy still counts in full, so more damage never means less blood. Measured before the
            // blood's own bonus is added, so a full meter doesn't refill itself faster.
            float dealt = hit.DamageDealt * (hit.Multiplier > 0f ? hit.Multiplier : 1f);

            int bloodDamage = BloodDamage;
            if (bloodDamage > 0) hit.DamageDealt += bloodDamage;
            orig(self, hit);

            if (!BloodActive || !soulFull || self.hp >= hpBefore) return;   // blocked, parried or invincible: no blood
            if (!Bleeds(self)) return;
            Blood = Mathf.Min(100f, Blood + BloodFor(dealt));
        }

        /// <summary>
        /// Blood for one hit: BladeBloodPerHit for a hit worth the Knight's own nail damage, more for
        /// a harder one (Fury, Strength, nail arts) in proportion. Measured against the
        /// nail's own damage, so a nail upgrade by itself doesn't change it.
        /// </summary>
        private static float BloodFor(float dealt)
        {
            int nail = Mathf.Max(1, PlayerData.instance != null ? PlayerData.instance.nailDamage : 5);
            return DeityRunMod.GS.BladeBloodPerHit * Mathf.Max(0.5f, dealt / nail);
        }

        private static bool SoulFull()
        {
            PlayerData pd = PlayerData.instance;
            return pd != null && pd.MPCharge >= pd.maxMP && pd.MPReserve >= pd.MPReserveMax;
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
                    DeityRunMod.Instance.Log($"Blade: {name} has no hit effect; its components: " +
                        string.Join(", ", enemy.GetComponents<MonoBehaviour>().Where(c => c != null).Select(c => c.GetType().Name).Distinct()));
                else
                    DeityRunMod.Instance.Log($"Blade: {name}'s hit effect is {effect}: {(IsBleeding(effect) ? "bleeds" : "doesn't bleed")}");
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
                Blood = BloodActive ? Mathf.Max(0f, Blood - DeityRunMod.GS.BladeBloodDrain * Time.deltaTime) : 0f;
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
                    DeityRunMod.Instance.Log($"Blade: healed {lastHealth} -> {health} in Spell Control state \"{state}\" ({(focusing ? "Focus" : "not Focus")})");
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
                DeityRunMod.Instance.Log($"Blade: base attack cooldown {baseCooldown:0.###} (Quick Slash {baseCooldownQuick:0.###}), duration {baseDuration:0.###} ({baseDurationQuick:0.###})");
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
                DeityRunMod.Instance.Log($"Blade: attack speed +{bonus * 100:0}% (cooldown {hero.ATTACK_COOLDOWN_TIME:0.###}, with Quick Slash {hero.ATTACK_COOLDOWN_TIME_CH:0.###}; swing {hero.ATTACK_DURATION:0.###})");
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

        private static void ScaleSlashAnimations(HeroController hero, float factor)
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
                    DeityRunMod.Instance.Log($"Blade: swing animations kept in step with the speed: {string.Join(", ", clips.Select(c => $"{c.name} {baseFps[c]:0.#} fps"))}");
                }
            }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogWarn($"Blade: couldn't speed up the swing animations: {e.Message}");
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
                        DeityRunMod.Instance.Log($"Blade: 10 swings at +{bonus * 100:0}%{(quick ? " with Quick Slash" : "")}: {gaps.Average():0.000}s apart on average, fastest {gaps.Min():0.000}s (cooldown {expected:0.000}s, base {(quick ? baseCooldownQuick : baseCooldown):0.000}s)");
                        gaps.Clear();
                    }
                }
            }
            wasAttacking = attacking;
        }
    }

    /// <summary>
    /// The Blade's counters, down the left of the screen under the masks. The Knight's nail stands
    /// upright with its damage beside it, "9 + 4": the nail's own in white, the blood meter's bonus
    /// in a colour that heats up as it grows; under that, the parry stacks' attack speed, "+12%
    /// speed". Below them, the blood meter: a vertical glass that fills from the bottom, marked at
    /// each step of its damage bonus. Each part shows only while its favor is earned (the speed only
    /// with stacks).
    /// </summary>
    internal sealed class BladeHud : MonoBehaviour
    {
        private static BladeHud instance;
        private CanvasGroup group;

        private RectTransform parryBlock;
        private Text parryLine, speedLine;
        private Image nailIcon;
        private int shownBase = -1, shownBonus = -1, shownStacks = -1;
        private const float NailHeight = 84f;
        private float pulse;

        private RectTransform glass, fill, meniscus, lip, foot;
        private Image fillImage;

        private const float GlassWidth = 30f, GlassHeight = 190f;

        // Hotter as the bonus grows: white, through gold and orange, to red at the top.
        private static readonly Color[] StackColors =
        {
            Color.white,
            new Color(1f, 1f, 1f), new Color(1f, 0.94f, 0.75f), new Color(1f, 0.85f, 0.45f),
            new Color(1f, 0.68f, 0.28f), new Color(1f, 0.48f, 0.18f), new Color(1f, 0.25f, 0.12f),
        };

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("DeityRun Blade HUD holder");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BladeHud>();
        }

        private void Build()
        {
            GameObject canvas = Hud.Canvas("DeityRun Blade HUD", 50, out group);
            float left = DeityRunMod.GS.BladeHudLeft, top = DeityRunMod.GS.BladeHudTop;

            // Parry: the nail standing upright, and beside it "<nail damage> + <bonus>".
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
            parryLine = Hud.Label(parryBlock, "Damage", new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(NailHeight * 0.3f + 12f, -NailHeight * 0.38f), 36, TextAnchor.MiddleLeft);
            parryLine.supportRichText = true;
            speedLine = Hud.Label(parryBlock, "Speed", new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(NailHeight * 0.3f + 14f, -NailHeight * 0.8f), 22, TextAnchor.MiddleLeft);

            // Blood: a glass with a lip and a foot, marked at each step of its damage bonus.
            float gx = left + 8f, gy = top - NailHeight - 40f;
            lip = Hud.Rect(canvas.transform, "Lip", new Vector2(gx - 6f, gy + 4f), new Vector2(GlassWidth + 12f, 6f), new Color(0.85f, 0.85f, 0.9f, 0.75f));
            glass = Hud.Rect(canvas.transform, "Glass", new Vector2(gx, gy), new Vector2(GlassWidth, GlassHeight), new Color(0.75f, 0.78f, 0.85f, 0.55f));
            foot = Hud.Rect(canvas.transform, "Foot", new Vector2(gx - 8f, gy - GlassHeight), new Vector2(GlassWidth + 16f, 7f), new Color(0.85f, 0.85f, 0.9f, 0.75f));
            RectTransform inside = Hud.Rect(glass, "Inside", new Vector2(3f, -3f), new Vector2(GlassWidth - 6f, GlassHeight - 6f), new Color(0.03f, 0.02f, 0.04f, 0.8f));

            fill = Hud.Rect(inside, "Blood", Vector2.zero, Vector2.zero, new Color(0.55f, 0.05f, 0.05f, 0.95f));
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(1f, 0f);
            fill.pivot = new Vector2(0.5f, 0f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            fillImage = fill.GetComponent<Image>();
            meniscus = Hud.Rect(inside, "Surface", Vector2.zero, Vector2.zero, new Color(1f, 0.55f, 0.5f, 0.9f));
            meniscus.anchorMin = new Vector2(0f, 0f); meniscus.anchorMax = new Vector2(1f, 0f);
            meniscus.pivot = new Vector2(0.5f, 0.5f);
            meniscus.sizeDelta = new Vector2(0f, 2f);

            // One mark per point of bonus damage (every ninth of the meter at +9), longer every third.
            int steps = Mathf.Max(1, DeityRunMod.GS.BladeBloodMaxDamage);
            for (int k = 1; k < steps; k++)
                Tick(inside, (float)k / steps, k % 3 == 0 ? 14f : 7f, new Color(1f, 1f, 1f, k % 3 == 0 ? 0.85f : 0.4f));
        }

        /// <summary>A graduation on the glass's right side, at a fraction of its height.</summary>
        private static void Tick(RectTransform inside, float at, float length, Color color)
        {
            var go = new GameObject("Tick", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(inside, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, at);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(length, 2f);
            go.GetComponent<Image>().color = color;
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
                        DeityRunMod.Instance.Log($"Blade HUD: nail icon {sp.name} ({sp.rect.width:0}x{sp.rect.height:0}), level {level} of {sprites.Count}");
                        return sp;
                    }
                }
                Sprite any = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name.ToLower().Contains("nail") && s.name.ToLower().Contains("inv"));
                DeityRunMod.Instance.Log(any != null
                    ? $"Blade HUD: no inventory nail component; using sprite {any.name}"
                    : "Blade HUD: no nail sprite found; the parry count shows without it");
                return any;
            }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogWarn($"Blade HUD: nail sprite lookup failed: {e.Message}");
                return null;
            }
        }

        private void Update()
        {
            // Built on first need, once the game's fonts and inventory are loaded.
            if (group == null)
            {
                if (!BladeFavors.BloodActive && !BladeFavors.ParryActive) return;
                if (!Hud.Playing()) return;
                Build();
            }
            bool blood = BladeFavors.BloodActive;
            int stacks = BladeFavors.ParryActive ? BladeFavors.Stacks : 0;
            group.alpha = Hud.Visibility(group.alpha, blood || stacks > 0);
            if (group.alpha == 0f) return;

            UpdateNail(blood, stacks);
            UpdateBlood(blood);
        }

        /// <summary>The nail and its numbers: damage (with the blood bonus) and the parry speed.</summary>
        private void UpdateNail(bool blood, int stacks)
        {
            int bonus = BladeFavors.BloodDamage;
            int maxBonus = Mathf.Max(1, DeityRunMod.GS.BladeBloodMaxDamage);
            int maxStacks = Mathf.Max(1, DeityRunMod.GS.BladeParryMaxStacks);
            int nailDamage = PlayerData.instance != null ? PlayerData.instance.nailDamage : 5;

            if (bonus != shownBonus || nailDamage != shownBase)
            {
                if (bonus > shownBonus && shownBonus >= 0) pulse = 1f;   // a step up: a quick swell
                shownBonus = bonus;
                shownBase = nailDamage;
                Color c = StackColors[Mathf.Clamp(Mathf.CeilToInt(6f * bonus / maxBonus), 1, 6)];
                // The nail's own damage in white, the blood bonus in its colour.
                parryLine.text = bonus > 0 ? $"{nailDamage} <color=#{ColorUtility.ToHtmlStringRGB(c)}>+ {bonus}</color>" : $"{nailDamage}";
                parryLine.fontSize = Mathf.RoundToInt(Mathf.Lerp(34f, 46f, (float)bonus / maxBonus));
                nailIcon.color = bonus > 0 ? Color.Lerp(Color.white, c, 0.85f) : Color.white;
            }
            if (stacks != shownStacks)
            {
                shownStacks = stacks;
                Color s = StackColors[Mathf.Clamp(Mathf.CeilToInt(6f * stacks / maxStacks), 1, 6)];
                speedLine.text = stacks > 0 ? $"+{BladeFavors.SpeedBonus * 100:0}% speed" : "";
                speedLine.color = Color.Lerp(s, Color.white, 0.3f);
            }
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 4f);
            // At the top of either bonus it keeps a slow glow.
            bool full = (blood && bonus >= maxBonus) || stacks >= maxStacks;
            float breathe = full ? 0.04f * Mathf.Sin(Time.unscaledTime * 4f) : 0f;
            parryBlock.localScale = Vector3.one * (1f + 0.25f * pulse + breathe);
        }

        private void UpdateBlood(bool blood)
        {
            lip.gameObject.SetActive(blood);
            foot.gameObject.SetActive(blood);
            glass.gameObject.SetActive(blood);
            if (!blood) return;

            float b = Mathf.Clamp01(BladeFavors.Blood / 100f);
            fill.anchorMax = new Vector2(1f, b);
            meniscus.anchorMin = new Vector2(0f, b);
            meniscus.anchorMax = new Vector2(1f, b);
            meniscus.gameObject.SetActive(b > 0.01f);
            fillImage.color = Color.Lerp(new Color(0.45f, 0.03f, 0.05f, 0.95f), new Color(1f, 0.12f, 0.12f, 1f), b);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Sage's right favor, Stormblade: harnessing lightning. As a nail art starts, if the Knight
    /// has a charge from Resonance (0.11.11), or SageArtSoul (33) soul, it's spent and the art calls lightning on foes in sight:
    ///   Great Slash:   chain lightning, jumping foe to foe, soul back for each (Chain, 0.9.204).
    ///   Dash Slash:    one heavy bolt in a narrow cone that holds the foe still (Burst, 0.9.204).
    ///   Cyclone Slash: a magnet, pulling small foes in, then one discharge (Magnet, 0.9.210,
    ///                  SageStormCloak.cs).
    /// Storm Cloak (Dream Nail + Down, three charges or 99 soul) turns back the next blows (SageStormCloak.cs).
    /// Static, built by running back and forth, jolts the next foe the nail hits (a gimmick).
    /// Without the soul the art is just the art. The lightning is a spell: Shaman Stone adds
    /// SageArtShamanBoost (a third) to its damage, SageDashShamanBoost (half) to Dash Slash's.
    ///
    /// An art is seen starting when its attack object under the Knight (Attacks/Cyclone Slash,
    /// Great Slash, Dash Slash) turns on.
    ///
    /// The look is the game's own (0.9.20, from the scouting): each bolt is the Baldur Shell's
    /// "Crack" (Knight/Charm Effects/Blocker Shield/Shell Anim, library "Charm Blocker Anim"),
    /// stretched from the Knight to where it lands; where it strikes an enemy, a Charged Lumafly's
    /// "Zap" then "Zap End" (library "Zap Cloud") with a burst of its electric particles
    /// (Particle_elec), and its zap sound. The lumafly is preloaded from Uumuu's room
    /// (Fungus3_archive_02, "Zap Cloud"). Anything missing falls back to drawn bolts and flashes.
    /// </summary>
    internal sealed partial class SageLightningArts : MonoBehaviour
    {
        private enum Art { Cyclone, Great, Dash }

        private static SageLightningArts instance;
        private static GameObject source;   // the lightning's hits come from here

        private HeroController hero;
        private readonly Dictionary<Art, GameObject> arts = new Dictionary<Art, GameObject>();
        private readonly Dictionary<Art, bool> wasOn = new Dictionary<Art, bool>();
        private readonly Dictionary<Art, float> lastCast = new Dictionary<Art, float>();
        private readonly HashSet<string> scouted = new HashSet<string>();
        private readonly List<tk2dSpriteAnimation> libraries = new List<tk2dSpriteAnimation>();
        private AudioClip crackle;
        private bool lookedForSound;

        internal static readonly Color Bolt = new Color(0.75f, 0.9f, 1f, 1f);

        // ---------------------------------------------------------------- the game's own lightning

        private const string ZapScene = "Fungus3_archive_02";
        private const string ZapPath = "Zap Cloud";
        private static tk2dSpriteAnimation zapLibrary;      // a Charged Lumafly's animations
        internal static tk2dSpriteAnimation ZapLibrary => zapLibrary;   // 0.9.230: Storm Cloak's HUD too
        private static GameObject zapParticles;             // its electric particles (Particle_elec)
        private static readonly List<AudioClip> zapSounds = new List<AudioClip>();
        /// <summary>The lumafly gathering itself, "zap_bug_pt1": for the climb's stumps (0.11.24, user).</summary>
        internal static AudioClip GathersSound { get; private set; }
        private tk2dSpriteAnimation crackLibrary;           // the Baldur Shell's, on the Knight
        private bool loggedCrackSize;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (ZapScene, ZapPath) };

        /// <summary>Keeps what the lightning needs from the preloaded Charged Lumafly.</summary>
        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded == null || !preloaded.TryGetValue(ZapScene, out var objects) || !objects.TryGetValue(ZapPath, out GameObject zap) || zap == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Sage: no Charged Lumafly preloaded from {ZapScene}/{ZapPath}; the lightning lands as drawn flashes");
                return;
            }
            zapLibrary = zap.GetComponent<tk2dSpriteAnimator>()?.Library;
            zapParticles = zap.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.gameObject).FirstOrDefault(g => g.name == "Zaps")
                           ?? zap.GetComponentsInChildren<ParticleSystem>(true).Select(p => p.gameObject).FirstOrDefault();

            // Its sounds, by the state that plays them: the ones from zapping states first.
            var byState = new List<(string state, AudioClip clip)>();
            foreach (PlayMakerFSM fsm in zap.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    foreach (var action in actions)
                    {
                        if (action == null) continue;
                        foreach (var f in action.GetType().GetFields())
                        {
                            object v;
                            try { v = f.GetValue(action); } catch { continue; }
                            if (v is AudioClip c) byState.Add((state.Name, c));
                            else if (v is FsmObject fo && fo.Value is AudioClip fc) byState.Add((state.Name, fc));
                            else if (v is FsmObject[] arr) foreach (var a in arr) if (a != null && a.Value is AudioClip ac) byState.Add((state.Name, ac));
                        }
                    }
                }
            foreach (var (state, clip) in byState.OrderBy(x => x.state.ToLower().Contains("zap") && !x.state.ToLower().Contains("antic") ? 0 : x.clip.name.ToLower().Contains("zap") ? 1 : 2))
                if (!zapSounds.Contains(clip) && (state.ToLower().Contains("zap") || state.ToLower().Contains("attack") || clip.name.ToLower().Contains("zap"))) zapSounds.Add(clip);

            GathersSound = byState.Select(x => x.clip).FirstOrDefault(c => c != null && c.name == "zap_bug_pt1");
            if (GathersSound == null) BorrowedLightMod.Instance.LogWarn("Sage's climb: the lumafly has no zap_bug_pt1; the stumps are silent");

            // 0.11.18 (user: sometimes a strike made no sound): the sound of it gathering is all but silent for its first half
            // second, and every other bolt was given that one. Only the strike itself is a bolt's.
            var gathering = byState.Where(x => x.state.ToLower().Contains("antic")).Select(x => x.clip).ToList();
            if (zapSounds.Any(c => !gathering.Contains(c))) zapSounds.RemoveAll(c => gathering.Contains(c));

            BorrowedLightMod.Instance.Log($"Sage: Charged Lumafly kept: animations {(zapLibrary != null ? zapLibrary.name : "none")}, particles {(zapParticles != null ? zapParticles.name : "none")}; " +
                $"sounds by state: {(byState.Count == 0 ? "none" : string.Join(", ", byState.Select(x => $"{x.state}: {x.clip.name}").Distinct()))}; zap sounds used: {(zapSounds.Count == 0 ? "none" : string.Join(", ", zapSounds.Select(c => c.name)))}");
        }

        public static bool Active =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Sage"
            && (Favored || Challenges.StormCourse.Learnt);   // 0.11.22: at the telescope, before the course is done

        private static bool Favored => BorrowedLightMod.LS.RightFavor || BorrowedLightMod.GS.TestRightFavor;

        /// <summary>Storm Cloak comes after Stormblade, on the climb's way down (0.11.22).</summary>
        internal static bool HasCloak => Active && (Favored || Challenges.StormCourse.Cloaked);

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Lightning Arts");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SageLightningArts>();
            source = go;
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => instance.ScoutScene(to);
            Modding.ModHooks.SlashHitHook += OnSlashHit;   // 0.9.204: static
            On.HeroController.TakeDamage += OnTakeDamageCloak;   // 0.9.210: Storm Cloak
            var hud = new GameObject("BorrowedLight Storm Cloak HUD");
            DontDestroyOnLoad(hud);
            hud.AddComponent<StormCloakHud>();
            // 0.11.11: an art's own cut holds the spells' chain as its lightning does.
            On.HealthManager.Hit += (orig, self, hit) =>
            {
                orig(self, hit);
                if (hit.AttackType == AttackTypes.Nail && hit.Source != null && Active && Cut(hit.Source.transform)) QuickenedMind.Sustain();
            };
            On.HealthManager.Die += (orig, self, dir, type, ignoreEvasion) =>
            {
                Stunned.Release(self != null ? self.gameObject : null);   // a held foe's machines run again before it dies
                orig(self, dir, type, ignoreEvasion);
            };
        }

        // ---------------------------------------------------------------- watching the arts

        private void Update()
        {
            SweepShowing();
            HeroController h = HeroController.instance;
            if (h == null) return;
            if (h != hero) FindArts(h);
            if (!Active) { foreach (Art a in arts.Keys.ToList()) wasOn[a] = arts[a] != null && arts[a].activeInHierarchy; if (Lent) Hold(); else charged = false; CloakOff("favor gone"); return; }
            Static();
            Hold();
            Cloak();

            foreach (var kv in arts)
            {
                bool on = kv.Value != null && kv.Value.activeInHierarchy;
                bool before = wasOn.TryGetValue(kv.Key, out bool b) && b;
                wasOn[kv.Key] = on;
                if (!on || before) continue;
                if (lastCast.TryGetValue(kv.Key, out float t) && Time.time - t < 0.3f) continue;
                lastCast[kv.Key] = Time.time;
                Discharge(kv.Key);
            }
        }

        private void FindArts(HeroController h)
        {
            hero = h;
            arts.Clear();
            wasOn.Clear();
            var all = h.GetComponentsInChildren<Transform>(true);
            GameObject Named(string name) => all.FirstOrDefault(t => t.name == name)?.gameObject;
            arts[Art.Cyclone] = Named("Cyclone Slash");
            arts[Art.Great] = Named("Great Slash");
            arts[Art.Dash] = Named("Dash Slash");
            BorrowedLightMod.Instance.Log("Sage: nail art objects: " + string.Join(", ", arts.Select(kv => $"{kv.Key} {(kv.Value != null ? Path(kv.Value.transform) : "not found")}")));
            if (arts.Values.Any(v => v == null))
            {
                Transform attacks = all.FirstOrDefault(t => t.name == "Attacks");
                if (attacks != null)
                    BorrowedLightMod.Instance.Log("Sage: the Knight's attacks: " + string.Join(", ", attacks.Cast<Transform>().Select(t => t.name)));
            }

            // The Baldur Shell's shield lives on the Knight: its animations, for the lightning.
            if (BorrowedLightMod.GS.ScoutLightning)
                foreach (Transform t in all)
                    if (Lightningish(t)) Scout(t.gameObject, "the Knight");
            crackLibrary = all.Where(t => t.parent != null && t.parent.name == "Blocker Shield")
                .Select(t => t.GetComponent<tk2dSpriteAnimator>()?.Library).FirstOrDefault(l => l != null);
            BorrowedLightMod.Instance.Log($"Sage: the Baldur Shell's animations for the bolts: {(crackLibrary != null ? crackLibrary.name : "not found; drawn bolts instead")}");
        }

        // ---------------------------------------------------------------- the lightning

        private static readonly float[] calledAt = { -100f, -100f, -100f };
        /// <summary>When each art last called lightning, for the HUD (0.11.27); in the order of <see cref="Art"/>.</summary>
        internal static float CalledAt(int art) => calledAt[art];

        private void Discharge(Art art)
        {
            PlayerData pd = PlayerData.instance;
            int cost = Mathf.Max(0, BorrowedLightMod.GS.SageArtSoul);
            // 0.11.11 (user): a charge from Resonance first, then soul.
            if (pd != null && QuickenedMind.Spend(BorrowedLightMod.GS.SageArtCharges))
            {
                cost = 0;
                BorrowedLightMod.Instance.Log($"Sage: {art} Slash's lightning for a charge ({QuickenedMind.Charges} left)");
            }
            else if (pd == null || pd.GetInt(nameof(PlayerData.MPCharge)) < cost)
            {
                BorrowedLightMod.Instance.Log($"Sage: {art} Slash without the soul for lightning ({pd?.GetInt(nameof(PlayerData.MPCharge)) ?? 0} of {cost})");
                return;
            }
            if (cost > 0) hero.TakeMP(cost);
            calledAt[(int)art] = Time.time;

            Vector3 at = Centre(hero.gameObject);
            bool right = hero.cState.facingRight;
            Sparks(new Vector3(at.x, at.y, hero.transform.position.z - 0.05f));
            // Great Slash chains (0.9.204), Cyclone Slash pulls in and discharges (0.9.210), Dash Slash is one stunning bolt (0.9.204).
            if (art == Art.Great) { StartCoroutine(Chain(at, right)); return; }
            if (art == Art.Cyclone) { StartCoroutine(Magnet(at)); return; }   // 0.9.210: pull in, then one discharge
            Burst(at, right);   // Dash Slash
        }

        // ---------------------------------------------------------------- 0.9.204: the reworked arts

        /// <summary>Shaman Stone's share on any of the lightning's damage (the lightning is a spell).</summary>
        private static int Spell(int damage, float? boost = null)
        {
            bool shaman = PlayerData.instance != null && PlayerData.instance.GetBool("equippedCharm_19");
            float share = Mathf.Max(0f, boost ?? BorrowedLightMod.GS.SageArtShamanBoost);
            return Mathf.Max(1, shaman ? Mathf.RoundToInt(damage * (1f + share)) : damage);
        }

        /// <summary>The live foes in this room, with where their middles are.</summary>
        private static List<HealthManager> Foes()
        {
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            // 0.9.207: a guardian lives in the room's boss scene ("Fungus1_04_boss"), loaded on top of
            // the room; only the room's own scene was looked in, so Hornet and False Knight were never found.
            return FindObjectsOfType<HealthManager>().Where(h => h != null && !h.isDead && h.gameObject.activeInHierarchy && !Challenges.StormArmor.Empty(h)
                && (SceneObjects.IsLive(h.gameObject, scene) || h.gameObject.scene.name == scene + "_boss")).ToList();
        }

        private static bool InSight(Vector3 a, Vector3 b) => Physics2D.Linecast(a, b, 1 << 8).collider == null;

        /// <summary>
        /// Where a bolt aims at a foe: the nearest point of its body (0.9.206). Aiming at its
        /// middle missed a big foe up close: False Knight's middle is high above the Knight, out of
        /// Dash Slash's narrow cone, so the bolt found "nothing in reach".
        /// </summary>
        private static Vector3 Aim(Vector3 from, HealthManager h)
        {
            Collider2D col = h.GetComponent<Collider2D>();
            Vector3 p = col != null ? (Vector3)col.bounds.ClosestPoint(from) : Centre(h.gameObject);
            return new Vector3(p.x, p.y, from.z);
        }

        private static float Reach(Vector3 from, HealthManager h)
        {
            Collider2D col = h.GetComponent<Collider2D>();
            return Vector2.Distance(from, col != null ? (Vector3)col.bounds.ClosestPoint(from) : Centre(h.gameObject));
        }

        private static System.Reflection.FieldInfo evasion;
        private static bool evasionLogged;

        /// <summary>
        /// The lightning's hit (0.9.208): through a shield (a Moss Knight's or a Sentry's block,
        /// IgnoreInvulnerable), and never lost to the moment a foe ignores hits after being hit:
        /// the art's own cut lands just before the bolt, and every bolt that followed one was
        /// thrown away (Crystal Guardian 263 -> 263). That moment is cleared first.
        /// </summary>
        private static void Zap(HealthManager h, int damage, Vector3 from)
        {
            Vector3 c = Centre(h.gameObject);
            if (evasion == null)
                evasion = typeof(HealthManager).GetField("evasionByHitRemaining", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (evasion != null) { try { evasion.SetValue(h, 0f); } catch { } }
            else if (!evasionLogged) { evasionLogged = true; BorrowedLightMod.Instance.LogWarn("Sage: HealthManager has no evasionByHitRemaining; a bolt right after a hit may be ignored"); }
            // 0.11.18: the Watcher Knights on the Sage's climb count the lightning that strikes them, whatever it's worth.
            Challenges.StormArmor armour = h.GetComponent<Challenges.StormArmor>();
            if (armour != null) { armour.Struck(from); return; }
            h.Hit(Bolted(damage, c.x >= from.x));
        }

        /// <summary>The hit that lightning makes.</summary>
        internal static HitInstance Bolted(int damage, bool right) => new HitInstance
        {
            Source = source,
            AttackType = AttackTypes.Spell,
            DamageDealt = damage,
            Multiplier = 1f,
            MagnitudeMultiplier = 0.5f,
            Direction = right ? 0f : 180f,
            IgnoreInvulnerable = true,
        };

        /// <summary>Lightning from somewhere other than the arts strikes a foe.</summary>
        internal static void Smite(HealthManager h, Vector3 from) => Zap(h, Spell(BorrowedLightMod.GS.SageStaticDamage), from);

        /// <summary>A foe held still for a moment, as Dash Slash's bolt holds them.</summary>
        internal static void Stun(HealthManager h, float seconds) { if (instance != null && h != null && !h.isDead) Stunned.Hold(h, seconds, instance); }

        /// <summary>An art's lightning has struck a foe: it gives some soul, and holds the spells' chain (0.11.11, user; until then only Great Slash's gave any).</summary>
        private int Gives()
        {
            QuickenedMind.Sustain();
            int soul = Mathf.Max(0, BorrowedLightMod.GS.SageChainSoul);
            if (hero != null && soul > 0) hero.AddMPCharge(soul);
            return soul;
        }

        /// <summary>Whether this is one of the nail arts' own cuts.</summary>
        private static bool Cut(Transform t)
        {
            for (int up = 0; t != null && up < 4; up++, t = t.parent)
                if (t.name == "Great Slash" || t.name == "Dash Slash" || t.name == "Cyclone Slash") return true;
            return false;
        }

        /// <summary>
        /// Great Slash: chain lightning. The nearest foe in front within reach is struck, then the
        /// bolt jumps to the nearest foe not yet struck within <see cref="GlobalSettings.SageChainHop"/>
        /// of the last, in sight of it, up to <see cref="GlobalSettings.SageChainHits"/> foes, each
        /// once. No stun. Every foe struck gives back <see cref="GlobalSettings.SageChainSoul"/> soul,
        /// so a long chain can return more than the 33 it cost.
        /// </summary>
        private IEnumerator Chain(Vector3 at, bool right)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            int damage = Spell(gs.SageChainDamage), max = Mathf.Max(1, gs.SageChainHits);
            List<HealthManager> foes = Foes();
            HealthManager first = foes
                .Where(h => Reach(at, h) <= gs.SageArtGreatRange && InCone(at, Aim(at, h), right, gs.SageArtGreatAngle) && InSight(at, Aim(at, h)))
                .OrderBy(h => Reach(at, h)).FirstOrDefault();
            if (first == null)
            {
                for (int i = 0; i < 3; i++)
                {
                    float angle = (right ? 0f : 180f) + Random.Range(-gs.SageArtGreatAngle, gs.SageArtGreatAngle);
                    Vector3 dir = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad), 0f);
                    float len = gs.SageArtGreatRange * Random.Range(0.6f, 1f);
                    RaycastHit2D wall = Physics2D.Raycast(at, dir, len, 1 << 8);
                    Strike(at, at + dir * (wall.collider != null ? wall.distance : len), flash: false);
                }
                PlayCrackle(at);
                BorrowedLightMod.Instance.Log("Sage: Great Slash's chain: nothing in reach");
                yield break;
            }

            var struck = new List<string>();
            var hit = new HashSet<HealthManager>();
            HealthManager current = first;
            Vector3 from = at;
            int soul = 0;
            while (current != null && hit.Count < max)
            {
                Vector3 c = Centre(current.gameObject);
                hit.Add(current);
                Strike(from, c);
                PlayCrackle(c);
                Zap(current, damage, from);
                struck.Add(current.name);
                soul += Gives();
                from = c;
                if (hit.Count >= max) break;
                yield return new WaitForSeconds(Mathf.Max(0f, gs.SageChainDelay));
                current = Foes().Where(h => !hit.Contains(h) && Reach(from, h) <= gs.SageChainHop && InSight(from, Aim(from, h)))
                    .OrderBy(h => Reach(from, h)).FirstOrDefault();
            }
            BorrowedLightMod.Instance.Log($"Sage: Great Slash's chain struck {struck.Count}: {string.Join(" -> ", struck)} for {damage} each; {soul} soul back");
        }

        /// <summary>
        /// Dash Slash: one bolt, hard, on the nearest foe in the narrow cone in front, and it's held
        /// stunned where it stands for <see cref="GlobalSettings.SageDashStun"/> seconds (a big foe,
        /// <see cref="GlobalSettings.SageStunBigHp"/> health or more, for <see cref="GlobalSettings.SageDashStunLarge"/>).
        /// </summary>
        private void Burst(Vector3 at, bool right)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            HealthManager target = Foes()
                .Where(h => Reach(at, h) <= gs.SageArtDashRange && InCone(at, Aim(at, h), right, gs.SageArtDashAngle) && InSight(at, Aim(at, h)))
                .OrderBy(h => Reach(at, h)).FirstOrDefault();
            if (target == null)
            {
                Vector3 dir = right ? Vector3.right : Vector3.left;
                RaycastHit2D wall = Physics2D.Raycast(at, dir, gs.SageArtDashRange, 1 << 8);
                Strike(at, at + dir * (wall.collider != null ? wall.distance : gs.SageArtDashRange), flash: false);
                PlayCrackle(at);
                BorrowedLightMod.Instance.Log("Sage: Dash Slash's bolt: nothing in reach");
                return;
            }
            Vector3 c = Centre(target.gameObject);
            int damage = Spell(gs.SageDashBurstDamage, gs.SageDashShamanBoost);   // Shaman Stone: half again (0.9.207)
            int hpBefore = target.hp;
            // A guardian, or anything of its size, is only held a moment.
            LocalSettings ls = BorrowedLightMod.LS;
            string guardianScene = ls?.Layout?.GuardianId != null ? Generation.GuardianPool.Get(ls.Layout.GuardianId)?.Scene : null;
            bool big = target.hp >= gs.SageStunBigHp || (ls != null && ls.LoopActive && GameManager.instance != null && GameManager.instance.sceneName == guardianScene);
            Strike(at, c);
            Strike(at + Vector3.up * 0.3f, c);   // a doubled bolt: the heavy one
            PlayCrackle(c);
            Zap(target, damage, at);
            int soul = Gives();
            float stun = big ? gs.SageDashStunLarge : gs.SageDashStun;
            if (!target.isDead && stun > 0f) Stunned.Hold(target, stun, this);
            BorrowedLightMod.Instance.Log($"Sage: Dash Slash's bolt: {target.name} for {damage} (health {hpBefore} -> {Mathf.Max(0, target.hp)}){(target.isDead ? ", felled" : $", stunned {stun:0.0}s{(big ? " (a big foe)" : "")}")}; {soul} soul back");
        }

        /// <summary>
        /// A foe held where it stands: its state machines paused, its animation stopped, its body
        /// still, with sparks on it now and then. Let go when the time's up, or the moment it's
        /// about to die (its death goes through its machines, so they're running again first).
        ///
        /// 0.9.205: a state machine switched off and on again starts over from its first state
        /// unless told otherwise (PlayMaker's RestartOnEnable): 0.9.204's Moss Knight went back
        /// to its pile of leaves, and Brooding Mawlek's body vanished and walked to a corner. Each
        /// is now told to carry on where it was, and set back as it was afterwards. The machines
        /// and animations of the foe's children are held too (Mawlek's arms kept attacking), and
        /// what's held is logged (`Sage: holding …`).
        /// </summary>
        internal sealed class Stunned : MonoBehaviour
        {
            private HealthManager health;
            private SageLightningArts arts;
            private float until, nextSpark;
            private readonly List<PlayMakerFSM> paused = new List<PlayMakerFSM>();
            private readonly List<bool> restart = new List<bool>();
            private readonly List<tk2dSpriteAnimator> anims = new List<tk2dSpriteAnimator>();
            private readonly List<Behaviour> movers = new List<Behaviour>();
            private Rigidbody2D body;
            private Vector3 at;
            private Quaternion turn;
            private float gravity;

            public static void Hold(HealthManager h, float seconds, SageLightningArts arts)
            {
                // 0.9.266: Shell in a Cell's Hollow Knight takes his own stun (his Control's global STUN), not
                // this hold: pausing his machines left him frozen mid-move for the rest of the fight.
                if (h.GetComponent<Challenges.HollowKnightBoss.Watch>() != null)
                {
                    // 0.9.269: held in Hornet's threads, a stun would break her hold: none.
                    if (Challenges.HollowKnightBoss.IsHeld(h.gameObject)) { BorrowedLightMod.Instance.Log($"Sage: {h.name} is held in Hornet's threads; not stunned"); return; }
                    PlayMakerFSM ctl = h.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control");
                    bool can = ctl != null && ctl.FsmGlobalTransitions.Any(t => t.EventName == "STUN");
                    if (can) ctl.SendEvent("STUN");
                    BorrowedLightMod.Instance.Log($"Sage: {h.name} takes his own stun ({(can ? $"STUN sent; now {ctl.ActiveStateName}" : "no STUN in his Control; not held")})");
                    return;
                }
                Stunned s = h.GetComponent<Stunned>();
                if (s != null) { s.until = Mathf.Max(s.until, Time.time + seconds); return; }
                s = h.gameObject.AddComponent<Stunned>();
                s.health = h;
                s.arts = arts;
                s.until = Time.time + seconds;
                s.at = h.transform.position;
                foreach (PlayMakerFSM f in h.GetComponentsInChildren<PlayMakerFSM>())
                {
                    if (!f.enabled) continue;
                    bool again = true;
                    try { again = f.Fsm.RestartOnEnable; f.Fsm.RestartOnEnable = false; } catch { }
                    f.enabled = false;
                    s.paused.Add(f);
                    s.restart.Add(again);
                }
                foreach (tk2dSpriteAnimator a in h.GetComponentsInChildren<tk2dSpriteAnimator>())
                    if (a.Playing) { a.Pause(); s.anims.Add(a); }
                // 0.9.253: crawlers, climbers and walkers move by their own scripts, not machines: stop those too.
                // 0.9.254: switching a crawler's own script off left a tiktik that never crawled again (its
                // movement is started once); it's held by its position every frame instead (LateUpdate).
                foreach (Behaviour b in h.GetComponentsInChildren<Behaviour>())
                {
                    string kind = b != null ? b.GetType().Name : "";
                    if (kind == "Climber" || kind == "Crawler" || kind == "Walker") s.movers.Add(b);
                }
                s.turn = h.transform.rotation;
                s.body = h.GetComponent<Rigidbody2D>();
                if (s.body != null) { s.gravity = s.body.gravityScale; s.body.gravityScale = 0f; s.body.velocity = Vector2.zero; }
                BorrowedLightMod.Instance.Log($"Sage: holding {h.name} {seconds:0.0}s: machines {(s.paused.Count == 0 ? "none" : string.Join(", ", s.paused.Select(f => (f.gameObject == h.gameObject ? "" : f.gameObject.name + "/") + f.FsmName)))}; " +
                    $"{s.anims.Count} animation(s); {(s.movers.Count == 0 ? "" : "held by position (" + string.Join(", ", s.movers.Select(m => m.GetType().Name)) + "); ")}body {(s.body != null ? (s.body.isKinematic ? "kinematic" : "dynamic") : "none (held by its position)")}");
            }

            /// <summary>Lets go now (called before a held foe dies).</summary>
            public static void Release(GameObject go)
            {
                Stunned s = go != null ? go.GetComponent<Stunned>() : null;
                if (s != null) { s.LetGo(); Destroy(s); }
            }

            private void FixedUpdate()
            {
                if (body != null) { body.velocity = Vector2.zero; body.position = at; }
                else transform.position = at;
            }

            /// <summary>A foe that moves itself by script (a crawler) is put back after it moves, each frame.</summary>
            private void LateUpdate()
            {
                if (movers.Count == 0 || gone) return;
                transform.position = at;
                transform.rotation = turn;
            }

            private void Update()
            {
                if (health == null || health.isDead || Time.time >= until) { LetGo(); Destroy(this); return; }
                if (Time.time >= nextSpark && arts != null)
                {
                    nextSpark = Time.time + 0.3f;
                    arts?.Sparks(Centre(gameObject), 0.12f);
                }
            }

            private bool gone;

            private void LetGo()
            {
                if (gone) return;
                gone = true;
                for (int i = 0; i < paused.Count; i++)
                {
                    PlayMakerFSM f = paused[i];
                    if (f == null) continue;
                    f.enabled = true;
                    try { f.Fsm.RestartOnEnable = restart[i]; } catch { }
                }
                foreach (tk2dSpriteAnimator a in anims) if (a != null) a.Resume();
                if (body != null) body.gravityScale = gravity;
            }

            private void OnDestroy() => LetGo();
        }

        // ---------------------------------------------------------------- 0.9.204: static, a gimmick

        private int rubs;
        private float lastRub = -10f, chargedAt = -100f, nextStaticSpark;
        private int lastDir;
        private bool charged;
        private float holdFor = 10f;

        // 0.11.12: the Sage's hard course lends the static alone, without Stormblade: there the nail takes it from the storm.

        /// <summary>The course has the Knight: the nail can hold a charge, whoever's favor they have.</summary>
        internal static bool Lent { get => lent && Challenges.ChallengeRun.Active; set => lent = value; }
        private static bool lent;

        /// <summary>How much of the nail's static is left, 1 to 0.</summary>
        internal static float ChargeLeft => instance == null || !instance.charged ? 0f
            : Mathf.Clamp01(1f - (Time.time - instance.chargedAt) / Mathf.Max(0.1f, instance.holdFor));

        /// <summary>The nail takes a charge from something, for so long.</summary>
        internal static void Charge(float seconds)
        {
            if (instance == null) return;
            instance.charged = true;
            instance.chargedAt = Time.time;
            instance.holdFor = seconds;
            instance.rubs = 0;
        }

        /// <summary>The nail gives its charge up. False if it had none.</summary>
        internal static bool Release()
        {
            if (instance == null || !instance.charged) return false;
            instance.charged = false;
            return true;
        }

        /// <summary>A bolt from a to b, as the arts draw it, and its crackle.</summary>
        internal static void Arc(Vector3 a, Vector3 b, bool flash = true, bool sound = true, float size = 1f)
        {
            if (instance == null) return;
            instance.Strike(a, b, flash, size);
            if (sound) instance.PlayCrackle(b);
        }

        internal static void Spark(Vector3 at, float seconds) => instance?.Sparks(at, seconds);

        /// <summary>
        /// Running back and forth builds static: each turn the Knight makes at a run within
        /// <see cref="GlobalSettings.SageStaticWindow"/> of the last counts, and at
        /// <see cref="GlobalSettings.SageStaticRubs"/> they crackle with it. The next foe their nail
        /// hits gets a bolt from above (<see cref="GlobalSettings.SageStaticDamage"/>). It fades
        /// after <see cref="GlobalSettings.SageStaticHold"/> seconds unused. Stormblade's, for fun.
        /// </summary>
        private void Static()
        {
            if (hero == null) return;
            GlobalSettings gs = BorrowedLightMod.GS;
            // 0.9.206: a turn is the Knight facing the other way while running, never while
            // recoiling: a nail hit's knock-back reverses the body's speed without a turn, so
            // walking into one foe and hitting it again and again built static.
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            float vx = rb != null ? rb.velocity.x : 0f;
            // 0.9.207: and on the ground: climbing with the claw flips the Knight's facing wall to wall.
            bool running = Mathf.Abs(vx) > 3f && hero.cState.onGround && !hero.cState.wallSliding
                && !hero.cState.recoiling && !hero.cState.recoilingLeft && !hero.cState.recoilingRight;
            int dir = running ? (hero.cState.facingRight ? 1 : -1) : 0;
            if (dir != 0 && lastDir != 0 && dir != lastDir && !charged)
            {
                rubs = Time.time - lastRub <= gs.SageStaticWindow ? rubs + 1 : 1;
                lastRub = Time.time;
                if (rubs >= Mathf.Max(2, gs.SageStaticRubs))
                {
                    charged = true;
                    chargedAt = Time.time;
                    holdFor = gs.SageStaticHold;
                    rubs = 0;
                    Sparks(Centre(hero.gameObject), 0.3f);
                    PlayCrackle(Centre(hero.gameObject));
                    BorrowedLightMod.Instance.Log("Sage: static built up; the next foe the nail hits gets a jolt");
                }
            }
            if (dir != 0) lastDir = dir;
        }

        /// <summary>The static crackles on the Knight until it's used or fades.</summary>
        private void Hold()
        {
            if (hero != null && charged)
            {
                if (Lent && hero.cState.transitioning) chargedAt += Time.deltaTime;   // it doesn't run out between rooms
                if (Time.time - chargedAt > holdFor) { charged = false; BorrowedLightMod.Instance.Log("Sage: the static faded"); return; }
                if (Time.time >= nextStaticSpark)
                {
                    nextStaticSpark = Time.time + 0.35f;
                    Sparks(Centre(hero.gameObject) + (Vector3)(Random.insideUnitCircle * 0.4f), 0.08f);
                }
            }
        }

        /// <summary>The nail struck something: with static built up, a foe gets a bolt from above.</summary>
        private static void OnSlashHit(Collider2D other, GameObject slash)
        {
            if (instance == null || !instance.charged || !(Active || Lent) || other == null) return;
            HealthManager h = other.GetComponentInParent<HealthManager>();
            if (h == null || h.isDead) return;
            Challenges.StormArmor armour = h.GetComponent<Challenges.StormArmor>();
            if (armour != null && !armour.Up) return;   // asleep, or still getting up: the nail keeps its charge
            instance.charged = false;
            Vector3 c = Centre(h.gameObject);
            instance.Strike(c + new Vector3(Random.Range(-0.6f, 0.6f), 7f, 0f), c, true, armour != null ? Challenges.StormArmor.Shock : 1f);
            instance.PlayCrackle(c);
            int damage = Spell(BorrowedLightMod.GS.SageStaticDamage);
            Zap(h, damage, HeroController.instance != null ? HeroController.instance.transform.position : c);
            BorrowedLightMod.Instance.Log($"Sage: static discharged into {h.name} for {damage}");
        }

        private static bool InCone(Vector3 from, Vector3 to, bool facingRight, float halfAngle)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.25f) return true;   // on top of the Knight
            float angle = Vector2.Angle(facingRight ? Vector2.right : Vector2.left, d);
            return angle <= halfAngle;
        }

        private static Vector3 Centre(GameObject go)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            return col != null ? col.bounds.center : go.transform.position;
        }

        private void Strike(Vector3 a, Vector3 b, bool flash = true, float size = 1f)
        {
            float z = hero != null ? hero.transform.position.z - 0.05f : -0.05f;
            a.z = b.z = z;
            bool cracked = CrackBolt(a, b);
            if (!cracked || BorrowedLightMod.GS.SageArtDrawnBolts)
                new GameObject("BorrowedLight Bolt").AddComponent<BoltLine>().Init(a, b, Bolt);
            if (flash)
            {
                if (!ZapAt(b, size)) Flash(b, z);
                Sparks(b);
            }
            else Sparks(b, 0.12f);
        }

        private static void Sort(Renderer r, int above)
        {
            Renderer h = HeroController.instance != null ? HeroController.instance.GetComponent<MeshRenderer>() : null;
            if (h != null && r != null) { r.sortingLayerID = h.sortingLayerID; r.sortingOrder = h.sortingOrder + above; }
        }

        /// <summary>The Baldur Shell's crack, stretched and turned to run from a to b.</summary>
        /// <param name="shine">How solid and how thick it is, 0 to 1 (0.11.27).</param>
        private bool CrackBolt(Vector3 a, Vector3 b, float shine = 1f)
        {
            tk2dSpriteAnimationClip clip = crackLibrary?.GetClipByName(BorrowedLightMod.GS.SageArtBoltClip);
            if (clip == null || clip.frames == null || clip.frames.Length == 0 || clip.frames[0].spriteCollection == null) return false;

            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.2f) return true;
            var go = new GameObject("BorrowedLight Crack Bolt");
            go.transform.position = (a + b) / 2f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            var sprite = go.AddComponent<tk2dSprite>();
            sprite.SetSprite(clip.frames[0].spriteCollection, clip.frames[0].spriteId);
            Bounds native = sprite.GetUntrimmedBounds();
            float w = Mathf.Max(0.05f, native.size.x);
            float thick = shine * BorrowedLightMod.GS.SageArtBoltThickness * (Random.value < 0.5f ? 1f : -1f);   // flipped at random, for variety
            sprite.scale = new Vector3(len / w, thick, 1f);
            sprite.color = new Color(0.85f, 0.95f, 1f, shine);
            if (!loggedCrackSize)
            {
                loggedCrackSize = true;
                BorrowedLightMod.Instance.Log($"Sage: the bolt is the Baldur Shell's \"{clip.name}\" ({clip.frames.Length} frames @{clip.fps:0}), {native.size.x:0.00} x {native.size.y:0.00} units, stretched along each bolt");
            }
            var anim = go.AddComponent<tk2dSpriteAnimator>();
            anim.Library = crackLibrary;
            anim.Play(clip);
            Sort(go.GetComponent<MeshRenderer>(), 11);
            Destroy(go, Mathf.Max(0.2f, clip.frames.Length / Mathf.Max(1f, clip.fps) + 0.05f));
            return true;
        }

        /// <summary>A Charged Lumafly's zap where a bolt strikes: its "Zap", then "Zap End".</summary>
        private bool ZapAt(Vector3 at, float size = 1f)
        {
            tk2dSpriteAnimationClip zap = zapLibrary?.GetClipByName(BorrowedLightMod.GS.SageArtHitClip);
            if (zap == null || zap.frames == null || zap.frames.Length == 0 || zap.frames[0].spriteCollection == null) return false;
            var go = new GameObject("BorrowedLight Zap");
            go.transform.position = at;
            var sprite = go.AddComponent<tk2dSprite>();
            sprite.SetSprite(zap.frames[0].spriteCollection, zap.frames[0].spriteId);
            sprite.scale = Vector3.one * BorrowedLightMod.GS.SageArtZapScale * (Lent ? 0.65f : 1f) * size;
            var anim = go.AddComponent<tk2dSpriteAnimator>();
            anim.Library = zapLibrary;
            anim.Play(zap);
            Sort(go.GetComponent<MeshRenderer>(), 10);
            StartCoroutine(ThenEnd(go, anim, zap, zapLibrary.GetClipByName(BorrowedLightMod.GS.SageArtHitClip + " End")));
            return true;
        }

        private static IEnumerator ThenEnd(GameObject go, tk2dSpriteAnimator anim, tk2dSpriteAnimationClip first, tk2dSpriteAnimationClip end)
        {
            yield return new WaitForSeconds(first.frames.Length / Mathf.Max(1f, first.fps));
            if (go == null) yield break;
            if (end != null && end.frames != null && end.frames.Length > 0)
            {
                anim.Play(end);
                yield return new WaitForSeconds(end.frames.Length / Mathf.Max(1f, end.fps));
            }
            if (go != null) Destroy(go);
        }

        /// <summary>A short burst of the lumafly's electric particles.</summary>
        internal void Sparks(Vector3 at, float seconds = 0.25f)
        {
            if (zapParticles == null) return;
            float size = Lent ? Mathf.Clamp(BorrowedLightMod.GS.StormSparks, 0f, 1f) : 1f;   // 0.11.14 (user): far less of it in the climb
            if (size <= 0f) return;
            GameObject p = Instantiate(zapParticles, at, Quaternion.identity);
            p.name = "BorrowedLight Sparks";
            p.SetActive(true);
            foreach (ParticleSystem ps in p.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Clear(true);
                if (size < 1f)
                {
                    ParticleSystem.MainModule main = ps.main;
                    ParticleSystem.MinMaxCurve each = main.startSize;
                    main.startSize = new ParticleSystem.MinMaxCurve(each.constantMin * size, each.constantMax * size);
                    ParticleSystem.ShapeModule shape = ps.shape;
                    shape.radius *= size;
                    ParticleSystem.EmissionModule rate = ps.emission;
                    rate.rateOverTimeMultiplier *= size * size;
                }
                ps.Play(true);
                Sort(ps.GetComponent<ParticleSystemRenderer>(), 9);
            }
            StartCoroutine(StopSoon(p, seconds));
        }

        private static IEnumerator StopSoon(GameObject p, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (p == null) yield break;
            foreach (ParticleSystem ps in p.GetComponentsInChildren<ParticleSystem>(true))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(p, 1.5f);
        }

        private static void Flash(Vector3 at, float z)
        {
            var go = new GameObject("BorrowedLight Bolt Flash");
            go.transform.position = new Vector3(at.x, at.y, z + 0.01f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ShieldAura.Soft();
            sr.color = new Color(Bolt.r, Bolt.g, Bolt.b, 0.8f);
            Sort(sr, 10);
            go.AddComponent<Fade>().Init(sr, 0.25f, 1.6f);
        }

        private void PlayCrackle(Vector3 at)
        {
            if (zapSounds.Count > 0)
            {
                AudioClip zap = zapSounds[Random.Range(0, zapSounds.Count)];
                if (zap != null) { Sfx.Play(zap, 0.9f); return; }   // flat (0.9.64): placed in the room it was faint
            }
            if (!lookedForSound || crackle == null)
            {
                bool first = !lookedForSound;
                lookedForSound = true;
                crackle = Resources.FindObjectsOfTypeAll<AudioClip>()
                    .Where(c => c != null)
                    .OrderBy(c => c.name.ToLower().Contains("zap") ? 0 : c.name.ToLower().Contains("lightning") ? 1 : c.name.ToLower().Contains("electr") ? 2 : 9)
                    .FirstOrDefault(c => { string n = c.name.ToLower(); return n.Contains("zap") || n.Contains("lightning") || n.Contains("electr"); });
                if (first || crackle != null)
                    BorrowedLightMod.Instance.Log($"Sage: the lightning's crackle: {(crackle != null ? crackle.name : "none loaded yet (Fog Canyon's lumaflies bring one)")}");
            }
            if (crackle != null) Sfx.Play(crackle, 0.8f);
        }

        // ---------------------------------------------------------------- scouting the game's own lightning

        // Names that mark the game's own lightning: Charged Lumaflies ("Zap Bug"), Uumuu ("Mega
        // Jellyfish") and their shocks, the Baldur Shell's shield.
        private static readonly string[] LightningWords = { "zap", "jelly", "lumafly", "lightning", "electr", "shock", "spark", "charged", "uumuu", "blocker", "baldur" };

        private static bool Lightningish(Transform t)
        {
            for (int i = 0; t != null && i < 4; i++, t = t.parent)   // the object or a near parent
            {
                string n = t.name.ToLower();
                if (LightningWords.Any(w => n.Contains(w))) return true;
            }
            return false;
        }

        private float nextSweep;

        /// <summary>
        /// Scouting runs in any save, not only a Borrowed Light run (0.9.19: a Randomizer run through the
        /// Archives logged nothing): it only writes to the log. Each room is searched when it loads,
        /// inactive objects too; and every 1.5 s whatever is showing, for effects spawned mid-fight.
        /// </summary>
        private void ScoutScene(UnityEngine.SceneManagement.Scene scene)
        {
            if (!BorrowedLightMod.GS.ScoutLightning || !scene.IsValid()) return;
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        if (Lightningish(t)) Scout(t.gameObject, scene.name);
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Sage: couldn't scout {scene.name}: {e.Message}"); }
        }

        private void SweepShowing()
        {
            if (!BorrowedLightMod.GS.ScoutLightning || Time.unscaledTime < nextSweep) return;
            nextSweep = Time.unscaledTime + 1.5f;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "?";
            try
            {
                foreach (tk2dSpriteAnimator a in FindObjectsOfType<tk2dSpriteAnimator>())
                    if (a != null && Lightningish(a.transform)) Scout(a.gameObject, scene + ", showing");
                foreach (Animator a in FindObjectsOfType<Animator>())
                    if (a != null && Lightningish(a.transform)) Scout(a.gameObject, scene + ", showing");
                foreach (ParticleSystem p in FindObjectsOfType<ParticleSystem>())
                    if (p != null && Lightningish(p.transform)) Scout(p.gameObject, scene + ", showing");
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Sage: scouting sweep failed: {e.Message}"); }
        }

        /// <summary>One object's look and sound into the log, once per object name and animation library.</summary>
        private void Scout(GameObject go, string where)
        {
            tk2dSpriteAnimator anim = go.GetComponent<tk2dSpriteAnimator>();
            Animator mecanim = go.GetComponent<Animator>();
            ParticleSystem particles = go.GetComponent<ParticleSystem>();
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            tk2dSprite tk = go.GetComponent<tk2dSprite>();
            AudioSource audio = go.GetComponent<AudioSource>();
            if (anim == null && mecanim == null && particles == null && sr == null && tk == null && audio == null) return;   // a plain holder

            string key = go.name + "|" + (anim != null && anim.Library != null ? anim.Library.name : "") + "|" + (sr != null && sr.sprite != null ? sr.sprite.name : "");
            if (!scouted.Add(key)) return;
            if (anim != null && anim.Library != null && !libraries.Contains(anim.Library)) libraries.Add(anim.Library);

            var parts = new List<string>();
            if (anim != null && anim.Library != null)
                parts.Add($"tk2d library {anim.Library.name}: " + string.Join(", ", anim.Library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name))
                    .Select(c => $"{c.name} ({c.frames?.Length ?? 0}f @{c.fps:0}{FirstSprite(c)})")));
            else if (tk != null && tk.Collection != null)
                parts.Add($"tk2d sprite {tk.Collection.spriteDefinitions[tk.spriteId].name}");
            if (mecanim != null && mecanim.runtimeAnimatorController != null)
                parts.Add("animator clips: " + string.Join(", ", mecanim.runtimeAnimatorController.animationClips.Select(c => $"{c.name} ({c.length:0.00}s)")));
            if (sr != null && sr.sprite != null) parts.Add($"sprite {sr.sprite.name} ({sr.sprite.texture?.name})");
            if (particles != null)
            {
                Renderer pr = go.GetComponent<ParticleSystemRenderer>();
                parts.Add($"particles (material {(pr != null && pr.sharedMaterial != null ? pr.sharedMaterial.name : "none")})");
            }
            if (audio != null && audio.clip != null) parts.Add($"sound {audio.clip.name}");
            BorrowedLightMod.Instance.Log($"Sage scout ({where}): {Path(go.transform)}{(go.activeInHierarchy ? "" : " (inactive)")}; {string.Join("; ", parts)}");
        }

        private static string FirstSprite(tk2dSpriteAnimationClip c)
        {
            if (c.frames == null || c.frames.Length == 0 || c.frames[0].spriteCollection == null) return "";
            var defs = c.frames[0].spriteCollection.spriteDefinitions;
            int id = c.frames[0].spriteId;
            return id >= 0 && id < defs.Length ? $", {defs[id].name}" : "";
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;

        // ---------------------------------------------------------------- drawn bolts

        /// <summary>A jagged bolt between two points that flickers into new shapes, then fades.</summary>
        private sealed class BoltLine : MonoBehaviour
        {
            private LineRenderer line;
            private Vector3 a, b;
            private float age;
            private const float Life = 0.18f;
            private const int Points = 10;

            public void Init(Vector3 from, Vector3 to, Color color)
            {
                a = from; b = to;
                line = gameObject.AddComponent<LineRenderer>();
                line.positionCount = Points;
                line.useWorldSpace = true;
                line.material = new Material(Shader.Find("Sprites/Default"));
                line.startColor = color;
                line.endColor = color;
                line.startWidth = 0.14f;
                line.endWidth = 0.06f;
                line.numCapVertices = 2;
                Renderer h = HeroController.instance != null ? HeroController.instance.GetComponent<MeshRenderer>() : null;
                if (h != null) { line.sortingLayerID = h.sortingLayerID; line.sortingOrder = h.sortingOrder + 11; }
                Jag();
            }

            private void Jag()
            {
                Vector3 dir = b - a;
                Vector3 side = new Vector3(-dir.y, dir.x, 0f).normalized;
                float spread = Mathf.Clamp(dir.magnitude * 0.12f, 0.15f, 0.6f);
                for (int i = 0; i < Points; i++)
                {
                    float t = i / (float)(Points - 1);
                    float off = (i == 0 || i == Points - 1) ? 0f : Random.Range(-spread, spread) * Mathf.Sin(t * Mathf.PI);
                    line.SetPosition(i, Vector3.Lerp(a, b, t) + side * off);
                }
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= Life) { Destroy(gameObject); return; }
                Jag();
                float k = 1f - age / Life;
                Color c = line.startColor; c.a = k;
                line.startColor = c; line.endColor = c;
                line.widthMultiplier = 0.6f + 0.4f * k;
            }
        }

        /// <summary>A sprite that swells a little and fades out, then is gone.</summary>
        private sealed class Fade : MonoBehaviour
        {
            private SpriteRenderer sr;
            private float life, age, size;
            private Color start;

            public void Init(SpriteRenderer r, float seconds, float scale)
            {
                sr = r; life = seconds; size = scale; start = r.color;
                transform.localScale = Vector3.one * size;
            }

            private void Update()
            {
                age += Time.deltaTime;
                if (age >= life) { Destroy(gameObject); return; }
                float k = age / life;
                sr.color = new Color(start.r, start.g, start.b, start.a * (1f - k));
                transform.localScale = Vector3.one * size * (1f + 0.5f * k);
            }
        }
    }
}

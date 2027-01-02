using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BorrowedLight.Blessings;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// Where a Sage practises (0.11.26, user): once the climb is done, Dirtmouth's right exit leads here in its place. It's Kingdom's
    /// Edge's own room with the training dummy, next to Oro's hut (Deepnest_East_16), as the game has it but for a few things:
    ///
    /// - The dummy counts as a foe. The game's is only a prop: lightning passes it by, a spell on it counts for no chain and the nail
    ///   gets no soul of it. Here it has a foe's health, which is full again a moment after every blow.
    ///   To touch it is to be hurt, as by a foe, though it costs no mask (0.11.27, user): Storm Cloak turns it back, and a chain breaks.
    /// - A stump of Lurien's, as in the climb's first room: each blow of the nail on it stores one of Resonance's charges. It does
    ///   only that (0.11.27, user): there's nothing on the nail afterwards to add to the next blow.
    /// - The soul totem at the room's far end never runs dry.
    /// - Godhome's round switch, right of the dummy, starts everything over (0.11.28, user): no wait for Storm Cloak.
    /// - The floor holds (user), and nothing comes to the dummy's aid: in the game, its 25th blow calls two giant hoppers.
    ///
    /// It isn't a course: nothing is at stake, and Save and Quit is allowed as in town.
    /// </summary>
    internal static class TrainingGround
    {
        public const string Scene = "Deepnest_East_16";
        private const string Gate = "left1", TownGate = "right1";
        private const float StumpX = 17.9f;
        private const float SwitchX = 42f, SwitchSize = 0.7f;   // in the hollow of the floor that holds, as far from the dummy as the stump is
        internal const float Floor = 3f;

        private static LocalSettings LS => BorrowedLightMod.LS;
        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Training ground: " + s);
        private static void Warn(string s) => BorrowedLightMod.Instance.LogWarn("Training ground: " + s);

        /// <summary>Whether Dirtmouth's right exit leads here now: a Sage who has made the climb. Dev mode can have the climb again.</summary>
        public static bool Open => LS != null && LS.IsBorrowedLight && LS.RightFavor && BlessingRules.Current?.Id == "Sage"
                                   && GS.StormCourse && GS.StormTraining && !(GS.DevMode && GS.StormAgain);

        /// <summary>The Knight is here, or on the way.</summary>
        public static bool Here { get; private set; }

        public static void Hook()
        {
            // It can't fall. Its health comes back by itself (PracticeDummy), but not before whoever asks what a blow did has asked.
            On.HealthManager.Die += (orig, self, direction, type, ignore) =>
            {
                PracticeDummy d = self != null ? self.GetComponent<PracticeDummy>() : null;
                if (d != null) { d.Mend(); return; }
                orig(self, direction, type, ignore);
            };
            On.HealthManager.Hit += (orig, self, hit) =>
            {
                orig(self, hit);
                if (Here && self != null) self.GetComponent<PracticeDummy>()?.Struck(hit);
            };
            On.HeroController.TakeDamage += (orig, self, go, side, amount, hazard) =>
            {
                if (!Here || go == null || go.GetComponentInParent<PracticeDummy>() == null) { orig(self, go, side, amount, hazard); return; }
                Touched(orig, self, go, side, amount, hazard);
            };
        }

        /// <summary>
        /// The Knight has run into the dummy (0.11.27, user): everything a foe's touch does, the sound, the stagger and the broken
        /// chain, except what it takes. The game has a switch of its own for that. If Storm Cloak turns it back, none of it happens.
        /// </summary>
        private static void Touched(On.HeroController.orig_TakeDamage orig, HeroController self, GameObject go, GlobalEnums.CollisionSide side, int amount, int hazard)
        {
            PlayerData pd = PlayerData.instance;
            // What keeps a blow off the Knight keeps the chain whole too, as it does with a foe: Baldur Shell and Carefree Melody.
            bool shelled = pd != null && self.cState.focusing && pd.GetBool(nameof(PlayerData.equippedCharm_5)) && pd.GetInt(nameof(PlayerData.blockerHits)) > 0;
            bool sung = self.carefreeShield != null && self.carefreeShield.activeSelf;
            bool hurt = false, before = self.takeNoDamage;
            HeroController.TakeDamageEvent felt = () => hurt = true;
            self.OnTakenDamage += felt;
            self.takeNoDamage = true;
            try { orig(self, go, side, amount, hazard); }
            finally
            {
                self.takeNoDamage = before;
                self.OnTakenDamage -= felt;
            }
            if (!hurt || shelled || !sung && self.carefreeShield != null && self.carefreeShield.activeSelf) return;
            Log("the Knight ran into the dummy: no mask lost");
            QuickenedMind.Hurt("the Knight ran into the dummy");
        }

        /// <summary>Everything as it is when the Knight is at their best and has done nothing yet: the Cloak ready, full soul and masks, no chain and no charges.</summary>
        public static void StartOver()
        {
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            if (hero == null || pd == null) return;
            float waited = SageLightningArts.CloakCooldownLeft;
            SageLightningArts.Fresh();
            QuickenedMind.Fresh();
            hero.MaxHealth();
            hero.AddMPCharge(pd.GetInt(nameof(PlayerData.maxMP)) + pd.GetInt(nameof(PlayerData.MPReserveMax)));
            Log($"started over: the Cloak is ready{(waited > 0f ? $" ({waited:0} s early)" : "")}, soul and masks are full, the chain and its charges are gone");
        }

        /// <summary>The way out of town, turned here.</summary>
        public static void Go(GameManager.SceneLoadInfo info)
        {
            // As the game has it at first: the floor unbroken, the totem full.
            SceneData data = SceneData.instance;
            if (data != null)
            {
                data.persistentBoolItems.RemoveAll(p => p.sceneName == Scene);
                data.persistentIntItems.RemoveAll(p => p.sceneName == Scene);
            }
            BorrowedLightMod.RespawnAtHomeBench();
            OpenLift();
            Here = true;
            info.SceneName = Scene;
            info.EntryGateName = Gate;
            Log("the right exit leads here, now that the climb is done");
        }

        /// <summary>Dirtmouth's lift, up to this exit: its lever is beside the exit, and whoever came this far is taken to have thrown it (user).</summary>
        public static void OpenLift()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || pd.GetBool(nameof(PlayerData.mineLiftOpened))) return;
            pd.SetBool(nameof(PlayerData.mineLiftOpened), true);
            Log("Dirtmouth's lift runs from now on");
        }

        public static void OnRoomEntered(string scene)
        {
            if (!Here) return;
            if (scene != Scene || LS.LoopActive || ChallengeRun.Active) { Here = false; return; }
            Scene s = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene == s))
            {
                if (tp.name == Gate) { tp.targetScene = LoopChain.HubScene; tp.entryPoint = TownGate; continue; }
                Collider2D way = tp.GetComponent<Collider2D>();   // under the floor that holds
                if (way != null) way.enabled = false;
            }
            GameObject[] roots = s.GetRootGameObjects();
            GameObject Root(string n) => roots.FirstOrDefault(g => g.name == n);

            // The floor: its machines are what break it. Without them it's floor.
            GameObject floor = Root("Quake Floor");
            if (floor == null) Warn("no floor to make fast");
            else
            {
                foreach (PlayMakerFSM f in floor.GetComponents<PlayMakerFSM>()) f.enabled = false;
                BoxCollider2D solid = floor.GetComponent<BoxCollider2D>();
                if (solid != null) { solid.enabled = true; solid.isTrigger = false; }
            }

            GameObject hoppers = Root("Giant Hopper Summon"), dummy = Root("Training Dummy"), totem = roots.FirstOrDefault(g => g.name.StartsWith("Soul Totem"));
            if (dummy == null) Warn("no dummy here");
            else dummy.AddComponent<PracticeDummy>().Begin(hoppers != null ? hoppers.GetComponentsInChildren<HealthManager>(true).FirstOrDefault() : null);
            if (hoppers != null) hoppers.SetActive(false);
            if (totem == null) Warn("no soul totem here");
            else totem.AddComponent<EndlessTotem>();

            StormEye stump = StormEye.Stump(s, "the training ground", StumpX, Floor, 0.72f, 0.05f);
            if (stump == null) Warn("no stump to charge at");
            bool button = FreshSwitch.Make(s, SwitchX, Floor, SwitchSize);
            Log($"ready: {(dummy != null ? $"the dummy at {dummy.transform.position.x:0.0}" : "no dummy")}, a stump at {StumpX:0.0}, {(totem != null ? $"the totem at {totem.transform.position.x:0.0}" : "no totem")}, {(button ? $"the switch at {SwitchX:0.0}" : "no switch")}");
        }
    }

    /// <summary>The game's training dummy, with a foe's health, so that all the Sage's powers see it.</summary>
    internal sealed class PracticeDummy : MonoBehaviour
    {
        // Under what counts as a big foe (SageStunBigHp), so that Dash Slash's bolt holds it as long as an ordinary one.
        private const int Full = 290;
        private static readonly string[] Lent =
        {
            "audioPlayerPrefab", "regularInvincibleAudio", "blockHitPrefab", "strikeNailPrefab", "slashImpactPrefab", "fireballHitPrefab",
            "sharpShadowImpactPrefab", "corpseSplatPrefab", "enemyDeathSwordAudio", "enemyDamageAudio", "smallGeoPrefab", "mediumGeoPrefab",
            "largeGeoPrefab", "enemyType",
        };

        private HealthManager health;
        private PlayMakerFSM sways;

        /// <param name="like">A foe to take the sights and sounds of a blow from: without them a blow would fail half way.</param>
        public void Begin(HealthManager like)
        {
            sways = GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Hit");
            if (sways != null)
            {
                FsmInt left = sways.FsmVariables.FindFsmInt("Hits");
                if (left != null) left.Value = 100000000;   // until it calls for help
            }
            if (like == null) { BorrowedLightMod.Instance.LogWarn("Training ground: no foe to take a blow's looks from; the dummy stays a prop"); return; }
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            health = gameObject.AddComponent<HealthManager>();
            foreach (string n in Lent)
            {
                FieldInfo f = typeof(HealthManager).GetField(n, any);
                if (f != null) f.SetValue(health, f.GetValue(like));
                else BorrowedLightMod.Instance.LogWarn($"Training ground: a foe's health has no {n}");
            }
            health.hp = Full;
            // Its body hurts as a foe's does (0.11.27, user); what that costs is TrainingGround.Touched's to say.
            // As high as the game's own shape for it, which stops over a standing Knight's head (0.11.28, user: until then it reached
            // the floor, and nobody could run or dash under). It hangs from a pole: only a jump meets it.
            // On the layer of a foe's attacks, which the Knight's own don't meet: a blow would land twice.
            BoxCollider2D own = GetComponent<BoxCollider2D>();
            float top = own != null ? own.bounds.max.y : transform.position.y + 1.3f, foot = own != null ? own.bounds.min.y : transform.position.y - 2f;
            var body = new GameObject("BorrowedLight Dummy Body") { layer = 22 };
            body.SetActive(false);
            body.transform.SetParent(transform, false);
            body.transform.position = new Vector3(transform.position.x, (foot + top) / 2f, transform.position.z);
            var box = body.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.4f, top - foot);
            DamageHero hurts = body.AddComponent<DamageHero>();
            hurts.damageDealt = 1;
            hurts.hazardType = 1;
            body.SetActive(true);
            // A foe's health shows its own flash where it's struck: the dummy's would be a second.
            if (sways != null)
                foreach (FsmState st in sways.FsmStates.Where(x => x.Name == "Get Damager Parameters"))
                    foreach (SpawnObjectFromGlobalPool a in st.Actions.OfType<SpawnObjectFromGlobalPool>()) a.Enabled = false;
        }

        public void Mend() { if (health != null) health.hp = Full; }

        // After everything that asks, in the same frame, how much was left.
        private void LateUpdate() { if (health != null && health.hp != Full) health.hp = Full; }

        /// <summary>Lightning touches nothing, so the dummy doesn't feel it by itself: it's knocked about all the same.</summary>
        public void Struck(HitInstance hit) { if (hit.AttackType == AttackTypes.Spell && isActiveAndEnabled) StartCoroutine(Sway(Mathf.Cos(hit.Direction * Mathf.Deg2Rad) >= 0f)); }

        private IEnumerator Sway(bool right)
        {
            yield return null;
            if (sways != null && sways.enabled && sways.ActiveStateName == "Idle") sways.SetState(right ? "Heavy R" : "Heavy L");
        }
    }

    /// <summary>
    /// Godhome's round switch (GG_Atrium_Roof's), as the game has it: the nail knocks its orb down into the socket, where it lights.
    /// There it opens a way once and stays down. Here it starts the practice over, and the orb comes back up.
    /// </summary>
    internal sealed class FreshSwitch : MonoBehaviour
    {
        private const float Foot = 2.52f, Lit = 1.4f;   // its picture's foot, below its middle; how long the orb stays down
        private const float Sunk = 0.5f;   // the snow there dips that far under the floor

        private PlayMakerFSM machine;
        private tk2dSpriteAnimator looks;
        private bool down;
        private float at;

        public static bool Make(Scene scene, float x, float floor, float size)
        {
            if (StormCourse.SwitchTemplate == null) { BorrowedLightMod.Instance.LogWarn("Training ground: Godhome's switch didn't load; no fresh start"); return false; }
            GameObject go = Instantiate(StormCourse.SwitchTemplate);
            go.name = "BorrowedLight Fresh Switch";
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            foreach (PersistentBoolItem p in go.GetComponentsInChildren<PersistentBoolItem>(true)) DestroyImmediate(p);   // it isn't to be remembered as struck
            go.transform.localScale = new Vector3(size, size, 1f);
            go.transform.position = new Vector3(x, floor - Sunk + Foot * size, 0.02f);
            var s = go.AddComponent<FreshSwitch>();
            foreach (PlayMakerFSM f in go.GetComponents<PlayMakerFSM>())
                if (f.FsmName == "Switch Control") s.machine = f; else f.enabled = false;   // the other drops a platform in Godhome
            s.looks = go.GetComponent<tk2dSpriteAnimator>();
            go.SetActive(true);
            return s.machine != null;
        }

        private void Update()
        {
            if (machine == null) return;
            string state = machine.ActiveStateName;
            if (!down)
            {
                if (state != "Hit") return;
                down = true;
                at = Time.time;
                TrainingGround.StartOver();
            }
            else if (state == "Open" && Time.time - at > Lit)
            {
                down = false;
                if (looks != null) looks.Play("Lever Idle");
                machine.SetState("Idle");
            }
        }
    }

    /// <summary>A soul totem that's always full.</summary>
    internal sealed class EndlessTotem : MonoBehaviour
    {
        private FsmInt left;

        private void Start() => left = GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "soul_totem")?.FsmVariables.FindFsmInt("Value");

        private void Update() { if (left != null && left.Value < 5) left.Value = 5; }
    }
}

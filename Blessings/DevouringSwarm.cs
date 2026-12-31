using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Guardians;
using BorrowedLight.Run;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Devouring Swarm (0.9.103), the Brood's own tithe: the children must feed on foes, or starve.
    ///
    /// Hatchlings no longer burst: when one's hit lands (the same damage), it bites instead, with
    /// Divine's eating, and goes back to hovering by the Knight for as long as the Womb takes to
    /// make a new one (4 s), out of the fight. Each child grows paler as it goes unfed in a descent;
    /// about 45 s without feeding and it starves. A starved hatchling curls up and travels with
    /// the Knight, and still counts against the Womb's 4. Grimmchild feeds when its flameball
    /// lands; starved, it drops a level instead (at level 1 it no longer shoots, so no longer
    /// feeds). From 0.10.2 a bite puts back 30 s instead of filling a child: 60 s at most (0.10.3; 90 in
    /// 0.10.2), and a new or woken one starts with 30. Mitosis twins starve too. From 0.9.104 a child nearly starved pulses red, faster as
    /// it nears the end, and a starved hatchling leaves the world for the starved queue, a column
    /// of charm icons at the left of the screen in the order they'll wake (SwarmQueueHud).
    ///
    /// Hold Dream Nail + Down to wake the starved, one at a time, at Focus's pace and price (33
    /// soul each; Quick and Deep Focus change the pace), in the equipped charm row's order:
    /// a hatchling comes back beside the Knight (its hatching), Grimmchild returns to the highest
    /// level it reached.
    ///
    /// The hatchling's mind is the game's KnightHatchling script (0.9.102's log): while a child
    /// rests or sleeps, that script and its damager are switched off and this moves it instead.
    /// Starved hatchlings are carried from room to room (and in the save, by count).
    /// </summary>
    internal sealed class DevouringSwarm : MonoBehaviour
    {
        private const int Womb = 22, Weaver = 39, Grimm = 40;
        public const float SleepBeforeFade = 0.5f, FadeTime = 0.7f;   // a starved child's rest on the floor, then its fade (0.9.106)
        private static int missedHits;
        public const int ReviveCost = 33;
        private static readonly Color Pale = new Color(0.6f, 0.62f, 0.7f, 0.8f);
        internal static Color PaleColour => Pale;

        /// <summary>
        /// Grimm's tent while a nursed Grimmchild is shown there at its level in its old body
        /// (0.9.130): its twin isn't made again in that room (it would pop to its level mid-scene);
        /// the next room does it. Cleared on leaving.
        /// </summary>
        internal static string HoldLooks;

        private static DevouringSwarm instance;
        internal static readonly List<float> Carried = new List<float>();   // originals' hunger at the last room change
        internal static int PendingStarved = -1;                           // from the save, for the session's first hatchlings
        internal static readonly List<float> TwinCarried = new List<float>();   // Mitosis twins' too (0.9.110)
        internal static int PendingTwinStarved = -1;
        internal static float LastRoomChange = -10f;

        /// <summary>
        /// A child made in a new room takes up the hunger of one that left the last (the hungriest
        /// first, so the starved stay starved), or, at a session's start, a starved one from the save.
        /// </summary>
        internal static float TakeHunger(List<float> carried, ref int pending, out bool inherited)
        {
            ForThisRun();
            inherited = carried.Count > 0 || pending > 0;
            if (carried.Count > 0) { float most = carried.Max(); carried.Remove(most); return most; }
            if (pending > 0) { pending--; return StarveTime; }
            return Fresh;
        }

        private static int carriedFor;

        /// <summary>What's carried belongs to one run: another save loaded in the same session starts from its own count of the starved.</summary>
        private static void ForThisRun()
        {
            int run = BorrowedLightMod.LS?.RunSeed ?? 0;
            if (run == carriedFor) return;
            if (carriedFor != 0)
            {
                Carried.Clear(); TwinCarried.Clear(); SwarmWeaver.Carried.Clear(); SwarmWeaver.TwinCarried.Clear();
                PendingStarved = BorrowedLightMod.LS?.SwarmStarved ?? 0;
                PendingTwinStarved = BorrowedLightMod.LS?.SwarmTwinStarved ?? 0;
                SwarmWeaver.PendingStarved = BorrowedLightMod.LS?.SwarmWeaverStarved ?? 0;
                SwarmWeaver.PendingTwinStarved = BorrowedLightMod.LS?.SwarmWeaverTwinStarved ?? 0;
            }
            carriedFor = run;
        }

        /// <summary>A child gone, its hunger kept for the next of its kind to come; never more than there can be of them.</summary>
        internal static void Keep(List<float> carried, float hunger, int most)
        {
            ForThisRun();
            carried.Add(hunger);
            while (carried.Count > most) carried.Remove(carried.Min());
        }

        internal const float HeirWithin = 8f;   // seconds after it came that a child may still take up another's hunger
        private static int handed;

        /// <summary>
        /// 0.10.4 (user): a charm taken off and put back on gave its children anew, fed, for no soul (and a new set of
        /// weaverlings comes with any change of charms at all). For the log: what was kept.
        /// </summary>
        internal static void Handed(string who, float hunger, bool heir)
        {
            if (handed++ < 12) BorrowedLightMod.Instance.Log($"Swarm: {who} went with a change of charms, {(hunger >= StarveTime ? "starved" : $"{StarveTime - hunger:0} s from starving")}; " +
                (heir ? "the one that came in its place is the same" : "the next to come will be the same"));
        }

        /// <summary>
        /// Gone with the room it was in: recycled as the room unloads, or (a follower's twin) going a
        /// moment after its original did as the next room loads.
        /// </summary>
        internal static bool LeavingRoom()
        {
            GameManager gm = GameManager.instance;
            if (gm == null) return false;
            return gm.gameState != GlobalEnums.GameState.PLAYING || (HeroController.instance?.cState.transitioning ?? false)
                || Time.unscaledTime - LastRoomChange < 1.5f;
        }
        // Each Grimmchild its own hunger (0.9.111): [0] the one by the Knight, [1] its Mitosis twin.
        private static readonly float[] grimmHunger = { -1f, -1f };   // below 0: not begun, so Fresh
        private static readonly float[] grimmPulse = new float[2];
        private static readonly int[] grimmCried = new int[2];
        public static float ReviveProgress;                                // 0..1 through waking the queue's first
        public static bool JustWoke;                                       // for the queue: its first left by waking
        private static bool loggedFeed;

        private static readonly List<PlayMakerFSM> grimms = new List<PlayMakerFSM>();
        private readonly HashSet<int> patched = new HashSet<int>();
        private float nextLook, nextGrimmCheck;
        private bool reviving;
        /// <summary>Dream Nail + Down held, and a child being woken (0.10.8).</summary>
        internal static bool Reviving => instance != null && instance.reviving;
        private float reviveTime;

        public static bool Active => BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && Tithes.IsOn(Tithes.DevouringSwarm);
        /// <summary>
        /// 0.9.299 (user): no hunger while the Knight isn't the player's to move: talking, scenes, a bench, menus,
        /// going through doors, set down after a hazard (one starved through the Snail Shaman's 16 seconds). What the
        /// player does with the Knight still counts: focus, spells, nail arts, the Dream Nail, Crystal Heart, waking a child.
        /// </summary>
        internal static bool ControlTaken
        {
            get
            {
                if (takenFrame == Time.frameCount) return taken;   // every child asks, every frame
                takenFrame = Time.frameCount;
                return taken = LookTaken();
            }
        }

        private static int takenFrame = -1;
        private static bool taken;
        private static HeroController machinesOf;
        private static PlayMakerFSM[] ownMachines = new PlayMakerFSM[0];
        private static readonly HashSet<string> OwnMachines = new HashSet<string> { "Spell Control", "Nail Arts", "Dream Nail", "Superdash" };

        private static bool LookTaken()
        {
            HeroController hero = HeroController.instance;
            GameManager gm = GameManager.instance;
            if (hero == null || gm == null || gm.gameState != GlobalEnums.GameState.PLAYING) return true;
            if (hero.cState.transitioning || hero.cState.dead || hero.cState.hazardDeath || hero.cState.hazardRespawning) return true;
            if (PlayerData.instance != null && PlayerData.instance.atBench) return true;
            if (hero.acceptingInput && !hero.controlReqlinquished) return false;
            if (instance != null && instance.reviving) return false;
            if (hero.cState.superDashing || hero.cState.superDashOnWall) return false;
            if (machinesOf != hero) { machinesOf = hero; ownMachines = hero.GetComponents<PlayMakerFSM>().Where(f => OwnMachines.Contains(f.FsmName)).ToArray(); }
            foreach (PlayMakerFSM f in ownMachines)
                if (f != null && f.enabled && f.ActiveStateName != "Inactive" && f.ActiveStateName != "Init" && f.ActiveStateName != "Pause" && !string.IsNullOrEmpty(f.ActiveStateName)) return false;
            return true;
        }

        private float heldFor;
        private string heldIn;
        private static int heldLogs;

        /// <summary>How long hunger was held each time, for the log (2 s or more; the first 40 of a session).</summary>
        private void NoteHeld()
        {
            string here = GameManager.instance != null ? GameManager.instance.sceneName : null;
            if (InDescent && ControlTaken) { if (heldFor <= 0f) heldIn = here; heldFor += Time.deltaTime; return; }
            if (heldFor >= 2f && heldLogs++ < 40) BorrowedLightMod.Instance.Log($"Swarm: hunger held for {heldFor:0.0} s in {heldIn} (the Knight wasn't the player's to move)");
            heldFor = 0f;
        }

        /// <summary>
        /// Hunger grows only in a loop's rooms: from the drop down the well until the guardian falls;
        /// never in Dirtmouth, the plaza or its stalls (all between loops), nor on the walk home.
        /// </summary>
        /// <summary>A sleeping child's colour as it fades: the starved pale, going clear.</summary>
        internal static Color Asleep(float fade) => new Color(Pale.r, Pale.g, Pale.b, Pale.a * (1f - Mathf.Clamp01(fade)));

        public static bool Hungering => InDescent && !ControlTaken;
        private static bool InDescent => Active && BorrowedLightMod.LoopIsRunning() && !BorrowedLightMod.LS.GuardianDefeated
            && GameManager.instance != null && GameManager.instance.sceneName != LoopChain.HubScene;
        /// <summary>A child's hunger runs from 0 (full) to this (starved), in seconds.</summary>
        public static float StarveTime => Mathf.Max(5f, BorrowedLightMod.GS.SwarmFullFor);

        /// <summary>The hunger of a new or woken child: only part full (0.10.2), so gorging is earned and nothing starts easier than before.</summary>
        internal static float Fresh => Mathf.Clamp(StarveTime - BorrowedLightMod.GS.SwarmNewFor, 0f, StarveTime - 1f);

        /// <summary>A bite's worth taken off a child's hunger (0.10.2: 30 s, up to full; before, any bite filled it).</summary>
        internal static float AfterBite(float hunger) => Mathf.Max(0f, hunger - Mathf.Max(1f, BorrowedLightMod.GS.SwarmBiteBuys));

        /// <summary>For the colours: how near starving, 0..1 over the last SwarmPaleOver seconds, whatever a full child has.</summary>
        internal static float Nearness(float hunger)
        {
            float last = Mathf.Max(5f, BorrowedLightMod.GS.SwarmPaleOver);
            return Mathf.Clamp01(1f - (StarveTime - hunger) / last);
        }

        // ---- The hungry's cry (0.10.2) ----

        private static float lastCry = -10f;
        private static AudioClip cry;
        private static bool cryLooked;
        private static int cries;

        /// <summary>
        /// 0.10.2 (user: the red flashing is hard to see in dark or misty themes): a child cries out as its flashing starts,
        /// and again, higher, close to the end. Children who get there together share one cry. Told again only once fed back
        /// above the mark.
        /// </summary>
        internal static void Cry(float hunger, ref int cried, string who)
        {
            float left = StarveTime - hunger;
            GlobalSettings gs = BorrowedLightMod.GS;
            int now = left <= gs.SwarmCryAgainAt ? 2 : left <= gs.SwarmCryAt ? 1 : 0;
            if (now <= cried) { cried = now; return; }
            if (!Hungering) return;
            cried = now;
            if (gs.SwarmCryVolume <= 0f || Time.time - lastCry < 1.5f) return;
            lastCry = Time.time;
            if (cry == null && !cryLooked)
            {
                cryLooked = true;
                AudioClip[] loaded = Resources.FindObjectsOfTypeAll<AudioClip>();
                cry = loaded.FirstOrDefault(c => c != null && c.name == gs.SwarmCrySound) ?? loaded.FirstOrDefault(c => c != null && c.name == "hatchling_charge");
                if (cry == null) BorrowedLightMod.Instance.LogWarn($"Swarm: no {gs.SwarmCrySound} sound loaded for the hungry's cry");
                else if (cry.name != gs.SwarmCrySound) BorrowedLightMod.Instance.LogWarn($"Swarm: no {gs.SwarmCrySound} sound loaded; the hungry cry with {cry.name}");
            }
            if (cry == null) return;
            if (instance != null) instance.StartCoroutine(Yips(now == 2 ? 3 : 2, gs.SwarmCryPitch * (now == 2 ? 1.15f : 1f), gs.SwarmCryVolume));
            if (cries++ < 12) BorrowedLightMod.Instance.Log($"Swarm: {who} cries out, {left:0} s from starving");
        }

        private static System.Collections.IEnumerator Yips(int times, float pitch, float volume)
        {
            for (int i = 0; i < times; i++)
            {
                Sfx.PlayPitched(cry, volume, pitch, 0.35f);
                yield return new WaitForSeconds(0.2f);
            }
        }

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Devouring Swarm");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DevouringSwarm>();
            go.AddComponent<SwarmQueueHud>();
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => LastRoomChange = Time.unscaledTime;
            // A hatchling's damager runs down its list of foes touched, hitting each; a foe that dies
            // of the hit leaves the list mid-run and the game's loop throws (0.9.105's log, in Gruz
            // Mother's arena). With bites, hatchlings live through their hits, so it shows up more.
            // The rest of that run is skipped, as the throw did anyway; only hatchlings' damagers.
            On.DamageEnemies.FixedUpdate += (orig, self) =>
            {
                try { orig(self); }
                catch (ArgumentOutOfRangeException) when (self != null && self.GetComponentInParent<KnightHatchling>() != null)
                {
                    missedHits++;
                    if (missedHits == 1 || missedHits % 50 == 0)
                        BorrowedLightMod.Instance.Log($"Swarm: a hatchling's foe died mid-hit; the rest of that hit skipped ({missedHits} so far)");
                }
            };
        }

        /// <summary>The starved, for the Blessing page: hatchlings and Grimmchild's lost levels.</summary>
        public static string Summary()
        {
            if (!Active) return null;
            int hatch = SwarmHatchling.All.Count(h => h != null && h.Starved);
            int weave = SwarmWeaver.All.Count(w => w != null && w.Starved);
            int lost = GrimmStarvedCount();
            if (hatch == 0 && weave == 0 && lost == 0) return null;
            var parts = new List<string>();
            if (hatch > 0) parts.Add($"{hatch} hatchling{(hatch == 1 ? "" : "s")} starved");
            if (weave > 0) parts.Add($"{weave} weaverling{(weave == 1 ? "" : "s")} starved");
            for (int slot = 0; slot < 2; slot++)
            {
                if (!GrimmStarved(slot)) continue;
                string who = slot == 0 ? "Grimmchild" : "its twin";
                parts.Add(GrimmAsleep(slot) ? $"{who} asleep" : $"{who} {Down(slot)} level{(Down(slot) == 1 ? "" : "s")} down");
            }
            return $"Devouring Swarm: {string.Join(", ", parts.ToArray())}; hold Dream Nail + Down to wake ({ReviveCost} soul each)";
        }

        private void Update()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            HeroController hero = HeroController.instance;
            if (Time.unscaledTime >= nextGrimmCheck) { nextGrimmCheck = Time.unscaledTime + 1f; GuardianRewards.CheckGrimmchild(); CheckGrimmTwin(); }
            if (!Active)
            {
                if (reviving) StopRevive(hero, "the tithe is off");
                // A trial's end (or another run): everything the Swarm took is given back.
                if (ls != null && (ls.SwarmGrimmLost > 0 || ls.SwarmStarved > 0 || ls.SwarmWeaverStarved > 0
                    || ls.SwarmTwinStarved > 0 || ls.SwarmWeaverTwinStarved > 0))
                {
                    ls.SwarmStarved = ls.SwarmWeaverStarved = ls.SwarmTwinStarved = ls.SwarmWeaverTwinStarved = 0;
                    Carried.Clear();
                    TwinCarried.Clear();
                    SwarmWeaver.Carried.Clear();
                    SwarmWeaver.TwinCarried.Clear();
                    PendingStarved = PendingTwinStarved = -1;
                    SwarmWeaver.PendingStarved = SwarmWeaver.PendingTwinStarved = -1;
                    if (ls.SwarmGrimmLost > 0) RestoreGrimm();
                    BorrowedLightMod.Instance.Log("Swarm: off; the starved are given back");
                }
                if (grimmHunger[0] >= 0f || grimmHunger[1] >= 0f || grimms.Count > 0)
                {
                    grimmHunger[0] = grimmHunger[1] = -1f;
                    foreach (PlayMakerFSM g in grimms) { tk2dSprite s = g != null ? g.GetComponent<tk2dSprite>() : null; if (s != null) s.color = Color.white; }
                    grimms.Clear();
                    patched.Clear();
                }
                return;
            }
            // Saves from before 0.9.128 kept a starved Grimmchild as one flag (before 0.9.111, a count):
            // a level down, or asleep if that would leave it unable to hunt.
            if (ls.SwarmGrimmLost > 0 && !ls.SwarmGrimmStarved && !ls.SwarmGrimmTwinStarved && GrimmStarvedCount() == 0)
            {
                ls.SwarmGrimmStarved = true;
                ls.SwarmGrimmTwinStarved = ls.SwarmGrimmLost > 1;
            }
            for (int slot = 0; slot < 2; slot++)
            {
                bool old = slot == 0 ? ls.SwarmGrimmStarved : ls.SwarmGrimmTwinStarved;
                if (!old) continue;
                if (slot == 0) ls.SwarmGrimmStarved = false; else ls.SwarmGrimmTwinStarved = false;
                if (GuardianRewards.FullLevel() - 1 >= 2) SetDown(slot, Down(slot) + 1); else SetAsleep(slot, true);
                ls.SwarmGrimmLost = GrimmStarvedCount();
            }
            if (PendingStarved < 0) PendingStarved = ls.SwarmStarved;
            if (PendingTwinStarved < 0) PendingTwinStarved = ls.SwarmTwinStarved;
            if (SwarmWeaver.PendingStarved < 0) SwarmWeaver.PendingStarved = ls.SwarmWeaverStarved;
            if (SwarmWeaver.PendingTwinStarved < 0) SwarmWeaver.PendingTwinStarved = ls.SwarmWeaverTwinStarved;
            if (hero == null) return;

            if (Time.unscaledTime >= nextLook) { nextLook = Time.unscaledTime + 0.25f; Look(); }
            NoteHeld();
            TickGrimm();
            TickRevive(hero);
        }

        private readonly HashSet<int> looked = new HashSet<int>();
        private string lookedRoom;

        /// <summary>Every hatchling gets its keeper; every Grimmchild's shot is watched (twins too).</summary>
        private void Look()
        {
            foreach (KnightHatchling kh in FindObjectsOfType<KnightHatchling>())
                if (kh != null && kh.GetComponent<SwarmHatchling>() == null) kh.gameObject.AddComponent<SwarmHatchling>();

            grimms.RemoveAll(f => f == null);
            // Each machine is looked at once a room (0.9.131: all of them, four times a second, each
            // name read anew, added to the stutter).
            string room = GameManager.instance != null ? GameManager.instance.sceneName : "";
            if (room != lookedRoom || looked.Count > 4000) { lookedRoom = room; looked.Clear(); }
            foreach (PlayMakerFSM f in FindObjectsOfType<PlayMakerFSM>())
            {
                if (f == null || !looked.Add(f.GetInstanceID()) || f.FsmName != "Control") continue;
                // Weaversong's weaverlings (0.9.106), twins too: their "Control" has an "Enemy Launch?".
                if (f != null && f.FsmName == "Control" && f.GetComponent<SwarmWeaver>() == null
                    && (f.gameObject.name.Contains("Weaverling") || f.GetComponent<BroodMitosis.Twin>()?.kind == "Weaverling")
                    && f.FsmStates.Any(s => s.Name == "Enemy Launch?"))
                    f.gameObject.AddComponent<SwarmWeaver>();
                // Grimmchild's own machine (0.9.104: by its "Grimm Level" variable; GetFsmInt answers for any name).
                if (f == null || f.FsmName != "Control" || !f.FsmVariables.IntVariables.Any(v => v.Name == "Grimm Level")) continue;
                if (!patched.Add(f.GetInstanceID())) continue;
                grimms.Add(f);
                if (GrimmSlot(f) == 1) GrimmTwinDrift.Teach(f);
                FsmState shoot = f.FsmStates.FirstOrDefault(s => s.Name == "Shoot");
                if (shoot == null) { BorrowedLightMod.Instance.LogWarn($"Swarm: {f.gameObject.name} has no \"Shoot\" state to watch"); continue; }
                var actions = shoot.Actions.ToList();
                var mine = new WatchFlameball();
                actions.Add(mine);
                shoot.Actions = actions.ToArray();
                mine.Init(shoot);
            }
        }

        // ---- Grimmchild ----

        /// <summary>Which Grimmchild: 0 the one by the Knight, 1 its Mitosis twin.</summary>
        /// <remarks>Asked many times a frame: each machine's answer is kept by its id (0.9.131; a twin is
        /// named and marked as it's made, so the answer never changes).</remarks>
        internal static int GrimmSlot(PlayMakerFSM f)
        {
            if (f == null) return 0;
            int id = f.GetInstanceID();
            if (slotOf.TryGetValue(id, out int slot)) return slot;
            if (slotOf.Count > 64) slotOf.Clear();
            slot = f.GetComponent<BroodMitosis.Twin>() != null || f.gameObject.name.Contains("Mitosis") ? 1 : 0;
            slotOf[id] = slot;
            return slot;
        }

        private static readonly Dictionary<int, int> slotOf = new Dictionary<int, int>();

        // A Grimmchild's hunger (0.9.128): each starving costs it a level while it has one to spare
        // (it stays a hunter: level 2 or more); starving at its last hunting level it curls up asleep
        // and is gone, like the others, until woken. Both count as starved: in the queue, nursed by Grimm.
        internal static int Down(int slot) => slot == 0 ? BorrowedLightMod.LS.SwarmGrimmDown : BorrowedLightMod.LS.SwarmGrimmTwinDown;
        private static void SetDown(int slot, int v) { if (slot == 0) BorrowedLightMod.LS.SwarmGrimmDown = v; else BorrowedLightMod.LS.SwarmGrimmTwinDown = v; }
        internal static bool GrimmAsleep(int slot) => slot == 0 ? BorrowedLightMod.LS.SwarmGrimmAsleep : BorrowedLightMod.LS.SwarmGrimmTwinAsleep;
        private static void SetAsleep(int slot, bool v) { if (slot == 0) BorrowedLightMod.LS.SwarmGrimmAsleep = v; else BorrowedLightMod.LS.SwarmGrimmTwinAsleep = v; }

        internal static bool GrimmStarved(int slot) => Down(slot) > 0 || GrimmAsleep(slot);

        internal static int GrimmStarvedCount() => (GrimmStarved(0) ? 1 : 0) + (GrimmStarved(1) ? 1 : 0);

        /// <summary>Slots shown in spite of being asleep: in Grimm's hand (GrimmNursery), or curling up.</summary>
        internal static readonly HashSet<int> Shown = new HashSet<int>();

        /// <summary>
        /// An asleep Grimmchild is kept out of the way: its picture off, its machine still (no flying,
        /// no shooting), its voice quiet, and kept at the Knight so it wakes there.
        /// </summary>
        private static readonly List<AudioSource> voices = new List<AudioSource>();

        private static void KeepAsleep(PlayMakerFSM f)
        {
            if (f == null) return;
            if (f.enabled) f.enabled = false;
            Renderer r = f.GetComponent<Renderer>();
            if (r != null && r.enabled) r.enabled = false;
            f.GetComponentsInChildren(false, voices);   // every frame: into a kept list, no new array
            foreach (AudioSource a in voices) if (a.isPlaying) a.Stop();
            Rigidbody2D rb = f.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
            HeroController hero = HeroController.instance;
            if (hero != null) f.transform.position = new Vector3(hero.transform.position.x, hero.transform.position.y + 1.5f, f.transform.position.z);
        }

        /// <summary>
        /// Awake and following, but still curled (0.9.129): "Sleep N" and "Wake N" both end on a curled
        /// frame and hold it, and a Grimmchild made again copies the pose it was in. Its own
        /// following never changes the picture, so it's put back in flight ("Idle N").
        /// </summary>
        private static void Uncurl(PlayMakerFSM f)
        {
            if (!f.enabled || f.ActiveStateName != "Follow") return;
            tk2dSpriteAnimator anim = f.GetComponent<tk2dSpriteAnimator>();
            string clip = anim?.CurrentClip?.name;
            if (clip == null || anim.Playing || !(clip.StartsWith("Sleep ") || clip.StartsWith("Wake "))) return;
            int level = Mathf.Clamp(f.FsmVariables.GetFsmInt("Grimm Level")?.Value ?? 2, 1, 4);
            anim.Play($"Idle {level}");
        }

        /// <summary>Back in sight and on the move (for waking, or Grimm's hand).</summary>
        internal static void Unhide(PlayMakerFSM f)
        {
            if (f == null) return;
            f.enabled = true;
            Renderer r = f.GetComponent<Renderer>();
            if (r != null) r.enabled = true;
            tk2dSprite s = f.GetComponent<tk2dSprite>();
            if (s != null) { Color c = s.color; c.a = 1f; s.color = c; }
        }

        /// <summary>A Grimmchild just made again (or a twin just made): hidden at once if it's asleep.</summary>
        internal static void OnMade(GameObject g, int slot)
        {
            if (!Active || !GrimmAsleep(slot) || Shown.Contains(slot) || g == null) return;
            KeepAsleep(g.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Control"));
        }

        /// <summary>
        /// Each Grimmchild hungers on its own (0.9.111; they shared one hunger before): while it's out
        /// and can hunt (levels 2 to 4; 1 only sleeps, 5 is Carefree Melody), and not starved already.
        /// Starved, it stays pale and a level down until woken; the other keeps its level (0.9.113).
        /// </summary>
        private void TickGrimm()
        {
            PlayerData pd = PlayerData.instance;
            bool worn = pd != null && pd.GetBool(nameof(PlayerData.equippedCharm_40));
            for (int slot = 0; slot < 2; slot++)
            {
                if (GrimmAsleep(slot))
                {
                    if (!Shown.Contains(slot))
                        foreach (PlayMakerFSM g in grimms) if (g != null && GrimmSlot(g) == slot) KeepAsleep(g);
                    continue;
                }
                if (grimmHunger[slot] < 0f) grimmHunger[slot] = Fresh;
                int level = GuardianRewards.ChildLevel(slot);
                bool out_ = false;
                if (worn) foreach (PlayMakerFSM f in grimms) if (f != null && f.enabled && GrimmSlot(f) == slot && f.gameObject.activeInHierarchy) { out_ = true; break; }
                // Hungry while it can hunt (levels 2 to 4; 5 is Carefree Melody), a level lost or not (0.9.128).
                if (Hungering && out_ && level >= 2 && level <= 4)
                {
                    grimmHunger[slot] += Time.deltaTime;
                    if (grimmHunger[slot] >= StarveTime) { GrimmStarves(slot, level); continue; }
                    Cry(grimmHunger[slot], ref grimmCried[slot], slot == 0 ? "Grimmchild" : "Grimmchild's Mitosis twin");
                }
                Color c = HungerColour(Nearness(grimmHunger[slot]), ref grimmPulse[slot]);
                foreach (PlayMakerFSM g in grimms)
                {
                    if (g == null || GrimmSlot(g) != slot) continue;
                    tk2dSprite s = g.GetComponent<tk2dSprite>();
                    if (s != null) s.color = c;
                    if (!Shown.Contains(slot)) Uncurl(g);
                }
            }
        }

        private static readonly Color Hungry = new Color(1f, 0.32f, 0.34f, 1f);

        /// <summary>
        /// A child's colour by how hungry it is (0..1): paler from a third of the way, and from 60%
        /// a red pulse, quicker and stronger toward the end (0.9.104: the pale alone was too quiet).
        /// </summary>
        internal static Color HungerColour(float hunger, ref float phase)
        {
            hunger = Mathf.Clamp01(hunger);
            Color c = Color.Lerp(Color.white, Pale, Mathf.InverseLerp(0.35f, 1f, hunger));
            if (hunger < 0.6f) { phase = 0f; return c; }
            float urgency = Mathf.InverseLerp(0.6f, 1f, hunger);
            phase += Time.deltaTime * Mathf.Lerp(0.8f, 3f, urgency);    // pulses a second
            float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(phase * Mathf.PI * 2f)), 2f);
            Color hot = Color.Lerp(c, Hungry, Mathf.Lerp(0.45f, 0.85f, urgency) * pulse);
            hot.a = Mathf.Max(c.a, 0.9f * pulse + c.a * (1f - pulse));
            return hot;
        }

        private void GrimmStarves(int slot, int level)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            grimmHunger[slot] = Fresh;
            Run.RoomLog.ChildStarved();
            // The best it reached is kept, for its waking.
            ls.SwarmGrimmBest = Math.Max(ls.SwarmGrimmBest, level);
            string who = slot == 0 ? "Grimmchild" : "Grimmchild's Mitosis twin";
            if (level - 1 >= 2)
            {
                // A level to spare: it's a level down, and still hunting.
                SetDown(slot, Down(slot) + 1);
                ls.SwarmGrimmLost = GrimmStarvedCount();
                BorrowedLightMod.Instance.Log($"Swarm: {who} starved: level {level} -> {GuardianRewards.ChildLevel(slot)}");
                Relevel(slot);
                return;
            }
            // Its last hunting level: it curls up asleep, drifts to the floor, fades and is gone.
            SetAsleep(slot, true);
            ls.SwarmGrimmLost = GrimmStarvedCount();
            BorrowedLightMod.Instance.Log($"Swarm: {who} starved at level {level}: curled up asleep");
            PlayMakerFSM f = grimms.FirstOrDefault(g => g != null && GrimmSlot(g) == slot && g.gameObject.activeInHierarchy);
            if (f != null) StartCoroutine(CurlUp(f, slot));
        }

        /// <summary>
        /// A Grimmchild falling asleep (0.9.128), as the hatchlings and weaverlings do: its machine
        /// stopped, curled up ("Sleep N"), drifting down to the floor below, a moment's rest, a fade,
        /// and gone.
        /// </summary>
        private System.Collections.IEnumerator CurlUp(PlayMakerFSM f, int slot)
        {
            Shown.Add(slot);
            try
            {
                int level = f.FsmVariables.GetFsmInt("Grimm Level")?.Value ?? 2;
                f.enabled = false;
                foreach (AudioSource a in f.GetComponentsInChildren<AudioSource>()) a.Stop();
                Rigidbody2D rb = f.GetComponent<Rigidbody2D>();
                if (rb != null) rb.velocity = Vector2.zero;
                f.GetComponent<tk2dSpriteAnimator>()?.Play($"Sleep {Mathf.Clamp(level, 1, 4)}");
                f.transform.rotation = Quaternion.identity;
                RaycastHit2D floor = Physics2D.Raycast(f.transform.position, Vector2.down, 30f, 1 << 8);
                float floorY = floor.collider != null ? floor.point.y + 0.55f : f.transform.position.y - 2f;
                tk2dSprite sprite = f.GetComponent<tk2dSprite>();
                while (f != null && f.transform.position.y > floorY + 0.01f && GrimmAsleep(slot))
                {
                    Vector3 p = f.transform.position;
                    f.transform.position = new Vector3(p.x, Mathf.MoveTowards(p.y, floorY, 3.5f * Time.deltaTime), p.z);
                    if (rb != null) rb.velocity = Vector2.zero;
                    yield return null;
                }
                float t = 0f;
                while (f != null && t < SleepBeforeFade + FadeTime && GrimmAsleep(slot))
                {
                    t += Time.deltaTime;
                    if (sprite != null)
                    {
                        Color c = Pale;
                        c.a = 1f - Mathf.Clamp01((t - SleepBeforeFade) / FadeTime);
                        sprite.color = c;
                    }
                    yield return null;
                }
            }
            finally { Shown.Remove(slot); }
        }

        /// <summary>
        /// A Grimmchild's level changed: the one by the Knight is made again at the save's level (its
        /// twin goes with it and comes back at its own); the twin alone is made again by Mitosis.
        /// </summary>
        internal static void Relevel(int slot)
        {
            if (slot == 0) { if (GuardianRewards.ApplyGrimmchild()) GuardianRewards.RemakeGrimmchild(); }
            else RemakeGrimmTwin();
        }

        /// <summary>Grimmchild's Mitosis twin gone, for Mitosis to make again (at its own level) a moment later.</summary>
        private static void RemakeGrimmTwin()
        {
            foreach (PlayMakerFSM f in grimms)
                if (f != null && GrimmSlot(f) == 1)
                {
                    BorrowedLightMod.Instance.Log($"Swarm: Grimmchild's Mitosis twin made again at level {GuardianRewards.ChildLevel(1)}");
                    UnityEngine.Object.Destroy(f.gameObject);
                }
        }

        private static string twinCheckScene;
        private static int twinRemakes;

        /// <summary>
        /// Once a second: a Grimmchild twin flying at another level than its own (made before a change,
        /// or not told) is made again; twice a room at most.
        /// </summary>
        private static void CheckGrimmTwin()
        {
            if (!Active || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;
            string here = GameManager.instance != null ? GameManager.instance.sceneName : "";
            if (HoldLooks != null && HoldLooks != here) HoldLooks = null;
            if (HoldLooks == here) return;
            foreach (PlayMakerFSM f in grimms)
            {
                if (f == null || GrimmSlot(f) != 1 || !f.gameObject.activeInHierarchy || f.ActiveStateName != "Follow") continue;
                FsmInt flying = f.FsmVariables.IntVariables.FirstOrDefault(v => v.Name == "Grimm Level");
                int want = GuardianRewards.ChildLevel(1);
                if (flying == null || flying.Value == want) continue;
                string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
                if (twinCheckScene != scene) { twinCheckScene = scene; twinRemakes = 0; }
                if (++twinRemakes > 2)
                {
                    if (twinRemakes == 3) BorrowedLightMod.Instance.LogWarn($"Swarm: Grimmchild's twin still flies at level {flying.Value}, not {want}; left as it is in {scene}");
                    continue;
                }
                BorrowedLightMod.Instance.Log($"Swarm: Grimmchild's twin flies at level {flying.Value}, its own is {want}");
                RemakeGrimmTwin();
                return;
            }
        }

        /// <summary>
        /// A Grimmchild twin just made by Mitosis, before its machines start (0.9.113): it reads its
        /// level as it's made ("Init"), from the save, which holds the level of the one by the Knight.
        /// It's given its own instead.
        /// </summary>
        internal static void PrepareGrimmTwin(GameObject twin)
        {
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;
            OnMade(twin, 1);
            try
            {
                foreach (PlayMakerFSM f in twin.GetComponents<PlayMakerFSM>())
                {
                    if (f.FsmName != "Control" || !f.FsmVariables.IntVariables.Any(v => v.Name == "Grimm Level")) continue;
                    FsmState init = f.FsmStates.FirstOrDefault(s => s.Name == "Init");
                    if (init == null || init.Actions.OfType<TwinLevel>().Any()) continue;
                    var actions = init.Actions.ToList();
                    int at = actions.FindIndex(a => a is HutongGames.PlayMaker.Actions.GetPlayerDataInt g && g.intName.Value == "grimmChildLevel");
                    if (at < 0) { BorrowedLightMod.Instance.LogWarn("Swarm: Grimmchild's twin reads its level some other way; it flies at the save's"); continue; }
                    var mine = new TwinLevel();
                    actions.Insert(at + 1, mine);
                    init.Actions = actions.ToArray();
                    mine.Init(init);
                }
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm: couldn't give Grimmchild's twin its own level: {e.Message}"); }
        }

        /// <summary>In the twin's "Init", after the save's level is read: its own level instead.</summary>
        private sealed class TwinLevel : FsmStateAction
        {
            public override void OnEnter()
            {
                FsmInt level = Fsm.Variables.GetFsmInt("Grimm Level");
                if (level != null) level.Value = GuardianRewards.ChildLevel(1);
                Finish();
            }
        }

        /// <summary>A flameball landed on a foe: the Grimmchild that threw it has fed.</summary>
        internal static void GrimmFed(int slot)
        {
            if (!Active || GrimmAsleep(slot)) return;
            if (grimmHunger[slot] >= 0f) grimmHunger[slot] = AfterBite(grimmHunger[slot]);
            if (!loggedFeed) { loggedFeed = true; BorrowedLightMod.Instance.Log("Swarm: Grimmchild fed (a flameball landed)"); }
        }

        /// <summary>After a Grimmchild's "Shoot": its new flameball's damager learns to feed it (that one).</summary>
        private sealed class WatchFlameball : FsmStateAction
        {
            public override void OnEnter()
            {
                try
                {
                    GameObject ball = Fsm.Variables.GetFsmGameObject("Flameball")?.Value;
                    PlayMakerFSM attack = ball?.GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Attack");
                    FsmState hit = attack?.FsmStates.FirstOrDefault(s => s.Name == "Hit");
                    if (hit != null)
                    {
                        FeedGrimm feed = hit.Actions.OfType<FeedGrimm>().FirstOrDefault();
                        if (feed == null)
                        {
                            var actions = hit.Actions.ToList();
                            feed = new FeedGrimm();
                            actions.Insert(0, feed);
                            hit.Actions = actions.ToArray();
                            feed.Init(hit);
                        }
                        // Flameballs are pooled: this one now feeds whichever child threw it.
                        feed.Slot = GrimmSlot(Fsm.Owner as PlayMakerFSM ?? Fsm.GameObject?.GetComponent<PlayMakerFSM>());
                    }
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm: couldn't watch a flameball: {e.Message}"); }
                Finish();
            }
        }

        private sealed class FeedGrimm : FsmStateAction
        {
            public int Slot;
            public override void OnEnter() { GrimmFed(Slot); Finish(); }
        }

        /// <summary>
        /// A Grimmchild's Mitosis twin flies its own way (0.9.111): the copy followed the Knight at the
        /// very same spot and shot on the very same beat. Each time it picks where to fly ("Change"),
        /// a little nearer the Knight and higher, drifting slowly about that spot; and its pause
        /// between shots varies.
        /// </summary>
        private sealed class GrimmTwinDrift : FsmStateAction
        {
            private float seed;

            internal static void Teach(PlayMakerFSM f)
            {
                try
                {
                    FsmState change = f.FsmStates.FirstOrDefault(s => s.Name == "Change");
                    if (change != null && !change.Actions.OfType<GrimmTwinDrift>().Any())
                    {
                        var actions = change.Actions.ToList();
                        var mine = new GrimmTwinDrift { seed = UnityEngine.Random.Range(0f, 100f) };
                        actions.Add(mine);
                        change.Actions = actions.ToArray();
                        mine.Init(change);
                    }
                    // The pause after a shot: 1.5 s for the original, 1.1 to 2.0 for the twin.
                    FsmState antic = f.FsmStates.FirstOrDefault(s => s.Name == "Antic");
                    foreach (HutongGames.PlayMaker.Actions.RandomFloat r in antic?.Actions.OfType<HutongGames.PlayMaker.Actions.RandomFloat>() ?? Enumerable.Empty<HutongGames.PlayMaker.Actions.RandomFloat>())
                    {
                        r.min.Value = 1.1f;
                        r.max.Value = 2.0f;
                    }
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm: couldn't set Grimmchild's twin flying its own way: {e.Message}"); }
            }

            public override void OnEnter()
            {
                FsmVector3 offset = Fsm.Variables.GetFsmVector3("Offset");
                if (offset != null)
                {
                    float t = Time.time * 0.3f;
                    float wx = (Mathf.PerlinNoise(t, seed) - 0.5f) * 2.4f;
                    float wy = (Mathf.PerlinNoise(seed, t) - 0.5f) * 1.6f;
                    Vector3 o = offset.Value;
                    offset.Value = new Vector3(o.x * 0.55f + wx, o.y + 0.8f + wy, o.z);
                }
                FsmFloat radius = Fsm.Variables.GetFsmFloat("Radius");
                if (radius != null) radius.Value = 0.6f;
                Finish();
            }
        }

        // ---- Waking the starved: Dream Nail + Down ----

        private static float FocusTime()
        {
            PlayerData pd = PlayerData.instance;
            float t = Mathf.Max(0.2f, BorrowedLightMod.GS.SwarmReviveTime);
            if (pd.GetBool(nameof(PlayerData.equippedCharm_7))) t *= 0.66f;    // Quick Focus
            if (pd.GetBool(nameof(PlayerData.equippedCharm_34))) t *= 1.65f;   // Deep Focus
            return t;
        }

        internal static bool AnyStarved() =>
            SwarmHatchling.All.Any(h => h != null && h.Starved) || SwarmWeaver.All.Any(w => w != null && w.Starved)
            || BorrowedLightMod.LS.SwarmGrimmLost > 0;

        private void TickRevive(HeroController hero)
        {
            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            bool paused = GameManager.instance == null || GameManager.instance.isPaused;
            bool want = a != null && !paused && a.dreamNail.IsPressed && a.down.IsPressed;
            int soul = PlayerData.instance.GetInt(nameof(PlayerData.MPCharge));

            if (!reviving)
            {
                if (want && AnyStarved() && soul >= ReviveCost && hero.cState.onGround && hero.acceptingInput
                    && !hero.cState.transitioning && !hero.cState.dead)
                {
                    reviving = true;
                    reviveTime = 0f;
                    hero.RelinquishControl();
                    hero.StopAnimationControl();
                    tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
                    if (anim != null) anim.Play(anim.GetClipByName("Focus") != null ? "Focus" : "Idle");
                    Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);
                }
                return;
            }

            if (!want || !hero.cState.onGround || hero.cState.transitioning || hero.cState.dead) { StopRevive(hero, "let go"); return; }
            reviveTime += Time.deltaTime;
            ReviveProgress = Mathf.Clamp01(reviveTime / FocusTime());
            if (reviveTime < FocusTime()) return;
            reviveTime = 0f;
            ReviveProgress = 0f;
            hero.TakeMP(ReviveCost);
            string woke = WakeNext();
            if (woke != null) WakePrompt.Woken();
            BorrowedLightMod.Instance.Log($"Swarm: woke {woke ?? "nobody"} ({ReviveCost} soul)");
            if (!AnyStarved() || PlayerData.instance.GetInt(nameof(PlayerData.MPCharge)) < ReviveCost)
                StopRevive(hero, AnyStarved() ? "out of soul" : "all awake");
        }

        private void StopRevive(HeroController hero, string why)
        {
            if (!reviving) return;
            reviving = false;
            ReviveProgress = 0f;
            if (hero == null) return;
            hero.StartAnimationControl();
            hero.RegainControl();
        }

        /// <summary>
        /// The starved, in waking order: the equipped charm row's, left to right (the Womb's
        /// hatchlings, originals before twins; each starved Grimmchild, the one by the Knight first).
        /// </summary>
        internal static List<(int Charm, Component Child)> Queue()
        {
            var q = new List<(int, Component)>();
            if (!Active || PlayerData.instance == null) return q;
            List<int> row = PlayerData.instance.equippedCharms ?? new List<int>();
            foreach (int charm in row.Concat(new[] { Womb, Weaver, Grimm }).Distinct())
            {
                if (charm == Womb)
                    foreach (SwarmHatchling h in SwarmHatchling.All.Where(x => x != null && x.Starved).OrderBy(x => x.IsTwin ? 1 : 0))
                        q.Add((Womb, h));
                else if (charm == Weaver)
                    foreach (SwarmWeaver w in SwarmWeaver.All.Where(x => x != null && x.Starved).OrderBy(x => x.IsTwin ? 1 : 0))
                        q.Add((Weaver, w));
                else if (charm == Grimm)
                    for (int i = 0; i < GrimmStarvedCount(); i++) q.Add((Grimm, null));
            }
            return q;
        }

        /// <summary>The queue's first wakes.</summary>
        private static string WakeNext()
        {
            var q = Queue();
            if (q.Count == 0) return null;
            Component h = q[0].Child;
            JustWoke = true;
            if (h is SwarmHatchling sh) { sh.Wake(); return sh.IsTwin ? "a Mitosis twin hatchling" : "a hatchling"; }
            if (h is SwarmWeaver sw) { sw.Wake(); return sw.IsTwin ? "a Mitosis twin weaverling" : "a weaverling"; }
            int slot = GrimmStarved(0) ? 0 : 1;
            WakeGrimm(slot);
            return $"{(slot == 0 ? "Grimmchild" : "Grimmchild's Mitosis twin")} (level {GuardianRewards.ChildLevel(slot)})";
        }

        /// <summary>One starved Grimmchild woken: all its levels back, and out again if it was asleep.</summary>
        private static void WakeGrimm(int slot)
        {
            bool wasAsleep = Clear(slot);
            if (wasAsleep)
            {
                // Back in sight, then made again so it teleports in at its level.
                foreach (PlayMakerFSM g in grimms) if (g != null && GrimmSlot(g) == slot) Unhide(g);
                if (slot == 0) { GuardianRewards.ApplyGrimmchild(); GuardianRewards.RemakeGrimmchild(); }
                else RemakeGrimmTwin();
            }
            else Relevel(slot);
        }

        /// <summary>A Grimmchild's hunger and losses cleared; whether it had been asleep.</summary>
        private static bool Clear(int slot)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            bool asleep = GrimmAsleep(slot);
            SetDown(slot, 0);
            SetAsleep(slot, false);
            ls.SwarmGrimmLost = GrimmStarvedCount();
            if (ls.SwarmGrimmLost == 0) ls.SwarmGrimmBest = 0;
            grimmHunger[slot] = Fresh;
            return asleep;
        }

        /// <summary>
        /// Troupe Master Grimm nursed a starved Grimmchild (0.9.120, GrimmNursery): fed and woken, for
        /// free. Its level comes back with Relevel once his scene is done with it (made again
        /// mid-scene, it would vanish from his hand).
        /// </summary>
        internal static void Nursed(int slot)
        {
            if (!GrimmStarved(slot)) return;
            Clear(slot);
            JustWoke = true;
            BorrowedLightMod.Instance.Log($"Swarm: Troupe Master Grimm nursed {(slot == 0 ? "Grimmchild" : "Grimmchild's Mitosis twin")} back to health");
        }

        /// <summary>Every Grimmchild woken, nothing lost (the tithe is off).</summary>
        private static void RestoreGrimm()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            ls.SwarmGrimmStarved = ls.SwarmGrimmTwinStarved = false;
            for (int slot = 0; slot < 2; slot++) Clear(slot);
            foreach (PlayMakerFSM g in grimms) Unhide(g);
            ls.SwarmGrimmLost = 0;
            ls.SwarmGrimmBest = 0;
            GuardianRewards.ApplyGrimmchild();   // the run's level, nothing lost
            GuardianRewards.RemakeGrimmchild();
        }
    }

    /// <summary>
    /// A Glowing Womb hatchling under Devouring Swarm: its hunger, its bite and rest, its sleep.
    /// Its own "Hit Landed" (the burst) is turned into a bite while the tithe is on.
    /// </summary>
    internal sealed class SwarmHatchling : MonoBehaviour
    {
        public static readonly List<SwarmHatchling> All = new List<SwarmHatchling>();
        private enum Mode { Free, Resting, Sleeping, Starved, Waking, Hunting }

        private KnightHatchling kh;
        private Rigidbody2D body;
        private tk2dSprite sprite;
        private tk2dSpriteAnimator anim;
        private GameObject damager;
        private AudioSource voice;
        private Mode mode;
        private float left;
        private bool damagerWasActive = true;
        private bool damagerOffNextFrame;   // a bite comes in the middle of the damager's own hit (0.9.104)
        private float pulse;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private readonly List<Collider2D> hiddenColliders = new List<Collider2D>();
        private bool hidden;
        private bool settled;           // hunger set from what was carried, once per appearance
        private float side = 1f;
        private static int bites;
        // Falling asleep (0.9.106): down to the floor curling up, a moment's rest, then fading away.
        private float sleepFor, landedFor;
        private float? floorY;
        private bool landed;
        // Going for a foe itself (0.9.111): one in reach and in sight that its own aim passed over.
        private GameObject quarry;
        private float huntLeft, lookFor, unaimed;
        private static int hunts, givenUp;
        private int cried;
        private bool inherited;         // came with another's hunger, or the save's (0.10.4)
        private float born;
        private bool fed;               // resting after a bite, not after giving up on a foe
        // 0.9.300: on a foe without a bite landing, and the foe it gave up on for a moment.
        private DamageEnemies bite;
        private float touching, shunUntil;
        private GameObject shunned;

        public float Hunger;
        /// <summary>Starved: asleep and fading, or gone to the queue.</summary>
        public bool Starved => mode == Mode.Sleeping || mode == Mode.Starved;
        public bool IsTwin { get; private set; }

        private void Awake()
        {
            kh = GetComponent<KnightHatchling>();
            body = GetComponent<Rigidbody2D>();
            sprite = GetComponent<tk2dSprite>();
            anim = GetComponent<tk2dSpriteAnimator>();
            voice = GetComponent<AudioSource>();
            damager = transform.Find("Damager")?.gameObject;
            bite = damager != null ? damager.GetComponent<DamageEnemies>() : null;
            side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            try
            {
                PlayMakerFSM proxy = GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "ProxyFSM");
                FsmState hit = proxy?.FsmStates.FirstOrDefault(s => s.Name == "Hit Landed");
                if (hit == null || hit.Actions.Length == 0) { BorrowedLightMod.Instance.LogWarn("Swarm: a hatchling has no \"Hit Landed\" to turn into a bite"); return; }
                if (hit.Actions.OfType<Bite>().Any()) return;
                var actions = hit.Actions.ToList();
                var mine = new Bite { Keeper = this, Burst = actions.ToArray() };
                actions.Insert(0, mine);
                hit.Actions = actions.ToArray();
                mine.Init(hit);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm: couldn't teach a hatchling to bite: {e.Message}"); }
        }

        private void OnEnable()
        {
            All.Add(this);
            mode = Mode.Free;
            settled = false;
            inherited = false;
            born = Time.time;
            cried = 0;
            fed = false;
            Hunger = DevouringSwarm.Fresh;
            // A room's hatchlings are made with the starved among them: unseen from the first frame
            // until it's known which they are (Settle, next frame, shows the rest).
            if (DevouringSwarm.Active && (DevouringSwarm.Carried.Any(c => c >= DevouringSwarm.StarveTime) || DevouringSwarm.PendingStarved > 0
                || DevouringSwarm.TwinCarried.Any(c => c >= DevouringSwarm.StarveTime) || DevouringSwarm.PendingTwinStarved > 0))
                Hide();
        }

        /// <summary>
        /// Gone to the queue means gone (0.9.108): the game's own spawning in a new room (the quick
        /// spawn's teleport-in, a coroutine that runs on with the hatchling's script switched off)
        /// showed it again a moment later, at the Knight, where the starved are kept. Every frame
        /// it's put out of sight again, mindless and harmless, until it's woken.
        /// </summary>
        private static readonly List<Renderer> pictures = new List<Renderer>();

        private void LateUpdate()
        {
            if (!hidden) return;
            GetComponentsInChildren(false, pictures);   // every frame: into a kept list (0.9.131)
            foreach (Renderer r in pictures)
                if (r.enabled) r.enabled = false;
            if (mode != Mode.Starved) return;
            if (kh != null && kh.enabled) kh.enabled = false;
            if (damager != null && damager.activeSelf) { damagerWasActive = true; damager.SetActive(false); }
        }

        private void OnDisable()
        {
            All.Remove(this);
            // Leaving the room (recycled with it): an original's hunger goes along to the next room's.
            GameManager gm = GameManager.instance;
            bool leaving = gm != null && (gm.gameState != GlobalEnums.GameState.PLAYING || (HeroController.instance?.cState.transitioning ?? false));
            // Every child its own hunger (0.9.110): a Mitosis twin's goes along to the next room's
            // twins as an original's does to the next originals, starved or not.
            // 0.10.4: gone any other way (its charm taken off, a hazard), it's kept just the same.
            if (DevouringSwarm.Active && settled)
            {
                float hunger = Starved ? DevouringSwarm.StarveTime : Hunger;
                SwarmHatchling heir = leaving ? null : All.FirstOrDefault(h => h != null && h.settled && !h.inherited && !h.Starved && h.IsTwin == IsTwin && Time.time - h.born < DevouringSwarm.HeirWithin);
                if (heir != null) heir.Inherit(hunger);
                else DevouringSwarm.Keep(IsTwin ? DevouringSwarm.TwinCarried : DevouringSwarm.Carried, hunger, 4);
                if (!leaving && !DevouringSwarm.LeavingRoom()) DevouringSwarm.Handed("a hatchling", hunger, heir != null);
            }
            settled = false;
            // A pooled hatchling comes back as a new one: never with its mind switched off, never unseen.
            Show();
            if (mode != Mode.Free) Free();
            if (sprite != null) sprite.color = Color.white;
        }

        private void Update()
        {
            if (damagerOffNextFrame)
            {
                damagerOffNextFrame = false;
                if (mode != Mode.Free && damager != null && damager.activeSelf) { damagerWasActive = true; damager.SetActive(false); }
            }
            if (!DevouringSwarm.Active)
            {
                Show();
                if (mode != Mode.Free) Free();
                if (sprite != null && sprite.color != Color.white) sprite.color = Color.white;
                return;
            }
            if (!settled) Settle();

            if (mode == Mode.Free)
            {
                LookForQuarry();
                GameObject own = mode == Mode.Free ? Aimed() : null;
                if (own != null && StuckOn(own)) GiveUp(own);
            }
            if (mode == Mode.Hunting)
            {
                huntLeft -= Time.deltaTime;
                if (huntLeft <= 0f || !ChildAim.IsFoe(quarry)) Free();
                else if (StuckOn(quarry)) GiveUp(quarry);
            }
            if (DevouringSwarm.Hungering && (mode == Mode.Free || mode == Mode.Resting || mode == Mode.Hunting))
            {
                Hunger += Time.deltaTime;
                if (Hunger >= DevouringSwarm.StarveTime) Starve(true);
                else DevouringSwarm.Cry(Hunger, ref cried, "a hatchling");
            }
            if (mode == Mode.Resting || mode == Mode.Waking)
            {
                left -= Time.deltaTime;
                if (left <= 0f)
                {
                    if (mode == Mode.Resting && fed) Ready();
                    Free();
                }
            }
            if (mode == Mode.Sleeping) TickSleep();
            else if (sprite != null && mode != Mode.Starved)
                sprite.color = DevouringSwarm.HungerColour(DevouringSwarm.Nearness(Hunger), ref pulse);
        }

        /// <summary>
        /// A free hatchling whose own aim has found nothing for half a second, with a foe in reach
        /// and in sight, goes for it itself: the game's aim looks at a foe's transform, and missed
        /// tiktiks on the far side of their perches (ChildAim). Its own mind is set aside; it flies
        /// straight at the foe's middle, damager on, and its bite lands as ever (or it gives up
        /// after a moment and goes back to its own ways).
        /// </summary>
        private void LookForQuarry()
        {
            lookFor -= Time.deltaTime;
            if (lookFor > 0f) return;
            lookFor = 0.25f;
            GameObject aimed = null;
            try { if (kh != null) aimed = ReflectionHelper.GetField<KnightHatchling, GameObject>(kh, "target"); } catch (Exception) { }
            if (aimed != null)
            {
                unaimed = 0f;
                // Its own aim holds a foe for 2 s whatever becomes of it: one that's fallen, or that it just gave up on, is let go.
                if (!ChildAim.IsFoe(aimed) || Shunned(aimed)) { Untarget(); touching = 0f; }
                return;
            }
            unaimed += 0.25f;
            if (unaimed < 0.5f) return;
            GameObject foe = ChildAim.NearestFoe(transform.position, BorrowedLightMod.GS.SwarmHuntReach * BroodKin.Sight);
            if (foe == null || Shunned(foe)) return;
            quarry = foe;
            mode = Mode.Hunting;
            huntLeft = 1.6f;
            unaimed = 0f;
            if (kh != null) kh.enabled = false;
            if (damager != null && !damager.activeSelf) damager.SetActive(true);
            // 0.9.300 (user: hatchlings stuck on foes, not biting): following the Knight, a hatchling's hit is set to
            // nothing until its own mind attacks, and its mind is set aside here. So it reached the foe and sat on it
            // for the rest of the hunt, over and over.
            touching = 0f;
            if (bite != null) bite.damageDealt = BiteDamage();
            Play(Clip("Attack"));
            if (hunts++ < 3) BorrowedLightMod.Instance.Log($"Swarm: a hatchling goes for {foe.name} itself (its own aim had passed it over)");
        }

        /// <summary>What its bite does: the hatchling's own number (9; 4 with Defender's Crest; more with Fury of the Fallen).</summary>
        private int BiteDamage()
        {
            try
            {
                object details = typeof(KnightHatchling).GetField("details", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(kh);
                if (details?.GetType().GetField("damage")?.GetValue(details) is int d && d > 0) return d;
            }
            catch (Exception) { }
            return Dung ? 4 : 9;
        }

        /// <summary>The foe its own mind is attacking, if any.</summary>
        private GameObject Aimed()
        {
            try { return kh != null ? ReflectionHelper.GetField<KnightHatchling, GameObject>(kh, "target") : null; } catch (Exception) { return null; }
        }

        private void Untarget()
        {
            try { if (kh != null) ReflectionHelper.SetField<KnightHatchling, GameObject>(kh, "target", null); } catch (Exception) { }
        }

        private bool Shunned(GameObject foe) => foe == shunned && Time.time < shunUntil;

        /// <summary>
        /// 0.9.300: on the foe for more than half a second with no bite landing. A bite lands on the first physics step
        /// that they touch, or a quarter second on if another child just bit it, so something is turning it away.
        /// </summary>
        private bool StuckOn(GameObject foe)
        {
            Collider2D body = foe != null ? ChildAim.Body(foe) : null;
            bool on = body != null && body.bounds.SqrDistance(new Vector3(transform.position.x, transform.position.y, body.bounds.center.z)) < 0.16f;
            touching = on ? touching + Time.deltaTime : 0f;
            return touching > 0.6f;
        }

        /// <summary>Back to the Knight's side, unfed, and that foe left alone for 3 seconds.</summary>
        private void GiveUp(GameObject foe)
        {
            shunned = foe;
            shunUntil = Time.time + 3f;
            touching = 0f;
            quarry = null;
            mode = Mode.Resting;
            fed = false;
            left = 1f;
            Hold(Clip("Fly"), false);
            if (givenUp++ < 8) BorrowedLightMod.Instance.Log($"Swarm: a hatchling couldn't bite {foe.name}; back to the Knight");
        }

        /// <summary>Asleep: once on the floor, a moment's rest and then a fade, and it's gone to the queue.</summary>
        private void TickSleep()
        {
            sleepFor += Time.deltaTime;
            if (!landed && sleepFor > 3f) landed = true;   // never reached the floor: fades where it is
            if (landed) landedFor += Time.deltaTime;
            float fade = Mathf.Clamp01((landedFor - DevouringSwarm.SleepBeforeFade) / DevouringSwarm.FadeTime);
            if (sprite != null) sprite.color = DevouringSwarm.Asleep(fade);
            if (fade >= 1f)
            {
                mode = Mode.Starved;
                if (kh != null) kh.StopAllCoroutines();
                Hide();
            }
        }

        /// <summary>A new appearance: a twin starts fed; an original takes up what was carried (or the save's starved).</summary>
        private void Settle()
        {
            settled = true;
            IsTwin = GetComponent<BroodMitosis.Twin>() != null || name.Contains("Mitosis");
            // A twin is made a copy of its original as it is (asleep or gone, maybe): itself again
            // first, then its own hunger, carried from the last room's twins (0.9.110), whatever
            // its original's. Even with its original starved, a twin lives on its own.
            if (IsTwin)
            {
                Show();
                Uncopy();
                Hunger = DevouringSwarm.TakeHunger(DevouringSwarm.TwinCarried, ref DevouringSwarm.PendingTwinStarved, out inherited);
            }
            else Hunger = DevouringSwarm.TakeHunger(DevouringSwarm.Carried, ref DevouringSwarm.PendingStarved, out inherited);
            if (Hunger >= DevouringSwarm.StarveTime) Starve(false);
            else Show();   // not one of the starved after all
        }

        /// <summary>Come in another's place, a moment before that one went: its hunger is this one's.</summary>
        private void Inherit(float hunger)
        {
            inherited = true;
            Hunger = hunger;
            cried = 0;
            if (Hunger >= DevouringSwarm.StarveTime) Starve(false);
        }

        private void FixedUpdate()
        {
            if (mode == Mode.Free || body == null) return;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            if (mode == Mode.Starved)
            {
                // Out of the world, in the queue: kept with the Knight, so it goes along from room to room.
                body.velocity = Vector2.zero;
                transform.position = hero.transform.position;
                return;
            }
            if (mode == Mode.Hunting)
            {
                if (quarry == null) { body.velocity = Vector2.zero; return; }
                Vector2 to = (Vector2)ChildAim.AimPoint(quarry) - (Vector2)transform.position;
                body.velocity = to.normalized * BorrowedLightMod.GS.SwarmHuntSpeed;
                return;
            }
            if (mode == Mode.Sleeping)
            {
                // Drifting down to the floor below, curled up.
                if (landed || floorY == null) { body.velocity = Vector2.zero; if (floorY == null && sleepFor > 0.8f) landed = true; return; }
                float y = transform.position.y;
                if (y <= floorY.Value + 0.02f)
                {
                    landed = true;
                    body.velocity = Vector2.zero;
                    transform.position = new Vector3(transform.position.x, floorY.Value, transform.position.z);
                    return;
                }
                body.velocity = new Vector2(0f, -Mathf.Min(7f, (y - floorY.Value) / Time.fixedDeltaTime));
                return;
            }
            Vector2 at = (Vector2)hero.transform.position + new Vector2(1.3f * side, 1.4f + 0.15f * Mathf.Sin(Time.time * 3f + side));
            Vector2 v = (at - (Vector2)transform.position) * 5f;
            body.velocity = Vector2.ClampMagnitude(v, 16f);
            if ((at - (Vector2)transform.position).sqrMagnitude > 400f) transform.position = at;   // left far behind: catch up
        }

        // ---- What happens to it ----

        /// <summary>Its hit landed: a bite, not a burst.</summary>
        internal void Bitten()
        {
            Hunger = DevouringSwarm.AfterBite(Hunger);
            mode = Mode.Resting;
            fed = true;
            // Its hatching used to follow the rest, and it couldn't bite through that: without it, the rest is as much longer.
            left = Mathf.Max(0.5f, BorrowedLightMod.GS.SwarmBiteRest) + HatchSeconds();
            Hold(Clip("Fly"), true);
            if (Dung) DungCloud();
            AudioClip eat = SwarmScout.EatClip;
            if (eat != null && voice != null) voice.PlayOneShot(eat, BorrowedLightMod.GS.SwarmBiteVolume);
            if (bites++ < 3) BorrowedLightMod.Instance.Log($"Swarm: a hatchling bit and fed{(eat == null ? " (no eating sound found)" : "")}; resting {left:0.#} s");
        }

        /// <summary>
        /// 0.9.301 (user): with Defender's Crest, the bite leaves the cloud these hatchlings burst into in the base game
        /// (its own "Dung Explosion": 3 across each way, 1 damage about five times over a second), and the hatchling
        /// lives. The bite is the crest's 4, not 9; the cloud brings a foe that stays in it back to about 9, and
        /// reaches the ones around it. Only the bite feeds it. Each hatchling rests SwarmBiteRest after one, so the
        /// clouds come no faster than the Womb makes hatchlings.
        /// </summary>
        private void DungCloud()
        {
            try
            {
                GameObject cloud = ReflectionHelper.GetField<KnightHatchling, GameObject>(kh, "dungExplosionPrefab");
                if (cloud == null) { if (clouds++ == 0) BorrowedLightMod.Instance.LogWarn("Swarm: no dung cloud on this hatchling"); return; }
                // 0.10.2 (user): no camera shake, and a small burst for its explosion. A cloud of the Swarm's own, not one
                // from the game's pool, so the base game's stays as it was; its machine hasn't started yet, and it
                // removes itself when it's done.
                GameObject own = Instantiate(cloud, transform.position, cloud.transform.rotation);
                int hushed = 0;
                foreach (PlayMakerFSM f in own.GetComponentsInChildren<PlayMakerFSM>(true))
                    foreach (FsmState s in f.FsmStates)
                        foreach (FsmStateAction a in s.Actions)
                        {
                            bool sound = a is HutongGames.PlayMaker.Actions.AudioPlayerOneShotSingle;
                            bool shake = a is HutongGames.PlayMaker.Actions.SendEventByName e && e.sendEvent?.Value != null && e.sendEvent.Value.Contains("Shake");
                            if (sound || shake) { a.Enabled = false; hushed++; }
                        }
                Shrink(own);
                Destroy(own, 6f);   // in case its machine doesn't
                Burst();
                if (clouds++ < 3) BorrowedLightMod.Instance.Log($"Swarm: a dung hatchling's bite left its cloud ({hushed} of its own sounds and shakes off)");
            }
            catch (Exception e) { if (clouds++ == 0) BorrowedLightMod.Instance.LogWarn($"Swarm: no dung cloud: {e.Message}"); }
        }

        private static int clouds;

        /// <summary>
        /// 0.10.3 (user: still too big, and it flashes): the orange flash and the twelve bright streaks go, and the cloud
        /// is SwarmCloudSize of the game's: what it hurts, how far its smoke spreads, each puff and how many there are.
        /// The parts are taken out from under it, as its machine switches on all it holds.
        /// </summary>
        private static void Shrink(GameObject cloud)
        {
            foreach (Transform part in cloud.transform.Cast<Transform>().ToList())
            {
                if (part.GetComponent<ParticleSystem>() != null) continue;
                part.gameObject.SetActive(false);
                part.SetParent(null, true);
                Destroy(part.gameObject);
            }
            float size = Mathf.Clamp(BorrowedLightMod.GS.SwarmCloudSize, 0.2f, 1f);
            cloud.transform.localScale *= size;   // the circle that hurts, and the ring the smoke comes from
            foreach (ParticleSystem smoke in cloud.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = smoke.main;
                main.startSizeMultiplier *= size;
                main.startSpeedMultiplier *= size;
                ParticleSystem.EmissionModule emission = smoke.emission;
                emission.rateOverTimeMultiplier *= size;
            }
        }

        /// <summary>The cloud's burst: a hatchling's own small one, quietly.</summary>
        private void Burst()
        {
            object sound = typeof(KnightHatchling).GetField("explodeSound", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.GetValue(kh);
            var clip = sound?.GetType().GetField("Clip")?.GetValue(sound) as AudioClip;
            if (clip == null) { if (clouds == 0) BorrowedLightMod.Instance.LogWarn("Swarm: no burst sound for the dung cloud"); return; }
            Sfx.Play(clip, BorrowedLightMod.GS.SwarmCloudVolume);
        }

        private static AudioClip ready;
        private static bool readyLooked;
        private static float lastReady = -10f;

        /// <summary>0.10.2 (user): a quiet plop as a fed hatchling may bite again, in place of its whole hatching. Those ready together share one.</summary>
        private static void Ready()
        {
            string want = BorrowedLightMod.GS.SwarmReadySound;
            if (string.IsNullOrEmpty(want) || Time.time - lastReady < 0.25f) return;
            lastReady = Time.time;
            if (ready == null && !readyLooked)
            {
                readyLooked = true;
                ready = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == want);
                if (ready == null) BorrowedLightMod.Instance.LogWarn($"Swarm: no {want} sound loaded for a hatchling ready again");
            }
            Sfx.PlayLoud(ready, BorrowedLightMod.GS.SwarmReadyVolume);
        }

        /// <summary>
        /// Starving: fresh, it curls up ("Rest Start", as at a bench), drifts down to the floor and
        /// fades away into the queue (0.9.106); one carried in starved from the last room is simply gone.
        /// </summary>
        private void Starve(bool fresh)
        {
            if (fresh)
            {
                Run.RoomLog.ChildStarved();
                mode = Mode.Sleeping;
                Hold(Clip("Rest Start"), false);
                sleepFor = landedFor = 0f;
                landed = false;
                floorY = FloorBelow();
            }
            else
            {
                mode = Mode.Starved;
                Hold(null, false);
                if (kh != null) kh.StopAllCoroutines();   // its spawning, which would show it again
                Hide();
            }
            if (fresh && !IsTwin) BorrowedLightMod.LS.SwarmStarved++;
            if (fresh && IsTwin) BorrowedLightMod.LS.SwarmTwinStarved++;
            if (fresh) BorrowedLightMod.Instance.Log($"Swarm: a {(IsTwin ? "Mitosis twin " : "")}hatchling starved ({BorrowedLightMod.LS.SwarmStarved + BorrowedLightMod.LS.SwarmTwinStarved} starved)");
        }

        /// <summary>Where it would rest on the floor below, by its own "Ground Pos" (the bench's resting point).</summary>
        private float? FloorBelow()
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, 20f, 1 << 8);
            if (hit.collider == null) return null;
            Transform gp = transform.Find(Dung ? "Ground Pos D" : "Ground Pos") ?? transform.Find("Ground Pos");
            float offset = gp != null ? transform.position.y - gp.position.y : 0.3f;
            return hit.point.y + Mathf.Max(0f, offset);
        }

        /// <summary>
        /// A Mitosis twin is a copy of its original as it stood: if that one was asleep or gone to the
        /// queue, the copy came out unseen and mindless too. A twin starts as itself.
        /// </summary>
        private void Uncopy()
        {
            var mr = GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = true;
            foreach (ParticleSystemRenderer r in GetComponentsInChildren<ParticleSystemRenderer>(true)) r.enabled = true;
            if (damager != null) damager.SetActive(true);
            if (kh != null) kh.enabled = true;
            if (voice != null) voice.mute = false;
            if (sprite != null) sprite.color = Color.white;
        }

        internal void Wake()
        {
            if (!Starved) return;
            Hunger = DevouringSwarm.Fresh;
            cried = 0;
            mode = Mode.Waking;
            HeroController hero = HeroController.instance;
            if (hero != null) transform.position = hero.transform.position + new Vector3(0.6f * side, 0.8f, 0f);
            Show();
            // Hidden mid-spawn, its body may have been out of sight already: seen again, whatever it was.
            var mr = GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = true;
            if (sprite != null) sprite.color = Color.white;
            Play(Clip("Hatch"));
            left = HatchSeconds();
            if (!IsTwin) BorrowedLightMod.LS.SwarmStarved = Math.Max(0, BorrowedLightMod.LS.SwarmStarved - 1);
            else BorrowedLightMod.LS.SwarmTwinStarved = Math.Max(0, BorrowedLightMod.LS.SwarmTwinStarved - 1);
        }

        /// <summary>
        /// The hatchling's own mind and damager off; this moves it. Off next frame when it comes from
        /// the damager's own hit (a bite): switched off mid-hit, the damager's list of what it touches
        /// was emptied while it was going through it, and the game threw (0.9.103's log).
        /// </summary>
        private void Hold(string clip, bool fromHit)
        {
            if (kh != null) kh.enabled = false;
            if (fromHit) damagerOffNextFrame = true;
            else if (damager != null && damager.activeSelf) { damagerWasActive = true; damager.SetActive(false); }
            if (clip != null) Play(clip);
        }

        /// <summary>Out of the world (starved, in the queue): unseen and unheard, still a hatchling to the Womb.</summary>
        private void Hide()
        {
            if (hidden) return;
            hidden = true;
            hiddenRenderers.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r != null && r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            hiddenColliders.Clear();
            foreach (Collider2D c in GetComponents<Collider2D>())
                if (c != null && c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
            if (voice != null) voice.mute = true;
        }

        private void Show()
        {
            if (!hidden) return;
            hidden = false;
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            hiddenRenderers.Clear();
            foreach (Collider2D c in hiddenColliders) if (c != null) c.enabled = true;
            hiddenColliders.Clear();
            if (voice != null) voice.mute = false;
            if (sprite != null) sprite.color = Color.white;
        }

        private float HatchSeconds()
        {
            var clip = anim?.GetClipByName(Clip("Hatch"));
            return clip != null && clip.fps > 0f ? Mathf.Clamp(clip.frames.Length / clip.fps, 0.2f, 1f) : 0.4f;
        }

        /// <summary>Back to itself: its mind on, its damager back, no target left over.</summary>
        private void Free()
        {
            // Woken from starving, it hatches again in full; anything else is only a return to its own mind.
            bool anew = mode == Mode.Waking || mode == Mode.Sleeping || mode == Mode.Starved;
            if (mode == Mode.Hunting) lookFor = Mathf.Max(lookFor, HatchSeconds());   // the pause its hatching made between hunts
            mode = Mode.Free;
            quarry = null;
            damagerOffNextFrame = false;
            touching = 0f;
            Untarget();
            if (bite != null) bite.damageDealt = 0;   // its own mind sets it as it attacks
            if (damager != null && damagerWasActive) damager.SetActive(true);
            if (kh != null)
            {
                bool off = !kh.enabled;
                kh.enabled = true;
                if (off && !anew && gameObject.activeInHierarchy) CarryOn();
            }
            Play(Clip("Fly"));
        }

        /// <summary>
        /// 0.10.2 (user): the game's hatchling takes its script being switched on for being born: unseen for a frame, then
        /// flung out hatching, with the blood and the sound. Every bite's rest and every failed hunt ended that way.
        /// The birth is stopped before it shows, and it's following the Knight, as after one.
        /// </summary>
        private void CarryOn()
        {
            try
            {
                kh.StopAllCoroutines();
                ReflectionHelper.SetField<KnightHatchling, bool>(kh, "dreamSpawn", false);
                var mr = GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = true;
                ParticleSystem motes = ReflectionHelper.GetField<KnightHatchling, ParticleSystem>(kh, "dungPt");
                if (Dung && motes != null && !motes.isPlaying) motes.Play();
                bool bench = PlayerData.instance != null && PlayerData.instance.GetBool(nameof(PlayerData.atBench));
                System.Reflection.PropertyInfo state = typeof(KnightHatchling).GetProperty("CurrentState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                state.SetValue(kh, Enum.Parse(state.PropertyType, bench ? "BenchRestStart" : "Follow"), null);
            }
            catch (Exception e)
            {
                if (!carryWarned) BorrowedLightMod.Instance.LogWarn($"Swarm: a hatchling couldn't just carry on, and hatches again: {e.Message}");
                carryWarned = true;
                kh.enabled = false;
                kh.enabled = true;
            }
        }

        private static bool carryWarned;

        private bool Dung => PlayerData.instance != null && PlayerData.instance.GetBool(nameof(PlayerData.equippedCharm_10));
        private string Clip(string name) => Dung && anim?.GetClipByName("D " + name) != null ? "D " + name : name;

        private void Play(string clip)
        {
            if (anim != null && anim.GetClipByName(clip) != null) anim.Play(clip);
        }

        /// <summary>First in the hatchling's "Hit Landed": with the tithe on, the burst (the rest of the state) is skipped and it bites.</summary>
        private sealed class Bite : FsmStateAction
        {
            public SwarmHatchling Keeper;   // not "Owner": FsmStateAction has one (the machine's GameObject)
            public FsmStateAction[] Burst;

            public override void OnEnter()
            {
                bool swarm = DevouringSwarm.Active && Keeper != null;
                foreach (FsmStateAction a in Burst) if (a != null) a.Enabled = !swarm;
                if (swarm && (Keeper.mode == Mode.Free || Keeper.mode == Mode.Hunting)) Keeper.Bitten();
                Finish();
            }
        }
    }

    /// <summary>
    /// The starved queue (0.9.104): a column of charm icons at the left of the screen, under the
    /// deity's own HUD icon, one for each charm with children starved, in the order Dream Nail +
    /// Down wakes them (the equipped charm row's). The Glowing Womb's shows how many of its
    /// hatchlings wait ("x2", Mitosis twins counted in; 0.9.105), Grimmchild's how many levels it
    /// lost ("-1"). The first is bright when there's soul enough. While the combo is held, a dark
    /// circle lies over it and is wiped away clockwise, from the top; gone, the child wakes
    /// (0.10.8; it filled with light from the bottom up before). A new arrival comes in from the left, red, and a new starving flashes its icon
    /// red; each one woken swells out of its icon and fades.
    /// </summary>
    internal sealed class SwarmQueueHud : MonoBehaviour
    {
        private const float Size = 64f, Gap = 12f, CircleSize = 68f;
        private static readonly Color Dim = new Color(0.45f, 0.45f, 0.52f, 0.85f);
        private static readonly Color Ready = new Color(0.95f, 0.95f, 1f, 1f);
        private static readonly Color Arrived = new Color(1f, 0.32f, 0.34f, 1f);
        private static readonly Color DownColour = new Color(1f, 0.78f, 0.45f);   // Grimmchild's levels lost: ember orange
        private static readonly Color NoteColour = new Color(0.95f, 0.62f, 0.62f);

        private sealed class Entry
        {
            public int Charm;
            public int Count;
            public RectTransform Rect;
            public Image Icon, Countdown;
            public Text Note, Down;   // how many wait (bottom right); Grimmchild's levels lost (top right, 0.9.111)
            public float Y, Enter, Flash, Pop, Leave = -1f;
        }

        private CanvasGroup group;
        private RectTransform column;
        private Text header;
        private readonly List<Entry> line = new List<Entry>();
        private readonly List<Entry> leaving = new List<Entry>();
        private float shrinkSince = -1f;
        private float nextQueue;
        private List<(int Charm, Component Child)> queue = empty;
        private static readonly List<(int Charm, Component Child)> empty = new List<(int Charm, Component Child)>();

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Swarm Queue", 50, out group);
            var go = new GameObject("Queue", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            column = go.GetComponent<RectTransform>();
            column.anchorMin = column.anchorMax = new Vector2(0f, 1f);
            column.pivot = new Vector2(0.5f, 1f);
            column.sizeDelta = new Vector2(Size, 0f);
            column.anchoredPosition = new Vector2(BorrowedLightMod.GS.SwarmQueueLeft + Size / 2f, BorrowedLightMod.GS.SwarmQueueTop);
            header = Hud.Label(column, "Header", new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), 24, TextAnchor.LowerCenter);
            header.text = "Starved";
            header.color = NoteColour;
        }

        private void Update()
        {
            bool on = BorrowedLightMod.LS != null && DevouringSwarm.Active;
            // The queue is worked out ten times a second, not every frame (0.9.131: a new list each frame).
            // At once when one has just woken: the circle starts over on the next.
            if (Time.unscaledTime >= nextQueue || !on || DevouringSwarm.JustWoke)
            {
                nextQueue = Time.unscaledTime + 0.1f;
                queue = on ? DevouringSwarm.Queue() : empty;
            }
            var q = queue;
            if (group == null)
            {
                if (q.Count == 0 || !Hud.Playing()) return;
                Build();
            }
            HeroController hero = HeroController.instance;
            // Kept as it was through doors and menus: the hatchlings are made again in each room.
            if (Hud.Playing() && hero != null && !hero.cState.transitioning) Sync(q);
            group.alpha = Hud.Visibility(group.alpha, line.Count > 0 || leaving.Count > 0);
            Animate();
        }

        /// <summary>The queue by charm, in its order: each charm once, with how many of its children wait.</summary>
        private static List<(int Charm, int Count)> Groups(List<(int Charm, Component Child)> q)
        {
            var groups = new List<(int Charm, int Count)>();
            foreach (var x in q)
            {
                int i = groups.FindIndex(g => g.Charm == x.Charm);
                if (i < 0) groups.Add((x.Charm, 1));
                else groups[i] = (x.Charm, groups[i].Count + 1);
            }
            return groups;
        }

        private void Sync(List<(int Charm, Component Child)> q)
        {
            bool woke = DevouringSwarm.JustWoke;
            DevouringSwarm.JustWoke = false;
            var groups = Groups(q);
            // Fewer waiting without a waking (a room's hatchlings not made yet, the Womb taken off):
            // believed only once it has lasted a moment.
            int had = line.Sum(e => e.Count), now = groups.Sum(g => g.Count);
            if (now < had && !woke)
            {
                if (shrinkSince < 0f) shrinkSince = Time.unscaledTime;
                if (Time.unscaledTime - shrinkSince < 0.6f) return;
            }
            shrinkSince = -1f;

            var next = new List<Entry>();
            for (int i = 0; i < groups.Count; i++)
            {
                var (charm, count) = groups[i];
                Entry e = line.FirstOrDefault(x => x.Charm == charm);
                if (e == null) e = Make(charm, Slot(i));
                else if (count < e.Count && woke) Ghost(e);        // one woke: it swells out of the icon
                else if (count > e.Count) { e.Flash = 1f; e.Pop = 1f; }   // one more starved
                if (count != e.Count) e.Pop = 1f;
                e.Count = count;
                next.Add(e);
            }
            foreach (Entry e in line)
                if (!next.Contains(e))
                {
                    e.Leave = 0f;
                    leaving.Add(e);
                }
            line.Clear();
            line.AddRange(next);
        }

        /// <summary>A copy of the icon that swells and fades where it is: a child woken from a group that stays.</summary>
        private void Ghost(Entry e)
        {
            Entry g = Make(e.Charm, e.Y);
            g.Enter = 1f;
            g.Count = 1;
            g.Leave = 0f;
            g.Rect.anchoredPosition = e.Rect.anchoredPosition;
            g.Rect.localScale = e.Rect.localScale;
            leaving.Add(g);
        }

        private Entry Make(int charm, float y)
        {
            var e = new Entry { Charm = charm, Y = y, Enter = 0f };
            var go = new GameObject("Starved", typeof(RectTransform));
            go.transform.SetParent(column, false);
            e.Rect = go.GetComponent<RectTransform>();
            e.Rect.anchorMin = e.Rect.anchorMax = new Vector2(0.5f, 1f);
            e.Rect.pivot = new Vector2(0.5f, 0.5f);
            e.Rect.sizeDelta = new Vector2(Size, Size);
            e.Rect.anchoredPosition = new Vector2(-90f, y);
            e.Icon = IconImage(e.Rect, "Icon", charm);

            // 0.10.8 (user): the time left until it wakes, a dark circle wiped away clockwise.
            var dark = new GameObject("Countdown", typeof(RectTransform), typeof(Image));
            dark.transform.SetParent(e.Rect, false);
            RectTransform d = dark.GetComponent<RectTransform>();
            d.anchorMin = d.anchorMax = d.pivot = new Vector2(0.5f, 0.5f);
            d.anchoredPosition = Vector2.zero;
            d.sizeDelta = new Vector2(CircleSize, CircleSize);
            e.Countdown = dark.GetComponent<Image>();
            e.Countdown.sprite = Disc();
            e.Countdown.color = new Color(0f, 0f, 0f, Mathf.Clamp01(BorrowedLightMod.GS.SwarmCircleOpacity));
            e.Countdown.raycastTarget = false;
            e.Countdown.type = Image.Type.Filled;
            e.Countdown.fillMethod = Image.FillMethod.Radial360;
            e.Countdown.fillOrigin = (int)Image.Origin360.Top;
            e.Countdown.fillClockwise = false;   // what's left runs back from the top, so the wiping goes clockwise
            e.Countdown.fillAmount = 1f;
            e.Countdown.enabled = false;

            // How many wait (or Grimmchild's levels lost), at the bottom right.
            e.Note = Hud.Label(e.Rect, "Count", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(16f, -10f), 26, TextAnchor.LowerRight);
            e.Note.color = NoteColour;
            if (charm == 40)
            {
                e.Down = Hud.Label(e.Rect, "Levels down", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(16f, 10f), 22, TextAnchor.UpperRight);
                e.Down.color = DownColour;
            }
            return e;
        }

        private static Sprite disc;

        /// <summary>A plain white disc with a soft edge, made once.</summary>
        private static Sprite Disc()
        {
            if (disc != null) return disc;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Mathf.Sqrt((x - (n - 1) / 2f) * (x - (n - 1) / 2f) + (y - (n - 1) / 2f) * (y - (n - 1) / 2f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(n / 2f - 1f - r)));
                }
            tex.SetPixels32(px);
            tex.Apply();
            disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return disc;
        }

        private static Image IconImage(RectTransform parent, string name, int charm)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.useSpriteMesh = true;   // the sprite's own shape, not its rectangle in the atlas
            img.sprite = Economy.CharmExchange.Icon(charm);
            img.raycastTarget = false;
            return img;
        }

        private static float Slot(int index) => -Size / 2f - index * (Size + Gap);

        private static string NoteFor(Entry e) => e.Count > 1 ? "x" + e.Count : "";

        /// <summary>The next Grimmchild to wake: its levels lost to hunger ("-1"), or "zz" if it's asleep (0.9.128).</summary>
        private static string DownFor(Entry e)
        {
            int slot = DevouringSwarm.GrimmStarved(0) ? 0 : DevouringSwarm.GrimmStarved(1) ? 1 : -1;
            if (slot < 0) return "";
            if (DevouringSwarm.GrimmAsleep(slot)) return "zz";
            int down = DevouringSwarm.Down(slot);
            return down > 0 ? "-" + down : "";
        }

        private void Animate()
        {
            float dt = Time.unscaledDeltaTime;
            int soul = PlayerData.instance != null ? PlayerData.instance.GetInt(nameof(PlayerData.MPCharge)) : 0;
            for (int i = 0; i < line.Count; i++)
            {
                Entry e = line[i];
                if (e.Rect == null) continue;
                if (e.Icon.sprite == null) e.Icon.sprite = Economy.CharmExchange.Icon(e.Charm);
                e.Enter = Mathf.MoveTowards(e.Enter, 1f, dt * 2.5f);
                e.Flash = Mathf.MoveTowards(e.Flash, 0f, dt * 1.5f);
                e.Pop = Mathf.MoveTowards(e.Pop, 0f, dt * 4f);
                float ease = 1f - Mathf.Pow(1f - e.Enter, 3f);
                e.Y = Mathf.MoveTowards(e.Y, Slot(i), dt * 500f);
                e.Rect.anchoredPosition = new Vector2(-90f * (1f - ease), e.Y);
                bool first = i == 0;
                float scale = first ? 1f : 0.86f;
                e.Rect.localScale = Vector3.one * Mathf.MoveTowards(e.Rect.localScale.x, scale, dt * 2f);
                Color rest = first && soul >= DevouringSwarm.ReviveCost ? Ready : Dim;
                Color c = Color.Lerp(Color.Lerp(Arrived, rest, ease), Arrived, e.Flash);
                c.a *= ease;
                bool waking = first && DevouringSwarm.Reviving;
                e.Icon.color = waking ? new Color(1f, 1f, 1f, ease) : c;   // full brightness beneath the circle, for it to uncover
                e.Countdown.enabled = waking;
                if (waking) e.Countdown.fillAmount = 1f - DevouringSwarm.ReviveProgress;
                e.Note.text = NoteFor(e);
                e.Note.color = new Color(NoteColour.r, NoteColour.g, NoteColour.b, ease);
                e.Note.rectTransform.localScale = Vector3.one * (1f + 0.45f * e.Pop);
                if (e.Down != null)
                {
                    e.Down.text = DownFor(e);
                    e.Down.color = new Color(DownColour.r, DownColour.g, DownColour.b, ease);
                }
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                Entry e = leaving[i];
                if (e.Rect == null) { leaving.RemoveAt(i); continue; }
                e.Leave += dt * 3f;
                if (e.Leave >= 1f) { Destroy(e.Rect.gameObject); leaving.RemoveAt(i); continue; }
                float a = 1f - e.Leave;
                e.Rect.localScale = Vector3.one * (1f + 0.6f * e.Leave);
                e.Countdown.enabled = false;
                e.Icon.color = new Color(1f, 1f, 1f, a);
                e.Note.text = "";
                if (e.Down != null) e.Down.text = "";
            }
        }
    }
}

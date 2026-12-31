using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// The market: the City of Tears plaza (Ruins2_04), reached through Jiji's door in Dirtmouth.
    ///
    /// It starts out full of the plaza's enemies. Once they're all dead, it's the market for good:
    /// rescued vendors move from Dirtmouth's street into their own base-game rooms, each behind one
    /// of the plaza's doors, so their real shops (menus, upgrades, dialogue) work as built. A
    /// vendor's door stays shut until they're rescued; the plaza's other ways out are sealed.
    ///
    ///   left2                  Dirtmouth (Jiji's door): the lower way in, reachable without claws
    ///   door_Ruin_House_01     Salubra       Room_Charm_Shop
    ///   door_Ruin_House_02     Leg Eater     Fungus2_26
    ///   door_Ruin_House_03     the Nailsmith Room_nailsmith
    ///   door_Ruin_Elevator     Lemm          Ruins1_05b
    ///   right2                 Jinn          Room_Jinn (no rescue: open as soon as the plaza is)
    ///   right1                 the Charm Exchange machine, a room of its own (Room_Mender_House; 0.9.149)
    ///                          (right1 was kept for the Grubfather, hub stage 5: he'll need another spot)
    ///   left1                  Queen's Station and the Nailmasters' dojos (0.9.47, see Dojos; it sits high up: claws needed)
    ///
    /// Jinn lives in Jiji's hut in Steel Soul, and Jiji's door is now the way to the plaza, so she
    /// has moved in through the plaza's lower right exit. She buys Rancid Eggs (the run's egg sink).
    ///
    /// None of these rooms ever appear in a loop (LoopPlans.Excluded).
    /// </summary>
    internal static class Market
    {
        public const string Plaza = "Ruins2_04";
        public const string Entrance = "left2";
        public const string TownDoor = "door_jiji";

        private sealed class Stall
        {
            public string Npc, Door, Scene, Gate;
            public string HomeScene;   // where the door leads in the base game
            public string HomeGate;    // and at which gate, when the plaza has two ways to that room
            public bool NoRescue;      // trades from the moment the plaza is clear
            public string[] SealInRoom = new string[0];
            /// <summary>Ways out of the stall back to the plaza; just the way in unless set.</summary>
            public string[] Exits;
        }

        private static readonly Stall[] Stalls =
        {
            new Stall { Npc = "Salubra", Door = "door_Ruin_House_01", HomeScene = "Ruins_House_01", Scene = "Room_Charm_Shop", Gate = "left1" },
            new Stall { Npc = "LegEater", Door = "door_Ruin_House_02", HomeScene = "Ruins_House_02", Scene = "Fungus2_26", Gate = "left1" },
            new Stall { Npc = "Nailsmith", Door = "door_Ruin_House_03", HomeScene = "Ruins_House_03", Scene = "Room_nailsmith", Gate = "left1" },
            new Stall { Npc = "Lemm", Door = "door_Ruin_Elevator", HomeScene = "Ruins_Elevator", Scene = "Ruins1_05b", Gate = "top1",
                    // Dropping in from above lands by his shop; its lever door to the street opens from that side.
                    Exits = new[] { "top1", "left1" }, SealInRoom = new[] { "bot1", "right1" } },
            new Stall { Npc = "Jinn", Door = "right2", HomeScene = "Ruins2_06", HomeGate = "left2", Scene = "Room_Jinn", Gate = "left1", NoRescue = true },
            // The Charm Exchange machine's own room (0.9.149): it stood in the plaza itself until then.
            new Stall { Npc = "Exchange", Door = "right1", HomeScene = "Ruins2_06", HomeGate = "left1",
                Scene = ExchangeSites.MachineRoom, Gate = ExchangeSites.MachineRoomGate, NoRescue = true },
        };

        /// <summary>Rooms that belong to the market and are kept out of the loops.</summary>
        public static readonly string[] Scenes = new[] { Plaza, "Room_Charm_Shop", "Fungus2_26", "Room_nailsmith", "Ruins1_05b", "Room_Jinn", "Crossroads_38", ExchangeSites.MachineRoom }
            .Concat(Dojos.Scenes).ToArray();

        public static bool Open => BorrowedLightMod.LS != null && BorrowedLightMod.LS.MarketOpen;

        /// <summary>Between loops, in the plaza or one of its stalls.</summary>
        public static bool InMarket()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || ls.LoopActive || GameManager.instance == null) return false;
            return Scenes.Contains(GameManager.instance.sceneName);
        }

        private static bool StallOpen(Stall s) => Open && (s.NoRescue || DirtmouthFigures.IsRescued(s.Npc));

        /// <summary>Set when a shut door sent the Knight back into the plaza: say why once they're in.</summary>
        private static string pendingNotice;

        /// <summary>Vendors who've moved off the street: rescued, with the market open.</summary>
        public static bool MovedIn(string npcId) => Open && (Stalls.Any(s => s.Npc == npcId && !s.NoRescue) || Dojos.IsNailmaster(npcId));

        public static void Hook()
        {
            // The doors the market uses are locked in a fresh game (Jiji's needs a Simple Key, and
            // two of the plaza's are opened from the far side). In a Borrowed Light run they're open.
            Modding.ModHooks.GetPlayerBoolHook += (name, orig) =>
            {
                if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return orig;
                // 0.9.289 (user): Jiji's door stays locked (the game's own locked door) until the first descent is done.
                if (name == nameof(PlayerData.jijiDoorUnlocked))
                    return !BorrowedLightMod.GS.PlazaAfterFirstDescent || BorrowedLightMod.LS.LoopsCompleted >= 1;
                return name == nameof(PlayerData.bathHouseOpened) || name == nameof(PlayerData.city2_sewerDoor) ? true : orig;
            };

            // Some doors don't go where their TransitionPoint says. In Steel Soul, Jinn lives in
            // Jiji's hut and the game points that door at her room after we've pointed it at the
            // plaza; the plaza's Pleasure House door opens by its own script, sealed or not, and goes
            // to the base-game room. So the trips themselves are checked as they start.
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Market door check failed: {e.Message}"); }
                orig(self, info);
            };
        }

        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || ls.LoopActive) return;
            string to = info.SceneName;
            if (string.IsNullOrEmpty(to) || to == from) return;

            if (from == LoopChain.HubScene)
            {
                if (to == "Room_Jinn" || to == "Room_Ouiji") Send(info, $"Jiji's door went to {to}", Plaza, Entrance);
                return;
            }
            Stall fromStall = Stalls.FirstOrDefault(st => st.Scene == from);
            if (fromStall != null)
            {
                // A stall's ways out lead back to its door, whatever their TransitionPoints say.
                if (to == Plaza || to == LoopChain.HubScene || !Alive() || to.StartsWith("Menu_") || to.StartsWith("Quit_")) return;
                Send(info, $"{from} led to {to}[{info.EntryGateName}]", Plaza, fromStall.Door);
                return;
            }
            if (from != Plaza) return;

            // The way in is also the way home. Its TransitionPoint is pointed at Dirtmouth, but in
            // 0.6.4 it couldn't be left by (no log to say why): send the trip home here as well.
            if (to == EntranceLeadsTo)
            {
                Send(info, $"{Entrance} went to {to}", LoopChain.HubScene, TownDoor);
                return;
            }

            Stall stall = Stalls.FirstOrDefault(st => st.Scene == to
                || (st.HomeScene == to && (st.HomeGate == null || st.HomeGate == info.EntryGateName)));
            if (stall != null)
            {
                if (StallOpen(stall))
                {
                    if (to != stall.Scene) Send(info, $"{stall.Door} went to {to}", stall.Scene, stall.Gate);
                }
                else
                {
                    pendingNotice = stall.NoRescue ? null
                        : !Open ? "The door won't budge. Not while the plaza's guards still stand."
                        : "The door won't budge. Nobody has moved in here yet.";
                    Send(info, $"{stall.Door} is shut", Plaza, stall.Door);
                }
                return;
            }
            // The plaza's other ways out lead on into the City: back in by the door instead.
            if (!PlazaNeighbours.Contains(to) || !Alive()) return;
            Send(info, $"the plaza led to {to}[{info.EntryGateName}]", Plaza, Entrance);
        }

        /// <summary>Where the plaza's way in (left2) leads in the base game.</summary>
        private const string EntranceLeadsTo = "Abyss_01";

        private static readonly string[] PlazaNeighbours = { "Ruins2_01_b", "Ruins2_06", "Ruins2_10b", "Ruins_Bathhouse" };

        private static bool Alive()
        {
            HeroController hero = HeroController.SilentInstance;
            return hero != null && !hero.cState.dead && PlayerData.instance.GetInt(nameof(PlayerData.health)) > 0;
        }

        private static void Send(GameManager.SceneLoadInfo info, string why, string scene, string gate)
        {
            BorrowedLightMod.Instance.Log($"Market: {why}; on to {scene}[{gate}]");
            info.SceneName = scene;
            info.EntryGateName = gate;
        }

        /// <summary>
        /// 0.9.298 (user): while Jiji's door is locked (before the first descent is done) it offers nothing: no "Inspect"
        /// arrow. Its talk machine ("npc_control" on "Jiji Door") has an off state of its own; the room starts afresh when the Knight comes home.
        /// </summary>
        private static IEnumerator QuietLockedDoor()
        {
            for (float t = 0f; t < 6f; t += 0.5f)
            {
                yield return new WaitForSeconds(0.5f);
                if (GameManager.instance.sceneName != LoopChain.HubScene) yield break;
                PlayMakerFSM talk = Object.FindObjectsOfType<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "npc_control" && f.gameObject.name == "Jiji Door");
                if (talk == null) continue;
                if (talk.ActiveStateName == "Off")
                {
                    BorrowedLightMod.Instance.Log("Market: Jiji's locked door offers no prompt until the plaza opens");
                    yield break;
                }
                talk.SendEvent("NPC CONTROL OFF");
            }
            BorrowedLightMod.Instance.LogWarn("Market: couldn't quiet Jiji's locked door");
        }

        /// <summary>Every room change between loops: points the market's doors where they go.</summary>
        public static void OnRoomEntered(string scene)
        {
            ScreenNote.Hide();   // the plaza's count, if it was showing
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || BorrowedLightMod.LS.LoopActive) return;
            if (Scenes.Contains(scene))
            {
                try { NoBench(scene); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Market: bench: {e.Message}"); }
            }
            Dojos.OnRoomEntered(scene);

            if (scene == LoopChain.HubScene)
            {
                Point(scene, TownDoor, Plaza, Entrance);
                if (PlayerData.instance != null && !PlayerData.instance.GetBool(nameof(PlayerData.jijiDoorUnlocked))) GameManager.instance.StartCoroutine(QuietLockedDoor());
                return;
            }
            if (scene == Plaza)
            {
                Safety.SafeGround.Reset();
                WirePlaza();

                int visit = ++plazaVisit;
                GameManager.instance.StartCoroutine(LogExitsSoon(scene, visit));
                if (Open) GameManager.instance.StartCoroutine(KeepQuiet());
                else GameManager.instance.StartCoroutine(WatchForCleared(visit));
                if (Open && !BorrowedLightMod.LS.PlazaQuietSaid) GameManager.instance.StartCoroutine(SayQuiet(visit));   // missed last time
                if (pendingNotice != null)
                {
                    string notice = pendingNotice;
                    pendingNotice = null;
                    GameManager.instance.StartCoroutine(SayAfterEntering(notice));
                }
                return;
            }
            Stall stall = Stalls.FirstOrDefault(s => s.Scene == scene);
            if (stall != null)
            {
                Safety.SafeGround.Reset();
                string[] exits = stall.Exits ?? new[] { stall.Gate };
                // A room that isn't in the randomizer's data (Room_Jinn) may name its door differently:
                // then every way out leads back to the plaza.
                if (!exits.Any(g => Exits(scene).Any(t => t.name == g)))
                {
                    exits = Exits(scene).Select(t => t.name).ToArray();
                    BorrowedLightMod.Instance.Log($"Market: {scene} has no {stall.Gate}; its exits are {string.Join(", ", exits)}");
                }
                foreach (string gate in exits) Point(scene, gate, Plaza, stall.Door);
                foreach (string gate in stall.SealInRoom) Shut(scene, gate);
                if (stall.Npc == "Nailsmith") DearerNails();
            }
        }

        /// <summary>
        /// No resting in the plaza or any of its rooms (user): the Nailmasters' huts from 0.9.300, all of them, Leg Eater's
        /// among them, from 0.10.2. A bench there stays as furniture, unlit.
        /// </summary>
        private static void NoBench(string scene)
        {
            foreach (RestBench b in Object.FindObjectsOfType<RestBench>())
            {
                if (b.gameObject.scene.name != scene) continue;
                foreach (PlayMakerFSM f in b.GetComponentsInChildren<PlayMakerFSM>(true)) f.enabled = false;
                foreach (Collider2D c in b.GetComponentsInChildren<Collider2D>(true)) c.enabled = false;   // the trigger works with its scripts off
                b.enabled = false;
                foreach (Transform t in b.transform) t.gameObject.SetActive(false);   // its light, its motes, its prompt
                BorrowedLightMod.Instance.Log($"Market: the bench in {scene} is only furniture here ({b.name})");
            }
        }

        /// <summary>
        /// 0.10.0: the Shell pays half again as much for the Nailsmith's work (375, 1200, 3000 and 6000 Geo, where the
        /// base game asks 250, 800, 2000 and 4000; the Pale Ore stays the same). His machine reads each price from the
        /// game's text ("Price String") into "Upgrade Cost", and "Send Text" hands that to the yes/no box, which shows
        /// it and takes it. So the price is raised as "Send Text" begins, always from the text's own number: asking
        /// twice can't raise it twice.
        /// </summary>
        private static void DearerNails()
        {
            float times = Blessings.BlessingRules.NailUpgradeCostMultiplier;
            if (Mathf.Approximately(times, 1f)) return;
            PlayMakerFSM talk = Object.FindObjectsOfType<PlayMakerFSM>()
                .FirstOrDefault(f => f.FsmName == "Conversation Control" && f.gameObject.name == "Nailsmith");
            FsmState ask = talk?.FsmStates.FirstOrDefault(s => s.Name == "Send Text");
            FsmString usual = talk?.FsmVariables.FindFsmString("Price String");
            FsmInt cost = talk?.FsmVariables.FindFsmInt("Upgrade Cost");
            if (ask == null || usual == null || cost == null)
            {
                BorrowedLightMod.Instance.LogWarn("Nailsmith: his price couldn't be found; the Shell pays the usual one");
                return;
            }
            ask.AddFirstAction(new Lambda(() =>
            {
                if (!int.TryParse(usual.Value, out int geo)) { BorrowedLightMod.Instance.LogWarn($"Nailsmith: \"{usual.Value}\" isn't a price; left as it is"); return; }
                cost.Value = Mathf.RoundToInt(geo * times);
                BorrowedLightMod.Instance.Log($"Nailsmith: the Shell is asked for {cost.Value} Geo (usually {geo})");
            }));
        }

        /// <summary>The plaza's way home, its open stalls' doors, and everything else shut.</summary>
        private static void WirePlaza()
        {
            Point(Plaza, Entrance, LoopChain.HubScene, TownDoor);
            foreach (Stall s in Stalls)
            {
                if (StallOpen(s)) Point(Plaza, s.Door, s.Scene, s.Gate);
                else Shut(Plaza, s.Door);
            }
            // The upper left exit: Queen's Station and the dojos, once the plaza is clear (0.9.47).
            if (Dojos.StationOpen) Point(Plaza, Dojos.PlazaGate, Dojos.Station, Dojos.StationEntrance);
            foreach (string gate in new[] { "left1", "right1", "right2" })
                if (!(gate == Dojos.PlazaGate && Dojos.StationOpen) && !Stalls.Any(s => s.Door == gate && StallOpen(s))) Shut(Plaza, gate);
        }

        /// <summary>
        /// The room's own exits. A shut door sends the Knight back into the plaza, so the plaza loads
        /// again while the old copy is still there: in 0.8.1 the doors were pointed on the old copy,
        /// and the new one kept the City's own exits (every way out led back into the plaza). When
        /// two copies are loaded, only the active scene's count.
        /// </summary>
        internal static IEnumerable<TransitionPoint> Exits(string scene) =>
            Object.FindObjectsOfType<TransitionPoint>().Where(t => SceneObjects.IsLive(t.gameObject, scene));

        internal static void Point(string scene, string gate, string toScene, string toGate)
        {
            TransitionPoint tp = Exits(scene).FirstOrDefault(t => t.name == gate);
            if (tp == null) { BorrowedLightMod.Instance.LogWarn($"Market: no {scene}[{gate}]"); return; }
            if (tp.targetScene != toScene)
                BorrowedLightMod.Instance.Log($"Market: {scene}[{gate}] led to {tp.targetScene}[{tp.entryPoint}]; now {toScene}[{toGate}]");
            tp.targetScene = toScene;
            tp.entryPoint = toGate;
            Collider2D c = tp.GetComponent<Collider2D>();
            if (c != null) c.enabled = true;
        }

        private static void Shut(string scene, string gate)
        {
            TransitionPoint tp = Exits(scene).FirstOrDefault(t => t.name == gate);
            if (tp != null) Rewiring.Seal(scene, tp);
        }

        // ---- Clearing the plaza ----

        private static List<HealthManager> Enemies(string scene) =>
            Object.FindObjectsOfType<HealthManager>()
                .Where(h => h != null && SceneObjects.IsLive(h.gameObject, scene) && h.gameObject.activeInHierarchy && !h.isDead)
                .ToList();

        /// <summary>
        /// Enemies already killed stay dead, through leaving and coming back, saving and quitting or
        /// a reload: otherwise the plaza is a Geo farm (0.6.2). They're remembered by name, which
        /// is unique among the plaza's enemies.
        ///
        /// plazaVisit counts arrivals in the plaza. A reload keeps the scene name, so a watcher from the visit
        /// before would carry on and count the unloaded enemies as killed (0.6.3: a shut door's
        /// trip back into the plaza cleared it at once). Each watcher stops when its visit is over.
        /// </summary>
        private static int plazaVisit;

        private static IEnumerator WatchForCleared(int visit)
        {
            List<string> fallen = BorrowedLightMod.LS.PlazaFallen;
            var alive = new Dictionary<string, HealthManager>();

            // The room's enemies come in over the first second or so: put away the fallen as they appear.
            for (float t = 0f; t < 1.5f; t += 0.25f)
            {
                foreach (HealthManager h in Enemies(Plaza))
                {
                    if (fallen.Contains(h.name)) h.gameObject.SetActive(false);
                    else alive[h.name] = h;
                }
                yield return new WaitForSeconds(0.25f);
                if (visit != plazaVisit || GameManager.instance.sceneName != Plaza) yield break;
            }
            BorrowedLightMod.Instance.Log($"Market: the plaza holds {alive.Count} enemies ({fallen.Count} already fallen): {string.Join(", ", alive.Keys)}");

            int lastCount = alive.Count;
            float sinceChange = 0f;
            while (visit == plazaVisit && GameManager.instance.sceneName == Plaza)
            {
                HeroController hero = HeroController.instance;
                if (hero != null && hero.cState.transitioning) yield break;   // leaving: unloading isn't killing
                foreach (HealthManager h in Enemies(Plaza))
                    if (!fallen.Contains(h.name) && !alive.ContainsKey(h.name)) alive[h.name] = h;   // a late arrival
                // Some enemies' bodies are destroyed when they die (0.9.17: the watcher took a destroyed
                // one for the room unloading and stopped, so the plaza only opened on the next visit).
                // The room unloading destroys every one of them at once; a death destroys one.
                List<string> names = alive.Keys.ToList();
                int gone = names.Count(n => alive[n] == null);
                if (gone > 0 && gone == names.Count && names.Count > 1) yield break;   // the room went, not them
                if (gone > 0)
                {
                    // One more frame, in case it's the room going after all (a quit with one left).
                    yield return null;
                    hero = HeroController.instance;
                    if (visit != plazaVisit || GameManager.instance == null || GameManager.instance.sceneName != Plaza
                        || UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != Plaza
                        || hero == null || hero.cState.transitioning) yield break;
                }
                foreach (string name in names)
                {
                    HealthManager h = alive[name];
                    if (h == null || h.isDead || !h.gameObject.activeInHierarchy)
                    {
                        alive.Remove(name);
                        if (!fallen.Contains(name)) fallen.Add(name);
                        if (h == null) BorrowedLightMod.Instance.Log($"Market: {name} fell (its body was removed)");
                    }
                }
                if (alive.Count == 0)
                {
                    ScreenNote.Hide();
                    OpenMarket();
                    yield break;
                }
                // The last few are counted on screen.
                if (alive.Count <= 3) ScreenNote.Show(alive.Count == 1 ? "1 enemy left" : $"{alive.Count} enemies left");
                else ScreenNote.Hide();
                if (alive.Count != lastCount) { lastCount = alive.Count; sinceChange = 0f; }
                sinceChange += 0.5f;
                if (sinceChange == 60f)   // a minute with no kills: say who's left, in case one can't be reached
                    BorrowedLightMod.Instance.Log($"Market: still {alive.Count} left: {string.Join(", ", alive.Values.Select(h => $"{h.name} at ({h.transform.position.x:0}, {h.transform.position.y:0})"))}");
                yield return new WaitForSeconds(0.5f);
            }
        }

        /// <summary>
        /// Once the room has settled: the doors pointed again (in case a second copy of the room
        /// was still loading the first time), then where each exit leads and whether it can be touched.
        /// </summary>
        private static IEnumerator LogExitsSoon(string scene, int visit)
        {
            yield return new WaitForSeconds(1f);
            if (GameManager.instance.sceneName != scene || visit != plazaVisit) yield break;
            WirePlaza();
            foreach (TransitionPoint tp in Exits(scene))
            {
                Collider2D c = tp.GetComponent<Collider2D>();
                BorrowedLightMod.Instance.Log($"Market: {scene}[{tp.name}] -> {tp.targetScene}[{tp.entryPoint}], trigger {(c == null ? "none" : c.enabled ? "on" : "off")}");
            }
        }

        private static IEnumerator SayAfterEntering(string text)
        {
            HeroController hero = HeroController.instance;
            float waited = 0f;
            while (waited < 5f && (hero == null || hero.cState.transitioning || !hero.CanInput()))
            {
                waited += 0.1f;
                yield return new WaitForSeconds(0.1f);
                hero = HeroController.instance;
            }
            Talk.Say(text);
        }

        private const string QuietLine = "The plaza falls quiet.<br>Those you've brought back to Dirtmouth can set up shop here now.";

        private static void OpenMarket()
        {
            BorrowedLightMod.LS.MarketOpen = true;
            BorrowedLightMod.Instance.Log("Market: the plaza is clear; rescued vendors move in");
            WirePlaza();   // open the rescued vendors' doors now
            ExchangeSites.OnMarketOpened();
            GameManager.instance.StartCoroutine(KeepQuiet());
            GameManager.instance.StartCoroutine(SayQuiet(plazaVisit));
        }

        /// <summary>
        /// The message once the last enemy's death has played out and the Knight is standing still
        /// on the ground. Said straight away in 0.6 to 0.8.1, it never showed until the plaza was
        /// entered again. If it's missed again, the next arrival in the plaza says it.
        /// </summary>
        private static IEnumerator SayQuiet(int visit)
        {
            yield return new WaitForSeconds(1f);
            float waited = 0f;
            while (waited < 8f)
            {
                if (visit != plazaVisit || GameManager.instance.sceneName != Plaza)
                {
                    BorrowedLightMod.Instance.Log("Market: left the plaza before the quiet could be said; it'll be said next time");
                    yield break;
                }
                HeroController hero = HeroController.instance;
                if (hero != null && hero.cState.onGround && !hero.cState.attacking && !hero.cState.recoiling && hero.acceptingInput) break;
                waited += 0.1f;
                yield return new WaitForSeconds(0.1f);
            }
            BorrowedLightMod.Instance.Log($"Market: saying the plaza is quiet ({1f + waited:0.0}s after the last fall)");
            Talk.Say(QuietLine, afterwards: () =>
            {
                BorrowedLightMod.LS.PlazaQuietSaid = true;
                BorrowedLightMod.Instance.Log("Market: the quiet was said and read");
            });
        }

        /// <summary>Once the market is open, the plaza's enemies stay gone.</summary>
        private static IEnumerator KeepQuiet()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return i == 0 ? null : new WaitForSeconds(0.5f);
                foreach (HealthManager h in Enemies(Plaza)) h.gameObject.SetActive(false);
            }
        }
    }
}

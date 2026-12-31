using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using BorrowedLight.Guardians;
using Modding;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Descents that end in a dream of Godhome's.
    ///
    /// Descent 12 (0.10.5, user): the echo. Its guardian is the harder, dreamt form of one already beaten this
    /// run, drawn at random (EchoOf). The run isn't won yet, so a death in it is recorded as the run's loss, as
    /// one against the Pure Vessel is.
    ///
    /// Loops past the last (0.9.73), in a save whose Pure Vessel has fallen: each ends not in a guardian's
    /// room but in a dream, one of Godhome's harder fights, reached the way the finale is (the loop's
    /// last exit leads into the arena's door_dreamEnter, as a Hall of Gods statue sends you).
    ///
    /// The fights not yet had in this save come first, at random; once all have been, any of them
    /// again, at random (never the one just fought). Won: the dream returns the Knight to Dirtmouth
    /// and the loop ends as any other, its reward waiting right of the well. Lost: a death in the
    /// dream is real, as in the finale; the run ends there and the save breaks like any Steel Soul
    /// save. The run's record (it was already recorded as won) keeps how far it went.
    ///
    /// The loop itself is shaped as before, around a world guardian's way in (any, fought or not);
    /// only its last link is sent into the dream instead.
    /// </summary>
    internal static class Endless
    {
        private static LocalSettings LS => BorrowedLightMod.LS;

        /// <summary>The Knight died in a dream arena: the run is over (until the menu).</summary>
        public static bool Fell { get; private set; }
        private static bool waking;

        /// <summary>Who the Knight fell to in a dream, for the run's summary; null otherwise (0.10.5).</summary>
        public static string FellTo { get; private set; }

        private static GuardianInfo A(string id, string name, string scene, int count, params string[] bosses) =>
            new GuardianInfo { Id = id, Name = name, Tier = 6, Scene = scene, BossObjects = bosses, BossCount = count };

        private static GuardianInfo With(GuardianInfo g, params string[] bodies) { g.Bodies = bodies; return g; }

        /// <summary>
        /// Godhome's harder fights. Each is seen falling by the arena's own word (BossSceneController's
        /// OnBossesDead) and, where the boss's object name is known, by its death too. The Pure Vessel
        /// (the finale) and the Radiance are left out.
        /// </summary>
        public static readonly List<GuardianInfo> Arenas = new List<GuardianInfo>
        {
            A("GG_Nightmare_King_Grimm", "Nightmare King Grimm", "GG_Grimm_Nightmare", 1, "Nightmare Grimm Boss"),
            A("GG_Troupe_Master_Grimm", "Troupe Master Grimm", "GG_Grimm", 1, "Grimm Boss"),
            With(A("GG_Sisters_of_Battle", "Sisters of Battle", "GG_Mantis_Lords_V", 1), "Mantis Lord").Last("Mantis Lord S"),   // they bow: the arena tells it
            A("GG_Great_Nailsage_Sly", "Great Nailsage Sly", "GG_Sly", 1),
            A("GG_Oro_and_Mato", "Brothers Oro & Mato", "GG_Nailmasters", 1),
            A("GG_Paintmaster_Sheo", "Paintmaster Sheo", "GG_Painter", 1, "Sheo Boss"),
            // His second body's fall ends it. The arena says so only 10 s later, time enough for a stray orb to kill (0.10.5).
            With(A("GG_Soul_Tyrant", "Soul Tyrant", "GG_Soul_Tyrant", 1, "Dream Mage Lord Phase2"), "Dream Mage Lord"),
            A("GG_Lost_Kin", "Lost Kin", "GG_Lost_Kin", 1, "Lost Kin"),
            With(A("GG_Failed_Champion", "Failed Champion", "GG_Failed_Champion", 1), "False Knight Dream", "Head"),   // "dies" at each stagger: the arena tells it
            A("GG_Markoth", "Markoth", "GG_Ghost_Markoth_V", 1, "Ghost Warrior Markoth"),
            A("GG_Grey_Prince_Zote", "Grey Prince Zote", "GG_Grey_Prince_Zote", 1, "Grey Prince"),
            A("GG_White_Defender", "White Defender", "GG_White_Defender", 1, "White Defender"),
            A("GG_Winged_Nosk", "Winged Nosk", "GG_Nosk_Hornet", 1, "Hornet Nosk"),
            A("GG_Uumuu", "Uumuu", "GG_Uumuu_V", 1),
            A("GG_Watcher_Knights", "Watcher Knights", "GG_Watcher_Knights", 6, "Black Knight"),
            A("GG_Traitor_Lord", "Traitor Lord", "GG_Traitor_Lord", 1, "Mantis Traitor Lord"),
            A("GG_Hornet_Sentinel", "Hornet Sentinel", "GG_Hornet_2", 1, "Hornet Boss 2"),
            A("GG_Collector", "The Collector", "GG_Collector_V", 1, "Jar Collector"),
            A("GG_Hive_Knight", "Hive Knight", "GG_Hive_Knight", 1, "Hive Knight"),
        };

        public static GuardianInfo Get(string id) => id == null ? null : Arenas.FirstOrDefault(a => a.Id == id);

        /// <summary>This loop ends in a dream: descent 12's echo, or any past the last in a won save.</summary>
        public static bool IsDreamLoop(int loop) => IsPastLast(loop) || IsEcho(loop);

        private static bool IsPastLast(int loop) => (loop > LoopPlans.RunLoops || BorrowedLightMod.GS.TestEndless) && Finale.Beaten;

        /// <summary>Each guardian of the world with a harder, dreamt form: descent 12's echo is one of these (user).</summary>
        private static readonly Dictionary<string, string> EchoOf = new Dictionary<string, string>
        {
            { "False_Knight", "GG_Failed_Champion" },
            { "Broken_Vessel", "GG_Lost_Kin" },
            { "Dung_Defender", "GG_White_Defender" },
            { "Soul_Master", "GG_Soul_Tyrant" },
            { "Mantis_Lords", "GG_Sisters_of_Battle" },
            { "Nosk", "GG_Winged_Nosk" },
        };

        /// <summary>
        /// Descent 12 ends in an echo, if a guardian that has one was beaten on the way (else it draws from tier
        /// IV, as before 0.10.5). A guardian drawn already stands: a run under way keeps the one it has.
        /// </summary>
        private static bool IsEcho(int loop)
        {
            if (LS == null || !LS.IsBorrowedLight || loop > LoopPlans.RunLoops) return false;
            if (BorrowedLightMod.GS.TestEcho) return true;
            if (loop != LoopPlans.RunLoops || !BorrowedLightMod.GS.EchoGuardian) return false;
            if (LS.GuardianByLoop.TryGetValue(loop, out GuardianPick saved)) return Get(saved.Id) != null;
            return EchoesFor(loop).Count > 0;
        }

        /// <summary>The dreams of the guardians beaten before this loop, the one that opens descent 4 among them.</summary>
        private static List<GuardianInfo> EchoesFor(int loop)
        {
            var beaten = new HashSet<string>(LS.GuardianByLoop.Where(kv => kv.Key < loop).Select(kv => kv.Value.Id));
            if (loop > 4) beaten.UnionWith(LoopPlans.OpeningGuardians());
            return EchoOf.Where(e => beaten.Contains(e.Key)).Select(e => Get(e.Value)).Where(a => a != null).ToList();
        }

        /// <summary>The Knight is in this loop's dream arena.</summary>
        public static bool InDream =>
            LS != null && LS.LoopActive && LS.Layout != null && LS.Layout.Dream
            && GameManager.instance != null && GameManager.instance.sceneName == LoopChain.GuardianScene;

        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Endless: {e}"); }
                orig(self, info);
            };
            ModHooks.BeforePlayerDeadHook += OnDeath;
            BenchWaking.Hook();
        }

        public static void OnLoad()
        {
            Fell = false;
            waking = false;
            FellTo = null;
            BenchWaking.Reset();
        }

        /// <summary>
        /// The loop's dream: drawn the first time the loop is generated, and kept. The fights not yet
        /// had in this save first; then any, but not the last loop's.
        /// </summary>
        public static GuardianInfo ArenaFor(int loop, int runSeed)
        {
            if (LS.GuardianByLoop.TryGetValue(loop, out GuardianPick saved) && Get(saved.Id) != null && !Repeats(loop, saved.Id))
                return Get(saved.Id);
            if (!IsPastLast(loop)) return EchoArena(loop, runSeed);
            var had = new HashSet<string>(LS.GuardianByLoop.Where(kv => kv.Key < loop).Select(kv => kv.Value.Id));
            var rng = new System.Random(unchecked(runSeed * 17 + loop * 7919));
            List<GuardianInfo> options = Arenas.Where(a => !had.Contains(a.Id)).ToList();
            bool again = options.Count == 0;
            if (again)
            {
                string last = LS.GuardianByLoop.TryGetValue(loop - 1, out GuardianPick prev) ? prev.Id : null;
                options = Arenas.Where(a => a.Id != last).ToList();
            }
            GuardianInfo arena = options[rng.Next(options.Count)];
            LS.GuardianByLoop[loop] = new GuardianPick { Id = arena.Id, Entry = Finale.EntryGate, Exit = Finale.EntryGate };
            BorrowedLightMod.Instance.Log($"Loop {loop}, past the last: it ends in a dream of {arena.Name} ({arena.Scene}){(again ? ", fought before: every dream has been had" : $", one of {options.Count} not yet had")}");
            return arena;
        }

        /// <summary>The echo at the end of descent 12, drawn from the run's seed. ForceGuardian names one for testing.</summary>
        private static GuardianInfo EchoArena(int loop, int runSeed)
        {
            List<GuardianInfo> echoes = EchoesFor(loop);
            int beaten = echoes.Count;
            if (beaten == 0) echoes = EchoOf.Values.Select(Get).ToList();   // TestEcho, before any has been beaten
            // Those not fought as echoes yet, if any are left (only testing brings more than one a run).
            List<GuardianInfo> unmet = echoes.Where(a => !LS.GuardianByLoop.Any(kv => kv.Key < loop && kv.Value.Id == a.Id)).ToList();
            if (unmet.Count > 0) echoes = unmet;
            string force = BorrowedLightMod.GS.ForceGuardian;
            GuardianInfo arena = echoes[new System.Random(unchecked(runSeed * 23 + loop * 7919)).Next(echoes.Count)];
            if (!string.IsNullOrEmpty(force) && EchoOf.Any(e => e.Key == force || e.Value == force))
                arena = Get(EchoOf.First(e => e.Key == force || e.Value == force).Value);
            LS.GuardianByLoop[loop] = new GuardianPick { Id = arena.Id, Entry = Finale.EntryGate, Exit = Finale.EntryGate };
            BorrowedLightMod.Instance.Log($"Loop {loop}: it ends in an echo, the dream of {arena.Name} ({arena.Scene}); " +
                (beaten > 0 ? $"one of {echoes.Count} from guardians beaten this run: {string.Join(", ", echoes.Select(a => a.Name).ToArray())}" : "none beaten yet has one, so any of the six (testing)"));
            return arena;
        }

        /// <summary>The generated loop, shaped around a world guardian's way in, now ends in its dream instead.</summary>
        public static LoopLayout IntoDream(LoopLayout layout, GuardianInfo arena)
        {
            string shapedFor = $"{layout.GuardianScene}[{layout.GuardianEntry}]";
            string dream = $"{arena.Scene}[{Finale.EntryGate}]";
            int changed = 0;
            foreach (ChainLink link in layout.MainPath)
                if (link.Entry == shapedFor) { link.Entry = dream; changed++; }
            if (changed == 0)
            {
                // The last link, whatever it led to.
                ChainLink last = layout.MainPath.LastOrDefault();
                if (last != null) { last.Entry = dream; changed++; }
            }
            string through = QuietRoom(layout, dream);
            BorrowedLightMod.Instance.Log($"  The way into {shapedFor} leads into the dream instead: {dream} ({changed} link{(changed == 1 ? "" : "s")}){through}");
            layout.GuardianId = arena.Id;
            layout.GuardianScene = arena.Scene;
            layout.GuardianEntry = Finale.EntryGate;
            layout.GuardianExit = Finale.EntryGate;
            layout.Dream = true;
            return layout;
        }

        /// <summary>
        /// 0.10.6 (user): the last link goes through a quiet room first (LoopPlans.DreamThreshold), with the dream past
        /// its far side. A guardian's room can be walked back out of until the fight begins; a dream can't, so this
        /// is the last chance to turn back or change something. Left by a left exit, it's entered at its right end.
        /// </summary>
        private static string QuietRoom(LoopLayout layout, string dream)
        {
            const string room = LoopPlans.DreamThreshold;
            int at = layout.MainPath.FindLastIndex(l => l.Entry == dream);
            if (at < 0 || layout.MainPath.Any(l => l.Entry.StartsWith(room + "[") || l.Exit.StartsWith(room + "["))) return "";
            bool leftward = Gate.Parse(layout.MainPath[at].Exit).Name.StartsWith("left");
            string near = leftward ? "right1" : "left1", far = leftward ? "left1" : "right1";
            layout.MainPath[at].Entry = $"{room}[{near}]";
            layout.MainPath.Insert(at + 1, new ChainLink { Exit = $"{room}[{far}]", Entry = dream });
            return $", through the quiet room {room}, {near} to {far}";
        }

        /// <summary>
        /// A layout made early still holds: false for a dream's from before 0.10.6, with no quiet room, or (testing) one
        /// whose echo has been fought since; it's laid out again.
        /// </summary>
        public static bool UpToDate(int loop, LoopLayout layout) =>
            !layout.Dream || layout.MainPath.Any(l => l.Entry.StartsWith(LoopPlans.DreamThreshold + "[")) && !Repeats(loop, layout.GuardianId);

        /// <summary>Testing's "Echo next descent" makes many echoes in one run: not the same one twice while there are others.</summary>
        private static bool Repeats(int loop, string id) =>
            BorrowedLightMod.GS.TestEcho && !IsPastLast(loop) && LS.GuardianByLoop.Any(kv => kv.Key < loop && kv.Value.Id == id)
            && EchoesFor(loop).Any(a => !LS.GuardianByLoop.Any(kv => kv.Key < loop && kv.Value.Id == a.Id));

        private static int Level => Finale.Beaten ? BorrowedLightMod.GS.EndlessBossLevel : BorrowedLightMod.GS.EchoBossLevel;

        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            if (LS == null || !LS.IsBorrowedLight || !LS.LoopActive || LS.Layout == null || !LS.Layout.Dream) return;
            string arena = LoopChain.GuardianScene;

            // Into the dream: as a Hall of Gods statue sends you, like the finale.
            if (info.SceneName == arena && from != arena)
            {
                info.EntryGateName = Finale.EntryGate;
                info.Visualization = GameManager.SceneLoadVisualizations.GodsAndGlory;
                info.PreventCameraFadeOut = true;
                info.EntryDelay = 0f;
                GuardianInfo boss = Get(LS.Layout.GuardianId);
                BorrowedLightMod.Instance.Log($"Endless: from {from}, the Knight dreams of {boss?.Name ?? LS.Layout.GuardianId} ({arena}, level {Level})");
                try { PlayerData.instance.SetString("dreamReturnScene", LoopChain.HubScene); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Endless: couldn't set the dream's return: {e.Message}"); }
                try { Finale.SetUpBossScene(Tithes.BossLevel(Level), GuardianTracker.ArenaSaysDead); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Endless: couldn't set up the arena: {e}"); }
                return;
            }

            // Out of it with the fall unseen (the menu aside): Godhome lets the Knight go once the boss
            // is dead or once they've died. Dead, a death the watch missed; alive, a fall it missed.
            if (from == arena && !LS.GuardianDefeated && !Fell
                && !info.SceneName.StartsWith("Menu_") && !info.SceneName.StartsWith("Quit_"))
            {
                if (PlayerData.instance.health <= 0) DreamDeath($"left the dream dead, to {info.SceneName}");
                else
                {
                    BorrowedLightMod.Instance.LogWarn($"Endless: the dream let the Knight go alive, to {info.SceneName}, with its fall unseen; counted as won");
                    GuardianTracker.ArenaSaysDead();
                }
            }

            // Out of it: anywhere in Godhome means home.
            if (from == arena && info.SceneName != LoopChain.HubScene
                && (info.SceneName.StartsWith("GG_") || info.SceneName.StartsWith("Dream_")))
            {
                BorrowedLightMod.Instance.Log($"Endless: the dream's way back went to {info.SceneName}[{info.EntryGateName}]; now Dirtmouth[{Finale.ReturnGate}]");
                info.SceneName = LoopChain.HubScene;
                info.EntryGateName = Finale.ReturnGate;
            }
        }

        /// <summary>The dream's fight is won (GuardianTracker): back to Dirtmouth once the white has settled.</summary>
        public static void Won(string how)
        {
            waking = true;
            BorrowedLightMod.Instance.Log($"Endless: the dream is won ({how}); the Knight wakes in Dirtmouth soon");
            GameManager.instance.StartCoroutine(Finale.WakeHome(BorrowedLightMod.GS.GodhomeLinger, LoopChain.GuardianScene, toBench: true));
        }

        /// <summary>Each room entered in a run.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (LS == null || !LS.IsBorrowedLight) return;
            if (LS.LoopActive && LS.Layout != null && LS.Layout.Dream && scene == LoopPlans.DreamThreshold && !LS.GuardianDefeated)
            {
                DreamDoorstep.OnRoomEntered(scene);
                return;
            }
            if (LS.LoopActive && LS.Layout != null && LS.Layout.Dream && scene == LoopChain.GuardianScene && !LS.GuardianDefeated)
            {
                GameManager.instance.StartCoroutine(Finale.WatchForDeath(scene,
                    () => !LS.GuardianDefeated && !Fell,
                    () => DreamDeath("the Knight's health ran out")));
                return;
            }
            if (scene != LoopChain.HubScene) return;
            if (waking)
            {
                waking = false;
                try { Finale.ClearWhiteSoon(); }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Endless: couldn't fade the white out: {e.Message}"); }
            }
            if (Finale.Beaten) KeepRecord(null);
        }

        /// <summary>
        /// A death past the last loop. In a dream it's real (the run ends, and the save breaks as any
        /// Steel Soul save's would); anywhere else the base game ends the save itself. Either way the
        /// run's record notes how far it went.
        /// </summary>
        private static void OnDeath()
        {
            try
            {
                if (LS == null || !LS.IsBorrowedLight || PlayerData.instance == null || Fell) return;
                int loop = LS.LoopsCompleted + 1;
                string scene = GameManager.instance.sceneName;
                if (InDream)
                {
                    DreamDeath("the death hook");
                    return;
                }
                if (!Finale.Beaten) return;   // Finale records a death before the win
                if (PlayerData.instance.permadeathMode == 1)
                    KeepRecord(LS.LoopActive ? $"descent {loop}, {scene}" : scene);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Endless: {e}"); }
        }

        /// <summary>
        /// A death in a dream is real (0.9.75: in 0.9.73-0.9.74 it went unseen, as
        /// the game's death hook doesn't run for a Godhome death, and the loop simply ended).
        /// </summary>
        private static void DreamDeath(string how)
        {
            if (Fell || LS == null) return;
            int loop = LS.LoopsCompleted + 1;
            GuardianInfo boss = Get(LS.Layout?.GuardianId);
            string where = $"descent {loop}, the dream of {boss?.Name ?? LoopChain.GuardianScene}";
            Fell = true;
            FellTo = boss?.Name;
            BorrowedLightMod.Instance.Log($"Endless: the Knight fell in {where} ({how}); the run is over");
            if (!Finale.Beaten)
            {
                Finale.LostInDream(where, LoopChain.GuardianScene);   // descent 12's: the run is lost, with its summary
                return;
            }
            KeepRecord(where);
            Finale.BreakSave();
            Finale.HoldAfterLoss(LoopChain.GuardianScene);
            GameManager.instance.StartCoroutine(RunOver(loop, boss?.Name));
        }

        private static IEnumerator RunOver(int loop, string boss)
        {
            // On the black the run ended in (0.9.76), once it has come.
            yield return new WaitForSecondsRealtime(BorrowedLightMod.GS.LossBlackDelay + 1.5f);
            FinaleCard.Show($"Descent {loop} of {LoopPlans.RunLoops}, against {boss ?? "the dream"}",
                "THE KNIGHT HAS FALLEN",
                "The run ends here. Its win stays in the record.", 0.5f, always: true);
            yield return new WaitForSecondsRealtime(FinaleCard.Duration);
            BorrowedLightMod.Instance.Log("Endless: the run is over; back to the menu");
            UIManager.instance.UIReturnToMainMenu();
        }

        /// <summary>The run's record (won already) keeps the loops cleared since, and where it ended.</summary>
        private static void KeepRecord(string fellIn)
        {
            RunRecord r = BorrowedLightMod.GS.RunHistory.LastOrDefault(x => x.Won && x.Seed == LS.RunSeed);
            if (r == null) return;
            bool changed = false;
            if (LS.LoopsCompleted > r.Loops) { r.Loops = LS.LoopsCompleted; changed = true; }
            if (fellIn != null) { r.FellIn = $"{fellIn} (after the win)"; changed = true; }
            if (!changed) return;
            BorrowedLightMod.Instance.Log($"Run record: {r.Loops} loops cleared{(fellIn != null ? $", fell in {r.FellIn}" : "")}");
            Finale.SaveRecord();
        }
    }
}

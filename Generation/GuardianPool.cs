using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Logic;

namespace BorrowedLight.Generation
{
    /// <summary>
    /// A way through a guardian's arena: the gate the loop enters by, and the gate that leads home.
    /// When Exit is Entry, the arena is a dead end or an open room: the way in becomes the way
    /// home once the guardian falls (see GuardianTracker). Otherwise the arena itself keeps Exit
    /// shut until the fight is won.
    /// </summary>
    public sealed class GuardianRoute
    {
        public string Entry;
        public string Exit;
        public bool IsArena => Entry == Exit;
    }

    /// <summary>A loop's guardian and the way through its arena. Saved in the save file.</summary>
    public sealed class GuardianPick
    {
        public string Id;
        public string Entry;
        public string Exit;
    }

    /// <summary>One guardian: where it's fought and how the mod knows it fell.</summary>
    public sealed class GuardianInfo
    {
        public string Id;              // the Randomizer's name: Defeated_<Id> is its logic waypoint
        public string Name;            // shown to the player and in the log
        public int Tier;
        public string Scene;
        public List<GuardianRoute> Routes = new List<GuardianRoute>();

        /// <summary>PlayerData bools that turn true when it falls. Any one going from false to true counts.</summary>
        public string[] Flags = new string[0];

        /// <summary>Boss object names (start of the name). Its death counts too: a backup for the flags.</summary>
        public string[] BossObjects = new string[0];

        /// <summary>
        /// The fight ends with a talk (Hornet Sentinel): the arena's own walls hold the Knight in until
        /// then, and its gates should stay shut until those walls drop, not open as the guardian falls.
        /// </summary>
        public bool OpensAfterTalk;

        /// <summary>
        /// More of the battle appears after the guardian falls, after a pause (Gruz Mother's
        /// hatchlings): the gates wait for them to appear, then for them to die.
        /// </summary>
        public bool SpawnsAfterFall;

        /// <summary>
        /// 0.9.195: the bodies of the fight's last phase, for the finisher only (start of the name). The
        /// killing blow on the last of them standing is the final blow. For a guardian that bows rather
        /// than dies, with no BossObjects (the Mantis Lords: the two sisters of the second phase).
        /// </summary>
        public string[] FinalBodies = new string[0];

        internal GuardianInfo Last(params string[] bodies) { FinalBodies = bodies; return this; }

        /// <summary>
        /// 0.10.5: more bodies that are the guardian's own (start of the name), whose deaths don't end the fight:
        /// it's told another way. For what goes by who the boss is (GuardianTracker.IsBoss).
        /// </summary>
        public string[] Bodies = new string[0];

        /// <summary>How many of BossObjects must die (the Watcher Knights are six).</summary>
        public int BossCount = 1;

        /// <summary>Only offered once this guardian has fallen earlier in the run.</summary>
        public string Requires;

        public string Waypoint => "Defeated_" + Id;
    }

    /// <summary>
    /// The guardian pools: four tiers, three loops each (loop 12 is the echo's: Run/Endless.cs; it draws
    /// from tier IV only if no guardian beaten has one). Each loop's guardian is drawn from its tier by the run's seed, never
    /// repeats within a run, and must be beatable with what the Knight has by the end of the loop.
    ///
    /// Routes were checked against the Randomizer's logic with tools/guardians.py. Arena routes
    /// (dead ends and open rooms) depend on the mod seeing the guardian fall, so their flags and
    /// boss names matter; the fight-gated ones work even if detection misses (the offer then
    /// waits in Dirtmouth).
    /// </summary>
    public static class GuardianPool
    {
        private static GuardianRoute R(string entry, string exit = null) => new GuardianRoute { Entry = entry, Exit = exit ?? entry };

        public static readonly List<GuardianInfo> All = new List<GuardianInfo>
        {
            // Tier I: loops 1-3
            new GuardianInfo { Id = "False_Knight", Name = "False Knight", Tier = 1, Scene = "Crossroads_10",
                Routes = { R("right1", "left1") },
                Flags = new[] { "falseKnightDefeated", "killedFalseKnight" }, BossObjects = new[] { "False Knight New" } },
            new GuardianInfo { Id = "Hornet_1", Name = "Hornet Protector", Tier = 1, Scene = "Fungus1_04",
                Routes = { R("right1", "left1") },
                Flags = new[] { "hornet1Defeated" }, BossObjects = new[] { "Hornet Boss 1" } },
            new GuardianInfo { Id = "Gruz_Mother", Name = "Gruz Mother", Tier = 1, Scene = "Crossroads_04",
                Routes = { R("left1"), R("right1") },
                Flags = new[] { "killedBigFly" }, BossObjects = new[] { "Giant Fly" }, SpawnsAfterFall = true },
            new GuardianInfo { Id = "Brooding_Mawlek", Name = "Brooding Mawlek", Tier = 1, Scene = "Crossroads_09",
                Routes = { R("left1", "right1"), R("right1", "left1") },
                Flags = new[] { "killedMawlek" }, BossObjects = new[] { "Mawlek Body" } },
            new GuardianInfo { Id = "Massive_Moss_Charger", Name = "Massive Moss Charger", Tier = 1, Scene = "Fungus1_29",
                Routes = { R("left1"), R("right1") },
                Flags = new[] { "megaMossChargerDefeated", "killedMegaMossCharger" }, BossObjects = new[] { "Mega Moss Charger" } },

            // Tier II: loops 4-6
            new GuardianInfo { Id = "Mantis_Lords", Name = "Mantis Lords", Tier = 2, Scene = "Fungus2_15",
                Routes = { R("right1", "left1"), R("top3", "left1") },
                Flags = new[] { "defeatedMantisLords" }, FinalBodies = new[] { "Mantis Lord S" } },
            new GuardianInfo { Id = "Dung_Defender", Name = "Dung Defender", Tier = 2, Scene = "Waterways_05",
                Routes = { R("bot1", "right1") },
                Flags = new[] { "defeatedDungDefender" }, BossObjects = new[] { "Dung Defender" } },
            new GuardianInfo { Id = "Crystal_Guardian", Name = "Crystal Guardian", Tier = 2, Scene = "Mines_18",
                Routes = { R("left1"), R("right1") },
                Flags = new[] { "defeatedMegaBeamMiner" }, BossObjects = new[] { "Mega Zombie Beam Miner" } },
            new GuardianInfo { Id = "Flukemarm", Name = "Flukemarm", Tier = 3,   // 0.9.222: tier III (was II)
                Scene = "Waterways_12",
                Routes = { R("right1") },
                Flags = new[] { "flukeMotherDefeated" }, BossObjects = new[] { "Fluke Mother" } },

            // Tier III: loops 7-9
            new GuardianInfo { Id = "Soul_Master", Name = "Soul Master", Tier = 3, Scene = "Ruins1_24",
                Routes = { R("right1", "left1") },
                Flags = new[] { "mageLordDefeated" } },
            new GuardianInfo { Id = "Broken_Vessel", Name = "Broken Vessel", Tier = 2,   // 0.9.222: tier II (was III)
                Scene = "Abyss_19",
                Routes = { R("bot1", "left1") },
                Flags = new[] { "killedInfectedKnight" }, BossObjects = new[] { "Infected Knight" } },
            new GuardianInfo { Id = "Nosk", Name = "Nosk", Tier = 3, Scene = "Deepnest_32",
                Routes = { R("left1") },
                Flags = new[] { "killedMimicSpider" }, BossObjects = new[] { "Mimic Spider" } },
            new GuardianInfo { Id = "Hive_Knight", Name = "Hive Knight", Tier = 3, Scene = "Hive_05",
                Routes = { R("left1") },
                Flags = new[] { "killedHiveKnight" }, BossObjects = new[] { "Hive Knight" } },

            // Tier IV: loops 10-11 (and 12 if no guardian beaten has an echo: Run/Endless.cs)
            new GuardianInfo { Id = "Watcher_Knights", Name = "Watcher Knights", Tier = 4, Scene = "Ruins2_03",
                // Six knights, no single flag: all six falling ("Black Knight 1" to "6"), or the
                // arena's walls coming down, ends it. The fight is a scene of its own, loaded on top
                // of the room (Ruins2_03_boss); ItemChanger's FixWatcherKnightConditionalLoad loads it
                // from either way in (0.8.8: from top1 it never loaded, so the fight never began).
                Routes = { R("top1", "bot1"), R("bot1", "top1") },
                BossObjects = new[] { "Black Knight" }, BossCount = 6 },
            new GuardianInfo { Id = "Traitor_Lord", Name = "Traitor Lord", Tier = 4, Scene = "Fungus3_23",
                Routes = { R("right1", "left1"), R("left1", "right1") },
                Flags = new[] { "killedTraitorLord" }, BossObjects = new[] { "Mantis Traitor Lord" } },
            new GuardianInfo { Id = "Hornet_2", Name = "Hornet Sentinel", Tier = 4, Scene = "Deepnest_East_Hornet",
                Routes = { R("left1", "left2") },
                Flags = new[] { "hornetOutskirtsDefeated" }, BossObjects = new[] { "Hornet Boss 2" }, OpensAfterTalk = true },
            new GuardianInfo { Id = "Enraged_Guardian", Name = "Enraged Guardian", Tier = 4, Scene = "Mines_32",
                Routes = { R("bot1") }, Requires = "Crystal_Guardian",
                Flags = new[] { "defeatedMegaBeamMiner2" }, BossObjects = new[] { "Zombie Beam Miner Rematch" } },
            new GuardianInfo { Id = "Collector", Name = "The Collector", Tier = 4, Scene = "Ruins2_11",
                Routes = { R("right1") },
                Flags = new[] { "killedJarCollector" }, BossObjects = new[] { "Jar Collector" } },
        };

        private static readonly Dictionary<string, GuardianInfo> byId = All.ToDictionary(g => g.Id);

        public static GuardianInfo Get(string id) => id != null && byId.TryGetValue(id, out var g) ? g : Run.Endless.Get(id);   // or a dream past the last loop

        /// <summary>Guardian rooms are never ordinary loop rooms.</summary>
        public static IEnumerable<string> Scenes => All.Select(g => g.Scene);

        public static int TierFor(int loop) => Math.Min(4, (loop + 2) / 3);

        /// <summary>
        /// Draws the loop's guardian and route: from the loop's tier, not already fought this run,
        /// and beatable (and escapable) with what the Knight has by the end of the loop.
        /// Returns null if none fits.
        /// </summary>
        public static (GuardianInfo guardian, GuardianRoute route)? Choose(int loop, int runSeed, LogicData data,
            IReadOnlyDictionary<string, int> items, ICollection<string> foughtThisRun, Func<GuardianRoute, bool> only = null)
        {
            var rng = new Random(unchecked(runSeed * 13 + loop * 104729));
            int tier = TierFor(loop);

            var options = new List<(GuardianInfo, GuardianRoute)>();
            foreach (GuardianInfo g in All.Where(c => c.Tier == tier && !foughtThisRun.Contains(c.Id)))
            {
                if (g.Requires != null && !foughtThisRun.Contains(g.Requires)) continue;
                List<GuardianRoute> routes = g.Routes.Where(r => (only == null || only(r)) && Works(g, r, data, items, foughtThisRun)).ToList();
                if (routes.Count > 0) options.Add((g, routes[rng.Next(routes.Count)]));
            }

            // Tier exhausted (a long test run): any unfought guardian of a lower tier will do.
            for (int t = tier - 1; options.Count == 0 && t >= 1; t--)
                foreach (GuardianInfo g in All.Where(c => c.Tier == t && !foughtThisRun.Contains(c.Id) && c.Requires == null))
                {
                    List<GuardianRoute> routes = g.Routes.Where(r => (only == null || only(r)) && Works(g, r, data, items, foughtThisRun)).ToList();
                    if (routes.Count > 0) options.Add((g, routes[rng.Next(routes.Count)]));
                }

            if (options.Count == 0) return null;
            return options[rng.Next(options.Count)];
        }

        /// <summary>
        /// Arena route: the guardian can be fought from the entry. Gated route: also, the exit can't be
        /// reached while the guardian stands, and can once it falls.
        /// Guardians the logic has no waypoint for (Massive Moss Charger) are taken on trust.
        /// </summary>
        public static bool Works(GuardianInfo g, GuardianRoute r, LogicData data,
            IReadOnlyDictionary<string, int> items, ICollection<string> foughtThisRun)
        {
            string entry = $"{g.Scene}[{r.Entry}]";
            string exit = $"{g.Scene}[{r.Exit}]";
            if (!data.Gates.TryGetValue(entry, out GateInfo e) || e.Sides != "Both") return false;
            if (!data.Gates.TryGetValue(exit, out GateInfo x) || x.Sides != "Both") return false;
            if (!data.Waypoints.ContainsKey(g.Waypoint)) return r.IsArena;

            var earlier = foughtThisRun.Select(id => "Defeated_" + id);
            HashSet<string> fight = Reach(data, g.Scene, items, new[] { entry }.Concat(earlier), forbid: null);
            if (!fight.Contains(g.Waypoint)) return false;
            if (r.IsArena) return true;

            HashSet<string> standing = Reach(data, g.Scene, items, new[] { entry }.Concat(earlier), forbid: g.Waypoint);
            return !standing.Contains(exit) && fight.Contains(exit);
        }

        /// <summary>What's reachable in a room from these starting terms: its gates and waypoints, the guardian's included.</summary>
        private static HashSet<string> Reach(LogicData data, string scene, IReadOnlyDictionary<string, int> items,
            IEnumerable<string> start, string forbid)
        {
            var ctx = new EvalContext(data, items);
            ctx.True.UnionWith(start);

            var waypoints = new List<KeyValuePair<string, LogicExpr>>(data.RelevantWaypoints(scene));
            foreach (GuardianInfo g in All)
                if (g.Scene == scene && data.Waypoints.TryGetValue(g.Waypoint, out LogicExpr w))
                    waypoints.Add(new KeyValuePair<string, LogicExpr>(g.Waypoint, w));
            data.GatesByScene.TryGetValue(scene, out var gates);
            gates = gates ?? new List<GateInfo>();

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var wp in waypoints)
                    if (wp.Key != forbid && !ctx.True.Contains(wp.Key) && wp.Value.Eval(ctx, 0)) { ctx.True.Add(wp.Key); changed = true; }
                foreach (GateInfo gate in gates)
                    if (!ctx.True.Contains(gate.Name) && gate.Logic.Eval(ctx, 0)) { ctx.True.Add(gate.Name); changed = true; }
            }
            return ctx.True;
        }
    }
}

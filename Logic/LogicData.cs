using System.Collections.Generic;

namespace BorrowedLight.Logic
{
    /// <summary>One room exit, combining the Randomizer's data and logic entries for it.</summary>
    public sealed class GateInfo
    {
        public string Name;        // "Scene[gate]"
        public string Scene;
        public string Gate;
        public string Direction;   // Left, Right, Top, Bot, Door
        public string Sides;       // Both, OneWayIn, OneWayOut
        public string VanillaTarget;   // 0.9.213: where it leads in the base game, "Scene[gate]" (null if unknown): Cornifer's map places the gate on the room's picture by it
        public LogicExpr Logic;
    }

    /// <summary>
    /// The Randomizer's room data and logic, parsed. Built by RandoDataLoader; kept free of
    /// Unity and of the loader so it can be tested on its own.
    /// </summary>
    public sealed class LogicData
    {
        public readonly Dictionary<string, GateInfo> Gates = new Dictionary<string, GateInfo>();
        public readonly Dictionary<string, List<GateInfo>> GatesByScene = new Dictionary<string, List<GateInfo>>();
        public readonly Dictionary<string, string> MapAreaOfScene = new Dictionary<string, string>();
        public readonly Dictionary<string, LogicExpr> Waypoints = new Dictionary<string, LogicExpr>();

        /// <summary>
        /// Locations that hold a shiny or chest in the base game (charms, mask shards, relics...),
        /// by room, with what it takes to reach them. Abilities and rewards are placed here.
        /// </summary>
        public readonly Dictionary<string, List<KeyValuePair<string, LogicExpr>>> PickupsByScene =
            new Dictionary<string, List<KeyValuePair<string, LogicExpr>>>();

        /// <summary>Every location in each of the Randomizer's pools (Charm, Mask, ...), shops and NPCs included.</summary>
        public readonly Dictionary<string, List<string>> LocationsByPool = new Dictionary<string, List<string>>();

        /// <summary>
        /// 0.9.293: how many of each watched thing lie in a room, by pool ("Cocoon", "Soul" for soul totems,
        /// "Egg" for rancid eggs), then by scene. For the room log only; no rule reads it.
        /// </summary>
        public readonly Dictionary<string, Dictionary<string, int>> Watched = new Dictionary<string, Dictionary<string, int>>();

        /// <summary>
        /// 0.9.293: geo rocks by room, with what it takes to reach them. Only a charm shrine may stand in a
        /// rock's place, and only when the main path has no ordinary spot: abilities and caches never do.
        /// </summary>
        public readonly Dictionary<string, List<KeyValuePair<string, LogicExpr>>> RocksByScene =
            new Dictionary<string, List<KeyValuePair<string, LogicExpr>>>();

        /// <summary>0.9.293: what it takes to reach a room's bench, by room. Toll benches count: the Knight can pay.</summary>
        public readonly Dictionary<string, List<LogicExpr>> BenchesByScene = new Dictionary<string, List<LogicExpr>>();

        public int WatchedIn(string pool, string scene) =>
            Watched.TryGetValue(pool, out var byScene) && byScene.TryGetValue(scene, out int n) ? n : 0;

        /// <summary>Rooms where a movement ability or spell sits in the base game. Never used in loops.</summary>
        public readonly HashSet<string> SkillScenes = new HashSet<string>();

        public void AddPickup(string scene, string location, LogicExpr logic)
        {
            if (!PickupsByScene.TryGetValue(scene, out var list))
                PickupsByScene[scene] = list = new List<KeyValuePair<string, LogicExpr>>();
            list.Add(new KeyValuePair<string, LogicExpr>(location, logic));
        }

        private readonly Dictionary<string, string> macroText = new Dictionary<string, string>();
        private readonly Dictionary<string, LogicExpr> macroCache = new Dictionary<string, LogicExpr>();
        private readonly Dictionary<string, List<KeyValuePair<string, LogicExpr>>> waypointsByScene =
            new Dictionary<string, List<KeyValuePair<string, LogicExpr>>>();

        public void AddGate(GateInfo g)
        {
            Gates[g.Name] = g;
            if (!GatesByScene.TryGetValue(g.Scene, out var list)) GatesByScene[g.Scene] = list = new List<GateInfo>();
            list.Add(g);
        }

        public void AddMacro(string name, string logic)
        {
            if (logic != null) macroText[name] = logic;
        }

        public bool TryGetMacro(string name, out LogicExpr expr)
        {
            if (macroCache.TryGetValue(name, out expr)) return true;
            if (!macroText.TryGetValue(name, out string text)) return false;
            expr = LogicExpr.Parse(text);
            macroCache[name] = expr;
            return true;
        }

        /// <summary>
        /// The waypoints a room's exits can depend on, directly or through other waypoints
        /// and macros. Evaluating only these (not all ~300) keeps generation fast.
        /// </summary>
        public List<KeyValuePair<string, LogicExpr>> RelevantWaypoints(string scene)
        {
            if (waypointsByScene.TryGetValue(scene, out var cached)) return cached;

            var result = new List<KeyValuePair<string, LogicExpr>>();
            var seen = new HashSet<string>();
            var pending = new Stack<string>();

            void Walk(LogicExpr e)
            {
                var terms = new List<string>();
                e.CollectTerms(terms);
                foreach (string t in terms) if (seen.Add(t)) pending.Push(t);
            }

            if (GatesByScene.TryGetValue(scene, out var gates))
                foreach (GateInfo g in gates) Walk(g.Logic);
            if (PickupsByScene.TryGetValue(scene, out var pickups))
                foreach (var p in pickups) Walk(p.Value);
            if (RocksByScene.TryGetValue(scene, out var rocks))
                foreach (var r in rocks) Walk(r.Value);
            if (BenchesByScene.TryGetValue(scene, out var benches))
                foreach (LogicExpr b in benches) Walk(b);

            while (pending.Count > 0)
            {
                string t = pending.Pop();
                if (Waypoints.TryGetValue(t, out LogicExpr wp))
                {
                    result.Add(new KeyValuePair<string, LogicExpr>(t, wp));
                    Walk(wp);
                }
                else if (TryGetMacro(t, out LogicExpr macro))
                {
                    Walk(macro);
                }
            }

            waypointsByScene[scene] = result;
            return result;
        }
    }
}

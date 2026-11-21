using System;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Logic;

namespace DeityRun.Generation
{
    /// <summary>One connection in a loop: leaving by Exit arrives at Entry (and back). "Scene[gate]" names.</summary>
    public sealed class ChainLink
    {
        public string Exit;
        public string Entry;
    }

    /// <summary>A locked side branch: an exit only the loop's ability opens, leading to a reward.</summary>
    public sealed class Branch
    {
        public int FromRoom;                              // main-path room the lock is in, from 1
        public List<ChainLink> Links = new List<ChainLink>();
        public string RewardLocation;
    }

    /// <summary>Everything about one generated loop. Saved in the save file.</summary>
    public sealed class LoopLayout
    {
        public List<ChainLink> MainPath = new List<ChainLink>();
        public List<Branch> Branches = new List<Branch>();
        public string AbilityItem;        // ItemChanger item name, or null for a loop with no new ability
        public string AbilityLocation;
        public int AbilityRoom;           // main-path room holding the ability, from 1
        public string ShrineLocation;     // the loop's charm shrine, on the main path (null if no spot)
        public int ShrineRoom;

        // The guardian at the end of the main path (see GuardianPool). Null in saves from 0.0.10 and
        // earlier, which always end at False Knight.
        public string GuardianId;
        public string GuardianScene;
        public string GuardianEntry;
        public string GuardianExit;       // same as GuardianEntry for a dead end or open room

        /// <summary>Every link the rewiring needs: main path and branches.</summary>
        public List<ChainLink> AllLinks() => MainPath.Concat(Branches.SelectMany(b => b.Links)).ToList();
    }

    /// <summary>What a loop is built from. LoopPlans.For(loop) gives the plan for each loop.</summary>
    public sealed class LoopPlan
    {
        public int Length = 15;
        public int MaxBranches = 2;
        public HashSet<string> AllowedAreas = new HashSet<string>();
        public HashSet<string> ExcludedScenes = new HashSet<string>();
        public string StartScene = "Crossroads_01";
        public string StartGate = "top1";
        public string GuardianScene = "Crossroads_10";
        public string GuardianEntry = "right1";
    }

    /// <summary>
    /// Builds a loop: a chain of rooms from the bottom of the well to the guardian, with the
    /// loop's ability placed somewhere along it, and locked side branches before it that the
    /// ability opens. Mirrors the Loop class in tools/lockkey.py.
    /// </summary>
    public sealed class LoopGenerator
    {
        private static readonly Dictionary<string, string> Opposite = new Dictionary<string, string>
        {
            { "Left", "Right" }, { "Right", "Left" }, { "Top", "Bot" }, { "Bot", "Top" },
        };

        private const int SearchBudget = 50000;   // room expansions before giving up on a seed

        private readonly LogicData data;
        private readonly LoopPlan plan;
        private readonly Random rng;
        private readonly IReadOnlyDictionary<string, int> before;   // abilities before this loop's pickup
        private readonly IReadOnlyDictionary<string, int> after;    // and after it
        private readonly string abilityItem;
        private readonly Func<string, bool> canPlaceAt;
        private readonly int abilityRoom;                           // 0: this loop has no new ability

        private readonly Dictionary<string, List<GateInfo>> entrancesByDirection = new Dictionary<string, List<GateInfo>>();
        private readonly Dictionary<string, RoomState> stateCache = new Dictionary<string, RoomState>();
        private readonly Dictionary<string, bool> usableCache = new Dictionary<string, bool>();

        private readonly List<KeyValuePair<string, string>> chain = new List<KeyValuePair<string, string>>(); // (scene, entry gate)
        private readonly List<ChainLink> links = new List<ChainLink>();
        private readonly HashSet<string> used = new HashSet<string>();
        private string abilityLocation;
        private int expansions;

        private sealed class RoomState
        {
            public HashSet<string> Gates = new HashSet<string>();
            public List<string> Pickups = new List<string>();
        }

        /// <param name="abilityItem">The loop's ability, or null for a loop with none.</param>
        /// <param name="canPlaceAt">Whether an item can be placed at a location (ItemChanger knows it).</param>
        public LoopGenerator(LogicData data, LoopPlan plan, IReadOnlyDictionary<string, int> before,
            IReadOnlyDictionary<string, int> after, string abilityItem, Func<string, bool> canPlaceAt, int seed)
        {
            this.data = data;
            this.plan = plan;
            this.before = before;
            this.after = after;
            this.abilityItem = abilityItem;
            this.canPlaceAt = canPlaceAt;
            rng = new Random(seed);

            // The ability can land anywhere from room 3 (so earlier rooms can hold locks)
            // to two rooms before the guardian (so later rooms can use it).
            abilityRoom = abilityItem == null ? 0 : rng.Next(3, Math.Max(4, plan.Length - 1));

            foreach (GateInfo g in data.Gates.Values)
            {
                if (!IsTwoWayEdge(g) || !UsableRoom(g.Scene)) continue;
                if (!entrancesByDirection.TryGetValue(g.Direction, out var list))
                    entrancesByDirection[g.Direction] = list = new List<GateInfo>();
                list.Add(g);
            }
        }

        /// <summary>The loop, or null if this seed found none within the search budget.</summary>
        public LoopLayout Generate()
        {
            chain.Clear();
            links.Clear();
            used.Clear();
            chain.Add(new KeyValuePair<string, string>(plan.StartScene, plan.StartGate));
            used.Add(plan.StartScene);
            abilityLocation = null;
            expansions = 0;

            if (!Dfs(1)) return null;

            var layout = new LoopLayout
            {
                MainPath = new List<ChainLink>(links),
                AbilityItem = abilityItem,
                AbilityLocation = abilityLocation,
                AbilityRoom = abilityRoom,
            };
            ChooseShrine(layout);
            if (abilityItem != null) layout.Branches = AddBranches();
            return layout;
        }

        private IReadOnlyDictionary<string, int> ItemsFor(int room) => room <= abilityRoom ? before : after;

        private bool Dfs(int room)
        {
            if (++expansions > SearchBudget) return false;

            string scene = chain[room - 1].Key;
            string entry = chain[room - 1].Value;

            if (room == abilityRoom)
            {
                // The ability's room: a pickup reachable without the ability.
                List<string> spots = State(scene, entry, before).Pickups;
                if (spots.Count == 0) return false;
                abilityLocation = spots[rng.Next(spots.Count)];
            }

            List<GateInfo> exits = Shuffled(ExitsFrom(scene, entry, ItemsFor(room)));
            if (room > abilityRoom && abilityRoom > 0)
            {
                // Prefer exits the new ability opens, so it matters right away.
                var gated = new HashSet<string>(GatedExits(scene, entry).Select(g => g.Name));
                exits = exits.OrderBy(g => !gated.Contains(g.Name)).ToList();
            }

            if (room == plan.Length)
            {
                // The last room must exit in the direction that leads into the guardian's entrance.
                GateInfo guardianEntry = data.Gates[$"{plan.GuardianScene}[{plan.GuardianEntry}]"];
                string needed = Opposite[guardianEntry.Direction];
                foreach (GateInfo ex in exits)
                {
                    if (ex.Direction != needed) continue;
                    links.Add(new ChainLink { Exit = ex.Name, Entry = guardianEntry.Name });
                    return true;
                }
                return false;
            }

            foreach (GateInfo ex in exits)
            {
                if (!entrancesByDirection.TryGetValue(Opposite[ex.Direction], out var candidates)) continue;

                List<GateInfo> options = Shuffled(candidates.Where(c => !used.Contains(c.Scene)).ToList());
                if (abilityRoom > 0 && room + 1 != abilityRoom)
                {
                    // Before the ability, prefer rooms with a lock; after it, rooms the ability lets you through.
                    options = options.OrderBy(o => GatedExits(o.Scene, o.Gate).Count == 0).ToList();
                }

                for (int i = 0; i < options.Count && i < 6; i++)
                {
                    GateInfo next = options[i];
                    if (ExitsFrom(next.Scene, next.Gate, ItemsFor(room + 1)).Count == 0) continue;

                    used.Add(next.Scene);
                    chain.Add(new KeyValuePair<string, string>(next.Scene, next.Gate));
                    links.Add(new ChainLink { Exit = ex.Name, Entry = next.Name });
                    if (Dfs(room + 1)) return true;
                    links.RemoveAt(links.Count - 1);
                    chain.RemoveAt(chain.Count - 1);
                    used.Remove(next.Scene);
                }
            }
            return false;
        }

        /// <summary>
        /// The loop's charm shrine: a pickup spot on the main path, reachable with what the player
        /// has at that point, other than the ability's spot. Any room will do.
        /// </summary>
        private void ChooseShrine(LoopLayout layout)
        {
            var spots = new List<KeyValuePair<int, string>>();
            for (int i = 0; i < chain.Count; i++)
            {
                int room = i + 1;
                foreach (string spot in State(chain[i].Key, chain[i].Value, ItemsFor(room)).Pickups)
                    if (spot != abilityLocation) spots.Add(new KeyValuePair<int, string>(room, spot));
            }
            if (spots.Count == 0) return;
            var pick = spots[rng.Next(spots.Count)];
            layout.ShrineRoom = pick.Key;
            layout.ShrineLocation = pick.Value;
        }

        /// <summary>Locked side branches off rooms before the ability, each ending at a reward.</summary>
        private List<Branch> AddBranches()
        {
            var usedGates = new HashSet<string>(links.SelectMany(l => new[] { l.Exit, l.Entry }));
            var candidates = new List<KeyValuePair<int, GateInfo>>();
            for (int i = 0; i < abilityRoom - 1 && i < chain.Count; i++)
                foreach (GateInfo g in GatedExits(chain[i].Key, chain[i].Value))
                    if (!usedGates.Contains(g.Name)) candidates.Add(new KeyValuePair<int, GateInfo>(i + 1, g));

            var branches = new List<Branch>();
            foreach (var c in Shuffled(candidates))
            {
                if (branches.Count == plan.MaxBranches) break;
                if (usedGates.Contains(c.Value.Name)) continue;
                Branch b = Pocket(c.Value, 2);
                if (b == null) continue;
                b.FromRoom = c.Key;
                branches.Add(b);
                foreach (ChainLink l in b.Links) { usedGates.Add(l.Exit); usedGates.Add(l.Entry); }
            }
            return branches;
        }

        /// <summary>1-2 rooms behind a locked exit, ending in a room with a reachable reward spot.</summary>
        private Branch Pocket(GateInfo lockExit, int depth)
        {
            if (!entrancesByDirection.TryGetValue(Opposite[lockExit.Direction], out var candidates)) return null;

            List<GateInfo> options = Shuffled(candidates.Where(c => !used.Contains(c.Scene)).ToList());
            for (int i = 0; i < options.Count && i < 12; i++)
            {
                GateInfo next = options[i];
                var link = new ChainLink { Exit = lockExit.Name, Entry = next.Name };

                List<string> rewards = State(next.Scene, next.Gate, after).Pickups;
                if (rewards.Count > 0)
                {
                    used.Add(next.Scene);
                    var b = new Branch { RewardLocation = rewards[rng.Next(rewards.Count)] };
                    b.Links.Add(link);
                    return b;
                }

                if (depth > 1)
                {
                    foreach (GateInfo onward in ExitsFrom(next.Scene, next.Gate, after).Take(4))
                    {
                        used.Add(next.Scene);
                        Branch rest = Pocket(onward, depth - 1);
                        if (rest != null)
                        {
                            rest.Links.Insert(0, link);
                            return rest;
                        }
                        used.Remove(next.Scene);
                    }
                }
            }
            return null;
        }

        /// <summary>Exits the loop's ability opens: reachable with it, not without.</summary>
        private List<GateInfo> GatedExits(string scene, string entryGate)
        {
            if (abilityRoom == 0) return new List<GateInfo>();
            HashSet<string> without = State(scene, entryGate, before).Gates;
            return ExitsFrom(scene, entryGate, after).Where(g => !without.Contains(g.Name)).ToList();
        }

        /// <summary>Two-way edge exits reachable after entering the room by entryGate.</summary>
        private List<GateInfo> ExitsFrom(string scene, string entryGate, IReadOnlyDictionary<string, int> items)
        {
            var result = new List<GateInfo>();
            if (!data.GatesByScene.TryGetValue(scene, out var gates)) return result;
            HashSet<string> reached = State(scene, entryGate, items).Gates;
            foreach (GateInfo g in gates)
                if (g.Gate != entryGate && reached.Contains(g.Name) && IsTwoWayEdge(g)) result.Add(g);
            return result;
        }

        /// <summary>Which exits and pickup spots of a room are reachable, entering by entryGate with these items.</summary>
        private RoomState State(string scene, string entryGate, IReadOnlyDictionary<string, int> items)
        {
            string key = $"{(ReferenceEquals(items, before) ? "b" : "a")}|{scene}[{entryGate}]";
            if (stateCache.TryGetValue(key, out RoomState cached)) return cached;

            var state = new RoomState();
            var ctx = new EvalContext(data, items);
            ctx.True.Add($"{scene}[{entryGate}]");
            var waypoints = data.RelevantWaypoints(scene);
            data.GatesByScene.TryGetValue(scene, out var gates);
            gates = gates ?? new List<GateInfo>();

            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var wp in waypoints)
                    if (!ctx.True.Contains(wp.Key) && wp.Value.Eval(ctx, 0)) { ctx.True.Add(wp.Key); changed = true; }
                foreach (GateInfo g in gates)
                    if (!ctx.True.Contains(g.Name) && g.Logic.Eval(ctx, 0)) { ctx.True.Add(g.Name); changed = true; }
            }

            foreach (GateInfo g in gates) if (ctx.True.Contains(g.Name)) state.Gates.Add(g.Name);
            if (data.PickupsByScene.TryGetValue(scene, out var pickups))
                foreach (var p in pickups)
                    if (canPlaceAt(p.Key) && p.Value.Eval(ctx, 0)) state.Pickups.Add(p.Key);

            stateCache[key] = state;
            return state;
        }

        private bool UsableRoom(string scene)
        {
            if (usableCache.TryGetValue(scene, out bool ok)) return ok;

            ok = data.MapAreaOfScene.TryGetValue(scene, out string area)
                 && plan.AllowedAreas.Contains(area)
                 && !plan.ExcludedScenes.Contains(scene)
                 && !data.SkillScenes.Contains(scene)   // no free base-game abilities in a loop
                 && scene != plan.StartScene
                 && scene != plan.GuardianScene;

            // Skip rooms with bosses or story fights in their traversal logic.
            if (ok && data.GatesByScene.TryGetValue(scene, out var gates))
            {
                var terms = new List<string>();
                foreach (GateInfo g in gates) g.Logic.CollectTerms(terms);
                if (terms.Any(t => t.StartsWith("Defeated_"))) ok = false;
            }

            usableCache[scene] = ok;
            return ok;
        }

        private static bool IsTwoWayEdge(GateInfo g) => g.Sides == "Both" && Opposite.ContainsKey(g.Direction);

        private List<T> Shuffled<T>(List<T> list)
        {
            var copy = new List<T>(list);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }
            return copy;
        }
    }
}

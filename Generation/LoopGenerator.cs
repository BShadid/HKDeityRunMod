using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Logic;

namespace BorrowedLight.Generation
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
        public bool DeadEnd;                              // the last room has no other exit
        /// <summary>0.9.261: not locked: hung off a free exit because no lock could take a branch
        /// (a loop with no new ability, or no door it opens). Every loop has at least one branch.</summary>
        public bool Open;
    }

    /// <summary>Everything about one generated loop. Saved in the save file.</summary>
    public sealed class LoopLayout
    {
        public List<ChainLink> MainPath = new List<ChainLink>();
        public List<Branch> Branches = new List<Branch>();
        /// <summary>Rooms off the main path that aren't locked branches: loop 1's Ancestral Mound. Null in older saves.</summary>
        public List<ChainLink> SideRooms = new List<ChainLink>();
        public string AbilityItem;        // ItemChanger item name, or null for a loop with no new ability
        public string AbilityLocation;
        public int AbilityRoom;           // main-path room holding the ability, from 1
        public string ShrineLocation;     // the loop's charm shrine, on the main path (null if no spot)
        public int ShrineRoom;
        public bool ShrineOnRock;         // 0.9.293: it stands in a geo rock's place, as no ordinary spot was free
        public List<int> BenchRooms = new List<int>();   // 0.9.293: main-path rooms with a bench the Knight can reach on the way (null in older saves)
        public string TabletLocation;     // where a tithe's tablet would lie (0.9.80): a main-path spot past the middle (null if none)
        public int TabletRoom;

        // The guardian at the end of the main path (see GuardianPool). Null in saves from 0.0.10 and
        // earlier, which always end at False Knight.
        public string GuardianId;
        public string GuardianScene;
        public string GuardianEntry;
        public string GuardianExit;       // same as GuardianEntry for a dead end or open room
        public bool Dream;                // past the last loop (0.9.73): the guardian is a Godhome dream (Run.Endless)

        /// <summary>
        /// 0.9.262: the Mask Maker's own room (Room_Mask_Maker[right1]) hung off a free exit of a side
        /// branch's room (or, failing that, off the main path as a side branch of its own), worked out
        /// for every Shell run without the Pale Plancha. Only rewired when MaskMakerOpen is set as the
        /// descent starts (6 lifeblood carried); otherwise that exit is sealed like any unused one.
        /// </summary>
        public ChainLink MaskMakerLink;
        public bool MaskMakerOpen;

        /// <summary>Every link the rewiring needs: main path and branches.</summary>
        public List<ChainLink> AllLinks()
        {
            var all = MainPath.Concat(Branches.SelectMany(b => b.Links)).Concat(SideRooms ?? new List<ChainLink>()).ToList();
            if (MaskMakerOpen && MaskMakerLink != null) all.Add(MaskMakerLink);
            return all;
        }
    }

    /// <summary>What a loop is built from. LoopPlans.For(loop) gives the plan for each loop.</summary>
    public sealed class LoopPlan
    {
        public int Length = 15;
        public int MaxBranches = 2;
        /// <summary>0.9.261: every loop gets a side branch (an open one if no lock takes one); only the
        /// last tries, after many seeds found none, let a loop go without.</summary>
        public bool BranchOptional;
        /// <summary>0.9.262: a room to hang off a branch for the Mask Maker ("Scene[gate]"), or null.</summary>
        public string HangRoom;
        public HashSet<string> AllowedAreas = new HashSet<string>();
        public HashSet<string> ExcludedScenes = new HashSet<string>();
        public string StartScene = "Crossroads_01";
        public string StartGate = "top1";
        public string GuardianScene = "Crossroads_10";
        public string GuardianEntry = "right1";

        /// <summary>
        /// Doors as exits and entrances (0.9.191), as the Randomizer's unmatched room rando allows: a door
        /// leads to a door or a side exit, and a side exit may lead into a door. Not into a door of an
        /// interior room ("Room_..."): shops, houses and stations stay out of the chain.
        /// </summary>
        public bool AllowDoors;

        /// <summary>
        /// A room the main path must pass through before the ability's room, with a locked branch
        /// behind this exit of it (loop 1: Fungus1_02, where Hornet runs off through left1, which
        /// needs the Mothwing Cloak). Null for none.
        /// </summary>
        public string RequiredScene;
        public string RequiredLock;

        /// <summary>
        /// The loop's ability can't be walked past (0.9.61: Mothwing Cloak, both Mantis Claw halves,
        /// Crystal Heart): at least one main-path exit after the ability's room must need it.
        /// </summary>
        public bool AbilityRequired;

        /// <summary>
        /// Fixed links ahead of the generated rooms (loop 1: the well's room's left exit into
        /// Crossroads_11_alt, past its Elder Baldur). When there are any, StartScene and StartGate are
        /// where the generated part begins, and Length counts only the generated rooms.
        /// </summary>
        public List<ChainLink> Opening = new List<ChainLink>();

        /// <summary>Fixed rooms off the opening, not on the way (loop 1: the Ancestral Mound).</summary>
        public List<ChainLink> SideRooms = new List<ChainLink>();

        /// <summary>
        /// A dead-end room ("Scene[gate]") hung off one of the last rooms before the guardian, by a
        /// free exit facing it (the Shell's loop 1: the Ancestral Mound). Null for none.
        /// LateFallback is where it goes if no late room can take it.
        /// </summary>
        public string LateSideRoom;
        public ChainLink LateFallback;

        /// <summary>
        /// A room with no foes in it (0.9.114, Run.RoomFoes): never two in a row on the main path,
        /// so the children are fed and no stretch of the descent goes flat. Rooms not known to be
        /// empty are taken to hold foes.
        /// </summary>
        public Func<string, bool> NoFoes = s => false;

        /// <summary>
        /// 0.9.293 (the Director): rooms of the descent before. Strictly: never used, but for the
        /// required room; otherwise only when nothing else fits.
        /// </summary>
        public HashSet<string> Avoid = new HashSet<string>();
        public bool AvoidStrictly;
        /// <summary>0.9.293: with no ordinary spot on the main path, the charm shrine may take a geo rock's place.</summary>
        public bool ShrineOnRocks;
        /// <summary>0.9.295: the loop's ability may take a geo rock's place, so it isn't bound to the few ordinary spots in reach early on.</summary>
        public bool AbilityOnRocks;

        /// <summary>
        /// 0.9.293 (the Director): at most this many huge, packed rooms (<see cref="IsHuge"/>) on the main
        /// path, the opening's counted; 0 for no limit. Side branches may hold them: they're optional.
        /// </summary>
        public int HugeLimit;

        /// <summary>Room expansions before giving up on a seed (0.9.293: fewer on the first, strictest tries).</summary>
        public int SearchBudget = 50000;
        public Func<string, bool> IsHuge = s => false;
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

        /// <summary>The entrances an exit can lead into, by direction (0.9.191: doors join the sides).</summary>
        private string[] Fits(string exitDirection)
        {
            if (!plan.AllowDoors) return Opposite.TryGetValue(exitDirection, out string o) ? new[] { o } : new string[0];
            switch (exitDirection)
            {
                case "Left": return new[] { "Right", "Door" };
                case "Right": return new[] { "Left", "Door" };
                case "Door": return new[] { "Door", "Left", "Right" };
                default: return Opposite.TryGetValue(exitDirection, out string o2) ? new[] { o2 } : new string[0];
            }
        }

        private bool EntrancesFor(string exitDirection, out List<GateInfo> found)
        {
            found = new List<GateInfo>();
            foreach (string d in Fits(exitDirection))
                if (entrancesByDirection.TryGetValue(d, out var l)) found.AddRange(l);
            return found.Count > 0;
        }

        private readonly LogicData data;
        private readonly LoopPlan plan;
        private readonly Random rng;
        private readonly int seed;
        private readonly Random tabletRng;
        private readonly IReadOnlyDictionary<string, int> before;   // abilities before this loop's pickup
        private readonly IReadOnlyDictionary<string, int> after;    // and after it
        private readonly string abilityItem;
        private readonly Func<string, bool> canPlaceAt;
        private readonly int abilityRoom;                           // 0: this loop has no new ability

        private readonly Dictionary<string, List<GateInfo>> entrancesByDirection = new Dictionary<string, List<GateInfo>>();
        private readonly Dictionary<string, RoomState> stateCache = new Dictionary<string, RoomState>();
        private readonly Dictionary<string, bool> usableCache = new Dictionary<string, bool>();
        private readonly Dictionary<string, List<string>> rewardCache = new Dictionary<string, List<string>>();

        private readonly List<KeyValuePair<string, string>> chain = new List<KeyValuePair<string, string>>(); // (scene, entry gate)
        private readonly List<ChainLink> links = new List<ChainLink>();
        private readonly HashSet<string> used = new HashSet<string>();
        private string abilityLocation;
        private int expansions;

        private sealed class RoomState
        {
            public HashSet<string> Gates = new HashSet<string>();
            public List<string> Pickups = new List<string>();
            public List<KeyValuePair<string, LogicExpr>> Rocks = new List<KeyValuePair<string, LogicExpr>>();
            public bool Bench;
            public HashSet<string> Terms = new HashSet<string>();   // everything true: gates and waypoints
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
            this.seed = seed;
            rng = new Random(seed);
            tabletRng = new Random(unchecked(seed * 31 + 0x5EED));   // its own, so the rest of the loop is as before

            // The ability can land anywhere from room 3 (so earlier rooms can hold locks)
            // to two rooms before the guardian (so later rooms can use it).
            abilityRoom = abilityItem == null ? 0 : rng.Next(3, Math.Max(4, plan.Length - 1));

            foreach (GateInfo g in data.Gates.Values)
            {
                if (!IsTwoWayEdge(g) || !UsableRoom(g.Scene)) continue;
                if (g.Direction == "Door" && g.Scene.StartsWith("Room_")) continue;   // an interior room's door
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
            if (plan.RequiredScene != null && !chain.Take(Math.Max(0, abilityRoom - 1)).Any(c => c.Key == plan.RequiredScene))
                return null;

            var layout = new LoopLayout
            {
                MainPath = new List<ChainLink>(links),
                AbilityItem = abilityItem,
                AbilityLocation = abilityLocation,
                AbilityRoom = abilityRoom,
            };
            ChooseShrine(layout);
            FindBenches(layout);
            if (abilityItem != null) layout.Branches = AddBranches();
            // 0.9.261 (user): never a loop without a side branch. With no lock to put one behind, an
            // open one hangs off a free exit; if even that can't fit, this seed has no loop.
            if (layout.Branches.Count == 0)
            {
                Branch open = AddOpenBranch();
                if (open != null) layout.Branches.Add(open);
                else if (!plan.BranchOptional) return null;
            }
            ChooseTablet(layout);
            if (plan.HangRoom != null) layout.MaskMakerLink = HangOffBranch(layout);
            // The required lock must have its branch, or this loop doesn't do what it's for.
            if (plan.RequiredScene != null && !layout.Branches.Any(b => b.Links.Count > 0 && b.Links[0].Exit == RequiredLockName))
                return null;

            if (plan.Opening.Count > 0)
            {
                // The fixed rooms come first: room numbers count from the well's room, as always.
                int shift = plan.Opening.Count;
                layout.MainPath.InsertRange(0, plan.Opening);
                if (layout.AbilityRoom > 0) layout.AbilityRoom += shift;
                if (layout.ShrineRoom > 0) layout.ShrineRoom += shift;
                layout.BenchRooms = layout.BenchRooms.Select(r => r + shift).ToList();
                if (layout.TabletRoom > 0) layout.TabletRoom += shift;
                foreach (Branch b in layout.Branches) b.FromRoom += shift;
            }
            layout.SideRooms = new List<ChainLink>(plan.SideRooms);
            if (plan.LateSideRoom != null)
            {
                ChainLink late = HangLate(layout);
                if (late == null) return null;   // another seed
                layout.SideRooms.Add(late);
            }
            return layout;
        }

        private const int LateRooms = 4;   // the late room hangs off one of the last four before the guardian

        /// <summary>
        /// The late side room's link: from a free exit of one of the last rooms before the guardian
        /// (the last first), facing the room's door, that the Knight can reach from where they
        /// came in and cross back from to the way on. Null if none of those rooms has one.
        /// </summary>
        private ChainLink HangLate(LoopLayout layout)
        {
            if (!data.Gates.TryGetValue(plan.LateSideRoom, out GateInfo door) || !Opposite.TryGetValue(door.Direction, out string facing))
                return null;
            var usedGates = new HashSet<string>(links.Concat(layout.Branches.SelectMany(b => b.Links)).SelectMany(l => new[] { l.Exit, l.Entry }));
            for (int i = chain.Count - 1; i >= 1 && i >= chain.Count - LateRooms; i--)
            {
                string scene = chain[i].Key;
                string forward = GateOf(links[i].Exit);
                IReadOnlyDictionary<string, int> items = ItemsFor(i + 1);
                foreach (GateInfo g in Shuffled(ExitsFrom(scene, chain[i].Value, items)))
                {
                    if (g.Direction != facing || usedGates.Contains(g.Name)) continue;
                    if (!Crosses(scene, g.Gate, forward, items)) continue;
                    return new ChainLink { Exit = g.Name, Entry = door.Name };
                }
            }
            return null;
        }

        private IReadOnlyDictionary<string, int> ItemsFor(int room) => room <= abilityRoom ? before : after;

        /// <summary>
        /// 0.9.262: where the Mask Maker's room hangs: a free exit facing its door, in a branch room (the
        /// last rooms first), reachable from where the Knight comes into that room and with a way back
        /// to it; else a free exit of a main-path room that crosses back to the way on (the room is then
        /// a side branch of its own). Null if nothing fits. Its own random, so the rest of the loop is as before.
        /// </summary>
        private ChainLink HangOffBranch(LoopLayout layout)
        {
            if (!data.Gates.TryGetValue(plan.HangRoom, out GateInfo door)) return null;
            var hangRng = new Random(unchecked(seed * 17 + 0x3A5C));
            var usedGates = new HashSet<string>(links.Concat(plan.Opening).Concat(layout.Branches.SelectMany(b => b.Links)).Concat(plan.SideRooms)
                .SelectMany(l => new[] { l.Exit, l.Entry }));
            bool Facing(GateInfo g) => Fits(g.Direction).Contains(door.Direction);

            // Branch rooms, the last of each branch first.
            var rooms = new List<(string scene, string entry, IReadOnlyDictionary<string, int> items)>();
            foreach (Branch b in layout.Branches.OrderBy(_ => hangRng.Next()))
            {
                IReadOnlyDictionary<string, int> items = b.Open ? ItemsFor(b.FromRoom) : after;
                for (int i = b.Links.Count - 1; i >= 0; i--)
                {
                    string entry = b.Links[i].Entry;
                    int at = entry.IndexOf('[');
                    rooms.Add((entry.Substring(0, at), entry.Substring(at + 1, entry.Length - at - 2), items));
                }
            }
            foreach (var r in rooms)
                foreach (GateInfo g in ExitsFrom(r.scene, r.entry, r.items).OrderBy(_ => hangRng.Next()))
                    if (Facing(g) && !usedGates.Contains(g.Name) && Crosses(r.scene, g.Gate, r.entry, r.items))
                        return new ChainLink { Exit = g.Name, Entry = door.Name };

            // A main-path room: its own little side branch.
            for (int i = 0; i < chain.Count && i < links.Count; i++)
            {
                string scene = chain[i].Key, entry = chain[i].Value, forward = GateOf(links[i].Exit);
                IReadOnlyDictionary<string, int> items = ItemsFor(i + 1);
                foreach (GateInfo g in ExitsFrom(scene, entry, items).OrderBy(_ => hangRng.Next()))
                    if (Facing(g) && !usedGates.Contains(g.Name) && g.Gate != forward && Crosses(scene, g.Gate, forward, items))
                        return new ChainLink { Exit = g.Name, Entry = door.Name };
            }
            return null;
        }

        private string RequiredLockName => plan.RequiredScene == null ? null : $"{plan.RequiredScene}[{plan.RequiredLock}]";

        /// <summary>An exit a fixed side room (off the way, back the way you came) hangs from.</summary>
        private bool SideRoomExit(string gate) => plan.SideRooms.Any(l => l.Exit == gate);

        /// <summary>The main path holds as many huge rooms as it may (0.9.293).</summary>
        private bool HugeFull() =>
            plan.HugeLimit > 0 && plan.Opening.Select(l => l.Entry.Substring(0, l.Entry.IndexOf('[')))
                .Concat(chain.Select(c => c.Key)).Distinct().Count(s => plan.IsHuge(s)) >= plan.HugeLimit;

        private bool Dfs(int room)
        {
            if (++expansions > plan.SearchBudget) return false;

            string scene = chain[room - 1].Key;
            string entry = chain[room - 1].Value;

            if (room == abilityRoom)
            {
                // The required room comes before the ability, so its lock is a lock.
                if (plan.RequiredScene != null && !used.Contains(plan.RequiredScene)) return false;
                // The ability's room: a pickup reachable without the ability.
                List<string> spots = State(scene, entry, before).Pickups;
                // 0.9.295 (user: the cloak lay at the same spot in every run): or a geo rock's place, one the
                // Knight can get back out from. With both in the room, either kind is as likely.
                if (plan.AbilityOnRocks)
                {
                    List<string> rocks = State(scene, entry, before).Rocks.Where(r => Leads(scene, entry, r.Value, entry, after)).Select(r => r.Key).ToList();
                    if (rocks.Count > 0 && (spots.Count == 0 || rng.Next(2) == 0)) spots = rocks;
                }
                if (spots.Count == 0) return false;
                abilityLocation = spots[rng.Next(spots.Count)];
            }

            // Not an exit a fixed side room hangs from (0.9.85: loop 1's way on took the well's right
            // exit, the Ancestral Mound's, so that door led only to the Mound).
            List<GateInfo> exits = Shuffled(ExitsFrom(scene, entry, ItemsFor(room)).Where(g => !SideRoomExit(g.Name)).ToList());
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
                string[] fits = null;
                bool needsAbilityYet = plan.AbilityRequired && abilityRoom > 0 && !PathNeedsAbility();
                HashSet<string> gatedHere = needsAbilityYet ? new HashSet<string>(GatedExits(scene, entry).Select(g => g.Name)) : null;
                foreach (GateInfo ex in exits)
                {
                    fits = Fits(ex.Direction);
                    if (!fits.Contains(guardianEntry.Direction)) continue;
                    if (needsAbilityYet && !gatedHere.Contains(ex.Name)) continue;   // the last chance to need it
                    links.Add(new ChainLink { Exit = ex.Name, Entry = guardianEntry.Name });
                    return true;
                }
                return false;
            }

            foreach (GateInfo ex in exits)
            {
                if (!EntrancesFor(ex.Direction, out var candidates)) continue;

                List<GateInfo> options = Shuffled(candidates.Where(c => !used.Contains(c.Scene)).ToList());
                if (abilityRoom > 0 && room + 1 != abilityRoom)
                {
                    // Before the ability, prefer rooms with a lock; after it, rooms the ability lets you through.
                    options = options.OrderBy(o => GatedExits(o.Scene, o.Gate).Count == 0).ToList();
                }
                // 0.9.293: the last descent's rooms last, or not at all; and no more huge rooms than allowed.
                if (plan.Avoid.Count > 0)
                    options = plan.AvoidStrictly
                        ? options.Where(o => !plan.Avoid.Contains(o.Scene) || o.Scene == plan.RequiredScene).ToList()
                        : options.OrderBy(o => plan.Avoid.Contains(o.Scene)).ToList();
                if (HugeFull()) options = options.Where(o => !plan.IsHuge(o.Scene)).ToList();
                if (plan.RequiredScene != null && room + 1 < abilityRoom)
                {
                    // The required room first, when it fits here, entered so that its lock is locked.
                    options = options.OrderBy(o => !(o.Scene == plan.RequiredScene
                        && GatedExits(o.Scene, o.Gate).Any(g => g.Gate == plan.RequiredLock))).ToList();
                }

                // Never two rooms in a row without foes: an empty room is only followed by one with some.
                if (plan.NoFoes(scene)) options = options.Where(o => !plan.NoFoes(o.Scene)).ToList();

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
        /// 0.10.2 (user: three charms bunched on a tiny ledge in Fungus3_26, one hard to tell from the next): spots with
        /// under 4 tiles of floor from wall or edge to wall or edge, measured from the game's own rooms. A charm shrine
        /// is never put on one, as its charms lie 1.6 apart; an ability, being one thing, still may be. A set, not an
        /// array: see RandoDataLoader.PickupPools.
        /// </summary>
        public static readonly HashSet<string> TooNarrowForShrine = new HashSet<string>
        {
            "Hallownest_Seal-Fog_Canyon_East", "Geo_Rock-Cliffs_Main_4", "Geo_Rock-Crossroads_Before_Fungal_Dupe_2",
            "Geo_Rock-Cliffs_Main_2", "Geo_Rock-Crossroads_Aspid_Arena_Dupe_2", "Geo_Rock-Crossroads_Aspid_Arena",
            "Geo_Rock-Greenpath_Waterfall", "Thorns_of_Agony", "Geo_Rock-Greenpath_Obbles_Fool_Eater",
            "Geo_Rock-Above_Mantis_Lords_2", "Geo_Rock-Crystal_Peak_Mimic_Grub", "Geo_Rock-Above_Mask_Maker_2",
            "Geo_Rock-Greenpath_Hunter's_Journal", "Crystal_Heart", "Geo_Rock-Greenpath_Below_Toll",
            "Geo_Rock-Deepnest_By_Mantis_Lords_Requires_Claw_3", "Geo_Rock-City_of_Tears_Lemm", "Geo_Rock-King's_Station",
            "Geo_Rock-Greenpath_Below_Hornet", "Geo_Rock-Mantis_Village_Above_Claw_Dupe", "Geo_Rock-Love_Key",
            "Geo_Rock-Below_Gorb_Dupe", "Vessel_Fragment-Stag_Nest", "Geo_Rock-Cliffs_Main_1",
            "Geo_Rock-Beast's_Den_Below_Herrah", "Geo_Rock-Abyss_1", "Geo_Rock-Abyss_2",
            "Geo_Rock-Basin_Tunnel", "Geo_Rock-Waterways_Tuk", "Geo_Rock-Hive_Outside_Bench",
            // No floor found under these in the room's files.
            "Geo_Rock-Crossroads_Aspid_Arena_Dupe_1", "Geo_Rock-Fungal_Below_Shrumal_Ogres", "Geo_Rock-Fungal_After_Cornifer",
            "Geo_Rock-Crystal_Peak_Dive_Egg_Dupe", "Geo_Rock-Abyss_3", "Flukenest",
        };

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
                    if (spot != abilityLocation && !TooNarrowForShrine.Contains(spot)) spots.Add(new KeyValuePair<int, string>(room, spot));
            }
            if (spots.Count == 0)
            {
                if (plan.ShrineOnRocks) ShrineOnRock(layout);
                return;
            }
            var pick = spots[rng.Next(spots.Count)];
            layout.ShrineRoom = pick.Key;
            layout.ShrineLocation = pick.Value;
        }

        /// <summary>
        /// 0.9.293: no ordinary spot is free (nearly every first descent), so the shrine takes the place
        /// of a geo rock past the well's room, one the Knight can reach and go on from. Its own random,
        /// so the rest of the loop is as before.
        /// </summary>
        private void ShrineOnRock(LoopLayout layout)
        {
            var spots = new List<KeyValuePair<int, string>>();
            for (int i = 1; i < chain.Count && i < links.Count; i++)
            {
                string scene = chain[i].Key, entry = chain[i].Value;
                IReadOnlyDictionary<string, int> items = ItemsFor(i + 1);
                foreach (var rock in State(scene, entry, items).Rocks)
                    if (rock.Key != abilityLocation && !TooNarrowForShrine.Contains(rock.Key) && Leads(scene, entry, rock.Value, GateOf(links[i].Exit), items)) spots.Add(new KeyValuePair<int, string>(i + 1, rock.Key));
            }
            if (spots.Count == 0) return;
            var pick = spots[new Random(unchecked(seed * 13 + 0x60CC)).Next(spots.Count)];
            layout.ShrineRoom = pick.Key;
            layout.ShrineLocation = pick.Value;
            layout.ShrineOnRock = true;
        }

        /// <summary>The main path's rooms with a bench within reach on the way through.</summary>
        private void FindBenches(LoopLayout layout)
        {
            for (int i = 0; i < chain.Count; i++)
                if (State(chain[i].Key, chain[i].Value, ItemsFor(i + 1)).Bench) layout.BenchRooms.Add(i + 1);
        }

        /// <summary>
        /// Where a tithe's tablet would lie (0.9.80): a pickup spot on the main path past its middle,
        /// reachable with what the player has there, other than the ability's and the shrine's.
        /// Whether a tablet is put there is decided when the loop's items are placed.
        /// </summary>
        private void ChooseTablet(LoopLayout layout)
        {
            var spots = new List<KeyValuePair<int, string>>();
            for (int i = chain.Count / 2; i < chain.Count; i++)
            {
                int room = i + 1;
                foreach (string spot in State(chain[i].Key, chain[i].Value, ItemsFor(room)).Pickups)
                    if (spot != abilityLocation && spot != layout.ShrineLocation) spots.Add(new KeyValuePair<int, string>(room, spot));
            }
            if (spots.Count == 0) return;
            var pick = spots[tabletRng.Next(spots.Count)];
            layout.TabletRoom = pick.Key;
            layout.TabletLocation = pick.Value;
        }

        /// <summary>Locked side branches off rooms before the ability, each ending at a reward.</summary>
        private List<Branch> AddBranches()
        {
            var usedGates = new HashSet<string>(links.SelectMany(l => new[] { l.Exit, l.Entry }));
            usedGates.UnionWith(plan.SideRooms.Select(l => l.Exit));   // a fixed side room's door isn't a branch's
            var candidates = new List<KeyValuePair<int, GateInfo>>();
            int lowest = BacktrackLimit();
            for (int i = 0; i < abilityRoom - 1 && i < chain.Count && i < links.Count; i++)
            {
                if (i + 1 < lowest) continue;   // can't walk back this far with the ability
                string scene = chain[i].Key;
                string forward = GateOf(links[i].Exit);   // coming back, the Knight enters here
                foreach (GateInfo g in GatedExits(scene, chain[i].Value))
                {
                    if (usedGates.Contains(g.Name)) continue;
                    // From the way back in to the lock, and from the lock back on to the way forward.
                    if (!Crosses(scene, forward, g.Gate, after) || !Crosses(scene, g.Gate, forward, after)) continue;
                    candidates.Add(new KeyValuePair<int, GateInfo>(i + 1, g));
                }
            }

            var branches = new List<Branch>();
            // The required lock's branch is tried first.
            foreach (var c in Shuffled(candidates).OrderBy(c => c.Value.Name != RequiredLockName))
            {
                if (branches.Count == plan.MaxBranches) break;
                if (usedGates.Contains(c.Value.Name)) continue;
                // A room with no other exit ends a branch clearly: the player can see there's nothing
                // further. Only when none fits does a branch end in a room whose other exits are sealed.
                Branch b = Pocket(c.Value, 2, deadEndOnly: true) ?? Pocket(c.Value, 2, deadEndOnly: false);
                if (b == null) continue;
                b.FromRoom = c.Key;
                branches.Add(b);
                foreach (ChainLink l in b.Links) { usedGates.Add(l.Exit); usedGates.Add(l.Entry); }
            }
            return branches;
        }

        /// <summary>
        /// The lowest room the Knight can walk back to from the ability's room, with the ability: a
        /// locked branch is only worth anything if its room can be reached again (0.6.6: a branch was
        /// placed behind rooms entered by dropping in from above). The ability's room is left from
        /// wherever its pickup is; each room before it is crossed from its way forward to its way in.
        /// int.MaxValue if not even the ability's room can be left by its entrance.
        /// </summary>
        private int BacktrackLimit()
        {
            if (abilityRoom < 2 || abilityRoom > chain.Count) return int.MaxValue;
            string aScene = chain[abilityRoom - 1].Key;
            if (abilityLocation == null || !ReturnFromPickup(aScene, chain[abilityRoom - 1].Value, abilityLocation, after))
                return int.MaxValue;

            int lowest = abilityRoom - 1;
            for (int room = abilityRoom - 1; room >= 2; room--)
            {
                // To reach the room before this one, cross this one backwards.
                string scene = chain[room - 1].Key;
                if (!Crosses(scene, GateOf(links[room - 1].Exit), chain[room - 1].Value, after)) break;
                lowest = room - 1;
            }
            return lowest;
        }

        /// <summary>
        /// 1-2 rooms behind a locked exit, ending in a room with a reachable reward spot, and every one
        /// of them walkable back out the way it was entered. deadEndOnly: the last room must be a true
        /// dead end (its only exit is the way in); every dead end is tried, not just a sample.
        /// </summary>
        private Branch Pocket(GateInfo lockExit, int depth, bool deadEndOnly, IReadOnlyDictionary<string, int> items = null)
        {
            items = items ?? after;
            if (!EntrancesFor(lockExit.Direction, out var candidates)) return null;

            // 0.9.293: branches keep out the last descent's rooms too, while the rule is strict.
            List<GateInfo> free = candidates.Where(c => !used.Contains(c.Scene)
                && !(plan.AvoidStrictly && plan.Avoid.Contains(c.Scene))).ToList();
            List<GateInfo> options;
            if (deadEndOnly)
            {
                options = Shuffled(free.Where(c => IsDeadEnd(c.Scene)).ToList());
                if (depth > 1) options.AddRange(Shuffled(free.Where(c => !IsDeadEnd(c.Scene)).ToList()).Take(12));
            }
            else options = Shuffled(free).Take(12).ToList();

            foreach (GateInfo next in options)
            {
                var link = new ChainLink { Exit = lockExit.Name, Entry = next.Name };
                bool deadEnd = IsDeadEnd(next.Scene);

                if (!deadEndOnly || deadEnd)
                {
                    List<string> rewards = BranchRewards(next, items);
                    if (rewards.Count > 0)
                    {
                        used.Add(next.Scene);
                        var b = new Branch { RewardLocation = rewards[rng.Next(rewards.Count)], DeadEnd = deadEnd };
                        b.Links.Add(link);
                        return b;
                    }
                    if (deadEnd) continue;   // nowhere further to go
                }

                if (depth > 1)
                {
                    foreach (GateInfo onward in ExitsFrom(next.Scene, next.Gate, items)
                                 .Where(o => Crosses(next.Scene, o.Gate, next.Gate, items)).Take(4))
                    {
                        used.Add(next.Scene);
                        Branch rest = Pocket(onward, depth - 1, deadEndOnly, items);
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

        /// <summary>A branch room's reward spots, entering by this gate: reachable, and with a way back out.</summary>
        private List<string> BranchRewards(GateInfo entry, IReadOnlyDictionary<string, int> items)
        {
            string key = (ReferenceEquals(items, after) ? "a:" : "b:") + entry.Name;
            if (rewardCache.TryGetValue(key, out var cached)) return cached;
            List<string> rewards = State(entry.Scene, entry.Gate, items).Pickups
                .Where(r => ReturnFromPickup(entry.Scene, entry.Gate, r, items)).ToList();
            rewardCache[key] = rewards;
            return rewards;
        }

        /// <summary>
        /// 0.9.261: an open side branch, for a loop no lock could give one: any free exit of a
        /// main-path room that the Knight can reach from the way in and come back from to the way
        /// on, leading 1-2 rooms to a reward, all with what the Knight holds in that room (so a
        /// branch before the ability doesn't need it). Dead ends first, as with locked branches.
        /// </summary>
        private Branch AddOpenBranch()
        {
            var usedGates = new HashSet<string>(links.Concat(plan.Opening).SelectMany(l => new[] { l.Exit, l.Entry }));
            usedGates.UnionWith(plan.SideRooms.Select(l => l.Exit));
            var candidates = new List<KeyValuePair<int, GateInfo>>();
            for (int i = 0; i < chain.Count && i < links.Count; i++)
            {
                string scene = chain[i].Key, entry = chain[i].Value;
                string forward = GateOf(links[i].Exit);
                IReadOnlyDictionary<string, int> items = ItemsFor(i + 1);
                foreach (GateInfo g in ExitsFrom(scene, entry, items))
                {
                    if (usedGates.Contains(g.Name) || g.Gate == forward) continue;
                    if (!Crosses(scene, g.Gate, forward, items)) continue;   // back from it to the way on
                    candidates.Add(new KeyValuePair<int, GateInfo>(i + 1, g));
                }
            }
            foreach (bool deadEndOnly in new[] { true, false })
                foreach (var c in Shuffled(candidates).Take(40))
                {
                    Branch b = Pocket(c.Value, 2, deadEndOnly, ItemsFor(c.Key));
                    if (b == null) continue;
                    b.FromRoom = c.Key;
                    b.Open = true;
                    return b;
                }
            return null;
        }

        /// <summary>Exits the loop's ability opens: reachable with it, not without.</summary>
        /// <summary>
        /// Whether a main-path exit so far, after the ability's room, can't be reached without the
        /// ability: then the loop can't be finished without picking it up.
        /// </summary>
        private bool PathNeedsAbility()
        {
            for (int i = abilityRoom; i < chain.Count && i < links.Count; i++)
            {
                string exit = links[i].Exit;
                if (GatedExits(chain[i].Key, chain[i].Value).Any(g => g.Name == exit)) return true;
            }
            return false;
        }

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
        private RoomState State(string scene, string entryGate, IReadOnlyDictionary<string, int> items) =>
            Reach(scene, new[] { $"{scene}[{entryGate}]" }, items);

        /// <summary>Which exits and pickup spots of a room are reachable from these starting terms.</summary>
        private RoomState Reach(string scene, IEnumerable<string> start, IReadOnlyDictionary<string, int> items)
        {
            List<string> startList = start.OrderBy(t => t).ToList();
            string key = $"{(ReferenceEquals(items, before) ? "b" : "a")}|{scene}|{string.Join(",", startList)}";
            if (stateCache.TryGetValue(key, out RoomState cached)) return cached;

            var state = new RoomState();
            var ctx = new EvalContext(data, items);
            foreach (string t in startList) ctx.True.Add(t);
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
            state.Terms.UnionWith(ctx.True);
            if (data.PickupsByScene.TryGetValue(scene, out var pickups))
                foreach (var p in pickups)
                    if (canPlaceAt(p.Key) && p.Value.Eval(ctx, 0)) state.Pickups.Add(p.Key);
            if ((plan.ShrineOnRocks || plan.AbilityOnRocks) && data.RocksByScene.TryGetValue(scene, out var rocks))
                foreach (var r in rocks)
                    if (canPlaceAt(r.Key) && r.Value.Eval(ctx, 0)) state.Rocks.Add(r);
            if (data.BenchesByScene.TryGetValue(scene, out var benches)) state.Bench = benches.Any(b => b.Eval(ctx, 0));

            stateCache[key] = state;
            return state;
        }

        /// <summary>
        /// Having got into the room by this gate and gone to this pickup, can the Knight get back out
        /// the same way? Entering is not leaving: a drop through a top exit can land in a part of the
        /// room that doesn't climb back up to it (0.6.6: Fungus2_04, entered from its top, had its
        /// cache in the lower part, the room's main region, from which there's no way up).
        /// The pickup's spot is taken to be the room's own terms its logic names (a gate, or a
        /// region waypoint such as the one named after the scene), as far as they were reached.
        /// </summary>
        private bool ReturnFromPickup(string scene, string gate, string pickup, IReadOnlyDictionary<string, int> items)
        {
            LogicExpr logic = data.PickupsByScene.TryGetValue(scene, out var pickups) ? pickups.FirstOrDefault(p => p.Key == pickup).Value : null;
            if (logic == null && data.RocksByScene.TryGetValue(scene, out var rocks)) logic = rocks.FirstOrDefault(r => r.Key == pickup).Value;
            return logic != null && Leads(scene, gate, logic, gate, items);
        }

        /// <summary>Whether the Knight, in by this gate and gone to the spot with this logic, can then get to another gate.</summary>
        private bool Leads(string scene, string gate, LogicExpr logic, string to, IReadOnlyDictionary<string, int> items)
        {
            string self = $"{scene}[{to}]";
            var terms = new List<string>();
            logic.CollectTerms(terms);
            var local = new HashSet<string>(data.RelevantWaypoints(scene).Select(w => w.Key)) { scene };
            HashSet<string> reached = State(scene, gate, items).Terms;
            List<string> start = terms.Where(t => (t.StartsWith(scene + "[") || local.Contains(t)) && reached.Contains(t))
                                      .Distinct().ToList();
            if (start.Count == 0) return true;   // nothing in the room to stand on: as good as the doorway
            return start.Contains(self) || Reach(scene, start, items).Gates.Contains(self);
        }

        /// <summary>Crossing the room the other way: in by fromGate, out by toGate.</summary>
        private bool Crosses(string scene, string fromGate, string toGate, IReadOnlyDictionary<string, int> items) =>
            State(scene, fromGate, items).Gates.Contains($"{scene}[{toGate}]");

        private static string GateOf(string name)
        {
            int open = name.IndexOf('[');
            return open < 0 ? name : name.Substring(open + 1).TrimEnd(']');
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

        /// <summary>A room whose only exit is the one the Knight came in by.</summary>
        private bool IsDeadEnd(string scene) => data.GatesByScene.TryGetValue(scene, out var gates) && gates.Count == 1;

        private bool IsTwoWayEdge(GateInfo g) => g.Sides == "Both" && (Opposite.ContainsKey(g.Direction) || (plan.AllowDoors && g.Direction == "Door"));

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

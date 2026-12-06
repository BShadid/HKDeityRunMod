using System.Collections.Generic;

namespace DeityRun.Generation
{
    /// <summary>
    /// Which parts of Hallownest each loop draws its rooms from, and which rooms are never used.
    /// Areas are the Randomizer's map areas (Data/rooms.json, "MapArea").
    /// </summary>
    public static class LoopPlans
    {
        /// <summary>Loops in a full run (the last is the echo).</summary>
        public const int RunLoops = 12;

        // Rooms the logic calls crossable but playtesting showed aren't, or that are unsafe in a loop.
        public static readonly HashSet<string> Excluded = new HashSet<string>
        {
            "Deepnest_01",                                       // floor collapses into an uncrossable gap
            "Fungus1_31", "Ruins1_31", "Abyss_18", "Fungus3_50", // toll rooms: a player can arrive with no Geo
        };

        /// <summary>
        /// A fixed start to a loop, before the generated rooms: where a spell is picked up from its
        /// base-game spot, and a room that only the spell gets through. On while SpellFirst is.
        /// </summary>
        public sealed class Opening
        {
            public List<ChainLink> Links = new List<ChainLink>();       // from the well's room, in order
            public List<ChainLink> SideRooms = new List<ChainLink>();   // off the way, back the way you came
            public string StartScene, StartGate;                       // where the generated rooms pick up
            public Dictionary<string, int> Gives = new Dictionary<string, int>();   // by then, the Knight has these
            public string Guardian;                                    // fought here, so never a loop's guardian
            public HashSet<string> Scenes = new HashSet<string>();     // never in the generated rooms
        }

        private static ChainLink Link(string exit, string entry) => new ChainLink { Exit = exit, Entry = entry };

        private static readonly Dictionary<int, Opening> Openings = new Dictionary<int, Opening>
        {
            // Loop 1 (0.9.15): right of the well, the Ancestral Mound, where the Snail Shaman gives
            // Vengeful Spirit; left, Crossroads_11_alt, whose Elder Baldur only a spell gets past.
            [1] = new Opening
            {
                Links = { Link("Crossroads_01[left1]", "Crossroads_11_alt[right1]") },
                SideRooms = { Link("Crossroads_01[right1]", "Crossroads_ShamanTemple[left1]") },
                StartScene = "Crossroads_11_alt", StartGate = "right1",
                Gives = { ["FIREBALL"] = 1 },
                Scenes = { "Crossroads_01", "Crossroads_ShamanTemple", "Crossroads_11_alt" },
            },
            // Loop 4 (0.9.16): left of the well, Soul Master's arena; he guards Desolate Dive, as in
            // the base game. Out its upper left, the Sanctum room below the arena, whose floors only
            // Dive breaks; the loop goes on from its lower right exit. The well's right exit is sealed.
            [4] = new Opening
            {
                Links =
                {
                    Link("Crossroads_01[left1]", "Ruins1_24[right1]"),
                    Link("Ruins1_24[left1]", "Ruins1_32[right1]"),
                },
                StartScene = "Ruins1_32", StartGate = "right1",
                Gives = { ["QUAKE"] = 1 },
                Guardian = "Soul_Master",
                Scenes = { "Crossroads_01", "Ruins1_24", "Ruins1_32" },
            },
        };

        /// <summary>This loop's opening, or null for one that starts straight from the well.</summary>
        public static Opening OpeningFor(int loop) =>
            DeityRunMod.GS.SpellFirst && Openings.TryGetValue(loop, out Opening o) ? o : null;

        /// <summary>Guardians fought in an opening: never chosen to end a loop.</summary>
        public static IEnumerable<string> OpeningGuardians()
        {
            if (!DeityRunMod.GS.SpellFirst) yield break;
            foreach (Opening o in Openings.Values)
                if (o.Guardian != null) yield return o.Guardian;
        }

        private static readonly string[] Tier1 = { "Forgotten Crossroads", "Greenpath", "Fungal Wastes" };
        private static readonly string[] Tier2 = { "City of Tears", "Royal Waterways", "Fog Canyon" };
        private static readonly string[] Tier3 = { "Deepnest", "Crystal Peak", "Queen's Gardens", "Kingdom's Edge" };
        private static readonly string[] Tier4 = { "Ancient Basin", "Resting Grounds", "Howling Cliffs" };

        /// <summary>The plan for a loop, numbered from 1. Areas open up three loops at a time, like the guardian tiers.</summary>
        /// <param name="hasLeftWay">The Knight can already get through Fungus1_02's left1 without the
        /// cloak (claw or wings, given in dev mode say), so it wouldn't be a lock: no Hornet's lead.</param>
        public static LoopPlan For(int loop, int length, GuardianInfo guardian, GuardianRoute route, bool hasLeftWay = false)
        {
            var excluded = new HashSet<string>(Excluded);
            excluded.UnionWith(GuardianPool.Scenes);   // a guardian's room is only ever the end of a loop
            excluded.UnionWith(Hub.Market.Scenes);     // the market and the vendors' rooms belong to the hub
            excluded.UnionWith(Challenges.ChallengeCourses.Scenes);   // the challenge courses' rooms are theirs alone
            var plan = new LoopPlan
            {
                Length = length,
                ExcludedScenes = excluded,
                GuardianScene = guardian.Scene,
                GuardianEntry = route.Entry,
            };
            plan.AllowedAreas.UnionWith(Tier1);
            Opening opening = OpeningFor(loop);
            if (opening != null)
            {
                plan.Opening.AddRange(opening.Links);
                plan.SideRooms.AddRange(opening.SideRooms);
                plan.StartScene = opening.StartScene;
                plan.StartGate = opening.StartGate;
                // The opening's rooms count toward the loop's length (the well's room always did).
                plan.Length = System.Math.Max(3, length - opening.Links.Count);
                excluded.UnionWith(opening.Scenes);
            }
            // Loop 1 passes Fungus1_02, where Hornet is first seen running off through left1; that
            // exit needs the cloak (loop 1's ability) and hides a branch: the first lesson that a
            // side exit is worth coming back to.
            if (loop == 1 && DeityRunMod.GS.HornetLeadsTheWay && !hasLeftWay)
            {
                plan.RequiredScene = "Fungus1_02";
                plan.RequiredLock = "left1";
            }
            if (loop >= 4) plan.AllowedAreas.UnionWith(Tier2);
            if (loop >= 7) plan.AllowedAreas.UnionWith(Tier3);
            if (loop >= 10) plan.AllowedAreas.UnionWith(Tier4);
            return plan;
        }
    }
}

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

        private static readonly string[] Tier1 = { "Forgotten Crossroads", "Greenpath", "Fungal Wastes" };
        private static readonly string[] Tier2 = { "City of Tears", "Royal Waterways", "Fog Canyon" };
        private static readonly string[] Tier3 = { "Deepnest", "Crystal Peak", "Queen's Gardens", "Kingdom's Edge" };
        private static readonly string[] Tier4 = { "Ancient Basin", "Resting Grounds", "Howling Cliffs" };

        /// <summary>The plan for a loop, numbered from 1. Areas open up three loops at a time, like the guardian tiers.</summary>
        public static LoopPlan For(int loop, int length, GuardianInfo guardian, GuardianRoute route)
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
            if (loop >= 4) plan.AllowedAreas.UnionWith(Tier2);
            if (loop >= 7) plan.AllowedAreas.UnionWith(Tier3);
            if (loop >= 10) plan.AllowedAreas.UnionWith(Tier4);
            return plan;
        }
    }
}

using System.Collections.Generic;
using DeityRun.Logic;
using ItemChanger;
using ItemChanger.Items;

namespace DeityRun.Rewards
{
    /// <summary>
    /// At the start of a run, every base-game charm, mask shard, vessel fragment, charm notch and
    /// Pale Ore lying in a room becomes a 100 Geo pickup. Progression comes from the loop's own
    /// rewards (caches, shrines, guardians, shops) instead. Shops and NPCs are left alone; they
    /// get their own systems. Relics (journals, seals, idols, eggs) stay as they are.
    /// </summary>
    internal static class BaseGameReplacements
    {
        public const int GeoPerPickup = 100;

        private static readonly string[] ReplacedPools = { "Charm", "Mask", "Vessel", "Notch", "Ore" };

        public static void Apply()
        {
            LogicData data = RandoDataLoader.Load();
            var placements = new List<AbstractPlacement>();
            var seen = new HashSet<string>();

            foreach (string pool in ReplacedPools)
            {
                if (!data.LocationsByPool.TryGetValue(pool, out var names)) continue;
                foreach (string name in names)
                {
                    // Pools list some locations more than once (e.g. Salubra's notches); NPCs keep theirs.
                    if (!seen.Add(name) || RandoDataLoader.NotPickups.Contains(name)) continue;

                    AbstractLocation location = Finder.GetLocation(name);
                    if (location == null) continue;
                    AbstractPlacement p = location.Wrap();
                    p.Add(SpawnGeoItem.MakeGeoItem(GeoPerPickup));
                    placements.Add(p);
                }
            }

            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            DeityRunMod.Instance.Log($"Replaced {placements.Count} base-game charms, mask shards, vessel fragments, notches and Pale Ore with {GeoPerPickup} Geo each");
        }
    }
}

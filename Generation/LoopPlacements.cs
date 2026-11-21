using System;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Rewards;
using ItemChanger;
using ItemChanger.Locations;

namespace DeityRun.Generation
{
    /// <summary>
    /// Puts a loop's ability and rewards into the world with ItemChanger:
    /// the ability, the charm shrine (3 charms), the guardian's offer (3 charms, one tier higher, drawn here and given by GuardianRewards)
    /// and a cache at the end of each locked branch (mask shard or vessel fragment).
    /// </summary>
    internal static class LoopPlacements
    {
        public const int ShrineOptions = 3;
        public const int GuardianOptions = 3;

        private static readonly List<string> BranchOptions = new List<string> { "Mask_Shard", "Vessel_Fragment" };

        private static readonly Dictionary<string, bool> placeable = new Dictionary<string, bool>();

        /// <summary>
        /// For the generator: is this a spot where something lies in the room (a shiny or a chest)?
        /// Cached, because a lookup copies the location.
        /// </summary>
        public static bool CanPlaceAt(string location)
        {
            if (!placeable.TryGetValue(location, out bool ok))
            {
                AbstractLocation loc = Finder.GetLocation(location);
                placeable[location] = ok = loc is ExistingFsmContainerLocation || loc is ObjectLocation;
            }
            return ok;
        }

        public static void Place(LoopLayout layout, int loop, int runSeed)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls.LocationsByLoop.ContainsKey(loop))
            {
                // Replaying an abandoned loop: its items are already in the world (or taken).
                DeityRunMod.Instance.Log($"Loop {loop}'s items were already placed");
                return;
            }

            var rng = new Random(unchecked(runSeed * 17 + loop * 7919));   // same offers if the loop is regenerated
            var offered = new HashSet<string>();
            var placements = new List<AbstractPlacement>();
            var spots = new List<string>();

            if (layout.AbilityItem != null && layout.AbilityLocation != null)
                Add(placements, spots, layout.AbilityLocation, Finder.GetItem(layout.AbilityItem));

            if (layout.ShrineLocation != null)
            {
                List<string> charms = CharmPool.Draw(loop, false, Blessings.BlessingRules.OfferCount(ShrineOptions), rng, offered);
                offered.UnionWith(charms);
                if (charms.Count > 0)
                {
                    Add(placements, spots, layout.ShrineLocation, CacheItem.Make($"L{loop}S", "Charm Shrine", charms));
                    DeityRunMod.Instance.Log($"  Charm shrine in room {layout.ShrineRoom} at {layout.ShrineLocation}: {string.Join(", ", charms)}");
                }
            }

            // The guardian's offer is drawn now, so it never repeats the shrine's charms,
            // and handed over when the guardian falls (see Guardians/GuardianRewards).
            if (!ls.GuardianOfferByLoop.ContainsKey(loop))
            {
                List<string> charms = CharmPool.Draw(loop, true, Blessings.BlessingRules.OfferCount(GuardianOptions), rng, offered);
                offered.UnionWith(charms);
                ls.GuardianOfferByLoop[loop] = charms;
                DeityRunMod.Instance.Log($"  Guardian's offer: {string.Join(", ", charms)}");
            }

            for (int i = 0; i < layout.Branches.Count; i++)
                Add(placements, spots, layout.Branches[i].RewardLocation,
                    CacheItem.Make($"L{loop}B{i}", "Hidden Cache", new List<string>(BranchOptions)));

            // Replace: these spots may hold the 100 Geo that replaced a base-game pickup.
            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            ls.LocationsByLoop[loop] = spots;
        }

        private static void Add(List<AbstractPlacement> into, List<string> spots, string locationName, AbstractItem item)
        {
            AbstractLocation location = Finder.GetLocation(locationName);
            if (location == null || item == null)
            {
                DeityRunMod.Instance.LogError($"Can't place {item?.name ?? "item"} at {locationName}");
                return;
            }
            AbstractPlacement p = location.Wrap();
            p.Add(item);
            into.Add(p);
            spots.Add(locationName);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Rewards;
using ItemChanger;
using ItemChanger.Locations;
using ItemChanger.Placements;

namespace BorrowedLight.Generation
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
        /// <summary>
        /// Spots the room logic says can be reached with what a loop gives, but only with a trick
        /// a player shouldn't be expected to find. Never used for anything.
        /// </summary>
        public static readonly Dictionary<string, string> HardSpots = new Dictionary<string, string>
        {
            // Over Greenpath's acid: the logic allows a left dash into a left wall-cling; in play it
            // needs Isma's Tear, Crystal Heart or dash + wings (0.6.7 playtest).
            ["Hallownest_Seal-Greenpath"] = "over the acid in Fungus1_10",
        };

        public static bool CanPlaceAt(string location)
        {
            if (HardSpots.ContainsKey(location)) return false;
            if (location == Rewards.WellShrine.Location) return false;   // the well's own shrine (0.9.202)
            if (Challenges.ChallengeCourses.IsFinishSpot(location)) return false;   // a course's token
            if (!placeable.TryGetValue(location, out bool ok))
            {
                AbstractLocation loc = Finder.GetLocation(location);
                placeable[location] = ok = loc is ExistingFsmContainerLocation || loc is ObjectLocation;
            }
            return ok;
        }

        /// <summary>
        /// 0.9.293, for the room log: whether what this descent put at a spot was opened. Null if unknown.
        /// Once a descent's leftovers are sorted (ExpireLeftovers), only the spent list can tell.
        /// </summary>
        public static bool? Opened(string spot)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            // The last descent to use the spot: a spot left behind may be used again.
            int loop = ls.LocationsByLoop.Where(kv => kv.Value.Contains(spot)).Select(kv => kv.Key).DefaultIfEmpty(0).Max();
            if (loop == 0) return null;
            if (loop <= ls.SpotsSettledThrough) return ls.SpentSpots.Contains(spot);
            AbstractPlacement p = ItemChanger.Internal.Ref.Settings?.GetPlacements().FirstOrDefault(x => x.Name == spot);
            return p == null ? (bool?)null : p.Items.Any(i => i.WasEverObtained());
        }

        public static void Place(LoopLayout layout, int loop, int runSeed)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls.LocationsByLoop.ContainsKey(loop))
            {
                // Replaying an abandoned loop: its items are already in the world (or taken).
                BorrowedLightMod.Instance.Log($"Loop {loop}'s items were already placed");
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
                    Add(placements, spots, layout.ShrineLocation, CacheItem.Make($"L{loop}S", "Charm Shrine", charms, Blessings.BlessingRules.OfferPicks));
                    BorrowedLightMod.Instance.Log($"  Charm shrine in room {layout.ShrineRoom} at {layout.ShrineLocation}: {string.Join(", ", charms)}");
                }
            }

            // The guardian's offer is drawn now, so it never repeats the shrine's charms,
            // and handed over when the guardian falls (see Guardians/GuardianRewards).
            if (!ls.GuardianOfferByLoop.ContainsKey(loop))
            {
                List<string> charms = CharmPool.Draw(loop, true, Blessings.BlessingRules.OfferCount(GuardianOptions), rng, offered);
                offered.UnionWith(charms);
                ls.GuardianOfferByLoop[loop] = charms;
                BorrowedLightMod.Instance.Log($"  Guardian's offer: {string.Join(", ", charms)}");
            }

            for (int i = 0; i < layout.Branches.Count; i++)
                Add(placements, spots, layout.Branches[i].RewardLocation,
                    CacheItem.Make($"L{loop}B{i}", "Hidden Cache", new List<string>(BranchOptions)));

            // A tithe's tablet (0.9.80), at most one a loop, past the main path's middle. Its own
            // draw, so the offers above stay as they were.
            if (layout.TabletLocation != null && !spots.Contains(layout.TabletLocation))
            {
                string tithe = Run.Tithes.TabletFor(loop, new Random(unchecked(runSeed * 31 + loop * 104729)));
                if (tithe != null)
                {
                    Add(placements, spots, layout.TabletLocation, Run.TitheTablet.Make(loop, tithe));
                    AbstractPlacement tablet = placements.LastOrDefault();
                    if (tablet != null && tablet.Items.Any(i => i is Run.TitheTablet))
                    {
                        // The Yes/No prompt that says what the trial asks; a chest or other container
                        // that can't take a cost gives the tablet without asking.
                        if (tablet is ISingleCostPlacement priced) priced.Cost = new ChoiceCost { text = Run.Tithes.TrialPrompt(tithe) };
                        ls.TabletByLoop[loop] = tithe;
                        BorrowedLightMod.Instance.Log($"  A tithe's tablet in room {layout.TabletRoom} at {layout.TabletLocation}: {Run.Tithes.Get(tithe)?.Name}" +
                            (tablet is ISingleCostPlacement ? "" : " (no prompt: the spot takes no cost)"));
                    }
                }
            }

            // Replace: these spots may hold the 100 Geo that replaced a base-game pickup.
            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            ls.LocationsByLoop[loop] = spots;
        }

        /// <summary>
        /// A loop's loot is that loop's: when a loop ends, its charm shrine and hidden caches that
        /// weren't opened are taken away, by marking them collected, so they don't turn up when a
        /// later loop passes the same spot (0.6.8: loop 3's shrine opened in loop 5). The ability is
        /// left alone: it follows the Knight home (GuardianRewards).
        ///
        /// Each spot is also sorted (0.8.7): one whose shrine or cache was opened, or that held the
        /// loop's ability, is spent and never used again; one whose shrine or cache was left behind
        /// is free for a later loop to put a new one in. Each loop is sorted once, before its
        /// leftovers are marked collected (after that, opened and left behind look the same).
        /// </summary>
        public static void ExpireLeftovers(int throughLoop)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            var placements = ItemChanger.Internal.Ref.Settings.GetPlacements();
            var expired = new List<string>();
            var spent = new List<string>();
            foreach (var kv in ls.LocationsByLoop.OrderBy(kv => kv.Key))
            {
                if (kv.Key > throughLoop || kv.Key <= ls.SpotsSettledThrough) continue;
                foreach (string spot in kv.Value)
                {
                    AbstractPlacement p = placements.FirstOrDefault(x => x.Name == spot);
                    if (p == null) continue;
                    bool opened = p.Items.Any(i => !(i is CacheItem || i is Run.TitheTablet) || i.WasEverObtained());
                    if (opened)
                    {
                        if (ls.SpentSpots.Add(spot)) spent.Add(spot);
                        continue;
                    }
                    foreach (AbstractItem item in p.Items)
                    {
                        item.SetObtained();
                        expired.Add($"{item.name} at {spot}");
                    }
                }
            }
            ls.SpotsSettledThrough = Math.Max(ls.SpotsSettledThrough, throughLoop);
            if (spent.Count > 0) BorrowedLightMod.Instance.Log($"Spots spent for the rest of the run: {string.Join(", ", spent)}");
            if (expired.Count > 0) BorrowedLightMod.Instance.Log($"Loot left behind is gone, and its spot is free again: {string.Join(", ", expired)}");
        }

        /// <summary>
        /// Spots a loop can't use: the spent ones, and those of other loops not yet sorted (a loop
        /// under way). A loop's own spots stay allowed, so replaying it reproduces it.
        /// </summary>
        public static HashSet<string> Unavailable(int loop)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            var off = new HashSet<string>(ls.SpentSpots);
            foreach (var kv in ls.LocationsByLoop)
                if (kv.Key != loop && kv.Key > ls.SpotsSettledThrough) off.UnionWith(kv.Value);
            return off;
        }

        private static void Add(List<AbstractPlacement> into, List<string> spots, string locationName, AbstractItem item)
        {
            AbstractLocation location = Finder.GetLocation(locationName);
            if (location == null || item == null)
            {
                BorrowedLightMod.Instance.LogError($"Can't place {item?.name ?? "item"} at {locationName}");
                return;
            }
            AbstractPlacement p = location.Wrap();
            p.Add(item);
            into.Add(p);
            spots.Add(locationName);
        }
    }
}

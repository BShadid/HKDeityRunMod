using System;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Rewards;
using ItemChanger;
using ItemChanger.Placements;
using ItemChanger.Tags;
using Newtonsoft.Json;

namespace DeityRun.Hub
{
    /// <summary>
    /// Hub stage 3a: Sly keeps his shop in Dirtmouth from the start of a run (he never needs
    /// rescuing), and his stock changes with every return from the well.
    ///
    /// Each visit (before loop 1, between loops) shows up to three items: the first three still
    /// available from that visit's list, drawn at the start of the run from the charms the coming
    /// loop could offer (same rarity tiers as the shrines), a mask shard and a vessel fragment.
    /// Charms you already own drop out, so the next on the list takes their place. Unbought items
    /// are gone when the visit ends. His base-game stock is removed.
    ///
    /// Prices are placeholders until the economy is calibrated.
    /// </summary>
    internal static class SlyShop
    {
        public const int Visits = 8;       // before each of the 8 loops
        public const int PerVisit = 3;
        private const int Candidates = 10;

        public static int Price(string item)
        {
            switch (item)
            {
                case ItemNames.Mask_Shard: return 300;
                case ItemNames.Vessel_Fragment: return 250;
            }
            CharmPool.Charm c = CharmPool.All.FirstOrDefault(x => x.Item == item);
            if (c == null) return 300;
            return c.Rarity == Rarity.Common ? 150 : c.Rarity == Rarity.Uncommon ? 300 : 500;
        }

        // Charms Sly never stocks: Grimmchild grows with the guardians and brings the Troupe;
        // Sharp Shadow does nothing without Shade Cloak.
        private static readonly HashSet<string> NotSold = new HashSet<string> { "Grimmchild2", "Sharp_Shadow" };

        /// <summary>New run: replaces Sly's base-game stock with every visit's list, each item tagged with its visit.</summary>
        public static void Apply(int seed)
        {
            var rng = new Random(seed);
            var sly = (ShopPlacement)Finder.GetLocation(LocationNames.Sly).Wrap();
            sly.defaultShopItems = DefaultShopItems.None;
            // The items behind his Shopkeeper's Key go too.
            var slyKey = (ShopPlacement)Finder.GetLocation(LocationNames.Sly_Key).Wrap();
            slyKey.defaultShopItems = DefaultShopItems.None;

            var log = new List<string>();
            for (int visit = 0; visit < Visits; visit++)
            {
                Rarity max = CharmPool.MaxRarity(visit + 1);
                var list = CharmPool.All
                    .Where(c => c.Rarity <= max && !NotSold.Contains(c.Item))
                    .OrderBy(_ => rng.Next())
                    .Take(Candidates - 2)
                    .Select(c => c.Item)
                    .ToList();
                // A mask shard and a vessel fragment somewhere in the first six.
                list.Insert(rng.Next(0, 6), ItemNames.Mask_Shard);
                list.Insert(rng.Next(0, 6), ItemNames.Vessel_Fragment);

                for (int rank = 0; rank < list.Count; rank++)
                {
                    AbstractItem item = Finder.GetItem(list[rank]);
                    if (item == null) continue;
                    item.AddTag(new SlyStockTag { Visit = visit, Rank = rank });
                    sly.AddItemWithCost(item, Price(list[rank]));
                }
                log.Add($"visit {visit}: {string.Join(", ", list.Take(5))}…");
            }

            ItemChangerMod.AddPlacements(new AbstractPlacement[] { sly, slyKey }, PlacementConflictResolution.Replace);
            DeityRunMod.Instance.Log($"Sly's stock for the run (first five of each list): {string.Join("; ", log)}");
        }

        /// <summary>Sly is in his Dirtmouth shop from the start of a Deity Run.</summary>
        public static void Hook()
        {
            Modding.ModHooks.GetPlayerBoolHook += (name, orig) =>
                name == nameof(PlayerData.slyRescued) && DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun ? true : orig;
        }

        private static readonly List<SlyStockTag> registered = new List<SlyStockTag>();

        internal static void Register(SlyStockTag tag) { if (!registered.Contains(tag)) registered.Add(tag); }
        internal static void Unregister(SlyStockTag tag) => registered.Remove(tag);

        /// <summary>The ranks on show this visit: the first three of its list not yet bought or owned.</summary>
        internal static bool Shows(SlyStockTag tag)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls == null || !ls.IsDeityRun) return false;
            int visit = Math.Min(ls.LoopsCompleted, Visits - 1);
            if (tag.Visit != visit) return false;
            var showing = registered
                .Where(t => t.Visit == visit && t.Item != null && !t.Item.IsObtained() && !t.Item.Redundant())
                .OrderBy(t => t.Rank)
                .Take(PerVisit);
            return showing.Contains(tag);
        }
    }

    /// <summary>Which of Sly's visits an item is stocked for, and its place on that visit's list.</summary>
    public class SlyStockTag : Tag, IShopRequirementTag
    {
        public int Visit;
        public int Rank;

        [JsonIgnore] internal AbstractItem Item;

        public override void Load(object parent)
        {
            base.Load(parent);
            Item = parent as AbstractItem;
            SlyShop.Register(this);
        }

        public override void Unload(object parent)
        {
            base.Unload(parent);
            SlyShop.Unregister(this);
            Item = null;
        }

        [JsonIgnore] public bool MeetsRequirement => SlyShop.Shows(this);
    }
}

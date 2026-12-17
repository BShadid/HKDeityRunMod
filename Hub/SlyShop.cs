using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Rewards;
using ItemChanger;
using ItemChanger.Placements;
using ItemChanger.Tags;
using Newtonsoft.Json;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Hub stage 3a: Sly keeps his shop in Dirtmouth from the start of a run (he never needs
    /// rescuing), and his stock changes with every return from the well.
    ///
    /// Each visit (before loop 1, between loops) offers three charms: the first three of that
    /// visit's list, drawn at the start of the run from the charms the coming loop could offer
    /// (same rarity tiers as the shrines). Charms already owned elsewhere drop out, so the next on
    /// the list takes their place; one bought keeps its slot (0.9.221: at most three a visit, and
    /// no more mask shards or vessel fragments). Unbought charms are gone when the visit ends.
    /// His base-game stock is removed.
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
                    .Take(Candidates)
                    .Select(c => c.Item)
                    .ToList();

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
            BorrowedLightMod.Instance.Log($"Sly's stock for the run (first five of each list): {string.Join("; ", log)}");
        }

        /// <summary>
        /// An ability walked past in a loop (0.9.93): Sly sells it, on every visit until it's bought
        /// (no stock tag, so it's always on show, beside the visit's three). Added to his shop
        /// mid-run; the shop is put back in place so the new item loads with it.
        /// </summary>
        public static bool SellMissed(string itemName, int price)
        {
            ShopPlacement sly = ItemChanger.Internal.Ref.Settings.GetPlacements().OfType<ShopPlacement>().FirstOrDefault(p => p.Name == LocationNames.Sly);
            AbstractItem item = Finder.GetItem(itemName);
            if (sly == null || item == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Sly: couldn't stock {itemName} ({(sly == null ? "no shop of his" : "no such item")})");
                return false;
            }
            if (sly.Items.Any(i => i.name == itemName && !i.IsObtained())) return true;   // already for sale
            sly.AddItemWithCost(item, price);
            ItemChangerMod.AddPlacements(new AbstractPlacement[] { sly }, PlacementConflictResolution.Replace);
            FitPreviews(sly);
            BorrowedLightMod.Instance.Log($"Sly: now sells {itemName}, walked past, for {price} Geo");
            return true;
        }

        /// <summary>
        /// ItemChanger keeps a shop's preview texts in an array sized to its stock the first time
        /// the shop is shown. An item added later (a walked-past ability, 0.9.100) falls past its end,
        /// and opening the shop throws (ShopPlacement.OnPreviewBatch). The array grows to fit, its
        /// texts kept. Also run as a save loads, for a save whose Sly already sells one.
        /// </summary>
        public static void FitPreviews(ShopPlacement sly = null)
        {
            try
            {
                sly = sly ?? ItemChanger.Internal.Ref.Settings?.GetPlacements().OfType<ShopPlacement>().FirstOrDefault(p => p.Name == LocationNames.Sly);
                MultiPreviewRecordTag record = sly?.GetTag<MultiPreviewRecordTag>();
                if (record?.previewTexts == null || record.previewTexts.Length >= sly.Items.Count) return;
                string[] grown = new string[sly.Items.Count];
                Array.Copy(record.previewTexts, grown, record.previewTexts.Length);
                record.previewTexts = grown;
                BorrowedLightMod.Instance.Log($"Sly: the shop's preview list grown to {grown.Length} for the new stock");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Sly: couldn't fit the preview list: {e.Message}"); }
        }

        /// <summary>Sly is in his Dirtmouth shop from the start of a Borrowed Light run.</summary>
        public static void Hook()
        {
            Modding.ModHooks.GetPlayerBoolHook += (name, orig) =>
                name == nameof(PlayerData.slyRescued) && BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight ? true : orig;
            // 0.9.190: with all three nail arts, the game sends Sly down to his storeroom to wait as a
            // Nailmaster, and the shop stands empty: a missed ability couldn't be bought. In a Borrowed Light run's
            // shop he hasn't heard about the arts.
            Modding.ModHooks.GetPlayerBoolHook += (name, orig) =>
            {
                if (!orig || name != nameof(PlayerData.hasAllNailArts) || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return orig;
                if (GameManager.instance == null || GameManager.instance.sceneName != ShopScene) return orig;
                if (!storeroomLogged) { storeroomLogged = true; BorrowedLightMod.Instance.Log("Sly: all three nail arts known, but he keeps the shop (not the storeroom)"); }
                return false;
            };
        }

        private const string ShopScene = "Room_shop";
        private static bool storeroomLogged;

        private static readonly List<SlyStockTag> registered = new List<SlyStockTag>();

        internal static void Register(SlyStockTag tag) { if (!registered.Contains(tag)) registered.Add(tag); }
        internal static void Unregister(SlyStockTag tag) => registered.Remove(tag);

        /// <summary>
        /// The ranks on show this visit: the first three of its list, skipping charms owned from
        /// elsewhere; one bought here keeps its slot, so a visit sells three at most (0.9.221).
        /// Mask shards and vessel fragments stocked by an older build aren't shown.
        /// </summary>
        internal static bool Shows(SlyStockTag tag)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight) return false;
            int visit = Math.Min(ls.LoopsCompleted, Visits - 1);
            if (tag.Visit != visit) return false;
            var showing = registered
                .Where(t => t.Visit == visit && t.Item != null && !NotCharm(t.Item.name) && (t.Item.IsObtained() || !t.Item.Redundant()))
                .OrderBy(t => t.Rank)
                .Take(PerVisit);
            return showing.Contains(tag) && !tag.Item.IsObtained();
        }

        private static bool NotCharm(string item) => item == ItemNames.Mask_Shard || item == ItemNames.Vessel_Fragment;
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

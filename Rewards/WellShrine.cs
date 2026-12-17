using System.Collections.Generic;
using System.Linq;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.UIDefs;
using UnityEngine;

namespace BorrowedLight.Rewards
{
    /// <summary>
    /// The well's own charm shrine (0.9.202): the Hallownest Seal's spot in Crossroads_01, the room
    /// under the well every descent drops into, holds a charm shrine instead of the seal. One a run,
    /// and not a loop's loot: it never fades at a loop's end, so it can be opened whenever the
    /// Knight likes.
    ///
    /// Its charms are drawn as it's opened, from that loop's rarity tiers (as a loop's shrine
    /// would), so leaving it shut for a later, richer loop is a choice. The same rules as any
    /// shrine: charms owned or already lying out unchosen aren't offered, nor this loop's
    /// guardian's offer; the Excess takes two. Its shine shows the best rarity it would offer now.
    /// The generator never puts a loop's own pickups on this spot.
    /// </summary>
    internal static class WellShrine
    {
        public const string Location = "Hallownest_Seal-Crossroads_Well";
        public const string CacheId = "WellS";   // ends in S: a charm offering, so its options get their floating icons

        /// <summary>Puts the shrine on the seal's spot, at a run's start and on loading a run begun before it existed.</summary>
        public static void Apply()
        {
            if (Ref.Settings == null) return;
            if (Ref.Settings.GetPlacements().Any(p => p.Items.Any(i => i is WellShrineItem))) return;
            AbstractLocation loc = Finder.GetLocation(Location);
            if (loc == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Well shrine: ItemChanger has no location {Location}");
                return;
            }
            AbstractPlacement p = loc.Wrap();
            p.Add(WellShrineItem.Make());
            ItemChangerMod.AddPlacements(new[] { p }, PlacementConflictResolution.Replace);
            BorrowedLightMod.Instance.Log($"Well shrine: a charm shrine at {Location}, for any descent");
        }

        /// <summary>The loop whose tiers it would draw from now: the descent under way, else the next.</summary>
        public static int LoopNow()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            return ls == null ? 1 : Mathf.Max(1, ls.LoopsCompleted + 1);
        }
    }

    /// <summary>A charm shrine whose charms are drawn as it's opened (see <see cref="WellShrine"/>).</summary>
    public class WellShrineItem : CacheItem
    {
        public static WellShrineItem Make()
        {
            var item = new WellShrineItem { name = "BorrowedLight_Cache_" + WellShrine.CacheId, cacheId = WellShrine.CacheId, options = new List<string>(), picks = 1 };
            ISprite sprite = (Finder.GetItem("Wayward_Compass")?.UIDef as MsgUIDef)?.sprite ?? new ItemChangerSprite("ShopIcons.Geo");
            item.UIDef = new MsgUIDef
            {
                name = new BoxedString("Charm Shrine"),
                shopDesc = new BoxedString("Its charms are this descent's. Take one; the rest will fade."),
                sprite = sprite,
            };
            return item;
        }

        public override void GiveImmediate(GiveInfo info)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            int loop = WellShrine.LoopNow();
            var exclude = new HashSet<string>();
            if (ls != null && ls.GuardianOfferByLoop.TryGetValue(loop, out List<string> g)) exclude.UnionWith(g);
            // Charms already lying out, from an opened shrine or offer not yet chosen from.
            foreach (AbstractPlacement p in Ref.Settings.GetPlacements())
                if (Caches.CacheOf(p.Name) != null)
                    foreach (AbstractItem i in p.Items)
                        if (!i.IsObtained()) exclude.Add(i.name);

            var rng = new System.Random(unchecked((ls?.RunSeed ?? 0) * 53 + loop * 7907));
            picks = Mathf.Max(1, Blessings.BlessingRules.OfferPicks);
            options = CharmPool.Draw(loop, false, Blessings.BlessingRules.OfferCount(Generation.LoopPlacements.ShrineOptions), rng, exclude);
            BorrowedLightMod.Instance.Log($"Well shrine opened in loop {loop}: {(options.Count == 0 ? "no charm left to offer" : string.Join(", ", options))}");
            if (options.Count == 0)
            {
                HeroController.instance?.AddGeo(BaseGameReplacements.GeoPerPickup);
                return;
            }
            picks = Mathf.Min(picks, options.Count);
            Caches.Open(this);
        }
    }
}

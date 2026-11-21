using System.Collections.Generic;
using ItemChanger;
using ItemChanger.UIDefs;

namespace DeityRun.Rewards
{
    /// <summary>
    /// A pickup that holds a choice. Taking it scatters its options as separate pickups around
    /// the Knight; taking one of those dissolves the rest (see Caches). Used for branch rewards
    /// (mask shard or vessel fragment), charm shrines and guardian offers.
    /// Saved by ItemChanger with the rest of its placement, so it needs public fields and a
    /// parameterless constructor.
    /// </summary>
    public class CacheItem : AbstractItem
    {
        /// <summary>Unique within a run, letters and digits only (it's part of placement names).</summary>
        public string cacheId;

        /// <summary>ItemChanger item names, one per option.</summary>
        public List<string> options = new List<string>();

        public static CacheItem Make(string cacheId, string title, List<string> options)
        {
            var item = new CacheItem { name = $"DeityRun_Cache_{cacheId}", cacheId = cacheId, options = options };

            // Show the first option's icon, so the cache hints at what's inside.
            ISprite sprite = (Finder.GetItem(options[0])?.UIDef as MsgUIDef)?.sprite
                             ?? new ItemChangerSprite("ShopIcons.Geo");
            item.UIDef = new MsgUIDef
            {
                name = new BoxedString(title),
                shopDesc = new BoxedString("Take one; the rest will fade."),
                sprite = sprite,
            };
            return item;
        }

        public override void GiveImmediate(GiveInfo info) => Caches.Open(this);
    }
}

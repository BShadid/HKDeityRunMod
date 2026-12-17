using System.Collections.Generic;
using System.Linq;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.Placements;
using ItemChanger.Util;
using UnityEngine;

namespace BorrowedLight.Rewards
{
    /// <summary>
    /// Charm pickups shine in their rarity's colour (0.9.198), as a roguelike's loot does, so the
    /// tiers the run is balanced around can be seen at a glance: Common green, Uncommon blue,
    /// Rare purple (<see cref="GlobalSettings.RarityCommonColor"/> and the rest). Anything that
    /// isn't a charm stays white.
    ///
    /// The colour is laid on the shiny's own picture, the same way ItemChanger tints a pickup gold
    /// when everything in it was had before (its SetShinyColor, done as the shiny's machine starts):
    /// so it's set after that, and kept set while the pickup is in the room.
    ///
    /// A pickup is a charm pickup if what's still in it holds a charm from the pool: a charm
    /// itself (an offer's scattered options), or a charm shrine or guardian's offer still closed.
    /// One holding several shines in the highest rarity among them (a guardian's offer, a tier up
    /// from the shrine, shows it before it's opened).
    /// </summary>
    internal sealed class RarityShine : MonoBehaviour
    {
        private float next;
        private readonly HashSet<string> logged = new HashSet<string>();

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Rarity Shine");
            DontDestroyOnLoad(go);
            go.AddComponent<RarityShine>();
        }

        private static readonly Dictionary<string, Color> parsed = new Dictionary<string, Color>();

        private static Color Parse(string hex, Color fallback)
        {
            hex = (hex ?? "").Trim().TrimStart('#');
            if (parsed.TryGetValue(hex, out Color c)) return c;
            if (!ColorUtility.TryParseHtmlString("#" + hex, out c)) c = fallback;
            c.a = 1f;
            parsed[hex] = c;
            return c;
        }

        public static Color ColourOf(Rarity r)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            switch (r)
            {
                case Rarity.Rare: return Parse(gs.RarityRareColor, new Color(0.82f, 0.55f, 1f));
                case Rarity.Uncommon: return Parse(gs.RarityUncommonColor, new Color(0.48f, 0.72f, 1f));
                default: return Parse(gs.RarityCommonColor, new Color(0.55f, 1f, 0.55f));
            }
        }

        /// <summary>The rarity of a charm in the pool, by its ItemChanger name; null for anything else.</summary>
        public static Rarity? RarityOf(string itemName) =>
            CharmPool.All.FirstOrDefault(c => c.Item == itemName)?.Rarity;

        /// <summary>The highest rarity among the charms an item holds: itself, or a cache's options.</summary>
        private static Rarity? Highest(AbstractItem item)
        {
            // The well's shrine draws as it opens: the best its loop's tiers would give now (0.9.202).
            if (item is WellShrineItem well && well.options.Count == 0) return CharmPool.MaxRarity(WellShrine.LoopNow());
            if (item is CacheItem cache)
            {
                Rarity? best = null;
                foreach (string option in cache.options)
                {
                    Rarity? r = RarityOf(option);
                    if (r.HasValue && (!best.HasValue || r.Value > best.Value)) best = r;
                }
                return best;
            }
            return RarityOf(item.name);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.25f;
            if (!BorrowedLightMod.GS.RarityShine || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || GameManager.instance == null) return;
            string scene = GameManager.instance.sceneName;
            IEnumerable<AbstractPlacement> placements;
            try { placements = Ref.Settings?.GetPlacements(); } catch { return; }
            if (placements == null) return;

            foreach (AbstractPlacement p in placements)
            {
                if (!(p is IPrimaryLocationPlacement lp) || lp.Location?.sceneName != scene) continue;
                List<AbstractItem> left = p.Items.Where(i => !i.IsObtained()).ToList();
                if (left.Count == 0) continue;
                Rarity? best = null;
                foreach (AbstractItem item in left)
                {
                    Rarity? r = Highest(item);
                    if (r.HasValue && (!best.HasValue || r.Value > best.Value)) best = r;
                }
                if (!best.HasValue) continue;
                Color colour = ColourOf(best.Value);

                // A shiny is named for its placement and item, or (made with a cost) its placement alone.
                var shinies = new HashSet<GameObject>();
                foreach (AbstractItem item in left)
                {
                    GameObject s = GameObject.Find(ShinyUtility.GetShinyName(p, item));
                    if (s != null) shinies.Add(s);
                }
                GameObject priced = GameObject.Find(ShinyUtility.GetShinyPrefix(p));
                if (priced != null) shinies.Add(priced);

                foreach (GameObject shiny in shinies)
                {
                    SpriteRenderer sr = shiny.GetComponent<SpriteRenderer>();
                    if (sr == null) continue;
                    if (sr.color.r != colour.r || sr.color.g != colour.g || sr.color.b != colour.b)
                        sr.color = new Color(colour.r, colour.g, colour.b, sr.color.a);
                    if (logged.Add(scene + "|" + p.Name))
                        BorrowedLightMod.Instance.Log($"Rarity shine: {p.Name} in {scene} shines {best.Value} (#{ColorUtility.ToHtmlStringRGB(colour)})");
                }
            }
        }
    }
}

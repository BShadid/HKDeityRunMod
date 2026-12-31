using System.Collections.Generic;
using System.Linq;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.Locations;
using ItemChanger.Placements;
using ItemChanger.UIDefs;
using ItemChanger.Util;
using UnityEngine;

namespace BorrowedLight.Rewards
{
    /// <summary>
    /// Opening caches and resolving the choice.
    ///
    /// Each option becomes its own ItemChanger placement at a coordinate beside where the cache
    /// was opened. ItemChanger only spawns coordinate placements when a room loads, so this visit's
    /// pickups are spawned here directly; on later visits ItemChanger spawns whichever options are
    /// still unobtained. Taking one marks the others obtained, so they never come back, and the
    /// save file remembers the choice with no extra bookkeeping.
    /// </summary>
    internal static class Caches
    {
        private const string Prefix = "BorrowedLight_Choice_";
        private const float Spacing = 1.6f;
        private const int TerrainMask = 1 << 8;

        public static void Hook()
        {
            AbstractItem.AfterGiveGlobal += OnAfterGive;
            // 0.9.220: the take logged before it's given, so a stop between the two shows (0.9.219's freeze logged neither).
            AbstractItem.BeforeGiveGlobal += args =>
            {
                string name = args.Placement?.Name;
                if (name != null && name.StartsWith(Prefix))
                    BorrowedLightMod.Instance.Log($"Taking {args.Item?.name} from {CacheOf(name)} in {GameManager.instance?.sceneName}");
            };
            var go = new GameObject("BorrowedLight Offer Icons");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<OfferIcons>();
        }

        /// <summary>The cache an option's placement belongs to ("L3S" a shrine, "L3G" a guardian's offer), or null.</summary>
        internal static string CacheOf(string placementName)
        {
            if (placementName == null || !placementName.StartsWith(Prefix)) return null;
            int cut = placementName.LastIndexOf('_');
            return cut > Prefix.Length ? placementName.Substring(Prefix.Length, cut - Prefix.Length) : null;
        }

        public static void Open(CacheItem cache)
        {
            Vector3 hero = HeroController.instance.transform.position;
            string scene = GameManager.instance.sceneName;
            List<float> xs = SpreadAround(hero, cache.options.Count);

            // Charms the Knight came to own after the offer was drawn are swapped for others (0.9.226).
            List<string> swapped = CharmPool.SwapOwned(cache.options, new System.Random(unchecked(BorrowedLightMod.LS.RunSeed * 31 + Stable(cache.cacheId))));
            if (swapped.Count > 0)
            {
                BorrowedLightMod.Instance.Log($"Cache {cache.cacheId}: already owned, swapped: {string.Join(", ", swapped)}");
                // Wanderers and the well shrine keep clear of the guardian's offer as it now stands.
                if (cache.cacheId.EndsWith("G") && int.TryParse(cache.cacheId.Substring(1, cache.cacheId.Length - 2), out int loop))
                    BorrowedLightMod.LS.GuardianOfferByLoop[loop] = new List<string>(cache.options);
            }

            var placements = new List<AbstractPlacement>();
            var spots = new List<Vector2>();
            for (int i = 0; i < cache.options.Count; i++)
            {
                AbstractItem item = Finder.GetItem(cache.options[i]);
                if (item == null)
                {
                    BorrowedLightMod.Instance.LogError($"Cache {cache.cacheId}: unknown item {cache.options[i]}");
                    continue;
                }
                var location = new CoordinateLocation
                {
                    name = $"{Prefix}{cache.cacheId}_{i}",
                    sceneName = scene,
                    x = xs[i],
                    y = hero.y,
                    elevation = 0f,
                    flingType = FlingType.DirectDeposit,   // stay put: a fling could land in a pit
                };
                AbstractPlacement p = location.Wrap();
                // 0.10.3: Kingsoul is no ordinary charm item. ItemChanger hands it out in steps, the White Fragment
                // first, so an offer of Kingsoul gave half a charm that does nothing. Without the steps it's whole.
                if (item is ItemChanger.Items.WhiteFragmentItem) item.RemoveTags<ItemChanger.Tags.ItemChainTag>();
                // 0.10.2: the prompt names the charm by its preview name, so what it costs to wear and trades as goes there.
                int charm = item is ItemChanger.Items.WhiteFragmentItem ? 36 : Economy.CharmExchange.NumberOf(cache.options[i]);
                if (charm > 0 && item.UIDef is MsgUIDef shown && !(shown is SplitUIDef))
                    item.UIDef = new SplitUIDef { name = shown.name, shopDesc = shown.shopDesc, sprite = shown.sprite, preview = new OfferedCharmName { charm = charm, own = shown.name } };
                p.Add(item);
                // The free cost gives each option a Yes/No prompt naming it, so the player can look first.
                if (p is ISingleCostPlacement priced) priced.Cost = new ChoiceCost { cacheId = cache.cacheId };
                placements.Add(p);
                spots.Add(new Vector2(location.x, location.y));
            }

            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            if (cache.picks > 1) BorrowedLightMod.LS.CachePicks[cache.cacheId] = cache.picks;

            // Spawn this visit's pickups now; ItemChanger handles later visits.
            for (int i = 0; i < placements.Count; i++)
            {
                Cost cost = (placements[i] as ISingleCostPlacement)?.Cost;
                var info = new ContainerInfo(Container.Shiny, placements[i], placements[i].Items, FlingType.DirectDeposit, cost);
                GameObject shiny = ShinyUtility.MakeNewMultiItemShiny(info);
                shiny.transform.position = new Vector3(spots[i].x, spots[i].y, shiny.transform.position.z);
                shiny.SetActive(true);
            }

            BorrowedLightMod.Instance.Log($"Opened cache {cache.cacheId} in {scene}: {string.Join(", ", cache.options)}" +
                (cache.picks > 1 ? $" (take {cache.picks})" : ""));
        }

        /// <summary>0.10.16: an opened cache's choice undone (its descent was abandoned): every option lies where it was laid out, to choose from again.</summary>
        internal static void LayOutAgain(string cacheId)
        {
            string groupPrefix = $"{Prefix}{cacheId}_";
            foreach (AbstractPlacement p in Ref.Settings.GetPlacements().Where(p => p.Name.StartsWith(groupPrefix)))
            {
                foreach (AbstractItem item in p.Items) item.RefreshObtained();
                if (p is ISingleCostPlacement priced) priced.Cost = new ChoiceCost { cacheId = cacheId };   // the one taken had been agreed to: ask again
            }
        }

        private static int Stable(string s)
        {
            int h = 17;
            foreach (char c in s) h = unchecked(h * 31 + c);
            return h;
        }

        /// <summary>How many more options can be taken from this cache: its picks less those already taken.</summary>
        public static int PicksLeft(string cacheId)
        {
            int picks = BorrowedLightMod.LS != null && BorrowedLightMod.LS.CachePicks.TryGetValue(cacheId, out int n) ? n : 1;
            if (picks <= 1) return 1;
            string groupPrefix = $"{Prefix}{cacheId}_";
            int chosen = Ref.Settings.GetPlacements().Count(p => p.Name.StartsWith(groupPrefix) && p.Items.Count > 0 && p.Items.All(i => i.IsObtained()));
            return System.Math.Max(1, picks - chosen);
        }

        /// <summary>
        /// x positions for the options, spread around the Knight but never past a nearby wall or off
        /// the edge of the floor they stand on (0.4.4: an option opened near a ledge fell off it).
        /// When there isn't room for the usual spacing, the options squeeze closer together.
        /// </summary>
        private static List<float> SpreadAround(Vector3 hero, int count)
        {
            float leftRoom = Room(hero, Vector2.left, 0.6f);
            float rightRoom = Room(hero, Vector2.right, 0.6f);
            // 0.10.2: short of room, they may lie nearer the edge, so there's more between them.
            if (Spacing * (count - 1) > leftRoom + rightRoom)
            {
                leftRoom = Room(hero, Vector2.left, 0.25f);
                rightRoom = Room(hero, Vector2.right, 0.25f);
            }
            var xs = new List<float>();
            if (count <= 1) { xs.Add(hero.x); return xs; }

            float needed = Spacing * (count - 1);
            float spacing = Spacing;
            float start;
            if (needed <= leftRoom + rightRoom)
                start = Mathf.Clamp(-needed / 2f, -leftRoom, rightRoom - needed);
            else
            {
                spacing = (leftRoom + rightRoom) / (count - 1);
                start = -leftRoom;
            }
            for (int i = 0; i < count; i++) xs.Add(hero.x + start + i * spacing);
            return xs;
        }

        /// <summary>How far the floor runs from the Knight in one direction, short of a wall and of a drop.</summary>
        private static float Room(Vector3 from, Vector2 direction, float margin)
        {
            RaycastHit2D wall = Physics2D.Raycast(from, direction, 10f, TerrainMask);
            float limit = wall.collider != null ? Mathf.Max(0f, wall.distance - 0.8f) : 10f;

            RaycastHit2D under = Physics2D.Raycast(from, Vector2.down, 4f, TerrainMask);
            if (under.collider == null) return limit;   // in the air: walls are all we can go by
            float floorY = under.point.y;
            const float step = 0.25f;
            for (float d = step; d <= limit; d += step)
            {
                Vector2 probe = new Vector2(from.x + direction.x * d, from.y);
                RaycastHit2D down = Physics2D.Raycast(probe, Vector2.down, from.y - floorY + 1.5f, TerrainMask);
                if (down.collider == null || down.point.y < floorY - 1f)
                    return Mathf.Max(0f, d - step - margin);   // the edge, less a margin
            }
            return limit;
        }

        /// <summary>
        /// When an option is taken, the cache's other options dissolve. A cache that lets more than
        /// one be taken (the Excess's charm offers) waits until that many are: options only ever
        /// become obtained by being taken until then, so counting them counts the picks.
        /// </summary>
        private static void OnAfterGive(ReadOnlyGiveEventArgs args)
        {
            string taken = args.Placement?.Name;
            if (taken == null || !taken.StartsWith(Prefix)) return;

            string groupPrefix = taken.Substring(0, taken.LastIndexOf('_') + 1);   // BorrowedLight_Choice_<id>_
            string cacheId = groupPrefix.TrimEnd('_').Substring(Prefix.Length);
            List<AbstractPlacement> group = Ref.Settings.GetPlacements().Where(p => p.Name.StartsWith(groupPrefix)).ToList();
            int picks = BorrowedLightMod.LS != null && BorrowedLightMod.LS.CachePicks.TryGetValue(cacheId, out int n) ? n : 1;
            int chosen = group.Count(p => p.Items.Count > 0 && p.Items.All(i => i.IsObtained()));
            if (chosen < picks && chosen < group.Count)
            {
                BorrowedLightMod.Instance.Log($"Chose {args.Item?.name} from {cacheId} ({chosen} of {picks}; the rest stay)");
                return;
            }
            foreach (AbstractPlacement other in group)
            {
                if (other.Name == taken) continue;
                if (other.Items.All(i => i.IsObtained())) continue;   // an earlier pick: already taken
                foreach (AbstractItem item in other.Items)
                {
                    if (!item.IsObtained()) item.SetObtained();
                    GameObject shiny = GameObject.Find(ShinyUtility.GetShinyName(other, item));
                    if (shiny != null) Object.Destroy(shiny);
                }
                // Shinies made with a cost are named by placement alone.
                GameObject priced = GameObject.Find(ShinyUtility.GetShinyPrefix(other));
                if (priced != null) Object.Destroy(priced);
            }
            BorrowedLightMod.Instance.Log($"Chose {args.Item?.name} from {cacheId}" + (picks > 1 ? $" ({chosen} of {picks}; the rest fade)" : ""));
        }
    }

    /// <summary>
    /// A charm on offer, as its prompt names it (0.10.2): its name, then its notches under the blessing and its trade value
    /// (Hub/CharmWorth.cs). Saved by ItemChanger, so public fields and a parameterless constructor.
    /// </summary>
    public class OfferedCharmName : IString
    {
        public int charm;
        public IString own;   // the item's own name (0.10.3; null in offers opened before)

        [Newtonsoft.Json.JsonIgnore]
        public string Value
        {
            get
            {
                // Without ItemChanger's " [3]" after it: the line below says the same.
                string name = System.Text.RegularExpressions.Regex.Replace(own?.Value ?? Economy.CharmExchange.Name(charm), @"\s*\[\d+\]$", ""), worth = Hub.CharmWorth.Line(charm);
                return worth == null ? name : $"{name}\n{worth}";
            }
        }

        public IString Clone() => new OfferedCharmName { charm = charm, own = own?.Clone() };
    }

    /// <summary>
    /// Over each pickup of a charm offering (a charm shrine or a guardian's offer), the charm it holds
    /// hangs in the air, bobbing, as the exchange's charm does in Divine's tent (0.9.106): the choice
    /// can be seen before going up to each one. It goes with its pickup: taken, or faded with the rest.
    /// </summary>
    internal sealed class OfferIcons : MonoBehaviour
    {
        private const float Size = 0.8f, Above = 1.5f;
        private float next;

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.3f;
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || GameManager.instance == null || HeroController.instance == null) return;
            string scene = GameManager.instance.sceneName;
            IEnumerable<AbstractPlacement> placements;
            try { placements = Ref.Settings?.GetPlacements(); } catch { return; }
            if (placements == null) return;
            foreach (AbstractPlacement p in placements)
            {
                string cache = Caches.CacheOf(p.Name);
                // Charm offerings only: shrines, guardians' offers, and (0.9.221) wanderers' finds, Quirrel's and the rest.
                if (cache == null || !(cache.EndsWith("S") || cache.EndsWith("G") || cache.StartsWith("W"))) continue;
                if (!(p is IPrimaryLocationPlacement lp) || lp.Location?.sceneName != scene) continue;
                foreach (AbstractItem item in p.Items)
                {
                    if (item.IsObtained()) continue;
                    GameObject shiny = GameObject.Find(ShinyUtility.GetShinyName(p, item)) ?? GameObject.Find(ShinyUtility.GetShinyPrefix(p));
                    if (shiny == null || shiny.GetComponent<HasIcon>() != null) continue;
                    shiny.AddComponent<HasIcon>();
                    Sprite sprite = SpriteOf(item);
                    if (sprite == null) continue;
                    var go = new GameObject($"BorrowedLight Offer Icon ({item.name})");
                    var f = go.AddComponent<FloatOver>();
                    f.Target = shiny.transform;
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    float w = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
                    if (w > 0f) go.transform.localScale = Vector3.one * (Size / w);
                    sr.color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        /// <summary>A charm's own icon (as the charm screen shows it); anything else, its pickup picture.</summary>
        private static Sprite SpriteOf(AbstractItem item)
        {
            try
            {
                if (item is ItemChanger.Items.CharmItem ci) return Economy.CharmExchange.Icon(ci.charmNum);
                return (item.UIDef as ItemChanger.UIDefs.MsgUIDef)?.sprite?.Value;
            }
            catch { return null; }
        }

        private sealed class HasIcon : MonoBehaviour { }

        /// <summary>Hangs over its pickup, bobbing gently; fades in, and goes when the pickup does.</summary>
        private sealed class FloatOver : MonoBehaviour
        {
            public Transform Target;
            private SpriteRenderer sr;
            private float t, phase;

            private void Start()
            {
                sr = GetComponent<SpriteRenderer>();
                phase = Random.value * Mathf.PI * 2f;
            }

            private void Update()
            {
                if (Target == null || !Target.gameObject.activeInHierarchy) { Destroy(gameObject); return; }
                t += Time.deltaTime;
                Vector3 at = Target.position;
                transform.position = new Vector3(at.x, at.y + Above + 0.12f * Mathf.Sin(Time.time * 1.7f + phase), at.z - 0.01f);
                if (sr != null) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.5f));
            }
        }
    }
}

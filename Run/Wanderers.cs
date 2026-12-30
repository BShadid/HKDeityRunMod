using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Rewards;
using ItemChanger;
using ItemChanger.Locations;
using ItemChanger.Placements;
using ItemChanger.UIDefs;
using ItemChanger.Util;
using UnityEngine;
using Random = System.Random;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The base game's wanderers, met where the game itself puts them (0.9.44): Quirrel, the Eternal
    /// Emilitia, Zote, Cloth, Tiso, and (0.9.45) Myla while she's still friendly. When one turns up in a loop room and the Knight talks to
    /// them, once their own conversation is over they add a few words and a gift for the road.
    /// Each spot gives once per run (Quirrel's several spots each give); a gift left lying
    /// there stays until it's taken.
    ///
    ///   Quirrel: two charms he found on his travels, take one (from the loop's charm pool).
    ///   Tiso: a mask shard. Cloth: a vessel fragment.
    ///   Zote: a small pouch of Geo and one of his own precepts (from the game's text, 0.9.45).
    ///   Emilitia: a lot of Geo to make the Knight leave. Myla: a Pale Ore she dug up (0.9.45).
    ///   The Fluke Hermit (0.9.204): an offering. A charm a tier above the loop's lies at the
    ///   Knight's feet, once a quarter of the Geo they carry is taken (0.9.222: taken as the talk ends,
    ///   no longer a price on the pickup; WandererFlukeShare),
    ///   asked with the game's own Yes/No; left unpaid, it waits there at that price.
    ///
    /// Not in Dirtmouth or the market (Zote and Tiso turn up in Dirtmouth on their own; that's home,
    /// not the wild). They're found by name among the room's talkable figures (those with an
    /// "npc_control" state machine); the talk is seen by that machine starting a conversation and
    /// the Knight getting control back afterwards. Every talkable figure in a loop room is logged
    /// once a session, so a wanderer under an unexpected name shows up in the log.
    /// </summary>
    internal static class Wanderers
    {
        private sealed class Wanderer
        {
            public string Id, Name;
            public string[] Hints;   // lower case, any part of the object's name or a parent's
        }

        private static readonly Wanderer[] All =
        {
            new Wanderer { Id = "Quirrel", Name = "Quirrel", Hints = new[] { "quirrel" } },
            new Wanderer { Id = "Emilitia", Name = "Emilitia", Hints = new[] { "emilitia" } },
            new Wanderer { Id = "Zote", Name = "Zote", Hints = new[] { "zote" } },
            new Wanderer { Id = "Cloth", Name = "Cloth", Hints = new[] { "cloth" } },
            new Wanderer { Id = "Tiso", Name = "Tiso", Hints = new[] { "tiso" } },
            // Friendly Myla only: once she's infected she's an enemy, with no conversation to have.
            // Her friendly self is named "Miner" (Crossroads_45, 0.9.94's log), not for her.
            new Wanderer { Id = "Myla", Name = "Myla", Hints = new[] { "myla", "miner" } },
            // 0.9.204: the Fluke Hermit (Room_GG_Shortcut), who keeps the Mother's shrine.
            new Wanderer { Id = "FlukeHermit", Name = "the Fluke Hermit", Hints = new[] { "fluke hermit" } },
        };

        private static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
        {
            ["Quirrel"] = "Ah, before you go. The road has a way of leaving trinkets in my pockets, and I've more than I can wear.<page>Here, take whichever suits you. A traveller ought to share what the road gives.",
            ["Tiso"] = "Here. Take this. A warrior of my calibre hardly needs a spare.<page>...Don't go telling anyone I gave it away.",
            ["Cloth"] = "You're going on, aren't you? Brave little thing.<br>Here, this'll keep your spirit up.<page>I'll be right behind you! ...Probably.",
            ["Zote"] = "You stand before Zote the Mighty, and Zote is feeling generous. Take this, and do not squander it.",
            ["Myla"] = "Oh! Hello, little friend! I've been digging all day, and look what turned up!<page>It's far too pretty for a miner like me. Take it! Maybe someone up top can make something nice out of it.",
            ["Emilitia"] = "Oh. You're still here. How very tiresome.<page>Take this, and go somewhere else, little thing. Somewhere far from me.",
            ["FlukeHermit"] = "Shh... The Mother is never sated.<page>Leave an offering for her. A quarter of what you carry.<br>She gives back to those who feed her.",
        };

        // Zote's own precepts, read from the game's text (0.9.45): whatever its language files hold
        // under keys naming a precept, in the language the game is set to.
        private static List<string> precepts;

        private static List<string> Precepts()
        {
            if (precepts != null) return precepts;
            precepts = new List<string>();
            var keys = new List<string>();
            try
            {
                // The loaded text, sheet by sheet: a static dictionary of sheets of key -> text.
                foreach (System.Reflection.FieldInfo f in typeof(global::Language.Language).GetFields(
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
                {
                    if (!(f.GetValue(null) is Dictionary<string, Dictionary<string, string>> sheets)) continue;
                    foreach (KeyValuePair<string, Dictionary<string, string>> sheet in sheets)
                        foreach (KeyValuePair<string, string> entry in sheet.Value)
                            if (entry.Key.ToUpperInvariant().Contains("PRECEPT") && !string.IsNullOrEmpty(entry.Value))
                            {
                                keys.Add($"{sheet.Key}/{entry.Key}");
                                precepts.Add(entry.Value);
                            }
                    if (precepts.Count > 0) break;
                }
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Wanderers: couldn't read the game's text for Zote's precepts: {e.Message}"); }
            if (precepts.Count == 0)
            {
                // Or by asking for likely keys one by one; a missing key comes back marked "#!#".
                foreach (string sheet in new[] { "Zote", "Dialogue", "Minor NPC" })
                    foreach (string form in new[] { "PRECEPT_{0}", "ZOTE_PRECEPT_{0}", "PRECEPT{0}" })
                        for (int n = 1; n <= 57; n++)
                        {
                            string key = string.Format(form, n);
                            string text = global::Language.Language.Get(key, sheet);
                            if (string.IsNullOrEmpty(text) || text.Contains("#!#")) { if (n == 1) break; continue; }
                            keys.Add($"{sheet}/{key}");
                            precepts.Add(text);
                        }
            }
            BorrowedLightMod.Instance.Log(precepts.Count > 0
                ? $"Wanderers: Zote's precepts found in the game's text: {precepts.Count} ({string.Join(", ", keys.Take(4))}{(keys.Count > 4 ? ", ..." : "")})"
                : "Wanderers: no precepts found in the game's text; Zote gives his gift without one");
            return precepts;
        }

        private static readonly HashSet<string> loggedRooms = new HashSet<string>();
        private static Coroutine scanning;

        public static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (_, to) =>
            {
                if (scanning != null && GameManager.instance != null) GameManager.instance.StopCoroutine(scanning);
                scanning = null;
                if (!BorrowedLightMod.GS.WandererGifts || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;
                if (GameManager.instance != null) scanning = GameManager.instance.StartCoroutine(Scan(to.name));
            };
        }

        /// <summary>
        /// Tiso by Dirtmouth's well (0.9.182): in the base game he waits there, once the cloak is had, until
        /// he's listened to, then moves on. A run could leave him standing there loop after loop, so once a
        /// loop begins after he's come to town, he's taken as listened to and moves on.
        /// </summary>
        internal static void OnLoopStart()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !pd.GetBool(nameof(PlayerData.hasDash))) return;
            var fields = typeof(PlayerData).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(f => f.FieldType == typeof(bool) && f.Name.ToLowerInvariant().Contains("tiso")).ToList();
            System.Reflection.FieldInfo town = fields.FirstOrDefault(f => f.Name.ToLowerInvariant().Contains("town"));
            if (town == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Wanderers: no town flag for Tiso; his flags: {string.Join(", ", fields.Select(f => $"{f.Name}={f.GetValue(pd)}").ToArray())}");
                return;
            }
            if ((bool)town.GetValue(pd)) return;
            town.SetValue(pd, true);
            BorrowedLightMod.Instance.Log($"Wanderers: Tiso moves on from Dirtmouth ({town.Name} set; his flags: {string.Join(", ", fields.Select(f => $"{f.Name}={f.GetValue(pd)}").ToArray())})");
        }

        private static bool InTheWild(string scene) =>
            BorrowedLightMod.LoopIsRunning() && scene != "Town" && !Hub.Market.Scenes.Contains(scene);

        /// <summary>
        /// Looks over the room's talkable figures every second while the Knight is in it: some only
        /// appear a moment after the room loads, once their own checks have run.
        /// </summary>
        private static IEnumerator Scan(string scene)
        {
            yield return new WaitForSeconds(0.5f);
            var seen = new HashSet<int>();
            var others = new List<string>();
            float logAt = Time.time + 3f;
            while (GameManager.instance != null && GameManager.instance.sceneName == scene)
            {
                if (InTheWild(scene))
                {
                    foreach (PlayMakerFSM fsm in Object.FindObjectsOfType<PlayMakerFSM>())
                    {
                        if (fsm.FsmName != "npc_control" || !seen.Add(fsm.GetInstanceID())) continue;
                        if (fsm.gameObject.scene.name == "DontDestroyOnLoad") continue;
                        Wanderer w = Match(fsm.transform);
                        string path = PathOf(fsm.transform);
                        if (w == null) { others.Add(path); continue; }
                        if (fsm.GetComponent<WandererWatch>() == null)
                        {
                            var watch = fsm.gameObject.AddComponent<WandererWatch>();
                            watch.Id = w.Id;
                            watch.Control = fsm;
                        }
                        bool given = BorrowedLightMod.LS.WandererGifts.Contains(Key(w.Id, scene));
                        BorrowedLightMod.Instance.Log($"Wanderers: {w.Name} is here in {scene} ({path}, its talk in \"{fsm.ActiveStateName}\")" +
                            (given ? "; their gift here was already given this run" : "; talk to them for a gift"));
                    }
                }
                if (logAt > 0f && Time.time >= logAt)
                {
                    logAt = 0f;
                    if (others.Count > 0 && loggedRooms.Add(scene))
                        BorrowedLightMod.Instance.Log($"Wanderers: other talkable figures in {scene}: {string.Join("; ", others)}");
                }
                yield return new WaitForSeconds(1f);
            }
        }

        private static Wanderer Match(Transform t)
        {
            for (int depth = 0; t != null && depth < 4; depth++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                Wanderer w = All.FirstOrDefault(x => x.Hints.Any(h => n.Contains(h)));
                if (w != null) return w;
            }
            return null;
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";

        private static string Key(string id, string scene) => $"{id}@{scene}";

        /// <summary>A wanderer's own conversation has just ended.</summary>
        internal static void Talked(string id, GameObject figure)
        {
            string scene = GameManager.instance?.sceneName;
            if (scene == null || !InTheWild(scene)) return;
            string key = Key(id, scene);
            if (!BorrowedLightMod.LS.WandererGifts.Add(key))
            {
                BorrowedLightMod.Instance.Log($"Wanderers: talked to {id} in {scene} again; their gift here was already given");
                return;
            }
            string line = Lines[id];
            if (id == "Zote")
            {
                var rng = new Random(unchecked(BorrowedLightMod.LS.RunSeed * 131 + BorrowedLightMod.LS.WandererGifts.Count * 7));
                List<string> all = Precepts();
                if (all.Count > 0) line += "<page>And heed this, one of my precepts:<br>" + all[rng.Next(all.Count)];
            }
            BorrowedLightMod.Instance.Log($"Wanderers: {id} gives the Knight a gift in {scene}");
            Hub.Talk.Say(line, TextType.LeftLore, figure != null ? figure.transform.position : (Vector3?)null, () => Give(id, scene));
        }

        private static void Give(string id, string scene)
        {
            if (HeroController.instance == null || GameManager.instance.sceneName != scene) return;
            int loop = BorrowedLightMod.LS.LoopsCompleted + 1;
            GlobalSettings gs = BorrowedLightMod.GS;
            switch (id)
            {
                case "Quirrel":
                    {
                        var rng = new Random(unchecked(BorrowedLightMod.LS.RunSeed * 977 + scene.GetHashCode()));
                        var exclude = new HashSet<string>(BorrowedLightMod.LS.GuardianOfferByLoop.TryGetValue(loop, out List<string> g) ? g : new List<string>());
                        List<string> charms = CharmPool.Draw(loop, false, Mathf.Max(1, gs.WandererQuirrelCharms), rng, exclude);
                        if (charms.Count == 0)
                        {
                            // Every charm on offer is owned: Geo instead.
                            Drop(id, scene, GeoGift(gs.WandererZoteGeo + gs.WandererZoteGeoPerLoop * loop));
                            break;
                        }
                        string cacheId = "W" + new string((id + scene).Where(char.IsLetterOrDigit).ToArray());
                        Caches.Open(CacheItem.Make(cacheId, "Quirrel's Finds", charms));
                        BorrowedLightMod.Instance.Log($"Wanderers: Quirrel's finds: {string.Join(", ", charms)}");
                        break;
                    }
                case "Tiso": Drop(id, scene, Finder.GetItem("Mask_Shard")); break;
                case "Cloth": Drop(id, scene, Finder.GetItem("Vessel_Fragment")); break;
                case "Myla": Drop(id, scene, Finder.GetItem("Pale_Ore")); break;
                case "Zote": Drop(id, scene, GeoGift(gs.WandererZoteGeo + gs.WandererZoteGeoPerLoop * loop)); break;
                case "Emilitia": Drop(id, scene, GeoGift(gs.WandererEmilitiaGeo + gs.WandererEmilitiaGeoPerLoop * loop)); break;
                case "FlukeHermit":
                    {
                        // A guardian's draw: the tier above the loop's, that tier guaranteed when there's one left.
                        var rng = new Random(unchecked(BorrowedLightMod.LS.RunSeed * 389 + loop * 61));
                        var exclude = new HashSet<string>(BorrowedLightMod.LS.GuardianOfferByLoop.TryGetValue(loop, out List<string> g) ? g : new List<string>());
                        List<string> charms = CharmPool.Draw(loop, true, 1, rng, exclude);
                        if (charms.Count == 0)
                        {
                            BorrowedLightMod.Instance.Log("Wanderers: the Fluke Hermit has nothing the Knight doesn't already own");
                            Hub.Talk.Say("...The Mother has nothing for you. Not yet.", TextType.LeftLore);
                            break;
                        }
                        int geo = PlayerData.instance != null ? PlayerData.instance.geo : 0;
                        int price = geo <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(geo * Mathf.Clamp01(gs.WandererFlukeShare)));
                        // 0.9.222: the offering is taken as the talk ends, then the charm is put down (free).
                        if (price > 0 && HeroController.instance != null) HeroController.instance.TakeGeo(price);
                        Drop(id, scene, Finder.GetItem(charms[0]));
                        BorrowedLightMod.Instance.Log($"Wanderers: the Fluke Hermit took {price} Geo (a quarter of {geo}), then put down {charms[0]}");
                        break;
                    }
            }
        }

        private static AbstractItem GeoGift(int amount) => new GiftGeo
        {
            name = $"{amount}_Geo",
            amount = amount,
            UIDef = new MsgUIDef
            {
                name = new BoxedString($"{amount} Geo"),
                shopDesc = new BoxedString("A gift for the road."),
                sprite = new ItemChangerSprite("ShopIcons.Geo"),
            },
        };

        /// <summary>
        /// The gift lies at the Knight's feet, an ItemChanger pickup of its own, so if it's left
        /// behind it's still there next time the room is visited.
        /// </summary>
        /// <param name="awayFrom">0.9.222: put down a little past the Knight, on the side away from
        /// this figure (Cornifer's letter, so its prompt doesn't sit on his "Listen"), when there's
        /// floor and no wall there.</param>
        internal static void Drop(string id, string scene, AbstractItem item, Cost cost = null, GameObject awayFrom = null)
        {
            if (item == null) { BorrowedLightMod.Instance.LogError($"Wanderers: {id}'s gift isn't a known item"); return; }
            Vector3 hero = HeroController.instance.transform.position;
            if (awayFrom != null)
            {
                float side = hero.x >= awayFrom.transform.position.x ? 1f : -1f;
                float apart = BorrowedLightMod.GS.LetterDropApart;
                Vector2 from = new Vector2(hero.x, hero.y + 0.5f);
                bool wall = Physics2D.Raycast(from, Vector2.right * side, apart + 0.5f, 1 << 8).collider != null;
                float? floor = wall ? null : Hub.FigureBuilder.FloorBelow(new Vector2(hero.x + side * apart, hero.y + 0.5f), 2f);
                if (floor.HasValue) hero = new Vector3(hero.x + side * apart, Mathf.Max(hero.y, floor.Value + 0.5f), hero.z);
            }
            var location = new CoordinateLocation
            {
                name = $"BorrowedLight_Gift_{id}_{scene}",
                sceneName = scene,
                x = hero.x,
                y = hero.y,
                elevation = 0f,
                flingType = FlingType.DirectDeposit,
            };
            AbstractPlacement p = location.Wrap();
            p.Add(item);
            // A price (the Fluke Hermit's offering, 0.9.204): the pickup asks Yes/No before it gives.
            if (cost != null && p is ISingleCostPlacement priced) priced.Cost = cost;
            ItemChangerMod.AddPlacements(new List<AbstractPlacement> { p }, PlacementConflictResolution.Replace);
            var info = new ContainerInfo(Container.Shiny, p, p.Items, FlingType.DirectDeposit, cost);
            GameObject shiny = ShinyUtility.MakeNewMultiItemShiny(info);
            shiny.transform.position = new Vector3(hero.x, hero.y, shiny.transform.position.z);
            shiny.SetActive(true);
            BorrowedLightMod.Instance.Log($"Wanderers: {id}'s gift ({item.name}) lies at ({hero.x:0.0}, {hero.y:0.0}) in {scene}{(awayFrom != null ? $", away from {awayFrom.name}" : "")}");
        }
    }

    /// <summary>
    /// Geo as a pickup (0.9.45: ItemChanger has no geo item of this name to build on): taking it adds
    /// the amount to the Knight's Geo, with the usual pickup message. Saved by ItemChanger with its
    /// placement, so public fields and a parameterless constructor.
    /// </summary>
    public class GiftGeo : AbstractItem
    {
        public int amount;

        public override void GiveImmediate(GiveInfo info)
        {
            if (HeroController.instance != null) HeroController.instance.AddGeo(amount);
            else PlayerData.instance.AddGeo(amount);
        }
    }

    /// <summary>Watches one wanderer's "npc_control" for a conversation starting, then ending.</summary>
    internal sealed class WandererWatch : MonoBehaviour
    {
        internal string Id;
        internal PlayMakerFSM Control;
        private bool talking;
        private float calm;

        private static bool Talking(string s) =>
            s == "Convo Start" || s == "Take Control" || s.StartsWith("Move Hero") || s.StartsWith("Turn Hero");

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (Control == null || hero == null) return;
            string s = Control.ActiveStateName ?? "";
            if (!talking)
            {
                if (Talking(s)) { talking = true; calm = 0f; }
                return;
            }
            // Over once the Knight has had control back for a moment, away from the talking states.
            bool quiet = hero.acceptingInput && !Talking(s) && !hero.cState.transitioning;
            calm = quiet ? calm + Time.deltaTime : 0f;
            if (calm < 0.4f) return;
            talking = false;
            Wanderers.Talked(Id, gameObject);
        }
    }
}

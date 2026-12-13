using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Generation;
using ItemChanger;
using ItemChanger.Internal;
using ItemChanger.Locations.SpecialLocations;
using ItemChanger.Placements;
using ItemChanger.UIDefs;
using UnityEngine;

namespace DeityRun.Hub
{
    /// <summary>
    /// Cornifer's letters. Met in a loop, Cornifer sells a letter instead of his map. It carries news
    /// of the next loop (who's lost, and where), written in the secret Lover's Language only he and
    /// Iselda know. Back in Dirtmouth, Iselda reads it out when you walk up to her in her shop.
    ///
    /// One letter is read per loop: extra letters wait for the next visit between loops. To make the
    /// news true, the next loop is generated when she reads it and kept for when you drop down the well
    /// (DeityRunMod.PeekNextLoop).
    /// </summary>
    internal static class Letters
    {
        public const int Price = 60;
        private const string IseldaRoom = "Room_mapper";

        public static void Hook() { }

        /// <summary>ItemChanger's placements, by name (reached by reflection: its internal settings).</summary>
        private static System.Collections.IDictionary Placements()
        {
            try
            {
                System.Type refType = typeof(ItemChangerMod).Assembly.GetType("ItemChanger.Internal.Ref");
                const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                object settings = refType?.GetProperty("Settings", any)?.GetValue(null, null) ?? refType?.GetField("Settings", any)?.GetValue(null);
                if (settings == null) return null;
                System.Type st = settings.GetType();
                return (st.GetField("Placements", any)?.GetValue(settings) ?? st.GetProperty("Placements", any)?.GetValue(settings, null)) as System.Collections.IDictionary;
            }
            catch (System.Exception) { return null; }
        }

        internal static string PlacementOf(AbstractItem item)
        {
            var all = Placements();
            if (all == null) return null;
            foreach (System.Collections.DictionaryEntry kv in all)
                if (kv.Value is AbstractPlacement p && p.Items.Contains(item)) return kv.Key as string;
            return null;
        }

        /// <summary>
        /// A loop abandoned (0.9.193): its letters are unbought. They come off the unread count, and their
        /// placements' letters are marked as not obtained (ItemChanger's RefreshObtained), so Cornifer
        /// sells them again when the loop is replayed. The Geo spent comes back with the loop's Geo.
        /// </summary>
        public static void UndoLoop(LocalSettings ls)
        {
            if (ls == null || ls.LettersThisLoop.Count == 0) return;
            int bought = ls.LettersThisLoop.Count;
            ls.UnreadLetters = Mathf.Max(0, ls.UnreadLetters - bought);
            var all = Placements();
            var undone = new List<string>();
            foreach (string name in ls.LettersThisLoop)
            {
                if (all == null || !all.Contains(name) || !(all[name] is AbstractPlacement p)) continue;
                foreach (AbstractItem item in p.Items)
                {
                    if (!(item is LetterItem)) continue;
                    var refresh = item.GetType().GetMethod("RefreshObtained", System.Type.EmptyTypes);
                    if (refresh != null) { refresh.Invoke(item, null); undone.Add(name); }
                }
            }
            DeityRunMod.Instance.Log($"Letters: the abandoned loop's {bought} letter{(bought == 1 ? "" : "s")} taken back; for sale again: {(undone.Count > 0 ? string.Join(", ", undone.ToArray()) : "none (couldn't refresh them)")}");
            ls.LettersThisLoop.Clear();
        }

        /// <summary>New run: every one of Cornifer's spots sells a letter instead of a map.</summary>
        public static void Apply()
        {
            var placements = new List<AbstractPlacement>();
            foreach (var kv in Finder.GetFullLocationList().Where(kv => kv.Value is CorniferLocation))
            {
                AbstractPlacement p = kv.Value.Wrap();
                p.Add(LetterItem.Make());
                if (p is ISingleCostPlacement priced) priced.Cost = Cost.NewGeoCost(Price);
                placements.Add(p);
            }
            ItemChangerMod.AddPlacements(placements, PlacementConflictResolution.Replace);
            DeityRunMod.Instance.Log($"Cornifer sells letters ({Price} Geo) at {placements.Count} spots");
        }

        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (scene != IseldaRoom || ls == null || !ls.IsDeityRun || ls.LoopActive) return;
            GameManager.instance.StartCoroutine(QuietShop());
            if (ls.UnreadLetters <= 0 || ls.TranslatedForLoop == ls.LoopsCompleted + 1) return;
            if (ls.LoopsCompleted + 1 > LoopPlans.RunLoops && !Run.Finale.Beaten) return;
            GameManager.instance.StartCoroutine(WaitForIselda());
        }

        private static GameObject FindIselda() =>
            Object.FindObjectsOfType<PlayMakerFSM>()
                .Where(f => f.gameObject.scene.name == IseldaRoom && (f.FsmName == "npc_control" || f.FsmName == "Conversation Control"))
                .Select(f => f.gameObject)
                .OrderByDescending(g => g.name.Contains("Iselda"))
                .FirstOrDefault();

        /// <summary>
        /// In a Deity Run Iselda doesn't sell maps: talking to her (Up) repeats the last news she
        /// read, or says what she'd need, in place of her shop conversation.
        /// </summary>
        private static IEnumerator QuietShop()
        {
            yield return new WaitForSeconds(0.3f);
            GameObject iselda = FindIselda();
            if (iselda == null) { DeityRunMod.Instance.LogWarn("Letters: couldn't find Iselda to close her shop"); yield break; }
            if (iselda.GetComponent<TalkWatcher>() != null) yield break;
            // A shopkeeper's "Shop" prompt and shop come from a separate object in the room, "Shop
            // Region", not from the keeper herself: emptying her Convo Start (0.6.6) left it working.
            // With it gone, talking to her goes through her own npc_control or, failing that, the
            // fallback, both of which say her letter lines.
            foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>())
            {
                if (f.gameObject.scene.name != IseldaRoom || f.FsmName != "Shop Region") continue;
                f.gameObject.SetActive(false);
                DeityRunMod.Instance.Log($"Letters: switched off Iselda's shop region ({f.gameObject.name})");
            }
            // Her npc_control's Convo Start is what starts her shop conversation. Switching the whole
            // machine off (0.6.5) didn't stop it, so its Convo Start is emptied and given our lines.
            foreach (PlayMakerFSM f in iselda.GetComponents<PlayMakerFSM>())
                DeityRunMod.Instance.Log($"Letters: Iselda's FSM \"{f.FsmName}\" ({(f.enabled ? "on" : "off")}) in state {f.ActiveStateName}");
            if (!iselda.GetComponents<PlayMakerFSM>().Any(f => f.FsmName == "npc_control"))
                foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>().Where(f => f.gameObject.scene.name == IseldaRoom && f.FsmName == "npc_control"))
                    DeityRunMod.Instance.LogWarn($"Letters: Iselda has no npc_control; one is on {f.gameObject.name}");
            Talk.Make(iselda, "Iselda", RepeatLine, null, once: false, replace: true);
            DeityRunMod.Instance.Log("Letters: Iselda's shop closed; she talks about Cornifer's letters instead");
        }

        private static string RepeatLine()
        {
            LocalSettings ls = DeityRunMod.LS;
            bool readThisVisit = ls.TranslatedForLoop == ls.LoopsCompleted + 1;
            if (readThisVisit && !string.IsNullOrEmpty(ls.LastLetterNews))
                return "Again? All right, one more time.<page>" + ls.LastLetterNews;
            if (ls.UnreadLetters > 0)
                return "Another of his letters? One at a time, dear. I'll read it to you after your next trip down.";
            return "No letters from Cornifer just now. If you find him down there, he'll sell you one.<br>" +
                   "Bring it to me and I'll tell you what it says. Nobody else can.";
        }

        private static IEnumerator WaitForIselda()
        {
            yield return new WaitForSeconds(0.5f);
            GameObject iselda = FindIselda();
            if (iselda == null) { DeityRunMod.Instance.LogWarn("Letters: couldn't find Iselda"); yield break; }
            DeityRunMod.Instance.Log($"Letters: Iselda is {iselda.name}; waiting for the Knight to come close");

            while (GameManager.instance.sceneName == IseldaRoom)
            {
                HeroController hero = HeroController.instance;
                if (hero != null && hero.CanInput() && hero.cState.onGround
                    && Mathf.Abs(hero.transform.position.x - iselda.transform.position.x) < 4f)
                {
                    Read(hero, iselda);
                    yield break;
                }
                yield return null;
            }
        }

        private static void Read(HeroController hero, GameObject iselda)
        {
            LocalSettings ls = DeityRunMod.LS;
            int loop = ls.LoopsCompleted + 1;
            string text;
            try { text = News(loop); }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogError($"Letters: couldn't work out the news: {e}");
                return;
            }
            ls.UnreadLetters--;
            ls.TranslatedForLoop = loop;

            Talk.Say(text, TextType.LeftLore, iselda.transform.position);
        }

        private static readonly string[] Ordinals =
            { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth",
              "eleventh", "twelfth", "thirteenth", "fourteenth", "fifteenth", "sixteenth", "seventeenth", "eighteenth" };

        private static string News(int loop)
        {
            const string opening = "Oh! Is that a letter from Cornifer? Give it here.<br>" +
                                   "He writes to me in a little language of our own, you know. Nobody else can read a word of it.";
            LoopLayout layout = DeityRunMod.Instance.PeekNextLoop();
            LocalSettings ls = DeityRunMod.LS;
            if (layout == null || !ls.RescueByLoop.TryGetValue(loop, out RescueSpot spot) || DirtmouthFigures.IsRescued(spot.Id))
            {
                ls.LettersNews = $"Descent {loop}: nobody lost";
                DeityRunMod.Instance.Log($"Letters: Iselda read the news for loop {loop}: nobody is lost");
                ls.LastLetterNews = "Mostly he goes on about the tunnels. Oh, and he says it's quiet down there this time.<br>" +
                                    "Nobody wandering about that he could see.";
                return opening + "<page>" + ls.LastLetterNews;
            }

            string who = NpcRoster.Get(spot.Id)?.Name ?? spot.Id;
            int room = layout.MainPath.FindIndex(l => l.Entry.StartsWith(spot.Scene + "[")) + 1;
            string area = Logic.RandoDataLoader.Load().MapAreaOfScene.TryGetValue(spot.Scene, out string a) ? a : null;
            string where = room > 0 && room <= Ordinals.Length ? $"the {Ordinals[room - 1]} room past the well" : "somewhere along the way";
            ls.LettersNews = $"Descent {loop}: {who}, {(area != null ? area + ", " : "")}room {room}";
            DeityRunMod.Instance.Log($"Letters: Iselda read the news for loop {loop}: {who} in {spot.Scene} (room {room}, {area})");
            ls.LastLetterNews = $"He says he spotted {who} wandering {(area != null ? "in " + area : "below")}, looking very lost.<br>" +
                                $"On your next trip down, that'll be {where}.";
            return opening + "<page>" + ls.LastLetterNews + "<page>Do bring them home, won't you? And if you see him, tell him I've his favourite ink in.";
        }
    }

    /// <summary>One of Cornifer's letters. Saved by ItemChanger, so public fields and a parameterless constructor.</summary>
    public class LetterItem : AbstractItem
    {
        public static LetterItem Make()
        {
            ISprite sprite = (Finder.GetItem(ItemNames.Crossroads_Map)?.UIDef as MsgUIDef)?.sprite
                             ?? new ItemChangerSprite("ShopIcons.Geo");
            return new LetterItem
            {
                name = "DeityRun_Cornifer_Letter",
                UIDef = new MsgUIDef
                {
                    name = new BoxedString("Cornifer's Letter"),
                    shopDesc = new BoxedString("News from below, in a hand only Iselda can read."),
                    sprite = sprite,
                },
            };
        }

        public override void GiveImmediate(GiveInfo info)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls == null) return;
            ls.UnreadLetters++;
            if (ls.LoopActive)
            {
                string where = Letters.PlacementOf(this);
                if (where != null) ls.LettersThisLoop.Add(where);
            }
        }
    }
}

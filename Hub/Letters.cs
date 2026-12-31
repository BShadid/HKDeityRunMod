using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using ItemChanger;
using ItemChanger.UIDefs;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Cornifer's letters. Met in a loop, Cornifer sells a letter instead of his map. It carries news
    /// of the next loop (who's lost, and where), written in the secret Lover's Language only he and
    /// Iselda know. Back in Dirtmouth, Iselda reads it out when you walk up to her in her shop.
    ///
    /// One letter is read per loop: extra letters wait for the next visit between loops. To make the
    /// news true, the next loop is generated when she reads it and kept for when you drop down the well
    /// (BorrowedLightMod.PeekNextLoop).
    ///
    /// 0.9.213: the news leads with the guardian at the bottom and a hint at how it fights, so charms
    /// can be set for it before the drop, and the letter carries Cornifer's map of that descent
    /// (CorniferMap: hold Quick Map in it). The lost figure's whereabouts follow.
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
            BorrowedLightMod.Instance.Log($"Letters: the abandoned loop's {bought} letter{(bought == 1 ? "" : "s")} taken back; for sale again: {(undone.Count > 0 ? string.Join(", ", undone.ToArray()) : "none (couldn't refresh them)")}");
            ls.LettersThisLoop.Clear();
        }

        /// <summary>
        /// New run. 0.9.217: Cornifer is no longer at the base game's spots: he's met every other descent
        /// on the way down (CorniferVisit), and his own spots' Cornifers are away.
        /// </summary>
        public static void Apply()
        {
            BorrowedLightMod.Instance.Log($"Cornifer is met every {BorrowedLightMod.GS.CorniferEvery} descents from the first; letters cost {string.Join(", ", BorrowedLightMod.GS.LetterPrices.Select(p => p.ToString()).ToArray())} Geo in turn");
        }

        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (scene != IseldaRoom || ls == null || !ls.IsBorrowedLight || ls.LoopActive) return;
            GameManager.instance.StartCoroutine(QuietShop());
            if (ls.PocketVisit) return;   // 0.9.242: mid-descent (a pocket bench visit), the letters wait for its end
            if (ls.UnreadLetters <= 0 || ls.TranslatedForLoop == ls.LoopsCompleted + 1) return;
            if (ls.LoopsCompleted + 1 > LoopPlans.RunLoops && !Run.Finale.Beaten) return;
            LayOutEarly(ls);
            GameManager.instance.StartCoroutine(WaitForIselda());
        }

        /// <summary>
        /// 0.10.2 (user: a hitch before the quill): the next descent, 0.3 s of work, was laid out as she began to
        /// read. It's done as her shop loads instead, under the dark. It must come out as the letter will tell it, so it's
        /// laid out as if the letter were read: the map's level, one higher, can add a secret way.
        /// </summary>
        private static void LayOutEarly(LocalSettings ls)
        {
            var took = System.Diagnostics.Stopwatch.StartNew();
            ls.MapTier++;
            try { BorrowedLightMod.Instance.PeekNextLoop(); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Letters: couldn't lay out the next descent early: {e.Message}"); }
            finally { ls.MapTier--; }
            FindQuill();
            BorrowedLightMod.Instance.Log($"Letters: the next descent laid out as the shop loaded ({took.ElapsedMilliseconds} ms), before the letter is read");
        }

        private static GameObject FindIselda() =>
            Object.FindObjectsOfType<PlayMakerFSM>()
                .Where(f => f.gameObject.scene.name == IseldaRoom && (f.FsmName == "npc_control" || f.FsmName == "Conversation Control"))
                .Select(f => f.gameObject)
                .OrderByDescending(g => g.name.Contains("Iselda"))
                .FirstOrDefault();

        /// <summary>
        /// In a Borrowed Light run Iselda doesn't sell maps: talking to her (Up) repeats the last news she
        /// read, or says what she'd need, in place of her shop conversation.
        /// </summary>
        private static IEnumerator QuietShop()
        {
            yield return new WaitForSeconds(0.3f);
            GameObject iselda = FindIselda();
            if (iselda == null) { BorrowedLightMod.Instance.LogWarn("Letters: couldn't find Iselda to close her shop"); yield break; }
            if (iselda.GetComponent<TalkWatcher>() != null) yield break;
            // A shopkeeper's "Shop" prompt and shop come from a separate object in the room, "Shop
            // Region", not from the keeper herself: emptying her Convo Start (0.6.6) left it working.
            // With it gone, talking to her goes through her own npc_control or, failing that, the
            // fallback, both of which say her letter lines.
            foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>())
            {
                if (f.gameObject.scene.name != IseldaRoom || f.FsmName != "Shop Region") continue;
                f.gameObject.SetActive(false);
                BorrowedLightMod.Instance.Log($"Letters: switched off Iselda's shop region ({f.gameObject.name})");
            }
            // Her npc_control's Convo Start is what starts her shop conversation. Switching the whole
            // machine off (0.6.5) didn't stop it, so its Convo Start is emptied and given our lines.
            foreach (PlayMakerFSM f in iselda.GetComponents<PlayMakerFSM>())
                BorrowedLightMod.Instance.Log($"Letters: Iselda's FSM \"{f.FsmName}\" ({(f.enabled ? "on" : "off")}) in state {f.ActiveStateName}");
            if (!iselda.GetComponents<PlayMakerFSM>().Any(f => f.FsmName == "npc_control"))
                foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>().Where(f => f.gameObject.scene.name == IseldaRoom && f.FsmName == "npc_control"))
                    BorrowedLightMod.Instance.LogWarn($"Letters: Iselda has no npc_control; one is on {f.gameObject.name}");
            Talk.Make(iselda, "Iselda", RepeatLine, null, once: false, replace: true, arrow: true);   // 0.9.229: her Listen arrow
            BorrowedLightMod.Instance.Log("Letters: Iselda's shop closed; she talks about Cornifer's letters instead");
        }

        private static string RepeatLine()
        {
            LocalSettings ls = BorrowedLightMod.LS;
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
            if (iselda == null) { BorrowedLightMod.Instance.LogWarn("Letters: couldn't find Iselda"); yield break; }
            BorrowedLightMod.Instance.Log($"Letters: Iselda is {iselda.name}; waiting for the Knight to come close");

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
            LocalSettings ls = BorrowedLightMod.LS;
            int loop = ls.LoopsCompleted + 1;
            string text;
            // 0.9.217: each letter read raises Cornifer's map a level, before the next descent is laid
            // out (level 5 adds a secret way to it).
            ls.MapTier++;
            try { text = News(loop); }
            catch (System.Exception e)
            {
                ls.MapTier--;
                BorrowedLightMod.Instance.LogError($"Letters: couldn't work out the news: {e}");
                return;
            }
            BorrowedLightMod.Instance.Log($"Letters: Cornifer's map is now level {ls.MapTier}");
            ls.UnreadLetters--;
            ls.TranslatedForLoop = loop;

            Talk.Say(text, TextType.LeftLore, iselda.transform.position);
            Quill();
        }

        /// <summary>
        /// The quill's scratch as Iselda reads and redraws (0.9.221): the game's own map-update sound
        /// (ui_map_update), as when a map is drawn on a bench.
        /// </summary>
        private static AudioClip quill;
        private static void FindQuill()
        {
            if (quill == null)
                quill = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == "ui_map_update");
        }

        private static void Quill()
        {
            FindQuill();
            if (quill == null) { BorrowedLightMod.Instance.LogWarn("Letters: no ui_map_update sound loaded for Iselda's quill"); return; }
            Sfx.Play(quill);
            BorrowedLightMod.Instance.Log("Letters: Iselda's quill scratches (ui_map_update)");
        }

        private static readonly string[] Ordinals =
            { "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth",
              "eleventh", "twelfth", "thirteenth", "fourteenth", "fifteenth", "sixteenth", "seventeenth", "eighteenth" };

        private static string News(int loop)
        {
            const string opening = "Oh! Is that a letter from Cornifer? Give it here.<br>" +
                                   "He writes to me in a little language of our own, you know. Nobody else can read a word of it.";
            LoopLayout layout = BorrowedLightMod.Instance.PeekNextLoop();
            LocalSettings ls = BorrowedLightMod.LS;

            // 0.9.213: first, what waits at the bottom; the guardian is fixed for the loop, so it stays
            // true even if the loop is laid out again (an ability bought in between).
            string guardian = Guardian(layout);
            string mapLine = MapLine(ls.MapTier);

            string lost;
            if (layout == null || !ls.RescueByLoop.TryGetValue(loop, out RescueSpot spot) || DirtmouthFigures.IsRescued(spot.Id))
            {
                ls.LettersNews = $"Descent {loop}: {GuardianName(layout)}; nobody lost";
                BorrowedLightMod.Instance.Log($"Letters: Iselda read the news for loop {loop}: {GuardianName(layout)}; nobody is lost");
                lost = "Nobody wandering about down there that he could see, he says.";
            }
            else
            {
                string who = NpcRoster.Get(spot.Id)?.Name ?? spot.Id;
                int room = layout.MainPath.FindIndex(l => l.Entry.StartsWith(spot.Scene + "[")) + 1;
                string area = Logic.RandoDataLoader.Load().MapAreaOfScene.TryGetValue(spot.Scene, out string a) ? a : null;
                string where = room > 0 && room <= Ordinals.Length ? $"the {Ordinals[room - 1]} room past the well" : "somewhere along the way";
                ls.LettersNews = $"Descent {loop}: {GuardianName(layout)}; {who}, {(area != null ? area + ", " : "")}room {room}";
                BorrowedLightMod.Instance.Log($"Letters: Iselda read the news for loop {loop}: {GuardianName(layout)}; {who} in {spot.Scene} (room {room}, {area})");
                lost = $"He spotted {who} wandering {(area != null ? "in " + area : "below")}, looking very lost. That'll be {where}. Do bring them home, won't you?";
            }
            ls.LastLetterNews = guardian + "<page>" + lost + "<br>" + mapLine;
            return opening + "<page>" + guardian + "<page>" + lost + "<page>" + mapLine + "<br>If you see him, tell him I've his favourite ink in.";
        }

        /// <summary>What this letter adds to Cornifer's map (0.9.217: the map's level is the letters read).</summary>
        private static string MapLine(int tier)
        {
            switch (tier)
            {
                case 1: return "And he's drawn you the way down! Hold your map up on the way and you'll see it.<br>He says he'll keep it up to date for every trip down.";
                case 2: return "He's marked the benches on your map now, so you'll know where to rest.";
                case 3: return "And look: he's marked where the lost ones are wandering.";
                case 4: return "He's put the lifeblood cocoons on it too. Lovely blue things, he says.";
                case 5: return "Oh! He's found a secret way in, and it's on your map. Every trip down will have one more.";
                default: return "He's tidied up your map again. He does fuss so.";
            }
        }

        private static string GuardianName(LoopLayout layout) => GuardianPool.Get(layout?.GuardianId)?.Name ?? "no guardian known";

        /// <summary>Cornifer's word on the guardian at the bottom: who, and a hint at how it fights.</summary>
        private static string Guardian(LoopLayout layout)
        {
            GuardianInfo g = GuardianPool.Get(layout?.GuardianId);
            if (layout == null || g == null) return "He couldn't see the bottom of it this time. Whatever's waiting, you'll meet it unannounced, I'm afraid.";
            if (layout.Dream) return $"He says the way ends in a dream, of all things: {g.Name}, as something remembers it. He wouldn't go near.";
            string hint = Hints.TryGetValue(g.Id, out string h) ? h : "He wouldn't say more than that. He'd not gone close.";
            return $"At the very bottom, he says, waits {g.Name}.<br>{hint}";
        }

        private static readonly Dictionary<string, string> Hints = new Dictionary<string, string>
        {
            { "False_Knight", "All noise and armour, swinging a great mace. Get behind it when it swings." },
            { "Hornet_1", "Quick, with a needle on a thread. Mind the needle when it comes back to her." },
            { "Gruz_Mother", "Asleep and full to bursting. Mind what comes out of her when she falls." },
            { "Brooding_Mawlek", "A hulking thing that spits acid high, to rain down. Keep moving." },
            { "Massive_Moss_Charger", "It burrows and bursts out at you. Jump when the ground shakes." },
            { "Mantis_Lords", "Three proud mantises: one at first, then two at once. Quick feet, he says, and patience." },
            { "Dung_Defender", "A jolly fellow who throws balls of... well. They bounce, and so does he, under the ground." },
            { "Crystal_Guardian", "A miner gone half to crystal, firing beams from where his eye was. Keep out of the line." },
            { "Flukemarm", "A great mother of flukes, hanging there, spewing her young. Thin them, or strike her fast." },
            { "Soul_Master", "A sorcerer who vanishes and hurls orbs of soul. When he dives, get out from under him." },
            { "Broken_Vessel", "A husk full of the infection, leaping and spitting orange. Keep to the sides when it bursts." },
            { "Nosk", "From far off it looks like a friend. It isn't. It leaps, and spits from the ceiling." },
            { "Hive_Knight", "The Hive's guardian, all lunges and needles, with the bees to help. Be ready when they come." },
            { "Watcher_Knights", "Six of them, rolling and leaping, though never more than two awake at once." },
            { "Traitor_Lord", "A mantis who turned on his own, fast and furious. His scythes cut low across the floor." },
            { "Hornet_2", "Her again, stronger, and she fills the room with spikes. Mind your footing." },
            { "Enraged_Guardian", "The crystal miner, awake and furious. His beams sweep the whole room now." },
            { "Collector", "A small, hungry thing that keeps others in jars, and throws them. It's very quick." },
        };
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
                name = "BorrowedLight_Cornifer_Letter",
                UIDef = new MsgUIDef
                {
                    name = new BoxedString("Cornifer's Letter"),
                    shopDesc = new BoxedString("News from below and a map of the way down, in a hand only Iselda can read."),
                    sprite = sprite,
                },
            };
        }

        public override void GiveImmediate(GiveInfo info)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null) return;
            ls.UnreadLetters++;
            // 0.9.222: the base game opens Iselda's shop once a map's bought from Cornifer; a letter
            // bought in the first descent left its door shut.
            if (PlayerData.instance != null && !PlayerData.instance.GetBool("openedMapperShop"))
            {
                PlayerData.instance.SetBool("openedMapperShop", true);
                BorrowedLightMod.Instance.Log("Letters: Iselda's shop opened (openedMapperShop), a letter in hand");
            }
            if (ls.LoopActive)
            {
                string where = Letters.PlacementOf(this);
                if (where != null) ls.LettersThisLoop.Add(where);
            }
        }
    }
}

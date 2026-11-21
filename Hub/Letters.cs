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
            if (ls.UnreadLetters <= 0 || ls.TranslatedForLoop == ls.LoopsCompleted + 1) return;
            if (ls.LoopsCompleted + 1 > LoopPlans.RunLoops) return;
            GameManager.instance.StartCoroutine(WaitForIselda());
        }

        private static IEnumerator WaitForIselda()
        {
            yield return new WaitForSeconds(0.5f);
            GameObject iselda = Object.FindObjectsOfType<PlayMakerFSM>()
                .Where(f => f.gameObject.scene.name == IseldaRoom && (f.FsmName == "npc_control" || f.FsmName == "Conversation Control"))
                .Select(f => f.gameObject)
                .OrderByDescending(g => g.name.Contains("Iselda"))
                .FirstOrDefault();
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

            hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
            if (iselda.transform.position.x > hero.transform.position.x) hero.FaceRight(); else hero.FaceLeft();
            DialogueCenter.SendLoreMessage(text, () =>
            {
                hero.StartAnimationControl();
                hero.RegainControl();
            }, TextType.LeftLore);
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
                ls.LettersNews = $"Loop {loop}: nobody lost";
                DeityRunMod.Instance.Log($"Letters: Iselda read the news for loop {loop}: nobody is lost");
                return opening + "<page>Mostly he goes on about the tunnels. Oh, and he says it's quiet down there this time.<br>" +
                       "Nobody wandering about that he could see.";
            }

            string who = NpcRoster.Get(spot.Id)?.Name ?? spot.Id;
            int room = layout.MainPath.FindIndex(l => l.Entry.StartsWith(spot.Scene + "[")) + 1;
            string area = Logic.RandoDataLoader.Load().MapAreaOfScene.TryGetValue(spot.Scene, out string a) ? a : null;
            string where = room > 0 && room <= Ordinals.Length ? $"the {Ordinals[room - 1]} room past the well" : "somewhere along the way";
            ls.LettersNews = $"Loop {loop}: {who}, {(area != null ? area + ", " : "")}room {room}";
            DeityRunMod.Instance.Log($"Letters: Iselda read the news for loop {loop}: {who} in {spot.Scene} (room {room}, {area})");
            return opening + $"<page>He says he spotted {who} wandering {(area != null ? "in " + area : "below")}, looking very lost.<br>" +
                   $"On your next trip down, that'll be {where}.<page>Do bring them home, won't you? And if you see him, tell him I've his favourite ink in.";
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
            if (DeityRunMod.LS != null) DeityRunMod.LS.UnreadLetters++;
        }
    }
}

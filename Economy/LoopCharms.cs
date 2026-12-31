using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Rewards;
using ItemChanger;
using ItemChanger.Internal;
using UnityEngine;

namespace BorrowedLight.Economy
{
    /// <summary>
    /// A descent's charms are that descent's until it's finished (0.10.16, the user's), as its Geo is. Abandoned, the charms
    /// taken in it go back: off the Knight, and into the world, so the replay offers the same choice again. A shrine's or a
    /// guardian's charms lie where they were laid out; the Fluke Hermit has hers to give again, for her price.
    ///
    /// Charms that come or go on a pocket bench's visit to town are the town's business, and stay as they are, as Geo
    /// spent there does.
    /// </summary>
    internal static class LoopCharms
    {
        private static LocalSettings LS => BorrowedLightMod.LS;
        private const string HermitGift = "BorrowedLight_Gift_FlukeHermit_";

        /// <summary>Remembers where each of a descent's charms was taken.</summary>
        public static void Hook() => AbstractItem.AfterGiveGlobal += args =>
        {
            string from = args.Placement?.Name;
            if (from == null || LS == null || !LS.IsBorrowedLight || !LS.LoopActive || LS.PocketVisit || Number(args.Item) <= 0) return;
            if (!LS.LoopCharmsFrom.Contains(from)) LS.LoopCharmsFrom.Add(from);
        };

        private static int Number(AbstractItem item) =>
            item is ItemChanger.Items.WhiteFragmentItem ? 36 : item is ItemChanger.Items.CharmItem c ? c.charmNum : 0;

        private static List<int> Owned() => Enumerable.Range(1, 40).Where(n => PlayerData.instance.GetBool($"gotCharm_{n}")).ToList();

        /// <summary>Down the well: what the Knight has now is theirs to keep.</summary>
        public static void OnLoopStart()
        {
            LS.LoopStartCharms = Owned();
            LS.LoopCharmsFrom.Clear();
        }

        /// <summary>Home: so is the rest.</summary>
        public static void OnLoopEnd()
        {
            LS.LoopStartCharms = null;
            LS.LoopCharmsFrom.Clear();
        }

        /// <summary>A pocket bench's visit to town begins.</summary>
        public static void VisitBegins() => LS.PocketCharmsOut = Owned();

        /// <summary>And ends: the charms bought or traded in town are the Knight's, and those traded away aren't.</summary>
        public static void VisitEnds(LocalSettings ls)
        {
            if (ls.PocketCharmsOut != null && ls.LoopStartCharms != null)
            {
                List<int> now = Owned();
                foreach (int n in now.Except(ls.PocketCharmsOut)) if (!ls.LoopStartCharms.Contains(n)) ls.LoopStartCharms.Add(n);
                ls.LoopStartCharms.RemoveAll(n => ls.PocketCharmsOut.Contains(n) && !now.Contains(n));
            }
            ls.PocketCharmsOut = null;
        }

        /// <summary>The descent abandoned. A save is loading: the Knight may not be up yet, so what they wear is settled once they are.</summary>
        public static void TakeBack(LocalSettings ls)
        {
            if (ls.LoopStartCharms == null)
            {
                BorrowedLightMod.Instance.Log("Loop charms: this descent began before they were kept track of; none taken back");
                return;
            }
            List<int> back = Owned().Except(ls.LoopStartCharms).ToList();
            var from = new List<string>(ls.LoopCharmsFrom);
            OnLoopEnd();
            if (back.Count == 0) return;

            bool worn = back.Any(n => PlayerData.instance.GetBool($"equippedCharm_{n}"));
            CharmExchange.TakeAway(back);
            var again = new List<string>();
            foreach (string name in from)
            {
                try { if (OfferAgain(ls, name, back)) again.Add(Caches.CacheOf(name) ?? name); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Loop charms: couldn't offer {name} again: {e}"); }
            }
            BorrowedLightMod.Instance.Log($"Loop charms: the abandoned loop's taken back: {string.Join(", ", back.Select(CharmExchange.Name).ToArray())}; " +
                $"offered again: {(again.Count > 0 ? string.Join(", ", again.ToArray()) : "nowhere (their pickups weren't found)")}");
            if (worn) GameManager.instance.StartCoroutine(OnceUp());
        }

        private static bool OfferAgain(LocalSettings ls, string name, List<int> back)
        {
            AbstractPlacement taken = Ref.Settings.GetPlacements().FirstOrDefault(p => p.Name == name);
            // Traded away in town since: that charm isn't coming back, so neither is the choice.
            if (taken == null || !taken.Items.Any(i => back.Contains(Number(i)))) return false;

            if (name.StartsWith(HermitGift)) return ls.WandererGifts.Remove("FlukeHermit@" + name.Substring(HermitGift.Length));

            string cache = Caches.CacheOf(name);
            if (cache != null) Caches.LayOutAgain(cache);
            else foreach (AbstractItem i in taken.Items) i.RefreshObtained();
            return true;
        }

        private static IEnumerator OnceUp()
        {
            for (float t = 0f; t < 20f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                if (HeroController.instance != null && GameManager.instance != null && GameManager.instance.gameState == GlobalEnums.GameState.PLAYING) break;
            }
            yield return new WaitForSeconds(0.5f);
            if (HeroController.instance != null) CharmExchange.RefreshCharms();
        }
    }
}

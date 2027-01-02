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
    /// 0.10.27 (the user's): everything but the ability goes back so. Mask shards and vessel fragments (with the mask or vessel
    /// they completed), Pale Ore, charm notches, Charm Tokens and Grimmchild's growth return to what they were at the well,
    /// and each pickup they came from is there again. Geo pickups too, since their Geo already went back.
    ///
    /// What comes or goes on a pocket bench's visit to town is the town's business, and stays as it is, as Geo spent there
    /// does. Pale Ore found in the descent and spent there is gone for good, so its pickup isn't laid out again.
    /// </summary>
    internal static class LoopCharms
    {
        private static LocalSettings LS => BorrowedLightMod.LS;
        private const string HermitGift = "BorrowedLight_Gift_FlukeHermit_";

        /// <summary>What a pickup gives, as far as an abandoned descent is concerned. None: it's kept (abilities, tablets, a Dreamer's seal).</summary>
        private enum Kind { None, Charm, Shard, Fragment, Ore, Notch, Token, Growth, Geo }

        private static Kind Of(AbstractItem item)
        {
            if (Number(item) > 0) return Kind.Charm;
            switch (item)
            {
                case ItemChanger.Items.MaskShardItem _: return Kind.Shard;
                case ItemChanger.Items.VesselFragmentItem _: return Kind.Fragment;
                case ItemChanger.Items.NotchItem _: return Kind.Notch;   // an IntItem too: asked first
                case ItemChanger.Items.IntItem i when i.fieldName == nameof(PlayerData.ore): return Kind.Ore;
                case Blessings.CharmTokenItem _: return Kind.Token;
                case Guardians.GrimmchildGrowthItem _: return Kind.Growth;
                case ItemChanger.Items.SpawnGeoItem _: case Run.GiftGeo _: return Kind.Geo;
                default: return Kind.None;
            }
        }

        /// <summary>Remembers where each of a descent's charms, and the rest of what goes back, was taken.</summary>
        public static void Hook() => AbstractItem.AfterGiveGlobal += args =>
        {
            string from = args.Placement?.Name;
            if (from == null || LS == null || !LS.IsBorrowedLight || !LS.LoopActive || LS.PocketVisit || Of(args.Item) == Kind.None) return;
            if (!LS.LoopCharmsFrom.Contains(from)) LS.LoopCharmsFrom.Add(from);
        };

        private static int Number(AbstractItem item) =>
            item is ItemChanger.Items.WhiteFragmentItem ? 36 : item is ItemChanger.Items.CharmItem c ? c.charmNum : 0;

        private static List<int> Owned() => Enumerable.Range(1, 40).Where(n => PlayerData.instance.GetBool($"gotCharm_{n}")).ToList();

        /// <summary>Down the well: what the Knight has now is theirs to keep.</summary>
        public static void OnLoopStart()
        {
            LS.LoopStartCharms = Owned();
            LS.LoopStartHeld = Held();
            LS.LoopCharmsFrom.Clear();
        }

        // A mask is four shards and a vessel three fragments, so each is one count that a completed one doesn't upset.
        private const int ShardsAMask = 4, FragmentsAVessel = 3, SoulAVessel = 33;

        private static LoopHoldings Held()
        {
            PlayerData pd = PlayerData.instance;
            return new LoopHoldings
            {
                Shards = pd.maxHealthBase * ShardsAMask + pd.heartPieces,
                Fragments = pd.MPReserveMax / SoulAVessel * FragmentsAVessel + pd.vesselFragments,
                Ore = pd.ore,
                Notches = pd.charmSlots,
                Tokens = LS.CharmTokens,
                Growth = LS.GrimmchildGrowth,
            };
        }

        /// <summary>Home: so is the rest.</summary>
        public static void OnLoopEnd()
        {
            LS.LoopStartCharms = null;
            LS.LoopStartHeld = null;
            LS.LoopCharmsFrom.Clear();
        }

        /// <summary>A pocket bench's visit to town begins.</summary>
        public static void VisitBegins()
        {
            LS.PocketCharmsOut = Owned();
            LS.PocketHeldOut = Held();
        }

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
            // The same for the rest. It can go below nothing: ore found in the descent and spent in town (see TakeBack).
            if (ls.PocketHeldOut != null && ls.LoopStartHeld != null) ls.LoopStartHeld.Add(Held(), ls.PocketHeldOut);
            ls.PocketHeldOut = null;
        }

        /// <summary>The descent abandoned. A save is loading: the Knight may not be up yet, so what they wear is settled once they are.</summary>
        public static void TakeBack(LocalSettings ls)
        {
            if (ls.LoopStartCharms == null) BorrowedLightMod.Instance.Log("Loop charms: this descent began before they were kept track of; none taken back");
            if (ls.LoopStartHeld == null) BorrowedLightMod.Instance.Log("Loop charms: this descent began before shards, ore and the rest were kept track of; none taken back");
            PlayerData pd = PlayerData.instance;
            List<int> back = ls.LoopStartCharms == null ? new List<int>() : Owned().Except(ls.LoopStartCharms).ToList();
            LoopHoldings start = ls.LoopStartHeld;
            var from = new List<string>(ls.LoopCharmsFrom);
            OnLoopEnd();

            bool over = pd.overcharmed, refresh = back.Any(n => pd.GetBool($"equippedCharm_{n}"));
            var said = back.Select(CharmExchange.Name).ToList();
            if (back.Count > 0) CharmExchange.TakeAway(back);

            var due = new Dictionary<Kind, int> { [Kind.Geo] = int.MaxValue };   // how many of each are to be found again
            if (start != null) refresh |= PutBack(ls, start, over, due, said);

            // The last taken first: ore spent in town is taken to be the first found.
            var again = new List<string>();
            foreach (string name in Enumerable.Reverse(from))
            {
                try { if (OfferAgain(ls, name, back, due)) again.Add(Caches.CacheOf(name) ?? name); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Loop charms: couldn't offer {name} again: {e}"); }
            }
            if (said.Count > 0 || again.Count > 0)
                BorrowedLightMod.Instance.Log($"Loop charms: the abandoned loop's taken back: {(said.Count > 0 ? string.Join(", ", said.ToArray()) : "only Geo")}; " +
                    $"offered again: {(again.Count > 0 ? string.Join(", ", again.ToArray()) : "nowhere (their pickups weren't found)")}");
            foreach (var kv in due.Where(kv => kv.Key != Kind.Geo && kv.Value > 0))
                BorrowedLightMod.Instance.LogWarn($"Loop charms: {kv.Value} {kv.Key} taken back that no pickup of this descent accounts for");
            if (refresh) GameManager.instance.StartCoroutine(OnceUp());
        }

        /// <summary>
        /// All but the charms, back to what it was at the well. The save's own numbers are set straight, before the HUD is up to
        /// read them. Returns whether the charms' effects (the mask count among them) have to be worked out again.
        /// </summary>
        private static bool PutBack(LocalSettings ls, LoopHoldings start, bool wasOver, Dictionary<Kind, int> due, List<string> said)
        {
            PlayerData pd = PlayerData.instance;
            LoopHoldings now = Held();
            int Back(Kind kind, int has, int had, string one, string many)
            {
                int n = Math.Max(0, has - Math.Max(0, had));
                if (n > 0) { due[kind] = n; said.Add($"{n} {(n == 1 ? one : many)}"); }
                return n;
            }

            bool refresh = false;
            int shards = Back(Kind.Shard, now.Shards, start.Shards, "mask shard", "mask shards");
            if (shards > 0)
            {
                int left = now.Shards - shards, masks = pd.maxHealthBase - left / ShardsAMask;
                pd.maxHealthBase -= masks;
                pd.heartPieces = left % ShardsAMask;
                pd.heartPieceMax = pd.maxHealthBase >= pd.maxHealthCap;
                if (masks > 0)
                {
                    if (!pd.equippedCharm_27) pd.maxHealth = Math.Max(1, pd.maxHealth - masks);   // Joni's Blessing keeps it at 1
                    pd.health = Math.Min(pd.health, pd.maxHealth);
                    pd.prevHealth = pd.health;
                    said.Add($"{(masks == 1 ? "a mask" : masks + " masks")} with them");
                    refresh = true;
                }
            }
            int fragments = Back(Kind.Fragment, now.Fragments, start.Fragments, "vessel fragment", "vessel fragments");
            if (fragments > 0)
            {
                int left = now.Fragments - fragments, reserve = left / FragmentsAVessel * SoulAVessel;
                if (reserve < pd.MPReserveMax) said.Add("a soul vessel with them");
                pd.MPReserveMax = reserve;
                pd.vesselFragments = left % FragmentsAVessel;
                pd.vesselFragmentMax = pd.MPReserveMax >= pd.MPReserveCap;
                pd.MPReserve = Math.Min(pd.MPReserve, pd.MPReserveMax);
            }
            pd.ore -= Back(Kind.Ore, now.Ore, start.Ore, "Pale Ore", "Pale Ore");
            int tokens = Back(Kind.Token, now.Tokens, start.Tokens, "Charm Token", "Charm Tokens");
            ls.CharmTokens -= tokens;
            ls.CharmTokensEarned = Math.Max(0, ls.CharmTokensEarned - tokens);
            int growth = Back(Kind.Growth, now.Growth, start.Growth, "of Grimmchild's levels", "of Grimmchild's levels");
            if (growth > 0)
            {
                ls.GrimmchildGrowth -= growth;   // the level itself is set on every room change (GuardianRewards.ApplyGrimmchild)
                ls.SwarmGrimmBest = Math.Max(0, ls.SwarmGrimmBest - growth);
            }
            int notches = Back(Kind.Notch, now.Notches, start.Notches, "charm notch", "charm notches");
            if (notches > 0)
            {
                pd.charmSlots -= notches;
                if (!wasOver) TakeOffWhatWontFit(ls, said);
                refresh = true;
            }
            return refresh;
        }

        /// <summary>Fewer notches than the charms worn need, and the Knight never chose to overcharm: the last put on come off, so no hit counts double.</summary>
        private static void TakeOffWhatWontFit(LocalSettings ls, List<string> said)
        {
            PlayerData pd = PlayerData.instance;
            int filled = pd.equippedCharms.Sum(n => pd.GetInt($"charmCost_{n}"));
            foreach (int n in Enumerable.Reverse(pd.equippedCharms).ToList())
            {
                if (filled <= pd.charmSlots) break;
                int cost = pd.GetInt($"charmCost_{n}");
                if (n < 1 || n > 40 || cost <= 0 || n == ls.CrackedCharm) continue;   // copies follow their originals; Brittle's crack stays on
                pd.SetBool($"equippedCharm_{n}", false);
                pd.equippedCharms.Remove(n);
                filled -= cost;
                said.Add($"{CharmExchange.Name(n)} taken off (no notches for it now)");
            }
            pd.CalculateNotchesUsed();
        }

        private static bool OfferAgain(LocalSettings ls, string name, List<int> back, Dictionary<Kind, int> due)
        {
            AbstractPlacement taken = Ref.Settings.GetPlacements().FirstOrDefault(p => p.Name == name);
            if (taken == null) return false;
            // Traded away or spent in town since: it isn't coming back, so neither is the pickup.
            var items = new List<AbstractItem>();
            foreach (AbstractItem i in taken.Items.Where(i => i.IsObtained()))
            {
                Kind kind = Of(i);
                if (kind == Kind.Charm ? !back.Contains(Number(i)) : !due.TryGetValue(kind, out int n) || n <= 0) continue;
                if (kind != Kind.Charm && kind != Kind.Geo) due[kind]--;
                items.Add(i);
            }
            if (items.Count == 0) return false;

            if (name.StartsWith(HermitGift)) return ls.WandererGifts.Remove("FlukeHermit@" + name.Substring(HermitGift.Length));

            string cache = Caches.CacheOf(name);
            if (cache != null) Caches.LayOutAgain(cache);
            else foreach (AbstractItem i in items) i.RefreshObtained();   // only these: a guardian's offer lies apart, and may be unchosen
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

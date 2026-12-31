using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using BorrowedLight.Rewards;
using ItemChanger;
using UnityEngine;

namespace BorrowedLight.Economy
{
    /// <summary>
    /// Trading charms in for a charm you don't have.
    ///
    ///   The machine (in the market): any 2 charms in, 1 out, for ExchangeMachineFee Geo.
    ///   Divine (in her tent, when the Troupe is in town): 1 in, 1 out, for ExchangeDivineFee Geo.
    ///
    /// What comes out is drawn from the charms that can be offered (CharmPool) that you don't own,
    /// leaving out what you just gave. It leans toward the notch cost of what went in: the target is
    /// the base-game cost of the charms given (not the deity's cost, so every deity's charms are
    /// worth the same) times ExchangeMachineValue (0.75) or ExchangeDivineValue (1), and each
    /// candidate's chance falls off with its distance from that target. The deity's own charms get
    /// ExchangeClassBias (1.5x) more chance. Wayward Compass and Grimmchild can't be given
    /// (the run's gift, and the Troupe's). Kingsoul can, from 0.10.6 (user): 5, to a build with no use for soul.
    ///
    /// The draw is seeded from the run and the number of trades made, so reloading doesn't reroll it.
    /// </summary>
    internal static class CharmExchange
    {
        public enum Kind { Machine, Divine, Copy }   // Copy (0.9.231): a Charm Token at the machine

        private static readonly int[] NeverTaken = { 2, 40 };
        private const int Kingsoul = 36;

        /// <summary>Whether Divine or the machine would ever take it: not the free compass or Grimmchild, nor Void Heart (it can't come off), nor one with a copy.</summary>
        public static bool Tradeable(int n) => !NeverTaken.Contains(n) && !CharmCopies.Owns(n)
            && !(n == Kingsoul && PlayerData.instance.GetInt(nameof(PlayerData.royalCharmState)) > 3);

        public static int Inputs(Kind k) => k == Kind.Machine ? 2 : 1;
        public static int Fee(Kind k) => k == Kind.Copy ? 0 : Math.Max(0, k == Kind.Machine ? BorrowedLightMod.GS.ExchangeMachineFee : BorrowedLightMod.GS.ExchangeDivineFee);
        private static float Value(Kind k) => k == Kind.Machine ? BorrowedLightMod.GS.ExchangeMachineValue : BorrowedLightMod.GS.ExchangeDivineValue;

        /// <summary>Charms the Knight owns that can be given, by charm number.</summary>
        public static List<int> Depositable()
        {
            PlayerData pd = PlayerData.instance;
            var list = new List<int>();
            for (int n = 1; n <= 40; n++)
                if (pd.GetBool($"gotCharm_{n}") && Tradeable(n)) list.Add(n);   // 0.9.231: not one with a copy
            return list;
        }

        public static int BaseCost(int n)
        {
            if (BorrowedLightMod.LS.BaseCharmCosts.TryGetValue(n, out int c)) return c;
            return PlayerData.instance.GetInt($"charmCost_{n}");
        }

        public static string Name(int n)
        {
            try
            {
                string s = ItemChanger.Util.CharmNameUtil.GetCharmName(n);
                if (!string.IsNullOrEmpty(s) && !s.StartsWith("#")) return s;
            }
            catch { }
            return $"Charm {n}";
        }

        public static Sprite Icon(int n)
        {
            try { return CharmIconList.Instance != null ? CharmIconList.Instance.GetSprite(n) : null; }
            catch { return null; }
        }

        private static readonly Dictionary<string, int> numbers = new Dictionary<string, int>();

        /// <summary>A pool charm's number, from its ItemChanger item; 0 if it isn't a charm item.</summary>
        public static int NumberOf(string item)
        {
            if (numbers.TryGetValue(item, out int n)) return n;
            // Named in full: the game has a CharmItem of its own, which would win.
            n = Finder.GetItem(item) is ItemChanger.Items.CharmItem ci ? ci.charmNum : 0;
            numbers[item] = n;
            return n;
        }

        public static float Target(Kind k, IEnumerable<int> given) => given.Sum(BaseCost) * Value(k);

        /// <summary>What could come out, with each one's weight.</summary>
        public static List<(string Item, int Number, float Weight)> Candidates(Kind k, ICollection<int> given)
        {
            float target = Target(k, given);
            string favoured = BlessingRules.Current?.Strength;
            float bias = Mathf.Max(1f, BorrowedLightMod.GS.ExchangeClassBias);
            var list = new List<(string, int, float)>();
            foreach (CharmPool.Charm c in CharmPool.All)
            {
                int n = NumberOf(c.Item);
                if (n == 0 || given.Contains(n) || !CharmPool.CanOffer(c)) continue;
                float d = BaseCost(n) - target;
                float w = 1f / (1f + d * d);
                if (favoured != null && c.Category == favoured) w *= bias;
                list.Add((c.Item, n, w));
            }
            return list;
        }

        /// <summary>The trade: takes the fee and the charms, gives one. False (with why) if it can't be made.</summary>
        public static bool Trade(Kind k, List<int> given, out int received, out string why)
        {
            received = 0;
            PlayerData pd = PlayerData.instance;
            int fee = Fee(k);
            if (given.Count != Inputs(k)) { why = $"Choose {Inputs(k)}."; return false; }
            if (pd.GetInt(nameof(PlayerData.geo)) < fee) { why = "Not enough Geo."; return false; }
            var options = Candidates(k, given);
            if (options.Count == 0) { why = "There's nothing left to give you."; return false; }

            var rng = new System.Random(unchecked(BorrowedLightMod.LS.RunSeed * 101 + BorrowedLightMod.LS.ExchangesMade * 7919 + given.Sum() * 31));
            double roll = rng.NextDouble() * options.Sum(o => o.Weight);
            var pick = options[options.Count - 1];
            foreach (var o in options)
            {
                roll -= o.Weight;
                if (roll <= 0) { pick = o; break; }
            }

            if (fee > 0) HeroController.instance.TakeGeo(fee);
            foreach (int n in given) TakeCharm(n);
            AbstractItem item = Finder.GetItem(pick.Item);
            item.GiveImmediate(new GiveInfo { Container = "BorrowedLight", FlingType = FlingType.DirectDeposit, MessageType = MessageType.None });
            RefreshCharms();
            BorrowedLightMod.LS.ExchangesMade++;
            received = pick.Number;
            why = null;
            BorrowedLightMod.Instance.Log($"Exchange ({k}): gave {string.Join(" + ", given.Select(n => $"{Name(n)} ({BaseCost(n)})"))} and {fee} Geo " +
                $"for {pick.Item} ({BaseCost(pick.Number)}); target {Target(k, given):0.0}, {options.Count} candidates, " +
                $"chance {pick.Weight / options.Sum(o => o.Weight) * 100f:0}%");
            return true;
        }

        /// <summary>Charms taken off the Knight, with nothing given (0.10.16: an abandoned descent's). What they did is undone by <see cref="RefreshCharms"/>.</summary>
        internal static void TakeAway(List<int> charms)
        {
            foreach (int n in charms) TakeCharm(n);
            PlayerData pd = PlayerData.instance;
            pd.CountCharms();
            pd.CalculateNotchesUsed();
        }

        private static void TakeCharm(int n)
        {
            PlayerData pd = PlayerData.instance;
            pd.SetBool($"gotCharm_{n}", false);
            // Kingsoul is counted by its state, not by gotCharm: without this it would still be "owned", and never offered again.
            if (n == Kingsoul) pd.SetInt(nameof(PlayerData.royalCharmState), 0);
            if (pd.GetBool($"equippedCharm_{n}")) pd.SetBool($"equippedCharm_{n}", false);
            pd.equippedCharms.Remove(n);
        }

        /// <summary>Owned count, notches used and the charms' effects, after charms come and go.</summary>
        internal static void RefreshCharms()
        {
            PlayerData pd = PlayerData.instance;
            pd.CountCharms();
            int filled = pd.equippedCharms.Sum(m => pd.GetInt($"charmCost_{m}"));
            pd.SetInt(nameof(PlayerData.charmSlotsFilled), filled);
            // The notches themselves, not as read (the Excess's second overcharm can show one more at a bench).
            pd.SetBool(nameof(PlayerData.overcharmed), filled > pd.charmSlots);
            try { HeroController.instance.CharmUpdate(); } catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Exchange: charm update: {e.Message}"); }
            PlayMakerFSM.BroadcastEvent("CHARM INDICATOR CHECK");
            PlayMakerFSM.BroadcastEvent("CHARM EQUIP CHECK");
        }
    }
}

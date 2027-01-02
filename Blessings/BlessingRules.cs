using System.Linq;
using ItemChanger;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The run's deity: choosing it, applying its notch costs, and the effects that aren't costs.
    ///
    /// Costs are written to PlayerData (charmCost_N), so the inventory, the overcharm check and
    /// ItemChanger's notch-cost labels all see them. The base costs are recorded once, when the
    /// deity is chosen, so the rules always apply to the base game's costs and never stack.
    /// </summary>
    internal static class BlessingRules
    {
        public static Deity Current => DeityTable.Get(BorrowedLightMod.LS.Deity);
        public static bool Chosen => BorrowedLightMod.LS.Deity != null;

        /// <summary>Left favor: the deity's left challenge is cleared (or the test setting says so).</summary>
        public static bool LeftFavor => BorrowedLightMod.LS.LeftFavor || BorrowedLightMod.GS.TestLeftFavor;

        public static void Hook()
        {
            On.HeroController.TakeDamage += OnTakeDamage;
        }

        /// <summary>
        /// Called on every room change in a Borrowed Light run. The first time, the run's deity (chosen on the
        /// blessing menu) takes effect: base costs recorded, Wayward Compass given, costs written.
        /// After that, costs are rewritten, which picks up a favor earned since the last room.
        /// </summary>
        public static void OnRoomEntered()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            MendKingsoul();
            if (ls.Deity == null)
            {
                // A save from before the blessing menu (0.1.1 and earlier): no deity was chosen.
                ls.Deity = "Alone";
                BorrowedLightMod.Instance.LogWarn("This run has no deity (made before the blessing menu); going alone");
            }
            if (ls.BaseCharmCosts.Count > 0)
            {
                GiveBroodGrimmchild();   // also catches up a Brood run started before 0.8.0
                ApplyCosts();
                return;
            }

            Deity deity = Current;
            RecordBaseCosts();
            GiveWaywardCompass();
            GiveBroodGrimmchild();
            ApplyCosts();
            BorrowedLightMod.Instance.Log($"Blessing: {deity?.Name ?? ls.Deity}. {deity?.Prompt}");
            LogCosts();
        }

        /// <summary>
        /// 0.10.3: until now an offer of Kingsoul gave only the White Fragment, which can't be worn (see Rewards/Caches.cs).
        /// Nothing in a run gives half of it on purpose, so a save holding one gets the whole charm.
        /// </summary>
        private static void MendKingsoul()
        {
            PlayerData pd = PlayerData.instance;
            int state = pd.GetInt(nameof(PlayerData.royalCharmState));
            if (state != 1 && state != 2) return;
            pd.SetInt(nameof(PlayerData.royalCharmState), 3);
            pd.SetBool(nameof(PlayerData.gotCharm_36), true);
            pd.CountCharms();
            BorrowedLightMod.Instance.Log("Kingsoul: this save had only a White Fragment from its offer; it's whole now");
        }

        /// <summary>Base-game notch costs, read from a fresh save before any rule touches them.</summary>
        private static void RecordBaseCosts()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls.BaseCharmCosts.Count > 0) return;
            PlayerData pd = PlayerData.instance;
            for (int n = 1; n <= 40; n++) ls.BaseCharmCosts[n] = pd.GetInt($"charmCost_{n}");
        }

        /// <summary>Writes every charm's cost under the run's deity. Safe to call any time.</summary>
        public static void ApplyCosts()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (!Chosen || ls.BaseCharmCosts.Count == 0) return;
            PlayerData pd = PlayerData.instance;
            Deity deity = Current;
            bool favor = LeftFavor;
            foreach (var kv in ls.BaseCharmCosts)
            {
                int cost = DeityTable.Cost(deity, kv.Key, kv.Value, favor);
                if (pd.GetInt($"charmCost_{kv.Key}") != cost) pd.SetInt($"charmCost_{kv.Key}", cost);
            }
            // Costs may have changed under equipped charms: recount the notches they fill, as the
            // base game does on equip, and whether that's overcharming.
            int filled = 0;
            foreach (int charm in pd.equippedCharms) filled += pd.GetInt($"charmCost_{charm}");
            pd.SetInt(nameof(PlayerData.charmSlotsFilled), filled);
            // The notches themselves, not as read.
            pd.SetBool(nameof(PlayerData.overcharmed), filled > pd.charmSlots);
        }

        /// <summary>Wayward Compass: free in every run, given with the blessing.</summary>
        private static void GiveWaywardCompass()
        {
            PlayerData pd = PlayerData.instance;
            if (pd.GetBool($"gotCharm_{DeityTable.WaywardCompass}")) return;
            pd.SetBool(nameof(PlayerData.hasCharm), true);
            pd.SetBool($"gotCharm_{DeityTable.WaywardCompass}", true);
            pd.CountCharms();
        }

        /// <summary>
        /// The Brood starts with Grimmchild (free under its rules, see DeityTable.Cost). ItemChanger's
        /// Grimmchild2 is the attacking level, and brings the Grimm Troupe and Divine to Dirtmouth.
        /// Guardian growth earned so far is applied on the next room change (ApplyGrimmchild).
        /// </summary>
        internal static void GiveBroodGrimmchild()
        {
            PlayerData pd = PlayerData.instance;
            if (Current?.Id != "Brood" || pd.GetBool($"gotCharm_{DeityTable.Grimmchild}")) return;
            AbstractItem item = Finder.GetItem(ItemNames.Grimmchild2);
            if (item == null)
            {
                BorrowedLightMod.Instance.LogWarn("Blessing: ItemChanger has no Grimmchild2; the Brood starts without Grimmchild");
                return;
            }
            item.GiveImmediate(new GiveInfo
            {
                Container = "BorrowedLight",
                FlingType = FlingType.DirectDeposit,
                MessageType = MessageType.None,
            });
            Guardians.GuardianRewards.ApplyGrimmchild();
            BorrowedLightMod.Instance.Log($"Blessing: the Brood's Grimmchild given (level {pd.GetInt(nameof(PlayerData.grimmChildLevel))}); " +
                $"Troupe in town: {pd.GetBool(nameof(PlayerData.troupeInTown))}, Divine: {pd.GetBool(nameof(PlayerData.divineInTown))}");
        }

        private static void LogCosts()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            Deity deity = Current;
            var changed = ls.BaseCharmCosts
                .Where(kv => DeityTable.Cost(deity, kv.Key, kv.Value, LeftFavor) != kv.Value)
                .Select(kv => $"{kv.Key}:{kv.Value}->{DeityTable.Cost(deity, kv.Key, kv.Value, LeftFavor)}");
            BorrowedLightMod.Instance.Log($"  Notch costs changed (charm:base->now): {string.Join(" ", changed)}");
        }

        /// <summary>
        /// The number of choices a charm offer shows: always the usual (the Excess showed one fewer
        /// before 0.9.23).
        /// </summary>
        public static int OfferCount(int normal) => normal;

        /// <summary>How many charms can be taken from a shrine or guardian offer: the Excess takes 2 (0.9.23).</summary>
        public static int OfferPicks => Current?.Id == "Excess" ? 2 : 1;

        /// <summary>The Shell's second weakness: the Nailsmith's upgrades cost it 50% more Geo (0.10.0: <see cref="Hub.Market"/>'s DearerNails).</summary>
        public static float NailUpgradeCostMultiplier => Current?.Id == "Shell" ? 1.5f : 1f;

        /// <summary>
        /// The Excess: overcharming doesn't double damage taken; it adds to it, the further over the more
        /// (0.11.29, user: ExcessFavors.Extra). The game doubles inside TakeDamage when it sees the
        /// overcharmed flag, so the flag is lowered for just that call.
        /// </summary>
        private static void OnTakeDamage(On.HeroController.orig_TakeDamage orig, HeroController self,
            GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType)
        {
            PlayerData pd = PlayerData.instance;
            if (Current?.Id != "Excess" || pd == null || !pd.overcharmed)
            {
                orig(self, go, damageSide, damageAmount, hazardType);
                return;
            }
            if (damageAmount > 0) damageAmount += ExcessFavors.Extra;
            pd.overcharmed = false;
            try { orig(self, go, damageSide, damageAmount, hazardType); }
            finally { pd.overcharmed = true; }
        }
    }
}

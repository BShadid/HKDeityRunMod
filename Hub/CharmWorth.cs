using System.Collections.Generic;
using System.Linq;
using Modding;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// 0.10.2 (user): two numbers for every charm, wherever one is read about: the notches it takes to wear as the
    /// blessing has it (its penalties and favors counted), and its trade value, which is what Divine and the exchange machine
    /// go by: the base game's cost, whatever the blessing. They were easy to mix up, as a charm that costs 4 under a
    /// blessing may still trade as a 2.
    ///
    /// Added to the end of each charm's own description, which the charm screen and the shops both show; the prompt over a
    /// shrine's or guardian's charm says it too (ChoiceCost), and so does the exchange's menu.
    /// </summary>
    internal static class CharmWorth
    {
        private const string Prefix = "CHARM_DESC_";
        private static bool logged;

        public static void Hook()
        {
            ModHooks.LanguageGetHook += (key, sheet, orig) =>
            {
                if (string.IsNullOrEmpty(orig) || sheet != "UI" || key == null || !key.StartsWith(Prefix)) return orig;
                if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return orig;
                // "CHARM_DESC_23", and forms such as "CHARM_DESC_23_BRK" or "CHARM_DESC_40_N".
                string digits = new string(key.Substring(Prefix.Length).TakeWhile(char.IsDigit).ToArray());
                // 0.11.32 (user): on Midnight Snack's charm screen, what the charm won't do there comes in its place.
                string line = int.TryParse(digits, out int n) ? Blessings.SnackScreen.Caveat(n) ?? Line(n) : null;
                if (line == null) return orig;
                if (!logged) { logged = true; BorrowedLightMod.Instance.Log($"Charm worth: {key} ends \"{line}\""); }
                return $"{orig}\n<color=#c9b98a>{line}</color>";
            };
        }

        /// <summary>"Notches: 3. Trade value: 2." for a charm of the game's own, or null.</summary>
        public static string Line(int n)
        {
            if (n < 1 || n > 40 || PlayerData.instance == null || BorrowedLightMod.LS == null || !BorrowedLightMod.GS.CharmWorthShown) return null;
            return $"Notches: {Wear(n)}. {Trade(n)}";
        }

        /// <summary>What it takes to wear now.</summary>
        public static int Wear(int n) => PlayerData.instance.GetInt($"charmCost_{n}");

        private static string Trade(int n) =>
            Economy.CharmExchange.Tradeable(n) ? $"Trade value: {Economy.CharmExchange.BaseCost(n)}." : "Can't be traded.";
    }
}

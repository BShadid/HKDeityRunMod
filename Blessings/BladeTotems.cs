using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// 0.9.222: for the Blade only, soul totems mend masks instead of giving soul. The Blade pays more
    /// to Focus (Hesitation), so totems are a way to heal that comes from looking around the descent.
    ///
    /// For a moment after the nail strikes a soul totem (<see cref="GlobalSettings.BladeTotemWindow"/>,
    /// while its soul flies in), soul the Knight would gain that doesn't come from striking a foe is
    /// held back and counted; every <see cref="GlobalSettings.BladeTotemSoulPerMask"/> (33, one Focus's
    /// worth) mends a mask. Soul from striking foes is untouched. Every other blessing keeps the
    /// totems as they are.
    /// </summary>
    internal static class BladeTotems
    {
        private static float struckAt = -100f;
        private static bool fromFoe;
        private static int stored;
        private static int loggedLoop = -1;

        private static bool IsBlade => DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun && BlessingRules.Current?.Id == "Blade";

        public static void Hook()
        {
            Modding.ModHooks.SlashHitHook += (other, slash) =>
            {
                if (other != null && IsBlade && other.gameObject.name.Contains("Soul Totem")) struckAt = Time.time;
            };
            // Soul from a foe comes through SoulGain, which calls AddMPCharge itself: let that through.
            On.HeroController.SoulGain += (orig, self) =>
            {
                fromFoe = true;
                try { orig(self); }
                finally { fromFoe = false; }
            };
            On.HeroController.AddMPCharge += (orig, self, amount) =>
            {
                if (fromFoe || amount <= 0 || !IsBlade || Time.time - struckAt > DeityRunMod.GS.BladeTotemWindow)
                {
                    orig(self, amount);
                    return;
                }
                stored += amount;
                int per = Mathf.Max(1, DeityRunMod.GS.BladeTotemSoulPerMask);
                PlayerData pd = PlayerData.instance;
                while (stored >= per)
                {
                    stored -= per;
                    if (pd.health >= pd.maxHealth) { stored = 0; break; }
                    self.AddHealth(1);
                    int loop = DeityRunMod.LS.LoopsCompleted + 1;
                    if (loggedLoop != loop)
                    {
                        loggedLoop = loop;
                        DeityRunMod.Instance.Log($"Blade: a soul totem mended a mask ({pd.health}/{pd.maxHealth}); its soul isn't given (every {per} soul a mask)");
                    }
                }
            };
        }
    }
}

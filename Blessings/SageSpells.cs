namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Sage's spells come fully grown: Vengeful Spirit arrives as Shade Soul, Desolate Dive as
    /// Descending Dark, Howling Wraiths as Abyss Shriek. Every other deity keeps the first level.
    /// Done where the game sets the spell's level, so it works however the spell is given.
    /// </summary>
    internal static class SageSpells
    {
        private static readonly string[] Levels =
        {
            nameof(PlayerData.fireballLevel), nameof(PlayerData.quakeLevel), nameof(PlayerData.screamLevel),
        };

        private static bool IsSage =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Sage";

        public static void Hook()
        {
            Modding.ModHooks.SetPlayerIntHook += (name, value) =>
            {
                if (value != 1 || !IsSage || System.Array.IndexOf(Levels, name) < 0) return value;
                BorrowedLightMod.Instance.Log($"Sage: {name} 1 -> 2, the spell arrives fully grown");
                return 2;
            };
        }
    }
}

using System.Collections.Generic;
using Modding;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The first time the Knight enters an area, the game shows its name as a big card in the
    /// middle of the screen; after that, small at the bottom left. In a Borrowed Light run every area is
    /// passed through again and again, so the big card only gets in the way (0.9.24): every area's
    /// "visited" flag reads as true, and the game shows the small title.
    ///
    /// The flags themselves aren't changed, only read differently, so turning QuietAreaTitles off
    /// brings the big cards back. The Forgotten Crossroads' flags are left alone: the well's room
    /// names the loop with that title ("Loop N of 12", see LoopStats).
    /// </summary>
    internal static class AreaTitles
    {
        private static readonly HashSet<string> logged = new HashSet<string>();

        public static void Hook()
        {
            ModHooks.GetPlayerBoolHook += OnGetBool;
        }

        private static bool OnGetBool(string name, bool orig)
        {
            if (orig || !name.StartsWith("visited") || name.StartsWith("visitedCrossroads")) return orig;
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || !BorrowedLightMod.GS.QuietAreaTitles) return orig;
            if (logged.Add(name)) BorrowedLightMod.Instance.Log($"Area titles: {name} reads as visited, so its title shows small at the bottom left");
            return true;
        }
    }
}

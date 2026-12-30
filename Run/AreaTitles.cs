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
    /// brings the big cards back. The Forgotten Crossroads' flags are left alone in the well's room, which
    /// names the loop with that title ("Descent N of 12", see LoopStats).
    ///
    /// 0.10.1 (user: the big "Forgotten Crossroads" in a later room): the well's room marks the Crossroads visited only
    /// once the Knight has walked into its title's trigger and 2 seconds have passed, so a quick way out skipped it.
    /// The descent's next room now marks it, and past the well's room it already reads as visited.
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
            if (orig || !name.StartsWith("visited")) return orig;
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || !BorrowedLightMod.GS.QuietAreaTitles) return orig;
            if (name.StartsWith("visitedCrossroads") && !PastTheWell(GameManager.instance != null ? GameManager.instance.sceneName : null)) return orig;
            if (logged.Add(name)) BorrowedLightMod.Instance.Log($"Area titles: {name} reads as visited, so its title shows small at the bottom left");
            return true;
        }

        /// <summary>In a descent, in any room but the one under the well.</summary>
        private static bool PastTheWell(string scene) =>
            BorrowedLightMod.LS.LoopActive && !string.IsNullOrEmpty(scene) && scene != LoopChain.StartScene;

        public static void OnRoomEntered(string scene)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || pd.visitedCrossroads || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight
                || !BorrowedLightMod.GS.QuietAreaTitles || !PastTheWell(scene)) return;
            pd.visitedCrossroads = true;
            BorrowedLightMod.Instance.Log($"Area titles: left the well's room before its title marked the Crossroads visited; marked in {scene}");
        }
    }
}

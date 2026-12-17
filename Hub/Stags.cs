using System.Collections.Generic;
using Modding;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Stag stations in a Borrowed Light run. During a loop the stag runs between Dirtmouth and the stations the
    /// Knight has opened in this loop's own rooms, and has reached this loop: a ride home and back,
    /// never a shortcut ahead or into the rest of the world. Between loops (after a loop, and before
    /// the next drop down the well) every station is shut: in 0.6.8 the Dirtmouth stag took the
    /// Knight back to Queen's Gardens between loops, free to roam rooms outside any loop.
    /// Done by answering the stations' "opened" flags: the stag's map lists only open stations, and
    /// a station's own bell asks to be opened (for its usual fee) while its flag reads false.
    /// </summary>
    internal static class Stags
    {
        /// <summary>Each station's "opened" flag, and the room it stands in.</summary>
        public static readonly Dictionary<string, string> Stations = new Dictionary<string, string>
        {
            [nameof(PlayerData.openedCrossroads)] = "Crossroads_47",
            [nameof(PlayerData.openedGreenpath)] = "Fungus1_16_alt",
            [nameof(PlayerData.openedFungalWastes)] = "Fungus2_02",       // Queen's Station
            [nameof(PlayerData.openedRoyalGardens)] = "Fungus3_40",       // Queen's Gardens
            [nameof(PlayerData.openedRuins1)] = "Ruins1_29",              // City Storerooms
            [nameof(PlayerData.openedRuins2)] = "Ruins2_08",              // King's Station
            [nameof(PlayerData.openedRestingGrounds)] = "RestingGrounds_09",
            [nameof(PlayerData.openedDeepnest)] = "Deepnest_09",          // Distant Village
            [nameof(PlayerData.openedHiddenStation)] = "Abyss_22",
            [nameof(PlayerData.openedStagNest)] = "Cliffs_03",
        };

        public static void Hook()
        {
            ModHooks.GetPlayerBoolHook += OnGetBool;
        }

        private static bool OnGetBool(string name, bool orig)
        {
            if (!orig || !Stations.TryGetValue(name, out string scene)) return orig;
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight) return orig;
            if (!ls.LoopActive) return false;                  // between loops: shut
            return ls.LoopRoomsSeen.Contains(scene);           // this loop's rooms, reached this loop
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using DeityRun.Challenges;
using ItemChanger;
using ItemChanger.Modules;
using Modding;

namespace DeityRun
{
    /// <summary>
    /// The mod's options page (Options > Mods > Deity Run, from the title screen or the pause menu):
    /// dev mode, and two buttons for testing the challenge courses on the loaded save.
    /// The Modding API's menu has no plain buttons, so a button is an option switched to its
    /// second value: switching it acts, and it shows "—" again next time the page opens.
    /// </summary>
    internal static class DevMenu
    {
        public static List<IMenuMod.MenuEntry> Entries() => new List<IMenuMod.MenuEntry>
        {
            new IMenuMod.MenuEntry(
                name: "Dev mode",
                values: new[] { "Off", "On" },
                description: "Courses open any time between descents, as often as you like; no deaths on them",
                saver: v => { DeityRunMod.GS.DevMode = v == 1; DeityRunMod.Instance.Log($"Dev mode {(v == 1 ? "on" : "off")}"); },
                loader: () => DeityRunMod.GS.DevMode ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Reset challenge rewards",
                values: new[] { "—", "Reset" },
                description: "Takes back both favors and puts the course tokens back (loaded save)",
                saver: v => { if (v == 1) ResetChallengeRewards(); },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Grant favors",
                values: new[] { "—", "Left", "Right", "Both" },
                description: "Dev mode: as if the course were cleared, without running it (loaded save)",
                saver: v => { if (v > 0) GrantFavors(v == 1 || v == 3, v == 2 || v == 3); },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Give course abilities",
                values: new[] { "—", "Give" },
                description: "Dev mode: Mothwing Cloak, Mantis Claw, Crystal Heart, Monarch Wings (loaded save)",
                saver: v => { if (v == 1) GiveCourseAbilities(); },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "End the guardian fight",
                values: new[] { "—", "End" },
                description: "Dev mode, in the guardian's arena: as if it fell (if the mod missed the end)",
                saver: v =>
                {
                    if (v != 1) return;
                    if (!DeityRunMod.GS.DevMode) { DeityRunMod.Instance.LogWarn("Dev: ending the guardian fight needs dev mode on"); return; }
                    if (!SaveLoaded("ending the guardian fight")) return;
                    Guardians.GuardianTracker.EndByHand();
                },
                loader: () => 0),
        };

        private static bool SaveLoaded(string what)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls != null && ls.IsDeityRun && PlayerData.instance != null && GameManager.instance != null
                && !GameManager.instance.sceneName.StartsWith("Menu_")) return true;
            DeityRunMod.Instance.LogWarn($"Dev: {what} needs a Deity Run save loaded (use the pause menu's options)");
            return false;
        }

        /// <summary>Back to before either course was cleared: favors, tokens, the left attempt, counts, nightmares.</summary>
        public static void ResetChallengeRewards()
        {
            if (!SaveLoaded("resetting challenge rewards")) return;
            LocalSettings ls = DeityRunMod.LS;
            ls.LeftFavor = false;
            ls.RightFavor = false;
            ls.LeftAttemptLoop = -1;
            ls.ChallengeAttempts.Clear();
            ls.ChallengeClears.Clear();
            ls.Nightmares = 0;

            int tokens = ChallengeCourses.All.Sum(ChallengeCourses.RefreshToken);
            DeityRunMod.Instance.Log($"Dev: challenge rewards reset (favors, {tokens} token(s), the left attempt, counts, nightmares); charm costs update in the next room");
        }

        public static void GrantFavors(bool left, bool right)
        {
            if (!DeityRunMod.GS.DevMode) { DeityRunMod.Instance.LogWarn("Dev: granting favors needs dev mode on"); return; }
            if (!SaveLoaded("granting favors")) return;
            if (left) DeityRunMod.LS.LeftFavor = true;
            if (right) DeityRunMod.LS.RightFavor = true;
            DeityRunMod.Instance.Log($"Dev: granted the {(left && right ? "left and right favors" : left ? "left favor" : "right favor")} ({DeityRunMod.LS.Deity}); costs update in the next room");
        }

        public static void GiveCourseAbilities()
        {
            if (!DeityRunMod.GS.DevMode) { DeityRunMod.Instance.LogWarn("Dev: giving abilities needs dev mode on"); return; }
            if (!SaveLoaded("giving abilities")) return;
            PlayerData pd = PlayerData.instance;
            foreach (string b in new[] { "hasDash", "canDash", "hasWalljump", "canWallJump", "hasSuperDash", "canSuperDash", "hasDoubleJump" })
                pd.SetBool(b, true);
            try
            {
                SplitClaw split = ItemChangerMod.Modules.Get<SplitClaw>();
                if (split != null) { split.hasWalljumpLeft = true; split.hasWalljumpRight = true; }
            }
            catch { /* no split claw on this save */ }
            DeityRunMod.Instance.Log("Dev: gave Mothwing Cloak, Mantis Claw (both halves), Crystal Heart and Monarch Wings");
        }
    }
}

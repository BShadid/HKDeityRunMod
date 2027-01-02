using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Challenges;
using ItemChanger;
using ItemChanger.Modules;
using Modding;

namespace BorrowedLight
{
    /// <summary>
    /// The mod's options page (Options > Mods > Borrowed Light, from the title screen or the pause menu):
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
                saver: v => { BorrowedLightMod.GS.DevMode = v == 1; BorrowedLightMod.Instance.Log($"Dev mode {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.DevMode ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Play deity intro sequences",
                values: new[] { "No", "Yes" },
                description: "At the start of a run: the blessing's poem, its opening and the credits (the Shell's, so far)",
                saver: v => { BorrowedLightMod.GS.DeityIntros = v == 1; BorrowedLightMod.Instance.Log($"Deity intro sequences {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.DeityIntros ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Tithe marks by the cards",
                values: new[] { "Hidden", "Shown" },
                description: "On the blessing menu: the tithes of each blessing's best run, beside its card",
                saver: v => { BorrowedLightMod.GS.CardTitheMarks = v == 1; BorrowedLightMod.Instance.Log($"Tithe marks by the cards {(v == 1 ? "shown" : "hidden")}"); },
                loader: () => BorrowedLightMod.GS.CardTitheMarks ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Copper Nail over skins",
                values: new[] { "Off", "On" },
                description: "Copper Nail's copper slashes replace a skin's coloured slashes (off: a skin's colours are kept)",
                saver: v => { BorrowedLightMod.GS.CopperNailOverSkins = v == 1; BorrowedLightMod.Instance.Log($"Copper Nail over skins {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.CopperNailOverSkins ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Replay the challenges' call",
                values: new[] { "-", "Next in town" },
                description: "The Knight looks to the sky again next time they're free in Dirtmouth, earned favors or not",
                saver: v => { if (v == 1) { Hub.ChallengeCall.Replay = true; BorrowedLightMod.Instance.Log("Dev: the challenges' call will replay in Dirtmouth"); } },
                loader: () => Hub.ChallengeCall.Replay ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Give a Charm Token",
                values: new[] { "-", "Give one" },
                description: "Testing (0.9.231): one Charm Token for the loaded save, to copy a charm at the exchange machine; its pickup message shows once unpaused",
                saver: v => { if (v == 1 && BorrowedLightMod.LS != null) { BorrowedLightMod.LS.CharmTokens++; BorrowedLightMod.LS.CharmTokensEarned++; BorrowedLightMod.Instance.Log($"Dev: a Charm Token given ({BorrowedLightMod.LS.CharmTokens} held)"); Blessings.TokenShine.ShowMessage(); } },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Uncontrolled: swap now",
                values: new[] { "-", "Swap two" },
                description: "Testing (0.9.233): two more buttons trade in this descent (needs Uncontrolled in force)",
                saver: v => { if (v == 1 && BorrowedLightMod.LS != null) Run.Uncontrolled.DevSwap(); },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Pocket Bench for any blessing",
                values: new[] { "Off", "On" },
                description: "Testing (0.9.242): the Shell's pocket bench (Focus + Down, once a descent) whatever the blessing",
                saver: v => { BorrowedLightMod.GS.TestPocketBench = v == 1; BorrowedLightMod.Instance.Log($"Dev: pocket bench for any blessing {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestPocketBench ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Pale Plancha without the Mask Maker",
                values: new[] { "Off", "On" },
                description: "Testing (0.9.251): the Shell's Pale Plancha (in the air, hold Super Dash + Down, let go) before the Mask Maker gives it",
                saver: v => { BorrowedLightMod.GS.TestPlancha = v == 1; BorrowedLightMod.Instance.Log($"Dev: Pale Plancha without the Mask Maker {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestPlancha ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Verbose scouting log",
                values: new[] { "Off", "On" },
                description: "0.9.282: the start-up scouting dumps (machines, clip lists, preloads) in the log; read at the next launch",
                saver: v => { BorrowedLightMod.GS.VerboseScouting = v == 1; BorrowedLightMod.Instance.Log($"Dev: verbose scouting {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.VerboseScouting ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Draw missing Knight clips",
                values: new[] { "Off", "On" },
                description: "Dev: draws chosen Knight clips frame by frame into Mods/BorrowedLight/clips (only those not drawn yet)",
                saver: v => { BorrowedLightMod.GS.KnightClipDump = v == 1; BorrowedLightMod.Instance.Log($"Dev: Knight clip pictures {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.KnightClipDump ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Plancha: any foe can be knocked out",
                values: new[] { "Off", "On" },
                description: "Testing (0.9.256): any foe the Plancha finishes gets the bell and the KNOCKOUT! card, not just the loop's guardian",
                saver: v => { BorrowedLightMod.GS.PlanchaKnockoutAnyFoe = v == 1; BorrowedLightMod.Instance.Log($"Dev: Plancha knockouts on any foe {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.PlanchaKnockoutAnyFoe ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Shell in a Cell poster without winning",
                values: new[] { "Off", "On" },
                description: "Testing (0.9.283): the poster hangs in Dirtmouth and the Market Plaza without a knockout (enter the room again to see it)",
                saver: v => { BorrowedLightMod.GS.TestShellPoster = v == 1; BorrowedLightMod.Instance.Log($"Dev: Shell in a Cell poster without winning {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestShellPoster ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Mask Maker in every Shell descent",
                values: new[] { "Off", "On" },
                description: "Testing (0.9.259): the Mask Maker waits in every Shell descent until he's given the Plancha, whatever lifeblood is carried",
                saver: v => { BorrowedLightMod.GS.TestMaskMaker = v == 1; BorrowedLightMod.Instance.Log($"Dev: Mask Maker in every Shell descent {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestMaskMaker ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Plancha: held pose",
                values: Blessings.PalePlancha.HoldPoses,
                description: "Testing (0.9.256): the pose held while winding up (the cloak moves in all but Crouch)",
                saver: v => { BorrowedLightMod.GS.PlanchaPose = Blessings.PalePlancha.HoldPoses[v]; BorrowedLightMod.Instance.Log($"Dev: Plancha held pose {Blessings.PalePlancha.HoldPoses[v]}"); },
                loader: () => System.Math.Max(0, System.Array.IndexOf(Blessings.PalePlancha.HoldPoses, BorrowedLightMod.GS.PlanchaPose))),

            new IMenuMod.MenuEntry(
                name: "Pocket Bench: use back",
                values: new[] { "-", "Give it back" },
                description: "Testing (0.9.242): the pocket bench can open again in this descent",
                saver: v => { if (v == 1 && BorrowedLightMod.LS != null && !BorrowedLightMod.LS.PocketVisit) { Blessings.PocketBench.DevReset(); BorrowedLightMod.Instance.Log("Dev: the pocket bench can open again this descent"); } },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Midnight Snack: ring again",
                values: new[] { "-", "Give it back" },
                description: "Testing (0.11.29): the Excess's bell can be rung again in this descent",
                saver: v => { if (v == 1 && BorrowedLightMod.LS != null) { Blessings.MidnightSnack.Clear(BorrowedLightMod.LS); BorrowedLightMod.Instance.Log("Dev: the bell can be rung again this descent"); } },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Excess's dinner: begin at",
                values: new[] { "1 Starters", "2 The main", "3 Dessert", "4 The throne" },
                description: "Testing (0.11.29): the course the Excess's medium course begins at, by Dirtmouth's left exit",
                saver: v => { BorrowedLightMod.GS.DinnerStart = v + 1; BorrowedLightMod.Instance.Log($"Dev: the Excess's dinner begins at {v + 1}"); },
                loader: () => Math.Max(0, Math.Min(3, BorrowedLightMod.GS.DinnerStart - 1))),

            new IMenuMod.MenuEntry(
                name: "Excess's high table: begin at",
                values: new[] { "Round 1", "Round 2", "Round 3", "Round 4", "Round 5", "Round 6" },
                description: "Testing (0.11.36): the round the Excess's hard course begins at, by Dirtmouth's right exit",
                saver: v => { BorrowedLightMod.GS.HighTableStart = v + 1; BorrowedLightMod.Instance.Log($"Dev: the Excess's hard course begins at round {v + 1}"); },
                loader: () => Math.Max(0, Math.Min(5, BorrowedLightMod.GS.HighTableStart - 1))),

            new IMenuMod.MenuEntry(
                name: "Force rescue all vendors",
                values: new[] { "Off", "On" },
                description: "Testing: everyone who can be lost counts as rescued (vendors, Nailmasters, Bretta); from the next room",
                saver: v => { BorrowedLightMod.GS.TestRescueAll = v == 1; BorrowedLightMod.Instance.Log($"Dev: force rescue all {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestRescueAll ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Finale next descent",
                values: new[] { "Off", "On" },
                description: "Testing: the next drop down the well goes to the Pure Vessel, whatever the loop count",
                saver: v => { BorrowedLightMod.GS.TestFinale = v == 1; BorrowedLightMod.Instance.Log($"Dev: finale next descent {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestFinale ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Unlock all difficulties",
                values: new[] { "Off", "On" },
                description: "Testing: any blessing starts at any difficulty, with as much of it as is built (Zealot plays as Devout)",
                saver: v => { BorrowedLightMod.GS.UnlockAllDifficulties = v == 1; BorrowedLightMod.Instance.Log($"Dev: all difficulties {(v == 1 ? "unlocked" : "as found")}"); },
                loader: () => BorrowedLightMod.GS.UnlockAllDifficulties ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "All tithes found",
                values: new[] { "Off", "On" },
                description: "Testing: every built tithe can be chosen on the Tithes menu",
                saver: v => { BorrowedLightMod.GS.UnlockAllTithes = v == 1; BorrowedLightMod.Instance.Log($"Dev: all tithes found {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.UnlockAllTithes ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Show wins",
                values: new[] { "Off", "Everything", "With all tithes", "A mix" },
                description: "Testing: the blessing menu as if these runs had been won",
                saver: v => { BorrowedLightMod.GS.TestWins = v; BorrowedLightMod.Instance.Log($"Dev: show wins {v}"); },
                loader: () => Math.Min(BorrowedLightMod.GS.TestWins, 3)),

            new IMenuMod.MenuEntry(
                name: "Tablet every descent",
                values: new[] { "Off", "On" },
                description: "Testing: from the next new descent, each holds a tithe's tablet, found ones too",
                saver: v => { BorrowedLightMod.GS.TestTablets = v == 1; BorrowedLightMod.Instance.Log($"Dev: tablet every descent {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestTablets ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Echo next descent",
                values: new[] { "Off", "On" },
                description: "Testing: each new descent ends as descent 12 does, in a beaten guardian's dream. Dying there is real",
                saver: v => { BorrowedLightMod.GS.TestEcho = v == 1; BorrowedLightMod.Instance.Log($"Dev: echo next descent {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestEcho ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Dream loops now",
                values: new[] { "Off", "On" },
                description: "Testing, in a won save: every loop ends in a Godhome dream, as past loop 12",
                saver: v => { BorrowedLightMod.GS.TestEndless = v == 1; BorrowedLightMod.Instance.Log($"Dev: dream loops now {(v == 1 ? "on" : "off")}"); },
                loader: () => BorrowedLightMod.GS.TestEndless ? 1 : 0),

            new IMenuMod.MenuEntry(
                name: "Sage's course: begin in",
                values: new[] { "1 Vary it", "2 Keep it going", "3 Don't get hurt", "4 All of it" },
                description: "Testing (0.11.0): the room the Sage's medium course begins in, by Dirtmouth's left exit",
                saver: v => { BorrowedLightMod.GS.MindCourseStart = v + 1; BorrowedLightMod.Instance.Log($"Dev: the Sage's course begins in room {v + 1}"); },
                loader: () => Math.Max(0, Math.Min(3, BorrowedLightMod.GS.MindCourseStart - 1))),

            new IMenuMod.MenuEntry(
                name: "Sage's climb: begin in",
                values: new[] { "1 The stair", "2 Watcher Knights", "3 Lurien's room" },
                description: "Testing (0.11.18): the room the Sage's hard course begins in, by Dirtmouth's right exit",
                saver: v => { BorrowedLightMod.GS.StormStart = v + 1; BorrowedLightMod.Instance.Log($"Dev: the Sage's climb begins in room {v + 1}"); },
                loader: () => Math.Max(0, Math.Min(2, BorrowedLightMod.GS.StormStart - 1))),

            new IMenuMod.MenuEntry(
                name: "Sage's right exit, climb done",
                values: new[] { "Training ground", "The climb again" },
                description: "Testing (0.11.26): where Dirtmouth's right exit leads a Sage who has made the climb",
                saver: v => { BorrowedLightMod.GS.StormAgain = v == 1; BorrowedLightMod.Instance.Log($"Dev: after the climb, the right exit leads to {(v == 1 ? "the climb again" : "the training ground")}"); },
                loader: () => BorrowedLightMod.GS.StormAgain ? 1 : 0),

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
                    if (!BorrowedLightMod.GS.DevMode) { BorrowedLightMod.Instance.LogWarn("Dev: ending the guardian fight needs dev mode on"); return; }
                    if (!SaveLoaded("ending the guardian fight")) return;
                    Guardians.GuardianTracker.EndByHand();
                },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Call the Shade",
                values: new[] { "—", "Call" },
                description: "Dev mode: the Brood's Shade joins you now, in any room (loaded save)",
                saver: v =>
                {
                    if (v != 1) return;
                    if (!BorrowedLightMod.GS.DevMode) { BorrowedLightMod.Instance.LogWarn("Dev: calling the Shade needs dev mode on"); return; }
                    if (!SaveLoaded("calling the Shade")) return;
                    Blessings.ShadeAlly.CallByHand();
                },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Count foes in every room",
                values: new[] { "—", "Start", "Stop" },
                description: "Dev mode: sends the Knight through every loop room to count its foes (~30 min; turn on invincibility)",
                saver: v =>
                {
                    if (v == 2) { Run.RoomFoes.StopScan(); return; }
                    if (v != 1) return;
                    if (!BorrowedLightMod.GS.DevMode) { BorrowedLightMod.Instance.LogWarn("Dev: counting foes needs dev mode on"); return; }
                    if (!SaveLoaded("counting foes")) return;
                    Run.RoomFoes.StartScan();
                },
                loader: () => 0),

            new IMenuMod.MenuEntry(
                name: "Infect the Crossroads",
                values: new[] { "—", "Infect", "Cure" },
                description: "Dev mode: as if a Dreamer's seal were broken (or not); from the next room (loaded save)",
                saver: v =>
                {
                    if (v == 0) return;
                    if (!BorrowedLightMod.GS.DevMode) { BorrowedLightMod.Instance.LogWarn("Dev: infecting the Crossroads needs dev mode on"); return; }
                    if (!SaveLoaded("infecting the Crossroads")) return;
                    PlayerData.instance.SetBool(nameof(PlayerData.crossroadsInfected), v == 1);
                    BorrowedLightMod.Instance.Log($"Dev: the Crossroads {(v == 1 ? "infected" : "cured")} from the next room");
                },
                loader: () => 0),
        };

        private static bool SaveLoaded(string what)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls != null && ls.IsBorrowedLight && PlayerData.instance != null && GameManager.instance != null
                && !GameManager.instance.sceneName.StartsWith("Menu_")) return true;
            BorrowedLightMod.Instance.LogWarn($"Dev: {what} needs a Borrowed Light save loaded (use the pause menu's options)");
            return false;
        }

        /// <summary>Back to before either course was cleared: favors, tokens, the left attempt, counts, nightmares.</summary>
        public static void ResetChallengeRewards()
        {
            if (!SaveLoaded("resetting challenge rewards")) return;
            LocalSettings ls = BorrowedLightMod.LS;
            ls.LeftFavor = false;
            ls.RightFavor = false;
            ls.LeftAttemptLoop = -1;
            ls.ChallengeAttempts.Clear();
            ls.ChallengeClears.Clear();
            ls.Nightmares = 0;

            int tokens = ChallengeCourses.All.Sum(ChallengeCourses.RefreshToken);
            BorrowedLightMod.Instance.Log($"Dev: challenge rewards reset (favors, {tokens} token(s), the left attempt, counts, nightmares); charm costs update in the next room");
        }

        public static void GrantFavors(bool left, bool right)
        {
            if (!BorrowedLightMod.GS.DevMode) { BorrowedLightMod.Instance.LogWarn("Dev: granting favors needs dev mode on"); return; }
            if (!SaveLoaded("granting favors")) return;
            if (left) BorrowedLightMod.LS.LeftFavor = true;
            if (right) BorrowedLightMod.LS.RightFavor = true;
            BorrowedLightMod.Instance.Log($"Dev: granted the {(left && right ? "left and right favors" : left ? "left favor" : "right favor")} ({BorrowedLightMod.LS.Deity}); costs update in the next room");
        }

        public static void GiveCourseAbilities()
        {
            if (!BorrowedLightMod.GS.DevMode) { BorrowedLightMod.Instance.LogWarn("Dev: giving abilities needs dev mode on"); return; }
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
            BorrowedLightMod.Instance.Log("Dev: gave Mothwing Cloak, Mantis Claw (both halves), Crystal Heart and Monarch Wings");
        }
    }
}

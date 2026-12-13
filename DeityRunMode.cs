using System.Collections.Generic;
using DeityRun.Blessings;
using ItemChanger.Internal;
using MenuChanger;
using MenuChanger.Extensions;
using MenuChanger.MenuElements;

namespace DeityRun
{
    /// <summary>
    /// "Deity Run" on the play mode menu, beside Classic, Steel Soul and the Randomizer (via MenuChanger,
    /// as the Randomizer and Archipelago do). It opens the blessing menu (DeitySelectPage); choosing a
    /// deity there, or Go Alone, starts the run on the Dirtmouth bench. Only saves started this way are
    /// Deity Runs; the mod leaves every other save alone, Steel Soul included.
    /// </summary>
    internal sealed class DeityRunModeConstructor : ModeMenuConstructor
    {
        /// <summary>Set when a run is started from the menu; the new save picks it up (see DeityRunMod's NewGameHook).</summary>
        public static bool Starting;

        /// <summary>The deity chosen on the blessing menu, for the new save.</summary>
        public static string ChosenDeity;

        /// <summary>The tithes switched on for the new save (0.9.80), from the Tithes menu.</summary>
        public static HashSet<string> ChosenTithes;

        /// <summary>Set until the new game's first load, which puts the Knight on the Dirtmouth bench (see ItemChangerSetup).</summary>
        public static bool BenchStart;

        private static SpriteManager sprites;
        private BigButton button;
        private DeitySelectPage page;

        public override void OnEnterMainMenu(MenuPage modeMenu)
        {
            sprites = sprites ?? new SpriteManager(typeof(DeityRunMod).Assembly, "DeityRun.Resources.");
            page = new DeitySelectPage(modeMenu, sprites, StartRun);
            button = new BigButton(modeMenu, sprites.GetSprite("logo"), "Deity Run", "Choose a deity. Death is permanent.");
            button.AddHideAndShowEvent(modeMenu, page.Page);
        }

        public override void OnExitMainMenu()
        {
            button = null;
            page = null;
        }

        public override bool TryGetModeButton(MenuPage modeMenu, out BigButton modeButton)
        {
            modeButton = button;
            return button != null;
        }

        private static void StartRun(string deity)
        {
            Starting = true;
            BenchStart = true;
            ChosenDeity = deity;
            ChosenTithes = TithePage.ForRun(deity);
            DeityRunMod.Instance.Log($"Starting a Deity Run: {DeityTable.Get(deity)?.Name ?? deity}");
            MenuChangerMod.HideAllMenuPages();
            // A Deity Run is a Steel Soul run: death is permanent. SteelSoul=false is for testing.
            UIManager.instance.StartNewGame(DeityRunMod.GS.SteelSoul, false);
        }
    }
}

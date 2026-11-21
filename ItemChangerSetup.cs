using ItemChanger;
using ItemChanger.Modules;

namespace DeityRun
{
    /// <summary>
    /// Creates an ItemChanger profile for each new run.
    ///
    /// The Randomizer's room logic assumes ItemChanger's TransitionFixes module is running:
    /// it pre-breaks walls and opens gates so rooms work when entered from unintended
    /// directions. Without it, the logic and the actual rooms disagree. ItemChanger is
    /// also how abilities, charms and rescues will be placed in later milestones.
    /// </summary>
    internal static class ItemChangerSetup
    {
        public static void Hook()
        {
            // Runs when the player starts a new game from the menu, before the save is
            // created, which is when ItemChanger expects profiles to be set up. Only for saves
            // started with the Deity Run button.
            On.UIManager.StartNewGame += OnStartNewGame;
            On.GameManager.ContinueGame += OnContinueGame;
        }

        /// <summary>
        /// A Deity Run starts in Dirtmouth, skipping the opening and King's Pass. ItemChanger's start
        /// location loads the new save straight into Town through GameManager.ContinueGame; this
        /// then points the respawn at Dirtmouth's bench, so the Knight wakes sitting on it.
        /// </summary>
        private static void OnContinueGame(On.GameManager.orig_ContinueGame orig, GameManager self)
        {
            if (DeityRunModeConstructor.BenchStart)
            {
                DeityRunModeConstructor.BenchStart = false;
                PlayerData pd = self.playerData ?? PlayerData.instance;
                pd.respawnScene = LoopChain.HubScene;
                pd.respawnMarkerName = "RestBench";
                pd.respawnType = 1;   // a bench: sit on it
                pd.mapZone = GlobalEnums.MapZone.TOWN;
                DeityRunMod.Instance.Log("New Deity Run: starting on the Dirtmouth bench");
            }
            orig(self);
        }

        private static void OnStartNewGame(On.UIManager.orig_StartNewGame orig, UIManager self, bool permaDeath, bool bossRush)
        {
            if (DeityRunModeConstructor.Starting)
            {
                // Don't overwrite a profile another mod (e.g. the Randomizer) already made.
                ItemChangerMod.CreateSettingsProfile(overwrite: false, createDefaultModules: false);
                ItemChangerMod.Modules.GetOrAdd<TransitionFixes>();
                // Shows each charm's notch cost after its name, e.g. "Mark of Pride [3]", in pickups and
                // Yes/No prompts. It reads the live cost, so Blessing cost changes will show up too.
                ItemChangerMod.Modules.GetOrAdd<NotchCostUI>();
                // Start in Dirtmouth (see OnContinueGame for the bench).
                ItemChangerMod.ChangeStartGame(new StartDef
                {
                    SceneName = LoopChain.HubScene,
                    X = 0f,
                    Y = 0f,
                    MapZone = (int)GlobalEnums.MapZone.TOWN,
                });
                DeityRunMod.Instance.Log("ItemChanger profile ready with TransitionFixes and NotchCostUI");

                try { Rewards.BaseGameReplacements.Apply(); }
                catch (System.Exception e) { DeityRunMod.Instance.LogError($"Couldn't replace base-game pickups: {e}"); }

                try { Hub.Letters.Apply(); }
                catch (System.Exception e) { DeityRunMod.Instance.LogError($"Couldn't give Cornifer his letters: {e}"); }

                try { Hub.SlyShop.Apply(DeityRunMod.GS.FixedSeed != 0 ? DeityRunMod.GS.FixedSeed : new System.Random().Next()); }
                catch (System.Exception e) { DeityRunMod.Instance.LogError($"Couldn't stock Sly's shop: {e}"); }
            }
            orig(self, permaDeath, bossRush);
        }
    }
}

using ItemChanger;
using ItemChanger.Modules;

namespace BorrowedLight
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
            // started with the Borrowed Light button.
            On.UIManager.StartNewGame += OnStartNewGame;
            On.GameManager.ContinueGame += OnContinueGame;
            // 0.9.281 (user: the start sound played twice on a new game, never on loading a save): the game's
            // UIManager.StartNewGame plays MenuAudioController.PlayStartGame, then plays it again in its
            // EnsureSaveSlotSpace callback once the slot is ready, about two seconds later (UIManager.ContinueGame
            // plays it once). The second within a few seconds is left out.
            On.MenuAudioController.PlayStartGame += (orig, self) =>
            {
                float now = UnityEngine.Time.unscaledTime;
                if (now - lastStartSound < 6f) { BorrowedLightMod.Instance.Log($"Menu: the start sound's second playing {now - lastStartSound:0.0}s after the first left out"); return; }
                lastStartSound = now;
                orig(self);
            };
        }

        private static float lastStartSound = -100f;

        private static bool HatchStart => BorrowedLightModeConstructor.ChosenDeity == "Shell" && BorrowedLightMod.GS.ShellHatch;

        /// <summary>
        /// A Borrowed Light run starts in Dirtmouth, skipping the opening and King's Pass. ItemChanger's start
        /// location loads the new save straight into Town through GameManager.ContinueGame; this
        /// then points the respawn at Dirtmouth's bench, so the Knight wakes sitting on it.
        /// </summary>
        private static void OnContinueGame(On.GameManager.orig_ContinueGame orig, GameManager self)
        {
            if (BorrowedLightModeConstructor.BenchStart && HatchStart)
            {
                // 0.9.285: a Shell run hatches first (Hub/ShellHatch), standing at ItemChanger's start by the bench;
                // the bench becomes the respawn once hatched.
                BorrowedLightModeConstructor.BenchStart = false;
                BorrowedLightMod.Instance.Log("New Borrowed Light run (the Shell): starting by the Dirtmouth bench, to hatch");
            }
            else if (BorrowedLightModeConstructor.BenchStart)
            {
                BorrowedLightModeConstructor.BenchStart = false;
                PlayerData pd = self.playerData ?? PlayerData.instance;
                pd.respawnScene = LoopChain.HubScene;
                pd.respawnMarkerName = "RestBench";
                pd.respawnType = 1;   // a bench: sit on it
                pd.mapZone = GlobalEnums.MapZone.TOWN;
                BorrowedLightMod.Instance.Log("New Borrowed Light run: starting on the Dirtmouth bench");
            }
            orig(self);
        }

        /// <summary>
        /// ItemChanger's fixes for rooms entered from unexpected directions, which the Randomizer's
        /// room logic assumes (ItemChanger turns them on by default; this profile is made without its
        /// defaults, so until 0.8.8 none of them ran). Added to a save already under way too: a
        /// module added to a loaded profile starts at once.
        ///
        ///   FixWatcherKnightConditionalLoad  the Watcher Knights' fight loads from either way in
        ///                                    (from the top it never loaded: no fight)
        ///   HorizontalTransitionQuakeCancel  diving into a bottom exit that leads to a side or
        ///                                    bottom entrance doesn't leave the Knight stuck in the dive
        ///                                    (Dung Defender's lower exit, home to Dirtmouth)
        ///   LeftCityChandelier, RightCityPlatform, ReusableCityCrestGate, ReusableBeastsDenEntrance,
        ///   ReverseBeastDenPath, RemoveAncestralMoundTrap, WaterHazardRespawns
        ///                                    ways through rooms the logic counts on
        /// </summary>
        public static void EnsureRoomFixes()
        {
            if (ensuredThisSession) return;
            var ensured = new System.Collections.Generic.List<string>();
            var missing = new System.Collections.Generic.List<string>();
            try
            {
                foreach (string name in RoomFixes)
                {
                    // By name: an older ItemChanger may lack one, and that mustn't stop the build.
                    System.Type t = typeof(ItemChangerMod).Assembly.GetType($"ItemChanger.Modules.{name}");
                    if (t == null) { missing.Add(name); continue; }
                    ItemChangerMod.Modules.GetOrAdd(t);
                    ensured.Add(name);
                }
                ensuredThisSession = true;
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"ItemChanger room fixes: {e.Message}");
            }
            BorrowedLightMod.Instance.Log($"ItemChanger room fixes on: {string.Join(", ", ensured)}" +
                (missing.Count > 0 ? $"; this ItemChanger has no {string.Join(", ", missing)}" : ""));
        }

        private static readonly string[] RoomFixes =
        {
            "FixWatcherKnightConditionalLoad", "HorizontalTransitionQuakeCancel", "LeftCityChandelier", "RightCityPlatform",
            "ReusableCityCrestGate", "ReusableBeastsDenEntrance", "ReverseBeastDenPath", "RemoveAncestralMoundTrap", "WaterHazardRespawns",
        };

        /// <summary>Once per game session: a save loaded after another gets its own check (see Reset).</summary>
        private static bool ensuredThisSession;
        public static void ResetRoomFixCheck() => ensuredThisSession = false;

        private static void OnStartNewGame(On.UIManager.orig_StartNewGame orig, UIManager self, bool permaDeath, bool bossRush)
        {
            if (BorrowedLightModeConstructor.Starting)
            {
                // Don't overwrite a profile another mod (e.g. the Randomizer) already made.
                ItemChangerMod.CreateSettingsProfile(overwrite: false, createDefaultModules: false);
                ItemChangerMod.Modules.GetOrAdd<TransitionFixes>();
                // No Elevator Pass in a Borrowed Light run: the lifts stay shut, as in a randomizer run with the
                // pass randomized and not yet found (the City lift in Ruins2_10b led off the loop).
                ItemChangerMod.Modules.GetOrAdd<ElevatorPass>().hasElevatorPass = false;
                // Shows each charm's notch cost after its name, e.g. "Mark of Pride [3]", in pickups and
                // Yes/No prompts. It reads the live cost, so Blessing cost changes will show up too.
                ItemChangerMod.Modules.GetOrAdd<NotchCostUI>();
                ResetRoomFixCheck();   // a new profile: an earlier save's check doesn't count
                EnsureRoomFixes();
                // Start in Dirtmouth (see OnContinueGame for the bench).
                UnityEngine.Vector2 start = HatchStart ? Hub.ShellHatch.Spot : UnityEngine.Vector2.zero;
                ItemChangerMod.ChangeStartGame(new StartDef
                {
                    SceneName = LoopChain.HubScene,
                    X = start.x,
                    Y = start.y,
                    MapZone = (int)GlobalEnums.MapZone.TOWN,
                });
                BorrowedLightMod.Instance.Log("ItemChanger profile ready with TransitionFixes, ElevatorPass (no pass) and NotchCostUI");

                try { Rewards.BaseGameReplacements.Apply(); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Couldn't replace base-game pickups: {e}"); }

                try { Challenges.ChallengeCourses.Apply(); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Couldn't place the challenge tokens: {e}"); }
                try { Hub.Letters.Apply(); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Couldn't give Cornifer his letters: {e}"); }

                try { Hub.SlyShop.Apply(BorrowedLightMod.GS.FixedSeed != 0 ? BorrowedLightMod.GS.FixedSeed : new System.Random().Next()); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogError($"Couldn't stock Sly's shop: {e}"); }
            }
            orig(self, permaDeath, bossRush);
        }
    }
}

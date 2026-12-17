using Modding;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// The Dream Gate return: hold Dream Nail + Up for a moment to re-enter the room through the
    /// exit you came in by. A way out if a hazard respawn ever leaves the Knight stuck. Runs use
    /// no Dream Gate, so its button combo is free. Works without the Dream Nail itself.
    ///
    /// Not in the guardian's arena, and taking damage while holding cancels it, so it can't be
    /// used to escape a fight that's going badly.
    /// </summary>
    internal static class ReturnToEntrance
    {
        private const float HoldSeconds = 1.5f;

        private static bool holding;
        private static float heldFor;
        private static int healthAtStart;

        public static void Hook() => ModHooks.HeroUpdateHook += OnHeroUpdate;

        private static void OnHeroUpdate()
        {
            if (!WantsToReturn())
            {
                holding = false;
                return;
            }

            if (!holding)
            {
                holding = true;
                heldFor = 0f;
                healthAtStart = PlayerData.instance.health;
            }

            if (PlayerData.instance.health < healthAtStart)
            {
                holding = false;   // hit while holding: cancelled until the buttons are pressed again
                return;
            }

            heldFor += Time.deltaTime;
            if (heldFor >= HoldSeconds)
            {
                holding = false;
                Return();
            }
        }

        private static bool WantsToReturn()
        {
            if (!BorrowedLightMod.LoopIsRunning() || Rewiring.CurrentReturnGate == null) return false;
            if (Rewiring.CurrentScene == LoopChain.GuardianScene) return false;
            if (SafeGround.Busy) return false;   // lying down after a sealed exit

            HeroController hero = HeroController.instance;
            if (hero == null || hero.cState.transitioning || !hero.cState.onGround) return false;

            var actions = InputHandler.Instance.inputActions;
            return actions.dreamNail.IsPressed && actions.up.IsPressed;
        }

        /// <summary>Whether there's an exit to re-enter by (none right after loading a save outside the chain).</summary>
        public static bool CanReturn() =>
            BorrowedLightMod.LoopIsRunning() && Rewiring.CurrentScene != null && Rewiring.CurrentReturnGate != null;

        public static void Return()
        {
            BorrowedLightMod.Instance.Log($"Dream Gate return: {Rewiring.CurrentScene}[{Rewiring.CurrentReturnGate}]");
            GameManager.instance.BeginSceneTransition(new GameManager.SceneLoadInfo
            {
                SceneName = Rewiring.CurrentScene,
                EntryGateName = Rewiring.CurrentReturnGate,
                EntryDelay = 0f,
                WaitForSceneTransitionCameraFade = true,
                PreventCameraFadeOut = false,
                Visualization = GameManager.SceneLoadVisualizations.Default,
                AlwaysUnloadUnusedAssets = false,
            });
        }
    }
}

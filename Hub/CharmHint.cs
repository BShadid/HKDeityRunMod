using System;
using System.Collections;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// 0.9.295 (user): the game's "to equip a charm, open the CHARMS menu while resting at a bench" message
    /// shows once a run, the first time the Knight sits. Two things in the game show it: the first bench sat
    /// on with a charm in hand ("Bench Control", "Charm Prompt?"), and the charm screen, every time a charm
    /// is picked away from a bench ("UI Charms", "Bench Reminder").
    ///
    /// A run begins already sitting on Dirtmouth's bench, a way in that skips the game's own check, so the
    /// message used to wait for the first bench of the descent. It's asked for here instead. A Shell run
    /// begins with the hatching, so there it's the first bench the Knight sits on (after the Bloodbank
    /// notice: ShellLifeblood). Once shown, neither shows it again in that run
    /// (<see cref="GlobalSettings.CharmHintOnce"/>; off, the charm screen's reminder is the game's own).
    /// </summary>
    internal static class CharmHint
    {
        private static LocalSettings LS => BorrowedLightMod.LS;
        private static bool Ours => LS != null && LS.IsBorrowedLight;

        public static void Hook()
        {
            ModHooks.GetPlayerBoolHook += (name, orig) =>
                name == nameof(PlayerData.charmBenchMsg) && !orig && Ours && LS.CharmHintShown ? true : orig;
            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.charmBenchMsg) && value && Ours && !LS.CharmHintShown)
                {
                    LS.CharmHintShown = true;
                    BorrowedLightMod.Instance.Log($"Charm hint: shown at the bench in {GameManager.instance?.sceneName}; not again this run");
                }
                else if (name == nameof(PlayerData.atBench)) InstallOnCharmScreen();
                return value;
            };
        }

        public static void OnRoomEntered(string scene)
        {
            if (!Ours) return;
            InstallOnCharmScreen();
            if (scene == LoopChain.HubScene && !LS.CharmHintShown && !LS.ShellHatchDue && LS.LoopsCompleted == 0 && !LS.LoopActive)
                GameManager.instance.StartCoroutine(AtTheStart());
        }

        private static IEnumerator AtTheStart()
        {
            for (float t = 0f; t < 20f; t += Time.deltaTime)
            {
                if (!Ours || LS.CharmHintShown || GameManager.instance.sceneName != LoopChain.HubScene) yield break;
                PlayerData pd = PlayerData.instance;
                if (t > 2f && pd != null && !pd.atBench) yield break;   // up already: the next bench shows it
                if (t > 2f && GameManager.instance.gameState == GlobalEnums.GameState.PLAYING && ShowNow("the run's start")) yield break;
                yield return null;
            }
        }

        /// <summary>Puts the bench the Knight rests on in the state that shows the message. False if there's none, or it isn't due.</summary>
        internal static bool ShowNow(string why)
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !pd.atBench || pd.charmBenchMsg || (Ours && LS.CharmHintShown)) return false;
            PlayMakerFSM bench = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>()
                .FirstOrDefault(f => f != null && f.FsmName == "Bench Control" && f.ActiveStateName == "Resting");
            if (bench == null) return false;
            BorrowedLightMod.Instance.Log($"Charm hint: asked for at {bench.gameObject.name} ({why})");
            bench.SetState("Charm Prompt?");
            return true;
        }

        private static PlayMakerFSM installedOn;

        /// <summary>The charm screen lives with the game's cameras, made again after the main menu: put in once per screen.</summary>
        private static void InstallOnCharmScreen()
        {
            if (installedOn != null) return;
            try
            {
                Transform charms = GameCameras.instance?.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Charms" && t.parent != null && t.parent.name == "Inventory");
                PlayMakerFSM ui = charms?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "UI Charms");
                FsmState state = ui?.FsmStates.FirstOrDefault(st => st.Name == "Bench Reminder");
                if (state == null) return;
                installedOn = ui;
                var actions = state.Actions.ToList();
                var mine = new OnlyOnce();
                actions.Insert(0, mine);
                state.Actions = actions.ToArray();
                mine.Init(state);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Charm hint: couldn't reach the charm screen: {e.Message}"); }
        }

        /// <summary>First in "Bench Reminder": once the message has been shown this run, straight on without it.</summary>
        private sealed class OnlyOnce : FsmStateAction
        {
            public override void OnEnter()
            {
                if (Ours)
                {
                    // A run begun before 0.9.295 has no note of its own: the game's says whether a bench has shown it.
                    bool shown = LS.CharmHintShown || (PlayerData.instance != null && PlayerData.instance.charmBenchMsg);
                    LS.CharmHintShown = true;
                    if (shown && BorrowedLightMod.GS.CharmHintOnce) { Fsm.Event("FINISHED"); return; }
                }
                Finish();
            }
        }
    }
}

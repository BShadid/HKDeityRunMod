using System;
using System.Collections;
using System.Linq;
using HutongGames.PlayMaker;
using ItemChanger;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using ItemChanger.Internal;
using UnityEngine;

namespace DeityRun.Hub
{
    /// <summary>
    /// Makes a figure copy talkable, with our own lines in the game's dialogue box.
    ///
    /// First choice is the figure's own "npc_control" (its Listen prompt, turning the Knight to face
    /// it, taking and giving back control), with our lines added to its "Convo Start". Some figures'
    /// npc_control never gets going without the state machines they had at home (lost Salubra in
    /// 0.4.4 never answered), so a small watcher stands by: if Up is pressed next to the figure and
    /// npc_control doesn't start a conversation within a moment, the watcher holds the Knight still
    /// and plays the lines itself.
    /// </summary>
    internal static class Talk
    {
        public static void Make(GameObject fig, string name, Func<string> text, Action afterwards, bool once = false)
        {
            PlayMakerFSM control = fig.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "npc_control");
            FsmState convoStart = control != null ? control.GetState("Convo Start") : null;
            var watcher = fig.AddComponent<TalkWatcher>();
            watcher.Name = name;
            watcher.Text = text;
            watcher.Afterwards = afterwards;
            watcher.Control = convoStart != null ? control : null;
            watcher.Once = once;

            if (convoStart != null)
            {
                foreach (PlayMakerFSM f in fig.GetComponentsInChildren<PlayMakerFSM>(true))
                    if (f.FsmName == "Prompt") f.enabled = true;   // the Listen prompt
                convoStart.AddLastAction(new AsyncLambda(done =>
                {
                    watcher.Talking = true;
                    DialogueCenter.SendLoreMessage(text(), () =>
                    {
                        done();
                        watcher.Talking = false;
                        watcher.Finished();
                    }, TextType.LeftLore);
                }, "CONVO END"));
                control.enabled = true;
            }
        }
    }

    internal sealed class TalkWatcher : MonoBehaviour
    {
        public string Name;
        public Func<string> Text;
        public Action Afterwards;
        public PlayMakerFSM Control;
        public bool Talking;
        public bool Once;
        private bool spent;

        internal void Finished()
        {
            if (spent) return;
            if (Once) spent = true;
            Afterwards?.Invoke();
        }

        private bool waiting;
        private bool reported;

        private void Update()
        {
            if (Talking || waiting || spent) return;
            HeroController hero = HeroController.instance;
            if (hero == null || InputHandler.Instance == null) return;
            Vector3 d = hero.transform.position - transform.position;
            if (Mathf.Abs(d.x) > 2.5f || Mathf.Abs(d.y) > 3f) return;

            if (!reported)
            {
                reported = true;
                DeityRunMod.Instance.Log($"Talk: the Knight is next to {Name}; npc_control is {(Control == null ? "missing" : $"in state {Control.ActiveStateName}")}");
            }
            if (InputHandler.Instance.inputActions.up.WasPressed && hero.CanInput())
                StartCoroutine(UpPressed(hero));
        }

        private IEnumerator UpPressed(HeroController hero)
        {
            waiting = true;
            yield return new WaitForSeconds(0.35f);   // npc_control's turn first
            // npc_control answering takes control at once (then walks the Knight over before talking).
            if (Talking || !hero.CanInput()) { waiting = false; yield break; }

            DeityRunMod.Instance.Log($"Talk: {Name}'s npc_control didn't answer ({(Control == null ? "missing" : Control.ActiveStateName)}); talking without it");
            Talking = true;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
            if (transform.position.x > hero.transform.position.x) hero.FaceRight(); else hero.FaceLeft();
            DialogueCenter.SendLoreMessage(Text(), () =>
            {
                hero.StartAnimationControl();
                hero.RegainControl();
                Talking = false;
                Finished();
            }, TextType.LeftLore);
            waiting = false;
        }
    }
}

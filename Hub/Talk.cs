using System;
using System.Collections;
using System.Linq;
using HutongGames.PlayMaker;
using ItemChanger;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using ItemChanger.Internal;
using UnityEngine;

namespace BorrowedLight.Hub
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
        /// <summary>
        /// Shows a message box the player has to dismiss. The Knight is held still first, and the box
        /// only opens once every button is let go: a button still held from walking or talking would
        /// close it the moment it appeared (the market's message in 0.6.2).
        /// </summary>
        public static void Say(string text, TextType type = TextType.Lore, Vector3? faceTowards = null, Action afterwards = null)
        {
            HeroController hero = HeroController.instance;
            if (hero == null) { DialogueCenter.SendLoreMessage(text, () => afterwards?.Invoke(), type); return; }
            GameManager.instance.StartCoroutine(SayWhenReleased(hero, text, type, faceTowards, afterwards));
        }

        private static IEnumerator SayWhenReleased(HeroController hero, string text, TextType type, Vector3? faceTowards, Action afterwards)
        {
            string scene = GameManager.instance.sceneName;
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            bool held = false;

            // Hold the Knight still until every button is let go (a held button would close the box at
            // once), for at most 1.5 seconds. Control is taken again each frame: taking a hit hands it
            // back when the recoil ends, and in 0.6.7 a Knight mid-fight walked off through a door while
            // the message waited, so it only showed up later, somewhere else.
            float waited = 0f;
            while (true)
            {
                if (GameManager.instance.sceneName != scene || hero.cState.transitioning || hero.cState.dead)
                {
                    if (held) { hero.StartAnimationControl(); hero.RegainControl(); }
                    BorrowedLightMod.Instance.Log($"Talk: left {scene} before a message could show; dropped it");
                    yield break;
                }
                if (!hero.cState.recoiling && hero.acceptingInput)
                {
                    hero.RelinquishControl();
                    hero.StopAnimationControl();
                    hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
                    held = true;
                }
                if (held && rb != null) rb.velocity = new Vector2(0f, rb.velocity.y);

                waited += Time.unscaledDeltaTime;
                if (held && !hero.cState.recoiling && waited >= 0.25f && (!AnyHeld() || waited >= 1.5f)) break;
                if (!held && waited >= 5f)
                {
                    BorrowedLightMod.Instance.Log($"Talk: the Knight couldn't be held still (accepting input: {hero.acceptingInput}, recoiling: {hero.cState.recoiling}); showing the message anyway");
                    break;
                }
                yield return null;
            }

            if (faceTowards.HasValue)
            {
                if (faceTowards.Value.x > hero.transform.position.x) hero.FaceRight(); else hero.FaceLeft();
            }
            BorrowedLightMod.Instance.Log($"Talk: message shown in {scene} after {waited:0.00}s: \"{text.Split('<')[0]}\"");
            DialogueCenter.SendLoreMessage(text, () =>
            {
                hero.StartAnimationControl();
                hero.RegainControl();
                afterwards?.Invoke();
            }, type);
        }

        private static bool AnyHeld()
        {
            if (InputHandler.Instance == null) return false;
            HeroActions a = InputHandler.Instance.inputActions;
            return a.left.IsPressed || a.right.IsPressed || a.up.IsPressed || a.down.IsPressed
                || a.jump.IsPressed || a.attack.IsPressed || a.dash.IsPressed || a.cast.IsPressed
                || a.superDash.IsPressed || a.dreamNail.IsPressed || a.quickMap.IsPressed;
        }

        /// <summary>
        /// npc_control walks the Knight to a set distance from the figure before talking, so the two
        /// face each other; with the Knight on a ledge, that walk can go off it, out of the player's
        /// control (a Nailmaster's rescue in a loop room, 0.8.9). The walking states are emptied, so
        /// the conversation starts where the Knight stands; turning to face the figure stays.
        /// </summary>
        private static void StayPut(PlayMakerFSM control, string name)
        {
            if (control == null) return;
            foreach (string walk in new[] { "Move Hero Left", "Move Hero Right" })
            {
                FsmState state = control.GetState(walk);
                if (state == null) continue;
                // Emptied, a state moves on by FINISHED; one that waits for something else is left as it is.
                if (state.Transitions.Any(t => t.EventName == "FINISHED")) state.ClearActions();
                else BorrowedLightMod.Instance.LogWarn($"Talk: {name}'s {walk} moves on by {string.Join(", ", state.Transitions.Select(t => t.EventName))}, not FINISHED; left as it is");
            }
        }

        /// <param name="replace">Take out what the figure's own Convo Start does first (it starts the
        /// figure's own conversation, which for a shopkeeper opens the shop).</param>
        /// <param name="arrow">0.9.229: the "Listen" prompt is the game's floating arrow, put up by the
        /// watcher, not the figure's own Prompt machine (Iselda: a shopkeeper's prompt came from her
        /// shop region, switched off).</param>
        public static void Make(GameObject fig, string name, Func<string> text, Action afterwards, bool once = false, bool replace = false, bool arrow = false)
        {
            PlayMakerFSM control = fig.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "npc_control");
            FsmState convoStart = control != null ? control.GetState("Convo Start") : null;
            if (convoStart != null && replace) convoStart.ClearActions();
            StayPut(control, name);
            var watcher = fig.AddComponent<TalkWatcher>();
            watcher.Name = name;
            watcher.Text = text;
            watcher.Afterwards = afterwards;
            watcher.Control = convoStart != null ? control : null;
            watcher.Once = once;
            watcher.Arrow = arrow;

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
        private float nearFor;
        private bool raised;       // the prompt put up by this watcher, npc_control not doing it
        private PlayMakerFSM prompt;

        /// <summary>
        /// 0.9.226: when npc_control doesn't answer (lost Salubra), it doesn't raise the figure's
        /// Listen prompt either, so this does: a moment after the Knight comes close, if npc_control
        /// hasn't left Idle (or there is none), the Prompt machine is sent up; down again as the
        /// Knight walks off or the talk starts.
        /// </summary>
        public bool Arrow;
        private PromptMarker arrowShown;

        private void Prompt(bool up)
        {
            if (up == raised) return;
            if (prompt == null) prompt = GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Prompt");
            // 0.9.229: no Prompt machine (or asked for): the game's floating arrow, over the head.
            if (Arrow || prompt == null)
            {
                if (up)
                {
                    if (prompt != null && (prompt.ActiveStateName == "Up" || prompt.ActiveStateName == "Go Up") && prompt.FsmStates.Any(s => s.Name == "Down")) prompt.SetState("Down");
                    arrowShown = PromptArrow.Show(gameObject, PromptArrow.OverHead(gameObject), "Listen");
                    if (!arrowLogged)
                    {
                        arrowLogged = true;
                        BorrowedLightMod.Instance.Log($"Talk: {Name}'s Listen arrow {(arrowShown != null ? "raised" : "missing (no prompt prefab)")} ({(prompt == null ? "no Prompt machine" : "in place of its Prompt machine")})");
                    }
                }
                else PromptArrow.Hide(ref arrowShown);
                raised = up;
                return;
            }
            prompt.enabled = true;
            string target = up ? "Go Up" : "Down";
            if (!prompt.FsmStates.Any(s => s.Name == target)) return;
            string was = prompt.ActiveStateName;
            if (up || was == "Up" || was == "Go Up") prompt.SetState(target);
            if (up && !raised) BorrowedLightMod.Instance.Log($"Talk: {Name}'s Listen prompt raised by hand (npc_control {(Control == null ? "missing" : Control.ActiveStateName)}; the prompt was in {was})");
            raised = up;
        }

        private bool arrowLogged;

        private bool ControlAnswering() => Control != null && Control.ActiveStateName != "Idle" && Control.ActiveStateName != "Init";

        private void OnDisable() => Prompt(false);

        private void Update()
        {
            if (Talking || waiting || spent) { nearFor = 0f; Prompt(false); return; }
            HeroController hero = HeroController.instance;
            if (hero == null || InputHandler.Instance == null) return;
            Vector3 d = hero.transform.position - transform.position;
            if (Mathf.Abs(d.x) > 2.5f || Mathf.Abs(d.y) > 3f) { nearFor = 0f; Prompt(false); return; }
            nearFor += Time.deltaTime;
            if (nearFor > 0.3f) Prompt((Arrow || !ControlAnswering()) && hero.CanInput());

            if (!reported)
            {
                reported = true;
                BorrowedLightMod.Instance.Log($"Talk: the Knight is next to {Name}; npc_control is {(Control == null ? "missing" : $"in state {Control.ActiveStateName}")}");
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

            BorrowedLightMod.Instance.Log($"Talk: {Name}'s npc_control didn't answer ({(Control == null ? "missing" : Control.ActiveStateName)}); talking without it");
            Talking = true;
            Talk.Say(Text(), TextType.LeftLore, transform.position, () =>
            {
                Talking = false;
                Finished();
            });
            waiting = false;
        }
    }
}

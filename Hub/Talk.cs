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
            if (layoutLogs < 3) { layoutLogs++; GameManager.instance.StartCoroutine(LogLayout(type)); }
            if (type == TextType.Lore) GameManager.instance.StartCoroutine(CentreLore());
            DialogueCenter.SendLoreMessage(text, () =>
            {
                UncentreLore();
                hero.StartAnimationControl();
                hero.RegainControl();
                afterwards?.Invoke();
            }, type);
        }

        private static IEnumerator Then(IEnumerator before, Action then)
        {
            yield return before;
            then();
        }

        private static int layoutLogs;

        private static TMPro.TextMeshPro centred;
        private static Vector4 marginWas;

        private static TMPro.TextMeshPro DialogueText() => Resources.FindObjectsOfTypeAll<TMPro.TextMeshPro>()
            .FirstOrDefault(t => t != null && t.gameObject.activeInHierarchy && t.name == "Text" && t.transform.parent != null && t.transform.parent.name == "DialogueManager");

        /// <summary>
        /// 0.9.264: a centred (Lore) message's text sat right of the box's middle (the end-of-course box,
        /// about 95 px at 1080p): the text's area isn't centred under the box, which is centred on the
        /// screen. The area is narrowed on one side by margin so its middle meets the HUD camera's, for
        /// this message only; UncentreLore puts the margin back when the box closes.
        /// </summary>
        private static int centreSession;

        private static IEnumerator CentreLore()
        {
            yield return new WaitForSecondsRealtime(0.05f);
            TMPro.TextMeshPro tmp = DialogueText();
            Camera cam = GameCameras.instance != null ? typeof(GameCameras).GetField("hudCamera")?.GetValue(GameCameras.instance) as Camera : null;
            if (tmp == null || cam == null) { BorrowedLightMod.Instance.Log($"Talk: couldn't centre the box's text ({(tmp == null ? "no text" : "no HUD camera")})"); yield break; }
            UncentreLore();
            int session = ++centreSession;
            yield return CentrePage(tmp, cam);
            // 0.9.279 (user: the end-of-course box's second page sat too far left): each page is centred on
            // its own; the first page's margin was kept for the next.
            int page = tmp.pageToDisplay;
            while (session == centreSession && tmp != null && tmp.gameObject.activeInHierarchy)
            {
                yield return new WaitForSecondsRealtime(0.05f);
                if (tmp == null || session != centreSession) yield break;
                if (tmp.pageToDisplay == page) continue;
                page = tmp.pageToDisplay;
                if (centred != null) { centred.margin = marginWas; centred = null; }
                yield return CentrePage(tmp, cam);
            }
        }

        private static IEnumerator CentrePage(TMPro.TextMeshPro tmp, Camera cam)
        {
            // 0.9.267: measured by the letters themselves. 0.9.264 measured the text's area, which was only
            // 0.10 off; the letters sat about 1.6 units right of the screen's middle all the same (the
            // end-of-course box in the 0.9.266 run), and the "fix" moved them further right.
            // 0.9.268: the box types its text out, so the letters may not be laid out yet: tried for up to 1 s.
            float? before = GlyphMiddle(tmp);
            for (int tries = 0; before == null && tries < 20; tries++)
            {
                yield return new WaitForSecondsRealtime(0.05f);
                before = GlyphMiddle(tmp);
            }
            if (before == null) { BorrowedLightMod.Instance.Log($"Talk: a centred message had no letters to measure ({tmp.textInfo?.characterCount ?? 0} characters, page {tmp.pageToDisplay})"); yield break; }
            float off = before.Value - cam.transform.position.x;              // world units, right of the screen's middle
            float scale = Mathf.Abs(tmp.transform.lossyScale.x) > 0.0001f ? Mathf.Abs(tmp.transform.lossyScale.x) : 1f;
            float local = off / scale;
            if (Mathf.Abs(local) < 0.05f) yield break;
            centred = tmp;
            marginWas = tmp.margin;
            Vector4 m = marginWas;
            if (local > 0f) m.z += 2f * local; else m.x += -2f * local;   // narrow the far side: the letters move by `local`
            tmp.margin = m;
            float? after = GlyphMiddle(tmp);
            if (!centreLogged)
            {
                centreLogged = true;
                BorrowedLightMod.Instance.Log($"Talk: a centred message's letters were {off:0.00} units off the screen's middle (camera x {cam.transform.position.x:0.00}); " +
                    $"margin {marginWas} -> {m}; now {(after != null ? (after.Value - cam.transform.position.x).ToString("0.00") : "?")} off");
            }
        }

        /// <summary>The middle, in world x, of the letters on the page shown: each line's left and right edges, averaged.</summary>
        private static float? GlyphMiddle(TMPro.TextMeshPro tmp)
        {
            try
            {
                tmp.ForceMeshUpdate();
                TMPro.TMP_TextInfo info = tmp.textInfo;
                int page = Mathf.Max(0, tmp.pageToDisplay - 1);
                var mids = new System.Collections.Generic.List<float>();
                for (int l = 0; l < info.lineCount; l++)
                {
                    TMPro.TMP_LineInfo li = info.lineInfo[l];
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (int i = li.firstCharacterIndex; i <= li.lastCharacterIndex && i < info.characterCount; i++)
                    {
                        TMPro.TMP_CharacterInfo c = info.characterInfo[i];
                        // Not isVisible: letters the box hasn't typed out yet read as invisible, though they're laid out.
                        if (char.IsWhiteSpace(c.character) || c.character == '\u200B' || c.pageNumber != page) continue;
                        if (c.topRight.x <= c.bottomLeft.x) continue;
                        lo = Mathf.Min(lo, c.bottomLeft.x);
                        hi = Mathf.Max(hi, c.topRight.x);
                    }
                    if (hi > lo) mids.Add(tmp.transform.TransformPoint(new Vector3((lo + hi) / 2f, 0f, 0f)).x);
                }
                return mids.Count > 0 ? mids.Average() : (float?)null;
            }
            catch { return null; }
        }

        private static bool centreLogged;

        private static void UncentreLore()
        {
            centreSession++;
            if (centred != null) centred.margin = marginWas;
            centred = null;
        }

        /// <summary>
        /// 0.9.248: how the dialogue box laid the text out (Quirrel's first line, and Myla's before,
        /// looked indented): its alignment and margins, the text's first characters, and where each of
        /// the first lines starts. Logged for the first three messages of a session.
        /// </summary>
        private static IEnumerator LogLayout(TextType type)
        {
            yield return new WaitForSecondsRealtime(0.8f);
            TMPro.TextMeshPro tmp = Resources.FindObjectsOfTypeAll<TMPro.TextMeshPro>()
                .FirstOrDefault(t => t != null && t.gameObject.activeInHierarchy && t.name == "Text" && t.transform.parent != null && t.transform.parent.name == "DialogueManager");
            if (tmp == null) { BorrowedLightMod.Instance.Log("Talk: the dialogue box's text wasn't found to measure"); yield break; }
            try
            {
                tmp.ForceMeshUpdate();
                TMPro.TMP_TextInfo info = tmp.textInfo;
                string raw = tmp.text ?? "";
                string firsts = string.Join(" ", raw.Take(4).Select(ch => $"U+{(int)ch:X4}").ToArray());
                var lines = new System.Collections.Generic.List<string>();
                for (int l = 0; l < Mathf.Min(3, info.lineCount); l++)
                {
                    TMPro.TMP_LineInfo li = info.lineInfo[l];
                    int f = Mathf.Clamp(li.firstVisibleCharacterIndex, 0, info.characterCount - 1);
                    TMPro.TMP_CharacterInfo c = info.characterInfo[f];
                    lines.Add($"line {l + 1} starts '{c.character}' at x {c.bottomLeft.x:0.00} (first char index {li.firstCharacterIndex}, first visible {li.firstVisibleCharacterIndex})");
                }
                BorrowedLightMod.Instance.Log($"Talk: the dialogue box's layout ({type}): alignment {tmp.alignment}, margin {tmp.margin}, page {tmp.pageToDisplay}, " +
                    $"text starts {firsts}; " + string.Join("; ", lines.ToArray()));
            }
            catch (Exception e) { BorrowedLightMod.Instance.Log($"Talk: couldn't measure the dialogue box: {e.Message}"); }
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
        /// <param name="first">0.10.15: something the Knight does before the words, once they've stopped and turned to the figure
        /// (the training voucher taken out). Null, or returning null: straight to the words.</param>
        public static void Make(GameObject fig, string name, Func<string> text, Action afterwards, bool once = false, bool replace = false, bool arrow = false, Func<IEnumerator> first = null)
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
            watcher.First = first;
            watcher.Arrow = arrow;

            if (convoStart != null)
            {
                foreach (PlayMakerFSM f in fig.GetComponentsInChildren<PlayMakerFSM>(true))
                    if (f.FsmName == "Prompt") f.enabled = true;   // the Listen prompt
                convoStart.AddLastAction(new AsyncLambda(done =>
                {
                    watcher.Talking = true;
                    void Words() => DialogueCenter.SendLoreMessage(text(), () =>
                    {
                        done();
                        watcher.Talking = false;
                        watcher.Finished();
                    }, TextType.LeftLore);
                    IEnumerator before = first?.Invoke();
                    if (before == null) Words(); else GameManager.instance.StartCoroutine(Then(before, Words));
                }, "CONVO END"));
                control.enabled = true;
            }
        }
    }

    internal sealed class TalkWatcher : MonoBehaviour
    {
        public Func<IEnumerator> First;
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
            if (!up && arrowShown != null) { PromptArrow.Hide(ref arrowShown); raised = false; return; }
            if (prompt == null) prompt = GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Prompt");
            // 0.9.229: no Prompt machine (or asked for): the game's floating arrow, over the head.
            // 0.9.261: also whenever this watcher raises it by hand (npc_control not answering): lost
            // Salubra's own Prompt machine was sent up (0.9.226) but never showed, so the arrow, which
            // is drawn by us and proven on Iselda, takes its place.
            if (Arrow || prompt == null || ByHand)
            {
                if (up)
                {
                    if (prompt != null && (prompt.ActiveStateName == "Up" || prompt.ActiveStateName == "Go Up") && prompt.FsmStates.Any(s => s.Name == "Down")) prompt.SetState("Down");
                    arrowShown = PromptArrow.Show(gameObject, PromptArrow.OverHead(gameObject), "Listen");
                    if (!arrowLogged)
                    {
                        arrowLogged = true;
                        BorrowedLightMod.Instance.Log($"Talk: {Name}'s Listen arrow {(arrowShown != null ? "raised" : "missing (no prompt prefab)")} ({(prompt == null ? "no Prompt machine" : "in place of its Prompt machine")}; npc_control {(Control == null ? "missing" : Control.ActiveStateName)})");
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

        /// <summary>The prompt is only ever raised here when npc_control isn't answering.</summary>
        private bool ByHand => !ControlAnswering();

        private bool ControlAnswering() => Control != null && Control.ActiveStateName != "Idle" && Control.ActiveStateName != "Init";

        private bool answered;     // its own machine has raised its prompt here: it can be left to it
        private float idleFor;
        private Collider2D zone;
        private bool zoneSought;

        /// <summary>
        /// 0.9.299 (user: a second Listen on Divine, only at one exact distance): this watcher's reach (2.5 either
        /// side) runs a little past the zone where Divine's own machine answers (2.1 to her left), so between the
        /// two it raised an arrow of its own. A figure with a zone of its own is only stood in for with the Knight
        /// inside that zone, after its machine has had time to start (it waits a second in "Init"), and
        /// never once it has been seen to answer.
        /// </summary>
        private bool OwnPromptOverdue(HeroController hero)
        {
            if (answered) return false;
            if (Control == null || !Control.enabled) return true;
            if (!zoneSought) { zoneSought = true; zone = GetComponents<Collider2D>().FirstOrDefault(c => c.isTrigger && c.bounds.size.x >= 2f); }
            if (zone == null || !zone.enabled) return true;
            Collider2D knight = hero.GetComponent<Collider2D>();
            bool inside = knight != null && zone.bounds.min.x <= knight.bounds.max.x && zone.bounds.max.x >= knight.bounds.min.x;
            idleFor = inside ? idleFor + Time.deltaTime : 0f;
            return idleFor > (Control.ActiveStateName == "Idle" ? 0.3f : 2.5f);
        }

        private void OnDisable() => Prompt(false);

        private void Update()
        {
            if (Control != null && Control.ActiveStateName == "In Range") answered = true;
            if (Talking || waiting || spent) { nearFor = 0f; Prompt(false); return; }
            HeroController hero = HeroController.instance;
            if (hero == null || InputHandler.Instance == null) return;
            Vector3 d = hero.transform.position - transform.position;
            if (Mathf.Abs(d.x) > 2.5f || Mathf.Abs(d.y) > 3f) { nearFor = 0f; Prompt(false); return; }
            nearFor += Time.deltaTime;
            if (nearFor > 0.3f) Prompt((Arrow || (!ControlAnswering() && OwnPromptOverdue(hero))) && hero.CanInput());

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
            IEnumerator before = First?.Invoke();
            if (before != null) yield return before;
            Talk.Say(Text(), TextType.LeftLore, transform.position, () =>
            {
                Talking = false;
                Finished();
            });
            waiting = false;
        }
    }
}

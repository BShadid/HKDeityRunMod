using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using ItemChanger.Extensions;
using ItemChanger.FsmStateActions;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// 0.10.7 (user): at the far end of the quiet room, before the dream begins, the game's own Yes/No box asks
    /// whether the Knight is ready. A guardian's fight starts when the player chooses to start it; this gives a
    /// dream the same.
    ///
    /// The way out is shut by an unseen wall a step inside it, and its trigger is off. The Knight standing at the
    /// wall is asked. Yes: the wall goes, and the way out's own trigger is called, so they leave as through any
    /// other. No: they're free, and are asked again once they've walked away and come back.
    /// </summary>
    internal sealed class DreamDoorstep : MonoBehaviour
    {
        private const float Inside = 1f;      // from the room's edge to the wall
        private const float Reach = 1.8f;     // from the wall: near enough to be asked
        private const float Leave = 3.5f;     // from the wall: far enough to be asked again

        private static DreamDoorstep here;
        private static PlayMakerFSM listening;   // the Yes/No box's machine, once it tells us its answers

        private TransitionPoint gate;
        private Collider2D trigger;
        private GameObject wall;
        private float face;       // the wall's near side
        private bool rightward;   // the way out is at the room's right end
        private bool armed = true, asking, leaving;
        private bool? answer;

        /// <summary>The quiet room has been entered in a descent that ends in a dream (after its exits were set).</summary>
        public static void OnRoomEntered(string scene)
        {
            if (!BorrowedLightMod.GS.DreamAsks) return;
            TransitionPoint far = FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => SceneObjects.IsLive(t.gameObject, scene)
                && LoopChain.TryGetTarget(scene, t.gameObject.name, out Gate to) && to.Scene == LoopChain.GuardianScene);
            Collider2D c = far != null ? far.GetComponent<Collider2D>() : null;
            if (c == null || !c.enabled)
            {
                BorrowedLightMod.Instance.LogWarn($"Doorstep: no way into the dream found in {scene}; it isn't asked about");
                return;
            }
            var go = new GameObject("BorrowedLight Dream Doorstep");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, far.gameObject.scene);
            go.AddComponent<DreamDoorstep>().Set(far, c);
        }

        private void Set(TransitionPoint far, Collider2D c)
        {
            here = this;
            gate = far;
            trigger = c;
            Bounds b = c.bounds;   // before it's switched off: then it has none
            rightward = far.gameObject.name.StartsWith("right");
            face = rightward ? b.min.x - Inside : b.max.x + Inside;
            c.enabled = false;

            wall = new GameObject("BorrowedLight Dream Doorstep Wall") { layer = 8 };   // ground, to the Knight
            wall.transform.SetParent(transform, false);
            wall.transform.position = new Vector3(face + (rightward ? 0.5f : -0.5f), b.min.y + 9f, 0f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 20f);
            wall.AddComponent<NonSlider>();   // nothing there to cling to
            BorrowedLightMod.Instance.Log($"Doorstep: {far.gameObject.scene.name}[{far.gameObject.name}] asks before the dream (at x {face:0.0})");
        }

        private void OnDestroy() { if (here == this) here = null; }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            GameManager gm = GameManager.instance;
            if (hero == null || gm == null || leaving || wall == null) return;
            if (asking)
            {
                if (answer.HasValue) StartCoroutine(Answered(hero, answer.Value));
                return;
            }
            float away = rightward ? face - hero.transform.position.x : hero.transform.position.x - face;
            if (away > Leave) armed = true;
            if (!armed || away > Reach || gm.isPaused || hero.cState.transitioning || !hero.cState.onGround || hero.cState.dashing
                || !hero.acceptingInput || hero.controlReqlinquished || Hud.InventoryShowing()) return;
            Ask(hero);
        }

        private void Ask(HeroController hero)
        {
            armed = false;
            answer = null;
            try
            {
                Listen();
                hero.RelinquishControl();
                hero.StopAnimationControl();
                hero.GetComponent<tk2dSpriteAnimator>()?.Play("Idle");
                asking = true;
                ItemChanger.Util.YNUtil.OpenYNDialogue(gameObject, BorrowedLightMod.GS.DreamAskText.Replace("<br>", "\n"), true);
                BorrowedLightMod.Instance.Log("Doorstep: the Knight is asked");
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Doorstep: the Yes/No box couldn't open ({e.Message}); the way is open without asking");
                asking = false;
                Free(hero);
                Open();
            }
        }

        /// <summary>The box tells whoever asked by an event to a machine of theirs; there's none here, so it's overheard at its source.</summary>
        private static void Listen()
        {
            GameObject box = FsmVariables.GlobalVariables.FindFsmGameObject("DialogueManager")?.Value;
            PlayMakerFSM yn = box.transform.Find("Text YN").GetComponents<PlayMakerFSM>().First(f => f.FsmName == "Dialogue Page Control");
            if (yn == listening) return;
            foreach (string name in new[] { "Yes", "No", "Hero Damaged" })   // struck meanwhile, the box shuts without an answer: no
            {
                bool yes = name == "Yes";
                yn.FsmStates.First(s => s.Name == name).AddFirstAction(new Lambda(() =>
                {
                    if (here != null && here.asking && yn.FsmVariables.GetFsmGameObject("Requester").Value == here.gameObject) here.answer = yes;
                }));
            }
            listening = yn;
        }

        private IEnumerator Answered(HeroController hero, bool yes)
        {
            leaving = true;   // nothing more to look at until this is done
            PlayMakerFSM.BroadcastEvent("BOX DOWN YN");
            yield return new WaitForSeconds(0.3f);
            asking = false;
            answer = null;
            Free(hero);
            BorrowedLightMod.Instance.Log($"Doorstep: {(yes ? "yes; into the dream" : "no; asked again once they've stepped away")}");
            if (!yes) { leaving = false; yield break; }

            Destroy(wall);
            yield return null;
            try
            {
                typeof(TransitionPoint).GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Invoke(gate, new object[] { hero.GetComponent<Collider2D>() });
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Doorstep: couldn't send the Knight on ({(e.InnerException ?? e).Message}); the way is open to walk"); }
            // Still here a moment later: the way out as it was, to be walked through.
            yield return new WaitForSeconds(1.5f);
            if (!hero.cState.transitioning) Open();
        }

        private void Open()
        {
            leaving = true;
            if (wall != null) Destroy(wall);
            if (trigger != null) trigger.enabled = true;
        }

        private static void Free(HeroController hero)
        {
            hero.StartAnimationControl();
            hero.RegainControl();
        }
    }
}

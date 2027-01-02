using System.Collections;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// Full control back on the way home. Desolate Diving out of Dung Defender's arena (0.8.4) left
    /// the Knight half stuck in the dive in Dirtmouth for a while: the spell's state machine was still
    /// mid-dive. When the loop's report closes (or, if the report couldn't be made, once the Knight
    /// lands), the spells' state machine goes back to idle, gravity, collision and damage come back,
    /// and control is handed back: the same clean-up DebugMod does after loading a save state.
    /// </summary>
    internal static class ControlRestore
    {
        /// <summary>Waits for the Knight to land in Dirtmouth, then restores control.</summary>
        public static void AfterArriving() => GameManager.instance.StartCoroutine(WhenLanded());

        private static IEnumerator WhenLanded()
        {
            float waited = 0f;
            while (waited < 6f)
            {
                HeroController h = HeroController.instance;
                if (h != null && !h.cState.transitioning && h.cState.onGround) break;
                waited += Time.deltaTime;
                yield return null;
            }
            yield return new WaitForSeconds(0.3f);
            Restore("arriving home");
        }

        /// <summary>
        /// Arriving home: a dive carried out of a guardian's arena through its floor (Dung Defender's,
        /// 0.8.4 and again in 0.9.17) kept the Knight in the spell for a couple of seconds after landing.
        /// For the first two seconds in Dirtmouth, any spell still under way is set back to idle at
        /// once, without waiting for the loop's report.
        /// </summary>
        public static void CancelDiveOnArrival()
        {
            GameManager.instance.StartCoroutine(CancelDive());
            GameManager.instance.StartCoroutine(LandHome());
        }

        // ---- 0.9.188: landed, but the Knight doesn't know it ----
        // Diving out through Dung Defender's floor, the Knight comes up into Dirtmouth through the well's
        // gate and walks off on their own for seconds, out of control, until the report's restore: the
        // log after it read "state airborne" with them standing on the street. The game ends an entry
        // when the Knight lands, and that landing was never registered. For the first 10 seconds home:
        // standing on solid ground, not moving up or down, yet taken as airborne, entering, or not
        // taking input, for 0.4 s, and they're landed by hand (the controller's own BackOnGround) and
        // given control back, with what they were doing logged.

        private static IEnumerator LandHome()
        {
            float still = 0f;
            for (float t = 0f; t < 10f; t += Time.deltaTime)
            {
                yield return null;
                HeroController hero = HeroController.instance;
                GameManager gm = GameManager.instance;
                if (hero == null || gm == null || gm.sceneName != LoopChain.HubScene || gm.isPaused || Time.timeSinceLevelLoad < 1.5f
                    || Run.BenchWaking.Active || PlayerData.instance != null && PlayerData.instance.atBench) { still = 0f; continue; }   // 0.10.7: on the bench, the bench has them
                Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                Collider2D body = hero.GetComponent<Collider2D>();
                if (rb == null || body == null) continue;
                Bounds b = body.bounds;
                bool solid = Physics2D.BoxCast(b.center, new Vector2(b.size.x * 0.8f, 0.1f), 0f, Vector2.down, b.extents.y + 0.12f, 1 << 8).collider != null;
                string state = Get(hero, "hero_state")?.ToString();
                bool unsure = !hero.cState.onGround || state == "airborne" || hero.cState.transitioning || !hero.acceptingInput;
                still = solid && Mathf.Abs(rb.velocity.y) < 0.5f && unsure ? still + Time.deltaTime : 0f;
                if (still < 0.4f) continue;
                BorrowedLightMod.Instance.Log($"Control: home, standing on the street but not landed ({t:0.00}s in; on the ground {hero.cState.onGround}, " +
                    $"speed {rb.velocity.x:0.0},{rb.velocity.y:0.0}; {StateLine(hero)}); landed by hand");   // 0.9.196: the machine dump dropped: this is the usual way home now, every loop
                rb.velocity = new Vector2(0f, rb.velocity.y);
                try { typeof(HeroController).GetMethod("BackOnGround", Any, null, System.Type.EmptyTypes, null)?.Invoke(hero, null); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Control: the controller's own landing failed: {e.Message}"); }
                if (hero.cState.transitioning)
                {
                    hero.cState.transitioning = false;
                    try { typeof(HeroController).GetMethod("FinishedEnteringScene", Any)?.Invoke(hero, new object[] { true, false }); }
                    catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Control: couldn't finish the entry: {e.Message}"); }
                }
                Restore("landing home");
                yield break;
            }
        }

        private static IEnumerator CancelDive()
        {
            bool logged = false;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                yield return null;
                HeroController hero = HeroController.instance;
                if (hero == null) continue;
                PlayMakerFSM spell = Fsm(hero, "Spell Control");
                if (spell == null || spell.ActiveStateName == "Inactive") continue;
                if (!logged)
                {
                    logged = true;
                    BorrowedLightMod.Instance.Log($"Control: arrived home mid-{spell.ActiveStateName} ({t:0.00}s in, transitioning: {hero.cState.transitioning}); spells set back to idle");
                }
                spell.SetState("Inactive");
                hero.AffectedByGravity(true);
                Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.isKinematic = false;
                    if (rb.gravityScale < 0.1f) rb.gravityScale = 0.79f;
                }
                if (!hero.cState.transitioning && !Run.BenchWaking.Active)
                {
                    hero.StartAnimationControl();
                    hero.RegainControl();
                }
            }
        }

        private static PlayMakerFSM Fsm(HeroController hero, string name)
        {
            foreach (PlayMakerFSM f in hero.GetComponents<PlayMakerFSM>()) if (f.FsmName == name) return f;
            return null;
        }

        public static void Restore(string when)
        {
            HeroController hero = HeroController.instance;
            if (hero == null || Run.BenchWaking.Active) return;
            try
            {
                PlayMakerFSM spell = Fsm(hero, "Spell Control");
                Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                string spellState = spell != null ? spell.ActiveStateName : "none";
                bool stuck = (spell != null && spellState != "Inactive") || (rb != null && (rb.isKinematic || rb.gravityScale < 0.1f))
                    || hero.cState.invulnerable || !hero.acceptingInput;
                if (stuck)
                    BorrowedLightMod.Instance.Log($"Control: restored after {when} (spells: {spellState}, accepting input: {hero.acceptingInput}, " +
                        $"gravity: {(rb != null ? rb.gravityScale.ToString("0.00") : "?")}, kinematic: {rb != null && rb.isKinematic}, invulnerable: {hero.cState.invulnerable})");

                if (spell != null && spellState != "Inactive") spell.SetState("Inactive");
                hero.AffectedByGravity(true);
                if (rb != null)
                {
                    rb.isKinematic = false;
                    if (rb.gravityScale < 0.1f) rb.gravityScale = 0.79f;
                }
                hero.cState.invulnerable = false;
                PlayMakerFSM roar = Fsm(hero, "Roar Lock");
                HutongGames.PlayMaker.FsmBool noRoar = roar != null ? roar.FsmVariables.FindFsmBool("No Roar") : null;
                if (noRoar != null) noRoar.Value = false;
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogWarn($"Control: couldn't fully reset after {when}: {e.Message}");
            }
            hero.StartAnimationControl();
            hero.RegainControl();
            Unstick(hero, when);
            GameManager.instance.StartCoroutine(Watch(when));
        }

        // ---- 0.9.165: what RegainControl alone doesn't undo ----
        // Diving out of Dung Defender's arena still left the Knight without control in Dirtmouth after
        // the report closed, though control had been handed back. Setting the dive's state machine
        // straight to idle skips its own ending, which clears the dive from the Knight's state.

        private const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;

        private static object Get(object o, string name) => o?.GetType().GetField(name, Any)?.GetValue(o) ?? o?.GetType().GetProperty(name, Any)?.GetValue(o, null);

        /// <summary>The dive's and spells' marks on the Knight cleared, their state set to idle, input accepted.</summary>
        private static void Unstick(HeroController hero, string when)
        {
            try
            {
                foreach (string mark in new[] { "spellQuake", "casting", "castRecoiling", "freezeCharge", "transitioning" })
                {
                    if (mark == "transitioning" && hero.cState.transitioning && Time.timeSinceLevelLoad < 3f) continue;   // a real entry under way
                    var f = typeof(HeroControllerStates).GetField(mark, Any);
                    if (f != null && f.FieldType == typeof(bool) && (bool)f.GetValue(hero.cState)) f.SetValue(hero.cState, false);
                }
                var state = typeof(HeroController).GetField("hero_state", Any);
                if (state != null && state.GetValue(hero)?.ToString() == "no_input")
                    state.SetValue(hero, System.Enum.Parse(state.FieldType, "idle"));
                InputHandler ih = InputHandler.Instance;
                ih?.GetType().GetMethod("StartAcceptingInput", Any, null, System.Type.EmptyTypes, null)?.Invoke(ih, null);
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Control: couldn't clear the dive after {when}: {e.Message}"); }
        }

        /// <summary>
        /// The game taking control for itself (0.9.221): going through a door, a scene changing, or a
        /// figure nearby talking (its npc_control past Idle and In Range).
        /// </summary>
        private static bool TakenOnPurpose(HeroController hero, out string by)
        {
            by = null;
            if (hero.cState.transitioning || GameManager.instance.gameState != GlobalEnums.GameState.PLAYING) { by = "a scene change"; return true; }
            Vector2 at = hero.transform.position;
            foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>())
            {
                if (!tp.isADoor) continue;
                Collider2D c = tp.GetComponent<Collider2D>();
                if (c == null) continue;
                Bounds near = c.bounds;
                near.Expand(1f);   // Expand changes the copy in place (it returns nothing)
                if (near.Contains(new Vector3(at.x, at.y, near.center.z))) { by = $"the door {tp.name}"; return true; }
            }
            foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>())
            {
                if (f.FsmName != "npc_control" || Vector2.Distance(f.transform.position, at) > 8f) continue;
                string st = f.ActiveStateName;
                if (st != null && st != "Idle" && st != "In Range" && st != "Init" && st != "Inert" && st != "Off") { by = $"{f.gameObject.name} talking ({st})"; return true; }
            }
            return false;
        }

        internal static string StateLine(HeroController hero)
        {
            PlayMakerFSM spell = Fsm(hero, "Spell Control");
            InputHandler ih = InputHandler.Instance;
            return $"accepting input {hero.acceptingInput}, relinquished {Get(hero, "controlReqlinquished")}, state {Get(hero, "hero_state")}, " +
                $"transitioning {hero.cState.transitioning}, dive {Get(hero.cState, "spellQuake")}, spells {spell?.ActiveStateName ?? "none"}, " +
                $"input handler {Get(ih, "acceptingInput")}, paused {GameManager.instance?.isPaused}";
        }

        /// <summary>
        /// For four seconds after control is handed back, if it's been taken again with nothing
        /// paused, it's handed back again (once logged, with what the Knight's state was).
        /// </summary>
        /// <summary>Something of the mod's own is holding the Knight on purpose (a prompt): the watch leaves them be.</summary>
        public static bool Holding;

        /// <summary>
        /// No pausing while one of the game's big item cards is up (0.11.23, user: the pause menu lay under it). The game does the same for
        /// its own, by this flag; a card shown from outside its scenes has to. Call what's given back when the card has been closed: always to allowed
        /// again, never to what it was, which can be somebody else's hold that has ended meanwhile.
        /// </summary>
        internal static System.Action NoPause()
        {
            PlayerData pd = PlayerData.instance;
            if (pd != null) pd.disablePause = true;
            return () => { if (PlayerData.instance != null) PlayerData.instance.disablePause = false; };
        }

        private static IEnumerator Watch(string when)
        {
            bool logged = false;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : null;
            for (float t = 0f; t < 4f; t += 0.25f)
            {
                yield return new WaitForSeconds(0.25f);
                HeroController hero = HeroController.instance;
                if (hero == null || GameManager.instance == null || GameManager.instance.isPaused || Holding) continue;
                // 0.9.221: gone through a door already, the watch is over (it handed control back as
                // the Knight went into Bretta's house, and they walked straight back out).
                if (GameManager.instance.sceneName != scene) yield break;
                bool relinquished = Get(hero, "controlReqlinquished") is bool b && b;
                if (hero.acceptingInput && !relinquished) continue;
                if (TakenOnPurpose(hero, out string by))
                {
                    BorrowedLightMod.Instance.Log($"Control: taken {t + 0.25f:0.00}s after {when} by {by}; left be");
                    yield break;
                }
                if (!logged)
                {
                    logged = true;
                    BorrowedLightMod.Instance.Log($"Control: taken again {t + 0.25f:0.00}s after {when} ({StateLine(hero)}); handed back");
                }
                PlayMakerFSM spell = Fsm(hero, "Spell Control");
                if (spell != null && spell.ActiveStateName != "Inactive") spell.SetState("Inactive");
                Unstick(hero, when);
                hero.StartAnimationControl();
                hero.RegainControl();
            }
            HeroController h = HeroController.instance;
            if (h != null) BorrowedLightMod.Instance.Log($"Control: 4s after {when}: {StateLine(h)}");
        }
    }
}

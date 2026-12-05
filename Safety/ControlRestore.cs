using System.Collections;
using UnityEngine;

namespace DeityRun.Safety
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

        private static PlayMakerFSM Fsm(HeroController hero, string name)
        {
            foreach (PlayMakerFSM f in hero.GetComponents<PlayMakerFSM>()) if (f.FsmName == name) return f;
            return null;
        }

        public static void Restore(string when)
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            try
            {
                PlayMakerFSM spell = Fsm(hero, "Spell Control");
                Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                string spellState = spell != null ? spell.ActiveStateName : "none";
                bool stuck = (spell != null && spellState != "Inactive") || (rb != null && (rb.isKinematic || rb.gravityScale < 0.1f))
                    || hero.cState.invulnerable || !hero.acceptingInput;
                if (stuck)
                    DeityRunMod.Instance.Log($"Control: restored after {when} (spells: {spellState}, accepting input: {hero.acceptingInput}, " +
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
                DeityRunMod.Instance.LogWarn($"Control: couldn't fully reset after {when}: {e.Message}");
            }
            hero.StartAnimationControl();
            hero.RegainControl();
        }
    }
}

using System;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Hesitation (0.9.144), the Blade's own tithe: each focus in a descent costs more soul than the
    /// last. The first costs the usual 33; each one healed after it costs
    /// <see cref="GlobalSettings.HesitationStep"/> (11, a mask's worth) more, up to a full soul
    /// vessel: 33, 44, 55, 66, 77, 88, then 99 for every focus after. Dirtmouth's focus is the
    /// usual price; a new descent starts again at 33.
    ///
    /// The price lives in two places, both set: the focus machine asks the save's
    /// <c>focusMP_amount</c> whether there's soul enough to begin (its "Can Focus?" state), and the
    /// Knight's controller drains that much before the heal lands. The controller's copy is only
    /// changed between focuses, never while it drains (lowered mid-drain, it would never finish).
    /// A focus is counted as it heals (the machine entering "Focus Heal" or, with Shape of Unn,
    /// "Focus Heal 2"); a focus held on into another heal counts each.
    /// </summary>
    internal sealed class Hesitation : MonoBehaviour
    {
        private const int BaseCost = 33;
        private HeroController hero;
        private PlayMakerFSM spells;
        private string lastState;
        private FieldInfo heroCost, heroDraining;
        private int heroCostSet = -1, sinceSet;
        private bool fieldsLogged;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Hesitation");
            DontDestroyOnLoad(go);
            go.AddComponent<Hesitation>();
            Modding.ModHooks.GetPlayerIntHook += (name, orig) =>
                name == nameof(PlayerData.focusMP_amount) && InForce ? Cost(orig) : orig;
        }

        /// <summary>The tithe on, in a descent.</summary>
        public static bool InForce
        {
            get
            {
                LocalSettings ls = BorrowedLightMod.LS;
                return ls != null && ls.LoopActive && Tithes.IsOn(Tithes.Hesitation);
            }
        }

        /// <summary>Focuses healed this descent (a save from another descent reads 0).</summary>
        public static int Focuses
        {
            get
            {
                LocalSettings ls = BorrowedLightMod.LS;
                return ls != null && ls.HesitationLoop == ls.LoopsCompleted + 1 ? ls.HesitationFocuses : 0;
            }
        }

        /// <summary>The next focus's price: the usual one, more by a step for each healed this descent, at most a full vessel.</summary>
        public static int Cost(int usual)
        {
            int full = PlayerData.instance != null && PlayerData.instance.maxMP > 0 ? PlayerData.instance.maxMP : 99;
            int start = usual > 0 ? usual : BaseCost;
            return Mathf.Min(full, start + BorrowedLightMod.GS.HesitationStep * Focuses);
        }

        /// <summary>A new descent: the price starts over.</summary>
        public static void OnLoopStart(int loop)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null) return;
            ls.HesitationLoop = loop;
            ls.HesitationFocuses = 0;
        }

        /// <summary>For the Blessing page: what the next focus costs.</summary>
        public static string Summary()
        {
            if (!Tithes.IsOn(Tithes.Hesitation)) return null;
            if (!InForce) return "Hesitation: focus costs the usual 33 soul until the next descent";
            int n = Focuses;
            return $"Hesitation: {n} focus{(n == 1 ? "" : "es")} this descent; the next costs {Cost(BaseCost)} soul";
        }

        private void Update()
        {
            HeroController hc = HeroController.instance;
            if (hc == null) return;
            if (hc != hero)
            {
                hero = hc;
                spells = null;
                lastState = null;
                heroCostSet = -1;
                Type t = typeof(HeroController);
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                heroCost = t.GetField("focusMP_amount", any);
                heroDraining = t.GetField("drainMP", any);
                if (!fieldsLogged)
                {
                    fieldsLogged = true;
                    if (heroCost == null || heroDraining == null)
                        BorrowedLightMod.Instance.LogWarn($"Hesitation: the Knight's controller has no {(heroCost == null ? "focusMP_amount" : "drainMP")}; " +
                            "only the focus machine's check is raised, so a focus may still heal for 33");
                }
            }

            CountHeals();
            SetControllerCost();
        }

        /// <summary>A heal landing from a focus, in a descent with the tithe on: one more.</summary>
        private void CountHeals()
        {
            if (spells == null)
            {
                foreach (PlayMakerFSM f in hero.GetComponents<PlayMakerFSM>())
                    if (f.FsmName == "Spell Control") { spells = f; break; }
                if (spells == null) return;
            }
            string state = spells.ActiveStateName;
            if (state == lastState) return;
            lastState = state;
            if (state != "Focus Heal" && state != "Focus Heal 2") return;
            if (!InForce) return;

            LocalSettings ls = BorrowedLightMod.LS;
            int loop = ls.LoopsCompleted + 1;
            if (ls.HesitationLoop != loop) { ls.HesitationLoop = loop; ls.HesitationFocuses = 0; }
            int paid = Cost(BaseCost);
            ls.HesitationFocuses++;
            BorrowedLightMod.Instance.Log($"Hesitation: focus {ls.HesitationFocuses} this descent cost {paid} soul; the next costs {Cost(BaseCost)}");
        }

        /// <summary>The controller drains the price before healing: kept at it, but never changed mid-drain.</summary>
        private void SetControllerCost()
        {
            if (heroCost == null) return;
            if (heroDraining != null && heroDraining.GetValue(hero) is bool draining && draining) return;
            int want = InForce ? Cost(BaseCost) : PlayerData.instance != null ? Math.Max(1, PlayerData.instance.focusMP_amount) : BaseCost;
            if (want == heroCostSet && ++sinceSet < 30) return;   // re-asserted twice a second, in case the game re-reads it
            sinceSet = 0;
            if (heroCost.FieldType == typeof(int)) heroCost.SetValue(hero, want);
            else if (heroCost.FieldType == typeof(float)) heroCost.SetValue(hero, (float)want);
            heroCostSet = want;
        }
    }
}

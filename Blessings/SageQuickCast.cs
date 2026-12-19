using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Sage's left favor, Quickened (0.9.203; it replaced Learned, which made 1-notch spell and
    /// soul charms free): spells cast <see cref="GlobalSettings.SageCastSpeed"/> (30%) faster, so a
    /// Sage short on nail speed makes it up in spell damage over time.
    ///
    /// A cast's length lives in the Knight's "Spell Control" machine: the waits in its casting
    /// states and the Knight's animations those states play (and wait out). While the favor is in
    /// force, each casting state's own waits (a set time, not a shared variable) are shortened and
    /// its clips play faster by the same share; Focus is left alone (that's healing, not a spell).
    /// The casting states are those named for a spell: Fireball (Vengeful Spirit, Shade Soul),
    /// Quake/Q2 (Desolate Dive, Descending Dark) and Scream (Howling Wraiths, Abyss Shriek), and
    /// the shared "Spell End". What was found is logged once (`Sage: quick casting: …`). A dive's
    /// fall is its own speed, not a wait, so it falls as fast as ever; its wind-up and landing
    /// quicken.
    /// </summary>
    internal sealed class SageQuickCast : MonoBehaviour
    {
        private static readonly string[] CastWords = { "Fireball", "Quake", "Q1", "Q2", "Scream", "Spell End" };

        private PlayMakerFSM spells;
        private float applied = 0f;   // the share applied now (0: the game's own)
        private readonly Dictionary<FsmFloat, float> baseWaits = new Dictionary<FsmFloat, float>();
        private readonly Dictionary<tk2dSpriteAnimationClip, float> baseFps = new Dictionary<tk2dSpriteAnimationClip, float>();
        private bool logged;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Sage Quick Cast");
            DontDestroyOnLoad(go);
            go.AddComponent<SageQuickCast>();
        }

        public static bool Active =>
            BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Sage" && BlessingRules.LeftFavor;

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            if (spells == null || spells.gameObject != hero.gameObject)
            {
                // A new Knight: its machine starts at the game's own timings. The clips are shared,
                // so put them back before forgetting them.
                SetClips(1f);
                spells = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spell Control");
                baseWaits.Clear();
                applied = 0f;
                if (spells == null) return;
                Find(hero);
            }
            float want = Active ? Mathf.Clamp(BorrowedLightMod.GS.SageCastSpeed, 0f, 3f) : 0f;
            if (Mathf.Approximately(want, applied)) return;
            // Not mid-cast: a wait shortened while it runs could end it oddly.
            if (spells.ActiveStateName != null && IsCast(spells.ActiveStateName)) return;
            Apply(want);
        }

        private static bool IsCast(string state) =>
            state.IndexOf("Focus", StringComparison.OrdinalIgnoreCase) < 0
            && CastWords.Any(w => state.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);

        private void Find(HeroController hero)
        {
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            var waits = new List<string>();
            var shared = new List<string>();
            var clips = new HashSet<string>();
            foreach (FsmState state in spells.FsmStates.Where(s => IsCast(s.Name)))
            {
                FsmStateAction[] actions;
                try { actions = state.Actions; } catch { continue; }
                if (actions == null) continue;
                foreach (FsmStateAction a in actions)
                {
                    if (a == null) continue;
                    if (a is HutongGames.PlayMaker.Actions.Wait w && w.time != null)
                    {
                        if (w.time.UseVariable) shared.Add($"{state.Name} ({w.time.Name})");
                        else if (!baseWaits.ContainsKey(w.time)) { baseWaits[w.time] = w.time.Value; waits.Add($"{state.Name} {w.time.Value:0.###}s"); }
                    }
                    // Any action naming one of the Knight's clips (tk2d play actions keep it in "clipName").
                    FieldInfo f = a.GetType().GetField("clipName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (f != null && f.GetValue(a) is FsmString name && !string.IsNullOrEmpty(name.Value)) clips.Add(name.Value);
                }
            }
            baseFps.Clear();
            if (anim != null)
                foreach (string n in clips)
                {
                    tk2dSpriteAnimationClip c = anim.GetClipByName(n);
                    if (c != null && !baseFps.ContainsKey(c)) baseFps[c] = c.fps;
                }
            if (!logged)
            {
                logged = true;
                BorrowedLightMod.Instance.Scout($"Sage: quick casting: waits {(waits.Count == 0 ? "none" : string.Join(", ", waits))}" +
                    $"{(shared.Count > 0 ? $"; left alone (shared variables): {string.Join(", ", shared)}" : "")}; " +
                    $"clips {(baseFps.Count == 0 ? "none" : string.Join(", ", baseFps.Select(kv => $"{kv.Key.name} {kv.Value:0.#} fps")))}" +
                    $"{(clips.Count > baseFps.Count ? $" (not on the Knight: {string.Join(", ", clips.Where(n => anim == null || anim.GetClipByName(n) == null))})" : "")}");
            }
        }

        private void Apply(float share)
        {
            float k = 1f + share;
            foreach (var kv in baseWaits) kv.Key.Value = kv.Value / k;
            SetClips(k);
            applied = share;
            BorrowedLightMod.Instance.Log(share > 0f
                ? $"Sage: Quickened: spells cast {share * 100:0}% faster ({baseWaits.Count} waits shortened, {baseFps.Count} clips sped up)"
                : "Sage: spells cast at their own speed");
        }

        private void SetClips(float k)
        {
            foreach (var kv in baseFps)
                if (kv.Key != null) kv.Key.fps = kv.Value * k;
        }
    }
}

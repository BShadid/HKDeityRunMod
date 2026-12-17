using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Scouting for the blessings' own tithes still to build (0.9.116), logged in a Borrowed Light run:
    ///
    /// - Heavy Carapace (the Shell): every loaded sound with "step" in its name, as new ones load
    ///   room by room, and the Knight's own sound sources (footsteps, landings, wall-sliding).
    /// - Heavy Carapace and Copper Nail (the Sage): the Knight's movement and attack timings
    ///   (HeroController's run, walk and jump speeds, attack duration and cooldown).
    /// - Copper Nail: the Knight's attack objects (the slashes), for recolouring the nail.
    /// - Hesitation (the Blade): the Knight's focus, in its "Spell Control" machine (its costs).
    ///
    /// The Knight's parts are logged once a session, in the first room; the sounds in any room
    /// that loads new ones.
    /// </summary>
    internal static class TitheScout
    {
        private static bool heroDone;
        private static readonly HashSet<string> stepsSeen = new HashSet<string>();

        public static void OnRoomEntered(string scene)
        {
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;
            Steps(scene);
            if (heroDone || HeroController.instance == null) return;
            heroDone = true;
            try { Hero(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Tithe scouting: {e.Message}"); }
        }

        private static void Steps(string scene)
        {
            var fresh = Resources.FindObjectsOfTypeAll<AudioClip>()
                .Where(c => c != null && c.name.IndexOf("step", StringComparison.OrdinalIgnoreCase) >= 0 && stepsSeen.Add(c.name))
                .Select(c => $"{c.name} ({c.length:0.00}s)").OrderBy(n => n).ToList();
            if (fresh.Count > 0) BorrowedLightMod.Instance.Log($"Carapace scouting: \"step\" sounds new in {scene}: {string.Join(", ", fresh)}");
        }

        private static void Hero()
        {
            HeroController hc = HeroController.instance;
            var lines = new List<string> { "Tithe scouting: the Knight" };

            const BindingFlags pub = BindingFlags.Instance | BindingFlags.Public;
            string[] moves = { "SPEED", "JUMP", "ATTACK", "DASH", "FALL", "WALK", "RUN", "RECOIL" };
            lines.Add("  HeroController timings: " + string.Join(", ", typeof(HeroController).GetFields(pub)
                .Where(f => (f.FieldType == typeof(float) || f.FieldType == typeof(int)) && f.Name == f.Name.ToUpperInvariant() && moves.Any(m => f.Name.Contains(m)))
                .Select(f => $"{f.Name}={f.GetValue(hc)}")));

            HeroAudioController audio = hc.GetComponent<HeroAudioController>();
            if (audio != null)
            {
                lines.Add("  HeroAudioController: " + string.Join(", ", typeof(HeroAudioController).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(f => typeof(AudioSource).IsAssignableFrom(f.FieldType))
                    .Select(f => { var s = f.GetValue(audio) as AudioSource; return $"{f.Name}={(s != null && s.clip != null ? $"{s.clip.name} (vol {s.volume:0.##}, pitch {s.pitch:0.##})" : "none")}"; })));
                lines.Add("  its methods: " + string.Join(", ", typeof(HeroAudioController).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly).Select(m => m.Name).Distinct()));
            }
            foreach (AudioSource s in hc.GetComponentsInChildren<AudioSource>(true))
                lines.Add($"  sound source {s.gameObject.name}: {(s.clip != null ? s.clip.name : "no clip")}");

            Transform attacks = hc.transform.Find("Attacks");
            if (attacks != null)
                foreach (Transform t in attacks)
                    lines.Add($"  attack {t.name}: {string.Join(", ", t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name))}" +
                        (t.GetComponent<tk2dSpriteAnimator>()?.Library != null ? $"; animations {t.GetComponent<tk2dSpriteAnimator>().Library.name}" : "") +
                        (t.GetComponent<Renderer>()?.sharedMaterial != null ? $"; material {t.GetComponent<Renderer>().sharedMaterial.name} ({t.GetComponent<Renderer>().sharedMaterial.shader?.name})" : ""));

            PlayMakerFSM spells = hc.gameObject.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spell Control");
            if (spells != null)
            {
                FsmVariables v = spells.FsmVariables;
                lines.Add($"  Spell Control variables: {string.Join(", ", v.IntVariables.Select(x => $"{x.Name}={x.Value}").Concat(v.FloatVariables.Select(x => $"{x.Name}={x.Value:0.###}")))}");
                foreach (FsmState state in spells.FsmStates.Where(s => s.Name.IndexOf("Focus", StringComparison.OrdinalIgnoreCase) >= 0
                    || s.Name.IndexOf("MP", StringComparison.Ordinal) >= 0 || s.Name.IndexOf("Heal", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    lines.Add($"    state \"{state.Name}\" -> {string.Join(", ", state.Transitions.Select(t => $"{t.EventName}: {t.ToState}"))}");
                    for (int i = 0; i < state.Actions.Length; i++)
                        if (state.Actions[i] != null) lines.Add($"      #{i} {Blessings.CharmScreenScout.Describe(state.Actions[i])}");
                }
            }
            BorrowedLightMod.Instance.Log(string.Join("\n", lines));
        }
    }
}

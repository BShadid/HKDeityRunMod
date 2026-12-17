using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Scouting for Devouring Swarm (0.9.101), the Brood's own tithe: before hatchlings can bite
    /// instead of bursting, sleep when starved and wake again, and before Grimmchild can drop a
    /// level, their own state machines must be known. The first time each companion (a Glowing Womb
    /// hatchling, Grimmchild, a weaverling) is seen in a Borrowed Light run, everything about it is logged
    /// once: its machines' variables, states, transitions and actions, its animations, and its
    /// sounds. So are the loaded sounds named for biting or eating. Mitosis twins aren't scouted.
    /// From 0.9.102 also the game's own scripts on each (their settings and method names: the
    /// hatchling's mind is a script), Grimmchild's flameball, and Divine's eating sound.
    /// </summary>
    internal static class SwarmScout
    {
        private static readonly string[] Kinds = { "Knight Hatchling", "Grimmchild", "Weaverling", "Grimmball" };

        // ---- Divine's eating, for the children's bite (0.9.102) ----

        /// <summary>
        /// Divine eating ("Divine_eat_01"), the bite the children will make when they feed. She lives
        /// in her own tent (Grimm_Divine), so she's loaded at start-up for her sounds; where she
        /// stands in it isn't known, so a few paths are tried. The sound found is kept here.
        /// </summary>
        public static AudioClip EatClip;
        private const string DivineScene = "Grimm_Divine";
        private static readonly string[] DivinePaths = { "Divine NPC", "_NPCs/Divine NPC" };

        public static List<(string, string)> PreloadNames() => DivinePaths.Select(p => (DivineScene, p)).ToList();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            string from = null;
            if (preloaded != null && preloaded.TryGetValue(DivineScene, out var objects))
                from = DivinePaths.FirstOrDefault(p => objects.TryGetValue(p, out GameObject go) && go != null);
            var divine = Resources.FindObjectsOfTypeAll<AudioClip>()
                .Where(c => c != null && c.name.IndexOf("divine", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            EatClip = divine.FirstOrDefault(c => c.name.Equals("Divine_eat_01", StringComparison.OrdinalIgnoreCase))
                ?? divine.FirstOrDefault(c => c.name.IndexOf("eat", StringComparison.OrdinalIgnoreCase) >= 0);
            BorrowedLightMod.Instance.Log($"Swarm: Divine {(from != null ? $"kept from {DivineScene}/{from}" : $"not found in {DivineScene} (tried {string.Join(", ", DivinePaths)})")}; " +
                $"her sounds: {(divine.Count == 0 ? "none" : string.Join(", ", divine.Select(c => $"{c.name} ({c.length:0.0}s)").Distinct()))}; " +
                $"the bite: {(EatClip != null ? EatClip.name : "none found")}");
        }
        private static readonly HashSet<string> done = new HashSet<string>();
        private static float nextLook;
        private static bool soundsDone;

        public static void Hook() => Modding.ModHooks.HeroUpdateHook += Look;

        private static void Look()
        {
            if (!BorrowedLightMod.GS.ScoutSwarm || done.Count >= Kinds.Length) return;
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 1f;
            try
            {
                foreach (PlayMakerFSM fsm in UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>())
                {
                    GameObject go = fsm.gameObject;
                    string kind = Kinds.FirstOrDefault(k => go.name.StartsWith(k, StringComparison.Ordinal));
                    if (kind == null || done.Contains(kind) || go.GetComponentInParent<BroodMitosis.Twin>() != null) continue;
                    done.Add(kind);
                    Scout(kind, go);
                }
                if (!soundsDone && done.Count > 0) { soundsDone = true; Sounds(); }
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm scouting: {e.Message}"); }
        }

        internal static void Scout(string kind, GameObject go)
        {
            var lines = new List<string> { $"Swarm scouting: {kind} ({go.name}, in {go.scene.name}, scale {go.transform.localScale})" };
            foreach (Component c in go.GetComponents<Component>())
                if (c != null) lines.Add($"  component {c.GetType().Name}");
            foreach (Transform child in go.transform)
                lines.Add($"  child {child.name} [{string.Join(", ", child.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name))}]");

            // The game's own scripts on it (0.9.102): the hatchling's mind is KnightHatchling, a script,
            // not a state machine, so its settings and its parts' names are logged.
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                Type t = mb.GetType();
                string ns = t.Namespace ?? "";
                if (mb is PlayMakerFSM || ns.StartsWith("UnityEngine") || ns.StartsWith("HutongGames") || t.Name.StartsWith("tk2d") || t.Name.StartsWith("PlayMaker")) continue;
                const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                var fields = t.GetFields(all).Select(f =>
                {
                    object v;
                    try { v = f.GetValue(mb); } catch { v = "?"; }
                    string shown = v is UnityEngine.Object o ? (o != null ? o.name : "none") : v is System.Collections.ICollection col && !(v is string) ? $"[{col.Count}]" : v?.ToString() ?? "null";
                    return $"{f.Name}: {f.FieldType.Name} = {shown}";
                });
                var methods = t.GetMethods(all).Where(m => !m.IsSpecialName).Select(m => m.Name).Distinct();
                lines.Add($"  script {t.Name} on {mb.gameObject.name}: {string.Join("; ", fields)}");
                lines.Add($"    its methods: {string.Join(", ", methods)}");
            }

            tk2dSpriteAnimator anim = go.GetComponent<tk2dSpriteAnimator>();
            if (anim?.Library != null)
                lines.Add($"  animations ({anim.Library.name}): {string.Join(", ", anim.Library.clips.Where(c => c != null && !string.IsNullOrEmpty(c.name)).Select(c => $"{c.name} {c.frames?.Length ?? 0}f"))}");

            foreach (PlayMakerFSM fsm in go.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                lines.Add($"  machine \"{fsm.FsmName}\" on {fsm.gameObject.name}, now in \"{fsm.ActiveStateName}\"");
                FsmVariables v = fsm.FsmVariables;
                lines.Add($"    variables: {string.Join(", ", v.IntVariables.Select(x => $"{x.Name}={x.Value}").Concat(v.FloatVariables.Select(x => $"{x.Name}={x.Value:0.##}")).Concat(v.BoolVariables.Select(x => $"{x.Name}={x.Value}")).Concat(v.StringVariables.Select(x => $"{x.Name}=\"{x.Value}\"")).Concat(v.GameObjectVariables.Select(x => $"{x.Name}={(x.Value != null ? x.Value.name : "none")}")))}");
                lines.Add($"    global transitions: {string.Join(", ", fsm.FsmGlobalTransitions.Select(t => $"{t.EventName} -> {t.ToState}"))}");
                foreach (FsmState state in fsm.FsmStates)
                {
                    lines.Add($"    state \"{state.Name}\" -> {string.Join(", ", state.Transitions.Select(t => $"{t.EventName}: {t.ToState}"))}");
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    for (int i = 0; i < actions.Length; i++)
                        if (actions[i] != null) lines.Add($"      #{i} {CharmScreenScout.Describe(actions[i])}");
                }
            }
            foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>(true))
                lines.Add($"  audio on {a.gameObject.name}: {(a.clip != null ? a.clip.name : "no clip")}");
            BorrowedLightMod.Instance.Log(string.Join("\n", lines));
        }

        /// <summary>The loaded sounds that could be a bite, for the hatchlings' feeding.</summary>
        private static void Sounds()
        {
            string[] words = { "bite", "chomp", "eat", "munch", "crunch", "hatchling", "grimmchild" };
            var found = Resources.FindObjectsOfTypeAll<AudioClip>()
                .Where(c => c != null && words.Any(w => c.name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0))
                .Select(c => $"{c.name} ({c.length:0.0}s)").Distinct().OrderBy(n => n).ToList();
            BorrowedLightMod.Instance.Log($"Swarm scouting: loaded sounds for biting: {(found.Count == 0 ? "none" : string.Join(", ", found))}");
        }
    }
}

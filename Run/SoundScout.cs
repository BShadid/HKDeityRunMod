using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Finding a sound by ear (0.9.35): for the Shade's entrance, the thunder-like crack as Soul
    /// Master is revealed. In the rooms named in ScoutSoundsIn (Soul Master's: Ruins1_24, and
    /// Godhome's GG_Soul_Master), in any save:
    ///   - a second after entering, every sound the room's objects can play is listed with the
    ///     object's path (and the machine state that plays it), which is what preloading it needs;
    ///   - then, for ScoutSoundsFor seconds, every sound as it starts is logged with the time since
    ///     entering: a state of a machine moving to one that plays a sound, or a sound source
    ///     starting a clip (effects that bring their own).
    /// Hear the sound, note roughly when, and the log names it.
    ///
    /// 0.9.36: 0.9.35 heard only the Knight. Soul Master lives in a scene loaded on top of his room
    /// (Ruins1_24_boss), which the first listing skipped and which loads later; and the game's
    /// one-shot sounds don't show on a sound source at all. So machines are now looked for again
    /// every 1.5 s, in every loaded scene (the Knight's own left out), each state that plays a sound
    /// is watched, and looping sources (music) are logged too.
    /// </summary>
    internal sealed class SoundScout : MonoBehaviour
    {
        private static SoundScout instance;

        private string scene;
        private float enteredAt;
        private float nextLook;
        // Machines whose states play sounds: the state each was in at the last look.
        private readonly Dictionary<PlayMakerFSM, Dictionary<string, List<string>>> soundStates = new Dictionary<PlayMakerFSM, Dictionary<string, List<string>>>();
        private readonly Dictionary<PlayMakerFSM, string> lastState = new Dictionary<PlayMakerFSM, string>();
        private readonly Dictionary<int, (AudioClip clip, float time)> sources = new Dictionary<int, (AudioClip, float)>();
        private readonly HashSet<PlayMakerFSM> looked = new HashSet<PlayMakerFSM>();
        private float nextMachines;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Sound Scout");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SoundScout>();
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => instance.Enter(to.name);
        }

        private static bool Wanted(string s) =>
            (BorrowedLightMod.GS.ScoutSoundsIn ?? "").Split(',').Select(x => x.Trim()).Any(x => x.Length > 0 && x == s);

        private void Enter(string s)
        {
            soundStates.Clear();
            lastState.Clear();
            sources.Clear();
            looked.Clear();
            nextMachines = 0f;
            scene = Wanted(s) ? s : null;
            enteredAt = Time.unscaledTime;
            if (scene != null) StartCoroutine(ListLater(s));
        }

        private float Since => Time.unscaledTime - enteredAt;

        private IEnumerator ListLater(string s)
        {
            yield return new WaitForSeconds(1f);
            if (scene != s) yield break;
            var lines = new List<string>();
            foreach (PlayMakerFSM fsm in Resources.FindObjectsOfTypeAll<PlayMakerFSM>())
            {
                if (fsm == null || fsm.gameObject.scene.name == null || !fsm.gameObject.scene.name.StartsWith(s)) continue;
                var states = new Dictionary<string, List<string>>();
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    foreach (FsmStateAction action in actions)
                    {
                        if (action == null) continue;
                        foreach (AudioClip c in ClipsIn(action))
                        {
                            if (!states.TryGetValue(state.Name, out var list)) states[state.Name] = list = new List<string>();
                            if (!list.Contains(c.name)) list.Add(c.name);
                            lines.Add($"{Path(fsm.transform)} ({fsm.gameObject.scene.name}) \"{fsm.FsmName}\" {state.Name}: {c.name}");
                        }
                    }
                }
                looked.Add(fsm);
                if (states.Count > 0) soundStates[fsm] = states;
            }
            foreach (AudioSource a in Resources.FindObjectsOfTypeAll<AudioSource>())
                if (a != null && a.gameObject.scene.name != null && a.gameObject.scene.name.StartsWith(s) && a.clip != null)
                    lines.Add($"{Path(a.transform)} (its own sound source{(a.playOnAwake ? ", plays as it appears" : "")}): {a.clip.name}");
            foreach (MonoBehaviour mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (mb == null || mb is PlayMakerFSM || mb.gameObject.scene.name == null || !mb.gameObject.scene.name.StartsWith(s)) continue;
                foreach (FieldInfo f in mb.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    object v;
                    try { v = f.GetValue(mb); } catch { continue; }
                    if (v is AudioClip c && c != null) lines.Add($"{Path(mb.transform)} ({mb.GetType().Name}.{f.Name}): {c.name}");
                    else if (v is AudioClip[] arr) foreach (AudioClip x in arr) if (x != null) lines.Add($"{Path(mb.transform)} ({mb.GetType().Name}.{f.Name}): {x.name}");
                }
            }
            BorrowedLightMod.Instance.Log($"Sound scouting in {s}: {lines.Distinct().Count()} sounds its objects can play:\n    " + string.Join("\n    ", lines.Distinct()));
            BorrowedLightMod.Instance.Log($"Sound scouting in {s}: listening for {BorrowedLightMod.GS.ScoutSoundsFor:0} s from entering; each sound is logged as it starts");
        }

        /// <summary>Machines that turned up since the last look (a scene loaded on top, things spawned), in any scene.</summary>
        private void LookForMachines()
        {
            var lines = new List<string>();
            foreach (PlayMakerFSM fsm in FindObjectsOfType<PlayMakerFSM>())
            {
                if (fsm == null || !looked.Add(fsm)) continue;
                string path = Path(fsm.transform);
                if (path.StartsWith("Knight")) continue;   // the Knight's own: heard everywhere
                var states = new Dictionary<string, List<string>>();
                foreach (FsmState state in fsm.FsmStates)
                {
                    FsmStateAction[] actions;
                    try { actions = state.Actions; } catch { continue; }
                    if (actions == null) continue;
                    foreach (FsmStateAction action in actions)
                    {
                        if (action == null) continue;
                        foreach (AudioClip c in ClipsIn(action))
                        {
                            if (!states.TryGetValue(state.Name, out var list)) states[state.Name] = list = new List<string>();
                            if (!list.Contains(c.name)) list.Add(c.name);
                        }
                    }
                }
                if (states.Count == 0) continue;
                soundStates[fsm] = states;
                lastState[fsm] = fsm.ActiveStateName;
                lines.Add($"{path} ({fsm.gameObject.scene.name}) \"{fsm.FsmName}\": " +
                    string.Join("; ", states.Select(kv => $"{kv.Key}: {string.Join(", ", kv.Value)}")));
            }
            if (lines.Count > 0)
                BorrowedLightMod.Instance.Log($"Sound scouting: {Since:0.00} s: machines with sounds found:\n    " + string.Join("\n    ", lines));
        }

        private static IEnumerable<AudioClip> ClipsIn(FsmStateAction action)
        {
            foreach (FieldInfo f in action.GetType().GetFields())
            {
                object v;
                try { v = f.GetValue(action); } catch { continue; }
                switch (v)
                {
                    case AudioClip c when c != null: yield return c; break;
                    case FsmObject fo when fo.Value is AudioClip fc: yield return fc; break;
                    case FsmObject[] arr: foreach (FsmObject a in arr) if (a?.Value is AudioClip ac) yield return ac; break;
                    case AudioClip[] carr: foreach (AudioClip c in carr) if (c != null) yield return c; break;
                }
            }
        }

        private void Update()
        {
            if (scene == null || GameManager.instance == null || GameManager.instance.sceneName != scene) return;
            if (Since > BorrowedLightMod.GS.ScoutSoundsFor || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.03f;
            if (Time.unscaledTime >= nextMachines)
            {
                nextMachines = Time.unscaledTime + 1.5f;
                LookForMachines();
            }

            foreach (var kv in soundStates)
            {
                PlayMakerFSM fsm = kv.Key;
                if (fsm == null) continue;
                string now = fsm.ActiveStateName;
                if (lastState.TryGetValue(fsm, out string was) && was == now) continue;
                lastState[fsm] = now;
                if (now != null && kv.Value.TryGetValue(now, out List<string> clips))
                    BorrowedLightMod.Instance.Log($"Sound scouting: {Since:0.00} s: {Path(fsm.transform)} ({fsm.gameObject.scene.name}) \"{fsm.FsmName}\" entered {now}: {string.Join(", ", clips)}");
            }

            foreach (AudioSource a in FindObjectsOfType<AudioSource>())
            {
                if (a == null || !a.isPlaying || a.clip == null) continue;
                int id = a.GetInstanceID();
                bool fresh = !sources.TryGetValue(id, out var seen) || seen.clip != a.clip || a.time < seen.time;
                sources[id] = (a.clip, a.time);
                if (fresh)
                    BorrowedLightMod.Instance.Log($"Sound scouting: {Since:0.00} s: {a.clip.name}{(a.loop ? " (looping)" : "")} from {Path(a.transform)} ({a.gameObject.scene.name})");
            }
        }

        private static string Path(Transform t) => t.parent == null ? t.name : $"{Path(t.parent)}/{t.name}";
    }
}

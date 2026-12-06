using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeityRun.Run
{
    /// <summary>Small changes to rooms and saved room state for a Deity Run.</summary>
    internal static class RoomTweaks
    {
        /// <summary>
        /// Geo rocks come back between loops. The game remembers each broken rock (and how many hits
        /// a rock has left) in the save's scene data; forgetting those makes every rock whole again
        /// the next time its room loads (DebugMod's "Refresh Scene Data" clears the same list).
        /// </summary>
        public static void RespawnGeoRocks()
        {
            try
            {
                SceneData data = SceneData.instance;
                if (data == null) { DeityRunMod.Instance.LogWarn("Geo rocks: no scene data"); return; }
                int before = data.geoRocks.Count;
                data.geoRocks = data.geoRocks.Where(r => r.sceneName == LoopChain.HubScene).ToList();
                DeityRunMod.Instance.Log($"Geo rocks: {before - data.geoRocks.Count} broken or chipped rocks made whole for the next loop");
            }
            catch (System.Exception e)
            {
                DeityRunMod.Instance.LogError($"Geo rocks: couldn't reset them: {e.Message}");
            }
        }

        /// <summary>
        /// The Mantis tribe bows to a Knight who has beaten the Mantis Lords (the game's
        /// defeatedMantisLords flag), and stops fighting. In a run they're only a guardian for one
        /// loop: from the next loop on, mantises fight again. The guardian never repeats, so the
        /// Lords themselves aren't met again.
        /// </summary>
        public static void ResetMantisRespect()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !pd.GetBool("defeatedMantisLords")) return;
            pd.SetBool("defeatedMantisLords", false);
            DeityRunMod.Instance.Log("Mantis respect forgotten: mantises fight again from the next loop");
        }

        // ---- Voices from rooms nobody's in ----

        /// <summary>
        /// Salubra laughs from behind her door in Crossroads_04 when the Knight comes near. In a run
        /// she's never home (she's lost, or rescued to the market), so the laugh is switched off.
        /// </summary>
        private const string SalubraOutside = "Crossroads_04";

        /// <summary>
        /// Dung Defender calls out from the Waterways next to his arena. He's only there in the loop
        /// he's the guardian; in any other loop his voice is switched off.
        /// </summary>
        private static readonly string[] DungDefenderNearby = { "Waterways_02" };
        private const string DungDefenderArena = "Waterways_05";

        private static readonly HashSet<string> loggedRooms = new HashSet<string>();

        // ---- Hornet in Greenpath ----

        /// <summary>
        /// Hornet waits in several Greenpath rooms and runs off when the Knight comes in, once per
        /// room. In a run she's seen only in Fungus1_02, the first room she's met in, where she runs
        /// off through left1 (loop 1 always passes it, with a branch behind that exit). Everywhere else
        /// in Greenpath her appearance is switched off as the room loads, and marked done in the save.
        /// Anything of hers that can be hit (her fight) and the guardians' rooms are left alone.
        /// </summary>
        private const string HornetFirstSeen = "Fungus1_02";

        public static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
            {
                try { if (DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun) SendHornetAhead(scene); }
                catch (System.Exception e) { DeityRunMod.Instance.LogWarn($"Hornet in {scene.name}: {e.Message}"); }
            };
        }

        private static void SendHornetAhead(UnityEngine.SceneManagement.Scene scene)
        {
            string name = scene.name;
            if (!name.StartsWith("Fungus1_") || name.StartsWith(HornetFirstSeen) || Generation.GuardianPool.Scenes.Contains(name)
                || Generation.GuardianPool.Scenes.Any(g => name.StartsWith(g + "_"))) return;
            var gone = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    if (!go.name.ToLower().Contains("hornet")) continue;
                    if (go.GetComponentInChildren<HealthManager>(true) != null || go.GetComponentInParent<HealthManager>() != null) continue;
                    if (t.parent != null && t.parent.name.ToLower().Contains("hornet")) continue;   // its parent is handled
                    foreach (PersistentBoolItem pbi in go.GetComponentsInChildren<PersistentBoolItem>(true))
                    {
                        if (pbi.persistentBoolData == null) continue;
                        pbi.persistentBoolData.activated = true;
                        SceneData.instance.SaveMyState(pbi.persistentBoolData);
                    }
                    go.SetActive(false);
                    gone.Add(PathOf(t));
                }
            if (gone.Count > 0) DeityRunMod.Instance.Log($"Hornet has already gone from {name}: {string.Join(", ", gone)}");
        }

        public static void OnRoomEntered(string scene)
        {
            if (scene == SalubraOutside)
                GameManager.instance.StartCoroutine(SilenceSoon(scene, "Salubra isn't home", new[] { "laugh", "salubra", "charm_slug" }));
            if (DungDefenderNearby.Contains(scene) && LoopChain.GuardianScene != DungDefenderArena)
                GameManager.instance.StartCoroutine(SilenceSoon(scene, "Dung Defender isn't this loop's guardian", new[] { "dung", "defender" }));
            if (scene == JinnRoom) GameManager.instance.StartCoroutine(PriceEggsSoon(scene));
        }

        /// <summary>
        /// Switches off anything in the room named for the voice, any audio whose clip is, and any
        /// state machine with a state named for it or that plays a clip named for it. Enemies and
        /// exits are left alone. If nothing matches, the room's state machines and audio are logged
        /// once, to find the right one.
        /// </summary>
        private static IEnumerator SilenceSoon(string scene, string why, string[] words)
        {
            yield return null;   // the room's objects are all awake by the next frame
            if (GameManager.instance.sceneName != scene) yield break;
            bool Matches(string text) => !string.IsNullOrEmpty(text) && words.Any(w => text.ToLower().Contains(w));

            var silenced = new List<string>();
            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (GameObject root in room.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    if (go.GetComponent<TransitionPoint>() != null || go.GetComponentInParent<HealthManager>() != null) continue;
                    if (Matches(go.name))
                    {
                        go.SetActive(false);
                        silenced.Add(PathOf(t));
                        continue;
                    }
                    foreach (AudioSource a in go.GetComponents<AudioSource>())
                    {
                        if (a.clip == null || !Matches(a.clip.name)) continue;
                        a.Stop();
                        a.enabled = false;
                        silenced.Add($"{PathOf(t)} (audio {a.clip.name})");
                    }
                    foreach (PlayMakerFSM fsm in go.GetComponents<PlayMakerFSM>())
                    {
                        string clip = null;
                        bool named = Matches(fsm.FsmName) || fsm.FsmStates.Any(st => Matches(st.Name));
                        if (!named) clip = ClipsPlayedBy(fsm).FirstOrDefault(Matches);
                        if (!named && clip == null) continue;
                        fsm.enabled = false;
                        silenced.Add($"{PathOf(t)} (state machine {fsm.FsmName}{(clip != null ? $", plays {clip}" : "")})");
                    }
                }
            }

            if (silenced.Count > 0)
            {
                DeityRunMod.Instance.Log($"{why}: silenced {string.Join("; ", silenced)}");
                yield break;
            }
            if (!loggedRooms.Add(scene)) yield break;
            var found = new List<string>();
            foreach (GameObject root in room.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    foreach (PlayMakerFSM fsm in t.GetComponents<PlayMakerFSM>())
                    {
                        string clips = string.Join(", ", ClipsPlayedBy(fsm).Distinct().Take(6));
                        found.Add($"{PathOf(t)} [FSM {fsm.FsmName}{(clips.Length > 0 ? $": {clips}" : "")}]");
                    }
                    foreach (AudioSource a in t.GetComponents<AudioSource>()) found.Add($"{PathOf(t)} [audio {(a.clip != null ? a.clip.name : "no clip")}]");
                }
            DeityRunMod.Instance.Log($"{why}, but nothing to silence was found in {scene}; its state machines and audio:\n    " + string.Join("\n    ", found.Take(100)));
        }

        /// <summary>The names of the audio clips a state machine's actions hold.</summary>
        private static IEnumerable<string> ClipsPlayedBy(PlayMakerFSM fsm)
        {
            foreach (HutongGames.PlayMaker.FsmState state in fsm.FsmStates)
            {
                HutongGames.PlayMaker.FsmStateAction[] actions;
                try { actions = state.Actions; } catch { continue; }
                if (actions == null) continue;
                foreach (HutongGames.PlayMaker.FsmStateAction action in actions)
                {
                    if (action == null) continue;
                    foreach (System.Reflection.FieldInfo f in action.GetType().GetFields())
                    {
                        object v;
                        try { v = f.GetValue(action); } catch { continue; }
                        if (v is HutongGames.PlayMaker.FsmObject fo) v = fo.Value;
                        if (v is AudioClip clip && clip != null)
                        {
                            yield return clip.name;
                        }
                        else if (v is AudioClip[] clips)
                        {
                            foreach (AudioClip c in clips)
                                if (c != null) yield return c.name;
                        }
                        else if (v is HutongGames.PlayMaker.FsmObject[] fos)
                        {
                            foreach (var o in fos)
                                if (o?.Value is AudioClip oc && oc != null) yield return oc.name;
                        }
                    }
                }
            }
        }

        // ---- Jinn's egg price ----

        private const string JinnRoom = "Room_Jinn";
        private const int VanillaEggGeo = 450;

        /// <summary>
        /// Jinn pays 450 Geo for each Rancid Egg in the base game. GS.JinnEggGeo changes that: every
        /// whole number 450 in her room's state machines (a variable or an action's own value)
        /// becomes the setting. What was changed is logged, or, if nothing was, her state machines'
        /// numbers, to find where the price is.
        /// </summary>
        private static IEnumerator PriceEggsSoon(string scene)
        {
            yield return null;
            int price = DeityRunMod.GS.JinnEggGeo;
            if (GameManager.instance.sceneName != scene || price <= 0 || price == VanillaEggGeo) yield break;

            var changed = new List<string>();
            var numbers = new List<string>();
            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            foreach (GameObject root in room.GetRootGameObjects())
                foreach (PlayMakerFSM fsm in root.GetComponentsInChildren<PlayMakerFSM>(true))
                {
                    foreach (HutongGames.PlayMaker.FsmInt v in fsm.FsmVariables.IntVariables)
                    {
                        numbers.Add($"{fsm.gameObject.name}/{fsm.FsmName}.{v.Name}={v.Value}");
                        if (v.Value != VanillaEggGeo) continue;
                        v.Value = price;
                        changed.Add($"{fsm.gameObject.name}/{fsm.FsmName} variable {v.Name}");
                    }
                    foreach (HutongGames.PlayMaker.FsmState state in fsm.FsmStates)
                    {
                        HutongGames.PlayMaker.FsmStateAction[] actions;
                        try { actions = state.Actions; } catch { continue; }
                        if (actions == null) continue;
                        foreach (HutongGames.PlayMaker.FsmStateAction action in actions)
                        {
                            if (action == null) continue;
                            foreach (System.Reflection.FieldInfo f in action.GetType().GetFields())
                            {
                                object val;
                                try { val = f.GetValue(action); } catch { continue; }
                                if (val is HutongGames.PlayMaker.FsmInt fi && !fi.UsesVariable)
                                {
                                    if (fi.Value != 0) numbers.Add($"{fsm.FsmName}:{state.Name}:{action.GetType().Name}.{f.Name}={fi.Value}");
                                    if (fi.Value != VanillaEggGeo) continue;
                                    fi.Value = price;
                                    changed.Add($"{fsm.FsmName} state {state.Name} ({action.GetType().Name}.{f.Name})");
                                }
                                else if (val is int n && n == VanillaEggGeo)
                                {
                                    f.SetValue(action, price);
                                    changed.Add($"{fsm.FsmName} state {state.Name} ({action.GetType().Name}.{f.Name})");
                                }
                            }
                        }
                    }
                }
            DeityRunMod.Instance.Log(changed.Count > 0
                ? $"Jinn: eggs now sell for {price} Geo ({string.Join("; ", changed)})"
                : $"Jinn: no price of {VanillaEggGeo} found to change to {price}; her numbers:\n    {string.Join("\n    ", numbers.Take(80))}");
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";
    }
}

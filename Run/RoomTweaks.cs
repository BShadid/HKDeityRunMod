using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>Small changes to rooms and saved room state for a Borrowed Light run.</summary>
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
                if (data == null) { BorrowedLightMod.Instance.LogWarn("Geo rocks: no scene data"); return; }
                int before = data.geoRocks.Count;
                data.geoRocks = data.geoRocks.Where(r => r.sceneName == LoopChain.HubScene).ToList();
                BorrowedLightMod.Instance.Log($"Geo rocks: {before - data.geoRocks.Count} broken or chipped rocks made whole for the next loop");
            }
            catch (System.Exception e)
            {
                BorrowedLightMod.Instance.LogError($"Geo rocks: couldn't reset them: {e.Message}");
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
            BorrowedLightMod.Instance.Log("Mantis respect forgotten: mantises fight again from the next loop");
        }

        // ---- Voices from rooms nobody's in ----

        /// <summary>
        /// Salubra laughs from behind her door in Crossroads_04 when the Knight comes near. In a run
        /// she's never home (she's lost, or rescued to the market), so the laugh is switched off.
        /// </summary>
        private const string SalubraOutside = "Crossroads_04";

        /// <summary>
        /// Dung Defender calls out from the Waterways next to his arena. He's only there in the loop
        /// he's the guardian; in any other loop his voice is switched off. Only his voice: the room's
        /// dung walls and heaps are named for him too, and stay (0.9.97).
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

        /// <summary>Hornet's other passing appearances outside Greenpath, sent ahead the same way (0.9.109: the Fungal Wastes' Fungus2_10).</summary>
        private static readonly HashSet<string> HornetElsewhere = new HashSet<string> { "Fungus2_10", "Deepnest_East_12" };   // 0.9.191: Kingdom's Edge too

        /// <summary>
        /// The City's fountain (Ruins1_27): the first visit plays Hornet's cutscene there. A run never
        /// has it (0.9.45): the save is marked as having seen it, and should the room load before
        /// that takes, Hornet's part of it is switched off like her Greenpath appearances.
        /// </summary>
        private const string CityFountain = "Ruins1_27";
        private const string FountainSeen = "hornetFountainEncounter";
        private static readonly bool fountainFlagExists = typeof(PlayerData).GetField(FountainSeen) != null;

        public static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (scene, mode) =>
            {
                try { if (BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight) { MarkFountainSeen(); SendHornetAhead(scene); } }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Hornet in {scene.name}: {e.Message}"); }
            };
        }

        private static void MarkFountainSeen()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !fountainFlagExists || pd.GetBool(FountainSeen)) return;
            pd.SetBool(FountainSeen, true);
            BorrowedLightMod.Instance.Log("Hornet's fountain cutscene marked as seen (City of Tears, Ruins1_27)");
        }

        private static void SendHornetAhead(UnityEngine.SceneManagement.Scene scene)
        {
            string name = scene.name;
            bool fountain = name == CityFountain || HornetElsewhere.Contains(name);
            if (!fountain && (!name.StartsWith("Fungus1_") || name.StartsWith(HornetFirstSeen)) || Generation.GuardianPool.Scenes.Contains(name)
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
            if (gone.Count > 0) BorrowedLightMod.Instance.Log($"Hornet has already gone from {name}: {string.Join(", ", gone)}");
        }

        public static void OnRoomEntered(string scene)
        {
            if (scene == NailsmithOutside)   // 0.9.195: he's never at his forge in a Borrowed Light run, so no hammering
                GameManager.instance.StartCoroutine(SilenceSoon(scene, "The Nailsmith isn't home", new[] { "tink" }, true));
            if (scene == SalubraOutside)
                GameManager.instance.StartCoroutine(SilenceSoon(scene, "Salubra isn't home", new[] { "laugh", "salubra", "charm_slug" }, true));
            if (DungDefenderNearby.Contains(scene) && LoopChain.GuardianScene != DungDefenderArena)
                GameManager.instance.StartCoroutine(SilenceSoon(scene, "Dung Defender isn't this loop's guardian", new[] { "dung", "defender" }, false));
            if (scene == JinnRoom) GameManager.instance.StartCoroutine(PriceEggsSoon(scene));
            if (scene == LegEaterHome && !scoutedLegEater) GameManager.instance.StartCoroutine(ScoutLegEaterSeat(scene));
        }

        private const string LegEaterHome = "Fungus2_26";
        private const string NailsmithOutside = "Ruins1_04";
        private static bool scoutedLegEater;

        /// <summary>
        /// What Leg Eater sits on (0.9.111, scouting): moved to the plaza he sat on the air. Once per
        /// session, his room's pictures near him are logged (path, sprite, bounds), the nearest
        /// below his middle first, to find his seat and bring it along as a prop.
        /// </summary>
        private static IEnumerator ScoutLegEaterSeat(string scene)
        {
            yield return null;
            if (GameManager.instance.sceneName != scene) yield break;
            GameObject him = GameObject.Find("Leg Eater");
            if (him == null) { BorrowedLightMod.Instance.LogWarn("Scout: Leg Eater isn't in his room"); yield break; }
            scoutedLegEater = true;
            Vector3 at = him.transform.position;
            Bounds own = him.GetComponentInChildren<Renderer>()?.bounds ?? new Bounds(at, Vector3.one);
            var near = new List<(float d, string line)>();
            foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
            {
                if (r == null || r.transform.IsChildOf(him.transform)) continue;
                Bounds b = r.bounds;
                if (Mathf.Abs(b.center.x - at.x) > 4f || b.center.y > own.center.y + 1f || b.center.y < own.min.y - 3f) continue;
                if (b.size.x > 12f || b.size.y > 12f) continue;   // the room's walls and backdrops
                string what = r is SpriteRenderer sr && sr.sprite != null ? $"sprite {sr.sprite.name}"
                    : r.GetComponent<tk2dSprite>() is tk2dSprite tk ? $"tk2d {tk.CurrentSprite?.name}" : r.GetType().Name;
                float d = Vector2.Distance(b.center, new Vector2(at.x, own.min.y));
                near.Add((d, $"  {PathOf(r.transform)}: {what}, centre ({b.center.x - at.x:0.00}, {b.center.y - at.y:0.00}) from him, " +
                    $"size ({b.size.x:0.00}, {b.size.y:0.00}), z {r.transform.position.z:0.00}, layer {r.sortingLayerName}/{r.sortingOrder}, " +
                    $"{(r.gameObject.activeInHierarchy && r.enabled ? "shown" : "hidden")}"));
            }
            BorrowedLightMod.Instance.Log($"Scout: Leg Eater at ({at.x:0.00}, {at.y:0.00}), his picture {own.size.x:0.00} x {own.size.y:0.00}, feet at {own.min.y - at.y:0.00}; " +
                $"pictures about him, nearest his seat first ({near.Count}):\n" + string.Join("\n", near.OrderBy(n => n.d).Take(25).Select(n => n.line)));
        }

        /// <summary>
        /// Switches off any audio in the room whose clip is named for the voice, any state machine
        /// with a state named for it or that plays a clip named for it, and, with byName, anything
        /// named for it. Enemies and exits are left alone. If nothing matches, the room's state
        /// machines and audio are logged once, to find the right one.
        /// </summary>
        private static IEnumerator SilenceSoon(string scene, string why, string[] words, bool byName)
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
                    if (byName && Matches(go.name))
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
                BorrowedLightMod.Instance.Log($"{why}: silenced {string.Join("; ", silenced)}");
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
            BorrowedLightMod.Instance.Log($"{why}, but nothing to silence was found in {scene}; its state machines and audio:\n    " + string.Join("\n    ", found.Take(100)));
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
            int price = BorrowedLightMod.GS.JinnEggGeo;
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
            BorrowedLightMod.Instance.Log(changed.Count > 0
                ? $"Jinn: eggs now sell for {price} Geo ({string.Join("; ", changed)})"
                : $"Jinn: no price of {VanillaEggGeo} found to change to {price}; her numbers:\n    {string.Join("\n    ", numbers.Take(80))}");
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";
    }
}

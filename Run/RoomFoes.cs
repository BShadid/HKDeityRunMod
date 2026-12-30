using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using BorrowedLight.Logic;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// How many foes each room holds (0.9.114), so a loop never has two rooms in a row without
    /// any: the children go hungry and the descent goes flat. The room logic knows nothing of foes,
    /// so they're counted in the game:
    ///
    /// - in play: each loop room the Knight enters is counted a second after arriving, and again
    ///   every two seconds while they stay (foes that wake or drop in as they come near), keeping
    ///   the most seen;
    /// - by the dev menu's "Count foes in every room": the Knight is sent through every room a loop
    ///   can use, then through the Crossroads again as the Infected Crossroads.
    ///
    /// Counts are kept in the global settings (`RoomFoes`), so every run learns from the last, and
    /// `Known` holds those baked into the mod. A room is taken as empty only once counted at 0; a
    /// room not yet counted is taken to hold some. Crossroads rooms are counted apart once the
    /// Crossroads are infected (a Dreamer's seal broken), keyed "scene|infected".
    /// </summary>
    internal static class RoomFoes
    {
        /// <summary>
        /// Counts baked into the mod: the dev scan of 0.9.118 (322 rooms; Mines_28 couldn't be
        /// entered). Counts learned since, in play or by another scan, are kept beside them and win.
        /// </summary>
        private static readonly Dictionary<string, int> Known = new Dictionary<string, int>
        {
            ["Abyss_01"] = 2, ["Abyss_02"] = 8, ["Abyss_03"] = 0, ["Abyss_03_b"] = 0, ["Abyss_03_c"] = 3, ["Abyss_04"] = 9,
            ["Abyss_05"] = 0, ["Abyss_06_Core"] = 21, ["Abyss_08"] = 0, ["Abyss_09"] = 15, ["Abyss_15"] = 16, ["Abyss_16"] = 0,
            ["Abyss_17"] = 15, ["Abyss_20"] = 12, ["Abyss_22"] = 0, ["Abyss_Lighthouse_room"] = 0, ["Cliffs_01"] = 21, ["Cliffs_02"] = 10,
            ["Cliffs_03"] = 0, ["Cliffs_04"] = 13, ["Cliffs_05"] = 0, ["Cliffs_06"] = 0, ["Crossroads_01"] = 5, ["Crossroads_01|infected"] = 6,
            ["Crossroads_02"] = 0, ["Crossroads_02|infected"] = 0, ["Crossroads_03"] = 7, ["Crossroads_03|infected"] = 8, ["Crossroads_05"] = 7, ["Crossroads_05|infected"] = 8,
            ["Crossroads_06"] = 0, ["Crossroads_06|infected"] = 0, ["Crossroads_07"] = 17, ["Crossroads_07|infected"] = 14, ["Crossroads_08"] = 3, ["Crossroads_08|infected"] = 6,
            ["Crossroads_11_alt"] = 1, ["Crossroads_11_alt|infected"] = 3, ["Crossroads_12"] = 0, ["Crossroads_12|infected"] = 1, ["Crossroads_13"] = 2, ["Crossroads_13|infected"] = 3,
            ["Crossroads_14"] = 0, ["Crossroads_14|infected"] = 1, ["Crossroads_15"] = 2, ["Crossroads_15|infected"] = 4, ["Crossroads_16"] = 4, ["Crossroads_16|infected"] = 4,
            ["Crossroads_18"] = 0, ["Crossroads_18|infected"] = 0, ["Crossroads_19"] = 18, ["Crossroads_19|infected"] = 18, ["Crossroads_21"] = 5, ["Crossroads_21|infected"] = 6,
            ["Crossroads_22"] = 40, ["Crossroads_22|infected"] = 40, ["Crossroads_25"] = 3, ["Crossroads_25|infected"] = 3, ["Crossroads_27"] = 18, ["Crossroads_27|infected"] = 18,
            ["Crossroads_30"] = 0, ["Crossroads_30|infected"] = 0, ["Crossroads_31"] = 0, ["Crossroads_31|infected"] = 0, ["Crossroads_33"] = 0, ["Crossroads_33|infected"] = 0,
            ["Crossroads_35"] = 16, ["Crossroads_35|infected"] = 17, ["Crossroads_36"] = 0, ["Crossroads_36|infected"] = 0, ["Crossroads_37"] = 13, ["Crossroads_37|infected"] = 13,
            ["Crossroads_39"] = 3, ["Crossroads_39|infected"] = 4, ["Crossroads_40"] = 4, ["Crossroads_40|infected"] = 5, ["Crossroads_42"] = 4, ["Crossroads_42|infected"] = 4,
            ["Crossroads_43"] = 0, ["Crossroads_43|infected"] = 0, ["Crossroads_45"] = 0, ["Crossroads_45|infected"] = 0, ["Crossroads_46"] = 0, ["Crossroads_46|infected"] = 0,
            ["Crossroads_46b"] = 0, ["Crossroads_46b|infected"] = 0, ["Crossroads_47"] = 0, ["Crossroads_47|infected"] = 0, ["Crossroads_48"] = 1, ["Crossroads_48|infected"] = 1,
            ["Crossroads_49"] = 0, ["Crossroads_49|infected"] = 0, ["Crossroads_49b"] = 0, ["Crossroads_49b|infected"] = 0, ["Crossroads_50"] = 6, ["Crossroads_50|infected"] = 6,
            ["Crossroads_52"] = 0, ["Crossroads_52|infected"] = 0, ["Deepnest_01b"] = 11, ["Deepnest_02"] = 7, ["Deepnest_03"] = 14, ["Deepnest_09"] = 0,
            ["Deepnest_10"] = 0, ["Deepnest_14"] = 0, ["Deepnest_16"] = 14, ["Deepnest_17"] = 3, ["Deepnest_26"] = 8, ["Deepnest_26b"] = 10,
            ["Deepnest_30"] = 3, ["Deepnest_31"] = 0, ["Deepnest_33"] = 19, ["Deepnest_34"] = 5, ["Deepnest_35"] = 9, ["Deepnest_36"] = 0,
            ["Deepnest_37"] = 0, ["Deepnest_38"] = 1, ["Deepnest_39"] = 22, ["Deepnest_40"] = 0, ["Deepnest_41"] = 12, ["Deepnest_42"] = 14,
            ["Deepnest_43"] = 6, ["Deepnest_44"] = 0, ["Deepnest_45_v02"] = 5, ["Deepnest_East_01"] = 11, ["Deepnest_East_02"] = 12, ["Deepnest_East_03"] = 6,
            ["Deepnest_East_04"] = 8, ["Deepnest_East_07"] = 26, ["Deepnest_East_08"] = 13, ["Deepnest_East_09"] = 7, ["Deepnest_East_10"] = 0, ["Deepnest_East_11"] = 8,
            ["Deepnest_East_12"] = 0, ["Deepnest_East_13"] = 0, ["Deepnest_East_14"] = 5, ["Deepnest_East_14b"] = 11, ["Deepnest_East_15"] = 0, ["Deepnest_East_16"] = 0,
            ["Deepnest_East_17"] = 3, ["Deepnest_East_18"] = 7, ["Deepnest_Spider_Town"] = 22, ["Fungus1_01"] = 16, ["Fungus1_01b"] = 18, ["Fungus1_02"] = 2,
            ["Fungus1_03"] = 14, ["Fungus1_05"] = 12, ["Fungus1_06"] = 6, ["Fungus1_07"] = 5, ["Fungus1_08"] = 0, ["Fungus1_09"] = 18,
            ["Fungus1_10"] = 7, ["Fungus1_11"] = 6, ["Fungus1_12"] = 15, ["Fungus1_13"] = 14, ["Fungus1_14"] = 0, ["Fungus1_15"] = 0,
            ["Fungus1_16_alt"] = 0, ["Fungus1_17"] = 3, ["Fungus1_19"] = 7, ["Fungus1_20_v02"] = 7, ["Fungus1_21"] = 7, ["Fungus1_22"] = 13,
            ["Fungus1_23"] = 13, ["Fungus1_24"] = 7, ["Fungus1_25"] = 0, ["Fungus1_26"] = 8, ["Fungus1_28"] = 8, ["Fungus1_30"] = 0,
            ["Fungus1_32"] = 2, ["Fungus1_34"] = 5, ["Fungus1_35"] = 0, ["Fungus1_36"] = 5, ["Fungus1_37"] = 0, ["Fungus1_Slug"] = 0,
            ["Fungus2_02"] = 0, ["Fungus2_03"] = 13, ["Fungus2_04"] = 4, ["Fungus2_05"] = 10, ["Fungus2_06"] = 6, ["Fungus2_07"] = 5,
            ["Fungus2_08"] = 4, ["Fungus2_09"] = 0, ["Fungus2_10"] = 2, ["Fungus2_11"] = 5, ["Fungus2_12"] = 7, ["Fungus2_13"] = 9,
            ["Fungus2_18"] = 15, ["Fungus2_19"] = 2, ["Fungus2_20"] = 1, ["Fungus2_21"] = 1, ["Fungus2_23"] = 8, ["Fungus2_25"] = 0,
            ["Fungus2_28"] = 17, ["Fungus2_29"] = 19, ["Fungus2_30"] = 29, ["Fungus2_31"] = 0, ["Fungus2_32"] = 0, ["Fungus2_33"] = 5,
            ["Fungus2_34"] = 0, ["Fungus3_01"] = 13, ["Fungus3_02"] = 15, ["Fungus3_03"] = 0, ["Fungus3_04"] = 4, ["Fungus3_05"] = 8,
            ["Fungus3_08"] = 8, ["Fungus3_10"] = 20, ["Fungus3_11"] = 5, ["Fungus3_13"] = 0, ["Fungus3_21"] = 0, ["Fungus3_22"] = 9,
            ["Fungus3_24"] = 0, ["Fungus3_25"] = 19, ["Fungus3_25b"] = 15, ["Fungus3_26"] = 15, ["Fungus3_27"] = 13, ["Fungus3_28"] = 15,
            ["Fungus3_30"] = 0, ["Fungus3_34"] = 7, ["Fungus3_35"] = 0, ["Fungus3_39"] = 11, ["Fungus3_40"] = 4, ["Fungus3_44"] = 5,
            ["Fungus3_47"] = 11, ["Fungus3_48"] = 26, ["Fungus3_49"] = 0, ["Fungus3_archive"] = 0, ["Fungus3_archive_02"] = 41, ["GG_Lurker"] = 1,
            ["GG_Pipeway"] = 25, ["GG_Waterways"] = 0, ["Hive_01"] = 15, ["Hive_02"] = 39, ["Hive_03"] = 14, ["Hive_03_c"] = 14,
            ["Hive_04"] = 32, ["Mines_01"] = 1, ["Mines_02"] = 4, ["Mines_03"] = 5, ["Mines_04"] = 6, ["Mines_05"] = 11,
            ["Mines_06"] = 0, ["Mines_07"] = 3, ["Mines_10"] = 0, ["Mines_11"] = 9, ["Mines_13"] = 0, ["Mines_16"] = 2,
            ["Mines_17"] = 2, ["Mines_19"] = 0, ["Mines_20"] = 18, ["Mines_23"] = 8, ["Mines_24"] = 3, ["Mines_25"] = 13,
            ["Mines_29"] = 0, ["Mines_33"] = 2, ["Mines_34"] = 6, ["Mines_36"] = 0, ["Mines_37"] = 8, ["RestingGrounds_02"] = 0,
            ["RestingGrounds_05"] = 0, ["RestingGrounds_06"] = 2, ["RestingGrounds_08"] = 0, ["RestingGrounds_09"] = 0, ["RestingGrounds_10"] = 8, ["RestingGrounds_12"] = 0,
            ["RestingGrounds_17"] = 0, ["Room_Colosseum_01"] = 0, ["Room_Colosseum_02"] = 0, ["Room_Colosseum_Spectate"] = 0, ["Room_GG_Shortcut"] = 5, ["Room_Mansion"] = 0,
            ["Room_Mask_Maker"] = 0, ["Room_Mender_House"] = 0, ["Room_Queen"] = 0, ["Room_ruinhouse"] = 0, ["Room_Slug_Shrine"] = 0, ["Room_spider_small"] = 0,
            ["Room_temple"] = 0, ["Room_Wyrm"] = 0, ["Ruins_Bathhouse"] = 0, ["Ruins_Elevator"] = 0, ["Ruins_House_01"] = 1, ["Ruins_House_02"] = 5,
            ["Ruins_House_03"] = 0, ["Ruins1_01"] = 6, ["Ruins1_02"] = 2, ["Ruins1_03"] = 12, ["Ruins1_04"] = 6, ["Ruins1_05"] = 9,
            ["Ruins1_05c"] = 11, ["Ruins1_06"] = 0, ["Ruins1_09"] = 1, ["Ruins1_17"] = 8, ["Ruins1_18"] = 0, ["Ruins1_23"] = 7,
            ["Ruins1_25"] = 7, ["Ruins1_27"] = 4, ["Ruins1_28"] = 4, ["Ruins1_29"] = 0, ["Ruins1_30"] = 16, ["Ruins1_32"] = 28,
            ["Ruins2_01"] = 13, ["Ruins2_01_b"] = 4, ["Ruins2_03b"] = 7, ["Ruins2_05"] = 14, ["Ruins2_06"] = 4, ["Ruins2_07"] = 5,
            ["Ruins2_08"] = 0, ["Ruins2_09"] = 13, ["Ruins2_10"] = 0, ["Ruins2_10b"] = 0, ["Ruins2_11_b"] = 0, ["Ruins2_Watcher_Room"] = 1,
            ["Waterways_01"] = 14, ["Waterways_02"] = 11, ["Waterways_03"] = 0, ["Waterways_04"] = 13, ["Waterways_06"] = 6, ["Waterways_07"] = 10,
            ["Waterways_08"] = 104, ["Waterways_09"] = 8, ["Waterways_14"] = 3, ["Waterways_15"] = 0,
        };

        private const float FirstCount = 1f, Recount = 2f, StopCounting = 30f;

        public static bool Infected => PlayerData.instance != null && PlayerData.instance.GetBool(nameof(PlayerData.crossroadsInfected));

        public static string Key(string scene, bool infected) =>
            infected && scene.StartsWith("Crossroads_") ? scene + "|infected" : scene;

        /// <summary>The most foes counted in a room, or null if it's never been counted.</summary>
        public static int? Count(string scene, bool infected)
        {
            string key = Key(scene, infected);
            Dictionary<string, int> learned = BorrowedLightMod.GS.RoomFoes;
            int? seen = learned != null && learned.TryGetValue(key, out int n) ? n : (int?)null;
            int? baked = Known.TryGetValue(key, out int k) ? k : (int?)null;
            if (seen == null) return baked;
            return baked == null ? seen : Math.Max(seen.Value, baked.Value);
        }

        /// <summary>A room counted with no foes in it (not one never counted).</summary>
        public static bool Empty(string scene, bool infected) => Count(scene, infected) == 0;

        /// <summary>For the loop's log: what's known of a room's foes.</summary>
        public static string Note(string scene, bool infected)
        {
            int? n = Count(scene, infected);
            return n == null ? "  (foes not counted yet)" : n == 0 ? "  (no foes)" : "";
        }

        // ---- Counting ----

        /// <summary>
        /// Foes in the room now: everything with health, alive, in this scene. Asleep in a battle
        /// (a "Battle Scene" whose foes wake when the Knight comes in) counts too.
        /// </summary>
        /// <remarks>
        /// 0.9.131: only the scene's own objects (inactive ones too), not every loaded HealthManager
        /// (the preloads' enemies among them), and the scene compared as a scene, not by its name
        /// read anew for each: in every loop room this ran every 2 seconds for half a minute, and
        /// added to the stutter.
        /// </remarks>
        public static int CountNow(string scene)
        {
            int n = 0;
            UnityEngine.SceneManagement.Scene here = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            foreach (HealthManager h in UnityEngine.Object.FindObjectsOfType<HealthManager>(true))
            {
                if (h == null || h.gameObject.scene != here || h.isDead || h.hp <= 0) continue;
                if (!h.gameObject.activeInHierarchy && !InBattle(h.transform)) continue;
                n++;
            }
            return n;
        }

        /// <summary>
        /// 0.9.293: foes here with an attack the nail can clash with, for the room log only: those carrying
        /// one of the game's nail clash machines ("nail_clash_tink"), asleep or awake.
        /// </summary>
        public static int ParryableNow(string scene)
        {
            int n = 0;
            UnityEngine.SceneManagement.Scene here = UnityEngine.SceneManagement.SceneManager.GetSceneByName(scene);
            foreach (HealthManager h in UnityEngine.Object.FindObjectsOfType<HealthManager>(true))
            {
                if (h == null || h.gameObject.scene != here || h.isDead || h.hp <= 0) continue;
                if (!h.gameObject.activeInHierarchy && !InBattle(h.transform)) continue;
                foreach (PlayMakerFSM fsm in h.GetComponentsInChildren<PlayMakerFSM>(true))
                    if (fsm != null && fsm.FsmName != null && fsm.FsmName.IndexOf("clash", StringComparison.OrdinalIgnoreCase) >= 0) { n++; break; }
            }
            return n;
        }

        private static bool InBattle(Transform t)
        {
            for (Transform p = t.parent; p != null; p = p.parent)
                if (p.name.Contains("Battle")) return p.gameObject.activeInHierarchy;
            return false;
        }

        /// <summary>Keeps the most foes seen in a room; says so when that's new.</summary>
        public static void Record(string scene, bool infected, int n, string how)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            if (gs.RoomFoes == null) gs.RoomFoes = new Dictionary<string, int>();
            string key = Key(scene, infected);
            bool had = gs.RoomFoes.TryGetValue(key, out int old);
            if (had && old >= n) return;
            gs.RoomFoes[key] = n;
            BorrowedLightMod.Instance.Log($"Foes: {key} holds {n}{(had ? $" (was {old})" : "")}, {how}");
        }

        /// <summary>A loop room entered: counted as the Knight passes through.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (scene == LoopChain.GuardianScene || scene == LoopChain.HubScene) return;
            GameManager.instance.StartCoroutine(Watch(scene, Infected));
        }

        private static IEnumerator Watch(string scene, bool infected)
        {
            // A room already counted (the baked scan, or an earlier pass) is counted once more, 3 s in,
            // in case it holds more than was seen; only a room never counted is watched the whole half minute.
            bool known = Count(scene, infected) != null;
            float t = 0f, next = known ? 3f : FirstCount;
            float stop = known ? 3.1f : StopCounting;
            while (t < stop)
            {
                yield return null;
                if (GameManager.instance == null || GameManager.instance.sceneName != scene) yield break;
                t += Time.deltaTime;
                if (t < next) continue;
                next += Recount;
                Record(scene, infected, CountNow(scene), "counted in play");
            }
        }

        // ---- The dev scan ----

        private static Coroutine scan;
        private static bool stop;

        /// <summary>A scene change the ItemChanger hook leaves alone (it only steps in for the base type).</summary>
        private sealed class ScanLoad : GameManager.SceneLoadInfo { }

        public static void StartScan()
        {
            if (scan != null) { BorrowedLightMod.Instance.Log("Foes: a count is already under way"); return; }
            if (GameManager.instance == null || HeroController.instance == null) { BorrowedLightMod.Instance.LogWarn("Foes: load a save first"); return; }
            stop = false;
            scan = GameManager.instance.StartCoroutine(Scan());
        }

        public static void StopScan()
        {
            if (scan == null) return;
            stop = true;
            BorrowedLightMod.Instance.Log("Foes: stopping after this room");
        }

        /// <summary>Every room a loop can use: in a loop's areas, with a way through, not set aside for something else.</summary>
        private static List<string> ScanScenes(LogicData data)
        {
            var areas = new HashSet<string>(LoopPlans.AllAreas);
            var off = new HashSet<string>(LoopPlans.Excluded);
            off.UnionWith(GuardianPool.Scenes);
            off.UnionWith(Hub.Market.Scenes);
            off.UnionWith(Challenges.ChallengeCourses.Scenes);
            off.UnionWith(data.SkillScenes);
            return data.GatesByScene
                .Where(kv => data.MapAreaOfScene.TryGetValue(kv.Key, out string a) && areas.Contains(a) && !off.Contains(kv.Key)
                    && kv.Value.Any(g => g.Sides == "Both" && g.Direction != "Door"))
                .Select(kv => kv.Key).OrderBy(s => s).ToList();
        }

        private static IEnumerator Scan()
        {
            LogicData data = RandoDataLoader.Load();
            List<string> scenes = ScanScenes(data);
            List<string> crossroads = scenes.Where(s => s.StartsWith("Crossroads_")).ToList();
            PlayerData pd = PlayerData.instance;
            bool wasInfected = pd.GetBool(nameof(PlayerData.crossroadsInfected));
            string home = GameManager.instance.sceneName;
            BorrowedLightMod.Instance.Log($"Foes: counting {scenes.Count} rooms, then {crossroads.Count} Crossroads rooms infected; about {(scenes.Count + crossroads.Count) * 4 / 60 + 1} minutes");

            int done = 0, skipped = 0;
            for (int pass = 0; pass < 2 && !stop; pass++)
            {
                bool infected = pass == 1;
                pd.SetBool(nameof(PlayerData.crossroadsInfected), infected);
                foreach (string scene in infected ? crossroads : scenes)
                {
                    if (stop) break;
                    // Started from the pause menu, the game is still paused: nothing loads until it isn't (0.9.118).
                    if (Paused())
                    {
                        BorrowedLightMod.Instance.Log("Foes: waiting for the game to be unpaused (close the menu)");
                        while (Paused() && !stop) yield return null;
                        if (stop) break;
                    }
                    GateInfo gate = data.GatesByScene[scene].Where(g => g.Sides == "Both" && g.Direction != "Door")
                        .OrderBy(g => g.Direction == "Left" || g.Direction == "Right" ? 0 : g.Direction == "Top" ? 1 : 2).First();
                    GameManager.instance.BeginSceneTransition(new ScanLoad
                    {
                        SceneName = scene,
                        EntryGateName = gate.Gate,
                        EntryDelay = 0f,
                        WaitForSceneTransitionCameraFade = true,
                        PreventCameraFadeOut = false,
                        Visualization = GameManager.SceneLoadVisualizations.Default,
                        AlwaysUnloadUnusedAssets = false,
                    });
                    float waited = 0f;
                    while (waited < 15f && !Arrived(scene)) { if (!Paused()) waited += Time.unscaledDeltaTime; yield return null; }
                    if (!Arrived(scene)) { skipped++; BorrowedLightMod.Instance.LogWarn($"Foes: couldn't get into {scene}[{gate.Gate}]; skipped"); continue; }
                    yield return new WaitForSeconds(1.5f);
                    int n = CountNow(scene);
                    Record(scene, infected, n, "counted by the dev scan");
                    BorrowedLightMod.Instance.Log($"Foes scan: {Key(scene, infected)} = {n}");
                    done++;
                }
            }
            pd.SetBool(nameof(PlayerData.crossroadsInfected), wasInfected);
            BorrowedLightMod.Instance.Log($"Foes: {(stop ? "stopped" : "done")}: {done} rooms counted, {skipped} skipped. Empty rooms: " +
                string.Join(", ", BorrowedLightMod.GS.RoomFoes.Where(kv => kv.Value == 0).Select(kv => kv.Key).OrderBy(k => k)));
            BorrowedLightMod.Instance.Log($"Foes: all counts: {string.Join("; ", BorrowedLightMod.GS.RoomFoes.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}"))}");
            if (home != null && data.GatesByScene.ContainsKey(home)) BorrowedLightMod.Instance.Log($"Foes: started in {home}; Save and Quit and load again to get back");
            scan = null;
        }

        private static bool Paused() => GameManager.instance != null && (GameManager.instance.isPaused || GameManager.instance.gameState == GlobalEnums.GameState.PAUSED);

        private static bool Arrived(string scene)
        {
            GameManager gm = GameManager.instance;
            HeroController hero = HeroController.instance;
            return gm != null && gm.sceneName == scene && gm.gameState == GlobalEnums.GameState.PLAYING
                && hero != null && !hero.cState.transitioning;
        }
    }
}

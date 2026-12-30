using System;
using System.Collections.Generic;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Stutter, written down (0.9.131): in a Borrowed Light run, each room's frames that took longer than
    /// <see cref="GlobalSettings.HitchMs"/> while playing (not loading, not paused) are counted, and
    /// on leaving the room one line says how many, the worst, and how many garbage collections ran
    /// there. Collections that line up with the hitches point at memory churn; hitches without them
    /// point at work done in one go.
    /// </summary>
    internal sealed class Hitches : MonoBehaviour
    {
        private string scene, cameFrom;
        private int count, gcAtStart;
        private float worst, since;

        // Arriving (0.9.142): the first second of play in a room is the room settling in, and is
        // told apart from stutter in play: 0.9.140's 3.3 s frame on loading the save was counted
        // as a hitch. Borrowed Light's own work on arrival is timed (Cost) and named beside it.
        private float arrivedAt = -1f, arrivalWorst;
        private int arrivalFrames;
        private static readonly List<string> costs = new List<string>();
        private static double costTotal;

        /// <summary>Borrowed Light's own work as a room arrives; anything over 5 ms is named in the arrival line.</summary>
        public static void Cost(string what, double ms)
        {
            costTotal += ms;
            if (ms >= 5.0) costs.Add($"{what} {ms:0} ms");
        }

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Hitches");
            DontDestroyOnLoad(go);
            go.AddComponent<Hitches>();
        }

        private void Update()
        {
            GameManager gm = GameManager.instance;
            string now = gm != null ? gm.sceneName : null;
            if (now != scene)
            {
                Report();
                cameFrom = scene;
                arrivedAt = -1f;
                arrivalWorst = 0f;
                arrivalFrames = 0;
                scene = now;
                count = 0;
                worst = 0f;
                since = Time.unscaledTime;
                gcAtStart = GC.CollectionCount(0);
            }
            // 0.9.288 (user: the save and blessing menus stutter): the title menu measured too, at a finer threshold.
            // 0.9.290: the mod's in-game scripts rest while the title screen is up (Safety/MenuQuiet).
            try { Safety.MenuQuiet.OnScene(now); } catch (Exception) { }
            if (now == "Menu_Title" && BorrowedLightMod.GS.LogHitches)
            {
                float mms = Time.unscaledDeltaTime * 1000f;
                menuFrames++;
                menuMs += mms;
                WatchMenu(mms);
                if (mms >= BorrowedLightMod.GS.MenuHitchMs) { count++; worst = Mathf.Max(worst, mms); }
                return;
            }
            if (!BorrowedLightMod.GS.LogHitches || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || gm == null) return;
            HeroController hero = HeroController.instance;
            if (gm.gameState != GlobalEnums.GameState.PLAYING || hero == null || hero.cState.transitioning || Time.timeScale <= 0f) return;
            float ms = Time.unscaledDeltaTime * 1000f;
            if (arrivedAt < 0f) arrivedAt = Time.unscaledTime;
            if (Time.unscaledTime - arrivedAt <= 1f)
            {
                if (ms >= BorrowedLightMod.GS.HitchMs) { arrivalFrames++; arrivalWorst = Mathf.Max(arrivalWorst, ms); }
                return;
            }
            if (costs.Count > 0 || costTotal > 0) Arrival();
            if (ms < BorrowedLightMod.GS.HitchMs) return;
            count++;
            worst = Mathf.Max(worst, ms);
        }

        /// <summary>One line on how the room arrived: its slow frames in the first second of play, and Borrowed Light's share.</summary>
        private void Arrival()
        {
            if (arrivalFrames > 0 && BorrowedLightMod.Instance != null)
            {
                string from = string.IsNullOrEmpty(cameFrom) || cameFrom == "Menu_Title" || cameFrom == "Quit_To_Menu" ? "from the menu (loading the save)" : $"from {cameFrom}";
                BorrowedLightMod.Instance.Log($"Arriving in {scene} {from}: {arrivalFrames} slow frame{(arrivalFrames == 1 ? "" : "s")} in the first second (worst {arrivalWorst:0} ms); " +
                    $"Borrowed Light's own room setup took {costTotal:0} ms{(costs.Count > 0 ? $" ({string.Join(", ", costs.ToArray())})" : "")}, the rest is the game and other mods");
            }
            costs.Clear();
            costTotal = 0;
            arrivalFrames = 0;
        }

        // ---- The title menu, in detail (0.9.298, user: audio stutters on the blessing menu) ----

        private static string page = "the title and save menus", did;
        private static float didAt;
        private sealed class PageTime { public int Frames, Slow; public float Ms, Worst; }
        private static readonly Dictionary<string, PageTime> pages = new Dictionary<string, PageTime>();
        private static readonly List<string> slow = new List<string>();
        private int lastGc;

        /// <summary>Which of our menu pages is up (null: none), so its frames are counted apart.</summary>
        public static void MenuPage(string name) { page = name ?? "the title and save menus"; Did(name != null ? "opened" : "closed"); }

        /// <summary>What was just done there: a slow frame within half a second is written down beside it.</summary>
        public static void Did(string what) { did = what; didAt = Time.unscaledTime; }

        private void WatchMenu(float ms)
        {
            int gc = GC.CollectionCount(0);
            bool collected = gc != lastGc;
            lastGc = gc;
            if (!pages.TryGetValue(page, out PageTime t)) pages[page] = t = new PageTime();
            t.Frames++;
            t.Ms += ms;
            if (ms < BorrowedLightMod.GS.MenuHitchMs) return;
            t.Slow++;
            t.Worst = Mathf.Max(t.Worst, ms);
            if (slow.Count < 40)
                slow.Add($"{Time.unscaledTime - since:0.0}s {ms:0} ms on {page}{(did != null && Time.unscaledTime - didAt < 0.5f ? $", just after: {did}" : "")}{(collected ? ", a garbage collection" : "")}");
        }

        private static void ReportMenu()
        {
            foreach (var p in pages) BorrowedLightMod.Instance.Log($"Menu frames, {p.Key}: {p.Value.Ms / Mathf.Max(1, p.Value.Frames):0.0} ms on average of {p.Value.Frames}, {p.Value.Slow} slow (worst {p.Value.Worst:0} ms)");
            if (slow.Count > 0) BorrowedLightMod.Instance.Log($"Menu frames, each slow one: {string.Join(" | ", slow.ToArray())}");
            pages.Clear();
            slow.Clear();
            page = "the title and save menus";
            did = null;
        }

        private int menuFrames;
        private float menuMs;

        private void Report()
        {
            if (scene == "Menu_Title" && menuFrames > 0 && BorrowedLightMod.Instance != null)
            {
                int mg = GC.CollectionCount(0) - gcAtStart;
                BorrowedLightMod.Instance.Log($"Hitches in the title menu: {count} frame{(count == 1 ? "" : "s")} over {BorrowedLightMod.GS.MenuHitchMs} ms (worst {worst:0} ms) " +
                    $"of {menuFrames}, {menuMs / menuFrames:0.0} ms a frame on average, in {Time.unscaledTime - since:0} s; {mg} garbage collection{(mg == 1 ? "" : "s")} there");
                menuFrames = 0; menuMs = 0f;
                ReportMenu();
                return;
            }
            menuFrames = 0; menuMs = 0f;
            if (count == 0 || scene == null || BorrowedLightMod.Instance == null) return;
            int gcs = GC.CollectionCount(0) - gcAtStart;
            BorrowedLightMod.Instance.Log($"Hitches in {scene}: {count} frame{(count == 1 ? "" : "s")} over {BorrowedLightMod.GS.HitchMs} ms " +
                $"(worst {worst:0} ms) in {Time.unscaledTime - since:0} s; {gcs} garbage collection{(gcs == 1 ? "" : "s")} there");
        }
    }
}

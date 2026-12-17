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

        private void Report()
        {
            if (count == 0 || scene == null || BorrowedLightMod.Instance == null) return;
            int gcs = GC.CollectionCount(0) - gcAtStart;
            BorrowedLightMod.Instance.Log($"Hitches in {scene}: {count} frame{(count == 1 ? "" : "s")} over {BorrowedLightMod.GS.HitchMs} ms " +
                $"(worst {worst:0} ms) in {Time.unscaledTime - since:0} s; {gcs} garbage collection{(gcs == 1 ? "" : "s")} there");
        }
    }
}

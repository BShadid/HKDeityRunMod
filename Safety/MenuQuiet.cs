using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// 0.9.290 (user: the save menu runs smoothly with Borrowed Light switched off, ~30-36 ms a frame with it on).
    /// On the title screen none of the mod's in-game scripts has anything to do (no Knight, no run), yet each kept
    /// object's Update still ran every frame. While the title screen is up they're switched off, all but the menu
    /// pages' own (the blessing and tithe pages, their animated pictures, sounds) and the frame-time watch, and
    /// switched back on as a save loads. Coroutines they started keep running. What was switched off is logged
    /// (by kind), so the culprit can be narrowed down if this alone doesn't make the menu smooth.
    /// </summary>
    internal static class MenuQuiet
    {
        private static readonly List<MonoBehaviour> off = new List<MonoBehaviour>();
        private static bool quiet;

        private static readonly string[] Keep = { "DeitySelectPage", "TithePage", "TkUi", "Sfx", "Hitches", "BorrowedLightModeConstructor" };

        public static void OnScene(string scene)
        {
            bool menu = scene == "Menu_Title";
            if (menu && !quiet && BorrowedLightMod.GS.MenuQuiet) Quiet();
            else if (!menu && quiet) Wake();
        }

        private static bool Kept(MonoBehaviour mb)
        {
            string full = mb.GetType().FullName ?? "";
            return Keep.Any(k => full.Contains(k));
        }

        private static void Quiet()
        {
            quiet = true;
            off.Clear();
            var asm = typeof(BorrowedLightMod).Assembly;
            var kinds = new Dictionary<string, int>();
            foreach (MonoBehaviour mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (mb == null || !mb.enabled || mb.GetType().Assembly != asm || Kept(mb)) continue;
                if (mb.gameObject.hideFlags != HideFlags.None && !mb.gameObject.scene.IsValid()) continue;   // a prefab asset, not a live object
                mb.enabled = false;
                off.Add(mb);
                string k = mb.GetType().FullName.Replace("BorrowedLight.", "");
                kinds[k] = kinds.TryGetValue(k, out int n) ? n + 1 : 1;
            }
            BorrowedLightMod.Instance.Log($"Menu quiet: {off.Count} of the mod's scripts switched off on the title screen ({string.Join(", ", kinds.OrderByDescending(p => p.Value).Select(p => p.Value > 1 ? $"{p.Key} x{p.Value}" : p.Key))})");
        }

        private static void Wake()
        {
            quiet = false;
            int n = 0;
            foreach (MonoBehaviour mb in off) if (mb != null) { mb.enabled = true; n++; }
            off.Clear();
            BorrowedLightMod.Instance.Log($"Menu quiet: {n} script(s) switched back on");
        }
    }
}

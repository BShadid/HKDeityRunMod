using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// 0.11.1: finds what breaks the mouse pointer's search, and 0.11.2 mends it. Paused with the controller and then using the
    /// mouse (user), the game threw an error a frame in GraphicRaycaster.Raycast for the rest of the session: some picture was
    /// destroyed and is still on its canvas's list, and the search stops at it. Ours were the blessing menu's
    /// (<see cref="Blessings.DifficultySlider"/>), and don't do it any more. Should anything else, it's named (as far as
    /// something gone can be) and taken off the list, whichever mod's it was.
    /// </summary>
    internal static class PointerErrors
    {
        private static string nothingIn;

        public static void Hook() => Application.logMessageReceived += (message, stack, type) =>
        {
            if (type != LogType.Exception || stack == null || stack.IndexOf("GraphicRaycaster.Raycast", System.StringComparison.Ordinal) < 0) return;
            string room = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (room == nothingIn) return;   // looked already, in vain: not again for every frame's error
            try { Mend(room); }
            catch (System.Exception e) { nothingIn = room; Say($"couldn't look for the cause: {e}"); }
        };

        private static void Mend(string room)
        {
            var bad = new List<string>();
            var canvases = new List<string>();
            foreach (GraphicRaycaster r in Object.FindObjectsOfType<GraphicRaycaster>())
            {
                Canvas canvas = r.GetComponent<Canvas>();
                if (canvas == null) continue;
                canvases.Add(canvas.name);
                IList<Graphic> listed = GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas);   // the one the pointer goes by
                for (int i = listed.Count - 1; i >= 0; i--)   // by number: this list of Unity's can't be gone through with foreach
                {
                    Graphic g = listed[i];
                    if (g != null && g.GetComponent<CanvasRenderer>() != null) continue;
                    bad.Add($"{What(g)} on {canvas.name}");
                    GraphicRegistry.UnregisterGraphicForCanvas(canvas, g);
                    GraphicRegistry.UnregisterRaycastGraphicForCanvas(canvas, g);
                }
            }
            if (bad.Count > 0)
                Say($"{room}: taken off the pointer's list: {string.Join("; ", bad.Take(12).ToArray())}{(bad.Count > 12 ? $" and {bad.Count - 12} more" : "")}");
            else
                Say($"{room}: no broken picture found. Canvases that take the pointer: {string.Join(", ", canvases.ToArray())}");
            nothingIn = bad.Count > 0 ? null : room;
        }

        private static void Say(string s) => BorrowedLightMod.Instance.LogWarn("Pointer errors: " + s);

        /// <summary>A destroyed object has lost its name, but not its type, its words or its mod.</summary>
        private static string What(Graphic g)
        {
            if (ReferenceEquals(g, null)) return "nothing at all";
            System.Type type = g.GetType();
            string words = g is Text t && !string.IsNullOrEmpty(t.text) ? $" \"{(t.text.Length > 40 ? t.text.Substring(0, 40) : t.text)}\"" : "";
            if (g == null) return $"a destroyed {type.Name}{words} ({type.Assembly.GetName().Name})";
            string path = g.name;
            for (Transform up = g.transform.parent; up != null; up = up.parent) path = up.name + "/" + path;
            return $"{path}, a {type.Name}{words} with no renderer";
        }
    }
}

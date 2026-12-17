using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// With LogSceneObjects on, every room entered (and a few rooms always) (in any save) logs the full path of objects that
    /// look like NPCs, so they can be preloaded or found later. For finding Sheo, and lost Bretta.
    /// </summary>
    internal static class SceneScout
    {
        private static readonly string[] Hints = { "NPC", "Sheo", "Bretta", "Nailsmith", "Dazed", "Relic", "Lemm", "Dealer", "Divine" };

        // Rooms scouted even with the setting off: lost Bretta's room, plus any NPC home room whose figure failed to preload.
        private static readonly HashSet<string> Always = new HashSet<string> { "Fungus2_23", "Ruins1_05b", "Ruins1_27", "Grimm_Divine" };

        public static void Log(UnityEngine.SceneManagement.Scene scene)
        {
            if (!BorrowedLightMod.GS.LogSceneObjects && !Always.Contains(scene.name) && !NpcRoster.MissingScenes.Contains(scene.name)) return;
            var found = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects()) Walk(root.transform, root.name, found);
            BorrowedLightMod.Instance.Log($"Scout {scene.name}: {(found.Count == 0 ? "nothing NPC-like" : string.Join("; ", found))}");
            if (Surroundings.TryGetValue(scene.name, out string npc)) LogAround(scene, npc);
        }

        // NPCs whose home-room props matter (Lemm is drawn standing behind a counter): log what's drawn around them.
        private static readonly Dictionary<string, string> Surroundings = new Dictionary<string, string> { ["Ruins1_05b"] = "Relic Dealer" };

        private static void LogAround(UnityEngine.SceneManagement.Scene scene, string npcName)
        {
            GameObject npc = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject).FirstOrDefault(g => g.name == npcName);
            if (npc == null) { BorrowedLightMod.Instance.Log($"Scout {scene.name}: no {npcName} to look around"); return; }
            Vector3 c = npc.transform.position;
            var near = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                {
                    Bounds b = r.bounds;
                    if (Mathf.Abs(b.center.x - c.x) > 5f || Mathf.Abs(b.center.y - c.y) > 4f) continue;
                    near.Add($"{Path(r.transform)} [{r.GetType().Name}] centre ({b.center.x - c.x:0.0}, {b.center.y - c.y:0.0}) size ({b.size.x:0.0}, {b.size.y:0.0}) z {r.transform.position.z:0.0}");
                }
            BorrowedLightMod.Instance.Log($"Scout {scene.name}: drawn around {npcName} (x, y from it):\n  {string.Join("\n  ", near)}");
        }

        private static string Path(Transform t) => t.parent == null ? t.name : $"{Path(t.parent)}/{t.name}";

        private static void Walk(Transform t, string path, List<string> found)
        {
            if (Hints.Any(h => t.name.Contains(h)))
                found.Add($"{path}{(t.gameObject.activeSelf ? "" : " (inactive)")}");
            foreach (Transform child in t) Walk(child, $"{path}/{child.name}", found);
        }
    }
}

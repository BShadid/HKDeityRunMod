using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DeityRun.Hub
{
    /// <summary>Someone who can be rescued in a loop and move into Dirtmouth.</summary>
    public sealed class Npc
    {
        public string Id;
        public string Name;
        public string Scene;              // their home room in the base game
        public string[] Paths;            // object paths to preload there; the first one found is used
        public float SpotX;               // their place in Dirtmouth, in units right of the bench
        public bool FaceRight;
        public string[] Props = new string[0];   // pieces of their home room that come along (Lemm's counter), kept at the same offset from them
        public string LostScene;          // where a "lost" pose of them exists in the base game (for rescues in loop rooms)
        public string LostPath;
    }

    /// <summary>
    /// The rescuable NPCs, and their figures preloaded from their home rooms. Object names come from
    /// ItemChanger's shop and Nailmaster locations where it knows them; the rest are best guesses, and
    /// the log says which were found.
    /// </summary>
    internal static class NpcRoster
    {
        // Spots: the open street left of the Dirtmouth bench (measured in 0.2.0: the right side has a
        // shop front, a fence and Iselda's building; the left is clear to the Grimm Troupe's tent
        // site at about -45). About 5 units apart, all facing the bench.
        public static readonly List<Npc> All = new List<Npc>
        {
            new Npc { Id = "Salubra", Name = "Salubra", Scene = "Room_Charm_Shop", Paths = new[] { "Charm Slug" }, SpotX = -10f, FaceRight = true },
            new Npc { Id = "LegEater", Name = "Leg Eater", Scene = "Fungus2_26", Paths = new[] { "Leg Eater" }, SpotX = -15f, FaceRight = true },
            new Npc { Id = "Nailsmith", Name = "The Nailsmith", Scene = "Room_nailsmith", Paths = new[] { "Nailsmith" }, SpotX = -20f, FaceRight = true },
            new Npc { Id = "Lemm", Name = "Lemm", Scene = "Ruins1_05b", Paths = new[] { "Relic Dealer" }, Props = new[] { "antique_shop/antique_r_0006_a", "antique_shop/antique_r_0007_a" }, SpotX = -26.5f, FaceRight = true },
            new Npc { Id = "Mato", Name = "Mato", Scene = "Room_nailmaster", Paths = new[] { "NM Mato NPC" }, SpotX = -33f, FaceRight = true },
            new Npc { Id = "Sheo", Name = "Sheo", Scene = "Room_nailmaster_02", Paths = new[] { "NM Parent/Painting/NM Sheo NPC" }, SpotX = -39f, FaceRight = true },
            new Npc { Id = "Oro", Name = "Oro", Scene = "Room_nailmaster_03", Paths = new[] { "NM Oro NPC" }, SpotX = -45f, FaceRight = true },
            // Bretta needs no copy: Dirtmouth has its own Bretta, shown once she's rescued (see DirtmouthFigures).
            new Npc { Id = "Bretta", Name = "Bretta", Scene = null, Paths = new string[0], LostScene = "Fungus2_23", LostPath = "Bretta Dazed" },
        };

        public static Npc Get(string id) => All.FirstOrDefault(n => n.Id == id);

        private static readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>();

        /// <summary>Home rooms whose figure couldn't be preloaded; the scout logs them on every visit.</summary>
        public static readonly HashSet<string> MissingScenes = new HashSet<string>();

        private static readonly Dictionary<string, GameObject> lostTemplates = new Dictionary<string, GameObject>();

        /// <summary>A home-room prop and where it sat relative to its NPC.</summary>
        public sealed class Prop { public GameObject Template; public Vector3 Offset; }
        private static readonly Dictionary<string, List<Prop>> props = new Dictionary<string, List<Prop>>();
        public static List<Prop> PropsOf(string id) => props.TryGetValue(id, out var l) ? l : new List<Prop>();

        public static List<(string, string)> PreloadNames() =>
            All.Where(n => n.Scene != null).SelectMany(n => n.Paths.Concat(n.Props).Select(p => (n.Scene, p)))
               .Concat(All.Where(n => n.LostScene != null).Select(n => (n.LostScene, n.LostPath)))
               .ToList();

        /// <summary>The lost pose of an NPC (Bretta dazed in Fungal Wastes), for rescues in loop rooms; null if there is none.</summary>
        public static GameObject LostTemplate(string id) => lostTemplates.TryGetValue(id, out GameObject go) ? go : null;

        /// <summary>Keeps one preloaded figure per NPC, and logs what each is made of (for the stages that need its state machines).</summary>
        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            foreach (Npc n in All.Where(n => n.LostScene != null))
            {
                if (preloaded != null && preloaded.TryGetValue(n.LostScene, out var lost)
                    && lost.TryGetValue(n.LostPath, out GameObject go) && go != null)
                {
                    Object.DontDestroyOnLoad(go);
                    go.SetActive(false);
                    lostTemplates[n.Id] = go;
                    DeityRunMod.Instance.Log($"Hub: lost {n.Name} preloaded from {n.LostScene}/{n.LostPath}\n{Describe(go)}");
                }
                else DeityRunMod.Instance.LogWarn($"Hub: no lost figure for {n.Name} at {n.LostScene}/{n.LostPath}");
            }

            foreach (Npc n in All)
            {
                if (n.Scene == null) continue;
                GameObject found = null;
                Dictionary<string, GameObject> objects = null;
                if (preloaded != null && preloaded.TryGetValue(n.Scene, out objects))
                    foreach (string p in n.Paths)
                        if (objects.TryGetValue(p, out GameObject go) && go != null) { found = go; break; }

                if (found == null)
                {
                    DeityRunMod.Instance.LogWarn($"Hub: no figure for {n.Name} in {n.Scene} (tried {string.Join(", ", n.Paths)}); visiting {n.Scene} will log where it is");
                    MissingScenes.Add(n.Scene);
                    continue;
                }
                Object.DontDestroyOnLoad(found);
                found.SetActive(false);
                templates[n.Id] = found;
                foreach (string path in n.Props)
                {
                    if (objects.TryGetValue(path, out GameObject prop) && prop != null)
                    {
                        Object.DontDestroyOnLoad(prop);
                        prop.SetActive(false);
                        Vector3 off = prop.transform.position - found.transform.position;
                        if (!props.ContainsKey(n.Id)) props[n.Id] = new List<Prop>();
                        props[n.Id].Add(new Prop { Template = prop, Offset = off });
                        DeityRunMod.Instance.Log($"Hub: {n.Name}'s prop {path} at ({off.x:0.00}, {off.y:0.00}, {off.z:0.00}) from them, scale {prop.transform.localScale}");
                    }
                    else DeityRunMod.Instance.LogWarn($"Hub: no prop {path} for {n.Name} in {n.Scene}");
                }
                DeityRunMod.Instance.Log($"Hub: {n.Name} preloaded from {n.Scene}/{found.name}\n{Describe(found)}");
            }
        }

        public static GameObject Template(string id) => templates.TryGetValue(id, out GameObject go) ? go : null;

        /// <summary>An object's children and state machines (with their states), two levels deep.</summary>
        public static string Describe(GameObject go, int depth = 0)
        {
            var sb = new StringBuilder();
            string pad = new string(' ', 2 + depth * 2);
            var components = go.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name);
            sb.Append($"{pad}{go.name} [{string.Join(", ", components)}]\n");
            foreach (PlayMakerFSM fsm in go.GetComponents<PlayMakerFSM>())
                sb.Append($"{pad}  FSM \"{fsm.FsmName}\": {string.Join(", ", fsm.FsmStates.Select(s => s.Name))}\n");
            if (depth < 2)
                foreach (Transform child in go.transform)
                    sb.Append(Describe(child.gameObject, depth + 1));
            return sb.ToString();
        }
    }
}

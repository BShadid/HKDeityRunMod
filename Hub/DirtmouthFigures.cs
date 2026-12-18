using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Rescued NPCs standing in Dirtmouth. Stage 1 of the hub: figures only. Their own state machines
    /// are switched off (they expect their home rooms), so they idle in place; talking to them and
    /// their shops come in later stages.
    ///
    /// Spots are measured from the Dirtmouth bench, so they hold whatever the room's coordinates are.
    /// Every Town object near the street is logged once, to place the figures well from a screenshot.
    /// </summary>
    internal static class DirtmouthFigures
    {
        private static readonly List<GameObject> placed = new List<GameObject>();
        private static bool loggedTown;

        public static void OnTown()
        {
            placed.Clear();   // the old room's copies went with it
            GameObject bench = GameObject.Find("RestBench");
            if (bench == null)
            {
                BorrowedLightMod.Instance.LogWarn("Hub: no RestBench in Dirtmouth to place figures by");
                return;
            }
            Vector3 origin = bench.transform.position;
            if (!loggedTown) LogTown(origin);

            // The street is flat, but things stand on it at some spots (with the Grimm Troupe in town,
            // something under Lemm's spot lifted him 2.5 units too high). Its height is the middle of
            // many readings along it.
            var readings = new List<float>();
            for (float dx = -6f; dx >= -48f; dx -= 2f)
            {
                float? y = FigureBuilder.FloorBelow(new Vector2(origin.x + dx, origin.y + 4f), 12f);
                if (y.HasValue) readings.Add(y.Value);
            }
            readings.Sort();
            float? street = readings.Count > 0 ? readings[readings.Count / 2] : (float?)null;

            // With the Grimm Troupe in town, its tents and lamps fill the street's left end: the
            // Nailmasters stand right of the bench instead, facing it, at spots clear of doors.
            bool troupe = PlayerData.instance.GetBool(nameof(PlayerData.troupeInTown));
            Dictionary<string, float> troupeSpots = troupe && street.HasValue ? RightSpots(origin, street.Value) : new Dictionary<string, float>();
            var leftTroupeSpots = new Dictionary<string, float>();
            if (troupe) leftTroupeSpots["Oro"] = OroTroupeSpot;

            foreach (Npc n in NpcRoster.All)
            {
                if (n.Scene == null || !IsRescued(n.Id)) continue;
                if (Market.MovedIn(n.Id)) continue;   // trading in the plaza now
                GameObject template = NpcRoster.Template(n.Id);
                if (template == null) continue;

                bool moved = troupeSpots.TryGetValue(n.Id, out float spotX);
                if (!moved && !leftTroupeSpots.TryGetValue(n.Id, out spotX)) spotX = n.SpotX;
                bool faceRight = moved ? false : n.FaceRight;
                var group = FigureBuilder.Build(n, template, new Vector3(origin.x + spotX, origin.y, 0f), faceRight, n.Name);
                float? below = street.HasValue
                    ? FigureBuilder.GroundTo(group, street.Value, onlyLift: true)
                    : FigureBuilder.Ground(group, onlyLift: true);
                if (below.HasValue && loggedGround.Add(n.Id))
                {
                    BorrowedLightMod.Instance.Log($"Hub: {n.Name} sprite bottom {-below.Value:0.00} from the street{(below.Value > FigureBuilder.SinkTolerance ? $", lifted {below.Value:0.00}" : "")}");
                    // Each piece's bottom against the street, and the floor right under the figure, to tell a stray reading from a stray sprite.
                    float? under = FigureBuilder.FloorBelow(new Vector2(origin.x + spotX, origin.y + 4f), 12f);
                    BorrowedLightMod.Instance.Log($"Hub:   street {street:0.00}, floor under {n.Name} {under:0.00}; pieces' bottoms: " +
                        string.Join(", ", group.Select(g => g.GetComponent<Renderer>()).Where(r => r != null).Select(r => $"{r.name} {r.bounds.min.y - (street ?? 0f):0.00}")));
                }
                // Something to say until their shops and lessons open (hub stages 3 and 4).
                if (TownLines.TryGetValue(n.Id, out string line))
                    Talk.Make(group[0], n.Name, () => line, null);
                placed.AddRange(group);
            }
            if (placed.Count > 0) GameManager.instance.StartCoroutine(KeepElderbugClear(origin));
            if (placed.Count > 0)
                BorrowedLightMod.Instance.Log($"Hub: in Dirtmouth: {string.Join(", ", placed.Where(f => !f.name.EndsWith(" prop")).Select(f => f.name.Substring(f.name.IndexOf(' ') + 1)))}");
        }

        private static readonly HashSet<string> loggedGround = new HashSet<string>();

        // Placeholders, replaced as each one's shop or lesson is built.
        private static readonly Dictionary<string, string> TownLines = new Dictionary<string, string>
        {
            ["Salubra"] = "Welcome back, darling! My wares are still packed away, I'm afraid.<br>Do come and see me again soon.",
            ["LegEater"] = "Still unpacking. Nothing for sale yet.<br>Come back later. Keep your legs.",
            ["Nailsmith"] = "The forge isn't hot yet.<br>When it is, bring me that nail. And ore, if you find any.",
            ["Lemm"] = "Relics? Not today. I'm still sorting what I have.<br>Come back when I've set up properly.",
            ["Mato"] = "Ha! Training will have to wait, little warrior.<br>A street's no place for it. Once the City's plaza is quiet, I'll take my old hall again.",
            ["Sheo"] = "This town's light is so grey.<br>Clear the way through the City's plaza, and I'll paint and teach in my own hut once more.",
            ["Oro"] = "...Leave me be.<br>When the City's plaza is clear, find me in my hut. Not before.",
        };

        // Right of the bench there's level street between the doors for two of them (Mato 14.5 and
        // Sheo 26.5 in 0.3.2; past Bretta's house the street climbs). Oro, the brother who keeps to
        // himself, stays on the left, in the gap between Lemm's counter and the Troupe's red lantern.
        private static readonly string[] Nailmasters = { "Mato", "Sheo" };
        private const float OroTroupeSpot = -34.5f;

        /// <summary>
        /// Spots right of the bench for Mato and Sheo while the Troupe is in town: going right from
        /// the bench, the first places at least 6 units apart that are 4 units clear of every door and
        /// standing NPC, over level street (not the well or a step). Logged once per visit.
        /// </summary>
        private static Dictionary<string, float> RightSpots(Vector3 bench, float street)
        {
            var blockers = new List<(string, float)>();
            foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>())
                if (tp.gameObject.scene.name == "Town") blockers.Add((tp.name, tp.transform.position.x - bench.x));
            foreach (Transform t in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                         .SelectMany(r => r.GetComponentsInChildren<Transform>()))
            {
                GameObject g = t.gameObject;
                bool npc = g.name.Contains("NPC") || g.name.StartsWith("Elderbug") || g.name.StartsWith("Bretta");
                if (npc && g.activeInHierarchy && g.GetComponent<Renderer>() != null)
                    blockers.Add((g.name, g.transform.position.x - bench.x));
            }
            blockers.Add(("bench", 0f));

            var spots = new Dictionary<string, float>();
            float last = float.NegativeInfinity;
            int next = 0;
            for (float x = 7f; x <= 70f && next < Nailmasters.Length; x += 0.5f)
            {
                if (x - last < 6f) continue;
                if (blockers.Any(b => Mathf.Abs(b.Item2 - x) < 4f)) continue;
                float? floor = FigureBuilder.FloorBelow(new Vector2(bench.x + x, bench.y + 4f), 12f);
                if (!floor.HasValue || Mathf.Abs(floor.Value - street) > 0.4f) continue;
                spots[Nailmasters[next++]] = x;
                last = x;
            }
            BorrowedLightMod.Instance.Log($"Hub: Troupe in town; Nailmasters' spots right of the bench: " +
                $"{string.Join(", ", spots.Select(kv => $"{kv.Key} {kv.Value:0.0}"))}" +
                $"{(next < Nailmasters.Length ? $" (no room for {string.Join(", ", Nailmasters.Skip(next))}: they keep their usual spots)" : "")}. " +
                $"Kept clear of: {string.Join(", ", blockers.Where(b => b.Item2 > 0f && b.Item2 < 75f).OrderBy(b => b.Item2).Select(b => $"{b.Item1} {b.Item2:0.0}"))}");
            return spots;
        }

        /// <summary>
        /// Elderbug moves around Dirtmouth as the game goes on; with the Grimm Troupe in town he stood
        /// under Lemm's counter. If he's among the figures, he goes back to his spot beside the bench.
        /// A few frames late, after his own state machine has placed him.
        /// </summary>
        private static System.Collections.IEnumerator KeepElderbugClear(Vector3 bench)
        {
            for (int i = 0; i < 3; i++) yield return null;
            GameObject elderbug = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .FirstOrDefault(g => g.name.StartsWith("Elderbug") && g.activeInHierarchy && g.GetComponent<Renderer>() != null);
            if (elderbug == null) yield break;
            Vector3 p = elderbug.transform.position;
            float dx = p.x - bench.x;
            if (dx > -48f && dx < -7.5f)
            {
                elderbug.transform.position = new Vector3(bench.x + ElderbugSpot, p.y, p.z);
                BorrowedLightMod.Instance.Log($"Hub: Elderbug stood among the figures at {dx:0.0}; moved back to {ElderbugSpot:0.0}");
            }
        }

        private const float ElderbugSpot = -5.3f;   // where he stands beside the bench (from screenshots)


        public static bool IsRescued(string id) =>
            BorrowedLightMod.GS.TestRescueAll || BorrowedLightMod.LS.Rescued.Contains(id);

        /// <summary>
        /// Dirtmouth's own Bretta appears once the game thinks she's rescued. In a Borrowed Light run that's
        /// when she's rescued in a loop; in any other save the game decides as usual.
        /// </summary>
        public static void Hook()
        {
            Modding.ModHooks.GetPlayerBoolHook += (name, orig) =>
                name == nameof(PlayerData.brettaRescued) && BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight
                    ? IsRescued("Bretta")
                    : orig;
            // If her own room (Fungus2_23) turns up in a loop, rescuing her there the base-game way counts too.
            Modding.ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.brettaRescued) && value && BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight)
                    BorrowedLightMod.LS.Rescued.Add("Bretta");
                return value;
            };
        }

        /// <summary>Where things are along Dirtmouth's street, relative to the bench, once per session.</summary>
        private static void LogTown(Vector3 origin)
        {
            loggedTown = true;
            var near = new List<string>();
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                Vector3 d = root.transform.position - origin;
                if (Mathf.Abs(d.y) < 6f && Mathf.Abs(d.x) < 80f)
                    near.Add($"{root.name} ({d.x:0.0}, {d.y:0.0})");
            }
            BorrowedLightMod.Instance.Log($"Hub: Dirtmouth bench at {origin}; objects near the street (x, y from it): {string.Join("; ", near)}");
        }
    }
}

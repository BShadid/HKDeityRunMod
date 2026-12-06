using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DeityRun.Run
{
    /// <summary>
    /// Each loop wears one area's look and sound: every room of the loop takes that area's colour
    /// grading, saturation, ambient light, the light around the Knight, its drifting particles, its
    /// footstep sounds, and its music and ambience. The rooms themselves (walls, props) stay theirs.
    ///
    /// How: every room has a "_SceneManager" object whose settings the game applies when the room
    /// starts. One room of each area is preloaded at launch, and a loop room's settings are
    /// overwritten with the chosen area's as it loads, before the game applies them. The area
    /// itself (mapZone: the map, the area's name, the stag) is left alone; only the particles are
    /// borrowed, through the setting the game has for that (overrideParticlesWith).
    ///
    /// Settings are copied by name, so one the game doesn't have is skipped and logged.
    /// </summary>
    internal static class LoopStyle
    {
        public sealed class Style
        {
            public string Name;
            public string Donor;   // the room whose settings the loop wears
        }

        public static readonly Style[] Styles =
        {
            new Style { Name = "Forgotten Crossroads", Donor = "Crossroads_13" },
            new Style { Name = "Greenpath", Donor = "Fungus1_03" },
            new Style { Name = "Fungal Wastes", Donor = "Fungus2_03" },
            new Style { Name = "City of Tears", Donor = "Ruins1_03" },
            new Style { Name = "Royal Waterways", Donor = "Waterways_02" },
            new Style { Name = "Fog Canyon", Donor = "Fungus3_26" },
            new Style { Name = "Deepnest", Donor = "Deepnest_02" },
            new Style { Name = "Crystal Peak", Donor = "Mines_02" },
            new Style { Name = "Queen's Gardens", Donor = "Fungus3_04" },
            new Style { Name = "Kingdom's Edge", Donor = "Deepnest_East_03" },
            // Ancient Basin (Abyss_04) was dropped in 0.9.22: its music cue is silent, and a whole loop
            // with only the ambience felt uncanny. Basin rooms still turn up in loops 10-12 wearing others.
            new Style { Name = "Resting Grounds", Donor = "RestingGrounds_05" },
            new Style { Name = "Howling Cliffs", Donor = "Cliffs_01" },
            new Style { Name = "The Hive", Donor = "Hive_01" },
        };

        private const string ManagerObject = "_SceneManager";

        // What's copied. Darkness isn't (some areas need a lantern the run never gives), and neither
        // is mapZone (the map and area names must stay true to the room).
        private static readonly string[] Copied =
        {
            "saturation", "ignorePlatformSaturationModifiers", "redChannel", "greenChannel", "blueChannel",
            "defaultColor", "defaultIntensity", "heroLightColor", "environmentType", "noParticles",
            "musicCue", "atmosCue", "musicSnapshot", "atmosSnapshot", "enviroSnapshot",
            "musicDelayTime", "musicTransitionTime",
        };

        private static readonly Dictionary<string, Component> donors = new Dictionary<string, Component>();
        private static bool loggedFields;

        public static List<(string, string)> PreloadNames() =>
            DeityRunMod.GS.LoopStyles ? Styles.Select(s => (s.Donor, ManagerObject)).ToList() : new List<(string, string)>();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            foreach (Style s in Styles)
            {
                if (!preloaded.TryGetValue(s.Donor, out var objects) || !objects.TryGetValue(ManagerObject, out GameObject go) || go == null)
                {
                    if (DeityRunMod.GS.LoopStyles) DeityRunMod.Instance.LogWarn($"Loop style: {s.Name}'s room {s.Donor} wasn't preloaded");
                    continue;
                }
                Component sm = go.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "SceneManager");
                if (sm == null) { DeityRunMod.Instance.LogWarn($"Loop style: {s.Donor}/{ManagerObject} has no SceneManager"); continue; }
                donors[s.Name] = sm;
            }
            if (donors.Count > 0) DeityRunMod.Instance.Log($"Loop styles ready: {string.Join(", ", donors.Keys)}");
            // What each style plays, so another silent one can be spotted from the log (0.9.22).
            if (donors.Count > 0)
                DeityRunMod.Instance.Log("Loop style music: " + string.Join("; ", donors.Select(d =>
                    $"{d.Key}: {CueName(d.Value, "musicCue")} / {CueName(d.Value, "atmosCue")}")));
        }

        public static void Hook()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>
        /// The loop's style: drawn from the run's seed, never the same as the loop before.
        /// ForceLoopStyle (an area's name) overrides it for testing.
        /// </summary>
        public static Style For(int loop)
        {
            if (!DeityRunMod.GS.LoopStyles || donors.Count == 0) return null;
            if (!string.IsNullOrEmpty(DeityRunMod.GS.ForceLoopStyle))
                return Styles.FirstOrDefault(s => s.Name.Equals(DeityRunMod.GS.ForceLoopStyle, StringComparison.OrdinalIgnoreCase) && donors.ContainsKey(s.Name));
            List<Style> ready = Styles.Where(s => donors.ContainsKey(s.Name)).ToList();
            Style previous = null;
            for (int l = 1; l <= loop; l++)
            {
                var rng = new System.Random(unchecked(DeityRunMod.LS.RunSeed * 7919 + l * 104729));
                List<Style> options = ready.Where(s => s != previous).ToList();
                if (options.Count == 0) options = ready;
                Style pick = options[rng.Next(options.Count)];
                if (l == loop) return pick;
                previous = pick;
            }
            return null;
        }

        /// <summary>
        /// A room has loaded (its objects are awake, but haven't started): if it's one of the loop's
        /// rooms, give it the loop's style. The well's room loads before the loop has started, so
        /// it's recognised by coming from Dirtmouth.
        /// </summary>
        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            try
            {
                LocalSettings ls = DeityRunMod.LS;
                if (ls == null || !ls.IsDeityRun || !DeityRunMod.GS.LoopStyles) return;
                bool inLoop = ls.LoopActive && LoopChain.IsChainScene(scene.name);
                bool startingLoop = !ls.LoopActive && scene.name == LoopChain.StartScene && DeityRunMod.LastRoom == LoopChain.HubScene;
                if (!inLoop && !startingLoop) return;

                DeityRunMod.EnsureRunSeed();
                Style style = For(ls.LoopsCompleted + 1);
                if (style == null || !donors.TryGetValue(style.Name, out Component donor)) return;

                GameObject managerGo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == ManagerObject);
                Component target = managerGo?.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "SceneManager");
                if (target == null)
                {
                    // Not at the top under its usual name: look through the whole room (0.8.8).
                    target = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                        .FirstOrDefault(c => c != null && c.GetType().Name == "SceneManager");
                    if (target == null)
                    {
                        // An additive boss scene has none: the room's own manager already has the style.
                        if (!scene.name.Contains("_boss")) DeityRunMod.Instance.Log($"Loop style: {scene.name} has no scene manager; it keeps its own look");
                        return;
                    }
                    DeityRunMod.Instance.Log($"Loop style: {scene.name}'s scene manager is at {PathOf(target.transform)}, not at the top");
                }
                Apply(style, donor, target, scene.name);
                QuietRegions(scene);
            }
            catch (Exception e)
            {
                DeityRunMod.Instance.LogError($"Loop style: {e.Message}");
            }
        }

        /// <summary>
        /// Some rooms change their own music, ambience or colour as the Knight walks through them,
        /// with trigger regions, which put the room's own back over the loop's style (seen in 0.8.7,
        /// rooms not yet named). Those regions are switched off: components on a trigger whose type
        /// names music, ambience, a sound snapshot, colour or lighting, and state machines on a
        /// trigger that play music or change the sound. Enemies and exits are left alone. What was
        /// switched off is logged, and so is anything else in the room that changes the music (a
        /// boss's fight music, say), so a room that still breaks the style can be found.
        /// </summary>
        private static readonly string[] RegionWords = { "music", "atmos", "snapshot", "audiozone", "color", "colour", "lighting" };
        private static readonly string[] SoundActions = { "ApplyMusicCue", "TransitionToAudioSnapshot", "ApplyAtmosCue", "PlayMusic", "SetMusic" };

        private static void QuietRegions(UnityEngine.SceneManagement.Scene scene)
        {
            var off = new List<string>();
            var other = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    if (go.GetComponent<TransitionPoint>() != null || go.GetComponentInParent<HealthManager>() != null) continue;
                    // A battle's or boss's trigger starts the fight as well as its music: never touched.
                    string path = PathOf(t);
                    string lowerPath = path.ToLower();
                    bool battle = lowerPath.Contains("battle") || lowerPath.Contains("boss");
                    bool trigger = !battle && go.GetComponents<Collider2D>().Any(c => c.isTrigger);
                    foreach (MonoBehaviour mb in go.GetComponents<MonoBehaviour>())
                    {
                        if (mb == null || mb is PlayMakerFSM || mb.GetType().Name == "SceneManager") continue;
                        string type = mb.GetType().Name.ToLower();
                        if (!RegionWords.Any(w => type.Contains(w))) continue;
                        if (trigger) { mb.enabled = false; off.Add($"{PathOf(t)} ({mb.GetType().Name})"); }
                        else other.Add($"{PathOf(t)} ({mb.GetType().Name})");
                    }
                    foreach (PlayMakerFSM fsm in go.GetComponents<PlayMakerFSM>())
                    {
                        string action = SoundActionIn(fsm);
                        if (action == null) continue;
                        // Only a machine that's there for the sound: named for it, on an object named for it.
                        string names = (fsm.FsmName + " " + go.name).ToLower();
                        bool soundOnly = new[] { "music", "atmos", "audio", "region", "snapshot" }.Any(w => names.Contains(w));
                        if (trigger && soundOnly) { fsm.enabled = false; off.Add($"{PathOf(t)} (state machine {fsm.FsmName}: {action})"); }
                        else other.Add($"{PathOf(t)} (state machine {fsm.FsmName}: {action})");
                    }
                }
            if (off.Count > 0) DeityRunMod.Instance.Log($"Loop style: switched off {scene.name}'s own sound and colour regions: {string.Join("; ", off)}");
            if (other.Count > 0) DeityRunMod.Instance.Log($"Loop style: also in {scene.name}, left on: {string.Join("; ", other.Take(12))}");
        }

        private static string SoundActionIn(PlayMakerFSM fsm)
        {
            foreach (HutongGames.PlayMaker.FsmState state in fsm.FsmStates)
            {
                HutongGames.PlayMaker.FsmStateAction[] actions;
                try { actions = state.Actions; } catch { continue; }
                if (actions == null) continue;
                foreach (var a in actions)
                    if (a != null && SoundActions.Contains(a.GetType().Name)) return a.GetType().Name;
            }
            return null;
        }

        private static string CueName(Component manager, string field)
        {
            try
            {
                object v = manager.GetType().GetField(field, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(manager);
                return v is UnityEngine.Object o && o != null ? o.name : "none";
            }
            catch { return "?"; }
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : $"{PathOf(t.parent)}/{t.name}";

        private static void Apply(Style style, Component donor, Component target, string room)
        {
            Type t = target.GetType();
            var copied = new List<string>();
            var missing = new List<string>();
            foreach (string name in Copied)
            {
                FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f == null) { missing.Add(name); continue; }
                object value = f.GetValue(donor);
                // A missing sound in the donor means "keep what's playing", not "silence".
                if (value == null || (value is UnityEngine.Object o && o == null)) continue;
                f.SetValue(target, value);
                copied.Add(name);
            }
            // The donor's particles, through the game's own override.
            FieldInfo zone = t.GetField("mapZone", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo particles = t.GetField("overrideParticlesWith", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (zone != null && particles != null && particles.FieldType == zone.FieldType)
            {
                particles.SetValue(target, zone.GetValue(donor));
                copied.Add("particles");
            }
            else missing.Add("overrideParticlesWith");

            if (!loggedFields)
            {
                loggedFields = true;
                DeityRunMod.Instance.Log($"Loop style: copies {string.Join(", ", copied)}" +
                    (missing.Count > 0 ? $"; the game has no {string.Join(", ", missing)}" : ""));
            }
            DeityRunMod.Instance.Log($"Loop style: {room} wears {style.Name}");
        }
    }
}

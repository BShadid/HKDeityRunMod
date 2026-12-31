using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Run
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
            public bool Empty;     // no music, only the wind: for Go Alone runs only (0.9.93)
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
            new Style { Name = "Resting Grounds", Donor = "RestingGrounds_05", Empty = true },   // its music never plays when worn (0.9.146): empty, so Go Alone only
            new Style { Name = "The Hive", Donor = "Hive_01" },
            // The empty ones (0.9.93): no music, only the ambience. Uncanny for a blessed run (Ancient
            // Basin was dropped for that in 0.9.22), right for a Knight who goes alone: their loops
            // wear only these, and Dirtmouth's music is hushed for them too.
            new Style { Name = "Howling Cliffs", Donor = "Cliffs_01", Empty = true },
            new Style { Name = "Ancient Basin", Donor = "Abyss_04", Empty = true },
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
        private static bool loggedFields, infectedLogged;

        public static List<(string, string)> PreloadNames() =>
            BorrowedLightMod.GS.LoopStyles ? Styles.Select(s => (s.Donor, ManagerObject)).ToList() : new List<(string, string)>();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            foreach (Style s in Styles)
            {
                if (!preloaded.TryGetValue(s.Donor, out var objects) || !objects.TryGetValue(ManagerObject, out GameObject go) || go == null)
                {
                    if (BorrowedLightMod.GS.LoopStyles) BorrowedLightMod.Instance.LogWarn($"Loop style: {s.Name}'s room {s.Donor} wasn't preloaded");
                    continue;
                }
                Component sm = go.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "SceneManager");
                if (sm == null) { BorrowedLightMod.Instance.LogWarn($"Loop style: {s.Donor}/{ManagerObject} has no SceneManager"); continue; }
                donors[s.Name] = sm;
            }
            if (donors.Count > 0) BorrowedLightMod.Instance.Log($"Loop styles ready: {string.Join(", ", donors.Keys)}");
            // What each style plays, so another silent one can be spotted from the log (0.9.22).
            if (donors.Count > 0)
                BorrowedLightMod.Instance.Log("Loop style music: " + string.Join("; ", donors.Select(d =>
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
            if (!BorrowedLightMod.GS.LoopStyles || donors.Count == 0) return null;
            if (!string.IsNullOrEmpty(BorrowedLightMod.GS.ForceLoopStyle))
                return Styles.FirstOrDefault(s => s.Name.Equals(BorrowedLightMod.GS.ForceLoopStyle, StringComparison.OrdinalIgnoreCase) && donors.ContainsKey(s.Name));
            // Blessed runs wear the lively styles, Go Alone runs the empty ones (0.9.93).
            bool alone = IsAlone();
            List<Style> ready = Styles.Where(s => donors.ContainsKey(s.Name) && s.Empty == alone).ToList();
            if (ready.Count == 0) ready = Styles.Where(s => donors.ContainsKey(s.Name)).ToList();
            Style previous = null;
            for (int l = 1; l <= loop; l++)
            {
                var rng = new System.Random(unchecked(BorrowedLightMod.LS.RunSeed * 7919 + l * 104729));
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
        internal static bool IsAlone()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            return ls != null && (string.IsNullOrEmpty(ls.Deity) || ls.Deity == "Alone");
        }

        /// <summary>
        /// A Go Alone run's Dirtmouth (0.9.93): its music cue is swapped for Ancient Basin's silent one,
        /// so only the wind is heard. The ambience and everything else stay the town's own.
        /// </summary>
        private static void HushTown(UnityEngine.SceneManagement.Scene scene)
        {
            if (!donors.TryGetValue("Ancient Basin", out Component basin)) { BorrowedLightMod.Instance.LogWarn("Loop style: no Ancient Basin to hush Dirtmouth with"); return; }
            Component target = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .FirstOrDefault(c => c != null && c.GetType().Name == "SceneManager");
            FieldInfo cue = target?.GetType().GetField("musicCue", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (cue == null) { BorrowedLightMod.Instance.LogWarn("Loop style: Dirtmouth's scene manager has no music cue to hush"); return; }
            cue.SetValue(target, cue.GetValue(basin));
            BorrowedLightMod.Instance.Log("Loop style: Dirtmouth hushed for a Knight who goes alone (only the wind)");
        }

        /// <summary>Ancient Basin's music: none. For the town of a Knight who goes alone (0.10.5: TownMusic).</summary>
        internal static MusicCue Silence() =>
            donors.TryGetValue("Ancient Basin", out Component basin)
                ? basin.GetType().GetField("musicCue", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(basin) as MusicCue
                : null;

        private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            try
            {
                LocalSettings ls = BorrowedLightMod.LS;
                if (ls == null || !ls.IsBorrowedLight || !BorrowedLightMod.GS.LoopStyles) return;
                if (scene.name == LoopChain.HubScene)
                {
                    bool fromDescent = wearing;
                    wearing = false;
                    if (IsAlone()) HushTown(scene);
                    else if (fromDescent) GameManager.instance.StartCoroutine(EndTheme());
                    return;
                }
                if (!ls.LoopActive && !Challenges.ChallengeRun.Active && Hub.Market.Scenes.Contains(scene.name)) { PlazaMusic(scene); return; }
                bool inLoop = ls.LoopActive && LoopChain.IsChainScene(scene.name);
                bool startingLoop = !ls.LoopActive && scene.name == LoopChain.StartScene && BorrowedLightMod.LastRoom == LoopChain.HubScene;
                if (!inLoop && !startingLoop) return;

                BorrowedLightMod.EnsureRunSeed();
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
                        if (!scene.name.Contains("_boss")) BorrowedLightMod.Instance.Log($"Loop style: {scene.name} has no scene manager; it keeps its own look");
                        return;
                    }
                    BorrowedLightMod.Instance.Log($"Loop style: {scene.name}'s scene manager is at {PathOf(target.transform)}, not at the top");
                }
                Apply(style, donor, target, scene.name);
                wearing = true;
                QuietRegions(scene);
            }
            catch (Exception e)
            {
                BorrowedLightMod.Instance.LogError($"Loop style: {e.Message}");
            }
        }

        /// <summary>
        /// 0.10.2 (user): the City of Tears' music plays on through the plaza's rooms: Queen's Station and the huts,
        /// Leg Eater's, Salubra's and the rest, most of which are silent in the base game. Under a roof it's the City's
        /// own indoor mix ("Sub Area", as in Lemm's shop); the station has it in full. The rooms' looks and ambience stay
        /// their own. The same music goes on from room to room without starting over: the game ignores a cue already playing.
        /// </summary>
        private static void PlazaMusic(UnityEngine.SceneManagement.Scene scene)
        {
            if (!BorrowedLightMod.GS.PlazaMusic || scene.name == Hub.Market.Plaza) return;
            if (!donors.TryGetValue("City of Tears", out Component city)) return;
            Component target = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Component>(true))
                .FirstOrDefault(c => c != null && c.GetType().Name == "SceneManager");
            if (target == null) { BorrowedLightMod.Instance.LogWarn($"Plaza music: {scene.name} has no scene manager; it keeps its own"); return; }
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            Type t = target.GetType();
            object cue = t.GetField("musicCue", any)?.GetValue(city);
            if (!(cue is UnityEngine.Object o) || o == null) { BorrowedLightMod.Instance.LogWarn("Plaza music: the City of Tears' music wasn't found"); return; }
            t.GetField("musicCue", any).SetValue(target, cue);
            t.GetField("infectedMusicCue", any)?.SetValue(target, cue);
            FieldInfo mix = t.GetField("musicSnapshot", any);
            object full = mix?.GetValue(city);
            bool roofed = scene.name != Hub.Dojos.Station;
            if (roofed && indoors == null)
                indoors = Resources.FindObjectsOfTypeAll<UnityEngine.Audio.AudioMixerSnapshot>()
                    .FirstOrDefault(s => s != null && s.name == "Sub Area" && full is UnityEngine.Audio.AudioMixerSnapshot f && s.audioMixer == f.audioMixer);
            mix?.SetValue(target, roofed && indoors != null ? indoors : full);
            t.GetField("musicDelayTime", any)?.SetValue(target, 0f);
            t.GetField("musicTransitionTime", any)?.SetValue(target, 1.5f);
            BorrowedLightMod.Instance.Log($"Plaza music: {scene.name} plays the City of Tears' music ({(roofed && indoors != null ? "indoors" : "in full")})");
        }

        private static UnityEngine.Audio.AudioMixerSnapshot indoors;

        private static bool wearing;   // the last room entered wore a descent's style

        /// <summary>
        /// 0.9.299 (user): out of the well, the descent's music ends. Dirtmouth has none of its own until the
        /// Knight walks into its street (its "Music Region", 95 to 166 across; the well is at 185), so the theme
        /// played on until then. This is what the region does as the Knight walks out of it: down to
        /// silence, with the town's music waiting beneath for the walk back in.
        /// </summary>
        private static System.Collections.IEnumerator EndTheme()
        {
            yield return null;   // the room's own start, first
            MusicRegion region = UnityEngine.Object.FindObjectsOfType<MusicRegion>().FirstOrDefault(r => r.dirtmouth);
            if (region == null || region.exitMusicSnapshot == null) { BorrowedLightMod.Instance.LogWarn("Loop style: Dirtmouth's music region wasn't found; the descent's music plays on to the street"); yield break; }
            Collider2D street = region.GetComponent<Collider2D>();
            bool InStreet()
            {
                HeroController hero = HeroController.instance;
                return hero != null && street != null && street.bounds.min.x <= hero.transform.position.x && street.bounds.max.x >= hero.transform.position.x;
            }
            if (InStreet()) yield break;   // its own music has begun
            float fade = Mathf.Max(0.05f, BorrowedLightMod.GS.LoopMusicFade);
            region.exitMusicSnapshot.TransitionTo(fade);
            BorrowedLightMod.Instance.Log($"Loop style: out of the well; the descent's music fades over {fade:0.0} s");
            yield return new WaitForSeconds(fade + 0.1f);
            if (region == null || InStreet() || GameManager.instance.sceneName != LoopChain.HubScene) yield break;
            if (region.exitMusicCue != null) GameManager.instance.AudioManager.ApplyMusicCue(region.exitMusicCue, 0f, 0f, false);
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
                        if (trigger)
                        {
                            mb.enabled = false;
                            // 0.9.221: Unity still sends trigger messages to a switched-off script, so
                            // Ruins1_17's and Mines_25's MusicRegion put the City's and the Peak's own
                            // music and colours back mid-descent. Its trigger is switched off too.
                            foreach (Collider2D c in go.GetComponents<Collider2D>()) if (c.isTrigger) c.enabled = false;
                            off.Add($"{PathOf(t)} ({mb.GetType().Name})");
                        }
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
            if (off.Count > 0) BorrowedLightMod.Instance.Log($"Loop style: switched off {scene.name}'s own sound and colour regions: {string.Join("; ", off)}");
            if (other.Count > 0) BorrowedLightMod.Instance.Log($"Loop style: also in {scene.name}, left on: {string.Join("; ", other.Take(12))}");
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
            // 0.9.189: an infected room's own settings ("infectedMusicCue" and the like, used once the
            // Crossroads are infected, as they are after Herrah's seal) put the room's own look and sound
            // back over the style. Each takes the donor's plain one of the same name.
            foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (f.Name.IndexOf("infect", StringComparison.OrdinalIgnoreCase) < 0) continue;
                string plain = f.Name.Substring(f.Name.IndexOf("infect", StringComparison.OrdinalIgnoreCase) + "infect".Length);
                if (plain.StartsWith("ed", StringComparison.OrdinalIgnoreCase)) plain = plain.Substring(2);
                FieldInfo same = t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                    .FirstOrDefault(g => g != f && g.Name.Equals(plain, StringComparison.OrdinalIgnoreCase) && g.FieldType == f.FieldType);
                if (same == null) { if (!infectedLogged) missing.Add($"{f.Name} (no plain match)"); continue; }
                object value = same.GetValue(donor);
                if (value == null || (value is UnityEngine.Object io && io == null)) continue;
                f.SetValue(target, value);
                copied.Add($"{f.Name} (as {same.Name})");
            }
            infectedLogged = true;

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
                BorrowedLightMod.Instance.Log($"Loop style: copies {string.Join(", ", copied)}" +
                    (missing.Count > 0 ? $"; the game has no {string.Join(", ", missing)}" : ""));
            }
            BorrowedLightMod.Instance.Log($"Loop style: {room} wears {style.Name}");
            if (RoomFoes.Infected && room.StartsWith("Crossroads") && !infectedRoomLogged)
            {
                infectedRoomLogged = true;
                // What else in an infected room could bring its own look back (0.9.189), for the next fix if needed.
                var seen = target.gameObject.scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                    .Where(x => x.name.IndexOf("infect", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(x => $"{PathOf(x)}{(x.gameObject.activeInHierarchy ? "" : " (off)")} [{string.Join(", ", x.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name).ToArray())}]")
                    .Take(20).ToList();
                BorrowedLightMod.Instance.Log($"Loop style: {room} is infected; its infection objects: {(seen.Count > 0 ? string.Join("; ", seen) : "none named so")}");
            }
        }
        private static bool infectedRoomLogged;
    }
}

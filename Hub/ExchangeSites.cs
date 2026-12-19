using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Economy;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Where the charm exchanges stand.
    ///
    /// The machine: in its own room off the market's right1 (Room_Mender_House, from 0.9.149; the
    /// plaza itself until then), once the plaza is clear, in the middle of the room. It's the Crossroads lift's toll machine (Crossroads_49b, "Toll Machine Lift"),
    /// its own scripts taken out; if that can't be preloaded, a large floating charm stands in.
    ///
    /// Divine: in her tent (Grimm_Divine), a few steps from her toward the way in, marked with a
    /// floating charm, so her own conversation (her fragile charms) is left as it is.
    /// </summary>
    internal static class ExchangeSites
    {
        /// <summary>The machine's own room, off the plaza's right1 (0.9.149): a small hut, just for it.</summary>
        public const string MachineRoom = "Room_Mender_House";
        public const string MachineRoomGate = "left1";
        private const string MachineScene = "Crossroads_49b";
        private const string MachinePath = "Toll Machine Lift";
        private const string DivineTent = "Grimm_Divine";
        private static GameObject machineTemplate;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (MachineScene, MachinePath) };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded != null && preloaded.TryGetValue(MachineScene, out var objs) && objs.TryGetValue(MachinePath, out GameObject go) && go != null)
            {
                Object.DontDestroyOnLoad(go);
                go.SetActive(false);
                foreach (PlayMakerFSM f in go.GetComponentsInChildren<PlayMakerFSM>(true)) Object.Destroy(f);
                foreach (Collider2D c in go.GetComponentsInChildren<Collider2D>(true)) Object.Destroy(c);
                foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>(true)) Object.Destroy(a);
                machineTemplate = go;
                BorrowedLightMod.Instance.Scout($"Exchange: the machine is {MachineScene}/{MachinePath}\n{NpcRoster.Describe(go)}");
            }
            else BorrowedLightMod.Instance.LogWarn($"Exchange: no {MachineScene}/{MachinePath}; the machine will be a floating charm");
        }

        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight || ls.LoopActive) return;
            if (scene == MachineRoom && Market.Open)
            {
                GameManager.instance.StartCoroutine(PlaceMachine(scene));
                GameManager.instance.StartCoroutine(ClearRoom(scene));
            }
            if (scene == DivineTent) GameManager.instance.StartCoroutine(PlaceDivine(scene));
        }

        /// <summary>Once the plaza opens while the Knight is in it: the machine's room opens with it (nothing to place here).</summary>
        public static void OnMarketOpened() { }

        private static IEnumerator PlaceMachine(string scene)
        {
            yield return null;   // 0.9.182: a frame, not half a second, so it's there as the room appears
            if (GameManager.instance.sceneName != scene) yield break;
            if (Object.FindObjectsOfType<ExchangePoint>().Any(p => p.Kind == CharmExchange.Kind.Machine)) yield break;

            var doors = Object.FindObjectsOfType<TransitionPoint>().Where(t => SceneObjects.IsLive(t.gameObject, scene)).ToList();
            TransitionPoint door = doors.FirstOrDefault(t => t.name == MachineRoomGate) ?? doors.FirstOrDefault();
            if (door == null) { BorrowedLightMod.Instance.LogWarn($"Exchange: no way into {scene} to stand the machine by"); yield break; }
            if (door.name != MachineRoomGate)
                BorrowedLightMod.Instance.LogWarn($"Exchange: {scene} has no {MachineRoomGate}; its exits are {string.Join(", ", doors.Select(t => t.name).ToArray())}");
            Vector3 d = door.respawnMarker != null ? door.respawnMarker.transform.position : door.transform.position;
            // Its own room (0.9.149): in the middle of it, on the floor; else a few steps in from the door.
            float width = GameManager.instance.sceneWidth;
            float x = width > 4f ? width / 2f : d.x + (door.name.StartsWith("left") ? 1f : -1f) * BorrowedLightMod.GS.ExchangeMachineSteps;
            float? floor = FigureBuilder.FloorBelow(new Vector2(x, d.y + 4f), 20f);
            if (!floor.HasValue)
            {
                x = d.x + (door.name.StartsWith("left") ? 1f : -1f) * BorrowedLightMod.GS.ExchangeMachineSteps;
                floor = FigureBuilder.FloorBelow(new Vector2(x, d.y + 2f), 14f);
            }
            float step = Mathf.Abs(x - d.x);
            Vector3 at = new Vector3(x, floor ?? d.y, 0f);

            GameObject look;
            if (machineTemplate != null)
            {
                look = Object.Instantiate(machineTemplate);
                look.name = "BorrowedLight Charm Exchange";
                look.transform.position = new Vector3(at.x, at.y, machineTemplate.transform.position.z);
                look.SetActive(true);
                if (floor.HasValue) FigureBuilder.GroundTo(new List<GameObject> { look }, floor.Value, onlyLift: false);
            }
            else look = FloatingCharm("BorrowedLight Charm Exchange", at + Vector3.up * 1.6f, 1.6f);

            var point = new GameObject("BorrowedLight Charm Exchange point");
            point.transform.position = at + Vector3.up * 0.5f;
            var p = point.AddComponent<ExchangePoint>();
            p.Kind = CharmExchange.Kind.Machine;
            p.Prompt = $"Up: charm exchange (2 for 1, {CharmExchange.Fee(CharmExchange.Kind.Machine)} Geo)";
            BorrowedLightMod.Instance.Log($"Exchange: the machine stands in {scene} at ({at.x:0.0}, {at.y:0.0}), {step:0.#} in from {door.name}{(floor.HasValue ? "" : " (no floor found)")}");
        }

        // What doesn't belong in the machine's room (0.9.150): the Menderbug's diary on its desk, and its glow.
        // 0.9.182: and the shine left over its spot (a sparkle that isn't part of the diary itself).
        private static readonly string[] Unwanted = { "diary", "journal", "mender", "shiny", "glint", "sparkle" };
        private static bool clearLogged;

        private static IEnumerator ClearRoom(string scene)
        {
            yield return null;   // the room's own scripts have started
            if (GameManager.instance.sceneName != scene) yield break;
            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var all = room.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject).ToList();
            var gone = new List<string>();
            GameObject diary = all.FirstOrDefault(g => g != null && g.name.ToLowerInvariant().Contains("diary"));
            Vector3? diaryAt = diary != null ? diary.transform.position : (Vector3?)null;
            foreach (GameObject g in all)
            {
                if (g == null || g.transform.parent != null && gone.Contains(g.transform.parent.name)) continue;
                string n = g.name.ToLowerInvariant();
                if (!Unwanted.Any(n.Contains) || n.Contains("house") || n.Contains("scene")) continue;
                if (g.GetComponent<TransitionPoint>() != null) continue;
                g.SetActive(false);
                gone.Add(g.name);
            }
            if (!clearLogged || gone.Count == 0)
            {
                clearLogged = true;
                if (gone.Count > 0) BorrowedLightMod.Instance.Log($"Exchange: cleared from the machine's room: {string.Join(", ", gone.ToArray())}");
                if (diaryAt.HasValue)
                {
                    // Anything still glowing near where the diary lay, to name it if a shine is left.
                    var near = all.Where(g => g != null && g.activeInHierarchy && Vector2.Distance(g.transform.position, diaryAt.Value) < 2.5f
                            && (g.GetComponent<ParticleSystem>() != null || g.GetComponent<SpriteRenderer>() != null || g.GetComponent<MeshRenderer>() != null))
                        .Select(g => $"{g.name} [{(g.GetComponent<ParticleSystem>() != null ? "particles" : "picture")}] ({g.transform.position.x - diaryAt.Value.x:0.0}, {g.transform.position.y - diaryAt.Value.y:0.0})").ToArray();
                    BorrowedLightMod.Instance.Log($"Exchange: still showing within 2.5 of the diary's spot: {(near.Length > 0 ? string.Join("; ", near) : "nothing")}");
                }
                else BorrowedLightMod.Instance.LogWarn("Exchange: nothing named for the diary in the machine's room; its scripted objects: " +
                    string.Join("; ", all.Where(g => g.GetComponent<PlayMakerFSM>() != null)
                        .Select(g => $"{g.name} ({string.Join(", ", g.GetComponents<PlayMakerFSM>().Select(f => f.FsmName).ToArray())})").ToArray()));
            }
        }

        private static IEnumerator PlaceDivine(string scene)
        {
            yield return null;
            if (GameManager.instance.sceneName != scene) yield break;
            if (Object.FindObjectsOfType<ExchangePoint>().Any(p => p.Kind == CharmExchange.Kind.Divine)) yield break;
            if (Object.FindObjectsOfType<TalkWatcher>().Any(w => w.Name == "Divine")) yield break;

            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            GameObject divine = room.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .Where(g => g.name.ToLower().Contains("divine") && g.GetComponent<Renderer>() != null)
                .OrderByDescending(g => g.GetComponents<PlayMakerFSM>().Any(f => f.FsmName == "npc_control"))
                .ThenByDescending(g => g.activeInHierarchy)
                .FirstOrDefault();
            if (divine == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Exchange: Divine wasn't found in {scene}; no exchange there (the scout line for {scene} lists what's there)");
                yield break;
            }
            TransitionPoint door = Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => SceneObjects.IsLive(t.gameObject, scene));
            Vector3 dv = divine.transform.position;
            float toward = door != null && door.transform.position.x < dv.x ? -1f : 1f;
            float x = dv.x + toward * BorrowedLightMod.GS.ExchangeDivineSteps;
            float? floor = FigureBuilder.FloorBelow(new Vector2(x, dv.y + 2f), 10f);
            Vector3 at = new Vector3(x, floor ?? dv.y, 0f);

            // 0.9.221: talking to Divine is the exchange: a word from her, then the trade (no charm
            // hanging in front of her). Without her own talk machine, the marked spot as before.
            if (divine.GetComponents<PlayMakerFSM>().Any(f => f.FsmName == "npc_control"))
            {
                int fee = CharmExchange.Fee(CharmExchange.Kind.Divine);
                Talk.Make(divine, "Divine", () =>
                    "Ohh, such pretty charms on you, little one... and they smell so <i>delicious</i>.<br>" +
                    $"Give me one, and I'll give you one of mine. And {fee} Geo, for my trouble. Mmm...",
                    () => ExchangeMenu.Open(CharmExchange.Kind.Divine), once: false, replace: true);
                BorrowedLightMod.Instance.Log($"Exchange: Divine ({divine.name}) at ({dv.x:0.0}, {dv.y:0.0}) trades when talked to");
                yield break;
            }
            FloatingCharm("BorrowedLight Divine Exchange", at + Vector3.up * 1.4f, 0.9f);
            var point = new GameObject("BorrowedLight Divine Exchange point");
            point.transform.position = at + Vector3.up * 0.5f;
            var p = point.AddComponent<ExchangePoint>();
            p.Kind = CharmExchange.Kind.Divine;
            p.Prompt = $"Up: trade with Divine (1 for 1, {CharmExchange.Fee(CharmExchange.Kind.Divine)} Geo)";
            BorrowedLightMod.Instance.Log($"Exchange: Divine ({divine.name}) at ({dv.x:0.0}, {dv.y:0.0}); her exchange at ({at.x:0.0}, {at.y:0.0}), toward {(door != null ? door.name : "no door")}");
        }

        /// <summary>A charm's picture, hanging in the air and bobbing gently.</summary>
        private static GameObject FloatingCharm(string name, Vector3 at, float size)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CharmExchange.Icon(1);   // Gathering Swarm: a neutral charm
            if (sr.sprite != null)
            {
                float w = sr.sprite.bounds.size.x;
                if (w > 0f) go.transform.localScale = Vector3.one * (size / w);
            }
            go.AddComponent<Bob>();
            return go;
        }

        private sealed class Bob : MonoBehaviour
        {
            private Vector3 home;
            private void Start() => home = transform.position;
            private void Update() => transform.position = home + Vector3.up * 0.12f * Mathf.Sin(Time.time * 1.7f);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DeityRun.Economy;
using UnityEngine;

namespace DeityRun.Hub
{
    /// <summary>
    /// Where the charm exchanges stand.
    ///
    /// The machine: in the market (the plaza, once it's clear), a few steps in from the way in from
    /// Dirtmouth. It's the Crossroads lift's toll machine (Crossroads_49b, "Toll Machine Lift"),
    /// its own scripts taken out; if that can't be preloaded, a large floating charm stands in.
    ///
    /// Divine: in her tent (Grimm_Divine), a few steps from her toward the way in, marked with a
    /// floating charm, so her own conversation (her fragile charms) is left as it is.
    /// </summary>
    internal static class ExchangeSites
    {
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
                DeityRunMod.Instance.Log($"Exchange: the machine is {MachineScene}/{MachinePath}\n{NpcRoster.Describe(go)}");
            }
            else DeityRunMod.Instance.LogWarn($"Exchange: no {MachineScene}/{MachinePath}; the machine will be a floating charm");
        }

        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = DeityRunMod.LS;
            if (ls == null || !ls.IsDeityRun || ls.LoopActive) return;
            if (scene == Market.Plaza && Market.Open) GameManager.instance.StartCoroutine(PlaceMachine(scene));
            if (scene == DivineTent) GameManager.instance.StartCoroutine(PlaceDivine(scene));
        }

        /// <summary>Once the plaza opens while the Knight is in it.</summary>
        public static void OnMarketOpened()
        {
            if (GameManager.instance.sceneName == Market.Plaza) GameManager.instance.StartCoroutine(PlaceMachine(Market.Plaza));
        }

        private static IEnumerator PlaceMachine(string scene)
        {
            yield return new WaitForSeconds(0.5f);
            if (GameManager.instance.sceneName != scene) yield break;
            if (Object.FindObjectsOfType<ExchangePoint>().Any(p => p.Kind == CharmExchange.Kind.Machine)) yield break;

            TransitionPoint door = Object.FindObjectsOfType<TransitionPoint>()
                .FirstOrDefault(t => t.name == Market.Entrance && SceneObjects.IsLive(t.gameObject, scene));
            if (door == null) { DeityRunMod.Instance.LogWarn($"Exchange: no {scene}[{Market.Entrance}] to stand the machine by"); yield break; }
            Vector3 d = door.respawnMarker != null ? door.respawnMarker.transform.position : door.transform.position;
            float inward = door.name.StartsWith("left") ? 1f : -1f;
            float step = DeityRunMod.GS.ExchangeMachineSteps;
            float? floor = FigureBuilder.FloorBelow(new Vector2(d.x + inward * step, d.y + 2f), 14f);
            Vector3 at = new Vector3(d.x + inward * step, floor ?? d.y, 0f);

            GameObject look;
            if (machineTemplate != null)
            {
                look = Object.Instantiate(machineTemplate);
                look.name = "DeityRun Charm Exchange";
                look.transform.position = new Vector3(at.x, at.y, machineTemplate.transform.position.z);
                look.SetActive(true);
                if (floor.HasValue) FigureBuilder.GroundTo(new List<GameObject> { look }, floor.Value, onlyLift: false);
            }
            else look = FloatingCharm("DeityRun Charm Exchange", at + Vector3.up * 1.6f, 1.6f);

            var point = new GameObject("DeityRun Charm Exchange point");
            point.transform.position = at + Vector3.up * 0.5f;
            var p = point.AddComponent<ExchangePoint>();
            p.Kind = CharmExchange.Kind.Machine;
            p.Prompt = $"Up: charm exchange (2 for 1, {CharmExchange.Fee(CharmExchange.Kind.Machine)} Geo)";
            DeityRunMod.Instance.Log($"Exchange: the machine stands in {scene} at ({at.x:0.0}, {at.y:0.0}), {step:0.#} in from {Market.Entrance}{(floor.HasValue ? "" : " (no floor found)")}");
        }

        private static IEnumerator PlaceDivine(string scene)
        {
            yield return new WaitForSeconds(0.5f);
            if (GameManager.instance.sceneName != scene) yield break;
            if (Object.FindObjectsOfType<ExchangePoint>().Any(p => p.Kind == CharmExchange.Kind.Divine)) yield break;

            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            GameObject divine = room.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject)
                .Where(g => g.name.ToLower().Contains("divine") && g.GetComponent<Renderer>() != null)
                .OrderByDescending(g => g.GetComponents<PlayMakerFSM>().Any(f => f.FsmName == "npc_control"))
                .ThenByDescending(g => g.activeInHierarchy)
                .FirstOrDefault();
            if (divine == null)
            {
                DeityRunMod.Instance.LogWarn($"Exchange: Divine wasn't found in {scene}; no exchange there (the scout line for {scene} lists what's there)");
                yield break;
            }
            TransitionPoint door = Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => SceneObjects.IsLive(t.gameObject, scene));
            Vector3 dv = divine.transform.position;
            float toward = door != null && door.transform.position.x < dv.x ? -1f : 1f;
            float x = dv.x + toward * DeityRunMod.GS.ExchangeDivineSteps;
            float? floor = FigureBuilder.FloorBelow(new Vector2(x, dv.y + 2f), 10f);
            Vector3 at = new Vector3(x, floor ?? dv.y, 0f);

            FloatingCharm("DeityRun Divine Exchange", at + Vector3.up * 1.4f, 0.9f);
            var point = new GameObject("DeityRun Divine Exchange point");
            point.transform.position = at + Vector3.up * 0.5f;
            var p = point.AddComponent<ExchangePoint>();
            p.Kind = CharmExchange.Kind.Divine;
            p.Prompt = $"Up: trade with Divine (1 for 1, {CharmExchange.Fee(CharmExchange.Kind.Divine)} Geo)";
            DeityRunMod.Instance.Log($"Exchange: Divine ({divine.name}) at ({dv.x:0.0}, {dv.y:0.0}); her exchange at ({at.x:0.0}, {at.y:0.0}), toward {(door != null ? door.name : "no door")}");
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

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// Shell in a Cell's jobbers (0.9.265, piece 3, a first test list from the user): waves of foes
    /// before the Hollow Knight, each let out of one of the Colosseum's own cages. The cage is a copy of
    /// the Bronze arena's "Waves/Wave 1/Colosseum Cage Large" with its "Spawn" machine's "Enemy Type"
    /// set to our foe: it makes the foe when it starts, drops in on SPAWN, opens and lets it out, and
    /// waits for KILLED, as in a trial. A wave is over when all its foes are dead.
    ///
    /// The waves come from <see cref="GlobalSettings.ShellCellWaves"/>: waves split by ';', foes by ',',
    /// each "Name@x" with x across the arena from 0 (left gate) to 1 (right gate), and "+s" to let it
    /// out s seconds after the wave starts. Only foes loaded with the mod can be named (Foes below).
    /// The copies forget their own room's "killed" record (PersistentBoolItem), so a foe beaten here
    /// isn't counted dead on the next visit, and none of them is the room's own foe.
    /// </summary>
    internal static class CellJobbers
    {
        private const string HouseScene = "Ruins_House_02";

        /// <summary>The foes that can be named, by the name used in ShellCellWaves: (room, path).</summary>
        private static readonly Dictionary<string, (string scene, string path, string shown)> Foes = new Dictionary<string, (string, string, string)>
        {
            ["Gorgeous Husk"] = (HouseScene, "Gorgeous Husk", "Gorgeous Husk"),
            ["Cowardly Husk"] = (HouseScene, "Royal Zombie Coward", "Cowardly Husk"),
            ["Gluttonous Husk"] = (HouseScene, "Royal Zombie Fat", "Gluttonous Husk"),
            ["Husk Dandy"] = (HouseScene, "Royal Zombie 1 (1)", "Husk Dandy"),   // 0.11.29: for the Excess's dinner
            ["Kingsmould"] = ("White_Palace_11", "Royal Gaurd", "Kingsmould"),   // 0.11.31: the same
        };

        private static readonly Dictionary<string, GameObject> templates = new Dictionary<string, GameObject>();

        /// <summary>A foe to copy, asleep (0.11.29: the Excess's dinner party has the same guests).</summary>
        internal static GameObject Template(string name) => templates.TryGetValue(name, out GameObject t) ? t : null;

        /// <summary>0.9.273: an infected jobber's death effects (for the knockout's burst), if one is loaded.</summary>
        internal static EnemyDeathEffects DeathEffects() =>
            templates.Values.Where(t => t != null).Select(t => t.GetComponent<EnemyDeathEffects>()).FirstOrDefault(e => e != null);

        public static List<(string, string)> PreloadNames() => Foes.Values.Select(f => (f.scene, f.path)).Distinct().ToList();

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            var got = new List<string>();
            foreach (var kv in Foes)
            {
                if (preloaded == null || !preloaded.TryGetValue(kv.Value.scene, out var objects) || !objects.TryGetValue(kv.Value.path, out GameObject go) || go == null)
                {
                    BorrowedLightMod.Instance.LogWarn($"Jobbers: {kv.Key} ({kv.Value.scene}/{kv.Value.path}) didn't load");
                    continue;
                }
                Object.DontDestroyOnLoad(go);
                go.SetActive(false);
                int forgotten = 0;
                foreach (PersistentBoolItem p in go.GetComponentsInChildren<PersistentBoolItem>(true)) { Object.DestroyImmediate(p); forgotten++; }
                templates[kv.Key] = go;
                HealthManager hm = go.GetComponent<HealthManager>();
                got.Add($"{kv.Key} ({kv.Value.path}, hp {(hm != null ? hm.hp.ToString() : "?")}{(forgotten > 0 ? ", its room's record dropped" : "")})");
            }
            BorrowedLightMod.Instance.Log($"Jobbers: kept {string.Join(", ", got.ToArray())}");
        }

        private sealed class Entry { public string Name; public float X; public float Delay; }

        /// <summary>ShellCellWaves read into waves of foes; anything not understood is logged and skipped.</summary>
        private static List<List<Entry>> Waves()
        {
            var waves = new List<List<Entry>>();
            string spec = BorrowedLightMod.GS.ShellCellWaves ?? "";
            foreach (string w in spec.Split(';'))
            {
                var wave = new List<Entry>();
                foreach (string raw in w.Split(','))
                {
                    string part = raw.Trim();
                    if (part.Length == 0) continue;
                    float delay = 0f, x = 0.5f;
                    int plus = part.IndexOf('+');
                    if (plus > 0) { float.TryParse(part.Substring(plus + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out delay); part = part.Substring(0, plus).Trim(); }
                    int at = part.IndexOf('@');
                    if (at > 0) { float.TryParse(part.Substring(at + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out x); part = part.Substring(0, at).Trim(); }
                    if (!templates.ContainsKey(part)) { BorrowedLightMod.Instance.LogWarn($"Jobbers: \"{part}\" isn't one of the foes loaded ({string.Join(", ", Foes.Keys.ToArray())}); skipped"); continue; }
                    wave.Add(new Entry { Name = part, X = Mathf.Clamp01(x), Delay = Mathf.Max(0f, delay) });
                }
                if (wave.Count > 0) waves.Add(wave);
            }
            return waves;
        }

        /// <summary>Every wave in turn, each over when all its foes are dead. Returns early if the room changes.</summary>
        public static IEnumerator Run(Scene s, float left, float right, float floor, System.Action<string> crowd)
        {
            List<List<Entry>> waves = Waves();
            if (waves.Count == 0) { BorrowedLightMod.Instance.Log("Jobbers: no waves (ShellCellWaves is empty)"); yield break; }
            GameObject manager = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Colosseum Manager");
            Transform cageT = manager != null ? manager.transform.Find("Waves/Wave 1/Colosseum Cage Large") : null;
            float cageAbove = cageT != null ? cageT.position.y - floor : 2f;
            BorrowedLightMod.Instance.Log($"Jobbers: {waves.Count} wave(s): " + string.Join(" | ", waves.Select(w => string.Join(", ", w.Select(e => $"{e.Name} at {e.X:0.##}{(e.Delay > 0 ? $" +{e.Delay:0.#}s" : "")}").ToArray())).ToArray()) +
                $"; cage {(cageT != null ? $"from {cageT.name}, {cageAbove:0.00} above the floor" : "NOT found: foes appear without one")}");

            for (int i = 0; i < waves.Count; i++)
            {
                if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() != s) yield break;
                crowd("CROWD CHEER");
                var foes = new List<Foe>();
                float t0 = Time.time;
                foreach (Entry e in waves[i].OrderBy(e => e.Delay))
                {
                    while (Time.time - t0 < e.Delay) yield return null;
                    float x = Mathf.Lerp(left + 2f, right - 2f, e.X);
                    foes.Add(Let(e.Name, cageT, x, floor, cageAbove));
                }
                BorrowedLightMod.Instance.Log($"Jobbers: wave {i + 1} of {waves.Count}: {string.Join(", ", waves[i].Select(e => e.Name).ToArray())}");
                yield return new WaitForSeconds(0.5f);
                float waited = 0f;
                while (foes.Any(f => !f.Done()))
                {
                    if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() != s) yield break;
                    waited += Time.deltaTime;
                    yield return null;
                }
                BorrowedLightMod.Instance.Log($"Jobbers: wave {i + 1} beaten in {waited:0.0} s");
                crowd("CROWD CHEER");
                yield return new WaitForSeconds(1.5f);
                crowd("CROWD IDLE");
                yield return new WaitForSeconds(1.0f);
            }
        }

        /// <summary>A foe on its way out of a cage (or straight in, with no cage): done once it's dead.</summary>
        private sealed class Foe
        {
            public string Name;
            public PlayMakerFSM Cage;
            public GameObject Body;
            public bool Seen;
            public float Since = Time.time;

            public bool Done()
            {
                if (Body == null && Cage != null)
                {
                    Body = Cage.FsmVariables.FindFsmGameObject("Enemy")?.Value;
                    if (Body == null) return Time.time - Since > 15f;   // the cage never made it: don't hold the fight
                }
                if (Body == null) return true;
                HealthManager hm = Body.GetComponent<HealthManager>();
                if (Body.activeInHierarchy) Seen = true;
                if (hm != null && hm.GetIsDead()) return true;
                return Seen && !Body.activeInHierarchy;
            }
        }

        private static Foe Let(string name, Transform cageT, float x, float floor, float cageAbove)
        {
            GameObject template = templates[name];
            if (cageT != null)
            {
                bool on = cageT.gameObject.activeSelf;
                cageT.gameObject.SetActive(false);
                GameObject cage = Object.Instantiate(cageT.gameObject);
                cageT.gameObject.SetActive(on);
                cage.name = $"BorrowedLight Cage ({name})";
                cage.transform.SetParent(null);
                cage.transform.position = new Vector3(x, floor + cageAbove, cageT.position.z);
                PlayMakerFSM spawn = cage.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spawn");
                HutongGames.PlayMaker.FsmGameObject type = spawn?.FsmVariables.FindFsmGameObject("Enemy Type");
                if (spawn != null && type != null)
                {
                    type.Value = template;
                    // 0.9.266: the cage's Init makes its own built-in foe (wave 1's cage: a Shielded Fool), not
                    // Enemy Type's: its CreateObject is pointed at ours too, and checked once it has run.
                    HutongGames.PlayMaker.FsmState init = spawn.FsmStates.FirstOrDefault(st => st.Name == "Init");
                    if (init != null)
                        foreach (var co in init.Actions.OfType<HutongGames.PlayMaker.Actions.CreateObject>())
                            if (co.gameObject != null) co.gameObject.Value = template;
                    cage.SetActive(true);
                    GameManager.instance.StartCoroutine(Open(spawn, name, x));
                    return new Foe { Name = name, Cage = spawn };
                }
                Object.Destroy(cage);
                BorrowedLightMod.Instance.LogWarn($"Jobbers: the cage copy had no Spawn machine or Enemy Type; {name} comes in without one");
            }
            GameObject body = Object.Instantiate(template);
            body.transform.SetParent(null);
            body.transform.position = new Vector3(x, floor + 3f, template.transform.position.z);
            body.SetActive(true);
            return new Foe { Name = name, Body = body };
        }

        /// <summary>A frame for the cage's Init (it makes the foe), then SPAWN: it drops in and opens.</summary>
        private static IEnumerator Open(PlayMakerFSM spawn, string name, float x)
        {
            yield return null;
            yield return null;
            if (spawn == null) yield break;
            // Still the cage's own foe? Then ours takes its place, where it was, switched off as it was.
            HutongGames.PlayMaker.FsmGameObject enemy = spawn.FsmVariables.FindFsmGameObject("Enemy");
            GameObject made = enemy?.Value;
            string swapped = "";
            if (made != null && templates.TryGetValue(name, out GameObject template) && !made.name.StartsWith(template.name))
            {
                GameObject ours = Object.Instantiate(template, made.transform.position, made.transform.rotation);
                ours.transform.SetParent(made.transform.parent, true);
                ours.SetActive(false);
                swapped = $"; its own {made.name} swapped for ours";
                Object.Destroy(made);
                enemy.Value = ours;
            }
            string was = spawn.ActiveStateName;
            spawn.SendEvent("SPAWN");
            GameObject foe = spawn.FsmVariables.FindFsmGameObject("Enemy")?.Value;
            BorrowedLightMod.Instance.Log($"Jobbers: a cage for {name} at x {x:0.0} (its machine {was} -> {spawn.ActiveStateName}; the foe {(foe != null ? foe.name : "not made yet")}{swapped})");
        }
    }
}

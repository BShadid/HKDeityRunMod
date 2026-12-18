using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HutongGames.PlayMaker;
using ItemChanger;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// (0.9.229) The game's floating prompt arrow ("Inspect", "Listen", ...), put up and taken down by
    /// our own code. Inspect regions and shop regions raise it with a ShowPromptMarker action, whose
    /// prefab ("Arrow Prompt New") is a lasting asset. 0.9.230: it's read off City of Tears' first
    /// lore tablet's Inspect Region (Ruins1_02; King's Pass's tablets don't use that action), or found
    /// among the loaded PromptMarkers once a room that has one is entered (Dirtmouth does). Copies
    /// are spawned from the game's pool. The label is one of the prefab's "labels" children, by
    /// name; their names are logged once.
    ///
    /// 0.9.230: the twinkle for the plaza sign is a City of Tears tablet's: the Soul Sanctum's lore
    /// computer in Ruins1_23 ("Glow Response Mage Computer", its "Particle System"), not King's
    /// Pass's (which bubbles).
    /// </summary>
    internal static class PromptArrow
    {
        public const string RegionScene = "Ruins1_02", RegionPath = "Inspect Region";
        public const string TwinkleScene = "Ruins1_23", TwinklePath = "Glow Response Mage Computer";
        // 0.9.232: the Soul Sanctum computer's particles rise like steam, not a twinkle: not loaded until the right one is found.
        public static List<(string, string)> PreloadNames() => new List<(string, string)> { (RegionScene, RegionPath) };

        internal static GameObject Prefab;
        /// <summary>The City tablet's sparkles (kept switched off), copied for the plaza sign.</summary>
        internal static GameObject Twinkle;
        private static GameObject region;
        private static bool labelsLogged;

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded.TryGetValue(RegionScene, out var a) && a.TryGetValue(RegionPath, out region) && region != null)
            {
                Object.DontDestroyOnLoad(region);
                region.SetActive(false);
                FindIn(region);
            }
            if (preloaded.TryGetValue(TwinkleScene, out var b) && b.TryGetValue(TwinklePath, out GameObject computer) && computer != null)
            {
                Object.DontDestroyOnLoad(computer);
                computer.SetActive(false);
                ParticleSystem ps = computer.GetComponentsInChildren<ParticleSystem>(true).FirstOrDefault();
                Twinkle = ps != null ? ps.gameObject : null;
            }
            if (Prefab == null) FindLoaded();
            BorrowedLightMod.Instance.Log($"Prompt arrow: the prompt {(Prefab != null ? Prefab.name : "not found yet (looked for again in each room)")}; " +
                $"the City tablet's twinkle {(Twinkle != null ? Twinkle.name : "not found")}");
            if (Prefab == null)
                UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
                {
                    if (Prefab != null) return;
                    FindLoaded();
                    if (Prefab != null) BorrowedLightMod.Instance.Log($"Prompt arrow: the prompt found in {to.name}: {Prefab.name}");
                };
        }

        /// <summary>A loaded prompt prefab (not one standing in a room), if any room has brought one in.</summary>
        private static void FindLoaded()
        {
            PromptMarker[] all = Resources.FindObjectsOfTypeAll<PromptMarker>();
            PromptMarker pm = all.FirstOrDefault(m => m != null && !m.gameObject.scene.IsValid());
            if (pm != null) Prefab = pm.gameObject;
        }

        /// <summary>The prefab from any ShowPromptMarker action on this object's machines, if none is known yet.</summary>
        public static void FindIn(GameObject go)
        {
            if (Prefab != null || go == null) return;
            foreach (PlayMakerFSM f in go.GetComponentsInChildren<PlayMakerFSM>(true))
                foreach (FsmState st in f.FsmStates)
                    foreach (FsmStateAction a in st.Actions)
                    {
                        if (a == null || a.GetType().Name != "ShowPromptMarker") continue;
                        FieldInfo pf = a.GetType().GetField("prefab", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (pf?.GetValue(a) is FsmGameObject g && g.Value != null) { Prefab = g.Value; return; }
                    }
        }

        /// <summary>An arrow over <paramref name="at"/>, labelled; null if there's no prefab.</summary>
        public static PromptMarker Show(GameObject owner, Vector3 at, string label)
        {
            if (Prefab == null) return null;
            GameObject m = ObjectPoolExtensions.Spawn(Prefab, at);
            m.transform.position = at;
            PromptMarker pm = m.GetComponent<PromptMarker>();
            if (pm == null) { Object.Destroy(m); return null; }
            if (!labelsLogged)
            {
                labelsLogged = true;
                GameObject labels = typeof(PromptMarker).GetField("labels", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(pm) as GameObject;
                BorrowedLightMod.Instance.Log($"Prompt arrow: its labels: {(labels == null ? "none found" : string.Join(", ", labels.transform.Cast<Transform>().Select(t => t.name).ToArray()))}");
            }
            pm.SetLabel(label);
            pm.SetOwner(owner);
            pm.Show();
            return pm;
        }

        public static void Hide(ref PromptMarker pm)
        {
            if (pm != null) pm.Hide();
            pm = null;
        }

        /// <summary>Just over a figure's head: the top of its pictures, plus a little.</summary>
        public static Vector3 OverHead(GameObject go, float above = 0.8f)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>().Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            float top = rs.Length > 0 ? rs.Max(r => r.bounds.max.y) : go.transform.position.y + 1.5f;
            float x = rs.Length > 0 ? rs.Average(r => r.bounds.center.x) : go.transform.position.x;
            return new Vector3(x, top + above, -2.5f);
        }
    }

    /// <summary>
    /// (0.9.229) Something to read: an "Inspect" arrow when the Knight stands by it, and its words in
    /// a lore box when Up is pressed (the plaza sign).
    /// </summary>
    internal sealed class Inspectable : MonoBehaviour
    {
        public string Name;
        public System.Func<string> Text;
        public float Range = 1.6f;
        public Vector3 ArrowAt;
        private PromptMarker arrow;
        private bool reading, warned;

        private void OnDisable() => PromptArrow.Hide(ref arrow);

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null || InputHandler.Instance == null) return;
            Vector3 d = hero.transform.position - transform.position;
            bool near = Mathf.Abs(d.x) < Range && Mathf.Abs(d.y) < 3f;
            bool can = near && !reading && hero.CanInput() && hero.cState.onGround;
            if (can && arrow == null)
            {
                arrow = PromptArrow.Show(gameObject, ArrowAt, "Inspect");
                if (arrow == null && !warned) { warned = true; BorrowedLightMod.Instance.LogWarn($"Inspect: no prompt arrow for {Name} (the tablet's prefab wasn't found); Up still reads it"); }
            }
            else if (!can && arrow != null) PromptArrow.Hide(ref arrow);
            if (can && InputHandler.Instance.inputActions.up.WasPressed)
            {
                reading = true;
                PromptArrow.Hide(ref arrow);
                BorrowedLightMod.Instance.Log($"Inspect: {Name} read");
                Talk.Say(Text(), TextType.Lore, null, () => reading = false);
            }
        }
    }
}

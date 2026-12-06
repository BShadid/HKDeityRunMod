using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeityRun.Blessings
{
    /// <summary>
    /// The Brood's right favor (0.9.21): Mitosis. Every companion a charm brings comes in twos:
    /// each Glowing Womb hatchling, each Weaversong weaverling, and Grimmchild. When one of them
    /// appears (or comes back out of the game's object pool), a twin is made from it on the spot.
    ///
    /// Twins are copies of the original, state machines and all, so they behave as it does. A
    /// hatchling's twin lives and bursts on its own, and costs no soul. A weaverling's or
    /// Grimmchild's twin follows its original about: it goes when the original goes (charm taken
    /// off), and if the original lasts between rooms, so does the twin.
    ///
    /// Companions are recognised by name (BroodMitosisNames: "Knight Hatchling", "Weaverling",
    /// "Grimmchild"); anything hatchling-, weaver- or Grimm-like that doesn't match is logged once,
    /// in case the game names one differently.
    /// </summary>
    internal sealed class BroodMitosis : MonoBehaviour
    {
        private static BroodMitosis instance;

        private HashSet<int> showing = new HashSet<int>();   // originals active at the last look
        private readonly HashSet<string> named = new HashSet<string>();
        private float nextLook;

        public static bool Active =>
            DeityRunMod.LS != null && DeityRunMod.LS.IsDeityRun && BlessingRules.Current?.Id == "Brood"
            && (DeityRunMod.LS.RightFavor || DeityRunMod.GS.TestRightFavor);

        public static void Hook()
        {
            var go = new GameObject("DeityRun Mitosis");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BroodMitosis>();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.15f;
            if (!Active || HeroController.instance == null) { showing.Clear(); return; }

            string[] names = (DeityRunMod.GS.BroodMitosisNames ?? "").Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).ToArray();
            var now = new HashSet<int>();
            foreach (tk2dSpriteAnimator a in FindObjectsOfType<tk2dSpriteAnimator>())
            {
                if (a == null) continue;
                GameObject go = a.gameObject;
                if (go.GetComponentInParent<Twin>() != null) continue;   // one of ours
                string kind = names.FirstOrDefault(n => go.name.Contains(n));
                if (kind == null) { NoteLookalike(go); continue; }
                if (go.transform.parent != null && go.transform.parent.GetComponentInParent<tk2dSpriteAnimator>() != null
                    && names.Any(n => go.transform.parent.name.Contains(n))) continue;   // a piece of a companion, not one itself

                int id = go.GetInstanceID();
                now.Add(id);
                if (showing.Contains(id)) continue;
                MakeTwin(go, kind);
            }
            showing = now;
        }

        private void MakeTwin(GameObject original, string kind)
        {
            bool hatchling = kind.ToLower().Contains("hatchling");
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 at = original.transform.position + new Vector3(0.6f * side, 0.3f, 0f);
            GameObject twin = Instantiate(original, at, original.transform.rotation);
            twin.name = original.name.Replace("(Clone)", "") + " (Mitosis)";
            if (original.scene.name == "DontDestroyOnLoad") DontDestroyOnLoad(twin);
            var mark = twin.AddComponent<Twin>();
            mark.original = hatchling ? null : original;   // followers go when their original goes
            twin.SetActive(true);

            if (named.Add("made " + kind))
                DeityRunMod.Instance.Log($"Brood: Mitosis twins {original.name} ({kind}; {(hatchling ? "lives on its own" : "follows its original")}; in {original.scene.name})");
        }

        private void NoteLookalike(GameObject go)
        {
            string n = go.name.ToLower();
            if (!(n.Contains("hatchling") || n.Contains("weaver") || n.Contains("grimm"))) return;
            if (named.Add("other " + go.name))
                DeityRunMod.Instance.Log($"Brood: Mitosis leaves {go.name} alone (in {go.scene.name}); add it to BroodMitosisNames if it's a companion");
        }

        /// <summary>Marks a twin; a follower's twin goes with its original.</summary>
        private sealed class Twin : MonoBehaviour
        {
            public GameObject original;
            private bool follows;

            private void Start() => follows = original != null;

            private void Update()
            {
                if (follows && (original == null || !original.activeInHierarchy)) Destroy(gameObject);
            }
        }
    }
}

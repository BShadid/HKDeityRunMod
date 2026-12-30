using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.299 (user: reasons to keep growing the swarm): in a Brood run, every child sees farther and bites
    /// farther for each other child about. Sight is the range each looks for foes in (Grimmchild's and a
    /// hatchling's "Enemy Range", a weaverling's "Enemy List"); the bite is the damager that has to touch
    /// the foe (a hatchling's "Damager", a weaverling's "Enemy Damager"). Grimmchild's flameballs already
    /// fly farther than it sees, so its sight is its reach. Mitosis twins count, the starved don't.
    ///
    /// The amounts are KinSight and KinBite, for each other child, up to KinMost of them; sight never goes
    /// past KinSightFarthest, about the edge of the screen.
    /// </summary>
    internal sealed class BroodKin : MonoBehaviour
    {
        private float nextLook;
        private string told;
        private static int count;

        public static bool Active => BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BlessingRules.Current?.Id == "Brood";
        private static int Others => Mathf.Clamp(count - 1, 0, Mathf.Max(0, BorrowedLightMod.GS.KinMost));
        internal static float Sight => Active ? 1f + Others * Mathf.Max(0f, BorrowedLightMod.GS.KinSight) : 1f;
        internal static float Bite => Active ? 1f + Others * Mathf.Max(0f, BorrowedLightMod.GS.KinBite) : 1f;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Brood Kin");
            DontDestroyOnLoad(go);
            go.AddComponent<BroodKin>();
        }

        /// <summary>For the Blessing page: null with fewer than two.</summary>
        public static string Summary() => !Active || Others < 1 ? null
            : $"{count} children together: +{Mathf.RoundToInt((Sight - 1f) * 100f)}% sight, +{Mathf.RoundToInt((Bite - 1f) * 100f)}% bite range";

        private void Update()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 0.5f;
            if (BorrowedLightMod.LS == null || HeroController.instance == null) return;
            if (!Active && count == 0) return;

            var sights = new List<GameObject>();
            var bites = new List<GameObject>();
            int n = 0;
            if (Active)
            {
                foreach (KnightHatchling h in FindObjectsOfType<KnightHatchling>()) Add(h.transform, "Enemy Range", "Damager", h.GetComponent<SwarmHatchling>()?.Starved ?? false);
                foreach (WeaverlingEnemyList w in FindObjectsOfType<WeaverlingEnemyList>())
                    if (w.transform.parent != null) Add(w.transform.parent, "Enemy List", "Enemy Damager", w.GetComponentInParent<SwarmWeaver>()?.Starved ?? false);
                foreach (GrimmEnemyRange g in FindObjectsOfType<GrimmEnemyRange>())
                {
                    PlayMakerFSM f = g.transform.parent != null ? g.transform.parent.GetComponents<PlayMakerFSM>().FirstOrDefault(m => m.FsmName == "Control") : null;
                    if (f == null) continue;
                    // Level 1 only sleeps and 5 is Carefree Melody: neither hunts.
                    int level = f.FsmVariables.GetFsmInt("Grimm Level")?.Value ?? 0;
                    if (level < 2 || level > 4) continue;
                    Add(g.transform.parent, "Enemy Range", null, DevouringSwarm.Active && DevouringSwarm.GrimmAsleep(DevouringSwarm.GrimmSlot(f)));
                }
            }
            void Add(Transform child, string sight, string bite, bool starved)
            {
                if (!starved) n++;
                Transform s = child.Find(sight), b = bite != null ? child.Find(bite) : null;
                if (s != null) sights.Add(s.gameObject);
                if (b != null) bites.Add(b.gameObject);
            }
            count = n;
            foreach (GameObject g in sights) KinRange.Of(g).Set(Sight, BorrowedLightMod.GS.KinSightFarthest);
            foreach (GameObject g in bites) KinRange.Of(g).Set(Bite, 0f);
            if (!Active) return;
            string now = Summary() ?? "";
            if (now != told)
            {
                told = now;
                if (now.Length > 0) BorrowedLightMod.Instance.Log($"Brood: {now}");
            }
        }
    }

    /// <summary>
    /// A child's sight or bite collider, with the size it came with. Pooled children keep it, and a Mitosis
    /// twin is copied with it, first size and all, so nothing grows twice.
    /// </summary>
    internal sealed class KinRange : MonoBehaviour
    {
        public float radius = -1f;
        public Vector2 size;
        public float by = 1f;

        public static KinRange Of(GameObject g)
        {
            KinRange k = g.GetComponent<KinRange>();
            if (k != null) return k;
            k = g.AddComponent<KinRange>();
            CircleCollider2D c = g.GetComponent<CircleCollider2D>();
            BoxCollider2D b = g.GetComponent<BoxCollider2D>();
            if (c != null) k.radius = c.radius;
            if (b != null) k.size = b.size;
            return k;
        }

        /// <summary>Grown to this many times its first size; a circle no farther than the farthest (0: no such limit), nor smaller than it was.</summary>
        public void Set(float times, float farthest)
        {
            if (Mathf.Approximately(times, by)) return;
            by = times;
            CircleCollider2D c = GetComponent<CircleCollider2D>();
            BoxCollider2D b = GetComponent<BoxCollider2D>();
            if (c != null && radius > 0f)
            {
                float r = radius * times;
                if (farthest > 0f) r = Mathf.Max(radius, Mathf.Min(r, farthest));
                c.radius = r;
            }
            if (b != null && size.x > 0f) b.size = size * times;
        }

        private void OnDisable() { if (!BroodKin.Active) Set(1f, 0f); }
    }
}

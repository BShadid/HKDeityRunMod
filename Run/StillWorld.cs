using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The room held still while the Knight and the menus go on (0.11.29, for Midnight Snack). Stopping the clock would stop the
    /// charm screen too: its machines count the same time. So everything in the room is held one by one: its machines, its
    /// animations, and whatever moves, where it was. All of it goes on from there when it's let go.
    /// </summary>
    internal sealed class StillWorld : MonoBehaviour
    {
        private sealed class Body { public Rigidbody2D Rb; public Vector2 Velocity; public float Spin; public Vector3 At; public Quaternion Turn; }

        private readonly List<(PlayMakerFSM fsm, bool again)> machines = new List<(PlayMakerFSM, bool)>();
        private readonly List<tk2dSpriteAnimator> clips = new List<tk2dSpriteAnimator>();
        private readonly List<(Animator a, float speed)> animators = new List<(Animator, float)>();
        private readonly List<Behaviour> tweens = new List<Behaviour>();
        private readonly List<Body> bodies = new List<Body>();
        private readonly List<Behaviour> walkers = new List<Behaviour>();

        /// <summary>
        /// A tiktik or a crawler (0.11.31, user: they never walked right again). They go by routines of their own, which switching the
        /// script off doesn't stop: held in place by force, a tiktik finished its turn round a corner in its head only, and walked off
        /// into the air. So the routine itself is stopped, never in the middle of a turn, and begun again afterwards.
        /// </summary>
        private sealed class Crawler { public MonoBehaviour Who; public tk2dSpriteAnimator Looks; public Rigidbody2D Rb; public bool Held; }
        private readonly List<Crawler> crawlers = new List<Crawler>();

        private const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        private static readonly System.Reflection.FieldInfo Turning = typeof(Climber).GetField("turnRoutine", Any);

        private static bool MidTurn(Crawler c) =>
            c.Who is Climber ? Turning != null && Turning.GetValue(c.Who) != null : c.Looks != null && c.Looks.IsPlaying("Turn");

        private void Stop(Crawler c)
        {
            c.Held = true;
            c.Who.StopAllCoroutines();
            if (c.Looks != null && c.Looks.Playing && !c.Looks.Paused) { c.Looks.Pause(); clips.Add(c.Looks); }
            if (c.Rb != null) bodies.Add(new Body { Rb = c.Rb, Velocity = c.Rb.velocity, Spin = 0f, At = c.Rb.transform.position, Turn = c.Rb.transform.rotation });
        }

        /// <summary>Those that were turning are held as soon as they've turned.</summary>
        private void Update() { foreach (Crawler c in crawlers) if (!c.Held && c.Who != null && !MidTurn(c)) Stop(c); }

        // What the Knight's charms send out isn't held: changing charms sends for them, and a machine that's off wouldn't hear.
        private static readonly string[] Companions = { "Knight Hatchling", "Weaverling", "Grimmchild", "Orbit Shield", "Dreamshield" };

        private static bool Leave(Transform t, Dictionary<Transform, bool> known)
        {
            Transform root = t.root;
            if (!known.TryGetValue(root, out bool leave))
                known[root] = leave = root.GetComponent<HeroController>() != null || root.GetComponent<GameCameras>() != null || root.GetComponent<GameManager>() != null
                    || root.GetComponentInChildren<UIManager>(true) != null || root.name.StartsWith("BorrowedLight");
            if (leave) return true;
            for (Transform p = t; p != null; p = p.parent) if (Companions.Any(c => p.name.StartsWith(c))) return true;
            return false;
        }

        public static StillWorld Hold()
        {
            var w = new GameObject("BorrowedLight Still World").AddComponent<StillWorld>();
            DontDestroyOnLoad(w.gameObject);
            var known = new Dictionary<Transform, bool>();   // by root
            bool Skip(Component c) => c == null || Leave(c.transform, known);
            foreach (PlayMakerFSM f in FindObjectsOfType<PlayMakerFSM>())
            {
                if (!f.enabled || Skip(f)) continue;
                bool again = true;
                try { again = f.Fsm.RestartOnEnable; f.Fsm.RestartOnEnable = false; } catch { continue; }
                f.enabled = false;
                w.machines.Add((f, again));
            }
            foreach (MonoBehaviour m in FindObjectsOfType<Climber>().Cast<MonoBehaviour>().Concat(FindObjectsOfType<global::Crawler>().Cast<MonoBehaviour>()))
                if (m.isActiveAndEnabled && !Skip(m)) w.crawlers.Add(new Crawler { Who = m, Looks = m.GetComponent<tk2dSpriteAnimator>(), Rb = m.GetComponent<Rigidbody2D>() });
            foreach (Walker k in FindObjectsOfType<Walker>())
                if (k.enabled && !Skip(k)) { k.enabled = false; w.walkers.Add(k); }
            bool Crawls(Component c) => w.crawlers.Any(x => x.Who.gameObject == c.gameObject);
            foreach (tk2dSpriteAnimator a in FindObjectsOfType<tk2dSpriteAnimator>())
                if (a.Playing && !a.Paused && !Skip(a) && !Crawls(a)) { a.Pause(); w.clips.Add(a); }
            foreach (Animator a in FindObjectsOfType<Animator>())
                if (a.speed != 0f && !Skip(a)) { w.animators.Add((a, a.speed)); a.speed = 0f; }
            foreach (iTween i in FindObjectsOfType<iTween>())
                if (i.enabled && !Skip(i)) { i.enabled = false; w.tweens.Add(i); }
            foreach (Rigidbody2D rb in FindObjectsOfType<Rigidbody2D>())
                if (rb.bodyType != RigidbodyType2D.Static && !Skip(rb) && !Crawls(rb))
                    w.bodies.Add(new Body { Rb = rb, Velocity = rb.velocity, Spin = rb.angularVelocity, At = rb.transform.position, Turn = rb.transform.rotation });
            w.Update();
            BorrowedLightMod.Instance.Log($"Still: {w.crawlers.Count} crawlers ({w.crawlers.Count(c => !c.Held)} still turning), {w.machines.Count} machines, {w.clips.Count + w.animators.Count} animations and {w.bodies.Count} bodies held");
            w.Pin();
            return w;
        }

        private void FixedUpdate() => Pin();
        private void LateUpdate() => Pin();

        /// <summary>Whatever its own script does to it, it's put back.</summary>
        private void Pin()
        {
            foreach (Body b in bodies)
            {
                if (b.Rb == null) continue;
                b.Rb.velocity = Vector2.zero;
                b.Rb.angularVelocity = 0f;
                if (b.Rb.transform.position != b.At) b.Rb.transform.position = b.At;
                if (b.Rb.transform.rotation != b.Turn) b.Rb.transform.rotation = b.Turn;
            }
        }

        public void LetGo()
        {
            foreach (Body b in bodies)
                if (b.Rb != null) { b.Rb.velocity = b.Velocity; b.Rb.angularVelocity = b.Spin; }
            bodies.Clear();
            foreach (var m in machines)
            {
                if (m.fsm == null) continue;
                m.fsm.enabled = true;
                try { m.fsm.Fsm.RestartOnEnable = m.again; } catch { }
            }
            foreach (tk2dSpriteAnimator a in clips) if (a != null && a.Paused) a.Resume();
            foreach (var a in animators) if (a.a != null) a.a.speed = a.speed;
            foreach (Behaviour t in tweens) if (t != null) t.enabled = true;
            foreach (Behaviour k in walkers) if (k != null) k.enabled = true;
            foreach (Crawler c in crawlers)
            {
                if (!c.Held || c.Who == null || !c.Who.isActiveAndEnabled) continue;
                try { c.Who.StartCoroutine((System.Collections.IEnumerator)c.Who.GetType().GetMethod("Walk", Any).Invoke(c.Who, null)); }
                catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Still: {c.Who.name} doesn't walk on: {e.Message}"); }
            }
            Destroy(gameObject);
        }
    }
}

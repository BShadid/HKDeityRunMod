using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Trained Great Slash (0.9.166), after the Mercenary's Eviscerate in Risk of Rain: let go from
    /// the second charge, the Knight vanishes and, unseen and untouchable, cuts through every foe
    /// within reach one after another; each cut is a Grubberfly's Elegy wave streaking out from where
    /// the Knight vanished through the foe (0.9.168; it went foe to foe). A guardian takes up to three
    /// cuts in a row, other foes one each, round again until the cuts are spent. Then the Knight is
    /// back where they stood.
    ///
    /// Reach (0.9.184, it was a circle of 21 all round): the way the Knight faces, like the Great
    /// Slash itself, <see cref="GlobalSettings.BladeEviscerateAhead"/> (13) ahead,
    /// <see cref="GlobalSettings.BladeEviscerateBehind"/> (1.5) behind for a foe on top of them,
    /// <see cref="GlobalSettings.BladeEviscerateHeight"/> (4.5) up and down, measured to the nearest
    /// part of the foe; on screen (<see cref="GlobalSettings.BladeEviscerateOnScreen"/>); and in sight:
    /// a clear line from the Knight's middle or head to the foe's middle, top or nearest part; <see cref="GlobalSettings.BladeEviscerateCuts"/> (6) cuts in all, going round
    /// the foes again if there are fewer, <see cref="GlobalSettings.BladeEviscerateInterval"/> (0.2 s)
    /// apart, each worth the nail's damage times <see cref="GlobalSettings.BladeEviscerateDamage"/>
    /// (1). They're nail cuts, so Deep Cut wounds and their bonus count. With no foe in reach, the
    /// Great Slash is as usual.
    /// </summary>
    internal class BladeEviscerate : MonoBehaviour
    {
        private static BladeEviscerate instance;

        /// <summary>Until when the Great Slash's machine is watched closely after an Eviscerate (0.9.186).</summary>
        internal static float RecentUntil = -10f;
        private static GameObject source;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Blade Eviscerate");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BladeEviscerate>();
            source = go;
            BladeOvercharge.Released += (art, trained) => { if (art == "Great" && trained) instance.Begin(); };
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => instance.Abort();
        }

        private bool running;
        private HeroController hero;
        private MeshRenderer body;
        private readonly List<Renderer> hiddenSlash = new List<Renderer>();
        private Vector3 home;
        private float gravity;
        private static GameObject beamPrefab;
        private static AudioClip cutClip;
        private static bool looked;

        private void Begin()
        {
            if (running) return;
            HeroController h = HeroController.instance;
            if (h == null) return;
            Vector2 at = Centre(h.gameObject);
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            var foes = InReach(h, at, scene, out string skipped);
            if (skipped.Length > 0) BorrowedLightMod.Instance.Log($"Blade: Eviscerate left out {skipped}");
            if (foes.Count == 0)
            {
                BorrowedLightMod.Instance.Log("Blade: trained Great Slash with no foe in reach: as usual");
                return;
            }
            StartCoroutine(Run(h, foes));
        }

        /// <summary>
        /// The foes the Eviscerate takes (0.9.184), nearest first: ahead the way the Knight faces, in
        /// the band, on screen, in sight. Foes near enough to wonder about but left out are named with why.
        /// </summary>
        private static List<HealthManager> InReach(HeroController h, Vector2 at, string scene, out string skipped)
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            float facing = h.cState.facingRight ? 1f : -1f;
            float ahead = Mathf.Max(1f, gs.BladeEviscerateAhead);
            float behind = Mathf.Max(0f, gs.BladeEviscerateBehind);
            float high = Mathf.Max(0.5f, gs.BladeEviscerateHeight);
            Camera cam = GameCameras.instance != null && GameCameras.instance.mainCamera != null ? GameCameras.instance.mainCamera : Camera.main;
            Vector2 head = at + Vector2.up * 0.6f;
            var taken = new List<KeyValuePair<HealthManager, float>>();
            var left = new List<string>();
            foreach (HealthManager f in FindObjectsOfType<HealthManager>())
            {
                if (f == null || f.isDead || f.hp <= 0 || !f.gameObject.activeInHierarchy || !Live(f.gameObject, scene)) continue;
                Bounds b = BoundsOf(f.gameObject);
                Vector2 c = b.center;
                Vector2 near = b.ClosestPoint(new Vector3(at.x, at.y, b.center.z));
                float dx = (near.x - at.x) * facing, dy = near.y - at.y;
                if (Vector2.Distance(at, near) > 30f) continue;   // not worth naming
                string why = null;
                if (dx < -behind) why = "behind";
                else if (dx > ahead) why = $"too far ({dx:0.#})";
                else if (Mathf.Abs(dy) > high) why = $"too far {(dy > 0 ? "up" : "down")} ({Mathf.Abs(dy):0.#})";
                else if (gs.BladeEviscerateOnScreen && cam != null && !OnScreen(cam, near)) why = "off screen";
                else
                {
                    Vector2 top = new Vector2(c.x, b.max.y - b.extents.y * 0.25f);
                    bool seen = false;
                    foreach (Vector2 from in new[] { at, head })
                    {
                        foreach (Vector2 to in new[] { c, top, near })
                            if (Physics2D.Linecast(from, to, 1 << 8).collider == null) { seen = true; break; }
                        if (seen) break;
                    }
                    if (!seen) why = "behind terrain";
                }
                if (why == null) taken.Add(new KeyValuePair<HealthManager, float>(f, Vector2.Distance(at, near)));
                else if (left.Count < 6) left.Add($"{Clean(f.name)} ({why})");
            }
            skipped = string.Join(", ", left);
            return taken.OrderBy(x => x.Value).Select(x => x.Key).ToList();
        }

        private static bool OnScreen(Camera cam, Vector2 p)
        {
            Vector3 v = cam.WorldToViewportPoint(new Vector3(p.x, p.y, 0f));
            return v.z > 0f && v.x >= -0.02f && v.x <= 1.02f && v.y >= -0.02f && v.y <= 1.02f;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            return col != null ? col.bounds : new Bounds(go.transform.position, Vector3.one);
        }

        /// <summary>
        /// In this room, its boss scene included (0.9.168): guardians such as the Mantis Lords live in
        /// "Fungus2_15_boss", loaded beside the room, and the room-only check left them out ("no foe in reach").
        /// </summary>
        internal static bool Live(GameObject go, string scene) =>
            SceneObjects.IsLive(go, scene) || (go.scene.isLoaded && go.scene.name.StartsWith(scene + "_"));

        private IEnumerator Run(HeroController h, List<HealthManager> foes)
        {
            running = true;
            hero = h;
            Look(h);
            home = h.transform.position;
            Vector3 last = Centre(h.gameObject);

            // Gone: unseen, untouchable, held where they stood.
            body = h.GetComponent<MeshRenderer>();
            if (body != null) body.enabled = false;
            hiddenSlash.Clear();
            Transform slash = h.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Great Slash");
            if (slash != null)
                foreach (Renderer r in slash.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) { r.enabled = false; hiddenSlash.Add(r); }
            h.cState.invulnerable = true;
            h.RelinquishControl();
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            gravity = rb != null ? rb.gravityScale : 0.79f;
            // Gravity off by hand, not through the controller's own switch, which keeps the scale it
            // found to give back later: in 0.9.166 that left the Knight floating until the next room.
            if (rb != null) { rb.gravityScale = 0f; rb.velocity = Vector2.zero; }

            int cuts = Mathf.Max(1, BorrowedLightMod.GS.BladeEviscerateCuts);
            int nail = PlayerData.instance != null ? PlayerData.instance.nailDamage : 5;
            int damage = Mathf.Max(1, Mathf.RoundToInt(nail * Mathf.Max(0.1f, BorrowedLightMod.GS.BladeEviscerateDamage)));
            float gap = Mathf.Max(0.02f, BorrowedLightMod.GS.BladeEviscerateInterval);
            var struck = new List<string>();
            // 0.9.168: a guardian takes up to BladeEviscerateBossCuts (3) cuts in a row before the next
            // foe; any other foe one at a time; round again until all the cuts are spent. Each cut goes
            // out from where the Knight vanished, not foe to foe.
            int bossCuts = Mathf.Max(1, BorrowedLightMod.GS.BladeEviscerateBossCuts);
            int at = 0, inRow = 0;
            for (int i = 0; i < cuts; i++)
            {
                foes.RemoveAll(f => f == null || f.isDead || f.hp <= 0 || !f.gameObject.activeInHierarchy);
                if (foes.Count == 0) break;
                if (at >= foes.Count) { at = 0; inRow = 0; }
                HealthManager foe = foes[at];
                bool boss = Guardians.GuardianTracker.IsBoss(foe);
                Vector3 to = Centre(foe.gameObject);
                Streak(last, to);
                if (cutClip != null) Sfx.PlayPitched(cutClip, 0.8f, 1f + 0.06f * i);
                foe.Hit(new HitInstance
                {
                    Source = source,
                    AttackType = AttackTypes.Nail,
                    DamageDealt = damage,
                    Multiplier = 1f,
                    MagnitudeMultiplier = 0.3f,
                    Direction = to.x >= last.x ? 0f : 180f,
                    IgnoreInvulnerable = false,
                });
                struck.Add(Clean(foe.name) + (boss ? " (guardian)" : ""));
                inRow++;
                if (!boss || inRow >= bossCuts) { at++; inRow = 0; }
                if (rb != null) rb.velocity = Vector2.zero;
                h.transform.position = home;
                yield return new WaitForSeconds(gap);
            }
            Restore();
            BorrowedLightMod.Instance.Log($"Blade: trained Great Slash: {struck.Count} cuts of {damage}: {string.Join(", ", struck.ToArray())}");
            yield return new WaitForSeconds(0.25f);   // a moment's grace on reappearing
            if (h != null) h.cState.invulnerable = false;
        }

        private void Restore()
        {
            if (!running) return;
            running = false;
            if (body != null) body.enabled = true;
            foreach (Renderer r in hiddenSlash) if (r != null) r.enabled = true;
            hiddenSlash.Clear();
            if (hero != null)
            {
                hero.transform.position = home;
                Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
                if (rb != null) { rb.position = home; rb.velocity = Vector2.zero; rb.gravityScale = Gravity(hero); }
                // 0.9.186: the Great Slash's own machine finishes the art (its animation, control, the
                // charge). Taking the animation back here (0.9.166-0.9.185) cut its animation short, so
                // the machine waited in "Stop Move" for an end that never came: the Knight kept the full
                // charge, every release was another Great Slash, and they hung in the air. Control and
                // animation are only taken back if the art is already over.
                string art = Safety.GravityGuard.NailArtState(hero);
                if (art == null || art == "Inactive")
                {
                    hero.RegainControl();
                    hero.StartAnimationControl();
                }
                else BorrowedLightMod.Instance.Log($"Blade: the Eviscerate's over with the Great Slash's machine in \"{art}\"; it finishes the art");
                RecentUntil = Time.time + 2f;
                StartCoroutine(KeepGravity(hero));
            }
        }

        /// <summary>The Knight's own gravity (the controller's DEFAULT_GRAVITY, 0.79).</summary>
        private static float Gravity(HeroController h)
        {
            object g = typeof(HeroController).GetField("DEFAULT_GRAVITY", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(h);
            return g is float f && f > 0.1f ? f : 0.79f;
        }

        private static bool gravityLogged;

        /// <summary>
        /// For a second after reappearing, the Knight's gravity is put back if something (the Great
        /// Slash's own ending, giving back the scale it saw while they were held) leaves it low while
        /// they aren't dashing, clinging to a wall or casting, which lower it themselves.
        /// </summary>
        private IEnumerator KeepGravity(HeroController h)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
                if (h == null) yield break;
                Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
                if (rb == null || rb.gravityScale >= 0.5f || h.cState.onGround) continue;
                if (h.cState.dashing || h.cState.wallSliding || h.cState.superDashing || h.cState.casting || h.cState.shadowDashing) continue;
                if (!gravityLogged)
                {
                    gravityLogged = true;
                    BorrowedLightMod.Instance.Log($"Blade: the Knight's gravity was {rb.gravityScale:0.00} {t:0.00}s after the Eviscerate (held at {gravity:0.00}); put back to {Gravity(h):0.00}");
                }
                rb.gravityScale = Gravity(h);
            }
        }

        private void Abort()
        {
            if (!running) return;
            StopAllCoroutines();
            Restore();
            if (hero != null) hero.cState.invulnerable = false;
        }

        // ---- The look ----

        private static void Look(HeroController h)
        {
            if (looked) return;
            looked = true;
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            beamPrefab = typeof(HeroController).GetField("grubberFlyBeamPrefabR", any)?.GetValue(h) as GameObject;
            cutClip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name.ToLowerInvariant().Contains("great_slash"))
                ?? Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == "hero_sword_1");
            BorrowedLightMod.Instance.Log($"Blade: trained Great Slash draws with {(beamPrefab != null ? beamPrefab.name : "no Grubberfly wave (drawn plain)")}; cuts sound as {cutClip?.name ?? "nothing"}");
        }

        /// <summary>A Grubberfly's Elegy wave from a to b, held still and fading: the look of the wave, none of its doing.</summary>
        private static void Streak(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float length = Mathf.Max(1.5f, d.magnitude + 1.2f);
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Vector3 mid = (a + b) / 2f;
            mid.z = (HeroController.instance != null ? HeroController.instance.transform.position.z : 0f) - 0.05f;
            if (beamPrefab == null) return;
            GameObject w = Instantiate(beamPrefab);
            // Only its picture: what moves it, hurts with it or times it out goes before it runs.
            foreach (Component c in w.GetComponentsInChildren<Component>(true))
                if (!(c is Transform || c is Renderer || c is MeshFilter || c is tk2dBaseSprite || c is tk2dSpriteAnimator))
                    DestroyImmediate(c);
            w.SetActive(true);
            w.transform.position = mid;
            w.transform.rotation = Quaternion.identity;   // measured flat, then turned
            Renderer r = w.GetComponentInChildren<Renderer>();
            float sx = Mathf.Max(0.01f, Mathf.Abs(w.transform.localScale.x));
            float native = r != null ? Mathf.Max(0.5f, r.bounds.size.x / sx) : 4f;
            Vector3 s = w.transform.localScale;
            w.transform.localScale = new Vector3(Mathf.Abs(s.x) * length / native, Mathf.Abs(s.y) * 1.25f, s.z);
            w.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            instance.StartCoroutine(FadeOut(w, 0.3f));
        }

        private static IEnumerator FadeOut(GameObject w, float time)
        {
            tk2dBaseSprite[] sprites = w.GetComponentsInChildren<tk2dBaseSprite>(true);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                if (w == null) yield break;
                float a = 1f - t / time;
                foreach (tk2dBaseSprite sp in sprites) if (sp != null) { Color c = sp.color; c.a = a; sp.color = c; }
                yield return null;
            }
            if (w != null) Destroy(w);
        }

        private static Vector3 Centre(GameObject go)
        {
            Collider2D col = go.GetComponent<Collider2D>();
            return col != null ? col.bounds.center : go.transform.position;
        }

        private static string Clean(string name)
        {
            int i = name.IndexOf(" (");
            return i > 0 ? name.Substring(0, i) : name;
        }
    }
}

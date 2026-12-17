using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// Trained Cyclone Slash (0.9.178): the clash ward. Let go from the second charge, for as long as the
    /// Knight spins (and <see cref="GlobalSettings.BladeWardGrace"/> after), the cyclone turns blows aside
    /// the way a nail clash does in the game: a "tink", the game's own spark, and no harm done.
    ///   - A projectile coming into the cyclone's reach is knocked away from the Knight (or, if it
    ///     doesn't move by physics, just made harmless) before it arrives.
    ///   - Any ordinary blow that still reaches the Knight while the ward is up (a body, a swing) is
    ///     turned aside instead of landing. Spikes, acid and the like still hurt.
    ///   - Each thing turned aside pays <see cref="GlobalSettings.BladeWardSoul"/> soul, for the first
    ///     <see cref="GlobalSettings.BladeWardPaid"/> in a spin: meeting the blow, not waiting it out.
    /// </summary>
    internal class BladeWard : MonoBehaviour
    {
        private static BladeWard instance;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Blade Ward");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BladeWard>();
            BladeOvercharge.Released += (art, trained) => { if (art == "Cyclone" && trained) instance.Begin(); };
            On.HeroController.TakeDamage += OnTakeDamage;
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) => instance.End("the room changed");
        }

        private bool up;
        private float until, startedAt;
        private int paid, turned;
        private HeroController hero;
        private GameObject cyclone;
        private readonly HashSet<int> met = new HashSet<int>();
        private bool loggedReach;

        public static bool Up => instance != null && instance.up;

        private void Begin()
        {
            HeroController h = HeroController.instance;
            if (h == null) return;
            if (h != hero || cyclone == null)
            {
                hero = h;
                cyclone = h.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Cyclone Slash")?.gameObject;
            }
            up = true;
            startedAt = Time.time;
            until = Time.time + 0.2f;
            paid = 0;
            turned = 0;
            met.Clear();
            Look();
            BorrowedLightMod.Instance.Log($"Blade: trained Cyclone Slash: the clash ward is up{(cyclone == null ? " (no Cyclone Slash object found: 1 s by the clock)" : "")}");
        }

        private void End(string why)
        {
            if (!up) return;
            up = false;
            HeroController h = HeroController.instance;
            if (h != null) StartCoroutine(Grace(h));
            BorrowedLightMod.Instance.Log($"Blade: the clash ward is down ({why}): {turned} turned aside, {paid * Mathf.Max(0, BorrowedLightMod.GS.BladeWardSoul)} soul");
        }

        private void Update()
        {
            if (!up) return;
            HeroController h = HeroController.instance;
            if (h == null) { End("no Knight"); return; }
            bool spinning = cyclone != null ? cyclone.activeInHierarchy : Time.time - startedAt < 1f;
            if (spinning) until = Time.time + Mathf.Max(0f, BorrowedLightMod.GS.BladeWardGrace);
            if (Time.time > until || Time.time - startedAt > 4f) { End(spinning ? "safety limit" : "the spin ended"); return; }
            Ward(h);
        }

        /// <summary>The cyclone's reach: its own hit boxes, widened a little; else a circle round the Knight.</summary>
        private Bounds Reach(HeroController h)
        {
            float pad = Mathf.Max(0f, BorrowedLightMod.GS.BladeWardPad);
            bool any = false;
            Bounds b = default;
            if (cyclone != null && cyclone.activeInHierarchy)
                foreach (Collider2D c in cyclone.GetComponentsInChildren<Collider2D>())
                {
                    if (c == null || !c.enabled) continue;
                    if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
                }
            Collider2D body = h.GetComponent<Collider2D>();
            Vector3 centre = body != null ? body.bounds.center : h.transform.position;
            if (!any)
            {
                float r = Mathf.Max(0.5f, BorrowedLightMod.GS.BladeWardRadius);
                b = new Bounds(centre, new Vector3(r * 2f, r * 2f, 1f));
            }
            else if (body != null) b.Encapsulate(body.bounds);
            b.Expand(new Vector3(pad * 2f, pad * 2f, 0f));
            if (!loggedReach)
            {
                loggedReach = true;
                BorrowedLightMod.Instance.Log($"Blade: the clash ward's reach: {b.size.x:0.0} x {b.size.y:0.0} ({(any ? "the cyclone's hit boxes" : "BladeWardRadius")}, plus {pad:0.0})");
            }
            return b;
        }

        /// <summary>Projectiles in reach: knocked away from the Knight, and harmless for a moment.</summary>
        private void Ward(HeroController h)
        {
            Bounds b = Reach(h);
            foreach (Collider2D c in Physics2D.OverlapBoxAll(b.center, b.size, 0f))
            {
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                DamageHero d = c.GetComponent<DamageHero>();
                if (d == null || d.damageDealt <= 0 || d.hazardType > 1) continue;
                if (c.GetComponentInParent<HealthManager>() != null) continue;   // an enemy's body or swing: the guard below
                if (!met.Add(c.gameObject.GetInstanceID())) continue;
                Rigidbody2D rb = c.attachedRigidbody;
                bool knocked = false;
                Vector2 away = (Vector2)(c.bounds.center - b.center);
                if (away.sqrMagnitude < 0.01f) away = h.cState.facingRight ? Vector2.right : Vector2.left;
                away.Normalize();
                if (rb != null && !rb.isKinematic && rb.velocity.sqrMagnitude > 1f)
                {
                    rb.velocity = away * Mathf.Max(rb.velocity.magnitude, 8f) * Mathf.Max(0.1f, BorrowedLightMod.GS.BladeWardKnock);
                    knocked = true;
                }
                StartCoroutine(Disarm(d));
                Clash(h, c.bounds.ClosestPoint(b.center), $"{Clean(c.name)} ({(knocked ? "knocked away" : "made harmless")})");
            }
        }

        private static IEnumerator Disarm(DamageHero d)
        {
            int was = d.damageDealt;
            d.damageDealt = 0;
            yield return new WaitForSeconds(1.5f);
            if (d != null && d.damageDealt == 0) d.damageDealt = was;   // it may be one of a pool, used again
        }

        /// <summary>Anything ordinary that still reaches the Knight while the ward is up is turned aside.</summary>
        private static void OnTakeDamage(On.HeroController.orig_TakeDamage orig, HeroController self,
            GameObject go, GlobalEnums.CollisionSide damageSide, int damageAmount, int hazardType)
        {
            BladeWard w = instance;
            if (w != null && w.up && go != null && hazardType <= 1 && damageAmount > 0)
            {
                // Touching a body keeps calling this every frame: one tink for each thing in a spin.
                if (w.met.Add(go.GetInstanceID()))
                {
                    Collider2D c = go.GetComponent<Collider2D>();
                    Collider2D body = self.GetComponent<Collider2D>();
                    Vector3 at = c != null && body != null ? (Vector3)c.bounds.ClosestPoint(body.bounds.center) : go.transform.position;
                    w.Clash(self, at, Clean(go.name));
                }
                return;
            }
            orig(self, go, damageSide, damageAmount, hazardType);
        }

        private static IEnumerator Grace(HeroController h)
        {
            // A moment past the spin, so a foe still touching doesn't land the blow the ward just turned.
            bool was = h.cState.invulnerable;
            h.cState.invulnerable = true;
            yield return new WaitForSeconds(0.2f);
            if (h != null && !was) h.cState.invulnerable = false;
        }

        // ---- The tink ----

        private static GameObject spark;
        private static AudioClip tinkClip;
        private static bool lookedSound;

        private void Clash(HeroController h, Vector3 at, string what)
        {
            turned++;
            if (spark != null)
            {
                GameObject s = Instantiate(spark, new Vector3(at.x, at.y, h.transform.position.z - 0.1f), Quaternion.identity);
                s.SetActive(true);
                Destroy(s, 2f);
            }
            if (tinkClip != null) Sfx.PlayPitched(tinkClip, 1f, UnityEngine.Random.Range(0.95f, 1.08f));
            int soul = Mathf.Max(0, BorrowedLightMod.GS.BladeWardSoul);
            bool pays = soul > 0 && paid < Mathf.Max(0, BorrowedLightMod.GS.BladeWardPaid);
            if (pays) { paid++; h.AddMPCharge(soul); }
            BorrowedLightMod.Instance.Log($"Blade: the clash ward turned aside {what}{(pays ? $"; +{soul} soul" : "")}");
        }

        /// <summary>
        /// The game's own clash: the spark a TinkEffect throws (spikes and armoured things carry one), kept
        /// as a copy once found; the sound by name (<see cref="GlobalSettings.BladeWardSound"/>, else one
        /// with "tink" in it, else "clash").
        /// </summary>
        private void Look()
        {
            if (spark == null)
            {
                try
                {
                    Type t = Type.GetType("TinkEffect, Assembly-CSharp");
                    FieldInfo f = t?.GetField("blockEffect", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (t != null && f != null)
                        foreach (UnityEngine.Object o in Resources.FindObjectsOfTypeAll(t))
                        {
                            if (!(f.GetValue(o) is GameObject fx) || fx == null) continue;
                            spark = Instantiate(fx);
                            spark.name = "BorrowedLight Clash Spark";
                            spark.SetActive(false);
                            DontDestroyOnLoad(spark);
                            BorrowedLightMod.Instance.Log($"Blade: the clash ward's spark: {fx.name} (from {((Component)o).name})");
                            break;
                        }
                    if (spark == null) BorrowedLightMod.Instance.Log("Blade: the clash ward found no TinkEffect here; clashes are sound only until one is");
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Blade: the clash ward's spark: {e.Message}"); }
            }
            if (tinkClip == null)
            {
                var clips = Resources.FindObjectsOfTypeAll<AudioClip>().Where(c => c != null).ToList();
                string want = BorrowedLightMod.GS.BladeWardSound;
                if (!string.IsNullOrEmpty(want)) tinkClip = clips.FirstOrDefault(c => c.name == want);
                tinkClip = tinkClip
                    ?? clips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("tink"))
                    ?? clips.FirstOrDefault(c => c.name == "hero_parry")   // 0.9.179: the game's clash sound, as found in play
                    ?? clips.FirstOrDefault(c => c.name.ToLowerInvariant().Contains("clash"));
                if (!lookedSound)
                {
                    lookedSound = true;
                    var names = clips.Select(c => c.name).Where(n => { string l = n.ToLowerInvariant(); return l.Contains("tink") || l.Contains("clash") || l.Contains("parry") || l.Contains("block"); })
                        .Distinct().OrderBy(n => n).ToArray();
                    BorrowedLightMod.Instance.Log($"Blade: the clash ward's sound: {tinkClip?.name ?? "none"} (candidates: {(names.Length > 0 ? string.Join(", ", names) : "none")})");
                }
            }
        }

        private static string Clean(string n) => string.IsNullOrEmpty(n) ? "?" : n.Replace("(Clone)", "").Trim();
    }
}

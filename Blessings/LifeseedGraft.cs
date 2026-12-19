using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// A thrown lifeseed (the Shell's left favor). Since 0.9.246 it's the Lifeseed Graft:
    ///
    /// Flying: it arcs and bounces as the grenade always did. If it never touches a foe, it bursts
    /// when its fuse (ShellGrenadeFuse) runs out, as before.
    ///
    /// Stuck: a seed that touches a live foe holds on where it touched and feeds, taking small bites
    /// (ShellGraftTick apart, about ShellGraftFeed nail hits in all) while it swells over
    /// ShellGraftFill seconds. Then it's full: it stops feeding, sweats and pulses for
    /// ShellGraftWindow seconds. A nail art that strikes the foe in that window pops it: no
    /// explosion, and its lifeblood mask comes back. Ordinary slashes do nothing to it. Left past
    /// the window, it bursts as the grenade does.
    ///
    /// Loose: if its foe dies (or vanishes) first, or the splash shakes it off (<see cref="ShakeLoose"/>),
    /// the seed drops and runs to the Knight. Any nail hit on it puts its mask back.
    ///
    /// A seed keeps the kind of mask it came from (wild, or banked/charm): put back, a wild one goes
    /// back on top, so it's the next one pulled (ShellLifeblood's wild count). At most
    /// ShellGraftMax are out at once.
    /// </summary>
    internal sealed class LifeseedGrenade : MonoBehaviour
    {
        internal enum Phase { Flying, Stuck, Loose }

        internal static readonly List<LifeseedGrenade> All = new List<LifeseedGrenade>();
        internal static int Out { get { All.RemoveAll(s => s == null); return All.Count; } }

        private Phase phase;
        private Vector2 v;
        private float t;            // time in this phase
        private GameObject source;
        private bool wasWild;
        private bool graft;         // the graft rules (ShellGraft); off, it's 0.9.245's grenade
        private Vector3 baseScale;

        // Stuck
        private HealthManager foe;
        private Vector3 offset;     // where on the foe, in its own space
        private int bites, fed;
        private bool full;
        private tk2dSpriteAnimator anim;
        private Renderer[] looks;

        // Loose
        private bool grounded;
        private float foot = 0.25f;   // from its middle down to the bottom of its picture (0.9.248)

        private static GlobalSettings GS => BorrowedLightMod.GS;

        public void Init(Vector2 velocity, GameObject from, bool wild)
        {
            v = velocity;
            source = from;
            wasWild = wild;
            graft = GS.ShellGraft;
            baseScale = transform.localScale;
            anim = GetComponentInChildren<tk2dSpriteAnimator>();
            looks = GetComponentsInChildren<Renderer>(true);
            All.Add(this);
        }

        private void OnDestroy() => All.Remove(this);

        public HealthManager Foe => phase == Phase.Stuck ? foe : null;
        public bool Full => phase == Phase.Stuck && full;
        public bool Wild => wasWild;

        private void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            switch (phase)
            {
                case Phase.Flying: Fly(dt); break;
                case Phase.Stuck: Feed(); break;
                case Phase.Loose: Run(dt); break;
            }
        }

        // ---------------------------------------------------------------- flying

        private void Fly(float dt)
        {
            if (t >= Mathf.Max(0.1f, GS.ShellGrenadeFuse)) { Burst("its fuse ran out"); return; }

            v.y -= GS.ShellGrenadeGravity * dt;
            Vector2 p = transform.position;
            Vector2 step = v * dt;
            if (graft && Touching(p, step, out HealthManager h, out Vector2 at)) { Stick(h, at); return; }

            RaycastHit2D hit = step.sqrMagnitude > 0f ? Physics2D.Raycast(p, step.normalized, step.magnitude + 0.25f, 1 << 8) : default;
            if (hit.collider != null)
            {
                // A bounce, losing most of its speed; resting once it's barely moving.
                p = hit.point + hit.normal * 0.25f;
                v = Vector2.Reflect(v, hit.normal) * 0.45f;
                if (Mathf.Abs(hit.normal.y) > 0.5f) v.x *= 0.7f;
                if (v.sqrMagnitude < 1f) v = Vector2.zero;
            }
            else p += step;
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            if (Mathf.Abs(v.x) > 0.1f) ShellGrenade.Face(gameObject, v.x);
        }

        /// <summary>A live foe within reach of the seed, along this frame's path (start, middle and end).</summary>
        private static bool Touching(Vector2 p, Vector2 step, out HealthManager foe, out Vector2 at)
        {
            foe = null; at = p;
            string scene = GameManager.instance != null ? GameManager.instance.sceneName : "";
            float reach = Mathf.Max(0.1f, GS.ShellGraftReach);
            float best = float.MaxValue;
            foreach (HealthManager h in Object.FindObjectsOfType<HealthManager>())
            {
                if (h == null || h.isDead || !h.gameObject.activeInHierarchy || !SceneObjects.IsLiveFoe(h.gameObject, scene)) continue;
                Collider2D[] own = h.GetComponents<Collider2D>();
                if (!own.Any(c => c != null && c.enabled)) own = h.GetComponentsInChildren<Collider2D>().Where(c => !c.isTrigger).ToArray();
                foreach (Collider2D c in own)
                {
                    if (c == null || !c.enabled) continue;
                    for (int i = 0; i <= 2; i++)
                    {
                        Vector2 q = p + step * (i / 2f);
                        if (c.bounds.SqrDistance(q) > (reach + 1f) * (reach + 1f)) continue;
                        Vector2 close = c.ClosestPoint(q);
                        float d = (close - q).magnitude;
                        if (d <= reach && d < best) { best = d; foe = h; at = close; }
                    }
                }
            }
            return foe != null;
        }

        // ---------------------------------------------------------------- stuck, feeding, full

        private void Stick(HealthManager h, Vector2 at)
        {
            phase = Phase.Stuck;
            t = 0f;
            foe = h;
            // A little way in from where it touched, so it sits on the foe's skin, not floating at the edge.
            Vector2 middle = h.transform.position;
            Vector2 sit = Vector2.MoveTowards(at, middle, 0.15f);
            offset = h.transform.InverseTransformPoint(new Vector3(sit.x, sit.y, h.transform.position.z));
            int total = Mathf.Max(1, Mathf.RoundToInt((PlayerData.instance != null ? PlayerData.instance.nailDamage : 5) * Mathf.Max(0f, GS.ShellGraftFeed)));
            int ticks = Mathf.Max(1, Mathf.FloorToInt(Mathf.Max(0.1f, GS.ShellGraftFill) / Mathf.Max(0.05f, GS.ShellGraftTick)));
            bites = Mathf.Max(1, Mathf.RoundToInt(total / (float)ticks));
            fed = 0;
            if (anim != null && ShellGrenade.Squirm != null) anim.Play(ShellGrenade.Squirm);
            BorrowedLightMod.Instance.Log($"Shell: a lifeseed grafted onto {h.gameObject.name} ({(wasWild ? "wild" : "banked or charm")}); {ticks} bites of {bites} while it fills, {Out} out");
        }

        private void Feed()
        {
            if (foe == null || foe.isDead || !foe.gameObject.activeInHierarchy) { Loosen(foe == null || foe.isDead ? "its foe died" : "its foe is gone"); return; }
            Vector3 at = foe.transform.TransformPoint(offset);
            transform.position = new Vector3(at.x, at.y, foe.transform.position.z - 0.05f);

            float fill = Mathf.Max(0.1f, GS.ShellGraftFill);
            float tick = Mathf.Max(0.05f, GS.ShellGraftTick);
            if (!full)
            {
                int due = Mathf.FloorToInt(t / tick);
                while (fed < due && t <= fill + 0.001f) { fed++; Bite(); if (foe == null || foe.isDead) return; }
                float k = Mathf.Clamp01(t / fill);
                float bump = Mathf.Max(0f, 1f - (t - fed * tick) / 0.12f) * 0.12f;   // a little gulp each bite
                Size(Mathf.Lerp(1f, Mathf.Max(1f, GS.ShellGraftSwell), k) + bump);
                if (t >= fill) GoFull();
                return;
            }

            float w = t - fill;
            if (w >= Mathf.Max(0.1f, GS.ShellGraftWindow)) { Burst("it was left too long"); return; }
            // Full: it throbs, faster as the window runs out, dimming between beats (colours can't go
            // brighter than the picture's own, so the beat is the picture at full and the rest dimmed).
            float left = 1f - w / Mathf.Max(0.1f, GS.ShellGraftWindow);
            float rate = Mathf.Lerp(16f, 6f, left);
            float beat = 0.5f + 0.5f * Mathf.Sin(w * rate);
            Size(Mathf.Max(1f, GS.ShellGraftSwell) * (1f + 0.08f * beat));
            Tint(Color.Lerp(new Color(0.55f, 0.7f, 0.95f, 1f), Color.white, beat));
        }

        private void GoFull()
        {
            full = true;
            // 0.9.247: no clip swap. 0.9.246 played the library's "Cocoon Sweat", which is the whole
            // cocoon's animation, not the lifeseed's: the seed turned into a giant cocoon. Now the
            // lifeseed's own run plays at double speed, a frantic squirm, with the throb below.
            if (anim != null && ShellGrenade.Squirm != null)
            {
                anim.Play(ShellGrenade.Squirm);
                anim.ClipFps = ShellGrenade.Squirm.fps * Mathf.Max(1f, GS.ShellGraftFullSquirm);
            }
            BorrowedLightMod.Instance.Log($"Shell: a lifeseed on {foe.gameObject.name} is full ({fed} bites); a nail art pops it in the next {GS.ShellGraftWindow:0.0}s");
        }

        /// <summary>
        /// One bite: taken straight off its health, so it doesn't knock the foe back or flash it; a
        /// bite that would kill is a real hit instead, so the foe dies the game's way.
        /// </summary>
        private void Bite()
        {
            if (foe == null || foe.isDead || foe.IsInvincible) return;   // a shielded foe isn't fed on
            if (foe.hp > bites) { foe.hp -= bites; return; }
            foe.Hit(new HitInstance
            {
                Source = source != null ? source : gameObject,
                AttackType = AttackTypes.Generic,
                DamageDealt = bites,
                Multiplier = 1f,
                MagnitudeMultiplier = 0f,
                Direction = 90f,
                IgnoreInvulnerable = true,
            });
        }

        private void Size(float k)
        {
            float side = transform.localScale.x < 0f ? -1f : 1f;
            transform.localScale = new Vector3(Mathf.Abs(baseScale.x) * k * side, Mathf.Abs(baseScale.y) * k, baseScale.z);
        }

        private void Tint(Color c)
        {
            if (looks == null) return;
            foreach (Renderer r in looks)
            {
                if (r == null) continue;
                tk2dBaseSprite s = r.GetComponent<tk2dBaseSprite>();
                if (s != null) s.color = c;
                else if (r is SpriteRenderer sr) sr.color = new Color(0.45f * c.r, 0.75f * c.g, c.b, 1f);
            }
        }

        /// <summary>A nail art struck the foe this seed is on: if it's full, it pops and its mask comes back.</summary>
        internal void Pop(string by)
        {
            if (!Full) return;
            BorrowedLightMod.Instance.Log($"Shell: a full lifeseed on {foe.gameObject.name} popped by {by}; its {(wasWild ? "wild" : "banked or charm")} mask comes back");
            ShellLifeblood.ReturnFromGrenade(wasWild);
            ShellGrenade.Splash(transform.position, small: true);
            AudioClip pop = ShellGrenade.BurstSound;
            if (pop != null) Sfx.PlayPitched(pop, GS.ShellGraftPopVolume, 1.25f);
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- loose: running to the Knight

        /// <summary>Drops off its foe (it died, or the splash shook it) and runs to the Knight.</summary>
        internal void Loosen(string why)
        {
            if (phase == Phase.Loose) return;
            phase = Phase.Loose;
            t = 0f;
            full = false;
            foe = null;
            grounded = false;
            v = new Vector2(Random.Range(-3f, 3f), 8f);
            Size(1f);
            Tint(Color.white);
            if (anim != null && ShellGrenade.Squirm != null) { anim.Play(ShellGrenade.Squirm); anim.ClipFps = ShellGrenade.Squirm.fps; }
            // 0.9.248: it stands on its picture's bottom, not 0.25 under its middle (it walked half sunk
            // into the floor).
            float low = float.MaxValue;
            if (looks != null) foreach (Renderer r in looks) if (r != null && r.enabled) low = Mathf.Min(low, r.bounds.min.y);
            if (low < float.MaxValue) foot = Mathf.Clamp(transform.position.y - low, 0.05f, 2f);
            BorrowedLightMod.Instance.Log($"Shell: a lifeseed shaken loose ({why}); it runs to the Knight (standing {foot:0.00} above its middle's floor), and a nail hit takes it back");
        }

        private void Run(float dt)
        {
            HeroController hero = HeroController.instance;
            Vector2 p = transform.position;
            if (hero != null && NailTouches(hero, p)) { Collect(); return; }

            if (grounded && hero != null)
            {
                float dx = hero.transform.position.x - p.x;
                float speed = Mathf.Abs(dx) > 0.7f ? Mathf.Max(0f, GS.ShellGraftRunSpeed) : 0f;
                v.x = Mathf.MoveTowards(v.x, Mathf.Sign(dx) * speed, 40f * dt);
            }
            v.y -= GS.ShellGrenadeGravity * dt;

            Vector2 step = v * dt;
            // Walls stop it; the floor catches it.
            if (Mathf.Abs(step.x) > 0f)
            {
                RaycastHit2D wall = Physics2D.Raycast(p, new Vector2(Mathf.Sign(step.x), 0f), Mathf.Abs(step.x) + 0.25f, 1 << 8);
                if (wall.collider != null) { step.x = 0f; v.x = 0f; }
            }
            RaycastHit2D floor = step.y < 0f ? Physics2D.Raycast(p, Vector2.down, -step.y + foot, 1 << 8) : default;
            if (floor.collider != null)
            {
                p.y = floor.point.y + foot;
                step.y = 0f;
                v.y = 0f;
                grounded = true;
            }
            else grounded = false;
            p += new Vector2(step.x, step.y);
            transform.position = new Vector3(p.x, p.y, transform.position.z);
            if (Mathf.Abs(v.x) > 0.1f) ShellGrenade.Face(gameObject, v.x);
        }

        private void Collect()
        {
            BorrowedLightMod.Instance.Log($"Shell: a loose lifeseed taken back with the nail; its {(wasWild ? "wild" : "banked or charm")} mask returns");
            ShellLifeblood.ReturnFromGrenade(wasWild);
            ShellGrenade.Splash(transform.position, small: true);
            Destroy(gameObject);
        }

        // The Knight's nail hit boxes (every attack tagged "Nail Attack": the slashes and the nail arts).
        private static HeroController strikesOf;
        private static Collider2D[] strikes;

        private static bool NailTouches(HeroController hero, Vector2 p)
        {
            if (strikesOf != hero || strikes == null)
            {
                strikesOf = hero;
                strikes = hero.GetComponentsInChildren<Collider2D>(true).Where(c => c != null && c.isTrigger && c.CompareTag("Nail Attack")).ToArray();
                BorrowedLightMod.Instance.Log($"Shell: loose lifeseeds are taken back by {strikes.Length} nail hit boxes: {string.Join(", ", strikes.Select(c => c.gameObject.name).Distinct())}");
            }
            foreach (Collider2D c in strikes)
            {
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                if (c.bounds.SqrDistance(p) > 4f) continue;
                if (c.OverlapPoint(p) || (c.ClosestPoint(p) - p).sqrMagnitude < 0.3f * 0.3f) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- bursting

        private void Burst(string why)
        {
            ShellLifeblood.BurstAt(transform.position, 1, source != null ? source : gameObject,
                GS.ShellGrenadeRadius, GS.ShellGrenadeNailMultiple, "lifeseed grenade");
            AudioClip boom = ShellGrenade.BoomSound();
            // Played flat, through the game's sound volume (0.9.63): PlayClipAtPoint made a 3D sound
            // at the burst, far from the camera's listener, so it was barely heard.
            if (boom != null) Sfx.Play(boom, GS.ShellGrenadeVolume);
            ShellGrenade.Splash(transform.position);
            if (graft) BorrowedLightMod.Instance.Log($"Shell: a lifeseed burst ({why}); its mask is spent");
            Destroy(gameObject);
        }

        // ---------------------------------------------------------------- for the rest of the mod

        /// <summary>The nail arts' attack objects on the Knight (their strikes pop full seeds).</summary>
        private static HeroController artsOf;
        private static Transform[] arts;

        internal static bool IsNailArt(GameObject src)
        {
            HeroController hero = HeroController.instance;
            if (hero == null || src == null) return false;
            if (artsOf != hero || arts == null)
            {
                artsOf = hero;
                arts = hero.GetComponentsInChildren<Transform>(true)
                    .Where(t => t.name == "Cyclone Slash" || t.name == "Great Slash" || t.name == "Dash Slash").ToArray();
                BorrowedLightMod.Instance.Log($"Shell: full lifeseeds pop to the nail arts: {string.Join(", ", arts.Select(a => a.name))}");
            }
            foreach (Transform a in arts) if (a != null && src.transform.IsChildOf(a)) return true;
            return false;
        }

        /// <summary>A nail art struck this foe: every full seed on it pops.</summary>
        internal static void ArtStruck(HealthManager h, GameObject by)
        {
            if (h == null || All.Count == 0) return;
            foreach (LifeseedGrenade s in All.ToList())
                if (s != null && s.Foe == h && s.Full) s.Pop(by != null ? by.name : "a nail art");
        }

        /// <summary>For the splash (to come): every seed on this foe, full or not, shaken loose to run to the Knight.</summary>
        internal static int ShakeLoose(HealthManager h, string why)
        {
            int n = 0;
            foreach (LifeseedGrenade s in All.ToList())
                if (s != null && s.Foe == h) { s.Loosen(why); n++; }
            return n;
        }

        /// <summary>
        /// The Knight is leaving the room: loose seeds come along (their masks back); stuck or flying
        /// ones are left behind, spent.
        /// </summary>
        internal static void LeaveRoom()
        {
            int back = 0, lost = 0;
            foreach (LifeseedGrenade s in All.ToList())
            {
                if (s == null) continue;
                if (s.phase == Phase.Loose) { ShellLifeblood.ReturnFromGrenade(s.wasWild); back++; }
                else lost++;
                Destroy(s.gameObject);
            }
            All.Clear();
            if (back + lost > 0) BorrowedLightMod.Instance.Log($"Shell: leaving the room with lifeseeds out: {back} loose came back, {lost} left behind");
        }
    }
}

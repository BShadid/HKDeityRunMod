using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// How the children pick and see their foes in a Borrowed Light run (0.9.111).
    ///
    /// A foe is something with a live HealthManager: Grimmchild's range keeps whatever on the enemy
    /// layer comes near, and in Hornet's arena something there that isn't her (in the middle of the
    /// room) drew its flameballs whenever it was nearer than she was.
    ///
    /// A foe can be seen when a line to the middle of its body (its collider's centre, not its
    /// transform) meets no ground on the way, or meets it only right at the foe. The game's own
    /// children look at a foe's transform, and a tiktik's sits on the surface it crawls on, often
    /// inside it: tiktiks round a platform's underside or edge were never seen. That's the half of
    /// Crossroads_07's tiktiks the children passed by (and the one in Crossroads_01).
    /// </summary>
    internal static class ChildAim
    {
        internal const int Terrain = 1 << 8;
        internal static readonly int EnemyMask = 1 << (LayerMask.NameToLayer("Enemies") >= 0 ? LayerMask.NameToLayer("Enemies") : 11);
        /// <summary>
        /// Ground this close to the foe's middle is the foe's own perch. 0.9.299: 0.5, was 0.9: a tiktik's middle is
        /// 0.48 off the surface it walks, so at 0.9 one round the corner of a platform counted as seen.
        /// </summary>
        private const float NearEnough = 0.5f;
        private const float BallRadius = 0.45f;   // a flameball bursts on ground it only brushes (0.48 across its middle)
        private static int shots, turned;
        private static FieldInfo grimmList;
        private static int grimmPicks, grimmRefused;
        private static readonly HashSet<int> hatchlingEyes = new HashSet<int>();   // what each hatchling finds its foes with, by id
        private static int eyesPassed, flapped;

        public static void Hook()
        {
            On.GrimmEnemyRange.GetTarget += (orig, self) =>
            {
                if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || self == null) return orig(self);
                try { return GrimmTarget(self); }
                catch (Exception e)
                {
                    BorrowedLightMod.Instance.LogWarn($"Aim: Grimmchild's target picking failed, the game's own used: {e.Message}");
                    return orig(self);
                }
            };
            On.HutongGames.PlayMaker.Actions.FireAtTarget.DoSetVelocity += (orig, self) =>
            {
                Vector3 offset = self.position.Value;
                float spread = self.spread.Value;
                bool set = false;
                try { set = AimShot(self); }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Aim: a flameball's aim failed, the game's own used: {e.Message}"); }
                orig(self);
                if (set) { self.position.Value = offset; self.spread.Value = spread; }
            };
            // 0.10.8 (user: the children go for the practice dummy in Deepnest_East_16). A hatchling's own aim takes anything
            // on the enemy layer, and nothing about the dummy tells it to stop: it isn't hurt, and never falls.
            On.KnightHatchling.Start += (orig, self) =>
            {
                orig(self);
                try { if (self.enemyRange != null) hatchlingEyes.Add(self.enemyRange.GetInstanceID()); }
                catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Aim: a hatchling's eye wasn't found: {e.Message}"); }
            };
            On.TriggerEnterEvent.OnTriggerStay2D += (orig, self, other) =>
            {
                if (hatchlingEyes.Count > 0 && BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && other != null
                    && hatchlingEyes.Contains(self.GetInstanceID()) && !IsAlive(other.gameObject) && !other.CompareTag("Hatchling Magnet"))
                {
                    if (eyesPassed++ == 0) BorrowedLightMod.Instance.Log($"Aim: the hatchlings pass over {other.name} (on the enemy layer, not alive)");
                    return;
                }
                orig(self, other);
            };
            // 0.10.8 (user: a Grimmchild hung by the bench with its wings out, still, until the Knight got up). Brought
            // into a room the quick way, it goes straight to following, and nothing starts it flying: it gets a clip
            // only when it turns or hurries, and beside a seated Knight it does neither.
            On.HutongGames.PlayMaker.Actions.GrimmChildFly.OnEnter += (orig, self) =>
            {
                orig(self);
                try
                {
                    if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return;
                    tk2dSpriteAnimator wings = self.objectA.Value != null ? self.objectA.Value.GetComponent<tk2dSpriteAnimator>() : null;
                    string fly = self.normalAnimationClip.Value;
                    if (wings == null || wings.Playing || string.IsNullOrEmpty(fly) || wings.GetClipByName(fly) == null) return;
                    wings.Play(fly);
                    if (flapped++ < 3) BorrowedLightMod.Instance.Log($"Aim: {self.objectA.Value.name} was following with its wings still; now flying ({fly})");
                }
                catch (Exception e) { if (flapped++ < 3) BorrowedLightMod.Instance.LogWarn($"Aim: couldn't set a Grimmchild's wings going: {e.Message}"); }
            };
        }

        /// <summary>
        /// 0.10.8: a creature, living or dead: it, or what it's part of, has health. The enemy layer holds other things:
        /// the practice dummy, crystal lasers, bushes. (Not IsFoe: a foe killed by the very bite being asked about is alive here.)
        /// </summary>
        internal static bool IsAlive(GameObject e) =>
            e != null && (e.GetComponent<HealthManager>() != null || e.GetComponentInParent<HealthManager>() != null);

        /// <summary>
        /// 0.9.299 (user: it shot at the platform's middle, not the tiktik on it). Picking a foe looked at its body
        /// (0.9.111), but the shot itself still flew at the foe's transform, which on a tiktik is where its
        /// feet touch the platform, and strayed up to 15 degrees either way. Now it flies at the body's
        /// middle, a little off the ground beneath it, and strays no wider than the body. If the foe has gone out of
        /// sight since it was picked, the nearest one in sight is shot at instead.
        /// </summary>
        private static bool AimShot(HutongGames.PlayMaker.Actions.FireAtTarget shot)
        {
            if (BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) return false;
            GameObject child = shot.Fsm?.GameObject;
            if (child == null || !(child.name.StartsWith("Grimmchild") || child.GetComponent<BroodMitosis.Twin>() != null)) return false;
            GameObject ball = shot.Fsm.GetOwnerDefaultTarget(shot.gameObject);
            GameObject foe = shot.target.Value;
            if (ball == null || foe == null) return false;
            Vector2 from = ball.transform.position;
            if (!IsFoe(foe) || !CanSee(from, foe))
            {
                GrimmEnemyRange range = child.GetComponentInChildren<GrimmEnemyRange>();
                GameObject other = range != null ? GrimmTarget(range) : null;
                if (other != null && other != foe)
                {
                    if (turned++ < 3) BorrowedLightMod.Instance.Log($"Aim: {foe.name} went out of Grimmchild's sight; it shoots at {other.name}");
                    shot.target.Value = foe = other;
                }
            }
            Vector2 at = AimPoint(foe);
            // Off its perch, so the ball doesn't brush the ground on its way in.
            foreach (Vector2 way in new[] { Vector2.down, Vector2.up, Vector2.left, Vector2.right })
            {
                RaycastHit2D near = Physics2D.Raycast(at, way, BallRadius + 0.25f, Terrain);
                if (near.collider != null && near.distance > 0.01f) at -= way * (BallRadius + 0.25f - near.distance);
            }
            Collider2D body = Body(foe);
            float half = body != null ? Mathf.Min(body.bounds.extents.x, body.bounds.extents.y) : 0.5f;
            float dist = Mathf.Max(0.5f, (at - from).magnitude);
            Vector3 feet = foe.transform.position;
            shot.position.Value = new Vector3(at.x - feet.x, at.y - feet.y, 0f);
            shot.spread.Value = Mathf.Min(shot.spread.Value, Mathf.Atan2(half, dist) * Mathf.Rad2Deg);
            if (shots++ < 6) BorrowedLightMod.Instance.Log($"Aim: a flameball at {foe.name}, {dist:0.0} away: its middle is ({at.x - feet.x:+0.00;-0.00}, {at.y - feet.y:+0.00;-0.00}) from its transform, strays {shot.spread.Value:0} degrees at most");
            return true;
        }

        /// <summary>Whether a flameball's whole width has a clear way from here to the foe.</summary>
        private static bool ClearFlight(Vector2 from, GameObject e)
        {
            Vector2 to = (Vector2)AimPoint(e) - from;
            float dist = to.magnitude - 0.9f;   // its own perch is that near
            return dist <= 0f || Physics2D.CircleCast(from, BallRadius, to.normalized, dist, Terrain).collider == null;
        }

        /// <summary>Grimmchild's pick: the nearest foe in its range that it can see, those a flameball has a clear way to first (0.9.299).</summary>
        private static GameObject GrimmTarget(GrimmEnemyRange range)
        {
            grimmList = grimmList ?? typeof(GrimmEnemyRange).GetField("enemyList", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (!(grimmList?.GetValue(range) is IEnumerable list)) return null;
            Vector2 from = range.transform.position;
            GameObject best = null;
            float bestD = float.MaxValue;
            foreach (object o in list)
            {
                GameObject e = o as GameObject ?? (o as Component)?.gameObject;
                if (e == null) continue;
                if (!IsFoe(e))
                {
                    if (grimmRefused++ < 3) BorrowedLightMod.Instance.Log($"Aim: Grimmchild passes over {e.name} (in its range, not a foe)");
                    continue;
                }
                if (!CanSee(from, e)) continue;
                float d = ((Vector2)AimPoint(e) - from).sqrMagnitude;
                if (!ClearFlight(from, e)) d += 10000f;
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best != null && grimmPicks++ < 2) BorrowedLightMod.Instance.Log($"Aim: Grimmchild picks {best.name}");
            return best;
        }

        /// <summary>
        /// Something alive to fight: a HealthManager on it (or what it's part of), not dead. 0.9.300 (user: Grimmchild
        /// kept shooting at nothing after the False Knight fell): and something of it to hit. He never "dies": his last
        /// scene switches his collider off and leaves him 65 health, so his middle, 5 up in empty air, was a target.
        /// A guardian counted as beaten isn't a foe either (some kneel or bow with all their colliders on).
        /// </summary>
        internal static bool IsFoe(GameObject e)
        {
            if (e == null || !e.activeInHierarchy || Body(e) == null) return false;
            HealthManager hm = e.GetComponent<HealthManager>() ?? e.GetComponentInParent<HealthManager>();
            return hm != null && hm.hp > 0 && !hm.isDead && !Guardians.GuardianTracker.IsFallen(hm);
        }

        /// <summary>The middle of a foe's body: its first live collider's centre (its transform otherwise).</summary>
        internal static Vector3 AimPoint(GameObject e)
        {
            Collider2D c = Body(e);
            return c != null ? c.bounds.center : e.transform.position;
        }

        internal static Collider2D Body(GameObject e)
        {
            foreach (Collider2D c in e.GetComponents<Collider2D>())
                if (c != null && c.enabled && !c.isTrigger) return c;
            foreach (Collider2D c in e.GetComponents<Collider2D>())
                if (c != null && c.enabled) return c;
            return null;
        }

        /// <summary>No ground between here and the foe's middle, save right at the foe (its perch).</summary>
        internal static bool CanSee(Vector2 from, GameObject e)
        {
            Vector2 to = AimPoint(e);
            RaycastHit2D hit = Physics2D.Linecast(from, to, Terrain);
            return hit.collider == null || (to - hit.point).magnitude <= NearEnough;
        }

        /// <summary>The nearest foe within reach that can be seen from here, or null.</summary>
        internal static GameObject NearestFoe(Vector2 from, float reach)
        {
            GameObject best = null;
            float bestD = float.MaxValue;
            var seen = new HashSet<GameObject>();
            foreach (Collider2D c in Physics2D.OverlapCircleAll(from, reach, EnemyMask))
            {
                GameObject e = c?.gameObject;
                if (e == null || !seen.Add(e) || !IsFoe(e) || !CanSee(from, e)) continue;
                float d = ((Vector2)AimPoint(e) - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }
    }
}

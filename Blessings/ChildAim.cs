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
        private const float NearEnough = 0.9f;   // ground this close to the foe's middle is the foe's own perch
        private static FieldInfo grimmList;
        private static int grimmPicks, grimmRefused;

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
        }

        /// <summary>Grimmchild's pick: the nearest foe in its range that it can see.</summary>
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
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best != null && grimmPicks++ < 2) BorrowedLightMod.Instance.Log($"Aim: Grimmchild picks {best.name}");
            return best;
        }

        /// <summary>Something alive to fight: a HealthManager on it (or what it's part of), not dead.</summary>
        internal static bool IsFoe(GameObject e)
        {
            if (e == null || !e.activeInHierarchy) return false;
            HealthManager hm = e.GetComponent<HealthManager>() ?? e.GetComponentInParent<HealthManager>();
            return hm != null && hm.hp > 0 && !hm.isDead;
        }

        /// <summary>The middle of a foe's body: its first live collider's centre (its transform otherwise).</summary>
        internal static Vector3 AimPoint(GameObject e)
        {
            foreach (Collider2D c in e.GetComponents<Collider2D>())
                if (c != null && c.enabled && !c.isTrigger) return c.bounds.center;
            foreach (Collider2D c in e.GetComponents<Collider2D>())
                if (c != null && c.enabled) return c.bounds.center;
            return e.transform.position;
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

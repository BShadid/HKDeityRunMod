using System.Collections.Generic;
using UnityEngine;

namespace BorrowedLight.Economy
{
    /// <summary>
    /// Each enemy drops Geo once per loop. Stops farming enemies that respawn when you
    /// re-enter a room, summons such as King Vengefly's endless vengeflies, and enemies
    /// reset by resting at a bench or reloading the game.
    /// </summary>
    internal static class EnemyGeo
    {
        // Where each enemy stood when it loaded, so a respawned enemy is recognized as the same one.
        private static readonly Dictionary<int, Vector3> startPositions = new Dictionary<int, Vector3>();

        public static void Hook()
        {
            On.HealthManager.Awake += OnAwake;
            On.HealthManager.Die += OnDie;
        }

        private static void OnAwake(On.HealthManager.orig_Awake orig, HealthManager self)
        {
            orig(self);
            startPositions[self.GetInstanceID()] = self.transform.position;
        }

        private static void OnDie(On.HealthManager.orig_Die orig, HealthManager self,
            float? attackDirection, AttackTypes attackType, bool ignoreEvasion)
        {
            if (BorrowedLightMod.LoopIsRunning())
            {
                if (!BorrowedLightMod.LS.PaidEnemies.Add(KeyOf(self)))
                {
                    // Already paid out this loop: it dies, but drops nothing.
                    self.SetGeoSmall(0);
                    self.SetGeoMedium(0);
                    self.SetGeoLarge(0);
                }
            }
            startPositions.Remove(self.GetInstanceID());
            orig(self, attackDirection, attackType, ignoreEvasion);
        }

        /// <summary>
        /// Placed enemies are identified by room, name and starting spot. Summoned ones are
        /// copies with a shared name ("Buzzer(Clone)"), so the first of each kind in a room pays.
        /// </summary>
        private static string KeyOf(HealthManager hm)
        {
            GameObject go = hm.gameObject;
            string where = $"{go.scene.name}/{go.name}";
            if (go.name.Contains("(Clone)")) return where;

            Vector3 p = startPositions.TryGetValue(hm.GetInstanceID(), out Vector3 start) ? start : hm.transform.position;
            return $"{where}@{Mathf.RoundToInt(p.x)},{Mathf.RoundToInt(p.y)}";
        }
    }
}

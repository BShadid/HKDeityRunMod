using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DeityRun.Hub
{
    /// <summary>
    /// The market: the City of Tears plaza (Ruins2_04), reached through Jiji's door in Dirtmouth.
    ///
    /// It starts out full of the plaza's enemies. Once they're all dead, it's the market for good:
    /// rescued vendors move from Dirtmouth's street into their own base-game rooms, each behind one
    /// of the plaza's doors, so their real shops (menus, upgrades, dialogue) work as built. A
    /// vendor's door stays shut until they're rescued; the plaza's other ways out are sealed.
    ///
    ///   left1                  Dirtmouth (Jiji's door)
    ///   door_Ruin_House_01     Salubra       Room_Charm_Shop
    ///   door_Ruin_House_02     Leg Eater     Fungus2_26
    ///   door_Ruin_House_03     the Nailsmith Room_nailsmith
    ///   door_Ruin_Elevator     Lemm          Ruins1_05b
    ///   right1                 (the Grubfather, Crossroads_38, with hub stage 5)
    ///   left2, right2          sealed
    ///
    /// None of these rooms ever appear in a loop (LoopPlans.Excluded).
    /// </summary>
    internal static class Market
    {
        public const string Plaza = "Ruins2_04";
        public const string Entrance = "left1";
        public const string TownDoor = "door_jiji";

        private sealed class Stall
        {
            public string Npc, Door, Scene, Gate;
            public string[] SealInRoom = new string[0];
        }

        private static readonly Stall[] Stalls =
        {
            new Stall { Npc = "Salubra", Door = "door_Ruin_House_01", Scene = "Room_Charm_Shop", Gate = "left1" },
            new Stall { Npc = "LegEater", Door = "door_Ruin_House_02", Scene = "Fungus2_26", Gate = "left1" },
            new Stall { Npc = "Nailsmith", Door = "door_Ruin_House_03", Scene = "Room_nailsmith", Gate = "left1" },
            new Stall { Npc = "Lemm", Door = "door_Ruin_Elevator", Scene = "Ruins1_05b", Gate = "left1", SealInRoom = new[] { "top1", "bot1", "right1" } },
        };

        /// <summary>Rooms that belong to the market and are kept out of the loops.</summary>
        public static readonly string[] Scenes = { Plaza, "Room_Charm_Shop", "Fungus2_26", "Room_nailsmith", "Ruins1_05b", "Crossroads_38" };

        public static bool Open => DeityRunMod.LS != null && DeityRunMod.LS.MarketOpen;

        /// <summary>Vendors who've moved off the street: rescued, with the market open.</summary>
        public static bool MovedIn(string npcId) => Open && Stalls.Any(s => s.Npc == npcId);

        public static void Hook()
        {
            // The doors the market uses are locked in a fresh game (Jiji's needs a Simple Key, and
            // two of the plaza's are opened from the far side). In a Deity Run they're open.
            Modding.ModHooks.GetPlayerBoolHook += (name, orig) =>
            {
                if (DeityRunMod.LS == null || !DeityRunMod.LS.IsDeityRun) return orig;
                return name == nameof(PlayerData.jijiDoorUnlocked) || name == nameof(PlayerData.bathHouseOpened)
                    || name == nameof(PlayerData.city2_sewerDoor) ? true : orig;
            };
        }

        /// <summary>Every room change between loops: points the market's doors where they go.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (DeityRunMod.LS == null || !DeityRunMod.LS.IsDeityRun || DeityRunMod.LS.LoopActive) return;

            if (scene == LoopChain.HubScene)
            {
                Point(scene, TownDoor, Plaza, Entrance);
                return;
            }
            if (scene == Plaza)
            {
                Safety.SafeGround.Reset();
                Point(scene, Entrance, LoopChain.HubScene, TownDoor);
                foreach (Stall s in Stalls)
                {
                    if (Open && DirtmouthFigures.IsRescued(s.Npc)) Point(scene, s.Door, s.Scene, s.Gate);
                    else Shut(scene, s.Door);
                }
                foreach (string gate in new[] { "left2", "right1", "right2" }) Shut(scene, gate);

                if (Open) GameManager.instance.StartCoroutine(KeepQuiet());
                else GameManager.instance.StartCoroutine(WatchForCleared());
                return;
            }
            Stall stall = Stalls.FirstOrDefault(s => s.Scene == scene);
            if (stall != null)
            {
                Safety.SafeGround.Reset();
                Point(scene, stall.Gate, Plaza, stall.Door);
                foreach (string gate in stall.SealInRoom) Shut(scene, gate);
            }
        }

        private static IEnumerable<TransitionPoint> Exits(string scene) =>
            Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene.name == scene);

        private static void Point(string scene, string gate, string toScene, string toGate)
        {
            TransitionPoint tp = Exits(scene).FirstOrDefault(t => t.name == gate);
            if (tp == null) { DeityRunMod.Instance.LogWarn($"Market: no {scene}[{gate}]"); return; }
            tp.targetScene = toScene;
            tp.entryPoint = toGate;
            Collider2D c = tp.GetComponent<Collider2D>();
            if (c != null) c.enabled = true;
        }

        private static void Shut(string scene, string gate)
        {
            TransitionPoint tp = Exits(scene).FirstOrDefault(t => t.name == gate);
            if (tp != null) Rewiring.Seal(scene, tp);
        }

        // ---- Clearing the plaza ----

        private static List<HealthManager> Enemies(string scene) =>
            Object.FindObjectsOfType<HealthManager>()
                .Where(h => h != null && h.gameObject.scene.name == scene && h.gameObject.activeInHierarchy && !h.isDead)
                .ToList();

        private static IEnumerator WatchForCleared()
        {
            yield return new WaitForSeconds(1f);   // late spawners
            List<HealthManager> left = Enemies(Plaza);
            DeityRunMod.Instance.Log($"Market: the plaza holds {left.Count} enemies: {string.Join(", ", left.Select(h => h.name))}");
            int lastCount = left.Count;
            float sinceChange = 0f;
            while (GameManager.instance.sceneName == Plaza)
            {
                left = Enemies(Plaza);
                if (left.Count == 0) { OpenMarket(); yield break; }
                if (left.Count != lastCount) { lastCount = left.Count; sinceChange = 0f; }
                sinceChange += 0.5f;
                if (sinceChange == 60f)   // a minute with no kills: say who's left, in case one can't be reached
                    DeityRunMod.Instance.Log($"Market: still {left.Count} left: {string.Join(", ", left.Select(h => $"{h.name} at ({h.transform.position.x:0}, {h.transform.position.y:0})"))}");
                yield return new WaitForSeconds(0.5f);
            }
        }

        private static void OpenMarket()
        {
            DeityRunMod.LS.MarketOpen = true;
            DeityRunMod.Instance.Log("Market: the plaza is clear; rescued vendors move in");
            OnRoomEntered(Plaza);   // open the rescued vendors' doors now
            ItemChanger.Internal.DialogueCenter.SendLoreMessage(
                "The plaza falls quiet.<br>Those you've brought back to Dirtmouth can set up shop here now.",
                null, ItemChanger.TextType.Lore);
        }

        /// <summary>Once the market is open, the plaza's enemies stay gone.</summary>
        private static IEnumerator KeepQuiet()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return i == 0 ? null : new WaitForSeconds(0.5f);
                foreach (HealthManager h in Enemies(Plaza)) h.gameObject.SetActive(false);
            }
        }
    }
}

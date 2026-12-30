using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Blessings;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// 0.9.297 (user: a gap in the lifeblood masks until the next bench): the HUD's lifeblood masks kept true to
    /// the lifeblood carried.
    ///
    /// The HUD draws lifeblood only when told: "UPDATE BLUE HEALTH" clears the masks and draws what the charms
    /// give, "ADD BLUE HEALTH" draws one more after the last (its machine, "Blue Health Control", hears either
    /// only while idle). Lifeblood set in the save without it is carried but not drawn, and what's added next
    /// lands past the gap. A few times a second in a run, the masks drawn are counted off against the lifeblood
    /// carried: a missing one is drawn in its own place, one too many is told to go, and one standing in another's
    /// place is moved. Only what's still wrong at a second look is touched, so the game's own animations finish.
    /// </summary>
    internal sealed class LifebloodBar : MonoBehaviour
    {
        private const float LookEvery = 0.25f;
        private const float FirstX = -10.32f, StepX = 0.94f;   // the machine's own sums, in the Health object's space

        private static GameCameras of;
        private static PlayMakerFSM control;
        private float next;
        private string last;

        private static PlayMakerFSM Control
        {
            get
            {
                GameCameras gc = GameCameras.instance;
                if (gc == null) return null;
                if (of != gc || control == null)
                {
                    of = gc;
                    control = gc.GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Blue Health Control");
                }
                return control;
            }
        }

        /// <summary>The HUD can take lifeblood now.</summary>
        internal static bool Ready => Control != null && Control.gameObject.activeInHierarchy && Control.ActiveStateName == "Idle";

        /// <summary>What the HUD's lifeblood machine is doing, for the log.</summary>
        internal static string State => Control == null ? "not found" : Control.gameObject.activeInHierarchy ? Control.ActiveStateName : "switched off";

        /// <summary>One more lifeblood mask, carried and drawn. False if the HUD didn't take it: nothing has changed then.</summary>
        internal static bool AddOne()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || !Ready) return false;
            int before = pd.healthBlue;
            EventRegister.SendEvent("ADD BLUE HEALTH");
            own += Mathf.Max(0, pd.healthBlue - before);
            return pd.healthBlue > before;
        }

        private static int own;

        /// <summary>The masks AddOne has added since this was last asked: a bench's refill, not lifeblood picked up.</summary>
        internal static int TakeOwn() { int n = own; own = 0; return n; }

        /// <summary>
        /// The lifeblood masks on the HUD, by their number (from 1, left to right). Each is a copy the HUD made; the
        /// "Joni Health" that always lies among them is a spare with a machine of the same name, no mask of the Knight's
        /// (0.9.298: it was counted, and moved about).
        /// </summary>
        internal static void Masks(List<KeyValuePair<int, Transform>> into)
        {
            into.Clear();
            if (Control == null) return;
            foreach (Transform child in Control.transform)
            {
                if (!child.gameObject.activeInHierarchy || !child.name.EndsWith("(Clone)")) continue;
                FsmInt number = Machine(child)?.FsmVariables.FindFsmInt("Health Number");
                if (number != null && number.Value > 0) into.Add(new KeyValuePair<int, Transform>(number.Value, child));
            }
        }

        private static PlayMakerFSM Machine(Transform mask)
        {
            foreach (PlayMakerFSM f in mask.GetComponents<PlayMakerFSM>()) if (f.FsmName == "blue_health_display") return f;
            return null;
        }

        private readonly List<KeyValuePair<int, Transform>> masks = new List<KeyValuePair<int, Transform>>();

        /// <summary>Draws the mask of this number (from 1) without changing what's carried: the machine draws after the count it reads, and raises it.</summary>
        private static bool Draw(PlayerData pd, int number)
        {
            if (!Ready) return false;
            int carried = pd.healthBlue;
            pd.healthBlue = number - 1;
            try
            {
                EventRegister.SendEvent("ADD BLUE HEALTH");
                return pd.healthBlue == number;
            }
            finally { pd.healthBlue = carried; }
        }

        private static bool Going(string state) => state == "Health Reset" || state == "Destroy Self" || state == "Break?";

        private void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + LookEvery;
            PlayerData pd = PlayerData.instance;
            if (pd == null || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight || Time.timeScale <= 0f
                || HeroController.instance == null || GameManager.instance == null || GameManager.instance.gameState != GlobalEnums.GameState.PLAYING
                || ShellLifeblood.Refilling || !Ready) { last = null; return; }

            // Hiveblood grows Joni's masks back with machines of their own: those are left to it.
            bool hive = pd.GetBool("equippedCharm_29") && pd.GetBool("equippedCharm_27");
            int first = hive ? pd.joniHealthBlue + 1 : 1;
            int beforeThem = pd.GetInt("maxHealth");
            var there = new HashSet<int>();
            var astray = new List<KeyValuePair<Transform, float>>();
            int over = 0;
            Masks(masks);
            foreach (var m in masks)
            {
                Transform child = m.Value;
                string state = Machine(child).ActiveStateName;
                if (Going(state)) continue;
                there.Add(m.Key);
                if (m.Key > pd.healthBlue && state == "Idle") over++;
                float x = FirstX + StepX * (beforeThem + m.Key - 1);
                if (Mathf.RoundToInt((child.localPosition.x - x) / StepX) != 0) astray.Add(new KeyValuePair<Transform, float>(child, x));
            }
            if (hive) over = 0;
            List<int> missing = Enumerable.Range(first, Mathf.Max(0, pd.healthBlue - first + 1)).Where(n => !there.Contains(n)).ToList();
            if (missing.Count == 0 && over == 0 && astray.Count == 0) { last = null; return; }

            string now = $"{pd.healthBlue}|{string.Join(",", missing.Select(n => n.ToString()).ToArray())}|{over}|{astray.Count}";
            if (now != last) { last = now; return; }   // a second look first
            last = null;

            foreach (var a in astray) a.Key.localPosition = new Vector3(a.Value, a.Key.localPosition.y, a.Key.localPosition.z);
            if (over > 0) EventRegister.SendEvent("HERO DAMAGED");   // each mask checks itself against what's carried, as at a blow
            int drawn = missing.Count(n => Draw(pd, n));
            if (drawn < missing.Count) next = Time.unscaledTime + 3f;
            BorrowedLightMod.Instance.Log($"Lifeblood bar: put right with {pd.healthBlue} carried:" +
                (missing.Count > 0 ? $" {drawn} of {missing.Count} missing drawn ({string.Join(", ", missing.Select(n => n.ToString()).ToArray())})" : "") +
                (over > 0 ? $" {over} too many told to go" : "") + (astray.Count > 0 ? $" {astray.Count} moved into place" : ""));
        }
    }
}

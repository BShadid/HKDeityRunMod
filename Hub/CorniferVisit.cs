using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using ItemChanger;
using UnityEngine;

namespace BorrowedLight.Hub
{
    /// <summary>
    /// Cornifer on the way down (0.9.217). Every other descent, from the first (GS.CorniferEvery), he
    /// sits humming in one room of the main path, the way a lost figure stands (LostNpcs places him).
    /// Talking to him puts one of his letters at the Knight's feet, priced (Yes/No), each letter in a
    /// run dearer than the last (GS.LetterPrices). Iselda reads it between descents: the next guardian,
    /// and a level more on Cornifer's map, which is kept for every descent after.
    ///
    /// The base game's own Cornifers keep to themselves: in a descent, any that a room holds is switched
    /// off, so he's met only where the descent puts him.
    /// </summary>
    internal static class CorniferVisit
    {
        public const string Id = "Cornifer";
        public static readonly Npc Figure = new Npc { Id = Id, Name = "Cornifer", Scene = "Fungus2_18", Paths = new[] { "_NPCs/Cornifer" } };
        public static GameObject Template;

        public static List<(string, string)> PreloadNames() => new List<(string, string)> { ("Fungus2_18", "_NPCs/Cornifer") };

        public static void Save(Dictionary<string, Dictionary<string, GameObject>> preloaded)
        {
            if (preloaded.TryGetValue("Fungus2_18", out var room) && room.TryGetValue("_NPCs/Cornifer", out GameObject go) && go != null)
            {
                Template = go;
                var clips = go.GetComponent<tk2dSpriteAnimator>()?.Library?.clips?.Where(c => c != null).Select(c => c.name).ToArray() ?? new string[0];
                BorrowedLightMod.Instance.Log($"Cornifer preloaded from Fungus2_18 (clips: {string.Join(", ", clips)})");
            }
            else BorrowedLightMod.Instance.LogWarn("Cornifer couldn't be preloaded; he won't be met on the way down");
        }

        /// <summary>The price of the next letter bought in this run.</summary>
        public static int Price()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            int[] prices = BorrowedLightMod.GS.LetterPrices;
            if (prices == null || prices.Length == 0) return Letters.Price;
            int n = ls == null ? 0 : ls.MapTier + ls.UnreadLetters;
            return prices[Mathf.Min(n, prices.Length - 1)];
        }

        private static string SceneOf(string named) => named.Substring(0, named.IndexOf('['));
        private static string GateOf(string named) { int i = named.IndexOf('['); return named.Substring(i + 1, named.Length - i - 2); }

        /// <summary>When a loop starts: is Cornifer met in it, and in which room.</summary>
        public static void Schedule(int loop, LoopLayout layout, int runSeed)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            int every = Mathf.Max(1, BorrowedLightMod.GS.CorniferEvery);
            if (Template == null || (loop - 1) % every != 0) { ls.CorniferByLoop.Remove(loop); return; }

            string lostScene = ls.RescueByLoop.TryGetValue(loop, out RescueSpot lost) ? lost.Scene : null;
            var candidates = new List<int>();
            for (int i = 1; i < layout.MainPath.Count; i++)
            {
                string entry = layout.MainPath[i].Entry;
                string g = GateOf(entry);
                if (SceneOf(entry) == layout.GuardianScene || SceneOf(entry) == lostScene || SceneOf(entry) == LoopPlans.DreamThreshold) continue;
                if (!(g.StartsWith("left") || g.StartsWith("right"))) continue;
                candidates.Add(i);
            }
            if (candidates.Count == 0)
            {
                ls.CorniferByLoop.Remove(loop);
                BorrowedLightMod.Instance.LogWarn($"  No room for Cornifer in loop {loop}");
                return;
            }
            var rng = new System.Random(unchecked(runSeed * 151 + loop * 1013));
            int chosen = candidates[rng.Next(candidates.Count)];
            string at = layout.MainPath[chosen].Entry;
            ls.CorniferByLoop[loop] = new RescueSpot { Id = Id, Scene = SceneOf(at), Gate = GateOf(at) };
            BorrowedLightMod.Instance.Log($"  Cornifer is in room {chosen + 1}, {at}; his next letter costs {Price()} Geo");
        }

        public static void OnRoomEntered(string scene)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            if (ls == null || !ls.IsBorrowedLight) return;
            // 0.9.221: away on the challenge courses too (Mines_30's sold the base game's Crystal Peak map).
            if (!ls.LoopActive && !Challenges.ChallengeRun.Active) return;
            GameManager.instance.StartCoroutine(HideOwnCornifer(scene));
            if (!ls.LoopActive) return;
            if (ls.CorniferByLoop.TryGetValue(ls.LoopsCompleted + 1, out RescueSpot spot) && spot.Scene == scene)
                GameManager.instance.StartCoroutine(LostNpcs.SpawnSoon(spot));
        }

        /// <summary>The base game's Cornifer in this room, if any, is away: he's met where the descent puts him.</summary>
        private static IEnumerator HideOwnCornifer(string scene)
        {
            yield return null;
            foreach (PlayMakerFSM f in Object.FindObjectsOfType<PlayMakerFSM>())
            {
                GameObject g = f.gameObject;
                // 0.9.222: any of his (Deepnest's is named otherwise), never the descent's own.
                if (g.scene.name != scene || !g.name.StartsWith("Cornifer") || g.name.Contains("BorrowedLight") || !g.activeSelf) continue;
                g.SetActive(false);
                BorrowedLightMod.Instance.Log($"Cornifer: the base game's Cornifer in {scene} is away");
            }
        }

        private static string PlacementName(int loop, string scene) => $"BorrowedLight_Gift_Cornifer_L{loop}_{scene}";

        public static void MakeTalkable(GameObject fig, RescueSpot spot)
        {
            int loop = BorrowedLightMod.LS.LoopsCompleted + 1;
            bool dropped = false;
            Talk.Make(fig, "Cornifer", () =>
            {
                LocalSettings ls = BorrowedLightMod.LS;
                if (ls.LettersThisLoop.Contains(PlacementName(loop, spot.Scene)))
                    return "Hm hm hmm... Oh, you again! I've nothing more for you this trip.<br>Give my love to Iselda, won't you?";
                if (dropped)
                    return "The letter's just there, little one. For Iselda, mind. Nobody else could read it.";
                return "Hm hm hmm... Oh! Hello there. I'm mapping these tunnels, you see, all the way to the bottom.<page>" +
                       $"Would you take a letter up to my wife, Iselda, in Dirtmouth? It's {Price()} Geo for the paper and the ink, I'm afraid.<br>" +
                       "She'll read it to you. The map in it is yours to keep, and it gets better with every letter.";
            }, () =>
            {
                LocalSettings ls = BorrowedLightMod.LS;
                if (dropped || ls.LettersThisLoop.Contains(PlacementName(loop, spot.Scene))) return;
                dropped = true;
                Run.Wanderers.Drop($"Cornifer_L{loop}", spot.Scene, LetterItem.Make(), Cost.NewGeoCost(Price()), awayFrom: fig);
            }, once: false, replace: true);
        }
    }
}

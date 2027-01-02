using System;
using System.Collections;
using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// 0.10.7 (user): a dream won from a descent ends with the Knight waking on Dirtmouth's bench, as from any
    /// dream (before, standing outside Grimm's tent). It's the game's own waking, the one a loaded save uses: the
    /// bench clears the white, and the Knight stirs and sits up.
    ///
    /// The bench is where they stay until the descent's report has been read: its machine's ways out of "Resting"
    /// are taken away meanwhile, or the button that closes the report would also stand them up. The game's waking
    /// empties the soul, as after a death; what they had is given back.
    /// </summary>
    internal static class BenchWaking
    {
        private const string Bench = "RestBench";
        private static bool held;
        private static int soul;

        /// <summary>On the way to the bench, not settled on it yet.</summary>
        public static bool Waking { get; private set; }
        /// <summary>Settled on the bench, and kept there for the report.</summary>
        public static bool Seated => held && !Waking;
        /// <summary>The bench has the Knight: nothing else is to hand control back.</summary>
        public static bool Active => Waking || held;

        public static void Hook()
        {
            // The charm screen opens at a bench whatever else is going on: not over the report.
            On.HeroController.CanOpenInventory += (orig, self) => !Active && !Challenges.HighTable.Waking && orig(self);
        }

        public static void Reset()
        {
            Waking = false;
            held = false;
        }

        /// <summary>From the arena, behind the white: home, to the bench.</summary>
        /// <param name="report">A descent's report follows, and the bench keeps the Knight for it. (0.11.31: none after the Excess's dinner.)</param>
        public static void Go(bool report = true)
        {
            PlayerData pd = PlayerData.instance;
            soul = pd.MPCharge + pd.MPReserve;
            Waking = true;
            BorrowedLightMod.RespawnAtHomeBench();
            GameManager.instance.ReadyForRespawn(false);
            GameManager.instance.StartCoroutine(Arrive(report));
        }

        private static bool Home => GameManager.instance != null && GameManager.instance.sceneName == LoopChain.HubScene;

        private static IEnumerator Arrive(bool report)
        {
            PlayMakerFSM bench = null;
            FsmState resting = null;
            FsmTransition[] waysUp = null;
            try
            {
                float waited = 0f;
                while (waited < 15f)
                {
                    yield return null;
                    waited += Time.unscaledDeltaTime;
                    if (!Home) continue;
                    if (bench == null)
                    {
                        GameObject found = GameObject.Find(Bench);
                        bench = found != null ? found.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Bench Control") : null;
                        resting = bench?.FsmStates.FirstOrDefault(s => s.Name == "Resting");
                        if (resting == null) continue;
                        waysUp = resting.Transitions;
                        resting.Transitions = new FsmTransition[0];
                        held = true;
                    }
                    if (bench.ActiveStateName == "Resting" && PlayerData.instance.atBench) break;
                }
                bool settled = bench != null && bench.ActiveStateName == "Resting";
                HeroController hero = HeroController.instance;
                if (!settled || hero == null)
                {
                    BorrowedLightMod.Instance.LogWarn($"Waking: the Knight didn't settle on Dirtmouth's bench within {waited:0} s (in {GameManager.instance?.sceneName}, the bench in " +
                        $"{(bench != null ? bench.ActiveStateName : "no state: not found")}, at a bench {PlayerData.instance?.atBench}); left as they are");
                    yield break;
                }
                int now = PlayerData.instance.MPCharge + PlayerData.instance.MPReserve;
                if (soul > now) hero.AddMPCharge(soul - now);
                hero.SetHazardRespawn(hero.transform.position, hero.cState.facingRight);
                Waking = false;
                BorrowedLightMod.Instance.Log($"Waking: the Knight woke on Dirtmouth's bench {waited:0.0} s after the dream (soul back to {PlayerData.instance.MPCharge + PlayerData.instance.MPReserve})");

                if (!report) yield break;
                // Kept there until the report has come and gone. If none comes, not for long.
                for (float t = 0f; t < BorrowedLightMod.GS.BenchReportDelay + 5f && Home && !LoopReportScreen.Showing; t += Time.deltaTime) yield return null;
                while (Home && LoopReportScreen.Showing) yield return null;
            }
            finally
            {
                if (resting != null && waysUp != null) resting.Transitions = waysUp;
                Waking = false;
                held = false;
            }
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using BorrowedLight.Logic;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// What each room of a descent cost (0.9.293): masks lost, blows, how often the Knight was left on
    /// their last mask, the time spent and the room's size. Written to the log as a table when the
    /// descent ends or the Knight falls, and added up across runs in the global settings (RoomHistory),
    /// so the Director's heat can be corrected from what really happened. Time is only recorded for
    /// that: the Director never holds slowness against anyone.
    /// </summary>
    internal static class RoomLog
    {
        private static string scene;    // the descent's room the Knight is in, or null
        private static float since;     // when they came in
        private static float lastParry = -1f;
        private static bool resting;    // at a bench
        private static float dry;       // since soul was last gained

        private static LocalSettings LS => BorrowedLightMod.LS;

        public static void OnLoopStart()
        {
            LS.RoomTallies.Clear();
            scene = null;
            dry = 0f;
            // The bank's whole gain, the way home and its bench included, is only known now.
            if (Deity == "Shell" && LS.Watch != null && LS.Watch.BankAtDrop >= 0)
                BorrowedLightMod.Instance.Log($"Watch, Shell: from the last drop to this one the Bloodbank went {LS.Watch.BankAtDrop} -> {LS.ShellBankedBlue} " +
                    $"({LS.Watch.Banked} put in); Dues would have taken 1");
            LS.Watch = new DescentWatch { BankAtDrop = LS.ShellBankedBlue };
        }

        private static string Deity => LS?.Deity ?? "Alone";

        /// <summary>A room entered while a descent is on; a room outside it (a Pocket Bench trip) only stops the clock.</summary>
        public static void Enter(string name)
        {
            Close();
            if (LS == null || !LS.LoopActive || !LoopChain.IsChainScene(name)) return;
            scene = name;
            since = Time.time;
            RoomTally t = Tally(name);
            t.Visits++;
            if (t.Visits > 1) t.Returns++;
            int killed = t.KilledSince;
            t.KilledSince = 0;
            GameManager.instance.StartCoroutine(Measure(name, killed));
        }

        /// <summary>A blow landed, before the Knight's health changes.</summary>
        public static void Hurt(int damage)
        {
            string here = GameManager.instance != null ? GameManager.instance.sceneName : null;
            if (LS == null || here == null || !LoopChain.IsChainScene(here)) return;
            RoomTally t = Tally(here);
            t.Hits++;
            t.Masks += damage;
            PlayerData pd = PlayerData.instance;
            if (pd != null && pd.GetInt("health") + pd.GetInt("healthBlue") - damage <= 1) t.Close++;
            // What the Excess's rule adds to each hit (built in 0.11.29): +1 damage for every 3 notches over, rounded up.
            int over = pd != null ? pd.charmSlotsFilled - pd.charmSlots : 0;
            if (over > 0 && LS.Watch != null) LS.Watch.ExtraMasks += (over + 2) / 3;
        }

        public static void Killed()
        {
            if (scene == null || LS == null) return;
            RoomTally t = Tally(scene);
            t.Kills++;
            t.KilledSince++;
        }

        /// <summary>One of the Brood's young starved.</summary>
        public static void ChildStarved()
        {
            Blessings.WakePrompt.ChildStarved();
            if (scene == null || LS == null) return;
            Tally(scene).Starved++;
            BorrowedLightMod.Instance.Log($"Watch, Brood: one starved in {scene} ({RoomFoes.Note(scene, RoomFoes.Infected).Trim()} {Tally(scene).Kills} killed there)");
        }

        public static void SoulGained()
        {
            DescentWatch w = LS?.Watch;
            if (scene == null || w == null) return;
            w.SoulGains++;
            EndGap(w);
        }

        private static void EndGap(DescentWatch w)
        {
            w.LongestDry = Mathf.Max(w.LongestDry, dry);
            if (dry > BorrowedLightMod.GS.WatchFadeDelay) w.DryGaps++;
            dry = 0f;
        }

        /// <summary>
        /// Every frame of a descent, from the drop until the guardian falls: not while paused (no time
        /// passes), at a bench or, for soul, while focusing, as the tithes it watches for would be.
        /// </summary>
        public static void Tick(float dt)
        {
            DescentWatch w = LS?.Watch;
            PlayerData pd = PlayerData.instance;
            HeroController hero = HeroController.instance;
            if (scene == null || w == null || pd == null || hero == null || dt <= 0f || !LS.LoopActive || LS.GuardianDefeated) return;
            if (!LS.RoomTallies.TryGetValue(scene, out RoomTally t)) return;
            if (pd.atBench && !resting) t.Rests++;
            resting = pd.atBench;
            if (resting) return;

            w.Watched += dt;
            if (!hero.cState.focusing)
            {
                float delay = BorrowedLightMod.GS.WatchFadeDelay;
                float past = Mathf.Max(0f, dry + dt - delay) - Mathf.Max(0f, dry - delay);
                dry += dt;
                w.DryPast += past;
                t.DrySeconds += past;
            }
            if (pd.MPCharge <= 0) w.EmptySoul += dt;

            int over = pd.charmSlotsFilled - pd.charmSlots;
            w.MostOver = Math.Max(w.MostOver, over);
            if (over > 0) { w.Over += dt; w.OverNotches += over * dt; }
            else if (over < 0) w.Bare += dt;

            if (Blessings.DevouringSwarm.Active && Blessings.DevouringSwarm.AnyStarved()) t.StarvedSeconds += dt;
        }

        /// <summary>A parry landed (one clash can report more than once).</summary>
        public static void Parried()
        {
            if (scene == null || LS == null || Time.time - lastParry < 0.25f) return;
            lastParry = Time.time;
            RoomTally t = Tally(scene);
            t.Parries++;
            if (t.Width > 0 && t.Parryable == 0)
                BorrowedLightMod.Instance.Log($"Room log: a parry in {scene}, where no foe was counted as parryable");
        }

        /// <summary>The descent is over, one way or the other: the table, and the record across runs.</summary>
        public static void Finish(string how)
        {
            Close();
            if (LS == null || LS.RoomTallies.Count == 0) return;
            try
            {
                Log(how);
                AddToHistory();
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Room log: {e.Message}"); }
            LS.RoomTallies.Clear();   // counted once
        }

        private static void Close()
        {
            if (scene != null && LS != null && LS.RoomTallies.TryGetValue(scene, out RoomTally t))
                t.Seconds += Mathf.Max(0f, Time.time - since);
            scene = null;
        }

        private static RoomTally Tally(string name)
        {
            if (!LS.RoomTallies.TryGetValue(name, out RoomTally t)) LS.RoomTallies[name] = t = new RoomTally();
            return t;
        }

        /// <summary>
        /// The room's size, once the game has worked it out, and the foes there. Come back to with no rest since (a rest
        /// brings back others), the foes beyond those left alive have respawned just by the room loading again:
        /// logged, and kept in RoomHistory for the Director. 0.10.2: counted from the last visit's own foes and kills;
        /// until then from the whole descent's kills, which ran ahead after a second return.
        /// </summary>
        private static IEnumerator Measure(string name, int killed)
        {
            yield return new WaitForSeconds(1f);
            GameManager gm = GameManager.instance;
            if (gm == null || gm.sceneName != name || LS == null || !LS.RoomTallies.TryGetValue(name, out RoomTally t)) yield break;
            t.Width = Mathf.RoundToInt(gm.sceneWidth);
            t.Height = Mathf.RoundToInt(gm.sceneHeight);
            int before = t.Here, rests = LS.RoomTallies.Values.Sum(r => r.Rests);
            bool rested = rests != t.RestsThen;
            t.Here = RoomFoes.CountNow(name) + t.KilledSince;   // with any killed in this first second
            t.RestsThen = rests;
            if (t.Visits > 1)
            {
                if (killed <= 0 || before < 0 || rested) yield break;
                int back = Math.Max(0, Math.Min(killed, t.Here - Math.Max(0, before - killed)));
                if (back > t.Refilled || t.RefilledOf == 0) { t.Refilled = back; t.RefilledOf = killed; }
                BorrowedLightMod.Instance.Log($"Room log: back in {name} without a rest: {back} of the {killed} foe(s) killed on the last visit are back");
                yield break;
            }
            try { t.Parryable = Math.Max(t.Parryable, RoomFoes.ParryableNow(name)); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Room log: couldn't count {name}'s parryable foes: {e.Message}"); }
        }

        /// <summary>A room's heat as the Director reads it now.</summary>
        public static int HeatOf(string name, bool infected, LogicData data) =>
            Director.Heat(RoomFoes.Count(name, infected), data.MapAreaOfScene.TryGetValue(name, out string area) ? area : null);

        private static void Log(string how)
        {
            LogicData data = RandoDataLoader.Load();
            bool infected = RoomFoes.Infected;
            LoopLayout layout = LS.Layout;
            // In the order they're met: the main path, then what hangs off it.
            var order = new List<string>();
            if (layout != null)
            {
                order.AddRange(Director.MainRooms(layout, LoopChain.StartScene));
                order.Add(layout.GuardianScene);
                order.AddRange(Director.RoomsOf(layout, LoopChain.StartScene));
            }
            order.AddRange(LS.RoomTallies.Keys);
            BorrowedLightMod.Instance.Log($"Rooms of the descent ({how}): heat, foes, size, visits, time, masks lost");
            foreach (string room in order.Where(r => r != null).Distinct())
            {
                LS.RoomTallies.TryGetValue(room, out RoomTally t);
                string what = room == layout?.GuardianScene ? "guardian" : $"heat {HeatOf(room, infected, data)}";
                int? foes = RoomFoes.Count(room, infected);
                BorrowedLightMod.Instance.Log($"  {room}: {what}, {(foes == null ? "?" : foes.ToString())} foes, " +
                    (t == null ? "not entered" :
                    $"{(t.Width > 0 ? $"{t.Width}x{t.Height}" : "size unknown")}, {t.Visits} visit(s), {Mathf.RoundToInt(t.Seconds)}s, " +
                    $"{t.Masks} mask(s) in {t.Hits} blow(s)" + (t.Close > 0 ? $", {t.Close} time(s) on the last mask" : "")) +
                    Watching(room, t, data));
            }
            if (layout != null) LogWatched(layout, data);
            LogDeity();
        }

        /// <summary>The descent's deity watch: every line for every deity, as each is a baseline for the others.</summary>
        private static void LogDeity()
        {
            DescentWatch w = LS.Watch;
            if (w == null) return;
            int S(float x) => Mathf.RoundToInt(x);
            string Share(float x) => w.Watched > 0f ? $"{S(100f * x / w.Watched)}%" : "?";
            EndGap(w);
            int hits = LS.RoomTallies.Values.Sum(t => t.Hits);
            float delay = BorrowedLightMod.GS.WatchFadeDelay;
            BorrowedLightMod.Instance.Log($"  Watch ({Deity}, {S(w.Watched)}s): soul gained {w.SoulGains} time(s), longest without {S(w.LongestDry)}s; " +
                $"{w.DryGaps} gap(s) over {delay:0.#}s, {S(w.DryPast)}s past it (Fade would drain about {S(w.DryPast / 2f)} soul); no soul at all for {S(w.EmptySoul)}s");
            BorrowedLightMod.Instance.Log($"  Watch, notches: over the limit {Share(w.Over)} of the time, {(w.Over > 0f ? (w.OverNotches / w.Over).ToString("0.0") : "0")} over on average, " +
                $"{Math.Max(0, w.MostOver)} at most; some empty {Share(w.Bare)}; {hits} blow(s) taken, so {hits / 2} charm(s) broken at 2 a charm; " +
                $"{w.ExtraMasks} more mask(s) lost at +1 per 3 over; Clean Plate {(w.Watched > 0f && w.Over >= w.Watched - 1f ? "yes" : "no")}");
            if (Deity == "Shell")
                BorrowedLightMod.Instance.Log($"  Watch, Shell: Bloodbank {w.BankAtDrop} -> {LS.ShellBankedBlue} so far, {w.Banked} put in (the way home may add more; see the next drop)");
            if (Blessings.DevouringSwarm.Active)
                BorrowedLightMod.Instance.Log($"  Watch, Brood: {LS.RoomTallies.Values.Sum(t => t.Starved)} starved, {S(LS.RoomTallies.Values.Sum(t => t.StarvedSeconds))}s with at least one starved, " +
                    $"in {string.Join(", ", LS.RoomTallies.Where(kv => kv.Value.Starved > 0).Select(kv => kv.Key).DefaultIfEmpty("no room").ToArray())}");
        }

        // ---- Watched, but in no rule yet (the user, Dec 23) ----

        /// <summary>Parryable foes, lifeblood cocoons, soul totems and rancid eggs in a room, where it has any.</summary>
        private static string Watching(string room, RoomTally t, LogicData data)
        {
            var parts = new List<string>();
            void Add(int n, string what) { if (n > 0) parts.Add($"{n} {what}"); }
            if (t != null) { Add(t.Parryable, "parryable foe(s)"); Add(t.Parries, "parried"); }
            if (t != null)
            {
                if (t.RefilledOf > 0) parts.Add($"{t.Refilled} of {t.RefilledOf} killed foe(s) back on returning");
                Add(t.Rests, "rest(s)");
                Add(t.Starved, "starved");
                if (t.StarvedSeconds >= 1f) parts.Add($"{Mathf.RoundToInt(t.StarvedSeconds)}s with a child starved");
                if (t.DrySeconds >= 1f && Deity == "Sage") parts.Add($"{Mathf.RoundToInt(t.DrySeconds)}s Fade would run");
            }
            Add(data.WatchedIn("Cocoon", room), "cocoon(s)");
            Add(data.WatchedIn("Soul", room), "soul totem(s)");
            Add(data.WatchedIn("Egg", room), "rancid egg(s)");
            return parts.Count == 0 ? "" : " | " + string.Join(", ", parts.ToArray());
        }

        /// <summary>The descent's totals, and how far back each locked branch lies from the ability that opens it.</summary>
        private static void LogWatched(LoopLayout layout, LogicData data)
        {
            List<string> main = Director.MainRooms(layout, LoopChain.StartScene);
            List<string> side = Director.RoomsOf(layout, LoopChain.StartScene).Where(r => !main.Contains(r)).ToList();
            string Count(string pool) => $"{main.Sum(r => data.WatchedIn(pool, r))} on the main path, {side.Sum(r => data.WatchedIn(pool, r))} off it";
            BorrowedLightMod.Instance.Log($"  Watched: cocoons {Count("Cocoon")}; soul totems {Count("Soul")}; rancid eggs {Count("Egg")}; " +
                $"parryable foes seen {LS.RoomTallies.Values.Sum(t => t.Parryable)}, parries {LS.RoomTallies.Values.Sum(t => t.Parries)}");
            // 0.9.293: were the bench and the shrine there, and used?
            List<int> benches = layout.BenchRooms ?? new List<int>();
            string sat = string.Join(", ", LS.RoomTallies.Where(kv => kv.Value.Rests > 0).Select(kv => $"{kv.Key} x{kv.Value.Rests}").ToArray());
            bool? opened = layout.ShrineLocation == null ? (bool?)null : LoopPlacements.Opened(layout.ShrineLocation);
            BorrowedLightMod.Instance.Log("  Rest and shrine: " +
                (benches.Count == 0 ? "no bench on the main path" : "bench in " + string.Join(", ", benches.Where(b => b <= main.Count).Select(b => $"room {b} ({main[b - 1]})").ToArray())) +
                $"; rested {(sat.Length > 0 ? "at " + sat : "nowhere")}; " +
                (layout.ShrineLocation == null ? "no charm shrine" : $"charm shrine in room {layout.ShrineRoom} at {layout.ShrineLocation}{(layout.ShrineOnRock ? " (a geo rock's place)" : "")}, " +
                    (opened == null ? "not found" : opened.Value ? "opened" : "left behind")));
            foreach (Branch b in layout.Branches ?? new List<Branch>())
            {
                if (b.Open || layout.AbilityRoom <= 0) continue;
                // The rooms walked back through, from the ability's to the one with the locked door.
                int tiles = 0; bool all = true;
                for (int i = b.FromRoom; i <= layout.AbilityRoom && i <= main.Count; i++)
                {
                    if (LS.RoomTallies.TryGetValue(main[i - 1], out RoomTally t) && t.Width > 0) tiles += Math.Max(t.Width, t.Height);
                    else all = false;
                }
                BorrowedLightMod.Instance.Log($"  Backtrack: {layout.AbilityItem} in room {layout.AbilityRoom}, its locked branch off room {b.FromRoom}: " +
                    $"{layout.AbilityRoom - b.FromRoom} room(s) back, about {tiles} tiles across those rooms{(all ? "" : " (some not measured)")}");
            }
        }

        private static void AddToHistory()
        {
            GlobalSettings gs = BorrowedLightMod.GS;
            if (gs.RoomHistory == null) gs.RoomHistory = new Dictionary<string, RoomTally>();
            foreach (var kv in LS.RoomTallies)
            {
                string key = RoomFoes.Key(kv.Key, RoomFoes.Infected);
                if (!gs.RoomHistory.TryGetValue(key, out RoomTally sum)) gs.RoomHistory[key] = sum = new RoomTally();
                sum.Descents++;
                sum.Visits += kv.Value.Visits;
                sum.Hits += kv.Value.Hits;
                sum.Masks += kv.Value.Masks;
                sum.Close += kv.Value.Close;
                sum.Parries += kv.Value.Parries;
                sum.Kills += kv.Value.Kills;
                sum.Rests += kv.Value.Rests;
                sum.Returns += kv.Value.Returns;
                if (kv.Value.RefilledOf > 0 && (kv.Value.Refilled > sum.Refilled || sum.RefilledOf == 0)) { sum.Refilled = kv.Value.Refilled; sum.RefilledOf = kv.Value.RefilledOf; }
                sum.Starved += kv.Value.Starved;
                sum.StarvedSeconds += kv.Value.StarvedSeconds;
                sum.DrySeconds += kv.Value.DrySeconds;
                sum.Parryable = Math.Max(sum.Parryable, kv.Value.Parryable);
                sum.Seconds += kv.Value.Seconds;
                if (kv.Value.Width > 0) { sum.Width = kv.Value.Width; sum.Height = kv.Value.Height; }
            }
        }
    }

    /// <summary>Runs the room log's clock.</summary>
    internal sealed class RoomLogTicker : MonoBehaviour
    {
        private void Update() => RoomLog.Tick(Time.deltaTime);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using BorrowedLight.Generation;
using ItemChanger;
using ItemChanger.Internal;

namespace BorrowedLight.Run
{
    /// <summary>
    /// Measures each loop for the report shown back in Dirtmouth (UI/LoopReportScreen.cs), and names
    /// the loop in the area title when dropping down the well.
    ///
    /// The grade (out of 100):
    ///   Exploration  20  rooms of the loop entered (main path and branches)
    ///   Secrets      20  locked branches cleared (full marks if the loop had none)
    ///   Grubs        15  grubs freed of those in the loop's rooms (full marks if none)
    ///   Rescue       10  the loop's lost NPC rescued (full marks if nobody was lost)
    ///   Damage       25  less 5 per mask lost
    ///   Pace         10  at or under par (40 s per main-path room), down to 0 at twice par
    /// S 95+, A 85+, B 70+, C 55+, D below. It's for show for now; nothing in the run reads it yet.
    /// </summary>
    internal static class LoopStats
    {
        public const int ParSecondsPerRoom = 40;

        public static void Hook()
        {
            On.HeroController.AddGeo += (orig, self, amount) =>
            {
                if (Active) BorrowedLightMod.LS.LoopGeoCollected += Math.Max(0, amount);
                orig(self, amount);
            };
            Modding.ModHooks.TakeHealthHook += damage =>
            {
                if (Active && damage > 0)
                {
                    BorrowedLightMod.LS.LoopHits++;
                    BorrowedLightMod.LS.LoopMasksLost += damage;
                    RoomLog.Hurt(damage);
                    Blessings.BladeFeats.OnHurtInDescent();
                }
                return damage;
            };
            On.HeroController.NailParry += (orig, self) =>
            {
                orig(self);
                if (Active) RoomLog.Parried();
            };
            // 0.9.293: the deity watch. Soul from the nail comes by the first, from anything else by the second.
            Modding.ModHooks.SoulGainHook += amount =>
            {
                if (Active && amount > 0) RoomLog.SoulGained();
                return amount;
            };
            On.HeroController.AddMPCharge += (orig, self, amount) =>
            {
                orig(self, amount);
                if (Active && amount > 0) RoomLog.SoulGained();
            };
            On.HealthManager.Die += (orig, self, dir, type, ignoreEvasion) =>
            {
                orig(self, dir, type, ignoreEvasion);
                if (Active) RoomLog.Killed();
            };
            var ticker = new UnityEngine.GameObject("BorrowedLight Room Log");
            UnityEngine.Object.DontDestroyOnLoad(ticker);
            ticker.AddComponent<RoomLogTicker>();
            Modding.ModHooks.LanguageGetHook += LoopTitle;
            Modding.ModHooks.SetPlayerIntHook += (name, value) =>
            {
                // Which room each grub was freed in, so a room met again in a later loop doesn't
                // count its freed grubs as waiting (0.6.9 graded loop 7 "0 of 2" for two grubs freed
                // in earlier loops).
                LocalSettings ls = BorrowedLightMod.LS;
                if (name == nameof(PlayerData.grubsCollected) && ls != null && ls.IsBorrowedLight && PlayerData.instance != null)
                {
                    int freed = value - PlayerData.instance.GetInt(name);
                    string scene = GameManager.instance?.sceneName;
                    if (freed > 0 && !string.IsNullOrEmpty(scene))
                    {
                        ls.GrubsFreedByScene.TryGetValue(scene, out int before);
                        ls.GrubsFreedByScene[scene] = before + freed;
                    }
                }
                return value;
            };
        }

        /// <summary>
        /// Grubs already freed in a room: as counted when freed, or (for grubs freed before 0.6.10
        /// counted them) the room's saved grub jars that are broken.
        /// </summary>
        private static int FreedIn(string scene)
        {
            BorrowedLightMod.LS.GrubsFreedByScene.TryGetValue(scene, out int counted);
            int saved = 0;
            try
            {
                saved = SceneData.instance.persistentBoolItems
                    .Count(d => d.sceneName == scene && d.activated && d.id != null && d.id.StartsWith("Grub"));
            }
            catch { /* no scene data yet */ }
            return Math.Max(counted, saved);
        }

        private static bool Active => BorrowedLightMod.LS != null && BorrowedLightMod.LS.IsBorrowedLight && BorrowedLightMod.LS.LoopActive;

        public static void OnLoopStart()
        {
            LocalSettings ls = BorrowedLightMod.LS;
            ls.LoopGeoCollected = 0;
            ls.LoopHits = 0;
            ls.LoopMasksLost = 0;
            ls.LoopStartGrubs = PlayerData.instance.GetInt(nameof(PlayerData.grubsCollected));
            ls.LoopGrubsWaiting = -1;   // counted just after, with the layout (CountWaitingGrubs)
            ls.LoopRoomsSeen.Clear();
            RoomLog.OnLoopStart();
        }

        public static void OnRoomEntered(string scene)
        {
            if (Active && LoopChain.IsChainScene(scene)) BorrowedLightMod.LS.LoopRoomsSeen.Add(scene);
            RoomLog.Enter(scene);
        }

        /// <summary>
        /// Dropping down the well: the area title that would say "Forgotten Crossroads" names the loop
        /// instead. Only in the loop's first room; everywhere else keeps its own name.
        /// </summary>
        private static string LoopTitle(string key, string sheet, string orig)
        {
            if (sheet != "Titles" || !Active || GameManager.instance == null) return orig;
            if (GameManager.instance.sceneName != LoopChain.StartScene) return orig;
            if (!key.StartsWith("CROSSROADS")) return orig;
            int loop = BorrowedLightMod.LS.LoopsCompleted + 1;
            if (key.EndsWith("_MAIN")) return $"Descent {loop} of {Generation.LoopPlans.RunLoops}";
            if (key.EndsWith("_SUPER") || key.EndsWith("_SUB")) return "";
            return orig;
        }

        private static string SceneOf(string named) => named.Substring(0, named.IndexOf('['));

        private static IEnumerable<string> RoomsOf(LoopLayout layout) =>
            layout.MainPath.Concat(layout.Branches.SelectMany(b => b.Links)).Concat(layout.SideRooms ?? new List<ChainLink>())
                .Select(l => SceneOf(l.Entry)).Distinct();

        /// <summary>Grub jars in the loop's rooms, from ItemChanger's locations (the room logic doesn't list them).</summary>
        public static (int main, int branches) GrubsIn(LoopLayout layout, bool onlyWaiting = false)
        {
            var grubScenes = Finder.GetFullLocationList()
                .Where(kv => kv.Key.StartsWith("Grub-") && kv.Value.sceneName != null)
                .GroupBy(kv => kv.Value.sceneName)
                .ToDictionary(g => g.Key, g => g.Count());
            int InRoom(string scene) =>
                !grubScenes.TryGetValue(scene, out int n) ? 0 : onlyWaiting ? Math.Max(0, n - FreedIn(scene)) : n;
            int Count(IEnumerable<ChainLink> links) => links.Select(l => SceneOf(l.Entry)).Distinct().Sum(InRoom);
            return (Count(layout.MainPath), Count(layout.Branches.SelectMany(b => b.Links)));
        }

        /// <summary>At the start of a loop: the grubs still waiting in its rooms, kept for the report.</summary>
        public static (int main, int branches) CountWaitingGrubs(LoopLayout layout)
        {
            var (main, branches) = GrubsIn(layout, onlyWaiting: true);
            BorrowedLightMod.LS.LoopGrubsWaiting = main + branches;
            return (main, branches);
        }

        /// <summary>The loop just cleared, measured and graded. Saved with the run.</summary>
        public static LoopReport Report(int loop, LoopLayout layout, int seconds)
        {
            LocalSettings ls = BorrowedLightMod.LS;
            var r = new LoopReport { Loop = loop, Seconds = seconds, Geo = ls.LoopGeoCollected, Hits = ls.LoopHits, MasksLost = ls.LoopMasksLost };

            if (layout != null)
            {
                var placements = Ref.Settings.GetPlacements().ToDictionary(p => p.Name, p => p);
                r.SecretTotal = layout.Branches.Count;
                r.Secrets = layout.Branches.Count(b => b.RewardLocation != null
                    && placements.TryGetValue(b.RewardLocation, out AbstractPlacement p) && p.Items.All(i => i.IsObtained()));

                // Grubs freed in earlier loops don't count: the total is what was waiting at the start.
                if (ls.LoopGrubsWaiting >= 0) r.GrubTotal = ls.LoopGrubsWaiting;
                else { var (main, branches) = GrubsIn(layout); r.GrubTotal = main + branches; }
                r.Grubs = Math.Min(r.GrubTotal, Math.Max(0, PlayerData.instance.GetInt(nameof(PlayerData.grubsCollected)) - ls.LoopStartGrubs));

                var rooms = new HashSet<string>(RoomsOf(layout));
                r.RoomTotal = rooms.Count;
                r.Rooms = ls.LoopRoomsSeen.Count(rooms.Contains);
            }

            if (ls.RescueByLoop.TryGetValue(loop, out RescueSpot lost))
            {
                r.Lost = Hub.NpcRoster.Get(lost.Id)?.Name ?? lost.Id;
                r.Rescued = ls.Rescued.Contains(lost.Id);
            }

            r.Score = Score(r, layout?.MainPath.Count ?? 0);
            r.Grade = r.Score >= 95 ? "S" : r.Score >= 85 ? "A" : r.Score >= 70 ? "B" : r.Score >= 55 ? "C" : "D";
            return r;
        }

        private static int Score(LoopReport r, int mainRooms)
        {
            double Part(int got, int of, double points) => of <= 0 ? points : points * Math.Min(1.0, (double)got / of);
            double score = 0;
            score += Part(r.Rooms, r.RoomTotal, 20);
            score += Part(r.Secrets, r.SecretTotal, 20);
            score += Part(r.Grubs, r.GrubTotal, 15);
            score += r.Lost == null || r.Rescued ? 10 : 0;
            score += Math.Max(0, 25 - 5 * r.MasksLost);
            if (r.Seconds < 0 || mainRooms <= 0) score += 5;   // not measured: half marks
            else
            {
                double par = ParSecondsPerRoom * mainRooms;
                double over = (r.Seconds - par) / par;   // 0 at par, 1 at twice par
                score += 10 * Math.Max(0, Math.Min(1, 1 - over));
            }
            return (int)Math.Round(score);
        }
    }
}

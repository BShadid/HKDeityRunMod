using System;
using System.Collections.Generic;
using System.Linq;

namespace BorrowedLight.Generation
{
    /// <summary>
    /// The Director (0.9.293): judges a descent's pace before the Knight drops into it. It acts only
    /// at the well drop, by choosing between layouts that all work, and never touches charms, tithes
    /// or a blessing's rules.
    ///
    /// Every room has a heat, 0 (calm) to 3 (huge and packed). A descent should land calmly, build to
    /// a peak, let go, climb again and go quiet before the guardian, with about the heat its number
    /// calls for. Rooms of the descent before are kept out where the way allows, and at most
    /// <see cref="LoopPlan.HugeLimit"/> rooms of heat 3 stand on the main path (side branches are free).
    ///
    /// Kept free of Unity and of the settings, so it can be run and measured outside the game.
    /// </summary>
    public static class Director
    {
        public const int Calm = 0, Mild = 1, Hot = 2, Huge = 3;

        /// <summary>
        /// The first tries never reuse the last descent's rooms; the next only as a last resort. Tries from
        /// LastResort on happen only when none before found a layout, and drop the Director's rules, so a
        /// descent is always found. (The generator's own rules give way from there too: BorrowedLightMod.)
        /// </summary>
        public const int AvoidHardTries = 5, SpentFrom = 6, LastResort = 12;
        private const int ShortBudget = 6000, FullBudget = 50000;

        /// <summary>
        /// A room's heat from the foes counted in it and its area, on the user's anchors (Dec 22): the
        /// Royal Waterways and Deepnest run hot, Greenpath and Crystal Peak mild. A stand-in until
        /// logged runs say better: it knows nothing of a foe's strength or the room's size.
        /// </summary>
        /// <param name="foes">Foes counted, or null for a room never counted (taken as mild).</param>
        public static int Heat(int? foes, string area)
        {
            if (foes == null) return Mild;
            int n = foes.Value;
            int heat = n <= 0 ? Calm : n <= 5 ? Mild : n <= 12 ? Hot : Huge;
            switch (area)
            {
                case "Royal Waterways":
                case "Deepnest":
                    return n >= 5 ? Math.Max(heat, Hot) : heat;
                case "Greenpath":
                case "Crystal Peak":
                    return n >= 13 ? Hot : Math.Min(heat, Mild);
                case "Fog Canyon":
                    return Math.Min(heat, Hot);   // mostly Uomas, which drift and do nothing
                default:
                    return heat;
            }
        }

        // The main path's total heat by descent: a staircase up each tier of three, with a dip as the next opens.
        private static readonly int[] Budgets = { 17, 18, 20, 19, 20, 22, 20, 22, 23, 21, 23, 25 };

        public static int Budget(int loop) => Budgets[Math.Max(0, Math.Min(Budgets.Length, loop) - 1)];

        /// <summary>The rule's strength for this try (see <see cref="AvoidHardTries"/>).</summary>
        public static void Relax(LoopPlan plan, int attempt, int hugeLimit)
        {
            plan.AvoidStrictly = attempt < AvoidHardTries;
            plan.HugeLimit = attempt < LastResort ? hugeLimit : 0;
            plan.SearchBudget = attempt < LastResort ? ShortBudget : FullBudget;
            if (attempt >= LastResort) plan.Avoid = new HashSet<string>();
        }

        /// <summary>
        /// Spots spent earlier in the run may be used again: only when several tries found no layout at
        /// all. With the cloak alone, only two spots can hold the second descent's Claw half; when the
        /// first descent had used both, no seed could work and the descent fell back to a plain chain
        /// with no ability (about one run in nine, measured Dec 23).
        /// </summary>
        public static bool ReuseSpent(int attempt, bool found) => !found && attempt >= SpentFrom;

        /// <summary>The main path's rooms in order, from the well's room to the last before the guardian.</summary>
        public static List<string> MainRooms(LoopLayout layout, string wellRoom)
        {
            var rooms = new List<string> { wellRoom };
            rooms.AddRange(layout.MainPath.Select(l => SceneOf(l.Entry)));
            rooms.RemoveAt(rooms.Count - 1);   // the guardian's
            return rooms;
        }

        /// <summary>Every room of a descent that the next should keep out: main path, branches and side rooms, less the well's and the guardian's.</summary>
        public static List<string> RoomsOf(LoopLayout layout, string wellRoom) =>
            MainRooms(layout, wellRoom)
                .Concat((layout.Branches ?? new List<Branch>()).SelectMany(b => b.Links).Select(l => SceneOf(l.Entry)))
                .Concat((layout.SideRooms ?? new List<ChainLink>()).Select(l => SceneOf(l.Entry)))
                .Where(s => s != wellRoom).Distinct().ToList();

        public static string SceneOf(string gate)
        {
            int at = gate.IndexOf('[');
            return at < 0 ? gate : gate.Substring(0, at);
        }

        /// <summary>How far a layout is from a good descent: 0 is perfect, and lower is better.</summary>
        /// <param name="last">The rooms of the descent before.</param>
        /// <param name="older">The rooms of the one before that.</param>
        /// <param name="benchWeight">What having no bench on the main path costs (0: not considered).</param>
        /// <param name="lean">Rooms with too little to eat, while the Brood's young can starve; else null.</param>
        public static double Score(LoopLayout layout, int loop, string wellRoom, Func<string, int> heat, int hugeLimit,
            ICollection<string> last, ICollection<string> older, Func<string, bool> lean, int leanLimit,
            double benchWeight, out string summary)
        {
            List<string> rooms = MainRooms(layout, wellRoom);
            List<int> h = rooms.Select(heat).ToList();
            double score = 0;

            // Three hot rooms in a row or more: no rest.
            int streak = 0, longest = 0;
            foreach (int x in h)
            {
                streak = x >= Hot ? streak + 1 : 0;
                longest = Math.Max(longest, streak);
                if (streak > 2) score += 4;
            }

            // A quiet room before the guardian.
            int door = h[h.Count - 1];
            if (door >= Hot) score += door == Huge ? 7 : 5;
            if (h.Count > 1 && h[1] == Huge) score += 3;   // and not a rough landing

            // Huge, packed rooms belong in side branches, past the one the main path may have.
            int huge = h.Count(x => x == Huge);
            if (hugeLimit > 0 && huge > hugeLimit) score += 6 * (huge - hugeLimit);

            // A breather somewhere in the middle third: a calm room, or a mild one with a bench.
            int from = h.Count / 3, to = 2 * h.Count / 3;
            List<int> benches = layout.BenchRooms ?? new List<int>();
            // (Any mild room will do while the young can starve.)
            if (!h.Skip(from).Take(to - from + 1).Where((x, i) => x == Calm || x == Mild && (lean != null || benches.Contains(from + i + 1))).Any())
                score += 2;
            // A bench on the way, best around the middle.
            if (benchWeight > 0)
                score += benches.Count == 0 ? benchWeight : benches.Any(b => b - 1 >= from && b - 1 <= to + 1) ? 0 : benchWeight / 4;

            int leanRooms = lean == null ? 0 : rooms.Count(lean);
            if (leanRooms > leanLimit) score += 3 * (leanRooms - leanLimit);

            int sum = h.Sum(), budget = Budget(loop);
            score += 0.8 * Math.Abs(sum - budget);

            // Rooms met again.
            List<string> all = RoomsOf(layout, wellRoom);
            int again = last == null ? 0 : all.Count(last.Contains);
            int older2 = older == null ? 0 : all.Count(s => older.Contains(s) && (last == null || !last.Contains(s)));
            score += 4 * again + older2;

            if (layout.ShrineLocation == null) score += 4;
            // The first areas are always open; the later descents shouldn't lean on them.
            int crossroads = loop >= 7 ? rooms.Skip(1).Count(s => s.StartsWith("Crossroads_")) : 0;
            score += 0.7 * crossroads;

            summary = $"heat {string.Join("", h.Select(x => x.ToString()).ToArray())} = {sum} of {budget}, longest hot stretch {longest}, " +
                      $"{huge} huge, {again} room(s) from the last descent, {older2} from the one before" +
                      (lean != null ? $", {leanRooms} lean room(s) for the brood" : "") +
                      (benches.Count == 0 ? ", no bench" : $", bench in room {string.Join(" and ", benches.Select(b => b.ToString()).ToArray())}") +
                      (layout.ShrineLocation == null ? ", no charm shrine" : layout.ShrineOnRock ? ", charm shrine in a geo rock's place" : "");
            return score;
        }
    }
}

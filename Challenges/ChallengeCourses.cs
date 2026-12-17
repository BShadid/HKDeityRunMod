using System.Collections.Generic;
using System.Linq;
using ItemChanger;

namespace BorrowedLight.Challenges
{
    /// <summary>One room of a course: in by Entry, on by Exit (none in the last room, which holds the token).</summary>
    public sealed class CourseRoom
    {
        public string Scene, Entry, Exit;
    }

    /// <summary>
    /// Where Save and Quit is allowed on the right course: standing on the ground within Radius of a
    /// gate's arrival point, or anywhere in the room if Gate is null (a safe room).
    /// </summary>
    public sealed class SafeSpot
    {
        public string Scene, Gate;
        public float Radius = 5f;
    }

    public sealed class ChallengeCourse
    {
        public string Side;            // "Left" or "Right": which Dirtmouth exit, and which favor
        public string Name;
        public string TownGate;        // Dirtmouth's exit to it
        public string TownLeadsTo;     // where that exit goes in the base game (caught as the trip starts)
        public bool DeathIsReal;       // the right course: White Palace rules
        public bool OncePerLoop;       // the left course: one attempt between descents
        public string[] Needs;         // ability terms (Generation/Abilities) needed to enter
        public string NeedsText;       // said when they're missing
        public List<CourseRoom> Rooms = new List<CourseRoom>();
        public string FinishLocation;  // an ItemChanger location in the last room: the token's spot
        public List<SafeSpot> Safe = new List<SafeSpot>();

        public string TokenName => $"BorrowedLight_Token_{Side}";
        public int IndexOf(string scene) => Rooms.FindIndex(r => r.Scene == scene);
    }

    /// <summary>
    /// The challenge courses behind Dirtmouth's left and right exits. Each deity is meant to get its
    /// own hand-built pair, made to show off its strength; until those are designed, every deity
    /// gets the same basic test pair below, chosen from the room logic:
    ///   Left:  Deepnest_East_06 left1 -> right1 (needs both claw halves), then Fungus2_17 from left1
    ///          to the Wanderer's Journal above Mantis Village (claws again). Safe at Fungus2_17's way in.
    ///   Right: Waterways_04b right2 -> left1 (needs Crystal Heart and Monarch Wings), then Mines_30
    ///          from left1 to the King's Idol (Crystal Heart and wings). Safe at Mines_30's way in.
    /// </summary>
    public static class ChallengeCourses
    {
        private static readonly ChallengeCourse TestLeft = new ChallengeCourse
        {
            Side = "Left", Name = "the test course (left)", TownGate = "left1", TownLeadsTo = "Tutorial_01",
            DeathIsReal = false, OncePerLoop = true,
            Needs = new[] { "LEFTCLAW", "RIGHTCLAW" },
            NeedsText = "A sheer climb. You'd need to cling to walls on both sides.",
            Rooms = new List<CourseRoom>
            {
                new CourseRoom { Scene = "Deepnest_East_06", Entry = "left1", Exit = "right1" },
                new CourseRoom { Scene = "Fungus2_17", Entry = "left1" },
            },
            FinishLocation = "Wanderer's_Journal-Above_Mantis_Village",
            Safe = new List<SafeSpot> { new SafeSpot { Scene = "Fungus2_17", Gate = "left1" } },
        };

        private static readonly ChallengeCourse TestRight = new ChallengeCourse
        {
            Side = "Right", Name = "the test course (right)", TownGate = "right1", TownLeadsTo = "Mines_10",
            DeathIsReal = true, OncePerLoop = false,
            Needs = new[] { "LEFTCLAW", "RIGHTCLAW", "LEFTSUPERDASH", "WINGS" },
            NeedsText = "Too far and too high. You'd need the Mantis Claw, the Crystal Heart and Monarch Wings.",
            Rooms = new List<CourseRoom>
            {
                new CourseRoom { Scene = "Waterways_04b", Entry = "right2", Exit = "left1" },
                new CourseRoom { Scene = "Mines_30", Entry = "left1" },
            },
            FinishLocation = "King's_Idol-Crystal_Peak",
            Safe = new List<SafeSpot> { new SafeSpot { Scene = "Mines_30", Gate = "left1" } },
        };

        /// <summary>The run's course on one side (every deity has the test pair for now).</summary>
        public static ChallengeCourse For(string side) => side == "Left" ? TestLeft : side == "Right" ? TestRight : null;

        public static IEnumerable<ChallengeCourse> All => new[] { TestLeft, TestRight };

        /// <summary>Course rooms belong to the courses: loops never use them.</summary>
        public static IEnumerable<string> Scenes => All.SelectMany(c => c.Rooms.Select(r => r.Scene)).Distinct();

        public static bool IsFinishSpot(string location) => All.Any(c => c.FinishLocation == location);

        /// <summary>Puts each course's token at its finish (new runs; older saves get them on first entry).</summary>
        public static void Apply()
        {
            foreach (ChallengeCourse c in All) EnsureToken(c);
        }

        /// <summary>A taken token, back where it was (dev mode reruns, and the dev menu's reset).</summary>
        public static int RefreshToken(ChallengeCourse c)
        {
            int n = 0;
            foreach (AbstractPlacement p in ItemChanger.Internal.Ref.Settings.GetPlacements().Where(p => p.Name == c.FinishLocation))
                foreach (AbstractItem item in p.Items.Where(i => i.name == c.TokenName && i.IsObtained()))
                {
                    item.RefreshObtained();
                    n++;
                }
            return n;
        }

        public static void EnsureToken(ChallengeCourse c)
        {
            if (ItemChanger.Internal.Ref.Settings.GetPlacements().Any(p => p.Name == c.FinishLocation && p.Items.Any(i => i.name == c.TokenName)))
                return;
            AbstractLocation location = Finder.GetLocation(c.FinishLocation);
            if (location == null) { BorrowedLightMod.Instance.LogError($"Challenge: no location {c.FinishLocation} for the {c.Side} token"); return; }
            AbstractPlacement p = location.Wrap();
            p.Add(ChallengeToken.Make(c.Side));
            ItemChangerMod.AddPlacements(new[] { p }, PlacementConflictResolution.Replace);
            BorrowedLightMod.Instance.Log($"Challenge: the {c.Side} token waits at {c.FinishLocation}");
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using ItemChanger;
using ItemChanger.Locations;

namespace BorrowedLight.Challenges
{
    /// <summary>One room of a course: in by Entry, on by Exit (none in the last room, which holds the token).</summary>
    public sealed class CourseRoom
    {
        public string Scene, Entry, Exit;
        /// <summary>0.9.261: the scene the exit leads to in the base game, when a state machine sends the
        /// Knight there itself (the Black Egg Temple's door): caught and sent on to the next room.</summary>
        public string ExitLeadsTo;
        /// <summary>0.11.12: descents use this room too (the climb up the spire has the Watcher Knights' way in it).</summary>
        public bool Shared;
        /// <summary>0.11.14: a room off to one side: this room's gate to it, and its one gate back.</summary>
        public string SideGate, SideScene, SideEntry;
    }

    /// <summary>
    /// Where Save and Quit is allowed on the right course: standing on the ground within Radius of a
    /// gate's arrival point, or anywhere in the room if Gate is null (a safe room).
    /// </summary>
    public sealed class SafeSpot
    {
        public string Scene, Gate;
        /// <summary>0.11.18: a place in the room, in place of a gate.</summary>
        public UnityEngine.Vector2? At;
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
        public System.Func<string> Also;   // 0.11.36: anything else it asks for: null if it's there, or what's said
        public List<CourseRoom> Rooms = new List<CourseRoom>();
        public string FinishLocation;  // an ItemChanger location in the last room: the token's spot
        /// <summary>0.9.261: where the token lies when no ItemChanger location is there (a spot of our own,
        /// named FinishLocation): scene and position. Null FinishScene: FinishLocation is ItemChanger's.</summary>
        public string FinishScene;
        public float FinishX, FinishY;
        public bool WalkOut;           // 0.9.279: cleared, the Knight walks out (the last room's way in leads home)
        public string Id;              // "Test" or "ShellInACell"
        public List<SafeSpot> Safe = new List<SafeSpot>();

        public string TokenName => $"BorrowedLight_Token_{Side}";
        public int IndexOf(string scene) => Rooms.FindIndex(r => r.Scene == scene);
        /// <summary>The room a side room hangs from, or -1 if it isn't one.</summary>
        public int SideOf(string scene) => Rooms.FindIndex(r => r.SideScene != null && r.SideScene == scene);
        public bool Has(string scene) => IndexOf(scene) >= 0 || SideOf(scene) >= 0;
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
            Id = "Test", Side = "Left", Name = "the test course (left)", TownGate = "left1", TownLeadsTo = "Tutorial_01",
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
            Id = "Test", Side = "Right", Name = "the test course (right)", TownGate = "right1", TownLeadsTo = "Mines_10",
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

        /// <summary>
        /// 0.9.261: Shell in a Cell, the Shell's hard course (the first course of a blessing's own). Dirtmouth's
        /// right exit leads into the Black Egg Temple, whose sealed door stands open for the visit (its own
        /// machine is driven; no Dreamer flag is set) and leads into the Colosseum's Bronze arena. The
        /// abilities asked are the same as every blessing's hard course (user). Death is real and there is no
        /// safe spot: wrestlers don't get to save and quit. The token is a placeholder in the arena for now;
        /// the fight comes piece by piece (see ShellInACell and the spec doc).
        /// </summary>
        private static readonly ChallengeCourse ShellRight = new ChallengeCourse
        {
            Id = "ShellInACell", WalkOut = true, Side = "Right", Name = "Shell in a Cell", TownGate = "right1", TownLeadsTo = "Mines_10",
            DeathIsReal = true, OncePerLoop = false,
            Needs = TestRight.Needs,
            NeedsText = TestRight.NeedsText,
            Rooms = new List<CourseRoom>
            {
                new CourseRoom { Scene = ShellInACell.Temple, Entry = "left1", Exit = "door1", ExitLeadsTo = "Room_Final_Boss_Atrium" },
                new CourseRoom { Scene = ShellInACell.Arena, Entry = "left1" },
            },
            FinishLocation = "BorrowedLight_ShellInACell_Token",
            FinishScene = ShellInACell.Arena, FinishX = ShellInACell.TokenX, FinishY = ShellInACell.TokenY,
            Safe = new List<SafeSpot>(),
        };

        /// <summary>
        /// 0.11.0: the Sage's medium course, which awards Resonance (<see cref="MindCourse"/>): the Soul Sanctum's hidden
        /// wing. The same abilities as any medium course, and a spell, which a Sage has from the first descent.
        /// </summary>
        private static readonly ChallengeCourse SageLeft = new ChallengeCourse
        {
            Id = MindCourse.Id, Side = "Left", Name = "the Sage's course", TownGate = "left1", TownLeadsTo = "Tutorial_01",
            DeathIsReal = false, OncePerLoop = true,
            Needs = new[] { "LEFTCLAW", "RIGHTCLAW", "FIREBALL" },
            NeedsText = TestLeft.NeedsText,
            Rooms = new List<CourseRoom>
            {
                new CourseRoom { Scene = MindCourse.Hall, Entry = "left1", Exit = "left3" },
                new CourseRoom { Scene = MindCourse.Wing, Entry = "right2" },
            },
            FinishLocation = MindCourse.Token,
            FinishScene = MindCourse.Wing, FinishX = MindCourse.TokenX, FinishY = MindCourse.TokenY,
            Safe = new List<SafeSpot>(),
        };

        /// <summary>
        /// 0.11.12: the Sage's hard course, which awards Stormblade and Storm Cloak: the climb up the Watcher's Spire
        /// (<see cref="StormCourse"/>). Whole since 0.11.22, and every Sage's since 0.11.26, when the user had
        /// played it from end to end. Once it's done, the exit leads to <see cref="TrainingGround"/>. There's no token: the
        /// last room gives both powers itself (<see cref="StormTop"/>). Nothing but the climb's own abilities is
        /// asked for: no nail art (user).
        /// </summary>
        private static readonly ChallengeCourse SageRight = new ChallengeCourse
        {
            Id = StormCourse.Id, Side = "Right", Name = "the Sage's climb", TownGate = "right1", TownLeadsTo = "Mines_10",
            WalkOut = true, DeathIsReal = true, OncePerLoop = false,
            Needs = TestRight.Needs,
            NeedsText = TestRight.NeedsText,
            Rooms = new List<CourseRoom>
            {
                new CourseRoom { Scene = StormCourse.Stair, Entry = "bot1", Exit = "top1", Shared = true, SideGate = "left2", SideScene = StormCourse.Tower, SideEntry = "right2" },
                new CourseRoom { Scene = StormCourse.Hall, Entry = "bot1", Exit = "top1", Shared = true },
                new CourseRoom { Scene = StormCourse.Top, Entry = "bot1" },
            },
            // The top of the lift, outside the Watcher Knights' door: the last chance to turn back (user).
            Safe = new List<SafeSpot> { new SafeSpot { Scene = StormCourse.Hall, At = new UnityEngine.Vector2(17.5f, 70.4f), Radius = 6.5f } },
        };

        /// <summary>
        /// 0.11.29: the Excess's medium course, which awards Midnight Snack: dinner in the throne room (<see cref="DinnerParty"/>).
        /// The abilities of any medium course. There's no token: the Knight takes the throne, and the room gives the bell itself.
        /// </summary>
        private static readonly ChallengeCourse ExcessLeft = new ChallengeCourse
        {
            Id = DinnerParty.Id, Side = "Left", Name = "the Excess's dinner", TownGate = "left1", TownLeadsTo = "Tutorial_01",
            WalkOut = true, DeathIsReal = false, OncePerLoop = true,
            Needs = TestLeft.Needs,
            NeedsText = TestLeft.NeedsText,
            Rooms = new List<CourseRoom> { new CourseRoom { Scene = DinnerParty.Scene, Entry = DinnerParty.Gate } },
        };

        /// <summary>
        /// 0.11.36: the Excess's hard course, which awards Excess Pays: six rounds in the same room, with the Knight on the throne
        /// (<see cref="HighTable"/>). The abilities of any hard course, and the bell, since it goes back on its stand. Save and Quit is
        /// allowed until it does.
        /// </summary>
        private static readonly ChallengeCourse ExcessRight = new ChallengeCourse
        {
            Id = HighTable.Id, Side = "Right", Name = "the Excess's high table", TownGate = "right1", TownLeadsTo = "Mines_10",
            WalkOut = true, DeathIsReal = true, OncePerLoop = false,
            Needs = TestRight.Needs,
            NeedsText = TestRight.NeedsText,
            Also = HighTable.NoBell,
            Rooms = new List<CourseRoom> { new CourseRoom { Scene = DinnerParty.Scene, Entry = DinnerParty.Gate } },
            Safe = new List<SafeSpot> { new SafeSpot { Scene = DinnerParty.Scene } },
        };

        /// <summary>The run's course on one side: the test pair, but the Shell's own on the right (0.9.261) and the Sage's on the left (0.11.0).</summary>
        public static ChallengeCourse For(string side)
        {
            if (side == "Left" && Blessings.BlessingRules.Current?.Id == "Excess" && BorrowedLightMod.GS.DinnerCourse) return ExcessLeft;
            if (side == "Left") return Blessings.BlessingRules.Current?.Id == "Sage" && BorrowedLightMod.GS.MindCourse ? SageLeft : TestLeft;
            if (side != "Right") return null;
            if (Blessings.BlessingRules.Current?.Id == "Sage" && BorrowedLightMod.GS.StormCourse) return SageRight;
            if (Blessings.BlessingRules.Current?.Id == "Excess" && BorrowedLightMod.GS.HighTableCourse) return ExcessRight;
            return Blessings.BlessingRules.Current?.Id == "Shell" ? ShellRight : TestRight;
        }

        /// <summary>Every course there is, whoever runs it (token spots, rooms kept out of loops).</summary>
        public static IEnumerable<ChallengeCourse> All => new[] { TestLeft, SageLeft, ExcessLeft, TestRight, ShellRight, SageRight, ExcessRight };

        /// <summary>This run's two courses (0.9.261: the right one depends on the blessing).</summary>
        public static IEnumerable<ChallengeCourse> Run => new[] { For("Left"), For("Right") };

        /// <summary>Course rooms belong to the courses: loops never use them, but for the shared ones.</summary>
        public static IEnumerable<string> Scenes => All.SelectMany(c => c.Rooms.Where(r => !r.Shared).Select(r => r.Scene)).Distinct();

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
            if (c.FinishLocation == null) return;   // not finished yet
            if (ItemChanger.Internal.Ref.Settings.GetPlacements().Any(p => p.Name == c.FinishLocation && p.Items.Any(i => i.name == c.TokenName)))
                return;
            AbstractLocation location = c.FinishScene != null
                ? new CoordinateLocation { name = c.FinishLocation, sceneName = c.FinishScene, x = c.FinishX, y = c.FinishY, elevation = 0f, flingType = FlingType.DirectDeposit }
                : Finder.GetLocation(c.FinishLocation);
            if (location == null) { BorrowedLightMod.Instance.LogError($"Challenge: no location {c.FinishLocation} for the {c.Side} token"); return; }
            AbstractPlacement p = location.Wrap();
            p.Add(ChallengeToken.Make(c.Side));
            ItemChangerMod.AddPlacements(new[] { p }, PlacementConflictResolution.Replace);
            BorrowedLightMod.Instance.Log($"Challenge: the {c.Side} token ({c.Name}) waits at {c.FinishLocation}" + (c.FinishScene != null ? $" ({c.FinishScene} {c.FinishX:0.#}, {c.FinishY:0.#})" : ""));
        }
    }
}

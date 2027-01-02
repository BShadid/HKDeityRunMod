using System.Collections.Generic;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The rule of the Sage's medium course (0.11.0), apart from the game so that it can be checked outside it:
    /// Resonance's own, with targets in place of spells. A cast that strikes something pays its whole cost back, unless that was
    /// the last thing struck. The chain is lost after <see cref="Hold"/> seconds without a spell doing harm, when the Knight is
    /// hurt, or when there's no soul left to go on with; then everything pays again, and everything is still to strike.
    /// In rooms 2 (0.11.1) and 3 (0.11.3) it's the perk's rule as it is: what mustn't be the same twice running is the spell, not
    /// the target; in room 4 (0.11.4) the same one cast twice running loses the chain. In 1 a totem goes out once struck, so whatever
    /// is lit pays.
    /// </summary>
    internal sealed class MindChain
    {
        public sealed class Shot
        {
            public int Cost;
            public bool Paid;
            public float At;
            /// <summary>The first thing it struck, by id (0: nothing yet).</summary>
            public int First;
        }

        /// <summary>A cast this fresh may yet strike something: nothing is lost while it's under way. (Flukes take longer.)</summary>
        public const float InFlight = 1.2f, FlukesInFlight = 2.5f;

        /// <summary>Seconds the chain lasts without harm; 0 in the first room, which has no clock.</summary>
        public readonly float Hold;
        public bool Alive { get; private set; }
        /// <summary>How many casts have paid in this chain: the chime climbs by it.</summary>
        public int Steps { get; private set; }
        /// <summary>The target (or from room 2 on the spell) that wouldn't pay now, by id (0: none).</summary>
        public int Last { get; private set; }
        /// <summary>Everything struck in this chain.</summary>
        public readonly HashSet<int> Struck = new HashSet<int>();

        private float heldAt, castAt = -100f, flight = InFlight;

        public MindChain(float hold) { Hold = hold; }

        public bool Clocked => Hold > 0f;

        public Shot Cast(int cost, float now, float inFlight = InFlight)
        {
            castAt = now;
            flight = inFlight;
            return new Shot { Cost = cost, At = now };
        }

        public bool Flying(float now) => now - castAt <= flight;

        public bool Pays(int target) => target != Last;

        /// <summary>A cast strikes a target: the soul it pays back, or 0. A cast pays once, however many it goes through.</summary>
        public int Strike(Shot shot, int target, float now) => Strike(shot, target, target, now);

        /// <summary>As above; <paramref name="key"/> is what mustn't be the same twice running.</summary>
        public int Strike(Shot shot, int target, int key, float now)
        {
            if (!Alive) { Alive = true; Struck.Clear(); Last = 0; Steps = 0; }
            heldAt = now;
            Struck.Add(target);
            if (shot == null || shot.Paid || key == Last) return 0;
            shot.Paid = true;
            Last = key;
            Steps++;
            return shot.Cost;
        }

        /// <summary>How much of the chain's time is left, 1 to 0.</summary>
        public float Left(float now)
        {
            if (!Clocked) return 1f;
            if (!Alive) return 0f;
            float left = 1f - (now - heldAt) / Hold;
            return left < 0f ? 0f : left > 1f ? 1f : left;
        }

        /// <summary>Why the chain is lost now, or null if it isn't. <paramref name="dry"/>: too little soul for another cast, with none on its way.</summary>
        public string Check(float now, bool dry)
        {
            if (!Alive || !Clocked || Flying(now)) return null;
            if (Left(now) <= 0f) return Lose($"{Hold:0.#} s without a spell doing harm");
            return dry ? Lose("no soul left for another cast") : null;
        }

        public string Hurt() => Alive && Clocked ? Lose("the Knight was hurt") : null;

        /// <summary>Lost for a reason of the room's own.</summary>
        public string Break(string why) => Alive ? Lose(why) : null;

        private string Lose(string why)
        {
            Alive = false;
            Struck.Clear();
            Last = 0;
            return why;
        }

        /// <summary>Whether the room's first totem should send soul: too little for a cast, nothing in the air, and no chain to lose.</summary>
        public bool WantsRefill(float now, bool dry) => dry && !Flying(now) && !(Clocked && Alive);
    }
}

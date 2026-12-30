using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// 0.9.288: Focus with a direction held, taken over from the game's own Focus. Shared by shedding weight
    /// (Focus + Up, <see cref="ShellShed"/>) and the Pocket Bench (Focus + Down). A tap still casts the spell
    /// (Howling Wraiths, Desolate Dive): the takeover comes only once the game's Focus begins (the button held),
    /// or, with too little soul for the game's Focus to begin, after <see cref="GlobalSettings.ShellShedHold"/> s held.
    ///
    /// Calling the game's Focus off at its start left its charging sound playing (0.9.287, the user: the shed's
    /// noise kept going well after it ended): <see cref="Hush"/> stops the Knight's focus sounds and is called
    /// again for a moment after, in case the game starts one a frame late.
    /// </summary>
    internal sealed class FocusTakeover
    {
        private PlayMakerFSM spells;
        private HeroController spellsFor;
        private float held;
        private readonly string what;

        public FocusTakeover(string what) { this.what = what; }

        /// <summary>True on the frame the takeover should begin. <paramref name="up"/>: Up held, else Down.</summary>
        public bool Ready(HeroController hero, PlayerData pd, HeroActions a, bool up, int soulNeededForGameFocus, out string from)
        {
            from = null;
            bool dir = up ? a.up.IsPressed : a.down.IsPressed;
            bool wants = a.cast.IsPressed && dir;
            held = wants ? held + Time.deltaTime : 0f;
            if (!wants || !hero.cState.onGround) return false;
            if (spells == null || spellsFor != hero)
            {
                spellsFor = hero;
                spells = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Spell Control");
            }
            string state = spells != null ? spells.ActiveStateName : "";
            bool gameFocus = state.StartsWith("Focus") && !state.Contains("Heal");
            bool lowSoul = state == "Inactive" && held >= Mathf.Max(0.1f, BorrowedLightMod.GS.ShellShedHold) && pd.MPCharge < soulNeededForGameFocus;
            if (!gameFocus && !lowSoul) return false;
            from = state;
            return true;
        }

        public void Reset() => held = 0f;

        /// <summary>The game's Focus called off and the Knight held for the channel.</summary>
        public void Begin(HeroController hero)
        {
            if (spells != null && spells.ActiveStateName != "Inactive") spells.SetState("Inactive");
            hero.StopMPDrain();
            hero.AffectedByGravity(true);
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.isKinematic = false; rb.velocity = new Vector2(0f, rb.velocity.y); }
            hero.RelinquishControl();
            hero.StopAnimationControl();
            Hush(hero, true);
        }

        private static readonly HashSet<string> logged = new HashSet<string>();

        /// <summary>Stops the Knight's focus sounds (any playing clip named for focus); logs, once, what was playing.</summary>
        public void Hush(HeroController hero, bool log)
        {
            if (hero == null) return;
            var stopped = new List<string>();
            var playing = new List<string>();
            foreach (AudioSource s in hero.GetComponentsInChildren<AudioSource>(true))
            {
                if (s == null || !s.isPlaying || s.clip == null) continue;
                string n = s.clip.name ?? "";
                if (n.IndexOf("focus", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("charge", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    s.Stop();
                    stopped.Add($"{s.gameObject.name}: {n}");
                }
                else playing.Add($"{s.gameObject.name}: {n}{(s.loop ? " (loop)" : "")}");
            }
            if (log && logged.Add(what))
                BorrowedLightMod.Instance.Log($"{what}: the game's Focus called off; sounds stopped: {(stopped.Count > 0 ? string.Join(", ", stopped) : "none")}; still playing: {(playing.Count > 0 ? string.Join(", ", playing) : "none")}");
        }

        /// <summary>One of the Knight's clips; how long it lasts once (0 if missing).</summary>
        public static float Play(HeroController hero, params string[] clips)
        {
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            if (anim == null) return 0f;
            foreach (string clip in clips)
            {
                tk2dSpriteAnimationClip c = string.IsNullOrEmpty(clip) ? null : anim.GetClipByName(clip);
                if (c == null) continue;
                anim.Play(c);
                return c.fps > 0f ? c.frames.Length / c.fps : 0f;
            }
            return 0f;
        }
    }
}

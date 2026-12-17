using System.Collections;
using System.Collections.Generic;
using Modding;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// Remembers the last solid ground the Knight stood on, away from any sealed exit, and uses it
    /// for sealed-exit hazard respawns. The game only moves its hazard respawn point when you pass
    /// one of its hazard triggers, and rooms without hazards have none, so a plain hazard respawn
    /// usually put the Knight back at the room's entrance.
    ///
    /// A sealed-exit respawn holds the Knight from the moment the exit is touched until they've
    /// got back up off the ground. The player never has control in between, so there's no
    /// window to dive back in, and touches during it are ignored.
    /// </summary>
    internal static class SafeGround
    {
        // Far enough that respawning can't land inside a sealed exit's trigger.
        private const float MinDistanceFromSealedExit = 3f;

        // The game's hazard respawn drops the Knight onto the first Terrain below the spot, and puts
        // them at the world origin, out of bounds, if there is none. So a spot only counts if Terrain
        // is right below it: standing on a platform, enemy or breakable floor that isn't Terrain doesn't.
        private const int TerrainMask = 1 << 8;
        private const float MaxGroundDistance = 2f;

        // A second sealed-exit respawn this soon, without the Knight standing on safe ground in
        // between, means the respawn isn't holding. That one re-enters the room instead.
        private const float LoopWindowSeconds = 4f;
        private static float lastRespawn = -100f;
        private static bool landedSinceRespawn = true;

        // The "Wake Up Ground" clip (2.55 s) has the Knight rise from about 1.56 s on.
        // Same clip and point ItemChanger uses for its delayed wake-up.
        private const float RiseFrom = 1.56f;

        // If the game's respawn never reports finishing (e.g. the room changed), let go after this.
        private const float WatchdogSeconds = 6f;

        private static readonly List<Bounds> sealedExits = new List<Bounds>();
        private static Vector3? spot;
        private static bool facingRight;

        /// <summary>True from touching a sealed exit until the Knight is back on their feet.</summary>
        public static bool Busy { get; private set; }

        private static bool waitingForRespawn;    // the game's respawn is still running
        private static bool sawRespawning;
        private static bool madeInvincible;
        private static int sequence;              // tells a stale watchdog it's not its turn any more

        public static void Hook()
        {
            ModHooks.HeroUpdateHook += OnHeroUpdate;
            // The game calls this at the very end of its hazard respawn, as it hands control back.
            // Taking it again here, in the same frame, leaves the player no frame of control.
            On.HeroController.FinishedEnteringScene += OnFinishedEnteringScene;
        }

        /// <summary>A new room: forget the old spot and sealed exits, and let go of the Knight.</summary>
        public static void Reset()
        {
            spot = null;
            sealedExits.Clear();
            if (Busy) Release();
        }

        public static void AddSealedExit(Bounds area) => sealedExits.Add(area);
        public static void RemoveSealedExit(Vector3 centre) => sealedExits.RemoveAll(b => (b.center - centre).sqrMagnitude < 0.01f);

        private static void OnHeroUpdate()
        {
            // Loops, and the market between them: both have sealed exits to be put back from.
            if (!BorrowedLightMod.LoopIsRunning() && !Hub.Market.InMarket() && !Challenges.ChallengeRun.Active) return;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            HeroControllerStates s = hero.cState;

            if (Busy)
            {
                if (waitingForRespawn)
                {
                    // Backup for the hook: the respawn ran and ended without it firing.
                    if (s.hazardRespawning) sawRespawning = true;
                    else if (sawRespawning) RespawnDone(hero);
                }
                else
                {
                    // The game's respawn is over but the Knight is still getting up: no input,
                    // whatever else tries to hand it back.
                    HoldStill(hero);
                }
                return;
            }

            if (!s.onGround || s.transitioning || s.hazardDeath || s.hazardRespawning || s.recoiling) return;

            Vector3 p = hero.transform.position;
            float min = MinDistanceFromSealedExit * MinDistanceFromSealedExit;
            foreach (Bounds b in sealedExits)
                if (b.SqrDistance(p) < min) return;
            if (!TerrainBelow(p)) return;

            spot = p;
            landedSinceRespawn = true;
            facingRight = s.facingRight;
        }

        private static void OnFinishedEnteringScene(On.HeroController.orig_FinishedEnteringScene orig,
            HeroController self, bool setHazardMarker, bool preventRunBob)
        {
            orig(self, setHazardMarker, preventRunBob);
            if (waitingForRespawn) RespawnDone(self);
        }

        private static bool TerrainBelow(Vector3 p) =>
            Physics2D.Raycast(p, Vector2.down, MaxGroundDistance, TerrainMask).collider != null;

        /// <summary>
        /// Hazard respawn to the last safe ground (or the game's own point, the room's entrance, if
        /// there's none yet), getting up from the ground. If respawns keep failing, re-enter the room by the
        /// exit you came in by.
        /// </summary>
        public static void RespawnFromSealedExit(string gate = null)
        {
            if (Busy) return;
            HeroController hero = HeroController.instance;

            float now = Time.time;
            bool looping = now - lastRespawn < LoopWindowSeconds && !landedSinceRespawn;
            lastRespawn = now;
            landedSinceRespawn = false;

            if (looping && ReturnToEntrance.CanReturn())
            {
                BorrowedLightMod.Instance.LogWarn($"Sealed-exit respawn didn't hold in {Rewiring.CurrentScene} " +
                    $"(spot {(spot.HasValue ? spot.Value.ToString() : "none")}); re-entering by {Rewiring.CurrentReturnGate}");
                lastRespawn = -100f;
                ReturnToEntrance.Return();
                return;
            }

            // Hold the Knight right away: no input, no momentum, no damage.
            Busy = true;
            int mine = ++sequence;
            hero.RelinquishControl();
            StopMotion(hero, "into the sealed exit");
            if (!PlayerData.instance.isInvincible)
            {
                PlayerData.instance.isInvincible = true;
                madeInvincible = true;
            }

            if (spot.HasValue && TerrainBelow(spot.Value))
            {
                hero.SetHazardRespawn(spot.Value, facingRight);
                BorrowedLightMod.Instance.Log($"Sealed exit {gate}: respawn at {spot.Value}");
            }
            else
            {
                BorrowedLightMod.Instance.Log($"Sealed exit {gate}: respawn at the room's own respawn point");
            }

            waitingForRespawn = true;
            sawRespawning = false;
            GameManager.instance.HazardRespawn();
            GameManager.instance.StartCoroutine(Rise(hero, mine));
            GameManager.instance.StartCoroutine(Watchdog(mine));
        }

        /// <summary>The game's respawn has finished and handed control back: take it again until the Knight is up.</summary>
        private static void RespawnDone(HeroController hero)
        {
            waitingForRespawn = false;
            // The respawn turned input back on without clearing "control relinquished", so asking
            // to relinquish again would do nothing. HoldStill blocks input directly.
            hero.RelinquishControl();
            HoldStill(hero);
        }

        /// <summary>
        /// The Knight gets up off the ground: the second half of the game's "Wake Up Ground" clip
        /// (about 1 s), shown from the moment the Knight reappears, in place of the game's own
        /// standing "Hazard Respawn" animation. Re-applied every frame, since the game plays its own
        /// clips over it. Control comes back when the Knight is up and the game's respawn is done.
        /// </summary>
        private static IEnumerator Rise(HeroController hero, int mine)
        {
            // Wait for the game to put the Knight at the spot.
            float waited = 0f;
            while (!hero.cState.hazardRespawning && waitingForRespawn && waited < 1f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            if (mine != sequence || !Busy) yield break;

            var hac = hero.GetComponent<HeroAnimationController>();
            float rise = 1f;
            try { rise = Mathf.Max(0.1f, hac.GetClipDuration("Wake Up Ground") - RiseFrom); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Couldn't find the wake-up animation: {e.Message}"); }

            float elapsed = 0f;
            bool warned = false;
            while (true)
            {
                try
                {
                    hero.StopAnimationControl();
                    if (elapsed < rise && hac.animator.CurrentClip?.name != "Wake Up Ground")
                        hac.animator.PlayFrom("Wake Up Ground", RiseFrom + elapsed);
                }
                catch (System.Exception e)
                {
                    if (!warned) BorrowedLightMod.Instance.LogWarn($"Couldn't play the wake-up animation: {e.Message}");
                    warned = true;
                }

                if (elapsed >= rise && !waitingForRespawn) break;
                yield return null;
                if (mine != sequence || !Busy) yield break;
                elapsed += Time.deltaTime;
            }
            Release();
        }

        private static IEnumerator Watchdog(int mine)
        {
            yield return new WaitForSeconds(WatchdogSeconds);
            if (mine == sequence && Busy)
            {
                BorrowedLightMod.Instance.LogWarn("Sealed-exit respawn never finished; handing control back");
                Release();
            }
        }

        private static void HoldStill(HeroController hero)
        {
            if (hero.acceptingInput) hero.IgnoreInput();
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(0f, Mathf.Min(rb.velocity.y, 0f));   // can't walk or jump, can still settle
        }

        /// <summary>Gives the Knight back to the player.</summary>
        private static bool motionLogged;

        /// <summary>
        /// Every bit of the Knight's movement stopped (0.9.192): a dash into a sealed exit carried on after
        /// the respawn, the same dash, with no second press, and from a ledge above the exit it could fly
        /// over the barrier and out of the room. The controller's own ResetMotion (jumps, dashes, bounces,
        /// recoil, wall slides), every dash flag, and the body's speed.
        /// </summary>
        internal static void StopMotion(HeroController hero, string why)
        {
            if (hero == null) return;
            var s = hero.cState;
            string was = $"dashing {s.dashing}, shadow {s.shadowDashing}, back {s.backDashing}, jumping {s.jumping}, double {s.doubleJumping}, wall jump {s.wallJumping}, recoiling {s.recoiling}";
            try { typeof(HeroController).GetMethod("ResetMotion", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, System.Type.EmptyTypes, null)?.Invoke(hero, null); }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Sealed exit: couldn't reset the Knight's motion: {e.Message}"); }
            s.dashing = false; s.shadowDashing = false; s.backDashing = false;
            s.jumping = false; s.doubleJumping = false; s.wallJumping = false;
            foreach (string timer in new[] { "dash_timer", "back_dash_timer", "shadow_dash_timer" })
            {
                var f = typeof(HeroController).GetField(timer, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                if (f != null && f.FieldType == typeof(float)) f.SetValue(hero, 0f);
            }
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
            if (why != null && !motionLogged)
            {
                motionLogged = true;
                BorrowedLightMod.Instance.Log($"Sealed exit: the Knight's motion stopped {why} (was: {was})");
            }
        }

        private static void Release()
        {
            Busy = false;
            waitingForRespawn = false;
            sequence++;
            HeroController hero = HeroController.instance;
            if (hero != null)
            {
                StopMotion(hero, null);   // and again as they get up: nothing carried through the respawn
                hero.StartAnimationControl();
                if (!hero.cState.transitioning)
                {
                    hero.RegainControl();
                    hero.AcceptInput();   // in case control was never marked relinquished
                }
            }
            if (madeInvincible && PlayerData.instance != null) PlayerData.instance.isInvincible = false;
            madeInvincible = false;
        }
    }
}

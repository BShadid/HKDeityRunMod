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

        // 0.10.2: and floor under both feet, level. A spot over a ledge's very lip counted, as the ray down from
        // the Knight's middle found the rock's slanted side below (Crossroads_08, above the hot springs' doorway).
        // Set down there, they slid off, and with no control to stop it the slide carried them through the sealed exit.
        private const float HalfStance = 0.45f, LevelWithin = 0.6f;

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
        private static Vector3? always;           // 0.11.18: a room's one place to be put back, whatever ground they stood on last
        private static bool facingRight;

        /// <summary>True from touching a sealed exit until the Knight is back on their feet.</summary>
        public static bool Busy { get; private set; }

        private static bool waitingForRespawn;    // the game's respawn is still running
        private static bool sawRespawning;
        private static bool madeInvincible;
        private static Rigidbody2D held;          // kept from moving sideways until they're up (0.10.2)
        private static RigidbodyConstraints2D heldWas;
        private static Vector3? setDown;          // where the respawn put them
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
            spot = always = null;
            setDown = null;
            sealedExits.Clear();
            if (Busy) Release();
            LetGo();
        }

        /// <summary>From now until the next room, the Knight is always put back here: after a sealed exit, and after the game's own hazards.</summary>
        public static void Always(Vector3 at, bool right)
        {
            always = spot = at;
            facingRight = right;
            HeroController hero = HeroController.instance;
            if (hero != null) hero.SetHazardRespawn(at, right);
            BorrowedLightMod.Instance.Log($"Put back always at {at} in {Rewiring.CurrentScene ?? "this room"}");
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
                if (hero.cState.hazardRespawning || !waitingForRespawn) Hold(hero);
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
            if (!Firm(p)) return;

            landedSinceRespawn = true;
            if (always.HasValue) return;
            spot = p;
            facingRight = s.facingRight;
        }

        private static void OnFinishedEnteringScene(On.HeroController.orig_FinishedEnteringScene orig,
            HeroController self, bool setHazardMarker, bool preventRunBob)
        {
            orig(self, setHazardMarker, preventRunBob);
            if (waitingForRespawn) RespawnDone(self);
        }

        /// <summary>Solid floor under the Knight's middle and both feet, about level.</summary>
        private static bool Firm(Vector3 p)
        {
            float? middle = FloorUnder(p, 0f);
            if (middle == null) return false;
            foreach (float side in new[] { -HalfStance, HalfStance })
            {
                float? foot = FloorUnder(p, side);
                if (foot == null || Mathf.Abs(foot.Value - middle.Value) > LevelWithin) return false;
            }
            return true;
        }

        private static float? FloorUnder(Vector3 p, float across)
        {
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(p.x + across, p.y), Vector2.down, MaxGroundDistance, TerrainMask);
            return hit.collider != null ? hit.point.y : (float?)null;
        }

        /// <summary>
        /// 0.10.2: no sideways movement at all from being set down until they're up, whatever would cause it (a slope,
        /// a conveyor, a foe). Until now only the start and the end of the respawn stopped them; sealed exits don't
        /// answer in between, so a drift through one went out of the room.
        /// </summary>
        private static void Hold(HeroController hero)
        {
            if (held != null) return;
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb == null) return;
            held = rb;
            heldWas = rb.constraints;
            rb.velocity = new Vector2(0f, Mathf.Min(rb.velocity.y, 0f));
            rb.constraints = heldWas | RigidbodyConstraints2D.FreezePositionX;
            setDown = hero.transform.position;
        }

        private static void LetGo()
        {
            if (held != null) held.constraints = heldWas;
            held = null;
        }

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

            if (spot.HasValue && Firm(spot.Value))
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
            setDown = null;
            GameManager.instance.HazardRespawn();
            if (hero.cState.hazardRespawning) Hold(hero);   // already set down at the spot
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

                KeepCamera(hero);
                if (elapsed >= rise && !waitingForRespawn) break;
                yield return null;
                if (mine != sequence || !Busy) yield break;
                elapsed += Time.deltaTime;
            }
            Release();
        }

        private static bool cameraFailed;
        private static readonly System.Reflection.FieldInfo holding = typeof(CameraController).GetField("currentLockArea",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

        /// <summary>The part of the room that holds the camera now, or nothing.</summary>
        internal static CameraLockArea Holding(CameraController c) => c != null ? holding?.GetValue(c) as CameraLockArea : null;

        /// <summary>
        /// 0.11.16: the game's respawn tells the camera to follow the Knight, and counts on them coming back into a part of the
        /// room that holds it still. A Knight put back without ever having left that part doesn't, so the camera stayed loose.
        /// It's given back to the part they're in.
        /// </summary>
        private static void KeepCamera(HeroController hero)
        {
            if (cameraFailed) return;
            try
            {
                CameraController c = GameManager.instance != null ? GameManager.instance.cameraCtrl : null;
                CameraLockArea area = Holding(c);
                if (area == null || !area.isActiveAndEnabled || c.camTarget == null || c.camTarget.mode != CameraTarget.TargetMode.FOLLOW_HERO) return;
                Collider2D part = area.GetComponent<Collider2D>();
                Vector3 p = hero.transform.position;
                if (part == null || !part.OverlapPoint(p)) return;
                c.lockZoneList.Remove(area);
                c.LockToArea(area);
                BorrowedLightMod.Instance.Log($"Sealed exit: the camera held again by {area.name}");
            }
            catch (System.Exception e)
            {
                cameraFailed = true;
                BorrowedLightMod.Instance.LogWarn($"Sealed exit: the camera couldn't be held again: {e.Message}");
            }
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
            LetGo();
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
            CheckInside(hero);
        }

        /// <summary>0.10.2: up again, but out of the room after all: back in by the way they came.</summary>
        private static void CheckInside(HeroController hero)
        {
            GameManager gm = GameManager.instance;
            Vector3? from = setDown;
            setDown = null;
            if (hero == null || gm == null || from == null || hero.cState.transitioning || gm.sceneWidth <= 0f || gm.sceneHeight <= 0f) return;
            Vector3 p = hero.transform.position;
            if (p.x > -1f && p.x < gm.sceneWidth + 1f && p.y > -1f && p.y < gm.sceneHeight + 1f) return;
            BorrowedLightMod.Instance.LogWarn($"Sealed-exit respawn in {Rewiring.CurrentScene}: set down at {from.Value}, but got up at {p}, outside the room");
            if (ReturnToEntrance.CanReturn()) ReturnToEntrance.Return();
        }
    }
}

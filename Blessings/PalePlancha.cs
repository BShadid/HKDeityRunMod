using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Modding;
using UnityEngine;
using UnityEngine.UI;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Pale Plancha (0.9.251), the Shell's wrestling finisher.
    ///
    /// Who: a Shell run that has the move (<see cref="LocalSettings.PlanchaOwned"/>; the Mask Maker
    /// will give it; until then the dev menu does), carrying at least PlanchaMasks (6) lifeblood masks.
    /// How: in the air, hold Super Dash + Down. The Knight hangs in the air winding up (the Dive's
    /// "Quake Antic") for Crystal Heart's charge time, flashing white once charged; letting go before
    /// that calls it off for free. Let go once charged and it costs PlanchaCost (2) lifeblood masks,
    /// wild ones first, and the Knight drops straight down at the Dive's speed, belly first (Stumble
    /// 0.4's fall: "Collect Magical Fall"), unhurt on the way down.
    ///
    /// On a foe: PlanchaNailMultiple (3) times the nail's damage; 0.4 s of slow motion with the sound
    /// muffled; every lifeseed grafted onto it shaken loose to run to the Knight; the foe stunned
    /// (PlanchaStunSeconds; not again within PlanchaStunCooldown of the last, so a boss can't be
    /// held down); and the Knight bounces back up, in control. If the blow ends the loop's guardian:
    /// the stag station's bell, pitched down, and a "Knockout!" card.
    /// On the floor: the Knight flops ("Collect Magical Land"), lies there a moment ("Prostrate") and
    /// gets back up ("Prostrate Rise"), open to blows the while.
    /// Either way it's then PlanchaCooldown (25) seconds before the next. The cooldown shows on a
    /// luchador mask by the HUD (Resources/plancha_mask.png, from the soul vessel).
    /// </summary>
    internal sealed class PalePlancha : MonoBehaviour
    {
        private enum Phase { Idle, Charge, Dive, Bounce, Floor }

        private static PalePlancha instance;
        private Phase phase;
        private float t, readyAt;
        private bool charged, pressHeld;
        private float shieldUntil;     // the Knight can't be hurt until this (the bounce and its landing)
        private int bounceDir;         // +1: bouncing right, away from a foe on the left
        private PlanchaAura aura;
        private PlanchaVignette vignette;
        private PlanchaTilt tilt;
        private HeroController hero;
        private readonly Dictionary<HealthManager, float> stunnedAt = new Dictionary<HealthManager, float>();

        private static GlobalSettings GS => BorrowedLightMod.GS;

        public static bool Owned => BorrowedLightMod.LS != null && (BorrowedLightMod.LS.PlanchaOwned || GS.TestPlancha);
        public static bool Active => ShellLifeblood.IsShell && Owned;
        public static float SecondsLeft => instance == null ? 0f : Mathf.Max(0f, instance.readyAt - Time.time);
        public static bool Busy => instance != null && instance.phase != Phase.Idle;
        internal static bool JustReady;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Pale Plancha");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PalePlancha>();
            go.AddComponent<PlanchaHud>();
            ModHooks.AfterTakeDamageHook += (hazard, damage) =>
            {
                if (damage > 0 && instance != null && instance.phase == Phase.Charge) instance.Stop("the Knight was hit while winding up", false);
                return damage;
            };
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (a, b) =>
            {
                if (instance != null && instance.phase != Phase.Idle) instance.Stop("the room changed", false);
            };
        }

        // ---------------------------------------------------------------- the input and the wind-up

        private void Update()
        {
            if (slowing == 0 && savedFixed > 0f && !Mathf.Approximately(Time.fixedDeltaTime, savedFixed)) Time.fixedDeltaTime = savedFixed;   // a slow motion cut short
            HeroController h = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            HeroActions a = InputHandler.Instance != null ? InputHandler.Instance.inputActions : null;
            if (readyAt > 0f && Time.time >= readyAt) { readyAt = 0f; JustReady = true; }
            if (shieldUntil > 0f && Time.time >= shieldUntil && phase != Phase.Dive && phase != Phase.Bounce)
            {
                shieldUntil = 0f;
                if (h != null) h.cState.invulnerable = false;
            }
            if (h == null || pd == null || a == null) return;
            if (phase != Phase.Idle && (h.cState.dead || h.cState.transitioning || !Active)) { Stop(h.cState.dead ? "the Knight died" : "it can't go on", false); return; }

            bool combo = a.superDash.IsPressed && a.down.IsPressed;
            switch (phase)
            {
                case Phase.Idle:
                    if (!combo) { pressHeld = false; return; }
                    if (pressHeld || !Active || GameManager.instance == null || GameManager.instance.isPaused) return;
                    pressHeld = true;   // one try per press
                    if (h.cState.onGround || h.cState.wallSliding || h.cState.touchingWall || !h.acceptingInput || h.cState.transitioning
                        || h.cState.dashing || h.cState.superDashing || h.cState.recoiling || PocketBench.Busy) return;
                    if (SecondsLeft > 0f) { BorrowedLightMod.Instance.Log($"Pale Plancha: not ready ({SecondsLeft:0.0}s left)"); return; }
                    int need = Mathf.Max(1, GS.PlanchaMasks);
                    if (pd.healthBlue < need) { BorrowedLightMod.Instance.Log($"Pale Plancha: needs {need} lifeblood masks ({pd.healthBlue} carried)"); return; }
                    StartCharge(h);
                    break;
                case Phase.Charge:
                    Hold(h);
                    t += Time.deltaTime;
                    HoldPose(h);
                    if (!charged && t >= ChargeTime()) Charged(h);
                    if (!combo)
                    {
                        if (charged) Dive(h);
                        else Stop("let go before it was charged", true);
                    }
                    break;
                case Phase.Dive:
                    t += Time.deltaTime;
                    Fall(h);
                    break;
                case Phase.Bounce:
                    t += Time.deltaTime;
                    BounceStep(h);
                    break;
            }
        }

        /// <summary>Crystal Heart's own charge time (its machine's "Charge Time", logged at 0.8), else the setting.</summary>
        /// <summary>
        /// 0.9.271 (user): the finishing move: begun while Shell in a Cell's Hollow Knight is held in Hornet's
        /// threads. Twice the charge, twice the slow motion at half its speed, and the arena dark all round.
        /// </summary>
        private static bool finisher;

        // 0.9.276 (user): the blackout starts as Hornet yells and holds him, not at the charge: one dark for the
        // whole hold, ended by the knockout's hit or by him breaking free.
        private static PlanchaVignette arenaDark;
        private static bool slowEarly, impacted;
        // 0.9.277: physics steps shortened with the slow motion (else the Knight moves in 0.6-unit jumps and
        // his drawn picture trails his body), put back after; savedFixed is the game's own step.
        private static float savedFixed;
        private static int slowing;

        // 0.9.278 (user): the dark in two steps: ShellCellBlackoutHoldShare of it as Hornet yells and holds him
        // (over ShellCellBlackoutHoldFade), the rest, ShellCellBlackoutChargeShare, as the Knight charges the
        // Plancha (over ShellCellBlackoutChargeFade); the two together are the whole ShellCellFinisherDark.
        // The light round the Knight grows only with the charge.
        private static float HoldDark => Mathf.Clamp01(GS.ShellCellBlackoutHoldShare);
        private static float FullDark => Mathf.Clamp01(GS.ShellCellBlackoutHoldShare + GS.ShellCellBlackoutChargeShare);

        internal static void BlackoutStart(GameObject boss)
        {
            if (HeroController.instance == null) return;
            if (arenaDark == null) arenaDark = PlanchaVignette.Arena(HeroController.instance, boss);
            arenaDark.Level(HoldDark, GS.ShellCellBlackoutHoldFade);
        }

        /// <summary>The finisher's charge begun (on) or given up while he's still held (off): the second step of the dark and of the choir.</summary>
        private static void FinisherCharge(bool on)
        {
            if (on && arenaDark == null) BlackoutStart(Challenges.HollowKnightBoss.HeldBoss);
            if (arenaDark != null)
            {
                arenaDark.Level(on ? FullDark : HoldDark, GS.ShellCellBlackoutChargeFade);
                arenaDark.GlowTo(on ? 1f : 0f, on ? ChargeTime() : 0.35f);
            }
            Challenges.ShellInACell.ChoirCharge(on);
        }

        internal static void BlackoutEnd()
        {
            if (arenaDark != null) { arenaDark.Off(); arenaDark = null; }
        }

        private static float ChargeTime() => BaseChargeTime() * (finisher ? Mathf.Max(0.1f, GS.ShellCellFinisherCharge) : 1f);

        private static float BaseChargeTime()
        {
            HeroController h = HeroController.instance;
            PlayMakerFSM sd = h != null ? h.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Superdash") : null;
            HutongGames.PlayMaker.FsmFloat ct = sd != null ? sd.FsmVariables.FindFsmFloat("Charge Time") : null;
            return ct != null && ct.Value > 0.1f ? ct.Value : Mathf.Max(0.1f, GS.PlanchaChargeTime);
        }

        private void StartCharge(HeroController h)
        {
            hero = h;
            phase = Phase.Charge;
            t = 0f;
            charged = false;
            h.RelinquishControl();
            h.StopAnimationControl();
            h.AffectedByGravity(false);
            holdPosed = false;
            // 0.9.257: the Heart Piece pose gets there through its own first frames (upright, bowing, curled,
            // arms opening), as the game's pickup does, from any airborne frame; the others through the crouch.
            tk2dSpriteAnimationClip intro = GS.PlanchaPose == "Heart Piece" ? Sequence(h, "Plancha Intro", "Collect Heart Piece", new[] { 0, 1, 2, 3 }, GS.PlanchaIntroFps) : null;
            if (intro != null) { tk2dSpriteAnimator ia = h.GetComponent<tk2dSpriteAnimator>(); ia.Play(intro); ia.ClipFps = intro.fps; introClip = intro.name; }
            else { Play(h, "Quake Antic"); introClip = "Quake Antic"; }
            finisher = Challenges.HollowKnightBoss.HeldBoss != null;
            slowEarly = impacted = false;
            aura = PlanchaAura.On(h, ChargeTime());
            vignette = finisher ? null : PlanchaVignette.On(h, ChargeTime());
            if (finisher) FinisherCharge(true);
            SpotlightSound();
            BorrowedLightMod.Instance.Log($"Pale Plancha: winding up ({PlayerData.instance.healthBlue} lifeblood, {ChargeTime():0.00}s to charge){(finisher ? "; the finisher: the Hollow Knight is held" : "")}");
        }

        private static void Hold(HeroController h)
        {
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
        }

        private void Charged(HeroController h)
        {
            charged = true;
            if (aura != null) aura.Ready();
            // 0.9.257: in the Heart Piece pose, its own burst of light (frames 4-5) marks the charge, then the loop again.
            if (GS.PlanchaPose == "Heart Piece")
            {
                tk2dSpriteAnimationClip burst = Sequence(h, "Plancha Burst", "Collect Heart Piece", new[] { 4, 5 }, GS.PlanchaIntroFps);
                if (burst != null) { tk2dSpriteAnimator ba = h.GetComponent<tk2dSpriteAnimator>(); ba.Play(burst); ba.ClipFps = burst.fps; introClip = burst.name; holdPosed = false; }
            }
            if (vignette != null) vignette.Ready();
            SpriteFlash flash = h.GetComponent<SpriteFlash>();
            if (flash != null) flash.flashWhiteQuick();
            AudioClip ding = typeof(HeroController).GetField("nailArtChargeComplete", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.GetValue(h) as AudioClip;
            if (ding != null) Sfx.Play(ding, 0.9f);
            BorrowedLightMod.Instance.Log("Pale Plancha: charged");
        }

        // ---------------------------------------------------------------- the drop

        private void Dive(HeroController h)
        {
            int cost = Mathf.Max(0, GS.PlanchaCost);
            int wild = 0;
            for (int i = 0; i < cost && PlayerData.instance.healthBlue > 0; i++) if (ShellLifeblood.SpendForGrenade()) wild++;
            phase = Phase.Dive;
            t = 0f;
            readyAt = Time.time + Mathf.Max(0f, GS.PlanchaCooldown);
            h.cState.invulnerable = true;
            if (aura != null) { aura.Off(); aura = null; }
            if (vignette != null && !finisher) { vignette.Off(); vignette = null; }
            // The tip-over (0.9.255, from the Knight's frames drawn by ClipDump): the Vengeful Spirit
            // pickup's own fling, "Collect Magical 3" frames 1, 5, 6, 7, 8 (flung upright, laid out flat
            // head-back, tipping head-down), which leads straight into "Collect Magical Fall" as it does in
            // the game. The 0.9.253 turning copy is the fallback if those frames aren't there.
            tipDuration = Mathf.Max(0.05f, GS.PlanchaTipTime);
            tk2dSpriteAnimationClip fling = GS.PlanchaTipClip ? Sequence(h, "Plancha Fling", "Collect Magical 3", new[] { 1, 5, 6, 7, 8 }, GS.PlanchaTipFps) : null;
            if (fling != null)
            {
                tk2dSpriteAnimator anim = h.GetComponent<tk2dSpriteAnimator>();
                anim.Play(fling);
                anim.ClipFps = fling.fps;
                tipDuration = fling.frames.Length / Mathf.Max(1f, fling.fps);
            }
            else tilt = PlanchaTilt.On(h);
            tipping = true;
            BorrowedLightMod.Instance.Log($"Pale Plancha: off they drop ({cost} lifeblood spent, {wild} wild; {PlayerData.instance.healthBlue} left)");
        }

        private bool tipping;
        private float tipDuration = 0.18f;
        private bool holdPosed;
        private string introClip = "Quake Antic";

        /// <summary>
        /// The held pose (0.9.256): once the wind-up's crouch ("Quake Antic") has played, the Knight
        /// holds one of the poses whose cloak moves, looped (<see cref="GlobalSettings.PlanchaPose"/>):
        /// "Roar Lock" braced with the cloak streaming (frames 3-5), "Heart Piece" arms flung out with the
        /// cloak flared (Collect Heart Piece 6-8, a taunt to the crowd), "Wall Slide" looking down with
        /// the cloak lifting (0-3), or "Crouch" (the crouch held still, as before).
        /// </summary>
        private void HoldPose(HeroController h)
        {
            if (holdPosed) return;
            tk2dSpriteAnimator a = h.GetComponent<tk2dSpriteAnimator>();
            if (a == null || (a.Playing && a.CurrentClip != null && a.CurrentClip.name == introClip)) return;
            holdPosed = true;
            tk2dSpriteAnimationClip pose = HoldClip(h, GS.PlanchaPose);
            if (pose == null) return;
            a.Play(pose);
            a.ClipFps = pose.fps;
        }

        internal static readonly string[] HoldPoses = { "Roar Lock", "Heart Piece", "Wall Slide", "Crouch" };

        private static tk2dSpriteAnimationClip HoldClip(HeroController h, string which)
        {
            switch (which)
            {
                case "Roar Lock": return Sequence(h, "Plancha Hold", "Roar Lock", new[] { 3, 4, 5 }, GS.PlanchaHoldFps, true);
                case "Heart Piece": return Sequence(h, "Plancha Hold", "Collect Heart Piece", new[] { 6, 7, 8 }, GS.PlanchaHoldFps, true);
                case "Wall Slide": return Sequence(h, "Plancha Hold", "Wall Slide", new[] { 0, 1, 2, 3 }, GS.PlanchaHoldFps, true);
                default: return null;
            }
        }

        /// <summary>
        /// A clip of the Knight's own made from some frames of one of theirs (0.9.255), played Once at fps.
        /// Null if the clip or any of the frames isn't there.
        /// </summary>
        internal static tk2dSpriteAnimationClip Sequence(HeroController h, string name, string from, int[] frames, float fps, bool loop = false)
        {
            tk2dSpriteAnimator a = h != null ? h.GetComponent<tk2dSpriteAnimator>() : null;
            tk2dSpriteAnimationClip src = a != null && a.Library != null ? a.Library.GetClipByName(from) : null;
            if (src == null || src.frames == null || frames.Any(i => i < 0 || i >= src.frames.Length)) return null;
            return new tk2dSpriteAnimationClip
            {
                name = name,
                fps = Mathf.Max(1f, fps),
                wrapMode = loop ? tk2dSpriteAnimationClip.WrapMode.Loop : tk2dSpriteAnimationClip.WrapMode.Once,
                frames = frames.Select(i => src.frames[i]).ToArray(),
            };
        }

        private void Fall(HeroController h)
        {
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            Collider2D body = h.GetComponent<Collider2D>();
            float speed = Mathf.Max(5f, GS.PlanchaFallSpeed);
            // A little hop up as they tip over, easing into the full drop (no jump from still to 30).
            float k = Mathf.Clamp01(t / Mathf.Max(0.05f, tipDuration));
            float hop = Mathf.Max(0f, GS.PlanchaHop);
            float vy = k < 1f ? hop - (hop + speed) * k * k : -speed;
            if (rb != null) rb.velocity = new Vector2(0f, vy);
            if (tipping)
            {
                // 0.9.254: toward the Knight's back, as the fall clip is drawn (head behind them; 0.9.253 turned it forward).
                if (tilt != null) tilt.Angle = -Mathf.Max(0f, GS.PlanchaTipAngle) * Mathf.SmoothStep(0f, 1f, k);
                if (k >= 1f)
                {
                    tipping = false;
                    if (tilt != null) { tilt.Off(); tilt = null; }
                    Play(h, "Collect Magical Fall");
                    tk2dSpriteAnimator anim = h.GetComponent<tk2dSpriteAnimator>();
                    if (anim != null) anim.ClipFps = Mathf.Max(1f, GS.PlanchaFallLoopFps);
                }
            }
            if (body == null) { Stop("the Knight has no body", false); return; }
            if (vy > 0f) return;   // still rising in the hop

            // What's under the Knight, this frame's fall ahead: a foe first, then the floor.
            Bounds b = body.bounds;
            // 0.9.277 (user: bouncing too early again, since the slow motion now starts before the impact):
            // the drawn Knight trails his physics body between steps, so his back is struck where the picture
            // is, not the body.
            float lag = rb != null ? h.transform.position.y - rb.position.y : 0f;
            b.center = new Vector3(b.center.x, b.center.y + lag, b.center.z);
            float reach = speed * Time.deltaTime + 0.15f;
            string scene = GameManager.instance.sceneName;
            // 0.9.271 (user): the held Hollow Knight is struck on his back, not where his small collapse
            // collider let the Knight fall to (nearly the floor in 0.9.270).
            bool heldNow = Challenges.HollowKnightBoss.HeldBack(out float bx0, out float bx1, out float backY, out HealthManager held);
            bool overBack = heldNow && b.center.x >= bx0 && b.center.x <= bx1;
            // 0.9.276 (user): the slow motion starts ShellCellSlowLead (0.2 s of the fall) before the impact, so
            // the impact itself is in slow motion; it then lasts its time from the impact.
            if (overBack && !slowEarly && b.min.y - backY <= speed * Mathf.Max(0f, GS.ShellCellSlowLead))
            {
                slowEarly = true;
                StartCoroutine(SlowMotion(true, true));
            }
            if (overBack && b.min.y - reach <= backY)
            {
                Splash(h, held, $"on his back, at y {backY:0.0}; the Knight's foot at {b.min.y:0.00}, x {b.center.x:0.0} in {bx0:0.0}..{bx1:0.0}");
                return;
            }
            HealthManager foe = null;
            Collider2D struck = null;
            foreach (RaycastHit2D hit in Physics2D.BoxCastAll(new Vector2(b.center.x, b.min.y + 0.2f), new Vector2(b.size.x * 1.2f, 0.3f), 0f, Vector2.down, reach))
            {
                HealthManager hm = hit.collider != null ? LiveFoe(hit.collider, scene) : null;
                // 0.9.278 (user: still bouncing well above him): held, his colliders (with Hornet's, the
                // height of her head) aren't struck above his back; the Knight goes on down.
                if (hm != null && heldNow && hm == held && b.min.y - reach > backY) continue;
                if (hm != null) { foe = hm; struck = hit.collider; break; }
            }
            if (foe != null) { Splash(h, foe, $"under the Knight, its {(struck.gameObject == foe.gameObject ? "body" : struck.gameObject.name)}; the Knight's foot {b.min.y:0.00}, its top {struck.bounds.max.y:0.00}"); return; }
            RaycastHit2D floor = Physics2D.BoxCast(new Vector2(b.center.x, b.min.y + 0.2f), new Vector2(b.size.x * 0.9f, 0.3f), 0f, Vector2.down, reach, 1 << 8);
            if ((floor.collider != null && !floor.collider.isTrigger) || t > 4f)
            {
                // 0.9.253: a foe the Knight lands beside or half on (a tiktik on a ledge's corner) counts:
                // anything touching a box round their feet a little wider than they are.
                foreach (Collider2D c in Physics2D.OverlapBoxAll(new Vector2(b.center.x, b.min.y + 0.1f), new Vector2(b.size.x * Mathf.Max(1f, GS.PlanchaLandReach), b.size.y * 0.8f + 0.4f), 0f))
                {
                    HealthManager hm = LiveFoe(c, scene);
                    if (hm != null) { Splash(h, hm, $"beside the Knight on landing, its {(c.gameObject == hm.gameObject ? "body" : c.gameObject.name)}"); return; }
                }
                if (vignette != null) { vignette.Off(); vignette = null; }
                if (finisher) FinisherCharge(false);
                finisher = false;
                impacted = true;   // an early slow motion ends from here too
                StartCoroutine(Flop(h, floor.collider != null ? floor.point.y : (float?)null));
            }
        }

        /// <summary>
        /// 0.9.284 (user: bouncing off ordinary foes too soon, and too far to the sides): only the foe's body
        /// counts, its own collider or one on the Enemies layer (11). Its sensing boxes (a Sentry's or Moss
        /// Knight's "… Range", hero detectors), children bigger than the foe, were being landed on.
        /// </summary>
        private static HealthManager LiveFoe(Collider2D c, string scene)
        {
            HealthManager hm = c.GetComponentInParent<HealthManager>();
            if (hm == null || hm.isDead || !hm.gameObject.activeInHierarchy || !SceneObjects.IsLiveFoe(hm.gameObject, scene)) return null;
            if (c.gameObject == hm.gameObject) return hm;
            if (c.gameObject.layer != 11) return null;
            string n = c.gameObject.name;
            if (n.IndexOf("Range", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Detect", System.StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Alert", System.StringComparison.OrdinalIgnoreCase) >= 0) return null;
            return hm;
        }

        // ---------------------------------------------------------------- a hit

        private void Splash(HeroController h, HealthManager foe, string how)
        {
            if (tilt != null) { tilt.Off(); tilt = null; }
            tipping = false;
            int damage = Mathf.Max(1, Mathf.RoundToInt((PlayerData.instance != null ? PlayerData.instance.nailDamage : 5) * Mathf.Max(0f, GS.PlanchaNailMultiple)));
            // 0.9.256: the dev setting PlanchaKnockoutAnyFoe makes any foe's last blow a knockout, for testing.
            bool knockout = foe.hp <= damage && (GS.PlanchaKnockoutAnyFoe || Guardians.GuardianTracker.IsFinalBlow(foe));
            // 0.9.269 (Shell in a Cell, piece 4): the Hollow Knight held in Hornet's threads is knocked out by it,
            // whatever his health, and not killed: he isn't hit, and the arena's ending takes over.
            if (Challenges.HollowKnightBoss.IsHeld(foe.gameObject))
            {
                LifeseedGrenade.ShakeLoose(foe, "the Pale Plancha");
                Impact(h, true);
                impacted = true;
                if (!slowEarly) StartCoroutine(SlowMotion(true, false));
                if (vignette != null) { vignette.Off(); vignette = null; }
                BlackoutEnd();
                finisher = false;
                BorrowedLightMod.Instance.Log($"Pale Plancha: landed on {foe.gameObject.name} ({how}) held in Hornet's threads: KNOCKOUT (not hit; {foe.hp} hp left)");
                Knockout();
                Challenges.ShellInACell.KnockedOut(foe.gameObject);
            }
            else Hit(h, foe, how, damage, knockout);
            // Off the foe backwards, unhurt, facing it, and in control again once on the ground.
            BounceOff(h, foe);
        }

        private void Hit(HeroController h, HealthManager foe, string how, int damage, bool knockout)
        {
            int loose = LifeseedGrenade.ShakeLoose(foe, "the Pale Plancha");
            bool stun = false;
            if (!knockout && (!stunnedAt.TryGetValue(foe, out float last) || Time.time - last >= Mathf.Max(0f, GS.PlanchaStunCooldown)))
            {
                stun = true;
                stunnedAt[foe] = Time.time;
            }
            foe.Hit(new HitInstance
            {
                Source = h.gameObject,
                AttackType = AttackTypes.Generic,
                DamageDealt = damage,
                Multiplier = 1f,
                MagnitudeMultiplier = 1.5f,
                Direction = 270f,
                IgnoreInvulnerable = false,
            });
            if (stun && foe != null && !foe.isDead) SageLightningArts.Stunned.Hold(foe, Mathf.Max(0.1f, GS.PlanchaStunSeconds), null);
            Impact(h, true);
            impacted = true;
            if (!slowEarly) StartCoroutine(SlowMotion(false, false));
            BorrowedLightMod.Instance.Log($"Pale Plancha: landed on {foe.gameObject.name} ({how}) for {damage}; {loose} lifeseed(s) shaken loose; " +
                $"{(knockout ? "KNOCKOUT" : stun ? $"stunned {GS.PlanchaStunSeconds:0.0}s" : $"not stunned (stunned {Time.time - stunnedAt[foe]:0.0}s ago)")}");
            if (knockout) Knockout();
        }

        private void BounceOff(HeroController h, HealthManager foe)
        {
            if (vignette != null) { vignette.Off(); vignette = null; }
            finisher = false;
            Collider2D foeBody = foe.GetComponent<Collider2D>();
            float foeX = foeBody != null ? foeBody.bounds.center.x : foe.transform.position.x;
            float dx = h.transform.position.x - foeX;
            bounceDir = Mathf.Abs(dx) > 0.1f ? (dx > 0f ? 1 : -1) : (h.cState.facingRight ? -1 : 1);
            if (bounceDir > 0) h.FaceLeft(); else h.FaceRight();
            phase = Phase.Bounce;
            t = 0f;
            h.cState.invulnerable = true;
            shieldUntil = float.MaxValue;   // until the landing, then PlanchaLandShield more
            h.AffectedByGravity(true);
            // 0.9.255: off the foe through the fling's frames backwards (laid out, then up), then airborne.
            tk2dSpriteAnimationClip spring = GS.PlanchaTipClip ? Sequence(h, "Plancha Spring", "Collect Magical 3", new[] { 8, 7, 6, 5, 1 }, GS.PlanchaTipFps) : null;
            if (spring != null) { tk2dSpriteAnimator sa = h.GetComponent<tk2dSpriteAnimator>(); sa.Play(spring); sa.ClipFps = spring.fps; springing = true; }
            else Play(h, "Airborne");
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = new Vector2(bounceDir * Mathf.Max(0f, GS.PlanchaBounceBack), Mathf.Max(0f, GS.PlanchaBounce));
        }

        private bool springing;

        /// <summary>The bounce off a foe: no control until the Knight is back on the ground (or 2 s pass), facing the foe.</summary>
        private void BounceStep(HeroController h)
        {
            if (springing)
            {
                tk2dSpriteAnimator sa = h.GetComponent<tk2dSpriteAnimator>();
                if (sa == null || !sa.Playing || sa.CurrentClip == null || sa.CurrentClip.name != "Plancha Spring") { springing = false; Play(h, "Airborne"); }
            }
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            Collider2D body = h.GetComponent<Collider2D>();
            if (rb == null || body == null || t > 2f) { Landed(h, "time"); return; }
            if (rb.velocity.y > 0.1f || t < 0.1f) return;
            Bounds b = body.bounds;
            RaycastHit2D floor = Physics2D.BoxCast(new Vector2(b.center.x, b.min.y + 0.2f), new Vector2(b.size.x * 0.9f, 0.3f), 0f, Vector2.down, Mathf.Abs(rb.velocity.y) * Time.deltaTime + 0.15f, 1 << 8);
            if (floor.collider != null && !floor.collider.isTrigger) Landed(h, "the ground");
        }

        private void Landed(HeroController h, string how)
        {
            springing = false;
            phase = Phase.Idle;
            shieldUntil = Time.time + Mathf.Max(0f, GS.PlanchaLandShield);
            h.cState.invulnerable = true;
            h.AffectedByGravity(true);
            h.StartAnimationControl();
            h.RegainControl();
            BorrowedLightMod.Instance.Log($"Pale Plancha: back down after the bounce ({how}, {t:0.00}s), facing {(h.cState.facingRight ? "right" : "left")}; unhurt {GS.PlanchaLandShield:0.0}s more");
        }

        /// <summary>0.4 s (real time) of slow motion, the sound muffled through a low-pass on the listener.</summary>
        private static IEnumerator SlowMotion(bool finish, bool untilImpact)
        {
            // 0.9.271 (user): the finisher's slow motion lasts twice as long at half the speed.
            float slow = Mathf.Clamp(GS.PlanchaSlowScale * (finish ? Mathf.Max(0.05f, GS.ShellCellFinisherSlowScale) : 1f), 0.02f, 1f);
            float seconds = Mathf.Max(0f, GS.PlanchaSlowSeconds) * (finish ? Mathf.Max(0f, GS.ShellCellFinisherSlowLength) : 1f);
            AudioListener ear = FindObjectOfType<AudioListener>();
            AudioLowPassFilter muffle = null;
            if (ear != null)
            {
                muffle = ear.gameObject.GetComponent<AudioLowPassFilter>() ?? ear.gameObject.AddComponent<AudioLowPassFilter>();
                muffle.enabled = true;
                muffle.cutoffFrequency = Mathf.Max(100f, GS.PlanchaMuffleHz);
            }
            Time.timeScale = slow;
            if (finish) PlanchaZoom.Begin();
            if (slowing++ == 0) savedFixed = Time.fixedDeltaTime;
            Time.fixedDeltaTime = savedFixed * slow;
            if (untilImpact)
                for (float waited = 0f; !impacted && waited < 3f; waited += Time.unscaledDeltaTime) yield return null;
            yield return new WaitForSecondsRealtime(seconds);
            if (Mathf.Approximately(Time.timeScale, slow)) Time.timeScale = 1f;   // a pause meanwhile set its own
            if (--slowing <= 0) { slowing = 0; Time.fixedDeltaTime = savedFixed; }
            if (finish) PlanchaZoom.End();
            if (muffle != null) Destroy(muffle);
        }

        // ---------------------------------------------------------------- a miss

        private IEnumerator Flop(HeroController h, float? floorY)
        {
            phase = Phase.Floor;
            // The impact itself never hurts (0.9.253): a moment's grace, then open to blows while they lie there.
            h.cState.invulnerable = true;
            shieldUntil = Time.time + Mathf.Max(0f, GS.PlanchaFlopGrace);
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
            Impact(h, false);
            try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent("AverageShake"); } catch { }
            // The landing and lying clips are drawn with the head on the other side from the fall's
            // (as in Stumble 0.4): turn the Knight round so the head stays where it was.
            // 0.9.254 (from the 0.9.253 video): the fall and its landing frames are drawn with the head
            // behind the Knight, the lying and rising ones with it in front, so the turn comes between them.
            BorrowedLightMod.Instance.Log($"Pale Plancha: missed; flat on the floor{(GS.PlanchaFlipOnLand ? " (turning round as they lie flat, so the head stays on its side)" : "")}");
            float land = Play(h, "Collect Magical Land");
            yield return Wait(Mathf.Max(0.1f, land));
            if (GS.PlanchaFlipOnLand) { if (h.cState.facingRight) h.FaceLeft(); else h.FaceRight(); }
            Play(h, "Prostrate");
            yield return Wait(Mathf.Max(0f, GS.PlanchaFloorTime));
            if (phase != Phase.Floor) yield break;
            tk2dSpriteAnimator anim = h.GetComponent<tk2dSpriteAnimator>();
            float rise = Play(h, "Prostrate Rise", Mathf.Max(0.5f, GS.PlanchaRiseSpeed));
            yield return Wait(Mathf.Max(0.2f, rise));
            if (phase != Phase.Floor) yield break;
            if (anim != null && anim.CurrentClip != null) anim.ClipFps = anim.CurrentClip.fps;
            phase = Phase.Idle;
            h.AffectedByGravity(true);
            h.StartAnimationControl();
            h.RegainControl();
            BorrowedLightMod.Instance.Log("Pale Plancha: back on their feet");
        }

        private IEnumerator Wait(float seconds)
        {
            float w = 0f;
            while (w < seconds && phase == Phase.Floor) { w += Time.deltaTime; yield return null; }
        }

        // ---------------------------------------------------------------- the knockout

        private static void Knockout()
        {
            AudioClip bell = Hub.ShellScouts.BellHit;
            int rings = Mathf.Max(1, GS.PlanchaBellRings);
            if (bell != null && instance != null) instance.StartCoroutine(Rings(bell, rings));
            KnockoutCard.Show();
            BorrowedLightMod.Instance.Log($"Pale Plancha: KNOCKOUT! (the bell {(bell != null ? $"{bell.name}, rung {rings} times {GS.PlanchaBellGap:0.00}s apart" : "not loaded")})");
        }

        /// <summary>
        /// The bell rung again and again (0.9.257, the user's ask: seven rings about 0.3 s apart, like a
        /// ring bell calling the fight), in real time so the hit's slow motion doesn't stretch it.
        /// </summary>
        private static IEnumerator Rings(AudioClip bell, int rings)
        {
            for (int i = 0; i < rings; i++)
            {
                // 0.9.258: tuned to a boxing bell (the user's reference): bell_hit at 0.75 rang ~1494 Hz with
                // overtones at 1.83x, 2.80x and 3.82x, the boxing bell 1272 Hz at 1.77x, 2.64x, 3.60x: the same
                // kind of bell, ~3 semitones high and brighter. PlanchaBellTone 0.62 brings it down; the low-pass
                // tames the top, where the boxing bell's loudest is its second partial, not its fourth or fifth.
                Sfx.PlayPitched(bell, Mathf.Clamp01(GS.PlanchaBellVolume), Mathf.Clamp(GS.PlanchaBellTone, 0.3f, 2f), 0f, Mathf.Max(0f, GS.PlanchaBellLowPass));
                yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, GS.PlanchaBellGap));
            }
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Plays one of the Knight's clips; returns how long it lasts once (0 if it isn't there).</summary>
        private static float Play(HeroController h, string clip, float speed = 1f)
        {
            tk2dSpriteAnimator a = h.GetComponent<tk2dSpriteAnimator>();
            tk2dSpriteAnimationClip c = a != null ? a.GetClipByName(clip) : null;
            if (c == null) { BorrowedLightMod.Instance.Log($"Pale Plancha: the Knight has no clip \"{clip}\""); return 0f; }
            a.Play(c);
            a.ClipFps = c.fps * speed;
            return c.frames != null && c.fps > 0f ? c.frames.Length / (c.fps * speed) : 0f;
        }

        private static AudioClip spotlightClip;
        private static string spotlightLooked;

        /// <summary>A sound for the spotlight coming up (0.9.255), any loaded clip by name (<see cref="GlobalSettings.PlanchaSpotlightSound"/>; none by default).</summary>
        private static void SpotlightSound()
        {
            string want = GS.PlanchaSpotlightSound;
            if (string.IsNullOrEmpty(want)) return;
            if (spotlightLooked != want)
            {
                spotlightLooked = want;
                spotlightClip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == want);
                BorrowedLightMod.Instance.Log($"Pale Plancha: the spotlight's sound {want}: {(spotlightClip != null ? $"found ({spotlightClip.length:0.0}s)" : "not loaded (only clips already loaded can be used)")}");
            }
            if (spotlightClip != null) Sfx.Play(spotlightClip, Mathf.Clamp01(GS.PlanchaSpotlightVolume));
        }

        private static AudioClip quakeLand;
        private static bool lookedForQuake;

        /// <summary>
        /// The landing's sound, loud: the hard landing and Desolate Dive's own impact together, both
        /// played louder than full (<see cref="GlobalSettings.PlanchaImpactGain"/>), a touch deeper on a foe.
        /// </summary>
        private static void Impact(HeroController h, bool onFoe)
        {
            if (onFoe) DeathSound(h);
            HeroAudioController ac = h.GetComponent<HeroAudioController>();
            AudioClip thud = ac != null && ac.hardLanding != null ? ac.hardLanding.clip : null;
            float gain = Mathf.Max(0f, GS.PlanchaImpactGain);
            Sfx.PlayLoud(thud, gain, onFoe ? 0.75f : 0.85f);
            Sfx.PlayLoud(QuakeLand(h), gain * (onFoe ? 0.9f : 0.75f), onFoe ? 0.85f : 1f);
            try { (typeof(GameCameras).GetField("cameraShakeFSM")?.GetValue(GameCameras.instance) as PlayMakerFSM)?.SendEvent(onFoe ? "BigShake" : "AverageShake"); } catch { }
        }

        private static AudioClip deathClip;
        private static bool lookedForDeath;

        /// <summary>
        /// 0.9.273 (user): the Knight's own moment-of-death sound (PlanchaDeathSound, "hero_death_v2", from the
        /// Hero Death prefab's machines; not the soul drain after it) on every landing on a foe. It's played
        /// past the listener's low-pass (bypassListenerEffects), so the slow motion's muffle doesn't touch it.
        /// </summary>
        private static void DeathSound(HeroController h)
        {
            if (!lookedForDeath)
            {
                lookedForDeath = true;
                GameObject prefab = h.heroDeathPrefab;
                List<AudioClip> clips = prefab == null ? new List<AudioClip>() : ShadeAllyBody.FsmValues(prefab).Select(v => v.value).OfType<AudioClip>().Where(c => c != null).Distinct().ToList();
                foreach (AudioSource s in prefab != null ? prefab.GetComponentsInChildren<AudioSource>(true) : new AudioSource[0]) if (s.clip != null && !clips.Contains(s.clip)) clips.Add(s.clip);
                deathClip = clips.FirstOrDefault(c => c.name == GS.PlanchaDeathSound) ?? clips.FirstOrDefault(c => c.name.Contains(GS.PlanchaDeathSound ?? "hero_death_v2"));
                BorrowedLightMod.Instance.Log($"Pale Plancha: the Knight's death sound {deathClip?.name ?? "not found"} (the Hero Death prefab's clips: {(clips.Count > 0 ? string.Join(", ", clips.Select(c => c.name).ToArray()) : "none")})");
            }
            if (deathClip == null || string.IsNullOrEmpty(GS.PlanchaDeathSound)) return;
            var go = new GameObject("BorrowedLight Plancha Death Sound");
            go.transform.position = h.transform.position;
            AudioSource src = go.AddComponent<AudioSource>();
            AudioSource heroSrc = h.GetComponent<AudioSource>();
            if (heroSrc != null) src.outputAudioMixerGroup = heroSrc.outputAudioMixerGroup;
            src.bypassListenerEffects = true;
            src.spatialBlend = 0f;
            src.volume = Mathf.Clamp01(GS.PlanchaDeathVolume);
            src.PlayOneShot(deathClip);
            Destroy(go, deathClip.length + 0.5f);
        }

        /// <summary>The dive's landing sound, from the Knight's "Spell Control" machine (its "Q… Land" states).</summary>
        private static AudioClip QuakeLand(HeroController h)
        {
            if (quakeLand != null || lookedForQuake) return quakeLand;
            lookedForQuake = true;
            var found = new List<string>();
            foreach (PlayMakerFSM f in h.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                if (f.FsmName != "Spell Control") continue;
                foreach (HutongGames.PlayMaker.FsmState st in f.FsmStates)
                {
                    if (!st.Name.Contains("Land") || !st.Name.StartsWith("Q")) continue;
                    foreach (HutongGames.PlayMaker.FsmStateAction a in st.Actions)
                        foreach (AudioClip c in ClipsIn(a))
                        {
                            found.Add($"{st.Name}: {c.name}");
                            if (quakeLand == null) quakeLand = c;
                        }
                }
            }
            BorrowedLightMod.Instance.Log($"Pale Plancha: the dive's landing sounds: {(found.Count == 0 ? "none found" : string.Join(", ", found.ToArray()))}");
            return quakeLand;
        }

        private static IEnumerable<AudioClip> ClipsIn(HutongGames.PlayMaker.FsmStateAction action)
        {
            foreach (System.Reflection.FieldInfo f in action.GetType().GetFields())
            {
                object v;
                try { v = f.GetValue(action); } catch { continue; }
                switch (v)
                {
                    case AudioClip c when c != null: yield return c; break;
                    case HutongGames.PlayMaker.FsmObject fo when fo.Value is AudioClip fc: yield return fc; break;
                    case HutongGames.PlayMaker.FsmObject[] arr: foreach (var o in arr) if (o?.Value is AudioClip ac) yield return ac; break;
                    case AudioClip[] carr: foreach (AudioClip c in carr) if (c != null) yield return c; break;
                }
            }
        }

        /// <summary>Called off (or cut short): the Knight as they were, in control, with gravity.</summary>
        private void Stop(string why, bool log)
        {
            HeroController h = hero != null ? hero : HeroController.instance;
            Phase was = phase;
            phase = Phase.Idle;
            tipping = false;
            springing = false;
            shieldUntil = 0f;
            if (aura != null) { aura.Off(); aura = null; }
            if (vignette != null) { vignette.Off(); vignette = null; }
            if (finisher) FinisherCharge(false);
            finisher = false;
            if (tilt != null) { tilt.Off(); tilt = null; }
            if (h != null)
            {
                h.cState.invulnerable = false;
                h.AffectedByGravity(true);
                if (!h.cState.dead)
                {
                    tk2dSpriteAnimator a = h.GetComponent<tk2dSpriteAnimator>();
                    if (a != null && a.CurrentClip != null) a.ClipFps = a.CurrentClip.fps;
                    h.StartAnimationControl();
                    h.RegainControl();
                }
            }
            if (log || was != Phase.Charge) BorrowedLightMod.Instance.Log($"Pale Plancha: called off in {was} ({why})");
        }
    }

    /// <summary>The Pale Plancha on the HUD: the luchador mask, dim with the seconds left while it recharges, or while there's too little lifeblood.</summary>
    internal sealed class PlanchaHud : MonoBehaviour
    {
        private CanvasGroup group;
        private Image icon;
        private Text count;
        private RectTransform rect, glowRect;
        private Image glow;
        private float breathe;
        private float swell;
        private static Sprite mask;
        private static readonly Color Dim = new Color(0.32f, 0.32f, 0.36f, 0.75f);

        private void Build()
        {
            GameObject canvas = Hud.Canvas("BorrowedLight Pale Plancha HUD", 50, out group);
            // A faint lifeblood-blue light behind the mask, as the game's lifeblood things have (0.9.252).
            var g = new GameObject("Glow", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(canvas.transform, false);
            glowRect = g.GetComponent<RectTransform>();
            glowRect.anchorMin = glowRect.anchorMax = new Vector2(0f, 1f);
            glowRect.pivot = new Vector2(0.5f, 0.5f);
            glow = g.GetComponent<Image>();
            glow.sprite = Hub.SignGlow.Soft();
            glow.raycastTarget = false;
            var go = new GameObject("Luchador Mask", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            float size = Mathf.Max(20f, BorrowedLightMod.GS.PlanchaHudSize);
            rect.sizeDelta = new Vector2(size, size);
            icon = go.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.sprite = Mask();
            count = Hud.Label(rect, "Countdown", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, 36, TextAnchor.MiddleCenter);
            count.rectTransform.sizeDelta = new Vector2(size, size);
        }

        internal static Sprite MaskSprite() => Mask();

        private static Sprite Mask()
        {
            if (mask != null) return mask;
            try
            {
                using (Stream s = typeof(PlanchaHud).Assembly.GetManifestResourceStream("BorrowedLight.Resources.plancha_mask.png"))
                {
                    if (s == null) return null;
                    var bytes = new byte[s.Length];
                    s.Read(bytes, 0, bytes.Length);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.LoadImage(bytes, true);
                    mask = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f);
                }
            }
            catch (System.Exception e) { BorrowedLightMod.Instance.LogWarn($"Pale Plancha: no mask picture: {e.Message}"); }
            return mask;
        }

        private void Update()
        {
            bool want = PalePlancha.Active;
            if (group == null)
            {
                if (!want || !Hud.Playing()) return;
                Build();
            }
            group.alpha = Hud.Visibility(group.alpha, want);
            if (group.alpha == 0f) return;
            float size = Mathf.Max(20f, BorrowedLightMod.GS.PlanchaHudSize);
            // Flush with the HUD's frame, or beside Bulwark's icon when that shows in the same row.
            float x = BorrowedLightMod.GS.PlanchaIconLeft;
            if (ShellRiotShield.Active) x = Mathf.Max(x, BorrowedLightMod.GS.ShellShieldHudLeft + 78f + 12f);
            Vector2 at = new Vector2(x + size / 2f, BorrowedLightMod.GS.PlanchaHudTop - size / 2f);
            rect.anchoredPosition = at;
            glowRect.anchoredPosition = at;
            glowRect.sizeDelta = new Vector2(size * 1.9f, size * 1.9f);
            float left = PalePlancha.SecondsLeft;
            bool enough = PlayerData.instance != null && PlayerData.instance.healthBlue >= Mathf.Max(1, BorrowedLightMod.GS.PlanchaMasks);
            bool ready = left <= 0f && enough;
            icon.color = ready ? Color.white : Dim;
            breathe += Time.unscaledDeltaTime;
            float gk = (ready ? 1f : 0.35f) * (0.8f + 0.2f * Mathf.Sin(breathe * Mathf.PI * 2f / 3f));
            glow.color = new Color(0.45f, 0.75f, 1f, Mathf.Clamp01(BorrowedLightMod.GS.PlanchaIconGlow * gk));
            count.text = left > 0f ? Mathf.CeilToInt(left).ToString() : "";
            if (PalePlancha.JustReady) { PalePlancha.JustReady = false; swell = 1f; }
            swell = Mathf.MoveTowards(swell, 0f, Time.unscaledDeltaTime * 3f);
            rect.localScale = Vector3.one * (1f + 0.3f * Mathf.Sin(swell * Mathf.PI));
            glowRect.localScale = rect.localScale;
        }
    }

    /// <summary>
    /// The light round the Knight while winding up (0.9.252): a soft lifeblood-blue glow behind them
    /// that grows with the charge and, once charged, brightens and pulses, so it's plain the drop is
    /// ready even where LessFlashingLights holds back the game's white flash.
    /// </summary>
    internal sealed class PlanchaAura : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float t, chargeTime, readyAt = -1f, fadeFrom = -1f;
        private static readonly Color Blue = new Color(0.35f, 0.7f, 1f);

        public static PlanchaAura On(HeroController h, float chargeTime)
        {
            if (BorrowedLightMod.GS.PlanchaAuraAlpha <= 0f) return null;
            var go = new GameObject("BorrowedLight Plancha Aura");
            go.transform.SetParent(h.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 0.05f);   // just behind the Knight
            var a = go.AddComponent<PlanchaAura>();
            a.chargeTime = Mathf.Max(0.1f, chargeTime);
            a.sr = go.AddComponent<SpriteRenderer>();
            a.sr.sprite = Hub.SignGlow.Soft();
            Renderer knight = h.GetComponent<Renderer>();
            if (knight != null) { a.sr.sortingLayerID = knight.sortingLayerID; a.sr.sortingOrder = knight.sortingOrder - 1; }
            a.Step();
            return a;
        }

        public void Ready() => readyAt = t;
        public void Off() { if (fadeFrom < 0f) fadeFrom = t; }

        private void Update() { t += Time.deltaTime; Step(); }

        private void Step()
        {
            float peak = BorrowedLightMod.GS.PlanchaAuraAlpha, size = Mathf.Max(0.5f, BorrowedLightMod.GS.PlanchaAuraSize);
            float alpha, scale;
            if (readyAt < 0f)
            {
                float k = Mathf.Clamp01(t / chargeTime);
                alpha = peak * 0.35f * k;
                scale = size * (0.5f + 0.3f * k);
            }
            else
            {
                float since = t - readyAt;
                float pop = Mathf.Clamp01(1f - since / 0.25f);                // a swell as it's charged
                float pulse = 0.8f + 0.2f * Mathf.Sin(since * Mathf.PI * 2f * 2f);
                alpha = peak * Mathf.Max(pulse, pop);
                scale = size * (0.9f + 0.25f * pop + 0.05f * pulse);
            }
            if (fadeFrom >= 0f)
            {
                float f = Mathf.Clamp01(1f - (t - fadeFrom) / 0.15f);
                alpha *= f;
                if (f <= 0f) { Destroy(gameObject); return; }
            }
            // The sprite is 2 units across; undo the Knight's facing flip.
            Vector3 parent = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(scale / 2f / Mathf.Max(0.01f, Mathf.Abs(parent.x)), scale / 2f / Mathf.Max(0.01f, Mathf.Abs(parent.y)), 1f);
            sr.color = new Color(Blue.r, Blue.g, Blue.b, Mathf.Clamp01(alpha));
        }
    }

    /// <summary>
    /// A spotlight on the Knight while winding up (0.9.253; stronger and smooth from 0.9.254): the room
    /// darkened all round them but for a soft pool of light where they hang, built up evenly over the
    /// charge and one second more while the buttons stay held, to PlanchaSpotlight at its darkest. It's a
    /// large sprite in the room (so the HUD stays clear) that follows the Knight, and fades as they drop.
    /// </summary>
    internal sealed class PlanchaVignette : MonoBehaviour
    {
        private static Sprite dark;
        private SpriteRenderer sr;
        private HeroController hero;
        private float t, buildTime, fadeFrom = -1f, fadeStartAlpha;
        private const float Width = 80f;   // units: wider than the view anywhere the Knight stands

        private readonly List<(Renderer r, int order)> raised = new List<(Renderer, int)>();
        private bool arena;
        private SpriteRenderer glow;
        private static Sprite glowSprite;

        /// <summary>A soft warm-white disc, 6 units across, fading out from the middle.</summary>
        private static Sprite Glow()
        {
            if (glowSprite != null) return glowSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) / 2f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;   // 0 middle, 1 edge
                    float a = Mathf.Clamp01(1f - d);
                    px[y * size + x] = new Color(1f, 0.96f, 0.86f, a * a);
                }
            tex.SetPixels(px); tex.Apply();
            glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 6f);
            return glowSprite;
        }

        /// <summary>
        /// 0.9.271 (user): the finisher's darkness, "like a crowd at an actual arena": the whole view dark
        /// (ShellCellFinisherDark), the Knight and the held Hollow Knight (Hornet with him) drawn over it.
        /// </summary>
        public static PlanchaVignette Arena(HeroController h, GameObject boss)
        {
            var go = new GameObject("BorrowedLight Plancha Arena Dark");
            var v = go.AddComponent<PlanchaVignette>();
            v.hero = h;
            v.arena = true;
            v.buildTime = 1f;
            v.sr = go.AddComponent<SpriteRenderer>();
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = new Color(0.01f, 0.01f, 0.035f, 1f);
            tex.SetPixels(px); tex.Apply();
            v.sr.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 1f);
            Renderer knight = h.GetComponent<Renderer>();
            int baseOrder = knight != null ? knight.sortingOrder : 0;
            int order = baseOrder + 20;
            if (knight != null) v.sr.sortingLayerID = knight.sortingLayerID;
            v.sr.sortingOrder = order;
            go.transform.localScale = new Vector3(Width / 4f, Width / 4f, 1f);
            // 0.9.273 (user): a brighter pool of light round the Knight, over the dark and under them.
            if (BorrowedLightMod.GS.PlanchaSpotlightGlow > 0f)
            {
                var glow = new GameObject("Glow");
                glow.transform.SetParent(go.transform, false);
                glow.transform.localScale = Vector3.one * (4f / Width);   // back to world units
                v.glow = glow.AddComponent<SpriteRenderer>();
                v.glow.sprite = Glow();
                v.glow.sortingLayerID = v.sr.sortingLayerID;
                v.glow.sortingOrder = order + 1;
            }
            foreach (GameObject lit in new[] { h.gameObject, boss })
                if (lit != null)
                    foreach (Renderer r in lit.GetComponentsInChildren<Renderer>(true))
                        if (r != null) { v.raised.Add((r, r.sortingOrder)); r.sortingOrder = order + 6 + Mathf.Clamp(r.sortingOrder - baseOrder, -5, 5); }
            v.DimHud();
            v.Step();
            BorrowedLightMod.Instance.Log($"Pale Plancha: the arena goes dark ({BorrowedLightMod.GS.ShellCellFinisherDark:0.00}); {v.raised.Count} picture(s) of the Knight and the Hollow Knight kept in the light");
            return v;
        }

        private void OnDestroy()
        {
            foreach (var (r, order) in raised) if (r != null) r.sortingOrder = order;
            raised.Clear();
            Hud(0f);
            hudSprites.Clear(); hudTk.Clear(); hudText.Clear(); hudGroups.Clear(); hudTkText.Clear(); hudMesh.Clear();
        }

        // 0.9.274 (user: "we're going all in"): the HUD dims with the arena (ShellCellFinisherHud), the game's
        // own HUD pictures and texts and Borrowed Light's overlays alike, and comes back as the dark lifts.
        private readonly List<(SpriteRenderer r, Color c)> hudSprites = new List<(SpriteRenderer, Color)>();
        private readonly List<(tk2dBaseSprite s, Color c)> hudTk = new List<(tk2dBaseSprite, Color)>();
        private readonly List<(TMPro.TMP_Text t, Color c)> hudText = new List<(TMPro.TMP_Text, Color)>();
        private readonly List<(CanvasGroup g, float a)> hudGroups = new List<(CanvasGroup, float)>();
        private readonly List<(tk2dTextMesh t, Color c)> hudTkText = new List<(tk2dTextMesh, Color)>();
        private readonly List<(TextMesh t, Color c)> hudMesh = new List<(TextMesh, Color)>();

        private void DimHud()
        {
            if (BorrowedLightMod.GS.ShellCellFinisherHud <= 0f) return;
            // 0.9.275: the whole HUD camera's pictures (the Geo count wasn't under the HUD canvas, or is a tk2d
            // text mesh), and tk2d and Unity text meshes as well as TextMeshPro.
            Camera hudCam = GameCameras.instance != null ? typeof(GameCameras).GetField("hudCamera")?.GetValue(GameCameras.instance) as Camera : null;
            GameObject hud = hudCam != null ? hudCam.gameObject : GameCameras.instance != null ? typeof(GameCameras).GetField("hudCanvas")?.GetValue(GameCameras.instance) as GameObject : null;
            if (hud != null)
            {
                foreach (SpriteRenderer r in hud.GetComponentsInChildren<SpriteRenderer>()) hudSprites.Add((r, r.color));
                foreach (tk2dBaseSprite s in hud.GetComponentsInChildren<tk2dBaseSprite>()) hudTk.Add((s, s.color));
                foreach (TMPro.TMP_Text t in hud.GetComponentsInChildren<TMPro.TMP_Text>()) hudText.Add((t, t.color));
                foreach (tk2dTextMesh t in hud.GetComponentsInChildren<tk2dTextMesh>()) hudTkText.Add((t, t.color));
                foreach (TextMesh t in hud.GetComponentsInChildren<TextMesh>()) hudMesh.Add((t, t.color));
            }
            foreach (Canvas c in FindObjectsOfType<Canvas>())
            {
                if (c == null || !c.isRootCanvas || !c.name.StartsWith("BorrowedLight") || c.name.Contains("Knockout")) continue;
                CanvasGroup g = c.GetComponent<CanvasGroup>() ?? c.gameObject.AddComponent<CanvasGroup>();
                hudGroups.Add((g, g.alpha));
            }
            BorrowedLightMod.Instance.Log($"Pale Plancha: the HUD dims with the arena ({hudSprites.Count + hudTk.Count} picture(s), {hudText.Count + hudTkText.Count + hudMesh.Count} text(s) ({hudText.Count} TextMeshPro, {hudTkText.Count} tk2d, {hudMesh.Count} TextMesh), {hudGroups.Count} overlay(s){(hud == null ? "; the game's HUD not found" : "")})");
        }

        private void Hud(float k)
        {
            float keep = 1f - Mathf.Clamp01(k);
            foreach (var (r, c) in hudSprites) if (r != null) r.color = new Color(c.r, c.g, c.b, c.a * keep);
            foreach (var (s, c) in hudTk) if (s != null) s.color = new Color(c.r, c.g, c.b, c.a * keep);
            foreach (var (t, c) in hudText) if (t != null) t.color = new Color(c.r, c.g, c.b, c.a * keep);
            foreach (var (g, a) in hudGroups) if (g != null) g.alpha = a * keep;
            foreach (var (t, c) in hudTkText) if (t != null) t.color = new Color(c.r, c.g, c.b, c.a * keep);
            foreach (var (t, c) in hudMesh) if (t != null) t.color = new Color(c.r, c.g, c.b, c.a * keep);
        }

        public static PlanchaVignette On(HeroController h, float chargeTime)
        {
            if (BorrowedLightMod.GS.PlanchaSpotlight <= 0f) return null;
            var go = new GameObject("BorrowedLight Plancha Spotlight");
            var v = go.AddComponent<PlanchaVignette>();
            v.hero = h;
            v.buildTime = Mathf.Max(0.1f, chargeTime) + Mathf.Max(0f, BorrowedLightMod.GS.PlanchaSpotlightExtra);
            v.sr = go.AddComponent<SpriteRenderer>();
            v.sr.sprite = Dark();
            Renderer knight = h.GetComponent<Renderer>();
            if (knight != null) { v.sr.sortingLayerID = knight.sortingLayerID; v.sr.sortingOrder = knight.sortingOrder + 20; }
            go.transform.localScale = Vector3.one * (Width / 4f);   // the sprite is 4 units across
            v.Step();
            return v;
        }

        /// <summary>
        /// Dark all over but for a soft pool in the middle: clear for ~1.6 units round the Knight, fully
        /// dark by ~7 (a stage spotlight's edge, softened).
        /// </summary>
        private static Sprite Dark()
        {
            if (dark != null) return dark;
            const int size = 512;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) / 2f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / size * Width;   // units from the middle
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.6f, 7f, d));
                    px[y * size + x] = new Color(0.01f, 0.01f, 0.035f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            dark = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 4f);
            return dark;
        }

        public void Ready() { }

        // 0.9.278: the arena dark moves between levels (a share of ShellCellFinisherDark) over a given time,
        // and its glow grows (size and light) separately.
        private float level, levelFrom, levelTo, levelAt, levelTime = 1f;
        private float glowK, glowFrom, glowTo, glowAt, glowTime = 1f;

        public void Level(float to, float time) { levelFrom = level; levelTo = Mathf.Clamp01(to); levelAt = t; levelTime = Mathf.Max(0.01f, time); }
        public void GlowTo(float to, float time) { glowFrom = glowK; glowTo = Mathf.Clamp01(to); glowAt = t; glowTime = Mathf.Max(0.01f, time); }
        public void Off() { if (fadeFrom < 0f) { fadeFrom = t; fadeStartAlpha = sr != null ? sr.color.a : 0f; } }

        private void LateUpdate() { t += Time.unscaledDeltaTime; Step(); }

        private void Step()
        {
            if (hero == null) { Destroy(gameObject); return; }
            Vector3 p = hero.transform.position;
            transform.position = new Vector3(p.x, p.y, p.z - 0.5f);
            float alpha, fade = 1f;
            if (arena)
            {
                level = Mathf.Lerp(levelFrom, levelTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - levelAt) / levelTime)));
                glowK = Mathf.Lerp(glowFrom, glowTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - glowAt) / glowTime)));
            }
            if (fadeFrom < 0f)
                alpha = arena ? BorrowedLightMod.GS.ShellCellFinisherDark * level : BorrowedLightMod.GS.PlanchaSpotlight * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / buildTime));
            else
            {
                fade = Mathf.Clamp01(1f - (t - fadeFrom) / 0.35f);
                alpha = fadeStartAlpha * fade;
                if (fade <= 0f) { Destroy(gameObject); return; }
            }
            sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            if (arena && BorrowedLightMod.GS.ShellCellFinisherDark > 0f) Hud(BorrowedLightMod.GS.ShellCellFinisherHud * Mathf.Clamp01(alpha / BorrowedLightMod.GS.ShellCellFinisherDark));
            if (glow != null)
            {
                glow.color = new Color(1f, 1f, 1f, Mathf.Clamp01(BorrowedLightMod.GS.PlanchaSpotlightGlow * glowK * fade));
                float size = Mathf.Lerp(Mathf.Clamp01(BorrowedLightMod.GS.PlanchaSpotlightGrowFrom), 1f, glowK);
                glow.transform.localScale = Vector3.one * (4f / Width) * size;
            }
        }
    }

    /// <summary>
    /// A drawn copy of the Knight that can turn while the Knight's body stays upright (0.9.253, the
    /// drop's tip-over): it shares their sprite's mesh and material, so it shows whatever frame they're
    /// on, and their own picture is hidden while it's out. Always put back by <see cref="Off"/>.
    /// </summary>
    internal sealed class PlanchaTilt : MonoBehaviour
    {
        private MeshRenderer own, copy;
        private MeshFilter ownFilter, copyFilter;
        public float Angle;

        public static PlanchaTilt On(HeroController h)
        {
            MeshRenderer own = h.GetComponent<MeshRenderer>();
            MeshFilter filter = h.GetComponent<MeshFilter>();
            if (own == null || filter == null) return null;
            var go = new GameObject("BorrowedLight Plancha Tilt");
            go.transform.SetParent(h.transform, false);
            var t = go.AddComponent<PlanchaTilt>();
            t.own = own;
            t.ownFilter = filter;
            t.copyFilter = go.AddComponent<MeshFilter>();
            t.copy = go.AddComponent<MeshRenderer>();
            t.Sync();
            own.enabled = false;
            return t;
        }

        private void Sync()
        {
            copyFilter.sharedMesh = ownFilter.sharedMesh;
            copy.sharedMaterials = own.sharedMaterials;
            copy.sortingLayerID = own.sortingLayerID;
            copy.sortingOrder = own.sortingOrder;
            // Local turn: positive tips the head toward the way the Knight faces (the art faces left, and
            // facing right mirrors the parent, so the same local turn reads correctly both ways).
            transform.localRotation = Quaternion.Euler(0f, 0f, Angle);
        }

        private void LateUpdate()
        {
            if (own == null) { Destroy(gameObject); return; }
            Sync();
        }

        public void Off()
        {
            if (own != null) own.enabled = true;
            Destroy(gameObject);
        }

        private void OnDestroy() { if (own != null) own.enabled = true; }
    }

    /// <summary>An ItemChanger picture of a sprite already in hand (0.9.259, the Mask Maker's card).</summary>
    internal sealed class HeldSprite : ItemChanger.ISprite
    {
        public Sprite Held;
        public Sprite Value => Held;
        public ItemChanger.ISprite Clone() => (ItemChanger.ISprite)MemberwiseClone();
    }

    /// <summary>"KNOCKOUT!": a big card that slams in and fades, after the Plancha ends a guardian.</summary>
    internal sealed class KnockoutCard : MonoBehaviour
    {
        private static KnockoutCard instance;
        private CanvasGroup group;
        private Text text;
        private float t = -1f;
        private const float Total = 2.4f;

        public static void Show()
        {
            if (instance == null)
            {
                GameObject canvas = Hud.Canvas("BorrowedLight Knockout Card", 72, out CanvasGroup g);
                instance = canvas.AddComponent<KnockoutCard>();
                instance.group = g;
                instance.text = Hud.Label(canvas.transform, "Knockout", new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), Vector2.zero, 96, TextAnchor.MiddleCenter);
                instance.text.rectTransform.sizeDelta = new Vector2(1400f, 160f);
                instance.text.color = new Color(1f, 0.95f, 0.82f, 1f);
            }
            instance.text.text = "KNOCKOUT!";
            instance.t = 0f;
        }

        private void Update()
        {
            if (t < 0f) { group.alpha = 0f; return; }
            t += Time.unscaledDeltaTime;
            if (t >= Total) { t = -1f; group.alpha = 0f; return; }
            float a = t < 0.12f ? t / 0.12f : t > Total - 0.6f ? (Total - t) / 0.6f : 1f;
            group.alpha = Mathf.Clamp01(a);
            float slam = t < 0.18f ? Mathf.Lerp(1.6f, 1f, t / 0.18f) : 1f + 0.03f * Mathf.Sin(t * 6f);
            text.rectTransform.localScale = Vector3.one * slam;
        }
    }

    /// <summary>
    /// 0.9.278 (user): the finisher's impact seen closer: the view narrows to ShellCellZoomScale of itself
    /// over ShellCellZoomTime as the slow motion begins, on the Knight, and opens again as it ends. The zoom
    /// is the game's own camera zoom (tk2dCamera.ZoomFactor, which sets the field of view); the centring
    /// moves the camera toward the Knight just for the drawing of each frame (OnPreCull to OnPostRender),
    /// so the camera's own following is never disturbed, and never past the edge of the unzoomed view.
    /// </summary>
    internal sealed class PlanchaZoom : MonoBehaviour
    {
        private static PlanchaZoom inst;
        private tk2dCamera tk;
        private Camera cam;
        private float z = 1f, baseZoom = 1f, fov0;
        private bool holding;
        private Vector3 shift;
        private bool shifted;

        private static float Scale => Mathf.Clamp(BorrowedLightMod.GS.ShellCellZoomScale, 0.2f, 1f);

        public static void Begin()
        {
            if (Scale >= 0.999f) return;
            if (inst == null)
            {
                tk2dCamera tk = GameCameras.instance != null ? GameCameras.instance.tk2dCam : null;
                Camera cam = tk != null ? tk.GetComponent<Camera>() : null;
                if (tk == null || cam == null || cam.orthographic) { BorrowedLightMod.Instance.Log("Pale Plancha: no camera to zoom"); return; }
                inst = tk.gameObject.AddComponent<PlanchaZoom>();
                inst.tk = tk; inst.cam = cam;
                inst.baseZoom = tk.ZoomFactor; inst.fov0 = cam.fieldOfView;
                BorrowedLightMod.Instance.Log($"Pale Plancha: zooming in to {Scale:0.00} over {BorrowedLightMod.GS.ShellCellZoomTime:0.0}s (field of view {inst.fov0:0.0})");
            }
            inst.holding = true;
        }

        public static void End() { if (inst != null) inst.holding = false; }

        private float FovAt(float k) => 2f * Mathf.Atan(Mathf.Tan(fov0 * 0.5f * Mathf.Deg2Rad) * k) * Mathf.Rad2Deg;

        private void Update()
        {
            float s = Scale, time = Mathf.Max(0.01f, BorrowedLightMod.GS.ShellCellZoomTime);
            z = Mathf.MoveTowards(z, holding ? s : 1f, (1f - s) / time * Time.unscaledDeltaTime);
            if (!holding && z >= 0.9999f) { Destroy(this); return; }
            if (tk != null) tk.ZoomFactor = baseZoom * fov0 / Mathf.Max(0.1f, FovAt(z));
        }

        private void OnPreCull()
        {
            HeroController h = HeroController.instance;
            if (shifted || h == null || cam == null) return;
            float s = Scale, p = s < 1f ? Mathf.Clamp01((1f - z) / (1f - s)) : 0f;
            if (p <= 0f) return;
            Vector3 c = transform.position, k = h.transform.position;
            float depth = Mathf.Max(1f, k.z - c.z);
            float halfH = depth * Mathf.Tan(fov0 * 0.5f * Mathf.Deg2Rad), halfW = halfH * cam.aspect;
            float roomX = halfW * (1f - z), roomY = halfH * (1f - z);
            shift = new Vector3(Mathf.Clamp(k.x - c.x, -roomX, roomX) * p, Mathf.Clamp(k.y - c.y, -roomY, roomY) * p, 0f);
            transform.position = c + shift;
            shifted = true;
        }

        private void OnPostRender()
        {
            if (!shifted) return;
            transform.position -= shift;
            shifted = false;
        }

        private void OnDestroy()
        {
            if (shifted) { transform.position -= shift; shifted = false; }
            if (tk != null) tk.ZoomFactor = baseZoom;
            if (inst == this) inst = null;
        }
    }
}

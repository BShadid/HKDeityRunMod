using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BorrowedLight.Safety
{
    /// <summary>
    /// The Knight left floating (0.9.185): in a Borrowed Light run, if the Knight is in the air with no gravity
    /// for <see cref="GlobalSettings.GravityGuardDelay"/> (0.35 s) while nothing that holds them up is
    /// under way (a dash, Crystal Heart, a wall, a spell, a nail art, the Dream Nail, a fall into a new
    /// room, control taken away), their gravity is put back. Each time it's needed, what the Knight was
    /// doing and every one of their state machines' states are logged (the first few, then every
    /// 10th), so whatever leaves them floating can be found and fixed at its source.
    /// </summary>
    internal sealed class GravityGuard : MonoBehaviour
    {
        private static GravityGuard instance;

        public static void Install()
        {
            if (instance != null) return;
            var go = new GameObject("BorrowedLight Gravity Guard");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GravityGuard>();
        }

        private float lowFor;
        private int fixes;
        private GameObject[] arts;
        private HeroController artsOf;

        private void LateUpdate()
        {
            HeroController h = HeroController.instance;
            if (h == null || BorrowedLightMod.LS == null || !BorrowedLightMod.LS.IsBorrowedLight) { lowFor = 0f; return; }
            GameManager gm = GameManager.instance;
            if (gm == null || gm.gameState != GlobalEnums.GameState.PLAYING || !gm.IsGameplayScene()) { lowFor = 0f; return; }
            WatchNailArts(h);
            if (!BorrowedLightMod.GS.GravityGuard) { lowFor = 0f; return; }
            Rigidbody2D rb = h.GetComponent<Rigidbody2D>();
            if (rb == null || rb.isKinematic || rb.gravityScale >= 0.1f || HeldUp(h)) { lowFor = 0f; return; }
            lowFor += Time.deltaTime;
            if (lowFor < Mathf.Max(0.1f, BorrowedLightMod.GS.GravityGuardDelay)) return;
            fixes++;
            if (fixes <= 4 || fixes % 10 == 0)
                BorrowedLightMod.Instance.Log($"Gravity guard (#{fixes}): the Knight was floating for {lowFor:0.00} s (gravity {rb.gravityScale:0.00}, " +
                    $"the controller's saved gravity {Field(h, "prevGravityScale") ?? "?"}, speed {rb.velocity.x:0.0},{rb.velocity.y:0.0}); put back to {Gravity(h):0.00}. {Describe(h)}");
            rb.gravityScale = Gravity(h);
            lowFor = 0f;
        }

        /// <summary>Something the game itself holds the Knight up for.</summary>
        private bool HeldUp(HeroController h)
        {
            var s = h.cState;
            if (s.onGround || s.dashing || s.backDashing || s.shadowDashing || s.superDashing || s.superDashOnWall || s.wallSliding || s.touchingWall
                || s.casting || s.castRecoiling || s.focusing || s.transitioning || s.hazardRespawning || s.dead || s.recoilFrozen || s.isPaused)
                return true;
            if (h.controlReqlinquished || !h.acceptingInput) return true;
            if (ArtsOut(h)) return true;
            try
            {
                var input = InputHandler.Instance?.inputActions;
                if (input != null && input.dreamNail.IsPressed) return true;   // the Dream Nail charged in the air holds them
            }
            catch (Exception) { }
            return false;
        }

        private bool ArtsOut(HeroController h)
        {
            if (artsOf != h || arts == null)
            {
                artsOf = h;
                var all = h.GetComponentsInChildren<Transform>(true);
                arts = new[] { "Cyclone Slash", "Great Slash", "Dash Slash" }
                    .Select(n => all.FirstOrDefault(t => t.name == n)?.gameObject).Where(g => g != null).ToArray();
            }
            return arts.Any(a => a != null && a.activeInHierarchy);
        }

        // ---- A nail art's machine left waiting (0.9.186) ----
        // The Knight's "Nail Arts" machine runs each art and gives back control, animation, gravity and
        // the charge at its end. Left waiting in one state (0.9.185's log: "Stop Move", after an
        // Eviscerate), the charge stayed full, every release was another art, and the Knight hung in
        // the air. A state held past NailArtStuck (2.5 s; 0.6 s just after an Eviscerate) is moved on
        // by its own way out (FINISHED if it has one), and the machine is logged once.

        private PlayMakerFSM nailArts;
        private HeroController nailArtsOf;
        private string artState;
        private float artStateAt;
        private int artNudges;
        private static bool artMachineLogged;

        private static PlayMakerFSM NailArtsOf(HeroController h) =>
            h.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f != null && f.FsmName == "Nail Arts");

        /// <summary>The Knight's nail art machine's state, or null if it isn't found.</summary>
        internal static string NailArtState(HeroController h)
        {
            if (h == null) return null;
            PlayMakerFSM f = instance != null && instance.nailArtsOf == h && instance.nailArts != null ? instance.nailArts : NailArtsOf(h);
            return f?.ActiveStateName;
        }

        private void WatchNailArts(HeroController h)
        {
            if (nailArtsOf != h || nailArts == null) { nailArtsOf = h; nailArts = NailArtsOf(h); artState = null; }
            if (nailArts == null) return;
            string now = nailArts.ActiveStateName;
            if (now != artState) { artState = now; artStateAt = Time.time; return; }
            if (string.IsNullOrEmpty(now) || now == "Inactive") return;
            float limit = Time.time < Blessings.BladeEviscerate.RecentUntil ? 0.6f : Mathf.Max(0.5f, BorrowedLightMod.GS.NailArtStuck);
            if (Time.time - artStateAt < limit) return;
            HutongGames.PlayMaker.FsmState st = nailArts.FsmStates.FirstOrDefault(s => s.Name == now);
            if (st == null || st.Transitions.Length == 0) { artStateAt = Time.time; return; }
            var way = st.Transitions.FirstOrDefault(t => t.EventName == "FINISHED") ?? st.Transitions[0];
            artNudges++;
            if (artNudges <= 4 || artNudges % 10 == 0)
                BorrowedLightMod.Instance.Log($"Nail arts (#{artNudges}): the Knight's \"Nail Arts\" machine waited {Time.time - artStateAt:0.00} s in \"{now}\"; sent {way.EventName} (to \"{way.ToState}\"). {Describe(h)}");
            if (!artMachineLogged)
            {
                artMachineLogged = true;
                BorrowedLightMod.Instance.Log("Nail arts: the machine's states:\n" + string.Join("\n", nailArts.FsmStates.Select(s =>
                    $"  {s.Name}: " + string.Join(" | ", s.Actions.Select(Blessings.CharmScreenScout.Describe).ToArray())
                    + " -> " + string.Join(", ", s.Transitions.Select(t => $"{t.EventName}:{t.ToState}").ToArray())).ToArray()));
            }
            nailArts.SendEvent(way.EventName);
            artStateAt = Time.time;
        }

        internal static float Gravity(HeroController h)
        {
            object g = typeof(HeroController).GetField("DEFAULT_GRAVITY", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(h);
            return g is float f && f > 0.1f ? f : 0.79f;
        }

        internal static object Field(HeroController h, string name) =>
            typeof(HeroController).GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(h);

        /// <summary>What the Knight is doing, for the log: the flags that matter and every state machine's state.</summary>
        internal static string Describe(HeroController h)
        {
            var s = h.cState;
            string flags = $"attacking {s.attacking}, charging {s.nailCharging}, charge frozen {s.freezeCharge}, charge timer {Field(h, "nailChargeTimer") ?? "?"}, recoiling {s.recoiling}, " +
                $"bouncing {s.bouncing}, shroom bouncing {s.shroomBouncing}, jumping {s.jumping}, double jumping {s.doubleJumping}, falling {s.falling}, " +
                $"swimming {s.swimming}, spell {s.spellQuake}, control given up {h.controlReqlinquished}, accepting input {h.acceptingInput}";
            string machines = string.Join(", ", h.GetComponentsInChildren<PlayMakerFSM>(true)
                .Where(f => f != null && f.Fsm != null)
                .Select(f => $"{(f.gameObject == h.gameObject ? "" : f.gameObject.name + "/")}{f.FsmName}: {f.ActiveStateName}").ToArray());
            return $"{flags}. Machines: {machines}";
        }
    }
}

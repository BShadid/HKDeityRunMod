using System;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// A Weaversong weaverling under Devouring Swarm (0.9.106): it hungers like the Womb's
    /// hatchlings (45 s unfed in a loop's rooms, paler, then a red pulse) and feeds whenever its
    /// bite lands on a foe (its "Attack" machine reaching "Hit"; Divine's eating when it had been
    /// hungry a while). Weaverlings bite often, so the trouble isn't how often they strike but
    /// finding them something to strike: the Knight has to keep moving to where the foes are.
    ///
    /// Starving, it stops (its machines off), curls up asleep ("Sleep") where it falls, and fades
    /// away into the starved queue under Weaversong's icon. Dream Nail + Down wakes it as it came:
    /// flung up from beside the Knight ("Launch"), its machines started over. Weaversong makes three
    /// in each room, so the starved are carried from room to room (and in the save, by count) and
    /// the next room's first weaverlings take them up. Mitosis twins hunger and starve on their own.
    /// </summary>
    internal sealed class SwarmWeaver : MonoBehaviour
    {
        public static readonly List<SwarmWeaver> All = new List<SwarmWeaver>();
        internal static readonly List<float> Carried = new List<float>();   // originals' hunger at the last room change
        internal static int PendingStarved = -1;                           // from the save, for the session's first weaverlings
        internal static readonly List<float> TwinCarried = new List<float>();   // Mitosis twins' too (0.9.110)
        internal static int PendingTwinStarved = -1;
        private enum Mode { Free, Sleeping, Starved, Waking }

        private PlayMakerFSM control, warp, attack;
        private Rigidbody2D body;
        private tk2dSprite sprite;
        private tk2dSpriteAnimator anim;
        private AudioSource voice;
        private MeshRenderer ownRenderer, damagerRenderer;
        private Mode mode;
        private float left, pulse, sleepFor, landedFor;
        private bool landed, settled, hidden, wasKinematic;
        private float side = 1f;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private readonly List<Collider2D> hiddenColliders = new List<Collider2D>();
        private static int feeds;

        public float Hunger;
        public bool Starved => mode == Mode.Sleeping || mode == Mode.Starved;
        public bool IsTwin { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            sprite = GetComponent<tk2dSprite>();
            anim = GetComponent<tk2dSpriteAnimator>();
            voice = GetComponent<AudioSource>();
            ownRenderer = GetComponent<MeshRenderer>();
            side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            PlayMakerFSM[] own = GetComponents<PlayMakerFSM>();
            control = own.FirstOrDefault(f => f.FsmName == "Control");
            warp = own.FirstOrDefault(f => f.FsmName == "Warp To Hero");
            attack = GetComponentsInChildren<PlayMakerFSM>(true).FirstOrDefault(f => f.FsmName == "Attack");
            damagerRenderer = attack != null ? attack.GetComponent<MeshRenderer>() : null;
            try
            {
                FsmState hit = attack?.FsmStates.FirstOrDefault(s => s.Name == "Hit");
                if (hit == null) { BorrowedLightMod.Instance.LogWarn("Swarm: a weaverling has no \"Hit\" to feed it"); return; }
                Feed already = hit.Actions.OfType<Feed>().FirstOrDefault();
                if (already != null) { already.Keeper = this; return; }
                var actions = hit.Actions.ToList();
                var mine = new Feed { Keeper = this };
                actions.Insert(0, mine);
                hit.Actions = actions.ToArray();
                mine.Init(hit);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm: couldn't teach a weaverling to feed: {e.Message}"); }
            SeeTheFoe();
        }

        /// <summary>
        /// Before a weaverling leaps at a foe ("Enemy Launch?") it checks for ground between them,
        /// to the foe's transform: a tiktik's sits on the surface it crawls on, so many were never
        /// leapt at (0.9.111). The check is made to the middle of the foe's body instead (ChildAim).
        /// </summary>
        private void SeeTheFoe()
        {
            try
            {
                FsmState launch = control?.FsmStates.FirstOrDefault(s => s.Name == "Enemy Launch?");
                if (launch == null || launch.Actions.OfType<ClearShot>().Any()) return;
                var actions = launch.Actions.ToList();
                int at = actions.FindIndex(a => a is HutongGames.PlayMaker.Actions.LineCast2d);
                if (at < 0) return;
                actions[at].Enabled = false;
                var mine = new ClearShot();
                actions.Insert(at, mine);
                launch.Actions = actions.ToArray();
                mine.Init(launch);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Swarm: couldn't fix a weaverling's eye: {e.Message}"); }
        }

        /// <summary>In place of the leap's ground check: no leap if ground stands between it and the foe's middle.</summary>
        private sealed class ClearShot : FsmStateAction
        {
            public override void OnEnter()
            {
                GameObject target = Fsm.Variables.GetFsmGameObject("Target")?.Value;
                if (target != null && (!ChildAim.IsFoe(target) || !ChildAim.CanSee(Fsm.GameObject.transform.position, target))) { Fsm.Event(FsmEvent.Finished); return; }
                Finish();
            }
        }

        private void OnEnable()
        {
            All.Add(this);
            mode = Mode.Free;
            settled = false;
            Hunger = 0f;
            // Unseen from the first frame if it may be one of the starved (Settle shows the rest).
            if (DevouringSwarm.Active && (Carried.Any(c => c >= DevouringSwarm.StarveTime) || PendingStarved > 0
                || TwinCarried.Any(c => c >= DevouringSwarm.StarveTime) || PendingTwinStarved > 0))
                Hide();
        }

        /// <summary>Gone to the queue means gone: whatever shows it again (its machines' own
        /// "Disappear", a room change's warp) is undone every frame until it's woken (0.9.108).</summary>
        private static readonly List<Renderer> pictures = new List<Renderer>();

        private void LateUpdate()
        {
            if (!hidden) return;
            GetComponentsInChildren(false, pictures);   // every frame: into a kept list (0.9.131)
            foreach (Renderer r in pictures)
                if (r.enabled) r.enabled = false;
            if (mode == Mode.Starved && ((control != null && control.enabled) || (warp != null && warp.enabled) || (attack != null && attack.enabled)))
                SetMachines(false, false);
        }

        private void OnDisable()
        {
            All.Remove(this);
            // Leaving the room (recycled with it): an original's hunger goes along to the next room's.
            GameManager gm = GameManager.instance;
            bool leaving = gm != null && (gm.gameState != GlobalEnums.GameState.PLAYING || (HeroController.instance?.cState.transitioning ?? false));
            // Every child its own hunger (0.9.110): a twin's goes along to the next room's twins too.
            if (DevouringSwarm.Active && settled && (leaving || (IsTwin && DevouringSwarm.LeavingRoom())))
                (IsTwin ? TwinCarried : Carried).Add(Starved ? DevouringSwarm.StarveTime : Hunger);
            // Back to itself for the next time the pool brings it out (its machines start over then).
            Show();
            SetMachines(true, false);
            mode = Mode.Free;
            if (sprite != null) sprite.color = Color.white;
        }

        private void Update()
        {
            if (!DevouringSwarm.Active)
            {
                if (mode != Mode.Free) Free();
                if (sprite != null && sprite.color != Color.white) sprite.color = Color.white;
                return;
            }
            if (!settled) Settle();

            if (DevouringSwarm.Hungering && mode == Mode.Free)
            {
                Hunger += Time.deltaTime;
                if (Hunger >= DevouringSwarm.StarveTime) Starve(true);
            }
            if (mode == Mode.Waking)
            {
                left -= Time.deltaTime;
                if (left <= 0f) mode = Mode.Free;
            }
            if (mode == Mode.Sleeping) TickSleep();
            else if (sprite != null && mode != Mode.Starved)
                sprite.color = DevouringSwarm.HungerColour(Hunger / DevouringSwarm.StarveTime, ref pulse);
        }

        private void TickSleep()
        {
            sleepFor += Time.deltaTime;
            if (!landed)
            {
                bool floor = Physics2D.Raycast(transform.position, Vector2.down, 0.9f, 1 << 8).collider != null;
                if ((floor && (body == null || body.velocity.y > -0.2f)) || sleepFor > 3f) landed = true;
            }
            if (landed) landedFor += Time.deltaTime;
            float fade = Mathf.Clamp01((landedFor - DevouringSwarm.SleepBeforeFade) / DevouringSwarm.FadeTime);
            if (sprite != null) sprite.color = DevouringSwarm.Asleep(fade);
            if (fade >= 1f)
            {
                mode = Mode.Starved;
                Hide();
            }
        }

        private void FixedUpdate()
        {
            if (body == null) return;
            if (mode == Mode.Sleeping)
            {
                // It stops where it is and drops to the floor under its own weight.
                body.velocity = new Vector2(0f, Mathf.Min(0f, body.velocity.y));
                return;
            }
            if (mode == Mode.Starved)
            {
                // Out of the world, in the queue: kept with the Knight.
                HeroController hero = HeroController.instance;
                if (hero != null) transform.position = hero.transform.position;
                body.velocity = Vector2.zero;
            }
        }

        /// <summary>A new appearance: a twin starts fed; an original takes up what was carried (or the save's starved).</summary>
        private void Settle()
        {
            settled = true;
            IsTwin = GetComponent<BroodMitosis.Twin>() != null || name.Contains("Mitosis");
            if (IsTwin)
            {
                Show();
                Uncopy();
                Hunger = DevouringSwarm.TakeHunger(TwinCarried, ref PendingTwinStarved);
            }
            else Hunger = DevouringSwarm.TakeHunger(Carried, ref PendingStarved);
            if (Hunger >= DevouringSwarm.StarveTime) Starve(false);
            else Show();   // not one of the starved after all
        }

        /// <summary>A twin copied from an original asleep or gone: itself again, machines and all.</summary>
        private void Uncopy()
        {
            if (ownRenderer != null) ownRenderer.enabled = true;
            if (damagerRenderer != null) damagerRenderer.enabled = false;
            foreach (Collider2D c in GetComponents<Collider2D>()) c.enabled = true;
            if (body != null && body.isKinematic) body.isKinematic = false;
            if (voice != null) voice.mute = false;
            if (sprite != null) sprite.color = Color.white;
            SetMachines(true, true);
        }

        // ---- What happens to it ----

        /// <summary>Its bite landed on a foe: fed.</summary>
        internal void Fed()
        {
            if (mode != Mode.Free) return;
            bool hungry = Hunger >= DevouringSwarm.StarveTime / 3f;
            Hunger = 0f;
            AudioClip eat = SwarmScout.EatClip;
            if (hungry && eat != null && voice != null) voice.PlayOneShot(eat, BorrowedLightMod.GS.SwarmBiteVolume * 0.8f);
            if (feeds++ < 3) BorrowedLightMod.Instance.Log($"Swarm: a weaverling fed{(hungry ? " (hungry: Divine's eating)" : "")}");
        }

        /// <summary>
        /// Starving: fresh, it stops, falls asleep where it lands, rests a moment and fades into the
        /// queue; one carried in starved from the last room is simply gone.
        /// </summary>
        private void Starve(bool fresh)
        {
            SetMachines(false, false);
            // Caught mid-bite, its body is hidden and the bite's sprite shown: put that right.
            if (ownRenderer != null) ownRenderer.enabled = true;
            if (damagerRenderer != null) damagerRenderer.enabled = false;
            if (fresh)
            {
                Run.RoomLog.ChildStarved();
                mode = Mode.Sleeping;
                sleepFor = landedFor = 0f;
                landed = false;
                Play("Sleep");
                if (!IsTwin) BorrowedLightMod.LS.SwarmWeaverStarved++;
                else BorrowedLightMod.LS.SwarmWeaverTwinStarved++;
                BorrowedLightMod.Instance.Log($"Swarm: a {(IsTwin ? "Mitosis twin " : "")}weaverling starved ({BorrowedLightMod.LS.SwarmWeaverStarved + BorrowedLightMod.LS.SwarmWeaverTwinStarved} starved)");
            }
            else
            {
                mode = Mode.Starved;
                Hide();
            }
        }

        /// <summary>Woken by Dream Nail + Down: flung up from beside the Knight, as a new one is.</summary>
        internal void Wake()
        {
            if (!Starved) return;
            Hunger = 0f;
            HeroController hero = HeroController.instance;
            if (hero != null) transform.position = hero.transform.position + new Vector3(0.4f * side, 0.6f, 0f);
            Show();
            if (ownRenderer != null) ownRenderer.enabled = true;
            if (damagerRenderer != null) damagerRenderer.enabled = false;
            if (sprite != null) sprite.color = Color.white;
            if (body != null) body.velocity = Vector2.zero;
            SetMachines(true, true);   // "Control" starts at Init: Launch, flung up, lands and runs
            mode = Mode.Waking;
            left = 0.8f;
            if (!IsTwin) BorrowedLightMod.LS.SwarmWeaverStarved = Math.Max(0, BorrowedLightMod.LS.SwarmWeaverStarved - 1);
            else BorrowedLightMod.LS.SwarmWeaverTwinStarved = Math.Max(0, BorrowedLightMod.LS.SwarmWeaverTwinStarved - 1);
        }

        /// <summary>Back to itself (the tithe is off): seen, machines on.</summary>
        private void Free()
        {
            Show();
            SetMachines(true, true);
            mode = Mode.Free;
        }

        /// <summary>Its three machines on or off; on, optionally started over from their beginnings.</summary>
        private void SetMachines(bool on, bool restart)
        {
            foreach (PlayMakerFSM f in new[] { control, warp, attack })
            {
                if (f == null) continue;
                f.enabled = on;
                if (on && restart && f.gameObject.activeInHierarchy)
                {
                    try { f.SetState("Init"); } catch (Exception) { }
                }
            }
        }

        private void Hide()
        {
            if (hidden) return;
            hidden = true;
            hiddenRenderers.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r != null && r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            hiddenColliders.Clear();
            foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
                if (c != null && c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
            if (body != null) { wasKinematic = body.isKinematic; body.isKinematic = true; body.velocity = Vector2.zero; }
            if (voice != null) voice.mute = true;
        }

        private void Show()
        {
            if (!hidden) return;
            hidden = false;
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            hiddenRenderers.Clear();
            foreach (Collider2D c in hiddenColliders) if (c != null) c.enabled = true;
            hiddenColliders.Clear();
            if (body != null) body.isKinematic = wasKinematic;
            if (voice != null) voice.mute = false;
            if (sprite != null) sprite.color = Color.white;
        }

        private void Play(string clip)
        {
            if (anim != null && anim.GetClipByName(clip) != null) anim.Play(clip);
        }

        /// <summary>First in its bite's "Hit": it has fed.</summary>
        private sealed class Feed : FsmStateAction
        {
            public SwarmWeaver Keeper;   // not "Owner": FsmStateAction has one (the machine's GameObject)

            public override void OnEnter()
            {
                if (Keeper != null && DevouringSwarm.Active) Keeper.Fed();
                Finish();
            }
        }
    }
}

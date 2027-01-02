using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BorrowedLight.Blessings;
using BorrowedLight.Safety;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using ItemChanger.Extensions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// The climb's last room (0.11.22): Lurien's, Ruins2_Watcher_Room. There's nothing to fight and nothing to solve (user).
    ///
    /// The lift goes up past three statues of him, and each one's eye lights as the Knight passes (user). At the top is his
    /// telescope, with the game's own view through it. A second and a half into that, lightning comes down it (user): the Knight is
    /// flung back, flops onto the floor, and it cuts to black. They wake with Stormblade (<see cref="Struck"/>).
    ///
    /// Half way down again a great bolt breaks the tower's window and finds them. This time they keep their feet, and have Storm
    /// Cloak for it (user; <see cref="Bestowed"/>). That's the course cleared; they walk out themselves.
    /// </summary>
    internal sealed class StormTop : MonoBehaviour
    {
        // The shaft is x 27 to 32, its window on the left at x 26.3, from y 20 to 119. The lift stands at a floor of y 2 or 133.
        private const float Glass = 26.3f, Halfway = 72f, Upstairs = 130f, Lands = 26.7f;

        private Scene scene;
        private readonly List<StormEye> eyes = new List<StormEye>();
        private StormWind wind;
        private StormFlash far;
        private GameObject scope;
        private PlayMakerFSM view;
        private Component film;
        private StormVeil veil;
        private float farAt, openedAt = -1f, seenAt = -1f;
        private bool busy, open, coming, still;

        private static GlobalSettings GS => BorrowedLightMod.GS;
        private static void Log(string s) => BorrowedLightMod.Instance.Log("Sage's climb: " + s);
        private static void Warn(string s) => BorrowedLightMod.Instance.LogWarn("Sage's climb: " + s);

        public static List<StormEye> Make(Scene scene)
        {
            var go = new GameObject("BorrowedLight Storm Top");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            var t = go.AddComponent<StormTop>();
            t.scene = scene;
            t.Ready();
            return t.eyes;
        }

        private GameObject Root(string name) => scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);

        private void Ready()
        {
            // His own three statues, in the alcoves by the lift: the same ones, as ours, which don't break here (user).
            Transform scenery = Root("_Scenery")?.transform;
            if (scenery != null)
                foreach (Transform s in scenery.Cast<Transform>().Where(c => c.name.StartsWith("watcher_statue")).OrderBy(c => c.position.y).ToList())
                {
                    StormEye e = StormEye.Make(scene, $"L{eyes.Count + 1}", s.position.x, s.position.y - StormEye.Middle, false, 1f, s.position.z, true, false);
                    if (e == null) break;
                    eyes.Add(e);
                    s.gameObject.SetActive(false);
                }
            if (eyes.Count != 3) Warn($"{eyes.Count} statues by the lift, not 3");

            // He sleeps on: no seal to break, no dream to enter, and nothing of one rising from him (0.11.23, user).
            foreach (string n in new[] { "Dream Enter", "Royal Zombie Coward" }) Root(n)?.SetActive(false);
            foreach (string n in new[] { "Shield", "Inspect Region", "Idle Pt" }) Root("Dreamer Lurien")?.transform.Find(n)?.gameObject.SetActive(false);

            // He studies lightning now: no candles in his room (0.11.24, user). The lumafly lamps stay.
            int candles = 0;
            if (scenery != null)
                foreach (Transform c in scenery.Cast<Transform>().Where(c => c.name.StartsWith("Ruins Candle")).ToList()) { c.gameObject.SetActive(false); candles++; }
            Log($"{candles} candles put away");
            StormNight.Spare(scenery != null ? scenery.Find("watcher_room_0013_telescope")?.GetComponent<SpriteRenderer>() : null);

            if (StormCourse.Tink == null)
                StormCourse.Tink = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TinkEffect>(true)).Select(x => x.blockEffect).FirstOrDefault(x => x != null);
            wind = StormWind.Make(scene, new Vector2(Glass, Halfway), 90f, 0.8f, true);
            far = StormFlash.Make(scene, 8f);   // behind the windows of his floor, whose rain is at z 6
            StormRain.Make(scene, () => open);
            farAt = Time.time + 2f;

            scope = Root("Telescope Inspect");
            view = scope != null ? scope.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Conversation Control") : null;
            film = Root("Cinematic Player")?.GetComponent<CinematicPlayer>();
            FsmString word = scope?.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "npc_control")?.FsmVariables.FindFsmString("Prompt Name");
            if (word != null && !string.IsNullOrEmpty(GS.StormScopeWord))
            {
                Hub.PromptArrow.Words.Add(GS.StormScopeWord);
                word.Value = GS.StormScopeWord;
            }
            if (view == null) Warn("no telescope to look through");
            else
            {
                // No button ends it: the lightning does. And it ends at once, with the HUD left out for now and the Knight still held.
                view.GetState("Can End").ClearTransitions();
                HutongGames.PlayMaker.FsmState back = view.GetState("Fade Back");
                back.ClearTransitions();
                back.Actions = back.Actions.Where(a => !(a is SendEventByName s && s.sendEvent?.Value == "IN")).ToArray();
                foreach (SetFsmFloat f in back.Actions.OfType<SetFsmFloat>()) f.setValue.Value = 0.02f;
            }
            if (StormCourse.Learnt && scope != null) scope.SetActive(false);
            if (StormCourse.Cloaked) Open(HeroController.instance != null ? HeroController.instance.transform.position.y : Halfway);
        }

        private void Update()
        {
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            Vector3 k = hero.transform.position;
            foreach (StormEye e in eyes)
                if (e != null && !e.Live && Mathf.Abs(e.transform.position.y - k.y) < 2.5f && k.x > 25f && k.x < 33f) e.Wake();

            if (Time.time >= farAt)
            {
                farAt = Time.time + Random.Range(4f, 8f);
                if (k.y > Upstairs && !busy)
                {
                    far.At(new Vector2(k.x + Random.Range(-9f, 9f), Random.Range(136f, 141f)), new Vector2(Random.Range(10f, 16f), Random.Range(9f, 13f)), 0.5f);
                    StartCoroutine(StormWindow.Late(Random.Range(0.6f, 1.8f), Random.Range(0.15f, 0.35f)));
                }
            }
            if (busy || coming) return;

            // Once they've stepped off the lift up there, it goes nowhere until the telescope has done its work (0.11.23, user).
            if (!still && !StormCourse.Learnt && k.y > Upstairs + 2f && (k.x < 27.2f || k.x > 32.8f) && Root("Ruins Lift")?.transform.position.y > 137f) Lift(false);

            if (!StormCourse.Learnt && view != null && (view.ActiveStateName == "Cinematic" || view.ActiveStateName == "Can End"))
            {
                // From the first moment there's anything to see: it takes a moment to load.
                if (openedAt < 0f) openedAt = Time.time;
                if (seenAt < 0f && (film == null || film.GetComponent<MeshRenderer>()?.enabled == true || Time.time - openedAt > 3f)) seenAt = Time.time;
                if (seenAt > 0f && Time.time - seenAt >= GS.StormScope) StartCoroutine(Struck(hero));
                return;
            }
            if (StormCourse.Learnt && !StormCourse.Cloaked && k.x > 25f && k.x < 33f && k.y <= Halfway + 10f * GS.StormBuilds && k.y > 8f) StartCoroutine(Bestowed(hero));
        }

        /// <summary>The lever on the lift, and the one that calls it up there.</summary>
        private void Lift(bool on)
        {
            still = !on;
            int n = 0;
            foreach (GameObject lever in new[] { Root("Ruins Lift")?.transform.Find("Control Lever")?.gameObject, Root("Lift Call Lever (1)") })
                if (lever != null) foreach (Collider2D c in lever.GetComponentsInChildren<Collider2D>(true)) { c.enabled = on; n++; }
            Log(on ? "the lift answers again" : $"the lift is still, until the telescope has been looked through ({n})");
        }

        private readonly Dictionary<FsmFloat, float> speeds = new Dictionary<FsmFloat, float>();
        private readonly Dictionary<LiftChain, int> chains = new Dictionary<LiftChain, int>();

        /// <summary>
        /// The lift stopped where it is, and let go again. Its machine carries on, moving it by nothing: switched off, it would begin again
        /// from the start, and send the lift to its first floor.
        /// </summary>
        private void Halt(bool on)
        {
            if (on == (speeds.Count > 0) || !scene.isLoaded) return;
            GameObject lift = Root("Ruins Lift");
            if (lift == null) return;
            AudioSource hum = lift.GetComponent<AudioSource>();
            if (on)
            {
                FsmVariables its = lift.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Lift Control")?.FsmVariables;
                foreach (string n in new[] { "Move Speed", "Move Speed Neg" })
                {
                    FsmFloat v = its?.FindFsmFloat(n);
                    if (v != null) { speeds[v] = v.Value; v.Value = 0f; }
                }
                if (speeds.Count == 0) { Warn("the lift couldn't be stopped"); return; }
                FieldInfo way = typeof(LiftChain).GetField("currentDirection", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                foreach (LiftChain c in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LiftChain>()))
                {
                    chains[c] = way?.GetValue(c) is int d ? d : 0;
                    c.Stop();
                }
                if (hum != null) hum.Pause();
                return;
            }
            foreach (KeyValuePair<FsmFloat, float> v in speeds) v.Key.Value = v.Value;
            foreach (KeyValuePair<LiftChain, int> c in chains)
                if (c.Key != null) { if (c.Value > 0) c.Key.GoUp(); else if (c.Value < 0) c.Key.GoDown(); }
            speeds.Clear();
            chains.Clear();
            if (hum != null) hum.UnPause();
        }

        private System.Action pause;

        private void Begin(HeroController hero)
        {
            busy = true;
            pause = ControlRestore.NoPause();
            ControlRestore.Holding = true;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            hero.cState.invulnerable = true;
            SafeGround.StopMotion(hero, null);
            if (veil == null) veil = StormVeil.Make();
        }

        private void Finish()
        {
            busy = false;
            StormNight.Deep = 0f;
            StormNight.Spares = false;
            Rumble(false);
            Halt(false);
            pause?.Invoke();
            pause = null;
            ControlRestore.Holding = false;
            if (HeroController.instance != null) HeroController.instance.cState.invulnerable = false;
            if (veil != null) Destroy(veil.gameObject);
            veil = null;
        }

        private void OnDestroy() { if (busy) Finish(); else if (coming) Rumble(false); }

        /// <summary>The camera's own light, steady shake.</summary>
        private static void Rumble(bool on)
        {
            HutongGames.PlayMaker.FsmBool small = GameCameras.instance?.cameraShakeFSM?.FsmVariables.FindFsmBool("RumblingSmall");
            if (small != null) small.Value = on;
        }

        // ---------------------------------------------------------------- the telescope

        private IEnumerator Struck(HeroController hero)
        {
            Begin(hero);
            Log($"lightning comes down the telescope, {Time.time - seenAt:0.0} s in");
            veil.Set(Color.white);
            StormCourse.Crash();
            StormCourse.Shake("BigShake");
            try { typeof(CinematicPlayer).GetMethod("FinishInGameVideo", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(film, null); }
            catch (Exception e) { Warn($"the view through the telescope wouldn't stop: {e.Message}"); }
            view.SetState("Fade Back");

            // Flung back to the right, off his chair, over onto the floor.
            Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
            Vector3 from = hero.transform.position;
            RaycastHit2D floor = Physics2D.Raycast(new Vector2(Lands, from.y + 0.5f), Vector2.down, 8f, 1 << 8);
            Vector3 to = new Vector3(Lands, floor.collider != null ? floor.point.y + 1.41f : 134.41f, from.z);
            hero.FaceLeft();
            hero.AffectedByGravity(false);
            tk2dSpriteAnimator look = hero.GetComponent<tk2dSpriteAnimator>();
            tk2dSpriteAnimationClip fling = PalePlancha.Sequence(hero, "Storm Fling", "Collect Magical 3", new[] { 1, 5, 6 }, 9f);   // as Vengeful Spirit's shaman does it
            if (fling != null) { look.Play(fling); look.ClipFps = fling.fps; }
            else FocusTakeover.Play(hero, "Collect Magical Fall", "Airborne");
            yield return new WaitForSeconds(0.08f);
            // Nothing to be seen but the lightning, and a little about the Knight (0.11.23, user).
            StormNight.Deep = 0.95f;
            StormNight.Spares = true;
            Vector3 eyepiece = new Vector3(22.7f, 136f, 0f);
            SageLightningArts.Arc(eyepiece, from, true, true, 1.5f);
            const float Flies = 0.8f;
            bool falling = false;
            float arcAt = 0f;
            for (float t = 0f; t < Flies; t += Time.deltaTime)
            {
                float s = t / Flies;
                hero.transform.position = Vector3.Lerp(from, to, s) + Vector3.up * 2.4f * 4f * s * (1f - s);
                if (body != null) body.velocity = Vector2.zero;
                veil.Set(new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t / 0.15f)));
                StormNight.Light(hero.transform.position, 4.5f, 1f);
                if (t < 0.5f && Time.time >= arcAt)   // it holds on to them as they go
                {
                    arcAt = Time.time + 0.09f;
                    SageLightningArts.Arc(new Vector3(9f, 149f, 0f), new Vector3(18f, 136.5f, 0f), false, false);
                    SageLightningArts.Arc(eyepiece, hero.transform.position, false, false);
                }
                if (!falling && s > 0.55f) { falling = true; FocusTakeover.Play(hero, "Collect Magical Fall", "Airborne"); }
                yield return null;
            }
            hero.transform.position = to;
            hero.AffectedByGravity(true);
            StormCourse.Shake("AverageShake");
            try { hero.GetComponent<HeroAudioController>()?.PlaySound(GlobalEnums.HeroSounds.HARD_LANDING); } catch (Exception) { }

            veil.Set(Color.black);   // cut, not faded, with the sound of the floor (0.11.23, user)
            StormNight.Deep = 0f;
            StormNight.Spares = false;
            hero.FaceRight();   // the clips draw the head on the other side
            FocusTakeover.Play(hero, "Prostrate");
            hero.MaxHealth();
            hero.AddMPCharge(99);
            yield return new WaitForSeconds(1.6f);
            StormCourse.Thunder(0.4f);
            yield return new WaitForSeconds(Mathf.Max(0f, GS.StormOut - 1.6f));

            float sparkAt = 0f;
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                veil.Set(new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / 1.4f)));
                if (Time.time >= sparkAt)
                {
                    sparkAt = Time.time + 0.18f;
                    SageLightningArts.Spark(hero.transform.position + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-1f, -0.2f), 0f), 0.1f);
                }
                StormNight.Light(hero.transform.position, 7f, 0.7f * Mathf.Clamp01(t));
                yield return null;
            }
            float rise = FocusTakeover.Play(hero, "Prostrate Rise", "Wake Up Ground");
            yield return new WaitForSeconds(Mathf.Max(0.3f, rise));
            FocusTakeover.Play(hero, "Idle");
            if (GS.StormRaise) yield return Raised(hero);
            StormCourse.Learnt = true;
            QuickenedMind.Fill();   // to be tried at once (0.11.25, user)
            Crown(hero, 2.2f);
            StormCourse.Shake("AverageShake");
            yield return Lit(hero, 0.9f);
            StormNight.Deep = 0f;
            tk2dSpriteAnimationClip lower = GS.StormRaise ? PalePlancha.Sequence(hero, "Storm Lower", "NA Big Slash", new[] { 5, 6, 7 }, 12f) : null;
            if (lower != null)
            {
                look.Play(lower);
                look.ClipFps = lower.fps;
                yield return new WaitForSeconds(0.25f);
                FocusTakeover.Play(hero, "Idle");
            }
            yield return Card(false);

            // The game's own way out of it: the HUD back, and control.
            view.SetState("Talk Finish");
            for (float t = 0f; t < 3f && !hero.CanInput(); t += Time.deltaTime) yield return null;
            if (!hero.CanInput())
            {
                Warn("the telescope didn't give the Knight back; taken");
                PlayerData.instance?.SetBool(nameof(PlayerData.disablePause), false);
                hero.StartAnimationControl();
                hero.RegainControl();
            }
            if (scope != null) scope.SetActive(false);   // once is enough
            Finish();
            Lift(true);
            Log("the Knight wakes with Stormblade; the lift leads out");
        }

        /// <summary>A wait, with the Knight seen in the dark meanwhile.</summary>
        private static IEnumerator Lit(HeroController hero, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) { StormNight.Light(hero.transform.position, 9f, 1f); yield return null; }
        }

        /// <summary>
        /// The nail held up to the lightning (0.11.24, user's idea). The Knight has no clip for it. Nearest is the end of the Great
        /// Slash, feet on the ground and the nail up over the shoulder: its pictures, held there. It points back at the telescope.
        /// </summary>
        private IEnumerator Raised(HeroController hero)
        {
            tk2dSpriteAnimator look = hero.GetComponent<tk2dSpriteAnimator>();
            tk2dSpriteAnimationClip up = PalePlancha.Sequence(hero, "Storm Raise", "NA Big Slash", new[] { 1, 2, 3, 4 }, 16f);
            if (look == null || up == null) { Warn("no Great Slash to raise the nail by"); yield break; }
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)   // a breath, as it darkens
            {
                StormNight.Deep = 0.75f * t / 0.5f;
                StormNight.Light(hero.transform.position, 7f, 1f);
                yield return null;
            }
            look.Play(up);
            look.ClipFps = up.fps;
            yield return Lit(hero, 0.22f);

            // Where the blade is in the last of those pictures, from hilt to point.
            Vector3 hilt = hero.transform.TransformPoint(-0.34f, -0.47f, 0f), point = hero.transform.TransformPoint(0.27f, 0.22f, 0f);
            float side = Mathf.Sign(point.x - hilt.x);
            StormCourse.Thunder(1.5f);
            StormCourse.Shake("AverageShake");
            SageLightningArts.Arc(point + new Vector3(4f * side, 9f, 0f), point, true, true, 1.5f);
            SageLightningArts.Arc(point + new Vector3(2f * side, 9f, 0f), point, false, false);
            hero.GetComponent<SpriteFlash>()?.flashWhiteQuick();
            float skyAt = Time.time + 0.3f, arcAt = 0f, sparkAt = 0f;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                StormNight.Light(point, 9f, 1f);
                if (Time.time >= skyAt && t < 1.1f)
                {
                    skyAt = Time.time + 0.28f;
                    SageLightningArts.Arc(point + new Vector3(Random.Range(0f, 5f) * side, 9f, 0f), point, false, false);
                }
                if (Time.time >= arcAt)
                {
                    arcAt = Time.time + 0.1f;
                    SageLightningArts.Arc(hilt, point, false, false);
                }
                if (Time.time >= sparkAt)
                {
                    sparkAt = Time.time + 0.12f;
                    SageLightningArts.Spark(Vector3.Lerp(hilt, point, Random.value), 0.1f);
                }
                yield return null;
            }
        }

        // ---------------------------------------------------------------- the way down

        private IEnumerator Bestowed(HeroController hero)
        {
            // It comes nearer first (0.11.23, user): five claps, each sooner, closer and louder than the last, and lightning outside
            // the window. All of it with the camera's own light shake (0.11.24, user).
            coming = true;
            Rumble(true);
            float builds = Mathf.Max(0.1f, GS.StormBuilds);
            float[] when = { 0f, 0.3f, 0.55f, 0.73f, 0.87f }, loud = { 0.4f, 0.6f, 0.85f, 1.15f, 1.5f }, off = { 10f, 12.5f, 15f, 17f, 19f };   // "when" as a share of the whole
            int clap = 0;
            for (float t = 0f; t < builds; t += Time.deltaTime)
            {
                if (clap < when.Length && t >= when[clap] * builds)
                {
                    Vector3 k = hero.transform.position;
                    StormCourse.Thunder(loud[clap]);
                    far.At(new Vector2(off[clap], k.y), new Vector2(16f, 20f), 0.3f + 0.1f * clap);
                    SageLightningArts.Arc(new Vector3(off[clap] + Random.Range(-1f, 1f), k.y + 13f, 0f), new Vector3(off[clap], k.y - 14f, 0f), false, false);
                    StormCourse.Shake(clap < 3 ? "EnemyKillShake" : "AverageShake");
                    clap++;
                }
                yield return null;
            }
            coming = false;
            Rumble(false);
            Begin(hero);
            float y = hero.transform.position.y;
            Log($"a great bolt breaks the tower's window at y {y:0} and finds the Knight");
            Halt(true);   // until the card's been closed (0.11.25, user)
            StormCourse.Crash();
            StormCourse.Shake("BigShake");
            Open(y);
            StormGlass.Burst(scene, Glass, y - 6f, y + 8f);
            StormDark.Strike(hero.transform.position);
            Vector3 pane = new Vector3(Glass, y + 2.5f, 0f);
            SageLightningArts.Arc(new Vector3(9f, y + 15f, 0f), pane, false, false);
            SageLightningArts.Arc(pane, hero.transform.position, true, true, 1.6f);
            SageLightningArts.Arc(pane + Vector3.up, hero.transform.position + Vector3.up * 0.4f, false, false);
            if (hero.transform.position.x > Glass) hero.FaceLeft();
            FocusTakeover.Play(hero, "Stun", "Recoil", "Roar Lock");
            // The world stops with the bolt in the Knight and the glass in the air, the lift with it (0.11.23, user).
            yield return new WaitForSeconds(0.05f);
            GameManager gm = GameManager.instance;
            if (gm != null && GS.StormStop > 0f)
            {
                gm.StartCoroutine(gm.FreezeMoment(0.01f, GS.StormStop, 0.02f, 0f));
                yield return new WaitForSecondsRealtime(GS.StormStop + 0.05f);
            }

            // Staggered, but still standing: then braced, as it settles about them.
            Rigidbody2D body = hero.GetComponent<Rigidbody2D>();
            float arcAt = 0f;
            bool braced = false;
            for (float t = 0f; t < 1.9f; t += Time.deltaTime)
            {
                veil.Set(new Color(1f, 1f, 1f, 0.85f * Mathf.Clamp01(1f - t / 0.3f)));
                if (body != null) body.velocity = new Vector2(0f, body.velocity.y);
                if (!braced && t > 0.45f) { braced = true; FocusTakeover.Play(hero, "Roar Lock", "Idle"); }
                if (Time.time >= arcAt)
                {
                    arcAt = Time.time + 0.12f;
                    Vector3 c = hero.transform.position;
                    SageLightningArts.Arc(c + (Vector3)(Random.insideUnitCircle.normalized * 1.1f), c + (Vector3)(Random.insideUnitCircle.normalized * 1.1f), false, false);
                }
                StormNight.Light(hero.transform.position, 12f, 0.9f);
                yield return null;
            }
            StormCourse.Cloaked = true;
            QuickenedMind.Fill();
            Crown(hero, 1.6f);
            FocusTakeover.Play(hero, "Idle");
            yield return new WaitForSeconds(0.5f);
            yield return Card(true);
            Halt(false);
            hero.StartAnimationControl();
            hero.RegainControl();
            Finish();
            ChallengeRun.Finish("Right", said: true);
        }

        /// <summary>
        /// The window of the shaft, from top to bottom one pane. All of it goes, frame, rain and wall (0.11.26, user; until then the
        /// glass, and the leading near where it was struck), as the watchtower's did, and the Knight can go out by it. Outside is the
        /// roof of the hall below. Its spikes, and whatever's out of the scene, put them back at the top, by the telescope.
        /// </summary>
        private void Open(float y)
        {
            open = true;
            if (wind != null) wind.Muffled = false;
            Transform window = Root("_Scenery")?.transform.Find("ruins_mid_window_01 (1)");
            if (window == null) { Warn("no window in the shaft"); return; }
            Transform scenery = window.parent;
            int gone = 0;
            foreach (Renderer r in window.GetComponentsInChildren<Renderer>(true)
                .Concat(scenery.Cast<Transform>().Where(c => c.name.StartsWith("window_rain") && c.position.x > 24f && c.position.x < 28.5f && c.position.y > 15f && c.position.y < 124f)
                    .SelectMany(c => c.GetComponentsInChildren<Renderer>(true)))) { r.enabled = false; gone++; }
            Transform wall = scenery.Find("Window Collider (4)");
            if (wall == null) Warn("the shaft's window has no wall to take away");
            else wall.gameObject.SetActive(false);
            Root("Inverse Remasker")?.SetActive(false);   // the black about the top of the shaft would hang before whoever's outside
            Outside();
            Log($"the shaft is open to the sky ({gone} pictures away, its wall {(wall != null ? "too" : "not found")})");
        }

        private bool outside;

        private void Outside()
        {
            if (outside) return;
            outside = true;
            GameObject ring = StormCourse.Tink;
            // The roof, from left to right: its end's slope, the spike where that ends, the length with a crest, and the dome. The length
            // next to the shaft has none, and is somewhere to stand: as high as it's drawn, or the Knight would be in it to the knees.
            StormBridge.Spikes(scene, ring, new Vector2(1.7f, 13f), new Vector2(1.7f, 14.6f), new Vector2(2.6f, 16.3f), new Vector2(4f, 17.8f), new Vector2(5.6f, 18.9f),
                new Vector2(6.6f, 19f), new Vector2(6.6f, 18f), new Vector2(5.6f, 17.8f), new Vector2(4.2f, 16.9f), new Vector2(3f, 15.4f), new Vector2(2.2f, 13f));
            StormBridge.Spikes(scene, ring, new Vector2(6.6f, 17.8f), new Vector2(7.05f, 20f), new Vector2(7.5f, 17.8f));
            StormBridge.Spikes(scene, ring, new Vector2(7.4f, 17.8f), new Vector2(7.4f, 19.1f), new Vector2(12.3f, 19.1f), new Vector2(12.3f, 17.8f));
            StormBridge.Spikes(scene, ring, new Vector2(12.2f, 19.4f), new Vector2(12.2f, 22.4f), new Vector2(13.2f, 23.1f), new Vector2(14.7f, 23.8f), new Vector2(17f, 24.1f),
                new Vector2(19.3f, 23.8f), new Vector2(20.8f, 23.1f), new Vector2(21.8f, 22.4f), new Vector2(21.8f, 19.8f),
                new Vector2(20.9f, 19.8f), new Vector2(20.3f, 21f), new Vector2(19f, 22.2f), new Vector2(17f, 22.7f), new Vector2(15f, 22.2f), new Vector2(13.7f, 21f), new Vector2(13.1f, 19.4f));
            StormBridge.Solid(scene, "Roof", 6f, 16.5f, 13f, 17.8f);
            StormBridge.Solid(scene, "Roof by the shaft", 20.9f, 16.5f, 27.95f, 17.8f);

            Rewiring.Fall(scene, Between(-8f, -5f, 0.6f, 130f), "the sky outside the spire");
            Rewiring.Fall(scene, Between(-8f, -5f, 1.9f, 11.5f), "the foot of the spire");
            Rewiring.Fall(scene, Between(-8f, 126f, 15.7f, 165f), "the sky outside Lurien's window");
            SafeGround.Always(new Vector3(25.6f, 134.41f, 0f), false);
        }

        private static UnityEngine.Bounds Between(float x0, float y0, float x1, float y1) => new UnityEngine.Bounds(new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f), new Vector3(x1 - x0, y1 - y0, 1f));

        // ---------------------------------------------------------------- what's given

        /// <summary>Lightning goes out from the Knight on every side: it's theirs now.</summary>
        private static void Crown(HeroController hero, float reach)
        {
            Vector3 c = hero.transform.position;
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                SageLightningArts.Arc(c, c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * reach, false, i == 0);
            }
            hero.GetComponent<SpriteFlash>()?.flashWhiteQuick();
        }

        private static IEnumerator Card(bool cloak)
        {
            Deity d = DeityTable.Get("Sage");
            bool done = false;
            Sprite drawn = cloak ? StormCloakHud.CardPicture() : null;
            if (drawn != null) MindRoom.Card(d.RightExtraName, d.RightExtraFavor, StormCloakHud.CardIcon, drawn, () => done = true);
            else if (cloak) MindRoom.Card(d.RightExtraName, d.RightExtraFavor, d.RightExtraIcon, () => done = true);
            else MindRoom.Card(d.RightName, d.RightFavor, BlessingPane.RightIcon(d.Id), () => done = true);
            while (!done) yield return null;
        }
    }

    /// <summary>The whole screen in one colour, over everything.</summary>
    internal sealed class StormVeil : MonoBehaviour
    {
        private Image image;

        public static StormVeil Make()
        {
            GameObject go = Hud.Canvas("BorrowedLight Storm Veil", 30000, out CanvasGroup group);
            group.alpha = 1f;
            var v = go.AddComponent<StormVeil>();
            v.image = new GameObject("Veil", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            v.image.transform.SetParent(go.transform, false);
            v.image.raycastTarget = false;
            v.image.color = Color.clear;
            RectTransform r = v.image.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return v;
        }

        public void Set(Color c) { if (image != null) image.color = c; }
    }
}

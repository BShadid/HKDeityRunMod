using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HutongGames.PlayMaker;
using Modding;
using UnityEngine;

namespace BorrowedLight.Blessings
{
    /// <summary>
    /// The Shell's pocket bench (0.9.242; designed in the "Shell pocket portal" handoff, Dec 17).
    ///
    /// Once a descent, in any descent room but the guardian's: hold Super Dash on the ground, and press
    /// Dash while still holding it. A bench like Dirtmouth's appears where the Knight stands, inside a
    /// round window onto the Dirtmouth bench. The charge doesn't fire. Before Crystal Heart the Knight
    /// still plants into the charge pose, with no crystals and nothing on release. Under Uncontrolled the
    /// combo follows wherever Super Dash and Dash have moved (the actions are read, not the buttons).
    ///
    /// Sitting on it carries the Knight to Dirtmouth: outside the circle the room fades through black
    /// into town, inside it Dirtmouth fades through white into the room they left, and they're sitting
    /// on the Dirtmouth bench. The whole hub is open (the plaza, shops, Iselda, the dojos), but not the
    /// well (it throws the Knight back up), nor the challenge courses. Sitting on the Dirtmouth bench
    /// again carries them back the same way, onto the pocket bench in the room, fresh (its foes back);
    /// the window then closes behind them. Opening it spends the descent's use; walking off without
    /// sitting leaves it standing in that room for the rest of the descent.
    ///
    /// While in town the descent is suspended (<see cref="LocalSettings.PocketVisit"/>, LoopActive off,
    /// so the hub works as between descents): its clock stops, Geo spent in town doesn't count against
    /// it, and Uncontrolled stays in force. Quitting during the visit abandons the descent, as quitting
    /// anywhere in it does.
    ///
    /// Both ends use the game's own bench respawn (what loading a save does): the respawn spot is set
    /// to the other bench and <see cref="GameManager.ReadyForRespawn"/> loads its room, so the Knight
    /// arrives already resting on it. Respawning empties the soul vessel; it's put back.
    ///
    /// The bench is a copy of Dirtmouth's RestBench, taken each time the Knight is in town (every
    /// descent starts there), along with a picture of its surroundings for the window.
    /// </summary>
    internal sealed class PocketBench : MonoBehaviour
    {
        public const string BenchName = "BorrowedLight Pocket Bench";
        private const string HomeBench = "RestBench";

        private static PocketBench instance;
        private static LocalSettings LS => BorrowedLightMod.LS;
        private static GlobalSettings GS => BorrowedLightMod.GS;

        // Dirtmouth's bench, copied inside a switched-off holder, and how it stands.
        private static GameObject template;
        private static float floorOffset, seatWidth = 3f, seatDz = 0.02f;
        private static Vector2 seatOffset;              // the seat's middle, from the bench's position
        private static Sprite townView, roomView;        // the window's pictures: Dirtmouth's bench, the room left

        private static GameObject benchHere;             // the pocket bench in this room
        private static PocketPortal portalHere;          // the window in this room (the descent room, or Dirtmouth)

        /// <summary>A trip is under way, from the sit until the screen clears.</summary>
        public static bool Travelling { get; private set; }

        /// <summary>The return leg is loading: the respawn spot must stay on the pocket bench until the Knight arrives.</summary>
        public static bool HoldRespawn { get; private set; }

        /// <summary>0.9.245: from the load until the screen clears at the far end (a bench that breaks there waits, so it's seen).</summary>
        public static bool Arriving { get; private set; }

        public static bool Visiting => LS != null && LS.IsBorrowedLight && LS.PocketVisit;

        /// <summary>Holding the Knight on purpose: a trip, or the charge pose before Crystal Heart.</summary>
        public static bool Busy => Travelling || fakeCharge;

        private static bool fakeCharge, armed, wellRefused, loggedWhy;
        private static float departedAt;
        private static int soulKept;

        private static bool ForThisRun => LS != null && LS.IsBorrowedLight && (ShellLifeblood.IsShell || GS.TestPocketBench);
        private static int Loop => LS.LoopsCompleted + 1;

        public static void Hook()
        {
            var go = new GameObject("BorrowedLight Pocket Bench Watcher");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PocketBench>();

            ModHooks.SetPlayerBoolHook += (name, value) =>
            {
                if (name == nameof(PlayerData.atBench) && value && instance != null)
                {
                    try { instance.Sat(); }
                    catch (Exception e) { BorrowedLightMod.Instance.LogError($"Pocket bench: {e}"); }
                }
                return value;
            };
            ModHooks.SavegameLoadHook += _ => Forget("a save loaded");
            ModHooks.NewGameHook += () => Forget("a new game");
            // Left with their room. (On the way back the bench can be put down before its room is the active one.)
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                if (benchHere != null && benchHere.scene != to) benchHere = null;
                if (portalHere != null && portalHere.gameObject.scene != to) portalHere = null;
            };

            // The return leg's arrival: the pocket bench is put in the room as the game looks for where to
            // wake the Knight, if it isn't there already. Also catches a load that somehow woke there.
            On.HeroController.LocateSpawnPoint += (orig, self) =>
            {
                Transform found = orig(self);
                if (found != null) return found;
                try
                {
                    PlayerData pd = PlayerData.instance;
                    if (pd != null && pd.respawnMarkerName == BenchName && LS != null && !string.IsNullOrEmpty(LS.PocketScene) && template != null
                        && UnityEngine.SceneManagement.SceneManager.GetSceneByName(LS.PocketScene).isLoaded)
                    {
                        Spawn(false);
                        BorrowedLightMod.Instance.Log($"Pocket bench: put in {LS.PocketScene} as the game looked for where to wake the Knight{(HoldRespawn ? "" : " (not on a trip)")}");
                        return benchHere != null ? benchHere.transform : null;
                    }
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Pocket bench: couldn't put the bench down for the arrival: {e}"); }
                return null;
            };

            // No well during a visit: the drop throws the Knight back up into town.
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try
                {
                    if (Visiting && !Travelling && self.sceneName == LoopChain.HubScene && info.SceneName == LoopChain.StartScene)
                    {
                        BorrowedLightMod.Instance.Log("Pocket bench: the well during a visit; back up into town (only the bench leads back)");
                        info.SceneName = LoopChain.HubScene;
                        info.EntryGateName = LoopChain.HubReturnGate;
                        wellRefused = true;
                    }
                }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Pocket bench: well check failed: {e.Message}"); }
                orig(self, info);
            };
        }

        private static void Forget(string why)
        {
            if (Travelling || fakeCharge) BorrowedLightMod.Instance.Log($"Pocket bench: {why} mid-trip; the trip is dropped");
            if (Travelling) Hold(false);
            Travelling = false;
            HoldRespawn = false;
            Arriving = false;
            fakeCharge = false;
            armed = false;
            PocketFade.Clear();
            if (instance != null) instance.StopAllCoroutines();
        }

        /// <summary>A descent begins, ends or is abandoned: its pocket bench goes with it.</summary>
        public static void Clear(LocalSettings ls)
        {
            if (ls == null) return;
            ls.PocketLoop = 0;
            ls.PocketScene = null;
            ls.PocketReturned = false;
            ls.PocketVisit = false;
        }

        /// <summary>Dev menu: the use given back (a bench already standing stays, but a new one can open).</summary>
        public static void DevReset()
        {
            Clear(LS);
            benchHere = null;
            portalHere = null;
        }

        /// <summary>
        /// A save loaded with the Knight in town mid-visit: the descent is taken up again so the usual
        /// check abandons it. Geo spent in town stays spent.
        /// </summary>
        public static bool ResumeForAbandon(LocalSettings ls)
        {
            if (ls == null || !ls.PocketVisit) return false;
            int spent = ls.PocketGeoOut - (PlayerData.instance?.geo ?? ls.PocketGeoOut);
            ls.LoopStartGeo -= spent;
            ls.PocketVisit = false;
            ls.LoopActive = true;
            BorrowedLightMod.Instance.Log($"Pocket bench: the game loaded during a visit to Dirtmouth; the descent counts as abandoned{(spent > 0 ? $" ({spent} Geo spent in town stays spent)" : "")}");
            return true;
        }

        // ---- Where it can open ----

        private static bool Allowed(out string why)
        {
            why = null;
            GameManager gm = GameManager.instance;
            string scene = gm?.sceneName;
            if (!ForThisRun) why = "not the Shell";
            else if (!LS.LoopActive || LS.PocketVisit) why = "not in a descent";
            else if (LS.PocketLoop == Loop) why = "already used this descent";
            else if (scene == null || !LoopChain.IsChainScene(scene)) why = "not a descent room";
            else if (scene == LoopChain.GuardianScene) why = "the guardian's room";
            else if (Travelling) why = "mid-trip";
            else if (template == null) why = "Dirtmouth's bench hasn't been copied yet";
            return why == null;
        }

        // ---- The combo ----

        private static PlayMakerFSM superdash;

        private void Update()
        {
            HeroController hero = HeroController.instance;
            PlayerData pd = PlayerData.instance;
            InputHandler ih = InputHandler.Instance;
            GameManager gm = GameManager.instance;
            if (hero == null || pd == null || ih == null || gm == null || LS == null || !LS.IsBorrowedLight) return;

            // In town, the Dirtmouth bench only leads back once the Knight has stood up from arriving on it.
            if (Visiting && !Travelling && !pd.atBench) armed = true;
            if (wellRefused && gm.sceneName == LoopChain.HubScene && !hero.cState.transitioning && hero.acceptingInput)
            {
                wellRefused = false;
                Hub.Talk.Say("Only the bench leads back.");
            }

            if (gm.isPaused) return;
            HeroActions a = ih.inputActions;
            if (fakeCharge) { HoldPose(hero, a); return; }
            if (!a.superDash.IsPressed && !a.superDash.WasPressed) return;
            if (!Allowed(out string why))
            {
                if (a.dash.WasPressed && a.superDash.IsPressed && ForThisRun && !loggedWhy)
                {
                    loggedWhy = true;
                    BorrowedLightMod.Instance.Log($"Pocket bench: Super Dash + Dash, but it can't open here ({why})");
                }
                return;
            }

            if (pd.GetBool(nameof(PlayerData.hasSuperDash)))
            {
                if (superdash == null || superdash.gameObject != hero.gameObject)
                    superdash = hero.GetComponents<PlayMakerFSM>().FirstOrDefault(f => f.FsmName == "Superdash");
                string state = superdash != null ? superdash.ActiveStateName : null;
                if ((state == "Ground Charge" || state == "Ground Charged") && a.dash.WasPressed)
                {
                    // Let go early, as releasing before the charge does: no launch on release.
                    superdash.SetState("Charge Cancel Ground");
                    Open(hero, $"Crystal Heart's charge ({state})");
                }
            }
            else if (a.superDash.WasPressed && hero.cState.onGround && hero.acceptingInput && !hero.controlReqlinquished
                && !hero.cState.dashing && !hero.cState.attacking && !hero.cState.recoiling && !hero.cState.transitioning)
                StartPose(hero);
        }

        // Before Crystal Heart: the planted charge pose, no crystals, nothing on release.
        private static void StartPose(HeroController hero)
        {
            fakeCharge = true;
            hero.RelinquishControl();
            hero.StopAnimationControl();
            Rigidbody2D rb = hero.GetComponent<Rigidbody2D>();
            if (rb != null) rb.velocity = Vector2.zero;
            Play(hero, "SD Charge Ground");
        }

        private static void HoldPose(HeroController hero, HeroActions a)
        {
            bool gone = hero.cState.dead || hero.cState.transitioning || hero.cState.recoiling || !hero.cState.onGround;
            if (!gone && a.superDash.IsPressed && a.dash.WasPressed && Allowed(out _))
            {
                EndPose(hero);
                Open(hero, "the charge pose (no Crystal Heart)");
                return;
            }
            if (gone || !a.superDash.IsPressed) EndPose(hero);
        }

        private static void EndPose(HeroController hero)
        {
            fakeCharge = false;
            instance.StartCoroutine(GetUp(hero));
        }

        private static IEnumerator GetUp(HeroController hero)
        {
            float t = Play(hero, "SD Charge Ground End");
            if (t > 0f) yield return new WaitForSeconds(Mathf.Min(t, 0.5f));
            if (hero == null || hero.cState.dead) yield break;
            hero.StartAnimationControl();
            hero.RegainControl();
        }

        private static bool loggedClip;
        private static float Play(HeroController hero, string clip)
        {
            tk2dSpriteAnimator anim = hero.GetComponent<tk2dSpriteAnimator>();
            tk2dSpriteAnimationClip c = anim != null ? anim.GetClipByName(clip) : null;
            if (c == null)
            {
                if (!loggedClip) { loggedClip = true; BorrowedLightMod.Instance.LogWarn($"Pocket bench: the Knight has no \"{clip}\" animation"); }
                return 0f;
            }
            anim.Play(c);
            return c.fps > 0f ? c.frames.Length / c.fps : 0f;
        }

        // ---- Opening ----

        private static void Open(HeroController hero, string how)
        {
            Vector3 at = hero.transform.position;
            float? floor = Hub.FigureBuilder.FloorBelow((Vector2)at + Vector2.up * 0.5f, 6f);
            if (!floor.HasValue)
            {
                BorrowedLightMod.Instance.LogWarn($"Pocket bench: no floor under the Knight at ({at.x:0.0}, {at.y:0.0}); it didn't open");
                return;
            }
            float x = Nudge(at.x, floor.Value);
            LS.PocketLoop = Loop;
            LS.PocketScene = GameManager.instance.sceneName;
            LS.PocketX = x;
            LS.PocketY = floor.Value + floorOffset;
            LS.PocketFacingRight = hero.cState.facingRight;
            LS.PocketReturned = false;
            Spawn(true);
            PlaySound();
            BorrowedLightMod.Instance.Log($"Pocket bench: opened in {LS.PocketScene} at ({x:0.0}, {LS.PocketY:0.0}) from {how} (descent {Loop}; " +
                $"{(Math.Abs(x - at.x) > 0.01f ? $"moved {x - at.x:+0.0;-0.0} off a wall, " : "")}{(townView != null ? "the window shows Dirtmouth's bench" : "no picture of Dirtmouth yet")})");
        }

        /// <summary>Away from a wall the bench would sit in: half its width clear either side, if there's room.</summary>
        private static float Nudge(float x, float floor)
        {
            float half = seatWidth / 2f + 0.1f, y = floor + 0.6f;
            RaycastHit2D l = Physics2D.Raycast(new Vector2(x, y), Vector2.left, half, 1 << 8);
            RaycastHit2D r = Physics2D.Raycast(new Vector2(x, y), Vector2.right, half, 1 << 8);
            if (l.collider != null && r.collider == null) return x + (half - l.distance);
            if (r.collider != null && l.collider == null) return x - (half - r.distance);
            return x;
        }

        private static void PlaySound()
        {
            string name = GS.PocketBenchSound;
            if (string.IsNullOrEmpty(name)) return;
            AudioClip clip = Resources.FindObjectsOfTypeAll<AudioClip>().FirstOrDefault(c => c != null && c.name == name);
            if (clip != null) { Sfx.Play(clip, 0.9f); return; }
            BorrowedLightMod.Instance.Log($"Pocket bench: no sound \"{name}\" loaded; loaded ones with dream or bench in the name: " +
                string.Join(", ", Resources.FindObjectsOfTypeAll<AudioClip>().Where(c => c != null && (c.name.Contains("dream") || c.name.Contains("bench"))).Select(c => c.name).Distinct().ToArray()));
        }

        /// <summary>The pocket bench in this room, where it was opened, with its window (showing Dirtmouth).</summary>
        private static void Spawn(bool grow)
        {
            if (template == null || benchHere != null) return;
            UnityEngine.SceneManagement.Scene room = UnityEngine.SceneManagement.SceneManager.GetSceneByName(LS.PocketScene ?? "");
            if (!room.IsValid() || !room.isLoaded) { BorrowedLightMod.Instance.LogWarn($"Pocket bench: its room {LS.PocketScene} isn't loaded"); return; }
            Transform t = template.transform.GetChild(0);
            benchHere = Instantiate(t.gameObject, new Vector3(LS.PocketX, LS.PocketY, t.position.z), t.rotation);
            benchHere.name = BenchName;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(benchHere, room);
            RespawnMarker marker = benchHere.GetComponent<RespawnMarker>();
            if (marker != null) marker.respawnFacingRight = LS.PocketFacingRight;
            benchHere.SetActive(true);
            if (!LS.PocketReturned)
            {
                portalHere = PocketPortal.Make(SeatMiddle(benchHere.transform), benchHere.transform.position.z + seatDz, seatWidth * GS.PocketCircleScale, townView, grow);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(portalHere.gameObject, room);
            }
        }

        private static Vector3 SeatMiddle(Transform bench) => bench.position + (Vector3)seatOffset;

        // ---- Each room ----

        /// <summary>Every room: the bench copied and pictured in town; the pocket bench back in its room; the window in town during a visit.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (LS == null || !LS.IsBorrowedLight || instance == null) return;
            if (scene == LoopChain.HubScene)
            {
                // 0.9.244: the window back is there the moment town loads (it waited with the picture below, 1.5 s).
                if (Visiting && !Travelling) TownWindow();
                instance.StartCoroutine(InTown());
            }
            // Walked back into the room where it stands, before sitting on it.
            else if (!Travelling && LS.LoopActive && LS.PocketLoop == Loop && scene == LS.PocketScene && !LS.PocketReturned)
            {
                Spawn(false);
                BorrowedLightMod.Instance.Log($"Pocket bench: still standing in {scene}, where it opened");
            }
        }

        private static IEnumerator InTown()
        {
            yield return new WaitForSeconds(1.5f);   // after the game's own fade-in
            if (GameManager.instance == null || GameManager.instance.sceneName != LoopChain.HubScene) yield break;
            GameObject home = HomeBenchObject();
            if (home == null) { BorrowedLightMod.Instance.LogWarn("Pocket bench: no RestBench in Dirtmouth to copy"); yield break; }
            if (template == null) Copy(home);
            if (Travelling) yield break;   // the trip's own pictures and window
            if (Visiting) TownWindow();   // already up unless the bench wasn't found as town loaded
            // A fresh picture of Dirtmouth's bench for the next window (Bretta may be sitting there now).
            if (ForThisRun)
                yield return PocketPortal.Capture(SeatMiddle(home.transform), seatWidth * GS.PocketCircleScale,
                    portalHere != null ? new[] { portalHere.gameObject } : null, s => { if (s != null) townView = s; }, "Dirtmouth's bench");
        }

        /// <summary>During a visit: the window onto the room left, behind Dirtmouth's bench, open already.</summary>
        private static void TownWindow()
        {
            if (portalHere != null || template == null) return;
            GameObject home = HomeBenchObject();
            if (home == null) return;
            portalHere = PocketPortal.Make(SeatMiddle(home.transform), home.transform.position.z + seatDz, seatWidth * GS.PocketCircleScale, roomView, false);
        }

        private static GameObject HomeBenchObject() =>
            FindObjectsOfType<PlayMakerFSM>().Where(f => f != null && f.FsmName == "Bench Control" && f.gameObject.name == HomeBench
                && f.gameObject.scene.name == LoopChain.HubScene).Select(f => f.gameObject).FirstOrDefault();

        /// <summary>Dirtmouth's bench, copied into a switched-off holder kept for the session, with how it stands on its floor.</summary>
        private static void Copy(GameObject home)
        {
            var holder = new GameObject("BorrowedLight Pocket Bench Template");
            holder.SetActive(false);
            DontDestroyOnLoad(holder);
            GameObject copy = Instantiate(home, holder.transform);
            copy.name = BenchName;
            copy.transform.position = home.transform.position;
            // 0.9.243: a tween caught mid-run on Dirtmouth's bench (its lamp) came along and threw on every spawn
            // (iTween.RetrieveArgs: its arguments live in iTween's own list, not on the copy).
            var tweens = copy.GetComponentsInChildren<Component>(true).Where(c => c != null && c.GetType().Name == "iTween").ToList();
            foreach (Component c in tweens) DestroyImmediate(c);
            template = holder;

            Renderer seat = home.GetComponent<Renderer>() ?? home.GetComponentsInChildren<Renderer>().Where(r => r.enabled)
                .OrderBy(r => r.bounds.size.x * r.bounds.size.y).FirstOrDefault();
            if (seat != null)
            {
                seatWidth = Mathf.Max(1f, seat.bounds.size.x);
                seatOffset = (Vector2)(seat.bounds.center - home.transform.position);
                seatDz = Mathf.Max(0.02f, seat.transform.position.z - home.transform.position.z + 0.02f);
            }
            float? floor = Hub.FigureBuilder.FloorBelow((Vector2)home.transform.position + Vector2.up * 0.5f, 6f);
            floorOffset = floor.HasValue ? home.transform.position.y - floor.Value : 0f;
            BorrowedLightMod.Instance.Log($"Pocket bench: Dirtmouth's bench copied ({string.Join(", ", copy.GetComponentsInChildren<Transform>(true).Select(t => t.name).Take(12).ToArray())}; " +
                $"the seat {seatWidth:0.0} wide, {(seat != null ? seat.gameObject.name : "no picture")}; {floorOffset:0.00} above its floor{(floor.HasValue ? "" : " (no floor found)")}; " +
                $"tagged {copy.tag}, {(copy.GetComponent<RespawnMarker>() != null ? "a respawn marker" : "no respawn marker")}" +
                $"{(tweens.Count > 0 ? $"; {tweens.Count} running tween(s) left behind" : "")})");
        }

        // ---- The trips ----

        private void Sat()
        {
            if (Travelling || LS == null || !LS.IsBorrowedLight) return;
            HeroController hero = HeroController.instance;
            string scene = GameManager.instance?.sceneName;
            if (hero == null || scene == null) return;
            if (!Visiting && LS.LoopActive && benchHere != null && scene == LS.PocketScene && LS.PocketLoop == Loop && !LS.PocketReturned
                && Mathf.Abs(hero.transform.position.x - benchHere.transform.position.x) < 3f)
                StartCoroutine(Depart());
            else if (Visiting && scene == LoopChain.HubScene && armed)
            {
                GameObject home = HomeBenchObject();
                if (home != null && Mathf.Abs(hero.transform.position.x - home.transform.position.x) < 3f) StartCoroutine(Return(home));
            }
        }

        /// <summary>
        /// Still sitting after a moment: getting straight up again calls the trip off. 0.9.245: under
        /// Heavy Carapace's full load the bench gives way first (it was spared up to 0.9.244); the trip
        /// waits for the crash and a beat after it, then carries the Knight off in the wreck.
        /// </summary>
        /// <summary>0.9.248: this trip set out from a broken bench (the Knight is pictured in the wreck), so it arrives at one.</summary>
        private static bool fromWreck;

        private static void ArriveBroken(string scene)
        {
            fromWreck = false;
            bool broke = Run.CarapaceBench.BreakOnArrival(scene);
            BorrowedLightMod.Instance.Log(broke ? $"Pocket bench: set out from a wreck, so the bench in {scene} is a wreck too"
                : $"Pocket bench: set out from a wreck, but the bench in {scene} couldn't be broken");
        }

        private static IEnumerator Settle(string scene)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, GS.PocketBenchSitDelay));
            if (!Run.CarapaceBench.Breaking) yield break;
            while (Run.CarapaceBench.Breaking) yield return null;
            if (Run.CarapaceBench.WreckHere != null)
            {
                BorrowedLightMod.Instance.Log($"Pocket bench: the bench gave way under the load; the trip goes on from the wreck after {GS.PocketBenchBrokenBeat:0.0}s");
                yield return new WaitForSeconds(Mathf.Max(0f, GS.PocketBenchBrokenBeat));
            }
        }

        private static bool StillSitting(string scene) =>
            PlayerData.instance != null && PlayerData.instance.atBench && GameManager.instance != null && GameManager.instance.sceneName == scene;

        private static void Hold(bool on)
        {
            PlayerData pd = PlayerData.instance;
            if (on) InputHandler.Instance?.StopAcceptingInput();
            else InputHandler.Instance?.StartAcceptingInput();
            if (pd != null) pd.disablePause = on;
        }

        private IEnumerator Depart()
        {
            string scene = GameManager.instance.sceneName;
            Travelling = true;
            yield return Settle(scene);
            if (!StillSitting(scene) || benchHere == null) { Travelling = false; BorrowedLightMod.Instance.Log("Pocket bench: stood up again before the trip began"); yield break; }
            Hold(true);
            GameObject bench = benchHere;
            Vector3 seat = SeatMiddle(bench.transform);
            float d = seatWidth * GS.PocketCircleScale;
            yield return PocketPortal.Capture(seat, d, portalHere != null ? new[] { portalHere.gameObject } : null, s => roomView = s, $"the bench in {scene}");
            yield return PocketPortal.CaptureSitter(seat, d, bench, Run.CarapaceBench.WreckHere, PocketFade.SetSitter);
            fromWreck = Run.CarapaceBench.WreckHere != null;
            PocketFade.Follow(() => bench != null ? SeatMiddle(bench.transform) : seat, d);
            yield return PocketFade.Cover(GS.PocketBenchFade);

            PlayerData pd = PlayerData.instance;
            soulKept = pd.MPCharge + pd.MPReserve;
            LS.PocketGeoOut = pd.geo;
            departedAt = Time.time;
            LS.PocketVisit = true;
            LS.LoopActive = false;
            armed = false;
            BorrowedLightMod.RespawnAtHomeBench();
            BorrowedLightMod.Instance.Log($"Pocket bench: to Dirtmouth from {scene} (descent {Loop} waits; {soulKept} soul, {pd.geo} Geo)");
            Arriving = true;
            GameManager.instance.ReadyForRespawn(false);

            yield return Arrive(LoopChain.HubScene, () => HomeBenchObject()?.transform, "Dirtmouth");
            if (fromWreck) ArriveBroken(LoopChain.HubScene);
            GameObject home = HomeBenchObject();
            if (home != null && GameManager.instance.sceneName == LoopChain.HubScene)
            {
                portalHere = PocketPortal.Make(SeatMiddle(home.transform), home.transform.position.z + seatDz, d, roomView, false);
                yield return Glide(() => home != null ? SeatMiddle(home.transform) : Vector3.zero, d);
            }
            yield return PocketFade.Reveal(GS.PocketBenchFade);
            Arriving = false;
            Hold(false);
            Travelling = false;
        }

        private IEnumerator Return(GameObject home)
        {
            Travelling = true;
            yield return Settle(LoopChain.HubScene);
            if (!StillSitting(LoopChain.HubScene) || home == null) { Travelling = false; BorrowedLightMod.Instance.Log("Pocket bench: stood up again before the trip back began"); yield break; }
            Hold(true);
            Vector3 seat = SeatMiddle(home.transform);
            float d = seatWidth * GS.PocketCircleScale;
            yield return PocketPortal.Capture(seat, d, portalHere != null ? new[] { portalHere.gameObject } : null, s => { if (s != null) townView = s; }, "Dirtmouth's bench");
            yield return PocketPortal.CaptureSitter(seat, d, home, Run.CarapaceBench.WreckHere, PocketFade.SetSitter);
            fromWreck = Run.CarapaceBench.WreckHere != null;
            PocketFade.Follow(() => home != null ? SeatMiddle(home.transform) : seat, d);
            yield return PocketFade.Cover(GS.PocketBenchFade);

            PlayerData pd = PlayerData.instance;
            soulKept = pd.MPCharge + pd.MPReserve;
            int spent = LS.PocketGeoOut - pd.geo;
            LS.LoopStartGeo -= spent;   // Geo spent in town isn't the descent's loss
            float away = Time.time - departedAt;
            if (departedAt > 0f) BorrowedLightMod.Instance.ShiftLoopClock(away);
            LS.PocketVisit = false;
            LS.LoopActive = true;
            HoldRespawn = true;
            pd.SetString(nameof(PlayerData.respawnScene), LS.PocketScene);
            pd.SetString(nameof(PlayerData.respawnMarkerName), BenchName);
            pd.SetInt(nameof(PlayerData.respawnType), 1);
            BorrowedLightMod.Instance.Log($"Pocket bench: back to {LS.PocketScene} after {away:0}s in town ({(spent != 0 ? $"{spent:+#;-#} Geo spent there, " : "")}the clock skips the visit; {soulKept} soul)");
            Arriving = true;
            GameManager.instance.ReadyForRespawn(false);

            string room = LS.PocketScene;
            yield return Arrive(room, () => benchHere != null ? benchHere.transform : null, room);
            HoldRespawn = false;
            if (fromWreck) ArriveBroken(room);
            GameObject bench = benchHere;
            if (bench != null) yield return Glide(() => bench != null ? SeatMiddle(bench.transform) : Vector3.zero, d);
            yield return PocketFade.Reveal(GS.PocketBenchFade);
            Arriving = false;
            LS.PocketReturned = true;
            if (portalHere != null) portalHere.Close(GS.PocketBenchCloseTime);
            Hold(false);
            Travelling = false;
            // Respawns go back to Dirtmouth's bench as usual (the mod's own rule mid-descent) now the trip's over.
        }

        /// <summary>
        /// (0.9.243) The white circle, held where the old bench was through the load, glides across to the
        /// new one once the camera has settled on it.
        /// </summary>
        private static IEnumerator Glide(Func<Vector3> seat, float d)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, GS.PocketBenchSettle));
            yield return PocketFade.Glide(seat, d, GS.PocketBenchGlide);
        }

        /// <summary>Waits for the Knight resting on the bench in the new room, then puts their soul back and their hazard spot here.</summary>
        private static IEnumerator Arrive(string scene, Func<Transform> bench, string what)
        {
            float waited = 0f;
            while (waited < 20f)
            {
                yield return null;
                waited += Time.unscaledDeltaTime;
                HeroController h = HeroController.instance;
                if (h != null && GameManager.instance != null && GameManager.instance.sceneName == scene && !h.cState.transitioning
                    && PlayerData.instance.atBench && bench() != null) break;
            }
            HeroController hero = HeroController.instance;
            if (waited >= 20f || hero == null)
            {
                BorrowedLightMod.Instance.LogWarn($"Pocket bench: the Knight didn't arrive resting in {what} within 20 s " +
                    $"(in {GameManager.instance?.sceneName}, at a bench {PlayerData.instance?.atBench}); the screen is cleared");
                HoldRespawn = false;
                yield break;
            }
            yield return new WaitForSeconds(0.2f);
            int now = PlayerData.instance.MPCharge + PlayerData.instance.MPReserve;
            if (soulKept > now) hero.AddMPCharge(soulKept - now);
            hero.SetHazardRespawn(hero.transform.position, hero.cState.facingRight);
            BorrowedLightMod.Instance.Log($"Pocket bench: arrived resting in {what} after {waited:0.0}s (soul back to {PlayerData.instance.MPCharge + PlayerData.instance.MPReserve})");
        }
    }
}

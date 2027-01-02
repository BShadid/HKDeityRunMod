using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BorrowedLight.Generation;
using BorrowedLight.Hub;
using BorrowedLight.Safety;
using Modding;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BorrowedLight.Challenges
{
    /// <summary>
    /// Running a challenge course, behind Dirtmouth's left or right exit, between descents.
    ///
    /// Entering: the exit needs the course's abilities, and the left course one attempt per loop.
    /// Inside, the course's rooms lead only onward (and back the way you came); every other exit is
    /// sealed. Taking the token at the end clears it: the side's favor is granted and the Knight is
    /// sent home.
    ///
    /// One straight run: an attempt ends when you leave, whichever way. Walking back out to
    /// Dirtmouth gives up. Dying on the left course spits you out into Dirtmouth (the run goes on);
    /// on the right course death is real, as in the White Palace. Save and Quit ends an attempt and
    /// wakes the Knight at the Dirtmouth bench; on the right course it's only allowed on a safe spot
    /// (the pause menu's Quit is greyed out elsewhere, see QuitGuard). Closing the game mid-course on
    /// the right instead is the coward's way out: the Knight still wakes at the bench, but Elderbug
    /// knows, and the run's nightmare count goes up. He isn't angry.
    /// </summary>
    internal static class ChallengeRun
    {
        private static LocalSettings LS => BorrowedLightMod.LS;

        public static ChallengeCourse Current => LS?.ChallengeSide == null ? null : ChallengeCourses.For(LS.ChallengeSide);
        public static bool Active => LS != null && LS.IsBorrowedLight && LS.ChallengeSide != null;

        /// <summary>Set when a save is loaded: the next room entered may be waking from a course.</summary>
        private static bool justLoaded;
        private static bool saveOnArrival;
        private static string ending;           // "clear" or "fail", while being sent home
        private static List<Vector3> safeHere = new List<Vector3>();
        private static bool safeRoom;
        private static float safeRadius = 5f;
        private static bool onSafeSpot;

        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Challenge door check failed: {e}"); }
                MindCourse.Quiet = Active && (Current?.Id == MindCourse.Id || Current?.Id == StormCourse.Id) && Current.Has(info.SceneName);
                orig(self, info);
            };
            ModHooks.TakeHealthHook += SpareDeath;
            ModHooks.HeroUpdateHook += TrackSafeSpot;
            On.UIManager.UIReturnToMainMenu += (orig, self) =>
            {
                if (!QuitAllowed())
                {
                    // The menu's Quit is greyed out off a safe spot; this catches any other way to it.
                    BorrowedLightMod.Instance.Log("Challenge: Save and Quit refused off a safe spot on the right course");
                    self.TogglePauseGame();
                    return;
                }
                if (Active)
                {
                    MindCourse.Quiet = false;
                    LS.ChallengeQuitClean = true;   // a proper Save and Quit: the save made now says so
                    BorrowedLightMod.Instance.Log($"Challenge: Save and Quit on the {LS.ChallengeSide} course{(onSafeSpot ? ", on a safe spot" : "")}");
                }
                orig(self);
            };
            QuitGuard.Install();
            // A bench sat on mid-course must not become where the Knight wakes.
            ModHooks.SetPlayerStringHook += (name, value) =>
                Active && (name == nameof(PlayerData.respawnScene) || name == nameof(PlayerData.respawnMarkerName))
                    ? (name == nameof(PlayerData.respawnScene) ? LoopChain.HubScene : "RestBench")
                    : value;
        }

        public static void OnLoad() => justLoaded = true;

        // ---------------------------------------------------------------- the way in

        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            if (LS == null || !LS.IsBorrowedLight || string.IsNullOrEmpty(info.SceneName)) return;
            if (Blessings.PocketBench.Travelling) return;   // 0.9.242: the pocket bench's trip, whatever room it ends in

            if (from == LoopChain.HubScene && !Active)
            {
                ChallengeCourse c = ChallengeCourses.All.FirstOrDefault(x => x.TownLeadsTo == info.SceneName);
                if (c == null) return;
                c = ChallengeCourses.For(c.Side);
                if (c.Side == "Right" && TrainingGround.Open && !LS.LoopActive && !LS.PocketVisit) { TrainingGround.Go(info); return; }
                string refusal = Refusal(c);
                if (refusal != null)
                {
                    BorrowedLightMod.Instance.Log($"Challenge: the {c.Side} way is shut ({refusal})");
                    Back(info, c.TownGate);
                    pendingNotice = refusal;
                    return;
                }
                Start(c, info);
                return;
            }

            // Inside a course, only its own rooms and home: anything else goes back where it came from.
            ChallengeCourse course = Current;
            if (course == null) return;
            int here = course.IndexOf(from), side = course.SideOf(from);
            if (here < 0 && side < 0) return;
            string to = info.SceneName;
            if (here < 0)
            {
                // A side room leads back to its own, and nowhere else.
                if (to == course.Rooms[side].Scene || to == LoopChain.HubScene || to.StartsWith("Menu_") || to.StartsWith("Quit_")) return;
                info.SceneName = from;
                info.EntryGateName = course.Rooms[side].SideEntry;
                return;
            }
            // 0.9.261: an exit whose own machine sends the Knight to its base-game room (the temple's door).
            CourseRoom room = course.Rooms[here];
            if (room.ExitLeadsTo != null && to == room.ExitLeadsTo && here + 1 < course.Rooms.Count)
            {
                BorrowedLightMod.Instance.Log($"Challenge: {from}[{room.Exit}] led to {to}; on into {course.Rooms[here + 1].Scene}[{course.Rooms[here + 1].Entry}]");
                info.SceneName = course.Rooms[here + 1].Scene;
                info.EntryGateName = course.Rooms[here + 1].Entry;
                return;
            }
            if (to == LoopChain.HubScene || course.Has(to) || to.StartsWith("Menu_") || to.StartsWith("Quit_")) return;
            BorrowedLightMod.Instance.Log($"Challenge: {from} led to {to}; back into {from}[{course.Rooms[here].Entry}]");
            info.SceneName = from;
            info.EntryGateName = course.Rooms[here].Entry;
        }

        /// <summary>Why the course can't be entered now, or null if it can.</summary>
        private static string Refusal(ChallengeCourse c)
        {
            if (LS.LoopActive || LS.PocketVisit) return "The way out of town is quiet. Come back between descents.";
            // The abilities are checked even in dev mode (0.8.1 let the left course be entered with
            // one claw half, and its first room needs both): "Give course abilities" or
            // ChallengesIgnoreAbilities skip them on purpose.
            if (!BorrowedLightMod.GS.ChallengesIgnoreAbilities)
            {
                Dictionary<string, int> have = Abilities.Current();
                if (c.Needs.Any(n => !have.TryGetValue(n, out int v) || v <= 0)) return c.NeedsText;
                if (c.Also?.Invoke() is string also) return also;
            }
            if (BorrowedLightMod.GS.DevMode) return null;   // dev mode: any time, as often as you like
            if ((c.Side == "Left" && LS.LeftFavor) || (c.Side == "Right" && LS.RightFavor))
                return "You've run this course already, and its favor is yours.";
            if (c.OncePerLoop && LS.LeftAttemptLoop == LS.LoopsCompleted)
                return "You've had your try at this course. It opens again after your next descent.";
            return null;
        }

        /// <summary>Why the last way out was refused, said once the Knight is back in Dirtmouth.</summary>
        private static string pendingNotice;

        private static void Back(GameManager.SceneLoadInfo info, string gate)
        {
            info.SceneName = LoopChain.HubScene;
            info.EntryGateName = gate;
        }

        private static void Start(ChallengeCourse c, GameManager.SceneLoadInfo info)
        {
            ChallengeCourses.EnsureToken(c);
            if (BorrowedLightMod.GS.DevMode) ChallengeCourses.RefreshToken(c);   // cleared before: run it again
            LS.ChallengeSide = c.Side;
            LS.ChallengeQuitClean = false;
            if (c.OncePerLoop) LS.LeftAttemptLoop = LS.LoopsCompleted;
            LS.ChallengeAttempts.TryGetValue(c.Side, out int n);
            LS.ChallengeAttempts[c.Side] = n + 1;
            BorrowedLightMod.RespawnAtHomeBench();
            saveOnArrival = true;
            ending = null;

            int first = 0;
            if (c.Id == MindCourse.Id) { MindCourse.OnStart(); first = MindCourse.FirstRoom; }
            if (c.Id == StormCourse.Id) { StormCourse.OnStart(); first = StormCourse.FirstRoom; }
            if (c.Id == DinnerParty.Id) DinnerParty.OnStart();
            if (c.Id == HighTable.Id) HighTable.OnStart(info);
            info.SceneName = c.Rooms[first].Scene;
            info.EntryGateName = c.Rooms[first].Entry;
            BorrowedLightMod.Instance.Log($"Challenge: {c.Side} attempt {n + 1} begins{(BorrowedLightMod.GS.DevMode ? " (dev mode)" : "")}, {c.Name}: in at {c.Rooms[first].Scene}[{c.Rooms[first].Entry}]" +
                                     (c.DeathIsReal ? "; death is real" : "; a death sends you home"));
        }

        // ---------------------------------------------------------------- inside

        /// <summary>Every room change, in any Borrowed Light save.</summary>
        public static void OnRoomEntered(string scene)
        {
            if (LS == null || !LS.IsBorrowedLight) return;

            if (justLoaded)
            {
                justLoaded = false;
                if (Active) { Wake(); return; }
            }

            if (scene == LoopChain.HubScene)
            {
                if (pendingNotice != null) { string n = pendingNotice; pendingNotice = null; SayWhenSettled(n); }
                if (Active) Home();
                return;
            }

            ChallengeCourse c = Current;
            if (c == null) return;
            int i = c.IndexOf(scene), side = c.SideOf(scene);
            if (i < 0 && side < 0) return;

            SafeGround.Reset();
            if (c.Id == DinnerParty.Id || c.Id == HighTable.Id) DinnerParty.Prepare(scene);   // its door, before the doors are seen to
            if (i >= 0) Wire(c, i);
            else
            {
                CourseRoom of = c.Rooms[side];
                foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene.name == scene))
                    if (SameGate(tp.gameObject.name, of.SideEntry)) Point(tp, of.Scene, of.SideGate);
                    else Rewiring.Seal(scene, tp);
                i = side;
            }
            if (c.Id == "ShellInACell") ShellInACell.OnRoomEntered(scene);
            else if (c.Id == MindCourse.Id) MindCourse.OnRoomEntered(scene);
            else if (c.Id == StormCourse.Id) StormCourse.OnRoomEntered(scene);
            else if (c.Id == DinnerParty.Id) DinnerParty.OnRoomEntered(scene);
            else if (c.Id == HighTable.Id) DinnerParty.OnRoomEntered(scene, true);
            List<SafeSpot> spots = c.Safe.Where(s => s.Scene == scene).ToList();
            safeRoom = spots.Any(s => s.Gate == null && s.At == null);
            safeRadius = spots.Select(s => s.Radius).DefaultIfEmpty(5f).Max();
            safeHere = spots.Where(s => s.Gate != null).Select(s => ArrivalPoint(scene, s.Gate)).Where(p => p.HasValue).Select(p => p.Value)
                .Concat(spots.Where(s => s.At.HasValue).Select(s => (Vector3)s.At.Value)).ToList();
            onSafeSpot = safeRoom;
            BorrowedLightMod.Instance.Log($"Challenge: room {i + 1} of {c.Rooms.Count}, {scene}" +
                                     (safeRoom ? "; a safe room" : safeHere.Count > 0 ? $"; {safeHere.Count} safe spot(s)" : ""));

            if (saveOnArrival)
            {
                saveOnArrival = false;
                SaveNow("Challenge: saved at the start of the attempt");   // so closing the game mid-course is seen on the next load
            }
        }

        /// <summary>The room's onward exit and its way back are live; every other exit is sealed.</summary>
        private static void Wire(ChallengeCourse c, int i)
        {
            CourseRoom room = c.Rooms[i];
            foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene.name == room.Scene))
            {
                string gate = tp.gameObject.name;
                // 0.9.280 (user: couldn't leave the arena): a tall doorway can be two transition points, the
                // second named "left1 (1)"; it was sealed (a hazard respawn) though it's the same way out.
                if (SameGate(gate, room.Exit) && i + 1 < c.Rooms.Count) Point(tp, c.Rooms[i + 1].Scene, c.Rooms[i + 1].Entry);
                else if (SameGate(gate, room.SideGate)) Point(tp, room.SideScene, room.SideEntry);
                else if (SameGate(gate, room.Entry))
                {
                    if (i == 0) Point(tp, LoopChain.HubScene, c.TownGate);
                    else Point(tp, c.Rooms[i - 1].Scene, c.Rooms[i - 1].Exit);
                }
                else if (gate.StartsWith("door_dream"))   // 0.11.22: where a dream lets the Knight out is no way out (Lurien's, in the middle of his floor)
                {
                    Collider2D dream = tp.GetComponent<Collider2D>();
                    if (dream != null) dream.enabled = false;
                }
                else Rewiring.Seal(room.Scene, tp);
            }
        }

        private static bool SameGate(string gate, string name) => !string.IsNullOrEmpty(name) && (gate == name || gate.StartsWith(name + " ("));

        private static void Point(TransitionPoint tp, string scene, string gate)
        {
            tp.targetScene = scene;
            tp.entryPoint = gate;
            Collider2D trigger = tp.GetComponent<Collider2D>();
            if (trigger != null) trigger.enabled = true;
        }

        private static Vector3? ArrivalPoint(string scene, string gate)
        {
            TransitionPoint tp = Object.FindObjectsOfType<TransitionPoint>().FirstOrDefault(t => t.gameObject.scene.name == scene && t.gameObject.name == gate);
            if (tp == null) return null;
            return tp.respawnMarker != null ? tp.respawnMarker.transform.position : tp.transform.position;
        }

        /// <summary>Whether the Knight stands on a safe spot (on the ground within its radius, or anywhere in a safe room).</summary>
        private static void TrackSafeSpot()
        {
            if (!Active || ending != null) return;
            HeroController hero = HeroController.instance;
            if (hero == null) return;
            bool safe = !(StormCourse.Fighting && Current?.Id == StormCourse.Id) && !HighTable.Lent && (safeRoom || safeHere.Count > 0 && hero.cState.onGround
                                     && safeHere.Any(p => Vector2.Distance(p, hero.transform.position) <= safeRadius));
            if (safe != onSafeSpot)
            {
                onSafeSpot = safe;
                BorrowedLightMod.Instance.Log(safe ? "Challenge: on a safe spot (Save and Quit allowed)" : "Challenge: off the safe spot");
            }
        }

        /// <summary>Save and Quit: anywhere but on the right course, where only on a safe spot.</summary>
        public static bool QuitAllowed()
        {
            ChallengeCourse c = Current;
            if (c == null || !c.DeathIsReal || onSafeSpot || ending != null) return true;
            HeroController hero = HeroController.instance;
            return hero == null || hero.cState.dead;   // a real death's own way back to the menu
        }

        /// <summary>
        /// The left course doesn't kill (nor does any course in dev mode): a blow that would spits the
        /// Knight out into Dirtmouth instead.
        /// </summary>
        private static int SpareDeath(int damage)
        {
            ChallengeCourse c = Current;
            if (c == null || (c.DeathIsReal && !BorrowedLightMod.GS.DevMode) || ending != null || damage <= 0 || PlayerData.instance == null) return damage;
            int left = PlayerData.instance.GetInt(nameof(PlayerData.health)) + PlayerData.instance.GetInt(nameof(PlayerData.healthBlue));
            if (damage < left) return damage;

            BorrowedLightMod.Instance.Log($"Challenge: a fatal blow on the {c.Side} course; sent home instead{(c.DeathIsReal ? " (dev mode)" : "")}");
            ending = "fail";
            GameManager.instance.StartCoroutine(SendHomeSoon(c, 0.6f));
            return 0;
        }

        // ---------------------------------------------------------------- the way out

        /// <summary>The token: the course is cleared.</summary>
        /// <param name="said">Its words have been said already (0.11.3: the Sage's, on the shaman's own card): straight home.</param>
        public static void Finish(string side, bool said = false)
        {
            ChallengeCourse c = Current;
            if (c == null || c.Side != side)
            {
                BorrowedLightMod.Instance.LogWarn($"Challenge: the {side} token was taken outside its course");
                return;
            }
            ending = "clear";
            if (c.Id == StormCourse.Id) TrainingGround.OpenLift();
            if (side == "Left") LS.LeftFavor = true; else LS.RightFavor = true;
            LS.ChallengeClears.TryGetValue(side, out int n);
            LS.ChallengeClears[side] = n + 1;

            Blessings.Deity d = Blessings.DeityTable.Get(LS.Deity);
            string favor = d == null ? null : side == "Left" ? d.LeftFavor : d.RightFavor;
            string favorName = d == null ? null : side == "Left" ? d.LeftName : d.RightName;
            if (favor != null && favorName != null) favor = $"<b>{favorName}</b>: {favor}";
            if (favor != null && side == "Right" && d.RightExtraName != null) favor += $".<br><b>{d.RightExtraName}</b>: {d.RightExtraFavor}";
            BorrowedLightMod.Instance.Log($"Challenge: {side} course cleared; favor granted: {favor ?? "(none: Go Alone)"}");
            if (said && c.WalkOut) { WayOutOpen(c); return; }   // 0.11.22: and out on their own feet (the Sage's climb)
            if (said) { GameManager.instance.StartCoroutine(SendHomeSoon(c, 0.8f)); return; }
            string text = d == null || LS.Deity == "Alone"
                ? "The course is run, start to finish.<br>No god watched. That was the point."
                : side == "Left" && d.LeftWon != null ? $"The course is run, start to finish.<page>{d.Name} is pleased.<br><b>{favorName}</b>: {d.LeftWon}"
                : $"The course is run, start to finish.<page>{d.Name} is pleased.<br>{favor}." +
                  ((side == "Left" ? d.LeftHow : d.RightHow) is string how ? $"<page>{how}" : "");
            // 0.9.279 (user): from Shell in a Cell the Knight walks out of the arena themselves: its way in now
            // leads home (the gates are open), rather than being sent there.
            if (c.WalkOut) Talk.Say(text, afterwards: () => WayOutOpen(c));
            else Talk.Say(text, afterwards: () => GameManager.instance.StartCoroutine(SendHomeSoon(c, 0.2f)));
        }

        private static void WayOutOpen(ChallengeCourse c)
        {
            CourseRoom last = c.Rooms[c.Rooms.Count - 1];
            int n = 0;
            foreach (TransitionPoint tp in Object.FindObjectsOfType<TransitionPoint>().Where(t => t.gameObject.scene.name == last.Scene && SameGate(t.gameObject.name, last.Entry)))
            {
                Point(tp, LoopChain.HubScene, c.TownGate);
                n++;
            }
            // Any part of that doorway sealed before is opened again.
            foreach (GameObject g in Object.FindObjectsOfType<GameObject>().Where(o => o.scene.name == last.Scene && o.name.StartsWith("BorrowedLight Sealed ") && SameGate(o.name.Substring("BorrowedLight Sealed ".Length), last.Entry)).ToList())
            {
                Safety.SafeGround.RemoveSealedExit(g.transform.position);
                Object.Destroy(g);
                n++;
            }
            // 0.9.284 (user: still stuck in the arena's hallway): the Colosseum has an "Exit Blocker" (terrain, just
            // inside left1) that its own trial removes once won; with the trial switched off it stayed.
            int blockers = 0;
            foreach (GameObject g in Object.FindObjectsOfType<GameObject>().Where(o => o.scene.name == last.Scene && o.name.StartsWith("Exit Blocker")).ToList())
            {
                g.SetActive(false);
                blockers++;
            }
            BorrowedLightMod.Instance.Log($"Challenge: the way out of {last.Scene} ({last.Entry}) leads home now ({n}); {(blockers > 0 ? $"{blockers} exit blocker(s) taken away; " : "")}walk out when ready");
            if (n == 0) GameManager.instance.StartCoroutine(SendHomeSoon(c, 0.2f));
        }

        private static IEnumerator SendHomeSoon(ChallengeCourse c, float delay)
        {
            yield return new WaitForSeconds(delay);
            // 0.9.279 (user: the sound stuttered as the screen faded on a death): the arena's music faded out
            // first, and no more blows while the Knight is carried off.
            if (c.Id == "ShellInACell") ShellInACell.Leaving();
            if (HeroController.instance != null) HeroController.instance.cState.invulnerable = true;
            HeroController.instance?.RelinquishControl();
            GameManager.instance.BeginSceneTransition(new GameManager.SceneLoadInfo
            {
                IsFirstLevelForPlayer = false,
                SceneName = LoopChain.HubScene,
                HeroLeaveDirection = c.TownGate.StartsWith("left") ? GlobalEnums.GatePosition.left : GlobalEnums.GatePosition.right,
                EntryGateName = c.TownGate,
                EntryDelay = 0f,
                PreventCameraFadeOut = false,
                WaitForSceneTransitionCameraFade = true,
                Visualization = GameManager.SceneLoadVisualizations.Default,
                AlwaysUnloadUnusedAssets = false,
            });
        }

        /// <summary>Back in Dirtmouth with a course running: cleared, spat out, or turned back.</summary>
        private static void Home()
        {
            ChallengeCourse c = Current;
            string how = ending ?? "gave up";
            End(how);
            if (how == "clear" && LS.Deity != "Alone") Blessings.BlessingPane.ShowUnlock(c.Side);
            if (how == "fail")
                SayWhenSettled(c.OncePerLoop && !BorrowedLightMod.GS.DevMode
                    ? "You come to in Dirtmouth, aching. The course spat you out.<br>It opens again after your next descent."
                    : "You come to in Dirtmouth, aching. The course spat you out.");
            else if (how == "gave up")
                SayWhenSettled(c.OncePerLoop && !BorrowedLightMod.GS.DevMode
                    ? "You turned back. The way closes behind you until your next descent."
                    : "You turned back. The course will wait.");
        }

        /// <summary>
        /// A save loaded with a course running: the Knight woke at the Dirtmouth bench. A proper Save
        /// and Quit is just a rest. Closing the game on the left course is let go; on the right
        /// course, where Quit is only allowed on safe spots, it was a way round death: Elderbug knows.
        /// </summary>
        private static void Wake()
        {
            ChallengeCourse c = Current;
            if (LS.ChallengeQuitClean || c == null || !c.DeathIsReal)
            {
                End(LS.ChallengeQuitClean ? "rested" : "woke (game closed on the left course)");
                SayWhenSettled("You rested, and made your way home.");
                return;
            }
            LS.Nightmares++;
            End("nightmare");
            Hub.ElderbugShrink.Refresh();   // 0.9.261: he's 5% bigger for each one
            GameManager.instance.StartCoroutine(ElderbugSays(ElderbugKnows(LS.Nightmares), LS.Nightmares));
        }

        /// <summary>He can't prove anything. He doesn't need to.</summary>
        private static string ElderbugKnows(int n)
        {
            switch (n)
            {
                case 1: return "Oh. You're back.<br>...Sleep well?";
                case 2: return "Bad dreams again.<br>They always stop at the worst part, don't they.";
                case 3: return "I didn't see you come in.<br>I never do.";
                default: return "...<br>I'm not angry.";
            }
        }

        /// <summary>
        /// 0.9.267 (user): Elderbug says his Nightmare line in his own voice (a clip from his machines, a
        /// different one each time where he has several), in an NPC's box, with no "Elderbug:" in the text.
        /// </summary>
        private static IEnumerator ElderbugSays(string text, int n)
        {
            float waited = 0f;
            yield return new WaitForSeconds(0.8f);
            HeroController hero = HeroController.instance;
            while (waited < 8f && (hero == null || hero.cState.transitioning || !hero.CanInput()))
            {
                waited += 0.1f;
                yield return new WaitForSeconds(0.1f);
                hero = HeroController.instance;
            }
            GameObject elder = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Elderbug").Select(t => t.gameObject).FirstOrDefault();
            List<AudioClip> clips = elder == null ? new List<AudioClip>() : Blessings.ShadeAllyBody.FsmValues(elder).Select(v => v.value).OfType<AudioClip>()
                .Where(c => c != null).Distinct().ToList();
            List<AudioClip> voice = clips.Where(c => c.name.ToLower().Contains("elder")).ToList();
            if (voice.Count == 0) voice = clips;
            AudioClip clip = voice.Count > 0 ? voice[(Mathf.Max(1, n) - 1) % voice.Count] : null;
            BorrowedLightMod.Instance.Log($"Challenge: Elderbug's nightmare line {n} {(elder == null ? "(he wasn't found; said without him)" : "")}in his voice {clip?.name ?? "(none found)"}; his clips: {(clips.Count > 0 ? string.Join(", ", clips.Select(c => c.name).ToArray()) : "none")}");
            Talk.Say(text, ItemChanger.TextType.LeftLore, elder != null ? elder.transform.position : (Vector3?)null);
            if (clip != null) { yield return new WaitForSeconds(0.3f); Sfx.Play(clip); }
        }

        private static void End(string how)
        {
            BorrowedLightMod.Instance.Log($"Challenge: the {LS.ChallengeSide} attempt ends: {how}" + (how == "nightmare" ? $" (nightmares: {LS.Nightmares})" : ""));
            MindCourse.OnEnd();
            StormCourse.OnEnd();
            HighTable.OnEnd();
            LS.ChallengeSide = null;
            LS.ChallengeQuitClean = false;
            ending = null;
            saveOnArrival = false;
            safeHere.Clear();
            safeRoom = false;
            onSafeSpot = false;
            HeroController.instance?.RegainControl();
        }

        internal static void SayWhenSettled(string text) => GameManager.instance.StartCoroutine(SayWhenSettledRoutine(text));

        private static IEnumerator SayWhenSettledRoutine(string text)
        {
            float waited = 0f;
            yield return new WaitForSeconds(0.8f);
            HeroController hero = HeroController.instance;
            while (waited < 8f && (hero == null || hero.cState.transitioning || !hero.CanInput()))
            {
                waited += 0.1f;
                yield return new WaitForSeconds(0.1f);
                hero = HeroController.instance;
            }
            Talk.Say(text);
        }

        /// <summary>Saves the game now, whichever SaveGame overload this game version has.</summary>
        internal static void SaveNow(string said)
        {
            try
            {
                GameManager gm = GameManager.instance;
                MethodInfo m = typeof(GameManager).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(x => x.Name == "SaveGame")
                    .OrderBy(x => x.GetParameters().Length)
                    .FirstOrDefault(x => x.GetParameters().All(p => p.ParameterType == typeof(Action<bool>)));
                if (m == null) { BorrowedLightMod.Instance.LogWarn("Save: couldn't find a way to save"); return; }
                m.Invoke(gm, m.GetParameters().Length == 0 ? new object[0] : new object[] { null });
                BorrowedLightMod.Instance.Log(said);
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Save: couldn't save: {e.Message}"); }
        }
    }
}

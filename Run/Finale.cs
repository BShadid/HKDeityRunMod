using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BorrowedLight.Generation;
using BorrowedLight.Guardians;
using HutongGames.PlayMaker;
using Wait = HutongGames.PlayMaker.Actions.Wait;
using Modding;
using UnityEngine;

namespace BorrowedLight.Run
{
    /// <summary>
    /// The end of a run (0.9.65): the Pure Vessel.
    ///
    /// After the last loop (GS.FinaleAfterLoop, 12), the next drop down the well is a dream: the
    /// Knight wakes in Godhome's arena for the Pure Vessel (GG_Hollow_Knight, at Attuned), the
    /// vessel a god made with no will of its own, to face the one a deity's blessing made instead.
    ///
    /// Won: the run is complete. Lost: the run is over, as any death in a run is (a death in Godhome
    /// would only be a dream; here it isn't). Either way the dream returns the Knight to Dirtmouth,
    /// the run summary shows, the run goes into the record (GS.RunHistory), and the game goes back
    /// to the menu. A won save goes on (0.9.70): loaded again, the Knight is in Dirtmouth and the
    /// well keeps leading down, loop 13 of 12 and on. A lost one is broken like any Steel Soul save.
    /// Winning unlocks The Many.
    ///
    /// Deaths in loops are recorded too, as they happen (the base game ends the save itself).
    /// </summary>
    internal static class Finale
    {
        public const string Scene = "GG_Hollow_Knight";
        internal const string EntryGate = "door_dreamEnter";
        internal const string ReturnGate = "door_dreamReturn";   // Dirtmouth has one, by Grimm's tent

        private static LocalSettings LS => BorrowedLightMod.LS;
        private static float fightStart;
        private static bool summaryShown;
        private static bool welcomedBack;

        /// <summary>The Pure Vessel, watched like a guardian (its fall; the Shade's Easter egg).</summary>
        private static readonly GuardianInfo Boss = new GuardianInfo
        {
            Id = "Pure_Vessel",
            Name = "Pure Vessel",
            Tier = 5,
            Scene = Scene,
            BossObjects = new[] { "HK Prime" },
            BossCount = 1,
        };

        /// <summary>The Knight is in the finale's arena and it isn't settled yet.</summary>
        public static bool InFight =>
            LS != null && LS.IsBorrowedLight && LS.FinaleOutcome == null && GameManager.instance != null && GameManager.instance.sceneName == Scene;

        /// <summary>The Pure Vessel has fallen in this save: its loops go on past the last (0.9.70).</summary>
        public static bool Beaten => LS != null && LS.IsBorrowedLight && LS.FinaleOutcome == "won";

        /// <summary>The next drop down the well goes to the finale.</summary>
        public static bool Due =>
            LS != null && LS.IsBorrowedLight && !LS.LoopActive && !LS.PocketVisit && LS.FinaleOutcome == null && !LS.RunOver
            && (LS.LoopsCompleted >= BorrowedLightMod.GS.FinaleAfterLoop || BorrowedLightMod.GS.TestFinale);

        public static void Hook()
        {
            On.GameManager.BeginSceneTransition += (orig, self, info) =>
            {
                try { Redirect(self.sceneName, info); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Finale: {e}"); }
                // A lost Godhome fight keeps the Knight where the run ended (0.9.76): the dream's own way
                // home is refused; only the trip to the menu goes ahead.
                if (heldIn != null && self.sceneName == heldIn && info.SceneName != null
                    && !info.SceneName.StartsWith("Menu_") && !info.SceneName.StartsWith("Quit_"))
                {
                    BorrowedLightMod.Instance.Log($"Godhome: the run ended in {heldIn}; the way to {info.SceneName}[{info.EntryGateName}] is refused");
                    return;
                }
                orig(self, info);
            };
            ModHooks.BeforePlayerDeadHook += OnDeath;
        }

        private static void Redirect(string from, GameManager.SceneLoadInfo info)
        {
            if (LS == null || !LS.IsBorrowedLight) return;

            // Down the well after the last loop: into the dream.
            if (Due && from == LoopChain.HubScene && info.SceneName == LoopChain.StartScene)
            {
                // The way first, so nothing below can leave the Knight on an ordinary descent (0.9.65's
                // setup threw before the scene was changed, and the well led to Crossroads_01).
                info.SceneName = Scene;
                info.EntryGateName = EntryGate;
                // As a Hall of Gods statue sends you (0.9.67): 0.9.66's plain dream entry left the
                // screen black for the whole fight, as the arena fades itself in only for this.
                info.Visualization = GameManager.SceneLoadVisualizations.GodsAndGlory;
                info.PreventCameraFadeOut = true;
                info.EntryDelay = 0f;
                BorrowedLightMod.Instance.Log($"Finale: down the well after loop {LS.LoopsCompleted}, the Knight dreams of the Pure Vessel ({Scene}, level {BorrowedLightMod.GS.FinaleBossLevel})");
                try { PlayerData.instance.SetString("dreamReturnScene", LoopChain.HubScene); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Finale: couldn't set the dream's return: {e.Message}"); }
                try { SetUpBossScene(Tithes.BossLevel(BorrowedLightMod.GS.FinaleBossLevel), () => Won("the arena says its boss is dead")); }
                catch (Exception e) { BorrowedLightMod.Instance.LogError($"Finale: couldn't set up the arena: {e}"); }
                return;
            }

            // Out of the arena: anywhere in Godhome means home (the dream's way back).
            if (from == Scene && info.SceneName != LoopChain.HubScene)
            {
                if (info.SceneName.StartsWith("GG_") || info.SceneName.StartsWith("Dream_"))
                {
                    BorrowedLightMod.Instance.Log($"Finale: the dream's way back went to {info.SceneName}[{info.EntryGateName}]; now Dirtmouth[{ReturnGate}]");
                    info.SceneName = LoopChain.HubScene;
                    info.EntryGateName = ReturnGate;
                }
            }

            // Leaving the arena before it was settled: alive, the arena only lets the Knight go once
            // its boss is dead, so that's a win; dead (a dream death the death hook didn't see), a loss.
            // Logged either way, so a missed fall or death shows.
            if (from == Scene && LS.FinaleOutcome == null
                && !info.SceneName.StartsWith("Menu_") && !info.SceneName.StartsWith("Quit_"))
            {
                // The arena lets the Knight go once its boss is dead, or once they've died (a death the
                // watch missed, 0.9.75: then health is at nothing).
                if (PlayerData.instance.health > 0) Won($"the arena let the Knight go, to {info.SceneName}");
                else Lost($"the Knight left the arena dead, to {info.SceneName}");
            }
        }

        /// <summary>
        /// Godhome's arenas take their settings from whoever sends you in (a statue in the Hall of
        /// Gods). Here: the level, and the dream's return. Set by reflection, logged if it's missing.
        /// </summary>
        // What the next Godhome arena is set up with (shared with the loops past the last, 0.9.73).
        private static int setupLevel;
        private static Action setupOnDead;

        internal static void SetUpBossScene(int level, Action onDead)
        {
            setupLevel = level;
            setupOnDead = onDead;
            FieldInfo setup = typeof(BossSceneController).GetField("SetupEvent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (setup == null)
            {
                BorrowedLightMod.Instance.LogWarn("Finale: no BossSceneController.SetupEvent; the arena keeps its own settings");
                return;
            }
            // The field is the game's own delegate type (SetupEventDelegate, found in 0.9.65), so the
            // handler is made as one of those from OnSetup, whatever its exact name.
            MethodInfo handler = typeof(Finale).GetMethod(nameof(OnSetup), BindingFlags.NonPublic | BindingFlags.Static);
            setup.SetValue(null, Delegate.CreateDelegate(setup.FieldType, handler));
            BorrowedLightMod.Instance.Log($"Finale: the arena's setup is waiting ({setup.FieldType.Name})");
        }

        private static void OnSetup(BossSceneController controller)
        {
            try
            {
                Set(controller, "BossLevel", setupLevel);
                Set(controller, "DreamReturnEvent", "DREAM RETURN");
                EventInfo dead = typeof(BossSceneController).GetEvent("OnBossesDead");
                if (dead != null) dead.AddEventHandler(controller, Delegate.CreateDelegate(dead.EventHandlerType,
                    typeof(Finale).GetMethod(nameof(OnBossesDead), BindingFlags.NonPublic | BindingFlags.Static)));
                BorrowedLightMod.Instance.Log($"Godhome: the arena is set up (level {setupLevel}{(dead == null ? "; no OnBossesDead to watch" : "")})");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Finale: couldn't set up the arena: {e.Message}"); }
        }

        private static void OnBossesDead()
        {
            try { setupOnDead?.Invoke(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Godhome: {e}"); }
        }

        private static void Set(object target, string name, object value)
        {
            Type t = target.GetType();
            FieldInfo f = t.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) { f.SetValue(target, value); return; }
            PropertyInfo p = t.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.CanWrite) { p.SetValue(target, value, null); return; }
            BorrowedLightMod.Instance.LogWarn($"Finale: the arena has no {name}");
        }

        /// <summary>A save was loaded: its summary (if it's finished) hasn't been shown yet.</summary>
        public static void OnLoad()
        {
            heldIn = null;
            summaryShown = false;
            welcomedBack = false;
            fightStart = 0f;
            // 0.9.68-0.9.69 marked a won save over once its summary was seen; it goes on now.
            if (LS != null && LS.FinaleOutcome == "won" && LS.RunOver)
            {
                LS.RunOver = false;
                LS.SummarySeen = true;
                BorrowedLightMod.Instance.Log("Finale: a won save from before 0.9.70; it goes on past the last loop now");
            }
        }

        /// <summary>Each room entered in a run (after the rest of the room's setup).</summary>
        public static void OnRoomEntered(string scene)
        {
            if (LS == null || !LS.IsBorrowedLight) return;

            if (scene == Scene && LS.FinaleOutcome == null)
            {
                fightStart = Time.time;
                summaryShown = false;
                GuardianTracker.EnterFinale(Boss, Scene);
                GameManager.instance.StartCoroutine(Arrival());
                GameManager.instance.StartCoroutine(WatchForDeath(Scene, () => LS.FinaleOutcome == null, () => Lost("the Knight's health ran out")));
                return;
            }

            // A won save loaded again: Dirtmouth, a word that the vessel has fallen, and the well goes on.
            if (Beaten && LS.SummarySeen)
            {
                if (!welcomedBack && scene == LoopChain.HubScene && !LS.LoopActive && !LS.PocketVisit)
                {
                    welcomedBack = true;
                    GameManager.instance.StartCoroutine(WelcomeBack());
                }
                return;
            }

            // Back from the dream, or loading a lost run: the summary, then the menu.
            if (scene != Scene && (LS.FinaleOutcome != null || LS.RunOver) && !summaryShown)
            {
                summaryShown = true;
                if (LS.FinaleOutcome != null)
                {
                    try { ClearWhiteSoon(); }
                    catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Finale: couldn't fade the white out: {e.Message}"); }
                }
                RunSummaryScreen.Show(LS.FinaleOutcome == "won", Leave);
            }
        }

        // The arena a lost run ended in: the Knight stays there, the screen goes black (0.9.76).
        private static string heldIn;

        /// <summary>
        /// The run was lost in this Godhome arena (0.9.76: 0.9.75 let the dream send the Knight home to
        /// Dirtmouth). The Knight stays; after the death has played a little, the screen fades to black.
        /// </summary>
        internal static void HoldAfterLoss(string arena)
        {
            heldIn = arena;
            GameManager.instance.StartCoroutine(FadeToBlack(BorrowedLightMod.GS.LossBlackDelay));
        }

        private static IEnumerator FadeToBlack(float after)
        {
            yield return new WaitForSecondsRealtime(after);
            if (GameCameras.instance == null) yield break;
            var blankers = GameCameras.instance.GetComponentsInChildren<PlayMakerFSM>(true)
                .Where(f => f.gameObject.name == "Blanker").ToList();
            foreach (PlayMakerFSM f in blankers) f.SendEvent("FADE IN");
            BorrowedLightMod.Instance.Log($"Godhome: the screen told to go black ({(blankers.Count > 0 ? string.Join(", ", blankers.Select(f => f.FsmName + " now in " + f.ActiveStateName)) : "no Blanker found")})");
        }

        /// <summary>
        /// Watches a Godhome arena for the Knight's death (0.9.75): the game's death hook doesn't run for
        /// a Godhome death, which only sends the Knight back as a dream would. Health at nothing, or the
        /// hero marked dead, while the fight is still on.
        /// </summary>
        internal static IEnumerator WatchForDeath(string arena, Func<bool> stillOn, Action died)
        {
            // Until the game calls the arena its scene (the room's setup runs just before).
            float waited = 0f;
            while (GameManager.instance != null && GameManager.instance.sceneName != arena && waited < 10f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            BorrowedLightMod.Instance.Log($"Godhome: watching {arena} for the Knight's death");
            while (GameManager.instance != null && GameManager.instance.sceneName == arena && stillOn())
            {
                HeroController hero = HeroController.instance;
                if ((PlayerData.instance != null && PlayerData.instance.health <= 0) || (hero != null && hero.cState.dead))
                {
                    died();
                    yield break;
                }
                yield return null;
            }
        }

        /// <summary>
        /// The save is broken, as a Steel Soul save is when its Knight falls, and saved so at once
        /// (0.9.75: before, it waited on the trip to the menu to be saved).
        /// </summary>
        internal static void BreakSave()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null || pd.permadeathMode != 1) return;
            pd.permadeathMode = 2;
            try
            {
                MethodInfo save = typeof(GameManager).GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m => m.Name == "SaveGame" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Action<bool>));
                if (save != null)
                {
                    save.Invoke(GameManager.instance, new object[] { new Action<bool>(ok => BorrowedLightMod.Instance.Log($"Steel Soul: the broken save {(ok ? "was saved" : "couldn't be saved")}")) });
                    return;
                }
                BorrowedLightMod.Instance.LogWarn("Steel Soul: no SaveGame(Action<bool>) found; the broken save is saved on the way to the menu");
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Steel Soul: couldn't save the broken save now ({e.Message}); it's saved on the way to the menu"); }
        }

        /// <summary>
        /// The dream's opening, before the fight (0.9.69): the Pure Vessel stands still and the Knight
        /// can't act while the words show, and then, for the Brood with no summons on, while the
        /// Shade arrives and its card shows. Then both are let go and the fight starts.
        /// </summary>
        private static IEnumerator Arrival()
        {
            List<PlayMakerFSM> held = HoldVessel();
            float started = Time.time;
            try
            {
                // Until the Knight has landed and been given control by the arena.
                float waited = 0f;
                while (waited < 4f)
                {
                    HeroController h = HeroController.instance;
                    if (h != null && h.acceptingInput && h.cState.onGround && !h.cState.transitioning) break;
                    waited += Time.deltaTime;
                    yield return null;
                }
                if (!InFight) yield break;
                HeroController hero = HeroController.instance;
                hero?.RelinquishControl();
                GameManager.instance.StartCoroutine(MakeSureItsLit());

                bool alone = LS.Deity == "Alone" || string.IsNullOrEmpty(LS.Deity);
                FinaleCard.Show(
                    "At the bottom of the last descent, the Knight dreams",
                    "A vessel made by a god, emptied of will",
                    alone ? "Yours answers to no god. Show it the difference." : "Yours carries a god's blessing. Show it the difference.");
                yield return new WaitForSeconds(FinaleCard.Duration);

                if (InFight && Blessings.ShadeAlly.CallBeforeTheFight())
                {
                    // Its entrance, then its card's time on screen (in 0.5 s, held, out over 1 s).
                    yield return new WaitForSeconds(0.9f + 0.5f + BorrowedLightMod.GS.ShadeAllyTitleHold + 1f);
                }
            }
            finally
            {
                LetGo(held, Time.time - started);
            }
        }

        /// <summary>The Pure Vessel's own state machines, paused so it waits (found inactive too).</summary>
        private static List<PlayMakerFSM> HoldVessel()
        {
            var held = new List<PlayMakerFSM>();
            UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(Scene);
            if (!scene.IsValid()) return held;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (HealthManager hm in root.GetComponentsInChildren<HealthManager>(true))
                    if (Boss.BossObjects.Any(b => hm.name.StartsWith(b)))
                        foreach (PlayMakerFSM f in hm.GetComponents<PlayMakerFSM>())
                            if (f.enabled) { f.enabled = false; held.Add(f); }
            BorrowedLightMod.Instance.Log(held.Count > 0
                ? $"Finale: the Pure Vessel waits ({string.Join(", ", held.Select(f => f.FsmName + " in " + f.ActiveStateName))})"
                : "Finale: the Pure Vessel wasn't found to hold; the fight may start under the words");
            return held;
        }

        /// <summary>Loading a won save: once the Knight is up at the bench, the card says where things stand.</summary>
        private static IEnumerator WelcomeBack()
        {
            float waited = 0f;
            while (waited < 10f)
            {
                HeroController h = HeroController.instance;
                if (h != null && h.acceptingInput && !h.cState.transitioning && Hud.Playing()) break;
                waited += Time.deltaTime;
                yield return null;
            }
            // Until the Knight is up from the bench they woke on (0.9.72: 0.9.71's card came while they
            // sat, under the bench's own tutorial), as long as that takes.
            while (PlayerData.instance != null && PlayerData.instance.atBench || !Hud.Playing())
            {
                if (!Beaten || GameManager.instance.sceneName != LoopChain.HubScene) yield break;
                yield return null;
            }
            // After Dirtmouth's own title has come and gone (0.9.70 showed it at once, under that title
            // and over the Knight on the bench).
            yield return new WaitForSeconds(BorrowedLightMod.GS.WonSaveCardDelay);
            if (!Beaten || LS.LoopActive || GameManager.instance.sceneName != LoopChain.HubScene) yield break;
            int next = LS.LoopsCompleted + 1;
            FinaleCard.Show(
                "The god-made vessel has fallen",
                "THE RUN IS WON",
                $"The well still leads down. Descent {next} of {Generation.LoopPlans.RunLoops} is next.",
                0.5f);
            BorrowedLightMod.Instance.Log($"Finale: a won save, loaded again; the descents go on (loop {next} next)");
        }

        private static void LetGo(List<PlayMakerFSM> held, float after)
        {
            foreach (PlayMakerFSM f in held) if (f != null) f.enabled = true;
            if (held.Count > 0 && BorrowedLightMod.GS.FinaleTitleExtraHold > 0f)
                GameManager.instance.StartCoroutine(HoldTitle(BorrowedLightMod.GS.FinaleTitleExtraHold));
            Blessings.ShadeAllyBody.Held = false;
            HeroController hero = HeroController.instance;
            if (hero != null && GameManager.instance.sceneName == Scene) hero.RegainControl();
            BorrowedLightMod.Instance.Log($"Finale: the fight begins ({after:0.0}s after landing)");
        }

        /// <summary>
        /// The Pure Vessel's own title stays up a little longer (0.9.70). 0.9.72 found it: the arena's
        /// "Battle Scene/Title", faded in and out by its own "color_fader" state machine, which was
        /// already fading it out ("Down") by the time the old search, by its words, caught it.
        /// So from 0.9.73 the fader itself is found as the fight starts, and the wait before its
        /// "Down" is made longer; if it has no such wait, it's paused as it starts to fade out instead.
        /// </summary>
        private static IEnumerator HoldTitle(float extra)
        {
            PlayMakerFSM fader = null;
            float waited = 0f;
            while (waited < 12f)
            {
                if (!InFight) yield break;
                fader = UnityEngine.Object.FindObjectsOfType<PlayMakerFSM>().FirstOrDefault(f =>
                    f.FsmName == "color_fader" && f.gameObject.name == "Title" && f.gameObject.scene.name == Scene
                    && f.transform.parent != null && f.transform.parent.name == "Battle Scene");
                if (fader != null) break;
                waited += Time.deltaTime;
                yield return null;
            }
            if (fader == null)
            {
                BorrowedLightMod.Instance.LogWarn("Finale: the Pure Vessel's title (Battle Scene/Title, color_fader) wasn't found within 12s; it keeps its own time");
                yield break;
            }

            var longer = new List<string>();
            try
            {
                BorrowedLightMod.Instance.Log($"Finale: the title's fader ({waited:0.0}s after the fight began, in {fader.ActiveStateName}): " + string.Join("; ",
                    fader.FsmStates.Select(st => $"{st.Name} [{string.Join(" ", st.Actions.Select(a => a.GetType().Name))}]"
                        + (st.Transitions.Length > 0 ? " -> " + string.Join("/", st.Transitions.Select(t => $"{t.EventName}:{t.ToState}")) : ""))));
                foreach (FsmState st in fader.FsmStates)
                {
                    if (!st.Transitions.Any(t => t.ToState == "Down")) continue;
                    foreach (Wait w in st.Actions.OfType<Wait>())
                    {
                        float was = w.time.Value;
                        w.time.Value = was + extra;
                        longer.Add($"{st.Name}'s wait {was:0.0}s to {w.time.Value:0.0}s");
                    }
                }
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Finale: couldn't read the title's fader: {e.Message}"); }
            if (longer.Count > 0)
            {
                BorrowedLightMod.Instance.Log($"Finale: the Pure Vessel's title holds {extra:0.0}s longer ({string.Join(", ", longer)})");
                yield break;
            }

            // No wait to lengthen (something else tells it when to fade): it's paused as it starts to.
            while (InFight && fader != null && fader.ActiveStateName != "Down") yield return null;
            if (!InFight || fader == null) yield break;
            fader.enabled = false;
            BorrowedLightMod.Instance.Log($"Finale: the Pure Vessel's title paused {extra:0.0}s as it began to fade (no wait before \"Down\" to lengthen)");
            try { yield return new WaitForSeconds(extra); }
            finally { if (fader != null) fader.enabled = true; }
        }

        /// <summary>
        /// If the screen is still black a while after landing, with the Knight free to move, the
        /// game's own fade in is asked for (0.9.67: 0.9.66 fought the whole fight in the dark).
        /// </summary>
        private static IEnumerator MakeSureItsLit()
        {
            float waited = 0f;
            while (waited < 4f)
            {
                yield return new WaitForSeconds(0.5f);
                waited += 0.5f;
                if (!InFight) yield break;
                HeroController hero = HeroController.instance;
                bool free = hero != null && hero.acceptingInput && !hero.cState.transitioning;
                if (!free) continue;
                float dark = Hud.ScreenFade();
                if (dark < 0.5f)
                {
                    BorrowedLightMod.Instance.Log($"Finale: the arena is lit ({dark:0.00} dark, {waited:0.0}s after the words)");
                    yield break;
                }
                if (waited < 2f) continue;
                MethodInfo fadeIn = typeof(GameManager).GetMethod("FadeSceneIn", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
                BorrowedLightMod.Instance.LogWarn($"Finale: still {dark:0.00} dark {waited:0.0}s in, with the Knight free to move; asking the game to fade the scene in{(fadeIn == null ? " (no FadeSceneIn found)" : "")}");
                fadeIn?.Invoke(GameManager.instance, null);
                yield break;
            }
        }

        public static void Won(string how)
        {
            if (LS == null || LS.FinaleOutcome != null) return;
            LS.FinaleOutcome = "won";
            LS.FinaleHow = how;
            LS.FinaleSeconds = fightStart > 0f ? Mathf.RoundToInt(Time.time - fightStart) : -1;
            BorrowedLightMod.Instance.Log($"Finale: the Pure Vessel has fallen ({how}) after {LS.FinaleSeconds}s; the run is complete");
            if (!BorrowedLightMod.GS.ManyUnlocked)
            {
                BorrowedLightMod.GS.ManyUnlocked = true;
                BorrowedLightMod.Instance.Log("Finale: The Many is unlocked");
            }
            Record(true, null);
            GameManager.instance.StartCoroutine(WakeHome(BorrowedLightMod.GS.GodhomeLinger, Scene));
            GameManager.instance.StartCoroutine(SummaryIfStillHere());
        }

        /// <summary>
        /// After the fall the arena turns white and waits for the dream's return, which only the Hall of
        /// Gods answers (0.9.67 stayed white). So once the white has settled, the mod wakes the Knight
        /// in Dirtmouth itself, by Grimm's tent, as a dream's end.
        /// </summary>
        /// <param name="toBench">0.10.7: a descent's dream wakes the Knight on the bench; the finale's ends in its summary.</param>
        internal static IEnumerator WakeHome(float delay, string arena, bool toBench = false)
        {
            // The end lingers (0.9.74: 0.9.68-0.9.73 cut straight to Dirtmouth 6 s after the fall), then
            // the arena fades to white, and only then does the Knight wake.
            yield return new WaitForSeconds(delay);
            if (GameManager.instance.sceneName != arena) yield break;
            HeroController hero = HeroController.instance;
            if (hero != null && hero.cState.transitioning) yield break;   // the dream let go by itself after all
            float fade = BorrowedLightMod.GS.GodhomeWhiteFade;
            BorrowedLightMod.Instance.Log($"Godhome: the dream didn't let go by itself {delay:0}s on; fading to white over {fade:0.0}s, then waking the Knight {(toBench ? "on Dirtmouth's bench" : $"in Dirtmouth[{ReturnGate}]")}");
            try { Blank("FADE IN"); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Godhome: couldn't fade to white: {e.Message}"); }
            yield return new WaitForSeconds(fade);
            if (GameManager.instance.sceneName != arena) yield break;
            hero = HeroController.instance;
            if (hero != null && hero.cState.transitioning) yield break;
            if (toBench)
            {
                BenchWaking.Go();
                yield break;
            }
            GameManager.instance.BeginSceneTransition(new GameManager.SceneLoadInfo
            {
                SceneName = LoopChain.HubScene,
                EntryGateName = ReturnGate,
                Visualization = GameManager.SceneLoadVisualizations.Dream,
                EntryDelay = 0f,
            });
        }

        /// <summary>The screen's white ("Blanker White"), told to fade in or out.</summary>
        internal static void Blank(string fade)
        {
            if (GameCameras.instance == null) return;
            var blankers = GameCameras.instance.GetComponentsInChildren<PlayMakerFSM>(true)
                .Where(f => f.gameObject.name == "Blanker White").ToList();
            foreach (PlayMakerFSM f in blankers) f.SendEvent(fade);
            BorrowedLightMod.Instance.Log($"Godhome: the white told to {fade} ({(blankers.Count > 0 ? string.Join(", ", blankers.Select(f => f.FsmName + " now in " + f.ActiveStateName)) : "none found")})");
        }

        /// <summary>At home after a Godhome fight: the white stays a moment (GodhomeWhiteHold), then fades.</summary>
        internal static void ClearWhiteSoon()
        {
            GameManager.instance.StartCoroutine(ClearWhiteAfter(BorrowedLightMod.GS.GodhomeWhiteHold));
        }

        private static IEnumerator ClearWhiteAfter(float hold)
        {
            yield return new WaitForSeconds(hold);
            try { ClearWhite(); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Godhome: couldn't fade the white out: {e.Message}"); }
        }

        /// <summary>The arena's white (the screen's "Blanker White") outlasts it: faded back out at home.</summary>
        internal static void ClearWhite()
        {
            if (GameCameras.instance == null) return;
            var blankers = GameCameras.instance.GetComponentsInChildren<PlayMakerFSM>(true)
                .Where(f => f.gameObject.name == "Blanker White").ToList();
            foreach (PlayMakerFSM f in blankers) f.SendEvent("FADE OUT");
            BorrowedLightMod.Instance.Log(blankers.Count > 0
                ? $"Finale: the white faded out ({string.Join(", ", blankers.Select(f => f.FsmName + " in " + f.ActiveStateName))})"
                : "Finale: no white screen found to fade out");
        }

        private static void OnDeath()
        {
            try
            {
                if (LS == null || !LS.IsBorrowedLight || LS.RunRecorded || PlayerData.instance == null) return;
                string scene = GameManager.instance.sceneName;
                if (scene == Scene)
                {
                    Lost("the Knight fell");
                    return;
                }
                if (Endless.InDream) return;   // Endless sees to a dream's
                // A death in a Steel Soul run anywhere else ends it the base game's way; it's recorded here.
                if (PlayerData.instance.permadeathMode == 1)
                {
                    string where = LS.LoopActive ? $"descent {LS.LoopsCompleted + 1}, {scene}" : scene;
                    BorrowedLightMod.Instance.Log($"Run over: the Knight fell in {where}");
                    Record(false, where);
                }
            }
            catch (Exception e) { BorrowedLightMod.Instance.LogError($"Finale: {e}"); }
        }

        private static void Lost(string how)
        {
            if (LS == null || LS.FinaleOutcome != null) return;
            LS.FinaleOutcome = "lost";
            LS.FinaleHow = how;
            LS.FinaleSeconds = fightStart > 0f ? Mathf.RoundToInt(Time.time - fightStart) : -1;
            BorrowedLightMod.Instance.Log($"Finale: {how}, after {LS.FinaleSeconds}s against the Pure Vessel; the run is over");
            Record(false, "the Pure Vessel's dream");
            BreakSave();
            // The run ends where it was lost (0.9.76): no waking in Dirtmouth; black, then the summary.
            HoldAfterLoss(Scene);
            GameManager.instance.StartCoroutine(SummaryInTheDark());
        }

        /// <summary>
        /// The run was lost in a dream before the Pure Vessel's: descent 12's echo (0.10.5). As a death against
        /// the Vessel: recorded as a loss, the save broken, the Knight held where they fell, then the summary.
        /// </summary>
        internal static void LostInDream(string where, string arena)
        {
            if (LS == null || LS.RunOver) return;
            LS.RunOver = true;
            summaryShown = false;
            Record(false, where);
            BreakSave();
            HoldAfterLoss(arena);
            GameManager.instance.StartCoroutine(SummaryInTheDark());
        }

        /// <summary>A lost finale: once the screen is black, the summary ("RUN OVER"), then the menu.</summary>
        private static IEnumerator SummaryInTheDark()
        {
            yield return new WaitForSecondsRealtime(BorrowedLightMod.GS.LossBlackDelay + 1.5f);
            if (summaryShown) yield break;
            summaryShown = true;
            RunSummaryScreen.Show(false, Leave);
        }

        /// <summary>If the dream doesn't take the Knight home within a while, the summary shows where they are.</summary>
        private static IEnumerator SummaryIfStillHere()
        {
            // The Pure Vessel's fall plays out at length before the dream lets go (0.9.66 showed the
            // summary over it at 20 s, as the white of the waking began).
            yield return new WaitForSeconds(45f);
            if (summaryShown || GameManager.instance.sceneName != Scene) yield break;
            BorrowedLightMod.Instance.LogWarn("Finale: still in the arena 45s after it was settled; the summary shows here");
            summaryShown = true;
            RunSummaryScreen.Show(LS.FinaleOutcome == "won", Leave);
        }

        /// <summary>Adds the run to the record of past runs, once.</summary>
        internal static void Record(bool won, string fellIn)
        {
            if (LS.RunRecorded) return;
            LS.RunRecorded = true;
            if (!won) RoomLog.Finish("the Knight fell");   // 0.9.293: before the record is saved below
            var r = new RunRecord
            {
                When = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                Deity = LS.Deity ?? "Alone",
                Won = won,
                Loops = LS.LoopsCompleted,
                Seconds = TotalSeconds(),
                Grades = string.Join(" ", LS.LoopReports.Select(x => x.Grade ?? "?")),
                FellIn = fellIn,
                Rescued = LS.Rescued.Count,
                Seed = LS.RunSeed,
                Tithes = LS.Tithes == null || LS.Tithes.Count == 0 ? null : Tithes.Names(LS.Tithes),
                Difficulty = Tithes.DifficultyOf(LS.Tithes, LS.Deity ?? "Alone"),
                TitheIds = LS.Tithes == null || LS.Tithes.Count == 0 ? null : LS.Tithes.ToList(),
            };
            BorrowedLightMod.GS.RunHistory.Add(r);
            BorrowedLightMod.Instance.Log($"Run recorded ({BorrowedLightMod.GS.RunHistory.Count} in the record): {(won ? "won" : "lost")}, {r.Deity}{(r.Difficulty == 1 ? " (Devout)" : r.Difficulty == 2 ? " (Zealot)" : "")}, {r.Loops} loops, {r.Seconds}s, grades {r.Grades}{(fellIn != null ? $", fell in {fellIn}" : "")}");
            SaveRecord();
        }

        internal static void SaveRecord()
        {
            try { typeof(Mod).GetMethod("SaveGlobalSettings", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(BorrowedLightMod.Instance, null); }
            catch (Exception e) { BorrowedLightMod.Instance.LogWarn($"Finale: couldn't save the record now ({e.Message}); it's saved when the game closes"); }
        }

        /// <summary>The run's time: every loop's, and the finale's. -1 if none was measured.</summary>
        public static int TotalSeconds()
        {
            int total = 0;
            bool any = false;
            foreach (LoopReport r in LS.LoopReports)
                if (r.Seconds >= 0) { total += r.Seconds; any = true; }
            if (LS.FinaleSeconds >= 0) { total += LS.FinaleSeconds; any = true; }
            return any ? total : -1;
        }

        /// <summary>After the summary: the save is finished, and the game goes back to the menu.</summary>
        private static void Leave()
        {
            bool won = LS.FinaleOutcome == "won";
            if (won) LS.SummarySeen = true;   // loaded again, it goes on past the last loop (0.9.70)
            else LS.RunOver = true;
            if (!won) BreakSave();   // broken, like any Steel Soul save whose Knight fell
            BorrowedLightMod.Instance.Log($"Finale: the run is {(won ? "complete" : "over")}; back to the menu");
            UIManager.instance.UIReturnToMainMenu();
        }
    }
}

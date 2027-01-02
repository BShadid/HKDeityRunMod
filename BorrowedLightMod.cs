using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BorrowedLight.Blessings;
using BorrowedLight.Economy;
using BorrowedLight.Generation;
using BorrowedLight.Guardians;
using BorrowedLight.Hub;
using BorrowedLight.Logic;
using BorrowedLight.Run;
using BorrowedLight.Rewards;
using BorrowedLight.Safety;
using Modding;
using UnityEngine.SceneManagement;

namespace BorrowedLight
{
    public class BorrowedLightMod : Mod, IGlobalSettings<GlobalSettings>, ILocalSettings<LocalSettings>, IMenuMod
    {
        /// <summary>0.9.282: the long scouting dumps (machines, clips, what a preload holds), only with VerboseScouting on.</summary>
        public void Scout(string message) { if (GS != null && GS.VerboseScouting) Log(message); }

        public static BorrowedLightMod Instance { get; private set; }

        public static GlobalSettings GS { get; private set; } = new GlobalSettings();
        public static LocalSettings LS { get; private set; } = new LocalSettings();

        private static string lastScene = "";

        /// <summary>The room the Knight was last in (before the one now loading).</summary>
        internal static string LastRoom => lastScene;

        // Game time (pauses excluded) when the loop started. Not saved: if the game
        // is reloaded mid-loop, the time measurement is reported as unavailable.
        private float? loopStartTime;

        // Set when a save loads; the first room after it decides whether the loop survives the reload.
        private bool checkReloadedLoop;

        public BorrowedLightMod() : base(OldName.CarriedOver("Borrowed Light"))
        {
            Instance = this;
            OldName.Report(this);
            // SFCore builds inventory pages when the game's cameras start, which can happen before
            // Initialize runs, so the Blessing page is registered here, while mods are still loading.
            try { BlessingPane.Hook(); }
            catch (Exception e) { LogError($"Couldn't register the Blessing page: {e}"); }
            // 0.9.231: the Excess's charm copies are SFCore charms, which must exist before the charm screen is built.
            try { Blessings.CharmCopies.Register(); }
            catch (Exception e) { LogError($"Couldn't register the charm copies: {e}"); }
        }

        /// <summary>From the project's Version (BorrowedLight.csproj), so the menu can't fall behind the build.</summary>
        public override string GetVersion()
        {
            Version v = typeof(BorrowedLightMod).Assembly.GetName().Version;
            string version = $"{v.Major}.{v.Minor}.{v.Build}";
            if (!OldName.OldBuildLoaded) return version;
            LogError("Deity Run, this mod under its old name, is installed too: close the game and delete its folder, Mods/DeityRun");
            return version + " (DELETE THE OLD Mods/DeityRun FOLDER)";
        }

        /// <summary>The rescuable NPCs, loaded from their home rooms so they can stand in Dirtmouth.</summary>
        public override List<(string, string)> GetPreloadNames() => NpcRoster.PreloadNames().Concat(LoopStyle.PreloadNames()).Concat(TownMusic.PreloadNames()).Concat(ExchangeSites.PreloadNames()).Concat(SageLightningArts.PreloadNames()).Concat(ShadeAlly.PreloadNames()).Concat(ShellGrenade.PreloadNames()).Concat(SwarmScout.PreloadNames()).Concat(CarapaceBench.PreloadNames()).Concat(BladeIai.PreloadNames()).Concat(ShadeStroke.PreloadNames()).Concat(Hub.CorniferVisit.PreloadNames()).Concat(Hub.ChallengeCall.PreloadNames()).Concat(Hub.PromptArrow.PreloadNames()).Concat(Hub.ShellScouts.PreloadNames()).Concat(Challenges.HollowKnightBoss.PreloadNames()).Concat(Challenges.CellJobbers.PreloadNames()).Concat(Challenges.KnockoutPose.PreloadNames()).Concat(Hub.ShellPoster.PreloadNames()).Concat(Challenges.MindCourse.PreloadNames()).Concat(Challenges.StormCourse.PreloadNames()).Concat(Challenges.Retainer.PreloadNames()).Distinct().ToList();

        public override void Initialize(Dictionary<string, Dictionary<string, UnityEngine.GameObject>> preloadedObjects)
        {
            Instance = this;
            try { NpcRoster.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Hub: couldn't keep the preloaded NPCs: {e}"); }
            try { LoopStyle.Save(preloadedObjects); LoopStyle.Hook(); }
            catch (Exception e) { LogError($"Loop style: couldn't keep the preloaded rooms: {e}"); }
            try { TownMusic.Save(preloadedObjects); TownMusic.Hook(); }
            catch (Exception e) { LogError($"Town music: couldn't keep the tram's song: {e}"); }
            try { SageLightningArts.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Sage: couldn't keep the preloaded Charged Lumafly: {e}"); }
            try { ExchangeSites.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Exchange: couldn't keep the machine: {e}"); }
            try { ShadeAlly.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Shade: couldn't keep Soul Master's thunder: {e}"); }
            try { ShellGrenade.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Shell: couldn't keep the preloaded lifeseed: {e}"); }
            try { SwarmScout.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Swarm: couldn't find Divine's eating: {e}"); }
            try { ShadeStroke.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Blade: couldn't keep Sheo's brush: {e.Message}"); }
            try { BladeIai.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Blade: the webbed Knight: {e.Message}"); }
            try { Hub.CorniferVisit.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Cornifer: couldn't keep him: {e.Message}"); }
            try { Hub.PromptArrow.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Prompt arrow: couldn't keep the lore tablet: {e.Message}"); }
            try { Hub.ChallengeCall.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Challenge call: couldn't keep the toll gate: {e.Message}"); }
            try { Challenges.HollowKnightBoss.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Hollow Knight: {e}"); }
            try { Challenges.CellJobbers.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Jobbers: {e}"); }
            try { Challenges.KnockoutPose.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Knockout: {e}"); }
            try { Challenges.MindCourse.Save(preloadedObjects); Challenges.MindCourse.Hook(); }
            catch (Exception e) { LogError($"Sage's course: {e}"); }
            try { Challenges.TrainingGround.Hook(); }
            catch (System.Exception e) { LogError($"Training ground: {e}"); }
            try { Hub.PromptArrow.Hook(); }
            catch (System.Exception e) { LogError($"Prompt arrow's words: {e}"); }
            try { Challenges.StormCourse.Save(preloadedObjects); Challenges.StormCourse.Hook(); }
            catch (Exception e) { LogError($"Sage's climb: {e}"); }
            try { Challenges.Retainer.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Retainers: couldn't keep them: {e}"); }
            try { Hub.ShellPoster.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Poster: {e}"); }
            try { Hub.ShellScouts.Save(preloadedObjects); Modding.ModHooks.HeroUpdateHook += () => { Hub.ShellScouts.LogKnight(HeroController.instance); Hub.ClipDump.Maybe(HeroController.instance); }; }
            catch (Exception e) { LogError($"Scouts: {e}"); }
            try { CarapaceBench.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Heavy Carapace: couldn't keep the broken bench: {e.Message}"); }
            // Fully qualified: the game has its own global SceneManager class that would win otherwise.
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnSceneChanged;
            try { Blessings.CharmCopies.Hook(); }
            catch (Exception e) { LogError($"Charm copies: couldn't hook their effects: {e}"); }
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += (from, to) =>
            {
                if (!copiesDue || GameManager.instance == null || !GameManager.instance.IsGameplayScene()) return;
                copiesDue = false;
                Blessings.CharmCopies.Sync("first room");
                Blessings.CharmCopies.RefreshSprites();
            };
            // Mid-loop, only a bench can be where the Knight wakes (0.9.17): the game sets its own
            // respawn spot after some fights (Soul Master's arena, the Knight lying on the floor).
            ModHooks.BeforeSavegameSaveHook += _ => KeepRespawnOnBench();
            // 0.9.280 (user): a save made mid-descent shows on the save slot the Geo the Knight will have on
            // loading it (an unfinished descent is abandoned on load and its Geo taken back), not the Geo
            // held at the moment of saving. Only the file gets it; the live count is put straight back.
            ModHooks.BeforeSavegameSaveHook += data =>
            {
                geoHeldOver = null;
                if (LS == null || !LS.IsBorrowedLight || !LS.LoopActive || data?.playerData == null) return;
                geoHeldOver = data.playerData.geo;
                int written = System.Math.Max(0, LS.LoopStartGeo);
                data.playerData.geo = written;
                PlayerData pd = data.playerData;
                GameManager.instance.StartCoroutine(GeoBackAfterSave(pd, written));   // the file is written within this frame
            };
            ModHooks.HeroUpdateHook += KeepRespawnOnBench;
            // 0.9.229: a drop down the well brings the foes back, as resting on a bench does (the game's
            // semi-persistent items), before the first room loads so it comes back full too.
            ModHooks.BeforeSceneLoadHook += next =>
            {
                try
                {
                    if (LS != null && LS.IsBorrowedLight && !LS.LoopActive && next == LoopChain.StartScene
                        && GameManager.instance != null && GameManager.instance.sceneName == LoopChain.HubScene)
                    {
                        GameManager.instance.ResetSemiPersistentItems();
                        Log($"Down the well: foes refreshed, as at a bench");
                    }
                }
                catch (Exception e) { LogWarn($"Down the well: couldn't refresh the foes: {e.Message}"); }
                return next;
            };
            // 0.9.295: the HUD's masks wait 9.75 s to appear in a save that has never been in King's Pass (its
            // opening), and no lifeblood can be added until they have. A run never goes there: no wait.
            ModHooks.GetPlayerBoolHook += (name, orig) => orig || (name == nameof(PlayerData.enteredTutorialFirstTime) && LS != null && LS.IsBorrowedLight);
            // A new save must not inherit the loop state of the last one loaded.
            ModHooks.NewGameHook += () =>
            {
                LS = new LocalSettings
                {
                    IsBorrowedLight = BorrowedLightModeConstructor.Starting,
                    Deity = BorrowedLightModeConstructor.Starting ? BorrowedLightModeConstructor.ChosenDeity : null,
                };
                LS.Difficulty = LS.IsBorrowedLight && LS.Deity != "Alone" ? Tithes.Difficulty : 0;
                LS.ShellHatchDue = LS.IsBorrowedLight && LS.Deity == "Shell" && GS.ShellHatch;   // 0.9.285
                if (LS.IsBorrowedLight && BorrowedLightModeConstructor.ChosenTithes != null)
                {
                    LS.Tithes = new HashSet<string>(BorrowedLightModeConstructor.ChosenTithes);
                    string forced = Tithes.Forced != null && Tithes.Forced == LS.Deity ? Tithes.OwnFor(LS.Deity)?.Id : null;
                    if (forced != null && LS.Tithes.Contains(forced)) { LS.ForcedTithe = forced; Log($"Tithes: {Tithes.Get(forced)?.Name} was forced, not found yet"); }
                    Tithes.Forced = null;
                    if (LS.Tithes.Count > 0) Log($"Tithes for this run: {Tithes.Names(LS.Tithes)}");
                }
                BorrowedLightModeConstructor.Starting = false;
                LoopChain.SetLayout(null);
                // 0.10.5: a run lost in a dream left its marks (Endless.Fell, Finale's held arena) on the next
                // one begun in the same session, whose descents would then never have ended.
                Finale.OnLoad();
                Endless.OnLoad();
                if (LS.IsBorrowedLight) Log("New Borrowed Light run");
                // The Brood's Grimmchild before Dirtmouth first loads, so the Troupe's tents are
                // there from the start. If the save isn't ready yet, the first room gives it instead.
                if (LS.IsBorrowedLight && LS.Deity == "Brood")
                {
                    try { BlessingRules.GiveBroodGrimmchild(); }
                    catch (Exception e) { LogWarn($"Blessing: Grimmchild at new game failed ({e.Message}); the first room will give it"); }
                }
                Blessings.CharmCopies.Sync("new game");   // 0.9.231: no copies from the last save
            };
            MenuChanger.ModeMenu.AddMode(new BorrowedLightModeConstructor());
            ItemChangerSetup.Hook();
            EnemyGeo.Hook();
            Caches.Hook();
            Economy.LoopCharms.Hook();
            Hub.ShellHatch.Hook();
            RarityShine.Hook();
            Safety.StuckWatch.Hook();
            InventoryNail.Hook();
            QuickenedMind.Hook();
            Hub.SaveSlotBlessing.Hook();
            Safety.PointerErrors.Hook();
            Hub.ChallengeCall.Hook();
            Hub.ElderbugShrink.Hook();   // 0.9.241: 1% smaller per descent
            ReturnToEntrance.Hook();
            SafeGround.Hook();
            OffPathGuard.Hook();
            Tithes.Hook();   // before LoopStats: both change or count the damage taken
            LoopStats.Hook();
            GuardianTracker.Hook();
            BlessingRules.Hook();
            BladeFavors.Hook();
            BladeTotems.Hook();
            BladeBenches.Hook();
            SageSpells.Hook();
            SageLightningArts.Hook();
            BroodMitosis.Hook();
            Hitches.Hook();
            WombSoul.Hook();
            DevouringSwarm.Hook();
            GuardianRewards.HookGrimmLevel();
            ChildAim.Hook();
            BroodKin.Hook();
            Companions.Hook();   // 0.10.3: hatchlings' forms and strays; each companion's depth
            ShadeAlly.Hook();
            ExcessFavors.Hook();
            AreaTitles.Hook();
            SoundScout.Hook();
            CharmScreenScout.Hook();
            HudOvercharm.Hook();
            RoomTweaks.Hook();
            SecretFound.Hook();
            ShellLifeblood.Hook();
            ShellShed.Hook();   // 0.9.285: Focus + Up sheds lifeblood under Heavy Carapace
            ShellRiotShield.Hook();
            ShellGrenade.Hook();
            PalePlancha.Hook();
            PocketBench.Hook();   // 0.9.242: the Shell's bench home, once a descent
            MidnightSnack.Hook();   // 0.11.29: the Excess's bell, once a descent
            DirtmouthFigures.Hook();
            SlyShop.Hook();
            Market.Hook();
            Dojos.Hook();
            GrimmTent.Hook();
            Stags.Hook();
            Letters.Hook();
            Hub.CharmWorth.Hook();   // 0.10.2: notches and trade value in each charm's description
            Hub.CharmHint.Hook();   // 0.9.295
            Hub.CorniferMap.Hook();   // 0.9.213: a read letter's map, on Quick Map in its descent
            Wanderers.Hook();
            Challenges.ChallengeRun.Hook();
            Finale.Hook();
            Endless.Hook();
            Log("Initialized");
        }

        public bool ToggleButtonInsideMenu => false;
        public List<IMenuMod.MenuEntry> GetMenuData(IMenuMod.MenuEntry? toggleButtonEntry) => DevMenu.Entries();

        public void OnLoadGlobal(GlobalSettings s)
        {
            // A settings file keeps the values it was saved with, so a changed default never
            // reaches it on its own. Bring older files up to date, once.
            if (s.SettingsVersion < 2)
            {
                s.BladeParryMaxStacks = 10;  // 0.8.5: parries give +3% attack speed each, up to 10 (+30%)
                s.SettingsVersion = 2;
            }
            if (s.SettingsVersion < 3)
            {
                // 0.9.10: the riot shield's stun opens a real attack window, at the cost of a longer recharge.
                if (s.ShellShieldStun == 0.5f) s.ShellShieldStun = 1f;
                if (s.ShellShieldRecharge == 3f) s.ShellShieldRecharge = 8f;
                s.SettingsVersion = 3;
            }
            if (s.SettingsVersion < 4)
            {
                if (s.ShellShieldStun == 1f) s.ShellShieldStun = 1.5f;   // 0.9.11: a longer opening after a bash
                s.SettingsVersion = 4;
            }
            if (s.SettingsVersion < 5)
            {
                s.ScoutLightning = false;   // 0.9.23/24: the lightning scouting's job is done
                s.SettingsVersion = 5;
            }
            if (s.SettingsVersion < 6)
            {
                s.ScoutCharmScreen = false;   // 0.9.27: the charm screen's look was taken
                s.SettingsVersion = 6;
            }
            if (s.SettingsVersion < 7)
            {
                s.ScoutHudOvercharm = false;   // 0.9.31: the HUD's streak was found
                s.SettingsVersion = 7;
            }
            if (s.SettingsVersion < 8)
            {
                // 0.9.34: the Shade a little slower, its card a second longer.
                if (s.ShadeAllySpeed == 22f) s.ShadeAllySpeed = 18f;
                if (s.ShadeAllyAttackPause == 0.3f) s.ShadeAllyAttackPause = 0.45f;
                if (s.ShadeAllyAnimSpeed == 1.6f) s.ShadeAllyAnimSpeed = 1.4f;
                if (s.ShadeAllyTitleHold == 2.5f) s.ShadeAllyTitleHold = 3.5f;
                s.SettingsVersion = 8;
            }
            if (s.SettingsVersion < 9)
            {
                // 0.9.37: Soul Master's reveal found (mage_lord_onscreen_appear); the sound scouting's job is done.
                if (string.IsNullOrEmpty(s.ShadeAllyShakeSound)) s.ShadeAllyShakeSound = "mage_lord_onscreen_appear";
                if (s.ScoutSoundsIn == "Ruins1_24, GG_Soul_Master") s.ScoutSoundsIn = "";
                s.SettingsVersion = 9;
            }
            if (s.SettingsVersion < 10)
            {
                // 0.9.41: the lifeseed smaller in the Knight's hand; the lifeblood hit has been scouted.
                if (s.ShellGrenadeHeldScale == 0.6f) s.ShellGrenadeHeldScale = 0.3f;
                s.ScoutLifebloodHit = false;
                s.SettingsVersion = 10;
            }
            if (s.SettingsVersion < 11)
            {
                // 0.9.91: The Hunt's Shade starts at half the speed and quickens a third as fast.
                if (s.HuntStartSpeed == 4.5f) s.HuntStartSpeed = 2.25f;
                if (s.HuntQuicken == 0.03f) s.HuntQuicken = 0.01f;
                s.SettingsVersion = 11;
            }
            if (s.SettingsVersion < 12)
            {
                // 0.9.96: the plaza sign's picture points left, so it was turned the wrong way.
                s.PlazaSignPointsRight = false;
                s.SettingsVersion = 12;
            }
            GS = s;
        }
        public GlobalSettings OnSaveGlobal() => GS;

        public void OnLoadLocal(LocalSettings s)
        {
            LS = s;
            // Test saves from before the play mode button (0.1.0 and earlier) were Steel Soul saves
            // the mod took over; any that got as far as a loop keep working.
            if (!LS.IsBorrowedLight && LS.RunSeed != 0) LS.IsBorrowedLight = true;
            // A save from 0.0.3 or earlier can be mid-loop with no saved chain: it used the fixed one.
            if (LS.LoopActive && (LS.Links == null || LS.Links.Count == 0)) LS.Links = LoopChain.Fallback();
            LoopChain.SetLayout(LS.Layout);         // the guardian (False Knight for older saves)
            LoopChain.SetLinks(LS.Links);
            checkReloadedLoop = true;
            ItemChangerSetup.ResetRoomFixCheck();   // this save's own profile gets checked on its first room
            Challenges.ChallengeRun.OnLoad();
            Finale.OnLoad();
            if (LS != null && LS.IsBorrowedLight)
            {
                try { BaseGameReplacements.NoCityCrest(); }
                catch (Exception e) { LogError($"City Crest: {e.Message}"); }
                try { WellShrine.Apply(); }   // runs begun before 0.9.202
                catch (Exception e) { LogError($"Well shrine: {e.Message}"); }
                SlyShop.FitPreviews();
            }
            Endless.OnLoad();
            Blessings.CharmCopies.Sync("save loaded");   // 0.9.231
            copiesDue = true;
        }

        public LocalSettings OnSaveLocal() => LS;

        private static bool copiesDue;

        /// <summary>True while the Knight is inside a loop of an active run.</summary>
        internal static bool LoopIsRunning() => LS.LoopActive && RunIsActive();

        /// <summary>The mod only acts in gameplay scenes of a save started with the Borrowed Light button.</summary>
        private static bool RunIsActive()
        {
            if (GameManager.instance == null || !GameManager.instance.IsGameplayScene()) return false;
            if (PlayerData.instance == null) return false;
            return LS.IsBorrowedLight;
        }

        /// <summary>
        /// Boss fights load an extra scene on top of the room (e.g. Crossroads_10_boss)
        /// that briefly becomes the active scene. Treat it as the room itself.
        /// </summary>
        private static string RoomOf(string scene)
        {
            foreach (string suffix in new[] { "_boss_defeated", "_boss" })
                if (scene.EndsWith(suffix)) return scene.Substring(0, scene.Length - suffix.Length);
            return scene;
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            // Timed (0.9.142): the arrival's cost, for the hitch log's "Arriving in …" line.
            Stopwatch whole = Stopwatch.StartNew();
            try { SceneChanged(from, to); }
            finally { Hitches.Cost("Borrowed Light's room setup", whole.Elapsed.TotalMilliseconds); }
        }

        private void SceneChanged(Scene from, Scene to)
        {
            // A boss scene loading on top of the room (e.g. Crossroads_10_boss) isn't a new room.
            // A room re-entering itself (a sealed exit sending you back) is, and must be rewired.
            try { SceneScout.Log(to); }
            catch (Exception e) { LogError($"Scout: {e.Message}"); }

            if (to.name != RoomOf(to.name)) return;
            string scene = to.name;
            string previous = lastScene;
            lastScene = scene;

            if (!RunIsActive()) return;
            ItemChangerSetup.EnsureRoomFixes();

            if (checkReloadedLoop)
            {
                checkReloadedLoop = false;
                // Resting at a bench inside the loop and quitting is fine: you resume there.
                // Loading anywhere else (usually the Dirtmouth bench) would give hub access mid-loop.
                // 0.9.242: loaded during a pocket bench visit to Dirtmouth: the descent is taken up again to be abandoned.
                PocketBench.ResumeForAbandon(LS);
                if (LS.LoopActive && !LoopChain.IsChainScene(scene)) AbandonLoop(scene);
            }

            // Parse the room logic while the player is in Dirtmouth, so dropping down the well doesn't stall.
            if (scene == LoopChain.HubScene && !LS.LoopActive)
            {
                Stopwatch logic = Stopwatch.StartNew();
                PreloadLogic();
                Hitches.Cost("room logic", logic.Elapsed.TotalMilliseconds);
            }

            // The run's blessing: takes effect in the first room, then keeps costs current.
            BlessingRules.OnRoomEntered();

            // Rescued NPCs live in Dirtmouth.
            if (scene == LoopChain.HubScene)
            {
                Stopwatch figures = Stopwatch.StartNew();
                try { DirtmouthFigures.OnTown(); }
                catch (Exception e) { LogError($"Hub: couldn't place the Dirtmouth figures: {e}"); }
                finally { Hitches.Cost("Dirtmouth's figures", figures.Elapsed.TotalMilliseconds); }
            }

            // Dropping down the well starts a loop.
            if (!LS.LoopActive && previous == LoopChain.HubScene && scene == LoopChain.StartScene)
                StartLoop();

            // Leaving the guardian's arena back to Dirtmouth ends it.
            // (Not after a death in a dream past the last loop: that ends the run, 0.9.73.)
            if (LS.LoopActive && previous == LoopChain.GuardianScene && scene == LoopChain.HubScene && !Endless.Fell)
                EndLoop();

            // Abilities walked past wait beside the bench, every visit until taken.
            if (scene == LoopChain.HubScene)
            {
                try { PlazaSign.OnTown(); }
                catch (Exception e) { LogError($"Plaza sign: {e}"); }
                try { MissedAbilities.OnTown(); }
                catch (Exception e) { LogError($"Missed abilities: {e}"); }
            }

            try { AreaTitles.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Area titles: {e}"); }

            // 0.9.295: the charm message, once a run, where the Knight first sits.
            try { Hub.CharmHint.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Charm hint: {e}"); }

            // 0.9.285: a new Shell run hatches from a lifeblood cocoon in the dark.
            try { Hub.ShellHatch.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Hatch: {e}"); }

            // 0.9.283: the Shell in a Cell poster, once won, hangs in Dirtmouth and the plaza.
            try { Hub.ShellPoster.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Poster: {e}"); }

            // 0.9.221: the base game's Cornifer is away on the challenge courses too.
            if (!LS.LoopActive && Challenges.ChallengeRun.Active)
            {
                try { Hub.CorniferVisit.OnRoomEntered(scene); Hub.MaskMakerVisit.OnRoomEntered(scene); }
                catch (Exception e) { LogError($"Cornifer: {e}"); }
            }

            if (LS.LoopActive)
            {
                LS.LoopRoomsEntered++;
                LoopStats.OnRoomEntered(scene);
                if (LS.MapTier > 0 && !LS.MapHintShown) GameManager.instance.StartCoroutine(Hub.CorniferMap.Remind());
                try { SecretFound.OnRoomEntered(scene); }
                catch (Exception e) { LogError($"Secrets: {e}"); }
                Rewiring.Apply(scene);
                LostNpcs.OnRoomEntered(scene);
                try { Hub.CorniferVisit.OnRoomEntered(scene); Hub.MaskMakerVisit.OnRoomEntered(scene); }
                catch (Exception e) { LogError($"Cornifer: {e}"); }
                try { RoomFoes.OnRoomEntered(scene); }
                catch (Exception e) { LogError($"Foes: {e.Message}"); }
                try { TitheEffects.OnRoomEntered(scene); }
                catch (Exception e) { LogError($"Tithes: Infected: {e}"); }
            }
            try { Letters.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Letters: {e}"); }
            try { ExchangeSites.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Exchange: couldn't set up {scene}: {e}"); }
            try { Market.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Market: {e}"); }
            try { Challenges.TrainingGround.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Training ground: {e}"); }
            try { Challenges.ChallengeRun.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Challenge: {e}"); }
            GuardianTracker.OnRoomEntered(scene);
            try { Finale.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Finale: {e}"); }
            try { Endless.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Endless: {e}"); }
            // Before Grimmchild's level: a save's mark of Troupe Master Grimm's fall is read here (0.9.121).
            try { GrimmTent.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Grimm's tent: {e.Message}"); }
            GuardianRewards.ApplyGrimmchild();
            try { GrimmNursery.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Nursery: {e.Message}"); }
            try { RoomTweaks.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Room tweaks: {e.Message}"); }
            try { PocketBench.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Pocket bench: {e}"); }

            // Logged after rewiring, so it shows where each exit leads now.
            if (GS.LogTransitions) Rewiring.LogExits(scene);
        }

        /// <summary>The run's seed, picked the first time it's needed (the first loop's style needs it as the well's room loads).</summary>
        internal static void EnsureRunSeed()
        {
            if (LS.RunSeed == 0)
            {
                LS.RunSeed = GS.FixedSeed != 0 ? GS.FixedSeed : new Random().Next(1, int.MaxValue);
                LS.DoorExits = GS.LoopDoors;   // 0.9.191: a run's rooms keep the rules it began with
                LS.AbilityRocks = GS.AbilityOnRocks;   // 0.9.295
            }
        }

        private void StartLoop()
        {
            int loop = LS.LoopsCompleted + 1;
            EnsureRunSeed();

            LoopLayout layout = null;
            // (A layout made early as a world loop isn't used for a dream loop, or the other way round:
            // dev mode's "Dream loops now" can change which it is, 0.9.73.)
            if (LS.PendingLayout != null && LS.PendingLoop == loop && LS.PendingLayout.Dream == Endless.IsDreamLoop(loop) && Endless.UpToDate(loop, LS.PendingLayout))
            {
                if (LS.PendingAbilities == AbilitySignature()) { layout = LS.PendingLayout; Log($"Loop {loop}: using the layout generated early (for Cornifer's letter)"); }
                else Log($"Loop {loop}: abilities changed since it was generated early; generating it again");
            }
            LS.PendingLayout = null;
            // 0.9.229: replaying an abandoned loop, the layout it had (its items were placed for it),
            // ahead of any drawn since for Cornifer's letter.
            LoopLayout replay = ReplayLayout(loop);
            if (replay != null)
            {
                layout = replay;
                Log($"Loop {loop}: replayed as it was laid out before it was abandoned (its shrine and caches where they were left)");
            }
            LS.AbandonedLayout = null;
            LS.AbandonedLoop = 0;
            layout = layout ?? GenerateLayout(loop);
            LS.Layout = layout;
            LS.Links = layout.AllLinks();
            LoopChain.SetLayout(layout);
            LS.RoomsByLoop[loop] = Director.RoomsOf(layout, LoopChain.StartScene);   // 0.9.293: the next keeps clear of them

            LS.LoopActive = true;
            LS.GuardianDefeated = false;
            LS.PaidEnemies.Clear();
            PocketBench.Clear(LS);
            MidnightSnack.Clear(LS);
            loopStartTime = UnityEngine.Time.time;
            LS.LoopStartGeo = PlayerData.instance.geo;
            Economy.LoopCharms.OnLoopStart();
            LS.LettersThisLoop.Clear();
            LS.LoopRoomsEntered = 0;
            LoopStats.OnLoopStart();
            Run.Wanderers.OnLoopStart();   // Tiso moves on from the well (0.9.182)

            Log($"Loop {loop} started with {LS.LoopStartGeo} Geo. Style: {LoopStyle.For(loop)?.Name ?? "the rooms' own"}. Main path:");
            for (int i = 0; i < layout.MainPath.Count; i++)
            {
                ChainLink link = layout.MainPath[i];
                string note = i + 1 == layout.AbilityRoom ? $"   <- {layout.AbilityItem} at {layout.AbilityLocation}" : "";
                string entered = link.Entry.Split('[')[0];
                string foes = entered == layout.GuardianScene ? "" : RoomFoes.Note(entered, RoomFoes.Infected);
                Log($"  {i + 1,2}. {link.Exit} -> {link.Entry}{note}{foes}");
            }
            foreach (ChainLink link in layout.SideRooms ?? new List<ChainLink>())
                Log($"  Off the way: {link.Exit} -> {link.Entry}");
            try { LogGrubs(loop, layout); }
            catch (Exception e) { LogError($"Couldn't count grubs: {e.Message}"); }
            try { LostNpcs.Schedule(loop, layout, LS.RunSeed); }
            catch (Exception e) { LogError($"Couldn't choose who's lost in loop {loop}: {e}"); }
            try { Hub.CorniferVisit.Schedule(loop, layout, LS.RunSeed); }
            catch (Exception e) { LogError($"Couldn't place Cornifer in loop {loop}: {e}"); }
            try
            {
                Hub.MaskMakerVisit.Schedule(loop, layout, LS.RunSeed);
                LS.Links = layout.AllLinks();   // 0.9.262: with or without the way to his room
                LoopChain.SetLinks(LS.Links);
            }
            catch (Exception e) { LogError($"Couldn't place the Mask Maker in loop {loop}: {e}"); }
            GuardianInfo guardian = GuardianPool.Get(layout.GuardianId);
            Log($"  Guardian: {guardian?.Name ?? layout.GuardianId} in {layout.GuardianScene}, enter {layout.GuardianEntry}, " +
                (layout.GuardianExit == layout.GuardianEntry ? "leave the way you came once it falls" : $"leave by {layout.GuardianExit}") +
                $"; reward: {GuardianRewards.RewardName(loop)} and its offer");
            foreach (Branch b in layout.Branches)
            {
                Log($"  {(b.Open ? "Open side branch" : "Locked branch")} from room {b.FromRoom}, cache (mask shard or vessel fragment) at {b.RewardLocation}" +
                    (b.DeadEnd ? " (a dead end)" : " (other exits sealed)") + ":");
                foreach (ChainLink link in b.Links) Log($"      {link.Exit} -> {link.Entry}");
            }

            try { LoopPlacements.Place(layout, loop, LS.RunSeed); }
            catch (Exception e) { LogError($"Couldn't place the loop's items: {e}"); }
            TheHunt.OnLoopStart(loop);
            try { TitheEffects.OnLoopStart(loop); }
            catch (Exception e) { LogError($"Tithes: Brittle: {e}"); }
            try { BaseGameReplacements.NoCityCrest(); }   // guardians' own drops kept empty each loop (0.9.165)
            catch (Exception e) { LogError($"Guardians' drops: {e.Message}"); }
            try { WellShrine.Apply(); }   // 0.9.203: on loading, ItemChanger's settings aren't there yet; here they are
            catch (Exception e) { LogError($"Well shrine: {e.Message}"); }
        }

        private static string AbilitySignature() =>
            string.Join(",", Abilities.Current().OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}"));

        /// <summary>
        /// The next loop's layout, generated now and kept for when it starts (Iselda reads Cornifer's
        /// news about it before the drop). Its lost wanderer is chosen too.
        /// </summary>
        internal LoopLayout PeekNextLoop()
        {
            int loop = LS.LoopsCompleted + 1;
            if (loop > LoopPlans.RunLoops && !Run.Finale.Beaten) return null;
            LoopLayout replay = ReplayLayout(loop);
            if (replay != null) return replay;
            if (LS.PendingLayout != null && LS.PendingLoop == loop && LS.PendingAbilities == AbilitySignature()
                && LS.PendingLayout.Dream == Endless.IsDreamLoop(loop) && Endless.UpToDate(loop, LS.PendingLayout)) return LS.PendingLayout;
            if (LS.RunSeed == 0)
            {
                LS.RunSeed = GS.FixedSeed != 0 ? GS.FixedSeed : new Random().Next(1, int.MaxValue);
                LS.DoorExits = GS.LoopDoors;   // 0.9.191: a run's rooms keep the rules it began with
                LS.AbilityRocks = GS.AbilityOnRocks;   // 0.9.295
            }
            LoopLayout layout = GenerateLayout(loop);
            LS.PendingLayout = layout;
            LS.PendingLoop = loop;
            LS.PendingAbilities = AbilitySignature();
            LostNpcs.Schedule(loop, layout, LS.RunSeed);
            return layout;
        }

        /// <summary>An abandoned loop's own layout, for its replay (0.9.229), or null.</summary>
        private LoopLayout ReplayLayout(int loop) =>
            LS.AbandonedLayout != null && LS.AbandonedLoop == loop && LS.LocationsByLoop.ContainsKey(loop)
            && LS.AbandonedLayout.Dream == Endless.IsDreamLoop(loop) ? LS.AbandonedLayout : null;

        private LoopLayout GenerateLayout(int loop)
        {
            try
            {
                LogicData data = RandoDataLoader.Load();
                Dictionary<string, int> before = Abilities.Current();
                LoopPlans.Opening opening = LoopPlans.OpeningFor(loop);
                if (opening != null)
                {
                    // The opening's spell is in hand by the first generated room (its gate needs it),
                    // so the loop's scheduled ability, if it's that spell, is already had.
                    foreach (var kv in opening.Gives)
                        if (!before.TryGetValue(kv.Key, out int have) || have < kv.Value) before[kv.Key] = kv.Value;
                    before["SPELLS"] = before["FIREBALL"] + before["QUAKE"] + before["SCREAM"];
                }

                // Spent spots (an ability's, or an opened shrine's or cache's) are off limits; a spot
                // whose shrine or cache was left behind is free again (0.8.7). This loop's own (a
                // replay) stay allowed, so the same seed reproduces the same loop.
                var usedElsewhere = LoopPlacements.Unavailable(loop);
                Func<string, bool> canPlace = l => LoopPlacements.CanPlaceAt(l) && !usedElsewhere.Contains(l);

                // The loop's key ability, unless it has none or the player already has it
                // (replaying an abandoned loop after picking it up).
                KeyAbility key = AbilitySchedule.For(loop, LS.RunSeed);
                if (key != null && AbilitySchedule.AlreadyHas(key, before)) key = null;
                var after = new Dictionary<string, int>(before);
                if (key != null) foreach (var kv in key.Terms) after[kv.Key] = kv.Value;
                // A spell changes the logic's spell total too (SPELLS counts every spell level).
                after["SPELLS"] = after["FIREBALL"] + after["QUAKE"] + after["SCREAM"];

                // The guardian, fixed the first time the loop is generated: beatable with what the
                // Knight has by the end of the loop, and not one already fought this run.
                // Descent 12 (0.10.5), and every one past it in a won save (0.9.73), ends in a Godhome dream instead; it's
                // still shaped around a world guardian's way in, any one that fits.
                GuardianInfo dream = Endless.IsDreamLoop(loop) ? Endless.ArenaFor(loop, LS.RunSeed) : null;
                GuardianPick pick = dream != null ? ShapeFor(loop, data, after) : PickGuardian(loop, data, after);
                GuardianInfo guardian = GuardianPool.Get(pick.Id);
                GuardianRoute route = new GuardianRoute { Entry = pick.Entry, Exit = pick.Exit };
                // Hornet's lead needs the cloak to be this loop's new ability, and left1 locked without it.
                bool leftWayOpen = key == null || !key.Terms.ContainsKey("LEFTDASH")
                    || before.TryGetValue("LEFTCLAW", out int lc) && lc > 0 || before.TryGetValue("WINGS", out int w) && w > 0
                    || before.TryGetValue("LEFTDASH", out int ld) && ld > 0;
                LoopPlan plan = LoopPlans.For(loop, GS.LoopLength, guardian, route, leftWayOpen);
                plan.AllowDoors = LS.DoorExits;
                plan.AbilityOnRocks = LS.AbilityRocks;
                // 0.9.262: a Shell run without the Pale Plancha keeps a way to the Mask Maker's own room
                // ready off a side branch; it opens only in a descent that qualifies (MaskMakerVisit).
                if (Blessings.BlessingRules.Current?.Id == "Shell" && !LS.PlanchaOwned)
                {
                    plan.HangRoom = Hub.MaskMakerVisit.RoomDoor;
                    plan.ExcludedScenes.Add(Hub.MaskMakerVisit.Room);
                }
                // 0.9.217: Cornifer's map at level 5 or more finds one more secret way in each descent.
                if (LS.MapTier >= 5) plan.MaxBranches++;   // 0.9.191: doors in the paths, for runs begun with them
                bool infected = RoomFoes.Infected;
                plan.NoFoes = s => RoomFoes.Empty(s, infected);
                // Abilities the room logic leans on most can't be walked past (0.9.61).
                plan.AbilityRequired = key != null && AbilitySchedule.Required(key);
                // 0.9.293: the Director. The last descent's rooms are kept out where the way allows, the main path
                // holds one huge, packed room at most, and the best-paced of the layouts tried is the one used.
                bool directed = GS.DirectorOn;
                List<string> lastRooms = RoomsOfLoop(loop - 1), olderRooms = RoomsOfLoop(loop - 2);
                Func<string, int> heat = s => RoomLog.HeatOf(s, infected, data);
                if (directed)
                {
                    plan.Avoid = new HashSet<string>(lastRooms);
                    plan.IsHuge = s => heat(s) == Director.Huge;
                    plan.ShrineOnRocks = GS.ShrineOnRocks;
                }
                // While the Brood's young can starve, a room with next to nothing to eat counts as empty: never two
                // in a row on the main path, and few of them. The last tries go back to truly empty rooms.
                bool feeding = directed && Tithes.IsOn(Tithes.DevouringSwarm);
                Func<string, bool> lean = s => RoomFoes.Count(s, infected) is int foes && foes <= GS.DirectorLeanFoes;
                if (feeding) plan.NoFoes = lean;
                var othersSpots = new HashSet<string>(usedElsewhere);
                othersSpots.ExceptWith(LS.SpentSpots);
                Func<string, bool> canPlaceSpent = l => LoopPlacements.CanPlaceAt(l) && !othersSpots.Contains(l);
                if (loop == 1 && leftWayOpen && GS.HornetLeadsTheWay)
                    Log("Loop 1: no Hornet's lead (the cloak isn't this loop's new ability, or claw or wings already get past Fungus1_02's left exit)");

                // Each loop's seed comes from the run's seed, so a run can be replayed exactly.
                // A loop with an ability retries until it has at least one locked branch.
                LoopLayout fallback = null;
                // 0.9.214: several layouts that work are scored by how cleanly Cornifer's map of them joins
                // up, and the cleanest kept. The try chosen is saved, so laying the loop out again (a replay,
                // or after Cornifer's letter) gives the same loop.
                string sig = AbilitySignature();
                int savedTry = LS.LayoutTryByLoop.TryGetValue(loop, out string saved) && saved.StartsWith(sig + "|")
                    && int.TryParse(saved.Substring(sig.Length + 1), out int st) ? st : -1;
                LoopLayout best = null; double bestScore = double.MaxValue; int bestTry = -1, tried = 0; string bestSummary = null;
                bool any = false, reused = false;
                var choosing = Stopwatch.StartNew();
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    // The last tries are only for a descent that has found nothing yet.
                    if (best != null && attempt >= Director.LastResort) break;
                    int seed = unchecked(LS.RunSeed * 31 + loop * 1009 + attempt);
                    if (directed) Director.Relax(plan, attempt, GS.DirectorHugeLimit);
                    if (feeding && attempt == Director.LastResort) plan.NoFoes = s => RoomFoes.Empty(s, infected);
                    bool reuseSpent = Director.ReuseSpent(attempt, any);
                    if (reuseSpent && !reused)
                    {
                        reused = true;
                        Log($"Loop {loop}: nothing fits with the spots left; spots spent earlier in the run may be used again");
                    }
                    if (attempt == 15 && plan.LateSideRoom != null)
                    {
                        // No late room could take it: back off the well, where it always fits.
                        Log($"Loop {loop}: couldn't hang {plan.LateSideRoom} off a room near the end; it's off the well instead");
                        plan.LateSideRoom = null;
                        if (plan.LateFallback != null) plan.SideRooms.Add(plan.LateFallback);
                    }
                    if (attempt == 16 && plan.AbilityRequired)
                    {
                        Log($"Loop {loop}: couldn't make {key.Item} needed to finish the loop; it can be walked past this time (it waits in Dirtmouth if it is)");
                        plan.AbilityRequired = false;
                    }
                    if (attempt == 12 && plan.RequiredScene != null)
                    {
                        // Twelve tries couldn't fit the required room and its branch: do without.
                        Log($"Loop {loop}: couldn't fit {plan.RequiredScene} with a branch behind {plan.RequiredLock}; going without");
                        plan.RequiredScene = null;
                        plan.RequiredLock = null;
                    }
                    if (attempt == 18 && !plan.BranchOptional)
                    {
                        Log($"Loop {loop}: no seed fitted a side branch; the last tries may go without");
                        plan.BranchOptional = true;
                    }
                    var timer = Stopwatch.StartNew();
                    LoopLayout layout = new LoopGenerator(data, plan, before, after, key?.Item,
                        reuseSpent ? canPlaceSpent : canPlace, seed).Generate();
                    timer.Stop();

                    if (layout == null)
                    {
                        Log($"No loop for seed {seed} ({timer.ElapsedMilliseconds} ms); retrying");
                        continue;
                    }
                    any = true;
                    // A locked branch is still preferred over an open one (0.9.261) for a loop with an ability.
                    if (key != null && !layout.Branches.Any(b => !b.Open) && attempt < 9 && plan.RequiredScene == null)
                    {
                        fallback = fallback ?? layout;
                        continue;
                    }
                    if (savedTry >= 0 && attempt < savedTry) continue;   // laid out before: the same try again
                    if (savedTry >= 0)
                    {
                        LS.LayoutTryByLoop[loop] = sig + "|" + attempt;
                        Log($"Generated loop {loop} (run seed {LS.RunSeed}, attempt {attempt + 1}) in {timer.ElapsedMilliseconds} ms; the same try as before");
                        return Dreamed(WithGuardian(layout, pick, guardian), dream);
                    }

                    // How well this one does: its pace (the Director), and how cleanly its map joins up (0 clean; -1: no map loaded).
                    string mapNote = "not checked", pace = null;
                    int mapScore = GS.MapTries > 1 ? Hub.CorniferMap.Score(layout, out mapNote) : 0;
                    double score = Math.Max(0, mapScore);
                    if (directed)
                        score = Director.Score(layout, loop, LoopChain.StartScene, heat, GS.DirectorHugeLimit, lastRooms, olderRooms,
                                    feeding ? lean : null, GS.DirectorLeanLimit, GS.DirectorBenchWeight, out pace)
                                + score * GS.DirectorMapWeight;
                    tried++;
                    if (score < bestScore)
                    {
                        best = layout; bestScore = score; bestTry = attempt;
                        bestSummary = (pace != null ? $"Director: {pace}; " : "") +
                            (mapScore < 0 ? "the game's map isn't loaded, so its map wasn't checked" : $"Cornifer's map scores {mapScore} ({mapNote})");
                    }
                    // Keep looking for a better one, short of the tries allowed and of the time.
                    if (score > 0 && tried < GS.MapTries && (!directed || choosing.Elapsed.TotalSeconds < GS.DirectorSeconds)) continue;
                    break;
                }
                if (best != null)
                {
                    LS.LayoutTryByLoop[loop] = sig + "|" + bestTry;
                    Log($"Generated loop {loop} (run seed {LS.RunSeed}, attempt {bestTry + 1}; best of {tried}, score {bestScore:0.0}) in {choosing.ElapsedMilliseconds} ms" +
                        (plan.AbilityRequired ? $"; {key.Item} is needed to finish it" : "") + $". {bestSummary}");
                    if (best.ShrineLocation == null) LogWarn($"Loop {loop}: no spot on the main path for a charm shrine, so it has none");
                    return Dreamed(WithGuardian(best, pick, guardian), dream);
                }
                if (fallback != null)
                {
                    Log($"Generated loop {loop} with no locked branch{(fallback.Branches.Count > 0 ? " (an open side branch instead)" : "")}");
                    return Dreamed(WithGuardian(fallback, pick, guardian), dream);
                }
                LogError($"Couldn't generate loop {loop} in 20 attempts");
            }
            catch (Exception e)
            {
                LogError($"Loop generation failed: {e}");
            }

            // The fallback chain ends at False Knight.
            LogWarn("Using the fallback chain (no ability or branches, False Knight as guardian)");
            var fk = new GuardianPick { Id = "False_Knight", Entry = "right1", Exit = "left1" };
            if (!Endless.IsDreamLoop(loop)) LS.GuardianByLoop[loop] = fk;   // a dream loop keeps its dream
            LoopLayout fkLayout = WithGuardian(new LoopLayout { MainPath = LoopChain.Fallback() }, fk, GuardianPool.Get(fk.Id));
            return Endless.IsDreamLoop(loop) ? Endless.IntoDream(fkLayout, Endless.ArenaFor(loop, LS.RunSeed)) : fkLayout;
        }

        /// <summary>
        /// The rooms of an earlier descent (0.9.293), to keep the next clear of them: as noted when it began,
        /// or, for a run begun before that was kept, the last descent's own layout. Empty if unknown.
        /// </summary>
        private List<string> RoomsOfLoop(int loop)
        {
            if (loop < 1) return new List<string>();
            if (LS.RoomsByLoop.TryGetValue(loop, out List<string> rooms)) return rooms;
            return loop == LS.LoopsCompleted && !LS.LoopActive && LS.Layout != null
                ? Director.RoomsOf(LS.Layout, LoopChain.StartScene) : new List<string>();
        }

        private GuardianPick PickGuardian(int loop, LogicData data, IReadOnlyDictionary<string, int> items)
        {
            if (LS.GuardianByLoop.TryGetValue(loop, out GuardianPick saved) && GuardianPool.Get(saved.Id) != null && Endless.Get(saved.Id) == null)
                return saved;

            // Past the last loop (a won save going on, 0.9.70) the guardians not yet fought come first,
            // from any tier (Choose falls back to lower tiers once a tier is used up).
            var fought = LS.GuardianByLoop.Where(kv => kv.Key < loop).Select(kv => kv.Value.Id).ToList();
            fought.AddRange(LoopPlans.OpeningGuardians());   // Soul Master opens loop 4
            var chosen = GuardianPool.Choose(loop, LS.RunSeed, data, items, fought);

            GuardianInfo forced = GuardianPool.Get(GS.ForceGuardian);
            if (!string.IsNullOrEmpty(GS.ForceGuardian))
            {
                GuardianRoute r = forced?.Routes.FirstOrDefault(x => GuardianPool.Works(forced, x, data, items, fought));
                if (r != null) chosen = (forced, r);
                else LogWarn($"ForceGuardian \"{GS.ForceGuardian}\" isn't a guardian that can be beaten with what you have; ignoring it");
            }
            GuardianPick pick;
            if (chosen.HasValue)
            {
                pick = new GuardianPick { Id = chosen.Value.guardian.Id, Entry = chosen.Value.route.Entry, Exit = chosen.Value.route.Exit };
            }
            else
            {
                LogWarn($"No guardian in tier {GuardianPool.TierFor(loop)} fits loop {loop}; using False Knight");
                pick = new GuardianPick { Id = "False_Knight", Entry = "right1", Exit = "left1" };
            }
            LS.GuardianByLoop[loop] = pick;
            return pick;
        }

        private static LoopLayout Dreamed(LoopLayout layout, GuardianInfo dream) =>
            dream != null ? Endless.IntoDream(layout, dream) : layout;

        /// <summary>A loop that ends in a dream: any world guardian's way in that fits, fought or not, to shape it around.</summary>
        private GuardianPick ShapeFor(int loop, LogicData data, IReadOnlyDictionary<string, int> items)
        {
            // 0.10.6: one entered from the side, if there is one: the quiet room before the dream is walked through.
            var chosen = GuardianPool.Choose(loop, LS.RunSeed, data, items, new List<string>(), r => r.Entry.StartsWith("left") || r.Entry.StartsWith("right"))
                ?? GuardianPool.Choose(loop, LS.RunSeed, data, items, new List<string>());
            if (chosen.HasValue)
                return new GuardianPick { Id = chosen.Value.guardian.Id, Entry = chosen.Value.route.Entry, Exit = chosen.Value.route.Exit };
            Log($"Loop {loop}: no world guardian's way in fits to shape it around; False Knight's");
            return new GuardianPick { Id = "False_Knight", Entry = "right1", Exit = "left1" };
        }

        private static LoopLayout WithGuardian(LoopLayout layout, GuardianPick pick, GuardianInfo guardian)
        {
            layout.GuardianId = pick.Id;
            layout.GuardianScene = guardian.Scene;
            layout.GuardianEntry = pick.Entry;
            layout.GuardianExit = pick.Exit;
            return layout;
        }

        private void PreloadLogic()
        {
            try
            {
                var timer = Stopwatch.StartNew();
                RandoDataLoader.Load();
                if (timer.ElapsedMilliseconds > 0) Log($"Room logic ready ({timer.ElapsedMilliseconds} ms)");
            }
            catch (Exception e)
            {
                LogError($"Couldn't load room logic: {e.Message}");
            }
        }

        /// <summary>
        /// A loop is all or nothing: everything it gave but the ability is taken back, and the next drop down the
        /// well replays the same loop. Same seed, same rooms, so abandoning can't reroll a loop.
        /// </summary>
        private static int? geoHeldOver;

        private static System.Collections.IEnumerator GeoBackAfterSave(PlayerData pd, int written)
        {
            yield return null;
            if (geoHeldOver == null || pd == null) yield break;
            pd.geo = geoHeldOver.Value + (pd.geo - written);   // anything picked up meanwhile kept
            geoHeldOver = null;
        }

        private void AbandonLoop(string loadedIn)
        {
            // Straight from PlayerData: this runs while a save is loading, before the HUD's Geo counter
            // exists, and going through HeroController.TakeGeo threw there (0.0.18), which left the
            // loop half-abandoned. The HUD reads the new total when it appears.
            // 0.9.193: back to exactly what the Knight had at the well, Geo spent in it (Cornifer's letters)
            // included; the letters themselves are taken back, and the loop's Geo rocks made whole.
            // 0.9.222: quitting out of a descent once hurt (healed or not) doesn't buy a clean replay:
            // that descent can no longer be Flawless. Not a Nightmare.
            if (LS.LoopHits > 0)
            {
                LS.HurtAbandonedLoop = LS.LoopsCompleted + 1;
                Log($"Loop {LS.HurtAbandonedLoop} abandoned after {LS.LoopHits} blow(s): its replay can't be Flawless");
            }
            int gained = PlayerData.instance.geo - LS.LoopStartGeo;
            PlayerData.instance.geo = System.Math.Max(0, LS.LoopStartGeo);
            Hub.Letters.UndoLoop(LS);
            try { Economy.LoopCharms.TakeBack(LS); }   // 0.10.16 (user): its charms too; 0.10.27: all but the ability
            catch (Exception e) { LogError($"Loop charms: {e}"); }
            Run.RoomTweaks.RespawnGeoRocks();

            LS.LoopActive = false;
            PocketBench.Clear(LS);
            MidnightSnack.Clear(LS);
            LS.PaidEnemies.Clear();
            LS.Links.Clear();
            LS.AbandonedLayout = LS.Layout;   // 0.9.229: the replay goes the same way, to the same spots
            LS.AbandonedLoop = LS.Layout != null ? LS.LoopsCompleted + 1 : 0;
            LS.Layout = null;
            LS.GuardianDefeated = false;
            LoopChain.SetLayout(null);
            loopStartTime = null;

            Log($"Loop {LS.LoopsCompleted + 1} abandoned: the game loaded in {loadedIn}, outside the loop. " +
                $"Geo back to {LS.LoopStartGeo} ({(gained >= 0 ? "took back " + gained : "gave back " + (-gained))}); the next drop down the well replays it.");
        }

        /// <summary>
        /// Home from a loop: saving and quitting now wakes the Knight on Dirtmouth's bench. A bench sat
        /// on during the loop would otherwise still be the respawn, and a reload put the Knight back
        /// in that loop's room (0.6.4).
        /// </summary>
        internal static void RespawnAtHomeBench()
        {
            PlayerData pd = PlayerData.instance;
            if (pd == null) return;
            pd.SetString(nameof(PlayerData.respawnScene), LoopChain.HubScene);
            pd.SetString(nameof(PlayerData.respawnMarkerName), "RestBench");
            pd.SetInt(nameof(PlayerData.respawnType), 1);
            pd.mapZone = GlobalEnums.MapZone.TOWN;
        }

        /// <summary>
        /// During a loop, every respawn spot is moved to Dirtmouth's bench as the game saves: saving and
        /// quitting wakes the Knight at home, and the loop counts as abandoned (its Geo taken back, the
        /// same loop replayed). From 0.9.89 that includes a bench sat on in the loop, which used to be
        /// kept so the Knight resumed there; before, only the game's own hard save after a fight was moved.
        /// </summary>
        private void KeepRespawnOnBench()
        {
            if (LS == null || !LS.IsBorrowedLight || !LS.LoopActive) return;
            if (PocketBench.HoldRespawn) return;   // 0.9.242: the pocket bench's way back is loading
            PlayerData pd = PlayerData.instance;
            if (pd == null || pd.respawnScene == LoopChain.HubScene) return;
            Log($"Respawn: {pd.respawnScene}[{pd.respawnMarkerName}] (type {pd.respawnType}) is in the loop; a reload wakes the Knight on Dirtmouth's bench instead");
            RespawnAtHomeBench();
        }

        /// <summary>0.9.242: the descent's clock skips this long (a pocket bench visit to Dirtmouth).</summary>
        internal void ShiftLoopClock(float seconds)
        {
            if (loopStartTime.HasValue) loopStartTime += seconds;
        }

        /// <summary>
        /// Up out of the well (0.10.16, user): to the right after the first descent, so the player looks that way and sees
        /// the plaza's sign; to the left after the rest. The game's own gate goes by the way the Knight last faced.
        /// </summary>
        private void ComeOut(bool right)
        {
            TransitionPoint well = UnityEngine.Object.FindObjectsOfType<TransitionPoint>()
                .FirstOrDefault(t => t.gameObject.scene.name == LoopChain.HubScene && t.gameObject.name == LoopChain.HubReturnGate);
            if (well == null) { LogWarn("The well's gate wasn't found; the Knight comes out the way they faced"); return; }
            well.alwaysEnterRight = right;
            well.alwaysEnterLeft = !right;
            Log($"Up out of the well, to the {(right ? "right" : "left")}");
        }

        private void EndLoop()
        {
            Safety.ControlRestore.CancelDiveOnArrival();   // a dive out of the arena's floor comes along
            bool feeDue = Tithes.IsOn(Tithes.Quota);   // asked while the loop is still on (a trial counts)
            LS.LoopActive = false;
            PocketBench.Clear(LS);
            MidnightSnack.Clear(LS);
            LS.LoopsCompleted++;
            LS.LettersThisLoop.Clear();   // a finished loop's letters are kept
            ShellLifeblood.BankOnReturn();   // before anything else can touch the Knight's lifeblood
            Economy.LoopCharms.OnLoopEnd();
            RespawnAtHomeBench();
            ComeOut(LS.LoopsCompleted == 1);
            LoopPlacements.ExpireLeftovers(LS.LoopsCompleted);
            RoomTweaks.RespawnGeoRocks();
            RoomTweaks.ResetMantisRespect();
            int geo = PlayerData.instance.geo - LS.LoopStartGeo;
            string time = "time unavailable (reloaded mid-loop)";
            int seconds = -1;
            if (loopStartTime.HasValue)
            {
                seconds = (int)(UnityEngine.Time.time - loopStartTime.Value);
                time = $"{seconds / 60}m {seconds % 60:00}s";
            }
            loopStartTime = null;
            Log($"Loop {LS.LoopsCompleted} complete: {time}, " +
                $"{LS.LoopRoomsEntered} rooms entered, net Geo {geo:+#;-#;0}");

            // Anything the guardian left that the Knight didn't pick up waits in Dirtmouth, and so
            // does an ability walked past: beside the bench, named on the report (0.9.61).
            GuardianRewards.OnReturnHome(LS.LoopsCompleted);
            string titheFound = null;
            try { titheFound = Tithes.AtLoopEnd(LS.LoopsCompleted); }
            catch (Exception e) { LogError($"Tithes: couldn't settle the trial: {e.Message}"); }
            int feePaid = 0;
            try { feePaid = Tithes.CollectFee(LS.LoopsCompleted, feeDue); }
            catch (Exception e) { LogError($"Tithes: couldn't collect the fee: {e.Message}"); }
            List<string> missed = new List<string>();
            try { missed = MissedAbilities.AtLoopEnd(LS.LoopsCompleted, LS.Layout?.AbilityLocation); }
            catch (Exception e) { LogError($"Couldn't bring the missed ability home: {e.Message}"); }

            // The loop's report: saved with the run and shown once the Knight lands.
            try
            {
                LoopReport report = LoopStats.Report(LS.LoopsCompleted, LS.Layout, seconds);
                report.Missed = missed;
                report.TitheFound = titheFound;
                report.TithePaid = feePaid;
                try { report.Feat = Blessings.BladeFeats.OnLoopComplete(LS.LoopsCompleted); }
                catch (Exception e) { LogError($"Blade feats: {e.Message}"); }
                LS.LoopReports.Add(report);
                if (feePaid < 0)
                {
                    // Tithe, unpaid: no report; the deity is displeased and the run ends here.
                    Tithes.Displeased(LS.LoopsCompleted);
                    return;
                }
                Log($"Loop {report.Loop} report: grade {report.Grade} ({report.Score}); {report.Rooms}/{report.RoomTotal} rooms, " +
                    $"{report.Secrets}/{report.SecretTotal} secrets, {report.Grubs}/{report.GrubTotal} grubs, {report.Geo} Geo collected, " +
                    $"{report.MasksLost} masks lost in {report.Hits} hits, lost: {report.Lost ?? "nobody"}{(report.Lost != null ? (report.Rescued ? " (rescued)" : " (not rescued)") : "")}" +
                    (report.Missed.Count > 0 ? $", missed: {string.Join(", ", report.Missed)}" : ""));
                RoomLog.Finish($"loop {report.Loop} cleared");
                LoopReportScreen.Show(report);
            }
            catch (Exception e)
            {
                LogError($"Couldn't make the loop report: {e}");
                if (feePaid < 0) { Tithes.Displeased(LS.LoopsCompleted); return; }
                Safety.ControlRestore.AfterArriving();
            }
        }
    
        /// <summary>
        /// For setting the Grubfather's thresholds (hub stage 5): how many grub jars this loop's rooms
        /// hold, on the main path and behind its locked branches, and how many are freed so far.
        /// </summary>
        private void LogGrubs(int loop, LoopLayout layout)
        {
            // Grub jars aren't among the room logic's pickup spots (0.4.4 counted 0 every loop), so
            // they come from ItemChanger's location list instead.
            var (allMain, allBranches) = LoopStats.GrubsIn(layout);
            var (main, branches) = LoopStats.CountWaitingGrubs(layout);
            int already = allMain + allBranches - main - branches;
            Log($"  Grubs: {main} on the main path, {branches} behind branches" +
                (already > 0 ? $" ({already} more in these rooms, freed in earlier descents)" : "") +
                $"; {PlayerData.instance.GetInt(nameof(PlayerData.grubsCollected))} freed so far this run");
        }
}
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using DeityRun.Blessings;
using DeityRun.Economy;
using DeityRun.Generation;
using DeityRun.Guardians;
using DeityRun.Hub;
using DeityRun.Logic;
using DeityRun.Run;
using DeityRun.Rewards;
using DeityRun.Safety;
using Modding;
using UnityEngine.SceneManagement;

namespace DeityRun
{
    public class DeityRunMod : Mod, IGlobalSettings<GlobalSettings>, ILocalSettings<LocalSettings>, IMenuMod
    {
        public static DeityRunMod Instance { get; private set; }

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

        public DeityRunMod() : base("Deity Run")
        {
            Instance = this;
            // SFCore builds inventory pages when the game's cameras start, which can happen before
            // Initialize runs, so the Blessing page is registered here, while mods are still loading.
            try { BlessingPane.Hook(); }
            catch (Exception e) { LogError($"Couldn't register the Blessing page: {e}"); }
        }

        /// <summary>From the project's Version (DeityRun.csproj), so the menu can't fall behind the build.</summary>
        public override string GetVersion()
        {
            Version v = typeof(DeityRunMod).Assembly.GetName().Version;
            return $"{v.Major}.{v.Minor}.{v.Build}-slice";
        }

        /// <summary>The rescuable NPCs, loaded from their home rooms so they can stand in Dirtmouth.</summary>
        public override List<(string, string)> GetPreloadNames() => NpcRoster.PreloadNames().Concat(LoopStyle.PreloadNames()).Concat(ExchangeSites.PreloadNames()).Concat(SageLightningArts.PreloadNames()).ToList();

        public override void Initialize(Dictionary<string, Dictionary<string, UnityEngine.GameObject>> preloadedObjects)
        {
            Instance = this;
            try { NpcRoster.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Hub: couldn't keep the preloaded NPCs: {e}"); }
            try { LoopStyle.Save(preloadedObjects); LoopStyle.Hook(); }
            catch (Exception e) { LogError($"Loop style: couldn't keep the preloaded rooms: {e}"); }
            try { SageLightningArts.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Sage: couldn't keep the preloaded Charged Lumafly: {e}"); }
            try { ExchangeSites.Save(preloadedObjects); }
            catch (Exception e) { LogError($"Exchange: couldn't keep the machine: {e}"); }
            // Fully qualified: the game has its own global SceneManager class that would win otherwise.
            UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnSceneChanged;
            // Mid-loop, only a bench can be where the Knight wakes (0.9.17): the game sets its own
            // respawn spot after some fights (Soul Master's arena, the Knight lying on the floor).
            ModHooks.BeforeSavegameSaveHook += _ => KeepRespawnOnBench();
            ModHooks.HeroUpdateHook += KeepRespawnOnBench;
            // A new save must not inherit the loop state of the last one loaded.
            ModHooks.NewGameHook += () =>
            {
                LS = new LocalSettings
                {
                    IsDeityRun = DeityRunModeConstructor.Starting,
                    Deity = DeityRunModeConstructor.Starting ? DeityRunModeConstructor.ChosenDeity : null,
                };
                DeityRunModeConstructor.Starting = false;
                LoopChain.SetLayout(null);
                if (LS.IsDeityRun) Log("New Deity Run");
                // The Brood's Grimmchild before Dirtmouth first loads, so the Troupe's tents are
                // there from the start. If the save isn't ready yet, the first room gives it instead.
                if (LS.IsDeityRun && LS.Deity == "Brood")
                {
                    try { BlessingRules.GiveBroodGrimmchild(); }
                    catch (Exception e) { LogWarn($"Blessing: Grimmchild at new game failed ({e.Message}); the first room will give it"); }
                }
            };
            MenuChanger.ModeMenu.AddMode(new DeityRunModeConstructor());
            ItemChangerSetup.Hook();
            EnemyGeo.Hook();
            Caches.Hook();
            ReturnToEntrance.Hook();
            SafeGround.Hook();
            OffPathGuard.Hook();
            LoopStats.Hook();
            GuardianTracker.Hook();
            BlessingRules.Hook();
            BladeFavors.Hook();
            SageSpells.Hook();
            SageLightningArts.Hook();
            BroodMitosis.Hook();
            ExcessFavors.Hook();
            RoomTweaks.Hook();
            SecretFound.Hook();
            ShellLifeblood.Hook();
            ShellRiotShield.Hook();
            DirtmouthFigures.Hook();
            SlyShop.Hook();
            Market.Hook();
            GrimmTent.Hook();
            Stags.Hook();
            Letters.Hook();
            Challenges.ChallengeRun.Hook();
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
            GS = s;
        }
        public GlobalSettings OnSaveGlobal() => GS;

        public void OnLoadLocal(LocalSettings s)
        {
            LS = s;
            // Test saves from before the play mode button (0.1.0 and earlier) were Steel Soul saves
            // the mod took over; any that got as far as a loop keep working.
            if (!LS.IsDeityRun && LS.RunSeed != 0) LS.IsDeityRun = true;
            // A save from 0.0.3 or earlier can be mid-loop with no saved chain: it used the fixed one.
            if (LS.LoopActive && (LS.Links == null || LS.Links.Count == 0)) LS.Links = LoopChain.Fallback();
            LoopChain.SetLayout(LS.Layout);         // the guardian (False Knight for older saves)
            LoopChain.SetLinks(LS.Links);
            checkReloadedLoop = true;
            ItemChangerSetup.ResetRoomFixCheck();   // this save's own profile gets checked on its first room
            Challenges.ChallengeRun.OnLoad();
        }

        public LocalSettings OnSaveLocal() => LS;

        /// <summary>True while the Knight is inside a loop of an active run.</summary>
        internal static bool LoopIsRunning() => LS.LoopActive && RunIsActive();

        /// <summary>The mod only acts in gameplay scenes of a save started with the Deity Run button.</summary>
        private static bool RunIsActive()
        {
            if (GameManager.instance == null || !GameManager.instance.IsGameplayScene()) return false;
            if (PlayerData.instance == null) return false;
            return LS.IsDeityRun;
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
                if (LS.LoopActive && !LoopChain.IsChainScene(scene)) AbandonLoop(scene);
            }

            // Parse the room logic while the player is in Dirtmouth, so dropping down the well doesn't stall.
            if (scene == LoopChain.HubScene && !LS.LoopActive) PreloadLogic();

            // The run's blessing: takes effect in the first room, then keeps costs current.
            BlessingRules.OnRoomEntered();

            // Rescued NPCs live in Dirtmouth.
            if (scene == LoopChain.HubScene)
            {
                try { DirtmouthFigures.OnTown(); }
                catch (Exception e) { LogError($"Hub: couldn't place the Dirtmouth figures: {e}"); }
            }

            // Dropping down the well starts a loop.
            if (!LS.LoopActive && previous == LoopChain.HubScene && scene == LoopChain.StartScene)
                StartLoop();

            // Leaving the guardian's arena back to Dirtmouth ends it.
            if (LS.LoopActive && previous == LoopChain.GuardianScene && scene == LoopChain.HubScene)
                EndLoop();

            if (LS.LoopActive)
            {
                LS.LoopRoomsEntered++;
                LoopStats.OnRoomEntered(scene);
                try { SecretFound.OnRoomEntered(scene); }
                catch (Exception e) { LogError($"Secrets: {e}"); }
                Rewiring.Apply(scene);
                LostNpcs.OnRoomEntered(scene);
            }
            try { Letters.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Letters: {e}"); }
            try { ExchangeSites.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Exchange: couldn't set up {scene}: {e}"); }
            try { Market.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Market: {e}"); }
            try { Challenges.ChallengeRun.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Challenge: {e}"); }
            GuardianTracker.OnRoomEntered(scene);
            GuardianRewards.ApplyGrimmchild();
            try { RoomTweaks.OnRoomEntered(scene); }
            catch (Exception e) { LogError($"Room tweaks: {e.Message}"); }

            // Logged after rewiring, so it shows where each exit leads now.
            if (GS.LogTransitions) Rewiring.LogExits(scene);
        }

        /// <summary>The run's seed, picked the first time it's needed (the first loop's style needs it as the well's room loads).</summary>
        internal static void EnsureRunSeed()
        {
            if (LS.RunSeed == 0)
                LS.RunSeed = GS.FixedSeed != 0 ? GS.FixedSeed : new Random().Next(1, int.MaxValue);
        }

        private void StartLoop()
        {
            int loop = LS.LoopsCompleted + 1;
            EnsureRunSeed();

            LoopLayout layout = null;
            if (LS.PendingLayout != null && LS.PendingLoop == loop)
            {
                if (LS.PendingAbilities == AbilitySignature()) { layout = LS.PendingLayout; Log($"Loop {loop}: using the layout generated early (for Cornifer's letter)"); }
                else Log($"Loop {loop}: abilities changed since it was generated early; generating it again");
            }
            LS.PendingLayout = null;
            layout = layout ?? GenerateLayout(loop);
            LS.Layout = layout;
            LS.Links = layout.AllLinks();
            LoopChain.SetLayout(layout);

            LS.LoopActive = true;
            LS.GuardianDefeated = false;
            LS.PaidEnemies.Clear();
            loopStartTime = UnityEngine.Time.time;
            LS.LoopStartGeo = PlayerData.instance.geo;
            LS.LoopRoomsEntered = 0;
            LoopStats.OnLoopStart();

            Log($"Loop {loop} started with {LS.LoopStartGeo} Geo. Style: {LoopStyle.For(loop)?.Name ?? "the rooms' own"}. Main path:");
            for (int i = 0; i < layout.MainPath.Count; i++)
            {
                ChainLink link = layout.MainPath[i];
                string note = i + 1 == layout.AbilityRoom ? $"   <- {layout.AbilityItem} at {layout.AbilityLocation}" : "";
                Log($"  {i + 1,2}. {link.Exit} -> {link.Entry}{note}");
            }
            foreach (ChainLink link in layout.SideRooms ?? new List<ChainLink>())
                Log($"  Off the way: {link.Exit} -> {link.Entry}");
            try { LogGrubs(loop, layout); }
            catch (Exception e) { LogError($"Couldn't count grubs: {e.Message}"); }
            try { LostNpcs.Schedule(loop, layout, LS.RunSeed); }
            catch (Exception e) { LogError($"Couldn't choose who's lost in loop {loop}: {e}"); }
            GuardianInfo guardian = GuardianPool.Get(layout.GuardianId);
            Log($"  Guardian: {guardian?.Name ?? layout.GuardianId} in {layout.GuardianScene}, enter {layout.GuardianEntry}, " +
                (layout.GuardianExit == layout.GuardianEntry ? "leave the way you came once it falls" : $"leave by {layout.GuardianExit}") +
                $"; reward: {GuardianRewards.RewardName(loop)} and its offer");
            foreach (Branch b in layout.Branches)
            {
                Log($"  Locked branch from room {b.FromRoom}, cache (mask shard or vessel fragment) at {b.RewardLocation}" +
                    (b.DeadEnd ? " (a dead end)" : " (other exits sealed)") + ":");
                foreach (ChainLink link in b.Links) Log($"      {link.Exit} -> {link.Entry}");
            }

            try { LoopPlacements.Place(layout, loop, LS.RunSeed); }
            catch (Exception e) { LogError($"Couldn't place the loop's items: {e}"); }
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
            if (loop > LoopPlans.RunLoops) return null;
            if (LS.PendingLayout != null && LS.PendingLoop == loop && LS.PendingAbilities == AbilitySignature()) return LS.PendingLayout;
            if (LS.RunSeed == 0)
                LS.RunSeed = GS.FixedSeed != 0 ? GS.FixedSeed : new Random().Next(1, int.MaxValue);
            LoopLayout layout = GenerateLayout(loop);
            LS.PendingLayout = layout;
            LS.PendingLoop = loop;
            LS.PendingAbilities = AbilitySignature();
            LostNpcs.Schedule(loop, layout, LS.RunSeed);
            return layout;
        }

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
                GuardianPick pick = PickGuardian(loop, data, after);
                GuardianInfo guardian = GuardianPool.Get(pick.Id);
                GuardianRoute route = new GuardianRoute { Entry = pick.Entry, Exit = pick.Exit };
                // Hornet's lead needs the cloak to be this loop's new ability, and left1 locked without it.
                bool leftWayOpen = key == null || !key.Terms.ContainsKey("LEFTDASH")
                    || before.TryGetValue("LEFTCLAW", out int lc) && lc > 0 || before.TryGetValue("WINGS", out int w) && w > 0
                    || before.TryGetValue("LEFTDASH", out int ld) && ld > 0;
                LoopPlan plan = LoopPlans.For(loop, GS.LoopLength, guardian, route, leftWayOpen);
                if (loop == 1 && leftWayOpen && GS.HornetLeadsTheWay)
                    Log("Loop 1: no Hornet's lead (the cloak isn't this loop's new ability, or claw or wings already get past Fungus1_02's left exit)");

                // Each loop's seed comes from the run's seed, so a run can be replayed exactly.
                // A loop with an ability retries until it has at least one locked branch.
                LoopLayout fallback = null;
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    int seed = unchecked(LS.RunSeed * 31 + loop * 1009 + attempt);
                    if (attempt == 12 && plan.RequiredScene != null)
                    {
                        // Twelve tries couldn't fit the required room and its branch: do without.
                        Log($"Loop {loop}: couldn't fit {plan.RequiredScene} with a branch behind {plan.RequiredLock}; going without");
                        plan.RequiredScene = null;
                        plan.RequiredLock = null;
                    }
                    var timer = Stopwatch.StartNew();
                    LoopLayout layout = new LoopGenerator(data, plan, before, after, key?.Item,
                        canPlace, seed).Generate();
                    timer.Stop();

                    if (layout == null)
                    {
                        Log($"No loop for seed {seed} ({timer.ElapsedMilliseconds} ms); retrying");
                        continue;
                    }
                    if (key != null && layout.Branches.Count == 0 && attempt < 9 && plan.RequiredScene == null)
                    {
                        fallback = fallback ?? layout;
                        continue;
                    }
                    Log($"Generated loop {loop} (run seed {LS.RunSeed}, attempt {attempt + 1}) in {timer.ElapsedMilliseconds} ms");
                    return WithGuardian(layout, pick, guardian);
                }
                if (fallback != null)
                {
                    Log($"Generated loop {loop} with no locked branch");
                    return WithGuardian(fallback, pick, guardian);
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
            LS.GuardianByLoop[loop] = fk;
            return WithGuardian(new LoopLayout { MainPath = LoopChain.Fallback() }, fk, GuardianPool.Get(fk.Id));
        }

        private GuardianPick PickGuardian(int loop, LogicData data, IReadOnlyDictionary<string, int> items)
        {
            if (LS.GuardianByLoop.TryGetValue(loop, out GuardianPick saved) && GuardianPool.Get(saved.Id) != null)
                return saved;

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
        /// A loop is all or nothing: the Geo it gave is taken back, and the next drop down the
        /// well replays the same loop. Same seed, same rooms, so abandoning can't reroll a loop.
        /// </summary>
        private void AbandonLoop(string loadedIn)
        {
            // Straight from PlayerData: this runs while a save is loading, before the HUD's Geo counter
            // exists, and going through HeroController.TakeGeo threw there (0.0.18), which left the
            // loop half-abandoned. The HUD reads the new total when it appears.
            int gained = PlayerData.instance.geo - LS.LoopStartGeo;
            if (gained > 0) PlayerData.instance.geo = System.Math.Max(0, PlayerData.instance.geo - gained);

            LS.LoopActive = false;
            LS.PaidEnemies.Clear();
            LS.Links.Clear();
            LS.Layout = null;
            LS.GuardianDefeated = false;
            LoopChain.SetLayout(null);
            loopStartTime = null;

            Log($"Loop {LS.LoopsCompleted + 1} abandoned: the game loaded in {loadedIn}, outside the loop. " +
                $"Took back {System.Math.Max(gained, 0)} Geo earned in it; the next drop down the well replays it.");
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
        /// During a loop, a respawn spot that isn't a bench (the game's own hard save after a fight,
        /// which wakes the Knight lying on the floor) is moved to Dirtmouth's bench: saving and quitting
        /// then wakes the Knight at home, as anywhere else in a loop without a bench. A bench sat on in
        /// the loop is still kept, so the Knight resumes there.
        /// </summary>
        private void KeepRespawnOnBench()
        {
            if (LS == null || !LS.IsDeityRun || !LS.LoopActive) return;
            PlayerData pd = PlayerData.instance;
            if (pd == null || pd.respawnType == 1 || pd.respawnScene == LoopChain.HubScene) return;
            Log($"Respawn: {pd.respawnScene}[{pd.respawnMarkerName}] (type {pd.respawnType}) isn't a bench; the Knight will wake on Dirtmouth's bench instead");
            RespawnAtHomeBench();
        }

        private void EndLoop()
        {
            Safety.ControlRestore.CancelDiveOnArrival();   // a dive out of the arena's floor comes along
            LS.LoopActive = false;
            LS.LoopsCompleted++;
            ShellLifeblood.BankOnReturn();   // before anything else can touch the Knight's lifeblood
            RespawnAtHomeBench();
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

            // Anything the guardian left that the Knight didn't pick up waits in Dirtmouth,
            // and so does the loop's ability if it was walked past.
            GuardianRewards.OnReturnHome(LS.LoopsCompleted);
            try { GuardianRewards.AbilityFollowsHome(LS.LoopsCompleted, LS.Layout?.AbilityLocation); }
            catch (Exception e) { LogError($"Couldn't bring the ability home: {e.Message}"); }

            // The loop's report: saved with the run and shown once the Knight lands.
            try
            {
                LoopReport report = LoopStats.Report(LS.LoopsCompleted, LS.Layout, seconds);
                LS.LoopReports.Add(report);
                Log($"Loop {report.Loop} report: grade {report.Grade} ({report.Score}); {report.Rooms}/{report.RoomTotal} rooms, " +
                    $"{report.Secrets}/{report.SecretTotal} secrets, {report.Grubs}/{report.GrubTotal} grubs, {report.Geo} Geo collected, " +
                    $"{report.MasksLost} masks lost in {report.Hits} hits, lost: {report.Lost ?? "nobody"}{(report.Lost != null ? (report.Rescued ? " (rescued)" : " (not rescued)") : "")}");
                LoopReportScreen.Show(report);
            }
            catch (Exception e)
            {
                LogError($"Couldn't make the loop report: {e}");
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
                (already > 0 ? $" ({already} more in these rooms, freed in earlier loops)" : "") +
                $"; {PlayerData.instance.GetInt(nameof(PlayerData.grubsCollected))} freed so far this run");
        }
}
}

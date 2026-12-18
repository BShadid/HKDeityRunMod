using System.Collections.Generic;
using BorrowedLight.Generation;

namespace BorrowedLight
{
    /// <summary>Settings shared by every save. Survives a shattered Steel Soul file.</summary>
    public class GlobalSettings
    {
        /// <summary>Borrowed Light runs start as Steel Soul saves (death is permanent). Turn off for testing.</summary>
        public bool SteelSoul = true;

        /// <summary>Log every exit in each room the Knight enters. Useful for checking gate names.</summary>
        public bool LogTransitions = false;
        public bool LogHitches = true;              // 0.9.131: each room's slow frames, counted in the log
        public int HitchMs = 50;                    // ...a frame this long or longer counts (60 fps is ~17 ms)
        // The Blade's feats (0.9.147): each guardian beaten unhit makes nail arts charge faster; a descent cleared unhit gives a training voucher.
        public float BladeOverchargeTime = 0f;        // a trained art's second charge: how long it takes (0.9.160; 0 = BladeOverchargeFactor times the first charge)
        public float BladeOverchargeFactor = 2f;      // the second charge takes this many times as long as the first (0.9.161)
        public float BladeOverchargeMin = 0.35f;      // and at least this long
        public float BladeOverchargeResume = 0.3f;    // a charge broken off with the button held (a bounce) is kept this long in case it comes back (0.9.179)
        public float BladeOverchargeScale = 1.5f;     // the second ring's size over the first (0.9.161, from play)
        public float BladeArtBackdropScale = 1.5f;    // a trained art's backdrop (its teaching picture) at this share of the game's size (0.9.163, from play)
        public float BladeArtBackdropAlpha = 0.85f;   // and at most this opaque
        public float BladeArtBackdropRaise = 0f;      // raised this far above the Knight's middle
        public bool BladeArtBackdropFlip = false;     // true if the pictures turn the wrong way
        public float BladeEviscerateAhead = 13f;      // trained Great Slash (0.9.184; was a circle of 21 all round): foes this far ahead the way the Knight faces, to the foe's nearest part
        public float BladeEviscerateBehind = 1.5f;    // and this far behind (a foe on top of the Knight)
        public float BladeEviscerateHeight = 4.5f;    // and this far up or down
        public bool BladeEviscerateOnScreen = true;   // and only foes on screen
        public bool LoopDoors = true;                 // 0.9.191: descents' paths use doors too (a door may lead to a side exit and back); new runs only
        public bool GravityGuard = true;              // 0.9.185: a Knight left floating (in the air, no gravity, nothing holding them up) gets gravity back
        public float GravityGuardDelay = 0.35f;       // after this long
        public float NailArtStuck = 2.5f;             // 0.9.186: the Knight's nail art machine held in one state this long is moved on (0.6 s just after an Eviscerate)
        public int BladeFlickerFlips = 8;             // 0.9.185: the game's charged ring flicking on and off this many times in half a second with attack held: the charge is reset
        public int BladeEviscerateCuts = 6;           // this many cuts in all, round the foes again if fewer
        public int BladeEviscerateBossCuts = 3;       // a guardian takes up to this many in a row before the next foe (0.9.168)
        public float BladeEviscerateInterval = 0.2f;  // this far apart, in seconds (0.9.167; 0.9.166's 0.07 was too quick; a new name, so the old saved value doesn't carry over)
        public float BladeEviscerateDamage = 1f;      // each worth the nail's damage times this
        public float BladeIaiDamage = 4f;             // trained Dash Slash (0.9.170): the delayed cut, the nail's damage times this, to each foe passed
        public float BladeIaiPathReach = 9f;          // a foe this far along the dash: the backdrop waits for the cut (0.9.182)
        public float BladeIaiThroughGap = 0.3f;       // the Knight lands this far past the cut foe's far side (0.9.175)
        public float BladeWardGrace = 0.15f;          // trained Cyclone Slash (0.9.178): the clash ward stays up this long after the spin
        public float BladeWardPad = 0.3f;             // its reach: the cyclone's hit boxes, widened by this on every side
        public float BladeWardRadius = 2.3f;          // ...or, if they aren't found, this far round the Knight
        public float BladeWardKnock = 1.2f;           // a projectile is knocked away at its own speed (at least 8) times this
        public int BladeWardSoul = 4;                 // soul for each blow turned aside...
        public int BladeWardPaid = 3;                 // ...for the first this many in a spin
        public string BladeWardSound = "";            // the clash's sound by name (empty: one with "tink" in it, else "clash")
        public float BladeIaiStrikeWidth = 4f;        // the strike drawn on the foe at least this wide (or 1.6 times the foe)
        public float BladeIaiStrikeScale = 2f;        // ...then times this (0.9.176)
        public float BladeIaiStrikeRaise = 0f;        // the strike's middle this far above the foe's middle (0.9.176)
        public float BladeIaiStrikeSize = 1f;         // ...and times this (0.9.177; 1 after the playtest: 2 overall is right)
        public float BladeIaiStrikeLift = 0.2f;       // the strike lifted by this share of its own height (0.9.177)
        public float BladeIaiStrikeLinger = 0.1f;     // the strike, held through the flash, fades over this once it's gone (0.9.177)
        public float BladeIaiDelay = 0.45f;           // the beat between the dash ending and the cut
        public bool BladeFinisher = true;             // 0.9.187: a guardian finished by the Passing Cut: the world stops, impact frames, a long beat, a verdict
        public bool BladeFinisherAnyFoe = false;      // testing: any foe the Passing Cut finishes gets it
        public int BladeFinisherFrameCount = 4;       // impact frames: white with black silhouettes, then black with white, alternating (0 = none; 0.9.189: 4, from 3)
        public float BladeFinisherFrameSeconds = 0.14f; // each this long (0.9.189: 0.07 read as a flash; new names, so the old saved values don't carry over)
        public float BladeFinisherStrikeScale = 1.6f; // the cut's strike drawn this much bigger for the finisher (0.9.190)
        public int BladeFinisherLines = 36;           // speed lines rushing in on the guardian in each impact frame (0 = none; 0.9.191: thin triangles meeting on it)
        public float BladeFinisherSplit = 0.35f;      // the guardian's silhouette cut in two along the slash, the halves sliding apart this share of its size over the frames (0 = whole)
        public bool BladeFinisherSlash = true;        // the cut's line across the whole screen through the guardian in the impact frames
        public bool BladeFinisherRed = true;          // the third impact frame red, black silhouettes on it
        public float BladeFinisherPushIn = 0.12f;     // the camera pushes in this share through the hold, and snaps back as the cut lands
        public float BladeFinisherPast = 3f;          // the Knight lands this much farther past the guardian than the usual Passing Cut (0.9.189)
        public float BladeFinisherHold = 1.8f;        // then the frozen scene, in silence, this long before the cut lands
        public string BladeFinisherWords = "...weeb."; // stamped on the Japanese report once a guardian falls to the finisher (other foes: shown after the fight; empty: nothing)
        public float BladeVerdictDelay = 1.4f;         // 0.9.194: seconds the Japanese report shows before the verdict is stamped on it
        public float BladeIaiFlash = 0.85f;           // the white flash's strength (0 = none)
        public string BladeIaiFrame = "";             // the cut's frame of the webbed Knight's animations, "clip:frame" (0.9.171; empty: the widest)
        public string BladeIaiSprite = "";            // the cut's picture by name (empty: found by name, web + slash/cut/strike; else a white line)
        public float BladeDashBackdropAnchor = 245f;  // Dash Slash's picture: its Knight figure's distance from the middle, in the picture's pixels (0.9.164)
        public float BladeDashLead = 1.2f;            // how far the Knight goes once the Dash Slash's cut starts (a first guess; learnt from each dash)
        public float BladeChargePerFeat = 0.07f;   // nail art charge time taken off per guardian beaten unhit this run (7%)...
        public float BladeChargeMax = 0.42f;       // ...up to this much (42%, six of them)
        public int BladeIaiFeats = 6;              // with this many and Nailmaster's Glory worn, arts charge almost at once...
        public float BladeIaiCharge = 0.08f;       // ...in this many seconds
        // Hesitation (0.9.144), the Blade's tithe: each focus in a descent costs this much more soul than the last (up to a full vessel).
        public int HesitationStep = 11;
        // Copper Nail (0.9.197), the Sage's tithe: each swing takes this much longer (0.2: 20% slower), and its slashes are tinted this colour.
        public float CopperNailSlow = 0.2f;
        public string CopperNailColor = "F59A5E";
        public bool CopperNailOverSkins = false;      // (0.9.198) the copper wins over a Custom Knight skin's own slash colours (options page)
        public float ChallengeCallSettle = 1.5f;      // (0.9.203) the challenges' call: seconds the Knight must be free in Dirtmouth first
        public float ChallengeCallHold = 2f;          // how long they look up at the sky, a side
        public string ChallengeCallSound = "";        // the beckon after the gate's sound, a loaded clip's name ("" for none, still to be chosen)
        public float ChallengeCallVolume = 0.9f;
        public string ChallengeOpenSound = "switch_gate_gate";   // (0.9.229) a course opening: the lever gate's sound, kept from Crossroads_03
        public float ChallengeOpenVolume = 0.9f;
        public float ChallengeBeckonDelay = 0.8f;     // seconds after the gate's sound that the beckon plays (within the look's hold)
        public float CopperSkinColouredPart = 0.1f;   // (0.9.201; was CopperSkinColouredShare) slash effects with more than this share of clearly coloured pixels are a skin's own colours, left untinted
        // Charm pickups shine in their rarity's colour (0.9.198); anything else stays white.
        public bool RarityShine = true;
        public string RarityCommonColor = "8CFF8C";   // green
        public string RarityUncommonColor = "7AB8FF"; // blue
        public string RarityRareColor = "D08CFF";     // purple
        // Heavy Carapace (0.9.132), the Shell's tithe: per lifeblood mask on the HUD.
        public float CarapaceRunPerMask = 0.04f;    // running (and air control) this much slower a mask
        public float CarapaceRunMax = 0.24f;        // ...at most
        public float CarapaceJumpPerMask = 0.015f;  // jump take-off speed this much lower a mask
        public float CarapaceJumpMax = 0.06f;       // ...at most (kept small: rooms weren't built for a lower jump)
        public float CarapaceStepLouderPerMask = 0.12f; // a second, in-step footstep layer this loud a mask
        public float CarapaceStepLouderMax = 0.6f;
        // Heavy Carapace's broken bench (0.9.135): sitting with this many lifeblood masks or more breaks the bench (a gag only).
        public int CarapaceBenchMasks = 6;
        public float CarapaceBenchDelay = 0.35f;    // seconds after sitting that it gives way
        public float CarapaceBenchSitDrop = 0.5f;   // how far sitters drop into the wreck where no floor is found (else: onto the floor)
        public float CarapaceBenchSitLower = 0.45f; // the Knight goes this far below their body's box bottom (the sitting pose is drawn above it)
        public string CarapaceBenchHoldClips = "Asleep,Sleep,Wake"; // besides "Sit…", the Knight's clips held on the wreck's floor (0.9.142: waking up)
        public string CarapaceBenchModels = "";     // pictures of benches that can give way ("collection/sprite", comma-separated); empty: Dirtmouth's, as learned (0.9.143)
        public string CarapaceBenchHomeModel = "";  // Dirtmouth's bench's picture, learned on seeing it (kept so a run loaded elsewhere knows it)
        public bool ScoutBenches = true;            // log each room's bench-named objects once, with their paths
        public string BrokenBenchMatch = "broke,break,smash,wreck";   // a bench-named picture with one of these in its name is the broken bench
        public string BrokenBenchScene = "";        // the broken bench's room and path, loaded with the mod (empty: Ruins2_07, broken_bench_02)
        public string BrokenBenchPath = "";

        /// <summary>Main-path rooms per loop, counting the bottom of the well, not the guardian.</summary>
        public int LoopLength = 15;

        /// <summary>
        /// Foes counted in each room (0.9.114, Run.RoomFoes): the most seen, by scene ("scene|infected"
        /// for a Crossroads room once the Crossroads are infected). Learned in play and by the dev scan;
        /// loops never put two rooms counted at 0 in a row.
        /// </summary>
        public Dictionary<string, int> RoomFoes = new Dictionary<string, int>();

        /// <summary>The loop whose guardian leaves a Dreamer's seal (0.9.114): the Crossroads are infected from then on. 0 for never.</summary>
        public int DreamerLoop = 6;

        /// <summary>Run seed for testing. 0 picks a new random seed for each run.</summary>
        public int FixedSeed = 0;
        // 0.9.214: Cornifer's map. Loop generation tries up to this many layouts that work and keeps the one
        // whose map joins up cleanest (1: the first that works, as before).
        public int MapTries = 10;
        // 0.9.217: Cornifer is met every this many descents, from the first (2: descents 1, 3, 5 …).
        public int CorniferEvery = 2;
        // His letters' prices, one after another in a run (the last repeats).
        public int[] LetterPrices = new[] { 60, 120, 200, 300, 450 };
        // Where each gate was seen in play, as a share of its room's width and height ("Scene[gate]" -> x, y);
        // learned in every room entered, so the map's joins get truer over time.
        public Dictionary<string, float[]> GateSpots = new Dictionary<string, float[]>();

        /// <summary>
        /// For testing: a guardian's id (e.g. "Gruz_Mother", see Generation/GuardianPool.cs) to meet at the
        /// end of every new loop, ignoring tiers and repeats, if it can be beaten with what you have. Empty for normal play.
        /// </summary>
        public string ForceGuardian = "";

        /// <summary>The Many, offered at the shrine. Set when a run is finished.</summary>
        public bool ManyUnlocked = false;

        /// <summary>For testing: offer every deity at the shrine, The Many included.</summary>
        public bool UnlockAllDeities = false;

        /// <summary>For testing: act as if the left challenge were cleared (the deity's left favor: a cost floor of 0, or the Blade's parry stacks).</summary>
        public bool TestLeftFavor = false;

        /// <summary>Each loop wears one area's colours, light, particles and music (see Run/LoopStyle). Off: rooms look as they always do. Read at launch.</summary>
        public bool LoopStyles = true;

        /// <summary>
        /// Area titles (Greenpath, Dirtmouth…) show as on a revisit, small at the bottom left, never
        /// the big first-visit card in the middle. The Forgotten Crossroads' title is left alone: it
        /// says "Loop N of 12" (0.9.24).
        /// </summary>
        public bool QuietAreaTitles = true;

        /// <summary>For testing: every loop wears this area's style (e.g. "Greenpath", "City of Tears"); empty for the run's own draw.</summary>
        public string ForceLoopStyle = "";

        /// <summary>For testing: act as if the right challenge were cleared (built so far: the Blade's blood meter).</summary>
        public bool TestRightFavor = false;

        /// <summary>
        /// The Brood's Easter egg: with no summons on in the final fight, the Knight's Shade joins it.
        /// For testing, TestShadeAlly brings it to any guardian fight (any deity, any loop; still only
        /// with no summons on). The summons are these charm numbers (Glowing Womb, Weaversong, Grimmchild).
        /// </summary>
        public bool TestShadeAlly = false;
        public string ShadeAllySummonCharms = "22,39,40";

        /// <summary>The Shade's entrance card, and how long it holds (seconds) before fading.</summary>
        public string ShadeAllyTitleSuper = "Never fight alone";
        public string ShadeAllyTitle = "THE SHADE";
        public string ShadeAllyTitleSub = "joins the fight";
        public float ShadeAllyTitleHold = 3.5f;

        /// <summary>
        /// How the Shade fights: seconds after the first blow before it bursts in; its damage (its slash
        /// is your nail damage times this, its lunge 1.25 times that, its spell your spell's);
        /// top speed (units a second; dashes go 2.2 times as fast); its reach; how far off it lunges
        /// instead of closing in; the pause between attacks; how much faster its animations play;
        /// the spell's chance, wait and speed.
        /// </summary>
        public float ShadeAllyDelay = 0.6f;
        public float ShadeAllyDamageScale = 1f;
        public float ShadeAllySpeed = 18f;
        public float ShadeAllyReach = 3.2f;
        public float ShadeAllyLungeRange = 6f;
        public float ShadeAllyAttackPause = 0.45f;
        public float ShadeAllyAnimSpeed = 1.4f;
        public float ShadeAllySpellChance = 0.4f;
        public float ShadeAllySpellCooldown = 2.5f;
        public float ShadeAllySpellSpeed = 30f;

        /// <summary>
        /// A sound of the game's (its name) played with the entrance's shake, and how loud (0–1). Empty for
        /// none. Soul Master's reveal by default, kept from the preloaded Mage Lord; any other name must
        /// be a sound already loaded in the room.
        /// </summary>
        public string ShadeAllyShakeSound = "mage_lord_onscreen_appear";
        public float ShadeAllyShakeVolume = 1f;

        /// <summary>Which way the Shade's and its spell's pictures face unflipped (flip these if it fights backwards).</summary>
        public bool ShadeAllyFacesLeft = true;
        public bool ShadeAllySpellFacesLeft = false;

        /// <summary>The Blade's left favor: attack speed each parry stack adds (0.03 = 3%), and the most stacks.</summary>
        public float BladeParrySpeed = 0.03f;
        public int BladeParryMaxStacks = 10;

        /// <summary>The Blade's right favor: nail damage a full blood meter adds (+1 per equal step below that).</summary>

        /// <summary>What Jinn pays for each Rancid Egg (450 in the base game).</summary>
        public int JinnEggGeo = 450;

        /// <summary>The Shell's Bursting Blue: reach of each burst, in units, and its damage in nail damages.</summary>
        public float ShellBurstRadius = 5f;
        public float ShellBurstNailMultiple = 2f;

        /// <summary>
        /// The Shell's lifeseed grenade (left favor, 0.9.38): seconds from the throw to the burst; its
        /// burst's reach and damage (times the nail's, as Bloodburst's); the throw's speed out and up,
        /// and how fast it falls.
        /// </summary>
        public float ShellGrenadeFuse = 1.2f;
        public float ShellGrenadeRadius = 5f;
        public float ShellGrenadeNailMultiple = 2f;
        public float ShellGrenadeThrowX = 13f;
        public float ShellGrenadeThrowY = 10f;
        public float ShellGrenadeGravity = 40f;

        /// <summary>
        /// The lifeseed grenade's look and sound (0.9.40): where it's held, from the Knight's middle
        /// (forward, up), and its size there; how many blue spatters and globs its burst flings; the
        /// burst's sound, by name (the cocoon's breaking sound if it isn't loaded).
        /// </summary>
        public float ShellGrenadeHandX = 0.4f;
        public float ShellGrenadeHandY = -0.35f;
        public float ShellGrenadeHeldScale = 0.3f;
        public float ShellGrenadeSplatScale = 1.5f;   // the lifeblood splash's size at the burst (0.9.41)
        public float ShellShieldHumVolume = 0.8f;   // Bulwark's hum (the Dreamshield's dreamshield_loop) while the shield is held out (0.9.56)
        public float ShellHiveWait = 40f;   // longest a put-back lifeseed waits for Hiveblood's Joni mask to grow back (0.9.43)
        public int ShellGrenadeSpatter = 12;
        public int ShellGrenadeGlobs = 4;
        public string ShellGrenadeSound = "explosion_4_wet";
        public float ShellGrenadeVolume = 1f;   // the burst's sound, through the game's sound volume (0.9.63)

        /// <summary>For finding the lifeblood mask's own breaking effect: logs what appears the first time one breaks.</summary>
        public bool ScoutLifebloodHit = false;

        /// <summary>The Shell's riot shield: seconds it takes to reform after a blow, seconds foes are stunned, reach of the stun, and how far foes are bashed back (units).</summary>
        /// <summary>
        /// The Sage's lightning nail arts: soul each costs; Cyclone Slash's circle (radius, damage);
        /// Great Slash's cone and Dash Slash's (reach in units, half-angle in degrees, damage); and
        /// and the look: the Baldur Shell's and Charged Lumafly's clips used (see SageLightningArts).
        /// </summary>
        public int SageArtSoul = 33;
        public float SageArtGreatRange = 6f;
        public float SageArtGreatAngle = 35f;
        public float SageArtDashRange = 9f;
        public float SageArtDashAngle = 15f;
        // Stormblade's reworked arts (0.9.204). Great Slash: chain lightning; Dash Slash: one stunning bolt.
        public int SageChainDamage = 20;              // each foe the chain strikes
        public int SageChainHits = 6;                 // at most this many foes, each once
        public float SageChainHop = 5f;               // how far the bolt jumps from one foe to the next
        public int SageChainSoul = 6;                 // soul back for each foe struck
        public float SageChainDelay = 0.07f;          // seconds between jumps
        public int SageDashBurstDamage = 30;          // (0.9.207: was 45)
        public float SageDashShamanBoost = 0.5f;      // (0.9.207) Shaman Stone adds this share to Dash Slash's bolt (the other arts: SageArtShamanBoost)
        public float SageDashStun = 1.2f;             // seconds a foe is held where it stands
        public float SageDashStunLarge = 0.8f;        // (0.9.208; was SageDashStunBig 0.4) ...a guardian or big foe (SageStunBigHp health or more)
        public int SageStunBigHp = 300;
        // Static (0.9.204), a Stormblade gimmick: turns at a run, close together, build it; the next foe the nail hits gets a jolt.
        public int SageStaticRubs = 10;      // (0.9.206: was 6)
        public float SageStaticWindow = 0.4f;   // (0.9.206: was 0.6)
        public float SageStaticHold = 10f;
        public int SageStaticDamage = 8;
        // 0.9.210: Cyclone Slash's magnet: foes within the radius are pulled in, then one discharge strikes all in reach.
        public float SageMagnetRadius = 6f;
        public float SageMagnetPullTime = 0.35f;
        public float SageMagnetClose = 1.2f;
        public int SageMagnetDamage = 15;
        // 0.9.210: Storm Cloak (Dream Nail + Down): soul to put on, blows turned back, how long it lasts unspent, cooldown once gone.
        public int SageCloakSoul = 99;
        public int SageCloakCharges = 3;
        public float SageCloakDuration = 20f;
        public float SageCloakCooldown = 45f;
        public int SageCloakDamage = 15;
        public float SageCloakPush = 3f;
        public float SageCloakStun = 0.6f;
        public float WandererFlukeShare = 0.25f;      // (0.9.204) the Fluke Hermit's offering: this share of the Knight's Geo, for a charm a tier up
        public float SageCastSpeed = 0.3f;            // (0.9.203) Quickened, the Sage's left favor: spells cast this much faster
        public float SageArtShamanBoost = 0.33f;      // (0.9.197) the lightning is a spell: Shaman Stone adds this share to its damage
        public string SageArtBoltClip = "Crack";      // the Baldur Shell's clip each bolt is drawn with
        public string SageArtHitClip = "Zap";         // the Charged Lumafly's clip where a bolt strikes ("… End" follows)
        public float StormCloakHudBackScale = 1.35f;   // (0.9.230) the lightning behind the Storm Cloak icon, times the icon's size
        public float StormCloakHudFrontScale = 1.2f;   // the flickering lightning over it while the cloak is worn
        public int StormCloakHudBackFrame = 2;         // which frame of the zap clip stands still behind the icon
        public float SageArtBoltThickness = 1f;       // the stretched crack's height, times its own
        public float SageArtZapScale = 1f;
        public bool SageArtDrawnBolts = false;        // also draw the mod's own jagged line under each bolt
        /// <summary>
        /// Log the game's own lightning (lumaflies, Uumuu, the Baldur Shell) wherever it's met, in any
        /// save. Off from 0.9.23: it found what the lightning arts use, and it looks every 1.5 seconds.
        /// </summary>
        public bool ScoutLightning = false;

        /// <summary>The Brood's Mitosis: names (parts of) of the companions that come in twos.</summary>
        public string BroodMitosisNames = "Knight Hatchling, Weaverling, Grimmchild";

        /// <summary>The Excess's right favor: extra damage for each notch over the limit (0.10 = +10%).</summary>
        public float ExcessDamagePerNotch = 0.10f;
        public bool ExcessCharmTokens = true;         // (0.9.231) the Excess's Pale Ore guardians (loops 3, 7, 11) give a Charm Token instead
        public float CopyQuickFocusFactor = 0.66f;    // a doubled Quick Focus: the focus drain's time, times this again
        public float CopyShamanExtra = 1.33f;         // a doubled Shaman Stone: spell damage, times this again
        public float CopyHeavyBlowExtra = 1.5f;       // a doubled Heavy Blow: the nail's knockback, times this again
        /// <summary>The most that favor can add (1 = +100%); 0 for no limit.</summary>
        public float ExcessDamageMax = 0f;

        /// <summary>The Excess's second overcharm: what the charm screen's OVERCHARMED label says instead, and its colour (0.9.28).</summary>
        public string ExcessDoubleName = "UNBEARABLE";
        public string ExcessDoubleColor = "#FF2A55";

        /// <summary>The Easter egg (0.9.30): overcharmed twice, reaching this many notches filled, the label says this for a few seconds.</summary>
        public int ExcessElevenAt = 11;
        public string ExcessElevenText = "\"This one goes to eleven!\"";
        /// <summary>Seconds the quote takes to roll out, left to right, and seconds it then holds (0.9.32).</summary>
        public float ExcessElevenReveal = 2f;
        public float ExcessElevenHold = 3f;

        /// <summary>Log the charm screen's objects and state machines once a session, at the first bench (0.9.26). Off from 0.9.27: it found what the second overcharm needed.</summary>
        public bool ScoutCharmScreen = false;

        /// <summary>Log the HUD's "Low Health FX" machine once a session (0.9.29). Off from 0.9.31: it found the streak (OC Backboard).</summary>
        public bool ScoutHudOvercharm = false;

        public float ShellShieldRecharge = 8f;
        public float ShellShieldStun = 1.5f;
        public float ShellShieldReach = 2.5f;
        public float ShellShieldPush = 1.5f;

        /// <summary>Where the riot shield's icon sits on screen: from the top-left, in 1920x1080 units (the Blade's HUD spot; the two never show together).</summary>
        public float ShellShieldHudLeft = 95f;
        public float ShellShieldHudTop = -255f;

        /// <summary>The most lifeblood the Shell's Bloodbank holds; 0 for no limit.</summary>
        public int ShellBankMax = 0;

        /// <summary>Loop 1 always passes Fungus1_02, with a cloak-locked branch behind the exit Hornet runs through.</summary>
        public bool HornetLeadsTheWay = true;

        /// <summary>
        /// Loop 1 opens with the Ancestral Mound (Vengeful Spirit) off the well's room's right exit,
        /// and its way on past the Elder Baldur in Crossroads_11_alt, off the left exit.
        /// </summary>
        public bool SpellFirst = true;

        /// <summary>Charm exchanges: the market's machine (2 in, 1 out) and Divine (1 in, 1 out).</summary>
        public int ExchangeMachineFee = 100;
        public int ExchangeDivineFee = 200;
        /// <summary>The notch cost a trade aims for: the base cost of what went in, times this.</summary>
        public float ExchangeMachineValue = 0.75f;
        public float ExchangeDivineValue = 1f;
        /// <summary>How much likelier the deity's own charms are to come out.</summary>
        public float ExchangeClassBias = 1.5f;
        /// <summary>How far in from the plaza's way in the machine stands, and from Divine her exchange, in units.</summary>
        public float ExchangeMachineSteps = 6f;
        public float ExchangeDivineSteps = 4f;

        /// <summary>Which defaults this file has been brought up to (see BorrowedLightMod.OnLoadGlobal).</summary>
        public int SettingsVersion = 0;

        /// <summary>The Blade's right favor: blood per nail hit on a bleeding enemy at full soul, and drain per second (meter of 100).</summary>
        // Deep Cut's wounds (0.9.158; new names, so saved values of the old 15 a hit, 4 a second, +9 don't carry over)
        public float BladeWoundMaxShare = 0.6f;       // the most the wounds add: this share of the nail's damage
        public float BladeWoundPerHit = 12f;          // a hit worth the nail's damage fills a foe's wound by this (of 100)
        public float BladeWoundDrain = 4f;            // a shallow wound closes this much a second
        public float BladeWoundDrainDeep = 16f;       // and this much more a second when full (20 in all; 0.9.159, tuned in play)
        public float FeatHudLeft = 380f;              // the Untouched and Hesitation trackers (0.9.151): left edge, 1920x1080...
        public float HesitationHudLeft = 180f;        // Hesitation's red "+x% focus cost" (0.9.165): left edge, 1920x1080, by the soul vessel's lower corner
        public float HesitationHudTop = -226f;        // and top (negative: down from the top of the screen)
        public int HesitationHudFont = 24;
        public float FeatHudTop = -262f;              // ...and top, right of the Blade's nail (Hesitation's; Untouched's is under the nail from 0.9.152)
        public float UntouchedHudBelow = 100f;        // Untouched's tracker: this far under the top of the Blade's HUD (under its nail and damage)
        public string BladeWoundSound = "";           // Deep Cut: the deeper hits' sound, pitched down (0.9.157; empty = enemy_damage)
        public float BladeWoundSoundVolume = 1f;      // its volume (0 = silent)
        public float BladeWoundPulse = 1f;            // Deep Cut's claw: how strongly it throbs (0.9.156; 0 = steady)
        public float BladeWoundMarkHeight = 0.9f;      // Deep Cut's claw mark: how tall the mark itself is drawn (0.9.154; at its least, up to 1.3x deep)
        public float BladeWoundHeight = 8f;            // Deep Cut's claw mark: how tall its picture's rectangle is drawn (0.9.153; mostly empty around the mark)
        public string BladeWoundSprite = "";          // ...a game picture to draw the scratches with (empty: plain strokes)
        public bool ScoutWoundSprites = true;         // ...log the loaded pictures named like scratches, once a session

        /// <summary>Where the Blade's counters sit: the parry count's top-left corner, in a 1920x1080 screen from its top-left (y is negative going down). The blood glass is below it.</summary>
        public float BladeHudLeft = 95f;
        public float BladeHudTop = -255f;

        /// <summary>For testing: Dirtmouth's challenge exits open without their abilities.</summary>
        public bool ChallengesIgnoreAbilities = false;

        /// <summary>
        /// Dev mode (Options > Mods > Borrowed Light): the challenge courses open any time between descents,
        /// as often as you like, cleared or not, with or without their abilities; a cleared course's
        /// token comes back for the next try.
        /// </summary>
        public bool DevMode = false;

        /// <summary>For testing: treat everyone as rescued, so all their figures stand in Dirtmouth.</summary>
        public bool TestRescueAll = false;

        // The finale (0.9.65): after this many loops, the next drop down the well is the Pure Vessel's
        // dream instead of a loop. TestFinale sends the next drop there whatever the loop count.
        public int FinaleAfterLoop = 12;
        public bool TestFinale = false;
        public bool TestEndless = false;      // in a won save, every loop ends in a Godhome dream (0.9.73)

        // Tithes (0.9.80): harder runs, by choice (Run/Tithes.cs).
        public HashSet<string> FoundTithes = new HashSet<string>();   // found for good: on the menu for every run
        public HashSet<string> ChosenTithes = new HashSet<string>();  // switched on last time, kept for the next run's menu
        public bool ScoutSwarm = true;        // log the hatchlings', Grimmchild's and weaverlings' machines once, for Devouring Swarm (0.9.101)
        public bool Devout;                   // the blessing menu's Devout switch: each blessing brings its own tithe, if found (pass 3)
        // Devouring Swarm (0.9.103)
        public float SwarmStarveTime = 45f;   // seconds a child goes unfed in a descent before it starves
        public float SwarmBiteRest = 4f;      // a hatchling out of the fight after a bite (the Womb's own time to make one)
        public float SwarmBiteVolume = 0.35f; // Divine's eating, quietly
        public float SwarmHuntReach = 7f;      // Devouring Swarm: a hatchling goes for a foe its own aim passed over within this (0.9.111)
        public float SwarmHuntSpeed = 15f;     // ...flying at it this fast
        public float SwarmQueueLeft = 95f;     // Devouring Swarm's starved queue: left edge, 1920x1080 (0.9.104)
        public float SwarmQueueTop = -400f;    // ...and its top, under the deity's HUD icon
        public float SwarmReviveTime = 0.9f;  // waking one starved child, at Focus's pace (Quick and Deep Focus change it)
        public float TabletChance = 0.5f;     // chance a loop (from loop 2 to the last) holds a tablet, if one is left to find
        public bool UnlockAllTithes = false;  // testing: every built tithe counts as found
        public bool TestTablets = false;      // testing: a tablet every loop, found ones included
        public int TitheFeeStep = 30;         // Tithe's fee: this much Geo times the loop's number (0.9.90)
        public float HuntPar = 240f;          // The Hunt: seconds into a descent before the Shade comes
        public float HuntArriveDelay = 1.5f;  // seconds after the Knight enters a room before it follows
        public float HuntTrialDelay = 4f;     // its trial taken up mid-descent: the Shade comes this long after (0.9.191)
        public float HuntArriveBeyond = 3f;   // how far back out past the Knight's way in it appears (0.9.93)
        public float HuntStartSpeed = 2.25f;  // its speed as the hunt begins (the Knight runs at about 8.3; 4.5 in 0.9.90)
        public float HuntQuicken = 0.01f;     // speed gained each second of the hunt (0.03 in 0.9.90)
        public float HuntSoundVolume = 0.8f;  // its thunder as it first comes in a descent
        public float HuntSoundLater = 0.5f;   // and as it comes into each room after, times that (0.9.91)
        public float HuntSongNear = 4f;       // its song is full this near the Knight (0.9.94)
        public float HuntSongFar = 28f;       // and silent this far away
        public float HuntSongVolume = 0.8f;   // its song, if one is found among the loaded clips, times the menu's music volume (0.9.93)
        public float HuntFlyVolume = 0.7f;    // its hollow_shade_fly loop as it comes at the Knight (0.9.92)
        public bool FreeWomb = true;          // Glowing Womb's hatchlings cost no soul (0.9.95)
        public int BladeTotemSoulPerMask = 33;   // the Blade: a soul totem's soul mends a mask per this much, none given (0.9.222)
        public float LetterDropApart = 2.5f;   // Cornifer's letter put down this far past the Knight, away from him (0.9.222)
        public float StuckWatchSeconds = 8f;  // the Knight held this long with nothing to show: what holds them is logged (0.9.220)
        public bool PlazaSign = true;         // a sign right of the well toward the plaza (0.9.95)
        public string PlazaSignObject = "";   // which of Dirtmouth's signs to copy (empty: the first found; they're logged)
        public float PlazaSignFromWell = 5f;
        public bool PlazaSignPointsRight = false;  // the copied sign's picture points right at a positive scale (it points left: 0.9.95's showed so)
        public string PlazaSignTint = "0.62 0.78 1";   // multiplied over its colours: off the Troupe's red, toward the town's blue (0.9.96)
        public int MissedAbilityPrice = 75;   // a walked-past ability waiting in Dirtmouth costs this (0.9.92)
        public int MissedAbilityPerLoop = 25; // plus this times the loop it was missed in
        public float HuntTopSpeed = 9.5f;     // and no faster
        public float HuntReach = 0.9f;        // how near is a touch
        public int FinaleBossLevel = 0;   // Godhome's: 0 Attuned, 1 Ascended, 2 Radiant
        public float GodhomeLinger = 8f;     // seconds a Godhome fight's end lingers before the white comes (0.9.74)
        public float GodhomeWhiteFade = 2.5f;   // seconds the arena takes to fade to white before the Knight wakes (0.9.74)
        public float GodhomeWhiteHold = 1f;
        public float LossBlackDelay = 2.5f;  // seconds after a lost Godhome fight's death before the screen goes black (0.9.76)  // seconds the white stays at home before it fades (0.9.74)
        public float WonSaveCardDelay = 1.5f;   // seconds after the Knight gets up from the bench, loading a won save, before its card (0.9.72)
        public float FinaleTitleExtraHold = 1f;
        public int EndlessBossLevel = 0;      // the dreams past the last loop: 0 Attuned, 1 Ascended, 2 Radiant (0.9.73)   // extra seconds the Pure Vessel's own title stays up (0.9.70)

        /// <summary>Every finished run, newest last (kept here: a Steel Soul save doesn't outlive its run).</summary>
        public List<RunRecord> RunHistory = new List<RunRecord>();

        /// <summary>
        /// For finding a sound by ear (in any save): in these rooms, list every sound their objects can
        /// play, then log each sound as it starts for ScoutSoundsFor seconds. Soul Master's rooms, for
        /// the Shade's entrance. Empty for none.
        /// </summary>
        public string ScoutSoundsIn = "";
        public float ScoutSoundsFor = 90f;

        /// <summary>For finding NPCs: log the path of NPC-like objects in every room entered, in any save.</summary>
        public bool LogSceneObjects = false;

        // Wanderers met in the wild (0.9.44): Quirrel, Emilitia, Zote, Cloth and Tiso give a gift once per spot per run.
        public bool WandererGifts = true;
        public int WandererQuirrelCharms = 2;      // Quirrel's finds: this many charms, take one
        public int WandererZoteGeo = 40;           // Zote's pouch: this, plus the next per loop
        public int WandererZoteGeoPerLoop = 10;
        public int WandererEmilitiaGeo = 200;      // Emilitia's "go away" money: this, plus the next per loop
        public int WandererEmilitiaGeoPerLoop = 60;

        /// <summary>For testing: the NPC lost in each loop (Hub/NpcRoster.cs id, e.g. "Sheo"), instead of the run's order. Empty for normal.</summary>
        public string ForceRescue = "";

        /// <summary>
        /// During a loop, scene changes that don't go through a door (lifts) and would leave the loop
        /// send the Knight back into the room instead. Turn off to teleport freely with DebugMod or Benchwarp.
        /// </summary>
        public bool BlockOffPathTransitions = true;
    }

    /// <summary>Where a loop's lost NPC waits: a main-path room, standing a little inside the door you come in by.</summary>
    public sealed class RescueSpot
    {
        public string Id;
        public string Scene;
        public string Gate;
    }

    /// <summary>Settings stored in the save file: the state of the current run.</summary>
    /// <summary>One descent's swap for Uncontrolled (0.9.233): actions A and B (Run.Uncontrolled.Pool) trade buttons.</summary>
    public class UncontrolledSwap
    {
        public int Loop;
        public int A;
        public int B;
    }

    public class LocalSettings
    {
        /// <summary>This save was started with the Borrowed Light button. The mod acts in no other save.</summary>
        public bool IsBorrowedLight = false;

        /// <summary>True between dropping down the well and arriving back in Dirtmouth.</summary>
        public bool LoopActive = false;

        /// <summary>Number of loops finished this run.</summary>
        public int LoopsCompleted = 0;

        /// <summary>The run's seed. Each loop's rooms come from it and the loop number.</summary>
        public int RunSeed = 0;
        public bool DoorExits;
        public int JapaneseReportLoop;   // 0.9.192: the descent whose guardian fell to the finisher: its report and voucher prompt are in Japanese   // 0.9.191: this run's descents use doors too (set as the run begins, from LoopDoors)

        /// <summary>The current loop's rooms, so a reload mid-loop keeps the same chain: main path and branches.</summary>
        public List<ChainLink> Links = new List<ChainLink>();

        /// <summary>The current loop's full layout: where its ability and branch rewards are.</summary>
        public LoopLayout Layout;

        /// <summary>
        /// Pickup spots each loop has used for its ability and rewards. A spot is never reused by a
        /// later loop, and a replayed loop doesn't place its items twice.
        /// </summary>
        public Dictionary<int, List<string>> LocationsByLoop = new Dictionary<int, List<string>>();

        /// <summary>
        /// Pickup spots no later loop may use (0.8.7): where a loop's ability lay, and where a charm
        /// shrine or hidden cache was opened. A shrine or cache left unopened leaves its spot free.
        /// </summary>
        public HashSet<string> SpentSpots = new HashSet<string>();

        /// <summary>The last loop whose spots have been sorted into spent or free.</summary>
        public int SpotsSettledThrough = 0;

        /// <summary>Charm trades made at the machine or with Divine; seeds the next trade's draw.</summary>
        public int ExchangesMade = 0;

        /// <summary>Side branches announced as found, "loop:branch index", so each is announced once.</summary>
        public HashSet<string> SecretsFound = new HashSet<string>();

        /// <summary>NPCs rescued this run (Hub/NpcRoster.cs ids). They live in Dirtmouth from then on.</summary>
        public HashSet<string> Rescued = new HashSet<string>();

        /// <summary>The order NPCs are lost in, one per loop, shuffled from the run's seed when the first loop starts.</summary>
        public List<string> RescueOrder = new List<string>();

        /// <summary>Each loop's lost NPC and the room they're in.</summary>
        public Dictionary<int, RescueSpot> RescueByLoop = new Dictionary<int, RescueSpot>();

        /// <summary>The run's deity (Blessings/DeityTable.cs), chosen on the blessing menu. "Alone" for Go Alone.</summary>
        public string Deity;

        /// <summary>The run's tithes, chosen on the menu (0.9.80). Fixed for the run.</summary>
        public HashSet<string> Tithes = new HashSet<string>();

        /// <summary>A tablet taken up: its tithe is on for the rest of loop TrialLoop, and found if that loop is cleared (0.9.80).</summary>
        public string TrialTithe;
        public int TrialLoop;

        /// <summary>The tithe whose tablet each loop holds (0.9.80), for the log and the Blessing page.</summary>
        public Dictionary<int, string> TabletByLoop = new Dictionary<int, string>();

        /// <summary>Brittle (0.9.81): the charm cracked in loop CrackedLoop (0: none), and whether it was worn.</summary>
        public int CrackedCharm;
        public int CrackedLoop;
        public bool CrackedWasWorn;
        /// <summary>The build as it was when the charm cracked (0.9.83): the charms worn, in order, and whether overcharmed.</summary>
        public List<int> CrackedBuild = new List<int>();
        public bool CrackedOvercharmed;

        /// <summary>Uncontrolled (0.9.233): each descent's swap of two actions' buttons, in order. A replayed descent keeps its own.</summary>
        public List<UncontrolledSwap> UncontrolledSwaps = new List<UncontrolledSwap>();

        public HashSet<string> ChallengesCalled = new HashSet<string>();   // (0.9.203) sides whose opening the Knight has been called to ("Left", "Right")

        /// <summary>The left challenge is cleared: the deity's left favor (most: the strength's cost floor drops to 0; the Sage's quickens spells).</summary>
        public bool LeftFavor = false;

        /// <summary>The right challenge is cleared: the deity's signature effect (built so far: the Blade's and the Shell's).</summary>
        public bool RightFavor = false;

        /// <summary>The Shell's Bloodbank: wild lifeblood rested with at any bench (or brought home), topped up at every bench.</summary>
        public int ShellBankedBlue = 0;

        /// <summary>The challenge course being run ("Left" or "Right"), or null. Saved, so a reload mid-course is seen.</summary>
        public string ChallengeSide;

        /// <summary>A save made now would be a clean one: the Knight stands on one of the course's safe spots.</summary>
        public bool ChallengeQuitClean = false;

        /// <summary>The loop count when the left course was last tried (one attempt between descents).</summary>
        public int LeftAttemptLoop = -1;

        public Dictionary<string, int> ChallengeAttempts = new Dictionary<string, int>();
        public Dictionary<string, int> ChallengeClears = new Dictionary<string, int>();

        /// <summary>Times the game was closed mid-course off a safe spot. Elderbug notices.</summary>
        public int Nightmares = 0;

        // The finale (0.9.65).
        public string FinaleOutcome;      // null until it's settled: "won" or "lost"
        public string FinaleHow;          // how it was settled, for the log and the summary
        public int FinaleSeconds = -1;    // how long the fight took
        public bool RunRecorded;          // the run is in GS.RunHistory
        public bool RunOver;              // lost: loading the save shows the summary and goes back to the menu
        public bool SummarySeen;          // won, and its summary was seen: the save goes on past the last loop (0.9.70)

        /// <summary>Base-game notch cost of each charm, recorded when the deity is chosen.</summary>
        public Dictionary<int, int> BaseCharmCosts = new Dictionary<int, int>();

        /// <summary>Each loop's guardian and route, fixed when the loop is first generated, so a replay meets the same one.</summary>
        public Dictionary<int, GuardianPick> GuardianByLoop = new Dictionary<int, GuardianPick>();
        // 0.9.214: the try each loop's layout came from (for its abilities, "signature|try"), so the loop comes out the same
        // when it's laid out again (replayed, or after Cornifer's letter), whatever the map has learned since.
        public Dictionary<int, string> LayoutTryByLoop = new Dictionary<int, string>();

        /// <summary>True once the current loop's guardian has fallen.</summary>
        public bool GuardianDefeated = false;

        /// <summary>Caches whose options can be taken more than once (the Excess's charm offers), by cache id (0.9.23).</summary>
        public Dictionary<string, int> CachePicks = new Dictionary<string, int>();

        /// <summary>Each loop's guardian offer (charm item names), drawn when the loop's items are placed.</summary>
        public Dictionary<int, List<string>> GuardianOfferByLoop = new Dictionary<int, List<string>>();

        /// <summary>Wanderers' gifts given this run, "Id@Scene" (0.9.44): each spot gives once.</summary>
        public HashSet<string> WandererGifts = new HashSet<string>();

        /// <summary>Loops whose guardian reward has been put in the world. It's never given twice.</summary>
        public HashSet<int> GuardianRewardSpawned = new HashSet<int>();
        /// <summary>Placements of abilities walked past in a loop, waiting beside Dirtmouth's bench until taken (0.9.61).</summary>
        public List<string> WaitingAbilities = new List<string>();
        /// <summary>What each waiting ability costs, by placement (0.9.92: walked past, it's bought back).</summary>
        public Dictionary<string, int> WaitingPrices = new Dictionary<string, int>();
        /// <summary>Guardian rewards not taken in the arena, waiting right of Dirtmouth's well until taken (0.9.62).</summary>
        public List<string> WaitingGuardianRewards = new List<string>();

        /// <summary>Grimmchild levels earned from even-loop guardians, applied whenever the Knight has Grimmchild.</summary>
        public int GrimmchildGrowth = 0;
        public bool TroupeMasterBeaten = false;   // Troupe Master Grimm fell (0.9.120; the game's killedGrimm is set as his fight begins)
        public string DreamerTaken = null;    // the Dreamer whose seal the Knight broke (0.9.114): the Crossroads are infected
        public int SwarmStarved = 0;          // Devouring Swarm: hatchlings starved and not yet woken (0.9.103)
        public int SwarmGrimmLost = 0;        // Devouring Swarm: Grimmchild's levels lost to starving
        public int SwarmWeaverStarved = 0;    // Devouring Swarm: weaverlings starved and not yet woken (0.9.106)
        public int SwarmTwinStarved = 0;      // Devouring Swarm: Mitosis twin hatchlings starved and not yet woken (0.9.110)
        public int SwarmWeaverTwinStarved = 0; // ...and Mitosis twin weaverlings (0.9.110)
        public bool SwarmGrimmStarved = false;      // Devouring Swarm: the Grimmchild by the Knight starved, not yet woken (0.9.111)
        public bool SwarmGrimmTwinStarved = false;  // ...and its Mitosis twin (0.9.111); SwarmGrimmLost is how many
        public int BladeUnhitGuardians = 0;         // the Blade's feats (0.9.147): guardians beaten without a blow taken in their arena, this run
        // 0.9.231: the Excess's Charm Tokens, and the charms copied with them (Blessings/CharmCopies.cs), by the original's number.
        public int CharmTokens = 0;                 // held, not yet spent at the exchange machine
        public int CharmTokensEarned = 0;
        public HashSet<int> CharmCopies = new HashSet<int>();
        public HashSet<int> CharmCopiesWorn = new HashSet<int>();
        public HashSet<int> CharmCopiesNew = new HashSet<int>();
        public int BladeVouchers = 0;               // ...training vouchers held (one per descent cleared without a blow), for a Nailmaster's dojo
        public HashSet<string> BladeArtsTrained = new HashSet<string>();   // ...arts a voucher has been spent on: Cyclone, Great, Dash
        public int BladeArenaHits = -1;             // ...the loop's blows when the Knight entered the guardian's arena (-1: not in one)
        public int HesitationFocuses = 0;           // Hesitation (0.9.144): focuses healed this descent...
        public int HesitationLoop = 0;              // ...in this loop (another loop's count reads 0)
        public int SwarmGrimmDown = 0;              // Devouring Swarm (0.9.128): levels the Grimmchild by the Knight has lost to hunger
        public int SwarmGrimmTwinDown = 0;          // ...and its Mitosis twin
        public bool SwarmGrimmAsleep = false;       // ...starved at its last level that can hunt: curled up and gone until woken
        public bool SwarmGrimmTwinAsleep = false;
        public int SwarmGrimmBest = 0;        // Devouring Swarm: Grimmchild's level before its first starving (0.9.104)

        /// <summary>Enemies that have already dropped Geo this loop (see Economy/EnemyGeo.cs).</summary>
        public HashSet<string> PaidEnemies = new HashSet<string>();

        // Playtest measurements for the current loop.
        public int LoopStartGeo = 0;
        public int LoopRoomsEntered = 0;

        // The loop report's measurements (Run/LoopStats.cs), reset when a loop starts.
        public int LoopGeoCollected = 0;
        public int LoopHits = 0;
        public int HurtAbandonedLoop = 0;   // 0.9.222: a descent quit out of with a mask lost in it; its replay can't be Flawless
        public int LoopMasksLost = 0;
        public int LoopStartGrubs = 0;

        /// <summary>Grubs freed so far, by room.</summary>
        public Dictionary<string, int> GrubsFreedByScene = new Dictionary<string, int>();

        /// <summary>Grubs still in their jars in this loop's rooms when it began (-1: not counted).</summary>
        public int LoopGrubsWaiting = -1;
        public HashSet<string> LoopRoomsSeen = new HashSet<string>();

        /// <summary>The City of Tears plaza (Hub/Market.cs) has been cleared of enemies: rescued vendors trade there.</summary>
        public bool MarketOpen = false;

        /// <summary>What Iselda last read from Cornifer's letter, for when she's asked again.</summary>
        public string LastLetterNews;

        /// <summary>The plaza's enemies killed so far, by name: they stay dead until it's clear.</summary>
        public List<string> PlazaFallen = new List<string>();

        /// <summary>The "plaza falls quiet" message has been shown and dismissed.</summary>
        public bool PlazaQuietSaid;

        /// <summary>Cornifer's letters bought and not yet read to you by Iselda (Hub/Letters.cs).</summary>
        public int UnreadLetters = 0;
        /// <summary>Letters bought in the loop under way, by placement (0.9.193: an abandoned loop takes them back).</summary>
        public List<string> LettersThisLoop = new List<string>();

        /// <summary>The loop Iselda last read Cornifer's news for, and what it said (for the Blessing page).</summary>
        public int TranslatedForLoop = 0;
        public string LettersNews;

        /// <summary>0.9.217: letters Iselda has read this run: the map's level (Hub/CorniferMap.cs), kept for every descent.</summary>
        public int MapTier = 0;
        public bool MapHintShown;   // 0.9.222: the Quick Map reminder shown, on the first descent with Cornifer's map
        /// <summary>Where Cornifer is met in a descent, by loop (every other descent).</summary>
        public Dictionary<int, RescueSpot> CorniferByLoop = new Dictionary<int, RescueSpot>();

        /// <summary>
        /// The next loop, generated early so a letter's news matches it. Used when the loop starts if
        /// the Knight's abilities haven't changed since (else the loop is generated again).
        /// </summary>
        public LoopLayout PendingLayout;
        public int PendingLoop = 0;
        public string PendingAbilities;
        /// <summary>
        /// 0.9.229: an abandoned loop's layout, kept for its replay. Drawn again, a replay could lay
        /// its shrine (or a cache) elsewhere, while the items stay where the first try put them: the
        /// new spot then gave its own vanilla pickup (a journal entry, a seal).
        /// </summary>
        public LoopLayout AbandonedLayout;
        public int AbandonedLoop = 0;

        /// <summary>Every cleared loop's report, in order, for the Blessing page and a run summary later.</summary>
        public List<LoopReport> LoopReports = new List<LoopReport>();
    }

    /// <summary>One cleared loop, as shown on the screen back in Dirtmouth.</summary>
    /// <summary>A finished run, for the record of past runs (0.9.65).</summary>
    public sealed class RunRecord
    {
        public string When;        // local date and time it ended, yyyy-MM-dd HH:mm
        public string Deity;       // the blessing's id
        public string Tithes;      // the run's tithes, by name (0.9.80; null: none)
        public int TitheWeight;    // their total weight
        public bool Won;
        public int Loops;          // loops cleared
        public int Seconds = -1;   // the run's time, as far as it was measured (-1: unknown)
        public string Grades;      // each loop's grade, in order ("B A S …")
        public string FellIn;      // where a lost run ended
        public int Rescued;        // folk sent home
        public int Seed;
    }

    public sealed class LoopReport
    {
        public int Loop;
        public int Seconds = -1;          // -1: not measured (the game was reloaded during the loop)
        public int Geo;
        public int Secrets, SecretTotal;
        public int Grubs, GrubTotal;
        public int Rooms, RoomTotal;
        public int Hits, MasksLost;
        public string Lost;               // who was lost this loop, if anyone
        public List<string> Missed = new List<string>();   // abilities walked past (0.9.61), by name
        public string TitheFound;         // a tithe whose trial was passed this loop (0.9.80), by name
        public string Feat;               // the Blade's feat this loop, as the report says it (0.9.145; a voucher from 0.9.147)
        public int TithePaid;             // Tithe's fee taken at the loop's end (0.9.90; 0: none, -1: couldn't pay)
        public bool Rescued;
        public int Score;
        public string Grade;
    }
}

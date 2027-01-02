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
        public float ShadeStrokeAhead = 13f;      // the Shade Stroke, the trained Great Slash (0.9.184; was a circle of 21 all round): foes this far ahead the way the Knight faces, to the foe's nearest part
        public float ShadeStrokeBehind = 1.5f;    // and this far behind (a foe on top of the Knight)
        public float ShadeStrokeHeight = 4.5f;    // and this far up or down
        public bool ShadeStrokeOnScreen = true;   // and only foes on screen
        public bool LoopDoors = true;                 // 0.9.191: descents' paths use doors too (a door may lead to a side exit and back); new runs only
        public bool GravityGuard = true;              // 0.9.185: a Knight left floating (in the air, no gravity, nothing holding them up) gets gravity back
        public float GravityGuardDelay = 0.35f;       // after this long
        public float NailArtStuck = 2.5f;             // 0.9.186: the Knight's nail art machine held in one state this long is moved on
        public int BladeFlickerFlips = 8;             // 0.9.185: the game's charged ring flicking on and off this many times in half a second with attack held: the charge is reset
        public float ShadeStrokePace = 0.09f;         // the strokes painted this far apart, in seconds, with the world stopped (0.10.15; they were 0.2 s apart with it running)
        public float ShadeStrokeHold = 0.2f;          // and all of them held whole this long before the clock runs and every cut lands at once (0.10.15)
        public float ShadeStrokeVolume = 0.8f;        // its brush and paint (0.10.14)
        public int ShadeStrokeCuts = 6;           // this many cuts in all, round the foes again if fewer
        public int ShadeStrokeBossCuts = 3;       // a guardian takes up to this many in a row before the next foe (0.9.168)
        public float ShadeStrokeDamage = 1f;      // each worth the nail's damage times this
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
        public string ChallengeOpenTextLeft = "Medium challenge is now open";   // 0.9.300 (user): shown with the call ("" for none)
        public string ChallengeOpenTextRight = "Hard challenge is now open";
        public float ChallengeOpenTextTime = 4.5f;    // ... for this many seconds
        public float ChallengeCallHold = 2f;          // how long they look up at the sky, a side
        public string ChallengeCallSound = "";        // the beckon after the gate's sound, a loaded clip's name ("" for none, still to be chosen)
        public float ChallengeCallVolume = 0.9f;
        public string ChallengeOpenSound = "switch_gate_gate";   // (0.9.229) a course opening: the lever gate's sound, kept from Crossroads_03
        public float ChallengeOpenVolume = 0.9f;
        public string ChallengeBeckonSound = "Hallownest_Call";   // 0.9.249 (user's pick): the beckon, when ChallengeCallSound is empty
        public string ShellHardBeckonSound = "col_distant_atmos"; // 0.9.249 (user's pick): the Shell's hard course ("Shell in a Cell") beckons with the Colosseum's distant crowd
        public float ShellHardBeckonSeconds = 4f;                 // how long the crowd is heard (it's a loop), faded in and out
        public float ShellHardBeckonGain = 3f;                    // 0.9.261 (user: too quiet): the crowd's samples multiplied by this (a source's volume stops at 1)
        public bool ShellCellHornet = true;
        public string ShellCellChoirClip = "Final Stage 3";      // 0.9.271 (user): while Hornet holds him, only this music clip plays (Path of Pain's choir, S59-55 Final Stage 3)
        public float ShellCellBackStrike = 1.4f;                 // 0.9.275 (user: 0.8 lower again; was ShellCellBackLanding 2.2, ShellCellBackHeight 2.4): the held Hollow Knight's back, above the floor: where the Plancha strikes him
        public float ShellCellFinisherCharge = 2f;               // 0.9.271 (user): the finisher (Plancha begun while he's held): charge time times this
        public float ShellCellFinisherSlowLength = 2f;           // ... its slow motion lasts this many times longer
        public float ShellCellFinisherSlowScale = 0.5f;          // ... at this times the usual slow-motion speed
        public float ShellCellFinisherDark = 0.93f;              // ... and the arena goes this dark round the Knight and him
        public string ShellCellKnockoutClip = "";
        public string ShellCellKnockoutLead = "";                // 0.9.273 (was ShellCellKnockoutFall "FallToStun": its fall was played twice): a Pure Vessel clip before the lying one ("" = none)
        public string ShellCellKnockoutLie = "Stun Land";        // ... then this one, holding its last frame ("" for both = his own stun)
        public bool ShellCellKnockoutRecolour = true;            // ... the Pure Vessel's grey darkened toward the Hollow Knight's near-black
        public float ShellCellKnockoutMaskWhite = 0.78f;         // ... how white a pixel must be to count as his mask (kept)
        public float ShellCellKnockoutShade = 0.28f;             // ... how much of his shading survives in the dark cloak (0 = flat)                // 0.9.271: his clip lying down after the knockout ("" = the clip of his own Stun state)
        public string ShellCellKnockoutBridge = "stun0003";     // 0.9.274 (user): one Pure Vessel frame between Hornet's hold and his lying clip (the user's pick of two: stun0003 or stun0004)
        public float ShellCellKnockoutBridgeTime = 0.083f;       // ... shown this long (one frame at the clip's 12 fps)
        public float ShellCellBlackoutHoldShare = 0.25f;         // 0.9.278 (user): the share of the finisher's dark that comes as Hornet yells and holds him ...
        public float ShellCellBlackoutHoldFade = 1.2f;           // ... over this many seconds
        public float ShellCellBlackoutChargeShare = 0.75f;       // ... and the share that comes as the Knight charges the Plancha (the two add up to ShellCellFinisherDark) ...
        public float ShellCellBlackoutChargeFade = 1.2f;         // ... over this many seconds
        public float PlanchaSpotlightGrowFrom = 0.3f;            // 0.9.278 (user): the light round the Knight grows from this size to its full size over the charge
        public float ShellCellZoomScale = 0.85f;                 // 0.9.278 (user): the view narrows to this share of itself on the Knight for the finisher's slow motion ...
        public float ShellCellZoomTime = 0.8f;                   // ... zooming in (as the slow motion starts) and out (as it ends) over this many seconds
        public bool ShellCellSkipWaves = false;                  // 0.9.278 (user, for testing): no jobbers' waves; the Hollow Knight at once
        public bool MenuQuiet = true;                            // 0.9.290: the mod's in-game scripts switched off while the title screen is up (the save menu ran at ~30 fps)
        public bool PlazaAfterFirstDescent = true;               // 0.9.289: Jiji's door (to the Market Plaza) locked until the first descent is done
        public float MenuHitchMs = 25f;                          // 0.9.288: a title-menu frame this slow counts as a hitch (logged on leaving the menu)
        public string PocketBenchClip = "DG Set Charge";       // 0.9.288: the Pocket Bench's pose on Focus + Down (the Dream Gate's placing)
        public float PocketBenchChannel = 0f;                    // ... how long it's held before the bench opens (0: the pose's own length)
        public bool ShellShed = true;                            // 0.9.285: under Heavy Carapace, Focus + Up channels and sheds lifeblood into the Bloodbank (wild first)
        public float ShellShedTime = 0.9f;                       // ... one mask's time: a focus's (Quick Focus and Deep Focus as below)
        public int ShellShedSoul = 33;                           // ... its soul; with less, the mask takes ShellShedNoSoul times as long and costs nothing
        public float ShellShedNoSoul = 2f;
        public float ShellShedQuickFocus = 0.66f;
        public float ShellShedDeepFocus = 1.65f;
        public float ShellShedHold = 0.3f;                       // ... with too little soul for the game's Focus, held this long starts it (a tap still casts)
        public string ShellShedClip = "DG Warp Charge";          // ... the pose: the Dream Gate's use channel
        public float ShellShedVolume = 0.7f;                     // ... each mask's burst
        public bool ShellHatch = true;                           // 0.9.285: a new Shell run opens dark, a lifeblood cocoon at the bench; nail it to hatch
        public bool DeityIntros = false;                         // 0.10.17 (user): "Play deity intro sequences": the poem, the long fall and the credits (the Shell's so far)
        public float IntroPoemFade = 1.1f;                       // ... each of the poem's lines coming up, and all of them going, in seconds
        public string IntroPoemTimes = "3 5 3";                  // 0.10.18 (user): ... each line's time, from its first showing to the next line's (the last: to all of them going)
        public float IntroPoemStay = 3f;                         // 0.10.21 (user): ... the whole poem kept up this much longer, with the cocoon already the player's; a strike sends it off
        public float IntroPromptAfter = 5f;                      // 0.10.21 (user): ... "Hatch" and its button shown after this long with nothing pressed
        public string ShellHatchBoom = "hero_void_quake_impact:0.95:0.9 explosion_4_wet:0.6:0.9";   // 0.10.21: ... the burst's sounds over the cocoon's own, name:volume:pitch
        public float IntroSkyFade = 1.8f;                        // ... the sky coming up out of the dark
        public float IntroCreditsTime = 5f;                      // 0.10.18 (user): ... each block of the credits, from its first showing to its going
        public HashSet<string> IntrosSeen = new HashSet<string>();   // 0.10.18: blessings whose intro has been seen to its end, and so can be skipped
        public string ShellHatchSpot = "132.4 10.7";             // ... where the new save starts (Dirtmouth's bench), standing
        public int ShellHatchHits = 3;                           // ... strikes to break it
        public int ShellHatchSeeds = 2;                          // ... lifeseeds it flings (struck, they're wild lifeblood)
        public float ShellHatchSink = 0f;                        // ... the cocoon this far above (+) or into (-) the floor (only without a camera to hang it from)
        public float ShellHatchTopOffset = 0f;                   // 0.9.286: ... its top this far above (+) or below (-) the top of the view
        public float ShellHatchFade = 1.0f;                      // ... Dirtmouth fading into view
        public float ShellHatchMusicFade = 2.5f;                 // ... the music coming back after the rise
        public string ShellHatchRiseClip = "Prostrate Rise";     // ... the Knight rising from kneeling
        public float ShellHatchStrikeVolume = 0.55f;            // 0.9.287: each strike's pop (the lifeseed burst sound, higher)
        public float ShellHatchStrikePitch = 1.35f;
        public bool ShellHatchControlAtOnce = true;              // 0.9.298: the HUD and control come as the cocoon bursts (off: after the Knight has landed and risen)
        public float ShellHatchFloorTime = 0.8f;                 // 0.9.288: lying flat after dropping out of the cocoon
        public string ShellHatchSeedRange = "121.5 142";         // 0.9.288: the lifeseeds wander between Sly's door (120.9) and the Stag Station's (142.5)
        public float ShellHatchSeedSpeed = 0.5f;                 // 0.9.287: the hatching's lifeseeds run this fast
        public bool CharmHintOnce = true;                       // 0.9.295: the message about equipping charms shows once a run (off: the charm screen repeats it away from a bench, as in the game)
        public bool ShellCharmHintAfterBank = true;              // 0.9.287: the bench's first charm hint waits for the Bloodbank notice to fade
        public bool ShellPoster = true;                          // 0.9.283 (piece 4): the poster (Bretta's bretta_0004_poster_02): a big card after the first knockout, then hung in Dirtmouth and the plaza
        public bool TestShellPoster = false;                     // ... testing: hang it without winning it
        public string ShellPosterTownSpot = "162.4 2.4 1.65";   // ... Dirtmouth, on Bretta's house left of her door: "x lift z" (its middle this far above the floor below x; depth: the house is 1.70)
        public float ShellPosterTownScale = 0.6f;                // ... its size there (1 = as in Bretta's room, as tall as her door)
        public string ShellPosterPlazaSpot = "43.2 2.8 0.6";    // ... the Market Plaza, between the two lamps past the way in from Dirtmouth (the plaza's banners are at depth 0.42-0.68)
        public float ShellPosterPlazaScale = 0.75f;
        public string ShellPosterName = "Shell in a Cell Poster";   // ... its card and its Inspect text (Claude's drafts; the user edits)
        public string ShellPosterTake = "The crowd remembers";
        public string ShellPosterDescOne = "One night only, beneath the Black Egg: the masked champion lays out the Vessel.";
        public string ShellPosterDescTwo = "Copies now hang in Dirtmouth and in the Market Plaza.";
        public string ShellPosterInspect = "SHELL IN A CELL<page>One night only, beneath the Black Egg.<br>The masked champion. The Pale Plancha. The Vessel laid out cold.";
        public string ShellCellHornetLeapClip = "Evade";         // 0.9.278 (user): Hornet's take-off clip as she springs off him (her hop backward)
        public float ShellCellSlowLead = 0.2f;                   // 0.9.276 (user): the finisher's slow motion starts this much of the fall (seconds) before the impact
        public float ShellCellHornetFrontTime = 1.2f;            // 0.9.276 (user): Hornet over the burst this long, then back behind the Knight
        public string ShellCellPromptText = "Pale Plancha";      // 0.9.276 (user): the reminder at the bottom while she holds him: [Super Dash] + [Down]  this ("" for none)
        public float ShellCellPromptDelay = 6f;                 // 0.9.277 (user): seconds into the hold before it shows
        public float ShellCellPromptSize = 50f;                  // ... its button pictures' height (1080p pixels)
        public float ShellCellPromptY = 70f;                     // ... how far above the bottom of the screen
        public float ShellCellHornetGap = 0.4f;                  // 0.9.274 (user): Hornet lands this far clear of his lying frame
        public float ShellCellWaveSpeed = 2f;                    // 0.9.274 (user): the knockout's orange waves run this much faster (half as long)
        public float ShellCellFinisherHud = 0.85f;               // 0.9.274 (user): the HUD dimmed this much in the finisher's dark (0 = not at all)
        public float ShellCellHornetBeside = 2.6f;               // 0.9.271: how far beside him Hornet stands after the knockout                      // 0.9.269 (piece 4): with the mask, Hornet steps in at his last phase and holds him
        public string ShellCellHornetKnockoutLine = "...He's down. Not dead. Down.<br>I've held this vessel before, but never seen it laid out like a common brawler.<br>Go. I'll keep him."; // 0.9.269: Hornet after the Plancha knockout (Claude's draft; the user edits)
        public string ShellCellHornetCarelessLine = "I held him for you. And you struck him down like any other.<br>There was more to this fight than an ending, little ghost."; // 0.9.269: Hornet after a kill she held him for (Claude's draft; the user edits)
        public string ShellCellHornetSpentLine = "Nothing left to give, at the very end? Careless, little ghost.<br>Keep your strength for the last of it. There was more to this fight than an ending."; // 0.9.279 (user): Hornet after a kill she held him for, when the Knight hadn't the lifeblood for the Plancha (Claude's draft; the user edits)
        public bool ShellCellBlinkDeath = true;                  // 0.9.280 (user): beaten without Hornet, he's stunned a moment (with the orange burst), then blinks out ("Tele Out")
        public float ShellCellBlinkDelay = 1f;                   // ... how long he stays stunned before he blinks out
        public bool ShellCellBossRoar = true;                    // 0.9.279 (user): the Hollow Knight roars as he comes in, as in his own fight
        public bool ShellCellTempleCrowd = true;                 // 0.9.279 (user): the Colosseum's distant crowd heard outside the Black Egg
        public float ShellCellTempleCrowdVolume = 1f;            // ... at this share of its own volume
        public float ShellCellChoirHoldShare = 0.25f;            // 0.9.278 (user): the share of the ducking round the choir done as Hornet holds him ...
        public float ShellCellChoirHoldFade = 1.2f;              // ... over this many seconds
        public float ShellCellChoirChargeShare = 0.75f;          // ... and the share done as the Knight charges the Plancha ...
        public float ShellCellChoirChargeFade = 1.2f;            // ... over this many seconds
        public float ShellCellChoirCrowd = 0.25f;                // 0.9.273 (user): the crowd's sounds brought down to this share while the choir sings
        public int ShellCellBurstCount = 3;                      // 0.9.273 (user): the knockout's orange burst: the large infected death this many times round him
        public float ShellCellBurstScale = 2.5f;                 // ... and its wave (and his own orange burst) this many times bigger
        public float ShellCellRumbleStop = 0.8f;                 // 0.9.273: the camera's rumble stops this long after the knockout
        public float ShellCellHornetLeap = 0.45f;                // 0.9.273 (user): Hornet springs off him to the floor in this many seconds...
        public float ShellCellHornetLeapHeight = 2f;             // ... this high
        public float ShellCellMusicFade = 0.1f;                  // 0.9.268 (user): the Hollow Knight's music comes in over this many seconds (it faded in late over 1 s + 1 s)
        public float ShellCellMusicLead = 0.3f;                  // 0.9.268: his music starts this long before he appears
        public float ElderbugNightmareGrowth = 1.05f;             // 0.9.261 (user): Elderbug's size multiplied by this for each Nightmare (and 0.99 per descent)
        public bool ShellCellBoss = true;                         // 0.9.263: Shell in a Cell's Hollow Knight (off: the placeholder token lies in the empty arena)
        public string ShellCellWaves = "Gorgeous Husk@0.7; Cowardly Husk@0.75, Gluttonous Husk@0.25+2"; // 0.9.265: Shell in a Cell's jobbers before the Hollow Knight: waves split by ';', foes by ',', "Name@x(0 left gate..1 right)+delay s"
        public float ShellCellStuckSeconds = 5f;                  // 0.9.264: the Hollow Knight held this long in one (non-waiting) state is sent back to Idle
        public string ShellCellHornetLine = "You'd go in like that? Light as a husk.<br>Whatever waits beyond won't stay down for so little. Gather your strength, then return."; // 0.9.266 (was ShellCellHornetWarning, with "Hornet:"): said with the mask but under PlanchaMasks lifeblood, in her voice
        public string UncontrolledSwapSound = "ui_button_confirm"; // 0.9.249 (user's pick): played as the swap card's buttons land in each other's places
        public float UncontrolledSwapVolume = 1f;
        public float PlazaSignGlowAlpha = 0.35f;   // 0.9.250: the plaza sign's glow at its brightest (0: none)
        public float PlazaSignGlowSize = 1.8f;     // its width, times the sign's larger side
        public float ChallengeBeckonDelay = 0.8f;     // seconds after the gate's sound that the beckon plays (within the look's hold)
        public float CopperSkinColouredPart = 0.1f;   // (0.9.201; was CopperSkinColouredShare) slash effects with more than this share of clearly coloured pixels are a skin's own colours, left untinted
        // Charm pickups shine in their rarity's colour (0.9.198); anything else stays white.
        public bool RarityShine = true;
        public string RarityCommonColor = "8CFF8C";   // green
        public string RarityUncommonColor = "7AB8FF"; // blue
        public string RarityRareColor = "D08CFF";     // purple
        // Heavy Carapace (0.9.132), the Shell's tithe: per lifeblood mask on the HUD.
        public int CarapaceFreeMasks = 4;           // 0.9.291: lifeblood masks that weigh nothing
        public float CarapaceSlowPerMask = 0.04f;   // ... each one past them, this much slower
        public float CarapaceSlowMax = 0.32f;       // ... at most (min(0.32, max(n-4,0)*0.04))
        public string CarapaceClasses = "0:Featherweight,3:Lightweight,5:Middleweight,6:Heavyweight,12:Super Heavyweight";   // 0.9.291: weight classes on the HUD (masks:name)
        // 0.9.291: the HUD's lifeblood masks by kind (a multiply). 0.9.296 (user): new shades, under new names so they reach saved settings.
        public string ShellTintFromCharms = "9A78FF";   // ... from charms: indigo
        public string ShellTintFromBank = "B4C3E6";     // ... from the Bloodbank: the charms' shade until 0.9.296
        public bool ShellMasksOverSkins = true;         // 0.10.1: the Shell's lifeblood masks keep the game's own picture under a Custom Knight skin, so the shades show
        public string ShellTintWild = "7DFFD0";     // ... wild, not yet banked (and it breathes)
        public float ShellTintWildPulse = 0.25f;    // ... how much the wild ones breathe
        public float ShedSeedFollow = 0.18f;        // 0.9.291: shed lifeseeds' follow lag (seconds to close most of the gap)
        public float ShedSeedRadius = 0.5f;         // ... how close a blow must come to strike one
        public float ShedSplatScale = 0.6f;         // ... the cocoon's burst on the Knight as each mask is shed
        public float CarapaceJumpPerMask = 0.015f;  // jump take-off speed this much lower a mask
        public float CarapaceJumpMax = 0.06f;       // ...at most (kept small: rooms weren't built for a lower jump)
        public bool CarapaceJumpLowers = false;     // 0.9.247 (user): off, the jump stays full height whatever the load, until room logic accounts for it
        public float CarapaceHudLeft = 560f;        // the HUD's load line (0.9.247), 1920x1080: left edge, right of the Geo count
        public float CarapaceHudTop = -188f;        // and its middle (negative: down from the top)
        public int CarapaceHudFont = 24;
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

        // 0.9.293: the Director (Generation/Director.cs) picks the best-paced of those layouts, the map's tidiness counting too.
        public bool DirectorOn = true;
        public int DirectorHugeLimit = 1;         // huge, packed rooms (heat 3) allowed on the main path (0: no limit); side branches are free
        public float DirectorMapWeight = 0.25f;   // how much an untidy map counts against a layout, beside its pace
        public float DirectorSeconds = 1.5f;      // stop comparing layouts after this long, once one works
        // The Brood's young starve (Devouring Swarm): rooms with this many foes or fewer count as lean. Never two in a
        // row on the main path, and no more than DirectorLeanLimit where the way allows.
        public int DirectorLeanFoes = 2;
        public int DirectorLeanLimit = 3;
        public float DirectorBenchWeight = 8f;    // what a descent with no bench on its main path costs in the choosing (0: benches aren't considered)
        public bool AbilityOnRocks = true;        // 0.9.295: a descent's ability may lie in a geo rock's place too (runs begun with it)
        public bool ShrineOnRocks = true;         // with no ordinary spot on the main path, the charm shrine takes a geo rock's place
        public float WatchFadeDelay = 5f;         // the Sage's Fade delay, for the watch only (the tithe isn't built)
        // What each room has cost across every run, by scene ("scene|infected" for an infected Crossroads): Run/RoomLog.cs.
        public Dictionary<string, RoomTally> RoomHistory = new Dictionary<string, RoomTally>();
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
        /// the big first-visit card in the middle. The Forgotten Crossroads' title under the well is left
        /// alone: it says "Descent N of 12" (0.9.24).
        /// </summary>
        public bool QuietAreaTitles = true;

        public bool CharmWorthShown = true;  // 0.10.2 (user): each charm's description and offer give its notches under the blessing and its trade value
        public bool PlazaMusic = true;       // 0.10.2 (user): the City of Tears' music plays on through the plaza's rooms, Queen's Station and the huts
        public bool TownSafety = true;       // 0.10.5 (user): Dirtmouth's music is "Safety", the trams' song, without the gramophone. Read at launch
        public float LoopMusicFade = 1.2f;   // 0.9.299 (user): out of the well, the descent's music fades over this many seconds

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

        /// <summary>
        /// The Lifeseed Graft (0.9.246): a thrown lifeseed sticks to a foe (within ShellGraftReach),
        /// feeds for ShellGraftFill seconds (a bite every ShellGraftTick, about ShellGraftFeed nail
        /// hits in all), swelling to ShellGraftSwell times its size; then it's full for
        /// ShellGraftWindow seconds, when a nail art pops it and its mask comes back; after that it
        /// bursts. At most ShellGraftMax out at once. Loose seeds run to the Knight at
        /// ShellGraftRunSpeed. ShellGraft off: 0.9.245's grenade.
        /// </summary>
        public bool ShellGraft = true;
        public int ShellGraftMax = 3;
        public float ShellGraftFill = 2.5f;
        public float ShellGraftWindow = 1.5f;
        public float ShellGraftTick = 0.5f;
        public float ShellGraftFeed = 1f;
        public float ShellGraftSwell = 1.4f;
        public float ShellGraftReach = 0.45f;
        public float ShellGraftRunSpeed = 7f;
        public float ShellGraftPopVolume = 0.7f;
        public float ShellGraftFullSquirm = 2f;   // a full seed's squirm, times the run clip's own speed (0.9.247)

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
        public int SageChainSoul = 6;                 // soul back for each foe an art's lightning strikes (any art's since 0.11.11, user; Great Slash's alone before)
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
        // 0.11.11 (the user's rules): Resonance's charges, which pay for lightning in place of soul.
        public int SageChargesMost = 3;               // how many can be stored
        public int SageArtCharges = 1;                // what a nail art's lightning takes (each is worth a spell's soul)
        public int SageCloakPrice = 3;                // what Storm Cloak takes
        public bool SageChargesBreak = false;         // true: they're lost when the chain ends; false: kept until spent
        public float SageCloakQuicken = 2f;           // seconds off the Cloak's recovery for each different spell that lands
        public float SageCloakFlicker = 0.5f;         // (0.11.27, user: calmer) seconds between the arcs over the Knight while the Cloak is worn (0.14 before); 0: none
        public float SageCloakShine = 0.6f;           // ... and how solid and thick they are, 0 to 1 (1 before)
        public bool SageArtsHud = true;               // (0.11.27, user's idea) the nail arts' pictures under the Cloak's: lit while one would call lightning
        public float SageArtsHudSize = 38f;
        public float SageCloakStun = 0.6f;
        public float WandererFlukeShare = 0.25f;      // (0.9.204) the Fluke Hermit's offering: this share of the Knight's Geo, for a charm a tier up
        public string QuickenedMindOrbs = "0 1 2";     // (0.10.22) Resonance (then Quickened Mind), the Sage's left favor: soul orbs given back when none, one or two other kinds were cast since the spell's own last cast
        public int QuickenedMindOrbsPerCast = 3;      // ... how many of them make a whole cast's cost (3: an orb is a third)
        public float QuickenedMindOrbSpeed = 7f;      // ... how fast an orb leaves the foe before it turns for home (a totem's: 10 to 20)
        public bool QuickenedMindGoesOn = true;       // (0.10.23, user) ... the chain never ends; false: it starts over after the third kind, or a repeat
        public float QuickenedMindHold = 5f;          // (0.10.26, user) ... seconds without a spell doing harm before the chain is forgotten; 0: never
        public bool QuickenedMindHurtBreaks = true;   // (0.10.26, user; to be judged in play) ... losing any health breaks it
        public float QuickenedMindOrbSize = 1.4f;     // (0.10.23) ... the orbs' size, times the game's
        public string QuickenedMindSound = "dream_essence_corpse_collect";   // (0.10.23) ... heard as the first orb lands
        public float QuickenedMindChimeVolume = 0.5f;   // (0.10.25, user: half as loud; was QuickenedMindSoundVolume, 1)
        public float QuickenedMindHudMiddle = 189f;   // (0.10.23, user: under the soul vessel) ... the spells' marks: their middle, 1920x1080
        public float QuickenedMindHudTop = -230f;     // ... and top (negative: down from the top of the screen)
        public float QuickenedMindHudSize = 44f;
        public bool MindCourse = true;               // (0.11.0) the Sage's own medium course; false: the basic test course
        public float MindCourseRefill = 3f;          // ... seconds the room's first totem takes to send back the soul for a cast
        public int MindCourseWarriorHealth = 90;     // ... the Soul Warrior's health there (300 in the base game; Shade Soul does 30)
        public float MindCourseChimeVolume = 0.65f;  // ... (0.11.2, user: a little louder there) the chime, where it climbs a half step with each cast that pays
        public float MindCourseHumVolume = 0.6f;      // ... the shaman's chord in the last room (0.11.4; 0.4 until 0.11.7, user, under the name MindCourseChordVolume)
        public float MindCourseShimmer = 1f;          // ... the dreamshield's shimmer in that chord, beside its notes (0.11.6); 0: none
        public bool MindCourseSpells = true;         // ... (0.11.1) all three spells are lent in it, and room 2 asks for them by name; false: room 2 as in 0.11.0
        public int MindCourseStart = 1;              // dev mode: the room an attempt begins in, 1 to 4
        public bool StormCourse = true;              // (0.11.12) the Sage's own hard course, the climb up the Watcher's Spire (every Sage's since 0.11.26; dev mode only before)
        public bool StormTraining = true;            // ... (0.11.26, user) once it's done, its way out of Dirtmouth leads to the training dummy by Oro's hut
        public float StormTrainingBuzz = 0.5f;       // ... (0.11.27, user) how loud the stump crackles there, next to those in the climb
        public bool StormAgain = false;              // ... dev mode: the climb again all the same
        public float StormCrackLight = 0.7f;         // ... (0.11.26, user) how solid the cracks in the watchtower's window are, 0 to 1 (0.9 before)
        public float StormKeeps = 12f;               // ... seconds the nail holds a charge in it (0.11.19, for the longer way round; 10 before, under the name StormCarry)
        public float StormNight = 0.85f;             // ... (0.11.19, user) how dark its first room is where no lightning lights it, 0 to 1
        public float StormNight2 = 0.3f;             // ... (0.11.20, user) and its second, the Watcher Knights' hall
        public float StormNight3 = 0.3f;             // ... and its third, Lurien's
        public float StormScope = 1.5f;              // ... (0.11.22, user) seconds of the view through his telescope before the lightning
        public float StormOut = 4.6f;                // ... (0.11.23, user: 2 more) how long the Knight is out cold after it, seconds
        public float StormStop = 0.8f;               // ... and how long the world stops as the last bolt strikes, on the way down (0.11.24, user; 0.3 before, under the name StormFreeze)
        public float StormBuilds = 2.6f;             // ... (0.11.24, user) how long the storm comes nearer before it, seconds
        public bool StormRaise = true;               // ... (0.11.24, user's idea) the nail raised to the lightning as Stormblade is given
        public string StormScopeWord = "Ruminate";   // ... (0.11.25, user; for now) the word over his telescope. Empty: the game's "Inspect"
        public float StormEyeSound = 1.5f;           // ... (0.11.24) how loud the statues' eyes are as they light by the lift (over 1 is louder than the recording)
        public float StormThunder = 1.3f;            // ... the thunder's loudness (0.11.13; over 1 is louder than the game's own recording)
        public float StormDim = 0.4f;                // ... how dark the screen goes as lightning strikes in view, 0 to 1 (0.11.15, user: half of what it was, under the name StormDark)
        public float StormBetween = 5.5f;            // ... seconds from one strike at the window to the next (0.11.14; 3.8 before, under the name StormEvery)
        public float StormSparks = 0.4f;             // ... (0.11.14) the size of every spark in it, times what the lightning arts throw; 0: none
        public int StormStart = 1;                  // ... dev mode (0.11.18): the room an attempt begins in, 1 to 3
        public int StormKnightHits = 4;             // ... its second room (0.11.18): how many bolts fell a Watcher Knight
        public float StormKnightBetween = 4.5f;     // ... there, the seconds between two strikes
        public float StormArmourHolds = 4f;         // ... and how long an empty suit of armour holds a charge after one (0.11.24, user; 3 before, under the name StormKnightCrackle)
        public float StormKnightTries = 4f;         // ... (0.11.19, user) how long blows ring off the first knight before the windows come in, seconds
        public float StormKnightStun = 1.05f;       // ... and how long a bolt holds a knight still, seconds (0.7 before)
        public float StormHallDim = 0.5f;           // ... and how much darker the hall's background is once they have, 0 to 1
        public float StormBuzz = 0.7f;              // ... (0.11.21) how loud the stumps crackle, 0 to 1 (0.11.24: the lumafly's sound, not Uumuu's)
        public int StormKnightSoul = 22;            // ... (0.11.20) the soul a bolt on a knight gives
        public int StormArmourSoul = 11;            // ... and the nail taking a charge from the armour there
        public float StormRain = 1f;                 // ... (0.11.17) how loud the City's rain is in the watchtower, times what it's measured to need; 0: the game's own, unheard under the storm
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
        public float TokenShineFps = 12f;            // (0.9.294) the Charm Token's glimmer on its pickup message: pictures a second; 0: none
        public float CopyQuickFocusFactor = 0.66f;    // a doubled Quick Focus: the focus drain's time, times this again
        public float CopyShamanExtra = 1.33f;         // a doubled Shaman Stone: spell damage, times this again
        public float CopyHeavyBlowExtra = 1.5f;       // a doubled Heavy Blow: the nail's knockback, times this again
        /// <summary>The most that favor can add (1 = +100%); 0 for no limit.</summary>
        public float ExcessDamageMax = 0f;

        /// <summary>(0.11.29, user) Overcharming has no ceiling for the Excess: each hit hurts by 1 more for every so many notches over the limit, or part of that many.</summary>
        public int ExcessHurtEvery = 3;
        /// <summary>The colour of the charm screen's OVERCHARMED and the HUD's streak once that's 2 or more (0.9.28, for the second overcharm).</summary>
        public string ExcessDoubleColor = "#FF2A55";

        // Midnight Snack, the Excess's bell (0.11.29, user)
        public float SnackBellPitch = 1.35f;         // next to the stag station's bell it's made of
        public bool SnackMusic = true;               // "Safety" while the Retainer waits; false: silence
        public float SnackMusicVolume = 1f;          // of the music volume set in the menu
        public float SnackMusicFade = 0.25f;         // (0.11.31, user) seconds the room's music and "Safety" take to cross over
        public float SnackGrace = 0.8f;              // seconds of grace once the room goes on
        public float SnackHudSize = 84f;             // the Retainer's picture on the HUD, 1920x1080
        public float SnackHudDrop = 28f;             // (0.11.34, user) how far it hangs below the HUD's usual spot, clear of Baldur Shell's icon
        public float SnackBellSize = 36f;            // (0.11.30, user) the bell at its lower right corner, while it can still be rung

        // The Excess's medium course: dinner in the throne room (0.11.29, user)
        public bool DinnerCourse = true;             // false: the basic test course
        public int DinnerStart = 1;                  // dev mode: 1 starters, 2 the main, 3 dessert, 4 the throne
        public string DinnerStarters = "Cowardly Husk, Cowardly Husk, Husk Dandy";   // from the left and the right by turns
        public string DinnerMain = "Gluttonous Husk, Gluttonous Husk";
        public float DinnerThroneDepth = 6f;         // how far back the throne, the host and his bell stand; past about 5 the game blurs them
        public float DinnerThroneSize = 0.85f;       // ... and how large they look there, next to their own size
        public float DinnerStagger = 0.45f;          // (0.11.30, user) seconds the host's landings stagger a Knight who's on the ground; 0 for none, 0.8 at most
        public float DinnerCryVolume = 0.9f;         // (0.11.30, user) the Retainers' cry as they bow, all together
        public string DinnerPrompt = "Claim";        // (0.11.31, user) the word over the throne and over the bell on the floor. Empty: the game's "Sit" and "Inspect"
        public float DinnerShortLeap = 9f;           // (0.11.31, user) the host's short leap: how fast he goes up (his own leap: 15, which is half a second in the air)
        public float DinnerShortLeaps = 0.5f;        // ... and how many of his leaps are short ones (0 to 1)
        public string DinnerGuard = "Kingsmould";    // (0.11.31, user) who comes when he rings in the middle of his fight. Empty: nobody
        public int DinnerGuardHealth = 80;           // ... with this much health (the palace's own have 170)
        public float DinnerGuardAt = 0.5f;           // ... once he's down to this much of his own
        public float DinnerThroneComes = 1.8f;       // seconds the throne takes to come forward

        // The Excess's hard course: the same room, with the Knight as the host (0.11.36, user). The Kingsmould comes every round
        public bool HighTableCourse = true;          // false: the basic test course
        public int HighTableStart = 1;               // dev mode: the round it begins at (the charms of the rounds before are drawn)
        public string HighTableGuests = "Cowardly Husk, Husk Dandy; Husk Dandy, Husk Dandy, Gluttonous Husk; Gluttonous Husk, Gluttonous Husk, Cowardly Husk; Gorgeous Husk; Gorgeous Husk, Husk Dandy, Husk Dandy; -";   // who else comes, round by round; "-" is nobody
        public string HighTableGuardHealth = "120, 160, 210, 270, 340, 500";   // the Kingsmould's health, round by round (the palace's own have 170)
        public int HighTableOffers = 3;              // charms offered before each round
        public float HighTableGather = 1.6f;         // seconds his armour takes to pull itself together
        public float HighTableWhite = 0.9f;          // seconds the white stays once the Knight is on the throne
        public string HighTablePlace = "Place";      // the words over the stand and the charms. Empty: the game's "Inspect"
        public string HighTableRing = "Ring";
        public string HighTableTake = "Take";
        public string HighTableRingNote = "Ring for round {n} of {of}";   // the notes at the top right (drafts). Empty: none
        public string HighTableRoundNote = "Round {n} of {of}";
        public string HighTableBellNote = "Take back the bell";
        public string HighTableTooFew = "The bell won't sit.<br>Fill your notches first, or put on every charm you have.";   // what the stand says (drafts)
        public string HighTableTooMany = "The bell won't sit.<br>One charm past your notches, and no more. The rest is served here.";
        public string HighTableNoBell = "There's an empty stand out there, and nothing to put on it.<br>Win the bell first.";   // at Dirtmouth's exit, without Midnight Snack (a draft)

        /// <summary>The Easter egg (0.9.30): overcharmed, reaching this many notches filled, the label says this for a few seconds.</summary>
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
        public float HesitationHudLeft = 180f;        // Hesitation's red "+x% focus cost" (0.9.165): left edge, 1920x1080, by the soul vessel's lower corner
        public float HesitationHudTop = -226f;        // and top (negative: down from the top of the screen)
        public int HesitationHudFont = 24;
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
        // Descent 12 (0.10.5): the dream of a guardian already beaten this run, in its harder form.
        public bool EchoGuardian = true;
        public bool DreamAsks = true;         // 0.10.7 (user): a Yes/No before any dream fight a descent leads to
        public string DreamAskText = "Enter the dream?<br>There is no way back out of it.";
        public float BenchReportDelay = 1.2f; // 0.10.7: seconds sitting up on the bench after a dream before the descent's report
        public int EchoBossLevel = 0;         // 0 Attuned, 1 Ascended, 2 Radiant
        public bool TestEcho = false;         // the next descent ends in one, whatever its number
        public bool TestEndless = false;      // in a won save, every loop ends in a Godhome dream (0.9.73)

        // Tithes (0.9.80): harder runs, by choice (Run/Tithes.cs).
        public HashSet<string> FoundTithes = new HashSet<string>();   // found for good: on the menu for every run
        public HashSet<string> ChosenTithes = new HashSet<string>();  // switched on last time, kept for the next run's menu
        public int RunDifficulty;             // the blessing menu's slider: 0 Normal, 1 Devout (each blessing brings its own tithe), 2 Zealot (0.10.12; was the switch "Devout")
        // Devouring Swarm (0.9.103)
        // 0.10.2 (user: gorging) in place of SwarmStarveTime (45, any bite filled it). 0.10.3 (user): 60 full and 30 to start (were
        // SwarmBelly 90 and SwarmStartsWith 45; new names, as saved settings keep their old values).
        public float SwarmFullFor = 60f;      // seconds a full child goes unfed in a descent before it starves
        public float SwarmBiteBuys = 30f;     // seconds each bite puts back, up to full
        public float SwarmNewFor = 30f;       // seconds a new or woken child has, or a Grimmchild a level down
        public float SwarmPaleOver = 45f;     // the colours run over the last this many seconds: paler, then the red pulse in the last 40% (18 s)
        public float SwarmCryAt = 18f;        // seconds left as a hungry child cries out (its red flashing starts), and again at SwarmCryAgainAt; 0 for no cries
        public float SwarmCryAgainAt = 8f;
        public string SwarmCrySound = "Grimmbat_attack_yelp_04";   // a loaded clip's name
        public float SwarmCryVolume = 0.8f;
        public float SwarmCryPitch = 1.6f;    // well above Grimmchild's own attack cry, which it's made from; the second is higher still
        public string SwarmReadySound = "dung_hatchling_sleep_plop_1";   // a fed hatchling ready to bite again ("" for none)
        public float SwarmReadyVolume = 2f;   // a gain: the recording is very quiet
        public float SwarmCloudSize = 0.6f;   // 0.10.3 (user): the cloud under Devouring Swarm, against the game's (3 across each way), damage and all
        public float WombStrayTime = 3f;      // 0.10.3: hatchlings still about this long after Glowing Womb comes off are sent away
        public float SwarmCloudVolume = 0.5f;   // the burst of a dung hatchling's cloud
        public float SwarmBiteRest = 4f;      // a hatchling out of the fight after a bite (the Womb's own time to make one)
        public float SwarmBiteVolume = 0.35f; // Divine's eating, quietly
        public float SwarmHuntReach = 7f;      // Devouring Swarm: a hatchling goes for a foe its own aim passed over within this (0.9.111)
        public float SwarmHuntSpeed = 15f;     // ...flying at it this fast
        public string SwarmWakePromptText = "Wake the starved ({soul} Soul)";   // 0.9.299 (user): the first time one starves in a run: Hold [Dream Nail] + [Down]  this ("" for none)
        public float SwarmCircleOpacity = 0.5f; // 0.10.8 (user): the dark circle over the starved child being woken, wiped away clockwise as Dream Nail + Down is held
        public float SwarmWakePromptTime = 15f; // ... for this many seconds of play, or until one is woken
        // The Brood's young together (0.9.299): for each other child about, up to KinMost of them
        public float KinSight = 0.05f;         // ... +5% to how far each looks for foes
        public float KinBite = 0.025f;         // ... +2.5% to how far each hatchling's and weaverling's bite reaches
        public int KinMost = 15;
        public float KinSightFarthest = 15f;   // sight never grows past this (the screen's edge is about 14.6 away)
        public float SwarmQueueLeft = 95f;     // Devouring Swarm's starved queue: left edge, 1920x1080 (0.9.104)
        public float SwarmQueueTop = -400f;    // ...and its top, under the deity's HUD icon
        public float SwarmReviveTime = 0.9f;  // waking one starved child, at Focus's pace (Quick and Deep Focus change it)
        public float TabletChance = 0.5f;     // chance a loop (from loop 2 to the last) holds a tablet, if one is left to find
        public bool UnlockAllDifficulties = false;   // 0.10.19, testing: every blessing starts at every difficulty, built or not
        public bool UnlockAllTithes = false;  // testing: every built tithe counts as found
        public bool CardTitheMarks = true;    // the marks of a card's best win beside it on the blessing menu (0.10.11; the mod's options page)
        public int TestWins = 0;              // testing: made-up wins on the blessing menu: 1 everything won, 2 with every tithe, 3 a mix (nothing is recorded)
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
        public float PlazaSignRightOfWell = 11f;   // 0.10.7 (user): was 5, where its Inspect prompt lay over the reward's own (4, its choices out to about 7)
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

        // ---- The Shell's pocket bench (0.9.242, Blessings/PocketBench.cs) ----

        /// <summary>For testing: the pocket bench for any blessing, not only the Shell.</summary>
        public bool TestPocketBench = false;

        // The Pale Plancha (0.9.251): the Shell's finisher. In the air, hold Super Dash + Down to wind up, let go to drop.
        /// <summary>Dev toggle: the Plancha without the Mask Maker's gift.</summary>
        public bool TestPlancha = false;
        public int PlanchaMasks = 6;              // lifeblood masks needed to start
        public int PlanchaCost = 2;               // spent on the drop, wild first
        public float PlanchaCooldown = 25f;
        public float PlanchaChargeTime = 0.8f;    // fallback if Crystal Heart's own can't be read
        public float PlanchaFallSpeed = 30f;
        public float PlanchaNailMultiple = 3f;
        public float PlanchaStunSeconds = 2f;
        public float PlanchaStunCooldown = 15f;   // no second stun on the same foe within this
        public float PlanchaBounce = 18f;
        public float PlanchaSlowSeconds = 0.4f;
        public float PlanchaSlowScale = 0.25f;
        public float PlanchaMuffleHz = 900f;
        public float PlanchaFloorTime = 0.6f;     // lying flat after a miss
        public float PlanchaRiseSpeed = 1.5f;     // "Prostrate Rise" played this much faster
        public float PlanchaBellVolume = 1f;
        public float PlanchaHudTop = -255f;
        public float PlanchaHudSize = 78f;
        // 0.9.252 (the user's first Plancha playtest)
        public float PlanchaIconLeft = 92f;        // the mask's left edge, flush with the HUD's frame (beside Bulwark's icon if it shows)
        public float PlanchaIconGlow = 0.45f;      // the faint blue light behind the mask (0 for none)
        public float PlanchaAuraAlpha = 0.6f;      // the light round the Knight once charged (0 for none)
        public float PlanchaAuraSize = 3.2f;       // its width in units
        public float PlanchaTipTime = 0.18f;       // the tip onto their front at the drop's start
        public float PlanchaHop = 6f;              // the little hop up during it
        public float PlanchaImpactGain = 1.8f;     // the landings' loudness (over 1 is louder than full)
        public float PlanchaBounceBack = 7f;       // the bounce off a foe: backwards speed
        public float PlanchaLandShield = 0.5f;     // unhurt this long after landing from the bounce
        // 0.9.253 (the second Plancha playtest)
        public float PlanchaFallLoopFps = 12f;     // the falling loop's speed (the clip's own)
        public bool PlanchaFlipOnLand = true;      // turn round on a miss so the head stays on its side
        public float PlanchaLandReach = 1.8f;      // a foe within this many Knight-widths of their feet on landing is hit
        public float PlanchaFlopGrace = 0.3f;      // unhurt this long after a miss's impact
        // 0.9.254
        public float PlanchaSpotlightGlow = 0.45f;  // 0.9.273 (user): a brighter pool of light round the Knight in the finisher's dark (0 for none)
        public string PlanchaDeathSound = "hero_death_v2"; // 0.9.273 (user): the Knight's moment-of-death sound on every landing on a foe, past the slow motion's muffle ("" for none)
        public float PlanchaDeathVolume = 1f;
        public float PlanchaSpotlight = 0.88f;     // the spotlight's darkness round the Knight at its fullest (0 for none)
        public float PlanchaSpotlightExtra = 1f;   // it keeps building this long past the charge while held
        public float PlanchaTipAngle = 80f;        // the held pose turned head-back by this before the fall clip 
        public bool KnightClipDump = false;        // dev: draw chosen Knight clips frame by frame to PNGs in the mod's folder, once (was DumpKnightClips, on by default until 0.9.282)
        public bool VerboseScouting = false;       // dev (0.9.282): the start-up scouting dumps in the log (NPC machines, clip lists, Hornet's scene…)
        // 0.9.255
        public bool PlanchaTipClip = true;         // the drop and the bounce use the Vengeful Spirit pickup's fling frames (else the turning copy)
        public float PlanchaTipFps = 20f;          // their speed
        public string PlanchaSpotlightSound = "";  // a loaded sound's name to play as the spotlight comes up (none by default)
        public float PlanchaSpotlightVolume = 0.8f;
        // 0.9.256
        public bool PlanchaKnockoutAnyFoe = false; // dev: any foe's last blow from the Plancha is a knockout (else only the loop's guardian)
        public float PlanchaHoldFps = 12f;
        // 0.9.257
        public string PlanchaPose = "Heart Piece"; // the held wind-up pose (the user's pick)
        public float PlanchaIntroFps = 16f;        // the Heart Piece pose's way in (its frames 0-3) and its burst at the charge (4-5)
        public int PlanchaBellRings = 7;           // the knockout bell, rung this many times
        public float PlanchaBellGap = 0.3f;        // seconds between rings
        // 0.9.258: tuned against a boxing bell recording 
        public float PlanchaBellTone = 0.62f;      // bell_hit's pitch: its partials land near the boxing bell's (1235, 2260, 3460, 4720 Hz)
        public float PlanchaBellLowPass = 3500f;   // Hz; softens the bell's bright top (0 for none)
        // 0.9.259
        public bool TestMaskMaker = false;         // dev: the Mask Maker waits in every Shell descent, whatever lifeblood is carried
        /// <summary>The sound as it opens: a loaded AudioClip's name (empty: none). If it isn't found, the log lists the dream and bench sounds loaded.</summary>
        public string PocketBenchSound = "dream_enter";
        /// <summary>The window's diameter, in bench widths.</summary>
        public float PocketCircleScale = 2f;
        /// <summary>Seconds for each half of the trip's fade (into black and white, then out of them).</summary>
        public float PocketBenchFade = 0.7f;
        /// <summary>0.9.243: seconds after arriving before the white circle starts to glide to the new bench (the camera settles).</summary>
        public float PocketBenchSettle = 0.25f;
        /// <summary>0.9.243: seconds the white circle takes to glide from the old bench's place to the new one's, still covering.</summary>
        public float PocketBenchGlide = 0.9f;
        /// <summary>Seconds sitting before the trip begins; standing up sooner calls it off.</summary>
        public float PocketBenchSitDelay = 0.6f;
        /// <summary>Seconds for the window to close behind the Knight once they're back.</summary>
        public float PocketBenchCloseTime = 0.6f;
        /// <summary>0.9.245: seconds the Knight sits in the wreck after a bench gives way (Heavy Carapace), before the trip's fade.</summary>
        public float PocketBenchBrokenBeat = 1f;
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

        /// <summary>The Pale Plancha, given by the Mask Maker (0.9.251).</summary>
        public bool PlanchaOwned = false;
        /// <summary>0.9.269: Shell in a Cell won by the Pale Plancha's knockout (for the Pure Vessel ending to come), and how often.</summary>
        public bool ShellCellKnockout = false;
        public int ShellCellKnockouts = 0;
        /// <summary>0.9.283: the Shell in a Cell poster, won by the first knockout; it hangs in Dirtmouth and the plaza.</summary>
        public bool ShellCellPoster = false;
        /// <summary>0.9.285: a new Shell run that still has to hatch (Hub/ShellHatch).</summary>
        public bool ShellHatchDue = false;
        /// <summary>0.10.19: what the slider said as the run began (0 Follower, 1 Devout, 2 Zealot). For the intro's poem; the rules in force are the tithes'.</summary>
        public int Difficulty = 0;

        /// <summary>True between dropping down the well and arriving back in Dirtmouth.</summary>
        public bool LoopActive = false;

        // The Shell's pocket bench (0.9.242): the descent it was opened in (0: not this descent), its room and
        // spot, whether the Knight is in Dirtmouth through it (the descent suspended: LoopActive is off),
        // whether they've come back, and their Geo as they left.
        public int PocketLoop = 0;
        public int SnackLoop = 0;            // 0.11.29: the descent Midnight Snack's bell was rung in (0: not this one)
        public string PocketScene;
        public float PocketX, PocketY;
        public bool PocketFacingRight;
        public bool PocketVisit;
        public bool PocketReturned;
        public List<int> PocketCharmsOut;     // 0.10.16: the charms owned as it began
        public int PocketGeoOut;

        /// <summary>Number of loops finished this run.</summary>
        public int LoopsCompleted = 0;

        /// <summary>The run's seed. Each loop's rooms come from it and the loop number.</summary>
        public int RunSeed = 0;
        public bool DoorExits;
        public bool AbilityRocks;        // 0.9.295: this run's abilities may lie where geo rocks are (set as the run begins, from AbilityOnRocks)
        public bool CharmHintShown;      // 0.9.295: the game's message about equipping charms at a bench has been shown this run
        public bool WakeHintShown;       // 0.9.299: how to wake a starved child has been shown this run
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
        public string ForcedTithe;        // the blessing's own tithe, forced on the menu before it was found; null once a descent is cleared with it (0.10.14)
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

        /// <summary>The left challenge is cleared: the deity's left favor (most: the strength's cost floor drops to 0; the Sage's gives soul back for casting different spells in a row).</summary>
        public bool LeftFavor = false;

        /// <summary>The right challenge is cleared: the deity's signature effect (built so far: the Blade's and the Shell's).</summary>
        public bool RightFavor = false;

        /// <summary>The Shell's Bloodbank: wild lifeblood rested with at any bench (or brought home), topped up at every bench.</summary>
        public int ShellBankedBlue = 0;

        /// <summary>The challenge course being run ("Left" or "Right"), or null. Saved, so a reload mid-course is seen.</summary>
        public string ChallengeSide;
        /// <summary>0.11.0: the soul the Knight had on entering the Sage's course, given back at its end (-1: none put by).</summary>
        public int CourseSoul = -1;

        /// <summary>0.11.36: charms put on the Knight for the length of the Excess's hard course, and those of them that weren't theirs.</summary>
        public List<int> CharmsLent = new List<int>();
        public List<int> CharmsLentNew = new List<int>();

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
        /// <summary>0.10.16: the charms owned at the well (null: no descent, or one begun before this was kept), and where the descent's own were taken (Economy/LoopCharms.cs).</summary>
        public List<int> LoopStartCharms;
        public List<string> LoopCharmsFrom = new List<string>();
        /// <summary>0.10.27: the shards, fragments, ore, notches, tokens and growth held at the well, and on leaving for a pocket bench's visit to town.</summary>
        public LoopHoldings LoopStartHeld, PocketHeldOut;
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

        /// <summary>What each room of this descent has cost so far (0.9.293, Run/RoomLog.cs).</summary>
        public Dictionary<string, RoomTally> RoomTallies = new Dictionary<string, RoomTally>();

        public DescentWatch Watch = new DescentWatch();   // 0.9.293: the deity watch of this descent

        /// <summary>The rooms of each descent begun (0.9.293), so the next keeps clear of them.</summary>
        public Dictionary<int, List<string>> RoomsByLoop = new Dictionary<int, List<string>>();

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
        /// <summary>Where the Mask Maker waits, by loop (0.9.259; only Shell descents begun with 6 lifeblood, until the Plancha is his gift).</summary>
        public Dictionary<int, RescueSpot> MaskMakerByLoop = new Dictionary<int, RescueSpot>();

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

    /// <summary>What an abandoned descent gives back besides Geo and charms (0.10.27, Economy/LoopCharms.cs). Shards and fragments are counted with those in whole masks and vessels.</summary>
    public sealed class LoopHoldings
    {
        public int Shards, Fragments, Ore, Notches, Tokens, Growth;

        /// <summary>Adds what changed between two counts.</summary>
        public void Add(LoopHoldings now, LoopHoldings before)
        {
            Shards += now.Shards - before.Shards;
            Fragments += now.Fragments - before.Fragments;
            Ore += now.Ore - before.Ore;
            Notches += now.Notches - before.Notches;
            Tokens += now.Tokens - before.Tokens;
            Growth += now.Growth - before.Growth;
        }
    }

    /// <summary>One cleared loop, as shown on the screen back in Dirtmouth.</summary>
    /// <summary>A finished run, for the record of past runs (0.9.65).</summary>
    public sealed class RunRecord
    {
        public string When;        // local date and time it ended, yyyy-MM-dd HH:mm
        public string Deity;       // the blessing's id
        public string Tithes;      // the run's tithes, by name (0.9.80; null: none)
        public int Difficulty;     // 0 Normal, 1 Devout, 2 Zealot (0.10.10; before that, told by the blessing's own tithe)
        public List<string> TitheIds; // the same, by id (0.10.9; null before that, or with none)
        public bool Won;
        public int Loops;          // loops cleared
        public int Seconds = -1;   // the run's time, as far as it was measured (-1: unknown)
        public string Grades;      // each loop's grade, in order ("B A S …")
        public string FellIn;      // where a lost run ended
        public int Rescued;        // folk sent home
        public int Seed;
    }

    /// <summary>What a room cost: in one descent, or added up across them (0.9.293).</summary>
    public sealed class RoomTally
    {
        public int Descents;         // descents it was entered in (the record across runs only)
        public int Visits, Hits, Masks;
        public int Close;            // blows that left the Knight on their last mask, or none
        public float Seconds;
        public int Width, Height;    // the room's size in tiles, 0 if not measured
        public int Parryable;        // foes with an attack the nail can clash with, the most seen
        public int Parries;          // clashes landed there
        public int Kills;            // foes that died there
        public int Returns, Refilled; // times come back to, and the most foes back beyond those left alive (a refuelling stop)
        public int RefilledOf;       // ... of how many killed on the visit before (0.10.2)
        public int Here = -1, KilledSince, RestsThen;   // foes there on this visit, killed since, and the descent's rests by then
        public int Rests;            // times the Knight sat at its bench
        public int Starved;          // the Brood's young that starved there
        public float StarvedSeconds; // with at least one of them starved
        public float DrySeconds;     // past the Sage's Fade delay without gaining soul
    }

    /// <summary>What a whole descent showed about each deity's tithes and favors (0.9.293, Run/RoomLog.cs). Watched only.</summary>
    public sealed class DescentWatch
    {
        public int SoulGains, DryGaps;             // gains of soul, and gaps between them longer than the Fade delay
        public float LongestDry, DryPast, EmptySoul;  // longest gap; time past the delay in all; time with no soul at all
        public int BankAtDrop = -1, Banked;        // the Shell's Bloodbank at the drop, and lifeblood put in since
        public int MostOver, ExtraMasks;           // notches over the limit at most; masks the Excess's new rule would have added
        public float Watched, Over, OverNotches, Bare;  // time watched; time over the limit, and notches over times time; time with notches empty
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

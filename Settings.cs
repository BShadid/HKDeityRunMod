using System.Collections.Generic;
using DeityRun.Generation;

namespace DeityRun
{
    /// <summary>Settings shared by every save. Survives a shattered Steel Soul file.</summary>
    public class GlobalSettings
    {
        /// <summary>Deity Runs start as Steel Soul saves (death is permanent). Turn off for testing.</summary>
        public bool SteelSoul = true;

        /// <summary>Log every exit in each room the Knight enters. Useful for checking gate names.</summary>
        public bool LogTransitions = false;

        /// <summary>Main-path rooms per loop, counting the bottom of the well, not the guardian.</summary>
        public int LoopLength = 15;

        /// <summary>Run seed for testing. 0 picks a new random seed for each run.</summary>
        public int FixedSeed = 0;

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

        /// <summary>For testing: every loop wears this area's style (e.g. "Greenpath", "City of Tears"); empty for the run's own draw.</summary>
        public string ForceLoopStyle = "";

        /// <summary>For testing: act as if the right challenge were cleared (built so far: the Blade's blood meter).</summary>
        public bool TestRightFavor = false;

        /// <summary>The Blade's left favor: attack speed each parry stack adds (0.03 = 3%), and the most stacks.</summary>
        public float BladeParrySpeed = 0.03f;
        public int BladeParryMaxStacks = 10;

        /// <summary>The Blade's right favor: nail damage a full blood meter adds (+1 per equal step below that).</summary>
        public int BladeBloodMaxDamage = 9;

        /// <summary>What Jinn pays for each Rancid Egg (450 in the base game).</summary>
        public int JinnEggGeo = 450;

        /// <summary>The Shell's Bursting Blue: reach of each burst, in units, and its damage in nail damages.</summary>
        public float ShellBurstRadius = 5f;
        public float ShellBurstNailMultiple = 2f;

        /// <summary>The Shell's riot shield: seconds it takes to reform after a blow, seconds foes are stunned, reach of the stun, and how far foes are bashed back (units).</summary>
        /// <summary>
        /// The Sage's lightning nail arts: soul each costs; Cyclone Slash's circle (radius, damage);
        /// Great Slash's cone and Dash Slash's (reach in units, half-angle in degrees, damage); and
        /// and the look: the Baldur Shell's and Charged Lumafly's clips used (see SageLightningArts).
        /// </summary>
        public int SageArtSoul = 33;
        public float SageArtCycloneRadius = 4.5f;
        public int SageArtCycloneDamage = 15;
        public float SageArtGreatRange = 6f;
        public float SageArtGreatAngle = 35f;
        public int SageArtGreatDamage = 25;
        public float SageArtDashRange = 9f;
        public float SageArtDashAngle = 15f;
        public int SageArtDashDamage = 25;
        public string SageArtBoltClip = "Crack";      // the Baldur Shell's clip each bolt is drawn with
        public string SageArtHitClip = "Zap";         // the Charged Lumafly's clip where a bolt strikes ("… End" follows)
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
        /// <summary>The most that favor can add (1 = +100%); 0 for no limit.</summary>
        public float ExcessDamageMax = 0f;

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

        /// <summary>Which defaults this file has been brought up to (see DeityRunMod.OnLoadGlobal).</summary>
        public int SettingsVersion = 0;

        /// <summary>The Blade's right favor: blood per nail hit on a bleeding enemy at full soul, and drain per second (meter of 100).</summary>
        public float BladeBloodPerHit = 15f;
        public float BladeBloodDrain = 4f;

        /// <summary>Where the Blade's counters sit: the parry count's top-left corner, in a 1920x1080 screen from its top-left (y is negative going down). The blood glass is below it.</summary>
        public float BladeHudLeft = 95f;
        public float BladeHudTop = -255f;

        /// <summary>For testing: Dirtmouth's challenge exits open without their abilities.</summary>
        public bool ChallengesIgnoreAbilities = false;

        /// <summary>
        /// Dev mode (Options > Mods > Deity Run): the challenge courses open any time between descents,
        /// as often as you like, cleared or not, with or without their abilities; a cleared course's
        /// token comes back for the next try.
        /// </summary>
        public bool DevMode = false;

        /// <summary>For testing: treat everyone as rescued, so all their figures stand in Dirtmouth.</summary>
        public bool TestRescueAll = false;

        /// <summary>For finding NPCs: log the path of NPC-like objects in every room entered, in any save.</summary>
        public bool LogSceneObjects = false;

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
    public class LocalSettings
    {
        /// <summary>This save was started with the Deity Run button. The mod acts in no other save.</summary>
        public bool IsDeityRun = false;

        /// <summary>True between dropping down the well and arriving back in Dirtmouth.</summary>
        public bool LoopActive = false;

        /// <summary>Number of loops finished this run.</summary>
        public int LoopsCompleted = 0;

        /// <summary>The run's seed. Each loop's rooms come from it and the loop number.</summary>
        public int RunSeed = 0;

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

        /// <summary>The left challenge is cleared: the deity's left favor (most: the strength's cost floor drops to 0).</summary>
        public bool LeftFavor = false;

        /// <summary>The right challenge is cleared: the deity's signature effect (built so far: the Blade's and the Shell's).</summary>
        public bool RightFavor = false;

        /// <summary>The Shell's Bloodbank: wild lifeblood brought home, topped up at every bench.</summary>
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

        /// <summary>Base-game notch cost of each charm, recorded when the deity is chosen.</summary>
        public Dictionary<int, int> BaseCharmCosts = new Dictionary<int, int>();

        /// <summary>Each loop's guardian and route, fixed when the loop is first generated, so a replay meets the same one.</summary>
        public Dictionary<int, GuardianPick> GuardianByLoop = new Dictionary<int, GuardianPick>();

        /// <summary>True once the current loop's guardian has fallen.</summary>
        public bool GuardianDefeated = false;

        /// <summary>Caches whose options can be taken more than once (the Excess's charm offers), by cache id (0.9.23).</summary>
        public Dictionary<string, int> CachePicks = new Dictionary<string, int>();

        /// <summary>Each loop's guardian offer (charm item names), drawn when the loop's items are placed.</summary>
        public Dictionary<int, List<string>> GuardianOfferByLoop = new Dictionary<int, List<string>>();

        /// <summary>Loops whose guardian reward has been put in the world. It's never given twice.</summary>
        public HashSet<int> GuardianRewardSpawned = new HashSet<int>();

        /// <summary>Grimmchild levels earned from even-loop guardians, applied whenever the Knight has Grimmchild.</summary>
        public int GrimmchildGrowth = 0;

        /// <summary>Enemies that have already dropped Geo this loop (see Economy/EnemyGeo.cs).</summary>
        public HashSet<string> PaidEnemies = new HashSet<string>();

        // Playtest measurements for the current loop.
        public int LoopStartGeo = 0;
        public int LoopRoomsEntered = 0;

        // The loop report's measurements (Run/LoopStats.cs), reset when a loop starts.
        public int LoopGeoCollected = 0;
        public int LoopHits = 0;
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

        /// <summary>The loop Iselda last read Cornifer's news for, and what it said (for the Blessing page).</summary>
        public int TranslatedForLoop = 0;
        public string LettersNews;

        /// <summary>
        /// The next loop, generated early so a letter's news matches it. Used when the loop starts if
        /// the Knight's abilities haven't changed since (else the loop is generated again).
        /// </summary>
        public LoopLayout PendingLayout;
        public int PendingLoop = 0;
        public string PendingAbilities;

        /// <summary>Every cleared loop's report, in order, for the Blessing page and a run summary later.</summary>
        public List<LoopReport> LoopReports = new List<LoopReport>();
    }

    /// <summary>One cleared loop, as shown on the screen back in Dirtmouth.</summary>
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
        public bool Rescued;
        public int Score;
        public string Grade;
    }
}

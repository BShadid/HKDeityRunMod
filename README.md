# Deity Run — vertical slice (0.9.4)

*Working name. Rename the namespace, assembly and mod name once the real name is chosen.*

Drop down the Dirtmouth well and the mod **generates a fresh loop**: a chain of rooms you can
cross with the abilities you have, ending at the loop's **guardian** and returning you to Dirtmouth.
Each loop places **one ability** somewhere along it, with **locked side branches** in earlier
rooms that only that ability opens, each ending in a reward.

## Requirements

- **ItemChanger**, for its room fixes (`TransitionFixes`), which the Randomizer's logic assumes are running.
- **RandomizerMod 4**, for its room data and logic, read at runtime from its own files.
  It's LGPL-2.1, so reading it rather than copying its data keeps the licensing clean.
- **MenuChanger**, for the Deity Run button on the play mode menu (it comes with ItemChanger and the Randomizer).
- **SFCore**, for the Blessing page in the inventory.

All four go in the mod's dependencies when it's published.

## Starting a run

Pick an empty save slot and choose **Deity Run** on the play mode menu, beside Classic, Steel Soul and the Randomizer. That opens the **blessing menu**: a row of deity cards with the one in focus in the center. Left and right slide the row one card over (it wraps around); clicking a side card brings it to the center. Below the row, the Deity Run logo: move down to it or hover it to read what a Deity Run is. The list of installed mods is hidden while this menu is open. Confirm the centered card to start with that blessing, or choose **Go Alone** (bottom right) for none. The Many shows with a padlock until unlocked.

The run starts as a Steel Soul save, with the Knight sitting on the Dirtmouth bench: no opening, no King's Pass. The mod acts only in saves started this way; ordinary Steel Soul saves are left alone.

## What's in it

| File | Purpose |
| --- | --- |
| `DeityRunMode.cs` | The Deity Run button on the play mode menu, opening the blessing menu, and marking saves started with it. |
| `Resources/*.png` | Placeholder art: the logo (seven lights around the well), card frames, rules box, padlock, About panel. Cards show each deity's charm icon until there are portraits. |
| `DeityRunMod.cs` | Mod entry point. Generates a chain when you drop down the well, ends the loop when you return from the guardian, logs measurements. |
| `LoopChain.cs` | The current loop's links and where each exit leads, plus a fallback chain if generation ever fails. |
| `Rewiring.cs` | Points each room's exits at the next room. Touching any other exit is a hazard respawn, which also makes the well one-way. |
| `Safety/ReturnToEntrance.cs` | The Dream Gate return: hold Dream Nail + Up to re-enter the room through the exit you came in by. |
| `Safety/SafeGround.cs` | Remembers the last solid ground you stood on (away from sealed exits) for sealed-exit respawns. |
| `Safety/ControlRestore.cs` | Hands full control back after the loop report (a dive carried out of the arena, say). |
| `Settings.cs` | Global settings, and per-save run state: the run's seed and the current chain, so a reload mid-loop keeps the same rooms. |
| `IsExternalInit.cs` | Lets C# 9 records (ChoiceCost) compile on .NET Framework 4.7.2. |
| `ItemChangerSetup.cs` | Creates an ItemChanger profile for each new run with `TransitionFixes` and `NotchCostUI` (charm notch costs after their names), and starts the run on the Dirtmouth bench. |
| `Logic/LogicExpr.cs` | Parses and evaluates the Randomizer's logic expressions, including ability counts like `LEFTDASH>1`. |
| `Logic/LogicData.cs` | The parsed room data and logic, and which waypoints each room depends on. |
| `Logic/RandoDataLoader.cs` | Reads the logic from the installed RandomizerMod. |
| `Generation/LoopGenerator.cs` | Builds a chain of rooms crossable with the player's abilities, matching exit directions. |
| `Generation/LoopPlans.cs` | Which map areas each loop draws from, and rooms never used. |
| `Generation/Abilities.cs` | Translates what the Knight has into the logic's ability terms, including split Claw halves from ItemChanger. |
| `Generation/AbilitySchedule.cs` | Which ability each loop places. |
| `Generation/LoopPlacements.cs` | Places the loop's ability, charm shrine and branch caches with ItemChanger, and draws the guardian's offer. |
| `Generation/GuardianPool.cs` | The guardian tiers, each guardian's arena routes and defeat signals, and the per-loop draw. |
| `Guardians/GuardianTracker.cs` | Watches the arena for the guardian falling; opens the way home for dead-end and open-room arenas. |
| `Guardians/GuardianRewards.cs` | The guardian's reward: +1 notch or a Grimmchild level, plus its charm offer. Follows you home if left behind. |
| `Blessings/DeityTable.cs` | The deities, each charm's category, and the notch-cost rules. |
| `DevMenu.cs` | The options page (Options > Mods > Deity Run): dev mode, and buttons to reset challenge rewards and give the courses' abilities. |
| `Challenges/ChallengeCourses.cs` | The challenge courses: rooms, finish spot, safe spots, what each needs. The basic test pair for now. |
| `Challenges/ChallengeRun.cs` | Running a course: the way in, the rooms' wiring, clears, the left course's safe deaths, clean and unclean quits, Elderbug's nightmare remarks. |
| `Challenges/QuitGuard.cs` | Greys out the pause menu's Quit on the right course, except on a safe spot. |
| `Challenges/ChallengeToken.cs` | The token at a course's end; taking it clears the course. |
| `Blessings/BlessingPane.cs` | The Blessing page in the inventory (Deity Run saves only): the deity's card, rules, favors, and the run's progress. |
| `Blessings/BlessingRules.cs` | Putting the run's deity into effect, writing its notch costs, the Excess's damage rule and two picks per offer, Wayward Compass. |
| `Blessings/BladeFavors.cs` | The Blade's favors: parry stacks for attack speed (left) and the blood meter for damage (right), with their counters down the left of the screen. |
| `Blessings/SageSpells.cs` | The Sage's spells arrive fully upgraded. |
| `Blessings/BroodMitosis.cs` | The Brood's Mitosis (the right favor): companions come in twos. |
| `Blessings/ExcessFavors.cs` | The Excess's right favor: more damage for every notch over the limit. |
| `Blessings/SageLightningArts.cs` | The Sage's lightning nail arts (the right favor), and the scout for the game's own lightning animations. |
| `Run/SecretFound.cs` | "A secret is found" and the game's secret sound on first entering a side branch. |
| `Blessings/ShellLifeblood.cs` | The Shell's Bloodbank and Bloodburst. |
| `Blessings/ShellRiotShield.cs` | The Shell's riot shield (the right favor), and the short stun it gives. |
| `Hud.cs` | Shared pieces for on-screen overlays, the "N enemies left" note, and telling a room's live copy from an old one when a room loads over itself. |
| `Blessings/DeitySelectPage.cs` | The blessing menu: the sliding row of deity cards, Go Alone, and starting the run. |
| `Hub/NpcRoster.cs` | The rescuable NPCs (Salubra, Leg Eater, the Nailsmith, Lemm, Bretta, Mato, Sheo, Oro), preloaded from their home rooms. |
| `Hub/DirtmouthFigures.cs` | Rescued NPCs standing in Dirtmouth (hub stage 1: figures only); Dirtmouth's own Bretta appears once she's rescued. |
| `Hub/FigureBuilder.cs` | Copies an NPC figure (and its props), turns it around and stands it on the floor. |
| `Run/LoopStats.cs` | Measures each loop, grades it, and names the loop in the area title when dropping down the well. |
| `Run/LoopReportScreen.cs` | The "LOOP N CLEARED" screen back in Dirtmouth. |
| `Run/LoopStyle.cs` | Each loop wears one area's colours, light, particles and music. |
| `Run/RoomTweaks.cs` | Geo rocks made whole and the Mantis tribe's respect forgotten between loops; Salubra's laugh silenced outside her empty shop, Dung Defender's voice outside his arena when he isn't the guardian; Jinn's egg price. |
| `Hub/Letters.cs` | Cornifer's letters and Iselda reading them. |
| `Hub/ExchangeMenu.cs` | The charm exchange's screen, and the spot that opens it. |
| `Hub/ExchangeSites.cs` | Where the exchanges stand: the machine in the market, Divine's in her tent. |
| `Economy/CharmExchange.cs` | The charm exchange's rules: what can be given, what comes out, the fee. |
| `Hub/Market.cs` | The market in the City of Tears plaza (Ruins2_04) behind Jiji's door: cleared of enemies, then home to the rescued vendors' own rooms, and Jinn's. |
| `Hub/GrimmTent.cs` | Grimm's tent opens for the Brood only; anyone else is turned back at the door. |
| `Hub/Talk.cs` | Makes a figure talkable with our lines: its own npc_control when that works, otherwise a watcher that answers Up next to it. |
| `Hub/LostNpcs.cs` | Hub stage 2: who's lost in each loop, where, and rescuing them by talking. |
| `Safety/OffPathGuard.cs` | Turns back lifts and other door-less scene changes that would leave the loop. |
| `Hub/SlyShop.cs` | Sly's shop in Dirtmouth: a new stock of up to three items each return from the well. |
| `Hub/Stags.cs` | Stag stations: only the ones opened and reached in this loop, and none between loops. |
| `Hub/SceneScout.cs` | Logs where NPC-like objects sit: always in Fungus2_23 and in any NPC home room whose figure failed to preload; in every room with `LogSceneObjects`. |
| `Economy/EnemyGeo.cs` | Each enemy drops Geo once per loop. |
| `Rewards/BaseGameReplacements.cs` | At run start, base-game charms, mask shards, vessel fragments, notches and Pale Ore become 100 Geo pickups. |
| `Rewards/CacheItem.cs`, `Rewards/Caches.cs`, `Rewards/ChoiceCost.cs` | Caches: a pickup that scatters its options. Each option asks Yes/No before you take it; take one and the rest fade. |
| `Rewards/CharmPool.cs` | Which charms can be offered, by rarity tier and category. |
| `tools/chainfind.py` | The Python reference the generator was ported from. |
| `tools/lockkey.py` | Python reference for lock-and-key loops. |
| `tools/verify_port.py` | Checks the port's design choices (exits and pickup spots) and that every loop 1–8 can generate. |
| `tools/guardians.py` | Finds each guardian's arena routes in the logic; with `BUILD=1`, checks loops can be built into every route. |

## Settings

Global settings file (created on first launch, in the saves folder):

| Setting | Default | What it does |
| --- | --- | --- |
| `SteelSoul` | `true` | Deity Runs start as Steel Soul saves. Turn off for testing, so a death isn't the end of the save. |
| `LogTransitions` | `false` | Log every exit in each room you enter, after rewiring. |
| `LoopLength` | `15` | Main-path rooms per loop, counting the bottom of the well, not the guardian. |
| `FixedSeed` | `0` | Set a number to replay the same run. `0` picks a random seed for each run. |
| `ManyUnlocked` | `false` | The Many can be chosen on the blessing menu. Will be set by finishing a run. |
| `UnlockAllDeities` | `false` | For testing: unlock every deity, The Many included. |
| `TestRescueAll` | `false` | For testing: everyone counts as rescued, so all the figures stand in Dirtmouth (and nobody is lost in the loops). |
| `BlockOffPathTransitions` | `true` | During a loop, a scene change that doesn't use a door (a lift) and would leave the loop sends the Knight back into the room by the door they entered. Turn off to teleport with DebugMod or Benchwarp. |
| `ForceRescue` | `""` | For testing: the NPC lost in every loop, by id (`Salubra`, `LegEater`, `Nailsmith`, `Lemm`, `Mato`, `Sheo`, `Oro`, `Bretta`), instead of the run's order. |
| `LogSceneObjects` | `false` | For finding NPCs: logs the path of NPC-like objects in every room you enter, in any save. |
| `ChallengesIgnoreAbilities` | `false` | For testing: Dirtmouth's challenge exits open without the abilities they need. |
| `TestLeftFavor` | `false` | For testing: act as if the left challenge were cleared: the strength's cost floor drops to 0 (The Many: 2-notch charms cost 1; The Blade: parry stacks instead). |
| `DevMode` | `false` | Also in Options > Mods > Deity Run: the challenge courses open any time between descents, as often as you like, cleared or not, with or without their abilities; a cleared course's token comes back for the next try. |
| `TestRightFavor` | `false` | For testing: act as if the right challenge were cleared. Built so far: The Blade's blood meter, the Shell's riot shield, the Sage's lightning arts, the Brood's Mitosis, the Excess's damage per notch over. |
| `BladeParrySpeed`, `BladeParryMaxStacks` | `0.03`, `10` | The Blade's parry stacks: attack speed per stack (0.03 = 3%), and the most stacks. (0.8.5 swapped the favors' effects; a settings file from before is brought up to date once, through `SettingsVersion`. 0.8.4's `BladeParryDamage` is no longer read.) |
| `BladeBloodPerHit`, `BladeBloodDrain`, `BladeBloodMaxDamage` | `15`, `4`, `9` | The Blade's blood meter (out of 100): added per nail hit worth your own nail damage on a bleeding enemy at full soul (a harder hit adds more, in proportion), drained each second, and the nail damage a full meter adds (+1 per equal step of the meter). (0.8.1's `BladeBloodDrainPerSecond` is no longer read.) |
| `JinnEggGeo` | `450` | What Jinn pays for each Rancid Egg in the market (450 is the base game's). |
| `ShellBurstRadius`, `ShellBurstNailMultiple` | `5`, `2` | The Shell's Bursting Blue: how far each burst reaches (in units; the Knight is about 1.3 tall), and its damage in nail damages, per mask broken. |
| `SageArtSoul` | `33` | Soul each of the Sage's lightning nail arts costs (a spell's worth). |
| `SageArtCycloneRadius`, `SageArtCycloneDamage` | `4.5`, `15` | Cyclone Slash's lightning: the circle's radius (units) and damage. |
| `SageArtGreatRange`, `SageArtGreatAngle`, `SageArtGreatDamage` | `6`, `35`, `25` | Great Slash's cone: reach, half-angle (degrees), damage. |
| `SageArtDashRange`, `SageArtDashAngle`, `SageArtDashDamage` | `9`, `15`, `25` | Dash Slash's narrower, longer cone. |
| `BroodMitosisNames` | `"Knight Hatchling, Weaverling, Grimmchild"` | The Brood's Mitosis: names (or parts of names) of the companions that come in twos. |
| `ExcessDamagePerNotch` | `0.10` | The Excess's right favor: extra damage for each notch over the limit (0.10 = +10%). |
| `ExcessDamageMax` | `0` | The most that favor can add (1 = +100%); 0 for no limit. |
| `ScoutLightning` | `false` | (Off from 0.9.23; its job is done.) Logs the game's own lightning (Charged Lumaflies, Uumuu, the Baldur Shell's shield) wherever it's met, in any save, for the Sage's lightning arts. |
| `SageArtBoltClip`, `SageArtHitClip` | `"Crack"`, `"Zap"` | The game's clips the Sage's lightning is drawn with: each bolt is the Baldur Shell's crack stretched to its target; where it strikes, a Charged Lumafly's zap (then its "… End"). |
| `SageArtBoltThickness`, `SageArtZapScale`, `SageArtDrawnBolts` | `1`, `1`, `false` | The stretched crack's height (times its own), the zap's size, and whether the mod's own jagged line is drawn under each bolt too. |
| `ShellShieldRecharge`, `ShellShieldStun`, `ShellShieldReach`, `ShellShieldPush` | `8`, `1.5`, `2.5`, `1.5` | The Shell's riot shield: seconds to reform after a blow, seconds foes are stunned, how far in front of it they're stunned, and how far they're bashed back (units). |
| `ShellShieldHudLeft`, `ShellShieldHudTop` | `95`, `-255` | Where the riot shield's Dreamshield icon sits on screen, from the top-left in 1920×1080 units (the Blade's HUD spot; the two never show together). |
| `ShellBankMax` | `0` | The most lifeblood the Shell's Bloodbank can hold; 0 for no limit. |
| `SpellFirst` | `true` | Loop 1 opens with the Ancestral Mound (Vengeful Spirit) off the well's room's right exit, and the way on past the Elder Baldur in Crossroads_11_alt off its left exit. Loop 4 opens with Soul Master's arena (Desolate Dive) and the Sanctum's dive floors. |
| `HornetLeadsTheWay` | `true` | Loop 1 always passes Fungus1_02, where Hornet runs off, with a cloak-locked side branch behind the exit she takes. |
| `ExchangeMachineFee`, `ExchangeDivineFee` | `100`, `200` | Geo per trade at the market's charm exchange (2 for 1) and with Divine (1 for 1). |
| `ExchangeMachineValue`, `ExchangeDivineValue` | `0.75`, `1` | The notch cost a trade aims for: the base-game cost of the charms given, times this. |
| `ExchangeClassBias` | `1.5` | How much likelier your deity's own charms are to come out of a trade. |
| `ExchangeMachineSteps`, `ExchangeDivineSteps` | `6`, `4` | Where the exchanges stand: units in from the plaza's way in, and from Divine toward her tent's door. |
| `BladeHudLeft`, `BladeHudTop` | `95`, `-255` | Where the Blade's parry count starts, from the screen's top-left in a 1920×1080 layout (y negative is down); the blood glass sits below it. (Replace 0.8.1's `BladeHudX`/`BladeHudY`.) |
| `LoopStyles` | `true` | Each loop wears one area's colours, light, particles and music. Read at launch: off also skips preloading the 14 donor rooms. |
| `ForceLoopStyle` | `""` | For testing: every loop wears this area's style, by name (`"Greenpath"`, `"City of Tears"`, `"The Hive"`…). |
| `ForceGuardian` | `""` | For testing: a guardian id from `Generation/GuardianPool.cs` (e.g. `"Gruz_Mother"`) to meet at the end of every new loop, ignoring tiers and repeats, if it can be beaten with what you have. From the second loop on, it counts as already beaten: the way home is open and the reward appears at once. |

## Loop styles (0.8.2)

Each loop wears one area's **look and sound**: its colour grading, saturation, ambient light, the light around the Knight, its drifting particles (spores, dust, crystal glints), footstep sounds, music and ambience. Every room of the loop, branches and the guardian's room included, takes the same style; the walls and props are still each room's own. The style is drawn from the run's seed for each loop, never the same twice in a row, and named in the log as the loop starts (`Style: Greenpath`).

Styles: Forgotten Crossroads, Greenpath, Fungal Wastes, City of Tears, Royal Waterways, Fog Canyon, Deepnest, Crystal Peak, Queen's Gardens, Kingdom's Edge, Resting Grounds, Howling Cliffs, The Hive. Ancient Basin was one until 0.9.22, when it was dropped: its music is silent, and a loop with only its ambience felt uncanny (Basin rooms still appear from loop 10, wearing another area's style). At launch the log lists what each style plays (`Loop style music: Greenpath: <music> / <ambience>; …`), so another silent one can be spotted. Darkness isn't copied (some areas need a lantern), and neither is the map area, so the map and area names stay true. Rain, waterfalls and the like are objects in the rooms, not settings, so they don't come along.


**Rooms that change their own sound** (0.8.8): some rooms switch their music, ambience or colour as the Knight walks through them, with trigger regions, which put the room's own back over the loop's style. Under a style, those regions are switched off: components on a trigger named for music, ambience, a sound snapshot, colour or lighting, and state machines on a trigger that are there for the sound (named for it) and play music or change the sound. A battle's or boss's trigger is never touched, since it starts the fight too. The log names what was switched off (`Loop style: switched off …`) and anything else that changes the music (`… left on: …`). A room whose scene manager isn't where it's expected is looked through for one, and a room with none says so. If a room still reverts to its own style, its name in the log (`Loop style: <room> wears …` and the lines after it) is what to send.
## Areas by loop

| Loops | Rooms come from |
| --- | --- |
| 1–3 | Forgotten Crossroads, Greenpath, Fungal Wastes |
| 4–6 | + City of Tears, Royal Waterways, Fog Canyon |
| 7–9 | + Deepnest, Crystal Peak, Queen's Gardens, Kingdom's Edge |
| 10–12 | + Ancient Basin, Resting Grounds, Howling Cliffs |

A run is **12 loops** (from 0.8.0; 8 before). Areas, guardian tiers and charm rarities open three loops at a time.

Excluded everywhere: Deepnest_01 (collapsing floor) and the four toll rooms.

## Lock-and-key

- **The ability** sits at a pickup spot (where the base game has a charm, mask shard, relic and so on) in a main-path room anywhere from room 3 to two rooms before the guardian. You can reach it without the ability.
- **Rooms before it** can be crossed without it. The generator prefers rooms with an exit that only the ability opens: a **lock**.
- **Up to 2 locks** lead to a side branch of 1–2 rooms ending at a **cache: a mask shard or a vessel fragment**, your choice. Come back with the ability to open them.
- **Branches end in dead ends where they can** (from 0.8.0): a room whose only exit is the way in, so it's plain there's nothing further. Every dead end that fits is tried before a room whose other exits are sealed. The room data has 101 dead ends; about 25 are in the loops' areas, usable, and have a spot for a cache (the rest have only a grub, a lore tablet or nothing). The log says which kind each branch got.
- **Every branch can be walked out of again** (from 0.6.7): each branch room must lead back to the way it was entered with the ability, and the last one from the cache's own spot, not just from its doorway (a room dropped into from above may not climb back up). Locks are only placed in rooms you can walk back to from the ability's room, crossing each room in between backwards.
- **Rooms after it** may need it, and the generator prefers exits that do, so the ability matters right away.
- Rooms where the base game has an ability or spell are never used, so nothing comes free.
- **Lifts are shut** (from 0.6.8): ItemChanger's Elevator Pass module is on with no pass, as in a randomizer run with the pass randomized and not found, and the room logic is told so.
- **Hard spots**: a few pickup spots the room logic counts as reachable only with a trick are never used (`LoopPlacements.HardSpots`, with the reason for each). So far: the Greenpath seal over the acid in Fungus1_10.

### Ability schedule

| Loop | Ability |
| --- | --- |
| 1 | Vengeful Spirit at the start (the Ancestral Mound), then the Mothwing Cloak |
| 2 | One Claw half (random per run) |
| 3 | The other Claw half |
| 4 | Desolate Dive at the start (Soul Master's arena); nothing new after it |
| 5 | Crystal Heart or Isma's Tear (random per run) |
| 6 | Monarch Wings |
| 7 | The other of Crystal Heart and Isma's Tear |
| 8 | Howling Wraiths (the Sage gets Abyss Shriek) |
| 9 | Shade Cloak |
| 10, 11 | None: everything is found |
| 12 | None: the echo loop |

Loop 1 opens the same way every run (from 0.9.15, `SpellFirst`): the well's room's right exit leads to the Ancestral Mound, where the Snail Shaman gives Vengeful Spirit as in the base game (the Sage gets Shade Soul), and its left exit leads to Crossroads_11_alt, whose Elder Baldur only a spell gets past. From Crossroads_11_alt's left exit on, the loop is generated as usual, one room shorter so its length stays the same. Neither room turns up in any other loop.

Loop 4 opens the same way every run (from 0.9.16, also `SpellFirst`): the well's room's left exit leads into Soul Master's arena by its right side. Beating him gives Desolate Dive as in the base game (the Sage gets Descending Dark). Out the arena's upper left is the Sanctum room below it (Ruins1_32), whose floors only Dive breaks, and the loop is generated on from its lower right exit. The well's right exit is sealed. Soul Master is never a loop's guardian while this is on. With Dive in hand from the start, loop 4 has no new ability in the middle, so no locked branches.

Until 0.9.16 the room logic counted every spell cast as impossible (the logic asks whether there's soul for it), so quake floors never opened and Dive never made a locked branch. Casting now counts as possible once the Knight has a spell. Howling Wraiths opens almost nothing (one secret wall), so its loop usually has none. Loops with no new ability have no locked branches. Lumafly Lantern could go to Sly's shop.

## Rewards and charm offers

- **Base-game pickups:** at run start, every charm, mask shard, vessel fragment, charm notch and Pale Ore lying in a room becomes **100 Geo**. Shops and NPCs keep theirs (they get their own systems). Relics stay as they are.
- **Caches** hold a choice. Picking one up scatters its options beside you. Inspecting an option shows its name with a Yes/No prompt, so you can look at each before choosing; take one and the rest fade. Leave without choosing and they're waiting when you come back. The choice is saved, so reloading can't reroll it.
- **Charm shrine:** one per loop, at a pickup spot on the main path, offering **3 charms** from the loop's rarity tiers (Common from loop 1, Uncommon from 4, Rare from 7).
- **Guardian's reward:** a moment after the guardian falls, one pickup appears in the middle of the arena's floor (from 0.9.17; beside you if the mod can't find a floor there): **+1 charm notch** (odd loops and the echo, loop 12; the Excess only loops 1, 5, 9 and 12), **Grimmchild grows** (loops 2 and 4) or **Pale Ore** (loops 6, 8 and 10, for the Nailsmith once he's built), plus the **Guardian's Offer**, **3 charms, one rarity tier higher**, with at least one from that higher tier. Grimmchild levels earned before you find it apply when you do (level 2 when found, +1 for each of loops 2 and 4's guardians, so 4 by loop 4). If you leave without the pickup, or the mod misses the fall, it's waiting at the well in Dirtmouth.
- **A loop's loot is that loop's** (from 0.6.9): a charm shrine or hidden cache left unopened is gone when the loop ends. A cache already opened keeps its scattered options.
- **Spots refresh until spent** (from 0.8.7): a pickup spot whose shrine or cache was left unopened is free again, so a later loop can put a new shrine or cache there. Once a shrine or cache there is opened, or the loop's ability lay there, the spot is spent for the rest of the run. (Before 0.8.7 every spot a loop used was off limits for good; a run started earlier keeps that for the loops it already played.)
- **No repeats:** charms you own aren't offered, and the shrine and guardian never offer the same charm in a loop.
- **Charm exchanges** (from 0.8.7). Trade charms you own for one you don't:
  - **The machine**, in the market once the plaza is clear, a few steps in from the way in (the Crossroads lift's toll machine): any **2 charms for 1**, 100 Geo.
  - **Divine**, in her tent when the Troupe is in town (a floating charm a few steps from her): **1 for 1**, 200 Geo. Her own conversation and fragile charms are left as they are.
  - Up next to either opens a screen of your charms: arrows to move, Jump to choose, Attack to leave; with enough chosen, Exchange. Worn charms can be given (they come off). Wayward Compass, Kingsoul and Grimmchild can't.
  - What comes out is a charm from the offer pool you don't own (never one you just gave), leaning toward the **base-game notch cost** of what went in: the machine aims for three quarters of the two charms' total, Divine for the same cost. So two 3-notch charms lean toward a 4- or 5-notch one, and two 1-notch charms toward a 1- or 2-notch one. Your deity's charms are 1.5 times likelier. The draw is fixed by the run and the trades made, so reloading doesn't reroll it.
- Not in the pool: Wayward Compass, Dream Wielder, Void Heart, and Carefree Melody (ItemChanger has no item for it). Grimmchild is offered at its attacking level (2).

## Blessings

The deity is chosen on the blessing menu (see Starting a run) and takes effect in the first room.

| Deity | Strength | Weakness |
| --- | --- | --- |
| The Blade | Nail charms cost 1 less (min 1) | Spell and soul charms +1 |
| The Sage | Spell and soul charms cost 1 less (min 1); **every spell arrives fully upgraded** (Vengeful Spirit as Shade Soul, Desolate Dive as Descending Dark, Howling Wraiths as Abyss Shriek; from 0.8.5) | Nail charms +1 |
| The Shell | Defense charms cost 1 less (min 1); **Bloodbank** (from 0.8.6): wild lifeblood you bring home is kept, topped up at every bench | Nail charms +1, nail upgrades +50% (applies once the Nailsmith exists) |
| The Brood | Brood charms cost 1 less (min 1); starts with **Grimmchild, free** (0 notches), which brings the Grimm Troupe and Divine to Dirtmouth | Mobility charms +1 |
| The Excess | Overcharming doesn't double damage taken; **take 2 charms** from every shrine and guardian offer (from 0.9.23) | Guardians give **half the notches**: loops 1, 5, 9 and the echo, 4 in a run instead of 7 (loops 3, 7 and 11 give Pale Ore instead). Before 0.9.23: offers showed 2 choices instead of 3 |
| The Many (locked) | 1-notch charms cost 0 | Charms costing 3+ cost 1 more |
| Go Alone | — | — |

Every run also starts with **Wayward Compass**, free (0 notches). Costs are based on the base game's, recorded when the deity is chosen, so they never stack.

**Favors** come from the challenge courses: the left course's (most deities: the strength's cost floor drops to 0) and the right course's (a signature effect). Built so far beyond the cost floors: The Blade's two and the Shell's right.

**Perks on the Blessing page** (from 0.9.0): three rows between the card and the rules, each an icon with its text beside it. The first rows are the deity's innate perks, one or two (the Shell has two: Bloodbank and Bloodburst; the Sage its grown spells, the Brood its Grimmchild; the cost change where that's all there is). Then the left challenge's favor and the right's: each shows a padlock and "not yet cleared" until earned. Clearing a challenge brings the Knight home and then opens the inventory straight to this page, where the padlock swells and fades, the perk's icon pops in and its text fades up. The icons are placeholders, game charms that fit each perk (the Shell: Lifeblood Core, Thorns of Agony, Stalwart Shell, Dreamshield). Go Alone has no perks. The rules on the right no longer repeat the favors. The card is smaller from 0.9.1 (400 px tall, was 560), leaving more room for the run's progress under it.

- **The Blade, left: parry stacks** (from 0.8.0; speed from 0.8.5). Each parry (your nail clashing with an enemy's) makes nail attacks **3% faster**, up to **10 stacks** (+30%). Taking damage keeps them; healing with **Focus** or resting at a **bench** clears them, and so does quitting. The bonus adds to Quick Slash's (it doesn't multiply it), and the swing's animation and the slash effect play faster by the same amount; swings mashed back to back are timed and logged every 10. Shown as "+12% speed" under the nail's damage. (0.8.0–0.8.4: each stack added nail damage; the speed was the blood meter's.) Replaces the Blade's cost floor: nail charms still cost at least 1.
- **The Blade, right: blood meter** (from 0.8.0; damage from 0.8.5). While your soul is full (reserve vessels too), each nail hit that lands on an enemy that **bleeds** (the game's orange or pale hit effects; not armoured enemies' sparks) adds blood to a meter of 100: 15 for a hit worth your own nail damage, more for a harder one in proportion (Fury, Strength, nail arts; not the meter's own bonus, so a full meter doesn't refill itself faster), so extra damage never means less blood (a killing blow counts in full), which drains 4 a second. **The fuller the meter, the harder the nail hits: +1 nail damage for each ninth, +9 when full.** Shown under the top-left panel as the Knight's nail standing upright (the inventory's picture, at its current upgrade) with "5 + 4" beside it: the nail's own damage in white, the blood bonus in a colour that runs from white through gold and orange to red at +9; the line grows with the bonus, swells as it steps up and glows at the top. Below it, a vertical glass that fills from the bottom, marked at each step of the bonus (longer every third). (0.8.0–0.8.4: +15% attack speed at 75, +30% above 90.) Whether an enemy bleeds comes from its hit-effect component, by class name: `InfectedEnemyEffects` (husks, sentries, flies) and the `EnemyHitEffects…` infected and uninfected kinds bleed; armoured, shade and ghost ones don't. Each enemy's is logged once.
- **The Shell's Bloodbank** (its own, from 0.8.6). Lifeblood picked up in the wild during a loop (cocoons, mostly) that's still on the Knight when they come home is added to a bank, kept for the run. Every bench sit tops the Knight's lifeblood up to what the charms give (Lifeblood Heart 2, Lifeblood Core 4, Joni's Blessing) plus the bank, like a charm-free Lifeblood Core that grows each loop you bring masks home. Hits take wild masks first, so only the ones that survive the trip count. Wild masks also survive a bench in the middle of a loop (the game would wipe them), but are only banked once home. The masks are added the way a cocoon adds them (the HUD's own "ADD BLUE HEALTH"); if the HUD doesn't take them, the log says so and they're set directly.
- **The Shell's Bloodburst** (its own from 0.9.1; the right favor "Bursting Blue" in 0.8.6–0.9.0). Each lifeblood mask that breaks bursts in a pale blue ring, hurting every enemy within 5 units for twice your nail damage (as a spell hit). Two masks at once, twice the damage. A big blue porcupine. 
- **The Sage, right: lightning nail arts** (from 0.9.18; it replaced 0.9.14's chain lightning off Vengeful Spirit). As a nail art starts, if you have 33 soul it's spent and the art casts lightning: **Cyclone Slash** strikes every enemy within 4.5 units around you (wider than the spin), **Great Slash** a cone in front (6 units, 35° either side), **Dash Slash** a narrower, longer cone (9 units, 15°). 15, 25 and 25 damage, as spell damage; not through walls. Without the soul, the art is just the art. An art is seen starting when its attack object on the Knight turns on (logged at the first room). The look is the game's own (from 0.9.20): each bolt is the Baldur Shell's crack (from the charm's shield on the Knight) stretched from you to where it lands; where it strikes an enemy, a Charged Lumafly's zap plays with a burst of its electric particles, and its zap sound. The lumafly is preloaded from Uumuu's room. If any of it can't be found, drawn bolts and flashes stand in (logged). 
- **The Brood, right: Mitosis** (from 0.9.21). Double the hatchlings, double the fun: every companion a charm brings comes in twos. Each Glowing Womb hatchling, each Weaversong weaverling and Grimmchild gets a twin the moment it appears, a copy that behaves just as it does. A hatchling's twin costs no soul and lives and bursts on its own; a weaverling's or Grimmchild's twin follows its original about and goes when it goes (charm taken off). Companions are recognised by name (logged once each: `Brood: Mitosis twins …`); anything hatchling-, weaver- or Grimm-like left alone is logged too, in case the game names one differently.
- **The Shell, right: riot shield** (from 0.9.4). **Hold Dream Nail** (Y on a pad; not together with Up, which is the Dream Gate return) to brace: the Knight stands still in the Focus pose and the shield assembles from its petals in front of them at arm's length; letting go, it scatters again. It isn't worn otherwise (from 0.9.9). Anything that would hurt the Knight touching the braced shield (an enemy or a projectile), or a blow from in front that gets through, is taken by the shield, not the Knight: it strikes (the Dreamshield's own attack animation and sound), every enemy just in front of it (within 2.5 units) is bashed back 1.5 units (stopping short of walls) and stunned for a second and a half on a single frame (an opening to strike back; while held they're harmless, attack and all), and the shield breaks away like the Dreamshield and is ready again 8 seconds later. Until it's back, there's nothing to brace behind. Its readiness shows under the soul vessel as the Dreamshield charm's icon: bright when ready, dimmed with the seconds left while it recharges, with a swell and the Dreamshield's reform sound when it's back. Braced, it's drawn in front of the Knight but behind foreground scenery, with a warm glow behind it that breathes with the Focus pose and flares on a blow, and streaks of light blowing back off it past the Knight (from 0.9.12). Blows from behind and hazards (spikes, acid) aren't blocked. The look is the game's own Dreamshield, copied from the spawner the Knight carries, with its own behaviour taken out; if it can't be found, the Dreamshield charm's picture stands in (logged). If the Knight has the Dream Nail, holding the button may also start charging it.
- **The Excess: more charms than you can wear** (from 0.9.23). Every charm shrine and Guardian's Offer shows its usual 3 charms, and the Excess takes **two**: the first leaves the others standing (`Chose … (1 of 2; the rest stay)`), the second makes the last fade. Guardians give only 4 notches in a run, so the bag always outgrows the notches, and overcharming (free of its double damage) is how you get by. Wear your dearest charm last: with one notch free, Kingsoul takes you 4 over. Hidden caches (mask shard or vessel fragment) are still one pick.
- **The Excess, right: excess pays** (from 0.9.23; was a flat +25% while overcharmed, never built). **+10% damage for every notch you're over the limit**, on everything the Knight hits: nail, nail arts, spells, Grubberfly's beams, Sharp Shadow, and what charms send out (hatchlings, weaverlings, Grimmchild's fireballs, Spore Shroom's and Defender's Crest's clouds, the Dreamshield). 4 over is +40%. Logged when the amount changes (`Excess: 3 notches over the limit, +30% damage`).
- **The Brood's Grimm fight:** only the Brood can enter Grimm's tent. Starting with Grimmchild leaves Troupe Master Grimm ready to fight from the start; beating him raises Grimmchild to level 3 early. Any other deity that takes Grimmchild from an offer brings the Troupe too, but the tent flap is tied shut.

## The Dirtmouth hub (in progress)

Built in stages, each tested before the next:

1. **Figures** (done): the rescuable NPCs are loaded from their home rooms (Lemm with his counter), and rescued ones stand on the street left of the bench. Their own state machines are off, so they idle in place.
2. **Rescues in rooms** (done): one NPC is lost per loop, in the order shuffled from the run's seed (eight NPCs, eight loops). They stand a few units inside the side door of a main-path room past the loop's first third, facing it. Talking to them (their own Listen prompt) plays a few lines in the dialogue box; they fade away and are in Dirtmouth from then on. Rescuing Bretta in her own base-game room, if it turns up in a loop, counts too. The Blessing page lists who's been sent home, and says when someone is lost in the current descent.
3. **The market** (built): Jiji's door in Dirtmouth (unlocked in a Deity Run) leads to the City of Tears plaza, Ruins2_04, full of its usual enemies. Once every one is dead, the plaza is the market for good: its enemies stay gone, and each rescued vendor trades from their own base-game room behind one of its doors, so their real shops and upgrades work as built. A vendor's door stays shut until they're rescued; until the plaza is cleared, rescued vendors wait on Dirtmouth's street.

   While clearing, the last three enemies are counted at the top right of the screen ("3 enemies left", then 2, then 1); the count goes when the plaza falls quiet or you leave. The "plaza falls quiet" message waits for the last death to play out and the Knight to be standing still on the ground; if it's missed anyway, the next arrival in the plaza says it. Enemies whose bodies vanish when they die count as killed (before 0.9.17 one of them stopped the count, so the plaza only opened on the next visit).

   Enemies killed while clearing stay dead (by name, in the save), so leaving, reloading or saving and quitting halfway doesn't bring them back to farm. Some doors open by their own scripts (the Pleasure House door, and Jiji's door, which Steel Soul points at Jinn's room), so every trip out of Dirtmouth and the plaza is checked as it starts: Jiji's door goes to the plaza, an open vendor door to their room, and a shut one back into the plaza at that door with a short message. In the market, as in loops, a sealed exit puts you back on the last ground you stood on.

   | Plaza exit | Leads to |
   | --- | --- |
   | left2 | Dirtmouth, Jiji's door (the lower way in; left1 sits high and needs claws) |
   | door_Ruin_House_01 | Salubra, Room_Charm_Shop |
   | door_Ruin_House_02 | Leg Eater, Fungus2_26 |
   | door_Ruin_House_03 | the Nailsmith, Room_nailsmith |
   | door_Ruin_Elevator (the Pleasure House door) | Lemm, Ruins1_05b: you drop in from its top exit beside his shop, since the lever door between the shop and the street opens from the shop side. Its top and street-level left exits lead back to the plaza; the rest are sealed. |
   | right2 | Jinn, Room_Jinn (from 0.8.5): no rescue needed, open as soon as the plaza is clear. She buys Rancid Eggs (`JinnEggGeo` each). In Steel Soul she lives in Jiji's hut, whose door now leads to the plaza, so she moved in here. |
   | right1 | (the Grubfather, Crossroads_38, with stage 5) sealed for now |
   | left1 | sealed |

   None of these rooms appear in loops any more.
4. **Shops** (in progress):
   - **Sly** (built): in his Dirtmouth shop from the start, no rescue needed. Each visit (before loop 1 and between loops) he shows up to 3 items: the first three still available from that visit's list, drawn at the start of the run from the charms the coming loop could offer (same rarity tiers as the shrines; never Grimmchild or Sharp Shadow), a mask shard and a vessel fragment. Owned charms drop out and the next on the list takes their place; unbought items are gone when you go back down the well. His base-game stock (and the key stock) is removed. Placeholder prices: common charm 150, uncommon 300, rare 500, mask shard 300, vessel fragment 250.
   - **Salubra** (next): charm notches at rising prices, plus one charm from your deity's strength category that changes each loop.
   - **Leg Eater** (next): his fragile charms.
   - **Nailsmith** (with stage 5): nail upgrades for Geo and Pale Ore, as in the base game (the Shell pays 50% more Geo). Pale Ore comes from the Grubfather, as planned from the start, so the Nailsmith is built alongside him.
5. **Nailmasters, Lemm and Bretta**: a rescued Nailmaster teaches their art on the spot, free; Lemm buys relics for far less; Bretta's rescue.
6. **The Grubfather and grubs**: grubs freed in loop rooms count toward the Grubfather's rewards, and his rewards are where Pale Ore comes from (6 in a run for a fully upgraded nail). Thresholds to be set from how many grubs a run actually passes.
7. **Stags** (built, 0.6.9): during a loop the stag runs between Dirtmouth and the stations you've opened in that loop's own rooms and reached in that loop, so a ride home and back, never a shortcut. Between loops (after a loop ends, until you drop down the well) every station is shut. Opening a station costs its usual fee. Something more may be done with this later.
8. **Cornifer's letters** (built): Cornifer, met in a loop, sells a letter (60 Geo) instead of his map. It carries news of the next loop, who's lost and where, in the secret Lover's Language only he and Iselda know. Back in Dirtmouth, walking up to Iselda in her shop, she reads it out: who, the area, and which room past the well. The next loop is generated then and kept, so the news is true (it's generated again only if your abilities changed since). One letter is read per loop; extras wait. The Blessing page keeps the news. Iselda doesn't sell maps in a Deity Run: talking to her (Up) repeats the news she last read, or tells you to bring her one of Cornifer's letters.

## Challenge courses (0.7.0: mechanics, with a basic test pair)

Dirtmouth's left and right exits lead to optional hand-built courses, run between descents. Clearing one grants the deity's favor on that side (see Blessings); Go Alone gets nothing but the clear. Each deity is meant to get its own pair, built to show off its strength; until they're designed, every deity has the same test pair.

| | Left | Right |
| --- | --- | --- |
| Needs | Mantis Claw (both halves) | Mantis Claw, Crystal Heart, Monarch Wings |
| Attempts | One between descents | As many as you like |
| Death | Spits you out into Dirtmouth; the run goes on | Real (White Palace rules) |
| Test course | Deepnest_East_06 (left1 to right1), then Fungus2_17 from left1 to the token at the Wanderer's Journal above Mantis Village | Waterways_04b (right2 to left1), then Mines_30 from left1 to the token at the King's Idol |
| Safe spot (test) | Fungus2_17's way in | Mines_30's way in |

- **One straight run.** Each room's onward exit and its way back are open; everything else is sealed. Taking the token at the end clears it, grants the favor and sends you home. Walking back out to Dirtmouth gives up the attempt.
- **Save and Quit** ends an attempt and wakes you at the Dirtmouth bench. On the left course it's allowed anywhere. On the right course it's only allowed on a **safe spot** (on the ground within 5 units of its arrival point, or anywhere in a safe room): elsewhere the pause menu's Quit is greyed out. The game saves as an attempt begins.
- **The coward's way out:** closing the game mid-course on the right (Alt+F4, or anything that isn't Save and Quit) still wakes you at the Dirtmouth bench, but Elderbug knows. He can't prove it, and he isn't angry. The run's nightmare count (on the Blessing page) goes up. Closing the game on the left course is let go.
- A bench sat on mid-course doesn't count: you always wake in Dirtmouth.
- Course rooms are never used by loops, and course tokens' spots are never used for loop rewards.
- Closed with a reason when: you're mid-loop (a stag ride home), the favor is already yours, the left course was tried this loop, or abilities are missing.

### Dev mode (0.7.1)

Options > Mods > Deity Run, from the title screen or the pause menu. The menu has no plain buttons, so a button is an option switched from "—" to its action: it acts as you switch it.

| Option | What it does |
| --- | --- |
| Dev mode | Courses open any time between descents (not mid-loop), as often as you like, cleared or not. They still need their abilities (from 0.8.2): use "Give course abilities", or `ChallengesIgnoreAbilities` to skip the check. A cleared course's token comes back for the next try. No deaths on either course: a fatal blow sends you home. Saved in the global settings, so it stays on across saves. |
| Reset challenge rewards | On the loaded save: takes back both favors, puts both tokens back, forgets the left course's attempt this loop, and zeroes the attempt, clear and nightmare counts. Charm costs update in the next room. |
| Grant favors | Dev mode only, on the loaded save: Left, Right or Both favors, as if the course were cleared. "Reset challenge rewards" takes them back. |
| Give course abilities | Dev mode only, on the loaded save: Mothwing Cloak, Mantis Claw (both halves), Crystal Heart, Monarch Wings. Later loops are generated with them. |

## Secrets and Hornet's lead (0.9.0)

- **A secret is found**: the first time in a loop the Knight steps into a side branch's first room, the game's own secret sound plays (`secret_discovered_temp`, the one a hidden area makes) and "A secret is found" rises in the middle of the screen and fades. Once per branch per loop. The sound is the game's clip, found among the loaded ones the first time a room has it; until then the notice shows without it (logged).
- **Hornet leads the way**: loop 1 always passes Fungus1_02, where Hornet is first seen, before the loop's ability (the Mothwing Cloak), and the exit she runs off through (left1, which needs the cloak there) hides a side branch. The first lesson that side exits are worth coming back to. If twelve tries can't fit it, the loop is made without it (logged); `HornetLeadsTheWay` turns it off. It's skipped (logged) when the cloak isn't loop 1's new ability, or the Knight already has claw or wings (dev mode), since left1 wouldn't be locked.
- **Hornet in the rest of Greenpath**: she waits in several Greenpath rooms and runs off when the Knight comes in. Everywhere in Greenpath but Fungus1_02 (and the guardians' rooms, where her fight is), she's already gone: her appearance is switched off as the room loads and marked done in the save.

## Loop report

Back in Dirtmouth after a guardian falls, once the Knight lands: **LOOP N CLEARED**, a letter grade and score, and the loop's numbers (all for that loop only):

| Line | Measures |
| --- | --- |
| Time taken | From dropping down the well to arriving home (— if the game was reloaded mid-loop). |
| Geo collected | Every Geo picked up in the loop, before spending. |
| Secrets | Locked side branches whose cache was opened, of those in the loop. |
| Grubs rescued | Grubs freed this loop, of the grubs still in their jars in all the loop's rooms (visited or not) when it began. A room met again keeps its freed grubs freed, and they're left out of the total (from 0.6.10; the mod counts which room each grub was freed in, and for older saves reads the room's broken jars). |
| Rooms explored | The loop's rooms (main path and branches) entered at least once. |
| Damage taken | Masks lost, in how many hits. |
| Lost wanderer | Who was lost this loop and whether they were sent home. |

The grade, out of 100: exploration 20, secrets 20, grubs 15 (full marks for a part the loop doesn't have), rescue 10, damage 25 less 5 per mask lost, pace 10 at or under par (40 s per main-path room) falling to 0 at twice par. S 95+, A 85+, B 70+, C 55+, D below. Nothing reads the grade yet; the Blessing page lists the run's grades so far.

Dropping down the well, the area title that would read "Forgotten Crossroads" reads **Loop N of 8**.

## Guardians

Each loop ends at one guardian, drawn by the run's seed from the loop's tier. A guardian never repeats within a run, and is only drawn if it can be beaten (and left) with what you'll have by the end of the loop. The log names it when the loop starts.

| Tier | Loops | Guardians |
| --- | --- | --- |
| I | 1–3 | False Knight, Hornet Protector, Gruz Mother, Brooding Mawlek, Massive Moss Charger |
| II | 4–6 | Mantis Lords, Dung Defender, Crystal Guardian, Flukemarm |
| III | 7–9 | Soul Master, Broken Vessel, Nosk, Hive Knight |
| IV | 10–11 (and 12 for now) | Watcher Knights, Traitor Lord, Hornet Sentinel, Enraged Guardian (only if Crystal Guardian fell earlier), The Collector |

Two kinds of arena:

- **Fight-gated** (False Knight, Hornet ×2, Brooding Mawlek, Mantis Lords, Dung Defender, Soul Master, Broken Vessel, Watcher Knights, Traitor Lord): the arena itself keeps the far exit shut until the fight is won, and that exit leads home.
- **Dead end or open room** (Gruz Mother, Massive Moss Charger, Crystal Guardian, Flukemarm, Nosk, Hive Knight, Enraged Guardian, The Collector): every other exit is sealed, and the way you came in leads back into the loop until the guardian falls. Then it leads home.

**Once a guardian falls, every exit of its room leads home** (from 0.8.2), sealed ones included, not only the planned one: Gruz Mother's way in was a drop that needs the right claw to climb back up. Battle gates wait for the rest of the battle; Gruz Mother's also wait for her hatchlings to burst out (up to 20 s) before waiting for them to die. This needs the mod to **see** the fall: a game flag turning on, or the boss object dying. Every death in an arena is logged, so if one is missed the log shows the name to add.

Loop 12's echo guardians aren't built yet; it draws from tier IV. Each tier has 4–5 guardians for its 3 loops; if none left in a tier can be beaten with what you have, an earlier tier's unfought guardian stands in.

## Economy rules

- **Each enemy drops Geo once per loop.** Enemies that respawn when you re-enter a room, or after a bench rest or reload, die normally but drop nothing the second time. Summoned enemies (like King Vengefly's vengeflies) share a name, so only the first of each kind in a room pays.
- **A loop is all or nothing.** Quitting after resting at a bench inside the loop resumes there. Loading anywhere outside the loop, usually the Dirtmouth bench, abandons it: the Geo earned in it is taken back, and the next drop down the well replays the **same** loop, so abandoning can't reroll a bad one.

## Testing and history

- [docs/TESTING.md](docs/TESTING.md): what to try for each feature and the log lines to expect.
- [docs/PLAYTEST_LOG.md](docs/PLAYTEST_LOG.md): every played build, what worked, what broke and what changed next.

## Known slice limits

- **Sealed exits are hazard respawns.** Walls caused a softlock: the room logic assumes every exit leads somewhere, so an area you can only drop into may have a sealed exit as its only way out. If a hazard respawn ever puts you back somewhere stuck, the Dream Gate return gets you out. Visible rubble on side and top exits could come later.
- **The Dream Gate return has no visual effect yet** while you hold the buttons.
- **Conversations start where the Knight stands** (from 0.9.0): figures no longer walk the Knight to them first (that walk once went off a ledge during a Nailmaster's rescue). The Knight still turns to face them.
- **Cache options appear beside where you opened it**, kept away from nearby walls. In a tight spot they may bunch up; report any you can't reach.
- **Relics have nowhere to sell** until Lemm is rescued and the market is open.
- **Lost Lemm should now use his fountain pose** (whole, no counter): the scout found him in Ruins1_27 as `Antique Dealer Outside` (0.9.7, untested). If that preload fails, he falls back to standing behind his counter, and the log says so.
- **Abandoning a loop after picking up its ability** keeps the ability; the replay then has no new ability.
- **Saving and quitting mid-loop** wakes the Knight on Dirtmouth's bench (the loop is abandoned and replays), unless they rested at a bench in the loop. From 0.9.17 this also holds after fights where the game sets its own respawn spot (Soul Master's arena).
- **Defeat detection for dead-end and open-room guardians rests on flag and object names written from memory.** Fight-gated arenas don't need it to let you leave.
- **Some arenas still drop their base-game items:** Soul Master drops Desolate Dive. With `SpellFirst` on he opens loop 4 for exactly that; with it off he's a tier III guardian (loops 7–9), and you already have Dive from loop 4.
- **The Brood's Grimmchild leaves Grimm wanting a fight:** ItemChanger's Grimmchild counts the first flames as collected, so Troupe Master Grimm can be fought in his tent at any time, which raises Grimmchild to level 3 outside the guardian rewards.
- **Nothing ends the run after loop 12 yet:** the well keeps generating loops.
- **Base-game Geo from bosses stays,** including False Knight's chest. Part of economy calibration.
- **Loop 12 has no echo guardian yet;** it draws from tier IV.
- **Later loops still lean on early areas.** New areas are added to the pool rather than replacing old ones, so Crossroads supplies the most rooms even in loop 12. Weighting toward newer areas comes with the guardian pools, since guardians will sit in later areas too.

## Next milestones

1. **Dirtmouth hub**: in progress, see The Dirtmouth hub.
2. **Spells as loop rewards**: done. Vengeful Spirit opens loop 1 (0.9.15), Desolate Dive opens loop 4 (0.9.16), Howling Wraiths is loop 8's ability, and the Sage gets every spell fully upgraded.
3. **Challenges and favors**: course mechanics built (0.7.0) with a test pair; still to come: the hand-built course for each deity and side, diegetic safe-spot markers, the other deities' right favors (the Blade's, the Shell's, the Sage's, the Brood's and the Excess's are built), and the Excess's second overcharm (its left favor).
4. **Economy calibration** once a few more runs are logged.
5. **The Stag ride home**.
6. **Art pass**: deity portraits for the cards, and a more visual run-progress section on the Blessing page (kept as plain text for now).

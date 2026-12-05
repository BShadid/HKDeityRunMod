# Deity Run — test plan

What to try in game for each feature, and what the log should say. Numbered in the order they were added; a number left out was retired.

Start a **new save with the Deity Run button** (ItemChanger's profile and the run seed are created for new saves).
For easier testing, set `SteelSoul` to `false`.

| # | Step | Expected |
| --- | --- | --- |
| 0 | Choose an empty slot, then Deity Run | The blessing menu: The Blade in the center, its neighbours dimmed either side, the row wrapping at the edges. |
| 0a | Press right, then left, several times | The row slides one card per press, and the centered card's name, flavor and rules update. Clicking a side card brings it to the center. Flavor lines sit just above each rules box, and both rules lines sit inside it. No mod list at the top left. |
| 0a2 | Press down to the logo, or hover it | The cards fade back and a panel explains what a Deity Run is. Moving off it (or the mouse leaving it) brings the cards back. While the panel is up, clicking a card or Go Alone does nothing. |
| 0b | Center The Many | Padlock, "Locked", "Finish a run to unlock". Confirming does nothing. With `UnlockAllDeities`, it shows its rules and can be chosen. |
| 0c | Confirm The Blade | The game starts with the Knight sitting on the Dirtmouth bench, no opening or King's Pass. Log: `Starting a Deity Run: The Blade`, `New Deity Run: starting on the Dirtmouth bench`, then `Blessing: The Blade …` and the changed costs. |
| 0d | Back on the blessing menu | Returns to the play mode menu, and the mod list is back. |
| 0e | Choose Go Alone | Same start; log `Blessing: Go Alone`. No costs change except Wayward Compass (0). |
| 0f | Start a plain Steel Soul save | Nothing from the mod: no loop, the well works as normal, and no Blessing page in the inventory. |
| 0g | In a Deity Run, open the inventory and page across | A **Blessing** page: the deity's card on the left with the run's progress under it ("The well awaits" before the first descent), the name, flavor, rules and both favors (greyed, not yet cleared) on the right. Log at startup: `Blessing page added to the inventory`. |
| 0h | Open it mid-loop, and again after beating a guardian | "Descent N of 8" and "This descent ends at …"; afterwards the guardian is listed under "Guardians fallen", and notches from guardians are counted. |
| 1 | Enter Dirtmouth | Log: `Loaded room logic: … exits` and `Room logic ready (… ms)`, once. |
| 2 | Drop down the well | Log: `Generated loop 1 (run seed …) in … ms`, then `Loop 1 started`, then the chain, one link per line. |
| 3 | Climb back up the well | Hazard respawn: you reappear on safe ground in Crossroads_01. |
| 4 | Follow the chain to the guardian | Each exit leads where the logged chain says. Touching an unused exit is a hazard respawn, with no damage, back to the last solid ground you stood on. |
| 5 | Walk back one room partway | You return through the exit you came in by. |
| 6 | Save and quit mid-loop, then reload | Same rooms as before the reload (the chain is in the save file). |
| 7 | Finish the loop | Log: `Loop 1 complete: <time>, <rooms> rooms entered, net Geo <amount>`. |
| 8 | Drop down the well again | A **different** chain for loop 2, and a different tier I guardian. |
| 9 | New save with `FixedSeed` set, play loop 1 twice | Same chain both times. |
| 10 | Kill an enemy that respawns on room re-entry, leave and come back, kill it again | No Geo the second time. |
| 11 | Let King Vengefly (Fungus1_20_v02) summon vengeflies and kill several | Only the first vengefly drops Geo. |
| 12 | Mid-loop, without resting at a bench in the loop, save and quit, then reload | You wake at your last bench outside the loop. Log: `Loop N abandoned`. Your Geo is back to what it was at the loop's start. |
| 13 | Drop down the well after that | The same rooms as the abandoned loop. |
| 14 | Mid-loop, rest at a bench inside the loop, save and quit, reload | You resume there; the loop continues. |
| 15 | Start loop 1 | The log lists the main path with `<- Mothwing_Cloak at …` beside one room, then each locked branch with its rooms and reward spot. |
| 16 | Before reaching the Cloak, look for the locked exits | Each one listed is out of reach without dashing. |
| 17 | Pick up the Cloak | The ability's pickup pop-up appears; you can dash. |
| 18 | Go back and take each locked exit | It leads to the branch rooms. The reward spot holds a **Hidden Cache**. |
| 19 | Loops 2 and 3 | Each gives one Claw half (left or right). With one half, you can only cling to walls on that side. |
| 20 | In a room with no hazards, walk most of the way across, then touch an exit that isn't part of the loop | You reappear near where you were, not at the room's entrance. |
| 20c | Right after entering a room, drop or walk straight into an exit that isn't part of the loop, before standing anywhere else | Log: `Sealed exit: respawn at …`. You reappear on solid ground, never out of bounds, getting up off the ground; when the Knight is standing (about 1 s) you have control. From touching the exit until then you have no control at all, and nothing can hurt you. |
| 20e | Dive back into the same sealed exit as fast as you can, many times | Every time, a respawn. Never out of bounds. |
| 20d | If a respawn ever fails to hold (you fall straight back in without landing) | The second time within 4 s, you re-enter the room by the exit you came in by. Log: `Sealed-exit respawn didn't hold …` with the bad spot. Touching a sealed exit again after landing is an ordinary respawn. |
| 20b | Anywhere in a loop room except the guardian's arena, stand on the ground and hold Dream Nail + Up for 1.5 s | You re-enter the room through the exit you came in by. Log: `Dream Gate return: …`. Taking damage while holding cancels it. |
| 21 | Start a new save | Log: `Replaced … base-game charms, mask shards, vessel fragments, notches and Pale Ore with 100 Geo each`. |
| 22 | Pick up a base-game charm or mask shard spot in a loop room | 100 Geo instead. |
| 23 | Open a Hidden Cache | A mask shard and a vessel fragment appear beside you. Log: `Opened cache L1B0 …`. |
| 23b | Inspect one, then say No | A prompt names the item; saying No leaves it there. You can inspect the other too. |
| 26b | Inspect a charm at a shrine or guardian's offer | Its name shows its notch cost, e.g. `Mark of Pride [3]`. |
| 24 | Take one | The other fades. Log: `Chose …`. Leave and come back: it's gone for good. |
| 25 | Open a cache, leave the room without choosing, come back | Both options are still there. |
| 26 | Find the charm shrine (log: `Charm shrine in room N at …`) | Three common charms appear when you open it; take one. |
| 27 | Beat the guardian | Log: `<name> has fallen (…)`. A moment later one pickup appears beside you: a charm notch (odd loops) or Grimmchild Grows (even loops), then the Guardian's Offer: three charms, at least one a tier above the shrine's. |
| 28 | Loop 2 | A new shrine at a different spot; no charm you own or were offered in loop 2 appears twice. |
| 28b | Beat Hornet Protector | About 3 s after `has fallen`, the battle gates open. Log: `Opened the battle gates in Fungus1_04`. |
| 39 | After choosing The Blade | In the inventory, Wayward Compass is owned and costs 0; nail charms you pick up later show 1 less (e.g. `Mark of Pride [2]`), spell charms 1 more. |
| 40 | Drop down the well | Loop 1 starts as usual. |
| 41 | New save, choose The Excess, overcharm, take a hit | One mask lost, not two. Shrine and guardian offers show 2 charms. |
| 42 | Set `TestLeftFavor`, new save, choose The Sage | Grubsong costs 0. (The Blade's left favor is parry stacks, not a cost floor.) |
| 43 | Launch the game | Log, per NPC: `Hub: <name> preloaded from <room>/<object>` and a list of its parts and state machines, or `Hub: no figure for <name>`. Send these lines; the next stages are built from them. |
| 44 | Set `TestRescueAll`, start a Deity Run | The figures stand on the open street left of the bench, about 5 units apart, facing it; no figure sits sunk into the street. Dirtmouth's own Bretta, as in the base game, is either asleep in her house or on the bench. Log: `Hub: <name> sprite bottom … from the street` once per figure, `Hub: in Dirtmouth: …` and `Hub: Dirtmouth bench at …; objects near the street …`. A screenshot of the street helps place them. |
| 67 | Meet Cornifer in a loop | He sells Cornifer's Letter for 60 Geo, not a map. Log at the run's start: `Cornifer sells letters (60 Geo) at N spots`. |
| 68 | With a letter, between loops, walk up to Iselda in her shop | She reads it: who's lost next loop, the area, which room past the well. Log: `Letters: Iselda read the news for loop N: …`. The Blessing page shows it. Dropping down the well, the log says `using the layout generated early`, and the wanderer is where she said. |
| 64 | Enter Jiji's door in Dirtmouth | The City of Tears plaza at its lower left entrance, enemies and all; walking back out that way returns to Jiji's door, with only the Mothwing Cloak. Log: `Market: the plaza holds N enemies: …`. |
| 65 | Kill every enemy in the plaza | A message: the plaza falls quiet. Log: `Market: the plaza is clear …`. Rescued vendors' doors open; the others stay shut. Leaving and coming back: no enemies. If one can't be found, after a minute the log lists who's left and where. |
| 73 | With Lemm rescued and the plaza clear, enter the Pleasure House door | You drop into Lemm's room from above, by his shop. Open the lever door, walk out the street-level left exit: back at the Pleasure House door. |
| 74 | Before the plaza is cleared, try a shut door, then keep fighting | Back in the plaza at that door with the message; the plaza stays uncleared until the last enemy actually falls. |
| 69 | Before the plaza is cleared, try a vendor's door (the Pleasure House door especially) | Back in the plaza at that door: "The door won't budge…". Log: `Market: door_… is shut; on to Ruins2_04[door_…]`. |
| 70 | Kill some of the plaza's enemies, then leave (or save and quit) and come back | Only the ones still alive are there. Log: `Market: the plaza holds N enemies (M already fallen)`. |
| 96 | Pause, Options > Mods > Deity Run: Dev mode On, Give course abilities: Give | Log: `Dev mode on`, `Dev: gave …`. |
| 97 | Dev mode: run the left course twice in a row, and die on the right one | Both open every time; the token is back each run; the right course's fatal blow sends you home. |
| 98 | Reset challenge rewards: Reset | Log: `Dev: challenge rewards reset (favors, N token(s), …)`; the Blessing page shows both favors unearned. |
| 89 | Between descents, without the claw, walk out Dirtmouth's left exit | Back in Dirtmouth: "A sheer climb…". Log: `Challenge: the Left way is shut (…)`. (Or set `ChallengesIgnoreAbilities`.) |
| 90 | With both claw halves, walk out the left exit | Deepnest_East_06 from its left; only right1 (onward) and left1 (home) work. Log: `Challenge: Left attempt 1 begins…`, `saved at the start of the attempt`, `room 1 of 2`. |
| 91 | On the left course, take a fatal hit | No death: you come to in Dirtmouth with a message. Trying the left exit again: "You've had your try… after your next descent." |
| 92 | Next loop, run the left course to the journal spot and take the token | "The course is run…" with the deity's left favor; home to Dirtmouth; the Blessing page shows the left favor earned and its costs apply. |
| 93 | On the right course, pause off the safe spot, then on it | Quit greyed out off it, normal on it. Log: `pause menu button …` lines (once), `Quit greyed out (…)`, `on a safe spot`, `Quit restored`. |
| 94 | On the right course, Save and Quit on the safe spot, reload; on the left course, Save and Quit anywhere, reload | Wake at the Dirtmouth bench: "You rested, and made your way home." No nightmare. |
| 94b | On the right course, off the safe spot, close the game (Alt+F4), reload | Wake at the bench with one of Elderbug's lines; the Blessing page shows Nightmares: 1. |
| 95 | Run the right course and die | A real Steel Soul death. |
| 99 | Start a new run, open the Blessing page | "Descent 1 of 12". |
| 100 | Play to loop 4, and to loop 8 | Loop 4's log line `<- Desolate_Dive at …`; loop 8's `<- Abyss_Shriek at …`. Picking them up gives the spell (Abyss Shriek straight away, no Howling Wraiths). |
| 101 | Any loop with locked branches | Each branch line ends `(a dead end)` or `(other exits sealed)`. Expect mostly dead ends; send the log if they're rare. Generation time should stay a few milliseconds. |
| 102 | Loop 6's guardian | Its pickup is Pale Ore (loop 2 and 4's are Grimmchild grows). |
| 103 | Center The Brood on the blessing menu | Its rules show the Grimmchild line, all inside the box. |
| 104 | Start a run as The Brood | Grimmchild in the inventory at 0 notches; the Grimm Troupe's tents and Divine's in Dirtmouth. Log: `Blessing: the Brood's Grimmchild given (level 2); Troupe in town: True, Divine: True`. |
| 105 | Load a Brood run started before 0.8.0 | Grimmchild is given on the first room change, the same log line. |
| 106 | As The Brood, enter Grimm's tent and talk to him | He offers the fight. Win it: Grimmchild level 3. |
| 107 | As any other deity with Grimmchild from an offer, try Grimm's tent | Back out of the door: "The tent flap is tied shut…". Log: `Grimm's tent is the Brood's; turned away`. |
| 108 | The Blade, dev mode, "Grant favors: Left". Parry an enemy with a nail (Husk Sentry, Mantis Warrior, Hornet) | Log: `Blade: parry, 1 of 6 stacks (+2 nail damage)`; "Parry ×1 +2" under the masks. Enemies take 2 more per hit (DebugMod's enemy HP shows it). Stops at 6. |
| 109 | With stacks, take a hit; then Focus | The hit keeps them. Focusing clears them: `Blade: healed … in Spell Control state "…" (Focus)` and `… parry stacks cleared (healed with Focus)`. Send the state name if it says "not Focus" while focusing. |
| 110 | With stacks, sit at a bench | Cleared: `(rested at a bench)`. |
| 111 | "Grant favors: Right". Fill your soul, then keep hitting enemies | Log: `Blade: <enemy>'s hit effect is …: bleeds` (or doesn't). The bar fills only at full soul and only on bleeders, drains when you stop. At 75: `Blade: attack speed +15% …`, "+15%" beside the bar; above 90, +30%. Swings visibly faster. Note anything that looks wrong with the slash animation at speed. |
| 112 | Same with Quick Slash equipped | Faster still: the log's "with Quick Slash" cooldown is lower than without. |
| 113 | Pause, open the inventory, and load a non-Blade save | The bar hides while paused or in the inventory; another save's attack speed is normal. |
| 114 | Start a loop | Log: `Loop N started with … Style: <area>`, then `Loop style: copies …` once and `Loop style: <room> wears <area>` per room. Every room (the well's included) has that area's colours, particles and music. Send the "the game has no …" part if there is one. |
| 115 | Set `ForceLoopStyle` to `"Crystal Peak"`, then `"City of Tears"` | Pink crystal light and glints; then blue, with the City's music. Back in Dirtmouth it looks as always. |
| 116 | Break a geo rock in a loop; in a later loop, pass through that room again | The rock is whole. Log at the loop's end: `Geo rocks: N broken or chipped rocks made whole`. |
| 117 | Walk past Salubra's door in Crossroads_04 | No laugh. Log: `Salubra isn't home: silenced …`, or, if it wasn't found, a list of the room's state machines and audio: send it. |
| 118 | Beat Gruz Mother | Log: `Gruz Mother's brood appeared …s after the fall`, then `Gates in Crossroads_04 wait for the rest of the battle: Fly …`; the gates open after the last hatchling dies. |
| 119 | After any guardian, try each of its room's exits | Every one leads to Dirtmouth. Log: `<room>[<gate>] now leads to Town[bot1]` for each. |
| 120 | Dev mode on, one claw half only: try the left course | Refused: "A sheer climb…". With "Give course abilities" it opens. |
| 121 | Clear the plaza | "3 enemies left" at the top right, counting down; then, a second after the last falls, the quiet message. Log: `Market: saying the plaza is quiet …` and `Talk: message shown …`. If it doesn't show, send those lines. |
| 122 | In the plaza, try a shut vendor door, then every exit | Back in the plaza at that door with "The door won't budge"; then left2 still leads to Dirtmouth and the other exits are sealed. Log after the bounce: `Ruins2_04[left2] -> Town[door_jiji], trigger on`. |
| 126 | The Blade with the right favor: at 0%, at +15% and at +30%, mash attack at an enemy for 10+ swings each | Log: `Blade: 10 swings at +N%: X s apart on average, fastest Y s (cooldown Z s, base 0.410 s)`. The averages should fall as the bonus rises, close to the cooldown. Send these lines if +15% isn't faster than 0%. Also `Blade: swing animations kept in step …` once, naming the clips. |
| 127 | The Blade: look at the nail icon | No sliver at the nail's top right. |
| 129 | Beat the Mantis Lords, then go into the next loop | Log at the loop's end: `Mantis respect forgotten …`. Mantis warriors in later loops attack. |
| 130 | Clear the plaza (or load a save where it's clear), take the lower right exit (right2) | Jinn's room. Log: `Market: Ruins2_04[right2] led to …; now Room_Jinn[left1]`. Leaving her room puts you back in the plaza at right2. If the room has no left1, the log says `Room_Jinn has no left1; its exits are …`: send it. Before the plaza is clear, right2 is sealed. |
| 131 | Sell Jinn an egg with `JinnEggGeo` at 450, then set it to 200 and sell another | 450 Geo, then 200. Log for the second: `Jinn: eggs now sell for 200 Geo (…)`, or `Jinn: no price of 450 found …` with her numbers: send those. |
| 132 | In a loop whose guardian isn't Dung Defender, pass through Waterways_02 | No Dung Defender voice. Log: `Dung Defender isn't this loop's guardian: silenced …`, or `… but nothing to silence was found in Waterways_02; its state machines and audio: …`: send that list. In his own loop he still calls out. |
| 133 | The Sage: pick up Vengeful Spirit, Desolate Dive and Howling Wraiths | Shade Soul, Descending Dark and Abyss Shriek (the black spells). Log: `Sage: fireballLevel 1 -> 2 …`. Another deity gets loop 8's Howling Wraiths as the white Howling Wraiths. |
| 134 | Desolate Dive out of Dung Defender's arena's lower exit | Back in Dirtmouth: the loop report, then full control as soon as it closes. Log: `Control: restored after the loop report (spells: …)` if anything was still stuck. |
| 135 | The Blade, left favor: parry 10 times, then mash attack at an enemy | "+3% speed" after one parry up to "+30% speed"; the eleventh parry adds nothing. Log: `Blade: 10 swings at +30%: …` with the fastest around 0.315 s. Focus clears it. |
| 136 | The Blade, right favor: fill the glass on bleeding enemies | The nail shows "5 + 1" at a ninth full, up to "5 + 9" when full, and the marks on the glass line up with each step. Hits deal the bonus (an enemy dies sooner). |
| 137 | The Shell: break a lifeblood cocoon in a loop, keep the masks, finish the loop, sit at Dirtmouth's bench | Log: `Shell: wild lifeblood picked up …`, then at the loop's end `Shell: N wild lifeblood brought home; bank 0 -> N`, then at the bench `Shell: bench lifeblood … (charms 0, bank N)`. The blue masks are on the HUD after sitting. Sit again: still N. |
| 138 | The Shell: pick up lifeblood, take a hit or two, then finish the loop | Only the masks left count: the hits took the wild ones first. |
| 139 | The Shell with Lifeblood Core equipped and a bank of 2: sit at a bench | 6 blue masks. |
| 140 | The Shell with `TestRightFavor`: with lifeblood, get hit near enemies | A pale blue ring from the Knight; enemies in it take damage. Log: `Shell: 1 lifeblood burst for 10, N enemies within 5.0`. |
| 141 | The Sage: fill the soul vessel, then cast | Black tendrils grow out behind the Knight when the vessel is full, turning with the Knight and swaying, and draw back as soon as soul is spent. Log: `Sage: void tendrils made (9) … order 0, Knight at depth …` and, the first time, `Sage: tendrils out at full soul …`. If they're in front of the Knight, or missing, send those lines. (0.8.6 drew them behind the scenery.) |
| 142 | Start the game (any save) | Log: `Hub: lost Lemm preloaded from Ruins1_27/…` with his clips, or `Hub: no lost figure for Lemm in Ruins1_27 …` and `Hub: Ruins1_27/_NPCs holds: …`. Also `Hub: Lemm preloaded from Ruins1_05b/Relic Dealer (<library>: <clips>)`. Send these lines. If the fountain Lemm was found, a lost Lemm in a loop stands whole, without his counter. |
| 143 | Clear the plaza, walk in from Dirtmouth | The toll machine a few steps in; near it, "Up: charm exchange (2 for 1, 100 Geo)" at the top right. Log: `Exchange: the machine is Crossroads_49b/Toll Machine Lift` at start, `Exchange: the machine stands in Ruins2_04 at …`. If it floats or sinks, send the second line. |
| 144 | At the machine with 2+ charms and 100+ Geo: choose two, Exchange | The two are gone (off your charm screen too, if worn), 100 Geo spent, a charm you didn't have arrives and is shown. Log: `Exchange (Machine): gave … for … ; target …`. Without enough Geo: "Not enough Geo." and nothing changes. |
| 145 | With the Troupe in town, go into Divine's tent | A floating charm a few steps from Divine; Up there trades 1 for 1 (200 Geo). Talking to Divine herself still sells her fragile charms. Log: `Exchange: Divine (…) at …; her exchange at …`. If she isn't found, send the `Scout Grimm_Divine` line. |
| 147 | Any Deity Run save: load it | Log on the first room: `ItemChanger room fixes on: FixWatcherKnightConditionalLoad, HorizontalTransitionQuakeCancel, …` (and `this ItemChanger has no …` if any are missing). |
| 148 | Watcher Knights as the guardian, entering from the top | The fight starts as you walk in. Log: `Black Knight N died … (Ruins2_03_boss)` with `N of 6 down`, then `Watcher Knights has fallen …` after the sixth, or 3 seconds after the last one standing goes (`… seen falling, and none left standing`). Near the end, `Still standing in Watcher Knights's arena: …` every 10 seconds names any knight the mod still counts: send that line if the fight doesn't end. Dev mode's "End the guardian fight" (mod options) ends it by hand. |
| 151 | False Knight (or any guardian with a staggered or multi-phase fight: Soul Master, Broken Vessel) | The fight ends only when the guardian is really beaten: no reward after the first stagger. Log: `False Knight New died …` at each stagger (harmless), then `False Knight has fallen (flag …)`. |
| 149 | Desolate Dive out of Dung Defender's arena's lower exit | Back in Dirtmouth with full control at once (ItemChanger's HorizontalTransitionQuakeCancel), not only after the loop report. |
| 150 | Play loops and watch for a room whose music, ambience or colour reverts to its own | Log lines for that room: `Loop style: <room> wears …`, then `switched off …` or `left on …`, or `has no scene manager`. Send them with the room's name. |
| 146 | Leave a charm shrine unopened in a loop | Log at the loop's end: `Loot left behind is gone, and its spot is free again: …`. Opened ones: `Spots spent for the rest of the run: …`. A later loop may put a new shrine or cache at a freed spot. |
| 124 | The Blade, both favors: fill your soul (reserve vessels too), then hit a husk or sentry | Log: `Blade: <enemy>'s hit effect is InfectedEnemyEffects: bleeds`. The glass fills; at 75, "+15% speed". |
| 125 | Parry once, then several times | The upright nail with "5 + 2" beside it (5 white); the bonus number warms and the line grows with each stack. |
| 123 | The Blade with both favors (dev "Grant favors: Both"): parry several times, fill your soul and hit husks | Under the top-left panel: "Parry ×N" with the nail, getting hotter; below it the glass fills. Log: `Blade HUD: nail icon …` and `Blade: <enemy>'s hit effect is …: bleeds`. At 75: "+15% speed". |
| 87 | Beat Gruz Mother | The gates stay shut until her hatchlings are dead too. Log: `Gates in Crossroads_04 wait for the rest of the battle: Fly, Fly 1, …`. |
| 88 | Talk to Iselda after she reads a letter | No "Shop" prompt; she repeats the news. Log: `Letters: switched off Iselda's shop region (Shop Region)`. |
| 85 | Beat Hornet Sentinel | Her gates stay shut until you've talked to her and her walls drop. Log: `Gates in Deepnest_East_Hornet wait for the talk`, then `Opened the battle gates …`. |
| 86 | Start a loop through a room whose grub you freed in an earlier loop | Log: `Grubs: … (1 more in these rooms, freed in earlier loops)`; the report's total leaves it out. |
| 81 | Open a stag station in a loop room, ride home, ride back | Only that loop's stations reached this loop are listed; the loop carries on. |
| 82 | After the guardian, or before the drop, ring the Dirtmouth stag | No destinations. |
| 83 | Leave a shrine or cache unopened, finish the loop | Log: `Loot left behind is gone: DeityRun_Cache_L…`. A later loop through that room finds nothing there. |
| 84 | Find the loop's lost wanderer | They stand on the floor you walk in on. Log: `Lost X stands in …, N inside <door>, +0.0 from where the Knight comes in` (a warning if they had to stand lower). |
| 79 | Start a new run and ride a City lift (Ruins2_10b's, say) | It won't run. Log: `ItemChanger profile ready with TransitionFixes, ElevatorPass (no pass) and NotchCostUI`. |
| 80 | Clear the plaza mid-fight, buttons held | The Knight stops where it stands and the message shows within 1.5 seconds, in the plaza. |
| 78 | In a loop with a locked branch, take the ability, walk back to the branch's room and go through the lock | Every branch room can be left the way you came, including the cache room after opening the cache. |
| 75 | After Iselda reads a letter, talk to her again (Up) | She repeats the news; no shop. With no letter read, she asks for one. Log: `Letters: Iselda's shop closed …`. |
| 76 | Leave the plaza by its lower left way in | Dirtmouth, at Jiji's door. Log, one second after entering the plaza: each exit with where it leads, and `Market: left2 went to Abyss_01; on to Town[door_jiji]` if its TransitionPoint didn't do it. |
| 77 | Sit on a bench during a loop, finish the loop, then save and quit without sitting in Dirtmouth | Reloading wakes you on Dirtmouth's bench. |
| 71 | Clear the plaza while holding a direction | The Knight stops, and the message waits for you to let go; it stays up until you press a button. Same for Iselda's reading. |
| 72 | Touch one of the plaza's sealed exits | Back on the ground you last stood on, not the start of the room. Log: `Sealed exit <gate>: respawn at …`. |
| 66 | Enter a rescued vendor's door | Their own room and shop (stock not yet changed for the run). Leaving returns to the plaza at that door. Their figure no longer stands on Dirtmouth's street. |
| 62 | Drop down the well | The area title reads `Loop N of 8` instead of Forgotten Crossroads. |
| 63 | Clear a loop | Once you land in Dirtmouth: the report screen (LOOP N CLEARED, grade, the seven lines). Any button closes it after a moment. Log: `Loop N report: grade …`. The Blessing page adds `Grades: …`. |
| 61 | Walk past the loop's ability and beat the guardian | Back in Dirtmouth, the ability waits beside you, apart from the guardian's reward. Log: `Loop N's ability (…) was walked past; it followed you home`. |
| 58 | A fight-gated guardian (False Knight): reach its exit without the fight | The exit is sealed (hazard respawn) until the guardian falls; then it leads home. Coming home any other way without beating it: no reward (log: `Back home from loop N without beating its guardian: no reward`). |
| 59 | Open a cache near a ledge | Every option lands on the floor you stand on, squeezed closer if there's little room. |
| 60 | Talk to a lost NPC (Salubra especially) and to any figure in Dirtmouth | Lost: their lines, then they fade and are rescued. In town: a placeholder line. If a figure's own talk machine doesn't answer, Up still works (log: `Talk: <name>'s npc_control didn't answer …`). |
| 57 | Any loop | At the loop start, after the guardian line: `Grubs: N on the main path, M behind branches; K freed so far this run`. Send these from a full run to set the Grubfather's thresholds. |
| 54 | New Deity Run, enter Sly's shop before the first loop | Sly is there without being rescued, selling 3 items (common charms, maybe a mask shard or vessel fragment), none of his base-game stock. Log at the start: `Sly's stock for the run …`. |
| 55 | Buy one, leave and come back | The next item on the visit's list takes its place. |
| 56 | Finish a loop, visit Sly | A new set of 3; the unbought items from the last visit are gone. From loop 3 on, uncommon charms appear. |
| 51 | In a loop room with a lift that leads off the loop (Ruins2_10b, above King's Station), ride it | The room reloads and the Knight walks back in by the door they entered. Log: `Off-path: Ruins2_10b -> Ruins2_10[…] isn't part of the loop; back into Ruins2_10b[…]`. |
| 53 | `TestRescueAll` on, Grimm Troupe in town, visit Dirtmouth | Mato and Sheo stand right of the bench, facing it, between the shop doors; Oro stands alone on the left at -34.5, between Lemm's counter and the Troupe's red lantern; the street's left end is left to the Troupe. Log: `Hub: Troupe in town; Nailmasters' spots right of the bench: … Kept clear of: …`. |
| 52 | With the Grimm Troupe in town and Lemm rescued, visit Dirtmouth | Lemm's counter sits on the street; Elderbug isn't under it (log: `Hub: Elderbug stood among the figures …; moved back …` if he had to move). |
| 47 | `TestRescueAll` off, `LoopLength` 5, new Deity Run, drop down the well | Log at the loop start: `Lost this run, loop by loop: …` and `<name> is lost in room N, Scene[gate]`. In that room: `Lost <name> stands in …` and `Lost <name>'s npc_control is in state …`. They stand on the floor a few units inside the door, facing it. |
| 48 | Walk up to them | Their Listen prompt appears; pressing up turns the Knight to them and they speak in the dialogue box. Afterwards control returns, they fade away. Log: `Rescued <name>: they'll be in Dirtmouth`. The Blessing page: "Someone is lost in this descent" before, "Found and sent home: <name>" after. |
| 49 | Finish the loop | The rescued NPC stands at their Dirtmouth spot. |
| 50 | `ForceRescue` set to each id in turn (`Lemm` and `Bretta` especially) | Each stands and talks. Lemm comes with his counter; Bretta uses her dazed pose. If one won't talk, send the `npc_control is in state …` line. |
| 46 | Visit Lemm's shop (Ruins1_05b), in any save | Log: `Scout Ruins1_05b: drawn around Relic Dealer …` listing the props near him (his counter). |
| 45 | Visit Sheo's hut (Room_nailmaster_02) and the room where Bretta is lost in Fungal Wastes (Fungus2_23), in any save (no setting needed) | Log: `Scout <room>: …` with the paths of NPC-like objects. Send these lines. |
| 29 | Start any loop | Log: `Guardian: <name> in <room>, enter <gate>, leave …; reward: …`. |
| 30 | Set `ForceGuardian` to `"Gruz_Mother"`, new save, play loop 1 | The loop ends in Gruz Mother's room. Its other exits and doors are sealed; going back out the way you came leads into the last loop room. |
| 31 | Beat Gruz Mother | Log: `Gruz Mother has fallen (…)` and `Crossroads_04[<gate>] now leads to Town[bot1]`. The way you came in now takes you to Dirtmouth and ends the loop. |
| 32 | Repeat 30–31 with `"Massive_Moss_Charger"` | Same (confirmed in 0.0.14). |
| 33 | In any arena, beat the guardian and leave **without** taking the pickup | It's waiting at the well in Dirtmouth. Log: `… it followed you home`. |
| 34 | Beat a guardian, take the pickup, save and quit before leaving, reload | The loop is abandoned. Replaying it ends at the same guardian; the arena counts it as beaten (log: `already beaten earlier`), its exit leads home, and no second reward appears. |
| 35 | Watcher Knights (tier IV) | No flag tells the mod they fell, so the reward waits in Dirtmouth instead of the arena. |

### What to watch for

- **The generation time** in the log. Expect a few milliseconds; anything over 100 ms is worth reporting.
- **Rooms that can't be crossed** without abilities. Note the room and the exit from the logged chain. They go in `LoopPlans.Excluded`.
- **Getting stuck on a seal** right after entering a room through a top or bottom exit.
- **Geo just before the guardian**, to separate rooms' Geo from the guardian's.
- **`Guardian flag … isn't a PlayerData field`** warnings at startup: those flags were written from memory, so the boss's death has to carry them. Send me the list.
- **A dead-end guardian whose way home never opens.** Send the `… died in …'s arena` lines from the log; the boss name in them is the fix. The Dream Gate return doesn't work in arenas, so quit to the menu to get out (the loop is then abandoned).


# Borrowed Light: Road to 1.0

Dec 16, 2026 · @TCM

*Brought in on Dec 17, 2026 (0.9.223) from the Dec 16 doc; brought up to date on Dec 19, 2026 (0.9.282).*

Borrowed Light is at 0.9.282 with a full run playable end to end and its first real challenge course, the Shell's Shell in a Cell, nearly done; 1.0 needs the other deities' challenge courses, the last guardian, a Director, the Zealot tithes, tithe passes 2 and 3, the Rescue Jinn side quest, the art pass, and a listing in the mod installers.

## Content to finish

The biggest gap is the challenge courses: the favors are built, but only the Shell's hard course is a real course so far.

- [ ] Build the hand-made challenge courses, a medium and a hard one for each deity. Done so far: the Shell's hard course, Shell in a Cell (below); the rest still use the basic test pair
- [ ] Finish Shell in a Cell (0.9.261–0.9.281: the Black Egg antechamber, the jobbers, the Hollow Knight in the Bronze arena, Hornet's hold, the Pale Plancha knockout, the careless kill, the death without Hornet):
  - [ ] The poster (`bretta_0004_poster_02`): a big item card after the knockout, then hung in Dirtmouth and in the Market Plaza
  - [ ] The real reward, in place of the placeholder token
  - [ ] The Pure Vessel ending that a Plancha finish unlocks (not designed yet)
  - [ ] The long-term jobber list (the test list is a Gorgeous Husk, then a Cowardly and a Gluttonous Husk)
  - [ ] The Mask Maker's real lines (placeholders now)
- [ ] Build descent 12's echo guardian (it draws from the descent 10–11 pool for now)
- [ ] Finish the Dirtmouth hub (in progress)
- [ ] Add the Stag ride home
- [ ] Confirm the wandering folk's rooms are reached by descents and their talk is seen
- [ ] Finish tithe passes 2 and 3 (pass 2 so far: Uncontrolled, 0.9.233; Waste Not and Hollow remain). Pass 3 decides whether each blessing’s own tithe (such as Heavy Carapace) stays a tithe or moves to the difficulty setting, on its own screen apart from the Tithes menu. It also decides how the number of tithes switched on affects run statistics and rankings
- [ ] Weight later descents toward later areas, so Crossroads stops supplying the most rooms
- [ ] Show the record of past runs in game (it's saved but not shown)
- [ ] Design and build the “Rescue Jinn” side quest
- [ ] Design and build how Heavy Carapace's load affects room logic (traversal), now that the jump is kept full (confirmed for 1.0)
- [ ] Rethink Clash Ward (the Blade's Cyclone Slash art)
- [ ] Settle the Shell's Pocket Bench. Decided: its icon is the game's Witch's Eye sprite (to be found in the game files). Open:
  - [ ] A perk, or an item to buy
  - [ ] Its name ("Pocket Bench" is Claude's) and its opening sound (`dream_enter` now)
  - [ ] Claude's defaults to confirm: Dirtmouth's bench takes the Knight back only after they've stood up once; after the return the bench stays until the room is left; a visit under Hesitation fully heals at Dirtmouth's bench (this matters for Zealot)
  - [ ] Its row and icon on the Blessing page (the page shows two innate perks)
- [ ] Design an alternative ending for the Blade that pays off its hidden rewards: the Passing Cut finisher's Japanese descent report (the "...weeb." stamp) and a fully golden nail from untouched guardians, neither of which has a payoff yet. Open: how

Open question: which of these are 1.0 and which can ship in 1.1? The Rescue Jinn side quest and tithe pass 3 are confirmed for 1.0. I'd also treat the challenge courses and descent 12 as must-haves, since a run feels unfinished without them.

### Difficulty

Today, generation is pure randomness inside a few fixed rules; 1.0 replaces that with a Director and adds a third difficulty level.

- [ ] **Design the Director:** what it watches (such as health, time per descent and deaths in challenges) and what it may change (such as foes, room choice and rewards), so runs stay challenging but fair
- [ ] **Build the Director** and replace the pure-random choices it covers
- [ ] **Design the Zealot tithe for each blessing,** the third and hardest difficulty level (the Blade's is set: lifeblood masks can't build up; it keeps Hesitation's benches that don't mend)
- [ ] **Build the Zealot tithes**, one for each of the five blessings in 1.0, and decide whether Go Alone gets one

## Stability

A 1.0 needs one clean run start to finish on each deity, with nothing that soft-locks or breaks a save.

**Numbers waiting on you**

- [ ] The Sage's tuning (new defaults for `SageArtSoul`, `SageCloakCharges`, `SageCloakSoul` and the rest)
- [ ] The Lifeseed Graft's numbers (the spec's starting values are in)
- [ ] Deep Cut's cap (60% now; about 40% suggested) and whether Hesitation deters enough
- [ ] The Excess's loop rewards, now that charm copies are final (tokens replace Pale Ore on descents 3, 7 and 11)

**Untested in play**

- [ ] Win and lose the Pure Vessel finale, and check the save afterwards
- [ ] Shell in a Cell: Dream Nail on the Hollow Knight while Hornet holds him (TESTING 754)
- [ ] Play the 0.9.195 fixes (still not seen in a log): the finisher on the Mantis Lords, the Nailsmith's hammering
- [ ] Confirm every dead-end and open-room guardian's fall is detected (those checks rest on flag and object names written from memory)
- [x] Confirm Lemm's fountain pose loads

**Open from the playtest log** (check each against the latest build)

- [ ] Hornet still in Deepnest\_East\_12 (asked in 0.9.190; fix built in 0.9.191, confirm)
- [ ] The Hunt's trial should bring the Shade at once (asked in 0.9.190; built in 0.9.191 as `HuntTrialDelay`, 4 s, confirm)
- [ ] Infected Crossroads after Herrah's seal wear their own look and music, not the descent's (seen in 0.9.188)
- [ ] Sly went to his storeroom and never came back once all three arts were known (seen in 0.9.189; fix built in 0.9.190, confirm)

**Base-game leftovers**

- [ ] Soul Master still drops Desolate Dive
- [ ] Base-game boss Geo, such as False Knight's chest, still drops
- [ ] Troupe Master Grimm can be fought at any time in a Brood run

**Run across all deities**

- [ ] One full run on each of the six choices, with `LogHitches` on to catch stutter

## Polish

- [ ] A visual run-progress section on the Blessing page
- [ ] A visual effect while holding the Dream Gate return
- [ ] Visible rubble on sealed side and top exits, so they don't read as open
- [ ] Economy calibration: Geo per descent, shop prices and exchange fees, tuned from logged runs
- [ ] Hornet's exit after the careless kill leaves at an odd angle in the wide arena (she aims a fixed distance up and away)
- [ ] A vendor directory billboard in the Market Plaza
- [x] Make Cornifer's letters worth their Geo (asked in 0.9.181; the map and its five levels, 0.9.213–0.9.222; price and balance still to be felt out)

## Art pass

The art pass is the final major milestone before the 1.0 release.

- [ ] Add diegetic markers for the courses' safe spots
- [ ] Deity portraits for the cards, in place of each deity's charm icon
- [ ] Final logo and menu art in place of the placeholders
- [ ] The masked-wrestler poster in Hollow Knight's style (promo art, and Shell in a Cell's trophy)

## Release

- [x] **Pick the real name:** Borrowed Light.
- [x] **Rename** the namespace, assembly and mod name to Borrowed Light (0.9.224; settings, the record of past runs and runs in progress are carried over).
- [ ] **Declare the four dependencies** (ItemChanger, RandomizerMod, MenuChanger, SFCore) in the mod's listing, so installers fetch them.
- [ ] **Separate dev settings from player settings.** Dev mode, `UnlockAllDeities`, `FixedSeed`, the test toggles (`TestPlancha`, `TestMaskMaker`, `TestPocketBench`, `PlanchaKnockoutAnyFoe`, `ShellCellSkipWaves`) and the tuning values should be hidden or off by default. Started in 0.9.282: the scouting dumps (`VerboseScouting`) and the Knight clip pictures (`KnightClipDump`) are off by default.
- [ ] **Move the dev changelog** out of the README into a CHANGELOG, and put the player README in its place.
- [ ] **Tag 1.0.0 and make a GitHub release** with the built zip.
- [ ] **Submit to the mod installers' list** (the community ModLinks list that Scarab and Lumafly read), with the release link, its SHA-256 and the dependencies.
- [ ] **Announce it** on the Hollow Knight modding Discord once the listing is live.

Open question: check the current ModLinks submission rules before step 7, since I'm going on how the list worked before.

## Docs, wiki and after 1.0

- [ ] Ship the player README with 1.0
- [ ] Start the wiki once the roadmap is set, with a page per deity, guardian, tithe and Dirtmouth folk

**After 1.0:** The Many in 1.1, reworked so its character stands apart from the Excess; further tithe passes, more guardians for the later tiers, and anything above you decide can wait for 1.1.

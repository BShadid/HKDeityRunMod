# Deity Run — vertical slice (0.6.1)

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
| `Settings.cs` | Global settings, and per-save run state: the run's seed and the current chain, so a reload mid-loop keeps the same rooms. |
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
| `Blessings/BlessingPane.cs` | The Blessing page in the inventory (Deity Run saves only): the deity's card, rules, favors, and the run's progress. |
| `Blessings/BlessingRules.cs` | Putting the run's deity into effect, writing its notch costs, the Excess's damage rule and offer count, Wayward Compass. |
| `Blessings/DeitySelectPage.cs` | The blessing menu: the sliding row of deity cards, Go Alone, and starting the run. |
| `Hub/NpcRoster.cs` | The rescuable NPCs (Salubra, Leg Eater, the Nailsmith, Lemm, Bretta, Mato, Sheo, Oro), preloaded from their home rooms. |
| `Hub/DirtmouthFigures.cs` | Rescued NPCs standing in Dirtmouth (hub stage 1: figures only); Dirtmouth's own Bretta appears once she's rescued. |
| `Hub/FigureBuilder.cs` | Copies an NPC figure (and its props), turns it around and stands it on the floor. |
| `Run/LoopStats.cs` | Measures each loop, grades it, and names the loop in the area title when dropping down the well. |
| `Run/LoopReportScreen.cs` | The "LOOP N CLEARED" screen back in Dirtmouth. |
| `Hub/Letters.cs` | Cornifer's letters and Iselda reading them. |
| `Hub/Market.cs` | The market in the City of Tears plaza (Ruins2_04) behind Jiji's door: cleared of enemies, then home to the rescued vendors' own rooms. |
| `Hub/Talk.cs` | Makes a figure talkable with our lines: its own npc_control when that works, otherwise a watcher that answers Up next to it. |
| `Hub/LostNpcs.cs` | Hub stage 2: who's lost in each loop, where, and rescuing them by talking. |
| `Safety/OffPathGuard.cs` | Turns back lifts and other door-less scene changes that would leave the loop. |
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
| `TestLeftFavor` | `false` | For testing: act as if the left challenge were cleared, so the strength's cost floor drops to 0 (The Many: 2-notch charms cost 1). |
| `ForceGuardian` | `""` | For testing: a guardian id from `Generation/GuardianPool.cs` (e.g. `"Gruz_Mother"`) to meet at the end of every new loop, ignoring tiers and repeats, if it can be beaten with what you have. From the second loop on, it counts as already beaten: the way home is open and the reward appears at once. |

## Areas by loop

| Loops | Rooms come from |
| --- | --- |
| 1–2 | Forgotten Crossroads, Greenpath, Fungal Wastes |
| 3–4 | + City of Tears, Royal Waterways, Fog Canyon |
| 5–6 | + Deepnest, Crystal Peak, Queen's Gardens, Kingdom's Edge |
| 7–8 | + Ancient Basin, Resting Grounds, Howling Cliffs |

Excluded everywhere: Deepnest_01 (collapsing floor) and the four toll rooms.

## Lock-and-key

- **The ability** sits at a pickup spot (where the base game has a charm, mask shard, relic and so on) in a main-path room anywhere from room 3 to two rooms before the guardian. You can reach it without the ability.
- **Rooms before it** can be crossed without it. The generator prefers rooms with an exit that only the ability opens: a **lock**.
- **Up to 2 locks** lead to a side branch of 1–2 rooms ending at a **cache: a mask shard or a vessel fragment**, your choice. Come back with the ability to open them.
- **Rooms after it** may need it, and the generator prefers exits that do, so the ability matters right away.
- Rooms where the base game has an ability or spell are never used, so nothing comes free.

### Ability schedule

| Loop | Ability |
| --- | --- |
| 1 | Mothwing Cloak |
| 2 | One Claw half (random per run) |
| 3 | The other Claw half |
| 4 | Crystal Heart or Isma's Tear (random per run) |
| 5 | Monarch Wings |
| 6 | The other of Crystal Heart and Isma's Tear |
| 7 | Shade Cloak |
| 8 | None: the echo loop |

Desolate Dive and Lumafly Lantern create **no locks** in prototyping (they open pickups, not exits), so they aren't key abilities. Dive belongs with the spells; Lantern could go to Sly's shop.

## Rewards and charm offers

- **Base-game pickups:** at run start, every charm, mask shard, vessel fragment, charm notch and Pale Ore lying in a room becomes **100 Geo**. Shops and NPCs keep theirs (they get their own systems). Relics stay as they are.
- **Caches** hold a choice. Picking one up scatters its options beside you. Inspecting an option shows its name with a Yes/No prompt, so you can look at each before choosing; take one and the rest fade. Leave without choosing and they're waiting when you come back. The choice is saved, so reloading can't reroll it.
- **Charm shrine:** one per loop, at a pickup spot on the main path, offering **3 charms** from the loop's rarity tiers (Common from loop 1, Uncommon from 3, Rare from 5).
- **Guardian's reward:** a moment after the guardian falls, one pickup appears beside you: **+1 charm notch** (loops 1, 3, 5, 7 and the echo) or **Grimmchild grows** (loops 2, 4, 6), plus the **Guardian's Offer**, **3 charms, one rarity tier higher**, with at least one from that higher tier. Grimmchild levels earned before you find it apply when you do (level 2 when found, +1 per even-loop guardian, up to 4). If you leave without the pickup, or the mod misses the fall, it's waiting at the well in Dirtmouth.
- **No repeats:** charms you own aren't offered, and the shrine and guardian never offer the same charm in a loop. A pickup spot used by one loop is never reused by another.
- Not in the pool: Wayward Compass, Dream Wielder, Void Heart, and Carefree Melody (ItemChanger has no item for it). Grimmchild is offered at its attacking level (2).

## Blessings

The deity is chosen on the blessing menu (see Starting a run) and takes effect in the first room.

| Deity | Strength | Weakness |
| --- | --- | --- |
| The Blade | Nail charms cost 1 less (min 1) | Spell and soul charms +1 |
| The Sage | Spell and soul charms cost 1 less (min 1) | Nail charms +1 |
| The Shell | Defense charms cost 1 less (min 1) | Nail charms +1, nail upgrades +50% (applies once the Nailsmith exists) |
| The Brood | Brood charms cost 1 less (min 1) | Mobility charms +1 |
| The Excess | Overcharming doesn't double damage taken | Charm offers show 2 choices instead of 3 |
| The Many (locked) | 1-notch charms cost 0 | Charms costing 3+ cost 1 more |
| Go Alone | — | — |

Every run also starts with **Wayward Compass**, free (0 notches). Costs are based on the base game's, recorded when the deity is chosen, so they never stack. The left favor (cost floor to 0) is built, behind `TestLeftFavor` until the left challenge exists; the right favors (signature effects) and the Excess's second overcharm come with the challenges.

## The Dirtmouth hub (in progress)

Built in stages, each tested before the next:

1. **Figures** (done): the rescuable NPCs are loaded from their home rooms (Lemm with his counter), and rescued ones stand on the street left of the bench. Their own state machines are off, so they idle in place.
2. **Rescues in rooms** (done): one NPC is lost per loop, in the order shuffled from the run's seed (eight NPCs, eight loops). They stand a few units inside the side door of a main-path room past the loop's first third, facing it. Talking to them (their own Listen prompt) plays a few lines in the dialogue box; they fade away and are in Dirtmouth from then on. Rescuing Bretta in her own base-game room, if it turns up in a loop, counts too. The Blessing page lists who's been sent home, and says when someone is lost in the current descent.
3. **The market** (this build): Jiji's door in Dirtmouth (unlocked in a Deity Run) leads to the City of Tears plaza, Ruins2_04, full of its usual enemies. Once every one is dead, the plaza is the market for good: its enemies stay gone, and each rescued vendor trades from their own base-game room behind one of its doors, so their real shops and upgrades work as built. A vendor's door stays shut until they're rescued; until the plaza is cleared, rescued vendors wait on Dirtmouth's street.

   | Plaza exit | Leads to |
   | --- | --- |
   | left1 | Dirtmouth, Jiji's door |
   | door_Ruin_House_01 | Salubra, Room_Charm_Shop |
   | door_Ruin_House_02 | Leg Eater, Fungus2_26 |
   | door_Ruin_House_03 | the Nailsmith, Room_nailsmith |
   | door_Ruin_Elevator | Lemm, Ruins1_05b (its other exits sealed) |
   | right1 | (the Grubfather, Crossroads_38, with stage 5) sealed for now |
   | left2, right2 | sealed |

   None of these rooms appear in loops any more.
4. **Shops** (in progress):
   - **Sly** (this build): in his Dirtmouth shop from the start, no rescue needed. Each visit (before loop 1 and between loops) he shows up to 3 items: the first three still available from that visit's list, drawn at the start of the run from the charms the coming loop could offer (same rarity tiers as the shrines; never Grimmchild or Sharp Shadow), a mask shard and a vessel fragment. Owned charms drop out and the next on the list takes their place; unbought items are gone when you go back down the well. His base-game stock (and the key stock) is removed. Placeholder prices: common charm 150, uncommon 300, rare 500, mask shard 300, vessel fragment 250.
   - **Salubra** (next): charm notches at rising prices, plus one charm from your deity's strength category that changes each loop.
   - **Leg Eater** (next): his fragile charms.
   - **Nailsmith** (with stage 5): nail upgrades for Geo and Pale Ore, as in the base game (the Shell pays 50% more Geo). Pale Ore comes from the Grubfather, as planned from the start, so the Nailsmith is built alongside him.
5. **Nailmasters, Lemm and Bretta**: a rescued Nailmaster teaches their art on the spot, free; Lemm buys relics for far less; Bretta's rescue.
6. **The Grubfather and grubs**: grubs freed in loop rooms count toward the Grubfather's rewards, and his rewards are where Pale Ore comes from (6 in a run for a fully upgraded nail). Thresholds to be set from how many grubs a run actually passes.
7. **Stags** (to be refined): found in 0.4.4 that a stag station reached mid-loop (King's Station, via a branch) can be bought for 300 Geo and ridden to Dirtmouth and back without ending the loop. Keeping it as a feature; how it should work in a run is still to be decided.
8. **Cornifer's letters** (this build): Cornifer, met in a loop, sells a letter (60 Geo) instead of his map. It carries news of the next loop, who's lost and where, in the secret Lover's Language only he and Iselda know. Back in Dirtmouth, walking up to Iselda in her shop, she reads it out: who, the area, and which room past the well. The next loop is generated then and kept, so the news is true (it's generated again only if your abilities changed since). One letter is read per loop; extras wait. The Blessing page keeps the news.

## Loop report

Back in Dirtmouth after a guardian falls, once the Knight lands: **LOOP N CLEARED**, a letter grade and score, and the loop's numbers (all for that loop only):

| Line | Measures |
| --- | --- |
| Time taken | From dropping down the well to arriving home (— if the game was reloaded mid-loop). |
| Geo collected | Every Geo picked up in the loop, before spending. |
| Secrets | Locked side branches whose cache was opened, of those in the loop. |
| Grubs rescued | Grubs freed this loop, of the grub jars in all the loop's rooms (visited or not). |
| Rooms explored | The loop's rooms (main path and branches) entered at least once. |
| Damage taken | Masks lost, in how many hits. |
| Lost wanderer | Who was lost this loop and whether they were sent home. |

The grade, out of 100: exploration 20, secrets 20, grubs 15 (full marks for a part the loop doesn't have), rescue 10, damage 25 less 5 per mask lost, pace 10 at or under par (40 s per main-path room) falling to 0 at twice par. S 95+, A 85+, B 70+, C 55+, D below. Nothing reads the grade yet; the Blessing page lists the run's grades so far.

Dropping down the well, the area title that would read "Forgotten Crossroads" reads **Loop N of 8**.

## Guardians

Each loop ends at one guardian, drawn by the run's seed from the loop's tier. A guardian never repeats within a run, and is only drawn if it can be beaten (and left) with what you'll have by the end of the loop. The log names it when the loop starts.

| Tier | Loops | Guardians |
| --- | --- | --- |
| I | 1–2 | False Knight, Hornet Protector, Gruz Mother, Brooding Mawlek, Massive Moss Charger |
| II | 3–4 | Mantis Lords, Dung Defender, Crystal Guardian, Flukemarm |
| III | 5–6 | Soul Master, Broken Vessel, Nosk, Hive Knight |
| IV | 7 (and 8 for now) | Watcher Knights, Traitor Lord, Hornet Sentinel, Enraged Guardian (only if Crystal Guardian fell earlier), The Collector |

Two kinds of arena:

- **Fight-gated** (False Knight, Hornet ×2, Brooding Mawlek, Mantis Lords, Dung Defender, Soul Master, Broken Vessel, Watcher Knights, Traitor Lord): the arena itself keeps the far exit shut until the fight is won, and that exit leads home.
- **Dead end or open room** (Gruz Mother, Massive Moss Charger, Crystal Guardian, Flukemarm, Nosk, Hive Knight, Enraged Guardian, The Collector): every other exit is sealed, and the way you came in leads back into the loop until the guardian falls. Then it leads home. This needs the mod to **see** the fall: a game flag turning on, or the boss object dying. Every death in an arena is logged, so if one is missed the log shows the name to add.

Loop 8's echo guardians aren't built yet; it draws from tier IV.

## Economy rules

- **Each enemy drops Geo once per loop.** Enemies that respawn when you re-enter a room, or after a bench rest or reload, die normally but drop nothing the second time. Summoned enemies (like King Vengefly's vengeflies) share a name, so only the first of each kind in a room pays.
- **A loop is all or nothing.** Quitting after resting at a bench inside the loop resumes there. Loading anywhere outside the loop, usually the Dirtmouth bench, abandons it: the Geo earned in it is taken back, and the next drop down the well replays the **same** loop, so abandoning can't reroll a bad one.

## Test plan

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
| 42 | Set `TestLeftFavor`, new save, choose The Blade | Steady Body and Nailmaster's Glory cost 0. |
| 43 | Launch the game | Log, per NPC: `Hub: <name> preloaded from <room>/<object>` and a list of its parts and state machines, or `Hub: no figure for <name>`. Send these lines; the next stages are built from them. |
| 44 | Set `TestRescueAll`, start a Deity Run | The figures stand on the open street left of the bench, about 5 units apart, facing it; no figure sits sunk into the street. Dirtmouth's own Bretta, as in the base game, is either asleep in her house or on the bench. Log: `Hub: <name> sprite bottom … from the street` once per figure, `Hub: in Dirtmouth: …` and `Hub: Dirtmouth bench at …; objects near the street …`. A screenshot of the street helps place them. |
| 67 | Meet Cornifer in a loop | He sells Cornifer's Letter for 60 Geo, not a map. Log at the run's start: `Cornifer sells letters (60 Geo) at N spots`. |
| 68 | With a letter, between loops, walk up to Iselda in her shop | She reads it: who's lost next loop, the area, which room past the well. Log: `Letters: Iselda read the news for loop N: …`. The Blessing page shows it. Dropping down the well, the log says `using the layout generated early`, and the wanderer is where she said. |
| 64 | Enter Jiji's door in Dirtmouth | The City of Tears plaza, enemies and all; walking back out the left edge returns to Jiji's door. Log: `Market: the plaza holds N enemies: …`. |
| 65 | Kill every enemy in the plaza | A message: the plaza falls quiet. Log: `Market: the plaza is clear …`. Rescued vendors' doors open; the others stay shut. Leaving and coming back: no enemies. If one can't be found, after a minute the log lists who's left and where. |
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
| 35 | Watcher Knights (loop 7) | No flag tells the mod they fell, so the reward waits in Dirtmouth instead of the arena. |

### What to watch for

- **The generation time** in the log. Expect a few milliseconds; anything over 100 ms is worth reporting.
- **Rooms that can't be crossed** without abilities. Note the room and the exit from the logged chain. They go in `LoopPlans.Excluded`.
- **Getting stuck on a seal** right after entering a room through a top or bottom exit.
- **Geo just before the guardian**, to separate rooms' Geo from the guardian's.
- **`Guardian flag … isn't a PlayerData field`** warnings at startup: those flags were written from memory, so the boss's death has to carry them. Send me the list.
- **A dead-end guardian whose way home never opens.** Send the `… died in …'s arena` lines from the log; the boss name in them is the fix. The Dream Gate return doesn't work in arenas, so quit to the menu to get out (the loop is then abandoned).

## Playtest log

| Version | Loop time | Geo | Notes |
| --- | --- | --- | --- |
| 0.0.1 | 12 min | 649 (incl. False Knight) | Clearing most geo rocks and enemies. Deepnest_01's collapsing floor leaves an uncrossable gap. Seals didn't block. Loop end not detected. |
| 0.0.2 | 11m 23s (logged) | 503 collected: 311 from rooms and the fight, 192 from False Knight's chest | Seals and loop end work. Greenpath toll (Fungus1_31) cost 50 Geo to proceed; also bought Cornifer's map for 30. |
| 0.0.4 loop 1 | 13m 14s, 15 rooms | +623 (includes False Knight) | Generated chain, all tests clean. |
| 0.0.4 loop 2 | 9m 38s, 15 rooms | +324 (False Knight already gone) | About 22 Geo per room with no guardian. Found farmable respawning enemies, King Vengefly's summons, and the save-and-quit Geo carry-over. |
| 0.0.6 loop 1 | 21m 13s, 15 rooms + 2 branches (46 rooms entered) | +1,178 | Lock-and-key works. Softlocked in Fungus2_17 by dropping to the bottom: its sealed bottom exit was an invisible floor. |
| 0.0.8 loop 1 | 12m 52s (28 rooms entered) | +802 | Room reloads work, but the entrance can be far from the exit you touched. Guardian's offer spawned 3 charms, but inspecting one took it at once with no chance to see the others. |
| 0.0.9 loop 1 | 12m 28s (19 rooms entered) | +730 | Dream Gate return works (no animation; the Knight looks up). Hazard respawns still mostly land at the entrance, since many rooms have no hazard triggers. Cache Yes/No prompts work; notch costs would help choices. |
| 0.0.11 loop 1 | quit in room 2 | — | Hornet Protector drawn as the loop 1 guardian. An unused exit in Fungus1_11 put the Knight in a hazard-respawn loop, apparently out of bounds. Fixed in 0.0.12. |
| 0.0.12 loop 1 | 14m 04s (34 rooms entered) | +538 (skipped a lot of Geo on purpose) | Hornet Protector as guardian: detected by flag, notch and offer worked, but the battle gates stayed shut (they open when you take the Mothwing Cloak, which you already have). Loop-breaker fired three times, at least twice after a respawn that had held. |
| 0.0.13 loop 1 (LoopLength 5, ForceGuardian Gruz_Mother) | test only | test only | Gruz Mother detected by her death (Giant Fly), way in retargeted home, reward and battle gates worked. Diving into a sealed exit repeatedly could still drop the Knight out of bounds briefly. |
| 0.0.14 loop 1 (LoopLength 2, ForceGuardian Massive_Moss_Charger) | test only | test only | Massive Moss Charger detected by his death; way home, reward and gates worked. The lie-down started a moment after control returned, so a quick player could still dive through a sealed exit. |
| 0.0.15 loop 1 (LoopLength 2, ForceGuardian Massive_Moss_Charger) | test only | test only | Held from the touch and invincible, but the respawn turned input back on, so the Knight could move while the rise played. |
| 0.0.16 loop 1 (LoopLength 2, ForceGuardian Massive_Moss_Charger) | test only | test only | Held from the touch until standing. The lie-down pose never showed: the Knight stood frozen until the rise began. |
| 0.0.17 (LoopLength 2, ForceGuardian Massive_Moss_Charger) | test only | test only | Rise played, but only after about half a second standing: the game's own Hazard Respawn animation. |
| 0.0.18, loops 1–6 (LoopLength 2, ForceGuardian Massive_Moss_Charger) | test only | test only | Rise animation right. Quitting mid-loop and reloading threw in AbandonLoop (HUD not ready), so the loop wasn't abandoned or its Geo taken back. Fixed in 0.0.19. ForceGuardian repeats count as already beaten: instant reward, as expected for a test setting. |
| 0.0.19 | — | — | Grimmchild's levels and look matched the expected levels (2 when found at loop 3, then 4). |
| 0.1.2 | — | — | Blessing menu works, and the run starts sitting on the Dirtmouth bench. Card text sat half a box low; the mod list cluttered the menu; the arrows duplicated left/right. |
| 0.1.3 | — | — | Text alignment and mod list fixed; the About panel works by hover, click and controller. Logo too big; with the mouse the panel stayed open after moving off, and cards could still be chosen behind it. |
| 0.1.6 | — | — | Blessing page appears between Charms and Inventory; text side right. Card twice the size and off to the left, covering the left arrow and the progress text. |
| 0.1.7 | — | — | Blessing page card the right size and side; sat about 105 px low, pushing the progress text into the bottom ornament. |
| 0.2.0 | — | — | Six NPC figures preloaded and standing in Dirtmouth (Sheo and Bretta not found); spots on the right crowded the fence and buildings. |
| 0.5.0 | — | — | Loop report works (a D at 42: 8 masks lost, no secrets). Decided: the City of Tears plaza (Ruins2_04), once cleared of enemies, becomes the market the vendors move into; Cornifer sells letters about the next loop that Iselda translates. |
| 0.4.5 | — | — | Town figures talk (Lemm via the fallback: npc_control sat in Idle). Bugs: the loop's ability could be walked past (Right Mantis Claw skipped), and later loops are generated as if you have it; this is probably why loop 2 of an earlier run fell back to the plain chain (Mothwing Cloak skipped). First death: Steel Soul ended the run as intended. |
| 0.4.4 | — | — | Hornet's walls fixed; Lemm and Bretta rescued in loop rooms. Bugs: False Knight's room had a way round the fight to its exit, which led home and paid the guardian's reward anyway; a cache opened near a ledge dropped an option off it; lost Salubra wouldn't talk (npc_control stuck in Init); figures in Dirtmouth can't be talked to (by design until their shops, but felt broken); grub count always 0 (grub jars aren't in the room logic's pickup spots) while 1, then 4 grubs were freed. A branch reached King's Station, where the stag (300 Geo) rode home mid-loop and back: keep as a feature, to be refined. |
| 0.4.3 | — | — | Found Hornet's blocker: `Hornet Saver/Colliders`, two 8x20 walls either side of the arena that the base game removes in the cloak cutscene. Switched off after a guardian falls from 0.4.4. |
| 0.4.2 | — | — | Hornet's arena: no battle gate still solid after opening; nothing but the doors' enemy detectors near the exits. Whatever blocks the way out is elsewhere. |
| 0.4.0 | — | — | Sly's shop works: 3 items at 150 before loop 1, a new set each visit. Bugs: after Hornet Protector the gates opened but something invisible still blocked the arena's exits; with a 3-room loop nobody could be lost (no room entered by a side door). |
| 0.3.3 | — | — | With the Troupe in town Oro stands alone left, clear of the lantern and Lemm; Mato and Sheo stand right of the bench between the shop doors. Hub figures done. Shop decisions: Sly 3 random picks per visit; Salubra notches + a strength-category charm; Nailsmith Geo + Pale Ore. |
| 0.3.2 | — | — | With the Troupe in town: Mato at 14.5 and Sheo at 26.5 right of the bench (doors at 10.1, 22.4, 33.2; the well at 52.6; past Bretta's house the street isn't level); no room for Oro, who stayed among the Troupe's lamps. All figures sit exactly on the street (street 10.00). |
| 0.3.1 | — | — | Lemm's counter on the street; Elderbug moved back from -26.9. With the Troupe in town, Oro stood among its mask lamp and Sheo beside its red lantern: decided the Troupe still comes, and the Nailmasters move right of the bench while it's in town. |
| 0.3.0 | — | — | Rescues work: Bretta and Lemm rescued in loop rooms and home in Dirtmouth. Bugs: the lift in Ruins2_10b (above King's Station) rode off the loop to Resting Grounds (vanilla Dream Nail picked up); with the Grimm Troupe in town Lemm was lifted 4.84 (not 2.33), floating, and Elderbug stood under his counter. |
| 0.2.4 | — | — | Lemm stands behind his counter on the street; the street spacing fits everyone. Hub stage 1 done. |
| 0.2.3 | — | — | Sheo found and standing; lost Bretta preloaded (npc_control + Conversation Control). Grounding lifted every figure 1.5–2.3 units except Lemm, whose sprite is only his upper half (2.1×2.3) standing behind a 6.6-wide counter (`antique_shop/antique_r_0006_a`). Nailmasters touched at 5 units apart. |
| 0.2.2 | — | — | Scout found Sheo at `NM Parent/Painting/NM Sheo NPC` and lost Bretta at `Fungus2_23/Bretta Dazed`. Lemm unchanged by grounding: his sprite seems to be only what shows over his shop counter. |
| 0.2.1 | — | — | Figures on the left street, facing the bench; Lemm sunk into the ground. Bretta counted as rescued (house open), asleep in her house: base-game behavior, she alternates between her bed and the bench. Sheo still not preloaded; no scout lines (setting was off). |

## Known slice limits

- **Sealed exits are hazard respawns.** Walls caused a softlock: the room logic assumes every exit leads somewhere, so an area you can only drop into may have a sealed exit as its only way out. If a hazard respawn ever puts you back somewhere stuck, the Dream Gate return gets you out. Visible rubble on side and top exits could come later.
- **The Dream Gate return has no visual effect yet** while you hold the buttons.
- **Cache options appear beside where you opened it**, kept away from nearby walls. In a tight spot they may bunch up; report any you can't reach.
- **Relics have nowhere to sell** until Lemm is rescued into Dirtmouth.
- **Abandoning a loop after picking up its ability** keeps the ability; the replay then has no new ability.
- **Defeat detection for dead-end and open-room guardians rests on flag and object names written from memory.** Fight-gated arenas don't need it to let you leave.
- **Some arenas still drop their base-game items:** Soul Master drops Desolate Dive, which is a free spell until spells become loop rewards.
- **Base-game Geo from bosses stays,** including False Knight's chest. Part of economy calibration.
- **Loop 8 has no echo guardian yet;** it draws from tier IV.
- **Later loops still lean on early areas.** New areas are added to the pool rather than replacing old ones, so Crossroads supplies the most rooms even in loop 8. Weighting toward newer areas comes with the guardian pools, since guardians will sit in later areas too.
- **No Stag ride yet.** The guardian's exit sends you straight to the well in Dirtmouth.

## Next milestones

1. **Dirtmouth hub**: in progress, see The Dirtmouth hub.
2. **Spells as loop rewards** (Vengeful Spirit guaranteed in loop 1).
3. **Challenges and favors**: the left and right challenges, the right favors' signature effects, and the Excess's second overcharm.
4. **Economy calibration** once a few more runs are logged.
5. **The Stag ride home**.
6. **Art pass**: deity portraits for the cards, and a more visual run-progress section on the Blessing page (kept as plain text for now).

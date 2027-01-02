# Borrowed Light

What if every trip down the Dirtmouth well led somewhere new?

Borrowed Light turns Hollow Knight into a roguelike. Each drop down the well builds a fresh descent through Hallownest, stitched from rooms you can cross with the abilities you have right now, and ending at a guardian. No two runs take the same path, and no route you've memorized will carry you.

Before you set out, you choose a god. Each deity's blessing rewrites what your charms cost and offers two favors to earn, so the Blade, the Sage, the Shell, the Brood and the Excess each play like a different Knight. One run you're parrying your way to faster swings; the next, you're overcharmed twice and hitting harder for every notch you're over.

Each descent hands you one new ability, hides locked side branches that only that ability opens, and sends you home to Dirtmouth once its guardian falls. Rescue the lost folk you find along the way and the town grows around you. Twelve descents later, you face the Pure Vessel in a dream: a vessel a god made empty, against one a god has blessed.

Runs start as Steel Soul saves. Die and the run is over. Win, and the well keeps going.

Borrowed Light was inspired by [the original artwork by KadaburaDraws](https://x.com/KadaburaDraws/status/1566865801956712449).

## Installing

Borrowed Light needs the Hollow Knight Modding API and four other mods.

| Mod | Why Borrowed Light needs it |
| --- | --- |
| ItemChanger | Room fixes the descents rely on, and placing abilities and rewards |
| RandomizerMod 4 | Room data and logic, read from your installed copy |
| MenuChanger | The Borrowed Light button on the play mode menu |
| SFCore | The Blessing page in the inventory |

There's no release to download yet, so for now you build it from the source: see [docs/DEVELOPING.md](docs/DEVELOPING.md).

1. Install the Modding API and the four mods above with your mod installer.
2. Put the built `BorrowedLight.dll` in a `BorrowedLight` folder in your game's `Mods` folder.
3. Start the game and look for **Borrowed Light** on the play mode menu, beside Classic and Steel Soul.

## How a run works

A run is twelve descents from Dirtmouth, then one final fight.

1. **Pick a blessing.** Choose an empty save slot, then Borrowed Light. Slide through the deity cards, read what each one changes, and confirm one, or choose **Go Alone** for none.
2. **Drop down the well.** The Knight starts on the Dirtmouth bench. The well builds a new descent: a chain of rooms you can cross with the abilities you have now.
3. **Find the ability.** Each descent places one new ability along its path. Earlier rooms hide locked side branches that only that ability opens, each ending in a reward.
4. **Beat the guardian.** The descent ends at a guardian. When it falls, you choose its reward (a charm, plus a charm notch, Pale Ore or a stronger Grimmchild) and every exit leads home.
5. **Spend it in Dirtmouth.** A report grades the descent. Back in town, the folk you rescued along the way open shops, a charm exchange and the Nailmasters' dojos.
6. **Face the Pure Vessel.** The twelfth descent ends in a dream: one of the guardians you've beaten, as something fiercer remembers it. The empty, grassy corridor before a dream is your last chance to turn back or change your build. After it, the well leads to a dream fight in Godhome. Win and the run is complete, and the well keeps going into Godhome's hardest fights.

### Guardians by descent

| Descents | Guardians you may meet |
| --- | --- |
| 1–3 | False Knight, Hornet Protector, Gruz Mother, Brooding Mawlek, Massive Moss Charger |
| 4–6 | Mantis Lords, Dung Defender, Crystal Guardian, Broken Vessel |
| 7–9 | Soul Master, Flukemarm, Nosk, Hive Knight |
| 10–11 | Watcher Knights, Traitor Lord, Hornet Sentinel, Enraged Guardian, The Collector |
| 12 | The dream of a guardian you've already beaten this run |

A guardian never repeats within a run, and you only meet one you can beat with the abilities you'll have by then.

### Rules worth knowing

- **Each foe pays Geo once a descent.** Foes that come back when you re-enter a room drop nothing the second time.
- **A descent is all or nothing.** Save and quit inside one and you wake on the Dirtmouth bench. You keep the ability you found. Everything else you gained goes back: Geo, charms, mask shards, vessel fragments, Pale Ore, notches and Charm Tokens. The next drop replays the same descent with all of it there to find again, so you can't reroll a bad one.
- **Every charm has two numbers.** Its notches are what it takes to wear, as your blessing sets them. Its trade value is what Divine and the exchange machine go by, and no blessing changes it.
- **Tithes make runs harder by choice.** Tablets found in descents unlock optional challenges, such as The Hunt, where a Shade chases you once you fall behind. Clear the descent and that tithe is yours to switch on in later runs. Each blessing also has a tithe of its own; once you've found it, it's what makes a **Devout** run, one step up from Follower on the blessing menu's **difficulty** slider. A box round a blessing's card means you've won with it at that difficulty, and the marks beside it are the tithes you had on.

## The deities

Each deity makes some charms cheaper and others dearer, and offers two favors you earn by clearing its medium and hard challenge courses.

| Deity | Motto | Cheaper | Dearer | Medium favor | Hard favor |
| --- | --- | --- | --- | --- | --- |
| The Blade | The nail is enough | Nail charms, 1 less | Spell and soul charms, 1 more | **Restless:** each parry adds 3% attack speed, up to 30%, until you Focus or rest | **Deep Cut:** nail hits wound foes, up to 60% more nail damage on one |
| The Sage | Power drawn from soul | Spell and soul charms, 1 less; spells arrive fully upgraded | Nail charms, 1 more | **Resonance:** chain different spells, and each that hits gives back up to two thirds of its soul; being hurt breaks the chain, and so do 5 seconds without a hit | **Stormblade:** for 33 soul, nail arts call down lightning; and **Storm Cloak:** for 99 soul, turn back the next 3 blows. With both perks, a chain that has held all three spells stores a charge with each one after, 3 at most: one pays for a nail art's lightning, three for the Cloak |
| The Shell | Endure, and endure | Defense charms, 1 less | Nail charms, 1 more; nail upgrades cost 50% more | **Lifeseed Graft:** throw lifeseeds that feed on foes; pop them with a nail art to get the mask back | **Bulwark:** brace behind a shield that stuns what strikes it |
| The Brood | Never fight alone | Brood charms, 1 less; Grimmchild is free, and Glowing Womb's hatchlings cost no soul | Mobility charms, 1 more | **Broodmother:** 1-notch brood charms are free | **Mitosis:** hatchlings, weaverlings and Grimmchild come in twos |
| The Excess | More than you can bear | Overcharm without end. The 3 guardians without a notch give a Charm Token: copy a charm at the exchange machine; worn together, the pair doubles its effect | Every 3 notches over the limit, or part of 3, each hit hurts by 1 more. Guardians give 4 notches in a run, not 7 | **Midnight Snack:** once a descent, ring a bell to change your charms where you stand | **Excess Pays:** 10% more damage for every notch over the limit |
| Go Alone | The purist's path | Wayward Compass is free | None | None | None |

**The Many**, a seventh deity, is coming in version 1.1.

**Controls for the Shell's favors:** press Dream Nail to pull and throw a lifeseed, and hold Dream Nail + Down to raise the shield.

**The Shell's Pocket Bench:** once a descent, hold Focus + Down on the ground. A bench appears inside a window onto Dirtmouth. Sit on it to visit town (the well stays shut), and sit on Dirtmouth's bench to go back. The descent's clock waits for you.

**Controls for the Sage's Storm Cloak:** press Dream Nail + Down.

**Controls for the Excess's Midnight Snack:** press Dream Nail + Down on the ground, anywhere in a descent but a guardian's room.

**Practicing as the Sage:** once you've won the hard favor, Dirtmouth's right exit leads to a training dummy. Strike the crackling stump there to store charges, and the round switch to start over with Storm Cloak ready.

## Tips and getting unstuck

- **Stuck in a room?** Hold Dream Nail + Up to re-enter it through the exit you came in by. It doesn't work in a guardian's arena.
- **Still stuck?** Save and quit to wake in Dirtmouth and start the descent over. You keep its ability.
- **Exits not on your path** put you back on the last solid ground you stood on, with no damage. The well is one-way once you drop.
- **Rescue the lost folk you meet.** They help you back in Dirtmouth.
- **Read your blessing any time** on the Blessing page in the inventory. It shows your deity, its favors and the run's progress.
- **Settings** are under Options > Mods > Borrowed Light.

## Known issues, bugs and credits

Borrowed Light is in beta, so expect rough edges.

- The finale and some guardian fights are still being tested in play.
- Placeholder art stands in for the deity portraits.

**Reporting a bug:** open an issue on [GitHub](https://github.com/BShadid/HKDeityRunMod/issues) with what happened, your deity, and your `ModLog.txt` from the game's save folder. The mod logs each descent in detail, so the log usually shows the cause.

**Credits:** made by TCM, under the MIT License. Built on ItemChanger, RandomizerMod, MenuChanger and SFCore, and their authors' work.

**Inspiration:** the premise comes from [the original artwork by KadaburaDraws](https://x.com/KadaburaDraws/status/1566865801956712449).

## For developers

- [CHANGELOG.md](CHANGELOG.md): every build's notes.
- [docs/DEVELOPING.md](docs/DEVELOPING.md): building the mod, what each file does, every setting, and how each system works.
- [docs/ROAD_TO_1.0.md](docs/ROAD_TO_1.0.md): what's left before 1.0. [docs/THE_MANY.md](docs/THE_MANY.md): the blessing planned for 1.1.
- [docs/TESTING.md](docs/TESTING.md) and [docs/PLAYTEST_LOG.md](docs/PLAYTEST_LOG.md): what to check in play, and what each played build showed.

# Borrowed Light: The Many handoff

Dec 16, 2026

This is the starting point for building out The Many, the seventh blessing in Borrowed Light (repo BShadid/HKDeityRunMod). It is planned for 1.1, not 1.0. Each item is marked as decided, proposed or open, so the next conversation knows what is settled.

Related docs: the Player README and Road to 1.0 already list The Many as coming in 1.1, reworked so it stands apart from The Excess.

## Identity

- **Decided:** The Many stays out of 1.0 and ships in 1.1.
- **Decided:** it must feel distinct from The Excess, the other charm-centric blessing. Its identity is the hivemind, not charms.
- **Decided:** the flavor leans on System Shock 2 (“Man can dream. The Many can accomplish.”). The blessing’s tagline is “Is it so bad?”
- **Decided:** the player plays as a hivemind. In Hallownest terms that is the Infection, so The Many is the one blessing that isn’t really a god.

## NPCs and the chorus

- **Decided:** lost NPCs are assimilated into the chorus instead of being rescued and sent home to Dirtmouth.
- **Decided:** Lemm still handles relics.
- **Decided:** once Jinn joins the chorus, you can eat rancid eggs whenever you like after picking them up. Each egg gives geo, and maybe a boon on top.
- **Decided:** passive bugs don’t run from the Knight.
- **Decided:** Elderbug starts the run infected, so the player sees right away that NPCs work differently.
- **Decided:** grubs can’t be assimilated. Their jars are sealed, so breaking one is the only true rescue in this blessing, and Grubfather is the last uninfected bug in Dirtmouth.
- **Proposed:** some hostile bugs ignore the Knight because they sense it’s one of them.
- **Proposed:** converted NPCs come back to Dirtmouth with orange eyes and their usual lines, and Elderbug adds “Is it so bad?”

## Vendors and the economy

- **Decided:** shops don’t sell, since a hivemind wouldn’t trade geo with itself.
- **Decided:** reaching a vendor assimilates them. You pick one item from their stock for free, and their shop closes for the rest of the run.
- **Decided:** geo goes into an infected heart in Dirtmouth that grants upgrades. The economy is growing the hive, not filling a wallet.

## The infected heart

- **Decided (visual):** the heart grows out of the well’s mouth. It starts as a small orange blister in the stones, swells with each upgrade while orange veins spread toward the houses and the lanterns turn orange, and ends as one pulsing mass over the well with orange bubbles drifting up. A heartbeat gets louder as it grows. Most of this can reuse the infected Crossroads art.
- **Proposed:** each growth stage offers a choice of two rewards:
  - Stage 1, Shared sight: the map shows every foe in a room before you enter. The second option still needs defining.
  - Stage 2, Quieter voices: the orange gauge fills more slowly, or Focus clears it faster.
  - Stage 3, Spare body: start every Frenzy with 4 extra Lightblood Masks, or one free revive at the bench per run.
  - Stage 4, Second taste: reopen one assimilated vendor for another free pick, or turn a picked item into geo to feed back in.
  - Fully grown, The chorus sings: infected foes hold off for a moment when you enter a room, so you always get the first hit.
- **Decided:** the extra masks are called Lightblood Masks, after the game’s infected Lightseeds. They vanish when the Frenzy ends.

## The orange gauge and Frenzy

- **Decided:** orange fills the soul vessel from the bottom, slowly over time and a bit more with each kill. There’s no new meter on screen.
- **Decided:** the player chooses what Focus does, with a toggle between healing and quieting the voices. Forcing Focus to clear orange first was rejected because it would push players to stop and cleanse after every kill or two.
- **Decided:** when the gauge fills, the player enters a Frenzy: they hit harder and move faster, can’t Focus until the orange drains on its own, and take double damage.
- **Decided:** a Frenzy death is acceptable, in the same way spikes in Crossroads can end a run. The player can see what went wrong and adjust.
- **Open:** Frenzy length. A starting point of about 4 to 5 seconds was suggested, to tune in playtests.
- **Open:** the fill rate over time, how much each kill adds, and how the toggle is input and shown on screen.

## Parked and open ideas

- **Open (parked):** converting killed foes into allies. The user likes the premise but expects it to need a lot of balancing. If revisited, a cap on how many converts at once, each lasting only a short time, is the easiest version to balance.
- **Proposed, depends on conversion:** Assimilate (medium favor: nail kills convert more often and heal a little), One Mind (hard favor: staggering one foe makes others of its kind in the room flinch), and a Zealot tithe called Chorus (converts stay for good, but you start with fewer masks and lose one with each convert that dies).
- **Proposed:** the end screen counts the bugs you converted.
- **Proposed:** winning as The Many reads less as a rescue and more as the Infection getting out, with the chorus watching the Pure Vessel fight.

## Suggested first steps for the next conversation

1. Define the second Stage 1 heart reward and confirm the rest of the stage list.
2. Set first numbers for the gauge fill rates and Frenzy length.
3. Design the Focus toggle input and how the soul vessel shows both meters.
4. Decide whether conversion stays parked or gets a capped first version.

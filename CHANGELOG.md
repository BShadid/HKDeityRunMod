# Changelog

Every build's notes, newest first. The mod was called Deity Run until 0.9.224. What each build did in play is in [docs/PLAYTEST_LOG.md](docs/PLAYTEST_LOG.md); before 0.9.165, the notes are with each feature in [docs/DEVELOPING.md](docs/DEVELOPING.md).

**How the numbers work, from 0.10.0:** the middle number is a milestone on the [road to 1.0](docs/ROAD_TO_1.0.md), and the last one counts the builds within it, starting over at 0. 0.10 comes after 0.9.

## 0.11.37

- **The bell can be claimed from its stand** after the last round of the Excess's hard course. Striking it off and picking it up from the floor still works.
- **The charm screen's cursor stays on the charms.** Taking off the last charm in the row while still over the notches left it on a place that was gone, with an error in the log.

## 0.11.36

**The Excess's hard course: the Knight hosts.**

Dirtmouth's right exit, for an Excess run with Midnight Snack won. Not seen running yet.

- **It begins on the throne.** The view goes white as the Knight leaves Dirtmouth, and they wake on the throne they claimed.
- **The bell goes back on its stand** to begin. Until then the throne is a bench, for changing charms, the hole in the floor leads home, and Save and Quit is allowed.
- **What's worn has to be within a window.** At the least, every notch filled, or every charm the Knight has put on. At the most, one charm past the notches.
- **Six rounds, each begun by ringing the bell** (strike it, or press Up). The Retainers offer three charms and one must go on: it shows what it costs, what it does, and how much harder the Knight will hit and be hit. Nothing comes off until the end.
- **Excess Pays is lent from the start,** and the charms are lent too. They go back at the end, however it ends.
- **The Kingsmould comes every round.** He falls apart, and his armour pulls itself together for the next, tougher each time. In the last he's alone.
- **No masks come back between rounds,** but the next one waits for the bell. Focus works as ever.
- **At the end the bell is knocked off its stand and picked up,** Excess Pays is the Knight's, and it ends as a dream does.
- Dev menu: "Excess's high table: begin at" picks the round. Settings: the `HighTable…` ones.

## 0.11.35

- **Infected Sporgs on ceilings attack again.** They slept through the Knight's coming: Infected makes a foe's sight 15% larger with the rest of it, and the Knight could walk into it before the game had woken the foe. Any Infected foe that misses them is now told again.
- **The Kingsmould's armour lies still** in the Excess's dinner. Pieces that landed on each other flickered.

## 0.11.34

- **Midnight Snack's icon hangs a little lower** on the HUD, clear of Baldur Shell's. New setting: `SnackHudDrop` (28).

## 0.11.33

**The perks' cursor, working this time.**

- **The Blessing page's perks can be stood on.** In 0.11.32 the cursor still went from arrow to arrow: the mod looked for the page's controls under the wrong name.
- **The page waits its turn.** If the inventory is already open when a challenge's perk is to be shown, the Blessing page opens once it's closed. Before, it didn't open at all.
- **Midnight Snack's bell hangs the right way up** on the HUD.
- **The Knight turns to face the Retainer** as the bell is rung, when there's only room for them behind.

## 0.11.32

**A cursor for the perks, and a snack that keeps to its menu.**

- **The Blessing page's perks can be stood on.** Up and down goes between them, and left and right to the page's arrows. Pressing one does nothing yet. After a challenge the cursor starts on the perk just unlocked; otherwise on the first.
- **Midnight Snack keeps to the charm screen.** The shoulder buttons don't turn the page, and the cursor no longer goes off the end of a row to an arrow that isn't shown.
- **The snack's screen says what it doesn't do.** A note under the charms: no masks mended, and nothing new from lifeblood charms until the next bench. Lifeblood Heart, Lifeblood Core, Joni's Blessing, the Hearts (Fragile and Unbreakable) and Baldur Shell each have a line of their own there, in place of the trade value. None of it shows at a bench.
- **The throne doesn't ring a bell that's on the floor.**

## 0.11.31

**Midnight Snack opens its menu, and the host has a second wind.**

Midnight Snack:

- **The charm screen opens** with the QoL mod installed too. QoL has its own check for when the inventory may open, and turned it away.
- **Tiktiks and crawlers walk on properly** after the bell. They're stopped between steps now, never halfway round a corner.
- **The music crosses over** in a quarter of a second each way, in place of cutting.

The host:

- **Two leaps.** His own, and a short one that looks the same until he's in the air.
- **He rings again at half health.** The Retainers answer, and a Kingsmould comes in from the right. Both have to fall.

The hall:

- **Sitting on the throne ends it,** as a dream fight ends: the view goes white, and the Knight wakes on Dirtmouth's bench. With the bell picked up first, the hole in the floor is still a way home.
- **"Claim"** is the word over the throne and the fallen bell. The theme that plays for sitting there a while doesn't any more.
- **The walls are at the platform's edges,** and the view stays level across all of it. When an edge is in view, guests come along the hall's floor and hop up.
- **The Retainers and the tables stand on the floor,** and in front of the throne as it comes forward. The bell stands next to the throne, clear of them.

New settings: `SnackMusicFade` (0.25), `DinnerPrompt` ("Claim"; replaces `DinnerBellWord`), `DinnerShortLeap` (9), `DinnerShortLeaps` (0.5), `DinnerGuard`, `DinnerGuardHealth` (80), `DinnerGuardAt` (0.5).

## 0.11.30

**The Excess's dinner, after its first play.**

- **The way in is through the floor.** The Knight jumps up out of the hole at the hall's left end, as one comes up to the throne room in the base game, and lands to its right. Dropping back down it is the way out. Before, they stood at the hall's edge, and a step to the left led home.
- **"YES CHEF."** As the bell rings, every Retainer bows at the same moment, with the cry they give the Knight in the White Palace, all six voices as one.
- **The host's weight is felt.** Each time he lands, a Knight with their feet on the floor is staggered for just under half a second, wherever they are, and a Focus is broken. Being in the air or in the middle of a dash avoids it. It costs no masks by itself.
- **The bell can be knocked off.** Once the host is beaten, a blow takes it off its stand. It falls, rings as it bounces, and can be picked up. Sitting on the throne still claims it too.
- **The bell on the HUD.** A small bell hangs at the lower right corner of Midnight Snack's icon while it can still be rung. Once it's rung the bell is gone and the icon is grey. In a guardian's room both are grey.
- **The hall is lit.** The dark that closed in on the Knight by the throne is gone, and so are the screen's darkened edges there.

New settings: `DinnerStagger` (0.45), `DinnerCryVolume` (0.9), `DinnerBellWord` ("Take"), `SnackBellSize` (36).

## 0.11.29

**The Excess's medium course: a royal dinner party. Its reward is Midnight Snack, and overcharming has no ceiling.**

- **The dinner.** Dirtmouth's left exit leads an Excess to the Pale King's throne room. The King is long gone, and a Gorgeous Husk has his seat, at the back of the hall and a little out of focus. He rings for each course, the Royal Retainers bow, and the guests come in from both ends: two Cowardly Husks and a Husk Dandy, then two Gluttonous Husks, then the host himself. Once he's beaten the throne comes forward. Sit on it to finish. Nobody there drops Geo.
- **Midnight Snack.** Once a descent, press Dream Nail + Down on the ground. A Royal Retainer comes in a flash of white and the charm screen opens, as at a bench. The room holds still meanwhile, and its music waits while "Safety" plays. It doesn't heal, and it can't be used in a guardian's room. The Retainer's picture from the Hunter's Journal shows on the HUD whether the bell can still be rung.
- **No ceiling.** The Excess can always put on one more charm at a bench, however many notches are filled. In place of double damage, each hit costs 1 mask more for every 3 notches over the limit, or part of 3.
- **Unbearable and Thick Skin are gone,** with nothing left for them to do. The charm screen reads "OVERCHARMED +1", "+2" and so on: what each hit costs on top. From +2 it turns crimson.
- **Same Again** is now named as the Excess's own perk: a Charm Token buys a second copy of a charm.

New settings: `ExcessHurtEvery` (3), `DinnerCourse` (on), `DinnerStart` (1), `DinnerStarters`, `DinnerMain`, `DinnerThroneDepth` (6), `DinnerThroneSize` (0.85), `DinnerThroneComes` (1.8), `SnackBellPitch` (1.35), `SnackMusic` (on), `SnackMusicVolume` (1), `SnackGrace` (0.8), `SnackHudSize` (84). Gone: `ExcessDoubleName`.

## 0.11.28

**The training ground starts over at a blow.**

- **A switch that resets everything.** Godhome's round switch stands right of the dummy, as far from it as the stump is on the left. Strike it, and Storm Cloak is ready at once, soul and masks are full, and the chain and its charges are gone. It can be struck again a moment later.
- **The dummy can be passed under.** What hurts to touch is as high as the dummy itself now, so walking, dashing and Crystal Heart go by beneath it. Jumping into it still counts. In 0.11.27 it reached the floor.

## 0.11.27

**The training ground and the Sage's HUD, after the first practice session.**

- **Running into the practice dummy** counts as running into a foe, but costs no mask. With Storm Cloak on, it takes one of the Cloak's blows. Without it, the Knight is staggered with the usual sound, and the chain breaks. The Knight's own ways of avoiding a blow work on it too. Nothing moves the dummy from its place, not even Cyclone Slash's pull.
- **The stump there only stores charges.** It no longer leaves a static charge on the nail for the next blow, so it can't add to a combo. It stands half as far again from the dummy, and crackles half as loud.
- **The charges are over Storm Cloak's icon** on the HUD, between it and Resonance's marks.
- **The nail arts are on the HUD,** under Storm Cloak's icon: each one the Knight knows, in the game's own pictures. They're lit while an art would call lightning, with a glow while a charge would pay for it, and faint otherwise. The one that calls lightning swells.
- **Storm Cloak's lightning is calmer.** While it's worn, one faint arc at a time passes over the Knight, about twice a second. There were seven a second, each with its sparks, and the Knight was hard to see. Putting it on and turning a blow back are smaller too, and so is the lightning over its icon.

New settings: `StormTrainingBuzz` (0.5), `SageCloakFlicker` (0.5), `SageCloakShine` (0.6), `SageArtsHud` (on), `SageArtsHudSize` (38).

## 0.11.26

**The Sage's climb is every Sage's now, and it leads to a training ground.** The user has played it from end to end, so it's out of dev mode.

- **The training ground.** Once the climb is done, Dirtmouth's right exit leads to the training dummy by Oro's hut, in Kingdom's Edge, in its place. Walk out the way you came in to go home. Nothing is at stake there.
  - **The dummy counts as a foe.** In the game it's a prop, which lightning passes by. Here spells on it chain, lightning finds it and stuns it, and the nail gets soul from it. It never falls.
  - **A stump of Lurien's stands by it.** Each blow of the nail on it stores one charge, 3 at most.
  - **The soul totem** in the hidden part of the room never runs dry.
  - **The breakable floor holds,** and the two giant hoppers that the game sends after 25 blows stay away.
  - Dirtmouth's lift up to that exit runs from then on, if its lever hadn't been thrown.
- **The tower's long window goes altogether** as Storm Cloak's lightning breaks it: glass, frame, rain and wall. The Knight can go out by it. The spikes on the roof below, and leaving the scene, put them back at the top by the telescope.
- **The watchtower's cracks** are at 70%. They were at 90%.
- **The Shade's music** is muted in the climb. The game plays it in every room, turned down, and it may be the faint notes the user heard.

New settings: `StormTraining`, `StormCrackLight` (0.7). Dev menu: "Sage's right exit, climb done" has the climb again.

## 0.11.25

**The Sage's climb, after 0.11.24** (the user's notes). Still dev mode only.

- **The telescope goes dark with the rest as the nail is raised.** It's lit only for its own lightning.
- **The lift stops as Storm Cloak's lightning strikes,** and goes on once the card is closed.
- **Both powers come with 3 charges,** to be tried at once: Stormblade's as the nail is raised, and all 3 again after Storm Cloak's strike. They show on the HUD before the Cloak's icon does.
- **The telescope's prompt says "Ruminate"** (`StormScopeWord`). For now: the word isn't settled.
- **No music in the climb, for certain.** The user may have heard a few faint notes of the City of Tears every ten seconds. Lurien's room has no music of its own, so what was playing before it played on there, turned down. It's stopped now, and any music that still starts is stopped and named in the log.
- **The rain no longer repeats every ten seconds.** Each of its loops plays twice over, the second a little slower.

## 0.11.24

**The Sage's climb, after 0.11.23** (the user's notes). Still dev mode only. Every picture and sound added is the game's own, unedited.

- **Stormblade is taken with the nail raised.** After waking, the Knight holds the nail up, lightning strikes it, and it runs along the blade until the card. The pose is the end of the Great Slash, held: the game has no clip of a nail held straight up. `StormRaise` turns it off.
- **Room 1: the stumps crackle with the Charged Lumafly's `zap_bug_pt1`** in place of Uumuu's sound. It gathers, and the shock shows as it peaks. Uumuu is no longer loaded for it.
- **Room 2: struck armour holds its charge for 4 seconds.** It was 3.
- **The telescope stays fully lit** as the lightning comes down it, though all else goes dark.
- **The statues' eyes can be heard.** A soul totem's waking is nearly all below 60 Hz, which few speakers give. Godhome's round switch (`gg_sphere_switch`) sounds over it.
- **Storm Cloak's strike builds for 2.6 seconds:** five claps, each sooner and louder, with a light shake throughout. Then the world stops for 0.8 seconds.
- **No candles in Lurien's room.** He studies lightning now. The lumafly lamps stay.
- **The HUD's lightning** skips one more picture, which had some black round its edges.

Settings: `StormRaise`, `StormBuilds` (2.6) and `StormEyeSound` (1.5) are new. `StormStop` (0.8) replaces `StormFreeze`, and `StormArmourHolds` (4) replaces `StormKnightCrackle`.

## 0.11.23

**The Sage's climb, room 3, after its first play** (the user's notes). Still dev mode only. Every picture and sound added is the game's own, unedited.

- **Lurien sleeps quietly.** No dream particles rise from him.
- **The lift waits.** Once the Knight has ridden up and stepped off, its levers do nothing until the telescope has been looked through.
- **The statues only light their eyes.** No sparks, and no charge for the nail. Each wakes with the sound of a soul totem waking (`soul_totem_awake`), in place of `dream_gate_fail`.
- **The telescope's strike.** All goes dark but the lightning and a little about the Knight, with Soul Master's thunder at full volume. It cuts to black with the sound of the landing, and the Knight is out for about two seconds longer.
- **Storm Cloak's strike builds up.** Three claps come closer and louder, with lightning outside the window. Then the bolt, the same great thunder, and the world stops for 0.3 seconds, the lift with it.
- **Storm Cloak's card** shows the HUD's icon, with its lightning behind it.
- **The HUD's lightning** no longer shows the picture with a solid black square behind it.
- **No pausing over an item card.** The game blocks it for its own cards. Ours didn't: Storm Cloak's, Resonance's, the Training Voucher's, the poster's and the Pale Plancha's.

New settings: `StormOut` (4.6), how long the Knight is out, and `StormFreeze` (0.3), how long the world stops.

## 0.11.22

**The Sage's climb, room 3: Lurien's room. The climb is whole.** It stays in dev mode until it's been played from end to end.

- **The ride up.** The knights' room leads on to his. Nothing fights there. Three statues of him stand by the lift, and each one's eye lights as the Knight passes.
- **The telescope.** Look through it, and the game's own view opens. A second and a half in, lightning comes down it: the Knight is flung back, flops onto the floor, and it cuts to black. They wake mended and full of soul, with Stormblade.
- **The way down.** Half way, a great bolt breaks the tower's window and finds the Knight. They keep their feet this time, and have Storm Cloak for it.
- **Both can be used at once.** Then the lift, the door and Dirtmouth, on their own feet. Nothing bars the way.
- **Lurien sleeps on.** His seal, the way into his dream and the husk by his bed are away for the climb.
- **Dev menu:** "Sage's climb: begin in" has his room too.

Every picture, sound and film in it is the game's own, unedited. New setting: `StormScope` (1.5), seconds of the view before the lightning.

## 0.11.21

**The Sage's climb, after 0.11.20** (the user's notes). Still dev mode only.

- **The stumps show and sound their lightning.** The shocks behind them are two thirds larger, and they crackle, louder with each shock and the nearer the Knight is (Uumuu's own `uumuu_is_zapping`, unedited).
- **Room 2: lightning doesn't hurt the Knight there.** In the thick of the fight, armour about to be struck looked too much like armour holding a charge. The bench in the watchtower still bites.
- **Room 2: the soul totem is in the alcove over the hall,** where the chandelier's rope was, and the ceiling that leads there breaks again. The rope and its winch are gone for the climb, so the chandelier can't be dropped.
- **Room 2: the windows are gone once they break,** glass, lead and all. The picture of a broken one, cut from the game's own, is out until the user draws theirs.

New setting: `StormBuzz` (0.7), how loud the stumps crackle.

## 0.11.20

**The Sage's climb, after 0.11.19** (the user's notes). Still dev mode only. Every picture and sound added is the game's own, unedited.

**Room 1 and the watchtower.**

- **The first strike breaks the bench,** so that nobody takes it for a seat. The broken one is the game's own, of the same bench (`broken_bench_02`, from `Ruins2_07`).
- **The bench holds its charge until the nail takes it,** even if the Knight leaves the room. It was 2 seconds.
- **It shows it far more:** twice the sparks, a paler, brighter glow, and the statues' shocks going off behind it.
- **A statue struck with nothing on the nail is heard** (`dream_gate_fail`), and its eye's light goes by the sound. More blows while it's still playing only ring.
- **A stump's light comes up over a quarter of a second,** and stays as bright as a struck eye at its brightest.
- **A fifth statue** stands in the doorway from the old arena to the great shaft, where the lever and its gates were. The gates are gone.

**Room 2, the Watcher Knights.**

- **Lightning gives soul.** Nothing else could, so there was no way to mend. Taking a charge from the armour gives 11, and a bolt on a knight gives 22: a mask's worth between them.
- **A soul totem by the lift,** before the doors: the last chance to fill up, and a sign that it's needed.
- **Lightning strikes the armour itself,** and not the air over it.
- **Armour that holds a charge glows faintly,** with the same shocks behind it as the stumps.
- **The hall is darker.**

`StormNight` has one more setting for each room: `StormNight2` (0.3, the knights' hall) and `StormNight3` (0.3, Lurien's room, when it's built). New: `StormKnightSoul` (22), `StormArmourSoul` (11). `StormCrackle` is gone.

## 0.11.19

**The Sage's climb, after 0.11.18** (the user's notes). Still dev mode only.

**Room 1, the stair.**

- **The way back from the watchtower is a new one.** A gate shuts behind the Knight in the top hall, the gap in its floor is open again, and the statue that stood up there now bars the corridor below. From him the way goes on down through the old arena, whose gates open once he's been struck, and out to the great shaft.
- **It's dark.** The lanterns are out. What lights the room is the lightning: the stumps, a charged nail, a flash at the door, and, for a moment, the eye of a statue struck with nothing on the nail. The Knight alone sees only a little way.
- **The nail holds a charge for 12 seconds,** up from 10, for the longer way round.

**The watchtower.**

- **The first two strikes are out of sight, and the third is at the window.**
- **After that each strike has its odds:** half are out of sight, a quarter go straight to the ground outside (new), and a quarter are at the window, or the bench once it's broken. The first after the glass breaks is still the bench's.

**Room 2, the Watcher Knights.**

- **Three of them:** one, and when it's down two more, one right after the other.
- **The windows break partway in,** once the player has had a few seconds of seeing their blows ring off.
- **The glass falls where the windows are,** far behind the hall, and none of it lands by the Knight.
- **The background is half as bright once they're gone.**
- **A bolt holds a knight half as long again** (1.05 s), and the shock on it is a quarter larger.
- **Only the player hurts a knight:** a strike on the armour no longer jumps to one standing by it.
- **The knights asleep in the background are gone,** nine of them, and so are the two husks in the rooms beside the lift. (The grub there went in 0.11.18.)

`StormKeeps` (12) takes the place of `StormCarry`. New settings: `StormNight` (0.85), `StormKnightTries` (4), `StormKnightStun` (1.05), `StormHallDim` (0.5).

## 0.11.18

**The Sage's climb, room 2: the Watcher Knights.** The stair's top exit leads on to their hall. Still dev mode only, as the climb isn't finished.

- **Two of them,** and nothing but lightning hurts them. Nails, arts and spells ring off. Four bolts fell one, and each holds it still for a moment.
- **The first one's roar brings the great windows in,** and the storm with them.
- **The four suits of armour that don't wake are the iron in the room.** Lightning strikes one after another, with a second's warning. Swing as it falls, or while the armour crackles, and the nail is charged. Strike a knight with it.
- **A strike also hits whoever stands by the armour:** the Knight, or a Watcher Knight.
- **Save and Quit is allowed at the top of the lift,** until the doors shut. That's the last chance to turn back.
- **What can be taken in the room is put away for the climb** (the chest, the grub, the item over the hall), and the wall that leads to the chandelier's rope holds.
- **Dev menu: "Sage's climb: begin in"** starts an attempt at the knights.

**The watchtower** (the user's notes on 0.11.17).

- **Every strike is heard.** The lightning picks between two of the Charged Lumafly's sounds, and one of them is the sound of it gathering, nearly silent for its first half second. Only the strike itself is used now, for all of the Sage's lightning.
- **Some lightning is far away:** a small, short flash of white at the edge of the screen, and late, low thunder. About half of the strikes are like that until the window is broken, never two running, and a few come between the bench's afterwards.
- **The Knight is always put back a little to the left of the bench,** never on the roof.
- **The long part of the roof is a touch higher,** level with its curved end.

New settings: `StormStart` (1), `StormKnightHits` (4), `StormKnightBetween` (4.5), `StormKnightCrackle` (3).

## 0.11.17

**The climb's watchtower, third round** (the user's notes on 0.11.16).

- **Catching a strike at the bench makes a sound.** A nail swung as the lightning fell took its charge silently; only a swing into the crackle afterwards was heard.
- **The roof's pieces line up,** with the spikes standing on it and no black band between. Nothing hangs in front of it on the right any more. `tools/look.py` had drawn trimmed pictures in the wrong place, which hid this.
- **The roof's spikes are real.** The game's pictures of them have no shape of their own, so until now they did nothing at all (0.11.16 said they hurt: they didn't). They hurt as spikes do, and a nail rings and bounces off them.
- **The City's rain is heard in the room,** indoors at first, and outdoors once the window has gone.
- **The window's cracks are white,** and the second blow's reach every edge. Each of the three blows cracks aloud, with the sound of a City lantern breaking.
- **No lightning while the window breaks.** It waits from the second crack on, and the next bolt after the glass goes is the bench's. The strike on the glass and the white flash at the third blow are gone.
- **No rain blown in.** The Knight holds still in the focus pose instead, braced against the wind, and isn't pushed back.

New setting: `StormRain` (1).

## 0.11.16

**The climb's watchtower again** (the user's notes on 0.11.15).

- **The camera stays put after a fall.** The game's respawn sets it loose, and only catches it again if the Knight had left the part of the room that holds it. The same went for any sealed exit that puts the Knight back, in descents too, so all of them are mended.
- **Nothing unseen to climb outside the window.** The walls to the left and above are gone. Going out of view on any side puts the Knight back, as falling does. Everything of the bridge's that was hidden but could still be touched is off as well.
- **The last of the bridge's pictures are gone:** the rags that hung in the air to the left, and the pipes.
- **The spiked roof of Lurien's tower is on the watchtower,** out of the same pieces, which this scene already had. Its spikes hurt. The view is a little higher, to show it, and goes up with the Knight outside.
- **Breaking that first window is a greater moment.** The cracks stay, and spread over the whole pane at the second blow, as the wind starts to get in. With the third, lightning strikes the glass from outside, the world stops, and the pane comes in with the rain behind it. The Knight is pushed back, the lanterns gutter, and a great bolt takes the bench. The glass in the rooms above will break more plainly.

## 0.11.15

**The climb's watchtower** (the user's notes on 0.11.14).

- **Once the window is broken, the lightning strikes the bench.** It's iron. It crackles, and charges the nail. Nobody can rest on it from then on.
- **The window's frame goes with its glass.**
- **The Knight can walk out of the hole.** They're put back once they've fallen past the bottom of the screen, at no cost.
- **The bridge over the room is gone for the course,** with everything on it and under it. Plain black stands in for a roof until one is picked.
- **The screen darkens half as much** at a strike.
- **The statues' feet are behind the floor's edge** and not in front of it, in every doorway.
- **No more lumaflies behind the stumps,** only the shocks: small ones every 2 to 3 seconds, and a large one every 5 to 9 or when the nail strikes.

`StormDim` (0.4) takes the place of `StormDark`.

## 0.11.14

**The climb: a window with the storm behind it** (the user's notes on 0.11.13).

- **The top hall's left door leads on, as it does in the base game,** to the watchtower with the bench. Lightning strikes its window from outside, and the glass keeps it out. The glass cracks when struck, and the third blow breaks it. Then the lightning comes in.
- **The metal spire is gone.** The same thing stands all over the tower, so nothing marked it as the one that mattered.
- **A charge isn't lost on the way between rooms,** and doesn't run out while one loads.
- **Far less electricity on the screen.** Sparks are under half the size, and there are fewer of them. The swarms behind the stumps are smaller, and go off every 5 to 9 seconds in place of every 2. Lightning strikes every 5.5 seconds (3.8 before).
- **The statues are smaller,** and stand in their doorways instead of in front of them. Nobody can get over them all the same.

New settings: `StormBetween` (in place of `StormEvery`), `StormCrackle` (in place of `StormLive`), `StormSparks`.

## 0.11.13

**The climb's first room, after its first play** (all the user's notes).

- **The Knight starts at the foot of the stair** and works their way up to the open door. Statues of Lurien bar the way on, and nothing but lightning moves them.
- **The player starts the lightning.** It's storming outside the door: flashes, far thunder, rain that gets louder on the way up. A metal spire in the hall sparks at every flash. The nail drives it along the floor, and once it stands in the doorway the lightning strikes it.
- **Lightning breaks a statue.** Charged lumaflies swarm behind the stump, and the nail takes a charge from it. The statues bar their doorways themselves, so the gates are gone.
- **The statues stand clear** of what hangs from the roof. The one in the hall is a little shorter, and the rest are in front of everything in their doorways.
- **The screen goes dark as lightning strikes in view,** all but the lightning.
- **Quieter thunder,** from Godhome's Land of Storms in place of Soul Master's.
- **No music in the climb.**
- A charge lasts 10 seconds (8 before), since the way down is longer.

New settings: `StormCarry` (in place of `StormHold`), `StormThunder`, `StormDark`.

## 0.11.12

**The Sage's hard course, its first room.** Dev mode only until the climb is whole: a Sage's right exit from Dirtmouth leads to it, and its top leads home. It gives no favor yet. Other runs keep the test course.

- **The nail carries the lightning** (user). It strikes in an open door. A nail swung there as it falls, or into what it leaves crackling on the ground, takes a charge, which lasts 8 seconds. It's the static that Stormblade has always had, lent for the course.
- **Statues of Lurien take it.** Strike one with a charged nail and the lightning goes into his eye, and the way he guards opens. He keeps it: strike him again for another charge (user).
- **The room** is the stair below the spire (`Ruins2_01`), in by its left door. Four statues, three gates. One guards nothing: a charge won't last without him.
- **No nail art is needed** to begin it (user).
- Only the tower's sentries are left in the room. A charged nail that hits one spends its lightning on them.
- Descents still use this room as before.

New settings: `StormCourse`, `StormHold` (8), `StormEvery` (3.8), `StormLive` (1.6).

## 0.11.11

**The Sage's two perks play together** (the user's rules, before their hard course is built).

- **Resonance stores charges for the lightning.** Once all three spells have landed in one chain, every spell after that which gives soul back stores a charge too, three at most. There are none before that, so that it can't snowball early. They show as lights under Storm Cloak's icon, and stay until they're spent.
- **A nail art's lightning takes a charge** in place of its 33 soul, if there is one.
- **Storm Cloak takes all three charges,** or 99 soul without them.
- **All three arts' lightning gives soul,** 6 for each foe struck. Only Great Slash's did. Their own cuts give what they always have.
- **Nail arts, their lightning, and a blow that the Cloak turns back all hold the chain's 5 seconds.** None of them counts as a spell.
- **Each different spell that lands while the Cloak recovers takes 2 seconds off its wait.** Nothing mends it while it's worn.

New settings: `SageChargesMost`, `SageArtCharges`, `SageCloakPrice`, `SageChargesBreak` (`true`: charges are lost with the chain), `SageCloakQuicken`.

## 0.11.10

- **A totem is struck once by a cast.** Dive and Shriek touch it with several bodies. The one that finishes a room's puzzle lights again at once, so the same Dive struck it a second time and its sound was heard twice as the door opened (user).

## 0.11.9

- **Quickened Mind is called Resonance now** (user). It's what its course came to teach: different spells in harmony are worth more than each alone. Its rule and its words haven't changed. In the code and the settings it keeps its old name, so that saved settings still count.
- **The shaman lights up once he's ready to be struck**, as a soul totem does (user): his eyes open, a light glows behind him, and soul rises from him. They go out as he comes to rest.
- **His chord fades over a second** after it has held for one (user; half a second before).

## 0.11.8

- **The shaman's whole chord holds for a second after he's struck**, then fades over half a second as he slows and comes to rest, and the orbs go out with it (user). It had begun dying away at once. He can be inspected after that, not before.

## 0.11.7

- **The shaman's chord is half as loud again** (user). Its setting is now `MindCourseHumVolume`, 0.6, in place of `MindCourseChordVolume`: saved settings keep their old numbers, so a new default needs a new name.
- **The shaman takes a cast of his own.** The one that struck the last totem could reach him as well, and finished the course before the whole chord was heard.
- **Once he's been struck, casting the same spell twice running loses nothing.**

## 0.11.6

**The shaman's chord is made of the game's own sounds** (the user's idea, and their pick).

- **Its notes are the hum of Godhome's pantheon doors**, a clip the game calls `tuning_fork_option_2`, at five pitches. Before, they were generated.
- **The dreamshield's shimmer joins once all five orbs are full**, filtered to the two of its tones that fall in the chord.
- **Each note holds steady.** The hum's own slow swell is evened out, and the other door hums, which pulse four to five times a second, aren't used.

The mod loads one more room as the game starts, `GG_Atrium`, for the hum. New setting: `MindCourseShimmer`.

## 0.11.5

**The Sage's medium course, a fifth round** (the user's notes).

- **The last room's totems ask for no spell in particular again.** 0.11.4 gave them room 2's signs by mistake, one of them hidden behind a ledge. Any spell strikes any of them, as long as it isn't the one cast just before.
- **The same spell twice running loses the chain there as it's cast**, whether or not it strikes anything.
- **The shaman's chord ends.** Struck, it rings out over about 4 seconds, and goes at once when he's inspected. In 0.11.4 it came back and never stopped.

## 0.11.4

**The Sage's medium course, a fourth round** (the user's notes).

- **The last room asks for different spells too.** The same spell twice running loses the chain, and every totem lights again. Two spells in turn are enough, and the order is the player's own.
- **The shaman hums a chord.** Each orb adds a note and all of them hold together; with all five the whole chord swells, and it rings out when he's struck. The notes (G, D, B flat, C, F) were picked by measuring the City of Tears' own music, so they'd sit over it. The course still has no music. In this room the chimes climb through the same notes, so that they never clash.
- **He blurs as a tuning fork does**, wider with each note, in place of shaking. Once struck he comes to rest as the sound dies.
- **Inspecting him is enough.** He no longer asks whether to examine him closely: the Knight looks up, and he wakes.

New setting: `MindCourseChordVolume`.

## 0.11.3

**The Sage's medium course, a third round** (the user's notes).

- **A totem goes dark once it's struck, and stays dark** until the chain is lost or the room's puzzle is complete. Then they all light at once.
- **A spell's mark now tells the truth in the Soul Warrior's room.** What couldn't be struck twice running there was the target, so a second spell on him paid nothing while its mark promised 33. The rule is now the one the marks show: any spell pays in full but the last one cast. In the first and last rooms, whatever is lit pays.
- **Shade Soul bursts on a totem**, lit or dark, instead of flying through.
- **The shaman's orbs are larger and much denser**, in the same black. A full one shivers and sends out dark rings. With all five full they play a run of notes, over and over, and the shaman shakes in his crystal until he's struck.
- **The perk is collected from the shaman, as Shade Soul is.** Striking him wakes him. Then he can be inspected, and the base game's own scene plays: the question, the scream, the black orbs. The item card shows Quickened Mind, with the user's words for it, and the Knight goes home from there. The token beside him is gone.
- **No Follies in the last room.** They kept appearing near the shaman for a few frames.

Gone: the setting `MindCourseFollies`.

## 0.11.2

**The Sage's medium course, a second round** (the user's notes).

- **The second totem stays dark until the first has been struck**, and room 1 takes one totem a cast. Shade Soul could still fly from the one to the other as it faded.
- **The Soul Warrior's wounds are counted over his head**: three marks, one filled with each third of his health. When the chain is lost they swell and go out, and he's heard healing: the Knight's own sound, lower.
- **The shaman's lights are black orbs now**, the ones he gives Shade Soul with in the base game. Pale ones were lost against the white behind him. Once all five are full they beat together.
- **The dots under the spells' marks are gone.**
- **The chime climbs in the course and nowhere else.** In descents Quickened Mind sounds as it did in 0.11.0. In the course it's a little louder, and starts from the note it had there at first: 0.11.1 had started it lower.
- **The words at the course's end are the user's.**

**The mouse pointer error is fixed, and it was this mod's.** After loading a save without opening the blessing menu, using the mouse in any menu filled the log with an error a frame. The difficulty slider's click areas (0.10.12) went on the game's list of things to click while their page was still hidden, and stayed on it after the page was gone. They no longer do. If another mod's picture is ever left there, it's taken off the list, and the log says whose it was. (0.11.1's search for the cause had an error of its own.)

New setting: `MindCourseChimeVolume`. Gone: `QuickenedMindChimeClimbs`.

## 0.11.1

**The Sage's medium course after its first play** (the user's notes, from going in blind).

- **Room 2 asks for different spells.** Each of its five totems answers to one spell and wears that spell's sign above it: Soul, Dive, Shriek, Soul, Dive on the way up. The same spell twice running pays nothing, which is Quickened Mind's own rule. A totem struck by the wrong spell shakes its sign.
- **All three spells are lent for the course**, fully grown, since most Sages come to it before Dive. They're gone again on the way out.
- **The marks make an entrance.** At the first totem struck they come up large in the middle of the screen, then go to their place by the soul vessel. Until then they're away.
- **The second totem stands at the hall's far end**, under the way through the wall. One cast could go through both where they were, and solved room 1 by itself.
- **The chime climbs a half step with every cast that pays**, an octave at most, and starts over with the chain. It does so for the favor too, so that what the course teaches still holds after it.
- **The Soul Warrior is alone**: no Follies. The nail rings off him, always. A cast takes a third of his health at most, whichever spell it is.
- **The gate behind the Knight stays shut** once his fight begins.
- **Five lights hang over the shaman**, one lit with each totem struck in the last room. They go out when the chain is lost.
- **The way down at the hall's near end is floored over.**
- **No music in the course.** The City's came up for a moment on the way in.
- **The words at its end are short.** The Blessing page has the detail.

**The save file screen shows a Borrowed Light run's blessing**, its charm and its name, on the Geo's line. (User.)

The log now names the cause of a mouse pointer error that filled the last one (478 times, in one save's Dirtmouth).

New settings: `MindCourseSpells` (`false`: no spells lent, and room 2 as it was), `QuickenedMindChimeClimbs`. New tool: `tools/look.py` draws a room's scenery from the game's files.

## 0.11.0

**The Sage's medium course**, the first build of 0.11. It awards Quickened Mind and is played by Quickened Mind's own rules, in the Soul Sanctum's hidden wing. (The four rooms' outline was approved by the user.)

- **One spell is enough.** Soul totems stand in for different spells. A cast gives its whole cost back when it strikes something other than the last thing struck, and nothing when it strikes the same thing twice running. The Knight carries the soul for one cast, and neither the nail nor any charm gives more.
- **1. Vary it.** Two totems and no clock. Strike both and the wall gives way.
- **2. Keep it going.** From here the chain lasts 5 seconds. Five totems lead along the hall and up the shaft, and the door at the top stands open only while a chain that has struck them all is alive.
- **3. Don't get hurt.** A Soul Warrior, the Follies that come to him, and one totem. Any damage loses the chain, and his wounds close whenever there's none.
- **4. All of it.** Five totems up the far side and along the hall above, with Follies about, then the shaman in the crystal, in one chain.
- **Losing the chain costs time and nothing else.** The totems light again, and once the Knight is out of soul the room's first totem sends back enough for a cast over 3 seconds.
- **A totem is lit while striking it would pay**, and a foe has a pale light behind it. Quickened Mind's marks and chime are lent for the course, with a dot under the marks for each totem, bright once it's struck.
- The Knight's own soul is put by on the way in and given back on the way out. Foes in the course drop no Geo.
- It opens as the medium test course did, by Dirtmouth's left exit with both halves of the Mantis Claw. Every other deity keeps the test course.
- Options > Mods > Borrowed Light has "Sage's course: begin in", for dev mode.

New settings: `MindCourse` (`false` brings the test course back), `MindCourseRefill`, `MindCourseWarriorHealth`, `MindCourseFollies`, `MindCourseStart`.

## 0.10.27

**An abandoned descent takes back everything but its ability.** (User.) Geo and charms already went back; now so do the rest.

- **Mask shards, vessel fragments, Pale Ore, charm notches and Charm Tokens** return to what they were at the well. A shard that completed a mask takes the mask with it, and a fragment its vessel.
- **Grimmchild's growth** from a guardian goes back too, as it takes the place of the Pale Ore.
- **Each pickup is there again on the replay**, where it lay: a hidden cache's choice, what the guardian left in its arena, and what Tiso, Cloth and Myla gave.
- **Geo pickups are there again as well** (the 100 Geo in place of the base game's charms and shards, Zote's and Emilitia's gifts). Their Geo already went back, but they stayed taken.
- What's bought or spent in town on a pocket bench's visit stays. Pale Ore that was found in the descent and spent on that visit isn't laid out a second time.
- If a notch goes back while a charm is using it, the last charm put on comes off, so the Knight isn't left overcharmed. A Knight who was overcharmed already stays so.
- A descent begun on an earlier build gives back its Geo and charms only.

## 0.10.26

**Quickened Mind's chain has to be earned.** (User.)

- **It's forgotten after 5 seconds without a spell doing harm**, so it won't last from one fight to the next. The white drains out of the marks as the time runs, and any spell that hurts a foe fills them again.
- **Any damage to the Knight breaks it**, to begin with. The marks shake. A blow that Storm Cloak turns back does no damage, so the chain holds.
- A spell already on its way is still paid what it was promised.
- Its description says so.

New settings: `QuickenedMindHold`, `QuickenedMindHurtBreaks`.

## 0.10.25

- **Quickened Mind is the color of the Sage's lightning**, a white barely blue, in its orbs and its marks. It was violet, which the game keeps for overcharming; its soul is white, and none of the Soul Sanctum's pictures that were measured had any violet. (Raised by the user.)
- **Its chime is half as loud** (user).

New setting: `QuickenedMindChimeVolume`, in place of `QuickenedMindSoundVolume`.

## 0.10.24

- **Quickened Mind's orbs have no trails** (user): the chime as they land is the cue. They keep their size and violet glow.

## 0.10.23

**Quickened Mind, clearer and without an end.** (From the user's notes.)

- **The chain goes on for as long as the spells vary.** A spell gives back a third of its cost for each other kind cast since it was last cast itself. Going round all three keeps giving 22; back and forth between two keeps giving 11; a repeat gives nothing. It used to start over after the third.
- **The marks say what each spell would give back now**: "+11" or "+22" under it, white with a violet glow at its best, an outline while it would give nothing. A cast's number swells as it hits.
- **They're centered under the soul vessel.** Storm Cloak's icon moves below them while they're up.
- **The soul orbs stand out**: larger, violet, with a trail; a flash where they leave the foe and where they reach the Knight, and a chime as the first one lands, higher for two.
- Its description says the new rule.

New settings: `QuickenedMindGoesOn`, `QuickenedMindOrbSize`, `QuickenedMindSound`, `QuickenedMindSoundVolume`, `QuickenedMindHudMiddle`. Gone: `QuickenedMindHudLeft`.

## 0.10.22

**Quickened Mind** (the user's design), the last part of 0.10. It replaces Quickened, the Sage's medium favor, which cast spells 30% faster.

- **Different spells in a row give soul back.** The first is full price. A different second gives back a third of its cost, and the third kind two thirds; then the chain starts again. A repeat starts it over. There's no time limit.
- **It pays only if the spell hits a foe**, once per cast. A miss still moves the chain along.
- **The soul flies home from the foe** as soul orbs, each worth a third of the spell's cost: 11, or 8 with Spell Twister.
- **The chain shows by the soul vessel**: a mark for each spell the Knight has, an outline until it's cast and white once it's in the chain. As many as are lit, so many orbs the next different spell gives. Nothing shows until there are two spells.
- Flukenest's flukes count as their spell, and so does the great fluke's cloud with Defender's Crest.

**The Shell's opening:** "Safety" starts only once the Knight has landed, from its first note (user). It came up with the sky, faded and came back: high over Dirtmouth, the Knight is outside the town's music.

New settings: `QuickenedMindOrbs`, `QuickenedMindOrbsPerCast`, `QuickenedMindOrbSpeed`, `QuickenedMindHudLeft`, `QuickenedMindHudTop`, `QuickenedMindHudSize`. Gone: `SageCastSpeed`. Removed file: `Blessings/SageQuickCast.cs`.

## 0.10.21

**The Shell's opening, with the intros on.** (All of it the user's.)

- **The whole poem stays up 3 seconds longer.** The cocoon can be struck exactly when it could before, and the first strike sends the poem off early.
- **"Hatch" and the attack button's picture** come up at the foot of the screen after 5 seconds with nothing pressed, once the poem is gone. A strike puts them away; another 5 idle seconds bring them back.
- **The hatching is much louder**: Descending Dark's landing and a wet burst over the cocoon's own soft break.

New settings: `IntroPoemStay`, `IntroPromptAfter`, `ShellHatchBoom`.

## 0.10.20

- **The Shell's poem is in shades of blue** (user): the palest for the first line, to lifeblood's own for the third. In 0.10.19 the lines had the difficulty slider's colours.

## 0.10.19

**The Shell's opening, tidied.** (All of it the user's.) The first two hold with the intros on or off.

- **The cocoon hangs lower**, all of its blue in view, the end of its stem at the top of the screen.
- **Nothing of it is left behind**: the stem stayed over Dirtmouth's bench, and half of the shell dropped along with the Knight. Both are gone.
- **The poem is in italics, and each line weighs more than the last**: larger, then bolder, and in its difficulty's colour from the blessing menu's slider (white, gold, red).
- **Dev mode's options: "Unlock all difficulties"**. Any blessing starts at any difficulty, with as much of it as is built: Zealot shows the whole poem and otherwise plays as Devout.

New setting: `UnlockAllDifficulties`. Gone: `ShellHatchLookUp`.

## 0.10.18

**The Shell's intro, after a first look.** (All of it the user's.)

- **The camera pans aside for the credits**, where the Knight used to slide: their lifeblood goes along with them, and the sky moves as it should.
- **A quarter of the lifeblood** comes off them.
- **The credits are two blocks** that fade in and out in the same place, 5 seconds each. They rolled.
- **The poem's lines** have 3, 5 and 3 seconds.
- **It can be skipped** once it's been seen to its end, in any save. A press asks, a second one skips: in the poem, to the cocoon; in the sky, straight to the last fall.

New settings: `IntroPoemTimes`, `IntroCreditsTime`. Gone: `IntroPoemHold`, `IntroPoemLinger`, `IntroCreditsSpeed`.

## 0.10.17

**The Shell falls from the sky.** (The user's design; `Hub/DeityIntro.cs`, `Hub/ShellHatch.cs`.) Off unless **Play deity intro sequences** is on in the mod's options, which is No to begin with; off, a Shell run hatches as before.

- **The difficulty's poem** comes up a line at a time under the cocoon: one line at Follower, two at Devout, all three at Zealot. The cocoon can't be struck until it has gone.
- **The Knight falls out of the cocoon and keeps falling**, through the dark and into the sky over Dirtmouth, dripping lifeblood that streams up behind them. The player doesn't have them yet.
- **They drift to the left and the credits roll** up the right; then back to the middle, the HUD comes in, and they come down through the sky to the town and land flat in front of the bench, in a splash of lifeblood. The two lifeseeds are there. From the landing on they're the player's.
- Dirtmouth's music comes in with the sky.
- Quitting to the title before the hatching is over no longer leaves its flag set, which could have kept a second Shell run in the same session from hatching.

New settings: `DeityIntros`, `IntroPoemFade`, `IntroPoemHold`, `IntroPoemLinger`, `IntroSkyFade`, `IntroCreditsSpeed`.

## 0.10.16

**Charms go back with an abandoned descent, and the way out of the well.** (All of it the user's.)

- **An abandoned descent takes its charms back**, as it does its Geo (`Economy/LoopCharms.cs`). Whatever the Knight took in it comes off, and the choice is there again on the replay: a shrine's or a guardian's charms, or Quirrel's finds, lie where they were laid out, and the Fluke Hermit will deal again. Charms bought or traded in town on a pocket bench's visit stay as they are. A descent begun on an earlier build keeps its charms if it's abandoned.
- **After the first descent the Knight climbs out of the well to the right**, facing the sign to the plaza; after the others, to the left. It went by the way they last faced.
- The Shade Stroke's words after the training: "Release to **paint a stroke across** every foe within reach, one after another."
- The bumpers' screenshot now ends by saying that that was the whole joke.

## 0.10.15

**The Shade Stroke stops the world.** (All of it the user's, from playing 0.10.14.)

- **The world freezes while the strokes are painted**, one after another, 0.09 s apart; then it starts again and every cut lands in the same moment. The Knight is gathered from the ink just before. Who's struck, how many strokes and how hard are as they were.
- **The ink is over everything.** Nothing in the front or the back of a room hides a stroke. Only the room's own drifting particles, such as the Fungal Wastes' spores, pass before it, as they do before the Knight.
- **No white flash under it.** While it paints, the Great Slash's flash, its slash and its white backdrop stay away. With no foe in reach it's the usual Great Slash, with all three.
- **LT and RT never move the cursor** on the blessing menu, wherever it is. On the logo, they put the description away and slide the cards; it comes back once the cursor has left the logo and returned.
- **The training voucher** comes out before the Nailmaster speaks and is put away as the room fades back in after the training, before their last words. Say No and the Knight puts it away too.
- **Hold a bumper on the blessing menu** and something builds (`Blessings/BumperTease.cs`). Press the other one.

New settings: `ShadeStrokePace`, `ShadeStrokeHold`. Gone: `ShadeStrokeInterval`, `ShadeStrokeWet`.

## 0.10.14

**The Shade Stroke, and forcing a locked difficulty.**

- **The trained Great Slash is the Shade Stroke** (user; `Blessings/ShadeStroke.cs`). Sheo teaches it, and now it's painted: the Knight bursts into black ink and paints a brush stroke across each foe, and the ink gathers them back where they stood. Strokes are sized to their foe, move with it, and break into drops as they dry. They're Sheo's own strokes, turned to void, with the sound of his brush. Its targets, pace and damage haven't changed. Its settings are named `ShadeStroke…` now.
- **A locked difficulty can be forced** (user), as the game lets you overcharm. Keep confirming the card: it shakes harder each time, and on the sixth press it gives way and the run begins. Clear a descent and that blessing's tithe is found for good. What isn't built yet can't be forced.
- The difficulty slider is there from the start, so there's something to force. It used to wait for a blessing's tithe to be found.
- The first difficulty is called **Follower** (user), not Pilgrim.

## 0.10.13

**The blessing menu, after trying the slider (user).**

- **LT and RT slide the blessing cards** from anywhere on the page, and the cursor stays where it is. With the description open, they close it.
- The first difficulty is called **Pilgrim**, to go with Devout and Zealot. It was Normal.
- The difficulty and the Tithes stand a line higher, clear of Back and Go Alone. Both columns are a little further out, so the selection arrows clear the panel between them.
- Left from the logo goes to Back again.

## 0.10.12

**One box for a win, and a slider for the difficulty (user).**

- **A difficulty slider** at the bottom left of the blessing menu, across from the Tithes (`Blessings/DifficultySlider.cs`): Normal, Devout, Zealot. The next run starts at what it says. It replaces the Devout switch, and like it appears once a blessing's own tithe has been found.
- **It also picks which wins the cards show.** A card has the box round it, and its tithes' marks beside it, if you've won with that blessing at that difficulty. Move the slider from Devout to Zealot and the boxes of blessings won only at Devout go.
- **The box is the only sign of a win.** Devout's crest and Zealot's light are gone.
- **A run starts at the difficulty chosen, or not at all.** Before, a blessing whose tithe wasn't found yet started a Devout run without it. Now its card is fainter and the panel says why.
- Zealot is on the slider, but can't be started until it's built (0.12).
- Dev mode: "Show wins" is now everything, everything with all tithes, or a mix that changes with the slider.

## 0.10.11

**The blessing cards are kept clear for their art (user).**

- **Nothing is drawn on a card any more.** Devout's crest stands over the blessing's name, the tithes of its best win run down the card's right side, and the closed border's second line is outside the card. Zealot's light stays off it too.
- **The tithe marks can be hidden**: "Tithe marks by the cards", in the mod's options. Go Alone's panel and the Tithes page keep theirs.
- **Fixed: with Devout on, the Shell's text ran into "Medium challenge reward".** The panel is a little taller, and the challenges' columns a little wider, so the Lifeseed Graft fits on its line.

## 0.10.10

**The blessing cards show their best win, with the difficulty first (user).**

- **One run, not several added up.** A card shows the best single run won with its blessing: the harder difficulty first, then the most tithes, then the latest. Winning with everything on at once shows more than winning piece by piece.
- **The difficulty stands apart from the tithes, and each step adds one thing** (`Blessings/CardHonours.cs`). Any win closes the card's dotted border into a double line. Devout adds a crest at the top, the King's Brand. Zealot lights the card up in the blessing's own colour, such as lifeblood blue for the Shell. (Zealot itself comes in 0.12; dev mode shows how it will look.)
- The run's other tithes are the small marks at the bottom. A blessing's own tithe no longer has one: it's what makes a run Devout.
- **Go Alone** has no card, so a win frames its button, and the panel names the tithes it was won with.
- The Tithes button no longer counts Devout, and the Tithes page, the Blessing page and the run summary name it apart from the tithes.
- Dev mode: "Show wins" replaces "All tithe marks", with each step on its own and a mix.

## 0.10.9

**The tithes: no more weights, and a mark for every win.**

- **Tithes have no weights any more** (user). They were numbers beside the names that nothing used. The Tithes button now counts how many are on.
- **Tithe marks** (user; `Blessings/TitheMarks.cs`): win a run with a tithe on, and that blessing's card on the blessing menu wears the tithe's mark from then on, like the stake stickers on Balatro's jokers. Runs already won count. Go Alone has no card, so its marks show in the panel while its button is selected.
- **On the Tithes page** each tithe has its mark beside it: bright if the blessing in focus has won with it, faint if not. The selected tithe also names every blessing that has. A blessing's own tithe has its mark beside the Devout switch.
- Dev mode: "All tithe marks" shows them all, to look at. Nothing is recorded.

## 0.10.8

**From the third echo played (0.10.7, Failed Champion).**

- **A countdown over the child being woken** (user; `SwarmQueueHud` in `Blessings/DevouringSwarm.cs`): while Dream Nail + Down is held, a dark circle lies over the first charm in the starved queue and is wiped away clockwise from the top. When it's gone, the child wakes, and the circle starts over on the next. Let go, and there's no circle. It replaces the light that rose up the icon from the bottom; the icon is at full brightness under the circle. `SwarmCircleOpacity` (0.5) is how dark it is.
- **Hive_04 is no longer left by its lower left exit** (user; `Logic/RandoDataLoader.cs`, `OwnGates`). A wall on the way there breaks only when a large bee charges it, so with the bees dead there was no way on. The room can still be entered from that side, for the shard on that side of the wall. Nothing else is placed there from the room's other doors. The other things the bees smash are platforms in open air, which bar nothing.
- **Children leave the practice dummy alone** (user; `Blessings/ChildAim.cs`, `Blessings/SwarmWeaver.cs`). Grimmchild already did. Hatchlings took anything on the enemy layer for a foe, and hung on the dummy without ever landing a bite. Weaverlings bit it, and it counted as a meal. Now only a creature is a target or food: not the dummy, crystal lasers or bushes.
- **Fixed: a Grimmchild with its wings out, still,** beside the Knight on Dirtmouth's bench (user). Brought into a room the quick way, it starts following with no animation playing, and gets one only when it turns or hurries. It now flies from the start.
- The stuck watch no longer reports the Knight as held while several children are woken in a row (log only).

## 0.10.7

**From the second echo played (0.10.6, the Sisters of Battle).**

- **The Knight wakes on Dirtmouth's bench after a dream** (user; `Run/BenchWaking.cs`), stirring and sitting up as on loading a save, where they used to stand outside Grimm's tent. The descent's report comes about a second after they've sat up (`BenchReportDelay`), and they stay seated while it's read. Soul is kept. The reward still waits right of the well. The Pure Vessel's dream ends in the run's summary, as before.
- **A Yes/No before the dream** (user; `Run/DreamDoorstep.cs`, `DreamAsks`): at the far end of the quiet room the game's own box asks "Enter the dream? There is no way back out of it." Yes goes on; No leaves the Knight where they are, and they're asked again once they've stepped away and come back. The words are `DreamAskText`.
- **The plaza sign stands further right of the well** (user; `PlazaSignRightOfWell`, 11 units, was 5), clear of the reward that waits there and of the charms it opens into. Reaching for one read the other.

## 0.10.6

**From the first echo played (0.10.5, the Soul Tyrant).**

- **A quiet room before every dream fight** (user; `Run/Endless.cs`, `LoopPlans.DreamThreshold`): a guardian's room can be walked back out of until the fight begins, but a dream started the moment the last room was left. Now the last exit leads to a short, flat, empty corridor (Fungus1_25), with the dream past its far side. Go back the way you came, open the Pocket Bench, take your time. It's the same room every time, and no longer turns up anywhere else in a descent. Nobody lost, and no Cornifer, is ever placed in it. The dreams past the last descent have it too. The Pure Vessel doesn't: the well leads to it from Dirtmouth.
- **Kingsoul can be traded** (user; `Economy/CharmExchange.cs`), with Divine or at the exchange machine, at its trade value of 5. Traded away, it can turn up in an offer again. As before, a trade never gives it.
- **Fixed: Mitosis left hatchlings without twins in about half the rooms** (`Blessings/BroodMitosis.cs`). The game sends the same hatchlings back out in each new room, and they were only seen as new if the mod happened to look while they were out of sight. Each room's are now looked at afresh once it has settled. Twins keep their own hunger from room to room as before.
- **Fixed: where the Knight wakes from a dream.** With the fight won near where they came in, they climbed out of the well instead of waking by Grimm's tent, and hung for a moment before landing. The dream's way in was taken for one of the descent's doors.
- Dev mode's "Echo next descent" doesn't draw the same echo twice in a run while there are others left.

## 0.10.5

**Descent 12's guardian, and new music for Dirtmouth.**

- **Descent 12 ends in an echo** (`Run/Endless.cs`, `EchoGuardian`): the dream of a guardian already beaten this run, in its harder form, drawn at random. False Knight returns as Failed Champion, Broken Vessel as Lost Kin, Dung Defender as White Defender, Soul Master as Soul Tyrant, the Mantis Lords as the Sisters of Battle, and Nosk as Winged Nosk. Fought at Attuned (`EchoBossLevel`), or Ascended with Ascended Dreams on. Its reward waits right of the well, and the Pure Vessel is next.
- **Dying in it ends the run,** and is recorded as a loss, with the run's summary. (Dreams were only watched for a death after a win.)
- A run that has already drawn descent 12's guardian keeps it. With none beaten that has an echo, descent 12 draws from tier IV as before.
- Tablets that lie only in a dream don't turn up in descent 12: they're for after a win.
- **Fixed: a new run begun after losing one in a dream,** without closing the game, could never finish a descent. The lost run's marks weren't cleared for a new save.
- The Soul Tyrant's dream ends as his second body falls, not when the arena says so 10 seconds later. The three echoes known only by the arena's word now count as bosses for Eviscerate, and the finisher can land on the last Sister.
- **Dirtmouth plays "Safety"** (user; `Run/TownMusic.cs`, `TownSafety`), the song from the trams, clean: the gramophone sound is the tram's own effect, not part of the recording. The houses on the street have it wherever they played the town's theme. A Knight who goes alone still hears only the wind.
- Dev mode: "Echo next descent" ends each new descent as descent 12 ends. `ForceGuardian` picks which echo.

## 0.10.4

**A loophole in Devouring Swarm, closed (user).**

- **Children keep their hunger through a change of charms** (`Blessings/DevouringSwarm.cs`, `Blessings/SwarmWeaver.cs`): Glowing Womb or Weaversong taken off and put back on at a bench brought starved children back fed, for no soul. The game also makes three new weaverlings whenever any charm changes, so swapping something else fed them too. A child that goes this way now leaves its hunger to the one that takes its place: the starved come back starved, and wait to be woken. The same holds for hatchlings the game takes away at a hazard, and for Mitosis twins. Logged the first 12 times: `Swarm: a … went with a change of charms, … from starving; …`.
- **Starved weaverlings no longer pile up:** out of the world, a starved one never heard that the charms had changed, and stayed while three more came. The extra ones go after 3 seconds.
- Another save loaded in the same session no longer takes up the last one's hunger.

## 0.10.3

**From the 0.10.2 Brood playtest (descent 6, and Mitosis).**

- **An offer of Kingsoul gives Kingsoul** (`Rewards/Caches.cs`): it gave the White Fragment, half a charm that can't be worn, as ItemChanger hands that charm out in steps. A save left with only a fragment gets the whole charm as it loads (`Blessings/BlessingRules.cs`, `MendKingsoul`; logged as `Kingsoul: this save had only a White Fragment …`). Its prompt now has the two numbers too: they were missing because it isn't an ordinary charm item.
- **Glowing Womb taken off** (`Blessings/Companions.cs`): a hatchling that missed the Womb's one call to leave stayed for good. Any still about 3 seconds later is sent away (`WombStrayTime`), twins included. Logged: `Companions: … still about … after Glowing Womb came off; sent away`.
- **Defender's Crest put on or taken off:** hatchlings already out kept their old form, as the game only looks at the crest as one hatches. They change where they are, at rest or in flight. Logged: `Companions: … hatchling(s) changed form where they were`.
- **No more flickering between companions:** Grimmchild and its twin were drawn at exactly the same depth, and hatchlings and weaverlings at random ones that could fall together. Each now has a depth of its own.
- **Devouring Swarm's hunger, rebalanced (user):** a full child lasts 60 s, not 90, and a new or woken one starts with 30, not 45. A bite still puts back 30. The colours and cries come at the same times as before (`SwarmFullFor`, `SwarmNewFor`, `SwarmPaleOver`, in place of `SwarmBelly` and `SwarmStartsWith`).
- **The dung cloud under Devouring Swarm** is 60% of the game's size, in what it hurts as well as how it looks (`SwarmCloudSize`: 1.8 across each way, not 3), and has lost its orange flash and bright streaks.
- **The stuck watch** no longer counts an open inventory as the Knight being held (log only).

## 0.10.2

**Fixes and tweaks from the 0.10.1 Brood playtest (five descents, Devout). None of it is meant to make Devouring Swarm easier.**

- **Out of the room at a sealed exit** (`Safety/SafeGround.cs`; Crossroads_08's doorway to the hot springs, with no dash): the Knight was set back down on the very lip of the ledge above, as the ground check looked only under their middle and found the rock's slanted side. They slid off it and, with nothing to stop the slide, drifted through the doorway while sealed exits weren't answering. A spot now needs level floor under both feet, the Knight can't move sideways until they're up again, and if they still end up outside the room they come back in by the way they came (logged as a warning).
- **The hitch at Iselda's letter** (`Hub/Letters.cs`): the next descent, about 0.3 s of work, was laid out as she began to read. It's done as her shop loads. Logged: `Letters: the next descent laid out as the shop loaded (… ms), before the letter is read`.
- **Devouring Swarm: gorging** (`SwarmBelly` 90, `SwarmBiteBuys` 30, `SwarmStartsWith` 45): a full child lasts 90 s, and each bite puts back 30, up to full. Before, any bite filled a child for 45 s. New and woken children, and a Grimmchild that has just lost a level, start with 45 s, as they always had, so the full 90 has to be earned. The paling and the red pulse still come over the last 45 and 18 seconds.
- **Devouring Swarm: the hungry cry out** as their red flashing starts (18 s left; two yips) and again with 8 s left (three, higher), as the flashing is hard to see in dark or misty themes. Children who get there together share a cry. Made from Grimmchild's own voice, pitched well up (`SwarmCrySound`, `SwarmCryVolume`, `SwarmCryPitch`, `SwarmCryAt`, `SwarmCryAgainAt`). Logged the first 12 times: `Swarm: … cries out, 18 s from starving`.
- **Hatchlings no longer hatch again after every bite:** the game's hatchling takes its script being switched back on for being born, with the burst, the blood and the sound. After a bite's rest, or a hunt that found nothing, it now simply flies on, with a quiet plop when it may bite again (`SwarmReadySound`, `SwarmReadyVolume`). The rest is longer by the hatching's length, so bites come no sooner. A child woken from starving still hatches in full.
- **The dung cloud under Devouring Swarm** no longer shakes the camera, and a hatchling's small burst stands in for its explosion (`SwarmCloudVolume`). Its size and damage are the same, and without the tithe the base game's burst is untouched.
- **Two numbers for every charm** (`Hub/CharmWorth.cs`, `CharmWorthShown`): the notches it takes to wear under the blessing, and its trade value, which is what Divine and the exchange machine go by. At the end of each charm's description (charm screen and shops), under its name in the prompt at a shrine or a guardian's offer, and on the exchange's screen. The prompt's line for a second pick was too long for its box and got cut ("You can take one more after it."); it's shorter now.
- **Charm shrines keep off narrow floors** (`LoopGenerator.TooNarrowForShrine`): the floor at every pickup spot was measured from the game's rooms, and 30 with under 4 tiles, and six where no floor was found, no longer hold a shrine. In 60 simulated runs, 73 of 720 descents had one there; now none do, and 1 of 720 has no shrine. Where floor is still short, the three charms use more of it.
- **The plaza's rooms** (`Run/LoopStyle.cs`, `Hub/Market.cs`): the City of Tears' music plays on through Queen's Station and all the rooms off the plaza, in the City's own indoor mix under a roof (`PlazaMusic`), and no bench in any of them can be rested on, Leg Eater's included.
- **Room log:** foes that respawn when a room is come back to without a rest were already counted. They're now counted against the last visit's own kills, said as it happens (`Room log: back in … without a rest: 7 of the 9 foe(s) killed on the last visit are back`), and not counted when the Knight has rested in between.

## 0.10.1

**Two tweaks from the 0.10.0 Shell playtest.**

- **The Crossroads' title** (`Run/AreaTitles.cs`): "Forgotten Crossroads" came up big, in the middle of the screen, in a later Crossroads room. The well's room marks the area visited only once the Knight has walked into its title's trigger and 2 seconds have passed, so leaving quickly skipped it. The next room of the descent now marks it, and past the well's room the area reads as visited, so its title shows small at the bottom left. Logged as `Area titles: left the well's room before its title marked the Crossroads visited; marked in …`.
- **Lifeblood masks under skins** (`Run/LifebloodTint.cs`, `ShellMasksOverSkins`): a Custom Knight skin with its own HUD (Pink Bow 2.0's lifeblood mask is a leaf with a small drop) hid the Shell's three shades. In a Shell run the lifeblood masks now keep the game's own picture, and the rest of the HUD keeps the skin. Custom Knight's files and settings aren't touched. Logged once: `Lifeblood tint: a skin has its own HUD picture; …`.
- The last lifeblood mask to break keeps its shade as it goes; it turned back to plain blue.

## 0.10.0

**The Shell pays more for its nail, and a new way of numbering builds.**

- **Nail upgrades cost the Shell 50% more Geo,** as its card has said all along (`Hub/Market.cs`, `DearerNails`): 375, 1200, 3000 and 6000, where the base game asks 250, 800, 2000 and 4000. The Pale Ore is the same. The Nailsmith's yes/no box shows the price, checks it against the Knight's Geo and takes it, all from the one number. Logged as `Nailsmith: the Shell is asked for 375 Geo (usually 250)`.
- **Version numbers** go by milestone (above), and the "-slice" after them is gone from the mod list.

## 0.9.301

**Defender's Crest with Devouring Swarm, and a cleanup before the push to GitHub (last pushed: 0.9.282).**

- **Glowing Womb with Defender's Crest** (`Blessings/DevouringSwarm.cs`, `DungCloud`; the user's pick of three): under Devouring Swarm, each bite of these hatchlings leaves the cloud they burst into in the base game, and they live. The bite is the crest's 4 instead of 9; the cloud is the game's own (3 across each way, 1 damage about five times over a second), so a foe that stays in it takes about as much as from an ordinary bite, and the foes around it are hurt too. Only the bite feeds. Without the tithe they burst as in the base game. Logged the first three times: `Swarm: a dung hatchling's bite left its cloud`.
- **Code nothing used is gone:** the finished scouting (`Run/TitheScout.cs`, `Run/SpriteExport.cs`, the logging half of `Blessings/SwarmScout.cs`, the HUD dump in `Blessings/CharmScreenScout.cs`), the Pocket Bench's old Super Dash pose, over a dozen members nothing called, nine fields nothing read, unneeded `using`s, and six settings nothing read (`ScoutSwarm`, `ShellHatchSwingVolume`, `CarapaceRunPerMask`, `CarapaceRunMax`, `FeatHudLeft`, `FeatHudTop`; a settings file that still has them loads as before).
- **The docs are split:** the README is now for players, this changelog came out of the old one, and the rest of it is `docs/DEVELOPING.md`. `docs/PLAYER_README.md` became the README. The roadmap is up to date.
- **The repo:** the licence is in the source, `.gitignore` covers built DLLs, `tools/sim_kit.zip` is unpacked as `tools/sim/` (it no longer carries a copy of Newtonsoft.Json), and no script names a path on one machine.
- Found on the way, not changed: the Shell's card says nail upgrades cost 50% more, but nothing charges it yet.

## 0.9.300

**Fixes and tweaks from the second and third Brood descents (played on 0.9.298).** **Hatchlings stuck on foes:** following the Knight, a hatchling's hit is set to nothing until its own mind attacks; when the mod sent one after a foe itself (`SwarmHatchling`), its mind was set aside and the hit stayed at nothing, so it sat on the foe for the rest of the hunt. It now carries its real damage, and one that's on a foe for 0.6 s with no bite landing goes back to the Knight, unfed, and leaves that foe alone for 3 s. **Grimmchild shooting at nothing after the False Knight:** he never "dies" (65 health, his collider switched off), so the empty air 5 above him was a target. A foe now needs a live collider, and a beaten guardian isn't one (`ChildAim.IsFoe`, `GuardianTracker.IsFallen`). **Gruz Mother's gates** no longer wait 20 s for a brood already dealt with: the young wait, awake, under the room, and were counted as there before the fall. **Challenges** say so in words as they open (`ChallengeOpenTextLeft`, `ChallengeOpenTextRight`). **The Brood's page and menu card** note that Glowing Womb's hatchlings cost no soul. **Mato's hut:** its bench is only furniture. Not changed: Devouring Swarm's numbers (the user: "I would not change a single thing").

## 0.9.299

**Fixes and tweaks from the 0.9.298 Brood run.** **Grimmchild grows at the snap:** after Troupe Master Grimm's fall it keeps its level until he snaps his fingers (`Hub/GrimmTent.cs`: the "Level Up To 3" of his talk). **Grimmchild's aim:** the pick looked at a foe's body, but the shot still flew at its transform, which on a tiktik is where its feet touch the platform, and strayed up to 15 degrees; it now flies at the body, a little off the ground, strays no wider than the body, prefers foes a flameball has a clear way to, and changes its mind if the foe went out of sight. **Divine's second Listen:** the mod's stand-in prompt reached a little past the zone of her own; it now waits for the Knight to be inside that zone and the figure's machine to stay silent. **Cornifer in the wall (Fungus2_06):** a wide floor found elsewhere in a room must now join up with the way in through open air (`LostNpcs.OpenAir`); his spot was a roof's back inside the rock. **Hunger waits** while the Knight isn't the player's to move (talk, scenes, benches, menus, doors, hazard returns); focus, spells, nail arts, Crystal Heart and waking still count. **How to wake them** shows the first time a child starves in a run, with the player's own buttons (`Blessings/WakePrompt.cs`). **Kin** (`Blessings/BroodKin.cs`): in every Brood run each child sees 5% farther and each hatchling and weaverling bites 2.5% farther for each other child about, the starved not counted. **The descent's music** fades as the Knight comes out of the well (`LoopMusicFade`). **Rooms** (`RandoDataLoader.OwnGates`): Fungus1_15 from the right needs the cloak, and Crystal Heart with either claw or the wings with the right claw; Fungus1_09 from right to left needs the cloak, both claws, Crystal Heart and the wings. Also: the hatching's cleanup leaves the lifeseeds' own effects alone.

## 0.9.298

**Fixes from the 0.9.297 playtest.** **Wild lifeblood is always mint.** Two causes: the HUD keeps a spare "Joni Health" picture among the masks, which was counted as one and could take a wild mask's place (each mask now goes by its own number); and lifeblood gained in Dirtmouth after the hatching session, at a bench, or while a refill ran was never counted as wild. It is now, wherever it's gained, so it's banked too. **The bright pixels above the health bar** were the last picture of the hatching cocoon's burst, left hanging over the bench: cleared two seconds after it plays. **The hatching** (the user's call) gives the HUD and control as the cocoon bursts (`ShellHatchControlAtOnce`): the fall and flop play until the player does anything. Two lifeseeds struck within about a second no longer bank three masks. **"Bloodbank +X"** shows what was just banked; the line under it has the total. **Jiji's door** shows no prompt until the plaza opens. **The blessing menu** makes no selection sounds of its own as it opens (two played at once, on top of the button's), and the log now counts each menu page's frames apart and lists every slow one with what had just been done (`Menu frames, …`). `Run/LifebloodBar.cs` no longer moves the spare picture about, which is what its many `put right` lines in 0.9.297 were.

## 0.9.297

**Fixes from the 0.9.296 playtest.** **The charm screen's charms stand where the cursor says** (`Blessings/CharmScreenRows.cs`): since 0.9.295 they were laid out in the order of their numbers, but the game's places have an order of their own (first Wayward Compass, then Gathering Swarm). Each place now puts its own charm on it, in every kind of save, the Excess's six rows included. **A on the blessing menu's logo** closes the description and moves to the cards; it used to leave nothing selected, which a controller can't move from. The same went for A on a locked deity. **No gaps in the Shell's lifeblood:** changing a second charm while the bench was still refilling had the game redraw the bar, and the refill then set the lifeblood without the HUD drawing it. The refill now works out its target before every mask and counts only masks the HUD has drawn; charms changed later at the bench fill it again; and `Run/LifebloodBar.cs` checks the bar four times a second in any run and puts right what's missing, too many or out of place.

## 0.9.296

**Lifeblood shades** (the user's pick). On the Shell's HUD, masks from charms are indigo, and masks from the Bloodbank take the shade the charms' had. Wild ones are as they were, breathing towards the game's own blue. The two changed shades have new setting names (`ShellTintFromCharms`, `ShellTintFromBank`), so they reach settings already saved.

## 0.9.295

**Fixes from the 0.9.294 playtest.** **The charm message** (`Hub/CharmHint.cs`) shows once a run: on Dirtmouth's bench as the run begins (a Shell run: the first bench, after the Bloodbank notice). The game has two sources for it, the first bench and the charm screen away from a bench; the second repeated it every time. **The hatching's lifeseeds are banked however soon they're struck:** the HUD can't take lifeblood until its last mask has appeared, and in a save that never saw King's Pass that took 9.75 s longer. That wait is gone from every run, the masks are hurried along in the dark, and the cocoon doesn't break until the HUD is ready (6 s at most). **The blessing menu opens on the logo**, with its description showing; back from the Tithes it's on the cards. **Abilities lie in more places** (`AbilityOnRocks`): a geo rock's place will do. The Mothwing Cloak was at the same spot in 60 of 60 simulated runs, and is now at 25 different ones; no layout failed. New runs only. **The Charm Token** is 30% smaller on its pickup message. **The charm screen** (`Blessings/CharmScreenRows.cs`) keeps the game's four rows in every save but an Excess run. **Gruz Mother's gates** no longer wait 20 s when her brood is killed as it appears.

## 0.9.294

**The Charm Token's own picture.** The token is now Godhome's charm binding icon (`GG_UI_pieces_charm`, the user's find) in place of the stand-in, on its pickup message and on the Excess's Blessing page. When one is picked up it glimmers on the message like a coin tilted one way and back, using the game's three shine pictures (`Blessings/TokenShine.cs`; `TokenShineFps`, 12 a second, 0 for none). Godhome's file isn't loaded during a run, so the mod carries copies (`Resources/charm_token*.png`). "Give a Charm Token" in Dev mode now shows the message too, once unpaused.

## 0.9.293

**The Director, first part.** Descents are now chosen for their pace (`Generation/Director.cs`). Every room has a heat from 0 (calm) to 3 (huge and packed), from its counted foes and its area; of up to `MapTries` layouts that work, the one kept lands calmly, avoids three hot rooms in a row, has a breather in its middle, goes quiet before the guardian and holds about the heat its number calls for. **The last descent's rooms are kept out**, side branches included, and come back only when nothing else fits. **One huge, packed room at most on the main path**; side branches may hold more. Measured outside the game on 120 Blade runs (100 Shell runs agree): descents sharing a room with the one before fell from 82% to 6%, and those with more than one huge room from 72% to 2%. **Fixed:** in about one run in nine (in the same measurements), the second or third descent had no spot left for its ability, found no layout, and fell back to a plain chain with none; it may now use a spent spot again. A descent with no charm shrine now says so in the log. **New log:** when a descent ends or the Knight falls, a table of its rooms with heat, foes, size, visits, time and masks lost (`Run/RoomLog.cs`), added up across runs in `RoomHistory`. The table also counts what's being watched but in no rule yet: parryable foes and parries, lifeblood cocoons, soul totems, rancid eggs, and how many rooms back each locked branch lies from the ability that opens it. **The Brood:** while its young can starve (Devouring Swarm), rooms with 2 foes or fewer count as empty, so two in a row on the main path are rare (2% of simulated descents; the last layout tries relax the rule) and more than three in all are avoided. **The deity watch** (log only): when and where the young starve, foes that are back on returning to a room, gaps between gains of soul, the Shell's Bloodbank from drop to drop, notches over the limit, and what the Excess's and Sage's coming tithes would have cost. **Benches and shrines:** the Director prefers a main path with a bench on the way, best around the middle (none in about 12% of simulated descents, from 42%), and a descent with no ordinary spot for its charm shrine puts it in a geo rock's place, so none goes without (from 26%). Not compiled against the game yet. (Dec 28: compiled against the game with no warnings; an unused field left in `PocketBench.cs` is gone. Nothing changes in play.)

## 0.9.292

**Lifeblood fixes from 0.9.291's log.** Quitting while a bench refill was still adding masks stopped the refill midway and left it marked as running for the rest of the session, so in the next save nothing counted as wild and benches stopped refilling (the hatching's seeds vanished at the first bench, with no Bloodbank notice). Loading a save now clears it, and a refill that never finishes is let go after 15 s. The HUD tint found no masks (it looked at tk2d sprites named "blue" only): it now looks at plain sprites too, by picture or object name (blue, lifeblood, joni), and if it still finds none it logs what the HUD shows once (`Lifeblood tint: no lifeblood mask recognised …`).

## 0.9.291

**The lifeblood exchange.** Heavy Carapace recalibrated, since lifeblood is the Shell's core combat tool: the first 4 masks weigh nothing, each past them slows by 4%, at most 32% (min(0.32, max(n-4,0)*0.04); `CarapaceFreeMasks`, `CarapaceSlowPerMask`, `CarapaceSlowMax`), for running, Crystal Heart, the footsteps' pitch and loudness. The HUD line shows a weight class (Featherweight 0-2, Lightweight 3-4, Middleweight 5, Heavyweight 6-11, the Plancha's load, Super Heavyweight 12+; `CarapaceClasses`) with the slowdown beside it. The HUD's lifeblood masks are tinted by kind, left to right: charms, banked, wild (breathing) (new `Run/LifebloodTint.cs`). A shed wild mask is no longer banked: it becomes a lifeseed that flies behind the Knight through every move and room (new `Blessings/ShedSeeds.cs`); a blow of the Knight's own bursts it back into a wild mask, anything else (an enemy, a hazard) bursts it for nothing. Wild lifeblood is banked only at a bench, which fills the Knight completely; the bank has no limit. Each shed bursts the cocoon's own splat on the Knight.

## 0.9.290

**The title menu's frame rate.** The user confirmed the save menu runs smoothly with Borrowed Light switched off (0.9.288's log: ~30-36 ms a frame with it on). New `Safety/MenuQuiet.cs`: on the title screen every one of the mod's scripts is switched off but the menu pages' own (blessing and tithe pages, their animated pictures, sounds) and the frame-time watch, and switched back on as a save loads; what was switched off is logged by kind, so the culprit can be found if this isn't enough. The Mask Maker's side-branch visit and gift (TESTING 704, 705, 718, 719) are confirmed in play.

## 0.9.289

**The user's notes on 0.9.288.** **Hatching lifeseeds:** one struck before the HUD was back gave no mask (the HUD adds it on "ADD BLUE HEALTH" and wasn't there). The HUD now slides back as the Knight lands, and each lifeseed collected is checked 1.2 s later: a missing mask is sent again, then set directly (logged). **The plaza:** Jiji's door reads as locked (`jijiDoorUnlocked` false; the game's own locked door) until the first descent is complete (`PlazaAfterFirstDescent`). **The Pocket Bench's window:** the picture of Dirtmouth found the bench on the picture before rendering, but the camera's projection is only set as it renders (tk2dCamera), so the crop could be off-centre; now measured after the render (the bench's spot on the picture is logged). Confirmed in play: shedding's sound and soul vessel, the Pocket Bench on Focus + Down, the drop and flop, the seeds wandering and banked, Cornifer no longer in hidden rooms. The menu log (0.9.288) shows the title menu running at ~30-36 ms a frame throughout (not spikes).

## 0.9.288

**The user's notes on 0.9.287.** **Shedding:** calling the game's Focus off at its start left its charging sound playing; it's now stopped (and again for 0.6 s, in case it starts a frame late; what was stopped is logged once). The soul is taken as a spell takes it ("MP LOSE"), so the vessel drops as it's spent; that would refill it from the reserve at once, so the reserve is set aside while channelling and put back (the vessel refilling from it) on letting go. New `Blessings/FocusTakeover.cs` holds the takeover for both Focus combos. **Pocket Bench:** now Focus + Down (a tap still dives), in the Dream Gate's placing pose (`DG Set Charge`, then `DG Set End`); the bench opens once the pose has run (`PocketBenchChannel`); letting go, a blow or leaving the ground calls it off. **Hatching:** the cocoon's top goes to the top of the look-up view (`ShellHatchLookUp` 2.55, from the user's screenshots). The Knight now drops out of the burst cocoon (from its middle, falling with `Collect Magical Fall` while Dirtmouth fades in), lands flat as the Plancha's miss does (the landing, a shake and a hard landing, the turn, `Prostrate` for 0.8 s, `Prostrate Rise`). The lifeseeds run at half speed through `ScuttlerControl` itself (0.9.287 changed their machines' unused speed values) and stay about the bench: their own run away is called off each time it starts and they wander between Sly's door and the Stag Station (`ShellHatchSeedRange`), pausing now and then. **Cornifer** stood in Fungus2_06's hidden room (a secret area behind the black cover): the wider-floor search now passes over floors under a secret area's cover (objects named for a mask, roof, secret or hidden, in front of the room; logged). **Menus:** the title menu's frame times are logged on leaving it (frames over 25 ms, the average, garbage collections), to find the stutter the user saw.

## 0.9.287

**The user's notes on 0.9.286's hatching.** **The cocoon's height:** a glow or particle renderer reached well above its drawn pieces, so lining that up with the view's top hung the cocoon (and its remnant) low; now only its tk2d sprites count (each renderer's span is logged), and it's kept hung from the view's top every frame while the camera settles. **Nothing through the dark:** the area title (the small "Dirtmouth") isn't shown at all this time (its AreaTitleController switched off), and the bench's "Interact Reminder" is held back until the Knight has risen. **The strikes** pop with the game's lifeseed burst sound, smaller and higher (no nail swing). **The lifeseeds** run at half speed (their machines' speed values halved, or each new run speed scaled once they've landed; logged). **The charm hint:** the bench's first "Charm Prompt?" waits while a Bloodbank notice is due or showing (`charmBenchMsg` reads as seen meanwhile), then the bench is put back in that state once the notice has faded.

## 0.9.286

**The user's notes on the hatching.** **The dark:** it sat 6 units in front of the camera, inside its near clipping distance, so it never drew; now at the street's depth (just in front of the Knight, as the Plancha's arena dark is), on the top sorting layer. **The Knight held:** held once in 0.9.285, the game's own arrival and the control watch gave them back (the Rest prompt worked before hatching); now held and hidden every frame while dark, with `ControlRestore.Holding` set until the rise ends. **The lifeseeds:** they count as wild from the moment the cocoon is made (not only after the third strike), however it breaks; if something else breaks it, the hatching goes on from there. The pickup's log line says when it's from the hatching. **The cocoon hangs** as it does in the Ancestral Mound: its top at the top of the view (`ShellHatchTopOffset` to nudge), so the remnant after the burst hangs from beyond the screen's edge.

## 0.9.285

**The Shell sheds weight, and hatches.** **Shedding** (new `Blessings/ShellShed.cs`; the user's design, and the answer to Heavy Carapace's room logic: the Knight can always shed back to full speed, so the logic stays as it is). Under Heavy Carapace, hold Focus with Up: the game's Focus is called off as it begins (a tap still casts Howling Wraiths; with under 33 soul a 0.3 s hold starts it), the Knight channels in the Dream Gate's use pose (`DG Warp Charge`) and sheds one lifeblood mask per focus's time (0.9 s; Quick Focus and Deep Focus count), soul drained as a focus drains it. A wild mask goes first and is banked (`ShellLifeblood.Shed`); any other is off the bar until a bench. With no soul a mask takes twice as long and costs nothing. `cState.focusing` is held so the reserve vessels wait until the button is let go (to confirm in play). It stops on letting go, a blow, leaving the ground or running out. Each mask: the lifeseed burst, small. **Hatching** (new `Hub/ShellHatch.cs`): a new Shell run starts standing at Dirtmouth's bench (ItemChanger's start at `ShellHatchSpot`, not the bench sit), with the room black (a quad on the top sorting layer that follows the camera), the HUD slid out and the music silenced. The preloaded lifeblood cocoon (`ShellGrenade.CocoonTemplate`) sits on the floor there, drawn in front of the dark; the Knight is hidden. Three nail presses strike it from inside (its own sparks, the Knight's swing sound, a shake); the third breaks it as the game does (its trigger fed a spell's hit) with 2 lifeseeds (`SetScuttlerAmount`), which count as wild while in Dirtmouth (`ShellLifeblood.WildInTown`). The dark fades (1 s), the Knight rises (`Prostrate Rise`), the HUD and music come back (2.5 s), and the respawn becomes Dirtmouth's bench. `LS.ShellHatchDue` marks new Shell runs only; quitting before the burst replays it.

## 0.9.284

**The user's notes on 0.9.283.** **The way out of the arena:** the Bronze arena has an "Exit Blocker" (terrain at x 1.7, just inside `left1`) that the Colosseum's own trial removes once won; with the trial switched off it stayed, so the hallway was a dead end. When a course's way out opens, any "Exit Blocker" in that room is switched off (logged with the way out). **The Plancha's landing:** it struck foes' sensing boxes (a Sentry's or Moss Knight's "… Range" triggers, hero detectors), bigger than the foe, so it bounced well above them and far to the sides. Now only the foe's own collider or one on the Enemies layer counts (not named "…Range", "…Detect", "…Alert"); the hit's log line names what was struck and where the Knight's foot was. Poster card, the hung posters and the Nailsmith's quiet hut confirmed in play.

## 0.9.283

**Shell in a Cell, piece 4: the poster.** New `Hub/ShellPoster.cs`. Bretta's poster of the Knight (`Room_Bretta` / `Bedroom Items/Poster`, sprite `bretta_0004_poster_02`, preloaded) is the knockout's trophy. **The card:** after Hornet's knockout line closes, the game's big item card shows the poster (`ShellPosterName`, `…Take`, `…DescOne`, `…DescTwo`; Claude's drafts), once per save (`LS.ShellCellPoster`); then the gates open and the token appears, as before. **Hung:** from then on a copy hangs in Dirtmouth on Bretta's house, left of her door (`ShellPosterTownSpot` "162.4 2.4 1.65", scale 0.6), and in the Market Plaza between the two lamps past the way in from Dirtmouth (`ShellPosterPlazaSpot` "43.2 2.8 0.6", scale 0.75); each spot is "x lift z", its height found from the floor below x. Both can be read (Inspect, `ShellPosterInspect`). Dev: `TestShellPoster` ("Shell in a Cell poster without winning"). Log: `Poster: given …`, `Poster: hung in Town at …`.

## 0.9.282

**Cleanup before the push to GitHub (last pushed: 0.9.236).** **A quieter log:** the start-up scouting dumps (NPC machines, preloads' contents, clip lists, the Womb machine, the riot shield's clips, Hornet's scene, the Hollow Knight's moved coordinates and more; about 250 lines a launch) only with `VerboseScouting` on (dev menu "Verbose scouting log"; `BorrowedLightMod.Scout`). **The Knight clip pictures** are off by default: `KnightClipDump` (was `DumpKnightClips`, on; dev menu "Draw missing Knight clips"). **Unused settings removed:** `PlanchaBellPitch`, `PlanchaHudLeft`, `PlanchaFallFps`, `PlanchaTiltAngle`, `PlanchaHoldPose`, `PlanchaVignette` (each replaced by a newer one; saved values are ignored). The Road to 1.0 brought up to date.

## 0.9.281

**The double sound on a new game** (the user's video: a sound at the blessing's click, 1.6 s, and another at 3.7 s, which they hear as doubled). The game's own `UIManager.StartNewGame` plays `MenuAudioController.PlayStartGame`, then its `EnsureSaveSlotSpace` callback plays it again once the slot is ready (about 2 s later; `UIManager.ContinueGame` plays it once, which is why loading a save is fine). A second `PlayStartGame` within 6 s is now left out (logged `Menu: the start sound's second playing … left out`).

## 0.9.280

**The user's notes on 0.9.279.** **The way out of the arena:** the Bronze arena's left doorway is two transition points, `left1` and `left1 (1)` above it; the second was sealed as a hazard respawn, which bounced the Knight back from the doorway. A course room's entry and exit now include their `(1)`-style twins (`ChallengeRun.SameGate`), and the walk-out also opens any sealed part of the doorway. **Save slot Geo:** a save made mid-descent writes the Geo the Knight will have on loading (`LoopStartGeo`, since an unfinished descent is abandoned on load), so the save slot shows it; the live count is put back the next frame. **His death without Hornet** (`ShellCellBlinkDeath`, `ShellCellBlinkDelay` 1 s): his machines stop, he drops into his stun pose on the floor as the orange bursts from him, then blinks out with his own "Tele Out" (the move where his mask goes black) and its sound.

## 0.9.279

**The user's notes on 0.9.278 (a video, a log, a screenshot).** **Fixes:** each page of a centred box is centred on its own (the end-of-course box's second page kept the first page's margin and sat left); a second crowd cheer within 1.5 s is left out (a double cheer as the gates closed and the first wave came), and no crowd events after the arena is gone (a death mid-wave threw); sent home from the arena (a death, giving up), his music fades out before the room changes and the Knight takes no more blows. **The careless kill** (Hornet held him, he was killed without the Plancha): he bursts in infected orange and gore (the knockout's burst) instead of vanishing; Hornet gets up off the floor, wounded and hunched (her boss self's "Wounded", from `GG_Hornet_1/Boss Holder/Hornet Boss 1`, newly preloaded), says her piece, then leaves as after her fights: needle thrown away from the Knight on its thread ("Throw Side Start", "Throw Side"), pulled after it ("Harpoon Side"). If the Knight hadn't the lifeblood for the Plancha she says `ShellCellHornetSpentLine` instead (Claude's draft). **Walk out:** after the token's message the arena's way in leads home (course flag `WalkOut`); the Knight leaves on their own. **The crowd outside the Black Egg:** the Colosseum's "Audio Field" (col_distant_atmos) set at the temple's door (`ShellCellTempleCrowd`, `ShellCellTempleCrowdVolume`). **He roars as he comes in** (`ShellCellBossRoar`): his own Roar Antic → Roar, which locks the Knight in their roar pose as the game's does.

## 0.9.278

**The user's notes on 0.9.277.** **The strike on his back:** held, his colliders (Hornet's among them, as high as her head) no longer count under the Knight above his back's height, so the Knight goes on down to it; the hit's log line gives the Knight's foot and x against his back. **The dark in two steps:** `ShellCellBlackoutHoldShare` (0.25) as Hornet yells and holds him over `ShellCellBlackoutHoldFade` (1.2 s), the rest, `ShellCellBlackoutChargeShare` (0.75), as the Knight charges over `ShellCellBlackoutChargeFade` (1.2 s); giving up the charge while he's still held goes back to the hold's share. **The choir's ducking the same way:** `ShellCellChoirHoldShare`/`HoldFade`/`ChargeShare`/`ChargeFade` (0.25, 1.2, 0.75, 1.2; the mixer's "… Only" snapshot blended by the same share; `ShellCellChoirFade` and `ShellCellBlackoutFade` are gone). **The light round the Knight grows only with the charge** (size from `PlanchaSpotlightGrowFrom` 0.3 to full, and its light, over the charge time). **Impact zoom:** as the finisher's slow motion starts the view narrows to `ShellCellZoomScale` (0.85) on the Knight over `ShellCellZoomTime` (0.8 s), and opens again as it ends (the camera's own zoom, tk2dCamera.ZoomFactor; centred by moving the camera only while each frame is drawn, never past the unzoomed view's edge; new `PlanchaZoom`). **Hornet's leap:** her animator no longer plays its own Idle as it wakes (it covered the take-off until the Fall), and she takes off with her backward hop, `ShellCellHornetLeapClip` "Evade" (read from her library with the user's sprites). **`ShellCellSkipWaves`** (false) skips the jobbers for testing. Defaults `ShellCellPromptDelay` 6 and `ShellCellPromptSize` 50, as the user set them.

## 0.9.277

**Fixes from the 0.9.276 screenshots.** **Hornet no longer vanishes as she lands:** going back behind the Knight put her one sorting order under him, which is under the room's own backdrop pictures; she's now drawn at his layer and order (kept so as his order changes), just behind him in depth. **The Knight no longer bounces early off his back:** with the slow motion now starting before the impact, physics stepped in 0.6-unit jumps and the drawn Knight trailed his body; the strike is measured where his picture is, and the physics steps shorten with the slow motion (put back after, and in the Plancha's Update if a slow motion is cut short). **The button reminder waits** `ShellCellPromptDelay` (4.5 s) into the hold before it fades in.

## 0.9.276

**Reordering and timing (the user's notes on the 0.9.275 video, the finished knockout).** **The blackout starts as Hornet yells and holds him** (`ShellCellBlackoutFade` 1.2 s), one dark for the whole hold (the HUD dimmed, the light round the Knight), ended by the knockout's hit or by him breaking free; the Plancha's charge uses it rather than making its own. **The impact is in slow motion:** the finisher's slow motion starts `ShellCellSlowLead` (0.2 s of the fall) before the impact and lasts its time from the impact. **His orange burst picture lasts half as long** (its animation twice as fast). **Layering:** the Pure Vessel pose is drawn where his own picture is now drawn (it kept the order the finisher's dark had raised him to, so it was over the foreground scenery), and Hornet goes back behind the Knight once the burst is over (`ShellCellHornetFrontTime` 1.2 s). **A button reminder** at the bottom of the screen while she holds him, with the player's own buttons as the game shows them (UIButtonSkins for the device in use): [Super Dash] + [Down]  Pale Plancha (`ShellCellPromptText`, `ShellCellPromptSize` 64, `ShellCellPromptY` 70); only with the mask and enough lifeblood; new `Challenges/PlanchaPrompt.cs`.

## 0.9.275

**Hornet's leap, the Geo count in the dark, a deeper dive (the user's notes on 0.9.274).** **Hornet leaps with her own frames:** the temple Hornet's "Hornet Anim" (read from sharedassets19: Idle, Turn, Jump 4f, Evade, Fall 6f, Run, Soft Land 3f, Jump Full, Point, Throw Side, …) has them, so her arc off him plays Jump on the way up, Fall past the top, Soft Land on the floor, then Idle. **In front of the burst:** her pictures go to the topmost sorting layer among the burst's (waves, puffs, spatter) and his, 20 orders above the highest. **The Geo count dims:** the dimming now takes the whole HUD camera, and tk2d and Unity text meshes as well as TextMeshPro. **The Plancha strikes his back lower:** `ShellCellBackStrike` 1.4 above the floor (new name; 0.8 below 0.9.274's 2.2).

## 0.9.274

**No lag, a bridging frame, the HUD in the dark (the user's notes on the 0.9.273 run).** **The 2 s lag** as the fight began was the recolour: the Pure Vessel's atlas is 8192 × 8192 and was copied whole (and only started then). Now `KnockoutPose` cuts out just the frames it shows, each its own small read (its atlas rectangle blitted to a small render texture), turned upright from its tk2d quad, recoloured, and made a Unity Sprite with the quad's pivot; it's done one frame at a time as the arena's fight starts. After the knockout his own picture is hidden and a child sprite plays them. **A bridging frame** (`ShellCellKnockoutBridge` "stun0003", the second of the two screenshots; the first is "stun0004") for `ShellCellKnockoutBridgeTime` (one frame at 12 fps) between Hornet's hold and "Stun Land" (stun0002 standing → stun0003 → stun0004 → stun0005 → stun0006 → stun0007 lying, read from the game files). **Hornet lands clear of him:** just past his lying frame's edge on her side, `ShellCellHornetGap` (0.4) more. **The orange waves last half as long** (`ShellCellWaveSpeed` 2: their WaveEffectControl's timer runs faster; pooled waves get their speed back after); the big wave is now really big (its `scaleMultiplier`: 0.9.273's transform scale was overwritten each frame). **The HUD dims with the finisher's dark** (`ShellCellFinisherHud` 0.85): the game's HUD pictures and texts and Borrowed Light's overlays, back as the dark lifts.

## 0.9.273

**The knockout, dressed (the user's notes on the 0.9.272 screenshots).** **A burst of infection covers the change:** at the knockout the game's own large infected death (`EnemyDeathEffects.EmitLargeInfectedEffects` from a jobber's death effects: its puff, orange wave and flung orange spatter) goes off `ShellCellBurstCount` (3) times round him, its wave once more `ShellCellBurstScale` (2.5) times bigger, with his own orange burst picture blown up as big for a moment. **Hornet springs off him** from where she held him to the floor beside him in an arc (`ShellCellHornetLeap` 0.45 s, `ShellCellHornetLeapHeight` 2), landing with `hornet_ground_land`, instead of snapping there. **The fall once:** the Pure Vessel's lying clip alone (`ShellCellKnockoutLead`, new name, empty; "FallToStun" before it played the fall twice), stopped on its last frame. **The rumble stops** `ShellCellRumbleStop` (0.8 s) after the knockout (her hold sets the camera's RumblingMed; only her letting go cleared it). **The choir:** the other music fades out over `ShellCellChoirFade` (1.2 s) instead of cutting, and the crowd's sounds come down to `ShellCellChoirCrowd` (0.25). **The finisher's spotlight:** a soft warm pool of light round the Knight over the dark (`PlanchaSpotlightGlow` 0.45). **Lower on his back:** 0.2 lower (`ShellCellBackLanding` 2.2, new name). **The Knight's death sound** (`PlanchaDeathSound` "hero_death_v2", from the Hero Death prefab: the moment of death, not the soul drain) on every Plancha landing on a foe, any fight, played past the slow motion's low-pass (`bypassListenerEffects`).

## 0.9.272

**He lies flat, in the Pure Vessel's pose (the user: "something cleverly recolored from the Pure Vessel").** The Hollow Knight has no clip lying flat; the Pure Vessel (`GG_Hollow_Knight` / `Battle Scene/HK Prime`, preloaded, new `Challenges/KnockoutPose.cs`) does: `FallToStun`, then `Stun Land` (his stun on his back; his fight's end uses it). The two are built on the same rig (both stand with their pivot 3.67 above the floor; the Pure Vessel's "Pt Land Dust" is at −3.67 like his), so after the knockout those two clips play on the Hollow Knight's own animator, held on the last frame, with him kinematic at floor + 3.67. **Recoloured:** as the arena's fight starts (with the mask), the Pure Vessel's atlas is drawn into a render texture and read back once, and only inside those frames' rectangles his grey is darkened toward the Hollow Knight's near-black, a little warm, with a narrow range of shading (`ShellCellKnockoutShade` 0.28); the mask (near-white, `ShellCellKnockoutMaskWhite` 0.78, and the grey shading inside it: light pixels with mostly white within 4 px) and the black outlines are kept. A copy of his material with that texture is swapped in whenever one of his frames is drawn. `ShellCellKnockoutFall` / `ShellCellKnockoutLie` name the clips (empty = his own stun), `ShellCellKnockoutRecolour` switches the recolour off. The Pure Vessel's clips are all logged at start-up.

## 0.9.271

**The knockout, staged (the user's tweaks from the 0.9.270 run, the first knockout).** **The finisher:** a Pale Plancha begun while the Hollow Knight is held takes twice the charge (`ShellCellFinisherCharge`), its slow motion lasts twice as long (`ShellCellFinisherSlowLength`) at half the speed (`ShellCellFinisherSlowScale`), and the whole arena goes dark (`ShellCellFinisherDark` 0.93, a flat dark over the view) with the Knight and him (Hornet with him) drawn over it, until the hit or the landing. **It strikes his back:** at `ShellCellBackHeight` (2.4) above the floor across the middle of his pictures (0.9.270's dive was only caught beside him, nearly at the floor). **No dream essence:** his "Pt Dream …" particles and "Dream Leak Audio" go as she holds him. **The choir alone:** as her hold begins, every other music channel and the room's ambience are ducked to nothing and the channel playing `ShellCellChoirClip` ("Final Stage 3", Path of Pain's S59-55) plays at full volume, with its mixer group's "… Only" snapshot if there is one; the Knight's sounds aren't music and stay as they are. Back to normal if he breaks free; at the knockout it fades out over 3 s. **Hornet lets go:** in his Hornet scenes she's drawn in his own pictures, so at the knockout his Hornet pieces are put away, he drops (gravity back, his stun collider) into a lying clip (`ShellCellKnockoutClip`, default: the clip of his own "Stun" state), and Hornet herself (a copy of the temple's Hornet, preloaded, her conversation machines off) stands on the floor beside him (`ShellCellHornetBeside` 2.6) on the side she held him from, facing him, and says her line from there. All his clips are logged at the knockout, to pick a better lying pose if Stun's isn't flat enough.

## 0.9.270

**Hornet actually comes (from the 0.9.269 run, where she never did).** The 0.9.269 log showed her scene's real trigger: after his last phase's roar, Control's "Long Roar End" has its own Void Heart test (true → `HORNET START` → H Stab Antic; else → Stun Fall). Only Phase Control's test had been changed, so he roared and went on alone. With the mask that test now raises `HORNET START`; without, it's removed (no Hornet even with Void Heart). H Stab Antic puts him at y 8.91 in "Self" space, his own room's height: a SetPosition on his own body in Self space is now moved onto the arena like a World one. The 0.9.269 nudge (`HORNET START` sent after 20 s) did nothing, since it isn't a global event: removed; Phase Control is still let go after 30 s without her scene so he can always die. From her scene as logged: she holds him for 8 s (his "Idle Timer"), less 1 s for every hit he takes, then he breaks free and wounds her.

## 0.9.269

**Shell in a Cell, piece 4, step 1: Hornet and the knockout.** With the mask, the Hollow Knight's Phase Control no longer tests Void Heart at his last phase: it always calls Hornet (HORNET READY), and her scene runs as the game has it (H Stab Antic, H Scene 1–4, H Collapse, then held in H Collapsed; enough hits there and he breaks free, H StunOut). Held, he isn't a way into a dream ("Dream Enter" kept off, his Dream Nail reject kept on). **A Pale Plancha landing on him while he's held knocks him out** (the user: not killed): he isn't hit, the bell and "Knockout!" play, his machines stop and he stays slumped in her threads, the music stops, the crowd roars, Hornet has her say (`ShellCellHornetKnockoutLine`, in her voice), the gates open and the token appears beside him. The run remembers it (`LS.ShellCellKnockout`, `ShellCellKnockouts`) for the Pure Vessel ending to come. **Killed after she held him** (by nail, or after he broke free): the usual fall, then Hornet chides the Knight (`ShellCellHornetCarelessLine`). Both lines are Claude's drafts for the user to rewrite. Held, he can't be stunned by the Sage's bolt or the Plancha's stun, or pushed by Bulwark. His watch never frees him while held and gives her scene the longer limit; if her scene never starts within 20 s of his last phase it's nudged (HORNET START between moves), and after 40 s cancelled so he can still die. Her whole scene is logged once (every "H …" state with its actions), and each of her states as he enters it, with where her pieces are. `ShellCellHornet` (on) switches her off.

## 0.9.268

**The last of piece 2's loose ends (from the 0.9.267 run).** The Hollow Knight's music faded in a couple of seconds after he appeared: his cue's own snapshot and the one set beside it each faded over a second. Both now come in over `ShellCellMusicFade` (0.1 s), starting `ShellCellMusicLead` (0.3 s) before he appears (was 0.6). Centring by the letters found none in 0.9.267: the box types its text out, and letters not yet typed read as invisible to TextMeshPro, though they're laid out. Every laid-out letter on the shown page now counts (spaces left out), and the measure is tried for up to a second.

## 0.9.267

**Shell in a Cell fixes and voices (from the 0.9.266 run).** The Hollow Knight's watch counted states by looking once a frame, so his chest shot (which loops Chest Shot -> Chest Shot Loop -> Chest Shot within a frame) looked like one state held for 5 s: he was freed mid-attack and its orange burst stayed on him. Every state of his Control now counts itself as it's entered (a first action), re-entries included. A held state is let go by its own way out where it has one (chest shot -> ChestShot Pause, Stun Air -> Stun Fall), else to Idle with his bursts put away and his gravity back. His stun now ends on the Bronze floor: Stun Land Y is set from the floor with half a unit to spare (he rested at 8.9 against 8.79 and lay there 12 s), and lying still in Stun Air for 0.4 s goes on to Stun Fall. His music's clips are loaded when he's kept, and once playing his channels are put back to their start together (logged where they were). The end-of-course text is centred by its letters, not its text area (which measured 0.10 off while the letters were about 1.6 units right). Elderbug says his Nightmare lines in his own voice in an NPC box, with no "Elderbug:" in the text.

## 0.9.266

**Shell in a Cell fixes (from the 0.9.265 run).** The cages let out their own built-in foe (wave 1's cage: a Shielded Fool), not `Enemy Type`'s: the cage's Init `CreateObject` is pointed at our foe too, and two frames later a cage still holding its own foe has it swapped for ours (logged). The Hollow Knight froze again after a Pale Plancha landed on him: the shared stun hold (`SageLightningArts.Stunned.Hold`, also the Sage's bolt and Bulwark) paused all his machines mid-move; he now takes his own stun instead (his Control's global `STUN`). His watch frees him from any state after 5 s, or 12 s for idling, waiting and stunned states (0.9.265 let a stun state be forever). His music stops when he falls or if the arena is left mid-fight: the arena has no music to go back to, so a cue with no channels is applied (the game's AudioManager stops every channel a cue leaves empty). Hornet turns to the Knight and says her warning in her own voice (a clip from her machines), with no "Hornet:" in the text (`ShellCellHornetLine`, a new name).

## 0.9.265

**Shell in a Cell, piece 3: jobbers** (`Challenges/CellJobbers.cs`; a first test list from the user, not the final one). Once the cage closes, waves of foes come before the Hollow Knight, each let out of a copy of the Bronze arena's own "Colosseum Cage Large" (its "Spawn" machine's `Enemy Type` set to our foe, then `SPAWN`: it drops in, opens, and waits for `KILLED`); a wave is over when all its foes are dead, with the crowd's cheers between. `ShellCellWaves` says what comes: waves split by `;`, foes by `,`, each `Name@x` (0 = left gate, 1 = right) with `+s` to come s seconds into the wave. Default: `Gorgeous Husk@0.7; Cowardly Husk@0.75, Gluttonous Husk@0.25+2`. The foes are loaded with the mod from `Ruins_House_02` (Gorgeous Husk, Royal Zombie Coward, Royal Zombie Fat), their room's "killed" record (PersistentBoolItem) dropped so a foe beaten here isn't counted dead next time. The Colosseum Manager's sound machines (Audio Cage Up/Open, Audio Plat Up/Down) stay on now, for the cages' sounds.

## 0.9.264

**The Hollow Knight, second pass (from the 0.9.263 run).** He froze mid-dash against the left gate: the gates block but aren't terrain, so a dash that ends on hitting a wall never ended; now a terrain wall stands in each gate for the fight (`ShellInACell.Walls`, removed when he falls). `HollowKnightBoss.Watch` sends him back to Idle if he stays over `ShellCellStuckSeconds` (5) in a state that isn't waiting, idling, stunned or Hornet's, and counts every state he enters (logged when he falls, to see his moveset). `Jump X` is no longer shifted (the log showed it's a jump's distance, clamped −40..40, so his jumps were broken), and only the variables whose starting value is a place (`Plume Y`, `PuppetSlam Y`, `Stun Land Y`) are shifted. Music: his cue is applied with its snapshot, plus Battle Start's own snapshot from the same state (it came in only when his Phase Control changed snapshot late in the fight); when he falls, the room's own music and snapshot come back (`RoomMusic`), so his theme doesn't follow the Knight home. A centred (Lore) message's text area is shifted by margin so its middle meets the screen's (the end-of-course box was about 95 px right), and put back when the box closes (`Talk.CentreLore`). With the mask but fewer than `PlanchaMasks` lifeblood, Hornet tells the Knight once, as they come near, to gather their strength (`ShellCellHornetWarning`).

## 0.9.263

**Shell in a Cell, piece 2: the Hollow Knight in the Bronze arena** (`Challenges/HollowKnightBoss.cs`). "Boss Control" is loaded with the mod from `Room_Final_Boss_Core`; its child "Hollow Knight Boss" (the fighter; the chained "Imprisoned Knight" intro is left behind) is copied, switched off, into the arena once the Knight is past the left gate. Its "Control" machine's position variables are set for the arena (`Left X`/`Right X` to the gates, less his own room's margin; `Plume Y`, `PuppetSlam Y`, `Stun Land Y`, `Jump X`, `Tele X`, `PlumeL/R X` shifted by the difference between the two arenas' middles and floors, his own floor being 5.21). Typed-in coordinates are found at run time and shifted the same way: a world SetPosition's x/y, and any number compared with or stored in one of those variables (FloatCompare, FloatInRange, FloatClamp, SetFloatValue, RandomFloat; iTweenMoveTo too), every change logged. "Phase Control" "Die" is emptied (no `killedHollowKnight`, kill count or story record; no corpse, so no ending) and calls back instead; its phase-4 Void Heart test (Hornet) is taken out until piece 4. The arena is measured from its two gates and a raycast to its floor; the gates get `GATE CLOSE` and the crowd `CROWD CHEER`, and Battle Start's music cue plays. The placeholder token is hidden until he falls, then lies mid-floor and the gates open. `ShellCellBoss` (on) can switch him off.

## 0.9.262

**The Mask Maker at home; the temple door's look and prompt (from the 0.9.261 run).** The Mask Maker's copy sank into a branch room's floor and is too wide to stand well elsewhere, so (the user's tweak) a qualifying descent now opens a way to **his own room**, `Room_Mask_Maker[right1]`: the generator hangs it off a free exit facing his door in a side branch's room (last rooms first), or failing that off a main-path room as a side branch of its own (`LoopPlan.HangRoom`, `LoopLayout.MaskMakerLink`; its own random, so the rest of the loop is unchanged; his room is kept out of Shell layouts). It's worked out for every Shell run without the Plancha, and rewired only when `MaskMakerVisit.Schedule` sets `MaskMakerOpen` (6 lifeblood at the drop, or `TestMaskMaker`); `LS.Links` is refreshed after. His real figure is made talkable there (`Talk.Make(…, replace: true)`), with the same gift. Shell in a Cell's temple: the three Dreamers' masks on the opened door are hidden, and since its own Enter prompt never showed, the game's floating arrow says Enter at its Prompt Marker while the Knight is in the doorway (`ShellInACell.DoorPrompt`).

## 0.9.261

**Shell in a Cell, piece 1 (the temple antechamber), and fixes from the 0.9.260 run.** On a Shell run, Dirtmouth's right exit is **Shell in a Cell** (`Challenges/ShellInACell.cs`; `ChallengeCourses.For("Right")` now chooses by blessing, `ChallengeCourses.Run` is the run's pair): it leads into the Black Egg Temple (`Room_temple[left1]`), whose sealed door stands open (its "Control" machine put in "Opened"; no Dreamer flag set). The door (`door1`, whose machine sends the Knight to `Room_Final_Boss_Atrium`) leads into the Bronze arena (`Room_Colosseum_Bronze[left1]`; `CourseRoom.ExitLeadsTo`), with the Colosseum Manager's machines switched off and a placeholder token in the middle of the floor (a spot of our own: `ChallengeCourse.FinishScene/X/Y`). Same abilities as every hard course; death is real and there's no safe spot (no Save and Quit: wrestlers don't get to). With the Plancha's mask Hornet waits outside the door with HORNET_PRE_FINAL_BATTLE (her Dreamer checks skipped); without it she's gone. Quirrel is away for the visit. Also: **lost Salubra's prompt** is now the floating Listen arrow whenever a figure's own talk machine doesn't answer (her Prompt machine was raised by hand since 0.9.226 but never showed); **every loop has a side branch** (an open one, `Branch.Open`, off any free exit when no lock can take one; a locked one is still preferred; the last tries may go without, `LoopPlan.BranchOptional`), so a loop with no new ability now has a cache too; the Shell's crowd beckon is **louder** (`ShellHardBeckonGain` 3, the samples multiplied by `SfxGain`, since a source's volume stops at 1); **Elderbug grows 5% with each Nightmare** (`ElderbugNightmareGrowth` 1.05, with the 1% per descent; resized at once when one is counted).

## 0.9.260

**The Mask Maker waits in a side branch.** Side rooms ("off the way") are nearly only loop 1's Ancestral Mound, so 0.9.259 mostly put him on the main path. He now stands in the last room of one of the loop's locked branches (opened by the loop's ability, ending at its reward), preferring one entered by a side door; loop 1's room off the way if there's no branch; with neither, he isn't met this descent and comes in the next that qualifies. Log: `The Mask Maker waits at the end of a side branch in …`.

## 0.9.259

**The Mask Maker gives the Pale Plancha.** `Hub/MaskMakerVisit.cs`: when a Shell descent starts (`StartLoop`, at the drop) with the Knight carrying `PlanchaMasks` (6) lifeblood and `PlanchaOwned` not yet set, he's placed in a side room ("off the way") if the layout has one, else a main-path room, never the guardian's, the lost figure's or Cornifer's room (`LS.MaskMakerByLoop`). He returns in each such descent until the move is claimed. Talking to him gives it as a gift: `PlanchaOwned`, and the game's big item card with the mask and how to use the move. His three lines are **placeholders**. Dev: `TestMaskMaker` ("Mask Maker in every Shell descent"). Log: `The Mask Maker waits off the way in …`, `The Mask Maker stands in …`, `Mask Maker: the Pale Plancha given`.

## 0.9.258

**The knockout bell tuned to a boxing bell.** Measured from the user's recording and a boxing-bell sound effect: in game, `bell_hit` at 0.75 rang at ~1494 Hz with overtones at 1.83x, 2.80x and 3.82x (2735, 4185, 5712 Hz) and was loudest at the top; the boxing bell rings at 1272 Hz with overtones at 1.77x, 2.64x and 3.60x (2252, 3355, 4579 Hz), loudest at 2252. The same kind of bell, about 3 semitones high and much brighter. Now played at `PlanchaBellTone` 0.62 (partials near 1235, 2260, 3460, 4720 Hz; a new name, `PlanchaBellPitch` is no longer used) through a low-pass at `PlanchaBellLowPass` (3500 Hz).

## 0.9.257

**The Heart Piece pose, and the bell rung seven times** (the 0.9.256 video: the user picked the Heart Piece pose and likes the bounce; the crouch before it still snapped to the arms-out frame).

- **The wind-up** now reaches the Heart Piece pose through that clip's own first frames ("Collect Heart Piece" 0–3: upright, bowing, curled, arms opening; `PlanchaIntroFps` 16), from whatever airborne frame the Knight was in, as the game's pickup does; the crouch ("Quake Antic") is only for the other poses. **At the charge** the clip's own burst of light (frames 4–5) plays, then the arms-out loop again: a charge cue drawn in the Knight's frames, so LessFlashingLights can't hide it.
- **Heart Piece is the default** (`PlanchaPose`, a new name; `PlanchaHoldPose` is no longer used). The dev menu's "Plancha: held pose" still switches it.
- **The knockout bell** rings `PlanchaBellRings` (7) times, `PlanchaBellGap` (0.3 s) apart, at the same pitch (0.75), in real time so the slow motion doesn't stretch it.

## 0.9.256

**Knockouts on any foe (dev), and a held pose whose cloak moves.**

- **Dev: "Plancha: any foe can be knocked out"** (`PlanchaKnockoutAnyFoe`, off): any foe the Plancha finishes gets the pitched-down bell and the KNOCKOUT! card, not only the loop's guardian.
- **The held pose:** after the wind-up's crouch ("Quake Antic"), the Knight now holds a looped pose whose cloak moves (`PlanchaHoldPose`, dev menu "Plancha: held pose"): **Roar Lock** (frames 3–5: braced, cloak streaming; the default), **Heart Piece** ("Collect Heart Piece" 6–8: arms flung out, cloak flared, a taunt to the crowd before the dive; it leads straight into the fling's arms-out frame), **Wall Slide** (0–3: looking down, cloak lifting), or **Crouch** (as before). `PlanchaHoldFps` 12. Chosen from the 0.9.255 clip pictures.
- **The clip dump** keeps its camera and sprite across room changes (0.9.255's came out blank from "Enter" on, after the room changed under it) and redraws any picture that came out blank.

## 0.9.255

**The Plancha's transitions from the Knight's own frames** (the 0.9.254 log: the spotlight works (user), the crawler stun held both foes (`held by position (Climber)`, `(Walker)`), and the clip dump drew 25 clips before stopping on a frame with no picture).

- **The drop:** the frames show that the Vengeful Spirit pickup's "Collect Magical 3" is the game's own way into "Collect Magical Fall": frame 1 flung upright, 5–7 laid out flat head-back, 8 tipping head-down. The drop now plays those five frames (`PlanchaTipFps` 20, ~0.25 s) over the hop, then the fall; the turning copy of 0.9.253 is only a fallback (`PlanchaTipClip`).
- **The bounce off a foe** plays the same frames backwards (flat, then upright) before the airborne pose.
- **A miss** keeps 0.9.254's order: "Collect Magical Land" (head back) → turn round → "Prostrate" → "Prostrate Rise" (the frames confirm Prostrate's head is in front).
- **A spotlight sound** can be named (`PlanchaSpotlightSound`, any clip already loaded; none by default; `PlanchaSpotlightVolume` 0.8); it plays as the wind-up starts and logs whether it was found.
- **The clip dump** now draws only clips with no picture yet, leaves a frame with no picture blank instead of stopping, and adds 15 clips to look through for a held pose whose cloak moves (Idle Wind, Wall Slide, Fall, Airborne and others among the first list that 0.9.254 didn't reach).

## 0.9.254

**The Plancha, third pass** (the 0.9.253 log: hits caught under and beside the Knight, the bounce landing facing the foe both ways; videos of a miss and a tiktik hit).

- **The head stays put on a miss:** frame by frame from the video, the fall and its two landing frames are drawn with the head behind the Knight and the lying and rising frames with it in front, so the turn now comes after the landing frames, as they lie flat (0.9.253 turned before the landing frames, so they showed the head on the wrong side).
- **The tip-over turns the right way:** toward the Knight's back, where the fall clip has the head (0.9.253 turned it forward, then the fall swapped it over), by `PlanchaTipAngle` (80°, a new name).
- **A spotlight:** the vignette is now a stage spotlight: clear ~1.6 units round the Knight, fully dark by ~7, to `PlanchaSpotlight` (0.88), built up evenly over the charge and `PlanchaSpotlightExtra` (1 s) more while the buttons stay held, then fading as they drop.
- **Stunned crawlers move again afterwards:** switching a tiktik's own `Climber` script off left it stuck for good; crawlers and walkers are now just pinned in place (position and turn) each frame of the stun (`held by position (Climber)` in the log).
- **Clip pictures (dev):** `Hub/ClipDump.cs` draws ~55 chosen Knight clips frame by frame into `Mods/BorrowedLight/clips/<clip>.png` with an `index.txt`, once (delete the folder to redo; `DumpKnightClips`), so the drop's and the get-up's transitions, and a held pose with a moving cloak, can be chosen from what the frames really show. Logged: `Clip dump: N Knight clips drawn to …`.

## 0.9.253

**The Plancha, second pass** (the 0.9.252 log: the dive's landing sounds found, `hero_quake_spell_impact` and `hero_void_quake_impact`; the video: a drop onto a tiktik on a ledge's corner counted as a miss, so the Knight took its contact damage and nothing was stunned).

- **Landing beside or half on a foe counts:** the search under the falling Knight is wider (1.2× their width), and on touching the floor anything within `PlanchaLandReach` (1.8) Knight-widths of their feet is hit. Logged with how: `landed on … (under the Knight / beside the Knight on landing)`.
- **No hurt from the impact:** a miss's landing gives `PlanchaFlopGrace` (0.3 s) before they're open to blows; a hit was already covered.
- **Stuns hold crawlers:** the Sage's hold (used by the Plancha) now also switches off a foe's own `Climber`, `Crawler` or `Walker` script (tiktiks and the like move by those, not machines), and logs `movers …`.
- **A vignette** darkens the screen round the Knight while winding up (half as dark during the charge, `PlanchaVignette` 0.55 once charged), fading as they drop; it's in the room, so the HUD stays clear. The aura is a deeper blue.
- **The tip-over:** the held wind-up frame now turns head-first through `PlanchaTiltAngle` (65°) over the hop before the fall clip takes over (a drawn copy of the Knight turns, `PlanchaTilt`, while their body stays upright; slowing the clip's first frames in 0.9.252 didn't help, as its first frame is already flat).
- **The head stays on its side on a miss:** the landing and lying clips have the head on the other side from the fall's (as in Stumble 0.4), so the Knight turns round as they land (`PlanchaFlipOnLand`).
- **The falling loop back at 12 fps** (`PlanchaFallLoopFps`; the user meant the cloak in the held pose, not the fall).
- The stuck watch leaves the Knight alone during a Plancha (a long hold in the charged pose read as stuck). Every Knight clip is logged once (`Scouts: all the Knight's clips …`) to look for a held pose whose cloak moves.

## 0.9.252

**The Plancha, from its first playtest** (the user's tweaks; the 0.9.251 log confirmed the wind-up, the charge, wild-first cost, a miss and getting up, the cooldown refusal, and hits on a Climber and a Zombie Runner for 15 with a 2 s stun).

- **The mask** sits flush with the HUD's frame (`PlanchaIconLeft` 92, a new name; it moves right of Bulwark's icon when that shows) with a faint breathing lifeblood-blue light behind it (`PlanchaIconGlow` 0.45), dimmer while it isn't ready.
- **A charged aura:** a soft blue light behind the Knight grows through the wind-up, then swells and pulses once charged (`PlanchaAura` class; `PlanchaAuraAlpha` 0.6, `PlanchaAuraSize` 3.2), so readiness shows even where LessFlashingLights holds back the white flash.
- **Louder landings:** the hard landing and Desolate Dive's own landing sound (read from the Knight's "Spell Control" machine; logged once: `the dive's landing sounds: …`) played together above full volume (`Sfx.PlayLoud`, `PlanchaImpactGain` 1.8), deeper on a foe, with a big shake on a foe and an average one on the floor.
- **The bounce off a foe** goes backwards (`PlanchaBounceBack` 7, up `PlanchaBounce`), the Knight turned to face the foe, unhurt the whole way and `PlanchaLandShield` (0.5 s) after landing; control comes back on landing (or after 2 s). Logged: `back down after the bounce (…), facing …`.
- **A smoother start to the drop:** on release the Knight hops up a little (`PlanchaHop` 6) while the fall clip's first two frames (tipping onto their front) are slowed to fill `PlanchaTipTime` (0.18 s), easing into the full drop speed.
- **The cloak streams:** the fall clip's loop has the cloak flowing up behind the Knight but plays at 12 fps; it now plays at `PlanchaFallFps` (24).

## 0.9.251

**The Pale Plancha (first build).** `Blessings/PalePlancha.cs`. On a Shell run with the move (`LS.PlanchaOwned`, which the Mask Maker will give; for now the dev menu's **Pale Plancha without the Mask Maker**, `TestPlancha`) and at least `PlanchaMasks` (6) lifeblood masks: in the air, **hold Super Dash + Down**. The Knight hangs in the air winding up ("Quake Antic") for Crystal Heart's own charge time (read from its machine; `PlanchaChargeTime` 0.8 if it can't be), flashing white with the nail-art charge ding once ready; letting go early calls it off for free, and a hit while winding up cancels it. Let go once charged: `PlanchaCost` (2) lifeblood masks are spent, wild first, and the Knight drops belly first ("Collect Magical Fall") at `PlanchaFallSpeed` (30), unhurt on the way.

- **On a foe:** `PlanchaNailMultiple` (3) × nail damage; 0.4 s of slow motion (`PlanchaSlowScale` 0.25) with the sound muffled (a low-pass at `PlanchaMuffleHz`); grafted lifeseeds shaken loose; the foe stunned for `PlanchaStunSeconds` (2, the Sage's lightning stun) unless it was stunned by a Plancha within `PlanchaStunCooldown` (15); the Knight bounces up (`PlanchaBounce`) in control. If it ends the loop's guardian: the stag bell pitched down (`PlanchaBellPitch` 0.75) and a **KNOCKOUT!** card.
- **On the floor:** a flop ("Collect Magical Land"), a moment flat ("Prostrate", `PlanchaFloorTime` 0.6 s), then up ("Prostrate Rise" at `PlanchaRiseSpeed` 1.5×), open to blows.
- **Cooldown** `PlanchaCooldown` (25 s), shown on the luchador mask beside the shield icon (`PlanchaHudLeft/Top/Size`): bright when ready, dimmed with the seconds left, or dimmed while under 6 lifeblood; a swell when it's back.
- **The mask** (`Resources/plancha_mask.png`) is redrawn as the user asked: mostly blue, a shade darker than the lifeblood, with the soul vessel's own engraving in white and its contours kept (`tools/plancha_mask.py`).
- Logged: `Pale Plancha: winding up …`, `charged`, `off they drop (…)`, `landed on … for N; … KNOCKOUT / stunned / not stunned`, `missed; flat on the floor`, `back on their feet`, `called off …`, `not ready` / `needs 6 lifeblood masks`.

## 0.9.250

**The plaza sign glows; the Pale Plancha's mask.**

- **The plaza sign** gets a faint warm glow behind it after the first descent, in place of the twinkle that never found a source: a soft round light (`Hub/PlazaSign.cs`, `SignGlow`), a little larger than the sign, breathing slowly between 70% and 100% of `PlazaSignGlowAlpha` (0.35). Logged: `Plaza sign: readable now; a faint glow behind it …`.
- **The splash is named the Pale Plancha** (the user's pick). Its HUD icon's first draft, `Resources/plancha_mask.png`, is the inventory's soul vessel (the user's choice of starting point) dressed as a luchador mask: flame-edged eye panels, a forehead stripe and a mouth ring in lifeblood blue, multiplied over the ceramic so its engraving shows through. `tools/plancha_mask.py` remakes it from the sprite. Not used in game yet.
- **Start-up scouting confirmed** (0.9.249's log): everything loaded. The Mask Maker is tk2d ("Maskmaker Anim": Idle, Startle, Talk Left/Right, Return Left/Right, Mask Idle/Fall 1-3) with the usual `npc_control`, so he can talk like the lost figures; the stag bell rings with `bell_hit` (4.6 s); the Knight's "Collect Magical Fall" is 5 frames at 12 fps looping from frame 2 (made for a long fall), "Collect Magical Land" 2 frames, "Prostrate Rise" 21 frames.

## 0.9.249

**The user's sound picks, and scouting at start-up.**

- **The challenges' beckon** is `Hallownest_Call`, the Godseeker's call (`ChallengeBeckonSound`; a new name, since the old `ChallengeCallSound` was saved empty). It lives only in Godhome's `GG_Unlock_Wastes`, so it's loaded with the mod from `Sequence/Hallownest_call_event/Audio Player Actor` (found by reading the room's file). **The Shell's hard course** (to be "Shell in a Cell") beckons with the Colosseum's distant crowd instead, `col_distant_atmos` from `Room_Colosseum_01`'s "Audio Field", a loop heard for `ShellHardBeckonSeconds` (4), faded in and out (`Sfx.PlayFaded`).
- **Uncontrolled's swap sound:** `ui_button_confirm`, as the two buttons land in each other's places on the card (logged once: `Uncontrolled: the swap's sound …`).
- **Scouting** (`Hub/ShellScouts.cs`): the Mask Maker (`Room_Mask_Maker`, "Maskmaker NPC") and the stag station's bell (`Room_Town_Stag_Station`, "Station Bell") are loaded with the mod and described at start-up (parts, tk2d and Animator clips, machines and states, sounds, conversation keys: `Scouts: …`), and the Knight's fall clips for the splash ("Collect Magical Fall", "Collect Magical Land", "Prostrate Rise", the dive's) the first time the Knight is met. The Colosseum Manager is read from its room's file instead (too big to load whole).
- The plaza sign's twinkle is dropped (the user: the sparkle was Silksong's bulletin boards); something else will make the sign stand out.

## 0.9.248

**From the 0.9.247 playtest** (log, two videos, a screenshot).

- **Soul Master couldn't be grafted.** A guardian's fight is often a scene of its own loaded on top of the room (Soul Master in `Ruins1_24_boss`), and the Shell's foe search only took the room's own scene: seeds never stuck to him and bursts didn't reach him. `SceneObjects.IsLiveFoe` takes the room's `_boss` scene too, for the graft, Bloodburst and the grenade's burst (`ShellLifeblood.BurstAt`), and Bulwark's stun (the Sage and the Blade already allowed for it).
- **Loose seeds walked half sunk into the floor.** They stood 0.25 under their middle; now on their picture's bottom (measured as they drop off; logged as `standing N above its middle's floor`).
- **HUD lines sat on top of text boxes.** The mod's HUD overlays (Heavy Carapace's "-x% speed", Hesitation's focus cost, Restless, Untouched, Bulwark and Storm Cloak) now slide out with the game's own HUD, read from the HUD canvas's "Slide Out" machine (`Is HUD Out`), so they're gone during conversations and lore tablets (`Hud.GameHudOut`, logged once).
- **Quirrel's text looked indented.** Wanderers (and Grimm at the nursery) used ItemChanger's `Lore` type, which centres the text for lore tablets; a figure speaking now uses `LeftLore`, as the game's own dialogue does. The first three messages of a session log the box's layout (`Talk: the dialogue box's layout …`: alignment, margins, the first characters and where each line starts), in case an indent remains (Myla's text, already left-aligned, showed one before).
- **The broken bench came back whole at the far end of a trip.** A Pocket Bench trip that sets out from a wreck now arrives at one: the bench there is broken at once under the trip's cover, with no crunch or shake (`CarapaceBench.BreakOnArrival`; log `set out from a wreck, so the bench in … is a wreck too`), so the Knight pictured in the wreck glides onto a wreck. Either way round (Dirtmouth to the descent, or back). A bench that would break on arrival anyway (the full load) doesn't break twice.

## 0.9.247

**From the 0.9.246 playtest** (log and video: the graft sticks and throbs, bursts when left, and a seed whose foe died ran to the Knight and came back with a slash).

- **Fixed: the seed turned into a cocoon when full.** 0.9.246 played the lifeseed library's "Cocoon Sweat", which is the whole cocoon's own animation (drawn 1.4x, it filled the screen's corner). A full seed now keeps its own "Scuttler Run" clip at `ShellGraftFullSquirm` (2) times its speed, with the throb.
- **Heavy Carapace keeps the jump** (the user: room logic will need to account for the load; for now, no lower jump). `CarapaceJumpLowers` (new, off) gates it; the log says `jumping 1.00x`.
- **Heavy Carapace on the HUD** (`Run/CarapaceHud.cs`): "-16% speed" right of the Geo count, in lifeblood blue that deepens toward the most (24%), swelling when it changes; shown while any lifeblood weighs on the Knight.
- The splash's flop is Stumble 0.4's fall, the Knight's own "Collect Magical Fall" / "Collect Magical Land" (the Vengeful Spirit pickup's), not the trip's (spec doc updated).

## 0.9.246

**The Lifeseed Graft** (`Blessings/LifeseedGraft.cs`; the first of the Shell's boss tools, spec in the project doc `claude/shell-boss-moves.md`). The Lifeseed Grenade changes; the favor is now named "Lifeseed Graft".

- **Sticking:** a thrown seed that comes within `ShellGraftReach` of a live foe holds on there and feeds: a bite every `ShellGraftTick` for `ShellGraftFill` seconds, about one nail hit (`ShellGraftFeed`) in all, at least 1 a bite. Bites come straight off the foe's health (no knockback, no flash); a bite that would kill is a real hit, so the foe dies the game's way. A shielded (invincible) foe isn't bitten. The seed swells to `ShellGraftSwell` with a little gulp each bite.
- **Full:** it stops feeding, plays the lifeseed's sweat clip (any clip named like "sweat"; logged as `a full graft sweats with …`) and throbs, faster as `ShellGraftWindow` runs out. A nail art (Cyclone, Great or Dash Slash) striking that foe pops every full seed on it: no explosion, a small blue splash, and the mask comes back. Ordinary slashes do nothing to a stuck seed. Left past the window, it bursts as the grenade did.
- **Loose:** if the foe dies or vanishes first, the seed drops off and runs to the Knight; any nail hit box (everything under the Knight tagged "Nail Attack") touching it takes it back. `LifeseedGrenade.ShakeLoose(foe, why)` is there for the splash.
- **The queue:** a seed keeps its mask's kind. Put back, a wild one goes back on top of the wild count, so it's the next one pulled (ShellLifeblood already pulls wild first).
- **Limits:** at most `ShellGraftMax` (3) out at once; with 3 out, Dream Nail pulls nothing. A seed that misses every foe bursts on its fuse as before. A seed dropped when the Knight is hit can graft onto a foe it falls against.
- **Claude's defaults (confirm):** the numbers above (the spec's starting suggestion); leaving the room, loose seeds come back with the Knight and stuck or flying ones are spent; the favor's new name and text.
- Also scouted for the splash and the Mask Maker (in the spec doc): Stumble's flop, the Mask Maker's room, the Colosseum's machines, the stag bell's sound.

## 0.9.245

**Heavy Carapace's broken bench and the Pocket Bench** (the user's request). The pocket bench is no longer spared: with the full load it gives way like Dirtmouth's.

- **Leaving:** the trip waits for the crash (`CarapaceBench.Breaking`), lets the Knight sit in the wreck for `PocketBenchBrokenBeat` (1 s), then goes. The cut-out in the white circle includes the wreck (`CarapaceBench.WreckHere`, every piece moved to layer 31 with the Knight), and so does the picture for the window back.
- **Arriving:** a bench that would break on arrival (Dirtmouth's on the way in, the pocket bench on the way back) waits until the screen has cleared (`PocketBench.Arriving`), so the crash is seen, not just heard under the black.
- Logs: `Pocket bench: the bench gave way under the load; the trip goes on from the wreck after 1.0s`, `the Knight on … (broken) cut out`, and Heavy Carapace's own `… gave way under N lifeblood masks`.

## 0.9.244

During a Pocket Bench visit, the window behind Dirtmouth's bench appeared about 1.5 s after each arrival in town, for example on coming out of Sly's shop. It waited with the fresh picture of the bench, which is taken after the game's fade-in. The window now goes up as town loads, already open; only the picture waits. The 0.9.243 video confirmed the glide and the Knight in the white circle.

## 0.9.243

**The Pocket Bench's fade, from the 0.9.242 videos.** The trip worked both ways in the 0.9.242 log (arrival in 0.6–0.7 s, soul put back, the clock skipping 25 s and 142 s in town). The user asked for two changes. Also fixed: Dirtmouth's bench was copied with a tween caught mid-run (its lamp), and the copy threw `iTween.RetrieveArgs` errors on every spawn. The tween is taken off the copy (`Pocket bench: Dirtmouth's bench copied (…; N running tween(s) left behind)`).

- **The Knight in the white circle:** while the screen is covered, the Knight sitting on their bench shows in front of the white. The picture is cut out by a spare camera with the main camera's settings that sees only the bench's own picture and the Knight's body, both moved for one render to layer 31. It renders twice, over black and over white, and the difference gives each pixel's coverage. It's centred on the seat, as the circle is, so it lines up with the live Knight as the white fades in and out. Log: `Pocket bench: the Knight on … cut out: N×N px, M% of it drawn`.
- **The circle glides:** it holds still where the old bench was while the room loads. Once the Knight is resting on the new bench and the camera has settled (`PocketBenchSettle`), it glides to the new bench's place over `PocketBenchGlide`, eased, then clears. 0.9.242 snapped it to wherever the new bench happened to be, then chased the camera.

## 0.9.242

**The Shell's Pocket Bench** (`Blessings/PocketBench.cs`, `Blessings/PocketPortal.cs`; designed in the "Shell pocket portal" handoff, Dec 17). The whole feature in one build: the combo (Super Dash charge + Dash; a crystal-less charge pose before Crystal Heart), the bench, the trips both ways, the window and the two-layer fade, the once-a-descent limit, no guardian rooms, the well shut, and Uncontrolled kept through the visit. The user's choices: the whole hub is open, the use is spent on opening and the bench stays in its room, descents only (not the courses), and the clock stops in town.

- **How the trip works:** each end uses the game's bench respawn, the path a loaded save takes. The respawn spot is set to the other bench (Dirtmouth's `RestBench`, or the pocket bench's own name), and `GameManager.ReadyForRespawn` loads its room. `HeroController.Respawn` then sends that bench's "Bench Control" `RESPAWN` with `RespawnResting`, so the Knight arrives already sitting. On the way back the pocket bench is placed as the game looks for the spot (`HeroController.LocateSpawnPoint`), and `KeepRespawnOnBench` waits until the Knight arrives. `Respawn` empties the soul vessel (`ClearMP`), so the soul is put back.
- **The visit:** `LS.PocketVisit` is on, and `LoopActive` is off so the hub works as it does between descents. The descent's layout, links and guardian state are untouched. `ShiftLoopClock` skips the time away, and `LoopStartGeo` moves by what was spent in town. Added checks: Tithes' trial check counts a visit, Uncontrolled's watcher and pause panel stay on in town, the courses and the challenges' call wait, the finale's well and welcome-back don't fire, Iselda doesn't read letters, the stuck watch excuses the trip, and Heavy Carapace doesn't break the pocket bench. A save loaded during a visit takes the descent up again, so it's abandoned as usual (`ResumeForAbandon`).
- **The looks:** the window is the main camera's own render (moved for one frame at the end of a frame, with the Knight and anything riding the camera hidden), cut round with a soft pale rim and set just behind the bench. The fade is a screen overlay: a black layer with a round hole (the hole's texture stretched over the screen, its solid edge clamped outward) and a white disc with the same edge. Both follow the bench and glide to the new one while covered.
- **Claude's defaults (confirm them):** the name "Pocket Bench". `dream_enter` as the opening sound. A Dirtmouth bench sit only leads back after the Knight has stood up from arriving. After the trip back, the pocket bench stays until the room is left, as an ordinary bench. Hesitation: the Dirtmouth bench mends, so the trip is a heal.

## 0.9.241



- **Cornifer in the ground:** in Crossroads_18 the floor by the door was too short, and the room-wide search picked a floor 3 below, under a thin ledge, inside the stonework the art draws. It passed because it only asked for 2.5 clear overhead, and Cornifer is about 3 tall. That search (`LostNpcs.Platform`) now needs 3.75 clear (`PlatformHeadroom`).
- **Hesitation benches:** they no longer play the HUD's refill. `HeroController.MaxHealth`, which the bench's `CharmUpdate` calls, sends the Knight's proxy machine `HeroCtrl-MaxHealth`. Its "Healed Max" state broadcasts `HERO HEALED FULL`, so every mask animated full even though the masks were put back after, leaving gaps and wrong counts. At a no-mend bench (sitting, or near it just before sitting), `MaxHealth` and `MaxHealthKeepBlue` are now skipped. Log: `Blade (Hesitation): HeroController.MaxHealth skipped at the bench…`.
- **Elderbug (`Hub/ElderbugShrink.cs`):** he is 1% smaller after every finished descent (0.99^descents done) and 5% larger with every Nightmare (1.05^nightmares, 0.9.261), feet kept on the ground. The user's requests.

## 0.9.240

The pause diagram is confirmed lined up (0.9.239 screenshot). The first descent's swap card is now timed from the user's video. "Descent 1 of 12" fades in about 2.5 s after the landing and is gone about 9 s after, and 0.9.235's watch on its "Large Title Folder" never saw it. When the save has never been in the Crossroads (`PlayerData.visitedCrossroads` false as the descent starts, before the title sets it), the card waits until 9.5 s of game time after the landing, so a pause holds it as it holds the title. Other descents are unchanged.

## 0.9.239

In the 0.9.238 screenshot the labels were right, but the pad slid left off the screen. A `preserveAspect` Image draws its sprite against its pivot (bottom left here), not centred in a box wider than the sprite. The picture now gets a box exactly the sprite's drawn size, starting between the two label columns, with preserveAspect off.

## 0.9.238

The pause diagram shows (0.9.237 screenshot). Its labels were at the right heights, but all about 190 px to the right: the unopened menu's layout hadn't centred its picture, so sideways places measured off. Heights still come from the menu. Each label now sits at its line's end: left-side labels right-aligned just outside the picture's left edge, right-side ones just past its right edge (the lines on the game's pictures run to their edges). The picture is sized to fit between the two columns of real text widths. On the first descent the swap card now waits 2 s longer after the big area title (2.6 s).

## 0.9.237

The 0.9.236 log found the Controller menu (`_UIManager/UICanvas/ControllerMenuScreen/Content/ControllerProfiles`, 6 pads, Xbox One with 13 labels), then fell back with "XboxOneButtons holds no labels with text". Each `ControllerButtonLabel` also sets its text box only in `Awake` (`GetComponent<Text>()`), so the panel now takes the `Text` on the label's own object.

## 0.9.236

The 0.9.235 log gave the reason for the key list on a pad: "ControllerDetect has no controllerImage". The Controller menu's script fills that in only in its `Awake`, together with its base height (`profileYPos`), and `Awake` hasn't run until the menu is first opened. The panel now takes the `Image` on the script's own object and that object's place, as `Awake` would. It lays the menu out for the pad, measures it, then puts back every change (sprite, scale, place, which pad's labels are on), so the menu's own `Awake` later reads its true place. Every `ControllerDetect` loaded is logged once, and the one with both a picture and pads is used.

## 0.9.235

After the first look at Uncontrolled (0.9.234 log). The swap card ran into the game's big first-visit area title ("Descent 1 of 12", shown the first time a save enters the Crossroads). It now waits for it: up to 2 s for it to start, then until AreaTitle's "Large Title Folder" is switched off (only the big title uses it; the small bottom-left one doesn't hold the card up). On an Xbox One pad the pause panel showed the key list: the diagram gave up without saying why. It now logs the Controller menu's whole table of pads (`Uncontrolled: the Controller menu … has N pads: …`) and the reason for any fallback (`no controller diagram, the key list instead: …`). It also looks for the menu's script anywhere loaded, and a pad with no labels of its own borrows another pad's.

## 0.9.234

Uncontrolled's pause panel moves to the bottom left, clear of the mod list, and shows the whole layout. On a controller it is the game's own diagram for the pad in use, the one the Controller menu shows (`ControllerDetect`'s image for `InputHandler.activeGamepadType`: Xbox One, Xbox 360, PS4, Vita, and others where the game has them; PS3 uses the PS4's, as the game does). Every line keeps its label where the game puts it, written as the game writes it but naming the action that will be on that button in play. Moved actions are gold. On the keyboard (or with no diagram) it lists all eight actions with their keys, moved ones gold. The device is read from `InputHandler.lastActiveController`, so it follows whichever the player last touched. Log: `Uncontrolled: the pause diagram: … N labels, drawn WxH: …`.

## 0.9.233

A new tithe for any run, **Uncontrolled** (`Run/Uncontrolled.cs`): each descent from Dirtmouth, two of the eight actions a controller can rebind (Jump, Attack, Dash, Focus / Cast, Super Dash, Dream Nail, Quick Map, Quick Cast) trade buttons, on top of every swap before. The pair is drawn at random from the run's seed (a lucky pair can undo an earlier swap), kept in `LS.UncontrolledSwaps`, and a replayed descent keeps its own. Keyboard and controller swap together. Controls are the player's own in Dirtmouth and while paused; the pause menu shows what has moved, with the game's own button icons, at the top left. As each descent begins, a card shows the two actions with their buttons trading places beneath them. The swap is made on InControl's bindings in memory only. Everything that would write the bindings to the player's settings, or rebuild them from those settings, puts the player's own layout back first (closing the keyboard or controller menu saves them). A crash or quit therefore leaves nothing behind. Weight 3, tablet from loop 3; its trial swaps one pair until the descent ends. Dev menu: "Uncontrolled: swap now". The Tithes menu's rows are closer together to fit seven.

## 0.9.232

After the 0.9.231 look at the charm copies. The copies' empty places (SFCore's backboards, two rows of notches under the 40 charms) showed on every save; they now show only for copies owned. An owned copy's picture is made to show on the charm screen each time the inventory opens (switched on, its original's picture, faded with the screen as its original is) and its place is logged once. The token's picture is kept from being unloaded. The plaza sign's Soul Sanctum particles rose like steam, so it has no twinkle until the right source is found (Ruins1_23 is no longer preloaded).

## 0.9.231

**The Excess copies charms** (`Blessings/CharmCopies.cs`). Its three guardians that would have given a notch (loops 3, 7 and 11) give a **Charm Token** instead of Pale Ore (`ExcessCharmTokens`). A token spent at the market's exchange machine copies one charm you own, from 18 (the machine opens on copying while a token is held; Dream Nail switches to trading). The copy is its own charm, an SFCore custom charm with the original's picture and notch cost. Worn with the original it doubles the effect: Quick Slash (its ratio again), Strength (+100%), Heart (+2 masks), Greed (+40%), Longnail (+15% reach), Mark of Pride (+25%), Soul Catcher (+3/+2), Soul Eater (+8/+6), Shaman Stone (×1.33 again), Heavy Blow (×1.5 knockback again), Grubsong (its soul again), Stalwart Shell (invulnerability ×2), Sprintmaster (its bonus again), Fury of the Fallen (+150% at one mask), Quick Focus (×0.66 again), Deep Focus (4 masks a focus, same pace and cost), Lifeblood Heart (+2) and Lifeblood Core (+4). A copy does nothing alone or with a broken original. Each charm is copied once, and an original with a copy can't be traded. The Blessing page shows the tokens and copies in the voucher row. Copies of Fragile Heart and the Lifeblood charms are bound with their originals for the Hesitation Blade. Dev menu: "Give a Charm Token".

## 0.9.230

After the 0.9.229 playtest. **The prompt arrow works:** 0.9.229 read it from a King's Pass tablet, which doesn't raise one, so Iselda's and Cornifer's Listen and the plaza sign's Inspect never showed. It's now read off Ruins1_02's tablet's Inspect Region, or found among the loaded prompts in the first room that has one. **The plaza sign twinkles like a City of Tears tablet** (the Soul Sanctum lore computer's sparkles, Ruins1_23), not King's Pass's bubbling. **Storm Cloak's HUD** has lightning behind the Mothwing Cloak icon (a Charged Lumafly zap frame, still) and flickering over it while the cloak is worn (`TkUi.cs` turns tk2d frames into UI pictures; `StormCloakHudBackScale`, `StormCloakHudFrontScale`, `StormCloakHudBackFrame`). The stuck watch excuses the Blessing page being shown and notes an open dialogue box once a room.

## 0.9.229

After the 0.9.228 playtest. **The challenges' call** waits for every post-loop pop-up (the loop report, the training voucher's prompt, a finale card) before its 1.5 s settle, and a course opening now sounds like a lever gate (`switch_gate_gate`, kept from Crossroads_03's toll gate, `ChallengeOpenSound`); `ChallengeCallSound` is now the beckon that follows it (`ChallengeBeckonDelay`, still unset). **The plaza sign**, once the first descent is done, twinkles like a lore tablet (King's Pass tablet's own Glows and Rim, preloaded) and can be read: the game's Inspect arrow, and a box saying the plaza is through the door (`Hub/PromptArrow.cs`). **A drop down the well brings the foes back**, as a bench does (the game's semi-persistent reset, before the first room loads). **Blade totems against a softlock:** short of soul for one spell (33, or 24 with Spell Twister) a totem can always be struck, and with the masks full it fills soul up to that one spell, no further. **An abandoned loop is replayed as it was laid out:** a regenerated layout could put the shrine or a cache elsewhere while the items stayed put, so the new spot gave its vanilla pickup (a journal entry, a seal). **Iselda** gets the game's floating Listen arrow (her own prompt came from the shop region, switched off). **The stuck watch** no longer reports an open dialogue box, the post-loop pop-ups or a Nailmaster's teaching. **Cornifer's map** measures rooms by their drawn lines rather than the pictures' clear borders (joins closer: gap 0.05, was 0.12), and any piece drawn as Cornifer's sketch (`…_Cornifer`) without a RoughMapRoom is swapped for its full picture.

## 0.9.228

The Blade with Hesitation in force (Devout, or its trial): 0.9.227's share-of-health rules replaced by two plain ones. A bench inside a descent leaves masks and lifeblood exactly as they were (nothing refills; wild lifeblood isn't cleared). Fragile/Unbreakable Heart, Lifeblood Heart, Lifeblood Core and Joni's Blessing are bound until Dirtmouth: the charm screen turns them away there as it does Void Heart (a check put first in its "Broken?" and "Black Charm?" states, read from the game's data files), and their descriptions say so. Hiveblood stays free. Hesitation's text adds "and benches there don't mend".

## 0.9.227

The Blade, Devout: a bench inside a descent no longer refills lifeblood either. A lifeblood charm taken off there takes its masks, as far as they're left; one put on brings none until Dirtmouth; wild masks go, as at any bench. Joni's Blessing keeps the Knight at the same share of their health, rounded down, put on or taken off (5/5 masks: 1 and 7 lifeblood; 3/5: 1 and 3; and back). A swap there and back never gains.

## 0.9.226

The Blade, Devout (Hesitation in force): benches inside a descent rest, save and change charms but don't heal; health is only lowered to a smaller maximum. Offers: a charm owned since the offer was drawn (bought in Dirtmouth) is swapped, as the offer opens, for one not owned of its rarity. Lost figures whose own talk machine doesn't start (lost Salubra) get their Listen prompt raised by hand.

## 0.9.225

Log only. The stuck watch no longer writes down Cornifer's map held out, a shop's menu or the charm exchange as the Knight being stuck. The figures in Dirtmouth are named in full again (`ight Mato`, cut short by the rename).

## 0.9.224

The mod is **Borrowed Light**: its name, class, assembly, project and folder (they were Deity Run; older entries here use the new name too). What was saved under the old name is carried over on the first start (`Safety/OldName.cs`). The old build left in `Mods/DeityRun` would run beside this one: the version on the title screen says to delete it.

## 0.9.223

The Blade: the first blow of a descent is saved there and then (`BladeFeats.OnHurtInDescent`), so closing the game (Alt+F4) bars a Flawless replay as quitting does; with every mask full, soul totems can't be struck and keep their charge; a totem's soul is told by its orbs rather than by a window of time, so nail arts' strikes mend too (`BladeTotemWindow` removed). Guardians: "Grimmchild grows" (loops 2 and 4) is Pale Ore while Grimmchild isn't owned. The roadmap, the player README and The Many's handoff are in `docs/`.

## 0.9.222

Build fixes for 0.9.221 (`MapLayout.Grubs`; `Bounds.Expand` returns nothing). The Blade: a descent quit out of once hurt (`HurtAbandonedLoop`) can't be Flawless on its replay (not a Nightmare); soul totems mend a mask per 33 of their soul instead of giving it (`BladeTotemSoulPerMask`, `BladeTotemWindow`; Blade only). The Sage: Storm Cloak is its own perk row (`RightExtraName`/`RightExtraFavor`/`RightExtraIcon`), granted with Stormblade by the hard course; its HUD icon is the inventory's Mothwing Cloak. Guardians: Flukemarm to tier III, Broken Vessel to tier II. Logic: `StricterGates`, Waterways_06[right1] needs Crystal Heart, or Monarch Wings with Isma's Tear. Cornifer: all the base game's Cornifers away (Deepnest's too); a fallback floor is never on a room's roof (Fungus1_26); his letter is put down `LetterDropApart` (2.5) past the Knight, away from him; a letter opens Iselda's shop (`openedMapperShop`). A Quick Map reminder in the first descent with the map (`MapHintShown`). The Fluke Hermit takes the Geo as the talk ends, then puts the charm down free.

## 0.9.221

From the 0.9.219 playtest (loops 9-11). The base game's Cornifer is away on the challenge courses (Mines_30 sold the Crystal Peak map). The training voucher: no roar (Sheo's smock vanished, and no yell was found); the Knight faces the master holding the voucher out in the quick map's pose; the master's "Listen" is put away and control stays taken from Yes straight into the teaching. Loop style: a sound or colour region's trigger is switched off with its script (Unity still sent it trigger messages: Ruins1_17 and Mines_25 put the City's and the Peak's style back mid-descent). Infected foes are lifted as they grow (Hoppers stuck in the floor). Long card lines wrap (Brittle's trial card ran off screen). The control watch after a landing or report stops at a scene change and leaves the Knight be at a door or in a conversation (it handed control back going into Bretta's house). Lost figures and Cornifer never stand in water (Ruins1_27's fountain). A cracked Nailmaster's Glory no longer counts for the Blade's arts ("arts draw at once"). Sly sells three charms a visit at most, no mask shards or vessel fragments. Wanderers' charm finds (Quirrel's) get floating icons. The Collector's Map puts grub pins on Cornifer's map (not a level). Iselda's quill (ui_map_update) as she reads a letter. Talking to Divine is her exchange (no floating charm).

## 0.9.220

A watch on the Knight held still (after 0.9.219 froze as an offer's charm was picked up right of Dirtmouth's well, logging nothing): held 8 s (`StuckWatchSeconds`) outside transitions, deaths, the bench, the pause menu and the mod's cards, what holds them is logged (the Knight's state, the clock, and every machine near them or on a pickup or box), again at 16 s. A clock left at 0 unpaused for 3 s runs again; an offer's pickup in Dirtmouth stuck in one state through the hold has its box closed and the Knight let go (the offer stays). Offer picks log `Choice: the Yes/No prompt asked for …` and `Taking … from …` before `Chose …`. The voucher's Japanese text is set once per text, not every frame.

## 0.9.219

Build fix: the voucher's HUD helper is `SlideHud` (named `Hud`, it hid the `Hud` class in BladeFeats.cs: CS0119).

## 0.9.218

**Fungus1_15** (outside Sheo's hut) needs a dash to pass, Mothwing Cloak or Crystal Heart, on top of the randomizer's logic (`RandoDataLoader.StricterRooms`, added to every exit of the room). **A training voucher's Yes** now closes the Yes/No box and slides the HUD away, as a Nailmaster's own "Yes" does; the empty box and the HUD had stayed up through the teaching. The HUD slides back in when it's over. **A guardian's offer in an arena of platforms** (Flukemarm's) goes on the lowest stretch of level floor at least 6 wide, not beside the Knight on a narrow perch where the choices crowded together. **Cornifer in a room whose doors open over drops** (Waterways_07, loop 5) stands on the nearest wide floor anywhere in the room; he'd been left out of that descent.

## 0.9.217

**Cornifer's map has levels, and Cornifer is met on the way down.** Cornifer sits humming in one main-path room of every other descent, from the first (`CorniferEvery`, 2): never the guardian's room or the lost figure's, entered by a side door, stood like a lost figure (`Hub/CorniferVisit.cs`, preloaded from Fungus2_18). Talking to him puts a letter at the Knight's feet, Yes/No priced; each letter in a run costs more than the last (`LetterPrices`: 60, 120, 200, 300, 450, the last repeating). The base game's Cornifer spots no longer sell letters, and any base-game Cornifer in a descent's room is away. **Each letter Iselda reads raises the map a level** (`LS.MapTier`), and the map is kept for every descent after, not only the next: level 1, the rooms; 2, bench pins; 3, the lost figure's name on their room; 4, lifeblood cocoon pins; 5, one more secret way (a locked branch) in every descent after. The pins are the game map's own, from each room's object. Iselda still names the next guardian with each letter, and says what the letter added to the map. The Blessing page shows the map's level.

## 0.9.216

Cornifer's map marks the Knight with their own map icon, the one the Wayward Compass shows on the game's map (the first sprite named `Map_Knight_Pin_Compass_…`; all found are logged once). The plain diamond stays only if none is loaded.

## 0.9.215

Cornifer's map: the Knight takes it out with the standing quick map's own clip (`Map Open`; 0.9.214 picked the bench's `Sit Map Open`), and **walks with it held out**, as with the game's quick map: at walking speed, turning to face the way they walk, with `Map Walk` while moving and `Map Idle` while still; stepping off a ledge puts it away. Rooms are drawn from their own drawings only: the map's pins (benches, stags, dream trees, bosses), the arrows at an area's edge and pop-up boards held under a room's object are left out, and no longer stretch the room's size in the layout.

## 0.9.214

**Cornifer's map reads as one map.** Each room now goes with its entrance straight across from the exit it's reached by: touching if there's room, else further out along the same line (a straight line between the two gates), and only if that line is blocked is it put aside (a bent join). **Loop generation keeps the cleanest map**: it tries up to 10 layouts that work (`MapTries`; 1 for the old behaviour) and keeps the first whose joins all touch, or else the one with the fewest bent joins (a bent join counts 10, a straight gap or a door's line 1). The try chosen is saved with the loop (`LayoutTryByLoop`), so a replayed loop, or one laid out again after Cornifer's letter, comes out the same. Logged: `Generated loop N (… attempt k); Cornifer's map joins up cleanly (best of t: …)` or `scores S (…)`. **Gates are where they really are**: every room entered teaches the map where its gates lie (`GateSpots`, kept across runs); until a gate's been seen, its place is still worked out from its real neighbour. **Rooms drawn in several pieces** (some of the game's map rooms are) are drawn whole: every drawing under the room's object, not just the first, which left parts of rooms missing. **The Knight holds the map out**: Quick Map on the ground in a mapped descent stops the Knight and plays their own map clips (out, held, put away; logged once: `the Knight's map clips: …`); letting go, a hit, or leaving the room puts it away.

## 0.9.213

**Cornifer's letters matter** (`Hub/Letters.cs`, `Hub/CorniferMap.cs`). Iselda's reading now leads with the guardian waiting at the bottom of the next descent, with a line from Cornifer on how it fights (each guardian has one; a dream's is a vaguer word), so charms can be set for it at the bench before the drop. The lost figure's whereabouts follow, as before. **The letter carries Cornifer's map of that descent**: in it, holding Quick Map shows the loop's rooms in order, each the game's own map drawing of that room (its full drawing, at its real size), joined gate to gate. A gate's place on its room's picture comes from where it leads in the base game (the Randomizer's `VanillaTarget`, now read with the gates): a left gate sits on the left edge, as high as the stretch it shares with its real neighbour. A room that would land on one already drawn is moved along the way out, then aside, until clear, with a line from the gate; a door's room goes beside its room wherever there's space, with a line. Locked branches and side rooms are fainter; the well and the guardian are labelled; the Knight is marked by the map's compass icon, at their place in the room. A room not on the game's map is a plain box. Logged once a descent: `Cornifer's map: N rooms drawn; moved clear of others …; not on the game's map …`. The letter's shop text mentions the map.

## 0.9.212

**Sage cleanup.** Stormblade's Blessing text names both its parts and Storm Cloak's button: "Nail arts call lightning for 33 soul. Dream Nail + Down: a Storm Cloak turns back the next 3 blows, for 99 soul". The old shared discharge (each art a circle or cone of bolts, from 0.9.18) was no longer reached by any art and is gone, with its settings `SageArtCycloneRadius`, `SageArtCycloneDamage`, `SageArtGreatDamage` and `SageArtDashDamage`; `SageArtGreatRange`/`Angle` and `SageArtDashRange`/`Angle` stay (they find Great Slash's first foe and Dash Slash's target). Old test rows brought up to date.

## 0.9.211

**A spent Storm Cloak now starts its cooldown**: the cooldown was only started while charges were left, and once the third blow was turned back there were none, so a spent cloak could be put straight back on (seen: `0 left`, then `Storm Cloak on` again with no `off (spent)`). A wall crawler the cloak turns back is logged as held where it clings, not pushed (it never was). **Dashing into foes while cloaked is intentional**: Mothwing Cloak's dash and Crystal Heart both spend the cloak's charges on whatever they run into, which covers the lightning dash and lightning Crystal Heart ideas.

## 0.9.210

**Cyclone Slash is a magnet** (`Blessings/SageStormCloak.cs`): foes within 6 units and in sight (`SageMagnetRadius`) are pulled in toward the Knight over 0.35 s (`SageMagnetPullTime`; walkers along the ground, flyers straight in, stopping short of walls and 1.2 units off, `SageMagnetClose`), then one discharge strikes everything in reach, 15 each (`SageMagnetDamage`, Shaman Stone a third more). Guardians, foes of 300 health or more and wall crawlers are struck but not moved. It gathers a crowd for Great Slash's chain. **Storm Cloak**, Stormblade's defence: Dream Nail + Down with 99 soul (`SageCloakSoul`) drapes the Knight in lightning; the next 3 blows from a foe's body or attack (`SageCloakCharges`) don't land, and the foe is zapped, 15 (`SageCloakDamage`), and pushed back 3 units, held 0.6 s (`SageCloakPush`, `SageCloakStun`; big foes only zapped). Projectiles, spikes and acid still hurt. Unspent, it fades after 20 s (`SageCloakDuration`); once gone it's ready again in 45 s (`SageCloakCooldown`). HUD: the Shaman Stone icon, pale blue with the charges left while worn, dim with the countdown while it recovers, faded while soul is short. Stormblade's menu text is now "Harness the power of lightning".

## 0.9.209

Dev: "Replay the challenges' call" (options page) plays the call the next time the Knight is free in Dirtmouth, for every course whose abilities are in hand, earned favors or not. A save whose favors were granted from the dev menu never gets the call: a course with its favor earned counts as cleared.

## 0.9.208

Stormblade's bolts always land: a foe ignores hits for a moment after being hit, and Dash Slash's own cut lands just before its bolt, so most bolts were thrown away (Crystal Guardian 263 -> 263, a Sentry 38 -> 38); that moment is cleared before a bolt, and bolts go through shields (a Moss Knight's or a Sentry's block). A guardian or big foe is held 0.8 s (`SageDashStunLarge`, was 0.4 s and hardly seen). A lost figure moved to "a wider floor" is only put on floor inside the room, never the top of its outer walls: lost Salubra stood on Fungus2_11's left wall top, heard but not seen.

## 0.9.207

Stormblade's bolts find guardians: a guardian lives in its room's boss scene (`Fungus1_04_boss`), loaded on top of the room, and only the room's own scene was searched, so Hornet and False Knight were never in reach (Mawlek, in its room, was). Dash Slash's bolt is 30 (`SageDashBurstDamage`, was 45), and Shaman Stone adds half again to it, 45 (`SageDashShamanBoost`; the other arts keep a third). Static only counts turns on the ground, not a claw climb's wall-to-wall turns.

## 0.9.206

Stormblade's bolts aim at the nearest point of a foe's body, not its middle: up close, False Knight's middle was out of Dash Slash's narrow cone, so it found "nothing in reach". Static counts the Knight turning round at a run, never a nail hit's knock-back (walking into one foe and hitting it built static); its defaults are now 10 turns within 0.4 s (`SageStaticRubs`, `SageStaticWindow`). Dash Slash's log gives the foe's health before and after.

## 0.9.205

Dash Slash's stun lets go properly: a state machine switched off and on again starts over unless told not to, so a held Moss Knight went back to its leaves and Brooding Mawlek's body vanished and walked into a corner. Each machine is now told to carry on where it was. The foe's children are held too (Mawlek's arms kept attacking), a guardian is always only held 0.4 s, and what's held is logged (`Sage: holding …: machines …; N animation(s); body …`).

## 0.9.204

**Stormblade's arts reworked** (`Blessings/SageLightningArts.cs`): **Great Slash** is chain lightning, striking the nearest foe in front, then jumping to the nearest foe not yet struck within 5 units of the last (`SageChainHop`), up to 6 (`SageChainHits`), 20 each (`SageChainDamage`), no stun, 6 soul back a foe (`SageChainSoul`: a long chain can pay for itself); **Dash Slash** is one heavy bolt, 45 (`SageDashBurstDamage`), on the nearest foe in its narrow cone, held where it stands 1.2 s (`SageDashStun`; 0.4 s for a foe of 300 health or more, `SageDashStunBig`, `SageStunBigHp`: its machines paused, animation stopped, body still, let go before it dies); Cyclone Slash is unchanged for now. Shaman Stone adds a third to all of it. **Static**, a gimmick: six turns at a run within 0.6 s of each other (`SageStaticRubs`, `SageStaticWindow`) and the Knight crackles; the next foe the nail hits gets a bolt from above, 8 (`SageStaticDamage`); it fades after 10 s unused. **The Fluke Hermit** (Room_GG_Shortcut) is a wanderer: after talking, an offering lies at the Knight's feet, a charm a tier above the loop's for a quarter of the Geo carried then (`WandererFlukeShare`), with the game's Yes/No.

## 0.9.203

**The Sage's left favor is Quickened** (`Blessings/SageQuickCast.cs`), replacing Learned (1-notch spell and soul charms free): spells cast 30% faster (`SageCastSpeed`), the casting states' own waits in the Knight's "Spell Control" shortened and their clips sped up by the same share, Focus untouched, a dive's fall as fast as ever; logged once (`Sage: quick casting: …`). **The challenges' call** (`Hub/ChallengeCall.cs`): once every ability a course needs is in hand, the next time the Knight is free in Dirtmouth (landed home with the report closed, out of Sly's shop, up off the bench after loading, off the stag) they stop, turn toward that course's side (left: medium, right: hard) and look up at the sky, with a sound still to be chosen (`ChallengeCallSound`, empty: none); once a side a run (`ChallengesCalled`). **The well's shrine is placed at each loop's start too**: 0.9.202 placed it only on loading, when ItemChanger's settings aren't there yet, so it never appeared.

## 0.9.202

**The well's shrine** (`Rewards/WellShrine.cs`): the Hallownest Seal's spot in Crossroads_01, under the well, holds a charm shrine instead, one a run and never faded at a loop's end, so it can be opened in any descent. Its charms are drawn as it opens, from that loop's tiers (leaving it shut for a richer loop is a choice), never one owned, lying out unchosen, or in this loop's guardian's offer; the Excess takes two; it shines in the best rarity it would give now. The generator never uses the spot. Runs begun before get it on loading. The Blessing page now says what Copper Nail does ("Copper Nail: the nail swings 20% slower, its hits as hard").

## 0.9.201

Copper Nail's look at a skin's slash colours no longer mistakes the game's own skin for one: 0.9.200 looked at every clip named for a slash in the Knight's whole library, the Knight's own swinging body among them, whose blue-grey cloak read as 15% coloured. Now only the slash effects' own clips are looked at (those the four swings' `NailSlash` plays), a pixel counts only if bright and clearly coloured, and only those pictures are read back (the whole atlas took 0.8 s). The setting is renamed `CopperSkinColouredPart` (0.1), so a value changed for testing doesn't carry over.

## 0.9.200

The nail on the inventory's Inventory page takes the slashes' colour (`Blessings/InventoryNail.cs`): copper while Copper Nail is in force (whatever a skin does to the slashes), the Blade's pale gold as Untouched feats build and all gold at the Iai, otherwise the game's own. The nail is found under the page by name (logged once: `Inventory nail: candidates …; tinting …`); only its colour is set, its fading kept.

## 0.9.199

Copper Nail leaves a skin's coloured slashes as the skin draws them: laid over a light, colourful skin's slashes (light blue, pink and white), the copper tint recoloured them whole. The slashes' texture is looked at once (the parts their animations draw from): more than 10% clearly coloured pixels (`CopperSkinColouredPart`) and it's a skin's own colours, left untinted; the game's own white slashes, and a skin's white ones, still turn copper. "Copper Nail over skins" still makes every slash copper. Logged: `Copper Nail: the slashes in "…" (N picture(s)) are N% coloured: …`.

## 0.9.198

**Charm pickups shine in their rarity's colour** (`Rewards/RarityShine.cs`): Common green, Uncommon blue, Rare purple (`RarityShine`, `RarityCommonColor`, `RarityUncommonColor`, `RarityRareColor`), laid on the shiny's picture as ItemChanger's own gold "had before" tint is, and kept on while it's in the room. A closed charm shrine or guardian's offer shines in the highest rarity inside it; anything that isn't a charm stays white. **Copper Nail over skins** (`CopperNailOverSkins`, off by default; a switch on the mod's options page): a Custom Knight skin draws its slashes in its own colours, which the copper tint only mixes with; switched on, the slashes are drawn from a colourless copy of their texture, made once a texture, so the copper shows plainly. Copper Nail's look is now set after each frame's animations.

## 0.9.197

The Sage's tithe, **Copper Nail**, is built (`Run/CopperNail.cs`): the nail swings 20% slower (`CopperNailSlow`; cooldown and swing time lengthened, Quick Slash's too, and the swing animations slowed to match, as the Blade's parry speed does it), its damage untouched, and the slash effects are tinted copper (`CopperNailColor`; a slash already coloured by something else keeps its colour). It calls no lightning of its own: it's there to steer the Sage off the nail, and Stormblade's arts stay the only lightning. Its tablet turns up in the Sage's runs from loop 3, and Devout brings it. Stormblade's lightning now counts as a spell for Shaman Stone: +33% damage with it worn (`SageArtShamanBoost`). The Blade's Clash Ward is marked to be rethought (Next milestones).

## 0.9.196

Cleanup before a push. The Blade HUD's leftovers are gone (the two never-read fields behind the CS0414 warnings, the hidden damage label, and the blood glass hidden since 0.9.151); it's built only for the parry favor. Three settings nothing read any more are removed (`BladeIaiBand`, `HuntArriveDistance`, `FinaleWakeDelay`; old settings files with them still load). The landing-home log line no longer dumps every state machine each loop. README: the file table lists every file, the title shows the version, and the settings table and known limits match the code.

## 0.9.195

The finisher counts on the Mantis Lords: the killing blow on the last sister of the second phase still standing is the final blow (`FinalBodies` on a guardian; each check is logged). The Nailsmith's hammering outside his forge (Ruins1_04) is silenced: he's never home in a Borrowed Light run.

## 0.9.194

A guardian felled by the finisher no longer gets "...weeb." over the arena: it is stamped in red, as an officially certified (公認) verdict, beside the grade on the Japanese report (`BladeVerdictDelay`). Chain doors no longer fade the music out: their sound changes are switched off and logged. Fungus1_11's journal spot needs the right claw (Borrowed Light's stricter logic, `StricterPickups`).

## 0.9.193

Abandoning a loop (save and quit inside it) now puts everything back but the ability: Geo returns to exactly what you had at the well, its Geo rocks are whole again, and Cornifer's letters bought in it are taken back and on sale again. Chain doors also lead on when the Knight is standing at one, whatever the door says its destination is; the door wiring is logged.

## 0.9.192

**Doors lead on:** a door's own machine changes scene with the base game's destination, not its TransitionPoint's, so Crossroads_06's door1 headed for the Shaman's temple and the off-path guard put the Knight back in the room. Each chain door's base-game destination is kept as the room is wired, and a scene change to it is turned to where the loop leads (`Doors: … leads on in the loop`), whether or not the off-path guard is on. **Sealed exits stop all motion:** a dash into one carried on through the respawn (no second press) and from a ledge above could fly over the barrier; now the controller's ResetMotion, every dash and jump flag, the dash timers and the body's speed are cleared as the Knight hits it and again as they get up. **Japanese, once:** a guardian felled by the finisher marks its descent (`JapaneseReportLoop`): that descent's report is in Japanese (heading, rows, values, the gold lines, the prompt), and so is the training voucher's prompt after it; then everything is back to the game's language. The Japanese font is one the game has loaded if its name says so, else the computer's own (Yu Gothic, Meiryo, MS Gothic); the prompt's text, the game's own, has its font swapped where a Japanese one is found, and what was done is logged.

## 0.9.191

**Doors in the descents** (`LoopDoors`, new runs only: a run keeps the rules it began with, `DoorExits` in its save): as in the Randomizer's unmatched room rando, a door may lead to a door or a side exit, and a side exit into a door; interior rooms' doors ("Room_…": shops, houses, stations) are never entrances, and the hub's rooms stay out as before. **Hornet** is sent ahead from Deepnest_East_12 (Kingdom's Edge) too. **The Hunt's trial** taken mid-descent brings the Shade `HuntTrialDelay` (4 s) later, not at four minutes. **Loop report:** "Press any button" sits under the last gold line (three lines ran into it). **The finisher's impact frames:** the speed lines are very thin triangles whose points all meet on the guardian (one mesh, under its silhouette); the guardian is drawn in two halves, cut along the slash (its triangles clipped to either side of the line, so together they're the whole), sliding apart through the frames, the upper on the way the Knight went, the lower back (`BladeFinisherSplit`, 0.35 of its size; 0 = whole).

## 0.9.190

**Sly keeps his shop** with all three nail arts known: the game sent him down to his storeroom to wait as a Nailmaster, so a missed ability couldn't be bought; in a Borrowed Light run's `Room_shop`, `hasAllNailArts` reads false. **The finisher, louder:** the strike drawn `BladeFinisherStrikeScale` (1.6) bigger; each impact frame shakes the camera, has `BladeFinisherLines` (36) speed lines rushing in on the guardian behind the silhouettes and, over everything, the cut's line across the whole screen through the guardian, slightly tilted, in the background's colour (`BladeFinisherSlash`); the third frame is red with black silhouettes (`BladeFinisherRed`); through the hold the camera pushes in by `BladeFinisherPushIn` (12%) and snaps back as the cut lands. The HUD, the game's and the mod's own (the Untouched line, the Blade's nail), is gone through the whole freeze (overlays now also hide whenever the game's HUD camera is off, and while `Hud.HiddenUntil` runs). The verdict waits for any card the fight's end puts up (Untouched) to fade first.

## 0.9.189

**Infected Crossroads keep the descent's style:** a room's scene manager has settings of its own for once the Crossroads are infected (after Herrah's seal), which put the room's own music and look back; each one whose name holds "infect" now takes the donor's plain setting of the same name (`infectedMusicCue` from `musicCue`, and so on), and the first infected room logs what it holds named for the infection. **The finisher:** impact frames that read as frames, not a flash: `BladeFinisherFrameCount` (4) of `BladeFinisherFrameSeconds` (0.14 s), new names so the old saved 3 × 0.07 doesn't stick; one Knight on screen: the real Knight is hidden through the freeze (the strike draws them mid-cut over the guardian) and shows again as the cut lands, when the strike goes; and they land well past the guardian, `BladeFinisherPast` (3) farther than a usual Passing Cut, the farthest clear spot first (a wall in the way tries nearer, instead of leaving the Knight where they stood).

## 0.9.188

**Tithe tablets:** the Yes/No box shows one short line, so the prompt is now a few words under the tablet's name: "Double damage. Take it up?", "A Shade hunts. Take it up?" (each tithe's `Prompt`; the full text stays on the menu and the Blessing page; `Trial` is gone). **The finisher** now fires on guardians whose body lives in the room's boss scene (Flukemarm in `Waterways_12_boss`, Dung Defender's): the guardian check left those out for guardians with a flag, so Flukemarm's last Passing Cut in 0.9.187 was an ordinary one. Not for False Knight or Failed Champion, whose bodies fall at each phase. **Home by Dung Defender's floor:** the Knight came up into Dirtmouth and walked off on their own for seconds; the landing was never registered ("state airborne" on the street). For the first 10 s home, standing on solid ground but taken as airborne, entering or not taking input for 0.4 s, they're landed by hand (the controller's BackOnGround, the entry finished) and given control, with their state logged.

## 0.9.187

**The finisher** (`Blessings/BladeFinisher.cs`), the Blade's Easter egg: a guardian's last blow dealt by the Passing Cut (its last body, out of health, before it's counted beaten; `BladeFinisherAnyFoe` for testing on anything) stops the world: the game's clock goes to 0, so every actor, projectile and particle holds. The impact frames play first: `BladeFinisherFrames` (3) frames of `BladeFinisherFrameTime` (0.07 s), the screen white with every actor on it (the Knight, the guardian and its parts, any other foe in view, the cut's strike) a black silhouette, then black with them white, then white again, the HUD hidden for them (drawn with Unity's GUI/Text Shader, the picture's shape in one colour; Sprites/Default tinted black if it's missing). Then the frozen scene in colour and in silence (the world's sound paused, the music too; the cut's sound, lowered, rings through) for `BladeFinisherHold` (1.8 s); then the clock runs, the cut lands, and with the guardian down, the verdict fades in and out: `BladeFinisherWords` ("...weeb."). The usual white flash and hit-stop are left out for it; with Less Flashing Lights' nail art flashes off, so are the impact frames (the freeze stays). Never sets the game running under its pause menu.

## 0.9.186

**The floating and the flickering charge, found:** after an Eviscerate, the Knight's "Nail Arts" machine sat in "Stop Move" for good (0.9.185's log). The Eviscerate took the Knight's animation back as it ended, cutting the Great Slash's animation short, so the machine waited for an end that never came: the game's charge stayed full (its timer stuck at 4.1), every release of attack was another nail art, and the Knight hung in the air between them, with the charge flicking on and off. Now the Eviscerate only takes back control and animation if the art is already over; otherwise the machine finishes it. Backstop: the gravity guard also watches the "Nail Arts" machine, and a state held past `NailArtStuck` (2.5 s; 0.6 s just after an Eviscerate) is moved on by its own way out (FINISHED if it has one), with the machine's states logged once. The gravity guard no longer acts while a save loads (it fired once in the menu in 0.9.185).

## 0.9.185

**Gravity guard** (`Safety/GravityGuard.cs`, `GravityGuard`, `GravityGuardDelay` 0.35 s): in a Borrowed Light run, a Knight in the air with no gravity for that long while nothing the game holds them up for is under way (a dash, Crystal Heart, a wall, a spell, focus, a nail art, the Dream Nail held, a room change, control taken) gets gravity back, and each time the Knight's flags and every state machine's state are logged (first 4, then every 10th). Seen in 0.9.184: floating for seconds in Crossroads_01 before any trained art there. **Charge flicker:** with attack held and the charge full, the game turns the charged ring off and on again whenever the Knight briefly can't charge, with its flash and "charged" sound each time (thirty a second when something flips every frame; 0.9.184's log: `attacking` on every other frame, the game's charge timer stuck at 4.26). The ring flicking `BladeFlickerFlips` (8) times in half a second with attack held empties the game's charge (it builds again from nothing) and logs the same description.

## 0.9.184

**Eviscerate** faces the way the Knight does, like the Great Slash, instead of a circle of 21 all round (wider than the screen): foes up to `BladeEviscerateAhead` (13) ahead, `BladeEviscerateBehind` (1.5) behind, `BladeEviscerateHeight` (4.5) up or down, measured to the nearest part of the foe, on screen (`BladeEviscerateOnScreen`), and in sight, now judged more kindly: a clear line from the Knight's middle or head to the foe's middle, top or nearest part (one line, middle to middle, let small bumps hide a foe). Foes nearby that it leaves out are logged with why. `BladeEviscerateRange` is gone. **Loops are descents** on screen: "DESCENT 3 CLEARED", "Descent 4 of 12" as the area title, "Descents cleared", the tithe card, the letters' news and the run's record; the code and settings still say loop.

## 0.9.183

A training voucher is spent only after the game's own Yes/No box ("Spend a training voucher on …?"), answered through two states added to the Nailmaster's conversation machine; No keeps it, and talking again asks again (after training they have a short word instead). The teaching's closing message names the trained art: Clash Ward, Eviscerate, Passing Cut. The roar gets its yell back (the sounds of the states leading into it are found and one is played), and the message's end is watched so the Nailmaster goes on to the bow rather than standing in the roar until the 45 s limit (the states involved are logged once). The Blade HUD drops the damage number (nothing adds to it now); the nail and the speed bonus show only once there's a parry speed bonus.

## 0.9.182

A Nailmaster now teaches their art and takes a training voucher in the same visit (the voucher is offered once they've taught it and the Knight is free again). The teaching's closing message after a voucher reads for the trained art ("Perfected the …", hold past the first ring until a second forms, and what the release does), the lines matched by what they say, every line it asks for logged by key. The trained Dash Slash's backdrop goes up as the slash starts again when no foe is along the dash (`BladeIaiPathReach` 9, short of walls); with one, it still lands with the cut. The charm exchange machine appears as the Menderbug's room does (a frame, not half a second), and the shine over the diary's spot is cleared too (anything still showing near it is logged). Tiso moves on from Dirtmouth's well once a loop begins after he's come to town, rather than waiting there until listened to. The clash ward sounds as `hero_parry`. The overcharge's diagnostic trace is gone.

## 0.9.181

The trace found it: through each bounce the game's CanNailCharge says no while the button is held and the charge is full, and its own Update then turns the charge off and on every other frame (its ring re-shown, with its flash and sound, each time on), the timer frozen. The Knight's `bouncing` stays true even on the ground. Now, with the trace, the log names every field, call and PlayerData flag CanNailCharge reads (from its own code) and each one's value, so the one saying no can be found.

## 0.9.180

A diagnostic for the bounce: the first time a charge breaks with the button held in a session, the game's own charge is traced for 45 frames (the controller's Update before and after, any FixedUpdate that changes it, and what the overcharge saw: charging, its ring, its timer, whether it says it can charge, and the Knight's bouncing, attacking, recoiling, control and input), written to the log as one block. In 0.9.179's test the game's own charge dropped on and off every frame through each bounce with its ring off and its timer frozen, re-flashing each time, which the base game alone doesn't do.

## 0.9.179

The second charge is no longer broken by a bounce. A charge that breaks off while the attack button is still held (a mushroom's bounce, a recoil) used to count as a release: the second charge started over each time (its sounds again), and a release from the second ring could be recorded with no art behind it, which a nail art coming out just after could then have picked up as trained. Now it's held as it was for 0.3 s (`BladeOverchargeResume`) and carries on if the charge comes back, else it's dropped quietly; only letting go of the button is a release. Each break is logged with what the Knight was doing (bouncing, recoiling, the game's own ring and charge timer). Also: the clash ward sounds as `hero_parry` when no clip has "tink" in its name (none did in play).

## 0.9.178

Trained Cyclone Slash is the **clash ward**. Let go from the second charge, for as long as the Knight spins (and 0.15 s after, `BladeWardGrace`), blows are turned aside as a nail clash turns them in the game: the game's own tink spark (copied from a TinkEffect, as on spikes) and a tink sound, and no harm. Projectiles coming into the cyclone's reach (its own hit boxes, widened by `BladeWardPad` 0.3) are knocked away from the Knight (`BladeWardKnock`) or, if they don't move by physics, made harmless; any ordinary blow that still reaches the Knight (a body, a swing) is turned aside. Spikes, acid and the like still hurt. Each blow turned aside pays 4 soul (`BladeWardSoul`), for the first 3 in a spin (`BladeWardPaid`). Turned blows aren't hits, so hitless streaks hold. Logged: the reach, the spark and sound found, each clash, and a tally when the ward drops. Also: the delayed cut's defaults now match the playtest (`BladeIaiStrikeSize` 1, `BladeIaiStrikeLinger` 0.1).

## 0.9.177

The delayed cut's larger copy behind the foe is gone; only the strike on top remains. It's twice 0.9.176's size (`BladeIaiStrikeSize` 2), lifted by a fifth of its own height (`BladeIaiStrikeLift` 0.2) to sit over the foe, and no longer waits for the cut to land: it comes up with the flash, is held through it, and fades over 0.15 s once the flash is gone (`BladeIaiStrikeLinger`), so the Knight drawn in it isn't left over the frozen foe. `BladeIaiStrikeFade` and the `BladeIaiBackdrop*` settings are no longer used.

## 0.9.176

The delayed cut's strike is twice the size (`BladeIaiStrikeScale` 2), centred on the foe by its drawn middle (it sat low; `BladeIaiStrikeRaise` to nudge), and fades faster (`BladeIaiStrikeFade` 0.25, was 0.35). A larger copy of it (`BladeIaiBackdropScale` 1.5, alpha 0.6) goes up behind the Knight and the foe with the flash, held through it and fading 0.2 s after (`BladeIaiBackdropLinger`). With the Less Flashing Lights mod on and its "Remove CDash flashes" set, the delayed cut's white screen flash and the second charge's flash are left out, the option taken to mean all nail arts (read by reflection; no dependency).

## 0.9.175

As the delayed cut is made, the Knight is put just past the foe's far side, the way they were dashing (`BladeIaiThroughGap`, 0.3, beyond its body), so the cut reads as made in passing; never into a wall (the nearest clear spot on the far side within 1.5 more, else they stay; and not through terrain), with 0.3 s of grace on arriving. Logged each time. This lengthens a Dash Slash's reach past a foe, on purpose.

## 0.9.174

A foe right beside the Knight is struck the very frame the Dash Slash appears, before the art is seen and the watch for strikes begins, so those foes fell to the ordinary slash ("struck no foe"). Now a Dash Slash strike within 0.6 s of letting go of a second charge (trained Dash Slash) arms the delayed cut there and then.

## 0.9.173

The delayed cut's foe is now the first one the Dash Slash itself strikes (its own hits are watched; 0.9.172 guessed from the path at the cut's start and found none). That strike is held back, so nothing shows on the foe till the cut lands, and the cut then carries the Dash Slash's own damage too; other foes the slash hits take it as usual. The moment is that first strike: flash, hit-stop, sound, backdrop and strike on the foe together. A slash that strikes nothing: no cut, and the backdrop goes up as it ends.

## 0.9.172

**The delayed cut reworked:** it now falls on one foe: the first in the Dash Slash's path (overlapping its hitbox stretched on to where the dash will end), chosen the moment the cut starts. At that moment, together: the white flash and hit-stop, the nail art's own sound (`…dash_slash…`), the art's backdrop and the web-escape strike (`webbed_knight_break0006`) on that foe, sized to it (at least `BladeIaiStrikeWidth`, 4) and turned the Knight's way. Through the beat (`BladeIaiDelay`) the foe is held where it stood with its animation stopped; then the cut lands on it (nail × `BladeIaiDamage`), with a shake, and the strike fades. No foe in the path: no flash, no strike, no cut; just the Dash Slash and its backdrop.

## 0.9.171

**The delayed cut's picture:** the Beast's Den's webbed Knight (`Deepnest_Spider_Town` / `RestBench Spider/Webbed Knight`, where CustomKnight applies Webbed.png) is loaded with the mod; the cut is drawn with the widest frame of its animations (the escape's strike, its streak making it the widest), or `BladeIaiFrame` ("clip:frame") if set. Its clips are logged at start-up, and the frame chosen on the first cut. Mirrored, not upside down, for a leftward dash. If none is found it's looked for again each cut, not once.

## 0.9.169

The Tithes page's Back button sits bottom left, as on the blessing page. Brittle never cracks Wayward Compass (free and of no use, cracking it cost nothing). The voucher's pickup prompt shows the first map's own prompt picture (the game's if loaded, else the mod's copy `Resources/map_prompt.png`; the treasure map stays on the Blessing page) and speaks for the deity: "The Blade grants / Training Voucher / Its mark, for a descent without a blow. Bring it to a Nailmaster's dojo to train a nail art past its first charge." Spending a voucher plays the Nailmaster's own teaching, as when the art was first learned: after the voucher's words, their conversation machine is put in its "Roar" state (past the asking and Oro's price), so the roar, fade, the art's cinematic, the learned message and the bow play; the states it went through are logged; control is handed back after if need be; with no Roar state, the old card.

## 0.9.168

Crystal Heart into a sealed exit is stopped as if it hit a wall (its machine sent its own wall or cancel way out, else set to "Hit Wall" / "Regain Control", the push taken off), so the respawn holds instead of the dash carrying the Knight through and out of the room; its states are logged once. **Eviscerate:** reach 21 (`BladeEviscerateRange`), measured from where the Knight vanished, and every wave now streaks out from there through its foe (not foe to foe); guardians in their boss scene (the Mantis Lords live in `Fungus2_15_boss`) now count, where before they were left out as "no foe in reach"; a guardian takes up to `BladeEviscerateBossCuts` (3) cuts in a row before the next foe, other foes one each, round again until all 6 are spent, one every 0.2 s (Flukemarm with three Flukefeys: 3 on her, 1 on each). **Training vouchers:** a Flawless loop's voucher now shows the big pickup prompt once the report closes, with the voucher's picture and the pickup sound ("Training Voucher … Spend it with a Nailmaster in their dojo to train a nail art: hold its charge past the first ring"); the voucher's picture, there and on the Blessing page, is the game's unused treasure map (`inv_item__0007_treasure_map`, or the mod's copy, `Resources/voucher_map.png`). The control watch after the report leaves the Knight be while the prompt holds them.

## 0.9.165

**Fixes:** Hesitation's HUD is now just a red "+33% focus cost" by the soul vessel's lower corner, from the first focus up to +200% (a full vessel), nothing before (`HesitationHudLeft` 180, `HesitationHudTop` -226, `HesitationHudFont` 24; the Deep Focus icon and "soul a focus" are gone). Guardians' base-game drops (Dung Defender's 100 Geo where Defender's Crest falls) are emptied even if picked up before, and on every loop start as well as on loading; the first check of a session logs each drop spot's contents. Control on the way home: after the loop report hands control back, the dive's marks on the Knight are cleared too (the dive and spell flags, a stuck no-input state, the input handler), and for four seconds control is handed back again if anything takes it with the game unpaused (logged once with the Knight's state); a line 4 s after gives the state either way.

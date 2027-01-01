# D'thorga Water Tap changelog

Maintained from 4 November 2026. Draft entries record preparation, not Steam publication; nothing is published
yet. unless an entry says the owner tested it.

## [Unreleased]

## [0.6.2] - 2027-01-01 - Draft

No setting is new or changed.

### Fixed

- **A packed bottle tap no longer stops the animal that carries it**: in a pack animal's load, the tap went on looking for a map to count bottles on. That gave a red error and held the animal back while it travelled.

### Save compatibility

- Safe both ways. An animal already held back is well again from the next load.

## [0.6.1] - 2026-12-17 - Draft

No setting is new or changed.

### Fixed

- **The bottle tap can be turned**: press the rotate key while placing it.

### Save compatibility

- Safe both ways. Buildings already built face north, as they always did, and stay as they are; an older version draws a turned one facing north.

## [0.6.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.0, which holds the traders' stock lines.

### Added

- **Traders now sell the water bottle tap**, with the camp gear: outlander bulk goods caravans, outlander towns, bulk goods trade
  ships and imperial traders (the owner's cards of 14 Dec 2026; docs/development/trade-stock.md). It now has a tech level, Industrial.

### Save compatibility

- Safe both ways: traders' stock is drawn again at their next visit.

## [0.5.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.683.0. Agent-authored text in this version: the first-steps letter, for the owner's review.

### Added

- **A new colony's first-steps letter says what is worth knowing in the first days**: the water bottle tap for caravans.

### Save compatibility

- Safe both ways. Only a new colony gets the letter.

## [0.4.1] - 2026-12-10 - Draft

### Changed

- **The setup wizard no longer has a line about Dubs Bad Hygiene**: the tap on its plumbing is what this mod is for, kept in the README.

## [0.4.0] - 2026-12-10 - Draft

### Changed

- **Its card in the setup wizard** says, with Dubs Bad Hygiene loaded, what ours does with it. Its questions need D'thorga Framework 0.571.0.

## [0.3.2] - 2026-12-08 - Draft

### Changed

- **The README opens with the mod's picture** (the player docs refresh, 5 Dec 2026), the one the game's mod list shows.
  Nothing in play changes.
- The Workshop preview is a new picture, a colonist filling a bottle from a water tower at dusk, with the name added by script. No change in play.
- The mod's description and README now carry the spelling dthorga beside D'thorga, so a search without the apostrophe finds it. The description says it is community-created by House D'thorga.
- The README's dated checks note that RimWorld 1.6 was retired on 8 November 2026. No change in play.
- The README no longer repeats the player guide: the fill diagram, the inspect text table, water quality and conveyor belts are in the guide's Water tap chapter. No change in play.
- **The art and sound records no longer ship in the mod's folder** (the owner's choice of 23 Nov 2026, in the docs rewrite).
  The notes saying how each picture and sound was made moved to the repository's assets folder, so installing the mod no longer
  copies them into the game's Mods folder; the next install leaves the old copies in its backup. Nothing a player sees changes.
- **The exporters' records no longer ship in the mod's folder either** (the owner's word of 23 Nov 2026). The notes saying
  what each picture was cut from moved beside the art records, in the repository's assets folder; nothing a player sees
  changes.
- **The README is slimmer**: what the mod needs, its real gotchas, what it adds, its figures and links. The notes for modders and
  the checks done moved to the repository's modders' page for the tap. Nothing in play changes.

## [0.3.1] - 2026-12-05 - Draft

### Dependencies

- **The game's mod list opens D'thorga Framework's Steam page when the Framework is missing**, instead of GitHub, and Steam lists the
  Framework under Required items from this version's upload. Nothing changes in play.

## [0.3.0] - 2026-11-28 - Draft

A setup wizard page

### Added

- **A page in D'thorga Framework's setup wizard** (the owner's cards of 28 November 2026): an introduction to the tap. Nothing in play changes.

## [0.2.4] - 2026-11-09 - Draft

### Fixed

- Selecting a packed tap in its crate no longer throws an error.
- A tap saved with a target above the bottle's stack limit no longer burns water for nothing.

### Changed

- Dates in this mod's records that were written a day ahead now read 8 November 2026. Text only; nothing in game changes.

## [0.2.3] - 2026-11-08 - Draft

No change in play on 1.7.

### Compatibility and limits

- RimWorld 1.7 only: the 1.6 build, its load folder and 1.6 in the About file are gone (owner, 8 November 2026: 1.6 is a dying version). Players on 1.6 keep the last version that had it.

## [0.2.2] - 2026-11-07 - Draft

The owner chose to tidy this up on 7 November 2026. No change in play.

### Changed

- The tap draws its water through D'thorga Framework's shared reader of Dubs Bad Hygiene's plumbing, which the factory machines and the oxygen electrolyser already use, instead of a copy of its own. The water drawn, the towers it comes from and the bottles' quality are as before.

### Dependencies

- Needs D'thorga Framework, as every D'thorga mod with code does. Load it after the framework; RimSort does this from the About file.


### Compatibility and limits

- README: the supported game versions in the gotchas, what each tap saves, and a diagram of how a tap fills and refills.

### Changed

- The bottle tap has generated art, redrawn from the hand-drawn tap with the spout and handle still at the back. It passed the near-copy check; the record beside the texture says how it was made.
- The Workshop preview is a generated background, with the name added by script, in place of the placeholder.
- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

## [0.2.1] - 2026-11-04 - Draft

A native RimWorld 1.7 build, which now leads (owner, 4 November 2026); the 1.6 build stays as the minimum backwards support
until 1.6 is retired. No behaviour change.

### Changed

- The assembly is built twice, against the 1.7.4998 reference on .NET 10 and against the 1.6 reference as before;
  the game loads its own version's folder (1.7/Assemblies or 1.6/Assemblies). Until now 1.7 loaded the 1.6 build.

### Compatibility and limits

- The 1.7 build references Dubs Bad Hygiene's own 1.7 assembly, the 1.6 build its 1.6 one.

## [0.2.0] - 2026-11-04 - Draft

A colony limit, at the owner's request: other taps have flooded their colony with what they dispense.

### Added

- A colony limit for each map: every tap on the map stops filling once the map holds that many bottles. It starts at 50 and runs from 0 to 1000.
- Colony limit -10 and +10 commands on every tap, which say what they did. A click counts once however many taps are selected.
- The inspect text shows the map's count of bottles against the limit, and says when the limit is why a tap isn't filling.

### Balance

- The limit's starting value, range and step are authored values. It counts bottles in storage or on the floor, not in pockets, so a colony packing bottles doesn't stop its taps.

### Save compatibility

- Safe to add to a running colony: each map starts at 50, and a map already holding more simply waits until its stock falls.
- Each map saves its limit, so the first load after removing the mod logs two errors about the missing class. The game drops it and goes on. Read from the game's code, not yet seen in game.

### Compatibility and limits

- Bottles riding on conveyor belts aren't counted, because they sit inside the belt, and counting every belt on the map would cost more than it is worth. A long jammed belt can hold bottles above the limit, no more than the belts can carry.
- Only taps obey the limit. A colonist told to stockpile water at a basin still fills bottles.

## [0.1.0] - 2026-11-04 - Draft

First version, at the owner's request: a constant supply of bottled water for the colony, like Vanilla Chemfuel Expanded's chemfuel tap.
The building's description and in-game text are agent-written, held for the owner's review.

### Added

- A water bottle tap under Architect, Hygiene, after researching plumbing: 20 steel, one cell, no power. It joins your pipes like a basin and keeps
  up to 10 bottles of water ready, making one every 250 ticks from the water towers on its network.
- Fewer bottles and More bottles commands, which say what they did. At 0 the tap stops filling.
- Inspect text that names what the tap is doing or the one thing it waits for.
- Each bottle holds the quality of the water that filled it. The tap refuses contaminated water.
- With Vanilla Furniture Expanded - Factory, belts and machines can take from the tap.

### Changed

- Every water bottle now keeps its water quality when its stack is split, and bottles of different water no longer stack. Dubs Bad Hygiene had no rules
  for this, so a bottle split off an untreated stack came out treated. Labels show untreated and contaminated water.

### Balance

- Fill rate, cost and work are authored values. Each bottle costs 0.5 L, Dubs Bad Hygiene's own charge for packing one and the water in a bottle of its
  0.5 kg mass.
- Colonists drinking bottled untreated water can now get sick, as they already can from a basin. Before, a split stack hid this.

### Dependencies

- Needs Dubs Bad Hygiene, with its thirst option on. Without thirst the tap isn't loaded, because the bottle doesn't exist. Vanilla Furniture Expanded - Factory
  is optional. No Harmony patches.

### Save compatibility

- Safe to add to a running colony. Bottles already split read as treated.
- Safe to remove once your taps are deconstructed. A tap left standing vanishes with the mod and leaves a gap in the pipe. The bottle rule saves nothing.

### Compatibility and limits

- Not for Dubs Bad Hygiene Lite or the full mod's lite mode, which have no plumbing.
- Holds one stack, because the tap holds one stack on its one cell. Build more taps for more.
- A tap holding bottles of other water waits until they are taken before it fills again, for example after a water filter loses power.
- If pawns or belts carry bottles to other storage, the tap refills until that storage is full. Its storage priority starts at Important so that this happens only if you set it up.
- The texture and Workshop preview are code-drawn placeholders.

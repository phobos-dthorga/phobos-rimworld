# D'thorga Farming changelog

Maintained from 20 November 2026. Draft entries record preparation, not Steam publication; nothing is published yet.

## [Unreleased]

## [0.24.5] - 2027-01-01 - Draft

This mod's part in the second round of older pictures cut out again from the same paintings: 54 pictures in five mods, on the owner's yes of 1 Jan 2027 after seeing each before and after (scripts/art/recut.py). Nothing was painted again, and every picture keeps its size and place. No setting is added, removed or given a new default.

### Fixed

- **Eleven farm machines have clean edges**: the chaser bin, the combine, both cultivators, the seed drill and all six tractors. The pale line round them is gone.
- **The ground shows through the gaps** between their tines, bars and hitches, where white used to be.

## [0.24.4] - 2027-01-01 - Draft

Older pictures cut out again from the same paintings: four of this mod's pictures, of 157 in nine mods, on the owner's yes of 1 Jan 2027 after seeing each before and after (scripts/art/recut.py). Nothing was painted again. No setting is added, removed or given a new default.

### Fixed

- **The silo, the field bin and two upgrade pictures have clean edges.** The pale line round them is gone.

### Save compatibility

- Safe to update mid-game, and to go back. Every picture keeps its size and place.

## [0.24.3] - 2026-12-31 - Draft

More of the guide: this mod's part of slice wz-s6 and slice wz-s8 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. Its words are the agent's, for the owner to revise. No setting is added, removed or given a new default.

### Changed

- **Every research project of this mod opens the farming page of the D'thorga Guide**, and the page says what is different from vanilla.

### Save compatibility

- Safe to update or go back mid-game.

## [0.24.2] - 2026-12-31 - Draft

The settings looked at whole: this mod's part of slice wz-s2 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default.

### Fixed

- **The soil rules' Off says that mulch still helps** any growing zone.

### Save compatibility

- Safe to update or go back mid-game.

## [0.24.1] - 2026-12-31 - Draft

The setup wizard, looked at whole: this mod's part of slice wz-s1 (docs/development/screens-and-first-steps/wizard-guide-settings-audit.md), from the owner's cards of 31 Dec 2026. No setting is added, removed or given a new default.

### Fixed

- **The first step on paddocks says that you need a tractor first.**
- **The question on the Agricultural Frame's hay is a plain yes or no**, and says what each means.
- **The setup card tells of soil care**, which needs no machine.

### Save compatibility

- Safe to update or go back mid-game.

### Compatibility and limits

- Needs D'thorga Framework 0.1037.0 or newer.

## [0.24.0] - 2026-12-28 - Draft

Needs D'thorga Framework 0.958.0. Slice fh-s8 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026 that a mod's own code lives in that mod: three files of the Framework's
vehicle systems that only this mod's machines use moved here. No setting is added, removed or given a new default.

### Changed

- **The bulk store, the articulated tow and field conditions are this mod's own code now.** Nothing changes in play.

### For modders

- CompPhobosBulkStore, FieldConditions and the articulated tow's classes ship in this mod's code file, under the same names and namespaces. Five texts moved with them.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.958.0 at the same time: this mod's older build beside the new Framework would not find the three files.

## [0.23.2] - 2026-12-28 - Draft

Needs D'thorga Framework 0.957.0. This is slice fh-s5.4 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: two game-free rules only this mod uses moved here from the Framework's
core. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Framework 0.957.0.** The sums behind field work and harvesting are this mod's own now. Nothing changes in play.

### For modders

- FieldWorkRule and HarvestRule ship in this mod's code file, under the same names and namespace (Phobos.Framework.Rules). Their tests are in a project of this mod's own.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.957.0 at the same time: this mod's older build looks for the two rules in the Framework, where they no longer are.

## [0.23.1] - 2026-12-28 - Draft

Needs D'thorga Framework 0.949.0. Slice fh-s2.1 of docs/development/framework-homes.md, on the owner's direction of 28 Dec 2026: the bulk holds this mod's silos and grain tanks use moved from the Framework's
core into its vehicle part, and this mod is built again to find them there. No setting is added, removed or given a new default.

### Changed

- **Built for D'thorga Framework 0.949.0**, which keeps silos, grain tanks and pouring with its vehicle systems. Nothing changes in play.

### Save compatibility

- Safe to update mid-game. Update D'thorga Framework to 0.949.0 at the same time: with an older Framework this version's silos and grain tanks would not load.


## [0.23.0] - 2026-12-24 - Draft

Needs D'thorga Framework 0.900.0. The pulp vat wears (slice ms-s8.1 of docs/development/machine-systems.md); figures and words are agent-authored. No setting is
new: D'thorga Framework's "Parts of working machines wear" and "How fast they wear" govern it.

### Added

- **The pulp vat's roll wears as pulp is beaten.** After about 60 hours of work it grinds slower, and a builder fits new ribs for 10 steel. Its Machine tab shows
  how worn it is.

### Save compatibility

- Safe to update mid-game. A vat already standing begins with a new roll.


## [0.22.0] - 2026-12-20 - Draft

Needs D'thorga Framework 0.810.0. Slice fx-s1 of docs/development/more-effects.md, on the owner's go of 20 Dec 2026 ("What slices can be run in unison? If you can propose them as new sessions") and their cards fx-s1-scope ("All of it, FX1 to FX11") and fx-vent-look ("Honest, and always something"). Looks only; no setting is new, and D'thorga
Framework's Building effects governs them.

### Added

- **The wood chipper throws chips**: chips and sawdust fly from its chute side at each bite, and a light brown haze hangs over it while it
  runs.

## [0.21.0] - 2026-12-19 - Draft

No setting is new or changed; one is now asked in D'thorga Framework's setup wizard. The question's wording and how each play style
answers it are the agent's choices of 19 Dec 2026, for the owner to revise (docs/development/first-load-setup-wizard.md).

### Added

- **The setup wizard asks which crops give the Agricultural Frame its extra hay**, only while Dead Man's Switch - Legion is loaded: only
  crops that leave straw behind (Standard and Harsh), or every plant, as its author made it (Gentle).

### For modders

- The setting registers with the wizard as farming.frameHayFromStrawCrops, and leaves the setup coverage test's backlog.

## [0.20.0] - 2026-12-17 - Draft

No setting is new or changed. Needs D'thorga Framework 0.753.1. Batch 2 of the damage marks' Next list (docs/development/damage-marks.md);
where the scratches may fall is the agent's, measured from the pictures, for the owner to revise.

### Changed

- **Scratches stay on the grain silo and the field bin**: a damaged one's scratches now fall on its round roof, never on the bare ground in
  its corners, in every facing.

### Save compatibility

- Safe both ways. Nothing is saved: a silo already damaged shows the new placing at once.

## [0.19.1] - 2026-12-17 - Draft

No setting is new or changed. Needs D'thorga Framework 0.753.1.

### Fixed

- **The grain silo and the field bin can be turned**: press the rotate key while placing one.

### Save compatibility

- Safe both ways. Buildings already built face north, as they always did, and stay as they are; an older version draws a turned one facing north.

## [0.19.0] - 2026-12-17 - Draft

No setting is new or changed. Needs D'thorga Framework 0.749.0, whose damage marks these use. The owner's word of 17 Dec 2026, batch 1 of
the damage marks' Next list (docs/development/damage-marks.md). The pictures are made free from the bulk tanker's damage marks; where each
mark sits is the agent's, for the owner to revise.

### Added

- **Tractors, the combine, the chaser bin and the implements show their damage**: below 60% health a part is sooted, holed and torn where
  it sits, a tractor's bonnet or cab, the combine's cab, grain tank or engine deck, a hopper, an implement's frame, and the marks clear once
  it is repaired. The plough's marks keep to what both its sides share, so they show whichever side is down.
- **Cab glass cracks**: below 70% the glass of the T130, the T400 and the combine shows cracks over its own panes. The T60's roof covers
  its glass, so it shows none from above.

### Compatibility and limits

- A vehicle already in a save shows its marks at once, from its parts' health as they are.

## [0.18.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.688.0, which holds the traders' stock lines.

### Added

- **Traders now sell wood chips**: outlander bulk goods caravans, outlander towns and bulk goods trade ships carry them (the owner's cards of 14 Dec 2026; docs/development/trade-stock.md).

### Changed

- **Urea and quicklime are sold by the farm goods kind**: the same bulk goods traders, and now outlander towns too, carry them,
  instead of a line of their own each. Seed grain and the soil test kit are still sold by name, with their own counts.
- **Seed grain and wood chips now have a tech level**, Neolithic, so tribal towns may still sell them.

### Save compatibility

- Safe both ways: traders' stock is drawn again at their next visit.

## [0.17.0] - 2026-12-14 - Draft

No setting is new or changed. Needs D'thorga Framework 0.683.0. Agent-authored text in this version: the first-steps letter, for
the owner's review.

### Added

- **A new colony's first-steps letter says what is worth knowing in the first days**: the paddock that tractors and the combine
  work by themselves.

### Save compatibility

- Safe both ways. Only a new colony gets the letter.

### Changed

- **D'thorga Radio Framework is now D'thorga Signals and Society**: the README uses its new name.

## [0.16.2] - 2026-12-13 - Draft

Needs D'thorga Framework 0.629.0. No setting is new.

### Fixed

- **The pulp vat and the wood chipper turn** (the owner's answer "Make all fifteen turn", 13 Dec 2026): press the rotate key while placing
  one. The work spot, the vat's motor, the chipper's engine and feed rollers turn with it, and the feed rollers drop their chips from the
  chute wherever it now points.

### Save compatibility

- Safe both ways. Buildings already built face north, as they always did, and stay as they are; an older version draws a turned one facing north.

## [0.16.1] - 2026-12-13 - Draft

Needs D'thorga Framework 0.629.0. No setting is new.

### Fixed

- **A seed drill short of seed stops at the row's end after a load too.** A save made partway along a row the hopper ran short on
  forgot it, so the loaded drill drove one more row sowing nothing before it stopped. Found by a new check that every field a
  saving class holds is saved.
- **A seed drill keeps the crop of the row it is on over a load.** With the paddock's crop changed partway along a row and the
  game saved and loaded before the row ended, the drill skipped its check of the new crop (its research, season and the driver's
  skill) at the row's end.

### Save compatibility

- Safe both ways. A save from before loads as before; an older version ignores the new entries.

## [0.16.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.629.0. No setting is new.

### Added

- **The wood chipper's blades dull** (the first building on D'thorga Framework's shared machine model, the owner's card of 12 Dec 2026):
  they wear only while wood goes through, by hand or by the feed rollers. Dull, after about 30 hours of chipping, the work goes at three
  quarters, and blunt, after about 45, at half; the feed rollers pull fewer logs through too. A builder with Construction 3 sharpens them
  once they are dull, with no materials. The chipper's inspect text shows the blades' wear. Wear follows "Parts of working machines wear"
  and "How fast they wear".

## [0.15.1] - 2026-12-12 - Draft

Needs D'thorga Framework 0.619.0. No setting is new.

### Changed

- **The pulp vat has its own sound**. It has a quiet moment in it, so
  it plays whole and then again while the vat is worked, rather than as a loop.

## [0.15.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.619.0. No setting is new.

### Added

- **A pulp vat** (the colony gazette's paper, GZ23, the owner's cards of 12 Dec 2026), in the Architect's D'thorga tab, under Farming,
  with no research: an oval trough where a cranked roll grinds 10 units of wood chips into 9 of wood pulp at a Beat pulp bill. It
  needs no power, and makes half as much again as beating logs by hand, and faster.
- **A vat motor upgrade** (after Electricity): while it has power it turns the roll two and a half times as fast, drawing 750 W; when the
  power goes, the crank still works.
- **With Dubs Bad Hygiene the vat takes its water from the plumbing**, about 20 litres an hour while it is worked, and its bills wait
  with none; it has its own hidden pipes beneath it, so a pipe run passes through.

### Save compatibility

- Safe to add to a running colony. Removing the mod takes every pulp vat with it.

## [0.14.0] - 2026-12-12 - Draft

Needs D'thorga Framework 0.618.0. No setting is new.

### Added

- **A wood chipper** (the colony gazette's first slice, GZ22, and the owner's cards of 12 Dec 2026), in the Architect's D'thorga tab, under
  Farming, after Electricity: a 3 by 2 machine that turns 10 logs into 10 units of wood chips at a Chip wood bill, drawing 1.5 kW while
  it works. It is loud: sleepers near it wake, and those working right beside it get a small bad mood.
- **Wood chips burn wherever logs do.** Every fuel list that names logs, the game's and any other mod's, takes chips too, and one
  unit of chips burns as long as one log: chipping keeps all of the wood's weight. Chips rot outside twice as fast as logs.
- **Mulch**: a Mulch button on growing zones. Growers spread wood chips, a log's chips to a square, and top them up when half have
  rotted. With the soil rules off it is on every growing zone, and a full cover adds a fifth to a harvest; with field care it goes
  through the soil's own sums, keeping dry ground moist (up to a twentieth more harvest in dry country) and rotting into humus, while
  fresh chips hold back a little nitrogen and give it back as they rot. The Soil tab shows its share.
- **Two upgrades for the chipper**: a chipper engine (after Machining), which runs it on chemfuel away from the power lines, and feed
  rollers, which pull logs from a hopper beside it with nobody at it.

### Save compatibility

- Safe to add to a running colony. Removing the mod takes wood chips with it, in stockpiles and fires, and every chipper.

## [0.13.0] - 2026-12-10 - Draft

### Changed

- **Its setup page is now questions** in the setup wizard: how machines and hands share the fields, and whether a field's soil can
  be cared for; only if it can, which fields have a soil to care for. With The Dead Man's Switch Legion loaded, the wizard says its
  Agricultural Frame drops hay only for crops that leave straw. Its questions need D'thorga Framework 0.571.0.

## [0.12.1] - 2026-12-08 - Draft

### Fixed

- **The field bin no longer writes a config error at start**: the game asks whether an
  impassable building should be shot over; the bin stays good cover that a shot can clear, as before. Nothing in play changes.

### Changed

- **The README opens with the mod's picture** (the player docs refresh, 5 Dec 2026), the one the game's mod list shows.
  Nothing in play changes.
- **The art and sound records no longer ship in the mod's folder** (the owner's choice of 23 Nov 2026, in the docs rewrite).
  The notes saying how each picture and sound was made moved to the repository's assets folder, so installing the mod no longer
  copies them into the game's Mods folder; the next install leaves the old copies in its backup. Nothing a player sees changes.
- **The exporters' records no longer ship in the mod's folder either** (the owner's word of 23 Nov 2026). The notes saying
  what each picture was cut from moved beside the art records, in the repository's assets folder; nothing a player sees
  changes.
- **The README is slimmer**: the step-by-step use is left to the player guide, and the README gains a settings table. Putting
  another mod's crop in a class moved to the repository's modders' page for farming, which the Workshop draft now links.
  Nothing in play changes.

## [0.12.0] - 2026-12-07 - Draft

### Added

- **Fields can be written about by post**: with D'thorga Radio Framework, fields whose soil was read in the last 60 days can be sent
  to a town in a letter, and a town's growers' advice makes the fields in care give a little more for a season.

### Dependencies

- Needs D'thorga Framework 0.515.0.

## [0.11.1] - 2026-12-06 - Draft

The second hidden-buttons sweep (the owner's rule of 6 Dec 2026: "Never hide what is possible unless there's a strong reason for
doing otherwise"). No setting is new.

### Fixed

- **The game's Allow sowing button stays on a field machines alone work**, greyed out, saying that machines alone work the field
  and that Hands may help lets colonists sow it by hand. It vanished before.

## [0.11.0] - 2026-12-06 - Draft

The UI kit and a third code tidy, built over several commits; this entry grows as they land. No setting is new. The design is docs/development/ui-kit-2026-12-06.md.

### Changed

- **Seen-in-play notes go through the Framework's one helper** (6 Dec 2026): sixteen copies of the same code became one. Nothing in play changes.
- **The Soil tab is built on the Framework's UI kit** (6 Dec 2026): it looks and works as before.

## [0.10.1] - 2026-12-05 - Draft

### Dependencies

- **The game's mod list opens D'thorga Framework's Steam page when the Framework is missing**, instead of GitHub, and Steam lists the
  Framework under Required items from this version's upload. Nothing changes in play.

## [0.10.0] - 2026-12-04 - Draft

For the reports between your homes. Needs D'thorga Framework 0.442.0, and D'thorga Radio Framework 0.189.0 to carry them.

### Added

- **Another home's report tells of its fields**: a soil that was tested, and fields that wait for lime or fertiliser the home has none of.

## [0.9.1] - 2026-12-04 - Draft

For testing only; nothing in play changes.

### Changed

- **Field care writes seen-in-play notes**: a field tested, something spread on it, and a harvest its soil added to are each noted, using the Framework's Note features.
- **The guide says where lime and urea can be made in bulk**: D'thorga Chemistry's works.

## [0.9.0] - 2026-12-04 - Draft

Field care: a soil to test, lime and feed. Needs D'thorga Framework 0.434.0.

### Added

- **Every paddock has a soil of its own**: its acidity, its humus, and the nitrogen, phosphorus and potassium in it. It starts as the land is: sour where much rain falls, chalky where little does,
  sweeter over limestone. Care adds to a harvest, by up to three tenths with all of it; a field nobody cares for gives what the plain game does, and never less.
- **Three buttons on a field**: Feed the crop, Lime the soil and Test the soil. Growers fetch urea, potash or quicklime from your stockpiles and spread it, several people sharing a large field. A crop is fed
  once half of it is up, and lime goes only where a test found sour soil.
- **A Soil tab**: what each step adds to the crop you grow, with how to earn it; what the last test found, with its colours; which goods may be spread; and what growers are doing or waiting for.
- **The soil test kit**, made at a drug lab or machining table: about twenty tests.
- **Burning lime** from limestone blocks at a fuelled smithy or an electric smelter.
- **Bulk goods traders** sell urea, quicklime and now and then a kit.
- **Peas and chickpeas** take their nitrogen from the air and leave some for the next crop. Ploughing earns a share and burns off a little humus.
- **Biosolids from Dubs Bad Hygiene** feed the soil with nitrogen, phosphorus, potassium and carbon of their own, beside the faster growth Dubs gives them.
- **Two settings**, under Field care: Soil rules (Field care by default, or Off) and Every growing zone, not paddocks alone (off by default). The setup wizard offers both.

### For modders

- A crop class says what is in a kilogram of its harvest (nitrogen, phosphorus, potassium) and whether it is a legume.
- Anything can be spread on a field with one extension from D'thorga Framework; the modders' page for farming shows it.

### Save compatibility

Safe to add to a running colony: each field starts as its land is. Turned off, its soil is kept in the save.

## [0.8.1] - 2026-11-28 - Draft

A Workshop picture of its own

### Fixed

- **D'thorga Farming had no Workshop picture**, the only mod of the house without one: a combine harvester and a tractor in a
  golden wheat field at dusk, a farmer at the fence, titled "Farming, Machines that work your fields". Made on a local
  graphics card; it opens the guide's Farming chapter too. Nothing in play changes.

## [0.8.0] - 2026-11-28 - Draft

A setup wizard page

### Added

- **A page in D'thorga Framework's setup wizard** (the owner's cards of 28 November 2026): Easier, Standard and Harsher presets for hands on new paddocks, a driver failing a harvest and hands using seed. Nothing in play changes.

## [0.7.9] - 2026-11-23 - Draft

The chaser bin hitches up close

### Fixed

- **The chaser bin hitches up close** (the owner's report of 23 November 2026 of trailers standing off the vehicle towing them): it had the flatbed trailer's tow lengths, which put it 0.6 cells behind where its drawbar reaches. They are now measured from its own picture.

## [0.7.8] - 2026-11-23 - Draft

The ground shows through the cultivator's roller

### Fixed

- **The ground shows through the cultivator's roller** (the owner's card of 23 November 2026): white was left in the gaps between its rear roller's bars and beside one tine, where the ground should show. Cleared where the background AI on the picture's master is sure it is background; shiny parts as white (the plough's shares, the combine's cab roof, the tractors' highlights) stay, as the AI calls them part of the machine.

## [0.7.7] - 2026-11-23 - Draft

Farming's machines keep their own colours, with clean edges

### Changed

- **Farming's machines keep their own colours** (the owner's choice of 23 November 2026): painted another colour, the tractors, combine, chaser bin and implements kept lines of their drawn green, so none is offered paint any more. Each looks exactly as it did in its own colours, its fitted parts too.

### Fixed

- **No white rim round Farming's machines** (the owner's review of 23 November 2026): a pale grey rim showed outside the black outline of every machine, its fitted parts and the combine's fronts, left by exports made before the art tools' soft-rim fix. The rim now takes the outline's colour, so the edge stays soft but dark. Nothing moves.

### Save compatibility

- A Farming machine already painted another colour shows its own colours again; nothing else in the save changes.

## [0.7.6] - 2026-11-23 - Draft

The liquid tyre ballast's own icon.

### Changed

- **The liquid tyre ballast upgrade has its own icon**: a chunky tractor tyre with a blue water drop in its hub, on every Thane tractor's upgrade tab. It borrowed the dual wheels' icon until now.

## [0.7.5] - 2026-11-23 - Draft

The paddock button loses a pale rim.

### Fixed

- **The paddock button has clean edges**: it showed a thin pale line just outside its dark outline, most plainly on dark ground. Drawn again from the same picture without it (the owner spotted it, 23 November 2026). The drawing itself is unchanged.

## [0.7.4] - 2026-11-21 - Draft

The standard grain front's own picture.

### Changed

- **The standard grain front's upgrade icon is drawn to match the wide front**: the same header, about half as long, so the two read as one family and can be told apart. It was cut from the combine's own picture before.

## [0.7.3] - 2026-11-21 - Draft

The paddock button's own picture.

### Changed

- **The button that marks a growing zone for machines has its own picture**: a green field split by a tyre track, drawn locally with our new house style model. It borrowed the game's growing-zone picture before.

## [0.7.2] - 2026-11-21 - Draft

Farming's own Architect tab

### Changed

- **The farm machines and grain stores are in their own Farming tab, inside the Architect's D'thorga tab** (the owner's choice of 21 November 2026): the Thane tractors, the implements, the Reaper combine, the Garner chaser bin, the field bin and the grain silo, all together. They were in the Motor pool tab.

### Dependencies

- Needs D'thorga Framework 0.205.0, installed with it.

### Compatibility and limits

- A layout change only. Safe with a running save.

## [0.7.1] - 2026-11-21 - Draft

Fixes from a fault-read of batches one and two, before their first test

### Changed

- **Wheat, barley, oats, rye and sorghum are left to hands** (the owner's choice of 21 November 2026). With Vanilla Cooking Expanded they give flour straight from the plant, which no combine pours out and no drill sows from, so no front cuts them now. A drill still sows them from bought seed grain, as it sows any crop. Rice, buckwheat, chickpeas, peas, canola, corn and sunflowers are as before.

### Fixed

- **The seed drill sows its whole width.** Its working line was its own rear row, and the game plants nothing in a cell a vehicle stands on, so about one cell in four was sown. It now sows the line just behind it, and a cart following the drill is not in the way.
- **The plough and cultivator drive each row once.** A tilled cell is empty, and an empty cell had counted as work still to do, so every row was driven a second time and a paddock was marked ploughed at half coverage.
- **A save and load in the middle of a tractor's run no longer leaves it driving on and working nothing.** The implement now saves its paddock and its tallies.
- **A combine with another crop's grain left in its tank says so and does not start.** It had driven the whole paddock twice and cut nothing, with no reason given.
- **The straw chopper chops only straw.** A second product a person can eat was destroyed with it.
- **Colonists harvesting beside a machine-only paddock no longer take its plants.**
- **A hopper with too little seed for a cell keeps it, and the run stops at the row's end.** The last few units had been thrown away.
- **A combine leaving the map partway along a row pours what it has cut into its tank.**
- **A paddock carried on a gravship keeps its mark** on the map it lands on.
- **The drill sows a heated greenhouse in winter, as hands do**, and its driver's count of plants sown goes up.
- **With Combat Extended, a loadout no longer drops the seed a colonist carries to sow by hand** (the Hands use seed too setting).
- **The Sillion plough no longer throws an error at every start-up with Combat Extended.** Its body picture had nothing in it for Combat Extended to measure.
- **The T400's rear halves no longer draw two warnings at every start-up**, and each sits where the two pictures meet: it was drawn about a fifth of a cell too far forward.
- **The T60 F and the T130 RC grip soft ground as their descriptions say.** No figure had given it.
- **Smaller fixes**: the Machine-worked button's description knew of no seed drill; the wide grain front no longer claims more load on the engine; a crop with nothing to weigh still takes a little bought seed; sowing by hand with no seed in reach asks once, not for every cell.

### Balance

- Soft ground grip: 0.12 on the T60 F and 0.06 on the T130 RC, against the 0.25 dual rear wheels add. Authored, to tune in play.

### Dependencies

- Needs D'thorga Framework 0.202.0, installed with it. The tractors no longer pay the combine's threshing load, which is fixed there.

### Save compatibility

- Safe with a running save. A tractor's run saved by 0.7.0 in the middle of a paddock should be stopped and started again.

### Compatibility and limits

- **Found by reading, not in play**: the fixes in this version.
- Left as they were: two research lines drawn backwards on the research tab; the chaser bin, tractors and implements have no Combat Extended armour figures; a towed bin's auger takes no engine power.
- To look at in play: that a machine keeps to its row, and that nothing faint shows under the plough.

### Changed

- **Upgrade trees start at the top of the tab.** Each machine's upgrades sat four rows down under an empty band; they now start just under the tab's title, laid out like the trucks'. Only positions changed: no upgrade, link or cost, and fitted upgrades stay fitted.

## [0.7.0] - 2026-11-20 - Draft

Batch two: tractors, implements, upgrades and bought seed

### Added

- **The Thane tractors, small and medium, in two models each** (the owner's picks of 20 November 2026), under one button each in the motor pool: the T60 and the T60 F on wide tyres, the ballasted T130 and the lighter T130 RC. Each carries an implement on its three-point linkage and pulls on its drawbar, and drives a paddock row by row with the implement working. Unlocked by the new research **Tillage and sowing**, which needs Mechanised harvesting and Machining; a second, **Articulated tractors**, follows it for the large tractor to come.
- **The Thane T400, the large articulated tractor, in two models** under one button: the standard T400 with a larger fuel deck and the ballasted T400 B. It bends in the middle, its rear half following on the pivot and carrying the linkage and drawbar, and all its weight grips. Built from one blueprint: leave room behind the front half for the rear. Unlocked by Articulated tractors. Needs D'thorga Framework 0.195.0.
- **The implements, ready to carry and pull**: the **Sillion turnover plough** (three furrows, one cell wide, as drawn), which rolls over at each row's end so every furrow is thrown the same way, its picture showing the side that is down; the two **Tillman cultivators** under one button, the standard and the light one that pulls easier; and the **Coulter seed drill** with a 1.5-tonne seed hopper you pour seed into. Each has a hitch of its own, so a cart can follow it. Their order buttons show the implement itself. Needs D'thorga Framework 0.196.0.
- **Upgrades for every machine** (the owner's picks of 20 November 2026), each drawn on the machine once fitted: liquid tyre ballast and front weights (more weight on the wheels, more grip, a little more fuel), dual rear wheels (more grip on soft ground), a bigger fuel tank (the framework's auxiliary fuel tank, drawn as a saddle tank), wing extensions that widen the plough to two cells and the cultivators and drill to seven (pulling harder as they widen), and a hopper extension that holds half as much seed again. Needs D'thorga Framework's soft ground grip (in its Unreleased changes).
- **Bought seed**: seed grain, sold by bulk goods caravans and orbital bulk traders at about three times grain's value, which a seed drill sows any crop with.
- **The tractors' engines sound like real tractors** (the owner's picks of 20 November 2026): recordings of real farm tractors for the small and medium sizes, starting, idling, working and stopping, rising in pitch with the engine and blending into the working sound under load; the large tractor's built from the medium ones, lowered and layered; generated starts where no recording had one. Credits are in the README.
- **A new setting, Agricultural Frame: hay only from straw crops, on by default** (the owner's request; Mod settings, D'thorga Farming, General, under Other mods, shown only with The Dead Man's Switch - Legion). Its Agricultural Frame drops hay with every plant it harvests, cabbages and berries included. On, only crops that leave straw or forage behind give it: grains, peas, chickpeas, canola, corn, sunflowers and haygrass. Vegetables, fruit, root crops, cotton, flowers and herbs give none. The frame's own amounts are kept. Off, it is as its author made it. Takes effect at once. Each crop class now says whether it leaves straw, in its XML, so other mods' crops follow the class they are put in.

### Compatibility and limits

- **Not yet in this batch:** the tractors' door, brake and fuel sounds; the liquid ballast node shows the dual wheels' icon until its own is drawn; an implement does not yet look different while lifted. Every figure is an estimate, in the ranges of real tractors.
- **Grain and seed reach a drill two ways**: poured from a bin or cart, or taken in from stacks hauled next to it (D'thorga Framework's Load from the ground).
- Safe to add to a running colony. Removing it removes every tractor and implement with the mod.

### Dependencies

- Needs D'thorga Framework 0.200.0 with its changes since (soft ground grip, loading from the ground), installed with it.

### Fixed

- **The plough and cultivator now spare every sown crop, as their buttons say.** Before, they spared only the paddock's chosen crop: change a paddock from cabbage to wheat and plough it, and any cabbages still growing were destroyed with no harvest. Now any crop a colonist sowed is passed over, whatever its kind; weeds, stubble and wild plants are still cleared. Found in an audit.
- **Art records no longer hold a path from the developer's PC.** The export records beside some textures named the full folder they were made in; they now name the file within the project. Nothing a player sees changes.

## [0.6.0] - 2026-11-20 - Draft

Hands use seed too, a setting for more realism

### Added

- **A new setting, Hands use seed too, off by default** (the owner's choice, for players who want more realism; Mod settings, D'thorga Farming, General, under Seed). On, a colonist sowing by hand a crop whose harvest is its own seed (grains, peas, oilseeds, corn) first takes a handful of it from a stockpile into their inventory, about twenty cells' worth, and uses it up as they sow, at the same rate a seed drill uses: about three per cent of what each cell will yield, plus a tenth lost to cleaning. With none they can reach, they will not sow that crop, and the reason shows when you ask them to. Other crops are still sown free.
- **Each crop class now says whether its harvest is its own seed**, in its XML, so other mods' crops follow the class they are put in.

### Fixed

- **The seed drill no longer sows a crop from a harvest that is not seed**: as built, it would have sown cotton from cloth or haygrass from hay. Such crops now sow only from bought seed (not yet in the game). Nothing had used the drill yet.

### Compatibility and limits

- Root crops (potatoes) count as sowing free for now: seed potatoes are real, but take about a tenth of the crop, not the few per cent of grain, and are not modelled. This is a gameplay choice.
- What a colonist still owes below one unit of seed is not saved, so at most a unit's worth is forgotten at a load.
- Another mod that empties colonists' inventories (Combat Extended's loadouts can) may drop the handful; the colonist then fetches another.

## [0.5.0] - 2026-11-20 - Draft

An implement lowered by hand, and the owner's decisions for batch two

### Added

- **Lower and Lift buttons on an implement** (the owner's choice of 20 November 2026). Lowered, it works wherever the tractor drives it, not only on a paddock run, and pulls hard while it does: tillage clears weeds and wild plants and never a sown crop, and a drill sows only a paddock it could sow on a run. A paddock run lifts it, then lowers it on each row as before. The buttons use the framework's set-up and pack-up pictures until drawn ones are picked.

### Changed

- **An implement behind another one is driven by the tractor at the front**: whoever drives the tractor counts as the driver for skill and records.
- Choices made in this version: draught kept at Iowa State's medium soil with a cell taken as 1.5 metres; a wider implement by a wing-extension upgrade rather than a second model; bought seed at about three times grain's value, from bulk goods traders.

### Dependencies

- Needs D'thorga Framework 0.193.0 (lines of tows; implements lowered by hand).

### Compatibility and limits

- **Nothing to press yet**: the plough, cultivator and drill are not built (their pictures wait for the owner's go), so the buttons have nothing to sit on.
- No new settings. Safe to add to and remove from a save as before.

## [0.4.2] - 2026-11-20 - Draft

The owner's names for the machines

### Changed

- **The chaser bin is now the Garner chaser bin (Garner G1)**. The combine stays the Reaper; the tractors to come are Thanes, the plough a Sillion, the cultivator a Tillman and the seed drill a Coulter. A name only: nothing saved changes.

## [0.4.1] - 2026-11-20 - Draft

Drawn icons for the harvest order and five upgrades

### Changed

- **The Harvest button and five upgrades have drawn icons** (the owner's picks of 20 November 2026), in place of pictures cut from the machines themselves: the wide grain front, the corn header, the tank extension, the straw chopper and the fast auger.
- The standard grain front keeps its cut picture, and the paddock button the game's growing-zone picture, until their redraws are picked.

### Compatibility and limits

- Pictures only; no change in play. Safe with a running save.

## [0.4.0] - 2026-11-20 - Draft

Fixes from a fault-read: no harvested grain is lost; and the plough, cultivator and seed drill ready for their tractors

### Fixed

- **Grain a combine has cut is never lost.** Plants go as they are cut, and their grain waited until the row's end: a save and load partway along a row, the combine leaving the map, or a stopped run lost it or dropped it all on the ground even with room in the tank. It now goes into the tank first, keeps across a save, and only what does not fit is left beside the combine.
- **Straw that finds no room on the ground is kept for the next row's end**, not lost.
- Colonists looking for harvesting work find paddocks a little faster.

### Added

- **The plough, the cultivator and the seed drill are written**, waiting for their tractors and pictures (farming batch two): the plough and cultivator clear weeds, stubble and wild plants and never a sown crop or a tree; the drill sows the paddock's crop by the game's own sowing rules, with the crop's own grain or bought seed. Nothing of them is in the game yet.
- A paddock remembers when it was last ploughed or cultivated, for the soil rules to come.

### Compatibility and limits

- One thing to watch in play, from the fault-read: whether colonists still harvest a paddock machines alone work. The patch that keeps them off it changes a very short method the game might fold into its caller; if they do, say so.

### Save compatibility

- Safe. A combine's cut-but-not-poured grain and a paddock's tilling are new saved fields; older saves load without them.

## [0.3.3] - 2026-11-20 - Draft

The combine and the chaser bin no longer sell for more than they cost to build

### Balance

- **The combine's market value is 3,000, down from 4,200, and the chaser bin's 1,300, down from 1,500.** Their parts are close to the Talus tipper's and the flatbed's, so selling one had paid more than building it. Machines add cells, never yield: a harvest gives what hands would get from the same cells, and selling crops stays limited by traders, as in the plain game (the economy check, docs/development/farming-machines.md).

## [0.3.2] - 2026-11-20 - Draft

The chaser bin renamed

### Changed

- **The chaser bin is now the Auger chaser bin (Auger A1).** The name it was first given belongs to a real maker of combines, so it was changed before anything was installed or published; earlier entries here use the new name. A name only: nothing saved changes.

## [0.3.1] - 2026-11-20 - Draft

The grain fronts redrawn sharper

### Changed

- **The standard and wide grain fronts have new, sharper pictures**: their knife guards, reels and augers were soft at the size the first ones were made. The same fronts, the same widths; nothing else changes in play.

## [0.3.0] - 2026-11-20 - Draft

A corn header for the combine

### Added

- **The corn header, a third front for the combine**, for corn and sunflowers: snouts part the rows and chains pick the cobs. It cuts 6 cells wide and takes row crops only; fitting it takes off a grain front, as fronts fill the same place.

### Compatibility and limits

- Its picture was made again at high quality and twice the size after the first round came out blurry in the finer details.

## [0.2.0] - 2026-11-20 - Draft

A field bin and a grain silo to pour a harvest into

### Added

- **The field bin holds 25 tonnes of grain at the edge of a paddock.** A combine with a full tank drives to it and empties itself, as it does to a chaser bin; a chaser bin within reach pours into it with its Pour button. Press Pour on the bin to empty it into a cart or onto the ground. Grain keeps in it as long as in the open.
- **The grain silo holds 60 tonnes, and keeps grain four times as long while its fan has power.** Without power it keeps no longer than a field bin. Its inspect text says which. After the new grain storage research.
- Both are built from the motor pool tab of the Architect menu.

### Balance

- The field bin: 220 steel, 25 tonnes, pouring 60 kg a second. The silo: 420 steel, 2 components and an electric motor, 60 tonnes, 300 W, pouring 80 kg a second, grain at a quarter of its spoiling rate while powered. All authored, to tune in play.

### Compatibility and limits

- Destroyed or deconstructed, a bin or silo spills what it held onto the ground beside it, as many heaps as will go (40 at most), and names what was lost.

### Save compatibility

- Safe to add. Removing the mod: bins and silos vanish with the grain in them; empty them first.

## [0.1.0] - 2026-11-20 - Draft

The first build: machine-worked paddocks, a combine harvester that cuts them row by row, a chaser bin to carry its grain

### Added

- **Mark any growing zone as a paddock for machines.** A Machine-worked button on every growing zone; while machines alone work a paddock, colonists keep off it, sowing and harvesting both. A Hands may help button lets them work it too. There is no seed drill yet, so a paddock is sown by hand with Hands may help on.
- **The Reaper combine harvester harvests a paddock row by row by itself.** Give it a driver and press Harvest a paddock: it lays out the rows, drives each one, and cuts every ripe plant its front takes into its grain tank. Unripe plants are left standing. It cuts by the game's own harvest rules, with the driver's harvesting skill setting the yield and the chance of a failed cut, as by hand; other mods that act when a plant is harvested still see it. With nobody aboard, pressing it calls a driver.
- **Grain fronts take only the crops they could really cut.** A combine has no front until one is fitted: the standard grain front cuts 6 cells wide, the wide grain front 8 (after research). Both take cereals, pulses and oilseeds; corn, potatoes, hay and cotton need harvesters that come later. Rice, and the cereals, pulses and canola of Vanilla Cooking Expanded and Vanilla Plants Expanded, are placed in their classes; other mods' crops can be with one patch each.
- **A full combine empties itself.** When its tank is full it drives to the nearest chaser bin or bin with room, pours through its auger, and goes back to the rows. With nowhere to empty, it stops and says so.
- **Straw is left in the field.** A crop's second product, such as barley's straw with Vanilla Expanded's cereals, is dropped where each row ends, as a combine leaves it; the straw chopper upgrade chops it into the field instead.
- **The Auger chaser bin**, a towed grain cart that any vehicle with a hitch can pull. It takes a combine's grain and pours it out through its own auger.
- **Grain is held by weight, as one amount, not in stacks**, and it weighs on the engine that carries it. Pour it into another bin or onto the ground with the Pour button. It keeps as long as it would in the open, and goes off if left too long.
- **Research:** mechanised harvesting and wide grain fronts, on the D'thorga research tab.
- **Upgrades:** the two grain fronts, a tank extension (a third more grain) and a straw chopper for the combine; a fast auger for the chaser bin.

### Balance

- The combine: 16 tonnes, 250 kW, a 9-tonne grain tank, 200 chemfuel; threshing takes 40% of its engine while it works a row. The chaser bin: 12 tonnes of grain, pouring 120 kg a second. All authored, to tune in play.

### Dependencies

- Needs Vehicle Framework and D'thorga Framework 0.189.0 or later.

### Compatibility and limits

- The combine and the chaser bin use the game's own vehicle sounds until their own are made.
- Their upgrade icons are cut from the machines' own pictures until their own are drawn.

### Save compatibility

- Safe to add to a running colony. Removing it: paddocks become plain growing zones; combines and chaser bins and the grain in them vanish with the mod.

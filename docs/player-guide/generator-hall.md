# The generator hall

**A big diesel engine and alternator in a hall of its own, giving power enough for a whole colony while it has fuel.** Part of
D'thorga Framework. [Back to the guide](README.md).

![The generator hall and the large generator hall, to the same scale](images/generator-halls.png)

## Read this first (gotchas)

- **It needs Vehicle Framework.** Without that mod the halls, their research and their parts are not in your game.
- **It burns at its full rate while your batteries have room to fill.** Once they are full it burns by what your colony uses, never
  under three tenths of its full rate while it runs. Switch it off when you do not need it.
- **It heats the room it stands in.** In a small closed room the air gets hot, then its coolant runs hot and it gives less, then it stops.
  Give it a big room, a cooler or a vent.
- **Change its oil when its line says so.** Old oil wears the engine three times as fast and the main bearings eight times as fast.
- **Its big repairs are done inside it, by a team, and wait until you switch it off** unless you tick **Builders switch it off for
  repairs** on the hall. And **inside a running hall the noise is deafening**. Sleepers near a running hall
  sleep badly too: keep bedrooms away from it.
- **On a gravship a hard hit can trip it**, and the power goes out: [aboard a gravship](#aboard-a-gravship).
- **The main bearings knock before they fail.** Failed, the hall stops until a team fits new ones, so keep the steel and components
  for it in store.

## The two sizes

<!-- generated: table generator-halls -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: cells in the rows Research, Size, Power, Cost, Work to build, Construction skill, Fuel a day at full load, Fuel tank, Heat into its room. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Fact | **Generator hall** | **Large generator hall** |
| --- | --- | --- |
| Research | Generator halls | Large generator halls |
| Size | 6 x 4 | 9 x 6 |
| Power | 5,000 W | 12,000 W |
| Cost | 180 steel, 2 components | 350 steel, 4 components |
| Work to build | 12,000 | 24,000 |
| Construction skill | 6 | 8 |
| Fuel a day at full load | 20 | 42 |
| Fuel tank | 60 | 120 |
| Heat into its room | 20 | 40 |
<!-- end generated -->

The large hall is two engines and their alternators side by side, with a walkway between and a switchboard that shares the load.
Both turn to fit a room. Build them from the **D'thorga** tab of the Architect menu.

## Building one

1. **Research generator halls** (after electricity and machining) on the D'thorga research tab, and **large generator halls**
   (after it and microelectronics) for the bigger one.
2. **Make its parts at a machining table** (or the vehicle parts bench): an engine block, a crankshaft and an alternator for each
   engine. The radiator and governor are steel and components, brought with the rest.
3. **Place it on heavy ground** (a big floor or bare ground that takes heavy things) and wire it to your grid like any generator.
4. **Fill its tank.** Haulers keep it topped up with chemfuel by themselves; untick **Refuel automatically** to stop them.

![The hall's three parts as they lie in a stockpile](images/generator-hall-parts.png)

| Part | A hall takes | A large hall takes | With Vanilla Vehicles Expanded, instead |
| --- | --- | --- | --- |
| **Generator engine block** | 1 | 2 | 2 of its engine blocks for each |
| **Generator crankshaft** | 1 | 2 | (none) |
| **Generator alternator** | 1 | 2 | 4 of its car alternators for each |
| **Radiator** | 1 | 2 | 2 of its car radiators for each |
| **Governor** | 1 | 1 | (none) |

## Its fuel, by its energy

**It burns any fuel by the energy in it**, so a weaker fuel goes faster and a stronger one lasts longer.

| Fuel | Comes from | In its tank |
| --- | --- | --- |
| **Chemfuel** | The game | The yardstick: the fuel figures above are chemfuel |
| **Rocket kerosene** | D'thorga Chemistry | A flask fills about a quarter more of the tank than a unit of chemfuel |

**Its line says what it gives, how much of that is in use and what it burns**, for example "Giving 5,000 W of 5,000 W; 40% of it in
use; burning 9 fuel a day".

### Stores by the hatch

**Spares and fuel can wait inside for the next repair.** A stores rack of three stacks stands inside, beside the hatch.

| Way in | How it works |
| --- | --- |
| **Load through hatch** (the hall's button) | Choose goods from a list; haulers put them through. **Cancel loading** stops it |
| **Stores trunk** | A small shelf built against the hall. Set what it takes, as on any shelf: what is stored on it is passed inside |
| **Fuel feeder** | Built against the hall, it keeps every tank touching it topped up from the fuel stowed inside. A tank you do not let refuel by itself is left alone |

- **A full rack takes no more**: a message or the trunk's own line says so.
- **What lies on the rack stays there** when the last person leaves. Taking the hall down sets it on the ground.
- The trunk and the feeder need the generator hall's research.

## How it reads your power

**The hall reads your whole power line once a look**: what every generator on it gives, what everything draws and what the batteries
hold. From that it works out its share of the work:

- **Batteries with room to fill**: it is all in use, and it burns at its full rate until they are full.
- **Batteries full, or none**: it burns by what is drawn, never under three tenths of its full rate.
- **It always offers its full output**, as the game's generators do, so your power never dips between looks.

### Shedding before flat

**When the batteries on a line run low, our machines that can switch themselves off do so, in order, before the batteries go flat**
(today, Signals and Society's computer wall). Each says so on its line, the log says so, one message tells you, and the "Machine needs
seeing to" alert names it. **It comes back on by itself once the batteries charge again.** Tick **Keep on when batteries are low** on a
machine to keep it running however low they fall. Life support is never switched off. A line with no batteries switches nothing off.

So when a hall runs dry or stops, your batteries carry the colony, and the least needed of our machines go out first.

## Looking after it

Select the hall and open its **Machine** tab to read its engine and its cooling.

| Reading | What happens | What to do |
| --- | --- | --- |
| **Oil use** | Due for a change at 70%, overdue at 90%. Overdue oil wears everything far faster | **Change the oil**, at the hatch: one builder, 5 chemfuel |
| **Engine wear** | Worn from 60% (it gives 90%), badly worn from 85% (70%), seized at 97% (stops) | **Overhaul the engine**, inside: 40 steel, 3 industrial components |
| **Main bearing wear** | Knocking from 80%, failed at 97% (stops). About three months at full load on clean oil, under two weeks on overdue oil | **Replace the main bearings**, inside: 15 steel, 2 industrial components |
| **Coolant temperature** | Settles about 60 degrees above the room's air at full load; running hot from 100 degrees (it gives 80%), overheated from 115 (stops until it cools) | Cool the room |

The jobs are offered by themselves once a reading passes its mark; builders take them as construction work.

**A two-speed radiator fan keeps a hall cooler under load.** Select the hall and press **Upgrades**; the large hall's has two
([the catalogue](fittings-and-tunes.md#upgrades-for-the-yard-and-the-generator-halls)).

## Aboard a gravship

**Needs Odyssey.** On a ship's deck, a hard hit trips a running hall, and a running chemical works too: its safety switch cuts it off, as in a power cut.

- **Two things trip it**: one blow that takes a tenth of its full hit points, or, with **Hard Burn**, being rammed at 5 g or more where it stands. Your own
  ship's burns never do.
- **Send a builder to reset it**: a quarter of an hour at the machine, ahead of their other construction work. Left alone, it comes back after a day.
- **You are told**: a message, the alert **Machine needs seeing to**, an amber lamp on the machine and a line in its log.
- **Lights, air and guns can go out together in a fight.** Keep charged batteries on the net, and put the hall deep in the ship.
- **A ramming also damages tanks, the fuller the worse.** Below half its hit points [a tank leaks](chemistry.md#leaks-fire-and-bursting). Fight with
  them nearly empty, or keep them far from the bow.
- **On the ground nothing changes.** To leave this out: Options, Mod settings, D'thorga Framework, **Machines and power**, "Hard hits trip machines aboard a ship".

## Going inside for a repair

**An overhaul and new main bearings are done inside the hall, by a team.**

1. **A hauler brings the materials to the hall's hatch.**
2. **Switch the hall off**, or let the builders do it (below). Until then its line says a team is ready once it is switched off.
3. **Up to four builders go inside** and work together at the engine's flank, the alternator's end and the switch panel, sharing the
   job. One builder replacing the bearings takes about three hours; four take under one.
4. **When it is done they walk out by themselves** and the inside closes. Anything left in there is set down beside the hall.

The job keeps its progress when people come and go, and through a save and load.

**An overhead hoist makes new bearings two fifths less work.** Select the hall, press **Upgrades** and fit it: 60 steel and 2 components.

- **Right-click the hall** and choose **Go inside the generator hall** to send someone in.
- **Right-click the hatch inside** and choose **Leave, out beside the generator hall** to bring them out.
- **Inside a running hall the noise is deafening**: colonists there get the deafening-machine memory, less if they hear poorly.
  A switched-off hall is quiet inside.

![Inside the hall: the engine's flank, the alternator's end and the switch panel](images/generator-hall-inside.png)

### Who switches it off

**Each hall has a button, Builders switch it off for repairs.** Choose for each hall:

| The button | What happens |
| --- | --- |
| **Off** (as built) | The repair waits until you switch the hall off. You choose when to lose its power; it stays off after the team leaves, until you switch it on |
| **On** | The first builder inside switches it off at its switch panel, and the last one out switches it back on. A message says each. Its power goes off without you pressing anything, so keep batteries charged |

### How many work inside

| | **Generator hall** | **Large generator hall** |
| --- | --- | --- |
| Places to work inside | 4: two at the engine's flank, the alternator's end, the switch panel | 7: both engines' flanks and alternators, the switchboard in the walkway |
| At work at once | 4 | 4 |

## Saves and removal

- **Safe to add mid-game.** Its fuel, wear and readings save on the hall.
- **Removing D'thorga Framework with a hall built** leaves what any removed building leaves. Bring everyone out first.

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| A chemfuel generator burns the same whether you use its power or not | Once your batteries are full, a hall burns by what the colony uses, down to three tenths |
| One that breaks down wants a component | A hall wants oil on time, and its big repairs are done by a team inside it |
| A generator is quiet company | Sleepers near a running hall sleep badly |

<!-- guide covers: PhobosFramework_GeneratorHall, PhobosFramework_GeneratorHallLarge, PhobosFramework_GeneratorEngineBlock, PhobosFramework_GeneratorCrankshaft, PhobosFramework_GeneratorAlternator, PhobosResearch_GeneratorHall* -->
<!-- guide covers: PhobosFramework_StoresTrunk, PhobosWalkInRack at going-inside-for-a-repair -->
<!-- guide covers: PhobosFramework_FuelFeeder at its-fuel-by-its-energy -->
<!-- guide covers: PhobosFramework_HallEngineFlank, PhobosFramework_HallAlternatorEnd, PhobosFramework_HallSwitchPanel, PhobosWalkInWayOut at going-inside-for-a-repair -->

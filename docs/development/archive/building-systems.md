# Building systems: works with parts, heat and real reactions (3 Dec 2026)

**Status (4 Dec 2026):** built whole, as D'thorga Chemistry 0.1.0 on D'thorga Framework 0.438.0. Rows 1238 to 1250 and 1254 of [the test
list](../in-game-test-pass.md). What each version brought is in the two changelogs. Later machines wait for the owner's word.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- The setting "Chemical leaks", on (CH17): the owner's later answers are that leaks and fire need no setting (16 and 22 Dec 2026).

**The owner's words**, 3 Dec 2026: "While working with the chemistry side-of-things, I want buildings to act similarly to our vehicles and their sub-systems so we
can model reactions, etc. in fine detail and in visually striking detail at that. It might be best to create a separate, own, Chemistry mod for this, actually,
while the shared, upgradeable, building sim code and its reaction modelling that's similar to vehicle systems goes to Framework where appropriate for shared code."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in our code; **[S]**
a source named under Sources; **[run]** what the sums gave by themselves when run.

**Play with it:** [the fertiliser works mock-up](https://claude.ai/artifact/LC8YMWQZayEjvuiMjLo6FQ) (private to the owner). It runs a copy of these same rules, checked
figure for figure against ours. Its source is kept outside git, at `mockups/fertiliser-works` in the owner's folder for project data.

## Read this first

- **Nothing about a reaction is typed in.** Each substance carries its published figures; the heat a reaction gives and the point where it stops are worked out from
  them. A new reaction needs its formula and how fast it goes, and the rest follows.
- **No atom changes but in a step that says which, and no joule appears but what that step's masses give** (a nuclear step, Framework 0.1018.0). Otherwise none is ever lost,
  and what goes to the open air is counted. A test holds every plant to it.
- **A building is a small plant**: vessels that hold things, and parts that heat, cool, pump, burn or split. A part that wears does less, and the plant answers by
  itself. Nobody writes "a worn cooler costs 20%".
- **Two mods.** D'thorga Framework holds the sums, the parts, the wear, the window and the pipes. **D'thorga Chemistry** holds the substances, the reactions, the
  buildings and their pictures.
- **The vehicles keep their own systems.** The two share what is the same (stages, failures, histories, the schematic's sums), moved to the Framework's core as the
  buildings need each.
- **It runs once every 250 ticks for each building**, never every tick, and a building left cold and off costs nothing.

## What the sums already do

Built and tested, game-free, in `src/PhobosFramework/Rules` [code]: `Substance`, `Reaction`, `ReactionRule`, `ProcessVessel`, `ProcessPlant`.

| Piece | What it is |
| --- | --- |
| **Substance** | One state of one compound: formula, heat and entropy of forming, how its heat capacity changes. Water and steam are two, joined by a reaction called boiling |
| **Reaction** | What goes in and out, how fast at one heat, how that changes with heat. **It refuses to be unbalanced** |
| **Vessel** | Moles of each thing, one temperature, its walls; its pressure follows. Or a **store**: a tank at the weather's heat, part full |
| **Heater, wall, chiller** | Put heat in to a setting; carry it across a wall (or a cooler with a thermostat); take it out below the weather's heat, for power |
| **Mover, valve** | A pump or compressor with its own work; a valve, flue or relief that opens by itself |
| **Cell** | Electricity drives a reaction uphill |
| **Burner** | Fuel and outside air. It must be lit, goes out without fuel, and loses more up the flue the hotter it is |
| **Catalyst** | Speeds one reaction, is blocked by poisons, dies slowly, and fast when too hot |

**What they gave by themselves** [run], beside what is known:

| What | Ours | Known |
| --- | --- | --- |
| Carbon dioxide's pressure over hot limestone | Within 0.008 of a logarithm | US Bureau of Mines, 1982 [S] |
| Ammonia after one pass, 450 °C and 139 bar | 14.9% | About 15% [S] |
| Batch kiln's efficiency | 23% | About 20% [S] |
| Power for a kilogram of hydrogen | 52 kWh (set by us) | 51 kWh for the stack, 55 for the whole system [S] |
| Carbamate that turns to urea in the reactor | 54 to 59% | 64 to 68% in industry, with more pressure [S] |

## What the mock-up taught

These came out of the sums; none was written for [run].

- **The works has a bottleneck, and it moves.** The hydrogen cell sets the pace. A second stack alone gives 7.7 kg of ammonia a day for 6.1, because the iron bed is
  then the limit. With a colder separator and more iron beside it, 12.2 kg. **That is an upgrade tree that makes its own sense.**
- **Purging matters.** Nitrogen from the air brings argon. Shut the purge and after three weeks argon is half the loop's gas and the make is down by two thirds.
- **A small fault reaches far.** A worn charcoal sieve lets oxygen through, which blocks the iron two buildings away.
- **Weather matters.** At 40 °C outside the cold side cannot drain the ammonia so well, and the works makes a quarter less. Frost helps it, and cools the kiln.
- **A power cut is a story**: the iron bed goes cold in hours, the kiln burns on, and everything comes back when the power does.
- **Cold to full output takes about twelve hours**, so starting and stopping it is a choice with a cost.
- **The five as separate buildings, joined by pipes** (a test runs them for twelve days from the XML we ship): about 10 kg of urea a day on 5.3 kW, from stone, wood, water and air.
  It found two more traps, both cured. A reactor given one of its two feeds days before the other locked itself full of it, whichever came first. A kiln burned lime faster
  than its gate let it out, and filled.
- **More iron alone gives 8%, and with a colder separator over 30%.** The loop is held by where the reaction stops, until something takes the ammonia out sooner.
- **The mock-up found three faults of ours**, now cured and tested: two compressors on one vessel let the mixture drift at top pressure; a reactor could lock itself full of one
  gas; a cell with no cooler boiled on for ever.

## From vehicles to buildings

| Vehicles have | Buildings get | Shared? |
| --- | --- | --- |
| Systems with quantities and stages ("Overheating") | **Readings** with stages, read from the plant | The stage rule moves to the core |
| Flows between quantities | **The plant itself**: real flows of matter and heat | No: this is the new part |
| Parts with health that are hit and knocked out | **Parts** with health, by wear, damage and bad treatment | The hit and failure sums move to the core |
| Service jobs, spares, the diagnosis report | The same, at the building | The job's shape; the bills are ours already |
| Fittings, tunes, upgrade trees | `PhobosBuildingUpgradeDef`, which changes the plant's figures | Already in the core |
| Two-day histories and the graph window | The same | Already in the core |
| The live schematic | **The cutaway**, live (BS9) | The sums are in the core; the drawing moves |
| Events, the vehicle's own log | The building's log | The log's shape |

## The rows

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| BS1 | **The plant Def** | `PhobosPlantDef` [A, name]: vessels, devices, parts, readings, controls, ports. `PhobosSubstanceDef` and `PhobosReactionDef` beside it. **The gate refuses a reaction that does not balance**, a port to no vessel, a part that drives nothing | **Lets** any mod make a works in XML. **Noticed by** other authors | C# to read them; a check in the gate | None |
| BS2 | **The plant comp** | Runs a plant on a building: power, fuel, weather, the room it stands in. Its heat and its gas go **into that room** | **Changes** where a kiln stands: indoors it warms the room and fouls the air, by our own gas rules. **Noticed by** everybody in the room | C#, once every 250 ticks | Low |
| BS3 | **Parts** | Each part has health, what it needs to be mended, and what it drives. Worn below 60% it begins to do less; at 5% it stops [A] | **Lets** a plant limp on, and be kept going by skill. **Stops** nothing at once. **Changes** which spares are kept. **Noticed by** the chemist's rounds | XML on C# | Low to moderate: a leak waits for CH17 |
| BS4 | **What wears a part** | Hours at work, and how hard: heat for linings and iron, pressure for seals, starts for brickwork [A]. Being shot is the third way, and picks the part that was hit | **Changes** how hard it is run: the fast setting has a price in parts | C#, one sum a look | Low |
| BS5 | **Mending and service** | A part is mended or changed as a vehicle's is: a bill, a time, a skill; a worn one gives some of its metal back | **Lets** a handy colonist save a works. **Noticed by** the stockpile | The vehicles' job shape | None |
| BS6 | **Controls** | Buttons with round values: the fire out, banked or full; the bed's heat; the purge; **Slow and thorough, Balanced, Fast and wasteful** over them all | **Lets** the player choose between speed, yield and wear, and see each | XML | None |
| BS7 | **Upgrades change the plant** | More iron, a colder separator, thicker brick, flue heat recovery, a second stack. Each moves a real figure, so its worth depends on what is holding the works back | **Changes** what to buy next: find the bottleneck. **Noticed by** its picture, which must show it | Our building upgrades, and a new kind of effect | None |
| BS8 | **Readings, graphs and alarms** | Each reading with its stage and two days of history; an alert only for what needs somebody | **Lets** a fault be found by reading, not guessing | The Framework's own | None |
| BS9 | **The cutaway** | A painted picture of the machine cut open, with live layers over it: glow by real heat, liquids at their level, bubbles by how fast it reacts, pipes in their gas's colour, numbers on the parts | **Lets** a player see what is wrong before reading a figure | C# drawing on bought pictures; drawn only while the window is open | None |
| BS10 | **The porthole** | Opened by a button in the window [O]. Molecules of the real mixture, moving faster when hotter, flashing as they react: orange for heat given, blue for heat taken | **Lets** a player see *why*: argon crowding the bed, oxygen sitting on the iron. **Changes** nothing else, and should not | C#, only while open | None |
| BS11 | **On the map** | The building glows as hot as it is, smokes as it burns, steams as it dries, frosts as it chills; its fan turns only when it works; at night a running kiln lights its yard | **Lets** the works be read from across the map | Our effects and turning parts; small layers | Frame time, measured |
| BS12 | **Gas pipes** | As [chemistry's CH2](../machines-and-chemistry/chemistry.md#our-own-gas-pipes-ch2): one pipe, coloured by its gas. Each port is a small store in the plant; a run shares what its stores hold | As CH2 | C#, once every 250 ticks a run | As CH2 |
| BS13 | **Cold, warm and lit** | A plant keeps its heat and its contents. It must be started, takes hours to warm, and a fire must be lit by somebody | **Stops** switching a works off each night for nothing. **Changes** how a power cut is prepared for: a standby generator is worth its place | In the sums | Low |
| BS14 | **Our other machines, later** | Anything with heat, gas or parts can become a plant: Medical's oxygen maker, the autoclaves, glass furnaces, a boiler (sketched as HM17 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md)). **None is changed now**. Widened on 11 Dec 2026 by [one systems model for vehicles and buildings](../machines-and-chemistry/machine-systems.md), where these plants become one kind of system | Each on its own merits and the owner's word | XML, mostly | As each |

## One building, one plant

**Each building is its own plant, joined to the next by pipes** [A], not one great sum for the whole works. So:

- A building can be taken down, moved or shot without upsetting the sums of another.
- A works costs what its buildings cost, however they are laid out.
- Between two looks (250 ticks, about 6 game minutes) gas waits in each port's small store. A vessel never starves for being far away.

The plant's own steps are a game minute and a half, as the vehicles' are, so a building takes four or five steps at a look.

```mermaid
flowchart LR
  subgraph Cell building
    C[Lye tank] --> P1((hydrogen port))
  end
  subgraph Separator building
    S[Sieve beds] --> P2((nitrogen port))
  end
  P1 -->|red pipe| Q1((port))
  P2 -->|slate pipe| Q2((port))
  subgraph Converter building
    Q1 --> K[Compressor]
    Q2 --> K
    K --> B[Iron bed] --> D[Cold separator] --> B
    D --> P3((ammonia port))
  end
```

## The parts of slice 1

What a worn part does follows from what it drives. Wear is authored [A], to be tuned in play.

| Building | Parts | Upgrades to begin with |
| --- | --- | --- |
| **Lime kiln** | Fire grate, firebrick lining, gas blower, draw gate | [Firebrick coat; flue heater](#the-six-upgrades) |
| **Hydrogen cell** | Cell plates, lye cooler, water pump | [Second stack](#the-six-upgrades); later, nickel-iron plates |
| **Air separator** | Charcoal sieve, air compressor | Later, a second pair of beds |
| **Ammonia converter** | Make-up compressor, circulating pump, cooling coil, high-pressure seals, iron catalyst | [Refrigerator; longer iron bed; gas recovery pack](#the-six-upgrades) |
| **Urea works** | Feed pumps, melt heaters, let-down valve, vacuum pump | Later, a heat exchanger; a larger reactor |

**Air separator, not air still**: it parts air with charcoal pellets and turns of pressure. The [chemistry record](../machines-and-chemistry/chemistry.md) called it an air still; a still boils
air apart, at a size no colony needs [A].

### The six upgrades

**Built** (Framework 0.431.0) [code], not yet seen in the game. Each changes the plant's own figures, and the worth is what the sums then give [run]:

| Upgrade | What it changes | What it is worth |
| --- | --- | --- |
| **Firebrick coat** (kiln) | Half the heat through the walls [A] | A third less wood for a kilogram of lime, and half as much lime again in a day |
| **Flue heater** (kiln) | The smoke gives back 40% of its heat [A]; a plain steel one gives back 30 to 50% | Half the wood. **With the brick too, little over a third** |
| **Second stack** (hydrogen cell) | Twice the plates and twice the cooler | Twice the hydrogen, 2.2 kg a day, for 4.8 kW. One converter uses nearly all of it |
| **Refrigerator** (converter) | The cold side is held at -25 °C instead of the weather's heat | A third more ammonia **where there is hydrogen to spare**; its coil grows frost |
| **Longer iron bed** (converter) | Twice the iron | A seventh more, under the same condition. With one cell or two it only lowers the pressure |
| **Gas recovery pack** (converter) | Nine tenths of the purge's hydrogen goes back [A]; real membranes win back 85 to 95% | A fifth more ammonia with the purge wide and one cell; 4% with it at "a little" |

- **The recovery pack taught us something**: keeping the hydrogen alone made the works worse, by up to half, for nitrogen still went out with the argon and the loop drifted off three to one. So it
  also lets in 2.5% more nitrogen [A], as an operator would.
- **In what order to buy them** follows from the bottleneck: the kiln's two at any time; then the second stack; the cold and the iron after a third or a fourth stack's worth of hydrogen.
- **Where they stand**: on the map as layers over the machine's picture, and in the window as painted pieces, the refrigerator's fan turning, the longer bed fuller of iron. A test holds every
  upgrade to being seen in its machine's window.
- **A machine is not turned** [A]: its picture is painted from straight above and lit from one side, with the flanges where the ports are. Where a flange was painted off the middle of its cell, a short
  leg of pipe joins it to the pipe.
- **The kiln is of stone blocks** (200 and 80 steel), so it can be built before there are components. The other four take steel and components [A], as plain costs: the parts bills' roles belong to the
  vehicles.

## How it should look

- **Two pictures for each machine**: one on the map, in the game's manner, and one large painted cutaway for its window. Upgrades are layers over both, drawn so the
  mod's rule holds: what an upgrade adds is seen, and what is seen is there.
- **The live layers are ours to draw**, over the painting: glow, level, bubbles, flames, gauges. They need the painting's empty spaces to sit in known places, so each is
  asked for with its vessels empty and marked out afterwards, as the vehicles' paint regions are.
- **No stand-ins.** The buildings wait for their pictures, as the vehicles do.
- **Honest exaggerations**, said in the guide: iron at 450 °C does not glow to the eye and ours does a little; a few dozen molecules stand for all of them.

### The owner's choices

Answered by card on 3 Dec 2026. The agent's lean is first in each row.

| Question | Options | Answer |
| --- | --- | --- |
| The building's window | **Painted and live** · Drawn by code, as the mock-up was · A schematic, as the vehicles have | **Painted and live** (the lean) |
| The porthole onto the molecules | **Always shown** · Opened by a button in the window · None | **Opened by a button** |
| Trial pictures for the kiln, before any other machine | **Up to US$2**, stopping there, and asking again before the next machine · Up to US$5 · Not yet | **Up to US$2** (the lean). **US$1.17 was spent**: three tries each of the map picture and the cutaway |

| The kiln on the map | Try 3 (the lean) · **Try 1** · Try 2 · None of them | **Try 1** |
| The kiln's cutaway | **Painting 3** (the lean) · Painting 1 · Painting 2 · None of them | **Painting 3** |
| Pictures for the other four machines | **Up to US$5, all four** (the lean) · Less · Not yet | **Up to US$5, all four**. **About US$3.83 was spent** in three rounds, with perhaps US$0.18 more for a call that was cut off |

The four machines' pictures, answered by card on 4 Dec 2026. "None of them" was offered for each.

| Machine | On the map | Cut open |
| --- | --- | --- |
| Hydrogen cell | **Try 1** · try 2 (the lean) | **Painting 1** (the lean) · painting 2 |
| Air separator | **Try 2** (the lean) · tries 1 and 3 | **Painting 1** (the lean) · painting 2 |
| Ammonia converter | **Try 3** (the lean) · tries 1 and 2 | **Painting 2** · painting 1 (the lean) |
| Urea works | **Try 2** (the lean) · tries 1 and 3 | **Painting 2** (the lean) · paintings 1 and 3 |

**Goods, gas holder and upgrades**, answered by card on 4 Dec 2026:

| Question | Options | Answer |
| --- | --- | --- |
| Their pictures | **Up to US$5, all of them** (the lean) · Up to US$2, no upgrades yet · Not yet | **Up to US$5, all of them**. **US$1.53 was spent**, two tries of each of four sheets |
| The air separator's sieve | **Charcoal sieve** (the lean) · The mineral pellets as they were | **Charcoal sieve** |
| Which upgrades to build first | Kiln brick and flue heat · cell's second stack · converter's cold and iron · converter's purge recovery | **All four groups** |
| The upgrades on the map | **Try 2** (the lean) · Try 1 · None | **Try 2** |
| The upgrades cut open | **Try 1** (the lean) · Try 2 · None | **Try 1** |
| Quicklime and urea | Try 2 (the lean) · **Try 1** · None | **Try 1** |
| The gas holder | **Try 2** (the lean) · Try 1 · None | **Try 2**, on 3 by 3 squares, so that a pipe meets the middle of each side [A] |

Several small objects share one sheet, which costs less; `scripts/art/cut_sheet.py` cuts them apart.

**The kiln's pictures are cut** and wait with the mod: the map picture, its lime as a layer of its own that shows only when there is some, and the cutaway. The tools are
`scripts/art/lift_layer.py` and `scripts/art/painted_cutaway.py`, which prints where each space lies for the XML.

**The painted window works** [run]: the mock-up now draws the kiln live behind each painting. The picture is asked for with every space of the machine filled in flat
magenta; those spaces are cut clear, and the glow, stones, flames and levels are drawn **behind** it, so they can never spill over the brickwork. Nothing has to be marked
out by hand but where each space is. White closed in between the shaft and its pipes is cut clear too.

**The window is built** (Framework 0.424.0) [code], and has not been seen in the game:

- **The picture is a list of simple pieces**: a lump, a flame, a mark in a pipe, each with its place, size, turn and colour. Game-free rules make the list from the plant
  (`PlantScene`, `PortholeScene`), and the game only draws it. So `scripts/art/draw_plant_view.py` draws the very same picture with the game closed.
- **A plant's own `<view>` in XML** says which space shows which vessel and which pipe follows which device, in the painting's pixels. Fourteen kinds of layer are ready: space,
  lumps, liquid, fire, smoke, flow, wheel, grains, sieve, pellets, drips, frost, cracks, and a painted piece for an upgrade.
- **It opens by a button on the building** [A], in a window that can be moved and made larger: the machine with figures and parts' health set on it, its controls, the last
  two days of whichever reading is clicked, every reading with its stage, and every part.
- **The porthole is a window of its own** [A], so it can stay open beside the first. A solid is shown as a crystal with its molecules trembling in their places, a liquid
  jostles and a gas flies; speed goes as the square root of heat over mass. Up to 46 molecules stand for all there are, in their true shares, with the percentages under them.
- **The notes that a feature was seen in play** come with its test rows, at step 6.
- **It stands still while the game is paused**, and does not run faster at a faster game speed [A].

**What is authored in it, by eye:** a thing begins to glow at about 380 °C and is white at about 1,180 °C, which is cooler than the eye would have it; the lumps of one heap
differ by up to 85 °C either way in sight, though the sums know one heat for the whole heap; and an atom's size and the number of rings are for seeing, not for measuring.

**All five machines are drawn live** (Framework 0.428.0) [code]. What each shows of its own work:

| Machine | What moves |
| --- | --- |
| Hydrogen cell | The water's level, the lye round the plates with its bubbles, the cooler's fan, hydrogen to its pipe and oxygen out of the vent |
| Air separator | **The two towers take turns.** Oxygen's red creeps up one while nitrogen leaves its head; then it is let down, and the oxygen goes out of the vent. As the charcoal wears it turns dull, and the red creeps to the top: that is the oxygen that blocks the converter's iron |
| Ammonia converter | The iron's glow, the gas going round the loop, ammonia dripping off the cold coil, frost on the coil when a refrigerator takes it below freezing |
| Urea works | The melt in the reactor and the stripper, the unused gas going back, the pan drying, and white pellets heaping up in the bin |

- **Hydrogen is white and oxygen red**, as chemists' models have them, in the window and on hydrogen's pipe [A]. They were two nearly equal reds.
- **A tower's turn lasts nine seconds in sight** [A]; a true one lasts about a minute.
- **The sieve is charcoal** [O]: most real nitrogen works use it, for its finest pores let oxygen in faster than nitrogen, so the oxygen is what is held back. Most zeolites hold the nitrogen back instead;
  a modified 4A (RS-10) is the known exception. Changing it takes 30 wood and 10 chemfuel [A], for real ones have a little hydrocarbon cracked in their pores to narrow them.

## What it tells the player

**Built** (Framework 0.427.0, BS8) [code], and not yet seen in the game. Each machine keeps the last forty things that happened to it: a reading that came into a new stage, a part
that was mended. They are at the foot of its window, newest first, and are saved by name, so they read in whatever language the game is in.

**One alert**, "Machine needs seeing to", names each machine that will not come right by itself: a reading in its worst stage for over an hour [A] (no wood, oxygen on the iron), or a part
below 35% [A] that waits for the plant to be let go cold. What colonists do by themselves raises none, and a machine set to off is left out.

## What people do at one

**Built** (Framework 0.426.0) [code], and not yet seen in the game. All of it goes on by itself, and the player may stop or steer each piece in the window.

| Work | Who does it | How it goes |
| --- | --- | --- |
| **Bringing goods** | Haulers, and lifters | A store is filled once it is down to 60% [A]. The player can stop it, and choose what is brought: limestone to begin with, marble only when told |
| **Emptying a bin** | Haulers, and lifters | By ten at a time, or when it is full [A]. What else lies in the bin comes out with it, so wet urea takes its water along |
| **Lighting the fire** | Basic work | Whenever it is out, has fuel, and is not set to "out" |
| **Mending a part** (BS5) | Builders | By themselves below 50% [A] (the player may choose 25%, 75% or "when told"), or when asked; the part asked for first, then the most worn |

- **Mending takes the share that is worn**, rounded up, so mending often is never cheaper. **A catalyst or a charcoal sieve is changed whole**; the old iron gives three
  quarters of its metal back [A].
- **Some parts must cool first** [A]: the kiln's grate and firebrick, the hydrogen cell's plates, the converter's seals and iron, the urea works' valve. They wait for their
  vessel to fall below 60 °C (the cell below 45 °C) and hold up no other part meanwhile. So a kiln is let go cold now and then, and each cold start cracks its brick a little
  more: mend it in one go.
- **A blow to the building lands on one of its parts** (BS4's third way): twice the share of hit points it took [A]. A catalyst is safe in its vessel.
- **The same jobs fit upgrades and mend parts.** Both are one kind of work on a standing building (`IBuildingWork`), so the next such thing needs no new job.
- **The hydrogen cell has its own shallow well** [A], 60 kg of water a day at most, where it splits about ten, so it works on any ground. **With Dubs Bad Hygiene it is on the plumbing instead** [A]
  (0.438.0), as our oxygen electrolyser is; in Dubs' lite mode, which has no plumbing, it keeps a well.

### Who sees to a machine

**Built** (Framework 0.438.0, [chemistry's CH8](../machines-and-chemistry/chemistry.md)) [code], and not yet seen in the game. Every machine has one part that is no piece of metal: its **adjustment**. It drifts by a fifth of itself in a
day of full work, begins to matter below 70%, and is put right by somebody's head, with no materials.

- **It is Research work** [A], just before the bench, for anybody with Intellectual. 1,500 units of work, about 25 seconds at the usual speed, once every day and a half.
- **How well they set it** [A]: three quarters for a beginner, rising to all of it at level 10. Somebody who could not better it is not sent, and the right-click menu says so.
- **What neglect costs follows from the sums** [run]: each machine's adjustment moves one real figure.

| Machine | What drifts | Left for a week |
| --- | --- | --- |
| Lime kiln | The air let into the fire, 10% more | 1.21 times the wood, or 0.83 of the lime |
| Hydrogen cell | Power for each litre, 15% more | 0.87 of the hydrogen |
| Air separator | Power for each litre, 25% more | A quarter more power |
| Ammonia converter | How fast the gas goes round, 25% less | 0.87 of the ammonia |
| Urea works | How fast the gas is fed, 15% less | 0.87 of what it could |

**The whole works left alone makes 8.5 kg of urea a day for 9.8.** Larger figures were tried and set aside: a kiln given 40% more air burned 2.4 times the wood, and the urea works' own feeds have cliffs that
stop it. Switched off in the window, nobody comes but by hand; the machine says so once nobody has for days.

**What a kiln eats in a day, kept so** [run, in the tests]: about 20 logs and a chunk and a quarter of limestone, for about 15 kg of quicklime. **A log stands for 1.5 kg of dry
wood** [A], more than the game's own weight for it; by the game's weight it would be 75 logs.

## Cost to run

| Work | How often | Cost |
| --- | --- | --- |
| The busiest building of the old sums (a loop of five vessels and ten devices) | Once every 250 ticks | 158 µs, **measured outside the game** on the owner's PC; the game's own runtime will differ |
| A building cold and off | Once every 250 ticks | One comparison |
| A pipe run | Once every 250 ticks | A few sums for each port |
| The cutaway and porthole | Each frame **while that window is open** | To be measured in game |
| Glow, smoke and turning parts on the map | Only on screen | Our existing effects, under their own limits |

**Saved:** each vessel's moles by substance, its heat, each part's health, the settings and two days of readings: some hundreds of numbers a building. A substance is
saved by its Def's name, so **a shipped name never changes**. **Removing the mod** takes its buildings and what is in them.

## Settings

**The owner's words**, 4 Dec 2026: "When it comes to the wearing of parts, it might be good to put that behind a gated setting for the players who might not appreciate such. By default, parts should
wear though".

Both are in D'thorga Framework, on the General page under **Machines with working parts**, shown only while some mod has such a machine. The first is in the setup wizard too.

| Setting | Default | What it does |
| --- | --- | --- |
| **Parts of working machines wear** [O] | On | Off: no part wears, no catalyst ages, no adjustment drifts, and a blow spares the parts. What is worn already stays so until it is mended once [A] |
| **How fast they wear** [A] | Normal | Slow is half as fast, fast is twice. Shown while the first is on |
| **Chemical leaks** | On, from the slice that brings leaks (CH17) | As the chemistry record says |

## What a next game would need

The sums know no game: a list of substances and reactions, a plant's vessels and devices, the weather, and somebody to call `Advance` every few minutes. A next game
brings its own buildings, pictures and people. The Defs, the comp and the window are RimWorld's.

## What a machine shows on the map

BS11, built in Framework 0.433.0 and not yet seen in the game. All of it is worked out from the plant's own sums at the moment it is drawn; how it looks is authored [A].

| Machine | What is seen |
| --- | --- |
| **Lime kiln** | Its mouth glows with the shaft's heat, its flue and the gap under its fire door with the fire's. Smoke while the fire burns: dark while the fire box is cold, pale once it is hot. Firelight 6 squares round it from about 520 °C. Lime in its tray, as high as the bin is full |
| **Hydrogen cell** | The fan behind its grille turns as hard as the plates work |
| **Air separator** | A small puff from the valves between its towers, now and then |
| **Ammonia converter** | Frost on its cold side below freezing, which wants the refrigerator or a hard winter; the refrigerator's own fan |
| **Urea works** | Steam from its vacuum pump while it dries; white pellets in its bin, as high as it is full |
| **Gas holder** | Its gauge, in the colour of its gas |

- **Firelight does not wait for electricity**: the game's own light goes out with a building's power or its switch, so the kiln has one of ours that goes by its heat.
- **What it costs**: a few flat pictures a machine, drawn only while it is on screen, and smoke through the same emitter as the vehicles'. Frame time is to be measured in the game.
- **A heap keeps its rough top**: the upper part of its picture is set down on the floor of the bin, so it rises rather than being cut off.

## What a machine sounds like

Built in Framework 0.435.0 and not yet heard in the game. The fifteen recordings are the owner's picks of 4 Dec 2026 (S172 to S186 in the [sound catalogue](../art-and-sound/sound-catalogue.md#the-fertiliser-works-dthorga-chemistry)).
When each is heard is the agent's choice [A].

| Machine | While it works | Moments |
| --- | --- | --- |
| **Lime kiln** | Its fire, with or without electricity | Limestone going in, lime coming out, the fire being lit, and its relief valve opening when nothing takes the gas |
| **Hydrogen cell** | Its plates bubbling | Cutting out |
| **Air separator** | Its compressor | Its towers changing over, every hour and a half of full work; cutting out |
| **Ammonia converter** | Its circulator; **a hiss once its seals are worn below 60%**, louder the more they are worn | Cutting out |
| **Urea works** | Its pumps | Pellets falling into the bin, about every two hours; cutting out |
| **Gas holder** | Nothing | Its bell, each time it has come to hold 8% more or less; the rush of gas when it is let out |
| **Gas valve** | Nothing | Its lever, with the game's own click |

- **Nothing is told by sound alone**: what is wrong is also in the building's text, its window and the alert, so a player who cannot hear it misses nothing.
- **They are quiet**: each is set against one of the game's own sounds, obeys our one volume setting, and is softer the less hard its machine works.
- **Cutting out** is heard when the electricity fails while a machine works, or a reading comes to its worst stage; once an hour at most, so a failing grid does not rattle. Switched off by hand, a machine
  only falls silent.
- **What needs electricity falls silent the moment it goes**; all else is worked out once every 250 ticks, with the rest of the machine.
- **Goods with no sound of their own** go in and out as they sound set down anywhere: logs, urea.
- **It is a list in the plant's XML** (`<sounds>`): six kinds, each by its devices or vessel. The rule is game-free (`PlantSoundRun`); a next game needs only to play what it names.

## An order of work

| Step | What | State |
| --- | --- | --- |
| **1. The sums** | Substances, reactions, vessels, devices, with their tests | **Built** (Framework 0.421.0) |
| **2. The Defs and the comp** | BS1, BS2, BS13; the tests read the shipped XML; Chemistry's 14 substances, 8 reactions and 5 plants, with their sources | **Built** (0.423.0) |
| **3. Parts and readings** | BS3, BS4, BS6 and BS7 are in the sums, and each reading keeps its stage and two days. Mending, goods and lighting are [built](#what-people-do-at-one) (0.426.0). The log and the alert are [built](#what-it-tells-the-player) (0.427.0) | **Built** |
| **4. The window** | BS9, BS10 | **Built** (0.424.0), and live for all five machines (0.428.0) |
| **5. Pipes** | BS12 ([as CH2](../machines-and-chemistry/chemistry.md#our-own-gas-pipes-ch2)) | **Built** (0.425.0): the pipe, the pipe under the floor, four gases and the five plants' ports; the [gas holder and the valve](../machines-and-chemistry/chemistry.md#the-gas-holder-and-the-valve) (0.432.0) |
| **6. The five buildings** | Their pictures, upgrades, costs and research are **written** (with 0.431.0), and they are [alive on the map](#what-a-machine-shows-on-the-map) (0.433.0). The [care steps in Farming](../farming/farming-soil.md#field-care-as-built-sl3-4-dec-2026) are built (Farming 0.9.0). They have [sounds](#what-a-machine-sounds-like) (0.435.0), somebody to [see to them](#who-sees-to-a-machine), the wear setting, Dubs' water, their guide and their test rows (0.438.0) | **Built** |

**Room heat** [A]: what a plant loses warms its room as the game's own electric smelter does (700 W, 9 a second), not as its little heater does, which is nearly ten times as
strong for its power. **Gas let out into a room** waits for the leaks (CH17): it needs gases of our own with harm of their own.

**Where it is:** [`mods/PhobosChemistry`](../../../mods/PhobosChemistry/README.md), since 4 Dec 2026. It has no code of its own. The owner prefers a whole to a part for a first test, so nothing was
installed before [A].

## Where the figures come from

**For substances** (heat and entropy of forming, heat capacities):

- **J. D. Cox, D. D. Wagman and V. A. Medvedev**, [CODATA Key Values for Thermodynamics](https://www.codata.info/resources/databases/key1.html), 1989: nitrogen, hydrogen,
  oxygen, argon, ammonia, carbon dioxide, water, steam, quicklime.
- **M. W. Chase, Jr.**, NIST-JANAF Thermochemical Tables, 4th edition, 1998, by the [NIST Chemistry WebBook](https://webbook.nist.gov/chemistry/): how heat capacities change.
  The WebBook also gives urea (Kabo and others, 1990; Andersson and others, 1993) and ammonia's vapour (Zander and Thomas, 1979; Stull, 1947).
- **H. C. Ko, N. Ahmad and Y. A. Chang**, US Bureau of Mines, [Report of Investigations 8647](https://stacks.cdc.gov/view/cdc/201784), 1982: calcite, and the pressure over it.

**For speeds and ceilings**:

- **Nadiri and others**, ChemCatChem, 2024, e202400890: ammonia over magnetite-based iron (159.4 kJ/mol, order 0.654, in Dyson and Simon's form). How much a kilogram of our
  iron makes is authored.
- **Keestra, Slotboom, Rouwenhorst and Brilman** (University of Twente), ["A Century of Data"](https://doi.org/10.69997/sct.128811), Systems and Control Transactions 4, 2025:
  ammonia's equilibrium, which ours was checked against.
- **B. R. Stanmore and P. Gilot**, Fuel Processing Technology 86, 2005, 1707 to 1743, a review: limestone's speed, after Silcox.
- **US patent 6,632,967** (DSM): the heats, pressures and conversions of urea making.
- **US Department of Energy**, technical targets for liquid alkaline electrolysis: 51 and 55 kWh for a kilogram of hydrogen; a stack's life of 60,000 hours.
- **Wikipedia** (secondary): [Haber process](https://en.wikipedia.org/wiki/Haber_process), [Lime kiln](https://en.wikipedia.org/wiki/Lime_kiln),
  [Urea](https://en.wikipedia.org/wiki/Urea) (117 kJ given off, 15.5 taken in).

**Authored, and labelled so in the code:** where the melts of carbamate and urea sit (placed so that those heats and conversions come out), wood as cellulose and its entropy,
the heat capacities of liquid ammonia and the melts, the speed of every reaction not named above, the sizes of everything, and all wear.

## Limits and unknowns

- **One vessel, one temperature.** A real converter's bed is hotter at one end, and a real shaft is cold at the top. Ours are well stirred. Two vessels in a row can stand for
  one that matters.
- **Gases are ideal.** At 150 bar that is some per cent out, and our ceilings are a little off with it.
- **Nitrogen's price** (1,420 kJ a kilogram at 99.9%) was seen only in a search summary. It is small beside the hydrogen's, and is to be read before it ships.
- **Not measured in the game**: the time a look takes, the cost of the window, the cost of layers on the map.
- **The owner is the chemist.** Where a figure or a behaviour looks wrong to them, it is.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X15, a control room: the plant's machines read from a desk on the data network.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): batch work, cleaning and lots, which come through the one systems model (BS14). That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

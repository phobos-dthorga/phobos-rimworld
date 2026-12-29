# Walk-in machines, and a generator hall of ours (15 Dec 2026)

**Since Framework 0.954.0 (28 Dec 2026) walk-in machines and the generator halls need Vehicle Framework**: their code, Defs, texts and
pictures moved into the vehicle part (`src/PhobosFramework.Vehicles/Insides/`, `Mods/VehicleFramework/Common/`), on the owner's card
`fh-core-buildings` ("each follows its code"; [as built](../tools-and-code/framework-homes.md#rooms-insides-and-bridges-as-built-fh-s22)). So **WR2's aim, an
inside for a building without Vehicle Framework, no longer holds**; the layout rule (`CabinLayoutRule`) is still the core's. Lines below
written before then say "the core" for what moved.

**Status (16 Dec 2026):** **the hall is the first host of the bridges between rooms** (Framework 0.733.0: a hatch to load it, a stores trunk and a fuel feeder against it, and a stores rack inside whose goods stay when the last one leaves, card `br-walkin-stows`, kept as built by the owner on 16 Dec 2026; [rooms that close, as built: the bridges](rooms-that-close.md#as-built-the-bridges)); the inside repair's lock-out is the player's choice (Framework 0.724.0, [Limits](#limits-and-unknowns)); step 1 built (Framework 0.721.0: the layout rule, the layout step and the inside's map Defs are the core's);
step 2 built (Framework 0.722.0: the fuel rules in the core and the generator hall in two sizes, [as built](#step-2-as-built-framework-07220));
step 3 built (Framework 0.723.0, on the owner's go of 16 Dec 2026, "Build now", with the cost stated before and measured after:
[as built](#step-3-as-built-framework-07230)); what an open inside costs is still to be measured. **The owner's go of 15 Dec 2026**: the layout code moves first, then a machine
gets the first inside, and that machine is **a new generator building of ours** (no large generator of ours exists: our power
buildings are the radioisotope generators, and the Busbar generator set is a truck). **There is no reactor of ours** (the owner,
15 Dec 2026: "nuclear power in the modding community for Rimworld is already well accounted for. RTGs, not so much though"): the
rows for a reactor are dropped, and the two rules written for it (`DecayHeatRule`, `XenonRule`, Framework 0.711.0) were taken out
again in Framework 0.712.0. **The three cards are answered** (15 Dec 2026): it burns any fuel our fuel model knows, by its energy, with
a wood-gas tune kept for later; it comes in two sizes, a 5,000 W hall and a 12,000 W station; players see it called "Generator hall"
(WR15, WR17). It is the second slice
of [the strategic submarine](../boats-and-submarines/strategic-submarine.md#the-order-of-slices), after [rooms that close](rooms-that-close.md), and stands
on land by itself. Before 15 Dec this record was "walk-in machines, and our reactor as a land power station"
(`walk-in-machines-reactor.md`).

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today
(`scripts/query-code.py`), **[S]** a published source, named beside it, **[I]** the agent's inference.

**Where it came from:** the hub's row SB18 (walk-in machines, the owner's idea) and the order of slices. The owner's card on the
plant's room: **"Routine work is done at the hatch, by sums; the room is for large repairs and accidents"** [O], kept here for every
walk-in machine.

## Read this first (gotchas)

- **No reactor of ours, anywhere** [O, 15 Dec 2026]. Rimatomics and the other nuclear mods cover it. The submarine's plant room
  holds whatever plant the player builds there (SB21, SB26 of the hub): a Rimatomics reactor, chemfuel generators, our
  radioisotope generators. **RTGs stay ours** [O].
- **A walk-in machine is not a room that closes.** Its inside is laid out fresh from its Def each time someone goes in and removed
  when the last one leaves; nothing inside is saved, because its state lives on [the shared machine model](../machines-and-chemistry/machine-systems.md) (SB18).
  Rooms that close keep a ledger because players build in them; nobody builds inside a machine.
- **The cabin's layout code lives in the Vehicle Framework tie-in** (`CabinLayoutRule`, `GenStep_PhobosVehicleCabin`, the cabin map's
  Defs), and a building must work without Vehicle Framework. So the first step moves the layout rule and the inside's map Defs into
  D'thorga Framework's core, names and saved keys kept, as the machine model's slice 1 did (Framework 0.625.0) [A].
- **The generator hall is a new machine before it is a walk-in one.** It needs Defs, its own pictures (the art rules: no stand-ins),
  a parts bill and research before anyone walks into it.
- **No figure yet for what an open inside costs to run.** (Its recording is made with Framework 0.848.1 or newer, whose per-map meter costs far less.) It is a pocket map like the Osprey's cabin. The cabin's recordings of
  16 Dec 2026 (CB0, in [rooms that close](rooms-that-close.md)) could not tell an open cabin's own share apart, so no figure is
  borrowed from them; the hall's inside is measured after the build ([below](#what-an-open-inside-costs-stated-before-measuring)).

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| What it lets the player do | Build a large generator hall that feeds the colony, and walk into it to repair it by hand when it breaks badly |
| What it stops them doing | Treating a large plant's big repair as a click: a cracked crankshaft takes a team inside for hours |
| How it changes the way they play | A colony's power rests on one large machine that wants fuel, cooling and care, not on many small ones |
| Who else notices | The radio (a big engine makes noise: [machine noise](radio-machine-noise.md)), raiders who want the colony dark, towns that buy its power ([power for far places](remote-power.md)) |

## The rows

Each row answers the four questions: **Lets · Stops · Changes · Who notices**.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| WR1 | **A walk-in machine** (SB18) [O for the idea; A the rest] | A machine Def of ours may name an inside: rows of cells as the cabin's (`S` seat, `.` floor, `E` way out, and new marks for work points, and `R` a stores rack since Framework 0.733.0). Going in lays it out as a pocket map, its source the machine's map; the last one out removes it and sets down anything dropped there outside the machine, as the cabin does today [C: `VehicleCabins.Close`] | **Lets** work inside a machine be seen: who stands where, for how long. **Stops** nothing: the machine runs the same, opened or not. **Noticed by** repairs | Per machine: an open inside costs a map, unmeasured |
| WR2 | **One layout rule for cabins and machines** [A] | `CabinLayoutRule` and the inside's map and biome Defs move into the core, with their names and keys kept, so a building without Vehicle Framework can have an inside | **Lets** buildings and vehicles share one way of laying out an inside. **Noticed by** nobody: no change a player sees | None |
| WR9 | **Work at the hatch, by sums** [O, by card] | Routine work (a filter, an oil change, a reading) is done at the machine's hatch as a job with a duration, by the machine model's own repair work, and needs no inside. The inside opens for large repairs | **Lets** the machine cost no map most of its life. **Noticed by** the work tab | None |
| WR10 | **Many hands** [the shared rule] | Repairs inside and at the hatch take several people at once where there is room, through `ResumableWork` and `ManyHandsRule`; the inside's work points say how many | **Lets** a repair team share a long job. **Noticed by** the work tab | None |
| WR15 | **The generator hall** [O for the building; A the rest] | A large building of ours: an engine and alternator in a hall, a machine of [the shared model](../machines-and-chemistry/machine-systems.md) with its systems (fuel, cooling, lubrication, the alternator, the governor), each wearing and failing by the model's own rules. **Called "Generator hall"** [O, card `wi-generator-name`]. **Two sizes** [O, card `wi-generator-size`, "Two sizes"]: a hall of about 5,000 W (about 5 by 4 cells) and a station of about 12,000 W, the larger behind more research [A: the figures, the card's own; the research step is to be chosen] | **Lets** a colony run on one large plant. **Stops** nothing. **Changes** where power comes from mid-game. **Noticed by** the power net, the radio's noise | Low |
| WR16 | **Its inside** [A] | The hall's inside (both sizes): the engine's flank, the alternator's end, the switch panel, as work points. **Large repairs only** (WR9): a failed main bearing, a cracked head, the alternator's windings. A person inside a running hall is loud: hearing, as our noise rules say | **Lets** the first walk-in inside be one worth walking into. **Noticed by** the repair team | Low |
| WR17 | **How it is fed** [O for the fuels; A the rest] | **Any fuel our fuel model knows, by its energy** [O, card `wi-generator-fuel`]: chemfuel, and diesel, biodiesel and D'thorga Chemistry's other fuels where installed, each giving power in proportion to its energy, so a weaker fuel burns faster [A]. The fuel model today is the vehicles' (`FuelFilterRule`, `FuelRateRule` in `PhobosFramework.Vehicles`), so step 2 first moves what a building needs of it into the core, as generic code goes [I: read before moving]. **A wood-gas tune is kept for later** [O: "I do wish to retain the idea of a wood-gas tune later"]: an upgrade node feeding it from a gasifier. Haulers carry its fuel by the game's own refuelling (`CompRefuelable`); where a pipe mod is installed, a pipe joint may feed it instead, as in [rooms that close, RL14](rooms-that-close.md#the-rows) | **Lets** it run unattended between deliveries. **Noticed by** haulers, the pipe network | None |
| WR18 | **How it sheds heat** [A] | Into its own room's air through its radiator, as the game's temperature does, so a hall in a closed room heats it; a cooler or vent takes it away | **Lets** the player see why a hall needs space. **Noticed by** the room's temperature | None |
| WR19 | **What it is built from** [A, the parts bill rule] | A parts bill by role (`PhobosBillDef`): engine block, crankshaft, alternator, radiator, governor. Intermediate parts made at our benches rather than a raw cost; another mod's part fills a role where it suits | **Lets** a hall be a project, not a purchase. **Noticed by** the research tree and the benches | None |

**Dropped with the reactor** [O, 15 Dec 2026]: WR3 (decay heat), WR4 (the xenon wait), WR5 (a core that outlasts the colony), WR6
(a reactor's cooling), WR7 (dose inside), WR8 (an accident), WR11 to WR14 (a reactor that earns, a prize for raiders, its parts,
another faction's reactor). Their numbers are not reused.

## The order of work [A, for the owner to revise]

| Step | What | Needs |
| --- | --- | --- |
| 1 | Move the layout rule and the inside's Defs into the core (WR2), names and keys kept | Nothing a player sees; a hand-off reads the cabin's code first. **Built, Framework 0.721.0** (below) |
| 2 | The fuel model's shared part moved into the core; the generator hall in its two sizes as a machine of the shared model (WR15, WR17 to WR19), with its own pictures | The cards are answered; the art rules (a building in the game world: the paid route, two tries each). **Built, Framework 0.722.0** (below); its pictures wait for the owner's picks |
| 3 | The walk-in machine comp (WR1), proved on the hall (WR16), with work at the hatch (WR9) and many hands (WR10) | The owner's go of 16 Dec 2026: build now, the cost stated before and measured after. **Built, Framework 0.723.0** (below); the measurement waits for a recording |

## Step 1 as built (Framework 0.721.0)

Nothing a player sees changes, and nothing is saved by it. Every Def name, class name and saved key is kept [C].

| What | Now | Before |
| --- | --- | --- |
| `CabinCell`, `CabinPlan`, `CabinLayoutRule` (reading a layout) | The core's `src/PhobosFramework/Rules/CabinLayoutRule.cs`, its namespace `Phobos.Framework.Vehicles.Rules` kept so every mod that names them reads them as before | The tie-in's `Rules/CabinLayoutRule.cs` |
| `CabinRoomRule` (a vehicle's seats and cabin share one limit) | Stays in the tie-in (`Rules/CabinRoomRule.cs`): it counts passenger seats, which only a vehicle has | Same file as the layout rule |
| Laying a plan on a map: floor, roof, the wall round it, seats facing the aisle | The core's `GenStep_PhobosInsideLayout` and `InsideLayout.Lay` (`src/PhobosFramework.Vehicles/Insides/InsideLayout.cs`), told which Def stands on each kind of cell and what is done to each after (`InsideGeneration.Fittings`, `Fitted`) | `GenStep_PhobosVehicleCabin` |
| Which fitting a cabin has on each kind of cell, and the way out learning its vehicle | `GenStep_PhobosVehicleCabin.FittingFor` and `CabinGeneration.Generating`, in the tie-in; the class keeps its name, now a subclass of the core's step | The same GenStep |
| `PhobosVehicleCabinBiome`, `PhobosVehicleCabinMap`, `PhobosVehicleCabinLayout`, `PhobosCabinFixtureBase`, `PhobosCabinWall` | The core's `Common/Defs/Phobos/Framework/Insides.xml` (the vehicle part's `Mods/VehicleFramework/Common/Defs/Phobos/Framework/Insides.xml` since Framework 0.954.0); the layout step's Def now names the core's class | The tie-in's `Cabins.xml` |
| The seat, litter, beds, tank and way out | Stay in the tie-in's `Cabins.xml`: their pictures and the way out's class are the vehicle's | Same |

A closed cabin opening bare (rooms that close, RL6) still lays nothing: `InsideGeneration.Bare` is what `CabinGeneration.Bare` sets [C].
A walk-in machine (step 3) will set the plan and its own fittings the same way, with no Vehicle Framework [A].

## Step 2 as built (Framework 0.722.0)

Built 15 Dec 2026 on the owner's go, with the first part of [machine systems' slice 3](../machines-and-chemistry/machine-systems.md). Every figure is [A].

| Row | What was built | Where |
| --- | --- | --- |
| WR17, the move | `FuelRateRule` and `FuelFilterRule` moved into the core's `Rules/`, their namespace (`Phobos.Framework.Vehicles.Rules`), names and figures kept; their tests moved with them | `src/PhobosFramework/Rules/` |
| WR15 | **Two halls**: `PhobosFramework_GeneratorHall` (5,000 W, 6 by 4) and `PhobosFramework_GeneratorHallLarge` (12,000 W, 9 by 6, players read "large generator hall"), sized to the pictures' 3:2 shape rather than the planned 5 by 4 and 7 by 5; they turn. Two systems: the engine (`hallEngineWear`, `hallOilUse`, with an oil change for 5 chemfuel and an overhaul) and the cooling (`hallCoolant`, settling about 60 degrees above the room's air at full load, held back from 100, stopped from 115). The alternator and governor are bill parts only, not systems of their own [A: until a fault of theirs earns one] | `Common/Defs/Phobos/Framework/GeneratorHall.xml` |
| WR17 | **Any fuel by its energy**: `PhobosFuelEnergyExtension` on a fuel (chemfuel 34.2 MJ a unit by a core patch; rocket kerosene 43.2 MJ a kilogram, D'thorga Chemistry 0.9.0) and `PhobosBurnsByEnergyExtension` on the burner; every fuel with energy is allowed in its tank at start-up. No mod on the owner's list adds diesel or biodiesel (`query-defs`, 15 Dec 2026), so chemfuel and kerosene are all it knows today. **It burns by load** [A]: it offers its full output, as the game's generators do, so a net is never short between looks, and burns by the share of its net's supply in use, never under three tenths while running (a diesel's no-load fuel is about a quarter to a third of its full-load fuel) | `Items/FuelPerUnit.cs`, `Machines/CompPhobosMachine.Generator.cs` |
| WR18 | Its heat into its room by the game's heat pusher (20 and 40 a second, while switched on and fuelled), so a hall in a closed room heats it and its coolant follows | the Defs |
| WR19 | **Parts by role**: engine block, crankshaft and alternator (items of ours, made at a machining table or the vehicle parts bench), radiator and governor (materials); Vanilla Vehicles Expanded's engine block (2), alternator (4) and radiator (2) stand in. Research `PhobosResearch_GeneratorHall` and `PhobosResearch_GeneratorHallLarge` on the D'thorga tab, which now always loads | the Defs, `ResearchTab.xml` |

**The pictures** [O: the paid route]: two tries each of the hall, the large hall and a sheet of the three parts (openai, high, 1536 by
1024; about US$0.29 of a US$3 cap), offered on the Companion's Picks page. They borrowed the large radioisotope generator's picture and the radioisotope cradle's (the
owner's answer of 15 Dec 2026, "Borrow ours, say so") until **the owner's picks of 16 Dec 2026**: the hall's try 2, the large hall's
try 2 and the parts sheet's try 1, cut apart, shipped in Framework 0.723.2 (the hall at 768 by 512, the large hall at 1152 by 768).

## Step 3 as built (Framework 0.723.0)

Built 16 Dec 2026 on the owner's go. Every figure is [A] unless marked.

| Row | What was built | Where |
| --- | --- | --- |
| WR1 | **The walk-in comp** (`CompProperties_PhobosWalkIn`: `rows`, and `workPoints`, the fixture at each `W`). A new mark, `W`, a work point, joins the layout rule's `S`, `.` and `E`. Going in lays the inside as a pocket map, the machine's map its source; the last one out removes it, and anything dropped inside is set down beside the machine, as the cabin does. That code (`InsidePassage`) moved from the cabin into the core, so the cabin and the hall share it. The inside keeps the hall's room temperature, and is cleared if the hall is destroyed, deconstructed or burns | `Insides/WalkIn.cs`, `Insides/InsidePassage.cs`, `Defs/Phobos/Framework/WalkIns.xml` |
| WR9 | **Work at the hatch, by sums, and inside for large repairs**: a machine service may say `inside`. An inside service is never offered at the hatch; its materials are still brought to the hatch, and its work is done at the work points inside. The oil change stays at the hatch; the overhaul and the new bearing job are inside | `Machines/MachineService.cs`, `BuildingMachineDefs.cs` |
| WR10 | **Many hands**: one builder at each work point, never more than many hands gives a machine of its size (`WalkInRule.Hands`: four for both halls). Every builder adds to **the service's own work figure, saved on the machine**, so the job carries on through a load, and when people come and go. `ResumableWork` is not used: it would hold a second figure for the same work [A] | `Rules/WalkInRule.cs`, `Insides/WalkInJobs.cs` |
| WR16 | **The hall's inside**: the small hall's 6 by 4 plan (4 work points: two at the engine's flank, the alternator's end, the switch panel) and the large hall's 9 by 6 (7). **A new fault, the main bearings** (`hallBearingWear`): they wear while it runs, faster under load and much faster when the oil is overdue; knocking from 80%, and failed from 97%, which stops it. Replacing them takes 15 steel, 2 industrial components and 12,000 work, about three hours for one builder and under one for four | `GeneratorHall.xml` |
| WR16, noise | **A person inside a running hall is deafened**, by our noise rules (`LoudnessRule`): the hall's own loudness, heard at one metre. Its noise was never set off in 0.722.0, so no sleeper near a hall was woken; it is now | `Sounds/CompPhobosLoud.cs`, `CompPhobosMachine.cs` |
| Testing | A dev action, "Machines: set a reading of the selected machine...", sets any reading to 0, 50, 75, 90 or 100%, to break the bearings without waiting | `Debug/MachineDebugActions.cs` |

**The pictures inside** [O: the owner's pick of 16 Dec 2026, try 1 of one paid sheet, Framework 0.723.3]: the engine's flank, the alternator's end and
the switch panel are close-ups of the hall's own picture. Until then they borrowed the game's chemfuel generator, wood-fired generator and
power switch. The way out keeps the shared door, as every walk-in machine shares one [A].

**The players' chapter** (16 Dec 2026, after steps 2 and 3): [the generator hall](../../player-guide/generator-hall.md), its figures
filled from the Defs (table `generator-halls`) and drawn from the shipped pictures.

**Saves**: the machine saves nothing new for the inside. While someone is inside, the game saves the inside's map as it saves any
pocket map; its way out names the machine (`PhobosWalkIn_Machine`), and after a load it tells the machine of its inside again. With
nobody inside, there is no map to save. The bearing reading and the job's work are the machine model's, with its `Phobos` keys.

### What an open inside costs, stated before measuring

The owner's choice of 16 Dec 2026 was to state it first and measure it after, as for the Osprey's cabin (Framework 0.713.0). **No
figure is given here, because none has been measured** [A]. What it is:

- **One small pocket map while someone is inside**: 8 by 6 cells for the hall and 11 by 8 for the large hall (the plan, with a wall
  round it), smaller than the Osprey's cabin. Every mod's map parts run on it, as on any map.
- **Our own work on it is small** [I]: a look every 250 ticks (the temperature, the noise, and sending out anyone idle), and nothing while
  it is shut.
- **It is open only during a large repair** (WR9), so for most of a hall's life it costs nothing.
- **The cabin's recordings of 16 Dec 2026** (CB0: 27 and 31 ticks a second, two maps) showed nothing of the cabin among the busiest
  work, but could not tell its own share apart, because the game's meter counts maps without timing each one. The next step for both is
  the card `cb0-next` (a recording with it shut, or timing each map).
- **The measurement**: `python scripts/perf.py` on the owner's game, while a team repairs inside, with the owner's leave, once `cb0-next`
  is answered.

## The cards

Answered by the owner on 15 Dec 2026, and taken out of `config/decisions.json`.

| Card | The question | Lean | The owner's answer |
| --- | --- | --- | --- |
| `wi-generator-fuel` | What does the hall burn? | Chemfuel, with a wood-gas tune later | **Any fuel our fuel model knows**, by its energy; "I do wish to retain the idea of a wood-gas tune later though" |
| `wi-generator-size` | How large is it, and how much does it make? | One hall of about 5,000 W | **Two sizes**: a 5,000 W hall and a 12,000 W station, the larger needing more research |
| `wi-generator-name` | What do players see it called? | "Generator hall" | **Generator hall** |

## Saves and removal

- **Nothing is saved by step 1.** A walk-in machine's inside saves nothing either (WR1); its state is on the machine. While someone is
  inside, the game saves the inside's map as any pocket map, and its way out names the machine (step 3).
- **The hall's state** (fuel, wear, hours run) is the machine model's, saved on the machine with `Phobos`-prefixed keys.
- **Removing the mod with a hall built** leaves what any removed building leaves.

## Limits and unknowns

- What an open inside costs on the owner's list: unmeasured, stated [above](#what-an-open-inside-costs-stated-before-measuring); it waits
  for the card `cb0-next`.
- **Who switches a hall off for an inside repair is the player's choice** [O, the owner's answer to card `wi-inside-while-running`, 16 Dec
  2026: "The player can choose between the last two options"], built in Framework 0.724.0: each hall's button **Builders switch it off for
  repairs**, off by default [A, the agent's lean]. Off, the repair waits for the player's switch; on, the first one in switches it off
  at the panel and the last one out back on, never a switch the player turned off themself (`WalkInRule.MayWork`, `ShouldLockOut`,
  `ShouldSwitchBackOn`; the choice and the lock-out are saved on the machine).
- The bearing's wear figures and the job's work are authored [A], not drawn from a real engine's service intervals.
- How the hall's power compares with other mods' generators on the owner's list: to be read with `scripts/query-defs.py` when its
  size card is answered.

**Linked from [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md#checked-against-the-other-designs)** (30 Dec 2026, design only): HM27, HM28: a powerhouse with a boiler and a steam turbine, no reactor; HM67: a retort's wood gas for the tune kept in WR17.

# One systems model for vehicles and buildings (11 Dec 2026)

**Status (30 Dec 2026):** built, but for the last measuring and two sketches. **Built:** the shared model for vehicles and
buildings, Chemistry's works on it, stepped work, breakdowns that follow use (a setting, off), and the big transmitters' heat
(ms-s1 to s5, s7 to s11). **Not built:** a quantity that lives (ms-s12) and lots (ms-s13), both sketches. **Waits on:** the
owner's next ordinary recording, for ms-s6.

**The owner's words**, 11 Dec 2026: "I wish to explore the idea of giving buildings the ability to work much like our vehicles do already with
regards to their sim layer and their in-depth mechanics where everything is not only visible to the player, but how every system is
interconnected with the rest."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in
our code on 11 Dec 2026.

## Read this first

- **The computers kit is held to this model wherever it fits, its built rules included** (the owner, 12 Dec 2026 [O]: the kit "MUST
  make use of the unified, one systems model for vehicles and buildings wherever it makes appropriate sense", and retroactively). A
  computer is a system on `CompPhobosMachine`; piece by piece in
  [the computers kit](../mail-and-data/computers-kit.md#on-the-one-systems-model-the-owners-rule-of-12-dec-2026).
- **Our buildings only, for now** [O]. Other mods' and the game's buildings wait until the cost is measured in the owner's game.
- **One model, shared** [O]. Vehicles and buildings run the same quantities, flows, stages, parts, wear, log and history from D'thorga
  Framework's core. **Each side keeps only what is its own**: a vehicle its engine, wheels and Vehicle Framework; a building its power net,
  its room and its fuel.
- **This is the second step, not the first.** [Building systems](../archive/building-systems.md) (3 Dec 2026) gave Chemistry's works parts, wear,
  readings and a live cutaway. That model counts moles and heat only. It cannot describe a generator, a battery bank, a work bench or a radio.
  This record widens it.
- **Nothing a save holds is renamed.** Vehicle Def classes, defNames and saved keys stay as they are; the shared pieces sit beneath them.
- **Nothing changes for players in the first slice.** It moves code and is held by the tests that already exist.
- **The cost is measured before anything is widened** [O]. In the owner's newest recording (10 Dec 2026) the colony ran at 18 ticks a second,
  and the vehicles' model took about 0.2 ms a tick, **four times its budget** of 0.05 ms ([measured today](#measured-today-recordings-of-30-nov-to-10-dec-2026)).

## The owner's choices

Answered by card on 11 Dec 2026. The agent's lean is marked; every option offered is listed.

| Question | Options | Answer |
| --- | --- | --- |
| Which buildings get the layer | Ours and others' by kind (the lean) · Ours only · Every powered building | **"Only ours for the moment, while we measure the performance impact in particular."** |
| What it is built on | Lift the vehicles' model into the core (the lean) · Grow the plant layer · A third, separate layer | **"Can we unify a shared model between vehicle's and now, the building's? While each keep to the most minimal, unique parts?"** |
| The wood chipper | The record now, the chipper next (the lean) · The chipper as the first machine · The chipper first, unchanged | **The record now, the chipper next** |
| What this produces now | A record and cards (the lean) · A record and a live mock-up · Talk it through first | **A record and cards** |

## What we have today

| | Vehicles | Chemistry's works |
| --- | --- | --- |
| **The model** | Quantities (charge, coolant heat, oil), flows between them, stages that fire effects | Vessels of moles at one heat, and devices that heat, cool, pump, burn or split |
| **The arithmetic** | `SystemIntegrator`, steps of 1.5 game minutes [code] | `ProcessPlant`, the same steps [code] |
| **What a flow reads** | About 50 `Input_*` classes (`src/PhobosFramework.Vehicles/Schema/Inputs.cs`) | The plant's own figures |
| **What a stage does** | 28 `Effect_*` classes (`Schema/Effects.cs` and three more files) | Readings with stages, through the shared `StageRule` |
| **Parts and wear** | Vehicle Framework's components by role; `FailureRule`, `PartHitMath` | `PartSpec`, `PlantWearRule`, `PlantMendRule` |
| **The log** | `VehicleEventLog` | `PlantLog`, 40 lines |
| **Upgrades** | Fittings and tunes (`PhobosVehicleFittingDef`), Vehicle Framework's trees | `PhobosBuildingUpgradeDef` |
| **What the player sees** | Dashboard, Systems, Health and Schematic tabs, the diagnosis report, alerts | A painted cutaway window, the porthole, an alert |
| **Where it runs** | `CompPhobosVehicleSystems`, once every 250 ticks | `CompPhobosPlant`, once every 250 ticks |
| **Assembly** | `PhobosFramework.Vehicles`, which needs Vehicle Framework | `PhobosFramework`, the core |

**Already shared** [code]: `StageRule`, `HistoryRing` and `ScribeHistory`, `SchematicRule`, `DetailTierRule`, `ElapsedRule`, `PhobosTiming`, and
the core's graph, gauge and warning-light widgets (`PhobosWidgets`).

**What makes the move small** [code]: all 103 files in `src/PhobosFramework.Vehicles/Rules/` use no game, no Unity and no Vehicle Framework.
`SystemIntegrator` uses only `System`; only its namespace says "Vehicles". What ties the model to vehicles is narrower:

- `SystemState` holds a `PhobosVehicleSystemDef`;
- every input and effect reads a `SystemContext`, whose `Comp` is the vehicle's comp (`context.Comp.Ambient`);
- an effect checks the vehicles' "figures only" setting (`VehicleSystemsMod.Settings.showOnly`).

## What is one, and what stays each side's own

```mermaid
flowchart TB
  subgraph Core["D'thorga Framework core: one model"]
    Q[Quantities, flows, stages]
    I[Integrator]
    P[Parts, wear, hits, mending]
    L[One log, history, alerts]
    G[Generic inputs and effects]
    PV[Process vessels: chemistry as one system kind]
  end
  subgraph V["Vehicles' own"]
    VF[Vehicle Framework parts and binding]
    DT[Drivetrain, shaft load, movement refusals]
    KO[Knock-outs, cab, flight]
    FT[Fittings and tunes]
  end
  subgraph B["Buildings' own"]
    PN[Power net: draw, supply, stored charge]
    RM[The room, fuel, hatches, pipe ports]
    BU[Building upgrades]
    TAB[Inspect tab; painted cutaway where bought]
  end
  Core --> V
  Core --> B
```

| Piece | Goes to | Why |
| --- | --- | --- |
| Quantity, flow and stage specs; the integrator | **Core** | Already game-free [code] |
| **The host**: what an input or effect reads (the air's heat, a parameter, a quantity, a part's health, a setting) | **Core**, as an interface each side fills [A] | Inputs stop reaching into the vehicle's comp |
| Generic inputs: constant, parameter, quantity, ambient, part health and efficiency, condition, setting | **Core** | Nothing vehicle in them |
| Generic effects: message, letter, add, set and rate a quantity, push heat, push gas, damage part, sound, sound loop, fleck | **Core** | The same. Damage part and the setting input ask the host, not the vehicle's comp or settings [code] |
| Engine, drive, gearbox, brake, steering, fording, wading, dust, flight inputs; refusals to draft, move or launch; the stat factor | **Vehicles** | Only a vehicle has them. The stat factor works on Vehicle Framework's `VehicleStatDef` [code]; a building's own is MS6's "slows the work at it" |
| Wear, hits, failure and mending | **Core, one rule** | Today two (`FailureRule` and `PlantWearRule`) |
| The event log | **Core, one log** | Today two (`VehicleEventLog` and `PlantLog`) |
| Process vessels (`ProcessPlant`) | **Core, as one system kind** | A building can then have a stock-and-flow system and a reaction both; a vehicle's boiler could carry one later |
| Power net, room, fuel, hatches, pipe ports | **Buildings** | Only a building stands in them |
| Upgrades | Both, sharing one effect vocabulary [A] | A card asks |

## How buildings tie together

The fourth question (`designs.md`): **what outside the thing notices?** For a building, most of the answer is the networks it stands in.

```mermaid
flowchart LR
  GEN[Generator] -->|supply| NET((Power net ledger))
  NET -->|charge| BAT[Battery bank]
  BAT -->|discharge| NET
  NET -->|draw| CH[Chipper]
  NET -->|draw| RAD[Radio station]
  NET -.->|parked vehicle's conduits| VEH[Vehicle battery]
  CH -->|heat, noise| ROOM((Room))
  GEN -->|heat, exhaust gas| ROOM
  ROOM -->|warmth, bad air, poor sleep| COL[Colonists]
  CH -->|worn blades| JOB[Mending job]
  JOB --> COL
```

- **The power net** [A]: once a look, each net is summed once (supply, draw, stored charge), and every machine on it reads that one ledger. A battery bank
  charges and discharges through it. A worn generator gives less, and the net shows why.
- **Shedding before flat**: under the shared rule, "stored charge is never flattened by surprise", our machines switch themselves off in order
  before a bank runs flat. The order comes from standby power's kinds; life support is never shed. Each says why in its own line, with one message.
- **Parked vehicles**: a vehicle on the net through its conduits (`VehicleConduits`, `Input_ShorePower`) reads the same ledger, so a truck's battery
  and the colony's bank are one story.
- **The room**: heat through the game's own temperature system, gas through `PhobosGases`, and noise into the radio's machine-noise layers.
- **Colonists**: they mend, tend and feed machines (`IBuildingWork`, many hands), are warmed or sickened by the room, and sleep worse beside a loud
  machine.

## The rows

| # | Row | What it is | Lets · Stops · Changes · Noticed by | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| MS1 | **The core move** | The integrator, specs, generic inputs and effects, wear, log and history move into `src/PhobosFramework/Rules/` and the core. Vehicles build on them | **Changes** nothing a player sees. **Noticed by** other modders, who get one model to write for | C# moved; the vehicle and plant tests pass unchanged | Moderate for us (a fault in vehicles); none for players once the tests hold |
| MS2 | **Names kept** | `PhobosVehicleSystemDef` and every vehicle Def class keep their names, as thin classes over the shared spec [A] | **Stops** any save or XML from breaking | C# | None |
| MS3 | **The host** | One interface every input and effect reads; the vehicle comp and the building comp each fill it [A] | **Lets** one input serve both | C# | Low |
| MS4 | **The machine comp** | A comp for our buildings [A, name to choose] running a building's systems once every 250 ticks, spread across ticks. A cold, idle machine costs one comparison | **Lets** any building of ours carry systems in XML | C#, once every 250 ticks | Low |
| MS5 | **What a building reads** | Power drawn and given, the net's balance, stored charge, fuel in `CompRefuelable`, the room's heat, its switch, whether someone works at it | **Lets** a machine answer to its power, fuel and room | C# inputs | None |
| MS6 | **What a building does** (built in part: 0.629.0, 0.631.0) | Sets its own draw or output, pushes heat and gas, makes noise, slows the work at it, sends a message or letter | **Changes** what a worn or hot machine costs the colony. **Noticed by** the net, the room and its workers | C# effects | Low to moderate: output lost slowly, and warned |
| MS7 | **The power-net ledger** | One sum a look for each net, read by every machine on it | **Lets** a battery bank, a generator and a parked truck be one system | C#, one pass a net | Low |
| MS8 | **Shedding before flat** (built, 0.631.0) | The shared rule on stored charge, for our buildings. A machine on the model goes out whole; a chemistry machine goes down its setting by steps (HM152, Framework 0.1029.0, [its record](cell-hall.md)) | **Stops** a flat bank by surprise. **Noticed by** the machines' lines and a message | C# | Low: protective |
| MS9 | **One rule for wear and mending** | The vehicles' and the plants' wear rules joined. Under the existing setting "Parts of working machines wear" | **Lets** a machine limp on and be kept going by skill | C# | As today |
| MS10 | **One log, one alert** (built, 0.625.0 and 0.631.0) | One machine log; "Machine needs seeing to" covers every building machine | **Lets** a fault be found by reading | C# | None |
| MS11 | **The building's window** (built, 0.631.0) | A card asks: vehicle-style cards, stage words and graphs for every machine, with the painted cutaway only where a painting is bought | **Lets** every machine be read, not only the painted ones | C#, drawn only while open | None |
| MS12 | **Reactions as one system kind** | `ProcessPlant` runs inside the model as one kind of system | **Lets** a building have a motor and a reaction both | C# | Low: the plant tests hold it |
| MS13 | **Heat for any machine** | [MH1 to MH8](../mail-and-data/computers-kit.md#heat-for-any-machine-mh1-to-mh8) as one system of the model [O, 12 Dec 2026] | As MH1 to MH8 | XML on MS4 | As MH4 |
| MS14 | **The first machines** | Power and the chipper [O, 12 Dec 2026]: the radioisotope generator, standby batteries and generator sets, with the power-net ledger, and the wood chipper (GZ22): motor, blades that dull, noise | **Lets** the model be tried on real machines | XML, mostly | As each |
| MS15 | **Measured first** | `PhobosTiming` sections for the machine comp and the ledger; a cost line for each machine kind in this record. Planned as six pieces, MS15a to MS15f ([step 4 planned](#step-4-planned-a-cost-line-for-each-kind-of-machine-slice-ms-s6-20-dec-2026)) | **Stops** widening without figures | C#; nothing outside dev mode | None |

## Risk and settings

- **No new setting is proposed.** Wear already has "Parts of working machines wear" (on) and "How fast they wear" (normal), in D'thorga Framework's
  General page.
- **The two wear settings cover vehicles too** [O, 12 Dec 2026, on the Decisions page: "Cover vehicles too"]. Built in Framework 0.627.0:
  a quantity marked `wears` (Rises for tread, pads, clutch, filters, pack, hot section, compressor dirt, inlet barrier and membrane;
  Fades for the house battery's capacity) has the flows and quantity effects that spend it scaled by the settings, and so are a running
  load's wear, wear breakdowns and the membrane's wear from treating water. Damage is kept apart [A]: part hits, fire, hard landings,
  launch strain, oil starvation, debris and overheat stages cost the same at any setting. The section shows with Vehicle Framework too.
- **A worn machine gives less** (MS6, MS9): a slow loss, shown in its line and window, with the alert once it needs someone. **Moderate** [A], so on
  by default under the wear setting.
- **Shedding** (MS8) protects the player's stored charge; it warns and is undone by an order. **Low** [A].
- **A hard hit, aboard a ship** (Framework 0.994.0, [secured aboard](../space/secured-aboard.md#piece-3-as-built), SA11): one more stop with a named cause, beside the
  stages. A running works or generator hall trips until a builder resets it, or for a day. **High**, and on by default by the owner's card.
- **Our vehicles' "figures only" setting covers buildings too** [O, 12 Dec 2026, by card in the session: "Cover buildings too"]. Built in
  Framework 0.629.0: `IMachineHost.FiguresOnly` reads it for a building's machine, so its work-speed stages stand down.

## Cost to run

| Work | How often | Cost |
| --- | --- | --- |
| A machine with stock-and-flow systems | Once every 250 ticks, spread | **To be measured.** A vehicle's look took about 0.7 ms in the owner's game (10 Dec 2026; below) |
| A machine cold and idle | Once every 250 ticks | One comparison |
| A power-net ledger | Once a look, for each net | A few sums a machine |
| Chemistry's busiest plant | Once every 250 ticks | 158 µs, measured outside the game |
| The window | Each frame, only while open | To be measured |

**A guess, not a measure** [A]: a building's systems should cost far less than a vehicle's, which carry a drivetrain, fuel feeds, oil, cab and flight.
Even so, fifty machines at a tenth of a vehicle's cost would be about 0.015 ms a tick, and at a vehicle's full cost about 0.15 ms. So the first machines
are few, and measured before any more.

### Measured today: recordings of 30 Nov to 10 Dec 2026

Read with `python scripts/perf.py` (`report`, `mod`, `compare`, `callers`) from the owner's own recordings; save PG19 for the newest, 400 mods,
two maps. A recording measures what was on screen at the time; it slows the game a little itself.

| Recording | Ticks a second | Vehicles' look (`CompTickRare`) | Vehicles' every-tick work (`CompTick`) | Vehicles' look, a tick on average |
| --- | --- | --- | --- | --- |
| 30 Nov, two maps | 35 | 190 ms in 60 s | none sampled | about 0.09 ms |
| 6 Dec, after the code was joined | 32 | 136 ms | 30 ms | about 0.07 ms |
| 10 Dec, before the living-world update | 24 | 111 ms | 42 ms | about 0.08 ms |
| 10 Dec, after it | 18 | 108 ms | 40 ms | about 0.10 ms |

- **The whole vehicle model took about 0.2 ms a tick** in the newest recording: the look 0.10, every-tick sound and lights 0.04, vehicle events
  0.04 and the hidden pipes under parked vehicles 0.04 (the last two were near nothing in the recording before). **Four times its 0.05 ms budget**,
  though only 0.7% of the game's ticking, which took 31.65 ms a tick.
- **Each vehicle's look costs about 0.7 ms** [A, worked out]: 33 of the player's vehicles and 5 of another faction's stood on the two maps (38, of
  which 35 carry our systems), each looked at once every 250 ticks. The line in [architecture](../architecture.md) is 0.1 ms for a full vehicle. The 9 Nov
  figure of 0.131 ms was from 12 full and 3 lite vehicles on an older Framework.
- **Chemistry's works have never been measured in play**: none stands in the save (PG20 holds 4 urea and no works).
- **All our mods together took 7.9% of ticking**, about 2.5 ms a tick. The largest of ours is the radio net (`RadioNet.Recompute`, relay chains), which
  rose by 0.29 ms a tick with the living-world update and its microwave links. The largest costs in the game are not ours: the game's own work (56%),
  InterRim Ballistic Missile's CIWS checking its power every tick (8.5%) and Combat Extended (6%).
- **The newest recording's longest stall, 606 ms, was the game rebuilding a power net**, 60% the game's own work and 40% Fortified Features
  Framework's, ours 0.5%. Who marked the net for rebuilding is not on the stack. **The power-net ledger (MS7) must never cause a rebuild**: it reads
  nets, and never changes what is joined to them.

**What this changes in the plan** [A]: slice 1 (the core move) should take the vehicles' look under its budget as it moves, since the look is shared by
both sides from then on: a vehicle that has not changed since its last look should cost little more than a comparison, as a cold building does.
The savings the move can make (U1 to U7: a machine at rest costs one comparison, no new objects each look, comps found once at spawn, and more) are
listed in [performance savings, round two](../tools-and-code/performance-savings.md#what-one-systems-model-would-save) (11 Dec 2026).

## An order of work

| Slice | What | Done when |
| --- | --- | --- |
| **0. Measure today** | **The vehicles: done**, from the owner's recordings to 10 Dec ([above](#measured-today-recordings-of-30-nov-to-10-dec-2026)). The plants wait for a works in play | A figure for each |
| **1. The core move** | MS1, MS2, MS3, MS9's joining, MS10's one log. No change a player can see | The vehicle and plant tests pass unchanged; `PhobosFramework.Vehicles.Rules.Tests` compiles the moved files |
| **2. The building comp** | MS4 to MS8, MS11 | One machine of ours runs on it, measured |
| **3. The first machines** | MS14 (power and the chipper), MS13 | Each measured, with a cost line here |
| **4. Reactions inside** | MS12: Chemistry's works run as one system kind; one window, log and alert | The plant tests pass unchanged |
| **5. Then decide** ([planned](#slice-5-planned-other-mods-and-the-games-buildings-slice-ms-s5-23-dec-2026)) | The owner chooses, with the figures, whether other mods' and the game's buildings follow | The owner's word |

## Slice 1, as built (Framework 0.625.0)

Built 12 Dec 2026 from the hand-off of the same day. **Nothing a player sees changes**: the vehicle tests (1,294) and the core's (2,491, the
plants' among them) pass unchanged in what they assert; the names of two joined rules changed in four test lines.

| Row | What was built | Where |
| --- | --- | --- |
| MS1 | The integrator, the parameter, part-hit and electrical rules, and one wear rule moved into the core's game-free rules. The spec (parameters, quantities, stages, flows), the running state, the context and the flow runner moved into the core's `Machines` folder, with 8 inputs, 11 conditions and 6 effects any machine has | `src/PhobosFramework/Rules/`, `src/PhobosFramework/Machines/` |
| MS2 | Every Def class, field, defName, saved key and XML class name kept. The moved classes keep the namespace `Phobos.VehicleSystems`, so the 1,046 `Class=` names in our XML read as before; `PhobosVehicleSystemDef`, `SystemState`, `SystemContext`, `VehicleSystemWorker` and the three vehicle bases are thin kinds of the shared ones. The owner's newest save (PG21) holds none of the moved classes' names, and its 774 event lines read under the same key | `Defs/SystemDefs.cs`, `Systems/SystemState.cs` |
| MS3 | `IMachineHost`: the thing, the air, quantities, a role's health and efficiency, wearing a role, a setting, figures only, the integrator's step. The vehicle comp is a host; each member answers as the comp's own did | `Machines/MachineHost.cs` |
| MS9 | `WearRule` joins `FailureRule` (breakdown odds) and `PlantWearRule` (the wear setting's factor). **Vehicles do not read the wear setting yet**: that would change what a player who switched it off sees, so it is a question for the owner (`config/decisions.json`) | `Rules/MachineRules.cs` |
| MS10 | `MachineLog`: one log with its limits (how many lines, how old, how soon the same event is one line). The vehicles' event log and the plants' log keep their own saved forms over it | `Rules/MachineLog.cs` |

**What stayed with the vehicles, and why** [A]: the message, letter, sound, sound loop and fleck effects. Each reads a vehicle's own plumbing
(the attention alert and its cooldowns, the hot-air wording, the vehicles' sound and fleck emitters). They move with slice 2, when a
building's messages and noise (MS6) give them a second side to serve.

**For a next game, and for other mods** [A]: another mod's compiled code that names a moved class finds it in `PhobosFramework.dll` now,
not `PhobosFramework.Vehicles.dll`; XML is not affected. No assembly among the 417 Workshop mods on the owner's machine names one (searched 12 Dec 2026), so no forwarding
was added.

## Slice 2, first part, as built (Framework 0.629.0)

Built 12 Dec 2026 from the hand-off of the same day. **The proof machine is the wood chipper** [O, 12 Dec 2026, by card in the session,
the agent's lean; the options were the chipper, a standby battery bank (the ledger and shedding first), or both]. Its blades dull while it
works (D'thorga Farming 0.16.0).

| Row | What was built | Where |
| --- | --- | --- |
| MS4 | `CompPhobosMachine`, a host, with `CompProperties_PhobosMachine` naming its systems and `PhobosBuildingSystemDef` (the shared spec and a builder's services) [A: the names]. A look on the building's rare tick (or once every 250 ticks by its id, for a building that ticks every tick); its readings saved under `PhobosMachine_Values`, its log under `PhobosMachine_Log`. The vehicles' rest (U1) and stage walk were lifted into the core for both: `MachineRest`, `MachineStages`, `StageBounds` | `src/PhobosFramework/Machines/` |
| MS5 | What a building reads: `Input_Worked` (the share of the time worked at, which the building's own code reports through `Worked`), `Input_PowerOn`, `Input_Fuel` (a vehicle's too since Framework 0.916.0, through the host's `FuelShare`), `When_Worked`, `When_SwitchedOn`. The room's heat is the host's air | `BuildingSchema.cs` |
| MS6, in part | `Effect_WorkSpeed` through the game's work-speed stat for work tables (`StatPart_PhobosMachine`, added by `Patches/Phobos/Framework/MachineWorkSpeed.xml`). Heat and gas are the shared `Effect_PushHeat` and `Effect_PushGas` | the same |
| MS9 | A builder's service (`MachineService`, an `IBuildingWork`): wanted past a reading's level, the way it wears; done by the builders' own jobs | `MachineService.cs` |
| MS10, in part | The building's log over `MachineLog`: stages entered and services done | `CompPhobosMachine.cs` |
| MS15, in part | The `PhobosTiming` section **machine rare tick**. The chipper's cost line waits for a recording on the owner's save | `CompPhobosMachine.cs` |

**Still to come in slice 2** [A]: setting a building's own draw or output, its noise, and its messages and letters (MS6: the message,
letter, sound and fleck effects still read the vehicles' plumbing); the power-net ledger (MS7, never a net rebuild) and shedding before
flat (MS8), which slice 3's batteries want first; the window for every machine (MS11); "Machine needs seeing to" for building machines
(MS10's alert); a part model for buildings (a building has no parts yet: a role's health reads its fallback).

**The chipper's figures** [A]: blade wear 2% an hour of chipping; dull from 60% (work at 75%), blunt from 90% (work at 50%); sharpening
from 60%, 900 work, Construction 3, no materials. The feed rollers pull fewer logs through by the same factor.

## Slice 2, second part, as built (Framework 0.631.0)

Built 12 Dec 2026 from the computers kit's hand-off, since the computers are the first machines that need these ([the computers
kit](../mail-and-data/computers-kit.md#on-the-one-systems-model-the-owners-rule-of-12-dec-2026)). **Game-free and for every building machine, never for
computers alone.** The wood chipper gains only its tab.

| Row | What was built | Where |
| --- | --- | --- |
| MS6 | **A building sets its own draw**: `drawQuantity` names a reading in watts, set on the power comp at each full look while it has power, nothing while stopped or shed. `speedQuantity` names a reading from 0 to 1 the work at it goes at, beside `Effect_WorkSpeed`. `Effect_StopMachine` stops it while its stage lasts (Severe). **Messages and letters**: `Effect_Message` and `Effect_Letter` moved into the core with their names, asking the host through `IMachineNotices` (a vehicle keeps its attention alert, hot-air words and rules' cooldowns; a building has one wording and the vehicles' cooldowns, 6 and 48 hours [A]). A unit for watts. Noise waits for the power-line adapter | `BuildingSchema.cs`, `BuildingMachineDefs.cs`, `MachineNotices.cs` |
| MS8 | **Shedding before flat, in the core**: the shared stored-charge rule for our buildings. A machine that sets its own draw and has a `shedRank` (1 first, 3 last, 0 never [A]) reads its net's batteries once a look and goes out by `ChargeReserveRule` as they fall toward a tenth of their charge [A], back once they charge; its line, the log, one message and the alert say so; the player's button keeps it on. A net with no batteries sheds nothing. It reads nets and never changes what is joined to them | `MachineShedding.cs`, `CompPhobosMachine.cs` |
| MS10 | **"Machine needs seeing to" covers every building machine**: the plants' alert names a machine while a stage stops or harms it, while a warning stage has message words (said by the alert, not as a message, as vehicles do: `MachineAttention`), or while it is shed | `Alert_PhobosPlantTrouble.cs` |
| MS11 | **A tab for every machine**, on the UI kit: a card per system (each shown reading, its stage as a pill, a graph of its last two days, kept hourly and not saved), the one thing it waits for, its parts and its log. Given to every building with the machine comp at start-up, so no Def lists it. The painted cutaway stays with the plants that bought one | `ITab_PhobosMachine.cs` |
| Parts | **Building parts by role** [A, the design]: a `MachinePart` is an item fitted (its Def, its role, its wear from 0 to 1); the host's role questions read them (health is one less its wear, efficiency its share given, wear to a role goes to its most worn part). Which items fit, how many of a role and why one is refused is a kit's own, `IMachinePartKit`, answered by a system's worker. Orders to fit or take out are builders' work (`MachinePartWork`): an item's wear rides in its hit points both ways, and a part worn through is thrown away. Saved under `PhobosMachine_Parts` and `PhobosMachine_PartWork`. A generic parts window (`Dialog_PhobosMachineParts`): totals, slots as tiles, the stores' parts with a refusal beside each button. Drawn afresh in Framework 0.910.0, with the Machine tab ([as built](../archive/ui-kit-2026-12-06.md#one-machines-screen-framework-09100-27-dec-2026)) | `MachineParts.cs`, `Dialog_PhobosMachineParts.cs` |

**Not built, and why** [A]: the power-net ledger (MS7), built since in Framework 0.722.0 (slice 3). Noise into machine-noise's layers waits for its first building, the power-line
adapter. The sound and fleck effects stay with the vehicles until a building needs them.

## Slice 3, first part, as built (Framework 0.722.0)

Built 15 Dec 2026 with [walk-in machines' step 2](../archive/walk-in-machines.md#step-2-as-built-framework-07220): the power-net ledger and the first
power machine, the generator hall. Every figure is [A].

| Row | What was built | Where |
| --- | --- | --- |
| MS7 | **The power-net ledger**: each net's supply, draw, stored charge and batteries summed once and kept for a look (250 ticks), in a weak table by net, so a net the game rebuilds is simply summed afresh. It reads only the net's own lists of power comps and batteries and never touches a connection, **so it never causes a net rebuild**. Shedding (MS8) reads it in place of its own sum. Its time is the `PhobosTiming` section **power-net ledger**. The game-free part is `PowerLedgerRule` (a net's sums; the share of its supply in use: all of it while batteries have room to fill, else draw over supply) | `Machines/PowerNetLedger.cs`, `Rules/PowerLedgerRule.cs` |
| MS6, output | **A building gives power**: `outputWatts` on the machine with the power comp `CompPowerPlantPhobosMachine`, whose output is the rated watts by `Effect_PowerOutput`'s factors, nothing while stopped or switched off. `Input_Generating` (its output share) and `Input_NetLoad` (the ledger's share in use) let its systems wear and heat by work. Its fuel is burned at its looks by `FuelEnergyRule.BurnShare`: the idle share (`idleBurnShare`, 0.3) plus the rest by load | `Machines/CompPhobosMachine.Generator.cs`, `BuildingSchema.cs` |
| MS14, in part | **The generator hall** in two sizes, the first power machine | `Mods/VehicleFramework/Common/Defs/Phobos/Framework/GeneratorHall.xml` (with Vehicle Framework only, since Framework 0.954.0) |

**One part-load line, and the generator sets on the ledger (Framework 0.722.1)** [owner's ask, 16 Dec 2026: "Can we also apply that to our
vehicle sim code, thereby genericizing the former?"]. The vehicles already burned by load before the hall did: the generator set from idle to
full (`GeneratorRule`), and the drivetrain on a Willans line for pistons and an idle floor for turbines. What was not shared was the line itself,
written seven times (the hall's burn, the generator set's twice, a turbine's fuel, the drivetrain's turbine branch, the oil heat of an engine
with no coolant, the heat shimmer behind an engine). It is now one game-free rule in the core, `PartLoadRule` (`Share`: an idle share and the
rest by load, up to a top rating; `Between`: a figure written by its two ends), and the code guard `part-load-line` refuses a new copy. Every
figure and every result is as before (the rules' tests unchanged). **The generator set reads the power-net ledger** in place of its own pass over
its net: what its net wants of it is the draw less every other source's supply (`PowerLedgerRule.NeedFromOthers`), and whether its batteries
have room is the ledger's (a bank counts as full from 99.9%, where the set's own pass waited for exactly full).

**Still to come in slice 3** [A]: the radioisotope generators and standby batteries on the ledger; a cost line for the ledger from a
recording on the owner's save (MS15).

## The audit of 18 Dec 2026

The owner asked whether the move to one model was ever finished: "I'm not sure if the migration was ever fully carried out either." **It was not.**
Vehicles run on the shared core, and three kinds of building have joined. This is every machine of ours, found by reading every building Def in
`mods/` for power, fuel, heat or a comp of ours [code].

### Where it stands

| Piece | State |
| --- | --- |
| Core, host, building comp, parts, shedding, tab, alert (slices 1 and 2) | **Built** |
| Power-net ledger, generator hall (slice 3) | **Built** |
| Radioisotope generators and standby batteries (slice 3, MS14) | **Not moved** |
| One upgrade vocabulary, two thin Defs (the owner's card of 12 Dec 2026) | **Not built**: a building upgrade has only named grants and figures, and nothing in `Machines/` reads an upgrade, so fitting one cannot change a machine's systems |
| Sound, sound loop and fleck effects; noise (MS6) | **Vehicle-only** |
| Reactions as one system kind (slice 4, MS12) | **Not moved** on 18 Dec: plants kept their own comp, log, window and mending. **Built in Framework 0.812.0** ([step 3](#step-3-as-built)): one log, alert and mending rule; the comp and painted window stay |
| Cost figures (slice 0's plants, MS15) | **Vehicles: measured, the look alone nearly twice the budget** ([below](#what-it-costs-now)). Plants at rest: a first figure. Buildings: none yet |
| Hydraulics, set-up, operator work | **Vehicle-only** |

### Each machine's verdict [A]

**Joins** means it gains something a player can see. **After measuring** means it probably does, and its cost must be known first. **Stays** means joining would
add cost and nothing else. The last column is the [look ahead](#looking-a-few-generations-ahead).

| Machines | Today | Verdict | A later generation |
| --- | --- | --- | --- |
| Wood chipper, computers (all kinds), generator halls | On the model | **Done** | – |
| Radioisotope generators (4) | Own comp | **Joins** (step 2): slow decline, heat, one line with the net | A reactor of another mod's stays theirs |
| Standby batteries on stations | Own comp | **Joins** (step 2): ageing, cold, shedding in one place | Lithium banks fit as a second body |
| Chemistry's machines and tanks (13, with the silo's and hall's tanks by patch) | `CompPhobosPlant` | **Joins as slice 4** (step 3) | Any new plant arrives already on it |
| Dry dock gate and its pumps | Own comp | **Joins once hydraulics are shared** (step 1's first building) | A lock or lift uses the same |
| Submarine air and water machines (7) | `CompPhobosAirPlant` beside the model | **Joins before they get wear**, so it is never written twice | The strategic submarine needs it |
| Fuel pump, depot bay, tuning rig | Own comps | **Joins** when next touched: pump wear, hoses | Chargers for electric machines |
| Pulp vat, stencil duplicator (motors by upgrade), rotary press | On the model | **Done** ([step 5](#step-5-the-candidates-slice-ms-s8-24-dec-2026)) | – |
| Line transformers | On the model beside their own comp | **Done** (step 5) | An oil cooler as an upgrade |
| Oxygen concentrator, electrolyser, liquid oxygen store, ventilator, hyperbaric chamber, anaesthesia machine | Own comps | **After measuring**. Filters and compressors wear; **a patient's machine warns long before it slows, and is never stopped by wear** | – |
| Heavy amplifier, jammers, ELF and VLF transmitters | On the model beside their own comps | **Done** (step 5): heat by power sent. The smaller amplifiers stay as they are [O] | Solid-state sets only change figures |
| Radars, fire control, launchers, silos, steered dishes and beams, great telescopes | Own comps | **After measuring, last**: turning gear and cooling | – |
| Radio stations' sets, data switch, consoles | Own comps | **Stays**: nothing wears, heats or fills that a player would act on | Only if a set gains a part that can fail |
| Grain silo, harbour board, gas alarm, burn unit bed, nebuliser, oxygen stand and trolley, camp heaters and lanterns, parts and coating benches | Plain | **Stays** | – |

### What it costs now

From the owner's recordings since the one this record was planned on (`python scripts/perf.py mod "D'thorga Framework*"`, 18 Dec 2026). Each ran 60 seconds.

| Recording | Ticks a second | Vehicles' look (`CompTickRare`) | A tick on average |
| --- | --- | --- | --- |
| 10 Dec, the one planned on | 18 | 108 ms | about 0.10 ms |
| 12 Dec, two maps | 31 | 194 ms | about 0.10 ms |
| 15 Dec, two maps | 18 | 122 ms | about 0.11 ms |
| 16 Dec, the Osprey's cabin, first | 27 | 168 ms | about 0.10 ms |
| 16 Dec, the same, second | 31 | 181 ms | about 0.10 ms |
| **18 Dec, "before the new vehicle systems (with new hydraulics)"** | 31 | 159 ms | about 0.09 ms |

- **The recording of 18 Dec is the one to compare step 1 against**: the owner made it for that, on the day of this plan.
- **The look costs about what it did before the move.** The saving for a vehicle at rest (U1, U2, Framework 0.625.0, 12 Dec) does not show. Which version each recording ran, and how many
  vehicles stood on the maps, were not checked, so this says "not better", not "the saving failed".
- **A selected vehicle costs extra, apart from the look above.** In the 18 Dec recording, 85 of the 211 ms spent updating vehicles' systems came from `CanDraft` (63) and
  `JumpStartNeed` (22), nearly all of it while the frame was drawn. That they are the buttons of one selected vehicle is inferred from the callers.
- **The budget is 0.05 ms a tick for the whole vehicle model.** The look alone is nearly twice that. It is still a small part of the game's ticking, about 0.3 % of the main thread.
- **Plants have their first figure**: their resting look (`CompPhobosPlant.SteadyLook`) took 34 ms of the 18 Dec recording, about 0.02 ms a tick. No line of the building comp or the
  ledger showed, so the chipper, computers and halls were too small to see or not on the map.
- **Read our total share with care since Framework 0.725.0**: the game meter (`GameMeterMaps`) times every thing while a recording listens, and was itself about 2.0 ms a tick of
  the 18 Dec recording, 8.9% of ticking out of the 13.9% our mods show. It is out of the game when nothing records, so a player never pays it.
- **So step 1 must pay its own way**: find why the look has not fallen before four more readings go on every heavy vehicle.

#### Where the look's time goes, and what step 1 cut (18 Dec 2026)

Read from the 18 Dec recording's own call tree (`perf.py savings`, `callers CompPhobosVehicleSystems.CompTickRare`, and the recording's index read
directly for what each call spends below it). **No new recording was made**: the next one needs the owner's go.

| Inside the look (159 ms in 60 s) | Time | What it was | Step 1 |
| --- | --- | --- | --- |
| **Comms reading** (`Input_Comms` → `VehicleComms.LinkOf` → `CrossBand.ToStation`) | 45.6 ms | Every look of every vehicle with a radio walked each station's feedline again (`RadioNet.StationEndpoints`, 29.8 ms) | **Cut**: the radio net now keeps each station's ends from its own round (`RadioNet.EndpointsOf`, Radio 0.521.0), so the walk happens once a round, not once a look |
| Refreshing what each system reads (`RefreshCaches`) | 21.0 ms | The engine's sample (7.8), the loads list rebuilt (5.9) | Kept: a destroyed part drops its fittings without telling anyone, so the list is rebuilt each look |
| Part health sweep | 12.8 ms | | Kept |
| Pipes beneath a parked vehicle | 10.4 ms | | Kept |
| Noticing a stop (`Mobility.Stopped` → Vehicle Framework's stat) | 10.0 ms | Vehicle Framework's own stat lookup | Kept: another author's cost |
| Engine oil | 8.9 ms | | Kept |
| History keys | 5.2 ms | A string joined for every reading of every look | **Cut**: each key is made once and kept (Framework 0.784.0) |

- **What the cuts should save** [A, worked from the tree, not measured]: about 35 of the 159 ms, a fifth of the look. The four new hydraulic readings run only on
  machines that have hydraulics, at the same look, and a parked machine rests as before.
- **The game meter** (`GameMeterMaps`) still costs about 2 ms a tick while a recording listens, and nothing when none does. **Cut in Framework
  0.848.1** (22 Dec 2026, [round five](../tools-and-code/performance-savings.md#round-five-the-recording-of-22-dec-2026)): with one map nothing is put on each thing's tick, and with
  two or more things are timed on one tick in 7, fewer with more maps (0.848.3). Make ms-s6.2's recording with that version or newer.

#### Step 1, as built

Framework 0.784.0, D'thorga Vehicles 0.166.0, Signals and Society 0.521.0.

- **Sound, sound loop and fleck effects are the core's** (`Machines/MachineSignals.cs`): a machine says how it plays a sound or shows a sign
  (`IMachineSignals`), so a building's stage can sound or smoke as a vehicle's does. Their class names did not change, so every Def naming them reads as before.
  The colours of signs moved to the core's `PhobosMachineFxRules`. The vehicles' **Vehicle effects** setting now also sets how much a building shows; since Framework 0.785.0 a building's signs have their own
  **Fault signs on buildings** instead (the owner's card `wm-effects-setting-buildings`).
- **Hydraulics are one body** (`Common/Defs/Phobos/Framework/Hydraulics.xml`), inherited by the vehicles' `PhobosVehicleSystem_Hydraulics` and the dry dock
  gate's `PhobosVehicles_DockGateHydraulics`. **The first build proved it**: the game read both. The kit's Def check still takes a parent to be of the same
  kind, so `config/def-check.json` accepts that one finding, with why.
- **One question for power to work** (`MachineWorkPower.Of`): the Talus, the Kelly and the Datum's boom and the dock gate ask it in place of reading
  hydraulic supply. It is the supply, less for hot oil or a blocked filter.
- **Wearing tools** (`Rules/ToolWearRule.cs`) and **the balance rule** (`Rules/BalanceRule.cs`) are game-free rules with tests. The Kelly's drill bit wears by
  the first, its figure kept; nothing reads the second yet.
- **Saved names**: none renamed. The three hydraulic readings keep their names; the three new ones start in good order on an old machine.

#### Step 2, as built

Framework 0.795.0, Signals and Society 0.523.0; slice `ms-s3.2`.

- **Radioisotope generators** (`Radioisotope.xml`, the four through their shared parent): one system, *fuel and output*, reads fuel left
  (`Input_RadioisotopeLeft`), what it gives (`Input_Generating`), the net's use of it (`Input_NetLoad`) and the room's air. The machine's
  generator half now reads any `CompPowerPlant` through the power-net ledger, not only our generators (`GivesPower`, `RatedWatts`), so the
  inspect text's power line is the machine's one line, and the plant's own is left out. **Slow decline is the comp's own figure, read, not
  modelled twice.** **A hot room lowers its output a little** (Framework 0.797.0; the owner's card `ms-rtg-hot-room`, [below](#answered-on-the-decisions-page)):
  `RadioisotopeRule.RoomShare`, the gap between a hot side of 550 °C [A, about the MMRTG's] and the room, over the gap in a 21 °C room, held
  between 50% and 115%. About 7% less at 60 °C, 4% more at 0 °C; the inspect text says so from one per cent. Packed or carried it gives its rating.
- **Standby batteries** (`StandbyBattery.xml`): one system on the three stations (base station, terminal, HF station), reading charge, what it
  holds of new, frost, cracking and the cell's watts (`Input_StandbyBattery`). Ageing and cold stay `StorageBatteryRule`'s; **shedding is now
  `ChargeReserveRule`'s**, with one rank (`SteadySourceRule.CutOutDepth`): cut out at the chemistry's cut-off, back once past its restart share.
  A station with no battery fitted shows no card (`MachineSystemWorker.Shown`).
- **Upgrades that move a machine's parameters** use the fittings' words: `ParameterFactorSpec` and `ParameterFloorSpec` moved into the core
  (namespace kept), their sums are `Rules/ParameterFitRule.cs`, shared by vehicle fittings and `PhobosBuildingUpgradeDef`'s new
  `parameterFactors` and `parameterFloors`. A building reads them through `MachineContext.Parameter`; heat figures read through it too. The
  Machine tab names what moved under each card. **The first is the halls' two-speed radiator fan** (`hallRadiatorRate` 1.35) [A; the owner kept
  it as built, card `ms-radiator-fan`]: the coolant settles about 44 °C above the room at full load, not 60.
- **Saved names**: none renamed. A standby battery's `PhobosStandbyBattery_Recovering` is read once and written as
  `PhobosStandbyBattery_ShedDepth`. The upgrade tables are worked out again after a load, never saved.
- **Cost to run, by the radio's rules**: one look every 250 ticks for each station or radioisotope generator, and an unchanged one rests
  (`MachineRest`), as every building machine does; no tick of its own was added. A recording is still to measure it (step 4).

#### Step 3, as built

Framework 0.812.0; slice `ms-s4`, row MS12. Built on the owner's go of 18 Dec 2026, once the owner said on 20 Dec 2026 that the tank farm had
settled. Chemistry's works (`CompPhobosPlant`: the 13 machines and tanks, with the silo's and the generator hall's tanks by patch) are now **one
kind of building machine** beside the machines on the stock-and-flow model.

| Piece | What was built | Where |
| --- | --- | --- |
| **One kind** | `IBuildingMachine`: what the rest of the game asks of any building machine (its building, what needs seeing to, what its own log lines say). `CompPhobosMachine` and `CompPhobosPlant` both fill it and are kept in one map registry | `Machines/BuildingMachines.cs` |
| **One log** | A works keeps `MachineLog<MachineLine>`, the machine log's own line type, its lines marked with the system `PhobosPlant`. **A building with both** (a generator hall with an asphalt day tank) **has one log**: the works writes to the machine's, and the window and the Machine tab both show all of it. A works alone keeps its own 40 lines, every one, as before. One function says any line (`MachineLogWords.Of(building, line)`): each kind says its own, the stock-and-flow model last | `Plants/CompPhobosPlant.cs`, `Machines/BuildingMachines.cs` |
| **One alert** | "Machine needs seeing to" walks the one registry, not two lists. **The home's reports from afar** (ML19) now tell of any building machine of ours, as the alert names them, not only the works | `Machines/Alert_PhobosPlantTrouble.cs`, `Machines/PlantNews.cs` (the core's again since 0.994.0) |
| **One mending rule** | `MendRule` (game-free, the plants' rule of 0.426.0 made the one rule): what comes next (asked first, then the most worn below the level kept, a hot part passed over) and what it takes. A machine's service is a job "changed whole", so it takes its full cost and work and the first wanted in Def order comes next, **every figure as before**. `MendWork` is the builders' side both share (materials brought, work done, put down when stopped). `PlantMendRule` keeps its name over it | `Rules/MendRule.cs`, `Machines/BuildingMachines.cs`, `Machines/MachineService.cs`, `Plants/PlantMending.cs` |
| **The painted cutaway stays** | The works' window, porthole and sums (`PlantRun`, `ProcessPlant`) are unchanged | `Plants/` |

- **Saved names**: none renamed. A works' log was saved as text lines under `PhobosPlant_log`; that key is read once, its lines put into the
  one log by time, and from the next save the log is written where a machine's is, `PhobosMachine_Log` (by the machine, where the building has
  one). A mended or tended part's line becomes a service line; a stage's line keeps its stage. The mending keys (`PhobosPlant_mending`,
  `PhobosPlant_mendingWork`, `PhobosPlant_mendingBrought`) and a service's (`workDone`, `delivered`) are written as before.
- **Checked on a read-only copy of the owner's PG6** (20 Dec 2026, `query-save.py`): 49 works hold `PhobosPlant_log` in the form
  `tick key stage`, newest first, the form `PlantLog.Read` already reads; 16 machines hold `PhobosMachine_Log`. That save has no generator hall,
  so no building there carries both.
- **What the plant tests say**: they pass unchanged; `MendRuleTests` holds the one rule to the plants' answers and to a service's.
- **Cost to run**: nothing new runs at a look. A works' resting look (`SteadyLook`, about 0.02 ms a tick on 20 Dec) does the same work; a log
  line is still one append, on an event. The alert walks one list of the same machines, every 250 ticks as before.
- **What was not one yet** [A]: a works' readings were not quantities of the stock-and-flow model, so its stages carried no effects and it had
  no Machine tab. The owner answered the card `ms-plant-readings-as-quantities` "Move them now" (20 Dec 2026): [built in Framework
  0.831.0](#readings-as-quantities-as-built).
  **A next game would need**: its own works and machines to fill `IBuildingMachine`; `MendRule` and `MachineLog` are game-free already.

#### Readings as quantities, as built

Framework 0.831.0, on the owner's card `ms-plant-readings-as-quantities` ("Move them now", 20 Dec 2026). A works' readings are now quantities of
the shared model, so their stages are the model's and may carry its effects, and every works with readings has a Machine tab.

| Piece | What was built | Where |
| --- | --- | --- |
| **One system from the readings** | `PhobosPlantReadingsSystemDef`, made at start-up for each plant Def with readings (defName `PhobosPlantReadings_` and the plant's): a quantity for each reading, in order, with its stages (from, to, label; a Watch or Trouble stage is notable) and the effects the plant Def names. Not integrated and not saved: `PlantReadingsWorker` sets each quantity to its reading at every look | `Plants/PlantMachines.cs` |
| **A machine comp on every works** | `PlantMachines.Join`, run before the Machine tab is given out: a works with no machine comp gets one of its own, looked at by the works at the end of its look (`lookedBySibling`, `LookFor`), so no tick is added. A building that has one (a generator hall with a day tank) takes the system on it, and the hall looks at itself as before; the day tank wakes it from rest when a reading moves (`Wake`) | `Plants/PlantMachines.cs`, `Machines/CompPhobosMachine.cs` |
| **Stage effects in XML** | A reading stage takes a `key` (game-free, in `ReadingStage`); `stageEffects` on the plant Def names a reading and a stage key with any of the model's effects, checked at start-up. **A stop** (`Effect_StopMachine`) runs the works as without power and asks for none while it lasts [A: what a stop means for a works]; **a slowdown** reaches bills at the building by the model's stat part, as at any machine | `Plants/PlantDefs.cs`, `Rules/PlantSpec.cs` |
| **What a worker may say for itself** | `Ready` (no stages before the works' first look, then taken quietly, so a load writes no line and sends no message), `Words` (the works' own reading words on the tab), `History` and `KeepsOwnHistory`, `StageChanged` (the works writes its own log line and trip sound) | `Machines/MachineSystemDef.cs` |

- **Owner's choice: the graphs stay the works'** (card `ms-plant-graphs-stay`, answered "Keep the works' own graphs", 20 Dec 2026). The first
  card's option said the graphs would move to the machine's saved graphs, read once from the old keys. Built, they stay the works' own
  (a sample a look, 480 over two days, saved under `PhobosPlant_history_`), and the machine shows them through its worker: the painted window
  keeps its detail, the machine keeps no second, hourly set, and no conversion is needed. Nothing in the code changed for the answer.
- **Saved names**: none renamed, and nothing new saved for the readings. A lone works' log was already saved under `PhobosMachine_Log`; the
  machine comp now writes it there, so an older save reads as it did. **What changes** [A]: a lone works' log takes the machine log's rule that
  the same line again within an hour is kept as one.
- **What it lets the player do**: read a works' readings, stages and graphs on its Machine tab beside the painted window. **What it stops
  them doing**: nothing yet; no shipped stage carries an effect. **How it changes their play**: not at all until a works' Def gives a stage
  an effect. **What outside notices**: "Machine needs seeing to" says a stage's message words, and the reports from afar follow the alert, once a
  stage carries them. Nothing else, by choice, until then.
- **Cost to run** [A, not measured]: a lone works' look now ends with its machine's look, which rests while the readings hold still; a full one
  copies the readings and walks their stages, a few microseconds a works at the most. A recording with works running is still to measure it
  (slice `ms-s6`).
- **Stage bounds** [A]: a stage's bounds are read as the model's (single precision), so a reading exactly on a bound such as 0.1 kg may fall on
  the other side of it from before. Readings move continuously, so this is a hair's width at most.
- **Which works should carry which effects** is left to the designs of each works, one card each where the owner wants one.

#### The recording of 20 Dec 2026, after steps 1 and 2

The owner's recording "Requested by the Excavator design record before further progress is made" (20 Dec 2026 05:34, 60 s, 29 ticks a second,
save PG5, one map, Framework 0.804.1 installed), read against the 18 Dec one (31 ticks a second) with `perf.py mod` and `callers`. Each figure is ms on
the main thread over the 60 s. **No new code ran for this reading.**

| Line | 18 Dec | 20 Dec | Reading |
| --- | --- | --- | --- |
| **Vehicles' look** (`CompTickRare`) | 159 | 152 | **Flat**, about 0.087 ms a tick, still nearly twice the 0.05 ms budget. The comms cut (`Input_Comms`, 49 to 36) paid for the hydraulics and tracks readings added since, and no more |
| **Cold-start alert** (`Alert_PhobosColdStart.Collect`) | none | 192 | The map was cold this time. The alert had no recheck interval, so at every report it asked every parked vehicle `CanDraft`, which brings the vehicle's systems up to date. **Fixed in Framework 0.804.6**: once a rare tick, as the other vehicle alerts |
| `CanDraft` | 63 | 191 | Nearly all of it the cold-start alert (above), in the alerts column |
| `UpdateNow` | 211 | 325 | 191 of it from the alert; the rest the selected vehicle's buttons, as on 18 Dec |
| The core's systems advancing (`MachineSystemWorker.Advance`) | 84 | 103 | Vehicles and buildings together; this recording does not part them |
| Standby power's look (`MapComponent_PhobosStandby`; first read here as the standby batteries) | 65 | 86 | **Read again below** ([Standby power's look, read again](#standby-powers-look-read-again)): `Settle` and `SetInUse` run inside the look, so the first reading's "65 + 46" and "86 + 87" counted them twice. This is standby *power* (idle draw), not the batteries step 2 aged, which show no line of their own. The rise was the testing notes; Framework 0.804.7 cut a fifth |
| Chemistry's plants at rest (`SteadyLook`) | 34 | 37 | Flat; a works was running (`ProcessPlant` shows, 23 ms) |
| The Fossor | none | about 9 | Its arm drawn and turned (`CompPhobosToolArm`); **no digging or quarrying line**, so it stood idle |
| Chipper, computers, generator halls, radioisotope generators | none seen | none seen | Too small to show, or not on this map |
| The game meter (`GameMeterMaps`, mostly `Stopwatch`) | about 3,100 | about 3,700 | Only while a recording listens; players never pay it. Read our total share without it. Cut in Framework 0.848.1 |

- **What this settles**: the new working-machine readings cost no more than the cut that went in before them, and the one regression found was an old
  alert meeting a cold map.
- **What it leaves for step 4**: a Fossor at work (digging or quarrying), the chipper, a running computer and a generator hall still have no line. The
  next recording wants those working, on a cold map too, to see the alert's fix.

#### Standby power's look, read again

The same two recordings (18 and 20 Dec 2026), read with `perf.py savings`, `mod` and `callers` for the "standby batteries" row above. **No new
code ran for this reading**; the cut it led to is Framework 0.804.7. Figures are ms on the main thread over the 60 s.

- **The row was two mistakes.** `CompPhobosStandby.Settle` (46) runs inside `MapComponent_PhobosStandby.MapComponentTick` (86), and `SetInUse` (41)
  inside `Settle`, so the whole cost is **86 ms, about 0.05 ms a tick** (`savings`: 0.037 ms a tick of ticking), not 173. And the look is standby
  *power*, the idle draw of lights, benches, basins and doors (`Power/MapComponent_PhobosStandby.cs`). **The standby batteries** step 2 gave
  ageing and cold (`CompPhobosStandbyBattery`, `StandbyBatteryWorker`) **show no line of their own in either recording**: they advance inside the
  machine model's shared `MachineSystemWorker.Advance`, and are too small to show there.

| Where the 86 ms went (20 Dec) | 18 Dec | 20 Dec | What it is | What was done |
| --- | --- | --- | --- | --- |
| `Seen.Note` from `SetInUse` | about 2 | **21** | A file line for each building's first wake and first idle of the session, with "Note what is seen in play" on (a testing setting, off by default) | **Kept**: the whole rise from 18 Dec; once a building, so it falls away as a session runs. A line in `config/performance-notes.json` |
| Relighting a switched light (`CompGlower.UpdateLit`, the glow grid, `MapMeshDirty`, TD Enhancement Pack's and Endless Horizon's patches) | about 8 | about 15 | What a light going dark or lighting again is, and only when one switches | **Kept**, the same line |
| Each hydroponics basin's `PlantsOnMe` | 18 | 18 | Once a second every basin walked every cell through the game's iterator, to learn whether anything grows | **Cut** (Framework 0.804.7): the plant found is remembered, and while it still stands on the basin the answer holds in one check; the cells are walked again, directly and stopping at the first plant, only once it has gone |
| The look itself, rooms for lights, facilities, the draw rule | about 37 | about 32 | People walked once a second; each building's want and draw | Left: no one part over 7 ms |

- **What the cut should save**: up to the 18 ms, less a check a basin; nothing changes in play, since a basin with a plant on it is in use
  either way. **A recording after Framework 0.804.7 checks it**, alongside step 4's next one.

### The finishing plan (18 Dec 2026)

The owner, the same day: "You know me, I always go all-in where it's reasonable". **All-in where reasonable still leaves the last two rows out** [A].

| Step | What | Waits for | Done when |
| --- | --- | --- | --- |
| **1. What the excavator needs** (**built**, Framework 0.784.0: [as built](#step-1-as-built)) | **The look's cost first** ([above](#what-it-costs-now)); then sound, sound loop and fleck effects into the core; hydraulics as [one body for both sides](../archive/vehicle-working-machines.md#one-body-two-kinds-of-machine); wearing tools; the balance rule; one question for *power to work* in place of reading hydraulic supply | Nothing | Talus, Kelly and Datum work as before on the shared body, and one building (the dock gate) carries it too |
| **2. Finish slice 3** (**built**, Framework 0.795.0: [as built](#step-2-as-built)) | Radioisotope generators, standby batteries; **building upgrades that can change a machine's parameters**, by the words fittings already use, every saved name kept | Nothing; the upgrade part helps every later row | An upgrade moves a reading on a building's Machine tab |
| **3. Slice 4** (**built**, Framework 0.812.0: [as built](#step-3-as-built)) | Plants as one kind of system: one log, one alert, one mending rule; the painted cutaway stays | Nothing: the owner said on 20 Dec 2026 that the tank farm has settled | The plant tests pass unchanged, and a save from before loads the same |
| **4. Measure** (**planned**, slice ms-s6: [step 4 planned](#step-4-planned-a-cost-line-for-each-kind-of-machine-slice-ms-s6-20-dec-2026)) | A cost line for each kind of machine. **The starting recording is made** (18 Dec 2026); the kinds it lacks need another | The owner's go, for the timing labels and for each new recording | Figures in this record |
| **5. The candidates** | The "after measuring" rows, in their order above, radio last | Step 4 | Each has a cost line, or a reason it was dropped |

- **The excavator waits for step 1 only.** Steps 2 and 3 can run beside it in other sessions.
- **Step 4 may come first at any time**, and the sooner the better. The next recording wants a chipper at work, a running computer and a generator hall on the map, and a Chemistry works
  at work, since those are the kinds with no figure.
- **Each step moves its own saved names carefully**: read the old key, write the new place, never drop a reading.

### Step 4 planned: a cost line for each kind of machine (slice ms-s6, 20 Dec 2026)

Planned from the handoff of 20 Dec 2026 (the slice is `ms-s6` in `config/designs/ms.json`). It carries out MS15. **Its first piece is built**
(ms-s6.1, Framework 0.841.0 with phobos-modkit 1.297.0: [as built](#step-4-first-piece-as-built-framework-08410)), on the owner's go of 20 Dec
2026; **its second, the cost lines, waits for the owner's timing run on their save**. The owner answered its three cards the same day, each as the
agent leaned: **a kind word, the Def's name when there is none** (`ms-s6-parting`), **one dev-action click** (`ms-s6-report`), and **timing in
their play, with one recording beside it** (`ms-s6-reading`).

**Why a recording alone cannot give the lines** [code]: the profiler `perf.py` samples stacks, and every building machine runs the same code
(`CompPhobosMachine.Look`, then `MachineSystemWorker.Advance`). A chipper, a computer and a generator hall differ only in their Def, which no stack shows,
so the 20 Dec recording could say "vehicles and buildings together" and no more. The game's own timing, `PhobosTiming`, can part them, but today it has
one label for every building machine ("machine rare tick") and none at all for Chemistry's works, the submarine's air plant or the Fossor's digging.

**What already has a timing section** [code, 20 Dec 2026]: "machine rare tick" (every building machine's look), "power-net ledger", "computer jobs",
"data network", "data store", "radio net", and the vehicles' own ("vehicle rare tick / full", "/ lite", "/ in flight", "vehicle pipes" and others).
The only way to read them is the Vehicle Framework's dev action "Vehicle systems: timing report", which writes them to the log.

| Piece | What it does | Where |
| --- | --- | --- |
| **MS15a. A label for each kind** | The building comp's look is timed under "machine look / " and the machine's kind, worked out once when it spawns, so no text is made at a look. Which kind is the card `ms-s6-parting` | `CompPhobosMachine.cs`, `BuildingMachineDefs.cs` |
| **MS15b. The sections still missing** | "plant look" around Chemistry's works (`CompPhobosPlant`, resting and working apart: "plant look / at rest", "/ working"), "air plant" around the submarine's air and water machines, "digging" around the Fossor's dig and quarry steps, "standby power" around its look | `Plants/`, `CompPhobosAirPlant.cs`, `Digging.cs`, `Power/` |
| **MS15c. How long, and how many** | The timing remembers the game tick it was reset at, and the report states the ticks it covers and how many machines of each kind stood on the maps, so a line reads as **ms a tick for the kind, and µs a look for one machine** | `Debug/PhobosTiming.cs` |
| **MS15d. One report in the Framework** | A Framework dev action, "Machines: timing report" (and "Machines: reset timing"), so buildings are measured without the Vehicle Framework; the vehicles' report keeps its name and adds its vehicle counts. How the block leaves the game is the card `ms-s6-report` | `Debug/` |
| **MS15e. A tool reads it** | A shared tool in phobos-modkit reads the timing block from the owner's log into a table, a line a kind, against the 0.05 ms budget lines; game-free, since any game of ours that prints the same block can use it. **It goes to phobos-modkit first** (the rule for shared tools) | phobos-modkit; `scripts/AGENTS.md`'s table |
| **MS15f. The cost lines here** | A table in this record, a line for each kind (vehicles full, lite and in flight; chipper; computers; generator hall; radioisotope generator; standby batteries; standby power; works at rest and working; air plant; Fossor digging; the ledger; data network and store), with the save, the version and the count of each | This record |

- **Cost of the timing itself** [code]: nothing for a player. `PhobosTiming.Measure` is an empty struct unless dev mode is on, so every new label costs one
  bool test outside dev mode, as the existing ones do. In dev mode, a dictionary lookup and a few additions a look.
- **What changes in play**: nothing. No setting is added, removed or given a new default. No saved name changes, and nothing new is saved (the timing
  is never saved).
- **What the owner does** (the card `ms-s6-reading` says how): with dev mode on, play the save with the kinds working, then one dev action click. **No
  timing figure needs anything attached to the game**; only a `perf.py` recording does, and that is asked for first, as always.
- **The scene each figure wants** [from the recordings of 18 and 20 Dec 2026]: the chipper chipping, a computer running a job, a generator hall giving
  power, a Chemistry works at work and at rest, the Fossor digging or quarrying, a cold map (to see Framework 0.804.6's fix to the cold-start alert),
  and a recording after Framework 0.804.7 (the basins' cut). A kind not on the save gets "not on the map", never a guessed figure.
- **The cost limit** comes after, as the owner chose on 12 Dec 2026 ("Measure first, set it after"): once the lines are in, a card offers a limit with
  the figures beside it. **Slices ms-s5 and ms-s8 wait for those lines.**
- **What a next game would need**: the timing block's shape (a label, total ms, calls, average and worst) and the tool are game-free; each game names its
  own labels and writes the block its own way.

#### Step 4, first piece, as built (Framework 0.841.0)

What differs from the plan above, and what the owner needs for the timing run. [code] unless marked.

- **The labels**: "machine look / " and the kind (`costKind` in a machine's Def, else its defName); "plant look / at rest" and "plant look / working",
  by how a works stood as its look began; "air plant count" (the sealed air plants have no tick of their own: their one piece of work is the
  map's air budget recounted when its cache is stale, `SealedAir.Count`); "standby power" (the whole sweep, after its due check); "digging" (a
  working machine's turn and digs while in its digging phase, `CompPhobosDigRun`); the vehicles' "vehicle rare tick / full" and "/ lite" as before.
  **"machine rare tick" is gone**: every building machine's look is now under its own kind.
- **Kind words given** [A]: "generator hall" (the small and large halls together) and "radioisotope generator" (all four sizes). The chipper and the
  dock gate are one Def each, so their defName is their line, and the desktop and the server rack keep a line each, as the computers kit asked (CK23).
  No other mod's Defs changed.
- **Nested sections**: a works' machine runs inside its plant look, so "plant look" includes that "machine look / ..." line; the kit's tool says
  that a section inside another counts in both.
- **Counted, as the report is written** [A]: building machines by label, works at rest or at work as they stand at that moment, the buildings
  standby power looks after, spawned vehicles by detail tier, and working machines in their digging phase. The air plants' recount is once a map, so
  it has no count. A count is a snapshot; a kind that came and went during the run is counted as it stands at the click.
- **The report**: "Machines: timing report" and "Machines: reset timing" in the debug menu's D'thorga section (Framework, needing no Vehicle
  Framework); the vehicles' "Vehicle systems: timing report" writes the same block with its tier line after it. The block's first line gives the
  game ticks since the first timed work after a reset. Its figures are written the same whatever the computer's number format.
- **Reading it**: `python -m phobos_modkit timing read --game-log rimworld` (from `external/phobos-modkit/python`) shows the newest block as a table,
  ms a tick for each section and for one thing; `--budget 0.05` marks what is over the vehicle model's budget. It reads Player.log only.
- **The timing run** (piece 2, the owner's): **dev mode on**, play the save with as many kinds working as there are (the chipper chipping, a computer on
  a job, a generator hall giving power, a Chemistry works at work, the Fossor digging, a cold map); click **"Machines: reset timing"** at the start
  and **"Machines: timing report"** after an in-game day or so; and once, a 60 s `perf.py` recording beside it, asked for first.
- **Cost** [code]: outside dev mode, each new section is one bool test, as before; a machine's label is made once. Nothing is saved.

#### Step 4, second piece: what the recordings of 22 Dec 2026 say

**The cost line for each kind is still not measured.** The slice (ms-s6.2) waits for the timing run. This is what the recordings already made can
say, read on 23 Dec 2026 with `perf.py mod` and `callers`, `timing read` and `query-save.py things`. No code ran for it.

- **The recording half of the wait is partly met.** Three recordings of 22 Dec (11:44, 13:09 and 14:14) ran Framework 0.848.3, so the
  meter's own weight is out of them: `GameMeterMaps.Add` fell from 2,869 ms at 10:15 (Framework 0.845.0) to 129, 80 and 91 ms.
- **The timing half is not.** Neither `Player.log` nor `Player-prev.log` holds a timing block, and dev mode was off in `Prefs.xml` when this was read. **With
  dev mode off nothing is timed**, however long the game runs.

Figures are µs a tick on the main thread, so recordings at different speeds compare; the ms over the 60 s are in brackets.

| Line | 10:15 (28 ticks a second) | 11:44 (31) | 13:09 (18) | 14:14 (15) |
| --- | --- | --- | --- | --- |
| Vehicles' look (`CompTickRare`), all of them | 82 (138) | 80 (149) | 88 (93) | 94 (85) |
| Standby power (`MapComponent_PhobosStandby`) | 34 (58) | 59 (110) | 44 (46) | 53 (48) |
| Chemistry's works (`CompPhobosPlant.SteadyLook`), all of them | 25 (43) | 24 (44) | 26 (28) | 30 (27) |
| **Every other building machine together** (`CompPhobosMachine`'s `CompTick` and `CompTickRare`) | under 1 (1) | about 3 (6) | about 3 (3) | about 10 (9) |
| Power-net ledger, a working machine digging | not seen | not seen | not seen | not seen |

**How many stood on the map**, from the saves (PG5, saved 10:01 before the first recording; PG7, saved 21:35 after the last, so the counts at the
recordings lie between):

| Kind | PG5 | PG7 |
| --- | --- | --- |
| Chemistry's works, the launch silos' tanks included | 49 | 56 |
| Radio stations with standby batteries (base station 2, HF station 5, terminal 6) | 13 | 13 |
| Radioisotope generators | 3 | 11 |
| Wood chippers | 3 | 3 |
| Computers, server racks, generator halls, dry dock gates | none | none |

- **One works costs about 105 to 150 µs a look** [worked out: the line's µs a tick, times 250 ticks between looks, over 49 to 56 works], at rest and
  at work mixed. That fits the 158 µs measured outside the game for the busiest plant. All of them together take about half of the 0.05 ms a tick
  the vehicles' budget allows.
- **The 19 to 27 other building machines took at most about 10 µs a tick together**, so at most about half a µs a tick for one. **Read this as a ceiling,
  not a cost**: it rests on 1 to 9 ms of samples a recording, too few to say more.
- **Vehicles are flat** at 80 to 94 µs a tick, still nearly twice the budget.
- **The basins' cut shows** (Framework 0.804.7): `PlantsOnMe`, 18 ms in both earlier recordings, is in none of these four.
- **Half of standby power's 110 ms at 11:44** (54 ms) is the testing notes (`Seen.Note`), written as each building first wakes or idles in a session.
- **The cold-start alert shows in none of the four**, against 192 ms on 20 Dec. That fits Framework 0.804.6's fix, but how cold the map was
  is not known, so it is not proof.
- **Found beside it: a selected caravan's jump-start button.** While a caravan of vehicles is selected on the world map, `JumpStarts.CaravanGizmo`
  brings its vehicles' systems up to date each time the buttons are drawn: 365 ms at 13:09, about 1 ms a frame, and 231 ms at 10:15. It is more than every
  vehicle's own look in the same minute. Not changed here; proposed as work of its own.

**What these figures cannot say**: a cost for any one kind of building machine (a stack does not show the Def); a works at rest apart from one at work;
a chipper chipping (nothing shows whether one was); a digging Fossor; a computer or a generator hall, which the save does not have; or what
another mod's building would cost on the model, since it would carry systems of its own.

**What the timing run needs, as the save stands** (PG7): dev mode on; the chippers chipping, the Fossor digging, the works running; **"Machines: reset
timing"**, about an in-game day of play, one 60 s recording during it, then **"Machines: timing report"**. A computer and a generator hall get a line only if
one is built and working; otherwise their line reads "not on the map".

#### Step 4, third piece: an ordinary recording gives the lines (Framework 0.898.0)

Slice ms-s6.3, 24 Dec 2026 [A: the agent's choice, after the owner said there was no need to ask for more recordings]. **The dev-mode run
kept not happening, because it asked the owner to change how they play.** So the timing now comes to the recording instead.

- **What was built**: `SectionMeter` (`src/PhobosFramework/Debug/`) publishes every `PhobosTiming` section on the game meter: milliseconds, calls,
  and how many things each ran for. While a tool listens the sections are timed, **dev mode or not**. phobos-modkit 1.327.0 reads them:
  **`python scripts/perf.py sections --budget 0.05`**, and every recording's report has the table.
- **What the owner does**: nothing new. **The next recording made with Framework 0.898.0 or newer carries a cost line for each kind.** The two dev
  actions stay, for a figure with nothing attached.
- **Its own cost** (the shared measuring rule): nobody pays it in play, where a section costs one more bool test. While a tool listens, a section
  costs two clock reads and a lookup; that is measured as listening begins, and shown on a line of its own. **Two things listen**: a
  recording, and a memory watch for as long as it runs.
- **A reset no longer empties the sums**, since a counter must never step back: a report shows what came since the reset, as before.

**The owner's recording of 24 Dec 2026** ("Performance recording for ms-s6", 17:11, 60 s, 35 ticks a second, save PG9, Framework 0.889.0). Dev mode was off,
so the kinds cannot be parted. Figures are µs a tick, with the ms over the 60 s in brackets.

| Line | 24 Dec | Against 22 Dec |
| --- | --- | --- |
| Vehicles' look | 94 (197) | 80 to 94: flat |
| Standby power | 36 (75) | 34 to 59 |
| Chemistry's works | 41 (86) | 24 to 30: **up by half**; a works at work costs more than one at rest, and there are more of them |
| Every building machine's look together, the works' own machines included | 4 (8) | under 1 to 10 |

- **Six server racks stood there**, the first computers in a recording, and still every machine's look together came to about 4 µs a tick. About
  85 machines share those 4 µs, so **one machine costs about a twentieth of a microsecond a tick**, and about 11 µs each time it looks. That
  ceiling is enough to choose slice ms-s8's machines by, and is what that slice uses.

### Step 5: the candidates (slice ms-s8, 24 Dec 2026)

The owner's go [O, 24 Dec 2026]: "go through, ms-s6, towards, ms-s11 ... One after the other". **Everything the owner chose is built, `ms-s8.4` last
(27 Dec 2026), and they left the rest as it is** (27 Dec 2026, [the cards](#answered-on-the-decisions-page)).

**What each would cost** [worked out from the recording of 24 Dec 2026, not measured one by one]: a look costs about 11 µs and comes every 250 ticks, so one machine
costs about 0.044 µs a tick. Counted in the owner's save PG9.

| Candidate | In PG9 | About, µs a tick | Verdict |
| --- | --- | --- | --- |
| Pulp vat, stencil duplicator, rotary press | 4 vats | 0.2 | **Built** (Farming 0.23.0, Signals and Society 0.557.0): they wear by work |
| Line transformers | 9 | 0.4 | **Built** (Framework 0.900.0): oil heat by load |
| Oxygen concentrators | 26 | 1.1 | **Left as they are** [O, `ms-oxygen-filters`] |
| Electrolyser, liquid oxygen store, ventilator, hyperbaric chamber, anaesthesia machine | Not counted | Under 0.5 for ten | The same answer |
| Radio amplifiers | 18 | 0.8 | **Built, the heavy one only** [O, `ms-radio-heat`] (Signals and Society 0.559.0) |
| Jammers, ELF and VLF transmitters | 4 jammers | 0.2 | **Built** [O, the same card] (the same version) |
| Radars, launchers, silos, steered dishes, great telescopes | 4 radar consoles, 9 silos | 0.6 | **Left as they are** [O, `ms-turning-gear`] |

- **Cost was never the obstacle**: every candidate together would add about 3 µs a tick, under a tenth of the 50 µs budget. What decides is whether a player gains by it.
- **Each built machine has its own cost line** (`costKind`), so the next recording replaces these estimates.

**As built:**

- **A machine comp hears its work table** (`IPhobosWorkUse`), so the three tables are XML alone.
- **The transformer's oil** warms by the square of its load and cools to the air: 65 degrees over the air at 25,000 W. It is hot at 95, cuts itself off at 105 and is back below
  85 (`CutOutRule`, game-free, so it does not flicker). The transformer still decides nothing: it asks for the lines to be worked out again only when it trips or comes back.
- **Lets**: running lines at the full rating, knowingly. **Stops**: one transformer at full load in a heat wave. **Changes**: a second one, or a cool spot, is worth its steel.
  **Noticed by**: builders, the alert, and the homes and towns at the far end, which go dark as when a home has no power to spare.
- **Risk: low**, so no setting of its own: nothing is damaged, and it comes back by itself.
- **Left out** [A]: an oil cooler as an upgrade (it wants a picture), the oil's ageing, and the heat a transformer gives its room.
- **What a next game would need**: nothing for the rule; its own reading of what a building carries.

#### The big transmitters' heat, as built (slice ms-s8.4, 27 Dec 2026)

Signals and Society 0.559.0. **The owner's choice** [O, card `ms-radio-heat`]: only the big ones; long sending at full power gets hot, and a hot one sends at lower power until it cools.
Everything else here is [A].

- **One part for all four kinds** (`CompSendingHeat`): a temperature on the machine model, warmed by what the transmitter sends and cooled by the air. From **95 °C** it sends at
  **a quarter of its power** (6 dB down) until it is below **75 °C**, by the transformer's own rule (`CutOutRule`). It never switches off.

| Kind | Settles above the air at full power | Too hot from cold | Never too hot |
| --- | --- | --- | --- |
| Heavy amplifier, 400 W of single sideband | 70 degrees | about 5 hours in a room at 30 °C | in a room under about 25 °C, or on FM from the desk |
| ELF transmitters, VLF stations | 70 degrees | about 13 hours at 30 °C | under about 25 °C |
| Jammers: heavy barrage, light barrage, heavy band, light band | 100 degrees | about 8, 16, 10 and 20 hours at 21 °C, as before | under about -5 °C; with **jammer cooling**, under about 28 °C |

- **Less power reaches everything worked out from it**: an amplifier's links and coverage picture, a jammer's noise and the radars it blinds, a VLF station's reach and speed, the
  depth an ELF bell is heard to. Its draw or fuel falls too.
- **The jammers' own heat was joined, not doubled.** They had stopped to rest; now they send low. An older save's heat and rest are read once and carried over, and the two saved
  figures are still written. With an amplifier stage and no cooling, a jammer in warm weather stays hot for most of a day.
- **Lets**: sending flat out, knowingly. **Stops**: a big transmitter at full power for ever in the heat. **Changes**: where an amplifier stands, filler or standby on a VLF station,
  cooling before an amplifier stage. **Noticed by**: the alert, whoever listens, and whoever was drowned.
- **Risk: low**, so no setting of its own: nothing is damaged, and it comes back by itself. With the machines' figures shown but not acted on, it never sends low.
- **Cost**: one look of the machine model each, about 0.05 µs a tick, and each kind has its own cost line. The net is worked out again only when one falls to low power or comes back.
- **Left out**: the heat a jammer, an ELF transmitter or a VLF station gives its room; wear by heat. An ELF letter takes as long at low power, and the fuel line counts days at full power.
- **What a next game would need**: nothing for the rule; its own reading of what a transmitter sends.

### Slice 5 planned: other mods' and the game's buildings (slice ms-s5, 23 Dec 2026)

**My lean: no, they do not join the full model. One small piece of it can reach nearly all of them: breakdowns that follow use, not dice** (slice
ms-s10). Nothing here is built. **The owner answered its four cards on 23 Dec 2026** ([below](#slice-5s-cards)). Everything in this section is [A] unless marked.

#### What stands in the colony

Counted on 23 Dec 2026 from the owner's save PG7 (one map), its Defs read as patched on 22 Dec: every building that draws or gives power, or burns fuel.

| Whose | Standing | The largest groups |
| --- | --- | --- |
| Ours | about 230 | works, stations, radars |
| The game's and its DLCs' | about 400 | 141 lights, 61 trade beacons, 47 gene banks, 22 autodoors, 22 benches, 17 sun lamps |
| Other mods' | about 2,670 | 643 hydroponics basins, 534 lights, 218 coolers and heaters, 126 feeding tubes, 98 generators and transformers, 70 benches |

#### Can the full model carry them?

A look comes once every 250 ticks, so the cost a tick is **the number of machines × the cost of one look ÷ 250**. A works' look costs 105 to 150 µs
([measured](#step-4-second-piece-what-the-recordings-of-22-dec-2026-say)); a small machine's is known only as a ceiling.

| If one look costs | All 3,070 of theirs | 100 of them |
| --- | --- | --- |
| 4 µs | 0.05 ms a tick | 0.002 ms |
| 20 µs | 0.25 ms | 0.008 ms |
| 100 µs (about a works) | 1.2 ms | 0.04 ms |

- **All of them: no.** It fits the vehicles' whole budget (0.05 ms) only at 4 µs a look, which nothing of ours has been shown to reach. About 870 of them never
  tick today, so joining would also give them a tick they do not have.
- **A short list: affordable, but it gains little.** The best candidates have their own simulation already (Rimatomics' reactors, Rimefeller's wells and
  refiners), or belong to authors still changing them. Two models of one machine would disagree, and each update of theirs could break ours.
- **They are not left out today.** The power-net ledger already counts every generator, battery and load on a net, whoever made it, so our machines
  already answer to theirs.

#### Breakdowns that follow use (slice ms-s10)

**What the game does** [code, RimWorld 1.7, 23 Dec 2026]: every 1,041 ticks it rolls dice for each powered building that can break down, at an average of
one failure in 228 days (13,680,000 ticks). Age, work and heat count for nothing: a cooler built this morning is as likely to fail as one twenty years old.
**967 buildings in PG7 can break down** (722 other mods', 157 the game's, 88 ours), so at most about four fail a day.

The shared rule is "honest data, not dice", and the dice here are the game's, so replacing them is the owner's choice.

| # | Row | What it is | Lets · Stops · Changes · Noticed by | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| MS16 | **Ours only, and the door open** | The full model stays on our buildings. A page in `docs/modding` shows another author how to put the machine comp on a building of their own | **Lets** an author opt in. **Stops** two models of one machine. **Changes** nothing in play. **Noticed by** nothing in play, by choice | A page; no code | None |
| MS17 | **Running days** | Each building that can break down counts the time it runs with power, and fails when it has used up its life. The average life stays the game's 228 running days, through the figure other mods adjust | **Lets** the player see a failure coming. **Stops** a new machine failing on its first day. **Changes** what is kept running: a machine switched off does not age. **Noticed by** builders and the power net, as a breakdown is today | A comp with no tick, given at start-up; a few sums each 1,041 ticks in place of the dice; two numbers saved for each building | Low |
| MS18 | **Hard use ages faster** | A room above 40 °C ages it half as fast again. Our own machines on the model use their wear instead, so nothing is worn twice | **Lets** cooling a machine room pay. **Changes** where machines are put. **Noticed by** the room | One temperature read each 1,041 ticks | Low |
| MS19 | **Not all on one day** | Each life differs from the average, and each repair or service begins a new one | **Stops** 153 wall coolers built together from failing together | One number, worked out from the building's ID and how often it has been put right | Low |
| MS20 | **Looked after before it fails** | Near the end of its life the building's text says so, and a builder can service it, which starts its count again | **Lets** the player choose the day. **Changes** breakdowns into planned work. **Noticed by** builders | The builders' service jobs the machines already use | Low |

- **Gotcha, a new colony**: with lives all near the average, a colony would see almost no failures for its first three years or so, then
  many. So lives are spread **from a quarter to one and three quarters of the average**: the first failures come after about 57 running days, and
  the first two years bring about a third of today's failures (simulated). In an ordinary room the
  long-run rate stays the game's. **Each repair must begin a new life**: one fixed life for each building would make about a quarter more failures than today
  (simulated outside the game, 23 Dec 2026), because the short-lived ones fail over and over.
- **An existing save**: nothing records how long a machine has run. Each starts part-way through its life, spread evenly: about a fifth more failures than
  today for the first two years, then today's rate (simulated).
- **The spread is not honest data, and its reason is stated**: the game keeps no record of how well a machine was made. It is worked out, never rolled,
  so loading a save again changes nothing.
- **What it must leave alone** [code]:
  - Vanilla Expanded Framework scales the average by a building's own breakdown factor, so ours takes the average after that change.
  - Vanilla Gravship Expanded skips the dice for its maintained ship parts, which have upkeep of their own; those stay out of ours.
  - Breakdowns with a cause (a rough gravship landing, a storm, a reactor) are made directly, not by the dice, and stay as they are.
- **Risk: low.** The loss is today's: one component and a builder's time, now with warning. So by the shared rule its setting, **"Machines break
  down by use, not by chance"**, would start on (the owner's answer changes this: [below](#slice-5s-cards)). With it off, the game's dice return.
- **Removing our mod** leaves the game's own breakdowns, and nothing broken in the save.
- **Cost to run** (worked out, not measured): the pass over these buildings already runs every 1,041 ticks. Nothing is added to any tick or look, so
  **ms-s10 does not wait for ms-s6's timing run**. Its own timing label is part of the build.
- **What a next game would need**: the ageing sum is game-free (time run, average life, hard use, spread). A game brings what counts as running, and its repair job.

#### Breakdowns that follow use, as built (Framework 0.902.0, 24 Dec 2026)

MS17 to MS20, for our own buildings that can break down. **The setting is off by default** [O]: "Machines break down by use, not by chance", D'thorga Framework, General.

- **Where it hooks in** [C]: the game's own pass over these buildings, every 1,041 ticks. A Harmony prefix on the check of one building lets ours look first. Every other building goes to the game
  and to whatever another mod made of the check.
- **No tick and no new list** [C]: the comp is given at start-up to every Def of ours that the game would roll for.
- **Turning it on and off is harmless** [A]: the days are counted either way. With it off, a life that ends begins a new one in silence, so switching it on breaks nothing at once.
- **A machine whose own parts wear** counts no running days, and with the setting on it never breaks down by chance. If the player has switched wear off, its days count instead [A].
- **A repair begins a new life**, seen when the building runs again, so any mod's way of repairing counts.
- **The service**: 10 steel, about 12 seconds of work at normal speed for an average builder, Construction 3 [A].
- **Vanilla Expanded Framework's factor is not read** [A]: it is a building's own field, and none of ours sets one.
- **A test holds the sums**: 400 buildings over ten average lives fail as often as by the game's dice, within a twentieth.
- **What a next game would need**: `RunningLifeRule` as it is; its own meaning of running, and its repair.

#### Slice 5's cards

Answered on Companion's Decisions page, 23 Dec 2026.

| Card | The question | My lean | The owner's answer [O] |
| --- | --- | --- | --- |
| `ms-others-join` | Do the game's and other mods' buildings join the full model? | Ours only, with the door open to authors | **Ours only, with the door open** |
| `ms-breakdowns-by-use` | Should machines break down by use? | Yes, everything that can break down | **Ours first.** "Keep this gated behind a setting, at least at first while we work out balancing issues." |
| `ms-breakdown-spread` | How should lives differ? | A wide, fixed spread | **A wide spread** |
| `ms-breakdown-service` | What can be done before it fails? | Builders service it for a little steel | **Builders service it for a little steel** |

**What the answers change:**

- **Slice ms-s5 is decided (MS16).** What was left was the page in `docs/modding` for other authors, which needs no figures, so the slice did not wait for ms-s6's timing run. It is [written](#slice-5-as-built-the-page-for-other-authors).
- **MS17 to MS20 reach only our own buildings that can break down** (88 in PG7). The game's and other mods' 879 keep the game's dice. So the notes above on Vanilla Expanded Framework's
  factor matter only where it touches a building of ours, and Vanilla Gravship Expanded's parts are never reached.
- **Whose a building is must be asked in one place** [A], so letting the rest in later is one changed answer and not a second build.
- **The setting starts off** [O] (card `ms-breakdowns-start`, 23 Dec 2026: "Off, to be switched on"), though the rule for a low risk would start it on. Its words must say that it is
  about our machines only.
- **The go** (asked by card, 23 Dec 2026): the page for other authors, slice ms-s5, **may be built**. Breakdowns by use, slice ms-s10, was offered on the same card and not chosen;
  later the same day the owner gave **its go too**: "go ahead with ms-s10, but as a new session".
- **Turning it on and off must be harmless**: the running days are kept while it is off, or begun again by the existing-save rule. Which of the two is for the build to choose, and to record.

#### Slice 5 as built: the page for other authors

Slice ms-s5, 23 Dec 2026. No mod's files changed, so it has no version.

- **[Machines](../../modding/machines.md)** is the page: the comp's fields, a system's readings, flows, stages and services, what a building's machine can read and do, a work
  table, and how a mod keeps the Framework optional.
- **`examples/DthorgaMachineExample`** is a small generator in XML with no code [A]: a filter that clogs, an engine that wears and seizes, its temperature, and two services.
- **`tests/test_machine_example.py`** holds the page to the example's files, to every field of the comp and of a service, and to the classes only a building has.
- **Found while writing it** [C]: a building with `tickerType` `Long` is never looked at, and the load check refuses only `Never`. The page warns of it; the check could be
  widened in the next Framework version that touches the model.
- **Done in Framework 0.902.0**, the load check for `Long` too.
- **The model's names are promised once breakdowns by use is built** [O] (card `ms-machine-names-promised`, 23 Dec 2026: "Promise after breakdowns by use"). Until then the page
  says they may still change. **So slice ms-s10 ends by promising them**, in `docs/modding/stability.md` beside the satellite kit's, and by taking the page's warning away.

### Looking a few generations ahead

The owner: "Should we be looking a few generations ahead too? Is that a reasonable thing to do?" **Yes, on paper; code is built only for a machine that uses it
now** [A]. This record shows why both halves hold. The core was kept free of vehicle words, and buildings could join it. Hydraulics was not, and now has to
move.

| Settle early, because it hurts to change | Leave until a machine needs it |
| --- | --- |
| Saved names; which layer code lives in; what a system may ask of its host; sizes that things must fit | Figures, stages, extra fields, options, art, and any hook with nothing on it |

The questions to ask of any new system: **would it still hold with no engine, no driver, no air, and on a building?**

On paper only, from step 2 [A]:

- **Lithium banks as a second body**: the standby battery's system reads whatever chemistry is fitted, so a lithium bank is a Def, not code.
- **A reactor of another mod's stays theirs**: the generator half reads any power plant through the ledger, never its insides.
- **Vehicles' `FitFigures` fully on the shared gatherer**: it already sums through `ParameterFitRule`; the rest of its gathering could follow.
- **Upgrades with their figures in Engineer mode**: the tab says what share moved; the Engineer display could give the factor and floor.

## What the fine chemicals works asks of the model (24 Dec 2026)

**Stepped work (MS21) is built ([below](#stepped-work-as-built)); MS22 and MS23 are design.** The owner asked on 24 Dec 2026 whether this model could be merged into
[the fine chemicals works](chemistry-fine-chemicals.md): "we can perhaps merge the partially built, 'One systems model for vehicles and
buildings', into this." The owner's answer [O, card `fc-model-slices`, 24 Dec 2026: "In the model's own record and list"]: **the works is built on the model, and the
two records and lists stay apart**, since the model also serves vehicles, the computers kit and the submarine. What the works needs that the model lacks is
asked here, as three rows and three slices (ms-s11 to ms-s13). Each is game-free and of use to any machine, not only a works.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| MS21 | **Stepped work** | A machine works through named steps in a set order (charge, heat, hold, cool, discharge, clean), each a stage with its conditions; and a quantity of dirt that builds up with use and is drained by cleaning. Somebody starts the run; the steps follow while their conditions hold, and a step that cannot go on says what it waits for | **Lets** any machine do work that has a beginning and an end: a batch, a kiln firing, a wash. **Stops** nothing. **Changes** a machine from always-on to a rhythm. **Noticed by** the Machine tab, which shows the step and the one thing it waits for, and the log | C#, in the core; one comparison a look | None |
| MS22 | **A quantity that lives** | **Split on 1 Jan 2027**: growing, hunger and death are built with [the fermenter](fine-chemicals-medicines.md#the-fermenter-fc81-fc82) (fc-s6.1); generations and drift stay here, for ms-s12. A quantity that grows by its own amount, falls without what it needs, counts its generations and drifts a little with each, and can reach nothing and stay there (a culture that has died) | **Lets** a machine hold something alive. **Stops** leaving it unfed for nothing. **Noticed by** the alert, before it dies | C#, a kind of flow | The loss of what it held: graded where it is used |
| MS23 | **Lots** | What a machine made in one run: what, when, where, from what and at what conditions, as one line of the one log, with an id that goods may carry | **Lets** a fault be traced to its run, and a run's goods be told from another's. **Noticed by** whoever reads the goods | C#; saved with the log, and on goods only where a Def asks for it | None |
| MS24 | **One queue for upgrades** | A thing's upgrades are planned as a list, by one rule for buildings, items and vehicles ([upgrade queues](../archive/upgrade-queues.md)); each kind only says what a job waits for and how it starts | **Lets** a machine's whole outfit be ordered at once. **Noticed by** the thing's inspect text | C#, in the core; no slice of this model waits on it | Low |

- **Two needs stay on the reaction side** (`ProcessVessel.cs`, `ReactionRule.cs`) [code]: two liquid layers in one vessel, and a reaction
  kept to one vessel.
- **Wear is slice ms-s10's**, unchanged: a works' vessels break down by use, as every machine of ours will.
- **Cost**: the works' first vessel does **not** wait on slice ms-s6's cost line [O, card `fc-wait-cost`, 24 Dec 2026: "Build it, measure
  after"]; it is measured once it stands.
- **Later, because of these**: a vehicle, a boat or a gravship carrying a stepped machine or a cold store, once a host allows it.

### Stepped work, as built

MS21, Framework 0.903.0, 24 Dec 2026, slice ms-s11, on the owner's go the same day.

- **A step is a stage** of one reading, and that reading holds everything: 0 while nothing runs, 2.5 half-way through the second step. So it is saved as any reading is, and the Machine tab,
  the log and the stages' effects need nothing new.
- **A step has** a least time, what ends it, and what it needs. While a need does not hold it stands still, and the machine says that one thing.
- **Dirt needs no new kind** [A]: an ordinary reading, filled by a flow in the working steps and drained by one in the cleaning step (`When_Step`).
- **A long absence is caught up** a quarter of an hour at a time, so the steps still follow one another.
- **A machine at work never rests** its looks, however steady its readings.
- **A works' batch moves by this same rule** (Framework 0.1022.0, slice fc-s20.2, FC66 of [the fine chemicals works](chemistry-fine-chemicals.md)): its steps also work the works' own devices, and it begins by itself. Its first user is the leaching tank. The kettle (slice fc-s2) is the first that somebody starts, and brings that job. Dev mode can start one on any other machine that has steps.
- **Lets** work with a beginning and an end. **Stops** nothing. **Changes** a machine to a rhythm. **Noticed by** the Machine tab and the log. **Risk**: none.
- **What a next game would need**: `StepRule` as it is, and its own conditions.

## Answered on the Decisions page

Answered by the owner on the Decisions page, 12 Dec 2026, each the agent's lean. Every option offered is listed.

| Question | Options | Answer [O] |
| --- | --- | --- |
| **First machines** (MS14) | Power (the radioisotope generator, standby batteries, generator sets) and the chipper · Radio transmitters and amplifiers · Medical's oxygen maker and autoclaves · The chipper only | **Power and the chipper**: the power-net ledger is what ties every other machine together |
| **Upgrades** (MS3) | One effect vocabulary, two thin Def kinds · One Def for fittings and building upgrades · Keep both apart | **One vocabulary, two thin Defs**: the least each side keeps, with saved names kept |
| **The building's window** (MS11) | Vehicle-style tab for every machine, painted cutaway where bought · Painted window for all · Tab only | **A tab for every machine, the painted cutaway where bought** |
| **Heat for any machine** (MS13, MH1 to MH8) | A system of the shared model · Its own comp, as designed | **A system of the shared model** |
| **A cost limit before widening** (MS15) | 0.02 ms a tick on average for all our buildings · 0.05 ms · Measure first, set it after | **Measure first, set it after** |

Answered on the Decisions page, 19 Dec 2026, each the agent's lean (step 2's two cards).

| Question | Options | Answer [O] |
| --- | --- | --- |
| **The halls' radiator fan** (`ms-radiator-fan`) | Keep as built (35% harder cooling, 15 steel and 1 component; 30 and 2 for the large hall; no draw of its own) · Keep, with a small draw · Keep, stronger and dearer (about 60%, twice the cost) · Drop it | **Keep as built** |
| **A hot room and a radioisotope generator** (`ms-rtg-hot-room`) | Yes, a little (a few per cent less in a hot room, more in a cold one, shown on the Machine tab) · No | **Yes, a little**: built in Framework 0.797.0 |

Answered on the Decisions page, 27 Dec 2026, each the agent's lean (step 5's cards). The chosen option first.

| Question | Options | Answer [O] |
| --- | --- | --- |
| **Filters in breathing machines** (`ms-oxygen-filters`) | Leave them as they are · Clogging only in use, giving a little less · A filter that only warns | **Leave them as they are** |
| **Heat in transmitters** (`ms-radio-heat`) | Only the big ones: the heavy amplifier, the jammers and the ELF and VLF transmitters · All of them · None beyond the jammers' own | **Only the big ones**: long sending at full power gets hot, and a hot one sends at lower power until it cools. A cool room or shorter sending avoids it (`ms-s8.4`) |
| **Turning gear** (`ms-turning-gear`) | Leave them · Worn gear turns slower and wants grease | **Leave them** |
| **A line transformer's cut-out** (`ms-transformer-oil`) | Keep it: hot at about 30 degrees round it, off at about 40, never at 15,000 W or less · Off only at about 55 · Warn, never cut off | **Keep it** |

## What a next game would need

The model is game-free: quantities, flows, stages, parts and a host that answers what an input asks. A next game brings its own host (what its
air, power and rooms are), its own inputs and effects for what only it has, and its own windows. That is the same split as vehicles and buildings
here.

## Sources and labels

- Every figure here is ours: the costs are from [architecture](../architecture.md) and [building systems](../archive/building-systems.md); the guess under "Cost to run"
  is labelled [A].
- The code facts were read on 11 Dec 2026 [code], at commit 656547b41.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X15, a control room: any machine's tab, log and alert read from a desk on its data network; whether a desk may switch a machine is an open question.

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): GN1: its scanner and sequencer would be machines under this model (a Machine tab, running days, stepped work), never a second one. GN40: a mark written into what is made is what "lots" (`ms-s13`) would carry.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Dec 2026):** partly carried out; its slices are listed in `config/designs/ms.json` (ms-s1 to ms-s13; ms-s11 to ms-s13 are [what the fine chemicals works asks](#what-the-fine-chemicals-works-asks-of-the-model-24-dec-2026), added 24 Dec 2026; their cards were answered the same day): [an audit of every machine of ours and the plan to finish](#the-audit-of-18-dec-2026). Slice 1 built (Framework 0.625.0: [as built](#slice-1-as-built-framework-06250)); slice 2's first part built (Framework 0.629.0, the wood chipper: [as built](#slice-2-first-part-as-built-framework-06290)); slice 2's second part built (Framework 0.631.0: parts by role, a building's own draw, shedding, the one alert, a tab for every machine: [as built](#slice-2-second-part-as-built-framework-06310)); slice 3's first part built (Framework 0.722.0: the power-net ledger and the generator hall: [as built](#slice-3-first-part-as-built-framework-07220)); slice 3 finished (Framework 0.795.0, Signals and Society 0.523.0: radioisotope generators, standby batteries, upgrades that move a machine's parameters: [as built](#step-2-as-built)); a second recording read for step 4 (20 Dec 2026: [the figures](#the-recording-of-20-dec-2026-after-steps-1-and-2)), the kinds it lacks still wanting one; slice 4 built (Framework 0.812.0: Chemistry's works as one kind of building machine, with one log, one alert and one mending rule: [as built](#step-3-as-built)); a works' readings made quantities of the model, with a Machine tab (Framework 0.831.0, the owner's card ms-plant-readings-as-quantities: [as built](#readings-as-quantities-as-built)); step 4, a cost line for each kind of machine, has its timing built (Framework 0.841.0, slice ms-s6.1: [as built](#step-4-first-piece-as-built-framework-08410)) and **an ordinary recording now gives its cost lines**, with no dev mode (Framework 0.898.0: [how](#step-4-third-piece-an-ordinary-recording-gives-the-lines-framework-08980)); the recordings of 22 and 24 Dec 2026 give the works and a ceiling for the rest ([the figures](#step-4-second-piece-what-the-recordings-of-22-dec-2026-say)); noise is design; slice 5 is decided (23 Dec 2026: [other authors' buildings](#slice-5-planned-other-mods-and-the-games-buildings-slice-ms-s5-23-dec-2026) stay off the model) and its page for other authors is written, with an example mod ([as built](#slice-5-as-built-the-page-for-other-authors)); breakdowns that follow use are built for our own machines, behind a setting that starts off (Framework 0.902.0, slice ms-s10: [as built](#breakdowns-that-follow-use-as-built-framework-09020-24-dec-2026)); slice ms-s8's machines are finished, the big transmitters' heat last (Signals and Society 0.559.0: [as built](#the-big-transmitters-heat-as-built-slice-ms-s84-27-dec-2026)). Rows MS1 to MS20. The owner answered its five questions on 12 Dec 2026, each the
agent's lean ([answered](#answered-on-the-decisions-page)): power and the chipper first, heat as a system of the model, a cost limit set after measuring.

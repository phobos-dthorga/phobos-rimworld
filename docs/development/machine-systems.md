# One systems model for vehicles and buildings (11 Dec 2026)

**Status (11 Dec 2026):** design only; nothing here is built. Rows MS1 to MS15. Five questions wait on the Decisions page. The wood chipper
(the [colony gazette's](colony-gazette.md) GZ22) is built next as its hand-off says, and joins this model when slice 3 lands.

**The owner's words**, 11 Dec 2026: "I wish to explore the idea of giving buildings the ability to work much like our vehicles do already with
regards to their sim layer and their in-depth mechanics where everything is not only visible to the player, but how every system is
interconnected with the rest."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in
our code on 11 Dec 2026.

## Read this first

- **Our buildings only, for now** [O]. Other mods' and the game's buildings wait until the cost is measured in the owner's game.
- **One model, shared** [O]. Vehicles and buildings run the same quantities, flows, stages, parts, wear, log and history from D'thorga
  Framework's core. **Each side keeps only what is its own**: a vehicle its engine, wheels and Vehicle Framework; a building its power net,
  its room and its fuel.
- **This is the second step, not the first.** [Building systems](building-systems.md) (3 Dec 2026) gave Chemistry's works parts, wear,
  readings and a live cutaway. That model counts moles and heat only. It cannot describe a generator, a battery bank, a work bench or a radio.
  This record widens it.
- **Nothing a save holds is renamed.** Vehicle Def classes, defNames and saved keys stay as they are; the shared pieces sit beneath them.
- **Nothing changes for players in the first slice.** It moves code and is held by the tests that already exist.
- **The cost is measured before anything is widened** [O]. The owner's colony runs at 36 to 50 ticks a second, and the vehicles' full look is
  already about a third over its limit ([architecture](architecture.md), measured 9 Nov 2026).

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
| MS6 | **What a building does** | Sets its own draw or output, pushes heat and gas, makes noise, slows the work at it, sends a message or letter | **Changes** what a worn or hot machine costs the colony. **Noticed by** the net, the room and its workers | C# effects | Low to moderate: output lost slowly, and warned |
| MS7 | **The power-net ledger** | One sum a look for each net, read by every machine on it | **Lets** a battery bank, a generator and a parked truck be one system | C#, one pass a net | Low |
| MS8 | **Shedding before flat** | The shared rule on stored charge, for our buildings | **Stops** a flat bank by surprise. **Noticed by** the machines' lines and a message | C# | Low: protective |
| MS9 | **One rule for wear and mending** | The vehicles' and the plants' wear rules joined. Under the existing setting "Parts of working machines wear" | **Lets** a machine limp on and be kept going by skill | C# | As today |
| MS10 | **One log, one alert** | One machine log; "Machine needs seeing to" covers every building machine | **Lets** a fault be found by reading | C# | None |
| MS11 | **The building's window** | A card asks: vehicle-style cards, stage words and graphs for every machine, with the painted cutaway only where a painting is bought | **Lets** every machine be read, not only the painted ones | C#, drawn only while open | None |
| MS12 | **Reactions as one system kind** | `ProcessPlant` runs inside the model as one kind of system | **Lets** a building have a motor and a reaction both | C# | Low: the plant tests hold it |
| MS13 | **Heat for any machine** | [MH1 to MH8](computers-kit.md#heat-for-any-machine-mh1-to-mh8) as one system of the model (a card asks) | As MH1 to MH8 | XML on MS4 | As MH4 |
| MS14 | **The first machines** | A card asks which. The wood chipper (GZ22) is among them: motor, blades that dull, noise | **Lets** the model be tried on real machines | XML, mostly | As each |
| MS15 | **Measured first** | `PhobosTiming` sections for the machine comp and the ledger; a cost line for each machine kind in this record | **Stops** widening without figures | C# | None |

## Risk and settings

- **No new setting is proposed.** Wear already has "Parts of working machines wear" (on) and "How fast they wear" (normal), in D'thorga Framework's
  General page.
- **A worn machine gives less** (MS6, MS9): a slow loss, shown in its line and window, with the alert once it needs someone. **Moderate** [A], so on
  by default under the wear setting.
- **Shedding** (MS8) protects the player's stored charge; it warns and is undone by an order. **Low** [A].
- **Should our vehicles' "figures only" setting cover buildings too?** It stops effects with consequences. To ask when MS6 is built [A].

## Cost to run

| Work | How often | Cost |
| --- | --- | --- |
| A machine with stock-and-flow systems | Once every 250 ticks, spread | **To be measured.** A full vehicle's look measured 0.131 ms in the owner's game (9 Nov 2026) |
| A machine cold and idle | Once every 250 ticks | One comparison |
| A power-net ledger | Once a look, for each net | A few sums a machine |
| Chemistry's busiest plant | Once every 250 ticks | 158 µs, measured outside the game |
| The window | Each frame, only while open | To be measured |

**A guess, not a measure** [A]: fifty machines of ours at a vehicle's cost would be about 6.5 ms every 250 ticks, or about 0.026 ms a tick on average.
That is half the vehicles' whole budget. So the first machines are few, and measured before any more.

## An order of work

| Slice | What | Done when |
| --- | --- | --- |
| **0. Measure today** | The vehicles' and plants' cost in the owner's game, with `perf.py`. **Ask the owner first, and to save first** | A figure for each |
| **1. The core move** | MS1, MS2, MS3, MS9's joining, MS10's one log. No change a player can see | The vehicle and plant tests pass unchanged; `PhobosFramework.Vehicles.Rules.Tests` compiles the moved files |
| **2. The building comp** | MS4 to MS8, MS11 | One machine of ours runs on it, measured |
| **3. The first machines** | MS14, MS13 if chosen, the chipper among them | Each measured, with a cost line here |
| **4. Reactions inside** | MS12: Chemistry's works run as one system kind; one window, log and alert | The plant tests pass unchanged |
| **5. Then decide** | The owner chooses, with the figures, whether other mods' and the game's buildings follow | The owner's word |

## Questions on the Decisions page

| Question | Options | The agent's lean, and why |
| --- | --- | --- |
| **First machines** | Power (the radioisotope generator, standby batteries, generator sets) and the chipper · Radio transmitters and amplifiers · Medical's oxygen maker and autoclaves · The chipper only | **Power and the chipper**: the power-net ledger is what ties every other machine together |
| **Upgrades** | One effect vocabulary, two thin Def kinds · One Def for fittings and building upgrades · Keep both apart | **One vocabulary, two thin Defs**: the least each side keeps, with saved names kept |
| **The building's window** | Vehicle-style tab for every machine, painted cutaway where bought · Painted window for all · Tab only | **The first**: every machine readable, paintings where they earn their cost |
| **Heat for any machine (MH1 to MH8)** | A system of the shared model · Its own comp, as designed | **A system of the model**: one model, not two |
| **A cost limit before widening** | 0.02 ms a tick on average for all our buildings · 0.05 ms · Measure first, set it after | **Measure first**: a limit set before a measure is a guess |

## What a next game would need

The model is game-free: quantities, flows, stages, parts and a host that answers what an input asks. A next game brings its own host (what its
air, power and rooms are), its own inputs and effects for what only it has, and its own windows. That is the same split as vehicles and buildings
here.

## Sources and labels

- Every figure here is ours: the costs are from [architecture](architecture.md) and [building systems](building-systems.md); the guess under "Cost to run"
  is labelled [A].
- The code facts were read on 11 Dec 2026 [code], at commit 656547b41.

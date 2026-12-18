# Working machines' shared systems: hydraulics, wearing tools, balance and tracks (18 Dec 2026)

**Status (18 Dec 2026):** hydraulics, wearing tools and the balance rule **built** as the finishing plan's step 1 (Framework 0.784.0, D'thorga Vehicles 0.166.0;
[as built](#as-built-18-dec-2026)); tracks are not built yet. The owner chose all four systems by card the same day, and answered step 1's five
cards that day too: four are built in Framework 0.785.0, and the ground is read with the Fossor ([the answers](#the-owners-answers-18-dec-2026)). They are rows of the
[one machine model](machine-systems.md), and the first step of its [finishing plan](machine-systems.md#the-finishing-plan-18-dec-2026).

**Where it came from** [O, 18 Dec 2026]: the excavator and the asphalt layer give "the right motive to perhaps design some more unique
systems/parts for our vehicles", and then: "Are we reusing our unified kits where appropriate and extending them by the same reasoning?"

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure; **[C]** general knowledge, unsourced;
**[S]** a named source, linked; **[code]** read in our code.

## Read this first

- **No second model.** Each system here is quantities, flows and stages of the model vehicles and buildings already share. Where something is
  generic it goes in the core, `src/PhobosFramework`; only tracks are the vehicles' own.
- **Nothing breaks by surprise.** Every system slows first, says so, and stops last. No random failures.
- **Saved names stay.** `hydraulicFluid`, `hydraulicPressure` and `hydraulicSupply` keep their names and meanings [code], so older saves load as
  they are. New readings start in good order on an old vehicle.
- **All of it counts as wear**, so the existing settings "Parts of working machines wear" and "How fast they wear" already govern it [code].
  **No new setting was needed** [A]; the owner chose one all the same, for how hard hydraulics run ([the answers](#the-owners-answers-18-dec-2026)).

## Who gets what

| Machine | Hydraulics | Wearing tool | Balance | Tracks |
| --- | --- | --- | --- | --- |
| **[Fossor excavator](vehicle-excavator.md)** | Full | Teeth, point, tip, blades | Yes | Yes |
| **[Talus tipper](vehicle-tipper-hauler.md)** | Body ram, loading grab | Grab's tines | Tipping on a slope or with a swinging load [later] | – |
| **[Kelly drill rig](vehicle-drill-rig.md)** | Mast and feed | The drill bit | – | – |
| **Datum survey truck** | Boom | – | – | – |
| **[Paver](vehicle-road-paver.md)** | Screed and drive | Screed plates | – | Yes |
| **[Roller](vehicle-road-paver.md)** | Drum vibration | – | – | – |
| **Farm machines** | Implement lift | Shares and tines | – | If tracked |
| **A building** (dock gate, press, fixed crane) | From the power net | As fitted | A crane | – |

## 1. Hydraulics

### What we have [code]

`PhobosVehicleSystem_Hydraulics` (`Systems_Fluid.xml`): a fluid level, a pressure read from engine, pump and fluid, and a supply figure that the rig,
survey truck and tipper read to pace their work. Hits leak it, a top-up mends it. **It is a vehicle Def, so no building can have hydraulics.**

### What it becomes [A]

```mermaid
flowchart LR
  D[Drive: engine, or power net] --> P[Pump]
  P -->|flow| V[Shared between jobs]
  V --> R[Rams and motors]
  R -->|waste heat| T[Oil temperature]
  T --> C[Cooler, and the air round it]
  T -->|hot: thin oil| P
  W[Work in dust and rock] --> F[Dirt in the oil]
  F -->|through the filter| F2[Clean oil]
  F -->|wears| P
  H[Old, hot or hit hose] -->|leak| L[Fluid level]
  L --> P
```

| Reading | Rises with | Falls with | What the player sees |
| --- | --- | --- | --- |
| **Oil temperature** | Work, most of all the rock breaker | Air, cooler, rest | Over 82 °C: work at 75 %, hoses age faster. Over 95 °C: it rests until cool |
| **Dirt in the oil** | Work in dust and rock, a hose changed in the field | A new filter | Filter blocked: slower. Left so: the pump wears |
| **Hose wear** | Hours under pressure, twice as fast hot | New hoses | "A hose is weeping" first; then a burst and a puddle |
| **Flow shared** | – | – | Two jobs at once each go slower; one at a time goes at full speed |

- **The real numbers behind it**: Bosch Rexroth puts 70 to 80 % of hydraulic failures down to dirty oil, as reported by
  [The Manufacturer](https://www.themanufacturer.com/articles/oil-contamination-identified-as-a-major-cause-of-machinery-failure/) and others; above 82 °C seals
  degrade faster, and Gates gives a hose half its life at 10 °C over its limit
  ([Power & Motion](https://www.powermotiontech.com/hydraulics-at-work/article/21884669/3-big-problems-caused-by-hot-running-hydraulics)) [S, read
  through search summaries on 18 Dec 2026; these are makers' and trade-press figures]. The stages' effects are ours [A].
- **A burst hose leaks oil that burns**, as fuel does. That would need no setting, by the owner's rule of 16 Dec 2026, but **the owner chose one**
  [O, card `wm-burst-oil-burns`, 18 Dec 2026: "Leave this as a setting to be decided by the player; a puddle of oil that burns, as spilt chemfuel
  does, is the default"]: **Oil from a burst hose**, a puddle that burns, one to clean up, or none (Framework 0.785.0).
- **Service**: filter (cheap, often), hoses (rubber or chemfuel-made, sometimes), oil (seldom). Several hands may share each.

### One body, two kinds of machine

- **The game matches an XML parent by its name alone**, not by the kind of Def [code: `XmlInheritance.GetBestParentFor`]. So one abstract body can hold the
  readings and stages, and a vehicle Def and a building Def each inherit it. **To be proved by the first build**: if it fails, the body is a shared
  spec both Defs name.
- **The only difference is the drive**: a vehicle reads its engine, a building its power. That is one input of the Def, not a branch in the body.
- Stages and messages must use the **core's** effects, so the sound and fleck effects move there first (the finishing plan's step 1).

## 2. Wearing tools

**The wood chipper's blades already do this** [code]: a reading marked `wears`, stages that slow the work, and a service that renews it. A tool is the
same thing on an item.

| Tool | Wears by | Blunt means | Renewed by |
| --- | --- | --- | --- |
| Bucket teeth | Rock ten times as fast as soil [A] | Digging at 75 %, then 50 % | New teeth: steel, minutes |
| Breaker point | Hard stone | Breaking at 70 %, then 40 % | A new point |
| Ripper tip, blade edge | Packed and stony ground | Slower | Turned once, then replaced |
| Shear blades | Steel | Slower | Sharpened, as the chipper's |
| Drill bit (Kelly) | Hours drilling: **already built for road contracts**, where the bit part loses health by the hour [code: `RoadWork.BitWearPerDrillHour`] | Slower drilling | As now; that wear moves onto this rule, its figure kept |
| Screed plates (paver) | Distance laid | A rougher road: a little less from each pass | New plates |

- **Wear belongs to the tool, not the machine**: a worn bucket lent to another machine is still worn.
- **Judged by the ground**, read once for each cell worked. No wear while parked or driving. **The ground is read with the Fossor** [O, card
  `wm-ground-wear`, 18 Dec 2026: "Read the ground with the Fossor"]: its digging reads each cell anyway, and the Kelly's bit and the hydraulics'
  dirt take the same reading then; until it is built they wear by hours alone.
- Better steel is a tool's material, not an upgrade: plasteel teeth last longer.

## 3. Balance and tipping

A real load chart keeps to **75 % of the load that would tip the machine, or 87 % of what its hydraulics can lift, whichever is lower** (ISO 10567, as
stated by [Kubota](https://www.manualslib.com/manual/2895204/Kubota-K008-5.html?page=157) and
[Caterpillar](https://www.cat.com/en_US/articles/for-owners/finding-your-excavator-lift-capacity.html) [S]).

- **A game-free rule in the core** [A]: from weight, counterweight, track or outrigger width and reach, to a safe load at each reach; less over the
  side than over the front; less again on soft ground.
- **What the player does with it**: while choosing a load or a spot, the cells in reach are shaded **can lift, at its limit, cannot**. It refuses past the
  limit and says why.
- **Tipping over**: only when the player turns the safe limit off for that machine, or the ground gives way in a blast. It ends on its side: crew hurt,
  nothing destroyed, and a recovery truck or crane rights it. Because the player must choose it, the button is the safeguard [A].
- **First needed by the grapple and the crane.** Digging itself does not need it, so it can follow the other three.

## 4. Tracks: wear and tension

Vehicle-side, since only vehicles have tracks. Caterpillar says a badly kept undercarriage can be more than half of a machine's maintenance cost
([Caterpillar](https://www.cat.com/en_US/articles/for-owners/what-to-know-about-excavator-undercarriage-maintenance.html) [S]).

| Reading | Moves with | Leads to |
| --- | --- | --- |
| **Track wear** | Distance, stony ground (the same ground reading as tyres' tread [code]), tight turns | Slower; more slack |
| **Tension** | Slackens with wear; a service tightens it | Too slack: **the track's health falls towards the thrown track we already have** (`Mobility.ThrownTrack` [code]) |

- A thrown track stays the one way a track stops a vehicle. Wear gives it a cause the player can see coming.
- A tracked machine carried on a low loader wears nothing. That is the real reason low loaders exist, beside speed [C].
- **Tanks would feel it too**, including other authors'. So tracked war vehicles get it at a third of the rate [A], and raiders' vehicles not at all.

## Smaller pieces [A, the agent's own ideas]

| Idea | For | Why |
| --- | --- | --- |
| **Grease points**: joints wear unless greased now and then; an automatic greaser halves it | Fossor, crane, dozer | The daily job of any real digger; keep it to one service line, or it becomes a chore |
| **Screed heaters**: plates must be hot before laying | Paver | A warm-up that rewards planning; shares the heated hopper's heat |
| **Drum vibration**: on for stone, off near buildings | Roller | Faster rolling, but shakes nearby walls and sleepers |
| **Dust**: dry digging throws dust, a water spray settles it | Fossor, dozer, crusher | Uses water; filters clog sooner without it |
| **Reversing beeper and work lamps** | All | Colonists step clear; the loudness systems already exist |
| **Hour meter**: hours at work, on the Systems tab | All | One number says when service is due, as on every real machine |

## A few generations ahead

The owner asked on 18 Dec 2026: "Should we be looking a few generations ahead too?" **On paper, yes; in code, only what a machine uses now** [A]. What
must survive, checked for each system:

| System | Sisters (dozer, crane, a dock gate) | Electric or crewless | Vacuum, seabed, a next game |
| --- | --- | --- | --- |
| **Hydraulics** | Drive is an input, so a building fits | An electric machine simply has no hydraulics system; jobs ask "what can do the work", not "what is the oil pressure" | Cooling reads the host's surroundings, so no air means no air cooling |
| **Wearing tools** | Wear is on the tool | Unchanged | Ground hardness is data |
| **Balance** | Several booms, one at a time | Unchanged | Gravity is a figure in the rule |
| **Tracks** | Any tracked vehicle | Unchanged | – |

**One thing to change now because of this:** the rig, survey truck and tipper read `hydraulicSupply` directly [code]. They should ask one question, *how much
of its power to work does this machine have?*, which hydraulics answers today and electric rams could answer later.

## Cost to run

- All of it runs in the look every machine already takes, once every 250 ticks, and rests with a machine at rest [code]. Four readings more on a working
  machine, none on a parked one.
- Tool and track wear add one read for each cell worked or crossed, which tyres already do.
- Raiders' vehicles keep the light tier: none of this runs on them.
- **There is no room to spare.** The vehicles' look alone takes about 0.09 ms a tick, nearly twice the whole model's budget, and the five recordings of 12 to
  18 Dec 2026 show hardly any fall ([what it costs now](machine-systems.md#what-it-costs-now)). **So that cost is looked into before these readings go on
  every heavy vehicle.**

## Other factions' vehicles

- **In a raid**: nothing runs; a hit on hydraulic lines leaks as today.
- **Parked at a base**: dark and at rest.
- **Captured**: readings start at figures a used machine would have [A], so a captured digger wants a service.

## As built (18 Dec 2026)

Framework 0.784.0 and D'thorga Vehicles 0.166.0, the finishing plan's step 1. Every figure is authored [A].

| Piece | Where | What it does |
| --- | --- | --- |
| **The body** | `mods/PhobosFramework/Common/Defs/Phobos/Framework/Hydraulics.xml` (`PhobosMachineBody_Hydraulics`) | Fluid, pressure and supply as before; **oil temperature**, **dirt in the oil** and **hose wear** new; **power to work** worked out from them |
| **On a vehicle** | `Systems_Fluid.xml`, `PhobosVehicleSystem_Hydraulics` | The body, with its roles, part hits and one mechanic's **hydraulic service** (oil, filter and hoses at once) |
| **On a building** | `mods/PhobosVehicles/Defs/Phobos/Vehicles/Harbour/DryDock.xml`, `PhobosVehicles_DockGateHydraulics` | The body, with three builders' services: the filter, the hoses (which also refills the oil), and a top-up |
| **The drive** | `Machines/MachineDrive.cs` (`Input_Drive`, `Input_Work`) | A vehicle's engine running, or a building powered and switched on; and how much of the time its working gear worked |
| **Power to work** | `MachineWorkPower.Of` | What the Talus's body and grab, the Kelly, the Datum's boom and the dock gate's pumps ask, in place of hydraulic supply |
| **Wearing tools** | `Rules/ToolWearRule.cs` | Loss by hours, pace, the ground's hardness and the wear setting; a blunt tool at 75 %, then 50 % |
| **Balance** | `Rules/BalanceRule.cs` | ISO 10567's chart from a machine's weight, counterweight, edges and lift; less over the side and on soft ground; can lift, at its limit, cannot |

- **The stages**: steady work holds the oil about 45 °C above the air, so it runs hot only in weather over about 37 °C. Oil over 82 °C works at 75 % and ages the hoses up to twice as fast; at 95 °C it rests until cool, with oil smoke. Dirt from 0.7 slows the work to 85 %, and
  blocked from 0.9 to 70 %, and wears the pump. Hoses weep from 0.7 and burst at 0.95, losing a quarter of the oil at once and more each hour.
- **Heat, dirt and hose age come from work only**: driving or idling adds none. A building's oil cools toward the air round it; a vehicle's too.
- **What the dock gate does with it**: the pumps flood and drain at the gate's power to work, and hold, saying why, while it is below the hydraulic floor (the vehicles' 0.2).
- **The drill bit is the first wearing tool**: its 0.25 an hour is kept, now scaled by **"How fast they wear"** and stopped by **"Parts of working machines wear"** off, as every
  other wear is; a bit below half its health drills at 75 %, below a quarter at half.
- **Not built yet**: the ground read for dirt and tool wear (dust and rock wear alike for now), which waits for the Fossor; the balance rule's shading and
  refusals, which wait for the grapple and the crane. **Two jobs sharing the pump's flow and a burst hose's oil on the ground** came in Framework 0.785.0
  ([the owner's answers](#the-owners-answers-18-dec-2026)).

## The owner's answers (18 Dec 2026)

Asked by question cards on D'thorga Companion's Decisions page the day step 1 was built. Every option offered is kept here. [O]

| Card | Options offered | The agent's lean [A] | The owner chose [O] | Built |
| --- | --- | --- | --- | --- |
| `wm-effects-setting-buildings` | One setting for both, as built (relabelled "Machine effects" later); a setting of its own for buildings | Its own | **A setting of its own for buildings** | Framework 0.785.0: **Fault signs on buildings**, on or off (a fault's sign is never thinned, so Light would do nothing on a building) |
| `wm-burst-oil-burns` | A puddle of oil that burns, as spilt chemfuel does; a puddle that only needs cleaning; no puddle, as built | A puddle that burns | **A puddle that burns as the default, with the choice left to the player as a setting** | Framework 0.785.0: **Oil from a burst hose**, the card's three options (`Effect_Spill` on the burst stage, three puddles at the burst and three an hour while oil is left; two filth Defs drawn with the game's fuel puddle, tinted). The burning one is the game's `LiquidFuel`, so it lights only from a fire that reaches it and soaks away in about 1,500 ticks unless more lands [A: the machine's own heat never lights it]. Where a puddle lands among the cells by the machine is the game's random pick, as its own filth is; how many is exact |
| `wm-flow-sharing` | Build it with the Fossor; build it now, for every machine; leave it out | With the Fossor | **Build it now, for every machine** | Framework 0.785.0: jobs at once split the pump's flow evenly (`HydraulicsRule.FlowShare`, `MachineWorkPower.Each`); a vehicle counts its hydraulic jobs working at each look, a building runs one. No machine runs two yet |
| `wm-hydraulic-figures` | Keep them as built; halve the heat, dirt and hose ageing; double them | As built | **Keep them as built, as a setting for the player with as built the default** | Framework 0.785.0: **How hard hydraulics run**, gentler, as built or harsher, a factor on the three flows (`Input_HydraulicPace` in `Machines/MachineDrive.cs`, `HydraulicsRule.Pace`); dirt and hoses still follow "How fast they wear" too |
| `wm-ground-wear` | Read the ground with the Fossor; read it now for the Kelly's bit; hours only | With the Fossor | **Read the ground with the Fossor** | Waits for the Fossor's digging |

## Who chose what

- **Owner**: all four systems; one model, extended rather than copied; the look ahead.
- **Agent**: every stage, figure and service; balance coming last; tracks worn at a third on war vehicles; the smaller pieces.

## What a next game would need

Readings, wear and the balance rule are game-free. A next game brings the drive, the ground's hardness and the words.

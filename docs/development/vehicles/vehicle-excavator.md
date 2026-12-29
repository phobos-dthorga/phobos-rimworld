# The Fossor excavator, and the machines that work beside it (18 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** the Fossor, digging by order, quarrying, demolition with its tools, earthworks,
and its sounds (F0 to F4). **Not built:** quarries and contracts on the world map (F5), raiders who dig (F6), the road paver and
roller (designed and answered), and the other sister machines. **Waits on:** the owner's go for each.

**Where it came from** [O, 18 Dec 2026]: "something I've desired for a while; an excavator! And I think too with our asphalt layer we've been
designing, this gives us the right motive to perhaps design some more unique systems/parts for our vehicles".

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[S]** a named source, linked; **[code]** read in our code, the game's or another mod's, in our own words.

**The name:** *fossor* is Latin for digger; the fossors dug the Roman catacombs [C]. The name is the owner's choice [O].

**Also in this file, each a record of its own until 30 Dec 2026:**

- [The road paver and roller: vehicles that lay asphalt roads on the world map (17 Dec 2026)](#the-road-paver-and-roller-vehicles-that-lay-asphalt-roads-on-the-world-map-17-dec-2026)

## Read this first

- **It is slow.** A real machine of this class travels at about 5.7 km/h [S]. On a map that is fine. On the world map it needs the
  [low loader](#low-loader-trailer), which is why that sketch should be built soon after it [A].
- **Digging is one job, not many** [A]. The dry dock's basin, a grave and a ditch are all ordinary build orders on ground that can be dug. The
  Fossor adds its work to the order, whatever it is for, so none of those things needs to know an excavator exists.
- **Digging only.** In the dock it finishes the basin. The floor after it takes steel and a builder's hands (confirmed by the dock's own
  session, 18 Dec 2026 [code]).
- **Thick mountain roof can still come down.** Mining out support collapses a roof for an excavator as for a pick. It warns before starting on
  a marked cell that would leave a roof unheld; it does not stop the player [A].
- **The arm turns but never lifts** towards the camera: an overlay can only turn flat ([animation research](../archive/vehicle-animation-research.md)
  [code]). The design reads as an arm swinging between the face and the truck, which is what is seen from above anyway.
- **It carries no weapon.** An excavator is unarmed in reality, so it stays unarmed.
- **New systems are not written here.** Hydraulics, wearing tools, balance and tracks are in
  [working machines' shared systems](../archive/vehicle-working-machines.md), for every machine that wants them.

## The owner's choices

By question card, 18 Dec 2026. Every option offered is listed.

| Question | Options | Answer [O] |
| --- | --- | --- |
| **Which machine** | 21-tonne tracked · Wheeled military engineer · Tracked now, wheeled later · Small 8-tonne | **Tracked now, wheeled later** |
| **First jobs** | Quarry rock and load tippers · Dig the dry dock and ground · Earthworks for defence · Demolish and clear | **All four** |
| **Changing tools** | Quick coupler in the field · Upgrade tree, one at a time · All fitted at once | **Quick coupler in the field** |
| **Sketches beside it** | Bulldozer · Mobile crane · Low loader trailer · Floodlight tower trailer | **All four** |
| **Name** | Dipper · Fossor · Spoil · Berm | **Fossor excavator** |
| **Whose skill sets ore yield** | The driver's, with a machine loss · The driver's, as with a pick · Fixed by the machine | **The driver's, with a machine loss** |
| **Raiders with one** | Not yet, look again later · Yes, with a setting · Never | **Yes, with a setting** |

## The four questions

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | Quarry a hillside into waiting trucks, dig a dry dock in about a day instead of weeks, put up earth banks before a raid, clear a ruin by lunchtime |
| **What does it stop?** | Work that size being a colony's whole season. It also ties up one driver, fuel, tools and a machine too slow to rescue in a hurry |
| **What does it change?** | Where a base can go, how stone is gathered, and what a tipper is for: the Talus finally has something that can fill it |
| **Who outside it notices?** | The Talus beside it, the builders whose orders shrink, the raiders who meet a ditch, the people it wakes at night, and the mountain overhead |

## The real machine

The Caterpillar 320 stands for its class [A]. The figures came through web search summaries of these pages on 18 Dec 2026, and variants differ:
**check each on the page before it is shown to players.**

| Figure | Value | Source |
| --- | --- | --- |
| Weight | 21,300 kg | [Caterpillar 320, Tier 3](https://www.cat.com/en_MX/products/new/equipment/excavators/medium-excavators/126534.html) [S] |
| Engine | 117 kW | the same [S] |
| Force at the bucket, at the arm | 150 kN, 106 kN (ISO) | the same [S] |
| Deepest dig | 6.72 m | the same [S] |
| Turning of the house | about 11 turns a minute | [Caterpillar 320](https://www.cat.com/en_AU/products/new/equipment/excavators/medium-excavators/126532.html) [S] |
| Hydraulic flow, oil, fuel | about 429 L/min, 234 L, 345 L | Caterpillar's pages and dealers' copies; not traced to one sheet, **unverified** |
| Travel | 5.7 km/h | a dealer's listing, **unverified** |
| Bucket | 1 to 1.2 m³ | [Zeppelin's copy of a Cat 320 sheet](https://zeppelin.sk/userfiles/dokumenty/cat_320_specs.pdf) [S] |
| Fuel at work | about 15 L an hour | [C] |

**How much it moves.** The teaching formula is bucket volume × fill × cycles an hour × efficiency
([King Saud University, CE 419](https://faculty.ksu.edu.sa/sites/default/files/3.CE419-Ch3.1_0.pdf) [S]). Fill is about 100 to 110 % in moist loam,
60 to 75 % in well-blasted rock and 40 to 50 % in poorly blasted rock
([a Caterpillar-based table](https://www.slideshare.net/example43/construction-equpment-chapter-2pdf) [S]). **That ratio is the design**: the same machine
is twice as good in soil as in rock, unless the rock is broken first.

### Work rates in play [A]

Against one ordinary worker at full speed. Real machines beat a spade by hundreds of times [C]; these are far gentler, so that people still matter.

| Ground | Digging bucket | Rock breaker | Ripper |
| --- | --- | --- | --- |
| Soil, sand, gravel, mud | × 12 | – | × 4 |
| Packed dirt, old asphalt, rubble | × 6 | × 5 | × 10 |
| Soft stone (sandstone, limestone) | × 2 | × 6 | × 5 |
| Hard stone (granite, slate, marble) and ore | × 1 | × 5 | × 1.5 |
| Walls marked for deconstruction | × 2 | × 4 | – (shear: × 8) |

**The dock as a check.** The basin is 11 by 49 cells at 1,000 work a cell [code]: 539,000 work, or about 216 hours of one person's unbroken
digging. At × 12 that is **about 18 hours**: a hard day and night for one machine and a relief driver.

## The jobs, in build order

### 1. Quarry rock and load tippers

- **Orders are the game's own**: it works cells marked with Mine or Mine Vein [code]. No second kind of order.
- **How rock is finished**: its work goes in as mining damage through `Mineable.Notify_TookMiningDamage`, and the last blow through
  `DestroyMined`, so ore counts, yield and "struck ore" letters all come out as the game's own [code].
- **Yield** [O]: the driver's own mining yield, times 0.9 [A], because a bucket is less careful than a pick. Good miners stay valuable, and picks
  still win on rare ore.
- **Loading**: what falls goes into a vehicle beside it if one has room, under the Talus's own limits (`GrabRule` in
  `src/PhobosFramework.Vehicles/Rules/TipRule.cs`, `VehicleLoadOut`) [code]. No truck, and it falls where it would have.
- **The pair**: one Fossor and two Taluses keep each other busy. Every ninety or so chunks a truck leaves and the next pulls in, which the
  depots and autodrive already do ([Talus](../archive/vehicle-tipper-hauler.md)).

### 2. Dig ground

- **Anything built by digging**, held as a list in data: the dock basin, graves, ditches, and any other mod's dug terrain a row names. It
  adds work to the order's frame, up to finishing it; the dock's code reads only the terrain left behind, so nothing there changes [code].
- **Graves after a raid** come with this for nothing: mark the plots as always and it digs the row. Burying stays people's work.
- **Topsoil**, later: strip and lay good soil, if [farming soil](../farming/farming-soil.md) wants it.

### 3. Demolish and clear

- Works **Deconstruct** orders with the same refunds as a builder [A], chunks and rubble into the truck beside it.
- Tears up floors marked for removal, old roads and broken asphalt first among them.
- Knocking down another faction's ruin works the same; a wall someone still holds is the game's attack, not a job, and it does not do that.

### 4. Earthworks for defence

Last, because these are new things on the map where the other three use what exists.

| Piece [A] | What it does | Cost |
| --- | --- | --- |
| **Ditch** | Slow to cross on foot; a wheeled vehicle must go round, a tracked one crosses slowly | Digging only |
| **Earth bank** | Good cover, stops no one; needs the soil from a ditch or a pit beside it | Digging only |
| **Firing position** | A three-sided bank a vehicle backs into: its sides are covered, its front and turret are not (as built: the bank runs along both sides and across the front, low enough for the turret to fire over it, the back open: [F4 as built](#f4-as-built-22-dec-2026)) | Digging only |
| **Bund** | A low bank round tanks that holds a spill and a pool of fire inside it ([tank farm](../archive/tank-farm.md)) | Digging only |

People can dig all four by hand at the ordinary rate. **The machine is faster, never the only way** [A].

**Real use**: the US Army's wheeled excavator is described as the main tool for digging individual fighting positions (an Army engineer
publication, through a search summary of 18 Dec 2026; the article itself was not traced, **unverified**).

## Its tools

Real items, in a weight the crew notices. One on the arm; others in its own rack (two at most [A]), on a truck, or on a shelf.

| Tool | For | What it uses up |
| --- | --- | --- |
| **Digging bucket** (comes with it) | Soil, loading | Teeth |
| **Ditching bucket**, wide and smooth | Ditches and banks at × 1.5; useless in rock | Its edge, slowly |
| **Rock breaker** | Stone, concrete | Its point, quickly; runs the oil hot |
| **Ripper** | Frozen and packed ground, old asphalt | Its tip |
| **Grapple** | Chunks, logs, wrecks; loads twice as fast, digs nothing | Little |
| **Demolition shear** | Walls, steel, wrecks for scrap | Blades |
| **Auger** | Post holes, footings [later] | Its bit |
| **Plate compactor** | Road and dock ground before laying [later, with the paver] | Little |

- **The quick coupler** is an upgrade. With it the driver swaps a tool from the seat in a few game minutes (F3 as built); without it, a swap is
  work at the machine that several people can share [A].
- **Two fitting sizes, set now because changing them later would hurt**: light and heavy. The Fossor takes heavy; the wheeled sister and a
  farm tractor would take light. A tool names its size and what it does, never the machine [A].
- **Breaking rock is hard on the machine in real life too**: a breaker heats the oil and shakes the arm [C], so it is the tool that makes
  the oil cooler worth buying.

## What it reuses, extends and adds

| Piece | Verdict | Why |
| --- | --- | --- |
| Vehicle systems (engine, cooling, oil, electrics, driver) | **As they are** | It is a heavy diesel |
| Hydraulics, tool wear, balance | **Extended in the core**, as rows of the one machine model | [Working machines](../archive/vehicle-working-machines.md) |
| `CompPhobosSetUp`, `HingeRule` | **As they are** | A set-up vehicle with parts that swing |
| `CompPhobosRigWork` | **Extended**: work done from the seat | Today its worker stands beside it [code]; here the driver is in the cab |
| `CompPhobosFieldRun`, `IVehicleFieldWorker` | **Reused in shape** | They already drive a vehicle through a list of cells with its driver aboard, and stop for enemies or a full hold [code] |
| `GrabRule`, `VehicleLoadOut`, depots | **As they are** | The Talus's loading |
| `ResumableWork`, `ManyHandsRule` | **As they are** | Work left is held on the order; people may dig the same trench beside it |
| `PhobosTool` items and the coupler | **New, in the core** | A fixed crane or a tractor could hold them later |
| The house and arm as overlays | **New, vehicle-side** | Only it has them |

**One seat, one driver**: the digging is truly one pair of hands at the levers. Everything round it (swaps without a coupler, servicing, refuelling)
is shared.

## Parts, by role

Ours first; other mods' parts stand in where a row of the supply table says so.

| Role | Part | If it fails |
| --- | --- | --- |
| Engine, cooling, fuel, electrics | The heavy diesel's existing roles | As any heavy vehicle |
| Hydraulic pump, lines, **cooler, filter** | Pump and lines exist; cooler and filter are new with the shared system | Slower, then no digging |
| Boom, arm and bucket rams | Hydraulic actuators (exists) | Digging slows; none left, none done |
| **Slew ring and motor** | New | It can dig but not swing, so it no longer loads |
| Tracks, left and right | Existing, with wear from the shared system | A thrown track stops it, as today |
| Counterweight | Steel and concrete, nothing to fail | – |

## Upgrade tree [A]

Every node moves a figure and, where it can be seen, is drawn. Links only where one does nothing without the other.

```mermaid
flowchart TB
  QC[Quick coupler] --> TR[Tool rack: two tools aboard]
  QC --> TILT[Tilting coupler: banks and ditches faster]
  AUX[Auxiliary hydraulic circuit: breaker, shear, grapple] --> COOL[Oil cooler: breaker all day]
  LONG[Long arm: reach 4 cells, lifts less] ---|either/or| SHORT[Mass arm: reach 2, digs harder]
  CW[Heavy counterweight: lifts more, slower]
  WIDE[Wide tracks: soft ground] ---|either/or| ROCK[Rock tracks: stony ground wears less]
  CAB[Falling-object guard: cab survives a roof fall]
  LAMP[Work lamps on arm and cab]
  GRADE[Grade control: needs no skill to dig true]
  GREASE[Automatic greasing: joints wear half as fast]
```

- **Auxiliary circuit first** is physical: powered tools have nothing to run from without it.
- **The falling-object guard** is the upgrade for mountain bases.
- **Armour** comes from the existing vehicle armour kits, as on our service trucks.

**As built (18 Dec 2026, Vehicles 0.167.0):** grade control only; the rest wait for later slices. **F2 (19 Dec 2026)** added the
auxiliary hydraulic lines, drawn along the arm from a valve block at its foot, and the oil cooler, which needs the lines and sits inside the
house, so it is not drawn; its icon is the oil cooler fitting's. **F3 (20 Dec 2026)** added the quick coupler and the tool rack, which needs
it, in a column of their own. Neither is drawn: the coupler is hidden under the tool's hinge at this size, and the rack is not drawn for now (the
owner's card of 20 Dec 2026). Their icons stand in from the Fossor's own bucket pictures until local icons are made (`dig-arm-icons.json`).

The tree, kept current from the Def: [Fossor excavator](upgrade-trees.md#fossor-excavator).

## Other factions' vehicles

| Case | What happens |
| --- | --- |
| **In a raid on us** | **They may bring one to dig through a wall** [O], in slice F6, behind its own setting: [below](#raiders-who-dig) |
| **Parked at a base we attack** | A base with one is a prize: slow to drive off, worth a low loader. Its tool is whatever it was left with |
| **Captured** | Works as ours from the first day; its tools and wear come with it |
| **Cost with several** | Nothing while idle. At work, one look a job step; no search of the map each tick, since marked cells come from the game's own lists [A] |

### Raiders who dig

The owner's card of 18 Dec 2026: "Yes, with a setting".

- **The storyteller still chooses everything.** Only a raid it has already made a digging one (the game's sappers) may arrive with a digger, in place of some of
  its people and at the same strength. We never add, swap or enlarge a raid.
- **Slow, loud and worth taking** [A]: it crawls in at walking pace, is heard from far off, goes for the wall the sappers would have chosen, and digs at
  the same rates as ours. Stop the driver and it stops; take it and it is yours.
- **A ditch or a thrown track beats it**, so the defences of job 4 have a purpose.
- **Who has one**: industrial factions and up that the raid's own vehicles would suit. Raiders' vehicles come through VehicleRaid Framework, which stays optional:
  without it this does nothing. That mod has a wall-breaching way of its own, by gunfire, so **its code is to be read first**.
- **Setting**: "Raiders may bring digging machines", **off by default** [A], as the shared rule has it for high-risk behaviour.

## Art

- Paid pictures, with no stand-in. **The undercarriage, the house, the arm and each tool are separate pictures**, because the house turns on
  the tracks: bare body first, then each upgrade as its own overlay.
- The house turns in one-degree steps on one pivot, the arm is fixed to the house, and a tool sits on the arm's end. Reach is shown by two or
  three arm pictures (tucked, working, stretched), the way round the "cannot lift" limit [A].
- [Moving Parts: Core](https://steamcommunity.com/sharedfiles/filedetails/?id=3837406060) (Enzo) draws vehicles as 3D models, where an arm could truly rise. Its
  turning joints serve building turrets only today [code], it needs models we do not have, and it is switched off in the owner's list. **Noted, not planned.**

## Sketches for later

Short on purpose: each needs its own record and the owner's go.

### Wheeled engineer

The Fossor's sister [O]. Modelled on the JCB HMEE: up to about 60 mph on a road, with crew protection kits
([Wikipedia](https://en.wikipedia.org/wiki/JCB_HMEE), [JCB](https://jcb.com/en-us/products/defence-products/high-mobility-engineer-excavator) [S]).
Loader bucket in front, small arm behind. Digs at half the Fossor's rate, takes light tools, **keeps up with a convoy** and digs its firing
positions at a camp. Wheels, so none of the track system.

### Bulldozer

Pushes rather than lifts: a strip three cells wide, clearing trees, rubble and snow, spreading banks, ripping packed ground with a rear ripper. It
shares tracks, blade edges (a wearing tool) and hydraulics. **The best second machine** [A]: the Fossor digs, the dozer spreads, and the
[paver](#the-road-paver-and-roller-vehicles-that-lay-asphalt-roads-on-the-world-map-17-dec-2026) lays on what they leave. An armoured one is the classic breaching machine.

### Mobile crane

Lifts whole things: a wreck, a minifiable building, a gravship part, a hull section into the [dry dock](../archive/strategic-submarine-yard.md). It is the
balance rule's real home, with outriggers and a load chart. **Wait until something heavy needs lifting** [A]: without that it is a slow hauler. A column's shell or a furnace's bell would be that load (HM24 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md), design only).

### Low loader trailer

**Now a record of its own:** [the low loader](vehicle-low-loader.md) (19 Dec 2026), design only.

Carries one tracked machine behind a truck, so that a 5.7 km/h excavator crosses the world at the truck's speed. Uses the existing hitch and the
flatbed's pattern. New: driving a vehicle onto a trailer, weight passed to the tractor, and keeping the carried machine safe as a held vehicle.
**Recommended straight after the Fossor's first slice** [A].

### Floodlight tower trailer

A mast, four lamps and a small generator. Lights a work site at night so nobody digs at a darkness penalty, and burns fuel doing it. With Directional
Lights Framework its lamps throw real cones; without, round pools ([headlights](../archive/vehicle-headlights.md#directional-lights-framework-18-dec-2026)).
The smallest of the five to build, and it draws on the generator set's parts.

## Build slices [A]

| Slice | What | Done when |
| --- | --- | --- |
| **F0** (**built** 18 Dec 2026, Framework 0.784.0: [as built](../archive/vehicle-working-machines.md#as-built-18-dec-2026)) | Step 1 of the machine model's finishing plan: hydraulics, tool wear, balance in the core | The Talus, Kelly and Datum run on them with nothing lost |
| **F1** (Framework half **built** 18 Dec 2026, 0.787.0: [as built](#f1-as-built-18-dec-2026); the vehicle waits for its pictures) | The vehicle, the bucket, digging by order (job 2) | It finishes a dock basin cell and a grave |
| **F2** (**built** 19 Dec 2026, Framework 0.796.0, Vehicles 0.169.0: [as built](#f2-as-built-19-dec-2026)) | Quarrying and loading a Talus (job 1); the breaker and the auxiliary circuit | A marked hillside goes into trucks |
| **F3** (**built** 20 Dec 2026, Framework 0.813.0, Vehicles 0.170.0: [as built](#f3-as-built-20-dec-2026)) | Quick coupler, rack, remaining tools; demolition (job 3); a bucket gathering loose rock in reach (the owner's card fossor-loose-rock) | A ruin comes down into a truck |
| **F4** (**built** 22 Dec 2026, Framework 0.848.0: [as built](#f4-as-built-22-dec-2026)) | Ditches, banks, firing positions, bunds (job 4) | A raid meets a ditch |
| **F5** | World map: quarry halts and contracts ([road work](../archive/vehicle-road-work.md)), and world industry's mines ([world industry](../world/world-industry.md)); an open cut with a dredger is sketched as HM41 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md) | A contract names it |
| **F6** (after F4) | Raiders who dig, behind its setting | A sapper raid brings one |

Digging comes before quarrying because it is the smaller half and pays off at once in the dock.

## A few generations ahead

What must hold if its successors come: **an electric Fossor** (no engine, rams driven by motors), **a crewless one** ([autonomous
vehicles](../archive/autonomous-vehicles.md)), and one working in vacuum or on the seabed. So from the first slice [A]:

- the job asks "can it work, and how fast", never "is the engine on" or "is there a driver";
- tools name a size and a purpose, never a machine;
- saved names say what a thing is, not what drives it.

None of the three is built, and no empty hook is added for them.

## F1 as built (18 Dec 2026)

**The Framework half, Framework 0.787.0.** Built by the agent on the owner's brief of 18 Dec 2026; every figure is [A].

| Piece | Where | What it does |
| --- | --- | --- |
| Digging rules | `src/PhobosFramework.Vehicles/Rules/DigRule.cs` (tests: `DigRuleTests`) | Work over a stretch of ticks = a builder's 1.7 a tick x the tool's rate on this ground x the driver's pace x power to work (up to 1) x sharpness (up to 1). Reach, arm pose (tucked, working, stretched), heading and the house's turn |
| Ground kinds | `mods/PhobosFramework/Common/Defs/Phobos/Framework/Digging.xml`, `src/PhobosFramework/Machines/Digging.cs` | Soil (hardness 1, dust 1), packed (2, 1.25), soft stone (5, 1.6), hard stone (10, 2). Terrain and rock rows say which is which; a terrain with no row is soil if it is diggable, soft stone otherwise |
| What counts as digging | `PhobosDiggingDef` lists: the game's grave here; the dock basin in D'thorga Vehicles' `DockDigging.xml` | A data list, so another mod adds its own dug order in XML |
| Tools | `PhobosToolExtension` on the tool's ThingDef | A size (light, heavy) and a purpose (digging, ditching, breaking ...), wear an hour on its own ground, a rate per ground kind, blunt stages, and what renewing it takes |
| The arm | `CompPhobosToolArm` | Holds the tool, turns the house, picks the arm's picture by distance, wears the tool by `ToolWearRule.Loss` times `ToolWearRule.GroundFactor`, and offers a renewal button |
| Renewing | `WorkGiver_PhobosRenewTool`, `JobDriver_PhobosRenewTool` | Construction work; a builder brings the steel and fits new teeth. **One builder at a time**: the teeth are at one place, the arm's end, with room for one pair of hands |
| Digging by order (job 2) | `CompPhobosDigRun` | A self-driving errand on `CompPhobosVehicleRun`: drive to stand within reach, turn, dig every order in reach, move on. Asks "can it work, how fast" (tool, purpose, sharpness, `HydraulicRefusal`, `PowerToWorkEach`), never whether the engine is on. Builders can dig the same order beside it: both add to the same frame |
| Ground read for wear | the Kelly's bit (`RoadWork.Drill`), the hydraulics' dirt (`Input_GroundDust`) | The owner's card wm-ground-wear: the bit is made for soft stone, so hard stone wears it twice as fast; the oil's dirt follows the dustiest ground a hydraulic job works |

**The Fossor itself, Vehicles 0.167.0 and Framework 0.792.0.** Written after the picks, in one change (the owner's card
fossor-defs-before-art); the ground hardness figures stay as built, soil 1, packed 2, soft stone 5, hard stone 10 (card fossor-ground-hardness).

| Piece | Where | What it is |
| --- | --- | --- |
| The vehicle | `mods/PhobosVehicles/Defs/Phobos/Vehicles/Fossor/Vehicle_Fossor.xml` | 3 by 4 cells, 21.3 t and 117 kW as a real machine of its class [S, the record's real machine], move speed 4, 150 litres of chemfuel. Parts: house, two tracks, cab, engine, final drives, fuel tank, hydraulic pump, slewing ring, boom, boom rams, counterweight, wiring, lights. Loadout: tracked diesel, hydraulics. Every game figure [A] |
| The pictures | `Textures/Phobos/Vehicles/Fossor/` | Paid, the owner's picks of 18 Dec 2026 (house try 3, after the wording was rewritten: `paid-image-generation-rules.md`). Undercarriage as the body; house, three arm poses and the bucket as overlays that turn; grade control drawn on the house once fitted |
| Paint on the undercarriage only | the body's `CutoutComplexPattern` shader and its masks (`Fossor_*m.png`, main paint on the two yellow track-frame covers); the house, arm and bucket keep `Graphic_Single` with `Cutout` | **Owner's choice** (19 Dec 2026: "Give the undercarriage paint, keep the house yellow", Vehicles 0.168.0), replacing the agent's earlier no-paint choice. Vehicle Framework paints an overlay only when it is `Graphic_Rgb` with a mask shader (`GraphicOverlay`, 1.7), so the house stays yellow whatever is picked. The tracks and frame keep their drawn black and grey: only the coloured covers are a paint region (agent default) |
| Arm placement | `CompPhobosToolArm`: `armTuckedAt`, `armWorkingAt`, `armStretchedAt`, `toolBeyond`, `houseLooks` | Where each arm picture's middle sits along the heading, how far past the reach the tool is drawn, and pictures on the house per upgrade node, turned with it |
| The bucket | `Fossor/DiggingBucket.xml` | Heavy, digging; soil 12, packed 6, soft stone 2, hard stone 1 (times a builder's work); wears 0.5 an hour on soil; blunt below half (x0.75) and a quarter (x0.5); new teeth: 10 steel, 600 work. Made at a machining table, 150 steel; sold by parts traders as a spare (agent's choice) [A] |
| Research and bill | `Research.xml` (tracked excavator, 2,400, after tipper hauler); `Fossor/Bill_Fossor.xml` | Built from parts by role, as our other vehicles [A] |
| Upgrade tree | `Fossor/UpgradeTree_Fossor.xml` | Grade control only, for now |

**Not yet, as of F1:** its own engine and digging sounds ([built since](#its-sounds-as-built-24-dec-2026)); the other upgrade nodes; jobs 1, 3
and 4.

## F2 as built (19 Dec 2026)

**Framework 0.796.0 and Vehicles 0.169.0.** Built by the agent on the owner's brief of 19 Dec 2026 ("Done when a marked hillside goes into a
Talus"). The owner chose the yield (the driver's, times 0.9); every other figure is [A].

| Piece | Where | What it does |
| --- | --- | --- |
| Quarrying rule | `src/PhobosFramework.Vehicles/Rules/QuarryRule.cs` (tests: `QuarryRuleTests`) | A pick's damage a tick as the game's own (0.8 on natural rock, 0.4 otherwise) x the tool's rate x the driver's pace x power to work x sharpness. Yield: 0.9 of each blow's share, passed to the game's `Notify_TookMiningDamage`, which adds the driver's own mining yield. Whole figures carried as remainders, never dice |
| Rock as orders | `CompPhobosDigRun` | Rock under the game's **Mine** and **Mine vein** marks joins the run's orders; a vein floods as the game's does. The last blow goes through `DestroyMined`, so ore strikes, the mined-cells record and the tale are the game's own. The driver learns Mining |
| What ground rock is | `Digging.xml` `minedOtherwise`, `Digging.KindOfMineable` | A rock with no row of its own is hard stone (not soft stone, as a terrain with no row is) |
| Loading | `CompPhobosDigRun.AimAtTruck`, `EmptyBucket`; `CompPhobosTipper.TakesALoadFromAbove` | With a tool that `loadsWhatItDigs` (the bucket), what fell from the face is gathered and the house swings to the Talus in reach with most room. It goes in under the truck's own room and `GrabRule.CountForLift`; what does not fit stays where it fell. No truck, and it lies where it fell, as by hand |
| Balance | `BalanceRule` (now with the front gear's weight), `QuarryRule.SafeLiftKilograms`, the Fossor's `<balance>` | Its first reader. A full bucket past the safe load (75 % of tipping, 87 % of the hydraulics, less the tool) is not lifted out to the truck: a message says to bring the truck closer. Soft ground draws the tipping edge in (`QuarryRule.Firmness`, by the ground's path cost) |
| Roof warning | `CompPhobosDigRun.WarnOfRoof` | A run that will break out rock under a thick roof says how many cells, before it starts; the roof falls as the game's own mining makes it |
| Changing a tool by hand | `CompPhobosToolArm` (Change tool button), `SwapToolJobs.cs` | A hauler brings the chosen tool beside the machine; then builders work the swap at it, **several at once** (the work is held on the arm). The old tool is left on the ground. 1,500 work, or a tool's own `swapWork` |
| The breaker | `Fossor/RockBreaker.xml`, `PhobosTool_RockBreakerHeavy` | Heavy, breaking, powered: needs the auxiliary lines. Packed 5, soft stone 6, hard stone 5; no soil. Wears 5 an hour in hard stone; a new point: 15 steel. Leaves its rock lying. Made at a machining table (140 steel, 3 components, Crafting 6) and sold by parts traders, as the bucket is |
| Its pictures | `Textures/Phobos/Vehicles/Fossor/Breaker.png`, `RockBreakerHeavy.png`, `Fossor_AuxiliaryHydraulics.png`; `armLooks` in `CompPhobosToolArm` | The owner's paid picks of 19 Dec 2026 (card fossor-f2-pictures: wait for them). The breaker on the arm's end by purpose, as the bucket is; the lines along the arm at their own size from its foot, the same in every pose, rather than stretched to each arm picture (agent's choice) |
| Breaker heat and the cooler | `Systems_Fluid.xml` (the hydraulics' "tool heat" and "extra oil cooler" flows), `Input_ToolHeat`, stat `Phobos_HydraulicCooler` | The breaker's heat goes into the oil at the same factor as the arm's work; the cooler pulls it toward the air. Held to equilibrium about 72 °C above the air without the cooler (running hot in mild weather) and about 29 °C with it |

**The owner's cards of 19 Dec 2026:** fossor-f2-pictures, "Wait for the pictures" (they were picked the same day and went in with the
slice); fossor-loose-rock, "Yes, with slice F3"; fossor-lift-figures, "Keep them".

**Not yet:** the Change tool icon (local, queued in `dig-arm-icons.json`; a visible icon of ours stands in); loose rock gathered by a bucket,
with F3.

## F3 as built (20 Dec 2026)

**Framework 0.813.0 and Vehicles 0.170.0.** Built by the agent on the owner's go of 20 Dec 2026 ("Go for F3 and F4"; done when a ruin comes down
into a truck). Every figure is [A] unless marked.

| Piece | Where | What it does |
| --- | --- | --- |
| Kinds of work | `ToolWork` and `PhobosToolExtension.works`, `Digging.cs` | A tool lists what it works: dug orders, rock, buildings to demolish, floors, loose things to gather. A tool with no list works as before F3 (a digging bucket: dug orders and rock; anything else: rock), so another mod's tool keeps working |
| Ground for walls and floors | `Digging.xml`: `PhobosGround_Built` (hardness 6, dust 1.8), `builtOtherwise`, `floorOtherwise`; `Digging.KindOfBuilding`, `KindOfFloor` | A building reads as built walls and a laid floor as packed ground, unless a row names it. Tools' rates on built walls follow the design's table: bucket 2, breaker 4, shear 8 |
| Demolishing (job 3) | `CompPhobosDigRun.Demolish` (`CompPhobosDigRun.Orders.cs`) | Buildings under the game's **Deconstruct** mark, ours or nobody's (a ruin), not forbidden and with no fuse burning, join the run's orders. Their work is the game's own (its WorkToBuild, 20 to 3,000: `DigRule.DeconstructWork`, read in `JobDriver_Deconstruct`); when done it comes down as the game's does: the owner told, `Destroy(DestroyMode.Deconstruct)` for a builder's refunds, the driver's record, the marks off. A wall someone still holds is never a job |
| Tearing up floors | `CompPhobosDigRun.TearUpFloor` | Cells under **Remove floor** join the orders: the game's 200 work (`DigRule.FloorRemovalWork`, its `JobDriver_RemoveFloor`), then its own removal: a temporary floor, or the top layer with its leavings; filth, snow and sand cleared |
| What fell goes into the truck | `StacksNear`, `LiftWhatFell` | Generalised from F2's yield: every haulable stack new round the cells after a face, wall or floor comes away, lifted by a tool that `loadsWhatItDigs`, under the same balance and room |
| Loose rock in reach | `GatherInReach`, `Grab`; `gatherCategories`, `gatherThings`, `gatherTicks` | **The owner's card fossor-loose-rock** ("Yes, with slice F3"). With a truck with room in reach, a gathering tool lifts what it gathers lying within the arm's reach: outside storage, not forbidden, nobody on the way to haul it. It looks only round the arm, never across the map, and never drives to it. Bucket: chunks, a grab in 120 ticks; grapple: chunks and logs, in 60 |
| The quick coupler | `CompPhobosToolArm`: `quickCouplerNode`, `QuickSwapPossible`, `CompTickRare` | With it, and someone at the levers, Change tool is done from the seat in 250 ticks (a few game minutes, so it is seen; the agent changed its own "about a minute" for this): from the rack, or off the ground within the arm's reach. A tool further off is brought by a hauler first; with nobody aboard, builders still fit it by hand |
| The tool rack | `ToolRack` (a holder under the arm), `toolRackNode`, `rackSlots` 2 | Needs the coupler. On a change, the old tool goes into the rack if it has room, otherwise beside the machine. Change tool offers each racked tool and a way to set it down; the inspect panel lists the rack. **Not drawn for now** (the owner's card of 20 Dec 2026). Removing the upgrade sets its tools down |
| Choosing a racked tool | `ChangeToRackedToolFor`, `ChangeToBetterTool`, `DigRule.BetterTool` | On a dig, with coupler and rack, it changes to a racked tool when the arm's cannot work what is in reach or marked, or a racked one works the order in hand at least twice as fast (`DigRule.BetterToolFactor`). So a breaker breaks a face out, and the bucket then lifts the chunks into the truck, with no order between |
| The four tools | `Fossor/DitchingBucket.xml`, `Ripper.xml`, `Grapple.xml`, `DemolitionShear.xml` | **Ditching bucket**: dug orders and loose rock, soil 18 and packed 9 (half as fast again as the digging bucket), no stone. **Ripper**: dug orders, rock and floors, the design's rates (soil 4, packed 10, soft 5, hard 1.5); loads nothing. **Grapple**: powered, gathers chunks and logs twice as fast as a bucket, digs nothing. **Demolition shear**: powered, built walls at 8, leaves the refunds lying. All heavy, made at a machining table, sold by parts traders. The auger and the plate compactor stay [later], as the design has them |
| Their pictures | `Textures/Phobos/Vehicles/Fossor/` | Paid, two tries each, run in the session on the owner's card of 20 Dec 2026 ("Run them now"), about US$0.79 for 16; the owner's picks |

**The owner's cards of 20 Dec 2026:** F3's pictures, "Run them now"; the rack drawn, "Not drawn for now"; the background cleanup on the
processor beside the game, "Yes, run it now".

**Other factions' vehicles:** a captured Fossor keeps its rack and its tools; a raider's does none of this, as no raid runs a dig (F6).

**Not yet:** the coupler's and rack's own icons (local, queued); the rack drawn on the house; the auger and compactor. Job 4 came with F4.

## F4 as built (22 Dec 2026)

**Framework 0.848.0.** Built by the agent on the owner's go of 20 Dec 2026 ("Go for F3 and F4 (F3's session builds now; F4 follows after F3, as
its own session)"; done when a raid meets a ditch). No card or pick names it. Every figure is [A] unless marked, measured against the game's
sandbags (300 hit points, path cost 42, cover 0.6, 180 work and 5 cloth [code]).

**Gotchas first:**

- **Wheeled vehicles cannot cross a ditch or an earth bank, the player's own included** [A]. A colony that rings itself with a ditch must leave its
  trucks a gap or a bridge. Tracked ones crawl across.
- **A bank needs a ditch or a firing pit beside it** (side or corner, dug or only ordered): the design's "needs the soil from a ditch or a pit
  beside it", as a placement rule. A bund does not: it is low, scraped from the ground inside it [A].
- **A ditch and a firing pit are laid over the ground, as a floor is**, so the game's own **Remove floor** fills them in again, and the Fossor's
  floor-tearing does it too. The dock basin, by contrast, takes the ground's place.
- **What a bund holds is the burst's burning pool**, not the slow leak: a holed tank's puddles already lie at its foot (TF4). With a bund closed round
  the tank, the burst's flame and its spilt fuel reach only the ground inside the bund, as far as they would have reached anyway.

| Piece | Where | What it does |
| --- | --- | --- |
| The pieces | `mods/PhobosFramework/Common/Defs/Phobos/Framework/Earthworks.xml`, on the game's **Security** tab | **Ditch** (terrain, layered): path cost 40, 600 work. **Earth bank**: cover 0.65, 600 hit points, path cost 50, pass-through, 900 work, must touch a ditch or pit. **Firing pit** (terrain, layered): path cost 6, 600 work. **Bund**: cover 0.3, 400 hit points, path cost 25, 400 work. All on diggable ground, nothing hauled, nothing given back, no research. Listed in the digging list (`Digging.xml`), so the Fossor works their orders as a grave's |
| What each is | `PhobosEarthworkExtension` (`src/PhobosFramework/Machines/Earthworks.cs`) | Data on the Def: `wheeledCost` and `trackedCost` for vehicles, `givesSpoil` (ditch, pit), `needsSpoil` (bank), `holdsSpill` (bank, bund). Another mod's earthwork joins with the same extension |
| Vehicles meeting them | `EarthworkCrossing` (`src/PhobosFramework.Vehicles/Dig/Earthworks.cs`) | At start-up, every vehicle design of any mod gets a cost for each earthwork in Vehicle Framework's own tables (`customTerrainCosts`, `customThingCosts`), which its path grids read for each map [code]: nothing runs in play. Tracked or wheeled is read from the design's part names, as the thrown track and burning tyres read it. Ditch: wheeled 10000 (no way through), tracked 80. Bank: wheeled 10000, tracked 120. Bund: wheeled 60, tracked 30. A cost the vehicle's own Def gives is left as its author wrote it |
| The bank's soil | `PlaceWorker_PhobosSpoilBeside` | A bank may be laid out only on a cell touching (8 ways) a ditch or a pit, its terrain or its blueprint or frame |
| A vehicle's firing position | `DigIn`, the **Dig in** button on a land vehicle of ours; `EarthworkRule.FiringPosition` (tests: `EarthworkRuleTests`) | Pit blueprints under the vehicle as it stands, then bank blueprints round its two sides and its front, corners included, one cell out; the back left open. Cells that cannot take an order are passed over and counted in the message. Greyed while the vehicle moves. Cover comes from the bank, as the game's cover (and Combat Extended's heights) give it; the pit itself changes no figure |
| The bund's hold | `Earthworks.Held`, `EarthworkRule.Held` (tests); `CompPhobosPlantBreaches` | Liquid runs from the tank's footprint cell to cell side by side (as the game's rooms join), stopped by a bund, a bank or anything filling a cell whole (a wall, rock, another tank); held if it reaches neither the map's edge nor more than 900 cells. Destroyed with fuel in it, a bunded tank's flame explosion and its fuel puddles are given only the held cells within its radius (the game's own `overrideCells`). Its panel says "Inside a bund", looked at at most once an in-game hour; the burst message says the bund holds the pool. Dust from a silo is not held |
| Raids meeting a ditch | `MapComponent_PhobosEarthworks` | Seen-in-play only: with the notes on, every 250 ticks it notes the first of the colony's enemies standing in a ditch (row 2944); with them off it costs a look at the setting |
| Pictures | `scripts/art/draw_earthworks.py`; `Textures/Phobos/Framework/Earthworks/` | The bank's and bund's linked atlases, blueprints and menu icons, and the Dig in button, drawn by script as the pipes' atlases are, because sixteen tiles must meet exactly: a ridge of earth lit from the north, with clods, stones and grass from a fixed seed. The ditch and pit use the game's own mud and packed dirt surfaces by path, tinted, as the dock basin does |

**The four questions.** It **lets** the player shape a raid's way in: a ditch to slow people and turn wheeled vehicles away, banks to fight from, a
vehicle dug in hull-down, and bunds so a burst tank burns where it stands. It **stops** a ring of earthworks being free: every cell is work, a bank
needs a ditch beside it, and the colony's own trucks are turned away by its own ditch. It **changes** what the Fossor and a colony's builders are for
before a raid, and how a tank farm is laid out. It is **noticed by** raiders (on foot slower, in wheeled vehicles sent round; the game's and
VehicleRaid Framework's raiders path by the same costs), the colony's own vehicles, the fire a burst tank starts, and the builders who dig.

**Risk** [A]: low by the shared rule's grade. Nothing of the player's is lost; the one surprise, a ditch turning their own wheeled vehicles away,
is seen on the map and in the piece's description. **No setting.** A bund only lowers a risk the tank farm already has.

**Other factions' vehicles:** a raider's vehicle meets the costs as ours do, since they are on the design, whoever drives it. A firing position is
the player's only: Dig in is on our vehicles' command bar. Raiders who dig wait for F6.

**Who chose what:** the owner chose all four jobs (18 Dec 2026) and gave the go; every figure, the bank's placement rule, layering ditches over
the ground so Remove floor fills them, wheeled vehicles being turned away by a bank, Dig in as the way to lay out a firing position, the bund
holding the burst's pool, the pictures drawn by script and no setting are the agent's, for the owner to revise.

**Not yet:** a tilting coupler (the design's "banks and ditches faster"); the pit lowering a vehicle's own height under Combat Extended; a ditch
filling with rain.

**Test rows** 2944 to 2947 in `docs/development/in-game-test-pass.md`.

## Who chose what

- **Owner**: the machine, its name, all four jobs, the field coupler, the sketches, the driver's yield with a loss, raiders allowed one behind a
  setting; records only in this session.
- **Agent**: every rate, weight and cost here, the slices and their order, two tool sizes, separate house and arm pictures, the warning before
  a roof falls, the 0.9 yield, and raiders' diggers off by default.

## What a next game would need

The rules (rate by ground and tool, fill, loading, balance) are game-free. A next game brings its own ground, its own orders and its own way of
drawing an arm.

## Its sounds as built (24 Dec 2026)

**Slice fossor-s7, Framework 0.882.0 and Vehicles 0.176.0.** Sixteen sounds, made with Stable Audio 3 Small SFX: eleven of the owner's picks of
24 Dec 2026, and the breaker, grapple and quick coupler of night 41. Each has an ID in the [sound catalogue](../art-and-sound/sound-catalogue.md). Loudness, reach and the
figures here are [A].

| Heard | When | Key the Def names |
| --- | --- | --- |
| Engine starting, idling, working, stopping, running dry; cab door | As our other vehicles: idling and working are blended by load, pitched by rpm | `PhobosEngineSoundExtension`, `soundOneShotsOnEvent` |
| The tool on its ground (loop) | While it digs, breaks, rips, shears or tears up a floor | `Dig` with the tool's purpose (`DigBreaking`, `DigRipping`, `DigShearing`), else `Dig` |
| The house turning (loop) | From a swing of 15 degrees or more until it points at its work, so a nudge along a trench is silent | `Slew` |
| Something loose lifted | Once, as it comes up | `GrabGrappling`, else `Grab` |
| The quick coupler locking | Once, as a tool goes on; a tool pinned on by hand has no sound | `Coupler` |

- **The pump runs under the tool and the turning** without a break between them, and ends when it drives on. Before this it growled until the
  whole order was done.
- **The breaker has three takes**, every one the owner picked: the game chooses one each time it starts hammering, never the same twice running.
- **Digging was evened out at export**, as its loop dipped for 0.4 s at a time, and a whine near 16 kHz was cut from the shear.
- **Left silent on purpose:** the loop while it reaches for loose things (`Gather`) has a key but no sound, so only the pump is heard until the lift.
- **Code:** `CompPhobosDigRun.Sounds.cs`; `DigRule.SlewHeard`. Any mod's digging machine can name the same keys.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (24 Dec 2026):** slices F0 to F4 are built, and so are its own sounds (slice fossor-s7, Framework 0.882.0, Vehicles 0.176.0;
[its sounds as built](#its-sounds-as-built-24-dec-2026)); F5 and F6 are not. **F4 (22 Dec 2026,
Framework 0.848.0; [F4 as built](#f4-as-built-22-dec-2026))**: ditches, earth banks, firing pits with a vehicle's **Dig in**, and bunds that hold a
burst fuel tank's burning pool (job 4), dug by hand or by the Fossor faster. **F3 (20 Dec 2026,
Framework 0.813.0, Vehicles 0.170.0; [F3 as built](#f3-as-built-20-dec-2026))**: it knocks down buildings marked to deconstruct and tears up
floors into a truck (job 3), lifts loose rock in reach into a truck, and has the quick coupler, the tool rack and four more tools (ditching
bucket, ripper, grapple, demolition shear) on the owner's paid picks. F2 (19 Dec 2026, Framework 0.796.0, Vehicles 0.169.0;
[F2 as built](#f2-as-built-19-dec-2026)): quarrying into a Talus, the breaker, auxiliary lines and oil cooler. F1 (18 Dec 2026, Framework
0.787.0 and 0.792.0, Vehicles 0.167.0; [F1 as built](#f1-as-built-18-dec-2026)): the vehicle, its bucket and digging by order. Its slices are
listed in `config/designs/fossor.json`. The owner's choices are [below](#the-owners-choices).

## The road paver and roller: vehicles that lay asphalt roads on the world map (17 Dec 2026)

**Status (17 Dec 2026):** designed, and **the owner answered its seven cards the same day** ([below](#the-owners-answers)): a paver and a
roller, two vehicles. The roller's card `rp-roller` is answered too: the paver's work counts in full only with the roller. Not built, and no art asked for. The owner's answer to the tank farm's card `tf9-asphalt-user` left paving to this record, with the generator hall and a
lime kiln burner as the other uses of piped asphalt ([TF9 options](../archive/tank-farm.md#tf9-options)).

**Where it came from** [O, 17 Dec 2026]: "a vehicle that did everything necessary to lay asphalt road in as few passes as possible,
really, and more importantly, do it capably on the world atlas at that where I figure is its real value." Before that the owner asked
whether real machines combine the paver and the roller.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
general knowledge, unsourced; **[S]** a named source, linked; **[code]** read in our code, or in another mod's decompiled code kept in
`.local/` and described in our own words.

### Read this first

- **Two vehicles, a paver and a roller** [O, card `rp-machines`]: the paver mixes, lays and gives a first pressing; the roller follows
  it and finishes the road. Each has its own picture.
- **It needs Rails and Roads of the Rim** (`mlie.railsandroadsoftherim`, on the owner's list [code]), the mod that builds roads on the
  world map from a caravan. Vanilla RimWorld builds no roads. The paver joins that mod's road crews and makes them faster; it never
  builds a road by itself.
- **Its asphalt comes from D'thorga Chemistry's crude column, which needs Rimefeller.** Without our asphalt it still works, paying
  the road's chemfuel as Rails and Roads asks [O, card `rp-without-asphalt`].
- **Two patches on Rails and Roads' code would be needed**, as its figures cannot be changed in XML [code]: one so the paver adds
  work, and one so asphalt stands in for the chemfuel. Each would need an entry in `config/patch-watch.json`.
- **Cargo inside a vehicle already counts for a road site** [code, not yet seen in game]: Rails and Roads takes a tile's materials from
  `CaravanInventoryUtility.AllInventoryItems`, the game's list of everything a caravan carries, which our convoy code already reads
  vehicle cargo through (`Stranding.ConvoyCargo`, `GarageService`). This answers the question the tipper's record and EM38 left open
  ([tipper](../archive/vehicle-tipper-hauler.md), "Decide (3)"), in code; the owner's test of 9 Nov 2026 would settle it in game.
- **Rails and Roads now declares 1.7** (updated 25 Nov 2026; the uploader last replied 15 Sep 2026; `workshop-research.py report`,
  17 Dec 2026). Our reading of its code is from its 1.6 folder (17 Nov 2026), so **its 1.7 code is to be read before building**.
- **The figures are gameplay figures.** A world tile stands for about 30 km [code, `project-direction.md`]. A real road that long
  needs hundreds of tonnes of asphalt [C]; Rails and Roads asks 300 chemfuel a tile, and the paver keeps to that scale.

### Real machines [S unless marked]

| Machine | What it does | What it gives this design |
| --- | --- | --- |
| A paver and rollers | The usual way: the paver spreads hot mix through its heated screed, and a steel-drum roller and a rubber-tyred roller press it after ([Wirtgen Group](https://www.wirtgen-group.com/en-lk/applications/road-construction/new-road-construction/asphalt-paving), [Wikipedia](https://en.wikipedia.com/wiki/Asphalt_paver)) | **The owner's choice**: a paver and a roller [O]; one roller stands for the real pair [A] |
| **Vögele's high-compaction screed** | Pressure bars pulse at about 68 times a second on the mat; Vögele's own claim is **up to 98 % compaction without rolling** ([Wirtgen Group](https://www.wirtgen-group.com/en-sk/products/voegele/technologies/screed-technology/high-compaction-technology/), [parts guide](https://parts.wirtgen-group.com/en-br/parts-guide/voegele/facts-voegele-screeds)) | One machine that lays and presses; offered as one machine, and not chosen [O] |
| **The Python 5000 pothole patcher** | One person cleans a hole, coats it, fills it with hot asphalt, rakes and rolls it, from the cab; the S5000 adds a generator to keep its asphalt warm overnight ([Roads & Bridges](https://www.roadsbridges.com/maintenance/pothole-patching/product/10592249/superiorroads-solutions-python-5000-pothole-patcher), [Equipment World](https://www.equipmentworld.com/roadbuilding/article/14960714/python-manufacturing-introduces-the-python-s5000)) | Everything in one machine, and a hopper kept hot |
| A paver with a roller built in | Patents only, no product found; they note the drum and the tyres do different jobs and the widths may not match ([US 7334964](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/7334964), [paving machine](https://patents.justia.com/patent/20170260702)) | Why the roller is a vehicle of its own, not a roller underneath the paver |
| Bitumen in blocks | Bitumen was long shipped in blocks or drums and melted in kettles on site [C] | How a paver far from home melts our blocks [O, card `rp-supply`] |

### What they are [A unless marked]

**A tracked paver** with a heated hopper, a mixer and a tamping screed: it mixes, lays and gives the first pressing in one pass. **A
roller** follows it with a vibrating steel drum, front and back, and finishes the road [O: "A paver and a roller"]. A steel tandem
roller stands for the real breakdown and finishing rollers [A, a simplification: real crews add a rubber-tyred roller too [S, above]].

```mermaid
flowchart LR
    tank[Heated asphalt tank] -- heated pipe --> hopper[Paver's heated hopper]
    blocks[Asphalt blocks in the caravan] -. melted, card rp-supply .-> hopper
    stone[Stone blocks in the caravan] --> mixer[Mixer]
    hopper --> mixer --> screed[Tamping screed] --> roller[Roller] --> site[Rails and Roads' road site]
```

| Part | What it does in play |
| --- | --- |
| **Paver: heated hopper** | Holds hot asphalt, 1,000 kg [A]: about four road tiles. Filled at home from the heated asphalt tank by heated pipe, as the launch silo is fed by the liquid pipe (TF7) [code: a machine may take a heated line's good]. **Left cold, it sets, and is warmed again as the line is** [O, card `rp-hopper-sets`] |
| **Paver: mixer** (a pugmill) | Takes the road's stone blocks from the caravan, as Rails and Roads already does [code] |
| **Paver: tamping screed** | Lays and gives the first pressing; with its driver the paver adds the work of three colonists [O, card `rp-work`] |
| **Roller** | Finishes the road behind the paver. **The paver's work counts in full only with the roller** [O, card `rp-roller`]: without it the paver adds half its work, as an unrolled road is not finished. It needs a driver of its own, any colonist |
| **Paver: engine** | Drives it, and keeps the hopper hot while it runs, its spare heat first, as the heated line takes the crude column's (TF8) [A] |

### How it meets Rails and Roads [code, read in its 1.6 folder]

- **Work**: a caravan's work on a road site is the sum, over its healthy free colonists, of their construction speed times their
  construction success chance; pack animals add at most as much again. **A vehicle adds nothing.** Too few colonists at the road's
  minimum construction skill cut the whole.
- **Materials**: each tile costs work and up to eight materials, a fixed list in its code (wood, stone, steel, chemfuel, plasteel,
  uranium and two kinds of component). An asphalt road tile is 1,800 work, 3,600 stone blocks, 600 steel and 300 chemfuel, scaled by
  biome, hills and winter. They are taken from the caravan's inventory in step with the work, and a shortage slows the work and stops
  the caravan.
- **Its own machine is a precedent**: the ISR2G item lets a crew skip the wood and stone (the advanced one the steel too), at a quarter
  of the work. So a machine that changes a road's cost and its work is already part of that mod's design.
- **The two places a patch would go** [A]: a postfix on the caravan comp's public `AmountOfWork`, adding the paver's share; and, for
  asphalt in place of chemfuel, a postfix on its public static `GetInSituModifier`, which already tells the site a material is not
  needed, with our own code then drawing the asphalt from the hopper in step with the work. Both live in a tie-in assembly loaded only
  with Rails and Roads.

### Figures to argue with [A]

- **Asphalt a tile**: 240 kg, the mass of the 300 chemfuel it replaces (0.8 kg a unit [code]). One crude column at full firing (139 kg a
  day) supplies a tile about every two days; at triple (418 kg) about one and a half a day.
- **Work** [O, card `rp-work`; the figure A]: the paver adds the work of three colonists at construction speed 1.0, while a crew member
  with the road's minimum construction skill drives it. **Without the roller the paver adds half that, one and a half colonists** [O, card
  `rp-roller`; the half is A]; the roller adds nothing of its own, but needs any colonist to drive it. A crew that loses its roller slows
  rather than stops.
- **Heat**: the hopper holds 150 °C and runs from 100 °C, as the asphalt tank does [code]; lagged, it sets in about a day without heat,
  so a night's rest does not set it, as Rails and Roads stops crews at night [code].

### What it changes for the player (the four questions)

- **Lets**: pave the routes the colony's trucks use, and use the crude column's asphalt for something lasting.
- **Stops**: a road crew with no driver, no stone or a cold hopper getting the paver's speed.
- **Changes**: what a road crew is (colonists, a paver, a roller, a stone wagon such as the tipper), and makes the heated tank and pipe the start
  of a supply chain.
- **Noticed by**: Rails and Roads' road sites and their messages; every later caravan on the road, ours and others'; the world travel
  speeds, once built ([WT2](../world/world-travel-speeds.md): an asphalt road keeps 80 % of a vehicle's road speed against 55 % for dirt); towns
  and client states reached by road; the crude column and the tank farm.

### Other factions' vehicles (the vehicles' rule)

- **In a raid on us**: no faction brings a paver, so nothing (agent's choice: pavers are not fighting vehicles).
- **Parked at a base we attack**: none stand there, as no faction is given one.
- **Captured or bought**: works as ours, as every vehicle mechanic does.
- **Cost with several**: nothing on a map; on the world map, one figure a road crew at its work, whether it has one machine or both.

### Upgrade tree (sketch) [A]

Each node moves a figure that changes an outcome, and each that can be seen is drawn on the paver (the shared rule on upgrades and
pictures). It is checked against the vehicle standard and `check-upgrade-trees.py` once it has Defs.

| Node | Link | What it moves | Drawn |
| --- | --- | --- | --- |
| Screed extensions | Free-standing | More work: a wider strip at a pass | Yes, at the screed's ends |
| Hopper lagging | Free-standing | Hours before a cold hopper sets | Yes |
| Melting kettle | Free-standing | Melts asphalt blocks from the caravan into the hopper [O, card `rp-supply`] | Yes, behind the cab |
| Roller: vibration | Free-standing, on the roller | More of the roller's share | No: inside the drums |
| Roller: water spray | Free-standing, on the roller | Keeps hot asphalt off its drums [C]; a water tank refilled by people (the accessory rule) | Yes, the tank |
| Work lights, on either | Free-standing | Paving at night, which Rails and Roads does not allow today: a third patch, and only if the owner wants it | Yes |

### Parts [A]

Ours first, other mods' as stand-ins (the vehicles' rule): the tracks, engine and hydraulics as on our heavy vehicles; new for the
paver, the screed plates (they wear as it works), the hopper's heater and the mixer's paddles; for the roller, its two drums and their
vibrators.

### Art [A]

The paid route, as for every vehicle in the game world (no stand-in art for vehicles): **two pictures**, the bare paver and the bare
roller, with each drawn node as its own overlay, planned before the first picture [O: two vehicles]. None is asked for until the build
has the owner's go.

### The owner's answers

The owner answered all seven cards on 17 Dec 2026 [O]; each took the agent's lean but the first. The eighth, `rp-roller`, asked after
the first answers, was answered the same day with the agent's lean [O].

| Card | Asked | The owner's answer |
| --- | --- | --- |
| `rp-machines` | One machine, a paver and a roller, or a train with a mixer trailer | **A paver and a roller** (the lean was one machine) |
| `rp-asphalt` | How our asphalt meets the road's chemfuel | **It stands in for the chemfuel** |
| `rp-work` | How much faster the paver makes a road crew | **The work of three colonists, with a skilled driver** |
| `rp-hopper-sets` | What a hopper that sets solid costs | **As the line: warm it again** |
| `rp-supply` | How a paver far from home gets more asphalt | **Melt blocks the caravan carries; a heated tanker later** |
| `rp-without-asphalt` | What it does in a game without our asphalt | **It pays the road's chemfuel, and adds its work** |
| `rp-home-map` | Whether it also lays asphalt floors on a map | **Later, after the world map** |
| `rp-roller` | What the roller adds to a road crew with the paver | **The paver's work counts in full only with the roller** |

**No card is open.** The answers above are carried into this record; the cards are gone from `config/decisions.json`. The build, and
any art, waits for the owner's go.

### Who chose what

- **The owner** [O]: a vehicle; every step of laying asphalt in as few passes as possible; its value on the world map; and the eight
  answers above, a paver and a roller among them.
- **The agent** [A]: everything else here, for the owner to revise: Rails and Roads as the road builder, the parts, the figures, the
  tree and the leans.

### Sources

- Rails and Roads of the Rim (Continued), Workshop 3271115410: Vampiresbane, continued by Mlie; original Roads of the Rim by Loconeko,
  RimRoads by Jecrell. Its 1.6 Defs and decompiled code, read 17 Nov and 17 Dec 2026, summarised in our own words
  ([Steam page](https://steamcommunity.com/sharedfiles/filedetails/?id=3271115410)).
- Vögele (Wirtgen Group): manufacturer's material; the 98 % is their own claim under ideal conditions.
- Python Manufacturing's Python 5000: trade press, and the
  [Caltrans report](https://dot.ca.gov/-/media/dot-media/programs/research-innovation-system-information/documents/f0016942-ca14-2338-finalreport.pdf),
  which tested one; the sources do not say why it was later taken out of service.

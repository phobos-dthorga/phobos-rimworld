# Ore trucks: survey, drill and haul

**The Datum survey truck finds a deposit, the Kelly drill rig brings it up, and the Talus tipper hauls it home and tips it into
storage, or gathers loose things by itself.** Part of D'thorga Vehicles. [Back to working vehicles](working-vehicles.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#working-vehicles), for working vehicles.
- **Set up needs someone aboard and the engine running**; then the crew may get out. **If the engine stops, the work stops.**
- **The drill rig burns close to 100 chemfuel a day**: its 160 tank lasts under two days. A grid within 6 cells of its power point
  runs it without fuel.
- **Drilling can bring insects**, as a deep drill does, and a faster rig meets them sooner. **Keep guards near it.**
- **The survey truck's large battery starts the engine by itself at 30%**, burning fuel with nobody at the wheel.
- **Spare parts in the tipper's cargo come off with a manual Tip.** Deliver and Gather leave them aboard.

- **Hard work heats the hydraulics.** Hot oil, a clogged filter or low oil slow the work; too far, it rests until the oil cools or a mechanic services it
  ([more](vehicle-systems.md#hydraulics-that-work)).

## Datum survey truck

![The survey truck driving, and set up with outriggers down and its arrays fitted](images/survey-truck-fitted.png)

1. **Research survey truck** (after Ground-penetrating scanner) and build it; it also takes 10 uranium.
2. **Park it outdoors with room beside it** and press **Set up**. Its boom swings out to whichever side is clear, about three cells
   out. If both sides are blocked, it says so.
3. **A colonist on Research work runs the survey**, at their research speed. The engine idles at about 6 to 8 chemfuel a day, or the
   truck runs at 700 W off a grid within 6 cells of its power point.
4. **Select the set-up truck to see what it has found**: the deep ore of this very ground, and how much is left of it.

**A first find takes about 7 hours**, ten times quicker than the game's scanner. Each later find on the same map takes longer than the
last (one and a half times, up to eight times), and longer still once [the ground runs down](prospecting.md#what-lies-deep-runs-down).

**Pictures of the upgrades** are in [the catalogue](vehicle-upgrades.md#datum-survey-truck).

| Upgrade | What it does |
| --- | --- |
| **Geophone array** (steel) or **radiometric probe** (40 uranium), not both | The array finds heavy deposits, steel above all, more often; the probe finds uranium far more often. Both survey a little faster |
| **Long-range array** | Searches nearby lands for one ore instead of this map, with no slowing (press **Long range**); a find becomes a place on the world map |
| **Powered array** | Three times as fast; 1,000 W from a grid or the battery |
| **Large battery** | Runs with the engine off; restarts the engine at 30% |
| **Work lights** | For working through the night |
| **Groundwater** (Dubs Bad Hygiene) | Shows the water while set up and marks the richest spot within 15 cells |

**With Rimefeller**, a set-up survey truck counts as the scanner a deep oil well needs.

## Kelly drill rig

![The drill rig on the road with its mast folded, and set up with the tall mast, power pack, diamond bit and work lights](images/drill-rig-fitted.png)

1. **Research drill rig** (after Deep drilling) and build it.
2. **Reverse it up to a found deposit: it drills the cell behind its rear.** Press **Set up**; a ring shows its reach.
3. **A colonist on Mining work drills**, with the game's portions and their Mining skill. What comes up lands beside the hole, or
   **in storage of yours within 3 cells** (a bulk bunker, a hopper, a shelf) that takes it and has room.

| Fit (one bit or the other) | Against a deep drill |
| --- | --- |
| Bare rig | 10 times: a steel lump that takes a deep drill a month takes about three days |
| **Diamond core bit** | 20 times |
| **RC (reverse-circulation) hammer** | 18 times on ore, 30 times once only stone is left |

- **Fuel**: drilling takes half its engine, so close to 100 chemfuel a day, nearly twice that in overdrive (a flat 40 a day with
  **Fuel use follows engine load** off). The **electric power pack** and a grid within 6 cells drill without fuel.
- **At night, without work lights, it drills at 80%.**
- **A blunt bit drills slower**: three quarters of its speed below half its health, half below a quarter.
- **With Rimefeller**, the **oil well kit** sinks a well where no ore is in reach, from steel in the rig's cargo and with what a
  derrick needs (a working console, or a scanner or set-up survey truck for deep oil). **Build a derrick over the well head.**
- **With Vanilla Chemfuel Expanded**, the **deepchem head** raises deepchem into a 300-unit buffer at ten times a pumpjack's rate.
  **Without it, deepchem stays in the ground.** Empty the buffer with a [tanker](bulk-tanker.md) loading deepchem within reach of its
  hose, or a deepchem pipe.

## Talus tipper truck

![The tipper with its standard, rock and bulk bodies](images/tipper-bodies.png)

1. **Research tipper hauler** (after Electricity) and build it.
2. **Load it through its cargo window**: 2,400 kg, such as 96 granite chunks or 4,800 steel.
3. **With a driver aboard and stopped, press Tip.** The whole cargo lands in the outlined half-circle behind it, spare parts
   included. A storage building of yours inside the half-circle takes what its settings allow, nearest cell first; when it is full,
   the rest of those things stay aboard.

**Pictures of the upgrades** are in [the catalogue](vehicle-upgrades.md#talus-tipper-truck).

| Upgrade | What it does |
| --- | --- |
| **Greedy boards** | +600 kg |
| **Rock body** or **bulk body** (one or the other) | Rock tips half as fast again; bulk carries 3,600 kg and tips slower |
| **Loading grab** | A small crane: lifts loose things in, and lets the truck [gather by itself](#gathering-by-itself) |

### The bulk bunker and the loading chute

Both on the **motor pool** tab, after **tipper hauler**.

- **Bulk bunker** (40 steel, 80 [cement](cement.md)): an open 3 by 4 bay, 8 things a cell, **96 chunks, one full load**. Back the truck's tail to the
  striped wheel stop at its open end and press Tip.
  - It starts set to take **chunks**, and **haulers fill it with chunks from the map** like any stockpile. To keep it for the truck,
    lower its priority or untick chunks.
  - Its goods lie on its cells like a shelf's, so **belts (VFE Factory), factory machines, paste dispensers and The Dead Man's
    Switch's automatic benches** take from it as from their own hoppers.
- **Loading chute** (30 steel): a one-cell funnel that drops what lands in it into a vehicle parked across its **spout** (outlined
  when selected). Feed it by belt or by hand. **It starts set to take nothing: tick what it should load.** With no vehicle there,
  it holds four stacks and the belt waits. Its picture is a stand-in.

### Deliver: unloading by itself

**Every storage building and stockpile has a Vehicles may unload here button. The bulk bunker starts with it on; everything else
off.** With a load aboard and a driver, **press Deliver**:

1. The truck drives to the nearest marked storage that takes something aboard and has room, backs up to it (a bunker from its open
   end) and tips **only what that storage takes**, then moves on to the next.
2. **Spare parts stay aboard**, and so does anything nothing marked takes or has room for.
3. **Drive back after delivering** (on to start, a switch beside Deliver) brings it back to where it started, facing the same way.

- **Deliver is greyed out with the reason** when nothing aboard can go anywhere.
- On a stockpile some may land just outside; haulers carry them in.

**Vehicles may load from here** (on every storage building, off to start) lets the loading grab lift goods out of it, so belts or
haulers can fill a bunker while the truck is away. The grab never lifts from another faction's storage or a thing a colonist is
about to carry.

### The loading grab

**With a driver aboard and stopped, press Work the grab.** It lifts loose things within 4 cells (the blue outline): up to 500 kg a
lift, every 20 seconds or so, the nearest thing and the same kind lying within 2 cells of it, so a heap of chunks comes up about 20
at a time.

- **It leaves stockpiles, shelves, forbidden things and corpses alone**, unless the storage has **Vehicles may load from here** on.
- It stops when nothing is in reach or the cargo is full. **It cannot tip while out**: press **Stow the grab** first.

### Gathering by itself

1. **Press Gather what** and choose what it fetches, as for a stockpile (it starts with chunks and raw resources). The buttons at the
   top keep it to one of your areas, and choose **where it unloads**: nowhere, **any marked bay** (nearest with room first, moving
   on as each fills), or one storage of yours.
2. **Put a driver aboard and press Gather.** It starts its engine, drives to the nearest pile, lifts everything you chose within
   reach, and moves on.
3. **When its cargo is full** it drives to where it unloads, tips what it gathered and goes back out. With nowhere to unload, it stops
   where it is.
4. **One message at the end** says what it gathered, what it tipped and why it stopped, and it switches off the engine it started.

- **It tips only what it gathers.** Spare parts and other cargo stay aboard.
- **If its one unloading place fills, the run ends.** Leave room, or set belts or haulers to empty it; **any marked bay** moves on
  instead.
- **It only takes loose things**, never under the fog. **To keep something where it lies, forbid it.**
- **Scattered chunks take a lift each and a drive between**; heaps come up fast.
- **It stops if enemies come**, engine running, so you can move it at once. Any other order ends the run too.

<!-- guide covers: Phobos_SurveyTruck, PhobosResearch_SurveyTruck at datum-survey-truck -->
<!-- guide covers: Phobos_DrillRig, PhobosResearch_DrillRig at kelly-drill-rig -->
<!-- guide covers: Phobos_Tipper, PhobosResearch_Tipper at talus-tipper-truck -->
<!-- guide covers: PhobosVehicles_BulkBunker, PhobosVehicles_LoadingChute at the-bulk-bunker-and-the-loading-chute -->

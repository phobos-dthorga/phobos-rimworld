# World travel speeds: land vehicles and boats (9 Dec 2026)

**Status (30 Dec 2026):** design only; its three cards are answered. **Not built:** WT1 to WT9, land vehicles and boats that cross
the world map at real speeds by road, ground, slope and load. Aircraft already fly at theirs. **Waits on:** the owner's go.

The owner, 9 Dec 2026, after the aircraft were found five to six times too fast: "Now, what about road vehicles and even boats?" Then,
by card: model it **"whatever would be modelled realistically, even if it requires new sim code"**, and **check and fix all** vehicles,
ours and other authors', as for the aircraft. **[O]**

**How to read the marks.** **[O]** the owner's word or card. **[code: file]** read in code on 9 Dec 2026. **[A]** an agent's default,
for the owner to revise.

## Read this first

- **Land vehicles and boats are not 6x too fast; their base is only crude** [code: Vehicle Framework 1.7,
  `VehicleCaravanTicksPerMoveUtility.MoveSpeedToTileSpeed`]. A tile takes `round(60 / map speed) x 340` ticks, which at 1 m a cell
  and 30 km a tile is **1.02 times the vehicle's map speed** (a truck at 11 cells a second, about 40 km/h, crosses at about 40 km/h).
  That is the "29.4 km a tile" our world scale was partly chosen from (world-elevation-and-descents.md).
- **The agent's earlier claim of an empty-vehicle bonus was wrong** [code: `CaravanSummary`]: vanilla's light-load speed-up applies
  only to people walking beside the vehicles (`DismountedFinalSpeed`), never to `VehicleFinalSpeed`.
- **What is crude** [code]:
  1. **A vehicle's world speed is its map speed**, an author's figure for driving round a colony, not its real cruising speed. Most
     trucks sit at 10 to 13 cells a second (36 to 47 km/h), tanks and VVE vehicles are not yet read (they inherit from parents).
  2. **Every road is the same**: each vanilla road, from a dirt path to an asphalt highway, halves the cost of a tile (`RoadDefs.xml`,
     `movementCostMultiplier` 0.5), and none of our vehicles sets Vehicle Framework's per-vehicle `customRoadCosts`.
  3. **A convoy moves at the average of its vehicles' times, not the slowest's** (`CaravanSummary.AverageFinalSpeed`); our drivetrain
     cap already takes the slowest vehicle's cap (`CaravanSpeedCapPatch`), but not its base speed.
  4. **Off-road the biome's difficulty divides every vehicle alike**: a tank and a sports car lose the same in a forest.
- **Already modelled, and kept** [code: `CaravanSpeedCapPatch`, `WorldGroundRules`, `DescentRule`, `NightDriving`]: the drivetrain's
  power and grip at the caravan's load, on the tile's ground, grade (hilliness, the road's cut-and-fill share, the net slope between
  tiles), snow, descents with brakes that fade, and night driving. This record gives them a real base to cap.
- **Radio and radar are not affected**, as for the aircraft: they keep their own tile scales.

## The rows

### WT1. Real cruising speeds, by the way travelled

Each land vehicle gets two real figures in a Framework table, like the aircraft's `PhobosAircraftCruiseDef`: **its cruising speed on a
good road** and **its usual best off-road**, km/h, from published figures where they exist [S] and by class where not [A]. Boats get
one, their cruising speed in calm water. A tile then takes `30 km / speed` hours, set in our ticks-per-move patch, so a vehicle's map
speed (how it drives round the colony) is never touched.

### WT2. Roads by kind

A road keeps a share of the vehicle's road cruise, by the road's surface [A, to be sourced from typical speed limits and surfaces]:
asphalt highway 1.0, asphalt or stone road 0.8, dirt road 0.55, dirt path 0.35, ancient asphalt by its state. Read by matching
effects, not names: a road Def's own surface (`RoadDef` worker layers) where it says one, or a row in data for other mods' roads.

### WT3. Off-road by kind of running gear

Off a road, the vehicle's off-road figure is multiplied by what the ground allows **for its running gear**: tracks keep more in mud,
sand and snow than wheels; a 6x6 more than a 4x2. The ground is already read (`WorldGroundRules.PathCost`) and the drivetrain already
judges grip and rolling resistance on it; WT3 turns the same path cost into a speed share per running gear, from the drivetrain's own
curves, so one model decides both "can it" and "how fast".

### WT4. Power and grade set the speed, not a cap on a guess

Today the drivetrain gives a cap (a share of an assumed speed). With a real base it gives the speed itself: the highest at which the
engine's power, at the caravan's mass, meets rolling resistance and the grade, as the drivetrain already computes for a map. A laden
truck crawls up mountain roads and keeps its speed on the flat; an empty one is a little quicker uphill, never twice as fast.

### WT5. A convoy keeps to its slowest vehicle

The caravan's time per tile is its slowest vehicle's (and its walkers', if any walk), not the average. A tank with trucks makes the
trucks wait, as a real convoy does.

### WT6. Fuel by the hour of driving

Our load-dependent fuel already burns by the engine's work (`WorldRules`); with real speeds the hours on a leg change, and the fuel
follows the work done, so a long slow climb costs what it should. Checked against the aircraft change: range stays the author's on
flat roads at cruise.

### WT7. Boats

A boat crosses a sea or river tile at its real cruising speed, slowed by a river's current upstream and helped downstream [A], and by
the sea's state where the weather station's wind gives one: **rough seas slow boats, by the wind** [O, card `wt-sea-state`]. **The wind and waves of the
open sea already exist** (10 Dec 2026): `TileSea` gives them for any tile and hour, and `SeakeepingRule.Speed` the share of speed a boat keeps in them
(working-boats.md, WB1 and WB2), so WT7 reads those rather than a model of its own. Vehicle
Framework's own river and ocean costs stay for route choice.

### WT8. Every vehicle, ours and others'

The table carries rows for every land vehicle and boat installed in the owner's game (the owner's card: check and fix all): ours,
RimThunder's, Vanilla Vehicles Expanded's, Frontline Workshop's, GTek's, the trains (rails at their own track speed). A vehicle with no
row takes **a default by its kind** [O, card `wt-unlisted-vehicles`], with **a safeguard against silly values** [O: "perhaps additionally
with a safe guard of some kind so the player won't be left with the possibility of there being silly, outrageous, values"]. The safeguard,
as the agent proposes it [A]:

- **The default comes from the vehicle's own facts**, not its name: its kind (wheeled, tracked, rail, boat), its running gear and, through
  WT4, its engine's power against its mass. A light car and a laden 8x8 truck get different defaults.
- **Every speed is held to a span for its kind**, a row's, a default's or another author's: never above what its power allows (WT4), and
  never outside a plain span for the kind [A, to source: about 20 to 130 km/h on a good road for wheels, 10 to 75 for tracks, 3 to 60 knots
  for boats]. A figure outside is held to the span, never used as it is.
- **A vehicle on a default, or held to the span, says so**: in the caravan's explanation ("speed by its kind: no published figure yet"),
  once in the log, and in `python scripts/vehicle-bindings.py`'s report, so its row gets written.

One setting, on by default as for the aircraft: "Vehicles travel at real speeds between places".

### WT9. Other factions

Raiders' and traders' vehicle caravans on the world map move by the same rules: a convoy of another faction keeps to its slowest truck
and to the roads it has. The Radio Framework's traders on the ground (`RoadTravellers`) set their own pace today; WT9 hands them the
same speed for the vehicles they are drawn with, so a trader's truck and the player's agree.

## The four questions

- **What it lets the player do:** plan trips by real distance and road: the highway is worth the detour, the tank convoy is slow.
- **What it stops them doing:** crossing a continent of forest as fast as on a road; mixing a tank into a truck convoy for free.
- **How it changes the way they play:** roads matter for logistics; heavy loads and hills cost time.
- **What outside the vehicles notices:** the caravan's time and the explanation it shows ("held back by: the HEMTT, uphill");
  traders and raiders by the same rules (WT9); radio links on the way are unaffected.

## Risk

Low: nothing is lost at once; trips take longer or shorter, shown before departure. The setting starts on [O for the aircraft; A here].

## The owner's cards (9 Dec 2026)

Answered on D'thorga Companion's Decisions page; each card as put, the chosen option first. [O]

**`wt-route-choice`: should convoys choose their route by real travel time?** Vehicle Framework picks a route by its own tile costs,
where every road counts the same.

- **Chosen: pick the fastest route**: teach the route finder our speeds (WT1 to WT5), so a convoy takes the highway round instead of the
  dirt track through.
- Keep its routes, time them truly: routes as today, only the time real; simpler, sometimes a slower way.

**`wt-unlisted-vehicles`: a vehicle with no real-speed row (a mod not yet researched): what speed?**

- **Chosen: a default by its kind**, with the owner's note: "Can we do a default by its kind, perhaps additionally with a safe guard of
  some kind so the player won't be left with the possibility of there being silly, outrageous, values?" The safeguard is under WT8.
- Its author's speed, unchanged until a row is added.

**`wt-sea-state`: should rough seas slow boats?**

- **Chosen: yes, by the wind** (WT7): strong wind slows small boats most and big ships least.
- No: calm-water speed always.

## Order of building [A]

1. WT1 and WT5 with the table for every installed vehicle (the most felt: real base, convoy at its slowest).
2. WT2 roads by kind, and the route finder taught our speeds (card `wt-route-choice`).
3. WT4 power and grade as speeds; WT6 fuel checked.
4. WT3 running gear off-road.
5. WT7 boats; WT9 other factions.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (9 Dec 2026):** designed, WT1 to WT9; nothing built yet. Aircraft were done first (Framework 0.559.0, `WorldSpeeds`). The
owner's three cards are answered ([below](#the-owners-cards-9-dec-2026)): the fastest route, a default by kind with a safeguard, rough
seas slow boats by the wind.

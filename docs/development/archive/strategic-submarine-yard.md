# Her yard: building her, keeping her, and the tools: Part L of the strategic submarine (17 Dec 2026)

**Status (28 Dec 2026):** **the dry dock is built** (YD1, YD2, YD4 and YD8: D'thorga Vehicles 0.164.0, Framework 0.773.0; [the first
slice](#the-first-slice-the-dry-dock-18-dec-2026)), **and her build in stages** (YD3, YD5's first four stages, YD7 and YD10: Framework
0.778.0, D'thorga Submarines 0.6.0; [the second slice](#the-second-slice-her-stages-18-dec-2026)), **and her frame becomes a vehicle at
stage 4** (YD6: Framework 0.782.0, D'thorga Submarines 0.7.0; [as built](#as-built-she-becomes-a-vehicle-yd6-18-dec-2026)), **her own
vehicle since D'thorga Submarines 0.8.0** ([her hull](strategic-submarine-hull.md#as-built-her-own-vehicle-19-dec-2026)). **Her machinery is worked round her in the dock, the dock holds its flooding until it stands, and she has sea trials
before she is in commission** (YD5's stage 5 and YD9: Framework 0.933.0, D'thorga Submarines 0.29.0;
[as built](#as-built-her-machinery-and-her-trials-yd5-and-yd9-28-dec-2026)). **She is laid down by a button, after her research, and built from parts of her own** (YD11 to
YD16: Framework 0.934.0, D'thorga Submarines 0.30.0, D'thorga Vehicles 0.180.0; [as built](#as-built-her-parts-and-her-research-yd11-to-yd16-28-dec-2026)). **She wears, and is refitted and overhauled, with two
crews and shore power** (YD17 to YD23: Framework 0.935.0, D'thorga Submarines 0.31.0; [as built](#as-built-keeping-her-yd17-to-yd23-28-dec-2026)). **Towns with a shipyard
sell her parts, and parts traders a dock's gear** (YD24 to YD26: Framework 0.936.0, D'thorga Submarines 0.32.0, D'thorga Vehicles 0.181.0, D'thorga Industry 0.11.0;
[as built](#as-built-who-sells-what-yd24-to-yd26-28-dec-2026)). **What the colony buys moves prices, others learn that she is being
built, and towns offer to supply her** (YD27 to YD29: Framework 0.937.0, D'thorga Signals and Society 0.567.0, D'thorga Submarines 0.33.0;
[as built](#as-built-what-building-her-does-to-a-region-yd27-to-yd29-28-dec-2026)). **Her build can be read from a save, checked, priced and pictured,
and D'thorga Companion shows it** (YD30 and YD31: Framework 0.938.0, phobos-modkit 1.347.0, Companion 0.231.0;
[as built](#as-built-the-tools-yd30-and-yd31-28-dec-2026)). **Another author's long ship can be built in a dock in stages, in XML
alone, and so can a dock of another size** (YD32 to YD34: Framework 0.945.0, D'thorga Vehicles 0.182.0, D'thorga Submarines 0.34.0;
[as built](#as-built-the-contract-yd32-to-yd34-28-dec-2026)). **Every row is built, and her first three stages, her
parts, the hull shop and a dock's gear have pictures of their own** (28 Dec 2026: D'thorga Submarines 0.35.0, D'thorga Vehicles 0.183.0). **Raiders whose satellite pictured her in an open dock go for her first, for a while** (card `yd-raid-first`: Framework 0.946.0, Signals
and Society 0.573.0; [as built](#as-built-raiders-go-for-her-first-for-a-while-28-dec-2026)). No card waits. The owner answered the second slice's five cards on 18 Dec 2026, all as the agent leaned. It is Part L (SB66 to SB72) of [the strategic submarine](../boats-and-submarines/strategic-submarine.md),
which the owner opened for building toward feature-complete on 16 Dec 2026 ("I really wish to get my Typhoon-like submarine mod as
feature-complete as soon as possible"). Rows YD1 to YD34. **The owner answered all eleven cards on 17 Dec 2026** ([the cards](#the-cards)):
ten as the agent leaned, and one against it: **her hull sections are also sold by towns with a shipyard hall** (YD25). The rows below
carry the answers. This is what makes her buildable and playable in an ordinary colony.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (the
game's 1.7 build and Vehicle Framework from the decompiles in `.local/`, read with `scripts/query-code.py` and `scripts/query-defs.py`, or
our own `src/`), **[S]** a source says so ([sources](#sources)), **[I]** the agent's inference, **[sum]** worked out by hand from our own
figures.

**The brief, 17 Dec 2026 [O]:** write Part L's record: a dry dock and a build in stages, parts and research, keeping her (refits, wear,
upkeep), who sells what, what building her does to a region, tools, and a contract for other authors; research real boatyards first
(Sevmash, Electric Boat, Barrow), and put every open question on a card.

## Read this first

- **No figure here is measured.** Every work figure and size here is authored [A]; the real yards' figures are
  there for scale, never copied.
- **Vehicle Framework builds a vehicle in one go** [C]: a vehicle's build Def (`VehicleBuildDef`, a ThingDef with `thingToSpawn`) is one
  frame with one cost and one work figure, and the vehicle appears when it is done. **A build in stages is ours**, in D'thorga
  Framework's core, as the world map's staged places already are (`SiteStage` and `SiteBuild`, `src/PhobosFramework.World/WorldMap/SiteBuild.cs`
  [C], used by power stations and radar sites since Framework 0.457.0).
- **Her dock is 11 cells wide inside, and that is not chosen at random**: a roof holds up to 6.9 cells from a wall or pillar [C:
  `RoofCollapseUtility.RoofMaxSupportDistance`], so a hall over an 11-wide basin, walled each side, needs no pillar where her hull lies
  [sum: the middle row is 6 cells from each wall]. A 13-wide basin would need pillars down its middle.
- **Darkness slows the work by a fifth** [C: the game's `WorkSpeedGlobal` falls to 80% in no light, `StatPart_Glow`]. A lit hall lets
  night shifts work at full pace. Weather does not slow building in the game [I], so a roof's other worth is being hidden (YD4).
- **A boat floats only on water the game calls water** [C: our land vehicles refuse `Water`-tagged terrain, and boats the reverse]. **How
  her dock's floor becomes water was read before building** (YD8) [C]: the game's own temporary terrain layer lays the dock's water over
  the floor and takes it off again, and Vehicle Framework's path grid follows by itself ([how it was read](#how-the-dock-becomes-water-c)).
- **Her hull sections are made at our hull shop, and also sold by towns with a shipyard hall** [O, card `yd-sections-source`, against the
  agent's lean of "made only"], never by a trader's hold: a section is bought where a yard really stands. World industry had no
  shipyard hall, so **that hall was added there first** (YD25, built 28 Dec 2026).
- **The contract for other authors** (YD32 to YD34) **is promised on the [stability page](../../modding/stability.md) only once she is
  public**, as the hub says (SB72).

## How the real yards did it

Read on 17 Dec 2026; the [sources](#sources) say which pages were opened and which were only seen in search results. **What we take from
each is our inference [I]**, set beside what the source says.

| Yard | What a source says | What we take [I] |
| --- | --- | --- |
| **Sevmash, Severodvinsk** (the Typhoons) | Russia's largest shipbuilding enterprise; its capacity doubled in the mid-1970s, when it had "Russia's largest covered slipway installed" [S: Wikipedia, Sevmash]; a building hall was added "specifically for the Typhoon class, which is the largest covered shipway in the world" [S: Wikipedia, TK-208]. About 27,000 people worked there in 2009 [S]. The last Typhoon, TK-208, was laid down on 30 June 1976, launched on 23 September 1980 and commissioned on 29 December 1981 [S] | **The boat came after the hall**: a yard had to grow before it could build her. Four years from keel to launch, and another fifteen months of fitting out and trials before she counted |
| **Sevmash again, keeping her** | TK-208 went back to Sevmash in October 1990 to refuel her reactors and be modified; work stopped, resumed in 1996, and was not finished until 2002; further refits in 2008 and from 2018 [S: Wikipedia, TK-208] | **A refit can take longer than a build**, when the money or the parts are not there. A boat is kept, not only made |
| **Electric Boat, Quonset Point and Groton** | Quonset Point (opened 1973 to support Groton) cuts, shapes and welds steel into **hull cylinders**, and outfits them with tanks, propulsion, piping and wiring; the cylinders go **by barge** to Groton or to Newport News [S: Electric Boat, Quonset Point]. Groton's land-level facility joins the sections and modules into a whole boat and prepares her for launch [S: search results, Electric Boat's Groton page not opened] | **Sections are made in one place and joined in another, already fitted.** The heavy making is a bench's work; the dock is where they meet |
| **Barrow-in-Furness, Devonshire Dock Hall** (the Vanguards) | An indoor hall 260 by 58 metres and 51 high, built 1982 to 1986, where all four Vanguards and the Astutes were built; outside it a **shiplift of 24,300 tonnes lowers a finished boat into the water** independently of the tide, and can lift one out back into the hall; a £300 million redevelopment began in late 2014 [S: Wikipedia, Devonshire Dock Hall] | **The hall is a building of its own and the lift is what reaches the sea.** A new class needs the yard rebuilt round it |
| **Kings Bay, the Trident Refit Facility** (the Ohios) | Each boat has **two crews, Blue and Gold**, who take her on patrol in turn; the Navy gives an average of about **77 days at sea and 35 in port for maintenance** [S: search results from navy.mil, page not opened; the two crews also in the hub's source, Wikipedia, Ballistic missile submarine]; the refit facility has a dry dock for work out of the water [S: search results from USNI News; the page refused us] | **Most upkeep happens alongside; the dock is for what is under the water.** A boat is out about two-thirds of the time only because she has two crews |

**What none of them says:** how many hours a section takes, or what a boat's build costs in steel. Our figures are authored [A].

## The four questions, for the whole

| | |
| --- | --- |
| **What it lets the player do** | Build her in an ordinary colony: dig and fit a dry dock on their coast, make her sections at a hull shop, join them stage by stage, fit her out while she lies in the dock, flood it and float her out, take her through trials, and bring her back between patrols for her refit |
| **What it stops them doing** | Having a strategic submarine by next week, or for nothing: she takes a yard first, then about two quadrums of ten people's work [A], and then her upkeep. And keeping her at sea forever: wear, stores and a tired crew bring her home |
| **How it changes the way they play** | A coastal colony is planned round a yard: a basin, a hull shop at its head, a road for the sections, power for the pumps. Its trade turns to steel and components for a season, and its people's work is a great work everyone can see growing |
| **Who else notices** | Every visitor and recon satellite that sees the dock, unless it is roofed (SB52); the traders and towns who sell the steel, and so learn that something large is being built (SB70); raiders, for whom a half-built hull is a target; the gazette; and, once she is commissioned, every faction's war tension (SB53) |

## The idea in one picture

```mermaid
flowchart LR
    R["Research: a yard, her sections, her plan"] --> D["The dry dock: dug and fitted, 11 by 49 cells"]
    R --> S["The hull shop: sections and parts, by parts bill"]
    D --> L1["Stage 1: laying down"]
    S --> L2
    L1 --> L2["Stage 2: her pressure hulls joined"]
    L2 --> L3["Stage 3: outer hull, sail, tubes"]
    L3 --> L4["Stage 4: her fixed pieces inside; she is a vehicle"]
    L4 --> F["Fitting out her free floor, in the dock"]
    L4 --> L5["Stage 5: machinery and systems"]
    L5 --> L6["Stage 6: flood the dock, float her out"]
    F --> L6
    L6 --> T["Trials at sea, then commissioned"]
    T --> P["Patrols"] --> K["Refit at her berth; in the dock for what is under water"] --> P
```

## Part one: the dry dock and a build in stages (SB66; YD1 to YD10)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| YD1 | **The dry dock** [O, card `yd-dock-kind`: "Open dry dock with a gate; the player roofs it"; the rest A] | A building of ours on the coast: a basin **11 by 49 cells inside** [A: her 9 by 45, a cell each side to work from, two at the head for staging, two for the gate], walled along both sides, a gate at its seaward end. Built in stages itself (the basin dug, the floor laid, the gate, the pumps). The gate end must open onto water her hull can sail [A: the harbour's basin and way out, `WaterwayRule`, already draw any hull's size, C as her hull record read it] | **Lets** a coastal colony build anything long that floats. **Stops** building her inland or on a cove that cannot take her length. **Noticed by** every visitor, and recon satellites unless roofed | None |
| YD2 | **Where it lives** [O, card `yd-dock-home`: "D'thorga Vehicles, beside the harbour"; the core's rule A] | **The rule for a build in stages goes in D'thorga Framework's core** (any long vehicle may use it: the large workboat, another author's ship). **The dock's Def goes in D'thorga Vehicles**, beside the harbour, so any boat can be docked; D'thorga Vehicles never needs D'thorga Submarines [O, the hub's needs] | **Lets** the workboat and other boats be docked and mended out of the water too. **Noticed by** nobody: where code lives | None |
| YD3 | **A build in stages, on a map** [A] | A frame of ours stands in the dock, and holds its stages as the world map's `SiteBuild` does [C]: each stage has its cost (by parts bill, YD11), its work in person-days, the Construction skill it needs, and its own picture over the dock. A stage's goods are hauled to the frame as the game's frames take theirs; its work starts once they are all there. Stages are data (YD32), so another hull has other stages | **Lets** her be "the colony's great work, seen growing" (SB66). **Stops** a boat by next week. **Changes** a build from one click into a season's plan | None |
| YD4 | **A hall over the dock: the player's own** [O, card `yd-dock-kind`; the rest A] | No hall Def of ours: **the player walls and roofs the dock as any room**, and the 11-wide basin needs no pillar [C, above]. A roofed dock **hides the stage from a recon picture** (SB52) [I: our recon satellites already see only what is under open sky, to be read], and its lights keep night work at full pace [C: 80% in darkness]. The real halls kept out Arctic and Cumbrian weather [I]; the game's weather does not slow building [I], so that is not modelled | **Lets** a secret build be a choice with a cost (a large roof, power for lights). **Noticed by** recon satellites, which see less | None |
| YD5 | **Her stages** [A, the work figures authored] | The table [below](#her-stages-a). Six on the dock, then trials. The order follows Groton's and Barrow's: sections made elsewhere and joined, then fitted, then into the water [S, read as I] | **Lets** the player see exactly what the next stage needs. **Noticed by** the frame's inspect pane and its picture | None |
| YD6 | **She becomes a vehicle at stage 4** [O, card `yd-vehicle-when`: "At stage 4, when her fixed pieces stand"] | When her fixed pieces stand (her plan, SB13), the frame gives way to her vehicle, lying in the drained dock and unable to move (her dock floor is not water). From then she **can be opened and fitted out** (her free floor, SB14) while stage 5 goes on round her, as real boats are outfitted before and after launch [I] | **Lets** fitting out overlap the build, so her people can move in early. **Stops** her sailing before the dock is flooded. **Noticed by** her window, which shows "In dock" | None |
| YD7 | **Many hands** [the shared rule of 7 Dec 2026] | Every stage is one shared figure of work (`ResumableWork`, `ManyHandsRule` [C]). **Up to 12 at once** [A], one for each four cells of her length, past the rule's "large" of 4, since the dock has room along both sides | **Lets** a large colony throw its builders at her. **Changes** a small colony's build into a long one, never an impossible one | None |
| YD8 | **Flooding and draining** [A; I for the means] | Opening the gate floods the dock in hours, by pumps run backwards [A]; the dock's cells become a water terrain of ours that her hull floats on, and draining (power and hours, by the dock's pumps) turns them back to dock floor [I: the means to be read first]. **Flooding is refused with its reason** while a person or a thing that cannot float is on the dock floor, and while the gate is broken | **Lets** her float out, and come back in for work under water (YD19). **Stops** a drowned work party. **Noticed by** the power net (the pumps), the dock's own picture | Low: refused while anyone is below |
| YD9 | **Trials** [O, card `yd-trials`: "Trials before she counts as commissioned"; the list A] | Once afloat, a short list done at sea: dive to each rung of her ladder (SB38) once, run the plant and the air plant for a day sealed, read the five budgets (SB15). **Until her trials are done she is "fitting out", not "in commission"**, and counts for nothing in deterrence (SB53), as TK-208 counted only fifteen months after her launch [S] | **Lets** a first patrol start from a boat that is known to work. **Changes** her launch from an end into a beginning. **Noticed by** the commissioning letter, the gazette, every faction's war tension (SB53) | Low: she may be found while on trials (SB40) |
| YD10 | **A half-built hull can be hit** [A] | The frame has hit points by its stages done; a hit takes work back off the stage under way, never a finished stage, and a fire in the dock burns what will burn (staging, wooden blocks) [A]. Raiders may choose her as their goal, by [faction attacks](../world/faction-attacks.md)'s own aims | **Lets** a yard need guarding. **Stops** nothing. **Noticed by** raiders, the colony's defences | Moderate, on (the vanilla raid is the risk; a stage is lost by part, never whole) |

### Her stages [A]

**The work is authored**, set so that **ten people of middling skill build her in about two quadrums, benches included** [O, card
`yd-build-scale`: "About two quadrums for ten people, with a setting"; the figures A]. A real one took over four years to launch [S].

| Stage | What is done | Goods, by parts bill (YD11) | Work on the dock [A] | Its picture over the dock |
| --- | --- | --- | --- | --- |
| **1. Laying down** | Keel blocks set, her first section placed | Keel blocks; 2 pressure hull sections | 10 person-days | Blocks and one ring |
| **2. Her pressure hulls** | Both hulls joined from their sections, side by side, with her centre hulls | 16 more pressure hull sections; bulkhead rings | 50 | Two long hulls |
| **3. Outer hull, sail and tubes** | The light outer hull and its tiles, the sail, her tube sections between the hulls (Part H) | Outer hull panels; sail section; tube sections | 40 | Her shape, plain |
| **4. Her fixed pieces** | Her plan's pieces inside (SB13): bulkheads and watertight doors, control room stations, switchboard, hatches. **She becomes a vehicle** (YD6) | Bulkhead and door sets; station consoles; switchboard | 40 | Her bare hull's own picture |
| **5. Machinery** | Her motors and shaft, ballast and trim tanks and pumps, battery cells, masts | Electric motors; shaft and propeller set; ballast pumps; battery cells; masts | 30 | Masts up, propeller fitted |
| **6. Floating out** | Gate opened, dock flooded (YD8) | None | 2, then hours of flooding | Water in the dock |
| **Trials** | At sea (YD9) | Her stores | No dock work | None |

**In all [sum]:** 172 person-days on the dock, and about 120 more at the benches making her parts [A], so about 290: **ten people take
about 29 days, two quadrums of the game's 15-day quadrums**, less with skill and more without light.

## The first slice: the dry dock (18 Dec 2026)

**Built: YD1, YD2, YD4 and YD8** (D'thorga Vehicles 0.164.0 for the Defs, Framework 0.773.0 for the code in `PhobosFramework.Vehicles`,
`Harbour/DryDock.cs` and `Rules/DryDockRule.cs`). The staged build of her (YD3, YD5 on) waits for the next slice. Nothing in it names a
submarine, and D'thorga Vehicles still never needs D'thorga Submarines [O, `yd-dock-home`].

| Stage | What the player builds | How the game builds it [C] | Figures [A] |
| --- | --- | --- | --- |
| **Basin** | **Dug dock basin**, cell by cell where the ground can be dug | A terrain of ours that takes the ground's place (not layered), needing the game's `Diggable` affordance and giving our `PhobosVehicles_DockBasin` | 1,000 work a cell, no materials |
| **Floor** | **Dock floor**, over the basin only | A floor (the game's `FloorBase`) needing the basin's affordance and giving our `PhobosVehicles_DockFloor` with the usual heavy ones | Steel 1 and 300 work a cell; Stonecutting |
| **Gate** | **Dry dock gate**, 11 by 2, on the floor at the seaward end | A building needing the floor's affordance; its place worker refuses it unless every cell just beyond is water | Steel 600, 6 components, 12,000 work, 1,500 hit points; Machining |
| **Pumps** | **Dock pumps**, from the gate's Upgrades window | A building upgrade granting `PhobosDryDockPumps`; inside the gate's box, so no picture (designs.md) | Steel 150, 8 components, 6,000 work; Electricity |

**The basin is read from the gate**, never saved: the gate's width (11) by the dock's `basinLength` (49) back from its seaward edge, the
gate's own rows included; walls one cell outside both sides and the head; the mouth the row just beyond the gate. **The walls are the
player's** [A, from `yd-dock-kind`: "the player roofs it"]: any edifice that fills its cell (a wall, rock, a door counted as watertight [A]).
The gate's selection and placement draw the basin blue, its walls green or red, and `Waterways`' turning square and way out for the largest
hull it takes (45 by 9), from its mouth (`Waterways.LookFrom`, Framework 0.773.0).

**Flooding and draining** [YD8]: the pumps flood about 180 cells an hour from the gate inward (about 3 hours) and drain about 45 an hour
from the head (about 12), drawing 2,000 W while they work and 50 W still [A, figures on the gate's `PhobosDryDockExtension`; an upgrade's
`floodCellsPerHour` and `drainCellsPerHour` raise them later]. **Flooding is refused** (`DryDockRule.Flood`, in this order) for a broken
gate (below half its hit points [A]), no pumps, no power, a cell without dock floor, a wall gap, no water beyond the gate, **someone on the
floor**, or **something that would sink** (an item, a building standing on the floor, a land vehicle; a boat floats, and pipes and cables
laid in the floor stay under [A]). **Draining needs only a sound gate and powered pumps**: a boat lying in the dock settles on its floor
(YD6). A flood or drain under way **holds** with a message while a refusal stands and goes on once it is gone. **A gate taken down or
destroyed lets the water out at once** [A, a simplification: the sea running in is not modelled], with a message.

**Many hands** [the shared rule]: the basin and floor are cells, so many people dig and lay at once; the gate's frame is the game's own,
which takes one builder (the game allows one); the pumps are a building upgrade, which takes several (`ManyHandsRule.BySize`).

**The four questions, for the dock alone:** it lets a coastal colony take any boat out of the water; it stops a dock on ground that
cannot be dug or away from the water, and a flood with anyone below; it changes a shore into a planned work of four stages and a power
draw; and **who notices** is the power net (2,000 W while pumping), anyone who sees the water come and go, and, roofed, nobody outside
(YD4: whether recon satellites see under a roof is still to be read in their record).

**Risk: low**, with no setting [A, for the owner to confirm]: a flood is refused while anyone or anything that would sink is below, and a
boat left in a drained dock is only stranded until it is flooded again.

**Trade stock:** none needed. The gate is not packed up (no `minifiedDef`), and the basin, floor and water are terrains, never goods.
YD26 (harbour gear sold by a tag) has its goods since 28 Dec 2026: gate sections and pump sets.

**Its picture:** the gate's own, the owner's pick of 19 Dec 2026, cut to its 11 cells
(`assets/phobos-vehicles/requests/dry-dock-gate-paid.json`; D'thorga Vehicles 0.169.1); until then it borrowed our steel mooring fender. The terrains use the game's packed dirt,
concrete and deep water surfaces by path, nothing of the game's shipped.

### How the dock becomes water [C]

Read on 18 Dec 2026 with `scripts/query-code.py` in the game's 1.7 decompile and Vehicle Framework 1.7, as YD8 asked before building:

- **The game has a temporary terrain layer** over every cell (`TerrainGrid.tempGrid`): `TerrainAt` gives it first, `SetTempTerrain` lays it
  (its terrain must be `temporary`) and `RemoveTempTerrain` takes it off, giving back the floor beneath. Its own floods, lava and thin ice
  use it, and it is saved with the map. So the floor is never lost under the water.
- **Every terrain change ends in the game's `Pathing.RecalculatePerceivedPathCostAt`**, which Vehicle Framework postfixes to recalculate
  each vehicle's own path grid; its region dirtier and reachability cache listen for the walkability change. Nothing of ours is patched.
- **A boat sails terrain tagged `Water`**: Vehicle Framework's `BaseSeaVehicle` is impassable everywhere else (`defaultImpassable`
  Terrain, `AllowTerrainWithTag="Water"`), and our land vehicles refuse `Water`. A standable building that is no door is passable to a
  boat (`PathGridCalculator.ThingCost`), so the gate stands on the passage and lets her through once its cells are water.
- **What could take the water away**: the game's freezing lays ice only where the terrain `canFreeze` (ours does not, as deep water does
  not); explosions remove a temporary terrain only if `removedByExplosions`, a bridge only if `replaceableByBridge`, and floor removal only
  if it is layerable: ours is none of these.
- **A save that holds the water after the mod is gone** would log an error, once for the Def, and load soil lying over the dock floor in the water's place (`ExposeTerrainGrid`), so the vehicle
  systems' removal sweep drains every dock first. The basin and floor, as terrains of the mod, become soil the same way, logged once.

### On ground that cannot be dug (YD35, 31 Dec 2026)

**Built: slice `sub-yd-s10`** (Framework 0.1049.0, D'thorga Vehicles 0.210.0). The owner, 31 Dec 2026 [O]: "We need to do something, if at all possible, about building a dry-dock on what is at present, unbuildable ground. Ground that is either too hard or
artificial because it's for example, a steel bridge. I want to build my submarine but I currently cannot".

- **Why it could not be built** [C]: the dug basin needs the game's `Diggable` affordance, which rock, floors and bridges lack; and the dock floor needs the basin.
- **One floor in place of both** [A]: `PhobosVehicles_DockFloorSetIn`, needing `Heavy`, so rock, laid floors, concrete and heavy bridges take it. The
  rock is broken out, or the deck cut through, and a watertight box set in, as real docks are blasted from rock or stand as caissons in water [I].
- **It is layered, the dug basin is not** [C]: the game shows a foundation (a heavy bridge) over any terrain with nothing under it, so a basin that takes
  the ground's place would lie hidden beneath the deck. A layered floor shows, and the dock's temporary water lies over it as over ours.
- **The gate no longer asks for our affordance** [C]: on a foundation the game answers for the foundation alone (`GridsUtility.GetAffordances`), so no floor on
  a bridge could give it. The gate needs `Heavy`, and its place worker asks for one of the dock's floors (`floorTerrain`, `otherFloors`).
- **The way out was never found, at any dock** [C, found 31 Dec 2026 when the owner asked whether a spot reached the open ocean]: the look began in the one row
  against the gate, which has no clear square for any hull over 2 wide. It begins now as far out as her beam needs (`DockBasin.Approach`).
- **Figures** [A]: 3 steel, 2 cement and 1,800 work a cell, against 1 cement and 1,300 work dug and floored. A whole basin of 539 cells takes 1,617 steel and
  1,078 cement [sum]. The digging is what the goods replace.
- **The four questions:** it lets a colony on rock or on decks over the sea have a dock; it stops nothing; it changes steel and cement for digging; and
  nobody new notices.
- **Left as it was then**: the plain wooden bridge carries only light things, and shallow water none, so a heavy bridge went there first. YD36, below, changed that.
- **A concrete bridge that is a floor, not a foundation** (as one Workshop mod's is), is replaced by any floor laid on it [C]: taken up, ours leaves what
  lay below. That is how that bridge works, not something ours changes.

### Straight into the shallows (YD36, 1 Jan 2027)

**Built: slice `sub-yd-s11`** (Framework 0.1052.0, D'thorga Vehicles 0.211.0). The owner's card of 1 Jan 2027 [O]: "Straight into the shallows too", over "As built: a
heavy bridge first" (the lean).

- **A second floor, `PhobosVehicles_DockFloorSunk`** [A], and no change to what the game's water bears: the shallows get one new affordance,
  `PhobosVehicles_DockSeaBed`, which nothing else asks for, so only this floor goes there. The game's plain bridge has it too. Deep water has not.
- **It bears heavy buildings**, as a caisson does [I], so the dock's walls and gate stand on it. It is laid a cell wider than the basin for that, where the shallows are.
- **A plain bridge under it is taken up as the floor is finished** [A]: on a foundation the game asks the bridge alone what the cell carries [C], so no wall could stand
  there, and a wooden bridge that burned would take the dock with it. Its goods are given back by the game's own rule. A heavy bridge stays.
- **Figures** [A]: 3 steel, 4 cement and 2,200 work a cell: twice the set-in floor's cement, for a box that keeps the sea out on every side. A basin of 539 cells takes 1,617
  steel and 2,156 cement [sum], and its walls' strips about 112 cells more.
- **The four questions:** it lets a colony with a flat shore build out to deep water with no heavy bridges; it stops nothing; it changes cement for ground; nobody new notices.

## The second slice: her stages (18 Dec 2026)

**Built: YD3, YD5's first four stages, YD7 and YD10** (Framework 0.778.0 for the code, in the core's `Buildings/StagedBuild.cs` and
`Rules/StagedBuildRule.cs` with tests, and the dock gate's dev button in `PhobosFramework.Vehicles`; D'thorga Submarines 0.6.0 for her
frame, `HerStages.xml`, and the setting). **YD6 and YD9 are left for the next slice**: YD3 needs neither, since a build in stages ends when
its last stage stands. The choices this slice settles by the agent's lean are on five cards in `config/decisions.json`
([below](#the-second-slices-cards)); each is easy to turn the other way.

### How it is built [C, from our own code]

- **The frame is D'thorga Framework's** (`Building_PhobosStagedBuild`, a building class, and `PhobosStagedBuildExtension` on its
  ThingDef), game-free in its figures (`StagedBuildRule`) and naming no dock or submarine, as YD2 asked: power stations and radar sites on a
  map, or another author's ship, use it with Defs alone. **YD32 named a `PhobosStagedBuildDef`; it is a Def extension on the frame's ThingDef**
  [A], since the frame is the thing placed and needs no second Def to find its stages. Its stages are **the world map's `SiteStage` with
  what a map adds** (`PhobosMapStage`: hit points and a picture), so one idea keeps one shape (YD32's question, joined).
- **Her stages hold their goods, then their work**, as `SiteBuild` does: the stage under way lists what is still to be brought; once all of
  it is there, builders work it; a finished stage's goods are built in and the next stage waits for its own.
- **The hauling and the work are the Framework's own building-work jobs** (`IBuildingWork`, as building upgrades and a plant's parts use):
  several haulers bring goods at once, and several builders share the stage's one figure of work. **Its work is kept on the frame, not in
  `ResumableWork`** [A]: ResumableWork forgets work left untouched for a day, and a stage's work must keep for a season. The rule's "one
  shared figure" holds all the same.
- **Up to 12 builders at once** (YD7): `ManyHandsRule.ByLength`, one for each four cells of her 45, never fewer than a large thing's four, never
  more than 12. The building-work jobs ask a work how many it takes (`IBuildingWorkHands`), else go by size as before.
- **A person-day is 51,000 of the game's frame work** [A]: a builder of construction speed 1 does 1.7 a tick (the game's frame rate), for half
  of a 60,000-tick day, the rest going on sleep, meals and walking. So her first four stages, 140 person-days, take twelve builders about
  12 days [sum, tested], and the whole of YD5 (290) about two quadrums for ten, as card `yd-build-scale` set.
- **The work is saved as the share of the stage built**, so the setting **Submarine build work** (half, normal, double; the owner's
  `yd-build-scale`) moves only the work still to do. Saved keys: `PhobosStagedBuild_Done`, `_Share` and `_Brought`.
- **Hits** (YD10): every hit is taken by the frame, never by the game's hit points, so it is never destroyed. A hit takes work off the stage
  under way in proportion to that stage's hit points (her stages 1,000, 4,000, 3,000 and 2,000 [A], 10,000 in all), never below the stage's
  start; a stage waiting for its goods loses nothing; goods brought are kept. The frame's hit points follow what is built. **It is not
  repairable** (the game would mend hit points without the work behind them): the lost work is built again as stage work. Steel does not
  burn (flammability 0); other things in the dock burn as the game burns them. A message says when a hit undid a noticeable share, once an
  hour at most.
- **The dock will not flood while she lies in it**: the dock's own refusal (YD8) counts her as a building that would sink, and names her.
- **Taking her down** gives back what was brought for the stage under way, whole, and the game's own deconstruction share of what the
  finished stages used (`resourcesFractionWhenDeconstructed`) [O, card `yd-frame-down`].
- **Until her first stage stands, her picture is the game's own frame look** (its underfield, corners and tiles, from `Frame.DrawAt` read on
  18 Dec 2026, filling by how much of the whole build stands), printed once into the map's mesh and again only when another tile is due:
  nothing a frame. From then on each stage draws its own picture (`graphicData`; [Part six](#as-built-the-tools-yd30-and-yd31-28-dec-2026)).
- **How she is laid down**: a dev button on a dry dock's gate, **DEV: Lay down** (any frame built in stages that fits the basin), lays her
  right behind the gate, in the middle of its width, facing as the dock faces, leaving the two rows at the head for staging. It refuses a
  dock holding water, a basin without floor and a place where something stands.

### Her first four stages [A]

| Stage | Goods now (card `yd-stage-goods`) | Work | Construction | Hit points |
| --- | --- | --- | --- | --- |
| **1. Laying down** | Steel 800, components 10 | 10 person-days | 6 | 1,000 |
| **2. Her pressure hulls** | Steel 4,000, plasteel 600, components 60 | 50 | 8 | 4,000 |
| **3. Outer hull, sail and tubes** | Steel 2,400, plasteel 200, components 40 | 40 | 8 | 3,000 |
| **4. Her fixed pieces** | Steel 1,000, components 120 | 40 | 8 | 2,000 |

**The goods stand in for her own parts** (YD13's pressure hull sections, panels, sail and tube sections, keel blocks, bulkhead sets,
consoles, switchboard), which Part two's hull shop makes. Stage 5 (machinery, 30 person-days) is worked round her once she is a vehicle
(YD6), and stage 6 is the dock's flooding (YD8).

### The four questions, for her stages

It **lets** a colony build her as a season's great work, seen growing tile by tile, with as many as twelve builders; it **stops** her being
built in a day, or with goods not yet brought, and stops the dock flooding over her; it **changes** a build from one order into four, each
waiting first for its goods; and **who notices** is the haulers and builders, raiders' guns (a hit undoes work), the dock's flood refusal,
and anyone who sees the frame fill: [who learns of her](#as-built-what-building-her-does-to-a-region-yd27-to-yd29-28-dec-2026).

**Risk: moderate, no setting of ours** (as the table [below](#settings-with-their-risk-a-grades-for-the-owner-to-confirm) has it): a raid
can undo some of one stage's work, never a stage. **Raiders do not yet aim for her** (card `yd-raid-aim`): they hit her as any building.

**Trade stock: none needed.** The frame is no good: it is never packed up (no `minifiedDef`), and its goods are the game's own.

**Seen in play:** `framework.staged-build.stage` (a stage built; rows 2715, 2717) and `framework.staged-build.hit` (row 2716), with the
many-hands note builders already leave (`framework.many-hands-building`).

**What another game would need:** `StagedBuildRule` is game-free; a next game's frame or construction site reads its stages into the same
shares and goods, as [what another game would need](#what-another-game-would-need) says.

### The second slice's cards

Asked on 18 Dec 2026 and **answered by the owner the same day, all five as the agent leaned**, so the build stands as it was made.

| Card | Options offered | The owner's answer [O] (the agent's lean) | Why the agent leaned so |
| --- | --- | --- | --- |
| `yd-frame-menu` | A dev button on the dock's gate until she becomes a vehicle and has her research; on the build menu now, with no research; a button on the gate for players now | **Dev button until YD6 and YD14** | On the menu now, her build would stop at stage 4 with a frame that never becomes a boat |
| `yd-frame-end` | The frame carries stages 1 to 4 and waits, finished, for the vehicle (YD6); it carries stage 5 too; build YD6 in this slice | **Stages 1 to 4, then wait** | YD6 puts her vehicle at stage 4, so stage 5 is worked round the vehicle; carrying it on the frame would be undone next slice |
| `yd-stage-goods` | Steel, plasteel and components now, swapped for her own parts by parts bill in Part two; nothing until her own parts exist | **Stand-ins now** | The stages and their hauling can be tried now; the swap changes only the stage Defs' goods |
| `yd-raid-aim` | Raiders hit her as any building for now, an aim of faction attacks later; add her as an aim of faction attacks now | **As any building for now** | A new aim belongs to faction attacks' own order of aims (`RaidAims`), in D'thorga Signals and Society, and needs her to be buildable first |
| `yd-frame-down` | All of the stage under way's goods back and the game's share of the finished stages'; only the stage under way's goods; the game's share of everything | **Stage under way whole, the game's share of the rest** | Goods not yet built in are still lying there; what is built in comes back as any building's does |

## As built: she becomes a vehicle (YD6, 18 Dec 2026)

**Built in Framework 0.782.0 and D'thorga Submarines 0.7.0** [A unless marked]:

- **`PhobosStagedBuildExtension.becomes`** names what a frame gives way to once every stage stands. The frame's last stage makes it, then
  removes itself and sets it down where it stood, turned as it was, with its owner and still selected, as the game's own frames give way to
  their building in the builder's last moment of work. It is made before the frame goes, so a failure leaves the finished frame standing and
  says so in the log. A message and a seen-in-play note say what it became.
- **The core cannot make a vehicle**, so `StagedBuildMakers` takes a maker from any part that can: the vehicle tie-in's `StagedVehicles`
  makes one as Vehicle Framework does. Anything no maker takes is made as the game makes any thing.
- **Her frame becomes `PhobosSubmarines_StrategicSubmarine`**, her own vehicle (D'thorga Submarines 0.8.0;
  [the hull record](strategic-submarine-hull.md#as-built-her-own-vehicle-19-dec-2026)), with her rooms and budgets. Until then it became
  `PhobosSubmarines_MeasuringHull` (0.7.0), which stays for the recording; one it already became stays a measuring hull. Both are 9 by 45.
- **Lying in the drained dock** she cannot move (the floor is not water) and can be gone aboard and fitted out at once. Her window says
  "In dock" while she lies in a dock's basin, read from the dock without changing it.
- **She was the measuring hull until her own vehicle was drawn** [O, card `yd-becomes-which`, 18 Dec 2026: "The measuring hull, for now"];
  her own Def took its place in `becomes` in Submarines 0.8.0.
- **Stage 5, her machinery, was left to the next slice**, and with it the dock's hold on its flooding [O, card `yd-flood-before-machinery`,
  18 Dec 2026]. Both are built ([below](#as-built-her-machinery-and-her-trials-yd5-and-yd9-28-dec-2026)).

## As built: her machinery and her trials (YD5 and YD9, 28 Dec 2026)

**Built in Framework 0.933.0 and D'thorga Submarines 0.29.0** (slices sub-yd-s3.2 and sub-yd-s3.3) [A unless marked]:

- **What holds a stage's goods and work is one class now** (`StagedWork`, taken out of the frame's own code): her frame holds one, and so
  does her hull after she is a vehicle (`CompPhobosHullYard`). The frame's saved keys are the same, so a frame half built carries on.
- **Stage 5 is worked round her by the same builders' jobs**, up to twelve at once: 30 person-days, 800 steel, 100 plasteel and 100
  components, which stand in for her own parts as her frame's goods do (card `yd-stage-goods`). The player reads it as stage 5 of 5. She can be
  gone aboard and fitted out meanwhile, and will not move.
- **The dock holds its flooding while she is unfinished** [O]: the gate's button is grey and names her, a flood under way stops, and draining is
  never held. It is asked of any hull with stages left, so another author's ship is held the same way.
- **Then she is fitting out, until her sea trials are done** [O, card `yd-trials`]: a dive to each depth of her ladder; 24 hours in all below
  with her plant running and air enough for everyone aboard; and her weight, level, power, cooling and air all good at once while she is so.
  Her inspect pane lists what is left. The hours need not be in one stretch, and all of it counts on a map and in a caravan alike [A].
- **A generator that burns fuel needs her snorkel**, so her day below is a day at periscope depth unless her plant needs no air.
- **Commissioned** [O]: a letter, and a tale told by someone aboard, which the colony's paper prints as a deed. `HullYards.Commissioned` tells
  whatever counts boats in commission; **deterrence and war tension ask it when Part K is built** (SB53), and until then nothing counts her.
- **Every other boat is in commission from the start**: a sister of another faction's, one in an older save, one a developer spawned. Only a
  frame that becomes a vehicle starts her stages and trials.
- **No setting**: trials take nothing away. A boat on trials dives, fights and launches as any other.

## Part two: parts and research (SB67; YD11 to YD16)

**Intermediate parts over raw cost** [O, the owner's standing rule]: her cost is the parts bench's and the hull shop's work, not a heap
of steel.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| YD11 | **Her bill, by role** [A, the parts bill rule] | A `PhobosBillDef` for each stage [C: the type exists, `src/PhobosFramework/Bills/BillDefs.cs`], by role: our parts first, another mod's where it suits (`PhobosVehiclePartSupplyDef`, `MayRequire`, never in C#). Her own parts are hers; the general ones come from the parts bench's 27 roles where one fits (electric motor, battery, wiring, hose) [C: the role list, [upgrades and fittings](../systems/upgrades-and-fittings.md#parts-the-parts-bench-and-parts-bills)] | **Lets** a colony with Vanilla Vehicles Expanded or RimThunder use their parts. **Noticed by** the benches | None |
| YD12 | **The hull shop** [A] | A large bench of ours, at the dock's head or anywhere: it makes **pressure hull sections, outer hull panels, sail and tube sections, keel blocks and bulkhead rings**, from steel, plasteel and components, by long bills that several people share (the many-hands rule). Quonset Point's work, on a colony's scale [S, read as I] | **Lets** the heavy making be planned apart from the dock. **Changes** where steel goes for a season. **Noticed by** the work tab | None |
| YD13 | **Her own parts** [A, a first list] | Pressure hull section (18 for her, two hulls of 9) [A]; outer hull panel with tiles (her quiet, SH24); sail section (strengthened for ice as an upgrade); tube section (Part H); bulkhead and watertight door set; station console; switchboard; shaft and propeller set; ballast pump; her battery cells (denser than the game's, the hub's list). **Each is a heavy good** [A] that a person or a vehicle carries to the dock; how one very heavy good is carried is to be read [I: the game's carrying by mass] | **Lets** every stage say what it waits for, by name. **Noticed by** haulers | None |
| YD14 | **Her research** [A] | Three steps on the Submarines tab: **Dry docks** (the dock, the hull shop, docking any boat), **Pressure hulls** (her sections), **Strategic submarine** (her plan, her stages). They follow the research her tubes and silos already need (Part H) and the game's own industrial steps [A: which ones, chosen when built] | **Lets** the yard come before the boat, as it did at Sevmash [S]. **Noticed by** the research tab | None |
| YD15 | **Her research's field** [O, card `yd-research-field`: "Dock and hull shop in making, her plan in arms"] | In [joint research](radio-data-links.md) (DL63), projects fall in a field by what they unlock; the dock and hull shop fall in **making**, her plan in **arms** by its tubes; no new field. Towns that share research then learn of it (SB52) | **Changes** what neighbours know before she is launched. **Noticed by** the towns that share the field | None |
| YD16 | **Her tech level** [A] | Industrial, the game's level for her real decade (the 1970s and 1980s), as her trade rows' `requireTech` reads it | **Lets** tribal traders never carry her goods. **Noticed by** the trade stock check | None |

### As built: her parts and her research (YD11 to YD16, 28 Dec 2026)

**Built** in Framework 0.934.0 (the stage bill and the gate's button), D'thorga Vehicles 0.180.0 (dry docks' research) and D'thorga Submarines 0.30.0 (the hull shop, the parts,
her research). Every figure is authored [A].

- **Her bill is one per stage** (YD11): `PhobosStageBillDef`, a parts bill with a stage, on the frame's four stages and the vehicle's fifth. The shell of each stage stays plain
  steel, plasteel or components. Her motors are the parts bench's electric motors, so another mod's may stand in.

| Stage | Parts | Shell |
| --- | --- | --- |
| 1 | 6 keel block sets, 2 pressure hull sections | in `HerStages.xml` |
| 2 | 16 pressure hull sections, 8 bulkhead rings | the same |
| 3 | 20 outer hull panels, 4 sail sections, 8 launch tube sections | the same |
| 4 | 6 bulkhead and door sets, 7 station consoles, 1 switchboard | the same |
| 5 | 4 electric motors, 2 shaft and propeller sets, 4 ballast pumps, 20 battery cells, 3 masts | in `Her.xml` |

- **All her parts together** [sum]: 122.6 days of one person's work at the benches (the table above asked for about 120), 9,480 steel, 240 wood, 940 plasteel, 249 components and 200
  chemfuel, besides the shells.
- **The hull shop** (YD12) is 7 by 3 cells, 3,000 W, on the Motor pool menu. Four people share a bill (`CompProperties_PhobosBillCrew`, the many-hands rule's size for it), and its rolls
  wear as the rotary press's do. It makes eight goods; the vehicle parts bench makes the five that are wired or fitted.
- **One person carries one section** (YD13's open question, read in the game's code [C]): the game carries by the room a thing takes, not its weight
  (`Pawn_CarryTracker.MaxStackSpaceEver`), so a 130 kg section goes in one trip. Its weight counts in caravans and vehicles.
- **Three projects** (YD14) on the tab **D'thorga: Submarines**: **dry docks** (2,000; Stonecutting, Machining, Electricity; D'thorga Vehicles', given free once to a colony that is older),
  **pressure hulls** (4,000; and Fabrication, at a hi-tech bench) and **strategic submarine** (6,000 with a multi-analyser; and vehicle parts, batteries and the satellite
  missile, whose tubes hers follow [A]). The Fathom's own projects moved to a tab of their own, **D'thorga: Seabed**, which stays set aside.
- **Their fields** (YD15; Signals and Society 0.566.0): dry docks and pressure hulls in making, her plan in **strategic weapons** since Signals and Society 0.572.1 [O, card
  `yd-plan-field`, 28 Dec 2026: "Strategic weapons"]. It was in arms, as the owner answered on 17 Dec 2026, before there was such a field.
- **She is laid down from the gate** [A]: **Lay down: strategic submarine**, greyed with its reason (research, the dock not drained or not fit, no room). It costs nothing, and its tooltip lists every
  stage. The dev button stays for tests.
- **None of the thirteen was in any trader's hold** (YD25) until the shipyard hall came, the same day (slice sub-yd-s6).
- **Pictures**: their own since D'thorga Submarines 0.35.0, from `assets/phobos-submarines/requests/hull-parts-paid.json`: thirteen goods from two sheets, and the hull shop in one view that the
  game turns. **The five fitted goods were put in by the agent**, not picked: the Picks page showed both sheets as one pick. The goods are drawn 0.9 to 1.8 cells across, never to scale [A].

## Part three: keeping her (SB68; YD17 to YD23)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| YD17 | **Wear by the machine model** [A] | Each of her systems (motors, shaft seals, ballast pumps, masts, sonar, the air plant, the switchboard) is a machine of [the shared model](../machines-and-chemistry/machine-systems.md), wearing by hours run and failing by its own rules. Closed, the hours come from her sums (SB3); opened, from the running machines | **Lets** a long patrol cost her something real. **Noticed by** her window's systems list, the refit list | Low: worn parts warn first |
| YD18 | **Her hull tires by dives** [O, card `yd-hull-fatigue`: "Dives tire her hull, inspected in the dock"; the figures A] | Every dive and surfacing is a cycle, and her hull has a number of cycles before it needs its inspection in the dock [I: pressure hulls are rated so; no source opened, our figure authored]. Deep dives count more. Ignored, her test depth falls a rung | **Lets** the dock matter after her build. **Changes** how often she dives. **Noticed by** her window | Low: warned well before |
| YD19 | **A refit between patrols** [O, card `yd-refit-where`: "At her berth; in the dock only for what is under water"; the ratio A] | After each patrol, a refit list made from her wear: **most of it is done at her berth** (filters, pumps, stores, the air plant), **and what lies under the water needs the dock** (shaft seals, propeller, tiles, the hull's inspection), as Kings Bay's refit facility does its out-of-water work in its dry dock [S, search results]. A refit runs about half as long as the patrol before it [A: the Navy's average is 35 days in port to 77 at sea, S, search results] | **Lets** a refit be planned. **Stops** a boat at sea forever (SB68). **Changes** the colony's work between patrols. **Noticed by** SB53's gap: she deters nobody from her berth | None |
| YD20 | **Upkeep: stores, fuel, air** [A] | Loaded through her stores trunk and pipe joints ([rooms that close, RL12 to RL15](rooms-that-close.md#the-rows)); shore power, water and fuel at a steel post (`VehiclePipes.Ground`) [C, as her hull record read it]; candles and canisters from traders or D'thorga Chemistry (SP21) [O] | **Lets** a patrol be packed. **Noticed by** haulers, the power net | None |
| YD21 | **A long overhaul** [A] | After many patrols, or to change her grade or her tubes' loads, a refit in the dock that rebuilds her worn systems and fits new upgrades. **It can stall for want of parts**, as TK-208's ran from 1990 to 2002 [S]: the overhaul is a staged build of its own (YD3), and waits for its goods like any stage | **Lets** an old boat become a new one. **Changes** a season's work again. **Noticed by** every faction: she is not at sea | None |
| YD22 | **Two crews** [O, card `yd-second-crew`: "Two named crews, Blue and Gold"] | A second watch bill, Gold beside Blue, as every US missile boat has [S]: the second crew takes her out while the first rests ashore and does the refit. No new code past naming the lists: any colonist may be in either | **Lets** a large colony keep her out more of the year. **Changes** the deterrence gap (SB53) from a rule into a choice of people. **Noticed by** moods (a crew home from a patrol), the watch bill | None |
| YD23 | **A boat left too long** [A] | No refit for too long and her systems fail one by one, by the machine model; nothing breaks her at once | **Stops** a boat being forgotten for free. **Noticed by** her window, a letter | Low |

### As built: keeping her (YD17 to YD23, 28 Dec 2026)

D'thorga Framework 0.935.0 and D'thorga Submarines 0.31.0 (slice sub-yd-s5). **Every figure is authored [A]**; no navy's or yard's maintenance figure was opened.

- **Her systems are the vehicles' own** (YD17), by a loadout of hers with `hull` set (`HerSystems.xml`), shared with her sister. Days to wear right out, at the use named, and
  person-days for a refit from there:

| System | Days | Where | Work | Three quarters worn | Worn out |
| --- | --- | --- | --- | --- | --- |
| Motors | 60 at best speed (by the square of speed) | Berth | 9 | speed ×0.85 | ×0.6 |
| Shaft seals | 90 at sea, 45 at test depth | **Dock** | 8 | 2 dB louder | one rung, 4 dB |
| Ballast pumps | 75 under, 37 at test depth | Berth | 6 | dive control ×0.75 | ×0.45 |
| Masts | 30 up | Berth | 3 | a warning | jammed down |
| Sonar | 90 under | Berth | 6 | hearing ×0.8 | ×0.5 |
| Air plant | 45 under with 6 people | Berth | 5 | serves 2 fewer | 4 fewer |
| Switchboard | 100 at sea | Berth | 7 | plant ×0.85 | ×0.6 |
| Sea-water circuit | 60 at sea | Berth | 6 | 5 kW less cooling | 10 kW less |
| Propellers and tiles | 75 in the water | **Dock** | 9 | 3 dB louder | 6 dB, speed ×0.9 |
| Pressure hulls | 25 dives to test depth | **Dock** | 6 | a warning | one rung |

- **A dive's cost** (YD18) is a quarter of a deepest one just under the surface, rising by the square of depth (`HullUpkeepRule.DiveWeight`); only going deeper counts, so a dive and its surfacing
  are one cycle. Setting **Dives tire her hull**, on.
- **A refit's work goes by the wear** (YD19), a tenth at least, and a system it would take less than a tenth off is left alone, counted from what her age would leave of it. It never leaves one worse. All ten half worn are 32 person-days [sum]: two mechanics take about half a
  month's patrol, which is YD19's ratio.
- **Shore power** (YD20) is settled with her batteries' hourly sums, not by a cable under her: up to 10 kW, from what the net makes to spare and from its batteries above half. Water and fuel at the berth
  were there already (`VehiclePipes`).
- **Her overhaul** (YD21) is a second staged build on her own comp, four stages and 100 person-days, in a drained dock, which holds its flooding meanwhile. It waits for its goods as any stage does. Her age is
  what asks for it: 240 days at sea to its end, and a refit leaves up to two fifths of it behind. No refit runs beside it, and it ends one that was asked for. **Changing her grade there is not built**: her upgrades are fitted as any vehicle's.
- **Two crews** (YD22) are two lists of names on her watch bill, called aboard from her window while she lies still on the surface. Whoever is in neither stays put. Coming home after 72 hours or more leaves a good memory with everyone aboard.
- **Left too long** (YD23) each system fails by itself, said by the attention alert at three quarters and by letter when worn out. She always keeps her first rung below the surface.
- **Her watch bill is hers now**: until this slice only the measuring hull carried it.
- **Other factions' boats** (the vehicles' rule): one moored at a town we attack is as worn as her age makes her, between two refits, the same each time it is asked; one in a raid keeps the wear she came with; one we
  capture keeps her wear and is refitted as ours is.

## Part four: who sells what (SB69; YD24 to YD26)

**The shared rule** (`external/phobos-modkit/rules/trade.md`): every item gets its row in `config/trade-stock.json` **in the commit that
makes it**. None is made by this record; this is the plan [A].

| # | Goods | Who sells them [A] | Why |
| --- | --- | --- | --- |
| YD24 | Her general parts (electric motors, batteries, wiring, hose) | Whoever sells them now: they are the parts bench's roles, already in the table | Nothing new |
| YD25 | **Pressure hull sections, outer hull panels, sail and tube sections, keel blocks, bulkhead sets, station consoles, switchboard, shaft set** [O, card `yd-sections-source`: "Also sold by towns with a shipyard hall", against the lean of "made only"] | **Made at our hull shop, and sold by towns with a shipyard hall** of [world industry](../world/world-industry.md) (IN9), so a section is bought where a yard really stands (honest data), dear and rare [A: the price and stock]. **No trader's hold carries them**: their `config/trade-stock.json` rows say "sold only by towns with a shipyard hall" [A]. World industry has no shipyard hall yet, so it is added there first, as a hall of its own with its goods family [A] | A real boat's sections came from a yard [S]; a town that has one may sell to a colony that pays |
| YD26 | The dock's own fittings (gate, pumps, keel blocks for any boat) | Our parts traders, by a new tag for harbour gear [A] | A dock is useful for any boat; nothing strategic about it |

Missiles and warheads stay sold by nobody (the hub's SB69); candles and canisters keep their rows (SP21).

### As built: who sells what (YD24 to YD26, 28 Dec 2026)

D'thorga Framework 0.936.0, Submarines 0.32.0, Vehicles 0.181.0 and Industry 0.11.0 (slice sub-yd-s6). **Every price, count and cost is authored [A].**

- **A shipyard is a hall of D'thorga Industry's** (`PhobosHall_Shipyard`), its eighteenth kind, in a town of the industrial age or later. **Only a town by the sea, a lake or a river weighs one**
  (`needsWater`, read from the game's own coast and rivers) [A]. It costs a third more than other halls and turns out more; it takes metals, timber, components and parts. Its family of goods,
  **boat parts** (`PhobosGoods_BoatParts`), comes with D'thorga Vehicles.
- **A town with the hall has a second shop** (`PhobosTownShop_Shipyard`, the radio dealer's machinery), and what it stocks goes by the hall's size. A small yard has one or two kinds of hull part, one of each;
  a large one four to seven kinds, one to four of each. **They sell at about twice their worth** (the game's own price step "Expensive"), so her 16 middle sections are never simply bought at once.
- **Two trade tags of ours** [A, beside the owner's eight]: `DThorga_HullParts`, which nothing but a shipyard's shop reads, and `DThorga_HarbourGear`, which the parts traders read too.
- **A dock's gear is goods now** (YD26): the gate is built from five **gate sections**, the pumps fitted from two **pump sets**, made at the vehicle parts bench after Dry docks. The materials in all are what
  they were; the bench work is new. Keel block sets carry the same tag, since any boat in a dock can lie on them.
- **No yard without Industry**: without it no town keeps halls, so her parts are made at the hull shop or not at all, as the first design had it.
- **What the replay cannot say**: `economy-replay.py` counts every town as one by the water, so it would open more shipyards than the game.
- **Other factions** (the vehicles' rule): a hall is its town's, so an enemy town with a shipyard sells to nobody of ours, and taking the town ends it, as with every hall.
- **Pictures**: their own since D'thorga Vehicles 0.183.0, from `assets/phobos-vehicles/requests/harbour-gear-paid.json`. **Put in by the agent**, not picked: the sheet was made, but never reached
  the Picks page.

## Part five: what building her does to a region (SB70; YD27 to YD29)

**The real yards were towns of their own**: Severodvinsk round Sevmash's 27,000 people, Barrow round its hall [S]. In the game the colony
is the yard, and what it buys and builds is honest data the region can read.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk |
| --- | --- | --- | --- | --- |
| YD27 | **Her steel is bought somewhere** [A] | What the colony buys for her (steel, plasteel, components) is trade that really happened, and [the living economy](../world/living-region.md) and [world industry](../world/world-industry.md)'s prices and deals read it (IN16, IN23): the towns that sold run short and their prices rise, within the owner's 0.8 to 1.2 span (EC8) [O, that record's] | **Lets** a colony's great work move a region's prices. **Changes** where its neighbours buy. **Noticed by** prices, the towns' cards | None |
| YD28 | **Towns come to the yard** [A] | A town with a foundry or a shipyard hall may offer a deal to supply sections or steel for the season (world industry's IN37, "towns come to you") | **Lets** the build make a trading friend. **Noticed by** that town, the letter | None |
| YD29 | **How the world learns of her build** [O, card `yd-region-notice`: "Recon pictures, visitors and the colony's steel buying"; the threshold A] | Each faction learns from what it saw, with its date (SB52): **a recon picture of an open dock**, by stage; **a visitor or trader who walked past it**; and **the size of the colony's steel buying**, which traders talk about [A: a threshold, authored]. A roofed dock hides only the first. Treaties may count docks, as real treaties were checked by satellite pictures [S: the hub's source on national technical means; that halls were watched is our inference, I] | **Lets** secrecy be played even before launch. **Changes** a roof from comfort into strategy. **Noticed by** the gazette, war tension (SB53 starts only with her commissioned) | None |

### As built: what building her does to a region (YD27 to YD29, 28 Dec 2026)

D'thorga Framework 0.937.0, Signals and Society 0.567.0 and Submarines 0.33.0 (slice sub-yd-s7). **Every figure is authored [A].** Nothing in it names a
submarine: any work built in stages that carries `PhobosNoticedWorkExtension` is noticed the same way. **No setting is added**: prices, talk and offers go with
the living economy and world industry, as they did.

**Prices (YD27).** World industry keeps what the colony took from each town and what it brought, by family of goods and by day, for 60 days. At the quadrum's end the
town's price table counts what was taken as wanted there and what was brought as had, beside the towns' own dealings, inside the owner's span (EC8). **It is every trade and gift of the
colony's with a town, not only what she needs**, since a town cannot tell what its steel is for: at its own trader, its shops, its mines and farms, or through a visiting trader who carries it home. A
tanker's bulk load is not counted.

**Who learns of her (YD29)**, kept in the knowledge kit as a fact for each faction, with its day, the way it came and how many stages stood:

| Way | What it takes | What hides her | Day it counts from |
| --- | --- | --- | --- |
| **A visitor or trader** | One of another faction's, awake and not hostile, within 30 cells with a clear line of sight | Walls and doors | The day they leave the map alive and free. One who dies, is taken prisoner, is carried off or joins the colony never tells |
| **A recon satellite's picture** | More than a quarter of her under the open sky, in daylight | A roof, or thick smoke over her middle | The pass |
| **Traders' talk** | 4,000 silver of metals bought from towns within 60 days, counted from the day she was laid down. It names every faction that sold a tenth of it or more | Buying less, buying before, or making it | The day the sum is reached; they forget after 60 days, and may guess again |

- **The colony is told only what it could tell**: a visitor seen looking, a satellite it knows of, the talk itself. Her inspect pane lists those, and no other.
- **What is known passes from the frame to the vehicle** at stage 4, with the day she was begun, and is forgotten if she is taken apart or lost.
- **The paper prints the talk** as a story of its own kind.

**Towns come to the yard (YD28).** Once a quadrum, the nearest town within 60 tiles that knows of her, takes orders for goods and has a hall making something she still
wants writes a letter: how many, at what price, by its caravan or to be collected. What she wants is counted from her own stages, less what lies at home or is on order, and one step back into
what her parts are made from, so **a foundry offers steel and a shipyard offers sections**. At most half of what a hall makes in a quadrum, or one piece where a dearer one is within its whole quadrum; 100 to 3,000 silver's worth, at a fifth over the town's
own price. Yes makes an ordinary order for goods. **One letter a quadrum in all.**

**A fault met on the way**: goods of an order could not be bought from a caravan whose kind of trader does not deal in them, so an order brought by such a caravan came and went
unsold. Mended for every order.

**The four questions.** It **lets** a great work move prices and make a trading friend, and lets a colony keep her secret; it **stops** nothing; it **changes** a roof and a wall from
comfort into strategy; and **who notices** is every faction with eyes, traders and the paper.

**Risk: none by itself.** Knowing of her starts no war and sends no raid. A satellite's picture of her did not aim raids at first; it does since the owner answered
the card `yd-raid-first` ([below](#as-built-raiders-go-for-her-first-for-a-while-28-dec-2026)).

**Not built from the design's rows**: treaties that count docks. There is no treaty about boats yet to count them for; it comes with the missiles' treaties (SB53).

**Other factions** (the vehicles' rule): they build out of sight, on the world map, so nothing of this runs for them; a hull captured half-built on a map we take is noticed as ours once it stands at a home.

**Cost [A, not measured]**: once an hour, for each such work, the other factions' people on its map and one line of sight for each one near; once a day a walk of the trades kept; once a quadrum a walk of the towns.

**Tools**: two dev actions in D'thorga Signals and Society, under **Great works**, make every people hear of her and ask the towns for an offer at once.

### As built: raiders go for her first, for a while (28 Dec 2026)

D'thorga Framework 0.946.0 and Signals and Society 0.573.0. **The owner's choice [O]**, card `yd-raid-first`: "Her first, for a while".

- **When** [O]: a raid the storyteller sends, from a hostile faction whose satellite pictured her within five days while she was being built, with the setting **Hostile
  satellites aim raids** on. The raid's time, kind, size and sender stay the storyteller's: no raid is added.
- **What they do** [O]: they go for her before anything else, for at most three hours from the moment they come, then carry on with their raid.
- **They leave sooner** [A] once they have undone all there was of the stage under way, or she is finished or gone. A stage with no work done yet holds them the
  whole three hours: they can't tell.
- **What the raid would have done without her comes after her** [A]: the jammer they hunt, the generators a picture showed, the stores a plan is for, or the plain assault.
  So she is put in front of the three aims in `RaidAims` and takes no raid from them.
- **They go by the picture** [A], as for generators: a roof put up afterwards doesn't turn them until the five days are over.
- **The colony is told**: the satellite's message says that their next raid may go for her, the raid's letter that they do and for how long, and a message when they leave her.
- **Not every raid** [A]: a sapper or breaching raid, a siege, a psychic ritual's, one that gathers first and shamblers keep their own way.
- **For any great work** with `PhobosNoticedWorkExtension`, another author's ship too.

**In her last stage a hit now takes work, not her** (YD10). Her frame has always taken every hit on the stage under way. Once she was a vehicle, though, Vehicle Framework damaged
her own parts, and enough of it would have wrecked her: the 1,500 hit points of her last stage were in her Def and nothing read them. The card promised that finished stages are never
lost and that she can't be destroyed, so a hit on a hull with stages left now comes off the stage under way, for every ship built in a dock. From her last stage on she is a
vehicle like any other. An overhaul in the dock is not her building, so she can be damaged then.

**The four questions.** It **lets** a picture from orbit matter to a dock; it **stops** nothing; it **changes** a roof from a comfort into a defence, and gives the colony up to three
hours in which it knows where the raiders are; and **who notices** is the player, by three messages.

**Risk: moderate**: some of one stage's work, never a stage and never her. **No new setting.** **Saved**: the raiders' lord job with the map (its keys are pinned by
`tests/test_raid_aim_save_keys.py`). Signals and Society can't be taken out while such a raid is on the map, as with its other aims.

**Cost [A, not measured]**: one fact looked up for each great work when a raid's letter is written; once a second, for such raiders only, a look at the works they came for; one
comp looked up for each hit on a vehicle.

**A dev action**: **Great works: every hostile people pictures those in the open now**, under **Phobos Radio**.

## Part six: tools (SB71; YD30, YD31)

**Tools before reading, and game-free where they can be** (the owner's rules): each is written in phobos-modkit with a RimWorld adapter,
or here only where it reads this game's saves.

| # | Tool [A] | What it answers |
| --- | --- | --- |
| YD30a | **`query-save.py` reads a build in stages**: every staged frame on every map (stage, work left, goods in place) and every boat's refit list and wear | "Where is her build up to, and what does it wait for?" |
| YD30b | **Checks for states the build must never hold**: a stage done with its goods missing; a frame and her vehicle both present; a flooded dock with no gate; a boat on a dock floor that is water with the gate shut and dry beside it | `query-save.py checks`, beside the ledger's checks (step 6 of rooms that close) |
| YD30c | **A bill tree, game-free** (`phobos_modkit bills tree`): a staged build's every stage, each part's own bill opened down to raw goods and bench hours | "What does she really cost, and which bench is the bottleneck?" before the owner plays it, so the two-quadrum figure (YD5) is checked by sums, not by guessing |
| YD30d | **Dev actions**: finish a stage (built in the second slice, with laying her down), flood and drain, age her by a number of patrols | Trying each stage's picture and the refit list without a season's work |
| YD31a | **`game-runs.py` pictures of each stage**, on a copy of the owner's save (GR3), against the accepted ones | That each stage's picture shows what is built, and only that (the shared rule on upgrades and pictures, both ways) |
| YD31b | **A Companion page, "Works in stages"**, game-free: every staged build in a save (her, power stations, radar sites), its stage and what it waits for; her refit list beside it [A]. **It waits for Companion's page rules and follows them** ([Companion's own speed, SP3](../tools-and-code/companion-speed.md#sp3-the-page-rules), slice `sp-s2.1`; the owner, card `sp-page-rules-order`, 22 Dec 2026: the page rules first) | The owner sees the yard without opening the game |
| YD31c | **The patrol replay** (SB71's first tool) | **Belongs to Part F's record** ([finding and depth](submarine-finding-and-depth.md)), where SB40's figures are set; named here so it is not lost |

### As built: the tools (YD30 and YD31, 28 Dec 2026)

D'thorga Framework 0.938.0, phobos-modkit 1.347.0 and D'thorga Companion 0.231.0 (slice sub-yd-s8). **All of them only read**, but the dev buttons.

| # | The tool | What it does |
| --- | --- | --- |
| YD30a | `python scripts/query-save.py works` | Every work built in stages in a save (her hull, her last stages, an overhaul, power places, radar sites): its stage, the one thing it waits for and what it still takes; then what wears and is due a refit. Where our mods save it is `config/works.json` |
| YD30b | `python scripts/query-save.py checks` | Four checks: a flooded dock with no gate, an unbuilt hull standing on dock water, a hull being built and overhauled at once, and, to look at, work done on a stage with nothing brought |
| YD30c | `python -m phobos_modkit bills tree --root ../../.. --work "strategic submarine on the blocks"` (from `external/phobos-modkit/python`) | Every stage's goods opened down to raw goods, the days at the site and at each bench, and the slowest bench |
| YD30d | Dev buttons on the dock | **DEV: Flood now** and **DEV: Drain now**, refused where a player would be. Finishing a stage and a month's patrol were there already |
| YD31a | `python scripts/game-runs.py take --kind screens` | Four more pictures: her hull with none, one, two and three stages standing, each put down on clear ground of the save's copy and taken away again |
| YD31b | **Works in stages**, a page of D'thorga Companion | The same report as YD30a, for any game whose repository has a `config/works.json` |

**What she costs, by the bill tree** (the figures the design left to be checked; worked out from our Defs):

| | At the site | At benches | Together |
| --- | --- | --- | --- |
| **Person-days** | 170 | 123 | 293 |

- **For ten people that is about 29 days, the two quadrums YD5 set.** Its hand sum was 290.
- **The hull shop is the slowest bench**: 110 of the 123 days. Four people at it take about 28 days, as long as the whole; with one person at it she takes most of two years. A second
  hull shop, or sections bought from a town's shipyard, shortens the wait; a second dock does not.
- **Raw goods**: about 10,280 steel, 940 plasteel, 315 components, 240 wood and 200 chemfuel.
- **An overhaul** is 114 person-days.

**What differs from the design's rows:**

- **"A stage done with its goods missing" cannot be read from a save**, since a finished stage's goods are gone into it. The check looks for work on the stage under way with nothing brought.
- **"A frame and her vehicle both present" is no fault**: a colony may build a second. The works report shows two on one spot as something to look at.
- **"A boat on water with the gate shut and dry beside it" has no check**: the gate has no open or shut of its own, and a part-flooded basin is how a dock fills.
- **Stages 1 to 3 of YD5's table have pictures of their own** (D'thorga Submarines 0.35.0; the owner's picks of 28 Dec 2026 from `assets/phobos-submarines/requests/hull-stages-paid.json`).
  Stage 4's would never be seen, as she becomes a boat then. The game run that pictures them (test row 3272) has not been taken since.
  - **They are drawn to line up**: on her finished hull's own canvas, stages 1 and 2 after plans drawn by `assets/phobos-submarines/draw_stage_plans.py` (blocks, sections and rings as her bills count
    them, all inside her finished outline), stage 3 as an edit of her finished hull's original. `scripts/art/ship_submarine_stages.py` lays each by her hull's own transform, and refuses one that sticks out of her finished shape by more
    than an eighth of a cell. One picture each: the game turns it with her frame.
  - **Stage 1's blocks came too large, and all of it about a cell too near her stern**, so that script brings its twelve blocks and barrel in to 86% [A] and stands each on its place in the plan.
  - **Stage 3 has no propellers and no red band**: her propellers come at stage 5 and nothing is painted yet. Her finished hull, shown from stage 4, already has both [A: left as it is].
  - **Cost**: about US$0.15 for the three, at US$0.05 each, against a ceiling of US$0.20 each. All seven pictures of 28 Dec 2026 cost US$0.33. The image service's safety check refused stage 2 once
    ("violence") and drew it the second time from the same words.
- **YD31c, the patrol replay, is not here**: it belongs to [finding and depth](submarine-finding-and-depth.md).

**A next game** needs an adapter that reads its saves into the same snapshot, and its own `config/works.json` (the kit's `docs/works.md`).

## Part seven: a contract for other authors (SB72; YD32 to YD34)

| # | Row | What it is [A] |
| --- | --- | --- |
| YD32 | **A staged build is a Def** | `PhobosStagedBuildDef` in the Framework's core: its stages (label, parts bill, person-days, skill, picture, most hands), and what it gives at each (a frame, then a vehicle, as YD6 says); the world map's `SiteStage` shape kept where it fits, so one idea has one shape [I: the two to be joined or kept apart when built, by the one-place rule] |
| YD33 | **A dock is a Def extension** | On any building: its basin's size, its gate's cells, its pumps' rate, and which hull sizes it takes, so another author's dock, or a dock for a larger ship, needs no code |
| YD34 | **A vehicle names its build** | A mod extension on a `VehicleDef`: "built in a dock, by this staged build". Another author's long ship can then be built in our dock in stages; a vehicle without it keeps Vehicle Framework's one-frame build [C] |

**Names promised on the [stability page](../../modding/stability.md) once she is public** (SB72), together with her hull plan's fields
([her hull](strategic-submarine-hull.md#her-plan-as-data-sb13-sb72)), tube loads (Part H), walk-in machines and census marks.

### As built: the contract (YD32 to YD34, 28 Dec 2026)

**Built in D'thorga Framework 0.945.0, D'thorga Vehicles 0.182.0 and D'thorga Submarines 0.34.0** (slice sub-yd-s9). **Written for another author, it is the guide
[Ships in a dock](../../modding/ships-in-a-dock.md)**, with a whole example mod of XML alone (`examples/DthorgaShipExample`: a barge, her frame and a small dock).
Every choice here is the agent's [A] unless marked.

**Most of it was there already** [C]. Each row against the code, as it was before this slice and as it is now:

| Row | Built before | Added now |
| --- | --- | --- |
| **YD32** | The stages, in the core: `PhobosStagedBuildExtension` on the frame's ThingDef, the work (`StagedWork`), a parts bill for a stage (`PhobosStageBillDef`), what the frame becomes and the stages after it | One parent for every frame (`PhobosStagedFrameBase`). A stage's picture is drawn **in place of** the game's frame look: until now the tiles lay over it. Stages are counted, not written by hand. Checks at start-up |
| **YD33** | `PhobosDryDockExtension` on the gate: basin length, floor, water, both pump rates, and a largest hull **that nothing held a hull to** | The largest hull is kept to; left out, it is whatever the basin has room for. A gate may come with its pumps (`pumpsBuiltIn`). Our gate's Def has a name to inherit from. Checks at start-up |
| **YD34** | Nothing. A gate offered every frame that became a vehicle, whoever's it was | `PhobosDockBuiltExtension` on the VehicleDef: its frame, and the docks it may be built at. A gate offers the ships that name one |

**What differs from the design's rows:**

- **There is no `PhobosStagedBuildDef`.** What is built is a ThingDef on the map, so its stages sit on it as an extension; a Def beside it would be a second name for one thing.
- **The world map's stage and the map's are one shape** [YD32's open question]: `PhobosMapStage` is `SiteStage` with hit points and a picture. Two of its fields mean nothing in a dock.
- **"Its gate's cells" are the gate's own `size`**: the basin is as wide as the gate.
- **The ship names the frame, not the other way round**: the frame may still say `becomes`, for a building built in stages with no dock.

**What a mistake says.** A dock, a frame and a ship each name the others, so none of them can check the whole. `DockContract` reads all of them once, at start-up, and `DockContractRule`
(game-free, with tests) says what is wrong and what to write instead. **It is logged always, not only in dev mode**, since a ship that no dock offers has no other way to say why. A ship
that would go wrong (another size than its frame, no boat, a frame that becomes something else) is left out of the buttons; the rest are named and the ship is still offered.

**Two faults of ours found on the way**, neither of which touched her:

- **A ship of an even size would have landed one cell off her frame**: Vehicle Framework covers other cells than a building's when an even-sized vehicle faces south or west. Her 9 by 45 is
  odd both ways. A frame's vehicle is now set down where it covers the frame's own cells (`Footprints`).
- **A stage's picture lay under the frame's tiles**, which nobody saw because no stage has one yet.

**A fresh reader, given only the code, found eight more faults the same day**, after every test had passed. Seven were the contract's own words and checks (a gate that added its figures to its parent's was judged by
the parent's; fewer than four builders could not be asked for; a stage with no goods was named only in dev mode). **One was older and could cost a player**: pressing **Lay down** destroyed goods lying where the
hull would lie. They are moved aside now (Framework 0.945.1).

**The four questions, for the contract:**

| Lets the player | Stops | Changes | Who notices |
| --- | --- | --- | --- |
| Build another author's long ship in our dock, in stages, by many hands | A ship built whole from the menu, if its author takes it off; a ship too large for its dock | A gate has a button for each ship, grey with its reason where the ship doesn't fit | As her: whoever the frame's `PhobosNoticedWorkExtension` lets notice it |

**Other factions' ships.** The contract is about building, so it does nothing to a ship nobody is building: a raider's, one at a base we attack and one we capture are finished ships in commission, whatever
their Def says. Only a frame that becomes a ship starts its stages. A half-built ship of any mod's is hit as hers is, a stage at a time (YD10), in her last stages too since Framework 0.946.0.

**Cost**: one pass over the Defs at start-up; nothing each tick, and nothing saved. **No setting.**

**For the owner to revise**, or on a card:

- **One ship lies in a dock at a time**, right behind the gate, however large the dock: since 28 Dec 2026 the owner's choice [O, card `yd-contract-several`].
- **A gate shows a button for every ship any mod adds**, those too large for it included, so the player learns that a larger dock is needed.
- **The names are not promised yet** (SB72): the guide and the stability page both say so.

**A next game** would need an adapter from its own Defs to `DockShipDef` and `DockDef`; the rule and its words have nothing of RimWorld's in them but the names of the fields.

## Other factions' boats, by the vehicle rule

| Mechanic | In a raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| The dock and a build in stages | A half-built hull is a target; a hit takes work off the stage under way (YD10) | Another faction's yard is world-map data (a shipyard hall of world industry), and **its boats come from its yards**, so hunting boats has an honest source (SB58) [A]. A base with a dock on its map shows it, half-built hull and all [A: only where that faction has one] | A half-built hull on a map we take stays as it stood; finishing it needs our research and our parts [A] |
| Wear and refits | A raiding boat's wear is her ledger's sums, never a map's | The same | Captured with her wear and refit list as found |
| Cost with several about | Frames tick rarely, as the game's frames do; a hostile boat's wear is one sum an hour (SB7) | The same | A second boat of ours |

## Settings with their risk [A, grades for the owner to confirm]

| Behaviour | What the player can lose | Grade | Setting [A] |
| --- | --- | --- | --- |
| A half-built hull hit by raiders (YD10) | Some of a stage's work, never a stage | Moderate | None of ours: the vanilla raid is the risk. Raiders go for her first only with **Hostile satellites aim raids** on |
| Wear and hull fatigue (YD17, YD18) | A failed system, warned before | Low | On; hull fatigue on, with its own switch [A] |
| A boat left too long (YD23) | Systems, one by one | Low | On, with wear |
| **Build work** (YD5) | Nothing: a pace | None | **A preset setting**, "Submarine build work": half, normal, double [O, card `yd-build-scale`: "with a setting"]; added with the build, and then reported to the owner as every new setting is |

## Cost to run [A, nothing measured]

| Work | How often |
| --- | --- |
| A staged frame | As the game's frames: only while someone works on it |
| Flooding and draining | Once each: some 540 cells' terrain changed [sum: 11 by 49], then the region and path grid redone once |
| Wear | Her sums at each look, closed (SB3); the machine model's own rare tick, open |
| The refit list | Made once when she berths; read when shown |
| Region effects | The living economy's own looks; nothing of ours each tick |

## Saves and removal

- **The staged frame's Def name, its stage index and its work left are saved keys** once a save holds them, never renamed after release.
- **Removing D'thorga Submarines with her half-built**: the frame is gone with the mod; the goods already put into finished stages are
  lost [A: the game drops a removed mod's things], and the uninstall sweep says so first. The dock is D'thorga Vehicles' and stays.
- **Removing D'thorga Vehicles** removes the dock, so D'thorga Submarines cannot be kept without it: it is a hard need already [O].
- **A flooded dock** saves as its terrain; with our water terrain gone, the game falls back to its own [I: to be checked], so the uninstall
  sweep drains it first.

## What another game would need

Under [every game from the start](https://github.com/phobos-dthorga/phobos-modkit/blob/main/rules/every-session.md#every-game-from-the-start): **a build in stages, a
bill tree and a "Works in stages" page are game-free**; a next game needs an adapter that reads its own frames or construction sites into
the same stages (Ostranauts' ship parts, Project Zomboid's multi-stage carpentry), and the bill tree reads any game's recipes as data.
The dock and her flooding are RimWorld's own.

## The cards

**All eleven answered by the owner on the Decisions page, 17 Dec 2026**, the day they were asked; ten as the agent leaned, one against.
Every option offered is kept here.

| Card | Options offered | The agent's lean [A] | Why | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `yd-dock-kind` | An open dry dock with a gate, roofed by the player as any room; a covered building hall of ours with a lift (one building, roof included); a slipway she slides down; a floating dock | **Open dry dock, the player roofs it** | One building, and the 11-wide basin takes a roof with no pillar; a hall of ours would be a second huge picture for what walls already do | **Open dry dock with a gate; the player roofs it** |
| `yd-dock-home` | Dock in D'thorga Vehicles, rule in the core; dock in D'thorga Submarines; both in the core | **D'thorga Vehicles** | Any boat can be docked; Vehicles never needs Submarines | **D'thorga Vehicles, beside the harbour** |
| `yd-vehicle-when` | At stage 4, so she is fitted out in the dock; only when the whole build is done; only once afloat | **At stage 4** | Fitting out overlaps building, as in real yards, and her people move in early | **At stage 4, when her fixed pieces stand** |
| `yd-build-scale` | About two quadrums for ten people, with a half/normal/double setting; about a year for ten; a few weeks for ten | **Two quadrums, with the setting** | A season's great work without stalling a colony's story; the setting lets players choose | **About two quadrums for ten people, with a setting** |
| `yd-sections-source` | Made only; also sold by towns with a shipyard hall (world industry); also sold by our parts traders | **Made only** | Nobody sells a strategic boat's hull, and a hull shop is the point of the yard. Shipyard towns can come later | **Also sold by towns with a shipyard hall**: against the lean |
| `yd-research-field` | Dock and shop in making, her plan in arms; all in making; a new sixteenth field for strategic works | **Making, and arms for her plan** | It follows DL63's own sorting by what a project unlocks; a new field would hold three projects | **Dock and hull shop in making, her plan in arms** |
| `yd-refit-where` | At her berth, and in the dock only for what is under water; everything in the dock; everything at her berth | **Berth, dock for under water** | As Kings Bay does; the dock stays worth having without making every refit a flood and drain | **At her berth; in the dock only for what is under water** |
| `yd-second-crew` | Two named crews, Blue and Gold; one crew only | **Two crews** | Costs only names on a list, and turns the deterrence gap into a choice of people | **Two named crews, Blue and Gold** |
| `yd-region-notice` | Recon pictures, visitors and the colony's steel buying; recon pictures and visitors only; nothing until she is launched | **All three** | Each is honest data the game holds, and trade volume is how a real build was noticed by its neighbours [I] | **Recon pictures, visitors and the colony's steel buying** |
| `yd-hull-fatigue` | Dives tire her hull, inspected in the dock; no hull fatigue | **Dives tire her hull** | Keeps the dock in use after her build and makes a deep dive a choice | **Dives tire her hull, inspected in the dock** |
| `yd-trials` | Trials before she counts as commissioned; no trials, she counts once afloat | **Trials** | A known boat before a first patrol, and a commissioning that the world can notice | **Trials before she counts as commissioned** |

**Two later cards, from YD6, answered on the Decisions page on 18 Dec 2026**, both as the agent leaned.

| Card | Options offered | The agent's lean [A] | Why | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `yd-becomes-which` | The measuring hull, for now; stay a finished frame until she is drawn | **The measuring hull** | The whole path from laying down to fitting out can be played now, at her size and plan; her own Def later is one line | **The measuring hull, for now** |
| `yd-flood-before-machinery` | The dock holds its flooding until stage 5 stands; she floats once flooded, whatever is built | **Hold until stage 5** | Her machinery is what makes her a working boat | **The dock holds its flooding until stage 5 stands** (built with stage 5) |

**Two cards from her research, answered on the Decisions page on 28 Dec 2026**, both as the agent leaned.

| Card | Options offered | The agent's lean [A] | Why | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `yd-plan-field` | Strategic weapons; arms, as it was | **Strategic weapons** | Her eight tubes are what she is for, and the silo her missiles share is in that field | **Strategic weapons** (Signals and Society 0.572.1) |
| `yd-plan-after` | The satellite missile, as built; only the strike missile and its silo; nothing of missiles | **The satellite missile** | Her tubes follow the research of the silos, and the satellite missile is the last of it. It keeps her a late, great work | **The satellite missile, as built** |

**Two last cards, answered on the Decisions page on 28 Dec 2026**, both as the agent leaned: one from the contract, one from what building her does to a region.

| Card | Options offered | The agent's lean [A] | Why | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `yd-contract-several` | One ship at a time, as built; several where they fit, one behind the other; several, each where the player sets it down | **One at a time, as built** | The strategic submarine fills her dock, and no other ship is built in one yet. Several would share one flood, so the first ship finished waits for the last | **One at a time, as built** |
| `yd-raid-first` | No, as built: a picture of her only tells its faction what is being built; her first, for a while: up to three hours on her before anything else, then their assault, only within five days of the picture and with "Hostile satellites aim raids" on | **Her first, for a while** | She is the most telling thing in the picture, and it makes a roof over the dock matter. It costs work, not the boat | **Her first, for a while** ([as built](#as-built-raiders-go-for-her-first-for-a-while-28-dec-2026)) |

## Who chose what

- **The owner [O]:** the brief of 17 Dec 2026; everything this builds on from the hub, her hull and her plant (a scaled hull at a berth,
  fixed hull and free decks, her own mod, posts joined into one long berth, D'thorga Vehicles as a hard need, intermediate parts over raw
  cost, many hands, candles and canisters from traders and D'thorga Chemistry).
- **The owner, by card, 17 Dec 2026 [O]:** an open dry dock the player roofs; the dock in D'thorga Vehicles; she becomes a vehicle at
  stage 4; about two quadrums for ten people, with a setting; hull sections also sold by towns with a shipyard hall; making for the dock
  and hull shop, arms for her plan; refits at her berth, the dock for what is under water; two crews; recon pictures, visitors and steel
  buying; hull fatigue; trials before commissioning.
- **The owner, by card, 28 Dec 2026 [O]:** raiders who pictured her go for her first, for up to three hours; one ship in a dock at a time.
- **The agent [A]:** every row's design, the dock's size, the stages and their work figures, the parts list, the research steps, the
  refit ratio's use, the tools, the contract's shape, every card's lean.

## Limits and unknowns

- **How the dock's cells become water and back** (YD8) was read on 18 Dec 2026 [C]: [how it was read](#how-the-dock-becomes-water-c).
  **A boat lying in a drained dock is on terrain she cannot sail**, which Vehicle Framework allows (she simply cannot move); how it treats
  her there over a long stay is not yet seen in play.
- **How one very heavy good is carried** (YD13) is unread [I].
- **Whether our recon satellites see only under open sky** (YD4) is to be read in [the recon satellites record](../space/recon-satellites.md).
- **Every work figure is authored**; the bill tree (YD30c) is how they are checked before the owner plays them.
- **The Navy's 77 and 35 days, Groton's role and Kings Bay's dry dock were seen in search results only**, and are used for a ratio and a
  shape, never as a figure of ours.
- **No figure for building a real boat in hours, or in tonnes of steel, was found.** An Ohio built in 88 months was seen in a search
  result only and is **unverified**; it is not used.

## Sources

Read on 17 Dec 2026. "Wikipedia" is a secondary source and is named as such; nothing here implies any of these authors or organisations
endorses our design.

- **Sevmash**: [Wikipedia, Sevmash](https://en.wikipedia.org/wiki/Sevmash) (opened: the covered slipway of the mid-1970s, the workforce of
  2009). [Wikipedia, Russian submarine Dmitry Donskoy (TK-208)](https://en.wikipedia.org/wiki/Russian_submarine_Dmitry_Donskoy_(TK-208))
  (opened: the hall built for the Typhoons, her dates, the refit of 1990 to 2002 and later ones).
- **Electric Boat**: [General Dynamics Electric Boat, Quonset Point](https://www.gdeb.com/about/locations/quonset/) (opened: hull
  cylinders made and outfitted, barged to Groton or Newport News). Groton's land-level facility: [Electric Boat, Groton](https://www.gdeb.com/about/locations/groton/)
  (**seen in search results only, not opened**).
- **Barrow**: [Wikipedia, Devonshire Dock Hall](https://en.wikipedia.org/wiki/Devonshire_Dock_Hall) (opened: its size, its years, the
  Vanguards and Astutes, the shiplift, the redevelopment from 2014).
- **Kings Bay and two crews**: [US Navy fact file, ballistic missile submarines](https://www.navy.mil/Resources/Fact-Files/Display-FactFiles/Article/2169580/ballistic-missile-submarines-ssbn/)
  (**seen in search results only, not opened**: 77 days at sea, 35 in port, Blue and Gold crews);
  [USNI News, 3 Aug 2020, Sub Base Kings Bay](https://news.usni.org/2020/08/03/sub-base-kings-bay-keeping-current-ohio-subs-ready-prepping-for-incoming-columbia-class)
  (**refused our reader; seen in search results only**: the refit facility's dry dock). Two crews also in the hub's source,
  [Wikipedia, Ballistic missile submarine](https://en.wikipedia.org/wiki/Ballistic_missile_submarine).
- **Unverified, not used:** an Ohio delivered in 88 months (a GAO summary seen in search results); Columbia's suppliers counted at more
  than 5,000 in 48 states, and a submarine supplier base shrunk from about 17,000 in 1980 to 3,500 in 2020 (search results quoting a Navy
  official and the Department of Defense).
- **Code**: the game's 1.7 build (`RoofCollapseUtility.RoofMaxSupportDistance`, `StatPart_Glow` on `WorkSpeedGlobal`) and Vehicle
  Framework (`VehicleBuildDef`) read with `scripts/query-code.py` and `scripts/query-defs.py` from decompiles kept in `.local/`, never
  committed, and described in our own words.

**Linked from [buying her whole](../boats-and-submarines/strategic-submarine-order.md)** (29 Dec 2026, design only): a whole boat bought from a faction's yard, dearer than her parts from YD25's shipyards, so that building her stays the cheaper way (SO4).

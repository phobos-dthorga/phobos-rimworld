# Her hull and her rooms: Part B of the strategic submarine (16 Dec 2026)

**Status (24 Dec 2026):** **her quiet decides how far off she is heard** (Framework 0.899.0, D'thorga Submarines 0.27.0, piece `sub-s7.3`; [as built](#as-built-her-quiet-24-dec-2026)). **Her berth and anchoring are built** (Framework 0.828.0: posts joined into one long berth, and lying at anchor off a
coast; [as built](#as-built-her-berth-and-anchoring-20-dec-2026)), which finishes Part B's slice. **Her plan is built as data** (Framework 0.782.0: `PhobosHullPlanDef`, `HullPlanRule`, `HullBudgetRule`;
D'thorga Submarines 0.7.0: `HerPlan.xml`, her plan, her plant room's plan, her fixed pieces and her three floors; [as built](#as-built-her-plan-18-dec-2026)).
D'thorga Submarines 0.1.0 built the mod's frame with **the measuring hull**: a plain 9 by 45 hull on no build menu, for the hub's third
measurement ([below](#the-measuring-hull)). **Her rooms and budgets are built on the measuring hull** (Framework 0.782.0, D'thorga Submarines 0.7.0:
`CompPhobosHullRooms`; [as built](#as-built-her-rooms-on-the-measuring-hull-18-dec-2026)). **Her outside and her structure are picked and shipped**
(the owner's picks of 19 Dec 2026; D'thorga Submarines 0.7.1, [pictures](#pictures)), and **her own vehicle is built from it**, given by her
frame at stage 4 (D'thorga Submarines 0.8.0, Framework 0.798.0; [as built](#as-built-her-own-vehicle-19-dec-2026)); the measuring hull stays
for the recording. **Her sister boat is built** from her outside's second try (D'thorga Submarines 0.9.0; [as built](#as-built-her-sister-20-dec-2026)). **Her waterline band can be painted** (D'thorga Submarines 0.10.0, piece `sub-s10.4`; [as built](#as-built-her-own-vehicle-19-dec-2026)). **Her own window is built** (Framework 0.804.0, piece `sub-s10.2`; [as built](#as-built-her-window-20-dec-2026)), **so slice `sub-s10` is built**. **Her class takes the name of the colony's first boat** (D'thorga Submarines 0.12.0, the owner's answer to card `sh-class-name`; [as built](#as-built-her-classs-name-20-dec-2026)), **and the owner settled how it follows her** (cards `sh-class-rename`, `sh-class-lost` and `sh-class-sister`, 20 Dec 2026; D'thorga Submarines 0.12.1). **Her sister is sailed by other factions and graded by their yards** (the owner's three `sh-sister-` answers of 20 Dec 2026; [Part J](../boats-and-submarines/strategic-submarine-other-boats.md)). **The owner answered all six `sh-` cards on 16 Dec 2026**
([the cards](#the-cards)): four as the agent leaned, and two further: **her balance counts list as well as trim**, and **only floors
of ours made for her** go on her deck, so two floors joined the request. This is Part B (SB9 to SB20) of [the strategic submarine](../boats-and-submarines/strategic-submarine.md), opened for building by
the owner on 16 Dec 2026; rows SH1 to SH29.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (with
`scripts/query-code.py`, the game's 1.7 build and Vehicle Framework's), **[S]** a source says so ([sources](#sources)), **[I]** the agent's
inference.

## Read this first

- **The owner's four choices this record builds on** (15 Dec 2026, by card) [O]: **a scaled hull at a berth**, larger inside than
  outside, anchoring offshore where a coast cannot take her; **a fixed hull with free decks**; **our own design, Typhoon-inspired**:
  two hulls side by side, tubes ahead of the sail; and **her own mod**, D'thorga Submarines.
- **The image service cannot draw her in one picture at the size our rule asks.** (Methods for pictures past the services' reach are gathered in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md), part one.) A hull of 9 by 45 cells drawn 10 by 46 is 1,280 by
  5,888 pixels in game at Vehicle Framework's 128 a cell, and our rule asks for a master 1.5 times that. The OpenAI image service
  draws nothing longer than 3 to 1, nor past 3,840 pixels [C: `scripts/art/openai_images.py`, from its API reference]. So her picture is
  either one whole hull at about 83 pixels a cell, or sections joined. **The owner chose the whole hull, with the detailed parts drawn
  alone as overlays** (card `sh-outside-drawing`, 16 Dec 2026).
- **Nothing about her cost is measured.** The measuring hull exists so the owner can record it crossing a map (asked for first, as
  every recording is). Until then 9 by 45 is the agent's figure [A]. **If it costs too much, the owner will decide then** (card `sh-hull-size`: "We'll
  decide when and if it happens"). Recording before running her outside's picture is the agent's advice, since a shorter hull would
  waste it, never a rule.
- **Her inside is one deck, so nobody needs a ladder** (SB12): RimWorld's path finder has no step that jumps within a map [I]. Two
  hulls side by side make one wide floor, as the real boat's did.
- **Her fixed pieces are never moved by the player**: the pressure hull's wall, the bulkheads and watertight doors, the tubes, the
  control room's stations, the switchboard and the hatches. A building is kept from being taken down by its own Def
  (`building.deconstructible`, false) [C: `BuildingProperties.IsDeconstructible`], so no patch is needed for that.
- **Everything else is the player's**, and **five budgets** say what it costs her: weight and balance, power, cooling, air and quiet
  (SB15). Her balance is **trim and list both** [O]: bow against stern, and port against starboard. **Over a budget she still sails;
  she does less, and says why** [O] ([the budgets](#the-five-budgets-sb15)).
- **Other factions' boats are ledgers and sums, never maps** (SB7): every part here works for a hull nobody opens.

## The four questions

| | |
| --- | --- |
| **What it lets the player do** | Keep a great boat at a berth of their own, see her from the colony, walk her one long deck, and fit out every cell that is not her structure, with a figure for each choice before they pay |
| **What it stops them doing** | Building an impossible boat: one too heavy to dive, with more crew than her air serves, or a factory too loud to hide. And keeping her where the sea is too small: she needs a coast that can take her length |
| **How it changes the way they play** | A coastal colony plans its harbour round one long berth. Fitting her out becomes a puzzle of space, weight and noise rather than of walls |
| **Who else notices** | Raiders and recon satellites, who see her at her berth; the power net that feeds her there; every hunter, through her quiet; the census, which counts what was built |

## Her outside (SB9)

### Size, measured on paper

| | Figure | Why |
| --- | --- | --- |
| **Footprint** | **9 by 45 cells** [A, the hub's figure] | 9 wide is what the owner's sea takes ([working boats](../boats-and-submarines/working-boats.md#how-large-she-can-be): the large workboat is 9 wide); 45 is about a quarter of a Typhoon's 172 metres [S] at a cell to the metre |
| **Drawn** | **10 by 46** [A] | A cell larger than the footprint on each axis, as the X-1 test hull is drawn 5 by 10 on 4 by 9 |
| **Shape** | **1 to 5** [A] | A real Typhoon is about 1 to 7.5 (23 by 172 metres [S]). Ours is fatter, which suits her: the Typhoon's breadth is what set her apart |
| **Against the largest ship on the owner's list** | Ocean Overhaul's steel warship, about 17 by 39 (660 cells), measured off its own picture ([working boats](../boats-and-submarines/working-boats.md#how-large-she-can-be)) | Ours is 405 cells: longer, but less than two thirds of its area. **Measured against it as the art rule asks** (assets/AGENTS.md) |
| **Rivers** | A Large River (14 cells) or larger | Vehicle Framework lets a boat up a river 1.41 times its width [C: `VehicleProperties.ResolveReferences`]: 12.7 for her |
| **The map's edge** | Her centre stays 23 cells from it | Half her length [C, as the workboat's record read it] |
| **Turning** | A clear square of about **47 cells** | Her diagonal is 45.9 cells; Vehicle Framework checks only each end of a turn, not the swing [C] |

**Where she fits [I, scaled from the workboat's measurement].** The owner's present map (325 by 325) has an open square of 76 cells:
she turns there. At 250 cells a side it would be about 58, and at 200 about 47: **she turns on a 200 map only on a coast shaped like
the owner's.** In a cove or a lake she does not, and is refused before she sails there (SB9). A berth needs a basin of about 47 cells
clear water at its end.

### What Vehicle Framework does with her [C, from the workboat's code read, unchanged since]

| What | For her |
| --- | --- |
| **Finding a way** | The newer path finder reads any hull's footprint in a few looks: **a step costs her what it costs a Trawler** |
| **Moving** | Each cell she moves, the cells she held are let go and claimed again: **about 1.8 times the large workboat's work, which is about twenty times a Trawler's** [I]. This is what the recording measures |
| **Regions** | A set for each hull width on a map. **The large workboat is 9 wide too**, so the two share one set [I] |
| **On the world map** | One icon. Her size costs nothing there, and that is where she spends her life |
| **Depth of water** | None is read. The game's sea is never deeper than 500 metres in any case [C, from [Part F](submarine-finding-and-depth.md)] |
| **Her depths** | Part F's ladder, built in D'thorga Framework 0.729.0: her submersible comp will name `Phobos_DepthLadder_Patrol` (surfaced, periscope 18 m, launch 50 m, deep 200 m) with a `testDepthMetres` of 400, a Typhoon's [S], and a `pressureHullPart` of her pressure hulls. The measuring hull names the same ladder and test depth since Submarines 0.4.0 [A], so her tubes launch only surfaced or at launch depth ([her tubes](strategic-submarine-tubes.md), TB13) |

### Her look: Typhoon-inspired [O], our own [A]

| Row | What [A] | Real basis [S] |
| --- | --- | --- |
| **SH1 Two hulls side by side** | One broad flat-topped casing over two long pressure hulls, seen from above as a wide rounded hull with a faint seam down each side where the hulls lie | The Typhoon's two main pressure hulls under one light outer hull |
| **SH2 Tubes ahead of the sail** | Two rows of tube hatches in the deck forward, between the hulls; eight hatches [A, the hub's figure] in two rows of four, closed in the base picture | The Typhoon's twenty tubes in two rows forward of the sail, unlike every other missile boat |
| **SH3 The sail set aft** | A long low sail a little aft of her middle, its top rounded for breaking ice; masts stowed | The Typhoon's sail aft of amidships, strengthened for ice |
| **SH4 Planes and stern** | Bow planes folded into the casing; a cross of stern planes; two propellers in shrouds | Her retractable bow planes and two shafts |
| **SH5 Colour** | The casing near black, its anechoic tiles shown as a faint grid; a rust-red band at the waterline, painted by the game's second colour | Rubber tiles on the real boats' casings |
| **SH6 Bare** | No people, cargo, damage, text, numbers or open hatches: those are overlays or nothing (the paid-art rules) | |

**Every visible upgrade is its own overlay, planned now** (the shared rule on upgrades and their pictures): masts raised, the towed
array's fairing on a stern plane, a sail strengthened further for ice, tube hatches open, a snorkel up. Each overlay is drawn alone
on white and laid on by script (assets/AGENTS.md), so the base picture stays the bare hull. **Her upgrade tree is designed with her
systems**, not here: this record only promises the overlays a picture must leave room for.

## The measuring hull

**Built in D'thorga Submarines 0.1.0** (`Common/Defs/Phobos/Submarines/MeasuringHull.xml`):

| | |
| --- | --- |
| **What** | `PhobosSubmarines_MeasuringHull`, a Sea vehicle of 9 by 45 cells drawn 10 by 46, with a helmsman and eight crew places, the submersible comp of [the submersibles framework](submarine-framework.md), a 2,000-litre tank so a recording is never cut short, and parts (hull, motors, propellers, fuel tanks, ballast tanks, pressure hulls, battery bank) laid over her length. Every figure except her footprint is authored and not hers [A] |
| **Off every build menu** | Its blueprint's build menu is emptied, as the X-1 test hull's is. It appears only through the dev action **Vehicle systems: spawn a submersible**, which lists every hull with the submersible comp [C: `VehicleSystemsDebugActions.SpawnSubmersible`] |
| **Its picture** | Her own bare hull, the owner's pick of 19 Dec 2026 (try 1 of `hull-outside`), turned bow up, in its own colours with no paint (D'thorga Submarines 0.7.1). Until then it was the Seabed Crawler's, stretched |
| **The vehicle standard** | Listed with the Crawler and the X-1 under the submarine kind in `config/vehicle-standard.json`: no line applies to a hull for one recording |
| **What it is for** | The hub's third measurement, **a plain 9 by 45 hull crossing a map**. With kit 1.273.0 the performance report gives each map's own cost, which the hub's list said no tool gave. On one map, from Framework 0.848.1, its things are timed through the game's tick lists, every tick |

**The recording, when the owner chooses to make it [A]** (ask first, and save first, by the rule): on a copy of the owner's colony,
one measuring hull spawned on the sea, a recording while she lies still, and another while she sails across the map and back.
`python scripts/perf.py` then gives the hull's moving cost against the same map with her still. **What would change the plan:**

| If the recording shows | Then [A] |
| --- | --- |
| Her moving is small beside the map's own work | 9 by 45 stands; the art request is run |
| It is large only while she moves | 9 by 45 stands; she crosses a map rarely, and a note tells the player |
| It is large even still | The owner decides then [O, card `sh-hull-size`]: the card's options were 9 by 37, 7 by 35, or 9 by 45 with a note |

## Her inside (SB12)

**One deck of about 21 by 62 cells inside a wall, on a map of 23 by 64** (1,472 cells) [A, the hub's figure], laid out in her plan:

```mermaid
flowchart LR
    subgraph Port["Port hull, 8 wide"]
        PF[Forward: living] --- PM[Middle: living, stores] --- PA[Aft: workshop, galley]
    end
    subgraph Middle["Between the hulls, 5 wide"]
        T[Tubes, two rows of four, with passages between] --- C[Control room, across all three] --- H[Hatch to the plant room; the switchboard]
    end
    subgraph Stbd["Starboard hull, 8 wide"]
        SF[Forward: torpedo room] --- SM[Middle: living, sick bay] --- SA[Aft: air plant, still]
    end
    PF -.cross passage.- T -.cross passage.- SF
    PM -.- C -.- SM
    PA -.cross passage.- H -.cross passage.- SA
```

The names in each hull are **advice on the plan, never rules** (SB14) [A]: a place says what it suits, and the player builds what they
like.

| Row | What [A] | Why |
| --- | --- | --- |
| **SH7 Two hulls and a middle** | Each pressure hull is a long floor 8 cells wide; between them a strip 5 wide holds the tubes forward and the hatch aft. The control room spans all three amidships | The Typhoon's tubes between her hulls, and her control compartment between them amidships [S] |
| **SH8 Cross passages** | At least four, each 2 wide, joining the hulls through watertight doors | So a hauler's walk is short and no part of her is a dead end; a door shut in a fight seals a compartment (SB42) |
| **SH9 Compartments** | Bulkheads cut each hull into four or five compartments, each with its door. A compartment is the unit of damage, flooding and the census's place | SB42; Part F's compartments |
| **SH10 The curve** | Her wall follows the hull's curve: the outer cells of each hull are her wall, narrowing to the bow and stern. The floor plan is a Def, so the curve is data | Her look inside, and a reason narrow furniture of ours is worth building |
| **SH11 Her floor** | **Only floors of ours made for her** [O, card `sh-free-floor`]: her deck plating under every free cell, and two more of hers the player may lay over it, a rubber mat and a wood deck for the comforts [A]. The game's and other mods' floors are refused on her deck, with the reason. How the game is told so (a terrain affordance only her floors need, or a check at the designator) is read in code when it is built [I] | Her floor carries her look as her wall does, and each of her floors is one of her own pictures |
| **SH12 Light** | No sky: every room is roofed [C: a pocket map's roof is the game's]. Lamps are the player's to build | SB34's months without daylight |

### Her plan, as data (SB13, SB72)

**A hull plan is a Def** [A], so another author may add a boat without code:

| Field [A] | What it holds |
| --- | --- |
| `size` | The inside map's size, wall included (23 by 64) |
| `wall` | The cells of her wall, as runs and arcs, drawn in her wall's own picture |
| `fixed` | Each fixed piece: its ThingDef, its cell and turn |
| `compartments` | Each compartment's cells, name and doors |
| `places` | The plan's advice: cells marked living, stores, working, with a label |
| `hatches` | The cells where people and goods come in and out (her hatch to her berth, the trunk to the plant room) |
| `outsideMap` | Which part of her hull outside each compartment answers to (SB42), by her parts' keys |

**Where it lives [A]: the Def type in D'thorga Framework's core**, beside rooms that close, since any host with a plan (the large
workboat, a bunker, an orbital station of generation 5) takes one; her own plan is a Def in D'thorga Submarines. This follows the
hub's rule that anything another mod could use goes to the Framework.

### As built: her plan (18 Dec 2026)

**Built in Framework 0.782.0 and D'thorga Submarines 0.7.0** [A unless marked], so a later session (being hit, SF18 to SF20) can map her hull's
parts to her compartments from it:

- **The Def is `Phobos.Framework.Rooms.PhobosHullPlanDef`** (`src/PhobosFramework.Vehicles/Rooms/HullPlans.cs`). Where the table above named `size`,
  `wall`, `fixed` and `hatches` as separate fields, **the plan is one set of rows**, one character a cell, written bow first, the wall among
  them, so the map's size is the rows' and a reader sees her shape at a glance. `pieces` name each mark's ThingDef and turn, `hatches` each
  hatch mark's key (`outside` for her way to her berth, else the room it leads to), `compartments` and `places` give spans of columns
  (from the left) and rows (from the top), 0 first, and each compartment names its `outsidePart`, her hull part's key.
- **`HullPlanRule` checks a plan as the game starts** (game-free, tests in `HullPlanRuleTests`): every mark named, each hatch once, no two
  compartments over each other, every cell of free floor in a compartment, every compartment with a door or hatch, and every cell of floor
  reachable from the hatch outside through floor, doors and hatches. `HerPlanTests` reads her shipped XML through the same rule, so a slip in
  her rows fails the gate. `HullPlanRule.OutsideCell` stretches a plan row onto her hull's length (64 rows onto 45 cells).
- **Her plan, `PhobosSubmarines_HerPlan`**: 23 by 64, 1,081 cells of free floor. Each hull is 8 wide counting its inner wall (7 of floor), the
  middle 5; four compartments in each hull, three in the middle (tube space, control room, aft hatch space); bulkheads with a door at rows 16,
  32 and 48 in the hulls and 23 and 40 in the middle; four cross passages two wide (rows 9 to 10, 27 to 28, 35 to 36 and 55 to 56); eight tubes;
  six control room stations; her hatch under the sail at row 42; the switchboard at row 57; the trunk to her plant room at row 60.
- **Her plant room, `PhobosSubmarines_PlantRoomPlan`**: 15 by 17, one compartment of free floor, its one hatch leading back to her deck.
- **Her fixed pieces** are ThingDefs that cannot be taken down (the plan's Def refuses one that can): pressure hull, bulkhead, watertight door,
  missile tube, helm and planes, ballast panel, sonar station, plot table, fire control, signals station, main switchboard. Her pressure hull,
  bulkhead, watertight door, hatch and deck plating draw her own sheet `hull-structure`, picked 19 Dec 2026 (D'thorga Submarines 0.7.1); the
  others still borrow the game's own picture by path, tinted (accepted in `config/art-audit.json`).
- **Her floors**: deck plating (laid by her plan, never by the player) gives an affordance of hers, `PhobosSubmarines_HerDeck`, which her rubber
  deck mat and wood deck need, so they can be laid only on her deck. The hull's rooms keep the game's and other mods' floors off it (below).

### As built: her rooms on the measuring hull (18 Dec 2026)

**Built in Framework 0.782.0 and D'thorga Submarines 0.7.0** [A unless marked], on `PhobosSubmarines_MeasuringHull`, since her own vehicle
waits on her outside picture (no stand-in vehicle art):

- **`CompProperties_PhobosHullRooms`** (vehicle tie-in, `src/PhobosFramework.Vehicles/Hulls/HullRooms.cs`) names her rooms by key and plan:
  `deck` (her main deck, boarded from outside) and `plant` (her plant room). The keys are saved. Each is a room that closes
  ([rooms that close](rooms-that-close.md)): a pocket map hanging from her own map, laid out from its plan by the core's
  `GenStep_PhobosHullLayout` the first time, then closed into its ledger once nobody is in it and set down as it was the next time (bare
  when its plan is unchanged, RL6). Her plan's own pieces and hatches are fixtures, never set down twice.
- **Going aboard** is a right-click on her (**Go aboard**), which opens her deck and brings the colonist in at the hatch under her sail.
  **Hatches** (`Building_PhobosHullHatch`, the game's simple door tinted, as the walk-in machines' hatch) join the rooms: right-click one to
  go through; the room beyond opens on the way, and the colonist comes out at its hatch back. The hatch outside sets them beside her, and
  refuses while she is off any map. **Look inside** opens her deck and shows it; a room stays open while the player looks at it or anyone is
  in it, or always with **Keep her rooms open** on.
- **Only her floors** (SH11, the owner's card sh-free-floor): one postfix on `GenConstruct.CanPlaceBlueprintAt_NewTemp` refuses any floor her
  plan does not allow, and any thing the game would not carry on a gravship (`bringAlongOnGravship`, SB14), with the reason. It costs one
  dictionary look-up a placement on every other map.
- **The census** runs at her rare look every tenth time (an in-game hour) and when a room closes: every item, building and person in her
  rooms, open or closed (a closed room's from its ledger), less her fixed pieces. A thing's mass sits at its cell on her plan; a side room's
  at the hatch that leads to it from her deck [O, card `sh-side-room-place`, 18 Dec 2026: "At the hatch that leads to it"]: her one
  side room lies under that hatch, so it gives the same answer as its own place; a place of its own in the Def comes with a second side room [A]. Power is what powered machines
  draw and make, air what running air plants serve, noise the running loud machines heard together, cooling her figure in the sea's
  temperature. Her figures in her Def: lift 150 t, trim reach 1,500,000 kg cells, list reach 200,000, cooling 250 kW, air for 6, quiet
  40 dB, all [A].
- **Her window** says "In dock" in a dry dock's basin, which rooms are open, and the five budgets as figures; in Plain mode in words, never a
  decibel. **Only weight, trim and list refuse anything, and only a dive** (the owner's card sh-over-budget): `CompPhobosSubmersible`'s dive
  and depth orders ask `HullRooms.DiveRefusal` and grey with its reason.
- **Not built yet**: the slower dive near a limit (the window says her tanks are near their limit; it waits on the dive's own pace), each room's
  own place along her for the census, and what Part C's plant adds to heat and power. Her berth and anchoring (SB10, SB11) are built: [below](#as-built-her-berth-and-anchoring-20-dec-2026).

### As built: her own vehicle (19 Dec 2026)

**Built in D'thorga Submarines 0.8.0 and Framework 0.798.0** (slice `sub-s10.1`) [A unless marked], from her outside's picture, the owner's
pick of 19 Dec 2026:

- **`PhobosSubmarines_StrategicSubmarine`** (`Common/Defs/Phobos/Submarines/Her.xml`), "strategic submarine", nameable, 9 by 45 drawn 10 by 46,
  her picture in its own colours with no paint mask (plain Cutout). Her rooms, budgets, eight tubes and Part F's ladder are the measuring hull's,
  and her submersible comp names her `pressureHullPart`, as SF24 asked. Her blueprint is on no build menu: **her frame's stage 4 makes her**
  (`HerStages.xml`'s `becomes`, [her yard](strategic-submarine-yard.md#as-built-she-becomes-a-vehicle-yd6-18-dec-2026)).
- **Her parts sit where her picture draws them**: the outer casing over her whole footprint; the sail on her centre line (z -10 to 3); bow
  planes (folded in, so not drawn) and the stern planes' cross (z -19 to -17), both feeding her diving control; two propellers aft (z -22 to
  -20); and inside, her pressure hulls, ballast tanks, motors, fuel tanks and battery bank. **The four keys her plan's compartments name**
  (`PressureHull`, `FuelTank`, `BatteryBank`, `Engine`) are kept. Parts are saved by position: append only.
- **Every figure but her footprint is the measuring hull's for now** [O, card `sh-her-figures`, 20 Dec 2026: "Keep them until her
  plant", as the agent leaned]: her speed, fuel and time under are set from her plant and batteries (Part C, piece `sub-s12.4`, built in
  Framework 0.837.0 and D'thorga Submarines 0.22.0: her cooling 20,000 W and her motors 12,000 W at best speed on the game's power scale,
  SP30 to SP36 of [her plant's record](strategic-submarine-plant.md)), and her crew from her watch bill (Part E, `sub-pe-s2`), never scaled
  from the real boat beforehand, so no figure is set twice.
- **Her first upgrade tree** (`HerUpgrades.xml`, the rule that every vehicle of ours is upgradeable from its first Def): one node, **Larger
  ballast tanks**, 40 t more lift, for Steel and components standing in for her own parts until the hull shop makes them (YD11 to YD13).
  Framework 0.798.0 gives every hull with rooms three stats an upgrade adds to its Def's figures (`Phobos_HullLift`, `Phobos_HullCooling`,
  `Phobos_HullQuiet`; `CompPhobosHullRooms.Figures`). **Only lift had a node at first**, since it alone decided anything (a dive): her cooling held
  nothing back and her quiet changed nobody's hearing then, so a node for either would have promised what nothing read. **Her tree grows with each
  system** [O, card `sh-her-tree`, 20 Dec 2026: "Add nodes with each system", as the agent leaned]: a node comes in the slice that first
  reads its figure, never before. **Larger sea-water exchangers** (`Phobos_HullCooling`, +10,000 W) came with her plant, once her cooling
  held the plant back (`sub-s12.4`, D'thorga Submarines 0.22.0); **rafted machinery** (`Phobos_HullQuiet`, +10 dB) came once her census's quiet decided how soon she is found
  (`sub-s7.3`, D'thorga Submarines 0.27.0; [as built](#as-built-her-quiet-24-dec-2026)); and **each visible upgrade SH6 plans** (masts raised, the towed array, the sail strengthened for ice, a snorkel) comes
  once its overlay is drawn. The tree is not designed ahead of them.

```mermaid
flowchart TB
  LargerBallastTanks["Larger ballast tanks"]
  LargerSeaWaterExchangers["Larger sea-water exchangers"]
  RaftedMachinery["Rafted machinery"]
```

- **No paint yet; her band will take the paint** [O, card `sh-her-paint`, 20 Dec 2026: "Paint the band only", as the agent leaned].
  **As built (D'thorga Submarines 0.10.0, piece `sub-s10.4`):** her paint mask marks only SH5's rust-red waterline band, and her casing
  stays near black, as anechoic tiles are. **The band is the first colour** [O, the owner the same day, so the paint window's first picker
  is the one that works]; the second paints nothing. She draws with `CutoutComplexPattern`, and her `color` and `colorTwo` are the band's own
  rust red (115, 45, 39), measured by the export, so she looks as drawn until painted; the measuring hull, which wears her pictures, does
  the same. Her sister's `graphicData` is her own (`Inherit="False"`), since plain Cutout would multiply her by the band's colour.
  How it was made [A, figures authored]: `scripts/art/ship_submarine_hull.py` repaints try 1 with `repaired` paint (regions, then
  flecks repaired by Segment Anything 2.1's parts map of her bow-up copy, 4,093 parts, 3 minutes on the graphics card with the owner's go):
  the band at hues 0 to 15 and saturation 0.16 and up (it is drawn at hues 0 to 14 and saturation 0.31 to 0.79, every other pixel of her
  under 0.16). **Its ends needed one more step**: where the band tapers out at bow and stern, and where panel lines cross it, it is drawn
  darker than the exporter's outline floor (value 0.24), so regions left those pixels out and they stayed red under any colour (775 of
  them under a navy tint). `export_vehicle.grow_paint_by_colour` grows the band's paint through touching pixels of its hue (0 to 20,
  saturation 0.25 and up) down to value 0.08; nothing else of her is red, so it cannot reach her casing, and it runs only where a body
  asks for it. After it: 164,529 band pixels, **0 flecks** (`paint_check.py`), 6 reddish pixels left under a navy tint. The owner saw
  the card, tinted on dark ground, before it shipped (`.local/art/paint-review/submarine-band.png`).
- **The vehicle standard**: she is listed under the submarine kind in `config/vehicle-standard.json` and named by VS22, which stays planned
  until a `DiveReserves` reader counts her plant room's batteries. No other line applies to a boat with the submersible comp yet.
- **Not built yet**: her own sounds (every vehicle of ours sounds like itself; she has Vehicle Framework's sea defaults until a sound request
  is run) and her damage marks. Her window is [below](#as-built-her-window-20-dec-2026), and her sister boat [below that](#as-built-her-sister-20-dec-2026).

### As built: her window (20 Dec 2026)

**Built in Framework 0.804.0** (piece `sub-s10.2`, SB8) [A unless marked]: closed is most of her life, so her window is where she is run from
without opening her. `Window_PhobosHull` (`src/PhobosFramework.Vehicles/Hulls/`) serves any hull with rooms, opened by **Her window** on her
(the systems schematic's icon, since this is her schematic):

- **Each room's plan as a cutaway**, drawn lying down with her bow to the right: each compartment in its own muted shade, her wall and bulkheads
  dark, her other fixed pieces lighter, her hatches amber. A dot for each person in the room, **open or closed** (a closed room's from its
  ledger, as the census reads it: `HullRooms.People`). Over a compartment: its name, how many are in it and who.
- **Her rooms**, each open, closed with everything kept, or not yet opened, with a **Look inside** button each (greyed with its reason).
- **Her five budgets as gauges** (weight, trim, list, power, cooling and air as shares of their limits: green, amber past the census's slow mark, red
  past the limit), and beneath them the census's own lines, which keep Plain mode in words.
- **Only for her own crew**: the button and window are the player's only; another faction's boat has none, as the vehicle rule says.
- **Not in it yet, each with its own slice**: who stands at which post (her watch bill, `sub-pe-s2`), her plant's own figures (`sub-s12`) and
  the plot of contacts (`sub-s7`). "Her things" in the piece's name are read as what her census counts, shown by her gauges and people [I].


### As built: her sister (20 Dec 2026)

**Built in D'thorga Submarines 0.9.0** (slice `sub-s10.3`) [A unless marked], from her outside's second try, which the owner made a sister
boat's look (card `sh-hull-variant`, 19 Dec 2026: another hull of her class, such as another faction's, not a skin) [O]:

- **`PhobosSubmarines_SisterBoat`** (`Common/Defs/Phobos/Submarines/Sister.xml`), "strategic submarine (sister)", nameable, 9 by 45 drawn
  10 by 46, her picture `Phobos/Submarines/Sister/Sister` in its own colours with no paint mask, plain Cutout set on her own Def, so her
  sister's band paint (`sh-her-paint`) does not reach her. **She takes her class's label** [O, card `sh-sister-name`, 20 Dec 2026: "A class
  name for both"]: shipped as "strategic submarine (sister)" until Submarines 0.11.0, she has no label of her own now, so both read
  "strategic submarine" from one line of `Her.xml` until the colony's first boat names the class (card `sh-class-name`, answered 20 Dec 2026;
  [below](#as-built-her-classs-name-20-dec-2026)), and are told apart by their own names.
- **She inherits every figure of hers**: her Def's parent is hers (`Name` `PhobosSubmarines_StrategicSubmarineBase` on `Her.xml`), so speed,
  fuel, armour, mass, cargo, roles and stats cannot drift apart. Her parts and comps are her own lists (`Inherit="False"`, since a list would
  otherwise add to hers): her rooms on **her plan** (the same class), her five budgets' figures, her eight tubes and Part F's ladder repeat
  hers and change with them. **How she differs beyond her look follows the faction that built her** [O, card `sh-sister-differs`, 20 Dec
  2026: "By the faction that sails her", against the lean of her look only]: her maker's yard grades her quiet when she is made, by its
  tech and its towns' fortunes, and the grade stays with her when she is taken ([Part J](../boats-and-submarines/strategic-submarine-other-boats.md), OB5 to OB9).
- **Her parts sit where her picture draws them**, read from a cell grid over her shipped picture: the tube hatches at z 7 to 18 and the sail
  at z -10 to 3 as hers; **her stern planes are a broad bar across her whole beam at z -19 to -18 with its fin down her centre line from
  z -16 to the stern**, where hers are a smaller cross; and **her two propellers sit in ducts, closer in than hers, at x -2 to 2, z -21 to
  -20** (ducted propellers, 140 health against her 120 [A], for the shroud round each). Her four plan keys (`PressureHull`, `FuelTank`,
  `BatteryBank`, `Engine`) are kept, and parts are saved by position: append only.
- **Her own upgrade tree** (`SisterUpgrades.xml`): it starts with hers, **Larger ballast tanks**, 40 t more lift for the same Steel and
  components, and grows with each system as hers does (card `sh-her-tree`), so the two trees may part once she differs.
- **The vehicle standard**: she is listed under the submarine kind in `config/vehicle-standard.json` and named by VS22 beside her.
- **How other factions get her** [O, card `sh-sister-sails`, 20 Dec 2026: "Industrial factions with a coast", as the agent leaned]: each
  industrial faction with a coast town keeps one, in a ledger on the world map, moored at its largest coast town and set in that town's
  water when its map is made, where she can be taken ([Part J](../boats-and-submarines/strategic-submarine-other-boats.md), slice `sub-s11`, Framework 0.804.0).
  Her blueprint is on no build menu, as hers is (Vehicle Framework needs one for every vehicle), so she is the player's only by capture.
- **Not built yet**: her own sounds (Vehicle Framework's sea defaults, as hers), her damage marks, and other factions' boats at sea (Part J, OB10).

```mermaid
flowchart TB
  LargerBallastTanks["Larger ballast tanks"]
  LargerSeaWaterExchangers["Larger sea-water exchangers"]
  RaftedMachinery["Rafted machinery"]
```

### As built: her class's name (20 Dec 2026)

**Built in D'thorga Submarines 0.12.0** (`WorldComponent_PhobosSubmarineClass`, `src/PhobosSubmarines/ClassName.cs`). **The owner chose** (card
`sh-class-name`, 20 Dec 2026: "After the colony's first boat", against the lean of Audeamus class) **that her class takes the name the player
gives the first boat built** [O]; she and her sister then read "Name-class submarine", as "Audeamus-class submarine" for a first boat named
Audeamus. **The owner also chose, by the three cards that followed** (20 Dec 2026, each as the agent leaned): **the class follows her renames**
(`sh-class-rename`), **the class keeps her name once she is lost** (`sh-class-lost`) and **only a boat the colony builds names it**
(`sh-class-sister`) [O]. The rest is the agent's [A unless marked]:

- **A Def's label is fixed when the game loads, so the name is saved and written in code**: the world keeps it (`PhobosSubmarineClass_Name`,
  with `PhobosSubmarineClass_LeadId` and `PhobosSubmarineClass_LeadGone`), and when a game starts or loads, and whenever the name changes, it
  is written into the labels of her Def and her sister's and of the pawn kinds Vehicle Framework made for them [C: `PawnKindDef.label` is
  what an unnamed vehicle's label reads, through `Pawn.KindLabel`]. A new game, or another save, starts again from the labels in XML.
- **Before any boat is named, both read "strategic submarine"**, as their XML says.
- **Which boat names it**: the first strategic submarine of the colony's own (her Def, never her sister's) to be given a name. Vehicle
  Framework gives none until the player does [C: `Dialog_GiveVehicleName`, which starts from her label], so a name equal to her label
  (the dialog's starting text, pressed through) is no name. In practice it is the colony's first boat built, since a dry dock holds one at a
  time. **Only a boat the colony builds names it** [O, card `sh-class-sister`, 20 Dec 2026: "Only a boat the colony builds"]: a sister taken
  from another faction never does, and since D'thorga Submarines 0.12.1 neither does a hull of her Def that another faction's yards built
  (her rooms' `builtBy` set, `CompPhobosHullRooms`), should a fleet Def ever give one of hers to a faction; today only her sister sails
  with them (`SisterFleet.xml`). A dev-spawned boat of hers counts as the colony's own [A].
- **Renamed while she is the colony's, the class follows** [O, card `sh-class-rename`, 20 Dec 2026: "The class follows her renames"], so a
  slip of the keyboard can be put right, in her caravans too; taking her name away leaves the class's as it was [A].
- **Lost, the class keeps her name for good** [O, card `sh-class-lost`, 20 Dec 2026: "The class keeps her name"]: a boat destroyed is found
  on no map or caravan again, and one held by another faction is marked gone; later boats named by the colony never rename the class, and
  she does not take it back if she is retaken [A]. A boat lost before anyone named her names nothing, so the next one named gives the
  class its name [A].
- **Through a save and load** [checked in code, 20 Dec 2026]: the name, her thing ID and whether she is gone are the world's three saved
  values, and loading writes the name back into both Defs' labels before play (`FinalizeInit`); her thing ID is the game's own saved ID,
  so the same boat is followed after loading. `python scripts/query-save.py components` shows the three values in a save; no save held them
  yet that day. Test row 2793 asks for it in play.
- **A message says so** each time the class takes a name, and the seen-in-play note `submarines.class-named` (cases `first` and `renamed`)
  stands for test row 2793. Rows 2794 (she is lost, and the next boat named leaves the class's name) and 2795 (a taken sister never names
  it) are for the owner's eye; nothing happens there for a note to see.
- **Cost**: a look every 250 ticks reads her Def's list on each map and each caravan's pawns, and stops once her first boat is gone.
- **Kept in D'thorga Submarines, not the Framework's core** [A]: it has one class and one consumer, and two other sessions held the
  Framework's next versions that day. **A second class of ours named after its first boat** would need the Def names moved into a
  `DefModExtension` on each class's Defs and the component moved to the Framework, with its name test made a game-free rule there.

### Her fixed pieces (SB13) [O for fixed, the list A]

| Row | Piece | What it does | Fixed how |
| --- | --- | --- | --- |
| **SH13** | **Her wall** | The pressure hull, linked as a wall is, never mined, never built over | Not deconstructible; a hit to it is a hit to the pressure hulls part outside (SB42) |
| **SH14** | **Bulkheads and watertight doors** | Cut her into compartments; a door shut holds water and smoke | Not deconstructible; doors open and shut as the game's do |
| **SH15** | **The tubes** | Columns people walk between, each with a door to load it (Part H) | Not deconstructible; a tube is a general bay (the hub's generations) |
| **SH16** | **The control room's stations** | Helm and planes, the ballast panel, sonar, the plot, fire control, signals: the posts of the watch bill (SB32) | Not deconstructible; each a post |
| **SH17** | **The switchboard** | Where the plant room's watts arrive (SB22) | Not deconstructible |
| **SH18** | **Hatches** | Her way in from her berth, and the trunk to the plant room (SB20) | Not deconstructible |

**A fixed piece can be broken and mended, never removed** [A]. Broken, it does less (a broken helm cannot steer), and the census says so.

## Her free floor (SB14)

- **Any building, zone or stockpile**, ours, the game's or another mod's, counted by what it does (SB2), never by its name [O].
- **A building is lifted off and set back as the game's gravship does it** (SB5), so nothing needs to pack into a box.
- **A thing the game will not carry on a gravship is refused on her floor, with that reason** (`bringAlongOnGravship`) [A, from the hub].
- **Before the player pays**, the place the building would stand shows what it does to her five budgets ([below](#where-the-player-sees-them)).

## The five budgets (SB15)

**Each is a figure worked out from what is built, by the census, at each look and at closing** [A]. Each is game-free in the Framework's
`Rules/`, with tests, as SB3 says of her sums. Each lists what moves it, so the player can always find why.

| Row | Budget | What fills it | What draws on it | Short of it [A] |
| --- | --- | --- | --- | --- |
| **SH19** | **Weight** | Her ballast tanks' lift, set by her hull and its upgrades | The mass of everything aboard: buildings, stores, people, water in a flooded compartment (SB42) | She dives slower; past her limit she cannot dive at all, and her dive order says by how much she is over |
| **SH20** | **Trim** | Her trim tanks' reach, fore and aft | Each mass times its distance from her middle along her length: a heavy workshop in the bow tips her | She dives slower and less quietly; past her trim limit she cannot dive level, and the window shows which end is heavy and by how much |
| **SH29** | **List** [O, card `sh-trim`] | Her trim tanks' reach side to side, between her two hulls [A] | Each mass times its distance from her centre line: a galley and a store room both in the port hull heel her to port | As trim: slower and louder, then no level dive, and the window shows which side is heavy and by how much |
| **SH21** | **Power** | Watts from the plant room (SB22), and her batteries' charge (SB23) | Every running machine on her decks, by its own power comp | Shedding by the machine model, comforts first, as the shared rule on stored charge says; slower when her motors get less |
| **SH22** | **Cooling** | What her sea-water exchangers can take away, by her hull and upgrades; less in warm seas [A] | The heat of her plant (twice what it makes, at a third efficient [A]) and of every machine, from their power drawn | Her plant is held back to what can be cooled, and says so (built, Framework 0.837.0, SP33) |
| **SH23** | **Air** | Air made and cleaned, in people: the electrolyser, scrubbers, burners (SB28); candles and canisters for a bad day (SB29) | Each person and animal aboard who breathes; a fire (SB24) | Below, her stale air rises; the window says how many people her air serves and how many are aboard |
| **SH24** | **Quiet** | Her hull's own quiet, by her upgrades (rafted machinery, tiles) | Each running machine's noise (SB16); her speed; a pump or a loose fitting | She is found sooner (SB40): never a refusal (machines and rafting built, Framework 0.899.0, [as built](#as-built-her-quiet-24-dec-2026); tiles and loose fittings are not) |

**Weight, trim and list are one budget with three figures** [O, card `sh-trim`: "Weight, trim and list"; against the agent's lean of
weight and trim]. Weight decides whether she can dive; trim and list decide how the player lays her out. The real boats pump water fore
and aft to keep level [S: trim tanks are standard in submarines]; with two hulls side by side, port against starboard is real for her
too, and it makes the player balance her two hulls as well as her two ends. **Her window shows the three together as one balance
picture** [A], a cross with her centre and where the weight sits, so the extra figure costs the player one look, not three bars.

**Over a budget she still sails [O, card `sh-over-budget`, as the agent leaned].** Nothing the player builds is refused for a budget, only for being a fixed
piece's cell or a thing a gravship will not carry. What she can then do is less, with the figure and the reason. This keeps "the
player's own whims" [O] and lets a player knowingly build a loud, comfortable boat for a quiet coast.

**The figures are authored** [A] and are set in their own parts' records: the air's by Part D, power and cooling by Part C, quiet
with Part F's finding. Each figure from a real relationship is labelled with its source; none is given here.

### As built: her quiet (24 Dec 2026)

Piece `sub-s7.3` (Framework 0.899.0, D'thorga Submarines 0.27.0). Until now her census added up her machines' noise and nothing but her window read it. **Now it
goes into her source level, so whoever listens for her hears her machines as well as her way through the water.** Every choice here is the agent's [A]
except the node itself, which the owner's answer to `sh-her-tree` asked for [O].

| | |
| --- | --- |
| **What it lets the player do** | Choose when to be loud: charge where nobody listens, then shut her generators down and creep; buy rafted machinery to charge closer to trouble |
| **What it stops them doing** | Hiding a running generator by going slowly, by lying on the bottom, or by closing the room it stands in |
| **How it changes the way they play** | Fuel generators run only while she can breathe, so **charging is the loudest thing she does**, and where she comes up matters as much as how fast she goes |
| **Who else notices** | Every listener within reach, by the finding service's sums; her own listening array, deafened by her own noise; her caravan line and her window, which both say it; other factions' boats, whose yards' grade is now heard |

**What is counted** (`HullRooms.Machine`, `HullReserves.RunningShut`):

- **A generator that burns fuel, while it gives power.** By its own figure where its Def has one, else worked out from what it makes: 100 dB at a metre for
  5,000 W, and ten decibels for each ten times the power (`LoudnessRule.GeneratorLevel`, from the generator hall's own figure) [A]. **Only our own halls had
  figures, so without this rule nearly every real boat would have counted as silent.** The game's and other mods' generators need nothing done to them.
- **Any other machine with a noise figure of its own, while it runs** (`CompPhobosLoud.RunningNow`), such as a printing press.
- **A closed room's fuel generators**, for the hours she can breathe: its plant is summed as having run for those hours when it opens (SP37), so it is heard for them too.
- **Not counted**: benches, stoves and other electric machines with no figure. It takes about 110 dB in the water to be heard on her own world tile, and they
  would never come near it.

**The sum** (`FindingRule.InWater`, `FindingRule.SourceLevel`, both game-free and tested): the machines' decibels are added as powers; her hull keeps in 40 dB [A], her
yard's grade and her upgrades more; **61.5 dB** is added to turn a figure in air into one in water [S: DOSITS, below]; and the result joins her way through the water as power.

| Running aboard | In the water | Heard by a typical array within (60 dB sea, 200 m deep) |
| --- | --- | --- |
| Nothing, creeping | 70 dB | Under 1 km |
| One generator of 1,000 W | 114.5 dB | About 4.5 km |
| Generators at 100 dB together | 121.5 dB | About 22 km |
| The same, with rafted machinery | 111.5 dB | About 2.2 km |
| Nothing, at her best speed | 130 dB | About 160 km |

- **Rafted machinery** is her third upgrade and her sister's: +10 dB, 400 steel, 6 industrial components, 6,000 work [A].
- **Rigging for quiet now reaches her rooms.** Its button promised that the loud machines aboard stop, but no host had told her rooms so (SF7, SP17). Machines with a
  `quietRank` in her open rooms stop with the order, and in a room that opens later. **Only our desktop computer and server rack have one** [C], and neither has a noise figure. Her generators and presses
  stop too since Framework 0.906.0 ([below](#as-built-rig-for-quiet-stops-her-plant-27-dec-2026)).
- **Told to the player**: her window sets her machines against her own way through the water (in Plain mode, in words), and her caravan line says when most of what is
  heard is her machines.
- **Risk and settings**: none. It makes her easier to hear, never worse than her own noise at speed, and loses nothing. No setting is new.
- **Other factions' boats**: the same sums, whoever owns her. They lie at their berths until OB10, so no sum runs for them yet.
- **Cost** [I, not measured]: no new look. The hourly census and the hourly finding look add a few logarithms.
- **What another game would need**: `FindingRule` and `LoudnessRule` hold no game type; a host gives each vessel's level and each machine's decibels.

### As built: rig for quiet stops her plant (27 Dec 2026)

Slice `sub-s14` (Framework 0.906.0; SF7, SH24). **The owner's answer to card `sub-quiet-plant`: "Yes, unless her charge is low" [O].** The figures and the rest are the
agent's [A].

| | |
| --- | --- |
| **What it lets the player do** | Go quiet in one press, and come back to work in one more, with every switch where they had it |
| **What it stops them doing** | Charging in silence: her batteries carry her for as long as she hides |
| **How it changes the way they play** | A big, full battery bank now buys hours of hiding, so they charge first and hide after |
| **Who else notices** | Every listener, by the sums she is found by; her reserve, which counts only what still runs; her crew, by messages, her window and the machine's own line |

- **What stops: what listeners hear** (`HullRooms.LoudGenerator`, `CompPhobosLoud`). Every generator that burns fuel or has a noise figure, the game's and other mods' too, the
  rotary press, and the wood chipper, which is loud by the same figure. Generators that burn nothing and have no figure run on. Computers stop by their `quietRank`, as before.
- **How** (`HullPlant`): by the game's own power switch. That keeps where the switch is apart from where the crew wants it, and she moves only the first [C: `CompFlickable`]. So
  nobody is sent to flick it back, and only what is still wanted on comes back on. **Her stop for want of air (SP35) now goes the same way.** Until now it switched a generator back on
  even if the player had switched it off meanwhile.
- **No switch, no stop.** Of 22 loud or fuel-burning generators in the owner's mod list, three have none (`USH_SolarFlareBank`, `VPE_NuclearGenerator`, `RefuseFusionReactor`) [C, 27 Dec 2026].
  They run on, and her window counts them.
- **The crew's own switch.** What was off when the order came, or is switched on by hand during it, is left alone until the order is lifted. A hall that builders hold off for a
  repair is left to them.
- **Low charge** (`QuietPlantRule`, game-free, tested). Low is **under a quarter of a full charge, or under three hours' use**, whichever comes first [A]. The generators then run on, and stop again
  only past **half a charge and six hours** [A], by `CutOutRule`, so they never flicker at the edge.
  - It is judged for each power net, and for all her batteries together, since her motors draw on every one.
  - **A net with no battery counts as low**: its generator is all that keeps the air plant going.
  - She looks every 250 ticks while rigged, against the three hours kept in hand.
- **Closed rooms.** Their generators rest while she is rigged, unheard and not summed when the room opens, as they rest without air (SP37). With her charge low they count as running.
- **Her motors at a creep.** Rigged for quiet, her motors were reckoned to draw what her old speed order asked for, though she only crept. They draw a creep's worth now.
- **Risk: low**, so no setting. Nothing is lost, charge is watched, and every stop and start is said.
- **Other factions' boats**: only the player's machines are switched. Theirs lie at their berths until OB10, and `QuietPlantRule` is ready for them.
- **Cost** [I, not measured]: a pass over her open rooms' buildings at each hourly census, and every 250 ticks only while she is rigged.
- **What another game would need**: a way to read stored charge and draw, and to switch a machine; the rule holds no game type.

### Where the player sees them

| Where | What [A] |
| --- | --- |
| **Placing a building on her floor** | Beside the game's own placement text, the budgets it moves and by how much, in plain words: "Weight +1.2 t (she can still dive)", "Air: serves 1 fewer" |
| **Her window (SB8)** | Five bars with their figures; each opens the list of what fills and draws on it |
| **Her dive order** | Greyed with the reason when weight or trim forbid a dive, naming the budget and the amount |
| **Closed** | The same five, from the census taken at closing |

## Her rooms (SB17, SB19, SB20)

| Row | What [A unless marked] |
| --- | --- |
| **SH25 A list of rooms from her first save** | The main deck and the plant room [O, by card], and room for more "in the future as need be" [O]. Her host holds a list, never a fixed two |
| **SH26 Siblings** | Every room hangs from the real map she lies on, never from another room, since the game looks only one level up for threat points, transport ships and wealth [C, the hub's read of `PocketMapParent.sourceMap`] |
| **SH27 One room at a time besides the deck** | The plant room opens while the deck is open or closed; never two side rooms at once. She does not close while someone is in a room: she waits and says why |
| **SH28 The three bridges** | A watch bill, a trunk and a bus (SB20). Designed in the hub; the bridges are the hardest code in this part, and come with rooms that close's own steps |

## Her berth and anchoring (SB10, SB11)

- **She moors at the harbour's posts** ([mooring, as built](../boats-and-submarines/working-boats.md#mooring-as-built-wb16-and-wb46)): a boat is moored when she
  stops on a berth as long and as wide as she is [C: `MooringRule`]. **No post of ours is 45 cells long.** **The owner chose posts joined into one long berth, in D'thorga Vehicles** [O, card
  `sh-berth`, as the agent leaned]: posts placed in a line along one jetty make one berth, so any long hull moors, hers, the large
  workboat's or another mod's ship. Built with her berth's slice, in D'thorga Vehicles, which never needs her.
- **The basin** shown by a post's placement (the blue square and the white way out, `WaterwayRule`) already takes any hull's size [C],
  so a 47-cell basin and a 9-wide way out are drawn for her with no new code.
- **Shore power, water and fuel** reach her at a steel post as they reach any moored boat (`VehiclePipes.Ground`) [C].
- **Anchoring off** [O] is a place on the world map, as WB39's ship is: a ship's boat or a helicopter is the way ashore.

### As built: her berth and anchoring (20 Dec 2026)

**Built in Framework 0.828.0** (piece sub-s8.4, which finishes slice sub-s8), in the vehicles part of D'thorga Framework, where the mooring
post's code lives; D'thorga Vehicles' posts and D'thorga Submarines need nothing new. The figures are [A] unless marked.

| Question | As built |
| --- | --- |
| **When do posts join?** (SB10) | Posts facing the same way from the same row along a jetty, whose berths touch or overlap, make one berth (`MooringRule.Join`, with tests): as long as the stretch they cover together, and **as wide as the narrowest of them**, since a hull lies along all of it. A post alone is a berth of its own, as before. Worked out again only when a post is built, taken down or upgraded (`MooringLines`), never saved |
| **What holds her?** | Two steel bollards (25 by 9 each) with their berths end to end, 25 cells apart: one berth of 50 by 9, which holds her 45 by 9. A cast-iron bollard (11 by 4) joined in narrows the whole berth to 4 wide, and the post's pane says so |
| **Which post is she moored to?** | The line's lead for her: the post that brings services first, then the quickest to load at, then the nearest her middle. Her services (power, water, fuel) are laid across the whole joined berth to that post (`VehiclePipes.Ground`) |
| **What does the post show?** | Its own berth as before, and when joined, "Joined with N more along this jetty" with the joined length and beam; selected, the whole joined berth is drawn, green or red cell by cell, with the basin and the way out its whole length needs (`Waterways.LookLine`) |
| **Callers** (WB48) | A coastal friend's boat looks for a free joined berth as for a post's, and sails for its middle |
| **Lying at anchor** (SB11) | A **Lie at anchor** button on a convoy of only boats, stopped on sea with land beside it (`Anchorage`). The crew stays aboard; the convoy's line says where she lies and that the way ashore is a boat sent in on its own (Vehicle Framework's own split) or a helicopter. **Weigh anchor** takes it up; setting off takes it up too, at the convoy's next rare look. Saved on the convoy's own comp: whether, where, and the town whose bay it is |
| **Who notices?** | The town whose bay it is (any side's town on a coast within 1.5 tiles [A]): a message names it when she lets go and when she leaves. Nothing else changes with the town yet: WB39's "some are glad, some ask how long" waits for its own slice |
| **Lets · Stops · Changes · Noticed by** | **Lets** her moor at home and lie off any coast. **Stops** nothing: posts still work alone. **Changes** a harbour from one post a boat into a jetty of posts. **Noticed by** the post's pane, the grid that feeds her, and the town whose bay it is |
| **Risk** | None: neither takes anything away, so no setting (designs.md) |
| **Other sides' boats** | Any side's boat moors on a joined berth that holds her, as on a post. Other sides never form convoys of boats on the world map, so none lies at anchor |
| **Cost** | Lines are worked out once per change of posts; asking is a look-up. Anchoring adds one field check to the convoy's rare look |
| **For a next game** | `MooringRule.Join` is game-free; a next game supplies its own posts' spans |
| **Buttons** | Drawn by script (`scripts/art/draw_anchor_icons.py`, agent's choice): an anchor going down below the sea, and one coming up with an arrow |

## Other factions' boats, by the vehicle rule

| Mechanic | In a raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| Her hull on a map | A hostile boat of hers lies offshore; she is a vehicle like any boat, hit by part | Moored at their berth if they have one, else offshore | Ours, with the parts as found |
| Plan, fixed pieces | A plan Def and a ledger; no map | The same, until boarded (SB59) | Her ledger becomes ours, fixed pieces and all |
| Five budgets | Sums from the ledger made from her plan, at one look an hour (SB7) | The same | Read from what her crew built |
| Cost with several about | One hull each on a map, at the cost the recording finds; sums only off maps | The same | A second boat of ours |

**A sister boat's look** [O, card `sh-hull-variant`, 19 Dec 2026]: another hull of her class, such as another faction's, wears the second
try of her outside picture (`hull-outside-2`, on `art-masters`), so the two read as sisters, not the same boat. As the agent read it, for the owner
to revise: the sister is a vehicle Def of its own beside hers, exported from that master as hers was (`scripts/art/ship_submarine_hull.py 2`).
**Built in D'thorga Submarines 0.9.0** ([as built](#as-built-her-sister-20-dec-2026)): every row above holds for her, since she inherits
her figures and keeps her plan; industrial factions with a coast sail her ([Part J](../boats-and-submarines/strategic-submarine-other-boats.md)).

## Cost to run

**Nothing here is measured.**

| Work | How often [A] |
| --- | --- |
| Her hull on a map, still | As any vehicle at rest; one more region set for her width, shared with the large workboat |
| Her hull moving | Each cell sailed; **the recording measures it** |
| The budgets | At each census (a rare tick's count while open, once at closing); never each tick |
| The placement readout | Only while the player is placing something on her floor |
| The measuring hull | Only while one is spawned, in a development game |

## Saves and removal

- **The measuring hull** is a vehicle like any other: removing the mod takes it, and Vehicle Framework sets its people ashore [I].
- **Her plan's Def name and her fixed pieces' Def names are saved keys** once a save holds her; never renamed after release (the
  stability promise).
- **Removing the mod with her built** is the hub's rule: the uninstall sweep sets everyone ashore and unloads her first, and the
  Framework empties a ledger whose host has gone to the nearest map of the player's.

## Pictures

**Her outside and her structure are drawn on the paid route, two tries each, and the owner picked on the Picks page on 19 Dec 2026**
(assets/AGENTS.md). The request is `assets/phobos-submarines/requests/hull-paid.json`. **As shipped (D'thorga Submarines 0.7.1):**

- **Her outside, try 1**: the measuring hull's picture, turned bow up (`scripts/art/ship_submarine_hull.py`), first in its own colours
  with no paint [A]: its near-black casing is never paint, and Vehicle Framework offers a second look only as a skin on a body with paint
  masks. **Since D'thorga Submarines 0.10.0 it carries a paint mask for her waterline band alone** (card `sh-her-paint`; [as
  built](#as-built-her-own-vehicle-19-dec-2026)), and her casing is still never paint.
  **Try 2 is a sister boat's look** (the owner, by card `sh-hull-variant`, 19 Dec 2026: against the lean of a skin): another hull of her
  class, such as another faction's ([below](#other-factions-boats-by-the-vehicle-rule)). **Shipped as her sister's** (D'thorga Submarines
  0.9.0): `ship_submarine_hull.py 2` turns it bow up and exports it as `Phobos/Submarines/Sister/Sister_*` in its own colours, after the
  background AI's look of 19 Dec 2026 (its mask on K:, filed under the master's SHA-256). Its master stays on `art-masters`.
- **Her structure, both tries** (`scripts/art/hull_structure.py`, which cuts each sheet and builds the pieces): try 1 is her main deck's
  wall and bulkhead (linked atlases, the curved pieces bent onto the straight beam), watertight door, hatch and deck plating; try 2 is her
  plant room's own wall, hatch and deck plating, as three new pieces only her plant room's plan lays (the owner kept it as built, by card
  `sh-structure-variant`, 19 Dec 2026). The
  deck plating is tiled at about 64 pixels a cell [I: terrain has no UVs in code, so the scale is read from the shader's world tiling].
  **Pieces already laid keep their old pieces**; a plan laid again lays the new ones.
- **Her two other floors** (`hull-floors`, D'thorga Submarines 0.7.2): the owner chose one from each try (19 Dec 2026, in session: "Use Try
  2's Wooden Deck and Try 1's Rubber Mat"). `scripts/art/hull_floors.py` cut each, trimmed the faint edge line the generator drew round each
  tile, blended it across its own edges so it laid without a seam, and laid it as her deck plating was. Both masters are on `art-masters`.
  **Since D'thorga Submarines 0.28.0 all her floors are drawn as patterns** ([drawn patterns](drawn-patterns.md)), four more layouts among them.

| Picture | Request | Its size [A] | Card first |
| --- | --- | --- | --- |
| **Her bare hull, from above** | `hull-outside` | 3,840 by 1,280, lying across: the whole hull at about 83 pixels a cell [O, card `sh-outside-drawing`] | None; the agent advises the recording first |
| **Her structure inside**, one sheet: her wall straight and curved, a bulkhead, a watertight door shut, her deck plating, a hatch | `hull-structure` | 1,536 by 1,024, six pieces cut apart by script | None |
| **Her two other floors**, one sheet: a rubber mat and a wood deck, each a tile that joins its neighbours | `hull-floors` | 1,536 by 1,024, two pieces | None (`sh-free-floor` answered) |

**The cost, from the dry run of 16 Dec 2026: at most about US$4.54 for the six tries** (the outside's two up to US$1.345 each at
medium quality, the structure's two and the floors' two up to US$0.463 each at high, as the generator hall's pieces were made); a run
keeps a `--max-usd` cap of US$5. **The agent advises recording before the outside's run**, so a shorter hull wastes no picture; the structure's pieces are one cell each and do not
depend on her length.

## The cards

**All six answered by the owner on the Decisions page, 16 Dec 2026.** Every option offered is kept here.

| Card | Options offered | The agent's lean [A] | The owner chose [O] |
| --- | --- | --- | --- |
| `sh-outside-drawing` | One whole hull at 3,840 by 1,280 with detailed parts as overlays; three sections joined by script; one whole hull enlarged by a local upscaler | The whole hull with overlays | **The whole hull with overlays** |
| `sh-hull-size` | 9 by 37, keeping her width; 7 by 35; keep 9 by 45 and say on her page that she costs most while moving | 9 by 37 | **"We'll decide when and if it happens."** |
| `sh-berth` | Posts joined into one long berth in D'thorga Vehicles; a submarine pier of her own; anchoring off only until the dry dock | Posts joined | **Posts joined into one long berth, in D'thorga Vehicles** |
| `sh-over-budget` | She still sails and does less, with the figure and the reason; the building refused; a warning only | She still sails | **She still sails and does less, with the figure and the reason** |
| `sh-trim` | Weight alone; weight and trim; weight, trim and list | Weight and trim | **Weight, trim and list**: against the lean |
| `sh-free-floor` | Her deck plating stays, rugs and furniture on it; any floor over her plating; only floors of ours made for her | Plating stays | **Only floors of ours made for her**: against the lean |
| `sh-side-room-place` (18 Dec 2026) | At the hatch that leads to it; each side room gives its own place along her in the Def | At the hatch | **At the hatch that leads to it** |
| `sh-hull-variant` (19 Dec 2026) | A skin on her own vehicle, once it has paint masks; a sister boat's look; kept aside as a reference | A skin | **A sister boat's look**: against the lean |
| `sh-structure-variant` (19 Dec 2026) | Her plant room's look, as built; some compartments of her main deck too; one look everywhere | Plant room, as built | **Plant room, as built** |
| `sh-her-paint` (20 Dec 2026) | Paint the band only; paint the band and the casing; no paint | The band only | **Paint the band only** |
| `sh-her-figures` (20 Dec 2026) | Keep them until her plant; scale from a Typhoon now; after the recording | Keep them | **Keep them until her plant** |
| `sh-her-tree` (20 Dec 2026) | Add nodes with each system; design the whole tree now; add the cooling and quiet nodes now | With each system | **Add nodes with each system** |
| `sh-sister-name` (20 Dec 2026) | Strategic submarine (sister); strategic submarine; a class name for both | As shipped, (sister) | **A class name for both**: against the lean; the name is card `sh-class-name` |
| `sh-sister-sails` (20 Dec 2026) | Industrial factions with a coast; hostile factions only; the player too | Industrial with a coast | **Industrial factions with a coast** |
| `sh-sister-differs` (20 Dec 2026) | Her look only; a few figures of her own; by the faction that sails her | Her look only | **By the faction that sails her**: against the lean |
| `sh-class-name` (20 Dec 2026) | Audeamus class; Ryuketsu class; named after the colony's first boat; keep "strategic submarine" | Audeamus class | **After the colony's first boat**: against the lean. **Answered and done** in D'thorga Submarines 0.12.0 |
| `sh-class-rename` (20 Dec 2026) | The class follows her renames, as built; fixed at her first name | Follows | **The class follows her renames**: as leaned. **Answered and done** in D'thorga Submarines 0.12.1 |
| `sh-class-lost` (20 Dec 2026) | The class keeps her name, as built; the next boat names it; plain again | Keeps her name | **The class keeps her name**: as leaned. **Answered and done** in D'thorga Submarines 0.12.1 |
| `sh-class-sister` (20 Dec 2026) | Only a boat the colony builds, as built; whichever is first, built or taken | The colony's own | **Only a boat the colony builds**: as leaned. **Answered and done** in D'thorga Submarines 0.12.1, which also keeps out a hull of hers from another faction's yards |

## Who chose what

- **The owner (15 and 16 Dec 2026):** a scaled hull at a berth, larger inside; a fixed hull with free decks; our own design,
  Typhoon-inspired, two hulls side by side, tubes ahead of the sail; her own mod, named D'thorga Submarines, needing Harmony, D'thorga
  Framework, Vehicle Framework, D'thorga Vehicles and D'thorga Signals and Society; a list of rooms; open at any time; her opening for
  building toward feature-complete. **By card on 16 Dec 2026:** her outside as one whole hull with overlays; her size decided only if
  the recording calls for it; posts joined into one berth in D'thorga Vehicles; over a budget she still sails and does less; weight,
  trim and list; only floors of ours on her deck. **By card on 19 Dec 2026:** her outside's second try as a sister boat's look; her
  structure's second try as her plant room's. **By card on 20 Dec 2026:** one class name for both boats; her sister sailed by industrial factions with a coast, her figures following the faction that built her; her class named after the colony's first boat, following her renames, keeping her name once she is lost, and named only by a boat the colony builds; paint on her band only; her vehicle's figures kept until her
  plant; her tree grown a node with each system.
- **The agent's, for the owner to revise:** every figure (9 by 45, 10 by 46, 21 by 62, eight tubes, 8 and 5 wide, four cross passages);
  the measuring hull (its stretched borrowed picture until 19 Dec 2026); the plan as a Framework Def; the list of fixed pieces; her floor as structure;
  the budget rows' figures and wording; the placement readout; her balance shown as one picture; the rubber mat and wood deck as her
  two other floors; the class's plain name before a boat is named, and that taking her name away leaves the class's as it was.

## Limits and unknowns

- **No cost is measured**; the measuring hull exists for that.
- **Vehicle Framework and a hull 45 cells long**: its author's caution that hulls past 6 or 7 cells are not officially supported
  ([quoted here](../boats-and-submarines/working-boats.md#how-large-she-can-be)). The measuring hull is the first try of one.
- **A texture of 1,280 by 5,888 pixels**: within what Unity accepts [I], but about 30 MB a facing before compression; DDS encoding
  (the deploy's) brings it to about a quarter [I].
- **Where she fits on maps smaller than the owner's** is scaled, not measured.
- **The Typhoon figures** are from the sources the hub lists; her inside layout (two hulls, tubes between, control between) is from
  the same, at overview depth, and **no deck plan of the real boat was opened**.

## Sources

- The Typhoon's size, two hulls, tubes ahead of the sail, sail aft and ice strengthening: as cited in
  [the hub's sources](../boats-and-submarines/strategic-submarine.md#sources).
- OpenAI's image API sizes (3 to 1 at most, 3,840 pixels at most): the API reference, as cited in `scripts/art/openai_images.py`.
- Vehicle Framework's behaviour with large hulls: the workboat's code read, [working boats](../boats-and-submarines/working-boats.md#what-vehicle-framework-does-with-a-hull-this-size-code),
  and its author's comment of 1 Aug 2026 quoted there.
- A sound's figure in water against air, 61.5 dB (26 for the reference pressures, 35.5 for water's density and speed of sound):
  [DOSITS, How does sound in air differ from sound in water?](https://dosits.org/science/sounds-in-the-sea/how-does-sound-in-air-differ-from-sound-in-water/)
  (University of Rhode Island and Marine Acoustics), read on 24 Dec 2026 **through a summary of the page, its wording not checked word for word**. That her hull passes every
  pitch alike, and every decibel of machine and hull, are our own simplifications.
- RimWorld's `BuildingProperties.IsDeconstructible`: read in the game's 1.7 code with `scripts/query-code.py` on 16 Dec 2026.

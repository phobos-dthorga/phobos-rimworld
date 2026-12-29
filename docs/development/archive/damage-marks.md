# Damage marks: one model for buildings and vehicles

**Status (17 Dec 2026):** built in D'thorga Framework 0.749.0 and D'thorga Chemistry 0.16.0: the shared mark and its rule, the building drawer, the
vehicles' two drawers made one, and the tank farm's four round stores marked. Batch 1 of "Next", our vehicles with no damage looks, is built in
D'thorga Vehicles 0.163.0 and D'thorga Farming 0.19.0, but for the submarine hulls. Batch 3, the HF wire antennas, is built in D'thorga Framework
0.752.0 and D'thorga Signals and Society 0.507.0. Batch 2, the round and odd-shaped buildings, is built in D'thorga Signals and Society 0.510.0
and D'thorga Farming 0.20.0. Batch 4, the machine parts, is not built: it waits until parts carry roles. The C-27J's and the Osprey's looks are
each cut to their own marks since D'thorga Vehicles 0.192.1, and what their fittings and upgrades add since 0.192.2 ("Each look cut to its own
marks" below).

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- Hull art that waits on card `sh-outside-drawing`: her outside is drawn and in the game, so her damage marks can be made.

The owner asked on 17 Dec 2026 whether the new chemical silos had damage marks, and what else would gain from them, and then "Maybe it's worthwhile
unifying this code too", and "Go ahead, build the shared damage-marks model". It follows their card of 11 Dec 2026 on the machine model
([machine-systems.md](../machines-and-chemistry/machine-systems.md)): one shared model for vehicles and buildings, "while each keep to the most minimal, unique parts".

## What there was

| Where | What drew damage | What it watched |
| --- | --- | --- |
| Every building | The game's own scratches and corner marks (`SectionLayer_BuildingsDamage`), unless `drawDamagedOverlay` is off | Hit points |
| Eight vehicles (bulk tanker, C-27J, drill rig, generator set, Osprey, Seabed Crawler, survey truck, tipper) | `CompPhobosDamageLooks`, through Vehicle Framework's overlays | One part's health each |
| The bulk tanker's tanks | `CompPhobosTank`'s own copy of the same loop, with a tank kind of its own | One part's health, and which tank is fitted |
| Our buildings | Nothing of our own | |

The tank farm's fuel tank, cold sphere, heated asphalt tank and bulk silo stand on square concrete pads, so the game's marks fall on the pad and look
right there; what they lacked was any mark on the tank itself, above all once it is holed and leaking.

## The model

- **One mark, shared** (`Phobos.Framework.Machines.DamageMark`): `part`, what it watches, and `belowHealth`, the share it shows below.
  **`DamageMarkRule.Shown`** says when it shows and **`DamageMarkSet`** which marks show now, so a drawer changes only what changed. Both are
  game-free, in `Rules/`, with tests. Nothing is saved: after a load the first look shows what the health calls for.
- **Each side keeps only how it draws.**
  - **Vehicles:** `DamageLook` (a mark plus a Vehicle Framework overlay) and one drawer, `DamageLookDrawer`, used by `CompPhobosDamageLooks` and
    the bulk tanker's `CompPhobosTank`. The tanker's `TankDamageOverlay` is now a damage look with one field of its own, `scope`, the kind of tank it
    is for. Their XML is unchanged.
  - **Buildings:** `BuildingDamageMark` (a mark plus a `graphicData`) on `CompProperties_PhobosDamageMarks`. A mark is printed into the map's mesh
    while it shows, a little above the building's picture and under a gauge's lit bar, so it costs nothing a frame. The mesh is made again only when
    a mark appears or goes.
- **What a building's mark watches**: its own hit points, with no `part`; or, with `part` naming a role, the machine's parts in that role
  (`IMachineHost.PartHealthShare`, the question both hosts already answer).
- **When a building is looked at**: the game says when a building's hit points change, on damage and on repair alike (its map's
  `BuildingHitPointsChanged`), so a building watching only its hit points is never looked at otherwise: nothing ticks. One watching its machine's parts,
  whose wear changes without that event, joins the steady looks, every 250 ticks. Agent choice, for performance first.
- Our marks lie over the game's own scratches, never instead of them.

## The tank farm's marks

Each of the four round stores shows its shell holed, torn and sooted **below half its hit points: the same share at which it starts to leak, vent or
spill** (its breach's `below`), so the picture says why it leaks. Agent choice, for the owner to revise.

The pictures are made free from the bulk tanker's damage masters (our art of 8 Nov 2026), as the vehicles' were: `assets/phobos-chemistry/export_damage.py`
lays the marks at the tanker's size in cells, a different crop for each tank, clipped inside the round shell so none falls on the pad. The shells'
circles were measured by eye: agent placements, for the owner to revise. Run it again after a tank's picture changes.

## The vehicles with none (batch 1)

Built on 17 Dec 2026, on the owner's word, in D'thorga Vehicles 0.163.0 and D'thorga Farming 0.19.0: no code, only a `CompProperties_PhobosDamageLooks`
in each vehicle's Def and its pictures. Each look watches one part the vehicle already has, and shows below 60% of its health; cracks over the glass
show below 70%, as on the tipper. Marks lie on layer 2 and glass on layer 3, over the vehicle's own overlays, as the tipper's do.

| Vehicle | Its looks (the part each watches) |
| --- | --- |
| Thane T60 and T60F | bonnet and front axle (Chassis), cab with its fenders (Cab) |
| Thane T130 and T130RC | the same, and the glass (PhobosGlass) |
| Thane T400 and T400B, front half | the same, and the glass |
| Thane T400 and T400B, rear half | Chassis |
| Combine | Cab, GrainTank, the engine deck (Chassis), and the glass |
| Chaser bin | Hopper, Chassis |
| Sillion plough, both Tillman cultivators | Frame |
| Coulter seed drill | Hopper, Frame |
| Fuel, water and paste bowsers, shower trailer | the tank (TankShell), Chassis: one set, as they share one picture |
| Billy field kitchen | the kitchen (KitchenBody), Chassis |
| Flatbed trailer | Deck, Chassis |

**Agent choices, for the owner to revise:**

- **Where each mark sits**: a box on each vehicle's master, set from a grid of it, with a different crop of the tanker's masters for each place, all in
  `assets/phobos-vehicles/export_damage.py`'s table. Every picture was looked at laid on its vehicle, in all three facings, with the marks shown alone
  in red to see that none falls outside the body.
- **A chassis look covers the whole frame**, so on the trailers and the chaser bin it overlaps the tank, hopper or deck above it: a battered trailer
  reads as battered all over.
- **The T60s have no glass look**: seen from above their roof covers the cab, and the glass tool finds no glass to crack. A tractor's glass is found
  behind its bonnet, between 0.3 and 0.97 of its length (`lay_cracked_glass.py`'s new FROM and TO; a truck's stays at the front).
- **The plough's two sides are drawn one at a time**, so its marks are clipped to both outlines at once and keep to what the sides share: the beam,
  the headstock and the mouldboards' roots. They are light for that.
- **The T400's halves** were cut from one whole picture, so their marks are fitted on the whole tractor's master and each half keeps what falls on it,
  through a transform the script works out from the whole export and the cut, and checks against the shipped half.

**Left out**: the Seabed Crawler (out of view; it has its hull look already) and the submarine hulls, whose art waits on the card sh-outside-drawing.

## Each look cut to its own marks

**Built on 29 Dec 2026 in D'thorga Vehicles 0.192.1 for the C-27J and the Osprey**, on the owner's request the same day. Every look used to be
drawn on the vehicle's whole canvas, nearly all of it empty. Each is now a picture of its own marks only, set in place by its own `drawSize` and
`drawOffsetNorth`, `East`, `South` and `West`. Not a pixel of a mark changed: laid back by the Def's figures, all 76 facings (19 looks, west
mirrored from east) were the same as the pictures shipped before.

| The damage looks | Before | Now |
| --- | --- | --- |
| C-27J, 36 `.dds` files | 605.3 MiB | 32.2 MiB |
| Osprey, 21 `.dds` files | 174.5 MiB | 18.8 MiB |

These are the sizes of the encoded files, not a reading from the graphics card. **On the Waylith engine the C-27J's were probably worse, about
2.4 GiB**: her canvas is 3,240 px tall, so the engine unpacks her pictures to four times the memory (phobos-modkit's `docs/rimworld-textures.md`).
That is worked out from the engine's rule. The cut looks keep to sizes it leaves compressed.

**What their fittings and upgrades add followed in D'thorga Vehicles 0.192.2**, the same day and in the same way. All 24 facings, drawn by a
script of its own from the Defs' figures, were the same as the pictures shipped before, and none moves in a portrait:

| What is added | Files | Before | Now |
| --- | --- | --- | --- |
| C-27J: defensive aids pods, fire-fighting tank's pipe | 6 | 100.9 MiB, about 403 unpacked by Waylith | 0.8 MiB |
| Osprey: refuelling probe, radar nose, hoist, jammer | 12 | 99.7 MiB | 6.7 MiB |

- **How each is drawn, from the code**: an upgrade's `graphicOverlays` and our `CompPhobosNodeLooks` (the hoist) both go through Vehicle Framework's
  `GraphicOverlay.Create` and `AddOverlay`, as a damage look does. All are `Graphic_Vehicle` on `Cutout`: no paint mask, and nothing that turns by
  itself. The Upgrades tab's before-and-after pictures are square portraits, so the portrait rule below holds there too.
- **Nothing draws the probe yet**: it waits for refuelling in the air (slice f35-s11), but the game loads it all the same. Its layout says so
  (`waits_for`), and the check fails once a Def draws it, until that line goes. **The top 57 px of its nozzle are cut off by the old canvas**, as they
  were since 19 Nov 2026; its master has them. Bring them back when the probe is built.

**The code is [`scripts/art/vehicle_looks.py`](../../../scripts/art/vehicle_looks.py), for every aircraft**, the AC-130U's (`export_ac130u.py`) since 29 Dec 2026:

1. The exporter makes each look on the body's canvas, as before: `part_marks` for a part's marks, `cracked_glass` for its glass, its own code for
   what an upgrade adds.
2. `write_look` cuts it, writes the three facings, and gives its placement. The exporter keeps that under `damage_looks` or `overlays` in the
   `.layout.json`.
3. `python scripts/art/vehicle_looks.py xml LAYOUT` prints the lines for the Def, and `check` holds every Def and patch to its layout, as
   `tests/test_vehicle_looks.py` does in the gate.
4. **To make a shipped aircraft's looks again, use its exporter's `--looks`**, which leaves the body alone. A whole export of the Osprey would undo
   its repaint and the owner's picked icons.

**What Vehicle Framework does with such a look, from its code** (read 29 Dec 2026):

- `Vehicles.Graphic_Vehicle` takes each facing's own offset and turns it by the same angle as the picture, so a look stays in place on diagonals
  and in a bank. `Graphic_Single`, as the bulk tanker's gun ring has, does not turn the offset.
- **There is one `drawSize`, given for north** and turned a quarter for east and west. That is enough, as our east and south are the north turned.
- **West is the east mirrored**, so its offset is the east's mirrored: `(-z, -x)` for a north offset of `(x, z)`, not `(-z, x)`.
- **In a portrait the cut's shape matters**: a look is scaled by its width or its height, whichever is the smaller share of the vehicle's. So a
  long thin cut is widened until it is scaled as the whole canvas was. This is why the C-27J's nacelles have the largest cuts, and why the two
  aircraft take 51 MiB where the tightest cuts would take 23 (agent choice: the marks stay exactly where they were in every view).
- **For a vehicle wider than it is long, such as the C-27J, its code seems to draw every overlay in an east-facing portrait too small**, at 27/34
  of the body's scale for her. Read from the code only, not seen in the game; it was so before the cut and still is, for her other overlays too.
  **East is the facing every portrait has unless the Def says otherwise**, the Upgrades tab's pictures included. No shape of cut can put it right
  in both facings: north wants a cut as wide as the canvas's shape, east one as tall. So **give a vehicle wider than it is long `displayRotation`
  `North`** in its Def's `drawProperties`, as the C-27J has since D'thorga Vehicles 0.192.3 (the owner's card, 29 Dec 2026).
- **Such a vehicle also reaches past a square portrait's sides, and is cut off there.** `uiIconScale` in its Def, its canvas's height over its width,
  shows all of it. A turret's square picture is too small in both facings, and nothing here puts that right
  ([the C-27J's](vehicle-c27j.md#her-menu-pictures-face-north-built-29-dec-2026)). On the map both are right.

**Left on whole canvases**: the trucks' looks (3 to 11 MiB each, from the installed files), which `write_look` would cut too.

**The C-27J's body is packed on Waylith since D'thorga Vehicles 0.192.3**: 78.0 MiB, where it was unpacked to about 403 MiB. Its canvas got a clear
border, and not a pixel of her changed ([how](vehicle-c27j.md#a-canvas-waylith-keeps-packed-built-29-dec-2026)). **For a new aircraft, give the canvas
sides in steps of 256 px where you can**: they keep seven zoom levels or more, where a step of 64 px may keep only five.

## The HF wire antennas

**Built in D'thorga Framework 0.752.0 and D'thorga Signals and Society 0.507.0**, on the owner's pick of 17 Dec 2026 ("Off + our own marks"),
for every wire antenna on the dipoles' shared parent: the flat dipoles, the inverted Vs, the shortened dipoles, the long wire and the inverted L,
4 to 80 cells long and one wide.

**What the game's own marks do to them, from its code** (`SectionLayer_BuildingsDamage` and `BuildingsDamageSectionLayerUtility`): with no
`damageData`, a building gets scratches only, never corners (those need `damageData`). It has 3 scratches, plus one for every 1.85 cells of
area past four (12 on a 40 m dipole, 44 on the 160 m one), each half a cell square (half the shorter side), and the game spreads them out evenly
over the footprint. More of them show as hit points fall: half at half health, all at the last. A wire antenna's footprint is one row of cells
on the ground, where the mast feet and guy pegs stand; its wire is drawn about three cells above that, as the masts stand up in the picture. So
the scratches lay in a row of dark scuffs on the grass beneath the wire, like litter, never on the antenna.

**Why not a fitted `damageData` rect**: one rectangle a Def cannot follow the wire, whose height changes with the mast upgrade (4.5, 6 or 8
cells drawn), which slopes on the V and the long wire, and which turns on an east or west facing. The scratches would float beside a hair-thin
line. Nor can the shared building mark as it was, which lays one picture over the whole building.

**What was built**:

- `drawDamagedOverlay` off on the shared parent, so the game draws no scratches on them.
- **One shared mark on them, below half their hit points** (agent choice, as the tank farm's, for the owner to revise). D'thorga Framework's
  `CompPhobosDamageMarks` watches the hit points and has the mesh made again when the mark appears or goes, as for any building. The building
  prints the marks itself: it implements the Framework's new `IPrintsDamageMarks` and asks the comp `IsShown(0)` while it prints its parts. A mark
  needs no `graphicData` then.
- **The marks lie on the parts that stand**: each mast (its footing and lower pole, for each of the three mast kinds), the long wire's and the
  inverted L's tuner, and the feed box. Each is a picture the size of its part, printed with it, from the same layout (`DipoleLayout`), so
  the marks follow every mast, shape and facing. Nothing lies on the wire or on the ground.
- **The pictures** are made free from the bulk tanker's damage masters, as the tank farm's and the vehicles' were:
  `assets/phobos-radio/export_damage.py` clips the marks to each part's own outline, shrunk so the thin guy wires drop out. The shares and crop
  starts are agent placements, for the owner to revise. Run it again after a part's picture changes.

**No signal loss** (the owner's pick, the same day: "No loss, as now"). An antenna's hit points do nothing to its signal: nothing in the radio
reads them, and players see damage only in the hit points bar and in these marks. At 0 the antenna is destroyed and its link goes. That suits a
real wire, which mostly keeps working until it parts. The marks show only soot and tears, never a broken wire the signal does not feel.

**Cost** (the radio's rule that a design states its cost): nothing a frame or a tick. The marks are printed into the map's mesh with the antenna.
The only extra work is the comp's look when the game reports the antenna's hit points changed, and one mesh rebuild of its section each time
the antenna crosses half its hit points, either way.

## Round and odd-shaped buildings (batch 2)

**Built on 17 Dec 2026 in D'thorga Signals and Society 0.510.0 and D'thorga Farming 0.20.0**, from the owner's list: the radio's dishes and
radars, the launch silo and the missile launchers, the gas holder, the lime kiln, the grain silo and the field bin. A look through the Defs
found more of the radio's sky gear and air defence of the same kind, and those were judged too.

**What the game does, from its code** (`SectionLayer_BuildingsDamage` and `BuildingsDamageSectionLayerUtility`): with no `damageData`, a
building gets only scratches (corners and edges need their own pictures in `damageData`). It has 3, plus one for every 1.85 cells of area
past four, each a square up to a cell across (half the shorter side of its rectangle, at most 1), and they are spread evenly over a rectangle
that is the whole footprint unless `damageData`'s `rect` narrows it. The rect is in cells from the footprint's lower-left corner, and the
game turns it with the building (the `rect` itself for north, mirrored or swapped for the other facings). A `Graphic_Single` picture turns
too, so one rect follows the picture in all four facings. So the fault on a round picture is scratches on the bare ground in its
corners, never corner marks.

**How each was judged**: each picture laid on its footprint's cells, then, for those that needed it, `scripts/art/damage_rect.py`. That
script finds the largest rectangle inside the picture's solid outline (kept 0.12 cells inside its rim) and draws it on the building, with
the scratches the game would place for three buildings of different ID at their last hit point, all shown. Every result was looked at laid on
its building before it shipped. The rects are agent placements, measured from the pictures, for the owner to revise; run the script again
after a picture changes, and it says whether each Def still carries its figure.

| Building | What its picture is | What it got |
| --- | --- | --- |
| Gap filler, air search and long-range radars | A square concrete pad, filled | Nothing |
| Microwave dish, large microwave dish | A square pad | Nothing |
| Launch silo, strike and interceptor silos, the anti-satellite launcher | A square pad | Nothing |
| Short- and long-range air-defence launchers | A square pad with cut corners | Nothing |
| Short- and medium-range fire control | A solid box with corner feet | Nothing |
| Gas holder, lime kiln | A square pad; a brick slab filling its cells | Nothing (Chemistry unchanged) |
| Great dish (7 by 7) | A round tower | Rect (1.12,1.12,4.72,4.75) |
| Great bowl (25 by 25) | A round bowl: about 340 scratches, many of them on the corners' grass | Rect (3.9,3.65,17.18,17.77) |
| Satellite dish, bounce array | A round turntable on corner feet (one picture) | Rect (0.5,0.52,2,1.95) |
| Sky antenna, large sky antenna | A tall picture lifted off its cell: the cell's top half is the bare pole over grass | Rect on the base plate: (0.35,0.3,0.3,0.3) and (0.25,0.2,0.5,0.5) |
| Medium-range launcher | A trailer bed with legs and wheels standing out | Rect on the bed: (0.72,0.67,1.57,1.55) |
| Long-range fire control | Two cabins, with bare ground beside the small one | Rect on the big cabin: (0.5,1.7,3,1.77) |
| Field bin (3 by 3) | A round roof | Rect (0.57,0.58,1.85,1.88) |
| Grain silo (4 by 4) | A round roof set right, with its fan box on the left | Rect (1.23,1.05,2,2) |
| Tracking beam, heavy tracking beam | An open stand of struts on the grass, under a turning head | The game's scratches off, our own mark on |

**The tracking beams are the HF wire antennas' case on a small scale**: a rectangle cannot follow the struts, and the head turns as it tracks,
so it covers nothing for certain. So, as for the wire antennas, `drawDamagedOverlay` is off, and one shared mark shows below half their hit
points (agent choice, as the tank farm's and the antennas', for the owner to revise). It is a picture laid over the whole stand
(`CompProperties_PhobosDamageMarks` with a `graphicData`, as the tank farm's), made free from the bulk tanker's damage masters by
`assets/phobos-radio/export_damage.py`, clipped to the stand's outline shrunk by a few pixels, so the marks lie on its feet, hub, box and
thicker struts, never on the grass. It turns with the stand.

**Agent choices, for the owner to revise**: a rect, and none of our own marks, for every round building with a solid outline, since the game's
scratches then sit on it and cost nothing new; the small cabin of the long-range fire control and the corner feet of the satellite dish take
no scratches. **The radio's other upright antennas** keep the game's marks, as batch 3 found (their footprints sit under their pictures).

**Cost** (the radio's rule that a design states its cost): a rect costs nothing. It only moves where the game prints scratches it prints
already. The tracking beams' mark is the shared one: nothing a frame or a tick, one comp look when the game reports their hit points
changed, and one mesh rebuild of their section when they cross half, either way.

## Other factions

A mark is presentation only and works on any faction's building or vehicle: a raider's damaged truck and an enemy base's holed tank show the same marks.
A building with no marks costs one comp lookup when its hit points change.

## Next (not built)

1. **Vehicles with no damage looks yet**: built for all but the submarine hulls (above, "The vehicles with none"). The hulls' pictures can be made
   the same free way once their art is drawn: the strategic submarine's waits on the card sh-outside-drawing.
2. ~~**Round or odd-shaped buildings without a fitted rect**~~: built (Signals and Society 0.510.0, Farming 0.20.0), "Round and odd-shaped
   buildings" above. Ten got a rect, the two tracking beams our own mark, and the rest stand on square pads and need nothing. A new
   round building gets its rect from `scripts/art/damage_rect.py` (add it to the script's table).
3. ~~**The HF antennas**~~: built (Framework 0.752.0, Signals and Society 0.507.0), "The HF wire antennas" above. The upright antennas (the trap
   vertical, the Yagis and the masts of the radio's other bands) keep the game's marks, as their footprints sit under their pictures.
4. **Machine parts**: the chemistry works' machines could show a worn part's mark once their parts carry roles worth showing.

**Linked from [the F-35B](../aircraft/vehicle-f35b.md)** (23 Dec 2026, design only): her damage looks follow this record's one model, one per part and facing.

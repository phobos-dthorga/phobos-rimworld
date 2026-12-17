# Damage marks: one model for buildings and vehicles

**Status (17 Dec 2026):** built in D'thorga Framework 0.749.0 and D'thorga Chemistry 0.16.0: the shared mark and its rule, the building drawer, the
vehicles' two drawers made one, and the tank farm's four round stores marked. Batch 1 of "Next", our vehicles with no damage looks, is built in
D'thorga Vehicles 0.163.0 and D'thorga Farming 0.19.0, but for the submarine hulls. Batch 3, the HF wire antennas, is built in D'thorga Framework
0.752.0 and D'thorga Signals and Society 0.507.0. Batches 2 and 4 are not built.

The owner asked on 17 Dec 2026 whether the new chemical silos had damage marks, and what else would gain from them, and then "Maybe it's worthwhile
unifying this code too", and "Go ahead, build the shared damage-marks model". It follows their card of 11 Dec 2026 on the machine model
([machine-systems.md](machine-systems.md)): one shared model for vehicles and buildings, "while each keep to the most minimal, unique parts".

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

## Other factions

A mark is presentation only and works on any faction's building or vehicle: a raider's damaged truck and an enemy base's holed tank show the same marks.
A building with no marks costs one comp lookup when its hit points change.

## Next (not built)

1. **Vehicles with no damage looks yet**: built for all but the submarine hulls (above, "The vehicles with none"). The hulls' pictures can be made
   the same free way once their art is drawn: the strategic submarine's waits on the card sh-outside-drawing.
2. **Round or odd-shaped buildings without a fitted rect** (`damageData`), where the game's corner marks may not sit on the picture: the radio's dishes
   and radars, the launch silo and the missile launchers, the gas holder, the lime kiln, the grain silo and the field bin. Each wants a look at its
   picture first: a square pad, as the tanks have, needs nothing.
3. ~~**The HF antennas**~~: built (Framework 0.752.0, Signals and Society 0.507.0), "The HF wire antennas" above. The upright antennas (the trap
   vertical, the Yagis and the masts of the radio's other bands) keep the game's marks, as their footprints sit under their pictures.
4. **Machine parts**: the chemistry works' machines could show a worn part's mark once their parts carry roles worth showing.

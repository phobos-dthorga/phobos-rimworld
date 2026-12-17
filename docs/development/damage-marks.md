# Damage marks: one model for buildings and vehicles

**Status (17 Dec 2026):** built in D'thorga Framework 0.749.0 and D'thorga Chemistry 0.16.0: the shared mark and its rule, the building drawer, the
vehicles' two drawers made one, and the tank farm's four round stores marked. The batches under "Next" are not built.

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

## Other factions

A mark is presentation only and works on any faction's building or vehicle: a raider's damaged truck and an enemy base's holed tank show the same marks.
A building with no marks costs one comp lookup when its hit points change.

## Next (not built)

1. **Vehicles with no damage looks yet**: the tractors, the combine and its implements, the chaser bin, the three bowsers, the field kitchen, the
   flatbed and shower trailers, and the submarine hulls. Their pictures can be made the same free way, from the tanker's masters.
2. **Round or odd-shaped buildings without a fitted rect** (`damageData`), where the game's corner marks may not sit on the picture: the radio's dishes
   and radars, the launch silo and the missile launchers, the gas holder, the lime kiln, the grain silo and the field bin. Each wants a look at its
   picture first: a square pad, as the tanks have, needs nothing.
3. **The HF antennas**, up to 80 cells long and one wide: the game's marks may look like litter along a dipole; `drawDamagedOverlay` off may be right.
4. **Machine parts**: the chemistry works' machines could show a worn part's mark once their parts carry roles worth showing.

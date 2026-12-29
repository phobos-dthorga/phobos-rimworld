# The Apache and Alligator, and a check of every third-party vehicle (22 Dec 2026)

**Status (22 Dec 2026):** built: D'thorga Vehicles 0.171.0 (systems, raids), D'thorga Patches 0.66.0 (build costs, missiles, rearming),
D'thorga Framework 0.854.0 (cruise speeds), D'thorga Signals and Society 0.542.0 (sky traffic). The C-130's airdrops beside ours
are [studied](c130-airdrops-beside-ours.md). Test rows 2969 to 2973. **29 Dec 2026:** the mod's third helicopter, the AH-1W SuperCobra, was
given the same: [her figures and sources](../other-mods/potemkinvillager-updates-2026-12-29.md#pv3-as-built-the-supercobra). **30 Dec 2026:** each of
the three has its published maximum take-off weight and its own hover figure: [their real weights](vehicle-real-figures-design.md#helicopters-at-their-real-weights-30-dec-2026).

## Read this first

- **What it is:** Attack Helicopters: AH-64 Apache and Ka-52 Alligator by potemkinvillager (`potemkinvillager.attackhelicopters`,
  Workshop 3860721728), the author of the Harrier, Hind, Mongoose, Close Air Support, Prowler, Transport Helicopters and C-130. It needs
  VTOL Vehicle and his Supplemental Framework for VTOL Vehicle.
- **The owner's request** (22 Dec 2026): "bring it inline with the rest of our other vehicles and aircraft", finish the author's other
  aircraft "that has not had the full welcome either", and check "all of our third-party vehicles ... to make sure they are up to a
  proper standard".
- **Finish or cancel a half-built Hind or Mongoose before updating**: both are now built from parts, as the other helicopters are.
- **Rearm and refuel was handing out nothing for the Hind, the Mongoose and the transport helicopters' flares** ([below](#the-fault-found)).

## The two helicopters

Marks: [P] primary source, [S] secondary, [M] from memory and unverified, [A] authored by the agent, for the owner to revise.

| | AH-64D Apache | Ka-52 Alligator |
| --- | --- | --- |
| Engines | Two T700-GE-701C: 1,662 shp continuous, 1,800 for 30 minutes, 1,890 for 10, 1,940 with one engine out [P: GE Aerospace] | Two VK-2500: 1,750 shp continuous, 2,400 for take-off, 2,700 with one out [S: Vertical Flight Society]; the time limits [A] |
| Empty weight | 5,165 kg [S: Helis] | 7,700 kg [S; sources give 7,692 to 7,800] |
| Full fuel | 1,140 kg [M; the mod's own 380 matches it] | 1,500 kg [S, one source] |
| Gearbox limit | 0.85 of both engines' continuous power [M] | 1.0 [A: no figure found] |
| Ceiling | 6,400 m [S: Helis] | 5,500 m [S] |
| Cruise | 265 km/h [S] | 260 km/h [S] |
| Radar | On the mast, near 35 GHz [general]; its other figures are our weather radar's [A] | In the nose; our weather radar's figures [A] |
| Shell | 620 steel, 80 plasteel, 22 components, 5 advanced [A] | 640 steel, 100 plasteel, 16 components, 4 advanced [A] |

Both have full navigation, an autopilot, day and night sights, a warning receiver and climate control. Neither takes a cargo hook, a
hoist, a litter kit or a fast rope: they have no cabin.

**Sources:** [GE Aerospace, T700-401C/-701C datasheet](https://www.geaerospace.com/sites/default/files/datasheet-T700-401C-701C.pdf);
[Helis, AH-64D](https://www.helis.com/database/model/AH-64D-Apache/);
[Aerocorner, AH-64D](https://aerocorner.com/aircraft/boeing-ah-64d-apache-longbow/);
[Vertical Flight Society, VK-2500](https://vertidev.vtol.org/powerplants/getPowerplant/powerplantID/194);
[Flugzeuginfo, Ka-52](https://www.flugzeuginfo.net/acdata_php/acdata_ka52_en.php);
[Rosoboronexport, Vikhr-M](https://roe.ru/en/production/guided-weapons/vikhr-m/). They were read through search results, not page by page.

**The Vikhr missile** (Combat Extended only): 59 kg in its container [P: Rosoboronexport], made of 50 steel, 12 FSX, 50 chemfuel and 8
components [A]. It rides a laser beam, so it has no seeker head. The Apache's Hellfire is the Mongoose's own item, so its patch now loads
beside either mod.

**Left to the author:** the weapons, missiles, sights, ejection seats, upgrade trees, sounds and pictures. His missiles' damage inside a
vehicle does not double with our spall: his runs only without Combat Extended's armour, ours only with it [code].

**His flares are the one stock.** Once his dispensers are fitted, our world-map side spends his 72 flares and never loads cartridges of ours.

## The four questions

- **What it lets the player do:** fly both as real twin-engined helicopters: lose an engine and the other carries on, hot. Build them from
  engines, rotors and avionics.
- **What it stops:** building them from engine blocks and car parts; launching when too heavy for the day's heat.
- **How play changes:** they need servicing and spares, and enemies may bring them on the largest raids.
- **What outside notices:** air defence, radar, sky traffic, raids and the trade in parts.

**Risk: none new.** They follow the systems and settings every other helicopter has, so there is no setting of their own.

## The fault found

Our Rearm and refuel work type holds a second copy of each author's loading job. Supplemental Framework replaces the Hind's, the Mongoose's
and the transport helicopters' loading classes with its own, and **those classes give work only under their own Def's name** [code]. Our
copies carried another name, so under Rearm and refuel they always answered "nothing to do". Hauling still did the work, which hid it.
Each copy now asks the author's own Def for its work ([the work type](rearm-and-refuel-work.md)), whatever class it carries.

## Every third-party vehicle, checked

The bindings report (`python scripts/vehicle-bindings.py`) found nothing wrong in 102 vehicles; it covers the Apache and Alligator only
once the game has started with them on. A comparison of what each vehicle has beside the others found these gaps, all filled:

| Vehicle | What was missing |
| --- | --- |
| C-130 Hercules, C-295 | Raids, other factions' sky traffic |
| Griffon | Sky traffic |
| Hind, Mongoose | A parts bill: they were built from engine blocks and car parts |
| Cherokee, Toad, Smuggler, Warbird, Goliath, Louie, Frog (Vanilla Vehicles Expanded) | Sky traffic |
| Garbage truck (Progression: Waste) | Raids |

**Not gaps, by design:**

- Boats and trains are in no raids.
- The bicycle, the towed howitzer and the railcars have no engine for our systems to run.
- RimArrow's helicopters are built from RimThunder's parts by their author already.
- Vanilla Vehicles Expanded's aircraft are invented, so they have no real cruise speed to give.

**Kept true by `tests/test_vehicle_welcome.py`:** a vehicle given a loadout from now on must also be in the raid, sky traffic, cruise speed
and parts lists, or say why not.

## What it changes in other designs

Read against the designs under way, 22 Dec 2026. Each note sits in the row its slice reads, so that slice's handoff leads to it.

| Design | What changed |
| --- | --- |
| [Factions' attacks](../world/faction-attacks.md), the next slice (`fa-s5`) | FA30 and FA39: a road column takes only land vehicles; aircraft make the flight |
| The same, already built | FA37: **a town whose vehicles were already rolled never gains a new mod's**, and its raids then leave them out |
| The same, later | FA49 and FA54: air strikes and help that flies in can use aircraft a town really keeps |
| [World lines](../world/world-lines.md), `wl-s5` | WL19: ask how an aircraft flies, as the code misses how these two take off |
| [Other factions' boats](../boats-and-submarines/strategic-submarine-other-boats.md), `sub-s11` | OB11: the C-130 and C-295 as aircraft that hunt her |
| [New mods review](new-mods-review-2026-12-07.md) | NM3 to NM5: the C-130's hold and weights, airlift contracts, and the jets' rearming before his framework takes it over |
| [Outstanding work](../outstanding-work.md) | MV7, MV11 to MV13: whether an attack helicopter of our own is still wanted |
| [Vehicle standard](../vehicles/vehicle-standard.md) | The lists a new vehicle joins, and that our own are not held to them |

**Searched for the same subjects, with nothing to change:** launch control, world industry, the low loader's trailer, and airmanship.

## Still open

- **Towns already rolled in a save get none of the new raid vehicles** (above). Until that changes, they come only from towns whose
  vehicles are rolled from now on.

- **The C-130's hold and airdrops beside ours** (NM3 in the [new-mods review](new-mods-review-2026-12-07.md)): studied
  the same day, and they do not clash ([the record](c130-airdrops-beside-ours.md)); a held vehicle weighs there since Vehicles 0.171.1.

**Linked from [attack runs and sorties](aircraft-attack-runs.md)** (23 Dec 2026, design only): AR43: the same kinds of run serve other authors' helicopters once tracker row MV12 is opened; nothing here changes.

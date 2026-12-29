# Real figures for named vehicles (8 Nov 2026)

A design record, built the same day in D'thorga Vehicles 0.4.0 (Draft). Part 2 of the owner's approved
proposals of 8 Nov 2026 ("real figures for the single-engine military vehicles, the L-ATV first"), after part 1,
[power and lift](vehicle-power-and-lift-design.md). Every figure comes from [the research record](vehicle-figures-research.md) and
is labelled in the Defs: **[P]** primary, **[S]** secondary, **[I]** our inference, **[A]** authored.

How engines and drivetrains work now: [systems/engines-and-drivetrain.md](../systems/engines-and-drivetrain.md); this record keeps its history.

**Added 30 Dec 2026** (Framework 0.995.0, Vehicles 0.195.0): [Helicopters at their real weights](#helicopters-at-their-real-weights-30-dec-2026).

**Merged here on 17 Nov 2026**, each kept as written: [Kerb mass check](#kerb-mass-check-8-nov-2026); [Vehicle class by empty mass](#vehicle-class-by-empty-mass-16-nov-2026).

## Read this first

- **Named drivetrains replace the archetypes** for the vehicles below: their engines' real power (`ratedKilowatts`), idle and
  rated speeds, gear ratios where published, real curb or combat weights, tyre sizes and drive. Everything not published is
  authored and says so.
- **The final drive is worked out from the real top speed**: the rated rpm in top gear at that speed **[I]**. For the Humvee this
  gives 7.11, close to the hub and axle ratios people quote for it, though those were not verified.
- **Vehicle Framework still decides the speed**; these figures only change gear, rpm, load, heat and where power or grip runs out.
- **All the named drivetrains are in one file** (`mods/PhobosVehicles/Defs/Drivetrains_RealVehicles.xml`), loaded always because
  it names no other mod; each loadout loads only with its vehicle's mod. Both M1A2 mods share one AGT1500 Def.
- **The "no engine part" Defs were our scan's mistake**: the BMP-1 variants, the MaxxPro and the L-ATV have their engines in parent
  Defs (see [power and lift](vehicle-power-and-lift-design.md#which-vehicles-from-their-own-parts)). They are all fitted here.

## The vehicles

| Vehicle (mod) | Engine | Gearbox | Weight | Notes |
| --- | --- | --- | --- | --- |
| **L-ATV** (GTek's Vehicles) | 276 kW (370 hp) at 3,200 rpm **[owner's choice, see below]** | Allison 2500, six ratios **[P]** | 6,400 kg **[S]** | 740 A Niehoff alternator **[S]**; four-wheel drive **[P]** |
| MaxxPro (GTek's Vehicles) | 280 kW at 2,000 rpm **[P, excerpt]** | Allison 3000-series, five speeds **[S]**; ratios **[A]** | 15,422 kg **[S]** | 400 A alternator, 24 V **[S]** |
| Humvee (HUMVEE) | 119.4 kW at 3,400 rpm, idle 650 **[P: TM 9-2320-280-20-1]** | 4L80-E, 2.48 to 0.75 **[P]** | 2,500 kg **[S]** | Alternators 60 to 400 A at 28 V **[P]**; we keep 60 |
| Land Cruiser J70 (Frontline Workshop) | 1VD-FTV, 151 kW at 3,400 rpm **[S]** | H152F five-speed manual **[S]**; ratios **[A]** | 2,165 kg **[S]** | Part-time four-wheel drive: half the weight driven on the road **[A]** |
| "M1075 HEMTT" (Roaring Tiger) | C15, 447 kW **[P]**; rpm **[A]** | Allison 4500SP, six speeds **[P]**; ratios **[A]** | 24,040 kg **[P]** | **It is the PLS**, not a HEMTT; 260 A, 24 V **[P]** |
| M113 and M113(M) (Roaring Tiger) | 6V53, 158 kW at 2,800 rpm **[S, to verify]** | TX-100, three speeds **[S]** | 11,216 kg **[S]** | |
| M48H (Roaring Tiger) | AVDS-1790-2C, 560 kW **[S]**; rpm **[A]** | CD-850, two ranges **[S]** | 50 t **[S]** | Taiwan's CM-11 Brave Tiger |
| M10 Booker (Desert Sabre) | MTU 8V 199, 600 kW **[P]** | Allison 3040 MX, four **[P]** | 40 t **[S]** | At the top of its gearbox's rating |
| M2A3 Bradley (Desert Sabre) | VTA-903T, 447 kW at 2,600 rpm **[S]** | HMPT-500-3, three ranges **[S]** | 30 t **[S; 34.2 t elsewhere]** | |
| M1A2 and M1A2 SEP (both RimThunder mods) | AGT1500, 1,118 kW at 3,000 rpm **[S]** | X1100-3B, four **[P]** | 63,080 kg **[S]** | Turbine, as in 0.2.0 |
| T-54 (Frontline Workshop) | V-54, 388 kW at 2,000 rpm **[S]** | five-speed manual **[S]** | 36 t **[S]** | |
| BMP-1, -1P, -1PG, -1AM (BMP-1 IFV) | UTD-20, 220 kW at 2,600 rpm **[S]** | five-speed manual **[S]** | 13.2 t **[S]** | Swimming is not modelled |
| Wiesel (Frontline Workshop) | Audi turbo-diesel, 64 kW **[S]**; rpm **[A]** | not found; three **[A]** | 2.75 t **[S]** | |

**The L-ATV's power.** Oshkosh never published it. Secondary sources give 340, 400 or 425 hp. The Allison 2500's published rating is
254 kW (340 hp) with engine torque limiting **[P: Allison sheet SA5340EN]**, and the 2500 SP the L-ATV uses is "contact your Allison
representative". The first build used 254 kW, that published ceiling. **The owner chose the middle of 340 and 400 hp (8 Nov 2026):
370 hp, 276 kW**, which sits above the general 2500's published rating; the SP's own may be higher. In play: on a road at its in-game speed it cruises in fourth to sixth with power in hand; fully laden in
soft sand, four-wheel drive keeps its grip and the engine sets the pace (a rule test holds both).

## Simplifications

- Combat weights include crew and ammunition, which the model adds again (a few per cent; small).
- Fuel mass is left out: no density was sourced.
- Torque curves, efficiencies, shift points, drag areas and sprocket radii are authored.
- Transfer cases' low ranges are not modelled.

## To test in game (owner)

1. **The L-ATV** in Operator mode on a road and in sand, empty and laden: sensible gears, and it slows in deep sand without bogging.
2. The PLS laden on a hill: it labours but climbs.
3. A tracked vehicle (an M113 or a BMP-1) across soft ground.

## Who chose what

- **Owner (8 Nov 2026):** real figures for the single-engine military vehicles, the L-ATV first.
- **Owner (8 Nov 2026, later):** the L-ATV at 370 hp, the middle of the published figures.
- **Agent choices, owner to revise:** the final drives from top speed; every authored figure listed above.

## Kerb mass check (8 Nov 2026)

*Merged into this record on 17 Nov 2026 from `vehicle-kerb-mass-check.md`; kept as written.*


A dated record of the check `outstanding-work.md` listed as V8: the vehicle systems figure a vehicle's empty (kerb) mass as 12 kg per
unit of Vehicle Framework's Mass unless a loadout gives a real figure. Built the same day in D'thorga Framework 0.19.0 and D'thorga
Vehicles 0.8.0 (Drafts).

### Read this first

- **Every real vehicle the owner has already carries a researched empty mass** in D'thorga Vehicles (the L-ATV, Humvee, MaxxPro,
  Land Cruiser, Wiesel, T-55, BMP-1 family, M113, Bradley, M1A2s, M10, M48, PLS, Harrier and the trains). The 12 kg
  rule reached only Vanilla Vehicles Expanded's fictional vehicles and unknown mods. **Corrected 30 Dec 2026:** the Hind and the Mongoose
  were named here too, and had real engine power but no empty mass, so the rule reached them as well, and later the Ka-27PS and the Mi-38
  ([Helicopters at their real weights](#helicopters-at-their-real-weights-30-dec-2026)).
- **Vehicle Framework's Mass figures are not comparable between mods**, so no formula fixes them: RimThunder's M48 (Mass 1000) is a
  50 t tank (Taiwan's CM-11, secondary: Wikipedia, as [the figures research](vehicle-figures-research.md) and the M48H's Def have it;
  corrected 17 Nov 2026 from 45 t), Frontline Workshop's Land Cruiser (Mass 2000) weighs 2.2 t.
- **Owner's choice (8 Nov 2026): authored masses for the VVE vehicles** by the real class each description names, and the empty mass
  tunable per design in Vehicle Framework's settings window, so any player can correct a vehicle from another mod.

### What the rule gave (read with `query-defs`, 8 Nov 2026)

All 72 active Vehicle Framework Defs were read through `python scripts/query-defs.py` (parents resolved as the game picks them).
Real-world weights below are general, approximate class figures for comparison, not sources.

| Pattern | Examples: the rule's kerb mass, and a real vehicle of that class |
| --- | --- |
| Light vehicles too heavy | Dirtbike 360 kg (about 110); Charley motorcycle 600 kg (about 230); Dinghy 960 kg (about 350) |
| About right | Mule 2.9 t (pickup); Traveller 2.2 t (car); Big Rig 7.9 t (tractor unit); Warbird 3.4 t (P-51D, 3.5 t) |
| Armour far too light | Bulldog 5.4 t and Marshal 6.8 t (main battle tanks, 45 to 60 t); Roadkill 3.6 t (medium tank, about 30 t); Bunsen 3.1 t (light tank, about 15 t) |
| Odd | Trawler 960 kg (a small trawler weighs tonnes); Louie 9.4 t (a UH-1H Huey is about 2.4 t empty) |

**What it changed in play:** engine power follows kerb mass (power per tonne by drivetrain), so power-to-weight was consistent; but
cargo weighed far too much on tanks and too little on bikes, and Engineer mode showed figures no engineer would believe (a main
battle tank at about 108 kW).

### What was built

- **`PhobosVehicleFiguresExtension`** (Framework 0.19.0): a vehicle's own `emptyKilograms` and, optionally, `ratedKilowatts`, added
  with `PatchOperationAddModExtension`. Precedence, most specific first: the player's tuning; the vehicle's extension; the loadout's
  or drivetrain's `emptyKilograms`; Mass times `kilogramsPerVehicleMass` (12), never below 50 kg. Power: the extension's
  `ratedKilowatts`; the loadout's or drivetrain's; else power per tonne times the kerb mass.
- **Engine power for motorcycles.** At a real 110 kg the light petrol rule (60 kW per tonne) would give a dirt bike 6.6 kW; a 250 cc
  dirt bike makes about 30 kW. The Dirtbike and the Charley carry their own power (30 and 55 kW, approximate, general).
- **"Empty mass (kg)" in Vehicle Framework's settings window**, per design, filled with the figure above.
- **D'thorga Vehicles 0.8.0** adds the figures for 33 VVE vehicles in `Mods/VanillaVehiclesExpanded/Patches/Figures_VanillaVehiclesExpanded.xml` and
  `Mods/VanillaVehiclesExpandedTier3/Patches/Figures_VanillaVehiclesExpandedTier3.xml`, each with its class in a comment. Three follow a real aircraft (secondary
  sources, approximate): the Louie as a UH-1H Huey, about 2,365 kg empty
  ([Valiant Air Command](https://www.valiantaircommand.com/portfolio-collections/all-aircraft/huey)); the Cherokee as a CH-47D
  Chinook, about 10,500 kg (sources give 10,150 to 11,150 kg, for example
  [Warbirds Resource Group](https://vietnam.warbirdsresourcegroup.org/h47chinook-specifications.html)); the Warbird as a P-51D
  Mustang, about 3,465 kg ([U.S.A.A.F. Resource Center](https://www.warbirdsresourcegroup.org/URG/p51mustang_specifications.html)).
- **Left on the rule:** the three orbital pods (Frog, Toad, Goliath), which have no real class; and vehicles with no engine (the
  bicycle, the towed howitzer, railcars), which the systems do not fit.

### Who chose what

- **Owner (8 Nov 2026):** authored VVE masses; tunable empty mass.
- **Agent choices, owner to revise:** every class figure; engine power for the two motorcycles; the pods left alone.

## Vehicle class by empty mass (16 Nov 2026)

*Merged into this record on 17 Nov 2026 from `vehicle-class-by-empty-mass.md`; kept as written.*


A design record for the idea "choose a vehicle's class by its empty mass" in [outstanding work](../outstanding-work.md)'s list of
ideas (numbered I3 there on 16 Nov 2026): sort a vehicle into the light, medium or heavy class by its
empty mass in kilograms instead of Vehicle Framework's Mass figure. **Record only; nothing is built.** The owner asked for the record
on 16 Nov 2026.

### Read this first

- **Five vehicles on the owner's list would change class**, all from Vanilla Vehicles Expanded and all wheeled: the Traveller drops
  to light; the Hermano, Highwayman, Roadrunner and Nomad rise to heavy. Nothing else on the list moves.
- **Real vehicles are not affected.** Every real vehicle we support (the Humvee, L-ATV, MaxxPro, the RimThunder and Frontline
  Workshop vehicles, the Harrier, the trains' locomotives with figures) has its own loadout named for it, and never reaches the class
  split. The class decides only for vehicles with no loadout of their own.
- **Tracked vehicles, boats and electric vehicles are not affected either**: their own loadouts outrank the class split (the tracked
  loadout by rank 1, boats by vehicle type, the Lightning by its electric patch).
- **Proposed bounds keep every vehicle without a figure exactly where it is**: 1,440 kg and 4,200 kg are today's Mass bounds (120 and
  350) times the 12 kg per Mass that a vehicle without a figure is given. Only vehicles with a real empty mass can move.
- **Not yet tested in game; not built.**

### What it lets the player do, stops, and changes

| Question | Answer |
| --- | --- |
| **Lets** | A truck that weighs 5 to 8 tonnes runs on a truck's 24-volt electrics and heavy loads, and a small car runs on a petrol engine, whatever its author's Mass figure says. Another mod's vehicle given an empty mass (through `PhobosVehicleFiguresExtension` or the player's "Empty mass (kg)" setting at the next start) is classed by it |
| **Stops** | An 8-tonne truck (the Nomad) being fitted with a pickup's 12-volt electrics because its author gave it a Mass of 300 |
| **Changes** | Five vehicles' starting electrics, drivetrain and loads, as below. Engine power barely moves: it already follows the empty mass (power per tonne) |

### Why: Mass is not comparable between mods

Vehicle Framework's Mass is each author's own scale ([kerb mass check](#kerb-mass-check-8-nov-2026)): RimThunder's M48 has a Mass of
1,000 and weighs 45 t; Frontline Workshop's Land Cruiser has 2,000 and weighs 2.2 t; Vanilla Vehicles Expanded's Nomad has 300 and
we give it 8 t. The three class loadouts in D'thorga Framework (`Loadouts_Default.xml`) split land vehicles by Mass:

| Class | Mass today | What the class gives |
| --- | --- | --- |
| Light | under 120 | Light petrol drivetrain, 12-volt electrics |
| Medium | 120 to 349.99 | Heavy diesel drivetrain, a light vehicle's 12-volt electrics (pickups, light trucks) |
| Heavy | 350 and up | Heavy diesel, 24-volt electrics, the heavy set of loads; its own group in the settings (`CombustionHeavy`) |

We already hold a better figure. Since Framework 0.19.0 every vehicle has an empty mass (`Powertrain.KerbFor`): its own
`PhobosVehicleFiguresExtension`, else a drivetrain's figure, else Mass times 12, never under 50 kg. D'thorga Vehicles gives 33 Vanilla
Vehicles Expanded vehicles an authored empty mass by real class.

### Who would move (read 16 Nov 2026)

Read with `python scripts/query-defs.py show` for each of the 78 active vehicle Defs (Mass from `vehicleStats`, parents resolved as
written, without other mods' patches) and our own XML for the empty masses. 37 have a loadout of their own and are left out. Of the
41 left, these change class under the proposed bounds:

| Vehicle | Mass | Class by Mass | Empty mass (ours, authored) | Class by empty mass |
| --- | --- | --- | --- | --- |
| Traveller | 180 | medium | 1,300 kg | **light** |
| Highwayman | 220 | medium | 4,400 kg | **heavy** |
| Roadrunner | 260 | medium | 5,000 kg | **heavy** |
| Nomad | 300 | medium | 8,000 kg | **heavy** |
| Hermano | 320 | medium | 5,500 kg | **heavy** |

Also differing on paper, but taken by another loadout first: the Badger, Bunsen and Roadkill (tracked), the Trawler (a boat), the
Lightning (electric). Our Pintle trailers and the Crawler differ on paper too, but trailers fit no systems and the Crawler has its
own submarine set; worth one line in a check when built. **Agent's reading:** each of the five moves the way its description's real
class would: the Traveller is a car, the other four are trucks or buses of several tonnes.

The Scytheman (4,000 kg) stays medium, 200 kg under the bound; rounding the bounds to 1,500 and 4,500 kg would keep the Highwayman
medium and move vehicles without a figure whose Mass sits between 120 and 125 or 350 and 375 (none on the owner's list today). The
exact bounds are proposed for that reason.

### How it would be built (proposal)

- **`kerbMin` and `kerbMax` on `LoadoutSelector`**, in kilograms, read through `Powertrain.KerbFor(def, null, null)`: the vehicle's
  own figure, else Mass times 12. A loadout's own drivetrain figure cannot be used, because it is the thing being chosen. The three class
  loadouts switch from `massMin`/`massMax` to these; `massMin`/`massMax` stay for other authors' loadouts and keep their meaning.
- **The player's "Empty mass (kg)" tuning does not decide the class at once**: the loadout is chosen at start-up, so a changed setting
  reclasses the design at the next start. Agent's choice: a class that changes under a running colony would swap systems mid-game.
- **The bounds live in the class loadouts' XML**, so another author or a player's patch can move them; no setting (a rule, not a
  preference).
- **A rule test** in `tests/PhobosFramework.Rules.Tests` for the bounds, and the dev self-test's report naming each vehicle's class and
  the figure that decided it.

### Saves

The loadout is never saved; it is chosen again at every start. The vehicle systems save their values and load switches by name
(`CompPhobosVehicleSystems.PostExposeData`), so a vehicle that changes class keeps the values its new loadout shares (fuel, wear,
oil) and starts any new one fresh, as it did when D'thorga Vehicles 0.8.0 gave these vehicles their empty masses. Read from the code,
not checked in play. **Safe to add mid-game** on that reading; a battery's charge across a 12-volt to 24-volt change is the row to
watch.

### Questions for the owner

1. **Build it?** It is small (one selector field pair, three loadouts, a test).
2. **The bounds**: exact (1,440 and 4,200 kg, nothing without a figure moves) or round (1,500 and 4,500 kg)?

### Who chose what

- **Owner (16 Nov 2026):** a record for this idea (class by empty mass), nothing built.
- **Agent choices, owner to revise:** the exact bounds, class decided at start-up only, no setting, the reading of each vehicle's real
  class.

## Helicopters at their real weights (30 Dec 2026)

**Status (30 Dec 2026):** built, D'thorga Framework 0.995.0 and D'thorga Vehicles 0.195.0. Test rows 3570 to 3573.

Found by reading the code while comparing the Ka-52 and the Hind: a loaded gunship read as overweight. Two faults added up.

- **No real weights.** The Hind, the Mongoose, the Ka-27PS and the Mi-38 gave no empty mass or fuel mass. They weighed 12 kg for each unit of
  their authors' Mass, and their fuel nothing: 13,200, 7,200, 78,000 and 114,000 kg. RimArrow's Mass is already in kilograms.
- **The most it may weigh left out what it did weigh.** `Powertrain.MaxGrossKg` was empty + full cargo + full fuel. `MassKg` also counts the
  crew, the loaded rounds and a slung load. So arming a gunship took it past its "maximum": over-torque wear, and "cannot hover" in the Systems tab.

### What was built

- **A published maximum take-off weight** (`maxTakeoffKilograms`, in a drivetrain's `mass` or a loadout's `set`) is what the hover, the lift-off
  and landing checks, the sling and the cruising height are judged against, where it is given. All of them read `MaxGrossKg()`, so nothing else changed.
- **Each helicopter's own hover figure** (`hoverPowerAtMaxGross` in its `set`), in place of the profile's shared 0.9 or 0.85.
- **Without a published figure**, a craft held up by its rotors adds every seat (60 kg each) and full guns to the old sum. Vanilla Vehicles
  Expanded's Cherokee, Louie and Mosquito and other authors' helicopters are judged so. Aeroplanes, jets and thruster pods are as they were.
- **The Systems tab's Weight row**, in Engineer mode: "10,898 of 12,000 kg", for any aircraft with a real figure, the C-27J, AC-130U and F-35B too.
  It turns yellow above the most.
- **The Osprey** is given the 25,855 kg her hover figure was fitted at, so she flies as before.

### The figures

Empty, full fuel and the most for take-off in kilograms; the gearbox's limit and the hover figure as shares of both engines' continuous power.

| Helicopter | Empty | Fuel | Most | Gearbox | Hover | Rotor, m | Engines, kW |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Hind | 8,500 | 1,500 | 12,000 | 0.90 | 0.90 | 17.3 | 2,952 |
| Mongoose | 2,530 | 700 | 4,600 | 0.80 | 0.75 | 11.9 | 1,216 |
| Ka-52 Alligator | 7,700 | 1,500 | 10,800 | 1.00 | 0.94 | 14.5, two on one mast | 2,610 |
| AH-64D Apache | 5,165 | 1,140 | 10,433 | 0.85 | 1.02 | 14.63 | 2,479 |
| AH-1W SuperCobra | 4,634 | 946 | 6,690 | 0.71 | 0.61 | 14.63 | 2,143 |
| Ka-27PS | 6,500 | 2,760 | 12,000 | 0.90 | 0.89 | 15.8, two on one mast | 2,952 |
| Mi-38 | 8,300 | 3,040 | 15,600 | 0.90 | 0.85 | 21.1 | 3,780 |
| UH-60M Black Hawk | 4,819 | 1,100 | 9,979 | 0.90 | 0.83 | 16.36 | 2,559 |
| CH-47D Chinook | 10,615 | 3,124 | 22,680 | 1.25 | 1.01 | 18.29, two | 4,474 |
| Caracal | 5,330 | 2,277 | 11,000 | 1.00 | 0.95 | 16.2 | 2,606 |
| CH-146 Griffon | 3,500 | 1,000 | 5,400 | 1.00 | 0.83 | 14.02 | 1,193 |

**The hover figure is momentum theory's**: P = T × √(T ÷ (2ρA)) ÷ 0.70 × losses, at the most it may weigh, in air of 1.225 kg/m³, over both engines'
continuous power. T is the weight as a force and A the disc the rotor sweeps. **Authored:** the 0.70 (a real rotor's share of the ideal, usually 0.7 to
0.8), a tenth more for a tail rotor and other losses, none for two rotors turning against each other, and 0.85 of the Chinook's two discs, which overlap.
**Fuel** is the published litres at 0.80 kg for the Ka-27PS (3,450) and the Mi-38 (3,796).

### What it changes

Fully crewed and armed, with full tanks, at 15 °C. "Asks" is the hover's share of both engines' continuous power, as the gearbox limit is.

| Helicopter | Weighs | Asked before | Asks now | Gearbox takes | Hovers up to |
| --- | --- | --- | --- | --- | --- |
| Hind | 10,898 | 0.97 | 0.78 | 0.90 | 11,960 |
| Mongoose | 3,798 | 0.99 | 0.57 | 0.80 | 4,786 |
| Ka-52 Alligator, 24 missiles | 11,036 | 1.16 | 0.98 | 1.00 | 11,217 |
| AH-64D Apache | 7,977 | 1.25 | 0.69 | 0.85 | 9,208 |
| AH-1W SuperCobra | 6,633 | 1.14 | 0.61 | 0.71 | 7,378 |

- **The Ka-52 with every missile and full tanks is 236 kg past her most** and just inside her gearbox; at 35 °C she is just outside it. Less fuel or
  fewer missiles put that right, as they would the real one.
- **The Apache cannot hover at her very heaviest**, 10,433 kg: the real one leaves the ground rolling at that weight.
- **Armed gunships burn 14 to 41 per cent less fuel over a map** (the Hind 14, the Apache 41), as the engines work less hard.
- **Cruising heights rise a little** for a loaded gunship, since the same figure sets them.
- **Full tanks leave less for the hook.** The rotors, not the hook, are the limit:

| Helicopter | Hook takes | Rotors lift, full tanks | Half full |
| --- | --- | --- | --- |
| Hind | 2,400 | 1,750 | 2,500 |
| Ka-27PS | 5,000 | 2,580 | 3,960 |
| Mi-38 | 5,000 | 4,602 | 6,122 |
| Black Hawk | 4,082 | 4,369 | 4,919 |
| Chinook | 11,793 | 12,108 | 13,670 |
| Caracal | 4,750 | 3,528 | 4,666 |
| Griffon | 2,000 | 1,384 | 1,884 |

### Sources

Secondary unless marked **[P]**; most were read through search results, not page by page. The other figures are the loadouts' own, with their sources there.

- **Hind:** [Wikipedia](https://en.wikipedia.org/wiki/Mil_Mi-24) (8,500 and 12,000 kg);
  [weaponsystems.net](https://weaponsystems.net/system/671-Mil%20Mi-24V) has 12,000 for the Mi-35.
  [Redstar](https://www.redstar.gr/en/russian-aerial-means/helicopters/russian-helicopters-mil/mi-35-multipurpose-assault-helicopter.html) and
  [Warhistory](https://warhistory.org/2020/09/19/mil-mi-35p-attack-helicopter-variant-2019-phoenix/) give 11,500, and Warhistory the 1,500 kg of fuel.
- **Mongoose:** [Wikipedia](https://en.wikipedia.org/wiki/Agusta_A129_Mangusta) (2,530 and 4,600 kg);
  [Aerocorner](https://aerocorner.com/aircraft/agusta-westland-aw129-mangusta/) alone for the fuel.
- **Ka-52:** [airforce-technology.com](https://www.airforce-technology.com/projects/ka52-alligator-attack-helicopter/) (10,800 kg; other pages give 10,500 to
  11,300). [Aerocorner](https://aerocorner.com/aircraft/kamov-ka-52-alligator/) says that the 7,700 kg empty is the Ka-50's.
- **Apache:** [Wikipedia](https://en.wikipedia.org/wiki/Boeing_AH-64_Apache). **SuperCobra:** NAVAIR,
  [AH-1W Super Cobra](https://www.navair.navy.mil/product/AH-1W-Super-Cobra) **[P]** (14,750 lb).
- **Ka-27PS:** [Wikipedia](https://en.wikipedia.org/wiki/Kamov_Ka-27) (6,500 and 12,000 kg, 3,450 litres).
- **Mi-38:** Russian Helicopters, [Mi-38](https://rhc.ru/en/catalog/mi-38/) **[P]** (15,600 kg);
  [globalmilitary.net](https://www.globalmilitary.net/aircraft/mi-38) (8,300 kg);
  [Redstar](https://www.redstar.gr/en/russian-aerial-means/helicopters/russian-helicopters-mil/mi-38-multipurpose-helicopter.html) (3,796 litres).
- **The rest** are in [the transport helicopters' record](transport-helicopters.md) and [the Black Hawk's](uh60-blackhawk.md).

### Who chose what

- **Owner (30 Dec 2026, by card):** all eleven real helicopters; each hover figure from its own rotor; the Weight row with the most beside it.
- **Agent defaults, owner to revise:** what a helicopter with no published figure is judged by; that aeroplanes and jets stay as they were, though a
  loaded A-10's or C-130's own sum leaves out its crew and rounds too; the authored 0.70, tenth and 0.85.
- **Kept:** the empty mass in Vehicle Framework's settings window still comes first. A lighter one makes the helicopter lighter, not its most.

### Hulls, bills and prices weigh the same (Framework 0.1007.3, 30 Dec 2026)

A destroyed vehicle's hull, a vehicle's parts bill and its upgrades' prices still weighed by Mass × 12, since they asked `KerbFor` with no
loadout in hand. A Ka-27PS hull was 78,000 kg on the hook. `Powertrain.KerbOf(design)` now finds the loadout by itself, so nothing can leave
it out, and a code guard (`vehicle-empty-weight`) refuses a second way.

- **What the player meets is hulls**, on the sling and the winch. Some 30 designs weighed differently: Black Hawk 57,600 → 4,819 kg,
  C-17 540,000 → 128,140, Land Cruiser J70 24,000 → 2,165, Hind 13,200 → 8,500; heavier are the T-54/55 14,400 → 36,000, the M1A2 24,000 → 63,080
  and the M48H 12,000 → 50,000 [counted from the owner's patched Defs of 28 Dec 2026, and the helicopters' figures above].
- **No parts bill of ours costs anything different.** The aircraft's bills use roles with one part for every size; and every upgrade tree we
  price belongs to a vehicle of ours, which carries its own figure. They change only where the player set an empty mass, or for another author's.
- **A loadout counts whether or not the player gave that vehicle our systems**: what a thing weighs does not hang on a setting.
- Test row 3773.

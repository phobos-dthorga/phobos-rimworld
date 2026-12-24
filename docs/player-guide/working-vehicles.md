# Working vehicles

**D'thorga Vehicles** adds trucks that do a job (find ore, drill it, haul it, move fluids, power a camp), five trailers any of them
can tow, and two aircraft: the V-22 Osprey and the C-27J Spartan. It also gives other mods' vehicles the figures their real
counterparts have. Looking after any vehicle starts at [vehicle systems](vehicle-systems.md). [Back to the guide](README.md).

![A drill rig truck with its mast up and a bulk tanker on a ridge at dusk, a colonist reading a sheet beside them](../../mods/PhobosVehicles/About/Preview.png)

## The five-minute version

**What it is**: trucks that do a job (find ore, drill it, haul it, move fluids, power a camp), five trailers any of them can tow, and
two aircraft.

1. Research **vehicle parts**, then the vehicle's own research on the D'thorga tab (the trailers after **towing and trailers**).
2. Make the engine assembly, transmission and kits at the **vehicle parts bench**.
3. Build the vehicle from the Architect's **motor pool** tab, **from parts**.
4. Put someone aboard, start the engine and press **Set up**. A colonist with construction work sets up a trailer.
5. Press **Pack up** before it drives, or before a trailer is hitched.

**What bites**: **if the engine stops, the work stops**, and stays stopped after refuelling until someone aboard starts it again.
**Before removing the mod, scrap every one of these vehicles**, and pack up the Busbar.

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#working-vehicles), for this chapter.
- **Needs Vehicle Framework and D'thorga Framework**, loaded before it. RimWorld 1.7 only.
- **Each vehicle has its own research on the D'thorga tab**, after **vehicle parts** (the trailers after **towing and trailers**).
  Build it from the Architect's **motor pool** tab, **from parts**: make the engine assembly, transmission and kits at the **vehicle
  parts bench** first. With RimThunder or Vanilla Vehicles Expanded, a build asks for their parts instead.
- **A truck sets up only with someone aboard and the engine running.** The button is greyed out and says which is missing. Then the
  crew may get out: it works on until it runs dry, its engine is switched off, or you pack it up. **If the engine stops, the work
  stops**, and stays stopped after refuelling until someone aboard starts it again.
- **A trailer has no crew**: a colonist with construction work sets it up and packs it up.
- **A set-up vehicle cannot drive, and a set-up trailer cannot be hitched.** Press **Pack up** first.
- **Heavy trucks have air brakes**: after standing for hours, draft one and let it idle a few minutes before it drives.
- **Before removing the mod, scrap every one of these vehicles**, and pack up the Busbar: they go with it.

## The fleet

![The working vehicles and a trailer to scale, seen from above: the Ullage bulk tanker, Datum survey truck, Kelly drill rig, Busbar generator set, Talus tipper truck, Fathom seabed crawler and Pintle flatbed trailer](images/vehicles-family.png)

*To scale: one game cell is the same size in every picture. The tanker is shown with a liquid tank fitted.*

Each name is a real word from engineering or earth science that says something true about the job.

<!-- generated: table working-vehicle-sizes -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Size (cells) column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Vehicle | Size (cells) | Job | Its page |
| --- | --- | --- | --- |
| **Datum survey truck** (D1) | 3 x 7 | Finds ore anywhere you can drive | [Ore trucks](ore-trucks.md#datum-survey-truck) |
| **Kelly drill rig** (K1) | 3 x 10 | Brings deep ore up fast | [Ore trucks](ore-trucks.md#kelly-drill-rig) |
| **Talus tipper truck** (T1) | 3 x 8 | Hauls 2,400 kg, tips it in one go, gathers by itself | [Ore trucks](ore-trucks.md#talus-tipper-truck) |
| **Fossor excavator** | 3 x 4 | Digs graves and dock basins, quarries rock, knocks down walls and loads trucks | [The excavator](excavator.md) |
| **Ullage bulk tanker** (U1) | 3 x 10 | Carries and pumps fluids, buys and sells them in bulk | [The bulk tanker](bulk-tanker.md) |
| **Busbar generator set** (B1) | 3 x 8 | A power station you can drive away | [The generator set](generator-set.md) |
| **Pintle flatbed trailer** (P1) | 3 x 7 | 5,000 kg behind any land vehicle | [Trailers](trailers.md#pintle-flatbed-trailer) |
| **Pintle water, fuel and paste bowsers** (P2, P3) | 3 x 8 | 2,500 litres left at a camp | [Trailers](trailers.md#pintle-bowsers) |
| **Pintle shower trailer** (P4) | 3 x 8 | Showers and toilets at camp (Dubs Bad Hygiene) | [Trailers](trailers.md#pintle-shower-trailer) |
| **Billy field kitchen** | 3 x 8 | A kitchen tent at camp; cooks in a resting caravan | [The field kitchen](field-kitchen.md) |
| **V-22 Osprey** | 5 x 9 | A tiltrotor: lifts off like a helicopter, crosses the world like an aeroplane | [Osprey and Spartan](osprey-and-spartan.md#v-22-osprey) |
| **C-27J Spartan** | 5 x 11 | A turboprop transport from rough strips, with parachute drops | [Osprey and Spartan](osprey-and-spartan.md#c-27j-spartan) |
| **Fathom seabed crawler** (F1) | 4 x 9 | A small submarine, set aside for now and off the build menu | [Submarines](submarines.md) |
<!-- end generated -->

Armour, gun rings and smoke for the trucks: [truck armour](truck-armour.md).

How the trucks work together:

```mermaid
flowchart LR
    Survey["Datum survey truck<br/>finds a deposit"] --> Drill["Kelly drill rig<br/>brings it up"]
    Drill --> Tipper["Talus tipper<br/>hauls the ore home"]
    Drill -- "deepchem, with Vanilla Chemfuel Expanded" --> Tanker["Ullage bulk tanker<br/>carries fluids"]
    Tanker -- "chemfuel" --> Drill
    Generator["Busbar generator set<br/>powers the camp"] -. "a grid within 6 cells runs<br/>the rig and survey truck electric" .-> Drill
    Generator -.-> Survey
```

## Buttons the trucks share

![Working vehicle buttons: set up, pack up, choose contents, compartment, load, unload, hold, bulk order, tip, overdrive, long range, power point and cable end](images/working-truck-buttons.png)

- **Set up** and **Pack up**. Once set up, the inspect pane says what the truck is waiting for, and progress bars show how far a
  drilling portion, a survey or a pump has got.
- **Overdrive** (drill rig and survey truck): twice the pace, 2.5 times the fuel, and wear on the working parts. It switches itself
  off at half health on any working part, or if the engine overheats.
- **Power point** (drill rig and survey truck): with a powered conduit or generator within 6 cells, they run off the grid instead of
  their engine.
- **Nobody aboard?** Deliver and Gather pressed with no driver make the truck wait: a colonist with **Drive** work (it starts off for
  everyone; tick it in the work tab) walks over and takes the wheel. With Vehicles at Work, Drive is that mod's work and its drivers
  list decides who comes.

## Upgrades

![Upgrades for the working trucks: tanker tanks and hose reel; drill rig bits, mast, power pack, deepchem head, oil well kit and lights; tipper boards and bodies; survey truck arrays, probe, battery and groundwater kit; and the generator set's alternator, reel, battery, fan and heat exchanger](images/truck-upgrades.png)

*In order: the tanker's five (liquid tank to hose reel), the drill rig's seven (diamond core bit to work lights), the tipper's
three, the survey truck's six (geophone array to groundwater), and the generator set's five.*

- **Fit them in Vehicle Framework's Upgrades tab.** A truck's own upgrades are on the left, its armour kits on the right; a tree too
  tall for the tab scrolls. Each shows on the vehicle's picture.
- **Queue several**, on any vehicle with that tab. **Upgrade** starts the first; on the others the button reads **Add to queue**, and each
  shows its place. One that waits for research or for another upgrade can be queued too.
- **The queue starts the next only while the vehicle is parked at home**: undrafted, empty, nothing hooked to it, no enemies about, and
  its materials in stock. It cannot be driven while an upgrade is being fitted.
- **Upgrade queue** on the vehicle opens the list: change the order, take one out, or press **Hold**. **Cancel** in the tab holds the
  rest too, until you press **Release**.
- **They cost what D'thorga Framework's fittings do**: several hours' work and steel and components, more on a heavier vehicle. The
  settings *Time to fit and tune* and *Materials to fit and tune* scale both.

## Sounds

**Every vehicle sounds like itself**: its own engine, doors and an engine note that rises with revs, drops at each gear change and
growls under load. Heavy trucks hiss their air brakes and splutter when the tank runs dry; the hoses, rams, hammer, boom and generator
have their own sounds. **D'thorga sounds volume**, in D'thorga Framework's settings, turns them down or off.

## Other mods' vehicles

**D'thorga Vehicles gives other mods' vehicles the systems and figures their real counterparts have**, so each climbs, labours and
bogs like itself: air brakes on the Big Rig and HEMTT, real turbines on the aircraft and helicopters, real engines and weights on
military vehicles, boilers on steam locomotives, cargo hooks on helicopters, climate control in modern cabs. **The list, vehicle by
vehicle, is in [D'thorga Vehicles' README](../../mods/PhobosVehicles/README.md#other-mods-vehicles).**

- **Stock helicopters can fly over the map**: switch on **Stock helicopters fly over the map** in D'thorga Framework's settings (off
  to start). The Cherokee, Louie and Mosquito then take the Osprey's buttons (take off, fly to, hold, circle, land) but cannot roll to
  take off or use ropes or a hoist.
- **The Lightning (VVE - Tier 3) can run on batteries**: turn on **The Lightning runs on batteries** and restart. It then charges
  parked over a powered conduit instead of taking chemfuel.

## Where to read more

What changed in each version is in [D'thorga Vehicles' changelog](../../mods/PhobosVehicles/CHANGELOG.md).

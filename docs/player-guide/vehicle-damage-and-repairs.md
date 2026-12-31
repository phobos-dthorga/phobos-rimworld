# Vehicle damage and repairs

**What hits, fire and wear do to a vehicle, how it is knocked out before it is a wreck, and how your mechanics put it right.** It
works on **every Vehicle Framework vehicle from any mod**, with D'thorga Framework. The tabs and lamps that show all this are in
[vehicle systems](vehicle-systems.md); the parts bench that makes the replacement parts is in [the vehicle
workshop](vehicle-workshop.md). [Back to the guide](README.md).

![A mechanic welding a battered old truck in a yard, a wheel off beside it](banners/vehicle-damage-and-repairs.png)

## Read this first

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#vehicle-damage-and-repairs), for this chapter.
1. **A destroyed part needs replacing before the vehicle is whole again.** At 0% it waits for its supplies and a mechanic. **An
   engine or transmission costs the whole part**, made at the vehicle parts bench, and **a vehicle whose engine is destroyed
   cannot move** until it has a new one.
2. **Put a vehicle fire out fast.** Put a big one out within an in-game hour or expect a hot engine and a radiator to repair; left
   two hours, the engine boils over. **Fit a vehicle extinguisher** (after **Firefoam**).
3. **Carry components.** Away from a base a mechanic patches leaks and shorts, and re-fits a thrown track or a wrecked wheel, with
   a component from the cargo: enough to limp home, not a repair.
4. **Keep the engine running in a long fight.** A powered turret on a flat battery is cranked round by hand: a fifth of the speed,
   aiming twice as slowly and missing more.
5. **Every faction's vehicles are hurt the same way.** Fire, EMP, a shot-out weapon mount or a destroyed track stop a raider's
   vehicle as they stop yours, and a destroyed vehicle leaves a hull you can take apart for **salvaged vehicle parts**.

## Armour

**On our service trucks every part has an armour class, named by what it stops.** The part's line on the Health tab says it in
every display mode: "skin armour: stops nothing aimed at it: thin sheet metal".

- **All five service trucks are skin** (tipper, tanker, drill rig, survey truck, generator set): they are civilian trucks, and rifle fire goes through them.
- **Each cell of a truck has one outside part** (the cab, the body, a wheel, the chassis), so a shot at the cab strikes the cab,
  and what sits inside is hurt once the outside part over it is holed.
- **With Combat Extended**, shots strike a truck across its whole width, and can reach the parts our systems add, which take the
  engine's cells and armour. A round the armour stopped drains nothing.
- Armour kits for our working trucks, and what comes through a beaten plate, are in [truck armour](truck-armour.md).

## What damage does

- **Parts carry conditions**, shown under the part on the Health tab: a holed radiator keeps leaking coolant, a shot battery
  drains itself, a boiled-over engine has a warped head and runs hotter (badly warped, it also loses power and labours on hills
  and under load). **Repair the part to full health to clear them.**
- **Every fault says what caused it**, in a grey line under the fault and in a diagnosis report: see [diagnosing a
  vehicle](vehicle-systems.md#diagnosing-a-vehicle).
- **A holed fuel tank leaks, even parked, and a burning or exploding round may burst it**: see [fuel tanks](#fuel-tanks).
- **A hit on the battery or alternator can short the wiring**: a message names what stopped working (the headlights, a heater...),
  and the Systems tab says it is dead. Repair the part, or patch it in the field.
- **A damaged oil pump wears the engine down over time, and a damaged gearbox slows the vehicle.**
- **Damage shows on our vehicles' pictures** once a part is below 60%: scorches, holes and tears.
- **EMP can stall a vehicle for a moment and drains its battery.** Steam engines and RimThunder's vehicles are never stalled.
  Raiders' vehicles are hit the same way, so EMP grenades and mortars stop them too. **Jump-start a drained truck** before driving
  off.

| Vehicle hit by EMP | Battery charge lost |
| --- | --- |
| A civilian truck | About 40% |
| An armed vehicle (hardened) | About 16% |

## Repairs

- **Field repairs**: away from a base, a mechanic can **patch leaks and shorts** with a component from the cargo. A patch slows
  the damage; it is not a repair. **Field repairs also re-fit a thrown track or a wrecked wheel** with a component, back to a
  quarter of its health. It still needs replacing properly.
- **In a caravan**, select it on the world map and press **Repair** for a vehicle that needs it. The caravan must have stopped and
  have a mechanic. **The parts can be anywhere in the convoy's cargo**, not only in the broken vehicle.
- **Serious work waits for a dyno bay**: machining a badly warped cylinder head, a turbine's hot-section overhaul, and tunes and
  changes of grade on a working part are done only within 5 cells of a powered dyno bay. Your land vehicles can be taken there by
  themselves: [trips to the dyno bay](fleet-and-yard.md#trips-to-the-dyno-bay).

### A destroyed part

At 0% a part waits for supplies and a mechanic.

- **Haulers bring the supplies from your stores and lay them out beside the vehicle**, so it needs no cargo room.
  Supplies already in another vehicle's cargo are not taken: **unload them first**.
- **A caravan away from home uses what its cargo carries.**
- **Once fitted it comes back at 25% health** (**60%** when it is fitted within reach of a dyno bay), and ordinary repair carries
  on from there.

| Destroyed part | What replaces it |
| --- | --- |
| Piston engine | An **engine assembly** |
| Gas turbine | A **turbine assembly** |
| Transmission | A **transmission** |
| A helicopter's rotor gearbox | A **reduction gearbox** |
| An aircraft's flight-control channel or avionics bay | A **flight computer** |
| A hydraulic ram, or an aircraft's servos | A **hydraulic actuator** (or its steel and components while your colony takes raw materials for services) |
| A traction motor, or a generator truck's generator | An **electric motor** |
| Anything else | Half its materials |

All of these are made at the vehicle parts bench: see [the vehicle workshop](vehicle-workshop.md#parts-and-kits). Where you have
another mod that makes a suitable part (RimThunder, Vanilla Vehicles Expanded), its part is accepted too.

**A salvaged-grade part is cheaper**: order the salvaged grade for a destroyed part in **Fittings and tunes**, and **salvaged
vehicle parts** in the cargo pay for it as new materials would. It takes less punishment and faults more easily.

## Fuel tanks

**A plain bullet only makes a tank leak. A round that explodes or burns can burst it**, on the C-27J Spartan and the V-22 Osprey: about
three seconds later a blast of fire goes off beneath the aircraft. It has to take enough health from the tank at once, and how much is
enough depends on two things:

- **How empty the tank is.** An emptier tank holds more vapour, so it bursts more easily. A full one is the hardest to burst.
- **How hot it is outdoors.** Easiest on a hot day; in hard frost a full tank does not burst at all.

**Point at a tank on the Health tab** to see the figure as it stands now. Other vehicles keep their makers' own rule: some have a
small chance to blow up each time a badly damaged tank is hit.

**Three fittings protect the tanks of any vehicle that has a fuel tank part**, other makers' vehicles too. Order them in **Fittings and
tunes**:

| Fitting | What it stops | What it costs you |
| --- | --- | --- |
| **Self-sealing fuel tank** | Leaks from small holes. The tank is still damaged and still needs repair | Weight. It goes on each tank by itself |
| **Foam-filled fuel tanks** | Bursting, always | Weight, and 5% of the fuel they hold |
| **Nitrogen inerting system** | Bursting, **only while the engine runs and it has power** | Weight, power, and parts that can be shot out |

- **Foam or nitrogen, never both**: they take the same place, the **fuel safety bay**.
- **None of them stops a large hole from leaking**, and leaking fuel feeds a fire.
- **A bigger vehicle takes more** self-sealing liner and foam: the window says how many. Make both at the vehicle parts bench, or buy
  them from traders who sell vehicle parts.
- **Raiders' Spartan in crew armour has foam in its tanks**, so don't count on a lucky hit.

## Knocked out, not destroyed

A vehicle loses its jobs before it is a wreck, yours and other factions' alike.

- **A weapon stops when its mount is shot to pieces**: at a tenth of the mount's health or less. The mount is the vehicle's own
  turret part, or a **turret ring** (ground vehicles) or **weapon pylons** (aircraft) added at the gunner's seat. **Repair the
  mount** and the weapon works again. Its button says why it is out.
- **Damage slows it first**: as the mount is hurt, the weapon turns, aims and reloads slower, down to a little over half its
  speed. A gunner with poor sight aims slower, and one with hurt hands turns and reloads slower.
- **A destroyed track stops a tank.** Wheels still limp on. A stopped vehicle says why ("Cannot move: left track destroyed"), and
  yours send a message when it happens.
- **A tank's turret can be blown off** when its ammunition rack goes up: a hit on a badly damaged rack, or ammunition cooking off
  in a fire. Only tanks with an ammunition rack part (RimThunder's), and only while ammunition cook-off is on. The crew rarely
  survives.
- **The Systems tab shows all of this** on its **Weapons**, **Running gear**, **Electrical loads** and red **Crew** cards: see
  [the three tabs](vehicle-systems.md#the-three-tabs).

### Powered turrets

- **On your vehicles, a powered turret needs power.** The **turret drive** draws from the battery while someone mans it.
- **With the battery flat, or the load shed when the charging fails, the crew cranks it round by hand**: a fifth of the speed and
  aiming twice as slowly, but it never stops. With no stabiliser and no powered sights it also hits less often on the move and at
  night, and worst of all moving at night. **Keep the engine running in a long fight.**
- **Machine guns on their own ring or pintle need no power**, including a commander's gun on top of a turret; a coaxial gun goes
  with its turret. Aircraft have no turret drive.

### Crews in danger

**Crews leave a burning vehicle or a dead hull** (one that can neither move nor fire).

| Whose crew | A burning vehicle | A dead hull |
| --- | --- | --- |
| Raiders and other factions | Climb out by themselves, leaving the vehicle for you to claim | The same |
| Yours | Get out by themselves once it stops, never while it drives or flies (the setting **Your crews get out of a burning vehicle**, on by default) | Wait for your order; the **Crew in danger** alert lists them |

## Glass

Every vehicle with a closed cab, ours or another mod's, has **glass**: a windscreen and windows, **armoured glass** once the
armoured cab is fitted, or **vision blocks** on a tank. The setting **Vehicles' glass cracks and breaks** (on by default) switches
it.

- **What breaks it:** hits on the cab (armoured glass and vision blocks hold far better), **explosions well beyond where they hurt
  anything else**, fire, and a missile strike.
- **What you see:** the Health tab's **glass** row says its kind and whether it is whole, **cracked** or **gone**; an alert names
  vehicles whose glass is gone; the logbook records it.
- **Glass gone, the cab is open:** within the hour the cab is as hot or cold as the weather, and the **Windows** button greys out.
- **Splinters:** breaking glass cuts the people sitting behind it, now and then an eye; goggles and helmets help. The setting
  **Breaking glass cuts the people behind it** (on by default) switches it.
- **The driver slows** with cracked glass in the dark or in bad weather, and a tank with broken vision blocks crawls with the
  driver head-out. **An aircraft with a cracked canopy** loses its pressure: it flies low unless everyone aboard has oxygen.
- **Cracked glass is mended for free** with the rest of the vehicle, like any damaged part.
- **Glass that is gone needs its panes**, as a destroyed part needs its supplies (and needs nothing with **Destroyed parts need
  replacing** off): haulers bring them from your stores and lay them out beside the vehicle, and a mechanic re-glazes it. **Gone
  ordinary glass takes a laminated pane and three glass panes**, so make glass panes at an electric smelter first.

| Glass | Mended with |
| --- | --- |
| The windscreen | A **laminated pane** |
| Side windows | **Glass panes** |
| Armoured glass | **Armoured panes** |
| A tank's vision blocks | **Vision blocks** |

## The glass chain

Our vehicles' glass is made from the ground up.

| Good | Where | From |
| --- | --- | --- |
| **Glass sand** | Stonecutter's table | 1 sandstone chunk gives 20 |
| **Potash** | Fueled or electric stove | 20 wood gives 4 |
| **Soda ash** (with Vanilla Cooking Expanded) | Fueled or electric stove | 4 salt and 2 limestone blocks give 4; it can stand in for potash |
| **Glass pane** | **Electric smelter** | 7 glass sand, 2 potash or soda ash, 2 limestone blocks |
| **Plastic film** | Machining table | 4 chemfuel gives 2 |
| **Laminated pane** (a windscreen) | Machining table | 2 glass panes and 1 film |
| **Armoured pane** | Machining table | 4 glass panes and 3 films |
| **Vision block** | Machining table | 4 films and 3 steel |

## Fire

**A fire on a vehicle cooks it from the inside**: the cab grows stifling, the coolant heats, and the radiator, the tyres, the
battery, the belts, the hydraulic lines, the fuel tank and the brakes burn, and the wiring shorts. **A bigger fire burns faster**;
a small one put out at once costs little. A big one costs a hot engine and a radiator after an in-game hour, and the engine boils
over after two.

### Where it starts and how it spreads

| Where a fire starts | What starts it there |
| --- | --- |
| The engine bay | Most fires, and any hit on the engine, the fuel or the wiring |
| The crew compartment | A hit through the cab |
| The running gear | The tyres and brakes |

A tyre fire reaches the engine bay in about ten game minutes, and an engine fire reaches the crew compartment in about six. A
message says when it reaches the crew.

### Putting it out

**A vehicle extinguisher** holds three charges. Each use knocks the fire down and puts a small one out.

1. Research **Firefoam**.
2. Make the extinguisher at the vehicle parts bench, and fit it in **Fittings and tunes**.
3. **Press Use the extinguisher** on a burning vehicle: someone aboard uses it at once, or, with nobody aboard, **the nearest
   free colonist runs over**. To choose who, select a colonist and right-click the vehicle.

- **A mechanic refills it at the vehicle** with an **extinguisher refill** from the parts bench, without being told, as a repair.
- **Taken off, the kit keeps the charges it has left**, shown on its inspect line, and brings them to the next vehicle. Only kits
  holding the same charges stack together.
- **Automatic fire suppression** on our trucks with the armoured cab: **Engine fire suppression** and **Crew fire suppression**,
  two upgrades (a **suppressant bottle** each, 30 kg as cargo). Each goes off by itself, once, when fire is in its own part of the
  truck, puts it out, and is **spent** until a mechanic recharges it with another bottle. **Another author's armoured vehicle** (a
  tank, an armoured car) and **our three aircraft** take both as fittings. **On an aircraft they work on the ground**: nothing burns in
  the air.
- **The Fire protection spent** alert names vehicles whose systems are spent or whose extinguisher is empty.
- **Firefoam that lands on a burning vehicle shrinks the fire on it**, with Combat Extended too.
- **A helicopter can drop water on a fire**: see [aircraft and sling
  loads](air-drops-and-rescue.md#fighting-a-fire-from-the-air).

### What fire can set off

<!-- generated: table damage-settings -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Default column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Setting | Default |
| --- | --- |
| **Other factions' vehicles burn as yours do** | On |
| **Fire underneath burns fireproof vehicles' tyres and hoses** | On |
| **Burnt tyres can light again** | On |
| **Burning tyres can burst** | Off |
| **Ammunition aboard can cook off in a fire** | On |
<!-- end generated -->

- **Other factions' vehicles burn as yours do**, so fire is a way to stop a raider's truck.
- **Some vehicles never catch fire** (tanks and trains among them, as their makers built them), but **a ground fire under one
  still burns its tyres or tracks, belts and hoses**.
- **Leaking fuel feeds the fire**: once a tank leaks under a burning vehicle, the fuel
  catches as a **pool of fire on the ground** beneath the vehicle, which spreads and can set it alight again after an
  extinguisher. **Keep people and other vehicles clear.**
- **Burnt tyres can light again**: a fire that reached a wheeled vehicle's tyres leaves them **smouldering for about two game
  hours** once it is out, and they may catch again; rain puts them out. Tracked vehicles have no tyres.
- **Burning tyres can burst** (off by default): a small blast that hurts anyone within about two cells.
- **Ammunition in a burning vehicle can go off** (with Combat Extended's ammunition in use). Each blast uses part of what is
  aboard and grows with it. **Get the ammunition out or the fire out quickly, and keep people clear.**

## Hulls and wrecks

- **A destroyed vehicle leaves its hull** (the setting **Destroyed vehicles leave a hull**, on by default): yours or anyone's,
  where it fell. A raiders' aircraft smashed to pieces leaves nothing; one that comes to rest [may](aircraft-and-sling-loads.md#shot-down-over-a-map).
- **Mark it to Deconstruct**: it gives **salvaged vehicle parts**, worth a quarter of the vehicle, on top of the quarter of its
  materials Vehicle Framework drops where it is destroyed.
- **A vehicle that dies burning leaves a burnt-out hull**, named so, which gives **half** the salvaged parts.
- **Salvaged parts pay for salvaged-grade parts**: see [a destroyed part](#a-destroyed-part).
- **A helicopter can carry a hull home** on its sling: see [aircraft and sling loads](aircraft-and-sling-loads.md#hulls-packed-buildings-stacks-and-cargo-nets).
- **Hulls waiting to be taken apart are listed at the bottom of the Fleet board**, with other factions' vehicles standing
  unguarded.

## Other factions' vehicles

- **Raiders' and visitors' vehicles run a simpler model**: they take hits, but nothing in them heats, wears or runs down by
  itself, which keeps a raid cheap. **They still burn, stall, lose weapons and tracks, and leave hulls** as yours do.
- **Claim a vehicle**: press **Claim** on it to send the nearest free colonist, or select a colonist and right-click it. Nobody
  may be aboard, and none of its owners' armed people within 12 cells. It takes from half an hour to six hours, by size. **Taking
  one from a faction that is not hostile costs 30 goodwill**, and the order says so. Machines' vehicles cannot be claimed.
- **A captured vehicle wakes to the full model** on your settings, and its logbook begins the day you take it.
- **They may come with fittings** suited to their tech level, and keep them when captured.
- **A stuck or empty one can be winched clear before you claim it**: see [vehicles on the
  road](vehicles-on-the-road.md#recovering-a-stuck-vehicle).

How damage works underneath is in the reference page on [vehicle damage](../development/systems/vehicle-damage.md).

## Different from vanilla

| With Vehicle Framework alone | Here |
| --- | --- |
| A mechanic mends any part back to whole | A **destroyed** part has to be replaced, and an engine or a transmission costs a whole new one |
| A powered turret turns whatever else is broken | On a flat battery it is cranked by hand, at a fifth of the speed |
| A raider's vehicle is worth only its scrap | It breaks as yours does, and its hull gives **salvaged vehicle parts** |

<!-- guide covers: PhobosGlassSand, PhobosPotash, PhobosSodaAsh, PhobosGlassPane, PhobosPlasticFilm, PhobosLaminatedPane, PhobosArmouredPane, PhobosVisionBlock at the-glass-chain -->
<!-- guide covers: PhobosVehicleSystems_ExtinguisherKit, PhobosVehicleSystems_ExtinguisherRefill, PhobosVehicleSystems_SuppressantBottle at putting-it-out -->
<!-- guide covers: PhobosVehicleSystems_TankLiner, PhobosVehicleSystems_TankFoam at fuel-tanks -->
<!-- guide covers: PhobosVehicleSystems_SalvagedParts at a-destroyed-part -->

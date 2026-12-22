# Jets, bombs and rockets

**D'thorga Patches builds other authors' aircraft from real parts, gives the Harrier flight controls and longer sorties, and makes their
bombs and missiles cost what they weigh under Combat Extended.** [Back to Patches](patches.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#patches), for Patches.
- **Finish or cancel an aircraft frame before installing a version that changes its cost**: a frame keeps what was delivered, then
  asks for the new list.
- **Avionics, hydraulics or wiring below about 35% ground a jet.** Repair them; the launch and sortie buttons say which.
- **Don't land a Harrier on a sortie map**: it takes off only from a beacon runway.
- **Under Combat Extended, make the bomb cases and seeker heads first**, and allow the cases in any bay hoppers that took heavy castings.
- **Incendiary and smoke fills burn**: keep a store of them away from heat.

## The Harrier

**Harrier VTOL Attack Aircraft** (potemkinvillager). Its blueprint is under **Architect, Vehicles**, Construction 10.

### Building it

**Built from real parts by role**, as Close Air Support's jets are: RimThunder's where installed and suited to the jet's weight, D'thorga
Framework's otherwise. The counts follow the real AV-8B.

| What | Count |
| --- | --- |
| Steel, plasteel, components | 400, 120, 10 |
| Engine | 1 turbine (the Pegasus: RimThunder's, or our gas turbine assembly) |
| Exhausts | 4 (the swivelling nozzles) |
| Landing gear | 4 |
| Fuel tanks | 3 |
| Generator, battery, wiring | 1 each |
| Hydraulic pumps and lines | 2 and 1 |
| Avionics | 1 |

The **Drop Tanks** upgrade costs 2 fuel tanks, 20 steel and 2 components.

### Its parts

**The Health tab lists fourteen parts**, each taking hits and needing repair: airframe, cockpit, engine, wing fuel tanks, canopy,
avionics, nose radar, intakes, nozzles, hydraulics, wiring, alternator, landing gear and wing pylons.

- **Avionics, hydraulics and wiring are the flight controls**: damaged, it flies slower; below about 35%, it cannot take off. With the
  Framework's vehicle systems off for the Harrier, nothing grounds it.
- **The engine drives move and flight speed**; the intakes and nozzles slow it; the landing gear slows it on the ground.
- **The plasteel armour upgrade** covers the nozzles, gear, pylons and intakes too.
- **In the air its dodge follows its flight controls and warning receiver.** **Chaff and flares** makes it harder to hit for ten
  seconds: keep **countermeasure cartridges** (D'thorga Framework's parts bench) in storage, and haulers load them while it is parked.

### Rearming

**Rearming tops up the kind already loaded**, for the Harrier, Hind, Mongoose, Apache, Alligator, A-10 and Su-25. **To change kind, choose it on the
weapon.** If that kind runs out, a part-full magazine waits.

### Hovering onto its pad

**A Harrier too heavy to hover in the day's heat will not hover onto its pad.** The button says why, an automatic return home uses a
runway, and a landing that runs out of injection water is called off. D'thorga Framework's setting **When an aircraft is too heavy or
too hot to lift off, hover onto its pad or land at a journey's end** chooses: use the runway (the default), allow it at a cost to the
engine, or warn only ([aircraft](aircraft-and-sling-loads.md#before-take-off)).

### Sorties

The Harrier mod runs sorties; this mod keeps the map open under the jet and explains refusals. **Read from the code, not seen in play.**

- **Sortie** opens the world map. Pick a site or settlement: an open map gives "fly to" and "land"; a closed one is entered from the edge.
  **Your own maps can be struck too** (the Harrier, A-10, Su-25 and Prowler), the gravship's included.
- **Fuel decides time on station.** About 0.16 fuel and a minute a tile; over a map it burns 250 fuel in about 6 hours. **A strike is
  refused unless the tank holds the trip there and back, about an hour and a half over the target and a 10% reserve**; the picker
  says what it needs and draws the line red.
- **It comes home by itself** when its rockets and bombs are spent or fuel runs low, to a home map with a runway.
- **Home needs a full beacon runway**, 24 cells by 5: four beacons on a rectangle's corners, 23 cells apart along it and at least 4
  across. With none, the jet circles and says so.
- **No sortie from under a roof**: taxi out first.
- **No sortie onto a RimPacts battle you have not joined**: join it from the town's button first. **Sorties may fly over a battle you
  have not joined** lifts this for aircraft, and RimPacts counts the crew as your forces.
- **A sortie's map stays open while the jet is over it**, and any vehicle of yours with a colonist aboard keeps its map open.

### Taking it apart

**The Harrier cannot be disassembled yet**: the work stops near the end. To help find why, tick **D'thorga Patches: Harrier
disassembly** on D'thorga Framework's **Detailed logs** page; each step then goes to the log. **Try one disassembly, on a copy of your
save, and stop there**: each attempt runs the first half of the removal again.

## Other aircraft built from real parts

| Aircraft | Its parts |
| --- | --- |
| **UH-60M Black Hawk** (z3nt3) | Two turbines, its rotor drive and rotors, servos, hydraulics, landing gear, tanks, electrics, avionics |
| **Chinook and Caracal** (potemkinvillager) | Two turbines, rotor drives and rotors, actuators, hydraulics, gear, tanks, electrics, avionics. Their flares load under **Rearm and refuel** too |
| **Griffon** (potemkinvillager) | Two power sections, rotor drives and rotors, actuators, hydraulics, landing skids, a tank, electrics, avionics |
| **Hind and Mongoose** (potemkinvillager) | Two turbines, rotor drives and rotors, actuators, hydraulics, gear, tanks, electrics, avionics |
| **Apache and Alligator** (potemkinvillager) | As the Hind's; the Alligator has one gearbox for both rotors, and no tail drive |
| **C-130 Hercules and C-295** (potemkinvillager) | Four turboprops on the C-130, two on the C-295; actuators, landing gear, tanks, electrics, hydraulics, avionics |
| **C-17 Globemaster III** (z3nt3) | Four turbofans with a generator each, four hydraulic systems, three landing gear, a tank in each wing, electrics, avionics, and silver for its wiring. Its fuel goes in its tanks, not into its build |
| **A-10 and Su-25** (Close Air Support) | Turbines, landing gear, tanks, generators, hydraulics, avionics, wiring, pylons and the gun; Construction 10 |

All on a shell of steel, plasteel and a few components. **Realistic handling** (Close Air Support page, off to start; restart after)
flies the A-10 and Su-25 at their real speeds.

## Bombs under Combat Extended

**Under Combat Extended, bombs are made from what they weigh**: each starts as an empty steel **bomb case**, then is filled. The fuel and
explosive fills stop short of their real weight on purpose, or they would take far too long to make. Without Combat Extended nothing here
changes.

<!-- generated: table cas-bombs -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Made from column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Bomb | Made from |
| --- | --- |
| Mk. 82 (227 kg) | 1 Mk. 82 bomb case, 20 FSX, 300 chemfuel, 2 components |
| Mk. 84 incendiary | 1 Mk. 84 bomb case, 5 incendiary bomb fills, 2 components |
| Mk. 84 EMP | 1 Mk. 84 bomb case, 8 EMP bomb coil packs, 12 components |
| Mk. 84 smoke | 1 Mk. 84 bomb case, 8 smoke bomb fills, 1 component |
| Mk. 84 poison gas (Biotech) | 1 Mk. 84 bomb case, 8 tox bomb fills, 1 component |
<!-- end generated -->

### Bomb cases and fills

<!-- generated: table bomb-parts -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Made from column, the Work, skill column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Item | Made from | Work, skill | Where |
| --- | --- | --- | --- |
| **Mk. 82 bomb case** (also the FAB-250 and RBK-250) | 280 steel | 1,000, Crafting 6 | Machining table; rotary forger (DMS - Expedition); automated machining bay (VFE Factory) |
| **Mk. 84 bomb case** (all four Mk. 84s) | 956 steel | 3,000, Crafting 7 | As the Mk. 82's |
| Incendiary bomb fill | 20 prometheum, 300 chemfuel | 500, Crafting 5; after IEDs | Machining table; DMS ammunition fabricator |
| EMP bomb coil pack | 105 steel | 500, Crafting 5; after microelectronics | As above |
| Smoke bomb fill | 95 steel, 125 chemfuel | 500, Crafting 5; after smokepop belt | As above |
| Tox bomb fill (Biotech) | 9 toxic wastepacks | 500, Crafting 5; after tox gas | As above |
<!-- end generated -->

- **Cases stack to 4**, so a hopper slot holds four; **allow them in bay hoppers** that took heavy castings. They have no research of
  their own and can be smelted back to steel.
- **A fill in its own short bill** means three hauls a bomb instead of fourteen or more, so the ammunition fabricator, which drops its
  load when a haul is interrupted, finishes them.

### The other aircraft's bombs, missiles and pods

**Their real weight, made from what they are made of, worth what a Mk. 82 is for their size.**

<!-- generated: table other-munitions -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Weighs column, the Made from column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Weapon | Weighs | Made from |
| --- | --- | --- |
| FAB-250 (Su-25) | 250 kg | 1 Mk. 82 bomb case, 20 steel, 23 FSX, 350 chemfuel, 2 components |
| RBK-250 cluster bomb (Su-25) | 273 kg | 1 Mk. 82 bomb case, 8 FSX, 115 chemfuel, 6 components |
| CBU-87 cluster bomb (A-10) | 430 kg | 600 steel, 12 FSX, 185 chemfuel, 10 components |
| 9M114 Shturm (Hind) | 46.5 kg | 40 steel, 8 FSX, 40 chemfuel, 8 components; no seeker: radio-guided |
| 9K121 Vikhr (Alligator) | 59 kg | 50 steel, 12 FSX, 50 chemfuel, 8 components; no seeker: rides a laser beam |
| AGM-114 Hellfire (Mongoose, Apache) | 45 kg | 1 missile seeker head, 40 steel, 10 FSX, 50 chemfuel, 6 components |
| AGM-88 HARM (Prowler) | 360 kg | 1 missile seeker head, 140 steel, 15 FSX, 150 chemfuel, 10 components, 1 advanced component |
| AN/ALQ-99 jamming pod (Prowler) | 431 kg | 80 steel, 20 gold, 10 components, 2 advanced components |
<!-- end generated -->

- **The missile seeker head**: 10 steel, 2 components and 1 advanced component, Crafting 8, after **Microelectronics**, at the
  machining table or fabrication bench (and the Expedition's precise fabrication center).
- **A colonist carries one at a time**, and on a vehicle or caravan they weigh what they really do.
- **With The Dead Man's Switch**, the bombs and missiles are bills at the ammunition stamping machine, and the pod at the precise
  fabrication center.

## Bombs and rockets at the ammunition fabricator

**With The Dead Man's Switch and Combat Extended, all five bombs and the three kinds of 57 mm rocket** (the Harrier's, Hind's and
Mongoose's) are bills at its **ammunition fabricator** too, for half the machining table's work, with no colonist standing at the
machine. It draws 1,000 W running.

- **A colonist still loads it and collects the result**: Crafting's "Operate Machine", with the bill's skill (6 for a Mk. 82, 7 for a
  Mk. 84, 4 for rockets).
- **Finished items drop beside the machine**, whatever the bill's storage setting says.
- **Interrupting the loading drops what was brought** beside the machine; nothing is lost, but **keep your chemfuel close**.

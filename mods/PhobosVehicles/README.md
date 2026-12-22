# D'thorga Vehicles

![A drill rig truck with its mast up and a bulk tanker on a ridge at dusk, a colonist reading a sheet beside them](About/Preview.png)

Vehicles that keep running only while they are looked after. It adds working vehicles of its own, the **Talus** tipper truck,
**Ullage** bulk tanker, **Kelly** drill rig, **Fossor** excavator, **Datum** survey truck, **Busbar** generator set and **Fathom** seabed crawler, with
the **Pintle** trailers, the **Billy** field kitchen, the **V-22 Osprey** tiltrotor and the **C-27J Spartan** transport, and gives
the vehicles of other mods you already drive the systems that match what they really are, on top of the general systems D'thorga
Framework gives every vehicle.

One of House D'thorga's mods (also spelt dthorga). **How to play it is in the player guide**: [working
vehicles](../../docs/player-guide/working-vehicles.md) and [submarines](../../docs/player-guide/submarines.md).

Version 0.172.0, built 22 December 2026 for House D'thorga. **Seen working in game:** the survey truck and its boom (owner,
9 November 2026), the Busbar's size and look (owner, 13 November 2026), the tanker's electric pump, its upgrade tree and its load
counting as weight, the Talus gathering by itself, a truck with nobody aboard calling for a driver, the trucks' upgrade trees, and
the fuel bowser and flatbed sitting on their drawbars.

## Read this first (gotchas)

- **Seen working in game.** Besides the survey truck and the Busbar's size and look, the owner has passed the tanker's electric
  pump, its upgrade tree and its load counting as weight, the Talus gathering by itself, a truck with nobody aboard calling for a
  driver, the trucks' upgrade trees, and the fuel bowser and flatbed sitting on their drawbars. The list, with dates and what
  passed only in part, is on the guide's [Tested in game](../../docs/player-guide/tested-in-game.md#working-vehicles) page.
- **Needs Vehicle Framework and D'thorga Framework 0.169.0 or later.** Load it after both; its About file asks for that order, so
  RimSort sorts it for you. Vanilla Expanded Framework is optional: it brings the garages.
- **RimWorld 1.7 only.**
- **Settings to decide before a colony**, all D'thorga Framework's: **Parts for building** (needs a restart), and **The Lightning
  runs on batteries** (off: it runs on chemfuel; needs a restart). Where RimThunder or Vanilla Vehicles Expanded is installed, our
  vehicles ask for their parts unless you choose our own.
- **Safe to add to a running colony.**
- **Safe to remove only once none of our own vehicles is left.** Scrap every tipper, tanker, drill rig, survey truck, generator
  set, seabed crawler, trailer and Osprey, or they go with the mod. **Pack up a set-up generator set first**, or its cable end is
  left behind; **take every vehicle out of every garage**; and **empty and deconstruct every bulk bunker and loading chute**, or
  their goods are left on the ground. Other mods' vehicles go back to the general systems. Every mod's steps are in [Removing a
  mod](../../docs/player-guide/getting-started.md#removing-a-mod).
- **To set up, someone must be aboard and the engine running**; a vehicle that is set up cannot drive until you press **Pack up**.
  **If its engine stops, the work stops** until someone aboard starts it again.
- **A trailer is set up and packed up by a colonist with construction work**, and **a set-up trailer cannot be hitched**. **The
  water bowser and the shower trailer exist only with Dubs Bad Hygiene** (not in its lite mode), and the paste bowser only with
  Vanilla Nutrient Paste Expanded.
- **Heavy trucks with air brakes must idle a few minutes** after standing for hours before they will drive; the move order says
  so.
- **The five service trucks are armoured like real civilian trucks**, thin sheet metal that stops nothing aimed at it: **rifle
  fire hurts them more without Combat Extended than it used to.** Armour kits help, but **a kit's weight is carried as cargo**, so
  the engine works harder, and on the Talus it takes cargo room.
- **Haulers fill a bulk bunker with chunks lying about the map**, as any stockpile that takes chunks: lower its priority or untick
  chunks to keep room for a truck. **A loading chute starts set to take nothing**: tick what it should load.
- **The Talus never gathers from storage, nor anything forbidden: forbid what you want left.**
- **A laden helicopter or pod may refuse to lift off** on a hot day or with engines out; the launch button says why. A D'thorga
  Framework setting can allow it at a cost to the engine, or only warn.
- **The dry dock is built in four stages and walled by you**: the basin, its floor, the gate and its pumps, then a wall down both
  sides and across the head. **It will not flood while anyone, or anything that would sink, is on its floor**. **Drain every dock
  before removing this mod**: the vehicle systems' removal button in D'thorga Framework's settings does it. Once removed, the
  game lays soil where the basin and dock floor were, with one line about it in its log. How it works is on the
  guide's [harbour](../../docs/player-guide/harbour.md#the-dry-dock) page.
- **The Fathom seabed crawler is set aside for now**: off the build menu, its research tab shown only in a colony that has already
  researched some of it. A boat already built keeps working.
- **Every upgrade picture's place on its vehicle is a first placement**, to be adjusted once seen in game. The loading chute's
  picture is a stand-in.

## What it adds

How each vehicle works, its buttons, upgrades and armour, are in the player guide: [Working
vehicles](../../docs/player-guide/working-vehicles.md) is the front page, with a page for each kind of vehicle, and
[Camping](../../docs/player-guide/camping.md) covers life on the road.

| Vehicle | Size (cells) | What it does |
| --- | --- | --- |
| [Datum survey truck](../../docs/player-guide/ore-trucks.md#datum-survey-truck) | 3 x 7 | Finds ore anywhere you can drive, ten times quicker than the game's scanner for a first find |
| [Kelly drill rig](../../docs/player-guide/ore-trucks.md#kelly-drill-rig) | 3 x 10 | Drills a found deposit at ten to thirty times a deep drill |
| [Talus tipper truck](../../docs/player-guide/ore-trucks.md#talus-tipper-truck) | 3 x 8 | Hauls 2,400 kg and tips it in one go; with its loading grab it gathers what you choose and delivers it to storage you mark |
| [Fossor excavator](../../docs/player-guide/excavator.md) | 3 x 4 | Digs graves and dock basins, quarries rock and knocks down walls, many times faster than shovels, loading a truck beside it |
| [Ullage bulk tanker](../../docs/player-guide/bulk-tanker.md) | 3 x 10 | Carries and pumps fluids and gases, and buys them in bulk at settlements |
| [Busbar generator set](../../docs/player-guide/generator-set.md) | 3 x 8 | A 2,000 W power station you can drive away; a hybrid with its battery buffer |
| [Fathom seabed crawler](../../docs/player-guide/submarines.md) | 4 x 9 | A small research submarine; set aside for now |
| [Pintle flatbed trailer](../../docs/player-guide/trailers.md#pintle-flatbed-trailer) | 3 x 7 | 5,000 kg of cargo behind any land vehicle |
| [Pintle water, fuel and paste bowsers](../../docs/player-guide/trailers.md#pintle-bowsers) | 3 x 8 | 2,500 litres of water, chemfuel or nutrient paste, left at a camp |
| [Billy field kitchen](../../docs/player-guide/field-kitchen.md) | 3 x 8 | A kitchen tent at camp; cooks in a resting caravan |
| [Pintle shower trailer](../../docs/player-guide/trailers.md#pintle-shower-trailer) | 3 x 8 | Showers and toilets at camp |
| [V-22 Osprey](../../docs/player-guide/osprey-and-spartan.md#v-22-osprey) | 5 x 9 | A tiltrotor with two pilots, a crew chief and 24 seats: lifts off like a helicopter, crosses the world like an aeroplane |
| [C-27J Spartan](../../docs/player-guide/osprey-and-spartan.md#c-27j-spartan) | 5 x 11 | A turboprop transport from rough strips: 40 seats or one small vehicle, and parachute drops |
| [X-1 submarine test hull](../../docs/player-guide/submarines.md#the-x-1-test-hull) | 4 x 9 | Dev mode only, for trying out diving; cannot be built |

- **[The harbour](../../docs/player-guide/harbour.md)**: a harbour board that reads the sea and warns of gales, and mooring posts that
  hold a boat stopped on their berth, both on the **motor pool** tab. Steel bollards bring the colony's power, water and fuel out to her.
- **Each vehicle has its own research on the D'thorga tab**, after **vehicle parts**, and is built from parts in the Architect's
  **motor pool** tab. Its upgrades need the research they name, and cost what D'thorga Framework's fittings and tunes do.
- **The bulk bunker and the loading chute** (motor pool tab, after the tipper's research), for trucks to tip into and load from.
- **The remote control kit's antenna on the five service trucks**, with D'thorga Signals and Society: the kit is a fitting from the
  vehicle workshop, and a colonist at a radio station drives the truck with nobody aboard ([the guide](../../docs/player-guide/convoys-and-remote.md#driven-from-a-station)).
- **A gun ring for the Talus, Kelly, Ullage and Busbar**: a gunner's seat on the cab roof and a 7.62 mm, .50 or 40 mm gun on it,
  with a gun shield ([the guide](../../docs/player-guide/truck-armour.md)).
- **A remote weapon station for the Talus and Busbar**, on the gun ring: a .50 on a powered roof mount, fired with nobody aboard, only while a radio
  station watches through its camera, or by itself with D'thorga Framework's setting **Remote guns fire on their own**; without the
  Signals and Society, only with that setting ([the guide](../../docs/player-guide/truck-armour.md)).
- **Other mods' vehicles get their real counterparts' systems and figures**: air brakes on the Big Rig and HEMTT, gas turbines on
  the aircraft and helicopters, real engines and weights on military vehicles, boilers on steam locomotives, cargo hooks on
  helicopters, climate control on modern vehicles. The full list is [below](#other-mods-vehicles); every figure's source is written beside it in the
  loadout files under `Mods/`.
- **Sounds**: every vehicle here has its own engine, doors and work sounds, under D'thorga Framework's **D'thorga sounds volume**.
  The sounds and pictures were made with generative AI and picked by the owner ([how the sounds were
  made](../../docs/development/sound-generation.md)).

## Other mods' vehicles

D'thorga Vehicles gives other mods' vehicles the systems and figures their real counterparts have, so each climbs, labours and
bogs like itself. Every other vehicle gets D'thorga Framework's general systems ([vehicle
systems](../../docs/player-guide/vehicle-systems.md)).

| Vehicle (mod) | What changes |
| --- | --- |
| Big Rig (VVE - Tier 3), M1075 HEMTT (RimThunder - Roaring Tiger) | Air brakes and an air compressor: idle before driving after a long stand |
| Humvee (HUMVEE) | A 24-volt system from two batteries, with about 60 A of charging |
| M1A2 and M1A2 SEP (RimThunder) | A gas turbine on tracks with no radiator, which burns hard even at idle |
| Harrier (Harrier VTOL) | Its real engine's lift ratings, water injection (a mechanic refills it after a hard hover), its own flight phases and a hover check at its real empty mass. Too heavy to hover onto its pad in the day's heat, it lands on a runway ([aircraft](../../docs/player-guide/aircraft-and-sling-loads.md#before-take-off)). It starts as the day-attack AV-8B: its night sight and radar are kits, and the Pegasus 11-61 a fitting. A Harrier built before keeps both, fitted free |
| A-10 Warthog and Su-25 Frogfoot (Close Air Support) | Their real twin engines: lose one and the other carries the load, running hot, and the A-10 has an emergency rating for it. They start as their early versions: the A-10A with basic navigation, the first Su-25 with its R-95Sh engines and 128 flares. Fittings bring them up: navigation, autopilot and night sight (any aircraft's kits), the Su-25's R-195 engines and extra dispensers, and the A-10's uprated engines, which were offered but never fielded. **Both engines are changed together**, and the gain starts once both are in. In the air over a map they dodge some of the fire aimed at them, the faster Su-25 more than the A-10, and **Chaff and flares** dodges more for a few seconds. Climate control. |
| UH-60M Black Hawk (UH-60M Black Hawk) | Its two real turboshafts through a rotor drive, its lift checked before launch, a ten-minute rating and a one-engine-out rating, fly-by-wire controls on hydraulics, full navigation, a warning receiver and 60 flare cartridges. A cargo hook rated at 4,082 kg. Its own interior, airdrops and EVAC hoist are its author's, so it takes no rescue hoist, fast-rope bar or litter kit of ours. |
| Chinook and Caracal (Transport Helicopters: Chinook & Caracal) | Two real turboshafts through a rotor drive: lose one and the other carries the load on its one-engine-out rating and runs hot. Full navigation, an autopilot and a warning receiver; chaff and flare cartridges for other mods' air defence come with their own **Self-Protection Suite** upgrade (Chinook 120, Caracal 60). Each takes our cargo hook for lifting vehicles, rated at 11,793 kg on the Chinook and 4,750 kg on the Caracal. **Whose cargo hook and whose searchlight it carries are two settings** (D'thorga Framework's aircraft page): ours only by default, or their author's (a cargo-net hook; a searchlight the co-pilot aims), or both; each takes effect at the next start. Its own hoist, fast rope, medevac cabin and flares are its author's, so it takes no rescue hoist, fast-rope bar or litter kit of ours. |
| Griffon (Transport Helicopters: Chinook, Caracal & Griffon) | Its Twin-Pac as two power sections through a rotor drive: lose one and the other carries the load on its one-engine-out rating. Full navigation, an autopilot and a warning receiver. Its own hook, searchlight, hoist, fast rope and flares stay its author's; none of ours is offered on it. With its flare dispensers fitted, its flares are the one stock our world-map side spends. |
| C-17 Globemaster III (C-17 Globemaster III) | Its four real turbofans, fly-by-wire controls on hydraulics, full navigation, an autopilot, weather radar, a missile warner and 120 flare cartridges. **What its hold carries counts**: a hold full of vehicles makes it climb slowly and burn hard. Lose an engine and it pulls to that side, more for an outer one; each wing's tank feeds the two engines under it, with a cross-feed button. Its own modes, loading, airdrops and sounds are its author's. Built from real parts with D'thorga Patches. |
| C-130 Hercules and C-295 (Transport Aircraft: C-130 Hercules) | Their real turboprops, four and two: lose one and the others carry on. A vehicle in the hold has its real weight and shows on the Hold tab. Their hold, airdrops over a map, weapons and flares stay their author's. With D'thorga Framework's "Other authors' aircraft use D'thorga airdrops" on (off), they can also drop on the world map with packed parachutes |
| Hind (Hind Helicopter Gunship), Mongoose (Mongoose Attack Helicopter) | Two turboshafts: lose one and the other carries the load and runs hot. The Hind takes a cargo hook rated at 2,400 kg; it flies across the map by itself and cannot fly water drop runs. The Mongoose takes no hook |
| Apache and Alligator (Attack Helicopters: AH-64 Apache and Ka-52 Alligator) | Their real twin turboshafts through a rotor drive: lose one and the other carries the load and runs hot. Full navigation, an autopilot, day and night sights, radar and a warning receiver. Their weapons and flares stay their author's; with the flare dispensers fitted, those flares are the one stock our world-map side spends. Neither takes a cargo hook. Climate control. |
| Cherokee (VVE - Tier 3) | Two turboshafts (the Chinook's real T55s), its rotor drive, and its lift checked before launch. A cargo hook rated at 11,800 kg (not with Cherokee Sling active); with a hook it can fly water drops, and its upholstery takes the litter kit |
| Ka-27PS and Mi-38 (RimArrow: Search and Rescue), every variant | Two turboshafts, a rotor drive, hydraulic flight controls and their lift checked before launch. Each takes a cargo hook rated at 5,000 kg, so it can fly water drops, and its cabin fittings take the litter kit. The Ka-27's coaxial rotors need no tail rotor |
| Louie (VVE - Tier 3), Mosquito (VVE) | One turboshaft each, lift checked before launch. The Louie takes a cargo hook rated at 1,814 kg; the Mosquito takes none |
| Frog, Toad (VVE), Goliath (VVE - Tier 3) | Their three or four thrusters are their engines: each one lost takes lift away, and a pod that cannot lift its load will not launch |
| L-ATV (GTek's Vehicles) | 370 hp, the middle of the published figures, Allison six-speed ratios, its real weight, tyres, four-wheel drive and a 740 A alternator |
| MaxxPro (GTek's Vehicles), Humvee, Land Cruiser J70, T-54 and Wiesel (Frontline Workshop), M113, M48H and the "HEMTT" (Roaring Tiger), M10 Booker and M2A3 Bradley (Desert Sabre), the BMP-1 family, both M1A2s | Their real engines' power, weights and gearboxes where published. The "HEMTT" is really the PLS, so it gets the PLS's figures. The BMP-1 mod left the Workshop on 8 November 2026; its figures wait for anyone with a copy |
| Goat DE2 (Trains of the Rim) | Diesel-electric: no gearbox, traction motors that heat when pulling hard, rail wheels, air brakes with a compressor |
| Steam locomotives (Trains of the Rim) | A boiler: hours to raise steam, a water glass, a tender or tanks to refill at a water stop, a fusible plug that melts if the water runs low. The Frisco follows the real 4500 class (a 68,000-litre tender), the tank engine the LB&SCR E2 ([special engines](../../docs/player-guide/vehicle-systems.md#special-engines)) |
| Lightning (VVE - Tier 3) | Can run on batteries: turn on **The Lightning runs on batteries** in D'thorga Framework's settings and restart. It then charges parked over a powered conduit from the grid's stored energy (about five batteries' worth for a full charge) instead of taking chemfuel |
| Vanilla Vehicles Expanded's vehicles | Real weights: bikes lighter, tanks far heavier, so cargo matters on a tank and hardly at all on a bike. Change any weight under Vehicle Framework's "Empty mass" |
| L-ATV, MaxxPro, M1A2 SEP, M10 Booker, Harrier, A-10, Su-25, Mongoose, Goat shunter, and VVE - Tier 3's vehicles except the Springbok and the Louie | Climate control: the cab holds near 21 °C by itself |
| Dirtbike, Charley and Dinghy (VVE) | Open: they shelter nobody, and the crew feels the weather. Every other vehicle here has a closed cab with a heater and an air conditioner |

Where each figure comes from is written beside it in the mod's own files: Oshkosh's and Allison's published figures for the L-ATV, a
US Army maintenance manual for the HEMTT's air brakes, All-Aero's Pegasus ratings and the Pima Air and Space Museum's empty mass for
the Harrier, and others ([the real figures record](../../docs/development/vehicle-real-figures-design.md)).

## Settings

This mod has no settings of its own. Its vehicles use **D'thorga Framework's** vehicle settings, among them:

| Setting (D'thorga Framework) | Starts as | What it does here |
| --- | --- | --- |
| Parts for building | Other mods' parts where installed | Which parts our vehicles ask for. Needs a restart |
| Time to fit and tune / Materials to fit and tune | Standard / Standard | What every upgrade on our vehicles costs |
| Flammable tank loads explode | On | Off, a destroyed tank only spills its load |
| A tank needs upgrades for compartments | On | Off, every liquid tank has its compartments free |
| Fuel thickens in deep cold | Off | On, chemfuel and deepchem pump slowly in deep cold |
| Power points have the larger socket | Off | Changes only the picture of the drill rig's and survey truck's power point |
| Vehicles without the drivetrain model can tow | Off | Lets them pull a Pintle trailer |
| When an aircraft is too heavy or too hot to lift off, hover onto its pad or land at a journey's end | Refuse it: use the runway, or lighten it | Allow it at a cost to the engine, or warn only |
| The Lightning runs on batteries | Off | The Lightning charges from the grid instead of taking chemfuel. Needs a restart |
| D'thorga sounds volume | 100% | Every sound here, down to silent |

Every other vehicle setting is in [D'thorga Framework's README](../PhobosFramework/README.md#settings).

## More

- The player guide: [working vehicles](../../docs/player-guide/working-vehicles.md), [camping](../../docs/player-guide/camping.md)
  and [submarines](../../docs/player-guide/submarines.md), and [what is tested in game](../../docs/player-guide/tested-in-game.md#working-vehicles).
- [The changelog](CHANGELOG.md): what changed in each version, with each version's checks.
- [For modders](../../docs/modding/vehicles.md): loadouts for your own vehicles, and where the designs are.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of
Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

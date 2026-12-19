# The vehicle workshop

Where your vehicles' parts and kits are made, and how a vehicle is fitted out: fittings, families, tunes, grades and our
buildings' own upgrades. It works on **every Vehicle Framework vehicle from any mod** that has a loadout, with D'thorga Framework.
What wears out and when a service is due is in [vehicle systems](vehicle-systems.md); replacing a destroyed part is in [damage and
repairs](vehicle-damage-and-repairs.md); parks, the service yard and trips to the dyno bay are in [vehicles on the
road](vehicles-on-the-road.md). [Back to the guide](README.md).

![Inside a vehicle workshop at dusk: a truck under the lamps, a mechanic at the bench, tyres and shelves](banners/vehicle-workshop.png)

## Read this first

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#the-vehicle-workshop), for this chapter.
1. **Build a vehicle parts bench early**: research **vehicle parts**, then find it in the Architect's **D'thorga** tab, under
   **Motor pool**. Every part, service kit, booster pack and refill of ours is made only there.
2. **Tick Vehicle parts in at least one stockpile or shelf.** Kits and parts have a storage category of their own, and stockpiles
   made before you installed the mod do not take it by themselves. Without one, "Do until you have X" counts nothing and the bench
   keeps making more than you asked for.
3. **The bench works its bills from the top.** Move the part you need most to the top of the list.
4. **Tunes, changes of grade and the two heavy overhauls need a powered dyno bay within 5 cells** (research **vehicle tuning**). A
   replacement part fitted there goes in at 60% health instead of 25%.
5. **Fitting is real work**: materials are brought, a mechanic works for hours, and demanding work needs a minimum Construction
   skill. **Each part takes one fitting, and a fitting is lost if its part is destroyed.**
   Once the part is whole again, the fitting is ordered again by itself; cancel it on the Fittings tab.
6. **In Fittings and tunes, every row is a part, not a fitting.** The route kit is under **sensor bar**, the remote control kit under
   **control radio bay**, the house battery under **house battery tray**. [Which part takes which fitting](#which-part-takes-which-fitting)
   lists them all.

## The workshop buildings

![The vehicle parts bench, the dyno bay, the inspection pit and the depot bay](images/vehicle-workshop.png)

All of them, the fuel pump and the service yard's tool too, are in the Architect's **D'thorga** tab, under **Motor pool**.

<!-- generated: table workshop-buildings -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Building | Research | What it is for |
| --- | --- | --- |
| **Vehicle parts bench** | Vehicle parts | Makes our engines, transmissions, kits, sets and booster packs; recharges booster packs |
| **Inspection pit** | Vehicle parts | Speeds the parts bench, which also takes tool cabinets and whatever else a machining table takes |
| **Dyno bay** | Vehicle tuning | **Diagnose**; tunes, changes of grade and heavy overhauls; better-fitted replacement parts |
| **Depot bay** | Vehicle depots | A home for one vehicle: it refuels there, and mechanics work faster on it |
| **Fuel pump** | Vehicle depots | Beside a service yard, fills the yard's vehicles with chemfuel |
<!-- end generated -->

**The dyno bay:**

- **Diagnose**: a report with every part, tune, reading and fault, the vehicle's tinted picture and, in Operator and Engineer
  display modes, a graph of its last day.
- **Needed for tunes and changes of grade on a working part**, and for the two **heavy overhauls**: machining a badly warped
  cylinder head, and a turbine's hot-section overhaul. The vehicle must be **within 5 cells, and the bay powered**.
- **Replacement parts fitted here go in at 60% health** instead of 25%.
- Select it for **Vehicles in reach**.
- With a second roller set (an upgrade, below) it takes two vehicles at once from its service yard's line.

**The depot bay:**

- Press **Assign vehicle** on the bay, then **Go to bay** on the vehicle (it needs a driver aboard).
- **On the pad it refuels by itself** (chemfuel, while the bay has power), from a chemfuel pipe touching the bay or from what
  haulers bring, and **mechanics need 70% of the usual work**.
- The vehicle moves when you tell it to, when it comes home from a dyno bay, or, **with Vehicles at Work**, when a colonist parks
  it: a vehicle switched on there for trips or hauling is brought home to its bay instead of a parking lot.

**The fuel pump:** beside a **service yard**, it fills the yard's vehicles with chemfuel one at a time, the emptiest first.
Haulers fill its tank. Its **charging cable** upgrade charges electric vehicles too. The yard itself is in [vehicles on the
road](fleet-and-yard.md#the-service-yard).

## Building upgrades

Some of our buildings take upgrades. **Select one and press Upgrades.** The window lists each upgrade
with what it does, what it costs and needs, and a **Fit** button that says why when it cannot be pressed. Builders bring the
materials and fit it under **Construction**. **Take off** gives back about half the materials; **Cancel the work** puts down
whatever was brought.

**A building that can be packed up keeps its fitted upgrades**, and weighs them too: its information card lists them
under Mass. **Packing one up while an upgrade is being fitted cancels that work** and leaves what was brought on the ground.

<!-- generated: table yard-building-upgrades -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Needs column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Building | Upgrade | Needs | What it does |
| --- | --- | --- | --- |
| Fuel pump | **Charging cable** | Electricity | Charges the yard's electric vehicles from the colony's power, one at a time, the flattest first |
| Dyno bay | **Second roller set** | Vehicle tuning | Takes two vehicles at once from its yard's dyno line |
| Depot bay | **Faster pump** | none | Fills its vehicle at 60 an hour, where it fills at 30 |
<!-- end generated -->

The charging cable shows on the pump, and the grid pays for what it gives. D'thorga Signals and Society's desk and antennas use the
same upgrades window: see [radio](radio.md).

## Parts and kits

![Our parts and kits: engine assembly, transmission, turbine assembly, turbine blade set, reduction gearbox, flight computer, hydraulic actuator, electric motor, drivetrain kit, electrical kit, tyre set, brake pad set, engine service kit, hot-section kit, drive belt, jump-start kit, booster pack, sling set and fire bucket](images/vehicle-parts-and-kits.png)

Everything here is made at the vehicle parts bench.

| Part or kit | What it is for |
| --- | --- |
| **Engine assembly** | Replaces a destroyed piston engine; builds vehicles |
| **Turbine assembly** | Replaces a destroyed gas turbine; built round a **turbine blade set** |
| **Transmission** | Replaces a destroyed transmission |
| **Reduction gearbox** | Replaces a helicopter's destroyed rotor gearbox |
| **Flight computer** | Replaces an aircraft's destroyed flight-control channel or avionics bay |
| **Hydraulic actuator** | Replaces a destroyed hydraulic ram, or an aircraft's servos |
| **Electric motor** | Replaces a destroyed traction motor, or a generator truck's generator |
| **Drivetrain kit**, **electrical kit** | Build a vehicle's running gear and electrics |
| **Tyre set**, **track set**, **brake pad set**, **clutch kit** | Services: new tyres; new track pins; new pads for one axle; a new clutch |
| **Engine service kit**, **drive belt** | Services: the engine's oil, filter and belt |
| **Hot-section kit** | A turbine's hot-section overhaul, at a dyno bay |
| **Jump-start kit**, **booster pack** | Starting a flat vehicle (see [jump-starting](vehicle-systems.md#jump-starting)) |
| **Vehicle extinguisher**, **extinguisher refill** | Fighting a fire on a vehicle (after **Firefoam**) |
| **Sling set**, **fire bucket** | A helicopter's sling loads and water drops |
| **Countermeasure cartridges** | Chaff and flares for aircraft (after the turbines research) |

**Our vehicles and the depot bay are built from parts by role** (an engine, a fuel tank, tyres and so on). Where an installed mod
makes a part that suits (RimThunder, Vanilla Vehicles Expanded), a build asks for theirs; otherwise ours. **Parts for building**
in the settings changes that, after a restart.

### Making parts

- **Bills run from the top.** The parts bench works its bills in order, top to bottom. A bill low in the list may wait a long time
  while the ones above keep the bench busy. **Move the part you need most to the top.**
- **Give the parts somewhere to go.** Kits and parts go in a storage category of their own, **Vehicle parts**. Stockpiles you made
  before installing don't accept new categories by themselves, so **tick Vehicle parts in at least one stockpile or shelf**. "Do
  until you have X" only counts parts in storage, so without one the bench keeps making more than you asked for.
- **Keep materials close.** A stockpile of steel and components beside the bench saves a long walk for every part.
- **An inspection pit** linked to the bench speeds its work by 15%; its placing shows the link.

## Fittings, tunes and grades

![Fittings, tunes and grades: uprated radiator, oil cooler, turbocharger, heavy-duty alternator, deep-cycle battery, heavy-duty springs, road tyres, block heater, cargo hook, the economy, stock and power tunes, the tall, stock and short final drives, and the salvaged and heavy-duty grades](images/fittings-and-tunes.png)

**Open Fittings and tunes** from the vehicle's Dashboard, from a right-click with a colonist selected, or from the button a
vehicle shows while a dyno bay is in reach. **Rest the mouse on any choice** to see what it would change ("engine power up, fuel
burned up" in Plain mode). Its details stay in the strip at the foot of the window until you rest on another choice, so you can
move down and scroll them.

### Fittings

**A fitting goes on one part. An engine, a battery and every other part take one fitting each**, so choose: a snorkel or a
heavy-duty air filter, a deep-cycle battery or a battery warmer. **A fitting is lost if its part is destroyed**, and ordered again once the
part is whole.

| Fitting | Goes on | What it does |
| --- | --- | --- |
| **Uprated radiator** | Radiator | The engine sheds heat faster, so it is slower to boil on a long pull |
| **Oil cooler** | Engine | Cooler oil burns away more slowly, so the engine goes further between services |
| **Turbocharger** | Engine | More power, more heat and more fuel; holds its power in high country; adds a **Boost** tune. It becomes a part of its own, with a row on the Health tab and a card on the Systems tab |
| **Heavy-duty alternator** | Alternator | The battery charges faster, and heavy electrical loads are easier to carry |
| **Deep-cycle battery** | Battery | Holds more charge, so the vehicle runs its loads longer with the engine off |
| **Block heater** | Engine | Parked beside power, engine off, it stays warm: an easy cold start, less wear, a warm cab at once. The grid pays: 750 W while it heats |
| **Heavy-duty springs** | Each axle | Carries a bigger load, for a harder, slightly slower ride |
| **Road tyres** | Each axle | Quicker on the move, and wear out sooner |
| **Snorkel** | Engine | A light vehicle can cross a river without drawing water into its engine |
| **Heavy-duty air filter** | Engine | In deserts and sandstorms the engine keeps its power far longer between services |
| **Heavy-duty brakes** | Each axle | Wear slower; on a descent they warm more slowly and cool faster |
| **Exhaust brake** | A diesel engine | Holds the vehicle back on a long descent with about half the engine's power |
| **Transmission cooler** | Transmission | A cooler gearbox when hauling heavy in the heat |
| **Gear-reduction starter** | Starter | A cold engine starts on a tired battery, and each start takes less from it |
| **Cab insulation** | Cab | The cab holds its warmth or cool far longer, and the night heater burns less |
| **Fuel heater** | Fuel pump | Keeps fuel thin while it has power, until the battery is down to its start; only matters with **Fuel thickens in deep cold** on |
| **Battery warmer** | Battery | Parked beside a powered grid, the battery stays above freezing. The grid pays: 80 W below 5 °C |
| **Cargo hook** | A helicopter's hook mount | Lifts a vehicle on a sling |
| **Fast-rope bar**, **rescue hoist** | The Osprey | See [the Osprey](osprey-and-spartan.md#v-22-osprey) |
| **Cabin oxygen** | An aircraft's oxygen panel | Oxygen for everyone aboard while the engine runs |
| **Litter kit** | An aircraft's cabin, or the Humvee, MaxxPro, M113, Land Cruiser J70 or Wiesel, which had ambulance versions | Up to 4 casualties lying down: see [aircraft](air-drops-and-rescue.md#an-air-ambulance) |
| **Navigation set**, **autopilot**, **night sight**, **radar**, **weather radar** | An aircraft | Avionics it lacks: see [aircraft](aircraft-and-sling-loads.md#avionics) |
| **Early-warning dome** | A big transport aircraft (the C-17, the C-27J) | A radar that sees far all round: see [aircraft](aircraft-and-sling-loads.md#avionics) |
| **Weather mast** (with D'thorga Weather) | Any land vehicle or boat | Wherever the vehicle stands, it is that place's barometer: see [the weather](weather.md#setting-it-up) |
| **Ground surveillance mast** | A land vehicle of 3 t or more | A radar on a 15 m mast, raised whenever the vehicle halts with it switched on: it sees aircraft low over the hills and convoys and caravans moving over the land around, on its own radar scope. On the move the mast folds and it sees nothing. Made at the parts bench, fitted from its part |
| **Optionally piloted kit** | An aircraft with the autopilot | Flies its round with nobody aboard: see [an aircraft's round](convoys-and-remote.md#an-aircrafts-round) |
| **Vehicle extinguisher** | Any vehicle | Three charges against a fire on it; taken off, the kit keeps the charges it has left |

- **Wheels are grouped into axles**; a choice on an axle is ordered for each of its wheels. **Tyres, heavy-duty springs and
  heavy-duty brakes go on both wheels of an axle together**, even when ordered from one wheel's own menu, and an axle gains
  nothing until both are done (each wheel has its own brake).
- **New tyres renew the tread**: each wheel fitted takes away its share of the wear.
- **Cab insulation** needs a vehicle with a cab part.
- **A twin-engined aircraft's new engines are a matched pair**: ordering them on one engine orders both,
  one new engine and one job each, and nothing changes in flight until both are in, so the aircraft never flies with one engine
  stronger than the other. Cancelling or taking them off does both too.
- **Other mods' vehicles keep their own upgrades and costs**; our fittings go on any vehicle with a loadout.

### Which part takes which fitting

**Look for the part, not the fitting.** The window lists a vehicle's parts, and each part's choices sit on its row. Where two
fittings share a part (a fridge bay takes one fridge; a control radio bay takes the remote control kit or the mech control link),
**only one fits at a time**. A vehicle without the part is never offered the fitting. **A fitting you cannot order yet still shows**,
greyed, with the reason (research not done, the part destroyed). Parts of **other mods' vehicles keep that mod's names**: an
"Engine", a "Gearbox", a "generator" for the alternator.

#### Keeping it running

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **Uprated radiator** | radiator | [Fittings](#fittings) |
| **Oil cooler**, **turbocharger**, **block heater**, **heavy-duty air filter**, **snorkel**, **exhaust brake** | engine (one of them per engine) | [Fittings](#fittings) |
| **Heavy-duty alternator** | alternator (the Busbar's is its **auxiliary generator**) | [Fittings](#fittings) |
| **Deep-cycle battery**, **battery warmer** | battery (one of the two) | [Batteries](vehicle-systems.md#batteries-and-charging) |
| **Gear-reduction starter** | starter motor | [Cold starts](vehicle-systems.md#cold-starts) |
| **Fuel heater** | fuel pump | [Fittings](#fittings) |
| **Transmission cooler** | transmission or gearbox (none on the Busbar, which drives through electric motors) | [Fittings](#fittings) |
| **Road tyres**, **all-terrain tyres**, **heavy-duty springs** | each wheel, ordered an axle at a time (one of them per axle) | [Fittings](#fittings) |
| **Heavy-duty brakes** | each wheel's brake | [Fittings](#fittings) |

#### Living aboard

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **House battery**, **lithium house battery** | house battery tray | [Camp accessories](camping.md#camp-accessories-fridge-house-battery-and-power-outlet) |
| **Vehicle solar panel** | solar panel mount | [Camp accessories](camping.md#camp-accessories-fridge-house-battery-and-power-outlet) |
| **Power outlet** | outlet panel | [Camp accessories](camping.md#camp-accessories-fridge-house-battery-and-power-outlet) |
| **Radioisotope generator cradle** | radioisotope cradle mount (road vehicles) | [Radioisotope generators](getting-started.md#radioisotope-generators) |
| **12-volt fridge** | fridge bay | [Camp accessories](camping.md#camp-accessories-fridge-house-battery-and-power-outlet) |
| **Crew water tank** | water tank bay | [Food and water](camping.md#food-and-water-on-the-road) |
| **Cab reading light** | cab light mount | [Camping](camping.md) |
| **Cab stereo** | stereo slot (civilian land vehicles) | [Camping](camping.md) |
| **Cab insulation** | cab (on other mods' vehicles, the cab, roof or upholstery) | [Fittings](#fittings) |
| **Cab bunk**, **cab bunk with sleep accelerator** | sleeper berth (civilian wheeled vehicles of 3,500 kg or more) | [Cab bunks](camping.md#sleeping-on-the-road-cab-bunks-and-driving-through-the-night) |
| **Work lamps** | lamp bracket | [In the dark](vehicles-on-the-road.md#ground-and-grip) |

#### Camping

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **Roof tent** | roof mount (civilian land vehicles) | [Camping](camping.md#camping-awning-roof-tent-and-swags) |
| **Awning**, **side fly**, **walled awning** | side rail | [Camping](camping.md#camping-awning-roof-tent-and-swags) |
| **Rear tent** | roof mount or side rail | [Camping](camping.md#camping-awning-roof-tent-and-swags) |
| **Deck tent, light**, **deck tent, roomy** | roof mount, on a flat-deck vehicle | [Camping](camping.md#camping-awning-roof-tent-and-swags) |
| **Fold-out camper, compact**, **fold-out camper, roomy** | the camper trailer's tent mount | [Camping](camping.md#camping-awning-roof-tent-and-swags) |
| **Galley** | galley (the C-17, the C-27J and the Trawler) | [Food and water](camping.md#food-and-water-on-the-road) |

#### Range, recovery and fire

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **Auxiliary fuel tank** | auxiliary tank cradle | [Fuel](vehicles-on-the-road.md#fuel-and-what-the-engine-drives) |
| **Recovery winch** | winch mount | [Recovering a stuck vehicle](vehicles-on-the-road.md#recovering-a-stuck-vehicle) |
| **Vehicle extinguisher** | extinguisher bracket | [Fire](vehicle-damage-and-repairs.md#fire) |
| **Engine fire suppression**, **crew fire suppression** | the parts of the same names (armoured and military vehicles) | [Fire](vehicle-damage-and-repairs.md#fire) |

#### Radio (with D'thorga Signals and Society)

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **Dual-band radio**, **marine radio** | voice radio bay | [Convoys](radio-convoys.md#how-far-it-reaches) |
| **Satellite dome**, **flat satellite antenna** | satellite dome mount (land vehicles and boats) | [Satellites on the road](radio-satellites.md#on-the-road) |
| **HF rack set**, **HF mobile set**, **HF compact all-mode set** | HF radio bay | [HF in a vehicle](radio-hf.md#hf-in-a-vehicle) |
| **HF whip**, **motorised HF whip**, **HF halt wire** | HF antenna mount (land vehicles and boats) | [HF in a vehicle](radio-hf.md#hf-in-a-vehicle) |
| **HF wire aerial** | HF aerial mount (aircraft) | [HF in a vehicle](radio-hf.md#hf-in-a-vehicle) |
| **Morse key** | Morse key (Morse key bay on some vehicles) | [Morse](radio-hf.md#morse) |
| **Repeater kit** | repeater bay | [Convoys](radio-convoys.md#how-far-it-reaches) |
| **Slow-scan console** | slow-scan bay (land vehicles) | [The slow-scan console](radio-convoys.md#the-slow-scan-console) |
| **Aviation radio** | aviation radio bay (aircraft) | [Convoys](radio-convoys.md#how-far-it-reaches) |
| **Direction-finding set** | direction finder mount | [Finding who sends](radar.md#finding-who-sends) |

#### Working with nobody aboard

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **Remote control kit** (with D'thorga Signals and Society) | control radio bay | [Driven from a station](convoys-and-remote.md#driven-from-a-station) |
| **Mech control link** (with Biotech) | control radio bay (the same bay: one or the other) | [Mechlinked vehicles](convoys-and-remote.md#mechlinked-vehicles-biotech) |
| **Route kit** | sensor bar (on the cab roof) | [Convoys and loops](convoys-and-remote.md#convoys-and-loops) |
| **Optionally piloted kit** | flight computer bay (an aircraft with the autopilot) | [Convoys and loops](convoys-and-remote.md#convoys-and-loops) |

#### Aircraft and helicopters

| Fitting | Look for the row | Read more |
| --- | --- | --- |
| **Cargo hook** | hook mount (helicopters) | [Aircraft](aircraft-and-sling-loads.md) |
| **Fast-rope bar**, **rescue hoist** | fast-rope bar mount, hoist mount (the Osprey) | [The Osprey](osprey-and-spartan.md#v-22-osprey) |
| **Cabin oxygen** | cabin oxygen panel | [Aircraft](aircraft-and-sling-loads.md) |
| **Litter kit**, **litter kit with vitals monitor** | cabin (aircraft, and the land vehicles in the table above) | [An air ambulance](air-drops-and-rescue.md#an-air-ambulance) |
| **Navigation set** | avionics bay | [Avionics](aircraft-and-sling-loads.md#avionics) |
| **Autopilot** | autopilot servos | [Avionics](aircraft-and-sling-loads.md#avionics) |
| **Night sight** | sensor station | [Avionics](aircraft-and-sling-loads.md#avionics) |
| **Radar**, **weather radar**, **early-warning dome** | radar bay (one of them) | [Avionics](aircraft-and-sling-loads.md#avionics) |
| **Ground surveillance mast** | radar mast mount (land vehicles) | This page, above |
| **Marine radar** | radar scanner mount (boats, never submarines): sees other boats and low aircraft on the boat's radar scope. **Land between hides a boat**: one behind a headland or an island is not seen until you sail round it | This page |
| **VLF receiver**, **VLF receiver and trailed wire** | VLF receiver bay (submarines only): hears home on the long wave while she sails; the trailed wire hears from just under the surface down to 60 m, at a third of her speed or less | This page |
| **Weather mast** | weather mast mount (land vehicles and boats) | [The weather](weather.md#setting-it-up) |
| **Self-protection jamming pod**, **radio jamming pod** | pod pylon | [Avionics](aircraft-and-sling-loads.md#avionics) |
| **Landing lights** | landing lights | [Lights](aircraft-and-sling-loads.md#lights-and-searchlights) |
| **Searchlight** | searchlight turret (helicopters) | [Lights](aircraft-and-sling-loads.md#lights-and-searchlights) |
| **Ferry tank** | ferry tank tie-downs | [Engines and fuel tanks](aircraft-and-sling-loads.md#engines-controls-and-fuel-tanks) |
| **R-195 engine**, **extra flare dispensers** (the Frogfoot); **uprated engines (offered, never fielded)** (the Warthog); **ICAP II suite**, **ICAP III suite** (the Prowler); **Pegasus 11-61 engine** (the Harrier) | that aircraft's engines, dispenser racks or fin-top receivers | [Engines and fuel tanks](aircraft-and-sling-loads.md#engines-controls-and-fuel-tanks) |

### Tunes

Tunes are for **piston engines only**, and need a dyno bay in reach. **Every tune but the stock one needs vehicle tuning research**,
and the low and high boost need **turbines** too; going back to stock never needs any.

| Row | Choice | What it does |
| --- | --- | --- |
| **Engine** | Economy | Leaner and gentler: a little less power, less heat and less fuel |
| | Power | Richer and harder: more power, paid for in heat and fuel |
| **Final drive** | Tall | Lower revs and less strain at a cruise, weaker on a heavy pull |
| | Short | Pulls harder with a heavy load, and tops out sooner |
| **Boost** (with a turbocharger, fitted or built in) | Low | A little less power, and a cooler, gentler engine |
| | High | A tenth more power, paid for in heat and fuel |

Each row also has **stock** (standard boost for the turbocharger): the engine as it was built.

- **A tall final drive cannot make a vehicle faster than it was built to go.**
- **Take the turbocharger off and the boost stops.**

### Looking after a turbocharger

Medium and heavy diesel trucks come with a turbocharger built in; any piston engine can have one fitted. Either way it is a part of
its own: a **turbocharger** row on the Health tab and a **turbocharger** card on the Systems tab, with its **boost** and **turbo heat**.
A vehicle without one shows neither.

- **Keep the oil up.** The turbo runs on the engine's oil, and low oil wears it out within a day of driving, far faster than the engine.
- **Service the air filter in dusty country.** A clogged filter lets grit into the turbo, worst in deserts and sandstorms.
- **High boost wears it about three times as fast as standard**; low boost halves the wear.
- **Let a hard-worked engine idle a little before you switch it off.** Stopping while the turbo reads **hot** wears it a little each time.
- **A worn turbo smokes blue, burns oil and gives less boost**, with a message; a mechanic can mend it. One that **fails** takes back
  the power it gave, holds no power in high country, and needs a new turbocharger from the repairs list.
- **A turbo that fails with the engine running can take 15% of the engine's health.** The setting **A failing turbocharger can damage
  the engine** (vehicle settings, Service section) is on by default.

### Grades

| Grade | What it is like |
| --- | --- |
| **Salvaged** | Cheap, frail and fault-prone; cannot hold a fitting. Salvaged vehicle parts from hulls pay for it |
| **Heavy-duty** | Costs more, takes more punishment and shrugs off faults |

Choose a grade when a part is destroyed, or to refit a working part (a working part needs a dyno bay in reach).

## Families

**Above the parts, Fit all orders a whole family in one go, on every part it suits**. Each piece can
still be fitted on its own below.

| Family | What it fits |
| --- | --- |
| **Cold-weather pack** | Block heaters, a deep-cycle battery, a gear-reduction starter, a fuel heater and cab insulation |
| **All-terrain tyres** | Every wheel: far more grip in mud, sand and snow, a little slower, faster wear |
| **Work lights** | Work lamps on the vehicle's **lamp bracket** |
| **Long range** | An **auxiliary fuel tank** (land vehicles and boats) or a **ferry tank** (aircraft) |
| **Recovery** | A **recovery winch** on the vehicle's winch mount |

- **The cold-weather pack** puts a block heater in every engine, and switches the night heater on. **Ordering it again orders only
  what is missing.** A battery warmer goes on a battery only when you choose it there yourself.
- **Work lamps** light the ground round the vehicle at night while it stands still, so work there goes at daylight pace, drawing
  on the battery. They light by themselves when your people are near, or by their button (see [headlights and work
  lamps](vehicle-systems.md#headlights-and-work-lamps)). The drill rig's and survey truck's own work light upgrade gives them too.
- **Long range**: an auxiliary tank holds half as much fuel again, and a ferry tank three quarters as much again. Either costs
  cargo space, and the range on the world map grows with the fuel aboard. Taking one off drains the extra fuel into containers
  beside the vehicle.
- **Recovery**: how the winch is used is in [vehicles on the road](vehicles-on-the-road.md#recovering-a-stuck-vehicle).
- **On our own trucks** (the tanker, survey truck, drill rig and tipper) the winch shows on the front bumper and the auxiliary
  tank between the wheels; other mods' vehicles keep their own pictures.

## How the work is done

- **Materials are brought, then a mechanic works.** For example, a turbocharger on a 5-tonne vehicle is about 12 hours and 100
  steel and 10 components; a power tune about 10 hours.
- **Bigger vehicles cost more bulk materials** (steel, plasteel, components), but **a part counted in ones, such as a new engine,
  is one whatever the vehicle**.
- **Demanding work needs a minimum Construction skill**; a mechanic below it is told why.
- **Builders bring the supplies for fittings, tunes, repairs and services as well as haulers**, so construction drones such as
  the uca can fetch and fit them on their own, and two people never fetch the same part.
- **What haulers bring is laid out beside the vehicle, not loaded into it**: it takes no cargo room and
  adds no weight, so a jet with a small hold can be refitted, and services and repairs work the same way. The vehicle's inspect
  line lists what is laid out. Supplies already in the hold that the work needs are taken out of it and laid out too. Anything
  beyond what the waiting work needs (an order called off, or something to spare) is set down beside the vehicle.
- **Serious work waits for the dyno bay**: a tune, a change of grade on a working part, or a heavy overhaul ordered away from one
  waits, and says so. Your land vehicles can be taken there by themselves: see [trips to the dyno
  bay](fleet-and-yard.md#trips-to-the-dyno-bay).
- **Our own vehicles' upgrades cost the same way**, under the same three settings: **Time to fit and tune**, **Materials to fit
  and tune** and **Bigger vehicles cost more to fit and tune**. Taking one off refunds a share of what it cost. Other mods'
  upgrades keep their own costs.
- **Several colonists can work on one job at once and share it**: a service, a diagnosis, a repair with supplies, setting up camp
  or a trailer, hitching up or hooking on a sling load, on any vehicle, and an upgrade or an ordinary repair on our own. Two finish
  in about half the time. A survey or drill rig takes the same number of operators. A small vehicle takes 2, a medium one 3 and a large one 4; the setting **Colonists on one vehicle job**
  adds or takes away up to two. Vehicle Framework's own setting for more than one colonist per job must be on (it is by default).
- **An upgrade starts once all its materials are in the vehicle, and builders bring them as well as haulers**, so construction
  drones such as the uca can fetch and fit upgrades on their own.
- **An upgrade waiting for research refuses, and names the project.** In **Fittings and tunes**, a fitting, grade or tune your
  research has not reached shows faded with **Needs research** across its foot; rest the mouse on it for the project's name.

How fittings and upgrades work underneath is in the reference page on [upgrades and
fittings](../development/systems/upgrades-and-fittings.md), and the buildings in [stations, the yard and
depots](../development/systems/stations-yard-and-depots.md).

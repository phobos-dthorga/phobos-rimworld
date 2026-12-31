# Aircraft and sling loads

**Flying with D'thorga Framework: the checks before take-off, what keeps an aircraft up, fuel and height, the world map, carrying on a
sling, and air defence.** It works on **every Vehicle Framework aircraft from any mod**: helicopters, jets and pods. [Back to the
guide](README.md).

![A tiltrotor lifting a small truck on a sling from a ridge at dusk, a marshal guiding it with a light](banners/aircraft-and-sling-loads.png)

| Also in the air | Page |
| --- | --- |
| Parachute drops, allies' supply drops, water drops and the air ambulance | [Drops and rescue from the air](air-drops-and-rescue.md) |
| Our own aircraft | [The Osprey and the Spartan](osprey-and-spartan.md), [the Spooky II](spooky-ii.md) |
| Rounds between places, flown by themselves | [Convoys and remote driving](convoys-and-remote.md#an-aircrafts-round) |
| What every vehicle shares: tabs, wear, batteries | [Vehicle systems](vehicle-systems.md) |

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#aircraft-and-sling-loads).
- **Aircraft are checked before they lift off**: too heavy for the day's heat, engines out, flight controls wrecked, or blind at night
  or in fog. **The launch button refuses and says why.** Unload, repair, or wait for cooler air or daylight.
- **An aircraft idling on the ground with its pilot aboard burns fuel**, and a hover burns more. **Take the pilot out, or undraft it.**
- **A sling load that is too heavy, or lifted in a gale, strains the hook's mount: repair it.**
- **[An aircraft can be shot down over a map](#shot-down-over-a-map)**. **You then have seconds to choose where it comes down.**
- **Cut the engines drops the aircraft where it is.** Switch the engines off the ordinary way to land first.
- **A long sea crossing needs the fuel in the tank**: aircraft refuel from cargo only by landing.

## Before take-off

- **Too heavy or too hot**: the launch button refuses. The setting can allow it at a cost to the engine, or only warn. **Fuel, people, weapons
  and the hook's load all count**: see **Weight** on the Systems tab, in Engineer mode.
- **Flight controls** (control surfaces, actuators, hydraulics, wiring) **below 35% ground it**; below 70% they slow it.
- **[Avionics](#avionics) broken or flat**: no take-off at night or in fog.
- **Engines start one after another**, a few seconds each, and it may wait for all of them (setting **Aircraft engines start one after
  another**, on).
- **Grit on rough ground** can strike an engine. **Build a concrete strip** for the Prowler and the Harrier, whose intakes sit low.
- **A closed sky**: attacking a base whose alarm closes its airspace, your aircraft there cannot take off until the alert ends.

## Avionics

**Every aircraft has flight instruments and navigation**, on its instrument panel or an added **avionics bay**.

- **Blind take-offs: warn only** lets an aircraft with broken or flat avionics take off at night or in fog.
- **Without navigation, or with only basic navigation in the dark**, a flight across the world map is slower and thirstier. Military
  aircraft fly straight in anything.
- **Rough landings** (on): landing in poor visibility with the instruments out, with damaged controls, or **in the dark with no
  landing lights and nothing lighting the ground**, may come down hard and damage the landing gear. Never the crew.
- **Aim in the air** (on): a damaged or basic sight misses more, and every aircraft misses more at night without a night sight and in
  bad weather without radar.

| Kit (any aircraft, from its fittings window) | What it gives |
| --- | --- |
| **Navigation set** | Keeps a flight on track in the dark and fog |
| **Autopilot** | Halves the wandering and the risk of a rough landing |
| **Night sight** | Aims at night as by day |
| **Radar** | Gives back half of what rain, fog and snow take from the aim, **while switched on**; finds aircraft ahead on its own scope |
| **Weather radar** | Instead of the radar: shows the rain where the aircraft is, and aircraft within 15 km. No help with aim |
| **Early-warning dome** (big aircraft only: the C-17, C-27J and AC-130U) | Instead of the radar: sees aircraft all round and far, but loses a target standing still. Made at the parts bench. Draws much power. No help with aim |

**An aircraft's own radar** (with Signals and Society, for its scope):

- **It starts on standby: it sees nothing** and gives no help with aim. Switch it on with its load's switch.
- **Running costs**: it draws its power (the battery with the engines off), and slowly wears its mount.
- **Radar scope** (on the aircraft and its flight) shows what it sees, as the world map does: click a blip or row to go there.
- **Home sees it too** while its radio reaches a home's station, directly or through repeaters.
- **Other factions can hear it.** With **Enemy air defences fire at your aircraft** on, an enemy radar site that hears it gets its
  faction's missiles ready for that aircraft for 6 hours, and a message says so. **Put it on standby to stay quiet** (setting **Other
  factions hear our carried radars**, on).
- **They send an aircraft to look** where they heard it. **Move on before it comes**: a vehicle within 2 tiles is found, and
  their missiles stay ready another 6 hours.

## Lights and searchlights

- **Every aircraft has landing lights**, lit at night while the engines run. Shot out, refit them from the fittings window.
- **Every aircraft and boat has a lamp bracket** for **work lamps**, lit while parked at night.
- **Helicopters can carry a searchlight** (the Osprey and C-27J on their searchlight turret), lighting the ground ahead.
  People work in it as by day, and under Combat Extended shooters see who stands there.

## Engines, controls and fuel tanks

- **Hydraulic controls go heavy** if the fluid leaks or the pump is hit, and it flies slower. A service tops it up.
- **An engine out slows it to 0.8 of its speed.** **A damaged turbine gives less power**, down to about half.
- **Each engine has its own fuel pump, oil pump and sump**: a ruined fuel pump stops it, and an engine run with no oil pressure seizes
  within hours. **Have it serviced when the oil is low.**
- **Jet fuel freezes below about -52 °C**, on a long flight high over a very cold place or parked in deep cold: every engine stops.
  From -40 °C an aircraft flies lower into warmer air, then faster, for more fuel. If the fuel would still freeze on the way, it
  turns for land. Choosing a journey says so first, beside the pointer.
- **With every engine stopped on the world map**, or no fuel left, it glides home if it can, else to a town not hostile to you, else to
  the smoothest open land; an enemy's ground comes last. Rough land damages it and hurts people. **Choose where to land** sends it
  elsewhere and says the cost. With nowhere in reach it crashes. The crew calls [Mayday](help-from-other-factions.md#an-aircraft-that-calls-mayday).
- **An engine starved in the air must be relit** once it has fuel again: a jet's below 6,000 m, a helicopter's with another running or
  some battery left. A gliding aircraft then takes up its journey if it can.
- **A twin jet with an engine out** (A-10, Su-25, Prowler) dodges up to 15% less fire and burns up to 7.5% more. **A twin helicopter's
  emergency power opens only with an engine out**, so a heavy hover in hot or thin air may strain both.
- **Twins keep a tank on each side, with a cross-feed button**:

| Cross-feed | What it does |
| --- | --- |
| **Automatic** | Opens when one side runs dry |
| **Shut** | A holed tank empties only its side, and that engine stops |
| **Open** | Both engines run, but a leak drains all |

### Gas turbines

- **Run past their limits, they wear their hot section**, twice as fast held at take-off power too long; a message says when.
  **A hot-section overhaul** at a dyno bay puts it right, with a **hot-section kit** from the parts bench. On a twin each engine keeps its
  own life, so it may need two.
- **A twin's new engines go in as a matched pair** ([the vehicle workshop](vehicle-workshop.md#fittings)).
- **A compressor gets dirty as it runs**, faster on rough ground: up to 5% less power and about 2% more fuel. **A wash is asked for
  after about 50 hours on paving, or 25 on rough ground**: a mechanic, where it is parked, with about 20 litres of water an engine
  (from plumbing with Dubs Bad Hygiene; free without).
- **Intake separator** (turboprops and helicopters, a Dashboard switch): keeps out half the dust and dirt for about 3% more asked of
  the engines. **Automatic** turns it on over rough ground. Hold it off for a heavy hover on a hot day.
- **An aircraft with an inlet barrier filter has no separator**: the barrier clogs instead, a lamp lights at 70%, and a compressor
  wash cleans it.

## Fuel and height

**An aircraft burns by what its engines do** (setting **Aircraft fuel follows the engines**, on).

| Where | What it burns |
| --- | --- |
| **Between places, or flying about over a map** | What its author set, a few per cent more with a worn hot section, dirty compressor or heavy loads |
| **A lift-off, a climb, a hover** | More: a Harrier hovering onto its pad burns about twice its flying rate |
| **Idling on the ground with a pilot aboard** | About a quarter to two-fifths of the flying rate |

- **The range shown before a flight already counts** the extra, and every stretch's height. **A slung load** makes it shorter.
- **An upgrade that changes fuel use counts everywhere**: the Harrier's plasteel armour burns about 15% more.

**Each stretch between places is flown at a height of its own** (setting **Cruising height between places**, on). The launch tooltip
says when it is not the aircraft's best, and why:

| Why | What happens |
| --- | --- |
| **Climbing over high ground** | It keeps 300 m above the ground, 600 m over mountains |
| **Someone aboard has no oxygen** | It keeps below 3,810 m |
| **Kept down by its engines** | Heavy, or with an engine lost, it cannot climb as high |
| **Refused** | The ground stands higher than it can climb: the tooltip says how much lighter, or to fly round. Pick a stop to one side |

- **Oxygen**: a **cabin oxygen** fitting gives everyone aboard oxygen while the engine runs. A cracked canopy loses pressure.
- **A jet flown low is slower and thirstier**: a Harrier with its oxygen set out flies at about 84% and burns about 40% more.
- **An engine lost on the way**: a twin flies on lower if it can, or turns back to where it last stopped, and says why.

## The load screen

An aircraft with places for bombs, missiles or pods has a **Stores...** button on the ground. **Nothing is moved until you order the load.**

1. **Pick a station, then a store.** A store that does not fit says why.
2. **Drag the fuel and the distance.** The sentence at the foot says how it leaves, how far it reaches and back, and how it lands.
3. **Press Order this load.** Haulers take off what is in the way, bring the rest and fill the tank to that much. **The order stands**: what was used is
   brought again after a flight.

- **Fewer bombs or less fuel** shortens the run it needs. **Least fuel for it** finds the smallest tank for the distance.
- The keys: 1 to 9, 0 and - pick a station, the arrows a store, **Enter** fits it, **Delete** clears it, **B** does both sides at once.

## Flying a mission

For **aircraft that fly over the map**, as [ours](osprey-and-spartan.md) do. **Fly a mission...** sends one to work over a place and brings it back.

- **Over this map**: pick a point. It takes off if it must, circles there with its guns free, and takes any order meanwhile.
- **Over another place**: pick it on the world map. Three lines show how far it can go: inside the **whole** line it can work there and come home, inside the **dashed** one it only gets
  there and home, and inside the **dotted** one it gets there and never comes back. Choose how long to keep fuel for, from 1 hour to 8. If the place is open already, you then pick the point it circles; if not, it circles the middle.
- **An enemy town counts this as an attack**, and it asks before you go. **A town that is not your enemy becomes one** as the aircraft arrives, even if it never fires; the question says so.
- **It comes home** when you press **Come home**, when it is out of ammunition, or when its fuel is down to what the way home needs. It finishes an attack run it has nearly flown first.
- **One that cannot lift straight up** taxis to the nearest clear strip long enough for it, then goes. Another order on the way calls the mission off. **Taxi to the start** lines it up without a mission.

## Stands and coming home

For **aircraft that fly over the map**.

- **Give each aircraft a stand.** Build an **aircraft stand** from the motor pool menu (vehicle parts research, no materials), turned the way it should face, and
  press **Give to an aircraft...**. Its outline is painted to fit, and the paint tool changes its colour.
- **Come home**, in the air, brings it to its stand, or to where it last took off from. From another place it flies home over the world.
- **If it can hover it sets down on the stand. If not, it lands on a clear strip and taxis over**, so leave a way between them.
- **A stand under a roof is fine**: it lands outside and taxis in.
- **Come home when out of ammunition** (on, for each armed aircraft): with every gun empty and no rounds in the hold, it comes home and a letter says so. **It leaves people
  you landed behind**: turn it off when it is their way out.
- **It climbs over tall towers** near its own height, such as a radar's 60 m tower. It never strikes one.
- **A low run through a tall tower is refused**, with the tower outlined in red: turn the run, or move it.
- **Something 20 m or taller within 15 cells makes a landing steeper and slower.** The stand, or the strip you are placing, says so.
- **Turn on the spot**, on the ground: click for clockwise, right-click for the other way. It needs room for its length.
- **Stand...**, on the ground, taxis it to its stand or gives it another.

## Thin air and hot days

| Height | Gas turbine's power | A helicopter needs, to hover |
| --- | --- | --- |
| 500 m | 94% | 2% more |
| 1,000 m | 89% | 5% more |
| 1,500 m | 83% | 8% more |
| 2,500 m | 74% | 13% more |
| 4,000 m | 61% | 22% more |

- **Thin air costs a helicopter twice**: its engines give less and its rotor needs more. **Lighten it, or wait for cooler air.**
- **Where it lands counts too**: a line warns if it would arrive too heavy to hover there, and by default it **comes in for a rolling
  landing**, which wears its undercarriage a little.
- **Too heavy on the way home?** A letter asks what it does there: **land rolling**, **circle until it has burnt enough fuel**, or **dump
  fuel** (the Osprey). Choose nothing and it lands rolling where a strip is clear, or circles. The Osprey also has **Dump fuel...** in the
  air; it never goes below what the flight home needs.
- Land vehicles: [thin air in high country](vehicles-on-the-road.md#thin-air-in-high-country). **Thin air at height** turns it off.

## On the world map

- **In flight its systems keep running**: the cab heated or cooled, the battery charged, wear and faults in the air.
- **Select it in flight** to see its altitude and how many more tiles its fuel flies; zoom out for the amber circle.
- **Where an aircraft cannot go, the text beside the mouse says why.**

### Aircraft kept off the ground (the C-17, the Warbird, the Smuggler)

Their authors made them so they never travel the world map on the ground, and Vehicle Framework then offers them no attack on a town
and no landing on open ground. **D'thorga gives both back**, except over mountains or water:

- **At another faction's town**: attack it, landing at its **edge**, in its **centre**, or **where you choose**.
- **On open ground**: **Land here and wait**. It stands there as a caravan that cannot drive; take off again to move on, or make camp.
- **Any aircraft, at a place it has no other way into** (a travelling merchants' caravan from Vanilla Factions Expanded - Medieval 2):
  **Land beside it and wait**. Once down, the landed caravan has that place's own buttons, such as **Trade** and **Attack**. A
  travelling caravan may move on while the aircraft is in the air: it then lands where the caravan was.
- **Aircraft kept off the ground may attack and land** (aircraft settings, on) turns it off.

**The C-17 carries vehicles in a hold of its own**, loaded with its own **Load inside**:

- **They are not in the Cargo tab, and nothing comes out on landing.** The aircraft does carry their weight.
- **Its Hold tab lists them**, with their weight, fuel, condition and crew. **Unload** on a row drives that one out behind the tail;
  **Unload all** puts out every vehicle.
- The C-17's own **Unload cargo** still empties everything at once, people and goods too.

**The C-130 and C-295 show the vehicle in their hold on the same tab**, once they have their own Cargo Configuration and Vehicle Airlift
upgrade. Load it with their own button; **Unload** on the tab works only on the ground. With a setting on, they can also drop it, people and
cargo [on the world map](air-drops-and-rescue.md#the-c-130-and-c-295-on-the-world-map). **What its weight costs**, with a full tank:

| Aircraft and load | All engines running | Half the engines out |
| --- | --- | --- |
| C-130, 15-tonne vehicle | Nothing: it can still climb to about 9,400 m | Climbs to about 6,000 m; 1% more fuel |
| C-130, 21-tonne Fossor | Nothing: about 8,800 m | About 5,300 m; 5% more fuel |
| C-295, 8-tonne vehicle | Nothing: about 8,200 m | About 4,600 m; 8% more fuel |
| C-295, 21-tonne Fossor | About 4,900 m; 7% more fuel | About 1,100 m: most hills close the route |

Both like to cruise at 6,100 m, and need 600 m to spare over mountains. The Fossor is three cells wide, so it goes aboard only with the
wide-vehicle setting of Supplemental Framework for VTOL Vehicle.

### Holding station

**Hold station over...** on an aircraft in flight: it flies to a place and circles until its fuel allows only the way home, then
turns for the nearest colony of yours and says so. **End hold** sends it home at once.

- **Why**: with the **repeater kit** and a radio it is a **flying repeater** for your convoys ([radio](radio-convoys.md#how-far-it-reaches)).
- It burns as in cruise (a simplification), and the order is refused without the fuel to get there, hold a little and get home.

**Scout round...** is a hold for searching: it circles a **wide ring two tiles out** and, on turning home, says how many enemy
air-defence sites were found while it searched. **End scouting** sends it home at once.

- **With nobody aboard it goes quiet as it is sent**: radar and radio silent, so it is not heard. A **direction-finding set** aboard
  then finds a site it hears from two places on the ring and puts it on the world map.
- **To search the sea**, switch its radar back on: its picture goes home again, but it can be heard.

### Refuelling on the way

1. Load the fuel it burns into its cargo.
2. Press **Refuel *aircraft* from cargo** (before launch or in flight).
3. Pick a destination beyond the tank's reach; the tooltip says how many stops.

- **At a quarter tank it sets down on the land below**, pours, and flies on. **Never on water, mountains or an enemy's ground.**
- **At a depot that holds its fuel**, below half a tank, it sets down and fills up ([depots](journeys.md#depots)).

## Cut the engines

**Cut the engines**, in the air: **it falls where it is.** Everyone aboard is hurt, a load on the hook drops, and over a building,
rough ground or water it is wrecked. **To land safely, switch the engines off the ordinary way.**

## Shot down over a map

For **aircraft that fly over the map**, yours and raiders'. **It starts on.**

**A hurt aircraft carries a sign on its bar**: **H** hurt, **C** coming down, **D** down. Point at it to read what is wrong.

| What is hurt | What it does |
| --- | --- |
| An engine | It flies slower and turns wider |
| Flight controls | It swings off its line, worse in wind, and **holds its fire while it is off**. Under 35% it comes down |
| Airframe | Under 20% it comes down, and glides less far the worse it is |
| No fuel, no engines, nobody to fly it | It comes down |

**When it comes down, the game sends a letter.** Pause, and look at the map:

1. **With somebody at the controls it glides**, and its crew pick the best ground they can reach. The line, the slide and where it stops are drawn.
2. **To choose better ground, press Put down over here**, then click inside the **blue** line. **Green** stops in the open, **orange** hits something,
   **red** is a wreck. People of yours in the way are ringed in yellow. Choose again until it is nearly down.
3. **With nobody to steer it, or no controls, it falls where it is.** That is far worse.

- **It slides**: further on a smooth floor or ice, less over sand, mud, water or snow. **Walls, trees and rock stop it**, and people in its way are struck.
- **On open ground it can be mended there.** In deep water or among walls, it is wrecked.
- **Everyone aboard is hurt**, a little on open ground and badly against a wall. **Its fuel spills and may burn**: the more, the likelier. Get everyone out.
- **Badly damaged, it refuses to take off** until mended.
- **A fast aircraft is harder to hit** when it crosses in front of the gun, not when it flies straight at it.
- **With Combat Extended, height protects it instead**, any mod's: a gun must reach the straight line up. Under a wide circle a rifle cannot.
  **Its own guns lose the same reach down.** The circle's menu gives the figures. Ground bursts miss.
- **What a raiders' aircraft leaves**: smashed into something, nothing. Burning or too broken to fly, a hull to take apart. Whole, its people
  wreck it if any near is fit to. **If nobody can, select it, press Claim, and mend it.**

**Aircraft can be shot down over a map**, in the settings under **Aircraft: weapons, dangers**, turns it off. Then only lost engines, fuel or crew bring one down.

## Carrying on a sling

1. **Fit the helicopter a cargo hook** (Fittings and tunes). The Cherokee, Louie, Hind, Chinook, Caracal, Griffon, and RimArrow's Ka-27PS and
   Mi-38 have a mount. On the Chinook, Caracal and Griffon, **whose hook is a setting**: ours by default, their author's, or both.
2. **Put a sling set in its cargo** (vehicle parts bench).
3. **Press Lift a vehicle** and pick one parked outdoors nearby. A colonist hooks it up.
4. **Where it lands, the game pauses and asks where to put the load**: click open ground, or right-click for the nearest clear spot.
   **Set the load down** once there is room.

**From a hover** (the Osprey; the Cherokee, Louie and Mosquito with their setting on; the Hind, Chinook and Caracal): press **Lift a
vehicle** in the air, and **Set load down here** to lower it. **It cannot land with a load hanging**, and **it must be able to hover
with the load on**.

- **The hook takes a set weight, less on hot days.** Heavier, or in a gale or thunderstorm, it warns you and wears the
  mount. **Worn out, it gives way.**
- **Full tanks leave less for the hook.** A Hind lifts about 1.7 tonnes full and 2.4 half full; a Ka-27PS 2.6 and 4.
- **A slung flight is slower and thirstier.** A towing or towed vehicle cannot be lifted.
- **Emergency release** drops the load where it hangs. On the world map it lands as a **wreck**: **right-click it with a caravan to
  Recover it.** A helicopter that crashes drops its load too.

### Hulls, packed buildings, stacks and cargo nets

- **A destroyed vehicle's hull**: **Lift with the sling** and click it. Set down at home, take it apart for parts. It weighs what the
  vehicle did empty. **Never release a hull in flight on the world map**: it breaks up.
- **A packed building, or one stack of anything**, by its weight.
- **A cargo net** for many stacks (Motor pool, after turbines: 60 cloth, 20 steel, 2 by 2). Set what it holds and haulers fill it; the
  sling takes the net and **everything in it**, let out where it is set down. It folds to be carried.
- **The crew hooks these up at once**, on take-off or from a hover. **On a round, the sling works by itself.** Let go in flight, all
  but a hull fall as a depot a caravan can collect from.

**Each part is a setting** under **Sling loads**: hot days, ground crew, weather, slower flight, release and drops.

## Air defence, chaff and flares

**With The Dead Man's Switch - Expedition, your aircraft can be shot at on the world map** near a defended settlement. A hit damages it
and can hurt people in its seats. **It comes down at a crash site only if it can no longer fly.**

- **A prompt names the danger** before you send it near one.
- **Warning receivers** (Harrier, Hind, Mongoose, Apache, Alligator, SuperCobra, Chinook, Caracal) tell you when a radar tracks, locks on or
  launches, and **sound a tone** when a guided missile is launched at your aircraft.
- **Launch warners** (the Osprey, Spartan, C-17, Hercules and Black Hawk) still see a launch while that receiver is jammed or shot out.
- **Low flyers are seen later**: helicopters and the low cruise stay under the radar's horizon longer.
- **What hangs outside makes it easier to see.** An aircraft that carries bombs or missiles shows its **radar cross-section** in square metres, and how
  far off a town's radar sees it; the load screen shows both as you choose.
- **The transponder** (button **Transponder answers everyone**, on the map and in flight) comes switched off. **Turn it on through
  neutral skies, and off over enemy ground**:

| Transponder | What it does |
| --- | --- |
| Off | It answers only your own and your allies' radars |
| On | Towns and stations that are not your enemies never fire at it by mistake, but **enemy radars find it as far as they reach, however small or low it is** |

  Told to **go quiet**, an aircraft answers nobody but friends, whatever this button says.

- **The Dead Man's Switch - Expedition's air defence sees aircraft** turns it off.

**Enemy towns' own missiles** (setting **Enemy air defences fire at your aircraft**, off to start): some larger enemy towns fire at
aircraft within about 40, 90 or 150 km ([where they are](help-from-other-factions.md#missiles-and-radar-stations-on-the-world-map)).

- **You are asked before it goes** where you know of some. **Add a stop on the way to fly round them.**
- **An aircraft with nobody aboard is not asked.** It flies on when the chance of a hit is no more than **Most risk a crewless aircraft
  takes** (5% to start), and stays otherwise, saying which sites; **Crewless aircraft ignore air defences** (off to start) sends it regardless.
- **Fly low and use the hills.** **Destroy the radar station** that warns them, and their missiles reach less far and hit half as often.

**Before a town fires, it calls you on guard** (with D'thorga Signals and Society): 121.5 MHz on the air band and 243.0 MHz on military
UHF. The call needs the town's radio to reach your aircraft's, so distance, hills and jamming count.

- **Somebody must answer.** A colonist aboard who can talk does it. **With nobody aboard**, whoever keeps radio watch at home answers
  through the aircraft's radio, or a station's **subpersona operator** does it by itself; if nobody can, the best colonist is sent to a radio desk.
- **A friend that hears an answer holds its fire.** (Friends fire at all only with **Air defences sometimes fire at friends by mistake** on.)
- **Some friends know you without calling.** Your **allies** and your **client states** never call you or fire at you by mistake.
  **The town you took off from** knows your aircraft until you land again, and so does every town of its faction. If that faction is
  your enemy, it knows you as an enemy.
- **Your crew keeps radio silence to an enemy**, as it comes. An enemy knows you only by a transponder answering everyone, or by
  your own radar if it heard it.
- **A town that cannot tell whose you are judges by what you do.** **Jamming** or **coming in close** (getting nearer, well inside
  its reach; flying away or holding where you are doesn't count) looks hostile to anyone, and **guns** to an enemy: it fires, and its
  message says why. Otherwise it lets you pass and says so. A quiet, unarmed aircraft can pass an enemy this way, if it keeps its
  radar off and stays out of close reach.

**Or it bluffs.** Turn on **Bluff when enemies call** (beside the transponder's button, on the map and in flight), and whoever
answers claims to be flying for another faction, one the enemy is not at war with, preferably one with aircraft near by.

| Enemy | Social skill to be believed |
| --- | --- |
| Industrial | 6 |
| Spacer | 10 |
| Ultra-tech | 14 |

- **3 more** with guns or missiles aboard, **4 more** coming in close. Believed, the town holds its fire.
- **Nobody is believed** once the enemy heard your radar, your transponder answers everyone, or you are jamming.
- **Seen through, it fires as at any enemy**, even where silence might have let you pass, and **the faction you claimed loses 10
  goodwill with you** (once for each town that catches you).
- A subpersona answers friends but never bluffs.

**Chaff and flares:**

1. **Make countermeasure cartridges** at the vehicle parts bench: ten for 10 steel and 20 chemfuel, after turbines.
2. **Haulers load them into a parked aircraft's dispensers**, once ten or more are missing. **Never into its cargo**: cartridges there are
   not fired.
3. **Two go at every missile.** Each is then drawn off or not: **flares lure heat seekers, chaff lures radar-guided ones.** With a working warning
   receiver they go in time and work better; without, they go late and work half as well.

- **60 in a Harrier or Osprey, 120 in a Spooky II, 128 in a Hind**; the Chinook (120) and Caracal (60) with their **Self-Protection Suite**.
- **The Apache, Alligator, SuperCobra and Griffon use their own flares**, once fitted. Ours are never loaded.
- **Over a map, press the salvo button, or switch on "Automatic chaff and flares"** (off to start): it fires a salvo whenever anything
  is fired at the aircraft, unless one is in the air, so **it uses cartridges fast**. A missile fired while the salvo is in the
  air may go for it, a rocket may go for a flare, and bullets are only dodged.
- **Enemy aircraft fire theirs by themselves**, and one you capture keeps what is left.
- **Flares can start fires** where they land on dry grass, a setting that is off to start.

How flight works underneath: [flight](../development/systems/flight.md).

## Different from vanilla

| With Vehicle Framework alone | Here |
| --- | --- |
| With fuel in the tank it can always launch | It is refused when it is too heavy for the day's heat, damaged where it matters, or blind at night or in fog |
| Standing still costs no fuel | With a pilot aboard its engines idle, and a hover burns most of all |
| Over a map nothing can bring it down but its own pilot | It can be shot down, and you have seconds to choose where it falls |

<!-- guide covers: PhobosVehicles_AircraftStand at stands-and-coming-home -->
<!-- guide covers: PhobosVehicleSystems_SlingSet, PhobosSlingWreck at carrying-on-a-sling -->
<!-- guide covers: PhobosVehicleSystems_CargoNet at hulls-packed-buildings-stacks-and-cargo-nets -->
<!-- guide covers: PhobosVehicleSystems_CountermeasureCartridge at air-defence-chaff-and-flares -->
<!-- guide covers: PhobosVehicleSystems_EarlyWarningDomeKit at avionics -->
<!-- guide covers: window PhobosStores at the-load-screen -->

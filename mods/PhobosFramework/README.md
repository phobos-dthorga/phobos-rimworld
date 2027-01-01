# D'thorga Framework

![A mechanic under a truck's raised bonnet at dusk, steam rising from the engine](About/Preview.png)

The shared library the D'thorga mods build on. **It also changes some things by itself, even with one small mod of ours**: idle
machines use less power and lights go dark in empty rooms; people keep out of smoke, and fires in closed rooms run out of air;
factions hold land and plan their raids; caravans are slower in the dark and on others' land; and our merchants visit. Most have a
setting. **With Vehicle Framework it gives every
vehicle real systems**: a battery, an engine that runs hot, oil, tyres and brakes that wear, and parts a mechanic services.

One of House D'thorga's mods (also spelt dthorga).

Version 0.1072.0, built 2 January 2027 for House D'thorga.

## Read this first (gotchas)

- **Seen working in game:** the gas layer and supplied oxygen, standby power, the settings pages and about forty vehicle
  features; [Tested in game](../../docs/player-guide/tested-in-game.md) lists them.
- **Needs Harmony**, which nearly every mod list already has.
- **Load it before any D'thorga mod, and after The Dead Man's Switch - Expedition, Rimefeller and Vanilla Expanded Framework**
  where you have them. Its About file asks for that order, so RimSort sorts it for you; loaded before one of them, its tie-in with
  that mod is refused with a red error.
- **RimWorld 1.7 only.** The vehicle systems switch on only with **Vehicle Framework**; garages and pipe lines need **Vanilla
  Expanded Framework** as well.
- **The vehicle systems change every Vehicle Framework vehicle you have, from any mod.** To narrow that, set **Which vehicles** in
  **D'thorga Vehicle Systems**' settings **before you load a colony**: it needs a restart. Switching vehicles off later is safe.
- **A setup wizard opens on the main menu the first time**: what each active D'thorga mod does and changes in other mods, how you like
  to play, and then the main questions (about 15) or every one. **Skip setup** keeps your settings; **Setup and introduction**, on the
  first page of this mod's settings, opens it again.
- **Settings to decide before a colony**: **Which vehicles** and **Parts for building** (both need a restart); **How engines and
  drivetrains work** (**Drivetrain shown, speeds unchanged** keeps every vehicle at its author's speed); the rule for an aircraft
  too heavy or too hot to lift off; and, for steam locomotives, **Boiler explosions** and **Realistic feed water**. The reasons
  are in [Getting started](../../docs/player-guide/getting-started.md#settings-to-decide-before-a-colony).
- **A place you are not using can rest** (select it on the world map, **Let this place rest**): everything there stands still until
  you look at it, press **Wake**, or something happens or arrives there. Quiet places rest by themselves after a day unless you turn
  off **Quiet places rest by themselves** (General, Performance). When it wakes, the time it rested is made up: its people and
  animals have eaten from its storage (and go hungry if it ran out), healed a little and grown older, and its plants have grown. The
  order and the place's **Resting** tab say how many days of food it holds; turn off **People live on in resting places** to have
  them stand still instead.
- **The alert Place left open** means a map stayed behind after its place left the world map, as when a gravship leaves a site a satellite is still
  watching. Click it to see what is there and close it: left open, it holds up raids and other events.
- **Safe to add to a running colony.** It saves the carbon monoxide in rooms and the care choices you set; a save without it loads
  with no gas.
- **Before removing it** (after the mods that need it): if vehicles used the systems, load the colony, press **Remove the added
  parts from this colony's vehicles** in **D'thorga Vehicle Systems**' settings and save, or saved vehicles may fail to load.
  **Empty parks, yards, garages, sling wrecks, convoys, depots, litters and extra fuel tanks first, and open every closed cabin**: whatever is in them goes
  with the mod. **Finish or let run out every open contract from a settlement** too: its quest would not load. The whole list is in [Removing a mod](../../docs/player-guide/getting-started.md#removing-a-mod).
- **Build a vehicle parts bench early** (research **Vehicle parts**; Architect > **D'thorga** > **Motor pool**): our parts, kits
  and booster packs are made only there. **Tick the Vehicle parts storage category in a stockpile**, or the bench overshoots "Do
  until you have X".
- **Make a jump-start kit or a booster pack before you need one**, and carry one in every caravan.
- **Keep the engine running in a long fight or a long winch pull**: powered turrets and the recovery winch draw on the battery.
  Heaters left on with the engine off run the battery flat too, and so do a 12-volt fridge or a power outlet without a house
  battery fitted.
- **Drive work starts switched off**: tick it in the work tab, or a truck that calls for a driver waits, and no vehicle is taken
  to the dyno bay by itself.
- **Storage switches**: every storage building has a **"Vehicles may load from here"** switch, **off to start** (only with it on
  can a truck's loading grab lift goods out), and every storage building and stockpile a **"Vehicles may unload here"** switch, on
  to start only for the bulk bunker. A tipper fills storage behind it first and keeps the rest aboard.
- **A truck gathering by itself never takes from storage, nor anything forbidden: forbid what you want left.**
- **With The Dead Man's Switch - Expedition, a defended settlement's radars can shoot at your aircraft on the world map.** Make
  **countermeasure cartridges** at the parts bench and keep them in storage, and keep the avionics repaired.
- **Carbon monoxide ignores gas masks.** Only sealed headgear with its own air (Combat Extended's power and recon helmets) keeps
  it out. It lingers in a shut room for hours after a fire: open a door or a vent.
- **Without Combat Extended, burning rooms fill with the game's smoke**, which spoils aim and sight. With it, its **smoke
  effects** setting decides which smoke colonists breathe. Gas does not travel with a gravship.
- **With Dubs Bad Hygiene, a coolant top-up and the Harrier's injection water need a plumbing pipe with water** beside the parked
  vehicle. Without it, the top-up takes chemfuel and the Harrier's water is free.
- **Standby power stands down by itself while LightsOut or Turn It On and Off - RePowered is active**: switch them off to use it.
- **Rain soaks open fields** (on by default) needs Dubs Bad Hygiene's own **Rain irrigation** option on too, where you have that mod.
- **The pipes and conduits our things lay beneath them are hidden**: look for them in the plumbing and power overlays.

## What it adds

- **Room gases**: what a colonist is breathing, for other mods; the game's smoke in burning roofed rooms when Combat Extended's
  smoke is not running; carbon monoxide from fires, drifting through open doors and vents. What it does to people is D'thorga
  Medical's ([medical](../../docs/player-guide/medical-fire-and-gas.md#carbon-monoxide)).
- **The health layer**: who the doctors look after, how urgent each condition is, and a button per care choice on each person, for
  D'thorga Medical ([triage](../../docs/player-guide/medical.md#triage)).
- **Standby power**: idle buildings draw a tenth of their power and lights in empty rooms go dark ([standby
  power](../../docs/player-guide/home-power-and-machines.md#standby-power)).
- **Generator halls** (with Vehicle Framework only): a big diesel engine and alternator, 5,000 W or 12,000 W, that burns any fuel by its energy and less of it at a
  light load; its engine wears, wants oil changes and runs hot in a hot room (research **generator halls**). Its big repairs, an
  overhaul or new main bearings, are done by a team of up to four builders who walk inside it; inside a running hall it is deafening.
- **The D'thorga tabs**: everything we build is in the Architect's **D'thorga** tab, in sub-tabs (Motor pool, Farming, Medical,
  Radio) as each mod adds them, and our research has its own tab
  ([research](../../docs/player-guide/getting-started.md#research)).
- **A glass chain**, from glass sand to armoured panes, for our vehicles' glass ([the glass
  chain](../../docs/player-guide/vehicle-damage-and-repairs.md#the-glass-chain)).
- **Cement**, from any stone at the stonecutter's table or bought by the hundred, in place of most of the steel in silos, docks and dams
  ([cement](../../docs/player-guide/cement.md)).
- **Supply drops from allies**: at any comms console, a gravship's too, an ally of industrial level or later sends food, medicine or
  materials for goodwill ([supply drops](../../docs/player-guide/air-drops-and-rescue.md#supply-drops-from-allies)).
- **An Identity tab on every person, body and grave**, once another mod or your game has something for it: a row of cards drawn like QSL cards (who they are, who they write to, and
  more from other mods). A stranger's are read once a colonist has looked through their things
  ([identity](../../docs/player-guide/identity.md)).
- **Loud machines are heard**: a machine of ours that is loud (D'thorga Farming's wood chipper first) wakes sleepers it would wake in
  life, and gives those working right beside it a small bad mood. Distance and walls take the noise away; deaf people hear none of it.
- **Sounds**: one **D'thorga sounds volume** for every D'thorga mod. The sounds were made with generative AI on the owner's PC and
  picked by the owner ([how](../../docs/development/art-and-sound/sound-generation.md)).
- **Help with faults**: the game's log turned back on when it stops itself at 10,000 messages, a line when D'thorga code was part
  of an error, and a message naming a colonist who keeps fetching and putting away the same thing.
- **With Vehicle Framework, vehicle systems** that fit what each vehicle is, by what it runs on and whether it drives, floats or
  flies. The five vehicle chapters are the full guide:
  - [Vehicle systems](../../docs/player-guide/vehicle-systems.md): the Dashboard, Health and Systems tabs, batteries, engines,
    coolant, oil, tyres, brakes, services, jump-starts, lights, cabs and special engines.
  - [Damage and repairs](../../docs/player-guide/vehicle-damage-and-repairs.md): hits, knocked-out weapons, glass, fire, replacing
    parts, hulls, and other factions' vehicles.
  - [The vehicle workshop](../../docs/player-guide/vehicle-workshop.md): the parts bench, inspection pit, dyno bay and depot bay,
    parts, fittings, tunes, grades and building upgrades.
  - [Vehicles on the road](../../docs/player-guide/vehicles-on-the-road.md): grip, hills, fuel, the world map, depots, towing, the
    winch, trips to the dyno bay, parks and the service yard.
  - [Aircraft and sling loads](../../docs/player-guide/aircraft-and-sling-loads.md): take-off checks, fuel and height, avionics,
    the sling, water drops, the air ambulance and air defence.
  - [Camping](../../docs/player-guide/camping.md) and [submarines](../../docs/player-guide/submarines.md).

## Settings

Under **Options > Mod settings**: **D'thorga Framework**, and with Vehicle Framework **D'thorga Vehicle Systems**. Each has its
pages down the left, as the game's own Options window does. **Type in the search box to find a setting on any page**; tick
**Changed only** to see just what you have changed (each marked with a dot); **Reset this page to defaults** puts one page back. A
setting that needs a restart says so beside its name, and closing the window after changing one lists them (at the main menu it
offers to restart). RimWorld saves only what you change.

### D'thorga Framework

**Some rows show only with a bigger mod.** Help with a breakdown, beaten raids, planned raids, land and town sizes, territory,
losing the way and flights over the world map need **Vehicle Framework, D'thorga Signals and Society or D'thorga Industry**.
"Fallen power lines start fires" and "Enemies tap power lines" need **Signals and Society**.

| Page | Setting | What it does | Default |
| --- | --- | --- | --- |
| Start, windows and sound | Mark what changed since you last looked | A small yellow dot beside a row that says something else than when you last had its window or tab open, with what it said before in the tooltip. It is gone the next time. The radar scope's strip and towns' Radio tabs have it, with D'thorga Signals and Society | On |
| Start, windows and sound | Show a mod's big news when it updates | When a mod you have brings big news, such as a new feature or something to do before you carry on with a colony, it opens by itself on the main menu, once. Off, it waits for you under **News** on the main menu and **Read the news** beside **Setup and introduction**, which show every mod's news at any time | On |
| Start, windows and sound | Offer the D'thorga setup when starting a colony | A page among a new colony's steps, after the storyteller, with the play style and the setup's questions. Next passes it by and changes nothing; **Keep my settings** goes on without changes. The settings are the same for every colony, and answers that need a restart are greyed there, set from the main menu | On |
| Start, windows and sound | Send a first-steps letter in a new colony | One letter, a couple of hours after landing, with the few things worth doing in the first days for the mods you have. Only in a new colony, once | On |
| Start, windows and sound | Building effects | Full, Light or Off: what buildings show on the map. Light keeps every warning (a fault's smoke, drips) and thins the smoke and steam of work to less than half; Off draws none, and faults still show on their tabs. Vehicles keep their own Vehicle effects | Full |
| Start, windows and sound | Notice when a colonist keeps fetching and putting away the same thing | Tells you once, by name, when a colonist fetches the same thing and hauls it away again several times within a couple of hours: usually two orders disagree, such as their sidearms and their loadout. It never stops a job | On |
| Start, windows and sound | Duplicates notice who they are | With Anomaly: a copied person is glad of papers of their own, shaken to see their own papers on a hostile copy, and lost when another of them dies; with Signals and Society, their pen pals may get letters from both. Off: none of these, though the cards still show who is the copy. Shown only with Anomaly | On |
| Start, windows and sound | Keepsakes come when | When effects you asked to keep are laid out for somebody with a neural stack: once they are really gone, so not while their mind is kept, or as soon as their body is gone. Each person's are kept once. Shown only with Altered Carbon 2 | They are really gone |
| Start, windows and sound | D'thorga sounds volume | Every D'thorga mod's sounds, from 0% (silent) to 200%; at 100% each matches a comparable game sound. Changes at once | 100% |
| Start, windows and sound | Most mail kept | How many letters the colony's mail keeps, in all its homes together: 250, 500, 1,000 or 2,500. At the limit the oldest read routine letter goes first; one that is unread or pinned never goes. Shown where a mod posts mail, as D'thorga Signals and Society does | 1,000 |
| Start, windows and sound | Promises by mail can be broken | A reply may promise something by a day: goods, or a visit. On: a promise whose day passes unkept lets people down for a few days, and the place trusts you a stage less. Off: it simply ends, with nothing lost | On |
| Machines and power | Parts for building | Whose parts a build of ours asks for: **Other mods' parts where installed**, or **Always our own parts**. **Needs a restart.** Repairs accept either | Other mods' parts where installed |
| Machines and power | Keep machines and mechanoids topped up | Colonists doing hauling work refill machines that hold a store of material and only offer a right-click fill order, such as a drone platform's steel, and a mechanitor refills mechanoids that carry one, as they repair them (named by D'thorga Patches). Off: by hand only | On |
| Machines and power | How full to fill them (under the one above) | Its own fill level (as the machine's own fill order), at least half, at least three-quarters, or full. Never less than its own level | Its own fill level |
| Machines and power | Call drones home while they can still get there | A drone on a power cell (named by D'thorga Patches: The Dead Man's Switch's) is called home as soon as its power would barely cover the walk back along its real path, with half as much again to spare, so it gets home and gives its steel back instead of dying on the way. Drafted drones are left alone. Off: only the drones' own mod's call, at two hours of power | On |
| Machines and power | Carry drone wrecks home | Haulers carry a drone's wreck to its own platform, or the nearest with room that holds the same material, which keeps what the wreck is worth when butchered; the rest is set down beside it. Off: wrecks are hauled like other bodies | On |
| Machines and power | Idle buildings use less power | Standby power: a workbench, research bench, television, turret, hydroponics basin, monitor or powered door draws its full power only while in use, and the share below while idle; indoor lights in empty rooms go dark and draw nothing. Checked about once a second of game time. Stands down while LightsOut or Turn It On and Off - RePowered is active | On |
| Machines and power | Lights go dark in empty rooms; Animals turn the lights on (under the one above) | An indoor light is lit only while someone awake is in its room; outdoor lights and sun lamps are left alone. With the second, animals count too | On; Off |
| Machines and power | Workbenches, research benches and televisions; Turrets, hydroponics and monitors; Powered doors (under the one above) | One switch for each kind. A turret on standby still fires and a door still opens at once | On |
| Machines and power | Power on standby (under the one above) | How much of its full power an idle building draws: 0%, 5%, 10%, 20% or 30% | 10% |
| Machines and power | Lines across the world map wear and fall | Power, fuel and water lines on the world map can fall: seldom while new, more often each year nobody goes over them, where it rains much and under trees. Nothing goes through until a caravan mends it; a fuel line that breaks spills, and may burn. Cables under the ground do not wear. Power places make less when nobody sees to them for long, and an old power line hums on HF. Off: no line falls by itself | On |
| Machines and power | Fallen power lines start fires | A live line that comes down in hot, dry country can burn: more of the line, the edge of a home it ends at, and goodwill with a town close by | Off |
| Machines and power | Enemies cut your lines and cables | A hostile town close by cuts a line: about once in 30 days for power, 45 for fuel or water, 60 for a telephone cable, 90 for a power cable. A cut fuel line burns half the time. Or it pulls down a power place nobody guards. As often as your storyteller allows | Off |
| Machines and power | Enemies tap power lines | A hostile town takes part of what a line near it carries, and nobody tells you. As often as your storyteller allows | Off |
| Machines and power | Machines break down by use, not by chance | For D'thorga buildings only. One that can break down fails once it has run long enough with power (228 days on average, some sooner and some later), and a builder can service it first for 10 steel. Off: by chance, as the game has it | Off |
| Machines and power | Parts of working machines wear | The parts of a lime kiln, a hydrogen cell and the like wear as they work, catalysts age and the machine's adjustment drifts, for builders and researchers to see to; a vehicle's tread, brake pads, clutch, filters, batteries and turbine wear too, and a worn part sometimes breaks. Off: none of it happens, though a vehicle's damage still harms it. Shown while a mod has such a machine, or with Vehicle Framework | On |
| Machines and power | Hard hits trip machines aboard a ship | A high risk that is on from the start: on a gravship, a running works or generator hall of ours stops when one blow takes a tenth of its full hit points, or when another ship rams yours at 5 g or more where it stands (with Hard Burn). It stays off until a builder resets it, or for a day, so lights, air and guns can go out together in a fight. A ramming also damages a tank, the fuller the worse. Nothing changes on the ground. Off, machines run until they break. Shown with Odyssey | On |
| Machines and power | How fast they wear (under the one above) | Slow (half), normal or fast (twice), for buildings and vehicles alike | Normal |
| Machines and power | Computers start and stop machines | A desktop computer joined to a works by data cable can start and stop its machines, one by one or the whole works in order. Off, it only watches them: a colonist at it still sees trouble coming. Shown while a mod has such a machine | On |
| Machines and power | Works may take the human dead | Each bill still has its own tick, off until you set it. Off, a bone works and a fermenter take animals only. Shown while a mod has a works that takes bodies | On |
| Machines and power | A hot kiln that stops turning bends | A rotary kiln that stands still while it is hot is bent after four hours, and builders need days and steel to straighten it. A standby drive with fuel prevents it. Off, it only cools. Shown while a mod has a rotary kiln | On |
| Machines and power | A furnace gone cold loses its lining | A blast furnace that goes cold with iron in it needs a new lining before it is lit again. You are warned a day and six hours before, and banking prevents it. Off, it only loses the iron in it. Shown while a mod has a blast furnace | On |
| Machines and power | Mercury cells may be built | A mercury hall makes chlorine and caustic soda cheaply, and slowly poisons whoever works beside it. Off, it is not on the build menu, and one that stands goes on. Shown while a mod has one | On |
| Machines and power | Works' smoke at home makes people ill | Weeks out of doors in the smoke of a boiler house, an arc furnace or another smoky works give a cough, then a bad one, then asthma for life. A stack, a scrubber, a gas mask or a bed further off prevents it. Off, people only dislike it. Shown while a mod has a smoky works | Off |
| Machines and power | Neutron sources give a dose | A neutron source gives a radiation dose to everybody near it, less with distance and behind walls. Stone stops most of it, steel little. Needs D'thorga Medical with its radiation on. Off: the sources work and harm nobody | On |
| Machines and power | Batches spoil when they stand | A batch in the neutroamine kettle that stops part-way loses nothing for six hours, then spoils, down to half in about a day. A finished batch always keeps. Off: a batch that stops waits and loses nothing | On |
| Machines and power | Heaters in heated tanks and pipes | How strong the heater of a heated tank is, such as the asphalt tank's 2 kW, and the heating cable of a heated pipe: as built, or 2, 3 or 5 times as strong. A stronger one warms a cold tank or a set line sooner; once hot, any draws only what is lost. Shown while a mod has such a tank or pipe | As built |
| Machines and power | Machines slow and stop when too hot | A computer's chips slow themselves from 85 °C and shut it down at 100 °C, starting again once cooler; off, it still warms its room but never slows or stops for heat | On |
| Machines and power | How hard hydraulics run | Gentler (half), as built or harsher (twice): how fast a working machine's hydraulic oil heats, its filter fills and its hoses age. As built, steady work holds the oil about 45 °C above the air, a filter lasts about 80 hours of work and hoses about 600. Shown with Vehicle Framework or a machine building | As built |
| Machines and power | How fast tracks wear | Gentler (half), as built or harsher (twice): how fast a tracked vehicle's track pins wear and its tracks stretch slack, other mods' tanks included. As built, on a road at its own pace, a working machine's pins are worn after about 500 hours and its new tracks want taking up after about 100; a war vehicle's last three times as long. Shown with Vehicle Framework | As built |
| Machines and power | Oil from a burst hose | A puddle that burns as spilt chemfuel does, a puddle to clean up, or no puddle: what a burst hydraulic hose leaves by the machine while its oil runs out. Shown with Vehicle Framework or a machine building | A puddle that burns |
| Machines and power | When a home's store is full | What happens when a recon picture, a letter or a copy to print comes to a home whose store (a server rack marked as the home's store) has no room: it waits at the radio station, the oldest files are deleted, or the new file is lost. A picture you asked for, a letter asking you to choose and a set of drawings always wait | It waits at the radio station |
| The world map | Other factions can be asked to help with a breakdown | When something of yours is stuck, such as a gravship with no fuel or a vehicle with a destroyed engine, a friendly faction can be asked on a call to bring what it lacks, for goodwill, with the price shown first. Off: the offer does not appear; help on its way still comes | On |
| The world map | A mechanic may land and work beside it (under the one above) | For more goodwill they can send somebody who lands near it, does the work and leaves. They can be shot at, losing what they came in costs more goodwill, and with enemies near you are warned and choose. Off: they only bring the parts | On |
| The world map | Towns feel their losses | Raiders downed, killed or taken prisoner, defenders lost, and vehicles and aircraft count against their town: its pane says so, it has fewer defenders (half its usual at least), and with Signals and Society its radio savings take a share. Back to full strength 30 days after its last loss. Off: raids and battles cost it nothing; people killed by a missile count either way | On |
| The world map | Enemies plan their raids | An enemy that holds something against one of your homes, and has a town, plans a raid on it from that town over some days; the storyteller's next raid by them on that home comes from that town, and the town's pane says since when they planned it. The storyteller still decides when raids come, who sends them and how large they are. With VehicleRaid Framework and Towns feel their losses, a raid brings only vehicles its town has at home, and a town's map shows only those; what that town loses while it gathers (fighters, vehicles) sets the plan back, and with less than half of what it gathered left the plan ends; your attack on it sets the plan back rather than ending it. A raid you were warned of that comes on foot from a town is on the world map while you wait for it, and a caravan of yours can fight it there: those you beat never arrive. Off: raids come from a town picked as before, and none is on the world map | On |
| The world map | Introduce new merchants | Once in a game, a letter names the radio dealer, the parts trader and the medical supplier, which factions send them and the nearest towns that keep a radio dealer's shop; the first caravan of each from a faction that sends it, and the first trade ship of each, is that merchant. The storyteller still decides when caravans and ships come and who sends them. Off: no letter, and every caravan and ship is drawn as the game draws it | On |
| The world map | Land shapes town sizes | In a world started with it on, towns on good land (a long growing season, rain, rivers, a coast) are more often big and on poor land more often small, with somewhat more or fewer people; a town's pane says its land. Towns another mod plans keep their size | On |
| The world map | Also in worlds already under way | The same in a world already being played: towns you know may grow or shrink. Off again, their sizes are back | Off |
| The world map | Factions hold land | Each town holds the land round it, as far as its size and people reach, and so do your homes and outposts; land beyond every reach is nobody's. Land follows whoever holds its town. Nothing is saved, so it is safe to change at any time. With RimPacts, its own territory is used | On |
| The world map | Show territory on the world map (under the one above) | Each faction's land shaded in its colour; a town held until the peace paler and cross-hatched. The same switch as the button among the world map's buttons | On |
| The world map | Territory shading (under the one above) | How strongly the land is shaded: 10% to 60% | 30% |
| The world map | Crossing others' land is slower (under Factions hold land) | Your caravans, vehicle convoys and boats on another faction's land or coastal water take each step a fifth longer and wait 2 hours at the border each time they enter, unless you have a passage treaty or an alliance with them; your client states' land is free. Its pane says so, and its arrival time counts it. Off: crossing costs nothing, so a passage treaty grants nothing more | On |
| The world map | Boats can be held in others' water (under Territory) | A faction that catches a boat of yours under water off its coast, with no passage treaty or alliance, tells her to leave. If she cannot, or her people choose to wait, they hold her at their nearest port for about ten days, her crew with her, and paying gets her back sooner. Off: she is only told to leave, and their trust in you still falls | On |
| The world map | Travellers can lose their way in the dark | A caravan crossing the world map in the dark, off a road or river, on ground your colony has not crossed in the last year, with nothing to steer by, goes up to 15% slower: in full on open ground, half elsewhere. Everyone's caravans do. Its pane says so, and its arrival time counts it. Off: nobody loses their way | On |
| The world map | Help from other factions can be shot down on its way | Enemies of those who help you have missiles at their larger towns, and radar stations that warn them. What you ask for may be lost on the way, with what you paid. You are told the danger first and can have them go round. Off: everything gets through | **Off** |
| The world map | Enemies may go after those who came down (under the one above) | Whoever shot a helper down sometimes sends people to the crash site, some hours after you get there. You are told as you arrive | **Off** |
| The world map | Enemy air defences fire at your aircraft (with Vehicle Framework) | The missiles at enemy factions' larger towns fire at your aircraft within their reach on the world map. You are asked before it goes where you know of some; one with nobody aboard goes by the two settings below. A hit can bring it down with everybody aboard | **Off** |
| The world map | Crewless aircraft ignore air defences (with Vehicle Framework, under the one above) | An aircraft with nobody aboard flies its round whatever air defences you know of lie on the way, and says when it flies into them | **Off** |
| The world map | Most risk a crewless aircraft takes (with Vehicle Framework, under the one above) | An aircraft with nobody aboard flies on when the chance of a hit on its next leg is no more than this, and says so; with more it stays, says which sites, and flies on once the way is clear. 1%, 5%, 10%, 25% or 50% | **5%** |
| The world map | Air defences sometimes fire at friends by mistake (with one of the two on) | Air defences that cannot tell whose an aircraft is may fire at it, though it is a friend's. First they call it on guard: an answer from aboard (or, with nobody aboard, from home or a subpersona) names it, and so does a transponder answering everyone. One they cannot name fires only when it jams or comes in close. Your own batteries do the same to friends flying in, unless somebody is on radio watch at a station with the aviation transceiver. Hold fire rules yours out | **Off** |
| Fire, gas and launches | Fires give off carbon monoxide | A fire under a roof adds carbon monoxide to its room. Off, fires add none, and a starved fire cannot flare up; other sources, such as an engine's exhaust, go on | On |
| Fire, gas and launches | People keep out of smoke and carbon monoxide | Nobody goes by themself where the air would harm them, and anyone caught in it gets out. Firefighting, rescue, care and your orders still go in | On |
| Fire, gas and launches | Fires in closed rooms run out of air | A fire in a closed room burns low and can go out; an open door or vent feeds it | On |
| Fire, gas and launches | Opening the door on a starved fire can make it flare up | Flame can burst through the doorway of a hot room with no air left, and badly burn whoever is there. The door puffs smoke first, and an alert names it. Needs the setting above | On |
| Fire, gas and launches | Launch smoke | How much smoke a missile or rocket leaves as it launches: Low, Normal or High. More makes thicker columns that stay longer. When a map holds a lot of launch smoke, new launches lay less, so a salvo never slows the game | Normal |
| Fire, gas and launches | Launch backblasts hurt people | A missile that lights in its launcher burns and stuns anyone close, less the further away, and sets plants close by alight; buildings are not harmed, and the reach is drawn round a selected launcher. A launcher with a silo throws its missile out cold and has none. Off: launches harm no one | On |
| Fire, gas and launches | Two keys to launch a strike | A strike missile fires only once two of your people, each awake, calm and willing to do violence, have turned their keys at the silo; the two nearest are called to it, and Stand down calls the launch off. Aboard a submarine two of her crew must be able. Interceptors still fire by themselves. Off: a strike fires on your order alone | On |
| Fire, gas and launches | What our nuclear warhead does to a town you cannot see | When one of our nuclear missiles comes down on a town with no map open. Heavy losses: the town stands but loses many people. Destroyed: the town is gone and its faction loses it. A ruin: the town is gone, but its ruin stays for a caravan to salvage, through its wreckage and fallout. A town you have a map of always takes the strike itself. Also a setup question | Heavy losses |
| Fire, gas and launches | Radiation from nuclear blasts | Small nuclear weapons from other mods (InterRim Ballistic Missile's mini-nuke, the nuclear boiler) give a radiation dose at the flash, falling with distance and cut by roofs, stone and rock, with a letter naming who took one; some leave fallout on the ground round the blast and downwind, fading slowly, shown by the fallout overlay (bottom right; with Dubs Rimatomics, once its radiation detectors are researched). Needs D'thorga Medical's radiation model | On |
| Fire, gas and launches | Radiation from antimatter blasts | Antigrain shells, traps, charges and warheads give a radiation dose at the flash, with no fallout. Needs D'thorga Medical's radiation model | On |
| Fire, gas and launches | When a radioisotope generator or cell is broken | What may happen when a radioisotope generator, or a radio station with a radioisotope cell in it, is destroyed or damaged below a third of its health. **Mild**: the capsule always holds. **Realistic**: only an explosion or a fire over 1,000 °C can crack it, one time in ten. **Harsh**: breaking it always cracks it. A cracked one leaves radioactive dust and no fuel | Realistic |
| Fields and weather | Weather card | Where the small card with the days ahead stands: top right, top left beside the list of goods, the right edge, or off. Shown while a mod has a weather instrument (D'thorga Weather) | Top right |
| Fields and weather | Warn of frost (shown with the one above) | The evening before a night cold enough to cost you crops, a letter says which, about how many, and which are safe | On |
| Fields and weather | Say when it is safe to sow (shown with the one above) | Once a spring, a letter when the home's usual last killing frost has passed, none has come since, and the weather station sees no frost tonight. It needs a year of the home's own frosts | On |
| Fields and weather | Rain soaks open fields | Rain wets the soil crops grow in outdoors within the hour, as it wets the ground under vehicles, and wet soil only ever helps crops. With Dubs Bad Hygiene it fills Dubs' own irrigation (needs its Rain irrigation option on), which Dubs dries; without it, soaked open ground is up to 1.8 times as fertile, falling back as the ground dries. Changes at once | Off |
| Speed and logs | Quicker checks of what things can do | The game takes a lock each time it finds that a thing lacks a feature it asked about, and then looks through all the thing has. This gives the same answer without the lock, and without the looking for each feature no mod builds on, for every mod's questions as well as the game's. Changes nothing in play but the time taken, and takes effect at once | On |
| Speed and logs | Quiet places rest by themselves | A place none of your people have been to for a day, a home as well as any other, rests by itself: everything there stands still and costs nothing until you look at it, something happens there or someone arrives. Off: a place rests only when you press **Let this place rest** on the world map | On |
| Speed and logs | People live on in resting places | When a resting place wakes, its people and animals have eaten from its storage (going hungry if it ran out), healed a little, grown older and filled with milk, wool and eggs. Off: they stand still while it rests. Plants and food spoiling are made up either way | On |
| Speed and logs | Keep the game's log going after its message limit | Turns the game's log back on when it stops at 10,000 messages, at most 25 times a session, with a line naming the message that filled it | On |
| Speed and logs | Say when D'thorga code was part of an error | After an error whose trace shows D'thorga code or a D'thorga patch on its path, writes one line saying so, so a report reaches D'thorga too. Never says D'thorga caused it. Once per kind of error, at most 50 a session | On |
| Speed and logs | Write a colony mood file at each save | Writes every colonist's, slave's and prisoner's thoughts to `PhobosSnapshots/ColonyMood.xml` in the RimWorld user folder, for the mood report in D'thorga Companion and phobos-modkit. Changes nothing in play. Settings from before 0.889.0 keep it on | Off |
| Speed and logs | Show gases at the mouse (dev mode; shown only there) | A label at the mouse names every gas in that cell's room | Off |
| Speed and logs | Write every Def with all patches applied at the next start (dev mode; shown only there) | For mod developers: one file, `PhobosPatchedDefs/PatchedDefs.xml`, then it turns itself off | Off |
| Detailed logs | Verbose logging: everything, and Verbose: one tick per log | Extra detail in the game's log for chasing a fault, for everything or one part at a time; capped so it cannot flood the log | Off |
| Testing | Note features as they are seen working (for testing) | The first time each feature is seen working in a session, writes one line to `PhobosSnapshots/SeenInPlay.jsonl` in the RimWorld user folder and one to the log, for the Tests page in D'thorga Companion. A line says the feature ran without an error, never that it looked right. Changes nothing in play | Off |
| Testing | Say when a listed test happens (dev mode only) | With the notes above and dev mode on, a message in the corner the first time in a session that something on the test list happens. Needs the test rows our install script writes into the installed mod; a Workshop copy has none and says nothing | Off |

### D'thorga Vehicle Systems (with Vehicle Framework)

| Page | Setting | What it does | Default |
| --- | --- | --- | --- |
| Which vehicles | Every vehicle with a fitting design / Only D'thorga vehicles; a tick per vehicle mod and per kind | Which vehicles get systems. **Needs a restart**; turning vehicles off is safe | Every vehicle, every mod and kind |
| Systems | Figures only | Systems show their state but cause no wear, breakdowns, refusals or slowing, a building's machine included, and raiders do not come by aircraft. Battle damage and the dangers on other pages keep their own settings | Off |
| Systems | A tick per system (battery, cooling, oil, driver and the rest) | Switch one system off everywhere | All on |
| Engines and driving | How engines and drivetrains work: Drivetrain off / Drivetrain shown, speeds unchanged / Full drivetrain | Whether engine power and grip slow a vehicle (down to a crawl, never below 15% of its speed) | Full |
| Engines and driving | Fuel use follows engine load | Laden climbs burn more, empty road runs less, idling about half, and whatever the engine drives costs fuel. At an ordinary cruise the author's rate. Off: the author's flat rate, and working vehicles' own fixed rates | On |
| Engines and driving | Accessories load the engine | What the engine drives besides the wheels takes its power: the alternator, the radiator fan when hot, the air conditioner, the air brakes' compressor, a tanker's pump. Less power for driving, a little more heat, and more fuel with load-following fuel | On |
| Engines and driving | Brakes heat and fade on descents | On the world map hills go up and then down; going down, the engine holds a vehicle back (more with an exhaust brake, or the compression brake every diesel of 250 kW or more has) and the brakes take the rest, which heats them; hot brakes fade, so a laden vehicle slows. Off: descents still wear the pads but never heat them | On |
| Engines and driving | Fuel thickens in deep cold | Below about -8 °C chemfuel gels and the engine will not start | Off |
| Engines and driving | Fuel filters clog | A vehicle's fuel filter clogs as it burns fuel, faster on stale depot fuel; clogged, the engine gives three quarters of its power until the engine service changes it | On |
| Engines and driving | Blocked fuel filters stop engines | A blocked fuel filter starves the engine, which stops and will not start; an aircraft's engines stop in the air too | Off |
| Engines and driving | Thin air at height | The higher the country, the less power an engine without a turbocharger and a gas turbine have, the more a helicopter needs to hover, and the less a radiator cools. Your own vehicles with the full drivetrain model only. Off: everywhere is sea level | On |
| Engines and driving | Rain, snow and ice take grip | Wet and frozen ground takes grip on hills, in mud and when towing | On |
| Engines and driving | Rough ground wears tyres and suspension | Up to three times the tyre wear off the roads | On |
| Engines and driving | Vehicles you did not send pass over your traps | A vehicle of yours driving without your order (a bay trip, a run, a tow, a caravan setting off) never sets off a trap; enemy vehicles still do | On |
| Engines and driving | Vehicles without the drivetrain model can tow | Lets other vehicles tow on a plain rule | Off |
| Engines and driving | Vehicles that tow take a wider way round | A vehicle towing keeps off walls and fences, and looks for another way where its trailer would not fit | On |
| Engines and driving | Vehicle effects | Off, Light or Full: faults show as smoke in the colour of what burns (blue oil, black fuel, white steam), sparks and drips; Light thins the rest, Off draws nothing | Full |
| Engines and driving | Headlights light the ground | Switched-on headlights light the ground at night; off if many vehicles slow the game | On |
| Engines and driving | Lights switch themselves | Headlights light while driven at night, work lamps while parked at night with people near (on battery only above half charge); off, the buttons switch them by hand | On |
| Engines and driving | Jump-start leads must be crafted | A jump-start needs a jump-start kit | On |
| Engines and driving | Every vehicle carries a booster pack | No kit or pack needed | Off |
| Aircraft: flying | Aircraft fuel follows the engines | An aircraft burns its author's rate flying about or cruising in good order; a hover or a climb burns more, a worn engine and what is switched on a little more, and idling on the ground with a pilot aboard burns fuel too. Off: the authors' flat rates | On |
| Aircraft: flying | Aircraft fly at real speeds between places | Every aircraft crosses the world map at its real cruising speed, a tile counting as about 30 km (the Osprey about 15 tiles an hour), and burns less fuel an hour to match, so its range does not change. Aircraft with no real figure fly at a third of their author's speed. Off: as fast as their authors made them, about three times their real speed | On |
| Aircraft: flying | Cruising height between places | Each stretch of a flight between places is flown at a height of its own: over the highest ground on the way, lower where the engines cannot climb at the aircraft's weight or someone aboard has no oxygen. A jet flown low is slower and thirstier; a stretch over ground too high to climb is refused before launch. Your own aircraft with cruising figures only. Off: every flight is flown as its author made it | On |
| Aircraft: flying | When an aircraft is too heavy or too hot to lift off, hover onto its pad or land at a journey's end | Refuse it (use the runway, or lighten it) / allow it, at a cost to the engine / allow it, with a warning only | Refuse it: use the runway, or lighten it |
| Aircraft: flying | Blind take-offs: warn only | An aircraft with broken or unpowered instruments may take off at night or in fog, with a warning | Off |
| Aircraft: flying | Crews feel thin air when oxygen fails at height | Everyone aboard a high-flying aircraft whose oxygen is shot out is short of breath for a few hours | Off |
| Aircraft: flying | Rough landings | An aircraft landing blind, or with its flight controls shot about, may come down hard and damage its landing gear; a working autopilot halves the risk. Landing in the dark with no landing lights and nothing lighting the ground carries the same risk, autopilot or not. Never harms the crew | On |
| Aircraft: flying | Stock helicopters fly over the map | The Cherokee, the Louie and the Mosquito take off, fly about, hover, circle and land on the map as the Osprey does, and leave and arrive flying; their pictures were drawn for flying straight off the map, so a hover may look a little odd. Off: they fly as their authors made them | Off |
| Aircraft: flying | Aircraft kept off the ground may attack and land | Aircraft made never to travel the world map on the ground (the C-17 Globemaster III, the Warbird, the Smuggler) can attack a town, landing at its edge, in its centre or where you choose, and can land on open ground to wait there until they take off again. Any aircraft that cannot go somewhere says why. Off: they go only where their authors allowed | On |
| Aircraft: engines | Damaged turbine engines give less power | A damaged turbine gives from half its power, badly damaged, to all of it, sound, so a shot-up aircraft flies, climbs and hovers weaker before an engine stops | On |
| Aircraft: engines | Lopsided thrust unsettles twin jets | A twin-engined jet with one engine out or weaker dodges less fire and burns a little more fuel. Helicopters and the Osprey are not affected | On |
| Aircraft: engines | Fuel and oil faults stop aircraft engines | Each aircraft engine has its own fuel pump, oil pump and sump: a ruined pump, fuel frozen after hours high in deep cold, or an engine run without oil pressure stops it. With every engine stopped on the world map, or no fuel left, an aircraft glides to the best place it can reach, or crashes where there is none. Off: shown, but nothing stops | On |
| Aircraft: engines | Stopped engines must be relit in the air | An aircraft engine that stops between places for want of fuel does not run again by itself: it is relit, one engine at a time, a jet's only below 6,000 m, and a helicopter's only with another engine running or some battery left. An aircraft that glided down then takes up its journey if it can. Off: an engine runs again as soon as fuel reaches it | On |
| Aircraft: engines | Aircraft engines start one after another | Turbines light one after another, a few seconds each, and the aircraft may not take off until all are running | On |
| Aircraft: engines | Turbine compressors get dirty | A turbine's compressor slowly gets dirty as it runs, faster on rough ground, costing up to 5% of its power and about 2% more fuel until a mechanic washes it with water. Jets, helicopters and turbine tanks | On |
| Aircraft: engines | Intake separators | Turboprops and helicopters get a Dashboard switch that keeps out half the dust and grit for about 3% more asked of the engines, automatic by default; a fitted inlet barrier clogs on rough ground until a compressor wash cleans it | On |
| Aircraft: weapons, dangers | Flares can start fires | A flare that burns out over dry ground may start a fire there; never in rain or snow, under a roof, on water, or on bare rock or floors. Fires can spread to crops and buildings | Off |
| Aircraft: weapons, dangers | Sights and weather affect an aircraft's aim | A damaged or basic sight misses more; so does every aircraft at night without a night sight, and in rain, fog or snow, with a working radar giving back half | On |
| Aircraft: weapons, dangers | The Dead Man's Switch - Expedition's air defence sees aircraft (shown with that mod) | Its radars track aircraft in flight on the world map and may fire; a launch towards a defence asks first | On |
| Aircraft: weapons, dangers | Aircraft may drop very large bombs | A bomb of several tonnes over a cargo aircraft's ramp fells a wide circle of trees and kills or badly hurts anyone in the open there, yours too. The preview counts your people in it before you order it. Off: none leaves an aircraft. No aircraft carries one yet | On |
| Aircraft: weapons, dangers | Some cluster bomblets fail to go off | About one bomblet in twenty does not go off and lies on the ground. It goes off under anyone who steps on it, yours too, days later. A builder with Construction 5 can make it safe. The C-27J Spartan carries cluster bombs | Off |
| Aircraft: weapons, dangers | Aircraft can be shot down over a map | Hits wear an aircraft's flight controls, engines and airframe, and one that can no longer stay up comes down. With somebody at the controls you choose the ground it slides to a stop on; everyone aboard is hurt, and its fuel may burn. It holds for everyone's aircraft. Off: only lost engines, fuel or crew bring one down | On |
| Aircraft: weapons, dangers | Height protects aircraft from guns (Combat Extended) | With Combat Extended, a weapon reaches an aircraft over a map only if its range covers the straight line up to it, so one circling wide is beyond rifles. Its own guns lose the same reach down, and a burst on the ground does not touch it. It holds for everyone's aircraft, from any mod: another mod's counts as 60 metres up, and a helicopter's short guns can no longer hit the ground. Off, or without Combat Extended: an aircraft is shot at as if it stood on the ground | On |
| Airdrops and sling loads | Airdrop landings can hurt and damage | People landing by parachute are hurt at the real rate (about 5 in 1,000 jumps, more at night, in wind, with heavy kit, on first jumps and when dropped low); cargo and vehicles now and then land hard. Off: everything lands unharmed, still carried by the wind | On |
| Airdrops and sling loads | Vehicles may drop with their crew inside | A vehicle dropped by parachute keeps its crew inside, as Soviet airborne troops did in 1973 and 1976; they are hurt far more often than a jumper. High risk. Off: a vehicle with people inside stays in the hold | Off |
| Airdrops and sling loads | Packers' skill decides whether canopies fail | Parachutes and drop rigs carry the quality of the person who packed them, and a badly packed one can fail: a jumper lands roughly on the reserve, cargo or a vehicle lands hard. Off: canopies never fail | Off |
| Airdrops and sling loads | Aircraft may pull vehicles out low over a strip (LAPES) | An aircraft built for it (the C-27J) flies a few feet over a clear strip and an extraction chute pulls a vehicle out of its ramp to slide to a stop: no drift, a harder landing, and now and then the aircraft strikes the ground. Off: the order is not offered | On |
| Airdrops and sling loads | Other authors' aircraft use D'thorga airdrops (the C-17, C-130 and C-295) | The C-17 Globemaster III drops with real parachutes, wind and landings in place of its own airdrop. The C-130 Hercules and C-295 keep their own drops over a map, and can also drop on the world map. Any fault in a drop of D'thorga's is D'thorga's. Off: they work exactly as their authors made them | Off |
| Airdrops and sling loads | The C-130's and C-295's own drops follow D'thorga's wind and landings (shown with their mod) | Loads these aircraft drop over a map by parachute scatter with the wind, and people and vehicles can land hard at D'thorga's odds. Parachutes stay free; flares, drops without parachutes and the passes stay theirs. An update of theirs may switch it off by itself. Off: their drops are exactly as their author made them | Off |
| Airdrops and sling loads | Chinook, Caracal and Griffon: whose cargo hook (shown with Transport Helicopters) | Ours lifts a vehicle on a sling (11,793 kg on the Chinook, 4,750 kg on the Caracal, 2,000 kg on the Griffon); their author's carries a cargo net of goods or downed people. Ours only, theirs only, or both. **Set down any net before switching theirs off.** Needs a restart | Ours only |
| Airdrops and sling loads | Chinook, Caracal and Griffon: whose searchlight (the same) | Ours is a searchlight fitting under the nose, switched by hand, drawing on the battery; their author's is aimed by the co-pilot and dazzles. Ours only, theirs only, or both. Needs a restart | Ours only |
| Airdrops and sling loads | Hot days lift less / A ground crew hooks the load up / Weather can ground a lift / Slung loads fly slower and burn more / Emergency release and drops | Each sling rule on its own | All on |
| Steam and electric | Realistic feed water | Off: a water stop draws a tenth of the real tender | Off |
| Steam and electric | Boiler explosions | A boiler without a fusible plug explodes when run dry | Off |
| Steam and electric | Battery fires | An overheated traction battery catches fire | Off |
| Steam and electric | The Lightning runs on batteries | D'thorga Vehicles' Lightning becomes electric | Off |
| Dangers and raids | Boats can be trapped under ice | A submarine under sea ice on the world map cannot come up, raise a mast or launch where the ice is thicker than its hull can break; a trapped boat breathes stale air until it reaches thinner ice | On |
| Dangers and raids | Hulls can flood and be lost below their depth | A hit on a submarine's pressure hull lets water in, faster the deeper she is; with too much aboard, or too deep for her damaged hull, she blows her tanks and comes up. A compartment shut off by its watertight doors floods by itself, and drowns anyone left in it | On |
| Dangers and raids | Flammable tank loads explode | A destroyed tank of something flammable explodes, more violently the fuller; off, it only spills | On |
| Dangers and raids | Ammunition aboard can cook off in a fire | With Combat Extended's ammunition: a burning vehicle's ammunition can explode, and a tank's turret can be blown off | On |
| Dangers and raids | Other factions' vehicles burn as yours do | A fire on a raider's or a trader's vehicle wears its parts as on yours. Off: only their ammunition cooks off | On |
| Dangers and raids | Fire underneath burns fireproof vehicles' tyres and hoses | A fire beneath a vehicle built never to catch fire (tanks, trains) still burns its tyres or tracks, belts and hoses | On |
| Dangers and raids | Your crews get out of a burning vehicle | Once it has stopped, and never in the air; off, they stay aboard until ordered out | On |
| Dangers and raids | Burnt tyres can light again | Tyres smoulder about two game hours after a fire is put out and may catch again, unless it rains | On |
| Dangers and raids | Burning tyres can burst | A high risk: a burning tyre may burst, hurting anyone within about two cells | Off |
| Dangers and raids | Breaking glass cuts the people behind it | When a cab's glass breaks, the people behind it take small cuts, now and then an eye | On |
| Dangers and raids | Vehicles' glass cracks and breaks | A closed cab's glass breaks from hits, blasts, fire and a strike; gone, the cab is open to the weather until re-glazed with panes from the glass chain | On |
| Dangers and raids | Loose vehicles slide on a ship's deck | A high risk, on from the start because an alert and the chains give fair warning: a vehicle aboard a gravship that nobody chained down slides when she burns hard or is rammed (with Hard Burn) or lands badly, and hits people and machines with its full weight; it can kill. Off, it stays where it is parked | On |
| Dangers and raids | Beaten armour throws spall inside | With Combat Extended: a round that gets through a vehicle's rifle-proof or heavier plate breaks the inside loose, which can wound the crew behind it and hole parts inside; a spall liner catches most of it | On |
| Dangers and raids | Also on other mods' vehicles | Spall on other mods' tanks and armoured cars too, whoever owns them; off, only D'thorga vehicles | On |
| Dangers and raids | Heavy hits shake spall loose | A shell bursting against the plate, or a round that nearly got through, knocks one piece loose | On |
| Dangers and raids | Raiders may arrive by aircraft | Raiders of an industrial or better faction may come in aboard one of our aircraft (the Osprey), which puts them down near the colony and leaves; shot down or with its crew lost on the ground it is wrecked, never yours. With Enemies plan their raids and Towns feel their losses, a raid comes that way only from a town with aircraft at home that can fly there and back, and one shot down is lost to that town. Off: raids never arrive that way | On |
| Dangers and raids | Enemy vehicles may carry fittings | Other factions' vehicles may come with fittings and a tune, kept if captured | On |
| Dangers and raids | Exhaust in closed rooms | An engine or generator running indoors fills the room with carbon monoxide; in a closed single garage it is dangerous within about an hour and a half. With D'thorga Medical, breathing it poisons people | Off |
| Repairs, service and fittings | Destroyed parts need replacing | A part at 0% needs supplies and a mechanic before repair | On |
| Repairs, service and fittings | Replacing an engine or transmission costs / Replacing any other part costs | The share of the part's materials a replacement takes | 100% / 50% |
| Repairs, service and fittings | Field fixes | Patch leaks and shorts, and re-fit a thrown track or wrecked wheel, away from a base | On |
| Repairs, service and fittings | Low oil calls for a service | A service falls due once oil is below 60% | On |
| Repairs, service and fittings | A failing turbocharger can damage the engine | A turbo that fails with the engine running takes 15% of the engine's health once | On |
| Repairs, service and fittings | This colony: services take raw materials instead of kits | Saved with the colony. On: services take steel, components and chemfuel instead of kits | Off (on for a colony from before kits) |
| Repairs, service and fittings (dyno bay trips) | Vehicles are taken to a dyno bay for repair by themselves | A land vehicle with work that sends it is driven to a dyno bay, repaired and driven home | On |
| Repairs, service and fittings (dyno bay trips) | What sends a vehicle to a dyno bay | Bay-only work alone; broken, or bay-only work; any repair or service due | Broken, or bay-only work |
| Repairs, service and fittings (dyno bay trips) | A vehicle that cannot drive is towed to the dyno bay | A vehicle with the recovery winch fetches it and tows it into the bay's reach | On |
| Repairs, service and fittings (dyno bay trips) | Light vehicles that cannot drive are pushed to the dyno bay by hand | With no tow vehicle free, colonists who haul push it there, six at most | On |
| Repairs, service and fittings | Tunes, changes of grade and heavy overhauls need a dyno bay | Tunes, grade changes, head machining and turbine overhauls wait for a powered dyno bay in reach | On |
| Repairs, service and fittings | Vehicles too big for a dyno bay | A vehicle this long or longer (such as a large cargo plane) has its bay work done where it stands | 20 cells or longer |
| Repairs, service and fittings | A tank needs upgrades for compartments | Off: every liquid tank has three compartments free | On |
| Repairs, service and fittings | Time to fit and tune / Materials to fit and tune | Quick, shorter, standard or long; light, standard or heavy | Standard / Standard |
| Repairs, service and fittings | Bigger vehicles cost more to fit and tune | Scales fitting costs by weight | On |
| Repairs, service and fittings | Colonists on one vehicle job | How many may share one service, repair, upgrade, set-up, hitch or rig at once: by size 2, 3 or 4, one or two fewer or more | By size (2, 3 or 4) |
| Cabs, camps and caravans | Passengers feel the cab | Moods about a warm or cold cab | On |
| Cabs, camps and caravans | Every closed cab has climate control | Gives climate control to every closed cab, not only modern ones | Off |
| Cabs, camps and caravans | Walk-in cabins | Colonists can walk into a vehicle's cabin (the Osprey's) to wait, rest or tend the wounded, on the ground or in flight | On |
| Cabs, camps and caravans | Hotboxing | A rider whose drug policy allows a smoked drug may light up aboard; in a closed cab the others share the high, and a high driver drives slower | On |
| Cabs, camps and caravans | People use parked vehicles | Colonists go to parked vehicles by themselves: to sit with the radio, for a hotbox session, to warm up or nap in the cab, and to eat and drink from its stores when the map has nothing else. Each vehicle's "Open to the colony" switch keeps one for the road | On |
| Cabs, camps and caravans | Visitors may flatten the battery | On, a visitor's radio plays on until the battery is flat; off, they turn it off at barely enough to start | Off |
| Cabs, camps and caravans | Field kitchens cook in a caravan | Once a night, while a caravan rests, its cooks make simple meals from raw food at a field kitchen it carries, up to twenty a cook | On |
| Cabs, camps and caravans | Trailers can dump waste on the ground | A shower trailer's waste tank has a dump valve that runs its waste onto the ground as Dubs Bad Hygiene's sewage; off, the button is hidden (Dubs Bad Hygiene) | On |
| Cabs, camps and caravans | Night heater at camp | A vehicle whose night heater switch is on keeps its cab and engine warm at a caravan's camp, and for someone asleep in its cab bunk on a map, for fuel | Off |
| Cabs, camps and caravans | Run-down house batteries freeze | A lead-acid house battery left run down in deep cold freezes, with a warning first, and is lost after about half a day; off, it never freezes | On |
| Cabs, camps and caravans | House batteries wear | A lead-acid house battery loses capacity as it is used, faster drawn deep or left run down; off, it never wears | On |
| Cabs, camps and caravans | Drive through the night | Vehicle caravans keep going at night while every vehicle has a rested driver, swapping tired drivers for rested passengers; journeys take about half the time. Each caravan also has its own switch | Off |
| Cabs, camps and caravans | Choose how to meet an ambush | A driving convoy that is ambushed may stop and fight, drive through, turn back or pay people to let it by; driving out is a chance that rises with speed and armour, paying one that rises with your best speaker, and a failed one is the ambush. Off: always fight | On |
| Cabs, camps and caravans | Trailers on wrecked gear crawl | A vehicle towing a trailer on a wrecked axle or tyres keeps a quarter of its speed, and the damaged gear wears further | On |
| Cabs, camps and caravans | Insects in test holes | A drill rig's test hole on the road can break into insect tunnels, as the game's deep drills can; on, a test hole brings up 4 portions, off 3 | Off |
| Cabs, camps and caravans | Heavy vehicles bog on soft ground | A vehicle over 12 tonnes laden sinks on swampy or very wet flat tiles and sticks in time; a winch, a tow, waiting or 10 stone chunks free it | On |
| Cabs, camps and caravans | Litters collect downed enemies as prisoners | With **Take casualties aboard** on, a vehicle's litters also take downed enemies who could be captured, and each becomes your prisoner as they are put aboard: their faction thinks less of you. Off: an enemy is taken only when you order it | On |
| Cabs, camps and caravans | Warn before a parked vehicle is lost | Days of warning; 0 turns it off | 3 days |
| Cabs, camps and caravans | Destroyed vehicles leave a hull | A vehicle destroyed on a map leaves its hull, which gives salvaged vehicle parts worth a quarter of the vehicle | On |
| Cabs, camps and caravans | Lost convoys stay where they stopped | When a convoy's last colonist dies on the road, its vehicles and cargo stay on the world map for a caravan to come back for | On |
| Cabs, camps and caravans | Depots weather | In frost or a very wet climate, a depot's vehicles wear a little each day and its loose fuel cans slowly leak | On |
| Cabs, camps and caravans | Stored fuel goes stale | Fuel kept in a depot more than about three months goes stale, a hundredth a day; fresh fuel freshens it | On |
| Cabs, camps and caravans | Hostile neighbours find depots | A depot within six tiles of a hostile settlement is found and emptied, sooner the closer it is | Off |
| Remote control, contracts | Crewless supply runs need radio reach | With the radio framework: a supply truck with nobody aboard must stay in reach of home all the way, or only to set off and at stops | All the way |
| Remote control, contracts | A crewless supply truck out of reach | It holds where it is, carries on, or turns back to its last stop | Holds |
| Remote control, contracts | Crewless aircraft need a radio link | An aircraft flying its round with nobody aboard keeps its leg only while its radios reach home, straight or through a repeater; lost, it circles, then gives up and flies home | On |
| Remote control, contracts | How long it circles without a link (under the one above) | How long it circles waiting for the link before flying home: 0.5, 1, 2 or 4 h; its fuel can cut it short | 1 h |
| Remote control, contracts | How often settlements offer contracts | Settlements hire your vehicles for deliveries and work on site; the figure is beside the game's trade requests, in quarters from never to 300% | 100% |
| Remote control, contracts | Enemies may wait at contract sites | The place where a broken-down vehicle or a hurt traveller waits may hold the game's rescue threats, where violent quests are allowed. People can die there | Off |
| Remote control, contracts | Vehicles follow a leader, run loops and fly rounds by themselves | A vehicle with the route kit follows a crewed leader (four at most) or runs between two stops, with nobody aboard; an aircraft flies a round of places with its pilot aboard. Off: none does, and one doing so stops | On |
| Remote control, contracts | Mechanitors can drive vehicles | With Biotech: a vehicle with the mech control link, linked to a mechanitor, is driven by them through their bandwidth (1, 2 or 3 by size). Off: none is, and one driven so stops | On |
| Remote control, contracts | Remote guns fire on their own | A gun that no seat works, on a vehicle with the remote control kit, fires by itself without a station's picture. Off: only while a station has the picture | Off |
| Remote control, contracts | Remote control of vehicles by radio | A vehicle with the radio's control kit can be driven from a radio station with nobody aboard, and does what you chose when its link is lost. Off: none is, and one driving stops | On |
| Remote control, contracts | Vehicles driven from afar keep to radio cover | A vehicle driven from a station prefers a way its stations reach, going round ground where it would lose its link. Off: it takes the way it would with a driver | On |
| Display, sound and stories | How much to show | Plain, Operator or Engineer | Plain |
| Display, sound and stories | Keep Vehicle Framework's own Health tab | Keeps their list instead of ours | Off |
| Display, sound and stories | Show the fleet button on the bottom bar | The fleet board | On |
| Display, sound and stories | Flow marks on the systems schematic | Looks only: small marks drift along the schematic's pipes while something flows. Off: colour alone shows it | Off |
| Display, sound and stories | Vehicle system sounds on other mods' vehicles too | The vehicle systems' sounds (a tyre bursting, an engine knocking, the warning chime) play on any vehicle running them. Off: only D'thorga's own vehicles | On |
| Display, sound and stories | Vehicle messages nobody asked for | Every message; Only troubles (breakdowns, fires, damage, losses and threats); None: letters only. Answers to your own orders and letters always show | Every message |
| Display, sound and stories | Letters for troubled journeys | When a vehicle comes back to a map after a journey on which it broke down, was stranded or someone aboard was hurt, a letter says how it went. Every journey goes in the vehicle's logbook either way | On |
| Command bar | A vehicle's switches on the command bar | Lights, heaters, radar, windows and standing orders: one tile that opens the Dashboard / one tile that opens a list / a button each, drawn small when the bar is full / a button each, always full size | One tile that opens the Dashboard |
| Command bar | A tick for each tile (**Attack runs: one tile**, **Flight planning: one tile** and the rest) | Buttons of a kind share one tile with a list. Off: each stands on the bar by itself. Take off, land, every stop and every emergency always do | All on |
| Command bar | Your pins and presets | How many buttons you keep on the bar (right-click a tile) and how many switch presets you saved (**Presets** on the Dashboard), and a button that lets every pin go | None |
| Removing | Remove the added parts from this colony's vehicles | The button to press before removing the mod | |

Per-vehicle figures (battery, alternator, engine heat, empty mass and more) are in **Vehicle Framework's own settings**, each
vehicle's page.

## More

- The player guide: [getting started](../../docs/player-guide/getting-started.md) and the five vehicle chapters, from [vehicle
  systems](../../docs/player-guide/vehicle-systems.md), each with what is tested in game.
- [The changelog](CHANGELOG.md): what changed in each version, with each version's checks.
- For modders: [vehicle systems for modders](../../docs/vehicle-systems-modding.md) (the vehicle systems' Defs, loadouts and
  schema) and [D'thorga Framework for modders](../../docs/framework-modding.md) (gases, oxygen, the health layer, care choices,
  protective-gear lines, parts bills and the shared helpers); the other mods' pages are [mod by
  mod](../../docs/modding/README.md).

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of
Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

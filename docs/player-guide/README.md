# D'thorga player guide

<img src="../reference/images/dthorga-crest.png" alt="House D'thorga's crest: a red fluffy dragon on all four legs on a dark shield" width="160" align="right">

Start here. House D'thorga's mods for RimWorld 1.7 (also spelt **dthorga**, without the apostrophe) add vehicles that need looking
after, working trucks and trailers, burns and smoke that matter, doctors who act on their own, factory automation,
machines that work your fields, a fertiliser works, a weather station, a water tap, fixes for others' mods, and radio. This guide says what each mod does, what to
build first and what goes wrong, mod by mod. Each mod's README holds its
requirements and every setting and figure; its changelog, what changed.

![A small colony at dusk: a tanker truck by a radio mast, a lit tent, a tractor and a helicopter over the valley](banners/front-door.png)

## Read this first (gotchas)

- **What the owner has seen working in a real colony is listed on [Tested in game](tested-in-game.md).** The owner plays more
  than they report, so a feature missing from that list may well work.
- **Short of time?** Each mod's main chapter opens with **The five-minute version**: what it is, the first steps and what bites.
- **Nothing is on the Steam Workshop yet.** Every mod installs from source today: see [getting started](getting-started.md).
- **RimWorld 1.7 only.** No mod here supports 1.6.
- **D'thorga Framework goes first.** Every other D'thorga mod needs it, loaded above them. Each mod's About file asks for the
  right order, so RimSort and the game's own sorter get it right.
- **Back up your save before adding or removing any mod.** Your saves live under AppData, which most cloud sync tools skip.
- **A few settings are best decided before you start a colony**: which vehicles get the vehicle systems, the radio's map scale,
  and whether colonists fetch their own painkillers. The list is in
  [getting started](getting-started.md#settings-to-decide-before-a-colony).
- **Every mod is safe to add to a running colony. Removing one may need a step first.** The steps are in
  [getting started](getting-started.md#removing-a-mod).

## The mods

Twelve mods. **Needs** is what must be switched on with it, or the mod does not work.

| Mod | What it does | Needs | Chapter |
| --- | --- | --- | --- |
| [D'thorga Framework] | The shared library; with Vehicle Framework, every vehicle needs looking after | Harmony | [Home power and machines](home-power-and-machines.md), [Vehicles] (five chapters), [Camping], [Identity] |
| [D'thorga Vehicles] | Working trucks, trailers and aircraft; real figures for other mods' vehicles | VF, D'thorga Framework | [Working vehicles] (fourteen chapters) |
| [D'thorga Medical] | Burns and smoke, doctors who act on their own, hospital kit, radiation control | Harmony, D'thorga Framework, VEF | [Medical] (four chapters) |
| [D'thorga Factory Additions] | Belts from any storage, an automated fabrication bay, new bills | Harmony, D'thorga Framework, VEF, VFE - Factory | [Factory] |
| [D'thorga Patches] | Fixes and honest costs for other authors' mods, each only while that mod is on | Harmony, D'thorga Framework | [Patches] (four chapters) |
| [D'thorga Submarines](../../mods/PhobosSubmarines/README.md) | A great missile submarine you build in a dry dock or buy, and what the world makes of her | VF, D'thorga Framework, D'thorga Vehicles, D'thorga Signals and Society | [The strategic submarine](strategic-submarine.md) (three chapters) |
| [D'thorga Farming] | Paddocks that tractors plough and sow, a combine that harvests them, soil you test and feed, wood chips and pulp | VF, D'thorga Framework | [Farming] |
| [D'thorga Chemistry] | A works that makes lime and fertiliser from stone, wood, water and air, by the real chemistry | D'thorga Framework | [Chemistry] |
| [D'thorga Weather] | A barometer and a weather screen that tell the days ahead with honest odds, and frost the evening before | D'thorga Framework | [Weather] |
| [D'thorga Water Tap] | Bottled water kept ready, refilled from your water towers | D'thorga Framework, Dubs Bad Hygiene | [Water tap] |
| [D'thorga Signals and Society] | Hand-held radios and a base station; distance, walls and hills decide if calls get through | D'thorga Framework, VEF | [Radio], and every chapter below with its name |
| [D'thorga Industry](../../mods/PhobosIndustry/README.md) | The world's towns build and close halls, for reasons you can read; you run your own pits and halls | D'thorga Framework, D'thorga Signals and Society | [Towns' own halls](radio-towns.md#towns-own-halls), [pits](pits.md), [halls](halls.md) |

VF is Vehicle Framework, VEF Vanilla Expanded Framework and VFE - Factory Vanilla Furniture Expanded - Factory. **The full
list of what each mod needs, loads after and works with** is [in getting started](getting-started.md#what-each-mod-needs), made
from each mod's own files so it is always current. Version numbers are in [the version list](../README.md#mod-versions).

How the mods depend on other authors' mods, and on one another (read from each mod's About file):

```mermaid
flowchart LR
    subgraph ours["House D'thorga"]
        Framework["D'thorga Framework"]
        Medical["D'thorga Medical"]
        Patches["D'thorga Patches"]
        Vehicles["D'thorga Vehicles"]
        Factory["Factory Additions"]
        Farming["D'thorga Farming"]
        Chemistry["D'thorga Chemistry"]
        Weather["D'thorga Weather"]
        Tap["Water Tap"]
        Radio["Signals and Society"]
        Industry["D'thorga Industry"]
        Submarines["D'thorga Submarines"]
    end
    subgraph theirs["Other authors' mods"]
        Harmony["Harmony"]
        VEF["Vanilla Expanded Framework"]
        VFEF["VFE - Factory"]
        DBH["Dubs Bad Hygiene"]
        VF["Vehicle Framework"]
    end
    Framework --> Harmony
    Vehicles --> Framework
    Vehicles --> VF
    Framework -. "vehicle systems" .-> VF
    Farming --> Framework
    Farming --> VF
    Chemistry --> Framework
    Weather --> Framework
    Tap --> Framework
    Medical --> Framework
    Patches --> Framework
    Factory --> Framework
    Medical --> Harmony
    Patches --> Harmony
    Factory --> Harmony
    Medical --> VEF
    Factory --> VEF
    Radio --> Framework
    Radio --> VEF
    Industry --> Framework
    Industry --> Radio
    Submarines --> Framework
    Submarines --> Vehicles
    Submarines --> Radio
    Submarines --> VF
    Factory --> VFEF
    Tap --> DBH
    Framework -. "tie-in" .-> DBH
    Vehicles -. "tie-in" .-> DBH
    Medical -. "tie-in" .-> DBH
    Factory -. "tie-in" .-> DBH
    Chemistry -. "tie-in" .-> DBH
    Vehicles -. "tie-in" .-> VEF
    Patches -. "tie-in" .-> VF
    Tap -. "tie-in" .-> VFEF
```

A solid arrow means "needs, loaded before it"; a dotted one is an optional tie-in that switches on only while that mod is active.
Other optional tie-ins (More Injuries, Combat Extended, Vanilla Gravship Expanded, the mods D'thorga Patches fixes, and more) work
the same way; each mod's README lists its own.

[D'thorga Framework]: ../../mods/PhobosFramework/README.md
[D'thorga Vehicles]: ../../mods/PhobosVehicles/README.md
[D'thorga Medical]: ../../mods/PhobosMedical/README.md
[D'thorga Factory Additions]: ../../mods/PhobosFactoryAdditions/README.md
[D'thorga Patches]: ../../mods/PhobosPatches/README.md
[D'thorga Farming]: ../../mods/PhobosFarming/README.md
[D'thorga Chemistry]: ../../mods/PhobosChemistry/README.md
[D'thorga Weather]: ../../mods/PhobosWeather/README.md
[D'thorga Water Tap]: ../../mods/PhobosWaterTap/README.md
[D'thorga Signals and Society]: ../../mods/PhobosRadioFramework/README.md
[Vehicles]: vehicle-systems.md
[Camping]: camping.md
[Identity]: identity.md
[Working vehicles]: working-vehicles.md
[Medical]: medical.md
[Factory]: factory.md
[Patches]: patches.md
[Farming]: farming.md
[Chemistry]: chemistry.md
[Weather]: weather.md
[Water tap]: water-tap.md
[Radio]: radio.md

## Chapters

| Chapter | Mod or area | What it covers |
| --- | --- | --- |
| [Tested in game](tested-in-game.md) | Every mod | What the owner has passed in a real colony, chapter by chapter |
| [Getting started](getting-started.md) | Every mod | Installing, load order, settings to decide first, research, adding and removing a mod |
| [Home power and machines](home-power-and-machines.md) | D'thorga Framework | Idle buildings that use less power, radioisotope generators, breakdowns by use, and what a machine's lamps and smoke mean |
| [Places that rest, and places left open](places-that-rest.md) | D'thorga Framework | Letting quiet homes and camps stand still to save time, what is made up when they wake, and closing a place left open |
| [Vehicle systems](vehicle-systems.md) | D'thorga Framework, with VF | Any mod's vehicles: the tabs, lamps, wear, services, batteries and jump-starts |
| [Vehicle damage and repairs](vehicle-damage-and-repairs.md) | D'thorga Framework, with VF | Hits, knocked-out weapons, glass, fire, replacing parts, hulls |
| [The vehicle workshop](vehicle-workshop.md) | D'thorga Framework, with VF | The parts bench and dyno bay, parts and kits, fittings, tunes, grades |
| [Radio, radar and satellite upgrades](signals-upgrades.md) | D'thorga Signals and Society | Every upgrade for stations, antennas, radars, jammers and satellites, and every vehicle radio, with what it does |
| [Fittings and tunes](fittings-and-tunes.md) | D'thorga Framework, with VF | Every fitting, tune and grade, and the yard's and generator halls' upgrades, with pictures |
| [Vehicles on the road](vehicles-on-the-road.md) | D'thorga Framework, with VF | Grip, drivers, hills, fuel, thin air, towing and winching |
| [Convoys and remote driving](convoys-and-remote.md) | D'thorga Framework, with VF; Signals and Society to drive by radio | Driving from a station, convoys, loops, aircraft rounds, supply runs, mechlinks |
| [Journeys](journeys.md) | D'thorga Framework, with VF | The world map: reach, trouble, depots, contracts, work on the road, town help, ambushes |
| [The fleet and the service yard](fleet-and-yard.md) | D'thorga Framework, with VF | The fleet board, parks, trips to the dyno bay and the service yard |
| [The harbour](harbour.md) | D'thorga Vehicles, with VF | The harbour board that reads the sea, and mooring posts that show their berth |
| [Aircraft and sling loads](aircraft-and-sling-loads.md) | D'thorga Framework, with VF | Take-off checks, engines, fuel and height, the sling, air defence |
| [Drops and rescue from the air](air-drops-and-rescue.md) | D'thorga Framework, with VF | Parachute drops, allies' supply drops, water drops, the air ambulance |
| [Help from other factions](help-from-other-factions.md) | D'thorga Framework | Supply drops, and parts, fuel or a mechanic for a gravship, vehicle or convoy that cannot go on |
| [Fuel and water lines](fuel-and-water-lines.md) | D'thorga Framework | Chemfuel and water by pipe between your homes, across the world map; water needs Dubs Bad Hygiene |
| [Telephone cables](telephone-cables.md) | D'thorga Signals and Society | A cable to a town or another home, over land and under the sea: calls nobody can jam or overhear |
| [Power lines](power-lines.md) | D'thorga Signals and Society | Your power across the world map: to other homes, far radar sites and towns that pay; no vehicles needed |
| [The generator hall](generator-hall.md) | D'thorga Framework, with Vehicle Framework | A big diesel plant for a whole colony: two sizes, fuel by its energy, looking after it, repairs done inside, shedding before flat |
| [Setting up a supply network](supply-network.md) | D'thorga Framework and Signals and Society, with VF | A worked example: depots, supply runs, repeaters and radio reach, helicopter rounds with a cargo net |
| [Camping and life on the road](camping.md) | D'thorga Framework and Vehicles | Tents, berths, camp gear, water, lights and the kitchen on a long trip |
| [Buying from traders](trading.md) | D'thorga Framework, with any of our mods | What the world's traders sell of ours, who sells what, and what is never for sale |
| [Identity](identity.md) | D'thorga Framework; Signals and Society for the licence | Everybody's cards: who they are, their radio licence, who they write to; reading a stranger's |
| [Working vehicles](working-vehicles.md) | D'thorga Vehicles | The fleet, the buttons the trucks share, and other mods' vehicles |
| [Vehicle upgrades](vehicle-upgrades.md) | D'thorga Vehicles | Every upgrade of our trucks, trailers, aircraft and harbour, with its picture and what it does |
| [Ore trucks](ore-trucks.md) | D'thorga Vehicles | The survey truck, the drill rig, and the tipper that tips and gathers by itself |
| [The excavator](excavator.md) | D'thorga Vehicles | The Fossor: digging, quarrying and demolishing marked ground, its tools and how hard the ground is |
| [The bulk tanker](bulk-tanker.md) | D'thorga Vehicles | Carrying and pumping fluids, and buying and selling them in bulk |
| [The generator set](generator-set.md) | D'thorga Vehicles | A power station you drive away: battery drive, service lead, jammer mast |
| [Trailers](trailers.md) | D'thorga Vehicles | Towing, the flatbed, the water, fuel and paste bowsers, and the shower trailer |
| [The field kitchen](field-kitchen.md) | D'thorga Vehicles | The Billy: a kitchen tent at camp, and cooking for a caravan on the road |
| [Truck armour](truck-armour.md) | D'thorga Vehicles | Kits, the gun ring, smoke dischargers and spall |
| [The Osprey and the Spartan](osprey-and-spartan.md) | D'thorga Vehicles | Our transports: flying over the map, the cabin, ropes, hoist, drops |
| [The Spooky II](spooky-ii.md) | D'thorga Vehicles | Our four-engined gunship: getting one, flying it, what protects it |
| [Bombs from the ramp](bombs-from-the-ramp.md) | D'thorga Vehicles | The C-27J's bombs and fuel drums |
| [Submarines](submarines.md) | D'thorga Vehicles and D'thorga Framework | Running a submarine: dive, hide, listen, ping, do research at sea |
| [The strategic submarine](strategic-submarine.md) | D'thorga Submarines | Building the great missile boat in a dry dock, her sea trials, her tubes, and how she is found and lost |
| [The world and your missile boat](missile-boat-and-the-world.md) | D'thorga Submarines | Who knows of her, and how she keeps neighbours from war while they can't find her |
| [Buying a missile boat whole](buying-a-submarine.md) | D'thorga Submarines | Who sells one, what she costs, ordering a new one in four parts, collecting her at their town or having her brought, and what could go wrong |
| [Medical](medical.md) | D'thorga Medical | Keeping burned, gassed or badly hurt colonists alive, triage and hospital equipment |
| [Burns, smoke and gas](medical-fire-and-gas.md) | D'thorga Medical | Burn shock, carbon monoxide, starved fires, tox gas, acid, toxic control |
| [Doctors who dose](medical-doses.md) | D'thorga Medical | Painkillers, cures, preventives, vaccines and long-term care |
| [Healthcare](care-sheet.md) | D'thorga Medical | What doctors do without orders, on one page; who waits, and groups of your own |
| [Radiation](medical-radiation.md) | D'thorga Medical | Doses, sickness, late effects, medicines, fallout dust, radiation control |
| [Factory](factory.md) | D'thorga Factory Additions | Feeding factory machines from any storage and making bionics automatically |
| [Farming](farming.md) | D'thorga Farming | Paddocks, tractors and the combine; testing and feeding the soil; wood chips, mulch and pulp |
| [Farm machine upgrades](farming-upgrades.md) | D'thorga Farming | Every upgrade of the combine, tractors, implements and farm machines, with pictures |
| [Chemistry](chemistry.md) | D'thorga Chemistry | Building a fertiliser works, what each machine needs, and reading its window |
| [The boron line](boron-line.md) | D'thorga Chemistry | Borate ore to carborane |
| [Neutroamine of your own](neutroamine.md) | D'thorga Chemistry | The kettle and its neutrons |
| [Medicines of your own](medicines.md) | D'thorga Chemistry | The fermenter and the extractor: neutroamine from food, and the three drugs |
| [Chemistry upgrades](chemistry-upgrades.md) | D'thorga Chemistry | Every upgrade of the chemical machines, with pictures |
| [Weather](weather.md) | D'thorga Weather | Setting up a weather station, reading its card and page, and frost |
| [Water tap](water-tap.md) | D'thorga Water Tap | Bottled water kept ready, so nobody queues at the basin |
| [Patches](patches.md) | D'thorga Patches | What we fixed in other authors' mods, mod by mod, and the small fixes |
| [Jets, bombs and rockets](patches-aircraft.md) | D'thorga Patches | The Harrier, aircraft built from real parts, bombs and missiles under Combat Extended |
| [Nuclear strikes and radiation](patches-nuclear.md) | D'thorga Patches | InterRim Ballistic Missile's blast and fallout, radiation from other weapons, RimPacts |
| [Colony work](patches-colony.md) | D'thorga Patches | Rearm and refuel, soldiers' guns, drone platforms, mech rechargers, turret hulls |
| [Radio](radio.md) | D'thorga Signals and Society | The first station: what to build, noise, antennas and reach |
| [Talking on the radio](radio-people.md) | D'thorga Signals and Society | Calls to factions, advice, radio watch, calls for help, chats and school |
| [Towns and neighbours](radio-towns.md) | D'thorga Signals and Society | Which radios each town has, what it remembers, how it changes, favours |
| [The Market](market.md) | D'thorga Signals and Society | Shares in towns and in your own colony |
| [Betting](betting.md) | D'thorga Signals and Society | Bets on the world, and the habit they can become |
| [Cement](cement.md) | D'thorga Framework | Making and buying it, and what takes it in place of steel |
| [Billets, forgings and heavy parts](steel-and-forgings.md) | D'thorga Chemistry | The arc furnace, the forging press, and parts a gang must roll |
| [A gantry crane](gantry-crane.md) | D'thorga Chemistry | Rails, heavy lifts, a crane over the dry dock |
| [A travelling hoist](travelling-hoist.md) | D'thorga Chemistry | A beam in a roofed hall that feeds its machines |
| [The rotary kiln, cement by the ton, and charcoal](kiln-and-charcoal.md) | D'thorga Chemistry | A great kiln, its mill, and a retort for charcoal |
| [The blast furnace, and two ways to steel](blast-furnace-and-steel.md) | D'thorga Chemistry | Iron from ore, a hearth that must not go cold, and steel from pig iron and scrap |
| [Salt, chlorine and caustic soda](salt-and-chlorine.md) | D'thorga Chemistry | A cell hall fed on salt, chlorine that leaks, and bleach, acid and safe water from it |
| [Stacks, smoke and the bone works](stacks-and-bone-works.md) | D'thorga Chemistry | Haze at home, stacks and scrubbers, tallow and bone meal |
| [Finding ore and coal](prospecting.md) | D'thorga Industry | Surveys |
| [Pits of your own](pits.md) | D'thorga Industry | Digging brown coal on the world map |
| [Halls of your own](halls.md) | D'thorga Industry | Making goods out in the world |
| [A works copied from your own plant](great-works.md) | D'thorga Industry | A plant, copied |
| [Radio on the road](radio-convoys.md) | D'thorga Signals and Society | Caravans, convoys, aircraft and boats; repeaters, microwave links, road cameras |
| [HF radio](radio-hf.md) | D'thorga Signals and Society | Round the world: antennas, bands, HF in vehicles, Morse and digital |
| [Long wave: VLF and ELF](radio-long-wave.md) | D'thorga Signals and Society | Stations heard across the world and under the sea: sending one way to homes, caravans and submarines |
| [Radar, missiles and jamming](radar.md) | D'thorga Signals and Society | Early warning, missile batteries, the over-the-horizon radar, jammers |
| [Satellites and orbit](radio-satellites.md) | D'thorga Signals and Society | Satellites, antennas for the sky, ships overhead, bouncing off orbit |
| [Reading launch control](reading-launch-control.md) | D'thorga Signals and Society | What each part of the launch control screen means |
| [Radio telescopes](radio-telescopes.md) | D'thorga Signals and Society | The great telescopes and the one in orbit: research, finds, falling rocks |
| [Computers](computers.md) | D'thorga Signals and Society | A desktop computer and a server rack, the parts you make and fit in them, their heat and wear |
| [Mail and data](radio-mail.md) | D'thorga Signals and Society | The inbox, writing and asking, reports from your own people, code books |
| [Research together](joint-research.md) | D'thorga Signals and Society | Sharing research projects with towns' researchers |
| [The colony's newspaper](gazette.md) | D'thorga Signals and Society | Making paper, writing an issue, printing it by hand or by the hundred, and other towns' newspapers |
| [Client states](client-states.md) | D'thorga Signals and Society | Founding or taking towns for clients of yours, their loyalty, asks and tiers |
| [Care letters and tapes](care-and-tapes.md) | D'thorga Signals and Society | A far doctor's letter, and tapes for a bad day |
| [Friends by letter](friends-by-letter.md) | D'thorga Signals and Society | Pen pals, gifts, visits, love, somebody who asks to live with you, and frenemies |
| [The logbook, cards and pictures](radio-log.md) | D'thorga Signals and Society | The Log tab, QSL cards, awards, contests and SSTV |

## Words this guide uses

- **Button**: what the game calls a gizmo, the square buttons along the bottom when something is selected. Every button of ours
  says why when it is greyed out: rest the mouse on it.
- **Inspect pane**: the panel at the bottom left when something is selected. Ours always names the one thing a building or
  vehicle is waiting for.
- **Display mode**: most D'thorga mods show their workings at one of three depths, chosen in the mod settings. **Plain** shows
  bars and a reason in plain words, never a figure you must read. **Operator** adds the key figures. **Engineer** shows every
  figure and graph. The outcome is the same in every mode; only what you see changes.
- **The D'thorga research tab**: our research projects have their own tab in the research window, and submarines have
  **D'thorga: Submarines**. The Fathom's own, **D'thorga: Seabed**, is set aside: it shows only in a colony that has already researched some of it. An existing
  colony that had already done the game's research a project replaced gets that project free, once, so you lose nothing you could
  already build.

## About the pictures

Every picture in this guide is the mods' own art: the banners from each mod's About folder, a scene at the top of the chapters
with no mod of their own ([how they were made](banners/README.md)), and figures drawn from the textures the mods ship, laid out by
`scripts/art/guide_figures.py` ([how](images/README.md)). The art was made with generative AI and
picked by the owner; the record beside each texture says how. A vehicle with its upgrades is a guide's view: in the game a part
may sit or move slightly differently.

## Help

[Help and troubleshooting](../../SUPPORT.md) says where the game's log is and what a useful report needs.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of
Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

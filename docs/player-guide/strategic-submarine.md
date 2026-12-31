# The strategic submarine

The great missile boat of **D'thorga Submarines**: two pressure hulls under one casing, eight tubes, and a deck your people live on. You
build her in a [dry dock](harbour.md#the-dry-dock), stage by stage. How any submarine dives, hides and listens is in
[submarines](submarines.md). [Back to the guide](README.md).

## The five-minute version

1. Research **dry docks**, and build a drained dry dock at the shore with its pumps.
2. Research **pressure hulls** and **strategic submarine**. Build a **hull shop** and start on her parts at once.
3. Select the dock's gate and press **Lay down: strategic submarine**. Builders finish her in five stages.
4. Flood the dock, sail her out and do her **sea trials**.
5. Put strike missiles in her hold, press **Load tubes from the hold**, then **Launch from a tube**.

**What bites**: **her parts are most of the work**, so make them before you lay her down. **The dock stays shut until she is finished.**
**Below her depth, or holed, she can be lost with everyone aboard.** **Refit her after each patrol**: some of it needs the dock.

## Read this first (gotchas)

- **She needs a coast.** A colony far from the sea cannot build her.
- **A season's work for ten people**, about half of it at the benches.
- **Her generators burn fuel, so they run only at the surface or with her snorkel up.** Below that she lives on her batteries.
- **Hulls can flood and be lost below their depth** is on by default ([when she is holed](#when-she-is-holed-and-lost)).
- **Stay down kills the crew if you leave it on**, as in [any submarine](submarines.md#read-this-first-gotchas).
- **As built, her air serves six people.** Take more below only once her [air plant](#her-air) is in.
- **Batteries charging in a closed room give off hydrogen**, and a spark sets it off. Run an air burner there.

## Building her

She takes a coast, a dry dock, a season's work and three pieces of research, all on the **D'thorga: Submarines** tab:

1. **Dry docks** (after Stonecutting, Machining and Electricity): the dock itself and the **hull shop**. Build
   [the dry dock](harbour.md#the-dry-dock) first, drained and with its pumps in.
2. **Pressure hulls** (after Fabrication, at a hi-tech bench): hull sections, bulkhead rings, outer panels, sail sections, door sets
   and ballast pumps.
3. **Strategic submarine** (a multi-analyser; after vehicle parts, batteries and the **satellite missile**): her plan and the rest of her parts.

Then select the dock's gate and press **Lay down: strategic submarine**. Its tooltip lists every stage's goods and work, and it says
why when it is greyed. Laying her down costs nothing.

### Making her parts

- **The hull shop** (Motor pool menu, 7 by 3 cells, 3,000 W) makes the great pieces. **Up to four people share each bill**: put
  several on the Smithing work type. It is loud, and its rolls need grinding now and then.
- **The vehicle parts bench** makes what is wired or fitted: consoles, the switchboard, ballast pumps, battery cells, masts and motors.
- **All her parts take about 123 days of one person's work**, 9,500 steel and 940 plasteel. Start making them long before you lay her down.
- **Or buy some.** A town with a **shipyard** sells them at about twice their worth, a few at a time, with D'thorga Industry: press **Trade with the
  shipyard** with a caravan there. No other trader has them, but parts traders carry keel block sets.
- **One person carries a hull section to the dock.** In a caravan or a vehicle each weighs 130 kg.
- **With a [forging press](steel-and-forgings.md#the-forging-press)**, stage 2 takes 10 sections and 4 **forged hull rings**, and stage 5 two **great shafts** for the
  shaft sets: 101 days at benches in place of 123. **Build with...** on her frame changes the way, until work on a stage begins.

| Stage | Parts it waits for |
| --- | --- |
| 1. Laying down | 6 keel block sets, 2 pressure hull sections |
| 2. Her pressure hulls | 16 pressure hull sections, 8 bulkhead rings |
| 3. Her outer hull, sail and tubes | 20 outer hull panels, 4 sail sections, 8 launch tube sections |
| 4. Her fixed pieces inside | 6 bulkhead and door sets, 7 station consoles, 1 submarine switchboard |
| 5. Her machinery | 4 electric motors, 2 shaft and propeller sets, 4 ballast pumps, 20 battery cells, 3 masts |

Each stage also takes some plain steel, plasteel or components; the inspect pane lists what is still to come.

### In the dock

- **One stage after another.** The inspect pane names the stage and the one thing it waits for: its goods, or its builders. Once all its
  goods are there, **up to twelve builders** work on her at once, from Construction 6 for the first stage and 8 after it. A builder
  called away loses nothing.
- **You see how far she is.** Each stage grows on her ring by ring from her stern: keel blocks, then her long hulls side by side, then her whole shape, plain and with no propellers. A bad hit takes a ring back.
- **A hit undoes only some of the stage being worked on**, never a finished stage, and she cannot be destroyed.
- **The dock will not flood while she lies in it unfinished.** Taking her frame down gives back what was brought for the stage under
  way, and part of what the finished stages used.
- **How long**: ten builders of middling skill take about two quadrums for the whole boat, benches included, with a
  [gantry crane](gantry-crane.md) over her, and about three by jacks and timber. The setting **Submarine
  build work** halves or doubles the work in the dock.
- **Once the fourth stage stands she becomes the strategic submarine**, her own boat, lying in the drained dock where the frame was.
  Name her, go aboard and fit her out there while builders put her machinery in. [Her upgrades](#her-upgrades) can go in then too.
- **The name you give your first boat becomes her class's**: name her Audeamus and she and every sister, other factions' included, read
  "Audeamus-class submarine". Rename her while she is yours and the class follows; once she is lost, the class keeps her name. A sister
  you take from another faction never names the class.
- **Her sister boat** is another hull of her class, with every figure, room, tube and depth of hers. No dock of yours builds her: other
  factions do ([below](#other-factions-boats)). In development mode she is **PhobosSubmarines_SisterBoat** in **Vehicle systems: spawn a
  submersible**.

<!-- generated: table strategic-submarine-upgrades -->
<!-- Made from the files by `python scripts/doc-tables.py --write`: change the thing's own files, or its group and sentence in config/doc-tables.json. -->

### Her upgrades

Fit them in her **Upgrades** tab. A sister boat takes the same three.

| Picture | Upgrade | What it does |
| --- | --- | --- |
| <img src="../../mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems/Tank/TwoCompartments.png" width="48" alt=""> | **Larger ballast tanks** | She can carry 40 tonnes more of what is built and stored aboard before she is too heavy to dive |
| <img src="../../mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems/Fittings/UpratedRadiator.png" width="48" alt=""> | **Larger sea-water exchangers** | They take away 10,000 W more heat, so a larger plant can run at its full output before her cooling holds it back |
| <img src="../../mods/PhobosFramework/Mods/VehicleFramework/Common/Textures/Phobos/VehicleSystems/Fittings/HeavySprings.png" width="48" alt=""> | **Rafted machinery** | Her machines are set on rafts that rest on rubber mounts, so less of their noise reaches the sea |

<!-- end generated -->

### Who learns that you are building her

**Others notice a hull this size.** Her inspect pane says who knows of her, and how they came to.

| Who | How they learn | How to stop it |
| --- | --- | --- |
| **Visitors and traders** | One comes within 30 cells with a clear view, then gets home | Walls and doors round the dock |
| **A faction with a recon satellite** | It passes over by day while most of her is in the open | A roof over the dock, or smoke |
| **Whoever sells you metal** | You buy 4,000 silver's worth of metals from towns within 60 days, once she is laid down | Stock up first, or mine your own |

- **A visitor who never gets home tells nobody.** Their people will hold their death against you, as always.
- **Once she is finished**, visitors and satellites tell of her [at her berth](missile-boat-and-the-world.md#who-knows-of-her) too.
- **A hostile satellite's picture brings the next raid to her first.** For five days after it, a raid from that faction spends up to three hours on her before
  anything else, undoing work on the stage under way. Finished stages are safe, and she can't be destroyed. No extra raid comes for her.
- **To stop that**, roof the dock before they pass, or turn off "Hostile satellites aim raids" (D'thorga Signals and Society, Satellites).
- **A town that knows may offer to supply her**: once a quadrum at most, if it is a friendly one whose own [halls](radio-towns.md#towns-own-halls)
  make something she still needs. Choose to have it brought by caravan or to collect it. You pay when you take the goods.
- The last two rows and the offers need D'thorga Signals and Society with its living economy; the halls need D'thorga Industry.

## Her sea trials

**Once afloat she is fitting out, not yet in commission.** Her inspect pane lists what her trials still ask for:

- **A dive to each of her depths**: periscope, launch and deep. The deepest needs deep sea.
- **24 hours below, in all**, with her plant running and air enough for everyone aboard. **A generator that burns fuel runs only with her
  snorkel up**, so spend them at periscope depth.
- **Weight, level, power, cooling and air all good at once** while she is below.

A letter comes when all three are done. She can fight and launch before that.

## Her tubes

The strategic submarine carries **eight tubes**, loaded from her hold. (So does the measuring hull, a plain hull of her size that only
development mode makes, for testing.)

1. **Put strike missiles in her hold**: any warhead, made at the fabrication bench (research from D'thorga Signals and Society).
2. Press **Load tubes from the hold**. **Empty tubes into the hold** takes them back out. Her window lists each tube, and
   [seals one](missile-boat-and-the-world.md#a-treaty-that-limits-launchers) if a treaty limits you.
3. Press **Launch from a tube** and pick a town or camp on the world map, as a strike silo does: any faction's, within the
   missile's reach. With more than one kind of missile aboard, it asks which to fire first. It works on a map and from the world
   map while she travels.

- **A faction you are not at war with becomes your enemy when the missile lands**, if it
  [can tell that it was yours](missile-boat-and-the-world.md#after-a-strike).
- **At sea and not found, she keeps others from starting a war with you**: [the world and your missile boat](missile-boat-and-the-world.md).
- **She launches only on the surface or at launch depth (50 m)**, holding steady: deep, or while changing depth, the button is greyed
  and says why.
- **Every launch is loud**: listeners nearby can hear where she is.
- **She cannot launch under ice too thick for her to break**, with **Boats can be trapped under ice** on. Her tubes say so.
- What the missile does when it lands, and the missile defence, are in [radar and air defence](radar.md#silos-our-own-missile-and-a-missile-defence).

**Her tubes take more than ballistic missiles**: seven **cruise missiles** to a tube, a **decoy**, a small **satellite**, or a **lockout
chamber**, by which people **Land a party** and **Take a party aboard** while she stays below. What each does is in
[radar and air defence](radar.md#silos-our-own-missile-and-a-missile-defence).

**Standing order** (her button, on a map or at sea) is the sealed order she carries for a silent home. It opens only once her crew
has heard nothing from home by radio for 3 days (home's ELF bell and long-wave traffic, with D'thorga Signals and Society). A letter
tells you when she opens it; when she hears home again it is sealed once more. Choose one:

| Order | What she does |
| --- | --- |
| **Retaliate** | You name a town or camp on the world map as you write it (**load a strike missile first**). She fires everything she can at it, through the same tubes, depth and two keys as by hand, and keeps trying each hour until she can |
| **Hold fire** | She waits at sea for word |
| **The captain's judgement** | Whoever has her helm decides. A kind captain, or one low enough to break, holds fire; one with bloodlust or a psychopath fires on the named place, if you named one; any other captain puts her under an ally |
| **Put herself under an ally** | Once at sea on the world map, she sails to the nearest allied town by the sea and waits there, still yours. With no ally in reach she holds fire |

### Her page in launch control

With D'thorga Signals and Society, press **Launch control** among her buttons and choose **Boat** on the world map. Her tubes are also under
**Pads**, and her caravan has a **Launch** tab.

- **Her lights** say whether she can launch, and why not: her depth, holding steady, people to turn the launch keys, ice above. Others only warn:
  water aboard, how deep her damaged hull still goes, and the space her tubes stand in. **Her position** always says it is not modelled yet.
- **A patrol box** is the stretch of sea she is to launch from. Press **Draw box on the globe** or **Draw box on this map**, then click two
  opposite corners. **Her planned launches then wait until she is inside it.** Drawing it does not send her there: **sail her yourself.**
  Without a box, launches leave from wherever she is at the time.
- **Plan a strike from her** in [Plan a launch](radio-satellites.md#planning-a-strike): choose **Strike**, then her under **From**, then how many
  missiles and decoys. **Decoys leave first.** At the time, two people aboard turn their launch keys (one with **Two keys to launch a strike** off).
- The page also lists **what leaves her next**, in order, and **her sealed standing order** with the day it was written. What the order
  says is only on her own button.
- **After a loud noise**, such as a launch, the page says how long anyone who heard it may still know where she was. It cannot say whether anyone did.

## Her window

**Press Her window** on her, or on her sister once she is yours, to run her without going aboard. It shows:

- **Each room drawn from end to end**, with a dot for each person aboard. Point at a compartment for its name and who is in it.
- **Her rooms**, each open, closed with everything kept, or not yet opened, with a **Look inside** button for each.
- **How she stands**: her weight, trim, list, power, heat and air as gauges.
- **Keeping her**: what is worn, what its refit takes, and her overhaul.
- **Her two crews**, to name and to call aboard.
- **What we know they know**: [who you can tell knows of her](missile-boat-and-the-world.md#who-knows-of-her), and how you can tell.

**Fill the watches** splits whoever is aboard into three watches of eight hours, fewer and longer with too few hands. **Name her captain** picks who
commands her and stands no watch. She will not go deeper with nobody able to stand her helm or her ballast panel.

## Air, comforts and her crew

### Her air

**As built she makes air for six.** For more, build an air plant in her closed rooms (**Misc** menu, after Electricity; nowhere else):

| Machine | What it does |
| --- | --- |
| **Electrolyser** | Oxygen for 12 people, from fresh water. It draws the most power |
| **Carbon dioxide scrubber** | Cleans the air of 12 people |
| **Air burner** | Burns off carbon monoxide and hydrogen. **Without one, the other two serve a fifth fewer** |
| **Fresh water still** | 400 litres a day: enough for 12 people and an electrolyser |
| **Air monitor** | Says how many days of food, air, water, fuel and charge are left, and which runs out first |
| **Oxygen candle furnace**, **lithium hydroxide bed** | The reserve: no power at all, used only when the plant falls short |

- **Fill the reserve before you sail.** The furnace burns **chlorate candles**: one is a person's oxygen for six or seven hours. The bed takes
  **lithium hydroxide canisters**: one is a person's day and a half. Traders in chemicals sell both.
- **The alert Hydrogen gathering** means that batteries are charging in a closed room with nothing to clear it. Any running machine or fire there can
  set it off. **Run an air burner in that room**, or stop the charging.

### Comforts

| Comfort | What it is for |
| --- | --- |
| **Sauna**, **gym corner** | Two kinds of recreation. The sauna heats its room and draws a great deal of power |
| **Forest panel** | Beauty in a mess or a lounge |
| **Daylight panel** | Eases the longing for open sky, for people in its light |
| **Deck plating, rubber mats, wood deck** | Floors of her own, all under one button in the **Floors** menu; right-click it to choose |

The sauna, the gym corner and the panels can be built at home too.

### What months below do to her crew

- **They miss the open sky**, and come out as rested as their watches left them. More kinds of recreation keep them less bored.
- **Two watches where three are needed tire them.** Give her enough hands, or fewer duties.
- **Everybody breathes one air**: someone with flu or plague passes it on in about a day together. **Put the sick ashore**, or keep them apart.
- **A room is not closed on the bleeding or the sick.** Her text says when nobody aboard can tend wounds.

**Settings** (D'thorga Submarines, all on to start): **Months below weigh on her crew**, **A short watch tires her crew** and **Sickness spreads in
her shared air**.

## Keeping her

**She wears at sea, and never sinks for it.** A worn system costs her something, and she can always hide just under the surface and come home.

| What wears | By what | Worn, she |
| --- | --- | --- |
| Motors | Speed; creeping hardly wears them | is slower |
| Ballast pumps | Time under, faster deep down | takes longer to change depth |
| Masts | Time with them up | cannot raise them: no snorkel, no radio from below |
| Sonar | Time under | hears less |
| Air plant | People breathing below | has air for fewer |
| Switchboard | Time at sea | gets less of her plant's power |
| Sea-water circuit | Time at sea | is cooled less |
| **Shaft seals** (dock) | Time at sea, faster deep down | is louder, then one depth shallower |
| **Propellers and tiles** (dock) | Time in the water, at her berth too | is louder, then slower |
| **Pressure hulls** (dock) | Dives: about 25 to her deepest, more if shallower | is one depth shallower until inspected |

- **Press Refit her** once she is home. Mechanics bring the parts and do everything worn, several at once; a half-worn system takes half the work.
- **Those marked (dock) wait until she stands in a drained dry dock.** The rest is done wherever she lies.
- **After a month's hard patrol** two people need about two weeks, ten people three or four days.
- **Shore power**: moored at [steel bollards](harbour.md#the-mooring-post) with a conduit run to them, or in a dry dock, she charges from your power net, up to 10,000 W. She takes only what
  you make to spare and leaves your batteries half full.
- **As she ages, a refit leaves more wear behind**, and passes over what it would hardly better. An **overhaul** makes her new: 100 days of one person's work in four stages in the drained dock, with a
  shaft set, pumps, battery cells, a switchboard, consoles, a mast and panels. She cannot sail until it is done.
- **Two crews**: put people in **Blue** and **Gold**, then call one aboard while she lies still on the surface; the other goes ashore. One sails while the other rests and refits.
- **Coming home** from three days or more at sea lifts everyone aboard for a while, more after two weeks.
- **Dives tire her hull** (mod settings, on) turns the pressure hulls' wear off.

## How far off she is heard

**Her generators are the loudest thing aboard.** They burn fuel, so they run only at the surface or with her snorkel up: **she is
easiest to find while she charges.**

- **Going slower does not quieten them**, nor does lying on the bottom or closing their room. Use **Rig for quiet**, or fit **Rafted
  machinery**: listeners then hear them about a tenth as far away.
- **Rig for quiet** holds her to a creep and stops her generators, presses, computers and other loud machines. They start again when you
  lift it. What you had switched off stays off.
- **If her batteries are low, her generators run on**, and a message says so. They stop once she has charged to about half.
- **A machine you switch on again by hand runs on.** So do the few generators with no switch: her window counts them.
- **Her caravan's text at sea** says how far off she can be heard, and whether most of it is her machines. **Her window** sets her machines
  against her own way through the water.
- **Her own noise deafens her listening array** too.

## When she is holed, and lost

**Hulls can flood and be lost below their depth** is on by default. **She can be lost with everyone aboard.**

- **A hit on her pressure hull holes a compartment.** Water comes in faster the deeper she is. Mending closes the hole; her pumps clear the water.
- **Watertight doors** shut a compartment off. Whoever is in it when it fills drowns.
- **Too heavy or too deep, she blows her tanks** and comes up by herself.
- **Far too heavy, she goes down in an hour.** Get everyone into dry compartments and shut the doors, or pump her out.
- **Far below what her damaged hull bears, she breaks up** and nobody lives. A sound hull reaches any bottom whole.
- **Destroyed on the surface, she stays afloat for up to five hours.** Press **Abandon ship** on a map: everyone aboard is put ashore. Shallow water
  or mending saves her.
- **Her wreck lies on the world map.** Press **Muster** on it to see who is alive in which compartment. **Nobody can reach them yet**: they wait.
- **With the setting off** nothing floods, and she is left disabled instead of lost, with her crew safe.

## Other factions' boats

- **Every industrial faction with a town on a coast keeps her sister**, moored at its largest coast town. Tribes and medieval factions
  never do. She never sails or fires yet.
- **Attack that town and she lies in the water near it**, with nobody aboard. A town with no water wide enough for her has her out at sea.
- **Beat everyone armed on the map and claim her** as any vehicle. A message says she is yours. Her faction builds another in about 120 days.
- **Or buy her**: a close friend that keeps one sells it for 105,000 silver, or builds you a new one in about 60 days, from the comms console
  ([buying a missile boat whole](buying-a-submarine.md)).
- **She is as good as the yards that built her**: a richer or more advanced faction's boat is a little quieter, a poorer one's a little
  louder. Her inspect pane says whose yards built her, and she keeps it when she is yours.

## Where to read more

What changed in each version is in [D'thorga Submarines' changelog](../../mods/PhobosSubmarines/CHANGELOG.md).

<!-- guide covers: PhobosSubmarines_StrategicSubmarine, PhobosSubmarines_SisterBoat, PhobosSubmarines_HerFrame, PhobosSubmarines_HullShop -->
<!-- guide covers: PhobosSubmarines_KeelBlock, PhobosSubmarines_HullSection, PhobosSubmarines_BulkheadRing, PhobosSubmarines_OuterPanel, PhobosSubmarines_SailSection, PhobosSubmarines_TubeSection, PhobosSubmarines_DoorSet, PhobosSubmarines_ShaftSet, PhobosSubmarines_StationConsole, PhobosSubmarines_SwitchboardSet, PhobosSubmarines_BallastPump, PhobosSubmarines_BatteryCell, PhobosSubmarines_MastSet at making-her-parts -->
<!-- guide covers: PhobosSubmarines_Helm, PhobosSubmarines_BallastPanel, PhobosSubmarines_SonarStation, PhobosSubmarines_PlotTable, PhobosSubmarines_FireControl, PhobosSubmarines_SignalsStation, PhobosSubmarines_PlantPanel, PhobosSubmarines_Switchboard at her-window -->
<!-- guide covers: PhobosSubmarines_Tube, PhobosSubmarines_LockoutChamber at her-tubes -->
<!-- guide covers: PhobosSubmarines_WatertightDoor at when-she-is-holed-and-lost -->
<!-- guide covers: PhobosSubmarines_Electrolyser, PhobosSubmarines_Scrubber, PhobosSubmarines_AirBurner, PhobosSubmarines_Still, PhobosSubmarines_CandleFurnace, PhobosSubmarines_CanisterBed, PhobosSubmarines_AirMonitor, PhobosSubmarines_ChlorateCandle, PhobosSubmarines_LithiumHydroxideCanister at her-air -->
<!-- guide covers: PhobosSubmarines_Sauna, PhobosSubmarines_Gym, PhobosSubmarines_LoungeWall, PhobosSubmarines_DaylightPanel, PhobosSubmarines_DeckPlating*, PhobosSubmarines_PlantDeckPlating, PhobosSubmarines_RubberMat*, PhobosSubmarines_WoodDeck* at comforts -->
<!-- guide covers: PhobosSubmarines_HullWall, PhobosSubmarines_PlantRoomWall, PhobosSubmarines_Bulkhead, PhobosSubmarines_Hatch, PhobosSubmarines_PlantRoomHatch, PhobosHullHatch at her-window -->
<!-- guide covers: PhobosResearch_PressureHulls, PhobosResearch_StrategicSubmarine at building-her -->

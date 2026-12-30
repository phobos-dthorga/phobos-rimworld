# Getting started

**Install the mods, pick the settings that are hard to change later, and know how to take a mod out again.**
[Back to the guide](README.md).

![A colonist reading a map spread on a truck's bonnet at sunset, crates of supplies at their feet](banners/getting-started.png)

**This guide is in the game too**, as the **D'thorga Guide** on the bottom bar. To open it at the right page, select one of our
things and press **Backslash**, the **?** on its main button, or **Guide** on its info card.

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#getting-started), for this chapter.
- **RimWorld 1.7 only.** No mod here supports 1.6.
- **Close RimWorld before installing or updating.** The install script refuses while the game runs, or while a File Explorer window
  is open inside an installed mod's folder.
- **Back up your save first**, every time you add, remove or update a mod. Saves are in
  `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Saves`, which most cloud sync tools skip.
- **Update every D'thorga mod together.** An older D'thorga Framework beside a newer D'thorga Vehicles is not supported.
- **Finish or cancel any vehicle or depot bay under construction before you update.** What they are built from can change
  between versions.

## Installing

**Nothing is on the Steam Workshop yet.** Every mod is built from source and copied into the game. You need Git, Python 3
and a .NET SDK that builds `net10.0`. Close RimWorld, then:

```text
git clone https://github.com/phobos-dthorga/phobos-rimworld.git
cd phobos-rimworld
python scripts/deploy.py --build --apply --all          build every mod, then copy every one into the game
python scripts/deploy.py --build --apply PhobosMedical  build and copy one mod (its folder under mods/)
python scripts/deploy.py --all                          only list what would be copied
```

- **Code → Download ZIP on GitHub gives you source, not a working mod**: the built files are not kept on GitHub.
- **Where the game is.** The script looks in this order: `--game <folder>`, the `RIMWORLD_PATH` environment variable,
  `"rimworldPath"` in `.local/install-settings.json`, then the usual Steam folder.
- **Backups.** Whatever it replaces is copied to `.local/deploy-backups/` first.
- **Textures.** If RimSort is installed, the script also prepares our textures, so you can skip RimSort's texture step for our
  mods. Without RimSort the mods still work.
- **More detail** for building: [building, testing and deploying](../development/building.md).

**The install script never edits your mod list.** Start RimWorld, open **Mods**, switch on what you want with what it needs, and
let the sorter order them:

1. Harmony, Core and the DLCs (the game puts these first).
2. **Vanilla Expanded Framework, Vehicle Framework, Dubs Bad Hygiene, VFE - Factory**: whichever of these the D'thorga mods you
   chose need ([the table below](#what-each-mod-needs), or [the diagram](README.md#the-mods)).
3. **D'thorga Framework.**
4. The other D'thorga mods, after the mods they change. Each About file asks for this, so RimSort does it.

**From the Steam Workshop, once the pages exist:**

1. **Subscribe to the mod, and to what it needs**: its README says which.
2. **Turn it on** in the Mods menu or in RimSort, in the order above.
3. **Read the settings below before loading a save.**

## What each mod needs

**Switch on everything in a mod's Needs column too**, or the game warns and the mod does not work. The other columns are optional:
the line under the table says what each means.

<!-- generated: table mod-requirements -->
Generated from each mod's own files by `python scripts/doc-tables.py --write`: change those files, not this table.

| Mod | Package ID | Needs | Loads after | Loads before | Game versions | Works with (optional) |
| --- | --- | --- | --- | --- | --- | --- |
| D'thorga Chemistry | `PhobosDthorga.Chemistry` | D'thorga Framework | RimWorld, Dubs Bad Hygiene, D'thorga Framework | none | 1.7 | D'thorga Industry, Dubs Bad Hygiene, Rimefeller |
| D'thorga Factory Additions | `PhobosDthorga.FactoryAdditions` | Harmony, Vanilla Expanded Framework, D'thorga Framework, Vanilla Furniture Expanded - Factory | RimWorld, Royalty, Ideology, Biotech, Anomaly, Odyssey, D'thorga Framework, Harmony, Vanilla Expanded Framework, Vanilla Chemfuel Expanded, Vanilla Furniture Expanded - Factory, VFE Factories: Buffs and tweaks, Adaptive Storage Framework, [sbz] Fridge, Medicines+, Deep Pills, Ushankas Biological Warfare, Combat Extended, Dubs Rimatomics, Hemofungus, Complementary Odyssey, Glitterworld Medicine Production, Farmable Neutroamine, Passive Exoskeletons, [DG]Simple Washing Machine, Vanilla Cooking Expanded, Dubs Bad Hygiene, Vanilla Races Expanded - Android | none | 1.7 | [DG]Simple Washing Machine, [sbz] Fridge, Combat Extended, Complementary Odyssey, Dubs Bad Hygiene, Dubs Rimatomics, Farmable Neutroamine, Glitterworld Medicine Production, Hemofungus, Medicines+, Passive Exoskeletons, The Dead Man's Switch, Ushankas Biological Warfare, Vanilla Chemfuel Expanded, Vanilla Cooking Expanded, Vanilla Races Expanded - Android |
| D'thorga Farming | `PhobosDthorga.Farming` | Vehicle Framework, D'thorga Framework | RimWorld, Vanilla Expanded Framework, Vehicle Framework, D'thorga Framework, Vanilla Cooking Expanded, Vanilla Plants Expanded, Vanilla Plants Expanded - More Plants | none | 1.7 | Combat Extended, Dubs Bad Hygiene |
| D'thorga Framework | `PhobosDthorga.Framework` | Harmony | RimWorld, Harmony, Combat Extended, Dubs Bad Hygiene, Vehicle Framework, Vanilla Expanded Framework, Rimefeller, The Dead Man's Switch - Expedition | none | 1.7 | D'thorga Chemistry, Dubs Bad Hygiene, Dubs Rimatomics, Hard Burn, Rimefeller, Vanilla Factions Expanded - Classical, Vehicle Framework, Vehicle Framework and Biotech, Vehicle Framework and Dubs Bad Hygiene, Vehicle Framework and Rimefeller, Vehicle Framework and RimHUD, Vehicle Framework and The Dead Man's Switch - Expedition, Vehicle Framework and Vanilla Expanded Framework, Vehicle Framework and Vehicles at Work, Vehicle Framework or D'thorga Signals and Society or D'thorga Industry |
| D'thorga Industry | `PhobosDthorga.Industry` | D'thorga Framework, D'thorga Signals and Society | RimWorld, Vanilla Expanded Framework, D'thorga Framework, D'thorga Signals and Society | none | 1.7 | none |
| D'thorga Medical | `PhobosDthorga.Medical` | Harmony, D'thorga Framework, Vanilla Expanded Framework | RimWorld, Harmony, Vanilla Expanded Framework, D'thorga Framework, Combat Extended, More Injuries (Continued), More Injuries: Organ Failure, Medical System Expansion 2, Search and Rescue, Hospitality (Continued), Vanilla Gravship Expanded - Chapter 1, Vanilla Furniture Expanded - Medical Module, Dubs Bad Hygiene, Useful Marks, `hlx.UltratechAlteredCarbon` | none | 1.7 | Combat Extended, Dubs Bad Hygiene, Dubs Rimatomics, `hlx.UltratechAlteredCarbon`, More Injuries (Continued), Search and Rescue, Useful Marks, Vanilla Gravship Expanded - Chapter 1 |
| D'thorga Patches | `PhobosDthorga.Patches` | Harmony, D'thorga Framework | RimWorld, Biotech, Harmony, D'thorga Framework, Vanilla Expanded Framework, Vehicle Framework, Vanilla Vehicles Expanded, RimThunder - Core, RimPacts - Diplomacy Overhaul, Combat Extended, `potemkinvillager.fixedwingaircraft`, Harrier VTOL Attack Aircraft, Spaceship Turret Hull, InterRim Ballistic Missile, Hind Helicopter Gunship, Mongoose Attack Helicopter, Close Air Support: A-10 Warthog & Su-25 Frogfoot, EA-6B Prowler Electronic Attack Aircraft, UH-60M Black Hawk (Vehicle Framework), `potemkinvillager.transporthelicopters`, `potemkinvillager.vtolsupplemental`, C-17 Globemaster III (Vehicle Framework), `potemkinvillager.c130hercules`, Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, Visit Settlements, `forti.rimmarket`, Vanilla Factions Expanded - Classical, Nice Research Tab, `Mortis.ApexMechanoids`, `hlx.UltratechAlteredCarbon`, `Srxf.DeadManSwitch.Legion`, Rimefeller, Dubs Bad Hygiene, Vanilla Nutrient Paste Expanded, `mrhydralisk.vnpereimaginedprogression` | none | 1.7 | Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, Biotech, C-17 Globemaster III (Vehicle Framework), `ChangzhengCoop.Power`, Close Air Support: A-10 Warthog & Su-25 Frogfoot, Combat Extended, Dubs Rimatomics, EA-6B Prowler Electronic Attack Aircraft, `forti.rimmarket` and Vehicle Framework, Fortified Features Framework, Harrier VTOL Attack Aircraft, Harrier VTOL Attack Aircraft or Hind Helicopter Gunship or Mongoose Attack Helicopter or Close Air Support: A-10 Warthog & Su-25 Frogfoot or EA-6B Prowler Electronic Attack Aircraft or Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, Harrier VTOL Attack Aircraft or Hind Helicopter Gunship or Mongoose Attack Helicopter or Close Air Support: A-10 Warthog & Su-25 Frogfoot or EA-6B Prowler Electronic Attack Aircraft or `potemkinvillager.transporthelicopters` or `potemkinvillager.vtolsupplemental`, Hind Helicopter Gunship, `hlx.UltratechAlteredCarbon`, InterRim Ballistic Missile, Mongoose Attack Helicopter, Mongoose Attack Helicopter or Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, `Mortis.ApexMechanoids`, Nice Research Tab, `OskarPotocki.VFE.Deserters`, `potemkinvillager.c130hercules`, `potemkinvillager.transporthelicopters`, `potemkinvillager.transporthelicopters` or `potemkinvillager.vtolsupplemental`, `potemkinvillager.vtolsupplemental`, Rimefeller and Biotech, RimPacts - Diplomacy Overhaul, RimThunder - Core, Spaceship Turret Hull and Combat Extended, `Srxf.DeadManSwitch.Legion`, UH-60M Black Hawk (Vehicle Framework), Vanilla Expanded Framework and Vehicle Framework, Vanilla Factions Expanded - Classical, Vanilla Nutrient Paste Expanded and Dubs Bad Hygiene, `vanillaexpanded.gravship2`, Vehicle Framework, Visit Settlements |
| D'thorga Signals and Society | `PhobosDthorga.RadioFramework` | D'thorga Framework, Vanilla Expanded Framework | RimWorld, Royalty, Ideology, Biotech, Anomaly, Odyssey, Harmony, Vanilla Expanded Framework, D'thorga Framework, Vehicle Framework, Combat Extended, Fortified Features Framework, The Dead Man's Switch, InterRim Ballistic Missile | none | 1.7 | Combat Extended, D'thorga Farming, Dubs Rimatomics, Fortified Features Framework, Hard Burn, InterRim Ballistic Missile, Odyssey, The Dead Man's Switch, `vanillaexpanded.achievements`, `vanillaexpanded.skills`, `VanillaExpanded.VBooksE`, Vehicle Framework |
| D'thorga Submarines | `PhobosDthorga.Submarines` | Harmony, Vehicle Framework, D'thorga Framework, D'thorga Vehicles, D'thorga Signals and Society | RimWorld, Harmony, Vanilla Expanded Framework, Dubs Bad Hygiene, Vehicle Framework, D'thorga Framework, D'thorga Vehicles, D'thorga Signals and Society | none | 1.7 | Dubs Bad Hygiene |
| D'thorga Vehicles | `PhobosDthorga.Vehicles` | Vehicle Framework, D'thorga Framework | RimWorld, Vanilla Expanded Framework, Vehicle Framework, D'thorga Framework, Vanilla Vehicles Expanded, Vanilla Vehicles Expanded - Tier 3, `ferny.progressionwaste`, HUMVEE, RimThunder - Roaring Tiger, RimThunder - Desert Sabre - Continued, Trains of the Rim, Harrier VTOL Attack Aircraft, Hind Helicopter Gunship, Mongoose Attack Helicopter, Close Air Support: A-10 Warthog & Su-25 Frogfoot, EA-6B Prowler Electronic Attack Aircraft, UH-60M Black Hawk (Vehicle Framework), `potemkinvillager.transporthelicopters`, C-17 Globemaster III (Vehicle Framework), `potemkinvillager.c130hercules`, Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, GTek's Vehicles - Oshkosh L-ATV, GTek's Vehicles - Navistar MaxxPro MRAP, Frontline Workshop, `turbo.rimworld.bmp1ifv`, Rimarrow: Search & Rescue | none | 1.7 | Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, Biotech, C-17 Globemaster III (Vehicle Framework), Close Air Support: A-10 Warthog & Su-25 Frogfoot, Combat Extended, D'thorga Signals and Society, Dubs Bad Hygiene, EA-6B Prowler Electronic Attack Aircraft, `ferny.progressionwaste` and Vanilla Vehicles Expanded, Frontline Workshop, Frontline Workshop and Combat Extended, `gabrieel1482.raidvehicleframework`, `gabrieel1482.raidvehicleframework` and Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra, `gabrieel1482.raidvehicleframework` and C-17 Globemaster III (Vehicle Framework), `gabrieel1482.raidvehicleframework` and Close Air Support: A-10 Warthog & Su-25 Frogfoot, `gabrieel1482.raidvehicleframework` and EA-6B Prowler Electronic Attack Aircraft, `gabrieel1482.raidvehicleframework` and `ferny.progressionwaste` and Vanilla Vehicles Expanded, `gabrieel1482.raidvehicleframework` and Frontline Workshop, `gabrieel1482.raidvehicleframework` and GTek's Vehicles - Navistar MaxxPro MRAP, `gabrieel1482.raidvehicleframework` and GTek's Vehicles - Oshkosh L-ATV, `gabrieel1482.raidvehicleframework` and Harrier VTOL Attack Aircraft, `gabrieel1482.raidvehicleframework` and Hind Helicopter Gunship, `gabrieel1482.raidvehicleframework` and HUMVEE, `gabrieel1482.raidvehicleframework` and Mongoose Attack Helicopter, `gabrieel1482.raidvehicleframework` and `potemkinvillager.c130hercules`, `gabrieel1482.raidvehicleframework` and `potemkinvillager.transporthelicopters`, `gabrieel1482.raidvehicleframework` and Rimarrow: Search & Rescue, `gabrieel1482.raidvehicleframework` and RimThunder - Core, `gabrieel1482.raidvehicleframework` and RimThunder - Desert Sabre - Continued, `gabrieel1482.raidvehicleframework` and RimThunder - Roaring Tiger, `gabrieel1482.raidvehicleframework` and `turbo.rimworld.bmp1ifv`, `gabrieel1482.raidvehicleframework` and UH-60M Black Hawk (Vehicle Framework), `gabrieel1482.raidvehicleframework` and Vanilla Vehicles Expanded, `gabrieel1482.raidvehicleframework` and Vanilla Vehicles Expanded - Tier 3, GTek's Vehicles - Navistar MaxxPro MRAP, GTek's Vehicles - Oshkosh L-ATV, Harrier VTOL Attack Aircraft, Hind Helicopter Gunship, HUMVEE, Mongoose Attack Helicopter, `potemkinvillager.c130hercules`, `potemkinvillager.transporthelicopters`, Rimarrow: Search & Rescue, Rimefeller, RimThunder - Desert Sabre - Continued, RimThunder - Roaring Tiger, The Dead Man's Switch, Trains of the Rim, `turbo.rimworld.bmp1ifv`, UH-60M Black Hawk (Vehicle Framework), Vanilla Chemfuel Expanded, Vanilla Expanded Framework, Vanilla Gravship Expanded - Chapter 1, Vanilla Gravship Expanded - Chapter 1 or Combat Extended, Vanilla Nutrient Paste Expanded, Vanilla Races Expanded - Sanguophage, Vanilla Vehicles Expanded, Vanilla Vehicles Expanded - Tier 3 |
| D'thorga Water Tap | `PhobosDthorga.WaterTap` | D'thorga Framework, Dubs Bad Hygiene | RimWorld, Dubs Bad Hygiene, D'thorga Framework, Vanilla Expanded Framework, Vanilla Furniture Expanded - Factory | none | 1.7 | Vanilla Furniture Expanded - Factory |
| D'thorga Weather | `PhobosDthorga.Weather` | D'thorga Framework | RimWorld, D'thorga Framework | none | 1.7 | Vehicle Framework |

**Needs** must be switched on too. **Loads after** and **Loads before** only set the order when those mods are on; they are not needed. **Works with** lists the mods that switch on extra content of this mod when they are on ("or": any one of them; "and": all of them).
<!-- end generated -->

## Settings to decide before a colony

**The setup wizard asks these for you.** Four things ask or tell you at the start:

| What | When | What it does | Its buttons and its setting |
| --- | --- | --- | --- |
| **The setup wizard** | On the main menu, the first time the game starts with D'thorga mods; again when you add a mod, with only what that mod brings | Asks how you like to play (Gentle, Standard or Harsh), then the main questions or every one, as you choose, by topic and only about mods you have. On the short way your play style answers the rest | **Skip setup** keeps your settings. **Setup and introduction** (D'thorga Framework's settings, General) opens all of it again |
| **The same questions for a new colony** | On a page after the storyteller | Sets the play style and the questions for the colony ahead, the main ones first | **Next** goes through its steps and on to the world; **Keep my settings** changes nothing. **Offer the D'thorga setup when starting a colony** turns the page off |
| **The First steps letter** | Once, a couple of hours after landing | Says what is worth building or watching for in the first days, a line for each D'thorga mod you have | **Send a first-steps letter in a new colony** turns it off |
| **A mod's big news** | On the main menu once, after the setup wizard, when a mod you have brings some | Tells of a new feature, or something to do before you carry on with a colony | **News** on the main menu, and **Read the news** beside **Setup and introduction**, show it again. **Show a mod's big news when it updates** turns the window off |

- **Answers on the new colony page take effect only once the colony starts**: go back to the main menu, or load a save, and they are
  put back. The settings are the same for every colony.
- **Answers that need a restart are greyed there**: set them from the main menu.

The settings in the table below are awkward to change mid-colony, or worth knowing before your colonists meet them; most others
can change at any time. They are under **Options > Mod settings**, one entry per mod. **Type in the search box to find a setting
on any page**; a setting that needs a restart says so beside its name.

<!-- generated: table settings-before-a-colony -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Starts as column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Mod and page | Setting | Starts as | Why decide now |
| --- | --- | --- | --- |
| D'thorga Vehicle Systems: Which vehicles | **Which vehicles** (all, Only D'thorga vehicles, per mod, per kind) | Every vehicle with a fitting design | **Needs a restart.** Every Vehicle Framework vehicle, from any mod, gains a battery, coolant, oil, tyres, brakes and wear unless you narrow this. Switching vehicles off later is safe |
| D'thorga Vehicle Systems: Engines and driving | **How engines and drivetrains work** | Full drivetrain | A laden truck in sand, mud or snow slows, down to a crawl. **Drivetrain shown, speeds unchanged** keeps every vehicle at its author's speeds |
| D'thorga Vehicle Systems: Aircraft and sling loads | When an aircraft is too heavy or too hot to lift off, hover onto its pad or land at a journey's end | Refuse it: use the runway, or lighten it | A heavy jet on a hot day lands on a runway instead of its pad, a laden helicopter may refuse to lift off, and one that cannot hover where it arrives comes in for a rolling landing. "Allow it, at a cost to the engine" and "warn only" are the others |
| D'thorga Vehicle Systems: Engines and driving | Jump-start leads must be crafted / Every vehicle carries a booster pack | On / Off | A flat battery needs a **jump-start kit** or a **booster pack** you made beforehand. Make one before you need it |
| D'thorga Vehicle Systems: Repairs, service and fittings | Destroyed parts need replacing | On | A destroyed engine stops a vehicle until a new one is made and fitted |
| D'thorga Vehicle Systems: Steam and electric | Boiler explosions / Realistic feed water | Off / Off | Steam locomotives (Trains of the Rim) only. On, a boiler run dry can explode, and a tender takes its real 68,000 litres |
| D'thorga Framework: General | **Machines break down by use, not by chance** | Off | For D'thorga buildings only. On, a machine fails after long running and says so beforehand, so a builder can service it first (10 steel). Change it whenever you like |
| D'thorga Framework: General | **Parts of working machines wear** | On | For D'thorga Chemistry. Off, its machines never wear and need nobody to mend or adjust them. Change it whenever you like |
| D'thorga Framework: General | Parts for building | Other mods' parts where installed | **Needs a restart.** Where RimThunder or Vanilla Vehicles Expanded makes a part, our vehicles ask for theirs. "Always our own parts" asks only for ours |
| D'thorga Vehicle Systems (Display, sound and stories), D'thorga Medical (General), the radio, each on its own | How much to show | Plain | How much each screen shows: Plain, Operator or Engineer ([what they mean](README.md#words-this-guide-uses)). Change it whenever you like |
| D'thorga Medical: Emergency dosing | People in pain fetch their own painkillers | On | **Check your drug policies first.** A colonist on their feet in pain takes the best painkiller their policy allows, so addiction and overdose are real risks |
| D'thorga Medical: Caustic gas | Tox gas acts fast | Off | Off (slow-acting), gas stings, seems to pass, and **the harm comes from about 4 hours later**, over two or three days. Keep gassed colonists in bed |
| D'thorga Medical: Burns and smoke | Fires heat the air around them in the open | On | Standing beside a blaze in the open now hurts; crops near it stop growing |
| D'thorga Medical: Triage | How far the doctors may go without orders, by default | To save life (guests: never) | Doctors queue only life-saving operations unless you raise it, per person or by group |
| D'thorga Signals and Society | Metres per map cell | 1 | **Changes which links work.** Changing it mid-colony changes every contact's range |
<!-- end generated -->

Three D'thorga Framework settings you may never touch, but should know about:

- **D'thorga sounds volume** (100%): one slider for every D'thorga sound, from silent to twice as loud.
- **Keep the game's log going after its message limit** (on): RimWorld stops logging after 10,000 messages; this restarts it, up
  to 25 times a session, so a report still has the end of the log.
- **Say when D'thorga code was part of an error** (on): after an error that passed through D'thorga's code, one line in the log
  says so. Tell D'thorga about it too, and not only the other mod's author.

## Standby power

D'thorga Framework makes idle buildings use less power, and puts indoor lights out when no one is in the room. It is on by default.

- **Lights:** an indoor light goes dark about ten seconds after no one awake is left in its room, and comes on within about a second
  when someone walks in. Outdoor lights and sun lamps stay as they are.
- **Machines:** idle, each of these draws **10%** of its power. Its power line shows the lower figure, and its description says it
  is on standby.

| Building | Draws its full power only while |
| --- | --- |
| Workbench, research bench, television | Someone works at it or watches it |
| Turret | It has a target |
| Hydroponics basin | Something grows in it |
| Vitals monitor | A bed beside it is occupied |
| Powered door | It stands open |

- **Nothing stops working.** A turret on standby still fires, a door still opens at once, and a bench starts at full power the
  moment someone starts work.
- **Find it under Options > Mod settings > D'thorga Framework > General, Standby power**: a switch for each kind, and how much an
  idle building draws (0% to 30%).
- **It switches itself off while LightsOut or Turn It On and Off - RePowered is active**, as they do the same job. Switch those off
  to use it.
- Safe to add to a colony and to remove from one.

## Radioisotope generators

D'thorga Framework adds four generators with nothing that moves and nothing to fill (Architect, **D'thorga**). They give power day
and night.

<!-- generated: table radioisotope-generators -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column, the After column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Generator | Size | Cost | Warms like | After |
| --- | --- | --- | --- | --- |
| Small, 150 W | 1 by 1 | 40 steel, 10 plasteel, 85 uranium, 1 component | Half a heater | Fabrication |
| Small, 300 W | 1 by 1 | 60 steel, 15 plasteel, 170 uranium, 2 components | A heater | Fabrication |
| Large, 600 W | 2 by 2 | 120 steel, 35 plasteel, 340 uranium, 3 components, 1 advanced component | Two heaters | Advanced fabrication |
| Large, 1,200 W | 2 by 2 | 200 steel, 60 plasteel, 680 uranium, 4 components, 1 advanced component | Four heaters | Advanced fabrication |
<!-- end generated -->

- **They cannot be switched off, and they warm the room in summer too.** Put one in a frozen hall or a greenhouse, never in a cold
  store. Outdoors the heat is lost.
- **Keep them away from fighting.** Whole, they give no radiation. An explosion that destroys one, or damages it below a third of
  its health, can crack the capsule one time in ten. Then radioactive dust lies round it, and its fuel is lost.
- **To clean the dust up**: put the place in the home area, send one person **in a gas mask**, and keep everyone else out with an
  allowed area. Rain does not wash it off and it does not fade. Lingering in it without a mask is a small dose an hour, which adds
  up (needs [D'thorga Medical's radiation](medical-radiation.md); without it the dust is only dirt).
- **What a break does is a setting**: Options > Mod settings > D'thorga Framework > General, Radiation, **When a radioisotope
  generator or cell is broken**. A vehicle wrecked by an explosion can crack the one it carries, by the same setting.
- **The [cell in a radio station](radio.md#station-batteries-and-solar) follows the same setting**: a station destroyed, or damaged
  below a third of its health, can crack it. That leaves dust in a cell or two, and a station still standing needs another cell.
- **The fuel comes back whole** when you take one down, or when one is destroyed and its capsule holds. They can be packed up and
  moved, and are heavy.
- **They weaken slowly**, by 0.8% a year: after 20 years a 1,200 W one gives about 1,020 W. The pane says how much is left. One
  built anew from old fuel starts afresh.
- **They make no radio noise**, so they are the one power source to put beside an [antenna](radio.md).
- **With Dubs Rimatomics** they take its plutonium instead: 15, 30, 60 and 120. They are much lighter then.

Away from home:

| Where it is | What it does |
| --- | --- |
| A small one, packed up in a vehicle's cargo | Keeps working: it charges the vehicle's batteries day and night, and a booster pack aboard while parked. It warms only the cargo, and gives the people aboard a very small dose over time (with D'thorga Medical's radiation) |
| A small one in a **radioisotope generator cradle** (Vehicle workshop, Living aboard) | The strongest small one aboard is strapped in under the body. Its heat also keeps the parked engine and the batteries warm, and warms the cab, which grows hot in hot country |
| In a caravan | The caravan camps warmer at night: about ten degrees for a 300 W one, fifteen at most, and never above 20 degrees, so fewer cold injuries on a long trip through snow |
| Left at a repeater mast | Runs the mast's amplifiers, a weather station, a listening post and a radio beacon: [the repeater mast](supply-network.md) |

## Power lines

With D'thorga Signals and Society, a home's power can be sent across the world map, to other homes of yours, far radar sites and towns that pay for it: [power lines](power-lines.md).

## Research

Our research projects sit on their own **D'thorga** tab in the research window. Dry docks and the strategic submarine are on
**D'thorga: Submarines**. The Fathom seabed crawler's are on **D'thorga: Seabed**, which is set aside for now with her and shows only in a
colony that has already researched some of it ([submarines](submarines.md)). An existing colony that had already researched what one of our projects replaced gets that project free, once, when it loads.

<!-- generated: table research -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the After column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Project | After | Opens |
| --- | --- | --- |
| Vehicle parts | Machining | The vehicle parts bench, its engine assembly, transmission, drivetrain and electrical kits, hydraulic actuator, electric motor (and, after Fabrication, the flight computer), and the inspection pit |
| Vehicle electrics | Electricity | The generator truck's research |
| Vehicle tuning | Vehicle parts | The dyno bay, for tunes and grades |
| Heavy-duty parts | Vehicle parts | Heavy-duty grades of parts |
| Vehicle depots | Vehicle parts, Electricity | The depot bay |
| Booster packs | Battery | The booster pack |
| Turbine engines | Fabrication, Vehicle parts | The gas turbine assembly and the turbine blade set it is built around, the reduction gearbox and the hot-section kit |
| Tipper hauler, bulk tanker, generator truck, drill rig, survey truck | Vehicle parts, Electricity, Vehicle electrics, Deep drilling, Ground-penetrating scanner; Vehicle parts and one of the others, by vehicle | Each working vehicle ([working vehicles](working-vehicles.md)) |
| Submersible hull and its branch | Vehicle parts, Battery | The Fathom seabed crawler and its upgrades ([submarines](submarines.md)) |
| Dry docks, pressure hulls, strategic submarine | Stonecutting, Machining, Electricity, Fabrication, Vehicle parts, Battery, Anti-satellite missile; in that order | The dry dock and the hull shop, then a hull's sections, then the great missile boat ([the strategic submarine](strategic-submarine.md#building-her)) |
| Clinical equipment, respiratory care, burn care, anaesthesia, bronchodilators, piped oxygen | Medicine production, Hospital bed, Vitals monitor, Drug production, Oxygen network | D'thorga Medical's equipment ([medical](medical.md#equipment)) |
| Lime burning, nitrogen fixing, works refinement | Stonecutting, Microelectronics; in that order | The lime kiln, then the fertiliser works and its gas pipes, then its finer upgrades ([chemistry](chemistry.md)) |
| Boron refining | Nitrogen fixing | The leaching tank ([chemistry](chemistry.md#the-leaching-tank)) |
| Local radio | Microelectronics | Radios, the base station and antennas ([radio](radio.md)) |
<!-- end generated -->

**Vehicle upgrades wait for the research they name**, on every vehicle, ours or another mod's (the Harrier's incendiary and EMP
bombs, for two). Select the upgrade: the **Upgrade** button names the project still to finish.

## Adding a mod to a running colony

**Every D'thorga mod is safe to add to a colony you are already playing.** Back up the save, switch the mod on, load. Two
things to know:

- **D'thorga Medical replaced five older mods** (Burns and Smoke, Emergency Dosing, Triage, Medical Equipment, Medical Save
  Bridge). **Switch all five off and D'thorga Medical on in the same change.** Your colony and settings carry over.
- **D'thorga Patches replaced D'thorga Vehicle Patches and D'thorga Missile Patches** the same way: both off, this one on.

RimSort warns you if an old one is left on.

## Removing a mod

**Do these steps first, then save, then switch the mod off.** Without them the colony still loads, with error lines in the log
for what went missing, and with vehicles the save may fail to load.

| Mod | Before you remove it |
| --- | --- |
| D'thorga Framework | Remove the mods that need it first. If vehicles used the systems, do the numbered steps under this table |
| D'thorga Vehicles | **Scrap every one of our vehicles** (tipper, tanker, drill rig, survey truck, generator set, excavator, seabed crawler, every trailer and field kitchen, the Osprey, the C-27J): they go with the mod. Pack up a set-up generator set first, or its cable end is left behind. **Take every vehicle out of every garage**, and **empty and deconstruct every bulk bunker and loading chute**, or their goods are left on the ground. Other mods' vehicles go back to the general systems |
| D'thorga Farming | **Empty every bin, silo, combine and drill**: the machines go with the mod, with the grain and seed in them, and so do wood chips. Paddocks become plain growing zones |
| D'thorga Submarines | Put her crew ashore and unload her: the strategic submarine, her sisters and a frame in dock go with the mod |
| D'thorga Medical | In its settings press **Remove every condition this mod adds, from every pawn**. Deconstruct its machines and burn unit beds; sell, use or destroy its items |
| D'thorga Factory Additions | Remove the bills it added from each machine's Processes tab and let running batches finish. Deconstruct every deep factory hopper and fabrication bay |
| D'thorga Chemistry | Let haulers empty its bins, then deconstruct every machine, gas holder, valve and pipe: you get part of the steel back. Quicklime and urea stay, as they are D'thorga Framework's |
| D'thorga Weather | Nothing: its barometers and weather screens go with it. Deconstruct them first to get part of the wood and steel back |
| D'thorga Water Tap | Deconstruct every tap, and **lay a pipe back where each stood**, or the plumbing is cut in two |
| D'thorga Patches | Delete bomb, rocket and heavy-casting bills it added. With Combat Extended: use up or sell bomb cases, bomb fills and missile seeker heads, and deconstruct turret hulls built under it |
| D'thorga Industry | **Give up any pit of your own**, so nobody is left living in one. The towns' halls go with it, and their towns get used to it at once |
| D'thorga Signals and Society | Deconstruct every radio building and drop every hand-held. Wait until no raid is on a home map: raiders it sent first for a radio or your stores would be left leaderless |

**D'thorga Framework, if vehicles used the systems.** Load the colony and do these in order:

1. **Delete every vehicle park and service yard zone.**
2. **Take every vehicle out of every garage.**
3. **Recover every sling wreck, lost convoy and depot** on the world map.
4. **Let a water drop run land and unload every litter.** Switch off **Take casualties aboard** first, or carriers keep bringing more.
5. **Take any extra fuel tank off** and **open every closed cabin and room** (Open cabin on the Osprey), and bring everyone out:
   whoever a closed one still holds is lost when Vehicle Framework goes.
6. **Finish or let run out every open contract from a settlement**: its quest would not load.
7. Sell or use up jump-start kits and booster packs for a clean log: they vanish with an error line each.
8. Press **Remove the added parts from this colony's vehicles** in **D'thorga Vehicle Systems** settings, then save.

Whatever you leave in place at steps 1 to 5 goes with the mod, with what is in it. A line per missing map component on the next load is harmless.

## When something goes wrong

- **Read [help and troubleshooting](../../SUPPORT.md).** It says where the game's log is, and what a useful report needs.
- **Several other mods quietly stopped working at once?** That is a bug in Harmony 3.0.3.0 with Loading Progress, not in our
  mods; [the fix](../../SUPPORT.md#harmony-3030-and-loading-progress) is one launch option. Our mods don't need it.
- **Every D'thorga mod writes one line to the log as it loads**, naming its version and the optional mods it found. Check that
  line first.
- **Every button of ours that refuses says why**: rest the mouse on it. A building's inspect pane names the one thing it waits
  for.

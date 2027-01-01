# Tie-ins with other mods: the register (13 Nov 2026)

**A register of what exists, not a design.** Every place one of our mods works with another author's mod when that mod is active,
read from each mod's `LoadFolders.xml`, the `MayRequire` entries in our Defs and the optional-mod checks in our C# on 13 November
2026. The owner's verdicts are in the [test list](in-game-test-pass.md). New links waiting on the owner are in
[soft-dependency cross-links](archive/soft-dependency-crosslinks.md) and [air-defence tie-ins](signals-and-defence/air-defence-tie-ins.md).

## Read this first

- **143 tie-in folders across twelve mods** (recounted 2 Jan 2027: Vehicles 37, Patches 38, Factory Additions 16, Framework 18,
  Medical 8, Farming 2, Chemistry 7, Signals and Society 13, Water Tap 1, Weather 1, Submarines 1, Industry 1; 188 entries in the `LoadFolders.xml` lists, because a folder and its `1.7` or
  `Common` subfolder are listed as separate entries), all switched on by `IfModActive` or `IfModActiveAll` in the mod's
  `LoadFolders.xml`, plus a handful of tie-ins in C# that check for a mod by name. D'thorga Radio Framework's first, Vehicle
  Framework, came in its 0.10.0 (Vanilla Expanded Framework's pipe system is a hard dependency there, not a tie-in).
- **No tie-in hard-references another author's assembly.** C# finds their types and Defs by name through
  `src/PhobosFramework/OptionalMods.cs`; code that must name their types sits in its own assembly under the tie-in's `1.7` folder.
- **A patch for another author's fault** is a tie-in too, and is listed here as one, but its record is
  [patches for other authors' faults](temporary-patches.md), which says when each can go.
- **Keep this register current**: a change that adds, removes or widens a tie-in adds or edits its row in the same commit.
  **The gate holds the folders to it** (`tests/test_tie_in_register.py`, 24 Nov 2026): each mod's section must name every
  conditional folder in its `LoadFolders.xml` as `Mods/<Folder>`, name none that is gone, and the counts above must match.
  C# tie-ins that check for a mod by name are not checked.

## How a tie-in is built here

| Need | How | Example |
| --- | --- | --- |
| Defs or patches only when the mod is active | A `Mods/<Other>/` folder listed in `LoadFolders.xml` with `IfModActive` | `mods/PhobosMedical/Mods/MoreInjuries` |
| Needs two mods at once | `IfModActiveAll="A,B"` | `mods/PhobosFramework/Mods/VehiclesHygiene` |
| One entry in a shared Def | `MayRequire="packageId"` on the list entry | Substitutes in `mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/PartSupplies.xml` |
| A patch to their Def | `PatchOperationFindMod`, or a patch inside the tie-in folder | Factory Additions' piped chemfuel and neutroamine |
| C# that reads their state | `OptionalMods.IsActive`, type and Def lookups by name | `src/PhobosFramework/Gases/CombatExtendedSmoke.cs` |
| C# that must name their types | A separate assembly loaded only from the tie-in's `1.7` folder | `src/PhobosPatches.Irbm`, `src/PhobosFramework.Vehicles.Pipes` |

## D'thorga Framework

| Other mod (packageId) | What the tie-in does | Kind | Where |
| --- | --- | --- | --- |
| Custom Base Framework (`evileyeguy.custombaseframework`) | Its reserve's people are put back on the map before a blast (0.364.0; a `PhobosHeldPawnsDef` row naming its own method, read by name) | XML, by name | `Common/Defs/Phobos/HeldPawns.xml` |
| Vehicle Framework, D'thorga Signals and Society (`PhobosDthorga.RadioFramework`) or D'thorga Industry (`PhobosDthorga.Industry`): any one of them | The Framework's world part (0.957.0, [a home for every piece of the Framework's code](tools-and-code/framework-homes.md), slice fh-s6): territory, crossing and way-finding, dispatches, the picture of the sky, the sea, what each side knows, factions' plans of attack, towns' kinds and losses, remote trade, the ground sheet. Its own assembly, listed before the vehicle part's so the game loads it first | C# + XML | `Mods/World/1.7`, `Mods/World/Common` |
| D'thorga Chemistry (`PhobosDthorga.Chemistry`) | The Framework's plants part (0.958.0, [a home for every piece of the Framework's code](tools-and-code/framework-homes.md), slice fh-s7): process plants, their stores, hatches and hands, our own gas, liquid and heated pipes, and the chemistry engine's rules. Its own assembly; what other code asks of it goes through the core's `PlantNetworks.Part` | C# + XML | `Mods/Plants/1.7`, `Mods/Plants/Common` |
| Vehicle Framework (`SmashPhil.VehicleFramework`) | Every vehicle system: loadouts on any of its vehicles, parts, health, fittings, tunes, the sling, the fleet board, research gates; its caravan world objects | C# + XML | `Mods/VehicleFramework` |
| Dubs Bad Hygiene (`Dubwise.DubsBadHygiene`) | The shared plumbing reader and the plumbing laid beneath our things; its biosolids feed a field's soil (0.434.0) | C# + XML | `Mods/DubsBadHygiene/1.7`, `Mods/DubsBadHygiene/Common` |
| Altered Carbon 2: ReSleeved (`hlx.UltratechAlteredCarbon`) | A person's letters, licence, hours, places and keepsakes follow their neural stack into a new body, a cast borrows the far body, a duplicated stack is a person of their own, and nobody whose mind is kept is told as dead (0.1065.0, [the plan](other-mods/altered-carbon-plans.md), step 11). Found by name; with one name gone it all stays off, with one line in the log | C#, by name | `Mods/AlteredCarbon/1.7` |
| Vehicle Framework + Dubs Bad Hygiene | Vehicles take water from plumbing; tanker ports for plumbing and septic tanks; the survey truck's groundwater sensor; hidden plumbing beneath a parked trailer that takes water (0.111.0) | C# | `Mods/VehiclesHygiene/1.7` |
| Vehicle Framework + Rimefeller (`dubwise.rimefeller`) | The drill rig's oil-well job; the parked tanker lays Rimefeller's hidden pipeline and pumps crude and chemfuel through it (0.109.0, SD4) | C# | `Mods/VehiclesRimefeller/1.7` |
| Rimefeller (`dubwise.rimefeller`) | Names its oil pipeline's crude and chemfuel networks for plant links, so a plant can draw from and give to them; nothing of Rimefeller's changes (0.670.0, FD4) | C# | `Mods/PlantsRimefeller/1.7` |
| Vanilla Expanded Framework (`OskarPotocki.VanillaFactionsExpanded.Core`) | Names every pipe network made with its pipe system for plant links, as `PipeNet:` and the network's defName, so a plant can draw from and give to it (0.1069.0, FC68) | C# | `Mods/PlantsPipes/1.7` |
| Vehicle Framework + Vanilla Expanded Framework (`OskarPotocki.VanillaFactionsExpanded.Core`) | Parked tankers and rigs join its pipe networks; vehicles refuel from a chemfuel line | C# | `Mods/VehiclesPipes/1.7` |
| Vehicle Framework + Vanilla Expanded Framework | The vehicle garage outpost and its button on vehicle caravans | C# + XML | `Mods/VehiclesOutposts` |
| Vehicles at Work (`shengchipangxieyaotuke.vehiclesatwork`) | Its trips leave out vehicles our systems refuse to move, and a called-off trip gives our reason (0.108.4, SD1, VW1); a vehicle with a depot bay is parked in it when it brings one home, and a bay counts as a lot for its Drive work (0.176.0, VW2); its Drive work fetches drivers for our waiting errands, its drivers lists are obeyed, and its trips leave a waiting truck alone (0.177.0, VW3); its trips stop clear of fires (0.403.0, VW9) | C#, by name; XML (`Mods/VehiclesAtWork`) | `src/PhobosFramework.Vehicles/Service/VehiclesAtWorkPatches.cs` |
| Vehicle Framework + RimHUD (`Jaxe.RimHUD`) | A RimHUD value for the vehicle a pawn is in | XML | `Mods/VehiclesRimHUD/Common` |
| Vehicle Framework + Biotech (`Ludeon.RimWorld.Biotech`) | Mechlinked vehicles (0.282.0): the mech control link fitting and its research, after basic mechtech ([autonomous vehicles by radio](archive/autonomous-vehicles.md), step 7b) | XML | `Mods/VehiclesBiotech/Common` |
| Vehicle Framework + The Dead Man's Switch - Expedition (`Aoba.DeadManSwitch.Expedition`) | Aircraft in flight on the world map are tracks its air defence sees and fires at, through its published `AirDefenseExtensionDef`; the warning receiver hears its radars; chaff and flares cut its hit chance and slow its locks; its launch-risk prompt before our take-offs; a closed sky (Fortified Features Framework's alert counter, by name) refuses take-off (0.119.0; AD2, AD3, AD7) | C# + XML | `Mods/VehiclesDmse` |
| RimThunder (`rimthunder.core`, `aoba.rimthunder.roca`, `rimthunderteams.rimthunder.desertsabre`) | Its vehicles are never stalled by EMP, as its authors chose, but still take the military effect (0.109.0, SD9) | XML list read by C# | `Rules_VehicleSystems.xml` |
| Combat Extended (`CETeam.CombatExtended`) | Its smoke inhalation and smoke sensitivity read by our gas rules; vehicle hit weights and blast penetration under its armour; its ammunition system setting and which ammunition cooks off, read for ammunition cooking off in a burning vehicle's cargo (Framework 0.113.0, cross-links G13); its public list of hit boxes, joined so it shoots at an armoured vehicle's full width (Framework 0.154.0) | C#, by name | `src/PhobosFramework/Gases/CombatExtendedSmoke.cs`, `MaskFactor.cs`, `CombatExtendedRules`, `src/PhobosFramework/CombatExtendedAmmo.cs`, `src/PhobosFramework.Vehicles/Armour/CombatExtendedHitWidth.cs` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | Its nuclear strike on a map brings out a base's held reserve and gives the radiation burst its Def carries, scaled by its yield (0.504.0; a prefix on `NuclearStrike.StartStrike`, by name; the figures are D'thorga Patches') | C#, by name | `src/PhobosFramework/Health/RimatomicsStrikeBurst.cs` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | One hold per raid (0.383.0): its ATOM radar never holds a raid already held, and a raid it lets go is held by nothing else (two patches on `RimatomicsResearch`, by name) | C#, by name | `src/PhobosFramework.World/Incidents/RaidHolds.cs` |
| Vanilla Factions Expanded - Classical (`OskarPotocki.VFE.Classical`) | Its cement press makes our cement too, a chunk to 20 in a day; its own concrete is untouched (0.1024.0, [HM274](machines-and-chemistry/kiln-and-cement.md)) | XML | `Mods/Classical` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | The radioisotope generators (0.441.0) are made with its plutonium in place of uranium, and weigh less ([radioisotope power](archive/rtg.md)) | XML | `Mods/Rimatomics` |
| Fortified Features Framework (`AOBA.Framework`) | One hold per raid (0.383.0): its radars catch no drop pods of a raid already held (a postfix on `MapComponent_AirDefense.ResolveDefender`, by name) | C#, by name | `src/PhobosFramework.World/Incidents/RaidHolds.cs` |
| Hard Burn (`cjessop.hardburnoverhaul`) | Our goods at nine of its stations and ships, by our trade tags (0.987.0, slice `hb-s4` of [the review](archive/hard-burn-review-2026-12-29.md#hb-s4-as-built)): vehicle parts, propellants, chemicals, radios, camp gear, medical goods, computers and bombs. It buys what it sells. Nothing of its own is changed | XML | `Mods/HardBurn` |
| Hard Burn (`cjessop.hardburnoverhaul`) | Its hard burns and collisions jolt a ship: a vehicle nobody chained to her deck slides, and an alert names it (0.993.0, slice `hb-s6` in [secured aboard](space/secured-aboard.md#pieces-1-and-2-as-built)). It moves no vehicle itself, and a bulkhead with one in its doorway stays open. A ramming trips works and generator halls aboard, and hurts a full tank (0.994.0). If a name of its is gone, the log warns | C#, by name: `Machines/HardBurnJolts.cs`; `Service/HardBurnVehicles.cs` in the vehicle part |
| Any mod that edits a blueprint's cost at start-up, as Supplemental Framework for VTOL Vehicle (`potemkinvillager.vtolsupplemental`) does since its build of 21 Dec 2026 | A thing with a parts bill of ours costs what the bill says: its shell is taken before any start-up code runs, and a bill whose cost another mod changed is worked out again once every mod's start-up code has run, with a log line naming each; things with no bill of ours keep the other mod's changes (0.846.1). No mod is named | C# | `src/PhobosFramework/Bills/PartsBills.cs` |
| Any mod with a cough sound | Our coughs stand down when another mod sounds one (the list is empty today) | C# | `src/PhobosFramework/Sounds/PhobosSounds.cs` |
| Planetsmith (`aspctt.planetsmith`) | A world tile's ground sheet takes its dryness, drainage, distance from the sea, monsoon, coldest and warmest season and prevailing wind, on a world it made with 1.3.0 or later (`PlanetsmithClimateCache.IsValid`); each figure falls back alone to our own sum (0.770.0, [world industry](world/world-industry.md), Part D). GPL: read by name, nothing copied | C#, by name | `src/PhobosFramework.World/WorldMap/PlanetsmithClimate.cs` |
| [SR]Realistic Ore Generation (Continued) (`Mlie.SRRealisticOreGeneration`) | Its surface and deep ore shares for a tile win over the world seed's ore field in the ground sheet, asked one tile at a time when that tile's sheet is first asked (0.770.0, [world industry](world/world-industry.md), Part D) | C#, by name | `src/PhobosFramework.World/WorldMap/RealisticOres.cs` |
| Odyssey (`Ludeon.RimWorld.Odyssey`), or any mod with tile features | Tile features by defName feed the ground sheet (mineral rich, quarry, junkyard, geothermal, dry lake and others); without them, nothing (0.770.0) | XML, by name | `Common/Defs/Phobos/WorldIndustry/GroundSheet.xml` in `Mods/World` |
| Odyssey (`Ludeon.RimWorld.Odyssey`) | Every vehicle can be chained down to a gravship's deck, and one left loose slides when she crash-lands (0.993.0, [secured aboard](space/secured-aboard.md)); the launch window names the loose ones. A heavy blow trips a running works or generator hall aboard (0.994.0) | C#: `Machines/RoughLandingJolts.cs`, `Machines/MachineTrips.cs`; `Hold/CompPhobosDeckChains.cs` in the vehicle part |

## D'thorga Vehicles

All XML; the code is in the Framework.

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| Vanilla Vehicles Expanded (`OskarPotocki.VanillaVehiclesExpanded`) | Loadouts for its vehicles and aircraft, empty masses, open cabs | `Mods/VanillaVehiclesExpanded` |
| Vanilla Vehicles Expanded - Tier 3 (`OskarPotocki.VanillaVehiclesExpandedTier3`) | Loadouts for the Cherokee (its sling stands down for `yaroslav.cherokeesling`), Louie, Goliath, Big Rig and the rest; climate-controlled cabs; masses | `Mods/VanillaVehiclesExpandedTier3` |
| HUMVEE (`hmv.lunartika`) | Loadout | `Mods/HUMVEE` |
| RimThunder Roaring Tiger (`aoba.rimthunder.roca`), Desert Sabre (`rimthunderteams.rimthunder.desertsabre`) | Loadouts | `Mods/RimThunderRoaringTiger`, `Mods/RimThunderDesertSabre` |
| Harrier VTOL (`potemkinvillager.av8bharrier`), Hind (`potemkinvillager.mi24hindhelicopter`), Mongoose (`potemkinvillager.mongooseattackhelicopter`) | Aircraft loadouts | `Mods/HarrierVtol`, `Mods/HindHelicopter`, `Mods/MongooseHelicopter` |
| Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra (`potemkinvillager.attackhelicopters`) | Loadouts for all three: real turboshafts, rotor drive, avionics, radar on the Apache and Alligator; our world-map side spends its flares once its dispensers are fitted (0.171.0; the SuperCobra 0.194.0) | `Mods/AttackHelicopters` |
| EA-6B Prowler (`potemkinvillager.ea6bprowler`) | Aircraft loadout and its ICAP upgrades (0.99.0) | `Mods/EA6BProwler` |
| Close Air Support (`potemkinvillager.CloseAirSupport`) | Loadouts for the A-10 and Su-25, which start as their early versions, and their service-life fittings | `Mods/CloseAirSupport` |
| UH-60 Black Hawk (`z3nt3.uh60blackhawk`), C-17 Globemaster III (`z3nt3.c17globemaster`), C-130 Hercules and C-295 (`potemkinvillager.c130hercules`, 0.160.0) | Aircraft loadouts | `Mods/UH60Blackhawk`, `Mods/C17Globemaster`, `Mods/C130Hercules` |
| Vanilla Vehicles Expanded + Progression: Waste (`ferny.progressionwaste`, 0.162.0) | The garbage truck's loadout: hydraulics for its compactor, whose button waits on them | `Mods/ProgressionWaste` |
| Transport Helicopters: Chinook & Caracal (`potemkinvillager.transporthelicopters`) | Loadouts for both: real turboshafts, rotor drive, avionics, our vehicle hook; our dispensers come with its own Self-Protection Suite node (0.137.0) | `Mods/TransportHelicopters` |
| GTek L-ATV (`killerbot.jltv`), MaxxPro (`killerbot.navistarmaxxpro`) | Loadouts; the MaxxPro's M2HB and Mk 19 as extra gun ring mounts (Vehicles 0.125.0) | `Mods/GTekLATV`, `Mods/GTekMaxxPro` |
| Frontline Workshop (`serinairo.frontlineworkshop`), BMP-1 (`turbo.rimworld.bmp1ifv`) | Loadouts; with Combat Extended too, Frontline's six standalone guns as extra gun ring mounts (Vehicles 0.125.0) | `Mods/FrontlineWorkshop`, `Mods/FrontlineWorkshopCE`, `Mods/BMP1` |
| RimArrow: Search and Rescue (`rimarrow.srt`) | Helicopter loadouts for the Ka-27PS and the Mi-38: turboshafts, rotor drive, hydraulics, sling, hook mount, litter cabin (0.65.0) | `Mods/RimArrowSearchRescue` |
| Trains of the Rim (`princeofpluto.vehicles.trains`) | Boilers for its locomotives; steam engines never stalled by EMP (0.52.0) | `Mods/TrainsOfTheRim` |
| Dubs Bad Hygiene | Tanker contents: water and fecal sludge; the survey truck's groundwater node; the Pintle water bowser (0.55.0, dropped in its lite mode) | `Mods/DubsBadHygiene` |
| Rimefeller | Napalm and crude in barrels; the drill rig's well-kit node; crude and chemfuel through its pipeline (0.52.0) | `Mods/Rimefeller` |
| Vanilla Chemfuel Expanded (`vanillaexpanded.vchemfuele`) | Deepchem, the drill rig's deepchem head, chemfuel through its pipes | `Mods/VanillaChemfuelExpanded` |
| Vanilla Gravship Expanded (`vanillaexpanded.gravship`) | Astrofuel and oxygen tanker contents; pressure vessels | `Mods/VanillaGravshipExpanded`, `Mods/TankerVessels` |
| Combat Extended (`ceteam.combatextended`) | FSX and prometheum tanker contents; pressure vessels; the service trucks' part armour in millimetres (Vehicles 0.76.0) | `Mods/CombatExtended`, `Mods/TankerVessels` |
| Vanilla Nutrient Paste Expanded (`vanillaexpanded.vnutriente`), VRE Sanguophage (`vanillaracesexpanded.sanguophage`), Biotech (`ludeon.rimworld.biotech`) | Nutrient paste, hemogen and wastepack tanker contents | `Mods/VanillaNutrientPasteExpanded`, `Mods/VanillaRacesSanguophage`, `Mods/Biotech` |
| Vanilla Expanded Framework | The garage outpost Def | `Mods/VehicleOutposts` |
| Vanilla Expanded Framework | The bulk bunker is a factory hopper (Pipe System's mark), for VFE Factory's belts and machines (0.63.0, UH2) | `MayRequire` in `Defs/Phobos/Vehicles/BulkBunker/BulkBunker.xml` |
| The Dead Man's Switch (`aoba.deadmanswitch.core`) | The bulk bunker links to its automatic benches as a material source (0.63.0, UH2) | `Mods/DeadManSwitch` |
| D'thorga Signals and Society (`PhobosDthorga.RadioFramework`) | The remote control kit's antenna on our five service trucks (0.117.0), shown while the Radio Framework's kit fitting is on; until 0.136.2 the kit was also an upgrade node there ([autonomous vehicles by radio](archive/autonomous-vehicles.md), step 4) | `Mods/RadioFramework` |
| VehicleRaid Framework (`gabrieel1482.raidvehicleframework`) | A preset it reads at start-up: the Osprey (0.144.0, VR5), and the armed Talus, Busbar, Kelly, Ullage and C-27J (0.145.0, VR7), for outlanders and pirates in its raid, settlement, outpost and ambush lists; copyable templates beside it. The Framework keeps our other vehicles out of its Auto-fill | `Mods/VehicleRaid` |
| VehicleRaid Framework + each vehicle mod we tie into (Vanilla Vehicles Expanded and its Tier 3, HUMVEE, RimThunder Core, Roaring Tiger and Desert Sabre, GTek's L-ATV and MaxxPro, Frontline Workshop, BMP-1, Harrier, Hind, Mongoose, Close Air Support, EA-6B Prowler, UH-60 Black Hawk, Transport Helicopters, C-17 Globemaster, RimArrow; from 0.171.0 Attack Helicopters, C-130 Hercules and Progression: Waste) | One preset per mod with every land and air vehicle it adds, for outlanders and pirates in all four lists, loaded only beside that mod (0.146.0, VR10) | `Mods/VehicleRaidTied` (a folder per mod) |
| Vanilla Vehicles Expanded, VFE Power (`vanillaexpanded.vfepower`), RimThunder Core (`RimThunder.Core`) | `MayRequire` research prerequisites | `Defs/Phobos/Vehicles/Research.xml` |
| RimThunder, Vanilla Vehicles Expanded, Rimefeller, Vanilla Gravship Expanded | Their engines, transmissions, tyres, wheels, radiators, batteries, alternators, tanks, suspension, wiring, exhausts, castings, synthylene and oxygen canisters stand in for our parts, by role | Framework's `PartSupplies.xml` |

## D'thorga Medical

| Other mod (packageId) | What the tie-in does | Kind | Where |
| --- | --- | --- | --- |
| More Injuries (`Th3Fr3d.ExtendedInjuries`) | Fluids with its saline bag; the decompression kit for its collapsed lung; eschar can cause its gangrene; oxygen treats its hypoxia; triage finds its brain therapy; tracheotomy waits on its research | XML | `Mods/MoreInjuries` |
| More Injuries | Respects its fire-inhalation setting; our ischaemia stands down; the save bridge guards its first-load wipe | C#, by name | `src/PhobosMedical/BurnsAndSmoke`, `SaveBridge` |
| Vanilla Gravship Expanded | The whole piped-oxygen chain (hyperbaric chamber, electrolyser, bedside stand, trolley, field kit, research); a one-time recommendation letter when it is missing | XML + C# | `Mods/VanillaGravshipExpanded`, `RecommendationService.cs` |
| Dubs Bad Hygiene | The safety shower and electrolyser draw plumbed water; its showers and baths count as safety showers; its washing decontaminates | C# + XML | `Mods/DubsBadHygiene` |
| Combat Extended | Its incendiary burn joins our burn care; its smoke inhalation counts as bronchospasm and needs oxygen | XML | `Mods/CombatExtended` |
| Altered Carbon 2 (`hlx.UltratechAlteredCarbon`) | Triage fits its empty neural stack in the living people of the groups the player ticks; never a stack that holds a mind (0.59.0, SV139 to SV144) | XML mark read by C# | `Mods/AlteredCarbon`, `Triage/Services/TriagePlanner.Stacks.cs` |
| Altered Carbon 2 (`hlx.UltratechAlteredCarbon`) | The dead brought back by standing order: its stack taken out with the head left on, its sleeve gestator ordered to mend or grow a body, and its own operation ordered (0.66.0, SV167 to SV183). With one name gone it all stays off, with one line in the log | C#, by name | `BroughtBack/Gestators.cs` |
| Useful Marks (`Andromeda.UsefulMarks`) | Triage tags show as its marks; our overlay stands down | C# | `Mods/UsefulMarks/1.7` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | The radiation control line and its designators; potassium iodide taken before going in (0.16.0, SD21) | XML (+ Framework C#) | `Mods/Rimatomics` |
| VFE Medical (`vanillaexpanded.vfemedical`) | Its intravenous drip stand keeps a burn-shock patient on fluids (0.16.0, SD23) | XML list read by C# | `BurnsAndSmoke/Rules.xml` |
| Search and Rescue (`ch4acko3.searchandrescue`) | Its field responders use our hand-held kits, as two lanes in its Field rescue work type (0.17.0, SD22); its scheduler leaves a patient to the nearest helper (0.42.0, two patches by name) | XML (work givers in its work type) + C#, by name | `Mods/SearchAndRescue`, `Triage/Patches/NearestHelpsPatches.cs` |
| Atmosphere Overhaul (`acutus.AtmosphereOverhaul.release`), Celsius (`Garwel.Celsius`) | Our fire-heat zones stand down | XML list read by C# | `BurnsAndSmoke/Rules.xml` |
| More Injuries | Its epinephrine autoinjector is kept out of automatic dosing: its risk is in More Injuries' code, and it is kept for cardiac arrest (0.29.0) | XML | `Mods/MoreInjuries` |
| Medicines+ (`papito.medicinesplus.at`) | Its addictol is read as an addiction treatment by its condition's class (0.31.0); its clozapine and Hydra by what their Defs say | XML list read by C#, by name | `Dosing/Rules.xml` (`addictionTreatments`) |
| Ushanka's Glittertech Expansion (`ushanka.glittertechexpansion`) | Its addiction remover is read as an addiction treatment by its comp's class (0.31.0) | XML list read by C#, by name | `Dosing/Rules.xml` (`addictionTreatments`) |
| The Dead Man's Switch (`aoba.deadmanswitch.core`), with its Synthriada (`cephalopod.deadmanswitch.synthriada`) | The core's regeneration serum is read as regrowing parts by its comp's class; Neuroglue as refilling Synthriada's biogel reservoir, which its bionics draw on, both read by name (0.31.0) | XML list read by C#, by name | `Dosing/Rules.xml` (`regrowthClasses`, `reservoirs`) |
| Ushanka's Biological Warfare (`ushanka.biologicalwarfare`) | Its antiserums are read as cures, through its outcome class's list of conditions removed, so doctors give them (0.28.0) | XML list read by C#, by name | `Dosing/Rules.xml` (`removalReaders`) |

## D'thorga Farming

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| Combat Extended (`ceteam.combatextended`) | The combine's armour in Combat Extended's figures (2 mm, 4 MPa; farm machines stop no bullet) | `Mods/CombatExtended` |
| Dubs Bad Hygiene (`Dubwise.DubsBadHygiene`) | The pulp vat beats pulp with plumbed water, about 20 litres an hour of work, and lays its pipes beneath it (0.15.0; in Dubs' lite mode it needs none) | `Mods/DubsBadHygiene` |

## D'thorga Chemistry

The mod needs D'thorga Framework alone. Its code is there.

| With | What it does | Where |
| --- | --- | --- |
| Dubs Bad Hygiene | The hydrogen cell, and since 0.53.0 the heavy water plant, take their water from the plumbing in place of a shallow well of their own, as Medical's oxygen electrolyser does: about ten litres a day. In Dubs' lite mode, which has no plumbing, it keeps a well | `Mods/DubsBadHygiene`; `PlantWater.cs` in `src/PhobosFramework.Hygiene` |
| Rimefeller (`dubwise.rimefeller`) | The crude column (0.4.0, FD4): crude from Rimefeller's oil pipeline split into chemfuel back into it, rocket kerosene, asphalt and bottled gas; asphalt burns in the wood-fired generator. Rimefeller's own refinery is untouched | `Mods/Rimefeller`; the pipeline through D'thorga Framework's PlantsRimefeller tie-in |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | Its research reactor serves a neutroamine kettle with neutrons while it has its power, twice the fusor's (0.53.0, FC58). It gives no dose of ours | `Mods/Rimatomics` |
| Vanilla Gravship Expanded - Chapter 1 (`vanillaexpanded.gravship`) | The neutroamine kettle takes oxygen from its canisters and from its oxygen pipe (0.53.0, FC68) | `Mods/VanillaGravshipExpanded`; the pipe through D'thorga Framework's PlantsPipes tie-in |
| D'thorga Industry (`PhobosDthorga.Industry`) | Brown coal and briquettes as a fuel of the works boiler (0.36.0): a coal bunker, a grate and a choice, and what coal is made of. Coal on the stockyard's heap (0.37.0) | `Mods/Industry` |
| Vehicle Framework | The forging press makes generator crankshafts, drivetrain kits, reduction gearboxes and hydraulic actuators from billet (0.42.0), and what is fitted with them remembers it | `Mods/VehicleFramework`; `VehicleForgedParts.cs` in `src/PhobosFramework.Vehicles` |
| D'thorga Submarines (`PhobosDthorga.Submarines`) | The press forges the strategic submarine's hull rings (0.42.0) | `Mods/Submarines` |
| Vehicle Framework, Vanilla Expanded Framework | A truck backs up to the stockyard's loading end, and factory belts take it for a hopper (0.37.0) | Marks on the stockyard's Def, with `MayRequire` |

**With D'thorga Farming** nothing switches on: quicklime and urea are D'thorga Framework's goods, and Farming spreads them whoever made them.

## D'thorga Factory Additions

Hard dependencies: Harmony, D'thorga Framework, Vanilla Expanded Framework and VFE Factory. All XML unless marked.

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| [sbz] Fridge (`sbz.NeatStorageFridge`) | The corpse fridge is a factory hopper | `Mods/SbzFridge` |
| Medicines+ (`Papito.MedicinesPlus.AT`), with Deep Pills (`ODs.DeepPills`, `MayRequire`) | Drug-lab recipes as medicine granulator bills | `Mods/MedicinesPlus` |
| Ushanka's Biological Warfare (`Ushanka.BiologicalWarfare`) | Vaccines, antiserums and pills as granulator bills | `Mods/BiologicalWarfare` |
| Combat Extended | Psycho as a granulator bill | `Mods/CombatExtended` |
| Dubs Rimatomics | Potassium iodide bill; its machining table's bills at the fabrication bay | `Mods/Rimatomics` |
| Hemofungus (`NoSleep.Hemofungus`) | Hemogen from hemofungus | `Mods/Hemofungus` |
| Complementary Odyssey (`MrHydralisk.ComplementaryOdyssey`) | Vacsop bills | `Mods/ComplementaryOdyssey` |
| Glitterworld Medicine Production (`MrHydralisk.GlitterworldMedicineProduction`) | Glitterworld medicine bill | `Mods/GlitterworldMedicine` |
| Farmable Neutroamine (`kongkim.FarmableNeutroamine`) | Neutroamine synthesizer bill | `Mods/FarmableNeutroamine` |
| Passive Exoskeletons (`AgentOrange.PassiveExoskeletons`) | Polyamide on the biofuel refinery | `Mods/PassiveExoskeletons` |
| Simple Washing Machine (`local.washingmachine`) | Detergents on the refinery | `Mods/WashingMachine` |
| Vanilla Cooking Expanded (`VanillaExpanded.VCookE`) | Simple soup on the conveyor oven | `Mods/VanillaCookingExpanded` |
| Vanilla Chemfuel Expanded (`VanillaExpanded.VChemfuelE`) | Our bills draw piped chemfuel; VFE Factory's chemfuel steps re-applied where a Combat Extended clash skips them | `Mods/VanillaChemfuelExpanded` |
| VRE Android (`vanillaracesexpanded.android`) | Granulator bills draw piped neutroamine | `Mods/VanillaRacesExpandedAndroid` |
| Vehicle Framework (`SmashPhil.VehicleFramework`) | Every part made at D'thorga Framework's vehicle parts bench as a bill on the automated fabrication bay (0.13.0, SD30) | `MayRequire` in `BenchBills_FabricationBay.xml` (no folder) |
| Dubs Bad Hygiene | **C# + XML**: factory machines draw plumbed water; food bills wait for water and carry food-poisoning rules | `Mods/DubsBadHygiene`, its `1.7` assembly |
| The Dead Man's Switch (`aoba.deadmanswitch.core`) | Factory hoppers link to its automatic benches as material sources; its feed hopper is a factory hopper whose filter belts obey (0.14.0, UH6) | `Mods/DeadManSwitch` |

## D'thorga Signals and Society

Hard dependencies: D'thorga Framework and Vanilla Expanded Framework.

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| Vehicle Framework (`SmashPhil.VehicleFramework`) | Radios fitted to vehicles (0.10.0): a vehicle whose def names a radio fitting is built with that radio, and joins the radio net once its upgrade is done; its own assembly, `src/PhobosRadio.Vehicles` ([autonomous vehicles by radio](archive/autonomous-vehicles.md), step 2). Since 0.15.0 (step 6) also the remote control kit fitting for any vehicle with a D'thorga loadout, in `Common`. Since 0.170.0 the satellite dome, in `RoadSky` | `Mods/VehicleFramework/Common`, `Mods/VehicleFramework/1.7`, `Mods/VehicleFramework/RoadSky` |
| D'thorga Chemistry (`PhobosDthorga.Chemistry`) | An aerial, its hardline riser and a link beam on its stacks (0.634.0; [an aerial on a stack](machines-and-chemistry/tall-things.md#the-aerial-as-built-hm-s124-1-jan-2027)). XML only; the comps are the radio's own | `Mods/PhobosChemistry` |
| Combat Extended (`CETeam.CombatExtended`) | The remote gun turret (0.19.0) as Combat Extended's own turret, keeping the radio's firing rule, with its .50 BMG from a 200-round magazine in place of the steel belt; its own assembly, `src/PhobosRadio.CombatExtended` ([autonomous vehicles by radio](archive/autonomous-vehicles.md), the base turret). Its mortars offered to an aircraft of ours that marks a target (0.601.0, [PV5](other-mods/potemkinvillager-updates-2026-12-29.md)): Combat Extended's own marker, over our radio link | `Mods/CombatExtended/Common`, `Mods/CombatExtended/1.7` |
| The Dead Man's Switch II (`Aoba.DeadManSwitch.Core`) | Jam the call (0.46.0): while radio jamming drowns it, a reinforcement uplink or fire support uplink cannot call for help when its base's alarm trips; a postfix on Fortified Features Framework's `CompAlertEffector.CanFire`; its own assembly, `src/PhobosRadio.DeadMansSwitch` ([electronic warfare](signals-and-defence/electronic-warfare.md), EW18) | `Mods/DeadMansSwitch/Common`, `Mods/DeadMansSwitch/1.7` |
| InterRim Ballistic Missile (`kazepsi.irbm`) | Radar (0.74.0): our radars see its missiles in flight and warn of one inbound, and IRBM counts a missile our radars see as detected (a postfix on its `RadarUtility.IsMissileDetected` that only adds a detection). Our interceptor silos meet its warheads (0.515.0, TB25: [the tubes record](archive/strategic-submarine-tubes.md)), stopping an engaged one before it arrives; its own assembly, `src/PhobosRadio.Irbm` ([radar and air defence](signals-and-defence/radar-and-air-defence.md)) | `Mods/IRBM/1.7` |
| Fortified Features Framework (`AOBA.Framework`) | Radar (0.74.0): its missiles and drop-pod tracks on our scope and world map, its radars listed on our console; reading only, joining its network is radar slice 4; its own assembly, `src/PhobosRadio.Fortified` | `Mods/Fortified/1.7` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | The stations' radioisotope cell (0.186.0) is made with 7 of its plutonium in place of 40 uranium ([radioisotope power](archive/rtg.md)). XML only | `Mods/Rimatomics` |
| Odyssey (`Ludeon.RimWorld.Odyssey`) | Space surveillance (0.96.0): a research project and an upgrade for the long-range radar that looks into the orbit Odyssey adds; with either orbital setting on, it finds and shows what is in orbit above it ([radar and air defence](signals-and-defence/radar-and-air-defence.md), RD33). XML only; the code is in the radio's own assembly and does nothing without the orbit. Since 0.193.0 also, by name and with no file of its own: a huge telescope's signal may lead to any quest tagged for the orbital scanner, and a landmark that is a basin or hollow saves the valley telescope's first stage ([huge radio telescopes](archive/radio-huge-telescopes.md)) | `Mods/Odyssey` |
| **The huge telescopes' ties (0.195.0)** | [The ties](archive/radio-huge-telescopes.md#the-ties-as-built-radio-framework-01950-4-dec-2026) says what each does. All found by name (`OptionalTie` in `src/PhobosRadio/Services/TelescopeTies`), with no assembly of their own | |
| InterRim Ballistic Missile (`kazepsi.irbm`) | Its hidden relays are placed by a telescope, as rings on the world map | `SkySenderDef` in `Telescopes/Defs/TelescopeSky.xml` (no folder) |
| Vanilla Gravship Expanded - Chapter 2 (`vanillaexpanded.gravship2`) | A telescope's radar adds to the visibility of the colony's gravship, by `WorldComponent_GravshipCombat.AddVisibility`. Has a setting. Since 0.606.0 our anti-satellite launcher strikes the threats that come after a gravship, and takes the order while they are on their way ([things in orbit](archive/things-in-orbit.md), TO15 and TO16): `MapParent_WarPlatform` and the countdown of the same component, read by name in `GravshipThreatOrbit.cs` | C# only |
| Vanilla Gravship Expanded - Chapter 1 (`vanillaexpanded.gravship`) | The pulsar clock gives its black box gravdata. A postfix on `CompAbilityAnalyzeTheStars.Valid`, so navigators may use our telescopes | C# only |
| Research Commission (`mrk.researchcommission`) | A faction with an open commission asks for telescope time more often, and brings points for it | C# only |
| Vanilla Ideology Expanded - Memes and Structures (`vanillaexpanded.vmemese`) | Near a telescope, cloud and rain no longer stop its rite to read the stars: two postfixes on `RitualObligationTargetWorker_DivineStars` | C# only |
| Real Ruins (`woolstrand.realruins`) | Now and then a tape leads to one of its ruins, by its own search and quest | C# only |
| Vanilla Outposts Expanded (`vanillaexpanded.outposts`) | A science outpost near the valley works its tapes out | `astronomers` on `PhobosRadio_ValleyTelescope`, by defName (no folder) |
| **The over-the-horizon radar's ties (0.200.0)** | [As built](archive/radio-over-the-horizon.md#slices-1-and-2-as-built) | |
| Vanilla Outposts Expanded: Power Grid (`MrHydralisk.VOEPowerGrid`) | An outpost of its that feeds no home gives power to a far radar site its towers reach, less its own loss. Found by name; nothing of it is changed | C# only: `PowerGridOutposts` in `src/PhobosRadio/Services/OverHorizon/SitePowers.cs` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | Its radioisotope generator is taken at a far radar site as ours are | `otherGenerators` on the two sites, by defName (no folder) |
| Vanilla Skills Expanded (`vanillaexpanded.skills`) | An expertise in radio astronomy. XML only | `Mods/VanillaSkillsExpanded` |
| Vanilla Trading Expanded (`VanillaExpanded.VanillaTradingExpanded`) | A meteorite seen by radar is news, and moves the price of what is in it when it lands, by `TradingManager.AffectPrice` | C# only |
| Vanilla Achievements Expanded (`vanillaexpanded.achievements`) | Eight achievements, on incidents that do nothing. XML only | `Mods/VanillaAchievementsExpanded` |
| Vanilla Books Expanded (`VanillaExpanded.VBooksE`) | A great find on a newspaper's front page. A patch on `VBE_Newspaper` and its text | `Mods/VanillaBooksExpanded` |
| D'thorga Farming (`PhobosDthorga.Farming`) | The colony gazette (0.405.0, GZ15): old copies of the colony's paper pulped back into wood pulp at its pulp vat, twenty-five copies for four units ([the colony gazette](mail-and-data/colony-gazette.md)). XML only, kept in the Radio, which owns the copy | `Mods/PhobosFarming` |
| Hard Burn (`cjessop.hardburnoverhaul`) | Aboard a gravship in its fights, a surveillance radar of ours is a sensor and a jammer countermeasures (0.599.0, HB10 in [the review](archive/hard-burn-review-2026-12-29.md#hb-s2-as-built)): its ship-system comp, which its modding guide offers to other mods, on seven of our Defs. Its shipyard and ship arms dealer sell a jammer rarely, the arms dealer missiles, and its research outpost a satellite rarely (0.602.0, `hb-s4`). XML only | `Mods/HardBurn` |
| Hard Burn (`cjessop.hardburnoverhaul`) | Its places, ships, lifeboats, contract sites and captains' rocks agree with our radar's finds, and a place's pane says who holds it (0.603.0, slice `hb-s5` in [things in orbit](archive/things-in-orbit.md#piece-1-as-built)). Our ground radar finds the places it hides, by its own quiet call (0.604.0). Our anti-satellite missile may strike its places, and its region hears of it by the call its guide promises (0.605.0). Read by name | C#: `Space/HardBurnOrbit.cs`; `Mods/HardBurn` for the pane's part |
| Hard Burn (`cjessop.hardburnoverhaul`) | While it is active a home in orbit stays over its tile, and the setting is greyed out (0.598.0, HB3); our raid warnings let it take a raid on a ship first (0.594.1, HB1) | C# only: `HeldSettings` and `Services/RadioNews.cs` in `src/PhobosRadio` |
| Silence the Witnesses (`metinuas.silencethewitnesses`) | A client state that keeps quiet is no witness to what the colony did to others, and holds less against it for its own (0.554.0, CS15 in [client states](world/client-states-wars-diplomacy.md)). Patches on seven of its methods, found by name | C# only: `ClientWitnesses` in `src/PhobosRadio/Services/ClientStates` |
| RimTalk (`cj.rimtalk`) | The newest great find is among what colonists may talk about, by its public `RimTalkPromptAPI` | C# only |

## D'thorga Water Tap

Hard dependencies: D'thorga Framework and Dubs Bad Hygiene.

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| VFE Factory (`VanillaExpanded.VFEFactory`) | The bottle tap is a factory hopper (XML) | `Mods/VFEFactory` |

## D'thorga Weather

The mod needs D'thorga Framework alone. Its code is there.

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| Vehicle Framework (`SmashPhil.VehicleFramework`) | The weather mast, a fitting for land vehicles and boats that counts as the barometer wherever its vehicle stands (FDP8, Weather 0.2.0) | `Mods/VehicleFramework` |

## D'thorga Submarines

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| Dubs Bad Hygiene (`Dubwise.DubsBadHygiene`) | Our sauna counts as one of its saunas: its research, its hydrotherapy recreation, and its rest and healing (0.25.0). Without it, the sauna is recreation alone | `Mods/DubsBadHygiene`; `SaunaTherapy.cs` in `src/PhobosFramework.Hygiene` |

## D'thorga Industry

| Other mod (packageId) | What the tie-in does | Where |
| --- | --- | --- |
| D'thorga Chemistry (`PhobosDthorga.Chemistry`) | Plans drawn from a process plant's own book after a working year (0.30.0): a comp on every plant D'thorga Framework's plants part runs, and the sums from its book. Without it there is nothing to draw plans from | `Mods/Plants`, its `1.7` assembly `src/PhobosIndustry.Plants` |

## D'thorga Patches

C# lives in `src/PhobosPatches.*`. Rows marked **fault** are in [patches for other authors' faults](temporary-patches.md).

| Other mod (packageId) | What the tie-in does | Kind | Where |
| --- | --- | --- | --- |
| Harrier VTOL | Build cost (RimThunder's turbine where present), part list, Combat Extended bomb weights and cases, bombs and rockets at The Dead Man's Switch's ammunition printer and lathe; hover gate, sortie and flight-control rules, crew keeps a map open; its dodge chance follows its controls and warning receiver, with a chaff and flares button (0.21.0, A12, A16) | XML + C# | `Mods/HarrierVtol` |
| Harrier, Hind, Mongoose | Rearm one ammunition kind at a time (**fault**) | C# | `Mods/AircraftRearm/1.7` |
| Harrier, Close Air Support, EA-6B Prowler (their shared fixed-wing framework) | A sortie may strike a home map, the gravship's included (**fault**, 0.41.0); a strike needs its fuel there and back again on 1.7 (**fault**, 0.42.0) | C# | `Mods/AircraftRearm/1.7` |
| Harrier, Hind, Mongoose, Close Air Support, EA-6B Prowler, with Combat Extended | Bombs and missiles built from parts at their real weight; the missile seeker head; 57 mm rockets at The Dead Man's Switch's ammunition printer (0.68.0) | XML (`Mods/AircraftMunitions`) | `Mods/HindHelicopter` (the Shturm), `Mods/HellfireMissile` (beside the Mongoose or Attack Helicopters) |
| Hind, Mongoose | Shell cost and parts bill (0.66.0); with Combat Extended, guns that reach the ground from the air (0.70.0; the Transport Helicopters' door guns too) | XML | `Mods/HindHelicopter`, `Mods/MongooseHelicopter` |
| Attack Helicopters: AH-64 Apache, Ka-52 Alligator and AH-1W SuperCobra (`potemkinvillager.attackhelicopters`) | Shell cost and parts bill for all three; the Vikhr missile at its real weight (0.66.0); the SuperCobra's heavy rockets at The Dead Man's Switch's ammunition printer (0.68.0); with Combat Extended, guns that reach the ground from the air (0.70.0) | XML | `Mods/AttackHelicopters` |
| Supplemental Framework for VTOL Vehicle (`potemkinvillager.vtolsupplemental`) | Its rearming and loading jobs also under Rearm and refuel, each asking its own Def for the work (0.66.0) | XML + C# | `Mods/VtolSupplemental`, `Mods/HelicopterFlares` (its flares, or Transport Helicopters') |
| Close Air Support (`potemkinvillager.CloseAirSupport`) | Shell cost, parts and parts bill for the A-10 and Su-25; realistic handling, a setting (off); their own dodge following flight controls and the warning receiver (0.67.3) | XML + C# (its settings, one patch) | `Mods/CloseAirSupport` |
| UH-60 Black Hawk, C-17 Globemaster III, C-130 Hercules and C-295 (Patches 0.63.0) | Shell cost and parts bill | XML | `Mods/UH60Blackhawk`, `Mods/C17Globemaster`, `Mods/C130Hercules` |
| Transport Helicopters: Chinook & Caracal (`potemkinvillager.transporthelicopters`) | Shell cost and parts bill for both; its flare loading also under Rearm and refuel (0.53.0) | XML | `Mods/TransportHelicopters`, `Mods/HelicopterFlares` |
| EA-6B Prowler | Parts list, parts bill and shell cost; rearm one kind at a time; its dodge follows its controls and warning receiver, with a chaff and flares button; the ICAP upgrades widen its jamming field; realistic handling, off (0.33.0) | XML + C# | `Mods/EA6BProwler` |
| RimThunder (`RimThunder.Core`) | Heavy castings in batches at DMS Expedition's lathe | XML | `Mods/RimThunder` |
| Vehicle Framework | Fires a vehicle can never lose (**fault**, temporary); the game's progress bar on its work (**fault**) | C# | `Mods/VehicleFramework` |
| Spaceship Turret Hull + Combat Extended (`MK.SpaceshipTurretHull`) | Combat Extended support for its turret hulls | XML | `Mods/SpaceshipTurretHull` |
| Combat Extended | Guard against empty ammunition-set entries, Synthriada's fault (**fault**, temporary); its antigrain mortar shell gives a radiation dose (0.47.0) | C# + XML | `Mods/CombatExtended` |
| InterRim Ballistic Missile (`kazepsi.irbm`) + Combat Extended | Its close-in weapon systems shoot down CE's shells (0.19.1, AD14; **fault**, temporary; a setting) | C# | `Mods/IRBM` |
| InterRim Ballistic Missile (`kazepsi.irbm`), its 1.7 fork | Its close-in weapon systems shoot at enemy parachute loads (0.66.1; temporary, [row 33](temporary-patches.md)) | C# | `Mods/IRBM` |
| InterRim Ballistic Missile (`kazepsi.irbm`) | Paced strategic sweep (**fault**); our blast model for the extinction, Surgical and Clean warheads; a radiation dose from the Mini-Nuke, antimatter and Gamma-Ray warheads and its antigrain trap (0.47.0); quiet "area revealed" letters; Rimatomics fallout and flash-blindness; Combat Extended wall fragments setting; RimPacts assault size after a strike | C# + XML | `Mods/IRBM` |
| Vanilla Factions Expanded - Deserters (`OskarPotocki.VFE.Deserters`) | Its remote antigrain charge gives a radiation dose (0.47.0) | XML | `Mods/Deserters` |
| Vanilla Gravship Expanded - Chapter 2 (`vanillaexpanded.gravship2`) | Its antigrain warpod gives a radiation dose (0.47.0) | XML | `Mods/GravshipExpanded2` |
| 长征工业合作社——电力系统 (`ChangzhengCoop.Power`) | Its nuclear boiler, blowing up with a payload aboard, gives a radiation dose and fallout (0.47.0) | XML | `Mods/ChangzhengPower` |
| Dubs Rimatomics (`Dubwise.Rimatomics`) | Its nuclear strike on a map gives a radiation dose and fallout scaled by its yield, after a base's held reserve is brought out (0.60.0, with Framework 0.504.0's by-name hook on `NuclearStrike.StartStrike`) | XML (+ Framework C#) | `Mods/Rimatomics` |
| The Dead Man's Switch - Legion (`Srxf.DeadManSwitch.Legion`) | Its nuclear strike gives our radiation by distance and shelter in place of its corrosion on everyone on the map (0.48.0; a setting) | C# + XML | `Mods/DmsLegion` |
| RimPacts (`wowgag.RimPacts`) | War quest countdown; assaults leave empty vehicles alone (**fault**); the sortie gate says why, and a setting lifts it | C# | `Mods/RimPacts/1.7` |
| Visit Settlements (`ninagoblin.visitsettlements`) | Visited map stays open during a battle (**fault**); food-drop guard (**fault**) | C# | `Mods/VisitSettlements/1.7` |
| Vanilla Factions Expanded - Classical (`OskarPotocki.VFE.Classical`) | A scorpion raid saved mid-raid loads with its orders (**fault**) | C# | `Mods/Classical/1.7` |
| Nice Research Tab (`andromeda.niceresearchtab`) | A lock and blank removal around its cached unlock list (**fault**) | C# | `Mods/NiceResearchTab/1.7` |
| Apex Mechanoids (`Mortis.ApexMechanoids`) | Its search for a mech's repair station goes through the stations, not every building (0.57.0; **fault**, temporary) | C# | `Mods/ApexMechanoids/1.7` |
| Altered Carbon 2: ReSleeved (`hlx.UltratechAlteredCarbon`) | A needlecast under way in a save is not ended while that save loads (0.69.0; **fault**, temporary, [row 36](temporary-patches.md)) | C# | `Mods/AlteredCarbon/1.7` |
| Implants Ripper (`MaoSaur.ImplantsRipper`), with Altered Carbon 2 | The necro-ripper gives a dead person's neural stack back whole; neither of its machines makes one of its own; the colony's own lost before are given back (0.75.0; **fault**, temporary, [row 37](temporary-patches.md)) | C#, one Def of theirs | `Mods/ImplantsRipper`, with `Mods/AlteredCarbon/1.7` |
| Biotech (`ludeon.rimworld.biotech`) | Mech rechargers draw real power by the mech's body size (a setting, off) | XML + C# | `Mods/Biotech` |
| Fortified Features Framework (`AOBA.Framework`) | Haulers keep its drone platforms, and mechanitors its store-carrying mechanoids, topped up with steel (0.22.0, mechanoids with Framework 0.135.0; a `PhobosTopUpDef` naming three members of its platform comp, read by D'thorga Framework) | XML, by name | `Mods/Fortified` |
| Vanilla Expanded Framework outposts + Vehicle Framework | Refuses founding an outpost from a caravan holding a vehicle (a setting) | C# | `Mods/Outposts` |
| RimMarket (`forti.rimmarket`) + Vehicle Framework | Aircraft in flight can land to help an ambushed trade convoy, as a ground caravan can (0.54.0; a bridge, not a fault) | C# + language | `Mods/RimMarket` |
| Rimefeller (`dubwise.rimefeller`) + Biotech (`ludeon.rimworld.biotech`) | Crafting mechanoids load and empty its autoclaves (0.55.0; its two work givers offered again under Crafting through D'thorga Framework's `PhobosMechWork`; an addition, not a fault) | XML | `Mods/Rimefeller` |
| Vanilla Nutrient Paste Expanded (`vanillaexpanded.vnutriente`) + Dubs Bad Hygiene (`Dubwise.DubsBadHygiene`) | Its drippers, and the drippers and feeding tubes of its Reimagined Progression (`mrhydralisk.vnpereimaginedprogression`, optional), give water from the plumbing through D'thorga Framework's `CompProperties_PhobosBedWater` (0.56.0; an addition, not a fault) | XML | `Mods/NutrientPaste` |

## Local only, outside the repository

Not published and not in any mod: the DMS Expedition long-range cannon roof fix and launch-site odds, kept in `.local/` on the owner's
PC (tested in game 11 Nov 2026 for the roof fix).

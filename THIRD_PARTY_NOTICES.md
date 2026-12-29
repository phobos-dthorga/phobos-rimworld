# Third-party provenance

**The repository contains no third-party code, art or sound** (first recorded 18 October 2026, checked again 22 December
2026, when no picture, sound or assembly of ours was identical to one in the tied mods installed). It holds only
original Phobos mods, documentation, scripts and tests. This file records what each mod takes from
elsewhere: which other mods' assemblies it compiles against, which mods' Defs it patches by name, and on what terms. Nothing
listed here is copied into this repository or a build, except that some of our XML follows another mod's settings and figures so as
to work with it; the closest cases are named in that mod's section.

## RimWorld

[RimWorld](https://rimworldgame.com/) and its expansions are made by **Ludeon Studios**. Nothing from the
game is redistributed here. Our records cite facts read from the installed game's Defs and code, such as the comms
console's power draw in the [radio reference checks](docs/development/radio/radio-reference-checks.md); citing a
value confers no ownership of the game's files. Mods follow [Ludeon's EULA](https://rimworldgame.com/eula/):
free, clearly community-created, and not official or endorsed by Ludeon. Builds compile against the reference assemblies
`Krafs.Rimworld.Ref` publishes on NuGet, not against the game's own files.

## VOACAP and NTIA's LF/MF model (HF tables in D'thorga Radio Framework)

D'thorga Radio Framework ships two tables made offline from US Government propagation software (Radio 0.62.0;
`docs/development/archive/radio-hf.md`): `Common/Data/HF/hf-propagation.bin`, a packed summary of VOACAP's HF predictions (run through the
Linux port voacapl), and `Common/Data/HF/ground-wave.bin`, a packed summary of the ground-wave loss from NTIA/ITS's LF/MF model
(LFMF), the software of Recommendation ITU-R P.368-10. Neither program is shipped or run by the mod.

- VOACAP: "developed by an agency of the U.S. Government. NTIA/ITS has no objection to the use of this software for any purpose since
  it is not subject to copyright protection in the U.S." ([NTIA/ITS](https://its.ntia.gov/software/high-frequency/voacap-propagation-model/));
  voacapl's own changes are CC0 ([its licence](https://github.com/jawatson/voacapl/blob/master/LICENSE)).
- LFMF: developed by employees of the National Telecommunications and Information Administration (NTIA); works of NTIA employees "are not
  subject to copyright protection within the United States", and elsewhere NTIA grants "the non-exclusive irrevocable and unconditional
  right to print, publish, prepare derivative works and distribute" ([its LICENSE.md](https://github.com/NTIA/LFMF/blob/main/LICENSE.md)).
  With thanks to NTIA's Institute for Telecommunication Sciences, as its licence asks. Our tables are derived from its output; NTIA does
  not endorse this mod.

## Harmony

Six of our assemblies patch the game or another mod through **Harmony** by **Andreas Pardeike (brrainz)**:
[GitHub](https://github.com/pardeike/Harmony) (MIT licence), Workshop item 2009463077. They are Factory Additions (and its Dubs
Bad Hygiene tie-in), Medical Save Bridge, Vehicle Patches' Harrier tie-in, Missile Patches' InterRim Ballistic Missile tie-in and Burns and Smoke. They reference it at build time
only (`Lib.Harmony` 2.4.3 for RimWorld 1.6, 3.0.0-rc.4 for 1.7, `ExcludeAssets="runtime"`), so `0Harmony.dll` never ships;
players get it from the Harmony mod, which Burns and Smoke, Factory Additions, Medical Save Bridge and Missile Patches declare as a dependency.

## Vanilla Expanded Framework

[Vanilla Expanded Framework](https://github.com/Vanilla-Expanded/VanillaExpandedFramework) by **Oskar Potocki and the Vanilla
Expanded team** (Workshop item 2023507013, `packageId` `OskarPotocki.VanillaFactionsExpanded.Core`) is a declared dependency of
D'thorga Radio Framework, Factory Additions and Medical Equipment. The radio framework's feedline and Factory Additions' piped
water run on its **PipeSystem** module: those assemblies compile against the installed `PipeSystem.dll` without bundling it.
Medical Equipment uses VEF's refuelable pipe linking through its Defs only.

VEF's licence (its `LICENSE` file, read 19 October 2026) is **Creative Commons BY-NC-ND 4.0** with riders.
The relevant rider: "Modders that create mods that depend on this framework (through marking this mod as
a dependency) are expressly permitted to create commissioned mods with commercial advantages or monetary
compensation, as well as accept donations on their mods, provided all other terms of the Licence are met."
The NoDerivatives term means we **never copy or adapt** VEF's code, DLLs, art or XML, and never
redistribute them; we only reference the installed assembly and subclass or call its public types at
runtime. Nothing from VEF is in this repository. Our own code remains MIT.

## Vanilla Furniture Expanded - Factory

D'thorga Factory Additions (`mods/PhobosFactoryAdditions/`) exists to extend
[Vanilla Furniture Expanded - Factory](https://steamcommunity.com/sharedfiles/filedetails/?id=3686924415) by
**Oskar Potocki and the Vanilla Expanded team** (`packageId` `VanillaExpanded.VFEFactory`), a declared
dependency. Its [GitHub repository](https://github.com/Vanilla-Expanded/VanillaFurnitureExpanded-Factory) and
its Workshop folder carry no licence, but its Workshop page names **Creative Commons BY-NC-ND 4.0** (read 22 December 2026). We patch
its Defs by name in XML, read its decompiled assembly for research (kept in the ignored `.local/`), and since
0.6.0 compile against its installed `VanillaFurnitureExpandedFactory.dll` without bundling it, to patch and call
its conveyor belt at runtime. At runtime the storage switch also shows VFE Factory's own belt icon, read from its
installed Def; the image is never copied. D'thorga Water Tap's optional tie-in (`Mods/VFEFactory`) marks its bottle tap as a
factory hopper in XML. No code, art or sound of VFE Factory's is in this
repository. **Our factory bills follow the settings of its own**: a bill for one of its machines has to name the same input slots,
sounds, effects and research, and some keep its times and amounts (the synthread medicine bill differs from its medicine bill
mainly in the fabric). Each file says which bill it follows. We regard such settings as generic (22 December
2026).

## Dubs Bad Hygiene

[Dubs Bad Hygiene](https://steamcommunity.com/sharedfiles/filedetails/?id=836308268) by **Dubwise** (no licence stated in
its Workshop folder). D'thorga Factory Additions' optional tie-in assembly references the installed `BadHygiene.dll` to draw
water from its plumbing, and loads only while that mod is active. D'thorga Water Tap requires it, references the same installed
`BadHygiene.dll` to fill bottles from its plumbing, and adds a comp to its water bottle in XML. D'thorga Medical's optional tie-in
assembly (the electrolyser's water and, from 0.7.0, the safety shower's) reads the same plumbing through D'thorga Framework's reader.
Nothing from Dubs Bad Hygiene is in this repository.

## More Injuries (Continued) and More Injuries: Organ Failure

[More Injuries (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3348840185) by **Th3Fr3d** (Frederik Hoeft;
[source on GitHub](https://github.com/frederik-hoeft/rimworld-more-injuries), `packageId` `Th3Fr3d.ExtendedInjuries`) is
**GPL-3.0**. Our mods reach it by name only:

- **Medical Save Bridge** finds one of its types by name at runtime.
- **Burns and Smoke** patches its Defs in XML (adding its public secondary-condition handlers to our own conditions), gates the
  tracheotomy behind its Emergency Medicine research, and reads its fire inhalation setting by name at runtime (D'thorga Medical
  0.7.0; before that, an XML patch removed that worker from its registration list). From 0.7.0 its handlers also start its
  gangrene on a limb an eschar has starved, and a fluids bill of ours uses its saline bag by defName, loaded only while it is active.
- **Medical Equipment** marks its two hypoxia conditions as helped by oxygen, and healed faster on it, and its collapsed lung as
  relieved by our needle decompression kit (only defined while it is active), in XML.
- **Triage** finds its operations by the condition each recipe removes, as it finds any mod's, and never names it in code. Its
  mechanite therapy for brain damage names nothing it removes, so an XML patch lists the five conditions it treats.

Its decompiled assembly and published source were read for research in the ignored `.local/` and summarised in our own words.
**Nothing from More Injuries is in this repository, and none of its code is adapted.**
[More Injuries: Organ Failure](https://steamcommunity.com/sharedfiles/filedetails/?id=3733035523) by wenders was read the same
way as the worked example of a third mod driving those handlers; nothing from it is here.

## Useful Marks

[Useful Marks](https://steamcommunity.com/sharedfiles/filedetails/?id=3506573327) by **Andromeda** (`Andromeda.UsefulMarks`):
D'thorga Medical's tie-in assembly (`mods/PhobosMedical/Mods/UsefulMarks`, loaded only while it is active) references its
installed `UsefulColonistBar.dll` at build time (`Private=false`) and adds triage tags as marks through its public
`PawnLabelCustomColors_WorldComponent.RegisterProvider`. Nothing from it is copied into this repository or a build.

## Combat Extended

[Combat Extended](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044) by the **Combat Extended team**
(`packageId` `CETeam.CombatExtended`; its README names the Creative Commons BY-NC-SA 4.0 licence, read 4 November 2026).
No assembly of CE's is referenced, and none of its code, art or sound is copied or adapted. Its decompiled assembly was read for research in
the ignored `.local/`.

- **D'thorga Framework** reads the public setting `Controller.settings.SmokeEffects`, the condition `SmokeInhalation` and the
  stat `SmokeSensitivity` by name at runtime.
- **D'thorga Medical's acute smoke inhalation** had stages and figures close to CE's own condition until 0.56.1, which replaced them
  with ours.
- **Burns and Smoke** patches one of its Defs (`BurnSecondary`) and adds a tooltip comp to its smoke inhalation, in XML.
- **Medical Equipment** marks its smoke inhalation as helped by oxygen and by the nebuliser, and its burns as burns for the burn unit bed, in XML.
- **Factory Additions** adds a medicine granulator bill for CE's psycho in XML.
- **Vehicle Patches** sets Combat Extended values on the Harrier's bombs and on Spaceship Turret Hull's turrets, in XML; the
  turrets' accuracy and gun figures are read from CE's nearest turret and gun, as the file says.
- **D'thorga Patches' missile part** reads Combat Extended's public `Controller.settings` and changes its wall-fragment fields
  (`fragmentsFromWalls`, `fragmentsFromWallsIntensity`) by name, in memory only, for the moments a strategic blast runs.
- **D'thorga Framework** (0.154.0) adds one callback to Combat Extended's public list of hit boxes
  (`CombatExtended.Compatibility.Patches.CollisionBodyFactorCallbacks`, through its `RegisterCollisionBodyFactorCallback`), by name,
  answering only for a vehicle of ours that states its width; **D'thorga Vehicles** replaces its service trucks' part armour in a
  folder that loads only with Combat Extended, in XML.

D'thorga Patches' strike model reaches [Dubs Rimatomics](https://steamcommunity.com/sharedfiles/filedetails/?id=1127530465) by
**Dubwise** by name only, while it is active: its `NuclearFallout` condition, `Fallout` world object, `FlashBlindness` hediff and
`DubUtils.applyRads`. Its damage falloff curve is described in our own code and records, not copied. Nothing from it is in this
repository or a build.

## Vehicle mods patched by D'thorga Vehicle Patches

D'thorga Patches (`mods/PhobosPatches/`; D'thorga Vehicle Patches until 7 November 2026) changes values by name in XML and copies nothing:

- [Harrier VTOL Attack Aircraft](https://steamcommunity.com/sharedfiles/filedetails/?id=3826359341) by potemkinvillager, with parts
  from [Vanilla Vehicles Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=3014906877) by Oskar Potocki and the
  Vanilla Expanded team and [RimThunder - Core](https://steamcommunity.com/sharedfiles/filedetails/?id=3070495204) by the
  RimThunder team;
- [Spaceship Turret Hull](https://steamcommunity.com/sharedfiles/filedetails/?id=3536128547) by MK (`mk.spaceshipturrethull`),
  only while Combat Extended is active;
- the Dead Man's Switch ammunition fabricator and rotary forger, found by Def name when present.

Its Harrier tie-in assembly references the installed `Vehicles.dll`, `SmashTools.dll` and `UpdateLogTool.dll` of
[Vehicle Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3014915404) by Smash Phil (MIT licence), never
copied, and finds [RimPacts - Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122) by wowgag
by name at runtime. Nothing from any of them is in this repository.
From 0.11.0 it also reads RimPacts' `WorldComponent_RimPacts.Instance.SpectateLandBlockReason` by name at runtime, to say why a
sortie onto a battle is refused, and creates Vehicle Framework components for a saved vehicle through Vehicle Framework's own
public types (`VehicleComponent`, `VehicleStatHandler`), referenced from the installed mod and never copied.
From 0.14.0 it patches four of the Harrier's own methods, reached by name with no reference to the Harrier's assembly
(`Harrier.CanHover`, and `VerticalLanding.Order`, `Gizmos` and `Cancel`), to apply D'thorga Framework's hover limit, and references
the framework's vehicle systems assembly for it.

## Vehicle Framework, extended by D'thorga Framework's vehicle systems

D'thorga Framework's vehicle systems part (`mods/PhobosFramework/Mods/VehicleFramework`, from 0.9.0) loads only while
[Vehicle Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3014915404) by Smash Phil (MIT licence) is active. Its
assembly references the installed `Vehicles.dll` and `SmashTools.dll`, never copied, subclasses Vehicle Framework's public
`VehicleComp`, `VehicleCompProperties`, `VehicleStatPart`, `Reactor`, `VehicleWorkGiver` and `JobDriver_WorkVehicle`, and patches
`VehicleDef.ResolveReferences`, `VehicleStatHandler.ExposeData` and (from 0.11.0, the drivetrain's speed cap)
`VehiclePathFollower.CostToPayThisTick`, and (from 0.12.0, the lift-off check) `CompVehicleLauncher.CanLaunchWithCargoCapacity`.
Its XML names Vehicle Framework's stat and event Defs by name.
From 0.11.0 its flight profiles read, by member name at runtime and with no reference to either assembly, the `FlightState`
field and attack-run and landing members of the fixed-wing framework fork bundled with
[Harrier VTOL Attack Aircraft](https://steamcommunity.com/sharedfiles/filedetails/?id=3826359341) by potemkinvillager, and of
[VTOL Vehicle](https://steamcommunity.com/sharedfiles/filedetails/?id=3730919989) by rabiosus (`rabiosus.vtolvehicle`). Their
decompiles were read for research only and stay out of the repository. Its water part (`Mods/VehiclesHygiene`, loaded only with
[Dubs Bad Hygiene](https://steamcommunity.com/sharedfiles/filedetails/?id=836308268) by Dubwise as well) reads plumbing through
the framework's own plumbing reader and references the installed `BadHygiene.dll`, never copied.
D'thorga Vehicles (`mods/PhobosVehicles`) names vehicles of Vanilla Vehicles Expanded - Tier 3, HUMVEE, RimThunder - Roaring
Tiger, RimThunder - Desert Sabre - Continued, Trains of the Rim, Harrier VTOL Attack Aircraft,
[Hind Helicopter Gunship](https://steamcommunity.com/sharedfiles/filedetails/?id=3822052079) and
[Mongoose Attack Helicopter](https://steamcommunity.com/sharedfiles/filedetails/?id=3819896964) (both by potemkinvillager),
Vanilla Vehicles Expanded, [GTek's Vehicles - Oshkosh L-ATV](https://steamcommunity.com/sharedfiles/filedetails/?id=3319106730) and
[GTek's Vehicles - Navistar MaxxPro MRAP](https://steamcommunity.com/sharedfiles/filedetails/?id=3290888503) (both by GTek,
`killerbot.*`), [Frontline Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3817025489) (`serinairo.frontlineworkshop`)
and [BMP-1 IFV (Vehicle Framework)](https://steamcommunity.com/sharedfiles/filedetails/?id=3800287230) (`turbo.rimworld.bmp1ifv`) by Def
and part name only, in folders loaded only while each is active. Nothing from any of them is in this repository or a build.

## InterRim Ballistic Missile, patched by D'thorga Missile Patches

D'thorga Patches' missile part (`mods/PhobosPatches/Mods/IRBM`; D'thorga Missile Patches until 7 November 2026) loads only while
[InterRim Ballistic Missile](https://steamcommunity.com/sharedfiles/filedetails/?id=3682304832) by Psionic Zephyr (`kazepsi.irbm`), or its
[1.7 fork](https://steamcommunity.com/sharedfiles/filedetails/?id=3854506822) by 49C-10 under the same package ID, is active. We build
against the fork since 22 December 2026. Its assembly references the installed `IRBM.dll` at build time (`Private=false`), never copied, and replaces one of its
methods with a Harmony prefix that queues the same work over several frames; the per-thing rules are written again in our own
code so the outcome matches, and none of the mod's code, art or data is in this repository or a build. The original's
Workshop page and folder state no licence (read 22 December 2026); it shipped its symbol
file (`IRBM.pdb`) beside the assembly, which is what the owner's log traces came from.

## Mods patched by name in XML

Each of these is touched only by XML in an optional folder that loads while that mod is active (`LoadFolders.xml`
`IfModActive`, or `MayRequire` on one file), naming its Defs. Nothing from them is copied.

| Mod | Author | `packageId` | Our mod and folder | What we add |
| --- | --- | --- | --- | --- |
| [Vanilla Gravship Expanded - Chapter 1](https://steamcommunity.com/sharedfiles/filedetails/?id=3609835606) | Oskar Potocki, Sarg Bjornson and the Vanilla Expanded team | `vanillaexpanded.gravship` | Medical Equipment, `Mods/VanillaGravshipExpanded` | A bedside oxygen stand burning its oxygen canisters |
| [[sbz] Fridge](https://steamcommunity.com/sharedfiles/filedetails/?id=3486264784) | seobongzu | `sbz.NeatStorageFridge` | Factory Additions, `Mods/SbzFridge` | Belts take corpses from its corpse fridge |
| [Medicines+](https://steamcommunity.com/sharedfiles/filedetails/?id=2878860499) | Papito | `Papito.MedicinesPlus.AT` | Factory Additions, `Mods/MedicinesPlus` | Its drug lab recipes as factory bills |
| [Deep Pills](https://steamcommunity.com/sharedfiles/filedetails/?id=3758899296) | ODs | `ODs.DeepPills` | Factory Additions, one file with `MayRequire` | Its infusions as factory bills |
| [Ushankas Biological Warfare](https://steamcommunity.com/sharedfiles/filedetails/?id=3221550806) | Ushanka | `Ushanka.BiologicalWarfare` | Factory Additions, `Mods/BiologicalWarfare` | Vaccines, antiserums and pills as factory bills |
| [Dubs Rimatomics](https://steamcommunity.com/sharedfiles/filedetails/?id=1127530465) | Dubwise | `Dubwise.Rimatomics` | Factory Additions, `Mods/Rimatomics` | Potassium iodide and machining table items as factory bills |
| [Hemofungus](https://steamcommunity.com/sharedfiles/filedetails/?id=3259446830) | NoSleep | `NoSleep.Hemofungus` | Factory Additions, `Mods/Hemofungus` | Hemogen from hemofungus as a factory bill |
| [Complementary Odyssey](https://steamcommunity.com/sharedfiles/filedetails/?id=3546612303) | MrHydralisk | `MrHydralisk.ComplementaryOdyssey` | Factory Additions, `Mods/ComplementaryOdyssey` | Vacsop as a factory bill |
| [Glitterworld Medicine Production](https://steamcommunity.com/sharedfiles/filedetails/?id=2885153505) | MrHydralisk | `MrHydralisk.GlitterworldMedicineProduction` | Factory Additions, `Mods/GlitterworldMedicine` | Glitterworld medicine as a factory bill |
| [Farmable Neutroamine](https://steamcommunity.com/sharedfiles/filedetails/?id=3222103279) | kongkim | `kongkim.FarmableNeutroamine` | Factory Additions, `Mods/FarmableNeutroamine` | Neutroamine from its leaves as a factory bill |
| [Passive Exoskeletons](https://steamcommunity.com/sharedfiles/filedetails/?id=3807490214) | Agent_Orange | `AgentOrange.PassiveExoskeletons` | Factory Additions, `Mods/PassiveExoskeletons` | Polyamide as a factory bill |
| [[DG] Simple Washing Machine](https://steamcommunity.com/sharedfiles/filedetails/?id=3820234705) | as listed on its Workshop page | `local.washingmachine` | Factory Additions, `Mods/WashingMachine` | Detergent as a factory bill |
| [Vanilla Cooking Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2134308519) | Oskar Potocki, Sarg Bjornson and the Vanilla Expanded team | `VanillaExpanded.VCookE` | Factory Additions, `Mods/VanillaCookingExpanded` | Its soups as conveyor oven bills |
| [Vanilla Chemfuel Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2792917473) | Oskar Potocki, Kikohi | `VanillaExpanded.VChemfuelE` | Factory Additions, `Mods/VanillaChemfuelExpanded` | Piped chemfuel for factory bills |
| [Vanilla Races Expanded - Android](https://steamcommunity.com/sharedfiles/filedetails/?id=2975771801) | the Vanilla Expanded team | `vanillaracesexpanded.android` | Factory Additions, `Mods/VanillaRacesExpandedAndroid` | Piped neutroamine for factory bills |

Mods named only in a load order (`loadAfter`), with nothing patched: Search and Rescue by CH4AcKO3, Hospitality (Continued) by
Zaljerem, Medical System Expansion 2 by JonM0, and VFE Factories: Buffs and tweaks by Kimoju.

## Mods named in the designs

The radio framework design plans optional tie-ins with other authors' mods, including
[Surveillance Shift](https://github.com/fernyrepos/Surveillance-Shift) by **ferny**, Combat Extended,
Vehicle Framework and the Vanilla Expanded mods. A tie-in calls another mod's public behaviour at runtime
only when that mod is active. It never copies the mod's code, art or data. Surveillance Shift's repository
has no licence file (checked 18 October 2026), so nothing from it may be copied. Every tie-in built so far is
recorded above; each new one records here what it uses and on what terms.

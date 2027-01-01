# Building, testing and deploying

**Status (23 Nov 2026): twenty-nine C# projects, RimWorld 1.7 only** (owner, 8 Nov 2026). Every project builds one assembly,
`net10.0` against the 1.7.4998 reference (Harmony 3 where a mod patches), into `mods/<Mod>/1.7/Assemblies/`. A tie-in assembly
builds into `mods/<Mod>/Mods/<Other>/1.7/Assemblies/` instead. Two other mods we reference still ship only a 1.6 build (VFE
Factory and InterRim Ballistic Missile, checked 17 Nov 2026); they are referenced from that folder, which the 1.7 game loads too.
Vehicle Framework shipped its 1.7 build on 14 Nov 2026, and we build against it
([dependency audit](archive/dependency-audit-2026-11-16.md)).
`Directory.Build.targets` at the root turns the target into the game version, the output folder, the game and Harmony
references and the Workshop folders of other mods' assemblies, so a project file only names its mod folder (`ModFolder`), its
tie-in folder if any (`TieInFolder`) and whether it patches (`UsesHarmony`). `python scripts/deploy.py --build --apply --all`
builds every project and installs every mod, with RimWorld closed.

**Shared tools come from a submodule.** [phobos-modkit](https://github.com/phobos-dthorga/phobos-modkit) is pinned at
`external/phobos-modkit`; after cloning, run `git submodule update --init` once. `scripts/triage-log.py` uses it. A fix to a
shared tool goes to phobos-modkit first; then the pin moves here with `git -C external/phobos-modkit checkout <tag>` and a
commit. Its Rust programs build with `python scripts/query-save.py --build-indexer` into `%LOCALAPPDATA%\phobos-modkit\target`,
outside this cloud-synced folder, and save indexes stay under the system's temp folder for the same reason: they hold data
from the owner's saves.

## The projects

**The table is generated** from each project file and its C# source by `python scripts/doc-tables.py --write` (phobos-modkit's
doc-tables, configured in `config/doc-tables.json`); the gate fails when it no longer matches the files. Change the project files,
then run it, never edit the table by hand.

<!-- generated: table dotnet-projects -->
Generated from the project files by `python scripts/doc-tables.py --write`: change those files, not this table.

| Project | Builds into (then the game version's Assemblies) | Projects it references | Other assemblies | Harmony | Test projects |
| --- | --- | --- | --- | --- | --- |
| `PhobosFactory` | `mods/PhobosFactoryAdditions/` | `PhobosFramework` | `PipeSystem`, `VanillaFurnitureExpandedFactory` | yes | `PhobosFactory.Rules.Tests` |
| `PhobosFactory.Hygiene` | `mods/PhobosFactoryAdditions/Mods/DubsBadHygiene/` | `PhobosFactory`, `PhobosFramework.Hygiene` | `PipeSystem`, `BadHygiene` | yes | none |
| `PhobosFarming` | `mods/PhobosFarming/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `SmashTools`, `CoreLib` | yes | `PhobosFarming.Rules.Tests` |
| `PhobosFramework` | `mods/PhobosFramework/` | none | none | yes | `PhobosFramework.Rules.Tests`, `PhobosFramework.Vehicles.Rules.Tests`, `PhobosIndustry.Rules.Tests`, `PhobosRadio.Physics.Tests` |
| `PhobosFramework.AlteredCarbon` | `mods/PhobosFramework/Mods/AlteredCarbon/` | `PhobosFramework` | none | yes | none |
| `PhobosFramework.Hygiene` | `mods/PhobosFramework/Mods/DubsBadHygiene/` | `PhobosFramework` | `BadHygiene` | yes | `PhobosFramework.Rules.Tests` |
| `PhobosFramework.Plants` | `mods/PhobosFramework/Mods/Plants/` | `PhobosFramework` | none | yes | `PhobosFramework.Rules.Tests` |
| `PhobosFramework.Plants.Pipes` | `mods/PhobosFramework/Mods/PlantsPipes/` | `PhobosFramework` | `PipeSystem` | no | none |
| `PhobosFramework.Plants.Rimefeller` | `mods/PhobosFramework/Mods/PlantsRimefeller/` | `PhobosFramework` | `Rimefeller` | no | none |
| `PhobosFramework.Vehicles` | `mods/PhobosFramework/Mods/VehicleFramework/` | `PhobosFramework`, `PhobosFramework.World` | `Vehicles`, `SmashTools`, `SmashTools.PathFinder`, `CoreLib` | yes | `PhobosFramework.Vehicles.Rules.Tests` |
| `PhobosFramework.Vehicles.Dmse` | `mods/PhobosFramework/Mods/VehiclesDmse/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Fortified`, `Vehicles`, `SmashTools` | yes | none |
| `PhobosFramework.Vehicles.Hygiene` | `mods/PhobosFramework/Mods/VehiclesHygiene/` | `PhobosFramework`, `PhobosFramework.Hygiene`, `PhobosFramework.Vehicles` | `Vehicles`, `BadHygiene` | yes | none |
| `PhobosFramework.Vehicles.Outposts` | `mods/PhobosFramework/Mods/VehiclesOutposts/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Outposts`, `Vehicles`, `SmashTools` | no | none |
| `PhobosFramework.Vehicles.Pipes` | `mods/PhobosFramework/Mods/VehiclesPipes/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `PipeSystem` | no | none |
| `PhobosFramework.Vehicles.Rimefeller` | `mods/PhobosFramework/Mods/VehiclesRimefeller/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `SmashTools`, `Rimefeller` | yes | none |
| `PhobosFramework.World` | `mods/PhobosFramework/Mods/World/` | `PhobosFramework` | none | yes | `PhobosFramework.Rules.Tests`, `PhobosFramework.Vehicles.Rules.Tests`, `PhobosRadio.Physics.Tests` |
| `PhobosIndustry` | `mods/PhobosIndustry/` | `PhobosFramework`, `PhobosFramework.World`, `PhobosRadio` | none | no | `PhobosIndustry.Rules.Tests` |
| `PhobosIndustry.Plants` | `mods/PhobosIndustry/Mods/Plants/` | `PhobosFramework`, `PhobosFramework.Plants`, `PhobosIndustry` | none | no | none |
| `PhobosMedical` | `mods/PhobosMedical/` | `PhobosFramework` | `PipeSystem` | yes | `PhobosMedical.Rules.Tests` |
| `PhobosMedical.Hygiene` | `mods/PhobosMedical/Mods/DubsBadHygiene/` | `PhobosMedical`, `PhobosFramework.Hygiene` | `BadHygiene` | yes | none |
| `PhobosMedical.UsefulMarks` | `mods/PhobosMedical/Mods/UsefulMarks/` | `PhobosMedical` | `UsefulColonistBar` | no | none |
| `PhobosPatches.AircraftRearm` | `mods/PhobosPatches/Mods/AircraftRearm/` | `PhobosFramework` | `Vehicles`, `SmashTools`, `CoreLib`, `UpdateLogTool` | yes | `PhobosPatches.Rules.Tests` |
| `PhobosPatches.AlteredCarbon` | `mods/PhobosPatches/Mods/AlteredCarbon/` | `PhobosFramework` | none | yes | none |
| `PhobosPatches.ApexMechanoids` | `mods/PhobosPatches/Mods/ApexMechanoids/` | `PhobosFramework` | none | yes | none |
| `PhobosPatches.Biotech` | `mods/PhobosPatches/Mods/Biotech/` | `PhobosFramework` | none | yes | none |
| `PhobosPatches.Classical` | `mods/PhobosPatches/Mods/Classical/` | `PhobosFramework` | none | yes | none |
| `PhobosPatches.CloseAirSupport` | `mods/PhobosPatches/Mods/CloseAirSupport/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `SmashTools` | yes | none |
| `PhobosPatches.CombatExtended` | `mods/PhobosPatches/Mods/CombatExtended/` | `PhobosFramework` | none | yes | `PhobosPatches.Rules.Tests` |
| `PhobosPatches.DmsLegion` | `mods/PhobosPatches/Mods/DmsLegion/` | `PhobosFramework` | none | yes | none |
| `PhobosPatches.Harrier` | `mods/PhobosPatches/Mods/HarrierVtol/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `SmashTools`, `UpdateLogTool` | yes | `PhobosPatches.Rules.Tests` |
| `PhobosPatches.Irbm` | `mods/PhobosPatches/Mods/IRBM/` | `PhobosFramework` | `IRBM` | yes | `PhobosPatches.Rules.Tests` |
| `PhobosPatches.NiceResearchTab` | `mods/PhobosPatches/Mods/NiceResearchTab/` | `PhobosFramework` | none | yes | none |
| `PhobosPatches.Outposts` | `mods/PhobosPatches/Mods/Outposts/` | `PhobosFramework` | `Outposts`, `Vehicles`, `SmashTools` | yes | none |
| `PhobosPatches.Prowler` | `mods/PhobosPatches/Mods/EA6BProwler/` | `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `SmashTools` | yes | none |
| `PhobosPatches.RimMarket` | `mods/PhobosPatches/Mods/RimMarket/` | `PhobosFramework` | `Vehicles`, `SmashTools` | yes | none |
| `PhobosPatches.RimPacts` | `mods/PhobosPatches/Mods/RimPacts/` | `PhobosFramework` | none | yes | `PhobosPatches.Rules.Tests` |
| `PhobosPatches.VehicleFramework` | `mods/PhobosPatches/Mods/VehicleFramework/` | `PhobosFramework` | `Vehicles`, `SmashTools` | yes | `PhobosPatches.Rules.Tests` |
| `PhobosPatches.VisitSettlements` | `mods/PhobosPatches/Mods/VisitSettlements/` | `PhobosFramework` | none | yes | `PhobosPatches.Rules.Tests` |
| `PhobosRadio` | `mods/PhobosRadioFramework/` | `PhobosFramework`, `PhobosFramework.World` | `PipeSystem`, `Outposts` | yes | `PhobosRadio.Physics.Tests` |
| `PhobosRadio.CombatExtended` | `mods/PhobosRadioFramework/Mods/CombatExtended/` | `PhobosRadio`, `PhobosFramework` | `CombatExtended` | yes | none |
| `PhobosRadio.DeadMansSwitch` | `mods/PhobosRadioFramework/Mods/DeadMansSwitch/` | `PhobosRadio`, `PhobosFramework` | `DMS`, `Fortified` | yes | none |
| `PhobosRadio.Fortified` | `mods/PhobosRadioFramework/Mods/Fortified/` | `PhobosRadio`, `PhobosFramework` | `Fortified` | no | none |
| `PhobosRadio.Irbm` | `mods/PhobosRadioFramework/Mods/IRBM/` | `PhobosRadio`, `PhobosFramework` | `IRBM` | yes | none |
| `PhobosRadio.Vehicles` | `mods/PhobosRadioFramework/Mods/VehicleFramework/` | `PhobosRadio`, `PhobosFramework`, `PhobosFramework.Vehicles` | `Vehicles`, `SmashTools`, `SmashTools.PathFinder` | no | `PhobosFramework.Vehicles.Rules.Tests` |
| `PhobosSubmarines` | `mods/PhobosSubmarines/` | `PhobosFramework`, `PhobosFramework.Vehicles`, `PhobosRadio` | `Vehicles`, `SmashTools`, `CoreLib` | no | `PhobosFramework.Vehicles.Rules.Tests` |
| `PhobosWaterTap` | `mods/PhobosWaterTap/` | `PhobosFramework.Hygiene` | `BadHygiene` | no | `PhobosWaterTap.Rules.Tests` |

46 projects (35 using Harmony) and 9 test projects. Read from each project file as written: MSBuild is not run, so a value set only in `Directory.Build.props` or `Directory.Build.targets` is not shown. Harmony: its own C# files have `using HarmonyLib` or a `[HarmonyPatch]`. Test projects: those that reference the project or compile its files.
<!-- end generated -->

What the table cannot read from the files, kept by hand:

- **On GitHub** (`.github/workflows/checks.yml`): only `PhobosFramework` builds there, and every test project in the last column
  runs. Every other project references another author's assembly, which cannot be shipped to GitHub (see below).
- **When a tie-in loads** is the mod's `LoadFolders.xml`: the player guide's [requirements table](../player-guide/getting-started.md#what-each-mod-needs)
  lists them. Those waiting for two mods at once: `PhobosFramework.Vehicles.Outposts` and `.Pipes` (Vehicle Framework and Vanilla
  Expanded Framework), `.Hygiene` (and Dubs Bad Hygiene), `.Rimefeller` (and Rimefeller), `.Dmse` (and The Dead Man's Switch -
  Expedition), and `PhobosPatches.Outposts` (Vanilla Expanded Framework and Vehicle Framework). `PhobosPatches.AircraftRearm`
  loads with any one of the Harrier, the Hind, the Mongoose, Close Air Support or the Prowler.
- **Temporary projects**, removed when the other author's fault is fixed: `PhobosPatches.VehicleFramework` (until the framework
  handles vehicle fires itself), `PhobosPatches.CombatExtended` (while an ammo set can hold empty entries), `PhobosPatches.Classical`
  (while Vanilla Factions Expanded - Classical's scorpion raid cannot be loaded from a save), `PhobosPatches.NiceResearchTab`
  (while research projects' unlock lists can gain a blank entry), `PhobosPatches.ApexMechanoids` (while Apex Mechanoids looks for
  its repair stations among all buildings) and `PhobosPatches.AlteredCarbon` (while Altered Carbon 2 can end a needlecast as its save loads,
  and while Implants Ripper destroys the person in a neural stack).
- **Mods reached by name at run time, with no reference**: D'thorga Medical finds More Injuries so, and uses Vanilla Gravship
  Expanded through Defs only; `PhobosFramework.AlteredCarbon`, `PhobosPatches.CombatExtended`, `.AircraftRearm`, `.AlteredCarbon`, `.ApexMechanoids`, `.RimPacts` and `.VisitSettlements` find their
  mods' members by name. `PhobosPatches.Classical` and `.NiceResearchTab` patch only the game's own methods. The
  [Harmony patch list](#harmony-patches) says which methods each project patches.

- **D'thorga Medical is one project with a folder per former mod** (`BurnsAndSmoke/`, `Dosing/`, `Triage/`, `Equipment/`, `SaveBridge/`), each keeping its namespace, because saves name classes by namespace (7 November 2026, [why](archive/mod-consolidation.md)).
- **No project's DLL is copied beside another mod's**: `Directory.Build.targets` makes every project reference `Private=false` by default, transitive ones included. Before 7 November 2026 a transitive copy of `PhobosFramework.dll` shipped in Medical Equipment's Dubs Bad Hygiene folder.
- **Other mods' assemblies are referenced from the installed mod and never copied** (`Private=false`): their licences do not
  let us redistribute them (VEF is CC BY-NC-ND 4.0; VFE Factory and Dubs Bad Hygiene publish none). That is also why the
  projects that reference them cannot build on GitHub; their game-free rules still run there.
- **The medical projects reference D'thorga Framework with `ProjectReference ... Private="false"`**, so building one builds the
  framework first and the framework's DLL ships only in its own mod.
- **Build before deploying**: `deploy.py` copies whatever is in the mod folder and says "no assembly built" when a DLL is missing.
  `--build` builds the named mods' projects, tie-ins included, and every project they reference, in one dotnet run.
- **Rule tests compile only `src/<Project>/Rules/*.cs`** (the physics project its own folder), so they need neither the game nor
  any mod and run anywhere the .NET SDK does.
- Water Tap's texture and preview are generated art the owner picked (7 Nov 2026); `assets/water-tap/draw_tap.py` draws only the tap's layout reference.

### History

- **18 Oct 2026**: the 1.6 setup was proven by a throwaway probe mod (the tables below come from it).
- **19 Oct**: the radio framework's Phase 1 built (0.1.0 Draft). **29 Oct**: Factory Additions' assembly, the first with
  Harmony. **2 Nov**: the Dubs Bad Hygiene tie-in and Vehicle Patches' Harrier tie-in, the first tie-in assemblies. **3 Nov**:
  Medical Save Bridge. **4 Nov**: Water Tap, D'thorga Framework, Burns and Smoke, and the switch to **1.7 leading** with every
  project built for both versions. **5 Nov**: Emergency Dosing and Medical Equipment. **6 Nov**: Triage. **8 Nov**: the owner
  retired 1.6 support; everything new is 1.7 only. The same night: D'thorga Framework's vehicle systems, the first single-target (1.7)
  project. **8 Nov**: every project and mod dropped 1.6 (owner): one target each, no PolySharp, no `1.6` load folders.
- Vehicle Framework targets .NET Framework 4.8 and Vehicle Patches 4.7.2, so that project sets
  `ResolveAssemblyReferenceIgnoreTargetFrameworkAttributeVersionMismatch`; the game loads both whatever they declare.

## Harmony patches

**Every method each project patches, generated** from the C# source by the same `python scripts/doc-tables.py --write`. It reads
the `[HarmonyPatch]` attributes as written, so it lists a patch even when the method it names has gone from the game or the mod:
`python scripts/check-targets.py` and `python scripts/upstream.py` check that. Patches that find their target by name
(`TargetMethod`) and manual `.Patch(` calls are counted, not listed; any attribute form the reader does not know is listed as
"not read" with its file and line.

<!-- generated: table harmony-patches -->
Generated from the projects' C# source by `python scripts/doc-tables.py --write`: change those files, not this table.

| Project | Patched methods | Found by name at run time | Manual `.Patch(` calls | Not read |
| --- | --- | --- | --- | --- |
| `PhobosFactory` | 14 | 0 | 0 | 0 |
| `PhobosFactory.Hygiene` | 4 | 0 | 0 | 0 |
| `PhobosFarming` | 8 | 0 | 0 | 0 |
| `PhobosFramework` | 55 | 4 | 1 | 0 |
| `PhobosFramework.AlteredCarbon` | 0 | 0 | 12 | 0 |
| `PhobosFramework.Hygiene` | 0 | 0 | 1 | 0 |
| `PhobosFramework.Plants` | 5 | 0 | 0 | 0 |
| `PhobosFramework.Vehicles` | 168 | 29 | 1 | 0 |
| `PhobosFramework.Vehicles.Dmse` | 3 | 0 | 0 | 0 |
| `PhobosFramework.Vehicles.Hygiene` | 2 | 0 | 0 | 0 |
| `PhobosFramework.Vehicles.Rimefeller` | 1 | 0 | 0 | 0 |
| `PhobosFramework.World` | 28 | 12 | 0 | 0 |
| `PhobosMedical` | 16 | 2 | 7 | 0 |
| `PhobosMedical.Hygiene` | 2 | 0 | 0 | 0 |
| `PhobosPatches.AircraftRearm` | 0 | 0 | 10 | 0 |
| `PhobosPatches.AlteredCarbon` | 0 | 0 | 4 | 0 |
| `PhobosPatches.ApexMechanoids` | 0 | 0 | 1 | 0 |
| `PhobosPatches.Biotech` | 2 | 0 | 0 | 0 |
| `PhobosPatches.Classical` | 1 | 0 | 0 | 0 |
| `PhobosPatches.CloseAirSupport` | 0 | 1 | 0 | 0 |
| `PhobosPatches.CombatExtended` | 1 | 4 | 1 | 0 |
| `PhobosPatches.DmsLegion` | 0 | 1 | 0 | 0 |
| `PhobosPatches.Harrier` | 13 | 5 | 5 | 0 |
| `PhobosPatches.Irbm` | 8 | 0 | 1 | 0 |
| `PhobosPatches.NiceResearchTab` | 1 | 1 | 0 | 0 |
| `PhobosPatches.Outposts` | 1 | 0 | 0 | 0 |
| `PhobosPatches.Prowler` | 0 | 2 | 0 | 0 |
| `PhobosPatches.RimMarket` | 1 | 0 | 0 | 0 |
| `PhobosPatches.RimPacts` | 0 | 0 | 1 | 0 |
| `PhobosPatches.VehicleFramework` | 7 | 0 | 0 | 0 |
| `PhobosPatches.VisitSettlements` | 0 | 0 | 3 | 0 |
| `PhobosRadio` | 42 | 9 | 0 | 0 |
| `PhobosRadio.CombatExtended` | 1 | 0 | 0 | 0 |
| `PhobosRadio.DeadMansSwitch` | 1 | 0 | 0 | 0 |
| `PhobosRadio.Irbm` | 5 | 0 | 0 | 0 |

390 patched methods named in attributes, 70 patch classes that find their target by name (`TargetMethod`), and 48 manual `.Patch(` calls, whose targets are found at run time and are not listed. Read from the source text, never from a build: a method a patch names but the game or the mod no longer has still shows here.

Every HarmonyPatch attribute was read.

<details><summary><code>PhobosFactory</code>: 14 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosFactory/`) |
| --- | --- | --- |
| `AdvancedProcessorsManager.AddIngredient` | prefix, postfix | `Patches/BillRepairPatches.cs` |
| `Building_Conveyor.PeriodicCacheCheck` | postfix | `Patches/PeriodicCacheCheckPatch.cs` |
| `Building_Conveyor.Tick` | prefix | `Patches/ConveyorTickPatch.cs` |
| `Building_Conveyor.TryPullFromDir` | prefix, postfix | `Patches/TryPullFromDirPatch.cs` |
| `CompAdvancedResourceProcessor.PostSpawnSetup` | prefix | `Patches/BillRepairPatches.cs` |
| `CompAdvancedResourceProcessor.ProcessesOptions (getter)` | postfix | `Patches/ProcessesOptionsPatch.cs` |
| `DefGenerator.GenerateImpliedDefs_PreResolve` | postfix | `Patches/DefGeneratorPatch.cs` |
| `Process.CheckInputSlots` | postfix | `Patches/BillRepairPatches.cs` |
| `Process.ExposeData` | postfix | `Patches/BatchInPartsPatches.cs` |
| `Process.InputFactoryHopperDetected` | postfix | `Patches/InputFactoryHopperDetectedPatch.cs` |
| `Process.ResetProcess` | postfix | `Patches/BatchInPartsPatches.cs`, `Patches/BillRepairPatches.cs` |
| `Process.Tick` | prefix | `Patches/BillRepairPatches.cs` |
| `Process.TrySpawnAtCell` | prefix, postfix | `Patches/TrySpawnAtCellPatch.cs` |
| `ProcessStack.ExposeData` | postfix | `Patches/BillRepairPatches.cs` |

</details>

<details><summary><code>PhobosFactory.Hygiene</code>: 4 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosFactory.Hygiene/`) |
| --- | --- | --- |
| `FoodPoisonCauseExtension.ToStringHuman` | postfix | `Patches.cs` |
| `Process.ApplyIngredientsAndQuality` | postfix | `Patches.cs` |
| `Process.ResetProcess` | postfix | `Patches.cs` |
| `Process.Tick` | prefix | `Patches.cs` |

</details>

<details><summary><code>PhobosFarming</code>: 8 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosFarming/`) |
| --- | --- | --- |
| `Pawn_RecordsTracker.Increment` | postfix | `HandSeed.cs` |
| `Plant.PlantCollected` | prefix | `Soil/SoilPatches.cs` |
| `Plant.YieldNow` | postfix | `Soil/SoilPatches.cs` |
| `WorkGiver_Grower.ExtraRequirements` | postfix | `PaddockPatches.cs` |
| `WorkGiver_GrowerHarvest.HasJobOnCell` | postfix | `PaddockPatches.cs` |
| `WorkGiver_GrowerSow.JobOnCell` | postfix | `HandSeed.cs` |
| `Zone.GetInspectTabs` | postfix | `Soil/SoilPatches.cs` |
| `Zone_Growing.GetGizmos` | postfix | `PaddockPatches.cs` |

</details>

<details><summary><code>PhobosFramework</code>: 55 patched methods, 4 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework/`) |
| --- | --- | --- |
| `BackCompatibility.GetBackCompatibleType` | postfix | `Persistence/ClassFamilies.cs` |
| `Bill_Medical.ShouldDoNow` | postfix | `Health/SurgeryBars.cs` |
| `Bill_Production.ShouldDoNow` | postfix | `Buildings/Building_PhobosWorkTable.cs` |
| `Building_Door.GetInspectString` | postfix | `Gases/BadAirPatches.cs` |
| `Building_Grave.TryAcceptThing` | postfix | `Identity/IdentityPatches.cs` |
| `CompBreakdownable.CheckForBreakdown` | prefix | `Machines/RunningDays.cs` |
| `CompExplosive.Detonate` | prefix | `Health/RadiationBurstPatches.cs` |
| `CompRefuelable.Refuel` | prefix | `Items/FuelPerUnit.cs`, `Space/SpaceLaunch.cs` |
| `Corpse.Destroy` | prefix | `Identity/IdentityPatches.cs` |
| `Corpse.DynamicDrawPhaseAt` | postfix | `Identity/IdentityPatches.cs` |
| `DefGenerator.GenerateImpliedDefs_PreResolve` | postfix | `Items/StudyAtWork.cs` |
| `DesignationCategoryDef.ResolvedAllowedDesignators (getter)` | postfix | `UI/ArchitectSubTabs.cs` |
| `Dialog_InfoCard.DoWindowContents` | postfix | `Guide/GuideDoors.cs` |
| `FactionGiftUtility.GiveGift` | prefix | `Identity/IdentityPatches.cs` |
| `FireUtility.GetEffectiveVacuumForFire` | postfix | `Gases/BadAirPatches.cs` |
| `GameComponent_PawnDuplicator.Duplicate` | postfix | `Identity/IdentityPatches.cs` |
| `IncidentWorker_NeutralGroup.TryResolveParmsGeneral` | postfix | `Trade/Merchants.cs` |
| `IncidentWorker_OrbitalTraderArrival.TryExecuteWorker` | prefix | `Trade/Merchants.cs` |
| `IncidentWorker_TraderCaravanArrival.TryExecuteWorker` | postfix | `Trade/Merchants.cs` |
| `JobDriver_DoBill.MakeNewToils` | postfix | `Identity/IdentityPatches.cs` |
| `JobGiver_GetRest.GetPriority` | prefix | `Work/Watches.cs` |
| `JobGiver_Work.GetPriority` | prefix | `Work/Watches.cs` |
| `LandingOutcomeWorker.SendStandardLetter` | postfix | `Machines/RoughLandingJolts.cs` |
| `LandingOutcomeWorker_MinorGravshipCrash.ApplyOutcome` | prefix, postfix | `Machines/RoughLandingJolts.cs` |
| `LearningReadout.DrawInfoPane` | postfix | `Guide/GuideLessons.cs` |
| `LearningReadout.ExposeData` | prefix, finalizer | `Guide/GuideLessons.cs` |
| `MainMenuDrawer.MainMenuOnGUI` | postfix | `Setup/Page_PhobosColonySetup.cs` |
| `MainTabWindow_Architect.CacheDesPanels` | postfix | `UI/ArchitectSubTabs.cs` |
| `MainTabWindow_Research.DrawProjectPrimaryInfo` | prefix, postfix | `Guide/GuideDoors.cs` |
| `MainTabWindow_Research.PreOpen` | postfix | `Research/ResearchStudy.cs` |
| `Messages.Message` | prefix | `UI/HeldAfterLoad.cs` |
| `MusicManagerPlay.ChooseNextSong` | prefix | `Sounds/SongChoiceGuard.cs` |
| `Need_Outdoors.NeedInterval` | prefix | `Mood/Daylight.cs` |
| `OptionListingUtility.DrawOptionListing` | prefix | `News/MainMenuNews.cs` |
| `PassingShipManager.AddShip` | postfix | `Trade/Merchants.cs` |
| `Pawn_ApparelTracker.Wear` | prefix | `Items/StackedApparel.cs` |
| `Pawn_DuplicateTracker.Notify_PawnKilled` | prefix | `Identity/IdentityPatches.cs` |
| `Pawn_JobTracker.StartJob` | postfix | `Work/LoopWatch.cs` |
| `Plant.MakeLeafless` | prefix, postfix | `Mail/CropNews.cs` |
| `PlayDataLoader.ClearAllPlayData` | postfix | `Defs/DefReloads.cs` |
| `PlaySettings.DoPlaySettingsGlobalControls` | postfix | `Health/FalloutOverlay.cs`, `Kit/KitWorldButtons.cs` |
| `Projectile_Explosive.Explode` | prefix | `Health/RadiationBurstPatches.cs` |
| `RefuelWorkGiverUtility.CanRefuel` | postfix | `Upgrades/LauncherReadyPatches.cs` |
| `RefuelWorkGiverUtility.FindBestFuel` | postfix | `Upgrades/LauncherReadyPatches.cs` |
| `Region.DangerFor` | postfix | `Gases/BadAirPatches.cs` |
| `ResearchManager.ResearchPerformed` | prefix | `Research/ResearchStudy.cs` |
| `Scenario.GetFirstConfigPage` | postfix | `Setup/Page_PhobosColonySetup.cs` |
| `Settlement.GetCaravanGizmos` | postfix | `Identity/IdentityPatches.cs` |
| `Settlement_TraderTracker.TraderKind (getter)` | postfix | `Trade/TownShops.cs` |
| `SkillRecord.Learn` | prefix | `Skills/LearnWhileHelped.cs` |
| `StoryState.Notify_IncidentFired` | postfix | `Incidents/StoryMercy.cs` |
| `TendUtility.DoTend` | prefix, finalizer | `Skills/TendActScope.cs` |
| `TimeAssignmentSelector.DrawTimeAssignmentSelectorGrid` | postfix | `Work/Watches.cs` |
| `WeatherDecider.ChooseNextWeather` | postfix | `Forecasts/MapComponent_PhobosForecast.cs` |
| `WeatherDecider.StartNextWeather` | postfix | `Forecasts/MapComponent_PhobosForecast.cs` |
| by name in TargetMethod | prefix | `Health/RimatomicsStrikeBurst.cs` |
| by name in TargetMethod (2 classes) | postfix | `Machines/HardBurnJolts.cs` |
| by name in TargetMethods | postfix | `Gases/BadAirPatches.cs` |

</details>

<details><summary><code>PhobosFramework.Plants</code>: 5 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework.Plants/`) |
| --- | --- | --- |
| `BillUtility.MakeNewBill` | postfix | `Rendering/HumanDeadBills.cs` |
| `GenRecipe.MakeRecipeProducts` | postfix | `Forging/CompPhobosForgingPress.cs` |
| `GenSpawn.SpawningWipes` | postfix | `Pipes/PipeUndersides.cs` |
| `JobDriver_CleanFilth.MakeNewToils` | postfix | `Uses/Bleaching.cs` |
| `RoomStatWorker_Cleanliness.GetScore` | postfix | `Uses/Bleaching.cs` |

</details>

<details><summary><code>PhobosFramework.Vehicles</code>: 168 patched methods, 29 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework.Vehicles/`) |
| --- | --- | --- |
| `AerialVehicleArrivalModeWorker_CenterDrop.VehicleArrived` | prefix | `Flight/FlightJourneys.cs` |
| `AerialVehicleArrivalModeWorker_EdgeDrop.VehicleArrived` | prefix | `Flight/FlightJourneys.cs` |
| `AerialVehicleArrivalModeWorker_TargetedDrop.VehicleArrived` | prefix | `Flight/FlightJourneys.cs` |
| `AerialVehicleInFlight.GetGizmos` | postfix | `Presentation/TransponderButton.cs` |
| `AerialVehicleInFlight.InitiateCrashEvent` | prefix | `Sling/SlingPatches.cs` |
| `AerialVehicleInFlight.Launch` | prefix | `Flight/EnemySkies.cs` |
| `AerialVehicleInFlight.Vehicles (getter)` | postfix | `Sling/SlingPatches.cs` |
| `Alert_PasteDispenserNeedsHopper.BadDispensers (getter)` | postfix | `Tanks/PasteTapAlertPatch.cs` |
| `ArrivalAction_LandToCell.SpawnSkyfaller` | prefix | `Flight/FlightJourneys.cs` |
| `AttackTargetFinder.BestAttackTarget` | prefix | `Flight/HeightReach.cs` |
| `AttackTargetFinder.CanSee` | postfix | `Flight/FlightSight.cs` |
| `AttackTargetFinder.IsAutoTargetable` | postfix | `Flight/HeightReach.cs` |
| `Building_CommsConsole.GetCommTargets` | postfix | `Sales/AircraftSales.cs` |
| `Building_Trap.CheckSpring` | prefix | `Service/VehicleTraps.cs` |
| `Caravan.AllOwnersDowned (getter)` | postfix | `Remote/RemoteControl.cs` |
| `Caravan.AllOwnersHaveMentalBreak (getter)` | postfix | `Remote/RemoteControl.cs` |
| `Caravan.ContainsPawn` | postfix | `Service/HeldRiders.cs` |
| `Caravan.IsOwner` | postfix | `Service/HeldRiders.cs` |
| `Caravan.NightResting (getter)` | postfix | `Camp/NightDriving.cs` |
| `Caravan_BedsTracker.GetUsableBeds` | postfix | `Camp/Berths.cs` |
| `Caravan_BedsTracker.RecalculateUsedBeds` | postfix | `Camp/Berths.cs` |
| `Caravan_NeedsTracker.IngestDrug` | postfix | `LifeAboard/LifeAboard.cs` |
| `CaravanHelper.ExitMapAndCreateVehicleCaravan` | prefix | `Hitch/CaravanForming.cs` |
| `CaravanInventoryUtility.TryGetBestFood` | postfix | `Hitch/TowedLarder.cs` |
| `CombatTargetFinder.FindAttackTarget` | prefix | `Flight/HeightReach.cs` |
| `CompFueledTravel.CanDraft` | postfix | `Systems/BatteryDrive.cs` |
| `CompFueledTravel.CanMove` | postfix | `Systems/BatteryDrive.cs` |
| `CompFueledTravel.ChargeRate (getter)` | postfix | `Service/Patches.cs` |
| `CompFueledTravel.ShouldConsumeNow (getter)` | postfix | `Systems/BatteryDrive.cs` |
| `CompFueledTravel.TicksPerLeak` | postfix | `Systems/VehicleFuelTanks.cs` |
| `CompPilotConsole.CompGetGizmosExtra` | postfix | `Service/DeckChainAll.cs` |
| `CompUpgradeTree.FinishUnlock` | postfix | `Service/UpgradePricing.cs` |
| `CompUpgradeTree.PrerequisitesMet` | postfix | `Service/UpgradeAnyOf.cs`, `Service/UpgradeResearch.cs` |
| `CompUpgradeTree.ResetUnlock` | prefix, finalizer | `Service/UpgradePricing.cs` |
| `CompVehicleLauncher.CanLaunchWithCargoCapacity` | postfix | `Flight/FlightJourneys.cs`, `Flight/WorldGlideControls.cs`, `Service/Patches.cs`, `Sling/SlingPatches.cs` |
| `CompVehicleLauncher.CanTarget` | postfix | `Airdrop/AirdropArrival.cs`, `Flight/AircraftDestinations.cs` |
| `CompVehicleLauncher.FlightSpeed (getter)` | postfix | `Flight/FlightJourneys.cs`, `Flight/WorldGlideControls.cs`, `Service/CruiseHeightPatches.cs`, `Sling/SlingPatches.cs` |
| `CompVehicleLauncher.FuelConsumptionWorldMultiplier (getter)` | postfix | `Flight/WorldGlideControls.cs`, `Service/CruiseHeightPatches.cs`, `Sling/SlingPatches.cs` |
| `CompVehicleLauncher.FuelNeededToLaunchAtDist` | postfix | `Service/WorldRange.cs` |
| `CompVehicleLauncher.Launch` | prefix | `Flight/EnemySkies.cs`, `Flight/FlightJourneys.cs` |
| `DamageWorker.ExplosionDamageThing` | prefix | `Flight/HeightBursts.cs` |
| `DaysUntilRotCalculator.ApproxDaysUntilRot` | postfix | `Hitch/TowedLarder.cs` |
| `DaysWorthOfFoodCalculator.ApproxDaysWorthOfFood` | postfix | `Hitch/TowedLarder.cs` |
| `DeepResourceGrid.AnyActiveDeepScannersOnMap` | postfix | `Service/Patches.cs` |
| `Dialog_FormCaravan.DaysWorthOfFood (getter)` | prefix, postfix | `Hitch/TowedLarder.cs` |
| `Dialog_FormCaravan.DoWindowContents` | prefix | `Hitch/CaravanForming.cs` |
| `Dialog_FormCaravan.TrySend` | prefix | `Service/ReformCargo.cs` |
| `Explosion.StartExplosion` | postfix | `Service/GlassBlastPatch.cs` |
| `Ext_Vehicles.GetVehicleCaravan` | postfix | `Service/HeldRiders.cs` |
| `Ext_Vehicles.TryDropAllOutsideVehicle` | prefix | `Flight/FlightPatches.cs` |
| `Ext_Vehicles.TryDropOutsideVehicle` | prefix | `Flight/FlightPatches.cs` |
| `FireUtility.TryAttachFire` | prefix, postfix | `Flight/FlightPatches.cs`, `Service/FireFighting.cs` |
| `FlightPath.ConsumeNode` | prefix | `Service/LandingCheck.cs` |
| `FloatMenuUtility.GetRangedAttackAction` | postfix | `Flight/HeightReach.cs` |
| `Frame.CompleteConstruction` | prefix, finalizer | `Systems/VehicleForgedParts.cs` |
| `FuelTargetUpdater.LaunchStatus` | postfix | `Service/FlightCargoReachPatches.cs` |
| `FuelTargetUpdater.TargeterUpdate` | postfix | `Service/CruiseHeightPatches.cs` |
| `FuelTargetUpdater.ValidateTargets` | postfix | `Service/CruiseHeightPatches.cs`, `Service/FlightCargoReachPatches.cs`, `Service/LandingCheck.cs` |
| `Game.DeinitAndRemoveMap` | prefix | `Flight/FlightSupport.cs` |
| `GameEnder.CheckOrUpdateGameOver` | postfix | `Rooms/RoomGameOver.cs` |
| `GenConstruct.CanPlaceBlueprintAt_NewTemp` | postfix | `Rooms/HullLayout.cs` |
| `GenLeaving.DoLeavingsFor` | prefix | `Service/UnderlayRefunds.cs` |
| `GenRecipe.MakeRecipeProducts` | postfix | `SetOut/PasteBake.cs` |
| `GravshipPlacementUtility.PlaceGravshipInMap` | postfix | `Service/GravshipLandingAlignment.cs` |
| `IncidentWorker_Ambush.TryExecuteWorker` | prefix | `Service/RoadDangers.cs` |
| `ITab_Vehicle_Upgrades.DrawButtons` | prefix | `Service/UpgradeResearch.cs` |
| `ITab_Vehicle_Upgrades.DrawGrid` | prefix | `Presentation/UpgradeTabScroll.cs` |
| `ITab_Vehicle_Upgrades.DrawPrerequisites` | postfix | `Service/UpgradeAnyOf.cs` |
| `ITab_Vehicle_Upgrades.DrawUpgradeNodes` | postfix | `Service/UpgradeTabQueue.cs` |
| `ITab_Vehicle_Upgrades.FillTab` | postfix | `Service/UpgradeTabQueue.cs` |
| `JobDriver_RepairVehicle.WorkComplete` | postfix | `Service/Patches.cs` |
| `JobGiver_AIGotoNearestHostile.TryGiveJob` | prefix, finalizer | `Flight/HeightReach.cs` |
| `JobGiver_GetFood.TryGiveJob` | postfix | `Visits/VisitReasons.cs` |
| `JobGiver_GetRest.TryGiveJob` | postfix | `Cabins/DeckTents.cs`, `Camp/BunkSleep.cs`, `Visits/VisitReasons.cs` |
| `JobGiver_SeekSafeTemperature.TryGiveJob` | postfix | `Visits/VisitReasons.cs` |
| `LaunchProtocol.GetArrivalOptions` | postfix | `Airdrop/AirdropArrival.cs`, `Flight/AircraftDestinations.cs` |
| `LordJob_FormAndSendVehicles.DetermineLeadVehicle` | postfix | `Hitch/CaravanForming.cs` |
| `MainTabWindow_Research.PostOpen` | postfix | `Service/SetAsideResearchPatches.cs` |
| `MapTemperature.OutdoorTemp (getter)` | postfix | `Cabins/DeckTents.cs` |
| `MechanitorBandwidthGizmo.GizmoOnGUI` | prefix, finalizer | `Remote/MechLink.cs` |
| `Messages.Message` | prefix | `Service/VehicleMessageLevel.cs` |
| `Need_Food.FoodFallPerTickAssumingCategory` | postfix | `Camp/CrewMachines.cs` |
| `Pawn.GetChildHolders` | postfix | `Sling/SlingPatches.cs` |
| `Pawn.ThreatDisabled` | postfix | `Flight/AttackRunPlacer.cs`, `Service/SubmersiblePatches.cs` |
| `Pawn_MechanitorTracker.UsedBandwidth (getter)` | postfix | `Remote/MechLink.cs` |
| `Pawn_Ownership.ClaimBedIfNonMedical` | prefix | `Cabins/DeckTents.cs` |
| `PawnGroupMakerUtility.TryGetRandomFactionForCombatPawnGroup` | prefix | `Service/RoadDangers.cs` |
| `PlaySettings.DoPlaySettingsGlobalControls` | postfix | `Flight/AttackRunPlacer.cs` |
| `Projectile.Launch` | prefix | `Service/AirborneEvasion.cs` |
| `Reactor_Explosive.SpawnExploder` | prefix | `Systems/VehicleFuelTanks.cs` |
| `ResearchManager.IsCurrentProject` | postfix | `Service/FieldResearchPatches.cs` |
| `ResearchManager.SetCurrentProject` | prefix | `Service/FieldResearchPatches.cs` |
| `ResearchManager.StopProject` | postfix | `Service/FieldResearchPatches.cs` |
| `RoleHelper.GetHandlerFor` | postfix | `Visits/VisitSeats.cs` |
| `ShortCircuitUtility.DoShortCircuit` | prefix | `Service/ShortCircuits.cs` |
| `ShotReport.HitReportFor` | postfix | `Flight/CrossingShots.cs` |
| `StashedVehicle.Create` | prefix | `Service/HeldRiders.cs` |
| `StatUpgrade.UpgradeDescription` | postfix | `Flight/WorldSpeeds.cs` |
| `StorytellerUtility.DefaultThreatPointsNow` | prefix | `Rooms/PocketSourceGuard.cs` |
| `TargetingHelper.TargetMeetsRequirements` | postfix | `Flight/FlightSight.cs` |
| `TendUtility.CalculateBaseTendQuality` | postfix | `Camp/CrewMachines.cs` |
| `ThingListGroupHelper.Includes` | postfix | `Tanks/PasteTapFoodSourcePatch.cs` |
| `ThingOwnerUtility.TryGetFixedTemperature` | postfix | `Service/Patches.cs` |
| `Toils_LayDown.ApplyBedThoughts` | postfix | `Camp/CampJobs.cs` |
| `TransferableVehicleWidget.CanCaravan` | postfix | `Hitch/CaravanForming.cs`, `Service/DeckChainRefusals.cs` |
| `TurretShotReport.HitReportFor` | postfix | `Flight/CrossingShots.cs`, `Service/TurretPacePatches.cs` |
| `TurretTargeter.TargeterOnGUI` | postfix | `Flight/HeightReach.cs` |
| `VehicleCaravan.GetGizmos` | postfix | `Harbour/WaterChallenge.cs` |
| `VehicleCaravan.GetInspectString` | postfix | `Camp/WayFindingConvoys.cs` |
| `VehicleCaravan.Launch` | prefix | `Flight/EnemySkies.cs` |
| `VehicleCaravan.Notify_MemberDied` | prefix | `Service/HeldRiders.cs`, `Service/LostConvoys.cs` |
| `VehicleCaravan.RecacheVehicles` | postfix | `Service/HeldRiders.cs` |
| `VehicleCaravan_PathFollower.SetupMoveIntoNextTile` | postfix | `Camp/WayFindingConvoys.cs`, `Service/SubmersiblePatches.cs` |
| `VehicleCaravan_PathFollower.StartPath` | prefix, postfix | `Harbour/WaterChallenge.cs`, `Remote/RoadOrders.cs` |
| `VehicleCaravanPathingHelper.EstimatedTicksToArrive` | prefix, postfix, finalizer | `Camp/NightDriving.cs` |
| `VehicleCaravanTicksPerMoveUtility.GetTicksPerMove` | postfix | `Service/Patches.cs` |
| `VehicleComponent.ApplyEMPDamage` | prefix, postfix, finalizer | `Service/VehicleEmp.cs` |
| `VehicleDef.ResolveReferences` | prefix | `Service/Patches.cs` |
| `VehicleDef.SpecialDisplayStats` | postfix | `Presentation/TurretStatRows.cs`, `Presentation/WeaponCardRows.cs` |
| `VehicleDrawTracker.DrawPos (getter)` | postfix | `Flight/FlightPatches.cs` |
| `VehicleDrawTracker.DynamicDrawPhaseAt` | prefix, postfix | `Flight/FlightLook.cs` |
| `VehicleIgnitionController.Drafted (setter)` | prefix | `Hitch/CaravanForming.cs` |
| `VehiclePathFollower.CostToPayThisTick` | postfix | `Service/Patches.cs` |
| `VehiclePathFollower.PatherArrived` | prefix, postfix | `Service/BrakeOverrun.cs` |
| `VehiclePawn.AddOrTransfer` | prefix | `Flight/FlightPatches.cs` |
| `VehiclePawn.CanMoveFinal (getter)` | postfix | `Service/Patches.cs` |
| `VehiclePawn.Destroy` | prefix, finalizer | `Flight/FlightPatches.cs` |
| `VehiclePawn.DisembarkPawn` | prefix | `Service/SubmersiblePatches.cs` |
| `VehiclePawn.DynamicDrawPhaseAt` | prefix | `Service/SubmersiblePatches.cs` |
| `VehiclePawn.GetGizmos` | postfix | `Jobs/ClaimVehicle.cs` |
| `VehiclePawn.HasEnoughOperators (getter)` | postfix | `Remote/RemoteControl.cs` |
| `VehiclePawn.Kill` | prefix, postfix | `Hulls/HullLoss.cs`, `Service/VehicleHulls.cs`, `Service/VehiclePractice.cs` |
| `VehiclePawn.RecacheCompTickers` | postfix | `Flight/FlightPatches.cs` |
| `VehiclePawn.SeatsAvailable (getter)` | postfix | `Visits/VisitSeats.cs` |
| `VehiclePawn.TryAddPawn` | prefix | `Flight/FlightPatches.cs`, `Visits/VisitSeats.cs` |
| `VehicleReservationManager.VehicleListers` | postfix | `Flight/FlightPatches.cs` |
| `VehicleRoleHandler.AreSlotsAvailable (getter)` | postfix | `Cabins/CabinSharedSeats.cs` |
| `VehicleSkyfaller.RootPos (getter)` | postfix | `Flight/FlightPatches.cs` |
| `VehicleSkyfaller_Arriving.DrawAt` | postfix | `Sling/SlingPatches.cs` |
| `VehicleSkyfaller_Leaving.DrawAt` | postfix | `Sling/SlingPatches.cs` |
| `VehicleStatHandler.ApplyDamage` | prefix, postfix | `Hulls/HullHits.cs`, `Service/SubmersiblePatches.cs`, `Service/VehicleEmp.cs` |
| `VehicleStatHandler.ComponentsPrioritized (getter)` | postfix | `Service/Patches.cs` |
| `VehicleStatHandler.ExposeData` | prefix, postfix | `Service/Patches.cs` |
| `VehicleStatHandler.NeedsRepairs (getter)` | postfix | `Service/Patches.cs` |
| `VehicleStatHandler.RecalculateHealthPercent` | postfix | `Service/Patches.cs` |
| `VehicleStatWorker.TransformValue` | postfix | `Service/Patches.cs` |
| `VehicleTurret.FireTurret` | prefix, finalizer | `Service/AimScatterPatches.cs` |
| `VehicleTurret.FireTurretCE` | prefix, finalizer | `Flight/FlightSight.cs`, `Service/TurretPacePatches.cs` |
| `VehicleTurret.InRange` | postfix | `Flight/HeightReach.cs` |
| `VehicleTurret.IsDisabled` | postfix | `Service/TurretPacePatches.cs` |
| `VehicleTurret.MaxTicks (getter)` | postfix | `Service/TurretPacePatches.cs` |
| `VehicleTurret.RecacheMannedStatus` | postfix | `Remote/RemoteGuns.cs` |
| `VehicleTurret.TurretDisabled (getter)` | postfix | `Service/SubmersiblePatches.cs`, `Service/TurretPacePatches.cs` |
| `VehicleTurret.TurretRotationTick` | prefix, finalizer | `Service/TurretPacePatches.cs` |
| `VehicleTurret.WarmupTicks (getter)` | postfix | `Service/TurretPacePatches.cs` |
| `VehicleTurretDef.SpecialDisplayStats` | postfix | `Presentation/TurretStatRows.cs` |
| `VehicleTweener.TweenedPosRoot` | postfix | `Hitch/HitchPatches.cs` |
| `VehicleWorkGiver.JobOnThing` | prefix | `Flight/FlightPatches.cs` |
| `Verb.OnGUI` | postfix | `Flight/HeightReach.cs` |
| `Verb.OutOfRange` | postfix | `Flight/HeightReach.cs` |
| `WinterPathingHelper.GetCurrentWinterMovementDifficultyFor` | postfix | `Service/RoadGround.cs` |
| `WinterPathingHelper.GetCurrentWinterMovementDifficultyOffset` | postfix | `Service/RoadGround.cs` |
| `WorkGiver_DisassembleVehicle.HasJobOnThing` | postfix | `Flight/FlightPatches.cs` |
| `WorkGiver_RepairVehicle.CanBeWorkedOn` | postfix | `Service/Patches.cs` |
| `WorldObject.IncidentTargetTags` | postfix | `Service/SubmersiblePatches.cs` |
| `WorldPawns.PassToWorld` | prefix | `Hitch/HitchPatches.cs` |
| `WorldPawns.ShouldMothball` | postfix | `Service/Patches.cs` |
| `Zone_Stockpile.GetGizmos` | postfix | `Service/VehicleUnloadBays.cs` |
| by name in TargetMethod | postfix | `Camp/NightDriving.cs` |
| by name in TargetMethod | prefix | `Flight/FlightPatches.cs` |
| by name in TargetMethod | prefix | `Flight/HeightBursts.cs` |
| by name in TargetMethod | postfix | `Service/AirborneEvasion.cs` |
| by name in TargetMethod | postfix | `Service/GlassBlastPatch.cs` |
| by name in TargetMethod (3 classes) | prefix, postfix | `Service/HardBurnVehicles.cs` |
| by name in TargetMethod | postfix | `Service/SetAsideResearchPatches.cs` |
| by name in TargetMethod | prefix | `Service/TurretPacePatches.cs` |
| by name in TargetMethod (2 classes) | prefix, postfix, finalizer | `Service/VehicleRaidHoverList.cs` |
| by name in TargetMethod | prefix | `Service/VehicleTraps.cs` |
| by name in TargetMethod (2 classes) | postfix | `Service/VehiclesAtWorkFires.cs` |
| by name in TargetMethod (7 classes) | postfix | `Service/VehiclesAtWorkPatches.cs` |
| by name in TargetMethods | postfix | `Camp/WayFindingConvoys.cs` |
| by name in TargetMethods | transpiler | `Flight/FlightLook.cs` |
| by name in TargetMethods | prefix, finalizer | `Flight/HeightReach.cs` |
| by name in TargetMethods (2 classes) | prefix, finalizer | `Service/AimScatterPatches.cs` |
| by name in TargetMethods (2 classes) | prefix, postfix | `Service/AuthorDrops.cs` |

</details>

<details><summary><code>PhobosFramework.Vehicles.Dmse</code>: 3 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework.Vehicles.Dmse/`) |
| --- | --- | --- |
| `AerialVehicleInFlight.Launch` | prefix | `AirDefenceTieIn.cs` |
| `CompVehicleLauncher.Launch` | prefix | `AirDefenceTieIn.cs` |
| `VehicleCaravan.Launch` | prefix | `AirDefenceTieIn.cs` |

</details>

<details><summary><code>PhobosFramework.Vehicles.Hygiene</code>: 2 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework.Vehicles.Hygiene/`) |
| --- | --- | --- |
| `Caravan_NeedsTracker.TrySatisfyPawnNeeds` | prefix | `CaravanWaterAboard.cs` |
| `JobGiver_DrinkWater.TryGiveJob` | postfix | `VisitDrink.cs` |

</details>

<details><summary><code>PhobosFramework.Vehicles.Rimefeller</code>: 1 patched method</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework.Vehicles.Rimefeller/`) |
| --- | --- | --- |
| `PlaceWorker_DeepWellHead.HasScanner` | postfix | `RigJob_OilWell.cs` |

</details>

<details><summary><code>PhobosFramework.World</code>: 28 patched methods, 12 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosFramework.World/`) |
| --- | --- | --- |
| `Caravan.GetInspectString` | postfix | `WorldMap/WayFinding.cs` |
| `Caravan_PathFollower.CostToMove` | postfix | `WorldMap/WayFinding.cs` |
| `Caravan_PathFollower.SetupMoveIntoNextTile` | postfix | `WorldMap/WayFinding.cs` |
| `CaravanVisitUtility.SettlementVisitedNow` | postfix | `WorldMap/PortCallOrders.cs` |
| `CompDeepDrill.TryProducePortion` | prefix, postfix | `WorldMap/DeepStock.cs` |
| `CompDeepScanner.ChooseLumpThingDef` | postfix | `WorldMap/DeepStock.cs` |
| `CompDeepScanner.DoFind` | finalizer | `WorldMap/DeepStock.cs` |
| `CompScanner.CompInspectStringExtra` | postfix | `WorldMap/DeepStock.cs` |
| `CompScanner.TickDoesFind` | prefix | `WorldMap/DeepStock.cs` |
| `Dialog_Trade.SetupPlayerCaravanVariables` | prefix | `Trade/RemoteTrader.cs` |
| `FactionDialogMaker.FactionDialogFor` | postfix | `Dispatches/DispatchConsole.cs` |
| `GenStep_ScatterLumpsMineable.CalculateFinalCount` | postfix | `WorldMap/OreTruth.cs` |
| `GenStep_ScatterLumpsMineable.ChooseThingDef` | prefix | `WorldMap/OreTruth.cs` |
| `GenStep_ScatterLumpsMineable.Generate` | postfix | `WorldMap/OreTruth.cs` |
| `GravshipUtility.PreLaunchConfirmation` | postfix | `Dispatches/GravshipLaunchNotes.cs` |
| `IncidentWorker_Raid.TryGenerateRaidInfo` | postfix | `WorldMap/TownLossPatches.cs` |
| `IncidentWorker_RaidEnemy.GetLetterText` | postfix | `WorldMap/RaidHomePatches.cs` |
| `Lord.Notify_PawnLost` | postfix | `WorldMap/TownLossPatches.cs` |
| `LordMaker.MakeNewLord` | postfix | `WorldMap/ColonyHarms.cs` |
| `LordManager.RemoveLord` | prefix | `WorldMap/ColonyHarms.cs` |
| `PawnGroupMakerUtility.GeneratePawns` | prefix | `WorldMap/TownLossPatches.cs` |
| `PawnsFinder.AllCaravansAndTravellingTransporters_AliveOrDead (getter)` | postfix | `WorldMap/Passage.cs` |
| `Settlement.GetCaravanGizmos` | postfix | `WorldMap/PortCallOrders.cs` |
| `Settlement.GetFloatMenuOptions` | postfix | `WorldMap/PortCallOrders.cs` |
| `Storyteller.TryFire` | prefix, finalizer | `Incidents/RaidHolds.cs` |
| `TradeDeal.InSellablePosition` | postfix | `Trade/RemoteTrader.cs` |
| `WorldInspectPane.TileInspectString (getter)` | postfix | `WorldMap/TerritoryView.cs` |
| `WorldPawns.PassToWorld` | postfix | `WorldMap/TownLossPatches.cs` |
| by name in TargetMethod (3 classes) | prefix, postfix, finalizer | `Incidents/RaidHolds.cs` |
| by name in TargetMethod | postfix | `Incidents/RaidVehicleAutoFill.cs` |
| by name in TargetMethod | prefix | `Incidents/RaidVehiclesBehind.cs` |
| by name in TargetMethod (3 classes) | prefix, finalizer | `WorldMap/MotorPoolPicks.cs` |
| by name in TargetMethod | postfix | `WorldMap/TownVehicles.cs` |
| by name in TargetMethods (2 classes) | postfix | `WorldMap/PortCallOrders.cs` |
| by name in TargetMethods | prefix, finalizer | `WorldMap/WayFinding.cs` |

</details>

<details><summary><code>PhobosMedical</code>: 16 patched methods, 2 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosMedical/`) |
| --- | --- | --- |
| `Alert_ColonistLeftUnburied.IsCorpseOfColonist` | postfix | `BroughtBack/BroughtBackPatches.cs` |
| `CompResourceStorage.AmountCanAccept (getter)` | postfix | `Equipment/Patches/MedicalPatches.cs` |
| `Corpse.GetInspectString` | postfix | `BroughtBack/BroughtBackPatches.cs` |
| `ForbidUtility.InAllowedArea` | postfix | `Protection/ProtectionPart.cs` |
| `Game.FinalizeInit` | postfix | `Equipment/Patches/MedicalPatches.cs` |
| `GenTemperature.TryGetTemperatureForCell` | postfix | `BurnsAndSmoke/Heat/FireHeatPatch.cs` |
| `HaulAIUtility.PawnCanAutomaticallyHaulFast_NewTemp` | postfix | `BroughtBack/BroughtBackPatches.cs` |
| `HealthCardUtility.DrawOverviewTab` | prefix, finalizer | `HealthTabChoices.cs` |
| `MedicalCareUtility.MedicalCareSelectButton` | postfix | `HealthTabChoices.cs` |
| `Pawn.Kill` | prefix, postfix | `BroughtBack/BroughtBackPatches.cs` |
| `Pawn_PathFollower.TryEnterNextPathCell` | prefix, postfix | `Protection/ProtectionPart.cs` |
| `PawnUIOverlay.DrawPawnGUIOverlay` | postfix | `Triage/UI/TriageTagOverlay.cs` |
| `PregnancyUtility.ApplyBirthOutcome` | postfix | `Radiation/Patches/BirthPatch.cs` |
| `TendUtility.CalculateBaseTendQuality` | postfix | `Dosing/Patches/FussingPatch.cs` |
| `WorkGiver_RescueDowned.HasJobOnThing` | postfix | `Triage/Patches/NearestHelpsPatches.cs` |
| `WorkGiver_Tend.HasJobOnThing` | postfix | `Triage/Patches/NearestHelpsPatches.cs` |
| by name in TargetMethods (2 classes) | postfix | `BroughtBack/BroughtBackPatches.cs` |

</details>

<details><summary><code>PhobosMedical.Hygiene</code>: 2 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosMedical.Hygiene/`) |
| --- | --- | --- |
| `Building_WashingMachine.UnloadWashing` | prefix | `DbhWashing.cs` |
| `ImmunityHandler.DiseaseContractChanceFactor` | postfix | `CleanAgainstWorms.cs` |

</details>

<details><summary><code>PhobosPatches.Biotech</code>: 2 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.Biotech/`) |
| --- | --- | --- |
| `Building_MechCharger.GetInspectString` | postfix | `RechargerRealPower.cs` |
| `Building_MechCharger.Tick` | prefix, postfix | `RechargerRealPower.cs` |

</details>

<details><summary><code>PhobosPatches.Classical</code>: 1 patched method</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.Classical/`) |
| --- | --- | --- |
| `Lord.ExposeData` | postfix | `RaidOrdersOnLoad.cs` |

</details>

<details><summary><code>PhobosPatches.CloseAirSupport</code>: 0 patched methods, 1 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.CloseAirSupport/`) |
| --- | --- | --- |
| by name in TargetMethod | postfix | `WarthogEvasion.cs` |

</details>

<details><summary><code>PhobosPatches.CombatExtended</code>: 1 patched method, 4 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.CombatExtended/`) |
| --- | --- | --- |
| `Pawn_EquipmentTracker.DropAllEquipment` | postfix | `KeepGuns/DroppedWhenDownedPatch.cs` |
| by name in TargetMethod | prefix | `Airdrop/ShotDownParachutes.cs` |
| by name in TargetMethod | postfix | `KeepGuns/SidearmLoopGuard.cs` |
| by name in TargetMethod | prefix | `RadiationBurstPatch.cs` |
| by name in TargetMethod | postfix | `StuckReloadGuard.cs` |

</details>

<details><summary><code>PhobosPatches.DmsLegion</code>: 0 patched methods, 1 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.DmsLegion/`) |
| --- | --- | --- |
| by name in TargetMethod | prefix | `DmsLegionPatchesMod.cs` |

</details>

<details><summary><code>PhobosPatches.Harrier</code>: 13 patched methods, 5 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.Harrier/`) |
| --- | --- | --- |
| `BackCompatibility.BackCompatibleDefName` | postfix | `BombCaseRename.cs` |
| `CompVehicleLauncher.CanTarget` | postfix | `SortieGate.cs` |
| `JobDriver.Cleanup` | prefix | `DisassemblyTrace.cs` |
| `JobDriver_DisassembleVehicle.FinishedRemoving` | prefix, finalizer | `DisassemblyTrace.cs` |
| `LoadIDsWantedBank.RegisterLoadIDListReadFromXml` | prefix | `BombCaseRename.cs` |
| `LoadIDsWantedBank.RegisterLoadIDReadFromXml` | prefix | `BombCaseRename.cs` |
| `Pawn.Destroy` | prefix, finalizer | `DisassemblyTrace.cs` |
| `RGBMaterialPool.Release` | prefix | `DisassemblyTrace.cs` |
| `VehiclePawn.DeSpawn` | finalizer | `DisassemblyTrace.cs` |
| `VehiclePawn.Destroy` | prefix, finalizer | `DisassemblyTrace.cs` |
| `VehiclePawn.DisembarkAll` | postfix | `DisassemblyTrace.cs` |
| `VehiclePawn.GenerateGraphic` | finalizer | `DisassemblyTrace.cs` |
| `VehicleTurret.OnDestroy` | finalizer | `DisassemblyTrace.cs` |
| by name in TargetMethod | postfix | `HarrierEvasion.cs` |
| by name in TargetMethod (4 classes) | prefix, postfix | `HoverGate.cs` |

</details>

<details><summary><code>PhobosPatches.Irbm</code>: 8 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.Irbm/`) |
| --- | --- | --- |
| `Building_CIWS.FindBestTarget` | postfix | `Patches/CiwsAircraftPatches.cs`, `Patches/CiwsShellsPatches.cs` |
| `Building_CIWS.HasSufficientPower` | prefix | `Patches/CiwsPowerPatch.cs` |
| `Building_CIWS.InterceptionSuccess` | prefix, postfix | `Patches/CiwsAircraftPatches.cs`, `Patches/CiwsParachutePatches.cs`, `Patches/CiwsShellsPatches.cs` |
| `Building_CIWS.IsTargetValid` | postfix | `Patches/CiwsAircraftPatches.cs`, `Patches/CiwsParachutePatches.cs`, `Patches/CiwsShellsPatches.cs` |
| `FogGrid.FloodUnfogAdjacent` | prefix | `Patches/QuietRevealPatches.cs` |
| `StrategicImpactCountdown.ApplyStrategicDamage` | prefix, finalizer | `Patches/QuietRevealPatches.cs`, `Patches/StrategicDamagePatches.cs` |
| `StrategicImpactCountdown.OnWhiteScreenReached` | prefix | `Patches/WhiteScreenPatch.cs` |
| `WorldObjectComp_TacticalPayload.ExecuteWithProps` | prefix | `Patches/RadiationBurstPatches.cs` |

</details>

<details><summary><code>PhobosPatches.NiceResearchTab</code>: 1 patched method, 1 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.NiceResearchTab/`) |
| --- | --- | --- |
| `ResearchProjectDef.UnlockedDefs (getter)` | prefix, postfix, finalizer | `ResearchUnlocksGuard.cs` |
| by name in TargetMethod | postfix | `ResearchGuideMark.cs` |

</details>

<details><summary><code>PhobosPatches.Outposts</code>: 1 patched method</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.Outposts/`) |
| --- | --- | --- |
| `Dialog_CreateCamp (constructor)` | postfix | `ConvoyOutpostRefusal.cs` |

</details>

<details><summary><code>PhobosPatches.Prowler</code>: 0 patched methods, 2 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.Prowler/`) |
| --- | --- | --- |
| by name in TargetMethod (2 classes) | postfix | `ProwlerPatches.cs` |

</details>

<details><summary><code>PhobosPatches.RimMarket</code>: 1 patched method</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.RimMarket/`) |
| --- | --- | --- |
| `LaunchProtocol.GetArrivalOptions` | postfix | `HelpConvoyByAir.cs` |

</details>

<details><summary><code>PhobosPatches.VehicleFramework</code>: 7 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosPatches.VehicleFramework/`) |
| --- | --- | --- |
| `AerialVehicleInFlight.ExposeData` | prefix | `FlightSunkOnLoad.cs` |
| `CompVehicleTurrets.PostExposeData` | prefix, finalizer | `TurretQueueSave.cs` |
| `FlightNode.GetCenter` | postfix | `FlightSunkOnLoad.cs` |
| `JobDriver_WorkVehicle.MakeNewToils` | postfix | `VehicleFrameworkPatchesMod.cs` |
| `VehiclePawn.DeSpawn` | prefix | `VehicleFrameworkPatchesMod.cs` |
| `VehiclePawn.TickRare` | postfix | `VehicleFrameworkPatchesMod.cs` |
| `VehicleTurret.ResolveGraphics` | prefix | `TurretGraphicWhileLoading.cs` |

</details>

<details><summary><code>PhobosRadio</code>: 42 patched methods, 9 by name</summary>

| Patched method | Kinds | Where (in `src/PhobosRadio/`) |
| --- | --- | --- |
| `Building.GetInspectStringLowPriority` | postfix | `Services/MachineNoiseProfiles.cs` |
| `Building_CommsConsole.GetCommTargets` | postfix | `Services/ConsoleReach.cs` |
| `DamageWorker_Stun.Apply` | postfix | `Services/RadioPulseEmpPatch.cs` |
| `Faction.Notify_MemberExitedMap` | prefix | `Services/PeopleMet.cs` |
| `Faction.TryGenerateNewLeader` | postfix | `Services/FriendsWhoLead.cs` |
| `FactionGiftUtility.GiveGift` | prefix | `Services/JointSamplesGiftPatch.cs` |
| `Frame.CompleteConstruction` | prefix, finalizer | `Things/WorkedDrawings.cs` |
| `GenRecipe.PostProcessProduct` | prefix, finalizer | `Things/WorkedDrawings.cs` |
| `IncidentWorker_Raid.TryExecuteWorker` | postfix | `Services/RaidAims.cs` |
| `IncidentWorker_Raid.TryGenerateRaidInfo` | postfix | `Services/RaidNets.cs` |
| `IncidentWorker_RaidEnemy.GetLetterText` | postfix | `Services/RaidAims.cs` |
| `IncidentWorker_TraderCaravanArrival.TryExecuteWorker` | prefix, postfix | `Services/Gazette/GazetteTowns.cs` |
| `LearningGiver_Radiotalking.CanDo` | postfix | `Services/RadioSchool.cs` |
| `LearningGiver_Radiotalking.TryGiveJob` | postfix | `Services/RadioSchool.cs` |
| `MapParent.GetInspectString` | postfix | `Space/OrbitalHomes.cs` |
| `MarriageCeremonyUtility.Married` | postfix | `Services/LifeNewsPatches.cs` |
| `MemoryThoughtHandler.TryGainMemory` | prefix | `Services/SeaGriefPatches.cs` |
| `PassingShip.Depart` | prefix | `Space/OrbitShips.cs` |
| `Pawn.GetInspectString` | postfix | `Services/RaidOperators.cs` |
| `Pawn.Kill` | postfix | `Services/LifeNewsPatches.cs` |
| `Pawn_TraderTracker.CanTradeNow (getter)` | postfix | `Services/Market/ColonyShares.cs` |
| `PawnDiedOrDownedThoughtsUtility.TryGiveThoughts` | prefix, finalizer | `Services/SeaGriefPatches.cs` |
| `PregnancyUtility.ApplyBirthOutcome` | postfix | `Services/LifeNewsPatches.cs` |
| `QualityUtility.GenerateQualityCreatedByPawn` | postfix | `Things/WorkedDrawings.cs` |
| `RefuelWorkGiverUtility.CanRefuel` | postfix | `Space/SiloLoadPatch.cs` |
| `RefuelWorkGiverUtility.FindBestFuel` | postfix | `Space/SiloLoadPatch.cs` |
| `Settlement.TradePriceImprovementOffsetForPlayer (getter)` | postfix | `Services/TownPost.cs` |
| `Settlement_TraderTracker.CanTradeNow (getter)` | postfix | `Services/Market/ColonyShares.cs` |
| `SettlementDefeatUtility.CheckDefeated` | prefix | `Services/ClientStates/ClientStates.Service.cs` |
| `ShotReport.HitReportFor` | postfix | `Services/RadarGuns.cs` |
| `Storyteller.TryFire` | prefix | `Services/RadioNews.cs` |
| `ThingSetMaker_TraderStock.Generate` | postfix | `Services/LivingEconomy/Patch_TraderStock.cs` |
| `Tradeable.GetMaximumToTransfer` | postfix | `Services/Gazette/GazetteTowns.cs` |
| `Tradeable.GetMinimumToTransfer` | postfix | `Services/Gazette/GazetteTowns.cs` |
| `Tradeable.GetPriceFor` | postfix | `Services/Diplomacy/Treaties.cs`, `Services/TraderCalls.cs` |
| `Tradeable.ResolveTrade` | prefix, postfix | `Services/TraderCalls.cs` |
| `Tradeable.TraderWillTrade (getter)` | postfix | `Services/TownGoods.cs` |
| `TradeDeal.AddAllTradeables` | postfix | `Services/TownGoods.cs` |
| `TradeDeal.TryExecute` | prefix, postfix | `Services/Market/ColonyShares.cs`, `Services/TownSavings.cs` |
| `TransferableUtility.TransferAsOne` | postfix | `Services/TownGoods.cs` |
| `Utils.RequirementsStringBase` | postfix | `Services/ValleyTelescope.cs` |
| `WorldObjectSelectionUtility.HiddenBehindTerrainNow` | postfix | `Space/OrbitWatch.cs` |
| by name in TargetMethod (5 classes) | prefix, postfix | `Services/ClientStates/ClientWitnesses.cs` |
| by name in TargetMethod | postfix | `Services/TelescopeTies/TelescopeGravships.cs` |
| by name in TargetMethod (2 classes) | postfix | `Services/TelescopeTies/TelescopeRite.cs` |
| by name in TargetMethods | postfix | `Services/ClientStates/ClientWitnesses.cs` |

</details>

<details><summary><code>PhobosRadio.CombatExtended</code>: 1 patched method</summary>

| Patched method | Kinds | Where (in `src/PhobosRadio.CombatExtended/`) |
| --- | --- | --- |
| `Verb_LaunchProjectileCE.ShiftVecReportFor` | postfix | `RadarGunsCombatExtended.cs` |

</details>

<details><summary><code>PhobosRadio.DeadMansSwitch</code>: 1 patched method</summary>

| Patched method | Kinds | Where (in `src/PhobosRadio.DeadMansSwitch/`) |
| --- | --- | --- |
| `CompAlertEffector.CanFire` | postfix | `UplinkJamming.cs` |

</details>

<details><summary><code>PhobosRadio.Irbm</code>: 5 patched methods</summary>

| Patched method | Kinds | Where (in `src/PhobosRadio.Irbm/`) |
| --- | --- | --- |
| `RadarUtility.IsMissileDetected` | postfix | `IrbmRadar.cs` |
| `WorldObject_Missile.OnArrived` | prefix | `IrbmInterception.cs` |
| `WorldObject_Missile.PostAdd` | postfix | `IrbmInterception.cs` |
| `WorldObjectComp_Missile.CompTick` | prefix | `IrbmInterception.cs` |
| `WorldObjectComp_Missile.PostExposeData` | postfix | `IrbmInterception.cs` |

</details>
<!-- end generated -->

## The checks (run before every commit)

**Before every commit, run `python scripts/check-all.py` and chain the commit on its exit code**
(`python scripts/check-all.py && git commit ...`), as AGENTS.md requires. It is phobos-modkit's gate: it builds every project, runs
every rule-test project and the Python tests, and checks links, mod layout, text keys, vehicle schemas, the research tree, version
copies and changelogs, printing only what failed. Its steps are in `config/gate.json`, found by glob, so a new project is never left
out. **It builds first, and only then runs what reads the built DLLs** (28 Dec 2026). **A build, a C# test or a check of built files is
left out while nothing it reads has changed** (31 Dec 2026, [how](tools-and-code/session-coordination.md)); `--fresh` runs all. `--only` and `--skip` narrow it while iterating. The commands below are some of its steps, for running one alone:

```text
python scripts/check-doc-links.py
python scripts/check-mod-layout.py
python -m unittest discover -s tests
dotnet test tests/<Project>             each rule-test project whose rules you changed
python scripts/check-factory-patches.py (needs the installed game; for Factory Additions and its tie-ins)
python scripts/check-vehicle-schemas.py (offline; for the vehicle systems' systems and loadouts)
python scripts/check-upgrade-trees.py   (offline; our upgrade trees and their diagrams; show prints them, --write redraws)
python scripts/deploy.py --build --apply --all   (with RimWorld closed)
```

`check-factory-patches` and `deploy` are not part of the gate. **On GitHub** (`.github/workflows/checks.yml`) every push runs
the gate without the mod builds (`check-all.py --skip "build *"`), so every rule-test project and every check that needs no other
mod, and builds D'thorga Framework's core for 1.7. `check-factory-patches` and `deploy` need the installed
game and run only on a machine with RimWorld.

- **check-doc-links** finds relative Markdown links whose target file is missing. It does not check `#heading` fragments.
- **check-mod-layout** checks every `mods/<Mod>/` folder:
  - `About/About.xml` has the required fields (including an author and `supportedVersions`), a `packageId` of the form
    `PhobosDthorga.<ModName>`, and **Ludeon's EULA disclaimer word for word** in the description;
  - package IDs are unique, and `modVersion` is MAJOR.MINOR.PATCH;
  - a `README.md` and `CHANGELOG.md` exist;
  - every folder `LoadFolders.xml` names exists and is not empty;
  - no two folders in one version block hold a Defs or Patches file at the same path (the game would load only the one in the
    folder listed last);
  - no Keyed string uses a numbered placeholder such as `{0}`: name it, as in `{COUNT}`;
  - no build products (DLLs, `bin/`, `obj/`) are present.
- **check-factory-patches** reads the installed game, the active mods (ModsConfig.xml) and the Workshop folder, never writing to
  them, and checks D'thorga Factory Additions (or `--mod <Name>`) against them: no file is skipped for sharing a path with a
  later folder's file, every patch xpath matches one node, every Def name a ProcessDef uses exists, every hopper-only bill has an
  output cap within its product's stack limit, defined bills match the bills patched onto machines, every ParentName resolves,
  and every bench bill template names a machine, benches, research, sound and effect that exist. Paths as for deploy.py
  (`--game`, `--workshop`, `--config`, the environment variables or `.local/install-settings.json`). An offline check is not an
  in-game test.
- **The unit tests** (`tests/test_*.py`) exercise every script in `scripts/` and `scripts/art/` against synthetic folders.

### Other scripts

The scripts below are some of the tools. **The full set, the order to use them in and their gaps are in
[analysis-tooling.md](analysis-tooling.md)**; AGENTS.md says which one answers which question (saves, logs, Defs, code, Harmony
patches, start-up time, settings, crash dumps, `check-targets.py`, `cleanup.py`).

| Script | What it does | Flags |
| --- | --- | --- |
| `scripts/triage-log.py` | Summarises `Player.log` against `Player-prev.log`: messages grouped into signatures, one exception worded several ways shown together, the mods involved named, and notices for the save loaded and the log limit. Reads only; works while the game runs. Calls [phobos-modkit](https://github.com/phobos-dthorga/phobos-modkit)'s rimworld-log tool | `--show ID`, `--previous`, `--no-previous`, `--top`, `--levels`, `--json`, `--logs`, `--game`, `--workshop`, `--no-mods`, `--no-redact` |
| `scripts/workshop-research.py` | What players report about mods on the Workshop lately: `report <mods>` (update date, declared versions, recent comments, the uploader's last reply, the newest comments that mention problems), `versions` (active Workshop mods not declaring the game's version), `details`, `comments`, `sql`. Reads Steam's public pages only, paced 8 s apart for comments and cached for 24 hours. Calls [phobos-modkit](https://github.com/phobos-dthorga/phobos-modkit)'s rimworld-workshop tool | report name first, then mods by name, package ID or Workshop ID; `--max-age`, `--refresh`, `--offline`, `--days`, `--top`, `--json` |
| `scripts/query-defs.py` | Which active mods define and patch each Def, from an index of the installed game: `summary`, `who <defName>` (every definition, the one the game keeps, every patch naming it), `show` (XML and parents), `list`, `patches`, `mods`, `sql`. Indexes about 340 mods in about 8 s and rebuilds itself when the mod list, a Workshop item, the game or a local mod changes; reports then take about 0.3 s. Defs are shown as written, without other mods' patches. Calls [phobos-modkit](https://github.com/phobos-dthorga/phobos-modkit)'s rimworld-defs tool | report name first, then `--top`, `--json`, `--rebuild`, the report's filters (`--help` on each report) |
| `scripts/query-save.py` | Answers questions about a save from an index: `summary`, `pawns`, `hediffs`, `things`, `find <ID>`, `grid` (terrain, roofs, gas, fog, snow, pollution and deep resources per map, a text picture, or one cell), `world` (settlements, sites and caravans by faction; `--id` for one object's values, such as an aircraft's flight path), `components` (the game's, world's and maps' components, often mods' saved state, value by value), `diff <other save>` (with `--component` to compare one mod's state), `schema`, `sql`. The first question indexes a frozen copy of the save (about 2.5 s for 300 MB), deleted straight afterwards; later ones reuse the index until the save changes. Build its Rust indexer once with `--build-indexer`. Calls [phobos-modkit](https://github.com/phobos-dthorga/phobos-modkit)'s rimworld-save tool | report name first, then `--save`, `--top`, `--json`, the report's filters (`--help` on each report) |
| `scripts/refresh-mod-list.py` | Rewrites [the owner's mod list](owner-mod-list.md) from the game's files, reading only | `--online` (re-read the Vanilla Expanded collection), `--check` (report, write nothing), `--game`, `--workshop`, `--config`, `--doc` |
| `scripts/generate-art.py` | Runs a texture request through the local ComfyUI ([artwork direction](archive/image-routes-research.md#artwork-direction)) | `request_file`, `--only`, `--start`, `--comfy` |
| `scripts/art-run.py` | Generates, trains or runs an overnight art batch, stopping safely | `generate`, `train` or `night`, then `source`; `--stop-at`, `--only`, `--comfy`, `--min-free-gb`, `--also-stop-on`, `--near-copy-against`, `--dry-run` |
| `scripts/art/` | The review tools: contact sheets, sprite export, the review page, near-copy checks, model fetching | see each script's `--help` |

## Where things go

```text
mods/<Mod>/                 the mod exactly as players get it, minus built DLLs
  About/About.xml           identity, dependencies, supported versions, modVersion
  About/Preview.png         mod list and Workshop image
  About/PublishedFileId.txt written by the game at first upload; committed then
  LoadFolders.xml           which folders load on 1.7, and for optional mods
  Common/Defs, Patches, Languages, Textures, Sounds
  1.7/Assemblies/           built from src/ against the 1.7 reference, never committed
  Mods/<OtherMod>/          optional tie-in content, loaded only when that mod is active
  Mods/<OtherMod>/1.7/       a tie-in's own assembly
  README.md, CHANGELOG.md
src/<Project>/              C# source, building into mods/<Mod>/1.7/Assemblies/
workshop/<Mod>/             Workshop page drafts and release notes, once publishing starts
```

The `Mods/<OtherMod>/` folder name is a house convention, not a game rule. **Name every file in it after
the folder** (`Patches/MedicineGranulator_MedicinesPlus.xml`): files are keyed by their path inside a load
folder, so two `Patches/MedicineGranulator.xml` in different folders means only one loads.

A starting `LoadFolders.xml`:

```xml
<loadFolders>
  <v1.7>
    <li>/</li>
    <li>Common</li>
    <li>1.7</li>
    <li IfModActive="CETeam.CombatExtended">Mods/CombatExtended</li>
  </v1.7>
</loadFolders>
```

A tie-in with its own assembly lists both its content folder and its version folder
(`Mods/HarrierVtol` and `Mods/HarrierVtol/1.7`); `check-mod-layout` treats any folder whose last part is a game version
as a build-product folder that need not be committed.

Check each optional mod's real `packageId` in its `About.xml` before using it. Combat Extended's,
`CETeam.CombatExtended`, was read from its installed `About.xml` (Workshop item 2890901044) on 18 Oct 2026.

## The C# toolchain

**The same code builds to the same bytes** (19 Nov 2026). The .NET SDK stamps the git commit into an assembly's informational
version unless told not to (`IncludeSourceRevisionInInformationalVersion`), so every commit anywhere changed every rebuilt
assembly by about 100 bytes, and D'thorga Companion's Mods page read unchanged mods as changed (owner's report). It is off; the
install record (`InstallRecord.json`) keeps the commit instead. Checked: Water Tap built at two commits came out byte for byte the
same. An assembly still changes when its own code does, or when code it uses changes how it compiles.

**A Framework release no longer changes every mod built against it** (7 Dec 2026, the owner's choice). A reference records the
referenced assembly's version, so each D'thorga Framework release changed the bytes of the ~32 mods referencing it (21 bytes in a
Water Tap pair: the reference's version, and with it the module ID and the PE stamp), and the Companion offered unchanged mods for
reinstall. `Directory.Build.targets` now fixes every project's **assembly version at its first number** (`0.0.0.0` below 1.0) and
keeps the real version in the **file version** and the **informational version**. Code that wants a mod's version reads
`BuiltVersionRule.Of(assembly)` (D'thorga Framework's `Rules/`), never `GetName().Version`. Checked: Water Tap built before and
after a Framework version change came out byte for byte the same. Raising a first number (1.0) still changes every dependant once.

| | RimWorld 1.7 (the only version, owner, 8 Nov 2026) |
| --- | --- |
| Target | `net10.0` |
| Game references | `Krafs.Rimworld.Ref` 1.7.4998-unstable (matches the owner's game build) |
| Harmony | `Lib.Harmony` 3.0.0-rc.4, compile-time only |
| Output | `mods/<Mod>/1.7/Assemblies/` |
| Tools | .NET SDK 10 builds it; Visual Studio 2026 or Rider 2026 to edit |

The sources and dates are in the [RimWorld modding reference](rimworld-modding-reference.md#building-c-mods).
`Directory.Build.props` sets the shared options (the latest C# language version, nullable references, deterministic builds,
no git commit in the assembly's version, warnings as errors, no `.deps.json`, and no debug files, which must be set there for an unchanged
project not to be compiled again), and `Directory.Build.targets` everything that
depends on the target: `GameVersion` (1.7), the output folder
`mods/$(ModFolder)/$(TieInFolder)$(GameVersion)/Assemblies/` (set as `OutDir`, `TargetDir` and `TargetPath`, because the SDK
has already derived those from `OutputPath` by the time the file is imported), the Krafs reference, Harmony
3 when a project sets `UsesHarmony`, and the Workshop folders `VefAssemblies`, `DbhAssemblies`, `RimefellerAssemblies` and
`UsefulMarksAssemblies` (these mods ship 1.7 assemblies), `VfeFactoryAssemblies`, `VehicleFrameworkAssemblies` and `IrbmAssemblies` (each takes the
mod's 1.7 folder when it exists and its 1.6 folder only until then; Vehicle Framework shipped 1.7 on 14 Nov 2026, while VFE Factory
still shipped only 1.6, and the game loads that on 1.7; `IrbmAssemblies` is IRBM's 1.7 fork). Override any of them with `-p:Name=...` or an environment
variable, or `WorkshopRoot` for all of them.

A project file that references another mod (D'thorga Radio Framework's):

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <RootNamespace>Phobos.Radio</RootNamespace>
    <AssemblyName>PhobosRadio</AssemblyName>
    <ModFolder>PhobosRadioFramework</ModFolder>
    <Version>0.1.1</Version>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="PipeSystem">
      <HintPath>$(VefAssemblies)\PipeSystem.dll</HintPath>
      <Private>false</Private>
    </Reference>
  </ItemGroup>
</Project>
```

`Private=false` keeps `PipeSystem.dll` out of our `Assemblies` folder: players get it from VEF, and its
licence forbids us shipping a copy. Set `VefAssemblies` (as an environment variable or `-p:VefAssemblies=…`)
when VEF lives elsewhere. Harmony is not referenced until a feature needs a patch; `UsesHarmony` then adds it with
`ExcludeAssets="runtime"`, so `0Harmony.dll` stays out too. A medical mod references the framework instead:

```xml
<ItemGroup>
  <ProjectReference Include="../PhobosFramework/PhobosFramework.csproj" Private="false" />
</ItemGroup>
```

One project, one target, the conditions in `Directory.Build.targets`. A project
that patches adds `<UsesHarmony>true</UsesHarmony>`; a tie-in assembly adds `<TieInFolder>Mods/HarrierVtol/</TieInFolder>`.

**A mod with many projects can share what they repeat in `src/<ModFolder>.props`** (6 Dec 2026, D'thorga Patches first:
[the UI kit round](archive/ui-kit-2026-12-06.md)). `Directory.Build.targets` imports it last for every project naming that mod, so its
`<Version>` is theirs and they write none; D'thorga Patches' also compiles `src/Shared/PatchesPart.cs` into each of its 16 parts, the
package ID, log prefix and version every part reads. The release tool's catalogue lists the props file in place of the projects, and
`scripts/check-mod-layout.py` holds both to About.xml.
Harmony 3.0.0-rc.4 accepted every existing patch at build time; its nullable annotations are stricter than Harmony 2's, which
surfaced one unchecked dereference in Vehicle Patches.

## RimWorld 1.6, retired

From 18 Oct to 8 Nov 2026 every project also built `net472` against the 1.6 reference, with Harmony 2 and PolySharp (Sergio
Pedri's MIT source generator) for the C# features Unity's .NET Framework 4.7.2 libraries lack (`record`, `init`, `required`,
`[MemberNotNull]`). The owner retired 1.6 on 8 Nov 2026 and every mod dropped it on 8 Nov 2026. The git history before then has
the two-target setup, should it ever be wanted again.

## Building on Linux

The build needs only two packages: Krafs and Lib.Harmony. Because Krafs brings the whole reference set, the .NET 10 SDK compiles
every project on Linux with no Mono and no Windows targeting pack. **GitHub's `ubuntu-latest` runner
proves it on every push** for the projects that reference no other mod's assembly (the table above). Code is exercised in the game.

## Deploying to the game

`python scripts/deploy.py [--build] [--apply] <Mod>...` or `--all` installs mods. It:

- previews by default, and copies only with `--apply`;
- with `--all` takes every folder under `mods/` that has an `About/About.xml`; with `--build` first builds the named mods' projects
  and every project they reference, however deep (all of them with `--all`), in **one** `dotnet build` of a solution file written
  for the run, stopping before anything is copied if it fails (the owner's choice of 7 Dec 2026: every install had built all 37
  projects, one process each, whatever mod was named). **It skips the build when none of those projects' inputs is newer than its
  assembly** (the kit's `install_checks.build_states`, as the Companion's Mods page reads it), so an install right after a Build
  builds nothing. The check reads our source files' dates only: after another author's assembly we compile against changes, press
  Build, which always runs MSBuild. `--build-only` builds every project in one run, or the named mods' with their references;
- refuses while RimWorld is running, found by its process name (`RimWorld.exe` for 1.7 on Windows, `RimWorldWin64.exe` and
  `RimWorldWin.exe` for 1.6, and the Linux and Mac names);
- with `--apply`, first renames every named mod's installed folder aside and straight back, so a folder something holds open
  stops the whole run before **any** mod changes, and the refusal names any File Explorer window open inside it (otherwise it
  names the usual holders: a terminal or editor open in it, RimSort). **On 8 Nov 2026 an Explorer window open in
  `PhobosVehicles\Mods\TrainsOfTheRim\Defs` stopped every install at D'thorga Vehicles**, after earlier mods had updated and
  before D'thorga Water Tap; Windows reports an open folder as "Access is denied", not "in use";
- moves the previous install to `.local/deploy-backups/`, renaming it on the game's own drive first: Windows
  refuses that rename while the game holds any file in it open, so an unrecognised running game still stops it
  with nothing changed;
- copies `mods/<Mod>/` and its built assemblies into `<game>\Mods\<Mod>\`;
- **encodes each installed mod's textures to DDS with RimSort's todds** (13 Nov 2026), so RimSort's texture step is not needed for
  our mods: a fresh install replaces the mod folder and so wiped the DDS files RimSort had made, and the owner ran todds over every
  mod after each update. It uses RimSort's own "optimized" preset exactly (`-f BC1 -af BC7 -on -vf -fs -ss Textures -t -p <folder>`,
  read from RimSort's source, `app/utils/todds/wrapper.py` at commit c02f2b3; the vertical flip matters), only on the mods just
  deployed and only PNG files with `Textures` in their path. todds comes from `--todds`, `RIMSORT_TODDS`,
  `.local/install-settings.json` (key `toddsPath`) or RimSort's default install; without it, or if it fails, the mods still work
  from their PNG files and the run says so. `--no-dds` skips the step. **Confirmed working by the owner in their own install, 13 Nov 2026**.
  **It encodes only the pictures that changed** (the owner's choice of 7 Dec 2026, after about 54,000 encodes since 30 Nov): each
  `.dds` of the install being replaced is copied from its backup (never taken from it) where its `.png` is byte for byte unchanged,
  and dated now, so todds' `-on` leaves it alone; todds is not started at all when no picture needs it;
- never touches `ModsConfig.xml` or RimSort's lists or settings.

The game path comes from `--game`, the `RIMWORLD_PATH` environment variable, `.local/install-settings.json` (key
`rimworldPath`; `check-factory-patches` and `refresh-mod-list` also read `workshopPath` and `rimworldConfigPath` there, and
`triage-log` reads `rimworldLogsPath`, `query-save` reads `rimworldSavesPath` and `modkitCachePath`, and `query-defs` reads
`workshopPath`, `rimworldConfigPath` and `modkitCachePath`), or the default Steam path. **Until 30 Oct 2026 the script knew only 1.6's process name**: one deploy that day
began while the owner's 1.7 game ran and stopped at the first locked file, with the install intact; the rename
step and the 1.7 name come from that.

## Cleaning up

`python scripts/cleanup.py` lists what the tools, builds and tests leave behind, with each group's size and why it may go;
`--apply` deletes it (the owner runs that). It calls phobos-modkit's `cleanup` (since 1.8.0, 11 Nov 2026; its guide is
`docs/cleanup.md` in the submodule), which clears:

| What | Where | Rule |
| --- | --- | --- |
| Save indexes and other derived data | The shared tools' cache, under the temporary folder | An index whose save has been saved again or has gone; anything unchanged for 14 days (`--older-than`); never the Workshop cache |
| The shared tools' development build | `%LOCALAPPDATA%\phobos-modkit\target\debug` | Only the kit's own tests use it; the release programs stay; skipped while cargo runs (`--keep-build` to keep it) |
| Old install backups | `.local/deploy-backups` | The newest of each current mod stays; merged mods keep none |
| Test repositories | The temporary folder, `archive-test-*` | All |
| .NET build logs | The temporary folder, `Microsoft.NET.Workload_*.log` | Older than a day |
| RimWorld crash dumps | `%LOCALAPPDATA%\CrashDumps` | All but the newest |
| Git's file-watcher daemons | Running processes | Stopped; a global `core.fsmonitor` starts one in every repository, and git starts one again when needed |

The repository's own rules are in `config/cleanup.json`: **something new that a script or test leaves behind gets a rule
there**. It reports, never deletes, a folder a failed deploy left in the game folder. **Tests that make a git repository set `core.fsmonitor false` in it and delete it
with read-only handling** (`remove_tree` in `tests/test_archive_branch.py`): git's object files are read-only, and
`shutil.rmtree(..., ignore_errors=True)` left 400 repositories and 220 daemons behind before 8 Nov 2026.

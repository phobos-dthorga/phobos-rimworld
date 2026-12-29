# The D'thorga satellite kit: things in orbit for your mod

**D'thorga Framework puts things in a real orbit, and your mod can use it too**: a satellite, a beacon, a station or a
wreck circles the planet, or stands over one point of the equator, and shows on the world map over the ground beneath it. It works out
where it is from the clock instead of stepping it every tick, so it costs almost nothing. It needs no radio: D'thorga Radio Framework's satellites
are built on it, but the kit is the Framework's (also spelt dthorga). This guide follows the example mod
[`examples/DthorgaSatelliteExample`](../../examples/DthorgaSatelliteExample/README.md), a beacon launched from a pad of its own: copy
it, rename it, build it, and see it in the game. Every example below is taken word for word from its files. The design is
[docs/development/archive/satellite-kit.md](../development/archive/satellite-kit.md). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs D'thorga Framework 0.607.0 or later** (load it after the Framework) and a reference to `PhobosFramework.dll` with
  `Private=false`. **Never ship our DLL with your mod**: the example's project leaves it out already.
- **The kit's names are promised from Framework 0.608.0**: everything in the namespace `Phobos.Framework.Space` keeps its name and
  meaning, and anything we mark obsolete stays until the next version that raises the first number ([stability](stability.md)).
- **What a save holds must never change once you publish.** A thing in orbit is saved under its class's full name, so never rename or
  move the class. Its orbit is saved under the kit's own names (`SpaceSaveKeys.Kit`); a launcher's load is saved under its `saveKey`, so
  give yours a name of its own and keep it.
- **Code never tells kinds apart by name**: it reads a kind's fields (`heightMetres`, `geostationary`, `wear`). Give your own kind
  rather than reusing the Radio's.
- **A kind's parts are its world object's comps.** Another mod adds a part to your kind by patching that world object Def's `comps`
  list. A part ticks only if its comp does, and the kit's base already looks every 250 ticks: put your work there (`Look`), derive the
  part from `WorldObjectComp_PhobosSpacePart` (Framework 0.613.0), whose `Look` the base calls after its own, or read the base, rather than
  ticking a comp.
- **A launcher is loaded as fuel.** Its building needs a `CompProperties_Refuelable` that takes the payload items, with a capacity of 1
  and a consumption rate of 0. If the comp is missing, the game's config check says so. The kit notes which item a colonist loads.
- **Every launcher has a pad number, and may have a name** (Framework 0.842.0). `PadNumber`, `PadLabel` ("3", or "3 · Gamma") and the game's
  `IRenameable`; show `RenamePadButton()` among your buttons to let the player name it. A new launcher takes the lowest number no other on
  its map holds, and keeps it. They are saved under `numberSaveKey` and `nameSaveKey`. To have the number drawn over it while a launcher is
  selected, give its Def `<drawGUIOverlay>true</drawGUIOverlay>`.
- **Ask `SpacePlans.Matches(launcher, item, fitted)`** whether a launcher holds the package a plan wants, and `SpacePlans.Fit` for what
  differs (Framework 0.842.0). A planned launch keeps the parts in `fitted`: **null is unknown** and any package of the item will do; **an empty
  list is nothing fitted**, and only that will do. Never fill a null in.
- **What is fitted to a payload goes up with it** (Framework 0.617.0). Give the payload item `CompProperties_PhobosBuildingUpgrades` and
  write `PhobosBuildingUpgradeDef`s naming it ([building upgrades](../framework-modding.md#building-upgrades)): a constructor fits them while
  the item lies on a home of the player's. The launcher notes them as the item is loaded (saved under its `fittedSaveKey`), and the thing in
  orbit keeps their Def names: its parts ask `Has(def)`, or read `Fitted`. A mod launching another way calls `Fit` before `Launch`. The
  launcher learns them from any comp on the item that is an `IPhobosFittedParts`, as the upgrades comp is.
  The Radio's recon satellite carries its payloads this way.
- **Launch with `Orbit.Launch`** from anywhere, or `CompPhobosLauncher.Launch` from a building. Inside a class derived from the kit's
  base, whose `Orbit` property shares the name, write `Phobos.Framework.Space.Orbit.Launch`.
- **Cost**: the base does a modulo a tick, and every 250 ticks a few multiplications and a short walk to the tile beneath it. Its place
  is never stepped tick by tick. Keep `Look` cheap: it runs for every thing in orbit.
- **It ages only if its kind has `wear`**: the battery wears, a worn one may die, and a dead one may rarely come back in sunlight only.
  Your letters go in `OnDied`, `OnRevived` and `OnWornInShadow`; a setting of yours can stop it by overriding `Ages`.
- **Launch control is the Radio's** (it replaced the satellite planner in Radio 0.538.0). Without the Radio your things still orbit. With it, they show on its globe in
  their kind's `plannerColour`; to show in its timeline and launch times too, a thing gives a `Sky` (the figures its passes are worked
  out by).

## The pieces

All in the namespace `Phobos.Framework.Space`.

| Piece | What it is for |
| --- | --- |
| `PhobosSpaceKindDef` | A kind of thing in orbit, in XML: its world object, `heightMetres`, `geostationary`, `wear`, `plannerColour`, `iconPath`, and its mark: `markShape` (Round, Square, Diamond, Triangle or Hexagon), `markBar` (a bar under the shape) and `markLetter` (one letter, which translators may change). A kind that names none takes the next free shape and the first letter of its label that is like no other (Framework 0.873.0) |
| `PhobosSpaceWear` | How a kind ages: battery wear a day, the worn share, how often a worn one dies and a dead one comes back |
| `WorldObject_PhobosSpaceThing` | The base for anything in orbit: give `HeightMetres` and `LapTicks` (or a kind), work in `Look`, and its place, ageing and save are done |
| `WorldObjectComp_PhobosSpacePart` | A part of a kind (a comp on its world object) whose `Look` the base calls each look, after its own: the Radio's recon camera is one |
| `SpaceSaveKeys` | The names an orbit is saved under: `Kit` for anything new; a mod whose saves already hold others gives those |
| `PhobosSpacePayload` | A mod extension on an item: the kind it becomes in orbit |
| `Orbit.Launch` | Makes a kind's world object, sets it up, launches it over a tile heading one way (or into its geostationary slot), and adds it |
| `CompProperties_PhobosLauncher`, `CompPhobosLauncher` | The launcher part for a building: notes the item loaded, says why it cannot launch (`LaunchBlock`, `Refusal`), and launches; its pad number and name (`PadLabel`) |
| `SpacePlans`, `PackageFit` | Whether a launcher holds exactly the item and parts a plan wants |
| `SpaceUsers`, `SpaceUser` | A register of who uses a thing in orbit, from every mod's source, the strongest first |
| `SpaceNeeds`, `SpaceNeed` | A need a place may have of what is in orbit (the Radio registers talk and data); a label shows it under each place in launch control's What for step |
| `SpaceWindows`, `LaunchWindow` | When a launch would serve a place's need soonest, and which heading serves it best. `SpaceWindowSearch` finds the same answers a little each frame, for a window that shows them (Framework 0.844.0, [promised](stability.md) from 0.847.0) |
| `SpaceTrial` | A thing not yet launched, tried in launch control |
| `SpaceCover`, `SpaceGlobe` | A place's cover over a day; every mod's things on launch control's globe. From Framework 0.851.0 `SpaceGlobe.Draw` also takes a list of `SpaceGlobeLook`: only those things, each in its colour, with or without its track and footprint |
| `OrbitFilterRule` | Which things in orbit a filter shows, faint or whole: the game-free rule under launch control's filter (Framework 0.851.0) |
| `SpacePlannedPlace` | A place watched, saved under the names a mod gives |
| `SpacePlannedLaunch`, `WorldComponent_PhobosSpacePlans` | **Obsolete** from Framework 0.846.0: a planned launch is a mission ([below](#a-planned-launch)) |
| `SatelliteOrbitRule`, `SatelliteLifeRule`, `LaunchWindowRule`, `SkyPass` | The game-free sums under them, which you may call too |

## 1. Copy the example

Copy the whole `DthorgaSatelliteExample` folder into the game's `Mods` folder and change its `packageId`, name and author first.

<!-- from examples/DthorgaSatelliteExample/About/About.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<!--
  A template for your own mod's things in orbit, on the satellite kit of D'thorga Framework (also spelt dthorga). Copy the whole DthorgaSatelliteExample folder, then change the
  packageId, name and author below before anything else: the packageId is your mod's identity, and saves and other mods' load orders hold it, so choose it once. See README.md beside this folder.
-->
<ModMetaData>
  <!-- Change this first: YourName.YourModName, letters and dots only. Never change it once you have published. -->
  <packageId>YourName.DthorgaSatelliteExample</packageId>
  <name>D'thorga satellite kit example (rename me)</name>
  <author>Your name</author>
  <modVersion>0.1.0</modVersion>
  <description>An example mod that puts a beacon in orbit with the satellite kit of D'thorga Framework (also spelt dthorga), to copy and rename. It needs no radio.

- An orbital beacon, made at a machining table.
- A beacon pad that colonists load with it, and a button that launches it.
- In orbit it circles the planet in a real orbit, and when selected marks the ground beneath it on the world map.

Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.</description>
  <supportedVersions>
    <li>1.7</li>
  </supportedVersions>
  <!-- D'thorga Framework brings Harmony as its own dependency. -->
  <modDependencies>
    <li>
      <packageId>PhobosDthorga.Framework</packageId>
      <displayName>D'thorga Framework</displayName>
      <downloadUrl>https://github.com/phobos-dthorga/phobos-rimworld</downloadUrl>
    </li>
  </modDependencies>
  <loadAfter>
    <li>Ludeon.RimWorld</li>
    <li>PhobosDthorga.Framework</li>
  </loadAfter>
</ModMetaData>
```

## 2. The project

It builds against the Framework's assembly without shipping it.

<!-- from examples/DthorgaSatelliteExample/Source/DthorgaSatelliteExample.csproj -->

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <!-- The example's code, against D'thorga Framework. Build with "dotnet build"; the assembly lands in 1.7/Assemblies, where the game looks for it. -->
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <AssemblyName>DthorgaSatelliteExample</AssemblyName>
    <RootNamespace>DthorgaSatelliteExample</RootNamespace>
    <OutputPath>../1.7/Assemblies/</OutputPath>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <!-- The folder that holds the Framework. In your own copy set it to the game's Mods folder, or pass -p:DthorgaMods=... -->
    <DthorgaMods Condition="'$(DthorgaMods)' == ''">../../../mods</DthorgaMods>
  </PropertyGroup>
  <ItemGroup>
    <!-- Never shipped with your mod: it comes from the Framework. -->
    <Reference Include="PhobosFramework" HintPath="$(DthorgaMods)/PhobosFramework/1.7/Assemblies/PhobosFramework.dll" Private="false" />
    <!-- The game's own reference assemblies. Inside this repository the shared build files bring them. -->
    <PackageReference Include="Krafs.Rimworld.Ref" Version="1.7.4998-unstable" Condition="'$(GameVersion)' == ''" />
  </ItemGroup>
</Project>
```

## 3. The beacon and its pad

The item's payload extension names the kind it becomes in orbit. The pad takes it as fuel, and its launcher part is the example's own,
derived from the kit's, with the way the beacon heads and the name its load is saved under.

<!-- from examples/DthorgaSatelliteExample/Defs/Beacon.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- The beacon as an item: made at a machining table, then loaded into a beacon pad as its fuel. Its payload extension names the kind it
       becomes in orbit. -->
  <ThingDef ParentName="ResourceBase">
    <defName>DthorgaSatelliteExample_Beacon</defName>
    <label>orbital beacon</label>
    <description>A small beacon to put in orbit from a beacon pad. Up there it circles the planet, and marks the ground beneath it on the world map.</description>
    <graphicData>
      <texPath>Things/Item/Special/AIPersonaCore</texPath>
      <graphicClass>Graphic_Single</graphicClass>
    </graphicData>
    <stackLimit>5</stackLimit>
    <statBases>
      <MaxHitPoints>80</MaxHitPoints>
      <MarketValue>400</MarketValue>
      <Mass>5</Mass>
      <WorkToMake>3000</WorkToMake>
    </statBases>
    <costList>
      <Steel>30</Steel>
      <ComponentIndustrial>2</ComponentIndustrial>
    </costList>
    <recipeMaker>
      <workSpeedStat>GeneralLaborSpeed</workSpeedStat>
      <workSkill>Crafting</workSkill>
      <recipeUsers>
        <li>TableMachining</li>
      </recipeUsers>
    </recipeMaker>
    <thingCategories>
      <li>Manufactured</li>
    </thingCategories>
    <modExtensions>
      <li Class="Phobos.Framework.Space.PhobosSpacePayload">
        <kind>DthorgaSatelliteExample_BeaconKind</kind>
      </li>
    </modExtensions>
  </ThingDef>

  <!-- The pad it launches from. The beacon is its fuel, so colonists haul one in as they refuel anything; the kit's launcher part (here the
       example's own, derived from it) notes the item and launches it. It needs open sky above it. -->
  <ThingDef ParentName="BuildingBase">
    <defName>DthorgaSatelliteExample_Pad</defName>
    <label>beacon pad</label>
    <description>A small pad that launches an orbital beacon. Colonists load a beacon into it; then launch it from the pad's button. It needs open sky above it.</description>
    <graphicData>
      <texPath>Things/Building/Misc/PodLauncher</texPath>
      <graphicClass>Graphic_Multi</graphicClass>
      <drawSize>(2,3)</drawSize>
    </graphicData>
    <size>(1,2)</size>
    <altitudeLayer>Building</altitudeLayer>
    <passability>Impassable</passability>
    <fillPercent>0.5</fillPercent>
    <designationCategory>Misc</designationCategory>
    <statBases>
      <MaxHitPoints>200</MaxHitPoints>
      <WorkToBuild>2000</WorkToBuild>
      <Flammability>0</Flammability>
    </statBases>
    <costList>
      <Steel>80</Steel>
      <ComponentIndustrial>2</ComponentIndustrial>
    </costList>
    <comps>
      <li Class="CompProperties_Refuelable">
        <fuelLabel>Beacon</fuelLabel>
        <fuelGizmoLabel>Beacon loaded</fuelGizmoLabel>
        <fuelFilter>
          <thingDefs>
            <li>DthorgaSatelliteExample_Beacon</li>
          </thingDefs>
        </fuelFilter>
        <fuelCapacity>1</fuelCapacity>
        <initialFuelPercent>0</initialFuelPercent>
        <autoRefuelPercent>1</autoRefuelPercent>
        <fuelConsumptionRate>0</fuelConsumptionRate>
        <consumeFuelOnlyWhenUsed>true</consumeFuelOnlyWhenUsed>
        <showAllowAutoRefuelToggle>true</showAllowAutoRefuelToggle>
      </li>
      <li Class="DthorgaSatelliteExample.CompProperties_BeaconPad">
        <defaultPayload>DthorgaSatelliteExample_Beacon</defaultPayload>
        <headingDegrees>45</headingDegrees>
      </li>
    </comps>
  </ThingDef>
</Defs>
```

## 4. The kind and its world object

The kind says how high it flies and how the planner draws it. Its world object's class is the example's own, and its one part is a comp.

<!-- from examples/DthorgaSatelliteExample/Defs/Orbit.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<Defs>
  <!-- The beacon's kind in orbit: what goes up (its world object), how high, and how the planner draws it. No wear, so it never ages. -->
  <Phobos.Framework.Space.PhobosSpaceKindDef>
    <defName>DthorgaSatelliteExample_BeaconKind</defName>
    <label>orbital beacon</label>
    <description>A small beacon in a low orbit, 500 km up.</description>
    <worldObject>DthorgaSatelliteExample_BeaconInOrbit</worldObject>
    <heightMetres>500000</heightMetres>
    <plannerColour>(1, 0.85, 0.3)</plannerColour>
    <iconPath>Things/Item/Special/AIPersonaCore</iconPath>
  </Phobos.Framework.Space.PhobosSpaceKindDef>

  <!-- The beacon in orbit, on the world map. Its class derives from the kit's base; its one part, a comp, marks the ground beneath it. -->
  <WorldObjectDef>
    <defName>DthorgaSatelliteExample_BeaconInOrbit</defName>
    <label>orbital beacon</label>
    <description>An orbital beacon circling the planet. Select it to see the ground beneath it marked.</description>
    <worldObjectClass>DthorgaSatelliteExample.WorldObject_Beacon</worldObjectClass>
    <texture>World/WorldObjects/TravelingTransportPods</texture>
    <expandingIcon>true</expandingIcon>
    <expandingIconTexture>World/WorldObjects/Expanding/TravelingTransportPods</expandingIconTexture>
    <expandingIconPriority>70</expandingIconPriority>
    <canHaveFaction>false</canHaveFaction>
    <useDynamicDrawer>true</useDynamicDrawer>
    <comps>
      <li Class="DthorgaSatelliteExample.WorldObjectCompProperties_BeaconMark">
        <ringTiles>2</ringTiles>
      </li>
    </comps>
  </WorldObjectDef>
</Defs>
```

## 5. The beacon in orbit

Derived from the kit's base, it gives only its kind, its height and its lap; the base does the rest.

<!-- from examples/DthorgaSatelliteExample/Source/WorldObject_Beacon.cs -->

```csharp
using System;
using Phobos.Framework.Space;
using RimWorld;
using Verse;

namespace DthorgaSatelliteExample;

/// <summary>
/// The beacon in orbit: a thing in a real orbit, on the satellite kit's base. The base keeps the orbit, works out where it is from the clock,
/// walks it to the tile beneath it every 250 ticks, and saves it under the kit's own names. This class gives only its kind, height and lap.
/// </summary>
public class WorldObject_Beacon : WorldObject_PhobosSpaceThing
{
    // The planet's radius and its gravity (GM), taken as Earth's: an approximation.
    const double PlanetRadiusMetres = 6_371_000, PlanetGm = 3.986e14;

    static int lapTicks;

    /// <summary>Its kind, which says how high it flies and how the planner draws it.</summary>
    public override PhobosSpaceKindDef? Kind => BeaconDefOf.DthorgaSatelliteExample_BeaconKind;

    /// <summary>Its height above the ground: its kind's.</summary>
    public override double HeightMetres => Kind!.heightMetres;

    /// <summary>One lap round the planet, in ticks, by Kepler's third law: at 500 km about 95 minutes, about 3,950 ticks (2,500 an hour).</summary>
    public override int LapTicks => lapTicks > 0 ? lapTicks : lapTicks = Math.Max(1, (int)Math.Round(
        2 * Math.PI * Math.Sqrt(Math.Pow(PlanetRadiusMetres + HeightMetres, 3) / PlanetGm) / 3600 * GenDate.TicksPerHour));
}

/// <summary>The example's Defs that its code names.</summary>
[DefOf]
public static class BeaconDefOf
{
    public static PhobosSpaceKindDef DthorgaSatelliteExample_BeaconKind = null!;

    static BeaconDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BeaconDefOf));
}
```

## 6. Its part

A comp on the world object. It reads the tile the base keeps it over, and saves nothing.

<!-- from examples/DthorgaSatelliteExample/Source/WorldObjectComp_BeaconMark.cs -->

```csharp
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace DthorgaSatelliteExample;

/// <summary>The beacon's one part: how wide a ring it marks round the ground beneath it.</summary>
public class WorldObjectCompProperties_BeaconMark : WorldObjectCompProperties
{
    /// <summary>The ring's radius, in tiles.</summary>
    public int ringTiles = 2;

    public WorldObjectCompProperties_BeaconMark() => compClass = typeof(WorldObjectComp_BeaconMark);
}

/// <summary>
/// The beacon's one part, a comp on its world object: it marks the ground beneath it while the beacon is selected, and names it. It saves
/// nothing and does nothing each tick: the kit's base keeps the beacon over the tile beneath it, and this reads that tile.
/// </summary>
public class WorldObjectComp_BeaconMark : WorldObjectComp
{
    public WorldObjectCompProperties_BeaconMark Props => (WorldObjectCompProperties_BeaconMark)props;

    public override string CompInspectStringExtra() =>
        "DthorgaSatelliteExample_Beneath".Translate(Find.WorldGrid[parent.Tile].PrimaryBiome.LabelCap.Named("GROUND")).Resolve();

    public override void PostDrawExtraSelectionOverlays() => GenDraw.DrawWorldRadiusRing(parent.Tile, Props.ringTiles);
}
```

## 7. The pad's button

The kit's launcher part says why it cannot launch and does the launch; the button only shows it.

<!-- from examples/DthorgaSatelliteExample/Source/CompBeaconPad.cs -->

```csharp
using System.Collections.Generic;
using Phobos.Framework.Space;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DthorgaSatelliteExample;

/// <summary>The pad's launcher part: the kit's, with which way the beacon heads and the name its load is saved under.</summary>
public class CompProperties_BeaconPad : CompProperties_PhobosLauncher
{
    /// <summary>Which way the beacon heads at launch, in degrees from north towards east.</summary>
    public float headingDegrees = 45f;

    public CompProperties_BeaconPad()
    {
        compClass = typeof(CompBeaconPad);
        saveKey = "DthorgaSatelliteExample_PadLoaded";
    }
}

/// <summary>
/// The pad's Launch button. The kit's launcher part does the work: it says why it cannot launch, spends the beacon, and puts it in orbit
/// over the pad's tile.
/// </summary>
[StaticConstructorOnStartup]
public class CompBeaconPad : CompPhobosLauncher
{
    static readonly Texture2D LaunchIcon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchShip");

    CompProperties_BeaconPad PadProps => (CompProperties_BeaconPad)props;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var launch = new Command_Action
        {
            defaultLabel = "DthorgaSatelliteExample_Launch".Translate(),
            defaultDesc = "DthorgaSatelliteExample_LaunchDesc".Translate(),
            icon = LaunchIcon,
            action = LaunchNow,
        };
        if (Refusal() is { } why) launch.Disable(why);
        yield return launch;
    }

    void LaunchNow()
    {
        if (Launch<WorldObject_Beacon>(PadProps.headingDegrees * Mathf.Deg2Rad) is not { } beacon) return;
        Messages.Message("DthorgaSatelliteExample_Launched".Translate(beacon.Label.Named("BEACON")).Resolve(), new GlobalTargetInfo(beacon),
            MessageTypeDefOf.PositiveEvent);
    }
}
```

## 8. Its words

<!-- from examples/DthorgaSatelliteExample/Languages/English/Keyed/DthorgaSatelliteExample.xml -->

```xml
<?xml version="1.0" encoding="utf-8"?>
<LanguageData>
  <DthorgaSatelliteExample_Launch>Launch beacon</DthorgaSatelliteExample_Launch>
  <DthorgaSatelliteExample_LaunchDesc>Launch the loaded beacon into a low orbit. It heads north-east, and circles the planet from then on.</DthorgaSatelliteExample_LaunchDesc>
  <DthorgaSatelliteExample_Launched>The {BEACON} is in orbit.</DthorgaSatelliteExample_Launched>
  <DthorgaSatelliteExample_Beneath>Over {GROUND} now.</DthorgaSatelliteExample_Beneath>
</LanguageData>
```

## What else is open

- **A geostationary kind**: set `geostationary` and a `heightMetres` of 35,786 km, and launch with a slot (`slotDegrees`, degrees east
  of the launch tile) instead of a heading.
- **Ageing**: give your kind a `wear` element; its defaults are the Radio's figures, authored after AO-7's story.
- **Who uses it**: `SpaceUsers.Register(source)` adds a source that lists, for a thing in orbit, its users (`SpaceUser`: the place's label, whether it
  is one of the player's homes, and how well it is served); `SpaceUsers.Of(thing)` gives every source's users, kept for one look.
- **A need**: `SpaceNeeds.Register(key, serves, label)` says which things in orbit serve it; with the Radio loaded, launch control's What for
  step then lists your need's hours a day and longest gap for each place it watches, and `SpaceWindows` finds launch windows for it.
- **Places of your own to watch**: derive from `SpacePlannedPlace`, giving it the names it saves under (`SpacePlaceKeys`).

## A planned launch

**Promised from Framework 0.847.0** on [the stability page](stability.md), the version launch control's screen first uses them in
(from Framework 0.846.0). They are in `Phobos.Framework.Launch`.

- **Plan one**: make a `PhobosOrbitMission` with its `kind` (`PhobosMissionKindDefOf.PhobosMission_Orbit`), its `item` and `fitted` parts
  (null: any parts; an empty list: none), its `home` or `hull`, its `tick` and its heading or slot, and give it to
  `WorldComponent_PhobosMissions.Add`. It names a place, and any launcher there that holds the item serves it; `Pin` keeps it to one.
- **Your launcher is a launch point already** if it is a `CompPhobosLauncher`. Override `LaunchFor` where your launch does more than the kit's.
  Anything else that launches gives `IPhobosLaunchPoint` and adds itself with `LaunchPoints.Add` as it spawns, and `Remove` as it goes.
- **What it holds can be taken out again** (Framework 0.871.0): the kit's launcher sets its load down beside it, and `TakeOutButton` makes the
  button, with your words. A launch point of your own says `CanTakeOut` and does it in `TakeOut`; launch control then offers it too. Parts
  fitted to the item go back on through `IPhobosFittedParts.PutBack`; a comp that does not answer it leaves them off.
- **A `CompPhobosLaunchPropellant` brings its own Unload fuel button** (Framework 0.871.0), with nothing to write.
- **A kind of mission of your own**: a `PhobosMissionKindDef` in XML and a class deriving from `MissionWorker`. From Framework 0.850.0 it may
  also say its least hold (`LeastHoldHours`), what must happen first at its time (`AtTime`), when it can never go any more (`Ended`), and
  its own letter and message (`LetterText`, `HoldBeginsText`).
- **Steps of its own in launch control** (Framework 0.873.0): a worker that answers `OffersPlanning` with true stands beside Satellite and
  Strike, and `NewPlanning` gives a class of yours deriving from `MissionPlanning`. You must give three things: `Loads`, what can go;
  `WhereAnswer`, where it is to go in a few words, or null until that is chosen; and `DrawWhere`, the third step. The list of loads, the home,
  the time, the wait and Plan it are drawn for you. Give `Sentence`, `KeyEntries`, `WhyNot`, `Turn` (the left and right arrows), `Fill` (what only your
  mission holds) or `DrawOnGlobe` where the default does not say enough. Change your own fields through `Change`, or the screen keeps its old
  words. `WhyNoPlanning` greys the choice with a reason, and `Line` is a planned one's line. **Not promised yet**: nobody has used it.
- **A strike** (Framework 0.850.0) is a `PhobosStrikeMission`: plan one with `MissionWorker_Strike.Plan`. It goes only from an
  `IPhobosStrikePoint`, a launch point with a panel for its keys, and only as they are turned. From Framework 0.852.0 it may go from a hull too:
  `IPhobosCrewedStrikePoint` is a strike point whose crew is aboard, and `Plan` has a version that takes the hull. Several at one time go in the
  order `MissionWorker.OrderAtOnce` gives, lowest first: decoys before warheads.
- **A hull with a page of its own** (Framework 0.852.0, not promised yet) gives `IPhobosLaunchBoat`: its lamps, patrol box, sealed order and
  what its noise gave away. `PatrolBoxes.PlaceOf` says where its plans are worked from, and `LaunchPoints.ControlButton` makes the button that opens
  launch control, or is null without a screen for it.
- **Moving off the older plans**: `SpacePlannedLaunch` and `WorldComponent_PhobosSpacePlans<TLaunch, TPlace>` are obsolete and go with the
  next version that raises the first number. `WorldComponent_PhobosMissions.CarryOver` takes over a saved launch of yours.

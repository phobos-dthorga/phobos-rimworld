# Ships in a dock: a ship of yours, built in stages

**D'thorga Framework (also spelt dthorga) can build your ship stage by stage in a dry dock**: the player presses a button on the dock's
gate, builders bring each stage's goods and work on it together, and at the end the dock is flooded and the ship sails out. The strategic
submarine is built this way. **It needs no code.** You can also bring a dock of your own, of any size.

This guide follows the example mod [`examples/DthorgaShipExample`](../../examples/DthorgaShipExample/README.md), a small barge and a small
dock. Every marked example is taken word for word from its files. The design is
[docs/development/archive/strategic-submarine-yard.md](../development/archive/strategic-submarine-yard.md), Part seven.
[Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs Vehicle Framework, D'thorga Framework 0.945.1 or later, and D'thorga Vehicles 0.182.0 or later**, loaded before it.
  D'thorga Vehicles has the dock, its floor and its water.
- **It takes three Defs**: the ship, its blueprint, and the frame it is built as. The ship names the frame.
- **The ship and its frame must be the same size**, beam first, then length.
- **Take the blueprint off the build menu.** Vehicle Framework puts it there unless you write `<designationCategory Inherit="False" />`.
- **A frame builds one ship.** A second ship that inherits from the first inherits the extension too: give it
  `<modExtensions Inherit="False">` with a frame of its own, or nothing.
- **A gate that takes ours as its parent writes `<comps Inherit="False">` and `<modExtensions Inherit="False">`.** Otherwise the game keeps our
  figures beside yours, and only ours are read.
- **Every stage needs at least one good in its `cost`**, even if a [parts bill](#parts-by-role) brings the rest.
- **One hull lies in a dock at a time**, right behind the gate, however long the dock is.
- **Mistakes are named in the log at every start**, with dev mode on or off: search it for `Config error in` and your Def's name. A ship that
  would go wrong is left off the gate's buttons until its Def is put right.
- **Saves hold your Defs' names** and count stages by their place in the list. After you publish, never rename a Def, and add new stages only
  at the end.
- **These names are not promised yet.** They will be on [the stability page](stability.md) once the strategic submarine is public.

## The frame

**What stands in the dock while the ship is built.** `PhobosStagedFrameBase` gives it everything that is the same for every frame.

<!-- from examples/DthorgaShipExample/Defs/BargeFrame.xml -->
```xml
  <ThingDef ParentName="PhobosStagedFrameBase">
    <!-- Rename the prefix to your own. Saves hold this name. -->
    <defName>DthorgaShipExample_BargeFrame</defName>
...
    <size>(3, 7)</size>
    <graphicData>
      <drawSize>(3, 7)</drawSize>
    </graphicData>
...
    <modExtensions>
      <li Class="Phobos.Framework.Buildings.PhobosStagedBuildExtension">
        <!-- One builder for each two cells of its length, and never more than four at once. -->
        <cellsPerHand>2</cellsPerHand>
        <mostHands>4</mostHands>
        <stages>
          <li>
            <label>keel and frames</label>
            <!-- Days of work for one builder at ordinary speed, working half of each day. -->
            <personDays>0.5</personDays>
            <skill>4</skill>
            <hitPoints>200</hitPoints>
            <cost>
              <Steel>60</Steel>
            </cost>
```

`Phobos.Framework.Buildings.PhobosStagedBuildExtension`:

| Field | What it does |
| --- | --- |
| `stages` | The stages, in order. At least one |
| `cellsPerHand` | One builder at once for each this many cells of length (4), and no fewer than four |
| `mostHands` | Never more builders than this (12), even below four |
| `workScale` | A factor on every stage's work, for a setting of yours to write from code (1) |
| `color` | The colour of the game's frame look (white) |
| `becomes` | What the frame turns into. **Leave it out for a ship**: it is the ship that names it. For a building of yours, name the building |
| `stagesAfter` | Stages still to do once it has turned into that. **Leave it out for a ship**: it is counted |

Each stage:

| Field | What it does |
| --- | --- |
| `label` | Its name, as the player reads it |
| `cost` | The goods it takes, brought before its work begins |
| `otherCost` | What it takes in place of `cost` when built its other way (Framework 0.1045.0). The player chooses with a button, until work on the stage begins |
| `personDays` | Its work, in days of one ordinary builder who works half of each day (6) |
| `skill` | The Construction skill its builders need (0) |
| `heavy` | `true` where a great piece is set in this stage. With a crane that reaches the site it takes its written work; without one, two and a half times that and 60 wood (false) |
| `heavyForNew` | As `heavy`, but only for a build begun after you add it, and only where a crane can be built (false; Framework 0.1054.0) |
| `hitPoints` | How hard it is to undo (500). A hit takes work off the stage under way, never off a finished one |
| `welded` | `false` for a stage of brick, stone or timber: its builders then show no arc or sparks (true; Framework 0.1051.0) |
| `graphicData` | The stage's picture, in place of the game's frame look, until a later stage's. It grows as the stage is worked, a ring for each 3 cells of its length, from its foot to its top (Framework 0.1051.0), so draw all stages at one `drawSize`. A `Graphic_Multi` comes whole at the end. **The last stage's is never seen**: the frame has turned into the ship by then |

`picture` and `makes` are for places on the world map. Leave them out.

**A frame needs no dock.** Give one a `designationCategory` and `becomes`, and it is a building built in stages anywhere, such as a power station.

## A part too heavy to carry

**One person carries anything the game calls an item, whatever it weighs.** A part with the parent `PhobosHeavyPartBase` (Framework 0.1043.0) is different: four haulers or more
roll it together, to a place you choose, onto a vehicle, or by themselves to a build in stages whose `cost` names it.

```xml
<ThingDef ParentName="PhobosHeavyPartBase">
  <defName>YourMod_BoilerDrum</defName>
  <label>boiler drum</label>
  <description>A drum of riveted plate, too heavy for one person to lift.</description>
  <graphicData>
    <texPath>YourMod/BoilerDrum</texPath>
    <graphicClass>Graphic_Single</graphicClass>
    <drawSize>(2, 2)</drawSize>
  </graphicData>
  <techLevel>Industrial</techLevel>
  <statBases>
    <Mass>1800</Mass>
    <MarketValue>900</MarketValue>
  </statBases>
</ThingDef>
```

- **Give it no `thingCategories`, and never make it haulable**: either would let one person carry it off. The log says so at every start if you do.
- **It takes up one cell**, however large it is drawn.
- **Its gang and pace** are fields of `Phobos.Framework.Buildings.CompProperties_PhobosHeavyPart`: `gang` (4), `mostHands` (8) and `ticksPerCell` (180).
- **Made at a bench**, it is left beside the bench. Bought from a caravan, it is set down beside the trader.
- **Pressed from a billet by D'thorga Chemistry's press**: a recipe with `PhobosChemistry_ForgingPress` in its `recipeUsers`. The product cools in the pit by its weight.
- **A part that wears more slowly when forged** has the comp `Phobos.Framework.Items.CompProperties_PhobosForged` (0.1045.0). The press marks it; one from any other bench is ordinary.
- **A crane of your own** is a building whose class or comp implements `IPhobosHeavyCrane` and is entered in `MapRegistry<IPhobosHeavyCrane>`. Ours is `Phobos.Framework.Plants.CompProperties_PhobosGantryCrane` (0.1054.0), on D'thorga Chemistry's post.

## The ship

**An ordinary Vehicle Framework boat with one addition**, and a second if some work is left for when it is a vehicle.

<!-- from examples/DthorgaShipExample/Defs/Barge.xml -->
```xml
    <modExtensions>
      <!-- 1. Built in a dock, as this frame. Without a docks list, at any dock that takes a hull of this size. -->
      <li Class="Phobos.VehicleSystems.PhobosDockBuiltExtension">
        <frame>DthorgaShipExample_BargeFrame</frame>
      </li>
    </modExtensions>
...
      <!-- 2. The stages left once it is a vehicle. The dock can't be flooded until they are done. Leave the comp out if your frame's stages are all. -->
      <li Class="Phobos.VehicleSystems.CompProperties_PhobosHullYard">
        <cellsPerHand>2</cellsPerHand>
        <mostHands>4</mostHands>
        <!-- 0 for any ship that can't dive: sea trials are a submarine's. -->
        <trialSealedHours>0</trialSealedHours>
        <stages>
```

`Phobos.VehicleSystems.PhobosDockBuiltExtension`:

| Field | What it does |
| --- | --- |
| `frame` | The frame it is built as |
| `docks` | The dock gates it may be built at, by `defName`. Left out: any dock that takes its size. At any other gate its button is grey and names these |

The fields of `CompProperties_PhobosHullYard` for building: `stages`, `cellsPerHand`, `mostHands` and `workScale` as a frame's;
`stagesBefore`, which you leave out, since it is counted; and `trialSealedHours`, **which must be 0 for a ship that can't dive** (it starts at 24,
for a submarine's sea trials, whose end leaves the `commissionedTale`). Its other fields are for looking after a submarine.

**The blueprint** stays in your mod, off the menu:

<!-- from examples/DthorgaShipExample/Defs/Barge.xml -->
```xml
    <designationCategory Inherit="False" />
    <thingToSpawn>DthorgaShipExample_Barge</thingToSpawn>
```

**The button** on the gate shows the ship's name and picture, and its tooltip lists every stage with its goods and days. It is grey until the
frame's `researchPrerequisites` are done. For another picture, give the frame a `uiIconPath`.

## A dock of your own

**The gate is the dock.** The basin is as wide as the gate's first size number, and runs back from its seaward edge. The easiest gate takes ours as
its parent:

<!-- from examples/DthorgaShipExample/Defs/SmallDock.xml -->
```xml
  <ThingDef ParentName="PhobosVehicles_DryDockGateBase">
    <!-- Rename the prefix to your own. Saves hold this name. -->
    <defName>DthorgaShipExample_SmallGate</defName>
...
    <size>(5, 1)</size>
...
      <li Class="Phobos.VehicleSystems.CompProperties_PhobosDryDock" />
    </comps>
    <modExtensions Inherit="False">
      <li Class="Phobos.VehicleSystems.PhobosDryDockExtension">
        <!-- Ten rows, the gate's own row included: nine are left for a hull. -->
        <basinLength>10</basinLength>
        <floorTerrain>PhobosVehicles_DockFloor</floorTerrain>
        <otherFloors>
          <li>PhobosVehicles_DockFloorSetIn</li>
        </otherFloors>
        <waterTerrain>PhobosVehicles_DockWater</waterTerrain>
        <pumpsBuiltIn>true</pumpsBuiltIn>
```

`Phobos.VehicleSystems.PhobosDryDockExtension`:

| Field | What it does |
| --- | --- |
| `basinLength` | The basin's rows, **the gate's own included** (49) |
| `floorTerrain` | The floor every cell of the basin must have |
| `otherFloors` | Floors that will do as well. Ours, `PhobosVehicles_DockFloorSetIn`, needs no digging: rock, floors and heavy bridges take it. `PhobosVehicles_DockFloorSunk` (Vehicles 0.211.0) stands in shallow water and takes the place of a plain bridge |
| `waterTerrain` | The water laid over it while flooded: `temporary`, tagged `Water`, and with `destroysFloors` false. Ours suits any dock |
| `pumpsBuiltIn` | The gate comes with its pumps (false). Otherwise they are a [building upgrade](../framework-modding.md#building-upgrades) that lists your gate and grants `PhobosDryDockPumps` |
| `floodCellsPerHour`, `drainCellsPerHour` | How fast the pumps are (180 and 45). An upgrade may set a figure of the same name |
| `idlePower` | Watts drawn while the pumps rest (50). At work they draw the power comp's own figure |
| `largestLength`, `largestBeam` | The largest hull it takes. Left out: whatever its basin has room for |

A gate with a parent of its own also needs `<tickerType>Rare</tickerType>`, the comp `Phobos.VehicleSystems.CompProperties_PhobosDryDock` and the place
worker `Phobos.VehicleSystems.PlaceWorker_PhobosDryDock`. A gate with no power comp needs no power.

**For a ship longer or broader than ours takes** (9 by 45), bring a larger dock: the example's gate with a wider `size` and a longer `basinLength`. A
roof over a basin more than 12 cells wide needs pillars, and there is no room for one in a basin.

## A ship that already exists

**The same three things, by patch**: your mod adds the frame, names it on the ship, and takes the blueprint off the menu.

```xml
<Operation Class="PatchOperationAddModExtension">
  <xpath>Defs/Vehicles.VehicleDef[defName="TheirShip"]</xpath>
  <value>
    <li Class="Phobos.VehicleSystems.PhobosDockBuiltExtension"><frame>MyMod_TheirShipFrame</frame></li>
  </value>
</Operation>
<Operation Class="PatchOperationAdd">
  <xpath>Defs/Vehicles.VehicleBuildDef[thingToSpawn="TheirShip"]</xpath>
  <value><designationCategory Inherit="False" /></value>
</Operation>
```

If their blueprint has a `designationCategory` of its own, use `PatchOperationReplace` on it instead. Ships already in a save are untouched.

## Parts by role

**A stage can take parts by role**, so an installed mod's engine or tank is used where it suits. Write a `PhobosStageBillDef` with your frame, or your
ship for its last stages, as `<target>`, and the `<stage>` it is for, **counted from 1**. [Parts bills](../framework-modding.md#parts-bills)
has the rest.

## Others notice

With `Phobos.Framework.Buildings.PhobosNoticedWorkExtension` on the frame, and on the ship for its last stages, visitors, satellites and traders of
other factions can learn that it is being built. `seenCells` is how near a visitor must come; `boughtFamily`, `boughtWorth` and `boughtDays` say how much
buying gives it away. It adds no raid. With D'thorga Signals and Society, a hostile faction whose satellite pictured your ship lately spends the first three
hours of its next raid on her. `raidersGoForIt` set to false leaves that out: others know, and no raid changes.

**A hit never destroys a ship being built**, as a frame or in her last stages: it takes work off the stage under way, by that stage's `hitPoints`.

## When something is wrong

| What you see | Why |
| --- | --- |
| No button for your ship on any gate | The log says what stops it: search for `Config error in` and your ship |
| The button is grey: the dock is too small | `largestLength` and `largestBeam` of that dock, or the room behind its gate |
| The dock won't flood, and names your ship | Its last stages are not done yet |
| Its last message sends your ship out for its trials | It has sea trials and can't dive: write `trialSealedHours` 0 |
| Your own dock has our size, or no pumps | It has our figures beside its own: `<modExtensions Inherit="False">` |
| The ship can also be built from the menu | Its blueprint still has a `designationCategory` |

**To try it fast**, turn dev mode on: the gate has **DEV: Lay down**, **DEV: Flood now** and **DEV: Drain now**, and the frame and the ship have **DEV: Finish
this stage**.

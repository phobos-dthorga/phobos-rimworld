# Machines: a building of yours that wears, warms and is looked after

**D'thorga Framework has one model for how a machine runs, and your building can use it too** (also spelt dthorga): readings that move as it
works, stages that do something when a reading gets high or low, builders who come to put it right, and a **Machine** tab with graphs and a
log. The generator hall, the wood chipper and the computers run on it. **It needs no code**: a system is one Def, and your building names
it in a comp. This guide follows the example mod [`examples/DthorgaMachineExample`](../../examples/DthorgaMachineExample/README.md), a
small generator; every marked example is taken word for word from its files. The design is
[docs/development/machines-and-chemistry/machine-systems.md](../development/machines-and-chemistry/machine-systems.md). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **It is yours to choose.** The Framework puts the full model on our own buildings only. The game's buildings and other mods' stay as
  they are unless their author adds the comp.
- **Your mod needs D'thorga Framework**, loaded before it. This page is written from 0.863.0. To keep it optional, see
  [Only when the Framework is there](#only-when-the-framework-is-there).
- **`tickerType` must be `Rare` or `Normal`.** With `Never` or `Long` the machine never runs, and the game says so at load.
- **Some classes are in `Phobos.Framework.Machines`, others in `Phobos.VehicleSystems`**, since vehicles share the model. Copy the full
  name from the tables below. Anything in the [vehicle guide](../vehicle-systems-modding.md) and not on this page is for vehicles.
- **A work table must say when it is worked at**: [name our table class, or write a few lines of code](#a-work-table). Without either `Input_Worked`
  stays at 0.
- **Give every reading a name of its own.** `Input_Quantity` looks through all the building's systems and takes the first match.
- **Saves hold each system's `defName` and each reading's `name`.** Rename either and that reading starts afresh. You may add readings
  at any time, and add the comp to a building already in a save: its readings begin at their start.
- **Player settings reach your machine**: **Parts of working machines wear** and **How fast they wear** act on every reading marked
  `wears`. With wear off, those readings do not rise by use.

## The building

**Most buildings need only the machine comp.** A generator also takes the Framework's power comp, and its heat comp if it warms its room.

<!-- from examples/DthorgaMachineExample/Defs/Generator.xml -->
```xml
      <!-- The Framework's power plant: it gives what the machine says. The figure is outputWatts, below, as a negative number. -->
      <li Class="CompProperties_Power">
        <compClass>Phobos.Framework.Machines.CompPowerPlantPhobosMachine</compClass>
        <basePowerConsumption>-1000</basePowerConsumption>
        <transmitsPower>true</transmitsPower>
      </li>
...
        <consumeFuelOnlyWhenUsed>true</consumeFuelOnlyWhenUsed>
...
      <!-- The Framework's heat pusher: it warms the room only while the generator gives power, by the fuel it burns. -->
      <li Class="CompProperties_HeatPusher">
        <compClass>Phobos.Framework.Machines.CompHeatPusherPhobosMachine</compClass>
        <heatPerSecond>6</heatPerSecond>
      </li>
...
      <!-- The machine: its rated output, the share of its fuel it burns with nothing used, and its systems. -->
      <li Class="Phobos.Framework.Machines.CompProperties_PhobosMachine">
        <outputWatts>1000</outputWatts>
        <idleBurnShare>0.3</idleBurnShare>
        <systems>
          <li>DthorgaMachineExample_Engine</li>
        </systems>
      </li>
```

### Every field of the comp

`Phobos.Framework.Machines.CompProperties_PhobosMachine`:

| Field | What it does |
| --- | --- |
| `systems` | The systems it carries, by `defName`. At least one |
| `outputWatts` | A generator's best output, in watts. 0 (the default): it gives none |
| `idleBurnShare` | The share of its full fuel a generator burns with none of its power used (0.3). The rest rises with the share used |
| `stack` | A generator that puffs exhaust as it works (off) |
| `drawQuantity` | The reading, in watts, that the building draws from its net. Empty: its power comp's own figure |
| `speedQuantity` | A reading from 0 to 1 that work at it goes at, beside its stages' `Effect_WorkSpeed` |
| `shedRank` | When it switches itself off as its net's batteries run low: 1 first, 3 last, 0 (the default) never. Needs `drawQuantity` |
| `quietRank` | Above 0, it switches off while its map is rigged for quiet, as aboard a hiding submarine. Needs `drawQuantity`. A generator that burns fuel, or anything with `CompProperties_PhobosLoud`, needs none: aboard a hull its power switch is turned off instead |
| `costKind` | What the dev-mode timing calls it. Players never see it. Empty: its `defName` |
| `lookedBySibling` | Ours, set in code. **Leave it out** |

The game checks these at load and names your Def in red when they do not fit together, such as a generator without the power comp above.

## The system

A system is **readings** (`quantities`), what moves them (`flows`), what each range of a reading does (`stages`), and what builders do about
it (`services`).

### A reading and its stages

<!-- from examples/DthorgaMachineExample/Defs/EngineSystem.xml -->
```xml
      <li>
        <name>exampleEngineWear</name>
        <wears>Rises</wears>
        <label>engine wear</label>
        <description>How worn the engine is. It wears only while it gives power: faster with a clogged filter, and much faster when it runs hot.</description>
        <unit>Fraction</unit>
        <startsAt>Empty</startsAt>
        <stages>
          <li>
            <from>0.6</from>
            <to>0.95</to>
            <label>worn</label>
            <notable>true</notable>
            <effects>
              <li Class="Phobos.Framework.Machines.Effect_PowerOutput"><factor>0.8</factor></li>
            </effects>
          </li>
          <li>
            <from>0.95</from>
            <label>seized</label>
            <notable>true</notable>
            <effects>
              <li Class="Phobos.Framework.Machines.Effect_StopMachine" />
              <li Class="Phobos.VehicleSystems.Effect_Message"><message>DthorgaMachineExample_Seized</message></li>
            </effects>
          </li>
        </stages>
      </li>
```

- **`min` and `max`** are 0 and 1 unless you say otherwise. **`startsAt`** is `Full` unless you say otherwise, so a wear reading needs
  `Empty`. `Ambient` starts at the air's temperature; `Value` starts at `startValue`.
- **`unit`** changes only the words round the number: `Plain`, `Celsius`, `CelsiusOffset`, `Fraction`, `Hours`, `OnOff`, `Watts`.
- **`wears`**: `Rises` for wear that goes up, `Fades` for something used up.
- **`hidden`** keeps a reading off the screen. **`inspectLine`** set to `false` keeps it on the Machine tab only.
- **A stage** runs from `from` up to, but not including, `to`. Leave one out and it is open-ended. Stages go in rising order and may
  leave gaps.
- **A reading with `derivedFrom`** is not moved by flows: at each look it is its inputs multiplied together.
- **"Machine needs seeing to"**, the alert, names your building while a stage stops or harms it, or while a stage has an
  `Effect_Message`. In a `notable` stage that does no harm, the alert says those words and no message is sent.

### What moves it

<!-- from examples/DthorgaMachineExample/Defs/EngineSystem.xml -->
```xml
      <!-- Every input is multiplied together. A curve turns a reading into a factor. -->
      <li>
        <name>running</name>
        <quantity>exampleEngineWear</quantity>
        <kind>Into</kind>
        <factor>0.001</factor>
        <inputs>
          <li Class="Phobos.Framework.Machines.Input_Generating" />
          <li Class="Phobos.VehicleSystems.Input_Quantity">
            <quantity>exampleFilterClog</quantity>
            <curve><points><li>(0,1)</li><li>(0.6,1)</li><li>(1,2)</li></points></curve>
          </li>
...
      <!-- Toward closes the gap to its target: the air of the room. -->
      <li>
        <name>cooling</name>
        <quantity>exampleEngineTemperature</quantity>
        <kind>Toward</kind>
        <factorParameter>coolingPerHour</factorParameter>
        <target Class="Phobos.VehicleSystems.Input_Ambient" />
      </li>
```

- **Rates are for each hour of the game.** `Into` adds, `From` takes away, `Toward` closes that share of the gap to its `target`.
- **The rate** is `factor`, times the parameter in `factorParameter`, divided by the one in `divideByParameter`, times every input.
- **`when`** runs a flow only while a condition holds. `openAbove` and `openBelow` run it only past a level.
- **A figure worth naming goes in `parameters`**: the building's upgrades can then move it
  ([building upgrades](../framework-modding.md#building-upgrades)).

### What builders do

<!-- from examples/DthorgaMachineExample/Defs/EngineSystem.xml -->
```xml
      <li>
        <quantity>exampleEngineWear</quantity>
        <above>0.6</above>
        <value>0</value>
        <label>overhaul the engine</label>
        <work>1500</work>
        <constructionSkill>5</constructionSkill>
        <costList><Steel>20</Steel><ComponentIndustrial>1</ComponentIndustrial></costList>
      </li>
```

Each service, `Phobos.Framework.Machines.MachineServiceSpec`:

| Field | What it does |
| --- | --- |
| `quantity` | The reading it puts right |
| `above` | Wanted once the reading is past this (0.5). For a reading whose `wears` is `Fades`, once it is below |
| `below` | Wanted once the reading is below this instead, for one that falls without wearing |
| `value` | What the reading is afterwards (0) |
| `alsoRestores` | Other readings of the same system it sets, each a `quantity` and a `value` |
| `label` | The work, finishing "A builder is wanted to ..." |
| `work`, `constructionSkill` | How much work, and the least Construction skill |
| `savedByFigure` | The name of a figure that a fitted upgrade sets: the share of this work it saves, up to 0.9 (Framework 0.1068.0) |
| `costList` | What a builder brings |
| `inside` | Done by a team inside, for a machine with an inside of its own (the generator hall). **An inside (`CompProperties_PhobosWalkIn`) needs Vehicle Framework active** since Framework 0.954.0: list it in your `modDependencies` |

**One service at a time**: the first wanted, in the order you list them.

## What a building's machine can read and do

**Inputs** (each may have a `curve` and a `factor`):

| Input | Reads |
| --- | --- |
| `Phobos.Framework.Machines.Input_Worked` | The share of the time since the last look it was worked at ([a work table](#a-work-table)) |
| `Phobos.Framework.Machines.Input_PowerOn` | 1 while its power is on, else 0 |
| `Phobos.Framework.Machines.Input_Fuel` | Its fuel, as a share of its tank. On a vehicle too, an electric one's being its drive battery's charge |
| `Phobos.Framework.Machines.Input_Generating` | What it gives, as a share of its rated output |
| `Phobos.Framework.Machines.Input_PowerCarried` | The power it gives or draws, as a share of its field `ratedWatts`; it may pass 1 |
| `Phobos.Framework.Machines.Input_NetLoad` | The share of its net's supply that is used. Only for a building that gives power |
| `Phobos.Framework.Machines.Input_Stopped` | 1 while it is stopped, else 0 |
| `Phobos.VehicleSystems.Input_Ambient` | The air around it, in °C |
| `Phobos.VehicleSystems.Input_Quantity` | Another reading of this building |
| `Phobos.VehicleSystems.Input_Parameter`, `Input_Constant` | One of the system's `parameters`; a fixed number |
| `Phobos.VehicleSystems.Input_Condition` | 1 while a condition holds, else 0 |

**Conditions**, for a flow's or an effect's `when` (`invert` turns one round):

| Condition | Holds while |
| --- | --- |
| `Phobos.Framework.Machines.When_Worked` | It is being worked at |
| `Phobos.Framework.Machines.When_SwitchedOn` | Its switch is on, or it has none |
| `Phobos.VehicleSystems.When_AmbientAbove`, `When_AmbientBelow` | The air is past `celsius` |
| `Phobos.VehicleSystems.When_QuantityAbove`, `When_QuantityBelow` | A reading is past `value` |
| `Phobos.VehicleSystems.When_All`, `When_Any` | All, or any, of its `conditions` hold |

**Do not use `When_Setting` or `Input_Setting` here**: the settings they name are the vehicles', and always read as off on a building.

**Effects**, for a stage:

| Effect | What it does while the stage lasts |
| --- | --- |
| `Phobos.Framework.Machines.Effect_WorkSpeed` | Work at it goes at `factor` of its speed |
| `Phobos.Framework.Machines.Effect_PowerOutput` | A generator gives `factor` of its rated output |
| `Phobos.Framework.Machines.Effect_StopMachine` | It stops: work goes at nothing, a generator gives nothing, and a building with a `drawQuantity` draws nothing |
| `Phobos.VehicleSystems.Effect_Message`, `Effect_Letter` | Says the text of a language key when the stage starts. `{MACHINE}` is the building's name and `{SYSTEM}` the system's label |
| `Phobos.VehicleSystems.Effect_PushHeat` | Warms its room by `heatPerSecond` |
| `Phobos.VehicleSystems.Effect_PushGas` | Puts a gas in its room, `gramsPerHour` |
| `Phobos.VehicleSystems.Effect_AddQuantity`, `Effect_SetQuantity` | Changes a reading once, when the stage starts |
| `Phobos.VehicleSystems.Effect_RateQuantity` | Moves a reading by `perHour` |
| `Phobos.VehicleSystems.Effect_Sound`, `Effect_SoundLoop`, `Effect_Fleck` | A sound once, a sound that loops, or puffs of smoke and the like |

Every field of each is on the reference site's [XML types](https://phobos-dthorga.github.io/phobos-rimworld/xml-types.html) page. You can write
your own: derive from `MachineInput`, `MachineCondition` or `MachineEffect`, and name your class in full. For sums the XML cannot say, name
your own `workerClass`, derived from `MachineSystemWorker`.

## Work in steps

From Framework 0.903.0 a machine can work through **steps in a set order**, each with its conditions: charge, heat, hold, cool, discharge, clean.
Give the system the worker `Phobos.Framework.Machines.SteppedWorker`, and one reading whose stages are its steps:

```xml
<workerClass>Phobos.Framework.Machines.SteppedWorker</workerClass>
<quantities>
  <li>
    <name>myKilnStep</name>
    <label>firing</label>
    <startsAt>Empty</startsAt>
    <max>4</max>
    <stages>
      <li Class="Phobos.Framework.Machines.StepSpec">
        <from>1</from><to>2</to><name>heat</name><label>heating</label>
        <until Class="Phobos.VehicleSystems.When_QuantityAbove"><quantity>myKilnHeat</quantity><value>900</value></until>
        <needs>
          <li><when Class="Phobos.Framework.Machines.When_SwitchedOn" /><waits>it waits to be switched on</waits></li>
        </needs>
      </li>
      <li Class="Phobos.Framework.Machines.StepSpec"><from>2</from><to>3</to><name>hold</name><label>holding</label><hours>6</hours></li>
      <li Class="Phobos.Framework.Machines.StepSpec"><from>3</from><to>4</to><name>clean</name><label>cleaning</label><hours>1</hours></li>
    </stages>
  </li>
</quantities>
```

- **The first step runs from 1 to 2**, the second from 2 to 3. `max` is one more than the number of steps. At 0 nothing runs.
- **A step ends** once its `hours` are done and its `until` holds. Give one, or both.
- **While a need does not hold, the step stands still**, and the machine says that need's `waits` words.
- **A step is a stage**, so it takes `effects`, shows on the Machine tab, and with `logged` it is written in the log.
- **`Phobos.Framework.Machines.When_Step`** runs a flow in some `steps` only, by name, and not while the step waits (`evenWaiting` changes that). For
  dirt, fill a reading in the working steps and drain it in the cleaning one.
- **Somebody starts the run**: your own job or button calls `SteppedWorker.Start(machine.Steps)`. `Abandon` ends one. In dev mode, **Machines: start the
  selected machine's steps** does it.

## A work table

The game never tells the machine that somebody is working, so your table's class says it. **With no code**, give the table our class (from
Framework 0.900.0): `<thingClass>Phobos.Framework.Buildings.Building_PhobosWorkTable</thingClass>`. With a class of your own:

```csharp
using Phobos.Framework.Machines;
using RimWorld;

namespace MyMod;

public class Building_MyLoom : Building_WorkTable
{
    CompPhobosMachine? machine;

    // The game calls this for each tick a colonist works at the table.
    public override void UsedThisTick()
    {
        base.UsedThisTick();
        machine ??= GetComp<CompPhobosMachine>();
        machine?.Worked();
    }
}
```

`Effect_WorkSpeed` then slows its bills by itself, through the game's own work speed for tables. **`Input_PowerOn`** in its place
wears the table while it has power, busy or not. The
[wood chipper](../../mods/PhobosFarming/Common/Defs/Phobos/Farming/WoodChipper.xml) is a whole one to read.

## Only when the Framework is there

Put the comp and the system in a folder that loads only beside the Framework, and your mod works without it. In `LoadFolders.xml`:

```xml
<loadFolders>
  <v1.7>
    <li>/</li>
    <li IfModActive="PhobosDthorga.Framework">Mods/DthorgaFramework</li>
  </v1.7>
</loadFolders>
```

Your system's Def goes in `Mods/DthorgaFramework/Defs`, and this in `Mods/DthorgaFramework/Patches`:

```xml
<Patch>
  <Operation Class="PatchOperationAdd">
    <xpath>Defs/ThingDef[defName="MyMod_Pump"]/comps</xpath>
    <value>
      <li Class="Phobos.Framework.Machines.CompProperties_PhobosMachine">
        <systems>
          <li>MyMod_PumpSystem</li>
        </systems>
      </li>
    </value>
  </Operation>
</Patch>
```

**Please do this to your own buildings only.** For somebody else's, ask its author: two models of one machine wear it twice.

## What you get without asking

- **The Machine tab**: a card for each system, its stages, graphs of the last two days, and its log.
- **Lines on the inspect pane**: each reading, and the one thing the building waits for.
- **Shared builders' work**: services are done by the same builders' jobs as our building upgrades.
- **Rest**: a building whose readings hold steady and that nobody works at is looked at less often. A stage with effects keeps it awake,
  and so does giving power.

**What it costs**: one look every 250 ticks, never one a tick. Dev mode's **Machines: timing report** shows what each kind costs.

## Try it in the game

With dev mode on, select the building and use **Machines: set a reading of the selected machine...** to put its wear at 75%, then watch a
builder come. A time away from the map is caught up when it returns, up to 24 hours.

## What you can rely on

**The machine model's names are promised from Framework 0.902.0**: the fields, inputs, conditions and effects on this page, and the public names
of `CompPhobosMachine` it uses ([stability](stability.md)). A field or an input may be added. Names a save holds are kept, as everywhere in our mods.

**Breakdowns are not part of it.** The player's setting **Machines break down by use, not by chance** reaches our own buildings only; yours break
down as the game has it.

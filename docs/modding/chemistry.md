# D'thorga Chemistry for modders

How your own mod can add substances, reactions and whole machines worked out by real chemistry. [Kilns and zones](kilns-and-zones.md) has the rest. Players start at [the mod's
README](../../mods/PhobosChemistry/README.md) and [the player guide](../player-guide/chemistry.md).

**All of the code is in D'thorga Framework**, and D'thorga Chemistry is data. **The Framework loads this code only while D'thorga Chemistry is active** (Framework 0.958.0), so
a mod of yours that makes a machine of its own kind needs Chemistry active too. To make one with the Framework alone, ask us: your mod's package ID goes on the Framework's list
in its next version. Every field of every class is on the reference site's [XML types](https://phobos-dthorga.github.io/phobos-rimworld/xml-types.html) page.

## Read this first (gotchas)

- **Without D'thorga Chemistry active, the `Phobos.Framework.Plants` classes are not loaded**, and every Def of yours that names one is an error: list Chemistry in your
  mod's `modDependencies`, or ask us as above.
- **Everything wrong is said when the game starts**, as red config errors with the Def's name: atoms that do not balance (but for the one a
  [nuclear step](#a-nuclear-step) names), a port on no vessel, a part nobody can mend. Read the log once.
- **Never write a heat of reaction, a yield or a ceiling.** They are worked out from the substances' own figures. If yours comes out wrong, a substance's figure is wrong.
- **A shipped name never changes.** Saves hold a substance's defName and the keys of vessels, parts, controls and readings.
- **Every figure says where it comes from**, or the Def is an error: under `sources`, one for each figure, as `Measured` (with its citation), `Estimated`
  (with the method and the library that worked it out) or `Authored` (yours, said so). "Authored" is a fair answer. The older one line, `source`, still serves a
  real compound.
- **A substance that does not exist says so** (`<invented>true</invented>`, Framework 0.1001.0), and then every figure it carries needs a source of its own.
- **Never label an estimate "Measured", and never estimate what a method cannot read.** Joback's method returns a confident heat of formation for a boron cage
  from its one carbon; a figure like that is `Authored`, with what it rests on.
- **Temperatures are written in °C**; only a substance's `heat` ranges are in kelvin, as the NIST WebBook prints them.
- **The plant ticks by itself**: it is looked at once every 250 ticks, whatever the building's `tickerType`.
- **All that can come along a pipe must be in the plant's `substances`**, argon with the nitrogen, or the port is an error.

## The pieces

| Def or class (`Phobos.Framework.Plants.`) | What it is |
| --- | --- |
| `PhobosSubstanceDef` | One state of one compound: formula, heat and entropy of forming, heat capacity, density, and where each figure came from. Water and steam are two |
| `PhobosReactionDef` | What goes in, what comes out, how fast at one heat, and how that changes with heat |
| `PhobosPlantDef` | One building's works: vessels, devices, parts, controls, readings, and its window, map looks, sounds, ports, hatches and services |
| `CompProperties_PhobosPlant` | On the building: names its plant. Uses the building's own power comp, switch and upgrades where it has them |
| `PhobosGasDef` | One gas our gas pipes carry: its colour, and all that may come along in it |
| `PhobosLiquidDef` | One liquid our liquid pipes carry (Framework 0.743.0), written as a gas is |
| `PhobosHeatGradeDef` | One [grade of heat](#heat-mains) our heat mains carry (Framework 0.1027.0) |
| `PhobosPlantChangesExtension` | On a `PhobosBuildingUpgradeDef`: which figures of which plants it changes while fitted |
| `CompProperties_PhobosPlantWater` (`Phobos.Framework.Hygiene.`) | With Dubs Bad Hygiene: fills one store from the plumbing |

## A substance, and where its figures came from

From `mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Substances.xml`:

```xml
<Phobos.Framework.Plants.PhobosSubstanceDef>
  <defName>PhobosMatter_CarbonDioxide</defName>
  <label>carbon dioxide</label>
  <description>What limestone gives up when it burns to lime.</description>
  <sources>                          <!-- one for each figure written below: formation, entropy, heat, density, airShare -->
    <formation><kind>Measured</kind><source>CODATA Key Values, 1989</source></formation>
    <entropy><kind>Measured</kind><source>CODATA Key Values, 1989</source></entropy>
    <airShare><kind>Authored</kind><source>Its share of the air, rounded</source></airShare>
    <heat><kind>Measured</kind><source>Chase, NIST-JANAF tables, 1998</source></heat>
  </sources>
  <colour>(169, 176, 174)</colour>
  <figures>
    <formula>CO2</formula>
    <phase>Gas</phase>
    <formationKj>-393.51</formationKj>   <!-- kJ/mol at 25 °C; left out for an element -->
    <entropy>213.785</entropy>           <!-- J/(mol K) at 25 °C and 1 bar -->
    <airShare>0.0004</airShare>
    <heat><li><from>298</from><to>1200</to><a>24.99735</a><b>55.18696</b><c>-33.69137</c><d>7.948387</d><e>-0.136638</e></li></heat>
  </figures>
</Phobos.Framework.Plants.PhobosSubstanceDef>
```

**For a molecule nobody has measured**, an estimated figure names its method and library, and the substance gives its structure as SMILES, so that the
figure can be worked out again:

```xml
<invented>true</invented>
<structure>CC(C)(C)N</structure>
<sources>
  <formation><kind>Estimated</kind><source>Benson's group additivity</source><method>Benson</method><library>pgradd 2.9.14</library></formation>
  ...
</sources>
```

Our own tool prints such a block ready to paste, beside any published value and how far each method misses on measured molecules like yours
(`substance-estimate`, in [phobos-modkit](https://github.com/phobos-dthorga/phobos-modkit/blob/main/docs/substance-estimate.md); it needs RDKit, thermo,
chemicals and pgradd installed). The game never runs it and needs none of them.

## A reaction

From `mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Reactions.xml`:

```xml
<Phobos.Framework.Plants.PhobosReactionDef>
  <defName>PhobosReaction_LimeBurning</defName>
  <label>burning lime</label>
  <source>Silcox's law, by the review of Stanmore and Gilot, ...</source>
  <figures>
    <uses><li><substance>PhobosMatter_Limestone</substance></li></uses>
    <makes>
      <li><substance>PhobosMatter_Quicklime</substance></li>
      <li><substance>PhobosMatter_CarbonDioxide</substance></li>
    </makes>
    <basis>Moles</basis>             <!-- the rate is for each mole of what is used up -->
    <rate>1.2</rate>                 <!-- moles of reaction an hour, at rateCelsius and 1 bar -->
    <rateCelsius>900</rateCelsius>
    <activationKj>33.4</activationKj>
    <rateOfReverse>true</rateOfReverse>
  </figures>
</Phobos.Framework.Plants.PhobosReactionDef>
```

An `<amount>` beside a substance is its number in the equation (1 when left out). `leansOn` gives the power of each pressure its speed follows; `blockedBy` names what poisons its
catalyst.

**In a formula, a square bracket names one kind of atom** (Framework 0.1018.0): `[2H]2O` is heavy water. It balances only against itself. Known: 1H to 3H, 3He, 4He, 6Li, 7Li, 10B,
11B, 12C to 14C, 14N, 15N and 16O.

## A nuclear step

**A neutron may turn one element into another** (Framework 0.1018.0). The neutroamine kettle uses one:

```xml
<figures>
  <uses><li><substance>PhobosMatter_CarboraneAmine</substance></li></uses>
  <makes>
    <li><substance>PhobosMatter_LithiumAmine</substance></li>   <!-- first: how far the step has come is read from this one -->
    <li><substance>PhobosMatter_Helium</substance></li>
  </makes>
  <nuclear>
    <from><li>10B</li><li>n</li></from>   <!-- n is the neutron: in the change alone, never a substance -->
    <to><li>7Li</li><li>4He</li></to>
    <turns>0.00005</turns>                <!-- the share it turns, and then it is done; 1 when left out -->
    <escapes>0.16</escapes>               <!-- the share of its heat that leaves as gamma rays -->
  </nuclear>
</figures>
```

- **Never write its heat**: it is worked out from the atoms' published masses. **Never give it a `rate`**: that is an error.
- **Only a neutron source drives it**, a powered device; its `rating` is moles of neutrons an hour:

```xml
<li><key>source</key><kind>NeutronSource</kind><from>pot</from><reaction>PhobosReaction_BoronSplitting</reaction>
    <rating>0.00002</rating><kilowattHoursPerMole>300000</kilowattHoursPerMole></li>
```

- **A stronger source is quicker and makes no more**: it stops once the step has turned its share.
- **A source must draw more than its neutrons give**, or it is an error: no reactors. `bornBy` lists the changes that make its neutrons, each a `from` and a `to`, and their heat
  counts too. Nothing may change its `kilowattHoursPerMole`; upgrades change its `rating`.
- **The source may stand outside the works** (Framework 0.1069.0), in a building of its own. Write `<linked>true</linked>` on the device, and its
  `rating` is then what the reading `Neutrons` calls 100%. Two comps join them:

```xml
<!-- On the works: how far off a source may stand, in cells. -->
<li Class="Phobos.Framework.Plants.CompProperties_PhobosNeutronUser"><reach>8</reach></li>

<!-- On the source, which may be a works of yours, a thing with no power, or another mod's building with a power comp. -->
<li Class="Phobos.Framework.Plants.CompProperties_PhobosNeutronSource">
  <neutronsPerHour>0.000026</neutronsPerHour>
  <devices><li>beam</li></devices>        <!-- a works: the devices that make them, each with <onCall>true</onCall> -->
  <graysPerHour>0.05</graysPerHour>       <!-- the dose one cell away; 0 where its own mod gives one -->
</li>
```

  **A source serves one works at a time**, and the others wait their turn. The dose goes through the one door every radiation model of ours uses, falls
  with distance, and each wall cuts it: stone 0.15, wood 0.4, metal 0.75, anything else 0.6.
- **The reading `Turned`** says how far the step has come, in per cent. `MadePerDay`, `HoldsBar` and `MostGasShare` cannot read one.

## A machine

A sketch, not shipped XML: an electric kiln, the smallest whole plant there is.

```xml
<Phobos.Framework.Plants.PhobosPlantDef>
  <defName>YourMod_Plant_ElectricKiln</defName>
  <label>electric kiln</label>
  <plant>
    <substances>
      <li>PhobosMatter_Limestone</li><li>PhobosMatter_Quicklime</li><li>PhobosMatter_CarbonDioxide</li>
      <li>PhobosMatter_Nitrogen</li><li>PhobosMatter_Oxygen</li>
    </substances>
    <reactions><li>PhobosReaction_LimeBurning</li></reactions>
    <vessels>
      <li><key>stone</key><label>hopper</label><store>true</store><room>1000</room></li>   <!-- a store: at the weather's heat, nothing reacts -->
      <li><key>lime</key><label>lime bin</label><store>true</store><room>1000</room></li>
      <li><key>shaft</key><label>shaft</label><litres>60</litres><wallKj>35</wallKj></li>
    </vessels>
    <devices>
      <li><key>heater</key><kind>Heater</kind><to>shaft</to><rating>3</rating><setCelsius>950</setCelsius></li>
      <li><key>lining</key><kind>Wall</kind><from>shaft</from><rating>0.0007</rating></li>
      <li><key>charge</key><kind>Mover</kind><from>stone</from><to>shaft</to><rating>30</rating><mostMoles>60</mostMoles>
          <only><li>PhobosMatter_Limestone</li></only></li>
      <li><key>draw</key><kind>Mover</kind><from>shaft</from><to>lime</to><rating>20</rating><leastMoles>30</leastMoles>
          <only><li>PhobosMatter_Quicklime</li></only></li>
      <li><key>relief</key><kind>Valve</kind><from>shaft</from><rating>200</rating><opensAtBar>1.15</opensAtBar></li>
    </devices>
    <parts>
      <li><key>heater</key><label>heating coils</label><wear><perDay>0.01</perDay><device>heater</device></wear>
          <does><li><at>heater</at><figure>Rating</figure></li></does></li>
    </parts>
    <readings>
      <li><key>shaft</key><label>shaft</label><kind>Celsius</kind><vessel>shaft</vessel><most>1200</most></li>
    </readings>
  </plant>
  <hatches>
    <li><vessel>stone</vessel><substance>PhobosMatter_Limestone</substance><goods><li><thing>BlocksLimestone</thing></li></goods></li>
    <li><vessel>lime</vessel><substance>PhobosMatter_Quicklime</substance><gives>true</gives><goods><li><thing>PhobosQuicklime</thing></li></goods></li>
  </hatches>
  <services>
    <li><part>heater</part><costList><Steel>20</Steel></costList><work>1200</work><constructionSkill>5</constructionSkill></li>
  </services>
</Phobos.Framework.Plants.PhobosPlantDef>
```

On the building:

```xml
<li Class="Phobos.Framework.Plants.CompProperties_PhobosPlant"><plant>YourMod_Plant_ElectricKiln</plant></li>
```

- **With no `<view>` the window has its figures alone.** The kiln's `<view>` shows the rest: a painting with clear spaces, and layers laid behind it by their place in its pixels.
- **A `from` or `to` left empty is the open air**, as the relief's `to` is.
- **`parts`**: what a part `does` multiplies a figure, from `sound` (1) at health `from` (0.6) to `failed` (0) at health `to` (0.05). Never write what a worn part costs: it follows.
- **`controls`** are rows of buttons. An option with `<off>true</off>` means the machine is meant to stand still, so nobody is called about it.
  An option with `<needs>` (an upgrade's defName; Framework 0.677.0) is greyed until that upgrade is fitted, and when it comes off the
  control steps back to the nearest option before it that needs nothing missing. The upgrade must change this plant, and no control may
  start at such an option: the game says so at start-up. The crude column's triple, which needs its taller column, is the example.
- **`<easesTo>` on one control** (Framework 0.1029.0) lists the options the machine goes down through as the batteries on its power line run low, each lower than
  the last: `<li>half</li><li>off</li>`. It then has a switch for it, on at first, and says what it does by itself. Leave it out where stopping costs more than
  the power saved, as in the ammonia converter.
- **For the control desk** (Framework 0.1036.0): give the building `Phobos.Framework.Computing.CompProperties_PhobosDataPort` with `<kind>Works</kind>`. A works is
  stopped by the first control with an `off` option. An option with `<rests>true</rests>` is used instead, for a machine that must not go cold.
- **A hatch may name a `<control>` and an `<option>`** (Framework 0.1029.0): haulers fill it only while that option is chosen, as the works boiler's wood and chemfuel. What is
  in it stays.

## What a reading's stage does

**A works' readings are quantities of the shared machine model** (Framework 0.831.0), so a stage can do what a machine's stages do:
send a message or a letter, stop the works, or slow the work at it. Give the stage a `key`, then name it in `stageEffects`:

```xml
<readings>
  <li><key>shaft</key><label>shaft</label><kind>Celsius</kind><vessel>shaft</vessel><most>1200</most>
    <stages>
      <li><to>1100</to><label>working</label></li>
      <li><key>overheated</key><from>1100</from><label>overheated</label><level>Trouble</level></li>
    </stages></li>
</readings>
...
<stageEffects>
  <li><reading>shaft</reading><stage>overheated</stage>
    <effects>
      <li Class="Phobos.Framework.Machines.Effect_StopMachine" />
      <li Class="Phobos.VehicleSystems.Effect_Message"><message>YourMod_KilnOverheated</message></li>
    </effects></li>
</stageEffects>
```

- **A stage key is a saved-style name**: never translated, never shown, kept once shipped. Stages without one carry nothing.
- **A stop runs the works as it runs without power**, and it asks for no power while the stage lasts. It starts again by itself when the
  stage ends. With "figures only" chosen in the settings, it stands down, as every stop does.
- **A message on a warning stage is said by "Machine needs seeing to"** while it holds, as a machine's is; on a stage that stops it, it is sent.
- **Every works with readings has a Machine tab**, beside its painted window: a card of its readings, their stages and graphs.
  Nothing in your XML asks for it.

## Work done in batches

**A works may do its work in steps, one batch after another** (Framework 0.1022.0): fill, warm, empty. The leaching tank does, cut short here; `Plant_LeachingTank.xml` has it whole:

```xml
<batch>
  <needs><li><reading>ore</reading><atLeast>15</atLeast><waits>It waits for borate ore.</waits></li></needs>
  <steps>
    <li><key>charging</key><label>charge</label>
      <changes><li><at>charge</at><figure>Working</figure><set>1</set></li></changes>
      <until><li><reading>unleached</reading><atLeast>15</atLeast></li></until></li>
    <li><key>leaching</key><label>leach</label><hours>6</hours>
      <changes><li><at>gasIn</at><figure>Working</figure><set>1</set></li></changes>
      <until><li><reading>unleached</reading><atMost>0.5</atMost></li></until></li>
  </steps>
</batch>
...
<readings><li><key>step</key><label>batch</label><kind>Step</kind></li>
```

- **A device that only one step works** has `<working>0</working>`, and the step sets its `Working` to 1. A step changes any figure an option can: after the
  controls, before the upgrades.
- **A step ends once its `hours` are done and every `until` holds.** Give either or both. Both test the works' own readings, in the unit shown.
- **`needs`** is what a step, or the start of a batch, cannot go on without. It stands still meanwhile and says that need's `waits`, a whole sentence.
- **A batch begins by itself** once its `needs` hold. An option with `<lastBatch>true</lastBatch>` finishes the one under way and begins no other; one with `off`
  holds it where it stands, as a power cut does.
- **One reading of the kind `Step`** shows it. Its stages are the steps, so write none; `stageEffects` may name a step's key.
- **A save holds the step's key.** What the vessels hold stays, so a step that is gone loses nothing, and the next batch begins on top of it: let your first
  step's `until` be a level, never an amount added.

- **Several kinds of batch** (Framework 0.1067.0): write `<batches>`, each with a `key`, a `label`, its `needs` and `steps`, in place of `<batch>`. An option with
  `<batch>key</batch>` chooses the next; the arc furnace makes steel or carbide so. Step keys must differ across all of them.
- **`<spares><li>lining</li></spares>`** on a step keeps the heat wear of those parts out of it.
- **A hot vessel needs a measuring box**: a small store filled first, or it takes more of its charge as it turns it.
- **Begun and emptied by hand** (Framework 0.1069.0): `<byHand>true</byHand>` in the batch, and on the building the comp below. Skill sets how much it gives, a batch that
  stands for more than six hours loses some, and the window gains Keep at least, Least skill and One batch now. Its last step waits on the product's own vessel.

```xml
<li Class="Phobos.Framework.Plants.CompProperties_PhobosBatches">
  <product>Neutroamine</product><gives>75</gives>     <!-- at most one stack -->
  <better>PhobosChemistry_UpgradeAminationBed</better><givesBetter>100</givesBetter>
  <vessel>pot</vessel><readyStep>ready</readyStep>
</li>
```

**Loaded by bills, smoky, or a stack**: [Stacks and bone works](stacks-and-bone-works.md).

## Heat mains

**A heat main carries steam or warm water as a sum of kilowatts** (Framework 0.1027.0): no pressure, no flow, nothing in the pipe. Ours are `PhobosHeat_HighSteam` (250 °C),
`PhobosHeat_LowSteam` (130 °C) and `PhobosHeat_WarmWater` (60 °C). A plant joins one by a port that names the grade under `heat`, in one of three ways:

| Port | What it does |
| --- | --- |
| `main`: a device of the kind `Main` on the same vessel | Gives heat out of the vessel, takes it in, or either (`role` `Gives`, `Takes` or `Holds`) |
| `ofLosses`: 0 to 1, with `role` `Gives` | Gives that share of what the whole plant loses, while the vessel is hot. The plant works as before; its room gets less |
| Neither, with `role` `Takes` | Warms a store that has `heating`, in place of its own heater |

```xml
<devices>
  <li><key>jacket</key><kind>Main</kind><from>pot</from><rating>0.2</rating><setCelsius>90</setCelsius></li>   <!-- kilowatts for each kelvin of difference -->
</devices>
...
<ports>
  <li><heat>PhobosHeat_LowSteam</heat><vessel>pot</vessel><main>jacket</main><role>Takes</role></li>
</ports>
```

- **A vessel gives only while 20 K hotter than the grade**, and above the device's `setCelsius`. It takes up to the grade's heat, or up to `setCelsius` where that is cooler.
- **For the first two the vessel is no store.** The device has no `to`: the port says which main. One device serves one port.
- **`feed` and `feedPerKwh`** draw kilograms from a store with each kilowatt-hour given, as a boiler's water. Such a device has a pump, so it needs electricity.
- **A grade of your own** is a `PhobosHeatGradeDef`: `celsius`, `lossWattsPerKelvin` for each cell of its pipe, and `colour`, with no `substances`. Its pipe is a ThingDef of `thingClass`
  `Phobos.Framework.Plants.Building_PhobosHeatPipe` whose `PhobosPipeCarries` names it. Let-down valves join it by themselves.
- **A radiator of your own** has `CompProperties_PhobosRadiator`: `grade`, `kilowatts` taken at its best, and the game's `energyPerSecond`.

**A boiler is a `Burner` that `follows` a `Main`.** While nobody asks that main for heat, what the burner watches may fall to `restBelow`:

```xml
<li><key>burner</key><kind>Burner</kind><from>wood</from><to>fire</to><rating>24</rating><reaction>PhobosReaction_WoodBurning</reaction>
    <watch>drum</watch><watchBelow>300</watchBelow><follows>steam</follows><restBelow>200</restBelow></li>
<li><key>steam</key><kind>Main</kind><from>drum</from><rating>1</rating><setCelsius>270</setCelsius><feed>water</feed><feedPerKwh>0.16</feedPerKwh></li>
```

- **It needs `watch`, and its `Main` needs `setCelsius`**, or it is an error. `least` is the least share of its rating it burns while lit. An option of a control may change `RestBelow` and `Least`.
- **Waste heat is always used first**: a main with such a burner is asked only for the rest. A `Wall` with `<outdoors>true</outdoors>` is a blow-off that warms no room.
- **A reading of the kind `Kilowatts`** on a `Main` shows the heat it gives or takes.

**A `Turbine` makes electricity of heat** (Framework 0.1040.0): it takes up to `rating` kilowatts from the vessel `from`, makes the share `efficiency` of it electricity, and
leaves the rest in the vessel `to`. It stops when that is as hot as `setCelsius`. Neither vessel is a store.

- **Its building needs `CompProperties_Power`** with the `compClass` `Phobos.Framework.Plants.CompPhobosTurbinePower`, and `basePowerConsumption` below 0: what it makes at most. Without it is an error.
- **`<heatRank>1</heatRank>`** in `CompProperties_PhobosPlant` has a plant served last until the player says otherwise (3 is first).
- **`<spare>true</spare>`** on a port that `Takes` through a `Main` makes a cooling tower: it gets what everybody else leaves, no fire burns for it, and getting none is no trouble. With a `feed`, water
  goes with the heat it takes; give the `Main` `unpowered` if it needs no electricity.

## Fouling and the turnaround

**A large plant may foul as it works, and be made good by a planned stop** (Framework 0.1027.0). Small ones are better left alone. The crude column's:

```xml
<plant>
  ...
  <fouling>
    <label>coke</label><device>feedPump</device><runDays>120</runDays><fails>coil</fails><makesLess>0.3</makesLess><burnsMore>0.2</burnsMore>
    <does>
      <li><at>feedPump</at><figure>Rating</figure><times>0.7</times></li>
      <li><at>kettleLagging</at><figure>Rating</figure><times>1.25</times></li>
    </does>
  </fouling>
</plant>
<turnaround>
  <openDays>1</openDays><cleanDays>2</cleanDays><closeDays>1</closeDays><hands>6</hands><constructionSkill>6</constructionSkill>
  <costList><Steel>25</Steel></costList>
  <scaffold>Phobos/Chemistry/Turnaround</scaffold>   <!-- our pictures, which any plant may use; leave it out for none -->
</turnaround>
```

- **It fouls by the work of `device`**: `runDays` is days at that device's own rating, so double the rating is half the days. For a `Main`, also give `fullKilowatts`, its full work, as the works boiler does.
- **At one run it is half fouled and its turnaround is due. At two it is full**, `does` acts whole, and the part named by `fails` breaks.
- **`makesLess` and `burnsMore` are only what the window says.** Measure your plant and write what `does` comes to.
- **The days are one builder's**, shared by up to `hands`. The parts' mending is added, at six tenths of their `services`.
- **A `turnaround` with no `fouling` is an error.** A `fouling` with no `turnaround` can never be cleaned.
- **A reading of the kind `Fouled`** gives it in per cent: 50 is due.

## Looking after it

- **`services`**: what mending each part takes. `whole` for what is changed and never mended; `coolVessel` for a part in the heat.
- **`care`** names one part that is an adjustment and no piece of metal: researchers put it right, with no materials. It needs no service.

```xml
<care><part>adjustment</part></care>   <!-- work 1500 and askBelow 0.7 when left out -->
```

- **Its book keeps itself** (D'thorga Framework 0.1025.0). Code of yours that fills or empties a store passes `Put` or `Shovel` a `Passage`, which names the way. The flow sheet (0.1026.0) draws your plant from that, its ports and its hatches.
- **The player may stop all wear and fouling** (D'thorga Framework's settings). Nothing in your XML need know.

## An upgrade

On a `Phobos.Framework.Upgrades.PhobosBuildingUpgradeDef` ([building upgrades](../framework-modding.md#building-upgrades)):

```xml
<li Class="Phobos.Framework.Plants.PhobosPlantChangesExtension">
  <plants><li>PhobosPlant_HydrogenCell</li></plants>
  <changes>
    <li><at>stack</at><figure>Rating</figure><times>2</times></li>
    <li><at>cooler</at><figure>Rating</figure><times>2</times></li>
  </changes>
</li>
```

All that `set` a figure come first, and then all that multiply it.

## Pipes

- **A port** joins one store to a pipe: `vessel`, `gas` or `liquid`, `role` (`Gives`, `Takes` or `Holds`), the `cell` of the building counted from its middle,
  and the `side` it looks out at. `flange` draws a short leg where the painting's flange is off the middle of that cell.
- **Two pipes that never join** (Framework 0.743.0): the gas pipe and the liquid pipe. A port naming a `liquid` is on the liquid pipe; a holder that names
  neither is on the gas pipe unless it says `<pipe>Liquid</pipe>`. A gas pipe and a liquid pipe may lie on one cell.
- **A holder takes the first good that comes and is then for it until it is empty.** A gas holder takes every gas, so its plant must know them all; a liquid
  holder takes only the liquids its plant knows, and a pipe that would bring it another cannot be laid ("The fuel tank cannot keep liquid oxygen").
- **A liquid port that gives sends only its liquid's substances**, as a hatch fills flasks with its own substance: a drum's off-cut stays in the drum. A gas port
  sends all its store holds, so argon goes with the nitrogen.
- **A store holds the narrowest good that covers it**: a tank of kerosene alone is rocket kerosene, one with the light and heavy cuts too is chemfuel. On a run
  whose ports name a good, a holder whose store that good covers is for that good.
- **Show the marks while it is placed**: give the building the place worker `Phobos.Framework.Plants.PlaceWorker_PhobosPlantPorts`.
- **Another mod's pipes** (Framework 0.1069.0): a `<links>` entry names a network, `PipeNet:` and the defName of any Vanilla Expanded Framework `PipeNetDef`, with the
  `kilograms` in one of its units and the `unitsPerHour`. Give the building that mod's own `PipeSystem.CompProperties_Resource` too. `<oneWayOfSeveral>true</oneWayOfSeveral>` keeps
  it from saying that it isn't joined. The neutroamine kettle does both in `Mods/VanillaGravshipExpanded`.
- **A gas or liquid of your own** is a `PhobosGasDef` or a `PhobosLiquidDef`. It goes down the same pipes. A liquid pipe of your own is a ThingDef with
  `thingClass` `Phobos.Framework.Plants.Building_PhobosLiquidPipe` and the place worker `Phobos.Framework.Plants.PlaceWorker_PhobosGasPipe`, which serves both.

## Tanks and silos

The tank farm's buildings (Chemistry's fuel tank, cold sphere, heated asphalt tank and bulk silo) are plants with one store each.

- **A hatch both ways** (`<both>true</both>`, with `keepOut`) takes goods in and gives them out by the player's levels. Its store holds one of its goods at a
  time. Goods made of the same substances (limestone blocks and chunks) are told apart by the one last put in, so what went in comes out.
- **Crushed stone** (Framework 0.1068.0): `<sized>` on a hatch lists changes, written as an upgrade's are, that stand while most of its store was crushed by a stacker's crusher
  (`CompProperties_PhobosStacker`, with an upgrade that grants `CrushesStone`). Goods of one such hatch may share a stockyard's bay.
- **A store that loses by itself** gives `lossPerDay`, a share a day (the cold sphere's boil-off), and `lossOf` for a substance that goes at
  another rate (its ammonia).
- **A store the player keeps for one good or another** (Framework 0.858.0) has a control whose options each give `keeps`, the store, and
  `keepsFor`, the substances it may then be given (the cold sphere's oxygen or ammonia). What it already holds stays until it is used or let out.
- **A substance that poisons the air** gives its Def `toxicKilogramsPerCell` (Framework 0.859.0): let out by a breach or by hand, that many
  kilograms fill a cell with the game's tox gas.
- **A bulk store on the gas pipe** gives its port `<bulk>true</bulk>`: it takes only the gases its plant knows, and fills the machines on its
  pipe to full, where a gas holder is levelled with them.
- **A store that leaks when holed** gives `breach`: `kind` `Spills` or `Vents`, `below` (a share of hit points), `fullPerHour`, and for a spill `spill` (a
  filth) and `kilogramsPerPuddle`; `bursts` with `burstKilograms`, `burstRadius` and `burstMost` for one that bursts into flame; `dry` for dry goods, which spill
  as fast however full the store is; `feeds`, for a vent, the substances that make fires fiercer (none named: all). Add `Phobos.Framework.Plants.CompProperties_PhobosPlantBreaches` to the building.
- **A store kept hot** (Framework 0.744.0) gives `heating`: `kilowatts`, `setCelsius`, `flowsCelsius` and `lossWattsPerKelvin`, with the vessel's `wallKj`.
  Add `Phobos.Framework.Plants.CompProperties_PhobosHeatedStore` and a power comp to the building. Below `flowsCelsius` its hatch gives nothing and a hole lets
  nothing out.
- **A gauge** (`<kind>Gauge</kind>` in the map's looks) takes the colour of the pipe good its store holds, else its own `colour` as "(r,g,b)", else that of the
  substance the store holds most of.
- **Smoke is seen from far**: `riseMetres`, in [Framework modding](../framework-modding.md).
- **Goods given out go straight to a plant that wants them**, before a stockpile: no field is needed.

### Goods a stockyard holds

A `Phobos.Framework.Plants.PhobosHeapGoodsDef` (Framework 0.1031.0) says what may lie on a stockyard's heap. Steel slag, for example:

```xml
<Phobos.Framework.Plants.PhobosHeapGoodsDef>
  <defName>MyMod_HeapSlag</defName>
  <label>steel slag</label>
  <things><li>ChunkSlagSteel</li></things>
  <colour>(120,112,104)</colour>
</Phobos.Framework.Plants.PhobosHeapGoodsDef>
```

- **`things`, or whole `categories`.** What rots, or has quality or a stuff, cannot be one: the heap keeps only a count.
- **`grain`** is `Coarse` or `Fine`; **`colour`** and `colourTwo` tint its lumps. Left out, a stone takes its own colour.
- **`warms`** gives `leastTonnes`, `days` at 20 C until it smoulders, and `setting`, the ID of a tick that switches it off.
- **A "do until you have" bill counts only what lies ready**, so it runs on while the rest is on the heap.

## Water from Dubs' plumbing

In a folder that loads only with Dubs Bad Hygiene, as `mods/PhobosChemistry/Mods/DubsBadHygiene` does: take the plant's `wells` away, and add to the building

```xml
<li Class="Phobos.Framework.Hygiene.CompProperties_PhobosPlantWater">
  <vessel>water</vessel>
  <substance>PhobosMatter_Water</substance>
</li>
<li Class="Phobos.Framework.Hygiene.CompProperties_PhobosPipeUnderlay" />
```

## Looking at it with the game closed

- `dotnet test tests/PhobosFramework.Rules.Tests` reads every plant under `mods/`, runs it, and holds it to losing no atom and no joule; what a nuclear step turns and gives is counted.
- `python scripts/art/draw_plant_view.py PAINTING PLANT OUT` draws its window as the game would.

---

## Checks done

What each version was checked by is in [the changelog](../../mods/PhobosChemistry/CHANGELOG.md), and how the sums work, with their sources, in
[building systems](../development/archive/building-systems.md).

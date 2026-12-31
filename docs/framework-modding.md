# D'thorga Framework for modders

**How to use D'thorga Framework's shared services from your own mod**: room gases, supplied oxygen, the health layer and per-person
care choices, protective-gear lines, parts bills, water and pipes beneath things, pictures and progress bars, and the small helpers
every D'thorga mod shares (settings, logging, long jobs, rules Defs).

- **Vehicles have their own pages**: [vehicle systems for modders](vehicle-systems-modding.md) and
  [vehicle features for modders](vehicle-features-modding.md).
- **Each other D'thorga mod has its own page** for modders: [mod by mod](modding/README.md).
- **For every field of every class, see the reference site's [XML types](https://phobos-dthorga.github.io/phobos-rimworld/xml-types.html) page**,
  rebuilt from the code on every change. This page shows how to use each one.
- The reasons behind each design are in [the framework's design record](development/archive/phobos-framework.md).
- Names may still change before the first public release.

## Read this first (gotchas)

- **Load after D'thorga Framework** and list it in your `modDependencies`. It needs Harmony and no other mod.
- **The world map's code is in a second file, the world part** (`PhobosFramework.World.dll` in `Mods/World`, Framework 0.957.0):
  dispatches, the skies, territory, way-finding, towns that are lost, and trade over a radio. It loads only while Vehicle Framework,
  D'thorga Signals and Society or D'thorga Industry is active, so C# of yours that names its classes refers to that file too and runs
  only then. The namespaces are as before (`Phobos.Framework.WorldMap`, `Phobos.Framework.Dispatches`). Missile strikes and launch
  bays are there too (0.958.0); launch points, missions and the satellite kit stay in the core.
- **Process plants and our pipes are in a third file, the plants part** (`PhobosFramework.Plants.dll` in `Mods/Plants`, Framework
  0.958.0), which loads only while D'thorga Chemistry is active. **A mod of yours that makes plants cannot switch it on by itself**:
  ask for its package ID to be added to the Framework's load list, or have it need D'thorga Chemistry. To meet our pipes or fill a
  plant's store without naming the part, use the core's `PlantNetworks.Part` and `IPlantStoreFeed`.
- **The core patches only its own few places with Harmony**: the Architect's sub-tabs and the loop watch, for two; the world part
  patches a comms console's call.
  Where a service needs a patch of the game (protective-gear lines), the consuming mod applies it and calls the core.
- **Reuse what exists before adding a gas.** Smoke is the game's or Combat Extended's; the framework carries its own gas only where
  nothing else does.
- **Player text stays in your `Languages/English/Keyed`**, never in C#; the framework draws your buttons from your keys.
- **Never hard-reference an optional mod's assembly.** Use `OptionalMods` to find a mod, a Def or a setting by name.

## Gases

### Reading what a pawn breathes

```csharp
float smoke = PhobosGases.Breathed(pawn, GasKind.Smoke);          // 0..1, Combat Extended's condition or the game's smoke through the mask
float co = PhobosGases.Breathed(pawn, myGasDef);                   // a framework gas, through its own mask rule
float enclosure = PhobosGases.Enclosure(pawn.Position, pawn.Map); // 0 open air .. 1 sealed roofed room
GasSource where = PhobosGases.Source(myGasDef);                    // Own or Existing, by the rule
```

`GasKind` names the gases the game (or Combat Extended) already carries: smoke, tox gas, rot stink, deadlife dust. Where one of
them covers your gas, `Source` says `Existing`: read that one, or fall back to a simpler estimate. The player's **Fires give off
carbon monoxide** tick stops fires alone; ask `PhobosGases.FromFires` before adding carbon monoxide for a fire of your own.

| Gas | Who carries it | What the framework does with it |
| --- | --- | --- |
| Smoke | Combat Extended's black smoke while its smoke effects run; otherwise the game's own smoke | Reads it for other mods; without CE's smoke, fires add the game's smoke under a roof |
| Tox gas, rot stink, deadlife dust | The game | Reads them; adds tox gas where a mod asks |
| Carbon monoxide | The framework | Fires add it to their roofed room on both paths |

### Adding a gas of your own

A gas is a Def. The framework's carbon monoxide, from `mods/PhobosFramework/Common/Defs/Phobos/Framework/Gases.xml`:

```xml
<Phobos.Framework.Gases.PhobosGasDef>
  <defName>PhobosGas_CarbonMonoxide</defName>
  <label>carbon monoxide</label>
  <decayHalfLifeTicks>30000</decayHalfLifeTicks>     <!-- halves every 12 hours indoors -->
  <openRoofHalfLifeTicks>600</openRoofHalfLifeTicks> <!-- the share under a roof gap halves every 600 ticks -->
  <maxConcentration>1</maxConcentration>
  <filteredByMask>false</filteredByMask>             <!-- a gas mask does not stop it -->
  <preferExisting>None</preferExisting>              <!-- or a GasKind it should defer to -->
  <overlayColor>(0.9, 0.3, 0.3, 1)</overlayColor>
</Phobos.Framework.Gases.PhobosGasDef>
```

`alwaysOwn` pins a gas on whatever the player's source setting says. Defaults: `decayHalfLifeTicks` 2500, `openRoofHalfLifeTicks`
600, `filteredByMask` true.

### Making gas

- **In XML**, give a thing `Phobos.Framework.Gases.CompProperties_PhobosGasEmitter` with `gas` (a framework gas) or `kind` (an
  existing one), `amountPerRareTick` (default 0.05), and optionally `onlyWhenPowered`, `onlyWhenSwitchedOn` or `onlyWhenFuelled`.
- **From code**, `PhobosGases.AddOwn(cell, map, gas, cells)` for a framework gas, or `PhobosGases.Add(cell, map, GasKind.Smoke,
  fraction)` for an existing one.

### How a room gas moves

A framework gas is kept per room and moves at the game's own door and vent rates. The figures live in the rules Def
`PhobosGasRulesDef`.

| Opening | Rate the game uses for temperature | The framework's pass (every 60 ticks) |
| --- | --- | --- |
| Open door | 1 every 34 ticks | the same, scaled to one pass |
| Closed door | 1 every 375 ticks | the same |
| Vent, switched on | 14 every 250 ticks | the same |
| Door or vent onto the outdoors | | a sink |
| Gap in the roof | | that share of the room halves at the gas's open-roof half-life |

Rooms without gas cost nothing. Gas does not travel with a gravship.

```mermaid
flowchart LR
    Fire["A fire under a roof<br/>(fires in the open add no gas)"] --> Pass["Every 60 ticks"]
    Pass -- "Combat Extended's smoke not running" --> GameSmoke["The game's smoke in the cell<br/>(spreads and fades by the game's rules)"]
    Pass -- "Combat Extended's smoke running" --> CESmoke["Combat Extended's own smoke"]
    Pass -- "Fires give off carbon monoxide is on" --> CO["Carbon monoxide in the room<br/>(doors, vents, roof gaps; halves every 12 hours)"]
    GameSmoke --> Breathed["What a colonist breathes"]
    CESmoke --> Breathed
    CO --> Breathed
    Mask["Gas mask: stops smoke,<br/>not carbon monoxide"] -.-> Breathed
    Sealed["Sealed helmet with its own air:<br/>stops both"] -.-> Breathed
    Breathed --> Users["D'thorga Medical: lung damage and poisoning,<br/>the oxygen need"]
```

## Supplied oxygen

Oxygen is a treatment, not a gas.

- **On your treatment condition**: `Phobos.Framework.Breathing.PhobosSuppliedOxygenExtension` (with `carbonMonoxideHalfLifeHours`,
  default 1.25).
- **On a condition oxygen helps**: `PhobosOxygenResponsiveExtension` (with `minSeverity`).
- **Read them** with `PhobosBreathing.SuppliedCarbonMonoxideHalfLifeHours(pawn)` and
  `PhobosBreathing.HasOxygenResponsiveCondition(pawn)`; `PhobosBreathing.HealOnSuppliedOxygen` lists conditions that heal faster on
  oxygen.
- **Worked example**: D'thorga Medical's oxygen conditions (`mods/PhobosMedical/Common/Defs/Phobos/Medical/Hediffs_Oxygen.xml`).

## The health layer and care choices

`Phobos.Framework.Health` is for mods whose doctors act on their own. It answers who the doctors look after and under what care,
how dangerous a condition is and how soon it kills, and which doctor could operate:

```csharp
PatientGroup? group = Patients.GroupOf(pawn);                       // Colonist, Slave, Prisoner, Guest, or null
bool allowed = Patients.CareAllows(pawn, MedicalCareCategory.HerbalOrWorse, requireMedicine: true);
float danger = ConditionDanger.DangerSeverity(hediff.def);           // from where the condition threatens life; huge when never
float hours = ConditionDanger.Clock(hediff).HoursToDeath(ConditionDanger.HoursUntilBloodLossDeath(pawn));
bool doctor = Doctors.AnyAvailableFor(pawn);                         // the game's own test
float best = Doctors.BestSurgeonSuccess(map, recipe, pawn);          // negative when no doctor meets the skill
var cache = new MapPatientCache<Pawn>((map, list) => { /* fill */ }); // rebuilt at most once per interval, when asked
Hediff? treatment = MedicalTreatment.GiveOrRefresh(pawn, myTreatmentDef); // a condition that lapses unless refreshed
```

The danger reader's game-free rule is `Phobos.Framework.Rules.ConditionDangerRule`.

**A per-person choice** is one registration at start-up; the framework draws the button and saves the answer:

```csharp
PatientPreferences.Register(new PatientPreference("MyMod_Choice", "MyMod_ChoiceLabel", "MyMod_ChoiceDesc",
    new[] { "MyMod_ChoiceOff", "MyMod_ChoiceOn" }, defaultFor: pawn => 1));
int choice = PatientPreferences.Choice(pawn, preference);
PatientPreferences.RegisterInspectLine(pawn => myLineOrNull);
```

`PatientPreferences.IconFor`, `MenuFor` and `LabelFor` draw a choice the same way everywhere. The worked example is D'thorga
Medical's triage ("how far the doctors may go").

**Who counts as a patient** has one shared answer: `Patients.IsFleshPerson` (one of the player's people, of flesh), `IsLyingDown`
(downed or in bed) and `IsLyingPatient` (both). Add your own need and care check on top.

**Something that stops surgery** is said by the mod that owns it, with no reference between mods:

- The owner registers `SurgeryBars.Register(Func<Pawn, string?>)`, returning the reason already translated and in the game world,
  or null.
- A mod that queues operations reads `Patients.SurgeryBarred(pawn, out reason)` and holds the operation with that reason.
- The worked pair: D'thorga Medical's pressure chamber (the bar) and its triage (the reader).

**A treatment that lapses**: `MedicalTreatment.GiveOrRefresh` gives a condition carrying `HediffCompProperties_PhobosTreatment`,
which lapses `lingerTicks` (default 600) after the last refresh.

**A condition that leaves a lasting one when it heals** (a burned eye leaves a scarred cornea): give the condition
`Phobos.Framework.Health.HediffCompProperties_PhobosLeavesLasting` with `lasting` (the condition left on the same body part),
`fromSeverity` (default 0.5; nothing is left below it) and, optionally, `flag` (a `PatchFlags` setting that must be on). The lasting
condition's severity follows the worst the first one reached (`Rules/LastingRule`). Nothing is left on a part that has gone, on a
dead pawn, or while the uninstall sweep runs (`CleanupService.Sweeping`).

## Protective-gear lines

**These ship with D'thorga Medical since Framework 0.948.0** (only that mod used them): a mod that adds a line needs D'thorga
Medical. The class names are unchanged.

A `Phobos.Framework.Protection.ProtectionZoneDef` names a stat worn gear raises and how much of it a pawn needs to cross. D'thorga
Medical's radiation control area (`mods/PhobosMedical/Mods/Rimatomics/Defs/Phobos/Protection/RadiationControl.xml`):

```xml
<Phobos.Framework.Protection.ProtectionZoneDef>
  <defName>PhobosZone_RadiationControlled</defName>
  <label>radiation controlled area</label>
  <stat>ToxicEnvironmentResistance</stat>
  <required>0.75</required>
  <color>(0.80, 0.20, 0.70)</color>
</Phobos.Framework.Protection.ProtectionZoneDef>
```

- **A doorway line**: give a rotatable building `CompProperties_PhobosControlPoint` (with `PlaceWorker_PhobosControlPoint`) to close
  off the room it faces.
- **A painted area**: subclass `Designator_PhobosProtectionArea`.
- **A dose before going in**: `preventiveHediffs` names conditions (any drug giving one counts); `preventiveStats` names stats (any
  medical drug whose condition raises one counts, found by effect). `ProtectionLine.DoseAllowed` lets a content mod refuse a dose,
  as D'thorga Medical does for its safety and reserve.
- **Who stops at the line**: colonists fetch and put on gear, judged by its effect, and take it off on the way out. Animals,
  prisoners, guests and drafted colonists cross as they are. The alert **Unprotected behind the line** names everyone of the
  colony's standing behind a line without enough protection.
- **The patch is D'thorga Medical's.** Its patches call `ProtectionLine.BeforeStep`, `AfterStep` and `AllowsCell` for every
  kind of line, yours included. [The design](development/archive/radiation-control-line.md) has the detail.

## Parts bills

Say what a thing you build is made of **by role**, and let other mods' parts fill a role when they are installed. The target's own
`costList` keeps only its shell (steel and the like); at start-up each role is filled from the role supplies and the result becomes
the target's cost. Nothing is saved.

**A thing with a bill costs what the bill says.** If your mod's start-up code (a `[StaticConstructorOnStartup]` class) changes a
billed thing's `costList`, the change is undone once all start-up code has run, and the log names the thing. To change such a cost,
patch the shell in XML, or add a role or a substitute. From our own Defs:

```xml
<Phobos.Framework.Bills.PhobosRoleSupplyDef>
  <defName>PhobosPartSupply_FuelTank</defName>
  <label>fuel tank</label>
  <roles><li>FuelTank</li></roles>
  <materials>                                    <!-- ours, where we have no item; or <item> and <itemCount> -->
    <Steel>30</Steel>
    <ComponentIndustrial>1</ComponentIndustrial>
  </materials>
  <substitutes>                                  <!-- each: thing, count, optional minSize and maxSize -->
    <li MayRequire="rimthunder.core"><thing>ComponentFuelTank</thing></li>
    <li MayRequire="oskarpotocki.vanillavehiclesexpanded"><thing>VVE_CarFuelTank</thing></li>
  </substitutes>
</Phobos.Framework.Bills.PhobosRoleSupplyDef>

<Phobos.Framework.Bills.PhobosBillDef>
  <defName>PhobosBill_DepotBay</defName>
  <label>depot bay parts</label>
  <target>PhobosVehicles_DepotBay</target>       <!-- any ThingDef the player builds, or a vehicle's blueprint -->
  <parts>
    <FuelTank>1</FuelTank>
    <FuelPump>1</FuelPump>
  </parts>
</Phobos.Framework.Bills.PhobosBillDef>
```

- **A staged build's stages have bills too** (D'thorga Framework 0.934.0): `PhobosStageBillDef` is the same with `<stage>`, the first
  being 1, and its target is the staged frame or the vehicle that carries `CompProperties_PhobosHullYard`. The stage's own `cost` keeps its
  shell, and needs at least one good. [Ships in a dock](modding/ships-in-a-dock.md) has the rest of a build in stages.
- A bill may also give a `size` (kilograms for a vehicle, read against the substitutes' `minSize` and `maxSize`) and `tags`.
- A role supply may scale its item by size (`itemCountBySize`) or cover a whole build with one kit (`coversWholeBuild`).
- XML alone is enough; [the parts bills record](development/archive/parts-bills.md) has the rules.
- The player's **Parts for building** setting chooses between other mods' parts where installed and always ours.

## Building upgrades

A placed building can take upgrades a builder fits, in XML alone. Give the building the comp, then write each upgrade. An item can
carry the comp too: it takes upgrades while it lies on a home of the player's, and keeps them when carried; a satellite's payload
takes them up into orbit ([the satellite kit](modding/satellite-kit.md)):

```xml
<!-- On the building's ThingDef, in its comps: -->
<li Class="Phobos.Framework.Upgrades.CompProperties_PhobosBuildingUpgrades" />

<Phobos.Framework.Upgrades.PhobosBuildingUpgradeDef>
  <defName>MyMod_FasterPump</defName>
  <label>faster pump</label>
  <description>What the player reads in the Upgrades window.</description>
  <buildings><li>MyMod_Pump</li></buildings>     <!-- each must carry the comp above -->
  <costList><Steel>15</Steel></costList>         <!-- brought by builders before the work -->
  <work>600</work>                               <!-- the game's work units, as WorkToBuild -->
  <constructionSkill>4</constructionSkill>
  <researchPrerequisite>Electricity</researchPrerequisite>  <!-- optional -->
  <prerequisite>MyMod_OtherUpgrade</prerequisite>           <!-- optional: must be fitted first -->
  <grants><li>MyMod_CanDoThing</li></grants>                <!-- abilities your comp asks for -->
  <figures>                                                 <!-- figures your comp reads -->
    <li><name>pumpPerHour</name><value>60</value></li>
  </figures>
  <refundShare>0.5</refundShare>                 <!-- share of materials back when taken off -->
  <overlay>                                      <!-- optional picture drawn over the building -->
    <texPath>MyMod/PumpCable</texPath>
    <graphicClass>Graphic_Single</graphicClass>
  </overlay>
  <iconPath>MyMod/Upgrades/FasterPump</iconPath> <!-- optional small picture beside its words (0.972.0) -->
</Phobos.Framework.Upgrades.PhobosBuildingUpgradeDef>
```

Your own comp reads it from `parent.GetComp<CompPhobosBuildingUpgrades>()`: `Grants("MyMod_CanDoThing")` and
`Figure("pumpPerHour", yourDefault)`. Both cost one lookup and allocate nothing. **Where two fitted upgrades set the same figure the
larger is used, never the sum**, so name figures so that larger is better ("noiseFigureReductionDb", not "noiseFigureDb").

**One that stays inside** its building changes nothing you can see, so give it an `iconPath`: a square picture of the part, 128 pixels,
drawn on its card in the Upgrades window and in the in-game guide.

**Upgrades that show.** `overlay`, above, is one picture always added. Where the picture depends on what else is fitted, or takes
the place of the building's own, put the pictures on the building:

```xml
<modExtensions>
  <li Class="Phobos.Framework.Upgrades.PhobosUpgradeLooksExtension">
    <looks>
      <li>
        <with><li>MyMod_TallerTower</li></with>        <!-- all of these fitted -->
        <without><li>MyMod_OtherHead</li></without>    <!-- none of these; optional -->
        <texPath>MyMod/PumpTall</texPath>
        <drawSize>(1.5,3)</drawSize>
        <drawOffset>(0,0,0.75)</drawOffset>
        <altitude>0.02</altitude>                      <!-- over the building's picture; below 0 is under it -->
        <replaces>true</replaces>                      <!-- in place of the building's own picture; default false -->
      </li>
    </looks>
  </li>
</modExtensions>
```

- They cost nothing a frame, and one picture serves every facing.
- **A building too large for one sharp picture** is laid out from small parts instead: [picture layouts](modding/picture-layouts.md).
- **The Upgrades window draws the building with each upgrade on it** from the same list, with nothing more to write.
- A building that draws itself in code implements `IPhobosUpgradePicture`: give back your pieces for an `UpgradeView`, and draw the
  map from the same ones.
- A comp that can say what an upgrade would do to this very building implements `IPhobosUpgradeNote`. Ask the view for figures
  (`view.Figure("pumpPerHour", yours)`), not the comp: the answer then holds for a building as it is or as it would be.

**Retiring an upgrade**: `<offered>false</offered>`. Nobody can order it, and whoever has it keeps it and can take it off. **Never
delete the Def.**

**Hearing a change.** When an upgrade is fitted or taken off, every comp on the building receives
`CompPhobosBuildingUpgrades.ChangedSignal` through the game's own `ReceiveCompSignal`. A comp that keeps anything worked out from the
figures marks it stale there, instead of checking every tick:

```csharp
public override void ReceiveCompSignal(string signal)
{
    if (signal == CompPhobosBuildingUpgrades.ChangedSignal) cached = null;
}
```

**Service yard equipment** (with Vehicle Framework): a building with `Phobos.VehicleSystems.PhobosYardEquipmentExtension` in its
`modExtensions` adds its `cells` to the allowance of a service yard it stands beside; `required` marks the kind a yard cannot be without
(our dyno bay).

## Machines that work by real chemistry (Framework 0.438.0)

A building of yours may have vessels, heat, reactions, parts that wear, gas pipes and a window that shows it cut open, all from XML.
The code is here and the data is D'thorga Chemistry's: [D'thorga Chemistry for modders](modding/chemistry.md) shows how.

## Machines that wear, warm and are looked after

Readings that move as a building works, stages that act on it, builders who put it right, and a Machine tab: one system Def and a comp, in
XML. [Machines](modding/machines.md) has every field and an example mod with no code.

## Linking like another building (Framework 0.257.0)

Many mods add their bedside facilities to the game's hospital bed by its name, so a new bed misses them all. Give your building this
extension and it takes every facility the named building can link to, from any mod, and any stat the named building has that yours
lacks (your own figures always stand):

```xml
<modExtensions>
  <li Class="Phobos.Framework.Buildings.PhobosLinksLikeExtension">
    <like>HospitalBed</like>
    <missingStats>true</missingStats>   <!-- optional, the default; false takes facilities only -->
    <onlyStats>                         <!-- optional (0.259.0): only facilities that change one of these -->
      <li>MedicalTendQualityOffset</li>
    </onlyStats>
  </li>
</modExtensions>
```

- With `onlyStats`, a facility is taken only when its own Def offsets one of the listed stats: our hyperbaric chamber takes a
  hospital bed's facilities that better tending or immunity and leaves its comfort furniture. A facility taken brings all its offsets.
- The load line says how many buildings, facilities and stats were taken.

## Water and pipes beneath things (with Dubs Bad Hygiene)

`PhobosFramework.Hygiene` is a separate assembly that loads only with Dubs Bad Hygiene; **never reference it from a core assembly**.

- **Drawing water**: `Phobos.Framework.Hygiene.PlumbingFeed`, one per building, held by the building's comp and never saved. Its
  `TryPull(building, litres, out quality)` draws from plumbing under or beside the building; `Check(building, litres)` says what a
  draw would find without drawing; the static `TryPullFrom(net, litres, out quality)` draws from a net the caller already knows (a
  fixture's own pipe). Each answers with a `WaterDraw`: `Flowing`, `NoPlumbing` (no net with a water tower) or `TowersEmpty`.
  `PlumbingFeed.LiteMode` is true in Dubs' lite mode, which has no plumbing at all. It only reads the plumbing, and deletes none
  under a building as Dubs' own pipe comps do. D'thorga Factory Additions' machines and Medical's electrolyser use it.
- **Pipes beneath a building**: give it `Phobos.Framework.Hygiene.CompProperties_PhobosPipeUnderlay` (one optional field, `onlyWithThirst`: lay
  nothing while Dubs' thirst is off, for a building whose only use for water is drinking). Every cell of its
  footprint that has no pipe gets Dubs' **hidden** plumbing, so a pipe touching any side connects and a run passes through. It never
  touches a pipe it did not lay, lays nothing in lite mode, and leaves ordinary hidden pipe if the mod is removed. The service
  underneath is `Phobos.Framework.Persistence.PipeUnderlay`.
- **Water for whoever lies in a bed**: give a building that is linked to beds (the game's `CompProperties_Facility`)
  `Phobos.Framework.Hygiene.CompProperties_PhobosBedWater`, beside the pipes above. Below `drinkBelow` (0.75) someone in the bed is given a
  drink back to full, at `litresPerFullThirst` (1.5) for a whole thirst, while the building has power, if it needs any. `reach` says whom:
  `Bed` (everyone in the linked bed), `Beside` (a head against its side) or `Above` (the one it stands over). It does nothing while thirst
  is off, and needs no tick of its own building's.

  ```xml
  <li Class="Phobos.Framework.Hygiene.CompProperties_PhobosBedWater"><reach>Beside</reach></li>
  <li Class="Phobos.Framework.Hygiene.CompProperties_PhobosPipeUnderlay"><onlyWithThirst>true</onlyWithThirst></li>
  ```
- **A comp of yours on another author's building** can implement `Phobos.Framework.Environment.ISteadyLook` and join
  `MapRegistry<ISteadyLook>` as it spawns (and leave it as it despawns): its map looks at it once every 250 ticks, whatever the building does
  with its own ticks. This part is in the core and needs no Dubs Bad Hygiene.
- **Vehicles** lay the same while parked: see [pipes beneath a vehicle](vehicle-systems-modding.md#pipes-beneath-a-vehicle).

[Pipes and conduits beneath our things](development/archive/network-underlays.md) has the design and every thing of ours that lays them.

## Large blasts (Framework 0.218.0)

A blast that removes buildings, such as a nuclear strike, should not hit a vehicle as if it were a body.
`Phobos.Framework.Environment.LargeBlasts` lets any blast ask first. Nothing here needs Vehicle Framework.

- **Asking:** before you hit a thing, call `LargeBlasts.TakerFor(thing)`. Where it returns a taker, describe the blast at that thing
  in a `LargeBlastHit` (its band, fireball, blast or thermal; `Wind` and `Heat` from 0 to 1, 1 at the fireball's edge; a pulse amount,
  the launcher and the weapon) and call `taker.Take(thing, hit)`. Where it returns null, hit the thing as before.
- **What comes back:** a `LargeBlastOutcome` saying whether the thing is gone, wrecked, battered or pulsed, who inside was killed
  (treat their bodies as yours) and who is still inside with the share of the radiation dose the hull lets through (give the dose
  yourself; the Framework has no radiation model of its own).
- **Shelter:** `taker.Sheltered(thing, cell => yourRule(cell))` judges a thing over every cell it stands on.
- **Vehicles** register a taker by themselves when D'thorga Framework's vehicle part loads; its figures are in
  `PhobosVehicleBlastRulesDef` (`PhobosVehicleBlastRules`), all authored and patchable in XML. D'thorga Patches' strike uses it.
  The design and its sources: [nuclear strikes, vehicles and people](development/world/nuclear-strike-effects.md).
- **A taker of your own** implements `ILargeBlastTaker` and calls `LargeBlasts.Register` once at startup.

## How tall a building stands (Framework 0.1020.0)

**One line on a building's Def says how high its top is, in metres:**

```xml
<li Class="Phobos.Framework.Buildings.CompProperties_PhobosHeight">
  <metres>35</metres>
  <top>(0, 0, 4.2)</top>
</li>
```

- **From 30 m it carries steady red lights** in the dark and in fog, with more part way up above 45 m. `top` is where they stand: its top, in
  cells from the middle of its picture, with the building facing north.
- **An upgrade with the figure `heightMetres`** makes it taller.
- **Don't add it to a radio mast, a dish or a radar of ours**: those have their height already, and a second one is a config error.
- In C#, `TallThings.On(map)` lists every tall thing on a map, and `TallThings.Of(thing)` or `Of(def)` says how tall one is. A comp of your
  own joins the list with `IPhobosTall`.
- **Aircraft on our flight mind it** (Framework 0.1021.0): they pass 20 m over it, are refused a low run through it, and land more steeply
  and slowly within 15 cells of one of 20 m or more. Nothing is ever struck.

## A works seen from far (Framework 0.1021.0)

**A building whose smoke, steam or light can be seen from far tells others that a works runs there.** Our chemistry plants do it by
themselves: a `Smoke` or `Steam` look in a plant's `PhobosPlantDef` takes `riseMetres`, how far it stands above the building at full work
(25 m unless you say). A look with `without` stops once that upgrade is fitted, which is how a filter hides one.
A machine of your own implements `IPhobosPlume` and calls `Plumes.Join` and `Plumes.Leave` as it comes and goes.

- **By day** the top of the plume is seen, at 3.57 km for the root of each metre, from a lookout 10 m up. **By night** only light is.
- **Rain, snow and fog hide it.** What is learnt is one more thing a faction knows, and it is forgotten after ten days.

## Bulk goods: bins, silos and loose grain (Framework 0.182.0)

A building with a bulk store (`CompProperties_PhobosBulkStore`) holds loose goods by the kilogram, not as stacks: a field bin, a silo.
The player pours it into another hold within reach (a combine's tank, a chaser bin) or onto the ground beside it, and loads it from
stacks lying within reach. Its contents age at the building's temperature, and an aired store slows spoiling while it has power.

- **It needs Vehicle Framework active** (since Framework 0.949.0): bulk goods ship in the Framework's vehicle part, as the tanks
  they pour into do. Your mod lists Vehicle Framework in its `modDependencies`, and C# of yours refers to `PhobosFramework.Vehicles.dll`.
- **Give the building `<tickerType>Rare</tickerType>`.** The store ages, pours and loads only on its rare tick.
- **What a store takes in is chosen by effect, not by name**: whatever a crop (never a tree) yields as its harvest, and any item whose
  Def carries `PhobosBulkGoodsExtension`. Only stackable items go in; steel, weapons and bodies never do.
- **No pawn fills it.** Pours and loads are the player's buttons (Pour, Load, Stop), shown only on the player's own stores.
- **Destroyed or deconstructed, it spills** what it held as up to 40 heaps around where it stood, and names the rest as lost.
- The words (buttons, inspect lines, messages) are the Framework's own; you need no Keyed text.

The field bin and the grain silo, from `mods/PhobosFarming/Common/Defs/Phobos/Farming/Buildings_GrainStores.xml` (trimmed):

```xml
<ThingDef ParentName="BuildingBase">
  <defName>PhobosFarming_Silo</defName>
  <tickerType>Rare</tickerType>                  <!-- required: the store works on its rare tick -->
  <comps>
    <li Class="CompProperties_Power">
      <compClass>CompPowerTrader</compClass>     <!-- its fan: airedSpoilFactor applies only while this has power -->
      <basePowerConsumption>300</basePowerConsumption>
    </li>
    <li Class="CompProperties_Flickable" />
    <li Class="Phobos.Framework.Bulk.CompProperties_PhobosBulkStore">
      <capacityKg>60000</capacityKg>
      <mixesProducts>true</mixesProducts>
      <pourKgPerSecond>80</pourKgPerSecond>
      <reachCells>2</reachCells>
      <airedSpoilFactor>0.25</airedSpoilFactor>  <!-- lasts four times as long while powered (authored) -->
    </li>
  </comps>
</ThingDef>
```

| Field | What it does (default) |
| --- | --- |
| `capacityKg` | How much it holds, in kilograms (25000). Authored |
| `mixesProducts` | Whether it holds several products at once; false keeps it to one at a time, as a combine's tank (true) |
| `pourKgPerSecond` | How fast its spout or auger moves goods, in kilograms a second of game time, out or in (60). Authored |
| `reachCells` | How many cells beyond its footprint its auger reaches, to another hold or to stacks on the ground (1) |
| `airedSpoilFactor` | The share of the normal spoiling rate while its own `CompPowerTrader` has power; 1 for a store with no fan (1). Below 1 with no power comp, it is never aired. Authored |

**Loose goods no crop yields** (seed grain, from `mods/PhobosFarming/Common/Defs/Phobos/Farming/Items_Seed.xml`): put the extension, with
no fields, on the item's own ThingDef.

```xml
<modExtensions>
  <li Class="Phobos.Framework.Bulk.PhobosBulkGoodsExtension" />
</modExtensions>
```

Gotchas:

- Loading from the ground never reaches through a wall or into fog: it takes only stacks in the same room as the spout, and never
  forbidden ones.
- The list of loose goods is worked out once, the first time it is asked for. From C#, `BulkPour.CountAsLoose(def)` adds a product
  that no Def marks (another mod's second harvest product).
- A hold of your own that is not this comp (a vehicle's tank) implements `Phobos.Framework.Bulk.IBulkHold`, registers on its map with
  `BulkPour.Register`, and calls `BulkPour.Step` from its rare tick; the Framework's vehicle grain tank is the worked example.

## Standby power (Framework 0.222.0)

Powered buildings draw their full power only while in use, and a share of it (10% by default, a setting) while idle; an indoor light goes
dark when no one awake is in its room. **You normally write nothing**: at start-up the Framework finds every building it looks after by
what it is and does, and puts `CompProperties_PhobosStandby` on it in code. Write XML only to keep a building out, or to take in one it
would miss.

- **Never add `CompProperties_PhobosStandby` yourself**; use the extension below.
- It looks only at buildings powered by the game's own `CompPowerTrader`, exactly (a subclass, a generator or a battery manages its own
  draw), whose listed draw is above zero.
- **It stands down entirely while LightsOut or Turn It On and Off - RePowered is active.** On one building, it stands down by itself
  if another mod writes that building's draw.
- Only the player's buildings are put on standby. Nothing is saved, and it runs once a second of game time, never every tick.

How it finds each kind by itself:

| Kind | Found by | In use while |
| --- | --- | --- |
| `Door` | a `Building_Door` | it stands open |
| `Turret` | a `Building_Turret` | it has a target (it still fires on standby) |
| `Machine` | a `Building_WorkTable` or `Building_ResearchBench` | someone's job is at it and they are there (at its interaction spot, or beside it) |
| `Grower` | a `Building_PlantGrower` | anything grows in it |
| `Facility` | a building with `CompFacility` | a bed it serves is occupied, or a building it serves is in use |
| `Watch` | a building with a `joyKind` (a television) | someone is watching it |
| `Light` | a plain `Building` with a glower, no overlight (not a sun lamp), no schedule and `tickerType` Never | someone awake is in its room; outdoors, always lit |

To keep a building of yours out, or take one in as a kind it would not find (the field names are from
`src/PhobosFramework/Power/CompPhobosStandby.cs`; no shipped Def uses the extension):

```xml
<modExtensions>
  <li Class="Phobos.Framework.Power.PhobosStandbyExtension">
    <never>true</never>        <!-- this building always draws its full power -->
  </li>
</modExtensions>

<modExtensions>
  <li Class="Phobos.Framework.Power.PhobosStandbyExtension">
    <kind>Machine</kind>       <!-- one of the kinds in the table above -->
  </li>
</modExtensions>
```

| Field | What it does (default) |
| --- | --- |
| `never` | Keeps standby power off this building, whatever it is (false) |
| `kind` | Takes the building in as this kind, where it would not be found by itself (none: found by what it is) |

Gotchas:

- `kind` does not get past the power check: the building still needs exactly `CompPowerTrader` and a draw above zero.
- A `Light` idles at no draw at all, whatever the player's standby share, glower or not.
- The player's settings, under **Standby power** in D'thorga Framework's settings: **Idle buildings use less power** (the master
  switch, on), **Lights go dark in empty rooms**, **Workbenches, research benches and televisions**, **Turrets, hydroponics and
  monitors**, **Powered doors** (each on), **Power on standby** (10%) and **Animals turn the lights on** (off).

## What a radioisotope generator gives while it is packed (Framework 0.447.0)

`CompPhobosRadioisotope.WattsNow` is what a generator makes at its age, in watts, **standing or packed**, and 0 once its capsule is
cracked. Use it when a packed one works somewhere that is not a map, as the Radio Framework's far radar sites do. Find the comp on
the thing inside: `thing.GetInnerIfMinified().TryGetComp<CompPhobosRadioisotope>()`.

---

## Lamps that wait for the dark, heaters that wait for the cold

Two small comps for fuelled things that should burn only when wanted. Neither needs another mod.

- **Both need the game's `CompRefuelable` with `<consumeFuelOnlyWhenUsed>true</consumeFuelOnlyWhenUsed>`**: each marks the fuel used
  only on the ticks it burns.
- **Give the thing `<tickerType>Normal</tickerType>`.** Both count fuel by the tick.
- A switch (`CompProperties_Flickable`) is optional: switched off, neither burns.

### A light that lights only in the dark (Framework 0.231.0)

`CompProperties_PhobosNightLight` sits beside the game's own `CompProperties_Glower` and keeps it dark while the sky is light. A lantern
burns its fuel only while lit. The camp lantern and the 12-volt camp light, from
`mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Accessories_Camp.xml` (trimmed):

```xml
<!-- The camp lantern: chemfuel, lit at dusk, a little warmth. -->
<tickerType>Normal</tickerType>
<comps>
  <li Class="CompProperties_Refuelable">
    <fuelConsumptionRate>2.0</fuelConsumptionRate>   <!-- a day of burning, so about one a night (authored) -->
    <fuelCapacity>5.0</fuelCapacity>
    <consumeFuelOnlyWhenUsed>true</consumeFuelOnlyWhenUsed>
    <fuelFilter><thingDefs><li>Chemfuel</li></thingDefs></fuelFilter>
  </li>
  <li Class="CompProperties_Glower">
    <glowRadius>7</glowRadius>
    <glowColor>(184,136,83,0)</glowColor>
  </li>
  <li Class="CompProperties_Flickable" />
  <li Class="Phobos.Framework.Environment.CompProperties_PhobosNightLight">
    <heatPerSecond>2</heatPerSecond>                 <!-- a flame of about a hundred watts (authored) -->
  </li>
</comps>

<!-- The 12-volt camp light: no fuel; lit only while its vehicle's battery runs the camp lights load. -->
<li Class="Phobos.Framework.Environment.CompProperties_PhobosNightLight">
  <supplied>true</supplied>
  <watts>10</watts>
</li>
```

| Field | What it does (default) |
| --- | --- |
| `darkBelow` | It lights below this much daylight, the game's sky glow from 0 to 1 (0.5, dusk). Authored |
| `heatPerSecond` | Warmth while lit, as the game's heat pushers give it; 0 for none (0). Authored |
| `heatPushMaxTemperature` | The warmth stops at this temperature, °C (20) |
| `supplied` | Fed from elsewhere: lit only while its feeder says it has power (false) |
| `watts` | What it draws while lit, for its feeder to count (0). Authored |

- **`supplied` needs a feeder, or the light stays dark.** The only feeder is D'thorga Framework's vehicle part (camp lights on a
  vehicle's battery, with Vehicle Framework). A mod of yours can be one from C#: set `CompPhobosNightLight.Supply` (and optionally
  `DarkWhy`, the player's reason it is dark); there is one feeder, and the last set wins.

### A heater that burns only in the cold (Framework 0.122.0)

`CompProperties_PhobosBurnWhenCold` marks a fuelled heater's fuel used only while it is switched on, fuelled and colder than
`belowCelsius` where it stands. The warmth itself is the game's heat pusher. The camp heater, from the same file (trimmed):

```xml
<tickerType>Normal</tickerType>
<comps>
  <li Class="CompProperties_Refuelable">
    <fuelConsumptionRate>2.0</fuelConsumptionRate>
    <fuelCapacity>10.0</fuelCapacity>
    <consumeFuelOnlyWhenUsed>true</consumeFuelOnlyWhenUsed>
    <fuelFilter><thingDefs><li>Chemfuel</li></thingDefs></fuelFilter>
  </li>
  <li Class="CompProperties_HeatPusher">
    <compClass>CompHeatPusherPowered</compClass>
    <heatPerSecond>21</heatPerSecond>
    <heatPushMaxTemperature>15</heatPushMaxTemperature>  <!-- the same as belowCelsius -->
  </li>
  <li Class="CompProperties_Flickable" />
  <li Class="Phobos.Framework.Environment.CompProperties_PhobosBurnWhenCold">
    <belowCelsius>15</belowCelsius>
  </li>
</comps>
```

| Field | What it does (default) |
| --- | --- |
| `belowCelsius` | It burns fuel below this temperature where it stands, °C (15, Billy's tent heater). Authored |

- **Set the heat pusher's `heatPushMaxTemperature` to `belowCelsius`.** The comp governs only the fuel: above `belowCelsius` it burns
  nothing, so a heat pusher with a higher ceiling would warm for free in between.
- Also used by D'thorga Vehicles' field kitchen (`mods/PhobosVehicles/Defs/Phobos/Vehicles/FieldKitchen/Buildings_FieldKitchen.xml`).

## How wet the ground is (Framework 0.204.0)

The Framework keeps one figure per map for how wet its open ground is, from 0 (dry) to 1 (soaked): wetted by the game's rain, dried by
outdoor temperature, daylight and wind. Under a roof it always reads 0. Vehicles' grip and an aircraft's landing ground read it, and so
does **Rain soaks open fields** (a player setting, off by default), which makes soaked open ground more fertile.

**`PhobosGroundWetnessRulesDef` is a rules Def: the first one loaded wins** (see `PhobosRulesDef` in
[Shared helpers](#shared-helpers)). **Never add a second one; patch the Framework's figures.** Its Def, from
`mods/PhobosFramework/Common/Defs/Phobos/Framework/GroundWetness.xml`:

```xml
<Phobos.Framework.Environment.PhobosGroundWetnessRulesDef>
  <defName>PhobosFramework_GroundWetnessRules</defName>
  <label>ground wetness rules</label>
  <soakHours>1</soakHours>
  <dryHours>10</dryHours>
  <frozenFactor>0.1</frozenFactor>
  <nightFactor>0.4</nightFactor>
  <passTicks>250</passTicks>
  <soakedFertilityFactor>1.8</soakedFertilityFactor>
</Phobos.Framework.Environment.PhobosGroundWetnessRulesDef>
```

To change a figure, in your `Patches` folder:

```xml
<Operation Class="PatchOperationReplace">
  <xpath>Defs/Phobos.Framework.Environment.PhobosGroundWetnessRulesDef[defName="PhobosFramework_GroundWetnessRules"]/dryHours</xpath>
  <value><dryHours>16</dryHours></value>
</Operation>
```

| Field | What it does (default) |
| --- | --- |
| `soakHours` | Hours of ordinary rain (the game's rain rate 1) that soak dry ground; gentler rain takes longer in proportion (1) |
| `dryHours` | Hours soaked ground takes to dry at 20 °C, in full daylight and the game's ordinary wind (10) |
| `frozenFactor` | The drying pace at or below freezing, against the 20 °C pace (0.1) |
| `nightFactor` | The drying pace in full darkness, against full daylight (0.4) |
| `passTicks` | Game ticks between updates of a map's figure; 2,500 is an in-game hour (250) |
| `soakedFertilityFactor` | With **Rain soaks open fields** on and no mod keeping the soil's water: how many times as fertile soaked open ground is, falling in a straight line to 1 as it dries (1.8, Dubs Bad Hygiene's own default irrigation strength) |

Every figure is authored, shaped to agree with Realistic Rain's puddles.

- **Reading it from C#**: `MapComponent_PhobosGroundWetness.At(map, cell)` (0 under a roof or off the map) or `OpenOn(map)` for the
  open ground.
- With Dubs Bad Hygiene active, **Rain soaks open fields** fills Dubs' own irrigation instead, and `soakedFertilityFactor` is not used:
  a field never gets the bonus twice.
- Safe to add mid-game: a map with no saved figure starts dry.

## Radiation bursts from blasts (Framework 0.358.0)

A weapon whose Def carries `PhobosRadiationBurst` gives everyone of flesh on the map a prompt radiation dose at the flash: the full
`graysAtEdge` in the open out to the burst's edge, then falling by the inverse square and by the air beyond it. Cover cuts it (roofs,
stone walls and rock; a vehicle by its hull's share). It may also leave fallout on the ground. The player's people dosed are told in
one letter.

- **It needs D'thorga Medical's radiation model, switched on.** Without it, a burst does nothing at all, fallout included.
- **Where it fires by itself**: a ThingDef with the game's explosive comp (traps, charges, a boiler that blows up) or an explosive
  projectile (a shell). D'thorga Patches fires it for Combat Extended's shells, IRBM's warheads and DMS Legion's support types. On any
  other kind of Def, nothing fires it unless your code calls `RadiationBursts.Burst`.
- **Usually you add it to another mod's Def with a patch.** The nuclear boiler, from
  `mods/PhobosPatches/Mods/ChangzhengPower/Patches/RadiationBursts_NuclearBoiler.xml`:

```xml
<Operation Class="PatchOperationAddModExtension">
  <xpath>Defs/ThingDef[defName="RefuseNuclearBoiler"]</xpath>
  <value>
    <li Class="Phobos.Framework.Health.PhobosRadiationBurst">
      <kind>Nuclear</kind>
      <edgeRadius>28</edgeRadius>             <!-- authored: 40 Gy in the open to 28 cells, about 7.9 Gy at 56, 1.7 at 100 -->
      <graysAtEdge>40</graysAtEdge>
      <airLength>120</airLength>
      <falloutDays>3~10</falloutDays>
      <falloutGraysPerHour>1</falloutGraysPerHour>
      <onlyWithFuel>true</onlyWithFuel>        <!-- empty of its charges, it is an ordinary blast -->
    </li>
  </value>
</Operation>
```

A burst from orbit, the same dose everywhere and through built roofs (IRBM's Gamma-Ray Burst, from
`mods/PhobosPatches/Mods/IRBM/Patches/Phobos/RadiationBursts.xml`):

```xml
<li Class="Phobos.Framework.Health.PhobosRadiationBurst">
  <kind>Nuclear</kind>
  <wholeMap>true</wholeMap>
  <graysAtEdge>50</graysAtEdge>
  <buildingsShield>false</buildingsShield>
</li>
```

| Field | What it does (default) |
| --- | --- |
| `kind` | `Nuclear` (a fission or fusion weapon) or `Antimatter` (annihilation's gamma rays, a sci-fi extrapolation); each has its own player setting (`Nuclear`) |
| `edgeRadius` | Cells from the centre within which everyone in the open takes `graysAtEdge`; 0 uses the thing's own explosion radius, at least 1 (0) |
| `graysAtEdge` | The dose in the open at the edge, in grays; with `wholeMap`, the dose everywhere (10) |
| `airLength` | Cells of air that cut the dose to about a third, on top of the inverse square (60) |
| `wholeMap` | The same dose everywhere on the map, with no centre (false) |
| `buildingsShield` | Whether built roofs and walls shield; rock always does (true) |
| `falloutDays` | Whether it leaves fallout, a range; 0 for none. Only Dubs Rimatomics' sky and plants last these days: our fallout on the ground fades until it is negligible (0) |
| `falloutGraysPerHour` | The fallout's dose rate in the open at the first hour, in grays an hour, falling by the 7:10 rule, on the plume's axis at ground zero (0) |
| `falloutPattern` | How the fallout lies on the ground: the table below (left out: the defaults there) |
| `onlyWithFuel` | Only while the thing's `CompRefuelable` holds at least one unit (false) |

Every figure is authored; the shape of the fall-off is the real one.

- **Give fallout both fields.** With `falloutDays` but no `falloutGraysPerHour`, no fallout of ours is laid; only Dubs Rimatomics'
  fallout condition (its sky and plants), where that mod is active.

### How fallout lies on the ground (Framework 0.390.0)

Fallout lies round the burst and in a plume downwind, on a wind rolled when it comes down, with patchy hot spots and a little
everywhere. Each person takes the rate on their own cell, cut by their cover. It fades by the 7:10
rule until its hottest cell is under 10 µGy an hour; nothing ends it on a set day. The player sees it with the fallout overlay (bottom
right), with Dubs Rimatomics once its Geiger research is done (`Dosimeter.CanSeeFallout`). `falloutPattern`, every field optional:

```xml
<falloutPattern>
  <groundZeroRadius>0</groundZeroRadius>  <!-- 0: the burst's edge -->
  <plumeLength>70</plumeLength>
  <plumeWidth>8</plumeWidth>
</falloutPattern>
```

| Field | What it does (default) |
| --- | --- |
| `groundZeroRadius` | Cells at which the heavy ground round ground zero falls to about a third; 0 for the burst's edge (0) |
| `plumeLength` | Cells downwind in which the plume falls to about a third (100) |
| `plumeWidth` | The plume's half-width where it leaves ground zero, in cells (12) |
| `plumeSpread` | How much wider it grows each cell downwind (0.3) |
| `patchiness` | Hot and cold patches from 1 minus this to 1 plus this times the rate around them (0.4) |
| `patchSize` | About how wide a patch is, in cells (14) |
| `everywhere` | The share of the rate on every cell, upwind too (0.03) |

- **From code**, `FalloutFields.Lay(map, rate, centre, pattern, edge, source)` lays a fall at a cell and
  `FalloutFields.DriftIn(map, rate, fromTile, pattern, source)` one drifting in from another tile; `FalloutFields.RateOn(map, cell)`
  reads the rate in the open on a cell.
- **The old `Lay(map, rate, days, source)` is obsolete**: it lays at the map's middle and ignores the days, until the next version
  that raises the first number.
- The player's settings, in D'thorga Framework's: **Radiation from nuclear blasts** and **Radiation from antimatter blasts**, both on.
- A burst that reaches across half the map or more first brings out people a mod keeps off the map (next section).
- To try one without building the weapon, the dev action **Framework: radiation burst at cell (choose a weapon)** gives any carrying
  Def's burst at the clicked cell.

## People kept off the map (Framework 0.364.0)

Some mods keep people off a map, despawned: Custom Base Framework keeps much of a base's garrison in its reserve. Before a burst that
reaches across half the map or more (above), and before D'thorga Patches' nuclear strike, the Framework calls each such mod's own
method to put them back. A `PhobosHeldPawnsDef` names the map component and its method; **another modder adds a row the same way, with
no code**. From `mods/PhobosFramework/Common/Defs/Phobos/HeldPawns.xml`:

```xml
<Phobos.Framework.Environment.PhobosHeldPawnsDef>
  <defName>PhobosHeldPawns_CustomBaseFrameworkReserve</defName>
  <label>Custom Base Framework's reserve</label>
  <componentClass>CustomBaseFramework.Reserve</componentClass>
  <bringOutMethod>AllesAbsetzen</bringOutMethod>
</Phobos.Framework.Environment.PhobosHeldPawnsDef>
```

| Field | What it does (default) |
| --- | --- |
| `componentClass` | The map component that holds the people, by its full class name; a subclass counts (empty) |
| `bringOutMethod` | That component's own **public instance** method, taking nothing, that puts everyone it holds back on the map (empty) |

- **Every row is used**; it is not a rules Def. A row whose class is not found (its mod is not active) is passed over silently.
- A method that is gone, or not public, instance and without parameters, is not called: the log warns, naming the row. Names in
  another author's code can change with their updates.
- Any other map component found holding living people is named once in the log, with how many it holds, so a row can be written
  for it.

## Topping up machines (Framework 0.134.0)

Some machines hold a store of material and offer only a right-click order to fill it (a drone platform's steel). A `PhobosTopUpDef` names
the comp that holds the store, and where on it to read how much more it wants and of what. Then colonists doing Hauling work keep every
such building topped up, a mechanitor does the same for mechanoids that carry one (Smithing work, as mech repair), and haulers do it
for Vehicle Framework vehicles. From
`mods/PhobosPatches/Mods/Fortified/Defs/TopUp_Fortified.xml`:

```xml
<Phobos.Framework.TopUp.PhobosTopUpDef>
  <defName>PhobosTopUp_FortifiedMechPlatform</defName>
  <label>drone platform</label>
  <compClass>Fortified.CompMechPlatform</compClass>
  <wantedMember>AmountToAutofill</wantedMember>
  <ingredientMember>Props.fixedIngredient</ingredientMember>
  <leastLoadMember>CostPerPawn</leastLoadMember>
  <capacityMember>Props.maxIngredientCount</capacityMember>  <!-- these two together let the player's fill level ask for more -->
  <heldMember>IngredientCount</heldMember>
</Phobos.Framework.TopUp.PhobosTopUpDef>
```

| Field | What it does (default) |
| --- | --- |
| `compClass` | The comp that holds the store, by its full class name; a subclass counts. **It must keep its own store** (an `IThingHolder`) (empty) |
| `wantedMember` | On the comp: how much more it wants now, a whole number. Dots walk into members (`Props.count`) (empty) |
| `ingredientMember` | On the comp: the material it wants, a ThingDef (empty) |
| `leastLoad` | The least it must want before a hauler walks for it; an order by hand ignores it (1). Authored per machine |
| `leastLoadMember` | On the comp: the least load read from the machine itself (a drone's cost); wins over `leastLoad` (none) |
| `capacityMember` | On the comp: how much it can hold, a whole number. Give it with `heldMember`, or neither (none) |
| `heldMember` | On the comp: how much it holds now, a whole number (none) |
| `buildings` | Buildings with the comp are topped up by haulers (true) |
| `mechanoids` | Mechanoids with the comp are topped up by a mechanitor (true) |
| `vehicles` | Vehicle Framework's vehicles with the comp are topped up by haulers (true) |
| `ammunition` | The store is ammunition, so `WorkGiver_PhobosRearm` offers it too (false) |

- **Each Def is used**; it is not a rules Def. **A Def for another mod's comp goes in that mod's `IfModActive` load folder**, so its
  names are read only while that mod is there.
- Member names may be properties or fields, public or private. A wrong name, or a value of the wrong type, makes that Def stand down
  at start-up with one log line naming it. If reading another author's code throws later, the Def stands down for the session.
- One thing may hold several stores, each with its Def. A comp that is `ITopUpReceiver` is told when a load arrives.
- Your own comp can be named too: D'thorga Framework's aircraft countermeasure magazine
  (`mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/TopUp_Dispensers.xml`) sets `buildings` and
  `mechanoids` false.
- The player's settings, in D'thorga Framework's: **Keep machines and mechanoids topped up** (on) and **How full to fill them** (its
  own fill level). A level above the machine's own works only where the Def gives `capacityMember` and `heldMember`.

## Drones called home in time (Framework 0.240.0)

For drones (pawns sent out from a home that holds their material, running on the game's mechanoid power cell), a `PhobosRecallDef`
names the drone's comp. Then:

- **Every 250 ticks the Framework calls each of the player's drones home** once its power barely covers the walk, priced by the path
  finder with half as much again to spare.
- **Haulers carry a drone's wreck home**, where the home takes back what the wreck butchers to.

From `mods/PhobosPatches/Mods/Fortified/Defs/Recall_Fortified.xml`:

```xml
<Phobos.Framework.Recall.PhobosRecallDef>
  <defName>PhobosRecall_FortifiedDrone</defName>
  <label>drone</label>
  <compClass>Fortified.CompDrone</compClass>
  <homeMember>PlatformOwner</homeMember>
  <recallMethod>ReturnToPlatform</recallMethod>
  <returningJobMember>Props.returnToDraftPlatformJob</returningJobMember>
  <dockTicks>180</dockTicks>
</Phobos.Framework.Recall.PhobosRecallDef>
```

| Field | What it does (default) |
| --- | --- |
| `compClass` | The drone's comp, by its full class name; a subclass counts. Every pawn Def carrying it is a drone of this kind (empty) |
| `homeMember` | On the comp: the drone's home, a Thing. A home that is a building holds the store a wreck is taken to (empty) |
| `recallMethod` | The comp's own method that sends the drone home. Its first true-or-false parameter, if any, takes `interrupt`; every other parameter must have a default (empty) |
| `interrupt` | Whether the call home stops what the drone is doing (true) |
| `returningJobMember` | On the comp: the JobDef a drone does on its way home, so one already going is left alone (none) |
| `dockTicks` | How long a drone waits at its home before it is taken in, in ticks; counted into the power it needs (0). Authored per kind |
| `recall` | Drones of this kind are called home in time (true) |
| `reclaimWrecks` | Wrecks of this kind are carried home and taken back into its store (true) |

- **Wrecks go only to a home that is a top-up store**: a building whose comp a `PhobosTopUpDef` names (above), holding a material the
  wreck's `butcherProducts` include, with room. Without a top-up Def for the home, wrecks are hauled like other bodies.
- The drone needs the game's `CompMechPowerCell`. Drafted, downed or dead drones are left alone.
- Each Def is used. As with top-up Defs, **put one for another mod's comp in that mod's `IfModActive` folder**; a name that no longer
  fits makes the Def stand down with one warning.
- The player's settings, in D'thorga Framework's: **Call drones home while they can still get there** and **Carry drone wrecks home**,
  both on. The drone's own mod's call home still stands.

## Search and Rescue: a patient job's role (Framework 0.328.1)

Search and Rescue makes a carrier drop anyone it has marked (its Rescue all, its rescue and treat orders) unless the carrier's job is on
its list of other mods' patient jobs. Put `PhobosSearchAndRescueRole` on your JobDef, and the Framework adds the job to that list at
start-up, by name. From
`mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/WaterDropAndLitter.xml`:

```xml
<JobDef>
  <defName>PhobosVehicleSystems_CarryToLitter</defName>
  <driverClass>Phobos.VehicleSystems.JobDriver_PhobosCarryToLitter</driverClass>
  <modExtensions>
    <li Class="Phobos.Framework.Health.PhobosSearchAndRescueRole">
      <role>Transport</role>
    </li>
  </modExtensions>
</JobDef>
```

| Field | What it does (default) |
| --- | --- |
| `role` | `Transport` (carrying a patient somewhere: the carrier keeps hold of them) or `Treatment` (treating a patient where they lie) (`Transport`) |

- **The job's patient must be the first pawn among its targets**, as Search and Rescue reads it. A job whose first target is a vehicle
  cannot use this.
- Read only while Search and Rescue (`ch4acko3.searchandrescue`) is active; otherwise it does nothing.
- If Search and Rescue's list has moved, nothing is changed and the log warns once. Your code can then ask
  `SearchAndRescueRoles.WouldDropCarry(patient)` and leave that patient to Search and Rescue, as our litter carries do.

## The patient comp (added for you)

`CompProperties_PhobosPatient` is the one comp behind the per-person care choices in
[the health layer](#the-health-layer-and-care-choices). **Never add it in XML**: at start-up the Framework puts it on every humanlike
race in code, so races from Humanoid Alien Races and races inheriting from them get it too. It has no fields, ticks nothing and
saves only what the player chose. Register your choice from C# with `PatientPreferences.Register`.

## Logbook entry kinds (Framework 0.181.0)

A logbook is a lasting record of what happened to a thing: up to 200 entries, oldest going first. Vehicles keep one, and the
**Logbook** tab shows it. Each kind of entry is a `PhobosLogEntryDef`, so its
words live in XML: translators can override them, and other mods can add kinds. **Writing an entry is C#**: a comp implements
`ILogbookHolder` and calls `Logbook.Add(def, tile, who, subject, detail, value)` on an event that already happens. From
`mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Stories.xml`:

```xml
<Phobos.Framework.Persistence.PhobosLogEntryDef>
  <defName>PhobosLog_TripEnd</defName>
  <label>journey's end</label>
  <text>Journey's end {PLACE}, {VALUE} covered. {DETAIL} Driving: {WHO}.</text>
  <value>Kilometres</value>
</Phobos.Framework.Persistence.PhobosLogEntryDef>

<Phobos.Framework.Persistence.PhobosLogEntryDef>
  <defName>PhobosLog_Stranded</defName>
  <label>stranded</label>
  <text>Stranded {PLACE}. {DETAIL}</text>
  <bad>true</bad>
</Phobos.Framework.Persistence.PhobosLogEntryDef>
```

| Field | What it does (default) |
| --- | --- |
| `text` | The entry in words, with the named placeholders `{WHO}`, `{SUBJECT}`, `{PLACE}`, `{VALUE}` and `{DETAIL}`; an entry fills only those it was written with (empty) |
| `value` | How the entry's figure reads in `{VALUE}`: `None`, `Count`, `Kilometres`, `Hours` or `Percent` (`None`) |
| `bad` | Something went wrong: the entry is shown in a warning colour (false) |

- `{PLACE}` is worked out from the world tile the entry was written at; dates and hours are as they were there.
- Names are kept as written at the time.
- An entry whose kind is gone (its mod removed) is dropped quietly at load.
- To show the tab on a thing of your own, add `Phobos.Framework.Interface.ITab_PhobosLogbook` to its `inspectorTabs`; it shows only
  where a comp's `Logbook` is not null.

## Research that goes faster with one to study

Put `ResearchStudyExtension` on a project and it goes faster while the colony has one of the things you name (Framework 0.927.0). One is enough, and more give nothing
more. The project's page says whether it is helped now, and by which.

```xml
<modExtensions>
  <li Class="Phobos.Framework.Research.ResearchStudyExtension">
    <things><li>MyMod_MyAircraft</li></things>
    <wrecks><li>MyMod_MyAircraft_Blueprint</li></wrecks>
    <faster>1.5</faster>
  </li>
</modExtensions>
```

| Field | What it does (default) |
| --- | --- |
| `things` | Kinds the colony must own, on any of its maps. A vehicle counts in a caravan, in tow, inside another or in flight too |
| `wrecks` | What one leaves when destroyed: one at a home of the colony's will do, whoever's it was. For a vehicle, its build Def |
| `faster` | How many times as fast it goes (1.5). Never below 1 |

- **Research at a bench is what goes faster**, a laboratory aboard a vehicle included. Points given another way, such as a computer's, are not changed.
- A kind that lives somewhere of your own, off every map, adds a look to `ResearchStudy.Elsewhere`.

## Research that replaces older research

When your research project takes over what an older project gave (yours makes medicine, so it replaces the game's Medicine production),
put `ResearchReplacesExtension` on it: an existing colony that had finished everything it replaces is given your project free, once,
the first time a save loads with it. A new colony researches it normally. From `mods/PhobosMedical/Common/Defs/Phobos/Medical/Research.xml`:

```xml
<ResearchProjectDef ParentName="PhobosResearchMedicalBase">
  <!-- defName, label and the rest as usual -->
  <prerequisites>
    <li>MedicineProduction</li>
  </prerequisites>
  <modExtensions>
    <li Class="Phobos.Framework.Research.ResearchReplacesExtension">
      <replaces><li>MedicineProduction</li></replaces>
    </li>
  </modExtensions>
</ResearchProjectDef>
```

| Field | What it does (default) |
| --- | --- |
| `replaces` | The older projects whose content this one took over. Given free only when every one listed is finished (empty: never given) |

- **Each project is considered once per save**, by name, so a project added in a later version of your mod is still granted once and
  never again; a removed mod leaves nothing the game cannot load.
- Where the project's own prerequisites are not all finished, it is given its progress in full rather than finished outright, so no other
  research is given away with it.
- A list entry with `MayRequire` whose mod is not active drops out of the list. The player sees one message naming how many projects
  were given.

## A new work type's starting priorities (Framework 0.354.0)

A work type a mod adds part-way through a game starts switched off for everyone already in the colony. Put
`PhobosWorkTypeSeedExtension` on your WorkTypeDef, and the first time a save runs with it, each of the player's pawns already there
starts it at the priority they have for the first listed work type they are able to do. From
`mods/PhobosPatches/Defs/RearmAndRefuel_Core.xml`:

```xml
<WorkTypeDef>
  <defName>PhobosRearmRefuel</defName>
  <!-- labels, naturalPriority and workTags as usual -->
  <modExtensions>
    <li Class="Phobos.Framework.Work.PhobosWorkTypeSeedExtension">
      <copyPriorityFrom>
        <li>Hauling</li>          <!-- a colonist's Hauling priority -->
        <li>Construction</li>     <!-- or, for a drone that cannot haul, its Construction priority -->
      </copyPriorityFrom>
    </li>
  </modExtensions>
</WorkTypeDef>
```

| Field | What it does (default) |
| --- | --- |
| `copyPriorityFrom` | The work types to copy from, in order: the first one the pawn is able to do decides (empty: nothing is copied) |

- **The first able source decides, even when it is off**: a pawn the player kept off Hauling starts your work type off too, and is not
  passed on to the next source.
- A pawn that already has a priority for your work type, or cannot do it, is left alone. Pawns who join later are set up by the game as
  for any work type.
- Once per save and work type; it keeps only the work types' names, so it is safe to add mid-game. The log says how many pawns started.

## Architect sub-tabs (Framework 0.205.0)

`PhobosNestedCategoryExtension` on a DesignationCategoryDef takes the tab off the Architect's bar and opens it from inside a parent
tab, whose search also finds what its sub-tabs hold. Ours
all sit inside the one **D'thorga** tab (`PhobosDthorga`). From `mods/PhobosRadioFramework/Common/Defs/Radio/Architect.xml`:

```xml
<DesignationCategoryDef>
  <defName>PhobosRadio_Architect</defName>
  <label>radio</label>
  <description>radio base stations, antennas and coax feedline.</description>
  <order>27</order>
  <modExtensions>
    <li Class="Phobos.Framework.Interface.PhobosNestedCategoryExtension" MayRequire="PhobosDthorga.Framework">
      <parentCategory>PhobosDthorga</parentCategory>
      <iconTexPath>Phobos/Radio/UI/Signal</iconTexPath>
    </li>
    <!-- Vanilla Gravship Expanded's own marker, so that mod lists it while it is active -->
    <li Class="VanillaGravshipExpanded.NestedCategoryExtension" MayRequire="PhobosDthorga.Framework,vanillaexpanded.gravship">
      <parentCategory>PhobosDthorga</parentCategory>
      <iconTexPath>Phobos/Radio/UI/Signal</iconTexPath>
    </li>
  </modExtensions>
</DesignationCategoryDef>
```

| Field | What it does (default) |
| --- | --- |
| `parentCategory` | The tab this one opens from. Required: without it the Def reports a config error (none) |
| `iconTexPath` | The picture on the button that opens it; a missing picture shows a plain square, never the red X (none) |

- **Who draws the sub-tabs depends on the mod list.** With Vanilla Gravship Expanded active, it lists them from **its own marker**, so
  give your tab both, as above. With Better Architect, or Dubs Mint Menus without Vanilla Gravship Expanded, each sub-tab stays a tab of
  its own on the bar. Otherwise the Framework draws them, with two Harmony patches, which stand down in the other cases.
- **One level only**: a tab under a sub-tab, or under itself, stays on the bar.
- Sub-tabs are listed by their `order`, highest first, then by defName.
- If your mod does not depend on the Framework, give the extension `MayRequire="PhobosDthorga.Framework"`, as above: without the
  Framework your tab is then a tab of its own on the bar, with no error for an unknown class.

## A sound when a building is finished (Framework 0.338.0)

`CompProperties_PhobosSoundOnBuilt` plays a sound of the building's own, once, as the player's building is finished or placed
again; never on a load, and never for a raid's or a quest's buildings. From
`mods/PhobosRadioFramework/Common/Defs/ThingDefs/Feedline.xml` (a coax connector screwed home as each run is built):

```xml
<comps>
  <li Class="Phobos.Framework.Sounds.CompProperties_PhobosSoundOnBuilt">
    <sound>PhobosRadio_CoaxConnector</sound>
  </li>
</comps>
```

| Field | What it does (default) |
| --- | --- |
| `sound` | The SoundDef played at the building. Required: without it the Def reports a config error (none) |

- Give the SoundDef `PhobosSoundVolumeExtension` (see [Shared helpers](#shared-helpers)) if the one **D'thorga sounds volume** setting
  should scale it.

## Setup wizard questions (Framework 0.571.0)

The setup wizard opens on the main menu the first time the game starts with our mods, and again by itself only for what is new: a
mod's card, a line about another mod, or a question the player has not seen at its version. The player can reopen all of it from
D'thorga Framework's settings. Its steps:

1. Welcome.
2. **What we found**: a card per mod, then a line per other mod loaded.
3. **How do you like to play?**: Gentle, Standard or Harsh.
4. A step per topic with questions to ask.
5. A review of the changes.

Four Defs feed it, all data:

| Def | What it is |
| --- | --- |
| `PhobosSetupPageDef` | Your mod's card in What we found: `label`, `description`, `order` (100), `version` (1), `guideUrl`; the picture is your mod's preview |
| `PhobosTieInDef` | One plain line about what your mod does with another author's mod: `description`, `packageIds` (all must be loaded), `standsDown` (ours steps back for theirs) |
| `PhobosSetupTopicDef` | A step of questions, by subject rather than by mod: `label`, `description`, `order` (100) |
| `PhobosSetupQuestionDef` | A question with 2 to 4 answers, each setting registered settings, below |

**A question only drives settings that already exist**: each is registered from C# by the mod that owns it, and the question names it
by ID. From `mods/PhobosFarming/Common/Defs/Phobos/Farming/SetupQuestions.xml`, the short form and a follow-up that waits on it:

```xml
<Phobos.Framework.Setup.PhobosSetupQuestionDef>
  <defName>PhobosSetupQ_FarmingSoilRules</defName>
  <label>Can a field's soil be cared for?</label>       <!-- the question -->
  <description>Ploughed, fed, limed and tested ...</description>
  <topic>PhobosSetupTopic_Land</topic>
  <order>20</order>
  <setting>farming.soilRules</setting>                  <!-- the setting's own options are the answers -->
</Phobos.Framework.Setup.PhobosSetupQuestionDef>

<Phobos.Framework.Setup.PhobosSetupQuestionDef>
  <defName>PhobosSetupQ_FarmingSoilEverywhere</defName>
  <label>Which fields have a soil to care for?</label>
  <topic>PhobosSetupTopic_Land</topic>
  <order>30</order>
  <whenAnswers>                                          <!-- asked only after this answer -->
    <li><question>PhobosSetupQ_FarmingSoilRules</question><answers><li>FieldCare</li></answers></li>
  </whenAnswers>
  <answers>
    <li>
      <key>paddocks</key>
      <label>Paddocks only</label>
      <description>Only growing zones marked as worked by machines have a soil to care for.</description>
      <recommended>true</recommended>
      <sets><li><setting>farming.soilEverywhere</setting><value>false</value></li></sets>
    </li>
    <li>
      <key>everywhere</key>
      <label>Every growing zone</label>
      <description>Every growing zone has one, so a colony with no machines can feed and lime its fields too.</description>
      <sets><li><setting>farming.soilEverywhere</setting><value>true</value></li></sets>
    </li>
  </answers>
</Phobos.Framework.Setup.PhobosSetupQuestionDef>
```

Each setting is registered once, in your Mod constructor, with the label your settings window already shows (from
`src/PhobosFarming/FarmingMod.cs`):

```csharp
Phobos.Framework.Setup.SetupSettings.Tick("farming.handsMayHelp", this, () => "PhobosFarming_SettingHandsMayHelp".Translate(),
    () => "PhobosFarming_SettingHandsMayHelpDesc".Translate(), () => Settings.handsMayHelpOnNew, x => Settings.handsMayHelpOnNew = x,
    byDefault: new FarmingSettings().handsMayHelpOnNew);
// A choice among options: SetupSettings.Choice<T>(id, this, label, tip, get, set, byDefault, options, optionLabel)
```

| Question field | What it does (default) |
| --- | --- |
| `label`, `description` | The question in plain words, and a line under it |
| `topic` | The `PhobosSetupTopicDef` it is asked in. Required |
| `order` | Where it sits in its topic; equal orders keep the mods' load order (100) |
| `version` | Raise it when the question or its answers change, so players who answered an older one are asked it again (1) |
| `whenMods`, `whenAnyMod`, `unlessMods` | Package IDs: asked only while all of `whenMods` and one of `whenAnyMod` are loaded, and none of `unlessMods` (empty) |
| `whenAnswers` | Earlier questions and the answers that lead here, each a `question` and its `answers`; a question waits only on one asked before it (empty) |
| `setting` | The short form: one registered setting, whose own options are the answers, labelled as the settings window labels them |
| `gentle`, `harsh` | For the short form, the option the Gentle and Harsh styles pick; Standard picks the setting's default (none) |
| `answers` | Otherwise, 2 to 4 answers: `key`, `label`, `description`, `styles` (gentle, standard, harsh), `recommended` (one at most), and `sets`, each a `setting` and its `value`; an answer may set nothing, when it only leads to other questions |
| `risk` | `low`, `moderate` or `high`: how much the player could lose with it on, shown beside the question (none) |

- **Value keys are text**: `true` or `false` for a tick, the option's own name for a choice (an enum's name, or a number in
  invariant figures).
- **A setting nobody registered drops out quietly**, so a tie-in's setting appears only with its mod; an answer left setting nothing
  is dropped, and a question left with fewer than two answers is not asked.
- **The play style fills the answers**: the answer tagged with the chosen style, else the recommended one, else the first. It fills
  only a question whose settings are all still at their defaults: a setting the player chose before stands, unless they pick a style
  on its step themselves.
- **A question that drops off the pathway gives back what it set**, and is not marked seen, so it is asked when it comes back.
- **The pathway is checked at start-up**: a question that waits on one asked after it, on an answer that does not exist, or on a
  question that does not exist is an error in the log.
- **Put a tie-in's lines and questions in its `IfModActive` folder**, so they load only with that mod; `whenMods` says the same for
  a question kept in your mod's own Defs.
- Finishing writes each mod's settings file and asks for a restart where a registered setting says it needs one; skipping puts every
  setting back as it was.

## A window on the main menu at start-up (Framework 0.692.0)

D'thorga Framework keeps a queue of the windows that open by themselves on the main menu when the game starts, and opens each that
is due, one at a time. Its own two come first: the setup wizard (order 100), then the news (200). To add one of yours:

```xml
<Phobos.Framework.MainMenu.PhobosMainMenuWindowDef>
  <defName>YourMod_WelcomeBack</defName>
  <label>welcome back</label>
  <order>300</order>
  <workerClass>YourMod.WelcomeBackMenuWindow</workerClass>
</Phobos.Framework.MainMenu.PhobosMainMenuWindowDef>
```

```csharp
public sealed class WelcomeBackMenuWindow : Phobos.Framework.MainMenu.MainMenuWindowWorker
{
    // Return the window when it is due this start, or null. Only make it: the queue opens it.
    public override Window? MakeIfDue() => YourService.ShouldWelcome() ? new Dialog_WelcomeBack() : null;
}
```

- **Don't open a window yourself from your mod's constructor or `LongEventHandler.ExecuteWhenFinished`.** The game makes the main
  menu after the Defs load, so `Find.WindowStack` is still null then ([why](modding/mistakes.md#a-window-that-never-opens-at-start-up)).
- **Lower `order` opens first**; the same order goes by defName. Leave room between yours and ours.
- **Your worker is asked once a start, when its turn comes.** A game started straight into a save, or by our tools' runs, asks
  none. A worker that throws is logged and passed over, so the windows after it still open.
- **These names are promised** on the [stability page](modding/stability.md): the Def, its two fields and `MakeIfDue` are kept, and
  a field may be added.

## The colony's mail (Framework 0.439.0)

One mailbox for all the colony's homes, that **any mod can post to**: something a person or a place has written, that the player may read when they like. D'thorga Radio
Framework has the window for it; without a window a message opens in a plain box.

**Use it for what can wait.** A raid, a call for help or anything that needs the player at once stays a letter or an alert of the game's own.

```csharp
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;

var message = new PhobosMessage(MyDefOf.MyMod_Report, MailGrade.Routine, subject, words) { note = whatItMeans }.From(settlement).To(home.Parent);
message.marks.Add(new MailPostmark(settlement.LabelCap, settlement.Tile, leftTick));          // where it was written
message.marks.Add(new MailPostmark(home.Parent.LabelCap, home.Tile, nowTick, MyDefOf.MyWay)); // where it came to, and by which way
PhobosMail.Deliver(message);
```

| What | What it does |
| --- | --- |
| `PhobosMail.Deliver(message, letter)` | Keeps it and tells the player. **False when it is not kept** (a blocked sender, a full box): whatever it stands for is still yours to do. `letter` makes a letter with choices of its own, used where the message shows as one |
| `MailGrade` | `Routine` lights the alert, `Priority` is a letter at the side, `Immediate` and `Flash` open by themselves. The player may choose otherwise for any sender |
| `PhobosMail.Know(key, name)` | The colony knows them. **Until then all they send counts as Routine.** `PhobosMail.KeyOf(place)` is the key `From(place)` uses; give a person who writes in their own name a `sender` key of their own |
| `PhobosMail.Blocked(key)` | The player takes nothing from them: do not have them write first |
| `PhobosMailKindDef` | A kind: `iconPath`, and a `workerClass` (a `PhobosMailWorker`) whose `Actions` are the buttons under the letter and whose `Picture` is shown in it. `data` on the message is yours to find your own thing by |
| `PhobosMailWayDef` | A way to travel: its `label` is the word on the postmark, so keep it short; `colour` is its line on the map, and `high` bows that line up |
| `PhobosMail.Reader` | Set it to show the mail in a window of your own |

- **Everything is saved as it was written**: a letter still reads as it did when its sender, faction, kind or way is gone. A kind that is gone has no buttons.
- **Words are the player's language when it was written**, so translate before you post.
- A message takes about 2 to 3 kB in the save. The player's setting **Most mail kept** limits how many.
- `Phobos.Framework.Rules.MailboxRule` has the grades, what goes first at the limit and what goes on the air first; `FlatMapRule` lays a piece of the planet out flat, for a map in a window. Neither touches the game.
- **A kind may take a thing's picture**: `iconThing` in place of `iconPath`, for a picture that is a folder or changes with the number.
- **What a town is**: `Phobos.Framework.WorldMap.TownKinds.Of(settlement)` gives its `PhobosTownKindDef` (label, `size`) and how many `People` live there; null for the player's own and for machines and insects. A kind of your own is a Def with `size`, `people`, `minTechLevel`, `maxTechLevel` and `commonality` (0 for one only ever read from a plan).
- **A mod that plans its towns** is read by a `PhobosTownPlanSourceDef`: the world object comp's full name (`compClass`) and its public method that returns the plan's Def (`planMethod`); list the plans' defNames in a kind's `plans`.
- **A letter may be sealed**: `isSealed` on the message. The Framework only keeps it; D'thorga Radio Framework draws red wax on the paper.

### News of the colony's places (Framework 0.442.0)

**Your mod can say what happens at a home the player is not looking at.** The line goes into that home's next report, which D'thorga Radio Framework writes and carries. Without it nothing is made and nothing is kept, so you need no check of your own.

```csharp
using Phobos.Framework.Mail;

// Something has happened. Ask first where the words cost anything to build.
if (PhobosReports.Wants(map.Parent))
    PhobosReports.Post(map.Parent, "mymod.kiln:" + kiln.def.defName, "MyMod_NewsKiln".Translate(kiln.Label), trouble: true);

// Something is wrong and stays so: asked for once a day at each home that reports. Once, at start-up.
PhobosReports.AddStanding("my mod's kilns", home => KilnsOutOfLime(home).Select(kiln => new PhobosNews("mymod.lime", "MyMod_NewsLime".Translate(), trouble: true)));
```

| What | What it does |
| --- | --- |
| `key` | The same for the same news. Posted again before the report has gone, it only counts up: "(212 in all)" |
| `trouble` | The home writes the same day, and the letter comes at Priority. Otherwise the line waits for the next report |
| `PhobosReports.Carrier` | Whoever takes the news to where it is read (an `INewsCarrier`). One only; the radio sets it |
| `PhobosMail.KnowOurs(key, name, often)` | A sender of the colony's own, with how often they write until the player chooses (`MailOften`: `OnlyTrouble`, `Daily`, `Weekly`) |
| `Phobos.Framework.Rules.MailReportRule` | Whether a report is due today. It does not touch the game |

- **Write it as the people there would**: one whole line, in the player's language, with no mod's name in it.
- **Never use it in place of an alert.** On the map the player is looking at, your alerts do this already, and the home that reads the reports writes none.
- What the Framework says itself: crops killed by cold or by poison, and a works in trouble.

## Power lines across the world map (Framework 0.455.0)

**Your own far place takes power from a line** with two calls. `PowerLinePlaces.Register` says what a place wants, in watts; `At` its tile says what it gets. Register once, in a `[StaticConstructorOnStartup]` class:

```csharp
PowerLinePlaces.Register(place => place is MyStation station ? station.WattsWanted : 0f);

float arrives = WorldComponent_PhobosPowerLines.Current?.At(Tile)?.Gets ?? 0f;
```

- **It is asked when something about the lines changes and once a game hour.** When what you want changes, call `WorldComponent_PhobosPowerLines.Current?.Changed()`, and it is worked out again within 250 ticks.
- **What you want must leave out what the line brings**, or it would go on and off by itself. A source that throws is switched off with one warning.
- **`PowerTowns.RegisterCaller(town => ...)`** is another way to talk to a town from home, besides a comms console.

**Another wire** is a Def:

```xml
<Phobos.Framework.PowerLines.PhobosPowerWireDef>
  <defName>MyMod_CopperWire</defName>
  <label>copper wire</label>
  <description>Copper, for whoever can afford it.</description>
  <order>20</order>                              <!-- its place in the planning window -->
  <ohmsPerKilometre>1.4</ohmsPerKilometre>       <!-- steel 11, aluminium 2.75 -->
  <cost><Silver>60</Silver></cost>               <!-- for each tile -->
  <partCost><ComponentIndustrial>1</ComponentIndustrial></partCost>
  <partEvery>5</partEvery>                       <!-- the part is wanted at every fifth tile -->
</Phobos.Framework.PowerLines.PhobosPowerWireDef>
```

**Another power place** is a `WorldObjectDef` with `<worldObjectClass>Phobos.Framework.PowerLines.WorldObject_PhobosPowerStation</worldObjectClass>` and a
`Phobos.Framework.PowerLines.PhobosPowerStationExtension`: its `kind` (`Dam`, `Wind`, `Heat` or `Sun`), `research`, `fullWatts` and `stages`. Copy one from `Defs/Phobos/Framework/PowerStations.xml`.

**Your landmark as good ground** is one line in a patch, by the defName of the tile's feature: `<li><feature>MyMod_Geysers</feature><share>1.25</share></li>` under `better`.

**A place of your own that is built in stages**: `SiteBuild` (`Phobos.Framework.WorldMap`) keeps the stages, the goods, the work and the caravan's button.

1. Make one with your Def's `List<SiteStage>` and a word that its saved keys begin with.
2. Call `Work` once an hour with whoever is there (`CaravanHands.At`), and `Finish` when it returns true.
3. Call its `ExposeData` from your own.

**Whether wire joins two places**: `WorldComponent_PhobosPowerLines.Current?.Joined(a, b)`, whether power flows or not.

**Every price, chance and goodwill** of the power is in one Def, `PhobosFramework_PowerLineRules`: patch it. The voltage is `volts`. **The line's own figures are in another**, the `PhobosWorldLineDef` named
`PhobosFramework_PowerLine`: the hours of each kind of work, what mending takes, how often it falls, and how often and from how near it is cut.

**A line of your own that carries something else**, a pipe or a trail, is a Def too: [world lines](modding/world-lines.md) has the whole of it, with an example mod.

**Whether a caravan stands or travels** has two answers, as Vehicle Framework moves a convoy by a pather of its own. `CaravanTravel.Halted`, `UnderWay` and `SendTo` (`Phobos.Framework.WorldMap`) answer for both, and `CaravanHands.All` counts a convoy's crews, who sit in its vehicles.

## What other factions send when asked (Framework 0.448.0)

Goods, parts or somebody who works, sent by a faction to a place: a kind of your own in XML, and tasks, carriers and things in trouble of your own in
C#. It has [a page of its own](modding/dispatches.md).

## Weather instruments (Framework 0.451.0)

**A building that carries the instrument comp is part of its map's weather station.** There are two kinds, and a map uses the best of each. Needs no code:

```xml
<comps>
  <li Class="Phobos.Framework.Forecasts.CompProperties_PhobosWeatherInstrument">
    <instrument>Screen</instrument>      <!-- or Barometer -->
    <openRadius>3.9</openRadius>         <!-- a screen wants open ground this far round it -->
    <hotRadius>5.9</hotRadius>           <!-- anything that heats its room within this makes it read too warm -->
  </li>
</comps>
```

- **Add the placement helper** `Phobos.Framework.Forecasts.PlaceWorker_PhobosWeatherScreen` to a screen: it shows the ring, says how truly it would read there, and refuses a roof.
- **Any mod's weather is told by what it does**, not by its name: thunder where it makes lightning, then snow, rain and sand by their rates, then fog by how far one sees.
- **From C#**, `MapComponent_PhobosForecast.For(map)?.Current` is the colony's forecast: chances hour by hour, days, temperatures and tonight's low. It is null with no instrument, and is made again every hour. **Read it, and never the weathers that are held**: those are the truth, which no colonist knows.
- **The odds are `Rules/ForecastRule`**, free of the game: `SkyPlace` (a place's weathers), `SkyView` (what a station sees), `Play` (the days ahead played many times).

## The UI kit (Framework 0.475.0)

Every window, tab and page of ours is drawn with one kit, in the namespace `Phobos.Framework.Kit`, and yours can be too: bases that
keep a screen on the screen and catch a drawing fault, one row look, buttons that say why they are refused, and one palette. Its
names are promised from 0.475.0. [The D'thorga UI kit](modding/ui-kit.md) has every piece and a worked example mod; in the game, the
dev action **Framework: open the UI kit gallery** draws each piece as a sample.

## The satellite kit (Framework 0.596.0 to 0.608.0)

Things in orbit, in the namespace `Phobos.Framework.Space`: a base for anything that circles the planet or stands over the equator,
kinds of orbit as Defs, a launch call and a launcher part for a building of yours, and registers for who uses a thing in orbit and
for the needs a place has of them. It needs no radio. [The D'thorga satellite kit](modding/satellite-kit.md) has every piece and a worked example mod, a beacon launched
from a pad of its own. Its names are promised from 0.608.0 ([stability](modding/stability.md)).

## News for your players (Framework 0.610.0)

Your mod's big news on the main menu, once, with an archive of every mod's news in D'thorga Framework's settings: a `PhobosNewsDef`
in XML, with no code. [News for your players](modding/news.md) has every field and an example
mod. Its names are promised from 0.611.0 ([stability](modding/stability.md)).

## Pictures, fades and progress bars

| Helper | What it does |
| --- | --- |
| `Phobos.Framework.Interface.FadingOverlay` | One long-lived mote over a building that builds and fades with its state; `Update(thing, wanted, ticks, buildTicks, fadeTicks, snap)`. Motes are never saved, so call it with `snap` after a load. The mote Def should be a `MoteBase` child with a long solid time and no fades of its own. The arithmetic is `Rules/FadeRule`. Example: the liquid oxygen store's frost in D'thorga Medical |
| `Phobos.Framework.Interface.JobWait` | A wait inside a job, shown as the game shows work. The job's tick calls `At(waited, left)`; `toil.WithWaitBar(wait)` puts the game's bar over the colonist at any zoom, and `JobWait.Line(doing, left)` is the job's line ("calling Ashford by Morse, about 20 minutes left."). The game draws such bars only over the player's own people |
| `Phobos.Framework.Interface.MapProgressBar` | The game's work bar (0.68 by 0.12 cells, its colours, the closest zoom only, never in screenshot mode) for work no pawn's job carries, drawn from a comp's `PostDraw` |
| `Phobos.Framework.Interface.IDrawsOwnWorkBar` | Marks a job driver that draws its own bar, so D'thorga Patches' `VehicleWorkBarPatch` (which adds the bar to Vehicle Framework's own vehicle work) leaves it alone |
| `Phobos.VehicleSystems.WorkBars.WithBar` | Adds the game's progress bar to a driver that extends Vehicle Framework's `JobDriver_WorkVehicle`, which draws one only when the job has no effecter. Rig work passes its `StepProgress`. Loads with Vehicle Framework |
| `Phobos.VehicleSystems.CompProperties_PhobosNodeLooks` | A vehicle picture that changes with its upgrades. `slots`, each with a `key` (stable and unique on the vehicle, never saved) and `looks` in order, each naming a `node` or a `fitting` and its `look`: the first fitted shows, else the one naming neither (the stock look), else nothing. Vehicle Framework's own node overlays can only add a picture on top, never take a stock one away. Nothing is saved. The rule is `NodeLookRule`. Examples: the generator set's fan, the tipper's plain, rock and bulk bodies, the drill rig's folded and tall masts |
| `Phobos.VehicleSystems.PhobosFittingPictureExtension` | On a fitting: one small picture, seen from above, drawn on **any** vehicle while the fitting is on it and turned with it. `look` is an overlay whose `graphicData` names a `Vehicles.Graphic_Vehicle` with one texture; `places` gives an `at` (cells right of and ahead of the middle, facing north) for lists of `vehicles` by defName; `placesOf` names another fitting whose places this one takes too, for two that go on one mount. Any other vehicle has it on its middle line. A design with a look of its own for the fitting keeps that |
| `Phobos.VehicleSystems.CompProperties_PhobosDamageLooks` | `looks`, each a `part` (the part's key), `belowHealth` (default 0.6) and an `overlay` shown while that part's health is below the share; checked every rare tick. The overlay may be a small picture of the marks alone, placed by its own `drawSize` and `drawOffsetNorth` to `drawOffsetWest`: far less graphics memory than one on the vehicle's whole canvas |
| A set-up moving part's `extras` | Pictures on the moving part's own canvas, shown while their node is fitted and posed with the part (the survey truck's geophone array and resistivity reel on its boom) |
| `Input_Moving`'s `stoppedBonusStat` | A vehicle stat added to the input's stopped value, never past its moving value. The cooling system's radiator names `Phobos_StoppedAirflow` (default 0), which a parked engine's fan raises: the generator set's heavy-duty fan gives 0.3 |

## Pocket maps that rest by themselves

A map nobody of the player's has visited for a day rests by itself (the setting "Quiet places rest by themselves"): its things come off
the tick lists until something wakes it. **A pocket map rests by itself only when its kind is listed**; otherwise only the player's
order rests it. If your mod makes pocket maps and nothing outside them needs them awake (no countdown, quest or vehicle that the
map's own tick must serve while nobody is there), list your map generator:

```xml
<Phobos.Framework.Places.PhobosPocketRestDef>
  <defName>YourMod_PocketRest</defName>
  <maps>
    <li>
      <generator>YourMod_Vault</generator>   <!-- the MapGeneratorDef that makes the map -->
      <mod>your.package.id</mod>           <!-- the mod that defines it: the entry stands down without it -->
    </li>
  </maps>
</Phobos.Framework.Places.PhobosPocketRestDef>
```

Hostiles, fires and the other reasons to wait still keep a listed map awake. A host that cannot be named by its generator can say yes in
code with `PlaceRest.LetPocketMapsRest(map => ...)`.

## Shared helpers

| Helper | What it does |
| --- | --- |
| `OptionalMods` | Active mods and Defs by name, cached; `StaticMember` and `SettingField` read another mod's setting by name |
| `LoadReport` | The one load line, optionally naming the part of a mod it reports |
| `DefComp<T>` | `thing.DefComp<CompMine>()` in place of `TryGetComp`, where most of the things asked have no such comp: a kind whose Def lists none answers at once. It does not find a comp given to one thing in play |
| `DisplayMode`, `SettingsUi.DrawDisplayMode` | The Plain, Operator and Engineer display mode |
| `SettingsUi.Section`, `SettingsScroll` | Headings and a scrolling settings page |
| `SettingsUi.Warning`, `SettingsUi.Choice` | A setting's cost in amber; a menu of preset choices |
| `SettingsImport` | Carry a player's settings across a change of mod folder or Mod class, once |
| `PhobosRulesDef` | A rules Def whose first instance wins; read it with `Current<T>()` |
| `PatchFlags.Register`, `PatchOperationPhobosFlag` | XML patches applied only while a setting of yours is on: register the flag in your Mod constructor, which runs before patches; the operation takes a `flag` and its `operations` |
| `FrameWorkQueue`, `RoomRebuildHold` | A long job run a slice per frame; rooms rebuilt once per slice while many things are destroyed |
| `ResearchSetAsideExtension` | Put on your own `ResearchTabDef` to set its research aside: out of view in a colony that has put no research into it, in view as before in one that has. Nothing is unloaded. Needs Vehicle Framework active (its part carries the patches), in the game's research window and Nice Research Tab |
| `DebugCategory.Name` | The shared dev-mode actions category |
| `CleanupService.RemoveHediffsOf(pack)` | A clean uninstall of your conditions |
| `Phobos.Framework.Sounds.PhobosSoundVolumeExtension` | Put it on a SoundDef so the one **D'thorga sounds volume** setting scales it |
| `Environment/HeldTemperature` | A fixed temperature for things held inside something (a closed cab, a pod, a chamber), as a transport pod has: register a reader for your holder type at start-up; the Harmony postfix that applies the registry is in D'thorga Framework's vehicle part, so it works only while Vehicle Framework is active |
| `Items/ItemFinder` | The nearest thing of a Def a pawn can fetch (`FindNearest`, with an optional condition), or one aboard a caravan (`FindInCaravan`, `AllInCaravan`) |
| `Items/Charges` (`CompProperties_PhobosCharges`) | A thing that holds a few uses: `uses` (default 4), `rechargeHoursPerUse` (0 never recharges over time) and an optional `inspectKey` with `{COUNT}` and `{MAX}`. The `PhobosFramework_ChargesFull` special filter lets a recipe take only full ones. The arithmetic is `Rules/ChargeRules` |
| `Rules/ShelterComfort` | How a pawn feels about a shelter's temperature (a cab, a pod, a tent) against their comfort range |
| `WorldMap/BiomeGround` | A world tile's ground, read from its biome's Defs |
| `Rules/History` (`HistoryRing`), `Persistence/ScribeHistory` | A ring of recent samples and its save codec, for graphs |
| `Phobos.Framework.Interface.PhobosWidgets` | Gauge, warning light, section heading, history graphs, sparkline, tachometer, cards and choice buttons, in shared colours |
| `Phobos.Framework.Interface.TabState` | Per-thing state for a shared inspector tab |
| `Phobos.Framework.Interface.PhobosTabs.OpenWorldTab` | Opens a world inspector tab from code (the game's own call serves the map's pane only) |
| `Rules/DetailTierRule` | Full, Lite or Off: the player's things in full wherever they are, another faction's lite while on a map and off elsewhere |
| `Rules/SupplyRules` | What several jobs' needs still lack against stock |
| `Rules/CombatExtendedRules` | How Combat Extended reads hit weights and blast penetration, without a reference to its assembly |
| `Debug/DebugSelection` | The selected things, comps and world objects, for dev actions |
| `Debug/PhobosTiming` | A timing accumulator (`PhobosTiming.Measure("label")` in a `using`), on in dev mode or while a performance recording listens, free otherwise. Your own section gets a line in the recording |
| `Logging/GameLogKeeper`, `Logging/HostLog`, `Rules/GameLogRules` | The game's log turned back on after its 10,000-message limit, within a bounded number of revivals (a setting, on by default), and lines written under our own engine category |

**Namespaces**: the `UI/` folder's helpers are in `Phobos.Framework.Interface`, and `WorldMap/` is `Phobos.Framework.WorldMap`.

**Carrying settings across a rename**, in the Mod constructor:

```csharp
bool fresh = !SettingsImport.HasOwnFile(this);
Settings = GetSettings<MySettings>();
if (fresh && SettingsImport.ImportInto(Settings, "OldFolder", "OldModClass")) LongEventHandler.ExecuteWhenFinished(WriteSettings);
```

It reads the old file through the game's `LoadedModManager.ReadModSettings` and copies its fields into the object the game already
handed your mod, so the game keeps saving that one. The old file is the game's own `Config/Mod_<folder>_<class>.xml`.

**A long job**:

1. Subclass `Phobos.Framework.Work.FrameWork`: `Start` takes the snapshot, `Step` does one unit, `Finished`, and `BudgetMs` per frame.
2. Call `FrameWorkQueue.Enqueue(job)`.

- The queue runs jobs one at a time, a slice per frame within the job's budget (`Rules/SliceBudgetRule`), from
  `GameComponent_PhobosFrameWork`'s per-frame update, paused or not.
- **Jobs are never saved**: a new or loaded game starts with an empty queue, so leave the map sound after every step.
- While `RoomRebuildHold` holds a map's room and region rebuild, a room lookup in a dirtied cell answers null, which the game's
  callers already handle.

## Logging

Log through the shared logger, in a static field named `Logger` (never `Log`, which would hide the game's class) on your Mod class:

```csharp
public static readonly Phobos.Logging.PhobosLog Logger = Phobos.Framework.Logging.Logs.For("My Mod", "My part");

if (Logger.DebugEnabled) Logger.Debug("what took work to build: " + detail);
```

- Every log made this way is listed under **Verbose logging** in D'thorga Framework's settings, where a player ticks the one they
  are chasing; `Debug` lines are written only then.
- **Make the logs in the Mod class**, so they exist by the time the settings window opens.
- The game-free pieces (message signatures, the bounded tally, "at most once per so many ticks") are in phobos-log:
  `Phobos.Logging.LogSignature`, `StormTally` and `Throttle`.
- The design is in [the logging record](development/archive/logging-framework-design.md).

## Tools for developers

- **Write every Def with all patches applied at the next start (dev mode)**, in D'thorga Framework's settings, or the dev action
  "Framework: write patched Defs at the next start": one file, `PhobosPatchedDefs/PatchedDefs.xml` in the RimWorld user folder, for
  `python scripts/query-defs.py patched <defName>`. **It holds other authors' Defs: keep it on your computer.** The code is
  `Debug/PatchedDefsDump`.
- **Show gases at the mouse (dev mode)**: a small label names every gas in the room under the mouse.

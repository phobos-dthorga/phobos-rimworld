# World lines: a line of your own across the world map

**D'thorga Framework lays things across the world map from tile to tile, and your mod can use it too**: a wire, a pipe, a trail of
posts. The player plans a route, caravans lay it with what they carry, their vehicles and aircraft help, and it wears, falls, is mended
and is taken up again. Our power lines run on it. **You write the line in XML, and code only for what it does.**

This guide follows the example mod [`examples/DthorgaLineExample`](../../examples/DthorgaLineExample/README.md), a bell wire between
homes: copy it, rename it, build it, and see it in the game. Every example below is taken word for word from its files. The design is
[docs/development/world/world-lines.md](../development/world/world-lines.md). [Back to the modders' guides](README.md).

## Read this first (gotchas)

- **Your mod needs D'thorga Framework 0.853.0 or later** (also spelt dthorga; load your mod after it). With code, add a reference to
  `PhobosFramework.dll` with `Private=false`. **Never ship our DLL with your mod**: the example's project leaves it out already.
- **A save holds the `defName` of your line and of what it is laid with.** Never rename either once you publish. If your mod is taken out
  of a save, its lines are gone from it.
- **A line needs at least one material Def** that names it in `<line>`. Without one the game says so in red at load.
- **A line that can fall or be cut needs a `mendCost`**, or the game says so in red at load: the letter tells the player what to bring.
- **It never falls and is never cut unless you say so**: `fallChancePerDay` and `cutEveryDays` start at 0. With them set, the player's
  own settings still decide: **Lines across the world map wear and fall**, and **Enemies cut your lines and cables**, which starts off.
- **It is laid over land only.**

## The line

<!-- from examples/DthorgaLineExample/Defs/BellWire.xml -->
```xml
<Phobos.Framework.WorldLines.PhobosWorldLineDef>
  <defName>DthorgaLineExample_BellWire</defName>
  <label>bell wire</label>
  <description>A thin wire on short posts. Pull it at one end, and a bell rings at the other.</description>
  <!-- What it does. Leave this out for a line that is only laid. -->
  <workerClass>DthorgaLineExample.BellWireWorker</workerClass>
  <!-- What the keys of its own texts begin with. Any it does not have are the kit's. -->
  <texts>DthorgaLineExample_</texts>
  <researchPrerequisites>
    <li>Electricity</li>
  </researchPrerequisites>

  <!-- Hours of one person of middling skill, by hand, on flat ground, for each tile. -->
  <layHours>6</layHours>
  <mendHours>2</mendHours>
  <tendHours>1</tendHours>
  <takeDownHours>2</takeDownHours>
  <mendCost><Steel>5</Steel></mendCost>
  <takeDownReturns>0.8</takeDownReturns>
  <!-- Mostly walking: short posts want little digging. -->
  <layShares><carry>0.6</carry><dig>0.1</dig><raise>0.3</raise></layShares>

  <!-- It falls about as often as a power line does, and enemies cut it a little less often. -->
  <fallChancePerDay>0.0004</fallChancePerDay>
  <cutEveryDays>40</cutEveryDays>
  <enemyTiles>4</enemyTiles>

  <ground>
    <steepest>LargeHills</steepest>
    <neverIn>
      <li>IceSheet</li>
    </neverIn>
  </ground>

  <look>
    <width>0.18</width>
    <standing>(0.86, 0.62, 0.35, 0.95)</standing>
  </look>
</Phobos.Framework.WorldLines.PhobosWorldLineDef>
```

- **Make `label` a plain lower-case noun** ("bell wire"): the kit's texts call the line by it.
- **You need no texts and no pictures to begin with.** The kit has its own for both.
- **Going over a line** is offered only for one that can fall.
- **The towns whose land it crosses do not mind.** Asking leave and losing goodwill are the power lines' own.

| Field | What it is | If you leave it out |
| --- | --- | --- |
| `texts` | What the keys of your own texts begin with ([below](#texts-of-your-own)) | The kit's texts |
| `workerClass` | Your code ([below](#what-it-does)) | The line is only laid |
| `stretchClass` | A `WorldStretch` of yours, for a line whose tiles keep something more in the save | `WorldStretch` |
| `researchPrerequisites` | Until all are done, the plan button is grey and names the first | Always offered |
| `layHours`, `mendHours`, `tendHours`, `takeDownHours` | Hours of one person's work for each tile. Hills make it more: 1.15, 1.4 and 1.8 times | 18, 5, 1.5 and 6, as a power line |
| `layShares`, `mendShares`, `tendShares`, `takeDownShares` | How that work divides into `carry`, `dig` and `raise`. A truck helps to carry, a drill rig to dig, a hovering aircraft to carry and raise | As for every line |
| `mendCost` | What mending a tile takes | Nothing |
| `takeDownReturns` | The share of the cost that comes back | 0.6 |
| `tendAfterDays` | A tile seen to more lately than this is passed by | 5 |
| `fallChancePerDay` | A new tile's chance of falling in a day, where a metre of rain falls in a year. Age, rain and trees make it more | 0: never |
| `cutEveryDays`, `enemyTiles` | How often a hostile town so near cuts it, in days on average | 0: never; 5 tiles |
| `ground` | `steepest` (`Flat`, `SmallHills`, `LargeHills`, `Mountainous`), and `onlyIn` and `neverIn`, lists of biomes. `water`: `Never`, `Also`, or `Only` with its ends ashore; a stretch in water wants a boat | All land that can be crossed |
| `pictures` | Paths under `Textures` for the buttons: `window`, `plan`, `lay`, `mend`, `tend`, `takeDown`, `stop` | The power lines' |
| `look` | On the world map: `texture` and `plannedTexture`, laid once along each tile; `width` beside its length; the colours `standing`, `fallen`, `leaving` and `planned` | As a power line |
| `keptElsewhere` | True for a line your own world component keeps ([below](#keeping-the-line-yourself)) | False: the kit keeps, saves and shows it |

## What it is laid with

<!-- from examples/DthorgaLineExample/Defs/BellWire.xml -->
```xml
<Phobos.Framework.WorldLines.PhobosWorldLineMaterialDef>
  <defName>DthorgaLineExample_SteelWire</defName>
  <label>steel wire</label>
  <description>Thin steel wire on wooden posts.</description>
  <line>DthorgaLineExample_BellWire</line>
  <order>0</order>
  <cost>
    <Steel>10</Steel>
    <WoodLog>15</WoodLog>
  </cost>
  <!-- And at every tenth tile, a relay. -->
  <partCost><ComponentIndustrial>1</ComponentIndustrial></partCost>
  <partEvery>10</partEvery>
</Phobos.Framework.WorldLines.PhobosWorldLineMaterialDef>
```

- `cost` is for each tile.
- **Give several, and the player chooses as the route is planned**, in their `order`. The one that comes first is shown under the mouse.
- **Another mod can add one to your line, or to ours.** A wire for power lines is a `PhobosPowerWireDef`, which has `ohmsPerKilometre` as
  well and needs no `<line>`, or `PhobosFramework_PowerCable` for the undersea cable ([power lines](../framework-modding.md#power-lines-across-the-world-map-framework-04550)).

## What it does

Subclass `WorldLineWorker` and override what you need:

<!-- from examples/DthorgaLineExample/Source/BellWireWorker.cs -->
```csharp
public class BellWireWorker : WorldLineWorker
{
    // The homes that have rung already, so that each attack rings once. Not saved: after a load it may ring once more.
    readonly HashSet<int> rung = new();

    static IEnumerable<Map> Homes => Find.Maps.Where(static map => map.IsPlayerHome);

    // Asked once a game hour, while there is any bell wire.
    public override void Hour()
    {
        foreach (Map home in Homes)
        {
            if (home.dangerWatcher.DangerRating != StoryDanger.High) rung.Remove(home.uniqueID);
            else if (rung.Add(home.uniqueID)) Ring(home);
        }
    }

    void Ring(Map attacked)
    {
        foreach (Map other in Homes)
            if (other != attacked && Net.Joined(attacked.Tile, other.Tile))
                Messages.Message("DthorgaLineExample_Rings".Translate(other.Parent.LabelCap.Named("HOME"), attacked.Parent.LabelCap.Named("ATTACKED")), attacked.Parent, MessageTypeDefOf.ThreatSmall);
    }

    // A figure of its own on each line's card in the window.
    public override WorldLineTile Tile(WorldLineRun<WorldStretch> run) =>
        new("DthorgaLineExample_Bells".Translate(), Homes.Count(home => home.Tile == run.From || Net.Joined(run.From, home.Tile)).ToString(), "DthorgaLineExample_BellsTip".Translate());
}
```

| Override | When it is called |
| --- | --- |
| `Hour`, `Day` | Once a game hour and once a day, while any line of yours is planned or stands |
| `Worked(stretch, kind, caravan)` | A caravan has laid, mended, gone over or taken up a tile. The caravan is null for a dev action |
| `Fell(stretch, cutBy)` | A tile has come down. `cutBy` is the town that cut it, or null |
| `PlanRefusal(from)` | Why no line can be planned from this tile, in the player's words, or null. **Asked every frame while a home or a caravan is selected**, so keep it cheap |
| `RouteNotes(figures)` | What else to say of a route before it is planned |
| `MaterialText(material, figures)` | What a route takes laid with one thing, and what it would be worth; null for the kit's words (from 0.894.0) |
| `WhatElse(stretch, cutBy, worst)` | A tile is coming down and its letter is being written: another title and what to add, or nulls (from 0.894.0) |
| `Offered` | False while homes and caravans should have no button for it yet. **Asked every frame**, as above (from 0.894.0) |
| `Tile(run)` | One figure for a standing line's card in the window, or null |

**`Net` is your lines in the loaded world**, and `WorldComponent_PhobosWorldLines.Of(yourDef)` gives the same from anywhere:

- `Joined(a, b)`: whether standing line joins two tiles.
- `All`: every stretch. Each has its tiles `a` and `b`, `Live` (it stands and is not down), and `YearsUntended`.
- `TouchingAll(tile)`: the stretches that meet at a tile.
- `Version`: goes up by one whenever a stretch or a job changes. Keep what you worked out until it does.
- `Fall(stretch)`: brings one down, with the letter.

What a worker keeps:

- **One worker is made for each world, and nothing of it is saved.**
- What a tile must remember goes in a `stretchClass` of yours. Call the base's `ExposeData`, and give your keys names of your own.
- If your code throws, the log names your Def once, your code rests until a save is loaded, and the line stays.

## A pipe of your own (from Framework 0.894.0)

**A pipe needs no code.** Our fuel line is all XML: copy `Common/Defs/Phobos/Framework/FuelLines.xml` from the Framework's folder. It takes:

1. `WorldPipeWorker` as the line's `workerClass`, and `PipeStretch` as its `stretchClass`.
2. `PhobosWorldPipe` among its `modExtensions`: `perDayAtOneTile`, `heldPerTile`, and what comes of a break (`spill`, `fireChance`, `fireChanceCut`, `goodwill`, and `townTiles`, how far a town may be and still mind: 3).
3. A building with `CompProperties_PhobosLinePump`, which names the `line`. It needs power, and a `tank` or the game's own fuel tank.
4. A `PipeAmount` text, which gives your numbers their unit.

- A material's part is **a pump on the way**.
- `networks` are the pipes at home it joins, by name: `Rimefeller:chemfuel`, `DubsBadHygiene:water`, or one of yours, registered with `PlantNetworks.Register`.

**A place on the world map can be an end too, with no map and no pump** (from 0.1044.0). Put `IPhobosPipeEnd` on your world object's class. The pipe finds it, and asks it
once a game hour what it has to send or room for. D'thorga Industry's pit sends town gas so (`WorldObject_PhobosPit.Gas.cs`).

**To refuse a route**, as a belt does past ten tiles, override `RouteRefusal` in your worker: the reason shows on the map and in the window, and nothing is planned.

## Texts of your own

Every text has a short name. **Yours is your `texts` beginning and that name; without one, the kit's is used.** The kit's are all in
`Languages/English/Keyed/PhobosWorldLines.xml`, each named `PhobosLines_` and the short name, with what each is given:

<!-- from examples/DthorgaLineExample/Languages/English/Keyed/DthorgaLineExample.xml -->
```xml
<DthorgaLineExample_PlanDesc>Choose where a bell wire should go from here. It is of use between two homes of yours: when one is attacked, the bell rings at the other.\n\nThe route is shown with what it takes before anything is decided. Then a caravan carrying steel and wood lays it.</DthorgaLineExample_PlanDesc>
<DthorgaLineExample_RunStands>rings</DthorgaLineExample_RunStands>
```

- `{LINE}` is your line's label, and `{LINECAP}` the same with a capital. Every text may use both.
- **If you change a button's words, change the letters that quote it**: `Fell` and `WasCut` name the button of `WorkMend`.

## Keeping the line yourself

For a line that is part of something larger, as power lines are part of who gets how much power:

1. Set `<keptElsewhere>true</keptElsewhere>`. The kit then makes no buttons, window, alert or store for it.
2. Subclass `WorldLineNet<TStretch>` with your own stretch, and hold one in your world component.
3. Every 250 ticks call `AdvanceAll`; once a day, `Wear`; and `Expose` from your `ExposeData`.
4. Have it drawn with `WorldLineNets.Register`, once at start-up.
5. Its buttons are `WorldLineButtons.Plan` and `ForCaravan`; its cards in a window, `WorldLineCards`.

`src/PhobosRadio/PowerLines` (in D'thorga Signals and Society) is the worked example: `PowerLineWorks` and `WorldComponent_PhobosPowerLines`.

## The pieces

All in the namespace `Phobos.Framework.WorldLines`. **The names are promised from Framework 0.853.0** ([stability](stability.md)): the
Defs and their fields, and the classes in this table.

| Piece | What it is for |
| --- | --- |
| `PhobosWorldLineDef`, with `WorldLineGround`, `WorldLinePictures`, `WorldLineLook`, `LineWorkShares` | A kind of line, in XML |
| `PhobosWorldLineMaterialDef` | What it can be laid with, in XML |
| `WorldLineWorker` | What it does |
| `WorldLineNet`, `WorldLineNet<TStretch>`, `IWorldLineNet` | The lines of one kind: kept, planned, worn and worked on |
| `WorldStretch`, `WorldLineRun<TStretch>`, `LineJob`, `LineWorkKind` | A tile's worth of line; a whole line as a list shows it; a caravan at work, and at what |
| `WorldLineFigures`, `WorldLineRoutes`, `WorldLinePlanner` | What a route takes; where one can go; choosing it on the world map |
| `WorldPipeWorker`, `PipeStretch`, `PhobosWorldPipe`, `CompProperties_PhobosLinePump` | A pipe and its pumps, in XML (from 0.894.0) |
| `IPhobosPipeEnd` | A world object as an end of a pipe (from 0.1044.0) |
| `WorldLineTexts`, `WorldLineTile`, `WorldLineCards`, `WorldLineButtons` | Its words, a figure on its card, the cards and the buttons |
| `WorldComponent_PhobosWorldLines`, `WorldLineNets` | Your lines in the loaded world; whose lines are drawn |
| `CaravanMachines`, `LineMachine` | A machine of yours that helps a caravan along any line: say so once at start-up with `CaravanMachines.Register` |
| `CrewFetch` | How a crew that runs short sends for more (from 0.896.0). The vehicles part fills it |

## Try it

- **World lines: finish every planned line and mend every fallen one, but power lines**: a dev action that skips the work.
- **World lines: bring down a stretch, but no power line**: another, for the letter, the alert and the mending.

# Kilns and zones for modders

How to write a machine whose fire warms one part after another, burns several fuels as one, or must never stop turning: all in XML, with no code. It adds to
[D'thorga Chemistry for modders](chemistry.md), which says how a plant is written; read that first. Everything here came with D'thorga Framework 0.1050.0.

**The whole of it at work** is
[`Plant_RotaryKiln.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Plant_RotaryKiln.xml), with its buildings in
[`RotaryKiln.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/RotaryKiln.xml).

## Read this first (gotchas)

- **A zone is a vessel.** Several in a row, joined by movers, are a long machine: each mover carries its solids on with their heat.
- **A group's name is used wherever a device's key is**: in a control's changes, a part's effects, a reading, a sound, a map look. It must not be any device's key.
- **A burner with a fan goes out with the electricity.** Without `fan` it burns on, as a wood fire does.
- **Put the control that turns the fires off last** where two controls set the same figure: the last one wins.
- **A plant's `changes` on a building are a different make of it**, not an upgrade, and are never taken off.

## A flame with somewhere to go

| Field, on a `Burner` | What it does |
| --- | --- |
| `flueThrough` | The vessels its flue gas passes after the one it heats, in order. Each takes its share of what the gas is hotter by |
| `flueShare` | That share, 0 to 1. A shorter kiln has less |
| `airThrough` | A vessel its air passes on the way in: the cooler, whose heat goes back to the flame |
| `airShare` | How near that vessel's heat the air comes, 0 to 1 |
| `fan` | It needs electricity |

```xml
<li>
  <key>oilBurner</key><group>fires</group><kind>Burner</kind><from>oil</from><to>burning</to><rating>21</rating><fan>true</fan>
  <reaction>PhobosReaction_ChemfuelBurning</reaction><excessAir>1.15</excessAir>
  <airThrough>cooling</airThrough><airShare>0.6</airShare>
  <flueThrough><li>calcining</li><li>drying</li></flueThrough><flueShare>0.75</flueShare>
  <watch>burning</watch><watchBelow>1455</watchBelow>
</li>
```

The books stay whole: what the gas gives a zone is what it carries less of to the chimney.

## Devices with one name

`group` on any device joins it to the others of that name. A fuel of your own, added by a patch, needs only its burner in the group: the banked fire, the
grate's wear and the sound then hold for it too.

```xml
<li><key>banked</key><label>banked</label><rests>true</rests>
  <changes><li><at>fires</at><figure>WatchBelow</figure><set>950</set></li></changes></li>
```

A figure read from a group is the sum of its devices; a picture follows whichever works hardest.

## One plant, several sizes

On `CompProperties_PhobosPlant`, `changes` are laid on the plant for that building alone. The 24-cell kiln is the 30-cell one with this:

```xml
<li Class="Phobos.Framework.Plants.CompProperties_PhobosPlant">
  <plant>PhobosPlant_RotaryKiln</plant>
  <changes>
    <li><at>fires</at><figure>FlueShare</figure><times>0.7</times></li>
    <li><at>stoneIn</at><figure>Rating</figure><times>0.78</times></li>
  </changes>
</li>
```

Its looks on the map keep their places on every size: write them for the largest, and give `wholeCells`, its length in cells, in the plant's `map`. On a shorter one each
keeps its distance from the nearer end.

## A shell that must turn

`CompProperties_PhobosRotaryKiln` (`Phobos.Framework.Plants.`), beside the plant's comp:

| Field | What it is |
| --- | --- |
| `burning`, `drive`, `shell` | The hottest vessel, the device that turns it, and the part that bends |
| `standby`, `standbyTank`, `standbyPerDay` | The upgrade that is its standby drive, the store it burns from, and kilograms a day |
| `shine`, `shineEnds`, `shellWidth` | A pale band's picture that slides over the shell, the cells it leaves out at each end, and the shell's width |

It bends after four hours still above 400 °C, unless the player has switched **A hot kiln that stops turning bends** off. Give the shell a wear of 0 a day, effects
that stop the drive, the movers and the fires at no health, and a service that mends it.

## A chute between neighbours

`CompProperties_PhobosChute` fills a store from any plant standing side to side with it that has the store named in `from`. Nobody hauls the good, so it needs no item.

```xml
<li Class="Phobos.Framework.Plants.CompProperties_PhobosChute">
  <vessel>clinker</vessel><substance>PhobosMatter_Clinker</substance><from>clinker</from>
  <wanting>It needs a rotary kiln standing against it, to take clinker from.</wanting>
</li>
```

## Smaller things

| Where | Field | What it does |
| --- | --- | --- |
| A control's option | `skips` | Steps of a batch left out while it is chosen: a retort opened hot has no cooling step |
| A hatch | `needs` | An upgrade it comes with: nobody fills it until that is fitted |
| A `turnaround` | `cleaner`, `cleanerCount`, `cleanerSaves` | A good that shortens the cleaning where the colony has it, how many, and the share of the work saved (half, if left out) |
| The building's comps | `CompProperties_PhobosLoud` (`Phobos.Framework.Sounds.`) | Loud only while the plant works, with nothing more to write |

## A furnace that must not go cold

Since Framework 0.1053.0, for a machine that is tapped by hand and never let out. The whole of it at work is
[`Plant_BlastFurnace.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Plant_BlastFurnace.xml), with its building in
[`BlastFurnace.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/BlastFurnace.xml).

| Where | Field | What it does |
| --- | --- | --- |
| A `Burner` | `pilot` | It lights again by itself, and nobody is asked to |
| A `Burner` | `airFrom` | It burns with the air of this mover, which brings in so much less for the rest. An oil lance is one: what it saves is what its oil burns |
| A `Mover` | `pacedBy` | It moves at the share of its rate that this other mover did: slag never ground without clinker |
| A plant's `care` | `hands` | Basic work does it, wholly and with no skill. It needs all its own words: `keep`, `keepTip`, `tip`, `longLeft`, `done`, `report` |
| The same | `hotVessel`, `hotAbove`, `askBelowOff` | Only while that vessel is this hot, and sooner once the plant is shut off |
| A map `Glow` | `device` | It glows only while that device works |
| The same, with no `vessel` | `colour` | A light no heat makes, as bright as its `device` works: a discharge tube |
| A plant's `easesTo` | a last option that `rests` | A machine that saves the batteries by standing hot, where going off would spoil it |

**`CompProperties_PhobosFurnaceHearth`** (`Phobos.Framework.Plants.`), beside the plant's comp, watches the hearth: `hearth` and `lining` are the vessel and the part, `irons` and
`dross` what sets solid in it, and `pig` the good broken out again. `standby` and `standbyTank` are the upgrade that drives the blower in a power cut and its tank; `ore`,
`oreControl`, `oreOption` and `oreRock` let it say where ore can come from on this map. It counts down from a day, spoils the lining below 1,100 °C, and gives the building its **Power it
first** button. The player's setting **A furnace gone cold loses its lining** holds for it.

**`GenStep_PhobosSeedOre`** (`Phobos.Framework.Plants.`) lays a rock of yours on new maps where the world's own ground has its metal: `forcedDefToScatter` is the mineable
Def, and the ore it gives says whose it is by `PhobosOreOf` (`Phobos.Framework.Environment.`), with the metal in `metal`.

## Salt, worn seals and leaks caught

Since Framework 0.1055.0, for works on salt water and poison gas. At work in
[`Plant_CellHall.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Plant_CellHall.xml),
[`Plant_BrineWorks.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Plant_BrineWorks.xml) and
[`Plant_ChlorineWorks.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Plant_ChlorineWorks.xml).

| Where | Field | What it does |
| --- | --- | --- |
| A device | `stopsFull` | A store: at 95% full the device stands, before what it makes has nowhere to go |
| A part's `wear` | `harmedBy` | A substance that settles in the part's vessel. At this many moles in each litre the part wears twice as fast; a new part takes it away |
| A store's `breach` | `seals`, `sealsBelow`, `sealsPerHour` | A part that lets the store leak once it is worn below this, with no blow struck |
| A well | `needs`, `drying` | It comes with an upgrade; or it fills as fast as the weather dries a pan, and never under a roof |

| Comp or extension | What it does |
| --- | --- |
| `CompProperties_PhobosDryingPan`, with `PlaceWorker_PhobosSaltWater` | A pan that must lie within `reach` cells of salt water, and says how fast it dries |
| `CompProperties_PhobosLeakCatcher` | Takes in what worn seals leak on any pipe it shares: `substance` into `vessel`, while it has power and `needsKilograms` of `needs` |
| `PhobosBleachExtension` on a good | Cleaning goes `faster` while it is stored; one does `messes`; a hospital room stays `cleaner` for `hours`. Add `StatPart_PhobosBleach` to the stat |
| `PhobosPicklingExtension` on a good | A forging press uses one for each `kilogramsEach` of steel, and the smith counts as three levels better |
| `CompProperties_PhobosWaterDosing` (`Phobos.Framework.Hygiene.`) | On a water tower of Dubs Bad Hygiene: one `chemical` keeps its water safe for `daysEach` |

## Somebody kept at a machine, and air that harms

Since Framework 0.1056.0. At work in [`MercuryHall.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/MercuryHall.xml) and
[`Plant_MercuryHall.xml`](../../mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/Plant_MercuryHall.xml).

- **Any plant whose `care` is `hands` gets the choice of one person**, with nothing more to write: a **Done by** button under that part in its window. A prisoner
  is taken out to it by `LordJob_PhobosKeptAtWork`, which opens doors for them with no Harmony patch.
- **A comp of yours that harms whoever works there** implements `IPlantHarmsWorkers` (`Phobos.Framework.Plants.`): `StateOf` is the words beside each name in that
  choice, and `ShowsOn` says when others see it.
- **`CompProperties_PhobosMercuryHall`** takes a plant's mercury out of its `pool` part by what its `device` makes of `product`: 75 g a tonne while the parts in
  `keptBy` are whole, 300 when they are gone. It `gives` a condition, `perHour`, to whoever is within `reach`; a sealed helmet and toxic resistance count.
- **`MapComponent_PhobosGroundTally`** keeps what was lost, by place, substance and quadrum, after the building is gone. `Lose` adds to it. Nothing reads it yet.

## Checks done

A device in no group, a flue through a vessel that is not there, a fan on something that is no burner, and a kiln that names what its plant has not are all said in red
when the game starts. The rules are tested without the game in `tests/PhobosFramework.Rules.Tests/RotaryKilnTests.cs`, `CharcoalRetortTests.cs`, `BlastFurnaceTests.cs`, `CellHallTests.cs` and `MercuryHallTests.cs`.

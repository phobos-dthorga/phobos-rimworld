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

## Checks done

A device in no group, a flue through a vessel that is not there, a fan on something that is no burner, and a kiln that names what its plant has not are all said in red
when the game starts. The rules are tested without the game in `tests/PhobosFramework.Rules.Tests/RotaryKilnTests.cs` and `CharcoalRetortTests.cs`.

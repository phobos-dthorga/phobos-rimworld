# Radioisotope power: a station's cell, and generators of our own (4 Dec 2026)

**Status (4 Dec 2026):** the **cell for radio stations is built** in Radio 0.186.0 and D'thorga Framework 0.440.0 ([as built](#the-cell-as-built), rows 1255 to 1258).
**Four generators are built** in Framework 0.441.0 ([as built](#the-generators-as-built), rows 1291 to 1296).

**The owner's request**, 3 Dec 2026, on RU21 of [the radio's upgrades](../radio-upgrades-review.md): "Perhaps we can make our own RTG that is similar to the one found in Rimatomics? I was going to
suggest that we use the Rimatomics RTG as a soft-dep but if we make our own, there are no dependencies plus we can improve on it, use our own radiation modelling all the way, etc. ^ ^ Although...
we could still use their plutonium as a soft-dep and fallback to uranium which is vanilla."

How to read it: **[O]** the owner's choice, **[A]** the agent's suggestion or figure, for the owner to revise, **[C]** read from code, **[D]** from a Def, **[authored]** a figure we make up and
label. **RTG** is a radioisotope thermoelectric generator: something radioactive keeps itself hot, and thermocouples turn a little of that heat into power. Nothing moves and nothing is refuelled.

## Read this first

- **The real fuel is not uranium.** Uranium's own decay heat is about a ten-millionth of a watt a gram: 70 W by that would take thousands of tonnes
  [from memory, unverified; a rough sum]. **Uranium as the fuel is a game simplification** [O],
  there so that nothing but the game is needed. With Dubs Rimatomics, plutonium takes its place, which is what the real ones use.
- **The station's cell never wears and never runs down** [A]. A real one loses about 0.8% a year, and so do the generators [O].
- **The cell gives no radiation** [A]: sealed, plutonium's alpha particles stop in its own case. Broken open, a generator or a cell can leave dust [O].

## What the real ones are

Read on 4 Dec 2026 on Wikipedia's page on [radioisotope thermoelectric generators](https://en.wikipedia.org/wiki/Radioisotope_thermoelectric_generator), partly as a summary.

| Thing | Power | Heat | Weight |
| --- | --- | --- | --- |
| Plutonium-238 | | 0.57 W a gram; half gone in 87.7 years, about 0.79% a year | |
| The spacecraft kind (Cassini, New Horizons) | 300 W | 4,400 W | About 57 kg, 7.8 kg of it plutonium |
| The Mars rovers' | About 110 W | About 2,000 W | Under 45 kg, about 4 kg of it plutonium |
| A Soviet lighthouse's, strontium-90 (Beta-M) | 10 W | 230 W | 560 kg |
| Another of those (Gorn) | 60 W | 1,100 W | 1,050 kg |

- **About 5 to 7% of the heat becomes power.** The rest warms whatever is near.
- The Soviet Union built 1,007 for lighthouses and beacons nobody lived at; the last was removed by 2021. **The danger was never an explosion but a person**: people who found a bare source and
  warmed themselves by it at Lia in Georgia, in 2001, were badly burned, and one is reported to have died.
- So a 70 W plutonium cell weighing about 45 kg is a fair match for the rovers' [our own comparison].

**Dubs Rimatomics' generator** [D, `python scripts/query-defs.py patched RimatomicsRTG`]: one cell, can be packed up, 1,200 W, 20 kg, for 100 steel, 250 silver, 120 plutonium, 4 components and
1 advanced component, 20,000 work. What its class does beyond making power was not read.

## The cell, as built

**Radio 0.186.0, with D'thorga Framework 0.440.0** (RU21). An upgrade for the radio desk, the radio terminal and the HF station. It sits inside the station's case, so by the shared rule it has no
picture. Every figure is authored [A].

| | |
| --- | --- |
| Power | **70 W**, day and night |
| Cost | 15 plasteel, 40 uranium, 2 components; with Rimatomics, 7 plutonium in place of the uranium, as much a watt as its own generator takes |
| Work and skill | 2,400 and Construction 7, after Fabrication |
| Heat | 5 of the game's units a second, about a quarter of a heater (21), whether the station is on or off |

- **Why 70 and not the 60 first written** [A]: a desk draws 60 W standing by and about 68 W while it sends [D]. At 60 it would drop out each time somebody spoke. At 70 it needs nothing else, ever.
- **The other two draw more than it gives**: an HF station 80 W standing by, a terminal 150 W. There it needs a station battery beside it. With the cell an HF station that only listens runs about
  4.5 days on the lithium battery and 2.5 on the lead-acid, against 13.5 and 7.5 hours without. It shortens what the grid is asked for as well.
- **What is left over charges the battery**, as the station's solar panel does.
- **A battery that has cut out waits for a little charge** before it gives power again, a tenth above its low warning [A] [C: `SteadySourceRule.RestartShare`]. Without the wait, a station charged by
  something smaller than its own draw would come and go every few minutes, with a message each time. This holds for a station on solar alone too.
- **Saves**: one value more on a station's battery, read as false from an older save. A cell taken off leaves nothing behind.
- **Cost** [not measured]: a few sums in a step the battery already takes every 250 ticks; heat pushed in that step and no other.

| The four questions | |
| --- | --- |
| What does it let the colony do? | Leave a desk at a camp or a relay hut for good, with no fuel, panel or power line |
| What does it stop? | Uranium spent here is not armour or a warhead |
| What does it change nearby? | It warms its room, winter and summer |
| Who notices outside? | Whoever calls in a blackout, and is answered |

## The generators, as built

**D'thorga Framework 0.441.0** [O: in the Framework, so that no mod is needed for it], rows 1291 to 1296. How to use them is in the
[player guide](../../player-guide/getting-started.md#radioisotope-generators).

### What the owner chose, 4 Dec 2026

| Asked by card | Answer |
| --- | --- |
| Which sizes? | Both: one by one, and two by two |
| Does it weaken with the years? | Yes, as real ones do |
| What when it is broken, by default? | Realistic, with Mild and Harsh on the setting |
| Which picture of each size, of two? | **Both of each.** "#2 has less fins and the other, #1, has many more, almost double"; "#2 feels much smaller while #1 feels much larger. Do with that information as you feel like" |

**So there are four** [A, on the owner's remark about the fins]: fins are what sheds the heat, so twice the fins is twice the power. The owner, when told: "That works".

### The four [authored, but for Rimatomics' figure of 120 plutonium for 1,200 W]

| | 150 W | 300 W | 600 W | 1,200 W |
| --- | --- | --- | --- | --- |
| Size | 1 by 1 | 1 by 1 | 2 by 2 | 2 by 2 |
| Fuel: uranium, or plutonium with Rimatomics | 85 or 15 | 170 or 30 | 340 or 60 | 680 or 120 |
| Steel, plasteel | 40, 10 | 60, 15 | 120, 35 | 200, 60 |
| Components, advanced components | 1, 0 | 2, 0 | 3, 1 | 4, 1 |
| Heat, in the game's units a second (a heater is 21) | 10.5 | 21 | 42 | 84 |
| Work, skill | 5,000, 6 | 8,000, 7 | 14,000, 8 | 22,000, 9 |
| Weight with uranium, with plutonium | 120, 50 kg | 220, 80 kg | 450, 170 kg | 850, 290 kg |
| After | Fabrication | Fabrication | Advanced fabrication | Advanced fabrication |

- **Power and heat fall by half in 87.7 years**, plutonium-238's half-life, about 0.8% a year [C: `RadioisotopeRule.Left`]. The age is worked out from the tick it was built, so nothing is counted.
- **Packed up it goes on ageing and warms nothing** [simplification], except when it is carried in a vehicle: since Framework 0.707.0 it charges the vehicle's batteries and warms it ([carried](../rtg-carried.md)).
- **No switch, no breakdowns, no short circuit in rain and no EMP** [A]: nothing in one moves, and nobody can turn decay off.
- **No radio noise** [A]: no inverter and no spark. It carries the Radio Framework's own mark for that, read only where that mod is ([machine noise](../radio-machine-noise.md)).
- **It warms its room up to 150 degrees** [A], so an airtight closet does become an oven.
- **They stand in the Architect's D'thorga tab itself**, in no sub-tab [A], as they serve every other.

### The fuel, and a change from the design

**The design had a sealed hot capsule left lying to be picked up. It is the fuel itself instead** [A]: the building names its fuel under the game's own `forcedCostLeavings`, so it comes back whole
when one is taken down or destroyed with its capsule whole, and no new item or picture is needed. **Built anew from old fuel, one starts afresh** [simplification]: uranium in a stockpile has no age.

### When one is broken, a risk

| Grade | What happens |
| --- | --- |
| Mild | The capsule always holds |
| **Realistic, the default** [O] | Only an explosion, or a fire of 1,000 degrees or more round it, can open it, and then one time in ten |
| Harsh | Breaking it always opens it |

- **It may crack twice over**: once as it falls below a third of its health, and once as it is destroyed [A]. Each bullet after that is no new chance.
- **Cracked**, it gives no power or heat, says so, and has no fuel to give back. A letter tells the player what to do.
- **The dust** lies in 3, 5, 8 or 12 cells, up to three layers in the middle. Rain does not wash it off, it does not fade, and each layer takes about four times the work of ash to clean [authored].
  It is drawn with the game's own ash, tinted.
- **The dose**: 0.1 Gy an hour in the thickest dust, less where it is thin, times the share of the air a mask lets through [authored]. Real plutonium dust harms by what stays in the lungs for years,
  not by a dose in the hour. One kind of dose is what the model has, so this is a simplification. It goes through the Framework's one door (`RadiationDoses`) to
  [D'thorga Medical's model](../systems/medical-radiation.md). Without that, the dust is only dirt.
- **Nobody keeps out of it by themselves** yet: an allowed area does that.

| The four questions | |
| --- | --- |
| What does it let the colony do? | Power and warmth anywhere, for a lifetime, with nothing brought to it |
| What does it stop? | Much uranium or plutonium stands in one place, and is not armour or a warhead |
| What does it change nearby? | The room's warmth always, summer too; the ground round it if it is ever broken open |
| Who notices outside? | Nobody on the radio, as it makes no noise. A raider's explosion may open it. Raiders who come for it are an idea for later [A] |

- **Saves**: two values on each, the tick it was built and whether it cracked. Removing the mod removes the buildings and their fuel, as with any other.
- **Cost** [not measured]: a power and a heat sum on the rare tick; for the dust, one look at the game's own list four times an hour, and a walk of its cells only where there is some.
- **Also used by** the over-the-horizon radar's two far sites (Radio 0.200.0): generators are carried there packed and give the site what they still make (`WattsNow`, Framework 0.447.0).
- **Code**: `Rules/RadioisotopeRule.cs` (tested), `Power/CompPhobosRadioisotope.cs`, `Power/RadioisotopeCapsule.cs`, `Power/MapComponent_PhobosHotDust.cs`.

## The cell can crack too

**Framework 0.441.1**, with Radio 0.188.1 for the cell's own description; row 1371. The owner, 4 Dec 2026: "Yes please, let the station cell crack too".

- **One rule for both** [C: `Power/RadioisotopeCapsule.cs`]: the same setting, the same two chances (falling below a third of its health, and being destroyed). Here the health is the station's.
- **The dust lies in 2 cells** [A], against 3 for the smallest generator.
- **In a station still standing the cell is lost as an upgrade** [A], so the pane no longer lists it, its watts and warmth stop, and another can be fitted. Nothing new is saved.
- **No fuel comes back from a wrecked station**, cracked or not: a station's upgrades have always been lost with it.
- **Packed up, nothing happens to it**, as with the generators [simplification].

## Questions for the owner

None is open: all four were answered on 4 Dec 2026.

## Carried generators

**Carried generators** (a cradle in a vehicle, extras at a relay mast, warm caravans, people who come for one) are designed in
[a generator that works where it is carried](../rtg-carried.md) (15 Dec 2026); the owner answered its five cards the same day.

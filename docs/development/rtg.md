# Radioisotope power: a station's cell, and a generator of our own (4 Dec 2026)

**Status (4 Dec 2026):** the **cell for radio stations is built** in Radio 0.186.0 and D'thorga Framework 0.440.0 ([as built](#the-cell-as-built), rows 1255 to 1258, not yet tested in game).
**The generator building is not built**: it is designed here, and waits for the owner's answers to [the questions](#questions-for-the-owner) and their word to build.

**The owner's request**, 3 Dec 2026, on RU21 of [the radio's upgrades](radio-upgrades-review.md): "Perhaps we can make our own RTG that is similar to the one found in Rimatomics? I was going to
suggest that we use the Rimatomics RTG as a soft-dep but if we make our own, there are no dependencies plus we can improve on it, use our own radiation modelling all the way, etc. ^ ^ Although...
we could still use their plutonium as a soft-dep and fallback to uranium which is vanilla."

How to read it: **[O]** the owner's choice, **[A]** the agent's suggestion or figure, for the owner to revise, **[C]** read from code, **[D]** from a Def, **[authored]** a figure we make up and
label. **RTG** is a radioisotope thermoelectric generator: something radioactive keeps itself hot, and thermocouples turn a little of that heat into power. Nothing moves and nothing is refuelled.

## Read this first

- **The real fuel is not uranium.** Uranium's own decay heat is about a ten-millionth of a watt a gram: 70 W by that would take thousands of tonnes
  [from memory, unverified; a rough sum]. **Uranium as the fuel is a game simplification** [O],
  there so that nothing but the game is needed. With Dubs Rimatomics, plutonium takes its place, which is what the real ones use.
- **The cell never wears and never runs down** [A]. A real one loses about 0.8% a year.
- **The cell gives no radiation** [A]: sealed, plutonium's alpha particles stop in its own case. What happens when one is broken open is the generator's question, and the cell will follow its answer.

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

## The generator building (design, not built)

**In D'thorga Framework** [O], so that no mod is needed for it, and useful to everything that takes power.

### What it would be [A]

| | Ours, small | Ours, large | Rimatomics' |
| --- | --- | --- | --- |
| Power | 300 W | 1,200 W | 1,200 W |
| Size | 1 by 1, can be packed up | 2 by 2, can be packed up | 1 by 1 |
| Fuel in it | 170 uranium, or 30 plutonium | 680 uranium, or 120 plutonium | 120 plutonium |
| Heat | 21 a second, as one heater | 84 a second, as four | Not read |
| Falls by | 0.8% a year, or nothing | The same | Not read |

- **What ours would add over Rimatomics'**: it warms a room, so it heats a freezing hut or spoils a cold store; it weakens with the years; its dose is our own; and it is drawn with fins that show
  where the heat goes.
- **It keeps no fuel to fill.** It is built with its fuel inside. Taken down, the fuel comes back whole [A], as it has hardly been used.
- **Heat is the use of it, as much as power.** Beside a vehicle's bay in winter, in a greenhouse, or at a relay on a mountain.

### When one is broken [A], a risk

By the shared rule a risk has a grade and a setting. Whole, it gives nothing: the case stops it. **Destroyed, or knocked below a third of its health, the capsule may crack**:

| Grade | What happens |
| --- | --- |
| Mild | The capsule always holds, as the real ones are built to. The fuel lies there as a sealed hot capsule, to be picked up and built in again |
| Realistic, the agent's lean | It nearly always holds. A blast or a fire of more than 1,000 degrees cracks one in ten: contaminated dust in a few cells, and a dose to whoever stands there unmasked |
| Harsh | Any destruction cracks it |

- **The dose comes in by the Framework's one door** (`RadiationDoses`) and is worked out by D'thorga Medical ([radiation](systems/medical-radiation.md)). With Medical absent or its model off, a
  cracked one leaves its dust and does no harm.
- **Cleaning up is the colony's work already**: suits, masks and the radiation control line are built.
- **Raiders who know what it is** may go for it, or take it [A, an idea for later].

### Its picture, its save and its cost

- **A picture of its own is needed**, and a turned and packed one. Paid pictures need the owner's word and credit.
- **Save**: when it was built, so that its power is worked out and not counted down. Removing the mod removes the building, as with any other.
- **Cost**: nothing every tick. Its power changes once a day; its heat goes out on the rare tick, as a heater's does.

| The four questions | |
| --- | --- |
| What does it let the colony do? | Power and warmth anywhere, for a lifetime, with nothing brought to it |
| What does it stop? | Much uranium or plutonium held in one place |
| What does it change nearby? | The room's warmth always; the ground round it if it is ever broken open |
| Who notices outside? | Raiders, if the owner wants that; nobody on the radio, as it makes no noise at all |

**That last line is worth something of its own** [C]: a generator with no moving part, no inverter and no spark makes no radio noise, so it is the one power source that belongs beside an antenna
([machine noise](radio-machine-noise.md)). Noise there comes by layer, and this building would say it makes none.

## Questions for the owner

Asked by card; none is answered yet.

1. **Which generators?** Both sizes (the agent's lean), the large alone, or the small alone.
2. **Does it weaken with the years?** 0.8% a year as a real one does (the lean: after 20 years a 1,200 W one gives about 1,020 W), or never.
3. **What when it is broken?** Mild, Realistic (the lean) or Harsh as the default, with the other two on the setting.
4. **Should the stations' cell follow it?** Then a station destroyed with a cell in it runs the same small risk, under the same setting.

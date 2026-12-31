# Home power and machines

What D'thorga Framework does for every building at home: idle machines that use less power, lights that go out behind you, generators
that need no fuel, and machines that show when something is wrong. [Back to the guide](README.md).

## The five-minute version

- **Idle buildings use a tenth of their power, and lights go out in empty rooms.** It works by itself; there is nothing to build.
- **A radioisotope generator** gives power day and night with no fuel, and warms its room, summer too.
- **An amber lamp on a machine means it needs you.** Select it, and its pane or window says why.
- **All of it is under Options > Mod settings > D'thorga Framework > Machines and power.**

## Read this first (gotchas)

- **LightsOut and Turn It On and Off - RePowered do the same job**: while either is active, standby power switches itself off.
- **A radioisotope generator cannot be switched off.** Never put one in a cold store, or where shells land.
- **D'thorga machines break down by chance, as the game's do, unless you choose otherwise** ([by use](#machines-that-break-down-by-use)).

## Standby power

D'thorga Framework makes idle buildings use less power, and puts indoor lights out when no one is in the room. It is on by default.

- **Lights:** an indoor light goes dark about ten seconds after no one awake is left in its room, and comes on within about a second
  when someone walks in. Outdoor lights and sun lamps stay as they are.
- **Machines:** idle, each of these draws **10%** of its power. Its power line shows the lower figure, and its description says it
  is on standby.

| Building | Draws its full power only while |
| --- | --- |
| Workbench, research bench, television | Someone works at it or watches it |
| Turret | It has a target |
| Hydroponics basin | Something grows in it |
| Vitals monitor | A bed beside it is occupied |
| Powered door | It stands open |

- **Nothing stops working.** A turret on standby still fires, a door still opens at once, and a bench starts at full power the
  moment someone starts work.
- **Find it under Options > Mod settings > D'thorga Framework > Machines and power, Standby power**: a switch for each kind, and how much an
  idle building draws (0% to 30%).
- **It switches itself off while LightsOut or Turn It On and Off - RePowered is active**, as they do the same job. Switch those off
  to use it.
- Safe to add to a colony and to remove from one.

## Radioisotope generators

D'thorga Framework adds four generators with nothing that moves and nothing to fill (Architect, **D'thorga**). They give power day
and night.

<!-- generated: table radioisotope-generators -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Cost column, the After column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Generator | Size | Cost | Warms like | After |
| --- | --- | --- | --- | --- |
| Small, 150 W | 1 by 1 | 40 steel, 10 plasteel, 85 uranium, 1 component | Half a heater | Fabrication |
| Small, 300 W | 1 by 1 | 60 steel, 15 plasteel, 170 uranium, 2 components | A heater | Fabrication |
| Large, 600 W | 2 by 2 | 120 steel, 35 plasteel, 340 uranium, 3 components, 1 advanced component | Two heaters | Advanced fabrication |
| Large, 1,200 W | 2 by 2 | 200 steel, 60 plasteel, 680 uranium, 4 components, 1 advanced component | Four heaters | Advanced fabrication |
<!-- end generated -->

- **They cannot be switched off, and they warm the room in summer too.** Put one in a frozen hall or a greenhouse, never in a cold
  store. Outdoors the heat is lost.
- **Keep them away from fighting.** Whole, they give no radiation. An explosion that destroys one, or damages it below a third of
  its health, can crack the capsule one time in ten. Then radioactive dust lies round it, and its fuel is lost.
- **To clean the dust up**: put the place in the home area, send one person **in a gas mask**, and keep everyone else out with an
  allowed area. Rain does not wash it off and it does not fade. Lingering in it without a mask is a small dose an hour, which adds
  up (needs [D'thorga Medical's radiation](medical-radiation.md); without it the dust is only dirt).
- **What a break does is a setting**: Options > Mod settings > D'thorga Framework > Fire, gas and launches, Radiation, **When a radioisotope
  generator or cell is broken**. A vehicle wrecked by an explosion can crack the one it carries, by the same setting.
- **The [cell in a radio station](radio.md#station-batteries-and-solar) follows the same setting**: a station destroyed, or damaged
  below a third of its health, can crack it. That leaves dust in a cell or two, and a station still standing needs another cell.
- **The fuel comes back whole** when you take one down, or when one is destroyed and its capsule holds. They can be packed up and
  moved, and are heavy.
- **They weaken slowly**, by 0.8% a year: after 20 years a 1,200 W one gives about 1,020 W. The pane says how much is left. One
  built anew from old fuel starts afresh.
- **They make no radio noise**, so they are the one power source to put beside an [antenna](radio.md).
- **With Dubs Rimatomics** they take its plutonium instead: 15, 30, 60 and 120. They are much lighter then.

Away from home:

| Where it is | What it does |
| --- | --- |
| A small one, packed up in a vehicle's cargo | Keeps working: it charges the vehicle's batteries day and night, and a booster pack aboard while parked. It warms only the cargo, and gives the people aboard a very small dose over time (with D'thorga Medical's radiation) |
| A small one in a **radioisotope generator cradle** (Vehicle workshop, Living aboard) | The strongest small one aboard is strapped in under the body. Its heat also keeps the parked engine and the batteries warm, and warms the cab, which grows hot in hot country |
| In a caravan | The caravan camps warmer at night: about ten degrees for a 300 W one, fifteen at most, and never above 20 degrees, so fewer cold injuries on a long trip through snow |
| Left at a repeater mast | Runs the mast's amplifiers, a weather station, a listening post and a radio beacon: [the repeater mast](supply-network.md) |

## Machines that break down by use

The game breaks machines down by chance. **Machines break down by use, not by chance** (off to start) changes that for D'thorga
buildings only:

- **A machine fails after long running**, about 228 days with power on average, some much sooner and some later. Switched off, it does not age.
- **It says so beforehand.** Near its end its text says it is due, and a builder services it for 10 steel, which starts its count again.
- **Keep it cool**: in a room above 40 °C it ages half as fast again.
- **A machine whose own parts wear** ([Chemistry](chemistry.md)'s, for one) never breaks down by chance at all: its wear stands in.
- Buildings already standing begin part-way through their lives, so they do not all fail together. Switch it whenever you like.

## What a building shows you

Every D'thorga sound that warns you also has a sign you can see:

| What you see | What it means |
| --- | --- |
| An **amber lamp**, flashing for ten seconds, then steady | A machine is in trouble. It goes out when the trouble clears |
| A **small amber lamp** at a machine's corner | It switched itself off to keep the batteries' charge, and comes back by itself |
| **Two amber beacons** flashing in turn | A launch silo's doors or a dry dock's water is about to move |
| **Red lights** on a mast at night or in fog | The mast is 30 m or taller |
| **White fog or shimmer** in the air | Gas let out or leaking; most gases cannot be seen, so this is the heat or cold of it |
| **Smoke or drips** from a machine | A fault, in the colour of what burns or leaks |
| Haze or dark puffs from a stack | Only how hard the machine works |

**Building effects** sets how much is drawn: **Full**, **Light** (every warning in full, the smoke and steam of work thinned) or **Off**
(nothing is drawn, warnings and lamps included; faults still show on tabs and in messages). **If you do not hear well, keep it at Full or
Light.**

<!-- guide covers: PhobosFramework_Radioisotope* at radioisotope-generators -->

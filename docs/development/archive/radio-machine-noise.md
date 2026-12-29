# Every machine is radio noise: the four-layer rule (30 Nov 2026)

**Status (30 Nov 2026):** MN1 is built (the noise report, `python scripts/machine-noise.py`, [as built](#mn1-as-built-the-noise-report)),
and MN2, MN6, MN7 and MN8 in Radio Framework 0.115.0 (the four layers in the game, merged sources, the inspect line and the setting,
[as built](#mn2-mn6-mn7-and-mn8-as-built-radio-01150)), and MN4 and MN5 in 0.117.0 (the blanker cuts clicks alone, noise by band, world
links hear the colony, [as built](#mn4-and-mn5-as-built-radio-01170)). **The levels were checked
against real limits on 3 Dec 2026 and were too loud** ([the check](#the-levels-against-real-limits-checked-3-dec-2026)), and were set afresh the
same day in 0.158.0, with MN11, MN12 and the model's faults ([as built](#the-noise-worked-out-afresh-as-built-radio-01580); rows 1064 and 1065). **The owner's
colony was looked over again on 27 Dec 2026**, and the machines judged wrongly put right in 0.563.1 ([the assessment](#the-assessment-of-27-dec-2026-as-built-radio-05631); row 3175). **Running petrol engines,
thunderstorms on HF and quiet microwave dishes** are built in 0.564.0 ([as built](#ignition-storms-and-the-dish-27-dec-2026-as-built-radio-05640); rows 3182 to 3185).
MN3, MN9 and MN10 are not built. The owner asked for this record the same day, and answered its
seven choices the same day ([the owner's choices](#the-owners-choices)).

**The owner's idea**, 30 Nov 2026: "In order to handle as many things as possible within a player's game that could be sources of
interference towards a radio transceiver, we'll implement a quadruple-layer rule as follows: Specifically Named Devices -> Devices by
Function (if available but otherwise defer to the next layer) -> Devices by Group -> How much power is consumed by any particular
device at that moment in time." And, on the agent's answer that power draw alone guesses badly: "The final layer was more to catch
strays that we hadn't accounted for".

It builds on [radio ties with other mods' things](../radio/radio-ties-with-other-mods.md#noise-and-walls-by-xml-alone) (row RT11, which
tags machines one at a time and warns of the cost) and [electronic warfare](../signals-and-defence/electronic-warfare.md) (EW2, noise scaled to a mode's
bandwidth; the "noise seam" for sources that are not colony buildings).

How to read it: **[C]** read from code, **[D]** from a Def, **[inferred]** the agent's reading, **[authored]** a figure we would
make up and label, **[unverified]** a real-world claim with no source read for this record. **[O]** the owner's choice, **[A]** the
agent's default or lean, for the owner to revise.

## Read this first

- **Only five machines make radio noise today** [C]: the wood-fired and chemfuel generators, the geothermal generator and the battery
  (`mods/PhobosRadioFramework/Common/Patches/Noise.xml`), and the radio terminal (`Stations.xml`). Every other machine, in the game or
  in any of the owner's ~360 mods, is radio-silent. That gap is what this record fills.
- **The cost is the whole design.** Today each noise source is added up at both ends of every link and for every cell the coverage
  picture paints (`NoiseService.LocalNoiseDbm` [C]). The four layers turn *every* powered building into a source. **Without merging
  nearby sources (MN6) this would be a performance hog**, and the radio's first rule is performance.
- **Watts alone guess badly** [A, the agent's disagreement, accepted by the owner]: radio noise comes from switching, not from how much
  power is used. A 2 kW resistive heater is close to silent; a 50 W LED driver or a solar inverter can wipe out HF **[unverified: hams'
  common experience, no source read]**. So power draw **scales** the upper layers, and on its own it only **catches strays** (the
  owner's intent) with a deliberately low figure.
- **Turning it on makes existing colonies noisier.** Links that worked may weaken after the update. The setting (MN8) lets the player
  pick how deep the guessing goes.
- **Nothing here is tested in game**, and nothing is built.

## How the radio's noise works today

| Piece | What it does | Where |
| --- | --- | --- |
| `RadioNoiseExtension` | A level at 1 m in dBm in 12.5 kHz, a radius in cells, when it is noisy (always, connected, powered on), and whether it is a computer (the terminal-noise setting) | `src/PhobosRadio/Defs/Extensions.cs` [C] |
| The snapshot | Every 60 ticks (`recomputeIntervalTicks` [D]) or when the net is marked dirty, walks `map.listerBuildings.allBuildingsColonist`, keeps those whose Def has the extension and is active | `NoiseService.Snapshot` [C] |
| The sum | Each source by the inverse-square law, faded to nothing towards its radius, power-summed at a cell | `NoiseService.LocalNoiseDbm`, `NoiseFloor.FadeDb` [C] |
| Bandwidth | Noise is quoted in 12.5 kHz and scaled to the mode's bandwidth (EW2) | `NoiseFloor.TotalDbm` [C] |
| The noise blanker | Cuts **all** colony noise by its figure, whatever kind it is | `NoiseFloor.BlankedDbm` [C], Radio 0.86.0 |
| Band | Local noise is the same on every band | `LocalNoiseDbm` takes no band [C] |

## The four layers, and a fifth on top

Each machine's **noise profile** is worked out **once, when the game loads**, per ThingDef, and kept. The most specific layer that knows
a field wins (MN2).

| Layer | What it reads | Who writes it | Example |
| --- | --- | --- | --- |
| **0. The player's word** [O] | A per-machine choice in the mod settings: noisy, quiet, or let the game guess | The player, in game | "My modded fridge is wrongly loud: quiet" |
| **1. Named devices** [O] | `RadioNoiseExtension` on that ThingDef, by our XML or a tie-in | Us | The geothermal generator, −55 dBm at 1 m, 16 cells |
| **2. By function** [O] | The Def's comps and classes (table below) | The function table, ours | Anything with `CompPowerPlantSolar`, or a mod's class that inherits from it |
| **3. By group** [O] | The build-menu category (`designationCategory`): Power, Production, Temperature, Security, Joy, Misc... | The group table, ours | An unknown Production building |
| **4. Strays** [O] | Only its power draw right now, at a low "unknown electronics" figure | Nobody: the catch-all | A modded machine nobody classified |

**A "silent" mark** [A]: layer 0 or 1 can say a machine is **quiet**, which stops the cascade. Without it, "we checked, it is quiet"
reads the same as "unknown", and a lower layer's guess wins.

### By function: what the game's own code shows

Every type below was confirmed in the game's code with `scripts/query-code.py` (30 Nov 2026) [C]. **Mods inherit from these**: DMSE's
`CompPowerPlantPhotovoltaic` inherits from `CompPowerPlant` [C], and Vanilla Expanded's `PipeSystem.CompPowerPlantNeedResource`
likewise [C]. So the function test follows inheritance, most specific type first.

| What the Def has | Kind of noise it is given [A] |
| --- | --- |
| `CompPowerPlantSolar` (and anything inheriting) | Steady hash: an inverter |
| `CompPowerPlantWind`, `CompPowerPlantWater` | Steady hash: generator and inverter |
| `CompPowerPlant` with a fuel (`CompRefuelable`) | Clicks: ignition |
| `CompPowerPlant` of any other kind (steam, gravcore, ancient reactor...) | Steady hash |
| `CompPowerBattery` | Steady hash, quiet: a charge controller |
| `CompTempControl` (heaters, coolers) | Clicks: compressor and thermostat |
| `CompHeatPusherPowered` with no temperature control | Quiet: a resistive load |
| `CompGlower` with power (lamps, sun lamps) | Steady hash: ballast or LED driver |
| `Building_WorkTable` with power | Clicks: motors |
| `Building_CommsConsole`, `Building_ResearchBench` | Whistles: digital electronics |
| `Building_TurretGun` with power | Clicks, short bursts: traverse motors |

### Strays (layer 4)

A machine that no other layer knows gets **only** a low, capped "unknown electronics" figure **[authored]** [O], scaled by its power draw
right now, of the steady-hash kind. That way it is counted, but never louder than a machine we did classify. **MN1's report lists
every stray**, so that each one we care about can be moved up into layers 1 to 3.

## Each field falls through on its own (MN2)

A profile is several fields, and each one comes from the most specific layer that knows it, like a style sheet's cascade [O]:

| Field | Usually comes from |
| --- | --- |
| **Kind of noise** (steady hash, clicks, whistles, quiet) | Layer 1, else 2, else 3, else "steady hash" |
| **Noise per watt** (dBm at 1 m per watt, in 12.5 kHz) | Layer 2 or 3 **[authored]** |
| **Watts right now** | Read live at each snapshot from `CompPowerTrader` |
| **A fixed level** (ignores watts) | Layer 1 only, as the five tagged machines have now |
| **When it is noisy** | Any layer; default "while powered on" |

**Level = noise per watt + 10·log₁₀(watts now)**, so **doubling the power adds 3 dB**. Power changes during play: benches drop to
`idlePowerDraw` when nobody works at them [C], solar follows the sun, heaters cycle. So a solar field is quiet at night and loud at
noon, without anyone writing a figure for that mod's panel.

## The rows

**Kind**: XML, C#, or a tool. **Risk** follows the shared design rule (a riskier behaviour has a setting; high or higher starts off).

| Row | What | Kind | Risk and default |
| --- | --- | --- | --- |
| MN1 | **The noise report, before any game code** (built: [as built](#mn1-as-built-the-noise-report)): a tool reads every Def as patched in the owner's mod list and lists each powered ThingDef with the layer that would catch it, the kind and figure it would get, and the strays. Counts per layer at the top | Tool (beside `scripts/query-defs.py`) | None: no game change. **Take first** [A] |
| MN2 | **The cascade itself**: profiles per ThingDef worked out at load, fields falling through, the silent mark, power scaling | C# in `PhobosRadio` | Low, under MN8's setting |
| MN3 | **Layer 0, the player's word**: a list in the mod settings of every noisy machine type found, each with noisy / quiet / guess | C#, settings | Low |
| MN4 | **Kinds of noise, and the blanker cuts clicks only**: the noise blanker cuts ignition, motor and thermostat clicks, and does nothing against steady hash or whistles | C# | Low. **Changes built behaviour**: the blanker stops helping beside a solar field |
| MN5 | **Noise by band**: each kind carries a slope, falling with frequency, so HF suffers far more than UHF. The slope's source is ITU-R P.372's man-made noise curves ([P.372-18, 09/2026](https://www.itu.int/dms_pubrec/itu-r/rec/p/R-REC-P.372-18-202609-I!!PDF-E.pdf), section 6.1); **its coefficients are not yet read** and go into `radio-reference-checks.md` before any figure is used | C# in the physics library, with its rule tests | Low |
| MN6 | **Merging nearby sources**: every source in the same block of cells (8 × 8 [A]) becomes one source at their power-weighted centre. Forty sun lamps become a few sources | C# | None: no change a player can see beyond rounding. **Comes with MN2, never after it** |
| MN7 | **Why it is noisy, shown**: the inspect pane and the link sheet say which layer decided, e.g. "Radio noise: by function (inverter), 1.2 kW → −62 dBm at 1 m" | C#, UI | None |
| MN8 | **The setting: how far the game guesses machine noise**: named only / up to function / up to group / everything, strays included | C#, settings | Low. **Default: everything, strays included** [O] |
| MN9 | **Noise along the power grid**: each power net carries the summed noise of the machines on it, at a fixed loss **[authored]**; a radio station on that net hears it wherever the machine is. A station on its own net, fed by its own battery, is quieter | C# | Low |
| MN10 | **Chokes and line filters**: a ferrite choke fitted to one machine cuts its noise; a line filter on a power conduit cuts grid noise past it. The design lists them already ("ferrite chokes and filters (research)") | XML and C#: research, a fitting, a conduit | None: only helps |
| MN11 | **Worn and broken machines arc**: below a share of its hit points **[authored]**, or while broken down (`CompBreakdownable` [C]), a machine is louder | C# | Low |
| MN12 | **The Elmer names the culprit**: radio advice ([radio advice and relays](../radio/radio-advice-and-relays.md)) can name the noisiest machine heard at a station, and where it is | C# | None |

**Later, through the noise seam EW1 planned** ([electronic warfare](../signals-and-defence/electronic-warfare.md)): vehicles' engine ignition (EW25), shield
belts and other powered apparel, other factions' buildings. Not rows here yet.

## The four questions

- **Lets the player**: see why reception is bad and fix it: site antennas away from the workshop and the solar field, give the
  station its own grid, fit chokes and filters, mend broken machines, pick a noise blanker where it helps.
- **Stops the player**: putting the radio shack anywhere at no cost; relying on the noise blanker against every kind of noise (MN4).
- **Changes how they play**: the base layout gains a "quiet corner" for the radio; repairs matter for the radio as well as for the
  machine; UHF becomes the answer beside a noisy workshop where HF fails (MN5).
- **Noticed outside the machine**: every link ending near it, the coverage picture, the waterfall, the link sheet's "why" line (MN7),
  and the Elmer's advice (MN12). **No person, faction or letter beyond that**: a choice this record states [A], for the first slices.

## Risk

**Low** [A, for the owner to confirm]. What the player can lose: weaker links, and so slower calls, a missed call or, at worst, a
remote-driven vehicle on a link that was already marginal losing touch. It comes slowly (machines are built one at a time), it is shown
on the coverage picture and the link sheet before it bites, and nothing is lost at once. So MN8's setting starts on, at the depth the
owner picks.

## What it costs, and how it is kept cheap

The radio's rule: a design states its cost before it is built, and it is measured with `scripts/perf.py` before and after, on the
owner's colony (asked first, with a save first).

| Work | When | Cost |
| --- | --- | --- |
| Profile per ThingDef (layers 1 to 4, the player's word) | Once at load, and again when the player changes a layer-0 choice | One pass over every ThingDef: a type check per comp. Kept in a dictionary; "quiet" is kept too, so it is never worked out again |
| The snapshot | As today: every 60 ticks or when the net is dirty | **Walks power nets** (`map.powerNetManager`), not every building: unpowered machines make no noise. Per machine: one dictionary lookup and one read of its power |
| Rounding | In the snapshot | Each source's level is rounded to 3 dB steps **[authored]** before it goes into the signature, so a thermostat's swing does not redraw the coverage picture every pass |
| Radius from level | In the snapshot | A source's radius is where it falls below the thermal floor, so quiet sources reach only a few cells and cost nothing beyond |
| Merging (MN6) | In the snapshot | Sources in the same 8 × 8 block become one. A colony of a few hundred machines becomes tens of sources |
| Grid noise (MN9) | In the snapshot | One sum per power net; one lookup per station |
| The sum at a cell | Each end of each link; each painted cell while the picture is shown | Unchanged in form, over the merged sources |

**If merging is not enough** [A]: the next step is a coarse noise grid worked out once per snapshot (one figure per block), read at a
cell in one lookup, with only the sources in the same block summed exactly. Built only if `perf.py` shows it is needed.

## The owner's choices

Asked in `config/decisions.json` on 30 Nov 2026, and removed from it once answered.

The owner answered all seven on D'thorga Companion's Decisions page the same day, each as the agent leaned [O]:

| Decision | The owner's answer |
| --- | --- |
| `machine-noise-fields-fall-through`: one profile from the first layer that knows the machine, or field by field? | **Field by field** (MN2) |
| `machine-noise-strays`: how strays are counted | **A low, capped figure, scaled by watts** (layer 4) |
| `machine-noise-depth-default`: MN8's default depth | **Everything, strays included** |
| `machine-noise-player-override`: a layer 0 in the settings? | **Yes, in the mod settings** (MN3) |
| `machine-noise-band-slope`: noise by band (MN5) | **A slope per kind of noise, from ITU-R P.372**, once read |
| `machine-noise-on-the-grid`: noise along the power grid (MN9) | **Yes, with the grid slice** |
| `machine-noise-worn-machines-arc`: worn and broken machines louder (MN11) | **Yes** |

## MN1 as built: the noise report

**`python scripts/machine-noise.py`** (30 Nov 2026, on the owner's go-ahead; `--top N`, `--json`). It reads every ThingDef as the
owner's game patched it (the file D'thorga Framework writes on a developer's request), resolves inheritance with phobos-modkit's
`resolve_defs`, reads each class's base from the game's and every active mod's assemblies (metadata only, nothing loaded), and says
which layer catches each powered machine. The rules are `config/machine-noise.json`: kinds of noise only, no figures. Tests:
`tests/test_machine_noise.py` (synthetic Defs and classes). About 11 s on the owner's mod list.

**What it found on the owner's game** (patched Defs of 27 Nov 2026; 11,201 ThingDefs; 484 of 484 assemblies read) [C]:

| Layer | Machines | Share |
| --- | --- | --- |
| 1. Named | 5 | 1% |
| 2. By function | 270 | 36% |
| 3. By group | 212 | 28% |
| 4. Strays | 262 | 35% |

- **The strays gather in a few mods' own Architect tabs**: Vanilla Chemfuel's pipe networks (38), The Dead Man's Switch (36), Dubs
  Rimatomics (27), VFE Factory (20), and 19 machines no player can build. One group line each in the rules moves most of them up to
  layer 3; which kind each tab's machines make is the owner's to choose.
- **The biggest strays are the loudest-looking machines in the list**: Rimatomics' Sentinel shield (15 kW), The Dead Man's Switch
  Expedition's warning radar (12 kW), phased-array radar (9 kW) and jammer station (6 kW), IRBM's Stonehenge railgun (12 kW). They
  are the first candidates for layer 1 (named, with their own figures), as RT11 already suggested for radars.
- **Three of the agent's first rules were wrong, and the report showed it** [A]: "a powered heat source is a quiet resistive heater"
  caught sun lamps and refineries (machines that give off heat while running), and, narrowed to the Temperature group, only a cooler,
  so it is gone (the game's heaters have thermostats and are caught as clicks); the lamp rule came before the class rules, so a
  glowing furnace counted as a lamp; and the lamp's properties class is in the `RimWorld` namespace, not `Verse`, which the report's
  own check of the rules' class names caught.
- **It found a fault in a shared tool first**: phobos-modkit's assembly reader returned nothing for RimWorld 1.7's own assembly (a
  field naming a type parameter inside a generic), fixed in kit 1.162.1; once it could read our Framework's fields too, the vehicle
  schema check flagged 16 valid aliased fields, so the reader learnt `LoadAlias` names in 1.163.0.
- **Limits it states**: 44 class names in Defs that no active assembly defines (some mods' Defs name classes from mods not loaded);
  inheritance resolved across all mods together; a mod's comp class set in a constructor the rules do not list is missed.

### The stray tabs: the owner's cards (30 Nov 2026)

The four Architect tabs holding the most strays, asked by card the same day; every option as offered, the owner's pick first [O]. In
`config/machine-noise.json` (`groups`, and `toName` for the machines chosen for layer 1, whose figures are written with MN2).

| Tab (strays) | The owner's pick | Other options offered |
| --- | --- | --- |
| Vanilla Chemfuel's pipe networks (38: pumpjacks, refineries, collectors, 150 to 700 W) | **Clicks**: pumps and refinery motors, cut by the noise blanker | Steady hash (harsher near a refinery yard); leave them strays |
| The Dead Man's Switch (36, very mixed) | **Steady hash for the tab, and its five biggest named**: the central command core, zero-point generator core, solar shielding device (5 kW each), integrated detection array (2.5 kW), Gatekeeper | Steady hash for the whole tab; whistles for the whole tab; leave them strays |
| Dubs Rimatomics (27) | **Steady hash for the tab, and the Sentinel and the energy weapons named**: the Sentinel shield (15 kW) and the Obelisk, Punisher, Marauder, HEL, Tesla Coil and ADS mounts | Steady hash for the whole tab; clicks for the whole tab; leave them strays |
| VFE Factory's factories (20: automated bays, forge, cannery, 450 to 800 W) | **Clicks**: motors and conveyors, as the game's own workbenches | Steady hash (harsher beside a factory floor); leave them strays |

**A correction to the Rimatomics card** [A]: it called the Liberator an energy weapon; the Liberator is Rimatomics' missile silo
(`MissileSilo`). Its energy weapons are the six mounts above, so those are the ones named; the silo stays in the tab's steady hash.

**After the cards**: 748 machines; **17 named (2%), 270 by function (36%), 320 by group (43%), 141 strays (19%)**, from 262 strays
before. The largest stray tabs left are machines no player can build (19), BfG's astro-biotech (17), Vanilla Gravship Expanded's
vacuum gear (15), The Dead Man's Switch Expedition's air-defence tab (15) and Rimefeller (13).

**What a next game would need** [A]: the four-layer walk (`classify`: named, then the first function rule, then the group, then a stray)
is game-free in shape; what is RimWorld's is reading Defs, comps, classes and the Architect group. Another game would need its own reader
of objects and their power draw, and its own rules file; the walk could then move to phobos-modkit with RimWorld as its first adapter.

## MN2, MN6, MN7 and MN8 as built (Radio 0.115.0)

On the owner's word (30 Nov 2026, "Start MN2 now"). What differs from the design above, and what was chosen in building it [A]:

- **The rules are one Def, `RadioMachineNoiseDef`** (`Common/Defs/Radio/MachineNoise.xml`): the function rules (a comp or class,
  optionally with or without another comp, or only in a group), the groups by defName (a group from a mod not loaded is no error),
  each kind's noise per watt and cap, the stray's figures, and the reach, merge and rounding figures. **The report reads the same file**,
  so the game and `scripts/machine-noise.py` cannot disagree; its JSON draft is gone.
- **A tag's fields fall through** [O]: `RadioNoiseExtension` gains `kind`, `silent` and `why`, and its level now defaults to "from its
  watts" (it was −70 dBm). The five hand-tagged machines keep their levels and reaches, and gained their kinds.
- **The figures** [authored, ballpark]: per watt, steady hash −92 dBm, clicks −90, whistles −97, set beside the hand-tagged machines (a
  1 kW chemfuel generator at −60 dBm is −90 a watt; the terminal's 150 W at −75 about −97); caps −50, −50 and −60; a stray −100 a watt,
  capped at −75. A machine with no power trader of its own (a battery) counts 5 W.
- **Reach follows loudness** [A], a change from "where it falls below the thermal floor" in the cost section: that is about 1.8 km for a
  1 kW generator, the whole map, and would make every source cost every cell. Instead 12 cells at −70 dBm, scaled by the inverse-square
  law (6 dB louder, twice as far), held to 3 to 24 cells. The old 12-cell default rule is gone.
- **The snapshot walks the map's power nets** (machines and batteries), never every building and never `GetComp`; tagged types noisy
  without power are found by Def. Every 60 ticks, as before.
- **Merging (MN6)**: sources of one kind in the same 8 by 8 block become one at their power-weighted centre, with the largest reach;
  the noise picture redraws only when a merged source moves, changes kind or its level crosses a 3 dB step.
- **The inspect line (MN7) is a postfix on `Building.GetInspectStringLowPriority`** [A], not a comp on every machine: the game asks
  only the selected building for it, so nothing runs for the rest of the map, and no other active mod patches it
  (`scripts/query-patches.py`). Plain mode: "Radio noise: a steady hiss from an inverter while it runs." Operator and Engineer add the
  level at 1 m and the layer ("judged by what it does").
- **The setting (MN8)**, *Which machines make radio noise*, in Stations and noise: four choices, every powered machine by default [O].
- **The twelve machines chosen by card** have tags of their own in `Patches/Noise.xml`, each applied only when its Def exists
  [authored levels, ballpark]: ../the Tesla coil loudest (−40 dBm, clicks: a spark gap), the Sentinel −45, the zero-point generator −50.
- **Seen in play**: `radio.machine-noise` per layer and `radio.machine-noise-merged` (row 902).
- **Cost, not yet measured**: the owner recorded a baseline with the old build on 30 Nov 2026; the recording after waits for this
  install. Expected: one pass over the power nets' machines every 60 ticks (a few hundred lookups in a large colony), and fewer
  sources for the per-cell sum than machines.

## MN4 and MN5 as built (Radio 0.117.0)

On the owner's word (1 Dec 2026, "Kinds matter: blanker + bands"), after ITU-R P.372-18 was read (`radio-reference-checks.md`, "Man-made
noise by frequency"). **The owner's cards of 1 Dec 2026**, every option as offered, the pick first [O]:

| Question | The owner's pick | Other options offered |
| --- | --- | --- |
| Each kind's slope (P.372 gives one for wideband noise only) | **Hash and clicks 27.7 dB a decade, whistles flat** (clicks and whistles authored) | 27.7 for all three; hash only, the rest flat |
| Should a world link's home end hear the colony? | **Yes, at the home end** | No, map links only |
| How hard HF is hit (about 36 dB louder on 40 m than 2 m) | **As P.372 says, gentler as a setting** | As P.372, no setting; half the slope always |
| The blanker's cut, on clicks alone | **20 dB** (authored) | 6 dB; 12 dB |

What was built, and what differs [A]:

- **Noise at a place is kept by kind** (`Physics.LocalNoise`), at the reference frequency, **146 MHz**, where the hand-tagged levels were
  set [A]; each receiver hears it on its band, each kind shifted by its slope, P.372's range held at 0.3 and 250 MHz (so 70 cm hears what
  250 MHz would, about 6.5 dB less than 2 m). 40 m hears hash and clicks about 36 dB louder than 2 m, 80 m about 44, 160 m about 52.
- **A source's reach is the same on every band; only its loudness shifts** [A, for the cost]: one sum over the merged sources per place,
  whatever the band, then three multiplications per band. Real noise ten times louder would also be heard further; here it is not.
- **The blanker (MN4)** takes 20 dB from the clicks alone, at every station that fits it; nothing from hash or whistles. **The vehicle
  HF set's blanker is unchanged**: it already removes the whole of a moving vehicle's engine noise (6 dB against 6).
- **World links (all HF, convoys, settlements, satellites)**: an end standing on a map (a station, a parked vehicle) now hears its
  colony's machine noise at its antenna, by band, through its blanker; an end off any map keeps the quiet floor. This makes the HF
  station's blanker matter on HF for the first time: before, it worked on map links only.
- **The setting "Gentler machine noise on HF"** (Stations and noise), off by default: every slope halved.
- **Seen in play**: `radio.colony-noise-world` (HF and VHF) and the blanker's `radio.noise-blanker` (rows 911 and 852).
- **Cost** [A, not yet measured]: on a map link, two sums at the reference rather than two before, the same; on a world link, one sum
  per end standing on a map, where none ran before (world links are worked out about once a second).

## The levels against real limits (checked 3 Dec 2026)

The owner, 3 Dec 2026: "colony noise is approx. -73 dBm, so VERY noisy! But in real life, a SDR and even a trained operator, would easily punch through that", and yes to checking
our levels, figures first. This section is the check as it stood before anything changed; [what was built from it](#the-noise-worked-out-afresh-as-built-radio-01580) follows.

**The answer: our machines are too loud, by about 10 to 30 dB for the loud ones.** Our steady-hash cap of -50 dBm at 1 m is about 27 dB over what a household appliance is allowed to
give off, and the whole colony is about 40 dB noisier than a city.

### How it was worked out

The owner's autosave of that day, the machines' levels as `python scripts/machine-noise.py --json` gives them, and the merging and fading copied from the C# into a script [inferred: a
copy, not the game itself]. Every machine counted as running at its full watts. 2,777 machines merge into 640 sources. The script and its data are in the ignored
`.local/noise-check-2026-12-03/`.

### Colony noise at the owner's antennas

| Antenna | 2 m / 70 cm, dBm in 12.5 kHz | Loudest nearby |
| --- | --- | --- |
| Northern masts, (178, 149) and (182, 149) | -79 / -86 and -75 / -81 | Combat Extended's reinforced autodoors, -70 each at 1 m, though a door is mostly at rest; advanced toilets |
| Western masts, (22, 178) and (22, 181) | -74 / -81 and -75 / -81 | Research reactor, nuclear bench, Rimatomics machining tables |
| Southern mast, (46, 36) | -67 / -73 | Solar arrays, a naval turret |
| Southern whip, (44, 69) | -63 / -70 | Spaceship solar hulls |

This agrees with the owner's reading of about -73 dBm.

### What real machines are allowed

| Limit, United States [47 CFR 15.109](https://www.law.cornell.edu/cfr/text/47/15.109), **read** 3 Dec 2026 | 88 to 216 MHz | 216 to 960 MHz | As our unit at 2 m [inferred] |
| --- | --- | --- | --- |
| Home equipment (Class B), at 3 m | 150 microvolts a metre | 200 | about -77 dBm at 1 m |
| Industrial equipment (Class A), at 10 m | 150 | 210 | about -67 dBm at 1 m |

The last column is our own conversion: free space back to 1 m, a 0 dBi antenna, and the limit's 120 kHz scaled to our 12.5 kHz as plain noise. These are limits, so most real equipment is
quieter, and badly made or faulty equipment is louder.

Of the owner's machines, 416 are over the industrial limit, 996 over the home limit only, and 1,365 under both. The 1 kW generator's -60 dBm is about 17 dB over the home limit.

### What a real city sounds like

| Place | Noise over a receiver's own thermal floor |
| --- | --- |
| ITU-R P.372's city median at 146 MHz, by its formula | about 16.9 dB, so about **-116 dBm** in 12.5 kHz [inferred] |
| Homes, measured at 112.5 MHz and 221.5 MHz | 17.8 dB and 8.9 dB |
| Business district, measured at the same two | 28.1 dB and 15.5 dB |

The measurements are Wepman and Sanders, [NTIA Technical Report TR-11-478](https://its.ntia.gov/publications/download/11-478.pdf) (July 2011), Tables 6 and 7, **read** 3 Dec 2026. At 401 MHz the
noise was too close to their receiver's own to state.

### What each change would do (2 m, dBm)

| Change | Northern masts | Western masts | Southern mast | Southern whip |
| --- | --- | --- | --- | --- |
| As now | -79, -75 | -74, -75 | -67 | -63 |
| Doors quiet at rest | -82, -80 | no change | no change | no change |
| Nothing above the home limit | -82, -81 | -83, -83 | -78 | -73 |
| Everything 20 dB quieter | -99, -95 | -94, -95 | -87 | -83 |
| Home limit less 10 dB, and doors quiet at rest | -93, -95 | -93, -93 | -88 | -83 |

**[A] The agent's lean is the last row**: every figure then has a source, and a colony is still far noisier than a city, as it packs thousands of machines into 250 m.

### Faults found in the model

1. **Machine noise skips the coax and the antenna's gain.** It is added at the receiver as it is, while the signal, and jamming, pass through both. So long coax is punished too hard on
   receiving: where outside noise is what limits you, real coax weakens the signal and that noise alike.
2. **A source stops counting at 24 cells at most**, so about 44% of the owner's map is perfectly quiet, and a step over the edge changes a lot.
3. **Whistles fill the whole channel.** A real one sits on one frequency, and a software radio can tune beside it.
4. **Doors and workbenches count at their draw** even when nothing is moving.
5. **There is no noise-cancelling second antenna**, the usual real answer to one loud neighbour.

### The coax grades the owner suggested

The owner, 3 Dec 2026: "We might have to also introduce heavier, thicker, grades of coax too." Loss in dB for 100 m:

| Cable | About 150 MHz | About 450 MHz |
| --- | --- | --- |
| Ours today | 8 | 13.9 |
| RG-213 | 9.2 | 14.4 to 17 |
| LMR-400 | 4.9 | 8.9 |
| LMR-600 | 3.3 | 5.6 |
| Half-inch hardline (LDF4-50A) | 2.7 | 4.9 |
| Seven-eighths-inch hardline (LDF5-50A) | 1.5 | 2.7 |

Sources: [Raveon's attenuation table](https://www.raveon.com/data_radio_info/table-coax-cable-attenuation-1036/), [SCC ARES/RACES](https://scc-ares-races.org/operations/equipment/antenna/cable) and
[repeater-builder.com](https://repeater-builder.com/antenna/wa2ise-coaxial-cable.html), **read** 3 Dec 2026, rounded.

**[A] Worth building for a distant antenna site, and little use at home**: the owner's runs are 3 to 25 cells, where a better cable saves 1 to 3 dB. At 100 m on 70 cm it saves about 11 dB.
`FeedlineService` already adds loss up by each cable's own figure, so grades are mostly Defs and art, plus the pipe net's list of cables.

**Built the same day in Radio 0.157.0** (the owner: "Make the coax grades too"): low-loss (LMR-400's 4.8 dB at 146 MHz), half-inch hardline (2.65) and heavy
hardline (1.45), laid straight over older coax. LMR-600 was left out, as it sits between two others. Agent defaults, for the owner to revise: 4, 6 and 10 steel a cell; the hardlines
behind the two linear amplifier projects instead of a project of their own; the old cable refunded in full, as the game does for its power conduits; the cables' colours, and the
icons, which are our coax icon recoloured.

## The noise worked out afresh, as built (Radio 0.158.0)

The owner, 3 Dec 2026: "You are welcome to do the noise changes as well", for what was to be their own session: "We need to enhance the already present spurious emissions, noise
interfence, etc. system that's in place whether it's by improving the core simulation code itself, adding more equipment to the schema, or something else entirely!" Every figure
and choice below is the agent's [A], for the owner to revise.

### What it does to the owner's colony

The same autosave and the same copy of the C# as the check above, with benches and turrets standing by; all of them at work adds only 1 to 2 dB [inferred, not read in the game]. In
dBm in 12.5 kHz:

| Antenna | 2 m before | 2 m now | 70 cm now |
| --- | --- | --- | --- |
| Northern masts | -79, -75 | -96, -97 | -102, -102 |
| Western masts | -74, -75 | -99, -99 | -105, -105 |
| Southern mast | -67 | -92 | -97 |
| Southern whip | -63 | -88 | -94 |

- **Still far noisier than a city** (about -116), as thousands of machines stand within 250 m. A station's own noise is about -125 to -119, so siting still matters.
- **A quiet spot exists now and is worth finding**: the middle of the map is about -102, and about 13% of it is under a station's own noise.
- **The loudest near each**: a heavy linear amplifier 2 cells from the first northern mast (46% of its noise), the research reactor by the western masts, roll-out solar arrays by the
  southern mast, and spaceship solar hulls by the southern whip.
- **Strays fell from 863 machines to 3.** 2,797 machines merge into 663 sources.

### The levels

| Kind | dBm a watt, before and now | Cap, before and now |
| --- | --- | --- |
| Steady hash | -92, now **-117** | -50, now **-87** |
| Clicks | -90, now **-115** | -50, now **-85** |
| Whistles | -97, now **-119** | -60, now **-90** |
| Strays | -100, now **-122** | -75, now **-97** |

- **Why 20 dB under the limits** rather than at them: a limit is for the worst spot of the spectrum, and a machine near it there is far quieter everywhere else. So 100 W of steady
  hash is 20 dB under the home limit, and 1 kW 20 dB under the industrial one.
- **The named machines** moved down too, by 5 to 30 dB: fuelled generators -80, the geothermal -85, batteries -110, the Tesla coil -45, railguns -68, the Sentinel -70. Two are new: sun
  lamps at -72 and the high-voltage fisher at -65.

### The model's faults, one by one

| Fault found | What was done |
| --- | --- |
| 1. Noise skipped the coax and the antenna | It now passes both: less the cable's loss, and less for an antenna weaker than 0 dBi. **A beam's gain neither adds nor takes away noise**, as machines stand all round it: what it gains one way it loses the others |
| 2. A source stopped at 24 cells at most | It is counted to where it falls to -125 dBm, about a quiet receiver's own noise, and to 60 cells at most |
| 3. Whistles filled the channel | A software radio's operator tunes beside them: 15 dB off at the radio terminal. Every other set still hears them whole |
| 4. Doors and benches counted at full draw | Doors, benches with nobody at them and turrets with no target count a twentieth of their power |
| 5. No noise-cancelling antenna | Not in this version; built in 0.164.0 |

### Also built

- **MN11, worn machines arc**: from half the hit points down, up to 12 dB louder at none. A broken-down machine is off, so it is silent.
- **MN12, the culprit named**: on a standing antenna's pane, at the cursor while placing one, in a spoilt link's reason and in the Engineer sheet. It names the loudest machine of the
  merged source that counts most there.
- **Rules by name and by size**: `things` for a machine the rest would judge wrongly, `mostWatts` so that a fridge with a light in it is not a lamp, and 19 more Architect tabs.
- **The station's own receiver figure in Net and coverage** reads its quietest antenna.

### Cost

[A, not yet measured.] The sum at one place is as before, over the merged sources, but with a multiplication where each took two logarithms. More sources are near enough to count
(60 cells, not 24). The loudest machine is looked for only for a selected antenna, one being placed, or an open link sheet. A `perf.py` recording before and after would settle it.

### Left for later

- **A noise canceller** at the station: built in Radio 0.164.0, with a notch filter and chokes that keep noise out on HF ([the radio's upgrades](radio-upgrades-review.md), RU15 to RU17).
- **MN9 and MN10**: noise along the power grid, and the chokes and filters that stop it.
- **MN3**: the player's own word on each machine.
- **Noise louder on HF is not heard further** on HF: a source has one reach for every band, for the cost.

## The assessment of 27 Dec 2026, as built (Radio 0.563.1)

The owner, 27 Dec 2026: "let's do an overall assessment", by category or by type, from their latest save and mod list; and, on its findings, "You may proceed" for the great dish, the
machines judged wrongly and a report that does this in one command. The kinds below are the agent's [A], for the owner to revise.

### What the colony sounds like now

`python scripts/machine-noise.py colony`, on the save of 27 Dec 2026 with the rules of 0.563.1 [inferred: the game's own sums over a save, not read in the game].

- **3,294 machines make noise, as 809 sources** (2,797 and 663 on 3 Dec 2026).
- **Sun lamps are half of all noise made, and no antenna hears them**: all 17 stand too far off. Where a machine stands matters more than how loud it is.
- **What the antennas do hear**: power plants and solar panels 28%, our own radio, radar and missile gear 24%, oil and chemistry 12%, heating and fridges 11%, workbenches and farms 9%,
  pumps 8%.
- **On 2 m**: the northern masts hear -95 dBm, the western -98, the southern -90 and the whip -87, about as on 3 Dec 2026. 8% of the map is under a usual station's own noise.
- **2 of the 13 stations have a cure fitted**, a noise canceller each.

### Faults found, and what was done

| Fault | What was done |
| --- | --- |
| **A great dish heard its own power supply.** Its machine noise is counted from the very cell it listens from, so its 600 W (1,800 W with its radar on) were at one metre and at the cap. The save's own tape held -86.98 dBm, the cap being -87: about 21,000 K, where its place alone gives about 180 K at noon | **What listens is quiet**: telescopes and every antenna, by their comps, with the kind Quiet. Observatories shield the gear at the dish for this very reason. Radars come before that rule, as their pulses leave by the antenna |
| **So did every antenna that draws power**: the tracking beams, the satellite dish and the bounce array, by 4 to 8 dB | The same rule |
| **Fuel was taken for ignition**: a cold fusion cabin, reactors and steam plants made an engine's clicks | Nine plants by name, a steady hash |
| **Our own machines were strays**: D'thorga Chemistry's plants, the line pumps and the line transformer | Their two Architect tabs and four names |
| **Missile-defence guns and lasers never rested.** `NoTarget` asks whether a building is the game's `Building_Turret`, and IRBM's are not, so it never held | `Mostly`: they wait nearly all their lives |

**Looked at and right as it is**: microwave dishes count no machine noise at all, as recorded, since a link's end there is the radio unit in the dish and not a thing on the map.

### The report

`scripts/machine-noise.py` gained `colony`, and its first report was put right: it had said that no figures were written yet, gave named machines no kind, counted silent radioisotopes as noisy, and could
not see a comp set in a properties class's constructor, so our own radars and 11 powered types were missing or misjudged. It now tells such a comp by its name, as the game names its own. **The sums are the
game's**: `tools/NoiseReport` compiles `src/PhobosRadio/Physics`, and a machine's level moved there (`MachineNoise.LevelNow`) so that both run one formula. It warns when an antenna hears itself.

**Its limits**: a save holds no live watts, so solar panels count at noon and our plants at what their Defs say.

**What a next game would need** [A]: its own reader of machines, their power and where they stand. The program takes those as plain figures and knows nothing of RimWorld.

### What it left open

Three things, designed and built the same day: [ignition, storms and the dish](#ignition-storms-and-the-dish-27-dec-2026-as-built-radio-05640).

## Ignition, storms and the dish (27 Dec 2026), as built (Radio 0.564.0)

**The owner asked for all three to be designed and put as cards before building**, "checked against the other radio, vehicle and weather designs in the
FIRST plan". The slices are in [`config/designs/mn.json`](../../../config/designs/mn.json).

### The owner's answers, by card [O]

| The question | Chosen | Also offered |
| --- | --- | --- |
| Running petrol vehicles | "Yes, everyone's petrol engines" | Only our own; with a suppression kit to fit; leave vehicles silent |
| When a storm is heard on HF | "Also before, with a weather station" | During, and as it moves off (the agent's lean); only while it storms; no storm static |
| Turning storms off | "A setting, on by default" | A setting, off; no setting |
| The large microwave dish | "Shielded, but its amplifier isn't" | Fully shielded; stays a noisy neighbour |

### The rows

| Row | What | Slice |
| --- | --- | --- |
| MN13 | **A microwave dish's own gear is shielded; power on top of it is heard**: a troposcatter set's 1,000 W amplifier while its link is on that band, or a laser. A function rule in XML may say `ownPowerShielded` of any machine | mn-s1, built |
| EW25 | **A running petrol engine in a vehicle clicks**, whoever's it is ([electronic warfare](../signals-and-defence/electronic-warfare.md#part-7-ordinary-noise-from-vehicles)) | mn-s2, built |
| MN14 | **A thunderstorm's static on HF and MF**, during it and as it moves off, at home and at places within about 290 km | mn-s3, built |
| MN15 | **The same before it arrives**, where a weather station already holds the real weather to come | mn-s4, built |
| MN16 | A suppression kit for a petrol engine (resistor plugs, bonding straps): about 20 dB off [A]. Three of the owner's vehicles are petrol, so little to gain | mn-s5, a sketch: not chosen |
| MN17 | Storms seen and heard: streaks across the waterfall, crashes in the receiver's sound | mn-s6, a sketch |

### Ignition

- **Which vehicles**: those whose drivetrain says petrol. Only `PhobosDrivetrain_LightPetrol` does, for vehicles of a mass under 120: the Dirtbike, the
  Prowler and the Charley in the owner's game. None stands on PG10's map, so the colony sounds the same there. (EW25's "seven petrol Defs" was a count
  of 28 Nov 2026; one Def says it today [C].)
- **How loud**: −80 dBm at one metre at 146 MHz, our petrol generator's level [A]. The old EU limit for vehicles
  ([Directive 72/245/EEC, Annex I](https://www.legislation.gov.uk/eudr/1972/245/annex/I/2004-12-03), 6.2.2.1) comes to about −74 dBm by this record's
  conversion [I]; the bandwidth it is measured in was not found, so that is **unverified**.
- **Real practice**: Green Bank Observatory lets only approved diesels near its telescopes, as a spark plug is a broadband transmitter
  ([its policy](https://greenbankobservatory.org/spectrum/on-site-policy/)) [S, as a search summary gave it].
- **Its own radios do not hear it this way.** They stand on its own cell, where it would drown everything, as the great dish drowned itself; and an HF
  set on the move already pays 6 dB for its engine (`VehicleHf.EngineNoiseDb`).
- **On the move it counts at every antenna, radio and telescope, and not in the coverage picture**, which would otherwise be painted again all the way
  it drives. One in the fog is heard and not named.

### Thunderstorms on HF

**Only storms the game has** ("honest data, not dice"): each map's own weather now or last, a flashstorm, and the weather a station already holds. A tile with no
map has VOACAP's usual sky, which has the world's storms in it on average already. **The static comes from the game's real coming weather, not from what
the station makes of it**, so an HF set can hear a storm that the forecast missed.

| Storm | 160 m | 80 m | 40 m | 20 m | 10 m |
| --- | --- | --- | --- | --- | --- |
| Overhead | −25 | −35 | −46 | −57 | −69 |
| 50 km (about 1 hour off) | −39 | −49 | −60 | −71 | −83 |
| 200 km (5 hours off) | −55 | −66 | −77 | −88 | −99 |
| The usual sky, median | −82 | −87 | −92 | −101 | −115 |
| The usual sky at its worst | −60 | −69 | −80 | −93 | −113 |

In dBm in 12.5 kHz at an antenna of no gain. The sky's rows are read from our shipped VOACAP table, over latitudes to 60 degrees and every season and hour.

- **The source**: D. M. Le Vine, [NASA TM-87788](https://ntrs.nasa.gov/citations/19870001225) (1986), Fig. 5: the received spectrum of a flash after Horner and Bradley
  (1964), set for 50 km and falling as one over the distance. Read off the graph: −113 dB at 1 MHz, −129.5 at 10 MHz, −147 at 100 MHz, about 17 dB a decade in field, so about
  37 a decade in received power. It says itself that measurements spread widely.
- **Ours [A]**: half a full-size impulse a second; its average power, as VOACAP counts its own noise; overhead counted as 10 km; 40 km an hour; up to 30 dB lost to the
  curve of the ground by 290 km, the horizon of a charge 5 km up. **The check**: a storm at 200 km comes within 6 dB of the table's worst sky on every band from
  160 m to 20 m.
- **A noise blanker does not help**, and VHF, UHF, microwave and VLF hear nothing new: whistlers stay VL12's.
- **Shown**: a line on an HF antenna, the link sheet, the plain reason of a weak link, the HF bands tab's noise, and one line in the radio log as a storm comes and one when it is here.
- **Kept apart**: the storm drill and lightning finding masts (RN21, [life on the air](radio-life-on-the-air.md)) are a danger to gear, not noise. A launch
  is held for a flashstorm too since Framework 0.914.3 ([launch weather](launch-kit.md#launch-weather-13-dec-2026)).

### The four questions, risk and cost

- **Lets**: read a coming storm from the crackle, run a quiet diesel fleet, stand a microwave dish beside a listening array. **Stops**: a low-band HF call under a storm;
  a petrol runabout idling by the mast. **Changes**: go up in frequency or wait; a barometer is worth more to an operator. **Noticed by**: every HF link end, mail, voice and
  far places near a storm, telescopes, and raiders' vehicles give themselves away.
- **Risk: low.** Links come back by themselves, and nothing is lost. Storms have the setting **Thunderstorms crackle on HF**, on; ignition is under **Which machines make radio
  noise**.
- **Cost**: ignition, one walk over the map's pawns a noise snapshot (once a second at most) and one source for each running petrol engine. Storms, four looks a game hour at
  each map's weather and one comparison each time a band's noise is asked. The dish, one source fewer. Nothing a tick, and nothing saved.

### Before and after, PG10

`python scripts/machine-noise.py colony --save PG10`, in dBm in 12.5 kHz:

| Listener | Before | After |
| --- | --- | --- |
| Bounce array | −108 | **−112** |
| Heavy tracking beam | −110 | **−112** |
| Great dish telescope | −108 (176 K) | **−109** (153 K) |
| Machines making noise; merged sources | 3,314; 814 | 3,311; 812 |

The other fourteen antennas did not change.

**What a next game would need** [A]: its own reader of weather and of running engines. The storm's sum (`StormStaticRule`) and the noise sums know nothing of RimWorld.

## Slices the agent proposes [A]

1. **MN1**, the report. No game code; shows how many machines each layer catches and lists the strays, before any figure is written.
2. **MN2, MN6, MN7, MN8** together: the cascade, merged sources, the "why" line and the setting. Measured with `perf.py` before and
   after.
3. **MN4, MN5**: kinds of noise and bands (after P.372 is read into `radio-reference-checks.md`).
4. **MN9, MN10**: the grid and its filters.
5. **MN3, MN11, MN12**: the player's word, arcing, the Elmer.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X29: desktops, switches and racks as noise sources; moving desks out of the radio room quietens its floor.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV10: the other mod's matrix, gestators and relays as noise sources.

**Linked from [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md#checked-against-the-other-designs)** (30 Dec 2026, design only): HM61, HM62: a cell hall's rectifier and an arc furnace as machines to judge by the four layers; nothing is claimed for them yet.

# World lines: one kit for everything laid across the world map (22 Dec 2026)

**Status:** slice 1 is built (Framework 0.849.0): the crews' half of the kit, and a caravan's machines helping. Slices 2 to 5 are designs and wait for a go.

**Where it came from:** the owner, 22 Dec 2026, after an Osprey caravan laid a power line across the map by itself ("very surprised and happy"), asked for three things:

1. "Should we perhaps make the functions, classes, etc. behind this a first-class, unified, kit sort-of-thing like we have already done with the UI Kit, radio map kit, etc.? I can see it being VERY useful with quite a few other things not only for ourselves but for other modders."
2. "It really needs to make use of the vehicles, aircraft, boats, submersibles, etc. that are already part of the caravan which it does not currently."
3. "I see potential use in the future for being able to lay other world buildables I have planned like fuel lines, maybe undersea cables, etc."

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's choice or figure, for the owner to revise; **[C]** read in code or in a save; **[unverified]** from memory, with no source read.

## The four questions

| | |
| --- | --- |
| **What it lets you do** | Send a truck, a drill rig or a helicopter with the builders, and have the line go up sooner. Later: pipes and undersea cables, by the same buttons |
| **What stops it** | Material, somebody who can build, a vehicle's crew, and fuel: a quarter of each tank is kept to travel on |
| **What it changes** | Which caravan you send. Steel was the only thing that mattered; now a helicopter is worth its fuel along a line, and an excavator digs for it |
| **Who notices** | As with any line: the towns it passes, and enemies who cut it. Machines at work draw no new notice |

## What was there before [C]

- The crew's work, the jobs and their texts were written for power lines alone, in one class.
- **No vehicle counted.** The work's pace was the people's Construction and nothing else. A vehicle was only a way to get there.
- **An aircraft in a caravan taxis to the next tile.** The save of 22 Dec 2026 has the Osprey going by road at 2,040 ticks for the tile. Vehicle Framework moves a caravan on the ground; its flights are a thing apart.
- **A caravan that could not move said nothing.** The line job waited for as long as it was "on its way", even with an empty tank. The screenshot shows "0 tiles/day", which Vehicle Framework shows when a vehicle cannot move. What held that caravan is not known.

## Slice 1 as built (Framework 0.849.0)

Every figure is in one Def, `PhobosWorldLineRulesDef` in `PowerLines.xml`.

| Row | What |
| --- | --- |
| **WL1** | **One engine for the crews**, `WorldLineWorks<TStretch>` in `Phobos.Framework.WorldLines`. It finds the next stretch, sends the caravan, works, says what holds it up, and goes on. A kind of line says what a stretch wants, costs and becomes |
| **WL2** | **A stretch is anything with two tiles** (`IWorldStretch`). Whoever keeps the line keeps and saves its own stretches and jobs, so nothing about saving is forced on another mod |
| **WL3** | **Power lines are its first user** (`PowerLineWorks`), and Signals and Society's aerial wire with them. Saves load as they were: the saved names did not change |
| **WL4** | **The buttons come with it** (`WorldLineButtons`): the four kinds of work, stop, and the switch for the machines. A kind of line brings its pictures and its texts |
| **WL5** | **Machines are asked for by a hook** (`CaravanMachines.Register`). The vehicles part answers for vehicles, another author's too; another mod can answer for its own machines. The Framework's core knows nothing of Vehicle Framework |
| **WL6** | **The work has three steps: carry, dig, raise** [A]. A machine speeds up its own steps and leaves the rest. Of several at one step the best counts in full and each other half as much, up to 8 times |
| **WL7** | **Fuel is burned for the part of the time a machine really works**: an aircraft at its flight rate, any other at its road rate. At a quarter of the tank it stops helping, and says so [A] |
| **WL8** | **A caravan stuck on its way says why** after 1,000 ticks: too much weight, an empty tank, too few crew, or a fault of the vehicle's. It goes on by itself once that is put right |
| **WL9** | **A switch, "Machines help"**, on each job, on by default [A]. Off, all is done by hand and no fuel goes into the work. Progress and the machines' part stand in the Stop button's text too, as some interface mods hide the caravan's own lines |

### The figures [A]

| How the work divides by hand | Carry | Dig | Raise |
| --- | --- | --- | --- |
| **Lay** | 40% | 30% | 30% |
| **Mend** | 50% | 10% | 40% |
| **Go over** | 90% | none | 10% |
| **Take down** | 50% | none | 50% |

| Machine | Step | How many times as fast |
| --- | --- | --- |
| A vehicle that drives and carries at least 100 kg | Carry | As much faster as it is than somebody on foot, up to 4 |
| A drill rig with a sound bit | Dig | 4 |
| A digging tool on an arm (the Fossor) | Dig | 5, less as the tool wears |
| An aircraft that can hover now | Carry, raise | 4 and 3 |
| An aeroplane | Carry | By its speed on the ground, so usually nothing |

**Worked out:** an Osprey alone lays twice as fast as its crew by hand, and hovers or flies for two fifths of that time. With a drill rig beside it the work goes three and a half times as fast or better.

**Boats and submersibles** count on a line at sea only, and there is none yet. That is ready in the code and has nothing to work on until slice 4.

**Cost in play:** nothing while nobody works on a line. Otherwise a look at each such caravan's vehicles every 250 ticks.

## The next slices

### Slice 2: the other half of the kit, for modders

| Row | What |
| --- | --- |
| **WL10** | **The store, the plan and the picture** as pieces of the kit: planning a route with its cost, drawing it, wear, and being cut. They are the power lines' own today |
| **WL11** | **A kind of line in XML**: what it costs, its hours, its shares, where it may go, its texts and its pictures. Code only for what it does |
| **WL12** | **A guide in `docs/modding`, an example mod, and the names promised** in the stability page. Until then the names may change |

### Slice 3: fuel lines

| Row | What |
| --- | --- |
| **WL13** | A pipe between two homes, or from a far well to one, with a pump at the sending end that wants power. What arrives falls with length unless there are pumps on the way |
| **WL14** | Digging matters more: the pipe is buried, so a Fossor or a drill rig is worth more than a helicopter |
| **WL15** | A cut pipe leaks and can burn. In RimWorld that is part of the game and needs no setting (the owner's rule of 16 Dec 2026) |

### Slice 4: undersea cables

| Row | What |
| --- | --- |
| **WL16** | Routes over water, laid by boats and submersibles, from a shore end on each side |
| **WL17** | A boat carries and lays; a submersible digs the cable in and mends it, as real cables are buried by a plough or a remote vehicle near the shore [unverified]. The strategic submarine and the Seabed Crawler would have a use here |
| **WL18** | Power by sea, and Signals and Society's calls by cable, which nobody can jam or listen to without going down to it |

### Slice 5: aircraft that fly the line, and crews that fetch

| Row | What |
| --- | --- |
| **WL19** | A hovering aircraft goes to the next tile by air, for its flight fuel, where the whole caravan fits aboard aircraft |
| **WL20** | A crew that runs short sends one vehicle home for more by itself, by the crewless supply runs that exist |
| **WL21** | The same machines help build places on the world map in stages: radar sites and power places (`SiteBuild`) |

## Open choices

The cards are in `config/decisions.json`, and each says what the agent leans to: what a fuel line carries, what an undersea cable carries first, whether aircraft fly between tiles, and whether the machines' figures suit.

## What a next game would need

The sum of who helps how much (`LineCrewRule`) knows no game. The engine is RimWorld's: caravans, tiles and saving are its own. A game with a world map and travelling crews would write its own engine and keep the rule.

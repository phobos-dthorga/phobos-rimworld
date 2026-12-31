# World lines: one kit for everything laid across the world map (22 Dec 2026)

**Status (30 Dec 2026):** all six firm slices are built. **Built:** crews that lay and mend, the kit for modders, power, fuel and
water lines, undersea cables, aircraft along a line, and the cable hut (wl-s1 to wl-s5, wl-s8). **Not built:** far wells (wl-s6)
and oil rigs (wl-s7), both sketches. **Waits on:** a design and the owner's go.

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

Every figure of the machines is in one Def, `PhobosWorldLineRulesDef` in `PowerLines.xml`.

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

### The figures [A], kept by the owner [O]

The owner, 22 Dec 2026, by card: "Keep it as built".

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

## Slice 2 as built (Framework 0.853.0)

The owner's go is of 22 Dec 2026: "build slice wl-s2 of world lines: the second half of the kit, for our own mods and other modders". How it is cut into pieces is the agent's.

| Row | What |
| --- | --- |
| **WL10** | **The store, the plan and the picture are pieces of the kit.** `WorldLineNet<TStretch>` keeps the stretches and the jobs, plans, wears, brings down and saves. `WorldLineRoutes` and `WorldLinePlanner` choose a way, `WorldLineEnemies` says who cuts it, and `WorldDrawLayer_PhobosWorldLines` draws every line there is. Power lines are the first user (`PowerLineWorks`), and Signals and Society's aerial wire with them, with no change to its Def |
| **WL11** | **A kind of line is a Def**, `PhobosWorldLineDef`: hours, shares, what mending takes, wear, who cuts it, where it may go, texts, pictures and colours. What it is laid with is another, `PhobosWorldLineMaterialDef`, so a mod can add one to somebody else's line. Code is a `WorldLineWorker`, only for what the line does |
| **WL12** | **[The guide](../../modding/world-lines.md)**, an example mod (`examples/DthorgaLineExample`, a bell wire between homes), and the names promised in [the stability page](../../modding/stability.md) |

### What was chosen on the way [A]

- **A line in XML has everything a power line has without a line of code**: the plan button, the crews and their machines, a window, an alert, wear, cutting and two dev actions. The world component `WorldComponent_PhobosWorldLines` keeps them all, and one tick a while serves every kind.
- **Power lines keep their own component** (`keptElsewhere`), as who gets which power is theirs alone. Their window, their alert and all their words are as they were.
- **Saved names did not change.** A test holds them (`tests/test_line_example.py`), and holds that power lines have a text of their own for all they show.
- **Ten figures moved** from the power lines' rules Def to the line's own Def, `PhobosFramework_PowerLine`: the four hours, `mendCost`, `takeDownReturns`, `tendAfterDays`, `fallChancePerDay`, `cutEveryDays` and `enemyTiles`. None changed. A patch of another mod's on them must point at the new Def.
- **The settings for wear and for cutting cover every line.** Their labels and defaults stay; their descriptions say so.
- **Never falls and never cut unless its Def says so.** A modder who writes only a name and a cost gets a line that lasts.
- **A text of the line's own wins over the kit's**, by one short name each, so that a line speaks for itself where it matters and nowhere else.
- **Land only, and no leave asked of towns.** Routes over water come with slice 4. Asking a town for leave stays the power lines' own until another line wants it.

## Slice 3 as built: fuel lines and water lines (Framework 0.894.0)

The owner's go is of 24 Dec 2026, for slices 3 to 5: "I want you to go through, `wl-s3`, towards, `wl-s5`, sequentially, if need be."

| Row | What |
| --- | --- |
| **WL13** | **It carries chemfuel and water** [O], card of 22 Dec 2026: "The rest can come later ^ ^". A pipe between two homes, or from a far well to one, with a pump at the sending end that wants power. What arrives falls with length unless there are pumps on the way |
| **WL14** | Digging matters more: the pipe is buried, so a Fossor or a drill rig is worth more than a helicopter |
| **WL15** | A cut pipe leaks and can burn. In RimWorld that is part of the game and needs no setting (the owner's rule of 16 Dec 2026) |

### What was chosen on the way [A]

- **Two lines, a pipe for each.** The fuel line is in the Framework, the water line only with Dubs Bad Hygiene, whose litres it carries. One worker, `WorldPipeWorker`, serves both and any pipe a modder writes.
- **How far, how much.** By the Hazen-Williams formula the flow goes with length to the power of -0.54. One tile carries 1,500 chemfuel or 6,000 L a day (authored). Hills are left out.
- **Pumps on the way** are a second kind of pipe, one at every fifth tile. The pump that sends powers them: no wire is laid beside the pipe (a simplification).
- **A pipe is filled first**: 8 chemfuel or 40 L a tile. Nothing is lost on the way, and a note in play checks that each hour.
- **What feeds a pump**: haulers and the game's own fuel tank; Rimefeller's pipeline; D'thorga Chemistry's chemfuel pipes; Dubs' plumbing. Vanilla Chemfuel Expanded's pipes can fill a pump and cannot take from one [C]. With no pipes at the far end, chemfuel is set out round the pump and nowhere farther.
- **Contaminated water is never sent.**
- **A broken stretch loses what it holds and half of what stands in its neighbours.** Fuel leaves puddles at the edge of a home where the pipe ends, costs 10 goodwill with a town within 3 tiles, and may burn: 15 in 100 broken by itself, 50 in 100 when cut. **That is a die** because the game holds nothing that says whether a leak meets a spark.
- **Its button waits for the first pump**, so a player who never builds one sees nothing new on the world map.
- **A far well** is, for now, any home of the colony's with a pump and a water tower. Wells that are places of their own are slices 6 and 7, below.

**The four questions.** *Rare things:* an older or longer line breaks sooner, and an enemy's cut near a home is the one that brings fire. *Side by side:* the plan window shows both kinds of pipe with what each brings in a day. *Lasting traces:* puddles, burnt ground and lost goodwill. *Tie-ins:* Rimefeller, D'thorga Chemistry and Dubs Bad Hygiene, all optional.

**Cost in play:** nothing without a pipe. With one, a search from each pump that takes, once a game hour.

## Slice 4 as built: cables under the sea (Framework 0.895.0, Signals and Society 0.555.0)

| Row | What |
| --- | --- |
| **WL16** | **Both power and calls from the start, one cable each** [O], card of 22 Dec 2026. Routes over water, laid by boats and submersibles, from a shore end on each side |
| **WL17** | A boat carries and lays; a submersible digs the cable in and mends it, as real cables are buried by a plough or a remote vehicle near the shore [unverified]. The strategic submarine and the Seabed Crawler would have a use here |
| **WL18** | Power by sea, and Signals and Society's calls by cable, which nobody can jam or listen to without going down to it |

### What was chosen on the way [A]

- **The kit learnt about water.** A line's `ground` says whether it goes into water: `Never`, `Also`, or `Only` with its ends on the beach. The rule is `LineWaterRule`, which knows no game.
- **Each stretch is worked at from land or from the water.** One with water at either end wants a boat. A crew takes only what it can reach, so a truck convoy and a boat can lay the two halves of one cable at once.
- **The power cable lies only in the sea.** It ends on a tile beside it, where a power line ends too, and what flows knows no difference. It is a second net beside the lines, saved apart, so an old save loads as it was.
- **The telephone cable goes over land and sea alike.** A home or a town inland can have one with no second kind of line. It also works with no boats at all, over land.
- **No storm wears either of them.** Only an enemy within 3 tiles brings one down, with the setting "Enemies cut your lines and cables" on. There is no going over them.
- **A home needs no building for a telephone cable**: its radio station is the end of it. **Slice 8 changed that**: a new cable ends at a hut [O, card `wl-cable-hut`, 27 Dec 2026].
- **A call by cable is always the clearest**, costs the least goodwill, is never overheard and goes before every radio way. A hand-held talks to the station by radio first, so that call can still be overheard. No QSL card is earned: nobody was on the air.
- **Data by cable goes at 64,000 bits a second**, one digital telephone channel. Mail, radar pictures and own post take it as they take wire.
- **Nobody taps the power cable, and towns do not mind it.** It lies on the bed of the sea.
- **Not in a lake or under sea ice**: Vehicle Framework's boats reach neither [C].
- **A boat stands at the water's end of a landing**, and lays from the shore only where it lies there already.

**The four questions.** *Rare things:* an enemy town by the shore. *Side by side:* the plan window has what arrives for 1,000, 5,000 and 20,000 W, and a call menu names the cable. *Lasting traces:* the cable on the map. *Tie-ins:* boats of any mod that Vehicle Framework runs; Submarines' boat digs.

**Cost in play:** nothing without a cable. With one, which stretch touches which is kept until a stretch changes.

## Slice 5 as built: crews that fly, and crews that fetch (Framework 0.896.0)

| Row | What |
| --- | --- |
| **WL19** | **It flies when the whole caravan is in aircraft** [O], card of 22 Dec 2026: a hovering aircraft goes to the next tile by air, for its flight fuel. With a truck or people on foot along, the caravan goes by ground as now. **Ask how it flies, not how it takes off** (found 22 Dec 2026) [C]: `LineMachines.Hovers` knows our own flight, a cargo hook, or Vehicle Framework's `VTOLTakeoff`. The Apache and the Alligator have none of the three, so they count as aeroplanes. That suits carrying and raising, as they have no hook. For flying to the next tile, this slice asks the loadout's `cruise` lift (`Rotor`) as well [A] |
| **WL20** | A crew that runs short sends one vehicle home for more by itself, by the crewless supply runs that exist |
| **WL21** | The same machines help build places on the world map in stages: radar sites and power places (`SiteBuild`) |

### What was chosen on the way [A]

- **Vehicle Framework moves a caravan over the ground only**, and flies one aircraft at a time from place to place [C]. So the Framework keeps the way itself (`LineFlight`): tile by tile, straight over whatever lies between, at the slowest aircraft's own speed and for the fuel each burns in flight.
- **All in aircraft that can come down anywhere**: ours that hover, any with a hook, one that lifts off straight up, or one whose own figures say rotors hold it up. So the Apache and the Alligator fly along, though they raise nothing.
- **Over land it stops where it is** when a tank is down to the quarter that is kept, and says which. Over the sea it does not stop, so it sets out over water only with fuel for the whole way.
- **They work on land only.** A stretch under water still wants a boat: nobody lays cable for hours from a hover.
- **Who goes for more**: a vehicle that has a supply run to use, with nobody aboard and a working route kit, or with its own driver. First the empty ones, then those that only carry, then the roomiest. Never the only vehicle, one on a hitch, one with a run of its own planned, or the last builder's.
- **What it carries stays with the crew**, and it goes only where the others have room for it.
- **It brings the same share of every material**, and at least what the next tile takes (`FetchRule`). It waits a day at home to be loaded, then comes back to wherever the crew is by then, and joins it.
- **It is on from the start**, with a button on the caravan to turn it off. The owner keeps it so [O, card `wl-fetch-first`, 27 Dec 2026].
- **At a place being built** a caravan's machines help its own people, who divide the work into 0.2 carrying, 0.3 digging and 0.5 raising. The materials are handed over there, so there is less to carry than along a line.

**The four questions.** *Rare things:* a crew that flies to an island. *Side by side:* the caravan's text says who helps, and who is away. *Lasting traces:* none new. *Tie-ins:* the supply runs, the radio's reach for a truck with nobody aboard, and Signals and Society's radar sites.

**Cost in play:** nothing while nobody flies or runs short. A crew that is short asks once a game hour whether something can go.

## Slices 6 and 7, not built: far wells and oil rigs

The owner's answer of 24 Dec 2026 to the card `wl-far-well`: "Yes, for water and for oil", and "I was already thinking of oil rigs, even ones for deep water later on ^ ^" [O]. The rows below are a sketch [A] for the session that plans them.

| Row | What |
| --- | --- |
| **WL22** | **A far well is a place on the world map with a pump and no home** [O], founded and built in stages as a power place is (`SiteBuild`). Caravans bring the materials, and their machines help |
| **WL23** | **A water well** stands beside a river or a lake, and sends litres along a water line. It comes with Dubs Bad Hygiene, as the line does |
| **WL24** | **An oil well stands only where there is oil** [O], as told by a mod that has oil. What comes up is crude, so it wants a crude line, a third kind of pipe: written in XML like the other two, and joined to Rimefeller's pipeline and D'thorga Chemistry's crude column. With no such mod there is no oil well |
| **WL25** | **It wants power**: a power line that ends there, or an engine of its own that burns what it is brought |
| **WL26** | **It wears, and can be raided.** An oil well broken by an enemy spills and may burn, as a cut fuel line does (WL15) |
| **WL27** | **An oil rig stands in the sea** [O], in shallow water first. Boats bring it and what it is built of, aircraft and boats serve it, and its pipe lies on the bed as a cable does (slice 4) |
| **WL28** | **Deep water comes last** [O]: a rig that floats, dearer to build and to keep, whose pipe only a submersible can lay |

**To read before planning them** [C, these records exist]: the oil under sandstone in [the world's industry](world-industry.md), so the well and the industry's own ground agree; crude's five cuts in [fractional distillation](../machines-and-chemistry/chemistry.md#fractional-distillation-crude-oil-split-into-its-cuts-in-dthorga-chemistry-13-dec-2026); [places that sleep](places-that-sleep.md), for a rig somebody lives on; and [the strategic submarine](../boats-and-submarines/strategic-submarine.md), for what works on the sea bed.

**To find out**: how the oil mods say which tile has oil, without opening a map there.

## Slice 8 as built: a cable hut (Signals and Society 0.558.0; its picture 0.559.2)

The owner's answer of 27 Dec 2026 to the card `wl-cable-hut` [O], against the agent's lean of leaving it at the station.

| Row | What |
| --- | --- |
| **WL29** | **A telephone cable ends at a cable hut** [O]: a small building with power, which a raid can wreck and a crew can mend. It needs a picture of its own, made paid like any building. With the hut wrecked or dark, calls and data by that cable stop and go another way, and the station says why [A] |

### What was chosen on the way [A]

- **A cable laid before there was a hut goes on working without one**, so no save loses a line it paid for. **How it is known**: a stretch planned since is of a class of its own, `CableStretch`; one from an older save loads as the plain `WorldStretch` it was saved as. Nothing is converted, and a planned one counts as old too.
- **It goes by home, not by cable**: while an old one that is whole comes in, a new one there shares its way in. Telling them apart would take a search through the net for a case almost nobody will have.
- **One hut that works is enough**, for every cable at that home. So a second is a spare worth building.
- **Wrecked is below half its hit points** (`worksFrom` in the Def), as well as gone. So a raid stops the cable without having to raze the hut, and an ordinary repair brings it back.
- **It takes power as a station does** (`RadioFlare.Works`): a solar flare leaves it on, a nuclear pulse may trip it, and it can break down.
- **No wire to the station**: the two are joined by one nobody lays. A simplification.
- **A town and a far site need none.** The town's exchange is not on a map, and a far site has its own gear.
- **Who says why**: the station's text, the hut's own, the call menu where a cable would reach them, the Telephone cables window, the route before it is planned, and one message as the hut is wrecked. When its power goes there is no message: the station says it, and lights that flicker would send many.
- **The mail window stays open** while the hut is dark, so that a way in does not go away with the lights.
- **100 steel, 3 components, 60 W, 300 hit points**, all authored. It does not pack up, so no trader has it.
- **The picture** is a small brick hut in the style of our VLF station's hall. The owner picked it on 27 Dec 2026 (`assets/phobos-radio/requests/cable-hut-paid.json`, one try). **It turns** since 0.559.3: its back and its side were picked the same day (`cable-hut-sides-paid.json`). The owner saw that the vent and the hatch had moved with the roof and not turned, so `assets/phobos-radio/turn_cable_hut_roof.py` turned them in the same pictures. It also makes the fourth side, as the east picture mirrored would change the two over.

**The four questions.** *What it lets you do:* have a cable whose weak spot you can guard, power and double. *What it stops:* calling by cable from a home whose hut is dark or wrecked. *What it changes:* where the hut stands and what feeds it matter in a raid. *Who notices:* raiders, who can wreck it, and builders, who mend it; with the cable out, an enemy can overhear a call that must go by radio.

**Risk** [A]: low. A new cable waits for a hut, which the route says before it is planned; nothing already built stops. So it has no setting.

**Cost in play:** nothing without a cable. With one, a look at the home's huts when a call, the mail or a menu asks. The hut itself does nothing on its own.

## Choices made

The owner answered all four cards on 22 Dec 2026: the machines' figures stay (WL6, WL7), aircraft fly when the whole caravan is aboard them (WL19), a fuel line carries chemfuel and water (WL13), and there is an undersea cable for power and one for calls (WL16). On 24 Dec 2026 they chose far wells for water and for oil (WL22 to WL28).

On 27 Dec 2026 they answered two more. Every option offered is listed, the chosen one first:

| Card | Chosen [O] | Not chosen |
| --- | --- | --- |
| `wl-cable-hut`: should a telephone cable end at a building of its own at home? | **Yes, a cable hut**: with power, wrecked by a raid, mended by a crew, a picture of its own | No, the station is enough (the lean) |
| `wl-fetch-first`: should a crew that runs short send for more from the start? | **Yes, on from the start** (the lean), with **Send for more** to turn it off for a caravan | No, only when turned on |

## What a next game would need

The sums know no game: who helps how much (`LineCrewRule`), how often a line falls, how hard the country is and which places are joined (`WorldLineRule`), and the way itself (`TileRouteRule`). The engine is RimWorld's: caravans, tiles and saving are its own. A game with a world map and travelling crews would write its own engine and keep the rule.

**Linked from [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md#checked-against-the-other-designs)** (30 Dec 2026): HM43, an overland conveyor, a line that carries solids. **Built 31 Dec 2026** in D'thorga Industry 0.17.0, with a gas line in D'thorga Chemistry 0.41.0: [the open cut](open-cut.md). The kit gained `RouteRefusal` and `IPhobosPipeEnd` (Framework 0.1044.0).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status:** slices 1 to 5 and slice 8 are built. Slice 1 (Framework 0.849.0) is the crews' half of the kit, with a caravan's machines helping; slice 2 (0.853.0) is the rest of it, open to other modders; slice 3 (0.894.0) is fuel and water lines; slice 4 (0.895.0) is cables under the sea, for power and for calls. Slice 5 (0.896.0) has crews that fly and crews that fetch, and machines that help at places being built. Slice 8 is a cable hut at home (Signals and Society 0.558.0, its picture in 0.559.2). Slices 6 and 7 are sketches.

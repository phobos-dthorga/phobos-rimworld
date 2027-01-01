# Cranes, heavy parts and the stockyard: the design of slices hm-s5 and hm-s3 (30 Dec 2026)

**Status (1 Jan 2027):** built: the stockyard (hm-s5.4: Framework 0.1031.0, Chemistry 0.37.0, Industry 0.14.1), heavy parts with their gang and heavy stages (hm-s3.1 and
hm-s3.3: Framework 0.1043.0), the gantry crane on its rails (hm-s5.1 and hm-s5.2: Framework 0.1054.0, Chemistry 0.48.0), the travelling hoist, and the stacker with its crusher (hm-s5.3 and hm-s5.5:
Framework 0.1068.0, Chemistry 0.52.0). Rows HM230 to HM259. **Designed only:** the low loader's deck (hm-s3.2), which waits on the low loader (ll-s1).

**What this is:** the full design of "Machines on rails" and "Plants that go up in stages, with heavy lifts" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM23, HM24 and HM29 to HM32 there). They are
one record because each is the other's reason: a crane with nothing heavy to lift is a picture, and a heavy part with no crane is
a chore.

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **The crane is needed for heavy stages, with a dearer way round** [O, card `hm-crane-role`]. Nobody is stuck without one.
- **Only a few true heavy parts** [O, by card in this session, with the note: "We could have possible third-party tie-ins and we
  also have that yet to be programmed low loader trailer"]. Everything else is carried as now.
- **"Too heavy to carry" is a new rule** [code]. The game counts the room a thing takes, not its weight: a 130 kg hull section
  goes in one trip, and a 2,300 kg missile is only an item. No item of ours changes; the rule is for new parts alone (HM240).
- **The carriage and the gantry are built** (hm-s5.1, hm-s5.2) [O, 1 Jan 2027, by card: "Yes, up to US$2" for its pictures], and the gantry is
  [the dry dock's crane](../boats-and-submarines/dock-looks.md) (DL30). Ring stages of a submarine begun from then on count as heavy ("Heavy for new boats", HM248).
- **In a storm the crane stops and pins itself** [O, by card]. The map's own weather decides. **A crane without power running away in a
  storm is on the back bench** [O, 30 Dec 2026: "The only one I wish to keep on a back bench"]: HM239 keeps the idea, as the sketch
  hm-s17, and is not built with the crane.
- **The stockyard is one heap, counted in tonnes** [O, by card].
- **Three things the sketches got wrong** [code]: the dock's gate has no moving picture, only the water changes; the sling's
  drawing needs Vehicle Framework and a vehicle, so a building cannot use it as it is; and the balance rule sits in the vehicle
  part of the Framework, though nothing in it needs a vehicle.

## A carriage on rails (hm-s5.1; HM230 to HM233)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM230 | **A carriage that travels one line.** Its place is one number along the line, worked out from two saved ticks (when it set off, when it arrives), so it needs no tick of its own. The missile hatch's sliding leaves work this way today [code, `CompPhobosHatch`] | **Lets** a very large thing move without being a vehicle | None |
| HM231 | **The body is drawn, and stands on no cell.** What stands on the map is a pair of rails and one control post at an end; the great beam and its trolley are pictures drawn over them. Nobody's path changes as it passes, and nothing is found again | **Stops** the crane being a wall that walks. **Noticed by** nobody's pathfinding: stated, not by accident | None |
| HM232 | **Drawn only while on screen**, and only a moving part is drawn each frame: at rest it is still a drawn part, two or three meshes, against the great bowl's nine [code] | Cost: said in [Speed](#thought-through-ahead) | None |
| HM233 | **Rails are laid by the player**, in one drag, 10 to 60 cells long [A]: flat strips people and vehicles cross freely | **Lets** the yard decide the crane's length. **Changes** how a yard is laid out | None |

## The gantry crane (hm-s5.2; HM234 to HM239)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM234 | **A gantry spanning 15 cells** [A], enough for the dry dock's basin of 11 [code] with a rail each side. Belfast's Samson and Goliath span 140 m, lift 840 tonnes each and run on an 800 m track [S] | **Lets** heavy stages be set across the dock and the yard beside it. **Noticed by** anyone who sees the yard: a crane that size says what is built there (hm-s12's ways of learning) | Low |
| HM235 | **What it does, by itself, while powered and pinned out**: sets heavy parts into a heavy stage (HM246), carries a heavy part from one end of its reach to the other, and lifts one on or off a vehicle's deck | **Stops** gangs of haulers for the great pieces | None |
| HM236 | **An operator makes it quicker, not possible** [A]: it works slowly alone; a person at the post doubles its pace, more with skill | **Lets** a skilled person be worth a seat. **Noticed by** the work tab | None |
| HM237 | **Its power** comes from the net through the hydraulics and drive every machine shares [code]. It holds its load when the power goes: a crane's brakes close without power [C] | **Stops** a dropped load. Nothing ever falls on anybody | None |
| HM238 | **Wind.** Above a working limit it lifts nothing. In a storm it travels to its pins and says so. A document on port practice gives 22 m/s as the most to work in [S, unverified]; ours is read from the map's own weather [A for the figure] | **Changes** when heavy work is done. **Noticed by** the weather | None |
| HM239 | **On the back bench: not built with the crane** (hm-s17). Until then a crane without power stays where it stopped, and comes to no harm. **The idea: caught without power, it can run.** If a storm comes while it is unpowered or broken, it cannot reach its pins: it runs down the rails to its buffers, and the crane, and a part it carried, are damaged. In Guam a port crane broke from its place and rolled about 300 m [S] | **Stops** leaving a crane dead in the storm season. **Noticed by** the alert, hours ahead, since the game knows the weather only as it comes: the alert is "not pinned, and no power" on any day | **Moderate**: a costly repair, never a loss of the crane or a person |

**A tower crane, a jib that lifts and a mobile crane** are not designed here. The mobile crane stays the Fossor record's sketch.

### The gantry crane as built (hm-s5.1 and hm-s5.2, 1 Jan 2027)

**Amortis GC-15 gantry crane** (`PhobosChemistry_GantryCrane`), with `CompPhobosGantryCrane` in the Framework's plants' part. Every figure is [A] unless it says otherwise.

- **The owner's answers by card, 1 Jan 2027** [O]: "No, it needs open sky" for a roof over the dock (the other choices: it works under a roof; it works slower there), and "They go on
  slowly with jacks" while the wind stops it (the other choices: they wait for the wind; they are asked each time).
- **Two rails 14 cells apart from middle to middle**, so 13 clear cells between them: a dock's basin of 11 and its two walls. The rails must run side by side for 10 cells or more, and 60 are used at most.
  A wall, a machine or a roof on a rail ends the track there. While rails are laid the partner's place is outlined.
- **What a track is** is looked at every 250 ticks, by `CraneTrackRule`; one crane runs on a pair of rails. The crane's place is two numbers, along and across, each from two saved ticks
  (`CarriageRule`).
- **It finds its own work**, the nearest first: a heavy part ordered somewhere, a build that waits for one, and what an unloaded vehicle still carries. A part it takes is no gang's business.
- **By itself it goes at half the pace of a manned crane** [HM236]. Each level of the operator's Construction adds a twentieth. An operator sits there only while it has something to lift.
- **3 kW while it moves and 100 W while it stands**, through the shared hydraulics: they heat, their filter fills and their hoses wear.
- **Wind**: it lifts below 11 m/s, and above 14 it goes to its pins. It begins again only when the wind is 15 % under its limit, so a gusty day does not have it start and stop. Real port cranes work to about 22 m/s [S,
  unverified]; the game's winds seldom reach that, so ours is lower.
- **If the power fails it holds**: it stops where it is, load and all, and goes on afterwards from there. A crane that is taken down sets its load on the ground beneath it.
- **It draws nothing that anybody bumps into.** Its load hangs a little south of the winch, larger than on the ground, with its shadow below it.
- **Signs and sound together** (DL32): an amber lamp at each end of each carriage flashes while it moves, beside a quiet rumble.
- **Bought or made nowhere**: it is built, so no trader has one.

**Pictures**: the owner's picks by card, bridge 2 and parts 1, AI-generated with OpenAI gpt-image-2 for US$0.31 of the US$2. The rails are drawn by `scripts/art/draw_crane_rail.py`.
Picture budget (picture-budget, kit 1.387.0, RimWorld's rule): 6 pieces, 6 files; 4.42 MiB packed, 17.7 MiB unpacked. Arithmetic, not read from a graphics card.

**Left out**: HM239's runaway, on the back bench, and the repeating beam of [Pictures](#pictures): the span is always 15 cells, so one picture serves.

## The travelling hoist (hm-s5.3; HM250, HM251)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM250 | **A hoist on a beam between two walls**, spanning up to 9 cells [A], under a roof. The same carriage, smaller, and no wind. It moves billets, forgings and ladles between the machines beneath it: from the steelworks to the press, from the press to the hull shop | **Lets** a heavy shop feed itself. **Stops** the press waiting for a hauler with a hot billet | None |
| HM251 | **For a generator hall's great repairs** it is a fitting of the hall, not this building: the hall's inside is its own small map [code], so a hoist there is one more upgrade that shortens the bearings' work (WR16) | **Lets** a cracked bearing be lifted, not dragged. Vehicle Framework only, as the hall is | None |

## The stockyard and its stacker (hm-s5.4 and hm-s5.5; HM252 to HM256)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM252 | **One yard, one figure a good** [O]: a flat building, 8 x 16 [A], holding up to four goods in bays, 100 tonnes in all [A]. The bulk silo holds its good as one figure already [code]. The heap is drawn in five sizes, printed into the map | **Lets** a works hold a season's ore. **Stops** a thousand stacks. **Noticed by** the map: a full yard is seen | None |
| HM253 | **Other mods reach it at a loading end**: two cells that hold ordinary stacks, filled from the heap or emptied into it, so haulers, belts and tippers need know nothing of it. The bulk bunker's tipping works the same way [code] | **Stops** the yard being closed to strangers | None |
| HM254 | **The stacker and reclaimer** is the carriage of HM230 over the yard: with power it stacks and feeds plants beside the yard straight from the heap. Without one, hands work the loading end | **Changes** hauling into one machine | None |
| HM255 | **A crusher at its head** (UH16, parked): chunks go in whole and join the heap as kilograms of their stone. **No new material is made**, which was the reason it was parked [code]. **What people then carry out is not decided**; the lean [A] is that a crushed heap only feeds the machines beside it. The kiln takes limestone chunks already [code], so the crusher waits for the rotary kiln | **Lets** limestone chunks feed a kiln without a stonecutter | None |
| HM256 | **Brown coal warms in the heap** if it lies long unturned: coals of that kind are known to catch by themselves in store [S]. The reclaimer turns it. It falls under the pit fire's setting ([the open cut](../world/open-cut.md)) | **Changes** coal into a thing used, not hoarded. **Noticed by** the yard's line, days before | Low: seen coming |

### The owner's answers on the hoist, the stacker and the crusher (1 Jan 2027)

| Asked by card | The owner's answer |
| --- | --- |
| What a crusher is good for (HM255) | **"Kilns work faster on it"**: a kiln or a blast furnace fed from a crushed heap works about 15% faster [A]. Crushed stones of one kind share a bay, so limestone and marble no longer take two. Only machines beside the yard are fed from it. No new item |
| Whether the hoist lifts heavy parts (HM250) | **"Yes, heavy parts too"**: one machine for a roofed hall. Goods between its machines, and heavy parts to any spot or build beneath its beam with no gang. The gantry stays the only one for open sky |
| The pictures | Stacker's bridge: **number 1**. The sheet of parts (digging wheel, crusher, winch, wall truck): **set 1**. US$0.43 was spent on these and the data cartridge together |

**Picture budget** (picture-budget, kit 1.391.0, RimWorld's rule): 7 pieces, 7 files; 2.77 MiB packed, 11.1 MiB unpacked. Arithmetic, not read from a graphics card.

### How the hoist is to be built (hm-s5.3) [A]

- **It is the gantry crane with other rails**: the gantry's own code, with no wind, no rails to lay and nobody at the levers. Its post is one cell, against a wall, under a roof.
- **Its hall** is worked out, never laid: 3 to 9 clear cells between two walls that hold the roof, 4 to 40 cells along. Two hoists may not cross.
- **What it carries, first to last**: heavy parts; what a machine beneath wants, the emptiest first, out of another machine or from a stack that lies there; what a machine has made, to
  storage beneath; loose goods, to better storage beneath. Up to 1,000 kg a trip.
- **The player's rules for haulers are its rules too**: which goods, which levels, storage and its priority, and forbidden or reserved things. It brings nothing from outside its hall.
- **The generator hall's hoist** (HM251) is an upgrade of the hall that shortens the main bearings' work.

### The hoist as built (hm-s5.3, 1 Jan 2027)

- **The Amortis TH-9** is D'thorga Chemistry's: one cell, 160 steel, 6 components, Construction 6, with the gantry crane's research. 1.5 kW moving, 50 W standing. Every figure is the agent's.
- **Pace**: 30 ticks a cell and 150 to lower or raise. A move of 10 cells there and back takes about 1,200 ticks, half an in-game hour.
- **Differs from the plan**: it also charges a furnace that melts scrap, by that furnace's own list, as a real melt shop's crane does. Scrap comes after what other machines want and before emptying them.
- **Left to people**: dead mechanoids for the furnace (they are bodies, which it never lifts), a store that is being emptied out, and a workbench's ingredients. The forging press is a workbench, so its billets wait on a shelf beside it.
- **Two stores that go both ways** never feed each other, or goods would go round for ever.
- **What holds a beam** is anything that fills its cell and holds a roof: walls, doors and rock. No machine of ours does, so none is taken for a wall.
- **Cost to run**: it looks over its hall once in 250 ticks while it has nothing to do, and not at all in a hall with no power.
- **HM251**: the overhead hoist, 60 steel and 2 components, for both generator halls; the main bearings take 7,200 work in place of 12,000. Any machine's service can name such a figure.
- **Pictures**: its beam is one girder of the gantry's bridge, cut to the hall's width as it is drawn. The cabinet and the stacker's stand were made together for US$0.09; the owner picked number 2 for the cabinet and number 1 for the stand.

### How the stacker and the crusher are to be built (hm-s5.5) [A]

- **The stacker's post**, 2 x 2, touches a stockyard's edge, not its loading end. One to a yard. It runs on the yard's own kerbs.
- **It feeds each machine beside the yard straight from the heap**, the emptiest first, up to 500 kg a trip: 180 ticks to dig, 120 to give. Stores that go both ways are left alone.
- **It turns warm coal by itself**, 20 tonnes an hour, and builders are not called while it works.
- **It draws** 2 kW while it moves and 80 W while it stands. Without power it stops, and hands work the loading end as before. Taken down, its load goes back to the heap.
- **The crusher is its upgrade.** What it feeds counts as crushed in the machine's store: from half of the store the machine works faster, until less than 0.4 of it is crushed.
- **The heap still counts chunks**, so a shared bay keeps its own count for each stone, and each can still be put out as chunks.

### The stacker and crusher as built (hm-s5.5, 1 Jan 2027)

- **The Amortis SR-500** is D'thorga Chemistry's: a stand of 2 x 2, 280 steel, 7 components, Construction 6, with the gantry crane's research. Every figure is the agent's.
- **As planned** for its place, its loads, its pace, coal, power and what becomes of its load when it is taken down.
- **The crusher**: 150 steel, 4 components, 6,000 work, with lime burning researched. Its rolls draw 1.5 kW beside the stacker's 2 kW while stone goes through them.
- **What 15% faster means**: the fires, the charge and what moves it are each rated 15% higher while the stone counts as crushed, in the lime kiln, the rotary kiln and the blast furnace. A test runs
  each of them for two days both ways and holds the gain between 10% and 20%, and the fuel for each kilogram no higher than it was by more than 3%.
- **Which stones share a bay** is worked out from the machines: two goods that one machine's crushed hatch takes for the same thing. A kiln from another mod counts too.
- **A crusher taken off again**: stones that share a bay stay in it, and a third is not let in.
- **Not shown**: what comes in at the loading end joins the heap as before, with no stacking to watch.
- **The machines say so**: one line in the inspect text of a machine that works faster for it.
- **Sound**: it is heard as the gantry crane is. It could have one of its own.
- **Cost to run**: one comparison a tick. It looks once a second at work and every 250 ticks otherwise, and draws about a dozen meshes while on screen.

### The stockyard as built (hm-s5.4, 31 Dec 2026)

Built without its stacker, as HM254 allows: "without one, hands work the loading end". Every figure here is [A], for the owner to revise.

- **Where it lives.** The code is in the plants' part of the Framework, which loads only with D'thorga Chemistry; the building and its pictures are
  Chemistry's; the two coal goods load with D'thorga Industry. **Industry without Chemistry has coal and no yard.**
- **The one rule.** A few stacks of each good lie ready at the end, and anything more goes onto the heap. Each good's number is none, 1, 2 or 4, and at most 8
  stacks lie ready in all. So 16 of the end's 24 places are free for a truck, which tips 12 or 13 things between two looks.
- **The end is eight cells of three places, not two cells** (HM253): the game keeps a whole storage cell for one hauler from the start of the trip, so two cells would serve
  two haulers however many were free [code]. A tipper now takes a storage building for storage only at its storage cells, or it would refuse to tip beside a bay.
- **The storage tick is the only order.** Unticked, a good is put out until its bay is free. **Empty out** does it for all, and stays on until pressed again.
- **The weight never refuses what lies at the end**, or haulers would carry it off and back for ever. It only stops more being fetched, once less than 500 kg
  of room is left. To make a place for a good that is short, the heap may go up to 4 t over.
- **A bay is a count of pieces, not kilograms**, so nothing is lost to rounding. A piece's damage is forgotten there. A good whose mod is gone keeps its bay,
  by name, until the mod is back or the player clears it away.
- **It cannot be shelled, burnt or taken down while it holds anything.** A concrete floor under stone is no target, and a lost heap would be a loss nobody
  saw coming. It gives no cover, and people cross it a little slowly.
- **It counts in the colony's wealth**, as goods on the ground do [O, card `hm-yard-wealth`, 31 Dec 2026]. Our tanks and the bulk silo do not count theirs today.
- **Coal warms by one number, with no dice**: more than 10 t smoulders after 40 days at 20 C, about 29 at 30 C, and far later in the cold. **The days are authored; no source gives them.**
  Builders turn it from six tenths, an hour for each 10 t, several at once. Fresh coal and taking some out both cool it. Smouldering, it loses a
  twentieth a day and goes out by itself under 10 t. It never spreads [O, card `hm-yard-smoulder`, 31 Dec 2026: "It smoulders slowly away"].
- **It shows and sounds** [O, the same card: "Add some neat SFX too! ^ ^"]: smoke that hangs and drifts, heat shimmer and three dull red embers on each bay that
  smoulders (`HeapEmbers`, Framework 0.1041.0). Its sounds are the owner's picks of 31 Dec 2026 (Chemistry 0.45.0): a hiss and a crackle
  heard together [O, by card], one as it catches and one as it is turned or goes out (`assets/phobos-sounds/exports.json`).
- **It comes with stonecutting** [O, card `hm-yard-research`, 31 Dec 2026].
- **Kindnesses, said to the player**: coal keeps in a yard though it would crumble lying about; no fire from outside lights a heap; briquettes never warm.
- **Pictures are drawn by script** (`scripts/art/draw_stockyard.py`): a floor for each way it faces, and two sheets of heaps in five sizes, tinted by the good.
  Things in the world are painted by rule (`assets/AGENTS.md`); this one was drawn because the owner was asleep and no picture could be bought.
  They are printed into the map, so they cost nothing a frame. Picture budget (picture-budget, kit 1.375.0, RimWorld's rule): 7 pieces, 10 files; 13.7 MiB
  packed, 80.7 MiB unpacked. Arithmetic, not read from a graphics card.
- **Left alone**: `Census.cs` counts rooms aboard vehicles only, where a yard cannot stand. No link to other mods' benches yet.

## True heavy parts (hm-s3.1, hm-s3.2; HM240 to HM245)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM240 | **A heavy part cannot be picked up by one person.** It is marked so in its Def, and is not on the game's own hauling list, so no hauling mod tries. Fewer than ten kinds in all [A]: a furnace's bell and shell ring, a column shell, a kiln tyre, a turbine rotor, a dredger's wheel, a forged hull ring, a forged shaft | **Changes** a build into a move as well. **Stops** a 30-tonne ring in one pair of arms | None |
| HM241 | **A gang rolls it on timber**: four people or more [A], about a cell every few seconds [A], one order: "Bring it here". It is one job for all of them, and stops where it is if they are called away | **Lets** anybody move one, slowly. **Noticed by** the colony: four people busy | None |
| HM242 | **On a vehicle.** Any vehicle with the weight to spare takes one, loaded by a crane or a gang. The low loader is made for it: its deck is data, and "a heavy part" becomes one more kind it takes (LL20) | **Lets** a part cross the world. **Changes** the low loader from the Fossor's carrier into the works' own | None |
| HM243 | **Other mods' lifters** [O], each optional: a walker of the Exosuit Framework carries one alone; a flat car of Trains of the Rim takes one by rail. Both are in the owner's list [code]. Each is read for how it carries before it is promised. Trains of the Rim stopped at RimWorld 1.6 ([mods without 1.7](../archive/mods-without-1.7-2026-12-22.md)), so its flat car waits until it moves on | **Lets** those machines matter to a works | None |
| HM244 | **Bought, it comes to the map's edge** and stays there until moved. The trader's own beasts brought it that far | **Stops** a rotor appearing in a storeroom | None |
| HM245 | **It weathers nothing and is hard to destroy** [A]. A part left in the yard for a year is still good | **Stops** it being a thing to babysit: the fifth line of the "no factory floors" test ([cement](kiln-and-cement.md#the-no-factory-floors-test)) | None |

### Heavy parts as built (hm-s3.1, 31 Dec 2026)

The owner's go is the card of 31 Dec 2026. No part ships with the rule: **each comes with the first thing that wants it**, the arc furnace's shell ring first. Every figure is [A].

- **Four people, up to eight**: four move it a cell in 3 seconds, eight in half that. They wait an hour for the rest to come, then rest an hour before they are asked again. It is
  hauling, ahead of ordinary hauling, or a gang would never gather on a map with stacks lying about.
- **It goes by itself to a build in stages that waits for it**, as builders fetch other goods. "Move it" sends it anywhere else, and "Leave it here" keeps it where it is.
- **It stops where it is when they leave**, between two cells if need be, and goes on from there.
- **On a vehicle (HM242)**: a gang rolls it to any standing vehicle of the colony with the weight to spare. This came now, not with hm-s3.2, since the dredger's parts travel by
  road; hm-s3.2 keeps the low loader's own deck. **Unloading is the vehicle's own**, so one person sets it down beside the vehicle.
- **Another mod's lifter (HM243)**: somebody in a walker of the Exosuit Framework counts as a whole gang. The flat car waits for Trains of the Rim to reach 1.7.
- **Bought (HM244)**, a trader's beast sets it down beside the caravan, wherever that has stopped, because the game does so with everything bought [code]. The design said the map's
  edge; no patch of ours moves it there.
- **The game's own caravan window does not list it**, as it lists only what one person can haul [code]. A vehicle is the way to take one across the world.
- **It has no storage category**, or the game would call it storable and one person would carry it to a stockpile [code].

## Heavy stages in a build (hm-s3.3; HM246 to HM249)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM246 | **A stage may be marked heavy.** The build in stages has no condition but goods and skill today [code, `StagedBuild.cs`]; it gains one field. With a crane that reaches the site, the stage takes its written work | **Lets** a furnace's shell go up in days | None |
| HM247 | **Without one: jacks and timber.** Two and a half times the work, and 60 wood [A]. The pane shows both ways and their days before the first hand is lifted | **Lets** a colony with no crane still build, and feel what it lacks [O] | None |
| HM248 | **Who uses it first**: the blast furnace (HM199, HM200), then the rotary kiln, the cooling tower and the arc furnace. **The submarine's stages gain it only for boats begun after it ships** | **Changes** the yard's days. A build under way keeps its terms | None |
| HM249 | **Others know of it while it is built**, as they learn of the submarine [code, `NoticedWorks`] | **Noticed by** visitors with a line of sight, and from orbit | None |

### Heavy stages as built (hm-s3.3, 31 Dec 2026)

- **A stage says `heavy`**, and the frame's pane shows both ways with their days before anybody lifts a hand.
- **The jacks' 60 wood is brought like any other good**, and is used up with the stage. If a crane comes within reach before work begins, the wood already there stays for a later stage or
  comes back with the rest.
- **The gantry crane answers through `IPhobosHeavyCrane`** (hm-s5.2, Framework 0.1054.0). Stopped by wind or without power it does not reach, and the stage goes on by jacks [O].
- **The arc furnace's shell ring is the first heavy stage** (Chemistry 0.42.0); the submarine's stages do not change for a boat already begun (HM248).
- **Two of the submarine's stages are heavy for boats begun from Submarines 0.50.0 on** [O, by card: "Pressure hulls and outer hull"; the other choices: every stage, or the pressure hulls alone]: 50 and
  40 person-days with a crane, 125 and 100 without. A stage says so with `heavyForNew`, and the build remembers which it was begun as. In a game where no crane can be built, none is heavy [A].

## The four questions, for the whole

- **Lets:** set great pieces in one lift, move them across a yard or a world, and hold ore by the hundred tonnes.
- **Stops:** a furnace carried in by one person; a floor of a thousand stacks.
- **Changes:** where a yard lies, when heavy work is done, and what a truck is for.
- **Who notices:** the weather, the power net, anybody who sees the yard, the roads a part travels.

## Screens

No new window. **The control post's pane** names: **Crane** (working, pinned, stopped by wind, "no power"), **Load** (what
hangs, and its kilograms), **Orders** (what it does next, and where), **Wind** (now, and the limit, in m/s). **The yard's pane** has a
line for each bay in tonnes, and "empty: bring ore, coal or stone to the loading end". Seven lines: parts are named (1); a word stands
beside every colour (2); units are written (3); setting a heavy stage shows its days both ways before the order (4); "heavy part",
"crane" and "loading end" are the one name everywhere (5); no keys (6); empty says what to do (7).

## Settings

**None** [A], while the runaway (HM239) is on the back bench. Coal that warms in a stockyard follows D'thorga Industry's "Bare coal can burn". It would bring one, "A crane caught by a storm without power can run", on at
first by the owner's card.

## Pictures

The gantry's beam is the first thing longer than it is a building: a repeating section with two ends, a trolley, a hook and a
load line, laid out from one sheet as [parts by data](huge-pictures.md#parts-laid-out-by-data-hm-s153-hm82-to-hm86) are. The yard's heaps
are drawn by script from stone and coal colours. Each states its budget by the tool first (HM77). **A heavy part's picture is its own
item picture**, drawn large.

## The pieces

| Piece | What | After |
| --- | --- | --- |
| hm-s5.1 | The carriage and its rails | -; built |
| hm-s5.2 | The gantry crane, the wind and its pins | hm-s5.1; built |
| hm-s5.3 | The travelling hoist | hm-s5.1; built |
| hm-s5.4 | The stockyard, its loading end, and coal that warms in the heap | -; built |
| hm-s5.5 | The stacker and its crusher over the stockyard | hm-s5.1; built |
| hm-s3.1 | Heavy parts, the gang, other mods' lifters | -; built |
| hm-s3.2 | Heavy parts on the low loader's deck | hm-s3.1, ll-s1 |
| hm-s3.3 | Heavy stages in a build | hm-s3.1; useful before the crane, by jacks and timber; built |

**hm-s3 no longer waits for ll-s1 as a whole**: only hm-s3.2 does. Neither slice waits for hm-s15's paid trials, since the parts by
data are built (Framework 0.1015.0).

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `blast-furnace.md` HM200 | "set by a crane, or by the far slower way" | Nothing: HM246 and HM247 are that |
| `vehicles/vehicle-low-loader.md` LL20 | The deck is data; it takes land vehicles now; its record asks that a holder can take a building too | Nothing: another session holds that record. HM242 is a kind for its list, told here |
| `vehicles/vehicle-excavator.md` | The mobile crane waits "until something heavy needs lifting" | Nothing: HM240 is that something; the sketch stays there |
| `archive/universal-hoppers.md` UH16 | The crusher was parked for want of a new material | Nothing in the archive: HM255 needs none |
| `archive/strategic-submarine-yard.md` | No crane or lift in her yard; 293 person-days in all | Nothing: HM248 keeps a boat under way as she is |
| The hub, HM29 to HM32 | "hangs its load by the sling's drawing" | Mended there: the sling's drawing needs a vehicle |

## Thought through ahead

- **Speed.** At rest a crane costs its two or three meshes while on screen; the yard is one look. Budget from ms-s6's figures.
- **Power cuts.** HM237: the load is held, and the crane stays where it stopped.
- **Libraries.** The carriage and heavy parts start in the Framework's plants' part, beside their first user; the balance rule
  moves to the core only in the change that uses it here (`rules/libraries.md`).
- **Strangers.** All of it works with no other mod. Vehicle Framework gives the deck; the two lifters are optional.
- **Other games.** A carriage on a line, a wind limit and a gang's pace hold no game.
- **The game changing.** No patch. One new job for a gang, on the many-hands work our vehicles already use [code].
- **Leaving a save.** Rails, posts and parts go with the mod; a heap's goods go with the yard, and Chemistry's README says to empty every yard first.

## Sources

- **Cranes.** [Samson and Goliath](https://en.wikipedia.org/wiki/Samson_and_Goliath_(cranes)), Wikipedia.
- **Cranes and wind.** [High winds cause crane runaway at the Port of Guam](https://maritime-executive.com/article/high-winds-cause-sts-crane-runaway-at-port-of-guam),
  The Maritime Executive ("about 1,000 feet"). [29 CFR 1917.45](https://www.law.cornell.edu/cfr/text/29/1917.45), the United States'
  marine terminal rule (travel stops at a warning speed; the crane is secured at a higher one).
  [Mines Safety Bulletin 145](https://www.worksafe.wa.gov.au/system/files/documents/2025-03/MSH_SB_145.pdf), WorkSafe Western
  Australia (storm locks not used before strong wind). The 22 m/s is from an older port document read as a search summary: **unverified**.
- **Coal in store.** [Kobelco's study of stockpiles](https://www.kobelco.co.jp/english/ktr/pdf/ktr_33/021-027.pdf), Kobe Steel
  (lignite and its kin catch by themselves). Read as search summaries.

Every size, pace and limit in the game is authored for play. None of these sources endorses our mods.

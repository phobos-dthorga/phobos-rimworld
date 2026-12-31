# The open cut and its dredger: the design of slice hm-s10 (30 Dec 2026)

**Status (31 Dec 2026):** the pit, its briquette works and power station, and the pit fire are built (D'thorga Industry 0.12.0 to 0.14.0), and
since 0.17.0 the conveyor (hm-s10.4) and the gas works (hm-s10.7), its gas with D'thorga Chemistry 0.41.0. **The dredger** (hm-s10.2) is built in
0.18.0. **Designed, no go:** a town on the coal (hm-s10.6). **A sketch still:** walking the pit's
floor (hm-s16).

**What this is:** the full design of "The open cut and its dredger" in
[Huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md) (rows HM41 to HM44 there).

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## The owner's answers of 30 Dec 2026

They started the build from its button, saw the plan first, and answered four cards [O]:

| Asked | Their answer | What follows |
| --- | --- | --- |
| Who digs? A camped caravan, people who live there, or hired hands | "All three as possible options? We have our Fossor excavator too, and there might be possible, third-party, tie-ins as well." | All three are built. Whatever a mod does to mining speed, its mechanoids that mine, machines told to our kit and outposts next door count by themselves |
| Town gas and char now, or with what burns them? | "Wait for their users" | HM382 and HM383 are a piece of their own, hm-s10.7 |
| Pictures: made here, or paid? | "Paid option, since it's technically an 'in-world' graphic." | Map marks and goods go the paid way, two tries each; buttons use the game's own icons |
| Is the plan right? | "Yes, build all three in order" | hm-s10.1, then hm-s10.3, then hm-s10.5, each finished before the next |

## The owner's answers of 31 Dec 2026

The go for the conveyor, the gas works and the dredger is in [the order to build in](../machines-and-chemistry/huge-machines-and-process-machinery.md). These three
came by card on the same day [O]. Every option offered is listed:

| Asked | Their answer | Offered beside it |
| --- | --- | --- |
| Char: now, or with the blast furnace that will want it? | **"Ship it now"** | Wait for the furnace (the lean) |
| A dredger digs ten times as fast, so a field would last 2 to 5 years. What of its size? | **"The dredger reaches deeper coal"**: finishing it opens a deeper seam, about three times what the field began with | Leave the fields as they are (the lean) |
| The dredger wants 25 kW and the pit's station gives 24. Which moves? | **"The dredger wants 20 kW"** (the lean), so 4 kW are left for the gas works or home | The station gives 30; leave both |

## Read this first

- **Its picture of the world is the Latrobe Valley**, which `world-industry.md` already took for its wet coal burnt where it is dug.
- **The pit may take a town's land**, by buying them out or driving them out [O, by card: "Yes: buy them out, or drive them out"].
- **Bare coal can burn, with a setting of its own, on at first; covering old faces is the guard** [O, by card].
- **Walking the pit comes later, as a slice of its own** [O, by card].
- **Coal is a new good.** No coal, coke, peat or lignite exists in the owner's game [code].
- **Nothing it needs is still a sketch.** A place built in stages by caravans, power lines to it and the kit for world lines are all
  built [code, `SiteBuild`, `world-lines.md`]. So it no longer comes after fossor-s5 or wl-s6.

## The coal and what it is good for

| What | Figure | From |
| --- | --- | --- |
| Water in Victorian brown coal | About 60 to 65 parts in 100 | [S] |
| Raw coal for a tonne of briquettes | About 2.6 t: Yallourn's 19.5 million tons of briquettes stood for more than 50 million of raw coal | [S, the division mine] |
| Not every coal will press | Morwell's coal "did not briquette satisfactorily", so Yallourn's was brought to the works | [S] |
| Coal above, soil below | Loy Yang was planned for about 4 t of coal for each cubic metre of soil moved | [S] |
| A dredger there | About 190 m long and 50 m high, up to about 4,000 t of coal an hour, driven by electricity | [S] |
| Town gas | From December 1956 the works at Morwell made gas from briquettes with oxygen and steam, under pressure, and piped it to Melbourne | [S] |

**Ours is far smaller than life** [A], and its rates are set for play below.

## The pit (hm-s10.1; HM370 to HM375)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM370 | **Where coal lies is the world's seed's word**, a smooth field over low, wet, sedimentary country, as our ores are [code, IN26]. **Whether a field's coal presses into briquettes is the seed's too**: some only burns | **Changes** which valley is worth having. A survey (IN28) tells it before a spade is lifted | None |
| HM371 | **Founded by a caravan, built in stages** [A]: survey pegs; stripping the soil; the first bench; a loading place; the dredger (HM376). Machines in the caravan help, an excavator most of all [code, WL21] | **Lets** a colony dig at a size no vehicle can. **Noticed by** every traveller on the tile | None |
| HM372 | **People live there and dig**: your own, or hired, as your halls would have them (IN34). By hand and excavator it gives about 400 kg of raw coal a day for each four people [A] | **Stops** a pit running itself | None |
| HM373 | **The pit keeps a store**, and says what is in it from afar once it has a radio or a line | **Lets** a caravan be sent only when it pays | None |
| HM374 | **Its life is counted**: a field holds a sum of coal, ending in 8 to 20 years [A], warned a year ahead, as our mines are (IN29) | **Changes** what is planned after it | None |
| HM375 | **Limestone and clay by the same kind** [A]: the place's Def says what is dug, so a quarry for [cement](../machines-and-chemistry/kiln-and-cement.md) is the same place with another good and no dredger. A mine of the player's own had no row before (HM197): **iron ore from the player's own cut is this** | **Lets** a furnace own its ore | None |

**As built (hm-s10.1), where it differs or says more** [A unless marked]:

- **The seam's size goes by 1,500 kg a day**, so that 8 to 20 years come to 720 to 1,800 t. Four people by hand would need far longer; a crew with an
  excavator, or twelve hired hands, about that.
- **Hills and height count beside rain and rock**: none under mountains or above 1,200 m. Sandstone or limestone is best; other rock counts two fifths.
- **One crew's machines speed up eight people at most**, so an excavator is not shared by a crowd.
- **The pit has two ways of being fed**: a caravan feeds itself, and people who live there eat from a larder that does not spoil (simplified). They are the
  game's own world pawns, kept by its own list, with their needs at rest as for everybody off a map [code].
- **The game ends when nobody is left on a map or in a caravan** [code], so those at a pit set out by themselves then.
- **Coal dug stays dug**: a pit given up and opened again finds what was left.
- **HM375's quarries**: cement is not built yet, so no quarry is shipped. The kind is ready: another Def, no code.
- **HM399's bank is built here**, 150 wood in the first stage, since it belongs to it.
- **No nuisance**: raw coal is in nobody's bill, only a fuel among others; it replaces wood where the player likes; it comes by the hundred; towns sell it from
  the first day; nothing about it needs watching.

**What it burns as.** Victoria's brown coal gives 5.8 to 11.5 MJ/kg as dug, the water's share taken off [S]; 7 is taken [A]. The game's wood comes to the
same 7 MJ a piece: 22 wood a day do in its generator what 4.5 chemfuel do, at our 34.2 MJ each [code, mine]. So a piece of coal burns as a piece of wood
and weighs two and a half times as much. Coal is a mix with no formula, so `substance-estimate`, which works from a molecule, cannot say anything of it.

**It is not counted in the 40 places that other factions may hold** [A]: that cap was asked of the owner for other factions' places, and
as built it closes the weakest for a better one [code]. A player's pit must never be closed that way.

## The dredger (hm-s10.2; HM376 to HM378)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM376 | **A bucket-wheel dredger as the last stage**: steel, cement, and three heavy parts brought by road: the wheel and two forged shafts (HM240). It multiplies the pit's output by ten [A], with six people | **Lets** one pit feed a works. **Changes** the roads for a season. **Noticed by** the towns it passes | None |
| HM377 | **It needs power**, 20 kW [O, by card, 31 Dec 2026], from the pit's own station, which gives 24 [code], or by a power line. Without, the pit digs by hand | **Stops** a dredger in a far wood with no line. **Changes** what a power line is for | None |
| HM378 | **It wears by what it digs**, and its teeth are its tools, by the tool wear the Fossor uses [code]. A turnaround (hm-s4) when long due | **Noticed by** the pit's output | Low |

**As built (hm-s10.2, D'thorga Industry 0.18.0), where it differs or says more** [A unless marked]:

- **It is a work of its own, begun like those beside the pit**, and no fifth stage: a pit finished before this version stays finished, and a dug-out one may still have it.
- **Deeper coal** [O, by card]: the day it is finished the field comes to three times what the seed laid there, less what was ever dug of it. At 6 t a day 720 to 1,800 t become 6 to
  15 years. Given up, the deep coal is out of reach again, and the question says so.
- **Six people's digging, ten times over**: 6 t a day. Anybody more digs by hand or with the caravan's machines, and nobody digs with two. With part of the power it digs
  that part. It covers bare coal at the same pace, and is no use against a fire.
- **The turnaround and the teeth are one job** (HM378): 200 steel, 2 components and three days, after 600 t at most. How teeth blunt is `ToolWearRule`, as built for digging vehicles, and the
  player's own setting for wear counts.
- **Two forged shafts for the shaft and the slewing ring**: a ring would be a part with one use. The wheel's 600 kg are its 1,200 steel. The shaft comes from D'thorga Chemistry's press or from a trader, so
  the dredger needs no other mod of ours than Industry's own two.
- **The four questions.** It lets one pit feed a works. It stops the pit being a crowd's work. It changes the roads for a season, and what the power station is for. Towns notice no smoke of
  its own, but the coal it digs is pressed and burnt. **Risk** [A]: none. It has no setting.
- **No nuisance, for the wheel**: it is in one bill, once; it replaces loose steel; it is bought ready; nothing about it needs watching.

## Briquettes and gas beside the pit (hm-s10.3; HM379 to HM383)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM379 | **Raw coal is mostly water, and is not worth its cartage** [C]. It has a third of a briquette's heat; it is for burning at the pit | **Stops** hauling water across the world | None |
| HM380 | **A briquette works is a stage of the pit**: it dries coal on its own fuel and presses it, 2.6 t for 1 t, with no binder [S]. Only where the field's coal will press | **Lets** coal travel: to the works boiler, the kiln, the blast furnace (HM222) and the colony's stoves | None |
| HM381 | **A power station beside it** instead, for a coal that will not press: the pit feeds it, and power goes home by the line. It is one more kind of power place [code] | **Changes** a poor coal into a good grid. **Noticed by** the land downwind | Low |
| HM382 | **A gas works, last**: briquettes to town gas, by oxygen and steam. The gas goes home by a pipe, one more kind of the fuel line written in XML [code], and burns in the works boiler and the kiln. Its tar joins the retort's | **Lets** gas reach home as it reached Melbourne | Low |
| HM383 | **Char from briquettes** for the blast furnace (HM222, hm-s14.9): coal that will hold a charge up. The same works, by a control | **Lets** iron be made with no forest | None |

**As built (hm-s10.3), where it differs or says more** [A unless marked]:

- **Both, not one instead of the other.** HM381 says "instead"; a field that presses may have both, and then the station's coal for a day is kept back.
- **Briquettes give 21 MJ/kg**, three times raw coal: 20.7 is the standard and 22.0 Australia's [S, read as a search summary]. One burns as three wood.
- **The station burns 22 kg a day for a kilowatt**, as the game's own wood generator does in wood of the same heat [code]. It gains nothing over a row of
  generators at home but that nobody hauls. 24 kW is twice the dam.
- **It promises a day at a time**, no more than the store lasts for, so a line is never dark in the night for want of a sum.
- **Neither runs with nobody there**, by the rule of the digging. Neither takes hands from it (simplified).
- **Enemies who pull down power places leave it alone**: a pit adds no threat of its own.
- **Other mods' places may feed the lines the same way** (`IPhobosPowerMaker`, Signals and Society 0.619.0).
- **No nuisance**: briquettes are in nobody's bill, burn wherever wood does, come by the hundred, are sold by towns and ships from the first day, and need no
  watching.

**As built (hm-s10.7, D'thorga Industry 0.17.0 and D'thorga Chemistry 0.41.0), where it differs or says more** [A unless marked]:

- **Gas needs D'thorga Chemistry.** That mod brings the gas, its pipes, the line across the world map and the boilers that burn it. Without it the gas works makes char alone, and
  the button says why.
- **One control, char or gas.** A kilogram of briquettes gives 0.45 kg of town gas, seven tenths of its heat, or 0.5 kg of char and 0.1 kg of gas, eight tenths.
- **Run for gas it makes no more than the pipe takes**: its holder keeps 120 kg, a few hours' worth. Run for char it goes on, and burns the gas nobody takes.
- **The pit is an end of the pipe itself**, with no pump to build (`IPhobosPipeEnd`, Framework 0.1044.0). Any mod's place on the world map may be one.
- **Its 4,000 W come from the pit's own station first, then from the power lines.** The station burns for the pit's works before it burns for the lines.
- **Town gas is one substance, C2H8O**, two parts hydrogen, one carbon monoxide and one methane: 32.6 MJ/kg. A works boiler at full fire burns about 64 kg a day, so
  a pit's gas works feeds five. Its carbon monoxide poisons nobody (simplified).
- **Its tar is burnt in its own fires.** Nothing here wants tar yet.
- **The lime kiln does not burn it yet**: the rotary kiln of wave two does its fuels anew (hm-s7), and gas joins there.
- **No nuisance, for char** (the five lines): it is in nobody's bill; it replaces wood or briquettes where the player likes; it comes by the hundred; towns, bulk caravans and
  bulk ships sell it from the first day; nothing about it needs watching. The blast furnace gives it its own use.

**The four questions, for the belt and the gas works.** They let coal, char and gas come home with nobody driving. They stop the monthly road train. They change where a home and a pit
are placed, near each other, and make steam at home from a fuel nobody carries. Raiders at the line notice, by the setting all lines share, and the land downwind does.
**Risk** [A]: none for the belt, low for the gas, whose line may burn when it breaks, as fuel does. Neither has a setting.

## A conveyor as a world line (hm-s10.4; HM384 to HM386)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM384 | **A belt laid tile by tile**, ten tiles at most [A], from a pit to a works or a home. Laying, mending, wear and cutting come with the kit [code]; the belt's own part is new: it carries solids, by the tonne a day, and falls off in hilly country | **Stops** a road train a day | None |
| HM385 | **It needs power at its head**, and a loading and a tipping end. At home the tipping end feeds the stockyard ([heavy lifts](../machines-and-chemistry/heavy-lifts.md)) | **Changes** where a home and a pit are placed: near each other | None |
| HM386 | **Enemies may cut it**, by the setting that all lines share, off at first [code] | **Noticed by** raiders | As the lines' |

**As built (hm-s10.4, D'thorga Industry 0.17.0), where it differs or says more** [A unless marked]:

- **The belt holds nothing.** What a tile carried and lost would be a second store to explain, so it brings or stands still, and a cut one spills nothing (simplified).
- **What it brings in an hour** is the least of three: what its steepest tile lets over, what the pit can spare, and what there is room for at home.
- **8 t a day over flat land**, 0.8 of it over small hills, 0.6 over large, 0.35 over mountains. That is five times what a well-manned pit digs, so one belt also serves
  the dredger most of the way.
- **The pit keeps what it needs**: a day's coal for its power station and a day's briquettes for its gas works. While a briquette works wants the raw coal, the belt takes
  that only when it is asked for by name.
- **The power is wanted at home**, at the tipping house (HM385's head): 1,000 W and 300 W for each tile. Nothing has to be built at the pit.
- **"A works" is a works at a home**: a stockyard's loading end or a stockpile beside the tipping house takes the goods straight on. The player's own works on the
  world map wait for hm-s9.
- **It lives in D'thorga Industry**, not in the Framework's world part as the row had it: one mod uses it. The kit gained a way for a line to refuse a route.

## A pit on fire (hm-s10.5; HM387 to HM391)

On 9 February 2014 fire reached the Hazelwood mine. It burnt for 45 days. The inquiry found that the faces that burnt had not been
covered over, and that those which had been did not catch. It put eleven early deaths down to the smoke [S].

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM387 | **Worked-out faces lie bare until covered.** The pit's page says how much: "bare coal: 40%". Digging makes more each quadrum | **Changes** a quick pit into a dirty one | None |
| HM388 | **Covering is work, and costs output**: soil back over the old faces, about one day in eight of the pit's people [A]. A standing order: always, when it is dry, never | **Lets** the decent way be chosen once and forgotten. **Stops** it being a chore | None |
| HM389 | **It catches from honest causes** [O]: weeks of hot, dry, windy weather at that tile and much bare coal, summed until it takes; or fire brought to it: a strike, a raid, a burning caravan. The pit says "very dry: bare faces may catch" from half way. No roll | **Stops** a bolt from the blue. **Weather far from any map** is what the game holds for that tile, its season and heat, and no more is claimed | **Moderate** |
| HM390 | **Burning, it digs nothing**, for 20 to 60 days by how much lies bare and how many fight it. Water by a water line halves that [A]. Nobody dies in the pit by it | **Lets** help be sent. **Noticed by** the colony's coal | As above |
| HM391 | **The smoke goes downwind to real towns**: they are ill at ease, then angry; hard times weigh on them; they remember whose pit it was. Taking their people in, sending filters and doctors, or paying is how it is put right | **Changes** a cheap pit into a dear one. **Noticed by** the towns, the gazette, the region | As above |

**As built (hm-s10.5), where it differs or says more** [A unless marked]:

- **Heat and the yearly rain are counted, not wind**: the game holds no wind strength for a far tile [code]. Wind says only where the smoke goes.
- **Fire is brought by two things alone**: a power line of the colony's that falls burning (its own setting) and a great burst on the tile or the next. Neither
  is sent because of the pit, and no raid is added. A burning caravan is nothing the game has [code].
- **No storyteller is asked**: it follows from the weather and from what the player left bare, and is said at half way.
- **"When it is dry" is the order at first**, and puts everybody to covering. Always takes one in eight, which keeps up with four people digging by hand.
- **Three tenths bare is the least that catches**: about half a year at 1,500 kg a day.
- **Ash covers what burnt**, so a pit starts again with nothing bare, and the seam is less by what burnt.
- **What a town loses and minds**: up to two fifths of its harvest, and 3 goodwill on the second day, then 5 a quadrum. Enemies think no worse. Making up for
  it costs 20 silver, or one industrial medicine, for each point, and gives the goodwill back.
- **Taking a town's people in is left out**: it waits for the [settling-people design](settling-people-with-clients.md).
- **A pit on fire cannot be given up.** One given up with bare faces is out of the story (simplified).

## A town that stands on the coal (hm-s10.6; HM392 to HM397)

Yallourn was a model town, built by the State Electricity Commission for its own workers. In 1969 it was announced that the town would
go, to reach the coal beneath; it was gone by the early 1980s [S]. Meredith Fletcher's history of it is called *Digging People Up for Coal*.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM392 | **Only when the coal runs there**: the seed's field lies under a neighbour's tile, and the pit has reached its edge. The pit's page says so, with how many years the rest would last | **Changes** a full pit into a question | None |
| HM393 | **The decent way: they are asked, and a new town is built for them.** A price, a site they agree to within a few tiles, and a build in stages brought by your caravans: houses, a well, a hall. Then they move, with their name, their shops, their history and their standing with you. About 9,000 silver's worth and most of a year [A] | **Lets** a pit grow with nobody wronged. **Noticed by** the town, which can say no: a proud or angry one does, with its reason, and may be asked again | None |
| HM394 | **They do not forget the old place** [A]. Even fairly moved, their paper tells of it for years, and they hold a day for it | **Noticed by** the gazette. No figure is taken from anybody for it | None |
| HM395 | **The grim way: they are driven out.** An ultimatum with your strength behind it. They go, or they fight, by what they have. Those who leave are real people: on the roads, at other towns' gates, and some at yours, as refugees ([a home with a client](settling-people-with-clients.md)) | **Lets** coal be had by spring | **High** to standing: that faction is an enemy for good, its friends turn cold, and everybody who hears of it knows |
| HM396 | **The dealings rules hold** ([part four there](../machines-and-chemistry/chemistry-fine-chemicals.md#part-four-dealings)): your own order, its whole consequence shown first, the decent way always there and always dearer | **Stops** cruelty being an accident | - |
| HM397 | **Its setting covers force alone.** The decent way needs none | The player's choice | - |

**A client state's town** is asked in the same way, and may be ordered: that is the grim way with a treaty on top, and it tears the treaty.

**When a pit ends** it may be left bare (it can burn for ever after), covered, or let fill as a lake [C], which towns come to like
(HM398) [A]. **Rivers** broke into the Yallourn mine in 2007 and 2012 [S]: a pit beside a river pays for a levee in its first stage, and
no flood is built (HM399) [A].

## The four questions, for the whole

- **Lets:** own a fuel by the hundred tonnes, and gas and power made where it lies.
- **Stops:** hauling wet coal; leaving faces bare for nothing.
- **Changes:** a valley becomes a works; a neighbour becomes a question.
- **Who notices:** the towns downwind and the one on the coal, the roads, the papers, raiders at the belt, every client of yours.

## Screens

The pit uses the page our other far places have [code], with parts named **Digging**, **Bare coal**, **Store**, **Beside the pit**,
**Coal left**. Seven lines: 1 and 5 by those names; 2, a word beside each colour; 3, "3.8 t a day, last quadrum", "11 years left"; 4, moving a
town is three steps (ask, site, build), each showing its answer, and the last says it all: "Evene moves 3 tiles west by next autumn, for
4,000 silver and the goods below, and thinks no worse of you"; 6, no keys; 7, a new pit says "bring 200 wood and 100 steel to strip the
first bench".

## Settings

| Setting [A for the words] | What it does | Default | Why |
| --- | --- | --- | --- |
| Bare coal can burn | HM389, and more than 10 t of brown coal left unturned in a stockyard (HM256, built in Framework 0.1031.0); off, neither catches | On | The owner's card |
| A pit may drive a town out | HM395; off, only the decent way is offered | On [A] | As the other dark acts: only ever by the player's own order. The owner chose that it has a setting; its default is the agent's |

## Pictures

**Picked by the owner on 30 Dec 2026 and in the game** (Industry 0.14.0): marks for a pit pegged out, at its first bench, full, and with works beside it, and brown
coal and briquettes in three stack sizes. Two paid sheets, two tries each, US$0.20 (`assets/phobos-industry/requests/pit-paid.json`). The conveyor's icons and
the town gas's are drawn by our script (`assets/phobos-industry/draw_belt_lines.py`); so are the dredger's. The belt's strips on the
world map are by `draw_belt_strips.py`. The tipping house, char, the marks of a pit with a gas works and with a dredger, and the bucket wheel are paid pictures the owner picked on 31 Dec 2026. The dredger's great picture
waits for hm-s16, and is the largest of this whole project: it is budgeted then.

**hm-s16, a sketch** [O that it is its own slice]: the pit's floor as a map on a visit, its benches as terrain (HM4), the dredger at
work. It comes after the first visits to halls (wi-s7), which it shares its way of opening with.

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `world-industry.md` IN24 to IN35 | Mines are towns'; founding on empty land; the cap of 40 | Nothing: HM370 to HM375 follow its rules, and wi-s5 may take the pit's hands and pay |
| `world-lines.md` | Pipes carry a rate a day; solids never | Nothing: HM384 is a new kind in its kit |
| `archive/remote-power.md` | Places built in stages; one kind of power place more | Nothing |
| `blast-furnace.md` HM222, HM197 | Char and briquettes; a mine of the player's own | Nothing: HM383 and HM375 are those. hm-s14.9 still comes after this |
| `vehicles/vehicle-excavator.md` F5 | Quarry halts and contracts | Nothing: an excavator helps at a pit as at any site; F5 stays its own |
| `client-states-wars-diplomacy.md`, `settling-people-with-clients.md` | Treaties, standing, refugees | Nothing: HM393 and HM395 use what stands |
| `faction-attacks.md` | A pit as a target | Nothing: no row names one, and none is added |
| `living-region.md`, `../mail-and-data/colony-gazette.md` | What towns remember; stories | Nothing: a pit fire, a move and a driving out are three story kinds when built |

## Thought through ahead

- **Speed.** A pit is one sum a day. A belt, the gas works and its pipe are one small sum an hour each. No map, no tick.
- **Saves.** Moving a town changes the tile of the same place in the world, so its people, deals and history stay with it; how other mods
  that keep a town by its tile take that is **to be read before it is built**.
- **`config/works.json`** has a row for the pit's stages and one for each work beside it, as every staged place has [code].
- **Strangers.** Works alone. Briquettes burn in anything that takes our fuels; Dubs Bad Hygiene gives the water line.
- **Other games.** Bare coal, dry weeks and covering hold no game; nor does "the decent way always exists and costs more".
- **The game changing.** No patch foreseen, but for the town's move, as said.
- **Leaving a save.** The pit goes with the mod. A moved town stays where it moved.

## Sources

- **The coal's heat.** [Coal](https://resources.vic.gov.au/geology-exploration/coal), Victoria's Department of Energy, Environment and Climate Action
  (Resources Victoria): 48 to 70 parts of water in 100, 5.8 to 11.5 MJ/kg net as dug. Read as a search summary.
- **The fire.** [Hazelwood Power Station](https://en.wikipedia.org/wiki/Hazelwood_Power_Station), Wikipedia, on the
  [Hazelwood Mine Fire Inquiry](https://www.premier.vic.gov.au/final-hazelwood-mine-fire-inquiry-report-tabled) (the uncovered faces; eleven
  early deaths). The inquiry's own report was **not read**.
- **Yallourn.** [Yallourn](https://en.wikipedia.org/wiki/Yallourn) and [Yallourn Power Station](https://en.wikipedia.org/wiki/Yallourn_Power_Station),
  Wikipedia; ["A town was Yallourn"](https://access.prov.vic.gov.au/about-us/our-blog/town-was-yallourn), Public Record Office Victoria. The book: Meredith
  Fletcher, Melbourne University Press, 2002, **not read**. Sources differ on whether the town went in the 1970s or the 1980s.
- **The dredgers.** [AGL Loy Yang's conveyors](https://www.rockwellautomation.com/en-au/company/news/case-studies/agl-loy-yang-upgrades-mine-conveyor.html),
  Rockwell Automation. Its figures, with those for soil and water, were read as search summaries of that page, of
  [AGL's report of 2015-16](https://www.agl.com.au/content/dam/digital/agl/documents/about-agl/how-we-source-energy/loy-yang-power-station/agl-loy-yang-sustainability-report-2015-16.pdf)
  and [an earlier paper](https://www.osti.gov/biblio/6026871).
- **Briquettes and gas.** [Energy Brix Power Station](https://en.wikipedia.org/wiki/Energy_Brix_Power_Station), Wikipedia (up to 65 parts of
  water; Morwell's coal unsuited); [Coal, powering Victoria](https://resources.vic.gov.au/geology-and-data/geological-survey-victoria/150-years/coal-powering-victoria),
  Geological Survey of Victoria (the 19.5 and 50 million tons); ["Operating experience with gasification plant, Morwell"](https://www.ausimm.com/publications/conference-proceedings/the-ausimm-proceedings-1960/operating-experience-with-gasification-plant-morwell/),
  AusIMM, 1960. All read as search summaries.
- **The briquettes' heat.** [Energy balances](https://unstats.un.org/unsd/energystats/pubs/balance/2017/05.pdf), United Nations Statistics Division: brown coal
  briquettes 20.7 GJ/t as a standard, Australia 22.0. Read as a search summary.
- **The rivers.** [Yallourn mine floodwater](https://www.epa.vic.gov.au/about-epa/publications/1494), Environment Protection Authority Victoria (2012). The landslip of 2007 was read only in
  a search summary.

Every rate, price and span in the game is authored for play. None of these sources endorses our mods.

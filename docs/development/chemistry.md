# D'thorga Chemistry: making things, and living with it (3 Dec 2026)

**Status (24 Dec 2026):** slice 1 is built, as D'thorga Chemistry 0.1.0 (CH1 to CH8, and six upgrades of CH9); the mod has since reached 0.27.0, and what those versions built is in its changelog, [the tank farm](tank-farm.md) and [fractional distillation](fractional-distillation.md). How the buildings work is in
[building systems](building-systems.md). Slices 2 to 5 here each wait for the owner's word. [The fine chemicals works](chemistry-fine-chemicals.md) (24 Dec 2026) is a further part, a record of its own, its first cards answered on 24 Dec 2026: neutroamine and the medicines.

**The owner's words**, 3 Dec 2026, on the agent's suggestion: "Oooh, and we could have the tie-in of Chemistry with our Farming, at least, for
the start? Yes, write the design record for D'thorga Chemistry please! ^ ^" The mod itself has been planned since 11 Nov 2026, when the parts
bills were made generic for "a later chemical industry mod" ([parts bills](archive/parts-bills.md)). The go-ahead, the same day: "Yes please, start on Chemistry", with buildings whose
sub-systems are modelled as the vehicles' are, in fine and "visually striking detail", and the shared code in D'thorga Framework.

**Play with it:** [the fertiliser works mock-up](https://claude.ai/artifact/LC8YMWQZayEjvuiMjLo6FQ) (private to the owner) runs this first chain by the mod's own rules.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[code]** read in
code; **[Defs]** from the Def tools on the owner's mod list, 3 Dec 2026; **[S]** a source read for this record; **[S, summary]** read only as a
search summary, to be read in full before a figure is used; **[C]** textbook chemistry from the agent's own knowledge, **for the owner, a
chemist, to check**.

## Read this first

- **Two halves, one mod.** Making things by real reactions, and what those things do to the ground and the water when they get loose.
- **Farming is the first customer** [O]. The first products are **lime** and **urea**: one sweetens sour soil, the other feeds the crop.
- **A reaction never reaches 100%.** Heat, time, catalyst and skill each move the yield, and what did not react goes back round, out as waste, or
  into the air.
- **The first thing that can go wrong is made of the first product**: spread too much nitrogen and it washes down as nitrate towards the well.
- **You cannot see it until you look.** The ground holds the truth; the player learns it from samples and the [analyser bench](analyser-bench.md).
- **Safe to start with.** Urea does not explode. Anything that could kill or level a building comes later, behind a setting that starts off.
- **Nothing sweeps the map.** A plume in the ground is a few saved numbers, worked out at a place when someone asks, as our fallout is.
- **It needs a fertiliser to be useful first**: D'thorga Farming's care steps, part of slice 1 here, are [built](farming-soil.md#field-care-as-built-sl3-4-dec-2026) (Farming 0.9.0).

## What is there already

| What | Where | What it means for us |
| --- | --- | --- |
| **No ammonia, nitrate, acid, lime or fertiliser item** | The owner's 389 active mods, all item Defs [Defs]. The one fertiliser is Dubs Bad Hygiene's **biosolids** | The ground is clear. Dubs' biosolids stay a fertiliser of their own |
| **Potash, soda ash, glass sand, plastic film** | D'thorga Framework's glass chain [Defs] | Potash is already the **K** of N, P and K. Lime was left "for later" there by the owner; this is the later |
| **Oil, plastics, neutroamine, explosive for shells** | Rimefeller (updated 22 Oct 2026, 1.7) | It owns oil. We take its products as feeds and never refine crude (as written on 3 Dec 2026; since then [fractional distillation](fractional-distillation.md) gave us a crude column where Rimefeller is active, and [the fine chemicals works](chemistry-fine-chemicals.md) proposes a neutroamine route of our own beside its refiner) |
| **Deepchem and chemfuel pipes** | Vanilla Chemfuel Expanded (14 Oct 2026, 1.7) | Chemfuel is a feed |
| **Polluted ground, yes or no for each cell**, and pumps that clean it | The game's Biotech DLC; Vanilla Recycling Expanded's faster pumps [code, Defs] | That is the **surface**. Ours is what is **under** it. They never double up (CH22) |
| **Wells with a pollution figure** | Dubs Bad Hygiene: each well adds up the pollution in its reach every 1,500 ticks, and past 50 its water counts as contaminated (`CompBaseWell`, `SanitationUtil.PollutionInCell`) [code] | One figure to add to: our plume joins the sum, and Dubs' own sickness, alert and water treatment do the rest |
| **An electrolyser and oxygen** | D'thorga Medical, with Vanilla Gravship Expanded [Defs] | Splitting water makes both: our hydrogen, their oxygen |
| **Gases in rooms, masks, leaving bad air** | D'thorga Framework [code] | An ammonia leak is one more gas |
| **Plumes as a few numbers** | `FalloutPatternRule`, D'thorga Framework [code] | The groundwater half is the same idea, with water in place of wind |
| **Bulk holds, upgrades for buildings, parts bills, generated pictures of a thing's working** | D'thorga Framework [code] | No new machinery for tanks, upgrades or build costs |

**No RimWorld mod covering this was found** by a web search on 3 Dec 2026 (the near ones sell neutroamine or extract chemicals); the Workshop itself
is to be searched again before the first release, for the name too.

## The four questions, for the whole mod

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Feed their own fields from limestone, air and water; sell what is left; find out what is in the ground, and mend it |
| **What it stops them doing** | Throwing waste away for nothing, once they have chosen to make waste. Nothing a colony without the mod's buildings does today |
| **How it changes the way they play** | Where the plant, the well and the paddock stand matters; waste is planned for; a chemist is worth having |
| **Who else notices** | Wells, crops, fish and animals; the doctor; neighbours down the river; towns that want fertiliser or a water test; the radio's research partners |

## Part one: making things

### A reaction is data (CH1)

A `PhobosReactionDef` [A, name] says what goes in, what comes out, how hot, at what pressure, how long and over which catalyst. **Each substance
carries its formula, and the gate refuses a reaction whose atoms do not balance**, by-products and all. It costs one small check, and no reaction can
ship wrong by accident.

**Built better than first written** (3 Dec 2026): this section had one yield formula, with a ceiling to be looked up in a table. Instead, the heat of each reaction and
the point where it stops are **worked out from the substances' published figures**, and its speed from one measured speed and how that changes with heat. What is
left over, how hot the vessel runs, its pressure and what it costs all follow ([what the sums do](building-systems.md#what-the-sums-already-do)). The table of ceilings is no
longer needed; ours was checked against one.

**The choice it makes** is real. Making ammonia gives off heat, so **running hotter is quicker but lowers the ceiling** [C]. The player picks a
button: **Slow and thorough**, **Balanced** or **Fast and wasteful**, never a slider in degrees.

| Real figure | Value | Source |
| --- | --- | --- |
| Ammonia formed in one pass over the catalyst | about 15% | Wikipedia, "Haber process" [S] |
| Ammonia formed after the rest is sent round again | about 97 to 98% | The same [S] |
| Ammonia converter, temperature and pressure | 350 to 520 °C, 70 to 350 bar, over promoted iron | Johnson Matthey, ammonia synthesis seminar [S] |
| Hydrogen that ends as ammonia, without and with recovery from the purge | about 92%, about 98% | The same [S] |
| What ruins that catalyst | Water, carbon monoxide and carbon dioxide; sulphur too | The same [S] |
| Burning limestone to lime | Starts above 840 °C, usually done at about 900 to 1,000 °C | Wikipedia, "Lime kiln" [S] |
| Least heat for a kilogram of lime; a batch kiln's efficiency | 3.15 MJ; about 20% | The same [S] |
| Sulphur dioxide to trioxide over vanadium oxide | About 450 °C, up to 99.8% with two stages | Wikipedia, "Contact process" [S] |

**Wikipedia is a secondary source**: the figure a Def carries is read at a primary one first, as for every figure of ours. Those now used are named in
[building systems](building-systems.md#where-the-figures-come-from).

### The plant (CH2 to CH9)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| CH2 | **A pipe for each gas and liquid** [O] | Each good has its own pipe, coloured by it, as the game has one conduit for power (one coloured pipe for every gas until 20 Dec 2026; [below](#our-own-gas-pipes-ch2)). Solids go in and out as goods | **Lets** a works be spread out: the hot and smelly parts far from the beds, with pipes of different goods side by side. **Stops** two goods meeting, since their pipes never join. **Changes** how a works is laid out. **Noticed by** whoever breaks one | C#; a run is worked out when a piece is built, removed or destroyed, then kept | Low, until leaks (CH17) |
| CH3 | **Lime kiln** | Limestone chunks or blocks, and wood or chemfuel → **quicklime**, and carbon dioxide up the flue. Works with no power, so a tribe can burn lime | **Lets** any colony sweeten sour soil. **Changes** what limestone is worth. **Noticed by** Farming, the glass and concrete trades, anyone breathing beside it indoors (our carbon monoxide) | XML and the plant comp | Low: hot, and bad air indoors, as a stove's |
| CH4 | **Hydrogen cell** | Water and much power → hydrogen, and oxygen to D'thorga Medical's stores or the air. Or chemfuel and steam → hydrogen and carbon dioxide, cheaper and dirtier [C] | **Lets** fertiliser be made from water and sunlight. **Changes** what spare power is for. **Noticed by** the grid, the hospital, the [weather balloons](weather-station.md) | Comp; the water by Dubs' pipes where active | Low. Hydrogen burns: fire near a damaged one is worse |
| CH5 | **Air separator** (called an air still at first) | Power → nitrogen out of the air (and a little argon, for later) | As CH4 | Comp | None |
| CH6 | **Ammonia converter** | Hydrogen and nitrogen, hot and pressed, over an iron catalyst that tires over years and is spoiled by dirty feed | **Lets** the rest of the nitrogen chain exist. **Stops** feeding it dirty gas for nothing. **Changes**: the heart of the works, worth guarding and keeping running. **Noticed by** raiders, the room, the chemist | Comp, its catalyst a part to replace | **Moderate**: a leak (CH17) |
| CH7 | **Urea reactor** | Ammonia and carbon dioxide → **urea** prills in sacks: a 46% nitrogen fertiliser that keeps and does not explode | **Lets** nitrogen be stored, carted and sold. **Noticed by** Farming, traders, towns | Comp | Low |
| CH8 | **The working chemist** | **Built** (Framework 0.438.0) as [somebody who sees to a machine](building-systems.md#who-sees-to-a-machine): they keep it adjusted; loading and mending are haulers' and builders' work. As first written: Someone sets the plant's pace, loads catalyst, takes samples, mends leaks. Runs alone between visits, worse the longer nobody looks [A]. Skill: Intellectual for running, Crafting for mending [A] | **Lets** a clever colonist matter outside the laboratory. **Changes** who is worth recruiting. **Noticed by** the chemist's log and records | One job giver; a look once a rare tick a plant | Low |
| CH9 | **Upgrades** | A second converter bed; purge recovery (92% to 98%, as real plants have [S]); a heat exchanger that saves power; gas alarms; a bund, the low wall that holds a spill. **Six are built**: [building systems](building-systems.md#the-six-upgrades) | **Lets** an old works get better. **Changes** what to spend on. **Noticed by** its picture, which must show them | Our building upgrades, as they are | None |

### Our own gas pipes (CH2)

**The owner chose pipes of our own**, over pieces that join by touching (the agent's lean) and over one building that grows; and **one kind of pipe, coloured
by its gas**, over a pipe for each gas and over pipes whose gases can mix (3 Dec 2026). The rest of this section is the agent's [A].

**Since 20 Dec 2026 there is a pipe for each good** (the owner: "It is an absolute nightmare to run pipes in the Chemistry mod right now. I think to solve this,
it should be just like the vanilla game in ALL respects. This includes a pipe for every kind of liquid, every kind of gas, etc."). That replaces answer 5 below,
and the refusals of the list under it. The owner's answers by card the same day:

| Question | Options (the agent's lean first) | Answer |
| --- | --- | --- |
| Which "vanilla" should the pipes copy? | **The game's power conduits** · Vanilla Expanded's pipes, copied in our code · Vanilla Expanded Framework's pipe system itself | **The game's power conduits** |
| May pipes of different goods share a cell? | **Yes, any can cross** · One pipe a cell, as conduits | **Yes, any can cross** |
| What happens to the pipes already laid in saves? | **Each turns into the pipe its run carried; one that carried nothing is taken up** · The old pipes keep working beside the new · Taken up and refunded | **Turn into the right pipe** |
| Should our chemfuel pipe keep the label "chemfuel pipe", when Vanilla Chemfuel Expanded has a "chemfuel pipe" of its own? (card ch2-chemfuel-pipe-name) | **Keep "chemfuel pipe"** · Call ours "chemfuel line" · Rename only with that mod | **Keep "chemfuel pipe"**: the plain name stands, as the menus and colours tell the two apart |

Built in Framework 0.805.0 and Chemistry 0.24.0 [code]. What it does:

- **Every gas and liquid has a pipe, a pipe under the floor and a valve of its own**, in its colour, under one Architect button that opens to the three (the
  game's own drop-down buttons). Liquids gained valves. The asphalt pipe, already one good's, names its good the same way. A Def says what it carries
  (`PhobosPipeCarries`), so another mod adds a good's pipe in XML alone.
- **A piece joins only the pieces and machines of its good**, so nothing is ever refused for what it would join, and pipes of different goods run side by side or
  cross on one cell. The only refusals left are the game's own kind: the same piece twice on a cell, and a pipe under a machine whose underside is already its
  pipe (Framework 0.775.0).
- **A machine joins each of its stores to that store's good's pipe at every edge**; no edge has to be chosen any more. **A holder that takes whatever comes**
  (a fuel tank, a gas holder) joins one good: the narrowest that covers what it holds, or, while empty, the first good beside it with something to give, else the
  first (`PipeLayerRule.HolderJoins`). Its pane says which pipes beside it it stands apart from.
- **The single pipes of before turn into their goods' pipes** as soon as a save plays: each run, as it joined then, takes the good its stores named, or that its
  holders held; a run that carried nothing, or two goods, is taken up and its steel left where it lay (`PipeLayerRule.OldRunCarried`). One message says how many
  of each. Valves keep how they were turned. The old Defs stay, unbuildable, as saves name them.
- **Labels are plain "hydrogen pipe", "chemfuel pipe"** [A]. Vanilla Chemfuel Expanded also has a "chemfuel pipe", on its own network: a card asks whether ours
  should be called something else.
- **Noticed by:** the Architect (one button a good), every pipe's colour, a holder's pane, and the one message after an older save loads.

- **Each vessel has marked ports**, one for each gas: the converter takes hydrogen at one, nitrogen at another, and gives ammonia at a third. The marks show while
  placing it and while the gas view is on.
- **A run is one gas, and its machines name it.** A run that touches no machine is grey. **A piece that would join two gases cannot be placed**, and the message names both.
  Should two meet all the same, nothing flows and the pipe says which two.
- **Pipes hold nothing.** The gas sits in the vessels and in a **gas holder**, a tank that evens out day and night. So a run saves nothing at all, and breaking one
  splits it cleanly. **There is no button to empty one** (Framework 0.425.0): with nothing in a pipe there is nothing to let out, and a run taken off its machines is free for another gas.
- **No pressure and no flow along the pipe**: what is made is shared among those who want it, as power is. A long run costs steel, not speed. A simplification, on purpose.
- **A valve** shuts part of a run, by hand (built) or with the gas alarm (CH9).
- **A pipe under the floor**, as the game has hidden conduits, beside the ordinary one. Pipes pass under walls and doors.
- **Built** (Framework 0.425.0) [code], and not yet seen in the game: the joining, the sharing, the colours, the marks while placing, two machines whose ports meet with no pipe
  between them, and the pipe under the floor. **The holder and the valve followed** (0.432.0, below). **Left for later**: leaks.

#### The gas holder and the valve

Built in Framework 0.432.0, with the holder the owner picked. Figures are authored [A].

| | What it does |
| --- | --- |
| **Gas holder** | A plant with one store of 1,500 mol and nothing at work in it: 3 kg of hydrogen (a little under three days of one cell), 42 kg of nitrogen, 66 kg of carbon dioxide or 25 kg of ammonia. 3 by 3 squares, a port in the middle of each side |
| **What gas it is for** | None while it is empty. The first that comes makes it that gas's, at all four sides at once, so no second can be laid to it. Less than 0.05 mol left in it counts as empty |
| **Letting it out** | A button, with a question first: all of it goes to the open air at once, harmlessly. A simplification, as a pipe's is; hydrogen and ammonia in the air are for the dangers (CH9) |
| **Gauge** | Drawn behind the clear window in its roof, in the gas's colour |
| **Gas valve** | One square of pipe with a lever. The game's own switch: somebody goes and turns it. Shut, it parts the run, and each side has a gas of its own. It joins pipes at its two ends only |

- **One converter takes hydrogen faster than one cell makes it** [run], so beside a working converter a holder stays nearly empty: it held 30 mol in three days of a cell that rested at night. It fills
  while the converter is being mended, heated or is switched off, or behind a shut valve. Filled for two days it then keeps the converter going with no cell at all.
- **A holder and its users come to be as full as each other**, so a tenth left in the holder still keeps a tenth in the converter's inlet, which is enough for it to go on at full speed.
- **The network's code is ours, in D'thorga Framework**, so Chemistry needs no other mod. Vanilla Expanded Framework's Pipe System was the other way; it would add a
  dependency. An adapter that lets its networks feed a vessel of ours (chemfuel, say) can come later.
- **What a next game would need:** which pieces are joined and who shares what are game-free rules; a game brings its own map and pictures.

### The first chain, weighed (CH10)

Ten kilograms of urea, by the atoms [C, worked out for this record]:

```mermaid
flowchart LR
  L["Limestone<br/>16.7 kg"] --> K[Lime kiln]
  K --> Q["Quicklime<br/>9.3 kg"]
  K --> D["Carbon dioxide<br/>7.3 kg"]
  W["Water<br/>9.0 kg"] --> H[Hydrogen cell]
  H --> O["Oxygen<br/>8.0 kg"]
  H --> H2["Hydrogen<br/>1.0 kg"]
  A[Air] --> S[Air separator] --> N["Nitrogen<br/>4.7 kg"]
  H2 --> C[Ammonia converter]
  N --> C --> NH["Ammonia<br/>5.7 kg"]
  NH --> U[Urea reactor]
  D --> U --> P["Urea<br/>10 kg"]
  U --> B["Water<br/>3.0 kg back"]
  P --> F[Paddock]
  Q --> F
  O --> M[Hospital]
```

**Two lovely things fall out of the arithmetic**:

- **One batch feeds the crop and cures the sourness it causes.** Nitrogen fertiliser turns soil acid. The [soil rules](farming-soil.md#realistic-sl4) already
  carry the figure, 1.8 kg of lime for each kilogram of urea's nitrogen (Limestone Coast Landscape Board). Ten kilograms of urea hold 4.7 kg of nitrogen
  and so want about 8 kg of lime. The limestone that gave the carbon dioxide gives quicklime worth 16.7 kg of it: **twice what is needed**.
- **A small works is enough.** A thousand cells of rice give about 180 kg of grain. At wheat's 23 kg of nitrogen a tonne, that carries off about 4 kg of
  nitrogen: **one 9 kg sack of urea a crop, or two once losses are counted** [A]. So one bench-sized plant feeds several big paddocks, and the rest is
  for sale.

### What comes after (recorded, later slices)

| # | Row | What it is | Needs first |
| --- | --- | --- | --- |
| CH11 | **The sulphur chain** | Sulphur from volcanic ground, or from Rimefeller's oil where active → sulphuric acid over a vanadium catalyst. A real plant gives steam as well: HM16 in [huge machines and process machinery](huge-machines-and-process-machinery.md) | An acid-proof lining; acid burns (Medical's chemical burns) |
| CH12 | **Superphosphate** | Phosphate rock, or **bone ash**, and sulphuric acid → the **P** of N, P and K, with gypsum left over [C: Ca3(PO4)2 + 2 H2SO4 → Ca(H2PO4)2 + 2 CaSO4]. Bones are where the trade began, and a rim colony never runs short of them; a bone works is sketched as HM71 in [huge machines and process machinery](huge-machines-and-process-machinery.md) | CH11. Gypsum then makes plaster |
| CH13 | **Nitric acid and ammonium nitrate** | Ammonia burned over a catalyst → nitric acid → a stronger fertiliser, and a store that can go up in a fire | **High risk, its setting starts off** (CH18) |
| CH14 | **Weed killer and blight treatment** | For Farming's [sprayer](farming-machines.md), which is designed and waits | The sprayer |
| CH15 | **Soap, methanol, biodiesel** | With the [farm's press and mill](farming-production.md): oil and potash lye → soap and glycerol; oil and methanol → biodiesel and glycerol. Methanol also comes from wood heated without air (HM67 in [huge machines and process machinery](huge-machines-and-process-machinery.md)) | The oil press |
| CH16 | **Catalysts as goods** | Iron, vanadium, platinum, mined or salvaged: rare, recoverable, worth stealing. [The fine chemicals works](chemistry-fine-chemicals.md) proposes one more kind: a key that makes one mirror form of a medicine (its FC16) | CH6 in play first |

## Part two: when it goes wrong

### Accidents (CH17, CH18)

| # | Row | What it is | Four questions, short | Risk and setting |
| --- | --- | --- | --- | --- |
| CH17 | **Leaks** | A damaged, worn or neglected piece lets its contents out: **ammonia** into the room, which people smell long before it harms them [C], or liquid onto the ground. An alarm, a mend job, a mask | **Lets** care pay. **Stops** running a wreck for ever. **Changes** where the plant stands: not beside the bedrooms. **Noticed by** everyone in the room, the doctor | **Moderate**: seen coming, slow at first. Setting **Chemical leaks**, on |
| CH18 | **What can explode** | A neglected pressure vessel, and ammonium nitrate (CH13) stored with fuel or in a wooden shed that burns. After the West, Texas disaster of 17 Apr 2013 (14 people killed, by the Board's page), the US Chemical Safety Board asked for sprinklers, stores that cannot burn, and nothing flammable beside them [S]. **The same three things save a colony** | **Lets** a player store it well or badly. **Changes** the store's walls, its distance and its sprinklers. **Noticed by** the whole colony, once | **High**: a building and people at once. Setting **Stores that can explode**, **off** |

### What is in the ground (CH19 to CH23)

**A plume is what one spill or one over-fed paddock becomes under the ground**: it starts somewhere, drifts with the water, spreads, sticks to the soil
and fades. The US Environmental Protection Agency's BIOSCREEN works one out from exactly those four things, by the Domenico equation [S]. So can we,
with a few saved numbers a plume and no grid.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost |
| --- | --- | --- | --- | --- |
| CH19 | **Which way the water goes** | Each map has one slow flow under it, worked out once: from high rock towards rivers, lakes or the sea, else from a seed [A]. Its pace depends on the ground: gravel and sand quick, clay slow | **Lets** a well be sited upstream. **Changes** where everything dirty goes. **Noticed by** wells, crops, ponds | C#, once a map; two numbers and a seed saved |
| CH20 | **The plume** | Start, amount, when, what. Asked at a cell: how strong now? | As above | C#: one sum a plume, only when a well, a paddock or a sample asks (wells: every 1,500 ticks, as Dubs' own look) |
| CH21 | **Five kinds that behave differently** | The table below | **Changes** the cure: no one method works on everything | XML |
| CH22 | **The surface stays the game's** | Ours never marks Biotech pollution, except a bad toxic spill at its very centre, where the game's own pumps then work [A]. Wastepacks dissolving could start a plume of ours, a switch that starts off | **Stops** two rules for one thing | C#, one call |
| CH23 | **What it touches** | **Wells**: our figure joins Dubs' own sum. **Crops**: nitrate feeds them a little, salt, oil and metals hold them back, through Farming's paddock yield. **Ponds and rivers**: nitrate feeds algae and the fish fall off (Odyssey keeps a fish population for each body of water [code]; how best to lower it is not read yet). **Animals** that drink there | **Changes** what a spill costs, weeks later. **Noticed by** the cook, the doctor, the angler | Each its own small piece |

| Kind | How it moves | How long it lasts | What cures it | Real basis |
| --- | --- | --- | --- | --- |
| **Nitrate** | With the water, held by nothing | Long, until it is diluted or taken up | Trees and deep-rooted crops; pumping and treating; less fertiliser | In a USGS field study nitrate "was not retarded" (Ceazan, Thurman and Smith, 1989) [S] |
| **Ammonium** | Two to three and a half times slower than the water | Turns to nitrate in time [C] | As nitrate; caught early, dug out | The same study: retardation 2.0 in the plume, 3.5 in the tracer test [S] |
| **Acid** | Until the ground has used it up | Short on limestone, long on sand [C] | Lime, or a trench of limestone across its path | Limestone is one of EPA's barrier materials [S] |
| **Oil and fuel** | Slowly, floating on the water | Microbes eat it: months to years, hardly at all in the cold | Air, warmth and a little fertiliser for the microbes; digging | EPA, "A Citizen's Guide to Bioremediation", 2012 [S] |
| **Metals** (lead, spent catalyst) | Hardly at all | For ever | Digging; plants that take them up, over years | EPA, "A Citizen's Guide to Phytoremediation", 2012 [S] |

**How fast?** The US Geological Survey puts groundwater at about **7 to 60 cm a day** [S, summary]. At our metre a cell, with a RimWorld year of 60 days
standing for 365, that is **about 25 to 220 cells a game year**. A spill in sand reaches a well 60 cells away inside a year or so; in clay, after the
player has forgotten it. That is the story worth having, and the real figure gives it without any tuning.

### Finding out (CH24 to CH27)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost |
| --- | --- | --- | --- | --- |
| CH24 | **The sample** | A colonist with the kit takes soil or water at a spot: a small labelled jar. **One kit for both mods**: the hand kit the owner chose for Farming's soil test ([soil rules](farming-soil.md#the-owners-decisions-19-nov-2026)) | **Lets** the player ask the ground a question. **Noticed by** the log | Item, job |
| CH25 | **Strip or analyser** | Test strips on the spot: none, some, a lot. The **[analyser bench](analyser-bench.md)** (its rows AB1 and AB2, or a vehicle laboratory): what, and how much | **Changes** what the analyser bench is for: its first job of its own | Bill |
| CH26 | **The map you draw yourself** | The overlay shows **only your samples**: a coloured point, its figure and its age. No plume is ever drawn for you, only contours between samples close enough in place and time | **Lets** a player be a hydrogeologist: three wells give the flow's direction, the next hole proves it. **Stops** knowing everything at once | Drawn only while on, from a short list |
| CH27 | **The standing well** | A thin pipe in the ground, sampled every quadrum by itself or by a routine job: a warning between the works and the well | **Changes** a nasty surprise into a letter | Small building |

**Gentler settings show more** (the presets below): a player who does not want the puzzle can have the plume drawn once one sample has found it.

### Putting it right (CH28 to CH33)

The US Environmental Protection Agency's plain guides (2012, all read for this record [S]) give the methods and how long each really takes:

| # | Method | What the colony does | Real time [S] | Good for | Costs |
| --- | --- | --- | --- | --- | --- |
| CH28 | **Dig it out** | Scrape the ground into sacks, put clean soil back. The sacks must go somewhere | A day to several years, by size | Metals, a fresh spill | Work, and a place for the sacks. **Shared with [fallout in the ground](ground-fallout.md)'s slice 2**, which wants the same sacks |
| CH29 | **Pump and treat** | A well in the plume, a treatment unit, clean water out | A few years to several decades | Nitrate, anything that moves | Power, filters |
| CH30 | **A wall it cleans itself in** | A trench across the path, filled with limestone or iron filings | Many years, and no power | Acid (limestone), some metals and solvents (iron) | Digging, once |
| CH31 | **Feed the microbes** | Air and a little urea into oily ground | A few months to several years | Oil and fuel | Warm ground: they sleep in the cold |
| CH32 | **Plant it** | A "clean-up" zone of trees or grasses; trees also drink the plume to a halt | Several years | Nitrate, light metals | Land, patience. What is cut there is tainted |
| CH33 | **Leave it** | Wait, and drill the next well upstream | By the kind | Anything that fades | The well |

Times are squeezed to play: a real year is a RimWorld year, so the quick ones are seasons and the slow ones outlive a colony [A].

### The extreme choice (CH34)

**Pour it in the pit, or in the river.** One order, one warning in its own words, and then its whole consequence: a strong plume from the pit. In the river
it leaves the map at once, **and the next settlement down the river drinks it**. The game keeps each tile's rivers [code]; a town downstream loses goodwill,
says why by radio or letter, and may ask for a filter, a payment or an apology. This follows the owner's direction of 10 Nov 2026 that an extreme decision
gets its full consequence, with no net beneath it.

**Risk: low to the colony's people, high to its friendships.** It only ever happens when the player orders it, so no setting [A].

## Part three: chemistry as detective work (CH35 to CH37)

The agent's "what if" of 3 Dec 2026: **what if the planet was already contaminated?**

| # | Row | What it is | Lets · Stops · Changes · Who notices | Needs |
| --- | --- | --- | --- | --- |
| CH35 | **Old works** | Some ruins, on a world-map site of ours, sit on an old plume. Its mix of substances is a fingerprint: spent catalyst and ammonium say fertiliser; lead and acid say batteries | **Lets** a chemist read what a dead factory made. **Changes** why to visit ruins. **Noticed by** the world map | CH20 to CH26 |
| CH36 | **The lost process** | Name the works rightly from enough samples and the colony recovers a step of its craft: research progress, a better catalyst, or a piece of plant worth hauling home | **Lets** lost technology be found by thinking, not by shooting. **Noticed by** the research tab, the story | CH35 |
| CH37 | **Other people's water** | Settlements ask for a water test or a clean-up as a contract, pay in goodwill, and a town doing [joint research by radio](radio-data-links.md#group-i-joint-research-with-friendly-towns) may ask for soil samples: it asks for samples already | **Lets** a chemist travel. **Noticed by** towns | The [contracts](archive/vehicle-contracts.md), which exist |

**How it meets other mods' ruins is not read yet.** Real Ruins builds its maps from other players' colonies, so a works there would have to be placed by us, on
a site of our own first [A].

## How deep: three presets (CH38)

Farming's presets worked out well on paper, so the same shape [A]:

| Preset | Making | The ground |
| --- | --- | --- |
| **Simple** | Feeds in, product out, a fixed yield; no catalyst wear | Nothing gets into the ground |
| **Working** (the default) | Pace buttons, catalyst wear, leaks | Plumes, and the overlay draws one once a sample has found it |
| **Real** | Dirty feeds ruin catalysts, purges, the weather cools the plant | Only your samples are shown; every cure takes its time |

Each rule has its own switch beneath, and the first-run wizard gets a page.

## The baby and the well (CH39, recorded, for the owner to weigh)

Nitrate's one real danger is to **bottle-fed babies under three months**: the Australian guideline is 50 mg a litre for them and 100 for everyone else
(National Health and Medical Research Council) [S]. With Biotech's babies and Dubs' water it could be true in the game: a well past the line, a child
short of oxygen, and a doctor who knows why. **Graded high** [A]: a child, and easy to miss. If it is ever made it starts **off**, warns at half the line,
and the cure is simple (other water; a medicine). Recorded because it is the truest thing here; the owner may well say no.

## How the four new records fit together

```mermaid
flowchart LR
  CH["Chemistry<br/>lime, urea, hydrogen"] -->|feeds and sweetens| FA[Paddocks]
  FA -->|grain, seed, beet| FP["Mill, press, feed mill"]
  FP -->|oil| CH
  CH -->|soap, biodiesel| CO[Colony and traders]
  CH -->|hydrogen| WX["Weather station<br/>balloons"]
  WX -->|rain, frost, wind| FA
  WX -->|wind| FP
  CH -.->|noisy machines| HL["Hydrogen-line<br/>telescope"]
```

[Weather station](weather-station.md) · [the hydrogen line](radio-hydrogen-line.md) · [farm production](farming-production.md). Each stands alone: none needs
another to be fun, and every link switches on only when both sides are there.

## Where it lives

- **A mod of its own, D'thorga Chemistry** (`mods/PhobosChemistry`, as the family's folders are named), needing only D'thorga Framework. Farming, Medical,
  Radio, Rimefeller and Dubs Bad Hygiene are optional [A]. The 7 Nov 2026 rule is "fewer, broader mods"; this one is broad, and the owner has planned it as a
  mod since 11 Nov.
- **Farming owns the goods it uses.** Lime, urea and the rest are D'thorga **Framework** Defs [A], so Farming alone can buy them from traders and make a little
  by simple bench recipes (as [SL6](farming-soil.md#fertiliser-and-the-chemistry-sl6) says), and Chemistry alone can sell them. **Built** (Framework 0.434.0, Farming 0.9.0); burning lime
  by hand [stays beside the kiln](farming-soil.md#agents-choices-to-revise).
- **What any works shares is D'thorga Framework's** (the owner, 3 Dec 2026): the sums, parts and wear, the window, the pipes. Chemistry holds the substances, the
  reactions, the buildings and their pictures ([building systems](building-systems.md)).
- **Rules are game-free** (`ReactionRule`, `PlumeRule`, `CleanUpRule`), so another game of ours starts with the sums done: it would need its own buildings, its own
  ground and its own list of reactions.

## Cost to run

Stated before anything is made; nothing is measured.

| Work | How often | Cost |
| --- | --- | --- |
| A running plant | Once a rare tick (250 ticks) | A few sums for each vessel; a run of pipe costs nothing between changes |
| Which pieces a run joins | When one is built, removed or destroyed | One walk along that run |
| A plume at a place | When a well (every 1,500 ticks), a paddock (daily) or a sample asks | One equation for each plume, a handful on a map |
| The overlay | Only while it is on | Your samples; contours redrawn when one is added |
| **Every tick, every cell** | **Never** | None |

**Saved:** each plant's contents and catalyst; each plume's handful of numbers; samples and their results. **Removing the mod** takes its buildings, goods and plumes;
paddocks keep what was already spread.

## Balance

- **What a batch is worth must come from power, limestone and a chemist's time**, not from nothing: the same rule as Farming's.
- **Selling is bounded** by traders' silver, as crops are. A works sized for one colony's fields makes a modest side income; a bigger one wants a real grid.
- **Figures are authored and set at the first build**, checked against Vanilla Chemfuel's and Rimefeller's income on the owner's list.

## An order of slices (agent's default)

| Slice | What | Rows | Why then |
| --- | --- | --- | --- |
| **1. Lime and urea** [O] | The kiln, hydrogen cell, air separator, converter, reactor, gas pipes and holder, the chemist; lime and urea; Farming's first two care steps by hand (lime and fertiliser, bought or made) and the soil-test kit | CH1 to CH10, CH24; Farming's SL3 in part, SL6 | The whole first chain, from limestone and air to the paddock, as one release (the owner's card) |
| **2. Nitrate in the ground** | The flow, the plume, samples, the analyser bench, wells, two cures (plant it, pump it) | CH19 to CH29, CH32, CH33; AB1 and AB2 | One contamination, from end to end |
| **3. Leaks and the other kinds** | Leaks, acid, ammonium, oil, metals, the other cures | CH17, CH21, CH30, CH31 | Once nitrate has been played |
| **4. Acid and phosphate** | Sulphur, sulphuric acid, superphosphate | CH11, CH12 | Finishes N, P and K |
| **5. The world** | The river, old works, lost processes, water contracts | CH34 to CH37 | Wants the rest beneath it |
| Later | Ammonium nitrate, sprays, soap and biodiesel, catalysts | CH13 to CH16, CH18 | Each on the owner's word |
| Its own record | **The fine chemicals works**: neutroamine, the medicines, and dealings with them | [FC1 to FC51](chemistry-fine-chemicals.md), slices `fc-s1` to `fc-s17` | Design only (24 Dec 2026); its sixteen cards answered the same day, three molecules to be proposed next. It builds on CH16, CH34 (an order with its whole consequence) and CH36 (a lost process found) |

**Inside slice 1**, built in this order and installed as one [A]: the reaction sums (**done**); then [building systems' order of work](building-systems.md#an-order-of-work),
which ends with the five buildings; the goods, Farming's care steps and the chemist beside it. **Until slice 3 brings leaks**, emptying a run indoors only wastes the gas.

**Pictures**: about seven buildings, the pipe and its colours, and six goods in slice 1, all seen in the world and so bought, one card each, under the
[paid rules](paid-image-generation-rules.md). No stand-ins.

## Cards for the owner

Answered by card on 3 Dec 2026. The agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 1 | How should gases get from one vessel to the next? | **Pieces that touch are one plant** · One building that grows by upgrades · Pipes of our own | **Pipes of our own** |
| 2 | What should the first slice be? | **Lime and Farming's care steps, then urea** · Lime and urea together, one big first release · The ground first (samples and plumes), then the works | **Lime and urea together** |
| 3 | How should a plume be shown, at the default preset? | **Drawn once a sample has found it** · Only your own samples, ever · Always drawn once researched | **Drawn once sampled** (the lean) |
| 4 | The baby and the well (CH39)? | **Record only** · Build it later, off by default · Never | **Record only** (the lean) |
| 5 | How should our gas pipes work? | **One pipe, coloured by its gas** · A pipe for each gas · One pipe, and gases can mix | **One pipe, coloured by its gas** (the lean); **replaced on 20 Dec 2026 by a pipe for each good** ([above](#our-own-gas-pipes-ch2)) |
| 6 | Of the four records of 3 Dec 2026, which is built first, when the owner gives the word? | **Chemistry: lime and urea** · The weather station · Radio astronomy · The grain mill | **Chemistry: lime and urea** (the lean) |

## Limits and unknowns

- **The textbook chemistry marked [C] is unsourced** and is the agent's own: the owner is asked to correct it.
- **One flow for a whole map** is a simplification: real water turns round hills and towards every pumping well. A strong well bending the plume towards itself is a
  later, lovely refinement.
- **No depth.** One sheet of groundwater; solvents that sink are left out.
- **Not read yet**: how Odyssey's fish numbers are best lowered; how Dubs' lite mode (no water in the ground) should be met (the plume then touches crops only, probably);
  whether anyone else's machine recipes should join a plant of ours.
- **Whether a bench-sized ammonia plant is believable.** Real ones are enormous because of scale; small ones exist but are rare [C]. A rimworld's century of spare technology excuses it.

## Sources

- **Johnson Matthey**, ["Ammonia synthesis"](https://matthey.com/documents/d/guest/jm_training-seminar-2024_ammonia-synthesis-pdf), Americas hydrogen and syngas training seminar
  slides, 2023 to 2024: converter conditions, loop conversion, purge recovery, poisons.
- **Wikipedia** (secondary, read 3 Dec 2026): [Haber process](https://en.wikipedia.org/wiki/Haber_process), [Contact process](https://en.wikipedia.org/wiki/Contact_process),
  [Lime kiln](https://en.wikipedia.org/wiki/Lime_kiln).
- **M. L. Ceazan, E. M. Thurman and R. L. Smith**, ["Retardation of ammonium and potassium transport through a contaminated sand and gravel aquifer"](https://www.usgs.gov/publications/retardation-ammonium-and-potassium-transport-through-contaminated-sand-and-gravel),
  1989 (abstract read): nitrate not held back, ammonium held back. A Polish laboratory study found nitrate held back in some iron-rich sands [S, summary]; ours keeps the field result.
- **US Environmental Protection Agency**, [BIOSCREEN](https://www.epa.gov/water-research/bioscreen-natural-attenuation-decision-support-system): the Domenico model with flow, spreading,
  sticking and decay. And its Citizen's Guides of September 2012: [pump and treat](https://19january2021snapshot.epa.gov/sites/static/files/2015-04/documents/a_citizens_guide_to_pump_and_treat.pdf),
  [phytoremediation](https://19january2021snapshot.epa.gov/sites/static/files/2015-04/documents/a_citizens_guide_to_phytoremediation.pdf),
  [bioremediation](https://19january2021snapshot.epa.gov/sites/static/files/2015-04/documents/a_citizens_guide_to_bioremediation.pdf),
  [excavation](https://19january2021snapshot.epa.gov/sites/static/files/2015-04/documents/a_citizens_guide_to_excavation_of_contaminated_soil.pdf) and
  [permeable reactive barriers](https://19january2021snapshot.epa.gov/sites/static/files/2015-04/documents/a_citizens_guide_to_permeable_reactive_barriers.pdf).
- **US Geological Survey**, ["What is groundwater?"](https://www.usgs.gov/faqs/what-groundwater): 7 to 60 cm a day [S, summary: the page could not be opened].
- **National Health and Medical Research Council**, Australian Drinking Water Guidelines,
  ["Nitrate and nitrite"](https://guidelines.nhmrc.gov.au/australian-drinking-water-guidelines/part-5/physical-chemical-characteristics/nitrate-and-nitrite).
- **US Chemical Safety Board**, ["West Fertilizer Explosion and Fire"](https://www.csb.gov/west-fertilizer-explosion-and-fire-/), final report 28 Jan 2016 (its page read, not the report).
- **In our own records**: lime for nitrogen (Limestone Coast Landscape Board, 2021) and nutrients in grain (Summit Fertilizers), both in [soil rules](farming-soil.md#sources).
- **Code read** on 3 Dec 2026: Dubs Bad Hygiene's 1.7 build (Dubwise); RimWorld 1.7's `PollutionGrid`, `CompPollutionPump`, `WaterBody` and `SurfaceTile`.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): a culture, a key or a pattern given at the end of a joint project (DL75) would be built in slice `rw-s6`.

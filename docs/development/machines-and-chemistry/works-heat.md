# Steam and heat for a works: the design of slices hm-s1 and hm-s11 (30 Dec 2026)

**Status (31 Dec 2026):** all built but HM133's inside. The ledger, its givers and takers, the works boiler, the valve and the radiator (hm-s1.1 to
hm-s1.4) in D'thorga Framework 0.1027.0 and Chemistry 0.35.0, and coal (hm-s1.6) in Chemistry 0.36.0 ([as built](#as-built)). The cooling tower (hm-s1.5)
and the powerhouse (hm-s11) in Framework 0.1040.0 and Chemistry 0.40.0 ([as built](#the-powerhouse-and-the-cooling-tower-as-built)).
**Waits on:** nothing. HM133's walk-in inside is a slice of its own, for a wish.

**What this is:** the full design of "Steam and heat as a ledger" and "The powerhouse" in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM15 to HM20, HM27 and HM28 there). The
owner chose it as the unit worked out next [O, card `hm-next-unit`: "Steam and heat as a ledger"].

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic from such a figure.

## Read this first

- **Heat is a ledger, never a flow** [A, keeping the owner's "Keep it: no rate" for pipes, 17 Dec 2026]. One sum for each
  steam net at each look, as a power net is one sum. No pressure, no flow along a pipe, nothing held in a pipe.
- **Three grades, a pipe for each** [O, cards `hm-steam-grades`: "Three: high steam, low steam, warm water", and by card in this
  session: "A pipe for each grade", against the agent's lean of one main]. **Heat passes only down the grades** [C: the second law].
- **"Fuel oil" is not a good of ours** [code]: asphalt stands for it and exists only with Rimefeller, as does bottled gas. So the
  boiler burns any fuel our fuel model knows, and wood and chemfuel serve every player (HM116).
- **A steam boiler already exists, and this is not it** [code]: the locomotives' boiler models pressure, water in the glass
  and a fusible plug, for vehicles (`archive/vehicle-steam-design.md`). The works boiler is a plant with no pressure model, and
  cannot explode [A]. They share a word and nothing else; ours is named **works boiler** everywhere.
- **The powerhouse is a plain building** [O, by card in this session: "Plain building, inside later"], since walk-in halls need
  Vehicle Framework and every Chemistry unit must work with no other mod.
- **No Chemistry plant gives heat away today, and none sheds load** [code]. The ammonia converter's spare heat goes to the
  outside or the room; only the heated asphalt line takes a share of what a machine loses.

## How heat stands today

| What | As built [code] |
| --- | --- |
| A plant's heat | Each vessel that is not a store holds one temperature, with its wall's heat and its contents'. `Wall` devices leak it; a `Heater`, a `Burner` or a `Chiller` moves it |
| What a plant loses | One figure for the building, `LostWatts`, with no grade. It warms the room at 9 of the game's heat units a second for each 700 W |
| The one sharing of heat | The heated asphalt line takes 30% of what each machine joined to it loses through its walls, and its cable draws only the rest. The room gets that much less |
| A second heat scale | Computers give 0.0105 heat units a watt (`computers-kit.md` MH1); the plants' 9 for 700 W is about 0.0129. **The ledger counts kilowatts, and uses the plants' scale wherever heat reaches a room** [A] |
| Shedding | By the machines' model, all or nothing, by a rank fixed in the Def; only the radio mod's computers use it |

## The ledger (hm-s1.1; HM100 to HM109)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM100 | **Three grades, each with a temperature** [A]: high steam 250 °C, low steam 130 °C, warm water 60 °C. Named values in XML. A real acid plant raises steam at 400 °C [S]; ours are set lower so the plants we have can give | **Lets** a hot unit pay for a cooler one. **Changes** where units stand | None |
| HM101 | **A pipe for each grade** [O], with its under-floor kind and its valve, as each gas and liquid has. Every cell under a unit joins, and no port has a place (the pipes rule in `src/AGENTS.md`) | **Lets** the works be read from its pipes: three colours, hot to warm | None |
| HM102 | **A new device kind, `Main`**, beside `Wall` and `Heater`: it joins one vessel to one grade's pipe. Where the vessel is hotter than the grade it **gives**, where cooler it **takes**, by a rating in kilowatts for each kelvin of difference, as a `Wall` has | **Lets** any plant join by data alone: no new class for each unit | None |
| HM103 | **Giving needs an approach** [A]: a vessel gives to a grade only while at least 20 K hotter than it, and takes only while cooler than the grade itself | **Stops** heat being passed up a grade, or between two things equally hot | None |
| HM104 | **One sum a net, a grade, a look.** What every giver offers, what every taker asks; each taker is granted its ask, or a share when there is not enough (HM107). What is granted leaves the givers' vessels and enters the takers'. Kept for a look in a table by net, saved nowhere, and worked out again from the plants | **Stops** a net being rebuilt to do the sum: it reads the plants on it, as the power-net ledger reads power comps [code, MS7] | None |
| HM105 | **Offered heat nobody takes stays where it was.** The giver's own cooler or wall sheds it to the air or the room as it does today. Nothing new is lost, and no unit is harmed by joining | **Stops** a unit running worse for being on a main | None |
| HM106 | **A pipe loses a little heat for each cell** [A]: a named figure for each grade, highest for high steam, lost to the room or the outside as the heated line's is | **Changes** a works' shape: compact pays, and a long main is steel and heat | None |
| HM107 | **When heat is short, takers are served by rank** [A]: each taker has a rank of 1 to 3 the player may change on its own pane (1 served last). Those going without say so on their own line, and one message and the machines' one alert say which and why | **Stops** a silent slow-down. **Noticed by** the alert the machines share [code, `Alert_PhobosPlantTrouble`] | Low: seen coming |
| HM108 | **Steam is water, and a net drinks a little** [A]: a net loses water in step with the heat it carries (a named share), made up at the boiler or the tower. The warm water grade is a closed loop and loses none | **Changes** water into a thing a works drinks | None |
| HM109 | **What it does to the room.** Heat a unit gives to the main is taken off what it loses to its room, as the asphalt line's share is [code] | **Lets** a main cool a hot plant room | None |

**Not modelled, and said so** [A]: pressure, condensate return as a pipe of its own, water hammer, and freezing. A main in a
frozen yard only loses more heat.

**Where the code lives** [A]: the plants' part of the Framework (`src/PhobosFramework.Plants`), which loads with Chemistry. The
computers' liquid loop (MH5) would be its second user, and the ledger moves to the core in the change that builds that
(`rules/libraries.md`).

## Who gives and who takes (hm-s1.2; HM110 to HM114)

| Row | Unit | Grade | State of the unit |
| --- | --- | --- | --- |
| HM110 | **The ammonia converter gives.** Its bed is held near 450 °C by a cooler that throws the reaction's heat to the air [code]; a `Main` beside that cooler sends it to high steam first | High | Built; gains the device and a port |
| HM111 | **The crude column gives** what its walls lose, about 5 kW at work [code]. The asphalt line's 30% share becomes the column's `Main`, and the line joins the ledger as a taker of low steam: this is the hub's HM20, and **the line's figures stay as built until this piece ships** | Low | Built, with Rimefeller |
| HM112 | **Takers that exist:** the heated asphalt line and the heated asphalt tank. Nothing built takes high steam yet, so until a taker is built the converter's heat reaches low steam only through a let-down valve or the turbine | Low | Built, with Rimefeller |
| HM113 | **Takers and givers still to be built** name their grade when they are: contact acid gives high (CH11); reboilers and the deep column's furnace take high (FD7); the kettle's jacket takes low (FC7); the pulp digester takes low (GZ26); the cell hall's caustic evaporator takes low ([the cell hall](cell-hall.md)); the blast furnace's gas feeds the boiler ([the blast furnace](blast-furnace.md)) | By unit | Designs |
| HM114 | **Others join by XML** | A unit of another author's joins with a `Main` device and a port, as a gas pipe is added in XML alone today [code] | A page in `docs/modding` when built |

## The works boiler, the let-down valve and the radiator (hm-s1.3, hm-s1.4; HM115 to HM122)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM115 | **The works boiler**, 4 x 3 [A]: a plant with a firebox and a drum. It makes high steam from fuel, at 85% of the fuel's heat [A]; the rest leaves by its flue | **Lets** a works start cold, and run when the givers are down. **Noticed by** the fuel store, and by its smoke on the map [code, BS11] | Low |
| HM116 | **Its fuels, by their energy** [A, as the generator hall burns "any fuel our fuel model knows", WR17]: wood and chemfuel for every player; piped asphalt and bottled gas with Rimefeller. It is **the first thing on the pipes that burns bottled gas** [code: the gas's own text says nothing burns it yet]. Wood gas and furnace gas join when their works are built | **Changes** bottled gas from a by-product into a fuel | None |
| HM117 | **It follows its net** [A]: the boiler fires only as hard as the net's takers ask beyond what the givers offer, never under three tenths while lit, as the hall burns by load [code]. Somebody lights it; it takes hours to raise steam [code, BS13] | **Stops** burning fuel to make steam nobody takes | None |
| HM118 | **The let-down valve**, 1 x 1: it joins two grades' pipes and lets spare heat of the higher serve the lower. With no valve, and no turbine, spare high steam serves no low taker | **Lets** one boiler serve all three grades. **Stops** heat passing down unseen: the player builds the step | None |
| HM119 | **What a valve wastes, a turbine earns** | The drop from high to low is the same heat either way; through the powerhouse's turbine (HM128) part of it becomes power first. So the valve is the cheap step and the turbine the good one | None |
| HM120 | **The radiator**, 1 x 1, on warm water: it warms its room through the game's own temperature system, as a heater does, taking only what the room needs | **Lets** waste heat warm bedrooms and a greenhouse. **Noticed by** every room it stands in | None |
| HM121 | **What each is built from**, by role [code, the parts bill rule]: the boiler from a drum, fire tubes, a burner and a feed pump; the valve and radiator from plain goods | **Lets** the boiler be a project, not a pile of steel [O, 19 Nov 2026] | None |
| HM122 | **Sold or not** (`rules/trade.md`): the boiler's parts each get a row in `config/trade-stock.json` when made. The boiler, valve and radiator are built in place and are not goods | None | None |

## The cooling tower (hm-s1.5; HM123 to HM127)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM123 | **A natural-draught tower, 9 x 9**, on warm water: it takes the heat nobody wants and gives it to the sky. No fan and no power: the warm air rises by itself [S]. **It takes spare heat only**, is served after everybody else and never wakes a fire [A]: as a plain taker it would have the boiler burn to heat the sky [code] | **Lets** a turbine condense and a works run in summer. **Stops** a condensing turbine with nowhere to shed | None |
| HM124 | **It drinks.** A wet tower loses about 1% of the water going round for each 10 °F it cools it [S, the United States Environmental Protection Agency]. By the heat it takes to boil water away, each kilowatt shed takes about 1.6 kg of water an hour, about 38 kg a day [mine, from 2,257 kJ a kilogram] | **Changes** water into the works' second fuel. **Noticed by** the well or the water net (Dubs Bad Hygiene's, where loaded, as the hydrogen cell's is [code]) | Low: it says when dry |
| HM125 | **Dry, it sheds nothing**: its line says so, the alert names it, and what relied on it slows as HM107 has it | **Stops** a silent loss | Low |
| HM126 | **It works less well when hot and damp outside** [A]: what it can shed falls as the outside air warms toward 60 °C, from the weather the map really has | **Noticed by** the season: honest data, no dice | None |
| HM127 | **Its plume** rises only while it sheds, and is seen from far (the hub's HM48, with hm-s12) | **Noticed by** the map; later by others' plans | None |

**Its picture** is the control trial of [picturing gargantuan things](huge-pictures.md) (HM90): one picture, inside every
limit, and the one made for the trial is the one shipped if the owner likes it.

## The powerhouse (hm-s11; HM128 to HM133)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM128 | **A turbine house, 8 x 5** [A]: a plant that takes high steam and gives power to the power net and low steam to the works. Of the heat it takes, 18% becomes power and the rest passes on as low steam [A, an authored figure near a real back-pressure set's] | **Lets** a works make power from its own waste heat. **Noticed by** the power net | Low |
| HM129 | **Condensing, by the player's choice**: a control sends its outlet to warm water and the tower, and 30% becomes power [A]. More power, and no low steam for the works | **Changes** a works' balance by one switch: steam for process, or power | None |
| HM130 | **A boiler house, 8 x 6** [A]: the works boiler at four times the size, for a works too large for one. The same plant model, with a taller stack | **Lets** the largest works be one firing floor | Low |
| HM131 | **Fuels** as HM116, and later furnace gas, which a blast furnace gives in plenty | **Changes** an off-gas from a thing flared into a thing piped | None |
| HM132 | **It joins the power net as a generator that follows steam, not demand**: its output is what its steam gives. It is counted by the power-net ledger as any generator is [code] | **Stops** nothing on the net; stored charge and shedding follow the shared rule unchanged | None |
| HM133 | **An inside, later, where Vehicle Framework is loaded** [O]: a walk-in inside for large repairs, as the generator halls have, in a slice of its own. **No reactor** [O, 15 Dec 2026] | None yet | None |

## As built

Framework 0.1027.0 and Chemistry 0.35.0, 30 Dec 2026. The machines' cost figures (ms-s6) were recorded by then, so its wait was met.

**The owner's choices, by card, 30 Dec 2026** [O]:

| Question | Answer |
| --- | --- |
| What a boiler's fire does while nobody asks | "The player chooses": banked, or steam up. This replaces HM117's "never under three tenths while lit", which now holds with steam up alone |
| How warm a radiator makes a room | "Make radiators generous": the room gets about three times the heat taken from the main. A radiator takes 0.544 kW for 21 of the game's heat units a second, where 1.633 kW would balance. It is the one place where heat is made from nothing, and it is authored |
| Who is served first, before the player says | "All alike" |
| The pictures | "Paid, now", and two more for US$0.80 at most. Picked: the boiler on the map, Try 2; its cutaway, Try 2; the valve and radiator, Try 1; its four parts, Try 1 |

**Where the rows left it open, or were changed** [A]:

- **Who has enough asks for nothing** (HM104). A taker that needs no heat now asks 0, but is told whether heat is there. So a satisfied tank lets the boiler's fire
  rest, and a cold tank still wakes it. An early build had every taker ask a little always, and the boiler then burned for ever.
- **A main can hold the asphalt line and tank at 110 °C** (HM111, HM112): low steam's 130 °C less the approach. Their cable draws only what the steam leaves short.
- **The converter and the column give a share of what their walls lose**, 40% and 30%, not the heat of the converter's bed cooler (HM110). The bed's own balance is
  untouched, so the converter runs as it did.
- **Water is drunk at the boiler alone** (HM108), 0.16 kg for each kilowatt-hour it gives. Warm water and waste heat drink none.
- **No message when heat is short** (HM107): the machine's own line says it, and after an hour the machines' one alert.
- **A pipe's loss** (HM106) is 0.08, 0.06 and 0.05 W for each cell and kelvin, high steam to warm water, and is drawn only while heat passes.
- **The boiler**: 24 kW of fuel gives about 20 kW. By the rule tests a cold drum takes three hours, a banked fire burns about 3 logs a day and gives again within
  the hour, and steam up burns about 26 logs a day. A drum too hot lets steam go. Without water it gives nothing and nothing is harmed.
- **Chemfuel reaches the boiler by hand only**: a pipe may bring another mix of its cuts. Coal came
  next, in Chemistry 0.36.0: [below](#coal-in-the-works-boiler-hm-s16-hm116).
- **A mended fault, older than this**: plants, heated pipes and heated stores warmed their rooms about 86 times too much, as a plant's second is not the game's.
  It is `CompPhobosPlant.GameSecond`.
- **The flow sheet** draws a heat main in its grade's colour, with the kilowatts of the last look.

**Known limits:** Dubs Bad Hygiene has a radiator of its own, for its own pipes:
the two never join.

**Pictures**: 18 pieces in 18 files with the turnaround's scaffold; 4.04 MiB packed, 16.1 MiB unpacked, 4.24 MiB held (`picture-budget`). The three pipes share one
atlas, tinted.

### Coal in the works boiler (hm-s1.6, HM116)

Framework 0.1029.0 and Chemistry 0.36.0, 30 Dec 2026, on the owner's word for the night: "Proceed as far as you can with what you have".
With D'thorga Industry loaded, **coal** is one more fuel: a bunker, a grate of its own and a choice, all added by a patch.

- **Its make-up is one substance, C7H6O2** [A]: 68.8 parts in 100 carbon, 26.2 oxygen and 5.0 hydrogen, and 26.6 MJ for a dry kilogram. The Victorian
  government gives its brown coal as 65 to 70, 25 to 30 and 4 to 5.5, and 26.6 MJ/kg on average, dry
  ([Resources Victoria](https://resources.vic.gov.au/geology-exploration/coal), read 30 Dec 2026). Its ash and sulphur are left out.
- **A piece counts by its heat, with its water's share taken off** [A]: a brown coal as 0.275 kg of dry coal (about 7 MJ), a briquette as 0.82 kg (about 21 MJ).
- **At full fire that is about 97 briquettes a day, or 290 brown coal**, beside 87 logs. A log stands for 1.5 kg of dry wood in every plant of ours, about
  24 MJ, far more than the fuel model gives a wood. **Coal keeps its real heat** [O, card `hm-coal-scale`, 31 Dec 2026: "Keep coal's real heat"].
- **Haulers bring only the chosen fuel**, for every plant: a hatch may name the control and option it serves. What was brought before stays.
- **A burner may have no rating until its fuel is chosen**, so that no other fuel's option need name it, whatever mod brings either.

### Town gas in both boilers (hm-s10.7, HM116 and HM131)

Chemistry 0.41.0, 31 Dec 2026. With D'thorga Industry loaded, **town gas** from a pit's gas works is one more fuel, by its own pipe: about 64 kg a day at full fire
in a works boiler, four times that in a boiler house. **Coal char** joins coal in the bunker, as 1.1 kg of dry coal a piece. The gas and its line are told in
[the open cut](../world/open-cut.md).

## The powerhouse and the cooling tower, as built

Framework 0.1040.0 and Chemistry 0.40.0, 31 Dec 2026: slices hm-s11 and hm-s1.5, HM123 to HM132. The go: "Yes, build all three in that order and buy the
picture".

**The owner's choices, by card, 31 Dec 2026** [O]: the tower's trial first; its map picture, Try 2, which was let past the near-copy check; "Six, cap
US$1.10" for the rest. Picked: the turbine and the boiler house on the map, Try 1 of each; the cutaways, turbine 1, boiler 1 and tower 1; the four parts, Try 1.

**What is the agent's, for the owner to revise** [A]:

- **18% and 30% are more than this steam could give.** A perfect engine between 250 °C and 130 °C turns 23% to work, and between 250 °C and 60 °C 36%; a real one
  gets about two thirds of that. The rows' shares are kept: they stand for a works' real high steam, near 400 °C.
- **Beside the game's own generators**: a boiler house flat out burns some 350 logs a day and gives about 24,000 W on warm water, for which wood-fired generators
  want about 530; on low steam about 14,400 W, which costs them about 320, and the heat is there to use besides. On chemfuel it wants about twice what the game's
  chemfuel generator does. It costs far more to build than either.
- **It turns warm before it turns**: its chest needs high steam's heat first. A turbine nobody takes from warms at its outlet, and its governor shuts the steam.
- **Served last, by a rank it begins with** (`heatRank`), which the player may change as on any machine. The power net counts it as a generator (HM132).
- **A tower takes spare heat alone** (`spare`, HM125): it asks after every other taker, takes only what is offered already, and wakes no fire. That includes
  what the converter and the column would have lost to the air, so **shut it** to keep that in the works.
- **Its shedding falls with a warm sky** by the sum of the room's heat model, not by damp air as a real tower's does. It does not freeze.
- **The boiler house is four works boilers in every figure**: heat, fuel, water, stores, fouling and parts.
- **No parts wear in the tower**, and nothing new sounds: the turbine and the tower borrow sounds that are ours already.
- **Left out:** the inside to walk in (HM133), and furnace gas until a furnace gives it (HM131). No reactor [O, 15 Dec 2026].

**Speed:** the look of 250 ticks as before, with one more pass for spare takers, and nothing between looks.

## The four questions, for the ledger as a whole

- **Lets:** build a works whose units feed each other heat, and make power and warmth from what was thrown away.
- **Stops:** nothing that works today. A unit on no main runs exactly as now.
- **Changes:** units stand together; an acid plant or a converter is worth building for its steam; water and fuel are planned for.
- **Who notices:** the power net, the water supply, the rooms radiators warm, the fuel store, the map (smoke and a plume), and
  through those, whoever watches the colony.

## Screens

No new window. Each joined unit's own pane gains a part named **Heat main**, with a line for each grade it touches: what it
offers or asks and what was granted, in kilowatts, with the grade's name and temperature beside its colour (lines 1 to 3 of the
seven for screens). One thing has one name: "high steam", "low steam", "warm water", "works boiler", on every pane and letter
(line 5). A unit on no main says "not joined to a heat main: lay a pipe beside it" (line 7). Lines 4 and 6 do not apply: there
are no steps and no keys. The whole works on one screen is hm-s2, which stays a sketch.

## Settings

**None is added** [A]. Nothing here puts people or things at risk beyond a slow-down that is said; the boiler has no pressure and
cannot burst. If a later design adds scalding or a burst main, it grades it then.

## Speed

One sum for each net and grade at each look of 250 ticks, reading the plants on the net; a net is found again only when a pipe
or a unit is built or removed, as our other pipes do [code]. A budget is set from ms-s6's figures and read with
`python scripts/perf.py sections`. **This is why hm-s1 came after ms-s6.**

## Checked against the other designs

| Record | How it meets this | What changed there, in this commit |
| --- | --- | --- |
| `archive/tank-farm.md` TF8 | Already says a works' heat ledger would take the line in as its first user | Nothing: the archive is not edited. HM111 is that |
| `mail-and-data/computers-kit.md` MH5 | The liquid loop is "the foot of a works' heat ledger" | Nothing; HM100's warm water is that foot, and the two heat scales are named above |
| `archive/vehicle-steam-design.md` | A boiler with pressure, for locomotives | Nothing: the difference is stated above, and the names kept apart |
| `archive/walk-in-machines.md` | Halls need Vehicle Framework since Framework 0.954.0 | Nothing: HM133 follows it |
| `chemistry.md` CH2, CH11, FD7 | No rate in pipes; acid gives steam; the deep column's furnace | CH2's rule is kept. No line changed: CH11 already points to the hub |
| `machine-systems.md` MS7, MS8 | The power-net ledger and shedding | Nothing: HM104 copies MS7's rule of never rebuilding a net; heat's ranks are the player's, which MS8's are not |
| The hub | Its "On the list" line said hm-s11 waited on a recording | Mended: nothing waits for one (the owner, 30 Dec 2026) |
| `config/designs/hm.json` | hm-s1 firm in five pieces, after ms-s6; hm-s11 firm, after hm-s1 | hm-s1.5 waits on hm-s15.5 by its `waits` words |

**Earlier owner choices kept:** no rate in pipes (17 Dec 2026); no reactor (15 Dec); leaks and fire need no setting (16 and
22 Dec), which nothing here touches. **Agent's lean not taken:** one steam main; the owner chose a pipe for each grade.

## Thought through ahead

- **Power cuts.** A main needs no power. A boiler's feed pump does [A]: with no power it holds its heat and makes no steam, and
  says so.
- **Strangers.** Works with our pipes and no other mod. Dubs Bad Hygiene's water is an optional tie for the tower and boiler.
- **Other games.** The ledger's rule holds no game: grades, givers, takers and ranks. A next game needs its own list of units.
- **The game changing.** No patch: plants, pipes and the room's heat through the game's own call.
- **Leaving a save.** Pipes and buildings vanish with the mod; plants fall back to shedding their own heat, which is what they
  do today.

## Sources

- **Cooling towers.** [Cooling tower](https://en.wikipedia.org/wiki/Cooling_tower), Wikipedia (natural draught). The 1% for
  each 10 °F is from the United States Environmental Protection Agency's
  [WaterSense at Work](https://19january2017snapshot.epa.gov/www3/watersense/commercial/docs/watersense_at_work/files/assets/basic-html/page195.html),
  read as a search summary; ASHRAE's handbook gives 1% for each 12.5 °F, so the sources differ.
- **Acid plant steam.** [Sulphuric acid production, a reference installation](https://www.umweltbundesamt.at/fileadmin/site/themen/industrie/sulphuric_acid_production-installation_1.pdf),
  Umweltbundesamt (Austria's environment agency).

The grades' temperatures, every efficiency and every size are authored for play. Neither source endorses our mods.

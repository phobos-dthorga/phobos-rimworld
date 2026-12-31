# The cell hall: the design of slice hm-s7 (30 Dec 2026)

**Status (1 Jan 2027):** **built, every piece:** salt and brine, the membrane hall in two sizes, its evaporator, chlorine's leaks, the absorber, the acid burner and the
chlorine store (Chemistry 0.49.0, Framework 0.1055.0; [as built](#as-built-the-membrane-hall-1-jan-2027)), and the mercury hall with people kept at a machine (Chemistry
0.50.0, Framework 0.1056.0; [as built](#as-built-the-mercury-hall-1-jan-2027)). **Waits on:** nothing; its tally waits for the ground model.

**What this is:** the full design of the cell hall in
[Huge machines and process machinery](huge-machines-and-process-machinery.md) (rows HM50 to HM61 and HM72 there). A hall of
cells parts brine by electricity into chlorine, caustic soda and hydrogen.

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic from such a figure.

## Read this first

- **Two kinds of cell** [O, card `hm-cell-kinds`: "Membrane and mercury"]: the membrane cell is the decent way, the mercury cell
  the cheap one. By the dealings rules the owner set for the fine chemicals: the decent route always exists and costs more.
- **Salt is ours, and another mod's where loaded** [O, card `hm-cell-salt`: "Our own brine and salt, and another mod's salt where
  loaded"]. The hall works for a player with no other mod.
- **Salt comes with the hall, not before it** [O, card `hm-salt-first`, 31 Dec 2026: "All of it with the hall"]: hm-s7.1 and hm-s7.2 reach
  players in the same version as the first hall, so no good lies about without a use.
- **Chlorine gets out as ammonia and the tanks do: always, with no setting** [O, by card in this session: "As ammonia and the
  tanks: always"]. Worn seals leak, a holed store vents, a neglected one can burst. This replaces the hub's HM56, which named a
  setting.
- **The mercury hall's two cards of 1 Jan 2027** [O]: "Mercury cells may be built" is "**On at first** (Recommended)"; and besides colonists, "**Slaves and prisoners now**", over the
  agent's lean of prisoners later: "I build a way to order a prisoner to a machine in this landing ... it would be used by the blast furnace too, to keep it lit through a siege".
- **The mercury hall harms its workers from its first day and keeps a tally for the ground** [O, by card in this session:
  "Harm to its workers now, a tally for the ground"], since the ground and water model (CH19 to CH34) is designed and not built.
- **Of the hall's substances only water and hydrogen exist today** [code]. Salt, brine, chlorine, caustic soda, hydrogen
  chloride, bleach and mercury are all new, and each figure of each comes through `substance-estimate`, never typed by hand.
- **The three products always come together**, wanted or not [S]. A hall with nowhere to send its chlorine stops.

- **Its goods have uses from the first day** [O, by card, 31 Dec 2026], all three offered. "**Bleach cleans**": cleaners use it where it is stocked, filth goes faster,
  and a hospital room cleaned with it stays sterile longer. "**Acid pickles steel**": hydrochloric acid takes the scale off billets before the forging press, for
  slightly more or better forgings. "**Chlorine makes water safe**": with Dubs Bad Hygiene, a little keeps a water supply from making people ill. **None is ever needed.**

## The chemistry

| What | Figure | From |
| --- | --- | --- |
| The reaction | 2 NaCl + 2 H2O → Cl2 + H2 + 2 NaOH: "two moles of sodium hydroxide per mole of chlorine" | [S] |
| For a tonne of chlorine | In: 1.65 t of salt, 0.51 t of water. Out: 1.13 t of caustic soda, 28 kg of hydrogen | [mine, from molar masses; both sides come to 2.16 t] |
| The charge it takes | Two electrons for each molecule of chlorine: about 756,000 ampere-hours a tonne | [mine, from Faraday's constant] |
| So the cells' own electricity | 0.756 MWh a tonne for each volt across a cell: about 2.3 MWh at 3 V | [mine] |
| All energy, by kind of cell | Membrane about 2.8 MWh a tonne of chlorine; mercury about 3.4 | [S, Royal Society of Chemistry] |
| In the plant model's own unit | Membrane 0.199 kWh for each mole of chlorine; mercury 0.241 | [mine, from the line above] |
| The membrane cell's caustic | About 30 to 32% strong, so selling strength needs an evaporator and steam | [S, a United States patent, read as a search summary] |
| The membrane's brine | Calcium and magnesium must be below about 20 to 50 parts in a thousand million, or they settle in the membrane and harm it. Soda ash and caustic throw them down first | [S, United States patents, read as search summaries] |
| The mercury cell's caustic | About 50% strong straight from the cell, with no evaporator | [C; the hub's source says "strong caustic with no evaporator"] |
| Mercury lost | Older cells: 100 to 200 g for each tonne of chlorine | [S, Royal Society of Chemistry] |
| Bleach | Cl2 + 2 NaOH → NaOCl + NaCl + H2O | [C] |
| Hydrochloric acid | H2 + Cl2 → 2 HCl, burnt together, then taken up in water | [C] |

## Salt and brine (hm-s7.2; HM140 to HM146)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM140 | **Salt, an item of ours**, and **brine**, a liquid on its own pipe | **Lets** every player feed a hall. **Changes** salt into a thing worth hauling by the tonne | None |
| HM141 | **Salt pans**, on a map with sea or a salt lake: shallow terrain the sun dries, raked by hand. They give by the weather the map really has: nothing in rain or frost, most in a hot dry season | **Lets** a coast make salt for nothing but work and ground. **Noticed by** the season: honest data, no dice | None |
| HM142 | **A brine well**, anywhere: slow and steady, a pump on a bore, as the plants' wells give water [code]. Its strength is a named value [A]: weak brine, which the saturator (HM144) brings up with salt | **Lets** an inland colony run a small hall. **Stops** nothing | None |
| HM143 | **Salt by trade**: a world good in the chemicals family, dug where world industry's geology already says "dry lake gives salt" [code, IN27] | **Lets** a large hall be fed by road. **Noticed by** the towns that sell it | None |
| HM144 | **The saturator and brine treatment**, one unit, 3 x 3 [A]: salt and water in, strong brine out; soda ash and a little of the hall's own caustic throw down the hardness [S], which leaves as a sludge | **Lets** a membrane live long. **Changes** soda ash, which we make already [code, `PhobosSodaAsh`], into a works' feed | None |
| HM145 | **Skipping treatment is allowed, and costs membranes**: hard brine is the membrane's dirt. It builds with use and is not cleaned away; the membrane is replaced [A] | **Lets** a put-off chore show as rising power for each tonne, then a failed membrane. **Noticed by** the hall's own line | Low: seen coming |
| HM146 | **Another mod's salt** is taken by the saturator wherever ours is, with `MayRequire`: Vanilla Cooking Expanded's first [code: the owner's game has it] | **Lets** a player who has salt not need a second one | None |

## The membrane hall (hm-s7.1, hm-s7.3; HM147 to HM157)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM147 | **Two sizes** [A], as the generator halls have: a cell room of 6 x 4 and a cell hall of 12 x 6. Not a bank for each few cells: each building is one look | **Lets** a small colony start, and a works go large | None |
| HM148 | **Their load** [A]: 6 kW and 18 kW at full current, on a hall of their own rectifier. The large generator hall gives 12 kW [code], so **the large hall wants more than one hall's power**: only the great VLF station's 30 kW is heavier among our steady loads [code] | **Changes** when a colony runs it. **Noticed by** every machine on the net | Low |
| HM149 | **What that makes, each day at full current** [mine, at 0.199 kWh a mole]: the cell room 51 kg of chlorine, 58 kg of caustic soda and 1.5 kg of hydrogen from 85 kg of salt; the hall three times each | **Stops** value from nothing: the balance is the engine's own, and an unbalanced reaction is a config error [code] | None |
| HM150 | **In the plant model** [code for the kinds]: stores for brine, chlorine, hydrogen and caustic liquor; one vessel for the cells, driven by a `Cell` device with its reaction and its outlets, as the hydrogen cell is. A full chlorine or caustic store holds the cells back | None new: one plant, one look | None |
| HM151 | **Current is a control**: off, a third, two thirds, full. Lower current costs less power for each mole, as the hydrogen cell's half setting does [code] | **Lets** the hall follow spare power | None |
| HM152 | **It turns itself down before a bank runs flat** [the shared rule on stored charge]: a third at a named share of the net's charge, off at a lower one, back by itself as charge recovers, each said on its line and in one message. **This needs shedding by steps**, which the machines' model lacks: it sheds all or nothing today [code]. The step is a small addition to that model, for every machine that sets its own draw. **Built ahead of the hall, for our chemistry machines** (hm-s7.7): [as built](#as-built-turning-down-before-flat-hm-s77-hm152) | **Stops** a flat bank and a dead colony. **Noticed by** the power alert | Low |
| HM153 | **Ports**: chlorine and hydrogen on gas pipes of their own (hydrogen's exists), brine and caustic liquor on liquid pipes. Every cell under the hall joins [code] | **Lets** hydrogen reach the ammonia converter beside the hydrogen cell's | None |
| HM154 | **What wears**: membranes (by use, faster on hard brine, HM145), the anode coating, the brine pumps, the rectifier. Each a part with its service, as the hydrogen cell's plates are [code] | **Lets** a hall be kept, and a neglected one cost more power | Low |
| HM155 | **What it is built from**, by role [code, the parts bill rule]: cell frames, membranes, a rectifier, busbars, brine pumps, a chlorine header. Intermediate parts [O, 19 Nov 2026]. `bills tree` is run before and after the bill is written | **Lets** the hall be a project | None |
| HM156 | **An evaporator**, as a fitting of the hall on low steam from [the heat main](works-heat.md): it brings the membrane's 32% liquor to 50%. Without it the hall gives weak liquor, which the pulp mill and the soap kettle take as it is | **Lets** the heat main earn its place here. **Changes** the hall's caustic from a feed into a good | None |
| HM157 | **Its radio noise** is judged by the four layers every machine goes through (`radio-machine-noise.md`) when its Def exists: a rectifier is the kind of thing that makes it. Nothing is claimed here | **Noticed by** the colony's own receivers | None |

## Chlorine, and where it goes (hm-s7.4; HM158 to HM167)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM158 | **Chlorine leaks, vents and can burst, always** [O]. Worn seals on the header leak slowly: seen, smelt and said first, with a mend job. A holed chlorine store vents; a neglected one can burst, by the tanks' own rule [code, `BreachSpec`] | **Stops** a hall beside bedrooms. **Noticed by** everyone downwind, the doctor, the alert | **High** [A]: it can kill several people at once. No setting, by the owner's word that a works which leaks is the game |
| HM159 | **It poisons as ammonia does, at its own strength**: one figure on the substance, by the rule liquid ammonia uses [code, `ToxicRelease`]. The figure comes from published exposure limits through `substance-estimate`'s sources, marked measured | **Lets** one rule serve both gases | With HM158 |
| HM160 | **It is heavy**, and lies in a room where hydrogen rises [C]. Whether our room gases can show that is read when planned; if not, it is a gas in the room as ammonia is, and this row says so | None new | None |
| HM161 | **The absorber**, 2 x 2: a tower of caustic liquor that takes chlorine from the vents and the header's relief, and so makes **bleach**. A real hall has one for safety [C]. With it standing and fed, a leak inside the hall is caught first | **Lets** a careful hall be a safe one, and gives bleach as a good. **Stops** nothing: a hall may stand without it | Lowers HM158 to moderate while it works [A] |
| HM162 | **The acid burner**, 2 x 2: hydrogen and chlorine burnt together, taken up in water as **hydrochloric acid** | **Lets** spare chlorine and hydrogen leave as one useful good. **Changes** a glut of chlorine from a stoppage into acid | Low |
| HM163 | **A chlorine store**: the cold sphere already stores oxygen or ammonia by choice [code]; chlorine becomes a third choice, as a liquid under its own cold | **Lets** a hall run ahead of its users | With HM158 |
| HM164 | **Filled goods**: chlorine in cylinders, caustic soda in drums, bleach and acid in carboys, each filled at the store by hand, as rocket kerosene is both piped and an item [code] | **Lets** the goods be carried, sold and used by benches with no pipe | None |
| HM165 | **Who takes each**: chlorine to the boron refining (FC62); caustic to the pulp mill (GZ26, beside its soda ash and lime route), the soap kettle (FP10) and brine treatment (HM144); hydrogen to the ammonia converter; bleach to laundry, the hospital and water (a tie to be written with those) ; acid to pickling steel for the press (hm-s8) | **Lets** one hall feed five works | None |
| HM166 | **The chlorate cell is beside it, not after it** [code, SP21]: it starts from brine, in an undivided cell. So it shares HM140 to HM146 and the hall's kind of plant, and needs none of the hall's chlorine. The hub's pointer said otherwise and is mended | **Lets** SP21 be built from this hall's brine works | None |
| HM167 | **Sold or not** (`rules/trade.md`): salt, chlorine, caustic soda, bleach, hydrochloric acid and mercury each get a row in `config/trade-stock.json` in the commit that makes them. Lean [A]: bulk goods traders for salt and caustic; chlorine, acid and mercury by our own chemicals trader only | **Noticed by** traders' stock | None |

## The mercury hall (hm-s7.5; HM168 to HM176)

By the dealings rules [O, FC36 to FC45]: the player's own order, its whole consequence shown before it is built, and a setting
of its own.

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM168 | **A second kind of hall, cheaper to build**: no membranes, no brine treatment, no evaporator. It makes 50% caustic straight from its cells [C] and takes more power, 0.241 kWh a mole against 0.199 [mine] | **Lets** a poor colony have chlorine now. **Changes** the choice into money against harm | See below |
| HM169 | **It needs mercury**, a new item: bought, by our chemicals trader and bulk traders [A]. A hall holds a stock of it, and what it loses must be topped up | **Stops** a mercury hall with no trade. **Noticed by** the traders | None |
| HM170 | **It loses mercury with every tonne**: 150 g for each tonne of chlorine [A, the middle of the sourced 100 to 200], more as its parts wear. Careful upkeep halves it; neglect doubles it [A] | **Lets** care matter. **Stops** a clean mercury hall | With HM171, HM173 |
| HM171 | **Its workers take mercury in** [O]: the cell room's air holds vapour. Whoever works or mends in the hall builds up a slow poisoning by time spent there: tremor first, then worse, through the health layer [code, `systems/health-layer.md`]. It fades slowly away from the hall. A mask of the right kind cuts it; an ordinary one does not [A] | **Stops** staffing it for ever with the same hands. **Noticed by** the doctor, and by the person | **Moderate** [A]: slow, seen coming, and curable by keeping away |
| HM172 | **A prisoner or a slave may be kept at it** [A, from the dealings rules' "Anyone may be ordered" and "A prisoner costs less", which the owner set for trials on people]: no colonist is harmed, and the person who is has no say. Known only by who really saw it [O, FC42] | Prisoners in the same landing [O, by card, 1 Jan 2027]. **Lets** cruelty win on cost. **Noticed by** those who see, and what they think of the colony | As HM171, to someone else |
| HM173 | **Every gram lost is kept in a tally** [O], by hall and by day, saved with the hall. Shown on its pane from the first day: "mercury lost to the ground" | **Lets** nothing be forgotten | None yet |
| HM174 | **When the ground model is built, the tally becomes the plume** [O]: metals move "hardly at all" and last "for ever" there [code, CH21, which names lead and spent catalyst; mercury joins that kind]. A hall that ran ten years starts its plume ten years deep | **Noticed by** wells, crops, animals, and by the next settlement down the river if it reaches one (CH34's kind of consequence, arriving slowly) | **Moderate** [A]: slow, shown from the day it is built |
| HM175 | **Its setting** [A, by the owner's card `fc-dark-settings`: "One each"]: **"Mercury cells may be built"**, on at first, since it only ever happens by the player's own order and its risk is moderate. Off, the mercury hall is not on the build menu | **Lets** a player leave the grim side out | **On at first** [O, by card, 1 Jan 2027] |
| HM176 | **Pulling it down leaves the ground as it is.** The tally stays with the map. Digging it out is the ground model's own cure (CH28) | **Stops** a cheap hall being a free one in the end | None |

## The four questions, for the hall as a whole

- **Lets:** make chlorine, caustic soda, hydrogen, bleach and hydrochloric acid at home, and so supply four designs that wait
  for them.
- **Stops:** making one product without the other two; running a hall with nowhere for its chlorine; a hall beside bedrooms.
- **Changes:** salt becomes a bulk feed, spare power becomes goods, and a colony chooses between a dear clean hall and a cheap
  poisonous one.
- **Who notices:** the power net, everyone downwind of a leak, the doctor, traders, the people who work a mercury hall, and
  in time the ground and whoever drinks from it.

## Screens

No new window. The hall's pane, as every plant has [code], with these parts named: **Cells** (current, power for each
kilogram, membrane or mercury state), **Brine**, **Chlorine**, **Caustic**, **Hydrogen**, and for a mercury hall **Mercury**
(stock, lost today, lost in all, in grams with the unit). A full store says which good holds the cells back, and the empty state
says "no brine: lay a brine pipe or fill the saturator" (lines 1, 3, 5 and 7 of the seven for screens). State is shown by a word
beside any colour (line 2). No steps, no keys.

## Settings

| Setting, as the window would show it [A] | What it does | Default | Why |
| --- | --- | --- | --- |
| Mercury cells may be built | Puts the mercury hall on the build menu | On | HM175 |

No setting for chlorine [O]. The owner is told of the setting in the reply that delivers it, as the repository's rule asks.

## Pictures

One cell drawn once and repeated in rows by the layout of
[picturing gargantuan things](huge-pictures.md) (HM82), with busbars as a stretched strip: paid art for one membrane cell, one
mercury cell, a rectifier, a header and the two small towers, two tries each. Its budget is stated by the budget tool (HM75)
before any is asked for. The hall does not wait for the trials: it is the layout's natural first user, so **hm-s7.3 comes after
hm-s15.3**.

**Made on 31 Dec 2026**, all under D'thorga Chemistry's `Phobos/Chemistry/`: `Things/CellHallParts` holds the two cells, rectifier, header and a busbar drawn by
script, with their places on the sheet in `assets/phobos-chemistry/layouts/CellHall.xml`. `Things/ChlorineAbsorber` and `Things/AcidBurner` are 2 by 2,
`Things/BrineSaturator` 3 by 3, and `Cutaways/CellHall` is the window's. The goods are under `Goods/`, the spare membrane is `Things/Parts/CellMembrane`.
Budget: [huge-pictures.md](huge-pictures.md).

## As built: the membrane hall (1 Jan 2027)

Chemistry 0.49.0 and Framework 0.1055.0, hm-s7.1 to s7.4. The rows above hold but for this. All of it is the agent's, for the owner to revise [A], but the three uses.

| Row | As built |
| --- | --- |
| HM141 | The pan is a building, 7 by 7, not terrain: people walk over it. About 20 kg on a hot clear day, twice what so small a pan gives [C] |
| HM142 | The brine well is a fitting of the saturator, the brine bore: 34 kg of salt a day. As a building of its own it would have been a pump that only feeds the one beside it |
| HM144 | Soda ash alone takes the hardness out, over 99 parts in 100. The hall's own caustic is not asked for |
| HM145 | On hard brine a membrane lasts 27 days in place of 89, by the engine's own sums. The hardness lies in the cells until the membranes are changed |
| HM149 | 152 kg of chlorine, 172 of caustic soda and 4.3 of hydrogen, by the tests, at 18 kW |
| HM154 | Five parts wear, and an adjustment drifts. The seals are the fifth: they are what leaks |
| HM156 | It asks 5.5 kW of low steam at full current, and has its own drum tank |
| HM157 | Judged at -62 dBm for the great hall and -68 for the room, a steady hiss: a little over a bank of power converters. Not measured |
| HM158 | Seals leak below two fifths, up to a tenth of a full receiver an hour. A hall below half its hit points vents faster. It does not burst: the receiver is small, and a blast would have been the ammonia sphere's rule for a tenth of the gas |
| HM160 | A poison gas on the map, as ammonia is. Weight is not shown |
| HM161 | The absorber needs power, against what "Power cuts" below says. Its leak store holds 50 kg while it stands |
| HM163 | The cold sphere's third choice: 10,280 kg, losing 0.028 % a day |
| HM165 | **Each good has a use from the first day** [O, by card, 31 Dec 2026: "Bleach cleans", "Acid pickles steel", "Chlorine makes water safe"]. None is ever needed |
| HM167 | Salt and caustic soda by towns, bulk caravans and bulk ships; chlorine, bleach and acid by the laboratory chemicals tag; membranes with the machine parts |

- **Not made yet**: a window picture for the saturator, the absorber and the burner, whose windows show their readings alone, and a sound for the cells, which borrow the hydrogen cell's.
- **The tests** are `CellHallTests.cs`: what each machine makes in a day, its strengths, the room as a third of the hall, both membranes' lives and a caught leak.

## As built: the mercury hall (1 Jan 2027)

Chemistry 0.50.0 and Framework 0.1056.0, hm-s7.5. The rows above hold but for this. The two cards of 1 Jan 2027 are the owner's; every figure is the agent's, for the owner to revise [A].

| Row | As built |
| --- | --- |
| HM168 | The Amortis HG-12, 8 by 5, one size: 84.7 kg of chlorine, 95.6 of caustic soda at half strength and 2.4 of hydrogen a day at 12 kW, by the tests. The caustic goes by pipe or straight into drums. Hard brine leaves with the spent water |
| HM169 | 40 kg to build it, and 2 kg about every hundred and sixty days in a hall kept as well as people keep one. Sold by towns, bulk caravans and bulk ships, not by the chemicals tag: the tag may leave a trader without any for years |
| HM170 | 75 g a tonne with its skimming and its covers whole, 300 with both gone; 150 at two thirds |
| HM171 | A hundredth an hour within two cells and in sight of the cells, a quarter of that while they stand warm; half a hundredth a day goes by itself. Stages at 0.2, 0.45 and 0.7; past 0.7 a tremor stays, which a healer mech serum mends. It does not kill |
| HM172 | **Any machine with hands' work takes it**: the blast furnace too, where a prisoner lights it and brings what it lacks. One person at a machine. No dice: a prisoner runs after an hour with no colonist within 30 cells, warned at half. Nobody has to walk them there |
| HM172 | **Who notices:** the prisoner (-5, a day); a colonist who sees a slave or prisoner at it with trembling hands (-4, two days; no psychopath); and their own faction, 15 goodwill once, only if that person gets home alive [O, FC42] |
| HM173 | By place, substance and quadrum, not by day: a hall of ten years keeps forty numbers. A hall that is destroyed, not taken down, leaves 10 kg at once |
| HM175 | Off, a hall that stands goes on |

- **Not made**: a colonist talking of it to visitors, a precept or an ideology's view of it, a window picture (its window shows its readings alone), and a sound of its own.
- **The tests** are `MercuryHallTests.cs`.

## As built: turning down before flat (hm-s7.7, HM152)

Framework 0.1029.0 and Chemistry 0.36.0, 30 Dec 2026, on the owner's word for the night: "Proceed as far as you can with what you have".
All of this is the agent's, for the owner to revise [A].

- **A machine goes down its own setting, a step at a time**: to half at four tenths of its power line's charge, off at a quarter, and back at a twentieth more
  while they charge. HM152 asked for a third; every machine built today has half.
- **It never goes further down while the batteries gain.** A bank just built, or drawn down by one night, stops nothing.
- **Five do it**: the hydrogen cell, the cryogenic air plant, the kerosene still, the urea works (to idle, then off) and the crude column. The ammonia converter
  must not go cold, and the kiln, the leaching tank and the boiler draw too little.
- **Each has a switch, "Turn down on low batteries", which starts on**, for machines in saves too. It is no mod setting: it belongs to the machine.
- **The player's choice is never changed.** The window marks the setting it works at. The line, one message for each step in six hours at most, the log, the book and the
  works sheet say why. Switched off by hand, off the power line or shut for its turnaround, it says nothing of the batteries.
- **The rule is the machines' own** (`ChargeReserveRule`, one sum of a line's batteries); `PlantEaseRule` adds the steps. A plant names them in `easesTo`.

## Checked against the other designs

| Record | How it meets this | What changed there, in this commit |
| --- | --- | --- |
| `chemistry.md` CH17, CH21, CH34 | Leaks; the five kinds in the ground; pouring into the river "no setting" | CH21 gains a line: mercury from a mercury hall joins the metals kind (HM174). CH34 is not changed: it is an order given once, and HM175 is a setting for building a thing, so the two do not meet |
| `chemistry-fine-chemicals.md` FC62 | Needs chlorine; "does not wait" for the hall | Nothing: fc-s20 still gains no `after`. FC62 also needs carbon, which [the blast furnace's](blast-furnace.md) charcoal gives |
| `archive/strategic-submarine-plant.md` SP21, `outstanding-work.md` LB102 | The chlorate cell starts from brine | LB102 gains a pointer to HM166 and the brine works. The archive is not edited |
| `mail-and-data/colony-gazette.md` GZ26 | Makes caustic from soda ash and slaked lime already | Nothing: that route stays as the way with no hall; HM165 says so |
| `farming/farming-production.md` FP10 | Soap from potash lye; caustic is a pointer | Nothing |
| `machine-systems.md` MS8 | Shedding is all or nothing | Done: chemistry machines go down by steps (hm-s7.7); MS8 says so |
| `ventilation-and-hydrogen.md` | No row covers chlorine | Nothing: put off by the owner. HM160 notes what it would add |
| `world/world-industry.md` IN27 | Dry lakes give salt | Nothing: HM143 uses it as built |
| The hub | HM56's setting; HM57's chlorate pointer | Both mended; the "out of date below" line is taken out |
| `config/designs/hm.json` | hm-s7 firm in six pieces | HM72 moves from hm-s13 to hm-s7.5; hm-s13 keeps HM71 and HM74 |

**Earlier owner choices kept:** leaks and fire need no setting (16 and 22 Dec 2026); a setting for each dark act (24 Dec);
intermediate parts over raw cost (19 Nov); other mods' buildings stay off the machine model (23 Dec).

## Thought through ahead

- **Speed.** One plant, one look, whatever its size. The mercury tally is one number a hall.
- **Power cuts.** HM152. A hall with no power holds its brine and its chlorine; its absorber needs none.
- **Strangers.** Works with no other mod. Vanilla Cooking Expanded's salt and Dubs Bad Hygiene's water are optional ties.
- **Other games.** The balance, the two kinds of cell and the tally hold no game; a next game needs its own units.
- **The game changing.** No patch. Poisoning uses the path ammonia uses today.
- **Leaving a save.** Buildings and goods go with the mod; a tally goes with them, so removing the mod removes a debt. Said in
  the README when built.

## Sources

- [Chloralkali process](https://en.wikipedia.org/wiki/Chloralkali_process), Wikipedia (the balance).
- ["Greener chlorine"](https://edu.rsc.org/feature/greener-chlorine/2020160.article), Royal Society of Chemistry (energy by
  kind of cell; mercury lost).
- [Best Available Techniques reference document for the production of chlor-alkali, 2014](https://en.prtr-es.miteco.gob.es/Data/images/BREF_Chlor_alkali_2014.pdf),
  European Commission, on a Spanish government host (membrane cells as the best technique).
- United States patents on membrane cell brine, read as search summaries and not in full:
  [5,028,302, "Purification of chlor-alkali membrane cell brine"](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/5028302)
  and [4,459,188, "Brine systems for chlor-alkali membrane cells"](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/4459188)
  (hardness limits, soda ash and caustic treatment), and
  [10,847,825, "Chloralkali process"](https://image-ppubs.uspto.gov/dirsearch-public/print/downloadPdf/10847825) (30 to 32%
  liquor). A patent says what its authors claim, not what every plant does.

Every size, load and rate of loss in the game is authored for play. None of these sources endorses our mods.

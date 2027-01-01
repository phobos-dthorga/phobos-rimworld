# From a pilot plant to a world works: the design of slice hm-s9 (30 Dec 2026)

**Status (2 Jan 2027):** rows HM440 to HM469, slice hm-s9, **all built**: a plant's book holds hands, dirt and wear (hm-s9.4); a roll of plans drawn from it, with the window that reads it
(hm-s9.1, D'thorga Industry 0.30.0); and the works, built and run by its plans (hm-s9.2 and hm-s9.3, 0.31.0). **Left:** a mark of its own on the world map, goods that come
by pipe (card `hm9-piped-feeds`), and a belt from a pit into it.

**What this is:** the full design of "Scale-up as play" in
[Huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md) (rows HM37 to HM40 there).

**The marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[S]** a
named source, in [Sources](#sources); **[code]** read in our code, Defs or records on 30 Dec 2026; **[C]** general knowledge,
unsourced; **[mine]** the agent's arithmetic.

## Read this first

- **Any size at once, and the heat penalty counts** [O, by card, against the agent's lean of ten times a step].
- **It runs on the pilot's average over its last working year** [O, card `hm-pilot-figures`].
- **No plant keeps such a figure today** [code]: readings last 48 hours. The book of the works (HM330) is what this copies.
- **A works that floods the market lowers its own price, already** [code, `ColonyTradeBook`, Framework 0.937.0]: what the colony brings a
  town counts as had there, by family, and moves its price as low as 0.8. So size has a natural end, with nothing new to build.
- **It is one of your own halls** (wi-s5, [designed in full](world-industry.md#your-halls-in-full-wi-s5-in55-to-in74-1-jan-2027) on 1 Jan 2027). HM454's asks are met there: a
  ledger filled from plans (IN56), a size (IN55), and not among the 40 (IN58).

## The pilot (hm-s9.1; HM440 to HM444)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM440 | **Any plant of ours may be a pilot.** After a whole working year its pane offers **Draw up the plans** | **Lets** a colony own a works too large for any map. **Changes** a home plant into a thing worth tuning before it is copied | None |
| HM441 | **A working year is four quadrums in the book in which it worked at least half the time** [A]. Fewer, and the button is greyed: "2 of 4 working quadrums" | **Stops** a copy of one lucky week | None |
| HM442 | **The plans are figures, set down once**: for each kilogram made, the feed, power, fuel, heat, water and hands; its stoppages as a share of the year; its dirt and wear. **The book holds all of these since Framework 0.1063.0** (hm-s9.4): hands by the hour, with the fetching counted in, dirt in runs between turnarounds, and wear in parts worn through. So a pilot's year is being written before the plans can be drawn. The plans are a thing, a roll of drawings, that can be kept, copied, given, sold or stolen | **Lets** a design be a good. **Noticed by** a town that would like it (HM445's price) | None |
| HM443 | **Later plans from the same pilot are later figures.** A works already built keeps the plans it was built from, and may be refitted to better ones in a turnaround | **Lets** tuning at home still pay, years after | None |
| HM444 | **The pilot may be taken down once its plans are drawn** | **Stops** a plant kept for a piece of paper | None |

**As built** (D'thorga Industry 0.30.0, 2 Jan 2027; every row here [A], for the owner to revise):

| Row | What | Why |
| --- | --- | --- |
| HM458 | **The working year is the latest four quadrums that count**, each with 180 hours or more at work, and its figures are averages over **every** hour of those four, standstills counted in. A quadrum under half stands aside and is not counted, good or bad | It is the owner's "average over its last working year", and a plant that stands for a week in each quadrum is copied so |
| HM459 | **A good is found through the plant's own hatches**: what its book calls a substance is the thing that hatch takes or gives, by its real amount in each. Water, and any gas of the air over a ten-thousandth part, cost nothing. Steam by pipe and heat from a main are counted as power, at 0.75 kWh a kilogram of steam, and power it makes is taken off | A works far away has no pipes to yours |
| HM460 | **A feed that no caravan could carry refuses the plans, with its reason**, and a product with no thing form is let off. So an ammonia converter, fed hydrogen by pipe, gives no plans, and has no button. Whether a group joined by pipes should be one pilot is a card, `hm9-piped-feeds` | Counting hydrogen as free would be a works that makes fertiliser from nothing |
| HM461 | **One roll a quadrum from each plant**, and it lies beside the plant at once. It is worth 130 silver, sold to whoever buys computing goods, and no trader has one | Plans are a good, and no living |
| HM462 | **Its first cost is the plant's stages or goods and every fitted upgrade**, by the six-tenths rule, with half as much cement as steel where the pilot had none | Its shell is a great works' |
| HM463 | **The window is one page of three parts, not three steps**: the year, the size with its cooling, and the market. From a caravan the market is asked where the caravan stands; at home it says to carry the plans there. Sizes go from 2 to 1,000 by round steps | Every figure moves with the slider, so all of them want to be in view at once |

## The works (hm-s9.2; HM445 to HM452)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM445 | **Size is a slider, in times the pilot**, from 2 up, as large as the player can pay for [O]. Beside it stand its feed a day, its power, its hands, its output, its cost, and what the towns in reach can use | **Lets** ambition be the player's own | None |
| HM446 | **Cost grows slower than size**: by the six-tenths rule, ten times the works costs about four times as much, not ten [S for the rule, mine for the sum: 10 to the power 0.6 is 3.98]. The exponent is the plant's own, 0.6 unless its Def says otherwise | **Lets** size pay, as it does in life | None |
| HM447 | **Heat is what size takes away.** A vessel's skin grows slower than its inside: heat made goes with the volume, heat shed with the surface [S]. For ten times the size there is a bit under half the skin for each litre [mine: 10 to the power of minus a third is 0.46] | **Changes** which works scale well | None |
| HM448 | **So a process that gives off heat runs hotter and yields less**: up to 4% less for each ten times in size, by how much heat its own reaction gives, read from its reaction [A for the 4]. **Extra cooling removes it**: coils, a tower and water, at about 15% more cost. One tick, with both sums shown | **Lets** a player choose. **Stops** a penalty nobody can see | None |
| HM449 | **A process that wants heat gains by size**, for the same reason: it loses less through its walls. Its fuel falls by up to 8% for each ten times [A] | **Lets** a kiln or a still be the best thing to build huge | None |
| HM450 | **No surprise on the day.** What the slider says is what the works does. Real plants have run away when scaled; ours has no such event [A] | **Stops** a year's work lost to a rule not shown | None |
| HM451 | **Built in stages** by caravans, as any place is, with its heavy parts by road (HM240) and its shell in cement | **Changes** the roads for a year. **Noticed by** the region, as a great work is | None |
| HM452 | **Its hands are real, and few**: they grow with size to the power 0.3 [A]. A works ten times the pilot wants twice the people | **Lets** the few be skilled | None |

## Running it (hm-s9.3; HM453 to HM457)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM453 | **One sum a day**: feed in, goods out, by its plans and what it really has. It never ticks and has no map | **Stops** a works costing the game its speed | None |
| HM454 | **What it asks of wi-s5**: a hall whose ledger is filled from plans, not from a kind; a size; its own place in the list. **It is not counted among the 40 places other factions may hold** [A], for the reason in [the open cut](open-cut.md#the-pit-hm-s101-hm370-to-hm375) | **Met** by IN55, IN56 and IN58 (1 Jan 2027) | None |
| HM455 | **It sells into towns by the colony's own trade book**, so its goods press its price down like any the colony brings. Past what the towns in reach use, the pane says "they cannot use more: price at its lowest" | **Stops** endless silver. The rule that returns stay under the vanilla economy's (IN38) is held by the replay, run with a works of fifty times before this ships | None |
| HM456 | **Asleep and awake are not two things here**: it has no map until visits are built (wi-s7), so nothing need be settled up | **Stops** a third way of resting. The hub's row said "asleep it is a ledger", which matched nothing built | None |
| HM457 | **Struck, starved or cut off, it stops and says which**, and starts again by itself. War shuts it, "not stolen" (IN39) | **Lets** a loss be mended | Low |

### As built (D'thorga Industry 0.31.0; 2 Jan 2027)

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| HM464 | **It is founded from the plans' own window**, opened from a caravan on empty land: the size shown is the size built. Only leave to build is paid at once; the first stage's goods are brought like the rest, since no caravan carries all of it. The roll is kept [A] | **Lets** one roll found many. **Stops** a stage paid for by a caravan that happens to carry it | None |
| HM465 | **Five stages**: the goods of walls and frames 35, 40, 15, 5 and 5 in a hundred, those of what stands inside 0, 10, 40, 35 and 15; each takes one person as long. Places and room only with the last. **Places are half as many again as it wants** [A] | **Lets** the less skilled make up for it in numbers | None |
| HM466 | **Work is counted in days of full work, never in silver.** Its crew does a share of a day, 1 at most, by the same skill curve as a hall's; power cuts it in the same way. A run is the shortest of 1 to 15 days in which every good comes out within 3% of whole pieces. The setting for how well halls pay does not touch it [A] | **Stops** a works making more than its pilot did | None |
| HM467 | **Wear**: components by its plans, used as they are worn. A whole quadrum's worth waiting stops it; caravans may bring two quadrums' worth, and a works that buys fetches its own [A] | **Changes** a works left alone | Low |
| HM468 | **A refit takes five days** and only newer plans of the same kind of plant; what it was built from stays as it was [A] | **Lets** tuning at home pay for years (HM443) | None |
| HM469 | **By-products over ten days' make are tipped** and the page says so; it has room for 15 days of feed and 20 of goods, 3 t at the least [A] | **Stops** slag nobody wants filling it | None |

**Replayed before it shipped** (HM455; `python scripts/economy-replay.py --set industry.own.halls=1 --set industry.own.times=50 --set industry.own.people=2 --set
industry.own.hired=2`, 90 quadrums of the newest save, 2 Jan 2027) [measured]:

| Two people and two hired hands | Sold a quadrum | Left a quadrum |
| --- | --- | --- |
| A hall | 5,377 silver | 370 |
| **The same fifty times over** | **5,377** | **665**, all of the gain in wages |
| Three such works | 6,371 | 797 |

**So size sells nothing more near one home**: the nine towns in reach take what they lack, and their shops hold so much silver. The world's own booms, trade and hard times did not move;
prices did by a thousandth. **What the replay cannot say**: it sells goods families made at a bench's worth. A plant whose feed costs little keeps more of the same sales, up to the 6,800 a
quadrum that those towns have in all.

## The four questions, for the whole

- **Lets:** prove a thing small, then own it huge.
- **Stops:** a far works being a figure somebody typed; a works too large to sell from.
- **Changes:** how carefully a home plant is run in the year before its plans are drawn.
- **Who notices:** the towns that buy, their prices, the roads, the power line, and whoever would like those plans.

## Screens

**Draw up the plans** was designed as one window of three steps (HM463 says how it was built): the book's year; the size and the cooling; the place and the first stage's goods. Seven
lines: named parts, **The pilot**, **The works**, **The market** (1); words beside colours (2); every figure with its unit and "a day" or "a
year" (3); each step keeps its answer in view and the last says it all, "Thirty times your ammonia works, with extra cooling: 2.4 t a day,
from 11 kW and 9 people, for 6,200 steel and 4,100 cement in five stages" (4); "pilot", "plans" and "works" are one name each (5); the
slider's keys are shown (6); with no pilot it says "run any plant for a working year first" (7).

## Settings

**None** [A]. It risks silver and time, both shown first.

## Pictures

The world map's mark for a works in three sizes, and the roll of plans as an item. Nothing large.

## Checked against the other designs

| Record | How it meets this | What changed there |
| --- | --- | --- |
| `world-industry.md` IN33 to IN39, wi-s5 | Your hall is a ledger; four ways to found; returns under the vanilla economy's | Nothing: it points to the hub's HM37 already. HM454 is what its design must leave room for |
| `living-economy.md`, `GoodsPriceRule` | Prices by family from 0.8 to 1.2 | Nothing |
| `places-that-sleep.md` | Rest and sleep are for maps | Nothing: HM456 |
| `running-a-works.md` HM330 | The book | Written together |
| `client-states-wars-diplomacy.md` | Plans sold or given to a client | Nothing: a good like any other |

## Thought through ahead

- **Plans stolen.** A caravan may take a town's seed (FC45, allowed by the owner); plans are the same kind of prize. Not built here.
- **Other mods' plants.** Only ours keep a book. Another author's plant on our engine keeps one too, with nothing to write.
- **Other games.** The six-tenths rule, the skin and the inside, and the slider hold no game.
- **The game changing.** No patch.
- **Leaving a save.** The works goes with the mod, as our other places do. **What it leaves is wi-s5's**: closed first, its people, goods and silver sent home.

## Sources

- **The scale rule.** Lecture notes, for example [Seoul National University's](https://ocw.snu.ac.kr/sites/default/files/NOTE/Lecture06_0.pdf), crediting Roger
  Williams Jr., 1947, which was **not read**.
- **Heat and size.** [Chemical reaction hazards and the risk of thermal runaway](https://cdn.shopify.com/s/files/1/0523/8705/files/Chemical_reaction_hazards_and_the_risk_of_thermal_runaway.pdf),
  a safety leaflet whose author was not checked, and [Scale-up of a batch reactor](https://demonstrations.wolfram.com/ScaleUpOfABatchReactor/), Wolfram
  Demonstrations. Read as search summaries.

Every share and price in the game is authored for play. None of these sources endorses our mods.

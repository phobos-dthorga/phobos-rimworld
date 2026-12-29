# Farm production: the mill, the press and our own crops (3 Dec 2026)

**Status (30 Dec 2026):** design only. **Designed:** a grain mill, oil press, feed mill, malting floor, sugar-beet mill, soap
kettle and windmill, our own crops, a standing order from a town, and a harvest supper (FP1 to FP17). Both cards are answered: the
mill comes first, with grain wheat, then soybean, lucerne, flax and sugar beet. **Waits on:** the owner's go for slice 1, and its
pictures.

**The owner's words** [O]:

- 21 Nov 2026: "I wish to implement my own crops anyway and at least for the ones which aren't typically/reasonably covered by other good, semi-popular mods."
- 21 Nov 2026: "I wish to implement a bit of a side-industry for this Agricultural mod. Just like FS25 :)" (Farming Simulator 25, GIANTS Software).
- 3 Dec 2026: "Do the design records for other new ground you suggested too!"

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[Defs]** from the Def tools on the owner's mod list, 3 Dec 2026;
**[code]** read in our code; **[S]** a source read for this record; **[S, summary]** read only as a search summary; **[C]** general knowledge, unsourced.

This is D'thorga Farming's next layer after [the machines](../systems/farming.md), beside [the soil rules](farming-soil.md) and [chemistry](../machines-and-chemistry/chemistry.md).

## Read this first

- **We make the step nobody makes**: from the silo to the kitchen. Grain becomes flour, seed becomes oil, and what is left becomes feed.
- **By weight, in bulk, all day**, straight from a bin or silo. No stacks of 75 carried to a bench.
- **Cooking stays with the cooking mods.** Ours feeds Vanilla Cooking, Vanilla Brewing and the Factory ovens where they are active.
- **Our own crops are ones nobody grows**: grain wheat that is really grain, soybeans, lucerne, flax, sugar beet.
- **Nothing is thrown away.** Bran, press cake and beet pulp feed animals, as they really do.
- **Never worth more than the work, power and building that went in.** A mill that prints silver would spoil the farm.

## What other mods cover already

The owner's list, 3 Dec 2026 [Defs].

| Step | Who has it | So we |
| --- | --- | --- |
| Baking, grilling, canning, cheese, condiments, sugar cane | Vanilla Cooking Expanded (updated 26 Nov 2026, 1.7) | Feed it. Its **wheat turns into flour as it is cut**, by its own story, so no combine of ours takes it |
| Beer, spirits, juice, coffee, tea | Vanilla Brewing Expanded and its Coffees and Teas | Feed it with malt, later |
| Ovens on a line, a cannery, a distillery, a mincer, a loom, a biofuel refinery, a fish farm | Vanilla Furniture Expanded - Factory, with our Factory Additions | Let its hoppers draw from ours |
| Paste | Vanilla Nutrient Paste Expanded | Nothing |
| **A mill, an oil press, a feed mill, a malting floor, a sugar-beet mill, soap** | **Nobody** | **Make these** |
| **Soybeans, lucerne, flax, sugar beet, lupins** | **Nobody** (Vanilla Plants Expanded and More Plants have about 40 others) | **Grow these** |

## Farming Simulator's lesson

GIANTS Software, introducing production chains in June 2021 [S]: wheat goes to the mill, flour to the bakery, and "then, you decide what they'll do with it". **Haul each step yourself, or let the buildings deliver, for a fee.
Run several products at once.** A basket of bread earns more than the wheat.

**What we take** [A]: one building, a list of products with a switch on each, a steady rate, and the choice at the end: **keep it, pass it on, or sell it**. **What we leave**: money
each month to keep a building open. Here it costs power, a miller's hour a day, and wear.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What it lets the player do** | Turn a harvest too big to eat into things people want, close to where it grew |
| **What it stops them doing** | Nothing |
| **How it changes the way they play** | What to sow is decided by what the mill, the animals and the neighbours need; a farm has a yard, not just fields |
| **Who else notices** | Cooks, animals, traders, towns that run short of flour, raiders who like a full store |

## How a production building works (FP1 to FP4)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Kind and cost | Risk |
| --- | --- | --- | --- | --- | --- |
| FP1 | **Bulk in, bulk out** | It draws from any field bin, silo or cart in reach, by weight, at so many kilograms an hour, and fills its own outlet: a bulk hold or sacks | **Lets** a 60-tonne silo become flour with no one carrying grain. **Changes** where the silo stands. **Noticed by** haulers, who are free | Our bulk holds and pouring, as they are; one look a rare tick for each building | None |
| FP2 | **What it makes, on switches** | Each product a line with its own switch, its share of time and "stop at so many". In plain words, what it needs and what it lacks | **Lets** a mill do wheat by day and feed by night | A tab; products are Defs, so a modder adds one in XML | None |
| FP3 | **The miller's round** | Once a day someone with Cooking or Plants [A] sets the stones, clears the dust, checks the belts. Skill sets how much of the grain comes out as the good part. Left alone it runs on, a little worse each day | **Lets** a colonist be the miller. **Changes** who gets up early. **Noticed by** their log and pride | One job a day for each building | None |
| FP4 | **Keep, pass on, or sell** | Keep it here; pour it on to the next building in reach; or **set it aside for a buyer**: a standing order from a town (FP15) or a [trader hailed by radio](../archive/radio-life-on-the-air.md) | **Lets** one farm be a chain. **Noticed by** towns, traders | The pour exists; the order is FP15 | None |

## The buildings

| # | Building | Takes | Gives | Real basis | Feeds |
| --- | --- | --- | --- | --- | --- |
| FP5 | **Grain mill** | Grain wheat, rice, corn, buckwheat | About **75% flour and 25% bran** [A] | White flour is commonly 70 to 78% of the wheat, and bran and germ go to stock feed (AEGIC and others) [S, summary] | Vanilla Cooking's flour where active, ours where not. Bran to FP7 |
| FP6 | **Oil press** | Canola, sunflower, soybean, flax | **Oil and press cake**. By press alone about a third of canola's weight as oil | Canola is 40 to 42% oil [S, summary]; an expeller leaves 7 to 10% of it in the meal, which is 33 to 40% protein [S: AEGIC] | Cooks; [chemistry](../machines-and-chemistry/chemistry.md) for soap and biodiesel; chemfuel. Cake to FP7 |
| FP7 | **Feed mill** | Bran, cake, pulp, hay, any grain | **Feed pellets**, plain or rich | Canola meal is sold as a dairy protein [S: AEGIC] | Animals. A rich feed gives a one-day gain: more milk, eggs or wool for more hunger (the idea LM9, from [Farm and Ranch](../archive/four-mods-study-2026-11-21.md)) |
| FP8 | **Malting floor** | Barley of ours | Malt, then beer that is worth more | Steeped, sprouted, dried [C] | Vanilla Brewing, the game's brewery |
| FP9 | **Sugar-beet mill** | Sugar beet | **Sugar, pulp, molasses** | A beet is about 20% sugar, 75% water and 5% pulp, and the pulp is animal feed (Wikipedia) [S] | Vanilla Cooking's sugar. Cold country gets a sugar crop |
| FP10 | **Soap kettle** | Oil or tallow, and potash lye | Soft soap, and glycerol for medicine or trade | Potash soap is soft; glycerol is left over (Wikipedia) [S]. **Our glass chain makes potash already** [code]; caustic soda and tallow of our own are sketched as HM57 and HM71 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md) | Dubs Bad Hygiene's washing; a small mood without it [A] |
| FP11 | **The windmill** | Wind | The mill's work, with no power at all | The game knows the wind; the [weather station](../world/weather-station.md) will say when it is coming | Tribes and quiet colonies (and [radio telescopes](../archive/radio-hydrogen-line.md), which love it) |

**Biodiesel** is [chemistry's](../machines-and-chemistry/chemistry.md#what-comes-after-recorded-later-slices) (CH15): 100 parts of fat with 16 to 20 of alcohol, half of it spare, give about 100 of fuel and 10 of glycerol, at 40 to 65 °C
in a few hours over potash or soda (Penn State) [S].

## Our own crops (FP12)

Chosen by one test [A]: **nobody on the list grows it, and it does something no crop here does.**

| Crop | What is new about it | Cut by | Goes to |
| --- | --- | --- | --- |
| **Grain wheat** | Wheat that is grain: our combine can take it, the mill can grind it. Vanilla Cooking's stays as it is, beside it, with a name of its own so nobody confuses the two | The combine, grain front | Mill; kept back as seed |
| **Soybean** | Oil **and** the richest feed, and a legume: it puts nitrogen back | The combine, grain front | Press, feed |
| **Lucerne** | Cut again and again from one sowing, the best hay, deep roots that **drink nitrate** from the ground ([chemistry's clean-up](../machines-and-chemistry/chemistry.md#putting-it-right-ch28-to-ch33)), and a legume | Mower and baler, which do not exist yet; by hand until then | Animals, feed |
| **Flax** | Two crops in one: oil from the seed, linen from the stem | The combine for seed; by hand for fibre | Press, loom |
| **Sugar beet** | Sugar in the cold | A root lifter, which does not exist yet; by hand until then | FP9 |
| **Barley for malt** | Grain, not flour | The combine | Malt, feed |

- **Legumes matter only under the [Realistic soil rules](farming-soil.md#realistic-sl4)**, which are a record still. Until then they are good crops and no more.
- **Each takes its place in our crop classes** by XML, as other mods' crops do [code].
- **Plants are pictures in the world**, three stages each: the largest art cost here. Start with **two: grain wheat and soybean**.
- **If another mod adds one of them**, ours can be switched off by itself [A].

## Around the yard

| # | Row | What it is | Lets · Stops · Changes · Who notices | Risk and setting |
| --- | --- | --- | --- | --- |
| FP13 | **Our own bread** | Without Vanilla Cooking, flour is no use. So one plain recipe: a loaf, made at any stove, that keeps for days and is better than a simple meal is dull | **Lets** the mill stand alone. **Stops** nothing. With Vanilla Cooking active it is not offered | None |
| FP14 | **The smell of it** | A mill or a bakery at work in the morning: a small good feeling for those who live near | **Lets** a farm be a nice place. **Noticed by** everyone downwind | None |
| FP15 | **A standing order** | A friendly town takes so many kilograms of flour, oil or feed a quadrum for a fair price and steady goodwill; carried by truck, parts allowed, as [contracts](../archive/vehicle-contracts.md) are now. Miss two and they look elsewhere | **Lets** a farm have customers. **Changes** a road into a route. **Noticed by** the town, its people, whoever waits on the road | Low: goodwill, told ahead |
| FP16 | **Flour dust** | Dust in the air of a closed mill burns at once. Vents, cleaning and no flames keep it safe | **Lets** care matter. **Changes** the mill's walls. **Noticed by** all, once | **High**: a building and a miller at once. Setting **Flour dust can explode**, **off** |
| FP17 | **Harvest supper** | When the last paddock is in, people sit down together, if the player likes | **Noticed by** everyone; a memory with the year on it | None |

## Balance

- **A chain adds a third, not three times** [A]: everything a tonne of grain becomes, added up, is worth about 25 to 40% more than the grain. Power, a building and an hour a day are paid from that.
- **The by-products are the point**: feed saved is hay not grown.
- **Selling stays bounded** by traders' silver and the road, as [the farm machines' record](farming-machines.md) worked out for crops.
- **The figures are set at the first build**, then checked by a table from the Defs themselves: no chain may beat the best crop by more than the share above.

## Cost to run

| Work | How often |
| --- | --- |
| A production building | One look a rare tick: what is in reach (kept until something is built or moved), one transfer by weight |
| Its tab | Only while open |
| A standing order | Once a day |
| Crops of ours | As any plant of the game |

**Saved:** what is inside, the switches, the orders. **Removal:** the buildings, goods and our crops go with the mod, as the machines do; empty them first.

## An order of slices (agent's default)

| Slice | Rows | Why |
| --- | --- | --- |
| **1. The mill** | FP1 to FP3, FP5, FP13; grain wheat | The whole idea with one building and one crop. Real art first |
| **2. The press and the feed** | FP4, FP6, FP7; soybean | Nothing wasted; animals join in |
| **3. Customers** | FP15, FP14, FP17 | The farm meets the neighbours |
| **4. Sweet and clean** | FP9, FP10, FP11; sugar beet, flax, lucerne | Sugar, soap, wind, and the best hay. Lucerne and beet are cut by hand until a mower and a root lifter exist |
| Later | FP8, FP16; barley; biodiesel with chemistry | Each on the owner's word |

**Before slice 1 is designed in detail**, the rows 272 to 293 of the [test list](../in-game-test-pass.md) (paddocks, the combine, the bins) want a first look in game: the mill drinks from the same holds.

## Cards for the owner

Answered by card on 3 Dec 2026. The agent's lean is first in each row.

| # | Question | Options | Answer |
| --- | --- | --- | --- |
| 1 | Which building first? | **Grain mill, with our own grain wheat** · Oil press, on the canola and sunflowers you have now (no new crop) · Feed mill, for the animals | **Grain mill, with grain wheat** (the lean) |
| 2 | Which of our own crops, after grain wheat? (several) | **Soybean** · Lucerne · Flax · Sugar beet | **All four** |

## Limits and unknowns

- **The AEGIC milling guide could not be opened again** for a full reading: its figures are from a search summary, to be read before a Def carries one.
- **Names of the buildings**: plain here. The family's naming (a brand word and a plain noun, as the Reaper and the Garner) is the owner's.
- **Malting's times and yields are unsourced.**
- **Whether Factory hoppers can draw from a bulk hold** without new code is not checked ([universal hoppers](../archive/universal-hoppers.md) says machines take from stacks).
- **Farming Simulator 25's own list of buildings** was seen only in players' guides; the developer's page read is for the game before it.

## Sources

- **GIANTS Software**, ["First look at production chains in Farming Simulator 22"](https://farming-simulator.com/newsArticle.php?news_id=233), 9 June 2021.
- **Australian Export Grains Innovation Centre** (AEGIC), ["Australian canola meal for dairy cattle"](https://australianoilseeds.com/wp-content/uploads/2024/04/AEGIC-Australian-canola-meal-for-dairy-cattle.pdf): residual oil and protein; and
  "Milling whole grain wheat flour: information for flour mills", Oct 2024 [S, summary].
- **Canola Council of Canada**, ["Processing canola"](https://canolacouncil.org/about-canola/processing/): pressing, and the expeller's richer meal.
- **Pennsylvania State University**, EGEE 439, ["The reaction of biodiesel: transesterification"](https://courses.ems.psu.edu/egee439/book/export/html/684).
- **Wikipedia** (secondary), [Sugar beet](https://en.wikipedia.org/wiki/Sugar_beet), [Soap](https://en.wikipedia.org/wiki/Soap).

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): wool grease, sugar and bran as feeds for the works. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (3 Dec 2026):** design only, for the owner to steer; each slice waits for the owner's word.

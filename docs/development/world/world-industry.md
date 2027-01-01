# World industry: halls, mines and towns that act for themselves (17 Dec 2026)

**Status (2 Jan 2027):** the first five slices are built. **Built:** goods families and deals, prices, stock and loads, towns
that act and their halls, places on the world map (wi-s1 to wi-s4), and [your own halls](#your-halls-in-full-wi-s5-in55-to-in74-1-jan-2027) (wi-s5): [on empty land](#a-hall-on-empty-land-as-built-in75-to-in82), [buying and selling](#buying-and-selling-as-built-in83-to-in87) and [in a town](#in-a-town-as-built-in88-to-in95). **Not built:** dealings (wi-s6) and
visits (wi-s7), sketches. **Waits on:** the owner's picks of the places' pictures.

**Where it came from:** the owner, 17 Dec 2026: "setting up manufacturing halls (and related) as a player-oriented initiative via the
world atlas and through NPCs doing it themselves when the economy is more in their favour", with "some kind of unified framework that
allows NPCs and their towns, cities, camps, waster areas, etc. to act upon their initiative and have other, third-party modders to hook
into in a genericized manner". Halls "specialize in the manufacture of either a certain (sub-)category of goods or a specific good
itself, based on given inputs from other towns, cities, waster areas, etc. or even nearby or local mines and farms in the world that
will trade back and forth". And: "One thing we have to be careful of though is the performance and therefore TPS/FPS." [O]

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]**
read in the game's code, our code or another mod's code on 17 Dec 2026; **[measured]** from a tool run over the owner's mod list or newest
save (PG3), with nothing attached to the game; **[sum]** worked out by hand; **[S]** a source says so ([sources](#sources)); **[gen]**
general knowledge, not checked.

It builds on [the living economy](living-economy.md) (EC rows), [the living region](living-region.md) (LR),
[client states](client-states-wars-diplomacy.md) (CS, TE), [farms on other tiles](../farming/farming-remote-farms.md) (RF) and
[faction attacks](faction-attacks.md) (FA).

## Read this first

- **Towns hardly trade today.** Only **4 of 469 towns** have any trade partner on record in the owner's world [measured]: the economy
  counts only the few road parties and ships near the colony. A chain of halls needs goods moving everywhere, so **most trade has to be
  worked out by sums, unseen**, and the parties on the roads become the part of it you can see (IN18, the owner's choice, with a setting for how far it reaches).
- **Odyssey's features are prizes, not the backbone.** In 590,492 tiles there are **36 "Mineral rich" tiles**, 23 ancient quarries and 20
  dry lakes; **18 of 470 towns** have a mineral-rich tile within 10 tiles [measured]. Junkyards (4,930) and high geothermal activity
  (5,444) are common: 9 towns in 10 have one within 10 tiles. **So ore must come from the base game's own ground, with or without the DLC.**
- **Planetsmith: ask the world, never the installed version** [O]. The owner's mod is up to date and their world still has none of its
  climate fields, because the world is older than 1.3.0 of 5 Dec 2026 ([below](#planetsmith-in-addition-to-any-dlc)).
- **The recipes already hold the design** [measured]. Sorting goods by their own categories places **3,034 of 3,171** in a family, and the
  recipes give both what each family needs and where its halls belong ([the trial](#what-the-recipes-say-measured)). Other mods' goods
  join by themselves.
- **Nothing is made from nothing.** A town makes 10 silver a person a quadrum; a colonist at a bench adds about **1,200** [sum]. A hall
  of 20 hired hands paid out at a colonist's rate would out-earn three ordinary towns. Every figure for pay starts from that (IN33).
- **Installing the mod must not move the economy.** Only a *change* from a town's usual supply counts, as a harvest does today (IN13).
- **It never sends a threat.** Not a raid, not its size, not its timing (`src/AGENTS.md`, the storyteller rule).
- **Gotcha: [SR]Realistic Ore Generation is dear to ask.** Its first answer for a tile walks the world's tile list twice [C]. Ask about
  one tile at a time, and keep the answer.

## The owner's answers (17 Dec 2026)

By question card, and while the plan was reviewed. [O]

| Question | Answer |
| --- | --- |
| Its own mod? | **Yes: D'thorga Industry**, with D'thorga Framework and Signals and Society as hard dependencies |
| Its description line | **"Manufacturing, trade and enterprise across a living world."** The owner's own words |
| Where other factions' halls are | **Inside towns, plus a few real places** |
| How your halls run | **A ledger first; visits to a real map later** |
| Where you may found one | **All four**: empty land, client states' towns, friendly towns, beside an existing outpost |
| How goods are divided | **About 20 families**; a hall works in one, or names one good in it |
| What towns may do by themselves | **All four**: build, grow and close halls; open mines, farms and camps; make deals; come to you with offers |
| The ground | Use each tile's features; work without the DLC; **Planetsmith as a soft dependency, in addition to any DLC** |

**The other eleven cards, answered the same day** (the twelfth is the description line above). [O] The options not taken are kept, so a
choice can be looked at again.

| Question | Answer | Not taken |
| --- | --- | --- |
| What is built first | **Watch only** | Goods and prices together; your own halls first |
| Towns far from you | **Trade by sums, everywhere**, and "Have this be a somewhat configurable setting for the player too" | Only near you; more real parties |
| How quickly towns act | **Ordinary**, about every two game years, and "Up to the player what they desire as a setting" | Slow, four years; busy, every year |
| Other factions' places on the map | **About 40**, and "Up to the player what they desire as a setting" | About 20; about 80 |
| What a friendly town keeps | **A share that follows your standing**, and "Can this be configurable via the Ledger?" Yes: IN35a | A fixed share; a yearly rent |
| Who works in your halls | **Your own people and hired hands**, and "Another setting for the Ledger?" Yes: IN34a | Only your own; only hired |
| Where ore comes from | **A smooth field from the world's seed**: the owner's yes to this exception to "honest data, not dice" | Only the rock types; only features |
| Whether you must survey | **Roughly known; a survey gives figures** | A survey for anything; all shown |
| Whether mines run out | **Yes, with a warning**; a mine lasts about 5 to 15 game years | They slow and never end; never |
| How much halls pollute | **Light** | Off; as the game's own machines |
| Whether smoke follows the wind | **Yes, by the best wind the world has** | Only with Planetsmith's; spread evenly |

**Why a new mod**, as "Fewer, broader mods" asks [A]: its art (halls, mines, mills, their world icons and later whole maps) is weight that a
radio player should not carry, and its audience is the player who wants a world economy. The owner chose it. **The parts every mod
can use stay out of it**:

| Part | Home |
| --- | --- |
| The initiative kit, the families' and deals' sums, the ground sheet | D'thorga Framework: game-free rules in `Rules/`, the rest in `WorldMap/` |
| Prices, traders' stock and trips by goods (EC8, EC9, EC12) | D'thorga Signals and Society, beside the living economy |
| Kinds of hall and place, your halls, their pages, letters and art | D'thorga Industry |

## What exists today [C]

| Piece | Where | What it gives |
| --- | --- | --- |
| Town output, trend, verdict, causes | `Rules/EconomyRule.cs`, `LivingEconomy.cs` | One silver figure a quadrum: people x (6 + 4 x harvest) + trade, less damage. **No goods** |
| Supply deals with the colony | `SupplyContracts.cs`, `Rules/SupplyContractRule.cs` | Towns ask for medicine, lime, fertiliser or fuel after a bad quadrum |
| Road parties and weekly runs | `GroundHabits.cs`, `GameComponent_PhobosGroundTraffic.cs` | Only between towns within 30 tiles of a home, trips up to 25 tiles, **chosen at random**, each counted as a flat 150 silver |
| Ships with holds | `Rules/CargoRule.cs`, `WorldMap/SeaCargo.cs` | Five kinds (food, raw, made, medicine, weapons), loaded from the port's own state, sent where the need is. **The model to follow** |
| Works built by a town | `ClientWorks.cs`, `PhobosClientWorkDef` | Labour by the town's people; a workshop adds 25 in 100 to its output. **Client towns only** |
| Towns buying for themselves | `TownSavings.Next` | Radios, from savings |
| Plans with a life | FA105 to FA112, slices 1 to 3 | Reasons, means, stages, a game-free planner. For attacks only |
| Places built in stages | `WorldMap/SiteBuild.cs` | What your own sites use |
| Land quality, territories, treaties | `LandQuality.cs`, `Territory.cs`, `Treaties.cs` | Good land, whose land it is, who may trade |
| Ground matched by name | `PowerGround` in `PowerStationDefs.cs` | A feature by defName, "so that one no mod has is nothing" |
| EC8, EC9, EC12 | - | **Built since**, with slice 2. This design needs all three |

**The owner's world** [measured, PG3]: 469 towns. Half make under 8,051 silver a quadrum (about 800 people); the smallest tenth under
1,358, the largest tenth over 35,308. 410 are in ordinary times, 48 in hard times and 11 booming.

## What the recipes say [measured]

A trial over the owner's whole mod list, from the Defs as the running game patched them (15 Dec 2026): 11,732 ThingDefs, 2,117 recipes.

**3,171 goods can be traded** (3,499 items and 1,299 buildings that pack up, less corpses and what nobody trades). Their own categories sort
**3,034 (95.7 in 100)**. The 137 left are mostly oddments, samples and relics. Two faults to mend in the real sort: `Manufactured` (147
goods) holds chemfuel beside components, and `PlantMatter` (hops, psychoid, smokeleaf) sits under raw resources, so it read as metal.

For goods with a recipe or a cost, the second column is what the inputs are, by worth. **The third is Weber's index**: the weight going in
over the weight coming out, the middle value for the family.

| Family in the trial | Goods with a recipe | Mostly needs | Weight in to out | So its halls belong |
| --- | --- | --- | --- | --- |
| Weapons | 336 | Metal 47, components 30 | 7.2 | By the metal |
| Body parts | 137 | Components 47, metal 27, parts 21 | 6.2 | By their suppliers; so light that distance hardly matters |
| Clothing | 198 | Fibre and leather 46, metal 23 | 5.4 | By the wool and hides |
| Drink and drugs | 116 | Neutroamine 22, other drugs 17, plants | 4.9 | By the crop |
| Armour | 163 | Metal 52, components 24, fibre 17 | 3.6 | By the metal |
| Furniture and art | 527 | Metal 64, timber 14, fibre 11 | 2.0 | By the metal and timber |
| Machines | 660 | Metal 58, components 25 | 1.9 | By the metal |
| Parts | 293 | Metal 40, components 22, chemfuel 12 | 1.4 | Either |
| Meals | 60 | Crops 48, other meals 18 | **0.24** | **By the people who eat them** |

That last row is the classic answer (bakeries and breweries stand in the town, smelters by the ore) and nobody told the game: it fell out of
its own weights. **Approximations:** a material the maker chooses was read as steel, wood, cloth, plain leather or granite; a few families had
under 10 recipes and are left out; game weights are the game's, not the world's.

**A recipe's work adds 5 to 35 in 100 of a good's worth**, by family. That is the honest size of what a hall adds (IN11).

## The four questions, for the whole

- **Lets**: you found a business, choose what it makes, feed it from places you can see, and profit by knowing the ground and the roads.
- **Stops**: a town making what it has no inputs for; a hall earning more than its work; buying steel cheaply beside a dead mine.
- **Changes**: where you settle, whom you stay friends with, which road you guard, and what a war three towns away costs you.
- **Who notices**: the towns that buy and sell, the gazette, the radio, the trade window, the Ledger, and factions weighing a war.

## Part A: the initiative kit (IN1 to IN8)

One way for any place to do something of its own accord. **An actor** (a town, camp, place or client state) looks at its choices; each
choice is a Def that says its **cause, means, cost, stages and end**.

```mermaid
flowchart LR
  F[Facts: shortage, surplus, savings, ground, war] --> S[Score each choice by a fixed sum]
  S --> B{Best one above its line?}
  B -- no --> W[Wait for next quadrum, reason kept]
  B -- yes --> P[Pay from savings]
  P --> T[Stages: survey, build, open]
  T --> R[Running: judged each quadrum]
  R -- lost money three quadrums --> C[Closes, reason told]
  T -- cause gone, war, hit --> X[Given up, reason told]
```

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| IN1 | **The kit**: actors, choices, stages and ends as Defs with a small worker class [A]. It takes the attack kit's shape (reason, means, stages, end) **so there is never a third planner**: what the two share moves into one rule when this is built | **Lets** any mod give towns something to do. **Noticed by** everything below | Nothing per tick | None |
| IN2 | **One look a quadrum**, each town on its own day, ten or so choices scored from facts already kept [A] | **Changes** a town from a figure into somebody | 4,690 scores a quadrum, about 13 an hour [sum] | None |
| IN3 | **No dice** [O, the shared rule]. The highest score wins; a tie falls by a seed from the world and the town | **Stops** a hall appearing for no reason | - | None |
| IN4 | **Paid from its own savings** (`TownSavings`), **one piece of work at a time** [A]; how often is the owner's "ordinary", a setting [O] | **Stops** a poor town building; a rich one takes turns | - | None |
| IN5 | **The reason is always kept and told**: "Bonna opened a tannery: hides to spare, and Evene short of leather two quadrums." **And why not**: "would build a mill; 340 silver short" | **Lets** you predict a town, and help or hinder it. **Noticed by** the town's card | One short line a town | None |
| IN6 | **It can never send a threat.** A choice Def has no way to ask for one, and a test holds it | **Stops** a second storyteller | - | None |
| IN7 | **First users**: halls (IN9), places (IN24), deals (IN16), offers (IN37). **Radios and client works move onto it later**, one at a time, with no change in behaviour [A] | **Stops** three separate ways of buying things | - | None |
| IN8 | **You can push**: a gift towards a work, a treaty that asks for one, a client told to build one (CS9 as it is) | **Lets** you shape a neighbour without owning it | On your order | None |

## Part B: goods and what towns make (IN9 to IN15)

**Twenty families** [O for the number, A for the list]: crops; animal goods; meals and preserves; drink, smoke and drugs; timber; stone and
brick; metals; fibre and leather; fuels; chemicals; components; parts; machines; furniture, art and books; clothing; armour; weapons and
ammunition; medicine; body parts; salvage and waste. **Each names one of the five kinds ships already use**, so prices and holds never get a
second grouping.

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| IN9 | **Halls in towns**: a tannery, mill, foundry, cannery, gunsmith. One family each, sometimes one good ("Bonna makes charge rifles"), level 1 to 3 | **Lets** a town be known for something. **Noticed by** its card, its traders' stock, its price | One short entry a hall | None |
| IN10 | **Families are Defs**, sorted once at start-up from each good's categories, its stuff and its recipes; a Def may claim a good by name, and a modder's extension wins over the sort | **Lets** every mod's goods take part with no patch | Once a start: about 3,200 goods and 2,100 recipes, to measure | None |
| IN11 | **What a town makes**: its present output **divided** among families by its size, its tech level, its ground and its halls. **A hall adds only the worth of its work**, and all a town's halls together at most the 25 in 100 a client's workshop gives today [A] | **Stops** silver from nothing | One sum a town a quadrum | None |
| IN12 | **What a town needs**: a basket by people and tech level, plus its halls' inputs **from the recipes table**. This is an input-output table, Wassily Leontief's tool [S], drawn from the game's own recipes | **Lets** a steel shortage reach the gunsmith, then the soldier | With IN11 | None |
| IN13 | **Only change counts**: each family's share met is set against that town's **usual** share, as a harvest is. The first quadrum sets the usual | **Stops** the whole world falling into recession the day the mod is added | - | Replayed before it ships |
| IN14 | **Bigger places make rarer goods**: villages grow and dig, towns work and sew, cities build components and body parts. Walter Christaller's central places [S], by our town kinds | **Changes** where you go for a bionic arm | - | None |
| IN15 | **Short of an input, a hall slows and says which**: "working at 60 in 100: no hides since the road was cut" | **Lets** you be the supplier who saves it | - | None |

## Part C: goods on the move (IN16 to IN23)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| IN16 | **Deals**: a town short of a family settles with the nearest towns that have it to spare, by price and carriage, for a year at a time | **Lets** a chain form: mine, foundry, gunsmith. **Noticed by** both towns | IN17's lists only, once a quadrum | None |
| IN17 | **Who can be a partner**: the 12 nearest not hostile, within 60 tiles [A]. **Measured:** at 25 tiles, today's trip length, 40 towns have nobody and the middle one 3; at 60 all have somebody and the middle one 14 | **Stops** every town weighing every other | About 110,000 distances when towns change [sum], then kept | None |
| IN18 | **Unseen trade by sums** [O]: deals far from you move as figures, **as far out as the player's setting says** ([settings](#settings-saves-and-removal-a)). **Near you, parties and ships carry them**: which trip sets out is the delivery longest due, in place of the random pick (this builds EC12) | **Stops** dice choosing the traffic. **Lets** you read the economy off your radar | No more parties than the setting allows now | None |
| IN19 | **A party carries real goods**: its family and worth in place of the flat 150 silver. Robbed, struck or lost, **that** shipment is missing at **that** hall | **Changes** what a raided caravan means: "the foundry at Evene goes cold" | One manifest a party, as ships have | None |
| IN20 | **Carriage by weight**: worth per kilogram decides how far a good travels; roads, rivers and harbours make it cheaper. A good road widens a market | **Changes** what a road is for. Ties to the roads office (CS9) | In IN16's sum | None |
| IN21 | **What breaks a deal**: war, an embargo treaty, a fallen or occupied town, a partner that failed twice. It is told once | **Lets** a war be felt by towns that are not in it | On the event | None |
| IN22 | **Shortage spreads a quadrum late and weaker at each step**, by the economy's own spill rule (EC4) | **Stops** the world falling over from one lost mine | With EC4 | None |
| IN23 | **Prices and stock follow** (EC8, EC9): dear where a family is short, cheap beside the hall that makes it. The 0.8 to 1.2 span the owner chose for EC8 holds [O] | **Lets** you trade on what you know | One look a row in the trade window | Low; EC8's setting |

## Part D: the ground decides (IN24 to IN32)

**A ground sheet** for a tile says what can be dug, grown, powered or salvaged there. [O, the owner's direction]

| Layer, each adding to the last | What it gives | Who has it |
| --- | --- | --- |
| **1. The base game** | Two or three rock types, hills, height, rivers, coast, caves, rain, warmth, swamp, biome | Everyone |
| **2. Odyssey** | 82 of the 87 tile features in the owner's game | Those with the DLC |
| **3. Planetsmith** | Dryness, drainage, wind, monsoon, seasons. **No ore** | Worlds made with 1.3.0 or later |
| **4. [SR]Realistic Ore Generation (Continued)** | Each tile's own shares of surface and deep ore | Those with the mod; not in the owner's list |

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| IN24 | **Mines, farms, mills and salvage yards** as real places on the world map, owned by a town, built in stages, **only on land its faction holds** (`Territory.HolderAt`) [A] | **Lets** you see, visit, buy from or cut off a source. **Noticed by** wars: a mine on a border is worth fighting over | Capped, 40 at first, a setting [O] | Low |
| IN25 | **Hills set how much** by the game's own ore figures (flat 4, small hills 8, large hills 11, mountains 15) [C]; **rock sets what**, by [real geology](#real-geology-where-it-fits) | **Lets** you read the land before you settle | One sum, when a tile is first asked | None |
| IN26 | **Which ore, from the world's seed** [O]: a smooth field, so neighbouring tiles share a metal and the world has ore country. **The exception's reason** under "honest data, not dice", which the owner accepted: the game holds no ore figure for a tile, and picks a mineral-rich tile's mineral in just this way [C]. It is drawn once by the seed and never rolls again | **Lets** there be a steel valley and a silver range | As above | None |
| IN27 | **Features by name in a Def**, as `PowerGround` does. No DLC or mod: simply nothing. Mineral rich, obsidian and quarry raise digging; junkyard, stockpile and warehouse feed salvage; geothermal gives power and sulphur; dry lake gives salt; fertile and headwater suit farms and mills; harbour cuts carriage | **Lets** a modder add a feature in XML | - | None |
| IN28 | **What you know** [O]: rock and hills are plain to see, and the map says "metal country"; which ore, and how much, needs a survey on foot, from the air or by a satellite picture | **Lets** a surveyor earn their keep. Ties to the satellite kit | On your order | None |
| IN29 | **Deposits run down** [O]: a mine has a size, about 5 to 15 game years of work, and slows as it goes deeper. **So a mining camp has an end, warned of a year ahead** | **Lets** there be a boom town and an empty one, each with a cause | One figure a mine | Low: told early |
| IN30 | **A founded mine saves what it digs**, by name | **Stops** a new ore mod from changing it: a mineral-rich tile's mineral depends on the list of ores [C] | One word a mine | None |
| IN31 | **Worldbuilder may replace a tile's rocks** [C], so we read the game's answer (`World.NaturalRockTypesIn`) and never keep our own copy of its sum | **Stops** us disagreeing with the map you land on | - | None |
| IN32 | **An abandoned mine or hall stays as a place to salvage** for a year [A] | **Lets** a dead industry be worth a trip | Within IN24's cap | None |

### Planetsmith, in addition to any DLC

[Planetsmith](https://steamcommunity.com/sharedfiles/filedetails/?id=3773634615) (aspctt), read by [its guide for modders](https://aspctt.github.io/planetsmith/),
its changelog and the installed 2.3.1. [S]

- **Ask `PlanetsmithClimateCache.IsValid` first**, from a game component's `FinalizeInit` or later. It is false, with the fields empty, on
  worlds not made by Planetsmith and on worlds made before 1.3.0 (5 Dec 2026).
- **The owner's world has none of it** [measured]: the save holds an axial tilt of 23.4 degrees and empty tables. **It loses nothing**: every
  figure falls back by itself.

| Figure | With Planetsmith's fields | Without, as in the owner's world |
| --- | --- | --- |
| Dryness: salt pans, drying, crops | `AridityIndex` | The tile's rain against its warmth |
| Water: mills, tanning, paper, dyeing | `FlowAccumulation` | Rivers, swamp and height |
| Wind: where smoke falls, windmills | `WindModel.PrevailingWind`, tile by tile | Our own `PrevailingWindRule`: trades, westerlies and polar easterlies by latitude [C] |
| Seasons: when a farm camp sends | `MonsoonStrength`, coldest and warmest season | The game's seasonal curve |
| Distance from the sea: carriage | `Continentality` | The coast |

- **The plan said wind had no fallback; that was wrong.** D'thorga Framework has had one since 0.528.0.
- **A made world's figures never change**, its author promises, so a hall founded on them stays sound. Taken out later, the fallbacks stand in.
- **Licence:** GPL 3 or later; its author asks mods built against it to use a compatible one. Ours is MIT. We read it by name, hold no
  reference to its assembly and copy nothing.

### Realistic Ore Generation

[The continued version](https://steamcommunity.com/sharedfiles/filedetails/?id=3277375546) (Shadowrabbit, kept up by Mlie;
[source](https://github.com/emipa606/SRRealisticOreGeneration), Apache 2.0), read in source. [C]

- `WorldOreDataGenerator.Instance.GetTileOreData(tile)` gives `surfaceDistribution` and `undergroundDistribution`, ore name to share.
  **Where it is present its shares win over IN26**, so the mine and the map you land on agree.
- **Each tile is drawn on its own**: neighbours share nothing but a richness field, so there is no ore country with it. Our page says so.
- **It has its own surveys and its own running-down.** Where present, IN28 and IN29 read those rather than keep a second set.
- **Dear to ask**: the richness figure checks the tile against the world's whole list, twice, the first time. One tile an hour at most [A].

### Real geology, where it fits

Each is a simplification for the game, from the source beside it.

| Ground | Gives | Source |
| --- | --- | --- |
| Limestone | Lime, cement | [Limestone](https://en.wikipedia.org/wiki/Limestone): "the main source of the material lime" |
| Marble | Building stone, and lime as limestone does [gen] | [Marble](https://en.wikipedia.org/wiki/Marble): "metamorphosed limestone" |
| Low, wet, sedimentary country | Coal, peat | [USGS, What is coal?](https://www.usgs.gov/faqs/what-coal): where "prehistoric forests and marshes existed" |
| Sandstone | Oil and gas wells, good water | [Sandstone](https://en.wikipedia.org/wiki/Sandstone): "valuable aquifers and petroleum reservoirs" |
| Granite | Tin and tungsten in the world; in the game, its dense metals | [Greisen](https://en.wikipedia.org/wiki/Greisen): the last fluids of granite concentrate "tin, tungsten" |
| Dry lake | Salt, borax | [Dry lake](https://en.wikipedia.org/wiki/Dry_lake): "sodium carbonate, borax, and other salts" |
| River below gold country | Placer gold | [Placer deposit](https://en.wikipedia.org/wiki/Placer_deposit): "formed in river or stream sediments" |
| High geothermal activity | Sulphur, steam power | [Fumarole](https://en.wikipedia.org/wiki/Fumarole): "surface deposits of sulfur-rich minerals" |

**The game has no coal, tin or lime of its own** [gen, to check against the mod list]: such goods are named only where an installed mod has
them, D'thorga Chemistry's lime among them. Otherwise the ground feeds the family (fuels, metals, chemicals), never a good that is not there.
**Iron ore, salt and charcoal would be such goods** once Chemistry's blast furnace and cell hall are built (designs, 30 Dec 2026: HM191 and HM184
in [the blast furnace](../machines-and-chemistry/blast-furnace.md), HM143 in [the cell hall](../machines-and-chemistry/cell-hall.md)); the towns'
mines keep their names and their steel (HM192). A mine of the player's own on a world tile is [the open cut's](open-cut.md) kind (HM375, which answers HM197).

### Why some halls stand at the mine

Alfred Weber's rule of 1909 [S]: above 1 on the weight index, work near the materials; below 1, near the buyer. **The Latrobe Valley in
Victoria is a fair picture of it**: brown coal low in heat "largely caused by a high water content", burned at stations beside the pits,
as Hazelwood was fed by the Morwell mine [S]. The wetter the coal, the less sense in hauling it. **That the water is why the stations
stand there is our inference**; the pages read say both things but not the link between them.

## Part E: your side (IN33 to IN41)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| IN33 | **Your hall is a ledger**: its family or good, inputs in store, hands, output, costs, shown by the quadrum with graphs [O, ledger first]. **What it pays** is worth out less worth in, carriage, wages and upkeep. A hall that runs as your own pilot plant ran is sketched as HM37 in [huge machines and process machinery](../machines-and-chemistry/huge-machines-and-process-machinery.md) | **Lets** you run an industry with no second map open | One sum a day a hall | Low |
| IN34 | **Who works there** [O: both kinds]. **Your own people** work at their real skill and speed, held as outposts hold theirs: they earn what they would at home, so **the gain is the place, not the pawn** (cheap inputs, no smoke, no room). **Hired hands** earn at the town's rate, inside IN11's limit | **Stops** the money loop at its root | - | Low |
| IN34a | **Set in the Ledger, hall by hall** [O that it is set there, A how]: own people only, hired hands only, or both, and how many hands to hire. Where both are allowed, your own people take the places first. A new hall starts at "both" | **Lets** you keep colonists home in a raid season, or close a hall to strangers. **Noticed by** the town, whose people gain or lose the wage | On your order | None |
| IN35 | **The four ways to found** [O]: **empty land** (by caravan, in stages: `SiteBuild`); **a client's town** (an order that travels, CS12); **a friendly town** (a lease and a share, IN35a); **beside an outpost** (Vanilla Outposts Expanded's people and stores next door) | **Changes** what a client or a friend is worth | On your order | Low |
| IN35a | **The town's share** [O]: your standing sets **the least it will take**, from about a third of the profit for a new friend to a tenth for an old ally. **In the Ledger you may offer more, hall by hall** [A], never less, and what is over the least comes back as goodwill, slowly. A loss is yours: the town takes a share of profit, and nothing in a bad quadrum | **Lets** you buy friendship with a good year. **Stops** the share being a free slider to nothing | One sum a quadrum a hall | Low: the goodwill is held under what a gift of that silver would buy |
| IN36 | **Refusals say why**, and the button stays in view, greyed [O, the shared rule]: "Evene's people will not work for you at -20 goodwill" | - | - | None |
| IN37 | **Towns come to you**: short of steel for a year at a good price; will you buy a share in our foundry; may we dig on your land. By letter that answers back, or by radio | **Lets** the world start the story | At most one a quadrum [A] | None |
| IN38 | **Returns stay under the vanilla economy's**, as MD18's rule asks. **Vanilla Outposts Expanded's farm (about 1,800 rice a year from two good growers) is the yardstick** | **Stops** colonists being idle for ever | Tuned by the replay | None |
| IN39 | **War takes it**: a hall in a town that turns hostile is **shut, not stolen**; peace returns it, a fallen town loses it [A] | **Changes** what a quarrel costs you | On the event | Moderate, seen coming; a setting, on |
| IN40 | **Raids on your halls**: rare, opening a map, **behind a setting that starts off**, as the owner chose for farms. Through the attack kit's one gate (FA110) | **Lets** a player who wants it defend one | The raid itself | High; **off** |
| IN41 | **You can break a neighbour's trade**: sell cheaply what their hall makes and it closes (IN1's end). **They know who did it** | **Lets** you win without a shot. **Noticed by** their goodwill | - | Low |

## Your halls, in full (wi-s5; IN55 to IN74, 1 Jan 2027)

Designed on 1 Jan 2027, nothing made. It fills in IN33 to IN36, IN38 and IN39, and leaves the room
[a works built from a pilot's plans](scale-up.md) asks for (HM454). **[code]** marks what was read in our code that day.

### What was found, and what it changes [code]

- **The open cut already is half of this.** A pit holds people on a world tile, feeds them from a larder, hires hands by the day from a purse, and does one
  sum a day. Its people part is lifted out and shared, never written twice.
- **Nothing of ours sells goods by itself for silver.** Only the power line to a town pays without a visit: it owes, and sends silver by pod. Selling is the new work here.
- **A price moves a quadrum late.** What a hall sells today does not lower today's price. So a hall needs a limit of its own on what it sells in a quadrum (IN64).
- **Towns are small beside a colony.** A town makes about 10 silver a person a quadrum, over twenty families. A hundred people need about 50 silver of
  one family [sum]. Ten hands working for themselves would make more than ten such towns lack. **What the towns can take is measured on a real
  save first, before any pay is set** (piece 1).
- **IN34 and IN38 cannot both hold as written.** People who "earn what they would at home" add about 80 silver a day each; the yardstick, two growers on an
  outpost's farm, comes to about 17 a day each [sum: 1,800 rice at 1.1 silver, over 60 days and two people]. **The owner chose** (card `wi5-pay`, 1 Jan 2027) [O]: "Modest, with a setting to raise it", so the figures of IN62 stand and a slider raises them. Not chosen: modest alone (the agent's lean); about 40 a day; about 80 a day, as at home.

### What the towns can take, measured

`python scripts/economy-replay.py` over the newest save, 2 Jan 2027: 90 quadrums, 469 towns, nine of them within 60 tiles of the home. For fifty years
the first 22 were run again (`economy-replay.py longer 50`). A shop's silver is counted as 950 a quadrum [A, from traders' 800 to 3,000 for 30 days]. [measured]

| What | A quadrum |
| --- | --- |
| What nine towns would take in all, each family looked at alone | 11,300 to 19,100 silver, most of it meals (5,500) and medicine (4,500 to 5,000) |
| The same once their shops' silver has run out | **About 6,800** |
| Families with no buyer near: stone, timber, chemicals, machines, furniture, armour, weapons | 0 |

| Your halls | Sold a quadrum | Left after goods and pay | A person a year (yardstick 990) |
| --- | --- | --- | --- |
| One, two people at skill 8 | 4,450 | 615 | **1,230** |
| The same, paid at 330% | 5,380 | 670 | 1,340 |
| One, four people and four hired | 5,380 | 370 | 370, busy a third of the time |
| Ten like it, fifty years | 6,830 | 460 | 46 |
| Ten like it at 330%, fifty years | 6,830 | 710 | 71 |

- **The towns are the limit, not the pay.** One hall with eight people already makes more than nine towns can pay for. So ten halls cannot become a silver
  mine, and **the setting for pay mostly means fewer people do the same work** (decision `wi5-pays-reach`).
- **A first small hall passes the yardstick by a quarter**, before the food its people eat. An outpost's figure has no food in it either. Left as it is [A].
- **Ten halls change no hard times in the world**: booms and recessions fall in the same quadrums with and without them.
- **Three things follow for the build** [A]. A hall makes until it has as many as you set, as a bench's bill does, so nothing piles up unsold. A hired hand
  is paid for the days there was work. Goods near towns do not want are for home, and the page says which those are.
- **Left out of it**: food, hostile towns, roads and rivers (carriage is counted overland, the dearest), and what one good is worth beside its family.

### The ledger

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| IN55 | **One hall, one entry**: what it makes, its size, its tile, how it was founded, its people, food and purse, its store in and out, and six quadrums of figures, as a plant's book keeps | **Lets** every hall be read the same way, wherever it stands | None |
| IN56 | **What it makes is a recipe of its own kind**: goods in, goods out, work, power, smoke. **From the kinds of hall towns build**, so another author's kind is yours to build too; **or from a pilot's plans** (HM442). The ledger never asks which | **Lets** scale-up be a door into this, not a second system | None |
| IN57 | **You choose the good**, out of the kind's family and only among those your colony could make: its research is done. A town's hall makes a family; yours makes helmets | **Stops** a hall as a way round research | None |
| IN58 | **No cap, and not among the 40** (HM454, and the open cut's rule): the 40 were asked of the owner for other factions' places. A hall is one sum a day and a mark on the map | **Stops** your own works being closed to make room for a stranger's mine | None |
| IN59 | **One sum a day**: food, pay, work, goods in, goods out, smoke. In that order, so nobody works unfed. Each hall has its own hour, so ten never fall together | **Stops** halls costing the game its speed | None |

### People and pay

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| IN60 | **The pit's way for both** [code]: your own settle there with a caravan, eat from the store, and are called out again; hired hands are a number, come from towns near by, and are paid each evening from the purse. Nobody of yours is ever lost by a sum | **Lets** one thing be learnt once | Low |
| IN61 | **A town sends four hands in all, not four to each of your places.** A pit and a hall share them, the nearer first [A]. Until 0.26.0 each pit counted for itself, and two pits could hire the same four. **Built**: `HandsRule`; as far off as each other, the older place comes first [A] | **Stops** a village sending a hundred. **Changes** the pit a little, told in its changelog | Low |
| IN62 | **A person adds worth, by skill**: 24 silver a day at skill 8, up to 34 at 20, 12 at none [A]. A hired hand adds 20 and is paid 15, for the days there was work. Worth out is worth in and that added, less carriage. Goods worth less than what they are made from take their recipe's own work, and lose by it | **Stops** the money loop: a hired hand leaves you about 5 a day | Low: [measured](#what-the-towns-can-take-measured) |

### Goods in, goods out

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| IN63 | **Three ways in**: what you bring, by caravan or a supply round; what your own pit sends by belt; and **Buy what it lacks**, from towns with some to spare, at their price and the carriage, from the purse. A tick, off at first [A] | **Lets** a hall run by itself, or wholly from your own ground. **Noticed by** the town that sells: it counts as taken there | Low |
| IN64 | **Three ways out**: keep it there; **fill what home lacks first**, for a caravan to fetch; **sell to towns**. A hall sells where it pays best after carriage, never more in a quadrum than that town lacks of the family, and never more than its shop's own silver | **Stops** endless silver: when they have enough, the hall has as many as you set and stops, and says so | Low |
| IN65 | **The silver lands in the hall's purse**, pays the hands and the goods bought, and what is over a mark you set goes to your credit union account, or is kept until you fetch it. No pod falls from nowhere [A] | **Lets** a hall feed itself. **Changes** what an account is worth | None |
| IN66 | **Every sale and purchase goes in the colony's own trade book**, the one way towns hear of it. A hall is **never also added** to what the town makes | **Stops** the same goods counting twice | None |

### The four ways to found

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| IN67 | **On empty land**: built in stages by a caravan, as a pit is. On land a faction holds it asks leave first, as a power line does, and a friend gives it for a fee paid once | **Changes** what land is worth owning | Low |
| IN68 | **In a client's town**: an order that travels. You send the goods, its people build and work it, and it keeps a tenth. It takes one of the town's own places for a hall, so a village holds one and a city three [code] | **Changes** what a client is for. **Noticed by** its people, who have the work | Low |
| IN69 | **In a friendly town**: the same, by agreement. Its least share runs from a third at goodwill 20 to a tenth at 100 [A, from IN35a]. Each hundredth you offer above that comes back as goodwill, half as much as a gift of that silver would buy | **Lets** a good year buy a friend | Low |
| IN70 | **Beside an outpost**: its people work there half their time, as they already do at a pit next door, and they eat their own food | **Lets** an idle outpost be useful | None |
| IN71 | **Taken down, it gives back half** of what it was built from, and everybody and everything in it. One in a town may be sold to the town, which then has a hall of its own | **Stops** a hall being a trap for silver | None |

### When it goes wrong

| Row | What | Lets, stops, changes, who notices | Risk |
| --- | --- | --- | --- |
| IN72 | **War shuts it, and nobody is taken.** In a town, or on a faction's land, that turns hostile: hired hands go home, your people leave as a caravan with food for the road, and the goods stay. Peace opens it again. A town that falls takes the hall with it | **Changes** what a quarrel costs. A setting, on [O] | Moderate, seen coming |
| IN73 | **It stops for one named reason at a time**: no food, no pay, no goods in, no room, nobody, no power, shut by war. It starts again by itself | **Lets** a loss be mended | None |
| IN74 | **Far off, you know what you last heard.** With no radio station or line that reaches it, its page says "as of 3 days ago", as a pit's does | **Changes** what a repeater is worth ([relays](../radio/radio-advice-and-relays.md)) | None |

**Nothing random happens to a hall** [A]. An accident, a strike or a thief at one is an ordinary incident for the storyteller, and none is designed here.

### Where it is set: the Ledger's page "Your halls"

One line a hall: what it makes, how it does, what it brought last quadrum. Chosen, it shows its figures and every choice in one place: who works there, hands
to hire, the good, buy or not, sell or keep, the town's share. **By the seven lines:** parts named **People**, **Goods in**, **Goods out**, **Silver** (1); a word beside
each colour (2); "18 a day", "340 silver last quadrum" (3); moving a figure shows the quadrum it would give before you press (4); "hall" and never "factory" or "plant"
(5); the list goes by the arrow keys (6); empty, it says the four ways to start one and which you could take today (7). The pit keeps its own window, and has a line here
that opens it.

### Saves, other mods and removal

- **Old saves gain it with nothing to convert.** The pit's people move into the shared helper under the keys they have.
- **D'thorga Industry holds the code**: two users of the helper, both its own. Paying into an account and asking a shop's silver need one public door each in Signals and Society.
- **Taken out of the game**, the uninstall step closes every hall first, and sends its people, goods and silver home.
- **A kind of hall whose mod is gone** shuts, "nobody knows how to make it any more", and keeps its goods and people to be fetched.

### Pieces, in order

**The owner's card `wi5-halls-go`, 1 Jan 2027** [O]: "All five pieces, then scale-up". Not chosen: on empty land first; also buying and selling (the agent's lean); not yet.

| Piece | What | Waits on |
| --- | --- | --- |
| wi-s5.1 | **Built** (D'thorga Industry 0.25.2). **What towns could take, measured** on a copy of a save's figures, and the rule with its tests: work, pay, buying, selling, shares. Then the replay runs fifty years of ten halls: what they bring stays under the yardstick | nothing |
| wi-s5.2 | **Built** (D'thorga Industry 0.26.0). **The people of a pit, shared**, and hands counted once for each town (IN60, IN61). Useful without the rest | nothing |
| wi-s5.3 | **Built** (D'thorga Industry 0.27.0). **A hall on empty land**: stages, the daily sum, the store, bring and fetch, the page (IN55 to IN59, IN62, IN63, IN67, IN70 to IN74). What was settled as it was built: [below](#a-hall-on-empty-land-as-built-in75-to-in82) | nothing |
| wi-s5.4 | **Built** (D'thorga Industry 0.28.0, Signals and Society 0.638.0). **Buying and selling**, and the silver's way home (IN63 to IN66). What was settled as it was built: [below](#buying-and-selling-as-built-in83-to-in87) | nothing |
| wi-s5.5 | **Built** (D'thorga Industry 0.29.0, Signals and Society 0.639.0). **In a town**: client, friend, share, sale to the town (IN68, IN69, IN71). What was settled as it was built: [below](#in-a-town-as-built-in88-to-in95) | nothing |

After wi-s5.3 the [scale-up](scale-up.md) slices can begin. **Pictures:** none paid for. **Settings:** the one IN39 already had, and how well halls pay (card `wi5-pay`).

### A hall on empty land, as built (IN75 to IN82)

The choices the design left open, settled by the agent on 2 Jan 2027 for the owner to revise [A]. How it plays: [the guide](../../player-guide/halls.md).

| Row | What | Why |
| --- | --- | --- |
| IN75 | **The kind is chosen at founding and kept; the good is changed at any time.** Work begun on the last good is lost | A hall that could turn into any other would make the kinds mean nothing |
| IN76 | **Three stages**: 150 wood and 50 steel; 250 wood, 300 steel and 4 components; 250 wood, 350 steel and 6 components. Six people work after the second, twelve after the third | Twice a pit's cost, and it earns before it is finished |
| IN77 | **Only people who live there, hired hands and an outpost next door make goods.** A camped caravan builds and carries | A caravan at a bench would be the home's own crafters with no home; a pit's digging asks for no bench |
| IN78 | **It uses the cheapest goods it has first, makes normal quality, and nothing spoils** | One sum a day cannot roll a quality for each piece. Cheapest first keeps dear cloth for home |
| IN79 | **Leave costs 250 silver, once**, from a faction at 0 goodwill or better; an ally asks nothing; below 0 they refuse | As a power line asks, and a friend should be worth having |
| IN80 | **A hired hand knows the work up to skill 6.** A good that asks for more needs one person of yours who has it | Keeps your own skilled people worth sending |
| IN81 | **Power only where every bench that makes the good at home needs it**, that bench's draw for each person at work, from a power line | A tailors' hall should not need a line because an electric bench exists |
| IN82 | **It smokes as a town's large hall of its kind**, by the share of its places at work | One rule for everybody's smoke |

**Left for later:** a belt from a pit into a hall, and supply rounds to one (both in IN63). **Not as designed:** no uninstall step closes halls, since the Framework has
none for this mod; the README and the guide say to take them down first. The pit has no window of its own to open from the Ledger, so its page is shown there.

### Buying and selling, as built (IN83 to IN87)

Settled by the agent on 2 Jan 2027, for the owner to revise [A]. `TownTrade` in Signals and Society is the public door; the sums are `OwnHallRule`'s and `HallTradeRule`'s.

| Row | What | Why |
| --- | --- | --- |
| IN83 | **Selling and buying are two switches under one button, both off at first.** With selling on, "Most to keep" is what stays for a caravan | A hall is for home until you say otherwise. IN64's "fill what home lacks first" is that number, since a hall cannot know what home lacks |
| IN84 | **A town trades only goods its own traders take**, and sells none above its people's tech level. A hall sells only what it makes | A family's lack is a sum; a village short of "metals" has no plasteel to sell. And a caravan cannot bring home's goods to sell dear |
| IN85 | **It buys for three days of work, whole batches only, and never half of what a batch needs.** The hired hands' pay for those days is kept back | Silver is not tied up in cloth that waits for a button |
| IN86 | **Silver goes home once a quadrum, to the nearest open account**, over a mark you set, and five days' pay stays | The credit union writes a statement for every deposit; daily ones would fill the mail |
| IN87 | **Nobody was there, so nothing is heard.** A hall's trade moves prices and a town's savings as a caravan's does, but tells you nothing of how the town fares and is not news | Else a hall would be a spy in nine towns |

### In a town, as built (IN88 to IN95)

Settled by the agent on 2 Jan 2027, for the owner to revise [A]. It is the same ledger as a hall on empty land, with a landlord.

| Row | What | Why |
| --- | --- | --- |
| IN88 | **It stands on the town's own tile, with no mark and nothing to pick there.** The town's buttons and the Ledger show it | Two things on one tile hide each other, and a town's people are who you visit |
| IN89 | **Two stages, and the town's people build both** once the goods are there; no skill is asked. No leave is paid | The share is the price. IN68's "you send the goods, its people build and work it" |
| IN90 | **Its workers are the town's alone**: up to 4, 8, 12 or 12 by its size, at a hired hand's pay, taken on by themselves when the first stage stands. They do not count toward the four a town lends to your other places | A hall in a town that waited for you to hire its own people would stand idle for no reason |
| IN91 | **A town has the kinds it could run itself**: its size, its tech level, water for a shipyard, and none it has already. An industrial one gives the hall power | One rule for whose hall it is |
| IN92 | **The share is reckoned at the quadrum's turn and paid from the silver there**, into what the town puts by for works, with a day's pay kept back. Still owed at the next turn, nobody works until it is paid | A debt has to end somewhere, and it can be mended in a day |
| IN93 | **A client keeps a tenth, no more and no less.** Offers above the least are for friends, since a client's loyalty has its own rules | A second way to buy loyalty would undo those |
| IN94 | **The town buys a finished hall for what a small one costs it**, from what it has put by, with somebody of yours there to take the silver | Its own purse is the limit, so nobody builds halls to sell to towns that cannot pay |
| IN95 | **A town occupied or destroyed takes the hall with it**, and your own people set out as a caravan | IN72. Nobody of yours is ever taken by a rule |

**What another mod can use**: `IClientTownOrder` in Signals and Society lets a mod send an order of its own to a client's town, by radio or rider.

## Part F: waste, smoke and wasters (IN42 to IN45)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk |
| --- | --- | --- | --- | --- |
| IN42 | **Halls dirty their ground** [O: light], through the game's own world pollution where it is on (`WorldPollutionUtility.PolluteWorldAtTile`) [C]. EC1 already lowers a town's harvest by its tile's pollution, **so a factory town can starve itself** | **Changes** what growth costs. **Noticed by** the harvest, the neighbours | A few tiles a quadrum | Moderate near your home: told first; a setting, on |
| IN43 | **Downwind** [O], by the table above | **Lets** where you settle matter, and a neighbour complain | With IN42 | With IN42 |
| IN44 | **Wasters' salvage**: their camps turn junkyards, scrap and wastepacks into metal, parts and fuel. **They take what others pay to be rid of** | **Lets** waster areas be needed, not only feared | As any hall | None |
| IN45 | **A clean-up is a work too**: a town made ill enough by its own smoke may choose it (IN1) | **Lets** a story have a turn in it | - | None |

A tile's pollution is the base game's and is saved without Biotech; only its drawing and the noxious haze need Biotech [C, 23 Dec 2026].
**Our own soot fades slowly; a tenth of a metal mine's or foundry's smoke, the metals, stays until cleaned up** [O, 23 Dec 2026, card `wi4-smoke-fades`].

## Part G: who notices (IN46 to IN50)

| Row | What |
| --- | --- |
| IN46 | **The gazette** prints openings, closures and shortages with their reasons; the almanac may name a year for one |
| IN47 | **The Ledger** gains an Industry page: what each heard-of town makes and lacks, and your halls, **with each hall's workers and share set on its own row** (IN34a, IN35a). **Found out by listening**, as EC6 is: a far town's figures are old |
| IN48 | **The radio**: halls order their goods over the air, so a trade can be overheard; a hall's machines raise the radio noise round them, by the machine-noise rule |
| IN49 | **From above**: working halls and mines show in a satellite's picture |
| IN50 | **Wars**: a hall or mine is a reason and a target in the attack kit, as a Def. **Between factions only**; aimed at you, only as the storyteller and FA110 allow |

## Part H: for other modders (IN51 to IN54)

| Row | What |
| --- | --- |
| IN51 | **In XML alone**: a family, a kind of hall, a kind of place, a ground feature's worth, an initiative built from our facts |
| IN52 | **In C#**: one small worker class for a score, and an event when a choice starts, finishes or is given up |
| IN53 | **An example mod**: a waster salvage camp and a sake brewery in under 100 lines of XML |
| IN54 | **Names are promised to nobody until the first slices have been played** (as FA105), then listed on the Stability page |

## What it would cost to run

`src/PhobosRadio/AGENTS.md`: performance first. Estimates, to be measured. [sum]

| Work | When | How much |
| --- | --- | --- |
| Per tick, per frame | Never, unless a page is open | - |
| What each town makes and lacks | Once a quadrum, spread over its hours on the economy's own pass | 469 towns x 20 families: 26 an hour |
| Deals | The same | 469 x 20 x 12 partners: 112,560 looks, about 313 an hour |
| Choices | The same | About 13 scores an hour |
| Partner lists | When a town is added or lost | About 110,000 distances, spread over hours if slow |
| Ground sheets | When first asked; kept for the session | Never all 372,113 land tiles |
| Sorting goods | Once at start-up | To measure with `startup-impact.py` |

- **The save grows by about 50 KB** (100 bytes a town) [sum], in a save of 372 MB: only families a town makes or lacks are kept.
- **Places on the world map cost a little every tick**: the game calls every world object each tick [C: `WorldObjectsHolderTick`], and the
  owner's world has 577. Ours do nothing there, and the cap keeps them to a few dozen.
- **Before and after** with `perf.py`, on the owner's yes, game saved first.
- **Replayed before it ships**: `economy-replay.py` learns families and deals, and the world's share of hard times must stay where it is.

## Settings, saves and removal [A]

| Setting | Default |
| --- | --- |
| World industry (the master switch) | On |
| Unseen trade reaches: everywhere, near you only, off [O that it is a setting, A its steps] | Everywhere |
| How busy towns are: off, slow (about four game years), ordinary (two), busy (one) [O] | Ordinary |
| Places on the world map: none to 100, with buttons for 20, 40 and 80 [O] | 40 |
| Halls pollute: off, light, as the game's machines | Light |
| A hall in a hostile town is shut | On |
| Raids on your halls | **Off** (high risk) |

- **Two choices are not here but in the Ledger**, because they belong to one hall and not to the game: who works in it, and what share its town
  keeps (IN34a, IN35a) [O].
- **Turned down while playing**: deals beyond the new reach end at the quadrum, told once and not as a fault, and the towns in them take that day's
  supply as their usual (IN13), so a change of setting starts no recession. Places already standing over a lowered cap stay until they close
  by themselves; nothing new opens.
- **Safe to add to a running game**: the first quadrum only watches (IN13).
- **Removal**: places and halls are saved lines of ours, and a place's mark on the map is made again from its line, never saved (slice 4's
  plan). For your own halls (slice 5), an uninstall step closes your halls first and sends home their
  people and stores, as our other mods' do. **Never remove it with people in a hall.**
- **An older save of ours loads**: a town with no goods line starts its usual from that day.

## What another game would need

The sums are game-free: families, an input table, partners, deals, the planner's choice. **A next game supplies** places with a size and a
position, goods with a recipe, weight and worth, a ground sheet, and something to pay with. Project Zomboid's survivor groups or
Ostranauts' stations would fit it [A].

## Ideas further ahead [A]

For the owner to pick over; none is in a slice.

- **A maker's name**: goods carry where they were made, and a town's gunsmith becomes a name people ask for.
- **Market days**: a fair each year where a chain's towns meet, with everything they make in one place.
- **Guilds and cartels**: three foundries agree on a price. You may join them, undercut them or tell the gazette.
- **Know-how**: a hall in a town teaches it. Joint research goes faster with a partner whose halls work in that field.
- **The long goodbye**: a one-industry town's pit has two years left. It can seek another trade, shrink, or ask you for help.
- **A hall that is lived in**: visits on a real map (slice 7), worked by its people, as a place to walk through, not only to fight over.
- **Strikes**: loyalty in a client's hall falls with its wages; the works stop, and somebody has to talk to them.

## Other games, and other mods

| Game | What it does | What we take |
| --- | --- | --- |
| Victoria 3, [developer diary 71](https://paradoxinteractive.com/games/victoria-3/news/dev-diary-71-autonomous-investment-in-1-2) [S] | Private builders spend an investment pool on "profitable buildings which will create lucrative jobs"; they ignore the country's own aims; a game rule switches it off | Towns build for their own gain, from their own money, and you cannot order it. A setting for how much |
| [Patrician](https://en.wikipedia.org/wiki/Patrician_III) [S] | "If needed goods are not supplied to the cities, population and markets decline" | Shortage is felt by people, not only prices |
| Starsector (Fractal Softworks) | Search results say it gave up working out access for each pair of colonies and gave each colony one figure. **The page itself could not be read: unverified** | A warning about pairs. Twelve partners, never all |
| X4: Foundations, [Egosoft's store page](https://store.steampowered.com/app/392160/X4_Foundations/) [S] | "Factions trade, build, and wage war independently" | Goods really carried near you. **How its stations choose what to build was not found in Egosoft's own words** |
| Vanilla Outposts Expanded, read for [farms on other tiles](../farming/farming-remote-farms.md) | An outpost pays once a year by skill, with no inputs, season or market | The yardstick for returns (IN38), and the neighbour to found beside |

## Slices proposed [A]

1. **Watch only**: families, the recipes table, the ground sheet, partners and deals as sums; the replay learns them; the Ledger's page.
   **Nothing moves a price or a verdict**, so a mistake costs nothing (IN10 to IN17, IN25 to IN27, IN47).
2. **Goods matter**: prices, stock and trips by goods; parties carry real loads (IN18 to IN23, with EC8, EC9 and EC12).
3. **Towns act**: the kit, with halls inside towns (IN1 to IN9, IN46). **D'thorga Industry begins here.** Its build plan:
   [world-industry-slice-3.md](../archive/world-industry-slice-3.md) (18 Dec 2026).
4. **Places**: mines, farms, mills and salvage yards; smoke (IN24, IN28 to IN32, IN42 to IN45). Its build plan:
   [world-industry-slice-4.md](../archive/world-industry-slice-4.md) (the owner's go, 23 Dec 2026; piece 1, the rule, is built).
5. **Your halls** as ledgers, the four ways to found (IN33 to IN36, IN38, IN39), with each hall's workers and
   share set in the Ledger.
6. **Dealings**: offers, shares, undercutting, the kits' other users (IN37, IN41, IN48 to IN54). A share in a hall uses
   [the stock market's rule](stock-market.md#checked-against-the-other-designs) and its book of holders, so this comes after `sx-s2` (31 Dec 2026).
7. **Visits** on a real map, with raids behind their setting (IN40), after farms on other tiles have proved the ledger-and-map way.

## Still to measure or read

- Whether the 95.7 in 100 holds once chemicals, fuels and plants are split properly, and what is left over.
- The start-up cost of the sort, and one quadrum's deals, by `perf.py`.
- What Biotech being absent does to world pollution.
- Whether "D'thorga Industry" is free on the Workshop, before its first upload.
- Starsector's and X4's own words on their economies, if a page can be read.

## Sources

Read on 17 Dec 2026. Wikipedia's pages are community-edited and stand for the textbook view only.

- Alfred Weber, *Über den Standort der Industrie* (1909), through [Alfred Weber](https://en.wikipedia.org/wiki/Alfred_Weber). The book itself was not read.
- Wassily Leontief, through [Input-output model](https://en.wikipedia.org/wiki/Input%E2%80%93output_model): a table that "shows how dependent each sector is on every other sector".
- Walter Christaller, through [Central place theory](https://en.wikipedia.org/wiki/Central_place_theory): specialised goods "would be located in larger settlements".
- [Coal in Australia](https://en.wikipedia.org/wiki/Coal_in_Australia) and [Hazelwood Power Station](https://en.wikipedia.org/wiki/Hazelwood_Power_Station), for the Latrobe Valley. **Not cited:** a moisture of 48 to 70 in 100 seen only in search results; the Victorian Government and Geoscience Australia pages would not load.
- The geology table names its own, beside each row.
- The game, RimWorld 1.7 (Ludeon Studios): `TileMutatorWorker_MineralRich`, `World.NaturalRockTypesIn`, `GenStep_RocksFromGrid`, `StatWorker_MarketValue` (0.0036 silver for each unit of work), read and summarised in our own words.
- Planetsmith (aspctt) and Realistic Ore Generation (Shadowrabbit, Mlie), as named above. None of these authors endorses this design.

**The 1,200 silver** [sum]: nine working hours is 22,500 ticks; at ordinary speed and 0.0036 silver for each unit of work that is 81 silver a day,
1,215 a quadrum of 15 days.

**Linked from [the F-35B's stores](../aircraft/vehicle-f35b-stores.md)** (23 Dec 2026, design only): JW20 and JW21: munitions are made from parts by role and each has its trade row; they get a goods tag of their own, `DThorga_Munitions` (the owner's answer of 23 Dec 2026), which this record's halls can then make and sell.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): halls and places that hold a key, and towns dealing as the player does (slices wi-s6 and wi-s7). The owner answered on 24 Dec 2026: towns may, behind a setting that starts off; and a caravan may steal a culture or a key from a town's works, which goes past "see and trade" (card wi4-visit) by their later word. Rows here change with those slices.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV53, SV54, SV73 and SV81: a hall that grows bodies; old stacks in abandoned places; clean-up by expendable bodies; neutroamine as a lever.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): a town's halls are where payback comes from: goods, first refusal, and what it learnt to make showing in its trade (RW14, RW37). IN37's letters would draw on the one budget for unasked mail, so `wi-s6` comes after `rw-s1`; its own "one a quadrum" stays beneath it.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): IN48's halls order their goods over the air, so they are traffic that can be heard: the economic ear (SI40, slice `si-s15`) hears prices, shortages and orders before they are news. IN48 stays with slice `wi-s6`. **Planned since, the same day** ([the traffic ledger](../signals-and-defence/signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026), slice `si-s1`, not built): the calls that arrange each running deal are on the air, read from the deals book and saved nowhere else. So the first half of IN48, that a trade can be overheard, rests on them, and `wi-s6` adds the halls' own orders as one more kind of traffic. A faction's level of protection follows its technology and industry (SI21).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Dec 2026):** **slice 3 is built too** ([towns act](../archive/world-industry-slice-3.md): D'thorga Industry 0.2.0, towns' own halls). The first [slice](#slices-proposed-a), "watch only", is built, in four pieces, each on the owner's go as they
start its session (goods families, the ground sheet, deals, then joining them up). **Slice 2 is built whole** ([its plan](../archive/world-industry-slice-2.md), 18 to 20 Dec 2026, on card
`wi-s2-go-words`: "Go for the whole slice"), and slice 4 but for its pictures ([places](../archive/world-industry-slice-4.md)); the later slices wait for their go. Every choice under
[the owner's answers](#the-owners-answers-17-dec-2026) is made, the twelve cards among them; no card is open. **Since 19 Dec 2026 the slices and how far each has come are kept in `config/designs/wi.json`** (slice dp-s5), which `design-progress list` reads; this line stays for a person.
**Built so far: the deals' sums** (IN16, IN17, IN20 to IN22; D'thorga Framework 0.768.0): game-free rules (`IndustryDealRule`,
`CarriageRule`) for partners, deals, carriage, breaks and the spread of a shortage by EC4's own spill. Nothing in the game calls them
yet, so no price or trip moves; the fourth piece wires them. At the owner's size (469 towns, 20 families) a test measured about 1.4 ms
for the partner lists and 3.4 ms for a quadrum's settling and deliveries, on the agent's machine [measured].
**Built so far: the goods families** (IN10 to IN14; D'thorga Framework 0.769.0): twenty `PhobosGoodsFamilyDef`s, every tradeable good
sorted into one at start-up, and the input table from the recipes (`GoodsFamilyRule`, `GoodsInputRule`, `GoodsTownRule`). Watch only:
nothing reads them yet. `python scripts/goods-report.py` shows the sort over the owner's mod list.
**Built so far: the ground sheet** (Part D, IN25 to IN27, IN30, IN31; D'thorga Framework 0.770.0): a world tile's sheet of what can be
dug, grown, powered or salvaged there, from the base game, tile features by name, Planetsmith's climate and [SR]Realistic Ore Generation's
ore, each layer working without the next (`GroundSheetRule`, `OreFieldRule`, `GroundSheets`). Worked out per tile when first asked; watch
only. The development action "World industry: the ground sheet of the selected tile" logs one.
**Built: the pieces joined up, so slice 1 is whole** (IN10 to IN17, IN25 to IN27, IN47; D'thorga Framework 0.772.0, Signals and Society
0.518.0). On the living economy's quadrum turn, `WorldIndustry` (Signals and Society) runs four steps, one an in-game hour: each town's
goods made and lacked from the game (`IndustryWorld.SumTowns`: position, faction, fallen, size, people, tech, ground; spare, short and a
price share by family), the partner lists (rebuilt only when towns, factions or wars change; hostility from the game's relations and
`FactionWars`, embargo from `TreatyBinds.Embargo`, a carriage way per pair asked only then), the settling, then the deliveries with what
is arriving added to the buyers' lack. The ground sheet's yields map to families by each family's `groundYields`, a few towns' sheets an
hour (one an hour with SR Realistic Ore Generation). The first quadrum only sets each town's usual (IN13). The save keeps the deals book,
the usuals and how far the pass got. Broken deals between known towns are told once in the radio log (five lines at most, then a count).
The Ledger's Industry page, registered through `LedgerPages.Register`, shows towns heard from since the pass (IN47). **What was heard is saved** (Radio 0.525.0, the owner's card `rv-heard-saved` of 20 Dec 2026, "Save it"): one line a town by family key (`IndustryHeardLine`), so the page reads the same after a load. The setting **World
industry (watch only)**, on, turns it off. **Watch only**: `tests/test_world_industry_watch_only.py` holds that nothing it runs writes a
price, verdict, stock or trip. `python scripts/economy-replay.py` runs families and deals over a save's past through the same rules: on
the owner's newest save, 469 towns, about 11 partners each, deals in force rising from 391 in the first quadrum to between 800 and 920,
and a town's goods met 0.87 on the mean [measured, agent's run of 18 Dec 2026]. Every figure is the agent's [A].

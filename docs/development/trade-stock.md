# Our goods at the world's traders (14 Dec 2026)

**Status (14 Dec 2026):** slices 1 to 4 are built. The tool, table and gate step (phobos-modkit 1.245.0 to 1.248.0), the rules
(kit `rules/trade.md`, `mods/AGENTS.md` "Traders and stock"), this record and its cards, and slice 4: every good has a tech level
and a trade tag or a row saying why nobody sells it, and the game's traders read our eight tags (Framework 0.688.0, with Radio
0.475.0, Medical 0.52.0, Chemistry 0.8.0, Farming 0.18.0, Vehicles 0.159.0, Water Tap 0.6.0, Weather 0.5.0). **Slice 5 is built
(15 Dec 2026)**: three merchants of our own, a radio dealer's shop at one outlander town in three, and satellites from the parts
trader's ship (Framework 0.689.0, Signals and Society 0.476.0); see "What slice 5 built". Next, by the owner's card: radio trade and
town trucks reaching a town's shop.

**The shops by radio are built (15 Dec 2026)**: radio trade, goods orders and town trucks reach a town's shop (Framework 0.690.0,
Signals and Society 0.477.0); see "What the shops-by-radio slice built".

## Read this first

- **What it is**: the owner's ask of 14 Dec 2026, "make many of our unique items found throughout our mods available at
  traders/merchants throughout the world", treated as "a regular part of doing things", not a one-off sweep.
- **The live catalogue is the tool, not this page**: `python -m phobos_modkit trade-stock list --root ../../..` (from
  `external/phobos-modkit/python`) lists every good with its tech level, groups, tags, its row and which trader kinds can stock it
  now. The figures below are as read on 14 Dec 2026.
- **Only 4 of our 283 goods are stocked on purpose today**: PhobosFarming's seed grain, urea, quicklime and soil test kit, at the
  outlander and orbital bulk goods traders.
- **33 more are stocked by accident**, through the game's own categories. Our vaccines and radiation drugs sit in the game's
  Drugs category, so **16 trader kinds can carry them, tribal shamans and war merchants included**. Our camp furniture and QSL
  wall are in Furniture, so the outlander and orbital bulk traders can carry them.
- **218 of our 283 goods have no tech level written, and the game fills in none** (read in RimWorld 1.7's code): such a good passes
  every trader's tech limit, so a tribal caravan whose stock lists reach it may carry it. Slice 4 writes one on every good (card
  `ts-tech-levels`).
- **A trade tag reaches more than traders.** Coasters' cargo (SeaCargo), town trucks, a trader's call by radio and goods ordered
  from a town all choose goods through `GoodsWanted`, which asks a trader kind's own stock lists. So a good given a tag that a
  trader kind reads is also carried by our own coasters and trucks of that kind, with no further code.
- **No setting is proposed** (agent default): buying a good puts nothing of the player's at risk (`rules/designs.md`, "A riskier
  behaviour has its own setting"). If the owner wants one, for how much of our goods traders carry, it is a card.

## The owner's choices (14 Dec 2026, by card)

| Question | Answer |
| --- | --- |
| Which goods | **Items and movable machines**: everything that can sit in a stockpile, and buildings that pack up (a `minifiedDef`). Story items (QSL cards, papers, newspaper copies) each get their own decision |
| How traders reach them | **Our own trade tags, and merchants of our own as well** |
| Where the rule lives | **A shared kit rule, and the RimWorld detail here**: kit `rules/trade.md`; `mods/AGENTS.md`, "Traders and stock" |
| Slices | "Yes, start slice 1 now"; "Yes, go on to slice 2"; "Yes, go on to slice 3" |

## The owner's answers to the cards (14 Dec 2026)

Every answer was the agent's lean but one.

| Card | Answer |
| --- | --- |
| `ts-tags` | Eight tags by kind |
| `ts-tech-levels` | A tech level on every good, from its research |
| `ts-tribal-medicine` | Industrial traders and up; no tribal trader |
| `ts-vanilla-traders` | As the table below |
| `ts-other-mods` | Other mods' traders patched only when the owner asks |
| `ts-merchants` | Three: radio dealer, medical supplier, parts trader (slice 5) |
| `ts-heavy-machines` | Rarely: generators at exotic traders, jammers and heavy amplifiers at combat suppliers |
| `ts-weapons` | Missiles at combat suppliers; the remote gun made only |
| `ts-satellites` | **Only our parts trader's ship** (not the lean, which added the game's exotic trade ships) |
| `ts-wet-paper` | Nobody: made only, as slice 4 left it |
| The twelve story-item cards | Nobody sells them |

## What slice 4 built (14 Dec 2026)

- **Tech levels**: 181 goods gained one, from their research project (the highest where there are several); 8 plain materials
  took Neolithic (seed grain, wood chips, glass sand, potash, soda ash, quicklime, lampblack, personal effects), and goods with
  no research Industrial. Only those plain materials now reach a tribal trader, and only a tribal town.
- **Tags**: written on each good's own Def, beside any tag the game already gives it (the laptop keeps the game's exotic tag).
- **The stock lines live once, in the Framework's** `Common/Patches/Phobos/Framework/Traders_Tags.xml`: 31 tag lines and 2
  lines of named goods (6 when built). Royalty's traders are patched only where Royalty is loaded. **The four lines naming Signals and Society's
  jammers, amplifier and missiles moved to its own `Common/Patches/Traders_Stock.xml`** (the bug hunt of 14 Dec 2026: named in the
  Framework, they logged an error for each name when Framework ran without that mod), and Medical's names in the exclusion list carry
  `MayRequire`. Counts are authored [A]; materials and farm
  goods are stocked by value, not count (100 to 600 silver of them a visit).
- **Sold by name, as before**: seed grain (Farming's Traders_Seed.xml) and the soil test kit (Traders_Soil.xml), each with its
  own count. Urea and quicklime moved from lines of their own to the farm goods tag.
- **Missiles**: their `tradeability` changed from Sellable to All, so a trader can sell them, not only buy them.
- **Satellites, and the anti-satellite missile with them**: their rows wait for slice 5, with the owner's answer in their note.

### Agent choices in slice 4, for the owner to revise

- **Wet paper is sold by nobody**: it is paper still drying, a step between pulp and newsprint. **The owner kept it so on 14 Dec 2026**
  (card `ts-wet-paper`: "Nobody").
- **Rations (paste bakes) are camp gear**, not vehicle parts as the catalogue below first proposed.
- **The line transformer, cargo net, parts bench and dyno bay are vehicle parts**, the nearest kind for workshop machinery.
- **Paper, ink and stencil sheets are lab chemicals**, the bulk materials kind.
- **Urea and quicklime carry only the farm goods tag**, so a bulk goods trader reading both tags does not stock them twice.
- **The barometer and the weather screen are radio goods**, as the catalogue proposed.

## What slice 5 built (15 Dec 2026)

- **Six trader kinds, three merchants** (`mods/PhobosFramework/Common/Defs/Phobos/Framework/Traders_Merchants.xml`): each merchant's
  stock lines live once, in an abstract parent; a child per way it arrives adds its silver and a few goods of its own.

| Merchant | Kind | Arrives as | Carries |
| --- | --- | --- | --- |
| Radio dealer | `PhobosTrader_RadioDealerCaravan` | Outlander caravan (OutlanderCivil, OutlanderRough, Biotech's OutlanderRoughPig) | RadioGoods 4~7 kinds, Antennas 4~7, Computing 4~6, CampGear 1~3; components |
| Radio dealer | `PhobosTrader_RadioDealerShop` | A town's second shop, one outlander town in three | As above, with more silver |
| Medical supplier | `PhobosTrader_MedicalSupplierShip` | Trade ship (Traders' Guild with Odyssey) | Medical 5~9 kinds, LabChemicals by value; the game's medicine and neutroamine; glitterworld medicine |
| Medical supplier | `PhobosTrader_MedicalSupplierCaravan` | Imperial caravan (Royalty; the empire's trade permit, as its own trader) | As the ship |
| Parts trader | `PhobosTrader_PartsTraderCaravan` | Outlander caravan (as the radio dealer) | VehicleParts 6~10 kinds, LabChemicals by value, CampGear 2~4; steel, components, chemfuel |
| Parts trader | `PhobosTrader_PartsTraderShip` | Trade ship (Traders' Guild with Odyssey) | As the caravan, with plasteel and spacer components; **the satellites**, one of the 8 about one visit in four (Signals and Society's `Traders_Stock.xml`) |

- **How often** [A]: commonality 0.5, half the game's 1, so about 1 outlander caravan in 10 is each of ours, about 1 imperial caravan in 3
  the medical supplier (the empire has one caravan kind of its own), and about 1 trade ship in 10 each of ours.
- **A town's second shop** (C#, `src/PhobosFramework/Trade/TownShops.cs`). The game gives a town one trader kind, `baseTraderKinds[town
  hash % count]` (read in 1.7's `Settlement_TraderTracker.TraderKind`), so adding a kind to the outlanders' list would have turned about
  half their towns, in running saves too, into radio shops with no general stock. Instead a `PhobosTownShopDef` names a trader kind, the
  factions and one town in how many; a comp on the game's Settlement (`WorldObjectComp_PhobosTownShops`) offers a caravan at a keeping
  town a **Trade with the radio dealer** button beside the town's own, and saves the shop with the town. The shop is the game's own
  `Settlement_TraderTracker`, subclassed, so stock, its 30-day life, buying, selling into a caravan (vehicles too) and saving are the
  game's; one Harmony postfix on `TraderKind` gives it its own kind. Which towns: `TownShopRule.Keeps`, from the town's ID and the shop's
  name, fixed for the game (game-free, tested).
- **Our own traffic**: road parties and radio trade calls already draw from `caravanTraderKinds`, so they meet our caravans; `GoodsWanted`
  asks a kind's stock lines, so coasters and trucks of our kinds want our goods. Nothing in `src/PhobosFramework/Trade/` assumed only the
  game's kinds. Radio trade by a waiting vehicle and town trucks still deal with a town's own trader (the owner's card below).
- **The table**: every tagged good's sellers gained the merchants that read its tag (205 rows), and the 8 satellite rows moved from
  undecided to `PhobosTrader_PartsTraderShip`; no row is undecided now, and every promise holds in `trade-stock list`.
- **No setting** (agent default, as before): buying puts nothing of the player's at risk.

### The owner's cards of 15 Dec 2026

Each card as put, the answer first.

**The radio dealer at outlander towns.** First put as "1 town in 4, data only (recommended)", "Half the towns", "No town dealers"; the
owner asked instead "Could we make use of gizmos to add more traders? Or is this too much of a hack, in your mind?" The agent's answer:
not a hack, the cleaner design, since the game's town trader is built to be extended. Put again:

- **Second shop, built now** (chosen, the lean): a second Trade button for a caravan at the town, the game's own town-trader code reused,
  made generic by a Def.
- 1 town in 4, data only: the standard trader listed three times and the dealer once; a quarter of outlander towns lose their general stock.
- Caravans now, shop later: ship slice 5 with caravans and ships only.

**How many outlander towns keep a radio dealer.**

- **1 town in 3** (chosen, the lean) [A].
- Every outlander town.
- 1 town in 5.

**Radio trade and town trucks at a town's shop.**

- **Later, its own slice** (chosen, the lean): caravans reach the shop now; radio trade and trucks keep the town's own trader.
- Yes, in this slice: the radio trade window and trucks offer a choice of trader.

**Radio picks of a caravan kind** (the same round). Five radio paths picked a faction's caravan kind evenly, ignoring commonality.

- **Weigh by commonality** (chosen, the lean): one shared pick in the Framework, used by every place that chooses a caravan kind.
- Leave them even: our merchants would come up about twice as often by radio as by the game's arrivals.

### Agent choices in slice 5, for the owner to revise

- **Only the game's own factions, by name**: the outlanders' lists live in the game's abstract `OutlanderFactionBase`, which other mods'
  factions inherit (Alpha Genes' civil union, the Saurids); patching it would reach them, which card `ts-other-mods` keeps for the owner's
  ask. Biotech's pig outlanders are the game's, so they are included.
- **Counts, silver and the side stock** (components, steel, chemfuel, the game's medicine) are authored [A], chosen as a shop of that kind
  would carry them.
- **No tech cap on the caravans' lines**, as the game's outlander kinds have none; the satellites are on the ship alone anyway.
- **The imperial medical supplier needs the empire's trade permit**, as the empire's own trader does.
- **A town's shop's stock expires as the game's does** (30 days), checked when a caravan looks rather than each tick.
- **Each merchant buys** what its lines stock, costly goods (the game's "expensive" buyer) and art, as the game's traders do.

### A next game, for the shops

A second shop at a town is RimWorld's engine; a next game needs what its traders are (Kenshi's shops are already many per town). The
merchants themselves are data: a row of tags per merchant.

## What the shops-by-radio slice built (15 Dec 2026)

The owner's card of the same day chose "Later, its own slice" for radio trade and town trucks at a town's shop; this is that slice,
started on the owner's word ("Start the slice for radio trade and trucks reaching town shops").

- **Who sells at a town** is one Framework helper, `TownSellers`: the town's own trader, then each shop it keeps. The radio trade
  window (`RemoteTrader`) now trades with one seller, taking its kind, goods, silver, price offset and price seed; a shop's seed is its
  own, so its prices differ from the trader's as a caravan at the town would see them.
- **Radio trade**: with one seller the window opens as before; with more, a menu names each ("Trade with the radio dealer"), a seller
  with nothing to trade now greyed with why.
- **Goods orders**: the order window has a button for each seller, which shows that seller's stock and prices afresh. An order
  remembers its shop (saved, `PhobosShop`; the desk errand `PhobosRadio_Shop`), takes from that shop's stock, and sells there when held
  for collection. A truck's driver trades as the shop. Goods left unbought go back to the shop, or to the town's trader when the town
  no longer keeps that shop.
- **Cost**: nothing runs on a tick. The sellers are read when a menu or window opens (the window keeps its list), and a shop's stock
  when its button is pressed. Saves gain one Def name per order.

### Agent choices in this slice, for the owner to revise

- **A menu for radio trade, buttons in the order window**: the trade window cannot switch sellers once open, the order window can.
- **Goods can be ordered while any seller at the town trades**, and the order window opens on the first that does (the town's trader
  first).
- **A caravan bringing an order is still one of the faction's caravans**, chosen by commonality; only a truck takes the shop's kind,
  as it took the town's before.

## The four questions

The shared rules ask them of every new behaviour (`external/phobos-modkit/rules/designs.md`).

- **What it lets the player do**: buy what our mods make, instead of making all of it. A colony with no radio research can still
  buy a hand-held radio, and one far from any lab can buy its vaccines. Selling also gains buyers: a trader that stocks a good
  also buys it.
- **What it stops them doing**: nothing. Tech levels and trader kinds keep goods where they belong (no satellite from a tribal
  caravan), and a story item stays a thing the colony earned.
- **How it changes the way they do things**: a trader's visit is worth waiting for when it may carry the part a vehicle lacks.
  Merchants of our own give a reason to court a faction whose caravans carry them.
- **What outside the thing notices**: the factions that trade, and through `GoodsWanted` our own coasters, town trucks and
  traders called by radio. Once the living economy's EC9 is built, how much a trader carries follows its town's output.

## Our trade tags

**Agent default, card `ts-tags`.** One tag for each kind of goods a real trader would deal in, named `DThorga_<Kind>`. A good may
carry more than one tag.

| Tag | Holds | About how many (rough) |
| --- | --- | --- |
| `DThorga_RadioGoods` | Radios people carry or put up: hand-helds, manpacks, laptops, slow-scan kits, tape recorders, the hand beam | 12 |
| `DThorga_Antennas` | Antennas and masts that pack up: dipoles, verticals, beams, dishes, the packed wire antenna | 35 |
| `DThorga_Computing` | Computer parts, desktops, switches, server racks | 20 |
| `DThorga_Medical` | Clinical supplies, medical equipment, vaccines, radiation drugs, the burn dressing | 25 |
| `DThorga_LabChemicals` | Glass sand, potash, soda ash, quicklime, urea, paraffin wax, lampblack, printing ink, asphalt, rocket fuels | 15 |
| `DThorga_FarmGoods` | Seed grain, wood chips, the soil test kit | 3 |
| `DThorga_VehicleParts` | Vehicle parts and fittings, both mods' | 52 |
| `DThorga_CampGear` | Camp furniture, heater, lantern, kitchen box, parachutes and the rigger's table, the water bottle tap | 20 |

Spacecraft (satellites), missiles, the heavy machines (generators, jammers, base stations) and paper goods have their own cards below.

## Which of the game's traders read which tag

**Agent default, card `ts-vanilla-traders`.** One `StockGenerator_Tag` line per tag in each trader kind named, with counts authored
[A]. Tech levels keep the tribal kinds out by themselves, once every good has one.

| Tag | Outlander caravans | Outlander towns | Orbital ships | Imperial | Tribal |
| --- | --- | --- | --- | --- | --- |
| RadioGoods | Bulk goods, Exotic | Standard | Exotic | Trader, Standard | None |
| Antennas | Bulk goods | Standard | Bulk goods | None | None |
| Computing | Exotic | Standard | Exotic | Trader | None |
| Medical | Exotic (supplies only) | Standard | Exotic | Trader | None (card `ts-tribal-medicine`) |
| LabChemicals | Bulk goods | Standard | Bulk goods | None | None |
| FarmGoods | Bulk goods | Standard | Bulk goods | None | Bulk goods (seed only, as today) |
| VehicleParts | Bulk goods, Combat supplier | Standard | Bulk goods | None | None |
| CampGear | Bulk goods | Standard | Bulk goods | Trader | None |

**Other mods' traders** (Dead Man's Switch, Rimatomics, Ascension and the rest) can add our tags themselves. We patch them only
where the owner asks, under a tie-in folder: card `ts-other-mods`.

## Goods sold where they would be

**Agent default** (removed from the shared rule on 14 Dec 2026 as the agent's idea, kept here for the owner to revise): a good is
sold by the kinds of trader that would really deal in it. A radio shop sells radios, a medical supplier sells medicine, and a
tribal shaman sells neither. Prices stay the game's, worked out from each good's cost; a good whose price looks wrong beside the
game's goods of like worth is fixed in its own Def in slice 4, never in the trader.

## Merchants of our own

**Agent default, card `ts-merchants`.** New TraderKindDefs, slice 5, each stocking our tags more deeply than the game's traders:

| Merchant | Arrives as | Carries |
| --- | --- | --- |
| **Radio dealer** | An outlander caravan, and a settlement trader at outlander towns | RadioGoods, Antennas, Computing in depth; some CampGear |
| **Medical supplier** | An orbital ship, and an imperial caravan | Medical in depth; LabChemicals |
| **Parts trader** | An outlander caravan, and an orbital ship | VehicleParts in depth; LabChemicals; CampGear |

**How they arrive, from the game's code** (RimWorld 1.7): an orbital trader is drawn from every orbital TraderKindDef by its
commonality, so a ship of ours needs no other patch. A caravan is drawn from its faction's `caravanTraderKinds`, and a town's trader
from its `baseTraderKinds`, so each faction that should send ours gets a patch adding them. Our road parties and far radio calls
already draw from `caravanTraderKinds`, so they would meet our merchants too.

## Tie to the living economy

**Agent default.** Until EC9 is built (`docs/development/living-economy.md`: traders' silver and stock follow their town's output),
stock is the game's own: drawn afresh at each visit within the counts the stock lists give. **EC9 is built on these stock lists**,
never beside them, so it changes how much a trader carries, never which goods.

## Goods nobody sells

### Never on a map (agent choice: a fact, no card)

**38 goods are things the code reads and no player ever holds**: the radios inside relay masts and posts, vehicles' radio bays,
microwave dishes, satellites, ships, aircraft, radar sites, beacons, DX expeditions and other factions' settlements. Each says "It
never stands on a map". Their rows say `nobody`, with that reason, from this slice.

### Story and colony items (owner, by card: one decision each)

These come from what happened in the colony. **Lean for each: nobody**, because a bought one would be a copy of nothing: a QSL card
confirms a contact the colony really made. Each card offers selling it too.

| Card | Goods | What it is |
| --- | --- | --- |
| `ts-qsl-card` | QSL card | A card from another station, confirming a contact |
| `ts-radio-award` | Radio award, framed radio award certificate | The station's awards |
| `ts-newspaper` | Newspaper, newspaper file, stencil | The colony's own gazette |
| `ts-research-papers` | Research paper, manila folder, case of research papers | Joint research with another town |
| `ts-tapes` | Tape, tape wallet | A person's recorded voice and pictures |
| `ts-personal-effects` | Personal effects | What somebody carried, kept when their body was lost |
| `ts-code-book` | Code book | A one-time pad shared with one station |
| `ts-almanac` | Almanac | A year of the region's fortunes, from the radio |
| `ts-home-data` | Printed copy, worked drawings, recorded lesson | Data sent between the colony's homes |
| `ts-mailbag` | Mailbag | Goods sent by mail to one town |
| `ts-sstv-print` | Framed SSTV picture | A picture that came over the radio |
| `ts-telescope-tapes` | Case of telescope tapes | Data from a far telescope |

### Weapons and spacecraft (cards)

- **Missiles and the remote .50 gun** (`ts-weapons`): made for our launchers and turret, and untradeable today. Lean: combat
  suppliers sell the missiles as the game's combat suppliers sell mortar shells, at Industrial tech. The gun stays made only.
- **Satellites** (`ts-satellites`): tradeable today, but no trader reaches them. Lean: orbital exotic traders and our parts
  trader's ship sell them, rarely, at Spacer tech.

## The catalogue on 14 Dec 2026

From `trade-stock list`, grouped by mod and the game's own category. "Stocked now" counts goods some trader can carry today, on
purpose or not.

| Mod | Goods | Untradeable | Stocked now | Proposed tag |
| --- | --- | --- | --- | --- |
| Radio: antennas, stations, jammers, computers, workshops (machines) | 52 | 0 | 0 | Antennas, Computing, RadioGoods; jammers and amplifiers card `ts-heavy-machines` |
| Radio: computer parts | 16 | 0 | 0 | Computing |
| Radio: radios people carry (hand-helds, manpacks, laptop) | 5 | 0 | 5 | RadioGoods |
| Radio: made goods (paper, ink, satellites, missiles, kits, the gun) | 23 | 4 | 2 | LabChemicals, RadioGoods; satellites and weapons by card |
| Radio: furniture (news rack, QSL wall, tape recorder and shelf) | 4 | 0 | 4 | RadioGoods |
| Radio: never on a map | 38 | 38 | 0 | None (nobody) |
| Radio: story items | 17 | 17 | 0 | By card, one each |
| Framework: vehicle parts and fittings | 43 | 0 | 0 | VehicleParts |
| Framework: parachutes and ankle braces | 8 | 0 | 0 | CampGear |
| Framework: camp gear | 8 | 0 | 5 | CampGear |
| Framework: materials (glass, chemicals, pulp, film) | 12 | 0 | 6 | LabChemicals, FarmGoods |
| Framework: power, workshops, cargo net, drop zone marker | 10 | 0 | 0 | VehicleParts, CampGear; radioisotope generators card `ts-heavy-machines` |
| Framework: story items | 3 | 3 | 0 | By card, one each |
| Medical: supplies and drugs | 14 | 0 | 7 | Medical |
| Medical: equipment (machines) | 11 | 0 | 2 | Medical |
| Vehicles: parts and rations | 11 | 0 | 2 | VehicleParts |
| Chemistry: fuels and asphalt | 3 | 0 | 0 | LabChemicals |
| Farming, Weather, Water Tap | 5 | 0 | 4 | FarmGoods, CampGear; the barometer and weather screen RadioGoods |
| **All** | **283** | **62** | **37** | |

## The decision cards

All are in `config/decisions.json`, for the Decisions page. Answers are acted on in slice 4 (tags, tech levels, stock patches,
`tradeability` where a card says) and slice 5 (merchants). Each answer is removed from the file in the commit that acts on it.

| Card | Question |
| --- | --- |
| `ts-tags` | The eight trade tags above, or fewer |
| `ts-tech-levels` | A tech level written on every good |
| `ts-tribal-medicine` | Our vaccines and radiation drugs at tribal traders |
| `ts-vanilla-traders` | Which of the game's traders read which tag |
| `ts-other-mods` | Other mods' traders |
| `ts-merchants` | Merchants of our own: three, two or one |
| `ts-heavy-machines` | Generators, jammers and heavy amplifiers |
| `ts-weapons` | Missiles and the remote gun |
| `ts-satellites` | Satellites |
| `ts-qsl-card` to `ts-telescope-tapes` | The twelve story-item cards above |

## A next game

The kit's `trade-stock` needs only an adapter per game (kit `docs/trade-stock.md`, "A next game"). Project Zomboid's would read its
loot and trader distributions; Kenshi's, its traders' inventories. The rule (`rules/trade.md`) and the table's shape are already
game-free.

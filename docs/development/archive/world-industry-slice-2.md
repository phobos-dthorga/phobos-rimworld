# World industry slice 2, "Goods matter": the build plan (18 Dec 2026)

**Status (19 Dec 2026):** **pieces 1 and 6 are built**, each on the owner's go of 18 Dec 2026. Piece 1 (Signals and Society 0.519.0,
Framework 0.779.0) is the price table, shown on the Ledger's Industry page and used by nothing, with the two settings. **Piece 6** (Signals and
Society 0.520.0, Framework 0.783.0) is deals felt in towns' fortunes, built ahead of pieces 2 to 5 since it needs none of them, so slice 3 can
start ([as built](#piece-6-as-built-18-dec-2026)). Both replays passed. **Piece 2 is built** (Signals and Society 0.528.0, 20 Dec 2026;
[as built](#piece-2-as-built-20-dec-2026)), and **piece 3** (Signals and Society 0.529.0, Framework 0.816.0, 20 Dec 2026;
[as built](#piece-3-as-built-20-dec-2026)). **Piece 4 is built** (Signals and Society 0.530.0, Framework 0.818.0, 20 Dec 2026;
[as built](#piece-4-as-built-20-dec-2026)), with one question for the owner (card `road-loads-weight`), and **piece 5** (Signals and Society 0.531.0, Framework 0.823.0, 20 Dec 2026;
[as built](#piece-5-as-built-20-dec-2026)), so **the whole slice is built**. Its go covered the whole slice, not only its first
piece (card `wi-s2-go-words`, 19 Dec 2026: "Go for the whole slice"; [the slice's go](#the-slices-go-19-dec-2026)). **The owner answered all seven of its cards the same day, each with the agent's lean**
([the answers](#the-owners-answers-18-dec-2026)), the last, `wi2-world-line`, keeping the world's hard-times line at 0.077 as built. The one card asked since, `road-loads-weight` (piece 4), the owner answered with the lean on 20 Dec 2026,
**keep what they carry**, and gave a new direction with it: road trade is to be joined by trade by vehicle, by aircraft and by ship,
whichever suits a town ([the answer](#the-owners-answer-on-road-loads-20-dec-2026)).

**The answer, in short:** slice 2 turns world industry's sums into things a player meets, in six pieces, one at a time:

1. a price table for each town, shown but not used;
2. prices in the trade window;
3. traders' stock and silver;
4. parties and ships carrying real goods;
5. trips sent where deals are due;
6. deals felt in towns' fortunes.

Each piece moves one thing more than the one before, so a fault shows in one place. **Piece 1 moves nothing.** Piece 6, the one that moves
verdicts, comes last.

It builds rows IN18 to IN23 of [world industry](../world/world-industry.md), with [EC8, EC9 and EC12](../world/living-economy.md#the-rows). Where the price
factor goes and why was read on 17 Dec 2026 in [trade price mods](trade-price-mods.md).

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal, default or figure, for the owner to revise;
**[C]** read in our code or the game's on 18 Dec 2026; **[sum]** worked out by hand; **[measured]** from a tool run. Every figure here is
[A] unless marked.

## Read this first

- **The price factor goes inside our last price step, `TraderCalls.PriceFor`** (Signals and Society, Harmony priority Last), not in a new
  patch [A, from the 17 Dec reading]. **The sale's cap stays the last thing done**: at one trader, nothing can be bought and sold back at a
  profit. **Between two towns it can, and the owner allows it** [O, `ec-carry-profit`: "Allow it: that is what merchants do"].
- **Which traders it moves: towns, and the caravans they send** [O, `ec-which-traders`]. **Trade ships in orbit keep the game's prices.**
- **How strongly prices move is a setting, 0.8 to 1.2 by default** [O, EC8's card 10], with steps from none to wide.
- **With RimPacts on, our prices and our silver stand down**, since two layers would count one famine twice; stock by family still applies
  [A, from the 17 Dec reading]. RimPacts is off in the owner's game since 14 Dec [measured, 17 Dec].
- **Installing it must not move the economy** (IN13). A town's prices enter **a third of the way each quadrum** [A], so nothing jumps on
  the day it is added. The same rule fades a price after its cause, as EC8's note asks.
- **Nothing is made from nothing.** A party's load is taken from its town's spare goods, and what it carries is what it can lose.
- **It never sends a threat** (the storyteller rule in `src/AGENTS.md`). Trips are background traffic. Caravans the storyteller sends stay
  its own: we change their prices and what they carry, never whether they come.
- **The watch-only test changes on purpose, piece by piece.** `tests/test_world_industry_watch_only.py` refuses any price, stock, trip or
  verdict write in slice 1's files. Each piece lifts exactly the lines it needs, for the files it names, in its own commit.
- **Gotcha: the road runs' dice.** `GroundHabits` rolls a run's day, its length and a week it misses for no reason (`Rand.Chance`) [C].
  Piece 5 touches that code, so the honest-data rule ("existing dice change when next touched") reaches it. **The owner chose honest runs** [O, `wi2-route-dice`]: piece 5 takes the dice out.

## What exists to build on [C]

| Piece of slice 1 or before | Where | What slice 2 uses it for |
| --- | --- | --- |
| Each town's goods made, needed, met and changed, by family | `IndustryWorld.SumTowns` (`Rules/IndustryWorldRule.cs`), run by `WorldIndustry` step 1 | The price table and the stock factor |
| A town's own price share, 1 − 0.2 × (made − need) / the larger of the two | `GoodsTownRule.PriceShare` (`Rules/GoodsTownRule.cs`); today it only orders the settling | The target each town's price moves towards |
| Worth per kilogram by family | `GoodsFamilies.WorthPerKg` (`WorldMap/GoodsFamilies.cs`) | A load's weight, and carriage |
| Deals, deliveries and what is passed on short | `IndustryDeals`, `IndustryShortfall` (`Rules/IndustryDealRule.cs`) | Which deal a trip serves, and a lost load's shortfall |
| Each family's ship kind | `GoodsFamilyFigures.Cargo` (`Rules/GoodsFamilyRule.cs`) | Ships' five holds filled from families, with no second grouping |
| Ships' holds of five kinds | `CargoManifest`, `CargoRule.Load` (`Rules/CargoRule.cs`) | The model a party's manifest follows |
| A road party's stock, made the first time the window opens | `RoadPartyTrader`, `WorldObject_PhobosRoadTraveller.MakeGoods` (`WorldMap/RoadParties.cs`, `RoadTravellers.cs`) | Weighted by its manifest |
| A trip picked at random near a home | `GroundTraffic.Pick` (`LivingGround/GameComponent_PhobosGroundTraffic.cs`) | Replaced by the deal longest due (EC12) |
| A party's arrival counted at a flat 150 silver | `LivingEconomy.Arrived`, `EconomyFigures.arrivalSilver` | Its manifest's worth instead |
| The last price step, with its sale cap | `TraderCalls.PriceFor` (`Services/TraderCalls.cs`) | Where the factor goes |
| The setting **World industry (watch only)**, on | `RadioMod.Settings.worldIndustry` | The master switch, with its label changed |

## The pieces, in build order

```mermaid
flowchart TD
  Q[Quadrum turn: the living economy closes it] --> S1[Step 1: each town's goods made and needed]
  S1 --> S2[Step 2: partners, on change only]
  S2 --> S3[Step 3: deals settled]
  S3 --> S4[Step 4: deliveries]
  S4 --> P1[Piece 1: price table, a third of the way a quadrum]
  P1 --> P2[Piece 2: trade window price, inside TraderCalls.PriceFor]
  P1 --> P3[Piece 3: stock and silver at restock]
  S3 --> P5[Piece 5: trips set out on the deal longest due near a home]
  P5 --> P4[Piece 4: the party carries a manifest from its town's spare]
  P4 -->|arrives| A[Its worth counted; the buyer's deal met]
  P4 -->|robbed, struck, lost| L[That load missing at that buyer: a shortfall]
  A --> P6[Piece 6: towns feel the change from their usual]
  L --> P6
  P6 --> Q
```

### Piece 1: the price table, and how far unseen trade reaches (moves nothing)

**What it does.** After step 4, each counted town gets a price factor for each family. Its target is `GoodsTownRule.PriceShare`, with what
is arriving counted as had, and the span set by the new setting. The town's factor moves a third of the way to its target each quadrum
[A]. So a new shortage is felt over about three quadrums, and a price fades over about three after its cause, as EC8's note asks. A town's
first quadrum starts at 1, so adding the mod moves nothing at once (IN13). The Ledger's Industry page gains a price column for the towns
the colony has heard of: "metals dear (1.14)".

**The target is the town's own goods, made against needed** [O, `wi2-price-basis`], so a steel town sells steel cheaply for good (IN23:
"cheap beside the hall that makes it"). Not taken: only the change from its usual, or half of each.

**The reach setting** (IN18; the owner made it a setting, the agent chose its steps): **everywhere**, **near you only** or **off**. Near
you only keeps deals to towns within the living economy's reach of a home. Off settles no deals, so prices follow each town's own goods
alone. Deals beyond a lowered reach end at the quadrum and are told once, not as a fault, and those towns take that day as their usual, as
[world industry's settings](../world/world-industry.md#settings-saves-and-removal-a) say.

| Files | Rule |
| --- | --- |
| **New** `src/PhobosFramework/Rules/GoodsPriceRule.cs`: `Target(made, need, arriving, span)`, `Step(was, target, share)`, `Span(step)` (a span down and one up, since the wide step is uneven; `PriceShare`'s one span becomes two) | Game-free, with tests in `tests/PhobosFramework.Rules.Tests` (shared code lives once) |
| **New** `src/PhobosRadio/Services/LivingEconomy/GoodsPrices.cs`: the table (town key to an array of factors by family), `Factor(town, family)`, and the RimPacts check, once at start-up | **One place for a regional price**, held by a new code guard `goods-price` in `config/code-guards.json` |
| `WorldIndustry.cs` step 4: build the table after deliveries | Watch only still: the test lifts nothing yet |
| `IndustryPage.cs`: the price column | UI presents; it reads the table |
| `RadioMod.cs`, `Languages/English/Keyed/PhobosRadio_Industry.xml`: the reach setting and the price-strength setting (piece 2 uses it) | Reported to the owner in the delivering reply, by the rule |

#### Piece 1 as built (18 Dec 2026)

- **[C]** `GoodsPriceRule` and `GoodsPriceTable` (Framework `Rules/GoodsPriceRule.cs`, with tests), kept in `IndustryWorld.Prices` and saved as
  `PhobosIndustry_PriceTowns` and `PhobosIndustry_Prices`; `GoodsPrices` in Signals and Society is the one place a price is asked for (guard
  `goods-price`). `GoodsTownRule.PriceShare` now calls the same `Target`, so the settling's order and the table share one rule.
- **A town's first quadrum in the table holds it at 1** [A]: the first replay run moved prices a third of the way in the very first quadrum (mean
  0.022 from 1), against the plan's "nothing moves in the first quadrum", so a town new to the table enters at 1 and steps from the next.
- The reach's "near you only" uses a new deals figure, `reachTiles`, 30 tiles from a home [A, the living region's]. Ended deals take the new
  break reason `OutOfReach`, told in one radio log line; both towns' usuals are learnt afresh, so the end counts as no change.
- **Replay [measured, PG4.rws, 469 towns, 82 quadrums, ordinary span]**: nothing moves in the first quadrum; at most **32 in 1,000** town-and-family
  pairs sit within a hundredth of an end (pass: under 100); the mean distance from 1 settles at **0.065** after about ten quadrums. The fade is the
  rule's own (a third a quadrum, about 70 in 100 of the way after three, held by the tests), since the replay's towns keep their goods.
- Watch only still: `tests/test_world_industry_watch_only.py` is unchanged, and none of its lines is lifted.

#### Piece 6 as built (18 Dec 2026)

Built before pieces 2 to 5 on the owner's word of 18 Dec 2026, so slice 3 can start (the owner chose slice 3 after pieces 1 and 6). **It needs
nothing from pieces 2 to 5** [C]: it reads each town's needs and the deals book of slice 1. Piece 4 will later add a second cause of a lack (a
load lost on the road, as a shortfall), which this piece then feels with no change.

- **Only what deals bring is felt, never what a town makes** [A]. Slice 1's share met counts a town's own makes, which follow its own output,
  so a poor harvest would have been counted twice: once in the harvest, again as goods met below usual. Each town now has a second usual,
  `BroughtUsual` (saved as `PhobosIndustry_BroughtTowns` and `PhobosIndustry_Brought`): the share of each need its deals bring. A family's usual
  starts the first quadrum a deal brings it, so a town's first deals move nothing (IN13), and the same 0.25 a quadrum learning as the share met.
- **The rule** [C]: `GoodsTownRule.OutputChange` sums each family's change from that usual times its need, held to +0.04 and -0.25 of the
  output (`FeltGainMost` below the economy's boom line, so better deals alone never make a boom; `FeltLossMost` the halls' cap) [A, both].
  `IndustryWorld.Felt` answers each town's silver, the family that moved it most, and for a lack the seller whose deal the last deliveries
  broke (with its reason) or that fell short. `IndustryTownFelt.ApplyTo` and `EconomyPlace.Feel` are the one way it reaches a town, in the
  game (`LivingEconomy.Felt`, from step 4) and the replay alike.
- **It counts beside spill, a quadrum late**, in `EconomyQuadrum.goods`; never as trade. Two new causes, `GoodsShort` and `GoodsPlenty`, come
  after the sea's in `MainCause`, named where the goods are the largest of what is left. A town's card on the Ledger says what it is short of
  and why.
- **Deal partners join the spill** by each deal's worth a quadrum, in `EconomyPlace.partners`, without adding to trade.
- **The world's hard-times line moved from 0.07 to 0.077** [A]. With piece 6 the share of town-quadrums in hard times rises a little, but the
  world's verdict by breadth is very sensitive to it: once in hard times the world stays there while towns making half the line are in them.
  The first full run doubled the world's quadrums in hard times. 0.077 holds them where they were, and **the owner kept it** [O, card `wi2-world-line`, 18 Dec 2026: "Keep 7.7, as built"]. The
  knife edge itself (the half-line rule holding the world in hard times) is worth a replay of its own later [A].
- `tests/test_world_industry_watch_only.py` lifted one line, in its own commit: the pass may call `LivingEconomy.Felt`, and nothing else
  that moves the game.
- **Replay [measured, PG4.rws, 469 towns, 82 quadrums]** (`economy-replay.py`, switch `industry.feel`: 0 without piece 6, 1 with it, 2 the goods
  alone, 3 the spill along deals alone):

| Run | Town-quadrums in hard times | In a boom | Never left ordinary | World quadrums in hard times | World's longest stay |
| --- | --- | --- | --- | --- | --- |
| Without piece 6, line 0.07 (as before) | 4.9% | 2.0% | 244 of 469 | 31 of 82 | 5 |
| With piece 6, line 0.07 | 5.5% | 2.0% | 239 of 469 | 60 of 82 | 15 |
| **With piece 6, line 0.077 (as built)** | **5.5%** | **2.0%** | **239 of 469** | **31 of 82** | **15** |

  The goods alone (switch 2) gave 5.2% and the spill along deals alone (switch 3) 5.3%, so the two halves weigh about the same. Each quadrum
  about 150 towns feel a lack and 80 plenty, about 150 to 290 silver short and 40 to 190 silver more across the world, against a world output of
  about 330,000 [measured]: small amounts, felt where deals fail. **Passes**: the share of town-quadrums in hard times is within 2 in 100 of
  today's (+0.6), booms unchanged, the world's quadrums in hard times held at 31, and the first two quadrums unchanged in every town. **Worth
  the owner's eye**: once in hard times the world now stays up to 15 quadrums, where it stayed 5.
- Not in the replay, as before: wars (no deal breaks for war there), the ground, and town sizes.

### Piece 2: prices in the trade window (EC8, IN23; moves prices)

**What it does.** At a town, or with a caravan from one, a row's price is multiplied by that town's factor for the row's family, on
buying and selling alike. The sale is still capped at that row's final buying price, last of all. **Left alone** [A, from the 17 Dec
reading]: rows of an agreed order, currency rows, trades for royal favour, Ascension Megacorp's corpse storage and trade ships in orbit
[O]. One look-up a row: a cached family index for each `ThingDef`, and the trader's town worked out once when the window opens. Nothing is
summed while the window is open.

**A visiting caravan carries the prices and stock of its faction's town nearest the colony** [O, `wi2-caravan-home`]. The game's trader
caravans keep no home town [C, to confirm in the game's code before building]. Our own road parties know their town (`from`). Not taken: an
average of its faction's towns near you; only towns and our road parties.

**The price-strength setting** (the owner chose a setting with steps from none to wide; the steps are the agent's), shown as the game's
own choice control, not a slider:

| Step | Factor runs from | Note |
| --- | --- | --- |
| None | 1 (no change) | Prices as the game makes them |
| Gentle | 0.9 to 1.1 | [A] |
| Ordinary | 0.8 to 1.2 | **Default** [O] |
| Wide | 0.6 to 1.6 | [A, EC8's wide end]. Carrying pays for anyone ([the sums](trade-price-mods.md#can-a-good-be-bought-and-sold-back-at-a-profit-sum)) |

| Files | Rule |
| --- | --- |
| `TraderCalls.PriceFor`: one call to `GoodsPrices.Factor` before the cap, on both directions | **No new patch**; the cap stays last |
| `GoodsPrices.cs`: the trader's town (a settlement; a caravan, its faction's town nearest the colony [O]; our road party by `from`) | Stands down with RimPacts on (`ModsConfig.IsActive("wowgag.rimpacts")`), and with the setting at none |
| `tests/test_world_industry_watch_only.py`: lifts "a price in the trade window" for `GoodsPrices.cs` and `TraderCalls.cs` only | On purpose, in this commit |

**Checks before it ships** [A, the 17 Dec reading's list]: nested price calls; buying and selling at one trader never paying; a currency
or favour row unmoved; an order row unmoved; the factor after the window is closed and opened again; a change of negotiator; save and
load.

#### Piece 2 as built (20 Dec 2026)

- **[C] One call, no new patch**: `TraderCalls.PriceFor` asks `GoodsPrices.TradeFactor(row)` first and multiplies the buying price by it, and the
  sale before its wanted-goods and plenty factors, so the sale cap (the row's whole buying price, read through the same chain) is still the last
  thing done. A sale our step leaves no higher than the game's needs no cap and asks for none; a sale raised is never left below the game's.
- **[C] Whose prices**: a town its own (key `t` + its ID, as the table keeps it); our road party the town it set out from (`from`); a visiting
  caravan its faction's town nearest the colony's map, found once a window [O, `wi2-caravan-home`]. The game's trader caravans keep no home
  town [C: `Pawn_TraderTracker` holds only its kind and sold prisoners]. A trade ship, or any other trader, keeps the game's prices [O].
- **[C] Left alone**: currency rows (`IsCurrency`), favour rows and trades in favour, an order's goods (`TownGoods.OrderOf`), Ascension
  Megacorp's corpse storage (`USAC_CorpseStorage`), gift mode, and a good no family sorts. Stands down with World industry off, the strength at
  None, or RimPacts on, as piece 1 built.
- **Cost [C]**: the trader's town is found once a window (by `TradeSession.deal`), a good's family once a session (a dictionary of ThingDefs);
  each row is then one array read. Nothing per tick.
- `tests/test_world_industry_watch_only.py` now watches `GoodsPrices.cs` too, with a per-file `LIFTED` table: for it alone, "a price in the
  trade window" and "a trip by road or sea" (it reads a road party's home town; it sends and changes no trip). Every other line still holds.
- **The checks before it ships** are rows 2880 to 2882 of the test list (dearer and cheaper; buying and selling back at one trader, with a
  change of negotiator, the window reopened, and a save loaded; a caravan against a trade ship). No replay was run for this piece: the factors
  are piece 1's, whose replay passed, and the plan's piece 2 replay (the best between-town carry) is reported for the owner, not judged [O].

### Piece 3: traders' stock and silver (EC9; moves stock)

**What it does.** When a town's stock is made again (`Settlement_TraderTracker.RegenerateStock`, every 30 days for a town [C]), each family's
counts are scaled by that town's spare or lack. More of what it makes, fewer of what it lacks, **never below one of a line that had some**,
so no mod's added goods vanish. Its silver follows its output against its trend, the living economy's own verdict figures. A starving town
cannot buy all your luxuries (EC9). An order's goods (`TownGoods`) are never scaled. Ships in orbit are left alone [O].

**One seam may serve towns, caravans and our road parties alike** [A, to confirm]: every one of them makes its stock through the game's
`TraderStock` set maker, with the tile and faction given. A postfix there would read the tile, find the town, and scale. **Before building,
`python scripts/query-patches.py` checks that nobody else patches it**; the 17 Dec reading found nobody on `RegenerateStock` or silver.

**Stock and silver follow the price-strength setting** [O, `wi2-stock-spread`]: half to one and a half times at its default, the game's
own at "none", so one setting says how strongly the economy is felt. Not taken: fixed figures as RimPacts has; a setting of their own.

| Files | Rule |
| --- | --- |
| **New** `src/PhobosRadio/Rules/GoodsStockRule.cs`: `CountFactor(made, need, span)`, `SilverFactor(output, trend, span)`, the floor of one | Game-free, with tests |
| **New** `src/PhobosRadio/Patches/Patch_TraderStock.cs` (a postfix; the seam named once confirmed) | A comment says what it changes and why |
| `tests/test_world_industry_watch_only.py`: lifts "a trader's stock" for the patch and `GoodsPrices.cs` only | On purpose |

#### Piece 3 as built (20 Dec 2026)

- **[C] The seam is the game's one stock maker**, `ThingSetMaker_TraderStock.Generate` (a postfix, `Patch_ThingSetMaker_TraderStock_Generate`, in
  `Services/LivingEconomy/Patch_TraderStock.cs`: patches here live beside their services, so the plan's `Patches/` folder was not made). A town's
  restock, a visiting caravan, a visitor's small trader, our road parties and trade ships all make their stock through it. **No other active mod
  patches it** in the owner's game (`query-patches.py who "ThingSetMaker_TraderStock.*"`, 20 Dec 2026); RimPacts patches it twice (its grand stock
  and its silver), and RimPacts is off there. The stock is changed by `GoodsPrices.Restock`, the one place, and the patch is one line.
- **[C] Whose goods**: as piece 2's prices. A town making its own stock (a settlement of that faction on the tile); our road party, found on the
  tile, its home town; anything else of a faction, its faction's town nearest the tile it was made for (the colony's map, for a caravan). An
  orbital trader kind keeps the game's stock [O]. A town not in the price table yet keeps the game's stock and silver.
- **Counts follow the town's price for a family, not its raw goods** [O, the owner's "I agree with your leans", 20 Dec 2026; `GoodsStockRule.CountFactor`]: a price at its span's dear end gives the
  stock span's low end, at its cheap end the high end, in proportion between. Since prices enter a third of the way a quadrum, so does stock, and
  adding the mod moves nothing at the first restock (IN13). The plan's `CountFactor(made, need, span)` would have moved stock at once.
- **The stock span follows the price strength** [O, `wi2-stock-spread`], steps [O, the agent's, agreed in the owner's "I agree with your leans", 20 Dec 2026]: None 1, Gentle 0.75 to 1.25, **Ordinary 0.5 to 1.5** (the
  owner's), Wide 0.35 to 2.
- **Silver** [O, the owner's "I agree with your leans", 20 Dec 2026; `GoodsStockRule.SilverFactor`, `SilverPerGap` 5]: 1 + 5 × the town's gap from its trend (`EconomyRule.Gap`, the living economy's own), held to the
  stock span. A town 10 in 100 below its trend holds half its silver at Ordinary. A town with no trend yet keeps the game's. **Stands down with
  RimPacts on**; stock by family still applies, as the plan says.
- **Never below one of a line that had some** (a line is every thing of one good in the stock). Fewer is taken from a line's last stacks; more fills
  its stacks to their limit, then adds stacks of the same good and material, **only for goods that stack and have no quality** [O, the owner's "I agree with your leans", 20 Dec 2026]: a new rifle would
  need its quality and condition rolled. Living things and goods of no family stay as made. An order's goods never pass through here.
- **Cost [C]**: one pass over a stock as it is made (tens of things), only when it is made; nothing per tick.
- `tests/test_world_industry_watch_only.py` lifts "a trader's stock" for `GoodsPrices.cs` alone.
- **Replay**: none run. The plan's check (no town's silver below half or above one and a half at Ordinary) holds by the rule's own clamp, held by
  `GoodsStockRuleTests`. A world-wide count of towns by silver factor is worth adding to `economy-replay.py` later [A].
- Test row 2883.

### Piece 4: parties and ships carry real goods (IN19; moves loads)

**What it does.** A road party sets out with a **goods manifest**: by family, its worth in silver and its weight in kilograms. The manifest
comes from the deal it serves (piece 5), or, for a trip with no deal, from its town's spare. It is taken out of that spare, so the town has
less to offer until the next quadrum. When the party arrives, its manifest's worth is counted in place of the flat 150 silver, and its
deal's delivery for the quadrum is met by that much. **If it is robbed, struck or lost, that load is missing at that buyer**: an
`IndustryShortfall` for that buyer and family, passed on as any shortage. It is told once in the radio log where the colony knows a town of
it: "the foundry at Evene waits for the steel the raiders took" [A]. Met on the road, its stock is weighted by its manifest, so a party
carrying metals sells metals.

**Ships too, in this slice** [O, `wi2-ship-holds`]. A coaster's five holds are filled from her port's spare by family, summed by each
family's ship kind, in place of `CargoRule`'s ordinary mix, whenever world industry runs.

| Files | Rule |
| --- | --- |
| **New** `src/PhobosFramework/Rules/GoodsManifestRule.cs`: `GoodsManifest` (family to silver and kilograms, one saved line), `FromDeal`, `FromSpare`, `Lost(manifest, buyer)` to shortfalls, `ToCargo(manifest, families)` | Game-free, with tests; one manifest model for road and sea |
| `WorldObject_PhobosRoadTraveller` (Framework `WorldMap/RoadTravellers.cs`): a saved manifest line, key `PhobosRoad_Goods`; `MakeGoods` weighted by it | **Stable saved key** |
| `LivingEconomy.Arrived` and the robbed and struck paths: the manifest's worth; a lost load to the industry book | `EconomyFigures.arrivalSilver` stays as the fallback for a party with no manifest (an older save's) |
| `LivingEconomy.Cargo.cs`, `GameComponent_PhobosSeaTraffic.cs`: the holds from families [O] | One grouping: each family names its ship kind |
| The party's panel: "carrying metals and parts, about 640 silver" | UI presents |

#### Piece 4 as built (20 Dec 2026)

Built in Framework 0.818.0 and Signals and Society 0.530.0, on the owner's go for the slice. What differs from the plan above, each the
agent's choice [A] for the owner to revise:

- **A load with no deal is taken from the spare less what that town's parties on the road carry now**, worked out as each party sets out
  rather than saved apart, so the spare is "taken" while its load is on the road and given back when it arrives or is lost, not held until
  the next quadrum.
- **An arrival counts the load's worth; the deal's delivery in the sums is not changed by it.** Deliveries stay the quadrum's sums
  (slice 1), so a party's arrival is never counted twice; only a **loss** reaches the book, as a shortfall at the buyer.
- **A party carries a deal's share: the quadrum's kilograms over two trips** (`tripsPerQuadrum` 2), held to 300 silver and 600 kg
  (`mostSilver`, `mostKilograms`); from a spare, a tenth of it (`spareShare`). Its stock is weighed by its load within half to twice the
  ordinary (`leastStock`, `mostStock`). All in `IndustryDealFigures.manifest` [A].
- **Ships take only the mix from the spare.** Her total still follows her port's gap and her food the harvest (LR47), nothing is taken from
  the spare, and a ship carries no manifest, so a ship lost at sea passes on no shortfall.
- **A party on the road from before** carries nothing and counts the old 150 silver (`arrivalSilver`), as the plan says.

**Replayed on the owner's save** (PG6, 469 towns, 83 quadrums, one home): 2 pairs of towns near home have a deal a party could carry,
every quadrum; a deal load near home is worth about 11 silver (most 13), and none reaches the cap. That is far below the 150 an arrival
counted before: the owner's question is card `road-loads-weight`. The towns' quadrums in hard times (5.58%) and boom (1.94%) are unchanged,
as the replay counts no arrivals. **The sea replay finds no coaster lanes near this home** (it lies inland), so the holds change nothing
on this save.

### Piece 5: trips follow the deals (EC12, IN18; moves trips)

**What it does.** `GroundTraffic.Pick` no longer picks at random. Among the deals between towns near a home (the living region's 30 tiles
[C]), the one with **the delivery longest due** sends a party, when a road way within the trip length exists. The tie is broken by the
world's seed and the pair, as IN3 does. A weekly run (LR36) is a standing deal. It starts from one, lasts while the deal does, and ends
when the deal breaks, with the reason told as today. **The number of parties at once stays the setting's**: none, few, some or many
(`groundTraffic`, Few by default). This piece only says *which* trips set out.

**Its dice go: honest runs** [O, `wi2-route-dice`]. Today a run's day is jittered, its length rolled, and one week in twenty it does not
come "for no reason" [C: `GroundHabits`, `groundTrafficRouteMissChance`]. From piece 5, an absence comes only from a real cause (the town
hurt, the deal broken, nothing spare), the day comes from a seed of the run and the week, and the length is the deal's. The miss chance
`groundTrafficRouteMissChance` is retired from the rules Def. Not taken: keep the missed week with a written reason; leave them for later. The road talk's line (LR38)
is words, not an outcome, and also takes the seed [A].

| Files | Rule |
| --- | --- |
| **New** `src/PhobosRadio/Rules/TripDemandRule.cs`: `Next(deals, near, now)` (longest due first, seeded tie), `RunDay(seed, week, every)` | Game-free, with tests |
| `GameComponent_PhobosGroundTraffic.cs`: `Pick` from the deals; `NewTrip` passes the deal on | The living region's rows LR32 and LR36 change: **that record's status line and rows are updated in the same commit** (EC12: "with that record") |
| `GroundHabits.cs`: runs from deals; the dice taken out [O] | |
| `tests/test_world_industry_watch_only.py`: lifts "a trip by road or sea" for `TripDemandRule.cs` and the two traffic files only | On purpose |

#### Piece 5 as built (20 Dec 2026)

Built in Framework 0.823.0 and Signals and Society 0.531.0, on the owner's go for the slice and their card `wi2-route-dice`. What differs
from the plan above, each the agent's choice [A] for the owner to revise:

- **A pair just served waits its share of the quadrum** (a quadrum over `tripsPerQuadrum`, 2: about 7.5 days) before it is due again.
  Without it, the few pairs near a home sent party after party, each carrying half a quadrum's deal: on the owner's save, 3.5 times what
  the deals hold.
- **When no deal near a home is due, a party goes with its town's spare**, its towns chosen by the seed and the hour. The plan kept the old
  pick only for a book with no deal near a home; with the wait above, that left most of the road's places empty.
- **Deals due and none able to go this hour** (a town hurt, no way open, the three longest due tried): nobody sets out in their place, so
  the next hour tries them first again. Each hour searches at most three ways.
- **A run's day** is `SkyTrafficRule.Next`'s with the seeded share of the run and the week in place of the roll; its first hour and, for a
  run with no deal, its length (30 to 60 days) come from the run's seed too. A run's seed is its two towns.
- **A missed week's causes**: a town hurt or held (as before), no road open (`WhyNoWay`, which was "Nobody knows why"), or nothing to
  spare (`WhyNothingSpare`). **An empty load is no trip**, for a run or otherwise.
- **The pairs served** are saved, a tick each (`PhobosRadio_GroundServed`), and pairs not served for a year are let go once the record
  passes 64.

**Replayed on the owner's save** (PG6, one home, 83 quadrums; the replay sends a party an hour at most, three at once, at 12.1 tiles a
day, with no roads or hurt towns): both deal pairs near home are served about twice a quadrum, about 41 silver of deal goods a quadrum
between them; the **longest any pair waited was 8.4 days**, and **none waited a year**, so the plan's pass holds. The other places go to
about 40 parties a quadrum carrying spare goods, about 2,000 silver: with the deal parties, about a third of the 6,600 silver a quadrum
the old 150 silver an arrival counted (card `road-loads-weight`).

### The owner's answer on road loads (20 Dec 2026)

**Keep what they carry** [O, card `road-loads-weight`, the agent's lean]: a party counts the worth of the goods it carries, with no
floor of 150 silver and no larger loads, so road trade near the owner's inland home counts about a third of what it did. Nothing in
pieces 4 and 5 changes.

**With it, a new direction** [O], in the owner's words: "We will need to introduce not only vehicular trade but also trade by aircraft
and also shipping as viable options given all three depending on what is appropriate for a given town when it comes to those, for trade
that counts in this regard." So the trade that counts toward a town's figure is to come by three more ways besides parties on foot and
pack animals:

- **By vehicle**: towns sending loads by truck or wagon along roads, faster and heavier than a party on foot.
- **By aircraft**: towns with an airstrip or the tech for it flying light, dear goods. Nothing of world industry flies yet (slice 4
  has an aircraft only as a way to survey a mine).
- **By ship**: coasters already sail between ports (LR47), but they take only the mix from the spare and carry no manifest, so a
  ship's load does not yet count as a party's does.

**Which ways a town uses depends on the town** (its tech, roads, coast and wealth). This is not designed yet: it needs a design, and
the owner's go, before any slice is built.

### Piece 6: deals felt in towns' fortunes (IN18, IN22; moves verdicts)

**What it does: only the change counts** [O, `wi2-verdicts`]. A town whose goods are met below its usual loses that
lack's worth from its output for the quadrum. One met above gains it, capped. The cause is named ("short of metals since Evene's road was
cut"). Deal partners count as trade partners for EC4's spill, so a shortage spreads a quadrum late and weaker at each step (IN22), along
real deals. The deals' own worth is not added as trade, so the world's output does not rise on the day it is built.

**It ships only if the replay holds the world's share of hard times where it is** ([below](#replay-checks)).

| Files | Rule |
| --- | --- |
| **New** in `GoodsTownRule.cs` (or its own rule file): `OutputChange(change, needs, cap)` | Game-free, with tests |
| `LivingEconomy.cs`: one more cause in the quadrum's close (`EconomyCause.GoodsShort`, `GoodsPlenty`), and deal partners into `EconomyPlace.Partnered` | The economy's own spill rule, never a second one |
| `tests/test_world_industry_watch_only.py`: retired here, or kept for the Ledger page alone | Slice 2 is then whole |

## What each piece moves, and what still only watches

| After piece | Moves | Still only watches |
| --- | --- | --- |
| 1 | Nothing (a column on the Ledger page) | Prices, stock, trips, verdicts |
| 2 | Trade window prices at towns and their caravans | Stock, silver, trips, loads, verdicts |
| 3 | Stock counts and silver at restock | Trips, loads, verdicts |
| 4 | What parties and ships carry, and what a lost one costs its buyer | Which trips set out, verdicts |
| 5 | Which trips set out, and the road runs | Verdicts |
| 6 | Towns' output, through change from their usual, and the spill along deals | Nothing of slice 2; halls are slice 3 |

## Settings

| Setting (its label in the settings window) | What it does | Default | Who chose |
| --- | --- | --- | --- |
| **World industry** (today "World industry (watch only)"; key `worldIndustry` kept) | The master switch for all of it | On | Kept [O, slice 1]; the label's change is the agent's [A] |
| **How far unseen trade reaches** (new, key `worldIndustryReach`) | Everywhere, near you only, off | Everywhere | The owner made it a setting [O]; the steps are the agent's [A] |
| **How strongly prices move** (new, key `economyPriceSpan`) | None, gentle, ordinary, wide; stock and silver follow it [O, `wi2-stock-spread`] | Ordinary (0.8 to 1.2) | The default is the owner's [O, EC8's card 10]; the steps are the agent's [A] |
| **Ground traffic** (unchanged) | How many parties at once | Few | Unchanged |

**Every piece that adds a setting says so in its delivering reply**: the mod (D'thorga Signals and Society), the label, what it does, its
default, and where it is. `python scripts/mod-settings.py changes --since REV` lists them. **No setting of its own for stock** [A]: the
price-strength step "none" turns prices off, and stock and silver with it [O, `wi2-stock-spread`].

## Save effects

- **Safe to add to a running game.** Prices start at 1 and move a third of the way each quadrum. A party already on the road has no
  manifest and counts the old 150 silver when it arrives.
- **New saved lines** [sum]: each town's price factors, one readable line of about 20 figures (about 150 bytes a town, **about 70 KB in the
  owner's world** of 469 towns). A party's manifest is one line each, for a dozen parties at most. A run keeps its deal's key. Keys are
  prefixed `PhobosIndustry_` and `PhobosRoad_`, stable from the first commit.
- **Turned off while playing**: prices and stock return to the game's at once, since the table is cleared. Loads already on the road arrive as
  carried. Turned on again, prices enter a third of the way a quadrum, as at first.
- **Removal**: nothing of slice 2 is a thing on a map. The saved lines are ignored once the mod is gone. A party on the road goes with its
  world object, as today.
- **An older save of ours loads**: a town with no price line starts at 1; a run with no deal key ends at its old length, as built.

## Performance

`src/PhobosRadio/AGENTS.md`: performance first. The cost is written before building [A, sum], and it is measured by `perf.py` on the
owner's colony after each piece (asked first, the game saved first).

| Work | When | How much |
| --- | --- | --- |
| Per tick, per frame | Never | Nothing |
| The price table | Once a quadrum, in step 4's hour | 469 towns × 20 families: 9,380 small sums, well under a millisecond [sum] |
| A trade window row | Each time the game asks (many a frame) | One array read: a cached family index and the town's factor array, found once when the window opens |
| Stock and silver | At each restock (a town every 30 days, only where someone trades) | One pass over the made stock, tens of things |
| A manifest | When a party sets out (at most one an hour) | A few sums |
| The trip pick | Once an hour, as today | The deals near homes (dozens), longest due first; the road way kept for the session, as today |
| Verdicts (piece 6) | In the economy's quadrum close | 20 figures a town, beside what it already sums |
| Start-up | Nothing new | The families are already sorted (slice 1) |

**The save grows about 70 KB** in a save of about 372 MB [sum].

## Replay checks

`python scripts/economy-replay.py` runs the same rules over the owner's newest save's whole past, before each piece that moves
something. It gains these reports [A]:

| Piece | What the replay must show | Pass |
| --- | --- | --- |
| 1, 2 | Each town's factors quadrum by quadrum; how many town-and-family pairs sit at the span's ends; the mean distance from 1 | Fewer than 1 in 10 pairs at an end in ordinary times [A]; **nothing moves in the first quadrum** |
| 1 | How long a price takes to fade after its cause | About three quadrums |
| 2 | The best between-town carry near the colony, by the break-even sum | Reported for the owner, not judged: the owner allows it [O] |
| 3 | Silver factors across the world | No town's silver below half or above one and a half at ordinary [A] |
| 4, 5 | The deals near homes that would get a party, and how long each waits | Every deal near a home served within its year [A] |
| 6 | The world's share of hard times, and of booms, against the run without piece 6 | **Within 2 in 100 of today's** [A]; the first quadrum unchanged (IN13) |

`python scripts/sea-replay.py` checks that ships' holds by family change no ship's held-in-port or turned-back count.

## Test rows

For the owner's test list (`docs/development/in-game-test-pass.md`), one row each, with a `Seen.Note` key against each in
`config/test-evidence.json`, in the piece's own commit [A]:

| Piece | Row | Seen key |
| --- | --- | --- |
| 1 | The Ledger's Industry page shows a price for a heard-of town, and the reach setting's three steps change the deals it shows | `radio.industry-prices` |
| 2 | Buying at a town short of a family costs more than at one that makes it, within the setting's span | `radio.industry-price` (variant: dear, cheap) |
| 2 | At one trader, buying then selling the same good never pays | (by hand) |
| 2 | A caravan from a town carries its prices; a trade ship in orbit does not | `radio.industry-price` (variant: caravan) |
| 3 | A town short of food stocks less food, and a poor town has less silver | `radio.industry-stock` |
| 4 | A road party's panel says what it carries; robbed, its buyer's shortfall is told in the radio log | `radio.industry-load` (variant: arrived, lost) |
| 4 | A coaster's holds follow her port's goods | `radio.industry-load` (variant: ship) |
| 5 | Parties near home go between towns that have a deal; a run ends when its deal breaks, with the reason | `radio.industry-trip` |
| 6 | A town's card names a goods shortage as a cause of its hard times | `radio.economy-measured` (variant: goods) |

## Order of the work, and who waits on what

- **Pieces 1 to 3 need nothing new from other records.** Piece 2 waits only on its checks.
- **Pieces 4 and 5 touch the living region** (LR32, LR36, LR47): that record is updated in the same commits.
- **Slice 3 ("Towns act", `world-industry-slice-3.md`, being planned beside this one) waits on pieces 1 and 6**: halls change what a town makes,
  so its prices and fortunes must already follow its goods. **Slice 4 ("Places") waits on pieces 4 and 5**: a mine's output reaches
  buyers by deals, carried by parties. **Proposed** to the sessions planning them, 18 Dec 2026; slice 3's plan puts its order to the owner as its own card
  (`wi3-before-slice-2`), since nothing in slice 3's code calls slice 2's. **The owner chose this order** on that card, 18 Dec 2026: "After
  slice 2's prices and fortunes".
- **Versions**: each piece raises the middle number of D'thorga Signals and Society, and of D'thorga Framework where it adds a rule.

## Owner choices and agent choices

| Choice | Whose |
| --- | --- |
| Prices by goods, with the 0.8 to 1.2 span as a setting's default | Owner [O, EC8's card 10] |
| Carrying between towns may pay | Owner [O, `ec-carry-profit`] |
| Towns and their caravans move; ships in orbit do not | Owner [O, `ec-which-traders`] |
| Unseen trade by sums, with how far as a setting | Owner [O, world industry's cards] |
| Honest data, not dice | Owner [O, the shared rule] |
| The six pieces and their order; a third of the way each quadrum; the setting steps; the floor of one in stock; the new rule files | Agent [A] |
| What sets a price, a caravan's home town, how far stock moves, ships' holds, the road dice, verdicts | Owner [O, the six `wi2-` cards, below]; each took the agent's lean |
| Piece 3: stock follows a town's price factor for a family, not its raw goods; extra stock only for goods that stack and have no quality (others only reduced); silver 5 × the town's gap from trend, stock steps None 1, Gentle 0.75 to 1.25, Ordinary 0.5 to 1.5, Wide 0.35 to 2 | Owner [O, "I agree with your leans", 20 Dec 2026]: the agent's leans, agreed |

## The owner's answers (18 Dec 2026)

Asked by question cards on D'thorga Companion's Decisions page; the owner took the agent's lean on every one. [O]

| Card | The question | Chosen | Not taken |
| --- | --- | --- | --- |
| `wi2-price-basis` | What sets a town's price for a family | **Its own goods, made against needed** | Only the change from its usual; half of each |
| `wi2-caravan-home` | Whose prices and stock a visiting caravan carries | **The nearest town of its faction** | Its faction's towns near you, averaged; only towns and our road parties |
| `wi2-stock-spread` | How far stock and silver move | **They follow the price-strength setting** | Fixed figures, like RimPacts; a setting of their own |
| `wi2-ship-holds` | Ships' holds by family in this slice | **Yes, in this slice** | Later, on its own |
| `wi2-route-dice` | The road runs' dice, now that piece 5 touches them | **Honest: real causes and seeds** | Keep the missed week with a reason written; leave them for the living region |
| `wi2-verdicts` | How deals reach towns' fortunes | **Only the change from its usual** | Each deal's whole worth as trade; not in slice 2 |
| `wi2-world-line` | Where the world's hard-times line sits, now towns feel their deals | **Keep 7.7 in 100, as built** | Back to 7 (the world in hard times 60 of 82 quadrums); rework the world's verdict |

### The slice's go (19 Dec 2026)

No record or commit quoted the owner's go for pieces 1 and 6, so a card asked what it was and whether it covered the rest. **The owner's
answer, card `wi-s2-go-words`: "Go for the whole slice"** [O], not the agent's lean (that it covered pieces 1 and 6 only). So a session
may build pieces 2 to 5, one at a time and in their order, with no further go.

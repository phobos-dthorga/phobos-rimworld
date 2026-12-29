# The living economy: five new directions (10 Dec 2026)

**Status (10 Dec 2026):** WF1 to WF6 (frost loss and forecasts as a trade) and the whole almanac, AL1 to AL6 with its book, built (Radio 0.379.0 to 0.381.0, Framework 0.581.0 to 0.583.0: [as built](#as-built-frost-and-the-almanac-10-dec-2026), [forecasts](#as-built-forecasts-as-a-trade-10-dec-2026)); AL4 reads the year on the trade net's radio log until the broadcast station and the weather almanac (WX11) exist; the planting calendar, PC1 to PC3, built (Framework 0.591.0, Radio 0.383.0: [as built](#as-built-the-planting-calendar-10-dec-2026)); people leaving hard times, PL1 to PL3, built (Framework 0.594.0, Radio 0.386.0: [as built](#as-built-people-leaving-hard-times-10-dec-2026)); the what-if page, WI1 to WI3, built as D'thorga Companion's plugin D'thorga What If (Companion 0.170.0, kit 1.231.2: [as built](#as-built-the-what-if-page-10-dec-2026)); crop insurance, CI1 to CI5, built (Framework 0.602.0, Radio 0.391.0: [as built](#as-built-crop-insurance-10-dec-2026)); supply contracts, CC1 to CC5, built (Framework 0.603.0, Radio 0.392.0: [as built](#as-built-supply-contracts-10-dec-2026)), CC6 waiting for our own powder chemicals; coastal trade by sea, ST1 to ST3, built (Framework 0.609.0, Radio 0.396.0: [as built](#as-built-coastal-trade-by-sea-11-dec-2026)), and ST4 is designed as [living region's section H](../world/living-region.md#h-traffic-at-sea-11-dec-2026-lr39-to-lr46-built-whole-by-13-dec-2026). The owner answered all 14 questions the same day ([the owner's answers](#the-owners-answers-10-dec-2026)): **where an answer differs from a section below, the answer wins.**

**Where it came from:** the agent proposed five directions for [the living economy](../world/living-economy.md) on 10 Dec 2026, after its slice 1,
the tuning replay tool and "the world by breadth" were built. The owner: "write them down as a design guide for other sessions to
implement". [O] Nothing here has the owner's go to build; each direction waits for its questions to be answered first.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read
in our code or the game's, with the file named; **[measured]** from a tool run on a save; **[gen]** general knowledge, unsourced, to be
checked before a figure is used.

## Read this first

- **Honest data, never dice** [O, the shared rule in `external/phobos-modkit/rules/designs.md`]. Every effect below comes from a measured
  cause. **Gotcha: MA33's "frost sent on" rolls today** [C]: `WeatherByRadio.FrostForeseen` saves a town's crop with
  `Rand.Chance(FrostSaveOdds * share)` (`src/PhobosRadio/Services/WeatherByRadio.cs`, 50 in 100 straight downwind). WF replaces that roll
  with the economy's own measure; it is the "existing dice follow the rule when next touched" case.
- **Gotcha: the economy's harvest has no frost in it yet** [C]. `EconomyRule.Growth` and `HarvestShare`
  (`src/PhobosFramework/Rules/EconomyRule.cs`) count growing temperature only: a killing frost costs a day's growth and nothing more. A
  warning cannot save what is not measured, so **WF1 (frost loss) comes before any forecast is sold**.
- **A town's temperature ahead is exactly knowable** [C]: the game's tile temperature is its seasonal curve plus a day-to-day swing worked
  out from the tile and the time (`TileTemperaturesComp`), and the replay tool already recomputes it for every past day. **What is not
  knowable off a map**: rain, storms and cold snaps (the game simulates no weather off a map). So **forecasts sold to towns are about
  temperature and frost only** [A]; rain forecasts stay on the colony's own maps.
- **The storyteller rule** (`src/AGENTS.md`): none of the five sends, sizes, brings forward or cancels a threat. Chemical contracts to towns
  at war (CC) sell goods; they never start, lengthen or end a war.
- **No value from nothing** (MD18's balance rule): insurance premiums (CI) and forecast fees (WF) are priced so the colony cannot farm them
  for a profit above the vanilla economy's returns.
- **Radio: performance first** (`src/PhobosRadio/AGENTS.md`): every row below states its cost; nothing runs per tick; work happens on a day,
  a quadrum, a year or an event, over towns the economy already visits.
- **Every game from the start** (the shared rule): each idea's sums are game-free rules in `src/PhobosFramework/Rules/` beside
  `EconomyRule`, tested with xUnit; RimWorld's tiles, Defs and letters stay in adapters.
- **Owner questions are listed per idea** for `config/decisions.json`; a session answers them there before building.

## What every idea reads [C]

| Piece | Where | What the ideas take from it |
| --- | --- | --- |
| Town measures and turns | `src/PhobosRadio/Services/LivingEconomy/LivingEconomy.cs` (`Hourly`, `Sample`, `Turn`, `Heard`, `Weekly`, `NewsLines`) | A town's day, its quadrum, whether it is heard |
| The rules | `src/PhobosFramework/Rules/EconomyRule.cs` (`EconomyFigures`, `EconomyQuadrum`, `EconomyPlace`, `EconomyCause`) | Output, trend, gap, verdicts, causes, partners' shares |
| The figures | `RadioRulesDef.economy` (`Rules.xml`) | Every [A] figure is a field there |
| Forecasts | `src/PhobosFramework/Rules/ForecastRule.cs` (`Skills`, `Best`, `Chart`, `Neighbour`), `src/PhobosFramework/Forecasts/` (`FrostWarning.Foreseen`, `MapComponent_PhobosForecast`) | A station's skill for each distance ahead |
| Weather by radio | `src/PhobosRadio/Services/WeatherByRadio.cs` (MA33), `PrevailingWindRule` | Who is upwind and downwind; the HF chart |
| Credit union | `src/PhobosRadio/Services/CreditUnion.cs`, `CreditUnion.Loans.cs`, `CreditUnionMail.cs`, `src/PhobosRadio/Rules/LoanRule.cs` | Accounts, vaults, statements by mail, hardship |
| Town money and trade | `src/PhobosRadio/Services/TownSavings.cs`, `TownHappenings.cs`, `src/PhobosFramework/Mail/MailTies.cs` | Savings, events a town remembers, closeness |
| Traffic | `src/PhobosRadio/Services/LivingGround/GameComponent_PhobosGroundTraffic.cs` | Trade that really moved |
| The sea | `src/PhobosFramework/Rules/SeaRule.cs` (WB1) | Waves at any place and hour |

## The owner's answers (10 Dec 2026)

Answered on the Decisions page, all 14 [O]. **Three differ from the agent's lean** (marked ⚠); a session building that row follows
the answer, not the [A] text further down.

| Question | Answer [O] | Agent's lean |
| --- | --- | --- |
| How the station's skill limits a forecast | **Both**: a reach in time for towns, WX1's draw kept for the colony's own maps | Same |
| How a town pays for a forecast | ⚠ **A flat yearly fee**: steady silver, whatever the year brings | A share of the measured saving |
| Forecasts replace MA33's frost roll | **Yes**, when forecasts are built | Same |
| Where the almanac lives | **A Ledger page and a book item** | Same |
| Almanac years kept | ⚠ **The last 20** | All |
| Who names the year | **Our rule, and the player may rename it** | Same |
| How a contract's request arrives | **A letter that answers back** (our mail) | Same |
| Supplying one side of a war | **Costs goodwill only for war goods** | Same |
| Powder chemicals | **Wait for our own** (CH11, CH13) | Same |
| When sea trade starts | **After ships that call (WB48)** | Same |
| Other factions' coastal ships (ST4) | **Yes, a design of their own**, as a living-region row | Same |
| Who can be insured first | ⚠ **Both the colony and towns, at once** | The colony only |
| What the colony's policy measures | **Its tile's harvest share**, as towns' is | Same |
| Premium margin | **0.25**, tuned with the replay tool | Same |

**What the three changes mean for a build** [A]:
- **A flat fee** still must be honest: a town signs up only while forecasts have measurably saved it something over the past
  years (the measured saving decides whether it keeps paying, not how much), and a station whose forecasts saved nothing loses
  the contract at renewal. The fee is set once a year from the town's size and means.
- **20 years kept**: the oldest year is dropped when a 21st is written; the book item a colonist holds keeps its own text.
- **Towns insured too**: a town buys cover from the credit union in good times, from its vault; a payout in a bad year goes into
  its vault, so the insurance shows in its recovery. Premiums from the replay's measured risk for each town, the 0.25 margin on top.

## Weather forecasts as a trade good (WF)

**The idea:** the colony sells frost forecasts to farming towns by radio. A town warned in time loses less of its harvest, **only if the
forecast was right**; the economy measures what was saved, and the town pays in silver or goodwill. [A]

**Four questions.** **Lets** a colony with a good station earn from it, and be needed. **Stops** nothing. **Changes** what a weather station,
balloons and an HF set are worth to a trading colony. **Noticed by** the towns warned (their harvest, goodwill, closeness), the Ledger
(a "frost saved" cause), the radio log, and the forecaster's name (WX17).

### How it works

1. **The truth** [C]: for each town, the game's own temperature at its tile, for any hour ahead (seasonal curve + `OffsetFromDailyRandomVariation`
   + world conditions active now). A frost is a low below the kill line of the usual crop (the game's default plant, lowest growth 0 °C; the
   weather station's frost rule, `ForecastRule.FrostShare`).
2. **What the colony can see**: its station's skill for that distance ahead, scaled by how far the town is from the station and how straight
   upwind the station's own help lies [A]. **Without dice** [A, owner question WF-a]: a skill becomes a **horizon**, not a chance. A forecast
   sees every frost up to its horizon (for example a full station: a day ahead at the town's own tile within 10 tiles; halved past 25 tiles),
   and nothing beyond. A temperature forecast for a far tile cannot be "wrong" in the game's terms, so **wrongness comes from the horizon
   and from world conditions that start after it was sent** (a volcanic winter beginning tonight): a promised calm night that froze.
3. **Sending it** costs a radio contact by the ordinary link sum: no path, no forecast.
4. **What it saves** (WF1, WF3): a frost day costs a town a share of the quadrum's harvest; a warned frost costs less.

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| WF1 | **Frost loss in the harvest** [A]: a growing-season day whose low is under the kill line takes a share of the quadrum's harvest (e.g. 0.15 of the quadrum's expected growth per frost night, capped) in `EconomyQuadrum`, a new cause `Frost` | **Changes** a cold spring from "slow" to "lost". **Noticed by** the Ledger's causes, the replay tool (which can measure it over a save's past at once) | One more comparison in `Sample` per town a day | None by itself; it moves verdicts, so **re-run `economy-replay.py`** before shipping |
| WF2 | **The forecast service**: a town of the colony's ties that farms (harvest share mattered in the last 8 quadrums) can subscribe by letter; the colony's station forecasts its tile each evening | **Lets** a trading colony sell skill. **Noticed by** the town's operator | One temperature sum per subscriber an evening, only for homes with a station | None |
| WF3 | **Warned frost costs less** [A: a warned frost night costs half of WF1's share], **only for frosts inside the horizon**. Replaces MA33's `Rand.Chance` with this measure | **Stops** a lucky roll from saving a crop no one saw coming. **Noticed by** the town (a remembered happening, `TownHappenings`) | Per frost, per subscriber | None |
| WF4 | **Payment from what was saved**: at the quadrum's turn, the silver the warnings saved (WF1's share × the town's harvest part of output) is measured; the town pays a share of it [A: one third], from its savings, or goodwill if it cannot | **Changes** a forecast from a favour into a trade. **Noticed by** the credit union (paid into an account), the town's savings | Once a quadrum a subscriber | Low |
| WF5 | **Trust by record**: a town keeps the colony's forecasts against what came (hits, misses, calm nights promised that froze). A miss lowers what it pays and, after several, it cancels | **Changes** a careless operator's standing. **Noticed by** the town, WX17's forecaster's name, the social log | A few saved counts a tie | Low: lost income and a little goodwill, shown on the Ledger |
| WF6 | **Reach is the radio's**: a subscriber out of reach that evening gets no forecast and pays nothing for the night | **Changes** why an HF set and a mast matter | The link sum, already kept | None |

**New:** a `ForecastTradeRule` (game-free: horizon from skill and distance, saved silver, payment, trust), a subscriber list on mail ties,
the `Frost` cause. **Cost:** an evening pass over subscribers (a handful), a frost check folded into `Sample`. **Save:** a few numbers per
subscriber on its tie (`MailFactsRule.Long`, as `frostAt` is). **A next game needs:** places with a temperature it can compute ahead, a
crop's kill line, and a way to reach them.

**Questions for the owner:**

| Id | Question | Options | Lean and why |
| --- | --- | --- | --- |
| WF-a | How does skill limit a town forecast? | A horizon, no dice · WX1's thread-loss draw, as on the colony's map · Both: horizon for towns, draw for the colony's own weather | **Horizon for towns, WX1 kept for maps**: temperature off a map is fully computed, so a draw would add dice where the game holds the data |
| WF-b | How is a forecast paid? | A share of the measured saving · A flat yearly fee · Goodwill only | **A share of the saving**: it is honest, and a bad year for forecasting pays little |
| WF-c | Does WF3 replace MA33's roll now? | Yes, when WF is built · Leave MA33 as it is | **Yes**: the shared rule asks dice to go when next touched |

## A yearly almanac (AL)

**The idea:** each game year, the world's measured story is written up: a named year ("The Year of the Long Frost"), the worst-hit towns,
the longest boom, wars and their cost. **Every line points to its measured cause.** [A]

**Four questions.** **Lets** a player read their world's past as a story, and look up when a town last starved. **Stops** nothing.
**Changes** what the economy's history is for: told, not only graphed. **Noticed by** the Ledger, the radio station's news, the colony's
bookshelf (an item), towns that trade almanacs.

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| AL1 | **The year's facts**: at the year's last quadrum turn, from the economy's saved history (40 quadrums): the deepest gap, the longest run of each verdict, causes counted by kind, towns fallen, wars' days, nuclear strikes | **Noticed by** AL2 to AL4 | One pass over saved history, once a game year | None |
| AL2 | **The name of the year** [A]: from the largest cause world-wide by measured output lost or gained ("of the Long Frost", "of the Burning Roads" for robbed trade, "of Plenty"). A rule table, no dice; ties broken by a fixed order | **Lets** a player say "that was the frost year" | Trivial | None |
| AL3 | **The almanac page**: a Ledger page by year, each line clickable to the town and quadrum that caused it; and a book item on the colony's shelf, readable, made at the year's end if a home has a radio desk heard from the region [A] | **Noticed by** readers (a small joy of reading, as books already give) | Drawn only while open | None |
| AL4 | **The year on the air**: the radio station's region news ([E. with your own station](../world/living-region.md#e-with-your-own-station), [the broadcast station](../radio/radio-broadcast-station.md)) reads the year's summary; the weather almanac (WX11) supplies the colony's own climate lines | **Noticed by** listeners | One letter, once a year | None |
| AL5 | **Only what was heard**: towns the colony never heard of appear as "a town to the north" (EC6's listening rule); world and faction lines are public | **Stops** the almanac from knowing more than the colony | As EC6 | None |
| AL6 | **Pictures** ([how things changed](history-views.md)): the year's strip of output with its bands, drawn with `PhobosWidgets.PeriodGraph` | **Lets** the story be seen | As EC6 | None |

**New:** an `AlmanacRule` (game-free: facts to ranked lines and a name) and a year record saved per year. **Cost:** once a game year.
**Save:** about 1 KB a year [A, to measure], kept for the colony's life or capped (question AL-b). **A next game needs:** a year, places, and
the economy's history.

| Id | Question | Options | Lean and why |
| --- | --- | --- | --- |
| AL-a | Where does the almanac live? | A Ledger page only · A book item too · A letter at year's end too | **Ledger page and a book**: the book gives it a place in the colony; a letter each year may be noise |
| AL-b | How many years are kept? | All · The last 20 · The last 10 | **All**: about 1 KB a year is small, and the oldest years are the story |
| AL-c | Who names the year? | A rule table of ours · The player may rename it | **The rule, renamable**: honest by default, the player's book after |

## Chemical contracts (CC)

**The idea:** towns at war or rebuilding after a strike ask for chemicals and supplies. Their demand comes from measured damage and war
days; the asks go on the radio net; a delivery measurably helps the town recover. [A]

**What we can make today** [C]: D'thorga Chemistry makes **quicklime, urea, ammonia, hydrogen and soda ash**
(`mods/PhobosChemistry/Common/Defs/Phobos/Chemistry/`). **No sulphur, saltpetre or nitric acid exists in our mods**: they are CH11 and CH13 of
[the chemistry record](../machines-and-chemistry/chemistry.md#what-comes-after-recorded-later-slices), not built; CH13 is high risk, its setting off. The game gives
**medicine** and **chemfuel**; Rimefeller and Vanilla Chemfuel Expanded add more. **Asks are matched by what a good does, not by name** [A]:
"fertiliser" accepts urea or any mod's fertiliser.

**Four questions.** **Lets** a chemistry colony matter to a world at war and to towns after a disaster. **Stops** nothing. **Changes** what the
lime kiln and urea works are for. **Noticed by** the town (recovery, goodwill, closeness), its faction, the Ledger ("supplies from the
colony" as a cause), the radio net, and the other side of the war (CC5).

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| CC1 | **Need from measured damage** [A]: a town's needs by kind from its quadrum: hits and a nuclear strike → medicine and lime (mortar, rebuilding); a poor harvest → fertiliser; war days → medicine, fuel, and later powder chemicals | **Noticed by** CC2 | Once a quadrum, from `EconomyQuadrum` | None |
| CC2 | **The ask on the net**: a town's need over a threshold is said on the trade net with quantities, a deadline and a price [A: market value × the town's hardship, held to 0.8-1.5] | **Noticed by** the radio operator | A line on the weekly report | None |
| CC3 | **Delivery** by any way the colony has: caravan, MD17's truck, a courier, a ship (ST) | **Changes** where caravans go | As those ways | Low: the road is as dangerous as always |
| CC4 | **Recovery, measured** [A]: delivered value lowers the town's damage next quadrum (a share, capped), shown as a cause `Supplied` | **Lets** a player see that their lime rebuilt Tarn Hollow | One sum at the turn | None |
| CC5 | **The other side notices**: supplying one side of a war (RimPacts' wars where present) costs goodwill with its enemy [A: small, per delivery] | **Changes** neutrality into a choice | One goodwill call | Low: a goodwill loss, said before you accept |
| CC6 | **Powder chemicals** (sulphur, saltpetre) join the list **only once CH11/CH13 exist** and behind CH13's own setting | **Changes** war supply into a heavier choice | — | High where explosives are stored: CH13's setting, off |

**New:** a `ContractRule` (game-free: needs from damage and war, price from hardship, recovery from delivered value), a quest-like ask kept on
the town. **Cost:** once a quadrum over towns with damage (a few dozen at most). **Save:** an open ask per town, a few dozen bytes. **A next
game needs:** places with damage, a list of goods by use, and a way to deliver.

| Id | Question | Options | Lean and why |
| --- | --- | --- | --- |
| CC-a | How is an ask shown? | A line on the trade net only · A RimWorld quest · A letter that answers back (MA) | **A letter that answers back**: our mail already does deadlines and replies |
| CC-b | Does supplying one side of a war cost goodwill with the other? | Yes, small · Only for war goods · No | **Only for war goods**: medicine and lime for the hurt should not make enemies |
| CC-c | Should asks wait for CH11/CH13 to include powder? | Wait · Use other mods' sulphur now | **Wait**: our own chain first, then match others' by effect |

## Coastal trade by sea (ST)

**The idea:** the economy's spill between trading partners (EC4) also runs along coasts. A port in trouble reaches the next port by ship.
Builds on [working boats](../boats-and-submarines/working-boats.md): ships that call (WB48 to WB51,
[part eleven](../boats-and-submarines/working-boats.md#part-eleven-ships-that-call-ships-taken-and-ransoms-wb48-to-wb57)), traders by sea and the harbour. [A]

**Gotcha: what exists** [C]: only the sea's sums are built (`SeaRule`, WB1; `SeakeepingRule`, WB2; `QuaysideRule`, WB45); no NPC ship
moves on the world map, and the economy's partners come from land traffic and the colony's trades. **ST must not invent sea trade**: it
counts only ships that really sailed (ours, callers, or a future NPC shipping row).

**Four questions.** **Lets** a coastal colony feel a far port's famine, and see the sea as a trade route. **Stops** a port from being cut off
from trade that crosses water. **Changes** where a harbour is worth building. **Noticed by** port towns, the harbour board (WB32), the
Ledger (spill "by sea"), the radio's marine calls.

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| ST1 | **Ports, measured** [A]: a town is a port if its tile is coastal by the game's own grid and (with Odyssey) it has a harbour mutator; checked once per town | **Noticed by** ST2 | Once per town, kept | None |
| ST2 | **Sea partners**: a ship that really sailed between two ports adds to their partner shares as land trade does (`EconomyPlace.partners`), so EC4's spill follows them | **Lets** a storm-bound port hurt its partners | On each real arrival | None |
| ST3 | **The sea decides**: a quadrum of waves above callers' limits (WB1 at the port's tile) lowers what arrived, measured from ships that turned back | **Changes** a stormy winter into a quiet market | Per turned-back call | None |
| ST4 | **NPC coasters**: ports' traffic as world objects at sea, like LR32's ground traffic. **Designed 11 Dec 2026 as its own record** (the owner's answer): [living region, section H](../world/living-region.md#h-traffic-at-sea-11-dec-2026-lr39-to-lr46-built-whole-by-13-dec-2026), LR39 to LR46 | **Lets** the radar and marine radio see shipping | As ground traffic | Low; taken ships are WB52's choice |

**New:** a port flag on towns, sea arrivals counted in `LivingEconomy`. **Cost:** none until ships sail; then per arrival. **Save:** a bit per
town. **A next game needs:** places with a coast and ships that really move between them.

| Id | Question | Options | Lean and why |
| --- | --- | --- | --- |
| ST-a | When should ST start? | After WB48 callers are built · Now, counting only the colony's own boats · With NPC coasters (ST4) | **After WB48**: before then almost nothing sails, so it would measure nothing |
| ST-b | Do NPC coasters (ST4) get a design? | Yes, as a living-region row · No, callers are enough | **Yes**: the coast should be as alive as the roads |

## Crop insurance from the credit union (CI)

**The idea:** a town, or the colony, pays a premium priced from its own measured climate history; a bad harvest pays out. A gentler first
step toward the stock market (EC14). [A]

**The balance rule** [O, MD18's]: **no loop that makes value from nothing**. Premiums are priced at the measured expected loss plus a
margin, so over years the insured pays more than it gets, as real insurance; the union's reserve is the town's vault, and **a union can
fail to pay in full** in a world-wide bad year (CI4).

**Four questions.** **Lets** a farming colony smooth a bad year, and a town survive one. **Stops** nothing. **Changes** what a credit-union
account is for. **Noticed by** the credit union (premiums in, payouts out, the vault), the Ledger, the town's hardship (EC3: a paid-out town
recovers sooner), statements by mail.

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| CI1 | **Risk from the place's own past** [A]: the share of past quadrums with a harvest share below a line, and the mean loss in those, from the economy's saved history; for a new save, from the replay tool's method (the tile's past temperature recomputed, as `economy-replay.py` does) | **Stops** a flat premium everywhere | Once per policy a year | None |
| CI2 | **The premium**: expected loss × (1 + margin) [A: margin 0.25], paid quarterly from an account (`CreditUnion`) | **Changes** an account's use | Once a quadrum per policy | Low: money out, shown first |
| CI3 | **The payout**: at the quadrum turn, a harvest share below the line pays the measured shortfall × the cover, from the town's vault, by statement letter | **Lets** a bad year be survived | At the turn | None |
| CI4 | **A union under strain**: if many policies pay at once and the vault is short, it pays a share and says so | **Stops** insurance from being a free tap | At the turn | Low: a part payment, warned in the terms |
| CI5 | **Towns insure each other** [A, later]: a town's own policy with its union, paid from its savings; a paid-out town's damage recovers faster | **Noticed by** the town's verdicts | At the turn | None |

**New:** an `InsuranceRule` (game-free: risk from history, premium, payout, the share paid) and a policy on accounts. **Cost:** once a quadrum
per policy. **Save:** a policy line on an account. **A next game needs:** places with a harvest history and a bank of some kind.

| Id | Question | Options | Lean and why |
| --- | --- | --- | --- |
| CI-a | Who can be insured first? | The colony only · Towns too · Both from the start | **The colony only**: the smallest slice that tests the rule, towns next |
| CI-b | What does the colony's own policy measure? | The colony's real harvest on its maps · Its tile's harvest share, as towns' · Both | **Its tile's share**: the same rule as towns, and a player cannot game it by planting less |
| CI-c | What margin? | 0.25 · 0.1 · Set by the town's hardship | **0.25**, tuned with the replay tool: returns stay below vanilla's |

## Suggested build order [A]

```mermaid
flowchart LR
  WF1[WF1 frost loss] --> WF[WF2-WF6 forecasts]
  WF1 --> CI[CI insurance]
  AL[AL almanac] --> AL4[AL4 on the air]
  CC[CC contracts]
  ST[ST sea trade, after WB48]
```

1. **WF1 alone**, with a replay run: it changes verdicts, so it is tuned first.
2. **AL**: reads only what exists; cheap and a story at once.
3. **WF2 to WF6**: needs WF1.
4. **CI**: needs WF1's frost in the history it prices from.
5. **CC**: grows as Chemistry grows.
6. **ST**: waits for ships that really sail (WB48).

## As built: frost and the almanac (10 Dec 2026)

The owner asked for #1 and #2 of the agent's suggestions, "step-wise if necessary". Built: **WF1** and **AL1 to AL3, AL5**. Not yet: the
almanac's **book item**, AL4 and AL6, built next the same day on the owner's "Go ahead with the almanac book and AL4 + AL6 as well" (below).

**WF1, frost loss** [C, the game's rule; A, the rest]:
- **The game's own rule, read in its code** (RimWorld 1.7, `Plant.LeaflessTemperatureThresh` and `Plant.MakeLeafless`): a plant goes leafless,
  and a crop dies, below its least growing temperature less a figure spread evenly from 10 to 18 per plant; the ordinary crop's least is 0 C.
  A map's night runs up to 7 below the day (`GenTemperature.OffsetFromSunCycle`). So a day's frost kills the share of the crop whose line its
  night's low (the day's figure less 7) passed: none above -3 C by day, all below -11 C. These are `frostKillWarmest`, `frostKillColdest`,
  `nightDrop` in `EconomyFigures`: the game's figures, not tuning. **Simplified** [A]: the day's figure is the tile's sampled one, the night's
  low is that less 7, and a crop sown in an earlier quadrum is not counted.
- **What it kills**: the share of what the town grew this quadrum (`EconomyQuadrum.Day`), which must grow again.
- **The first replay showed the flaw** [measured, PG19, 77 quadrums]: frosts at the edges of every growing season read as hard times every
  spring and autumn: the world in recession **47 of 77 quadrums** (4 without frost).
- **So each town knows its own seasons** [A]: the share of its growth it usually loses to frost in each quadrum of the year
  (`EconomyPlace.frostUsual`, learned at `frostLearn` 0.25 a year, the first of each taken as usual) is given back to its harvest before it is
  judged. Only a frost worse than usual counts against it, and a milder one for it. Cause `Frost` when the frost beyond the usual is at least
  half of the harvest's shortfall.

| frostLearn | Towns: boom / recession, of town-quadrums | World recession quadrums | World's longest |
| --- | --- | --- | --- |
| No frost (before) | 1.3% / 4.0% | 4 | 1 |
| 0.1 | 1.6% / 4.8% | 27 | 5 |
| **0.25 (chosen)** | **1.6% / 4.6%** | **7** | **3** (in the second year, while towns learn) |
| 0.5 | 1.7% / 4.6% | 11 | 3 |

Frost is now the commonest cause of a lean harvest: 316 town-quadrums, against 141 for other poor harvests. **The replay runs every day**
(kit 1.230.0's `rimworld-save climate --daily`, and the season of each quadrum), so `tools/EconomyReplay` runs the rule's own `Day`.

**The almanac** [A, within the owner's answers]: `AlmanacRule` gathers a year a quadrum at a time from what every town's turn gave (its gap,
the silver above or below its usual, its cause, its boom so far), names it by the cause that moved the most silver either way (a year whose
largest cause moved under 0.5 in 100 of the world's output is **Quiet Fields**), and keeps the last 20. The Ledger's **Almanac** page lists
the years and tells the chosen one; **Rename** uses the game's rename window. Saved: one line a year, about 300 bytes [sum], so about 6 KB
for 20 years. A year told whole is a line on the radio log and a message. **Cost**: a list of the towns' figures once a quadrum, nothing more.

**The book, the year on the air and its picture** (Radio 0.380.0, Framework 0.582.0) [A, within the owner's answers]:
- **Who hears the year** [A]: a home whose own station reaches, at Marginal or better by the one link budget, a town within the sky's hearing
  (`SkyHearing.FarthestTiles`) that is friendly or neutral and keeps a radio. **Cost**: once a year, a link sum for each home and town until one is heard.
- **AL4, as built** [A]: neither the broadcast station ([radio-broadcast-station.md](../radio/radio-broadcast-station.md)) nor the weather almanac (WX11)
  exists yet, so the year is read out on the radio log of the homes that hear it: its title and its first three lines (the world's year, what
  moved the towns, the hardest-hit town). A home that hears none gets only the year's name, which is public news. When the station is built,
  it reads the same lines (`LivingEconomy.AlmanacLines`); WX11 then adds the colony's own climate lines.
- **The book** [A]: printed at a home that hears the year, through the printing that research papers use (`HomePrinting.Wait`, a
  `PhobosRadio_MailAlmanac` kind with no window of its own): 10 cloth or 6 wood, a colonist at a desk. The `AlmanacBook` keeps the year's
  saved line as printed, so it reads the same after the Ledger lets the year go or the player renames it; its words are written again from
  that line at each load, in the language of the day. Read for pleasure only (the game's joy outcome), worth 4 silver, less than its paper.
  The picture is the game's textbook, tinted; one of its own waits for the owner.
- **AL6** [A]: `AlmanacYear` keeps the world's output, its usual and its verdict for each quadrum of the year (an eleventh field of its line,
  about 60 bytes more), and the Almanac page draws them with `PhobosWidgets.PeriodGraph`, the bands named as on the Economy page. A year told
  before 0.380.0 has no picture. **Cost**: drawn only while the page is open, on repaint.

## As built: forecasts as a trade (10 Dec 2026)

On the owner's "Go ahead with WF2-WF6" (10 Dec 2026), Radio 0.381.0 and Framework 0.583.0. Where it differs from the rows above:

- **The free word is MA33's, measured** [A, the owner's WF-c]: a frost a home foresees still goes on, free, to friendly towns downwind (MA33),
  but only where the station sees that town's frost and reaches it; the roll that "saved" a crop is gone. The economy's day halves a warned
  frost's kill (`frostWarnedSaves` 0.5, in Rules.xml), and `EconomyPlace.Turn` measures the silver it kept (`frostSavedSilver`: the output
  against what it would have been with that growth lost). The town's thanks (goodwill, the remembered good year, a warmer tie) come at the
  quadrum's turn, with that figure.
- **How a town subscribes** [A]: a town the free warnings measurably helped writes once a year at most to ask (a choice letter); yes takes it on from that
  evening and pays the first year's fee. **The player cannot offer first** [A]: a town asks when it has seen the value; an offer button on the
  Ties tab is a possible later step.
- **The horizon** [A, the owner's WF-a]: the hours ahead at which the station's own skill (`ForecastRule.Skill`, the weather station's figures)
  stays at 0.5 or above: a full station 24, a barometer alone about 7; whole within 10 tiles, half past 25 (`ForecastTradeRule`).
  The word covers the night before the town's next daily sample, so what was told is held to exactly what the economy measures.
- **Truth and honest misses** [C, A]: the town's day is worked out ahead from the game's own seasonal curve and day-to-day variation, with the
  world's conditions as they are that evening; a condition that starts after is the forecast's miss. A frost beyond the horizon is told as a calm
  night, and counts as a miss when it comes; a night out of reach counts neither way (WF6).
- **The fee** [O: flat a year; A: its figures]: 1 silver a person, never more than a tenth of what the town has put by (a town whose savings are
  not kept pays by its people), under 10 paid in goodwill instead (1 a 20 silver, 1 to 8). Paid into the colony's account at the town's
  credit union, or at another town of its faction; with none, in goodwill. **The fee is not lowered by misses** [A]: the owner chose a steady fee,
  so the record decides only whether the town goes on.
- **Renewal** [A, from the owner's answer]: at the year's turn a town ends it after three or more misses that outnumber its hits, or (after its
  first year) when the forecasts saved it nothing in two years; otherwise it pays the new year's fee.
- **Not built** [A]: WX17's forecaster's name on the record, and a social log line for a careless operator.

**Cost**: each home's evening look tells its subscribers (a handful), with one link sum and one temperature sum each; the daily sample of every
town looks once in a small dictionary. **Save**: one line a subscriber, and the year each town last asked.

## As built: the planting calendar (10 Dec 2026)

On the owner's handoff of 10 Dec 2026 ("build without asking again"), Framework 0.591.0 and Radio 0.383.0. Where it differs from the rows below:

- **Where it lives** [A]: in D'thorga Framework, not the Radio, so the forecast window shows it without the Radio: `FrostCalendarRule` (game-free, in
  `src/PhobosFramework/Rules/`, tested) and `MapComponent_PhobosFrostCalendar` (`src/PhobosFramework/Forecasts/`), one saved line a map. The Radio gives
  its economy figures at start-up (`FrostCalendars.FiguresFrom`), so the colony and the towns are measured by the same frost line and `frostLearn`.
- **PC1, the measure** [C, A]: once a day, a player's place on the surface is measured as a town is (the game's seasonal curve, its day-to-day swing,
  the world's conditions) **plus the map's own conditions** (a cold snap), and a day is a killing frost when `EconomyRule.FrostKill` gives anything:
  a day of about -3 C or colder. **Days are counted from the home's midwinter**, half a year from its warmest day on the game's seasonal curve (found once a load, never
  saved), so a southern home's spring falls in Septober. The last frost before midsummer is the spring's, the first after it the autumn's.
- **Only a year seen whole is learned** [A]: a half of the year counts only when its measures began within 2 days of its start and ran to its end
  (`FrostCalendarRule.Slack`), so a colony founded in late spring does not learn a frost-free spring it never saw, and a home left for a year does
  not learn the year it missed. The first whole year is taken as usual; later ones move it by `frostLearn` (0.25). A year with no spring frost counts
  as midwinter, one with no autumn frost as the next midwinter: a home that never freezes reads **frost-free**, one that always does **frost all year**.
- **PC2, where it shows** [O, A]: a line on the weather station's page, between the hours and the record, with an **Almanac** button (the almanac book's
  own picture) that opens the Ledger at its Almanac page (`FrostCalendars.Almanac`, filled by the Radio; absent without it or with the living economy
  off). The small card still opens the station's page. Each year the almanac tells keeps every home's last whole season-year and its usual as game
  dates (a twelfth field of its line, about 30 bytes a home), and its lines say them; a year told before 0.383.0 has none.
- **PC3, safe to sow** [A: on by default]: at the evening look, once a season-year, when the usual last frost has passed, none has come since, it is still
  spring, and the station's low for tonight is above the frost line. A letter, behind the Framework setting **Say when it is safe to sow** (on: once a year,
  and it only tells). It needs a screen that is read, as the frost warning does.
- **Not built** [A]: the date of the season's first and last frost as marks on the forecast's temperature graph; WX11's climate lines.

**Cost**: one temperature sum a home a day; sixty once a load for the home's midsummer; the evening look's check is a few comparisons. **Save**: one
short line a map and the season-year a sowing letter was sent.

## As built: people leaving hard times (10 Dec 2026)

On the same handoff, Framework 0.594.0 and Radio 0.386.0. Where it differs from the rows below:

- **PL1, how many leave** [O: "by depth and length"; A: the figures]: `PeopleLeavingRule.Share` (game-free, tested): none until hard times have
  lasted `recessionRun` quadrums (2); then `leaveShare` (0.01) for each tenth below the usual, times the quadrums lasted since then, at most
  `leaveMost` (0.1) a quadrum. A fifth below in the second quadrum: 2 in 100. **No dice**: fractions of people are carried in the place's line
  (`EconomyPlace.away`, `guests`, a twelfth field) and a town's people are those it was founded with, less those away, with those it hosts.
- **A town that shrinks is rebased** [A]: its kept outputs are scaled to its new size (`PeopleLeavingRule.Rebase`), so its usual is a smaller
  town's and its gap reads per head. Without it, leaving would lower output, deepen the gap and send more away: a spiral the design never meant.
- **Where they go** [A]: the nearest three towns of their faction not in hard times within twice `neighbourTiles` (24 tiles), each drawn by
  1/(1+tiles); with none, they wander, away for good.
- **PL2, the colony's door** [O: "a few, behind a setting"; A: how]: the nearest player home within the same reach, for a faction not hostile, draws
  them with `colonyPull` (0.5) beside a town at the same distance. Its share is kept per town; each whole person comes through the game's own
  **wanderer joins** incident, fired directly with our lines around the game's own (its `customLetterText` and `{BASETEXT}`), naming the town and how
  long its hard times have lasted. The Radio setting **People who may come to your door from hard times, a year** caps them (2, agent default;
  0 for none); those over the cap stay counted for the next year. Never a threat, never the storyteller's choice, and the joiner is the game's own
  (any faction, as wanderers are). **Not built** [A]: visitors from the town instead of a joiner.
- **PL3, coming home** [A]: a town out of hard times gets back `returnShare` (0.25) a quadrum of its people hosted elsewhere; the last tenth of a
  person comes whole. Those gone to the colony or wandering stay gone.
- **Shown** [A]: a radio-log line when a town the colony knows of loses or regains a person or more; a line on the Ledger's town page with its
  people now, those away and those it hosts; a forecast subscriber's fee follows its people now.
- **Replay** [measured, PG19, 78 quadrums, 469 towns, every town counted at 50 people]: the replay runs the same rule (`tools/EconomyReplay`, towns
  of a faction alike, as a save keeps no town's place). Verdicts are unchanged at every value swept (the rebase), so the figure decides only how
  much towns move:

| leaveShare | Towns that shrank at some time | The deepest fall | Towns that grew |
| --- | --- | --- | --- |
| 0.005 | 17 | 6% | 4 |
| **0.01 (chosen)** | **27** | **10%** | **4** |
| 0.02 | 29 | 18% | 15 |

**Cost**: once a quadrum, for each town in hard times, a look over the towns of the world for its destinations, and a look over the towns for each
town out of hard times with people away. **Save**: a few numbers a town that moved, and one line for the door.

## As built: the what-if page (10 Dec 2026)

On the owner's handoff of 10 Dec 2026, in three repositories: phobos-modkit 1.231.0 to 1.231.2, D'thorga Companion 0.170.0 (the plugin
D'thorga What If 1.0.0, in its `own-plugins/what-if`), and this repository's replay config, `scripts/economy-replay.py own` and
`scripts/deploy.py`. No mod changed, so no mod version. Where it differs from the rows below:

- **A plugin, game-free** [O: "all of this will be a plugin so that those without this mod don't get confused"]: it shows only the
  repositories whose `config/replays.json` offers a replay, so a player without the economy, or any repository without a replay, sees
  nothing to change. Any game with a replay gets the page.
- **WI1, sliders** [A]: the figures offered are listed in `config/replays.json` (`figures`), each with **round steps** a slider stops at
  (the owner's "Buttons and round values"), and its least and most are **the range swept over PG19** (below). Twelve are offered: the
  recession and boom lines and runs, the trend's length, the world's two shares, frostLearn, spillShare, and PL's leaveShare, leaveMost
  and returnShare. Any other figure still runs by name through the kit. **A run starts on a press** ("Run with these figures"), not on
  each move: a run takes about 4 seconds from the plugin (two runs of the rule over 78 quadrums and 469 towns), and the Companion allows
  four requests at once. **The save's past is read once** (about 6 to 18 seconds) and kept in the plugin's own folder, read again by a
  press when the owner has played on.
- **WI2, side by side** [A]: the kit's new `replay compare` runs the past twice, at the figures in use (the rule's own with the owner's
  kept ones) and changed: both runs' share of each state, a line chart a state and one for the world against its trend (in use solid,
  changed dashed), and a table of each quadrum with the towns that turned and how. The charts are drawn by the page in the theme's colours.
- **WI3, keep a setting** [A: where it lives]: **the owner's figures are a patch of `PhobosRadio_Rules`'s economy block in
  `own/PhobosRadioFramework/Common/Patches/OwnEconomyFigures.xml`**, a git-ignored folder in this repository. `scripts/deploy.py` lays
  `own/<Mod>/` over that mod's install at every install (so it outlives every update), and the Workshop's staging copies `mods/` alone,
  so it never ships. The patch replaces a figure where the Def has it and adds it where only the code has a default. The plugin's
  **Keep these figures as mine** is a job: its plan names the file and says, before the owner agrees, when a figure is **outside the
  swept range**; **Give every figure back to the rule** empties it. `scripts/economy-replay.py own` words the file and writes nothing;
  the kit's `replay own --write` writes it from a console. **Chosen over the mod settings** because the Companion's jobs write only
  into repositories, and a figure kept as a file is read by the replay too, so the page's "in use" run is the owner's game.
- **The sweep that sets the ranges** [measured, PG19, 78 quadrums, 469 towns, the history read at 13:28 on 10 Dec]: every offered figure
  was swept across its steps. Of town-quadrums in recession, and the world's quadrums in recession: recessionGap -0.02 gives 9.1% and
  76 of 78 (the world never leaves it), -0.04 (in use) 4.6% and 11, -0.06 3.1% and 0; recessionRun 1 gives 15.7% and 76, 2 (in use)
  4.6% and 11, 3 3.4% and 0; worldRecessionShare 0.03 gives 76 world quadrums in recession, 0.05 60, 0.07 (in use) 11, 0.1 none;
  worldBoomShare 0.03 gives 7 world quadrums in a boom, 0.07 (in use) none; trendQuadrums 4 gives 37 world quadrums in recession, 12
  gives 7. frostLearn, spillShare and PL's three move the world by a few quadrums at most and towns' shares by under a point.

**Cost**: none in the game. **A next game needs** a replay of its own and, for WI3, an `own` program and a way to lay the file over its
install.

## As built: crop insurance (10 Dec 2026)

CI1 to CI5 in one build, as the owner answered: the colony and towns both, the colony's policy measuring its tile's harvest share, a margin of
0.25 tuned with the replay. Test rows 2237 to 2239.

- **The rule** (`src/PhobosRadio/Rules/InsuranceRule.cs`, tested in `InsuranceRuleTests`) [C]: a place keeps the harvest shares of its last 12
  quadrums (`EconomyPlace.shares`). Its **risk** is the share of them below the line, its **mean loss** the shortfall then, and its
  **expected loss** their product. The **premium** is the cover × the expected loss × 1.25, **never below a floor** of 0.005 of the cover
  [A]: ../a place whose past knew no bad harvest still pays, so cover is never free. A **claim** is the cover × the shortfall below the line.
  A pool short of silver pays every claim by the same share (CI4). A quadrum's premium is priced from the shares **before** it, so a harvest
  never prices its own claim.
- **Towns (CI5)** [A]: each faction is one pool, its reserve kept on the faction's economy place. A town joins once it has 4 quadrums of
  shares and is not in hard times (the owner: "in good times"), and stays. Its cover is its people × the silver an ordinary harvest makes a
  person (4). What it pays and is paid counts in **its next quadrum's output**, as spill does, so the owner's "a payout goes into its vault,
  so the cover shows in its recovery" is read as the recovery quadrum's output. The towns have no vault of their own outside an account of
  ours, so the economy's silver stands for it.
- **A mutual's surplus** [A, not in the record's design]: the first sweep showed the pools' reserves only growing (166,674 silver held after
  78 quadrums, towns paid 177,195 and got 10,521 back), silver drained from the towns for good. A pool now keeps 8 quadrums of its premiums
  and hands what is above that back to the quadrum's payers by their premiums. Only premiums ever come back, so nothing is made from nothing.
- **The colony (CI1 to CI4)** [A]: its home tiles are measured as towns' are, keyed "c" and the tile's number, sampled at the hour a town on
  that tile would be. **Decided: in Radio's daily sample, not the planting calendar's map component**, so the colony's share is the towns'
  own `EconomyQuadrum.Day` sums and needs no second store. The first time a home's place is asked for, **its past 12 quadrums are worked out
  from the game's own temperatures** (`GenTemperature.GetTemperatureFromSeasonAtTile` and the tile's daily variation for each past day), as the
  replay tool does from a save; past world conditions (a volcanic winter long gone) are not known, an approximation. So a new policy needs no
  year's wait.
- **The colony's premium is paid in advance** [A]: the first when the policy is taken, for the next quadrum, then one at each turn for the
  quadrum ahead; the cover starts the quadrum after it is taken. Otherwise cover could be taken once a bad quadrum is showing, or dropped
  before a good one's premium. The premium goes into the town's vault (the union's reserve); a claim is drawn from the vault, then the town's
  shop silver, and a short town pays part with a letter saying so. A policy lapses with a letter when the premium cannot be taken (the
  account frozen or short). Cover is at most 2,000 silver [A, `creditUnionCoverMost`] and never more than the town holds. A fallen town's
  account takes its policy to the faction's next town.
- **The Ledger's third button**, **Insure** / **Insured**, carries the game's rice as its picture (`RawRice`, the game's silver if missing):
  the slider's text gives the terms; the tip, when insured, the terms and what was paid in and out; a menu drops it.
- **Setting**: **Crop insurance**, on by default, in the economy part of the Radio Framework's settings.

**The replay over PG19** [measured, 10 Dec 2026, 469 towns over 78 quadrums, the kept history of 13:28]: with insurance off, 4.6% of town
quadrums in hard times and 11 of the world's in a recession. With it on at the defaults (line 0.85, margin 0.25, floor 0.005, 8 quadrums'
reserve): 4.8% and 14; the towns paid 53,072 silver in and got 47,264 back (36,851 of it the pools' surplus handed back), the pools hold
5,808, and in 6 quadrums a pool could pay only part. 60 towns got back more than they paid in (at most 1.65 times), which is insurance doing
its work; across every pool, out never exceeded in. The small rise in hard times is the payout coming a quadrum late, into the recovery
quadrum, and leaving the quadrum after it [A: left so, as the owner's answer puts the payout into the recovery].

| Figure | Values swept | Paid out over paid in | Hard-times quadrums | World recession quadrums |
| --- | --- | --- | --- | --- |
| insuranceMargin | 0.1, **0.25**, 0.5 | 0.89 each | 4.8% each | 10, **14**, 14 |
| insuranceLine | 0.75, **0.85**, 0.9 | 0.89 each | 4.7%, **4.8%**, 5.1% | 8, **14**, 21 |
| insuranceLeastLoss | 0, **0.005**, 0.01 | 0.91, **0.89**, 0.89 | 4.8% each | 12, **14**, 12 |
| insuranceReserveQuadrums | 4, **8**, 16 | 0.95, **0.89**, 0.78 | 4.8%, **4.8%**, 4.9% | 11, **14**, 15 |

With no floor, 46 quadrums saw a pool short and one town got back 13.75 times what it paid: the floor is what keeps the pools able to pay.

## As built: supply contracts (10 Dec 2026)

CC1 to CC5 in one build, as the owner answered: an ask is a letter that answers back (CC-a), only war goods cost goodwill (CC-b), powder
waits for our own chemicals (CC-c, so CC6 is left out), goods are matched by what they do, delivery uses the colony's existing ways, and
a contract never starts, lengthens or ends a war. Test rows 2240 to 2242.

- **The rule** (`src/PhobosRadio/Rules/SupplyContractRule.cs`, tested in `SupplyContractRuleTests`) [A, the figures]: a town's needs come from
  its closing quadrum: medicine 60 a hit, 10 a person lost, 8 a war day and 400 for a nuclear strike; lime 80 a hit and 400 for a strike;
  fertiliser the harvest's shortfall below the cause line × its people × the silver a person's harvest makes; fuel 15 a war day. It asks
  for **the largest need at or over 150 silver, held to 1,000**. The price is the worth × the town's hardship, **held to 0.8 to 1.5** (the
  record's band). **Recovery is half the worth delivered**, up to the ask's worth, counted in the town's next quadrum's output as the cause
  `Supplied`, last in the enum (Parse clamps to it); the almanac's year name and the Ledger's marks know it.
- **Who asks** [A]: towns the colony has heard of (`LivingEconomy.Known`), not hostile, with no contract open, read before the quadrum's
  turn clears it. **At most three a quadrum, the nearest to a home first**, so the letters stay few.
- **The letter** (`ChoiceLetter_PhobosSupplyOffer`): the need, its worth, 15 days, up to four goods this game has that would do (the
  cheapest first), and the price; for fuel to a town at war, the enemies and the goodwill. **Yes** makes a promise through Framework Mail
  (`MailPromises.Make`, def `PhobosRadio_PromiseSupply`), so the mail's deadline and lapse work as for every promise.
- **Goods by what they do**: medicine is `IsMedicine`; lime and fertiliser are the soil goods' sweeten and feed (`SoilGoods`); fuel is
  whatever the chemfuel generator's own fuel filter takes. So other mods' goods count without a list.
- **Delivery** through `TownSavings.WithoutSets`, which already sees a caravan's trades and gifts at a town, trade by radio and drop pods.
  **Visitors' trades at the colony do not count** [A]: the town's goods never reach it that way. A gift counts towards the contract and
  is not subtracted from the price; a sale is, since the town already paid for it.
- **Payment** [A]: to the colony's caravan at the town, else into the colony's account with the town's people (`CreditUnion`, entry kind
  `Supplied`), else owed, kept on the economy's component and paid daily once a caravan calls or an account exists.
- **War goods (CC5)**: only fuel, and only where another mod lists wars (`FactionWars`); each enemy loses 3 goodwill [A] when the
  contract is met, never before.
- **Setting**: **Supply contracts**, on by default, in the economy part of the Radio Framework's settings.

**The replay** [measured, 10 Dec 2026]: the kept history holds no supplies, and the replay tool does not play the colony, so its figures are
unchanged by this build (the same as crop insurance's above). The figures are left to play.

## As built: coastal trade by sea (11 Dec 2026)

ST1 to ST3 in one build, as the owner answered: started after ships that call (WB48) were built, with other factions' coasters (ST4) left to
their own design, [living region's section H](../world/living-region.md#h-traffic-at-sea-11-dec-2026-lr39-to-lr46-built-whole-by-13-dec-2026). Test rows 2246 and
2247. **ST counts only ships that really sailed**: today that is the callers, who sail only between their port and the colony.

- **ST1, ports** (Framework `WorldMap/Ports.cs`) [C]: a town is a port when `TileSea.WaterFor` finds sea or a lake shore beside its tile, the
  test ships that call already chose their home towns by. `SeaCallers.Towns` and cargo by sea's `Contracts.OnCoast` now call `Ports.Is`, and a
  code guard (`port-test`) refuses a new copy of the test. **A sheltered harbour** [A, the handoff's lean, taken]: a port whose tile has a
  coastal landform. Odyssey's landforms (bay, archipelago, coastal atoll, coastal island, fjord, iceberg, peninsula) all inherit from
  `BaseCoastMut`, whose `Coast` category the game's plain coast shares; **the parent is read by what it gives its children**, coast sides
  (`coastSidesRange`), which the plain coast lacks, so no name is listed and another mod's children count. **A port is the coastal test alone**;
  the harbour changes nothing yet, and is for ST4's coasters, whose wave limit it may raise. The card on the Ledger says which.
- **Not saved** (`src/AGENTS.md`: derived state is never saved), **overriding the record's "Save: a bit per town"**: whether a town is a port
  is worked out from its tile, kept for the session in a `TickCache` by town ID, and emptied when a game starts or loads.
- **ST2, the seam** (Framework `WorldMap/SeaTrade.cs`), as the road's `RoadTravellers.Arrived`: `Arrived(from, to, tile, silver)` (to null for a
  call at the colony), `TurnedBack(from, tile, reason)` and `HomePortOf(pawn)`. Radio sets the first two beside the road's; the Vehicles
  assembly sets the third. `SeaCallers.Sailing` raises `Arrived` with her port, from her registry (`CompPhobosRegistry.PortPlace`, the world
  object `SetPort` was given when she came), so no field was added to a run.
- **One counting path** [A, the handoff's lean, taken]: **the trade window counts a caller's trade, and marks it by sea**. `TownSavings.TownOf`
  asks `SeaTrade.HomePortOf` first, so a skipper's trade (and a gift to him) counts for his own port rather than the nearest town of his side,
  and `LivingEconomy.Traded` adds the same silver to `EconomyQuadrum.bySea`. `Arrived` for a call at the colony then adds nothing, so nothing
  is counted twice. **The mark uses what the trade window counted** (the goods' worth both ways), not the silver the skipper took in, which
  `Sailing` passes on and the harbour ledger shows.
- **Partners by sea**: `EconomyPlace.Partnered` is now the one place a road party or a ship makes two towns partners by the same silver (the
  road's `Arrived` calls it too). By sea it also counts the silver as trade by sea and marks each the other's partner by sea
  (`EconomyPlace.seaPartners`, saved, forgotten with the partner), so EC4's spill follows the sea route. **Nothing raises it yet**: callers
  sail only to the colony, which is no partner in the spill. It is tested in the rules (`SeaTradeRuleTests`) and waits for ST4.
- **ST3, the sea decides** [A]: `SeaCallers.TurnedBack` raises `SeaTrade.TurnedBack` only when the sea turned her back (`Plan` now returns the
  reason as a key, `SeaTrade.TooRough`, beside the text players read); a missing berth or way in is the colony's harbour and counts nothing.
  The port's quadrum counts the trip (`EconomyQuadrum.stormbound`), and each costs its trade `seaTurnedBackShare` × `arrivalSilver` (0.5 ×
  150 = 75 silver, `EconomyRule.StormLoss`), taken off as robbed goods are, since the trip was sailed and brought nothing. The cause
  **Stormbound** ("storms that kept the ships in"), last in the enum, names a quadrum where that loss reaches the trade cause line and is the
  largest of the silver changes (supplies, spill, trade's change); hits, war, people lost, robbery and the harvest still come first. Its almanac
  year is **the Year of Storms**.
- **What players see**: a port's card on the Ledger's economy page says it is a port (or has a sheltered harbour), the share of this quadrum's
  trade by sea, its partners across the water, and the ships the sea turned back with what they cost.
- **The honest limit**: callers come only to a colony with a harbour, now and then, so ST3 will rarely move a town's verdict until ST4's
  coasters also turn back. No figure was raised to make it show.
- **Cost** [measured by reading the code, not a recording]: nothing per tick. One tile test a town, once a session, when it is first asked; work
  only when a caller trades, sails or turns back; the Ledger's card reads the kept answer.
- **Saved**: two fields appended to the economy's line (the sixteenth: trade by sea and trips turned back; the seventeenth: the partners by
  sea). Older lines load with none.
- **No new setting**: ST rides on the living economy's.
- **A next game needs** [A]: places with a coast and ships that really move between them, raising the same `SeaTrade` events; the rule's
  arithmetic is game-free.

**The replay** [measured, 11 Dec 2026, PG20, 469 towns over 78 quadrums]: before and after this build, the same figures (93.0% of town quadrums
Normal, 2.0% Boom, 5.0% Recession; the world 43 quadrums Normal, 35 in a recession). A save keeps no history of ships, so the replay has none
to count; the figure `seaTurnedBackShare` is left to play.

## Further directions (10 Dec 2026)

Written down on the owner's word ("write the others down"), after a check that none is built and that no other session holds any. **Design
only.** The owner answered its questions the same day: see "The owner's answers" below.

### A planting calendar from the colony's own frosts (PC)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PC1 | **The colony's own frost seasons** [A]: each home's tile measured as a town's is (WF1's daily frost check), and its usual last spring frost and first autumn frost learned year by year, by date, with `frostLearn` | **Lets** a player sow after the last frost and harvest before the first. **Noticed by** the forecast card | One sample a home a day | None |
| PC2 | **The calendar shown** on the weather station's card and in the almanac's year: "last frost usually by 9 Aprimay; first by 4 Septober", with this year's against it | **Changes** guessing into knowing. **Noticed by** whoever plans the fields | Drawn while open | None |
| PC3 | **A letter in spring** [A: optional] when the usual last frost has passed and the forecast sees none ahead: "safe to sow" | **Noticed by** the farmer | Once a year | Low: noise; behind a setting if built |

**Next game needs** a temperature at a place and day, and a crop's kill line. **WX11** (the weather almanac) builds on it.

### People leaving hard times (PL)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| PL1 | **Leaving, measured** [A]: a town in recession for two quadrums or more loses people by a rule of its depth and length (no dice: the share is a figure; who is chosen is the game's own pawn generation) | **Changes** a long recession into a town that shrinks. **Noticed by** the town's people count, the Ledger | Once a quadrum a town | Low |
| PL2 | **Where they go**: to the nearest towns of their faction in better times (their people rise), or, a few, to the colony's door as the game's own "wanderer joins" or visitors, **never as a threat** and never chosen for the storyteller | **Lets** a colony take in people a famine drove out. **Noticed by** a letter naming the town they left | As the game's events | Low: more joiners; a setting for how many may come to the colony |
| PL3 | **Coming back**: when the town recovers, some return (its people rise again) | **Noticed by** the Ledger | Once a quadrum | None |

### What prices remember (note on EC8)

Rather than a row of its own, a note on [EC8](../world/living-economy.md): a price's lean could **fade over two or three quadrums** after the hard or good
times that caused it, from the town's own kept verdicts, so a town just out of a famine still pays well for food. No dice; EC8's strength
setting still bounds it.

### A "what if" page in D'thorga Companion (WI)

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| WI1 | **The replay as a page**: the economy's figures as sliders (frostLearn, the world's shares, the boom line), run over the newest save's whole past by the kit's `replay run`, with the result as the history report's graphs | **Lets** the owner tune the economy without a session | A replay run (seconds) a change | None: reads only |
| WI2 | **Side by side**: the kept run against the changed one, quadrum by quadrum, with what turned | **Noticed by** the owner | As WI1 | None |
| WI3 | **Keep a setting**: a chosen figure written to a patch of the rules Def, as the owner's own | **Changes** tuning from code to play | Once | Low: a figure outside the tested range, warned of |

Kit and Companion work (game-free: every game with a replay gets it), not a mod's.

### The owner's answers (10 Dec 2026, on the Decisions page)

| Question | The owner's answer [O] | What it means for the build |
| --- | --- | --- |
| Where the planting calendar shows (PC2) | "The card and the almanac's year. Perhaps we can somehow create a link between that and the Forecast widget too, the one that shows a three day forecast of the weather ... Clicking the forecast widget takes you to or near the Almanac, while preserving the larger, forecast, UI, or much of it anyhow." | The calendar goes on the forecast window and in the almanac's year. A click on the small weather card still opens the forecast window, which keeps most of what it shows and gains a way through to the Ledger's Almanac page (a button or the calendar itself as a link) [A: how the link looks] |
| Whether people may come to the colony's door (PL2) | "Yes, a few, behind a setting" | PL2 is built with a setting for how many may come, through the game's own joiner and visitor events, never a threat |
| How many leave (PL1) | "By depth and length" | The share leaving is a figure of the recession's depth and how many quadrums it has lasted: no dice |
| Whether to start the what-if page (WI1) | "Yes, sliders over my save, but all of this will be a plugin so that those without this mod don't get confused." | WI is a D'thorga Companion plugin over the kit's `replay`, shown only where this repository's economy is present |

## How a session picks one up

1. **Read this record**, [the living economy](../world/living-economy.md) and the records each idea names.
2. **Answer its owner questions first**: they are in `config/decisions.json`; read the answers with
   `python -m phobos_modkit decisions list --root .` and act on them.
3. **Claim it**: `python -m phobos_modkit claims take "living economy WF" --by <session>`; release once committed.
4. Build the game-free rule with its tests first, then the adapter; **re-run `python scripts/economy-replay.py`** for anything that moves
   verdicts; state its cost; update this record's status line in the same commit.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): WF4's share of what was saved is the model for paying the colony back (rule 1 of that record); CI3's statement letter and PC3's letter in spring draw on the one budget for unasked mail (RW28); a debt paid in kind when the harvest comes good is a long affair (RW59).

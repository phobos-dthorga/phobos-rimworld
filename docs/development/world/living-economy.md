# A living economy (9 Dec 2026)

**Status (30 Dec 2026):** the measured economy is built; its later slices are partly built. **Built:** EC1 to EC7, EC20, the
replay tool, and EC8, EC9 and EC12 through world industry. A raid's reason from hunger covers EC17. **Not built:** savings by
output (EC10), RimPacts set by ours (EC11, EC13), a stock market (EC14, [its own design](stock-market.md)), VTE (EC15), pay for help by means (EC16). **Waits on:**
the owner's word; RimPacts is off in their game.

**Where it came from:** the owner, 9 Dec 2026, answering the loan-interest card of [MD18](../mail-and-data/mail-and-data-connections.md#a-living-economy-the-owners-direction-9-dec-2026-not-designed-yet):
"Daily interest and I want to implement, eventually, a reasonably realistic economy as part of the living world mechanism we are developing
that reacts to events at appropriate scales as they happen. There'll be booms, busts, recessions, perhaps a stock market even, and so on and
so forth. It will all be interconnected as well so one system bounces off another and they all go several levels deep into each other." On
missed loans: each consequence "chosen as appropriate and reacts accordingly as measured for the situation at hand, perhaps even by how the
economy is even performing currently too". [O]

Then, the same day, on seeing that the economy already in their game is a dice roll: **"I want the three-state cycle (Normal, Boom, or
Recession) to NOT be random but instead be driven by real, honest, data."** And: **"That should be the case wherever possible and in cases
where it's the exception, there should be a strong, valid, reason."** [O]

**Goods by family, halls, mines and deals between towns** are designed in [world industry](world-industry.md) (17 Dec 2026), which needs EC8, EC9
and EC12 built first.

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise; **[C]** read
in the game's code, our code or another mod's code; **[sum]** worked out by hand. Every figure marked [A] is a ballpark to tune in play.

## Read this first

- **Honest data, never dice** [O]. Every boom, recession and price move here has a cause in the game that a player could trace: a harvest
  that failed on that town's real ground, trade that really moved or was really robbed, a town really hit. **Where randomness stays, this
  record names it and gives the strong reason beside it** ([the list](#where-randomness-stays)). Today the list of our own dice is empty.
  **It is a shared rule for every game since 9 Dec 2026** [O, by card]: phobos-modkit 1.223.0, `external/phobos-modkit/rules/designs.md`
  ("Honest data, not dice"), in force here when this repository's pin next moves.
- **The owner means to retire RimPacts once ours is greater than it** [O, 9 Dec 2026: "I will likely be disabling RimPacts at one point,
  as soon as ours becomes greater than it. There'll likely be a migration module of some sort too for players like myself who wish to
  migrate from RimPacts and to our own mod(s)."] So **ours must stand whole without RimPacts**: every effect RimPacts' economy has (prices,
  traders' silver, how often traders come, tributes, road risk) needs a form of ours, used when RimPacts is absent (EC8, EC9, EC18), and
  a way to carry a save's RimPacts state across (EC19).
- **Graphs matter here** [O, 9 Dec 2026: "Graphs will be important too to such features as these"]. [What we have and what is needed](#graphs).
- **RimPacts already runs an economy in the owner's game, and it is dice** [C]. Each quarter (15 days by its setting) Normal turns to Boom
  20 times in 100 and to Recession 20 times in 100; Boom or Recession goes back to Normal 40 in 100, plus 10 for each quarter it has lasted.
  Nothing in the world causes it. It moves prices, traders' silver, how often traders come, tributes and road risk ([below](#rimpacts-wowgag)).
  **So "never two markets quietly disagreeing" is first about RimPacts, not VTE.**
- **The owner's world is in a RimPacts World War now** (the Rim Accord against the Red Horizon Bloc, since tick 47,760,001; read from the
  newest save, PG18, 9 Dec 2026) [C]. A World War freezes RimPacts' economy: no turns while it lasts. Its saved state has no value, so it is
  the default, Normal.
- **Vanilla Trading Expanded is subscribed but off** in the owner's game ([owner-mod-list.md](../owner-mod-list.md)). Its stock market and news
  are dice too ([below](#vanilla-trading-expanded-oskar-potocki-and-taranchuk)). Its ties come last.
- **The loans' "mood" is a hardship figure** [C]: 1 is ordinary, **above 1 is hard times** (dearer, less lent, sooner steps), below 1 good
  times. `LoanRule` holds it between 0.25 and 4. The economy's first output is this figure, per town.
- **The economy never adds or forces a threat** (the storyteller rule, `src/AGENTS.md`). It may give a raid the storyteller chose a reason
  ("they come from the hungry valley"); it never makes one, sizes one or brings one sooner.
- **A RimWorld year is 60 days**: a quadrum (15 days) is the economy's quarter, and the game's own seasons and RimPacts' quarter line up with
  it [C]. Real business cycles run some years; in game years that is a fitting length for a colony that lives 10 to 20 of them (the
  owner's save is at 19.2 years).

## What exists today [C]

### Ours

| Piece | Where | What it gives the economy |
| --- | --- | --- |
| **The loans' mood seam** | `CreditUnion.Mood()` (returns 1), `LoanRule` (`Limit`, `DailyInterest`, `StepAfter`, `GoodwillLoss` all take it) | The one place that already asks "how are times". Nothing in loans needs rewriting |
| **Credit unions' vaults** | `CreditUnion.cs`: each account's town keeps a saved vault | A town's money, as a saved figure |
| **Towns' savings** (LR29) | `TownSavings`: a town puts by a figure per person per year, plus trade, gifts; raids take 30 to 60 in 100 | A town's income, already accrued by its size |
| **Market memory** (MD17 #4) | `MarketMemory`, `MarketMemoryRule`: towns remember the colony's orders; short goods, dearer neighbours, regulars | Demand, and the colony's own pull on a market |
| **Trade at a town** | `TownSavings.Traded`, from the `TradeDeal.TryExecute` patch (`TownTradePatch`) | The colony's trades, by value, already counted |
| **Traffic on the ground** (LR32-LR38) | `GameComponent_PhobosGroundTraffic`, `GroundHabits`: real world objects between towns, weekly runs, the week they do not come, robbed or met | Goods really moving, and goods really lost |
| **Town sizes** (LR28) | `TownKinds`: Custom Base Framework's kinds, or ours | How many people make and buy |
| **Towns hurt and changing hands** | `SkyCrossfire` (LR11 hits), `TownOwners` (LR30), `TownSavings.Lost`, `NuclearSky`, `CreditUnion.Fell` | Shocks |
| **The telescope's market tie** | `TelescopeMarket`: a seen rock becomes VTE news, the price falls on landing and comes back | The pattern for honest events feeding VTE |
| **VTE's banks** | `VteBanks` (Radio 0.361.0, session 7b, being committed) | Reading and writing VTE by name, standing down when it is missing |

**Not yet anywhere:** a mark that a town is besieged (MD18's freeze waits for one), and any record of a town's output over time.

### RimPacts (wowgag)

**wowgag's [[WG] RimPacts - Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122)**, active in the owner's
list. Read in its decompiled 16 Nov 2026 build; **the members below are unchanged in the installed 7 Dec 2026 build** (compared member by
member with `assembly-archive.py compare RimPacts.dll --back 6 --show`, 9 Dec 2026). No public source was found for it
([trade-price-mods.md](../archive/trade-price-mods.md)). Its figures are its authored balance, not ours.

| What | How it works | Where |
| --- | --- | --- |
| **One economy for the whole world**: Normal, Boom, Recession | A dice roll each quarter, as in "Read this first"; a letter and a chronicle line when it turns. Frozen while a World War lasts | `WorldComponent_RimPacts.EconomyQuarterTick`, `EconomyRecoverChance`, `WorldWarFreezesEconomy` |
| What a Boom or Recession does | Prices +5 in 100 or -8 in 100; traders' silver x1.25 or x0.6; how often traders come x1.2 or x0.65; tributes x1.1 or x0.8; road risk x1.5 in a recession; trade-company upgrades blocked in a recession | `EcoPriceOffset`, `EcoTraderSilverMult`, `EcoTradeFreqMult`, `EcoTributeMult`, `EcoRouteRiskMult`, `TradeExUpgradeBlock` |
| **Prices by faction and goods kind** | Six kinds: raw, food, medicine, weapons, apparel, luxury. A faction's factor is its tech level's base, a fixed lean per faction, a slow drift between quarters (seeded dice), the economy's offset, the World War's stage (early +12 in 100, mid +5, late -25), a world event's offset and treaty offsets, held to 0.8 to 1.2. Weapons and medicine dearer at war | `RptMarketUtility.FactionFactor`, `PriceFactor`, `Drift`; `WorldWarStagePriceOffset` |
| **World events, per faction** | Eight kinds by weighted dice (a good harvest, a find of ore, a specialty, a golden age; a plague, a famine, a crash of all prices, a shortage of raw goods), each with a change of the faction's power and a price offset by goods kind, for 15 days, at a random faction, at most one every 40 days | `RptTuning.WorldEvents`, `FireWorldEvent`, `WorldEventCatOffset` |
| Economic pressure | Only under an embargo: a faction's pressure grows toward a target set by its tech level and ties | `EconomicPressure`, `EconomicTarget`, `EconomicExposure` |
| Wars | Its own list of who is at war with whom, and World Wars between two blocs with stages | `RptMarketUtility.IsAtWar`, `ww*` fields |

### Vanilla Trading Expanded (Oskar Potocki and Taranchuk)

**Oskar Potocki and Taranchuk's [Vanilla Trading Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)**, off in the
owner's game; read in its public 1.6 source (the folder its 1.7 build loads). Its banks, loans and contracts are studied in
[vte-banking-study.md](../archive/vte-banking-study.md). For the economy: **companies start at a random value of 5 to 1,000**
(`Company` constructor), **news comes at random** (`TradingManager.GameComponentTick`, by its news rate) and moves a company's value or a
good's price by a random amount (`RandomPriceImpact`, `AffectPriceRandomly`, `SeasonalPriceUpdates`, `DoPriceRebalances`). The colony's own
sales and purchases also move prices (`ProcessPlayerTransactions`), by chance and a random amount. Its `StatWorker.GetBaseValueFor` prefix
changes market value for the whole game.

### RimMarket (BenFD and Tomson Johnson)

**BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)**, active: haggling, market
reputation, wanted notices and convoys on the road ([vte-banking-study.md](../archive/vte-banking-study.md#wanted-notices)). It has no economy state;
its convoys arriving or lost are trade an honest economy could count. RimPacts already has a bridge to it (`RptRimMarketBridge`).

## Where randomness stays

The owner's rule [O]: honest data wherever possible; an exception needs a strong, valid reason, written here.

| Where | Kept? | The reason |
| --- | --- | --- |
| The economy's own rules (output, trend, verdicts, spill, prices, mood) | **No dice** [A] | Every input is a game fact; the sums are fixed rules |
| The weather of towns far from any map | **Not ours to keep or drop**: the game works out every tile's temperature, with its own day-to-day variation, without a map [C] | That is the world's weather. We read it as data and add nothing. The game simulates no storms or rain off a map, so **the economy uses no off-map storms at all**, rather than inventing them |
| What people say about the economy (radio reports, two towns that disagree) | **No dice** [A] | Reports differ by **what each place has seen and how old its news is**: a far town hears late. That is honest and needs no draw |
| A new save, or this mod added to a running one | **No dice** [A] | Every town starts on its trend, from what the save holds that day. It has no history before; it is not invented |
| RimPacts' and VTE's own draws | **Theirs** | Where a tie lets our measured state stand in for their roll, the cards ask whether it should. **RimPacts' economy roll and every world-event roll are to go** (cards of 9 and 10 Dec 2026), its colony events included: [slice 2](#slice-2-rimpacts-read-again-10-dec-2026) |
| Our existing living-region draws: storms on masts (LR3), random trips (LR32), the week a run does not come (LR36, 5 in 100), a flight that does not come (LR9) | **To change when next touched** | The shared rule reaches them ([card 3](#the-owners-cards-9-dec-2026)): each is made honest, or given its strong reason, when its row is next worked on, with the living region's record. Trips can follow real demand once the economy exists (EC12) |

## How it works

### A town's output, measured

Once a day each town gathers what happened to it; once a quadrum its **output** is summed, and set against its own **trend**. [A]

| Measure | From | Honest because |
| --- | --- | --- |
| **Harvest** | The share of the quadrum's days the town's tile was in growing temperatures, by the game's own temperature for that tile and day, against the same quadrum's share on that tile's ordinary seasonal curve; less under world-wide conditions that stop plants (a volcanic winter, toxic or nuclear fallout where the game holds them for the world or a nearby map); less by the tile's pollution | A cold spring there really was cold. A town on rich warm ground and one on tundra differ by their ground |
| **Trade** | Worth that moved through the town: our ground traffic arriving (LR32-LR36), the colony's trades and orders there (`TownSavings.Traded`, MD17), RimMarket's convoys arriving, where present | Only what arrived counts; robbed goods count as lost (LR37) |
| **Damage** | Hits (LR11), a change of owner (LR30), a nuclear strike, people lost, its faction at war (RimPacts' real wars, else the game's hostility), a neighbour fallen | Each is something that happened |
| **Money** | The credit union's vault, loans paid out, repaid and missed (MD18), the town's savings (LR29) | Saved figures, not guesses |
| **Size** | People, by the town's kind (LR28) | A city makes and buys more than a vicus |

**Output** = people x (a base of crafts and services + harvest + trade) x (1 - damage), in silver a quadrum [A: base and weights to tune;
the base keeps a town of no trade and no farms from reading zero]. **Trend** = the average of its last 8 quadrums (two game years) [A],
started at the first quadrum's output. **Gap** = output against trend, as a share.

### Verdicts: Boom, Normal, Recession

Worked out for each town, each faction (its towns summed), the region round each home (the towns that really trade with it) and the world.

| Verdict | When [A] | Real-world grounding |
| --- | --- | --- |
| **Recession** | Output fell two quadrums running, each fall at least 1 in 100 of the trend (the least size: the owner's card of 10 Dec 2026), or the gap is below -4 in 100 | "Two quarters of falling output" is a common rule of thumb; the US NBER's dating committee instead judges a broad, lasting fall. From general knowledge; not checked against a source for this record |
| **Boom** | The gap above +5 in 100 (two quadrums running until the owner's card of 10 Dec 2026: one, the recession's test mirrored) | Output well above its trend |
| **Normal** | Otherwise. **Leaving** a verdict needs the gap back halfway to zero (hysteresis), so a verdict does not flicker | |

**Two changes of 10 Dec 2026** ([the world by breadth](#the-world-by-breadth-built-10-dec-2026)): the **world** is also in hard times, or
booming, when towns making more than 7 in 100 of its output are; and a **boom** is measured against the usual in ordinary times, leaving out
quadrums spent in hard times, so climbing back after a disaster is not a boom.

### Several levels deep, with damping

```mermaid
flowchart LR
  subgraph Facts[What happened]
    W[Tile temperatures, world conditions, pollution]
    T[Traders arrived or robbed]
    C[Colony's trades, orders, loans]
    D[Hits, falls, wars, strikes]
  end
  W --> H[Harvest]
  T --> TR[Trade]
  C --> TR
  D --> DM[Damage]
  H --> O[Town output]
  TR --> O
  DM --> O
  O --> V[Town verdict and gap]
  O -- its purchases, by real trade shares, one quadrum later --> TR2[Neighbours' trade]
  TR2 --> O2[Neighbours' output]
  V --> F[Faction verdict]
  F --> Wd[World verdict]
  V --> M[Hardship: the loans' mood]
  M --> L[What the credit union lends]
  L --> C
  V --> P[Prices by goods kind]
  V --> S[Traders' silver and trips]
  S --> T
  Wd -. when RimPacts is active .-> RP[RimPacts' economy state]
  V --> N[Reports by radio, the Ledger]
```

- **Spill** [A]: a town in trouble buys less from its partners, by **the share of its trade each partner really had** in the last two
  quadrums, one quadrum later. That reaches their output, and from there their partners', each step smaller since no town buys all of a
  partner's output.
- **Damping** [A]: each step passes on at most the partner's share (below 1), a quadrum late; a town's loss passes along once a quadrum, never
  back to where it came from in the same quadrum; and every factor that follows a verdict is held to a span (prices 0.8 to 1.2, as RimPacts
  holds its own; hardship 0.7 to 1.5 inside `LoanRule`'s 0.25 to 4). So nothing runs away.
- **The credit loop** [A]: hard times raise hardship; the credit union lends less and acts sooner on missed loans (already built); vaults grow
  more slowly as output falls. Good times do the reverse. That is the lending side of a boom and its bust, from figures already saved.

## The rows

| Row | What | Lets, stops, changes, noticed by | Cost | Risk and setting |
| --- | --- | --- | --- | --- |
| EC1 | **Towns measured**: harvest, trade, damage, money and size, each day, as above [A] | **Changes** nothing by itself. **Noticed by** every row below | A pass over towns spread through the day ([cost](#cost)) | None. The economy's master switch, **on** [A] |
| EC2 | **Output, trend and verdicts** for town, faction, region and world [A] | **Lets** booms and recessions have causes. **Noticed by** the Ledger, radio reports, loans | Once a quadrum, one pass | None |
| EC3 | **Hardship feeds loans**: `CreditUnion.Mood(town)` from the town's gap and its faction's verdict [A: gap -10 in 100 gives about 1.3; +10 in 100 about 0.85] | **Changes** what a loan costs and how soon a missed one is answered, as the owner asked. **Noticed by** the credit union's terms window | One figure a town, kept from the quadrum | Low: dearer loans in hard times, shown before taking |
| EC4 | **Spill and damping** between trading partners | **Lets** a famine in one valley reach the next town's market a season later. **Noticed by** the towns that traded with it | Only along trade that happened | None |
| EC5 | **Besieged, measured** [A]: a town of a faction really at war, hit within 10 days, and nothing arrived for 10 days though its runs were due | **Lets** MD18's freeze of an account work as the owner chose ("hostile, besieged, or no radio path"). **Noticed by** the credit union, the town's card, the radio | From EC1's facts | Low: an account is frozen while it lasts, and you are told |
| EC6 | **The Ledger's economy page**: world, faction and nearby towns' verdicts, a line of each one's output over time, and **why** (the facts that moved it). **A town's figures appear once they are found out by listening** [O, card 9]: its news heard on the colony's radio, or told by a trader; a far town's news is older. World and faction verdicts are public news. A setting shows every town [A, as LR2's "all known"] | **Lets** a player trace a recession to the frost that caused it | Drawn only while open | None |
| EC7 | **Market reports by radio**: a weekly report on the trade net, the region's news on [the radio station](living-region.md#e-with-your-own-station), a town's operator telling you times are hard [A]. **Found out by listening**, like a town's radios (LR2): a far town's news comes later | **Changes** what a radio desk is worth to a trader colony. **Noticed by** the operator | One line a week | None |
| EC8 | **Prices by goods kind**, where RimPacts is not the price layer: food dearer where harvests failed nearby, weapons and medicine at war, raw goods after a mine is lost; others unmoved. One late factor on the trade window's price, never letting a good be bought and sold back at a profit ([trade-price-mods.md](../archive/trade-price-mods.md)) [A]. **How strongly is a setting, 0.8 to 1.2 by default** [O, card 10]; **a lean could fade over two or three quadrums** after its cause ([note, 10 Dec 2026](../archive/living-economy-next.md#what-prices-remember-note-on-ec8)): the span RimPacts' players know, with steps from none to wide for those who want it harsher [A: the wide end about 0.6 to 1.6] | **Lets** a colony that farms through a regional famine sell well. **Changes** where you trade. **Noticed by** the trade window, MD17's orders | One look-up a row; worked out once a quadrum | Low. The setting above, its default 0.8 to 1.2 [O] |
| EC9 | **Traders' silver and stock** follow their town's output [A], where RimPacts does not already | **Stops** a starving town from buying all your luxuries | On the game's own stock renewal | None |
| EC10 | **Towns' savings and vaults grow by output** (LR29's figure per person times the town's output against its trend) | **Lets** a booming town buy its HF set sooner | Already daily | None |
| EC11 | **RimPacts' economy set by ours**: at its quarter, its state follows our world verdict instead of its roll; its letters, prices and traders then tell the same story ([card](#the-owners-cards-9-dec-2026)) | **Stops** two economies disagreeing. **Noticed by** everything RimPacts' state moves | One by-name patch, once a quarter | Low. A setting, **on** where RimPacts is [A] |
| EC12 | **Trips follow demand**: ground traffic between towns goes where there is something to sell and someone to buy, by EC1's figures, in place of the random trips (LR32) | **Lets** the traffic on your radar say where the money is. **Noticed by** whoever listens to the roads | Same as today's trips | None. Touches the living region's own rows: with that record, on the owner's word |
| EC13 | **RimPacts' world events from real causes**: a famine only where harvests failed, a plague after real sickness or a strike, a golden age after a long boom ([card](#the-owners-cards-9-dec-2026)) | **Stops** a famine in a good year | By name, from EC2 | Low |
| EC14 | **Designed in full on 31 Dec 2026, and changed: [a stock market](stock-market.md)**, its first four slices built on 1 Jan 2027 (shares in towns too, since a faction's hardly move). As first sketched: **a stock market** ([card](#the-owners-cards-9-dec-2026)): shares in a faction's trade, priced from its measured output and recent growth, paying a share of real output; bought and sold through a credit-union account [A]. **Returns below the vanilla economy's**, as MD18's dividends (no loop that makes value from nothing) | **Lets** a colony bet on a neighbour's recovery. **Changes** what a peace or a war is worth to you. **Noticed by** the Ledger, the radio | One price a faction a quadrum | Moderate: silver can be lost in a recession. A setting, **on** [A, a moderate risk starts on] |
| EC15 | **VTE fed honestly** when it is active: our events become its news (as `TelescopeMarket` does), its companies' values follow our measured factions ([card](#the-owners-cards-9-dec-2026)) | **Stops** VTE's dice from contradicting ours | By name, as today's tie | Low |
| EC16 | **What towns pay for help** (rewards for [help by radio](../archive/radio-help-and-favours.md), bounties) follows their means [A] | **Lets** a rich town pay well and a poor one ask a favour instead | From EC2 | None |
| EC17 | **A raid gets its reason, never its being**: when the storyteller sends raiders from a faction in recession, the letter may say why ("their harvest failed twice") [A] | **Lets** a threat have a story. **Stops** nothing the storyteller chose | One line on a letter | None. The storyteller rule |
| EC18 | **Whole without RimPacts** [O: the owner means to retire it]: every effect of RimPacts' economy has a form of ours, used when RimPacts is absent. Prices by goods kind (EC8), traders' silver and stock (EC9), road risk for our own traffic by the region's verdict [A]. **How often the storyteller's traders visit stays the storyteller's** [A]: ours changes what they carry and how much of our own traffic moves, never its choice of visits | **Lets** the owner switch RimPacts off and lose no economy. **Noticed by** the trade window, the roads | As EC8 and EC9 | Low |
| EC19 | **Moving from RimPacts** [O: "a migration module of some sort"]: what the economy needs carried across when a save drops RimPacts. **Not its economy state**: ours is measured, so it needs none. **Its wars are**: who is at war with whom feeds EC1's damage. Until the living region has wars of its own ([LR17-LR19](living-region.md#d-in-tune-with-the-storyteller)), a migration copies RimPacts' wars and World War sides into ours before it is removed; without either, the game's own hostility stands in [A] | **Stops** a migration from making a world at war look peaceful | Once, at migration | None. The migration module is its own design, when the owner asks |
| EC20 | **Every town measured in full** [O, by card], with **finer settings for towns far out if performance needs them** [O]: for example how far from a home towns are measured in full, the rest summed by faction from their count, tech level and wars [A] | **Stops** a far famine from being less real than a near one | The figures under [cost](#cost), measured before any such setting is offered | None |

## Cost

**Performance first** (`src/PhobosRadio/AGENTS.md`). Measured with `perf.py` once built, on the owner's colony (asked first). [A]

- **Per tick: nothing.**
- **Daily**: the owner's world holds about 480 towns across 16 factions (newest save, 9 Dec 2026). A pass each game hour over a 24th of them
  (about 20 towns): a dozen sums and one tile temperature each (the game's own, kept per tile for the day). Expected well under a millisecond
  an hour [A, to measure].
- **Quadrum**: one pass for outputs, trends and verdicts, and the spill along trade that happened (a few thousand pairs at most).
- **Events**: counted where our code already sees them (trades, arrivals, hits, falls, loans); no new patch for them. New patches: the price
  factor (EC8, a late postfix), RimPacts' quarter (EC11), VTE's news (EC15).
- **Saved**: one readable line a town [A]: this and last quadrum's output, trend, the quadrums in its verdict and the running sums, about 100
  bytes, so **about 50 KB in the owner's world** [sum]. Faction and world outputs for 40 quadrums (ten game years): a few KB. One readable line a
  town follows the living region's choice (saves were measured there; compression was not worth it).

## The storyteller

The economy changes prices, loans, savings, traders and words. **It never sends, sizes, brings forward or cancels a threat** (`src/AGENTS.md`).
Hard times do not breed raids here: that would be a second storyteller. The one precedent for a threat with a cause, MD18's debt collectors,
needed the owner's word, a setting and the storyteller's own raid; nothing here asks for another.

**One exception, on the owner's word** (card 3 of 10 Dec 2026, [slice 2](#slice-2-rimpacts-read-again-10-dec-2026)): **RimPacts' own colony
world events** (blight with plague, drought, meteors, ruined prices, and its boons) are fired from causes measured on the colony's own ground
instead of RimPacts' dice. These are RimPacts' events, not the storyteller's raids, and the threats are RimPacts' own; ours only decides
when a real cause is there. Its setting and risk grade are slice 2's design, for the owner. Separately, our measured recessions now count
towards RimPacts' World War trigger (card 1); **starting a World War stays RimPacts' choice**.

## What a next game would need

The rules are game-free [A]: `EconomyRule` in `src/PhobosFramework/Rules/` (output, trend, verdict with hysteresis, spill, hardship), tested with
xUnit, as `LoanRule` and `MarketMemoryRule` are. **A next game supplies**: places with a size and a position; for each, a harvest signal from
its own climate, trade that moved and damage; and what the verdicts move there (prices, lending). Should a second game want it, the rule
classes move to a shared library then. Everything RimWorld-only (tiles, Defs, RimPacts, VTE) stays in the radio and framework mods' adapters.

## Graphs

The owner, 9 Dec 2026: "Graphs will be important too to such features as these which will be involved." [O]

**What we have** [C]: `PhobosWidgets.HistoryGraph` and `HistoryGraphs` (D'thorga Framework, `UI/PhobosWidgets.cs`) draw one or several
series on the game's own `SimpleCurveDrawer`, with marks on the line (`CurveMark`); `HistoryRing` keeps the samples; `GraphScaleRule`
keeps a graph from lying flat on its floor; the same file draws small lines for rows. All speak in hours today.

**What the economy needs** [A], each built once in the framework's UI kit, for every later use:

| Need | Why |
| --- | --- |
| **A time axis in quadrums and years** | An economy's story is told over years, not hours |
| **Boom and Recession shown as bands behind the line** | The verdict and the figure it came from, in one look |
| **Output and its trend together** | The gap, which decides the verdict, is the space between them |
| **A mark for each cause**, saying it on hover ("a hard frost at Tarn Hollow", "the Thursday caravan robbed") | The owner's rule: a player can trace every turn to what caused it |
| **Small lines in rows**: a town's card, the Ledger's faction rows, a share's price | Many at a glance, the detail on a click |
| **Prices by goods kind** over time, and **share prices** (EC14) | What a trader and an investor each want to see |
| **Colours told apart without colour**: Boom and Recession differ by pattern or label too, not only green and red | Readable by colour-blind players |

**Cost**: drawn only while the window is open; at most 40 points a series, from the saved quadrum history; nothing kept between frames but
the curve, rebuilt when a quadrum turns [A].

## Libraries

**None in the mod** [A, the owner agreed Math.NET has no use left]. The owner then asked whether **other libraries** would now suit better.
The agent's answer:

- **Math.NET would only come back** if the spill were solved all at once as an input-output system (Leontief's model: every level's sum in one
  matrix sum). Spreading it a quadrum a step is the same sum, far cheaper for about 480 towns, and more honest, since money takes time to travel.
  So no.
- **No chart library fits RimWorld's windows**: they are drawn by immediate-mode calls each frame, where Unity chart packages expect a
  different interface. The game's curve drawer and our widgets serve.
- **Where a library helps is outside the game, for tuning**: a game-free tool in phobos-modkit that replays a save's towns (their tiles,
  trades and hits from the save index) through the economy's rules quadrum by quadrum, and draws the cycles, so the [A] figures are
  tuned against the owner's own world before anything ships. **numpy is installed already**; the graphs can be drawn as SVG by the tool
  itself or on a D'thorga Companion page, so **nothing new needs installing**. If the owner wants richer plots, matplotlib
  (its own BSD-style licence) is the one to ask for.

## Slices proposed [A]

1. **Measure and tell**: EC1 to EC7 (measures, verdicts, hardship to loans, spill, besieged, the Ledger page with its graphs, radio
   reports). Nothing yet moves prices, so it can be watched for a while. **The tuning replay tool beside it.**
2. **One economy with RimPacts**: EC11, then EC13.
3. **Whole without RimPacts**: EC8 to EC10, EC16, EC18.
4. **Trips by demand**: EC12, with the living region's record.
5. **A stock market**: EC14, now [a design of its own](stock-market.md) with its own slices (list `sx`), the first four built.
6. **VTE, when switched on**: EC15. **Moving from RimPacts** (EC19) when the owner asks for the migration.

## As built: slice 1 (10 Dec 2026)

What differs from the design above, and what it chose where the design left it open [A, agent choices for the owner to revise]:

- **Where it lives**: the rules are `EconomyRule` and `EconomyPlace` in `src/PhobosFramework/Rules/EconomyRule.cs` (15 xUnit tests); the
  measures and what reads them are `src/PhobosRadio/Services/LivingEconomy/LivingEconomy.cs`; every figure is in `RadioRulesDef.economy`
  (`Rules.xml`), its defaults the record's.
- **Harvest**: each day a town's tile is sampled at its hour (a 24th of the towns each game hour). Its real temperature is the game's own:
  the seasonal curve, plus the tile's day-to-day variation (`TileTemperaturesComp.OffsetFromDailyRandomVariation`, the game's Perlin
  weather, read as data), plus world-wide conditions' temperature offsets (a volcanic winter). Growth follows the game's default plant
  (nothing below 0 C or above 58 C, whole from 6 to 42 C). The harvest share is growth in those temperatures against growth on the
  seasonal curve alone, so seasons never read as a recession. Toxic fallout halves it; the tile's pollution lowers it.
- **Trade**: a trading party's arrival counts **150 silver** [A] for the town it left and the one it reached (parties carry no goods
  value of their own); a robbed party's 150 is lost to its town; the colony's trades count at their value. **Partners' shares are halved
  at each quadrum's turn**, so they read about the last two quadrums.
- **Money is shown nowhere yet and not summed into output**: a town's savings and vault grow from its output (EC10), so summing them in
  would count it twice.
- **War days count only where RimPacts lists real wars**: without it, every faction is hostile to raiders all the time, which says nothing
  of an economy, so war shows only through the hits.
- **A nuclear strike** counts for a town on the burst's tile or the next.
- **The quadrum is the game's own** (`TicksAbs / TicksPerQuadrum`), so it turns with the game's calendar.
- **The region round each home** has no verdict of its own yet: the Ledger lists heard-of towns nearest a home first.
- **Found out by listening**: a town is heard when the week's market report reaches a home's radio (midday of every seventh day; each town
  near a home whose radio a home hears, by the ordinary link sum), when its news letter is delivered, or when the colony trades with it. The
  Ledger shows its figures up to the quadrum it was heard in, and says how old they are. The radio station's region news is not built yet.
- **Graphs**: `PhobosWidgets.PeriodGraph` (quadrums on the axis, Boom and Recession as bands with their word, causes as marks) and a
  `Sparkline` for plain lists, in the Framework's UI kit. **The UI kit's gallery pictures are now stale**; retaking them needs the owner's word.
- **Cost** (to measure with `perf.py`, on the owner's word): nothing per tick; each game hour a look at every town's id and two
  temperatures and a few sums for about 20; once a quadrum one pass over the towns, their partners and factions. Saved: one readable line a
  town, faction and the world.

## The tuning replay tool (built 10 Dec 2026)

**`python scripts/economy-replay.py`** runs the real rules over a save's whole past and says what they would have made of it. It
starts no game. The owner's go: "Go ahead with the replay tool" (10 Dec 2026). [O]

- **What it replays** [C]: every town's harvest since the game began. RimWorld seeds a tile's day-to-day weather by the tile's
  number alone (`TileTemperaturesComp`: never the world's seed), so every past day's temperature can be worked out again exactly,
  and with it the growth sums `LivingEconomy.Sample` would have gathered, a sample a day at each town's own hour.
- **Checked against the game** [measured]: PG19 held each town's growth sums for the quadrum in progress. For all 469 towns the
  tool's sums for the same days agree with the save's, to the one decimal place the save keeps. Every report repeats this check.
- **The rules are not written a second time**: `tools/EconomyReplay` compiles `EconomyRule.cs` straight from `src/`, as the rule
  tests do, and takes any figure of `EconomyFigures` by name (`--set recessionGap=-0.08`, `--sweep boomRun=1,2`).
- **A town's turn is the rule's own** (Framework 0.577.0): `EconomyPlace.Turn` sums a town's quadrum, steps its verdict and works
  out its spill, and both the game (`LivingEconomy.Turn`) and the tool call it. What the tool's `Program.cs` still follows by hand
  is only the order round it: towns, then their spill, then factions, then the world. **A change to that order is made in both.**
- **Where it lives**: the game-free part is phobos-modkit's `replay` command (1.227.0; how long each state lasts, 1.228.0) (`external/phobos-modkit/docs/replay.md`) and
  its `rimworld-save climate` report; this repository adds `config/replays.json`, `scripts/economy-replay.py` (which towns count,
  the sampling hour, the check) and `tools/EconomyReplay`. **A next game needs** its own two programs and a `config/replays.json`.
- **What it cannot know** [C]: a save keeps no history of volcanic winters, toxic fallout, pollution, wars, hits, raids, changes
  of owner or the colony's trades. So the replay is harvests, plus the save's weekly trade routes taken to have always run.
  `--keep FILE` writes the history and `--inputs FILE` runs one changed by hand, to ask what a hit or a war would do. Every town
  counts as 50 people, so a faction's sum weighs its towns alike.
- **Graphs**: the report carries its charts as data, which D'thorga Companion draws; in a console they are tables.

### What the first run showed (PG19, 469 towns, 77 quadrums, the rules' own figures) [measured]

| # | Finding | The figures |
| --- | --- | --- |
| F1 | **Half the towns never move.** At 233 of 469 the weather never changes how crops grow: their tiles stay inside 6 to 42 degrees, or too cold to grow at all | 233 never left Normal. This is honest, and it means most of the world is still until trade, war or the colony touches it |
| F2 | **"Fell two quadrums running" has no least size.** A fall of any size counts, so sums that barely move flicker | The world: Recession in 16 of 77 quadrums, never more than 0.4% below trend, 24 changes of state; it entered a recession 12 times, 9 of them one quadrum long, the longest 3. **How fragile that is**: the owner saved PG19 again a little later the same day, which moved the one trade route's arrival days, and the world's count became 12 of 77 (11 times, the longest 2) with nothing else changed. The Fallen Empire: 14 recessions within 0.2%. With `recessionRun` 3: 4 for the world; 4: 1; without the test: 0, and towns' recessions go from 8.7% to 5.0% of town-quadrums |
| F3 | **Booms almost never happen.** A boom needs +5% two quadrums running; a recession needs -4% once | 0.3% of town-quadrums in Boom against 8.7% in Recession. With `boomRun` 1: 3.0%. With `boomGap` 0.03: 0.7% |
| F4 | **Towns at the cold edge flicker.** Their harvest share divides by a season's sum barely over the half growing-day the rule asks, so mild weather reads as up to 3.8 times a harvest (held to 1.5) | Bonna changed state 38 times in 77 quadrums, Evene 36. `harvestMost` 1.25 hardly calms it (10.5 to 10.2 changes a town); 1.0 does (5.1) but ends good harvests |
| F5 | **A weekly run comes 2 or 3 times a quadrum by the calendar alone** | PG19's one route gave 44 town-quadrums a cause of trade up or down with nothing changed |
| F6 | **A loaded game loses a little growth**: the saved line keeps the growth sums to one decimal place, so each load rounds them again | 7 of 469 towns were up to 0.09 of a growing day from the exact sum after two days. Three decimals would end it [A]; a small fix, not yet made |

### The owner's cards on the findings (10 Dec 2026)

Asked by question cards; each card as put, the chosen option first. [O] **All four are built** (Framework 0.577.0, Radio 0.377.0),
replayed before and after: [what they changed](#the-four-answers-built-10-dec-2026).

**1. What "output fell two quadrums running" should need** (F2).

- **Chosen: a least size**: a fall only counts when it is at least a set share of the trend (about 1% each quadrum [A], to tune).
  Slow real slides still show; rounding noise does not.
- Three quadrums running: replayed, the world's false recessions drop from 16 to 4; still any size.
- Drop it, the gap alone: replayed, no false recessions; a slow slide never shows until it is 4% deep.
- Keep as it is.

**2. How a boom is reached** (F3).

- **Chosen: one quadrum above +5%**: the recession's test, mirrored (`boomRun` 1). Replayed: 3.0% of town-quadrums.
- +3% two quadrums running: replayed, 0.7%.
- Keep as it is: booms rare by design.

**3. How a quadrum with almost no growing season counts** (F4).

- **Chosen: it needs a real growing season**: the harvest counts only where the season alone would give at least about 3 of 15
  full growing days [A, to tune]; below that it reads as ordinary.
- Cap good harvests at 1.25: replayed, almost no calmer.
- Keep as it is: marginal land is boom and bust on purpose.

**4. How a weekly run's trade is counted** (F5).

- **Chosen: over two quadrums**: trade is compared over the last 30 days (4 or 5 runs) instead of 15 (2 or 3).
- By what was due: a run that came is ordinary, one that did not is a loss; the most exact, the most work.
- Keep as it is.

### The four answers, built (10 Dec 2026)

Framework 0.577.0 and Radio 0.377.0, on the word the owner gave the slice 2 session by card the same day (that this session builds
them now). Each is a figure of `EconomyFigures`, in `Rules.xml`, so the replay tool sweeps it.

| Card | As built | The figure |
| --- | --- | --- |
| 1 | A fall counts only when output dropped by at least a share of the trend it is set against (`EconomyRule.Fell`) | `fallLeast` 0.01 [A]. Replayed at 0.005, 0.01, 0.02 and 0.03: the world reads the same at all four, and towns' recessions go 5.0%, 4.0%, 3.1%, 2.8% of town-quadrums. 1% kept |
| 2 | A boom after one quadrum above the line | `boomRun` 1 [O] |
| 3 | The harvest counts only where the seasonal curve alone gives enough growing days that quadrum; below it the weather reads as ordinary. Blight and pollution still count. For part of a quadrum, the days are scaled to the days measured | `growingDaysLeast` 3 of 15 [A]. Replayed at 2, 3, 4 and 5: changes of state a town 8.1, 7.3, 6.2, 4.8; booms 1.9%, 1.6%, 1.2%, 0.8%. 3 kept: higher calms more only by taking harvests away from more towns |
| 4 | A town's output counts its trade as the average of this quadrum's and the last, and "more trade" or "less trade" is told from that average's change. The first quadrum counts its own alone | `tradeQuadrums` 2 [O] (1 is the old way). The saved line keeps the trade of the quadrum before last; an older line takes the last quadrum's for it |
| F6 | Growth sums are saved to three decimal places, not one [A: the agent's fix, no card] | - |

**Before and after** [measured: `economy-replay.py` on PG19's history of 10 Dec, 469 towns, 77 quadrums, the same gathered inputs
for both; "before" is the new code with the four figures set to the old rule, which gives the old code's counts]:

| | Before | After |
| --- | --- | --- |
| The world: Recession quadrums of 77 | 12 (11 times: ten of one quadrum, one of two) | **0** |
| The world: Boom quadrums of 77 | 0 | **0** |
| The world's furthest from its trend | -0.4% to +0.6% | -0.3% to +0.5% |
| Factions that ever leave Normal | 15 of 16 | 2 of 16 (Ryūmon Protectorate: 5 Boom, 8 Recession; Filth Toxers: 2 Recession) |
| Towns' quadrums: Normal / Boom / Recession | 90.9% / 0.3% / 8.8% | 94.4% / 1.6% / 4.0% |
| Towns' booms: times, usual length, longest | 40, 2, 7 | 513, 1, 7 |
| Towns' recessions: times, usual length, longest | 2,462, 1, 8 | 1,266, 1, 8 |
| Changes of state a town | 10.5 | 7.3 |
| Towns that never leave Normal | 233 | 248 |
| Town-quadrums whose cause is trade | 44 | 2 |

- **The world never leaves Normal on harvests alone** [measured]. 469 towns' weather averages out: the world's sum stays within
  half of one in 100 of its trend through all 77 quadrums. So with these rules a world recession or boom comes only from what
  moves many towns at once: a volcanic winter or toxic fallout (every harvest), a war, strikes, trade lost. A save keeps none of
  those for its past, so the replay cannot show one. **This mattered for slice 2**: RimPacts' World War waits on recessions, so
  the owner answered that the world turns by breadth too ([next](#the-world-by-breadth-built-10-dec-2026)).
- **Some towns still swing, honestly** [measured]: about a dozen with a real but short growing season change state 35 to 44 times
  in 77 quadrums (Lipusmepolis 44, output from 11% below to 18% above its trend). Their harvests truly vary that much; this is
  the "marginal land is boom and bust" the third card's last option described, now only where a season is real.
- **One extra weekly run can still tip a new town** [C]: with under two years of history the trend is short, so a run more in one
  quadrum lifts it enough that the two quiet quadrums after read as a fall. In the replay it happens to no town after its first
  two years.

### The world by breadth (built 10 Dec 2026)

Framework 0.578.0, Radio 0.378.0. **The owner's card** (10 Dec 2026, asked by the slice 2 session, which uses the world verdict for
RimPacts), the chosen option first [O]:

- **Chosen: also by breadth.** The world is in hard times when a set share of its towns or factions are, and booming likewise. Still
  honest data; the share is tuned with the replay tool so the world turns now and then, and RimPacts World Wars stay possible after
  real widespread hardship.
- Keep the world's own output (this session's lean): RimPacts' economy and its World War trigger go quiet until something huge happens.
- Finer lines for the world (about 1 in 100): follows small weather swings again.
- Keep, but recessions stop counting for World Wars (would have reversed the owner's earlier card 1).

**As built** [A, the agent's choices within the card]:

- **The share is of the world's output, not a count of towns**: towns making more than `worldRecessionShare` (0.07) of the world's
  output in hard times put the world in hard times; `worldBoomShare` (0.07) likewise for a boom. A great city in trouble weighs more
  than a hamlet. Once in, the world holds while the share stays at half the line. The world's own output still decides when it says more
  (`EconomyRule.Breadth`, `EconomyPlace.CloseWorld`). Towns, not factions: factions are few and very unequal (16 here, from 6 to 75 towns).
- **A boom is measured against the usual in ordinary times** (`EconomyPlace.OrdinaryTrend`). Found while tuning: replaying a volcanic
  winter, most towns read as booming for most of two years after it, because the lean quadrums pulled down their two-year usual and an
  ordinary harvest then stood more than 5 in 100 above it. Leaving the quadrums spent in hard times out of the usual for the boom test
  ends that; hard times still use the plain trend.

**Tuning** [measured: PG19's history of 10 Dec, 469 towns, 77 quadrums]. The weather alone puts 1 to 9 in 100 of towns in hard times
each quadrum, highest every Aprimay. Three staged troubles were added to the same history by hand (`--inputs`), at quadrum 40; each is an
approximation, labelled so: a volcanic winter (every harvest cut to 60 in 100 for two quadrums, about 7 C colder), toxic fallout (every
harvest halved for one quadrum) and a great war (the two largest factions, 143 of 469 towns, at war four quadrums and each town struck once
a quadrum).

| The line | Weather only | Volcanic winter | Toxic fallout | Great war |
| --- | --- | --- | --- | --- |
| 0.06 | 24 quadrums, 12 times, longest 3 | 26, longest 3 | 25, longest 3 | 29, longest 5 |
| **0.07 (chosen)** | **4 quadrums, 4 times, each 1** | **6, longest 2** | **5, each 1** | **9, longest 5** |
| 0.08 | 2, each 1 | 4, longest 2 | 3, each 1 | 7, longest 5 |
| 0.10 | none | 2, longest 2 | 1, 1 | 4, longest 4 |

**Why 0.07**: the world turns now and then on weather alone (4 times in 77 quadrums, about once in five game years) but never for the
3 quadrums or more a RimPacts World War needs; a war that really spreads holds it in hard times for as long as the war and one quadrum
more. 0.06 turns 12 times in the same 19 game years, once for 3 quadrums; 0.10 never turns on weather.

**Before and after on PG19's own history** (no staged trouble): the world's hard times 0 of 77 quadrums before (Framework 0.577.0), 4
after, each one quadrum long, never a boom; towns' booms 1.6 to 1.3 in 100 town-quadrums (the boom fix), hard times unchanged at 4.0;
changes of state a town 7.3 to 6.9.

## The owner's cards (9 Dec 2026)

Asked by question cards; each card as put, the chosen option first. [O]

**1. RimPacts' Boom and Recession, when RimPacts is present.**

- **Chosen: ours sets it**, with the owner's note: "and I will likely be disabling RimPacts at one point, as soon as ours becomes greater
  than it. There'll likely be a migration module of some sort too for players like myself who wish to migrate from RimPacts and to our own
  mod(s)." (EC11, EC18, EC19)
- Read it, add ours on top: RimPacts' dice stay; its state is one more input.
- Stand apart: two economies side by side, free to disagree.

**2. During a RimPacts World War** (its economy freezes; its war stages move prices).
- **Chosen: yes, war included**: our verdict keeps setting RimPacts' state; its war-stage prices stay on top as its own.
- Respect its freeze: our verdict shows on our Ledger only until the war ends.

**3. How far the honest-data rule reaches.**

- **Chosen: every game, as a shared rule**: written into phobos-modkit (1.223.0, `rules/designs.md`); existing dice change when next
  touched, not in a sweep.
- This repository's living world: the economy, the living region and their ties, as each is next touched.
- The economy only.

**4. What next.**

- **Chosen: design only for now**, then, the same day, **all of it, slice by slice** (the build handoff; status line above).
- Go for slice 1 (measure and tell).
- Slices 1 and 2 together.

**5. RimPacts' world events** (eight per-faction events by weighted dice).
- **Chosen: fire them from real causes** (EC13): a famine only where harvests failed, a golden age after a long boom.
- Suppress them; our own events do their work.
- Leave them as they are until RimPacts is retired.

**6. A stock market.**

- **Chosen: yes, ours, a later slice** (EC14, slice 5).
- Yes, and sooner, right after measure-and-tell.
- Only VTE's, fed by our data, when VTE is switched on.
- No stock market.

**7. How detailed.**

- **Chosen: every town**, with the owner's note: "and maybe for performance reasons, if needed, we can have more finely grained
  options/settings for those that are farther out." (EC20)
- Near homes in detail, the rest by faction.

**8. A library for the simulation.**

- **Chosen in part: Math.NET has no use left**, with the owner's question: "but are there other libraries that would now be more suitable
  instead?" Answered under [Libraries](#libraries).
- Math.NET Numerics anyway, for statistics later.

**9. `ec-found-out`: are towns' booms and recessions found out by listening, or shown on the Ledger from the start?** (answered on
D'thorga Companion's Decisions page)

- **Chosen: found out by listening**: a town's figures appear once your radio has heard its news or a trader told you; far towns' news
  comes later. A setting shows everything. (EC6, EC7)
- Shown from the start: every town's figures and graphs on the Ledger at once.

**10. `ec-price-strength`: without RimPacts, how strongly should hard and good times move prices by goods kind?**

- **Chosen: a setting, 0.8 to 1.2 by default**: steps from none to wide; the harsh end for players who want it. (EC8)
- Like RimPacts, 0.8 to 1.2, fixed: the span its players know, so retiring it changes nothing they feel.
- Wider, 0.6 to 1.6: a real famine can make food very dear; harsher, more to gain for a farming colony.

**For when slice 1 is near**: the [A] figures (weights, the Boom and Recession thresholds, the hardship span), tuned with the replay tool
first.

## Slice 2: RimPacts read again (10 Dec 2026)

Read for EC11 and EC13 before building, as the build handoff asks, in **RimPacts' build of 10 Dec 2026** (it updated that morning; kept in the
archive the same day with `assembly-archive.py snapshot`), with `query-code.py` on the kit's decompile of it. Everything here is [C] unless
marked.

**What that update changed** (`assembly-archive.py compare RimPacts.dll --back 1`, against 7 Dec): 53 added, 4 removed, 38 new bodies, all
in aid, marriage, legions and vehicle arrivals. **No economy or world-event member changed.** Two callers changed: `WorldComponentTick` gains
`AidExitStuckTick250`, and `ProcessDynamicsQuarter` gains a peace factor (`N6LgPeaceMult`); neither touches the economy.

### Its economy, as read

- **The state**: `RptEconomyState` (Normal 0, Boom 1, Recession 2), saved as the int `economyState` with `economyQuartersInState`
  (`ExposeEcoExpo`).
- **The quarter**: `EconomyQuarterTick` (private). It returns at once while `WorldWarFreezesEconomy()` is true (`wwActive`; it also counts
  `wwEcoFrozenQuarters`, read only by a log line). From Normal, `Rand.Value` below 0.2 is Boom and below 0.4 Recession. From Boom or Recession,
  `Rand.Chance(EconomyRecoverChance())` returns to Normal (its setting `ecoRecoverChance`, 0.4, plus 0.1 a quarter in the state, at most 0.9).
  **It never goes from Boom straight to Recession, or back.** On a turn it writes the state, zeroes the count, calls
  `WorldWarNoteEconomyQuarter`, `SendEconomyLetter(next)` and adds chronicle kind 8 (`Rpt_Chron_EcoShift`). It runs from `QuarterlyCheck`, or,
  when RimPacts spreads its quarter events out (`SpreadNow`), from `FireQuarterEvent` kind 20 on a day within the quarter.
- **What everything reads: the `Economy` property, which returns Normal whenever `WorldWarActive`**, whatever is saved. Its readers:
  `EcoPriceOffset`, `EcoTraderSilverMult`, `EcoTradeFreqMult`, `EcoTributeMult`, `EcoRouteRiskMult`, `EcoRouteIncomeMult`,
  `EcoCourtEventMult`, `TradeExUpgradeBlock`, `EffectiveCompanyLevel`, its window line, tooltips and trade tab. **So writing the saved state
  alone does nothing during a World War.**
- **The World War trigger waits on recessions**: `WorldWarCanTrigger` and `WorldWarPlayerCanStart` need `wwRecessionPeakQuarters` to reach
  `WorldWarRequiredRecessionQuarters` (2 plus the next round's number), beside a puppet at industrial tech or above, two great powers, the
  years passed, its setting on and no aftermath running. The peak rises in `WorldWarNoteEconomyQuarter` while `Economy` is Recession, and
  `WorldWarClearLedgers` zeroes it.

### Its world events, as read

- **`TryWorldEvent(ticks)`**, from quarter event kind 1, stops during a World War (`WorldWarStops`), on its 40-day cooldown, while a court
  event is pending, when the player is hegemon, or on **`Rand.Chance(WorldEventChance)`** (its setting, 25 in 100). Then
  **`PickWorldEventKind`**, weighted dice. Then, with its setting `enableWorldEventPlayer` on, after the first year, on **`Rand.Chance(0.3)`**
  and with a home map, `FirePlayerWorldEvent(kind)`; otherwise `FireWorldEvent(kind, null)`, which picks **a random faction** (visible,
  listed, not hostile, not a puppet, not orbital, no event of its own running).
- **`FireWorldEvent(int kind, Faction target)` is public and takes its faction**: the event lasts 15 days, the cooldown 40, then the power
  change, a golden age's +8 goodwill, a plague's `OnFactionPlagued`, its letters or relief letters, chronicle kind 6. **EC13 can call it with
  the faction the cause belongs to** and keep all of that as RimPacts wrote it.
- **`FirePlayerWorldEvent(int kind)` acts on `Find.AnyPlayerHomeMap`**: 0 a harvest boost, 1 an ore strike, 2 a tech boost, 3 a golden age;
  4 blight and plague, with friendly aid; 5 a drought of 7 days (Odyssey's `Drought`; without it, a faction's event instead); 6 economic
  ruin for 7 days (buying x1.5, selling x0.5), with aid; 7 a disaster (meteors), with aid.
- **The eight kinds** (`RptTuning.WorldEvents`: weight; tone; power; market): 0 good harvest (12; good; 0; food -12 in 100), 1 ore find
  (10; good; +3; raw -12), 2 specialty (8; good; +8; its specialty x0.85), 3 golden age (10; good; 0; luxury -10), 4 plague (12; bad; -8),
  5 famine (12; bad; -4; food +15), 6 price crash (10; bad; -6; all goods -15), 7 raw shortage (10; bad; -6; raw +10). The names are the 9 Dec
  list's, matched to the table by order and effect [A]; check them against its Keyed text before a letter of ours names one.

### The patch surface [A, for the build]

| Piece | Member, by name | How |
| --- | --- | --- |
| EC11, the quarter | `WorldComponent_RimPacts.EconomyQuarterTick` | **A prefix that takes its place**: the next state from our world verdict, any state to any other (Boom to Recession in one quarter where ours measures it), then the rest as RimPacts does it (the count, `WorldWarNoteEconomyQuarter`, `SendEconomyLetter`, the chronicle). Runs during a World War too. The handoff preferred a transpiler on its two `Rand` calls, but that can neither pass the war's freeze nor go from Boom to Recession; the method is 40 lines, and `upstream.py` watches it |
| EC11, in war | `WorldComponent_RimPacts.Economy` (its getter) | A postfix: during a World War, the saved state instead of Normal |
| EC13, factions' events | `TryWorldEvent` | A prefix that stands its dice down; at our quadrum's turn our causes call `FireWorldEvent(kind, faction)`. Its cooldown, World War stop, pending court event and hegemon checks are kept: they pace letters, they are not dice |
| EC13, the colony's events | `FirePlayerWorldEvent` | Called by causes measured on the colony's own ground (card 3 below) |
| Fields | `economyState`, `economyQuartersInState`, `wwActive`, `worldEventCooldownUntilTick`, `courtEventPendingKind`, `playerHegemon` | Read or written by name, listed for `check-targets.py` |

Each stands down with one log line when a member is missing, as `TelescopeMarket`'s `OptionalTie` and `VteBanks` do.

### The owner's cards (10 Dec 2026)

Asked by question cards after this read; each card as put, the chosen option first. [O]

**1. RimPacts' World War waits on recessions; once ours sets its state, ours decides when one becomes possible.**

- **Chosen: ours counts.** Our real recessions feed RimPacts' own rule; RimPacts still decides whether a war starts, by its other
  conditions. We never start one.
- Recessions stop counting: patch RimPacts so its World War no longer waits on recessions.
- Ours counts, behind a setting that starts off until seen in play.

**2. During a World War its `Economy` reads Normal; "war included" means patching it too.**

- **Chosen: effects apply in war.** Our verdict sets the state and its effects work during the war (a recession: traders' silver x0.6,
  visits x0.65, prices -8 in 100), the war's own price stages on top. The owner's world is in a World War now, so it applies at once.
- State set, effects wait: written during the war, felt only once it ends; RimPacts' window shows Normal until then.

**3. About 30 in 100 of its world events (after year one) hit the colony itself.**

- **Chosen: from real causes too**: fired only from causes measured on the colony's own ground. **The owner's word overrides the
  storyteller rule for these** ([the storyteller](#the-storyteller)).
- Leave them to RimPacts (the agent's lean): only factions' events become honest; the colony's stay its dice, with the storyteller rule as
  the strong reason, its own setting able to switch them off.
- Never fire them while ours drives: that cancels a source of threats, which the storyteller rule also forbids.

**4. Three kinds have no measured cause yet: an ore find, a specialty, a plague.**

- **Chosen: add the measures in slice 2**: designed now (sickness, mining, specialties) and built with it. A bigger slice.
- Not fired yet (the agent's lean): no cause, no event, until something measured can cause them.
- Keep RimPacts' dice for those three, with the reason written here.

### What slice 2 still needs designed, by cards, before it is built [A]

- **The three new measures** (card 4), for towns and for the colony: what a town's sickness, mining and specialty are made of, from what the
  game holds about a town that has no map.
- **The colony's causes for each of the eight kinds** (card 3): its own harvest (its fields, and its tile's growth as a town's), its
  trade, its sickness, and what counts as a disaster's cause; and how often at most, since RimPacts' 40-day cooldown stays.
- **The colony events' setting and risk grade** (`mods/AGENTS.md`): what it is called, its default, and the grade, on the owner's word.
- **When a faction's event fires**: the thresholds for each cause (a famine: how far below trend, for how many quadrums), tuned with the
  replay tool.

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): the measure of sickness in towns that withholding a cure waits on. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV55 and SV75: sleeve insurance, and an organ price that falls as it is flooded.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): EC16 (what towns pay follows their means) is the rule payback from a town's real state rests on (RW37); research that reaches a town's harvest or its sickness goes through this economy (RW17).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (10 Dec 2026):** slice 1 is built (EC1 to EC7, EC20 in full; Radio 0.367.0, Framework 0.566.0): every town measured, verdicts,
hardship to loans, spill, besieged, the Ledger's Economy page and the radio's reports, [as built](#as-built-slice-1-10-dec-2026). **The tuning replay
tool is built** (10 Dec 2026, [below](#the-tuning-replay-tool-built-10-dec-2026)); its first run's findings have the owner's
answers, **built the same day** (Framework 0.577.0, Radio 0.377.0: [what they changed](#the-four-answers-built-10-dec-2026)), and the world
also turns by breadth (Framework 0.578.0, Radio 0.378.0: [the world by breadth](#the-world-by-breadth-built-10-dec-2026)). Not built yet: slices 2 to 6. **The owner's go for all six slices, in order** (9 Dec 2026, the build handoff: "Can I get a
handoff for another session to get started on implementing all this, please?"), replacing card 4's first answer. **Slice 2's RimPacts
check is done** (10 Dec 2026, its 10 Dec build) with four more cards answered: [read and decided](#slice-2-rimpacts-read-again-10-dec-2026).

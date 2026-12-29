# Trade prices, trader stock and trade windows (8 Dec 2026, read again 17 Dec 2026)

**Status (17 Dec 2026):** research only. The 17 Dec reading is for [world industry](../world/world-industry.md) slice 2 (IN23, which needs
[EC8 and EC9](../world/living-economy.md)); the 8 Dec reading below it was for trader call 1b. **EC8 and EC9 are not built**, and nothing is
built until the owner gives slice 2 its go. Trader call 1b's wanted-goods price is built (D'thorga Signals and Society,
`TraderCalls.PriceFor`). The owner answered both cards the same day: carrying goods between towns may pay, and EC8 and EC9 move
towns and the caravans they send ([the owner's answers](#the-owners-answers-17-dec-2026)).

**How to read the marks:** **[measured]** from a tool run on 17 Dec 2026 over the owner's mod list, the game's `ModsConfig.xml`, the
owner's saves or the mods' assemblies (read as files, never run), with nothing attached to the game; **[C]** read in the game's
code, our code or another mod's code on 17 Dec 2026; **[sum]** worked out by hand from that code; **[O]** the owner's words or
choice; **[A]** the agent's proposal, for the owner to revise.

## Read this first (17 Dec 2026)

- **RimPacts is off in the owner's game** [measured]. `ModsConfig.xml` (written 17 Dec, 07:17) has no `wowgag.rimpacts`, and the
  refreshed mod list puts it under "subscribed but switched off". Every save from PG22 (14 Dec, 17:00) on lists it nowhere; PG21
  (13 Dec, 17:08) and every save before it did. The [client states record](../world/client-states-wars-diplomacy.md) already noted the move
  (from PG1 of 15 Dec). **So in the owner's game, EC8 and EC9 would be the only regional price and stock layer**, as EC18 meant
  [O, 9 Dec 2026: the owner means to retire RimPacts].
- **Six other mods change a trade price today** [measured]: RimMarket, Vanilla Gravship Expanded — Chapter 1, Vanilla Factions
  Expanded — Empire, Ascension Megacorp, Combat Extended, and **The Dead Man's Switch — Lord of Automatroid (new since 8 Dec)**. Each
  is narrow: one place, one kind of goods, or one trader. None moves prices by region or by goods kind. Our own Signals and Society
  already has three price factors of its own on the same path.
- **Where our one late factor goes** [A]: **inside the price step we already run last of all**, `TraderCalls.PriceFor` in Signals
  and Society (Harmony priority Last, so it runs after every other mod's factor). Not a new patch. It already caps every sale at
  the same row's final buying price, so nothing can be bought and sold back to one trader at a profit [C, sum].
- **Carrying goods from a cheap town to a dear one can pay**, which one trader alone never allows [sum]. With the default span
  (0.8 to 1.2), a colonist with Social 15 (a 22.5% trade price improvement) breaks even, and the best negotiator makes about 48%
  a round trip before travel, risk and the town's silver. **The owner allows it** [O, card `ec-carry-profit`, 17 Dec 2026].
- **Nobody else touches how traders' stock or silver is renewed** [measured]: no Harmony patch on `RegenerateStock`, on any trader's
  tick or on silver. Many mods add stock lines in XML, and every silver line is still vanilla's. So EC9 has its seam to itself.
- **EC8 and EC9 move towns and the caravans they send; trade ships in orbit keep the game's prices** [O, card `ec-which-traders`,
  17 Dec 2026].

## The owner's answers (17 Dec 2026)

**1. `ec-carry-profit`: without RimPacts, may a colony profit by carrying goods from a town where they are cheap to one where they
are dear?**

- **Chosen: "Allow it: that is what merchants do"** [O]. No cap between towns: what still limits a trip is travel, caravan risk, how
  much the cheap town stocks, the dear town's silver (EC9) and the lean fading after its cause. At one trader the sale cap stays.
- Cap a sale at the cheapest buying price nearby, as RimPacts did.
- Keep it, but only for a skilled negotiator (the sale side's factor held so that only Social 15 and above can profit).

**2. `ec-which-traders`: which traders do prices and stock by goods kind (EC8, EC9) move?**

- **Chosen: "Towns and the caravans they send"** [O]. A caravan visiting the colony carries its home town's prices and stock; trade
  ships in orbit keep the game's.
- Every trader, ships too, by the region round the colony.
- Only trading at a town.

## Which mods change prices or stock today [measured]

From `query-patches.py who` over `Tradeable.*`, `Tradeable_Pawn.*`, `TradeUtility.*`, `TradeDeal.*`, `Dialog_Trade.*`,
`Pawn_TraderTracker.*`, `Settlement_TraderTracker.*`, `Settlement.*Trade*`, `TradeShip.*`, `StockGenerator*.*`, `ThingSetMaker*.*`,
`*MarketValue*`, `*.RegenerateStock`, `*.TraderTick` and `*Silver*.*`, on the 409 mods switched on today. Comments and author activity
from `workshop-research.py report`, 17 Dec 2026.

| Mod and authors | What it changes | Since 8 Dec | Author activity |
| --- | --- | --- | --- |
| [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660), BenFD and Tomson Johnson | `Tradeable.GetPriceFor` postfix: at a pawn's market visit, haggle and reputation factors, then a limit so a sale never crosses the buying price (it asks the other direction's price inside its own step). Also `TradeDeal.TryExecute` totals, and its stalls' own prices | Updated to 1.0.22 (13 Dec; the Workshop's 16 Dec date brought no new assembly). **Its price patch is unchanged since 1.0.21 (4 Dec)**: `assembly-archive.py compare` lists no change in it [measured] | Active: the uploader replied 16 Dec. 2 of the last 50 comments mention problems, neither about prices |
| [Vanilla Gravship Expanded — Chapter 1](https://steamcommunity.com/sharedfiles/filedetails/?id=3609835606), Oskar Potocki, Sarg Bjornson, Sokyran, Taranchuk and Erdelf | `GetPriceFor` and `GetPriceTooltip` postfixes: gravcores dearer with each one bought (1.5 up to 8) | No new build since 4 Dec | Active: replied 17 Dec; asks for bug reports by its form, not comments |
| [Vanilla Factions Expanded — Empire](https://steamcommunity.com/sharedfiles/filedetails/?id=2938820380), Oskar Potocki, xrushha, legodude17 and Allie | `InitPriceDataIfNeeded` prefix and postfix: with a negotiator's Destroyer honour, buying 10% cheaper and selling 10% dearer, written into the row's cached prices | Updated 10 Dec (noble generation and a RimWar crash, by its comments); the price hooks are the same three | Active: replied 11 Dec |
| [Ascension Megacorp](https://steamcommunity.com/sharedfiles/filedetails/?id=3678583415), AOBA, Prototype-alpha, Liquid^2, 小面包breadmo, 抑郁大尾巴, PolandBall, Cephalopod and kokodayo0815 | `GetPriceFor` prefix that may skip the game's own: its corpse storage trades at its contents' market value. Its own currency and orders on `ResolveTrade` and `CurrencyTradeable` | No update since 13 Oct | Quiet: last reply 12 Oct |
| [Combat Extended](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044), CE Team | `TradeUtility.GetPricePlayerBuy` transpiler: the floor of a buying price falls from 0.5 to 0.01 silver | Same build (18 Nov) | Not read this time; public source |
| [The Dead Man's Switch — Lord of Automatroid](https://steamcommunity.com/sharedfiles/filedetails/?id=3852703322), SHSH554 | **New.** `GetPriceFor` postfix: at its own black-market trader (`SH_AT_BlackMarketTrader`), a sale of any `SH_DMS*` good pays 1.2 times, **with no check against the buying price** [C, decompiled into the kit's cache]. Also counts automatroids sold, keeps its fleet's buyer from taking them, and stops the colony selling them to the fleet | New mod, switched on since 8 Dec; updated 17 Dec | Very active: replied 16 Dec; no problem mentions in 37 comments |

**Our own, on the same path** [C]: Signals and Society's `Treaties.PriceFor` (priority Low: a treaty's share off buying and onto
selling, the sale capped at the row's buying price), `TraderCalls.PriceFor` (priority Last: below), and a postfix on
`Settlement.TradePriceImprovementOffsetForPlayer` (a town's favour after its post office, and after "Hold this for us"), which the
game folds into the row's cached prices for both directions.

**Stock, not price** [measured]: [Enhanced Ideology](https://steamcommunity.com/sharedfiles/filedetails/?id=3793123680) (dsweber2,
ilyvion and one more) keeps ideology books out of trader stock in its classic mode (a prefix that may skip
`StockGeneratorUtility.TryMakeForStock`); [Medical System Expansion 2](https://steamcommunity.com/sharedfiles/filedetails/?id=2056706586)
(JonM0) sets up prosthetics made for stock; Lord of Automatroid's fleet buyer refuses automatroids; [VehicleRaid
Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3667863988) (gabrieel1482) adds a vehicle's hold to a trader's
goods; Ascension Megacorp and our own `TownGoods` add rows to a deal; D'thorga Framework's town shops change a settlement's trader
kind. [World Map in Motion](https://steamcommunity.com/sharedfiles/filedetails/?id=3852466589) (choco), new since 8 Dec, follows a
trade ship's sale (`GiveSoldThingToPlayer`) for its map; it changes no price. In XML, Vanilla Expanded mods, Combat Extended, Vehicle
Framework, Vanilla Vehicles Expanded, RimThunder, Alpha Genes Integrated and our own Framework and Farming add stock lines to the
trader kinds; **the silver lines are vanilla's** in the patched Defs (an outlander town 800 to 3,000, a bulk caravan 750 to 1,200, a
bulk trade ship 2,000 to 4,000) [measured, patched-Defs file of 14 Dec 2026].

## In which order the factors apply [C]

The trade window asks `Tradeable.GetPriceFor` for every row, many times a frame. Harmony runs prefixes, then the game's method,
then postfixes from the highest priority to the lowest; at one priority, in the order the mods registered their patches. Only our
two carry a priority of their own [measured: no other patch on the method shows one].

```mermaid
flowchart TD
  A["Row's cached prices, made once<br/>(InitPriceDataIfNeeded)"] --> B["Ascension's prefix<br/>(corpse storage only; may skip the game's step)"]
  B --> C["Game: the cached price"]
  C --> D["Normal priority, in patch order:<br/>Gravship's gravcores, RimMarket at a market visit,<br/>Lord of Automatroid's black market<br/>(and RimPacts, when it is on)"]
  D --> E["Low: our treaty share,<br/>sale capped at the row's buying price"]
  E --> F["Last: our TraderCalls.PriceFor<br/>orders, market memory, gazette, wanted goods;<br/>sale capped at the row's buying price"]
```

1. **The row's cached prices** (once per row and negotiator): the game's buying price is 1.4 × market value and selling 0.6 ×
   market value × the good's sell factor, each moved by the negotiator's trade price improvement and the town's offset (ours adds
   to that offset), with the difficulty's loss; Combat Extended's lower floor applies to buying; Empire's honour then moves both.
   **The game then caps the sale at the buying price** [C: `Tradeable.InitPriceDataIfNeeded`].
2. **Ascension's prefix** may hand back its own figure for one item.
3. **Postfixes at normal priority**: Gravship (gravcores), RimMarket (pawn market visits, with its own limit), Lord of Automatroid
   (its goods at its black market), and RimPacts' two when it is on.
4. **Our treaty step** (Low).
5. **Our last step** (Last): agreed order prices and market memory on buying; an old gazette copy, a town's plenty and a trader's
   wanted goods on selling, never above the row's final buying price.

## Where one late factor of ours goes [A]

**Inside step 5, `TraderCalls.PriceFor`, as one more factor, not as a new patch.**

- **Both directions, the same factor.** A good dear in a town is dearer to buy and pays more to sell there; cheap, the other way.
  The same factor on both sides keeps the row's sale at or below its buying price wherever it already was [sum].
- **The sale's cap stays the last thing done**, after EC8, wanted goods and plenty together: the sale never above that row's final
  buying price. When our step reads that buying price it asks the whole chain again, so the cap already holds EC8, the treaty and
  every other mod's factor [C: `TraderCalls.PriceFor` guards the nested call with its `pricing` flag].
- **What EC8 leaves alone** [A]: rows of an agreed order (the order's price stands, as market memory already does); currency rows;
  trades for royal favour; Ascension's corpse storage; and trade ships in orbit [O, `ec-which-traders`].
- **One look-up a row**, from a table worked out once a quadrum (family × town), as EC8's cost line says. The trade window asks many
  times a frame, so nothing is computed there.
- **The span holds EC8's own factor** (0.8 to 1.2 by default [O, card 10 of 10 Dec 2026]). Market memory, treaties and wanted
  goods keep their own limits; only the sale cap bounds them together [A].
- **Another mod's sale above its buying price is that mod's** [C]: Lord of Automatroid's 1.2 has no cap, so at its black market a
  sale can already exceed buying. EC8 must not add to that: where EC8 raises a sale, the cap applies, as our wanted-goods factor does.

## Can a good be bought and sold back at a profit? [sum]

At **one trader, no**: the game's own cap, then ours after every factor. Between **two towns, it can**, and RimPacts had a rule for
exactly this: its sale cap reckons the cheapest buying price the colony could get anywhere (its best negotiator, its best town
offset) [C: RimPacts' 13 Dec build, `Patch_Tradeable_GetPriceFor.ApplySellCap`].

Bought at a town where EC8's factor is *a*, sold where it is *b*, with negotiator improvement *g* (town offsets aside; the stat
stops at 39.5%, Social 20 gives 30% and the leader 2% more [measured, patched `TradePriceImprovement`]), the trip breaks even at
*g* = (1.4*a* − 0.6*b*) / (1.4*a* + 0.6*b*):

| Prices | Breaks even at | With the best negotiator (39.5%) |
| --- | --- | --- |
| The game alone (*a* = *b* = 1) | 40%: never, as the stat stops at 39.5% | −1% a trip |
| EC8's default ends (0.8 and 1.2) | 21.7%: Social 15 is enough | about +48% a trip |
| The wide end the record suggests (0.6 and 1.6) | Below zero: anyone profits | +14% a trip with no skill at all |

The town's own offset (our post office's favour among them) widens this further; a good's sell factor below 1 narrows it. **What
still limits it**: travel, caravan risk, the town's silver (EC9: a short town has little to buy with), how much of the good the cheap
town stocks, and the lean fading over two or three quadrums after its cause. **The owner allows it** [O, `ec-carry-profit`: "Allow it:
that is what merchants do"]: those limits are the only ones.

## Stock and silver (EC9) [measured, C]

- **No other mod patches how stock is renewed**: `Settlement_TraderTracker.RegenerateStock` (every 30 days for a town, by the game
  [C]) has no patch; no trader's tick; no silver method. EC9 can set a town's silver and its stock by goods family at renewal, alone.
- **Stock lines added in XML still apply** before ours: EC9 scales what the trader kind would make, never replaces the list, so every
  mod's added goods stay [A].
- **Caravans** make their stock from their trader kind when they come, and EC9 moves them with their home town's output [O,
  `ec-which-traders`]; trade ships in orbit are left alone. The seam for a caravan's stock is still to be read before slice 2.
- **Our own stock code is already in this path**: town shops change a settlement's trader kind (Framework), `TownGoods` adds
  ordered goods to a deal (Signals and Society). EC9 must leave an order's goods out of its scaling [A].

## With RimPacts and without

| | **Without RimPacts** (the owner's game since 14 Dec [measured]) | **With RimPacts** (other players) |
| --- | --- | --- |
| Prices by goods kind | EC8, the only regional layer | RimPacts' own, by faction and six goods kinds, held to 0.8 to 1.2 (its boom and recession, its World War's stage, its world events) [C, the living economy's reading of 9 Dec]. **EC8 stands down**, as its row says ("where RimPacts is not the price layer"): two such layers would count one famine twice, and our last step would undo RimPacts' between-town sale cap |
| Traders' silver | EC9 | RimPacts' boom ×1.25 and recession ×0.6 [C, same reading]. **EC9's silver stands down**; its stock by family could still apply, as RimPacts moves no stock by goods [A] |
| The between-town profit | Allowed [O, `ec-carry-profit`] | RimPacts' cap closes most of it |
| How our mod tells | `ModsConfig.IsActive("wowgag.rimpacts")`, once at start-up [A] | The same |

The order of the other mods' factors is the same either way; RimPacts joins step 3.

## What this reading did not settle

- **Nothing here is a test**: it says what the code and the tools show. The cards and the checks below come first, and the owner's
  play after.
- **The patched-Defs file is from 14 Dec**, written with 402 mods; 409 are on now, and the game has updated since. The silver lines are
  unlikely to have moved, but a fresh file (dev mode, "write patched Defs at the next start") would confirm it.
- **A price can change without these methods**: a gene, trait, stat part or Def a mod adds. The 8 Dec reading's limits below still
  hold.
- **Checks to write before EC8 ships** [A]: nested price calls; buying and selling at one trader never paying; a currency or favour
  row unmoved; an order row unmoved; the factor after the window is closed and opened again; a change of negotiator; save and load.

## The reading of 8 Dec 2026 (for trader call 1b)

Kept as it was read. **Since then**: RimPacts is off in the owner's game, Lord of Automatroid has joined, and 1b's wanted-goods
price is built in `TraderCalls.PriceFor` as the lean below proposed. The 17 Dec reading above says what holds today.

### In short (Claude, 8 Dec 2026)

- **A "better price for goods they want" collides with five active price mods**: RimMarket and RimPacts both cap what you can sell for,
  Vanilla Gravship Expanded raises gravcore prices, VFE Empire changes cached prices, and Ascension Megacorp has special items. Combat
  Extended changes the game's own buying sum.
- **Agent's lean for 1b, for the owner to revise:** a late postfix on the trade window's price for one item (`Tradeable.GetPriceFor`),
  only for the trader that called, only for the wanted goods, only when the colony sells, and **never above what that trader would sell
  the same item for** (so nothing can be bought and sold back at a profit). The trade window then shows the true price, and every other
  mod's factor is already in the figure it raises. The checks below (nested price calls, currency, reopening the window, save and load)
  are the tests it must pass.
- **The other options lose something players see**: paying extra after the sale makes the window's figure wrong; changing an item's
  stat or the trader kind raises more than the wanted goods.

### Findings that affect 1b

- A trader's wanted-goods price overlaps active **RimMarket, RimPacts, Vanilla Gravship Expanded, VFE Empire and Ascension Megacorp** price paths. Combat Extended also changes the underlying buying-price method.
- **RimMarket asks for the opposite direction's price from inside its price postfix**, then prevents selling above buying. Multiplying only our outer result is not equivalent to applying our factor before that limit. Arithmetic and Harmony ordering need deliberate treatment.
- **The freshly read RimPacts build also caps selling prices.** Its older indexed body did not show that rule. Its cap estimates favourable buying terms across colonists, settlements and buildings, so it is not simply the visible current trader's buying quote.
- **A low-level `TradeUtility` calculation is not the full modded trade-window quote.** Our existing bulk-order calculation uses that lower layer. Several active mods change the later `Tradeable` layer or its cached fields.
- **VTE is installed but off.** Its global MarketValue replacement belongs in the future-provider discussion, not the active conflict count.

### Snapshot, method and limits

Read on 8 Dec 2026 against repository `de9e9f1cb`, after fetching remote `main`; the checkout matched it. Current versions were Framework 0.549.0, Radio 0.338.1 and Vehicles 0.147.0. The owner's queue is [trader call 1a–1c](../signals-and-defence/npc-radios.md#slice-1-the-trader-call-designed-8-dec-2026), then [MD3 and MD17](../mail-and-data/mail-and-data-connections.md#one-request-two-carriers). MD18 is an idea, not part of that implementation queue. No other RimWorld holder was on the claims board at the refresh; the older aircraft and VehicleRaid handoffs describe adjacent work, not live ownership.

`query-patches.py who` read the active list and assembly metadata for `Trade*.*`, `*Trade*.*`, `StatPart*.*` and `*Price*.*`. The broad trade query returned 97 patch rows from 25 mods, including irrelevant power-trader classes and incident-generation patches. The first query returned 59 rows from 21 mods. These counts are not counts of price-changing mods. Assemblies were read, never executed. `query-code.py` searched the indexed source/decompiled trees and read the relevant declarations. A wrapper or runtime-selected target can escape the patch index; an item, gene or trait can affect price through data without patching these methods.

Fresh decompiles checked the installed RimMarket, RimPacts, Ascension Megacorp, VFE Empire and Gravship Blueprints paths; those supplement the dated corpora below. Public source was used for Combat Extended and available framework/guest code. Authors come from installed About files or the linked Workshop credits. **This identifies every mod returned on the requested price/window methods, with related trade hooks below; it does not certify every indirect price effect across 400 active entries.**

The source finder found no public source for RimMarket or RimPacts. Its Empire and Ascension candidates pointed to Harmony rather than those mods. Its Gravship Blueprints candidate, `beeteedubs-gaming/Blueprints_Gravships`, contains blueprint data and no C# at `d52c7193d8897c1850b8c5ba334aaadcc971c159`, so it does not supply the installed broker patch's source. Those findings explain the decompiled body readings; they do not establish that source cannot exist elsewhere.

`query-defs.py show TradePriceImprovement` and `show SellPriceFactor` found the game's stat definitions. Targeted XML-patch queries on `*TradePrice*` and `*SellPrice*` returned none. `StatPart*.*` returned general profiling and unrelated age/glow/terrain patches, **no named trade-price StatPart patch**. This does not exclude broader XPath patches, custom stat workers or data on negotiators/items. The Def index reported 64 problems; it is an as-written index, not proof of a fully resolved live database.

### Direct price paths

Kinds below are Harmony prefix/postfix/transpiler. A prefix marked “may skip” can suppress the original; a postfix may still run. The described clashes are code-derived possibilities, not observed faults.

| Mod and authors | Targets and reviewed behaviour | Possible clash with one trader's wanted-goods bonus |
| --- | --- | --- |
| [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660), BenFD and Tomson Johnson | `Tradeable.GetPriceFor` postfix: for a pawn with a market visit, applies haggle buy/sell factors and reputation, queries the opposite quote under a recursion guard and limits a crossed spread. Skips gifts, favour, currency and no-action. Fresh installed code: `Patch_Tradeable_GetPriceFor`, cache key `80cc71aebff59f54` | A factor before its limit may be reduced; one after it may cross the spread. Re-entering `GetPriceFor` from another postfix needs a guard and a defined order. A settlement-only identity check misses pawn visits |
| [[WG] RimPacts — Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122), wowgag | Two `Tradeable.GetPriceFor` postfixes. `Patch_Tradeable_GetPriceFor` applies market, treaty, summit/expo, diplomacy, policy, specialty, order and building multipliers. Its cache is per tick/deal/tradeable/direction. Fresh installed body, cache key `3bb94c9aa1b93306`, additionally applies `ApplySellCap` using a low-level buying quote and favourable terms across colonists, faction settlements and buildings. `Patch_RaceScenCuratorPrice` separately changes favour sales | Replacing the result loses factors; applying them twice compounds them. A new factor before the selling cap can be limited; one after can defeat it. Its cached cap multiplier can depend on the input selling quote. A silver bonus should not silently alter tribute/favour |
| [Vanilla Gravship Expanded — Chapter 1](https://steamcommunity.com/sharedfiles/filedetails/?id=3609835606), Oskar Potocki, Sarg Bjornson, Sokyran, Taranchuk and Erdelf | `Tradeable.GetPriceFor` and `GetPriceTooltip` postfixes; `ResolveTrade` prefix. `Tradeable_GetPriceFor_Patch` in `VGE1` multiplies gravcore price according to prior purchases, from 1.5 up to 8 | A replacement quote or standalone base-price calculation misses gravcore escalation. A second tooltip can disagree with the charged quote. Metadata confirms the current hook; values are from the named indexed corpus |
| [Vanilla Factions Expanded — Empire](https://steamcommunity.com/sharedfiles/filedetails/?id=2938820380), Oskar Potocki, xrushha, legodude17 and Allie | `Tradeable.InitPriceDataIfNeeded` prefix/postfix plus `GetPriceTooltip` postfix. Fresh `DestroyerPatches` applies −10% buying and +10% selling to newly initialised price fields for a negotiator's applicable Destroyer honour | Reinitialising or overwriting cached prices can remove/repeat the honour effect. A tooltip or quote outside `Tradeable` can omit it |
| [Ascension Megacorp](https://steamcommunity.com/sharedfiles/filedetails/?id=3678583415), Workshop creators AOBA, Prototype-alpha, Liquid^2, 小面包breadmo, 抑郁大尾巴, PolandBall, Cephalopod and kokodayo0815 | `Tradeable.GetPriceFor` prefix, may skip: fresh `Patch_USAC_CorpseStorageTradePrice` returns the actual item's MarketValue for `USAC_CorpseStorage`. Also `ResolveTrade` prefix replaces special mech-order purchases; currency/add-tradeables and orbital delivery hooks | A generic postfix also sees this special-price result unless excluded. Turning order tokens into ordinary goods can bypass custom fulfilment. Its currencies are not automatically silver |
| [Combat Extended](https://steamcommunity.com/sharedfiles/filedetails/?id=2890901044), CE Team | `TradeUtility.GetPricePlayerBuy` and `TradeDeal.UpdateCurrencyCount` transpilers. Public `Harmony_TradeUtility` changes the buying method's `0.5` constant to `0.01`; failure to find it logs an error | Hand-copying vanilla buying arithmetic loses CE's changed floor. A selling bonus must consider the resulting buying price, not assume vanilla's spread. The currency transpiler's presence is indexed; this study does not claim its body changes item prices |

For **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)**, `TradeDeal.TryExecute` prefix totals the tradeable prices; its postfix records successful commerce in market reputation/history. A bonus paid later outside the deal is absent from those captured totals unless explicitly accounted for. Its colony stalls also have their own asking-price/sales path: a pawn-trader call bonus does not automatically apply to every stall sale. This is a scope distinction, not a request to change stalls.

For **wowgag's [RimPacts](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122)**, metadata also lists `Tradeable.TraderWillTrade`, `TradeUI.DrawTradeableRow`, `Dialog_Trade.PostOpen/PostClose` and many `TradeDeal.TryExecute` prefixes/postfixes. These govern availability, presentation and trade effects beyond the numeric price. Avoid treating a quote as proof the item can actually be transferred.

### Windows, currencies and execution

| Mod and authors | Current indexed targets | Relevance and evidence depth |
| --- | --- | --- |
| [[BTD] Gravship Blueprints](https://steamcommunity.com/sharedfiles/filedetails/?id=3575162262), beeteedubs | `Dialog_Trade.CacheTradeables` postfix; `DoWindowContents` prefix/postfix/transpiler; currency count, sufficient-silver, direction and currency interactivity hooks; `TryExecute` prefix may skip | Fresh code has a special broker session, voucher row, altered header, manual payment and underpayment refusal. A blanket new header can overlap it; bypassing execution loses the refusal. No general item-price change was found in the read hooks |
| [Vanilla Factions Expanded — Medieval 2](https://steamcommunity.com/sharedfiles/filedetails/?id=3444347874), Oskar Potocki, xrushha, Taranchuk, Sarg Bjornson and Oracle of Thessia | `TradeDeal.CurrencyTradeable` and `Tradeable.IsCurrency` getter postfixes | Metadata establishes changed currency classification; body not read here. Never infer “not Silver Def” means a wanted good is ordinary merchandise |
| [VehicleRaid Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3667863988), gabrieel1482 | `Dialog_Trade.DoWindowContents` postfix, `TradeDeal.TryExecute` prefix may skip; `Pawn_TraderTracker.Goods` getter postfix | Weight display and a weight-limit guard are named by the patches. `VehicleRaidFramework-1.7-2026-11-28` is the available body corpus. A bonus must not let a UI-only or direct transfer bypass capacity/vehicle inventory |
| [TD Enhancement Pack — Continued](https://steamcommunity.com/sharedfiles/filedetails/?id=3525414162), Uuugggg credited in About; continued item published separately | `Dialog_Trade.Close` postfix, `PauseAfterTrader` | Window-close behaviour; metadata only. No item-price hook on the queried surface |
| [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660), BenFD and Tomson Johnson | `Dialog_Trade.DoWindowContents`, `Window_DynamicTrade.DoWindowContents` postfixes, trade float menu, Lord graph and item delivery prefix | Haggle controls and the market visit context. The Dynamic Trade target in metadata does **not** prove that optional interface mod is active |
| D'thorga Framework, phobosgekko ([repository](https://github.com/phobos-dthorga/phobos-rimworld)) | `TradeDeal.InSellablePosition` postfix; `Dialog_Trade.SetupPlayerCaravanVariables` prefix may skip | Existing remote-trade context. Do not assume a physical colony map or ordinary caravan variables for every trade window |
| D'thorga Radio Framework, phobosgekko ([repository](https://github.com/phobos-dthorga/phobos-rimworld)) | `TradeDeal.TryExecute` prefix/postfix (`TownTradePatch`, `TownSavings.cs`) | The prefix snapshots counts and **base market value**, and the postfix updates the town's trade/gift accounting on success. A trader bonus must not be counted as new stock or duplicated turnover |

These window rows distinguish metadata findings from bodies actually read. They identify interaction points; they are not claims that any mod conflicts today.

### Other trade hooks returned by the scan

These affect available goods, actors or completed-trade consequences rather than supplying another ordinary price factor. They matter if an option replaces execution, yet do not by themselves establish a clash with a numeric multiplier.

| Mod and credited authors | Hooks returned |
| --- | --- |
| [Vanilla Expanded Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=2023507013), Oskar Potocki, XeoNovaDan, Orion, Kikohi, Taranchuk, Sarg Bjornson and Erdelf | `TradeDeal.TryExecute` prefix/postfix; gene-related `TradeUtility.AllLaunchableThingsForTrade` and `Pawn_TraderTracker.ColonyThingsWillingToBuy` postfixes; trader-arrival contraband handling |
| [Vanilla Psycasts Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2842502659), erdelf, Oskar Potocki, legodude17, Taranchuk, xrushha, Sarg Bjornson, Sir Van and Reann Shepard | `TradeDeal.TryExecute` prefix/postfix; metadata only in this survey |
| [Vanilla Ideology Expanded — Memes and Structures](https://steamcommunity.com/sharedfiles/filedetails/?id=2636329500), Oskar Potocki, Sarg Bjornson and Chowder | Successful `TradeDeal.TryExecute` postfix and slave-purchase `Tradeable_Pawn.ResolveTrade` postfix |
| [Hospitality (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=3509486825), Zaljerem continuing Orion's work | `TradeUtility.PlayerSellableNow` postfix and `Pawn_TraderTracker.CanTradeNow` prefix may skip. Guest trade availability; public source indexed as `HospitalityContinued-src` |
| [Altered Carbon 2: ReSleeved](https://steamcommunity.com/sharedfiles/filedetails/?id=2196278117), Helixien | `TradeUtility.PlayerSellableNow` postfix |
| [Simple sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256), PeteTimesSix | Caravan and settlement `ColonyThingsWillingToBuy` postfixes |
| [[sbz] Fridge](https://steamcommunity.com/sharedfiles/filedetails/?id=3486264784), seobongzu | `TradeUtility.AllLaunchableThingsForTrade` postfix |
| [[kyzy] Ship Wall Enhanced](https://steamcommunity.com/sharedfiles/filedetails/?id=3537799933), Kyzy_4399 | `TradeUtility.AllLaunchableThingsForTrade` postfix |
| [[kyzy] Bio Ranch](https://steamcommunity.com/sharedfiles/filedetails/?id=3771252359), kyzy_4399 | `TradeUtility.AllSellableColonyPawns` postfix; its power-trader patch is unrelated |
| [The Dead Man's Switch — Synthriada](https://steamcommunity.com/sharedfiles/filedetails/?id=3835512735), Cephalopod | `TradeUtility.AllLaunchableThingsForTrade` postfix |
| [VTOL Vehicle](https://steamcommunity.com/sharedfiles/filedetails/?id=3730919989), rabiosus | `Tradeable_Pawn.ResolveTrade` prefix to release cargo before trading |
| [Dubs Performance Analyzer](https://steamcommunity.com/sharedfiles/filedetails/?id=2038874626), Dubwise | General `StatPart.TransformValue` profiling prefix/postfix. Instrumentation, not an identified trade-price rule |

Custom Base Framework and The Dead Man's Switch — Legion also appeared in the broad wildcard query through `CompPowerTrader` or trader-generation hooks, not price/window changes. They are not counted as extra price modifiers on that evidence.

### VTE if enabled later

**Oskar Potocki and Taranchuk's [Vanilla Trading Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** is off in this inventory. Its `StatWorker.GetBaseValueFor` prefix changes MarketValue globally, and its prefixes on concrete trader item transfers record sales/purchases for later market movements. The [banking and contracts study](vte-banking-study.md#vte-patch-surface) records the whole observed patch surface. A global MarketValue change can already flow into a normal quote; applying the same change again is a double modifier. A direct delivery that bypasses trader transfers can omit its market records. This is an adapter risk to investigate if enabled, not confirmed compatibility or a reason to enable it.

### Options and their clashes — no selection made

| Option for one trader's wanted goods | What it can preserve | What can clash or be missed |
| --- | --- | --- |
| Multiply `Tradeable.GetPriceFor`'s result for the matching trader, wanted item and player-sale direction | Existing cached prices and upstream modifiers can feed it | RimMarket's nested opposite-price lookup and spread limit; RimPacts' selling cap and cached multipliers; ordering with VGE; Ascension's special items; tooltip truth; repeated calls must not mutate the quote |
| Change the relevant `Tradeable` cached sale price during price initialisation | Later `GetPriceFor` modifiers still see that base | VFE Empire also changes those fields; reinitialisation/reopening can lose or duplicate the bonus; RimMarket can reduce it through the spread limit; displayed decomposition may not explain it |
| Change an item or negotiator's stat (`MarketValue`, `SellPriceFactor`, `TradePriceImprovement`) | Lower-level price consumers can read it | Usually applies beyond one trader or one wanted item; negotiator improvement can affect buying too; VTE global wealth/value effects; stat caching and contextual reuse. No trader-local scope follows merely from adding a stat part |
| Pay extra after successful sale | Leaves the quoted base deal available to other patches | UI price differs from actual proceeds; RimMarket's captured turnover excludes the extra; free-form transfers can miss VTE records, town accounting, weight/stock checks or currencies; partial/failing sales and repeated callbacks need exact counts |
| Use a separate promised purchase/order price shared with MD3 | Explicit terms can outlive the trade window | It is a second settlement path unless routed through existing promises/results; window-only Empire/RimPacts/RimMarket effects do not automatically follow; MD17's current bulk-price pattern is not evidence of identical modded quotes |
| Change the trader kind or its broad price improvement | Existing trade arithmetic reads it | Alters more goods/directions than requested and can affect other instances sharing that kind; trader-wide changes are not an item-specific wanted list |

No option is recommended for implementation by this record. The selected seam still needs fixture checks for nested price calls, direction/currency guards, no buy-resell gain, changing negotiator/trader, repeated window opening, save/load and actual partial sale counts, plus the owner's gameplay verdict. None requires a new general trade framework before the first consumer.

### Existing code and next-session refresh

Our `BulkOrders.Offers` (`src/PhobosFramework.Vehicles/Tanks/BulkOrders.cs`) calls `TradeUtility.GetPricePlayerBuy` with an item sample, trader-kind price factor, negotiator improvement and settlement offset. It does **not** pass through `Tradeable.GetPriceFor` or Empire's `InitPriceDataIfNeeded` patches. `BulkOrders.SaleOffer` and Radio's `TownPrices.Read` similarly use the lower selling method. The [MD17 design](../mail-and-data/mail-and-data-connections.md#md17-ordering-goods-from-towns-chosen-8-dec-2026) cites BulkOrders as a pattern; that does not establish parity with the modded trade window. Our `RadioTraderOrder` already owns faction, map, kind, arrival and ambush fields. There was no `GoodsWant*` class in the refreshed own-source index: a future session should check again before creating one.

Before 1b, repeat the patch queries if the mod list or Workshop files change; refresh the body of any hook used to justify a choice. Check claims and current code before editing shared records. Before MD17, read [the wanted-notice finding](vte-banking-study.md#wanted-notices) and the latest dispatch/stock design: **no second request record, dispatch list, risk model or town-stock authority** should appear merely to match another mod's feature.

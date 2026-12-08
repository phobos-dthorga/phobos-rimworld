# Trade prices and trade windows (8 Dec 2026)

**Status (8 Dec 2026):** research for trader-call 1b, MD3 and MD17; patch inventory and code readings, with no implementation choice or gameplay compatibility verdict.

## In short (Claude, 8 Dec 2026)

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

## Findings that affect 1b

- A trader's wanted-goods price overlaps active **RimMarket, RimPacts, Vanilla Gravship Expanded, VFE Empire and Ascension Megacorp** price paths. Combat Extended also changes the underlying buying-price method.
- **RimMarket asks for the opposite direction's price from inside its price postfix**, then prevents selling above buying. Multiplying only our outer result is not equivalent to applying our factor before that limit. Arithmetic and Harmony ordering need deliberate treatment.
- **The freshly read RimPacts build also caps selling prices.** Its older indexed body did not show that rule. Its cap estimates favourable buying terms across colonists, settlements and buildings, so it is not simply the visible current trader's buying quote.
- **A low-level `TradeUtility` calculation is not the full modded trade-window quote.** Our existing bulk-order calculation uses that lower layer. Several active mods change the later `Tradeable` layer or its cached fields.
- **VTE is installed but off.** Its global MarketValue replacement belongs in the future-provider discussion, not the active conflict count.

## Snapshot, method and limits

Read on 8 Dec 2026 against repository `de9e9f1cb`, after fetching remote `main`; the checkout matched it. Current versions were Framework 0.549.0, Radio 0.338.1 and Vehicles 0.147.0. The owner's queue is [trader call 1a–1c](npc-radio-uses-and-evidence.md#slice-1-the-trader-call-designed-8-dec-2026), then [MD3 and MD17](mail-and-data-connections.md#one-request-two-carriers). MD18 is an idea, not part of that implementation queue. No other RimWorld holder was on the claims board at the refresh; the older aircraft and VehicleRaid handoffs describe adjacent work, not live ownership.

`query-patches.py who` read the active list and assembly metadata for `Trade*.*`, `*Trade*.*`, `StatPart*.*` and `*Price*.*`. The broad trade query returned 97 patch rows from 25 mods, including irrelevant power-trader classes and incident-generation patches. The first query returned 59 rows from 21 mods. These counts are not counts of price-changing mods. Assemblies were read, never executed. `query-code.py` searched the indexed source/decompiled trees and read the relevant declarations. A wrapper or runtime-selected target can escape the patch index; an item, gene or trait can affect price through data without patching these methods.

Fresh decompiles checked the installed RimMarket, RimPacts, Ascension Megacorp, VFE Empire and Gravship Blueprints paths; those supplement the dated corpora below. Public source was used for Combat Extended and available framework/guest code. Authors come from installed About files or the linked Workshop credits. **This identifies every mod returned on the requested price/window methods, with related trade hooks below; it does not certify every indirect price effect across 400 active entries.**

The source finder found no public source for RimMarket or RimPacts. Its Empire and Ascension candidates pointed to Harmony rather than those mods. Its Gravship Blueprints candidate, `beeteedubs-gaming/Blueprints_Gravships`, contains blueprint data and no C# at `d52c7193d8897c1850b8c5ba334aaadcc971c159`, so it does not supply the installed broker patch's source. Those findings explain the decompiled body readings; they do not establish that source cannot exist elsewhere.

`query-defs.py show TradePriceImprovement` and `show SellPriceFactor` found the game's stat definitions. Targeted XML-patch queries on `*TradePrice*` and `*SellPrice*` returned none. `StatPart*.*` returned general profiling and unrelated age/glow/terrain patches, **no named trade-price StatPart patch**. This does not exclude broader XPath patches, custom stat workers or data on negotiators/items. The Def index reported 64 problems; it is an as-written index, not proof of a fully resolved live database.

## Direct price paths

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

## Windows, currencies and execution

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

## Other trade hooks returned by the scan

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

## VTE if enabled later

**Oskar Potocki and Taranchuk's [Vanilla Trading Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** is off in this inventory. Its `StatWorker.GetBaseValueFor` prefix changes MarketValue globally, and its prefixes on concrete trader item transfers record sales/purchases for later market movements. The [banking and contracts study](vte-banking-study.md#vte-patch-surface) records the whole observed patch surface. A global MarketValue change can already flow into a normal quote; applying the same change again is a double modifier. A direct delivery that bypasses trader transfers can omit its market records. This is an adapter risk to investigate if enabled, not confirmed compatibility or a reason to enable it.

## Options and their clashes — no selection made

| Option for one trader's wanted goods | What it can preserve | What can clash or be missed |
| --- | --- | --- |
| Multiply `Tradeable.GetPriceFor`'s result for the matching trader, wanted item and player-sale direction | Existing cached prices and upstream modifiers can feed it | RimMarket's nested opposite-price lookup and spread limit; RimPacts' selling cap and cached multipliers; ordering with VGE; Ascension's special items; tooltip truth; repeated calls must not mutate the quote |
| Change the relevant `Tradeable` cached sale price during price initialisation | Later `GetPriceFor` modifiers still see that base | VFE Empire also changes those fields; reinitialisation/reopening can lose or duplicate the bonus; RimMarket can reduce it through the spread limit; displayed decomposition may not explain it |
| Change an item or negotiator's stat (`MarketValue`, `SellPriceFactor`, `TradePriceImprovement`) | Lower-level price consumers can read it | Usually applies beyond one trader or one wanted item; negotiator improvement can affect buying too; VTE global wealth/value effects; stat caching and contextual reuse. No trader-local scope follows merely from adding a stat part |
| Pay extra after successful sale | Leaves the quoted base deal available to other patches | UI price differs from actual proceeds; RimMarket's captured turnover excludes the extra; free-form transfers can miss VTE records, town accounting, weight/stock checks or currencies; partial/failing sales and repeated callbacks need exact counts |
| Use a separate promised purchase/order price shared with MD3 | Explicit terms can outlive the trade window | It is a second settlement path unless routed through existing promises/results; window-only Empire/RimPacts/RimMarket effects do not automatically follow; MD17's current bulk-price pattern is not evidence of identical modded quotes |
| Change the trader kind or its broad price improvement | Existing trade arithmetic reads it | Alters more goods/directions than requested and can affect other instances sharing that kind; trader-wide changes are not an item-specific wanted list |

No option is recommended for implementation by this record. The selected seam still needs fixture checks for nested price calls, direction/currency guards, no buy-resell gain, changing negotiator/trader, repeated window opening, save/load and actual partial sale counts, plus the owner's gameplay verdict. None requires a new general trade framework before the first consumer.

## Existing code and next-session refresh

Our `BulkOrders.Offers` (`src/PhobosFramework.Vehicles/Tanks/BulkOrders.cs`) calls `TradeUtility.GetPricePlayerBuy` with an item sample, trader-kind price factor, negotiator improvement and settlement offset. It does **not** pass through `Tradeable.GetPriceFor` or Empire's `InitPriceDataIfNeeded` patches. `BulkOrders.SaleOffer` and Radio's `TownPrices.Read` similarly use the lower selling method. The [MD17 design](mail-and-data-connections.md#md17-ordering-goods-from-towns-chosen-8-dec-2026) cites BulkOrders as a pattern; that does not establish parity with the modded trade window. Our `RadioTraderOrder` already owns faction, map, kind, arrival and ambush fields. There was no `GoodsWant*` class in the refreshed own-source index: a future session should check again before creating one.

Before 1b, repeat the patch queries if the mod list or Workshop files change; refresh the body of any hook used to justify a choice. Check claims and current code before editing shared records. Before MD17, read [the wanted-notice finding](vte-banking-study.md#wanted-notices) and the latest dispatch/stock design: **no second request record, dispatch list, risk model or town-stock authority** should appear merely to match another mod's feature.

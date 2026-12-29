# Settlement stock and held orders (8 Dec 2026)

**Status (8 Dec 2026):** code research for MD17's first slice, used by its build the same day (Radio 0.341.0: [as built](../mail-and-data/mail-and-data-connections.md#first-slice-as-built-radio-03410-8-dec-2026)). The open points in "Implications" are settled there: goods held outside the shop, own trade-window rows, the charge shared over the goods' prices, purchases counted from the goods themselves. Read with the [MD17 design](../mail-and-data/mail-and-data-connections.md#first-slice-designed-agents-design-from-the-cards-8-dec-2026-for-the-owner-to-revise).

## What the implementing session needs first

1. **Restock replaces stock, not its missing items.** After more than 30 game days, the tracker removes its old contents and clears its stock owner. The next stock read generates a new owner and new goods. An empty stock also regenerates immediately when read.
2. **Goods properly transferred to the order's own holder are outside that cleanup.** The game does not remember them as a reservation or put them back. It can generate new goods of the same kind during a later restock; that is not the same reserved object returning.
3. **Do not keep a settlement's stock owner or list across restocks.** Return unpaid goods to the settlement's current stock, not the discarded owner captured when ordering.
4. **Separate containers do not guarantee separate trade-window rows.** Ordinary and held goods can be grouped into one tradeable, with one unit price. A Def-only price override can price ordinary goods as ordered goods, or lose the distinction between two orders.
5. **Putting held goods into ordinary stock exposes them to ordinary restock destruction.** Collection needs a deliberate presentation and transfer path that keeps reservation ownership intact until purchase or release.
6. **The delivery charge still needs a collection rule.** The game's ordinary deal sums commodity rows; it has no separate MD17 delivery-charge field. This study identifies that gap, without choosing a new payment mechanism.

These are code findings and engineering implications, not observed colony behaviour. The owner chose payment in the game's trade window, real stock, caravan/truck/collection and a holding period by trust; this note does not change those choices.

## Evidence and how to repeat the reading

The game code is by **Ludeon Studios** ([official game site](https://rimworldgame.com/)). Evidence here is the **installed RimWorld 1.7 `Assembly-CSharp.dll`**, read without execution by `rimworld-code decompile`, then queried with `query-code.py`. It was read on 8 Dec 2026 against repository `5679a44e0`, with local and remote main matching and no starting changes. The assembly SHA-256 is `2C7329071431F108378CC1D2C2B0D2A3DCEBD5D3053D7BD4F60684FD00966919`; the private decompile's cache key is `Assembly-CSharp-a735d9ee7e19dd5b`.

Every game file named below is relative to that decompile. `query-code.py --corpus Game=PATH show TYPE.MEMBER` reproduces a member reading; `outline TYPE` lists its members. Extracted files stay in the settings-resolved cache on K:, never in this public repository. The public summaries below are in our own words. The website identifies the game's authors; it is not being cited as documentation of these private implementation details.

The active-mod scan used `query-patches.py who 'Settlement_TraderTracker.*'` and `who 'ThingSetMaker*.*'`. It reads assemblies as metadata, not by running them. The first query returned four patches from two mods; the second ten patches from six mods. Runtime patch wrappers and conditional `Prepare` methods limit what that inventory proves. It is not a live Harmony report or a compatibility verdict.

## 1. Where stock lives and how it restocks

The following findings are from **Ludeon Studios' installed game code**, in `RimWorld.Planet/Settlement_TraderTracker.cs` unless another file is named.

| Question | Code evidence: member and location | Finding |
| --- | --- | --- |
| Where the things live | `Settlement_TraderTracker.stock`; `GetDirectlyHeldThings`, lines 293–296 | A private `ThingOwner<Thing>` belongs to the tracker. The getter returns that owner directly; it does not initialise stock |
| What ordinary readers get | `StockListForReading`, lines 27–37 | A live inner list of the owner, not a detached snapshot. A null owner or empty list triggers `RegenerateStock` before it is returned |
| What chooses the goods | `TraderKind`, lines 39–51; `RegenerateStock`, lines 265–291 | The settlement's base trader kind is chosen deterministically from its faction's list. Generation calls `ThingSetMakerDefOf.TraderStock.root.Generate` with that kind, settlement tile and faction, then transfers the generated things into a fresh owner |
| What 30 days means | `RegenerateStockEveryDays`, line 21; `TraderTrackerTick`, lines 210–235 | The default is 30 days. When elapsed ticks are **greater than** 30 × 60,000, the tracker calls `TryDestroyStock` and returns. It does not generate the replacement on that tick |
| Who asks for the expiry check | `Settlement.TickInterval`, `RimWorld.Planet/Settlement.cs`, lines 189–197 | The settlement's interval update calls `TraderTrackerTick`; expiry occurs when that check runs, rather than a promised exact visible arrival instant |
| What happens to the old contents | `TryDestroyStock`, lines 238–254 | Each thing is removed. Non-pawn things still alive are destroyed; pawns are removed without this method destroying them. The tracker then sets its stock field to null. It neither merges old stock into the next batch nor preserves its old silver |
| Other way old stock is cleared | `RegenerateStock`, lines 265–271; `Settlement.PostRemove`, `Settlement.cs`, lines 230–237 | Regeneration first destroys any previous stock. Removing the settlement also calls `TryDestroyStock` |
| What is saved | `ExposeData`, lines 116–145 | Stock is saved deeply; generation tick and the generated-before flag are saved as values. Pawn references have a special temporary removal/reinsertion path. MD17 should not assume a deep holder of arbitrary pawns needs no separate lifecycle handling |
| Whether stock ages normally | `ShouldTickContents`, line 25; `RegenerateStock`, lines 268–271 | The tracker says its contents should not tick, and sets the owner's `dontTickContents` flag. A separate order holder does not inherit these choices merely because its goods came from stock |

**Implementation implication:** reading stock is not necessarily read-only in its effects. Our `RadioTradeNet.CallOut` and `ShortOf` already read `StockListForReading` (`src/PhobosRadio/Services/RadioTradeNet.cs`, lines 74–101); that can make stock without a caravan visit. A holding period can cross a stock reset, particularly the 30-day trusted hold. Those are cases to account for, not reasons to shrink the design.

## 2. Moving things out, returning them and silver

In **Ludeon Studios' installed game code**, `Verse/ThingOwner.cs` provides container transfers, while `Verse/Thing.cs` supplies splitting. The settlement tracker has no separate reservation map or cached silver balance.

| Operation | Code evidence | Consequence for MD17 |
| --- | --- | --- |
| Move a whole stack | `Thing.SplitOff`, `Verse/Thing.cs`, lines 1604–1636; `ThingOwner.Remove`, `Verse/ThingOwner.cs`, lines 261–275 | A whole-stack split removes the original from its holder and returns that object. Proper removal clears its `holdingOwner`. The old tracker will no longer enumerate it during cleanup |
| Move part of a stack | `Thing.SplitOff`, same member | It creates a separate thing for the split amount and reduces the source count. The remaining source can be destroyed by restock while the transferred portion survives in its new holder. Subclasses/components may have further split behaviour; these lines alone do not certify every modded item |
| Transfer between owners | `ThingOwner.TryTransferToContainer`, `Verse/ThingOwner.cs`, lines 715–782 | Checks source membership and destination acceptance, splits/transfers, and has a recovery path on failure. Use actual transfer results when recording quantities; a requested count is not proof it moved |
| Add an item already held elsewhere | `ThingOwner.TryAdd`, same file, lines 138–197 | Refuses it and logs a warning. Changing an inner list or adding the same reference to a second owner is not a valid reservation transfer |
| Allow stack merging | `ThingOwner.TryAdd`, same member | The destination may absorb the transferred amount into existing stacks. The identity of the object supplied is then not a reliable long-term receipt. Avoid merging where the agreed price or order identity needs distinct objects, or deliberately keep an amount-based reconciliation rule |
| Return goods after a restock | `TryDestroyStock`, `RegenerateStock`, `StockListForReading` | The old owner/list can still be referenced by our code even though the tracker no longer uses it. Reacquire current stock before returning goods; initialise through the getter if required, then reacquire its current owner. Ordinary returned goods can disappear at the next ordinary restock |
| Take silver out | `Settlement_TraderTracker.stock`; `TradeDeal.AddAllTradeables`, `RimWorld/TradeDeal.cs`, lines 44–81 | Silver is itself a stock thing. A fresh deal counts the silver it is given. There is no second tracker silver field to decrement. A deal already open has its own rows, so it must not be treated as automatically refreshed after an outside move |

**There is no automatic “dangling reference cleanup” for our records.** The ownership methods keep the two containers consistent; they cannot update a custom order's saved references, a cached list, a partly fulfilled quote or an open trade row. A record must save its own held goods and expose holders deliberately. Settlement deletion, faction changes and unloading the optional mod need an explicit terminal outcome rather than returning to a missing town.

**Empty stock is a special case:** taking all contents leaves an empty live owner. Its next `StockListForReading` access generates a new batch immediately, regardless of the 30-day clock. Reserving all merchandise while silver remains does not make the owner empty. Do not use “no merchandise left” and “owner empty” interchangeably, and do not add placeholder stock to suppress the game's rule without a separately justified design.

## 3. How the settlement's trade window sees held goods

This is the current **Ludeon Studios game path**, not a proposal for a replacement window.

| Step | Method and file | What it reads or does |
| --- | --- | --- |
| Offer trade on a visiting caravan | `Settlement.GetCaravanGizmos`, `RimWorld.Planet/Settlement.cs`, lines 313–340 | Offers trade when the caravan is visiting this settlement and the settlement can trade |
| Open the deal | `CaravanVisitUtility.TradeCommand`, `RimWorld.Planet/CaravanVisitUtility.cs`, lines 31–63 | Selects a negotiator and opens `Dialog_Trade` with the **settlement**, not its tracker, as `ITrader`; respects permits/negotiator restrictions |
| Establish context | `Dialog_Trade` constructor, `RimWorld/Dialog_Trade.cs`, lines 235–252; `TradeSession.SetupWith`, `RimWorld/TradeSession.cs`, lines 19–33 | Sets the static trader, negotiator and gift mode, then constructs a deal. The dialog pauses play. Held goods need to be available when that deal builds, not only after its display cache has been made |
| Supply settlement goods | `Settlement.Goods`, `Settlement.cs`, line 98 | Delegates to `trader.StockListForReading`. Goods held elsewhere are absent unless deliberately supplied to this context |
| Build trader and colony rows | `TradeDeal.AddAllTradeables`, `RimWorld/TradeDeal.cs`, lines 44–81 | Colony saleables come from `ColonyThingsWillingToBuy`; trader rows come from `ITrader.Goods`, except in gift mode. If no currency row exists it creates a zero-count silver row; this is no grant of purchasing funds |
| Group goods | `TradeDeal.AddToTradeables`, same file, lines 121–130; `TransferableUtility.TradeableMatching`, `RimWorld/TransferableUtility.cs`, lines 287–306 | Matching things are grouped by `TransferAsOne`. A separate holder or order id outside that matching rule does not itself create a new row |
| Cache and display rows | `Dialog_Trade.CacheTradeables`, `Dialog_Trade.cs`, lines 278–291 | Reads the deal's rows, filters by willingness and search, and sorts them. Changing a source enumerable later does not rebuild this existing deal |
| Obtain a unit price | `Tradeable.GetPriceFor`, `RimWorld/Tradeable.cs`, lines 388–396; `InitPriceDataIfNeeded`, lines 250–295 | Returns cached buying/selling prices after initialisation. Other mods' later price patches are listed in the [price study](trade-price-mods.md). MD17's agreed-price override needs the correct buying direction and settlement/pawn identity |
| Work out currency | `TradeDeal.UpdateCurrencyCount`, `TradeDeal.cs`, lines 132–148; `Tradeable.CostToInt`, `Tradeable.cs`, lines 218–221 | Sums commodity costs and rounds into the currency row. No standalone delivery charge is read by this code |
| Purchase the items | `Tradeable.ResolveTrade`, `Tradeable.cs`, lines 463–480; `Settlement.GiveSoldThingToPlayer`, `Settlement.cs`, lines 136–139 | Transfers selected counts from actual trader-side things through the settlement's tracker |
| Put goods into the player's caravan | `Settlement_TraderTracker.GiveSoldThingToPlayer`, `Settlement_TraderTracker.cs`, lines 187–208 | Splits the selected thing, runs `PreTraded`, and adds it to a caravan pawn's inventory (or adds the bought pawn). Failure to find inventory space/acceptance has destruction paths, so an attempted transfer is not enough evidence to clear an order |
| Finish and rebuild | `TradeDeal.TryExecute`, `TradeDeal.cs`, lines 150–221; `Reset`, lines 37–42 | Processes rows, rebuilds the deal and notifies trade history. A successful empty deal and a successful actual purchase are different (`actuallyTraded`); row entry is also earlier than the transfer result |

### Implications for the selected MD17 design

These are **ChatGPT's engineering suggestions for the implementing session**, not a choice of new gameplay:

- Keep held goods outside ordinary stock while reserved, and expose them only for the appropriate collection/order trade context. Reuse the selected order record rather than create a second reservation authority.
- Decide how ordinary and ordered copies of the same item appear when their prices differ. A single `Tradeable` can contain both, or quantities from two orders; a single unit price cannot express different per-unit prices without an explicit grouping or pricing rule.
- Reconcile purchases against actual held objects/quantities. A tracker entry's Def, the row's selected count or a `ResolveTrade` prefix alone does not establish which reserved units were successfully delivered.
- Reopening, partial purchases, cancelled windows, stock expiry during an order, empty stock and returned goods need to retain the same agreed terms and remaining quantities. The game's paused dialog reduces ordinary tick-time races; it does not make callbacks or later sessions unable to invalidate references.
- Settle how the delivery charge appears and is collected in the same trade-window payment. The design's ordering total and the later charged amount must agree, including partial purchases and rounding. No new fee policy is selected here.
- Honour current trade refusals and currency context. Held goods should not silently bypass faction embargoes, required permits, no negotiator or a non-silver trade kind.

Our existing `TraderCalls.PriceFor` only handles `PlayerSells` and pawn visits (`src/PhobosRadio/Services/TraderCalls.cs`, lines 280–291 in the starting revision). Its recursion guard and selling cap are relevant context, but they do not already provide MD17's fixed **buying** quote for a settlement. `TownOrders` is the opposite goods direction. Both are reusable entry points, not proof collection pricing is already implemented.

## 4. Active mods on stock and generation

The following inventory is a **code reading on 8 Dec 2026**, without a compatibility verdict. Patch presence in assembly metadata does not prove a conditional patch was applied in the running game. Authors and Workshop links are beside their claims.

| Mod and authors | Indexed target and kind | Reviewed effect and evidence |
| --- | --- | --- |
| [[WG] RimPacts — Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122), wowgag | `Settlement_TraderTracker.CanTradeNow` getter, postfix | `RimPacts/Patch_SettlementTrader_CanTradeNow.cs`, `Postfix`: can refuse otherwise-valid trade for embargo, civil war or diplomacy lock |
| [[WG] RimPacts — Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122), wowgag | `Settlement_TraderTracker.RegenerateStock`, two postfixes, priority 200 | `Patch_SettlementStock_Specialty.Postfix` reads the private current stock and adds specialty goods; it leaves an empty generated stock unfilled. `Patch_Ft2TradeTopUp` has `Prepare` conditional on its FT2 bridge, and further audit/fusion conditions before topping up silver/specialty stock through that bridge |
| [[WG] RimPacts — Diplomacy Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122), wowgag | `ThingSetMaker_TraderStock.Generate`, three postfixes | `Patch_TraderStockSilver.Postfix` adds silver only when generated stock already contains silver and the extra is positive. `Patch_TradeExGrandStock.Postfix` conditionally adds further rolls and special wares under a guarded grand-trade context. `Patch_RaceScenMihoStock.Postfix` delegates nonempty generated stock to its race-scenario rule. These are generated additions, not preservation of reserved objects |
| [Simple sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256), PeteTimesSix | `Settlement_TraderTracker.ColonyThingsWillingToBuy`, postfix | Public `Source/intercepts/Intercepts_Caravan.cs`, `Settlement_TraderTracker_ColonyThingsWillingToBuy.Postfix`: optionally removes remembered sidearms from the colony's sellable list. It does not preserve or regenerate settlement wares |
| [Dubs Bad Hygiene](https://steamcommunity.com/sharedfiles/filedetails/?id=836308268), Dubwise | `ThingSetMakerUtility.CanGenerate`, postfix; `ThingSetMaker_ResourcePod.PossiblePodContentsDefs`, postfix | `DubsBadHygiene.Patches/HarmonyPatches.cs`, `Harmony_ThingSetMakerUtility.Postfix` in the `DBH-1.7` corpus excludes the mod's own ThingDefs from this generation route. The resource-pod hook is separate; its presence is metadata evidence, not a settlement-restock override |
| [Rimefeller](https://steamcommunity.com/sharedfiles/filedetails/?id=1321849735), Dubwise | The same two generation/pod targets, postfixes | `Rimefeller/HarmonyPatches.cs`, `Harmony_ThingSetMakerUtility.Postfix` in the `Rimefeller` corpus excludes its own ThingDefs. The pod hook is outside the settlement-specific path |
| [Enhanced Ideology](https://steamcommunity.com/sharedfiles/filedetails/?id=3793123680), dsweber2, ilyvion and SmArtKar | `ThingSetMakerUtility.CanGenerate`, postfix | Public `Source/HarmonyPatches/IdeoBook_ClassicModeBlock.cs`, `ThingSets.Postfix` and `Blocked`: blocks its ideology book in Classic mode |
| [Dubs Rimatomics](https://steamcommunity.com/sharedfiles/filedetails/?id=1127530465), Dubwise | `ThingSetMaker_ResourcePod.PossiblePodContentsDefs`, postfix | Metadata only here: resource-pod filtering is not an identified change to the settlement's 30-day owner replacement |
| [Vanilla Psycasts Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2842502659), erdelf, Oskar Potocki, legodude17, Taranchuk, xrushha, Sarg Bjornson, Sir Van and Reann Shepard | `ThingSetMaker_Meteorite.Reset`, postfix | Metadata only here: meteorite generation is not settlement stock regeneration |

RimPacts bodies above are from the installed DLL decompiled earlier that day, cache key `RimPacts-3bb94c9aa1b93306`; public source was not found by the earlier source study. The other named corpora/public-source trees are the existing local research copies, not a claim of byte identity with every installed build. The active metadata scan is current; re-read any body whose precise behaviour an adapter depends on after an upstream update.

The broader `query-patches.py who 'Settlement.*'` scan found **no named `Settlement.Goods` patch**. It did find caravan-command patches and our Radio's price-offset getter patch. This limits that negative finding to visible metadata; another mod can supply a custom trader or make patches the reader cannot resolve. VTE is off in the active list; its runtime enumeration of trader-transfer patches remains a future consideration covered in the earlier studies.

## Cases worth checking during implementation

No test rows are created here. These are consequences of the reading for the implementation session's checks:

- Reserve part of a stack, let ordinary stock restock, then purchase or return the reserved part; no lost or duplicated reserved quantity.
- Reserve all merchandise, then separately exhaust **all** stock including silver; distinguish ordinary lazy regeneration from a reservation returning.
- Return an unpaid order after its original owner was cleared; verify the current shop owns the returned things.
- Have ordinary and reserved copies, or two differently quoted orders, that otherwise group as one tradeable.
- Buy only part, cancel/reopen, save/load and buy the rest; no price drift, repeated charge or false fulfilment.
- Check removal/hostility/embargo, failed transfer, and the delivery charge's total and rounding through the real payment path.

**Cross-game boundary:** single ownership, reservation identity and quantity reconciliation are general concerns. `ThingOwner`, `Tradeable`, Scribe, settlement restocking and caravan inventory transfer are RimWorld-specific; a different game needs adapters for those operations, not copied settlement code.

# Banking, contracts and wanted notices (8 Dec 2026)

**Status (8 Dec 2026):** research and ChatGPT suggestions for MD17 and MD18; no implementation or gameplay verdict. The owner confirmed RimMarket; its convoy mechanics are examined further in [Convoys, for MD17](#convoys-for-md17).

## Read first

- **The remembered command is in RimMarket:** its installed English text says “Post a wanted notice”. Its road convoys and rescue fights also fit the owner's recollection. The owner confirmed it in the [MD17 second cards](../mail-and-data/mail-and-data-connections.md#the-owners-second-cards-8-dec-2026).
- **VTE's player-posted purchase contracts use pods.** Its collecting caravans are for the opposite direction: selling goods against an NPC's contract.
- **VTE's installed bank data differs from its description:** maximum goodwill still has a 5% fee, rather than no fee for allies. Its account belongs to a faction, not a town. No town-loss confiscation rule was found.
- These are readings of descriptions, comments, XML and code, not confirmed interactions in the owner's colony. VTE is installed but absent from the active mod list used by the tools.

## Scope and sources

ChatGPT read **Oskar Potocki and Taranchuk's [Vanilla Trading Expanded](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** (VTE): installed About and bank patches, its DLL in the `1.6` load folder, its Workshop description, the newest 50 comments returned by the research tool, and historical change notes. The installed item declares 1.7 and loads that same folder on 1.7; this is research into its current installed files, not work on a 1.6-only fault. Workshop details give its latest update as 14 Oct 2026. All readings were made on 8 Dec 2026.

`source-repos.py --mod vanillaexpanded.vanillatradingexpanded --only-named` found no public repository. `rimworld-code decompile` read the installed assembly without executing it. Its cache key begins `73462b32b5d9e87c`. Decompiled output stays private in the settings-resolved cache on K:, rather than creating new extracted data on the repository's drive as the older handoff proposed. The `query-code.py` citations below name types and members in that reading; they are lookup instructions, not copied code.

For VTE's otherwise inactive patches, `query-patches.py` used a separate research ModsConfig in the cache containing Core and VTE. This **did not change the owner's ModsConfig, subscriptions or settings**. XML patch locations came from `query-defs.py patches`; their bank payloads were read in the two named files because that report indexes operations and targets, not their payloads.

The design context was refreshed against remote `main` at `de9e9f1cb`, with a clean tree: [trader call](../signals-and-defence/npc-radios.md#slice-1-the-trader-call-designed-8-dec-2026), [mail's shared request](../mail-and-data/mail-and-data-connections.md#one-request-two-carriers), [MD17](../mail-and-data/mail-and-data-connections.md#md17-ordering-goods-from-towns-chosen-8-dec-2026) and [MD18](../mail-and-data/mail-and-data-connections.md#md18-bank-accounts-and-transfers-idea-8-dec-2026). The implementation order is 1a → 1b → 1c → MD3 → MD17. **MD18 is an idea only.** The aircraft record already includes UA2 despite its older handoff calling it next; remaining VehicleRaid VR8 work is adjacent, and radar RD20–RD23 remain held. At this check the claims board had no other RimWorld holder; the visible Companion claim concerned its publish-batch stall. Historical handoff session names are not proof a session is still running.

## Accounts, fees and loss of a town

In **Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)**, `TradingManager.banksByFaction` maps a faction to a `Bank`. The bank keeps an integer balance and a faction reference. The trading terminal offers that bank when the faction reference and bank extension exist (`Building_TradingTerminal.GetBankOptions`). It is not an account at a particular settlement.

In the same authors' [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901), `Window_Bank.AvailableSilver` finds unfogged silver in home area or storage that the negotiator can reach. `Bank.DepositSilver` destroys the deposited stacks and credits their value after the fee, truncating fractions per consumed stack. `WithdrawSilver` debits the gross amount and sends the remainder after fees by trade pods, truncating per withdrawal stack. No physical silver stockpile is kept inside a bank town.

**Oskar Potocki and Taranchuk's [bank description](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** promises no fee for allies. The installed `Patches/Core/BankExtension.xml` and `Patches/Royalty/BankExtension.xml` instead define the following curve, read by `Bank.Fees` directly from goodwill, without an ally exemption:

| Goodwill | Fee on deposit or withdrawal |
| --- | --- |
| −100 | 40% |
| −50 | 30% |
| 0 | 20% |
| 50 | 10% |
| 100 | 5% |

The curve interpolates between those points. A deposit followed by withdrawal pays twice. As arithmetic from those rules, 1,000 silver deposited at zero goodwill credits 800; withdrawing that whole balance returns 640, before any extra stack-rounding loss. This is an explanation of **Oskar Potocki and Taranchuk's [VTE data](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)**, not a suggested fee for ours.

**Town loss:** the reviewed **Oskar Potocki and Taranchuk [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** bank and terminal paths neither bind an account to a settlement nor remove it when a town falls. `GenerateAllStartingBanks` creates or reconnects faction banks; `DoCleanup` removes missing item definitions from contracts and prices, not defeated factions' balances. A reference search for settlements and faction defeat found news selection, not bank confiscation. Therefore **do not attribute “destroy the bank town, lose the balance” to VTE**. Effects of another mod deleting the faction itself need a separate inquiry. Egalexandr's 14 Oct comment about retaining a settlement is a player's account, not this missing rule proved in play.

## Loans

These are **Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** authored terms, from the two bank XML patches and `LoanOption.GetRepayAmountFrom`. Let B be the account balance and f its current fee. Amounts use integer rounding in code. The percentage-based principal shown and paid by `Window_Bank.DrawLoanOption` uses the repayment ratio when that ratio is supplied; this matters for mortgages.

| Loan | Civil outlander: received → owed; term | Empire: received → owed; term |
| --- | --- | --- |
| Quick cash | 10,000 → 15,000; 15 days | 5,000 → 7,500; 10 days |
| Short term | 0.5B → approximately 0.5B × (1+f); 60 days | B → approximately B × (1+f); 60 days |
| Long term | B → approximately B × (1+f); 120 days | 2B → approximately 2B × (1+f); 120 days |
| Mortgage | 2.5B → approximately 2.5B × (1+f); 300 days | 3.5B → approximately 3.5B × (1+f); 300 days |

The mortgage XML's separate `loanAmountPerDeposit` is 2B/3B, but the reviewed **Oskar Potocki and Taranchuk [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** window passes 2.5/3.5 into the amount calculation. The table reports that caller's behaviour, not just the field names. Fixed repayments return before percentage fees are added. `Bank.TakeLoan` delivers principal by pods, records the debt, due date, option index and originating tile, and saves the time taken.

For overdue debt in **Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** (`Bank.Tick`):

- Available balance is used to repay. If debt remains on first becoming overdue, goodwill drops by 100. That is the code's exact penalty; whether it crosses hostility depends on the starting relation and the game.
- Each day adds 1% of the **initial repayment amount** at the outlander bank, or 5% at the Empire bank. This is a fixed daily addition, not interest compounded on the growing debt.
- At 180 days overdue, it warns of collectors and makes probabilistic collection-raid attempts, with a mean-time parameter of 15 days. For that attempt it temporarily adds debt to storyteller wealth and doubles incident points. This is not an immediate raid on the due date.
- `DepositAmount`'s setter services overdue loans. The physical-deposit method instead writes its backing field; the bank's next tick still services overdue debt. Repayment also has a manual balance button.

**The repeat-loan restriction exists.** In **Oskar Potocki and Taranchuk's [VTE change notes, 2 Apr 2022](https://steamcommunity.com/sharedfiles/filedetails/changelog/2785616901?p=3)**, the authors explicitly describe the infinite-money fix. In the installed code, `Bank.TakeLoan` records `TicksAbs` by loan-option index; `Window_Bank.DrawLoanOption` refuses a fresh loan of that option until the original term has elapsed, even if repaid early. An existing loan also blocks that option. The time restriction is in the window, not enforced inside `TakeLoan`: a future adapter must not assume calling that method supplies all validation.

## Contracts and delivery

In **Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)**, a colonist uses the trading terminal to open contracts. `Window_Contracts` lets the player select an item, stuff where applicable, quantity, offered percentage of market value and duration. Submission records a fixed reward and expiry; it does not reserve a real town's stock or name a supplying faction. `Contract.ContractFulfilmentChance` depends on offered reward and total market value; non-craftable goods halve the chance. Settings multiply it. Pending player contracts are checked for a response every half day.

| Direction | Reviewed behaviour in Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901) |
| --- | --- |
| Player posts a purchase request | `ProcessContracts` eventually opens a bank-payment dialog. After payment it makes the requested goods and drops them near a trade drop spot. No travelling courier, town-stock reservation or en-route ambush is represented in this path. Closing the payment process removes the request through its close callback |
| Player fulfils an NPC's request | `CompleteContract` removes the public offer and schedules a collecting caravan three days later. `TrySpawnCaravanForContract` resolves a non-hostile faction, spawns carriers and assigns their collection Lord. This is a queued arrival, not a world-map caravan travelling from a specific supplier |
| Optional collection without caravan | `caravanLessContractItemPickup` instead destroys the matching colony goods and opens the proceeds-to-bank dialog |
| Collector harmed on the colony map | `LordJob_GrabItemsAndLeave.CreateGraph` has defend, resume, dangerous-temperature and retreat transitions. `ExitCaravan` pays in proportion to goods actually carried out; the 30 Mar 2022 [change notes](https://steamcommunity.com/sharedfiles/filedetails/changelog/2785616901?p=3) describe partial payment |
| Collector group disappears before completion | `ProcessContracts` schedules another attempt three days later if at least one pawn was not lost violently; otherwise it removes the active Lord entry. This is not a road-rescue site or a general refund guarantee |

**No en-route ambush system was found in those VTE contract paths.** The road ambush inspiration fits **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** much more closely; see Wanted notices below.

## Wealth and persistence

In **Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)**, deposited silver is destroyed and becomes a saved number. It no longer sits on a colony map as wealth-bearing items; no deposit-subtraction patch on the wealth getter is needed. The wealth postfix the patch index finds is for the temporary **debt addition when generating collectors**, not normal deposits. This distinction matters if ours later models actual vault contents or outstanding claims.

The same authors' [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901) saves `banksByFaction` as faction references and deep bank objects in `TradingManager.ExposeData`. `Bank.ExposeData` saves its balance, deep loans and per-option last-taken times. `Loan` saves debt amounts, due date, overdue/warning flags, option index and tile. Contracts save item/stuff Def references, amounts, reward, expiry, arrival and map reference. The manager saves player/NPC/pending contract lists and collecting Lords by reference. This is persistent game-component state, not a live external banking service. Loan identity depends on the option's list position, a migration concern for any adapter changing those definitions.

## VTE patch surface

`query-patches.py mod` found ten metadata rows for **Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** in the research configuration. Several rows represent runtime target enumeration. `query-code.py` resolved those targets as follows; **this table describes code, not verified Harmony execution in the owner's game**.

| Target | Kind | Purpose from the reviewed VTE code |
| --- | --- | --- |
| `StatWorker.GetBaseValueFor` | Prefix, may skip | Replaces MarketValue's base for a modified ThingDef; global item value, not one trader's quote |
| Concrete `ITrader.GiveSoldThingToTrader(Thing,int,Pawn)` implementations | Prefix | Records player sales for later price effects; enumerates implementing types |
| Concrete `ITrader.GiveSoldThingToPlayer(Thing,int,Pawn)` implementations | Prefix | Records player purchases the same way |
| `GenStep_PreciousLump.Generate`, `GenStep_ScatterLumpsMineable.ChooseThingDef` | Prefix and postfix | Temporarily bypass modified market values during lump generation |
| `World.PlayerWealthForStoryteller` getter | Postfix | Adds temporary collection-debt wealth |
| `LordJob_FormAndSendCaravan.GatheringItemsNow` getter | Prefix, may skip | Supports VTE's collection Lord |
| `CaravanFormingUtility.IsFormingCaravanOrDownedPawnToBeTakenByCaravan` | Prefix, may skip | Supports VTE's collection Lord |
| `SimpleCurveDrawer.DrawCurvesLegend` | Prefix, may skip | Its price-history legend |
| `StaticConstructorOnStartupUtility.CallAll`, or `BetterLoading.BetterLoadingMain.CreateTimingReport` when that named mod is present | Postfix | `Initializer` runs VTE's initial setup after loading |

These are all **Oskar Potocki and Taranchuk [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** targets found by the metadata-plus-source reading. Do not infer the runtime implementation list from the ten-row count. An adapter that transfers goods outside normal trader calls may miss VTE's transaction records; one that calls both its records and the patched trader methods may count twice.

## Player comments and their limits

`workshop-research.py report 2785616901` read 50 of 1,152 available comments; 24 fell within its 90-day window. These are **players' reports on Oskar Potocki and Taranchuk's [VTE comments page](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901#comments)**, not reproduced faults. Dates below are the tool's displayed dates.

| Date | Reporter | Report or reply |
| --- | --- | --- |
| 8 Dec 2026 | Twilight | Suspects contract pods punching roofs comes from the drop call's roof-punch argument; a diagnosis offered by a player |
| 29 Nov and 7 Dec 2026 | Ordinary | Contract pods hit a roof; later reports losing fuel storage and the ordered goods. Says the suggested pod-organising addon did not help |
| 3 Nov 2026 | SecsEnjoyer | Bought components rising sharply in price; another commenter points to settings |
| 26 Oct 2026 | Morween | Company-definition errors on 1.7; Oskar Potocki replies he cannot reproduce them |
| 26 Sep 2026 | BoxingBud | NPC contracts disappear to simulated competitors before production finishes |
| 9 Sep 2026; 18 Feb 2026 | Mr. Plague Doc; King | Collectors leave because of danger despite the players seeing none; King describes repeated returns |
| 4 Apr 2026 | BoxingBud | Insufficient bank funds at fulfilment cancels a purchase instead of allowing time to deposit |
| 25 Apr 2026 | King brus | A modded item's market value becomes NaN and overflows; asks for an exclusion |

The earlier handoff also mentions a contract reward reduced by bank fees. **That specific comment was not in this returned sample, so its author, date and diagnosis are not confirmed here.** The reviewed gains dialog credits the allocated reward through `DepositAmount` without calling the physical-deposit fee method; subsequent withdrawal charges fees, and overdue loans can consume credits. Those are separate explanations to check, not proof of that old report.

## Wanted notices

### RimMarket — strongest match

**BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** is active in the owner's list. Its installed language key `RimMarket.WantedCallLabel` is exactly “Post a wanted notice”; `WantedComm.GetCallLabel` uses it. Its description says notices list up to ten goods, towns offer terms, and a single haggle can lose an offer. `source-repos.py --mod forti.rimmarket --only-named` found no public source. The installed 1.7 DLL was freshly decompiled for this study (cache key begins `80cc71aebff59f54`), rather than relying on the older 16 Nov corpus. Workshop update: 1 Dec 2026.

In the reviewed **BenFD and Tomson Johnson [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** code, `WantedUtility.Post` gathers possible faction replies; `MakeOffer` finds a reachable settlement, allows partial supply and possible barter, sets quality and prices goods plus travel, goodwill and the current `wantedPriceFactor` setting. `Accept` charges silver up front for a cash offer, creates a `SpecialOrder` and sets half a day's preparation; barter is carried forward. These are generated offers, not evidence it reserves the town's existing trade-stock objects as MD17 proposes.

For road risk, **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** has a world-map `TradeConvoy`, a stopped ambush and an optional rescue map (`ConvoyBattleUtility`). `ResolveAmbush` can repel attackers, lose 30–60% to plunder or lose the convoy; escort changes the odds. Winning the rescue resumes it with survivors, gives goodwill and can waive the next route fee. `SpecialOrderUtility.Notify_ConvoyLost` cancels the order with a **50% refund of its recorded payment** when a receiving map exists. This differs from the owner's MD17 choice: lost goods lead to a story, without automatic reimbursement.

The newest 50 **[RimMarket comments](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660#comments)** include caravan arrival trouble (kyle.boswell09, 21–24 Nov), entrance trouble after gates (TheGapsBetweenTheStars, 26 Nov), and BenFD's 21 Nov reply acknowledging goodwill loss from hitting the camp during a convoy rescue. These are reports and author responses, not findings reproduced here. BenFD's 3 Dec reply explains departures when hostile factions would share the market. They support checking access, faction conflicts and rescue ownership before attributing every early departure to radio code.

### A Petition for Provisions (Continued)

**ToyWalrus's mod, continued by Mlie, [A Petition for Provisions (Continued)](https://steamcommunity.com/sharedfiles/filedetails/?id=2444190820)** offers specific requests through the faction conversation at a comms console, one open request per faction, with distance increasing price. Its [public repository](https://github.com/emipa606/APetitionForProvisions) was read at `152f6a85588027b48a2ee87ccc9e4df1076c17c3`; About confirms `Mlie.APetitionForProvisions`. It is not installed, so `source-repos.py --only-named` could not resolve it from the installed-mod inventory. The Workshop's explicit source link supplied the repository instead.

In **ToyWalrus and Mlie's [source](https://github.com/emipa606/APetitionForProvisions/tree/152f6a85588027b48a2ee87ccc9e4df1076c17c3/Source/ItemRequests)**, `CaravanManager` estimates travel from a nearby faction settlement and queues an arrival incident. `LordJob_FulfillItemRequest` handles harm, retreat and unpaid/partial fulfilment on the colony map. A queued arrival is not a travelling world-map convoy that can be rescued on the road. The description warns about failing to pay; the code has neutral-faction attack transitions and goodwill penalties for incomplete orders. It is useful inspiration for arrival obligations, but less close to the remembered wording and road rescue than RimMarket.

In **[ToyWalrus and Mlie's comments](https://steamcommunity.com/sharedfiles/filedetails/?id=2444190820#comments)**, Saronan reports arrival stuck below an hour (15 Sep 2026); Mlie says caravans have vanilla limitations and the supplied log has too many unrelated errors to identify a cause. Feb reports frame overhead (24 Aug), and Wrath reports freezes involving unique-weapon mods (9 Jul), which Mlie asks to isolate with a log. Mlie's 22 Apr reply says requests now abort when their destination tile is lost. None establishes how it behaves in the owner's colony.

### I want this — Bounties

**Eximeisty's [I want this — Bounties](https://steamcommunity.com/sharedfiles/filedetails/?id=3744136659)** offers bounties for goods, animals, buildings and, with Biotech, xenotypes through the comms console. Its [public source](https://github.com/NicolasIannello/IWantThis) was read at `31efdd1389e2a8b06e216a8d81698b1b8e1f5ad9`; About confirms `Eximeisty.IWantThis`. The installed-only source finder could not look it up, so its Workshop source link was followed directly. Workshop declares 1.7 and Royalty; last update 13 Oct 2026.

In **Eximeisty's [quest definition](https://github.com/NicolasIannello/IWantThis/blob/31efdd1389e2a8b06e216a8d81698b1b8e1f5ad9/IWantThisMod/1.6/Defs/BountyQuest.xml)** and UI code, posting creates a delayed quest: a shuttle collects payment, then pods deliver the reward when payment leaves satisfied. Destroyed or unpaid shuttle outcomes can trigger retaliation depending on reputation. This is not the described road convoy/rescue mechanism. In **[Eximeisty's comments](https://steamcommunity.com/sharedfiles/filedetails/?id=3744136659#comments)**, Cookie cat reports no arrival after a notice (7 Jul 2026), Holynevil mentions gravship trouble (25 Aug), and King Zog asks about asteroids (3 Sep); Eximeisty replies on 12 Sep that the asteroid problem is fixed. Those reports have different dates and must not be presented as one current fault.

### Other candidates and conclusion

**Oskar Potocki and Taranchuk's [VTE](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)** has purchase contracts but neither the exact command nor the road-rescue mechanism found in RimMarket. Search results also name Simple Warrants as an item-bounty system; it was not studied as a confirmed match and this note makes no delivery or compatibility claim for it. Searches covered wanted, bounty, request and requisition terminology; this is a candidate investigation, not an exhaustive catalogue of every Workshop mod.

**The owner has now confirmed BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** in the [MD17 second cards](../mail-and-data/mail-and-data-connections.md#the-owners-second-cards-8-dec-2026). It was the strongest match in this earlier investigation because it is active, uses the remembered command, and has the ambushed road convoy with a rescue encounter.

## Convoys, for MD17

**Scope (8 Dec 2026):** the owner confirmed **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** in the MD17 second cards. This section extends the earlier overview, rather than repeating the banking study. It reads the same installed 1.7 DLL (`RimMarket-80cc71aebff59f54` in the private cache) through `query-code.py`, with no assembly execution or gameplay compatibility verdict. File names below are relative to that decompile. The earlier source search found no public repository for this mod.

### Travel is a saved world object

In **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)**, `TradeRouteUtility.Depart` (`RimMarket.Routes/TradeRouteUtility.cs`, lines 690–714) creates a `TradeConvoy` world object at its settlement, with faction, route and escort state. `TryPath` (lines 401–427) asks the world's pathfinder, reverses its node list and totals movement costs. `StepCost` (lines 429–440) uses the game's caravan movement cost with an authored base of 3,300 ticks; sea steps use a separate authored rate. These are mod balance choices, not measured travel realism.

**BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** `TradeConvoy.Tick` (`RimMarket.Routes/TradeConvoy.cs`, lines 259–308) spends that step cost, moves to the next node and checks for an ambush on intermediate arrivals. It checks **at most one ambush per trip**, recorded by `ambushedThisTrip`. When attacked, it pauses travel; at the destination it retries arrival every 2,500 ticks while waiting. `ExposeData` (lines 372–412) saves route/order ids, path/index, remaining cost, waiting/escort/sea state, attacker, ambush deadline, plunder and survivor/battle references. This is a travelling marker with deferred encounter/arrival generation, not proof it carries MD17's reserved stock objects from departure.

### What decides an ambush

The following are **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** authored rules in `RimMarket.Routes/TradeRouteUtility.cs`, not probabilities proposed for ours:

| Rule | Member | Reviewed behaviour |
| --- | --- | --- |
| Nearby danger | `DangerAt`, lines 136–173 | Considers non-player, undefeated settlements on the same layer whose faction is hostile to the travelling faction and within three tiles. Uses the strongest nearby risk: 6%, or 8% for a permanent enemy. A hostile territory claimant contributes 5% when no nearby threat was selected, or adds 2 percentage points otherwise |
| Road fallback and escort | `ChanceAt`, lines 190–203 | When no attacker was selected, a suitable road-bandit faction gives a 0.4% chance. Escort multiplies the final chance by 0.35 |
| Eligible journeys | `RollAmbush`, lines 240–253 | Requires the convoy's faction; sea convoys do not roll this ambush |
| Whole-trip display | `TripRisk`, lines 205–225 | Combines survival across intermediate nodes, excluding the end nodes; it is distinct from one tile's probability |
| Pause and help opportunity | `StartAmbush`, lines 275–294; `ConvoyBattleUtility.CanHelp` and `HoldOutTicks` | Sets a short resolution deadline, but extends it when rescue is possible. The help deadline is based on estimated travel from the colony, with authored slack/randomness and a one-to-three-day clamp |

**BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** `ResolveAmbush` (lines 296–328) uses these outcomes if the player does not enter a rescue encounter:

| Outcome | No escort | Escort |
| --- | --- | --- |
| Repel the attack | 50% | 75% |
| Continue with plunder recorded | 35% | 20% |
| Lose the convoy | 15% | 5% |

The plunder fraction is randomly 30–60%. In **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)**, `TradeRouteUtility.Plunder` (lines 345–399) later removes that approximate share by market value from non-pawn inventory carried by the arrived caravan, rather than directly removing a fixed percentage of each ordered item. Nearby settlements and territory are inputs to the roll; no encounter with an already travelling raider group is established by this code alone.

### How a rescue encounter is made

In **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)**, `ConvoyBattleUtility.CanHelp` (`RimMarket.Routes/ConvoyBattleUtility.cs`, lines 77–105) requires an attacked, valid convoy, a non-hostile travelling faction and a usable trader kind. The attacker must be able to fight and hostile to the player. It refuses to create an encounter over an existing map parent or map at that tile; an existing unresolved convoy battle has its own continuation path.

**BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** `Start` (lines 153–226) generates a trader party and attackers on a 120 × 120 temporary map. Escort multiplies guard points by 1.5; attackers use 1.4 times those points, subject to faction minimums. `BuildCamp` (lines 347–365) places a selected camp prefab or falls back to a defensive ring. Traders/guards defend the camp; attackers arrive near an edge and assault. The player's rescue caravan enters near the camp. These pawns are generated for the rescue; they were not already fully simulated as a moving world-map party.

In **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)**, `Check` (lines 489–509) loses the encounter if its trader is dead, discarded, absent or no longer on the map. Victory requires the trader to remain, not be carried by a hostile pawn, and no active threat hostile to the convoy's faction. `Win` (lines 523–549) ends the ambush with no plunder, sends survivors onward, gives 10 goodwill and 3 safety-reputation points, and marks the next route visit free if a route exists. `Lose` (lines 551–560) goes through convoy loss. Survivor references are retained for later arrival through `ArriveWith`, with explicit pinning/cleanup in `TradeConvoy`; simply spawning another fresh caravan would lose that continuity.

### The payload and refund differences matter

**BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** `SpecialOrderUtility.TryArrive` (`RimMarket.Orders/SpecialOrderUtility.cs`, lines 458–556) applies recorded plunder to the spawned/replayed caravan **before** `Deliver` creates a specific order's goods using `MakeSpecific` (lines 573–627). A specific order is put into the courier's inventory as a parcel; `HandOver` (lines 728–759) later drops those actual parcel things. Thus the road-plunder percentage must **not** be described as proof that the specific ordered parcel has lost that fraction. This differs from carrying MD17's exact reserved stock all the way through the journey.

On total convoy loss, **BenFD and Tomson Johnson's [RimMarket](https://steamcommunity.com/sharedfiles/filedetails/?id=3817820660)** `TradeRouteUtility.LoseConvoy` calls `SpecialOrderUtility.Notify_ConvoyLost`, which cancels with a 50% refund of recorded cash paid when a receiving map exists. That policy belongs to its prepaid orders. **MD17's first slice instead pays in the trade window after arrival or collection**, so a lost order is not automatically lost prepaid silver. Its loss letter must not promise a reimbursement, resend, rescue site or recovered goods that the first slice has not made available.

### ChatGPT's suggestions for our later recovery slice

These are **ideas only**, using the owner's [MD17 choices](../mail-and-data/mail-and-data-connections.md#the-owners-second-cards-8-dec-2026); no new behaviour is selected here.

1. Borrow the opportunity to intervene: a town reports trouble, a reachable encounter has a stated window, and rescuing it preserves the surviving people and goods. Reuse our dispatch/danger/site machinery rather than add RimMarket's separate convoy and risk stores beside it.
2. Keep the exact goods that left the town's shop. Damage, theft, recovery and purchase should all refer to those objects or a deliberately reconciled quantity record; do not recreate the complete shopping list after the loss calculation.
3. Report what the colony learns from the town, a witness or the site. A hidden risk roll does not itself tell the colony which faction attacked or whether anyone survived.
4. Let losses produce later correspondence or a recovery opportunity without guaranteeing either. A replacement offer would be a new set of terms, not an automatic refund attached to every loss.
5. If a rescue can expose colonists, grade that risk and its setting when that later slice is designed. The current low-risk payment-after-arrival order does not authorise automatic rescue dispatches or new threats.
6. Keep the first slice modest as designed: mark the order lost and send the town's letter. Its drafts can give the loss weight without inventing dead couriers, an ambush location or a promise to send replacements.

## ChatGPT's suggestions, for the owner

These are suggestions, not selected behaviour or implementation authority. They build on the owner's existing [MD17/MD18 choices](../mail-and-data/mail-and-data-connections.md#md17-ordering-goods-from-towns-chosen-8-dec-2026).

1. **Borrow clear terms and receipts.** Show gross price, delivery charge, bank fee, debt payment and net proceeds separately before accepting. VTE's description/data disagreement shows why those figures should come from the same rule that charges them.
2. **Borrow the saved loan cooldown, enforce it in a service.** Put principal, debt, last-taken time and validation together; a second caller must not bypass a restriction held only in a window. Avoid using list position as a permanent loan identity.
3. **Borrow RimMarket's rescue opportunity, keep MD17's loss terms.** Reuse our dispatch, danger and recovery mechanisms; do not import its automatic half-refund, new convoy store or risk rolls alongside ours.
4. **Keep bank authority explicit.** A faction account, a town account and a statement last heard are different records. A captured town need not imply the whole faction's bank failed. Define who owes what after conquest before promising bank-loss mechanics; that rule was not found in VTE.
5. **Use one provider for balances if VTE is enabled.** Investigate an optional adapter, with no duplicate account or duplicated transaction registration. This is a question to design later, not a claim an adapter is available or compatible.
6. **Avoid global MarketValue for a trader's request.** Its price effect changes wealth and other buyers as well; the [price survey](trade-price-mods.md) separates the possible layers and their clashes without selecting one.
7. **Avoid silent loss of a pending order at a payment dialog.** A later design can give a stated deadline or cancellation outcome, using the existing promise/result chain. Do not promise free retries or refunds ahead of that design.
8. **Keep risky debt consequences a separate owner choice.** Bank collapse and collection raids are potentially high risk; their grade, setting and default need the normal design review if MD18 is chosen. Researching VTE does not select those consequences.

**Cross-game boundary:** payment terms, an account ledger, transaction identity and receipts could be shared concepts. RimWorld Scribe, factions, item stock, caravans, Lords and dispatches are engine adapters. No shared runtime or banking framework is introduced by this study.

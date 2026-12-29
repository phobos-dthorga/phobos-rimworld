# Mail and data: work, services and consequences

**Status (30 Dec 2026):** partly built. **Built:** production orders between your homes (MD3), goods ordered from towns (MD17) and
the credit union with its Ledger (MD18). **Not built:** MD17's other ways to deliver (meeting halfway, by air, post, boat or pods)
and ideas MD1, MD2, MD5, MD6, MD8, MD9, MD11, MD13, MD15, MD16. MD4, MD7, MD10, MD12 and MD14 moved to later records. **Waits
on:** the owner's choice.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- "Neither is designed in detail yet" and "Only MD3, then MD17, are chosen": both are built (Radio 0.340.0 to 0.349.0).
- Some rows are planned in a second record too: see [the folder's table](README.md#rows-planned-in-two-places).

## The owner's answers (8 Dec 2026, question cards)

| Question | Options offered | The owner's pick |
| --- | --- | --- |
| The first mail slice, after the NPC radio trader call | MD3 production orders; MD1 fault reports; MD8 patient referrals; keep as design | **MD3 production orders** |
| Do the NPC radio answers hold for mail (known facts only; risk judged per slice) | Yes, both; known facts only, risk table accepted now; decide mail separately | **Yes, both** |

## Gotchas first

- **Only MD3, then MD17, are chosen**, to follow the NPC radio trader call (owner, 8 Dec 2026, by card). Every other row, story and risk
  grade is the agent's proposal and waits for the owner's word. MD3's details (who orders, what, terms) go to the owner by card first.
- **MD17 (ordering from towns) delivers through faction dispatches** (`PhobosDispatchDef`), with every way a town really has; drop pods
  only from factions with the technology. See [MD17](#md17-ordering-goods-from-towns-chosen-8-dec-2026).
- **Much of this already exists in part.** Mail that answers back (MA1-MA68, most built) has promises, results, referrals, a market
  circular, machines that write, notices and work by post. **Read the table [What each idea extends](#what-each-idea-extends-of-the-mail-we-have)
  before designing any row**: each MD row extends a built kind, never a second copy of it.
- **One request, two carriers.** The same request can come by voice (the [NPC radio record](../signals-and-defence/npc-radios.md#npc-radio-uses-and-visible-consequences): a trader
  calling ahead, a patrol asking for a medic) or by letter (this record). Both use one set of steps and one store. See
  [One request, two carriers](#one-request-two-carriers).
- **The shapes are already in Framework core**: a letter kind (`PhobosMailKindDef`, `PhobosMailWorker`), a promise (`MailPromise`, MA13),
  a result kept as data (`MailResult`, MA11), all in `src/PhobosFramework/Mail/`. Build on these; **do not add a new history store** until
  one of them cannot hold what a slice needs.
- **The owner's NPC radio answers hold for mail too** (owner, 8 Dec 2026, by card: "Yes, both"): **show only what the colony has
  learned**, and **judge each slice's risk when it is chosen**. The risk table below is advice.
- **The NPC radio trader call (slice 1b, "goods they want") meets MD3 and MD12.** Build the goods-wanted rule once, so a trader's call and
  a town's letter ask for goods the same way.
- **Information and goods travel separately**: a letter never moves a sample, a part, a patient or grain. **Reports keep their age**:
  nothing is updated from a map nobody watches.
- **The storyteller keeps threats**: no row adds, cancels or resizes a raid, and no kindness is repaid with a guaranteed rescue.

## The owner's intent

On 8 Dec 2026 the owner asked for new kinds of Mail and Data, especially ones joining our mods to each other, with other authors' mods
welcome too. In the talk that followed, the owner said what makes such links appealing to them:

- A consequence need not be foreseen when the first choice is made; finding it later gives a fresh problem to solve.
- An event can be a disaster for the colony and still rewarding to play through; the owner enjoys the problem-solving and the varied
  circumstances.
- RimWorld's darkness and peril are part of its appeal; succeeding after real difficulty feels rewarding.

These are the owner's preferences, not findings about every player. **They do not mean every outcome favours the colony**, and they
authorise no extra punishments, guaranteed rescues, changes to the storyteller's choices or a new difficulty rule.

**The agent's reading:** give actions a history that can matter again. A village helped through a poor harvest may later sell to you; an
injured stranger may become a pen friend. Such outcomes follow recorded events and real opportunities, not a fixed chain every colony
repeats, and several answers stay possible when circumstances change.

## What each idea extends, of the mail we have

Read before any row. "Built" means in the mod today, per its record; it is not a test verdict.

| MD row | Built mail it extends | Voice side (NPC radio record) | What would be new |
| --- | --- | --- | --- |
| MD1 industrial fault reports | MA52 machines that write (a machine's own figures, a quiet folder); radio advice | NU11 workers report an emergency | Sending those figures to a town with the expertise, and its diagnosis back |
| MD2 laboratory submissions | MA21 soil and seed by post (readings, not samples) | None | A physical sample carried there, and findings by letter |
| MD3 production orders and tenders | MA13 promises (goods by a day); MA51 the market circular; MA57 work offered by post | NU12 a trader asks for goods ahead (**trader call slice 1b**) | A quoted order the colony accepts, makes and delivers |
| MD4 batch certificates and recalls | None | None | Batch identity on goods; needs its own design first |
| MD5 vehicle service dossiers | Vehicle contracts; the vehicle logbook | NU09 a convoy asks for repair | A vehicle's real faults and fitted parts sent ahead to a depot |
| MD6 freight bookings and receipts | MA53 what is coming (a list sent ahead of our caravans); MA13 promises | None | Carriage booked for others, and receipts that close it |
| MD7 weather and harvest bulletins | MA33 the weather chart and neighbours' readings; MA21 | NU10 farms trade weather and harvest reports | One briefing joining forecast, ripe crops, storage and machines |
| MD8 patient referrals and discharge | MA49 a referral the other way (their readings, our advice); medical advice by mail | NU08 a patrol asks for help with a casualty | A patient actually sent to us, admitted, and a discharge letter home |
| MD9 workplace exposure reports | Gas and fire exposure in Medical and Chemistry | NU11 | Linking a real exposure to its machine incident and to follow-up care |
| MD10 survey and reconnaissance packages | MA24 reports back (radar marks with their age); data over the radio | NU01 scout reports, NU14 expeditions send observations | Route notes and pictures sent as dated packages |
| MD11 mutual aid | MA46 a request for a person (Yes forms the caravan); MA57; town help by radio | NU09, NU19 an emergency net across factions | Committing named people or machines to another town's need |
| MD12 public circulars and classifieds | MA51 the market circular; MA55 a notice | NU20 NPCs listen to broadcasts | Our own adverts for goods, work and services, and enquiries back |
| MD13-MD16 (other authors' mods) | See [Other authors' mods](#catalogue-other-authors-mods) | None | Each a tie-in, optional |

## Catalogue: links between our mods

**All rows are proposals.** Each answers the four design questions. A "stops" entry limits the new action only; nothing existing is
quietly restricted.

| ID | Kind, and the mods it joins | Lets the player | Stops | Changes play | Who else notices |
| --- | --- | --- | --- | --- | --- |
| MD1 | **Industrial fault reports**: Chemistry, Factory Additions, Radio | Send a machine's figures and service history; get back a diagnosis, a request for readings or a parts list | Firm advice without enough evidence; a letter never repairs a machine | Choose to shut down, look further or keep producing while parts travel | Operators, repairers, the town advising |
| MD2 | **Laboratory samples and results**: Farming, Chemistry, Water Tap, Medical | Send a real soil, water or material sample; get its findings by letter | A letter standing in for a sample the analysis needs | Choose local analysis or outside help; arrange carriage before acting | Growers, water users, doctors where it matters, the laboratory |
| MD3 | **Production orders and tenders**: Chemistry, Farming, Factory Additions, Vehicles | Quote amounts and dates for lime, fertiliser, grain or made goods | Taking an enquiry as an order, or counting goods delivered before handover | Plan production, set supplies aside and arrange delivery for an accepted order | The town ordering, the workers, the carriers |
| MD4 | **Batch certificates and recalls**: Chemistry, Factory Additions, Medical | Send origin and inspection records with goods; warn buyers and offer to replace | Claiming an inspection that never happened, or recalling goods nobody can identify | Trace a fault across deliveries and decide how to put it right | Buyers, users and their carers. A quality or contamination model needs its own design: **proposed on 24 Dec 2026 in [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md)** (a lot on our own high-end goods, its FC13, and an assay, FC14), design only |
| MD5 | **Vehicle service dossiers**: Vehicles, Framework, Radio | Send real faults, fitted parts and history ahead; ask for a quote and parts | A letter giving an instant repair, or revealing faults nobody found | Bring the right parts and knowledge to an expedition or depot visit | Depot staff, mechanics, the crew |
| MD6 | **Freight bookings and receipts**: Vehicles, Farming, Chemistry | Book carriage, confirm collection, report shortages, confirm unloading | A booking counted as cargo moved; a receipt or payment twice | Match goods to transport, with records to settle a short or missed delivery | Sender, carrier, receiver |
| MD7 | **Weather and harvest bulletins**: Weather, Farming, Vehicles | Join dated forecasts, ripe crops, storage and machine readiness in one briefing | Old news taken as current; a forecast surer than the Weather mod's | Decide which field gets the combine first, or whether a delivery waits | Growers, drivers, whoever a warning is passed to |
| MD8 | **Patient referrals and discharge**: Medical, Vehicles, Radio | Send a patient's known state and treatment ahead; prepare care; send recovery instructions home | A referral counted as transport, admission or treatment done | Arrange beds, supplies, doctors and transport across homes | The patient, family, carers, the referring town |
| MD9 | **Workplace exposure reports**: Chemistry, Medical, Framework | Link a real gas, smoke or radiation exposure with its machine incident and later care | An exposure or illness invented to make a letter | Look for the source, repair it, arrange follow-up | The workers, doctors, whoever runs the works |
| MD10 | **Survey and reconnaissance packages**: Vehicles, Radio | Send dated route notes, marked pictures and readings; a short summary ahead of large files | Showing anything nobody saw, or an old position as live | Choose routes on evidence whose gaps and age are known | Crews, planners, the towns receiving it |
| MD11 | **Mutual aid**: Medical, Vehicles, Farming, Chemistry | Commit named people or machines to water, harvest, repairs or medical work | Committing absent machines, or calling aid done before the work is | Weigh home needs against an outside promise; send and bring back a real party | Helpers, those left at home, the town asking |
| MD12 | **Our circulars and classifieds**: Radio and the content mods | Advertise goods, wants, work and services; receive enquiries | An advert moving goods, hiring someone or guaranteeing a buyer by itself | Let production and skills attract chances through existing trade and work | Interested towns, would-be workers, buyers |

## Catalogue: other authors' mods

Chosen from the owner's enabled mod list as refreshed on 8 Dec 2026. Listing one is not advice to add a dependency; each would be an
optional tie-in. Each author is named beside their work.

| ID | Partner and source | Lets the player | Stops | Changes play | Who else notices |
| --- | --- | --- | --- | --- | --- |
| MD13 | **Hospitality (Continued)**, kept by **Zaljerem** from **Orion's** original ([Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3509486825)) | Take enquiries and bookings, agree needs and dates, hear back after a stay | A booking counted as a visit, or going round Hospitality's own guest rules | Prepare rooms; perhaps Medical stays to recover, or Farming's seasonal fairs | Guests, hosts, their towns |
| MD14 | **Research Papers**, by **ChaoticEnrico** ([Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3492739424)) | Ask who holds a paper, arrange a loan or exchange, confirm arrival | Making knowledge, restoring research or copying a paper outside its own rules | Plan archive visits beside joint research and carrying documents | Researchers, lenders, borrowers |
| MD15 | **Dubs Bad Hygiene**, by **Dubwise** ([Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=836308268)) | Trade supply, inspection and water-service reports; arrange tanker deliveries with Water Tap, Chemistry and Vehicles | Taking plumbing state as proof of chemical or microbial quality | Coordinate pipes and supplies with what that mod exposes | Water users, service workers, customer towns |
| MD16 | **Vanilla Outposts Expanded**, by **legodude17 and Oskar Potocki** ([Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2688941031)) | Trade production statements, requisitions, dispatch notes and receipts; agree the next shipment where it allows | Assuming orders or resources the mod does not expose | Plan supply between outposts and homes, beside MA52's outpost figures | Outpost workers, haulers, the homes receiving |

**What was checked (8 Dec 2026):** `python scripts/workshop-research.py report` read each mod's details and its newest 50 comments. All four
declared 1.7. Comments included problem reports; Hospitality had a 30 Nov report of guests not arriving. **No partner's code was read.**
Before any tie-in: read its comments again and its public source (`python scripts/source-repos.py`, `query-code.py`).

## One request, two carriers

The [NPC radio record](../signals-and-defence/npc-radios.md#visibility-contract-message-to-consequence) and this one arrived at the same steps
from two sides. **They are one set of steps**, carried either by voice (now, over a live two-way link, to whoever is on watch) or by letter
(stored, later, over the mail's route and relays). The agent's proposal:

| Step | Voice (NPC radio) | Letter (mail) | Where it lives today |
| --- | --- | --- | --- |
| Someone asks or reports | A call: a trader ahead of arrival, a patrol's casualty | A letter kind: a request, a report | `PhobosMailKindDef`; the radio log for calls |
| It is sent, by a route | Link budget and relay chain, the moment it is made | The mail's own route and timing | Sent (MA40), a letter's journey (MA63) |
| It arrives, or does not, and why | Heard by someone on watch, or missed | Delivered, delayed, lost to jamming (MA26) | The radio log; the letter |
| It is acknowledged | Answered on the air | A reply (MA8 to MA10) | The reply sheet |
| Someone takes it on | A colonist accepts, a task starts | A promise by a day | `MailPromise` (MA13) |
| What came of it | Arrived where asked, treated, paid | Kept or broken; goodwill, silver, mood | `MailResult` (MA11), its marks (MA67) |
| What the colony knows | Only what it heard, saw or was told | The same: a report keeps its age | The owner's NPC radio answer: known facts only |

**Rules that follow** (agent's proposal):

- **A request is one record, whichever way it came.** An urgent need goes by voice where a link exists; paperwork and goods by letter. A
  voice call that leads to a delivery leaves a promise and results, the same as a letter would, so the Ties tab and Sent show it.
- **Pick the carrier by urgency and reach, never by system.** Out of voice reach, a request comes by letter if the mail reaches; an urgent
  letter whose sender can be heard may be followed by a call.
- **Pairs to build together, when the owner picks them:**

| Need | Voice | Letter | Built ground |
| --- | --- | --- | --- |
| Goods wanted | NU12, trader call 1b | MD3, MD12 | MA13, MA51 |
| A casualty | NU08 | MD8 | MA49, medical advice |
| A repair | NU09 | MD5, MD11 | Vehicle contracts, MA57 |
| An industrial emergency | NU11 | MD1, MD9 | MA52 |
| Weather and harvest | NU10 | MD7 | MA33, MA21 |
| What was seen out there | NU01, NU14, NU18 | MD10 | MA24, MA38 (towns at war write from both sides) |
| Help between towns | NU19 | MD11 | MA46, town help by radio |
| What is on offer | NU20 | MD12 | MA51, MA55 |

## How the letters should work

Agent's proposal for the first slice built, using existing services wherever possible:

| What a letter is for | What it means | Built shape |
| --- | --- | --- |
| **A request** | Somebody asks; it may be refused, put off or answered | A letter kind with a reply sheet |
| **A report** | A snapshot with who saw it, where and when; passing it on keeps its origin | A letter kind; MA24's ageing marks |
| **Advice or an instruction** | Something someone can act on; its arrival does nothing physical | Medical and radio advice |
| **A commitment** | An accepted obligation, its terms and consequences shown before it is accepted | `MailPromise` |
| **A receipt or outcome** | A real handover, a finished task or a known result, linked to its request | `MailResult` |

- **Information and goods travel separately.** A sample, part, patient or load of grain needs real transport. A summary can go by HF while
  pictures or long records wait for capacity, on the existing data links; **never a second routing or bandwidth model**. Message sizes and
  analysis times come from the chosen content, or are authored and marked [A].
- **Age and doubt stay visible.** A diagnosis can ask for more. A report says when its figures were taken. Late news is worth less, and is
  never silently refreshed from the far end.
- **Results stay visible.** Replies and receipts link to the letter that began them, in Sent, the results and the Ties tab. Routine
  paperwork stays quiet (MA52's own folder is the pattern); an unchanged condition is not announced twice.
- **A problem keeps its ways out.** A late order may allow more time, a smaller delivery, a substitute, hired transport or cancellation on
  stated terms. Failure need not end the correspondence or guarantee compensation. The owner's enjoyment of peril does not justify
  inventing an unrelated disaster.

## Four possible stories

Illustrations, not scripted chains or promised rewards.

**The farm service.** A village sends soil samples (MD2). The colony analyses them, offers lime or fertiliser (MD3), makes it through
Chemistry and delivers it (MD6). The village later writes of its harvest, and may become a regular buyer or have food to sell when the
colony is short. A good harvest is never assumed just because goods were sent.

**The regional workshop.** An outpost reports a failure (MD1 or MD16). An engineer asks for readings, names a likely fault and asks for
parts. Factory Additions makes them; a service vehicle carries them and mechanics fit them (MD5, MD6, MD11). A receipt and a later report
show whether it helped. Late parts, a wrong diagnosis or a need at home change the options, with no set ending.

**The country hospital.** A town sends a referral (MD8). The colony prepares care and transport; the patient arrives and is treated.
Letters reach the family, discharge instructions go home with them, and later letters may tell of recovery, complications or renewed
friendship. Survival or friendship depends on real state and the existing correspondence rules.

**The trader who called ahead** (both records together). A trader radios ahead asking for fertiliser (NU12, the trader call). Nobody can
make enough in time; the colony sells what it has, and the trader leaves a standing order by letter (MD3) with a promise by a day
(`MailPromise`). Two weeks later a storm floods the road (Weather): the delivery is late, the town writes to ask why, and the colony offers a
smaller load now and the rest later. Whatever happens is written as results on the thread, and the town's trust follows what was kept.

## Risk proposals

Agent's grades, and advice only: the owner chose to judge each slice's risk when it is chosen (8 Dec 2026), for mail as for NPC radios. Existing travel, illness and machine hazards keep their rules; reading mail adds no hazard by itself.

| Rows | Proposed risk, and why | Before building |
| --- | --- | --- |
| MD1, MD5, MD7, MD9, MD10, MD12, MD15, MD16 | **Low**: reporting what exists; no new direct loss | Reports never stop machines, move people, spend goods or change production by themselves |
| MD2, MD3, MD6, MD13, MD14 | **Moderate** where accepted work uses supplies, ties up goods or makes a visible obligation | Show terms and costs; its own setting, **on**, per the shared design rule |
| MD4 | **Low** for records and voluntary replacement; **high** if it grows contamination that destroys goods or harms people | A high-risk part starts **off** behind its own setting |
| MD8, MD11 | **Low** for the letters; **high** if a new dispatch can strand, injure or kill someone | Transport uses existing systems; a high-risk addition starts **off** behind its own setting |

No setting is added by this record. A slice names its settings, labels and defaults in its own design, and the reply that delivers it tells
the owner.

## Ownership, cost and limits

- **Mail stays mail.** Extend the existing kinds, world letters, promises, results and saving. Shared pieces belong in Framework core
  (where `src/PhobosFramework/Mail/` already is); diagnosis, laboratory rules and production stay with the mod that owns them. Screens read
  and delegate.
- **Optional means optional.** A missing mod removes only its kinds; tie-ins load through the repository's optional folders, and core
  references no optional assembly. No new standalone mod is proposed.
- **Work is real.** Production, repair, care and hauling use their existing jobs, shared among many hands where the task allows. Nobody
  gains skill, finishes a repair or is paid because a letter was opened.
- **Cost is bounded and event-driven.** MD1, MD5 and MD9 record on an incident, a service or a request; MD2 and MD4 on a sample, inspection
  or batch; MD3, MD6, MD8, MD11, MD13 and MD14 on a letter or a handover; MD7, MD10, MD15 and MD16 on a source update or a scheduled
  summary; MD12 on posting and a bounded enquiry schedule. **No whole-map scan, nothing per tick or per frame**; a promise's check is once
  an hour and looks at one place (the `PhobosMailPromiseWorker` rule). Saved evidence is bounded, and replies never copy whole histories.
- **Measured when built**, with retention, cadence and budgets chosen for the slice. A recording of the running game needs the owner's
  permission, and a save first.
- **Threats stay the storyteller's.** Reports may describe known trouble and change how the player prepares; they never add, cancel or
  resize a raid.
- **Other factions' vehicles stay theirs.** MD5, MD6, MD10 and MD11 read the same vehicle state on any faction's vehicle where it exists. A
  raid shows only what the colony could see; a captured vehicle keeps its real faults and history but gives no access to its former
  owner's mail. No new hostile vehicle AI; no submarine work (on the back burner).
- **Saves and removal are planned per slice.** Stable numbers, saved letters, and handovers and receipts that cannot happen twice:
  reopening, forwarding, reloading or a duplicate never repeats a payment, knowledge or a transfer. Absent people, lost goods and gone
  places stay explainable.
- **For a next game:** the steps above (ask, send, arrive, answer, commit, result) carry over; a next game needs adapters for its messages,
  identities, inventories, jobs, transport and saved outcomes. Nothing here warrants a game-free framework before a second game needs one.

## Starting points

**The owner chose MD3, production orders** (8 Dec 2026), to be built after the NPC radio trader call, sharing 1b's ("goods they want")
rule for what is wanted and at what price. It joins Chemistry, Farming and Factory Additions to mail through MA13's promises, and gives the trader
call a written sequel. **The other leads offered then:** MD1 (fault reports, on MA52's machine figures), MD2 (laboratory samples, on MA21) or MD8
(referrals, paired with the NPC radio casualty call). Each starts with one real consumer, one evidence source and a whole request-to-result
flow, and grows only after that flow earns its place.

Only MD3 and, after it, MD17 are chosen; the rest stay a menu, not a queue.

## MD3: production orders (the owner's picks, 8 Dec 2026)

**Built** (Radio 0.340.0, rows 2128-2129), from the owner's four cards of 8 Dec 2026 below. Code: `src/PhobosRadio/Services/TownOrders.cs`.

| Question | Options offered | The owner's pick |
| --- | --- | --- |
| Which towns send orders | Friendly towns by mail; only towns that trust us (MA14); allies only | **Friendly towns by mail**: any non-hostile town whose mail reaches the colony, more often the more it trusts us (MA14) |
| What goods | Both, made goods first; only made goods; anything their traders buy | **Both, made goods first**: mostly what the colony makes (lime, fertiliser, chemicals, parts, meals), plus what that town's traders buy, from the one goods-wanted rule shared with the trader call (1b) |
| An order accepted and missed | Goodwill loss as MA13; no pay, nothing lost; player picks per order | **Goodwill loss, as MA13**: a broken promise costs goodwill and trust; a part delivery is paid in part |
| How the goods reach the town | Player picks in the reply; they collect; the colony delivers | **The player picks in the reply**, and, in the owner's words, "it should also be based on what the town has available to themselves as well per our living towns sim": the ways offered follow what that town really has (its caravans, vehicles, aircraft, as MD17's delivery ways), with the trader call's call-ahead when they collect |

### MD3 as designed and built (agent's design from the cards, 8 Dec 2026)

| Lets the player | Stops | Changes how they play | Who else notices |
| --- | --- | --- | --- |
| Take work from friendly towns: make goods to order for a quoted price, delivered or collected | Taking an order and forgetting it unpunished | Production is planned around dates; a town that collects needs nothing carried | The town (goodwill, the mail ledger's promise, its thank-you), its caravan, the colonists who make and carry |

- **A world-post letter of its own** (`PhobosRadio_TownOrder`, weight 2, at most every 12 days [A]), on the request letter's pattern. Goods
  from `GoodsWanted`: one good, three in four times [A] something a recipe makes, of the town's technology and its traders' kinds; worth
  400-900 silver [A]; due in 8-14 days [A]; quoted at 1.3 times market value [A]. Answered within 4 days [A].
- **Ways from what the town has** (the owner's addition to the fourth card): "bring" always; "collect" only from a faction that sends
  caravans and can arrive in the home's season. The way list is the place MD17's further ways (their truck, by air) join.
- **Bring**: the caravan's hand-over at the town now takes a part, for a letter that allows it (`WorldLetterAsks.TakesPart`), each part paid
  at the quote. **Collect**: an asked-for trader (`RadioTraderOrder`, free) due on the day, so it calls ahead (1a); its goods sell for 1.4 times [A]
  in the trade window (1b's `WantedVisit`, capped as 1b's are), and each sale counts towards the order.
- **Kept**: the ledger's promise (`PhobosRadio_PromiseOrder`) kept, 6 goodwill [A], a thank-you letter. **Missed**: 8 goodwill lost [A]
  on the day; the ledger breaks the promise by its own rule (its setting).
- **Risk: moderate** (goodwill at stake once accepted): its own setting, "Towns send production orders", on.
- **Cost**: nothing per tick. Work happens when a letter is written, answered, handed over or due, and on each trade-window sale of a
  collected order (one list look). **Saved**: in the letter's own affair (`got`, `promise`) and the ledger's promise; no new store.

## MD17: ordering goods from towns (chosen 8 Dec 2026)


**Status:** chosen by the owner, to follow MD3; first slice designed with the owner's cards (below). **Built 8 Dec 2026 (Radio 0.341.0), all but the
truck**: see [First slice, as built](#first-slice-as-built-radio-03410-8-dec-2026). **Their truck is built (Radio 0.343.0, Framework 0.553.0)**: [as built](#their-truck-as-built-radio-03430-with-framework-05530-8-dec-2026). **#4, a market that remembers, is built (Radio 0.345.0); #3, rescue on the road, is built (Radio 0.349.0, Framework 0.555.0), on by default by the owner's word**. **MD18** (banking) grew from its payment question: [the town credit union](#md18-the-town-credit-union-chosen-8-dec-2026-first-slice-built), chosen and designed.

**The owner's idea** (8 Dec 2026): "a way, similar to 1b, where you can request goods of pretty much any available type within your game in
Rimworld from others, provided that they are selling said goods. I'm just unsure of how to handle delivery; pods are the easiest, but I
feel that's taking the easy way out."

### The owner's picks (question cards, 8 Dec 2026)

| Question | Options offered | The owner's pick |
| --- | --- | --- |
| Which delivery ways towns offer (each town only what it really has) | Caravan, truck, collect; meet halfway; by air; post, boat, pods | **All of them** |
| How an order is paid | Their choice by trust; always on delivery; always paid ahead | **Their choice by trust**, and: "this offers an excellent opportunity for us to open up some banking/EFT functionality. We could perhaps even study the code of, 'Vanilla Trading Expanded', for ideas" (MD18) |
| Goods lost on the way | Story, not refund; always refunded; always your loss | **Story, not refund**, and: "what's that mod which allows you to, 'Post a wanted notice', at the Comms Console? That might have some ideas/inspiration for us to learn from as well in terms of the trader being ambushed and such" |
| Where it fits | After MD3; before MD3; record only | **After MD3** |

### The owner's second cards (8 Dec 2026)

| Question | Options offered | The owner's pick |
| --- | --- | --- |
| Which ways the first slice builds | Caravan + you collect; caravan, collect and truck; caravan only | **Caravan, collect and truck**. The other ways stay planned, in later slices |
| What delivery costs | By way and distance; a flat share of the goods; no charge, slower | **By way and distance**, shown before ordering |
| How long a town holds goods you collect | 15 days, by trust; 10 days; until collected | **15 days, by trust**: up to 30 for a town that trusts the colony by letter (MA14); missed, the goods go back on sale and a little goodwill is lost |
| Which mod had the wanted notice | RimMarket; another; not sure | **RimMarket** ([study](../archive/vte-banking-study.md#wanted-notices)): inspiration for convoys and ambushes, keeping "lost goods are a story, not a refund" |

### First slice, designed (agent's design from the cards, 8 Dec 2026, for the owner to revise)

**The one idea that holds it together: the goods travel as stock priced for the colony.** The ordered goods leave the town's shop and go
into the courier's stock (their caravan's trader, their truck's driver) or stay held at the town for collection, **at the price agreed when
ordering**. The colony pays the way it always does: **in the game's own trade window**, buying exactly what it ordered at that price. 1b's
price patch already sets one caravan's prices for named goods (`WantedVisit`); MD17 adds the buying direction, so no new payment path, and
the window's figure is what is paid. Payment ahead and credit (by MA14 trust) come later, with MD18 still only an idea.

| Piece | Built on | Notes |
| --- | --- | --- |
| **Ordering** | A new answer on the radio call to a faction (`CallFaction`), and the town's mail page: "Order goods from {TOWN}" | Opens a window of the town's **real stock** as the trade net reads it (`RadioTradeNet`, the game's own stock): goods, count held, unit price, a number box per row (the game's trade widgets), the way, the delivery charge, the total. Each way greyed with its reason where the town lacks it |
| **Price** | The game's rules without the window (`BulkOrders` pattern), plus the charge | **Charge by way and distance [A]**: caravan 2 silver a tile, truck 4 a tile, collect free, each with a 20-silver least. Shown before ordering |
| **Goods set aside** | The settlement's own trade stock | Taken out of their shop into the order (a `ThingOwner` on our order record), so they cannot be sold twice; **put back on sale** if the order ends unpaid |
| **Their caravan** | `RadioTraderOrder` (free) with the order's goods | Calls ahead (1a), can be ambushed (the radio-trader ambush). The goods are added to the caravan's stock on arrival, priced at the order's price for the colony |
| **Their truck** | `TownVehicles` (VR11), FD10's visitor | Only a town that owns a road vehicle. Faster (half the caravan's time [A]), dearer charge. Drives in, parks, the driver trades the goods in the window, then leaves. **Needs the unloading visitor**: the slice's biggest new piece |
| **You collect** | An MA13 promise (new kind, "goods held for you") | Held **15 days, 30 for a town that trusts us (MA14)**. Your caravan at the town buys them in the settlement's own trade window at the order's price. Missed: back on sale, **-2 goodwill [A]** |
| **Lost on the way** | The ambush that already exists | A story, never an automatic refund: the order is marked lost, the town writes what happened, and recovering or resending stays a later slice (FD20/FD21 sites, RimMarket's rescue as study) |

- **Four questions:** lets the player buy what a town sells without going there, choosing speed against charge; stops nothing that exists;
  changes trade into planning which way and when; noticed by the town (stock gone from its shop), its couriers, raiders on the road (the
  ambush), and the colony's trust with that town (holding times).
- **Risk: low** (the player pays only for what arrives, in the window; a missed collection costs 2 goodwill): its own setting, "Order goods
  from towns", **on**.
- **Cost:** nothing per tick. The order window reads one settlement's stock when opened; placing an order moves things once; arrivals reuse
  the trader orders' 250-tick look; held goods are checked by the ledger's hourly look. **Saved:** one order record per order (town, home,
  way, goods held, price per good, charge, due, state) in a game component, removed when bought, collected, lost or put back.
- **What a next game would need:** nothing generic yet; the price-in-the-window idea is RimWorld's own trade window.

### First slice, as built (Radio 0.341.0, 8 Dec 2026)

Rows 2130-2133 of the [test list](../in-game-test-pass.md). Code: `src/PhobosRadio/Services/TownGoods.cs` (the order, its game component and the
trade window's patches) and `src/PhobosRadio/UI/Dialog_PhobosTownGoods.cs` (the window). Setting **Order goods from towns**, on. ChatGPT's
[stock study](../archive/settlement-stock-study.md) shaped the goods' handling; its draft words (A column, mostly) became the window, messages and letter.

| Piece | As built |
| --- | --- |
| **Ordering** | "Order goods from {TOWN}" on a radio call to a faction (the settlement on the line), and "Order goods by radio" on a town's page on the world map: greyed, with its reason, while no home's stations reach that town or nobody sits at a desk there **[agent's choice: by radio, not by letter; ordering by mail from a town beyond reach waits for a later slice]**. The window lists the town's real stock (items; silver and people left out) with the game's count box, the price for one, the two ways (greyed with their reason), the goods total, the charge, the total, and when |
| **Price** | The game's own buying price for each thing, by the town's trader kind and the caller's skill, fixed when ordering. **The charge is shared over the goods' prices by their worth [agent's choice]**: the trade window has no line for a charge, so buying them all pays exactly the total the window showed; buying some pays its share |
| **Goods set aside** | Moved out of the town's shop (its current stock, read first: the study's restock warning) into the order, never merged, each with its price. Unbought, they go back to the shop as it is then; with the town gone, they are gone too |
| **Their caravan** | A free `RadioTraderOrder` with the order's id: calls ahead (1a), can be ambushed (the radio-trader ambush). On arrival the goods go to **its trader's own pack [agent's choice]** (the game lists only pack animals while trading, so a patch adds them to the trade window); a caravan that leaves with goods unbought puts them back on sale at the town |
| **You collect** | The colony's promise in MA13's ledger, "goods held for you", 15 days, 30 at MA14's "trusted" stage. The town's own trade window lists the held goods at the agreed price. Missed: back on sale, -2 goodwill, the promise broken. **Collecting has no charge [agent's reading of the card]**: the 20-silver least applies to deliveries only |
| **Lost on the way** | The goods are destroyed with the caravan; the town's letter (ChatGPT's draft A, naming who attacked, since the ambush is known) replaces the usual ambush letter, and says nothing was paid |
| **The trade window** | Three patches, each returning at once while no order holds goods: the price (in the 1b postfix, buying direction), the rows (an order's goods never share a row, so each keeps its price) and the deal's list (goods held by a caravan's trader or a town). Purchases are counted from the goods themselves, after each row changes hands |
| **Their truck** | **Not built in this slice**: it needs the unloading visitor, the slice's largest piece; the handoff allowed shipping the rest first. It is hidden from the window until it is built (it cannot be ordered at all yet) |

- **Risk, as built: low.** The colony pays only for what it buys; a missed collection costs 2 goodwill and a broken promise.
- **Cost, as built:** nothing per tick. The window reads one town's stock when opened; placing moves things once; arrivals ride the trader
  orders' 250-tick look; once a game hour, each open order looks at its own goods. In the trade window the patches ask one dictionary while
  an order holds goods. Saved: one record per order, in `GameComponent_PhobosTownGoods`.
- **Reach and relays:** ordering by radio uses the same reach as any call to a faction, relays included
  ([radio advice and relays](../radio/radio-advice-and-relays.md#relays)): a town beyond reach is greyed out; the right relay is the answer.

### Their truck, as built (Radio 0.343.0 with Framework 0.553.0, 8 Dec 2026)

Row 2140 of the [test list](../in-game-test-pass.md). The owner's card of 8 Dec 2026: **"Real truck drives in"**, not a driver walking in alone.
Code: `src/PhobosFramework.World/Trade/TownTrucks.cs` (the core's hook), `src/PhobosFramework.Vehicles/Dispatches/TownTruckRuns.cs` (the driving), and
`TownGoods.TruckArrives` in Radio.

| Piece | As built |
| --- | --- |
| **Who offers it** | A town with a land vehicle among those VehicleRaid Framework says it keeps (`TownVehicles.Keeps`, the same seeded roll as its sheet's guess, VR11). Without Vehicle Framework and VehicleRaid, or a town that keeps none, the button is **greyed with its reason**, never hidden |
| **Charge and time** | 4 silver a tile, at least 20 [A]; half a caravan's time [A] (`townGoodsTruckPerTile`, `townGoodsTruckTimeShare`) |
| **On the road** | The same trader order as their caravan (`RadioTraderOrder.truckFrom`): it calls ahead, and can be ambushed. Lost: the town's letter, as a caravan's. Hurt: its driver is cut, and the usual letter says so |
| **Arriving** | It enters at a map edge it can stand on whole, with its faction's crew, and drives to a free spot within 18 cells [A] of where traders wait (`RCellFinder.TryFindRandomSpotJustOutsideColony`). Nowhere to park: it stops where it came in. **Its driver gets out and stands by it, as a trader** selling the order's goods at the agreed price (the town's own trader kind) |
| **Leaving** | Once everything is bought, or after 12 hours [A] (`townGoodsTruckStayHours`), the driver walks back, boards, and it drives off the nearest edge. Unbought goods go back on sale at the town, as a caravan's do |
| **Shot up** | A driver downed, killed or taken: the truck stays where it stood, the town's, a story for the player; the order ends as a caravan's whose trader died |
| **A town that no longer keeps one** | When the truck is due and the town keeps none any more, its caravan comes instead (agent's choice) |

- **Risk: low**, as their caravan: the colony pays only for what it buys. No new setting: it is part of **Order goods from towns**.
- **Cost:** nothing per tick. Each truck on a map is looked at every 250 ticks (`GameComponent_PhobosTownTrucks`); finding where to park is one
  radial search when it arrives. Saved: one record per truck on a map, gone when it leaves.
- **What outside notices:** raiders on the road (the ambush), the colony's people (a vehicle and a trader at the edge of the base), and the
  town, whose goods go back on sale if unbought.
- **What a next game would need:** the core's hook (`TownTrucks`) is game-free in shape: a service that drives in, a sender asked by name
  whether it is still wanted. A next game supplies its own driving.

### #3: rescue on the road (designed 8 Dec 2026, from the owner's card; built: Radio 0.349.0 with Framework 0.555.0, 9 Dec 2026; on by default, the owner's exception)

**The owner's card (8 Dec 2026):** "Window, then site": the town radios that its caravan or truck is under attack, with a stated window; reach it
in time and the goods and people are saved; late, a site with what is left. RimMarket is inspiration only ([study](../archive/vte-banking-study.md#convoys-for-md17)).

| Piece | Built on | Notes |
| --- | --- | --- |
| **The call** | The ambush already rolled when ordering (`RadioDiplomacy.Ambush`): today "lost" (2) ends the order at once | With this setting on, a "lost" roll becomes **an attack in progress** instead, partway along the road (a world tile on the line between town and home [A]). The town radios it to every home whose stations reach it, with **a window of 6 hours [A]**. Heard by nobody: the order is lost, as today |
| **Going to help** | FD21 crash sites (`CrashSite`), FD20's danger on the way | A site on that tile: the courier's people (the order's faction) holding out against the ambushers' faction, the order's **own goods** (the order's things, never a remade list) in the courier's pack or truck. A caravan of the colony's that enters it in the window fights beside them |
| **In time** | The site's map | The ambushers beaten or gone, and a courier left standing: the courier goes on to the colony as ordered, with what survived; the town's goodwill **+5 [A]**, a thanks letter |
| **Late** | The same site | After the window the couriers are gone (dead, or fled home); the site stays **3 days [A]** with what the ambushers left (half the goods [A]) and some of them guarding it. What the colony carries away is its own; nothing is paid, and the order ends |
| **Not gone** | Nothing new | The window passes: the order is lost, as today, and the town's letter says help never came |

- **Four questions:** lets the player save an order and a town's people, at a risk; stops nothing; turns a loss into a choice to go or not;
  noticed by the town (goodwill, its letter), the ambushers' faction (their losses), the storyteller (the fight is the player's choice, never
  an extra raid on the home), and the courier's survivors.
- **Risk: high** (agent's grade). **The owner's exception (9 Dec 2026, relayed by session md18-build): on by default.** In the owner's
  words: "Enable by default, but with the starting wizard we'll design, players will have the explicit option to disable if they so
  choose." So its setting, **"Save ambushed couriers", starts on** despite the high grade; the reason is that the first-load setup
  wizard ([setup wizard](../archive/welcome-kit.md#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026)) will put the choice before every player. The setting's description says plainly
  that colonists sent to help can die.
- **Storyteller:** the ambush is already rolled by the order, not added; the fight happens only where the player sends people. Nothing chosen
  by the storyteller is changed.
- **Cost:** nothing per tick. One order at a time can be under attack per home [A]; the window is checked by the order's hourly look; the
  site is the game's own map, made only when a caravan enters it. Saved: the order's state (under attack, until when, the site).
- **What a next game would need:** nothing generic; it is RimWorld's site and map machinery.

**As built (Radio 0.349.0 with Framework 0.555.0, row 2148):** the design above, on the owner's word of 9 Dec 2026 ("Let's build the
what could come next"). Code: `src/PhobosRadio/Services/TownGoods.cs` (`UnderAttack`, `RoadEnded`), and the place itself, game-free of
who sends what, in Framework's `src/PhobosFramework.World/Trade/RoadAmbushes.cs` (FD21's crash site the pattern). Setting **Save ambushed couriers**, on.
- **When the call comes [agent's choice]:** at the moment the caravan would have arrived, not halfway through its trip; the place is still
  halfway along the world path (`WorldPlaces.FreeMiddle`, moved into the Framework from the Radio's world meetings), and once saved the
  rest of the way takes half the whole trip.
- **Heard by:** the order's own home, when its stations reach the town (the same reach as ordering); not every home.
- **Who attacks:** the faction that overheard the order, where it is hostile to both the colony and the couriers; else another such
  faction; with none, the order is lost as before.
- **The couriers [A]:** 3 for a caravan, 2 for a truck, of the town's faction, holding by the goods; a truck's run has no vehicle on the
  site's map **[agent's choice, simplification]**. The attackers: the game's combat group at **0.6 [A]** of the home's raid points (half of
  that guarding after the window). All authored figures are in the radio rules (`townGoodsRescue*`, `townGoodsLate*`, `townGoods*Couriers`).
- **Saved:** whatever of the goods still lies on the ground goes on with the couriers at its agreed price; what the colony picked up is
  its own. Saving the couriers when nothing was left ends the order with thanks, and any payment ahead comes back.
- **Left before it was over,** or every courier fell: the order is lost; what lies there is the colony's.
- **Not built:** "one order at a time under attack per home" was not needed (each order has its own place).
- **Cost, as built:** nothing per tick; each place looks every 250 ticks at its window (and on its map at who stands); one world path when
  the call is made.

### #4: a market that remembers what you buy (built: Radio 0.345.0 with Framework 0.554.0, 9 Dec 2026)

**The owner's card (8 Dec 2026):** all three: an emptied town says so, its neighbours' prices rise, and a town the colony keeps trading with
becomes a regular. Read [trade price mods](../archive/trade-price-mods.md) first: many mods patch prices; ours is the 1b late postfix.

| Piece | Built on | Notes |
| --- | --- | --- |
| **An emptied town says so** | `RadioTradeNet.ShortOf`, MD17's orders | Goods ordered from a town (by kind of thing) are counted for **15 days [A]**. A town whose orders took most of a good's stock [A: 3/4] says on the trade net it is short of it, until its shop is renewed |
| **Neighbours' prices rise** | The 1b price postfix | Towns within **10 tiles [A]** of a town short of a good sell it **+10% [A]** dearer while it is short; never stacked past +20% [A] |
| **A regular buyer** | MA14 trust, the trader call | A town the colony has ordered from (or sold to by order, MD3) **3 times in 30 days [A]** counts it a regular for 60 days: **5% [A]** off its prices to the colony, and it calls with an offer of what it has newly stocked once a quadrum [A] |

- **Four questions:** lets the player plan around shortages and earn a discount by loyalty; stops nothing (prices only move by a little); changes
  trade into choosing where to buy, and when; noticed by the towns (their trade-net talk), their neighbours (prices), and the colony's standing
  with a regular town.
- **Risk: low** (prices only, by a little, each stated): its own setting, "Markets remember", **on**.
- **Cost:** **once a game day**, one pass over the open counts (a handful of towns at most), on the trade net; nothing per tick. The price
  postfix asks one dictionary, and returns at once while no town is short. Saved: per town, the goods counted and until when; the regulars.
- **What a next game would need:** the counting and the price share are game-free rules (Framework `Rules/`); a next game supplies its shops.


**As built (Radio 0.345.0, rows 2143-2144):** the design above, with the owner's go of 9 Dec 2026 (relayed by session md18-build). Code:
`src/PhobosRadio/Services/MarketMemory.cs`, the sums in Framework's `MarketMemoryRule`. Setting **Markets remember**, on.
- **What counts:** orders from towns (MD17) only, each good against what the shop held before the order **[agent's choice: MD3 and
  ordinary trade later]**. "Short" lasts the 15 remembered days, not until the shop's renewal (the stock is not watched).
- **Where prices move:** in the town's own trade window and the order window (the 1b postfix, buying direction, after every other mod's
  factor), never on an ordered good's agreed price, and **not on that town's caravans** (whose home a caravan trader does not say).
- **The regular's call** waits for a day when a home's stations reach the town; heard, its next is a quadrum later.
- **Cost, as built:** placing an order notes its goods once; once a game day (and once after a load) one pass over the counts and the
  world's towns (only while some town is short); the price patch returns at once while nothing is remembered.
### What it does (agent's outline, for the owner to revise)

- **What can be ordered:** anything in a town's **real trade stock**, as the trade net already reads it (RN26, `RadioTradeNet.cs`: reading
  it makes it, as a visit would). The colony orders from what it **knows** of that stock (the trade net, the market circular MA51, a visit);
  it may be gone by the time the order arrives. Ordered stock is set aside and **leaves their shop**, so it cannot be sold twice.
- **Prices:** the game's own price rules, read without the trade window (`BulkOrders.cs` is the pattern), plus a delivery charge by way and
  distance [A].
- **One goods service** with 1b and MD3: what is wanted, how many, at what price, and now **which way it comes**.
- **Delivery is a dispatch** (`PhobosDispatchDef`, [faction dispatches](../archive/faction-dispatches.md)): one order record, couriers, danger on the
  way (FD20), crash sites (FD21), the storyteller's part (FD23). The ways, each offered only by a town that really has it:

| Way | Who offers it | Notes |
| --- | --- | --- |
| **Their caravan walks in** | Any town | Arrives as a trader asked for does (`RadioTraderOrder`); **calls ahead as the trader call 1a does**; can be ambushed (the radio-trader ambush) |
| **Their truck** | A town that owns one (`TownVehicles`, VR11) | Faster, carries more; the driver unloads, is paid and leaves (FD10's visitor, with unloading) |
| **You collect** | Any town | Held as a promise (MA13) for some days [A]; townsfolk help load (town help by radio); cheapest; the road's risk is yours |
| **Meet halfway** | Any town | A world-map meeting (ML34, `WorldMeetings.cs`), its false letters included |
| **By air** | A town with aircraft or a helicopter | Lands or drops by parachute (FD6 couriers); fast, dear, small loads; weather and a landing spot; can be shot down |
| **By post** | Any town the mail reaches | Small things only, by weight [A]; slow and cheap |
| **By boat** | A coastal town, once harbours are built ([working boats](../boats-and-submarines/working-boats.md)) | Waits on the harbour slice |
| **Drop pods** | Only a faction with the technology (spacer, the Empire) | What a rich high-tech town would really do, priced to match |

- **Payment by trust:** on delivery by default (the courier carries the silver home, and can be robbed of it too); a town that trusts the
  colony (MA14) allows paying ahead or credit. **Lost goods are a story, not a refund**: a crash site or an ambush to reach and recover from;
  the town may resend or refund by its trust and by whose fault it was. Nothing is automatic.
- **Four questions:** lets the player buy what a town sells without going there, choosing speed, price and risk; stops nothing that exists;
  changes trade into planning routes, couriers and trust; noticed by the seller, its couriers, raiders on the road, the storyteller and the
  colony's trust with that town.
- **Risk (graded for the slice when built):** ordering is low; a lost courier's goods are the town's or the colony's by the terms, never a
  person of the player's unless they go to collect or recover.

### Inspiration to study first (other authors' work)

- **Vanilla Trading Expanded**, by **Oskar Potocki and Taranchuk** ([Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2785616901)):
  by its description, a bank (deposits kept out of colony wealth, fees by relations, nothing for allies), loans, contracts posted on an
  "extranet" (offering more makes it likelier someone brings the item), a stock market and changing prices. In the owner's list it is
  **subscribed, off**. **No public source was found** (`source-repos.py`, 8 Dec 2026), so studying it means decompiling its installed 1.6
  assembly into `.local/decompiled/`, never committed, summarised in our own words. Player comments report a contract paid far below its
  promise after the bank's fee, and an infinite-money exploit fixed with a wait between loans: **lessons for MD18**.
- **The "wanted notice" mod is RimMarket** (the owner, 8 Dec 2026, by card). The note below was written before it was confirmed.
- **The "wanted notice" mod was not confirmed then.** The owner remembers posting a wanted notice at the comms console. Candidates from a search on
  8 Dec 2026: **A Petition for Provisions (Continued)** ([Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2444190820);
  by its description, items asked of non-hostile factions at the console, priced up by distance, and trouble if you cannot pay when the
  caravan comes; declares 1.7; not installed), or **Vanilla Trading Expanded's own contracts**. **Ask the owner which it was** before
  studying it.

## MD18: the town credit union (chosen 8 Dec 2026; first slice built)

**Status:** chosen by the owner on 8 Dec 2026 ("I love your ideas"), designed from the cards below. Steps 1, 2 and 4 of the first slice built the same day (Radio 0.342.0, Framework 0.552.0, rows 2134-2137), step 3 on 9 Dec (Radio 0.344.0, rows 2141-2142). Loans (slice D, Radio 0.356.0), debt collectors (Radio 0.359.0) and the VTE tie-in (slice E, Radio 0.363.0, row 2159) followed on 9 Dec. The anchor
`#md18-bank-accounts-and-transfers-idea-8-dec-2026` is kept below for older links.

<a id="md18-bank-accounts-and-transfers-idea-8-dec-2026"></a>

The owner, first (on MD17's payment): "this offers an excellent opportunity for us to open up some banking/EFT functionality". Then: **our own,
not a third party's** ("I want to develop our own, not rely on a third-party solution unless it is perhaps a tie-in of some kind"): Vanilla
Trading Expanded, RimMarket and the like are study only ([VTE study](../archive/vte-banking-study.md)) or an optional tie-in when one is active; never a
dependency, and our accounts never wait on theirs. And: **visually striking like the rest of our UIs, built from our kits** wherever they serve.

### The owner's cards (8 Dec 2026)

| Question | Options offered | The owner's pick |
| --- | --- | --- |
| Where an account lives | A town; a faction (as VTE); both (branches) | **A town**, "maybe like a credit union even?" |
| A town falls (conquered or destroyed) | Part is lost; all lost; moves to the faction | **Part is lost**: the faction's other towns honour part of it, by trust |
| How it looks, where it opens | Its own bottom-bar page; a window from town pages; a station tab | **Its own bottom-bar page**, built from the kit |
| Loans in the first slice | Later slice; first slice; never | **Later slice** |

### The idea: each town's credit union (agent's design, for the owner to revise)

**A credit union belongs to its members** (Australia's customer-owned banks, Great Southern Bank, once Credit Union Australia, among them;
the United States' credit unions): the colony **joins** a town's credit union rather than opening an account with a stranger. That gives the
bank a story that fits our mail: membership is a tie between the colony and the town (MA14), and what the town thinks of its members matters.

| Piece | Design [A: agent's figures and choices] |
| --- | --- |
| **Joining** | At a town that trusts the colony at least "known" by letter (MA14), with a joining share: a small deposit that is the colony's stake, returned on leaving [A: 50 silver]. Asked for by letter or in person |
| **Deposits** | Silver carried to the town by a caravan of the colony's (deposited in its trade window's place, a button on the town), or sent with any courier that visits. Kept out of colony wealth, as stock in a town's shop is [the raid-points question, to check with the code] |
| **Statements by mail** | The colony knows its balance **as of the last statement** (known facts only): a statement letter after every change, and monthly. A late or jammed letter leaves the page showing the old figure, dated |
| **Transfers** | A transfer is a letter (request, commitment, receipt, as this record's steps go): pay a town for an MD17 order ahead, or move silver between two credit unions. Late, lost or jammed as mail is; a lost transfer is resent from the record, never lost silver |
| **Paying MD17 ahead** | MD17's order window gains "Pay from your account": the price is settled by transfer, so the goods come **already paid** and the trade window shows them free to take. Ahead by trust: only a town at "familiar" or closer [A] |
| **Fees, never a tap** | A small fee per transfer by distance [A], a yearly dividend for members **below the vanilla economy's returns** (the balance rule: no loop that makes value from nothing) [A: 2% a year, paid quarterly, from the town's own silver] |
| **A town falls** | **Part is lost** (the owner's card): the faction's other towns honour a share by its trust [A: 50%, 75% if trusted], the rest gone; a town cut off by war only freezes it. Moderate risk: its own setting, **on**, the grade the owner's to confirm |
| **Loans** | A later slice (the owner's card), by trust, with the saved wait between loans enforced in the service (VTE's exploit) |
| **VTE as a tie-in** | When VTE is active, a later choice: our page shows its balance beside ours, never two banks quietly holding one colony's silver. Study only until designed |

### The look: "Ledger", a page on the bottom bar (the owner's card; built from the UI kit)

Every piece below is a part of D'thorga Framework's kit, so it looks like the rest of our pages and costs nothing new to keep:

| Part of the page | Kit piece | What it shows |
| --- | --- | --- |
| The page | `KitMainTab` | A bottom-bar page as the game's Work and Schedule are, with the screen guard |
| Header figures | `KitTiles` | Total held, by town; the dividend due; transfers on their way; each tile's colour from the town's standing |
| Views | `KitViews` strip | Accounts, transfers, statements (loans when built) |
| Each account | `KitRows` + `KitBands` | A row per credit union: its town, membership, balance as last heard and its date; banded columns of what came in and went out |
| Balance over time | `KitTimeStrip` | A strip per account: deposits, transfers and the dividend as spans, the stretch since the last statement drawn faint (not known) |
| Transfers on the globe | `KitGlobe` (arcs, hover cards) | An arc from home to town for each transfer on its way, jammed or lost ones in their colour; a click jumps to the town |
| The town's page | `WITab_PhobosTownRadio` | A "Credit union" line and button beside "Order goods by radio" |
| Icon | `KitIcons` | Its own icon on the bottom bar, generated through the paid-art rules when built |

A picture of the page is drawn by the kit gallery's pictures run when built, for the owner's look before a test.

### Four questions (agent's answers)

- **Lets the player:** keep silver safe from raids and roads, pay towns at a distance, pay MD17 orders ahead, earn a little by belonging.
- **Stops:** nothing that exists; silver at home works as always.
- **Changes:** trade becomes planning where to keep silver; a town's fate becomes the colony's business; letters carry money.
- **Noticed by:** the town (membership, its silver), the faction (honouring a fallen town's share), raiders (a town worth taking holds the
  colony's silver), the mail (statements, jammed transfers), the storyteller only through what wealth it can see.

### Risk and cost (agent's grades)

- **Risk: moderate** (a fallen town takes part of the deposits, warned of by a slow slide of the town's fortunes and its letters): setting
  **"Town credit unions"**, on; the owner to confirm the grade.
- **Cost:** nothing per tick. Balances change on events (a deposit, a letter, a town's fall); the dividend once a quarter; the page draws only
  while open, from saved figures. **Saved:** one small record per membership and per transfer on its way.
- **What a next game would need:** a ledger of accounts, transfers and statements is game-free and belongs in phobos-modkit's or the
  Framework's rules (`Rules/`, with tests); RimWorld's factions, towns, mail and trade window are this game's adapters.

### First slice (agent's default, for the owner to revise)

1. The ledger rule (game-free, tested): accounts, statements known as of a date, transfers by state, the dividend, a fall's share.
2. Membership and deposits at a town, statements by mail, the "Ledger" page (tiles, rows, time strip).
3. Transfers, globe arcs, and paying MD17 orders ahead.
4. A town's fall. Loans and the VTE tie-in stay later slices.

### First slice, as built (8 Dec 2026: steps 1, 2 and 4)

| Piece | As built (agent's choices, for the owner to revise) |
| --- | --- |
| The rule | `LedgerRule` in the Framework's `Rules/`, game-free with tests: the tie to join, the quarter's dividend (rounded down, so never above the rate), a transfer's fee by distance (for step 3), what is free above the share, the part honoured after a fall, whether a figure is behind, whole quarters due (never negative, so a load never pays twice) |
| Joining | At the town's page, "Credit union", with a caravan of the colony's at the town carrying the 50-silver share; the town at "known" or closer (MA14). Joining in person only for now: by letter waits for step 3's transfers |
| Deposits and wealth | **Settled from the design's open question**: silver paid in is destroyed and kept as a figure in the account, and made again when taken out, so it is out of colony wealth (and raid points) by construction. No courier deposits yet |
| Statements | Written after every change and with each dividend; by radio within the hour where `SatelliteMail.RadioWay` finds a way, else by road at the caravan's pace (`TownGoods.TravelTicks`). They arrive as letters in the mailbox from "<town> credit union"; an older statement arriving late tells nothing new. Not yet jammed or lost on the way: they ride a timer, not the mail's carriers |
| Dividend | 2% a year, paid each quadrum (15 days) on the daily look, from nothing for now: **not yet from the town's own silver**, as the design says; a later piece |
| A town's fall | The daily look: a town destroyed or no longer its faction's. Its faction's nearest town, if any and not hostile, takes the honoured part (50%, 75% when the town trusted the colony at the last look) as a new account; the rest is lost; a letter says which. A town cut off by war does not freeze it yet |
| The Ledger | `MainTabWindow_PhobosLedger` (a `KitMainTab`): `KitTiles` (held as last heard, accounts, statements on the way, next dividend), a `KitViews` strip (Accounts; Where it came from), `KitRows` with an edge by trust and a pill, the balance faint and dated when behind, a `KitTimeStrip` of 60 days (each change a mark, the unknown stretch faint), and `KitBands` from paid in, dividends and honoured to each account. Its button's picture is the game's silver until our own icon is drawn |
| Cost | Nothing per tick: one hourly look at statements on their way while any account is open, a daily look for dividends and falls; the page rebuilds its tiles only when the books change. Saved: one record per account with its last 40 entries |

### Step 3, as built (9 Dec 2026)

| Piece | As built (agent's choices, for the owner to revise) |
| --- | --- |
| Paying ahead | MD17's window gains "Pay from your account at <town>", greyed with its reason unless the colony is a member there, the town is at "familiar" or closer (MA14) and the account holds the total above the share. **Only from the account at the ordering town**, so no fee and no letter on the road: paying from another town's account is a transfer first. The total (goods and charge, rounded up) leaves at once; the order is marked paid and its goods cost nothing in the trade window. What is not taken when the order ends, and the whole of a lost order, is paid back at the agreed prices, never above what was paid; to the account at the town, or the faction's next one if it fell, else lost with a letter. Leaving is refused while a paid order is open |
| Transfers | From the Ledger: "Transfer" on an account, a menu of the others, the game's own slider with the fee as it moves. Fee 0.5 silver a tile between the towns, least 5 [A]. Amount and fee leave at once; the amount arrives at a caravan's pace between the towns. An account gone on arrival sends it back; with neither left, it is lost, and a message says so. Not yet jammed or lost on the road: a timer, as statements are |
| Globe arcs | `WorldComponent_PhobosLedgerArcs`: a `KitGlobe` arc per transfer, only while the Ledger is open over the world map; otherwise one check a frame |
| The Ledger | A Transfers view (rows with a time strip of how far each has gone) and tile; the bands gain "Transfers and refunds"; the strip's colours add paid ahead (amber) and transfers (purple) |
| Cost | The hourly look also checks transfers on their way (a handful at most). Saved: one small record per transfer on its way |

### Slice A, as built: calling a colonist to the desk (9 Dec 2026)

The owner's rule of 9 Dec 2026 (`src/PhobosRadio/AGENTS.md`): a feature that needs someone at a radio desk calls the best colonist to one.

| Piece | As built (agent's choices, for the owner to revise) |
| --- | --- |
| The helper | `RadioDeskCall` (radio core), held by the `radio-desk-call` code guard. **Who:** someone already seated at a working desk whose route passes goes first, with no walk; otherwise free colonists (`FreeForCall` to a desk: not drafted, in bed, on a call or in a lord's duty), not downed or in a mental state, the feature's skill first (Social by default), ties to the nearest. **Where:** the nearest working desk the colonist can reach whose route passes `RadioRoutes.AtDesk` for the feature's needs. **Then:** an ordered job, `PhobosRadio_DeskErrand`, whose seated step runs the feature's `DeskErrand` once; the errand is saved with the job |
| Refusals | No working station; nobody free and able (or the first route reason met); out of reach. "Nobody is sitting there" is gone |
| MD17 ordering by radio | The town tab's Order button picks the colonist and desk; the window opens with that colonist's prices. Place sends them, with a message; the goods leave the shop, the market counts the order (MD17 #4) and any pay-ahead is taken only when they sit. Interrupted, a message says nothing was taken. From an open call the negotiator is already on the line, so it is placed at once, as before |
| Other "nobody at the desk" places | `TraderCalls` picks whoever is at a desk to hear a trader's own incoming call: no player action asks anyone, so it stays (the guard's one exception). `RadioWatch`'s pick is the watch itself. No other feature refused for an empty desk |
| Cost | Nothing per tick. One look over the map's free colonists and stations when the tab draws the button and when the player acts; saved, one small errand per colonist on the way |

### Slice B: statements and transfers as real mail (designed and built 9 Dec 2026)

| Piece | As built (agent's choices, for the owner to revise) |
| --- | --- |
| Statements | Written as before, after every change. Each now goes up from the town as a piece of mail of its own kind (`PhobosRadio_BankStatement`, 1 KB), by whatever carries the town's answers to the colony: data radio, wire, satellite or steps across. It can be late, jammed or lost like any letter. **Lost, nothing is resent**: the Ledger's figure stays faint and dated until the next statement comes. Where no carrier reaches the colony at all, it comes by road at a caravan's pace, as before |
| Transfers | The amount and its fee still leave the first account at once. **The instruction is a letter** (`PhobosRadio_BankTransfer`, 0.5 KB) from the colony to the sending town, and the town's receipt comes back with it; only when the receipt is home does the silver set off between the towns, at a caravan's pace as before. **Lost or jammed, the letter is resent from the record** at the next hourly look; with no way to send it, the record waits and tries again each hour. Never lost silver |
| Trust | These two kinds do not bring the town and the colony closer (MA14): a statement follows every change, so it would let deposit-and-withdraw farm trust. A new flag on mail kinds, `bringsCloser` (default on) |
| Not shown among letters to write | Both kinds are sent from the credit union's own code only (`fromItsOwnWindow`), and take no place from a home's few pieces under way (`uncounted`) |
| Cost | Nothing per tick. Each statement or instruction is one more piece in the mail's own hourly work (a handful at most). The hourly look the credit union already makes also checks transfers waiting for a letter (a handful at most). Saved: a flag and a state on each transfer, and the mail pieces the mail already saves |

### Slice C, the owner's cards (9 Dec 2026)

| Question | Options offered | The owner's choice |
| --- | --- | --- |
| Do the colony's deposits add to the town's own silver (the dividend now comes from the town's stock silver, less with a letter when the town is poor)? | No, kept apart (agent's lean: no pumping a town's stock); yes, a share (about a quarter); yes, all of it, a withdrawal taking it back out | **Yes, all of it**: "just like a credit union in real life". Deposits join the town's stock silver and withdrawals take it out |
| A withdrawal larger than the town's silver now? | Pay what it has and owe the rest (agent's lean); refuse with a letter until it holds enough; pay in full regardless | **Pay what it has, owe the rest**: the rest stays in the account to draw later as the town earns, and a letter explains |
| What counts as "cut off by war", freezing the account (no deposits, withdrawals or dividends) rather than the town falling? | Faction hostile to the colony (agent's lean); hostile, or no radio path; hostile, or besieged | **Hostile, besieged, or no radio path**: all three. "Besieged" needs a world-map siege to read (ours or another mod's); until one exists it is the hostile and no-path parts |

### Slice C, as built: the town's own silver and the freeze (Radio 0.348.0, 9 Dec 2026)

| Piece | As built (agent's choices within the owner's cards, for the owner to revise) |
| --- | --- |
| Engine limit | The game destroys and renews a town's whole shop stock, silver too, at each restock. Silver only put into the shop would vanish, and the deposits with it. So each account keeps a **vault**: the town's own silver in its credit union, a saved figure |
| Deposits | The joining share and every deposit go into the vault. **Each day the town puts 10% of the vault [A] into its shop's silver** to trade with, so a big deposit lets it buy more from the colony's caravans; what restocking clears away was the town's, spent |
| Withdrawals | Drawn from the vault, then the shop's own silver things. **Short, it pays what it has, the rest stays in the account** (the owner's card), with a letter. Leaving needs the whole balance, so it is refused, with the figures, while the town cannot pay it all |
| Dividend | Drawn the same way. A poor town pays less, with a letter saying how much was due and how much it paid; the rest is not owed |
| Freeze | `CreditUnion.Frozen`: hostile, or no way for mail between the colony and the town ("no radio path" read as any mail way, since the bank works by letter). No deposits, withdrawals, transfers (either end), payments ahead, leaving or dividends; a frozen quarter's dividend is not paid later. **Besieged waits** for something that marks a town besieged. Worked out at most every 250 ticks, not saved |
| Older saves | An account's vault starts at its balance, as if the deposits had always fed it |
| Not yet built | Joining by letter, deposits by a courier that visits, paying ahead from another town's account: handed on (`.local/handoff/2026-12-09-md18-slice-d-on.md`) |
| Cost | Nothing per tick. Once a day per account: a few silver stacks counted and one added. The freeze answer: at most one way-finding per account every 250 ticks while a window asks |


### The rest of slice C, the owner's cards (9 Dec 2026)

| Question | Options offered | The owner's choice |
| --- | --- | --- |
| Paying an MD17 order ahead from another town's account: the silver travels as a transfer first. How does the order behave meanwhile, and if the transfer comes back? | Goods held till paid: placed and set aside, released when the transfer lands; if it comes back, the order drops to paying on collection, with a letter (agent's lean); paid on promise: marked paid at once, a returned transfer becomes a debt at the ordering town and a little goodwill lost; the order waits, placed only when the transfer lands | **Goods held till paid** |
| Deposits sent with a courier that visits: which visitors, and can the silver be lost? | A member town's own traders (arriving by themselves or called by radio), at a caravan's pace, ambushed now and then (more through hostile ground), a lost deposit lost with a letter (agent's lean); any friendly visitor of the faction, always arriving; the member town's own traders, always arriving | **Its own traders, risky** |
| Should transfers move the towns' own silver (the vaults) too? | Yes, both ends: the paying town's vault pays it out, short paying what it has; the receiving town's vault grows (agent's lean); no, figures only | **Yes, both ends** |
| Joining by letter: how does the 50-silver share get there? (several allowed) | A transfer from another account; with a courier, as courier deposits; owed, at towns "familiar" or closer, taken from the first deposit | **All three** |

### Transfers and the vaults, and the frozen pill, as built (Radio 0.351.0, 9 Dec 2026)

| Piece | As built (agent's choices within the owner's card, for the owner to revise) |
| --- | --- |
| When the silver moves | When the paying town's receipt comes home (slice B), the town draws the amount from its vault, then its shop's silver, as a withdrawal does. **Short, it sends what it has**: the rest goes back into the account (an entry of its own), with a letter. With nothing at all, the transfer ends there and its fee comes back too |
| The fee | Stays with the paying town: it left the balance and is the town's income, so its vault does not move for it |
| Landing | The amount joins the receiving town's vault. A transfer sent back (the receiving account gone) returns to the paying town's vault if it had left it |
| The Ledger | A frozen account's row has an amber (caution) edge and a "frozen" pill whose hover gives `CreditUnion.Frozen`'s reason. Asked each frame the page draws, from the 250-tick cache |
| Cost | Nothing per tick. One draw (a few silver stacks counted) when a receipt comes; the page's frozen question is the cache slice C built |

### Paying ahead from another town's account, as built (Radio 0.353.0, 9 Dec 2026)

| Piece | As built (agent's choices within the owner's card "goods held till paid", for the owner to revise) |
| --- | --- |
| The window | "Pay from your account at <town>" names the chosen account; "Which account" lists every account with its fee, or greyed with its reason. The account at the ordering town is chosen first where there is one, else the first held |
| Rules | The ordering town at "familiar" or closer, as paying ahead from its own account; the paying account not frozen and holding the total and fee above its share |
| The payment | A transfer marked with the order (`orderId`): the total and fee leave the account at once, its letter goes to the paying town, and on the receipt the silver travels at a caravan's pace. It is the ordering town's income, so no vault grows there |
| Meanwhile | The order is placed in a new state, **waiting for payment**: the goods leave the shop into the order and are not sold to anyone, the colony included. Nothing sets off and no collection hold runs |
| Landing | The order goes on as one paid ahead: its caravan or truck sets off, or the hold for collection begins, with its goods free in the trade window |
| Cannot come | **Whole or nothing** [A]: a paying town too poor to send the whole total at once sends nothing; the total and fee go back to the account. The same when the paying town is gone before it acts. The order then goes on unpaid, for the trade window, with a letter saying why. A payment that lands after its order has gone (the town fell, or turned hostile) goes back to the paying account |
| A fault found and fixed | Slice B's transfers between accounts began marked as instructed, so no letter went and they arrived at the next hourly look; they now wait for their letter, as designed |
| Cost | Nothing per tick. The hourly look over open orders gains one check per waiting order (a handful at most). Saved: a figure and a state on the order, an order id on the transfer |

### Joining by letter and deposits with a courier, as built (Radio 0.355.0, 9 Dec 2026)

| Piece | As built (agent's choices within the owner's cards, for the owner to revise) |
| --- | --- |
| Where | The town's credit union window: beside Join (a caravan at the town), **Join by transfer** and **Join on a promise**; and, while one of the town faction's traders visits a home, **Send with their trader** with the amount box |
| By transfer | The share (50) and its fee leave the chosen account, as a transfer whose letter goes to the paying town; the account opens when it lands, the share in its vault. Whole or nothing, as an order's payment: a town too poor sends nothing and the share and fee come back. A second join while one is on its way is refused |
| On a promise | At "familiar" or closer: the account opens at once with a balance of 0 and its share of 50, so nothing is free until 50 is paid in. No new record: the share rule already holds it |
| With their trader | Any spawned trader pawn of the town's faction on a home map [A: the game does not record which town a caravan came from, so the faction's trader carries for that town]. It takes the colony's silver from storage or the home area, and travels at a caravan's pace (`Journey`). A member deposits; not a member, the amount (at least the share) joins. **Risky** (the owner's card): `RadioDiplomacy.Ambush` is rolled at sending, the same roll the radio-called traders face, so more hostile towns hearing the colony means more danger [A: our reading of "more often through hostile ground"]; robbed (the roll's lost case), the silver is gone, with a letter when it would have come |
| Nowhere to leave it | A courier's town gone or hostile on arrival: the silver comes back to the home's trade drop spot, with a message. A transfer for joining whose town is gone goes back to its account |
| Cost | Nothing per tick. The hourly look over transfers covers couriers too (a handful at most). Saved: on the transfer record, the town joined, a courier flag, who robbed it, and the home |

### Slice D: loans, the owner's cards (9 Dec 2026)

| Question | Options offered | The owner's choice |
| --- | --- | --- |
| How big a loan, and from what? | By trust, from the town's vault: about a quarter at "familiar", half at "trusted", never more than it holds (agent's lean); by balance, up to twice it (as VTE's long-term loan); a few fixed sizes unlocked by trust | **By trust, from the vault** |
| What a loan costs, and how it is paid back | A flat fee agreed up front (about 10% for 30 days, 15% for 60), repaid from the account as deposits come (agent's lean); daily interest growing until repaid; a flat fee, repaid by hand only | **Daily interest**, and the owner's direction: "a reasonably realistic economy as part of the living world mechanism we are developing that reacts to events at appropriate scales as they happen. There'll be booms, busts, recessions, perhaps a stock market even [...] all be interconnected [...] several levels deep into each other." Third-party libraries welcome where one serves |
| A loan not repaid by its due day (several allowed) | Frozen and no new loans from that faction (agent's lean); goodwill drops (VTE: -100 at once; lean about -15, then monthly); the town's letters cool a stage (MA14); debt collectors after a long time, through the storyteller's own incident | **All four**, "chosen as appropriate and [reacting] accordingly as measured for the situation at hand, perhaps even by how the economy is even performing currently too" |
| The wait between loans, and a setting | A loan's full term before the next from that faction, even if repaid early, enforced in the service and saved, with a setting "Credit union loans", on (agent's lean); the wait, no setting; one loan at a time only | **The term-length wait, and the setting** |

### Slice D: loans, designed (agent's design from the cards, for the owner to revise)

| Piece | Design [A: agent's figures and choices] |
| --- | --- |
| Who lends | A town where the colony is a member, not frozen, at "familiar" or closer (MA14). One open loan per faction; **the next only once the last loan's term has passed since it was taken**, even if repaid early (VTE's fix, held in the service and saved, never only in a window) |
| How much | Up to the stage's share of the town's **vault** [A: 25% at familiar, 50% at trusted], so a poor town lends little and a deposit-rich one more; paid out of the vault into the account, never made from nothing. A term chosen from 15, 30 or 60 days [A] |
| Interest | **Daily, simple, on what is still owed** [A: simple, not compounding, so the debt reads plainly], at a yearly rate made of a base [A: 12% a year] **times the economy's mood for that town**, a single figure that is 1 until the living economy exists (below). Shown before taking, as a daily figure and as the total if repaid on the due day |
| Paying back | Each day, what the account holds above its share pays the interest first, then the principal [A: automatic, as the agent's lean on the cost card offered; no card answer said by hand only]. A **Repay** button on the Ledger pays more at once from that account. Deposits by any way (caravan, courier, transfer) feed it through the account |
| Missed: measured, not fixed | Overdue, the response grows with **how late, how much is owed against the town's vault, and the economy's mood**, as the owner asked: (1) at once, the account is frozen for taking out and no town of that faction lends; (2) after a week [A], goodwill falls by an amount scaled by the debt's weight (about 5 to 15 [A]) and again each month it stays unpaid; (3) after a month [A], the town's tie by letter (MA14) slips a stage; (4) after four months [A], when the debt is heavy for the town, a **debt collection** becomes possible as the storyteller's own ordinary raid with a reason given to it (never forced or resized: the storyteller rule in `src/AGENTS.md`), the debt cleared by what is taken. Lighter debts in good times stop at the first steps; heavy ones in hard times go further sooner |
| The economy's seam | `LoanRule` (game-free, Framework `Rules/`, tested) takes a **mood** figure for every sum: rate, limit and how fast missed steps come. Until the living economy is designed, mood is 1 everywhere. When it is, booms lower rates and soften steps, busts raise them, and a town's own fortunes (its vault, the market memory of MD17 #4, raids, a fall) feed its mood. Nothing in loans needs rewriting then |
| The Ledger | A Loans view (`KitViews`): each loan's owed figure, daily interest, due date and a `KitTimeStrip` of its term, overdue in the caution colour; Take a loan and Repay on an account's row, each greyed with its reason |
| Setting | **"Credit union loans"**, on (the owner's card). Risk: **moderate** (a missed loan costs goodwill and a town's trust, and may bring collectors), graded by the agent, the owner's card confirming a setting |
| Cost | Nothing per tick. The daily look the accounts already make adds one sum per open loan (a handful at most). Saved: one small record per loan, and one date per faction for the wait |
| What a next game would need | `LoanRule` is game-free; a game supplies its towns, its trust stages, its own goodwill and its storyteller's raid as adapters |

### Slice D: loans, as built (Radio 0.356.0, Framework 0.560.0, 9 Dec 2026)

| Piece | As built (agent's choices within the owner's cards, for the owner to revise) |
| --- | --- |
| The rule | `LoanRule` in the Framework's `Rules/`, with tests: the limit (never more than the vault), daily simple interest carried in fractions, the total due, the wait, a debt's weight, the measured step days and the goodwill lost. Every sum takes the mood, `CreditUnion.Mood`, 1 for now |
| Taking | The Ledger's **Borrow** on an account: a term (15, 30, 60 days), then the game's slider showing the total due. The loan is **credited to the balance**, which is a claim on the town's vault: the vault pays only when the silver is drawn out, as any balance |
| Paying back | **Changed from the design while building**: each day the account pays that day's interest from its free silver, and from the due day all that is owed. A daily repayment of everything would have taken the borrowed silver straight back, since it sits in the same account. **Repay** on the Loans view pays as much as is free at any time. A loan follows its faction: if its town falls, the faction's next account pays it |
| Missed | Overdue: a letter; nothing can be drawn from that faction's accounts (taking out, transfers from them, paying ahead, joining by transfer from them, leaving), and the faction lends no more; paying in still works and repays. Goodwill and the town's tie at the measured days (plain 7 and 30, sooner for heavy debts). **Debt collectors are not built yet**: the design keeps them for a later step, as the storyteller's own raid given a reason |
| The wait | Saved per faction (`CreditUnionLoanWait`): the day the last loan was taken and its term; checked in `LoanRefusal`, never only in a window |
| Setting | **Credit union loans** (`creditUnionLoans`), on |
| Cost | Nothing per tick. Once a day per open loan: a few sums and at most one account change. Saved: one record per loan, one per faction lent by |


### Slice E and debt collectors, the owner's cards (9 Dec 2026)

| Question | Options offered | The owner's choice |
| --- | --- | --- |
| What the Ledger does when Vanilla Trading Expanded is active (subscribed and off in the owner's game: this serves other players) | Show its faction banks' balances, read only (agent's lean); show them, and transfer between a VTE bank and our accounts, each side's fees applied; leave VTE alone | **Show it, and transfer between** |
| How the Ledger's own bottom-bar icon is made | Paid art, a small batch (agent's lean); keep the game's silver picture | **Neither: the owner asked why their own GPU was not offered.** It should have been: `assets/AGENTS.md` sends icons and buttons to the local run, and only what appears in the game world to paid art. The agent followed the handoff's "paid art" without checking the rule. **Corrected: a small local batch (3 or 4, about 10 minutes) on the owner's go, never while a game is open** |
| How debt collectors come, given our rule that never adds or forces a threat | Give a storyteller's own raid by that faction a reason (agent's lean); our own collection visit, non-hostile, asking for the silver, refusing turning them hostile, which adds an event of ours and needs the owner's word and a setting; leave collectors out | **Our own collection visit**: the owner's word for an exception to the storyteller rule (`src/AGENTS.md`) |

### Debt collectors, designed (agent's design from the card, for the owner to revise)

The storyteller rule allows an exception with a strong reason, the owner's word and a setting. **The reason**: a debt the colony chose to take
and chose not to repay is a consequence of the player's own act, not trouble the storyteller paces; **the word**: the card above; **the setting**:
**"Debt collectors"**, on, beside "Credit union loans".

| Piece | Design [A: agent's figures and choices] |
| --- | --- |
| When | A loan overdue past the measured step (plain 120 days [A], sooner for a heavy debt and in hard times, as the other steps) **and** heavy for the town (weight at least half [A]). At most once every 30 days [A]. Only when the faction is not hostile (hostile, the account is frozen already and goodwill does the rest) |
| The visit | A visitor group of the lending faction, the game's own (`VisitorGroup`), sent to the home nearest the town, its size the game's own for a visit. A letter with a choice as they arrive: **Pay** (what is owed, from silver in storage or the home area; short, as much as there is, the rest still owed) or **Refuse** |
| Refused, or the colony cannot pay any | Goodwill falls by a large step [A: 40], which may turn the faction hostile by the game's own rule; then the visitors, now hostile, act as the game makes them. **We never spawn a raid**: the visit is the event of ours, and what follows is the game's own hostility |
| Paid | The loan is settled or reduced; goodwill recovers a little [A: +5]; the steps reset (no further goodwill fall until a new step is due) |
| Cost | Nothing per tick: one check in the loan's daily look. Saved: the day of the last visit on the loan |

**Debt collectors, as built (Radio 0.359.0)**: as designed above. The visit is the game's own `VisitorGroup` for the lending faction; the
question opens as they arrive (`DebtCollectorsDialog`, presentation only). Refusing uses the game's own goodwill change with its hostility
letter. The figures are constants beside the other steps (`CreditUnion.Loans.cs`): 120 plain days, a debt weight of at least half, every 30
days, -40 refused, +5 paid [A].

### Slice E: the VTE tie-in, designed (agent's design from the card, for the owner to revise)

| Piece | Design [A: agent's choices] |
| --- | --- |
| Only when active | `ModsConfig.IsActive` for VTE's package ID. **By name, not a reference**: VTE's `TradingManager`, `Bank` and their members read through one adapter class (`VteBanks`), each lookup held by `check-targets` so an update that renames one is caught, and the tie-in stands down quietly (a message in the log, never an error) if any is missing. No VTE assembly in our build |
| The Ledger | A row per VTE faction bank the colony has: "<faction>'s bank (Vanilla Trading Expanded)", its balance as VTE holds it (live: VTE has no statements by mail), in VTE's own colour band. Never counted in our tiles' totals |
| Transfers between | From the bank's row, or an account's Transfer menu, to the other side. **Each side's own fee** (the owner's card): ours by distance (`FeeFor`, to the nearest town of that faction), VTE's by its goodwill curve (`Bank.Fees`, read from VTE). The silver leaves one side at once and reaches the other by our transfer letter, as transfers do; VTE's balance changes only through its own setter (`DepositAmount`), so its overdue-loan servicing runs as VTE intends |
| Never two banks quietly holding one colony's silver | Each side shows only its own balance; a transfer shows on both, and nothing is mirrored |
| Cost | Nothing per tick. The Ledger reads VTE's balances once when the books change and once a second while open. Saved: the transfer record as ours, with a flag for which end is VTE |

**Slice E, as built (Radio 0.363.0, test row 2159)**: as designed above. `VteBanks` reads VTE by name (each member written out for
check-targets), `CreditUnion.Vte.cs` moves the silver, and the Ledger shows a row per friendly faction's bank. A transfer goes on its way at
once, with no letter, since VTE's bank has no post. Written by an earlier session and finished by another on the owner's word of 9 Dec 2026.

### The Ledger's icon

A small local batch on the owner's go (`assets/AGENTS.md`): two wordings by plain shapes (an open ledger book with a coin; a stack of coins on a
book), two seeds each, a comparison sheet, the owner's pick, exported as the bottom-bar icon in `MainButtonDef` instead of the silver texture.
### A living economy (the owner's direction, 9 Dec 2026): not designed yet

**Designed since, in its own record: [A living economy](../world/living-economy.md)** (9 Dec 2026, EC1 to EC20, design only). Loans meet it through
the mood seam (its EC3), and slice C's "besieged" freeze waits on its EC5. The paragraph below is kept as written that day; on libraries, the
owner's later cards set Math.NET aside, since the economy now runs on honest data rather than random walks.

The owner's answer on interest asks for an economy that reacts to events at their own scale (booms, busts, recessions, perhaps a stock
market), each system feeding the others several levels deep. **It is its own record when designed**, not a part of MD18; loans meet it
only through the mood seam above. The pieces already built that it would grow from: MD17 #4's market memory (towns remember the colony's
buying), the living region's traders on the ground (LR32-LR37), the credit unions' vaults, and towns' falls. On libraries (the owner
asked): **the agent's lean is none for the simulation itself**, since an economy of a few dozen towns is a small set of our own rules,
cheapest written as game-free `Rules/` with tests; **Math.NET Numerics** (MIT) is the one worth asking to add, if the design wants
random walks or mean-reverting prices (an Ornstein-Uhlenbeck process for a town's prices, for example), and it is a question for that
design, not for loans.

The owner's preferences above explain the direction; they do not show what RimWorld players in general prefer. **Tynan Sylvester and
Ludeon Studios** describe RimWorld's story-generating intent on the [official game site](https://rimworldgame.com/); that is a statement of
design intent, not a survey or an endorsement of these proposals. The four other authors and their Workshop pages are named beside MD13 to
MD16; their mods are possible partners, not evidence that any interaction here exists. Our own behaviour is cited through its guides and
records. The original record was written by a Codex session on 8 Dec 2026 and reworked by a Claude session the same evening, after
reading the latest commits, the mail records and code, and the NPC radio record.

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): the patient record (RMD9 to RMD15) is what MD8's referral would send; X3, X8, X9, X16, X19, X47 and X48 meet MD8, MD9, MD2, MD5, MD3/MD17/MD18, MD10 and MD16.

**Linked from [research, letters and payback](research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): MD12 (our circulars and classifieds) and MD7 (bulletins) are taken up as the board (RW29), which the owner chose to have as a tab of the Mail and data window and as a pick printed in the gazette (card `rw-board`, 29 Dec 2026; [built in Signals and Society 0.590.0](research-letters-and-payback.md#rw-s5-the-board-signals-and-society-05900) for the towns' notices, our own not yet); MD10 (survey packages) as a go-and-look ask (RW1); MD14 (lending papers) beside a reprint and the borrowed paper (RW20, RW52). The owner's intent of 8 Dec 2026, that a consequence need not be foreseen, is what the long affairs rest on (RW39; the first three [built in Signals and Society 0.588.0](research-letters-and-payback.md#rw-s4-long-affairs-signals-and-society-05880)).

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (8 Dec 2026):** MD3 (production orders) is built (Radio 0.340.0); MD17 is built in its caravan, collect and truck ways (Radio 0.343.0), with #4 (Radio 0.345.0) and #3 (Radio 0.349.0); MD18 is in progress; the other ideas are records only. Eighteen ideas (MD1-MD18: fourteen between our mods, four with other authors'
mods), each placed beside the mail already built (MA rows) and the NPC radio ideas (NU rows) it meets. The owner chose **MD3, production
orders, as the first mail slice**, after the NPC radio trader call (8 Dec 2026), then **MD17, ordering goods from towns** (outlined with
the owner's picks); neither is designed in detail yet. MD18, bank accounts and transfers, is an idea. No setting is added.

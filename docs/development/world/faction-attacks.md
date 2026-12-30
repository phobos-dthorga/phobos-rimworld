# Factions that plan their attacks: a research record (15 Dec 2026)

**Status (30 Dec 2026):** all eight firm slices are built. **Built:** what factions know, reasons for raids, plans in stages,
towns' motor pools, raids met as columns, the tools, the listening post, and how long a warning lasts (fa-s1 to fa-s6, fa-s9,
fa-s10). **Not built:** attacks of their own choosing (fa-s7) and commanders (fa-s8), both sketches. **Waits on:** the owner's go,
and one recording.

Labels: **[O]** the owner's choice, **[A]** the agent's default or choice, for the owner to revise, **[C]** checked in code today (ours, or
the game's 1.7 build with `scripts/query-code.py`), **[M]** measured in the owner's save, **[S]** a source says so ([sources](#sources)),
**[I]** the agent's inference.

**Every row carries one more mark, in its Rule column**, because the owner asked for both kinds, marked:

| Mark | What it means |
| --- | --- |
| **In** | Inside the storyteller rule. When a threat comes, which kind, who sends it and how large stay the storyteller's. |
| **Ex** | Needs the owner's exception: a strong reason, the owner's word and a setting. The row says all three, and its setting starts **off**. Four have the owner's word to be built (card 2); the others wait for it. |
| **Ask** | The agent could not tell which side of the rule it fell on, so it was a card. Both are answered, and their rows now say how (FA75, FA93). |

## Where it came from

The owner, 15 Dec 2026 [O]: "We really, REALLY, need to work on implementations of NPC factions being more emergent about how they attack
the player themselves, with particular regard to vehicles, whether it's road-vehicles, aircraft, naval vessles, or something else
entirely, and in particular relation to the unique variables and functions provided by our mods. We are feature-rich, but not so much
story-rich. Actually, let's make this a research and record purview."

The owner also asked for the newest code and records to be read first, for what other sessions are doing, and for what is coming soon,
"one of them being our Typhoon-like submarine mod". While the plan was drawn up the owner asked three more things [O]: "Have we looked a
few generations ahead as well?", "Anything from this that would be worthwhile making a kit? Like our UI Kit, Vehicle & Machines Kit,
etc.?", and whether the record should also propose moving existing code onto those kits. Each has a part of its own below.

The same day, to the air zones session [O]: "I'll get another session working on further implementing NPC factions attacking the player
and being more emergent about it."

**The peaceful half**, towns that build, dig and trade of their own accord, is designed in [world industry](world-industry.md) (17 Dec 2026);
it shares this record's plan with a life and can never send a threat.

## Read this first

- **Nothing here is built, and nothing here adds a raid by default.** Every row that would let a faction strike by its own choice is
  marked **Ex** and starts off. With every Ex row off, the storyteller's raids come as often and as large as today.
- **The leading idea in one line: the storyteller keeps the clock; the world casts and stages.** The storyteller still says when, who
  and how large. Our mods say from where, why, with what, by which way in, aiming at what, and what the player could have seen coming.
- **Your own world says where the story is: away from home** [M]. Of 174 hostile towns in the owner's newest save, **one** lies within
  40 tiles of the home; the storyteller's large threats come every 2.6 days (median). The nearest hostile town to your garage outpost,
  your caravan and one relay mast is 14 to 19 tiles. Figures are in [your world, measured](#your-world-measured).
- **You have given them reasons** [M]: the colony took 43 towns and its client 48. Nobody on the other side does anything with that today.
- **Fifteen separate places already keep "who knows what"** [C], each its own way. That is the first thing to gather, and why the
  record proposes two kits ([the knowledge kit](#part-l-the-knowledge-kit-fa96-to-fa104), [the operations kit](#part-m-the-operations-kit-fa105-to-fa112)).
- **Whether another faction's boat fires on yours stays open**, as the owner left it (SB61): "We'll weigh-up the negatives and positives
  as we approach them." This record designs how a hunter thinks up to that point, and names the place firing would go.
- **Claims by air go through one path**, `EnemyClaims` (EB8, built today by the air zones session). Nothing here designs a second.
- **A raid that never happens at home can still be a good story.** A plan found and spoiled is told afterwards as fully as a raid fought.
- **Rim War is the warning** [S]: a mod whose warbands *are* the raids. Its players report "I get raided every single day" on defaults,
  and others almost none. That is what a second clock does, and why this record keeps the storyteller's.
- **One patent is worth knowing about** before "enemies who remember" is built: Warner Bros.' on the Nemesis system
  ([part I](#part-i-enemies-who-remember-fa73-to-fa81)). This is a caution from reading its first claim, never legal advice.

## The four questions, for the whole

| Question | Answer |
| --- | --- |
| **What does it let the player do?** | See an attack coming as a chain of facts, and act on any link: hide what they look for, beat a column on the road, strike the motor pool it gathers at, pay off or frighten its sender, or take away its reason. Afterwards, know why it came |
| **What does it stop?** | Treating every raid as weather. Leaving a far mast, a depot or a client's town with no thought for who can reach it. Taking towns with no answer. (With Ex rows on: leaving convoys, boats and far sites unguarded for good) |
| **How does it change play?** | The world map becomes where attacks are read and broken. Radar, satellites, direction finding and overheard nets gain a second use: finding out what is being got ready. Distance, roads, ports and airfields decide what can come |
| **What outside notices?** | The sender's town (its people, vehicles and savings are really spent), its allies, your clients (who may be the target), other towns' papers, and the commander, who lives to remember it |

## The owner's choices (15 Dec 2026)

Asked by card before the plan was written; every option offered is listed.

| Card | The owner chose | Also offered |
| --- | --- | --- |
| **How far may a faction act on its own?** | **Design both, marked** [O]: every idea is marked as inside the storyteller rule or as needing the owner's exception with its own setting; the owner chooses row by row | Inside the rule only · Their own, away from home · Their own, homes too |
| **Where should the depth go?** (several could be chosen) | **All four** [O]: plans you can find and spoil; enemies who remember; reasons from what you did; the telling afterwards | Each could have been left out |
| **Design how the submarine's hunters think (SB58)?** | **Yes, with fire left open** [O] | Name the hooks only · Leave under water out |

## What is there already

**We already have the parts of an attack. Nobody on the other side uses them as a plan.** Everything in this table is built [C].

| What a planned attack needs | What we hold today | Where |
| --- | --- | --- |
| **Who, and from where** | Every raid has a home town, picked by a seeded pick weighted by people and nearness; "Who may raid" lists them | `WorldMap/RaidHomes.cs`, `RaidReach.cs` (LM1, LM6) |
| **A reason** | Tension with the colony, wrongs done to the colony kept a year (the colony's own wrongs are kept nowhere: FA12), war score by deeds, trust, treaties, whose land a tile is | `WarTensions`, `ColonyWars`, `ColonyHarms`, `Trust`, `Territory` |
| **Means** | A town's people, losses, savings, hardship, radios and vehicles | `TownKinds`, `TownLosses`, `TownSavings`, `LivingEconomy`, `TownRadios`, `TownVehicles` |
| **Vehicles in raids** | VehicleRaid Framework's lists, ours and 19 tied mods'; our own air assault | `Incidents/RaidVehicles.cs`, `Flight/RaiderFlight.cs` (VR1 to VR15) |
| **Their radio net** | A raid's net is its town's kit; jamming holds it up | `Services/RaidNets.cs` (NR1 to NR3, NR5) |
| **Looking first** | A faction sends an aircraft or a satellite to look. The scout only looks | `LivingSky/SkySorties.cs` (RMV9), `Space/WatcherSightings.cs` (RS19 to RS23) |
| **Aiming** | A raid goes for a found jammer, a found radar, or what a satellite pictured | `JammerHunters`, `LordJob_PhobosForJammer`, `WatcherSightings` |
| **Their air defence** | Their sites fire on your aircraft (setting, off), calling on guard first | `Flight/EnemySkies.cs`, `Skies/Skies.cs` (FD24, RD14, RD35) |
| **Bluffing** | An enemy aircraft claims to be a friend; no dice; **a home map only** | `Services/EnemyClaims.cs` (EB1 to EB8) |
| **Traffic** | Road parties, coasters, flights. You may attack them; **they never attack you** | `RoadParties.cs`, `SeaTravellers.cs`, `SkyFlight` |
| **Warning** | Eleven holds in one chain: jammed nets, radar, far radar, overheard nets, allies, towns, word of mouth | `Services/RadioNews.cs:69`, `Incidents/RaidHolds.cs` |
| **Thinning on the way in** | Your batteries lower a held raid's points, or turn it back | `RadarWarning.ShotAtInbound`, `RaidHolds.SetPoints` |
| **Pacing** | The storyteller's own incidents, or a chance times `StoryMercy.Share()` | `Incidents/StoryMercy.cs` (FD23) |

**What the game itself does** [C: `IncidentWorker_Raid.TryResolveRaidArriveMode`, `IncidentWorker_RaidEnemy.ResolveRaidStrategy`,
`PawnsArrivalModeWorker.CanUseWith`]: it picks a raid's strategy, then its way of arriving, each by a weighted draw among the ones whose
worker answers "can be used with this raid". **That answer is a method a mod may write.** So "this town has no aircraft, so this raid
cannot come by air" is said inside the game's own pick, with nothing swapped afterwards. Our air assault already works this way.

## The gaps

- **A faction at war with the colony does nothing with that war** at the colony's own things. It turns hostile, the storyteller's raids
  are scored, and that is all (`ColonyWars.cs`: "Nothing adds, sizes or brings forward a raid"). The living region's beats (LR17 to
  LR19) are designed, not built.
- **A raid's shape comes from dice**, not from what its town has: VehicleRaid Framework's 35%, our fitting-set chance
  (`Rand.Chance(enemyFitSetChance)`), and a town's vehicles guessed from a seeded roll that keeps nothing (`TownVehicles.Guess`) [C].
- **Nothing of another faction's goes after your convoys, boats, parked aircraft, far sites or clients for its own reasons.**
- **Nobody comes by boat**, and "how such a boat decides" is not designed (`strategic-submarine.md`, SB58).
- **Enemy aircraft cannot bomb, strafe or jam**; no raider carries a radio of his own or a shoulder-launched missile (RD12, EW16, NR6:
  all designed, none built).
- **Nobody remembers.** A raider who leaves is the same person only by the game's own number; no record says "this one met us before" [C].
- **Nothing is told afterwards** beyond the game's letter. The gazette takes kinds from anyone, and none of them is "why they came".

## Earlier words this record faces squarely

| Who | The words | What this record does with them |
| --- | --- | --- |
| The owner, 6 Dec 2026 (`src/AGENTS.md`) | "When a threat comes, which kind it is, who sends it and how large it is stay the storyteller's... An exception needs a strong reason, the owner's word and a setting" | The Rule column, on every row |
| The owner's card, 13 Dec 2026, on wars with the colony | "Yes, with a setting, on: from their tension with it, told by radio first, **never adding raids**" | Stands. A war's plans dress the storyteller's raids; the Ex rows are separate choices |
| An agent, `living-region.md` (LR57) | "no raider of ours ever attacks the colony's map or its convoys by itself" | Stands for every In row. The Ex rows are exactly the ones that would change it, and say so |
| An agent, `living-economy.md` | "Hard times do not breed raids here: that would be a second storyteller" | Stands. Hardship may be a raid's *reason* (FA18), never a cause of more raids |
| The owner, on LM8 and LM9 | Set aside, for overriding the storyteller | Not reopened |
| The owner, on the electromagnetic pulse | "I'm more interested in outcomes that disable things temporarily, not destroy what the player has earned over time, irrecoverably." | Every strike on a far site is designed to disable, with repair as the way back ([part E](#part-e-by-road-fa37-to-fa45)) |
| The owner, on the submarine (SB61) | "We can't always be holding their hand" | The harsher rows are offered, each behind its own setting, and not softened away |

**Exceptions the owner has already made, each with a setting**: the dare (a forced raid set off by something the player did), the debt
collectors' visit, and the gazette's "Enemies learn too" (GZ12). **Two more ended on 30 Dec 2026** (Radio 0.616.0, the owner's card
`st-own-act`): a prisoner calling home is now a cause, and mail read by enemies something they know, both for the storyteller's own
raids ([as built](storyteller-timers.md#as-built-what-enemies-know-st-s3-radio-06160)). **What they
share is that the player's own act sets each off.** That is the test this record proposes for every Ex row: an attack of their own
choosing is allowed only where a named deed of the player's is its reason, and the row says which. **The owner agreed, with one
exception** [O, card 3]: factions that live by raiding may also come for a prize they have really seen (FA16).

## Your world, measured

Read from the owner's newest save (PG24: 1,199 days, 402 mods, one home on the coast) on 15 Dec 2026, through the save index, read-only.
The sums were a scratch run kept on K:, outside the repository; [the kits' tool side](#the-tools-that-go-with-the-kits) would make it a
proper report. **Distances are straight lines over the globe, never road distances**, so real reach is shorter than shown.

| What | Figure [M] | What it says |
| --- | --- | --- |
| Towns in the world | 482, of 18 factions; 156 held by an occupier | A world war of ours is running (the Rim Accord against the Red Horizon Bloc, which the colony is in) |
| Hostile towns | 174, of 6 factions; 13 on the coast | Plenty of senders, few of them ports |
| Hostile factions with no town | 10 | These can never have a sender. Their raids stay plain, and say so (FA20) |
| **Hostile towns within reach of the home** | **0 within 20 tiles, 1 within 40 (Red Brook, 27 tiles), 3 within 80** | At home, a plan from honest data would be rare |
| The storyteller's gaps between large threats | Last twelve: 1.0 to 10.5 days; **median 2.6** | The storyteller is far busier than any honest neighbour could be. Its clock must stay |
| Nearest hostile town to each far place | Vehicle caravan 14 · garage outpost 16 · a relay mast 19 · production outpost 20 · farming outpost 20 · five more masts 39 to 55 | **The far places are within reach, and nothing threatens them today** |
| Client towns and their nearest enemy | Barracuda's Stream 14 · Toxo 19 · three more near 40. **Crockett is held by The Cannibal Lineup** | A client is the nearest honest target, and one is already lost |
| Nearest hostile port to the home | 147 tiles | A landing from the sea would be honest and very rare here |
| **Towns taken** | **43 by the colony, 48 by its client**: 24 from The Cannibal Lineup, 22 from the Haaran Empire, 14 each from Esdio and the Western Republic (now townless), 12 from Anlium | The reasons exist, in quantity. Nothing reads them |
| What others have seen | Six factions each hold a satellite picture of the colony, 450 things in all, allies and a neutral among them | Knowledge of you is already kept. It only ever aims a raid on the home |
| Wrongs against others, colony wars | None in the save | Both shipped on 14 Dec 2026; this colony has not yet run with them |

**What the figures decide** [I]: (1) the planner cannot be the clock; (2) the richest ground is far sites, convoys, flights, boats and
clients; (3) reasons should start from towns taken, because the world already holds 91 of them; (4) a design that needs a hostile port
nearby would do nothing in this world, so the sea rows must also work from ships at sea.

## The idea in one picture

**The storyteller keeps the clock; the world casts and stages** [A]. An attack becomes a small saved thing with a life: **a reason**, **a
sender**, **a target**, **means**, **stages** and **a memory**. A faction's side of it (the reason ripening, the looking, the gathering)
runs on the world's own time and adds no threat. The strike waits for the storyteller.

```mermaid
flowchart LR
    R["Reason<br/>a deed of yours they hold against you"] --> S["Sender<br/>a town or ship with the means"]
    S --> L["Look<br/>scout, satellite, listener"]
    L --> G["Gather<br/>trucks, fuel, people, radio traffic"]
    G --> W{"Ripe.<br/>Waits for the storyteller"}
    W -->|"the storyteller sends a raid by this faction"| M["Move<br/>a column, a flight, boats: the raid's hold"]
    W -->|"too long, or the reason or means are gone"| D["Stands down<br/>told afterwards"]
    M --> K["Strike<br/>the storyteller's raid, dressed"]
    K --> H["Go home<br/>survivors carry what they saw"]
    H --> T["The telling<br/>and the commander's memory"]
    L -.->|"you spoil it"| D
    G -.->|"you spoil it"| D
    M -.->|"you beat it on the way"| H
```

**Two clocks, said plainly:**

- **The faction's clock** runs reasons, looking and gathering. Each is a fact you can find. None is a threat.
- **The storyteller's clock** says when a raid comes, from which faction and how large. When it sends a raid by a faction that has a
  ripe plan against that place, **the plan becomes that raid**: its town is the raid's home (in place of today's seeded pick), its means
  decide which of the game's ways of arriving can be used, and what it knows decides what it goes for.
- **No ripe plan: the raid is exactly today's raid.** Nothing is lost by a faction having no plan.
- **Under the Ex rows only**, a ripe plan against something far from home may strike on the faction's own clock, paced by
  `StoryMercy.Share()` as the shared rule for new trouble asks.

Other games arrive at the same split [S]. Left 4 Dead's director gates *whether* a threat may come and never says why
(Booth, Valve). Alien: Isolation keeps two minds apart: "The director always knows where you are, the alien has to figure it out for
itself" (Andy Bray, quoted by Tommy Thompson). Kenshi checks a waiting campaign's cause again at launch and drops it if the cause is
gone (LogoCat's research notes). Starsector's crises each state a cause the player can change (the Starsector wiki).

## Part A: an attack with a life (FA1 to FA9)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA1 | **The plan** | One saved record: reason, sender, target, means, stage, the dates of each stage, what the colony has learned of it, and two slots kept from the start: **a campaign** and **a commander** (both may be empty) | **Lets** an attack be found, followed and told. **Stops** nothing by itself. **Changes** a raid from an event into a thing with a past. **Noticed by** every row below | In | None: a record |
| FA2 | **The ledger** | One list of plans in the Framework, saved with the game. **Far is a ledger, near is a map** [I, after S.T.A.L.K.E.R.'s offline level of detail]: a plan is rows of numbers until it meets something of yours | **Lets** hundreds of towns have plans at no cost per tick. **Changes** nothing the player sees | In | None |
| FA3 | **The plan becomes the raid** | When the storyteller sends a raid by a faction with a ripe plan against that map, the plan's town is the raid's home, its means answer the game's "can this way of arriving be used", and its knowledge aims it. The raid's time, faction, kind and points are untouched | **Lets** a raid come from somewhere for something. **Stops** an air raid from a town with no aircraft. **Changes** which way in the game may draw. **Noticed by** the sender town, whose losses are counted as today (`TownLosses`) | In | Low. One setting for the whole, **on**: "Factions plan their attacks" |
| FA4 | **Stages are facts** | Look, gather, move, strike, go home. Each sets something real in the world for a time: a flight in the sky ledger, a town's fuel bought and radio traffic up, a column on a road. Nothing is drawn or shown unless the colony can see or hear it | **Lets** the warning tools find more than "a raid in 3 hours". **Noticed by** radar, satellites, listeners, allies | In | None |
| FA5 | **A plan can die honestly** | Checked at each stage, and again when the storyteller calls on it: is the reason still held, has the sender still its means, does the target still stand? If not it stands down, and that is told (FA84) | **Lets** peace, a payment or a strike on the motor pool really end a plan. **Stops** a raid arriving for a cause already settled | In | None |
| FA6 | **Size is never ours** | A plan never changes raid points. Means decide the *shape* inside the points the storyteller gave, as VR12's town-sized vehicle budget already does. Losses on the way thin a raid only as today's batteries do | **Stops** this record becoming a balance lever | In | None |
| FA7 | **How many plans** [A, authored] | At most one plan afoot per faction per target, and a small cap for the world (figure to be set from the replay, FA123) | **Stops** the ledger growing with a long game | In | None |
| FA8 | **A plan that waits too long** [A] | A ripe plan the storyteller never calls on stands down after some days; its gathered means go back to the town | **Lets** "they were ready and never came" be a true story | In | None |
| FA9 | **Cost** | Nothing ticks. A plan is looked at when a stage's date comes (one check in the day's pass the wars already make), when the storyteller fires, and when the player meets it. No per-tick, per-pawn or per-tile work | **Noticed by** nobody, which is the point | In | None |

## Part B: reasons from what you did (FA10 to FA20)

**Every plan names its cause, and the cause is something the player did or holds** [A]. A reason is a Def in XML (FA106): it reads facts
we already keep, says how strongly it is felt, how long it lasts, and what kinds of target it wants.

The Border reivers are the pattern [S]: under March law a wronged man had a declared, time-limited right to ride after his goods, the
"hot trod", and anyone he met had to join or be held complicit (Wikipedia, citing J.W. Armstrong; P. Nicholson after the *Leges
Marchiarum*; the two differ on which pursuit carried the six-day limit). **A wrong gives a right of reprisal that runs out.**

| # | Reason | Read from | What it wants | Lets · Stops · Changes · Who notices | Rule |
| --- | --- | --- | --- | --- | --- |
| FA10 | **A cause is always named** | The plan's reason | In every letter, log line and paper, in the world's own words: "for Crockett", "for the convoy at the ford". "No cause we know of" when the colony has not learned it | **Lets** the player answer the cause and not only the raid. **Changes** a raid letter by one line | In |
| FA11 | **A town taken** | `TownOwners`, `TownHolders`, the wars' occupiers | The town back; failing that, whatever now stands nearest it | **Lets** giving a town back end a plan. **Stops** conquest being free: 91 towns in the owner's world [M]. **Noticed by** the town's old owners | In |
| FA12 | **A wrong** | **A ledger that does not exist yet** [C, corrected 15 Dec 2026: this row first named `ColonyHarms`, which keeps wrongs done *to* the colony]. A party robbed or a coaster taken passes through `RoadParties.Attacked` and is kept nowhere. The owner chose "A ledger of their own" ([the cards](#slice-2-in-two-halves-the-owners-cards-15-dec-2026)): who was wronged, what kind, when and where, kept a year | The thing that did it: the vehicle, the battery, the road it happened on | **Lets** a wrong be paid for (FA19). **Stops** robbing the same road for ever | In |
| FA13 | **A war of ours** | `GameComponent_PhobosWars`: a war on the colony (WA7), its score | The war's aims ([part K](#part-k-in-a-war-of-ours-fa89-to-fa95)) | **Changes** a declared war from a label into operations | In |
| FA14 | **Land** | `Territory.HolderAt`: a mast, depot or outpost of yours standing on their land | That thing, gone or paid for | **Lets** rent or a treaty settle it. **Stops** planting masts anywhere for free | In |
| FA15 | **The air** | An air defence zone of yours over their routes (AZ1 to AZ9), their aircraft shot down | The battery or radar that closed the sky | **Lets** a corridor (DP12) end it. **Noticed by** every faction that flies there | In |
| FA16 | **A prize** | What they have really seen of yours ([part C](#part-c-what-they-know-of-you-fa21-to-fa28)): a rich convoy, a full depot. Only for factions that live by raiding (the game's permanent enemies) | The thing seen | **Lets** hiding wealth work, and showing it be bait. **Stops** a prize nobody saw being a target. A great works made out from far is a cause of its own beside it (Framework 0.1034.0, [HM485](../machines-and-chemistry/works-grim-side.md)) | In |
| FA17 | **Your client** | `ClientStateRule`, towns your client took | The client's towns; you as its patron | **Lets** a patron answer for a client. **Changes** what protecting a client means. **Noticed by** the client | In |
| FA18 | **Hunger** | `LivingEconomy.Hardship` of a hostile town | Food and fuel, wherever they know it is kept | **Lets** trade or aid turn an enemy. **Stops** nothing: hardship never adds a raid, it only gives one a reason and an aim | In |
| FA19 | **What ends a reason** | Time (each reason's own shelf life), the thing given back, a payment or apology by radio, a treaty, the sender's ruin | — | **Lets** every reason be answered without a fight. **Noticed by** `Trust`, as a deed | In |
| FA20 | **No reason, or no town** | A hostile faction with nothing against you, or with no town (ten of them in the owner's world [M]) | Nothing: its raids stay plain | **Stops** us inventing grudges. The letter says "no cause we know of" | In |

**Reasons stack, and the strongest names the plan** [A]. A faction never needs more than its strongest reason to plan; the rest are told
in the account afterwards. **No reason is random**, and none is made up to fill a quiet spell.

## Part C: what they know of you (FA21 to FA28)

**A faction can only plan against what it knows of.** This part is [the knowledge kit](#part-l-the-knowledge-kit-fa96-to-fa104) seen
from the player's side. It makes SB52 ("what each faction knows, with its date") general: the same store answers for a boat, a mast,
a convoy's habits and a battery.

History's lesson is that **emissions cut both ways** [S]. U-boats were undone by their own 20-second radio signals: a ground-wave bearing
meant a boat within about 12 to 14 miles (G.B. Mason on HF/DF). Vietnam's air defence radars were hunted because "a radar must emit to
work" (John Correll, *Air & Space Forces Magazine*, on the Wild Weasels). And attackers watch habits: convoys on Route 19 "ran fixed
routes at fixed times" (Richard Killblane, US Army Transportation Branch).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA21 | **One store** | Who knows · about what · since when · how learned · how sure. For any faction about any thing of anyone's | **Lets** every row here ask one question. **Changes** nothing by itself | In | None |
| FA22 | **Ways of learning** | Each a Def with its own shelf life: seen by a scout aircraft (RMV9), pictured from orbit (RS19), heard and fixed by radio (`EmitterHunt`), heard by radar listening (`SkyHeard`), read in opened mail, read in your paper (GZ12), **carried home by a raid's survivors**, **seen by a visitor or trader who stood on your map**, told by an ally of theirs | **Lets** the player close each way: shoot the scout, keep radio silence, search visitors' loyalties, hold prisoners. **Noticed by** the learner | In, each as built today; the two new ways **In** | Low; under the master setting |
| FA23 | **Knowledge ages** | A picture is what stood then, never what stands now (as `WatcherSighting` keeps it today [C]). A raid aimed by an old picture goes for where the thing was | **Lets** moving a battery or a depot beat a plan. **Stops** perfect aim | In | None |
| FA24 | **Unknown is no target** | A mast nobody fixed, a depot nobody saw, a convoy whose road nobody watched: no plan can name it | **Lets** hiding be a defence. **Changes** radio discipline from flavour into safety | In | None |
| FA25 | **Habits are knowledge** | A convoy that runs the same road on the same days, a flight that keeps a timetable, a boat that leaves by the same channel: each seen run adds to "they know when" | **Lets** varying a route matter. **Stops** a milk run being safe for ever | In | None |
| FA26 | **What we know they know** | The colony sees only what it has learned of their knowledge: a scout seen overhead, a fix told by the hunt's own line (as jammers tell today), a prisoner's word, a net overheard, a codebook (CB rows). Shown on the thing's own card: "The Cannibal Lineup has known of this mast since spring" | **Lets** the player judge what is at risk. **Stops** a list of everything they know appearing from nowhere | In | None |
| FA27 | **Knowledge travels** [later, generation 2] | Allies of theirs pass it on, late. A trader sells it. A defector brings it | **Changes** who you let visit | In | — |
| FA28 | **Cost** | Written on events only (a pass, a fix, a visit ending). Read when a plan is made or a raid is aimed. A cap per faction, oldest and stalest dropped first | — | In | None |

## Part D: plans you can find and spoil (FA29 to FA36)

Cynthia Grabo's rule from the CIA's own journal fits a game exactly [S]: the clearest signs of an attack are "the major deployments of
forces and large-scale logistic preparations", begun weeks ahead and almost never fully hidden, while the last steps are concealed, so
the final days often show "an apparent lull" ("Strategic Warning: The Problem of Timing", *Studies in Intelligence*). **Act on the
build-up; never wait for the last sign.** XCOM 2's Long War 2 turns the same thing into play: a mission's clock starts hidden, and how
early your people find it decides how much time you have (UFOpaedia, "Infiltration (LW2)").

**FA29: what each stage gives away, and what breaking it does** [A].

| Stage | What gives it away | What of ours sees it (built today unless said) | What the player can do | What that does |
| --- | --- | --- | --- | --- |
| **Reason** | They say so: an ultimatum (FA67), their paper, an ally's word | Radio, mail, the Diplomacy page | Give back, pay, apologise, make a treaty | The plan stands down (FA5) |
| **Look** | A scout over you; a satellite pass; a stranger who watches | Radar and its tracks, `OrbitWatch`, the scout's own call on guard | Hide or move what matters; challenge the scout; shoot it (a wrong, FA12) | They plan against less, or against stale knowledge (FA23) |
| **Gather** | Vehicles collecting at a town; fuel and food bought there; its radio traffic rising, then a lull | A recon picture read (`ReconPictures`), the town's prices (`LivingEconomy`), `TownRadios` heard, an ally's or a client's word | Strike the motor pool; buy up the fuel; call and bargain or threaten; warn the target; reinforce | Means lost are really lost: the plan shrinks, slips or stands down |
| **Move** | A column on a road, aircraft in the sky, boats at sea, and its net on the air | Radar and far radar, masts, your own aircraft, overheard nets (`RadioOverheardRaiders`), a client town on its way | Meet it on the road; close the road; jam its net (held as today) | What is beaten never arrives, as batteries thin a raid today |
| **Strike** | It is there | The raid's letter, with its cause (FA10) | Fight | Losses are counted against the sender's town (LM3, VR13) |
| **Go home** | Survivors on the road | The same eyes | Pursue; take prisoners; let them go | Survivors carry home what they saw (FA22). A commander remembers ([part I](#part-i-enemies-who-remember-fa73-to-fa81)) |

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA30 | **Move is the raid's hold** | The move stage is the time a raid is already held by the warning chain (radar, overheard nets, allies: up to 24 hours today). In that time the column, flight or boats are a real thing on the world map that the player can meet. A raid nobody holds arrives as today, with no move stage. **Since 22 Dec 2026 a town's pool may hold many more aircraft** (Apache, Alligator, C-130, C-295; Vehicles 0.171.0): this slice sorts a held raid's vehicles by how they travel, aircraft in the flight and only land vehicles in the column [A] | **Lets** a warned player go out to it. **Stops** nothing. **Changes** a warning from a countdown into a place | In | Low |
| FA31 | **Beaten on the way** | What the player destroys of a held raid on the world map does not arrive: the raid's points fall by what was really lost, or it turns back, through the same two calls batteries use today (`RaidHolds.SetPoints`, `Forget`) | **Lets** a forward defence. **Stops** a column being only a picture. **Noticed by** the sender's town | In ("the player's own defences may thin or turn back a raid on its way in") | Low |
| FA32 | **The more you saw, the more you know** | A warning says only what the colony has learned: seen gathering gives the sender and rough size; a net overheard gives the target; a prisoner or a codebook gives the commander and the cause | **Lets** every sensing tool add something of its own. **Stops** a full briefing from one radar blip | In | None |
| FA33 | **False alarms are honest** | A plan seen gathering may still stand down (FA5, FA8). The colony is told it gathered; it is never told it will come | **Stops** a gather being a second raid letter. **Changes** how much a sign is trusted | In | None |
| FA34 | **Asking those who know** | A prisoner from that town, a deserter, a trader who called there, a friendly town within reach of it: each may know a stage. What each knows is what they could have seen | **Lets** prisoners and friends be worth keeping for what they know | In | None |
| FA35 | **Threats we know of** | One list in the world tab and the radio room: each plan the colony has learned of, its stage, what was learned and how. Only what is known | **Lets** the player keep track. **Stops** hunting through letters | In | None |
| FA36 | **Spoiling has a price** | Striking a town's motor pool, shooting a scout, closing a road: each is a deed. It may end one plan and be the reason for the next (FA12) | **Lets** restraint be a choice. **Stops** spoiling being free | In | None |

## What another faction's vehicle can do today

Read in code on 15 Dec 2026 with `scripts/query-code.py` [C], and said in our own words: Vehicle Framework's published source and its
shipped 1.7 build, VehicleRaid Framework's 28 Nov build, VTOL Raids, RimPacts, IRBM, the DMS family, and the game. **None of it was run.**

| What | Who does it today | What is missing |
| --- | --- | --- |
| **Road vehicles fighting on a map** | **VehicleRaid Framework**: a raid's vehicles search and destroy, may hold first and then assault, carry and unload infantry, and leave. Vehicle Framework supplies the duties under it; **its own raider code is compiled out of the shipped build** | A caller that chooses the exact vehicles and the edge. VehicleRaid Framework's own vehicle raid picks its own edge |
| **Aircraft fighting on a map** | VehicleRaid Framework's hover flight; **VTOL Raids** (escort, combat landing, close support; its fixed-wing part flies strafing and bombing runs); DMS Legion's fly-over strikes; ours (the air assault) | Vehicle Framework's own strafing and bombing serve the player only. **Nothing ties an attack to a flight on the world map** |
| **Boats on a map** | **VehicleRaid Framework brings boats in from the sea edge, sails to the shore nearest the enemy and waits while troops land** | Nothing on the world's side: no approach by sea, no chosen coast. The game's one arrival from water is for mechanoids |
| **A vehicle group on the world map** | **Nobody.** Vehicle Framework's caravan and aircraft accept another faction as owner, but the code around them assumes the player, and nothing drives them | Everything: movement, arrival, meeting the player |
| **A strike from off the map** | IRBM (missiles that cross the world map, warned of only if radar sees them); DMS and Fortified (a hostile launch site near a home that fires every day or two); DMS Legion (air strikes with a countdown) | None uses a real vehicle, and each keeps a clock of its own |
| **Vehicles in raids at all** | VehicleRaid Framework adds them after any raid, at a chance: one setting each for raids, settlements, outposts and ambushes, **35% by default**. Which vehicles is data, per faction and raid points | A reason for the roll. VR1 to VR15 already feed it a town's vehicles |

**What that decides** [I]:

- **On a map, everything needed exists**, in mods the owner already runs. This record builds no fighting AI for vehicles.
- **On the world map, nothing exists**, and nothing should be made to: a column, a flight or a flotilla of theirs is **a ledger with a
  picture** (FA39), and becomes real vehicles only when the player meets it, through the same mods as any raid.
- **A landing from the sea needs no new AI** (FA55): the tied mod already beaches boats. What is ours is saying *when a raid may come
  that way*: a sender that is a port.
- **Bombing by their aircraft exists in a mod the owner keeps switched off for study** (VTOL Raids). FA49 would be read against it
  first, and asks nothing of it.
- **RimPacts is the contrast to keep in mind.** In a war with the player it forces the game's own raid on a rolled interval of days,
  at most two at once, with more routes for revenge and notoriety. That is a second clock, and exactly what the owner's card of
  13 Dec 2026 ("never adding raids") turned down for our wars.

## Part E: by road (FA37 to FA45)

Three real patterns sit under this part [S]. **The Toyota War** (1987): Chadian forces in armed pickups beat Libyan armour by speed and
by approaches the defender thought unguarded, and raided an air base 60 miles inside Libya and went home (Wikipedia, citing Kenneth
Pollack's *Arabs at War*; *Time*, 21 Sept 1987). **Vietnam's convoys**: ambushes worked because convoys "ran fixed routes at fixed
times", opened on the escort, and burned the fuel tankers at the head; the answer was gun trucks, standardised at one to ten cargo
trucks, and a reaction force (Richard Killblane, US Army Transportation Branch historian, "Ambush at Ap Nhi"). **The Tanker War**: deniable
harm on a route the escorts must use, undone when a minelayer was caught in the act (the US Navy's Desert Shield history; Wikipedia,
citing David Crist).

**Two exceptions of this kind already exist, each the owner's, each with a setting that is off** [C]: hostile towns cut or tap a power
line near them (RP10; "each hostile town against each stretch", once a day, paced by `StoryMercy`), and a depot is found by hostile
neighbours (`DepotPressures`). **FA41 gives those two a sender, a reason and what the sender knows, in place of "every hostile town,
every day".** It tidies exceptions the owner has made more than it adds one.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA37 | **A town's motor pool is kept** | Today a town's vehicles are a seeded guess that keeps nothing [C: `TownVehicles.Guess`]. They become kept facts: made once by the same seed (so every town starts with what it would have shown), then really lost (VR13), repaired and bought from the town's savings over time. **Gap found 22 Dec 2026** [C: `MotorPools.Fill`]: VehicleRaid's part is rolled **once per town**, so a pool already made never gains a vehicle mod added later, and FA38 then refuses that kind in raids from that town. **Closed in Framework 0.856.0** (card `fa-pool-new-kinds`, owner, 22 Dec 2026: "As replaced, and a slow trade-in"; [as built](#new-kinds-reach-old-towns-as-built-22-dec-2026)) | **Lets** a motor pool be counted in a recon picture and struck. **Stops** a town fielding vehicles it lost last week. **Noticed by** `TownSavings`, the town's defenders (VR12) | In | Low |
| FA38 | **By road only with a road and a pool** | A plan's vehicles come from its sender's pool. A raid from a town with none brings none; a raid that drove far arrives short of fuel, as raid fuel already works (EM5, built). VehicleRaid Framework's own chance stays theirs: where it rolls vehicles in, ours are the town's real ones | **Lets** striking a pool change the next raid. **Stops** trucks from a town of tents | In | Low |
| FA39 | **The column** | The move stage by road: for the hours a raid is held, one hostile party on the road, of the kind road parties already are. It can be seen by your aircraft, masts and friends, overheard on its net, and **met**, as you may already attack road traffic. Met, it is a map with its real vehicles on it. **Land vehicles only** [A]: a pool also holds other mods' aircraft, which `TownTruckRuns.TruckOf` already passes over. A raid with aircraft alone makes no column | **Lets** a forward defence, an ambush of your own, a strike from the air. **Changes** a warning into a place (FA30, FA31) | In | Low |
| FA40 | **Convoys intercepted** | **Inside the rule:** the game's own caravan ambush, which the storyteller sends [C: `IncidentWorker_Ambush_EnemyFaction`], gains a sender in reach of that road, a cause, and that town's vehicles. **Needing the exception:** a column sent for a convoy whose road and days they have learned (FA25), on their own clock | **Lets** escorts, varied routes and air cover matter. **Stops** the same milk run for ever. **Noticed by** the convoy's destination | In, and **Ex** | High; off. **Reason:** a deed on that road, or a prize they saw. **Setting:** "Convoys may be intercepted". **The owner's word:** card 2 |
| FA41 | **Far sites struck, and only disabled** | A plan whose target is a mast, a depot, an outpost or a power line they know of. A mast goes off the air until someone goes and mends it; a depot loses fuel; an outpost stops producing for a time; a line is cut. **Nothing is destroyed for good**, as the owner asked of the pulse | **Lets** guarding, hiding and mending far places be play. **Stops** leaving them for ever. **Noticed by** everything that leans on the site: a relay chain, a client | **Ex** | High, softened; off. **Reason:** land (FA14), a wrong, a war's aim. **Setting:** "Far sites may be struck". **The owner's word:** card 2 |
| FA42 | **A road closed** | A roadblock on a road your convoys use, as a known place: pay, turn back, go round, or clear it. Caught at it, they have wronged *you*, and others hear (`Trust`) | **Lets** clearing a road be a job with a cause. **Stops** nothing until met | **Ex** | Medium; off, with FA41's setting |
| FA43 | **What they take goes home** | Loot leaves with the survivors as a party on the road, and can be followed and taken back before it reaches their town. A stolen vehicle that comes back in a later raid (EM6, on hold) is this row for vehicles | **Lets** a pursuit. **Changes** a theft from a loss into a chase | In | Low |
| FA44 | **Your answers on the road** | What the player already has, given a use: an escort vehicle, a reaction force from the nearest outpost, a client's patrols, aircraft overhead, a jammer on the column's net (which already holds its vehicles back, VR rows) | **Lets** every vehicle fitting that is "for defence" defend something | In | None |
| FA45 | **Never stranded** | A column that cannot afford the fuel to come and go does not set out; one short on the way turns back | **Stops** a faction's vehicles sitting on a road for ever | In | None |

## Part F: by air (FA46 to FA54)

Real parallels [S]. **Hunting air defences**: Wild Weasel crews "went in minutes ahead as bait"; the missile crews answered by shutting
down, moving within six hours, and emitting only at the last moment; in 1982 over the Bekaa Valley drones made the radars switch on,
and all 19 batteries were destroyed in two hours (John Correll and Rebecca Grant, *Air & Space Forces Magazine*). **Raids on parked
aircraft**: at Sidi Haneish 18 jeeps drove 50 miles by night and destroyed or damaged 37 aircraft in about 15 minutes; the withdrawal
was the weak point (Wikipedia, citing Gavin Mortimer). **Fireforce**: an observation post's sighting became helicopters overhead, with
engine noise heard about four minutes out (J.R.T. Wood).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA46 | **By air only from an airfield in range** | Our air assault is one of the game's ways to arrive. It answers "can be used" only when the sender holds aircraft at a site of its own and the target is within their range. Aircraft lost are lost from that site | **Lets** striking an airfield end air raids from it. **Stops** aircraft from nowhere. **Noticed by** the site, `TownLosses` | In | Low |
| FA47 | **A scout leads to something** | A scout's look (RMV9, built: it "only looks") writes what it saw into what its faction knows (FA22). A plan's look stage *is* such a sortie where the sender flies. Turned away or shot down, it brings nothing home; shooting it is a wrong | **Lets** the sky over the colony be guarded for a reason. **Changes** a scout from scenery into the first move | In | Low |
| FA48 | **Every claim through one path** | A scout's or a raid's claim to be a friend is weighed by `EnemyClaims` (EB8, built, home maps only). This record asks for one thing: **a form that takes a tile**, so a claim can be made at a convoy, a far battery or a ship. Agreed by message with the air zones session | **Lets** bluff reach the far places | In | None |
| FA49 | **Enemy air strikes** | An aircraft of the sender's bombs or strafes a known thing. Nothing of ours lets theirs do this today [C], and no record designs their weapons yet; the nearest are a scout's report and an observer correcting artillery (NU01, NU04: designed). VTOL Raids' fixed-wing part flies such runs on a map [C]; the owner keeps it off, for study. Far sites are disabled, never destroyed (FA41). **Their aircraft exist now** (22 Dec 2026): a town's pool may keep an Apache, an Alligator or a Hind, each with a real cruise speed in the Framework's table, so a strike can be flown by a kept aircraft with its flight time worked out | **Lets** air defence away from home matter. **Stops** an undefended far site | **Ex** | High; off. **Reason:** as FA41. **Setting:** "Enemy air strikes". **The owner's word:** card 2 |
| FA50 | **A jammer with a column** [generation 2] | Arms used together: their jammer (EW16, the owner chose "They jam, behind a setting that starts off"; NR11) flies or drives with a plan's move stage | **Changes** a raid's warning: the net you would overhear is the one being covered | In, under EW16's own setting | — |
| FA51 | **The radar first** [generation 2] | A plan against a place whose radar they have fixed (RD17, built, setting off) goes for the radar before the landing follows. Anti-radiation missiles are RD18: ours are built (Framework 0.944.0), theirs are not | **Lets** silence, short bursts and decoys be tactics | In, under RD17's own setting | — |
| FA52 | **Aircraft on the ground** | A plan against aircraft parked away from home, at a strip or an outpost they know of. They are damaged and must be mended; a mended aircraft flies again | **Lets** dispersal, guards and a hangar matter. **Stops** a far strip being free parking | **Ex** | High; off. **Reason:** a wrong done from the air, or a war's aim. **Setting:** "Aircraft on the ground may be raided". **The owner's word:** card 2 |
| FA53 | **A battery under your route** | Their sites already fire on your aircraft (setting, off). A plan adds the reason and the knowledge: a battery is moved under a route you fly by habit (FA25) | **Lets** varying routes and flying low matter. **Stops** a timetable being safe | **Ex**, under the existing "Enemy air defences fire at your aircraft" | High; off (existing) |
| FA54 | **Help that flies in** | When you attack a town or a party of theirs, a neighbour with aircraft in range answers in the time the flight really takes. The same kept aircraft and cruise speeds can answer it: a helicopter in the neighbour's pool, never one from nowhere (22 Dec 2026) | **Lets** speed and a watch on the sky matter in your own raids. **Stops** a slow siege next to an airfield | **Ex** (a threat added to a fight you started) | Medium; off |

## Part G: by sea, and under it (FA55 to FA66)

**The owner's own ground.** During the Confrontation, Indonesian raiders landed by sea and air on the Malay Peninsula in late 1964; the
answer was patrol areas with shore radar, ships running darkened, and every small contact checked (Ross Francis, *Naval Historical
Review*, 2003). HMAS *Vampire* patrolled round the peninsula in 1964 to 1965, and at Tawau in 1966 stood radar watch, directing
interceptions (Wikipedia, citing Shaw's *HMAS Vampire: Last of the Big Guns*; the Navy's own page would not load, so this rests on the
one account). **That is this part in one sentence: a watch that turns a landing into an interception.**

And the warning from Western Australia [S]: HMAS *Sydney* met the raider *Kormoran* posing as a Dutch merchantman, closed to under a
mile before her challenge was answered, and was lost with all 645 hands (Western Australian Museum). **A false identity fails to a
challenge only the real ship can answer, provided it is made from a distance.** That is `EnemyClaims` at sea (FA48).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA55 | **A landing from the sea** | A way to arrive, of the game's own kind, usable only when the sender is a port with boats and the target's shore can be reached by water. The boats beach and are real boats while the raid lasts, as VehicleRaid Framework already brings them in [C]: they can be taken or burnt, and survivors without one leave on foot. `working-boats.md` left "raiders arriving by boat on your map" out; **the owner reopened it** [O, card 7] | **Lets** a shore battery, a harbour boom and a watch to seaward matter. **Stops** a coast being a wall. **Noticed by** the sender's port | In | Low; on. Rare in the owner's world: the nearest hostile port is 147 tiles off [M] |
| FA56 | **Raiders on the lanes** | Designed already as LR57 to LR61 and LR65 (sea raiders, escorts, blockades). This record adds only who they are: a sender with a reason, working from sailings they have learned (FA25) | See those rows | As there | As there |
| FA57 | **Boats and ships attacked at sea** | `working-boats.md`'s armed strangers (its card 14: off, "much later") become a plan like any other, through the one gate (FA110). A stranger's false colours are a claim (FA48) | **Lets** escorts, a challenge from a distance and a radar watch matter | **Ex** | High; off (as chosen there) |
| FA58 | **A harbour watched** | A picket or a fishing boat off your harbour that only looks, as a scout aircraft does. It learns your sailings | **Lets** leaving at night, or by another channel, matter. **Stops** nothing. **Noticed by** your radar | In | Low |

### How a hunter decides (SB58's gap)

`strategic-submarine.md`, SB58: "How such a boat decides... is a design of its own, not yet begun." The owner asked for it here, with
fire left open [O]. The real pattern, from Owen Cote's history of Cold War submarine hunting for the US Naval War College [S]: seabed
arrays gave a "probability area", often large, with frequent false alarms; aircraft then laid buoys in stages, from wide detection to
a bearing to a confirmed place; submarines sometimes held a trail for a target's whole patrol; and contact was lost through quieting,
and often regained by the arrays and aircraft. **Search goes first where geography forces passage, then where a cue points.**

```mermaid
stateDiagram-v2
    [*] --> Patrol: their own water, and the narrows
    Patrol --> Cued: a fact arrives (seen sailing, a signal fixed, a launch, an array)
    Cued --> Search: an area that grows as time passes
    Search --> Contact: the sums say she is heard
    Search --> Patrol: the area outgrows what they can cover
    Contact --> Trail: held from astern
    Contact --> Search: lost
    Trail --> Search: she slows, goes deep, or turns to listen
    Trail --> Report: every watch, by radio
    Report --> Trail
    Trail --> Decide: the faction decides what follows
    Decide --> Trail: shadow on
    Decide --> [*]: fire, left open (SB61)
```

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk |
| --- | --- | --- | --- | --- | --- |
| FA59 | **What a hunter is** | Four kinds, each a row in a ledger with its sensors as SB40's sums: **a seabed array** (fixed, wide, vague), **a patrol aircraft** (fast, short stay, buoys), **a surface group** (slow, staying, loud when it pings), **a hunting submarine** (quiet, able to trail). None is a vehicle anywhere unless the player is on a map with it | **Lets** each be beaten its own way. **Noticed by** her sonar (SB41's one picture of contacts) | In (it only looks) | Medium |
| FA60 | **No cue, no hunt** | A hunt starts from a fact in what that faction knows (FA103): she was seen sailing, her signal was fixed, she launched, an array heard something, a coaster saw her. Without one, hunters only patrol their own water and the narrows she must pass | **Lets** a quiet sailing and radio silence be the whole defence. **Stops** being found by magic | In | — |
| FA61 | **Where it looks** | From the cue, an area that grows with time by the speed she could be making [I, the usual practice; no source opened], cut down by coast, depth and narrows. Whether a hunter in it hears her is SB40's sum: her noise at her speed and depth against that sensor there. **No dice** | **Lets** slow and deep be safe, and fast be found. **Changes** a transit into a choice of speed | In | — |
| FA62 | **Contact, then the trail** | A contact is checked (an array's false alarms are part of the pattern [S]) and then held from astern, where she hears worst. It lasts while her noise is above what the trailer needs at its distance. **Lost** when she slows, goes under a layer, or turns to listen behind her [I, the last not found in a source opened] | **Lets** her break a trail by seamanship. **Stops** a trail being for ever | In | — |
| FA63 | **Regained** | A lost contact becomes a new cue with a fresh, small area. Arrays and aircraft come first, as they did [S]. A hunter's patience is its real endurance: an aircraft's hours, a boat's food | **Lets** outlasting a hunter work | In | — |
| FA64 | **What a hunter tells home** | It reports by radio, so its faction's knowledge of her is fresh. **While they hold her, she deters less** (SB53: deterrence only at sea and unfound). Its reports are emissions too: you may overhear or fix them | **Lets** you know you are held by hearing them say so. **Noticed by** every faction her missiles matter to | In | — |
| FA65 | **Short of firing** | Shadow and report. Go active, which tells her and everyone that she is held. See her out of their water (SB55). Demand she surface, which leads to boarding (SB59). **Whether it ever fires stays open** [O, SB61]: the picture above has one named way out, "the faction decides", and nothing is designed behind it | **Lets** a meeting at sea have outcomes other than a sinking | In, up to that way out | — |
| FA66 | **Cost, and their boats** | A hunt is looked at when something changes (her speed or depth, a hunter arriving, a day passing), never per tick. Their boats run the lite tier. **The same rows hunt an enemy's boat for you**: your arrays, your aircraft, your boat on a trail | — | In | — |

## Part H: something else entirely (FA67 to FA72)

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA67 | **Words first** | Before a plan gathers, its sender may say what it wants, by radio or by mail: the town back, a payment, the mast gone, the sky opened. The answers are the player's: comply, refuse, bargain, stall, or bluff. Starsector's crises are answered the same way: comply, resist, bribe (the Starsector wiki) [S] | **Lets** a plan end before it starts, or be bought time against. **Stops** nothing. **Noticed by** `Trust`: how you answered is a deed | In | None |
| FA68 | **Doors closed** | A faction with a reason and no means to attack does what it can: its towns stop trading with you, its prices rise, it speaks against you to others. Embargo is DY4 and DP11, designed | **Lets** weak enemies still matter | In | Low |
| FA69 | **A price on a head** | A named colonist or vehicle of yours that wronged them is what their next raid comes for: the game's own kidnapping, or the vehicle taken (EM6) | **Lets** a grudge be personal. **Changes** who you send out | In (an aim) | Medium; on |
| FA70 | **Missiles** [generation 5] | Towns hold missiles: the colony knows of seven towns' in the owner's world [M]. A strike from one is the largest step this record names, and **waits for a missile defence of ours** (SB62: none today). Other mods already send such strikes on clocks of their own (IRBM, the DMS family) [C]; a strike of ours would go through the one gate (FA110) and name its cause | — | **Ex** | Extreme; off, and not before SB62 |
| FA71 | **Unmanned eyes** | A drone as a scout (UA20, designed): cheap to lose, and it looks as a scout does | **Lets** shooting a scout carry less weight than shooting a crew | In | Low |
| FA72 | **From orbit, and by gravship** [generation 5] | Their satellites already watch (RS19 to RS23, built). Their gravships (RD34, built as a target for our missile; the owner: "I would like the ability to attack enemy Gravships too") are senders like any other: a holder of means that happens to fly. Who is up there, whose and how big, is the list planned in [Things in orbit](../archive/things-in-orbit.md) (TO1) | — | In as senders; a strike is **Ex** | — |

## Part I: enemies who remember (FA73 to FA81)

Shadow of Mordor's lesson, from Monolith's own talk [S]: players came to "love to hate" a named enemy who came back changed (Chris
Hoge, GDC 2018, as reported by Game Developer). What made it work was small: who won, what scar, what was said. And **showing the
change mattered as much as keeping it**. Kenshi keeps as little: who is dead, alive or jailed (LogoCat).

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA73 | **The commander** | One named person leads a plan. He is a real person of the game's, chosen from the raid's own people the first time (its most senior fighter [A]), and kept in the world afterwards through the game's own list of people it must not forget [C: `WorldPawns.ForcefullyKeptPawns`, read by `WorldPawnGC`]. His identity card is the one every stranger already has (ID1 to ID16) | **Lets** an enemy have a face. **Changes** who you look for in a raid. **Noticed by** his town and faction | In | Low; under the master setting |
| FA74 | **What he remembers** | Small facts, each from something that happened: what killed his people (turrets, mortars, mines, aircraft, a battery), which way in failed, what he saw standing, who wounded him. His scars are the game's own and stay on him [I] | **Lets** the player recognise their own past in him. **Stops** nothing | In | None |
| FA75 | **What he does differently** | His memory aims his next plan (he goes for the mortars that broke him), and picks his target and his road. **Whether it may also weigh the game's own draw of strategy and way in** (he stops walking into the killing ground and brings sappers) is the open question | **Lets** a defence that worked once need changing. **Stops** one perfect killing ground for ever | **In**. Weighing the game's draw was card 4: **the owner chose yes, with a setting, on** [O] | Medium: its own setting, on [O] |
| FA76 | **His standing** | A commander who succeeds gets first call on his town's vehicles and people; one who fails loses it, and after enough failures is replaced, which is told. Standing is counted from real outcomes | **Lets** beating one man again and again break him. **Noticed by** his town | In | None |
| FA77 | **Meeting him** | Taken prisoner, his card says who he is and what he led. He can be ransomed (WB54's way), released (a deed, FA19), questioned for his faction's next plan (FA34), or turned. He may answer a call by radio | **Lets** an enemy become a guest, a hostage or a colonist with a past. **Changes** what a prisoner is worth | In | None |
| FA78 | **He can die** | Death ends his memory. His successor starts with what the faction knows ([part C](#part-c-what-they-know-of-you-fa21-to-fa28)) and none of what he learned. A campaign that loses its commander slips | **Lets** going for the commander be a way to spoil a plan | In | None |
| FA79 | **Your people remember him** | Colonists who fought him, or lost someone to him, carry it as the game's own kind of memory; meeting him again is felt | **Lets** the colony's mood tell the story too. **Noticed by** colonists | In | Low |
| FA80 | **How many** [A, authored] | A small number of commanders kept per faction; a commander dead, replaced or idle for years is let go, and the game may forget him | **Stops** the world filling with kept people | In | None |
| FA81 | **A caution on a patent** | See below | — | — | — |

**The patent, read and said in our own words** [S]. US 10,926,179 B2, "Nemesis characters, nemesis forts, social vendettas and
followers in computer games", Warner Bros. Entertainment Inc., granted 23 Feb 2021, with a listed expiry of 11 Aug 2036
([Google Patents](https://patents.google.com/patent/US10926179B2/en)). Its first claim, as the research read it: the game detects a set
event between the player's character and **one** hostile character, changes the stored parameters of a **second** hostile character
because of it, and shows the player that change. **What this record proposes keeps memory in the same man** (FA74) and in what his
faction knows, and FA76's replacement follows a tally of outcomes. **Before anything like promotion of a second named enemy on the
player's act is built, the owner should take proper advice.** This is a caution from reading one claim through a summarising tool; it is
not legal advice, and the claim's exact wording should be read at the link.

## Part J: the telling afterwards (FA82 to FA88)

Tynan Sylvester, RimWorld's designer, on exactly this [S]: "Anything in the Game Model that doesn't copy into the Player Model is
worthless" ("The Simulation Dream", 2013). The research found the telling to be **the weakest part of every other game read**. It is
also the cheapest part of this record: the facts exist the moment a plan does.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA82 | **The account** | When a plan ends, however it ends, it leaves a short account: cause, sender, commander, each stage with its date, **what the colony saw and when**, what was spoiled, how it ended, what it cost each side. A few kept per faction | **Lets** the player read why, and learn which of their tools gave it away. **Changes** what the history tab is for | In | None |
| FA83 | **The letter says why and from where** | The raid's own letter gains a line or two: "From Red Brook, for Crockett. Led by Varn." Only what the colony has learned; otherwise "no cause we know of" | **Lets** the cause be read at the moment it matters | In | None |
| FA84 | **A plan that never struck is told too** | When the colony knew of a plan that stood down or was spoiled: "The column that gathered at Red Brook has dispersed." Through the notice layer | **Lets** a win without a fight feel like one. **Stops** a spoiled plan vanishing | In | None |
| FA85 | **The gazette** | New story kinds for the colony's paper: an attack beaten, a column broken on the road, a commander taken. Sized by GZ3's measure; GZ8's pride goes to the colonist the story names | **Noticed by** readers, and by towns that take the paper | In | None |
| FA86 | **Their side of it** | Their paper and their radio tell the same account from their side, slanted but from the same facts (GZ30 is this, for good deeds). Heard only where the colony can hear or read it | **Lets** the player hear how it looked to them. **Noticed by** third parties, whose view of you moves (`Trust`). **Built for papers** (Signals and Society 0.617.0): [the towns' own papers](../mail-and-data/colony-gazette.md#the-towns-own-papers-the-owners-answers-and-the-build-gz27-to-gz31-30-dec-2026) tell of the raid they lost, with a point of goodwill in place of `Trust` | In | None |
| FA87 | **Word from the commander** | By radio or by mail where a route exists: a threat before, and after it a taunt, a grudging respect, or an offer. Written from his memory (FA74) | **Lets** an enemy speak. **Stops** nothing | In | None |
| FA88 | **The game's own memory** | The account is also recorded as one of the game's tales, so its art and its people's talk may speak of it [I, to be checked: a tale keeps the people it names in the world, `WorldPawnGC` "InActiveTale" [C]] | **Lets** a sculpture of the day the column burned | In | None |

## Part K: in a war of ours (FA89 to FA95)

Today a faction may declare war on the colony (WA7, built, setting on), told by radio about 15 days ahead. The owner's card of
13 Dec 2026 stands: **"never adding raids"**. This part gives that war a shape without adding one.

| # | Row | What it is | Lets · Stops · Changes · Who notices | Rule | Risk and setting |
| --- | --- | --- | --- | --- | --- |
| FA89 | **A war states its aims** | The declaration by radio says what they want, drawn from their strongest reasons: a town back, a client broken, the sky opened, to be paid | **Lets** the player see how the war could end. **Changes** a declaration from a warning into terms | In | None |
| FA90 | **Aims make a campaign** | The faction's plans against the colony and its clients belong to one campaign (the slot FA1 keeps). The campaign ends when its aims are met, given up, or cannot be afforded; the war's score (WA rows) reads the plans' outcomes | **Lets** peace be reached by meeting or defeating aims. **Noticed by** the war's score | In | None |
| FA91 | **Fronts reach your far places** | Where a war's fronts on land (TE17, designed) run near a mast, a depot or an outpost of yours, plans prefer it | **Lets** the player see which far places a war endangers | In as an aim; a strike there is FA41 (**Ex**) | — |
| FA92 | **Clients as targets** | A client's town is the nearest honest target in the owner's world [M]. A plan against it runs between towns as our wars already do; the client asks for help (DP7, designed), and help given or refused is a deed | **Lets** defending a client be play. **Stops** a client being free land | In (town against town is built: `WarFronts`) | None |
| FA93 | **Clients as a shield** | A column crossing a client's or an ally's land (`Territory`) may be met by that land's own people, thinning it before it reaches you | **Lets** clients and treaties be worth their cost | **In, only where a defence treaty stands** [O, card 5]. Until now only the player's own defences could thin a raid | Low |
| FA94 | **Weariness** | A sender that has spent its people, vehicles and savings plans nothing. A faction with no sender left offers terms by radio | **Lets** attrition win a war honestly. **Noticed by** `TownLosses`, `TownSavings` | In | None |
| FA95 | **Friends of theirs** [generation 4] | Members of their bloc lend means or open a second campaign | — | In | — |

## Part L: the knowledge kit (FA96 to FA104)

**The owner asked** [O]: "Anything from this that would be worthwhile making a kit? Like our UI Kit, Vehicle & Machines Kit, etc.?"
**Yes: two.** This is the first, and it is built before anything else here [A; the owner agreed, card 1], because the counting below shows we already
keep this fifteen separate ways. The lesson is the satellite kit's: gathering it afterwards took fourteen rows (SK1 to SK14) of moving
code while keeping every saved name.

**Counted in the code on 15 Dec 2026** [C] (by reading `src/`; the repeat finder cannot see these, because they repeat an idea and not
lines of code):

| # | Store | Who knows what | How it is learned | How it fades | Setting |
| --- | --- | --- | --- | --- | --- |
| 1 | `EmitterHunt` on each jammer, radar and station | A hostile faction, about one emitter of ours | Hourly, by loudness: a bearing at 6 hours, a fix at 18. No dice | Cools while silent; forgotten after 5 days or when a raid spends it | `jammersCanBeFound` on, `emittersCanBeFound` off |
| 2 | `WatcherSighting` | A faction, about a home: the generators, batteries and turrets it pictured | A daylight satellite pass over open sky. No dice | Replaced by a newer picture; used for 5 days | `betterAimedRaids` on |
| 3 | `MailEyes.reads` (static), and since Radio 0.616.0 a fact by `PhobosRadio_WayReadInMail` for a home | A hostile faction, about a caravan or a home | An opened report on an open hop. **Dice**, for whether somebody listened | On the road after 22 hours; of a home after 20 days, or once a raid's letter has told of it | `enemiesReadMail` off |
| 4 | `SkyHeard` | A faction, about one thing of ours whose radar it heard | The radar listening sum, every 250 ticks. No dice | 6 hours | `carriedRadarHeard` on |
| 5 | `SkyContact` | One enemy site, about one of our aircraft | Coming within its reach | When out of reach | `aircraftShotAt` off |
| 6 | `Trust` | A faction, about the colony's deeds | Where each deed happens | Halves every 2 years | None |
| 7 | `SkyStation.known`, `knownTowns` | The colony, about air defence sites | Seven ways, kept as a word: near, radar, heard, fired, named, fixed | Never, for towns [I] | — |
| 8 | `OrbitWatch.discovered` | The colony, about things in orbit | The surveillance radar sum | Never | Two, both off |
| 9 | `PhobosInboundRaid.identified` | The colony, about a held raid's faction | The watcher's skill, or a claim seen through | With the raid | `radarHoldsRaids` on |
| 10 | `RadarTrack` | The colony, about contacts its radars followed | The radar picture | A day's trail, 15 days' strip | None |
| 11 | `EconomyPlace.heardTo` | The colony, about a town's economy | News, or back-dated to a recon picture | By quadrum | `economyAllKnown` off |
| 12 | `TownRadio.heard`, `told`; town events and outages | The colony, about a town's radio and past | Cards, hearing it on a band | Oldest told events drop | `townRadiosKnown` off |
| 13 | `ReconMark`, recon track sightings (static) | The colony, about a tile, per sense | Reading a picture | Fades from 2 days, gone at 60 | — |
| 14 | `MarketMemory` | A town, about what the colony orders | Each order | 15 days | `marketsRemember` on |
| 15 | `GazetteReader.known` | A town, about the colony's paper | Broadcasts and subscriptions | None | — |

**What the count found, beyond the number** [C]:

- **Five have the same shape**: one knower, one subject, a date, a way it was learned, an end (1, 2, 3, 4, and 7 and 8 as plain flags).
  Store 7 already keeps the way of learning as a word. **That is the kit, waiting.**
- **Six of the stores are static** (among them `MailEyes.reads`, the recon marks and tracks, the jammer hunt's waiting list), and the
  test that checks every field is saved **skips static fields**. So nothing in the gate holds them. A kit with one saved list ends that.
- **The gazette sends nothing to enemies.** GZ12 ("Enemies learn too") is the owner's choice and designed; no code does it.
- **A town's vehicles are a seeded roll that keeps nothing** (`TownVehicles.Guess`). A motor pool cannot be struck, counted or scouted
  until it is a kept fact. [Part E](#part-e-by-road-fa37-to-fa45) needs that first.

| # | Row | What it is | Rule | Risk |
| --- | --- | --- | --- | --- |
| FA96 | **The kit** | One service in the Framework: a game-free rule in `Rules/` with tests, and a world side that holds one saved list. Names are the agent's working names and **promised to nobody yet** | In | None |
| FA97 | **A fact** | Knower (a faction, a town, a site, the colony) · subject (a thing, a world object, a tile, or a kind) · the way · when · how sure · when it ends · a small detail (a list of things pictured, a habit's days). **Kept as plain numbers**, "so a thing or faction gone leaves nothing to resolve", as `SkyHeard` already does [C] | In | None |
| FA98 | **Ways of learning are Defs** | Each in XML: its shelf life, how it fades (a cut-off, a half-life, or stages such as bearing then fix), whether it keeps a picture of what was there, and what it is good for (naming a target, timing it, aiming at it). **A modder adds a spy or a scout as one Def** | In | None |
| FA99 | **Both directions** | The colony is a knower like any other. "What we know of them" and "what they know of us" are the same store asked two ways, so the world kit's and the space kit's "known only" views can read it | In | None |
| FA100 | **What stays outside** | **Sensing stays where it is**: the hunt's trail growing by the hour, the radar sums, the reading of a picture. The kit takes their *results*. A recording stays a recording (radar tracks). Trust stays a weight. The economy's quarters stay the economy's | In | None |
| FA101 | **Asking it** | Does this knower know of this? Since when, how, how sure? Who knows of this thing? What does this knower know of this kind? And a signal when something is learned or forgotten, for notices and for plans | In | None |
| FA102 | **Its code guard** | In the change that gathers it: a new saved list of what somebody knows, outside the kit, fails the gate. Stores not yet moved are listed as exceptions with their reason | In | None |
| FA103 | **For the submarine** | SB52 is this store. A boat seen leaving port, a transmission fixed, a launch: each is a fact with its way and date, and [the hunters](#part-g-by-sea-and-under-it-fa55-to-fa66) start from it | In | None |
| FA104 | **Cost** | Written on events. Read when a plan is made, a raid is aimed or a card is opened. A cap per knower, stalest dropped first. Nothing per tick | In | None |

## Part M: the operations kit (FA105 to FA112)

| # | Row | What it is | Rule | Risk |
| --- | --- | --- | --- | --- |
| FA105 | **The kit** | The plan with a life, for any mod: the ledger (FA2), the planner, and Defs in XML. Shaped as a kit from its first slice; its names promised only after generation 1 has been played | In | None |
| FA106 | **Its Defs** | **Reasons** ([part B](#part-b-reasons-from-what-you-did-fa10-to-fa20)), **means** (on foot, by road, by air, by sea, each saying what a sender must hold and how far it reaches), **stages** (what each sets in the world and what gives it away), **kinds of target**. A modder adds any of these in XML and it joins every plan | In | None |
| FA107 | **The planner's sums are game-free** | Given reasons, knowledge, senders with their means, and reach over road, sea and air, it says which plan a faction makes. In the Framework's `Rules/`, with tests, and **no dice**: ties fall by a seed from the world's own numbers, as the raid's home town does today (`RaidHomeRule`) | In | None |
| FA108 | **A sender is any holder of means; a target is any place** | Two small contracts. A town, a ship, a base and a boat that is only a ledger (SB7) are all senders. A home, an outpost, a mast, a convoy, a vessel and a client's town are all targets | In | None |
| FA109 | **The planner never asks whose the target is** | It plans for any faction against any other. Generation 4 (their wars with each other) is then the same code with more callers | In | None |
| FA110 | **One gate for the strike** | A single place decides who may start a strike: the storyteller (always), or the faction's own clock where an Ex setting allows it for that kind of target. **Every Ex row in this record is one line in that gate**, so the rule is kept in one place and can be read at a glance | In | None |
| FA111 | **Its code guard** | A raid forced by our own code, outside the gate, fails the commit. Four exist and are listed as the exceptions they are [C]: a dare, a crash site, a rogue core, an odd signal. (Opened mail and a prisoner's call ended with Radio 0.616.0) | In | None |
| FA112 | **Two small gathers beside it** | **The chain of raid holds** is eleven calls joined by hand in one prefix (`Services/RadioNews.cs:91`); the move stage would be a twelfth. A short list that holds register with, in the Framework, keeping all seven things the chain does today (below). And **"found by sums"** (SB40), already named as a Framework service: both kits read it, neither owns it | In | None |

**What a registry of holds must keep** [C]: the order; the first hold to take a raid wins; the snapshot of the game's choices and its
putting back (`RaidChoices`); the check for a raid being let go (four holds that are not raids skip it); the mark with its saved home;
the pass-through for a queued firing and for another mod's prefix; and the two calls that thin or turn back a held raid.

**Not kits, and why** [A]:

- **Commanders** belong to **Identity cards**, which already hold every person, strangers too. What is new is one small store of "this
  person met us before" (FA74), kept beside the cards, never a second register of people.
- **The telling** belongs to **the gazette and the notice layer**, which already take kinds from anyone.
- **Ways to arrive** are the game's own Defs, open in XML already.

## Part N: moving existing code onto the kits (FA113 to FA120)

**The owner asked** [O]: "is this plan the place to also propose a migration of existing and appropriate code towards the new kits and
their framework?" **Yes for proposing it; no code moves in this piece of work.** A kit that existing code does not use is only a
sixteenth store beside the fifteen. By the shared one-place rule (`external/phobos-modkit/rules/one-place.md`): a gathered rule gets its
guard in the same change, a drifted copy is the owner's choice and never a silent merge, and an exception is listed, not failed.

| # | Row | What it is |
| --- | --- | --- |
| FA113 | **First movers are the ones attack plans read** [A] | Stores 1, 2 and 4: found emitters, satellite pictures, radars heard. **So the knowledge kit's first slice is a migration**, and the kit is proven by real callers before anything new leans on it |
| FA114 | **The order, as the three frameworks' gather did it (GAT8)** | The game-free sums first, with tests. Then the stores, **one commit each, each changing no behaviour**. Then registration. `perf.py` figures before and after are kept in this record |
| FA115 | **Each difference is kept as that way's own figures** | The hunt's stages (bearing, then fix) and cooling; a picture's "what stood then"; 6 hours for a radar heard; 5 days for a picture. These are deliberate [C] and become each way's Def (FA98). **Nothing is evened out** |
| FA116 | **Saved names stay** | Every class and key a save names is kept, by name, as the satellite kit kept `WorldObject_PhobosSatellite` (SK9). An old store loads its old keys and hands them to the kit. A test of saved keys holds it, as `tests/test_satellite_save_keys.py` does for the watchers today. **The hunt's keys on each jammer, radar and station, and a sighting's inner keys, are pinned by no test today** [C]: pinning them is the first commit |
| FA117 | **The static stores** | The six static stores come under one saved list as they move, which also puts them under the saved-fields test for the first time |
| FA118 | **The dice found on the way** | Listed in [the dice it would replace](#the-dice-it-would-replace). The owner chose which are replaced (card 6); none is changed by the move itself |
| FA119 | **One place a raid is aimed** | Two patches re-aim a raid's people today, ordered by patch priority, the second standing aside when the first has claimed the raid [C: `JammerHunters.AfterRaid`, `WatcherSightings`]. A third aim (a commander's, a reason's) would make that order a puzzle. The operations kit takes aiming as one step with a stated order |
| FA120 | **What does not move** | The colony's own views that a kit already owns (the world kit's marks, the space kit's "known only"); recordings (radar tracks); `Trust`; the economy's history; anything another session has open. **The rest move when next touched**, each listed in the guard until it does |

**Risk, store by store** [A]:

| Store | What a save holds | Risk in moving | Why |
| --- | --- | --- | --- |
| Found emitters (1) | A trail, a hunter and a date on each emitter | **Medium** | Kept on the thing itself, under three sets of keys; unpinned today |
| Satellite pictures (2) | One list, with lists inside | **Low** | One place, already pinned at the outer key |
| Radars heard (4) | Plain numbers, 6 hours long | **Trivial** | Losing it loses 6 hours of an enemy's hearing |
| Opened mail (3) | An intent with a due time, and dice | **Medium**, and a card | It rolls; moving it asks whether it should |
| The colony's own views (7, 8, 11, 12, 13) | What the player has discovered | **High** | Losing it hides what the player found. **These wait, and move only with a card each** |

**The agent's lean, said plainly** [A]: do not migrate everything in one sweep, and do not build generation 1 beside the old stores
either. The first is a large change with no new play in it; the second is how the fifteen stores came to be.

## Slice 1 as built (15 Dec 2026)

**What was built**, in six commits that each changed nothing in play: D'thorga Framework 0.700.0 (the kit, and radars heard on it) and
Signals and Society 0.485.0 (satellite pictures, and found emitters' fixes). What each version delivered is in its changelog; this keeps
what differs from the design, and the choices made on the way.

- **The kit**: `KnowledgeRule` (game-free, with tests) and `GameComponent_PhobosKnowledge` in the core, one saved list of facts as plain
  numbers; ways of learning are `PhobosWayOfLearningDef`s (one in the Framework, two in Signals and Society). Its classes, keys and the
  kinds it saves by name are pinned by `tests/test_knowledge_save_keys.py`, with the three old stores' keys, against a synthetic fixture.
- **Nothing ticks.** A note walks the facts once; an ask by subject uses an index worked out again after a change.
- **Old saves** [A]: each old store still reads its old keys, and hands what it read to the kit the first time the store is asked or
  written, then empties itself. Lazy rather than at load, so it never depends on which loads first (a thing's comp, a world component, a
  game component). Running it twice moves nothing more. A hearing's or a fix's date of learning was never kept, so it counts from the
  hand-over.
- **A picture names its map by the map's unique ID** [A, C]: read in the game's code, it is the number the game's own reference to a map
  is made of (`"Map_" + uniqueID`), so it is exactly as lasting as the reference the old store saved. A map's parent world object (the
  hand-off's lean) was set aside: a pocket map's parent is not an ordinary world object.
- **A picture's things are found again by ID number** among each map's built things, in the order they were pictured, so what is gone
  since drops out, as `Fresh` did. Cost: one look over those lists when a raid of a picturing faction is made.
- **Each way's figures stay where they were** [A], against the hand-off's suggestion of putting them in the Defs: 6 hours for a radar heard
  (`CarriedRadarHearing.HeardHours`), 5 days for a picture (`freshDays`), 5 days for a fix (`jammerFoundKnownDays`). A copy in a Def would be
  a second home for one figure. Each Def says where its figure lives; `lastsHours` is there for a new way with no store of its own.
- **The kit never drops a fix by itself** [A]: when a fix runs out, the hunt also starts its trail again, so the hunt forgets it, as before.
  A destroyed emitter takes its fix with it (each comp's `PostDestroy`; uninstalling one does not). A fix on an emitter whose map was
  abandoned stays, a few numbers.
- **The code guard** `knowledge-kit` (`config/code-guards.json`): a new saved class named for a sighting, a hearing, a hunt or something
  known, outside the kit, fails the gate. Today's six others are listed with why; the twelve stores of part L that have not moved do not
  match it, so they need no exception.
- **Going back to an older build** loses what was handed over: at most six hours of hearing, five days of pictures and fixes. Each
  changelog's save section says so.
- **Not in this slice**: FA26's one visible line ("known to them since spring"), offered to the owner as its own small change; the
  half-lives, stages and signals of FA98 and FA101, until a store needs them.
- **Measured**: not yet. A `perf.py` recording before and after needs the owner's word, and a save first; the figures go here.
- **Test row 2555** asks the owner to load an older save and see that what enemies knew comes through.

## Slice 2, first half, as built (15 Dec 2026)

**What was built**: D'thorga Framework 0.701.0 (the rule, the colony's own wrongs, three reasons, the letter's line and the raids' accounts)
and Signals and Society 0.486.0 (three reasons, and their people shot down as a wrong). What each version delivered is in its changelog;
this keeps what differs from the design, and the choices made on the way.

- **The rule** [A]: `AttackReasonRule`, game-free with its tests. The reason most strongly felt now names the raid; where two are felt alike,
  the one whose matter lies nearest the raid's town; then the oldest; then the first given. **A reason fades in a straight line to half its
  strength by the end of its shelf life**, so a fresh wrong outweighs an old one of the same kind. No dice.
- **Reasons are Defs** (FA106): `PhobosAttackReasonDef` with a worker, in `src/PhobosFramework.World/Operations/`. The Framework has a town taken
  (strength 3, 180 days, the wars' own fade for a town lost), a wrong (2, 60 days) and land (1, while it stands); Signals and Society a war (2.5,
  while fought), your client (1.5, 180 days) and hunger (1, while it lasts). **Every strength is authored** [A], for the replay (FA123) to set.
- **What ends a reason** (FA19) [A]: a town still held by the colony, or by its client, is a standing cause, whatever the shelf life; given back
  to its owner, the cause ends; razed or held by another, it fades from the day it fell. A wrong runs out after its year. A payment or an
  apology by radio is later, with its own row.
- **The colony's own wrongs** (the owner's card, "A ledger of their own"): `PhobosColonyWrong` on `GameComponent_PhobosWars`, saved as
  `PhobosWars_ColonyWrongs`, kept a year, forgotten by the ledger itself so it needs no pass of Signals and Society's. Written where a party
  is attacked (`RoadParties.Attack`), a ship boarded (`SeaMeetings`) and, with Signals and Society, where its air defence shoots raiders down
  on their way in (`RadarWarning.ShotAtInbound`). It books no trust and costs no goodwill.
- **FA15, looked first** [C]: no dated store of their aircraft shot down by the colony exists. `TownLosses.ShotDown` counts those shot down
  as a town's losses, merged with those lost on the ground. So, as the hand-off said, the air joins the new ledger as one more kind
  (`ShotDown`). An air defence zone over their routes (AZ1 to AZ9) is not yet a reason: the zone's resentment is its own (AZ7).
- **Who holds no cause** [O, card 3]: a faction that lives by raiding (the game's permanent enemies) or has no goodwill keeps its letter as it
  was. A raid with no town keeps it too. Every other raid from a town says "They come for ..." or "No cause we know of."
- **How the colony learns a cause** [A, the hand-off's lean]: it always knows its own deeds and public facts; hunger is named only where it has
  heard of that town's economy (`LivingEconomy.Known`). Hiding a cause properly is the knowledge kit's, in the second half.
- **A held raid** [C]: the cause is read when the letter is written, from saved stores, so a raid held back and let go after a save and load
  names the cause the world holds when it comes. No warning names a cause yet, so nothing needs saving with the hold.
- **The account** (FA82's first half): `PhobosRaidAccount` on a new `GameComponent_PhobosOperations`, saved as `PhobosOperations_Accounts`,
  five kept for each faction. Opened by the letter, joined by the raid's groups as they are made, closed when the last group ends: beaten off
  (none left, some lost), left (none lost), or not known. **The words are kept as the letter said them** [A], as the game keeps its letters.
  Room from the first, empty for now: a plan's number, its stages with their ticks, a commander. All keys pinned by
  `tests/test_attack_reason_save_keys.py`.
- **Where it shows** [A]: one line on the town's pane on the world map, its last raid on the colony. More is the owner's: card
  `fa-raid-accounts-window` in `config/decisions.json` (the agent's lean: the colony's wars window's tooltip).
- **No setting** [A]: FA83 is graded "None", as the town's line beside it has none.
- **Cost**: once per raid letter, a look along short lists (the wrongs, the losses, the colony's world objects, its clients); once per group of
  people made or ended on a map, a look along the few accounts. Nothing ticks.
- **Test rows** 2558 to 2561.

## Slice 2, second half, as built (15 Dec 2026)

**What was built**: D'thorga Framework 0.709.0 (a new way of learning, the prize, what the account says they knew) and Signals and Society
0.489.0 (a fix by signal is one the colony is told of). Built by the session "faction attacks overnight slices" while the owner slept.

- **Carried home by a raid's survivors** (FA22's new way) [A]: `CarriedHome`, hooked where `ColonyHarms.Ended` already sees a group end. A group
  sent to attack a home, of a hostile humanlike faction, with people who got away (ever gained less those lost to wounds, death or capture: one
  recruited by the colony counts as getting away, a simplification), notes `PhobosFramework_WayCarriedHome` on the home's map, with the home's
  stored and built wealth as the game counts them then. Sixty days [A], a newer raid's word replacing it. Every raiding faction learns this way,
  not only those with a cause.
- **The prize** (FA16) [O, card 3; figures A]: `PhobosFramework_ReasonPrize`, held only by factions that live by raiding (a new Def field,
  `byRaiders`; `AttackReasons.LivesByRaiding`); every other reason is held only by factions with goodwill, as before. Strength 2, sixty days; its
  share is none below 5000 silver of riches seen, the whole from 40000, in a straight line (`AttackReasonRule.PrizeShare`, with a test). A
  raider's letter gains its line only when it comes for a prize; otherwise it stays as it was, with no "No cause" line.
- **What they knew** (FA82's "what the colony saw and when", FA26) [A]: the account saves, at the letter, up to four facts of the knowledge kit its
  faction held of the colony, newest first, only by ways marked `colonyTold` (carried home; fixed by signal, as the hunt tells it on the
  emitter). Radars heard and pictures from orbit are not told: the colony never learns them. Saved as `PhobosKnewWhat`, `PhobosKnewWays`,
  `PhobosKnewSince`, pinned by `tests/test_attack_reason_save_keys.py`; shown at the end of the town's pane line.
- **FA18's aim** ("food and fuel, wherever they know it is kept") is not built here: aiming is slice 3's one step (FA119), so it goes there.
- **No setting** [A], as the first half.
- **Cost**: once per group of people ended on a map, a few comparisons and the game's own wealth counts; once per raid letter, a walk along the
  faction's facts. Nothing ticks.
- **Test rows** 2569 and 2570.

## Slice 3, first step, as built (15 Dec 2026)

**What was built**: D'thorga Framework 0.710.0, the plan and its ledger, and the plan becoming the raid's home. Built by the session "faction
attacks overnight slices" under the owner's go for the next several slices.

- **The plan** (FA1) [A]: `PhobosAttackPlan` on `GameComponent_PhobosOperations`, saved as `PhobosOperations_Plans` with `PhobosOperations_NextPlan`;
  each key pinned by `tests/test_attack_plan_save_keys.py`. Its target is named the knowledge kit's way (a kind and a number), a map for now, so a
  later target of another kind needs no new field (FA108). A campaign and a commander are kept empty from the start.
- **Stages** [A]: look, gather, ripe, then struck or stood down, as an enum saved by name (`AttackPlanRule`, game-free with tests). **Not yet Defs**
  (FA106 asks for stage Defs): a stage does nothing in the world yet (FA4), so a Def would hold only a duration. The durations are one rules Def,
  `PhobosFramework_AttackPlans`: look 2 days, gather 3 days and 2 more per hundred tiles, ripe 20 days before it stands down (FA8; 40 from Framework 0.804.3, card `fa-s6-figures`), at most 12 plans
  afoot in the world and one per faction (FA7). All authored, for the replay.
- **Who plans** [A]: a humanlike faction hostile to the colony that may hold a cause (goodwill, or living by raiding, as slice 2). Once a day, for
  each without a plan, its town is the raid-home pick for each home in turn (`RaidHomes.Pick`, seeded by the day), and a plan is made against the
  first home it holds a cause against (`AttackReasons.CauseOf` from that town).
- **FA5 at each step**: the faction still hostile, the town still standing and theirs, the target still a home, a cause still held; one gone, the
  plan stands down. Asked again when the storyteller calls on it.
- **The plan becomes the raid** (FA3, its home only): `RaidHomes.For` asks `AttackPlans.CallOn` first. A ripe plan of the raid's faction against
  the raid's map becomes it: its town is the raid's home, and the raid's account keeps the plan's number and stages, so the town's pane says "They
  had planned it since" its first day. **Means deciding the way in** (FA3's second half) waits for slice 4's motor pool; **aiming** (FA119, with
  FA18's aim) waits for its own step. **Since the fault-read of 16 Dec 2026 (D1, D4)**: asking only links the plan to the raid; the plan is
  struck when the raid really comes (`TryGenerateRaidInfo`, through `RaidHomes.Landed`), so a look ahead that asks for a raid's home and then puts
  the raid back as it came (`RaidChoices.PutBack`) leaves the plan ripe and forgets the link. A link is used only for a raid of the plan's own
  faction and home. A held raid's record saves the plan's number and links it again when it is let go, so a save and load keeps it; while a held
  raid names a plan, no other raid takes it and it does not stand down.
- **The day's pass** [A]: `GameComponent_PhobosOperations.GameComponentTick` compares the tick once each tick and runs the pass once a day. It is the
  first thing in this record that ticks at all; a cheap comparison, to be measured with the slice's recording.
- **Nothing is shown of a plan yet**: what the colony can learn of one (FA32), the list of threats (FA35), spoiling it (FA29) and the telling of a
  plan that stood down (FA84) are later steps.
- **Setting** [A, by the record's risk table]: **Enemies plan their raids** (working label "Factions plan their attacks"), on.
- **Test rows** 2571 and 2572.

## Slice 3, steps 2 to 5, as built (15 Dec 2026)

**What was built**: D'thorga Framework 0.714.0 and Signals and Society 0.492.0, as one change (the steps share their files). Built by the session
"faction attacks slice 3" under the owner's go of 15 Dec 2026.

- **The colony learns of a plan** (step 2; FA32, FA33, FA26) [A]: a plan is a subject of the knowledge kit (`SubjectKind.Plan`, by its number,
  appended to the saved enum), the colony its knower (`PlanKnowledge`). A fact's detail holds what it told (`PlanTold`: sender, target, cause) and
  the stage seen. Three ways, Signals and Society's (`PlanSigns`): **a recon picture** of the town taken while it gathered (what stood then, by
  `AttackPlanRule.StageAt` over the plan's stage history), **the town's net heard busy** (once a day while it gathers, through the one link
  budget, with someone listening; only factions that keep radios), and **a raid's net overheard** on its way in (which names the home). The
  first two tell who and where (since Radio 0.610.0 the town's net tells only once its calls were counted as unusual, [the intercept desk](../signals-and-defence/signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026)); the third adds the target. **The rough size** FA32 names for a gather is not told: a plan holds no means until
  slice 4's motor pool, so there is nothing honest to say. A gathering seen is a quiet notice (`PhobosOperations_PlanLearned`, a sender on the
  mailbox's Senders page), never a raid letter, and says it may come to nothing (FA33).
- **FA84** [A]: a plan the colony knew of that stands down is told once (`PhobosOperations_PlanEnded`). The colony is told at once, a
  simplification: it would really learn of it at its next look.
- **Threats we know of** (step 3; FA35) [O, card `fa-threats-list`: "The colony's wars window"]: below the factions in Your colony's wars, one row
  per plan the colony learned of: the faction, the stage it last saw (or that it came, or dispersed) and where, how long ago, the home it goes
  for and the cause where told; the tooltip lists each way it learned. Clicking shows the town. **The raids' accounts** [O, card
  `fa-raid-accounts-window`: "In the colony's wars window"]: each faction's tooltip there lists its last raids on the colony (`RaidAccounts.Of`,
  `Line`, the same words as the town's pane). Limits [A]: the window lists only factions that could make peace (not those that live by
  raiding), so their raids show on their towns' panes only; their plans do show under the threats. The window is greyed while the old treaties
  keep the world's wars, and the list with it.
- **One aiming step** (step 4; FA119) [A]: `RaidAims` in Signals and Society asks the jammer hunt, then the satellite's picture, in that order,
  from one letter postfix and one postfix on the raid's execution, in place of four patches ordered by Harmony priority. Nothing changes in play.
  The code guard `raid-aims` refuses a new patch of the raid's execution by name elsewhere. **FA18's aim: owner's choice, card `fa-plan-aim`, 15 Dec
  2026: "Go for the stores, then assault"** (built since: [FA18's aim, as built](#fa18s-aim-as-built-15-dec-2026)). A planned raid's raiders make first for the stores their people saw (food and
  fuel when it comes from hunger; the richest stores for a prize), as raiders go for a fixed jammer today, then go on with their assault.
  It is the third aim in `RaidAims`, after the jammer hunt and the satellite's picture. It needs survivors to remember where they saw the
  stores, not only how rich the home was, from the next raid on; a save from before holds no such places, so the first raid after it aims
  at nothing new. The storyteller still picks the raid, its size and its time.
- **Spoiling a plan, until slice 4** (step 5; FA29, FA36) [A, the hand-off's interim]: when the colony's people come to a hostile town (its map
  is made, `WorldObjectComp_PhobosRaidAccounts.PostMapGenerate`, no Harmony), every plan afoot from it stands down, told if known, and the attack
  is a wrong in the ledger of the colony's wrongs (`TownAttacked`, appended), so it may be the cause of their next plan (FA12). Means lost
  shrinking or slowing a plan waits for slice 4's motor pool.
- **The listening post at a repeater mast** (RC11 of [rtg-carried.md](../archive/rtg-carried.md)) was left out of slice 3: it is a reader of the same stages
  (`PlanKnowledge.DayLooked`, the hook the town's net uses), but needed a fitting at the mast, its picture and its draw, a piece of work of its own.
  **Since 19 Dec 2026 it is not part of slice 3** (the owner's yes, as its own session): it is slice `fa-s9`, after slice 3, built on 23 Dec 2026 in Signals and Society 0.545.0
  ([the order of slices](#the-order-of-slices-for-generation-1)).
- **No setting** is new: all of it sits under **Enemies plan their raids**, except the wrong kept for a town attacked, which, as the other
  wrongs, needs none.
- **Cost**: nothing per tick. Once a day, for each plan gathering by a faction with radios, one link budget per station of the colony's; once per
  picture read, a walk along the few plans; once per town's map made, the same; the window reads its rows when opened.
- **Test rows** 2575 to 2580.


## FA18's aim, as built (15 Dec 2026)

**What was built**: D'thorga Framework 0.716.0 (survivors remember where the stores are) and Signals and Society 0.494.0 (the third aim),
by the session "faction attacks slice 3", on the owner's card `fa-plan-aim` [O]: "Go for the stores, then assault".

- **What survivors remember** [A]: when a raid's lord ends with survivors home, the fact "carried home by a raid's survivors" now holds, after
  the two figures it always held (stored and built wealth), up to four places: the two stockpiles richest in food and fuel, and the two
  richest stockpiles not already listed, the richest of all marked so. Food is what people can eat; fuel is wood and chemfuel. A place is a
  stockpile's middle cell. The rule is game-free (`StorePlaceRule`, with its tests); `CarriedHome.Stores` reads it back.
- **The aim** [A]: the third aim in `RaidAims`, after the jammer hunt and the satellite's picture, and only when neither claimed the raid. A raid
  that is a plan's, from hunger (FA18), aims at the first remembered place with food or fuel; one for a prize (FA16), at the richest place, else
  any rich one. The raid letter gains one line saying so. The assault lords that arrive are swapped for `LordJob_PhobosForStores`: travel to the
  place, then the ordinary assault as a subgraph. Fired on, they fight at once; after two hours on the way [A], they assault anyway.
- **What it does not change**: the storyteller still picks the raid, its size and its time; a raid with no plan, no remembered place or a place
  off the map attacks as before. A save from before 0.716.0 holds no places, so the first raids after it aim at nothing new.
- **Saved**: the lord job's faction, cell and what the place held (keys pinned in `tests/test_raid_aim_save_keys.py`). **No setting** is new:
  it sits under **Enemies plan their raids**. **Cost**: one walk over the map's stockpiles when a raid's lord ends; one lookup when a raid
  letter is written; nothing per tick.
- **Put in front of all three since Signals and Society 0.573.0** [O, card `yd-raid-first`, 28 Dec 2026: "Her first, for a while"]: a great work of the colony's that their
  satellite pictured while it was built. It claims no raid from the others: the raiders spend up to three hours on it, then go for the jammer, the pictured
  things or the stores, or straight to their assault ([as built](../archive/strategic-submarine-yard.md#as-built-raiders-go-for-her-first-for-a-while-28-dec-2026)).
- **An aim leaves alone every raid that doesn't assault at once** (the same version): a siege, a psychic ritual's, one that gathers before it attacks, and shamblers. Their
  raiders were never sent anywhere first, but the letter said so and a jammer's fix was spent on them.

## Slice 4 as built (19 Dec 2026)

**Built** by the session "fa-s4-motor-pool" under the owner's go of 19 Dec 2026 (card `fa-later-slices-go`: "They have my go"), in four steps
([its hand-off](../archive/faction-attacks-slice-4-handoff.md) has the plan and what is left out).

### Step 1: a town's motor pool is kept (FA37)

**What was built**: D'thorga Framework 0.799.0 and Signals and Society 0.524.0.

- **The pool** [A]: `PhobosMotorPool` on `GameComponent_PhobosOperations`, saved as `PhobosOperations_MotorPools` (keys pinned in
  `tests/test_attack_plan_save_keys.py`): for each town anything has asked about, each kind of vehicle by Def name, how many it keeps in full
  and how many are at home, and the tick the clock for the next one back started. Made once, the first time anything asks (`MotorPools.Of`).
- **What it starts with** [A]: VehicleRaid Framework's part from the same seeded roll of its settlement list the town's card showed
  (`TownVehicles.FirstRoll`), at the town's size and before any losses, kept or not by VehicleRaid's own settlement chance taken once with the
  town's seed (the seed of its first state; nothing after it rolls). It is made when VehicleRaid is first seen active, so a pool made before
  the mod was switched on gains it later. Our raider aircraft: one for each 400 of the town's people, at most 3, of the kinds fit for its
  faction's tech, picked by weight with the town's seed (`RaiderAircraftPools`, `MotorPoolRule.Aircraft`). A camp or a village keeps none.
- **Really lost**: a vehicle destroyed or taken (the game's "killed" or "changed faction" as it leaves its group) comes off the pool of the
  town whose raid it came with (VR13's `TownVehicles.HomeOf`), or of the town whose own map it stood on. An animal or a vehicle the town does
  not keep changes nothing.
- **Back over time** [A]: one vehicle every 15 days (`PhobosFramework_MotorPools`), worked out from the time whenever the pool is read. By time
  only, not from the town's savings, which are its radios' today.
- **Who reads it**: the town's card in Signals and Society says "Has 2 of its 3 vehicles at home" once the town is known by letters, with the
  kinds at home once familiar; its truck (MD17) and its traders' vehicle on the road (LR38) are a road vehicle at home, and the road party
  takes it whenever one is at home, in place of VehicleRaid's settlement chance each time.
- **Setting**: none new. It sits under **A beaten raid weakens the town it came from**, on; with it off a town's vehicles are the guess they were.
- **Limits** [A]: a truck left parked by a road party's goods and taken does not come off the pool (it rides in no group); vehicles out on a
  raid are not marked away. Boats come with the sea's side (slice 5, FA55).
- **Cost**: when a pool is read, a look along the pools kept; when a vehicle of another faction leaves its group, the same; once a day,
  the pools of towns gone are dropped. Nothing per tick.
- **Test rows** 2780 and 2781.

### New kinds reach old towns, as built (22 Dec 2026)

**Built** on the owner's card `fa-pool-new-kinds` [O]: "As replaced, and a slow trade-in". D'thorga Framework 0.856.0 (`MotorPools.cs`,
`TownVehicles.PickOne`). Nothing here was watched in the game.

- **What comes back is picked from today's list**, not always the kind that was lost.
- **A trade in peace**: every 15 days [O] (`tradeDays` in `PhobosFramework_MotorPools`) a town gives up one vehicle at home for a kind it does
  not keep. A kind whose mod is gone goes first. The owner chose "Every 15 days" on
  card `fa-pool-trade-days` (Framework 0.857.1); it was built at 30 [A].
- **No town grows stronger by it** [A]: a new kind must fit the room its place leaves in the town's budget, or cost no more than the old one
  (`MotorPoolRule.Room`). Picked freely, five cheap trucks would have become five tanks over the years.
- **Our raider aircraft are replaced by our raider aircraft**, of the kinds fit for the faction; everything else from VehicleRaid's list.
- **No dice**: the pick is seeded by the town and the day, so it is the same whenever the pool is read.
- **A trade waits while any group of the town's faction is on a map**, so a vehicle lost on a raid still comes off its town's pool.
- **Older saves**: each town's trade clock starts when its pool is first read after the update.
- **Limits** [A]: a town whose first roll gave it no vehicles still has none. Settings: none new. **Cost**: a date compared when a pool is read;
  the lists only when something is due. **Test row** 2977.

### Step 2: by road only with a pool (FA38)

Built in Framework 0.800.0 (`src/PhobosFramework.World/WorldMap/MotorPoolPicks.cs`).

- **What changes** [A]: VehicleRaid Framework still decides whether a raid brings vehicles (its own chance) and which kinds suit the raid
  (its own lists and the raid's points). We only refuse a pick the raid's home town (`RaidHomes.For(parms)`) has none of at home, counting
  each kind already sent in that raid, so VehicleRaid drops that pick and goes on to its next. A town with nothing at home sends its raid on
  foot. The same holds for the vehicles VehicleRaid stands at a town whose map is made, but only for that town's own faction: quest sites and
  caravans are VehicleRaid's as before.
- **How** [A]: a prefix and a finalizer on `Patch_NaturalRaidVehicleInjector.PrepareResolvedRaid` and on
  `VRF_SettlementSpawnHelper.SpawnVehiclesDeferred` set and clear the town in scope (thread-static, never saved); a prefix on
  `VRF_VehiclePreparation.Prepare` skips it for a refused kind. **The skip's recorded reason**: a vehicle the town does not have must not be made
  at all, and VehicleRaid's three callers each take a null as "could not prepare". Its result type is VehicleRaid's own and internal, so the
  skipped call's result is left at its default. A debug raid (VehicleRaid's own test) is never in scope. All by name; without VehicleRaid
  nothing is patched. Watched as `vehicleraid-pool-picks` in `config/patch-watch.json`.
- **Not in step 2**: a vehicle sent is not marked away from home while the raid lasts; it is back as soon as the raid is over, unless it
  was destroyed or taken (step 1 counts that). Marking vehicles away waits until it is needed (the hand-off's left-out list).
- **Settings**: none new. It needs **Enemies plan their raids** (the way in from real means) and **A beaten raid weakens the town it came from** (the
  pools), both on to start.
- **Cost**: once per raid or town map, the home is asked; once per vehicle VehicleRaid prepares, one look along that town's pool.
- **Test rows**: 2782 (a raid brings only what is at home; seen `world.motor-pool-sent` raid, `world.motor-pool-refused`) and 2783 (a town's
  map; `world.motor-pool-sent` town).

### Step 3: by air only from a town with aircraft in range (FA46)

Built in Framework 0.801.0 (`src/PhobosFramework.Vehicles/Flight/RaiderFlight.cs`, `CompPhobosFlight.Raider.cs`).

- **When a raid may come by air** [A]: with raids' means from their towns (`MotorPoolPicks.On`: **Enemies plan their raids** and **A beaten raid
  weakens the town it came from**), the air assault's `CanUseWith` asks the raid's home (`RaidHomes.For`) and allows it only when that town has a
  raider aircraft at home within **strike reach** of the colony's tile. The storyteller's raid is unchanged; only one of its ways of arriving is
  closed, as the game closes drop pods to a faction without them. A raid with no home known keeps the old rule: any fit aircraft.
- **Strike reach** [A]: half the kind's full tank's flight by Vehicle Framework's own launch figures (`ReachRule.FlightTiles`, its
  `FuelNeededToLaunchAtDist` turned round), so it can fly home, and within half its fixed launch limit where it has one (`MotorPoolRule.StrikeReach`).
  Measured once a kind, on a vehicle made for the purpose and thrown away; kept in memory only. Distance is the straight world-map distance between
  the town's tile and the colony's.
- **What comes**: the town's aircraft at home in reach, each once, at most three (the raid's existing limit); whoever does not fit walks in, as
  before. Each remembers its town (`RaiderPlan.home`, saved as `PhobosRaiderHome`).
- **Lost to its town**: shot down (the forced landing), scuttled by its raiders when its crew is lost, or destroyed any other way while still on its
  raid, it comes off its town's pool (`MotorPools.Lost`, case "aircraft"), and comes back as step 1 says. Flying home over the edge it is not lost.
- **Limits** [A]: an aircraft sent is not marked away while the raid lasts (as step 2). Fuel is not bought up or spent from the town's stores (the
  hand-off's left-out list). An ally's supply drop by air is not from a pool.
- **Cost**: when an air assault is weighed, one look along the home's pool and, the first time a kind is seen, one vehicle made and thrown away.
  Nothing per tick.
- **Test rows**: 2784 (seen `world.motor-pool-sent` air) and 2785 (`world.motor-pool-lost` aircraft).

### Step 4: means lost shrink or slow a plan (FA29, FA36)

Built in Framework 0.802.0 (`src/PhobosFramework.World/Operations/AttackPlans.cs`, `AttackPlanRule`'s `MeansLeft`, `Slip`, `SlippedSince`, `TooWeak`).

- **A plan's means** [A]: when it begins gathering, a plan notes its town's fighters (`TownLossRule.Fighters` of its people, less the losses it
  still feels) and its vehicles at home (step 1's pool). A plan already gathering when this version loads notes them at the next day's pass.
  Saved as `PhobosPlanMeansFighters`, `PhobosPlanMeansVehicles` and `PhobosPlanMeansLeft`.
- **Each day's pass** compares: the share left is the smaller of the fighters' and the vehicles' shares (each only if it gathered some). Below
  `standDownBelow` (0.5) the plan stands down, told as any stand-down (FA84). A fall since the last pass slips it by that share of its gathering:
  a gathering plan's start moves on (never past now), and a ripe one gathers again with only that share of gathering left. Means coming back
  raise the share again but never undo a slip. Told, if the colony knew of the plan, through a new notice kind, `PhobosOperations_PlanSetBack`.
- **The colony's people coming to the town** (slice 3's interim, which stood every plan there down) now slips each plan afoot from it by
  `attackSlipShare` (a quarter of its gathering) [A], told, and the wrong is kept as before (FA36). What they destroy or take there decides the
  rest at the next day's pass. A plan still looking has gathered nothing and goes on. Without raids' means from their towns (either setting
  off), the interim stands, so row 2580 holds there.
- **A town's own people lost on its own map** now count as its losses (LM3; `TownLosses.Left`), so a town's defenders killed or taken are
  fighters it no longer has, here and in its next defence.
- **Settings**: none new. It needs **Enemies plan their raids** and **A beaten raid weakens the town it came from**, both on to start.
- **Limits** [A]: fuel and stores are not counted as means (the hand-off's left-out list). A vehicle out on another raid is not marked away.
- **Cost**: once a day for each plan gathering or ripe, its town's felt losses and pool read; once each time a town's map is made, a walk along
  the few plans. Nothing per tick.
- **Test rows**: 2786 (seen `world.attack-plan-weakened` slipped and stood down), 2787 (attacked, and `world.attack-plan-told-set-back`) and
  2788 (`world.town-losses-defender`); row 2580 now names the setting it needs off.

### Slice 4's figures, kept

**The owner kept slice 4's five figures** (card `fa-s4-figures`, 20 Dec 2026: "Keep them" [O], the agent's lean), until play or the replay shows one is wrong: one vehicle back every 15 days and a raider aircraft for each 400 people, at most 3 (`PhobosFramework_MotorPools`); strike reach of half a full tank's flight (`MotorPoolRule.StrikeReach`); and a plan standing down below half its gathered means (`standDownBelow`, 0.5) and set back a quarter of its gathering when the colony comes to its town (`attackSlipShare`, 0.25), in `PhobosFramework_AttackPlans`. They remain authored [A]; nothing changed.

## Slice 5, move is the hold, as built (23 Dec 2026)

Slice `fa-s5` (FA30, FA31, FA39), on the owner's go of 19 Dec 2026 (card `fa-later-slices-go`, "They have my go"). D'thorga Framework 0.861.0
(`src/PhobosFramework.World/WorldMap/RaidColumns.cs`, `Rules/RaidColumnRule.cs`, `Incidents/RaidHolds.cs`) and Signals and Society 0.544.0.

- **What makes a column**: any hold that calls `RaidHolds.MarkHeld`. That is every raid warning we have. The raid must walk in, from a town of its faction with a way
  by land to the colony. Its faction, strategy and way in are chosen when it is held, by the game's own methods (`RaidChoices.MakeNow`). They stay
  with a raid that makes a column; one that does not gets back what it came with.
- **Where it stands**: on the way from its town, as far out as the game's own caravan pace covers in the hours left (about 18 tiles a day), so
  two or three tiles for a hold of two or three hours. It reaches the colony as the raid comes, then leaves the world map.
- **Whose it is** (FA32): shown from the first, as the warning put it there, but named only when the warning told whose raid it is (overheard nets, a
  town's word, a radio warning made out) or a caravan of the colony's is within 1.5 tiles [A].
- **Met** (FA31): a caravan stopped on its tile may attack it. The held raid itself then comes, through the game's own raid worker, on a map of
  that tile (150 cells a side [A]). So VehicleRaid Framework, Combat Extended, the town's losses and its motor pool act as in any raid, and only
  vehicles that drive come. It always attacks at once there: a siege has nothing to besiege on the road.
- **Afterwards**: the raid is worth the share of its combat power still standing. Downed, dead, captured, fleeing and leaving raiders do not
  count. Nothing left, or less than its faction can send at all, turns it back: its plan ends, and its town's losses stand. Otherwise it goes on from there and arrives
  later by the time the fight took. Its people are made anew at the colony, as many as its points then buy.
- **A raid turned back by batteries ends its plan too.** Before, that plan stayed ripe and could send the storyteller's next raid from the same town.

**The storyteller rule**: when a raid comes, who sends it and how large it is stay its own. Only the colony's own fighting thins, delays or ends one.

| Question | Answer |
| --- | --- |
| Lets | A colony defend forward, with what it has on the road |
| Stops | Nothing; a raid no warning holds comes as before |
| Changes | A warning from a countdown into a place |
| Who notices | The sender's town (its losses, its vehicles, its plan), and the colony |

- **Settings**: none new. It is part of **Enemies plan their raids** (on).
- **Saves**: a held raid's record gains `PhobosKnown`, `PhobosRoad`, `PhobosMet` and `PhobosMetLeft`; the fight saves `PhobosMet_Raiders`,
  `PhobosMet_CameWith` and `PhobosMet_Settled`. A raid whose fight is no longer in the world goes back into the game's queue, so none is lost.
- **Cost**: one search for a way for each raid held, then a few sums every 250 ticks for one world object, for the hours of the hold.
- **Limits** [A]: the flight and the boats of FA30 are not columns. A raid by air is already a radar contact that batteries can thin, and nothing lands from the sea yet. A column is not
  overheard on its net again, nor struck from the air, while it walks. The warnings are short, so a caravan must already be near:
  [how long a raid warning lasts](../archive/raid-warnings.md#as-built) was built for that the same day.
- **FA112's registry of holds was not built**: every hold already meets in `MarkHeld`, so nothing had to register.
- **For trying it**: the dev action **Raids: hold one for 12 hours, on the road here** puts one a few tiles out, as the dev tools' own raids are never held.
- **Test rows**: 2993 to 2997.
- **What a next game would need**: `RaidColumnRule` is game-free (how far out, what is left, when it turns back). A game gives it a pace, a way and a fight.

## Slice 6, the tools, as built (19 Dec 2026)

Slice fa-s6 (FA121 to FA124), on the owner's go of 19 Dec 2026 (card fa-later-slices-go, "They have my go"). The plans report and the save
checks' new names are game-free, in phobos-modkit 1.290.0. The replay is this repository's own, as the war and sea replays are. The
Companion page is in D'thorga Companion. **On the Designs page**, fa-s6.1 and fa-s6.2 are marked built in phobos-modkit 1.290.0 (marked when kit 1.292.0, whose changelog names
the pieces, was pinned), fa-s6.4 in D'thorga Companion 0.199.0, and fa-s6.3, the replay, in D'thorga Framework 0.804.3 (card `fa-s6-replay-mark`, the owner's "Under D'thorga Framework's next version", 20 Dec 2026), as the war replay went out under Framework 0.698.0.

### FA121: plans and knowledge, from a save

`python scripts/query-save.py plans` reads the operations kit's plans and the knowledge kit's facts from a save, through
`config/operations.json`. That file says where each is saved, which saved names its fields have, and what a value left out means (RimWorld
leaves out a value equal to its default, so a plan at Look saves no stage). The kit's game-free core (`phobos_modkit.plans`, its guide
`docs/plans.md`) reads a snapshot any game can write: the plans afoot and ended, each plan's stages with their days, who knows what, every
fact, and what was learned of plans. Each name is resolved where the save allows: a faction, a town, a map by its place, the colony.
**Worth a look** lists what should not be: a sender, town, target or knower the save no longer holds, stages out of order, or a fact about a
plan that is gone. The JSON (`--json`) carries the snapshot for the Companion page.

On the owner's PG5 (day 1,234) it reads 10 plans. 6 are afoot: 2 ripe for 15 and 16 days, 2 gathering, 2 looking. 4 stood down after 20
days ripe, and none became a raid. It also reads 9 facts held by 7 knowers. Nothing was worth a look.

### FA122: checks

Seven rules in `config/checks.json`, run by `query-save.py checks`. The kit's checks now know the world's places and factions (the names
`worldObjects` and `factions`), so a rule can ask whether a plan's town or sender is still there.

| Rule | Level | Says |
| --- | --- | --- |
| plan-no-reason | fault | A plan with no reason |
| plan-struck-unripe | fault | A plan that struck without being ripe first |
| plan-stages-agree | fault | A plan whose stage is not the last of its stages |
| plan-sender-gone | look | A plan whose faction the world no longer holds |
| plan-town-gone | look | A plan whose sending town the world no longer holds |
| plan-target-gone | look | A plan against a map no longer there |
| fact-ends-before-learned | fault | A fact that ends before it was learned |

On PG5 they find nothing. Run on the same save with every rule turned round, they find 29 faults and 18 looks, so each rule reads what it
should. **"A plan whose sender has no means" waits for slice 4's means**: until a plan saves what it gathered (fa-s4, step 4), the town-gone
look stands in for it. **"A strike of their own choosing while its setting is off" waits for FA6's setting**, which no slice has built yet.

### FA123: the attack plan replay

`python scripts/attack-replay.py` runs the plan clock over a save's past: every day's pass, by the real `AttackPlanRule` (compiled from
`src/PhobosFramework/Rules` by `tools/AttackReplay`), against the storyteller's raids that really came. It goes through phobos-modkit's
`replay`, as the economy, sea and war replays do. The figures are `PhobosAttackPlansRulesDef`'s, read from `AttackPlans.xml`, and the pass's
tick is read from `AttackPlans.cs`. `totals` sums the whole past and puts the save's own plans against the rule. `--set` and `--sweep` change
a figure. The five figures are offered on the Companion's What If page (`config/replays.json`, "attack-plans").

**Its approximations, labelled** [A]:
- **The raids** are read from UI Rethemed's record of threats where the save has one (enemy raids on a home of the colony's). Otherwise they
  come from our own raid accounts, which keep only each faction's last five. A raid kind another mod adds is not counted.
- **Every faction that raided is taken to hold a cause throughout**, and its town and the colony's home to stand. The save keeps no history
  of goodwill, causes or towns.
- **Only factions that raided or planned are counted**, so the world's cap is met less often than in the game.
- **A faction with no town on the colony's layer makes no plan**, as in the game. Its raids all come unplanned (on PG5: the mechanoids, the
  deserters, the 350th Task Division and the Broken Empire).
- **Distance** comes from the faction's newest saved plan, else from the home to its nearest town.
- **A raid is never held back on its way in.**
- **A plan never slips or stands down for means lost** (slice 4's FA29, Framework 0.802.0): the save keeps no history of a town's
  means. When `totals` puts the save's own plans against the rule, a step back from ripe to gathering, or a ripening later than the
  rule gives, is counted as slipped, never as off the rule.

**On PG5**, from day 914 (when its record of threats begins) to day 1,234, over 13 factions and 65 raids:

| At the Def's figures | |
| --- | --- |
| Plans made | 103 |
| Became the storyteller's raid | 28 |
| Stood down, ripe too long | 66 |
| Raids that came from a plan | 43% |
| Days from gathering to the raid, on average | 20.2 |
| Days ripe before the raid, on average | 10.3 |
| Faction-days held by the world's cap of 12 | 0 |

**The save's own plans keep to the rule**: all 18 of their stage changes fell on the day the rule gives.

**The sweeps, each figure across its steps** (share of faction-quadrums with a planned raid, against one with an unplanned raid):

| Figure | Steps | Planned / unplanned |
| --- | --- | --- |
| lookDays | 1, 2, 4, 7 | 9.0/9.4, 8.7/9.7, 7.7/10.7, 7.7/10.7 |
| gatherDays | 1, 3, 5, 10 | 9.7/8.7, 8.7/9.7, 7.7/10.7, 7.4/11.0 |
| gatherDaysPerHundredTiles | 0, 1, 2, 4 | 12.4/6.0, 8.7/9.7, 8.7/9.7, 6.0/12.4 |
| ripeDays | 10, 20, 30, 60 | 6.7/11.7, 8.7/9.7, 9.7/8.7, 11.0/7.4 |
| worldCap | 4, 8, 12, 20 | 6.0/12.4, 7.7/10.7, 8.7/9.7, 8.7/9.7 |

`totals --set ripeDays=40` gives 54% of raids from a plan, against 43% at 20 days, with 31 plans standing down against 66. **Two plans in
three stand down at the Def's 20 ripe days on PG5**: raids come to each faction less often than a plan lives. This is the replay's reading,
not a change: the figures stayed as they were until the owner chose. **The owner chose 40 days** (card fa-s6-figures, 20 Dec 2026: "40 days"), set in Framework 0.804.3; the replay at the new figure reads 75 plans made, 35 becoming the raid, 31 standing down, 54% of raids from a plan, 27.6 days from gathering to the raid and 18.1 ripe before it. The save's own plans, made under 20 days, keep to the rule in 17 of 22 stages; the other 5 stood down earlier than 40 days gives, as they were then due to. The cap of 12 never held a plan back. Distance
weighs most: with no gathering days for distance, 12.4% of faction-quadrums have a planned raid; with 4 a hundred tiles, 6.0%.

### FA124: the Companion page

D'thorga Companion 0.199.0's **Plans** page (Shift+I, under Play) shows the game's newest save through the kit's `plans` report, found by the
manifest's `plans` surface, never by a tool's name. A line of totals counts the plans afoot, ended and struck and the facts, and says when
anything is worth a look. A game whose tools have no plans report is told so in words. It was checked on two games: RimWorld (PG5: 10 plans,
9 facts) and Ostranauts, whose tools offer none. It only reads.

### What a next game would need

The plans report and its page need only a snapshot of format 1 (`docs/plans.md` in phobos-modkit): a game's save reader writes one, with
its own `operations.json` naming where the plans and facts are saved. The checks are this repository's rules in the kit's game-free
language. The replay is RimWorld's own, as every replay is, since it runs our rule: a next game's replay would reuse the kit's `replay`
command, with its own inputs and runner.

## The tools that go with the kits

A kit has a tool side, for every game, in phobos-modkit [A]. Honest data needs checking against a real world before any figure is trusted.

| # | Tool | What it answers |
| --- | --- | --- |
| FA121 | **Plans and knowledge, from a save** | Which plans are afoot, at what stage, for what cause; what each faction knows of the colony, since when and how. A report of `query-save.py`. **Built**: `query-save.py plans` (phobos-modkit 1.290.0) |
| FA122 | **Checks** | States our rules say a save never holds: a plan with no reason; a plan whose sender has no means; a strike of their own choosing while its setting is off. Joins `query-save.py checks`. **Built** (phobos-modkit 1.290.0 and `config/checks.json`): seven rules, the means wait for fa-s4 |
| FA123 | **A replay** | What the planner would have done over a save's whole past, and what a changed figure would, as `economy-replay.py` and `sea-replay.py` do. **Every authored figure in this record is to be set from it**, on the owner's own world first. **Built**: `scripts/attack-replay.py`, through `tools/AttackReplay` |
| FA124 | **A page in D'thorga Companion** | The same report, game-free: plans, causes, stages, what was known when. **Built**: the Plans page, D'thorga Companion 0.199.0 |

## Generations ahead

**The owner asked** [O]: "Have we looked a few generations ahead as well?" Five, as the strategic submarine's record names five, so
the first is built to be added to and never reworked. **All five are the agent's proposal, for the owner to revise.**

| Generation | What it is | Rows here | What it joins elsewhere |
| --- | --- | --- | --- |
| **1. An attack with a life** | One attack as a saved plan. The storyteller's raids are dressed by it; the way in follows what the town has; each stage can be found and spoiled; the telling afterwards. Both kits in shape | Parts A to D, J, L, M; the In rows of E, F and G | Everything in [what is there already](#what-is-there-already) |
| **2. Commanders and campaigns** | Named commanders who survive, learn and return. Several attacks as one campaign with an aim. Arms used together: a jammer with a column, a scout before a strike, a radar hunted before a landing | Parts I and K; FA27, FA50, FA51 | Identity cards, NR6 to NR11, EW16, RD12, RD18 |
| **3. The sea, and under it** | Landings, pickets and blockades, raiders on the lanes, patrol aircraft with buoys, seabed arrays, hunters that think | Part G | The submarine's generations 2 and 3, LR57 to LR61, LR65, AD10 |
| **4. Factions with aims of their own** | The same planner runs their wars with each other: fronts become operations the player can watch, sell to, spoil or join. Coalitions against a colony grown too strong. Spies, codebooks and deception both ways: decoys, false traffic on a captured net | FA95, FA109 | DY6, DP7 to DP12, TE17, the air zones' codebooks, NR8 |
| **5. The strategic level, and the kits promised** | Deterrence and the steps of escalation; arms limits checked by satellite; orbit and gravships as theatres; a missile defence. The two kits' names are promised to modders, and their sums are ready for a next game | FA70 to FA72 | SB53, SB61, SB62, the submarine's generation 4, RS22, RD34 |

**What generation 1 must already hold, so later ones are additions.** Each is a test of the design, checked against generations 2 to 5:

| # | Generation 1 must hold | Which later generation needs it | Where this record holds it |
| --- | --- | --- | --- |
| 1 | **A target is any place of the player's**, never only a home map | 2 (far sites), 3 (vessels), 4 (anyone's towns) | FA108 |
| 2 | **A sender is any holder of means**, never only a town | 3 (ships, a boat that is only a ledger), 5 (orbit) | FA108 |
| 3 | **A plan may belong to a campaign and a commander** from the start, even while both are empty | 2 | FA1 |
| 4 | **What a faction knows is kept per faction, with its date**, for any thing of anyone's | 3 (SB52 and the hunters), 4 (spies, deception) | FA21, FA97 |
| 5 | **The planner never asks whether the target is the player's** | 4 | FA109 |
| 6 | **Sums are game-free**, in the Framework's `Rules/` with tests | 5 (the kits promised, a next game) | FA107 |
| 7 | **Nothing saved in generation 1 needs changing later** | All | [Saves and removal](#saves-and-removal) lists each saved field and the generation that first fills it |

## The order of slices, for generation 1

**The agent's proposal** [A]; each slice can be played by itself, and none begins before the owner's go.

| Slice | What it builds | What the player gets | Leans on |
| --- | --- | --- | --- |
| **1. The knowledge kit, by moving three stores** [O, card 1] | FA96 to FA104, FA113 to FA117: found emitters, satellite pictures and radars heard become one store. **No behaviour changes** | Nothing new to see. One card line: "known to The Cannibal Lineup since..." (FA26) | — |
| **2. Reasons and the account** | FA10 to FA20, FA82 to FA84: a raid's letter says why and from where; an account is kept | The first story: every raid from a town-holding enemy names its cause | Slice 1 |
| **3. The plan and its stages** | FA1 to FA9, FA29 to FA36, the operations kit: look, gather, ripe, and the plan becoming the storyteller's raid | Plans that can be found gathering and spoiled; "Threats we know of" | Slices 1 and 2 |
| **4. A town's real motor pool, and the way in** | FA37, FA38, FA46: vehicles, aircraft and boats as kept facts of a town; the game's ways of arriving answer from them | Raids shaped by where they come from; a motor pool that can be scouted and struck | Slice 3 |
| **5. Move is the hold** (built, [as built](#slice-5-move-is-the-hold-as-built-23-dec-2026)) | FA30, FA31, FA39; the registry of holds (FA112) was not needed | A warned raid is a column on the map that can be met | Slice 3 |
| **6. The tools** | FA121 to FA124 | The replay that sets the figures | Slice 3 |
| **The listening post at a repeater mast** (`fa-s9`) | RC11 of [rtg-carried.md](../archive/rtg-carried.md): a post and a working radioisotope generator at a mast, within reach of the sending town, hear a plan's stages as the town's radio does, and note the fact for the colony. Moved out of slice 3 on 19 Dec 2026 (the owner's yes, as its own session) | An early word of a plan gathering, from a mast far from home | Slice 3 (built). [Built](../archive/rtg-carried.md#as-built-the-listening-post-rc11-rc17-to-rc24) on 23 Dec 2026 (RC17 to RC24, Signals and Society 0.545.0), on the owner's go that day ("You have permission to build afterwards too") |
| **How long a warning lasts** (`fa-s10`) | [raid-warnings.md](../archive/raid-warnings.md), RH1 to RH18: each source of warning for a raid on foot has a most of its own. From the owner's answer to card `fa-s5-notice` | Time to go out and meet a column, for a colony that built the ears | Slice 5 and `fa-s9` (both built). **Built** 23 Dec 2026 (Signals and Society 0.546.0, Framework 0.865.0) |
| **Then** | The four Ex rows the owner chose (FA40, FA41, FA49, FA52), each behind its own setting, off; commanders (generation 2) | — | Slices 3 to 5 |

**Slices 4 to 6 have the owner's go** (card `fa-later-slices-go`, 19 Dec 2026: "They have my go"): the overnight go of 15 Dec 2026 covers
them, so a session may build them, each after slice 3, which is built. What comes after them waits for the owner's go. **The listening post
is its own slice, `fa-s9`** (19 Dec 2026, the owner's yes to move it out of slice 3 as its own session): slice 3 is built without it, so
slices 4 to 6 do not wait on it. It was built on 23 Dec 2026 in Signals and Society 0.545.0.

### Slice 2 in two halves: the owner's cards (15 Dec 2026)

The owner asked "Can slice 2 be worked on in unison?" with slice 1. **Mostly** [C]: nine of its eleven reason rows read stores slice 1
never touches. Three things need slice 1's store: a prize they have seen (FA16), aiming at food "where they know it is kept" (FA18),
and the account's "what the colony saw and when" (FA82). So slice 2 is built in two halves, and
[the hand-off](../archive/faction-attacks-slice-2-handoff.md) says row by row which half each is in.

| Card | Options offered | Agent's lean | The owner's answer |
| --- | --- | --- | --- |
| **How should slice 2 go?** | The independent part now · All of slice 2, after slice 1 · Hand-off now, start later · Not yet | The independent part now: most of it reads nothing slice 1 moves | **The independent part now** [O] |
| **Where are the colony's own wrongs kept?** (nothing keeps them today) | A ledger of their own · That, and trust falls too · Leave wrongs out for now | A ledger of their own: it changes nothing in play by itself | **A ledger of their own** [O] |

**The second half waits for slice 1**, and has no go yet beyond the owner's first answer; a session asks before starting it.

## The dice it would replace

Honest data, not dice, is the owner's standing wish. **These rolls were found on the way** [C]; each is listed with what could stand in
its place. None is changed by this record. **The owner chose** [O, card 6]: replace the rolls that shape a raid **and** the rolls that
decide whether something happens. A single shot's hit or miss stays a roll.

| The roll today | Where | What honest data could say in its place |
| --- | --- | --- |
| A raid brings vehicles 35% of the time | VehicleRaid Framework's own setting (another author's) | Whether its home town has a motor pool, and what is in it (FA37). Their chance still decides when the town is unknown |
| An enemy vehicle has fittings by chance | `VehicleFittings.RollEnemySet` | The sender's tech and savings, and its commander's standing (FA76) |
| A town's vehicles are a seeded guess | `TownVehicles.Guess` | A kept motor pool that is bought, lost and repaired (FA37) |
| Which aircraft an air assault uses; who parachutes | `RaiderFlight` | What the sender's airfield holds (FA46) |
| An enemy reads an opened report by chance; which listener; how many hours | `MailEyes` (four rolls) | Who could really hear that hop (the radio sums), and how long the road is |
| Word of mouth warns by chance | `WordOfMouth` | Whether the visitor's road really crossed the raiders' |
| Crossfire in the sky about once in 8 days | `SkyCrossfire` | Two sides' flights really meeting, from the sky ledger |
| An enemy site's shot at your aircraft; a missile's hit | `EnemySkies`, `PhobosSamMissile` | **Leave these**: a single shot's outcome is fair dice, as the game's own combat is [A] |
| A raid's home town | `RaidHomeRule` (a seeded pick, already no `Rand`) | The plan's sender, where there is a plan (FA3) |

## Settings with their risk

**No setting is added by this record.** These are the ones building it would add, by the shared rule: on unless the risk is high, then
off. The owner is told of each when it is built.

| Setting (working label) | Covers | Risk | Default |
| --- | --- | --- | --- |
| **Factions plan their attacks** | Every In row: reasons, stages, the way in from real means, aim, the account | Low: no raid is added, moved or resized | On |
| **Commanders adapt** | FA75's second half [O, card 4] | Medium: defences that worked stop working | On |
| **Allies and clients meet columns** | FA93, only where a defence treaty stands [O, card 5] | Low | On |
| **Convoys may be intercepted** | FA40 | High: a convoy's people and cargo, away from home | Off |
| **Far sites may be struck** | FA41, FA42 | High, softened: things are disabled, never destroyed | Off |
| **Aircraft on the ground may be raided** | FA52 | High | Off |
| **Enemy air strikes** | FA49 | High | Off |
| **Landings from the sea** | FA55 | Low (it is a way in for the storyteller's raid) | On |
| **Boats and ships may be attacked at sea** | FA57, with working-boats' armed strangers (card 14 there, off) | High | Off |
| **Submarines are hunted** | FA59 to FA65: trailing and reporting only | Medium: she is found, never fired on | On, in the submarine's own mod |

## Cost to run

**Performance is the radio framework's first concern** (the owner, 23 Nov 2026), and the owner's PC is a best case for players.

- **Nothing in this record ticks.** Plans are looked at on dates and events (FA9); knowledge is written on events (FA104).
- **The world's side rides passes that already run**: the wars' day pass, the hourly emitter hunt, a satellite's pass.
- **A column on the world map is one world object for the hours of a hold**, of the kind road parties already are. Rim War's players
  report world-object cost growing with the number on the map [S, a search excerpt, not opened]; ours are few and short-lived by design.
- **The planner's cost is bounded by caps** (FA7), and is paid when a stage's date comes, never per tile or per town per tick.
- **To be measured before any figure is trusted**: a recording with `scripts/perf.py` on the owner's world with slice 3 running, and
  the replay's own count of plans made over the save's 1,199 days.

## Other factions' vehicles, by the vehicle rule

"Design every vehicle mechanic with other factions' vehicles in mind." Every vehicle in this record is another faction's:

- **They run the lite tier** (the owner kept it, 11 Nov 2026) and are **never stranded**: a column short of fuel turns back, it does
  not sit on a road for ever.
- **A column on the world map is a ledger with a picture**, never vehicles ticking somewhere. They become real vehicles only on a map
  the player is on.
- **What a town loses is really lost** (VR13, LM3): vehicles and crews destroyed come off the kept motor pool (FA37).
- **Their boats and submarines** follow "Design every submarine mechanic for enemy submarines": the hunter rows work the same whoever
  owns the boat hunted.

## What it changes elsewhere

No other record is edited by this one. These are the lines each would gain when its part is built, listed here so no session has to
find them again.

| Record | What changes there |
| --- | --- |
| [Strategic submarine](../boats-and-submarines/strategic-submarine.md) | SB58 ("how such a boat decides... not yet begun") is answered by FA59 to FA65; SB52 is the knowledge kit; SB61 stays open |
| [NPC radios](../signals-and-defence/npc-radios.md) | NR10 (calls home) is how a column's move stage is overheard; NR8 (captured radios) is a way of learning what they know (FA26) |
| [Living region](living-region.md) | LR17 to LR19's beats and LR57 to LR61's sea raiders gain a sender, a reason and knowledge. LR57's sentence stands for In rows |
| [Client states, wars and diplomacy](client-states-wars-diplomacy.md) | WA7's wars gain aims (FA89); DP7's defence call is FA92's answer |
| [Air zones and identification](../signals-and-defence/air-zones-and-identification.md) | `EnemyClaims` is asked for a tile form (FA48), by message, agreed |
| [Territories](../archive/territories.md) | TE17's fronts are read by FA91; `Territory.HolderAt` by FA14 and FA93 |
| [VehicleRaid tie-in](../archive/vehicleraid-tie-in.md) | `TownVehicles` becomes a kept motor pool (FA37) |
| [Colony gazette](../mail-and-data/colony-gazette.md) | New story kinds (FA85); GZ12 becomes a way of learning (FA22); GZ30 gains the other side's telling (FA86) |
| [Identity cards](../archive/identity-cards.md) | A small store of "met before" beside the cards (FA74) |
| `systems/radar-and-sensors.md` | **Found out of date on RD17** while reading for this record; to be mended by whoever next works there |

## Saves and removal

- **Since slice 1 (Framework 0.700.0), one list of facts is saved**, in the Framework's `GameComponent_PhobosKnowledge`, of plain numbers
  and Def names. No plan is saved yet.
- **Since slice 2's first half (Framework 0.701.0), two short lists more**: the colony's own wrongs on the wars' store, and the raids' accounts on
  `GameComponent_PhobosOperations`, which keeps room for a plan's number, its stages and a commander. A save from before starts both empty.
- **Since slice 2's second half (Framework 0.709.0)**, facts of a new way in the knowledge kit, and three lists in each account (what they knew).
  An older save's accounts have them empty.
- **Since slice 3's first step (Framework 0.710.0), the list of plans** and its next number, on the operations' store.
- **When built: one list of plans and one list of facts**, both in the Framework, both of plain numbers and Def names, so a thing, a
  town or a faction that is gone leaves nothing to resolve.
- **Removing the mods** mid-game would lose the plans and what factions know, and nothing else: no map thing, no pawn and no world
  object is ours except a column for the hours of a hold and a kept commander, who is an ordinary person of the game's.
- **Fields saved from generation 1, and the generation that first fills each** (test 7 of [generations ahead](#generations-ahead)):

| Saved field of a plan | Filled from |
| --- | --- |
| Reason, sender, target, means, stage and its dates, what the colony has learned | Generation 1 |
| Commander | Generation 2 (empty before) |
| Campaign | Generation 2 (empty before) |
| A sender that is no town (a ship, a ledger boat) | Generation 3 (the field is "any holder of means" from the start) |
| A target that is not the player's | Generation 4 (the field is "any place" from the start) |

## What a next game would need

By the shared rule (every game from the start): the planner's sums and the knowledge rule are game-free, in `Rules/` and then in the
kit. A next game supplies **data**: its own reasons, means, stages and ways of learning; what counts as a sender and a target there;
and the one gate that says who keeps the clock in that game (a storyteller, a director, or nobody). The tools (FA121 to FA124) read a
plan list and a fact list in a stated shape, and need only that game's save adapter.

## The cards

Asked by card on 15 Dec 2026, after this record was written, and **all seven are answered**, so nothing went to
`config/decisions.json`. Every option offered is listed.

| # | Card | Options offered | The agent's lean, and why | The owner chose |
| --- | --- | --- | --- | --- |
| 1 | **Build the knowledge kit first, by moving three stores onto it?** | Yes, kit first · Build plans first, gather later · Neither yet | Kit first: fifteen stores already, and the satellite kit showed what gathering late costs | **Kit first** [O] |
| 2 | **Which attacks of their own choosing, away from home, may be built (each off by default)?** | Convoys intercepted (FA40) · Far sites struck, disabled only (FA41, FA42) · Aircraft on the ground (FA52) · Enemy air strikes (FA49) | Far sites first: it is where the owner's world has enemies in reach, and nothing is destroyed for good | **All four** [O]: far sites (disabled only), convoys, aircraft on the ground and enemy air strikes, each with its own setting, off |
| 3 | **Must every attack of their own choosing name a deed of yours as its reason?** | Yes, always · Yes, except factions that live by raiding · No | Yes, except raiders: it is what the owner's existing exceptions share | **Yes, except factions that live by raiding** [O] |
| 4 | **May a commander's memory weigh the game's own draw of strategy and way in?** | Yes, with a setting, on · Aim and target only · No memory of tactics | Yes with a setting: it is the difference between a name and an enemy, and no points change | **Yes, with a setting, on** [O] |
| 5 | **May a client's or an ally's land thin a column crossing it?** | Yes · Only where a defence treaty stands · No, warn only | Only with a treaty: it gives DP7 something to do | **Only where a defence treaty stands** [O] |
| 6 | **Which rolls should honest data replace?** | The ones that shape a raid (vehicles, fittings, aircraft) · Those and the ones that decide whether something happens (opened mail, word of mouth, crossfire) · None yet | The shaping ones first: they come with slice 4 anyway | **The shaping rolls, and the ones that decide whether something happens** [O]: further than the agent's lean |
| 7 | **Landings from the sea: reopen "raiders arriving by boat on your map"?** | Yes, as a way in for the storyteller's raids · Not until the working boats are further on · No | Yes: it adds no raid, and a hostile port is 147 tiles from the owner's home, so it will be rare and earned | **Yes, as a way in for the storyteller's raids** [O] |

### Later cards, answered and done (20 Dec 2026)

Three cards raised by the slices went to `config/decisions.json` and are answered; each is acted on and removed from it.

| Card | Options offered | The agent's lean | The owner chose | Done |
| --- | --- | --- | --- | --- |
| `fa-s4-figures`: keep the figures slice 4 gave a town's vehicles and its plans? | Keep them · Losses bite harder · Losses bite less | Keep them | **Keep them** [O] | Answered and done: nothing changed, recorded [above](#slice-4s-figures-kept) |
| `fa-s6-figures`: change how long a ripe plan waits, from the replay's reading? | Keep 20 days · 30 days · 40 days · 60 days | 40 days | **40 days** [O] | Answered and done: `ripeDays` 40 in Framework 0.804.3, with its Balance line; the replay's own fallback and its sweep steps (10, 20, 40, 60) follow |
| `fa-s6-replay-mark`: where is the attack plan replay recorded as built? | Under D'thorga Framework's next version · In the record only · A product of its own for the tools | Framework | **Under D'thorga Framework's next version** [O] | Answered and done: Framework 0.804.3's changelog names slice fa-s6, and fa-s6.3 is marked built there in `config/designs/fa.json` |

## Who chose what

| Choice | Whose |
| --- | --- |
| Research and a record only; nothing built | The owner |
| Design both kinds, marked; all four depths; hunters designed with fire left open | The owner, by card |
| Five generations looked at; kits considered; a migration proposed | The owner asked each; the content is the agent's |
| "The storyteller keeps the clock; the world casts and stages"; two clocks; the plan becoming the raid | The agent |
| The test for an Ex row: a named deed of the player's, except for factions that live by raiding | The agent proposed it; the owner chose it (card 3) |
| Two kits, three non-kits, two small gathers | The agent |
| The knowledge kit first, by moving three stores | The owner (card 1) |
| Four attacks of their own choosing may be built, each off: far sites, convoys, aircraft on the ground, air strikes | The owner (card 2) |
| A commander's memory may weigh the game's draw, with a setting, on | The owner (card 4) |
| A client's or ally's land thins a column only under a defence treaty | The owner (card 5) |
| Which rolls honest data replaces: shaping, and whether something happens | The owner (card 6) |
| Landings from the sea, as a way in | The owner (card 7) |
| Every figure called authored, every working label of a setting, every default | The agent, by the shared risk rule |
| Row numbers, the order of slices, the risk grades | The agent |
| Fire between boats left open | The owner (SB61), unchanged |
| Never adding raids in a war on the colony | The owner (13 Dec 2026), unchanged |
| Slices 2b to 6 built overnight, one at a time, without the owner's input ("as far as you can go, without my input until I wakeup next") | The owner (15 Dec 2026); confirmed for slices 4 to 6, not yet built, by card `fa-later-slices-go` (19 Dec 2026: "They have my go") |
| The prize's figures, the sixty days, which ways the colony is told of, FA18's aim moved to slice 3 | The agent, building slice 2's second half |
| The listening post (RC11) moved out of slice 3 into a slice of its own, `fa-s9` | The owner (19 Dec 2026, yes to the move, as its own session); its ID, its place after slice 3 and its go left waiting are the agent's |
| The listening post's antennas (a taller one or a long HF wire, two options), the stages it tells (gathering, then the lull), that it hears weakened towns too, one recording after it is built, and its go | The owner (23 Dec 2026, by cards `rc-post-antenna`, `rc-post-stages`, `rc-post-weakened` and `rc-post-recording`; the go: "You have permission to build afterwards too") |

## Limits and unknowns

- **Nothing here has been measured in play**, and no figure is set. The replay (FA123) comes before any figure is trusted.
- **Distances in the measurements are straight lines.** Road, sea and air reach will be shorter and will change which towns can send.
- **Whether a kept commander can be put back among a raid's own people without changing its points** is not checked in code. FA73
  assumes one of the raid's people is exchanged for him, one for one. If the game does not allow it cleanly, he leads from the map's
  edge as a name on the net until met.
- **Whether a far place with no map can be "struck"** depends on what it is. An outpost of Vanilla Outposts Expanded's, a relay mast
  and a depot are each a different kind of world object, and each needs its own way of being disabled (FA41).
- **What the storyteller counts as a target** was read only as far as raids on maps and the game's own caravan ambush
  (`IncidentWorker_Ambush_EnemyFaction` [C]). Other caravan incidents were not read.
- **The patent caution** rests on one claim read through a summarising tool.
- **Rim War was read from its page on a mirror and its comments**, never its code. It is not on the owner's PC.
- **Sources that refused to load** are named beside each claim in [sources](#sources), and what rests on them is marked.
- **Other sessions** had the territories and air zones work open on the day; both were told what this record cites.

## Sources

**How these were read.** Pages were opened through a tool that summarises them, on 15 Dec 2026. **Quoted phrases are as that tool
relayed them: check the wording at the link before quoting it anywhere else.** A source nobody could open is marked **not opened**,
and nothing in this record rests on one alone unless the row says so. A hosting site is named apart from the author. Nobody named here
has endorsed anything in this record; every design in it is our own inference from what they describe.

### Other games

| What it supports | Who, and where | How it was read |
| --- | --- | --- |
| Kenshi's records of who is dead, alive or jailed; a campaign's cause checked again at launch | LogoCat, "World States: Research Notes", hosted on Kenshi.zone (fan research, not Lo-Fi Games): [kenshi.zone](https://kenshi.zone/en/world-states) | Opened. The game's own delays were not found. The wikis would not load |
| S.T.A.L.K.E.R.'s offline life as "the LoD (level of detail) of the online" | Alex J. Champandard and Mathew Kumar's interview with Dmitriy Iassenev of GSC Game World, Game Developer, 2008: [gamedeveloper.com](https://www.gamedeveloper.com/game-platforms/interview-inside-the-ai-of-i-s-t-a-l-k-e-r-i-) | Opened. "Far is a ledger, near is a map" is our wording |
| Dwarf Fortress: armies really cross the map; an invasion draws on real armies | The Dwarf Fortress Wiki, "World activities": [dwarffortresswiki.org](https://dwarffortresswiki.org/index.php/DF2014:World_activities); Tarn Adams's 2014 development log: [bay12games.com](https://www.bay12games.com/dwarves/dev_2014.html) | Opened. Siege thresholds: not opened |
| The Nemesis system: enemies players "loved to hate"; the patent | Game Developer on Chris Hoge's GDC 2018 talk: [gamedeveloper.com](https://www.gamedeveloper.com/design/video-how-the-nemesis-system-in-i-shadow-of-war-i-was-designed); US 10,926,179 B2, Warner Bros. Entertainment Inc.: [Google Patents](https://patents.google.com/patent/US10926179B2/en) | Opened |
| Left 4 Dead's director: build up, peak, fade, relax | Michael Booth, Valve, "The AI Systems of Left 4 Dead": [Valve's slides](https://cdn.fastly.steamstatic.com/apps/valve/2009/ai_systems_of_l4d_mike_booth.pdf) | Read through a text copy. Venue and year not confirmed |
| RimWorld's raid points and Cassandra's cycle; "Anything in the Game Model that doesn't copy into the Player Model is worthless" | The RimWorld Wiki, "Raid points" and "Cassandra Classic": [rimworldwiki.com](https://rimworldwiki.com/wiki/Raid_points); Tynan Sylvester (Ludeon Studios), "The Simulation Dream", 2013: [tynansylvester.com](https://tynansylvester.com/2013/06/the-simulation-dream/) | Opened |
| Rim War: warbands that are the raids; players' reports of daily raids, or none | Torann's Rim War, its description read on a mirror: [top-mods.com](https://top-mods.com/mods/rimworld/gameplay/5288-rim-war.html); its players' comments on Steam: [steamcommunity.com](https://steamcommunity.com/sharedfiles/filedetails/comments/2222935097) | Opened. Its code was not read. The cost figure is from a search excerpt, not opened |
| Starsector's crises, each with a cause; comply, resist or bribe | The Starsector Wiki, "Colony threats": [starsector.wiki.gg](https://starsector.wiki.gg/wiki/Colony_threats) | Opened. Fractal Softworks' own posts would not load |
| Factorio: pollution spent to send an attack; a rendezvous before it | The official Factorio Wiki, "Enemies": [wiki.factorio.com](https://wiki.factorio.com/Enemies) | Opened |
| Alien: Isolation's two minds | Tommy Thompson, quoting Andy Bray of Creative Assembly, Game Developer, 2017: [gamedeveloper.com](https://www.gamedeveloper.com/design/the-perfect-organism-the-ai-of-alien-isolation) | Opened |
| Long War 2: a hidden clock found early or late | UFOpaedia, "Infiltration (LW2)": [ufopaedia.org](https://www.ufopaedia.org/index.php/Infiltration_(LW2)) | Opened |
| Bannerlord's lords "following the same rules and restrictions as the player" | Catherine Daro, GameSpace, on TaleWorlds' campaign AI blog: [gamespace.com](https://www.gamespace.com/all-articles/news/mount-blade-ii-bannerlord-campaign-ai-dev-blog/) | Opened, second-hand. TaleWorlds' page refused |

### Real history

| What it supports | Who, and where | How it was read |
| --- | --- | --- |
| The Toyota War | Wikipedia, "Toyota War", citing Kenneth Pollack and Mario Azevedo: [en.wikipedia.org](https://en.wikipedia.org/wiki/Toyota_War); J. Greenwald, *Time*, 21 Sept 1987: [time.com](https://time.com/archive/6710401/disputes-raiders-of-the-armed-toyotas) | Opened. Wikipedia is the only full account read |
| The Long Range Desert Group's road watch; the raid on Sidi Haneish | Wikipedia, citing Gavin Mortimer and Ralph Bagnold: [Sidi Haneish](https://en.wikipedia.org/wiki/Raid_on_Sidi_Haneish_Airfield), [the group](https://en.wikipedia.org/wiki/Long_Range_Desert_Group) | Opened. No primary account read |
| Convoy ambushes and gun trucks in Vietnam | Richard Killblane, US Army Transportation Branch historian, "Ambush at Ap Nhi", 2008: [army.mil](https://www.army.mil/article/12424/ambush_at_ap_nhi) | Opened. His book *Circle the Wagons*: not opened |
| Rhodesia's Fireforce | J.R.T. Wood, "Fire Force: Helicopter Warfare in Rhodesia 1962–1980": [jrtwood.com](https://www.jrtwood.com/article/fire-force) | Opened |
| HMAS *Sydney* and *Kormoran* | The Western Australian Museum: [museum.wa.gov.au](http://museum.wa.gov.au/explore/sydney/history-hmas-sydney-ii/battle-hsk-kormoran/) | Opened. The Navy's own page refused |
| Radio direction finding against U-boats | Geoffrey B. Mason, "HF/DF", 1992, hosted on naval-history.net: [naval-history.net](https://naval-history.net/xGM-Tech-HFDF.htm) | Opened |
| Cold War submarine hunting: arrays, probability areas, trails held and lost | Owen R. Cote, *The Third Battle* (US Naval War College, Newport Paper 16), a copy hosted by the Federation of American Scientists: [man.fas.org](https://man.fas.org/dod-101/sys/ship/docs/cold-war-asw.htm) | Opened. A boat turning to listen behind her: no source opened |
| RAAF Orions tracking Soviet submarines from Butterworth | Wikipedia, "Operation Gateway": [en.wikipedia.org](https://en.wikipedia.org/wiki/Operation_Gateway) | Opened. The Air Force's own page refused; not used in a row |
| The Tanker War; a minelayer caught at it | "The United States Navy in Desert Shield/Desert Storm", hosted by the US Department of Defense's GulfLINK: [gulflink.health.mil](https://gulflink.health.mil/histories/db/navy/usnavy_018.html); Wikipedia, citing David Crist: [Operation Earnest Will](https://en.wikipedia.org/wiki/Operation_Earnest_Will) | Opened |
| Hunting air defences: Wild Weasels; the Bekaa Valley | John Correll, "Take It Down!", 2010: [airandspaceforces.com](https://www.airandspaceforces.com/article/0710weasels/); Rebecca Grant, "The Bekaa Valley War", 2002: [airandspaceforces.com](https://www.airandspaceforces.com/article/0602bekaa/) | Opened |
| The Coastwatchers: a watcher on the attacker's route turns surprise into warning | R. Hardman VK4XH and C. Sagers KD5ZON for the ARRL, 2009: [arrl.org](https://www.arrl.org/news/behind-enemy-lines-an-amateur-radio-operator-rsquo-s-amazing-tale-of-bravery); ANU Press, *Solomon Islanders in World War II*: [press-files.anu.edu.au](https://press-files.anu.edu.au/downloads/press/n4039/html/ch02.xhtml) | Opened. Not used in a row; kept for whoever builds FA58 |
| The Confrontation at sea; HMAS *Vampire* | Ross Francis, *Naval Historical Review*, 2003, hosted by the Naval Historical Society of Australia: [navyhistory.au](https://navyhistory.au/confrontation-the-campaign-widens-ran-participation-1964-66/); the Australian War Memorial: [awm.gov.au](https://www.awm.gov.au/articles/event/indonesian-confrontation); Wikipedia, "HMAS Vampire (D11)", citing Shaw: [en.wikipedia.org](https://en.wikipedia.org/wiki/HMAS_Vampire_(D11)) | Opened. *Vampire*'s part rests on Wikipedia's account of Shaw's book; the Navy's and the museum's pages refused |
| Warning from the build-up, and the lull before | Cynthia Grabo, "Strategic Warning: The Problem of Timing", the CIA's *Studies in Intelligence*: [cia.gov](https://www.cia.gov/resources/csi/static/Strategic-Warning.pdf) | Opened. Her book *Anticipating Surprise*: not opened |
| The Border reivers and the hot trod | Wikipedia, "Border reivers", citing J.W. Armstrong: [en.wikipedia.org](https://en.wikipedia.org/wiki/Border_reivers); P. Nicholson, after the *Leges Marchiarum*: [reivers.info](https://reivers.info/the-border-laws/) | Opened. The two differ on the six-day limit |
| Sensors on the Ho Chi Minh Trail, and how they were fooled | John Correll, "Igloo White", 2004: [airandspaceforces.com](https://www.airandspaceforces.com/article/1104igloo/) | Opened. Not used in a row; a caution for FA29's gather stage: sensors are fooled by false triggers and new roads |

### Our own records and code

Every row cited from another record was checked against that record's status line on 15 Dec 2026. Code was read in this repository's
`src/` and, for the game and other mods, with `scripts/query-code.py`; nothing of another author's was run, and none of their code is
copied here. The save's figures came through the save index, read-only.

**Linked from [bombs from the ramp](../aircraft/ramp-bombs.md)** (29 Dec 2026, design only): FA49: no raider carries a very large bomb, whatever their aircraft [O].

**Linked from [protection for our aircraft](../aircraft/aircraft-protection.md) and [the AC-130U Spooky II](../aircraft/vehicle-ac130u.md)** (29 Dec 2026, design only): FA74: a gunship is one of the "aircraft" a commander remembers killing his people, so FA75 may aim his next plan at her; those records add no rule of their own for it. **A gap they found**: no row here keeps a town's own guns or shoulder-launched missiles (RD12 is designed, not built), so today the only thing a plan could bring that reaches a gunship is a battery, and it must be in the town's real pool (FA38). FA49: whether raiders ever bring a Spooky II is card `gs-raiders-fly-her`; raiders already bring gunships in raids through the VehicleRaid lists (VR7, VR10), with no setting of ours.

**Linked from [attack runs and sorties](../archive/aircraft-attack-runs.md)** (23 Dec 2026, design only): FA49: enemy air strikes fly the same kinds of run, drawn for the player only once seen; slice `fa-s7` waits on `ar-s2` (built). A missile of theirs finds our radars by `GroundSeekers`, which already leaves them be while RD17's setting is off; our jammers' own setting is still to be asked. **Linked from [the F-35B](../aircraft/vehicle-f35b.md)** (23 Dec 2026, design only): FA52: a parked jet is the richest target a raid on aircraft has; FA37 and FA46, the kept motor pools and airfields, are where every aircraft she fights comes from (JA rows).

**Linked from [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md#what-each-other-record-gains)** (24 Dec 2026, design only): reasons "poisoned" and "cut off", the works as a kind of target, and learning by assay. That record's cards were answered on 24 Dec 2026; rows here change with the slice that builds them.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV51, SV65, SV80 and SV83: a questioned mind as one more way of learning; an enemy who returns remembering; raiders who have really seen the matrix. **FA34 (asking those who know) is in no piece of this record's list**: [slice `sv-s19`](../other-mods/altered-carbon-plans.md#asking-a-mind-and-the-trial-sleeve-sv-s19-and-sv-s20) plans it for prisoners and stacks alike (28 Dec 2026).

**Linked from [D'thorga Genomes](../medical/genomes.md)** (29 Dec 2026, design only): at FA22, two proposed ways of learning: "read from a body" (who a raider was, and who their kin are; GN25, GN26) and, under "Others deal as you do", theirs of ours. At FA16: a roll of genomes they have really seen is a prize (GN36). Its slice `gn-s12` comes after `sv-s19` and `sub-wm-s1`, which change the same `Knowledge.xml`.

**Linked from [research, letters and payback](../mail-and-data/research-letters-and-payback.md#what-each-other-record-gains)** (29 Dec 2026, design only): FA87's letter from a commander would draw on the one budget for unasked mail, so `fa-s8` comes after `rw-s1`. News a researcher passes on (RW18) and what a prisoner's town was researching (RW11) are ways of learning beside FA21 and FA22.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): a truer source for what each side knows: each fact would say which sources support it and how old they are (SI31), and reading traffic becomes one rule for every ear (SI28). Two sketches of list `fa` gained a wait on 29 Dec 2026: `fa-s7` on what they could know of our convoys (SI47), and `fa-s8` on a commander's hand on the net (SI22). Direction finding files its facts under the player's faction while plans use the Colony [C]; SI35 gives the two one name, with a migration. No row here changes. **Planned since, the same day** ([the traffic ledger](../signals-and-defence/signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026), slice `si-s1`, not built): a plan will also tell when it reaches a stage, by one event in `AttackPlans`, so that its town's radio traffic can be written down. When, how and whether a plan moves stays as it is.

**Linked from [where our mods keep the clock](storyteller-timers.md#checked-against-the-other-designs)** (29 Dec 2026, a list and the owner's answers; nothing built): by card the owner chose to hand to the storyteller the raid on a repeater mast (slice `st-s2`), and mail read by enemies and a prisoner's call home (slice `st-s3`). **The last two are among the exceptions this record lists as the owner's own**, so the card `st-own-act` asked the owner to confirm, and they did the same day: "Hand both over, as I answered". **Both are built since** (Radio 0.615.0 and 0.616.0): `st-s3` ended two of FA111's six forced raids, with the call as a cause (`AttackReasons`) and the opened report as a way of learning (FA22); a caravan read of has an ambush event of its own, which the storyteller picks. FA41's "only disabled" for a far site is not decided there: the mast's loss stays as it is until `fa-s7`. The debt collectors' visit is kept, as a promise with a date. No row here changes.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (22 Dec 2026):** rows FA1 to FA124 designed. The owner's three card answers of 15 Dec 2026 are recorded
[below](#the-owners-choices-15-dec-2026), and so are the seven answers to the cards this record raised ([the cards](#the-cards)); no card
waits. **Slice 1, the knowledge kit, is built** (the owner's go of 15 Dec 2026: "Create a handoff for another session to start slice 1";
[the hand-off](../archive/faction-attacks-handoff.md); [as built](#slice-1-as-built-15-dec-2026)): D'thorga Framework 0.700.0 and Signals and Society
0.485.0, with radars heard, satellite pictures and found emitters' fixes moved onto it and nothing changed in play. Its before and after
measurement waits for the owner's word on a recording. **The first half of slice 2 is built** (15 Dec 2026, by card: "The independent part
now"; [its hand-off](../archive/faction-attacks-slice-2-handoff.md); [as built](#slice-2-first-half-as-built-15-dec-2026)): D'thorga Framework 0.701.0
(FA10, FA11, FA12, FA14, FA15, FA19 by time and by the thing given back, FA20, FA82's first half, FA83 without its commander) and Signals and
Society 0.486.0 (FA13 as the war named, FA17, FA18 as the cause only). A raid from an enemy with a town says why it came; one card waits
(where the raids' accounts are shown). **The second half of slice 2 is built** (the owner's go of 15 Dec 2026: "I want you to create a new
session where you work on the next several slices, as far as you can go, without my input until I wakeup next";
[as built](#slice-2-second-half-as-built-15-dec-2026)): D'thorga Framework 0.709.0 and Signals and Society 0.489.0 (FA16, FA22's "carried home
by a raid's survivors", FA82's "what the colony saw"). FA18's aim moves to slice 3's one aiming step (FA119). **Slice 3's first step is built** (the same go; [its hand-off](../archive/faction-attacks-slice-3-handoff.md) has the rest;
[as built](#slice-3-first-step-as-built-15-dec-2026)): D'thorga Framework 0.710.0, plans that look, gather and ripen, and a ripe plan
becoming the raid's home (FA1, FA2, FA3's home, FA5, FA7, FA8), with the setting **Enemies plan their raids**, on. **The rest of slice 3 is
built** (the owner's go of 15 Dec 2026: "Get another session going with Slice #3"; [as built](#slice-3-steps-2-to-5-as-built-15-dec-2026)):
D'thorga Framework 0.714.0 and Signals and Society 0.492.0, the colony learning of a plan (FA32, FA33), the threats it knows of and each
faction's last raids in Your colony's wars (FA35, FA84, FA82; the owner's two cards), one aiming step (FA119's first half) and an attack on
the gathering town spoiling its plan (FA29, FA36, until slice 4). **FA18's aim is built** (card `fa-plan-aim`, owner's choice, 15 Dec 2026: "Go for the
stores, then assault"; [as built](#fa18s-aim-as-built-15-dec-2026)): D'thorga Framework 0.716.0 and Signals and Society 0.494.0. **Slice 4 is
built** ([its hand-off](../archive/faction-attacks-slice-4-handoff.md); [as built](#slice-4-as-built-19-dec-2026)): step 1, a town's motor pool
kept (FA37), is built in D'thorga Framework 0.799.0 and Signals and Society 0.524.0; step 2, raid vehicles only from it (FA38), in
Framework 0.800.0; step 3, air assaults only from a town's aircraft in reach (FA46), in Framework 0.801.0; step 4, means lost
slowing or ending a plan (FA29, FA36), in Framework 0.802.0. **Slice 6, the tools, is built** ([as built](#slice-6-the-tools-as-built-19-dec-2026)): the plans
report and the save checks' new names in phobos-modkit 1.290.0, seven save checks, the attack plan replay, and the Plans page in D'thorga
Companion 0.199.0; the replay is recorded as built under D'thorga Framework 0.804.3 (card `fa-s6-replay-mark`), which finishes slice 6, and a ripe plan waits 40 days, not 20, from the same version (card `fa-s6-figures`). Slice 4's five figures stay as built (card `fa-s4-figures`). Towns that already keep vehicles take up new kinds from Framework 0.856.0 ([as built](#new-kinds-reach-old-towns-as-built-22-dec-2026)), trading one every 15 days from 0.857.1 (card `fa-pool-trade-days`). **Slice 5, move is the hold, is built** ([as built](#slice-5-move-is-the-hold-as-built-23-dec-2026)): D'thorga Framework 0.861.0 and Signals and Society 0.544.0. **Slices 4 to 6
(the motor pool and the way in, move is the hold, the tools) have the owner's go** (card `fa-later-slices-go`,
19 Dec 2026: "They have my go", confirming that the overnight go of 15 Dec 2026, "Slices 2b to 6", covers them; [who chose
what](#who-chose-what)). **The listening post at a repeater mast (RC11 of [rtg-carried.md](../archive/rtg-carried.md)) is no longer part of slice 3**
(the owner's yes of 19 Dec 2026, to move it out as its own session): it is a slice of its own, `fa-s9`, after slice 3, built on 23 Dec 2026 in Signals and Society 0.545.0
([as built](../archive/rtg-carried.md#as-built-the-listening-post-rc11-rc17-to-rc24)), its four cards answered and its go given the same day ([the order of slices](#the-order-of-slices-for-generation-1)); slice 3 is
built without it, and slices 4 to 6 no longer wait on it. What comes after them (the four Ex rows and commanders) waits for the owner's go. **Since 19 Dec 2026 the slices and how far each has come are kept in `config/designs/fa.json`** (slice dp-s5), which `design-progress list` reads; this line stays for a person.

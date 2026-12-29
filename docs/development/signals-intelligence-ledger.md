# The traffic ledger: slice `si-s1` (29 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 (Framework 0.1002.0, Signals and Society 0.608.0). [As built](#as-built-30-dec-2026) says where
the build differs from the plan below it. Test rows 3640 to 3642.

This is the plan for rows **SI1, SI2 and SI35** of [signals intelligence](signals-intelligence.md): keep a true list of what goes over the
air, make its kinds data, and give "what the colony knows" one name. Its slice is `si-s1` in `config/designs/si.json`.

Labels: **[O]** the owner's words or choice · **[A]** the agent's assumption or figure, for the owner to revise · **[C]** read in our code on
29 Dec 2026 · **[M]** measured in the owner's save of day 1,302, read-only.

## Read this first

- **The player sees nothing new** from this slice by itself. No line, no letter, no alert, no screen, no setting. Every ear built today goes on exactly as it is. The
  list exists so that `si-s2` and later can read it.
- **Nothing ticks.** An entry is written when something happens, and read when something asks.
- **Only trade is worldwide today.** Flights, caravans and ships are made near the colony alone [C]. A satellite over far country will hear
  trade calls and little else, and that is the truth of the game as it stands.
- **One parked handoff sits beside it.** `rw-s6` replaces `config/save-lists.json` whole, and refuses to land if that file has changed:
  [what to do about it](#the-parked-handoff).
- **The knowledge change (SI35) is wider than the record said**: the submarine's sonar files under the player's faction too, and a watch
  station's own card reads by that name. Moving one without the other would empty the card with no error.

## As built (30 Dec 2026)

All three pieces went in as one commit, since the rename, the store and its writers share files and a version.

**Where the plan left a choice, the build chose** [A, for the owner to revise]:

| The question | What was built |
| --- | --- |
| Whose radio does a party or a ship carry? | Its town's own mix and strength, as the rule that finds it by radio already says (LR34). A raid, scouts and fighters carry the field set on their town's bands, as a raid's net does (NR1) |
| When is a message "sent"? | When it really goes. One that waits for a band is on the air at the hour it gets one, never at the hour it was written. After **24 hours** it is not sent at all |
| How are a net's two bands picked? | From up to **3 pairs** of the side's own towns, on days 3 and 11 of the quadrum, at 9, 12 and 15 hours for the day band and 21, 0 and 3 for the night band, by the sender's clock. The usual sky only: no storm, flare or jammer |
| Two ends on one tile? | They count as **2 km** apart |
| A flight's calls | A run of 24 a day that says goodbye only if it lands |
| A zone call that was seen through | Written too. It was sent, whoever believed it |
| Which quadrum is a deal struck in? | The one after the quadrum the book counts it from, since the book is settled as a quadrum closes |
| How far back can trade be read? | This quadrum only. The last one's deals may be gone from the book |

**What the build found that the plan did not say:**

- **A ship needed one changed line of her own.** She is named and looks at the sea only after she is put on the map, so `SeaTravellers.Send` now tells of her itself, once she is ready.
  One held in port by weather reports when she sails.
- **Orders to fighters are heard only close by.** The fighters gather at their own town, so by the plan's rule they talk on VHF or UHF. That is what the listening post hears today, and no satellite or far listener will.
- **Two of the three save checks changed.** The check language cannot compare two saved lists, nor say which faction is the player's. So one asks that no gathering is open for more than
  **30 days** (the longest a plan can take is 3 days and 2 more for each hundred tiles), and one that every entry ends after it began. The rename is held by unit tests and the code guard.

**Cost:** nothing ticks. The save grows by the list alone. **No setting was added.**

## What was checked first

| The record left open | The answer | How |
| --- | --- | --- |
| Do enemy radar sites exist with default settings? | **No.** They are in use only with "Enemy air defences fire at your aircraft" (with Vehicle Framework) or "Help from other factions can be shot down on its way" on, and both start off. The inference was right: with the usual settings the world's direction finding has nothing to hear | [C] `WorldComponent_PhobosSkies.InUse`; both defaults in `FrameworkMod` |
| Do they exist in the owner's game? | **Yes.** Both settings are on there. The save holds 10 watch stations of four factions, and 15 towns known to have missiles. The colony has listened out none of them yet | [M] `query-save.py sql` |
| Has `fh-s3` moved the Operations and Computing folders? | **It is settled, and nothing waits on it.** Operations moved to the Framework's world part (`src/PhobosFramework.World/Operations/`, Framework 0.957.0, merged into `fh-s6`). Computing stays in the core, by the owner's card `fh-computers-kit` of 28 Dec 2026 | `config/designs/fh.json`; `framework-homes.py folder Computing` |

**So ordinary radios matter more than the record thought**: for most players they are the only thing the world's direction finding could
ever hear. That is `si-s2`'s row SI3, and it stands on this ledger.

## What one gathering looks like in it

An example, with days made up for it. A faction plans an attack on the colony. Today the listening post reads the plan's stage and says "busy". With the ledger, the town really
is busy:

| When | What the game does | What the ledger gets |
| --- | --- | --- |
| Day 1 | The plan begins: they look | One short order to the scouts |
| Day 4 | They gather | A **run** opens: 12 messages a day between the town and its fighters |
| Day 13 | They are ready | The run closes, and nothing opens. **The quiet is the absence**, as the listening post hears it today |
| Day 15 | The raid sets out | One report from the raiders to their town |

**And it stands out by arithmetic.** The town's usual is its trade [M]: the middle town of the 469 has 21 deals running, so about two calls
a day. The busiest has 147, so about fifteen. Twelve more a day is loud in the first town and less than a doubling in the second: **a great trading
town hides its gathering better**, and nobody wrote that rule.

## An entry

One entry is a **call** (it happened once) or a **run** (it goes on, so many messages a day, until something ends it). A run is why nothing
has to tick: a gathering may last 13 days [M], and one instant could never be heard as busy.

| Field | What it holds | Why it is needed already |
| --- | --- | --- |
| Number | Its own, never used twice | The fixed time of each message in a run is worked out from it, with no dice |
| Sent, until | Two ticks; "until" stays open while a run goes on | Everything |
| Messages, seconds | How many (in all, or a day), and how long each is | Depth for breaking (SI24); short sendings are hard to hear (SI46) |
| Kind | The kind's Def name, kept as a word | A mod taken away leaves the entry readable |
| Sender | What sort of end it is (town, party, ship, flight, raid, home), its number, its name then, its faction's number | "Their forces by ear" (SI30); a town gone since still has its name |
| Says it is | The faction it claims to be, when that differs | **Enemy scouts already do this** (EB1, built) [C]. Dummy nets, a captured net and the radio game need the same field (SI50 to SI53) |
| Receiver | The same four | The net picture (SI29) |
| Place | The tile it was sent from as it was then, with its layer | A caravan is elsewhere tomorrow; orbit and other planets are other layers |
| Set, watts, mode | The sending radio's Def, its power, and how it sends | How strong it is at an ear is the one link sum over these, never saved. Fingerprints (SI23) are of the set |
| Band | The band of its first message; empty when none carried | [Nets and bands](#nets-and-bands) |
| Protection | The level's Def name | SI21 |
| The event behind it | What sort (a plan, a flight, a trip) and its number. **Hidden: nothing shows it until traffic is read** | SI7; "never show what a crew could not know" [O, 10 Nov 2026] |

**Not in it:** strength, bearing, who heard it. Those belong to an ear, so to the intercept file of `si-s2`.

**Everything is a plain number or a word**, never a link to a thing in the world, so nothing breaks when a town falls or a mod is removed.

## Kinds of traffic

Each is a Def (`PhobosTrafficKindDef`), so a modder adds one in XML. Every figure is [A].

| Kind | Written when | From, to | How much | Net |
| --- | --- | --- | --- | --- |
| Scouts sent | A plan begins to look | Town, its scouts | One message, 30 s | Command |
| Gathering | A plan begins to gather; closed when it stops | Town, its fighters | A run, 12 a day, 40 s | Command |
| Raid under way | A plan strikes | Raid, its town | One, 30 s | Command |
| Stood down | A plan is given up | Town, its fighters | One, 20 s | Command |
| Flight | A flight sets out, if its kind carries a radio | Flight, the town it leaves and the one it nears | Leaving, one an hour on the way, arriving; 8 s | Air |
| Zone call | A flight calls the colony's air zone (AZ3, built) | Flight, our home | One, 10 s | Air |
| Party on the road | A caravan leaves; closed when it arrives | Party, its town | A run, 1 on leaving, then 1 a day, 30 s | Supply |
| Ship at sea | A ship sails; closed when she is home | Ship, her port | A run, 1 on leaving, then 2 a day, 30 s | Sea |
| Trade call | **Never written**: read from the deals the game already keeps | Buyer, seller | 3 messages in the quadrum a deal is struck, 1 in each later quadrum it runs; 60 s | Trade |

- **What carries no radio writes nothing**: a strike, a rocket, a missile and an interceptor have none in their Defs [C]. Silence is honest.
- **A town with no radio writes nothing**, by the same question every reach already asks (`SettlementRadios.EndOf`).
- **Each kind also says what reading it could teach** (who, where, when, what goods), as words for `si-s3` and `si-s6`. Nothing uses them yet.
- **Trade is read, not copied**, by the rule that what can be worked out is never saved (`src/AGENTS.md`). The owner's save holds **5,253
  running deals** [M]; a quadrum's 1,000 to 1,800 new ones are all settled in one tick. Written down they would fill the list and be the same
  facts twice. Each call's hour is worked out from its deal, the same after every load. [O, card `si-ledger-deals`: "Read from the deals already kept"]

**Kinds that come later, each as data and one line at its own event:** a raid's own chatter (NR4, NR10, `si-s2`); numbers stations (NS2,
`si-s3`); halls' orders (IN48, `wi-s6`); another faction's launch by its telemetry (`lc-s8`); a war's front (client states); a stored mind
cast across the world (`sv-s5`); a heard genome (`gn-s3`); a distress beacon (`sv-s6`); our own calls (`si-s11`); a dummy net (`si-s16`).

## Levels of protection

Five Defs (`PhobosTrafficProtectionDef`), in order: **in clear · code words · code book · cipher machine · one-time pad**.

- Each says the least technology level that uses it, and whether it can ever be broken. The pad never can [O, card N2: "Logs, then a pad"].
- An entry takes the lower of what its kind asks for and what its faction can do [A]. Flights are always in clear, so a tower understands.
- **Nothing reads a level until `si-s6`**, which also decides how industry, wars and carelessness move it.

## Nets and bands

**A net** is the sender's faction and the kind's net word (command, supply, air, sea, trade); between two factions, the pair and the word.
It is worked out, never saved. Its exact frequency inside a band is worked out from the same key, so a listener finds a net where it was
yesterday.

**Each net keeps a day band and a night band** [O, card `si-net-band`: "A day band and a night band"], and two things hold beside it:

- **Near ends talk on VHF or UHF** when that carries between them, by the one link sum. So a faction's close towns are never heard from far
  away, and only its long links are on shortwave.
- **The air band is for flights alone**, or the sum would pick it for a town's trade.

**How the two work**: they are picked for the net once a quadrum from the bands its sets have, and each
message takes the better of the two at that hour. When neither carries, it waits. Real circuits worked much like this: ITU-R's report on fixed shortwave
systems describes a planned schedule of frequency changes through the day, from which the operator would "select the best frequency from the
limited set available" ([Report ITU-R F.2061, 2006](https://www.itu.int/dms_pub/itu-r/opb/rep/R-REP-F.2061-2006-PDF-E.pdf), read 29 Dec 2026).
Two bands, chosen by our own sum, are our simplification.

**What each answer on the card costs**, from the [intercept desk's mock-up](https://claude.ai/artifact/PZPukTwYD9BN2b2sL2FqNQ) (private to the owner;
its source is kept outside git, at `mockups/intercept-desk` in the owner's folder for project data). This is a sum, not seen in play: one
invented region, one faction's trade net (three pairs of towns, 296 deals in eight days), 100 sunspots, and somebody listening round the
clock on the net's best single band, by our own link sum. Where two figures stand together, they are winter · summer.

| Which band | Its bands, winter | Hours a day it can be heard | Deals heard | Deals that waited an hour or more |
| --- | --- | --- | --- | --- |
| **A day band and a night band** (chosen) | 40 and 17 m | 13 · 10 | 119 · 112 | 47 · 35 |
| Whatever carries best | six, 80 to 15 m | 8 · 7 | 53 · 45 | 2 · 0 |
| One fixed band | 40 m | 15 · 14 | 194 · 252 | 111 · 121 |

**One fixed band is the easiest to listen to, and waiting is its price.** The best of all bands is the reverse. Two bands lie between.

**The two are picked once a quadrum, not each day** [A]: picked daily, the sample's summer day band went back and forth between 20 and 17 m,
and nobody could have learnt it. A quadrum is also how often keys change (SI25), and the pick is worked out from the quadrum's number, so
nothing more is saved.

**A party needs its near set as well** (the same run): with only a back-carried shortwave set, 8 tiles from its town, no shortwave band carried it
at any hour. So a party carries what its town has, as a raid's net does (NR1), and the near set comes first.

Only the first message's band is saved. A 13-day run crosses 13 nights, so every later hour is worked out when an ear asks.

## Who writes it

```mermaid
flowchart LR
    P[A plan reaches a stage] -->|new event, world part| L[(Traffic ledger, Signals and Society)]
    R[A caravan or ship sets out] -->|new event, world part| L
    F[A flight goes up, or calls our zone] --> L
    D[(The deals book, saved already)] -. read when asked .-> Q[What was on the air here, then?]
    L --> Q
    Q -. si-s2 and later .-> E[An ear]
```

| Writer | The one place it hooks [C] | Note for the build |
| --- | --- | --- |
| Plans | `PhobosAttackPlan.Reach`: every stage change passes it | The first stage is reached **before** the plan has its number (`AttackPlans.Make`), so that one is told after `AddPlan` |
| Caravans and ships | `RoadTravellers.Send`: `SeaTravellers.Send` goes through it | Closed by the `Arrived` calls Signals and Society already has. A run whose sender is gone counts as ended |
| Flights | `GameComponent_PhobosSky.Add`, and where a flight is taken off | One shot down stops sending there |
| Zone calls | `AirZones.Saw` | The one writer that fills "says it is" today |
| Trade | None: `WorldIndustry.Book()` | Off where world industry is off, and then towns have no usual. `si-s3` must say so rather than call every town busy |

**Its home is Signals and Society** (`src/PhobosRadio/Traffic/`), since every writer and reader is there today. It moves to the world part in
the change that gives it a second mod's writer (`external/phobos-modkit/rules/libraries.md`). The world part gains two small events and
nothing else of the ledger.

**Our own calls go in the same way, and nothing writes them yet** [A]. The shape has a home as a sender and a test proves it; the writer comes
with its first reader, `si-s11` (what we leak).

## One name for what the colony knows (SI35)

Today what the colony learns of a plan of attack (from a picture, a net, a listening post) is filed under **the colony**; direction finding and
the sonar file under **the player's faction** [C]. The same knower has two names, so a page asking for all the colony knows would miss half.

- **The colony is the one name.** `Known.Of(faction)` answers the colony for the player's faction, so all its callers are right at once.
- **`Known.FactionOf(fact)` answers the player's faction for a colony fact.** Without this a watch station's own card, which tells how the
  colony learned of it, would go blank.
- **Old saves are converted once on loading**, and doing it twice changes nothing. Where both names held the same fact by the same way, the newer stays. Facts
  learned in **different ways are never merged**: each way is a source, and spending a source (SI39) needs them apart.
- **The rename is game-free**, in `KnowledgeRule`, with tests.
- **A code guard** (`config/code-guards.json`) keeps it so: a faction's knower is made by `Known.Of` alone. Two places keep their own, with
  the reason written: the old radar list's hand-over, and an unknown hunter.
- **In the owner's save it converts nothing** [M]: its 19 facts are the colony's or other factions'.

## The saved list

`GameComponent_PhobosTraffic` saves one list, `PhobosTraffic_Entries`. Keys start `PhobosTraffic`, and none is ever renamed.

- **An entry in `config/save-lists.json`**, named `traffic`: "What has gone over the air in the world, who sent it to whom, and is it still
  going on?" Then `python scripts/query-save.py lists traffic` reads it, also after a power cut. Trade calls are not in it, since they are not saved.
- **Two limits** [A]: the latest **200 entries a faction**, and nothing older than **60 days**. An open run never goes. The oldest go first,
  and only as something new is written.
- **An older save starts empty.** A gathering already under way when the mod is updated is not written after the fact; it ends within two
  weeks, and nothing reads the ledger before `si-s2`.

**How big it gets**, with the owner's settings (flights Many, caravans and ships Some) [M for the plans; A for the rest, measured on the first build]:

| | A day | Kept over 60 days |
| --- | --- | --- |
| Plans' stages | 0.5 | 30 |
| Flights | about 8 | 480 |
| Caravans and ships | about 3 | 180 |
| **All** | **about 12** | **about 700, so 0.6 MB of a 420 MB save** |

With the default settings it is about half that. Were all 41 factions of that save [M] at their limit, it would be 8,200 entries and about 7 MB.

## The pieces

Planned as three commits; built as one.

| Piece | What | Mods it raises |
| --- | --- | --- |
| `si-s1.1` | One name for what the colony knows (SI35) | Framework |
| `si-s1.2` | The ledger, its saved list, the kinds and levels as Defs, the game-free rule and its tests (SI1, SI2) | Signals and Society |
| `si-s1.3` | The writers, and trade read from the deals (SI1) | Framework, Signals and Society |

**Files:** `src/PhobosFramework.World/` (`Knowledge/GameComponent_PhobosKnowledge.cs`, `Rules/KnowledgeRule.cs`, `Operations/AttackPlans.cs`,
`WorldMap/RoadTravellers.cs`); `src/PhobosRadio/` (new `Traffic/`, new `Physics/TrafficRule.cs`, `Services/LivingSky/GameComponent_PhobosSky.cs`,
`Services/AirZones.cs`, `Services/LivingGround/`); new `mods/PhobosRadioFramework/Common/Defs/Radio/Traffic.xml` and its Keyed file;
`config/save-lists.json`, `config/code-guards.json`, `config/checks.json`, `tests/test_save_list_keys.py`.

**Version numbers and test rows are taken on the claims board when it is built**, not now.

## What each row costs

| Row | To run | In the save | To keep up |
| --- | --- | --- | --- |
| **SI1**, writing | Nothing between events. For each entry one link sum (as one hop of mail takes) and a walk of that faction's entries, 200 at most: about 12 times a day | About 0.6 MB in the owner's game | One line at each new kind's event |
| **SI1**, trade read | Nothing until something asks. Then one walk of the deals, once a quadrum, kept in memory: 5,253 in the owner's game | None | None: the deals are kept already |
| **SI2** | Fourteen small Defs, read as the game starts | None: names are kept as words | A kind added is a Def |
| **SI35** | Once on loading, a walk of the facts (19 in the owner's save). After that, one comparison each time a faction is asked for | None | The guard holds it |

**Measured when built**, with `python scripts/perf.py sections` in the next recording the owner makes for anything else. No recording is asked for.

## The four questions

- **It lets** every later ear hear something true.
- **It stops** two things: the pretence that all transmit always, once `si-s2` reads it, and two names for one knower, at once.
- **It changes** nothing the player does yet. Said plainly: **by itself this slice gives the player nothing**. It is worth building only if
  `si-s2` follows it.
- **Noticed by** nobody, by choice: it is watch only.

**Risk: none to the colony, so no setting.** The risk is to a save, and it is small: one new list, and one conversion that is safe to run twice.
The mod taken out leaves one unknown component, as any of ours does.

## What later generations find ready

| Generation | What it needs from here | Where it is |
| --- | --- | --- |
| 1, every ear writes a file (`si-s2`, `si-s3`) | True traffic, busy and quiet from counting | Runs, and "until". **The file copies the facts of the event it heard**, never only its number: a plan is forgotten in time, and an old log must still pay (SI26) |
| 2, know the nets | A net's name and frequency that stay the same; the hours it is on | The net's key; message times that never change on loading |
| 2, how sure we are | Which sources taught a fact | One fact for each way of learning, never merged |
| 3, breaking | How much was sent on one key, and when | Messages, seconds and ticks. A key lasts a quadrum (SI25), so the date gives the key |
| 3, spending a source | Which events only one source could explain | The event's number on the entry and in the file |
| 4, dummy nets, a captured net, decoys | An entry that says it is another | "Says it is", and a kind of event for a dummy. An ear is shown the claim, never the truth |
| 4, their ears | Our traffic and theirs asked for in one way | A home is a sender like any other |
| 5, orders doubted (`f35-s16`), a mind at the key (`sv-s15`) | Whose hand it was | **Not held yet.** An operator is a field added then: an old entry without one reads as an unknown hand |
| 5, other planets, orbit | What is heard is already old | The place has its layer, and the tick is when it was **sent**; the ear adds the delay |

## What could go wrong

| What | What the plan does |
| --- | --- |
| Too much told, again | Nothing is told at all. For the same reason it leaves **no "seen in play" notes**, which show a line with that setting on: save checks prove it instead |
| A fault here stops a plan or a caravan | A writer that fails is caught and logged once; the plan and the trip go on |
| A mod's own faction, or a far-future one | Technology gives the level; no radio, no entry |
| A Def taken away | Names are words. A kind that is gone is kept in the list and heard by nobody |
| Playing with no other D'thorga mod | Signals and Society alone gives trade, flights, caravans, ships and plans. The Framework alone has no ledger |
| Someone reads the save to look ahead | They can: a gathering is in the list, as plans already are |

## What it changes in other designs

**Changed in the commit that brought this plan:**

| Where | The change |
| --- | --- |
| `signals-intelligence.md` | The untraced inference is now an answer; SI35 names the sonar; SI1 says trade is read |
| `config/designs/si.json` | `si-s1` is firm, in three pieces, with what it touches; its two stale waits are gone |
| `config/designs/wi.json`, `wi-s6`, and `world-industry.md` | Trade calls are on the air from `si-s1`, so IN48 adds the halls' orders as one more kind, never a second way to hear trade |
| `faction-attacks.md` | A plan will tell when it reaches a stage. Nothing about when, how or whether it does so changes |

**Changed by the build:** the line "Nothing records who transmitted what, and when" of the living page `systems/radio-links.md`; the direction-finding part of
`systems/radar-and-sensors.md`; as-built notes in the records above.

**Read and left alone** [C]: the listening post and its rule (`fa-s9`), the warning ladder (`fa-s10`), the satellite's log (`recon-satellites.md`), the
world's direction finding for the Prowler (`f35-s18`) and the gunship's radar being heard (`gs-s4`). The last two file by `Known.Of`, so SI35 serves them unseen.
The other factions' boats (`sub-s11`) hear by the sonar's rule, whose facts about others do not move.

### The parked handoff

| Handoff | Clash | What to do |
| --- | --- | --- |
| `rw-s6` (waits for the owner's word) | It replaces `config/save-lists.json` and `tests/test_save_list_keys.py` whole, and refuses if either changed. No other file in common: it edits how a ship is named and sent (`SeaTravellers.cs`, `GameComponent_PhobosSeaTraffic.cs`), while this hooks `RoadTravellers.Send`, which both go through | **Best: land `rw-s6` first.** Otherwise the build adds the same list to both its copies (its `base6` and `rw6` folders) and says so in its notes |
| `sub-wm-s5` and `sub-wm-s6` | None. They edit the ways of learning and what is known of arms, never the kit's own store or rule | **Landed on 29 Dec 2026** (Framework 0.981.0): nothing to do |

The landing script of `rw-s6` was read against `config/decisions.json`: it puts its card before the first, whichever that is.

## How it is proved

- **Unit tests** of the rule: a run's messages between two hours; the same hours after a load; closing a run; what goes when the list is full; a home as sender; the rename run twice.
- **Save checks** (`config/checks.json`), run by `query-save.py checks`: no gathering open for more than 30 days; no more entries than the limit allows; every entry ends after it began. Two are
  claims of a test row, so **those can be accepted by proof** from any later save. (The plan's own three could not all be written: [as built](#as-built-30-dec-2026).)
- **Three test rows** when it is built: the list fills as plans, flights and trips happen; an older save loads and a watch station's card still says how it was learned of; the
  listening post and the satellite say what they said before.
- One dev-mode action, in a file of its own, writes to the log what was on the air near a home today, trade included.

## The cards

Asked and answered on 29 Dec 2026, on D'thorga Companion's Decisions page. **An answer is not a go.**

| Card | Question | Options | The agent's lean | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `si-net-band` | Which band does another faction's net use? | A day band and a night band · whatever carries best of all bands · one fixed band for each kind | **A day band and a night band**: close to what operators did, and somebody who learns the two can hear the net. One fixed band is easier still, at the price of waiting | **A day band and a night band** |
| `si-ledger-deals` | How do the world's trade deals get on the air? | Read from the deals already kept · one line for each pair of towns · only near a home · leave trade out | **Read from the deals**: nothing is saved twice, and every town gets a usual to compare with | **Read from the deals already kept** |

## The agent's own choices, for the owner to revise

The figures in the kinds table; 200 entries and 60 days; that a raid party reports once; that ready means silence; that protection is the lower
of kind and faction; that our own calls wait for `si-s11`; that no "seen in play" note is left.

## What a next game would need

`TrafficRule` names no game: runs, message times, limits and nets are plain sums. A next game lists its own events and its own kinds.
The deals reader, the hooks and the saved list are RimWorld's.

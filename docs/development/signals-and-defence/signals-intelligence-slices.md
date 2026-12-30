# Signals intelligence: the first four slices, as built

**Status (30 Dec 2026):** built: the traffic ledger (`si-s1`), intercept files and raiders' radios (`si-s2`), the intercept desk and
other towns' newspapers (`si-s3`), and where they send from (`si-s4`). Tracking collars were left out by the owner.

This page holds the plans and the builds of the first four slices of signals intelligence. The traffic ledger keeps a true list of
what goes over the air. Intercept files are what the colony's radios, posts, vehicles and satellites make of it. The intercept
desk listens on purpose, and tells when a net is far busier than usual or has gone silent. The last part says where a station
sends from, by crossing bearings. The design they come from, and the slices still to come, are in signals intelligence.

**Parts of this page:**

- [The traffic ledger: slice `si-s1` (29 Dec 2026)](#the-traffic-ledger-slice-si-s1-29-dec-2026)
- [Intercept files: slice `si-s2` (30 Dec 2026)](#intercept-files-slice-si-s2-30-dec-2026)
- [The intercept desk: slice `si-s3` (30 Dec 2026)](#the-intercept-desk-slice-si-s3-30-dec-2026)
- [Where they send from: slice `si-s4` (30 Dec 2026)](#where-they-send-from-slice-si-s4-30-dec-2026)

## The traffic ledger: slice `si-s1` (29 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 (Framework 0.1002.0, Signals and Society 0.608.0). [As built](#as-built-30-dec-2026) says where
the build differs from the plan below it. Test rows 3640 to 3642.

This is the plan for rows **SI1, SI2 and SI35** of [signals intelligence](signals-intelligence.md): keep a true list of what goes over the
air, make its kinds data, and give "what the colony knows" one name. Its slice is `si-s1` in `config/designs/si.json`.

Labels: **[O]** the owner's words or choice · **[A]** the agent's assumption or figure, for the owner to revise · **[C]** read in our code on
29 Dec 2026 · **[M]** measured in the owner's save of day 1,302, read-only.

### Read this first

- **The player sees nothing new** from this slice by itself. No line, no letter, no alert, no screen, no setting. Every ear built today goes on exactly as it is. The
  list exists so that `si-s2` and later can read it.
- **Nothing ticks.** An entry is written when something happens, and read when something asks.
- **Only trade is worldwide today.** Flights, caravans and ships are made near the colony alone [C]. A satellite over far country will hear
  trade calls and little else, and that is the truth of the game as it stands.
- **One parked handoff sits beside it.** `rw-s6` replaces `config/save-lists.json` whole, and refuses to land if that file has changed:
  [what to do about it](#the-parked-handoff).
- **The knowledge change (SI35) is wider than the record said**: the submarine's sonar files under the player's faction too, and a watch
  station's own card reads by that name. Moving one without the other would empty the card with no error.

### As built (30 Dec 2026)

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

### What was checked first

| The record left open | The answer | How |
| --- | --- | --- |
| Do enemy radar sites exist with default settings? | **No.** They are in use only with "Enemy air defences fire at your aircraft" (with Vehicle Framework) or "Help from other factions can be shot down on its way" on, and both start off. The inference was right: with the usual settings the world's direction finding has nothing to hear | [C] `WorldComponent_PhobosSkies.InUse`; both defaults in `FrameworkMod` |
| Do they exist in the owner's game? | **Yes.** Both settings are on there. The save holds 10 watch stations of four factions, and 15 towns known to have missiles. The colony has listened out none of them yet | [M] `query-save.py sql` |
| Has `fh-s3` moved the Operations and Computing folders? | **It is settled, and nothing waits on it.** Operations moved to the Framework's world part (`src/PhobosFramework.World/Operations/`, Framework 0.957.0, merged into `fh-s6`). Computing stays in the core, by the owner's card `fh-computers-kit` of 28 Dec 2026 | `config/designs/fh.json`; `framework-homes.py folder Computing` |

**So ordinary radios matter more than the record thought**: for most players they are the only thing the world's direction finding could
ever hear. That is `si-s2`'s row SI3, and it stands on this ledger.

### What one gathering looks like in it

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

### An entry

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

### Kinds of traffic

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

### Levels of protection

Five Defs (`PhobosTrafficProtectionDef`), in order: **in clear · code words · code book · cipher machine · one-time pad**.

- Each says the least technology level that uses it, and whether it can ever be broken. The pad never can [O, card N2: "Logs, then a pad"].
- An entry takes the lower of what its kind asks for and what its faction can do [A]. Flights are always in clear, so a tower understands.
- **Nothing reads a level until `si-s6`**, which also decides how industry, wars and carelessness move it.

### Nets and bands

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

### Who writes it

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

### One name for what the colony knows (SI35)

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

### The saved list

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

### The pieces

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

### What each row costs

| Row | To run | In the save | To keep up |
| --- | --- | --- | --- |
| **SI1**, writing | Nothing between events. For each entry one link sum (as one hop of mail takes) and a walk of that faction's entries, 200 at most: about 12 times a day | About 0.6 MB in the owner's game | One line at each new kind's event |
| **SI1**, trade read | Nothing until something asks. Then one walk of the deals, once a quadrum, kept in memory: 5,253 in the owner's game | None | None: the deals are kept already |
| **SI2** | Fourteen small Defs, read as the game starts | None: names are kept as words | A kind added is a Def |
| **SI35** | Once on loading, a walk of the facts (19 in the owner's save). After that, one comparison each time a faction is asked for | None | The guard holds it |

**Measured when built**, with `python scripts/perf.py sections` in the next recording the owner makes for anything else. No recording is asked for.

### The four questions

- **It lets** every later ear hear something true.
- **It stops** two things: the pretence that all transmit always, once `si-s2` reads it, and two names for one knower, at once.
- **It changes** nothing the player does yet. Said plainly: **by itself this slice gives the player nothing**. It is worth building only if
  `si-s2` follows it.
- **Noticed by** nobody, by choice: it is watch only.

**Risk: none to the colony, so no setting.** The risk is to a save, and it is small: one new list, and one conversion that is safe to run twice.
The mod taken out leaves one unknown component, as any of ours does.

### What later generations find ready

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

### What could go wrong

| What | What the plan does |
| --- | --- |
| Too much told, again | Nothing is told at all. For the same reason it leaves **no "seen in play" notes**, which show a line with that setting on: save checks prove it instead |
| A fault here stops a plan or a caravan | A writer that fails is caught and logged once; the plan and the trip go on |
| A mod's own faction, or a far-future one | Technology gives the level; no radio, no entry |
| A Def taken away | Names are words. A kind that is gone is kept in the list and heard by nobody |
| Playing with no other D'thorga mod | Signals and Society alone gives trade, flights, caravans, ships and plans. The Framework alone has no ledger |
| Someone reads the save to look ahead | They can: a gathering is in the list, as plans already are |

### What it changes in other designs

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

#### The parked handoff

| Handoff | Clash | What to do |
| --- | --- | --- |
| `rw-s6` (waits for the owner's word) | It replaces `config/save-lists.json` and `tests/test_save_list_keys.py` whole, and refuses if either changed. No other file in common: it edits how a ship is named and sent (`SeaTravellers.cs`, `GameComponent_PhobosSeaTraffic.cs`), while this hooks `RoadTravellers.Send`, which both go through | **Best: land `rw-s6` first.** Otherwise the build adds the same list to both its copies (its `base6` and `rw6` folders) and says so in its notes |
| `sub-wm-s5` and `sub-wm-s6` | None. They edit the ways of learning and what is known of arms, never the kit's own store or rule | **Landed on 29 Dec 2026** (Framework 0.981.0): nothing to do |

The landing script of `rw-s6` was read against `config/decisions.json`: it puts its card before the first, whichever that is.

### How it is proved

- **Unit tests** of the rule: a run's messages between two hours; the same hours after a load; closing a run; what goes when the list is full; a home as sender; the rename run twice.
- **Save checks** (`config/checks.json`), run by `query-save.py checks`: no gathering open for more than 30 days; no more entries than the limit allows; every entry ends after it began. Two are
  claims of a test row, so **those can be accepted by proof** from any later save. (The plan's own three could not all be written: [as built](#as-built-30-dec-2026).)
- **Three test rows** when it is built: the list fills as plans, flights and trips happen; an older save loads and a watch station's card still says how it was learned of; the
  listening post and the satellite say what they said before.
- One dev-mode action, in a file of its own, writes to the log what was on the air near a home today, trade included.

### The cards

Asked and answered on 29 Dec 2026, on D'thorga Companion's Decisions page. **An answer is not a go.**

| Card | Question | Options | The agent's lean | The owner chose [O] |
| --- | --- | --- | --- | --- |
| `si-net-band` | Which band does another faction's net use? | A day band and a night band · whatever carries best of all bands · one fixed band for each kind | **A day band and a night band**: close to what operators did, and somebody who learns the two can hear the net. One fixed band is easier still, at the price of waiting | **A day band and a night band** |
| `si-ledger-deals` | How do the world's trade deals get on the air? | Read from the deals already kept · one line for each pair of towns · only near a home · leave trade out | **Read from the deals**: nothing is saved twice, and every town gets a usual to compare with | **Read from the deals already kept** |

### The agent's own choices, for the owner to revise

The figures in the kinds table; 200 entries and 60 days; that a raid party reports once; that ready means silence; that protection is the lower
of kind and faction; that our own calls wait for `si-s11`; that no "seen in play" note is left.

### What a next game would need

`TrafficRule` names no game: runs, message times, limits and nets are plain sums. A next game lists its own events and its own kinds.
The deals reader, the hooks and the saved list are RimWorld's.

## Intercept files: slice `si-s2` (30 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 for `si-s1` to `si-s4` (Signals and Society 0.609.0, Framework 0.1004.0). Test rows 3643 to 3651.
The owner has answered its three cards, and what a raid loses with its radio operator is built on the answer (Signals and Society 0.612.0, rows 3666 to 3668): [the cards](#the-cards-1).

This is the plan and the build of rows **SI3, SI7, SI8 and SI20** of [signals intelligence](signals-intelligence.md) and **NR4, NR6, NR7 and NR10** of
[raiders' radios](npc-radios.md). Its slice is `si-s2` in `config/designs/si.json`. It reads [the traffic ledger](#the-traffic-ledger-slice-si-s1-29-dec-2026) and adds nothing to what others do.

Labels: **[O]** the owner's words or choice · **[A]** the agent's choice or figure, for the owner to revise · **[C]** read in our code on 30 Dec 2026.

### Read this first

- **Nothing is told of a call.** No message, no letter, no alert, whatever is heard. The station's own line counts today's calls; a line goes in the radio's log when a net gets its
  name and when somebody has read a log. That is rule 5 of the main record.
- **A log is one net's calls of one day at one home**, never a file a call.
- **What is kept secret stays sealed.** A call in code words or better is heard, counted and stored, and says nothing until `si-s6`.
- **A raid's radio operator is new, and yours to stop.** A raid going badly calls home. Down that raider, or jam them, and it does not.
- **Nothing here adds, cancels or resizes a raid.** The storyteller keeps the clock.
- **No setting was added.** Everything listens because a radio the colony built is on.

### The four questions

| Question | Answer |
| --- | --- |
| What does it let the player do? | Keep what other people say on the air, learn whose nets are about, find parties and ships by reading their plain reports, and choose which raider to shoot first |
| What does it stop them doing? | Nothing they do today. A raid wiped out to the last is no longer silent by itself: its operator may have called |
| How does it change the way they do things? | Somebody at the desk, a post on a hill and an aircraft with listening gear all pay a little every day. In a fight the one with the radio is worth finding |
| Can the player see it coming? | Yes. The operator's line says so while they stand |

**Risk: low** [A]. The worst of it is that a faction learns from a beaten raid what it learns today from any raider who gets away, so there is no setting.

### Who hears, and what

One list of ears (`Ears`), one sum (`LinkBudgetService.EvaluateOnBand`: the ordinary link on the very band the call went on, with today's sky, noise, ground and jamming).

| Ear | When it hears | Bands | Where its notes go |
| --- | --- | --- | --- |
| **A home's station** | While somebody listens, or its subpersona keeps watch | VHF, UHF and those beside them, where the station has them. Far shortwave waits for the desk (`si-s3`) [A] | Its home |
| **A listening post** at a mast | Always, while its receivers run and its word gets home by radio | Its tall antenna's and its long wire's, shortwave too | That home. RC22's "nothing is kept at the mast" stands: it passes calls on, and with no way home they are lost |
| **A vehicle, boat or aircraft** with a direction-finding set or listening gear | While the gear works | VHF, UHF, both air bands, marine | Aboard, until it is back at a home of yours. Lost with it |
| **A satellite** with a signals receiver | While a place is in view: half an hour a pass [A] | Any but shortwave | In its log, filed as the log comes down |

- **A home files a call once**, by whichever ear made it out best. A bearing is written beside it from any ear that takes one, for `si-s4`.
- **Camps and raiders on the road talk** (SI3, NR4): six times a day and about once an hour [A], in code words. That is read from the world as somebody asks, and never saved.
  Raiders' talk made out by somebody at home names their faction on the map, as a radio warning does (RN30). It says nothing of when they come.
- **A satellite's log changed**: a camp, a party, a ship or raiders are marked by radio only when they were talking as it passed. A town still is on any pass [O, card `si-sat-towns`].

### An intercept file (SI7)

| | |
| --- | --- |
| Holds | For each call: when, how long, band, strength to spare, what heard it and from where, a bearing and its error, whether somebody was listening; and, unseen until read, who sent it to whom, its kind, goods, protection and the event behind it |
| Copies, never points | A plan is forgotten in time and a town may fall. An old log must still pay (SI25) |
| Size | 16 kbit for the notes, 16 kbit a second of speech [A]: a minute is about a megabit |
| Limits | 40 calls in a log, the rest only counted; 100 logs and 1,500 calls a home; 60 days [A]. The oldest that are done with go first |
| On a data store | A file like a picture or a letter (`DataFileKind.Intercept`). **It never pushes another file out and never says a word** (`IDataFile.FileQuiet`): with no room it waits at the station |
| Its name | "An unknown station on 145.230 MHz" until the net is known: after five calls, or one read [O, card `si-desk-names`] |

**Reading.** A call in clear that somebody was listening to is understood at once [O, card `si-desk-clear`]. Any other call in clear waits for a short job: Research work at a research bench,
or at a desktop on the store's network, once the day is over. A quarter of an hour and two minutes a call [A]. Reading a party's or a ship's report finds it on the map; a town's makes it heard of.

### Raiders' own nets

- **Who carries the radio** (NR6): in a group of four or more from a faction that keeps radios, the one best at Intellectual who can talk [A]. No dice. Selecting them says so.
- **What they carry is what their town has** (NR7): the field set on the town's bands. A town with no shortwave cannot be reached from far away, so its raids cannot call home.
- **The call** (NR10): once a third of the group is lost in the fighting [A], with the operator up and awake, a band open within the hour and no jammer of yours over them. The town then knows what
  survivors would have told it on foot (`CarriedHome.Told`, one place for both). It is told once, in one message, and only when somebody at your station hears it.
- **NR10's "asks its town for help" is not built.** Help would be another raid, and the storyteller keeps those [O, card `si-raid-help`: "It only tells"].
- **When the operator falls** (`si-s2.4`, Signals and Society 0.612.0), on the owner's card `si-raid-operator-lost`: "A mix of all three, as determined by the Storyteller?" [O]. How the storyteller decides
  is the agent's reading [A]: by the say it already has in trouble (`StoryMercy.Share`), which goes by the difficulty and by how the colony has fared, and works for any storyteller. No dice.

  | The storyteller's say | What the group loses beside the call home |
  | --- | --- |
  | 0.85 or more [A]: you can take it | Nothing |
  | In between | Its plan. With none to lose, some of its will to go on |
  | Under 0.4 [A]: you have fared badly, or trouble has just come | Both |

  - **A plan** is to dig or break through a wall, or to wreck a great work or a jammer of yours. Without it they assault as any raid does. Besiegers keep to theirs [A].
  - **Less will** means they run at a tenth less losses than they would have [A]. The game draws that figure for each group, between two fifths and seven tenths. Those who never run, do not.
  - One message, and only where it makes a difference. It is decided once a group, and is never harder on you than before.
- **Not built of NR4 and NR6**: call-signs in words, and a set in each raider's vehicle.

### Who is jamming you (SI20)

The message that a vehicle is jammed goes on to say whose jamming it is and from which side, where the field has an owner and is not right overhead. It still comes once a visit.

### What it costs

| Part | Cost |
| --- | --- |
| Listening | Every 250 ticks a look at what was sent since the last: a few calls. With any, one link sum for each call and ear. Nothing with no ear |
| A post's way home | Looked for once an hour |
| When a call goes | Worked out once and kept in memory, so an hour's look does not sum hundreds of calls again |
| Raid operators | One look over a group as it comes; then a comparison every 250 ticks while such a raid is on a map |
| The save | Up to about 0.7 MB for a full home [A], one line a net |

No figure here is measured in the owner's game. Two dev actions help: **Traffic: what each ear hears** (with its time) and **Traffic: this home overheard the last two days**.

### Saved data and removal

Three new lists: `PhobosIntercept_Logs`, `PhobosIntercept_Nets` and `PhobosRaidOperators`, and calls in a satellite's log (`PhobosReconCalls`). Safe to add mid-game. An older version ignores them with
one harmless error each. `python scripts/query-save.py lists intercepts`, `lists nets-heard` and `lists raid-radios` read them.

### How it is proved

Unit tests of `InterceptRule` and `RaidCutOffRule`; save checks `intercept-logs-size` and `intercept-log-calls`; rows 3643 to 3651 and 3666 to 3668.

### The cards

Answered by the owner on 30 Dec 2026.

| Card | Question | Answer |
| --- | --- | --- |
| `si-sat-towns` | Is a town marked by radio on every pass of a listening satellite, or only when it was really talking? | "Every pass, as today": nothing changed |
| `si-raid-help` | May a raid that calls home be answered with help? | "It only tells": nothing changed |
| `si-raid-operator-lost` | What do raiders lose with their radio operator? | "A mix of all three, as determined by the Storyteller?": built in 0.612.0 |

### The agent's own choices, for the owner to revise

Every figure in `Traffic.xml` marked for 0.609.0. A home station hears only near bands. Posts record with nobody at home listening, a station does not. Vehicles hear near bands only. A log is read only once its
day is over. Reading is Research work. The best at Intellectual carries the radio. The submarine's mast is left to `si-s13` (SI15).

### What a next game would need

`InterceptRule` and `TrafficRule` are game-free. A next game needs its own list of ears, its link sum, and a place to keep files.

## The intercept desk: slice `si-s3` (30 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 for `si-s1` to `si-s4` (Signals and Society 0.610.0). Test rows 3652 to 3658.
Reading other people's papers (`si-s3.6`) followed in 0.617.0. No card waits: [the cards](#the-cards-2).

This is the plan and the build of rows **SI6, SI18 and SI28** of [signals intelligence](signals-intelligence.md), **NS1 to NS4 and NS8 to NS10** of [numbers stations](signals-intelligence.md#numbers-stations-15-dec-2026), and
**RE1 and RE9** of [everyday radio](../archive/radio-everyday-and-radar.md). Its slice is `si-s3` in `config/designs/si.json`. It reads [intercept files](#intercept-files-slice-si-s2-30-dec-2026).

Labels: **[O]** the owner's words or choice · **[A]** the agent's choice or figure, for the owner to revise · **[C]** read in our code on 30 Dec 2026.

### Read this first

- **Silence when nothing changed** [O, rule 5]. A net that is as busy as ever is never told of. What changed is one report a day at most. Only a net that carries orders is told of at once.
- **Busy means counted.** The game compares the calls your people heard with the hours they listened. It never looks at what the other side plans.
- **The listening watch also keeps the radio watch.** Whoever sits at it hears a call that comes in to the home, so it takes nobody extra.
- **Listening still changes nothing outside.** No raid is added, moved or resized by any of it.
- **No setting was added.** The watch is off until the player switches it on at a station.

### The four questions

| Question | Answer |
| --- | --- |
| What does it let the player do? | Listen to shortwave on purpose, know which nets are far busier than usual or have gone silent, follow one that matters, and see when each can be heard |
| What does it stop them doing? | Nothing, but one thing they got for free: a town gathering for an attack is known by its radio only once its calls were counted as unusual. Before, one look at a net in reach was enough |
| How does it change the way they do things? | A second pair of ears pays every day. Which band, which sort and which hours is a choice, as one receiver hears one band at a time |
| Can the player see it coming? | It is their own doing. The desk's window says what is counted, and how sure it is |

**Risk: low** [A].

### One rule for reading traffic (`si-s3.1`, SI28)

`NetReadingRule`, game-free. Two things are kept: how many calls of each net were heard in each quarter of a day, and for how long somebody listened on each band in it. Both go back a quadrum.

**The sum.** Say a net was heard `m` times over the hours listened before the last day, and `k` times in the last day. Were it as busy as before, each of the `m + k` calls would fall in the last day with the
chance `q`, the last day's share of all the hours. So `k` follows a binomial, and its tail is how often luck alone gives so many, or so few.

| Reading | When | Told |
| --- | --- | --- |
| Too early | Under 12 hours listened before the last day, or under 2.5 calls due [A] | Never |
| Usual | Between the two below | Never |
| Busy | At least 3 calls, and twice what is due [A] | By the sureness below |
| New | At least 3 calls, and none ever before | The same |
| Quiet | At most half of what is due [A] | A line at most |
| Silent | None, with at least 3 due [A] | By the sureness below |

- **How sure** [O, card `si-desk-sure`]: a line of the day's report when luck gives it less than 1 time in 50; at once, as a letter, for a net that carries orders, from less than 3 in 20.
- **Told once.** Nothing is said again of the same net until it has been usual in between, and never within two days [A].
- **A net with no name is not told of.** An unknown station's coming and going means nothing yet; the window shows it.
- **What counts:** calls a home's own steady ears made out: a station, a listening post, the desk. What a vehicle or a satellite brings home does not, as nobody can say how long it listened.
- **Which hours count for a net:** those on a band it was heard on. Following one net counts for that net only; a sort of net for that sort only.
- **A simplification:** calls are taken as sent apart from one another, which operators' are not quite.

**The signs of a plan use it** (FA32, RC21; `PlanSigns`). A gathering is known by the town's net only while that side's orders read as busy or new and were told as such. The letter about the orders is then the only
word of it, where there were two notices before. The lull a listening post hears is unchanged.

### The desk and its watch (`si-s3.2`, SI6 and SI18)

| | |
| --- | --- |
| What it is | An upgrade, **intercept desk**, for the base station, the radio terminal and the HF station: 30 steel, 3 components, Construction 5, after HF radio [A]. It needs a shortwave antenna |
| The watch | Radio watch work, above plain radio watch. Off as built. A subpersona keeps it alone |
| What is set | Band (one, or all in turn, six minutes on each [A]), sort of net, hours of the day |
| Following [O, card `si-desk-follow`] | A net once heard, from band to band, and no other. Not pilots', as the desk has no air band |
| The forecast | For each named net, the next 24 hours: heard well, fairly, faintly or not, from the same sums that carry the calls (`TrafficNets.Forecast`). Storms and flares to come are nobody's to know |

**Its window** opens from every station, since a station's own ears and the listening posts feed the same table. The seven screen lines: every part has a heading; the bars have a key, and their height says the same
as their colour; every figure says what it counts; the three steps show their answers and a sentence says what they come to; a net has one name everywhere; the keys that work are the panel's own; and an empty
table says what to do. The watch's button and **Follow** stay visible, greyed with the reason. Drawn as `intercept-desk` in `tools/Previews/ListeningScenes.cs`.

**Not built:** the picture of the band as it is now, a waterfall. The station's own waterfall is there; one that shows other people's calls waits for `mn-s6`, which draws storms in the same picture.

### Numbers stations (`si-s3.3`, NS1 to NS4)

- **Who** [O, card `si-numbers-who`: "Any with an enemy or a client state"]: any industrial faction or better with an enemy and a town that sends on shortwave. Its main town reads them out.
  **The client states change nothing yet** [C]: only the colony has any in this game. No other faction is ever anybody's patron, so there is none to add, and the card was wrong to promise "a few more stations". When other
  factions can hold client states, one without an enemy runs a station too. The colony's own messages to its clients are NS6 (slice `si-s11`).
- **How much:** four lists a day of five minutes, four more for each war it fights and eight for each attack it plans, 24 at most [A]. So how often it speaks is true, and there is no dice [O, card N1].
- **What it says** is under a one-time pad, which nothing breaks [O, card N2].
- **NS3 and NS4 need nothing of their own:** the log is an intercept file, and a station that reads out more than usual is told at once by the rule above, as a net that carries orders.
- **VLF** (card `vl-numbers-ties`): no other faction has a VLF station yet, so there is none to count. It comes with VL20.

### Scanning the bands (`si-s3.4`, RE1)

Recreation: a colonist turns the dial at a shortwave desk for an hour, through every band. It is a kind of recreation of its own [A]. Whatever really goes by is written down, and the radio's log says how many calls
were made out. Not built: scanning on a hand-held, and finding a listener card this way.

### Heard, not rolled (`si-s3.5`, RE9)

The roll "about every 6 days" is gone. A town that something bad befell now calls for help on the air, in clear; a trading party reports as it sets out, as it did. When somebody at home understands such a call from a
friend, the same letter comes as before. Four days lie between two at the least [O, card `si-region-days`]. The letter for help says what befell the town. The trader who turns for you is still a caravan of its own: the
party on the road goes on [a simplification, as before].

### Other people's papers (`si-s3.6`, SI5)

Built in 0.617.0, once towns printed papers of their own (the owner had first said to wait for them, card `si-open-sources`):
[the towns' own papers](../mail-and-data/colony-gazette.md#the-towns-own-papers-the-owners-answers-and-the-build-gz27-to-gz31-30-dec-2026). On the air a front page is a call of the kind `PhobosTraffic_PaperRead`, in clear, on the
"news" sort of net. **It is news and never an intercept**: no log is kept, no net is counted and no satellite follows it.

### What it costs

| Part | Cost |
| --- | --- |
| Counting | Two numbers added for each call heard |
| Judging | A net as one of its calls comes in, and all of them four times a day: a walk of the hours kept, a few hundred lines |
| The desk | A walk of a home's colonists with each look of the ears, every 250 ticks |
| The window | While open: read again once a second, and one net's forecast in a frame, kept for the hour |
| The save | A line for each band listened to and quarter of a day, for 15 days: about 25 KB [A] with one desk |

No figure is measured in the owner's game. Two dev actions help: **Listening: how each net reads** and **Listening: this home listened for the last ten days**.

### Saved data and removal

New: `PhobosIntercept_Listened` and a few numbers for each net heard, and the watch's settings with each station. Safe to add mid-game; an older version leaves them out without harm.
`python scripts/query-save.py lists listened` reads the hours.

### How it is proved

Unit tests of `NetReadingRule`; save check `listening-hours-kept`; rows 3652 to 3658.

### The cards

All three were answered on 30 Dec 2026.

| Card | Question | Lean | Answer [O] |
| --- | --- | --- | --- |
| `si-numbers-who` | Which factions run a numbers station? | Any with an enemy, as built | **"Any with an enemy or a client state"** (not the lean; the second half waits until another faction can have one) |
| `si-region-days` | How often may an overheard call for help, or a trader setting out, ask you something? | Every four days at most, as built | "Four days at the least": as built |
| `si-open-sources` | Does reading other people's news wait for towns' own papers? | Yes | "Wait for the towns' papers" |

### What a next game would need

`NetReadingRule` is game-free: it needs a list of nets, how often each was heard and how long somebody listened.

## Where they send from: slice `si-s4` (30 Dec 2026)

**Status (30 Dec 2026):** built, on the owner's go of 30 Dec 2026 for `si-s1` to `si-s4` (Signals and Society 0.611.0, and one look at every new net, `si-s4.5`, 0.613.0). Test rows 3659 to 3665 and 3771.
Tracking collars (`si-s4.4`) are left out, by the owner's answer. No card waits: [the cards](#the-cards-3).

This is the plan and the build of rows **SI9, SI10 and SI12** of [signals intelligence](signals-intelligence.md), and **RN38 and RN42** of [life on the air](../archive/radio-life-on-the-air.md). Its slice is `si-s4` in
`config/designs/si.json`. It reads the bearings that [intercept files](#intercept-files-slice-si-s2-30-dec-2026) have kept since Signals and Society 0.609.0.

Labels: **[O]** the owner's words or choice · **[A]** the agent's choice or figure, for the owner to revise · **[C]** read in our code on 30 Dec 2026.

### Read this first

- **Two ears well apart say where a station is.** One ear gives a line on the map. Two lines cross.
- **It is never exact.** Every place comes with how far off it may be. More calls and more ears close it in.
- **No new notice.** The desk's window shows places. The letter about a side's orders, which came before, now says where they come from.
- **A satellite follows up only if you let it**, and it goes where the bearings point, which may be the wrong town.
- **No setting was added.** The satellite's switch is on the satellite, off as built.

### The four questions

| Question | Answer |
| --- | --- |
| What does it let the player do? | See which town of a side its orders come from, find traders and ships that stay out of sight, and send a satellite to look |
| What does it stop them doing? | Nothing |
| How does it change the way they do things? | Where ears stand now matters. Two close together are little better than one; a post, a client town or a vehicle far to the side is worth more |
| Can the player see it coming? | It is their own doing, and nobody else hears it |

**Risk: low** [A]. Listening adds, cancels and moves no threat.

### Places by ear (`si-s4.1`, SI9 and SI10)

#### Who takes a bearing

| Ear | On | Off by up to | Since |
| --- | --- | --- | --- |
| A home's station, with a mast's direction-finding array | VHF, UHF and the like | 3 degrees | 0.609.0 |
| An intercept desk, with the same array at that home | Shortwave | 4 degrees [A] | New |
| A listening post | Whatever its aerials hear | 6 degrees [A] | New |
| A vehicle or an aircraft with a direction-finding set or listening gear | VHF, UHF and the like | its set's own | 0.609.0 |
| A client town, for a call your home heard itself | Shortwave | 5 degrees [A] | New; at most three towns a call [A], nearest your home first, with word of it home by radio |
| A satellite with a listening payload | As it passes | no bearing: a place within 2 tiles [A] | New |

Every bearing is written beside the call. Before, only one was kept.

#### The sum

`PlacingRule`, game-free. Each bearing is a great circle over the planet, so it holds across the world. The place is where all of them fit best, each counted by how far out it may be at that range (weighted least
squares). A satellite's rough place joins the same sum, so **a pass gives a rough place and bearings close it in** [O, SI9].

- **How far off it may be** is that of the worst direction. Lines that cross at a shallow angle say little along their length, and the figure shows it. Under 20 degrees no place is given, as for a map's own fixes.
- **Listening longer helps**: many bearings from one ear narrow its error by the square root of their number, to a third at the most [A], since a set's own faults do not average out.
- **A town or a camp stays put**, so every bearing in its logs counts, for 60 days. **Whoever is on the move** is placed from the calls of one hour [A].
- **No place is given beyond 8 tiles**, about 240 km [A].

**Simplifications:** shortwave comes down off a sky that tilts with the hour, which bends real bearings; that is inside the figures. A satellite's log still marks the very tile on the world map, as it was built
(RS4), while the desk works with the rough place.

#### What a place does

| Who | What happens |
| --- | --- |
| A town's net | The desk's window shows the place, and **Where...** lists every station of the net. The letter about their orders names the last one |
| A trading party or a ship nobody had found | Found, as if heard or seen, if it is placed within 4 tiles by calls no older than 6 hours [A]. A line in the radio's log |
| Raiders on the road | Whose they are, once that net has a name. Never when they come |
| A camp | Shown at the desk. It was on the map already |

**The likeliest town** is the nearest one of that side within twice what the place may be off. It may be the wrong one where two stand close together, and nothing says so but the figure.

Nothing is saved but the bearings: a place is worked out again from the logs.

### One sensor tells another (`si-s4.2`, SI12)

- **Where...** in the desk's window: show a station on the world map, or ask a satellite for a close picture of the likeliest town. Greyed with its reason without a satellite that takes pictures.
- **Follow up what is heard**, a switch on each recon satellite, **off as built** [A]. When a side's orders read as busier than usual or new, it is asked for a close look at the towns they come from:
  two at once [A], and none pictured in the last two days [A]. A town that gathers for an attack shows it in the picture, as it did before (FA32). It never reads the plan.
- **Every net new to the colony gets one look, once** (`si-s4.5`) [O, card `si-follow-orders`: "Orders, and every net heard for the first time"; Signals and Society 0.613.0]. With the same switch on, a net that has a name, and
  one town placed, within ten days of its first call [A] is pictured once. **Orders keep their place**: a new net takes only a satellite with fewer than two places to look at, where orders may use four [A]. If none is free, it is
  tried again a quarter of a day later. No letter: a line in the radio's log. The ten days keep an old save from having every net it ever heard looked at. A town of your own is never looked at so.
- **Picture fusion takes the signals log in** [O, SI12]. A thing heard sending at a place counts two fifths of what the eye needs [A] beside the pictures of that place taken within six hours. So a party the picture alone
  barely shows is found.

### The fox hunt (`si-s4.3`, RN38)

Recreation for a colonist who can hear, at a colony with a radio station, in weather fit to be out in. Somebody has hidden a small transmitter 25 to 60 cells off [A]. They walk to a few stops off the straight line,
turn their aerial about at each, and find it. Five bearings with no Intellectual, two from 18 [A]. It teaches Intellectual. It is a kind of recreation of its own [A]. What is hidden is no item, and nothing is left behind.

Real parallel: radio orienteering, with rules by the International Amateur Radio Union, noted in [life on the air](../archive/radio-life-on-the-air.md).

### Tracking collars (`si-s4.4`, RN42)

**Left out** [O, card `si-collars`: "Leave them out"]. A player can already see and select any animal on their map, so a collar would find what nobody lost. It would also need a paid picture for a new item.

### The screens

The desk's window gained a third line for a net, in the colour of a plan, and one button under **Follow**. Against the seven lines: the button is greyed with its reason until something is placed; the line says how far off it
may be; hovering lists every place; a net keeps its one name. Drawn as `intercept-desk` in `tools/Previews/ListeningScenes.cs`.

### What it costs

| Part | Cost |
| --- | --- |
| A bearing | A heading between two tiles for each ear that made the call out |
| A client town's | A link sum for a shortwave call your desk heard, a few a day, for each town until three have helped; the way home once an hour |
| Places | The logs walked once when the window or a letter asks and a call has come in since: 1,500 calls a home at the most |
| Somebody on the move | One walk of the logs for each of their calls that has a bearing |
| A new net's look | Four times a day, for each net younger than ten days that has had none: its age, then a walk of the few recon satellites, then its places |
| The save | About 100 bytes for each bearing beyond the first [A] |

No figure is measured in the owner's game. Two dev actions help: **Listening: bearings on the last two days** and **Listening: where each station is placed**, which also says how far off each truly is, and how long it took.

### Saved data and removal

New: more bearings and a rough place with a call, and one switch with each recon satellite. Safe to add mid-game; an older version leaves them out without harm.

### How it is proved

Unit tests of `PlacingRule` and `FoxHuntRule`, one of them with 500 seeded pairs of bearings, and of `NetReadingRule.StillNew`; rows 3659 to 3665 and 3771.

### The cards

All three were answered on 30 Dec 2026.

| Card | Question | Lean | Answer [O] |
| --- | --- | --- | --- |
| `si-follow-orders` | What may a satellite follow up by itself? | A side's orders only, as built | **"Orders, and every net heard for the first time"** (not the lean; built, `si-s4.5`) |
| `si-client-ears` | Do client towns take bearings for you for nothing? | Yes, as built | "Yes, for nothing": as built |
| `si-collars` | Tracking collars for animals: build them? | No | "Leave them out" |

### What a next game would need

`PlacingRule` is game-free: it needs directions from a planet's middle, bearings and their errors.

**For the stack beacon** (`sv-s6`, [Altered Carbon's plans](../other-mods/altered-carbon-plans.md)): the hearing it was to write for any transmitter is here. Its burst becomes a call in the traffic ledger; satellites, ears and bearings then
take it as they do any other.

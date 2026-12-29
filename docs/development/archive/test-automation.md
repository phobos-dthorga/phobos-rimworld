# Test automation: checks, saved histories and live looks (25 Nov 2026)

**Round two (26 Nov 2026):** at the owner's word ("Let's do #1 through #3", then "Don't forget to write it up as well, especially in
the Companion's own guide"): figures from saves as evidence (kit 1.129.0, three rules for rows 9 and 67), and the save checks run by
themselves in D'thorga Companion (0.101.0). Then, on their go-ahead ("build the graph history decoding too"), figures from the saved
graph histories (kit 1.130.0, three rules for rows 27, 71 and 101). The first live check on the owner's game waits for their save and
"go". See [Round two](#round-two-26-nov-2026).

**Status (26 Nov 2026):** At the owner's word ("let's do #1 through #3, and I especially want to do #4", then "Document everything
though"). Built: save checks (phobos-modkit 1.119.0), live checks (1.120.0), saved histories (1.121.0), the version ledger
(Framework 0.287.0), `config/checks.json` and the saved mapping, evidence for 26 more rows, and Companion 0.91.0's Run the checks.
Part 1's new notes are built in four batches (Framework 0.291.0 to 0.301.0, 26 Nov); two claims are left in [the rows still without
evidence](test-automation-rows.md). Live checks are untested on the owner's game.

The owner asked whether anything could (semi-)automate fulfilling the test list, "perhaps even our new debugging (and memory)
capabilities with Companion". Of ten options offered that day, the owner chose four. This record designs them; how each tool works
is written once, in phobos-modkit's docs, linked below as each is built.

**Also in this file, each a record of its own until 30 Dec 2026:**

- [Seen-in-play checks: figures, order, parts and staleness (18 Nov 2026)](#seen-in-play-checks-figures-order-parts-and-staleness-18-nov-2026)

## Read this first (gotchas)

- **Nothing here passes a test row.** The shared rule stands: only the owner's word makes a thing tested or passed. A save check's
  figures may help a row be [accepted](../tools-and-code/accepting-tests.md), and its fault takes that back. These tools find
  faults, and give the test list more evidence to put before the owner; the verdict stays theirs.
- **A live check pauses the game for about half a second**, as every heap snapshot does. **Agents ask before every one**, and ask
  the owner to save first; D'thorga Companion shows its card before every snapshot.
- **Save checks and saved histories only read saves**, from a copy, as every save tool does. They never attach to the game.
- **One new piece of saved state**: the version ledger in D'thorga Framework (part 3), a few lines in each save. It is what stops an
  old event passing for evidence on a newer row.

## Why: what the HEMTT showed (25 Nov 2026)

The owner's M1075 HEMTT held 975 steel in its work store from 24 Nov, 03:52 (save PG20) until the owner noticed it a day later
(Framework 0.286.2 fixed it). Every save in between held the fault, plainly: a store of 975 steel for five fittings needing about a
hundred. Nothing read it. A rule run over each new save would have flagged it the morning it began.

The test list showed the rest of the gap that day: 432 rows waiting, 185 of them with no seen-in-play note at all (so no amount of
play can flag them), 76 asking for a copy of a save and about 100 for a dev action.

## The four questions (phobos-modkit `rules/designs.md`)

These are testing tools; nothing here changes a colony, except the version ledger's few saved lines.

| Question | Answer |
| --- | --- |
| What does it let the owner do? | Learn of a wrong state in their colony from the saves they already make, or from one click in Companion, before they notice it in play; see more test rows flagged as seen working without playing any differently |
| What does it stop them doing? | Nothing in the game. In the tools: an event older than a row's change can no longer stand as evidence for it |
| How does it change the way they test? | Companion's pages say what the checks found; the Tests page gains sightings read from saves. Live checks are a button behind the snapshot card |
| What outside the thing notices? | Nothing in the game: by design, as for every testing tool. The game pauses for half a second at a live check |

**Risk (agent's proposal, owner to confirm):** none to the colony. Save tools read copies; a snapshot only reads. The ledger adds
saved state, which a save keeps if D'thorga Framework is removed; the game logs that it could not load it, as for any removed mod's
component. It needs no setting of its own.

## The parts

```mermaid
flowchart LR
  S[Saves] --> SR[Save reader]
  G[Running game] -->|snapshot, asked first| HR[Heap reader]
  C[config/checks.json] --> E[One check engine]
  SR --> E
  HR --> E
  E --> R[Report: faults found]
  SR --> N[Saved histories as notes]
  L[Version ledger in each save] --> N
  N --> T[test-pass: rows seen working]
  P[Seen-in-play notes] --> T
  R --> CO[D'thorga Companion]
  T --> CO
```

### 1. Notes for the rows that have none

185 rows waiting on the owner have no seen-in-play key, so no play can flag them. **A first batch gains notes** where one call at
the point the behaviour happens says it ran, chosen where the row's claim is a mechanic rather than a look (a picture, a sound or a
colour needs the owner's eyes whatever is noted). The rest are listed in this record by what they need: a note, saved evidence
(part 3), or the owner's eyes only. Rules as before (`src/AGENTS.md`): each note behind `Seen.Wants`, its key in
`config/test-evidence.json` in the same change.

### 2. Save checks: rules run over each save

A check is data: what to read from a save, and what counts as wrong. The engine is game-free, in phobos-modkit; RimWorld's reading
of a save is its adapter; the checks themselves are this repository's, in `config/checks.json`.

| Kind of check | What it catches | Example |
| --- | --- | --- |
| A rule over read values | A state the design says cannot happen | A work store holding many times what its waiting work needs |
| Numbers | NaN or infinity saved anywhere in our values: the mark of a division by nothing | A coolant temperature saved as NaN |
| References | A saved reference to a thing that is not in the save: the game drops it on load, with an error | A hitch's trailer that no longer exists |

**A rule** names the things to read (by def or class), the values (by their path in the thing's saved data, as `rimworld-save thing`
shows them, with `*` over a list's items), an optional condition saying which things it applies to, a condition for a fault, and the
sentence it says. Conditions are small expressions: names, numbers, comparisons, `and`, `or`, `not`, arithmetic, and `sum`, `count`,
`max`, `min`, `any`, `all`, `abs`. Anything else is refused when the file is read, so a check file can never run code.

**A level:** `fault` (the design says it cannot happen) or `look` (worth a look; may be fine). *Agent default.*

**Where it runs:** on the command line (`rimworld-save checks`), and in D'thorga Companion's "Since you last played" for the newest
save. *Agent default:* the newest save, with `--save` for another.

### 3. Saved histories as evidence

Our vehicles keep an event log in each save (Framework 0.84.0, `VehicleEventLog`): every stage worth a look entered, each service, new
fault and jump-start, with its tick, for 15 days and up to 64 events. D'thorga Framework's Logbook keeps the colony's notable events
the same way. **Read from saves, these become notes** in the seen-in-play format, written by the kit, so test-pass reads them beside
the game's own: expectations, parts and order rules work unchanged. Because the log keeps every vehicle's every stage (the game's
notes are once per session per thing and case), **order rules such as "a warning before a refusal" can be judged on every
occurrence**.

**The difficulty: which version wrote an event.** A save does not record our mods' versions, and a note older than the row's change
must count as stale. **The version ledger** (D'thorga Framework) solves it: a game component that records, at each load, each
D'thorga mod's version with the tick it began running, only when it changed. A saved event's tick then names the version exactly.
**An event from before the ledger's first entry has no known version and is never counted as fresh**: honest, at the cost of
evidence from saves made before the ledger.

**Which saves:** *agent default*, the newest four in the Saves folder (`saves` in the mapping), the same event (thing, key, case,
tick) counted once, from the oldest save holding it. Four keeps a first run to seconds per new save; the event log's 15 days reach
back further than four saves in the owner's play anyway.

**The mapping** lives in `config/test-evidence.json` beside the rows: which saved lists become notes, and the keys they make
(`saved.vehicle-stage.<quantity>`, `saved.vehicle-service.<system>`, `saved.vehicle-fault.<condition>`,
`saved.vehicle-jump-start`, `saved.logbook.<kind>`), with the stage as the note's case.

### 4. Live checks: one snapshot, many checks

The heap reader (phobos-modkit 1.65.0; D'thorga Companion's Explorer) reads a snapshot of the running game. **A new request reads
named fields from every object of a kind**, following links and opening lists, in one pass; the same check engine then judges them.
One snapshot answers every live check in the file.

**What a snapshot sees that a save cannot:** state that is never saved (caches, pending work lists, link networks, reservations),
our objects that should have gone (a destroyed vehicle's parts still held), and collections that only grow.

**Paths** follow fields by name through links (`parent.def.defName`); `[]` opens a list, array, set or dictionary's values into its
items; a final `#` gives a collection's count without reading its items. *Agent default:* up to 1,000 items opened per object, and
5,000 objects per kind, each limit said in the report when reached.

**Where it runs:** `rimworld-perf look-check` on the command line, after asking; and a "Run the checks" button on Companion's Explorer
page, behind its snapshot card.

## What a next game needs

| Part | Game-free (phobos-modkit) | A game supplies |
| --- | --- | --- |
| Check engine, expressions, report | All of it | Nothing |
| Save checks | The engine | A save reader that gives a thing's values by path (RimWorld's: `rimworld-save`'s index and thing reader) |
| Saved histories | The note writer, the de-duplication | Where each list lives in its saves, and a version ledger in its own mod library |
| Live checks | The heap reader and its new request | Only a .NET game: its install's runtime folder, as its adapter already names for looking inside |

## Agent choices, owner to revise

- A check's two levels, `fault` and `look`.
- Save checks run on the newest save by default.
- Saved histories read the newest four saves, the same event counted once; what older ones showed is remembered (kit 1.355.0).
- Save checks and live checks start with the rules in As built, all on vehicles; the work store's 300 and 100 are authored lines.
- A saved order problem is a lead, not a fault (the event log's hourly merge, under Limits).
- An event older than the ledger is never fresh evidence.
- Live check limits: 1,000 items per object, 5,000 objects per kind.
- The first batch of new notes: chosen by the agent, as listed below once built.

## Build steps

| Step | Where | What | State |
| --- | --- | --- | --- |
| 1 | phobos-modkit | The check engine, its expressions, and save checks for RimWorld (`rimworld-save checks`) | Built, 1.119.0 |
| 2 | phobos-modkit | The heap reader's `values` request, and live checks (`rimworld-perf look-check`) | Built, 1.120.0 |
| 3 | phobos-modkit | Saved histories as notes, read by test-pass itself (not a report of their own: see As built) | Built, 1.121.0 |
| 4 | phobos-rimworld | The version ledger in D'thorga Framework; `config/checks.json`; the saved-history mapping; the kit's pin | Built, Framework 0.287.0 |
| 5 | phobos-rimworld | Evidence for rows that have none: saved keys first, then a batch of new seen-in-play notes | 26 rows mapped (25 Nov); 3 by `logged` stages (Framework 0.290.0); 13 by the first batch of notes (0.291.0); 12 by the second (0.295.0); 7 by the third (0.298.0, Medical 0.27.0, Patches 0.45.0); 21 by the fourth (0.301.0, Radio Framework 0.17.0), with the held-back pairs narrowed by case or listed under `shared`; 2 note claims left in [the rows still without evidence](test-automation-rows.md): row 28's oil burn, and row 169, whose work another mod's code does |
| 6 | D'thorga Companion | Save checks on its Reports page (kit 1.122.0 finds the check file through the games list); Run the checks on the Explorer page, from the snapshot held (kit 1.123.0) | Built, Companion 0.91.0; untested on screen |

## As built (25 Nov 2026)

### How to use it

| Question | Command | Notes |
| --- | --- | --- |
| Is anything in my newest save wrong? | `python scripts/query-save.py checks` | `--save PG20` for another; `--check "work-store*"` for some |
| Is anything in my running game wrong? | `python scripts/perf.py look-check --freeze` | **Ask the owner first, and ask them to save**. On the owner's game a snapshot has no room (below), so `--freeze`: the game stands still for the read (28.6 s, 27 Nov 2026), 120 s at most |
| What has the test list seen, saves included? | `python scripts/test-pass.py report` | `--no-saves` to leave the saves out; first run of a new save indexes it |
| Where are the rules? | `config/checks.json` | Language: phobos-modkit `docs/checks.md`. A new rule that would have caught a fault goes in with its fix |

### What each part does, as built

- **Save checks** run the `save` checks in `config/checks.json` over a save: seven at first, all on vehicles. Two are kinds the kit knows
  (NaN or infinity saved; references to things the save does not hold), four are rules on values (battery, coolant and oil between 0
  and 1, no part below 0 health, the event log's 64 and the logbook's 200 caps), and one is "worth a look": a work store holding over
  300 things. **Over PG20 it finds the HEMTT's 981 things laid out for 5 fit orders**, a day before the owner did; the newest saves are
  clean. A thing another holds (the store's steel) is read from the index: its def, ID and stack count.
- **Live checks** run the `live` checks from one snapshot. Two at first, both "worth a look": a work store holding more than its waiting
  repairs and fittings could use (every option counted, plus an authored 100 for due services' supplies, which are not read), and a
  destroyed vehicle's systems still in memory (garbage or a leak: `perf.py look-why` tells them apart). **Not yet run on the owner's game.**
- **Saved histories**: test-pass reads the newest four saves' vehicle event logs and logbooks (about 350 notes on 25 Nov 2026) unless
  given `--no-saves`, and remembers them once those saves are replaced (kit 1.355.0). Keys: `saved.vehicle-stage.<quantity>` with the stage's position in its list as the case (for `turbineStart`, 0 is
  "too weak to light" and 1 "barely enough to light"), `saved.vehicle-fault.<condition>`, `saved.vehicle-service.<system>`,
  `saved.vehicle-jump-start`, `saved.logbook.<entry kind>`. Rows 69 and 74 take them beside the game's notes, with three order rules.
- **The version ledger** (Framework 0.287.0): saves made before it hold none, so their notes are version 0 and stale for any row naming
  a version; evidence from them starts counting once the owner plays on with 0.287.0.

## Round two (26 Nov 2026)

The owner asked whether these abilities could be improved. Of seven offered, they chose the first three: run the live checks once on
their game; figures as evidence; save checks run by themselves. Nothing here passes a row, and **nothing is tested in game or on
screen**.

| # | What | Where | State |
| --- | --- | --- | --- |
| 1 | The first live check on the owner's game (`python scripts/perf.py look-check`) | phobos-modkit 1.132.0 (`--freeze`, and a fix) | **Run on 27 Nov 2026**: both live checks found nothing across 216 vehicles (below) |
| 2 | Figures as evidence: a save check's `note` makes figures from each thing into notes, which test-pass reads from the newest saves and `expect` judges | phobos-modkit 1.129.0; three rules in `config/checks.json`; rows 9 and 67 in `config/test-evidence.json` | Built; untested in game |
| 3 | Save checks run by themselves: each scan of Companion's page list runs every report the manifest marks with `waits`, and shows its count beside Reports, beside the report and on Home | phobos-modkit 1.129.0 (`waits`); D'thorga Companion 0.101.0 | Built; untested on screen |

### The four questions

| Question | Answer |
| --- | --- |
| What does it let the owner do? | Learn of a wrong state in their newest save the next time they look at Companion, with nothing pressed; see a row's figures read from their saves, judged against what the row expects |
| What does it stop them doing? | Nothing in the game. A figure that misses the row's expectation no longer passes for a sighting: it is listed apart |
| How does it change the way they test? | Saving while playing is enough for both: the next look at Companion checks the save, and the Tests page gains rows seen working by their figures |
| What outside the thing notices? | Nothing in the game: by design, as for every testing tool |

**Risk (agent's grade): none.** Both only read copies of saves; the kit indexes a new save once, in its own cache.

### The figure rules (26 Nov 2026)

Found by an agent's reading of the 162 claims "for the owner's eyes only", each probed on the owner's PG23 with a scratch check.

| Rule | Row | Figure and expectation | Seen in PG23 | Also a fault |
| --- | --- | --- | --- | --- |
| `grade-health-cherokee-chemtank` | 9 | `factor`: the chemtank's health over its 120; heavy-duty `1.01..1.3001` | VVE_Cherokee10681530, heavy-duty, 156 (1.3) | Above 156 |
| `extra-fuel-cherokee` | 67 | `share`: fuel over the stock 420; `1.01..1.7501` | Two Cherokees at 735 (1.75) | Above 735: the capacity that keeps growing |
| `extra-fuel-harrier` | 67 | `share`: fuel over the stock 250; `1.01..1.7501` | Harrier_Jet22544104 at 437.5 (1.75) | Above 437.5 |

**Agent choices, owner to revise:** one rule per graded part and per vehicle kind, since a rule cannot look a saved list up by a
value read from another path; only a Cherokee with one graded part is read (so the grade read is the chemtank's); a figure below
the range (a half-empty tank, a damaged part) simply does not count, rather than failing.

**Found on the way:**

- **A class select misses every jet**: the Harrier, A-10, Su-25 and Prowler save their own subclasses. Choose them by `def`.
- **Vehicle Framework saves its own parts by place**, not name (`statHandler/components/li[N]/health`): a rule on one names the place
  and the date. Parts our loadouts add are saved by name (`PhobosVehicleSystems_PartHealth[key]`).
- **The first scan found 6 faults in PG23**: jets saved with another jet mod's guns (row 555's rule). PG23 was saved at 14:28, before
  Patches 0.45.2 (14:55), which repairs them on load, so **the next save after a load with 0.45.2 should come up clean**: a free test of
  that fix.
- **HID_JLTV20213714 has had coolant level 0 for the whole saved day, its coolant temperature holding at 27 to 31 C in -15 C air.**
  Possibly holed in battle and nothing to cool, or a quantity that stops moving when empty. Not investigated.

### Figures from the graph histories (kit 1.130.0)

Every vehicle saves its last day of each quantity it shows, `PhobosVehicleSystems_History_<system>_<quantity>`: 240 samples, one each
tenth of an hour, base64 16-bit values scaled over the quantity's range (`QuantityHistory.cs`, `HistoryCodec`). The kit's `samples(text,
low, high)` reads them, and `first`, `last`, `at`, `tail`, `diffs` and `mean` take a level, a rate or a step. **The range in a rule
comes from the quantity's Def**: a wrong one gives wrong figures with no error. Derived quantities (flight control, crew oxygen) are in
the histories only.

| Rule | Row | Figure and expectation | When it reads | Design source |
| --- | --- | --- | --- | --- |
| `heavy-controls-flight-control` | 101, 3406 | `share`: flight control now over the day's best; `0.45..0.55` powered, `0.65..0.75` with manual reversion (A-10, Su-25) or the C-27J's cable controls | Hydraulics below 0.4 now, sound (0.7 or more) earlier that day | Systems_Avionics.xml: FlightControl x 0.5, or 0.7 with manualReversion |
| `camp-night-heater-coolant` | 27 | `coolant` at the save `20..45`, and the lowest of the last 4 hours | A caravan's vehicle (a world pawn) whose night heater has burned for the last two hours (Framework 0.914.4) | Systems_Cooling.xml: toward engineHeaterTarget 40, full below 35 |
| `camp-electric-night-heater` | 71 | `fall10h`: the drive battery's loss over the last two hours, scaled to ten, `0.12..0.28`; `pack` at the save `10..20`, given only in air of -20 to 5 C; `air` | The same, electric, drawing for the last two hours with no charging (Framework 0.916.0) | Systems_Electric.xml: nightHeaterShare 0.02 an hour, pack target 15 |

**How the owner gets these figures:** save while the caravan is still camped (rows 27 and 71), and while the aircraft's hydraulics are
low (row 101). A save made later, with the caravan moving or the fluid topped up, simply does not count. **None applies in PG23**: no
caravan was camped and no aircraft had heavy controls. Every rule was run over it without error.

**Row 27's rule read parked vehicles, never a camp, until 28 Dec 2026.** It took "a world object with its night heater switched on" for a
caravan. RimWorld saves a caravan's vehicles among the world's pawns (`world pawn`); a vehicle under a world object is one **left parked on
the world map** (Vehicle Framework's StashedVehicle). From 23 Dec it read one tractor, out of fuel and left by its crew with the switch still
on: 24 C on a mild day, which counted for the row, then 14.7 C as the weather cooled, which took the row back. The tractor is right: nobody
is there, the heater never burned (nothing of it in 15 days of its event log), and its coolant is the air's temperature. The rule now asks whether the heater
**burned**, which Framework 0.914.4 saves (`keepHistory` on `nightHeaterRunning` and `engineHeaterBurning`).

**Row 71's rule could read nothing until Framework 0.916.0 (28 Dec 2026).** It had the same wrong place, and it read the 12 V battery, by a name no
electric vehicle uses (theirs is `PhobosVehicleSystem_AuxiliaryElectrical`), where the heater draws on the **drive battery**, Vehicle Framework's
fuel, whose charge no history kept. The Framework now saves the day of both: `nightHeaterDraw`, and a hidden reading `packCharge` (the shared
`Input_Fuel`, which reads a vehicle's tank too since then). Its ten-hour window was longer than a night's rest (8 hours, 22h to 6h), so it took in
driving: the fall is now read over the last two hours the heater drew without a break, and scaled to ten. The pack is judged only where the heater
can hold it near 15 C: in milder air it may have nothing to do, and below about -23 C it settles under 10 C, rightly. No save keeps the air, so the
brakes stand for it: parked, they are within minutes of it. **Only a camp saved with Framework 0.916.0 or newer counts.**

**Agent choices, owner to revise:** two hours of burning before the coolant or the charge counts; the air of -20 to 5 C in which the pack is judged; the day's best flight control stands for the sound one; the ranges of each expectation.

**Found on the way, and looked into at the owner's word (26 Nov 2026): neither is a fault.**

- **Two other factions' vehicles on the world map, a VVE_Tango (22725564) and a VVE_Highwayman (22726608), seemed to hold coolant
  at 200 C and cab at 80 C for ten hours.** Their last update was about tick 49,985,800, 157 days before PG23 (tick 59,446,425):
  another faction's vehicle off a map is never updated, so **its history is its last day on a map**, frozen. That day was a fight:
  the Highwayman has a holed radiator, a shorted battery and a warped head (the mark of overheating). In PG23 all 48 other factions'
  vehicles were stale and all 32 of the player's fresh. **So every figure rule reads only the player's things** (`ofPlayer`, kit
  1.131.0, which also gives `now`, the save's tick).
- **The HEMTT (21684925) lost 0.215 of its charge over ten hours**, in two spells of about 3 A (hours 0 to 4 and 20 to 24 of its
  saved day), engine off, nobody aboard, its coolant following the air. **Its work lamps lit by themselves**: with "lights that
  switch themselves" on (the default), fitted lamps light in the dark on a vehicle standing still with the player's people within 8
  cells, an hour past the last of them, and only while the battery is over half full (Loadouts_Default.xml, workLamps). The game noted
  them lighting automatically three times on 26 Nov (`vehicles.work-lamps-lit`, Framework 0.301.2 to 0.311.1). The night heater,
  switched on, rightly never ran away from camp.
- **Some vehicles new to the world hold one or two samples**, a few dropping from full charge to nothing in one step: a rule on a
  history narrows by `count(samples(...))`.

### The first live check (27 Nov 2026)

The owner saved and said go. Two faults came first, neither in the game:

- **The live reader refused the check file**: it read the save checks too, and did not know the save adapter's kinds (`numbers`,
  `references`). Fixed in phobos-modkit 1.132.0: it reads only the checks it runs.
- **Windows refused the snapshot** (error 1450). A snapshot copies the game, which takes about its private memory in free commit:
  RimWorld held 21.3 GB, and the machine had 19.6 GB of commit left (63 GB of RAM and a fixed 35 GB page file, 78.5 GB in use).
  Of four ways offered (a larger page file, closing programs, freezing the game, leaving it), **the owner chose freezing**.
  phobos-modkit 1.132.0's **`look-check --freeze`** suspends the game's threads and reads it in place, with no copy, then always
  lets it go: when done, at 120 s, on Ctrl+C, and, if the reader is stopped first, by the reader's `thaw`, which the kit runs at once.

**The result:** the game stood still for 28,552 ms; **both live checks found nothing** (work stores holding more than their work
needs; destroyed vehicles' systems still held in memory), each over 216 vehicle systems. Afterwards all 90 of the game's threads
were running. **Agent default, owner to revise:** the 120 s freeze limit. Companion's "Run the checks" holds a snapshot (`serve`),
which never freezes, so on this machine it meets the same error 1450; it would need its own freeze button.

### Next, if wanted

- ~~More history rules~~ **Built 27 Nov 2026 (Framework 0.346.0)**: rules for rows 28, 29, 30, 34, 92, 144 and 396 in
  `config/checks.json`, each with its figures and evidence. Framework 0.346.0 keeps a day's history of three hidden readings
  (`keepHistory`: engineLoad, bodyFire, engineCondition; the owner's yes), so row 28 reads the oil burn against the engine's load
  and rows 29 and 396 read the fire itself. In the saves of 27 Nov only row 30 finds a vehicle (the JLTV's block heater, 28.4 to
  28.9 C at -7.5 to -9.9 air); the rest wait for the new histories or for the situation in play. **Row 30's text said 35 to 40 C**,
  warmer than the model (28.5 at -10, the Def's own comment) and than real block heaters (about 20 to 35 C above the air): the owner
  chose to fix the text and keep the model. Not readable from a save: the moment's stall of an EMP (row 92), a Harrier's range and
  low cruise (row 144), a cold start's battery draw (row 30: the alternator refills it within one sample).
- ~~Figures on notes we already write~~ **Built 27 Nov 2026 (Framework 0.337.0)**: `vehicles.part-replaced-in-field` (new, row 1)
  and `vehicles.part-replaced-at-rig` (row 36) carry the part's `share` of its maximum (0.25 and 0.6), and `vehicles.grade-done` a
  `factor` against the ungraded part (row 9, any part). Row 509's note already carried its brake wear (`health`).
- ~~Live figure notes~~ **Built 27 Nov 2026 (phobos-modkit 1.134.0)**: a live check's `note` is kept in the kit's cache
  (`live-notes/rimworld.jsonl`) with the installed version of its mod, and test-pass reads it. The first is row 58's
  `service-lead-watts` (`CompPhobosGeneratorSet.leadWatts`, 300 W, never saved).
- The agent's full reading, with every claim's verdict: kept in the session's scratch notes only; this section holds what it found.

### Limits

- **An event log keeps the same event once an hour** (Framework's own rule, for its graphs). An order rule can then miss a warning
  repeated within the hour and report a refusal as out of order. Treat a saved order problem as a lead, not a fault.
- Saved notes are only for the player's vehicles: our event logs and logbooks keep nothing for other factions'.
- A live check reads one instant: a list mid-rebuild can break a rule for that moment only. Run it again before believing a finding.
- Save checks read vehicles only, so far. Pawns (1,463 in the owner's colony) would take far longer; a pawn check should narrow its
  `select` by def.

## Seen-in-play checks: figures, order, parts and staleness (18 Nov 2026)

**Status (18 Nov 2026):** A design record, at the owner's request ("write up the design record, please, and then get it built").
Built: N1 and E1 to E8 in phobos-modkit 1.19.0 and 1.19.1, D'thorga Framework 0.138.0 and D'thorga Companion 0.9.0 (two shelves, To
look into and Notes with no row). Where the build differs from the design is under "As built".

The seen-in-play notes (D'thorga Framework 0.118.0; owner, 17 Nov 2026) let the owner play however they like while the game records
what it saw working, and phobos-modkit's test-pass and D'thorga Companion's Tests page turn that into a test list waiting for the
owner's word. The owner likes it because it "plays well with my spontaneity". This record sharpens the evidence without asking
anything more of the owner during play.

How Framework services works now: [systems/framework-services.md](../systems/framework-services.md); this record keeps its history.

### Why: two finds the notes held but nothing flagged (18 Nov 2026)

Both were found only by reading the notes by eye:

- **A hollow sighting.** Row 149 ("the grid runs a parked vehicle", about a kilowatt with the turret working) was flagged seen on 25
  notes, every one "0 W": a full battery floating on the grid, about 0.09 W. Nothing compared the figure with what the row expects.
  Framework 0.137.3 raised the note's threshold; the general fault, a note's figure never checked, remains.
- **A fault in the order of events.** The Abrams refused to light its turbine five times with no warning before it, because its only
  warning sat below the turbine's no-light line. That broke the owner's rule of 12 Nov 2026, a warning before a vehicle is stranded.
  Fixed in Framework 0.137.3; nothing would have caught it.

### What the notes cannot do today

| Limit | Effect |
| --- | --- |
| **Once a session per key** | A stage's notes share a key (`vehicles.stage.turbineStart` for both "barely enough to light" and "too weak to light"), so only the first is ever written in a session, and a second vehicle never gets its own |
| **The tool keeps one note per key** | test-pass keeps the count and the last note's detail; every other figure and vehicle is lost |
| **Figures only in words** | "M2A3 Bradley: 0 W" can be read by a person, not checked |
| **Generic keys** | Row 121 (a thrown track) was flagged by an engine stop; row 124 (turret power) by the Systems tab being drawn |
| **No sense of age** | A note from 0.129.0 still flags a row whose behaviour changed in 0.137.3 |

### What each part answers for (owner's rule of 8 Nov 2026)

These are testing tools, not play: nothing here changes a colony. **Lets the owner** see which sightings are hollow, which rows are
covered in part, and when a sequence the design promises went wrong in play. **Stops** a hollow or stale sighting standing as
evidence. **Changes the way they test** only on the Tests page and, if they switch it on, with a message in dev mode when a listed
test has just happened.

### The design

#### N1. Notes say what they were seen on, which case, and their figures

A note line gains four optional fields; the format stays 1, as readers ignore fields they do not know.

| Field | Holds | Example |
| --- | --- | --- |
| `on` | A stable name for the thing within its save | `"M1A2Abrams1234"` |
| `kind` | What kind of thing it is | `"M1A2Abrams"` |
| `variant` | Which case of the feature (a stage's label) | `"too weak to light"` |
| `values` | Figures, by name, as numbers | `{"W": 960, "loadsA": 30, "chargingA": 4}` |

**Once a session now means once per key, case and thing**, so the warning and the refusal are both written, for every vehicle. A
quantity's stage notes carry the stage as their case. The grid hook-up's note carries its watts, loads and charging as figures.
*Agent default:* the thing's own ID for `on` and its def for `kind`.

#### E1. Expected figures

A row's evidence may say what its figures should be: `"expect": {"W": ">= 300"}` (forms `>= N`, `> N`, `<= N`, `< N`, `= N` and
`A..B`). A part is **seen as expected** when a note meets every expectation, and **seen, figures off** when notes came but none
did; the report shows the figures it saw. A row whose only sightings are off is not marked seen working.

#### E2. Order rules

`order` rules say one note must come before another on the same thing: "for this vehicle, the warning before the refusal". For each
`then` note, a `first` note on the same `on` must come before it, after any earlier `then` on that thing. A broken rule is listed
with the thing, the time and the row it belongs to. Notes without `on` (written before N1) cannot be checked and are counted as such.

*Agent's first rules:* the piston warning before the piston refusal, and the turbine warning before the turbine refusal (row 69).

#### E3. Rows in parts, with narrower evidence

A row's evidence may be split into named parts: `{"parts": {"wet brakes": [...], "air filter": [...]}}`. The old form, a list of
keys, stays and means one part. The report says "2 of 3 parts seen" and names them; apply's sentence names the parts seen.

Each piece of evidence is a key, or an object narrowing it: `variant` (a case), `detail` (a wildcard on the detail, such as
`"*track*"`), `expect` (E1).

#### E4. One generic note, one claim

A key with no narrowing that stands for more than one row must be listed under `shared`, with why. The gate (`tests/test_test_evidence.py`)
refuses any other: a generic note standing for two claims is how rows 121 and 124 were flagged on nothing.

#### E5. Stale sightings

A row says which versions it was written for ("(Framework 0.120.0)", "Framework 0.137.3: ..."). A sighting from an older version of
the same mod than the newest the row names is **seen before the row last changed**: listed apart, and not marked seen working.
Each mod's `inRows` in `config/products.json` says how the rows write it (`"inRows": ["Framework"]`; the evidence map's `versionNames`
did until 5 Dec 2026, for four of the nine mods). A name directly after another capitalised word ("Vehicle Framework 1.7.2537") is
someone else's and is ignored.

#### E6. How widely it was seen

Each row says on how many kinds of thing its notes came (`kind`, or the detail's first words for older notes). For Framework features
that every vehicle shares, "seen on 1 kind" and "on 6 kinds" are different evidence.

#### E7. Notes with no row

The evidence map's `unrowed` lists keys that need no row, with why. On the Tests page each note with no row gets two buttons, **Make a
row** and **No row needed**, written to Companion's own folder (`test-key-decisions/<repository>.jsonl`) beside its verdicts. test-pass
reads them: "no row needed" leaves the key out, "make a row" lists it as a request for the next agent session.

#### E8. A test-moment message (dev mode, off by default)

With dev mode on and the new setting **Say when a listed test happens** on (D'thorga Framework, under the seen-in-play setting), the
first time a session sees a note for a row still waiting, a message in the corner says so: "Test list row 69: the battery's warnings
(M1A2 Abrams: barely enough to light)". The player can glance at it while it is on screen. It names a test row, so it is dev mode only,
never ordinary play text.

The row map reaches the game through `scripts/deploy.py`, the one install helper: it writes the rows' keys and titles into the
installed D'thorga Framework (`TestRows.json`), never into the repository's mod folder, so nothing ships on the Workshop. Without
the file the message is not shown. *Limit:* the map is as fresh as the last install, so a row passed since still nudges until then.

### The evidence map after this change

```json
{
  "rows": {
    "149": {"parts": {
      "the turret on the grid": [{"key": "vehicles.grid-hook-up", "expect": {"loadsA": ">= 5", "W": ">= 100"}}],
      "charging only": [{"key": "vehicles.grid-hook-up", "expect": {"loadsA": "< 5", "chargingA": "> 0"}}]
    }},
    "121": {"parts": {
      "a tank's thrown track": ["vehicles.track-thrown", {"key": "vehicles.stopped-by-damage", "detail": "*track*"}]
    }}
  },
  "order": [
    {"name": "a turbine warns before it cannot light", "row": "69",
     "first": {"key": "vehicles.stage.turbineStart", "variant": "barely enough to light"},
     "then": {"key": "vehicles.stage.turbineStart", "variant": "too weak to light"}}
  ],
  "shared": {"vehicles.turret-hand-cranked": "rows 124 and 137 both test a gun cranked by hand"},
  "unrowed": {}
}
```

### What goes where

| Part | phobos-modkit (test-pass, core) | phobos-rimworld | D'thorga Companion |
| --- | --- | --- | --- |
| N1 | Reads the new fields; keeps every note | Framework writes them; once per key, case and thing | Shows them |
| E1 to E3, E5, E6 | Evaluates them; report, JSON and apply | The evidence map | Shows parts, figures, order faults, staleness and breadth |
| E4 | | The gate's test | |
| E7 | Reads `unrowed` and the decisions file | The evidence map | Two buttons; writes its decisions |
| E8 | | Framework's message and setting; deploy writes the map | |

### As built (18 Nov 2026)

- **Stages and radar warnings are narrowed by their detail** ("*: low air", "*: LockedOn"), not by their case, so notes written
  before 0.138.0, which have no case, still count. Notes still carry the case, which keeps a warning and a refusal apart in a session.
- **Row 149 is judged by its figures alone**: its two parts are the turret on the grid (loads 20 A and 500 W or more) and charging
  (1 A or more), agent defaults. Its older notes have no figures, so they show as "figures off", which is the honest reading of 0 W.
- **apply takes back its own "seen working" sentence** when no note read stands for its row any more (modkit 1.19.1), never from a row
  with a verdict and never when no notes were read. Its first run took back rows 69, 121, 124 and 149.
- The test rows reach the game as a tab-separated file (`TestRows.tsv`), which the Framework reads without a JSON library.
- **Agent's first map:** rows 69, 74, 140, 143, 149 and 160 in parts; rows 121 and 124 narrowed; three order rules (row 69's two
  warnings, row 74's low air before the brakes lock); `vehicles.turret-hand-cranked` shared by rows 124 and 137.

### Limits

- **A note still never passes a row.** Only the owner's word does (since 23 Dec 2026 notes may lead to a row being
  [accepted](../tools-and-code/accepting-tests.md), which is not a pass); every check here only says a sighting is weaker than it looked.
- **"Looked right" is not automated**: a light's pool, a sound's level and a message's wording stay the owner's judgement.
- Notes written before N1 have no `on`, `variant` or `values`; they still count as sightings, but cannot meet an expectation or be
  checked for order.
- A case's figures are the first of its session: a later, larger draw on the same vehicle in that session is not written.

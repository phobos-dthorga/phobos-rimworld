# Tests that accept themselves (23 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** rows accepted by proof or as seen often, and taken back by a fault; failures
noted by the game; claims read for every row that ran; the Tests page's shelves. **Not built:** notes and checks for the 283 rows
left of ta-s6.2; three sketches (ta-s7 to ta-s9). **Waits on:** play, second readers, and a go for the sketches.

**The answer first.** A test row leaves the owner's list by itself in one of two ways, each with a label of its own, and neither is ever
called "tested" or "passed":

- **Accepted by proof**: every claim it makes that a machine can check was shown true by a figure or a checked result.
- **Accepted, seen often**: it ran many times on several days with no fault noted. This is weaker, and says so.

**How a thing looks, sounds and reads stays the owner's**, and is brought to them as pictures, a few at a time. A later fault takes
either acceptance back by itself.

**The limit, found by looking:** being seen often shows less than it seems ([why](#what-a-count-shows-c)). The owner knows this and
chose it, to clear the bulk; sessions then turn those rows into proven ones over time.

Labels: **[O]** the owner's words; **[A]** the agent's proposal, for the owner to revise; **[C]** read or measured here on 23 Dec 2026;
**[I]** the agent's inference.

## Read this first

- **The shared rule has changed**, in the owner's words ([the rule](#ta9-the-shared-rule)): a row may be accepted without them, and only
  their word makes it tested or passed.
- **"Seen often" is never called proof.** It says the code ran many times and nothing complained.
- **"Off" figures are not faults.** `expect` picks which notes count. Faults need a second word, `must` (TA3).
- **Most of our code still notes only success.** Since Framework 0.877.0 a note can say something went wrong, even after a good one, but
  each place in the code has to be changed to say it. Until then "no fault noted" stays a weak statement for that row.
- **The tallies this builds on are in phobos-modkit 1.313.0** (slice `sp-s3.1`, pushed 23 Dec 2026).

## What the owner asked [O]

On card `sp-seen-log`, 23 Dec 2026: "We need to automate the checking and accepting for the bulk of it, somehow. It's grown way too big
for me to manage the testing of everything :("

## Where the list stands [C]

From `python scripts/test-pass.py report --json --all`: 2,604 rows, 93 judged (85 passed, 8 in part), **2,511 waiting**. The list began on
8 Nov 2026. Of the rows with a verdict given in D'thorga Companion, 49 were judged in November and 6 in December.

| Waiting rows | Number | With expected figures on every part |
| --- | --- | --- |
| Seen often (10 notes, 3 days, 2 saves or things) | 402 | 44; 19 more on some parts; 339 on none |
| Seen, but not often | 558 | 56 |
| Evidence mapped, no note that counts yet | 1,037 | 157 |
| No evidence mapped | 514 | none |

A rough search for words of looking, listening or wording finds them in 565 of the 2,511. It is a word search, not a reading.

## What a count shows [C]

Two readings by the agent, against the code that writes each note. **These are one reader's judgement of small samples.**

**24 of the 339 rows seen often with no figures**, drawn at random:

| What the notes prove | Rows | Example |
| --- | --- | --- |
| Everything the row claims | 4 | 751: one hand-held worn, the rest of the stack put back |
| Some of its claims | 15 | 482: the camp lights went off; not that the engine still starts, nor that the lights come back |
| Nothing on its main claim, which is a look | 4 | 750: a QSL card's painted front |
| Only that the code ran | 1 | 339: the vehicle counts as burning; the row says a sleeper wakes and a valve opens |

**The 44 seen often with figures on every part** are better, but most figures cover one claim of several, or are looser than the row.
Row 915 says goodwill rises by 2, and its figure asks for 1 or more. Row 1074 asks whether the fields "look sensible". By the
agent's reading, only about three (119, 1046 and 1068) come near covering their whole row.

**So a row accepted for being seen often is accepted for more than was shown**, in most of the first sample. The agent leaned against it
for that reason. **The owner chose it** [O], and it does what they asked: it clears the bulk. What makes it fair is its own label, the
spot check, and that a fault takes it back.

## The design

### TA1. A row is a list of claims

"What passes" is prose that makes several claims. A session reads the row and the code and writes each claim as a part in
`config/test-evidence.json`, where parts already exist. Each claim says how it is settled:

| Kind | What settles it | Whose |
| --- | --- | --- |
| **Figure** | A number the game reads back afterwards, which must meet a bound | The machine's |
| **Result** | A note written only after the game's own state shows the thing done; with the reason, naming the code | The machine's |
| **Saved** | A save check in `config/checks.json` that applied to real things and found no fault | The machine's |
| **Absence** ("no red error", "watch for X") | No error of ours from that row's code (TA5), or a figure or check that would show X | The machine's |
| **Look, sound, words, feel** | The owner's eyes, ears and judgement | **The owner's, always** |

```json
"751": {"claims": "3f9a1c", "parts": {
  "one is worn, the rest stay together": {"proof": "figure",
     "evidence": [{"key": "framework.stacked-apparel-worn", "must": {"worn": "= 1", "lost": "= 0"}}]},
  "nothing red": {"proof": "clean"},
  "the gear tab reads well": {"owner": "words"}
}}
```

- **`claims` is a fingerprint** of the row's "what to do" and "what passes", without its verdict sentences. When the words change, the
  fingerprint no longer fits, and the row waits until its claims are read again.
- **A row with no `claims` can never be accepted by proof.** It may still be accepted as seen often (TA2).
- **A figure must be read back from the game, never the number our code has just set** [A]. "We set 2%, and noted 2%" proves nothing.

### TA2. When a row is accepted

**By proof**, all of these [A]:

1. Its claims are written, checked by a second reader (TA7), and still fit the row's words.
2. Every machine's claim is shown at least **3 times on 2 days**, and the row as a whole reaches the seen-often bar (10 notes, 3
   days, 2 saves or things).
3. Only notes from the version the row names, or newer, count. That is so today.
4. No fault stands against it (TA4).

**If the row also has an owner's claim, the machine's part is accepted and only the look is left**: "Accepted by proof but for its
look". It leaves the main list and joins the looks (TA6).

**As seen often** [O], all of these [A]:

1. It reaches the seen-often bar: 10 notes, on 3 days, from 2 saves or things, with every part seen.
2. No fault stands against it: no order rule broken, no save check's finding, no `must` missed and no error of ours from its code.
3. **It asks for no look, sound or feel.** Wording alone does not hold it back (slice `ta-s11`, card 8 below): it is kept as what is left. Until a session has read its claims, the kit goes by a word search, and a row with such a
   word waits to be read. That search finds one in 114 of the 402 rows seen often, so **about 288 could be accepted on the first
   day** [C, a rough search].

A row accepted as seen often moves up to accepted by proof once its claims are written and shown. If reading its claims shows that its
notes prove nothing of what it says (as with row 339), it goes back to waiting.

### TA3. `must`: a figure that has to hold every time

`expect` says which notes count. Row 1060 expects a preamplifier's gain above 0, and an antenna with none notes 0. That is another
case, not a fault. **`must` is judged on every matching note, and a miss is a fault.** A note may carry both: `expect` or a case
picks the notes, then `must` judges them.

**One lead to look at now** [C]: row 894, a Yagi beam's gain noted at −16 dBi where the row says "down to about −13". Either the row's
bound or the code is wrong.

### TA4. Kept apart, and taken back

- **Its own word and sentence**: `**Accepted by proof, 4 Jan 2027 (D'thorga Framework 0.870.0): 3 of 3 claims; 14 notes, 5 days.**` The test
  list, the report, its JSON and the page each show it apart from **Passed: the owner**. It is never counted as a pass.
- **The weaker one says what it is**: `**Accepted, seen often, 4 Jan 2027 (...): 14 notes, 5 days, no fault noted.**`
- **The owner's verdict always stands over it**, either way.
- **It is worked out again at every reading**, never a flag somebody set. So it cannot outlive its evidence.

| What takes it back | What happens then |
| --- | --- |
| A `must` missed, or an order rule broken, in the accepted version or newer | Only notes from versions **newer than the fault's** count from then on, so a fix has to prove itself afresh |
| A save check with that row finds a fault | The same. It stands after that save is replaced (kit 1.355.0) |
| An error of ours from the row's own code (TA5) | The same |
| The row's words, its version or its evidence change | Its claims are read again, then it is judged on what counts |
| The owner says no, or presses **Take back** | It waits for the owner's own word, and proof no longer moves it |

**A save being replaced takes nothing back** (the owner's card of 29 Dec 2026, "Remember them"; kit 1.355.0). Test-pass reads the newest four
saves, and until then a row lost its sentence when the save that showed it was gone: row 539, and row 30's acceptance. Every note a save
gives is now remembered, good and bad, so days and saves add up over time. When something cannot be read at all, nothing is taken back and
nothing is newly accepted (1.354.1). `python scripts/test-pass.py apply --saves 60`, without `--apply`, remembers what every save on disk shows.

**A row taken back is work for a session, not for the owner.** It heads the report and is listed as a session starts, with the note
that did it. An error of ours that fits no row is listed by itself and takes back nothing.

**A row whose code changed later stays accepted, and says the version it was proven on** [A]. Asking for a new proof at every change
would send rows back and forth with each day's versions.

### TA5. The game writes failures too

Today a note is written once a session for each key, case and thing (`SeenInPlay.Wants` [C]), so a good first result hides a bad
second one. Three changes in D'thorga Framework, all behind its present seen-in-play setting, so **no new setting**:

- **A failed result is always written**, once a session for each key, case and thing, even after a good one.
- **An error of ours writes a note**: the mod, its version and the method it came from. phobos-modkit's `test-pass code` already knows
  which row's notes sit in which method.
- **A session's start writes a note** with the versions, so "no error of ours in 5 sessions" can be said. A silent log with the
  setting off then proves nothing, as it should.

**Cost**: to catch a later failure, the bound has to be worked out at every event, not only the first. That suits things that happen now
and then; code that runs every tick keeps to once a session unless its cost is measured. How errors are caught without slowing a log
flood is settled when the slice is planned. Keys with `must` are never among those the game notes only a sample of (`sp-s3.6`, agreed).

### TA6. What stays the owner's, made small

- **A sheet of looks** [O]: one picture at a time, the row's question above it in plain words, and **Y**, **N** or **skip**
  on the keyboard. A sound has a play button; wording is shown as text. Ten at a sitting, most consequential first.
- **The pictures are taken by the overnight game runs**, which photograph screens already ([game runs](game-runs.md), GR3).
- **A screen that did not change is not asked about again**: GR3 compares each with the last one accepted.
- **Nothing else is asked.** Rows waiting for play wait silently, with no count to work down.

### TA7. Guards on the machine's own word

- **A second reader** [A]: the session that wrote a row's claims never confirms them. Another reads the row and the code afresh and
  agrees or sends it back. Both names are kept with the claims.
- **A small spot check by the owner** [O]: three accepted rows a week, at random. A "no" takes that row back, and every row accepted
  on the same note with it. **Rows accepted as seen often are drawn first** [A], being the weaker.
- **If the spot check goes badly, the weaker way stops** [A]: with 3 or more "no" among the last 12 rows seen often, no more are
  accepted that way until the owner has been asked.
- **A proof must be able to fail** [A]: for each `must`, a test feeds the tool a bad figure and sees the row taken back.

### TA8. Figures and evidence without the owner

**Rows seen often with no figures (339).** They may be accepted as seen often meanwhile; this turns them into proven
ones, in order of least work:

1. **44 of them already carry figures on every key noted** [C]; nobody wrote what they should be. This needs the map only.
   (It is a different 44 from the rows that have figures.)
2. The rest need a figure in the note itself: sessions change them in batches by area. They prove themselves as the owner plays.

**Rows with no evidence (514).** Each is read once and sorted. The word search only hints at the shares: 306 speak of a window, tab,
button or setting, 129 of a look or sound, 73 of a dev action and 23 of a copy of a save, with overlaps.

| Sorted as | What a session does |
| --- | --- |
| The game can note it | A note with a figure or a result |
| A save shows it | A save check |
| Only a dev action or a copy of a save shows it | A script for the overnight runs (GR8) |
| It is a look, a sound or words | Straight to the looks (TA6) |
| Another row covers it, or its feature has gone | Closed, naming the row or version; never counted as accepted |

**Rows mapped but never seen (1,037).** Some need rare events, some a dev action. **The overnight runs are the only way to most of
them** [I]: GR8 does a row's dev actions on a copy of a save, with nobody at the PC. **A run may prove a row, and the
row says it was a run** [O].

**The list must stop growing faster than it shrinks**: from slice `ta-s2`, a new row comes with its claims and their evidence in the same
commit, or the gate refuses it.

### TA9. The shared rule

phobos-modkit's `rules/every-session.md` says today: "**Nothing counts as tested until the owner says so**, so never claim a test the
owner has not reported: a build, a unit test, a run on a fixture or a browser audit is never a test in the game or on screen."

**Only the owner changes it.** They chose "Two words, kept apart" [O]. That card spoke only of proof, and they also chose to accept rows
seen often, so the wording below names both. **The owner said yes to these exact words on 23 Dec 2026**, and they stand in the shared rules
since phobos-modkit 1.315.0:

> **Only the owner's word makes a thing tested or passed.** A repository's test list may also **accept** a row without it, and always says
> on what: **by proof**, when every claim a machine can check was shown true in the running game by figures or checked results; or
> **seen often**, when it ran there many times, on several days, with no fault noted, which is weaker. Say "accepted", which of the
> two, and the version; never "tested" or "passed". A later fault takes it back. How a thing looks, sounds, reads or feels is only
> ever the owner's. A build, a unit test, a run on a fixture or a browser audit is never proof.

The rest of the rule, that nothing is labelled "untested", stays.

The same change then reaches every place that repeats the rule: this repository's `AGENTS.md` and `src/AGENTS.md`, the kit's
`docs/test-pass.md`, `docs/checks.md` and `docs/design-progress.md`, [game runs](game-runs.md), and Companion's `docs/test-list.md`.

## As built: `ta-s1` to `ta-s3`

**On the day it was built, 281 rows are accepted as seen often and none by proof** [C, the owner's list of 23 Dec 2026]. None by proof,
because no row's claims are written yet; that is `ta-s4`. Nothing was written into the test list: `test-pass apply` does that, and the
report works acceptance out at each reading.

| Of the 416 rows seen often that evening (402 when this was designed) | Rows |
| --- | --- |
| Accepted, seen often | 281 |
| Held back: their words may ask for a look, a sound or wording | 128 |
| The owner has already passed part of the row, so their word stands and the row waits for the rest of it | 7 |

**What differs from the plan, all agent choices for the owner to revise** [A]:

- **The word search is wider than the design's**, which would have let 12 more through. It also stops at "you see", "visible", "flash",
  "flicker", "blink", "flame", "smoke", "glitter", "trail" and "spark".
- **Figures that a claim needs but a note does not carry make the note "off"**, neither shown nor a fault.
- **The gate asks for claims from row 3040 on** (`claimsFrom`); the highest row was 3039 when it went in.
- **An error is ours only when the first method on its path that is not the engine's is ours.** One raised inside another mod's
  code that we called takes nothing back. Stricter than the log's own "our code was on the path".
- **At most 1,000 kinds of error are looked at in a session, and 100 noted.** A storm of the same error costs one look-up a line.
- **A session's start is noted once for each of our mods running**, and only when the game's log can be heard.
- **After a fault, another mod's notes for the row count only where they went on after it**; the mod at fault needs a newer version.
- **The first code to use it is row 751** (one hand-held worn, the rest put back): it reads the stack back and says when any was lost.

**What "no error in so many sessions" cannot see** (found by a second session's reading of the code, 23 Dec 2026):

- **Two different errors can count as one kind**: the same first line, starting in the same method of the engine's. If another mod's comes
  first, ours is not read that session.
- **A session counts as watched from its start**, even if it later stops hearing errors: past the 1,000 kinds or 100 notes, when the
  game's log stops for good, or when the setting was switched on part-way.
- **An error while a save loads is written at the first frame of play.** Quitting before that loses it, and that session's start too.

**Left for later slices:** the spot check and the rule that stops the weaker way (TA7) come with the Tests page, `ta-s5`. Companion
0.213.0 already shows a part whose notes say something went wrong under "Look into this"; `ta-s5` adds each row's standing, the accepted
counts and our own errors to its types, and `npx vitest run src/lib/shell/keptLayouts.test.ts` there then says what to write in
`config/kept-answers.json`.

**How code says something went wrong**: `Seen.WantsResult(key, held, on)`, then `Seen.Result(...)`, in D'thorga Framework's own `Seen`
classes. Other mods' `Seen` classes gain it when they first need it.

## As built: `ta-s4.1` and `ta-s4.2`, and the measure

On the owner's go for these two pieces only (23 Dec 2026). **The answer: reading clears the list, and proves almost nothing.** Every figure
here was measured on the owner's own notes that evening [C].

- **No row can be proven today**, even once a second reader agrees with every claim.
- **Six come close**: 442, 604, 1106, 1265, 1452 and 1643 lack only the second reader, and then the owner's look. All six come from the
  rows with a look word. **None of the 45 rows with figures comes close**, though they were expected to be the easiest.
- **41 more rows are accepted as seen often**: their look word was no request for a look ("draws" a current, "heard" on the radio).
  Two rows (1077, 1276) lost it, as they do ask for one. The total goes from 281 to 320.
- **87 of the 128 held rows really do ask for the owner**, and now say for what: a look, a sound, words or feel.

| | Held for a look word | Figures on every part | Together |
| --- | --- | --- | --- |
| Rows read (17 are in both) | 128 | 45 | 156 |
| Claims for a machine | 504 | 159 | 606 |
| Shown at least once by a note | 227 | 53 | 260 (43%) |
| **Nothing shows them** | **240** | **98** | **304 (50%)** |
| "No red error", which waits for watched sessions | 37 | 8 | 42 (7%) |
| Claims for the owner | 90 | 12 | 93 |

Row 282 was left out: it has figures, but the owner has already passed it.

**Why the figures proved so little:**

- **Most figures are our own sums, noted as we make them.** They show the code ran, not that the game took the result: "goodwill rises by 2"
  is noted from the rule's 2, never read back from the faction. Only six rows have a figure read back, and so a `must`: 36, 1077, 1983,
  2449, 2541 and 2707.
- **Some could never have failed.** A note written only when a loss is 3 dB or more cannot show a smaller one (1059); the same holds for
  119, 1193, 1195, 1259 and 1260. Their claims are marked as results, not figures.
- **A row says four to six things, and its note shows one or two of them.**
- **"No red error" can be shown by nobody yet**: no session has been played on Framework 0.877.0, which notes each session's start.
- **22 of the claims shown were seen only once or twice**, and proof asks for three times on two days.

| What the 304 claims need | Claims |
| --- | --- |
| Something read back after the change, or compared with what is true | 171 |
| A note of its own (a refusal's reason, something going out, a setting switched off) | 86 |
| One more thing in a note that is written now | 25 |
| A check that finds none wrong | 15 |
| A cost, measured | 7 |

**40 rows lack evidence for one claim only.** They are the cheapest to finish. The groups in the table are sorted by the words of each `needs` [A].

**Row 894 (the Yagi beam's gain) was out of date; the code is right** [C]. The row said about 7 dBi pointed and −13 behind, and the game
noted 9 and −16. The beam as built has 7 dBi and 20 dB front to back, so −13. Its longer boom, added in Radio 0.167.0 after the row was
written, has 9 dBi and 25 dB, so −16. The row now gives both, and its claims pick the two ends apart.

**Worth knowing about the 41** [A]: "seen often" does not ask whether every claim has evidence, and each of the 41 has at least one that
nothing shows. That is the weaker way as the owner chose it, and it still says so.

**The second reading, done the same night** by another session, each row beside its notes and the code that writes them [C]. **It agreed with
100 of the 156 rows and corrected 56.** A corrected row waits for another reader, as nobody checks their own claims.

| What was wrong (a row can have two) | Rows |
| --- | --- |
| **Something the row says had no claim** | 577, 704, 712, 778, 808, 814, 875, 883, 902, 1066, 1071, 1076, 1077, 1317, 1457, 1565, 1643, 1856, 1962, 1983, 1992, 2149, 2217, 2296, 2449 |
| **A claim said more than its note shows** | 119, 149, 374, 677, 707, 710, 862, 887, 915, 1025, 1060, 1065, 1860, 2164, 2344, 2704, 2810 |
| **One claim stood for several things, or was met by notes of others** | 921, 1058, 1068, 1215, 1265, 1391, 1392, 1393, 2640 |
| **The row's own words were out of date** since Framework 0.479.0 | 143, 604 |
| **A plain fact was left to the owner**, though a note could carry it | 710, 1059 |
| **A `must` that could never miss** | 2707: its note is written only when something was carried |
| **A feel was called a look** | 876 |

- **The other five `must` figures can miss**: 36, 1077, 1983, 2449 and 2541. 2449 would also call a fault if the owner let their last client
  state go.
- **677's note shows nothing of its ring**: it is written for anything selected on the world map, before the ring is drawn.
- **1215's "an immediate letter opens the mail"** had 93 notes, and only 3 were of an immediate letter; the rest were senders the owner set to open it.
- **Of the six that came close, 442, 1106 and 1452 stand** and are the first accepted by proof, with the look left for the owner. 604, 1265 and 1643 were corrected; for 1265 no
  note yet shows the small dish on its tower.
- **710 and 1059 are now accepted as seen often**, as neither has a claim left for the owner.

**The third reading, of those 56** (23 to 24 Dec 2026, another session, against the owner's own notes and the code) [C]. **It agreed with 31 and
corrected 25**, which wait for a reader once more. No row is newly accepted by proof: 442, 1106 and 1452 are still the only three.

| What was wrong (a row can have two) | Rows |
| --- | --- |
| **Something the row says had no claim** | 577, 712, 778, 915, 921, 1066, 1068, 1071, 1076, 1215, 1565, 1643, 1962, 2704 |
| **A claim said more than its note shows** | 143, 707, 1060, 1391, 1392, 1457 |
| **A claim was met by notes of others**, or stood for several things | 143, 374, 707, 1058, 1457 |
| **A figure or note that was there went unused** | 604 (how many flares), 1856 (the words read out), 1962 (heard before it sees her) |
| **A `must` that a player's own choice could miss** | 2449: letting the last client state go is no fault, so it is a result now |

- **1058's notes were all of the heavy tracking beam**, which is row 1088's. The ordinary one has not been noted once.
- **1391 can't show the air-search radar's tower as noted today**: the upgrade draws two pictures there, and only the first, the ground, writes a note.
- **143's notes were partly the A-10's and the Hind's**, and a salvo is noted alike whether the button or the dispensers fired it.
- **374 has no note of Prussian blue being given**, only of the tablets and the marrow stimulant.
- **143, 374 and 1457 are no longer accepted as seen often**: 143 has 2 notes of a Harrier that count, 374 lacks the Prussian blue, and 1457 has no note of smoke.

**The fourth reading, of those 25 and rows 3074 and 3075** (24 Dec 2026, another session, the same way) [C]. **It agreed with 16 of the 27 and corrected
11**, which wait for a reader once more. No row is newly accepted by proof: 442, 1106 and 1452 are still the only three.

| What was wrong (a row can have two) | Rows |
| --- | --- |
| **Something the row says had no claim** | 577 (failed at nothing), 915 (the Log's line; no pair to relay between), 921 (the Log's line), 1076 (the message), 1215 (the alert), 1392 (the dishes are gone), 1962 (told again after flying out of hearing and back) |
| **A claim said more than its note shows** | 778: the note says a chat was misheard, never that the link was faint. 3075: a launcher no radar guides may have one too far off, not none |
| **A claim was met by notes of others** | 1856: a video tape is noted as heard just as a voice is |
| **A note that was there went unused** | 577 (`vehicles.part-replaced`, for the new turbo), 1962 (`aircraft.warning-receiver`, for all three old warnings), 3074 (the upgrade taken off) |
| **A `must` that could never miss** | 3074: its note is written only for a launcher beyond the radar's reach, so it is a result now |
| **What a claim needs was out of date** | 921: a note of people sent indoors exists, but reads alike for a landing and a sighting |

- **3074 and 3075 leave plain facts to the owner still**: how many launchers the window counts, what the far launcher and the alert say, and that the alert goes once
  a radar guides the launcher. A new row may not say what it lacks, so each needs its note first, in the next version that touches air defence.

**The agent's advice** [A]: do not read the remaining rows for proof yet. Give notes to the 40 rows one claim short first, and write new
notes to read the result back from the game. **The owner chose exactly that** [O, card `ta-after-measure`, 24 Dec 2026]: it is slice `ta-s10`.

**The rows for `ta-s10`: 31 on 24 Dec 2026** [C], counted from `config/test-evidence.json` after the third reading, as the rows with exactly
one claim that still has a `needs` (the first measure's 40 came before two readings corrected them). Count again before starting: 447, 750, 884,
897, 943, 1084, 1136, 1177, 1181, 1193, 1195, 1217, 1259, 1269, 1282, 1298, 1299, 1321, 1392, 1566, 1643, 1796, 1861, 2032, 2062, 2114, 2163,
2202, 2341, 2467 and 2644. For each, its `needs` says what the note must show. A corrected row still waits for a reader who did not write its claims.

## As built: `ta-s4.3`, `ta-s6.1` and `ta-s10`

On the owner's go of 24 Dec 2026 [O]. **The answer: every row that has run, or has no evidence, is now read, and reading is done.** What is left is
notes, play, and one card. All counts are from the owner's own notes that day [C].

- **`ta-s4.3`: the 270 other rows seen often** now have claims, about 2,030 of them. 917 still have nothing that shows them, and only 4 rest on a
  figure that must hold: proof stays as dear as [the first measure](#as-built-ta-s41-and-ta-s42-and-the-measure) said.
- **Reading made the shorter list longer again.** Accepted as seen often fell from 326 rows to 130, and 98 of those that left did so because reading found
  a claim about wording alone. That is the rule working as written, and the owner has since changed it: **wording alone no longer holds a row back** (card `ta-often-words`, [slice `ta-s11`](#as-built-ta-s11)).
- **`ta-s10`: 23 of the 31 rows have their note**, read back from the game. They need play, then the measure: how many are proven.
- **None of these claims has had its second reader**, so none can be proven yet. The session that wrote them does not check them. **12 rows lack
  only that reader and then the owner's look**: 434, 727, 1189, 1226, 1329, 1742, 1858, 1919, 1933, 2064, 2240 and 2714.

**The eight rows of `ta-s10` with no note, and why** [A]: a note would only repeat the code's own sum (1217, 1259, 1321, 1643), or the row needs
several readings that belong in a note each (1084, 2032, 2341, 2644).

### `ta-s6.1`: the 516 rows with no evidence, sorted

| What the row needs | Rows | Of them small |
| --- | --- | --- |
| A note | 290 | 267, and 10 whose note was there already |
| The owner's look, and nothing else | 96 | |
| A run on a copy of a save (`ta-s8`) | 84 | 67 |
| A save check | 39 | |
| Nothing: what it asks about is gone | 7 | |

- **The seven are closed**, not passed: 82, 489, 899, 1959, 2243, 2245 and 2459, each naming the row that replaced it. A closed row leaves every count
  (kit 1.334.0).
- **Each row's claims and what each still needs are in `config/test-evidence.json`**, so the next batch starts from the `needs`, not from the row.
- **`ta-s6.2`'s first batch: 36 rows**, those a single note short; 420 and 554 were too, but each needs more than a note. The rest go by area, best together: one note at the start-up vehicle bindings report
  serves 427, 429, 430, 431, 723, 770 and 773; one with the peak dose at recovery serves 755 and 759.

### What the readers found on the way [C, from the code and notes, not from play]

| What | Rows |
| --- | --- |
| **The row's words are out of date** and want rewriting from what the mod does now | 53, 87, 114, 367, 477, 478, 484, 620, 622, 658, 705, 770, 774, 785, 821, 859, 890, 892, 908, 1137, 1270, 1302, 1547, 1620, 1733, 1742, 1771, 1862, 1881, 1939, 1946, 1961, 2106, 2150, 2244, 2375, 2515, 2739, 2936, 3022 |
| **Accepted on another case than its own**, now corrected | 339, 482, 816, 1493, 1841, 1867, 1969, 2227 |
| **A note shows less than it says** | 117 (only fluids kits seen), 151 (written before the shot), 974 (written though nobody heard), 1543 (not which radar), 2118 (the net switch, never its case), 2382 (never for two desktops) |
| **Perhaps a fault in a mod**, each to be looked into before it is called one | 65, 258, 385, 390, 412, 448, 691, 696, 926, 1011, 1093, 1795, 1816 (hours with no power may show red), 2213, 2464, 2514, 2573, 2842, 2972 (a removed mod's aircraft flies on until its route ends) |

## As built: `ta-s11`

**The answer: rows accepted as seen often went from 131 to 242** on the owner's list of 27 Dec 2026 [C]. The 111 that joined them had only wording
left for the owner (98 when the card was written); no other row moved. Their sentence in the test list ends "its words left for the owner".

- **A row nobody has read is still held by the word search**, whichever word it finds [A]. Until its claims are read, nothing can say what is left for
  the owner, so accepting it would drop the question. It costs little: 4 rows that reach the bar, each on a word about seeing.
- **The spot check draws these rows too** [A]. Their wording comes last on a long shelf, so without the draw nobody might ever check one.
- **They no longer count as waiting**, in the kit's report, in a session's short list or on the Companion's Changes page.
- **A row proven but for its wording is treated alike** [A], though there is none yet.

## What the owner would see

The Tests page in D'thorga Companion, in this order:

| Shelf | What it asks |
| --- | --- |
| **Yours to look at** | A few pictures, sounds or lines: Y or N |
| **Accepted** | Nothing but three a week as a spot check. Proven and seen often are marked apart; each row opens to its evidence, with **Take back** |
| **Taken back** | Nothing. Says what went wrong; a session looks into it |
| **Waiting for play** | Nothing |

```mermaid
flowchart LR
  P[The owner plays] --> N[Notes with figures, and failures]
  G[Game runs overnight, on a copy] --> N
  S[Save checks] --> J
  N --> J{Every machine's claim shown, no fault?}
  J -->|yes| A[Accepted by proof]
  J -->|not all, but seen often| O2[Accepted, seen often]
  O2 -->|its claims shown| A
  O2 -->|a later fault| T
  J -->|not yet| W[Waiting, asks nothing]
  A -->|a later fault, or changed words| T[Taken back: a session's work]
  T -->|a newer version proves itself| A
  L[Looks, sounds, words] --> O[The owner: Y or N]
```

## The design rule's questions

| Question | Answer |
| --- | --- |
| What does it let the owner do? | Play, and let rows settle themselves; judge looks from a sheet of pictures |
| What does it stop them doing? | Nothing: any row can still be judged, and their word stands over the proof |
| How does it change the way they test? | They are asked only what a machine cannot see |
| What outside notices? | Nothing in the game. The Designs page, with a count of its own beside "seen in play" [O], and sessions' starting lists |

**Risk to a colony: none** [A]; notes are written behind the present setting. **The real risk is a false acceptance**: a claim missed
when a row was read, a figure that cannot fail, or a row seen often that never did what it says. TA7 is there for that, and will not catch everything.

Asked on the Decisions page on 24 Dec 2026, answered 27 Dec 2026 [O]:

8. **98 rows ran many times with no fault and still ask only whether some wording is right. Should they stay on your list?** (`ta-often-words`)
   - **Chosen: Accept them but for their words** (the lean). They leave the list as seen often. Their wording waits under Yours to look at, last.
   - Keep them waiting: none is accepted until its wording is read.
   - Let the words check judge wording, so only looks and sounds stay the owner's.

   **Slice `ta-s11` [built it](#as-built-ta-s11).** What is asked of a row changed in one place, the kit's `testpass_accept.py`: a claim of wording no longer
   stops "seen often", and is kept as what is left, as proof already keeps a look. A look, a sound or a feel still stops it [A].

## Slices

| Slice | What | Waits for |
| --- | --- | --- |
| `ta-s1` | The shared rule in the owner's wording, everywhere it is stated | Their yes to the words in TA9 |
| `ta-s2` | The kit: both ways of being accepted, taken back, claims and `must`; the gate holds new rows to claims | `ta-s1` |
| `ta-s3` | The game writes failures, errors of ours and session starts | Agreed turns with `sp-s3.6` on `SeenInPlay.cs` |
| `ta-s4` | Claims read for the 402 rows seen often: those with a look word first, then the 44 with figures (both [built](#as-built-ta-s41-and-ta-s42-and-the-measure)), then the rest ([built](#as-built-ta-s43-ta-s61-and-ta-s10)) | `ta-s2`, `ta-s3` |
| `ta-s5` | The Tests page's four shelves, Take back, the spot check (built: kit 1.334.0, Companion 0.222.0) | `ta-s2` |
| `ta-s6` | The 514 rows with no evidence: sorted, then given notes and checks | `ta-s2`, `ta-s3` |
| `ta-s7` | The sheet of looks, a sketch | `ta-s5`; game runs' pictures |
| `ta-s8` | Overnight runs that prove rows (GR8), a sketch | `ta-s2`, `ta-s3` |
| `ta-s9` | The 1,595 rows seen seldom or never yet, a sketch | What `ta-s4` teaches |
| `ta-s11` | Wording alone no longer keeps a row from being accepted as seen often; it waits last under Yours to look at (TA2, card `ta-often-words`) | Built: kit 1.338.0, Companion 0.223.0 |
| `ta-s10` | The one missing note for each row a single note short, read back from the game; then stop and measure ([the rows](#as-built-ta-s41-and-ta-s42-and-the-measure)) | Its notes are built; the measure waits for play |

`ta-s10`'s notes now wait for play and a second reader: how many of its rows are then proven shows whether proof is worth its cost.

`ta-s3` can start beside `ta-s1`: it changes no rule, and every day it runs gathers better evidence.

**The first measure of success** is the 44 rows with figures: how many are proven once read, and how many claims were missing. If that is
poor, stop and rethink before reading 2,000 more. **The relief comes sooner**: `ta-s2` alone clears the rows seen often.

## Fitted to the other designs

| Design | What it means |
| --- | --- |
| [Companion's own speed](companion-speed.md), `sp-s3.1` | Its session agreed, 23 Dec 2026: tallies kept for each part, mod, version and source, with days, saves and things as sets, room for a "fault" group, and the version of an order rule's breaking note. Built in phobos-modkit 1.313.0, and its files are free |
| The same, `sp-s3.6` | The game samples three loud keys. Never one with `must`; it leaves room in `SeenInPlay.cs` for failures |
| [Seen-in-play checks](../archive/test-automation.md#seen-in-play-checks-figures-order-parts-and-staleness-18-nov-2026) | Its limit "a note still never passes a row" stands: notes may lead to a row being accepted, and only the owner passes one |
| [Test automation](../archive/test-automation.md) | Its save checks and saved histories become proof as they are |
| [Game runs](game-runs.md), GR3 and GR8 | Pictures for the looks, and runs that prove rows. GR8's "never marks a row passed" stands |
| [Design progress](../archive/design-progress.md) | "Seen in play" is the owner's verdicts only, by card `dp-seen`; accepted rows get a count of their own beside it [O] |

**What a next game needs:** its mod writing notes with figures and failures, and its own map. The kit's and Companion's parts are
game-free.

## The cards

Asked and answered in conversation, 23 Dec 2026 [O], so they were never put in `config/decisions.json`. Every option as offered, the
chosen one first.

1. **What may a test row be accepted on without you?** (`ta-what-counts`)
   - **Chosen: Also seen often with no fault.** Clears the most at once, but by the agent's sample most would be accepted for more than
     was shown. (With figures and checked results, not instead of them.)
   - Figures and checked results (the agent's lean).
   - Figures only.
2. **Which wording should the shared testing rule take?** (`ta-rule-wording`)
   - **Chosen: Two words, kept apart** (the lean). Only the owner's word makes a thing tested or passed.
   - Accepted counts as tested, saying which of the two it was.
   - Keep the rule as it is; acceptance only hides rows.
3. **How should looks, sounds and wording reach you?** (`ta-looks`)
   - **Chosen: A sheet, ten at a time** (the lean).
   - Taken as fine after 30 days with no complaint, under a label of its own.
   - As now, on the Tests page.
4. **May the game running by itself overnight, on a copy of a save, prove a test row?** (`ta-runs`)
   - **Chosen: Yes, marked as shown by a run** (the lean).
   - It helps, but the owner's own play must show it once.
   - No.
5. **How many accepted rows as a spot check?** (`ta-spot-check`)
   - **Chosen: Three a week** (the lean).
   - Ten a month.
   - None.
6. **What should an accepted row do to a slice's "seen in play" on Designs?** (`ta-slices-seen`)
   - **Chosen: A count of its own beside it** (the lean).
   - Count as seen.
   - Not show at all.

Asked on D'thorga Companion's Decisions page on 23 Dec 2026, answered 24 Dec 2026 [O]:

7. **Reading 156 rows' claims proved none of them. What should come next?** (`ta-after-measure`)
   - **Chosen: Finish the 40 rows one note short** (the lean). A session adds that one note to each, reading the result back from the game.
   - Read the other rows first: writes down what each claims, with no code.
   - Leave them as seen often: only new rows, and rows a fault takes back, get claims and proof.

## Agent choices, owner to revise [A]

- The bar: 3 showings on 2 days for each claim, over the present 10 notes, 3 days and 2 saves or things.
- A row seen often with a look word waits to be read; the weaker way stops at 3 "no" in the last 12 spot checks.
- A second session confirms each row's claims.
- Later code changes do not take a row back; the version it was proven on is shown.
- After a fault, only versions newer than the fault's count.
- Rows waiting for play ask nothing and show no target.
- The order of the slices, and stopping to rethink after the first 44.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (23 Dec 2026):** **slices `ta-s1`, `ta-s2` and `ta-s3` are built** (phobos-modkit 1.315.0 and D'thorga Framework 0.877.0), on the
owner's word of the same day: "Yes to the wording, and go ahead and start building, all as a new session though". The yes is to the exact
words in [TA9](#ta9-the-shared-rule). [What was built, and what differs from the plan](#as-built-ta-s1-to-ta-s3). **Pieces `ta-s4.1` and
`ta-s4.2` are built too**: 156 rows' claims are written, and [the measure is poor](#as-built-ta-s41-and-ta-s42-and-the-measure): none
could be proven today. **`ta-s10` has the owner's go** (24 Dec 2026): the one missing note for each row a
single note short of proof. **That note is written for 23 of the 31 rows, and `ta-s4.3` and `ta-s6.1` are built** (Framework 0.902.1 and Radio Framework 0.557.1, on the
owner's go of 24 Dec 2026: "go through, `ta-s4`, towards, `ta-s6`"): [what they showed](#as-built-ta-s43-ta-s61-and-ta-s10). **`ta-s5` is built**
(kit 1.334.0; the page in D'thorga Companion 0.222.0, whose design record says how it works). **`ta-s11` is built** (kit 1.338.0, Companion 0.223.0):
[wording alone no longer holds a row back](#as-built-ta-s11). `ta-s6.2` has its first batch, and 283 rows of it are left. Slices `ta-s7` to `ta-s9` wait for a go. The owner answered all six cards on the day it was designed ([the answers](#the-cards)). Slices:
`config/designs/ta.json`.

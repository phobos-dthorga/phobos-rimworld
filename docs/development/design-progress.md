# Design progress: how far along each design record is (18 Dec 2026)

**Status (22 Dec 2026):** **slice `dp-s6` is built** (the owner's card `sp-seen-on-screen`, 22 Dec 2026: "Companion gets its own test
list"; the go was starting its session the same day), in phobos-modkit 1.310.0 and D'thorga Companion 0.206.0. D'thorga Companion
keeps a test list of its own, `docs/test-list.md` there, shown on its Tests page under D'thorga Tools, and **a slice's `tests` may
name a row in another repository's list**, `{"repository": "phobos-companion", "row": "6"}`. A repository not on the PC is noted,
never refused. Slices `dp-s3`, `dp-s4`, `ho-s4` and `fa-s6` name their Companion rows; a later slice built there names its own.

**Slice `dp-s4` is built** (the owner's go of 19 Dec 2026: "Create new sessions for the next lot of
work"), in phobos-modkit 1.286.0 and D'thorga Companion 0.198.0: "seen in play" is worked out from the owner's test-list verdicts,
true once every test row a slice names has passed, with a count until then (card `dp-seen`). **A slice names its test rows in a new
`tests` field** [A: the field's name, since `rows` already holds the record's rows], and the verdicts are read by the kit's
test-pass code (DP9). The Designs page shows the count beside the mark and each named row as a button for Tests. **Slice `dp-s3` is built** (the owner's go of 19 Dec 2026: "Go ahead with dp-s3"), in phobos-modkit
1.285.0 (each wait's kind, `needsYou`, `lastChanged`) and D'thorga Companion 0.197.0: a Designs page and one Home "Needs you"
row per slice waiting on the owner (DP10). **Slice `dp-s5` is built** (the owner's go of 19 Dec 2026: "Create new sessions for the next lot of work"; card `dp-convert`: the three active records first): the strategic submarine, world industry and faction attacks records are converted, as `config/designs/sub.json`, `wi.json` and `fa.json`, each with a `since` of the next versions not yet written, and built marks only where a changelog names the work; their status lines stay and point to the lists. No card of theirs was open, and `outstanding-work.md` rows SB-A and SB-C are closed as slices `sub-s1` and `sub-s11`. phobos-modkit 1.287.0 takes a built mark older than `since` on the list's word (their changelogs came before the lists) and allows a piece numbered 0. The other records convert when next touched. **Slice `dp-s1` is built** (the owner's go the same day: "Go ahead with dp-s1"), in phobos-modkit
1.283.0 and pinned here: the format (one JSON list per project in `config/designs/`, the kit's `docs/design-progress.md`) and
`design-progress list`, `check` and `brief`. This record's own list is `config/designs/dp.json`, the first project. **`dp-s2` is
built** (the owner's go of 18 Dec 2026: "Go ahead with dp-s2"), in phobos-modkit 1.284.0 and pinned here: the gate's "design
progress" step holds the lists to the changelogs (DP7), cards and picks carry `slices` (DP6), and "answered" is worked out. Card
`dp-other-repository` was answered "Name the repository": a built entry names it, read from a submodule or the games list.
**The owner answered all seven cards on 18 Dec 2026, each as the agent leaned**
([the cards](#the-cards)): one JSON list per project in `config/designs/`, a Designs page plus a Home row, the active records
first, and seen in play when every named row has passed.
The three gaps found while it was written ([found while writing](#found-while-writing-this-record-18-dec-2026-c)) are **built**,
each a small fix of its own outside these slices: the gate step and one name for a claimed file in phobos-modkit 1.281.0 (pinned
here), and a Decisions page that says why in D'thorga Companion 0.196.1.

**The answer first.** Every design record splits its work into **slices with stable IDs**, kept in **a list tools can read**. Each
slice shows **four steps**: designed, answered, built and seen in play. It also shows **what it waits on**: open cards, art picks,
a go, or another slice. Only two of these are ever typed by hand: whether the slice is firm, and where it was built. **The rest is
worked out** from what already exists: the cards in `config/decisions.json`, the picks in `config/picks.json`, the changelogs and
the owner's test-list verdicts. A gate check holds the list to the changelogs. The format and the checker go in phobos-modkit, the
page in D'thorga Companion, and each game's repository holds data only.

Labels: **[O]** the owner's words or choice; **[A]** the agent's proposal, for the owner to revise; **[C]** read in the kit's, the
Companion's or this repository's files on 18 Dec 2026; **[I]** the agent's inference. Cards: `config/decisions.json`, ids `dp-`.

## Read this first

- **"Seen in play" comes only from the owner's test-list verdicts** [O]. A seen-in-play note from the game, a build or a unit test
  never moves a slice there. A slice with no verdict shows nothing in that step; **it is never labelled "untested"** (the shared
  rule, owner 7 Dec 2026).
- **A slice ID is never reused** [O]. A slice that is dropped or merged stays in the list, marked so, with its reason.
- **Firm slices and sketches are kept apart** [O]. A sketch is an idea of a slice that may still change shape. It may wait on
  cards but can never be marked built: firm it first.
- **The list changes in the same commit as the work** [O]. The commit that builds a slice marks it built, and the gate refuses a
  changelog entry naming a slice the list does not show as built, and the other way round.
- **Cards name the slice they block** [O], with a new field in `config/decisions.json`. Old cards without it still work.
- **Claims cover the list** [O]. Take a claim on the list's file before changing it, as for any shared file. The claims board
  needs no change for this [C].
- **Game-free** (the shared rule, 22 Nov 2026): nothing in the format names RimWorld. A second game needs only its own list files.

## What the owner asked [O]

The owner's idea of 18 Dec 2026: D'thorga Companion shows how far along each design record is, such as the strategic submarine,
world industry and faction attacks, **slice by slice: designed, answered, built, seen in play**, and **what each slice waits on**:
open cards, art picks, a go.

Agreed in chat the same day:

1. Every slice has a stable ID and a state, in a list tools can read, updated in the same commit as its work.
2. Cards name the slice they block.
3. A gate check compares the list with the changelogs.
4. Firm slices are kept apart from sketches, and IDs are never reused.
5. Claims cover shared lists.

Left open, and each now a card: the format (`dp-format`), where the list lives (`dp-where`), a Designs page or a Home panel
(`dp-page`), and how old records convert (`dp-convert`). A fifth card, `dp-seen`, asks when a slice counts as seen in play.

## What there is today [C]

| What | Where it is kept | What it says about a slice |
| --- | --- | --- |
| A record's status | One `**Status (date):**` line at its top (`docs/AGENTS.md`); `scripts/check-doc-status.py` checks it against a build | Prose for a person, with no IDs a tool can follow |
| Slices and pieces | Each record's own headings: world industry's "Slices proposed" and its plans for slices 2 to 4, faction attacks' slices 1 to 3, the submarine's parts (B, E, the yard) | Named in words ("slice 4, Places", "the yard's second slice"), no IDs |
| Rows of a design | Record rows such as IN1-IN54, FA1-FA124, YD1, PE1-PE36 | Stable, but a slice is a group of rows, and no tool knows which |
| Cards | `config/decisions.json`: `id`, `question`, `options`, `lean`, `why`, `from` (the record), `asked`; answers in the Companion's `decisions/<repository>.jsonl` (kit `docs/decisions.md`) | Which record asked, never which slice it blocks |
| Picks | `config/picks.json`; answers in the Companion's `picks/<repository>.jsonl` (kit `docs/picks.md`) | Nothing about a slice |
| Builds | Each mod's `CHANGELOG.md` | Names slices in prose, in many ways: "slice 4 of docs/development/pipe-undersides.md", "the fourth piece of world industry's 'watch only' slice", "the first slice of the strategic submarine's yard" |
| Test rows | `docs/development/in-game-test-pass.md`, mapped by `config/test-evidence.json`; verdicts in the Companion's folder; each row names its versions (kit `docs/test-pass.md`) | Rows name record rows ("TB19", "TF9") and versions, never a slice |
| Open work on Home | The Companion's Home counts `docs/development/outstanding-work.md` tables by their Status column (Companion `docs/architecture.md`, "Home") | Loose items, not slices |
| Claims | The kit's claims board, a claim per thing named ("docs/development/world-industry-slice-2.md") | Works for a list file as for any file |

So the facts mostly exist. What is missing is **one ID per slice that the cards, the changelogs and the test rows can all
name**.

## The design

### DP1. A design project and its slices

- **A project** is one piece of design work, under one record or several: "the strategic submarine" spans its overview and its
  parts' records; "world industry" spans its record and its slice plans. A project has an ID (`sub`, `wi`, `fa`), a title, its
  records, and its slices in order [A].
- **A slice** is a piece of work that can be built and released on its own. It may hold **pieces**, as world industry's slice 1
  was built in four. One level of pieces only: a piece never has pieces [A].
- **A slice names the record rows it builds** (`IN10-IN17`), where the record has rows, so the page can open the record at them.

### DP2. Stable IDs, never reused

- **A slice ID is the project's ID, then `s` and a number**: `wi-s2`. **A piece adds a dot and a number**: `wi-s2.3` [A]. Numbers
  follow the order the slices were planned in, never the build order, so an ID never needs to change.
- **A project with parts takes the part's prefix as its card prefix already does**: the submarine's yard is `sub-yd`, so its
  second slice is `sub-yd-s2`, beside the `yd-` cards [A].
- **IDs are never reused** [O]. A dropped slice stays as `"state": "dropped"` with `"why"`; a merged one as
  `"state": "merged", "into": "wi-s3"`. The checker refuses a list that loses an ID it had (it compares with the last commit) and a
  second slice with the same ID [A].
- **A project ID is unique across the repository**, and the checker refuses two projects sharing one [A].

### DP3. Firm slices and sketches

- **Each slice is `firm` or a `sketch`** [O]. A firm slice has a plan the owner has seen: its pieces, its rows, its cards. A
  sketch is a line in a record's "later" list.
- **The page shows sketches apart**, below the firm slices and greyed, with no steps drawn: only "sketch" and what it waits on [A].
- **A sketch can never be marked built, and never names a version**: the checker refuses it [A]. Firming a sketch is a one-word
  change in the same commit as the plan that firms it.

### DP4. The four steps, and which are typed

The owner's four steps [O], and how each is known [A]:

| Step | How it is known | Typed by hand? |
| --- | --- | --- |
| **Designed** | The slice is firm in the list | Yes: `firm` |
| **Answered** | No open card names the slice: every card in `config/decisions.json` with this slice in its `slices` is gone (acted on) | No: worked out from the cards |
| **Built** | Every piece names the mod versions it was built in, and each of those changelog versions names the slice | Yes: `built`, checked against the changelogs |
| **Seen in play** | The owner's verdicts on the test rows the slice names in its `tests`, here or in another repository's test list (`dp-s6`; card `dp-seen`: when every one has passed, with a count until then) | No: worked out from the verdicts |

**Only two things are typed, so the list can hardly drift.** "Answered" is the absence of open cards, and "seen in play" is the
verdicts. Neither is ever written by a session [A].

A slice's steps need not come in order. A slice may be built with one card still open, when the owner answered "build it, ask
later" [I]. The page shows each step as it stands, never assuming the earlier ones.

### DP5. What a slice waits on

Shown beside each slice, worked out wherever possible [A]:

| Waits on | Where it comes from |
| --- | --- |
| **Open cards** | Cards in `config/decisions.json` whose `slices` name it, with their questions; answered cards waiting for a session show as "answered, to act on" |
| **Art picks** | Picks in `config/picks.json` whose `slices` name it (the same new field) |
| **A go** | The slice's `go` field: `"waits"` until the owner gives it, then the date and the owner's words. A session records the go in the commit that starts the slice's work |
| **Another slice** | The slice's `after` field: `["wi-s3"]`. It shows as waiting while that slice is not built |
| **Art the owner draws or commissions** | Free words in `waits`, such as "the hull drawing, card sh-outside-drawing". The page shows them as they are |

### DP6. Cards and picks name their slice

- **A new optional field, `slices`, a list of slice IDs**, in each card of `config/decisions.json` and each pick of
  `config/picks.json` [O, field name A]. The kit's `decisions` and `picks` reports carry it through, and the Companion's Decisions
  page shows the slice beside the question.
- **The checker refuses a slice ID no project lists** [A].
- **A card from a record whose project is listed, but naming no slice, is reported, not refused** [A]: some cards are about the
  whole project.
- Cards asked before the field existed stay as they are. A session adds `slices` when it next touches the card [A].

### DP7. The gate check: the list against the changelogs

A gate step, "design progress", run by `check-all.py` through the kit [O, form A]:

1. **A changelog entry names its slice by ID in its opening paragraph**, written as `slice wi-s2.3`, where record rows are
   named today [A]. **Never in an item**: a mod's items are players' news, and the shared changelog rule keeps record codes out
   of them. The bold opening of an item stays as it is, since the tools match entries by their openings (the shared rule).
2. **Every piece marked built names a mod and version, and that version's entries in the mod's changelog name the piece.**
   Otherwise the gate fails, naming both.
3. **Every changelog entry that names a slice ID finds that slice marked built at that version**, unless the entry says
   `toward slice ID` for work that leaves it unfinished. Otherwise the gate fails.
4. **The list must parse, its IDs must be unique and never lost, and sketches must not be built**, as DP2 and DP3.
5. **Changelog entries written before a project was listed are not read** [A]: the project records the first version it checks
   from (`since`), so old prose never fails the gate.

Because the gate runs on the staged tree (`scripts/AGENTS.md`), a commit that builds a slice but forgets the list, or the other way
round, is refused at commit time. That keeps the list current "in the same commit as its work" [O].

### DP8. Claims

- **Changing a list takes a claim on its file first** [O], as with any shared file: `claims take "config/designs/wi.json" --by
  SESSION` (or whichever file card `dp-where` chooses). Release it once committed.
- **One file per project keeps sessions apart** [I]. Today, while this record was written, `config/decisions.json` was held by one
  session with three others' uncommitted cards in it. One list for the whole repository would collect the same queue. That is the
  lean of card `dp-where`.

### DP9. Where each part lives (game-free)

| Part | Repository | What it is |
| --- | --- | --- |
| The format, its page and its schema | phobos-modkit | `docs/design-progress.md`, with the rest of the kit's config formats |
| The reader and checker | phobos-modkit | `python -m phobos_modkit design-progress list`, `check` and `brief`, with `--json` for the Companion |
| The gate step | phobos-modkit | One step in the kit's gate, which `check-all.py` already runs |
| `slices` on cards and picks | phobos-modkit | An optional field in the `decisions` and `picks` readers |
| Joining the verdicts | phobos-modkit | The `test-pass` code already finds the Companion's verdicts for a repository; `design-progress` reuses it, never a second copy |
| The page | D'thorga Companion | Reads `design-progress list --json` across every listed repository; only shows, never writes |
| The data | each game's repository | The list files, `slices` on cards and picks, `slice ID` in changelog entries, test rows named in the list |

**What another game needs:** its own list files, nothing else. The changelog paths come from the kit's products
(`products list`), which every repository already has [C], so nothing in the checker names a game or a folder of this repository.

### DP10. The Companion's page

What it shows [A], whichever place card `dp-page` chooses:

- **One block per project**, most recently worked on first: its title, its records as links, and a line of totals ("6 slices: 2
  built, 1 seen in play, 3 waiting").
- **One row per firm slice**: its ID and name, four steps drawn as marks (filled when done, empty when not, with no word for empty),
  and what it waits on as short links: a card opens the Decisions page at that card, a pick the Picks page, a version the
  Changes page at its entry, a row the Tests page.
- **Sketches below, greyed**, one line each.
- **Dropped and merged slices behind a "show all" switch**, so the IDs stay visible without crowding.
- **Dark theme**, as every Companion page; colours from its existing palette, the step marks never colour alone (each carries
  its word on hover and for screen readers).

### DP11. Converting the records there are

Card `dp-convert` decides the order. Either way [A]:

- A record converts by **writing its project's list**, adding `slices` to its open cards, and adding a `since` version so its
  older changelog prose is not read.
- **Its status line stays**, for a person, and says the list is kept in the list file.
- **`outstanding-work.md` stays for loose items** that belong to no design record. A row there about a listed slice is closed with
  "now slice ID" in the same commit [A].

## Slices of this design

Listed in the same form, so this record would be the first project, `dp` [A]:

| Slice | What it builds | Waits on |
| --- | --- | --- |
| `dp-s1` | The format (JSON, one file per project in `config/designs/`) and `design-progress list`/`check` in the kit, with tests on synthetic lists | A go |
| `dp-s2` | The gate step (DP7) and `slices` on cards and picks (DP6) | `dp-s1` |
| `dp-s3` | The Companion's Designs page (DP10), and a Home "Needs you" row per slice waiting on the owner | `dp-s1` |
| `dp-s4` | The verdict join, "seen in play" (DP4): every named row passed, a count until then | `dp-s1` |
| `dp-s5` | Converting the records: the submarine, world industry and faction attacks first, the rest when next touched | `dp-s2` |
| `dp-s6` | A slice built in D'thorga Companion can be seen on screen: Companion gets a test list of its own, and a slice may name rows in another repository's list (the owner, card `sp-seen-on-screen`, 22 Dec 2026; not chosen: stop at built, or rows in RimWorld's list) | A go |

## The four questions

Asked of a tool for the owner rather than a game behaviour, but answered anyway (`designs.md`):

- **What it lets the owner do:** see at a glance where each design stands and what it needs from them, without reading the
  records.
- **What it stops:** a slice quietly marked built with no changelog entry, or built with no mark; a card that blocks work nobody
  can see it blocks; an ID reused for different work.
- **How it changes the way they work:** a go or an answer is given against a named slice, and sessions start from the list
  rather than from prose.
- **What else notices:** the Decisions and Picks pages (the slice beside each card), the gate, and Home's "Needs you", where card
  `dp-page` puts it there.

No setting: it puts nothing of the player's at risk, and the game never reads it.

## Performance

The checker reads a few small JSON files and the changelogs, which the kit's `changes` already reads at gate time. The
Companion asks once when the page opens and when a repository changes, as its other pages do [A]. No figure is measured yet.

## The cards

The owner answered every card on 18 Dec 2026, each as the agent leaned [O]; the cards are removed from `config/decisions.json`.

| Card | The question | The owner's answer |
| --- | --- | --- |
| `dp-where` | Where does a project's list live? | One JSON file per project in `config/designs/` |
| `dp-format` | What format is the list? | JSON, as every other kit config |
| `dp-page` | A Designs page, a Home panel, or both? | A Designs page, plus one Home "Needs you" row per slice waiting on the owner |
| `dp-convert` | How do the old records convert? | The three active ones first, then each record when next touched |
| `dp-seen` | When does a slice count as seen in play? | When every test row it names has a passed verdict; counts shown otherwise |

**One new card, raised while building `dp-s1` (18 Dec 2026), waits** [A]: `dp-other-repository` asks how a slice built in another
repository names the changelog that `dp-s2`'s gate step reads. `dp-s1` was built in phobos-modkit, which is not one of this
repository's products. The lean is a `repository` field on a built entry, checked when that repository is on the PC and reported
when it is not. The card names `dp-s2` in its `slices` field, ahead of the reader that will read it.

## Found while writing this record (18 Dec 2026) [C]

The owner's Decisions page stalled while this record was being written. The cause was card `ls-collapse`, committed in 4ed07b22b,
whose option id `x1.5` breaks the kit's id pattern (lower-case letters, digits and hyphens). **The kit's reader refused the whole
file**, so every card in this repository vanished from the page, and **the gate had let it through**. The same check DP7 adds for the
slice lists belongs on the cards too. The owner asked for both gaps as cards [O]:

| Card | The question | The owner's answer (18 Dec 2026, as the agent leaned) |
| --- | --- | --- |
| `gate-reads-decisions` | Should every repository's gate refuse a decisions or picks file the kit cannot read? | Yes, a step in the kit's gate |
| `decisions-page-refusal` | What should the Decisions page do with a file it cannot read? | Say why on that repository's line, and show the others |

Each is a small fix of its own, not a slice of design progress: the gate step in phobos-modkit (then a pin move here), the page in
D'thorga Companion. Neither waits on `dp-s1`.

**A third gap, found while acting on the answers** [C]: one session claimed `config/decisions.json`, the others
`phobos-rimworld config/decisions.json`, and the board matches a claim by its words, so both were held at once. DP8 relies on
claims, so card `claims-one-name` asked whether the kit should give a repository's file one name whichever way it is written.
**The owner answered yes the same day, as the agent leaned** [O]: `claims take`, run inside a repository, turns a path into the
repository's name and the path, so both spellings meet. A small kit fix of its own, like the two above.

**All three are built (18 Dec 2026)** [C]:

| Card | Built in | What it does now |
| --- | --- | --- |
| `gate-reads-decisions` | phobos-modkit 1.281.0 (13552ab); pinned here in 60559d895 | Every repository's gate adds a "decisions file" and a "picks file" step when it has the file, running the kit's own reader (`decisions check`, `picks check`) and failing with its reason; the commit guard runs them again on what is staged |
| `claims-one-name` | phobos-modkit 1.281.0 (d984006) | `claims take` and `release`, run inside a repository or its submodule, record a path as "phobos-rimworld config/decisions.json"; a bare path claimed before still clashes with it |
| `decisions-page-refusal` | phobos-modkit 1.281.0 (0c0770f), D'thorga Companion 0.196.1 (279c5ef) | `decisions list` and `brief` keep a refused file to its own repository; the Decisions page says why on that repository's line, with Ask a session, and shows every other repository's cards |

Nobody has seen the page's refusal on screen yet: the kit tool was run on a copy of card `ls-collapse` beside this repository and
D'thorga Companion, and the page's unit tests pass.

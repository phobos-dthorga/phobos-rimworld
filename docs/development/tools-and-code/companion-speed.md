# D'thorga Companion's own speed: pages kept in memory, and where else it can be faster (22 Dec 2026)

**Status (1 Jan 2027):** partly built. **Built:** every page's opening timed, pages kept in memory, more answers kept, one look
for changes, the tools ready before they are asked, a quicker start, and opening where you left off with half-written words kept
(sp-s1 to sp-s6 and sp-s8 to sp-s10; D'thorga Companion 0.253.0). **Not built:** two sketches (sp-s7, sp-s11).

This is about **how fast D'thorga Companion itself is**. How fast the *game* runs is Companion's Performance page
(phobos-companion's `docs/performance.md`) and [performance savings](performance-savings.md).

Marks: **[O]** the owner's words or choice, **[C]** read from the code or measured on 22 Dec 2026, **[A]** the agent's proposal or
assumption, for the owner to revise.

## Read this first (gotchas)

- **Companion holds the page rules, the timing of its pages and pages kept in memory from this record, and no figure for a gain is measured yet.** Every
  gain below is the agent's estimate until the owner's own openings, under About, How fast pages open, say otherwise. The findings F1 to F9 are observed.
- **Two speed rounds are already built** [C] (phobos-companion's `docs/design-record.md`, "Speed: kept answers, a queue, reading
  ahead": Companion 0.116.0, 0.157.0, 0.158.0). This record is the third round, and does not repeat them.
- **Keep an answer as low as it can live** [A]: in the tool kit first (sessions, hooks, the gate and the reports server gain too),
  in Companion's host second, in the window last. Pages kept in memory are the window's layer, and the smallest of the three.
- **Every slice is built in phobos-companion or phobos-modkit, not here.** The list lives here because Companion's and the kit's
  other designs do (`dp`, `ho`) [A]. A handoff for one of these slices names the repository it is built in since phobos-modkit 1.312.0
  ([design handoffs, HO10](../archive/design-handoffs.md#ho10-a-slice-built-wholly-in-another-repository-ho-s7)).
- **Kept pages give every Companion page three new rules** (SP3), in force since Companion 0.207.0. A page built before them is written to the old way and reworked:
  the submarine's "Works in stages" page (`sub-yd-s8`) is the first in line, so **the page rules are built before it** [O].

## What the owner asked [O]

22 Dec 2026: "This is a research and record purview, but where can we possibly increase the performance of Companion, maybe by
even caching things? One setting I do want to introduce is one that utilizes more of your system's RAM by keeping the previous page
you were on in memory so if you were to go back to it, it doesn't have to reload everything all over again."

Then, of the first plan: "Have you worked this plan with our other, current, designs and their handoffs in mind?", "Do any of the
other designs and perhaps their handoffs need to be actually changed, added towards, etc.?" and "Anything else that I might've
forgotten? Try and think several generations ahead." The three sections after the findings answer those in turn.

## The owner's choices (22 Dec 2026, by card) [O]

Each card as put, the chosen option first.

**How many pages should Companion keep alive after you leave them?**

- **Chosen: a choice of 0, 1, 3 or 5**, as buttons in Settings, as "Slow readings ahead at once" has. 1 is the page just left; 3 or
  5 covers hopping between a few pages. More pages kept means more RAM.
- Only the previous page: a plain on and off switch.
- Every page you opened: nothing let go until the game changes or the window closes.

**When you come back to a kept page, what should it show?**

- **Chosen: as you left it, then a quiet check.** Scroll place, tabs, filters and typed text as they were, at once. It reads again
  in the background only if something changed since, and buttons that change things wait for that.
- As you left it, until you press Read again: never reads by itself on return.
- As you left it, and always read again.

**How far should this session go?**

- **Chosen: record plus cards.** Nothing is built until the owner says go.
- Record, then build kept pages.
- Record plus a measuring slice.

## What was found [C]

Read in phobos-companion at 0.204.0; paths are in that repository.

| # | Found | Where |
| --- | --- | --- |
| F1 | **Every page is thrown away when you switch.** One chain of `{:else if page === ...}`, about 35 pages. Scroll place, tabs, filters, typed text and every answer are lost, and the page reads again on return | `src/App.svelte`, lines 465 to 575 |
| F2 | **Only 8 readings keep their last answer** (`KEPT`), of 298 host commands and 133 places that run the kit. Every other page waits for a full reading on each visit | `src-tauri/src/kept_answers.rs` |
| F3 | **Every kit run starts a new Python.** Timed on the owner's PC: Python alone 0.13 s; `claims list` 0.32 s; `decisions list` 0.33 s; 0.84 s the first time. So about **0.3 s is the floor for any reading**, times the runs a page makes | `src-tauri/core/src/kit.rs`, `run` |
| F4 | The kit already stays running in three forms: `serve` reports (the Explorer's look), the editors' language server, and the reports server | `src-tauri/core/src/serve.rs`; the kit's `python/phobos_modkit/lsp/` and `mcp.py` |
| F5 | **All pages are loaded at start**: one start file of 1.56 MB of script and 211 KB of styles. The big libraries (charts, diagrams, the globe, the graph, code colours) are already split off | `src/App.svelte`'s imports; `dist/assets` |
| F6 | The manifest is kept in memory, but its key walks every kit file on each ask | `kit.rs`, `kit_fingerprint` |
| F7 | **Nothing records how long a page takes to be ready.** The window times work over 0.4 s, for progress bars only, in its own storage, where nothing else can read it | `src/lib/shell/timing.ts` |
| F8 | What a kept page must handle: 31 components read the live place (`here().focus`), 15 files run timers, 4 listen on the window | `src/lib/navigation/navigation.svelte.ts` |
| F9 | **A kept answer's key holds no kit version**: the file holds a format number, a time and the answer. The kit's pin moves several times a day, so an answer in an older shape is shown at once | `kept_answers.rs`, `keep` and `read` |

Also seen [C]: the Mod list already keeps its draft outside its page (`src/lib/modlist/drafts.svelte.ts`), so that draft survives a
switch today; Companion's gate has no speed or size check; reading ahead does not look at whether a game is running (`lanes.rs`,
`kept_answers.rs`); only a Windows installer is built (`src-tauri/tauri.conf.json`, `nsis`); one page holds a 3D scene
(`src/lib/atlas/globeScene.ts`).

## The design, row by row

| Row | What | Slice |
| --- | --- | --- |
| SP1 | **Measure each page's opening** [A]. For every page opened: kit runs made, time waiting a turn, time in the kit, the answer's size, time to draw, and the window's memory after. One table that ranks every other slice by the owner's real figures. **Kept as Phobos Scope captures** [O], so a Rust writer in phobos-scope comes first (`sp-s1.1`). The reading watchdog (Companion 0.205.0) keeps how long each kind of reading usually takes, in memory, for its time limit only: SP1 becomes that figure's source, never a second one beside it | `sp-s1` |
| SP2 | **A trend across versions** [A], so a version that made a page slower shows as one. The owner, 28 Nov 2026: "more and more sluggish with each newer version" [O] | `sp-s1` |
| SP3 | **The page rules** [A], which every page follows once kept pages exist: (1) **its place holds still while it is hidden**; (2) **it is asleep while hidden**; (3) **it is never let go while it holds unsaved work or a running job**. [In full](#sp3-the-page-rules) | `sp-s2.1` |
| SP4 | **The setting, Pages kept in memory** [O]: 0, 1, 3 or 5. [In full](#sp4-pages-kept-in-memory) | `sp-s2.2` |
| SP5 | **One "has anything changed" look** [A]: the Mods page's quick look (last commit, changed files, folder times) made general, and widened to Companion's own folders (the handoff queue, the claims file, each repository's `config/decisions.json`, screen notes), since sessions change those while Companion is open. The quiet check uses it, and any page can skip a reading when nothing moved | `sp-s4` |
| SP6 | **More answers kept, low** [A]: in the kit where its inputs can be fingerprinted; in the host's memory for a run; on disk for the slow ones. **Changed 23 Dec 2026: only the host's answers are held to the kit that made them, never the kit's own** ([why](#two-things-this-plan-changes)). Planned as SP14 to SP19 | `sp-s3` |
| SP14 | **The test list reads only what the game wrote since** [A] | `sp-s3.1` |
| SP15 | **The code graph reads only the files that changed** [A] | `sp-s3.2` |
| SP16 | **The settings an install would change are kept by the files that decide them** [A] | `sp-s3.3` |
| SP17 | **Code guards read only the files that changed, and walk the folders once** [A] | `sp-s3.4` |
| SP18 | **The host's part** [A]: more pages show their last answer at once, held to the kit that made it; the same question is never run twice; an unchanged one is answered from memory | `sp-s3.5` |
| SP19 | **The game stops noting what it has shown often enough** [O], in D'thorga Framework | `sp-s3.6` |
| SP7 | **The kit, ready before it is asked** [A]. **Changed 23 Dec 2026**: it was a pool of workers that stay up, on one of the kit's three forms (F4). Timed, that saves about 0.1 to 0.2 s of a small reading and brings a danger of wrong answers, so the owner chose runs begun beforehand and used once [O]. [In full](#sp7-the-kit-ready-before-it-is-asked-planned-23-dec-2026), as SP20 to SP26 | `sp-s5` |
| SP8 | **The start** [A]. **Changed 23 Dec 2026**: it was pages' scripts loaded when first opened, and the manifest's key checked less often (F6). Timed, both are small, and the start waits 1.0 to 3.4 s for the manifest itself. [In full](#sp8-the-start-planned-23-dec-2026), as SP27 to SP30 | `sp-s6` |
| SP9 | **Long lists** [A]: rows drawn only when in view, on pages SP1 shows slow to draw rather than slow to read | `sp-s7`, a sketch |
| SP10 | **A budget in Companion's gate** [A]: the start file's size, and page-ready time on fixtures. **It warns first, and refuses a commit once the figures are steady** [O] | `sp-s8`, **built** (0.253.0): the size of what every start reads is refused over its budget at once, since it is the same on every machine; how soon a page is ready only warns |
| SP11 | **Reopen where you were** [A]: the place and each page's draft kept on disk, so a close or a power cut loses nothing. The next generation of the owner's own wish. **Yes, after kept pages, with a setting** [O]. **Closing to the clock area** ([Companion Squared](companion-squared.md), sq-s3) lets the pages go though the program stays, so it is a close to this as well [In full](#sp11-open-where-you-left-off-as-built-companion-02480), as SP31 to SP34 | `sp-s9` |
| SP12 | **Quiet while playing** [A]: while a game runs, reading ahead and quiet checks slow down: **one reading at a time and longer pauses, as a setting that starts on** [O] | `sp-s10`, **built** (0.253.0): one reading ahead at a time with 15 seconds' rest, and looks by the clock a third as often; the setting starts on |
| SP13 | **Let go early when memory runs short** [A]: pages hold very different amounts (a 3D globe against a list), so the count is a ceiling, not a promise. The status bar's own reading of Companion's memory (`src-tauri/core/src/activity.rs` [C]) lets kept pages go before the PC is short | `sp-s2.2` |

**Estimated gains [A], none measured:** SP4, going back is instant. SP7, about 0.1 to 0.2 s off a small kit run (timed 23 Dec 2026; this
said 0.3 s, and the largest gain in the structure, which it is not). SP8, 1.0 to 3.4 s off each start, by
keeping the manifest (timed 23 Dec 2026).

### SP1 and SP2, as built (Companion 0.208.0)

Slice `sp-s1.2`, 22 Dec 2026, with kit 1.311.0. How it works is phobos-companion's `docs/architecture.md` ("A page's opening, timed")
and `docs/design-record.md`; this is what the other slices need to know.

- **Read the figures** on About, **How fast pages open**: pages ranked by the time the owner has waited for them, one version against
  another, and one page version by version.
- **One Phobos Scope capture for each opening**, by Scope's recorder, in `companion-speed` under the setting **Timings of the
  Companion's own pages** (`companionSpeedPath`; the tools' cache unless set). Each version's middle figures are kept in
  `page-speed.json`, in Companion's records.
- **`page_times::usual` is the one source of how long a reading usually takes**, for the reading watchdog too.
- **For `sp-s2.2`: what a kept page costs in memory** is the page's window memory above the lightest page's. That is the whole window's
  working memory, so earlier pages are in it: trust it over many openings, never one.
- **For `sp-s5.2`: a ready run's answers must be told to `page_times`** (`run`, `wait`, `answered`), as `kit::run_with_input` does, or
  a page looks as if it asked nothing.
- **For `sp-s6`: the program's start is a row of its own**, never mixed with a page's usual opening.
- **For `sp-s8`: the figures for its budget** can come from the same captures.
- **Agent choices [A]:** the middle opening and not the average; a change said only from three openings in both versions; a game
  changed on a page is kept but not counted; an opening while the window was hidden is not timed; no switch to turn it off.

### SP3. The page rules

1. **A place that holds still.** A page reads its place (the tab, the thing chosen) from its own page context, which stops moving
   while the page is hidden. Until 0.207.0, 31 components read the window's live place (F8), so a hidden page would follow the page in front.
   A code guard keeps new readers of the live place out of pages.
2. **Asleep while hidden.** The same context says whether the page is shown. While it is not: timers, polls and window listeners
   stop, its shortcuts are let go, charts do not redraw, and heavy graphics (the globe) are given up and drawn again on return. Its waiting bar sleeps too: the bar that names a
   reading in the way and offers Stop it (Companion 0.205.0) shows only on the page in front.
3. **Never let go while it holds something.** A page says when it holds unsaved work or a running job (a build, a recording, a
   picture being made). Such a page is not counted against the setting, and it **stays listening to its own job** while hidden.

What else looks at "the page" and must look only at the one shown [C, each is a place in the code]: Go to anything's gathering
(`src/lib/navigation/gather.svelte.ts`), screen notes' picture, and the window checks, which find things by their words and would
find a hidden twin. A change of language lets every kept page go. **Back and Forward:** one kept page per page and game; going
back to an older place on it changes that page's choice in place, and it is never kept twice.

**Plugins' pages** are **not kept at first** [O]: let go on leaving, as now, until plugins are told "shown" and "hidden" and it is
seen to work. phobos-companion's `docs/plugin-authors.md` says so.

#### As built (Companion 0.207.0)

- **`thisPage()`** gives a page its place, its sleep and its hold (`src/lib/shell/thisPage.svelte.ts` in phobos-companion), and
  **`PageFrame.svelte` takes a hidden page out of the document** [A]. So Go to anything, screen notes' picture, keys, screen readers
  and the window checks cannot meet it, and none of them had to change.
- **The program keeps no page yet.** One frame, always shown, goes round the page in front.
- **What the owner chose to end on leaving a page still ends** [A]: Chat's agent, Explorer's snapshot, Memory's key in the game.
  Whether Explorer's snapshot should last while its page is kept is for `sp-s2.2` to settle with the owner.
- **The gate holds it**: four code guards, and a check that keeps every page alive at once and looks for anything a hidden one runs.
- **Left for `sp-s2.2`**: the scroll of the whole page (boxes inside a page keep theirs), Back and Forward over kept pages, letting a
  kept page go when the language or the game changes, and SP11's words of what a page let go still held.

**Where the rules are written for sessions:** once, in phobos-companion's `AGENTS.md`, in the commit that builds `sp-s2.1`. Every
handoff that touches Companion already tells its session to read that file [C, `design-progress handoff`, part 4]. Pages still to
come that it will reach: the submarine's "Works in stages" (`sub-yd-s8`, [YD31b](../archive/strategic-submarine-yard.md)), the living
economy's "what if" page, the wars' look, the client states' look first, and the game runs' page.

### SP4. Pages kept in memory

- **The setting** [O]: Settings, beside Reading ahead, **Pages kept in memory**: **0**, **1**, **3**, **5**, as buttons. The host
  keeps the choice (as `reading-ahead.json` is kept). Its panel says what a kept page costs in RAM, from SP1. It starts
  at **1** [O].
- **How** [A]: the page in front and up to that many left pages stay drawn, the left ones hidden and inert. The least recently used
  is let go first. A kept page is one page for one game, and **changing game lets every kept page go** [O].
- **The pages that hold the running game** (Memory, Performance, Explorer) **are kept, but asleep** [O]: they stop redrawing while
  hidden and catch up on return, while the host's watch or recording carries on.
- **On return** [O]: as left, at once. The quiet check (SP5) reads again only if something changed, and buttons that change things
  stay locked until it lands, by the lock kept answers already use [C].
- **Let go at once when** [A]: the setting goes down, the games list is read again, the manifest changes (SP6), the language
  changes, memory runs short (SP13), or the page failed.
- **Later, on the same rules, not designed here** [A]: two pages side by side; a page in a window of its own.

### SP4, SP5 and SP13, as built (Companion 0.210.0)

Slices `sp-s2.2` and `sp-s4`, 22 Dec 2026. How it works is phobos-companion's `docs/architecture.md`, "Pages kept in memory"; its rule
for pages is the fourth page rule in that repository's `AGENTS.md`.

- **One look, five parts**: the shown game's repositories, every listed repository, the installed mods' folders, the game's own files,
  and Companion's own folder. A page names the parts it reads, so it is not read again for what it never shows. The Mods page's quick
  look is now this one.
- **What cannot be told counts as changed.** The look cannot see a program start or stop, or anything online.
- **On return** the page takes no press until its look is in. If something changed it reads again with the old answer still shown, and
  its change buttons wait. **Seven pages are made afresh instead** [A], having no quiet way to read again: Home, Code map, Saves,
  Search, Publish, Mod list and Safe copies. **Five come back unchecked** [A]: Guide, Chat, Explorer, Performance and Memory.
- **A page holding unsaved work is told that something changed, and is not read again** [A].
- **Going to a kept page by its name returns to where it was left** [A]; pressing the name again goes to its start.
- **Let go** as SP4 and SP13 say, under 10% free memory [O]. A move of the kit's pin alone lets nothing go: it shows as a change in its
  repository, and SP6's keys (`sp-s3`) are where an old kit's answers are to be caught.
- **For `sp-s6` and `sp-s9`:** which pages stay is `src/lib/shell/keep.ts` alone.
- **For `sp-s10`:** the look runs once as a page opens and once on each return, never by a clock; free memory is asked for every 5
  seconds, from the reading the status bar already takes.

### SP6. More answers kept (planned 23 Dec 2026)

**Built: all but `sp-s3.5`** ([as built](#sp14-to-sp17-and-sp19-as-built)). This is its plan; the owner gave it the go on 23 Dec 2026. Everything marked [C] was read or timed on 23 Dec 2026.

**The answer first:** the slow pages are slow because of **four pieces of work in the kit**, each of which reads everything again when
a little has changed. Keeping whole answers would not help them: what they depend on changes many times an hour while sessions work
and the game runs. So the kit keeps **the pieces an answer is made of**, only `sp-s3.5` is in
Companion, and `sp-s3.6` makes the game write less.

#### What was timed [C]

On the owner's PC, on phobos-rimworld, with other sessions working and no game running, so other days will differ. Each was run at
least twice, and the times are those of runs beside two others, as Companion's queue runs them.

| Reading | Time | Where it goes |
| --- | --- | --- |
| `claims list`, `decisions list`, `picks list` | 0.2 to 0.3 s | Nothing to keep: `sp-s5` takes about half of what is left |
| `design-progress list`, `changes list` | 1.0 s, 1.2 s | Already keep their git answers |
| `design-progress plan`, `words list` | 2.6 s, 4.5 s | Not looked into |
| `test-pass report` (Tests) | 34 to 42 s | The game's seen-in-play log: **256 MB, 996,569 notes**, read and judged whole every time. The saves' notes, kept since 1.147.1, are quick |
| `test-pass code` (Tests) | 31 to 33 s | The code graph: 21 s reading every file again after any one changed, 14 s of it C# |
| `installs status` (Mods) | 16 to 36 s | 26 s of the 36 in the repository's settings command, asked for each installed commit |
| `code guards` (Code health) | 14 to 20 s | Nothing is kept; half of it is walking the folders once for each guard's patterns |

**The one opening of the Mods page timed so far took 54 s** (Companion 0.210.0, the owner's own): `installs status` 32.6 s, after 14.4 s
waiting for its turn. **`rimworld-textures status` ran twice, 8.9 s and 8.6 s**, and `installs status` was asked for again 4 s after the
page opened. What asked again is not found yet.

#### Two things this plan changes

1. **The kit's own kept answers never carry its version** [C]. SP6 said every key would. The kit did that until 1.279.0
   (17 Dec 2026): Companion's kit and a repository's pinned one share one cache, and each threw away the other's answers. Since then
   each kind of answer carries **its own way's number**, raised only when that answer is worked out differently
   (`remembered.py`). SP14 to SP17 follow it. F9 is a fault of Companion's host alone, and SP18 mends it there.
2. **Pieces, not whole answers** [A]. `installs status` already keeps its settings answer by the whole working tree, and it was
   asked again on every run timed: with several sessions at work the tree is never the same twice.

#### SP14. The test list reads only what the game wrote since (`sp-s3.1`)

- The game only ever adds lines to its log, so the kit keeps **how far it has read**, a digest of the log's first and last
  read parts, and what each part of each row came to. Next time it reads from there on. A log that is shorter, or
  whose read part differs, is read whole again.
- What is kept is **the tally, not the notes**: per part, how many notes count, are off or are stale, the days, saves and things
  they were seen on, the first and last, and the few last ones the report shows. So it stays small.
- **The tally is kept for each version of the mod** [A], with the time and version of the newest note that was off. So a row whose
  version changes is judged again without reading the log, and the later work on accepting tests by itself can tell a fault long mended
  from one that came after the row was accepted.
- A part's tally depends on **its own words in `config/test-evidence.json`**. Changing one row's words reads the log again for that
  row; the others stand. Order rules keep the notes they name: 1,123 of the 996,569 [C].
- **Three keys are 76% of all notes** [C]: `radio.machine-noise`, `framework.standby.idle` and `framework.standby.woke`. The owner
  chose both to read only the new lines and to write fewer [O]: SP19.
- **Proof it is right:** the report from kept tallies and the report with nothing kept are the same, word for word, over a log cut
  at many places, a line half written, a rule changed and a log replaced.

#### SP15. The code graph reads only the files that changed (`sp-s3.2`)

- What one file gives (its declarations, and the names it uses) is kept by the file's path, size and time, and the reader's
  own way's number. Joining them into the graph is done afresh each time, since one file's change can move another's links.
- It serves more than Tests: How it connects, the Code map, Changes' code and the editors all open the same graph.
- **C# first** (14 s of 21). The other readers follow only if their time is still worth it.
- **Watch the size**: the graph's cache is 326 MB today [C], and the kit's whole cache is on a drive with little room. What is kept
  for a file goes when the file does.
- **Proof:** the graph from kept files equals the graph read whole, on two games' repositories.

#### SP16. The settings an install would change (`sp-s3.3`)

- The repository's `config/installs.json` may name **the files its settings command reads** (`settingsInputs`, patterns). The kept
  answer then depends on those files alone, so a commit to a record, a picture or a Def no longer asks again. A repository that names
  none keeps today's rule.
- The command itself (phobos-rimworld's `scripts/mod-settings.py`) reads **every** mod's settings window for its labels, 27 s of a
  40 s run [C], when only the changed settings need one. It reads only the mods with a change, and keeps each mod's labels by
  that mod's own files.
- **Proof:** the same changes and labels as before, over several installed commits, with and without uncommitted edits.

#### SP17. Code guards (`sp-s3.4`)

- The folders are walked **once** for all guards, leaving out build folders before going into them. That alone is about half the
  time, with nothing kept.
- What a guard finds in a file is kept by the file's size and time and the guard's own words. Exceptions are judged
  afresh, so a stale one still shows.
- **The gate gains too**: its "code guards" step runs the same check. The gate never trusts a kept answer when run `--fresh`.
- **Proof:** the same findings as a run with nothing kept, after a file is changed, added, moved and removed.

#### SP18. The host's part (`sp-s3.5`), after the kit's pieces and its pin

- **Look again is to be made a forced reading** (23 Dec 2026; [seven things](../archive/companion-seven-things.md), CG1 to CG5, slice `cg-s1`): the
  top bar's button reads the page in front past a kept answer and past a reading already running, and SP5's look gains a "workshop" part.

- **Held to the kit that made it** (F9): a kept answer is stored with the kit's fingerprint. One from an older kit
  is **still shown, unless that answer's layout changed** [O]: each reading has a layout number, raised when its layout changes. A test
  holds each reading's shape to its number, so a change without a raise is refused [A].
- **More pages show their last answer at once**, by the lock kept answers already use. **Every
  page that usually takes over a second** [O], by the owner's own timings (`page_times::usual`).
- **The same question is never run twice**: a page's reading joins the same one already running or waiting for a page. Today it
  joins only one read ahead (`lanes.rs`, `Readings::page` [C]). **A reading asked after a press that changed something never joins one
  begun before it.** What asks twice on the Mods page is found first.
- **An unchanged question is answered from memory**: an answer kept for this run, with the look (`changed.rs`, SP5) taken before it was
  read. The page made afresh asks the look, and the kit is not run when it is the same. Only for readings whose parts the look
  can see: **never one that says whether a program runs, or that goes online**. **Read again** always reads.
- **A ceiling** on the memory these answers hold, let go oldest first, and all of them when memory runs short (SP13).

#### SP19. The game stops noting what it has shown often enough (`sp-s3.6`)

- **Today** [C] a note is written once a session for each key, case and thing (`SeenInPlay.Wants`). With hundreds of machines, each is
  noted again in every session: that is the 76%.
- **A key may be named as one that needs only a sample** [A]: each session then notes the first **ten** things of each case, and no
  more. The three keys above are named first; ten is an authored value.
- **What a verdict needs is kept**: every session still writes, so the days, the saves, the versions and several things are all there.
  Only the true number of things is lost, for those keys.
- **Never named**: a key whose rows expect figures, or that an order rule reads. A fault must not be the note that was skipped, and a
  missing first note would look like one out of order. `tests/test_test_evidence.py` holds this: a key that gains expected figures
  later is refused until its name is taken off the list.
- **The 256 MB already written stay as they are**, since the owner chose to keep it all. SP14 is what makes them quick.
- No setting of ours is added: the notes are behind the Framework's own testing setting, off by default.

#### Order, and what else touches it

`sp-s3.1`, `sp-s3.2`, `sp-s3.3` and `sp-s3.4` share no file and may run side by side; each stands alone and gains the gate, the sessions
and the reports server as well as Companion. `sp-s3.6` is phobos-rimworld's
alone and may go at any time. `sp-s3.5` comes last, with the new pin. By time saved for the owner: `sp-s3.1`, then
`sp-s3.3`, `sp-s3.2`, `sp-s3.4`.

| Beside | What it means |
| --- | --- |
| `sp-s5` (the kit, ready before it is asked) | Saves the start of each run, 0.1 to 0.2 s of a small reading and nothing much of these four. **`sp-s3` first** is the bigger gain [A]. A worker that stays up must ask the kept answers each time, never hold its own copy |
| `sp-s8` (the budget) | These four readings are its first figures |
| Checking and accepting tests by itself | The owner's own words with the answer on the log [O], **taken up by a session of its own**, not here. It would read the tallies SP14 keeps, so what it needs from them is agreed before `sp-s3.1` is built |
| Clean up | The kit's cache is already listed there. Nothing kept here is a record: deleting it only makes the next reading slow |

| The four questions | Answer |
| --- | --- |
| What does it let the person do? | Open Tests, Mods and Code health and have today's answer in moments |
| What does it stop them doing? | Nothing new; change buttons still wait for the fresh answer |
| How does it change the way they work? | Reading again after a session's commit stops being a wait worth avoiding |
| What outside it notices? | The gate and every session's own commands are quicker; the kit's cache grows a little |

**Risk: medium (agent's grade)**, higher than kept pages: a kept piece that misses something it depends on gives **a wrong answer that
looks right**. So each piece has its proof above as a test, and each command can still be run with nothing kept.

**What a next game needs:** nothing for SP14, SP17 and SP18. SP15 is per language, not per game. For SP16, one line in its
`config/installs.json`.

**Agent choices, owner to revise [A]:** the four pieces and their order; tallies rather than notes; ten things a session, and which keys; `settingsInputs` as a repository's
own line; no gain promised as a figure until each piece is timed as built.

### SP7. The kit, ready before it is asked (planned 23 Dec 2026)

**Built the same day** ([as built](#sp20-to-sp26-as-built)); this is the plan it was built from. Its card, `sp-ready-form`, is answered ([below](#one-more-for-sp-s5-answered-23-dec-2026-o)). Everything marked [C] was read or timed on 23 Dec 2026.

**The answer first:** a kit worker that stays up would save **about 0.1 to 0.2 s of each small reading, not the 0.3 s this record gave**, and
nothing worth seeing of a slow page. Nearly all of that can be had more safely by **a run begun beforehand and used once** (a *ready run*):
Python started and the kit's opening read, waiting for its question. It answers one, as any run does, and ends. The owner chose it [O].

#### What was timed for it [C]

The installed kit and its own Python, with RimWorld and other sessions running, so other days will differ. Middle figures of 3 to 5 runs; the
staying worker's are its later answers, after its first.

| Reading | A run as now | Begun beforehand, used once | A worker that stays up |
| --- | --- | --- | --- |
| `claims list` | 0.25 s | 0.06 s | under 0.01 s |
| `decisions list` | 0.24 s | 0.06 s | 0.01 s |
| `settings list` | 0.48 s | 0.24 s | 0.02 s |
| `manifest` | 1.4 s | 0.83 s | 0.08 s |
| `design-progress list` | 0.8 s | not timed | 0.7 s |

- **Python itself starts in 0.03 s.** The rest is reading the kit's own code.
- **In an earlier look the same day the small ones took 0.12 to 0.16 s**, so what a ready run saves of them is 0.1 to 0.2 s.
- **Where it shows:** pages of one small reading (Decisions and Picks open in 0.2 to 0.3 s by the owner's own captures) and Home, which makes 13 runs.
  **Where it does not:** the Mod list, 17 s, is all work.
- **The kit is compiled again in every run for each file whose compiled form is missing.** Companion tells Python to write none
  (`PYTHONDONTWRITEBYTECODE`, `kit.rs`). The installed kit had 79 for its 247 files. With none, `manifest` took 2.4 s against 1.4 s and
  `settings list` 0.78 s against 0.48 s; the smallest readings showed no difference. SP25 mends this.

#### Why once, and not again and again

| | Begun beforehand, used once | A worker that stays up |
| --- | --- | --- |
| Something left over from the last question | Cannot happen: it has had none | Must be kept out for ever, in every module still to be written. Three such stores exist today (two in `games/rimworld/mod_list.py`, one in `safe_copies.py`) [C] |
| The kit's programs that take the worker's own input or output | As now | 23 of the kit's 36 direct starts name no input of their own, so a program they start could eat the next question; 6 write to the kit's own output [C] |
| Ending one that is stuck, Stop it, closing | The same code as now: a process for each reading | A second way for each |
| Memory | Goes back after each answer | Grew from 12 to 43 MB over nine kinds of reading [C]; needs recycling |
| What is saved | Most of the start | All of the start, and what each command reads of the kit |

A wrong answer that looks right is the worst thing this could bring, for a tenth of a second more.

**It is not a fourth serving form**, which SP7 ruled out: it answers no protocol. It is the ordinary command line, told its words late. The three
forms there are do not fit: `serve` reports hold one thing for one page, and the editors' and the reports server each start a run of
their own for a report or answer other questions [C].

#### The rows

| Row | What | Piece |
| --- | --- | --- |
| SP20 | **The kit's part: a run that waits for its words** [A]. The kit's entry (`__main__.py`) started with a switch reads its opening and what every report uses, then waits for one line, a JSON list of the words an ordinary run is given. It closes its input, runs them by the same `main`, prints the same answer and ends with the same code. Its input ending first ends it, so none outlives Companion. A switch and not a command: it is no report, so the manifest does not list it | `sp-s5.1` |
| SP21 | **Who is given one** [A]: only a run the manifest says reads (`only_reads`, as now), with no input of its own and not a plugin's. What writes, builds or is the owner's to press always starts afresh. The manifest itself is always an ordinary run | `sp-s5.2` |
| SP22 | **Three ready** [O], as many as the slow readings' turns. Begun once the first page is ready, so they never join the start's rush (the `sp-s6` session's point: its SP27 has the manifest in almost at once); one taken is replaced at once. When none is ready, an ordinary run starts and nobody waits. **All are ended** when Companion closes and **before an update installs** (Windows will not write over a Python that is running, and the installer would ask the person about it), when games' own tools come or go, and when memory runs short (SP13). One older than an hour is replaced. About 12 MB each [C] | `sp-s5.2` |
| SP23 | **Never an old kit** [A]. Companion notes the kit's key (`kit_fingerprint`) before it begins a ready run, and looks again before giving it its words: if the key moved, the run is ended unasked and an ordinary one starts. The look takes about 1.4 ms (timed by the `sp-s6` session, 23 Dec 2026) [C], so it is made every time | `sp-s5.2` |
| SP24 | **When one fails** [A]: gone before it was given its words, an ordinary run is started. Any other failure is the reading's own and is said as now, never tried twice. The watchdog, Stop it, the turn, progress and `page_times` follow it as they follow any run, timed from when it was given its words | `sp-s5.2` |
| SP25 | **The kit's compiled files are kept** [O], in a folder of Companion's own and never in the kit's: `-X pycache_prefix`, which the installed Python was seen to honour [C]. The kit lets itself write there, while what it starts still writes none, so no repository gains any. The folder is left out of records and named on Clean up. It helps every run, a press too, and the first start after an update most | both |
| SP26 | **Proof and figures** [A]. A test asks a set of reports both ways and holds the answers to be the same; others change the kit while a run waits, close its input early and start a program inside a reading. Each opening's capture counts the ready runs it used, so About's own figures show the gain | both |

#### Beside the other slices

- **`sp-s6` owns the kit's key and the manifest** (agreed between the two sessions, 23 Dec 2026): this slice asks the key as it finds it, and never
  has a ready run answer the manifest. SP25 helps its start-up too, so whichever is
  built first carries SP25. Both change `kit.rs`: one after the other, never side by side.
- **`sp-s10`** (quiet while playing): a ready run waiting does no work, and no more runs are started than now.
- **`mcp serve`** starts a run for each report, as Companion does, and could use the same switch later. Not planned here.
- **Built in order**: the kit's piece, the new pin, then Companion's.

| The four questions | Answer |
| --- | --- |
| What does it let the person do? | Open the small pages a little sooner, and see Home fill sooner |
| What does it stop them doing? | Nothing |
| How does it change the way they work? | Hardly at all: this is a small gain, said plainly |
| What outside it notices? | Three more small Python processes in Task Manager; Clean up lists one more folder |

**Risk: low (agent's grade)** for a run used once: each answer comes from a fresh process. For a worker that stays up it would be medium.

**What a next game needs:** nothing.

**Agent choices, owner to revise [A]:** no setting for it; an hour; compiled files kept by
Companion and not shipped in the installer.

#### SP20 to SP26, as built

phobos-modkit 1.318.0 (`ready.py`) and D'thorga Companion 0.215.0 (`src-tauri/core/src/ready.rs`), 23 Dec 2026. How it works is in each
repository's `docs/architecture.md`.

Timed again with the installer's own Python and a kit with no compiled files beside it, middle figures of four runs each on the owner's
PC, other work running [C]. The plan's figures above were another hour's, so compare along a row, not between the tables:

| Reading | As before | Compiled files kept | Begun beforehand too |
| --- | --- | --- | --- |
| `claims list` | 0.13 s | 0.12 s | 0.02 s |
| `decisions list` | 0.15 s | 0.11 s | 0.03 s |
| `settings list` | 0.39 s | 0.26 s | 0.16 s |
| `manifest`, never begun beforehand | 1.40 s | 0.69 s | |

**These are the kit's runs, not pages.** What pages gain shows on About, How fast pages open, against 0.214.0, once the owner has opened some.

- **The variable that stops compiled files is obeyed by the installed Python** though it ignores the environment otherwise [C]. So the kit
  allows its own again, only when it was given a folder by `-X`; the variable still holds for what it starts.

**What differs from the plan [A]:**

- **The program's environment is in a run's key**, beside the kit's files and the games' tools: Companion's Setup page reads the PATH
  afresh after a program was installed, and a run begun before would not have found it.
- **The compiled files are in the tools' cache** (`companion-compiled/<version>`), not in Companion's data folder: that is where the owner
  put what can be made again, so the records need no exception and Clean up lists it already. By Companion's version, since Python tells
  a changed file only by its size and time.
- **Three gone in a row, before they had their words, stop new ones for ten minutes.**
- **The count of ready runs is in each capture** (`kit.ready`), with no column of its own on About.

**For `sp-s6`:** SP25 is carried here, so the manifest already takes about half as long where compiled files were missing. `kit.rs` is free.

### SP8. The start (planned 23 Dec 2026)

**Built 31 Dec 2026** in D'thorga Companion 0.246.0 (the owner's go that day). Two things came out otherwise than planned:

- **One copy of the list is shared** (SP27). Copying the whole of it for an ask took 8 to 11 ms, and 5 ms to let go of; reading it from the file takes 13 ms, once.
- **The panel has a lane of its own** (SP29), behind the page and before readings ahead, in place of the front of the reading-ahead lane.

Its two cards are answered ([the answers](#two-more-for-sp-s6-answered-23-dec-2026-o)). Everything marked [C] was
read or timed on 23 Dec 2026.

**The answer first:** both things SP8 named turn out to be small. **The start waits for something else: one kit run, the manifest, made alone
each time the program opens.** It took 1.0 to 3.4 s in the owner's seven timed starts, and every other kit run waited behind it. Keeping
that answer between starts removes nearly all of it. So the plan is now three pieces, and the page scripts stay as they are for now [O].

#### What was timed for it [C]

| What | Time | From |
| --- | --- | --- |
| **The manifest, first and alone** | **1.2, 1.0, 3.0, 2.2, 1.9, 1.1 and 3.4 s** | The owner's seven captured starts, 0.208.0 to 0.213.0 |
| The window's scripts read and Home's frame drawn | About 0.15 s, of which 0.04 s is running script | The built window in Edge, without the program behind it, on the owner's PC with RimWorld running |
| The same with the processor slowed four times | 0.8 to 1.0 s, of which 0.3 s is running script | As above |
| The manifest's key (F6), one look | About 1.4 ms, for 258 files in 18 folders | The same walk written in Python, on the installed kit |
| Readings by the Follow along panel, in the longest of the 0.213.0 starts | Three together, 39 to 44 s | The owner's capture |

- **Home uses 547 KB of the start file's 1.61 MB** of script. The rest belongs to pages not opened, or to parts of Home not reached here.
- **WebView2 does keep compiled script**: 35 MB of it in the program's own folder. This was an assumption until now.
- **What no capture holds**: a start is timed from when the window chooses its first page. What comes before (the program itself, WebView2, the
  scripts) is in no figure, so the 0.15 s above is a stand-in for it and not the program's own.

#### SP27. The manifest kept between starts (`sp-s6.1`)

- **Today** [C]: `whole_manifest` (`kit.rs`) keeps it in memory only, so each start asks the kit. `only_reads` needs it before any run may
  begin, so all of them wait.
- **Kept in one file** in Companion's data folder, written whole as its other files are, about 1 MB. It is **used only when its key matches**: the
  kit's files (`kit_fingerprint`), the files of the games' own tools in use, the Python, and Companion's version. Anything else, a file
  that will not read included, asks the kit as now.
- **What it says cannot go stale under that key** [C]: two manifests made with different folders in the environment were the same throughout, and
  it holds no path and no date.
- **Plugins are still looked at each time**, after it is read: one switched off is refused at once, as now. The file never holds a plugin's commands.
- **It decides which presses are allowed, so it is held strictly**: the kit's own words, never edited, and nothing else reads the file. Someone who
  could change it could change the kit beside it, so it opens no new way in.
- **Read from memory it is copied whole for every ask**, about 1 MB, at some hundred places in the code [C]. What that costs is not timed. The piece
  times it first, and shares one copy if it is over a millisecond.
- **The key is checked every time, as now.** SP8 would have checked it every few seconds, to save 1.4 ms at the price of a few seconds with an old
  kit's list. **Dropped** [A].
- **Proof:** a start with the file makes no `manifest` run; a changed, added or removed kit file, other tools, another Python or version, and a
  damaged file each make one; the answer from the file and the kit's own are the same.

#### SP28. The whole start timed (`sp-s6.2`)

- **Two more gauges in the start's capture** [A]: from the program's beginning until its window's scripts began, and from there until the first page
  was chosen. About's row for the start then says how long until there was a window, apart from how long until its answers were in.
- They travel in a message the window already sends, so measuring costs nothing new.
- **It settles SP30 with real figures**, from the owner's PC and anyone else's.

#### SP29. The Follow along panel asks behind the page (`sp-s6.3`)

- **`sp-s6` is built after `cg-s1` and `cg-s3`** (23 Dec 2026; [seven things](../archive/companion-seven-things.md), CG7): they have the owner's
  go and change the same files (`lib.rs`, `lanes.rs`, `FollowAlong.svelte`). `cg-s3` is the panel's height and scrolling; this is its turn to read.

- The panel's three questions hold all three turns for slow readings, so a page opened just after the start waits for them
  ([what held Changes up](#what-held-changes-up-just-after-the-start-looked-at-23-dec-2026-nothing-changed)).
- **They ask in the lane for readings ahead, at its front** [A]: never before a page, and before the start's own readings ahead, so the panel is not
  left until last.
- **They are not held to the Reading ahead setting** [A]: the panel is on screen, so it is not reading ahead. The host needs a word of its own for
  this, as it refuses a reading ahead while the setting is off.
- **They no longer count in a page's opening**, so About stops blaming Home for them. Versions before and after are not alike in this, and About says so.
- **The page goes first** [O].

#### SP30. Pages' scripts loaded when first opened (`sp-s11`, a sketch)

- **Not now** [O], so it left `sp-s6` (it was `sp-s6.4`): the most it could save on the owner's PC is a part of 0.04 s of script and of the reading of 1 MB,
  and every page would gain a way to fail and a moment of nothing on its first opening.
- **What would change that**: SP28 showing the scripts take over half a second on somebody's PC. A PC four times slower comes near it.
- **If it is built**: each page's script loaded on its first opening, the rest one by one once Home is ready and nothing is being asked, and
  a failure said on the page with Try again. The dialogs and the panel stay in the start file.
- `sp-s8`'s budget watches the start file's size either way: it grew from 1.56 to 1.61 MB in a day [C].

#### Order, and what else touches it

`sp-s6.1` first: it is the gain. `sp-s6.2` may go beside it. `sp-s6.3` stands alone.

| Beside | What it means |
| --- | --- |
| `sp-s5` (the kit, ready before it is asked) | Both change `kit.rs`: **`sp-s5` is built** (23 Dec 2026), so `kit.rs` is free. SP25 makes the manifest quicker when it must be asked. SP22's ready runs begin once the first page is ready, so they never join the start's rush, and SP23 asks the same key before each question |
| `sp-s8` (the budget) | Gains the window's own start as a figure |
| `sp-s9` (reopen where you were) | Would open a page other than Home at the start: SP30, if built, then loads that page's script first |
| `sp-s10` (quiet while playing) | Slows the lane SP29 moves the panel to, so the panel is slower while a game runs |

| The four questions | Answer |
| --- | --- |
| What does it let the person do? | See Home fill 1 to 3 s sooner, and open a page just after the start without waiting for the panel |
| What does it stop them doing? | Nothing |
| How does it change the way they work? | Closing and opening Companion costs less |
| What outside it notices? | One more file in Companion's folder; one fewer Python at each start |

**Risk: low (agent's grade).** The one danger is an old list of commands allowing a press it should not, which the key covers.

**What a next game needs:** nothing.

**Agent choices, owner to revise [A]:** the pieces and their order; the key checked every time; the panel at the front of the readings ahead;
half a second as the mark for SP30.

### SP11. Open where you left off, as built (Companion 0.248.0)

**The owner's cards of 31 Dec 2026 [O]:**

| Asked | Chosen | Not chosen |
| --- | --- | --- |
| What is kept | **Words and unsaved edits** | Words only (a rearranged list or a theme is lost); short words only (nothing with a Save of its own) |
| After a power cut or a crash | **Where you were**, with a button to Home for its check | Home, with a way back, after a sudden end only |
| How it tells you | **A line until Got it** | A mark in the page list, all the time; both |
| How long | **Until you decide** | 30 days, said beforehand |

| # | What it is |
| --- | --- |
| SP31 | **The place** [O]: the page, the game and the choice on it, told at each change. A dialog is left out, and so is a focus that asks a page to do something (the Explorer's snapshot, a note taken to Chat), or opening there would do it again [A]. **A page that stops the window is not opened twice** [A]: until the window has answered for ten seconds its place is marked as opening, and one that ended so opens Home, which names the page |
| SP32 | **Half-written words and unsaved edits** [O]: one file for each thing, written whole within half a second of the typing, and at once as the window closes. It goes when it is sent, saved or let go, never by its age [O]. **A password, a key or a secret box is never kept** [O]: a part with one may not even take in the code that keeps |
| SP33 | **An edit of something stored** [O] keeps what it began from. When that has changed since, both are shown, and nothing stored is written until the person saves |
| SP34 | **The line at the top, and the panel** [O]: From your last visit names each page with words, until Got it. Settings, Games, Open where you left off has two switches, both on, and lists what is kept, each with Take me there, Copy the words and Let go, which asks first |

- **Written whole was not enough** [C]: small files were written beside the old one and renamed over it, but never told to reach the disk
  first, so a power cut could leave a new name on an empty file. `prefs.rs` now waits for the disk, for every small file of the program.
- **What proves it without cutting the power** [C]: a check ends a writing process part-way, twelve times, and every file left reads whole. Only
  the owner's own power cut shows the disk's part (test row 109).
- **What a new part must do** is held by a check: it keeps its words, or is listed with its reason.
- **A power cut can take the last half second** [C]. How far a page was scrolled, what is typed on Settings, a plugin's own settings, and an AI's
  answer not yet taken are not kept [A].

| The four questions | Answer |
| --- | --- |
| What does it let the person do? | Close the window, or lose the power, in the middle of a sentence, and go on from there |
| What does it stop them doing? | Nothing: each half is a switch, and each thing kept can be let go |
| How does it change the way they work? | They need not finish or copy words out before closing |
| What outside it notices? | Copies of their records hold what is half written. The first page of a start may be any page, so About counts only starts that opened on Home |

**Risk: low (agent's grade).** The two dangers are a secret kept and old changes put over newer ones; SP32 and SP33 answer them.

| A screen reads clearly | How the line and the panel meet it |
| --- | --- |
| Each part has a name | From your last visit; Open where you left off; Kept now |
| A key to colours, and no meaning by colour alone | No colour carries a meaning: each state is words |
| A figure is never cut, and says its time and unit | Each kept thing says when it was last changed; a count stands beside its page's name |
| A step shows its answer | Each switch says what was kept; Let go says what went |
| One thing has one name | "Half-written words" on the switch and in the Guide |
| The keys that work are shown | It has none of its own; every button is reached with Tab |
| An empty screen says the next thing | The list says "Nothing is half written", and nothing is asked of the person. The line is not there when it has nothing to say |

**Where it is kept** is phobos-companion's `docs/architecture.md`, "Where state lives". **What a next game needs:** nothing.

### SP14 to SP17 and SP19, as built

23 Dec 2026: `sp-s3.1` in kit 1.313.0; `sp-s3.2`, `sp-s3.3` and `sp-s3.4` in kit 1.314.0; `sp-s3.6` in D'thorga Framework 0.863.0. How each
works is in the kit's `docs/test-pass.md`, `connections.md`, `installs.md` and `code-guards.md`. **Every answer matched the one made with
nothing kept.** Times are single runs on the owner's PC, on phobos-rimworld, with other sessions working [C].

| Reading | Before | After | The first time, or after a change to how it reads |
| --- | --- | --- | --- |
| `test-pass report` | 41 s | 5 s | About 20 s |
| `test-pass code`, after one file changed | 16.1 s | 9.7 s | As before |
| `installs status` | 17.1 s | 4.8 s | 7.3 s |
| `code guards` | 18.4 s | 0.65 s | About as before |

- **The code graph gained least**: what is left is putting the graph together from its pieces, which every change needs.
- **One store for the last three** [A]: `filepieces.py` keeps what was read from each file by its size and time. `--fresh`, or
  `PHOBOS_MODKIT_FRESH=1`, reads everything again; the gate has the same switch.
- **The kit's own version is in no key**: each kind of kept piece has a number of its own, raised when how it is read changes.
- **SP19 needed no change where the notes are made**: the count is inside `SeenInPlay`, so the standby and radio code is untouched. How much
  slower the file grows is to be read from the owner's next sessions; nothing is promised here.
- **SP19 widened, 29 Dec 2026** (Framework 0.959.0; a follow-up of the audit of 28 Dec, the agent's choice of keys [A]): ten more keys are sampled, each
  one noted for dozens of things and standing in its rows by its case alone. In the owner's two starts of 28 Dec the first ten minutes after a load
  held 1,452 and 1,497 notes; with the ten sampled, 1,131 and 1,179 [C: the notes' file, read again with the new list].
- **Two things it found, left as cards** [O to answer]: a sampled note must never be picked by the words of its detail, yet row 931 picks its radar
  that way from `radio.machine-noise`, sampled on 23 Dec, so its radar may never be among the ten (`seen-radar-note`; `tests/test_test_evidence.py`
  refuses any other); and sampling cannot bring a load under the log's 400 Info lines a mod in ten minutes, since about 1,050 notes would remain
  with every key sampled (`seen-log-lines`). Keys whose rows count things or read figures were left alone.
- **Both answered and built, 29 Dec 2026** [O]. `seen-radar-note`, "A note of its own for the radar": a radar of ours counted as noise writes
  `radio.radar-noise`, never sampled and asked only of a radar, and row 931 reads it (Signals and Society 0.580.1). `seen-log-lines`, "One log
  line for each key and case, each start": the file keeps every note and the log the first of each key and case a session, with one line a
  session saying so (Framework 0.960.0, `SeenInPlay.Note`). A result that did not hold always gets its log line, and so do our own errors and
  each session's start, which are few: both the agent's choices [A]. How many lines that leaves in a load's first ten minutes is to be read
  from the owner's next start; the card's estimate was about 320.

### SP18, as built

23 Dec 2026, D'thorga Companion 0.213.0, on kit 1.315.0. How it works is in phobos-companion's `docs/architecture.md`, "Last answers, and
the same question asked twice".

- **What asked twice on the Mods page** [C, read from the code]: the page's own reading was never registered as running, so the page list's
  scan, a moment later, asked for the installed mods and the textures again. Any reading can be joined now, a page's too.
- **Fourteen pages keep their last answer**; each shows it at once only where the middle one of its last five readings on that PC took
  over a second. **This is in place of `page_times::usual`** [A]: that times a page, and one page may ask several things.
- **Seven readings are answered from memory** while nothing they read has changed: Changes, both of Code health's, what the Code map opens
  with, Make-up, where the code notes each test, and what Texts opens with. Make-up waits until the installed mods have been read once.
- **Each answer's layout is held by its window types** [A], in `config/kept-answers.json`. The test caught a real change the day it was
  written: a new state from kit 1.315.0.
- **Left out** [A]: Saves and Search read what the person chose there, and Game files is quick.

| On phobos-rimworld | Time [C] |
| --- | --- |
| The look that says nothing changed, taken before an answer from memory | About 0.15 s |
| The answer from memory after it | Under 0.1 ms |
| The kit's own run for the same: the Code map's summary, Make-up as it is now | About 4 s each |
| A kept answer read from its file: 862 KB, and the largest, 3.4 MB | 0.05 s and 0.13 s |

Single runs in a build for testing, on the owner's PC. **What a whole page now takes is not in this table**: the owner's own openings of
0.213.0 will say, on About, beside 0.210.0's (the start 162 s, Mods 75.6 s).

#### How soon there was something to read (Companion 0.214.0)

23 Dec 2026. **One opening runs until the fresh answer is drawn, so it never showed what SP18 gains**: the last answer, there to read
meanwhile. About, **How fast pages open**, now has a column for that, **Something to read after**.

- **The gauge is `opening.readable`** in each opening's capture: from the choice of the page until its kept answer was drawn. The line
  above a kept answer (`KeptNote.svelte`) tells it, so a page that shows one through it needs nothing of its own.
- **Measuring costs no more messages or files than before**: the figure travels in the two messages the window already sent.
- **Openings left early count in it** [A], unlike in One opening: a person may leave because they had read it.
- **It is empty where no opening showed a kept answer**, and for every version before 0.214.0. Their files read as before.
- **For `sp-s8`**: a budget for a page that keeps its answer can be set on this figure, and on One opening for the others.

#### What held Changes up just after the start (looked at 23 Dec 2026, nothing changed)

Changes, opened 12.6 s after the program's start, took 8.9 s; its two readings waited 5.6 s and 6.7 s for a turn [C]. **It did not wait
for the start's own readings ahead**: a page's reading never does (`lanes.rs`). A page's readings wait only for other pages' readings,
three at once.

- **The three turns were held by the Follow along panel** (where the person's editor is, on every page since 0.152.0). In the start's
  capture, `connections around`, `connections history` and `test-pass code` began about 2 s after the start and were still running when
  it ended [C]. Those are the panel's three questions, and it asks them as a page does (`FollowAlong.svelte`, `ThingHistory.svelte`,
  `WatchingRows.svelte`) [C]. That these held the turns is worked out from the captures and the code; no capture names who holds one.
- **Proposed** [A]: the panel asks them as readings ahead. A page the person opens then never waits for them; the panel's own figures
  come a little later. With Reading ahead off the host refuses a reading ahead, so the panel needs a way to ask behind pages all the same.
- **Not proposed** [A]: more turns at once. A reading beside a dozen others took three to four times as long, which is why there are three.


## Fitted to the other designs

| Design | What it means here |
| --- | --- |
| **Design progress and handoffs** (`dp`, `ho`, built) | The slices are a list, `config/designs/sp.json`, with `touches` and `after`, so the Designs page shows them, Hand off fills a prompt and Run together finds clashes |
| **The submarine's `sub-yd-s8`** (built 28 Dec 2026, Companion 0.231.0) | Its `touches` name all of phobos-companion's `src/` [C], so it clashes with every Companion slice of any design, and its handoff claims the whole folder. **The page rules go first** [O], so it waits on `sp-s2.1`. Narrowing its `touches` to the page's own folders and `src/App.svelte` is for the `sub` list's next session |
| **Dev-mode timing and Phobos Scope** (`timing-scope-route`, answered: Scope's recorder [O]) | SP1 must not become a third timing format. **It writes Scope's captures** [O]; what that asks of Scope is in [that record](../archive/timing-and-phobos-scope.md#a-second-asker-dthorga-companion-22-dec-2026) |
| **The handoff queue, claims, decisions, screen notes** | SP5's look covers Companion's own folders, or a kept Designs page shows a handoff already taken |
| **The machine model's `ms-s6`**, and three kit follow-ups proposed as sessions (a recording's own cost shown apart, the memory watch's counters, threads called "busy") | No file in common. SP1 measures Companion, never a game, and repeats none of them |
| **The shared rules** | `measuring.md` holds for SP1 though it measures a program, not a game [A]: its record states what the measuring itself costs, and shows that apart. The setting is told to the owner when SP4 is built |

## What this changed in other designs

| # | Design | Gap [C] | The change |
| --- | --- | --- | --- |
| C1 | Handoffs | A handoff takes its repository and gate from the list's own repository, so a slice built wholly elsewhere is handed to the wrong place | **Built** (22 Dec 2026, phobos-modkit 1.312.0): slice `ho-s7` and [HO10](../archive/design-handoffs.md#ho10-a-slice-built-wholly-in-another-repository-ho-s7) |
| C2 | Design progress | "Seen in play" reads the list's repository's test list. phobos-companion has none, so no `sp` slice could show as seen on screen | **Companion gets its own test list** [O], and a slice may name rows in another repository's: slice `dp-s6`, built 22 Dec 2026 (Companion 0.206.0). Each `sp` slice adds its rows to `docs/test-list.md` there and names them in its `tests` |
| C3 | The submarine's yard | Its Companion page would be written before the page rules | **Written now**: a line under [YD31b](../archive/strategic-submarine-yard.md). The page rules go first [O] |
| C4 | Timing and Phobos Scope | Scope's direction says no native Rust recorder; Companion's host is Rust | **Written now**: [a section there](../archive/timing-and-phobos-scope.md#a-second-asker-dthorga-companion-22-dec-2026) |

No queued handoff needed changing: none waited, and the five taken (`lc-s1` to `lc-s4`, `ms-s6`) are all in the game [C].

## Several generations ahead

What is easy to forget, and where each is caught.

| # | Ahead | Caught by |
| --- | --- | --- |
| G1 | Speed slips back version by version, unseen | SP2's trend, SP10's budget |
| G2 | A kept answer outlives the kit that made it (F9) | SP6 |
| G3 | One staying kit would be slower than today's side-by-side runs | SP22: three ready, and an ordinary run when none is |
| G4 | Unsaved work and running jobs on a hidden page; the owner's PC has sudden power cuts | SP3's third rule; SP11 |
| G5 | RAM is not counted in pages | SP13 |
| G6 | Background readings while a game runs | SP12 |
| G7 | Other code that looks at "the page" | SP3 |
| G8 | Back and Forward over kept pages | SP3 |
| G9 | Plugins, and strangers' privacy: timings hold repository names | SP3; SP1's files never leave the PC, said in phobos-companion's `docs/privacy.md` |
| G10 | Linux: there the window is WebKitGTK, with other memory use and no WebView2 script cache [A, not checked] | Figures are measured on Windows only and say so; SP30 may matter more there, and SP28 would show it. No work now |
| G11 | New files: where they live, who lists them, whether they are a record | SP1's files take their folder from a setting, are listed in `docs/architecture.md` and shown on Cleanup; the trend joins the records copy, since it cannot be made again |
| G12 | Time alone will not rank the slices | SP1's full table |
| G13 | Three repositories, one order: the kit first, then the pin, then Companion | Pieces split by repository in the list |
| G14 | Companion's settings ledger, in-app Guide and locales | `sp-s2.2`'s `touches` |

## The four questions

Asked of a tool rather than a game behaviour, but answered anyway (`designs.md`), for pages kept in memory:

| Question | Answer |
| --- | --- |
| What does it let the person do? | Go back to a page and find it as they left it, at once |
| What does it stop them doing? | Pressing a change on old facts: those buttons wait for the quiet check |
| How does it change the way they work? | Hopping between two or three pages costs nothing; a half-typed filter or a place in a long list is still there |
| What outside it notices? | The status bar's memory figure rises; Go to anything, screen notes and the window checks see only the page shown |

**Risk: low (agent's grade).** It holds only what was already read. The one danger is a press on old facts, which the lock covers;
the cost is RAM, which the person chooses and SP13 caps.

## What a next game needs

Nothing. Every part is game-free: it is about pages, answers and the kit, and reads no game's own files.

## The cards

Eleven, all answered by the owner in D'thorga Companion on 22 Dec 2026 [O], each as the agent leaned. Every option as put, the
chosen one first.

**What should Companion's new setting, Pages kept in memory, start at?** (`sp-kept-start`)

- **Chosen: 1 page.** The page you just left stays alive: going back one step is instant. What you asked for, at a small cost in RAM.
- 3 pages: Hopping between a few pages is instant from the start; more RAM held.
- 0, off: Nothing changes until a person switches it on; a stranger on a small PC is never surprised.

**When you change game in Companion, what happens to the pages kept for the game you left?** (`sp-kept-other-game`)

- **Chosen: Let them go.** Changing game starts clean; the count of kept pages stays simple and honest.
- Keep them: Coming back to the first game finds its pages as left; they count against the same number.

**Should a plugin's page be kept in memory too?** (`sp-kept-plugin-pages`)

- **Chosen: Not at first.** Plugin pages are let go on leaving, as now; kept later, once plugins are told shown and hidden and it is seen to work.
- Keep them like any page: Going back to a plugin's page is instant; its script may keep running while hidden.
- Never: A plugin's page is always let go on leaving.

**Should the pages that hold the running game (Memory, Performance, Explorer) be kept in memory?** (`sp-kept-live-pages`)

- **Chosen: Kept, but asleep.** The page stops redrawing while hidden and catches up on return; the watch or recording carries on as it does now.
- Never kept: They are let go on leaving and read again on return, as now.
- Kept and still drawing: Charts stay live while hidden; the most work for the PC while you play.

**How should Companion keep the timings of its own pages: as Phobos Scope captures, or in a small file of its own?** (`sp-measure-format`)

- **Chosen: Phobos Scope captures.** A Rust writer is added to phobos-scope (so the format stays in one place) and Scope's direction changes to allow a desktop program; Companion gets Scope's comparison and reports. More work, and it comes first.
- A small file of its own: Companion writes its own timings and a kit report reads and compares them; a note beside the kit's rule says why. Less work, and a third timing format.
- Its own file now, Scope later: Start measuring at once with a small file; move to Scope when Scope gains a Rust writer for another reason.

**Which is built first: Companion's new page rules, or the submarine's Works in stages page?** (`sp-page-rules-order`)

- **Chosen: The page rules first.** Slice sp-s2.1 is built before the submarine's page, which is then written to the rules once.
- The submarine's page first: Nothing waits; the page is one more to bring over when the rules arrive, as the 35 existing pages are.

**How should a slice built in Companion show as seen on screen on the Designs page?** (`sp-seen-on-screen`)

- **Chosen: Companion gets its own test list.** Rows for things to see on screen, with your yes or no as for the game; a slice may name rows in another repository's list.
- Stop at built: Companion slices show built as their last step; nothing new to keep.
- Rows in RimWorld's test list: Companion rows sit among the game's rows; no new list, but a mixed one.

**Should Companion's gate hold a speed and size budget, so a version cannot quietly get slower?** (`sp-speed-budget`)

- **Chosen: Warn first, refuse later.** The gate reports the start file's size and page-ready times on fixtures; once the figures are steady, going over refuses the commit.
- Warn only: Always a report, never a refusal.
- No budget: The trend is kept and looked at by hand.

**After Companion closes, or the power cuts, should it reopen on the page you had, with what you had typed?** (`sp-reopen-where-you-were`)

- **Chosen: Yes, as a later slice.** Slice sp-s9, built after kept pages, with a setting (31 Dec 2026).
- The page only, not drafts: It reopens where you were; anything typed and not saved is still lost.
- No, always open on Home: As now.

**While a game is running, what should Companion's background readings do?** (`sp-quiet-while-playing`)

- **Chosen: Slow down.** One reading at a time and longer pauses while a game runs, as a setting that starts on.
- Stop: No background reading at all while a game runs; pages read when you open them.
- Carry on: As now.

**In which order should Companion's speed work begin?** (`sp-first-slice`)

- **Chosen: Measuring and the page rules together.** Two sessions side by side (they share few files), then the setting itself with its RAM figure known.
- Measuring first: Nothing else starts until the figures are in.
- Kept pages first: Your setting arrives soonest; its panel says the RAM cost later.

### Four more, answered as `sp-s2.2` began (22 Dec 2026) [O]

**May sp-s2.2 be built now, before the owner's own use says what a kept page costs in memory?**

- **Chosen: Build it now** (the agent's lean). The panel shows the cost from the owner's own openings, and says it is not known yet until
  there are enough. The design does not change with the figure, and pages are let go when memory runs short.
- Wait for the figure.
- Build it, starting at 0.

**When you leave the Explorer page while it holds a snapshot of the running game, what should happen to the snapshot if the page is
kept in memory?**

- **Chosen: Let it go, as now** (the agent's lean).
- Hold it while kept.

**When should Companion let kept pages go early because the PC is running short of memory?**

- **Chosen: Under 10% free** (the agent's lean).
- Under 20% free.
- Under 2 GB free.

**The quiet check on return is a separate slice (sp-s4), not built yet. Until it is, what should a kept page do when you come back to
it?**

- **Chosen: Build sp-s4 with it.** The quiet check is built first, in the same run of work, so kept pages arrive complete. More work, and
  it touches many pages.
- Say its age, with a button (the agent's lean).
- As above, but fresh after 5 minutes.

### Three more, for `sp-s3`, answered 23 Dec 2026 [O]

**Your game's seen-in-play log has grown to 256 MB. What should happen to it?** (`sp-seen-log`)

- **Chosen: Both.** Quick to read and slow to grow; the most work, in two repositories. The owner added: "We need to automate the
  checking and accepting for the bulk of it, somehow. It's grown way too big for me to manage the testing of everything :("
- Keep it all, read only the new lines (the agent's lean): Tests opens quickly and no evidence is lost; the file keeps growing.
- The game stops noting what it has shown often enough: The file nearly stops growing; a D'thorga Framework change too.

**When the tool kit has been updated since a page's last answer was kept, should Companion still show that answer while it reads
again?** (`sp-kept-old-kit`)

- **Chosen: Show it, unless that answer's layout changed** (the agent's lean). Pages stay quick after an update.
- Never show one from an older kit: Always safe; every slow page makes you wait once after each update.
- Always show it, as now: A page may now and then look wrong until the fresh answer lands.

**Which more pages should show their last answer at once while they read again?** (`sp-kept-which-pages`)

- **Chosen: Every page that usually takes over a second** (the agent's lean), judged from the owner's own page timings.
- Every page: Quick pages would flash an old answer and locked buttons for a moment.
- No more pages: Only the four of today.

### One more, for `sp-s5`, answered 23 Dec 2026 [O]

**How should D'thorga Companion save the time its tool kit takes to start for each small reading?** (`sp-ready-form`)

- **Chosen: Three started ahead, each used once** (the agent's lean). Saves most of that time; each answer still comes from a fresh start.
  The owner added: "Make use of the compiled files too in addition to my choice?" **Yes: SP25 is part of the slice.**
- Three that stay up and answer again and again: Saves all of it; something left over from one answer could make a later one wrong.
- Only keep the kit's compiled files: The smallest job; it helps the first readings after an update.
- Leave it as it is: Nothing is built.

### Two more, for `sp-s6`, answered 23 Dec 2026 [O]

**When Companion's Follow along panel and the page you open both want to read, which goes first?** (`sp-follow-panel-turn`)

- **Chosen: The page** (the agent's lean). The panel's figures come a little later, but before anything read ahead.
- The page, but for one turn: The panel asks one question at a time, so a page still has two turns at once.
- As now: Whichever asked first; a page may wait for the panel.

**Should each Companion page's script be loaded only when you first open that page?** (`sp-pages-apart`)

- **Chosen: Not now** (the agent's lean). The whole start is timed first; it is built only if the scripts take over half a second on
  somebody's PC.
- Build it now: A smaller start file; each page's first opening loads its script, and can fail to.
- Never: The row is closed; only the start file's size is watched.

## Agent choices, owner to revise

The list living in this repository; the order of the slices; the split of `sp-s1` into Scope's part and Companion's; the three
page rules and their wording; one kept page per page and game; kept pages let go on a language or manifest change; the pool's size
following the lanes; the risk grade; `measuring.md` holding for a program that is not a game.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (22 Dec 2026):** **`sp-s1.1` is built**, in phobos-scope 0.5.0 (the owner's go of 22 Dec 2026, for that piece alone);
**`sp-s2.1`, the page rules, is built** in Companion 0.207.0 (the owner's go of 22 Dec 2026, for that piece alone;
[as built](#as-built-companion-02070)); and **`sp-s1.2`, every page's opening timed, is built** in Companion 0.208.0 (the owner's go of
22 Dec 2026, for that piece alone; [as built](#sp1-and-sp2-as-built-companion-02080)). **Pages kept
in memory (`sp-s2.2`) and the look for changes (`sp-s4`) are built** in Companion 0.210.0 (the owner's go by card, 22 Dec 2026;
[as built](#sp4-sp5-and-sp13-as-built-companion-02100)). Its slices are in `config/designs/sp.json`. **`sp-s3`, more
answers kept, is built, all six pieces** ([the tool kit's and the game's](#sp14-to-sp17-and-sp19-as-built),
[Companion's own](#sp18-as-built), 0.213.0; **what it gains shows on About since 0.214.0**). It was planned in six pieces (23 Dec 2026, rows SP14 to SP19, [in full](#sp6-more-answers-kept-planned-23-dec-2026)): its
three cards are answered, and it has the owner's go (23 Dec 2026, all six pieces, `sp-s3.1` first, as a new session). **The owner answered all
eleven cards on 22 Dec 2026**, each as the agent leaned ([the answers](#the-cards)). First come `sp-s1.1` (a writer in Phobos
Scope) and `sp-s2.1` (the page rules), side by side.

**`sp-s5`, the kit ready before it is asked, is built, both pieces** (23 Dec 2026, rows SP20 to SP26; phobos-modkit 1.318.0 and Companion
0.215.0; the owner's go of the same day; [as built](#sp20-to-sp26-as-built)).

**`sp-s6`, the start, is planned (23 Dec 2026, rows SP27 to SP30, [in full](#sp8-the-start-planned-23-dec-2026)), not built**: its two
cards are answered ([the answers](#two-more-for-sp-s6-answered-23-dec-2026-o)), and it waits on the owner's go.

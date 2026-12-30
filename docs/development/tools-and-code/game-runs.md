# The game running itself: checks and pictures overnight

**Status (30 Dec 2026):** partly built. **Built:** the harness that runs the game, the start-up check, screen pictures and their
publishing, a new-colony run, a round-trip run, a test pictures run, and Companion's page (GR1, GR3, GR4). A finding holds that mod's commits and
uploads. **Not built:** text that does not fit, contact sheets, tick speed, the patched Defs refresh, evidence for test rows (GR2,
GR5 to GR8). **Waits on:** the owner's word.

**Agent defaults in slice 1, for the owner to revise:** a run of ours loads the game, its expansions, our active mods, Harmony and
what they need, in the owner's own order (a mod of ours not in the owner's list is left out, and said so); the run's data folder
is a copy of the owner's mod list and settings with the sound off and "reset the mod list after a crash" off.

**The owner's choices (6 Dec 2026, on the Decisions page):** only errors and warnings with our marks (`config/game-runs.json`) are
findings, in the run of our mods alone too ("Given all the errors from the enormous mod list I have, it's going to fail 100% of the
time otherwise"); and a finding's mod is worked out from the code that failed, its assembly or its folder (agreed with the lean),
so an upload is refused only for the mod at fault, and for every mod only by a finding that names none (phobos-modkit 1.195.0).

## Read this first

- **The game is started only when it is closed, and only by the night queue or on the owner's word.** Every run needs RimWorld
  closed and the graphics card, so **no run is ever part of the commit gate**: the gate only *notes* what is stale, and the night
  queue starts the game for the runs whose code changed (card 2).
- **A run never touches the owner's game files.** Every run but the picture run of 6 Dec 2026 starts the game with its own data
  folder on K: (RimWorld's `-savedatafolder=` launch option, in `GenFilePaths` in the game's code as decompiled on 7 Nov 2026; to be
  checked against build 1.7.5028 in slice 1), so the owner's Config, mod list and saves are never written; the
  speed run loads a *copy* of the owner's save there. (Agent default, from the root rules: never edit `ModsConfig.xml` or a save.
  Whether 1.7's `-mod=` writes the mod list it is given back to `ModsConfig.xml` is **unverified**, and this rule makes it not
  matter.) The picture run moves to its own folder in slice 1.
- **A run that finds a fault never fails the gate.** It shows as a note, and **a Workshop upload of that mod is refused** until the
  fault is fixed or the owner accepts it (card 3). Since 13 Dec 2026 a commit to that mod is refused too, until its version is raised
  or the finding is accepted in `config/game-runs.json`.
- **Nothing a run finds marks a test passed.** Only the owner's word does (shared rule). A run may help a row be **accepted** by proof,
  and the row says it was a run (the owner's card `ta-runs`; [tests that accept themselves](accepting-tests.md), slice `ta-s8`).
- **Everything below is a design.**

## Where it came from

On 6 Dec 2026, with the UI kit's gallery pictures about to be taken by the game itself, the owner: **"There's probably quite a few
useful things we can do now by launching the game to take screenshots automatically as part of the gate, things we can also take
advantage on the side."** The agent proposed eight uses, ranked; the owner asked for them "as cards, please, and then absolutely as a
design record". The cards and every option offered are below, the chosen one first.

## The eight runs

| ID | Run | What it does | Needs |
| --- | --- | --- | --- |
| **GR1** | **Start-up check** | Starts the game with our mods (card 4), waits for the main menu, reads the log for red errors and warnings of ours (`triage-log.py`'s reader), closes. Catches broken XML, a missing texture, a bad Def reference before the owner or a player meets it | The run harness (slice 1) |
| **GR2** | **Text that does not fit** | Only the running game measures text in its own fonts: the kit's text and row helpers note each label wider than its room while a screen is drawn, and a run opens every screen of ours. Agent's addition: a second pass in a stretched "pseudo-language" (every keyed text made about 40% longer) shows what a German or Russian translation would overflow | GR3's screens; the kit (`Phobos.Framework.Kit`) |
| **GR3** | **Screens that changed** | Opens every window and tab of ours in a colony and saves each as a picture; compares each with the last accepted one at a small tolerance; a changed screen whose code did not change is flagged | A colony to open them in (the speed run's save copy, GR6) |
| **GR4** | **Guide and Workshop pictures** | GR3's pictures, cropped and named for the player guide, READMEs and Workshop pages | GR3 |
| **GR5** | **A contact sheet of everything we add** | Every thing, building, item and icon of ours drawn by the game itself on one sheet per mod; a missing texture shows as the red X or the kit's mark | The harness |
| **GR6** | **Tick speed for each version** | Loads a fixed save, runs a set number of ticks at full speed, records milliseconds a tick, ticks a second and our mods' share (Framework's own figures, 0.380.0, read by `perf.py`) | A copy of the owner's save (card 6) |
| **GR7** | **The patched-Defs file refreshed** | Writes `PatchedDefs.xml` (Framework's dev setting "write patched Defs at the next start") with the owner's full list, so `query-defs.py patched` is never older than the mod list | The full-list run (card 4) |
| **GR8** | **Evidence for the test list** | Runs a test row's dev actions in a colony and records what the game saw, as notes of its own kind ("seen by a run"); `test-pass.py report` then points the owner at the rows most worth a look. **Never marks a row passed** | GR6's save copy; the seen-notes reader |

## The cards (6 Dec 2026)

Each card as put, the owner's answer first and marked; the other options kept so a change of mind starts from the same list.

1. **Which first?** **Owner: the start-up check first (agent's lean)**: it guards everything we ship; then text fit and screen
   changes, which reuse the picture run. Not chosen: screen changes first (builds straight on the gallery's pictures); tick
   baseline first; guide pictures first.
2. **When do runs happen?** **Owner: the night queue, when stale (agent's lean)**: the gate notes what is out of date; the night
   queue starts the game only for runs whose code changed since the last one; fewest launches. Not chosen: every night, all of
   them (simplest, and catches other mods' updates, but the most launches); only on the owner's word, as on 6 Dec.
3. **What does a fault do?** **Owner: a note, and a release is refused (agent's lean)**: the gate shows a note and never fails; a
   Workshop upload of that mod is refused until it is fixed or the owner accepts it. Not chosen: fail the gate (a fault found
   overnight would block every session the next morning); a note only, blocking nothing.
4. **Which mods?** **Owner: ours alone, the full list weekly (agent's lean)**: ours plus what they need, each time (1.7's `-mod=`
   option, fast); once a week the same checks with the owner's full list, to catch clashes. Not chosen: ours alone, always (clashes
   left to the owner's play and the log tools); the full list, always (slow and noisy, other authors' errors mixed in).
5. **When has a screen changed?** **Owner: a small tolerance and a review page (agent's lean), "and maybe someway for Companion to show
   the changes, if not already implemented"**. It is: D'thorga Companion's picture comparison (`PictureCompare`, 0.50.0: side by
   side, flicking between the two, or the changes marked on a dimmed copy, at a chosen tolerance) already serves the Mods page and
   the Picks page; the review page reuses it, with Accept and Flag. Not chosen: exact pixels (font smoothing and a blinking caret
   would raise false alarms); no comparison, pictures only.
6. **Which save for the speed runs?** **Owner: "A copy of one of my saves, at least, and until it becomes too outdated to be
   relevant anymore and then the standard needs updating/refreshing."** The agent's lean was a made-up test colony built by a script
   (reproducible, safe to share). Not chosen: the test colony; both (the colony every run, the save copy weekly). What "too outdated"
   means is below (GR6).
7. **Do new pictures replace the committed ones?** **Owner: the docs' by themselves, the Workshop's through the Picks page (agent's
   lean)**: guide and README pictures are replaced and committed (they say they may change); Workshop pictures wait for the owner's
   pick. Not chosen: all through Picks; all automatic (the Workshop page itself still uploaded only by the owner).
8. **Where do results show?** **Owner: a Companion page and the night's summary (agent's lean), "and maybe it could even be a plugin
   for Companion"**: a page listing each run's findings with pictures and log lines, a line in the night summary, and a note on Home
   when something is wrong. Not chosen: the night summary only; gate notes only.

## How it fits together

```mermaid
flowchart LR
    gate["Commit gate<br/>(notes only)"] -->|stale runs| queue["Night queue<br/>art-run.py night"]
    owner["Owner's word"] --> kit
    queue --> kit["phobos-modkit<br/>game-runs take"]
    kit -->|"-dthorga-run=KIND:FOLDER<br/>-savedatafolder=K:..."| game["RimWorld<br/>Framework's run harness"]
    game -->|pictures, findings, figures| folder["Run folder on K:"]
    folder --> kit
    kit --> docs["Docs pictures<br/>(committed)"]
    kit --> picks["Picks page<br/>(Workshop pictures)"]
    kit --> page["Companion plugin:<br/>Game runs page"]
    kit --> release["workshop.py<br/>refuses a faulted mod"]
```

- **The game's side, in D'thorga Framework**: the picture run's start (`KitPictures`, argument `-dthorga-kit-pictures=FOLDER`)
  becomes one **run harness**, `-dthorga-run=KIND:FOLDER`: wait for the game to settle (the main menu, or a loaded save), do the
  kind's work, write its files and a `run.json` (what ran, when, which build and mods, what it found), and close the game. Nothing
  happens without the argument, so players never meet it. The UI kit's picture argument stays, as a run kind.
- **The tools' side, game-free in phobos-modkit** (the shared rule: build for every game from the start): `pictures take`
  generalises into **`game-runs`**: `list` (each run kind, fresh or stale against its sources, as `pictures list` does), `take
  --kind K` (start, wait, copy in; refused while the game runs; closed after a timeout), and `--gate` for the advisory gate note. A
  repository lists its kinds in `config/game-runs.json` (sources, argument, which mods, where results go). What a game needs is its
  adapter's program, its data-folder option and its "only these mods" option; RimWorld has all three.
- **The night queue**: `art-run.py night` gains a step that runs every stale kind in turn (`scripts/game-runs.py take --stale`), first
  in the night, as the picture run is in night 26, so the graphics card is free again for the art steps.
- **Results**: copied into the repository only where card 7 says (docs pictures); everything else stays in the run folder on K:,
  read by the Companion page.

## The runs in more detail

### GR1, the start-up check (first)

- **Mods**: ours, Harmony, and whatever our mods' About files say they need (the mod-requirements reader already lists it), in our
  load order. Weekly: the owner's full list, read from `ModsConfig.xml` and copied into the run's own data folder.
- **Findings**: every red error and warning whose stack or text names our assemblies, packages or Defs, read by `triage-log.py`'s
  reader. In the full-list run, other authors' errors are listed apart and never block anything (the root rule: another author's
  bug is theirs).
- **Release**: `workshop.py` refuses an upload of a mod whose newest start-up check found a fault of ours, until it is fixed or the
  owner accepts the finding with a reason (kept beside the run, as `performance-notes.json` keeps accepted costs).

### The colony run (gate review item 4, 13 Dec 2026)

- **What**: the kind `colony`, with our mods alone (`"mods": ["ours"]`). From the main menu it starts a new colony as the game's own
  dev quick test does (`Root_Play.SetupForQuickTestPlay`, then `PageUtility.InitGameStart`: Crashlanded, a new world at 30%, a
  250-cell map), runs it 30,000 ticks at full speed, saves it in the run's own data folder, loads it again and runs 2,500 ticks more
  (`RunColony`). Windows that hold the game paused are closed, as nobody is there to read them. **Agent's defaults**, to revise: the
  tick counts, 15 minutes for the colony to reach its map and 10 for each stretch of ticking.
- **Why**: the start-up run stops at the main menu, so it never meets what only a new game, a ticking map or a save and load does.
  Satellite mail's GameComponent failed in every new colony from Radio Framework 0.398.0 to 0.450.0 and no run saw it
  ([gate improvements](../archive/gate-improvements.md)).
- **Findings**: as the start-up run's. A step it could not take is an error of D'thorga Framework's in the log, so it is a finding
  too; `run.json` says `colonyStarted`, `startSeconds`, `ticked`, `tickSeconds`, `saved`, `reloaded` and `tickedAfterLoad`.
- **When**: due like the start-up run of ours, after an install of ours or a new game build. **A night plan names it as a step of its
  own**: `{"run": ["scripts/game-runs.py", "take", "--kind", "colony", "--stale", "--apply"]}`. It starts RimWorld: the night queue or
  the owner's word only, never while they play.
- **Not yet**: spawning one of every thing of ours, as the [smoke run design](../archive/smoke-run-design.md) planned, and a colony with the
  whole mod list.

### The round-trip run (rooms that close, step 5, 16 Dec 2026)

- **What**: the kind `round-trip`, with the whole list, on the standard save (a copy of the owner's newest). It closes and opens
  every cabin that closes on the save a hundred times, as the Osprey's **Close cabin** and **Open cabin** buttons do, and prints the
  cabin before each closing and after each opening into `trips.jsonl` (`RunTrips`; a place kind registered with `RoomTrips`, the
  cabin's in `CabinTrips`). A cabin closed on the save is opened first. The game stays paused, so no hours pass and opening spoils
  nothing: any difference is the round trip's own. **Since Framework 0.878.0 the cabin is filled first** with the colony's own people, an
  animal and goods, an Osprey is made at home when the save has none on a map, and the prints hold what people carry, their health and
  needs, and the room's floors, roofs, zones and marks ([why](../archive/rooms-that-close.md#step-5-read-again-before-its-first-run-23-dec-2026)).
  **Agent's defaults**, to revise: a hundred trips (SB6's figure), two frames
  between a closing and an opening, an hour's time-out.
- **Why**: [rooms that close](../archive/rooms-that-close.md), RL8: a fault in lifting and setting down could lose a colonist with a map. **It has never
  been run, and nothing waits for it** (the owner, 23 Dec 2026: ["Drop it"](../archive/rooms-that-close.md#two-checks-dropped-23-dec-2026)); it is kept
  for a fault that looks like a loss.
- **Findings**: phobos-modkit's `place-trips` (kit 1.274.0) compares each pair thing by thing (missing, extra, changed, moved) and the
  first print against the last; a changed trip, a refused one, drift, a cabin nobody could be put in, or no cabin at all is a finding, holding the Framework's
  commits and uploads as every run's does. The result's `trips` keeps each cabin's tally; `place-trips runs FILE` reads the file again.
- **When**: on the owner's word, on any standard save with a colony (the one stored is Autosave-3 of 12 Dec 2026;
  `game-runs standard --apply` takes a newer one). It starts RimWorld: **never while they play, and only once they have said yes**:
  `python scripts/game-runs.py take --kind round-trip --apply`.
- **Not yet**: places that rest (PS11), a kind of their own once a place is registered with `RoomTrips`.

### The test pictures run (huge pictures, HM78 to HM81, 30 Dec 2026)

- **What**: the kind `pictures`, with our mods alone. In a new colony it holds one test picture at a time, on a building 16 cells wide:
  4,096, 8,192 and 16,384 pixels a side, each as a PNG, as a packed DDS alone, and as a PNG the engine is told to leave unpacked
  (`RunPictures`). It writes what the game then holds (width, height, format, zoom levels), the largest side the card and the game
  state, which engine ran, and a picture of the building.
- **The test pictures are no mod's**: phobos-modkit draws them into folders of their own in its cache, the game reads each as it reads
  a mod's, and they are taken away after the run. None is ever in a mod or in this repository.
- **Graphics memory is read from outside**, twice a second, by Windows' own counter of each program; nothing attaches to the game.
- **It checks nothing of ours**, so it holds no commit and no upload, and is due only until it has run to its end or the game's build changes.
- **When**: the night queue only (the owner, 30 Dec 2026: "In the night queue"):
  `{"run": ["scripts/game-runs.py", "take", "--kind", "pictures", "--apply"]}`. Then `python scripts/game-runs.py pictures`.
- **Agent's defaults**, to revise: the sizes and forms, 8 seconds of settling and 10 of reading, 90 minutes' time-out.

### GR2, text that does not fit

- The kit's helpers (`KitText`, `KitRows`, `KitButtons`) already know each label's room: while a run is on, they compare
  `Text.CalcSize` with it and note the text's key and screen. Screens not on the kit (the named exceptions) are measured by GR3's
  pictures only.
- **Pseudo-language pass** (agent's addition): every keyed text of ours lengthened by about 40% with accented letters, the usual way
  to find tight fits before a translation does. Its findings are a separate list: a tight fit is worth knowing, not a fault.
- Findings join phobos-modkit's `words` report as a new finding, "does not fit", beside the ones it has.

### GR3 and GR4, screens and their pictures

- A run loads the speed run's save copy (GR6), selects one of each thing of ours, opens every tab and window on it, and saves each.
  Which screens and on what is data (`config/game-runs.json`), so a new screen is one line.
- Compared with the last **accepted** set at a small tolerance; a change whose screen's code changed is expected and shown; one
  whose code did not is flagged. Accept and Flag on the review page (card 5).
- GR4 crops and names them: docs pictures are replaced and committed by the run's own commit step, through the gate, with the guide's
  note that pictures may change; Workshop pictures go to the Picks page (card 7).

**As built (6 Dec 2026, Framework unreleased, kit 1.197.0):**

- **The save** is the owner's newest (their word: "The very latest save should be good enough"), copied once by `game-runs standard
  --apply` into the kit's cache on K: and from there into each run's own data folder as `DthorgaRun.rws`, so the owner's saves are
  only read. It is the GR6 standard too, when GR6 is built. It loads only with the owner's whole list, so the run is `all` only, and
  due when an install of ours or the game's build changes. Timeout one hour (agent default: start, load and 25 screens).
- **How a screen is opened** (agent choices): the game closes every window and the selection first, and keeps the game paused. A
  `tab` with nothing to `select` opens on the first thing that has that tab, the player's own first; `open` makes the window new, or
  calls its own `Open` method, each parameter filled from what is selected (the thing, its comp, its map, the map's place, a
  colonist), the overload this save fills best chosen; `mainTab` opens a main button. **A `thing` is put down on the first clear ground of the map for its picture alone**, with `stage` of
  its stages standing, and taken away again (Framework 0.938.0; [her yard](../archive/strategic-submarine-yard.md), YD31a). A screen that cannot be opened on this save is
  **passed over with the reason**, never a finding; errors in our log while drawing one still are.
- **Compared** at 0.5% of pixels differing by more than 24 of 255 (agent defaults, per kind in the config); the kit reads the PNGs
  itself, so nothing need be installed. "Code changed" means a file in the screen's `code` changed in the repository since it was
  accepted, which is not always what is installed: a rough guide, labelled so.
- **GR4** publishes only **accepted** pictures, never a flagged one: docs pictures to `docs/player-guide/images/screens/`, for the
  caller to commit through the gate; Workshop ones offered on Picks (none named yet). No cropping beyond the window's own edges yet:
  a window's picture is already cut to the window.
- **Not built yet:** a guide page
  showing the screens (after the first accepted set, so its pictures exist), and a night step for screens.

### GR5, the contact sheet

- One sheet per mod: every ThingDef's and every icon's picture as the game draws it, labelled. A red X or the kit's missing-picture
  mark is listed by name. It serves art review, and the guide's figures (`guide_figures.py`) could draw from it.

### GR6, tick speed

- **The save**: a copy of one of the owner's saves, chosen by the owner, kept on K: beside the runs and never committed (the owner's
  choice; the shared rule's read-only copy, kept on purpose as the standard). Loaded from the run's data folder, so autosaves land
  there.
- **When it is too outdated** (agent's proposal, for the owner to revise): the tools say so, and ask the owner to pick a new one,
  when (a) the game's build has moved on by a first or middle version number since the save was made, (b) a mod the save holds is no
  longer in the owner's list, or (c) a mod of ours has changed how it saves since then (a "Save compatibility" note in its
  changelog). A new standard starts a new series; figures are compared within a series only.
- **Measured**: a fixed number of ticks at full speed after a settling minute; Framework's ticks a second and milliseconds a tick,
  and our mods' share from a `perf.py` recording when the owner allows recordings during runs. `perf.py trend` reads the series.

### GR7, patched Defs

- Runs with the weekly full-list run, and also when `refresh-mod-list.py` sees the mod list or the game's build change.

### GR8, evidence

- A test row may name its dev actions in `config/test-evidence.json`; the run performs them in the save copy and records what the
  game saw as notes marked "seen by a run", which `test-pass.py` shows apart from the owner's own play. A run never passes a row;
  it may count toward accepting one, marked as shown by a run ([tests that accept themselves](accepting-tests.md), TA8).

## Where the results show (card 8)

- **A Companion plugin, "Game runs"** (the owner's idea; agent's lean, since a Companion feature not everyone needs joins a plugin,
  phobos-companion `docs/plugins.md`): one page with each run kind, when it last ran, what it found, its pictures through
  `PictureCompare`, and Accept and Flag; it starts no game itself before the owner says so in the plugin's own settings. Signed with
  the owner's plugin key when that key exists.
- **The night summary** gains one line per run, and **Home** a note when a run found something.

## Slices

1. The run harness in the Framework, `game-runs` in phobos-modkit (the picture run moved onto it, with its own data folder), and
   GR1 with its gate note, night-queue step and release refusal.
2. GR2 (needs the kit's measuring and GR3's screens; the pseudo-language pass with it).
3. GR3 and GR4, with the Companion plugin's first page.
4. GR6, after the owner picks the save to copy.
5. GR5, GR7 and GR8.

## The design rule's questions

These runs are tools, not behaviours players meet: the harness does nothing without its launch argument, so the designs rule's
questions are answered for the owner. **What it lets them do**: know overnight that our mods start clean, fit their text, look as
they should and run as fast as they did. **What it stops**: nothing in the game; a faulted release, by design (card 3). **How it
changes the work**: faults are found the morning after a change, not in play weeks later. **Who else notices**: players, through
fewer broken releases, and modders reading pictures that match the game. **Risk**: none to a colony; the runs never write the
owner's files (above), so no setting is needed.

## What a next game needs

Its adapter's program (it has one, for `pictures take`), how to give the game its own data folder and only some mods, and a harness
inside the game that understands the run argument: for Project Zomboid a Lua mod reading a command-line option. The kit's side and
the Companion plugin are game-free.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (27 Dec 2026):** GR1 to GR4 are built, and so is the Companion's Game runs page (0.150.0). As it stood on 6 Dec 2026: slice 1
built and run (night 27); **GR3 and GR4 built** (the owner's go of 6 Dec 2026: "The
very latest save should be good enough, and let's proceed with these slices"): the Framework's `screens` kind loads the standard
save and saves a picture of each of 25 screens in `config/game-runs.json`; phobos-modkit 1.197.0 copies the standard save
(`game-runs standard`), compares, accepts, flags and publishes. Slice 1: the run harness in D'thorga Framework (`GameRuns`,
`-dthorga-run=KIND:FOLDER`, unreleased), phobos-modkit 1.194.0's `game-runs` with its log guard, GR1's start-up check
(`scripts/game-runs.py`, the advisory gate step "game runs", the night step `take --kind startup --stale --apply`, and the
Workshop upload's refusal), and the picture run on a data folder of its own under the same guard. Its first run is night 27, after
the owner installs the Framework. **Not built yet from slice 1**: accepting a finding with a reason (until then a finding refuses
that mod's upload until a later run of the same version is clean) and the Companion page (card 8), which reads the results the kit
keeps. Before it, the seed was the UI kit's picture run (Framework 0.475.0, phobos-modkit 1.186.0 to 1.188.0,
`docs/development/archive/ui-kit-2026-12-06.md` item 8). All eight ideas are to be built in time (the owner, 6 Dec 2026: "All of them, I
would like to eventually implement ^ ^"), in the order below.

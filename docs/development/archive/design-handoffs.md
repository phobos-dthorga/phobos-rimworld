# Design handoffs: from a slice on the Designs page to a session in VS Code (19 Dec 2026)

**Status (22 Dec 2026):** every slice is built. Slice `ho-s1` is **built** (phobos-modkit 1.288.0, the owner's go the same day: "Go ahead with ho-s1
as a new session"): `design-progress handoff ID` gives HO1's prompt and HO2's planning and warning handoffs (the kit's
`docs/design-progress.md`, "The handoff"). Slice `ho-s2` is **built** (phobos-modkit 1.289.0, the owner's go the same day: "Go
ahead with ho-s2 as a new session"): a slice's `touches` (HO3) and `design-progress plan`, its ready slices, waves and four clashes
(HO4), with the handoff's parts 4 and 5 reading from `touches` (the kit's `docs/design-progress.md`, "What a slice touches" and "The
plan"). Slice `ho-s3` is **built** (phobos-modkit 1.291.0, the owner's go of 19 Dec 2026: "Can ho-s3 be run in unison with ho-s5?
Propose it as a new session if it can then, please"): the git cross-check (HO5), in `plan` and the handoff (the kit's
`docs/design-progress.md`, "The git cross-check"). Its slices are listed in `config/designs/ho.json` (`ho-s1` to `ho-s7`).
**The owner answered all five cards the same day, each as the agent leaned** ([the cards](#the-cards)), and added the IDE add-ons to
how a handoff reaches a session: that is the new slice `ho-s6`. Slice `ho-s5` is **built** (the owner's go of 19 Dec 2026: "Go
ahead with ho-s5 as a new session"): `touches` written by hand on the active lists, in commit 240f656e7, marked built by that
commit as the owner's card `ho-s5-built-where` chose ("Let a slice be built by its commit", 20 Dec 2026; phobos-modkit
1.292.0). **`ho-s4` has its go** (the owner, 20 Dec 2026: "If you could propose the next lot of following work as new sessions")
and is split in two pieces: **`ho-s4.1` is built** (phobos-modkit 1.295.0), the handoff queue of HO7 in the kit, `design-progress
queue-add`, `queue-list`, `queue-take` and `queue-brief`, one file per handoff in Companion's `handoffs` folder (the kit's
`docs/design-progress.md`, "The handoff queue"); **`ho-s4.2` is built** (D'thorga Companion 0.202.0), the Designs page of HO6
to HO8: Hand off with Copy and Save to the queue, Run together, and Ask a session about these ([HO8](#ho8-the-companions-page)).
The same kit version says `plan`'s same-mod clash once per mod, rather than on nearly every row. **`ho-s6` is planned** (20 Dec
2026, [HO9](#ho9-the-handoffs-view-in-the-editors-ho-s6)); **the owner answered its four cards the same day** (`ho-ide-`, three as
the agent leaned, and Claude Code's own panel rather than a terminal), and it is **built** (the owner's go, 22 Dec 2026: "Go ahead
with ho-s6 as a new session"): `ho-s6.1` in phobos-modkit 1.306.0, the language server's three requests and VS Code's Handoffs
view, Start in Claude Code included; `ho-s6.2` in 1.307.0, Visual Studio's D'thorga: Handoffs window
([HO9](#ho9-the-handoffs-view-in-the-editors-ho-s6); the kit's `docs/editors.md`, "Handoffs"). **`ho-s7` is built** (the owner's go,
22 Dec 2026: "My starting this session is the go"): phobos-modkit 1.312.0 hands a slice built wholly in another repository to a
session there ([HO10](#ho10-a-slice-built-wholly-in-another-repository-ho-s7)).

**The answer first.** Each slice on D'thorga Companion's Designs page gets a **Hand off** button. It gives a ready prompt the
owner pastes into a session here, naming the slice, its records and rows, what it still waits on, the rules files to read and the
claims to take. A **Run together** view sorts the slices that are ready into **waves** that can be built side by side, and says
where two would clash: one comes after the other, both raise the same mod's version, or both change the same files. **All of that
is deterministic**, read from the slice lists, the claims board, the products and git. **Only one question needs judgement**:
whether two slices' designs agree in meaning. That one goes to a session through Companion's existing **Ask a session** button,
never into a number on the page.

Labels: **[O]** the owner's words or choice; **[A]** the agent's proposal, for the owner to revise; **[C]** read in the kit's, the
Companion's or this repository's files on 19 Dec 2026; **[I]** the agent's inference. Cards: `config/decisions.json`, ids `ho-`.

## Read this first

- **No AI is needed for the handoff or the waves** [A]. They are filled from data that already exists, so they are always the
  same for the same lists, and cost nothing to run.
- **"Do these mesh?" is a reading, not a fact** [A]. The page never shows a session's or an AI's reading as a mark or a count. It
  shows it as an answer someone gave, with the date.
- **A clash found from `touches` is only as good as the `touches` written** [I]. A slice planned before its code exists guesses
  which files it will change. The git cross-check (HO5) finds a wrong guess only after a neighbouring slice is built.
- **The handoff never starts a session by itself** [A]. The owner pastes it or gives it, as now. Companion never presses anything
  in VS Code (the shared rule: never control the owner's mouse or keyboard). **An Ask a session note is to take the same route**
  (the owner, by card, 23 Dec 2026: "Claude Code's panel first"; [seven things](companion-seven-things.md), CG36): filled in, not sent.
- **Game-free** (the shared rule, 22 Nov 2026): the format and the reader go in phobos-modkit, the buttons in D'thorga Companion;
  a game's repository holds data only.

## What the owner asked [O]

The owner, 19 Dec 2026, of the new Designs page: "I think it could really benefit though too from the ability to propose handoffs
where I can just simply give you those here in VS Code. It could even perhaps tell you where certain slices might not mesh with
others, what slices you can run in unison with others, etc. all as well. The only thing I'm unsure about is whether it would
require the AI features of Companion, or if it could be done deterministically, or even a mix thereof."

The agent answered in chat the same day that it could be done almost entirely deterministically, with the meaning check handed
to a session. The owner asked for this record and its cards.

## What there is today [C]

| What | Where | What it gives a handoff |
| --- | --- | --- |
| Slice lists | `config/designs/*.json`, read by `design-progress list --json` (kit `docs/design-progress.md`) | Each slice's records, rows, `go`, `after`, `waits`, `tests`, `built`; and in `waitsFor`, each wait as an object with `owner` and `done` |
| Cards and picks naming a slice | `slices` on cards and picks (kit 1.284.0) | The cards and picks still open for a slice, and those answered and waiting to be acted on |
| Rules kept beside their work | The root `AGENTS.md` names seven folder rules files and which work each covers | Which rules a session must read before a slice's work |
| Claims board | `claims list` (kit) | What other sessions hold right now: versions and files |
| Products | `config/products.json`, `products list` (kit) | Each mod's folder, so a path tells which mod it belongs to |
| What a built slice changed | `changes` (kit) finds the commit that wrote a changelog entry, and so its files | The real files of every slice already built |
| Ask a session | Companion's `AskSession.svelte` (0.130.0; Companion's AI answers there since 0.144.0, where agent sessions are off) | A question about a part of a page, heard by the next session at its start, or answered by the chosen AI |

**Missing:** a slice not yet built names no files and no mods, so nothing can say two planned slices will touch the same code.

## The design

### HO1. The handoff prompt

`design-progress handoff ID` (kit) writes one prompt for one slice [A]. It holds, in this order:

1. **What to build**: the slice's ID and name, its project's title, and its records with their rows (`docs/development/vehicle-low-loader.md`, rows LL7, LL13, LL14).
2. **Where it stands**: each wait from `waitsFor`, cleared or not. A slice in `after` shows as built, with its version, or not built.
3. **The cards for it**: open cards by id and question; answered cards to act on first, with the owner's answer.
4. **What to read first**: the rules files whose folders its `touches` fall in (HO3), read from the root `AGENTS.md`'s list, and
   `external/phobos-modkit/rules/every-session.md`'s table rows its work needs (designs, changelogs, words).
5. **What to claim**: the list file (`config/designs/ll.json`), each mod's next version as products and changelogs give it, and
   the files in `touches`.
6. **What finishing means**: the slice marked built in the commit that builds it, named as `slice ID` in the changelog entry's
   opening paragraph (DP7), the gate before the commit, the owner told of any setting added or changed.

It is plain Markdown text. `--json` gives the same parts as fields, for Companion [A].

### HO2. A handoff for a slice that is not ready

A slice with a wait still open (no go, a card unanswered, a slice before it not built) is never refused outright. **The owner's
answer to card `ho-blocked`** (19 Dec 2026, as the agent leaned) [O]:

- **No go yet: a planning handoff.** The prompt asks the session to plan the slice and write its cards, never to build it. A missing
  go means the owner has not agreed to the work.
- **A go, with other waits open: warn and hand off.** The prompt opens with what is not cleared, in bold, and tells the session to
  stop at that point. An open card means the work can begin up to the card.

The button says which of the two it gives ("Hand off to plan", "Hand off") [A].

### HO3. What a slice touches

A new optional field on a slice and on a piece, `touches`: the folders and files it changes, as paths in its repository (`src/PhobosFramework.Vehicles/Hold/`, `mods/PhobosVehicles/Defs/`) [A].

- **The mods it raises follow from its paths**: the kit maps a path to its product by the products' folders, so no separate
  `mods` field is needed.
- **A slice in another repository** names it as `built` does: `{"repository": "phobos-companion", "path": "src/lib/designs/"}`.
- **A shared system may be named by its own record instead of a path**, as `"record: docs/development/machine-systems.md"`,
  for work that touches a model many slices share. Two slices naming the same record clash as files do.
- **Written by hand, checked against git** (the owner's answer to card `ho-touches`, 19 Dec 2026, as the agent leaned) [O]: a
  session writes `touches` when it plans a slice, and HO5 reports where git shows the guess was wrong.

### HO4. Waves: what can run together

**Built as designed** (phobos-modkit 1.289.0), with three agent choices for the owner to revise [A]: a same-mod clash never
splits a wave (the sessions share one version); a claim held now is shown but never moves a slice; and "ready" is the handoff's
"build" mode, so an open pick or a list's own `waits` words hold a slice back as an open card does.

`design-progress plan` (kit) reads every list, **across every repository on the PC that has lists** (the owner's answer to card
`ho-across-repositories`, 19 Dec 2026, as the agent leaned) [O], and gives [A]:

- **Ready**: firm slices not built, with a go, every `after` built, and no open card.
- **Waves**: the ready slices sorted so that two in one wave never clash. A slice whose `after` is in a wave goes in a later
  wave, so the waves also show what comes next once the first is built.
- **Clashes**, each with its reason, of four kinds:

| Clash | How it is found | What the page says |
| --- | --- | --- |
| One comes after the other | `after` | "Build ll-s1 first" |
| Same mod | Both slices' `touches` map to one product | "Both raise D'thorga Vehicles: one after the other, or one shared version" |
| Same files | Their `touches` overlap: one path inside the other | "Both change `src/PhobosFramework.Vehicles/Hold/`" |
| Held now | A claim on the board covers a slice's list file, a path in its `touches` or its mod's next version | "Held by Six picks applied, 24 min" |

Same-mod is a soft clash: two slices may still share one version (the shared rule: a batch shares a version). Same-files is a
hard one. The waves are worked out by a simple greedy sort, in the order the lists are planned [A]. The best sort is not needed
for a handful of slices.

### HO5. The git cross-check

**Built as designed** (phobos-modkit 1.291.0), with four agent choices for the owner to revise [A]: every changelog line naming the
slice counts, `toward slice ID` too, not only the built version's; what any build changes is left out (the changelog, the slice's
own list, a submodule's pin, and the version files `config/maintained-constants.json` lists, though the kit itself has no such
list, so its version files show); "a built neighbour" is every built slice in the repositories read, not only the project's; and
the answers are kept in the kit's cache (12.7 s cold on this repository, 0.3 s after).

For each slice already built, the kit reads which files its commits changed (through `changes`, which finds the commit by the
changelog entry naming `slice ID`) [A].

- **A built slice whose `touches` missed a file it changed is reported**, never refused: the list was a plan.
- **A planned slice whose `touches` overlap what a built neighbour changed** is shown the overlap, so a guess can be corrected.
- **Where a slice has no `touches`**, the page says so, and treats it as clashing with nothing it can know, never as safe.

### HO6. Do these slices mesh? (judgement)

What no list can say: whether two slices' designs agree, such as the submarine's air plant assuming something the machine model's
next step changes [I].

- **The Run together view has an "Ask a session about these" button** beside a wave and beside a clash. It is Companion's existing
  **Ask a session** (`AskSession.svelte`), with the slices' IDs, records and rows as its text [A]. **It works as Ask a session does
  everywhere** (the owner's answer to card `ho-mesh-check`, 19 Dec 2026, as the agent leaned) [O]: a session where agent sessions
  are on, Companion's chosen AI where they are off.
- **The reading is kept as a screen note's answer**, with its date, as every Ask a session is now [C]. It never changes a wave or
  a mark.

### HO7. How the prompt reaches a session

**Copy and a queue** (the owner's answer to card `ho-delivery`, 19 Dec 2026, as the agent leaned) [O], **"We could perhaps make use
of our IDE plugins as well"** [O]:

- **Copy**: the button copies the prompt, and the owner pastes it into a session.
- **The queue**: the button also saves the handoff in Companion's own folder. The session-start hook lists queued handoffs, as
  `screen-notes brief` does for notes, and the owner says "take handoff ho-s1" or similar. A session that takes one marks it
  taken, so the claims board and the page can show who has it [A]. A handoff given while VS Code is closed is not lost.
- **The IDE add-ons** (slice `ho-s6`) [A]: the kit's **D'thorga Editor Link** for VS Code (`editors/vscode`, kit 1.182.0) already
  has a D'thorga side bar with a "Here" view, and talks with Companion through small files in Companion's folder
  (`editors/following.json`, `open.json`; kit `docs/editors.md`) [C]. It gains a **Handoffs** view beside "Here": the queue, newest
  first, each with **Copy**, **Open the record** at its rows, and **Mark taken**. The Visual Studio add-on (`editors/visualstudio`)
  gets the same list where its own panel allows. **Neither starts a session or types into one by itself** (the shared rule: never
  control the owner's mouse or keyboard); whether a button may open a terminal running a session with the prompt is for the
  owner to say when `ho-s6` is planned [A]. **The owner's answer to card `ho-ide-start-session`** (20 Dec 2026) [O]: in Claude
  Code's own panel, the prompt filled in and never sent ([HO9](#ho9-the-handoffs-view-in-the-editors-ho-s6)).

### HO8. The Companion's page

**Built as designed** (D'thorga Companion 0.202.0), with five agent choices for the owner to revise [A]: Hand off sits in the
slice's own cell and opens the prompt under its row, one at a time; Run together shows the waves in place of the projects while
it is on; a claim held now gets no Ask a session, as it is not a question of meaning; Save to the queue shows only where agent
sessions are in use, as every feature for them does; and a mod raised by two or more ready slices is said once at the top.

On the Designs page [A]:

- **Each firm slice's row gets Hand off**, greyed with its reason where HO2 refuses.
- **A Run together switch** at the top shows the waves across every project, one block per wave, each slice with its project,
  and each clash as a line under the slice it holds back.
- **Dark theme**, as every Companion page; a clash carries its words, never a colour alone.
- **Only shows and copies**, never writes a list, a card or a claim [A], as the Designs page now.

### HO9. The Handoffs view in the editors (`ho-s6`)

**Built as planned** (phobos-modkit 1.306.0 and 1.307.0; planned 20 Dec 2026, its go given 22 Dec 2026: "Go ahead with ho-s6 as a
new session" [O]), with five agent choices for the owner to revise [A]: in VS Code the actions are rows of their own under each
handoff, the newest opened, as well as small icons, so nothing small has to be hit; a handoff's rows written as a range
(`LC7-LC14`) are each found, as many lists name them so; a row is looked for as a heading, then as a line that begins with it (a
table's row), then anywhere; the menu of every D'thorga action names the handoffs too; and Visual Studio's Taken is a button that
lists them, as its window cannot fold. Read for the plan [C]: the kit's `editors/vscode/src/here.ts` and `extension.ts`
(the "Here" view is a tree of rows, each a button, filled from the language server's `dthorga/here`; `companionFolder()` already
finds Companion's folder), `editors/visualstudio/HereWindow.cs` (the D'thorga: Here window, Remote UI sections of buttons),
`python/phobos_modkit/design_queue.py` and the kit's `docs/design-progress.md`, "The handoff queue" (one `<id>.json` per handoff
in Companion's `handoffs` folder; `queue-list`, `queue-take`).

**What it shows** [A]:

- **A Handoffs view in VS Code's D'thorga side bar**, below "Here". One row per handoff not taken, **newest first**: the slice's ID
  and name, its repository, "plan" or "build", and how long ago it was queued. A build handed off with a warning says so on its
  row, with its `stops` in the tooltip. Under the open ones, a closed **Taken** group with the last ten taken and who took them.
- **Each row's buttons**: **Copy** (the prompt to the clipboard), **Open the record at its rows**, and **Mark taken**. Clicking
  the row itself opens the prompt as a read-only Markdown page, so it can be read before it is given. The same three are on the
  row's right-click menu, and in a quick pick from the view's title, for the keyboard.
- **Nothing queued** shows one line: "Nothing queued: Hand off on D'thorga Companion's Designs page saves one here".
- **The Visual Studio add-on gets the same list in a window of its own, D'thorga: Handoffs** (the owner's answer to card
  `ho-ide-visual-studio`, 20 Dec 2026, as the agent leaned) [O], opened from the D'thorga toolbar and Extensions, D'thorga, and
  dockable beside D'thorga: Here: rows of buttons with the same three actions; the prompt opens as a Markdown file in Visual
  Studio's editor.
- **Neither add-on starts a session or types into one by itself** (the shared rule: never control the owner's mouse or keyboard).
- **Start in Claude Code**, in VS Code only (the owner's answer to card `ho-ide-start-session`, 20 Dec 2026: "Yes, in Claude Code's
  own panel") [O]: a fourth button opens Claude Code's VS Code panel with the prompt filled in **but not sent**; the owner reads
  it and presses Enter. **The extension allows it** (read 22 Dec 2026 in the installed Claude Code extension, version 2.1.353:
  its manifest and its link handler) [C]: a link `vscode://anthropic.claude-code/open?prompt=TEXT` opens a **new** Claude Code
  panel with the text in its input box, unsent, under its own notice "Prompt from an external link. Review it before you send it"
  (over 1,000 characters, it adds that the owner should scroll to review it all). It drops hidden characters (zero-width, bidi
  and tag characters) and squeezes runs of two or more blank lines to one, so the prompt arrives a little tidied [C]. Given a
  `session=` whose panel is already open, it does not apply the prompt and says to enter it manually [C], so **the button never
  passes `session`** [A]. None of its published commands takes a prompt [C]; the link is the way in.
  - **How the button asks** [A]: `vscode.env.openExternal` on that link, the prompt percent-encoded (`encodeURIComponent`),
    which VS Code hands to the extension's own handler. **A long handoff arrives whole** (measured 22 Dec 2026 in VS Code 1.151.1,
    in a separate profile, with a stand-in that reads the link as Claude Code 2.1.354 does) [C]: the longest prompt queued,
    11,453 characters, and a made-up one of 64,253. Inside VS Code the link never goes through Windows' command line. **Claude Code
    decodes the prompt a second time and ends it at `&session=` or `&windowId=`** [C], so the button encodes those, and any `%41`
    in the text, twice; the kit's tests hold it to that. The first time, VS Code asks whether Claude Code may open the link [C].
  - **The link is the extension's own, not a promise** [I]: it is not in the commands list, and a later version may change it.
    The button is shown only when the extension is installed (`vscode.extensions.getExtension("anthropic.claude-code")`), and
    if the link opens nothing, Copy stands. **Where it cannot, the button is left out and Copy stands**, as the card said; it
    never falls back to typing into the panel or a terminal. Visual Studio has no Claude Code, so it keeps Copy.

**How it works** [A]:

- **One reader, in the kit** (the shared rule: one place): the language server gains three requests, `dthorga/handoffs` (the
  list, as `queue-list --all --json` gives it), `dthorga/takeHandoff` (as `queue-take`) and `dthorga/handoffRecord` (each record
  of the slice with the line of each row). Both add-ons ask the server; neither reads or writes a handoff's file itself, as the
  Companion calls `queue-add` rather than write one.
- **Open the record at its rows**: the server reads the slice's `records` and `rows` from its list now, not from the handoff, and
  finds each row's heading (`### HO7.`), else the first line naming the row; it opens the first row's line, with every row in a
  pick when there are several. The record is found in the handoff's repository by the games list, so a repository not open in
  the editor still opens.
- **Fresh without polling**: each add-on watches the `handoffs` folder for a file added or changed and asks again; the server reads
  the folder only then. The folder holds a handful of small files, so a read should cost milliseconds [I]; no figure is measured.
- **The session that gets it marks it taken** (the owner's answer to card `ho-ide-copy-takes`, 20 Dec 2026, as the agent leaned)
  [O]: Copy, and Start in Claude Code, put one first line above the prompt naming the handoff's id and telling the session to run
  `design-progress queue-take ID --by "<its own name>"` before anything else. Copying changes nothing in the queue, so a copy never
  pasted stays open.
- **Mark taken writes a fixed name, in one click** (the owner's answer to card `ho-ide-taken-by`, 20 Dec 2026, as the agent leaned)
  [O]: "the owner, in VS Code" or "the owner, in Visual Studio", with nothing to type.
- **No setting** [A]: the view only reads the queue and marks a handoff taken, which `queue-take` already does; nothing of the
  player's is at risk and the game never reads it. Its order and the ten taken shown are agent choices, for the owner to revise.

**Its pieces** [A], both in phobos-modkit, one version each:

| Piece | What it builds | Where |
| --- | --- | --- |
| `ho-s6.1` | The server's three requests, with tests on a synthetic queue and record; VS Code's Handoffs view, its buttons (Start in Claude Code where the extension allows), its folder watch | `python/phobos_modkit/lsp/`, `design_queue.py`, `editors/vscode/`, `docs/editors.md`, `docs/design-progress.md` |
| `ho-s6.2` | Visual Studio's list, asking the same three requests | `editors/visualstudio/`, `docs/editors.md` |

`ho-s6.2` comes after `ho-s6.1`, as it asks what `ho-s6.1` adds to the server. The agent's checks are a build of the `.vsix` and of
the Visual Studio add-on, and the server's unit tests; how either looks in an editor is the owner's to say.

### HO10. A slice built wholly in another repository (`ho-s7`)

**Designed and built 22 Dec 2026** (phobos-modkit 1.312.0; the kit's `docs/design-progress.md`, "A slice built wholly in another
repository"). Found while planning [D'thorga Companion's own speed](../tools-and-code/companion-speed.md), whose
every slice is built in phobos-companion or phobos-modkit.

- **What was wrong before** [C, the kit's `design_progress.py`]: a handoff takes its repository and its gate from the repository its
  list is in (`gate_of(root)`; "A handoff for a session in {repository}"). So a slice whose `touches` all lie elsewhere is handed
  to "a session in phobos-rimworld", told to run `python scripts/check-all.py`, and told to name the slice "in a mod's opening
  paragraph". `ho-s4.2` and `ho-s6` were such slices, and were built by sessions that knew better.
- **HO10** [A]: where every path in a slice's or a piece's `touches` names one other repository, the handoff says **"for a
  session in"** that repository; gives **that repository's gate**, read from its `AGENTS.md` as now; says its changelog is that
  repository's `CHANGELOG.md`, with `slice ID` in the version's opening paragraph as the gate's step expects; and adds its release
  rule where it releases on GitHub (the shared rule: agents publish). **The list is still marked built here**, in this
  repository, and the handoff says so as a second, small commit, with this repository's gate for it.
- **Mixed slices** (some paths here, some there, as `sub-yd-s8`) stay handed to a session here, as now, and part 4 keeps telling
  it to read the other repository's `AGENTS.md` [C].
- **The queue** names the other repository as the handoff's own, so the editors' Handoffs view lists it under the right one.
- **Where the other repository is not on the PC**, the handoff says so and names this repository's gate only [A].

Settled while building it, each an agent choice for the owner to revise [A]:

- **A planning handoff stays here**, even for a slice built elsewhere: its record, cards and list are here.
- **A piece asked for by its ID is handed off alone** when its own paths all lie in one other repository and its slice's do not
  (`sp-s5.2` is one). A slice spread over two other repositories stays here.
- **The other repository is read from its own checkout first**, on the games list, and from a submodule here only when there is no
  other: a pin can be versions behind, and the session works in the checkout. The second commit moves the pin.
- **Its release rule is the sentence of its `AGENTS.md` that begins "Tag each version" or "Tag each release"**, quoted, with the
  shared rule beside it.
- **A queued handoff also keeps the repository its list is in** (`listRepository`), so Open the record still finds the rows.

No setting, and nothing of a player's at risk: it changes only the words of a prompt.

## Slices of this design

Listed in `config/designs/ho.json` [A]:

| Slice | What it builds | Waits on |
| --- | --- | --- |
| `ho-s1` | `design-progress handoff ID` in the kit (HO1, HO2), with tests on synthetic lists | Built: phobos-modkit 1.288.0 |
| `ho-s2` | The `touches` field (HO3) and `design-progress plan`: ready, waves, clashes (HO4) | Built: phobos-modkit 1.289.0 |
| `ho-s3` | The git cross-check (HO5) | Built: phobos-modkit 1.291.0 |
| `ho-s4` | Companion: Hand off, Run together, and Ask a session about these (HO6, HO8), with Copy and the queue (HO7), in two pieces: `ho-s4.1` the queue in the kit, `ho-s4.2` the Designs page | Built: `ho-s4.1` in phobos-modkit 1.295.0, `ho-s4.2` in D'thorga Companion 0.202.0 |
| `ho-s5` | `touches` on the active lists: the submarine, world industry, faction attacks, low loader, machine model and Fossor | Built: commit 240f656e7 (the lists) and phobos-modkit 1.292.0 (a slice built by its commit) |
| `ho-s6` | The queue in the IDE add-ons: a Handoffs view in D'thorga Editor Link for VS Code, and the same list in the Visual Studio add-on (HO7, HO9), in two pieces: `ho-s6.1` the server and VS Code, `ho-s6.2` Visual Studio | Built: `ho-s6.1` in phobos-modkit 1.306.0, `ho-s6.2` in 1.307.0 |
| `ho-s7` | A slice built wholly in another repository is handed to a session there, with that repository's rules, gate, changelog and release rule (HO10) | Built: phobos-modkit 1.312.0 |

## The four questions

Asked of a tool for the owner rather than a game behaviour, but answered anyway (`designs.md`):

- **What it lets the owner do:** hand a slice to a session in one paste, and start several sessions at once knowing they will not
  collide.
- **What it stops:** a session starting a slice whose go or cards are missing; two sessions raising the same version or changing
  the same files; a handoff that forgets the rules file or the claim.
- **How it changes the way they work:** the owner picks work from the Designs page, not from memory, and a session starts from a
  prompt that already holds what it would otherwise look up.
- **What else notices:** the claims board (what a handoff tells a session to claim), Ask a session (the meaning check), and the
  session-start hook (it lists the queue), and D'thorga Editor Link in VS Code and Visual Studio (`ho-s6`, HO9).

No setting: it puts nothing of the player's at risk, and the game never reads it.

## Performance

`handoff` reads one list and the cards it already reads for `list`. `plan` reads every list, the claims board and products. The
cross-check reads git once per built slice, through `changes`, which the gate already runs. Companion asks when the page opens
and when a repository changes, as for `list` [A]. No figure is measured yet.

## The cards

**Four cards for `ho-s6`**, asked and answered 20 Dec 2026 [O]; the cards are removed from `config/decisions.json`:

| Card | The question | The agent's lean | The owner's answer |
| --- | --- | --- | --- |
| `ho-ide-start-session` | May a button the owner presses start a session with the prompt? | Yes, in VS Code only: a terminal running Claude Code, the prompt as its first message, started directly, never typed | **Yes, in Claude Code's own panel**: filled in, not sent; Copy where the extension cannot |
| `ho-ide-copy-takes` | When a handoff is copied from the editor, who marks it taken? | The session: Copy puts a first line telling it to take the handoff by its id, under its own name | As leaned: the session that gets it |
| `ho-ide-taken-by` | What name does Mark taken write? | A fixed one: "the owner, in VS Code" or "the owner, in Visual Studio", in one click | As leaned: a fixed name, one click |
| `ho-ide-visual-studio` | Where does the list go in Visual Studio? | A window of its own, D'thorga: Handoffs | As leaned: a window of its own |

The owner answered the first five on 19 Dec 2026, each as the agent leaned [O]; those cards are removed from `config/decisions.json`.

| Card | The question | The owner's answer |
| --- | --- | --- |
| `ho-delivery` | How does a handoff reach a session? | Copy and a queue: "We could perhaps make use of our IDE plugins as well" (slice `ho-s6`) |
| `ho-blocked` | What does Hand off do for a slice that is not ready? | A planning handoff when the go is missing; otherwise warn and hand off |
| `ho-touches` | How does a slice say what it touches? | Written by hand, checked against git |
| `ho-mesh-check` | Who answers "do these mesh"? | Ask a session as it is now: a session, or Companion's AI where sessions are off |
| `ho-across-repositories` | Does Run together plan one repository or all? | Every repository on the PC |

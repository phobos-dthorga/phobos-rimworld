# Design handoffs: from a slice on the Designs page to a session in VS Code (19 Dec 2026)

**Status (19 Dec 2026):** design only; nothing is built. Its slices are listed in `config/designs/ho.json` (`ho-s1` to `ho-s5`),
and five cards wait for the owner (`ho-` in `config/decisions.json`). Every slice waits for a go.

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
  in VS Code (the shared rule: never control the owner's mouse or keyboard).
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

A slice with a wait still open (no go, a card unanswered, a slice before it not built) is not refused outright [A]. Card
`ho-blocked` decides between:

- **Warn and hand off**: the prompt opens with what is not cleared, in bold, and asks the session to stop at that point.
- **Refuse**: no prompt until every wait is cleared.
- **Offer a planning handoff instead**: a prompt that asks the session to plan the slice and write its cards, not build it.

The agent leans to the third where the go is missing, and the first otherwise. A missing go means the owner has not agreed to the
work. An open card means the work can begin up to the card.

### HO3. What a slice touches

A new optional field on a slice and on a piece, `touches`: the folders and files it changes, as paths in its repository (`src/PhobosFramework.Vehicles/Hold/`, `mods/PhobosVehicles/Defs/`) [A].

- **The mods it raises follow from its paths**: the kit maps a path to its product by the products' folders, so no separate
  `mods` field is needed.
- **A slice in another repository** names it as `built` does: `{"repository": "phobos-companion", "path": "src/lib/designs/"}`.
- **A shared system may be named by its own record instead of a path**, as `"record: docs/development/machine-systems.md"`,
  for work that touches a model many slices share. Two slices naming the same record clash as files do.
- Card `ho-touches` asks whether it is written by hand, worked out from git only (HO5), or both.

### HO4. Waves: what can run together

`design-progress plan` (kit) reads every list, across every repository on the PC that has lists (card `ho-across-repositories`),
and gives [A]:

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

For each slice already built, the kit reads which files its commits changed (through `changes`, which finds the commit by the
changelog entry naming `slice ID`) [A].

- **A built slice whose `touches` missed a file it changed is reported**, never refused: the list was a plan.
- **A planned slice whose `touches` overlap what a built neighbour changed** is shown the overlap, so a guess can be corrected.
- **Where a slice has no `touches`**, the page says so, and treats it as clashing with nothing it can know, never as safe.

### HO6. Do these slices mesh? (judgement)

What no list can say: whether two slices' designs agree, such as the submarine's air plant assuming something the machine model's
next step changes [I].

- **The Run together view has an "Ask a session about these" button** beside a wave and beside a clash. It is Companion's existing
  **Ask a session** (`AskSession.svelte`), with the slices' IDs, records and rows as its text [A]. Card `ho-mesh-check` asks
  whether it may also be answered by Companion's chosen AI where agent sessions are off, as Ask a session already is everywhere.
- **The reading is kept as a screen note's answer**, with its date, as every Ask a session is now [C]. It never changes a wave or
  a mark.

### HO7. How the prompt reaches a session

Card `ho-delivery` decides [A]:

- **Copy**: the button copies the prompt, and the owner pastes it here.
- **A handoff queue**: the button saves the handoff, and the session-start hook lists queued handoffs, as `screen-notes brief`
  does for notes. The owner then says "take handoff ho-s1" or similar.
- **Both**: copy, and keep it in the queue until a session marks it taken.

The agent leans to **both**. Copy is what the owner asked for. The queue means a handoff given while VS Code is closed is not lost,
and the claims board can show which handoff a session took.

### HO8. The Companion's page

On the Designs page [A]:

- **Each firm slice's row gets Hand off**, greyed with its reason where HO2 refuses.
- **A Run together switch** at the top shows the waves across every project, one block per wave, each slice with its project,
  and each clash as a line under the slice it holds back.
- **Dark theme**, as every Companion page; a clash carries its words, never a colour alone.
- **Only shows and copies**, never writes a list, a card or a claim [A], as the Designs page now.

## Slices of this design

Listed in `config/designs/ho.json` [A]:

| Slice | What it builds | Waits on |
| --- | --- | --- |
| `ho-s1` | `design-progress handoff ID` in the kit (HO1, HO2), with tests on synthetic lists | A go; card `ho-blocked` |
| `ho-s2` | The `touches` field (HO3) and `design-progress plan`: ready, waves, clashes (HO4) | A go; `ho-s1`; cards `ho-touches`, `ho-across-repositories` |
| `ho-s3` | The git cross-check (HO5) | A go; `ho-s2` |
| `ho-s4` | Companion: Hand off, Run together, and Ask a session about these (HO6, HO8), and how the prompt reaches a session (HO7) | A go; `ho-s1`, `ho-s2`; cards `ho-delivery`, `ho-mesh-check` |
| `ho-s5` | `touches` on the active lists: the submarine, world industry, faction attacks, low loader, machine model and Fossor | A go; `ho-s2` |

## The four questions

Asked of a tool for the owner rather than a game behaviour, but answered anyway (`designs.md`):

- **What it lets the owner do:** hand a slice to a session in one paste, and start several sessions at once knowing they will not
  collide.
- **What it stops:** a session starting a slice whose go or cards are missing; two sessions raising the same version or changing
  the same files; a handoff that forgets the rules file or the claim.
- **How it changes the way they work:** the owner picks work from the Designs page, not from memory, and a session starts from a
  prompt that already holds what it would otherwise look up.
- **What else notices:** the claims board (what a handoff tells a session to claim), Ask a session (the meaning check), and the
  session-start hook if card `ho-delivery` adds a queue.

No setting: it puts nothing of the player's at risk, and the game never reads it.

## Performance

`handoff` reads one list and the cards it already reads for `list`. `plan` reads every list, the claims board and products. The
cross-check reads git once per built slice, through `changes`, which the gate already runs. Companion asks when the page opens
and when a repository changes, as for `list` [A]. No figure is measured yet.

## The cards

Five cards wait in `config/decisions.json` [A]:

| Card | The question | The agent's lean |
| --- | --- | --- |
| `ho-delivery` | How does a handoff reach a session? | Copy and a queue |
| `ho-blocked` | What does Hand off do for a slice that is not ready? | A planning handoff when the go is missing; otherwise warn and hand off |
| `ho-touches` | How does a slice say what it touches? | Written by hand, checked against git |
| `ho-mesh-check` | Who answers "do these mesh"? | Ask a session as it is now: a session, or Companion's AI where sessions are off |
| `ho-across-repositories` | Does Run together plan one repository or all? | Every repository on the PC |

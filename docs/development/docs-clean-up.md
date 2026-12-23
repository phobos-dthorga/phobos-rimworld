# The documentation clean-up of 23 Dec 2026

**Status (23 Dec 2026):** done for this repository and for D'thorga Companion's reader pages; phobos-modkit's own tool pages were
not rewritten. Page budgets are in the gate. Ten chapter pictures wait for a night run, and a list of lines that looked wrong waits
for somebody to check them against the code ([the list](docs-clean-up-findings.md)).

The owner asked (23 Dec 2026) for the documentation of phobos-rimworld, D'thorga Companion and phobos-modkit to be "cleaned-up
again": "far too many words spread thinly across far too many, disparate and individual documents", to be made "more readable and
graspable by the player and your average modder".

## Read this first

- **The reader pages were dense, not padded.** Tightening without losing a fact took about 6% off the player guide and the modder
  pages, not half. The gain is in shape: steps as numbered lists, comparisons as tables, six gotchas at the top, a five-minute
  version on each mod's main page. Cutting deeper means dropping facts, which the owner was offered and did not choose.
- **The bulk was in the development records**: 323 live records and about 2.06 million words, some 180 of them written in December.
  38 finished ones moved to the archive; 284 stay live.
- **A page now has a word budget.** A commit that takes a reader page over its number fails the gate
  ([how](#the-budget-that-keeps-it)).
- **Nothing a game loads changed.** No Def, text, picture or line of code; no mod's version moved.

## What the owner chose

Three questions were put by card; every option offered is listed. The owner took the agent's lean each time.

| Question | Options offered | Chosen |
| --- | --- | --- |
| How deep to cut the player guide | **Tighten, and add a five-minute version** to each mod's main page (no fact lost, no page renamed) · Cut deep, 40 to 50%, dropping what a screen says for itself · Tighten only | Tighten, and add a five-minute version |
| What to do with development records | **Archive the finished ones**, unchanged · Archive, and cap the size of new records by a shared rule · Leave them alone | Archive the finished ones |
| How to stop pages growing back | **A budget in the gate**: size after this pass plus a quarter, a failing check · A budget as a report only · No budget | A budget in the gate |

## What was done

| Part | Before | After | Where |
| --- | --- | --- | --- |
| Player guide, 31 chapters over 2,000 words | about 95,400 words | about 90,300 | `docs/player-guide/`, commit `f0af2e1d9` |
| Five-minute versions | none | on 11 main pages | chemistry, factory, farming, medical, patches, radio, submarines, vehicle systems, water tap, weather, working vehicles |
| Modder pages, 8 | about 70,100 words | about 66,200 | `docs/*-modding.md`, `docs/modding/`, commit `78bec2466` |
| Mod READMEs, 4 | about 11,800 words | about 10,900 | Vehicles, Medical, Patches, Chemistry; same commit |
| Development records | 323 live, about 2.06 million words | 284 live, about 1.95 million; 38 archived (107,000 words) | `docs/development/archive/`, commit `56ff5cd14` |
| D'thorga Companion: plugin and architecture pages, 5 | about 31,000 words | about 26,900 | its `docs/`; the two plugin designs kept whole in its `docs/history/` |
| "Untested" labels | in index lines, modder pages and Companion's docs | removed (the shared rule) | both repositories |

**How a page was tightened**, so the next pass can do the same:

1. **Kept**: every step, every figure a reader plans with, every setting and button name (bold), every table row, code block,
   generated block, picture, guide covers line and heading another page links to. The page keeps its file and its title.
2. **Cut**: what a screen says for itself, version and date tags in prose, status paragraphs and build logs, how the code works
   inside where nobody acts on it, anything said twice, idioms, and every "untested" label.
3. **Reshaped**: at most six gotchas open a page, and the rest move beside the step they concern; a paragraph of steps becomes a
   numbered list; a paragraph of comparisons becomes a table.
4. **Checked by script before landing**: no lost generated block, covers line, linked heading, picture or link; no figure that the
   original did not have; the page unchanged in the tree since the draft was started.

**Pages left alone, and why**:

- Guide chapters under 2,000 words: a pilot on four of them changed 3 to 11%, not worth the churn.
- `radio-satellites.md`, `reading-launch-control.md`, `docs/modding/satellite-kit.md`, `stability.md`, `ui-kit.md`, `mistakes.md`
  and the READMEs of D'thorga Framework and Signals and Society: other sessions had work open in them on the day.
- Five records sorted as finished but held back as hard calls: `npc-radio-claude-handoff.md`, `radio-first-look.md`,
  `vehicle-altitude-and-turbines.md`, `vehicle-upgrades-round-two.md`, `vehicle-railcars.md`. 46 more wait on work still open.
- `vehicle-c27j.md` and `vehicle-nutrient-paste.md` are finished but stay live: the upgrade trees check reads their diagrams.
- phobos-modkit's 88 tool pages (about 171,000 words): they are reference pages of the same dense kind, so the same pass would
  take about 6% off. Not done; a budget for them is the cheaper guard.

## The budget that keeps it

The guide's radio pages grew from about 25,000 words (the refresh of 5 Dec 2026) to about 56,000 in 18 days, so a tidy-up alone does
not last.

- **`config/doc-budget.json` gives each reader page a number**: its words on 23 Dec 2026 plus a quarter, rounded up to 50, and never under 600. It holds
  `docs/*.md`, `docs/player-guide/*.md`, `docs/modding/*.md` and `mods/*/README.md`: 95 pages, about 254,000 words.
- **The gate's "doc budget" step fails a commit that takes a page over its number.** Tighten the page first; raise the number by
  hand only when the page truly needs the room, and say why in the commit.
- **Left out, because they grow by their nature**: `docs/player-guide/tested-in-game.md`, `docs/modding/mistakes.md`, the rule
  files, and every development record.
- **Only words a person wrote count**: generated tables, comments and code blocks are free, and so are a table's bars.
- The tool is game-free: `python -m phobos_modkit doc-budget list --root ../../..` from `external/phobos-modkit/python`
  (phobos-modkit 1.317.0 and 1.317.1). D'thorga Companion holds its own pages to it the same way.

## Pictures asked for

Ten chapters open with no picture: client states, towns and neighbours, computers, the harbour, journeys, radio on the road,
trailers, research together, the Billy field kitchen and buying from traders. Their scenes are in
`assets/phobos-previews/requests/night-41-docs.json` (Flux.1-schnell and Z-Image, 1280 by 720, no text generated), as candidates for
the owner to pick. They wait for a night run on the owner's go with the game closed, then go in as the other chapter pictures did
(`docs/player-guide/banners/README.md`). The scenes' wording is the agent's.

## Still open

- **The lines that looked wrong** ([the list](docs-clean-up-findings.md)): about a hundred places where a page disagrees with itself
  or with another page. None was changed, since each needs the code or the Defs read first.
- **A later archive round**: the 46 records waiting on open work, and the five hard calls.
- **phobos-modkit's tool pages and D'thorga Companion's `AGENTS.md`** (about 12,000 words) had no pass.
- **Agent's choices, for the owner to revise**: the 2,000-word line for which chapters were tightened; a quarter as the headroom;
  which pages a budget leaves out; keeping the two plugin designs as whole copies in Companion's history folder.

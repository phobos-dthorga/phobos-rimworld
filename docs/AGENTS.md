# Guides and records

How the player guide and the development records are written, indexed and attributed. A session reads it before writing a guide, a
design record or a research note.

Split from the root `AGENTS.md` on 21 Nov 2026 (the owner's yes: "keep a slimmed-down AGENTS at the root"), every rule moved word
for word; the root's rules apply here too.

## Documentation

- Player guides live in each mod's README and `docs/`; contributor instructions, research, designs and
  records in `docs/development/`, each with its index. Guides lead
  with player actions and match the implemented behaviour; dated records keep their original scope.
- **A design record lives in its subject's folder** (owner, 30 Dec 2026: the design files "need to be cleaned-up, organized, and
  perhaps merged where likewise meets likewise"; the folders and the rules here are the agent's choices, for the owner to revise).
  `docs/development/` holds fifteen subject folders, each with a README that lists its records **in one line each**: the record, its
  date, what it is and its status. Beside the folders stand only the pages kept current for the whole project.
  `scripts/check-doc-index.py` refuses a loose record, an unlisted one and a long line.
  - **Before starting a new record, look in its subject's folder.** A hand-off, a slice's plan or a small addition goes into the record
    it belongs to, as a section; a new file is for a new subject. A record past about 15,000 words is split by part, under a hub.
  - **A file name is a record's name for good**: code comments and changelogs use it, whatever folder it is in. When a record is merged
    or renamed, add the old name to `config/moved-records.json`. `python scripts/check-doc-index.py find NAME` says where one is now.
  - **When its last slice is built, a record goes to the archive in that same commit** (`git mv` to `archive/`, its line moved to the
    archive's index), and what it leaves open goes to `outstanding-work.md` or its slice list. The archive is never edited after, but for a broken link.
  - **Upgrade trees are drawn on one page**, `vehicles/upgrade-trees.md`, by `python scripts/check-upgrade-trees.py --write`.
- **The player guide (`docs/player-guide/`) is the players' front door** (owner's request, 12 Nov 2026): a chapter per mod or
  area, saying what it does today, without version history, illustrated with the mods' own art. A change that alters what a
  player builds, presses or sees updates its chapter in the same commit. Its figures are drawn from shipped textures by
  `python scripts/art/guide_figures.py` (listed in `docs/player-guide/images/figures.json`); redraw them when a texture they use
  changes. The gate checks their sources exist.
- **In 39 of the guide's tables the facts are the script's** (kit 1.183.0 and 1.184.0, the owner's "Go" of 5 Dec 2026): a table
  between `<!-- generated: table NAME -->` and `<!-- end generated -->` has its costs, power, research, weights or defaults filled from
  the Defs by `python scripts/doc-tables.py --write`; its first line says which columns or cells. **Never type a fact into a filled
  cell**: change the Def and run the script. A note of your own goes after `"; "` in the cell, and is kept. A new table with facts
  from the Defs gets an entry in `config/doc-tables.json`; the rule in full is in [`scripts/AGENTS.md`](../scripts/AGENTS.md).
- **The catalogue of fittings is made from the Defs** (owner, 27 Dec 2026: "the full catalogue in the guide would be better";
  [`fittings-catalogue.md`](development/screens-and-first-steps/fittings-catalogue.md)). A new fitting, tune, grade or upgrade, a vehicle's or a building's, in any mod, fails the "doc tables" step until it is
  put in a group in `config/doc-tables.json` (`kind: catalogue`) and `python scripts/doc-tables.py --write` is run. **Never type its line**:
  it is a sentence of the Def's own description.
- **Every reader page has a word budget, and the gate holds it** (owner, 23 Dec 2026, by card: "Budget in the gate", after the
  clean-up in `docs/development/archive/docs-clean-up.md`). `config/doc-budget.json` gives each page of `docs/`, `docs/player-guide/`,
  `docs/modding/` and each mod's README a number; the gate's "doc budget" step fails a commit that takes one over it. **Tighten the
  page first**: move a gotcha beside its step, turn a paragraph into a list or a table, cut what a screen says for itself. Raise the
  number by hand only when the page truly needs the room, and say why in the commit. A new page takes 2,000 words until it has
  a number of its own. `python -m phobos_modkit doc-budget list --root ../../..` (from `external/phobos-modkit/python`) shows which
  pages have least room; generated tables, comments and code blocks are not counted.
- **A mod's main chapter opens with "The five-minute version"** (owner, 23 Dec 2026, by card): what it is, the first steps and
  what bites, in 150 words at most, drawn only from the page, directly after its opening and before its gotchas. Keep it true when
  the chapter changes.
- **A design record's status is one short line at its top** (owner, 17 Nov 2026, after the documentation audit found about thirty records
  opening with "nothing is built" over a build): `**Status (date):**`, saying what is built, what is not and what it waits on, **replaced,
  never added to**, in the change that builds it. The gate holds it to 90 words (30 Dec 2026: many had grown to a page of history, a
  sentence a slice). What a version delivered goes in its changelog; the record keeps only what differs from its design.
  **"Out of date below" under a status names sentences known to be wrong**: mend them when you next work on that record, and take the
  line out.
  `scripts/check-doc-status.py` refuses an opening that says nothing is built while the record records a build, and
  `scripts/check-doc-links.py` checks every `#anchor` against the headings it names.
- **The tie-in register (`docs/development/tie-in-register.md`) is held to the mods by the gate** (owner's question card, 24 Nov
  2026): a change that adds, removes or renames a mod's `IfModActive` folder (or its tie-in assembly folder) edits the register's row
  and its counts in the same commit; `tests/test_tie_in_register.py` fails while a mod's `LoadFolders.xml` and its section disagree.
- **Every bug hunt adds its new faults to [`docs/modding/mistakes.md`](modding/mistakes.md)** (owner, 15 Dec 2026: "add new faults
  to the mistakes page each bug hunt"): each fault another modder could make too, as what you see, why and the fix, in the
  hunt's own commit or its record's. A new kind gets a section and a row in the table at its top; a new case of a known kind
  joins that section. Facts about the game's behaviour are checked against its code first, and said in our own words.
- Diagrams are Mermaid and never Figma (the shared rules); do not suggest or mention Figma's connector either.
- Beyond the shared rule on writing plainly: gotchas at the top, and restate a key detail where it matters again instead of
  "see above".

## Research attribution

- Name the organisation or researchers whose work supports a claim, calculation or design decision, with
  a labelled primary-source link beside the claim: ITU-R recommendations, the ACMA's instruments, the
  WSJT-X authors' papers, Ludeon's announcements, other mod authors. Distinguish authorship from a hosting
  site.
- Separate the source's findings from our inference, simplified models, fictional equipment and authored
  balance. Never imply endorsement. Mark unverified references as unverified; never invent citations;
  never cite figures a design record lists as unverified. Keep citations in text and documentation, never
  in artwork. Repair missing attribution when you meet it.

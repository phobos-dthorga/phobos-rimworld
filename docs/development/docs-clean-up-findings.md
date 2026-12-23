# Lines that looked wrong in the documentation clean-up of 23 Dec 2026

**Status (23 Dec 2026):** every row about this repository's pages was checked against the code or the Defs, and fixed or found right.
D'thorga Companion's 12 rows are left.

While the pages were tightened ([the clean-up](docs-clean-up.md)), these places were noticed where a page disagrees with itself or
with another page, or says something a reader could not follow. Each was left exactly as written.

## Read this first

- **Check the code or the Defs before changing a line**: the page may be right and its neighbour wrong.
- **Take a row out when it is dealt with**, in the commit that fixes it or finds it was right after all.
- **Pages named without a folder are chapters of `docs/player-guide/`.** Section names are as they stood before the clean-up; a
  few moved inside their page.

## D'thorga Companion's pages (12)

**These wait for a session in the phobos-companion repository**, where the pages are; none was checked. Take each out here when it
is dealt with there.

| Page | Where | What looks wrong |
| --- | --- | --- |
| Companion `docs/plugins.md` | "What it asks for, and what that does" | The table has rows for `changes` and `money` but none for `ai`, which two other pages name |
| Companion `docs/plugins.md` | Slice 2, agent's choices | "five minutes a run" reads as every run, while a job runs for its plan's `minutes`, up to 1440 |
| Companion plugin pages | The button's name | **Look at a plugin file** in one page, **Look at a plugin file…** in two |
| Companion `docs/publishing-plugins.md` and `docs/plugins.md` | Signing and publishing | Two ways to sign and publish, with different folders and signer, neither naming the other |
| Companion `docs/plugins.md` and `publishing-plugins.md` | The plugin key | One page said the key "is still to be made"; the other says only signing is missing |
| Companion `docs/plugin-abilities.md` | Slice 7 | An Atlas layer "stays until the Companion closes" in one place; "a press reads it, another takes it away" in another |
| Companion `docs/plugin-abilities.md` | Title | "four more abilities", while the page now holds a fifth |
| Companion `docs/architecture.md` | Top of page | Its `path:line` pointers are "as of 0.69.2", but it describes work up to 0.214.0; the line numbers and counts (129 commands, 41 host modules, 38 page folders, 34 specs, 60 test files) are likely stale |
| Companion `docs/architecture.md` | Folder map | "`companion-core`'s 13 modules", yet the page names well over 13; "41 host modules ... one Rust test file per host module" against "40 host test files" |
| Companion `docs/architecture.md` | Where state lives | `plugins/installed.json` has two rows with different writers and guards |
| Companion `docs/architecture.md` | "Changes and the code viewer" | Its table also holds Updates, System activity and Setup |
| Companion `docs/architecture.md` | Explorer | Names the kit's tool (`rimworld-perf look-serve`), while the gotchas say a page never names a game's tool |

# Lines that looked wrong in the documentation clean-up of 23 Dec 2026

**Status (23 Dec 2026):** a work list; checked against the code row by row since, and a row leaves when it is dealt with. 19 rows.

While the pages were tightened ([the clean-up](docs-clean-up.md)), these places were noticed where a page disagrees with itself or
with another page, or says something a reader could not follow. Each was left exactly as written.

## Read this first

- **Check the code or the Defs before changing a line**: the page may be right and its neighbour wrong.
- **Take a row out when it is dealt with**, in the commit that fixes it or finds it was right after all.
- **Pages named without a folder are chapters of `docs/player-guide/`.** Section names are as they stood before the clean-up; a
  few moved inside their page.

## Player guide (0)

| Page | Where | What looks wrong |
| --- | --- | --- |

## Modder pages (0)

| Page | Where | What looks wrong |
| --- | --- | --- |

## Mod READMEs (7)

| Page | Where | What looks wrong |
| --- | --- | --- |
| `mods/PhobosVehicles/README.md` | gotchas, removal | The scrap list leaves out the Fossor excavator, the Billy field kitchen and the C-27J Spartan, which the page says the mod adds |
| `mods/PhobosVehicles/README.md` | Other mods' vehicles | The helicopter mod is named two ways ("Chinook & Caracal" and "Chinook, Caracal & Griffon") |
| `mods/PhobosVehicles/README.md` | Other mods' vehicles | The Apache and Alligator row says "Climate control", but the climate control row does not list them |
| `mods/PhobosVehicles/README.md` | Other mods' vehicles | The BMP-1 family is in the row of vehicles given real figures, and the same row says its figures wait for anyone with a copy; the M1A2s and the Humvee each appear in two rows |
| `mods/PhobosPatches/README.md` | gotchas | The half-built frames to finish or cancel leave out the Griffon, C-295, A-10 and Su-25, which "What it adds" lists |
| `mods/PhobosPatches/README.md` | opening against "What it adds" | The opening names no Griffon or C-295; "What it adds" has both. The guide's `patches.md` lists Dubs Rimatomics' nuke and RimMarket's convoy help; the README has neither |
| `mods/PhobosChemistry/README.md` | What it adds | The upgrade table has six upgrades; the gotchas name two more (the kiln's oil burner, the crude column's taller column) |

## D'thorga Companion's pages (12)

These are in the phobos-companion repository, listed here so the whole list is in one place.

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

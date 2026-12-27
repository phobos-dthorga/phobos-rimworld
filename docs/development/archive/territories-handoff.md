# Hand-off: building territories of ours (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Create a handoff for the building of territories, please." The session "Diplomacy handoff
docs" built diplomacy step 1 (Signals and Society 0.480.0, Framework 0.694.0) and designed territories; this hand-off is for the session
that builds them.

**Status (27 Dec 2026):** done: both commits are built, (b) in Framework 0.718.0 ([the record](../territories.md)). As it stood on
15 Dec 2026: territories are designed in full (TE1 to TE17, the owner's seven answers T1 to T7, in
[territories.md](../territories.md)). **Commit (a) is built** (Framework 0.695.0, Signals and Society 0.482.0; the record's "As built" says
how); **commit (b), fronts and tension on land, is not**; its replay is built (Framework 0.698.0, `scripts/war-replay.py`), and its results are in the record's "The war replay". **The owner gave the go** (15 Dec 2026: "Create a handoff for another session to get
going with building territories, please"): build it, in the two commits below. **Check first** for another session already at it: `python -m phobos_modkit claims list` (from `external/phobos-modkit/python`),
`git log --oneline -20`, and the record's status line.

## Read first

1. **The record**, [territories.md](../territories.md): its gotchas, the rows TE1 to TE17, the cost section and the owner's answers. It is the
   design; this file only says where things are and what to watch for.
2. **The radio's rules**, [`src/PhobosRadio/AGENTS.md`](../../../src/PhobosRadio/AGENTS.md): performance first. The picture is the costliest
   part of this work, and the owner chose to show it from the start (card T4).
3. **The C# rules**, [`src/AGENTS.md`](../../../src/AGENTS.md), and the storyteller rule in it: territory never adds a threat.
4. **The art rules**, [`assets/AGENTS.md`](../../../assets/AGENTS.md), before making the cross-hatch texture or the button's icon.

## The owner's answers, in one place

| Card | The owner's answer | What it means for the build |
| --- | --- | --- |
| T1 | "Bounded by town size" | Each town claims land only within its reach; land beyond every reach is nobody's |
| T2 | "Perhaps a mix of its size AND people, even? A sort of score given the two?" | Reach = a base by size, plus or minus one step for each doubling or halving of its people, at most 2 either way (TE3) |
| T3 | "Holder's colour, paler, and maybe even faintly cross-thatched or similar." | A held town's land: the holder's colour, paler, faint cross-hatching, the owner's border line kept (TE7) |
| T4 | "On from the start" | The picture is on by default; a world-map button hides it, and the choice is kept in the settings (TE8) |
| T5 | "Fronts and tension too" | Fronts and tension's border part read land (TE17), a balance change to every war |
| T6 | "Coastal water too" | Sea within 2 tiles of a coastal town's land is claimed (TE2) |
| T7 | "Homes and outposts" | The colony's homes and outposts hold land, a village's reach (TE1) |

## Build it in two commits (the record's "what comes next")

1. **(a) The land and its picture**: the rule and its tests, the service, the working-out (TE10, TE11), the picture and its button (TE7,
   TE8), the inspect line (TE9), the news (TE13), the two settings and RimPacts standing down (TE15). This changes nothing in wars.
2. **(b) Fronts and tension on land** (TE17), a commit of its own, since it changes every war. **Before it ships**, replay the owner's
   save's past wars with fronts by land (the record's step 4), as `scripts/economy-replay.py` does for the economy, so the 6 steps across
   wild land and the "full at 60 edges" start from figures that were tried. Write what the replay showed into the record.

## What is built that territories stand on

| Need | Where it is |
| --- | --- |
| A draw layer on the globe | `WorldDrawLayer_PhobosRadioCover` in `src/PhobosRadio/UI/WorldCoverView.cs` (vertex-coloured tiles lifted just over the ground, `WorldMaterials.VertexColorTransparent`, `ShouldRegenerate` on a version number). The Framework's `WorldDrawLayer_PhobosPowerLines` (`src/PhobosFramework/PowerLines/`) adds itself to the surface's `worldDrawLayers` in code (line 96); follow that one, since territory lives in the Framework |
| A toggle among the game's overlay buttons | `Patch_PlaySettings_DoPlaySettingsGlobalControls_FalloutOverlay` in `src/PhobosFramework/Health/FalloutOverlay.cs`: a postfix on `PlaySettings.DoPlaySettingsGlobalControls` with `row.ToggleableIcon`. It returns on `worldView`; ours wants the world view instead |
| Who holds a town | `TownHolders.Of(town)` (`src/PhobosFramework/WorldMap/TownHolders.cs`), the one reader of occupations (code guard "town-holder"); `Occupied(town)` for card T3's look |
| A town's size and founding people | `TownKinds.Of(town)` (`src/PhobosFramework/WorldMap/TownKinds.cs`): `Size` and `People` |
| A town's people now | `LivingEconomy.PeopleOf(town)` in **Signals and Society** (`Services/LivingEconomy/LivingEconomy.People.cs`), not the Framework; see the gotchas |
| Client state tiers | `ClientStates` in Signals and Society (`Services/ClientStates/`) |
| Distances on the globe | `WorldPlaces.TilesApart` (`src/PhobosFramework/WorldMap/WorldPlaces.cs`) |
| Fronts today | `WarFronts` (`src/PhobosRadio/Services/WorldWar/WarFronts.cs`, the `frontTiles` check near line 90), reach from `WorldWarRule.Reach` |
| Tension's border part today | `WarTensionRule` (`src/PhobosFramework/Rules/WarTensionRule.cs`): `borderWeight` 0.3, `borderFull` 12 facing towns |
| RimPacts standing down | `WorldWarKeeper.StandsDown` and `TownHolders.RimPactsReadable`; after a move off RimPacts (`CarriedFromRimPacts`), ours runs even with RimPacts loaded |
| A world-tile inspect line or tab | `WITab_PhobosRaidReach` (`src/PhobosFramework/WorldMap/`) is our world inspect tab; for a plain line, check the game's tile inspect string with `python scripts/query-code.py` before choosing a hook |
| The news | `Gazette.War` and the radio log's world news (`src/PhobosRadio/Services/Gazette/`); a new stage or kind is a value added at the end of its list |
| Outposts | Vanilla Outposts Expanded's are read only in the tie-in assembly `src/PhobosFramework.Vehicles.Outposts` (`Outpost_PhobosGarage`); a core reader must go by type name (`OptionalMods`), never a reference to its assembly |
| Settings | the Framework's settings class (`src/PhobosFramework/FrameworkMod.cs`), each new setting in its field, `Scribe_Values`, the Companion's list and the window, a row in `config/setup-coverage.json` and a row in the mod's README settings table |
| Replaying a save's past | `scripts/economy-replay.py` and `scripts/sea-replay.py` (kit tools), for step (b)'s replay |

## Gotchas

- **The world is large**: 590,492 surface tiles, 372,113 of them land, 466 towns of 14 factions on the owner's PG24 [C]. Never walk the
  world on the main thread; bake arrays once, search on a worker thread, swap the answer in on the main thread (TE11). **Never touch a game
  object from the worker thread.**
- **`TownSize` has four sizes**, Village, Town, **LargeTown** and City [C]. The record gives reaches for three (4, 6, 8 steps); LargeTown
  needs one too (7 is the natural fit [A]). Say what you chose in the record's "as built".
- **People live in Signals and Society, territory in the Framework.** The Framework cannot call `LivingEconomy`. Let the service take
  each seed's people from a provider the Radio registers (a delegate, as the Framework's events do), falling back to `TownKinds`' founding
  people when none is registered, so the Framework works alone.
- **`WorldMap/Passage.cs` holds `SeaRoutes`, not the passage treaty.** Don't be misled by the name.
- **The picture is on from the start** (card T4): its mesh is the costliest part (about 240,000 to 360,000 points on the owner's world).
  Rebuild it only when the land's version changes, never on a timer; hatching is a second material over held towns' tiles only.
- **Derived state is never saved**: territory saves nothing (TE10). Only the button's choice is a setting.
- **The storyteller rule**: land never adds or sizes a raid or an ambush. Passage, built later on this land, has its own cards.
- **Every player text in Keyed XML** with named placeholders; run the words judge on the new texts
  (`python -m phobos_modkit words list --root ../../.. --shown-by <file>`). A figure in a text comes from the rule that owns it.
- **Every new button gets its own icon** in the same change; a greyed one says why.
- **Seen notes need evidence rows**: every `Seen.Wants` and `Seen.Note` key needs a row in `config/test-evidence.json`, or
  `tests/test_test_evidence.py` fails **every session's gate**. Add the rows with the code.
- **Never write "untested"**, anywhere.

## Practical notes (from the session of 15 Dec 2026)

- **Work in the owner's D: checkout**, never a worktree, unless the work truly needs one, and then say so.
- **Several sessions share the tree.** Commit explicit paths, `python scripts/check-all.py && git commit -F msg -- path1 path2`; a new file
  needs `git add -- path` first. Never `git add -A`, never stage others' files, never add `config/workshop-publishing.json`.
- **Shared files tangle commits.** The changelogs, `config/test-evidence.json` and `docs/development/in-game-test-pass.md` are written by
  every session; the guard refuses part-staged files, and evidence rows naming notes in another session's uncommitted code fail its
  commit. On 15 Dec 2026 two sessions' work had to go in one commit (24e5afda4). **Message the session whose lines share your files and
  agree an order early**, and write your changelog entry only when you are about to commit.
- **Never break the shared build**: other sessions' gates build the whole tree. A new partial class or a call into a file not yet written
  breaks everyone at once; build `src/PhobosFramework` and `src/PhobosRadio` (and the Radio's add-ons) after each step.
- **A new untracked record fails everyone's gate** until its line is in `docs/development/README.md`: add the line with the file.
- **Versions move fast.** Take the next free ones with a claim (`claims take "PhobosFramework 0.X.0" --by <session>`), test rows too, set
  them with `python scripts/release.py constants --set ... --expect ... --apply`, and fetch again just before committing. Release the
  claims once pushed.
- **No backticks in changelog entries**: the changelog check refuses them.
- **Python from script files only**: the owner's guard blocks `python -`. Write a script with the Write tool, run
  `python -I script.py ARGS </dev/null`.
- **Report every setting** added, with its label, what it does, its default and where it is
  (`python scripts/mod-settings.py changes --since REV`). This work adds three (the record's settings section).
- **Measuring with `perf.py` waits for the owner's word**, and a save first. Diplomacy step 1's measure is still owed too.
- **The owner compiles and installs in Companion**: end with what is committed and pushed, its versions, and that it is ready there.

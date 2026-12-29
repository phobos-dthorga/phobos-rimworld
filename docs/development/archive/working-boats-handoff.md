# Hand-off: working boats, the rest of slice 1 (10 Dec 2026)

**Status (10 Dec 2026):** **done**: all four tasks are built (Framework 0.586.0 to 0.589.0, Vehicles 0.154.0; rows 2215, 2219, 2220, 2221). Kept as the record of what was asked.
Originally a hand-off for the next session. Built and pushed so far: the sea (`TileSea`), the harbour board, the mooring post with
its three looks, and mooring itself with the steel bollards' services (Framework 0.583.0, Vehicles 0.153.0, commit 64bcb7858). Not built: the
four tasks below. The design is [working-boats.md](../boats-and-submarines/working-boats.md); this page says what to do next, in what order, and what to know first.

From the phobos-rimworld session that built mooring. **The owner asked for it** (10 Dec 2026): "please write a handoff for another session to
take up, to make the most efficient use of my tokens". So read only what each task names, and use the tools before reading code.

## Read this first (gotchas)

- **Work in a K: worktree, not the D: checkout**: other sessions keep uncommitted work in D:. This one used `K:/phobos-rimworld/worktrees/boats`
  (detached at `origin/main`; push with `git push origin HEAD:main`). Run `git submodule update` after moving it.
- **The owner's answer to `wb-iron-loading` is not committed.** D'thorga Companion wrote it into the **D: checkout's** `config/decisions.json`, beside
  four answered cards of the living economy's session (`pc-where`, `pl-door`, `pl-share`, `wi-start`). **Those four are not yours: leave them.**
  Read the answers with `python -m phobos_modkit decisions list --root <D: checkout>` (from `external/phobos-modkit/python`).
- **Versions are shared with the living economy's session**, which also raises D'thorga Framework: take a claim before choosing a version or test
  rows (`claims take "phobos-rimworld D'thorga Framework 0.X.0" --by <name>`), and release it once pushed.
- **The owner's Trawler trip has not happened yet.** They chose to build mooring without it (10 Dec 2026: "the Trawler is part of Vehicle Framework, a
  highly tested and looked over framework"). Rows 2196 to 2198 and 2205 to 2207 wait on it. Never write anything as untested.
- **Python through a Bash heredoc is refused** by the owner's guard: write scripts into the scratchpad and run them with `</dev/null`.
- **The owner installs everything in the Companion**: end with what is pushed and its version, never an offer to install.

## What is built, and where

| Piece | Where |
| --- | --- |
| The sea at any place and hour | `src/PhobosFramework/Rules/SeaRule.cs`, `src/PhobosFramework/WorldMap/TileSea.cs` |
| What sea a boat takes | `src/PhobosFramework.Vehicles/Rules/SeakeepingRule.cs` (sums only; nothing slows a boat yet) |
| Harbour board, gale alert | `src/PhobosFramework.Vehicles/Harbour/HarbourBoard.cs` |
| Mooring post, berth, fender, who is moored | `src/PhobosFramework.Vehicles/Harbour/MooringPost.cs` (`Moorings.PostOf`, `MooringBerths`, `MooringWords`) |
| Whether a berth holds a hull | `src/PhobosFramework.Vehicles/Rules/MooringRule.cs`, tests in `tests/PhobosFramework.Vehicles.Rules.Tests/MooringRuleTests.cs` |
| Services at the steel bollards | `VehiclePipes.Ground` in `src/PhobosFramework.Vehicles/Service/VehiclePipes.cs`, asked by every pipe link |
| Defs and words | `mods/PhobosVehicles/Defs/Phobos/Vehicles/Harbour/Harbour.xml`; `mods/PhobosFramework/Mods/VehicleFramework/Common/Languages/English/Keyed/PhobosHarbour.xml` |
| Player guide | `docs/player-guide/harbour.md` |

## The tasks, in order

Each is its own commit, with its changelog entries, test rows and seen-in-play notes (`src/AGENTS.md`). Read `src/PhobosFramework.Vehicles/AGENTS.md`
and `external/phobos-modkit/rules/designs.md` before starting.

### 1. Act on the owner's answer to wb-iron-loading (small)

The question: the cast-iron bollard was to give quicker loading, but Vehicle Framework's loading is people carrying goods aboard. **The owner
answered "other": "People loading a boat moored there work faster and a boat moored there rides out weather that would part a timber pile's lines ^ ^"**,
which takes both of the agent's second and third options over its lean, "drop".

- **Faster loading, now:** find Vehicle Framework's job that carries goods aboard with `python scripts/query-code.py`, and patch it (a postfix on its
  work or speed, the smallest that works) so a carrier loading a boat moored at a post granting a new ability works faster. Grant it from both the
  iron and the steel bollards: the steel ones replace the iron, so they should not lose it. The factor is authored [A], a named figure on the upgrade.
  Add a row to `docs/development/temporary-patches.md` only if it patches around a fault; this is a feature, so it needs only its Harmony comment.
- **Riding out weather, later:** it waits for WB40 (a sinking of our own), since nothing on the sea harms a boat yet. **It changes WB16's promise** "a
  moored or parked boat is never lost to weather [A]": by the owner's word, a timber pile's lines can part in weather the iron and steel bollards
  hold. Write that into WB16 and WB46 in the record, saying what parting means is still open (the agent's lean: she comes loose and drifts or goes
  aground, as in WB10, and is not sunk at her mooring), and ask it by card when WB40 is designed.
- **In the same commit**, remove only `wb-iron-loading` from `config/decisions.json`, and change the iron bollard's row in the record and its
  description in `Harbour.xml`.

### 2. WB17, boats left safely ashore

**Why it matters:** a crew that goes ashore on a coast leaves the boat as a place on the world map, and **it is gone, cargo and all, after 15 to 30
days** (Vehicle Framework's `StashedVehicle.Create`). That makes landing anywhere but home a loss. The row: a command beside Vehicle Framework's
that keeps the boat **until the crew comes back**, and, at a friendly coastal town, for a small fee, has her watched, filled and mended.

- **Build it like our lost convoys and depots**, which never run out: `src/PhobosFramework.Vehicles/Service/Depots.cs` and
  [vehicle-emergent-play.md](vehicle-emergent-play.md). Read `StashedVehicle` with `query-code.py` first, to see whether its timer can be held
  rather than the place replaced.
- **The four questions are answered in the WB17 row**; add what other sides' crews do with a boat left there (the vehicle rules ask for it).
- **Risk: none**, as it takes a loss away, so no setting is needed by the design rules.

### 3. WB19, cargo by sea from coastal towns

New kinds in the contracts we have: `src/PhobosFramework.Vehicles/Contracts/PhobosContractDef.cs` and [vehicle-contracts.md](vehicle-contracts.md).
**Cargo first**, offered only by a town on a coast, with a destination a boat can reach. **People to carry wait**: the Trawler takes only one
passenger. A tow, a search and stores to a lighthouse wait for their own rows (WB13, WB12, WB20).

### 4. WB16's basin and way out (smaller)

Placing a post should also draw **the water to turn in and the way out to the map's edge** for the post's longest hull, so a jetty that pens its
boat in shows it. `MooringBerths` draws the berth already; this adds a flood over open water from the berth to the map's edge, worked out only while
placing or selected.

## After slice 1

The board's "who is out and when they are due", the late-boat letter and the mast's cone and ball wait for boats at sea (slice 2). The large workboat
(slice 3, the hero) needs her measurements first: a plain 9 by 25 hull in a test colony, perhaps through `scripts/game-runs.py`.

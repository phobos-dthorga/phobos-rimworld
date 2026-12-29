# Hand-off: working boats, the rest of slice 2a (10 Dec 2026)

**Status (10 Dec 2026):** a hand-off for the next session: its seven tasks are not built, and of how passage looks only #2 is. What they stand on is built and pushed:
her name and port (WB58, Framework 0.590.0), the harbourmaster's ledger (WB59, 0.592.0), ships that call (WB48 and WB49, 0.595.0), passage by
sea (WB18, 0.599.0) and passage drawn as a boat (0.600.0). [The first 2a hand-off](working-boats-2a-handoff.md) is done. The design is
[working-boats.md](../boats-and-submarines/working-boats.md); this page says what to do next, in what order, and what to know first.

From the phobos-rimworld session that built those. **The owner asked for it** (10 Dec 2026): "a handoff for the next allotment of work would be
appreciated". Read only what each task names, and use the tools before reading code.

## Read this first (gotchas)

- **Work in a K: worktree, not the D: checkout**: other sessions keep uncommitted work in D:. The last one used `K:/phobos-rimworld/worktrees/boats`
  (detached; `git fetch` and `git checkout --detach origin/main`, then `git submodule update`; push with `git push origin HEAD:main`).
- **Take claims before choosing a version or a test row, and fetch again just before committing.** Three other sessions raised D'thorga Framework
  four times while the last one worked. **6d is on the living economy** (WI, CI, CC): it touches `EconomyRule.cs`, `LivingEconomy`, the credit
  unions, Rules.xml's economy block and the Ledger window (`MainTabWindow_PhobosLedger.cs`, which also carries the Harbour page through
  `LedgerPages`). **Message 6d before WB12 and WB24**, which come near town help and the weather station's pages.
- **Merging another session's version bump: never `git checkout --theirs` (or `--ours`) a whole file without looking.** The last session's stash
  pop took a whole pre-merge file and quietly put the Radio Framework's version back a step; the gate's "version copies" caught it. After any merge,
  run `python scripts/release.py constants --check` and diff each conflicted file against `origin/main`.
- **`git stash` is shared by every worktree of the repository**: another session's stash may sit on top of yours. Prefer committing over stashing;
  if you must stash, read `git stash list` before every `drop`.
- **The gate takes 3 to 10 minutes**: run it in the background with the commit chained on it (`python scripts/check-all.py && git add -- FILES &&
  git commit -F MSGFILE -- FILES`), and do not edit the files it is checking until it ends.
- **Code guards the gate holds**, which the last session met: a picture lookup goes through `KitIcons.Get`; spending or counting goods over several
  stacks goes through `Phobos.Framework.Items.Stacks` (`Spend`, `Count`); a window derives from `KitPanel` or `KitDialog`. **Changelog entries take
  no backticks.**
- **`scripts/query-code.py find "Name*"` with no `--in` searches the game's code too** (corpus "full"), so a vanilla member can be read, not only
  Vehicle Framework's (`--in VehicleFramework-src`). `refs` on a big corpus can take minutes: give it a long timeout.
- **`words judge` needs `--id KEY`**: `python -m phobos_modkit words judge --id KEY --root ../../.. --by agent:SESSION --true yes --worth yes
  --plain yes --against FILE:LINE`, from `external/phobos-modkit/python`.
- **Python through a Bash heredoc or `python -` hangs or is refused**: write scripts into the scratchpad and run them with `</dev/null`.
- **Never label anything untested.** The owner installs everything in the Companion: end with what is pushed and its version, never an offer to install.
- **Tell the owner of any setting added**, in the reply that delivers it (WB4 brings one: how often finds come).

## What is built that the tasks stand on

| Piece | Where | What to use |
| --- | --- | --- |
| The sea at any place and hour | `TileSea` (Framework `WorldMap/`) | `Now(tile)`, `WorstAhead`, `WaterFor`; `SeaHour.Waves`, `State`, `Force` |
| A boat's limit | `SeakeepingRule` (Vehicles `Rules/`), `HarbourBoats.Limit` | Waves she was made for, empty, by length |
| Ways over water | `SeaRoutes.Between` (Framework `WorldMap/Passage.cs`) | Water-only route on `TileRouteRule`, kept per world |
| A voyage under way | `WorldObject_PhobosPassage` | Steps along its route every 250 ticks; finds (WB4) should reach it too |
| A real boat of another side's on the map | `SeaCallers`, `TownTruckRun` with `bySea` (Vehicles `Harbour/`, `Dispatches/`) | Come in by the way out (`Waterways.WayIn`), tie up, skipper ashore, board, sail out |
| Names and ports | `BoatRegistry.Called(boat)`, `CompPhobosRegistry.SetPort` | "Audeamus, out of Amber Eyrie" in every line |
| The ledger | `HarbourLedger` (Vehicles `Harbour/`) | `Add` a `PhobosLogEntryDef` (XML) with subject, who, detail; one line an event |
| Town help by radio | [town-help-by-radio.md](town-help-by-radio.md) | For WB12 |

## The tasks, in order

Each is its own commit, with its changelog entries, test rows, evidence parts in `config/test-evidence.json`, seen-in-play notes
(`src/AGENTS.md`) and its record row marked built with an "as built" section. Read `src/PhobosFramework.Vehicles/AGENTS.md`,
`external/phobos-modkit/rules/designs.md` and `external/phobos-modkit/rules/words.md` before starting.

### 1. WB51, their way home (the safety net for ships that call)

**Do this first: it closes a gap in what is already built.** Today a calling boat's skipper who cannot reach her is put aboard after an hour.
But **if she is gone** (sunk, taken, destroyed), `TownTruckRun.Look` forgets the run and **the skipper stays on the map for ever**, still holding
his trader's lord. WB51 says: he leaves over land as any visitor does, and his side hears why. Look at `TownTruckRun.Look` and `Board`, and the
row in [Part eleven](../boats-and-submarines/working-boats.md#part-eleven-ships-that-call-ships-taken-and-ransoms-wb48-to-wb57).

### 2. WB4, finds at sea: the first seven

The table under [Part two](../boats-and-submarines/working-boats.md#part-two-what-is-out-there-wb4-to-wb7) lists them, with the rules (**the sea must not pay by the
mile**; rarer near home and on routes sailed often; worth by the colony's points). A window in the ambush one's shape says what is seen and the odds
of each choice, with "sail on" always free. A Def for each find. **A setting [A]: Off, Rare, Normal, Often** (about one every four days at sea on
Normal). Finds come to the colony's boat caravans at sea, and to a voyage by passage (`WorldObject_PhobosPassage`; its people choose, the
skipper sails). "Smoke on an island" only notes the place (islands are slice 5); "a raft" is WB5, next; "take it in tow" is WB13, later.

### 3. WB5, somebody in the water

Always a real person, made by the game's own person makers, with a faction, a past and wounds. Take them aboard, or with no seat free, tow the
raft or stay by it and call. The "can a boat caravan carry somebody picked up when every seat is taken" check is still open from slice 1's three
checks: read Vehicle Framework's caravan seat rules first.

### 4. WB9, adrift

No engine, no steering or no fuel: she moves with the wind, about a tile a day in a fresh breeze, and is slow to find. The crew mends her, rigs a
sail, calls, or waits for a coast. The row says "on EM1's alert and the halt jobs": find them with `query-code` before designing.

### 5. WB12, being fetched

A Mayday or a Pan-Pan, heard by whoever is in reach (your station, another boat of yours, a coastal friend), who answers with a time and comes.
On [town help by radio](town-help-by-radio.md). **Message 6d first.**

### 6. WB24, the sea forecast

Twice a day for the waters near home: the sea now, the outlook, a small-craft warning; by the weather station when there is one, by a coastal
friend's voice when not. `TileSea.WorstAhead` already gives the outlook; the harbour board already warns of gales. **Message 6d first.**

### 7. WB52 for an empty ship

Slice 2a takes WB52 only for a ship with nobody aboard: the claim order that is already built makes her yours. Boarding somebody who resists is
WB56, slice 5.

## The owner's choice on how passage looks (10 Dec 2026)

"I want to do #1, #2, and #3, as when it would be appropriate for each of them." Recorded in WB18's as-built section.

- **#2 is built** (Framework 0.600.0): the voyage is drawn as her side's boat, in Vehicle Framework's own picture of her.
- **#1, our own world picture** (a small coaster from above, in her side's colours): **with the next batch of small icons**, beside adrift, a
  find and a raft (the record's "Pictures needed", row 2a). Paid generation: ask the owner for that batch's go, as `assets/AGENTS.md` says.
- **#3, the landing scene**: where a voyage ends at a coastal colony of the player's, the town's boat sails in to a free berth and lands them, as a
  caller does. **Best done right after task 1**, when the callers' run is being reworked anyway: the run can carry passengers to land instead of a
  trader to stand on the jetty.

## After this

Slice 2b, the sea's danger (WB8, WB10, WB11, WB40 to WB43), arrives whole and on from the start, by the owner's choice. When WB40 is designed,
**ask by card what "a timber pile's lines part" means** (the agent's lean: she comes loose and drifts or goes aground, as in WB10, never sunk at her
mooring). The large workboat (slice 3) needs her two measurements first.

# Hand-off: after air defence zones and enemies' bluffs (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Create a handoff for another session to continue from here." The session "Friendly missile
attack on Osprey" (session name "air zones" on the claims board) did the following, all pushed to main:

- triaged the owner's friendly missile;
- built IFF guard calls (RD35) and the guard bluff (RD36);
- wrote the records for zones, enemies' bluffs and codebooks, and for numbers stations;
- built **air defence zones** (AZ1 to AZ9) and **enemies bluff your batteries** (EB1 to EB8).

**Status (15 Dec 2026):** these are built:

| Piece | Versions | Commit |
| --- | --- | --- |
| Air defence zones | Framework 0.696.0, Signals and Society 0.483.0 | `aeea7c6a4` |
| Enemies bluff your batteries | Framework 0.697.0, Signals and Society 0.484.0 | `b9f8933f7` |

**Nothing below has the owner's go yet.** Codebooks (CB1 to CB8), numbers stations (NS1 to NS10) and the two icons (IC1, IC2) are designed
only. **Ask the owner which to take next before building any of it.** Before you start, check that no other session is at it already:

- `python -m phobos_modkit claims list` (from `external/phobos-modkit/python`);
- `git log --oneline -20`;
- the records' status lines.

## Read first

1. **The record**, [air-zones-and-identification.md](air-zones-and-identification.md). Read its gotchas, the rows AZ, EB, CB and IC,
   **its two "As built" sections** (what the build changed from the design), and the owner's sixteen answers by card.
2. **The numbers stations record**, [numbers-stations.md](numbers-stations.md): NS1 to NS10, with the owner's answers N1 to N3.
3. **The radio's rules**, [`src/PhobosRadio/AGENTS.md`](../../src/PhobosRadio/AGENTS.md). Performance comes first: every design states
   its cost before it is built.
4. **Guard calls and the bluff**, rows RD35 and RD36 in [radar-and-air-defence.md](radar-and-air-defence.md). Zones and enemies' bluffs
   turn RD35's rule round, and codebooks build on both.
5. **The changelog rule as it now stands** (kit 1.258, the shared `rules/changelogs.md`). Items are read in the in-game News, so no
   record codes, owner's cards or file paths go in an item; they belong only in a version's opening paragraph. Another session reworded
   the existing items on 15 Dec 2026, in `d86c2f60d`.

## What is built, and where

| What | Where |
| --- | --- |
| Zone rule (game-free): Inside, Entry, Judge, Fires (through `IffRule.Fires`), Resents, Defiant | `src/PhobosRadio/Rules/AirZoneRule.cs`, tests `tests/PhobosRadio.Physics.Tests/Rules/AirZoneRuleTests.cs` |
| Zone state, judgement, firing, the quadrum's turn, plans, the globe picture | `src/PhobosRadio/Services/AirZones.cs` (`WorldComponent_PhobosAirZones`, `AirZones`, `AirZonePicture`) |
| A flight plotted, judged by the zone | `RadarTracks.Look` calls `AirZones.Saw` (`Services/LivingSky/RadarTracks.cs`) |
| One missile at a flight | `MapComponent_PhobosAirDefence.FireAtFlight` (`Services/AirDefence.cs`) |
| Flight plans | `AirZones.TakesPlans` from `SkyDanger_OwnBatteries.Along` (`Services/EnemyRadars.cs`); plans filed hourly from the dispatches on their way (`AirZones.FilePlans`) |
| The window | `src/PhobosRadio/UI/Window_PhobosAirZone.cs`, opened by the station's button in `CompRadio.CompGetGizmosExtra` |
| The see-through bar | `IffRule.SeeThroughBar` and `IffRule.SeesThrough` (`src/PhobosFramework.World/Rules/IffRule.cs`), tests `EnemyClaimRuleTests.cs` |
| Whom a bluff claims (shared with RD36) | `src/PhobosFramework.World/WorldMap/BluffClaims.cs` |
| An enemy's claim: Weigh, Logged, Caught, FliesNear, Aids | `src/PhobosRadio/Services/EnemyClaims.cs` |
| The held raid's claim | `RadarWarning.Claimed`; three new saved fields on `PhobosInboundRaid` (`claim`, `claimWeighed`, `claimBelieved`, plus `claimed`) |
| A scout's claim into a zone | `AirZones.Saw`, for an enemy flight with `lookAt >= 0` |
| Texts | `mods/PhobosRadioFramework/Common/Languages/English/Keyed/PhobosRadio_AirZones.xml` |
| Dev action | **Air defence zone: the season turns now (test)** |
| Settings | **Air defence zones fire at silent flights** and **Enemies may bluff your air defence**, both on, both in `config/setup-coverage.json` with reasons |
| Test rows | 2544 to 2549 (zones), 2550 to 2554 (bluffs), with keys in `config/test-evidence.json`. They are waiting for the owner's verdicts |

## Loose ends you could offer the owner

- **A recording of the zones' cost** (the radio's rule: measured, never assumed). Ask the owner first, and ask them to save, with a zone
  declared and the living sky busy. The record says "not yet measured".
- **The window's own icon (IC2) and the bluff switch's own icon (IC1).** Both go in the next art batch, one picture-pick card each. Read
  `assets/AGENTS.md` first.
- **Drop raids do not bluff**, only air raids. That is the literal reading of card E1. Ask the owner whether drop carriers should call too.
- **Neutral warplanes follow RD35's rule strictly** (AZ5 as built): an armed flight looks hostile only when it is an enemy's. If the owner
  wants a neutral's silent patrol fired on, change it in `AirZoneRule`, not in `IffRule`.
- **EnemyClaims works only for home maps.** Its signature was sent to the session "NPC faction vehicle attack research", which designs
  `docs/development/faction-attacks.md`. An attack on a caravan or an outpost with no map would need an overload taking a tile and the
  nearest guard station in reach. That is theirs to add if their design wants it.

## If the owner says go

- **Codebooks (CB1 to CB8)** read both pieces built here.
  - Share air codes is a new treaty term (the diplomacy service, `src/PhobosRadio/Services/Diplomacy/`).
  - Codes change every quadrum on a saved schedule.
  - A captured codebook is an item: a bluff using it always works until the codes change. The owning faction notices within a day of
    its first use, and changes its codes early.
  - When one of yours is lost, allies fall back to guard calls, and the enemy can pass your batteries with it. That is
    `EnemyClaims.Weigh`'s first input to extend.
  - Moderate risk: give it a setting, on by default.
- **Numbers stations (NS1 to NS10)** are an HF feature. Read the radio's HF record first. They share capture with codebooks (NS10), so
  building codebooks first makes NS5 cheaper.

## Working notes from this session

- **The Bash hook refuses `python -`.** Write a scratch script to the scratchpad and run `python file.py </dev/null`.
- **A new world part is found through `KeptWorldPart<T>.Get`**, never `Find.World.GetComponent`: the code guard refuses the second.
- **A new setting needs four things in the same commit**, or the gate fails:
  - a line in `config/setup-coverage.json`, or a setup-wizard question;
  - a row in the mod README's settings table, worded as the window words it, with three columns;
  - `python scripts/doc-tables.py --write`;
  - `python scripts/mod-settings.py changes --since REV`, so you can tell the owner.
- **An index line has at most 160 characters.**
- **Versions use the catalogue's keys**: `PhobosFramework.version` and `PhobosRadioFramework.version`.
- **Other sessions work in this tree.** Commit explicit paths, leave their files out, and say so if the commit guard re-runs its checks on
  what is staged.

**Added 29 Dec 2026:** the codebooks (CB1 to CB8) and the numbers stations (NS1 to NS10) are on a design list now,
`config/designs/si.json` (slices `si-s3`, `si-s7`, `si-s11` and `si-s16`), from [signals intelligence](signals-intelligence.md). Plan them
from that list; the rows keep their numbers and words in their own records.

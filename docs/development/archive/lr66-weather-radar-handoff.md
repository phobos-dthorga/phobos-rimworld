# Hand-off: LR66, the coast station's weather radar warns ships at sea (14 Dec 2026)

**Status (14 Dec 2026):** **built** (Radio Framework 0.469.0 with Framework 0.678.0; [what differs](../world/living-region.md#lr66-the-weather-radar-warns-ships-at-sea-as-built-radio-04690), [the five
cards' answers](../world/living-region.md#lr66-the-weather-radar-the-answers-14-dec-2026)): 12 tiles, a warning that reads 12 hours (card E, after the
sea replay found a radar's own 2 hours saved nothing), a turn back costing by its hours, and a paid picture on the Picks page. This page is
kept as written below. This is **step 5 of the [coast station hand-off](coast-station-handoff.md)**; steps 1 to 4 are built and
pushed (LR51, LR53, the sea replay, LR52). **The owner asked for this page** (14 Dec 2026): "Create a handoff for another session to begin with
LR66, the weather radar for ships." It comes from the session that built LR52, its follow-ups and the MF whip, which had grown too big to go on.

The design is one row, [LR66 in living-region.md](../world/living-region.md#slice-i2-the-colonys-coast-station-lr51-to-lr56), chosen by the owner on card 1b
([the answers](../world/living-region.md#traffic-at-sea-the-coast-station-slice-i2s-answers-13-dec-2026)): "**Warn ships at sea**". A weather radar on the
coast station's mast sees the sea within its range [unverified: a few hundred km, about 8 tiles]. When rough sea lies on the lane of a ship at sea
within it, the station warns her at once: she looks again now, in place of her next daily look, and turns back or runs on for the nearer shelter.

## Read this first (gotchas)

- **Work in the D: checkout, and commit and push from it** (the owner, 14 Dec 2026: "I like to keep track of the changes as they happen"). No
  worktree or clone unless the work truly needs one, and say so if it does.
- **By today's figures, a warned ship that turns back costs her port more than one caught out.** A trip turned back is a stormbound trip:
  `seaTurnedBackShare` 0.5 of `arrivalSilver` 150, so 75 silver (`EconomyRule.StormLoss`). A voyage caught out costs `seaCaughtOutShare` 0.25 of
  her cargo, about 37.5 (LR52). So a warning that turns her back makes the ledger worse. **Ask the owner before building** (card A below). LR52
  found the same trap with waits, and the owner answered it on 14 Dec 2026 ("A wait costs by the hours held", `seaHeldDayShare` 0.02 a day).
- **A ship at sea already looks once a day** (`SeaVoyageRule.AtSeaLookHours` 24, her own look `OwnLookHours` 12, cut to the hours left of her
  trip). Past halfway (`ShareDone` ≥ 0.5) `SeaVoyageRule.Decide` runs her on to her destination, so a warning past halfway changes nothing
  unless the rule changes. **The radar's worth is the hours between her daily looks**: a gale that rises after she looked.
- **She is caught out by the sea where she is, once a voyage**: `WorldObject_PhobosShip.LookCaughtOut` runs every hour from
  `GameComponent_PhobosSeaTraffic` and raises `SeaTrade.CaughtOut`. A warning only helps if it comes before that hour.
- **RD28, the weather station's own radar, is not built.** [radar-and-air-defence.md](../signals-and-defence/radar-and-air-defence.md) is research only: no slice of it
  without the owner's word. LR66 is its own row, chosen by card, so build LR66 alone, and leave a seam for RD28 ("ties to RD28 where that is
  built"). Do not build RD28.
- **The coast station has no upgrades yet**: `PhobosRadio_CoastStation` (`mods/PhobosRadioFramework/Common/Defs/ThingDefs/CoastStation.xml`) has no
  `CompProperties_PhobosBuildingUpgrades` and no `PhobosUpgradeLooksExtension`. A radar upgrade needs both, and **its picture must agree with
  the upgrade both ways** (`external/phobos-modkit/rules/designs.md`). The station's picture is a paid try, 1024 by 2048 at 8 by 16 cells, so a
  radome laid on it needs registering against that picture. The mast's other antennas are drawn by script
  (`assets/phobos-radio/compose_upgrades.py`, now with `--only NAME`); the owner was content with a script-drawn MF whip. A radome on a gantry
  is a larger object, so ask whether it is drawn by script or paid (card C).
- **Performance first** (`src/PhobosRadio/AGENTS.md`): write the cost in the record before building. Nothing per tick or per frame; the
  radar's looks are hourly at most.
- **One-way hearing**: a warning is a broadcast, judged on the forward direction of the link sum, as LR52 does
  (`SeaForecasts.Heard`, `LinkBudgetService.EvaluateWorld(...).Budget.Forward.MarginDb`). A ship's set is `PhobosRadio_ShipNavtexReceiver`
  (`mods/PhobosRadioFramework/Common/Defs/Radio/SeaForecasts.xml`).
- **Figures need sources**: weather radar range (C-band or S-band, a few hundred km for rain), its scan interval, and what a nowcast sees ahead.
  `docs/development/radio-reference-checks.md` holds what is checked. A figure with no source is marked [A] or "unverified".
- **Never write "untested"**, never offer installs, take claims before versions and test rows, and never run `python -` (scripts go in the
  scratchpad, run with `</dev/null`).

## Ask the owner first: the cards

Put each as a card (AskUserQuestion), with the agent's lean first. Record the answers in living-region.md's answers section.

| Card | The question | Options (lean first) |
| --- | --- | --- |
| A | What should a warning save, when turning back costs a whole trip (75) and being caught out a quarter of her cargo (about 37.5)? | **A turn back on a warning costs by the hours lost** (as the owner's wait answer: a share of her cargo for the hours back to port, never more than a trip) · She shelters: on a warning she holds where she is until it passes, costing by the hours (`seaHeldDayShare`), and never turns back · Leave the figures: a warning that turns her back costs the trip, and is worth it only for her safety (the storyteller's distress incident, LR46) |
| B | Past halfway she runs on today. Should a warning change that? | **Yes: warned, she makes for the nearer port either way** (the design's "turns back or runs on for the nearer shelter"; a lane's far port is nearer past halfway, so she runs on, as now, but **looks first**) · No change: the warning only moves her look earlier |
| C | The radar's picture on the coast station | **A radome on a short gantry beside the mast, drawn by script** from our own pictures, as the mast's antennas are · A paid try on the station's picture, one try (US$0.04 or so), offered on the Picks page |
| D | Its range | **8 tiles, unverified until sourced** (a few hundred km at HF's 30 km a tile) · As far as the station's own MF reach |

Card D may close by itself once the range is sourced; ask only if the source leaves it open.

## What is built that LR66 stands on

| What | Where | What it gives |
| --- | --- | --- |
| The coast station | `CoastStation.xml`; `SeaForecasts.Ends(map)` | NAVTEX and 2 MHz ends of the colony's working stations |
| Sending to ships, one way | `src/PhobosRadio/Services/LivingGround/SeaForecasts.cs` | `Heard(...)`, the station-to-ship link sum, forward only; the cost pattern (subscribers and ships in port, every 4 hours) |
| A ship's look | `src/PhobosFramework/WorldMap/SeaTravellers.cs`: `LookAtSea`, `TooRough(int)`, `nextSeaLook`, `InPort`, `CaughtOut`, `ForecastWouldHold` | When and how far she looks; what she decides (`SeaVoyageRule.Decide`) |
| The rules | `src/PhobosFramework/Rules/SeaVoyageRule.cs` (`LookHours`, `HoursAhead`, `ForecastHeld`), `EconomyRule.cs` (`StormLoss`, `HeldLoss`) | Game-free, tested in `tests/PhobosFramework.Rules.Tests` |
| The sea's cost | `LivingEconomy.SeaCaughtOut`, `SeaHeld`, `SeaTurnedBack`; `EconomyQuadrum.seaLost` | What each outcome costs a port |
| The hourly tick | `GameComponent_PhobosSeaTraffic` (`looks` counts hours; LR52 sends at `looks % seaForecastHours`) | Where a radar look would run |
| The sea replay | `tools/SeaReplay/Program.cs`, `python scripts/sea-replay.py` (`totals --set`, `--sweep`, `--region 120` on PG23) | Coasters sailed over a save's past through the real rules: held, turned back, caught out, ran on |

## The steps, in order

Each step is its own commit, with its changelog entries, test rows claimed first, evidence in `config/test-evidence.json`, its `Seen.Note` calls
(`src/AGENTS.md`), and, at the end, LR66 marked built in living-region.md with an "as built" subsection.

1. **Ask cards A to D** (above). Read `external/phobos-modkit/rules/designs.md` and `external/phobos-modkit/rules/words.md` first.
2. **Source the figures**: a weather radar's range for rain, its scan interval and a nowcast's reach ahead. Add them to
   `radio-reference-checks.md`, or mark them unverified.
3. **Measure it in the sea replay before the game.** Add a figure to `tools/SeaReplay/Program.cs` (for example `radarTiles`, 0 for none): a
   ship at sea within that many tiles of home looks again at each radar look (hourly) instead of once a day. Add it to `config/replays.json`
   (label, about, steps). Run `python scripts/sea-replay.py totals --set radarTiles=8 --region 120` against the rules' figures and report caught
   out, turned back and ran on, with card A's costs worked out. **If it saves nothing, tell the owner before building the rest.** For the record,
   LR52's run on the same lanes (2,350 voyages over 19.7 years): with no forecast 259 voyages caught out, 89 turned back, 282 ran on.
4. **The rule, game-free**: what a warning makes her do (card B), and what it costs (card A), in `SeaVoyageRule` and `EconomyRule`, with tests.
5. **The upgrade and its picture** (card C): an upgrade comp and looks on the coast station, the radar upgrade Def (cost, work and research
   authored [A]), its picture and record, and the upgrade-picture agreement.
6. **The warning**: at each radar look, for each home with a working coast station that has the radar, each ship at sea within range whose lane
   ahead is rough and who hears the station (one way) is warned: she looks now (`LookAtSea` with her look moved up). The radio log says so,
   once per ship per voyage. A `SeaTrade` event for the economy, as LR52's `ForecastHeld`, if card A needs one.
7. **Records and guide**: living-region.md (LR66 as built: what it is, cost, risk grade, limits, what a next game needs), the coast station
   hand-off's status, and the player guide (`docs/player-guide/harbour.md`'s "Sea forecasts for the ports", or `radio-hf.md`'s coast station
   section).

## The cost to write before building

Agent's estimate, to be checked: at each radar look (hourly, from the existing tick), for each home with the radar, one distance test per ship
at sea (at most a few dozen near home), then for those in range, one link sum and at most `SeaVoyageRule.MostReadings` (6) sea readings each.
Nothing on a map, nothing per tick. With no radar fitted, one check that finds no home, and nothing else.

## Versions and claims when this page was written

Framework 0.673.0 and Signals and Society 0.466.0 were the last of this work; another session may have moved Framework since. Read
`python scripts/release.py constants`, take claims (`python -m phobos_modkit claims take ... --by <session>` from `external/phobos-modkit/python`),
and `python scripts/test-pass.py report` for the next free row. **Several sessions share the D: tree**: commit named paths only, never stage part
of a file, and where a file already holds another session's change, agree by message who commits first.

## After LR66

Step 6 of the coast station hand-off, **LR54, distress by DSC**, comes next, then LR55 (the Mayday relay) and LR56 (the station's log on the
Ledger).

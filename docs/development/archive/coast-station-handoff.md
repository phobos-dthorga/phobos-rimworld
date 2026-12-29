# Hand-off: the colony's coast station, slice I2 of traffic at sea (13 Dec 2026)

**Status (14 Dec 2026):** **step 1, LR51 (marine MF), is built** (Radio Framework 0.457.0 with Framework 0.665.0; [what differs](../world/living-region.md#lr51-marine-mf-as-built-radio-04570)): the two bands, the coast station, the MF receiver, the tables to 2,000 km and P.1147's night sky wave. **Step 2, LR53 (ships on a chart), is built** (Radio Framework 0.460.0; [what differs](../world/living-region.md#lr53-ships-on-a-chart-as-built-radio-04600)): the AIS receiver, the ships' AIS sets, ships that sail dark, and AIS ships on the world map and the scope. **Step 3, the sea replay, is built** (14 Dec 2026; `python scripts/sea-replay.py`, [what it found](../world/living-region.md#the-sea-replay-as-built-14-dec-2026-before-lr52)): PG23 sails no coaster (no coastal trading town within 30 tiles of home), and on the nearest real lanes a 12-hour look is caught out in heavy sea eight times as often as the 48-hour one (11.0% of voyages against 1.4%). **Step 4, LR52 (sea forecasts sent to ships), is built** (Radio Framework 0.464.0 with Framework 0.672.0; [what differs](../world/living-region.md#lr52-sea-forecasts-sent-to-ships-as-built-radio-04640)): a 12-hour own look, a forecast every 4 hours to ports in reach, caught-out cargo losses, gale words and subscriptions. **Step 5, LR66 (the weather radar warns ships at sea), is built** (Radio Framework 0.469.0 with Framework 0.678.0; [what differs](../world/living-region.md#lr66-the-weather-radar-warns-ships-at-sea-as-built-radio-04690)):
a radome upgrade on the coast station that warns coasters at sea within 12 tiles, reading 12 hours ahead. **Steps 6 to 8 (LR54 to LR56) are not built.** Note for LR52: a station with the MF receiver only hears, so a NAVTEX broadcast must be judged one way (the forward direction of the link sum), never as a two-way call, which fails by its reverse. **Its cards are answered** (13 Dec 2026, seven of them;
[the owner's answers](../world/living-region.md#traffic-at-sea-the-coast-station-slice-i2s-answers-13-dec-2026)): a skipper's own look of 12 hours; a
weather radar on the station's mast that warns ships at sea (LR66, new); a mast of its own with a receive-only MF set as an upgrade; the ports
paying through the forecast trade; a button on the letter to relay a Mayday; AIS on the world map and the radar's scope; and **MF's night sky
wave modelled**, before the band. Two things found on reading the code: a coaster looks ahead only for the hours left of her trip (6 to 48), and
**the economy replay cannot measure storm losses** (it never sails a coaster), so a sea replay is built before LR52. What it stands on is built
and pushed:
- section H, traffic at sea, whole by Radio Framework 0.438.0;
- slice I1, real cargo, in Radio Framework 0.440.0 with D'thorga Framework 0.652.0.

The design is [living-region.md, slice I2](../world/living-region.md#slice-i2-the-colonys-coast-station-lr51-to-lr56). This page says what to know first, what
to ask the owner, and what to build in what order.

This hand-off comes from the session that built section H's LR46 and slice I1. **The owner asked for it** (13 Dec 2026): "Carry on with slice I2,
the coast station, but as a handoff for another session to start. This one has already grown quite big." Read only what each step names, and use
the tools before reading code.

## Read this first (gotchas)

- **Coasters already see the true sea 48 hours ahead.** This is the biggest thing to know before designing LR52. `SeaVoyageRule.MostHoursAhead` is
  48, and `TileSea.WorstAhead` is the sea as it will really be (it is worked out from the world's seed, the place and the hour). A coaster reads it
  before she sails (`WorldObject_PhobosShip.LookAtSea` and `TooRough`, in `src/PhobosFramework/WorldMap/SeaTravellers.cs`). **So a forecast sent
  to her can save nothing today**:
  - For the forecast to help, a skipper without it must see less: for example, only the sea now and a short look of her own.
  - That change raises ST3's storm losses in every save, before any station is built. **Measure it before and after**, and put it to the owner.
    **The economy replay cannot do this** (found 13 Dec 2026): it replays harvests and never sails a coaster. A sea replay is built first (step 3).
- **The ground-wave tables stop at 160 m (1.84 MHz).** `scripts/radio/hf_tables.py`'s `BANDS` holds nine amateur bands. 518 kHz and the 2 MHz marine
  band are not in them, and neither is in the shipped `mods/PhobosRadioFramework/Common/Data/HF/ground-wave.bin`.
  - LR51 needs both added to `BANDS`.
  - Then run `python scripts/hf-tables.py ground --bands ...` (NTIA's LFMF in WSL, offline, at low priority, CPU only), and `ship`.
  - Read [radio-hf.md](radio-hf.md#read-this-first) first.
  - VOACAP's sky-wave tables are for HF, so **MF by night through the sky is not modelled**. Label it as a simplification, or ask whether it
    matters.
- **Radio rules: performance first.** Read `src/PhobosRadio/AGENTS.md` before any of this. **A design states its cost before it is built**, and
  anything that recomputes is measured with `python scripts/perf.py`. **Ask the owner, and ask them to save, before recording their game.**
- **A feature that needs someone at a desk calls the best colonist to one** (`RadioDeskCall`, Radio 0.346.0, held by a code guard). LR55's relay, if
  it is a button, goes through it. "Nobody is at the desk" is never a refusal by itself.
- **Cross-link relays as we go.** LR55, the Mayday relay, relays a call. The change that builds it links to the "Relays" section of
  [radio-advice-and-relays.md](../radio/radio-advice-and-relays.md#relays), and that section gains a line linking back.
- **Real-world figures stay marked unverified** until [radio-reference-checks.md](../radio/radio-reference-checks.md) shows a source:
  - 518 kHz and its four-hourly slots;
  - AIS on 161.975 and 162.025 MHz, at 12.5 W;
  - DSC on VHF channel 70 and 2187.5 kHz;
  - the reaches.

  To the agent's knowledge, the primary sources to check are the ITU-R M-series recommendations on AIS (M.1371) and on DSC (M.493 and M.541), and
  the IMO's NAVTEX Manual. This is unverified: **read them before citing them, and never cite a figure the record still marks unverified.**
- **The storyteller's threats stay its own.** Nothing in I2 makes a storm or a wreck: the sea is `TileSea`'s, and trouble is
  `IncidentWorker_PhobosCoasterInTrouble`'s, picked by the storyteller.
- **Take claims before a version or a test row, and fetch again just before committing.** Other sessions raise the Framework and Radio versions often.
  On 13 Dec 2026 alone, the computers kit, missiles, RimPacts and gate sessions all did. When this was written, main had D'thorga Framework 0.661.1
  and Radio Framework 0.452.1. Test rows 2424 and 2425 were claimed and then left unused; check the claims board before taking them.
- **The RimPacts conversion session works on the same checkout.** If its unstaged edits block the commit guard, message it (as was done for I1); never
  stage part of a file.
- **Practical gotchas from the last session:**
  - Python through a Bash heredoc or `python -` is refused: write scripts into the scratchpad and run them with `</dev/null`.
  - Changelog entries take no backticks.
  - After a merge of another session's version bump, run `python scripts/release.py constants --check`.
  - Never write "untested". The owner installs everything in the Companion: end with what is pushed and its version.
  - Tell the owner of any setting added, in the reply that delivers it.

## Ask the owner first: the cards

**Asked and answered on 13 Dec 2026**, with two more cards (the weather radar, and MF by night): the answers are in
[living-region.md](../world/living-region.md#traffic-at-sea-the-coast-station-slice-i2s-answers-13-dec-2026). The table below is the cards as this
hand-off proposed them.

| # | Question | Options (lean first) | Why the lean |
| --- | --- | --- | --- |
| 1 | **What does a skipper see without a forecast?** (LR52, the gotcha above) | **Only her own look, 12 hours ahead** [A, the harbour board's own reach as built]; with the colony's forecast, as far as the colony's harbour board reads · Each port's own look, by its tech and its radio mix, with the colony's forecast filling in for ports that have none · Leave the 48 hours, and let the forecast earn goodwill only | Honest data: a forecast saves only what she could not have seen. The second option is truer but costs a look at each port; it could follow later |
| 2 | **One building or an upgrade?** (LR51) | **A coast station mast of its own** (a tall top-loaded mast that sends on MF, with real power) and a receive-only MF set as an upgrade of any station · The mast as an upgrade of the existing radio mast | Physics sets the kit: at 518 kHz a quarter wave is about 145 m, so the antenna is a structure, never a fitting. Hearing needs only a whip |
| 3 | **Who pays for forecasts?** (LR52) | **The ports, through the forecast trade** (WF2 to WF6: a share of what was saved, measured as WF4 measures it) · Goodwill only | The trade and its measure exist already. A port pays from what the forecast really saved it |
| 4 | **How is a Mayday relayed?** (LR55) | **A button on the letter**, which calls the best colonist to a desk · Always relayed when a station hears it | The player chooses, and the desk rule already does the calling |
| 5 | **Where are ships shown?** (LR53) | **World map and the radar's scope both** · World map only | Both are already drawn: AIS adds contacts to what exists |

**Settings to expect:** perhaps one, for how often the station sends (every four hours by default) [A]. Report any setting by its label, what it
does, its default and where it is.

## What is built that I2 stands on

| Piece | Where | What to use |
| --- | --- | --- |
| The marine VHF band | `mods/PhobosRadioFramework/Common/Defs/Radio/Bands.xml`, `PhobosRadio_Marine` | Its upgrade figure `marineBand` (upgrades in `Upgrades.xml`). `PhobosRadio_HF160` is the nearest pattern for an MF band |
| Ground-wave reach | `scripts/hf-tables.py ground`, `scripts/radio/ground_wave.py`; read in game by `src/PhobosRadio/Physics/GroundWave.cs` and `Services/HfReach.cs` | Six grounds, sea included; heights of 2, 10 and 30 m; 1 to 500 km |
| The sea, now and ahead | `TileSea` (`src/PhobosFramework/WorldMap/TileSea.cs`) | `Now`, `At`, `WorstAhead`: the true sea, never saved |
| A coaster's choice to sail | `SeaTravellers.cs` `LookAtSea` and `TooRough`; `SeaVoyageRule` (`src/PhobosFramework/Rules/`) | `MostHoursAhead` 48, `HoursStep` 6, `WaitingLookHours` 6. A wait or a turn back calls `SeaTrade.TurnedBack` (ST3's stormbound) |
| The colony's sea forecast | The harbour board, `CompPhobosHarbourBoard` (`src/PhobosFramework.Vehicles/Harbour/HarbourBoard.cs`) | `forecastHours` 12 as built, read further by an upgrade's `forecastHours` figure. Its gale alert already names coasters out at sea (Framework 0.648.0) |
| The forecast trade | `ForecastTradeRule` (Framework `Rules/`), `ForecastTrade` (Radio `Services/LivingEconomy/`) | WF2 to WF6, as built in [living-economy-next.md](living-economy-next.md#as-built-forecasts-as-a-trade-10-dec-2026). A sea-forecast subscription would be a new kind of it |
| Who hears a coaster | `GroundTraffic.Hears(ship)` (`GameComponent_PhobosGroundTraffic.cs`, near line 172) | A town's own radio mix carried with her, through `TownOwners.HomeHearing`. **AIS would be her own set** (12.5 W VHF at her mast's height), heard by the station's aerial |
| The listen at sea | `GameComponent_PhobosSeaTraffic` (`src/PhobosRadio/Services/LivingGround/`) | The two-hourly listen near line 144: AIS folds into it |
| Distress | `IncidentWorker_PhobosCoasterInTrouble` (`SeaDistressCalls.cs`), `SeaDistressRule`, `GameComponent_PhobosSeaRescues` (`src/PhobosFramework/WorldMap/SeaDistress.cs`) | The fixed reach is `seaTrafficRegionTiles` 30 in `Rules.xml` (`seaTrafficSeenTiles` 1). LR54 makes the reach the station's |
| The radar's picture | `RadarPicture.cs`, `MapComponent_PhobosRadar.Contacts()` | Where AIS contacts would join the scope |
| The desk call | `RadioDeskCall` (`src/PhobosRadio/Services/RadioDeskCall.cs`) | For LR55's button |
| The Ledger and the radio log | `MainTabWindow_PhobosLedger` (Radio `UI/`, in partial files), `LedgerPages` (Framework `Kit/`); `RadioLog.Add(RadioLogKind.World, ...)` | For LR56 |
| Real cargo | `CargoRule`, `SeaCargo`, `LivingEconomy.Cargo.cs` | What a relayed or saved ship carried, for LR55's goodwill and LR56's log |

## The steps, in order

Each step is its own commit. Each carries:
- its changelog entries, and test rows claimed first;
- its evidence in `config/test-evidence.json`, and its `Seen.Note` calls (`src/AGENTS.md`);
- its row in `living-region.md` marked built, with an "as built" subsection there.

Read `external/phobos-modkit/rules/designs.md` and `external/phobos-modkit/rules/words.md` before starting.

1. **LR51, marine MF: the band and its reach.**
   - Add 518 kHz and the 2 MHz band to the tables (the gotcha above), and an MF `BandDef`.
   - **The ground-wave tables reach only 500 km** (`ground_wave.py`, 1 to 500 km), about 17 world tiles at HF's 30 km a tile. NAVTEX's real reach is
     a few hundred nautical miles [unverified], which may lie beyond it: check whether the tables must reach further for MF, and write the size it adds.
   - **Model MF's night sky wave** (card 6, the owner's answer): read ITU-R P.1147 (sky-wave field strength, 150 to 1 700 kHz) and what covers 2 MHz,
     before citing either; made offline once, as the ground-wave tables are.
   - Add the coast station's mast (card 2) and the receive-only MF set.
   - Write the cost of the tables' size, and what is looked at, into the record before building.
2. **LR53, ships on a chart (AIS).** Card 5: the world map and the radar's scope. Coasters within reach are found by the ordinary link sum from their
   own set to the station's aerial, in the existing two-hourly listen. They are shown with name, port and course. Raiders (I3) will sail dark, so leave
   a seam for that (a ship that sends no AIS). **AIS is VHF, so it follows VHF's settled 1 km a tile** ([the world scale](../decisions/radio-links.md)),
   as the marine channel's hearing already does: its reach in tiles is far more than a real 20 nautical miles. Say so on the link sheet.
3. **The sea replay, before LR52.** The economy replay never sails a coaster, so it cannot show what a 12-hour look does to ST3's storm losses. Build a
   replay of sailings in the kit's replay tool (the same `SeaRule` and `SeaVoyageRule`, compiled from `Rules/`), over the save's past for real lanes;
   run it at 48 hours and at 12, and give the owner the difference before LR52 changes anything. **Built** (14 Dec 2026): `python scripts/sea-replay.py
   totals --set lookHours=12`, and `--region 120` on PG23, whose own region holds no coastal town.
4. **LR52, forecasts sent to ships.** Card 1: without the forecast a skipper sees only 12 hours of her own; card 3: the ports pay.
   - Every four hours [A], the station's sending reaches the ports within MF reach.
   - A coaster in port that heard it reads the harbour board's horizon instead of her own short look.
   - What she saved her port is measured, and paid by card 3's answer.
5. **LR66, the weather radar warns ships at sea** (card 1b). A weather radar upgrade of the coast station's mast; ships at sea within its range
   whose lane holds rough sea are warned, and look again at once. Measured by the sea replay too. **Its own hand-off**:
   [lr66-weather-radar-handoff.md](lr66-weather-radar-handoff.md) (14 Dec 2026), with four cards to ask first.
6. **LR54, distress by DSC.** LR46's call is heard by VHF within its reach and by MF far beyond it, so the incident's region becomes the
   station's reach instead of a fixed 30 tiles. The storyteller still picks when trouble comes.
7. **LR55, the Mayday relay.** When no convoy of the colony's can reach her in time, the nearest ship that can take the sea is diverted, by a button
   on the letter (card 4) that calls the best colonist to a desk. If she comes in time, the crew are saved and the colony gains goodwill for
   coordinating [A, less than a rescue]. With no ship near, nobody comes. Do the relays cross-link here.
8. **LR56, the station's log on the Ledger**: what it sent, who heard it, and what it saved.

LR53 comes before LR52 because it is the smallest and needs no MF. LR52 waits for the sea replay.

## After I2

- **Slice I3** is sea raiders, blockades and smuggling (LR57 to LR61, LR65; smuggling is the owner's own idea, from I1's card). **Message the RimPacts
  conversion session before LR60**, as agreed: `FactionWars.AtWar` is the one seam for who is at war, and it keeps `TownHolders.Occupied` and
  `OccupierOf` unchanged.
- **Slice I4** is distress beacons heard through satellites (LR62 to LR64), on `GroundStations`.
- Each gets its own cards before it is built.

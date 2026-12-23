# HF: the radio's Phase 2 (27 Nov 2026)

**Status (28 Nov 2026):** slice 1 is built in Radio 0.62.0 ([as designed](#slice-1-as-designed-28-nov-2026-a)): the kit (an HF station,
three kinds of dipole for 40 m and 20 m, a manpack), the ground wave between tiles from NTIA's LFMF, the sky's noise and the sun's cycle
from VOACAP's tables, and the band panel and rose in dev mode. Not tested in game (row 769). The grey line and skip-zone pictures are built in 0.71.0, and the radio's own flare (card 4) with the flare's wash in 0.72.0 (stations work through the game's flare; HF's sky blacked out where its path's midpoint is in daylight; row 801); all pictures off until picked. Slice 2, the skywave, settlements on HF and S3, is built in 0.64.0 ([as built](#slice-2-as-built-radio-0640-a)); not tested (rows 781, 782). The owner chose by card on 27 Nov 2026 to write it ("HF, Phase 2") and
answered its questions on 28 Nov ([first round](#the-owners-answers-28-nov-2026)): HF at the world's scale, VOACAP's predictions
shipped as tables, 40 m and 20 m first, the radio's own flare, no licence tiers. In a [second round](#the-owners-second-round-28-nov-2026)
the same day the owner opened **building for everything but HF's reach in play**: the tables (voacapl under WSL, installed on 28
Nov), the kit and its Defs, the band panel and band rose against test fixtures, the ground wave from ITU-R P.368, and the kit's
art. HF's skywave in play waits for the owner's first look at the radio's rows (699 to 731).

## Read this first

- **The HF station's upgrades, four new antennas and the 80, 15 and 10 m bands** have a record of their own (30 Nov 2026):
  [radio-hf-upgrades.md](archive/radio-hf-upgrades.md).
- **HF stands on our own stations and kit** (the owner, 28 Nov 2026: "it doesn't have to RELY on the comms console"): the console
  needing reach is one optional tie (S3, a setting off by default), never what HF is for.
- **Three things wait on HF**: the comms console needing reach (RT6, the owner's "later, with HF"), factions beyond about 100 tiles,
  and the skip zones and grey line on the world map (RV9, RV10, RV13).
- **The scale must be settled first.** For radio, a world tile counts as 1 km (the owner's gameplay choice of 26 Nov 2026, for VHF), so
  the whole planet is about 1,271 km round for radio. A single real skywave hop is 500 to 3,000 km. At 1 km a tile, every HF link on the
  planet would be one hop or less, and skip zones could not exist. **HF needs its own scale** (question 1).
- **The radio's gates have not passed in order**: Phase 1's gate ("the 6 dB rule feels right in play") is not ticked, and Phase 2's gate
  (a public beta) has not happened, while Phase 3 is open by the owner's word. The design's "each gate before the next" is the owner's to
  waive; this record does not assume it.
- **Performance is the radio's first concern**: nothing here runs every tick or frame for a whole map (cost below).
- Marks: **[O]** the owner's, **[A]** the agent's, **[design]** the radio design's own words (`radio-framework-design.md`, 18 Oct 2026).
  Figures not checked against a source say **unverified**.

## What HF is, in the game

**[design]** HF (3 to 30 MHz) "reaches the world but needs a backpack": worldwide by skywave, regional by NVIS; heavy kit, big
antennas, high draw, noisy, "conditions change hourly". A simple maximum-usable-frequency (MUF) curve by local time and season is
enough; low bands work at night and over short ranges, high bands open by day over long ranges; grey-line openings near dawn and dusk.
"A visible band conditions readout beats hidden ionospheric maths." A full ionospheric simulation is out of scope.

## What exists to build on

| Piece | State | Where |
| --- | --- | --- |
| The link budget between tiles | VHF/UHF only: free space or plane earth, the horizon, high ground | `LinkBudgetService.WorldLosses` |
| Bands | 2 m, 70 cm, the air band, military UHF; no HF band | `Bands.xml` |
| Modes | FM voice, control data, CW (500 Hz, 3 dB, an agent default), AM voice, picture | `Modes.xml` |
| A per-band path model | **Missing**: `BandDef` says the model is chosen per band, but has no field for it; every band takes the VHF path | `RadioDefs.cs` |
| Time of day, season, latitude | **Nothing in the radio reads them** | |
| Noise | Thermal, colony sources, jamming; no atmospheric HF noise | `NoiseFloor`, `NoiseService` |
| Solar flares | Only through power: a station without power reaches nobody | `RadioNet.cs` |
| Weak-signal digital | FT8 decodes at about −21 dB in 2.5 kHz, **sourced** (Franke, Somerville and Taylor, QEX 2020) | `radio-reference-checks.md` |
| Licence limits | Australian classes, **sourced**: Foundation 10 W on 80, 40, 15 and 10 m; Standard 100 W SSB, adds 20 m; Advanced 400 W, adds 160 m and the WARC bands | `radio-reference-checks.md` |
| Relays, the ledger, the logbook, QSL cards, the world pictures, faction calls | Built for VHF; each takes a new band as data | Radio 0.21.0 to 0.54.0 |

## The model [A]

The simplest model that gives the right behaviour, every rule visible to a player who wants to see it.

### Where a signal goes

| Path | When | What it does |
| --- | --- | --- |
| **Ground wave** | Any HF band, short range | Out to some tens of km on the low bands, less on the high: the colony and its neighbours |
| **NVIS** | 80 m and 40 m, a low antenna, day or night | Up and straight back down: a circle of a few hundred km with **no skip zone, and no care for mountains** |
| **Skywave** | Any band below the MUF for the path | One hop of 500 to 3,000 km, more hops for further; a **skip zone** between the ground wave's end and the first hop's landing |

### The MUF, by time and place

One number for each band each game hour: whether the band is **open** to a given distance. Its inputs are the game's own: **local time
at the mid-point of the path** (from the tiles' longitude), **season** (from latitude and the date) and the **sun** (flares). A
table, not a simulation:

| Band | By day | By night |
| --- | --- | --- |
| 80 m | NVIS and short skip; absorbed at noon | Regional and long |
| 40 m | NVIS by day; regional | Long |
| 20 m | Long; the day band | Closes after dark |
| 15 m, 10 m | Long, by day, in good conditions | Closed |

**Unverified**: the table is the general behaviour every operator knows, not read from a source; ITU-R P.533 (HF prediction) and
VOACAP are the references to check it against before it goes into a Def.

### The link budget on HF

The same one link budget, with an HF path term in place of free space or plane earth: spreading over the hop's length, plus an
absorption loss by time of day and band, plus a loss per hop. **Atmospheric noise** replaces the quiet rural floor: far higher on HF
than thermal, higher on the low bands, higher at night and in storms (**unverified**: ITU-R P.372 is the reference to check).

### Kit: physics sets the kit

| Kit | Bands | Why it is the size it is |
| --- | --- | --- |
| **Manpack** [design] | HF and high-power VHF | A backpack with a whip; deploys a field antenna as a temporary building when stopped |
| **Dipole** | One band each | Half a wavelength: about 40 m long on 80 m, 20 m on 40 m, 10 m on 20 m. Two masts and a span of ground |
| **Vertical** | Several | A quarter wave tall with radials; low angle, long distance, noisy |
| **Long wire** | Many, with a tuner | The field antenna: strung from a vehicle or a tree |
| **Beam (Yagi)** | One or two high bands | Directional, on a rotator gizmo [design]: gain where it points |
| **A compact multiband** | 20 m to 10 m | The kind of small high-band antenna the owner once had: easy to place, gives up some gain |

### Modes

| Mode | Needs | What it is for |
| --- | --- | --- |
| **SSB voice** | About +10 dB in 2.4 kHz [design], **unverified** | Talk, advice, faction calls |
| **CW** | Built (Morse key, 500 Hz) | Further than voice; the Morse key's real home |
| **Weak-signal digital** | About −21 dB, **sourced** | Short structured messages at the edge of reach: a convoy's position, "all well" |

### The sun

**[design]** A solar flare blacks out HF on the **sunlit side** of the planet (the Dellinger effect); a geomagnetic storm a day later
brings aurora. The owner chose that hand-helds keep working in a flare (RT18). **Open**: today the game's flare cuts every powered
station's power, so stations go dark everywhere; whether the radio's realistic flare replaces that for stations is question 5.

## What it would change in play

- **The world opens**: every faction in HF reach can be called, at the price of a big antenna and the right band at the right hour.
- **The console needs reach (S3)**, the owner's "later, with HF": a setting, off by default (RT6 graded it high).
- **Convoys far from home stay in touch** by HF, with a manpack or a vehicle's long wire at a halt.
- **Timing matters**: a call to the far side of the planet waits for the band to open; the waterfall and a band rose show when.
- **Pictures** [radio visuals]: skip-zone rings (RV9), the grey line (RV10), contact arcs by band (RV11), the band rose (RV12), the
  flare's wash over the sunlit half (RV13).

## The four questions

- **What it lets the player do:** reach anywhere on the planet, with skill and timing; plan antennas by band.
- **What it stops:** reaching the far side at the wrong hour; casual worldwide calls without the kit.
- **How it changes play:** the radio room gains a timetable; antennas need ground; a convoy carries a manpack.
- **What outside notices:** every faction (calls, trade, help), raiders who listen (EW15), the logbook (DX contacts, awards).

## Risk and settings

The model is a benefit: **low**. S3, the console needing reach, is **high** (RT6): a setting, off by default. A flare blacking out HF is
**moderate**, warned of by a letter.

## Cost [A]

- **Band conditions**: one small table a band each game hour, for the planet: tens of numbers. Nothing per tile, nothing per tick.
- **A link**: as today, worked out when asked; the HF term is a few sums. Searches stay within the rules' bounds.
- **Pictures**: as the world cover pictures, off until picked.
- **To be measured** before and after, as every radio piece.

## Questions for the owner

To be put as cards; each with the agent's lean.

1. **HF's scale**: HF at the world's own scale (about 30 km a tile, so the planet is about 40,000 km round and skywave behaves as on
   Earth) while VHF keeps its 1 km gameplay scale (the agent's lean); or one scale for both, at some middle figure; or HF at 1 km too,
   with skywave hops shrunk to fit (no real skip zones).
2. **How deep the model goes**: a table by band, hour and season (the agent's lean); a simple MUF curve worked out per path; or a full
   prediction from a published method.
3. **The first slice**: 40 m and 20 m with SSB and CW, a dipole, a manpack, and the band conditions readout (the agent's lean); or
   every band at once; or NVIS alone first.
4. **How often conditions change**: each game hour (the agent's lean), or in a few daily phases.
5. **Flares**: the radio's own flare (HF out on the sunlit side, stations otherwise working) in place of the game's power cut for
   stations (the agent's lean), or keep the game's power cut and add the HF blackout on top.
6. **Licence tiers**: research steps that raise the power cap (Foundation, Standard, Advanced), off by default (the agent's lean); on;
   or none.

## The owner's answers (28 Nov 2026)

Each card as put, the chosen option first and marked.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 1 | HF's scale | **The world's scale for HF**: about 30 km a tile, so skywave, skip zones and the grey line behave as on Earth; VHF keeps its 1 km gameplay scale (the agent's lean) | One middle scale for both. HF at 1 km too, hops shrunk to fit |
| 2 | How deep the model goes | **A published method**, and the owner's words: "maybe we can make performance gains by having some data calculated at the time when you generate the planet, i.e. when you are starting a new game? For players who are mid-game, they are simply met with an introductory screen and told plainly before continuing, their game might pause for sometime as calculations are need to be made as a one-off. I'm just hypothesizing here." | A table by band, hour and season (the agent's lean). A MUF worked out per path |
| 3 | The first slice | **40 m and 20 m first**: SSB voice and CW, a dipole, a manpack, the band-conditions readout (the agent's lean) | Every band at once. NVIS first |
| 4 | Flares | **The radio's own flare**: HF out on the sunlit side, stations otherwise working (the agent's lean) | Both: the game's power cut for stations, and the HF blackout on top |
| 5 | When the heavy calculation happens | **Offline, shipped as tables**, "and also at world generation if the need comes to fruition" | Offline only (the agent's lean). At world generation only. Both, by a setting |
| 6 | Which published method | **VOACAP** (the agent's lean) | ITU-R P.533 with the ITU's ITURHFProp. Both, one checked against the other |
| 7 | Licence tiers | **None**: power is set by the kit alone | Research steps, off by default (the agent's lean). Research steps, on |

### What follows from them [A]

- **Two scales for radio between tiles**: VHF and UHF keep `metresPerWorldTile` (1 km); HF reads its own, the world's 30 km, as a rule
  figure of its own. A path's length in km is then real for HF: a planet about 40,000 km round.
- **Why tables, and why no pause** (the agent's reasoning, with which the owner agreed by card): VOACAP's prediction depends on the path's
  latitudes, local time, month, the solar cycle and its length, not on a particular planet's terrain or the colony. Run once before
  release, its results fit in small tables (in the order of a megabyte: latitude bands × 24 hours × 12 months × a few solar levels ×
  distance bands × bands), which the game only looks values up in. World generation is the fallback should anything come to depend on
  the planet itself (the owner's words).
- **VOACAP's terms**: "developed by an agency of the U.S. Government. NTIA/ITS has no objection to the use of this software for any
  purpose since it is not subject to copyright protection in the U.S."
  ([NTIA/ITS](https://its.ntia.gov/software/high-frequency/voacap-propagation-model/)); the Linux port voacapl's own changes are CC0
  ([its licence](https://github.com/jawatson/voacapl/blob/master/LICENSE)). Checked 28 Nov 2026. The tables we ship are our derived
  data; VOACAP itself is not shipped, and runs only on the machine that makes the tables.
- **The ITU's method is free too, kept for reference**: the reference software for P.533, ITURHFProp
  ([ITU-R Study Group 3](https://github.com/ITU-R-Study-Group-3/ITU-R-HF)), "may be used by implementers in their implementation of the
  Recommendation ... free from any copyright assertions" (its readme, 28 Nov 2026).
- **The pace** [A]: the tables are hourly, so conditions change each game hour.
- **No licence tiers** [O]: the design's open question is answered; the kit sets the power.
- **The tool step**: making the tables needs voacapl installed on the owner's machine, under the shared rule that the owner installs
  tools; the scripts that drive it and the tables' record of how they were made live in this repository.

## The owner's second round (28 Nov 2026)

Put as cards after the first round, for what was still open before building; the chosen option first and marked.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 8 | When building starts (the radio's Phase 1 gate, "the 6 dB rule feels right in play", is not ticked, and rows 699 to 731 are untested) | **Tables now, game later**: the scripts that run VOACAP and the tables, and the game-free rule with its tests; HF's reach in play waits for the owner's first look at the radio rows (the agent's lean) | Build slice 1 now, waiving the gate. Wait for the Phase 1 gate |
| 9 | The sun's cycle | **A cycle a few game years long**, speeded up so a colony sees highs and lows (about one cycle in 3 game years), starting at a random point on a new world, shown on the band readout (the agent's lean) | A fixed middle level. The real 11-year length. A setting, the cycle by default |
| 10 | How VOACAP reaches the owner's machine | **voacapl under WSL** (the Linux port, its changes CC0), the owner installing WSL, a Linux distribution and voacapl (the agent's lean) | NTIA's Windows VOACAP. Neither yet, a small hand-picked test table meanwhile |
| 11 | The comms console needing reach (S3; RT6 graded it high) | **With slice 1, a setting off by default** (the agent's lean) | After slice 1. With slice 1, on by default |
| 12 | How often conditions change | **Each game hour**, as the tables are hourly (the agent's lean) | A few phases a day |
| 13 | Where slice 1 shows band conditions | **The station and the world map**: the station's band panel and the world map's band rose | The station first, the world map later (the agent's lean). The world map first |
| 14 | The grey line and skip-zone pictures (RV9, RV10, RV13) | **A later slice, off until picked**, each measured before and after (the agent's lean) | In slice 1, off until picked. Not at all |
| 15 | What goes ahead beside the tables (several could be picked) | **All four**: the kit and its Defs; the band panel and band rose against test fixtures; the ground wave from a published curve (ITU-R P.368); the kit's art | (The agent leaned to the first two) |

The owner's words with the cards: "We can still implement HF in other ways", and "it doesn't have to RELY on the comms console".

### What follows from the second round [A]

- **What is built now, and what waits**: the tables, the kit (40 m and 20 m as bands, SSB voice as a mode, the dipole and the manpack,
  sized by wavelength), the band panel on the station and the band rose on the world map, the ground wave, and the art. **HF's
  skywave reach in play** waits for the owner's first look at the radio's rows; until then the panel and the rose run on test fixtures
  in the tests only, never in a Def, as the radio's rules forbid a figure with no source.
- **The ground wave** follows ITU-R P.368 (ground-wave propagation curves), tabulated as VOACAP's predictions are; **not yet read**:
  its figures are checked against the recommendation before they go into a Def.
- **The solar cycle's tables**: VOACAP is run at a few sunspot levels (about four, from a quiet sun to a busy one) and the game
  looks between them; the cycle's length in game years is a rule figure, authored.
- **The pictures that wait**: the grey line, skip-zone rings and the flare's wash (RV9, RV10, RV13), each in a later slice, off until
  picked and measured, as the radio's performance rules ask. The band rose (RV12) comes with slice 1.
- **The art**: by the usual route, the owner choosing paid or a night run each time.
- **The tool is installed** (28 Nov 2026, at the owner's request): WSL had only Docker Desktop's own distribution, so Ubuntu 24.04 LTS
  was added under the name `Ubuntu-24.04`, its disk on K: (`K:\wsl\Ubuntu-24.04`, the owner's drive for new local data). voacapl
  (commit c12a98b of 29 Mar 2026) was built from its source with Ubuntu's gfortran and installed to `/usr/local/bin`; its data files
  are in `/root/itshfbc`, and its own example ran (a MUF of about 16 MHz). The scripts run it as root with `wsl -d Ubuntu-24.04 -u
  root`; a user of the owner's own can be added at the first plain `wsl -d Ubuntu-24.04`.

### The trial run (28 Nov 2026)

On the owner's go-ahead, a trial to measure the time and size before the full run: June, midpoint latitudes 60°S to 60°N in steps of
30°, paths of 100 to 5,000 km running north and south through longitude 0 (so universal time is the midpoint's local time), four
sunspot levels (10, 50, 100, 150), every hour, 40 m (7.1 MHz) and 20 m (14.2 MHz) in each run, isotropic antennas at both ends and
1 kW, so the loss is the path's own and our link budget adds each antenna's gain. Man-made noise was set to VOACAP's "remote" (164),
leaving mostly natural noise for the colony's own sources to add to [A].

| Measured | Figure |
| --- | --- |
| Runs | 140, none failed |
| Time | 0.01 s a run; 0.3 s for all 140, eight at a time at low priority (`nice 19`) |
| Size | 580 KB as plain JSON, for 2 bands and 5 figures a band an hour |

What VOACAP says (each figure **from VOACAP**, read from the trial's output):

| Path | 40 m | 20 m |
| --- | --- | --- |
| 1,000 km at 30°N, sunspots 100 | Open at night (loss 121 dB); absorbed at noon (172 dB) | Mostly closed; best in the afternoon (open 59% of days at 16:00) |
| 3,000 km at 30°N, sunspots 100 | Open at night (132 dB); gone by day (290 dB at noon) | Open day and night; least loss at night (135 dB) |
| 100 km at 30°N | Open 30% to 96% of days through the day | Closed at every hour: the skip zone |
| 2,000 km at 60°S (southern winter), sunspots 50 | Open; best by day | Closed at night, open by day |

**What follows** [A]: the time is no concern (a full year, more latitudes, longer paths and every band would be some ten thousand
runs, about a minute). The size is: packed as bytes (a figure in one byte each), a full set is a few megabytes for two bands, so the
tables ship as a compact binary file, not JSON. **Still to settle before the full run**: VOACAP's ionosphere is Earth's, tied to
Earth's magnetic field, which a RimWorld planet does not have; the trial used one meridian. The full run would take paths at several
longitudes and in several directions and average them, so a planet gets Earth's typical ionosphere rather than one meridian's. An
approximation, labelled as such.

### The full run (28 Nov 2026)

`python scripts/hf-tables.py run` (the table maker, `scripts/radio/hf_tables.py`, with its tests in `tests/test_hf_tables.py`):

| Axis | Points |
| --- | --- |
| Months | 12 |
| Sunspot number | 0, 50, 100, 150, 200 |
| Midpoint latitude | 80°S to 80°N in steps of 10° |
| Path length | 50 km to 19,000 km, 19 points |
| Local hour | 24 |
| Bands | 80 m to 10 m, eight (40 m and 20 m packed for slice 1) |
| Each cell | 8 paths: longitudes 90°W, 0°, 90°E and 180°, north-south and east-west; open share and MUF a mean, loss and fade a median |

| Measured | Figure |
| --- | --- |
| Runs | 155,040, none failed (every run checks VOACAP read the frequencies asked for) |
| Time | 9 min 53 s, eight at a time at low priority |
| Packed, 40 m and 20 m | 3,304,881 bytes (`hf-propagation.bin`, format 1, with `hf-propagation.json` saying how it was made) |
| Every band's results | 293 MB of JSON in the work folder (the setting `hfTablesPath`, K: on the owner's machine), never committed |

**A fault found and fixed on the way**: the frequency card was one column out, which VOACAP read silently as another frequency
(14.20 MHz as 214.2 after a five-figure frequency). The trial's two bands happened to read correctly; the full run's eight would not
have. The worker now refuses any run whose echoed frequencies differ from those asked.

What the tables say (each figure **from VOACAP**, as averaged here):

| Path | What VOACAP gives |
| --- | --- |
| 20 m, 3,000 km at 40°N, noon | The MUF rises with the sun: 24 to 38 MHz in January and 19 to 26 MHz in June, from sunspots 0 to 200; the winter noon MUF is the higher (the F2 layer's winter anomaly, which VOACAP's maps carry) |
| 40 m, 1,000 km at 40°N, June | Open at night (loss 121 dB), absorbed at noon (161 dB) |
| 20 m at 40°N, June noon, by length | No path to 300 km, barely at 750 km, open from 1,500 km: the skip zone |

**The open share is not the whole of "open" (3 Dec 2026)**: since Radio 0.147.0 the forecast also asks whether the signal left over is strong enough
for Morse or speech ([radio-visuals.md](radio-visuals.md#the-forecast-counts-how-strong-it-is)).

**The open share, explained and replaced (28 Nov 2026)**: in the first full run, 20 m over 3,000 km at June noon read open on 0.67 of
days at sunspots 0 and 0.46 at 100, though the MUF rose. The eight paths behind that cell, run one by one, showed why: VOACAP's method 30
gives each frequency's MUFday against **the one mode it judges most reliable** at that frequency, and on some paths it picks two F2 hops
for 14.2 MHz, whose 1,500 km hops have a lower MUF than the single 3,000 km hop. On the 90°E path at sunspots 0 the circuit's MUF was the
highest of the eight (21.5 MHz) and its 20 m MUFday the lowest (0.30), while 18.1 MHz on one hop read 0.87. A band is open when **any**
mode carries it, so MUFday undercounts. The deck now runs **method 3** after method 30: the circuit's median MUF with its lower and upper
deciles, the FOT (the MUF is above it on 90% of days) and the HPF (above it on 10%), **from VOACAP**. A band's open share is the chance the
day's MUF is above its frequency, a normal spread about the median taken from the FOT below and the HPF above (the shape between
VOACAP's three figures is the agent's choice). Rerun the same day: 155,040 runs, none failed, the same 3,304,881 bytes packed. 20 m over
3,000 km at June noon now reads open every day at every sunspot level (the FOT is 17 MHz or more), the sun showing instead as 15 dB more
absorption from sunspots 0 to 200; 40 m over 1,000 km at midnight opens from 0.40 to 1.00 of days; 20 m at 300 km stays shut (the skip
zone). Over 3,264 cells checked (every latitude, four lengths, every hour, both bands), none falls by more than 0.15 as the sunspots rise.

## The owner's third round (28 Nov 2026)

The owner chose by card to build HF's slice 1 together with the QSL cards' band and mode, in one release ("Both in one release", of
"cards first", "HF first" and that), then answered four cards on it; the chosen option first and marked.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 16 | Where the ground wave's figures come from (ITU-R P.368) | **GRWAVE in WSL** (the agent's lean): the ITU's own program behind P.368, its terms checked, built beside voacapl, making a small table | Norton's flat-earth formula in our rules, no install. P.368's printed curves read by eye |
| 17 | How the dipole sits on the map (a half wave is about 20 m on 40 m and 10 m on 20 m) | **All three, as separate builds with their own trade-offs**: the owner's words, "Can all three be offered, maybe, with varying factors, upsides, and downsides?" | One only: an inverted V on one mast (the agent's lean); a full flat dipole on two masts; a shortened dipole with loading coils |
| 18 | Where the band panel and band rose show in this release | **Dev mode only for now** (the agent's lean): drawn from the real tables, shown to players when skywave goes in | Shown to everyone now. Tests only, as chosen in the second round |
| 19 | The HF kit's art | **Paid, now**: the owner's words, "we've had awful luck with this kind of thing and our local, LLM." | Tonight's night run (the agent's lean). The night run, testing before it with the game's missing-texture shapes |

A fifth card the same day, once GRWAVE turned out retired (the ITU's Study Group 3 software page files it under "Deprecated Data
Products"; P.368-10's own figures are titled "LFMF Ground-wave propagation curves" and say its software "is an integral part of this
Recommendation"):

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 20 | Which ground-wave program to build in WSL | **LFMF, the current one** (the agent's lean): NTIA's C++ model, 0.01 to 30 MHz over a smooth Earth, antennas under 50 m | GRWAVE anyway (P.368-9's Fortran, no new packages). Both, one checked against the other |

### Slice 1, as designed (28 Nov 2026) [A]

What goes in, and what each costs (the radio's rule: the cost is written before it is built).

| Piece | What it is | Cost |
| --- | --- | --- |
| **Ground-wave table** | LFMF run offline for six grounds, eight bands, both polarisations, three heights at each end and 16 distances (1 to 500 km); about 14 KB shipped | Read once, the first time an HF link is weighed |
| **The HF tables** | VOACAP's, as packed above (3.3 MB), shipped for the atmospheric noise in play and the dev-mode panel | Read once, at first use |
| **HF in a link between tiles** | An HF band's path loss is the ground wave over the two ends' grounds (P.368's Millington method, two sections, half the path each), at HF's own 30 km a tile; no horizon, no hills (smooth Earth); the receiver's floor adds VOACAP's atmospheric noise at its latitude, season, hour and the sun's cycle | A few table look-ups a link, when a link is weighed, as today |
| **The sun's cycle** | Sunspots from a cycle about three game years long (the owner's card 9), its phase from the world's seed, so nothing is saved | One sum when asked |
| **The kit** | 40 m and 20 m bands, SSB voice, an **HF station** of its own (100 W, SSB) on coax, **three kinds of dipole** for each band (full flat, inverted V, shortened with coils: card 17), a **manpack** worn like a hand-held (20 W, a whip) | As every station, antenna and hand-held now |
| **The band panel and band rose** | In dev mode only (card 18): the station's forecast by band, and a ring of directions around the colony on the world map | Only while dev mode is on and the station is selected, recomputed each game hour |

**What this slice gives in play, honestly**: HF's ground wave reaches tens of kilometres, a tile or two at HF's scale, and only with
vertical antennas (the manpack's whip): **a horizontal dipole's ground wave dies within a few kilometres**, as every operator knows.
The dipoles earn their place with skywave and NVIS, the next slice. Settlements stay out of HF reach until then (they are many tiles
away). On one map, HF links keep free space and the thermal floor, a simplification: over a few hundred metres the margin is huge
either way.

**The grounds** (ITU-R P.527-6, the Attachment to Annex 1, Figure 24, kept there "as a convenience to users of Recommendations ITU-R
P.368 and ITU-R P.832"; **read by eye** from the graph at 7 to 14 MHz, where every curve is flat): sea water (average salinity) εr 70,
σ 5 S/m (P.368-10's Figure 2 gives the same); wet ground 30 and 0.01; fresh water 80 and 0.003; medium dry ground 15 and 0.001; very
dry ground 3 and 0.0001; fresh-water ice at −1 °C 3 and about 0.00006. Which biome is which ground is the agent's mapping, by the biome's
name. LFMF's surface refractivity is 301 N-units, as its own example uses (the agent's choice). LFMF's terms: works of NTIA employees
"are not subject to copyright protection within the United States"; elsewhere NTIA grants "the non-exclusive irrevocable and
unconditional right to print, publish, prepare derivative works and distribute", asking for "appropriate acknowledgments" (its
`LICENSE.md`, read 28 Nov 2026). Installed the same day at the owner's word: `build-essential` and `cmake` in `Ubuntu-24.04`, LFMF
(commit 5fd4962 of 23 Nov 2026, version 1.1) built in `/opt/lfmf`. Its first run: 40 m over 30 km of medium dry ground, both antennas
vertical at 2 m, a basic transmission loss of **128.6 dB** (free space alone would be about 79 dB).

## The owner's fourth round (28 Nov 2026)

Put as cards when the owner asked to "continue the leftovers"; the chosen option first and marked.

| # | Card | Chosen | Not chosen |
| --- | --- | --- | --- |
| 21 | Skywave before the owner's first look at rows 699 to 731 (card 8 said it waits) | **Build skywave now** (the agent's lean): HF by the sky, settlements on HF, the forecast shown to players, S3 as a setting off by default | Wait for the owner's look. Skywave behind a setting, off by default |
| 22 | Which leftover next | **QSL cards in play** (the agent's lean) | The QSL album and certificates. HF's pictures (grey line, skip rings, the flare's wash) |
| 23 | The dipoles' wire mast | **All of them**, the owner's words: "I think we can make use of all of these! Each having varying properties to the other with different advantages to disadvantages, etc. and depending on the type, it could perhaps match its variant in the real-world to some extent" | Keep try 2. Try 1. Taller still. A lattice tower (each offered alone) |

### Slice 2, as built (Radio 0.64.0) [A]

- **The skywave**: for an HF band between two tiles, VOACAP's loss for isotropic antennas at the path's midpoint (its latitude and its
  local hour), the season and the sun's cycle, at HF's 30 km a tile. **Open or shut** is a roll held for the game day and the path
  against VOACAP's share of days open, so a path opens and shuts as the share rises and falls through the day.
- **Antennas toward the sky** (the agent's simplified model): the takeoff angle from one F2 hop reflecting at 300 km, hops of at most
  3,500 km; a flat dipole gains or loses by its height in wavelengths (its direct and reflected rays over a perfectly reflecting
  ground, up to +6 dB), an upright whip loses as the angle rises (the cosine), neither below -20 dB. A 40 m dipole at 10 m (a quarter
  wave) favours the sky overhead (NVIS); at 21 m (a half wave) it is in a null overhead and favours far places.
- **The stronger of the sky and the ground carries the call**; the floor has the sky's noise at each receiver (slice 1).
- **Settlements have HF** (their radio's bands), so every faction feature that searches for a settlement in reach finds far ones while a
  band is open. The search kept its 100 tiles (3,000 km at HF's scale) until Radio 0.137.0; it is now the
  [whole planet](archive/radio-hf-planet.md).
- **S3**: a postfix on the game's console list (`Building_CommsConsole.GetCommTargets`), leaving out factions the colony's radio does not
  reach, while the setting is on; off by default.
- **Cost**: two table look-ups more per HF link weighed, as links are weighed today; nothing per tick.

**The masts, as the owner chose (card 23)** [A: the mapping of picture to kind]: each dipole keeps the guyed steel pole with a pulley
(try 2, 10 m; 8 m for the V and the shortened dipole) and takes either of two upgrades: a **telescopic mast** (try 1's slender pole,
15 m, cheap and quick to raise) or a **lattice tower** (a paid picture, 25 m, dear and slow). Height is the real trade: low for the region
round the colony, high for far places. **As built (Radio 0.64.0)**: two upgrades on every dipole (`PhobosRadio_UpgradeMastTelescopic`,
`PhobosRadio_UpgradeMastLattice`, the figures `heightMetres` and `mastKind`; the taller wins when both are fitted), and the dipoles drawn
from their parts into the map's mesh (`Building_PhobosDipole`, laid out by the game-free `DipoleLayout`, tested), since a picture for
every dipole, mast and facing would hold about 160 MB of graphics memory; the parts hold under 1 MB, and the placement ghost's pictures
(48 px a cell, the pole) about 1 MB. The lattice tower is paid (US$0.110 for two tries, try 2 shipped until the owner picks on the
Picks page); the telescopic mast is the wire mast's try 1, the pole its try 2. Not tested in game (row 783).

**The reader** [A]: `HfTable` (`src/PhobosRadio/Physics/HfTable.cs`, game-free, tests in `HfTableTests`) reads format 1 and looks up a
path's MUF, share of days open, loss, fade and the noise at the far end, between the grid's points in every axis: the year and the hour
wrap round, the sunspots, latitude and length hold at their ends; a corner with no usable path counts as the most lossy packed path, so
the loss rises smoothly towards it. The game maps its own year onto the year's fraction when slice 1 is built.

**Shipping** [A]: the packed file goes into the mod with slice 1, with VOACAP named in `THIRD_PARTY_NOTICES.md` then; the same voacapl
and grid give the same tables, so nothing generated is committed before.

## The WARC bands (Radio 0.108.0, 30 Nov 2026)

The owner's card of 30 Nov 2026, "The WARC bands (30, 17, 12 m)", after "What's next, other than testing?". It completes HF's amateur
bands: the full run (above) had made every band's results, so the work was packing, Defs and kit, with no new run.

| Piece | As built | Label |
| --- | --- | --- |
| Bands | 30 m 10.10 to 10.15 MHz, 17 m 18.068 to 18.168, 12 m 24.89 to 24.99; each at the frequency its table was run at (10.12, 18.10, 24.94) | Edges as commonly allocated, **unverified** against the ITU Radio Regulations |
| Tables | Both packed with all eight bands: the sky's 11,823,933 bytes (from 7,564,407 for five), the ground wave's 55,408 (from 34,666) | `hf-tables.py pack`; `ground --repack`, new, packs the kept LFMF results without running it again |
| Dipoles | A flat and an inverted V for each: 30 m 14 and 10 cells, 17 m 8 and 6, 12 m 6 and 4; gains, heights and masts as the 15 m pair's; no shortened kind, as for 15 and 10 m | [A], lengths at 1 m a cell as the others |
| Multi-band kit | Every set naming 15 m and 10 m names the three too: the HF station, manpack, settlement radios and kits, the vehicle HF sets; the vehicle whips' gains set between their neighbours' | [A] |
| Trap vertical | SWR 3:1 on the three, matched by the station's tuner: a common trap vertical's coils are tuned for 80, 40, 20, 15 and 10 m only | [A], 3:1 authored |
| Long wire | SWR between its neighbours' figures; its own tuner matches it anyway | [A] |
| Fan wires | The 80 m fan adds all seven higher bands, the 40 m fan six (30 m up), the 20 m fan four (17 m up); same steel and 0.5 dB each | [A]; the steel unchanged, a simplification |

**Cost** [A]: the sky table is read once at load into memory, about 4.3 MB more; a call looks up one more band index per band a radio
names, as before. Nothing new runs per tick.

## 160 m, the top band (Radio 0.111.0, 30 Nov 2026)

The owner's card of 30 Nov 2026, "160 m, the top band", with two more answered by card the same day: the trap vertical stays tuned by
the set's tuner on the WARC bands (as built in 0.108.0), and 30 m stays open to every mode, its band plan mentioned in the guide only.

**The four questions** [A]:

| Question | Answer |
| --- | --- |
| What it lets the player do | Talk with the region round the colony by night, and far in winter; reach furthest along the ground by day from an upright antenna |
| What it stops them doing | Nothing new; its antennas take room (80 cells for the flat dipole) |
| How it changes play | 160 m is a night and winter band: a colony with an inverted L keeps in touch along the ground by day and by the sky by night |
| What outside notices | Other factions' settlement radios work it, so they answer on it; the QSL cards and logbook take its calls as any band's |

**Risk**: none to the player's things or people; no setting (agent's grade, for the owner).

### Below VOACAP's floor

VOACAP is stated for 2 to 30 MHz, and ITU-R P.1147 (sky wave below about 1.7 MHz) stops short of it, so 160 m falls between the two
methods. A probe of 30 Nov 2026 ran voacapl at 1.85, 2.0 and 3.6 MHz on four paths:

| Path (month, sunspots, latitude, length) | Hour | Loss at 1.85 / 2.0 / 3.6 MHz (dB) | Noise at 1.85 / 3.6 MHz (dBW) |
| --- | --- | --- | --- |
| January, 50, 40°, 500 km | night | 100 / 100 / 104 | -140 / -147 |
| January, 50, 40°, 500 km | noon | 167 / 165 / 146 | -158 / -166 |
| January, 50, 40°, 1500 km | night | 120 / 120 / 121 | -141 / -148 |
| July, 50, 40°, 1500 km | night | 123 / 123 / 123 | -142 / -148 |

At 1.85 MHz voacapl stays within 2 dB of its own 2.0 MHz figures: its absorption term varies smoothly through the floor. By night 160 m
loses about what 80 m does; by day 15 to 20 dB more (the sky swallows it); its noise is 6 to 7 dB above 80 m's. All as on the real
band. **The tables were run at 1.84 MHz and are a mild extrapolation**, labelled so in `hf_tables.py`. The ground wave needs none:
LFMF covers 10 kHz to 30 MHz.

### As built [A]

| Piece | As built | Label |
| --- | --- | --- |
| Band | 1.800 to 1.875 MHz, as the Australian Advanced class has it to the agent's knowledge (the class licence adds 160 m to that class, `radio-reference-checks.md`, but its edges are not recorded there); elsewhere to 2.0 MHz | Edges **unverified**; centre 1.84 |
| Tables | The full grid run again with nine bands: VOACAP 155,040 runs and LFMF 15,552 points, none failed. **The eight earlier bands came out byte for byte as shipped.** The sky's 13,243,775 bytes (from 11,823,933), the ground wave's 62,322 (from 55,408) | Work folder renamed in place; the eight-band one kept on K: beside it |
| Dipoles | Flat 80 cells, inverted V 57, shortened 27 (-8 dBi, its coils losing more than 80 m's); a 160 m fan adds every higher band | [A], about twice the 80 m ones' lengths |
| Inverted L | A wire up the near mast and 30 cells across to a far one; tuner at its foot, matched at the antenna (0.5 dB); 160 m and 80 m; upright, 0 dBi, 3 dB more colony noise | [A]; real ones run a quarter wave and more of wire against radials |
| Kit that works it | HF station, long wire (-9 dBi: a tenth of a wave), settlement radios and kits, vehicle sets (whips about 7 dB below their 80 m figures) | [A] |
| Kit that does not | The manpack (one gain for every band, -8 dBi, would overstate a short whip on 160 m by far) and the trap vertical (not made for it) | [A] |
| Masts | Every 160 m dipole and the inverted L take both mast upgrades; the WARC dipoles too, left off in 0.108.0 (a fix) | |
| Pictures | Drawn as the others; the 160 m flat one at 32 pixels a cell, so its picture stays under 4,096 pixels wide | |

**Cost** [A]: the sky table is held in memory as read, 1.4 MB more; a call looks up one more band index for a radio that names 160
m. Nothing runs per tick.

## Sources

- The radio design, `radio-framework-design.md` (18 Oct 2026): the Phase 2 roadmap, the HF and NVIS rows, the sun.
- Franke, Somerville and Taylor, "The FT4 and FT8 Communication Protocols", QEX July/August 2020: FT8's threshold, **checked**
  (`radio-reference-checks.md`).
- The Radiocommunications (Amateur Stations) Class Licence 2023 (Australia): bands and power, **checked**.
- VOACAP: [NTIA/ITS](https://its.ntia.gov/software/high-frequency/voacap-propagation-model/) and the voacapl port
  ([licence](https://github.com/jawatson/voacapl/blob/master/LICENSE)), the method the owner chose; its terms checked 28 Nov 2026, its
  predictions not yet run.
- ITU-R [P.368](https://www.itu.int/rec/R-REC-P.368/en) (ground-wave propagation curves, 10 kHz to 30 MHz): the ground wave's
  source, the owner's pick of 28 Nov 2026, **not yet read**.
- ITU-R [P.533](https://www.itu.int/rec/R-REC-P.533/en) (HF propagation prediction) with its reference software
  ([ITURHFProp](https://github.com/ITU-R-Study-Group-3/ITU-R-HF)), and ITU-R P.372 (radio noise): references, **not yet read**.
- Our records: [radio ties](radio-ties-with-other-mods.md) (RT6, RT18), [the comms console](radio-comms-console.md) (S3),
  [radio visuals](radio-visuals.md) (RV9 to RV13), [world elevation](world-elevation-and-descents.md) ("HF does not care" about
  elevation), [project direction](project-direction.md) (the tile scales).

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X39: HF as the slow way home for a device where nothing else reaches.

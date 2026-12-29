# Third-party libraries worth taking on (6 Dec 2026)

**Status (30 Dec 2026):** partly built, and kept current as the licence list. **Built:** diagrams, flame graphs and search in
Companion, the shape comparison for screens, and the four chemistry libraries behind the substance estimates. **Not built:**
NTIA's P.528 tables for aircraft and radar, FT8 and SSTV shapes for the Waterfall tab, looked-up chemistry values. **Waits on:**
the owner's word to build P.528.

The owner asked: **"Are there any third-party libraries we can take advantage of (with appropriate licensing and such) for either our
mods or even Companion?"** [O] This record keeps the answer, the four cards put and the owner's choices, so a later change of mind
starts from the same list.

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise.

## Before you start

- **Our mods ship only our own assemblies** [A]. Two mods carrying the same third-party DLL at different versions leave the game
  loading one of them, and the other mod breaks. So a library for the mods runs on the owner's PC and **only what it makes ships**:
  tables, pictures or values, as VOACAP's HF tables and NTIA's LFMF ground wave already do (`radio-hf.md`). Nothing here costs
  anything in game beyond reading what it made.
- **Already in use, so not new:** VOACAP (voacapl in WSL), NTIA's LFMF, ITURHFProp (already a cross-check option in `radio-hf.md`),
  Pillow and numpy (the kit's screen checks, `png.py`), ffmpeg (all audio), and in the Companion ECharts, three.js and Shiki. The
  Companion's and the kit's `THIRD_PARTY_NOTICES.md` list everything carried today.
- **Every install is the owner's** (the shared rules): each Python library below is a `pip install` the owner runs, and each NTIA
  model is built in WSL at the owner's word, as LFMF was on 28 Nov 2026.
- **A new library goes into its repository's `THIRD_PARTY_NOTICES.md`** in the commit that first uses it.

## Looked at and set aside

| Candidate | Why not |
| --- | --- |
| Prepatcher (Zetrith) | Does not work on RimWorld 1.7 (`rimworld-1.7-readiness.md`: keep it off) |
| dssim | AGPL-3.0 |
| fldigi | GPL; ft8_lib and pySSTV do what we need under MIT |
| SGP4 satellite tracking | Needs real orbital elements; our planet is invented and `OrbitRule` already covers what the game needs |
| FastNoiseLite, ZString | The game has its own noise code (`Verse.Noise`); a speed library inside a mod brings back the shipped-DLL clash |
| Tantivy (search) | The SQLite we already bundle has full-text search (FTS5) |
| speedscope | ECharts, already carried, can draw a flame graph |

## The owner's cards (6 Dec 2026)

### 1. Radio models from NTIA

Asked: which NTIA models to take on, each run on the owner's PC in WSL, with only our tables shipped.

| | Option | What it meant |
| --- | --- | --- |
| **Chosen** [O] | **P.528 now, ITM later** (the agent's lean) | P.528 serves the most work underway (radar, aircraft, air defence). ITM waits until the terrain rule gets its turn. Each licence file is read before use |
| | Both now | P.528's tables and an ITM check of `TerrainRule` in the same round |
| | P.528 only | ITM off the list |
| | Neither for now | Keep the radio's current rules |

- **[NTIA P.528](https://github.com/NTIA/p528)**: the US reference implementation of ITU-R P.528-5, air-to-ground path loss from
  125 MHz to 15.5 GHz, adopted by the ITU-R as its reference software ([ITS, 2019](https://its.ntia.gov/about/news-articles/2019/its-open-sources-p528-reference-software-implementation/)).
  For aircraft radios, radar on aircraft, air defence and radar on the move (`radar-on-the-move.md`,
  `radar-and-air-defence.md`), as tables made the way VOACAP's are.
- **[NTIA ITM](https://github.com/NTIA/itm)** (Longley-Rice, later): the yardstick for `TerrainRule`'s single knife-edge, a labelled
  simplification. A check of our figures, not a replacement for the rule [A], because the radio's first concern is performance.
- **Licence:** LFMF's `LICENSE.md` (read 28 Nov 2026) says works of NTIA employees are not under copyright in the US. P.528 and ITM
  come from the same NTIA group, but **their own `LICENSE.md` files are not read yet**: read each before use. A third-party index
  lists both as "other".

### 2. Real radio modes: SSTV and FT8

Asked: what to make with pySSTV (SSTV, MIT) and ft8_lib (FT8, MIT), which produce the exact signal a real station sends, not an
imitation of a sound.

| | Option | What it meant |
| --- | --- | --- |
| **Chosen** [O] | **Waterfall pictures only** (the agent's lean), with the owner's word: "though we'll have to be careful of the performance" | True FT8 and SSTV waterfall pictures for the radio's screens, from real signals. Visual, so it works whatever the volume |
| | Pictures and sounds | The waterfalls, plus real SSTV audio of in-game pictures and FT8 sounds on the air |
| | Sounds only | Real SSTV and FT8 audio, no new pictures |
| | Neither | Leave the modes as they are |

- **[pySSTV](https://pypi.org/project/pySSTV/)** (dnet, MIT; needs Pillow): Martin, Scottie, Robot36 and other modes, from any picture.
- **[ft8_lib](https://github.com/kgoba/ft8_lib/)** (kgoba, MIT per two secondary sources; **its `LICENSE` file not read yet**). It
  bundles part of KISS FFT, under BSD-3-Clause.
- **Where they fit:** the radio already has a Waterfall tab, drawn from `SignalShape` (`src/PhobosRadio/Physics/SignalShape.cs`,
  Radio 0.145.0; `radio-visuals.md`), always on a software radio's terminal and off by default on the desk (the owner, 24 Nov 2026).
  The real signals would give that tab true shapes for FT8 and SSTV.
- **Performance, as the owner asked** [A]: the signals are made and turned into spectra on the owner's PC (ffmpeg's spectrum
  picture, or the kit's own reader), and what ships is a **small precomputed shape per mode**, a few kilobytes, read once when the
  game loads. Nothing is synthesised, decoded or transformed in game, and the tab draws only while it is open, as now. Measure with
  `python scripts/perf.py` before and after (ask the owner first, as for every recording).
- Sounds synthesised in Python were rejected in Phobos Ostranauts (`sound-generation.md`). This is different: these are the real
  modes' signals, and only their pictures are used.

### 3. The Companion

Asked: which to add. Several could be chosen.

| | Option | What it meant |
| --- | --- | --- |
| **Chosen** [O] | **Mermaid diagrams** | Draw ` ```mermaid ` blocks wherever the Companion shows docs, loaded only when a page has one (the library is large). The shared rules make diagrams Mermaid; the Companion's own docs hold six (`architecture.md`, `art-and-sound.md`, `code-reading.md`), and nothing in the Companion drew them on 6 Dec 2026 |
| **Chosen** [O] | **SSIM for screen checks** | [scikit-image](https://scikit-image.org/) (BSD-3-Clause) beside the pixel count in the kit's `game_screens.py`: SSIM compares shapes and edges, so it ignores one-pixel shifts and smoothing but catches a real change in layout. Optional, as Pillow and numpy are in `png.py`; the owner installs it |
| **Chosen** [O] | **Flame graphs (ECharts)** | A flame graph on the Performance page, drawn with the ECharts already carried; no new library |
| **Chosen** [O] | **Full-text search (FTS5)** | Search across logs, Defs and docs with the full-text search built into the SQLite already bundled (rusqlite with SQLite built in); no new library |

**What a next game needs:** all four are game-free, so nothing more.

### 4. Chemistry

Asked: should real property data from Python libraries back the chemistry build and the gas model, each value labelled with its
source.

| | Option | What it meant |
| --- | --- | --- |
| **Chosen** [O] | **thermo / chemicals** (Caleb Bell; the agent's lean) | Real boiling points, vapour pressures and heats of reaction for recipes and gases; the owner installs them; licences read first. [The fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md) (24 Dec 2026) would also use them to **estimate** an invented molecule's figures, and does so since 24 Dec 2026, with **RDKit** to read a drawn molecule: thermo's Joback method works; it has no Benson method; it cannot estimate boron compounds; and it missed two measured cage amines by 78 and 44 kJ a mole, so a measured value is used wherever chemicals holds one. **Three corrections and a warning from 30 Dec 2026** (same versions): Joback **does not refuse** a molecule its groups cannot cover — given a boron cage it matched one group out of fourteen atoms and returned +76.96 kJ a mole without complaint, so the estimator must check coverage itself; `chemicals` gives **wrong formulas and weights** for boron cages (`B10` for decaborane, no hydrogen, 108.11 against 122.2; `C2H2B10` for ortho-carborane, two hydrogens against twelve); it holds **no thermal figures at all** for ortho-carborane; and the figures it gives for decaborane (solid -28.87, liquid -7.13, gas +47.3 kJ a mole) are the NIST-JANAF tables' (Chase, 1998, reviewed December 1964), matching the NIST WebBook's own page |
| | Those plus Cantera | Also equilibrium and combustion figures (Cantera, BSD-3-Clause), for fires, burners and reactions |
| | Not now | Keep the current authored values |

- **Licence:** MIT as the agent recalls it, **not read yet**: read each package's licence before use.
- **How values travel** [A]: a kit or repository script looks a value up and writes it, with its source and the library's version, into
  the record or the Def's comment; the game never loads the library. Values stay labelled as data from a published correlation, and
  any gameplay rounding is labelled as such (`chemistry.md`, `fire-smoke-and-bad-air.md`).

## The owner's second cards: building the Companion's three (6 Dec 2026)

Asked once the owner said to go ahead with steps 1 and 5, "but just be aware of another two sessions" [O]. The Companion showed no
Markdown docs (the code viewer coloured a `.md` file as code; only the Guide rendered Markdown), and Search was already designed in
the Companion's `docs/search.md` (21 Nov 2026), waiting for the owner's word, which the first card gave.

| Card | Chosen [O] | Not chosen |
| --- | --- | --- |
| **Where Mermaid diagrams appear** | **Code viewer + Guide** (the agent's lean): a `.md` file gets a Read view with headings, tables and diagrams; Guide entries may carry a diagram; one renderer | A Docs reader page (a new page listing each repository's docs and design records); Guide only; Code viewer only |
| **What a flame graph shows** | **Both**: a whole recording's flame graph, per thread, main thread first, a box opening Callers; and the Callers view drawn as one | Per recording, per thread (the agent's lean); From Callers only |
| **Order of work** | **Mermaid, flame, Search** (the agent's lean): smallest first, each its own Companion version | Search first; all three in one release |

## Licences read (6 Dec 2026)

Each file read on 6 Dec 2026. None of them limits publishing what the software makes (tables, shapes, pictures, values): their
conditions attach to copies of the software, which we never ship.

| Library | File read | Licence | What it asks of us |
| --- | --- | --- | --- |
| NTIA P.528 | [`LICENSE.md`](https://github.com/NTIA/p528/blob/master/LICENSE.md) | NTIA's software disclaimer and release, the same text as LFMF's: works of NTIA employees are not under copyright in the US, and NTIA grants the right to "print, publish, prepare derivative works and distribute" | **Acknowledge NTIA's creation of the software** where we use it (the record and the tables' notes), and say we changed it if we ever do. NTIA makes no warranty of "the use of the software or the results thereof" |
| NTIA ITM | [`LICENSE.md`](https://github.com/NTIA/itm/blob/master/LICENSE.md) | The same as P.528 | The same |
| ft8_lib | [`LICENSE`](https://github.com/kgoba/ft8_lib/blob/master/LICENSE) | MIT, © 2018 Kārlis Goba | The notice in copies of the software; nothing for what it makes. Its README says it includes part of Mark Borgerding's KISS FFT; **that part's own licence is not read yet** (upstream KISS FFT is BSD-3-Clause, unverified for this copy) |
| scikit-image | [`LICENSE.txt`](https://github.com/scikit-image/scikit-image/blob/main/LICENSE.txt) | BSD-3-Clause (the scikit-image team), with a few files under BSD-2-Clause and MIT | The notice when it is redistributed; we only run it |
| thermo | [`LICENSE.txt`](https://github.com/CalebBell/thermo/blob/master/LICENSE.txt) | MIT, © Caleb Bell | The notice in copies of the software |
| chemicals | [`LICENSE.txt`](https://github.com/CalebBell/chemicals/blob/master/LICENSE.txt) | MIT, © Caleb Bell; its README asks, but does not require, a citation | The same; cite it where a value is used (our attribution rule asks it anyway) |
| RDKit (added 24 Dec 2026, for [the fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md)) | Its package says BSD-3-Clause; **its licence file is not read yet** | BSD-3-Clause by the installed package's own description (2026.9.3) | We only run it, on the owner's PC; the game never loads it and nothing of it is shipped |
| pgradd / PythonGroupAdditivity (added 30 Dec 2026, on the owner's answer to card `fc-benson-method`: Benson's method from the start) | [`LICENSE.md`](https://github.com/VlachosGroup/PythonGroupAdditivity/blob/master/LICENSE.md), **read 30 Dec 2026** | MIT, "Copyright (c) 2016 Vlachos Research Group", the standard text | The notice in copies of the software, and nothing at all about what the software produces, so its estimates are ours to ship. The project asks, without requiring, that work citing it cite **Wittreich and Vlachos, *Computer Physics Communications* 273 (2022) 108277**; our attribution rule asks it anyway. **Its databases name no separate data terms.** **Installed by the owner on 30 Dec 2026** (pgradd 2.9.14, with pmutt 1.4.17). **What it turned out to be, the same day** [L]: it **refuses** a boron cage and any group it does not know, with an error, where Joback answers anyway; its Benson scheme must be loaded by name (`import pgradd.ThermoChem`); its heat capacities hold from 298 to 1000 K only; and **it adds no correction for the strain of a ring or a cage, nor for symmetry**, so on rings its heat of formation runs low (DABCO: +38.5 against a measured +76.1 kJ a mole; quinuclidine: -50.6 against -4.3) and its entropy far too low. The estimator says so beside every Benson figure |
| Mermaid (Companion 0.154.0) | Each of the 115 packages' `license` | MIT, with d3 (ISC), DOMPurify (MPL-2.0 or Apache-2.0) and others listed in the Companion's `THIRD_PARTY_NOTICES.md` | **elkjs (EPL-2.0 or GPL-3.0) is left out of the build**: the Companion carries nothing copyleft |

**Still open:**

- **The data inside thermo and chemicals.** Their README calls it "a collection of cited and openly published data and equations"
  and names no separate licence for it; the sources behind some values (CRC, Yaws among those it names) have terms of their own,
  not read. Plain physical values are facts, and each will be labelled with its source, but **before a value from a commercial
  compilation goes into a Def, read that source's terms** or take the value from a free source (NIST's Chemistry WebBook) instead.
- **KISS FFT's licence in ft8_lib's copy**: read its `fft/` folder before ft8_lib is run.

## The order

| Step | What | Waits on |
| --- | --- | --- |
| 1 | Read the licence files: P.528, ft8_lib, scikit-image, thermo, chemicals | **Done 6 Dec 2026**, two points open (above) |
| 2 | The owner installs scikit-image, thermo and chemicals (`pip install`), and gives the word to build P.528 in WSL | scikit-image **installed 7 Dec 2026** (0.26.0, on the owner's go); thermo (0.6.1), chemicals (1.5.2) and RDKit (2026.9.3) **installed 24 Dec 2026** by the owner; P.528 still the owner's |
| 3 | SSIM in the kit's screen checks (phobos-modkit) | **Built**, kit 1.207.0 (7 Dec 2026). Measured on a 1280x720 screen of text: full-size SSIM gave a one-pixel shift 0.77 and smoothing (0.953) less than five reworded lines (0.961), so the claim above that it "ignores one-pixel shifts" did not hold. On copies a quarter the size, smoothing and brightness score 0.996 or more and every real change 0.975 or less, so it decides there at 0.99 (agent default). A whole-screen one-pixel shift still counts as a change (0.944) |
| 4 | P.528 tables for aircraft and radar | Step 2 |
| 5 | Mermaid, flame graphs and FTS5 search in the Companion, in that order (the owner's card, 6 Dec 2026: "Mermaid, flame, Search"), each its own version | Mermaid **built** (Companion 0.154.0); flame graphs **built** (Companion 0.155.0, kit 1.204.0); Search **built** (Companion 0.160.0, kit 1.214.0) |
| 6 | FT8 and SSTV shapes for the Waterfall tab, measured before and after | Steps 1 and 2 (Pillow is there already) |
| 7 | Chemistry values from thermo and chemicals | Step 2 |
| 8 | **pgradd for Benson's method**, in the invented-substance estimator (the fine chemicals works, slice `fc-s1`) | **Done 30 Dec 2026**: installed by the owner, and used by `substance-estimate` from phobos-modkit 1.360.0 (slice `fc-s1`, built the same day). **One more finding about `chemicals`** [L]: its heat of formation for a gas falls back to **Joback's own estimate** under the method name `JOBACK` when no table holds the compound, so a value it returns is not always a published one (1-aminoadamantane's -8.8 kJ a mole is such an estimate). The estimator leaves that method out of what it shows as published, and marks Yaws' and the CRC's values with a caution |

Sources: [NTIA/p528](https://github.com/NTIA/p528); [NTIA/itm](https://github.com/NTIA/itm); [NTIA/LFMF](https://github.com/NTIA/LFMF);
[ITS: ITM](https://its.ntia.gov/software/itm); [kgoba/ft8_lib](https://github.com/kgoba/ft8_lib/); [pySSTV on PyPI](https://pypi.org/project/pySSTV/);
[dnet/pySSTV](https://github.com/dnet/pySSTV). Read 6 Dec 2026.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (6 Dec 2026):** chosen by the owner's cards. Step 1 is done: the licence files are read ([below](#licences-read-6-dec-2026)).
Mermaid diagrams are built in D'thorga Companion 0.154.0 (the code viewer's Read view and the Guide), and flame graphs in 0.155.0
(phobos-modkit 1.204.0's `flame` report, and Callers drawn as one). SSIM is built in phobos-modkit 1.207.0 (7 Dec 2026), after the
owner installed scikit-image; it decides on copies a quarter the size, since at full size it did not forgive a one-pixel shift (step 3
below). The rest is not built yet.

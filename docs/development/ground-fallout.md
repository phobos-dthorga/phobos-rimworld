# Fallout in the ground (29 Nov 2026)

**Status (30 Nov 2026):** slice 1 built at the owner's word (fallout with a place: ground zero, a plume downwind, patches, no end
day, the overlay once the Geiger research is done), in D'thorga Framework 0.390.0, D'thorga Patches 0.52.0 and D'thorga Medical 0.39.1. Slices 2 to 4 are
proposals only.

**Gotchas first:**

- **Fallout no longer ends on a set day.** It fades by the 7:10 rule until its hottest cell is under 10 µGy an hour: years of game
  time on a strike's plume, though very low after the first weeks. The weapon's `falloutDays` now times only Dubs Rimatomics' sky and
  plants.
- **Where you stand matters.** Before, every person on a map took the same fallout dose; now each takes the rate on their own cell.
  Upwind of a blast there is little; on the plume, as much as the whole map had before.
- **Fallout laid before Framework 0.390.0 keeps lying evenly over its map until its own end day**, as it was saved. Nothing is
  converted or removed.
- Labels: **[O]** the owner's choice, **[A]** authored (a gameplay figure), **[P]** from a published source, **[AC]** the agent's
  choice for the owner to revise (also in `config/decisions.json` where it is a real fork).

## Where it came from

The owner, 29 Nov 2026: "in terms of nuclear explosions, etc. when it comes to our radiation model, can we make it a part of the soil,
etc. just in terms of how it lingers with the environment afterwards?" Our fallout then was one dose rate for the whole map
(`MapComponent_PhobosFallout`, Framework 0.364.0), switched off at the end of a roll of days: a strike's at 10 to 30 days, while still
giving about 50 mGy a day in the open at day 10. The radiation bursts record listed "Fallout is Rimatomics' map-wide condition, not a
plume downwind" among its limits. The agent proposed four slices; the owner, 30 Nov 2026: "Alright, let's proceed with Slice #1" **[O]**.

## The four questions (slice 1)

- **What it lets the player do:** read the ground. See where fallout lies (the overlay, a reading per cell), know which way it drifted
  (the message), and keep people off the hot ground, working upwind, rather than only under roofs.
- **What it stops them doing:** treating the whole map as equally dangerous, or equally safe once the days are up. The hot ground stays
  hot for weeks and never quite clean.
- **How it changes the way they play:** where to dig in after a strike depends on the wind; a base downwind of a blast suffers, one
  upwind gets off lightly; paths, fields and work spots can be moved off the plume.
- **What outside the thing notices:** every person on the map, ours or not, takes the dose on their own cell (raiders crossing the
  plume included); a message names the drift; the log names every fall. The radio's weather net, traders, visitors and the world map
  noticing are slice 4 **[AC]**: nothing in slice 1 beyond the map itself.

## Risk

**Moderate [AC], no new setting.** It moves the same fallout that "Radiation from nuclear blasts" (D'thorga Framework, on) already
turns off: most of a struck map now takes less than before, the plume as much, and every cell a low dose for longer. The loss is slow,
shown on the overlay and told by a message, so it stays under the existing setting rather than one of its own.

## What slice 1 does

```mermaid
flowchart LR
  B[A blast with fallout] --> W{A fall on this map<br/>within the hour?}
  W -- yes --> S[Same wind, no message]
  W -- no --> R[New wind, message names it]
  S --> F[A fall: rate, start, shape numbers]
  R --> F
  F --> D[Every 600 ticks: each person takes<br/>dose x share on their cell x cover]
  F --> O[Overlay, when on: rate per cell, hourly]
  F --> E[Let go when its hottest cell<br/>is under 10 µGy an hour]
```

- **A fall's shape** (`FalloutPatternRule`, game-free, tested): the largest of a bell round ground zero (to about a third at its
  radius), a plume downwind (to about a third every plume length along it, a bell across it starting at the plume width and widening
  with distance) and a little everywhere; times smooth hot and cold patches from a seed. The picture is the idealised fallout pattern
  of Glasstone and Dolan, chapter IX **[P]**, squeezed onto a map of a few hundred cells **[A]**.
- **The wind**: the game's wind has a speed and no direction (read in its `WindManager`, 30 Nov 2026), so a fall rolls its own heading;
  falls on one map within an in-game hour share it, as a cluster of warheads would **[AC]**.
- **The rate** is the weapon's `falloutGraysPerHour`, now meaning the rate on the plume's axis at ground zero; it falls by the 7:10 rule
  (age to the power -1.2 from the first hour, Glasstone and Dolan **[P]**). Beyond about half a year the real decline is slower, as the
  long-lived products come to dominate. **The 7:10 rule is kept to the end** **[O]** (the owner's card, 30 Nov 2026: "Keep the 7:10 rule
  to the end, as now"), over an authored ground half-life or caesium's real 30 years.
- **How long it lies**: until the hottest cell's rate in the open drops below 10 µGy an hour **[A]** (some fifty times natural
  background). Saved as an end tick worked out when the fall is laid, so nothing is recomputed each tick.
- **A neighbouring map** of a strategic strike gets the neighbour share (0.3 **[A]**) drifting in from the edge facing the struck tile
  (the world grid's heading between the tiles), twice as wide, with no ground zero of its own **[AC]**.
- **The dose**: every 600 ticks, each flesh person takes each fall's dose for those ticks times its share on their cell, cut by their
  cover as before (a vehicle's crew by its hull's share). D'thorga Medical's dust on skin and clothes follows that dose unchanged.
- **The overlay**: a toggle among the game's own map overlays, bottom right, only on a map with fallout of ours **[AC]**; five colour
  bands, a tenfold step each, from pale green (10 µGy an hour) to dark red (100 mGy an hour or more); the reading under the cursor in
  grays, milligrays or micrograys an hour in the open. Worked out once an in-game hour while shown; a share grid per fall is kept in
  memory only. Its icon is borrowed from the game's pollution overlay until our own is drawn (queued for the local icon run,
  `assets/phobos-framework/requests/fallout-overlay-icon.json`). **It shows once the colony can measure radiation** **[O]** (the
  owner's card, 30 Nov 2026: "Shown once the Geiger research is done"): with Dubs Rimatomics, once its Portable radiation detectors
  research is done (god mode counts); without Rimatomics, always, as nothing else measures it. Before then the message says nobody
  can tell exactly where it lies. The check is D'thorga Framework's `Dosimeter`, which D'thorga Medical's doctor's estimate now reads
  too. The other options were a survey job revealing cells (slice 2) and shown from the start.
- **Saves**: a fall saves its rate, start, end, source and eleven shape numbers under stable keys; a fall saved before 0.390.0 has
  `shaped` false and lies evenly, as before, until its own end. Nothing else is saved.

### The figures

| Weapon | Rate at the first hour (Gy an hour) | Ground zero (cells) | Plume length, width (cells) | Lies, hottest cell (game days) |
| --- | --- | --- | --- | --- |
| A strategic strike (IRBM, through D'thorga Patches) | 1.5 | Its fireball, 25 | 140, 18 | About 1,100 |
| The same, a neighbouring map | 0.45 | None | 140, 36 | About 400 |
| IRBM's Mini-Nuke | 0.3 | Its edge, 27 | 70, 8 | About 300 |
| The nuclear boiler | 1 | Its edge, 28 | 60, 8 | About 800 |
| Any other weapon (Framework's default) | Its own | Its edge | 100, 12 | By its rate |

All **[A]**. Every pattern spreads 0.3 cells a cell, has patches of about 14 cells from 0.6 to 1.4 times, and 3% everywhere. On the
strike's plume axis the rate is under a milligray an hour after about 18 days, the Mini-Nuke's after about 5.

### Other factions

A fall doses every person on the map, whatever their faction: raiders crossing a plume, a struck base's garrison, visitors arriving
later. Nothing in slice 1 lets another faction see or avoid the fallout.

## Limits

- No wind direction from the game, so the drift is rolled, not weather.
- One plume per fall, straight: no shifting wind, no rain-out bands, no terrain shaping.
- The overlay is exact once the Geiger research is done; there is no survey.
- Nothing lingers on maps that are closed or on world tiles: a map's falls go with it.
- Dust carried indoors, crops, animals and water are untouched by place (slices 3 and 4).

## Later slices (proposals, not built)

The facts below are the agent's understanding, **to be sourced from primary references before the slice is built**; none is cited yet.

| Slice | What | Size |
| --- | --- | --- |
| 2. Clean-up | Scraping topsoil into bags to store or bury far away (caesium binds tightly to clay in the top few centimetres); ploughing; a per-cell grid of what is left, one byte a cell, edited only by clean-up. The owner chose the Geiger research over a survey job to reveal the overlay, and the 7:10 rule to the end over a slower tail (30 Nov 2026) | Medium |
| 3. Food and water | Harvests, grazing and water carrying contamination into Medical's dose from inside; potash and lime cutting uptake (our glass chain makes both); soil type per terrain as data | Large |
| 4. Spread and the world | Dust on boots and vehicles; rain moving it; world tiles remembering it; the radio's weather net warning of it; traders and visitors wary | Medium to large |

## Sources

- **[P]** Samuel Glasstone and Philip J. Dolan (eds.), [*The Effects of Nuclear Weapons*, third edition](https://www.osti.gov/biblio/6852629-effects-nuclear-weapons-third-edition),
  US Department of Defense and Department of Energy, 1977 (OSTI 6852629, TID-28061): chapter IX, residual radiation and fallout, the
  t^-1.2 decline and its idealised fallout patterns.
- The game's wind, read from RimWorld 1.7's `Verse.WindManager` (30 Nov 2026): a speed, no direction.

**Linked from [mail and data from anywhere](remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X7: doses taken on fallen ground as lines of the patient's chart.

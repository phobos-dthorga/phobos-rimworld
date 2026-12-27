# Hand-off: the fifteen buildings that cannot turn (13 Dec 2026)

**Status (13 Dec 2026, done):** all fifteen turn: Chemistry 0.2.2, Farming 0.16.2, Framework 0.662.1, Vehicles 0.156.2 and Radio
Framework 0.453.1, test rows 2458 and 2459. The card is out of `config/decisions.json` and `notRotatable` is empty. One thing waits: **the
harbour board's pictures from the side** (below, "Tonight"). The owner answered the Decisions
card `buildings-that-cannot-turn` with **"Make all fifteen turn"**: every one turns, and any picture that looks wrong turned is
redrawn.

From the phobos-rimworld session that finished Companion 0.171.0 to 0.173.0. **The owner asked for it** (13 Dec 2026): "make it a
handoff for another session to work on, this session has already grown quite big".

## Read this first (gotchas)

- **Read the folder rules before starting**: `mods/AGENTS.md` (Defs, changelogs, versions) and `assets/AGENTS.md` (before drawing,
  cutting or exporting any picture, and before touching a texture or paint mask). `src/AGENTS.md` too if a building needs C#.
- **The answer is "all", not "look at each"**: the card's lean was to look first and keep some fixed, and the owner chose
  otherwise. Do not leave any fixed. If one truly cannot turn (an engine limit, not a taste), report it to the owner with the
  reason instead of quietly keeping it.
- **Act on the answer and take the card out in the same commit** (the shared rules): remove `buildings-that-cannot-turn` from
  `config/decisions.json`, and remove each building's entry under `notRotatable` in `config/def-checks.json` in the commit that makes
  it turn. `tests/test_def_checks.py` fails on an entry that excuses nothing, so the two must move together.
- **Five mods are touched, so five versions**: each is a fix (the last number) in that mod's own `CHANGELOG.md`, with a
  "Save compatibility" line. **Take a claim for each version** before choosing it (`python -m phobos_modkit claims take "D'thorga
  Radio Framework 0.x.y" --by <your session>`), and fetch again just before committing. When this was written the RimPacts session
  held "RimPacts move slice 4", which may raise the Radio Framework's version: message it rather than picking round it.
- **Check which way buildings already built face after the change**, on a copy of a save (`python scripts/query-save.py`), before
  writing each changelog's Save compatibility line: a building that could never turn was saved with one facing, and its work spot
  and picture must still be right that way.
- **A work spot turns with its building**: the game turns an `interactionCellOffset` with the building's facing (read
  `ThingDef.InteractionCellOffset` and `ThingUtility.InteractionCellWhenAt` with `query-code.py` for which facing it is written for). Check each bench's spot is still reachable and sensible on all four sides, especially where `hasInteractionCell` sits
  against a wall or a footprint that is not square.
- **The gate takes several minutes**: run `python scripts/check-all.py` with the commit chained on it, in the background, and do not
  edit the files it checks until it ends. Commit named paths only: the D: checkout often holds other sessions' uncommitted work.
- **Picture work uses the owner's GPU**: never while they are playing (wait for their "go"), and keep generation to small batches in
  the moment. Prefer turning or re-cutting an existing picture to generating a new one.

## The fifteen

| Mod | Def | Building |
| --- | --- | --- |
| D'thorga Chemistry | `PhobosChemistry_HydrogenCell` | hydrogen cell |
| D'thorga Chemistry | `PhobosChemistry_AirSeparator` | air separator |
| D'thorga Farming | `PhobosFarming_PulpVat` | pulp vat |
| D'thorga Farming | `PhobosFarming_WoodChipper` | wood chipper |
| D'thorga Framework | `PhobosDispatch_Shuttle` | dispatch shuttle |
| D'thorga Vehicles | `PhobosVehicles_FuelPump` | fuel pump |
| D'thorga Vehicles | `PhobosVehicles_HarbourBoard` | harbour board |
| D'thorga Radio Framework | `PhobosRadio_CoatingBench` | coating bench |
| D'thorga Radio Framework | `PhobosRadio_TypewriterDesk` | typewriter desk |
| D'thorga Radio Framework | `PhobosRadio_NewsRack` | news rack |
| D'thorga Radio Framework | `PhobosRadio_PaperPress` | paper press |
| D'thorga Radio Framework | `PhobosRadio_DryingRack` | drying rack |
| D'thorga Radio Framework | `PhobosRadio_StencilDuplicator` | stencil duplicator |
| D'thorga Radio Framework | `PhobosRadio_RotaryPress` | rotary press |
| D'thorga Radio Framework | `PhobosRadio_Desktop` | desktop computer |

Find each Def, and anything that patches it, with `python scripts/query-defs.py` before reading XML. Each has a single picture
(`Graphic_Single`), which is why the card said turning may need a picture drawn turned, or one per side.

## How the QSL wall did it (the precedent)

The QSL wall was the same until **D'thorga Radio Framework 0.113.1** (commit a6d9d4f3b, the owner's report of 30 Nov 2026 that it
could not be rotated). Read that commit first: it is the pattern to follow. Facing east or west, its cork board lies on its side with
its top to the wall and its cards turned with it. Facing south it is drawn upright, as facing north, so the cards are never upside
down (agent's choice). Walls already built kept their place.

## Suggested order

1. **For each building, decide how its picture turns**, from the picture itself:
   - **Looks right turned as it is** (round, top-down, symmetric): set `rotatable` to true and keep `Graphic_Single`. The game turns
     the picture.
   - **Has a front, text or a light source that would read wrong turned**: give it a picture per side (`Graphic_Multi`: `_north`,
     `_east`, `_south`, and `_west` where it is not a mirror of east), or draw it like the QSL wall.
   - Write the choice for each in a table here, labelled agent's choice, so the owner can revise it.
2. **Make the Defs turn**, mod by mod, checking each work spot (above).
3. **Draw or cut any new pictures** under `assets/AGENTS.md`, then `python scripts/textures.py` to see what needs encoding.
4. **Check a save** for buildings already built (`query-save.py`), and write each mod's changelog entry: what turns now, how its
   picture looks each way, and that built ones keep their facing.
5. **One commit per mod is fine, or one for all five**: they are one piece of work (one card), so one commit is right if splitting
   adds nothing. The commit that takes the last entry out of `notRotatable` also takes the card out of `config/decisions.json`.
6. **Update this record's status line**, and tell the owner each mod's new version, which buildings got new pictures, and that
   all five are ready for them in Companion. A setting is not involved, so nothing to report under the settings rule.

## What was done (13 Dec 2026)

Every choice below is the **agent's choice**, for the owner to revise.

| Building | How its picture turns | What else turns with it |
| --- | --- | --- |
| Hydrogen cell, air separator | Drawn from straight above: the game turns the picture. Lit from one side, so a turned one is lit from another; kept, not redrawn | Pipe ports (already turned with the facing); each picture's small offset, given per side; the second stack |
| Pulp vat, wood chipper | From above: turned | Work spot; the motor, engine and feed rollers (looks now turn); the chipper's chute cell, which was fixed to the north layout |
| Dispatch shuttle | The game's own shuttle, from above: turned | It lands as before where it fits, else north to south (a 3-wide gap takes it); the skyfaller is given the same facing landing and leaving |
| Fuel pump | From above: turned | The charging cable overlay (a single picture drawn with the pump's facing) |
| Coating bench, typewriter desk, news rack, paper press, drying rack, stencil duplicator, rotary press, desktop | From above: turned. A top-down typewriter turned to face north still faces its typist | Work spots (the game turns them); the duplicator's motor |
| Harbour board | **Drawn from the front, so it looks wrong turned**: the new `Graphic_PhobosUpright` lays it on its side east and west and draws it upright facing south, as the QSL wall. Side pictures are asked for | The signal mast and the screen, which replace its picture, follow it the same way |

- **A new check**: `tests/test_def_checks.py` now also fails when a building that turns has an upgrade look without `turns`.
- **Two 1 by 1 things it leaves out, for the owner**: the mooring post and the recon satellite turn (1 by 1 things turn by default) but
  their upgrade looks do not; the mooring post's picture is drawn from the front too. Not in the fifteen, so not changed.
- **Built ones**: the owner's PG22 holds three wood chippers, all facing north (no facing saved), so they stay as they were.

## Tonight

1. **Done, 13 Dec 2026, on the owner's go ("You may begin the GPU queue"):** the six paid side views were made, about US$0.23 of a
   US$3 cap (`assets/phobos-vehicles/generated/run-20261213-1711.md`); every try reads as the same object seen end-on. The background
   AI has looked at all six, and their cards are offered on the Picks page (`K:\phobos-rimworld\art\cards\harbour-sides-paid\`),
   the chalkboard and screen at 172 by 256 and the mast at 256 by 384, the scale of their fronts. The request left `waiting`.
2. **Done, 14 Dec 2026: the owner picked try 1 of each** on the Picks page.
3. **Done, 14 Dec 2026, in Vehicles 0.157.0 and Framework 0.675.0**: the board is `Graphic_Multi`, its side pictures padded onto the
   front's canvas so one draw size serves (agent's choice), and its two looks take `sides` (a new field of `PhobosUpgradeLook`). As
   asked: export each pick as `BoardChalk_east.png`, `BoardMast_east.png` and `BoardScreen_east.png` (`ship_picks.py`,
   which also takes the tries to the art branches), rename the three front pictures to `_north`, set the board to `Graphic_Multi`
   (south falls back to north, west to east mirrored) with a draw size per side, and give the two looks side pictures, which needs
   `PhobosUpgradeLook` to take a picture per side.

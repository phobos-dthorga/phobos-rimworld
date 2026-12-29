# Hand-off: a radioisotope generator that works where it is carried (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "create a handoff for another session to start work with". The session that wrote the
design ([rtg-carried.md](rtg-carried.md)) wrote this for the session that builds it.

**Status (15 Dec 2026):** the vehicle part (RC1 to RC8) is built, in Framework 0.707.0 ([as built](rtg-carried.md#as-built-the-vehicle-rc1-to-rc8)); the mast's generator, amplifier and weather station are built, in Signals and Society 0.488.0 ([as built](rtg-carried.md#as-built-the-mast-step-7-rc9-rc10)); RC11 and RC12 waited for cards and are built since (the listening post in 0.545.0, the beacon in 0.495.0); the caravan is built, in Framework 0.708.0. **This hand-off is done**; RC16 waits, as the owner chose. Before that it read: not started. The design is whole (rows RC1 to RC16, all five cards answered the same day). **The owner chose
by card to build RC1 to RC15 as one piece of work**, in the order vehicle, then mast, then caravan; **RC16 (people who come for one)
waits until after the rest.** No code, Def, setting, picture or test of it exists. No card waits. **Check first** for another session
already at it: `python -m phobos_modkit claims list` (from `external/phobos-modkit/python`), `git log --oneline -20`, and the record's
status line. Take a claim (`claims take "rtg-carried build" --by <your session's name>`) and release it when done.

## What it is, in three lines

- **A packed radioisotope generator stops being an inert box.** In a vehicle (in a cradle fitting, or loose in the cargo) it charges the
  batteries and gives heat; left at a relay mast it powers an amplifier; in a caravan it warms the camp.
- **One input reads what a carried generator makes**, through the one machine-systems model, and every row uses it.
- **No speed, fighting or other boosts.** Power and heat only.

## Read this first (gotchas)

- **The owner's answers bind it** ([the record](rtg-carried.md#the-owners-answers)):
  - **Cradle and loose both work, the cradle better.** Loose in the cargo, a generator gives power only (RC3), and its heat goes into the cargo (RC6).
    The cradle adds engine, battery and cab warmth (RC4, RC5) and the shielding (RC7).
  - **A small dose to people right beside a loose unit, and none through the cradle.**
  - **The amplifier is the first mast extra.**
  - **RC16 is not in this work.** Build nothing of scavengers.
- **The heat is the bigger effect, not the watts.** A real RTG turns about 5 to 7% of its heat into power. Our generators already state
  their heat ([rtg.md](rtg.md#the-four-authored-but-for-rimatomics-figure-of-120-plutonium-for-1200-w): 150 W gives 10.5 game units a
  second, a heater is 21). Use those figures; do not invent a second set.
- **A relay mast needs no power, and must keep needing none** (the owner's card of 5 Dec 2026, [remote-power.md](remote-power.md)). The
  amplifier is an extra a mast gains with a generator left there. A mast without one behaves exactly as today.
- **One machine-systems model** ([machine-systems.md](../machines-and-chemistry/machine-systems.md)). The carried supply is one `VehicleSystemInput`, modelled on
  `Input_SolarAmps` ([Inputs.cs:600](../../../src/PhobosFramework.Vehicles/Schema/Inputs.cs#L600)), feeding the quantities the house battery,
  the cab (`cabTemperature`) and the cold start already read. **No second way for power or heat to reach a machine.**
- **Performance first.** Never walk the cargo every look. Keep the carried generators' list and refresh it when the cargo changes. A
  vehicle with no generator aboard must cost nothing new. Measure with `python scripts/perf.py` once it runs, and **ask the owner first,
  and to save, before anything attaches to their game.**
- **The cradle needs its picture before it ships** (the shared rule in `external/phobos-modkit/rules/designs.md`: an upgrade seen from
  outside is drawn on the vehicle, and an upgrade whose part cannot be drawn yet waits for its picture). Read `assets/AGENTS.md`.
  **A paid picture needs the owner's go, and the owner picks between tries.** Ask for both early, so the picture is not the last thing.
- **`WattsNow` already exists** on `CompPhobosRadioisotope` ([line 57](../../../src/PhobosFramework/Power/CompPhobosRadioisotope.cs#L57)),
  packed or standing, with age. A packed generator is a `MinifiedThing`: read its `InnerThing`. The radar's far sites already do this
  ([RadarSites.cs](../../../src/PhobosRadio/Services/OverHorizon/RadarSites.cs), around line 86): follow them.
- **Packed today it "warms nothing"** ([rtg.md](rtg.md#the-generators-as-built), a stated simplification). This work changes that for a
  carried one. Update that line in `rtg.md` in the same commit.
- **RC13 (the ground station through the polar night) does nothing yet**: the ground station's own solar panel never runs out today.
  Build nothing for it, and say so in the record.
- **RC15 (radios charged in a caravan) leans on X49** of [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md), which is in that record's
  slice 4. If X49 is not built when you reach RC15, build the supply side only, and record in both records what X49 needs from it.
- **Never write "untested"** anywhere. **Never claim a test the owner has not reported.**

## Read first

1. **The design**, [rtg-carried.md](rtg-carried.md): every row, the four questions, the risk table, the owner's answers.
2. **How the generators are built**, [rtg.md](rtg.md): the four sizes, ageing (`RadioisotopeRule.Left`), cracking (`RadioisotopeCapsule`),
   the dust (`MapComponent_PhobosHotDust`), the dose door (`RadiationDoses`).
3. **The vehicle side**: [the house battery](house-battery.md), [charge reserve](charge-reserve.md), [machine systems](../machines-and-chemistry/machine-systems.md),
   and the rules in [`src/PhobosFramework.Vehicles/AGENTS.md`](../../../src/PhobosFramework.Vehicles/AGENTS.md).
4. **The radio side**: [`src/PhobosRadio/AGENTS.md`](../../../src/PhobosRadio/AGENTS.md) (performance first).
5. **The rules**: [`src/AGENTS.md`](../../../src/AGENTS.md), [`mods/AGENTS.md`](../../../mods/AGENTS.md), and the shared `designs.md`,
   `trade.md` (a new item needs a row in `config/trade-stock.json`), `words.md` and `changelogs.md` in `external/phobos-modkit/rules/`.

## Where things are

| What | Where |
| --- | --- |
| A generator's power, age and heat | `src/PhobosFramework/Power/CompPhobosRadioisotope.cs`, `src/PhobosFramework/Rules/RadioisotopeRule.cs` (tested) |
| Cracking and the dust | `src/PhobosFramework/Power/RadioisotopeCapsule.cs`, `src/PhobosFramework/Power/MapComponent_PhobosHotDust.cs` |
| The dose door | `src/PhobosFramework/Health/RadiationDoses.cs` |
| The generators' Defs | `mods/PhobosFramework/Common/Defs/Phobos/Framework/Radioisotope.xml` |
| The input to copy | `Input_SolarAmps` and `Input_ShorePower` in `src/PhobosFramework.Vehicles/Schema/Inputs.cs` |
| A fitting's figures (as `solarWatts`) | `src/PhobosFramework.Vehicles/Defs/FittingDefs.cs`, `src/PhobosFramework.Vehicles/Systems/VehicleFittings.cs` |
| The solar panel kit, a fitting to copy | `mods/PhobosFramework/Mods/VehicleFramework/Common/Defs/Phobos/Framework/VehicleSystems/Accessories_PowerBudget.xml` |
| The house batteries' systems | `.../VehicleSystems/Systems_HouseBattery.xml` (same folder) |
| The cab's warmth | the `cabTemperature` quantity; `CompPhobosVehicleSystems.cs` sets `CabClimate` from it |
| The cold start | `src/PhobosFramework.Vehicles/Presentation/Alert_PhobosColdStart.cs` and what it reads |
| The mast's second radio and combiner | `src/PhobosRadio/Services/SecondRelayRadios.cs`, `src/PhobosRadio/Physics/RelayMastRule.cs` |
| A packed generator at a far site | `src/PhobosRadio/Services/OverHorizon/RadarSites.cs` |

Use the tools before reading raw files (the table in the root `AGENTS.md`): `python scripts/vehicle-bindings.py` for what each vehicle's
systems are bound to, `python -m phobos_modkit effects list` and `effects depth` for the fitting's declared effects and its depth row,
`python scripts/query-defs.py` for a Def as patched.

## The steps [A: the agent's proposal, for you and the owner to revise]

Three parts, in the owner's order. **Each part is its own commit** (or several), with its changelog entries, since each could ship
alone; they may share one version heading.

### Part 1: the vehicle (RC1 to RC8)

| Step | What | Needs |
| --- | --- | --- |
| 1 | **The rule, game-free**: from a list of carried generators (watts now, heat now, cradled or loose), the watts and the heat that reach each place (battery, engine and batteries, cab, cargo), and the dose share near a loose one. In `src/PhobosFramework/Rules/`, tests beside the others | Nothing |
| 2 | **RC1, the input**: what a vehicle carries, kept as a list refreshed on cargo change; one input in the vehicle's look | Step 1 |
| 3 | **RC2, the cradle**: a fitting with a field of its own (as `solarWatts`), its kit item, its trade-stock row, its depth row, its declared effects. 1-by-1 generators only [A] | Step 2. **The picture asked for now** |
| 4 | **RC3 to RC6**: charging (as the solar panel, night and day too); engine and battery warmth against the cold start and frost; cab warmth into `cabTemperature`, too hot in a hot biome; loose heat into the cargo, against the fridge | Step 2 |
| 5 | **RC7, the dose**: a small dose to people right beside a loose unit, none through the cradle, through `RadiationDoses`; none without D'thorga Medical | Step 2. No figure is cited for the real dose: label yours as authored |
| 6 | **RC8, the wreck**: the existing crack rule with the vehicle's hits; the dust round the wreck. The existing setting (Realistic by default) decides | Step 3 |

### Part 2: the mast (RC9 to RC12)

| Step | What | Needs |
| --- | --- | --- |
| 7 | **Leaving a generator at a mast**: a caravan's order, as the radar's sites take one; taking it back | Part 1's input rule |
| 8 | **RC9, the amplifier**, first: each relay radio makes up the combiner's loss while a generator is there. Offer the low-loss cavity combiner beside it, needing no power [A]. **The 3 dB is from memory and unverified**: check it, or label it | Step 7 |
| 9 | **RC10 weather station, RC11 listening post, RC12 beacon**, after the amplifier [A]. The weather must be honest data: first find what the game holds for a tile with no map. RC11 is knowledge, so read the [faction attacks hand-off](faction-attacks-handoff.md) first: its knowledge kit may be in building, and RC11 should use it rather than a store of its own | Step 7 |

### Part 3: the caravan (RC14, RC15)

| Step | What | Needs |
| --- | --- | --- |
| 10 | **RC14, a warm camp at night**: fewer cold injuries, from the caravan's carried generators | Part 1's input rule |
| 11 | **RC15, radios charged on the road** | X49 (see the gotchas) |

## When something is built

- **In that commit**: the record's status line and its rows (what differs from the design), the line in
  [the index](../README.md), the player guide's chapter (`docs/player-guide/getting-started.md#radioisotope-generators` and wherever the
  vehicle's fittings and the mast are told), the changelog entries, and the rows in [the test pass](../in-game-test-pass.md).
- **Versions**: new functionality raises the middle number. `python scripts/release.py constants` lists where a version is written.
- **Settings**: run `python scripts/mod-settings.py changes --since REV` against the commit you started from, and **tell the owner each
  setting added, removed or given a new default**: the mod, its label, what it does, its default and where it is.
- **The gate**: `python scripts/check-all.py && git commit ...`, with the paths named. If a stopped gate leaves a build lock in
  `K:\phobos-modkit\cache\locks\`, check its process is gone before removing it.
- **End with** what is committed and pushed, its version, and that it is ready for the owner in D'thorga Companion. Never offer an
  install.

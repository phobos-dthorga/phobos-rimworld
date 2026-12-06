# Many hands on one task

**Status (7 Dec 2026):** slice 1 built (Framework, Unreleased): the shared work figure, vehicle worker limits and building upgrades.
The tasks under "Still to switch over" take it up when a session next works on them.

The owner's rule (7 Dec 2026): "multiple pawns are to be given the ability to work on any single given task at a time, where
possible", for our vehicles, buildings, upgrades and every work task our mods give colonists. It is stated in `src/AGENTS.md`
("Many hands on one task, where possible"). This record says how it is done and which of our tasks have it.

## The owner's choices (cards of 7 Dec 2026)

- **Existing tasks switch over when next touched, not in a sweep**, and **slice 1 was built at once** to make the rest possible.
- **How many: by size, with a setting.** Small 2, medium 3, large 4 (by footprint: up to 6 cells, up to 15, more); the vehicle setting
  **Colonists on one vehicle job** moves it by up to two either way, never below one.
- **Other authors' vehicles: our jobs on any vehicle.** Our jobs take several pawns on every vehicle; Vehicle Framework's own upgrade and
  repair jobs take several only on ours, since other authors set those for theirs.

## How it works

- **One figure of work left, shared.** `ResumableWork` (Framework core, `Persistence/`) already kept the work a job left when it
  ended early. It now also holds work in progress as one live figure per thing and order (`Join`, `SharedLeft`, `SetShared`, `Has`):
  each worker reads it and takes it down each tick, so two colonists finish in half the time. The one who takes it to nothing finishes
  the order and the figure is forgotten; the others' jobs stop quietly on their next tick (a figure at nothing counts as finished, so
  nobody finishes it twice). Work nobody has begun is forgotten when its last worker leaves.
- **Vehicles**: `PhobosResumableVehicleWork` reads and writes that figure in place of its own copy. Vehicle Framework allows one pawn
  at a job unless the vehicle's Def lists a limit for it (`VehiclePawn.TotalAllowedFor`, read from its source, 7 Dec 2026), and none of
  ours did. `VehicleWorkLimits` adds those limits at start-up and changes them in place when the setting changes. Its "more than one pawn
  per job" setting must be on (on by default, and on in the owner's game).
- **Buildings**: a building upgrade's work was already held by the order, so only its reservation changed, to several builders by the
  building's size. The game logs an error for several claimants reserving a whole thing, so the reservation's stack count is nothing.
- **The number** is `ManyHandsRule` (Framework `Rules/`, tested in `PhobosFramework.Rules.Tests`).

### Agent choices, for the owner to revise

- The size bands (up to 6 cells small, up to 15 medium) are authored.
- Building upgrades go by size alone: the setting is a vehicle setting, as the card asked.
- **Vehicle Framework's dismantling is left out**: each worker keeps their own count of its work, so two would each do all of it and the
  vehicle would come apart twice. Patching it is possible, but it is another author's job and works as designed for one.
- Vehicle Framework's settings let a player edit a vehicle's limits; a list edited there may drop the ones we add. Not checked.

## Other factions' vehicles

The limits sit on the vehicle's Def, so they hold for any faction's vehicle: raiders' vehicles are never worked on by the player's
colonists, a vehicle parked at a base we attack is not either, and a captured one takes several of ours at once like any other. Cost:
one count of the faction's pawns when a service is offered, and a dictionary read per worker per tick.

## Our work tasks

Read from every job driver in `src/` (7 Dec 2026). "Several" means it lets several colonists at one task now.

### Several, now

| Task | Mod | How |
| --- | --- | --- |
| Service, diagnose, repair with supplies | Framework (vehicles) | Slice 1: shared figure, vehicle limit |
| Camp set-up and packing, trailer set-up, hitch-up, sling hook-up | Framework (vehicles) | Slice 1: shared figure, vehicle limit |
| Vehicle Framework upgrades and repairs on our vehicles | Vehicle Framework | Slice 1: limit added; its upgrade work is one figure on the vehicle, and each repair cycle mends a part |
| Building upgrades | Framework | Slice 1: several builders by size |
| Pushing a vehicle to the dyno bay | Framework (vehicles) | Already: as many as it takes |
| Fetching supplies for vehicle work and building upgrades | Framework | Already: several haulers, never the same part twice |
| Spreading on a field | Farming | Already: each takes their own cells |
| Fighting a vehicle fire with extinguishers | Framework (vehicles) | Already: each with their own extinguisher |

### Still to switch over

Taken up when a session next works on them, unless the owner asks sooner.

| Task | Mod | What it needs |
| --- | --- | --- |
| Purging a tank | Framework (vehicles) | A timed wait with no reservation: one sent; move it to the shared figure |
| Pumping a firefighting tank | Framework (vehicles) | The same |
| Topping up a machine | Framework | Reserves the machine for one; several could bring material at once |
| Reclaiming a wreck | Framework | Reserves the wreck for one; the work could be shared |
| Rig work at a dyno bay | Framework (vehicles) | One per spot already; check whether one task can take several spots |
| A town's problem in joint research | Radio | The hours asked could be worked at several benches at once, as the game's own research is |
| `ResumableWork.Wait` users | Framework | The timed wait keeps its own figure; give it the shared one |

### One pair of hands, by nature

These stay one pawn: one seat, console, tool or place to stand, or something one person does.

- **Radio**: every call, watch, chat, broadcast, contest, expedition, trade, SSTV, tape, logbook, letter, mail, code book, lesson,
  masterwork and desk task; listening; reading tapes and notes; taking a joint picture; talking in person.
- **Personal**: sleeping in a bunk, entering and leaving a cabin, visiting, eating or drinking from a vehicle, claiming a vehicle,
  taking the wheel, taking cover, filing a book or paper, reading identity cards, taking personal effects, reading the weather.
- **Carrying one person**: to a litter, out of a crash site.
- **Care**: giving a medicine, using a device, rinsing a patient (one carer at the patient, as the game's own tending).
- **Small single steps**: testing soil, jump-starting (one kit), the plant tasks (seconds of work each).

The game's own systems (building frames, bills at a workbench) stay as the game runs them.

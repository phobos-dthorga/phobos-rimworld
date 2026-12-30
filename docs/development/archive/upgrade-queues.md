# Upgrade queues

**Status (24 Dec 2026):** uq-s1 is built (Framework 0.884.0): the shared queue, buildings and items; uq-s2 (Framework 0.885.0, Radio 0.553.0): the launch waits for a satellite's queue; uq-s3 (Framework 0.886.0): vehicles' upgrade trees; uq-s4 (Framework 0.887.0): fittings, tunes and grades; uq-s5 (Framework 0.888.0): the colony's list. Every slice is built. **The owner answered its five cards on 24 Dec 2026**: a stuck upgrade is given most of a day (built, Framework 0.890.0), and four things stay as built: a plain press replaces and Shift queues, Cancel holds the rest, fittings fetch for all orders at once, and the list's key is unset.

The owner asked (24 Dec 2026): "I want for the ability to queue upgrades whether it's for our satellites, vehicles, buildings, etc. and perhaps too,
it could work with our, 'One systems model for vehicles and buildings', as well which is only partially built."

Labels: **[O]** the owner's word, **[A]** an agent's default or authored figure, for the owner to revise, **[C]** read in code.

## The owner's cards of 24 Dec 2026

| Question | Offered | Answer |
| --- | --- | --- |
| The first job cannot go ahead (no steel, nobody skilled) | Go past it (recommended); wait in strict order; choose for each queue | **Go past it**: the next job that can be done starts. The stuck one keeps its place, says what it waits for, and is taken up once it can be done |
| Vehicles: an upgrade makes everyone get out, and the vehicle cannot be drafted | By itself, with Hold (recommended); always by itself; ask each time | **By itself, with Hold**: the next starts only while the vehicle is parked at home, undrafted and empty; Hold stops the queue after the job under way |
| Where queues are seen | Each thing, plus one list (recommended); each thing only | **Each thing, plus one list** for the whole colony, with what each waits for and the materials still needed |
| How far to go | Record, then first slice (recommended); record, then everything; record only | **Record, then everything** |

**Told to the owner as defaults, with no objection** [A]: an upgrade whose research or earlier upgrade is not done may be queued; materials are fetched
only for the job under way; a satellite is not loaded for launch until its queue is done or cleared; one already in orbit cannot be upgraded.

## What was there before [C]

- **Buildings and satellites** (`CompPhobosBuildingUpgrades`): one order at a time. Every other **Fit** was refused while it ran.
- **Vehicle Framework's upgrade tree** (`CompUpgradeTree`): one at a time. Starting another **replaces** the first and drops what was stored for it.
- **Fittings, tunes and grades** (`VehicleFittings`): many at once, one to a part. Mechanics already pass over one they cannot do. A second order for the same
  part replaces the first.
- **A silo** loaded the nearest satellite, half-upgraded or not.

## The rules

| ID | What | Detail | Lets, stops, changes, noticed by | Risk |
| --- | --- | --- | --- | --- |
| UQ1 | **One list to a thing, in order** | Every job is in the list, the one under way too, each once. A job is fitting or taking off | **Lets** the player plan a whole outfit at once. **Changes** a visit after every upgrade into one | Low |
| UQ2 | **The first that can be done is done** [O] | A job waits for research, an earlier upgrade, materials, a builder of the skill, or a rival upgrade to come off. If none can go ahead, the first short only of materials or a builder is taken up, so that goods are fetched as they arrive | **Stops** one missing component holding up the rest. **Noticed by** the line under the thing | Low |
| UQ3 | **Set aside after most of a day** [O; A: 18 hours, 45,000 ticks] | A job under way that lacks materials (none lie loose on the map) or a builder for that long gives way, if another can be done. It keeps its place. A building's job keeps what was brought; Vehicle Framework's is put down beside the vehicle | **Stops** a hauler's short trip counting as stuck, and something still being made from losing its turn. A vehicle stays parked meanwhile: Cancel frees it | Low |
| UQ4 | **Never set aside once it is being worked** | A job with everything brought and a builder able to do it runs to its end | **Stops** two jobs swapping for ever | Low |
| UQ5 | **Queue what is not ready yet** [A] | Unresearched, or building on an upgrade that is not fitted: it waits and says why. A rival of a fitted one may be queued once that one's removal is queued | **Lets** a plan run ahead of research | Low |
| UQ6 | **Hold** [O] | The job under way finishes; nothing new starts until Hold is released | **Lets** a vehicle be kept free for a trip | Low |
| UQ7 | **Order** | Earlier, Later and Take out on each job. A job under way is not broken off by moving another above it [A] | **Lets** priorities change | Low |
| UQ8 | **Materials for one job at a time** [A] | Only the job under way has goods brought. The list shows the total still needed | **Stops** a long queue tying up the steel | Low |
| UQ9 | **A thing moved keeps its list** | Packed, carried or flown, what was brought for its jobs is put down; the list goes with it and starts again where it stands | **Changes** packing, which used to cancel the work | Low |
| UQ10 | **Satellites wait for their list** [A] | Nobody loads a satellite with jobs left; the silo says so. A held list still counts: finish it or take the jobs out | **Stops** a launch without the camera that was ordered | Low |
| UQ11 | **Vehicles start only parked** [O] | At home, undrafted, still and with nobody aboard. With nothing in the queue, the player's own press on **Upgrade** starts at once, as Vehicle Framework has it; with jobs in it, the press joins them. Vehicle Framework's **Cancel** holds the rest [O] | **Stops** a crew being turned out by the queue | Medium: it starts work by itself, so Hold and a message go with it |
| UQ12 | **Any vehicle with a tree** | Our comp goes on every vehicle Def with an upgrade tree, other authors' too. It takes no part in their trees and starts work through Vehicle Framework's own call | **Lets** one habit serve every vehicle | Low |
| UQ13 | **Fittings keep working together** [A] | Orders on different parts still run at once, their goods fetched together, as before. New: their order, and a **later** list for a second job on a busy part (Shift and press, as the game queues a colonist's orders [O]) or one that waits for research. Hold stops fittings, never repairs | **Lets** a part be stripped and refitted in one go | Low |
| UQ14 | **One list for the colony** [O] | Every thing with jobs, its state, what each job waits for, the total materials; Hold, order and take out from there; a click goes to the thing | **Lets** a shortage be seen before it bites | Low |

## How it is built

- **Game-free**: `Rules/UpgradeQueueRule.cs` picks the next job, says when one is set aside, moves one, and says what may be queued; with tests.
- **`UpgradeQueue`** (core) holds the list, Hold and the clock, and does the looking. A host says five things: what is under way, what a job waits for, how to
  start one, how to put one aside, and whether it may start now. Buildings and Vehicle Framework's trees are two thin hosts.
- **`IUpgradeWork`** (core) is what the colony's list reads. Fittings answer it too, without being a one-at-a-time queue.
- **The list is judged afresh at each start**, so its order can never make a wrong upgrade: a job already satisfied is dropped, one that cannot go ahead waits.
- **Cost**: a look every 250 ticks (`ISteadyLook`), which returns at once for an empty list. Goods are counted only for things with jobs.
- **Saves**: `PhobosUpgradeQueue` on the building's comp and `PhobosVehicleUpgradeQueue` on the vehicle's. An older save's order joins the list on loading.
  Without our mods the lists are gone, and Vehicle Framework's upgrade under way goes on.

## Checked against the other designs

| Design | What it asks | What this does |
| --- | --- | --- |
| [One systems model](../machines-and-chemistry/machine-systems.md) | One effect vocabulary, two thin Defs (building upgrades, vehicle fittings) | The queue is the same shape: one rule, thin hosts. Written there as MS24. No slice of it needs changing or waits on this |
| [Computers kit](../mail-and-data/computers-kit.md) | A satellite's memory fitted before launch | When built as an upgrade of the item, it queues with no work of its own, and UQ10 holds the launch for it |
| [Recon satellites](../space/recon-satellites.md) | Payloads are upgrades of the item; some exclude others | Queued as any upgrade; UQ5 covers rivals |
| [Launch control](../space/launch-control.md) | A planned mission asks a silo for a satellite with given parts | Unchanged: it asks what is fitted. A satellite still being fitted is not taken, so the mission waits, as for one not built |
| [The submarine's yard](strategic-submarine-yard.md) | YD19's refit list, YD21's overhaul as stages | Both can be a host. Goods for a stage already come through the same builders' jobs. Nothing there is built on this yet |
| [Many hands](many-hands.md) | Several people on one job | Kept: one job at a time on a building, by as many builders as fit. Fittings stay side by side |
| [Vehicle upgrades, round two](vehicle-upgrades-round-two.md) and the tree rules | Either/or, needs all of, needs any one of | The tree's own checks are asked, `PhobosUpgradeAnyOf` and research too, never copied |
| [The service yard](vehicle-service-yard.md) | A bay speeds work on the vehicle in it | Unchanged. A queued upgrade starts wherever at home the vehicle is parked |
| [Fine chemicals works](../machines-and-chemistry/chemistry-fine-chemicals.md) | Its plant takes building upgrades | Queued with no work of its own |
| [Fewer buttons on the bar](../screens-and-first-steps/gizmo-crowding.md) | Fewer buttons | No new button on a building. A vehicle gets one, only while it has a list |

**Thought ahead**: a queue kept as a named outfit ("recon fit") and applied to several vehicles or satellites is the natural next step; the list is
saved as plain keys, so an outfit is a copy of it. Bringing a list to a dock for a warship's overhaul needs only a new host.

## Other factions' vehicles

A queue belongs to the player's things only. A raider's vehicle, or one at a base attacked, has an empty list: its comp returns at its first test.
Captured, it starts empty and takes jobs like any other. A vehicle lost with a list takes it along; its captor does nothing with it.

## The screens

**A hold is said where the player looks** (Framework 0.1017.0; the owner, 30 Dec 2026: "we might need to put a message in Alerts that this is the fact as well"):
their C-27J's queue was held, the hold was saved with the game, and three upgrades added to it looked ordered. The alert "Upgrade queue held" names every
held queue with work waiting, and an upgrade added to one says it will not start. It lets the player see at once why nothing is built; it stops nothing
and changes no rule. A hold set on purpose is named too: agent's choice, since the save cannot tell it from one forgotten.

| Line | How it is met |
| --- | --- |
| Named parts | "Queue", "Under way", "Materials still needed" |
| No meaning by colour alone | Each job says "under way", "next" or what it waits for, in words |
| Figures whole, with units | Counts of goods; progress in per cent |
| A step shows its answer | A press queues with a sound and its place in the list on the card |
| One name for one thing | "Queue" for the list, "Hold" for stopping it, everywhere |
| Keys | The colony's list has a key that can be set, in the game's key settings |
| Empty | The colony's list says how to queue one |

## Known limits

- Goods lying loose on the map are counted for each thing separately: two things may both expect the same steel, and one then waits its 18 hours.
- Goods on a conveyor or in another mod's hidden store may not be counted; then the job waits as if short, and goes ahead when a builder finds them.
- The later list for fittings starts a job only when its part is free.

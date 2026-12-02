# The nearest helper goes (2 Dec 2026)

**Status (2 Dec 2026):** built in D'thorga Medical 0.42.0 and D'thorga Framework 0.402.0, not yet tested in game (row 980).

## Where it came from

The owner, 2 Dec 2026: "Pawns need to try and stop rescuing those in need from the other side of the map. It's really bloody
annoying."

**What the owner's saves showed.** In one manual save a colonist was crossing 168 cells to tend a dog in the infirmary, while three
people with Medicine 13 to 15 were within 12 cells of it, asleep, praying and getting on a vehicle. Others of the same day held trips
of 87, 113, 124 and 127 cells to a patient with people beside them. The saves do not show which of those had the work switched on;
the rule asks that of each of them.

**Why it happens.**

- **The game's own doctor work** has no distance limit. Each person, when they finish a job, takes the nearest patient to
  themself; nobody asks whether someone else is nearer to the patient.
- **Search and Rescue** (alpha.26, its published source) shares field care out among the people free **at that moment**, and
  interrupts only cleaning and feeding. Its cost for distance, 350 to 400 points a cell for a carry or a capture, comes off a base of
  1,000,000, so no distance ever refuses a trip. A far person who is free beats a near one halfway through a job.

Neither is a fault to report: both are choices that suit a small map. This is a rule of our own on top, so it has no row in the
register of other authors' faults.

## The four questions

- **What it lets the player do:** spread a colony over a large map and have each end look after its own casualties.
- **What it stops them doing:** nothing they order. A right-click is never refused, and the whole rule has a switch.
- **How it changes the way they play:** a doctor kept near the gate or the mine is now the one who goes. Nobody leaves their work at
  the far end for a patient who has help beside them.
- **What outside notices:** the nearer person, who puts down ordinary work or recreation and goes; Search and Rescue's scheduler,
  which gives the patient to them instead.

## As built

- **Far is over 50 cells** from the patient, straight line (a setting, 20 to 200). Anyone nearer than that always may go.
- **A far helper leaves the patient to someone clearly nearer**: at most half their own distance away, so two people about as far
  never wait on each other. That person must do the same work (their work settings, or Search and Rescue's own test), be up, awake,
  undrafted and sane, not on an order, an emergency or another patient, and able to reach them inside their allowed area.
- **The nearer person is called off ordinary work or recreation**, once per wait, when the patient is down outside a bed or
  bleeding by the game's own urgent test. Meals, sleep, showers and other jobs the game will not interrupt are left alone. They then
  look for emergencies first, as everyone does between jobs; no job is forced on them.
- **Nobody is left for ever.** After half an hour in game (1,250 ticks), or a tenth of the time someone bleeding to death has left
  where that is shorter, anyone may go. The wait runs on between askings, since a far helper asks only between jobs.
- **Someone already on their way is never turned back.**
- **Covers** the game's rescue and all its tending (urgent, routine, animals), by colonists, slaves and mechanoids, and Search and
  Rescue's treating, capturing and carrying.

**Agent choices, for the owner to revise:** 50 cells, half the distance, half an hour, a tenth of the time left (the last three in the
triage rules Def), and calling the nearer person off work by default,
which the owner confirmed on 3 Dec 2026 ("Drop it in an emergency").

## The risk, graded

**Low** (the agent's grade, for the owner to confirm): a patient may wait up to half an hour longer for a nearer person who does not
come, and less when bleeding to death. On by default, with its own switch, and a second one for calling people off work.

## Known limits

- **Not covered:** More Injuries' own work (CPR, defibrillator, blood), our doses and field kits, Search and Rescue's supply runs, and
  the litter vehicles' carries. The kits and doses go by who has the item, not only by who is near.
- **The radio's "send help"** already sends the nearest free colonist who can doctor, and is an order, so it is left alone.
- **Distance is a straight line**, not the walk round a mountain.
- **Search and Rescue is reached by name.** If an update renames what we use, its own sharing goes back to how it was and the load
  line says so; the game's own doctor work keeps the rule.

## What a next game would need

`NearHelpRule` and `LeftToNearer` (D'thorga Framework, game-free) hold the whole decision. A next game supplies who does the work,
who can come, and where to refuse.

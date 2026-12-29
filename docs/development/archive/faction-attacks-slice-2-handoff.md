# Hand-off: the first half of slice 2 of factions that plan their attacks, reasons and the letter (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Can slice 2 be worked on in unison?", answered by card with "The independent part now".
The session "NPC faction vehicle attack research" wrote the design; this hand-off is for the session that builds this half.

**Status (15 Dec 2026):** done. The first half of slice 2 is built, in D'thorga Framework 0.701.0 and Signals and Society 0.486.0, by the
session "Faction raid reasons and colony ledger"; what differs from this hand-off is in [the record's as-built section](../world/faction-attacks.md#slice-2-first-half-as-built-15-dec-2026).
No setting was added. One card waits: `fa-raid-accounts-window` (where the raids' accounts are shown). The second half is built too
(Framework 0.709.0, Signals and Society 0.489.0; [as built](../world/faction-attacks.md#slice-2-second-half-as-built-15-dec-2026)).

## What this half is, in three lines

- **Every raid from an enemy with a town says why it came**: one more line in the raid's own letter, beside the line that already
  names its town.
- **The cause is read from facts we already keep** (a town taken, a war, your things on their land, your client, their hunger), **and
  from one new ledger**: the wrongs the colony itself did.
- **A short account of each such raid is kept**: its cause, its town, its day and how it ended.

## Read this first (gotchas)

- **Only this half has the go.** Slice 2's other half waits for slice 1; slices 3 to 6 wait for the owner's word. The table
  [below](#what-is-in-and-what-waits) says which rows are which.
- **This half names a cause. It never aims, sizes, times, adds or cancels a raid.** The storyteller rule (`src/AGENTS.md`) holds for
  every line of it: the raid is the storyteller's, and we say what the sender holds against the colony. Aiming at the cause is the
  plan's work, slice 3.
- **Nothing kept the colony's own wrongs, and the record said otherwise** [C, read 15 Dec 2026]. `ColonyHarms` and the war list's
  `Wrongs` keep what was done **to** the colony. A road party robbed or a coaster boarded turns its faction hostile, costs goodwill
  with its allies and is forgotten. Row FA12 named the wrong store; it is corrected in the record. **The owner chose by card: "A ledger
  of their own"** ([the card](../world/faction-attacks.md#slice-2-in-two-halves-the-owners-cards-15-dec-2026)), which is step 2 here.
- **The trust ledger is not to be booked.** The owner was offered "That, and trust falls too" and did not choose it. The new ledger
  changes nothing in play by itself.
- **No dice.** Which of several causes is named is worked out: the one most strongly felt, the oldest where two are equal. Never
  `Rand` (`external/phobos-modkit/rules/designs.md`: honest data).
- **Two mods hold the facts, and the Framework never references the other.** D'thorga Framework holds the raid's town, the wars'
  store, who holds a town and whose land a tile is. Signals and Society (`src/PhobosRadio`) holds the colony's wars, client states
  and a town's hardship. So a reason is a Def with a worker class (FA106), and Signals and Society's reasons arrive as its own Defs.
- **The letter has one postfix of ours already.** The cause joins it; do not add a second patch on the same method.
- **What is saved here must never need changing later** (the record's seventh test). The account's saved shape has room from its first
  commit for what slice 3 and generation 2 fill: a plan's number, its stages, a commander. Empty for now. **Pin every new saved
  key in a test in the commit that first saves it.**
- **Slice 1 is being built at the same time, by another session, in the same mod.** Do not touch `SkyHeard`, `WatcherSighting`,
  `EmitterHunt`, or its new `Knowledge/` folder and tests. Take a claim for each version number. Its closing checks (no setting
  changed, a measurement before and after) look across commits: **tell that session by message when a commit of yours lands.**
- **Every text a player reads**: read `external/phobos-modkit/rules/words.md` first. In-world words only, never a mod's name, never
  a rule's name. "For Crockett", "for the convoy at the ford", "no cause we know of".
- **A change that alters what a player sees updates its player guide chapter in the same commit** (`docs/AGENTS.md`).
- **Never write "untested"**, anywhere. Never offer an install: the owner compiles in D'thorga Companion.

## Read first

1. **The record**, [faction-attacks.md](../world/faction-attacks.md): "Read this first", [part B](../world/faction-attacks.md#part-b-reasons-from-what-you-did-fa10-to-fa20),
   [part J](../world/faction-attacks.md#part-j-the-telling-afterwards-fa82-to-fa88), FA106 in part M, "Saves and removal", and
   [the two cards](../world/faction-attacks.md#slice-2-in-two-halves-the-owners-cards-15-dec-2026).
2. **The slice beside you**: [the slice 1 hand-off](faction-attacks-handoff.md), for what not to touch.
3. **The rules**: [`src/AGENTS.md`](../../../src/AGENTS.md) (the storyteller rule, saves, text in code, seen-in-play notes),
   [`mods/AGENTS.md`](../../../mods/AGENTS.md), [`scripts/AGENTS.md`](../../../scripts/AGENTS.md), and the shared `designs.md`,
   `words.md` and `changelogs.md` in `external/phobos-modkit/rules/`.

## The owner's answers that bind this half

| From | The owner's words or choice | What it means here |
| --- | --- | --- |
| The question, 15 Dec 2026 | "Can slice 2 be worked on in unison?" | Asked whether slices 1 and 2 can be built at once |
| Card, slice 2 | "The independent part now" | The go for this half, and for nothing else |
| Card, own wrongs | "A ledger of their own" | A second short list beside the wrongs done to the colony; no effect on trust |
| Card 3 of the record | A cause must be a deed of yours, "except factions that live by raiding" | A faction that lives by raiding gets no cause from this half: its letter stays as it is (FA16 waits) |
| The first request | "feature-rich, but not so much story-rich" | The line in the letter is the point; keep it short and in the world's words |

## What is in, and what waits

| Row | In this half | Waits, and for what |
| --- | --- | --- |
| FA10, a cause is always named | Yes | — |
| FA11, a town taken | Yes | — |
| FA12, a wrong | Yes, from the new ledger | — |
| FA13, a war of ours | The war named as the cause | Its aims: part K, later |
| FA14, land | Yes | — |
| FA15, the air | Only if a dated store of their aircraft shot down exists: **look first** | Otherwise it joins the new ledger as one more kind |
| FA16, a prize | No | Slice 1: it reads what they have seen |
| FA17, your client | Yes | — |
| FA18, hunger | The cause only | Slice 1, for "where they know it is kept" |
| FA19, what ends a reason | Time, and the thing given back, as the stores already say | A payment or an apology by radio: later, with its own row |
| FA20, no reason, or no town | Yes: "no cause we know of", or the letter as it is | — |
| FA82, the account | A short one: cause, town, day, how it ended | Slice 1 for "what the colony saw and when"; slice 3 for stages |
| FA83, the letter | "From Red Brook, for Crockett." | "Led by Varn": generation 2 |
| FA84, a plan that never struck | No | Slice 3 |

## What each reason reads today

Read in code on 15 Dec 2026 [C]. **Read each file again before leaning on it.**

| Reason | The fact, and where it is | Mod |
| --- | --- | --- |
| **Where the raid is from** | `RaidHomes.For(parms)` (`src/PhobosFramework/WorldMap/RaidHomes.cs`): null for a quest's raid, a faction with no town, a raid not on a map | Framework |
| **A town taken** | `GameComponent_PhobosWars.Losses`: `PhobosTownLoss` (loser, taker, town's ID, tick), saved as `PhobosWars_Losses`, fading over three years; who holds a town now, `TownHolders.OccupierOf` | Framework |
| **A wrong the colony did** | **Nothing.** A party or a coaster attacked passes through `RoadParties.Attacked` (invoked in `RoadParties.cs` and `SeaMeetings.cs`), a single delegate that Signals and Society sets; nothing dates or keeps it | New, in the Framework |
| **A wrong done to the colony** (the model to copy) | `PhobosWrong` (faction, kind, tick), saved as `PhobosWars_Wrongs`, written by `ColonyHarms`, forgotten after a year by `ForgetWrongs` (`src/PhobosFramework/WorldMap/WorldWars.cs`) | Framework |
| **Land** | `Territory.HolderAt(tile)` (`src/PhobosFramework/WorldMap/Territory.cs`) | Framework |
| **A war of ours** | `ColonyWars.WarWith(faction)`, and its cause in words, `ColonyWars.OverText(war)` | Signals and Society |
| **Your client** | `ClientStates.Of(faction)`, `ClientStates.All`; a client's town held, as `ColonyWars.Causes` already reads it | Signals and Society |
| **Hunger** | `LivingEconomy.Hardship(town)` | Signals and Society |
| **Their aircraft shot down** | Not found by a search for an event; **not checked further**. Look in `src/PhobosFramework/Skies/` and the flight code before deciding FA15 | — |

**The letter today:** `Patch_IncidentWorker_RaidEnemy_GetLetterText_RaidHome` (`src/PhobosFramework/WorldMap/RaidHomePatches.cs`), a
postfix that adds `RaidHomes.LetterLine(parms)`: keys `PhobosRaidHome_Letter` and `PhobosRaidHome_LetterNear`, seen-in-play note
`world.raid-home-letter`. **A raid one of our mods holds back keeps its town in its saved record** (`PhobosHeldRaid`), so the town
announced is the town it comes from across a save and load. Its cause must survive the same way: read how the town does it first.

## A way to begin (agent's suggestion)

Each step is one commit that passes the gate. Names in *italics* are working names [A], yours to better.

1. **The rule, game-free.** *`AttackReasonRule`* in `src/PhobosFramework/Rules/`, with tests in `tests/PhobosFramework.Rules.Tests`:
   a held reason (its kind, how strongly felt, its age, its shelf life), whether it still holds, and which of several is named.
   No dice. No caller yet.
2. **The colony's own wrongs** (the owner's card). A second list on `GameComponent_PhobosWars` beside `wrongs`: who was wronged,
   what kind, when, and on which tile. Kept a year, as the other is. Written where the Framework already invokes
   `RoadParties.Attacked`, so no listener is needed. Its saved key pinned by a test; a seen-in-play note and its row in
   `config/test-evidence.json`. **It changes nothing in play**, and its changelog entry says so.
3. **A reason as a Def**, and the Framework's own three. *`PhobosAttackReasonDef`* (FA106): a worker class that reads a fact and
   answers "held by this faction against the colony, this strongly, since then, about this place". Three Defs: a town taken, a
   wrong, land. One question for callers: the cause this faction holds now, or none.
4. **Signals and Society's three**: a war of ours, your client, hunger. Defs and workers in its own folders.
5. **The letter's line** (FA10, FA20, FA83), in the postfix that is already there. Only for a raid with a home town. A seen-in-play
   note and its test row; the player guide's chapter.
6. **The short account** (FA82): saved when such a raid ends (`ColonyHarms.Ended` already knows when one is beaten off), a few kept
   for each faction, the oldest dropped. Shown in the simplest place we already have; a new window is the owner's to choose.
7. **Close**: the record's and this hand-off's status lines, the index lines, the test rows
   (`python scripts/test-pass.py report`), `python scripts/mod-settings.py changes --since REV` for any setting to tell the owner
   of, and a message to the slice 1 session.

## Choices left to you, with the agent's lean

Each is an agent's default [A]. **Where a choice changes what a player sees or what a save holds for good, put it to the owner** as a
card in `config/decisions.json` with your lean, and carry on with what does not depend on it.

| Choice | Lean | Why |
| --- | --- | --- |
| How the colony learns a cause | In this half it always knows: every cause here is its own deed or a public fact. Hunger only where the colony has heard of that town's economy; otherwise "no cause we know of" | The record leaves this open. Hiding a cause properly is slice 1's store; say in the changelog that it will come |
| Whose cause: the faction's or the town's | The faction's, and the nearest matter to the raid's town named first | A raid's town is chosen after the storyteller chose the faction |
| A setting for the letter's line | None | FA83 is graded "None" in the record, and the town's line beside it has none. If one is added, tell the owner in the reply that delivers it |
| Where the account is saved | Its own saved class in a new folder, *`src/PhobosFramework/Operations/`*, on a component of the core | Slice 3's ledger of plans grows in the same place, so nothing moves later |
| Where the account is shown | One line on a page that already lists factions; ask before making a window | "The history tab" in FA82 names no window that exists |
| How strongly each reason is felt | Authored figures on each Def, marked authored, for the replay (FA123) to set | No measurement exists yet |
| Versions | The middle number of each mod that gains a part | New functionality. Take each number by claim first |

## What done looks like

- A raid from an enemy with a town says where it is from and why, or "no cause we know of". Every other letter is as it was.
- No raid is aimed, sized, timed, added or cancelled by anything here.
- A party robbed or a coaster boarded is kept for a year, in a save, and named as a cause when that faction's raid comes.
- A save made before this half loads as it did; the new lists start empty.
- `python scripts/check-all.py` passes, and each commit is chained on its exit code.
- The record says, in its status line, which rows are built and in which versions.
- **Then stop.** The second half of slice 2 waits for slice 1; slice 3 waits for the owner's go.

## Where things are

| What | Where |
| --- | --- |
| The design | [faction-attacks.md](../world/faction-attacks.md) |
| The slice built beside this one | [faction-attacks-handoff.md](faction-attacks-handoff.md) |
| Game-free rules and their tests | `src/PhobosFramework/Rules/`, `tests/PhobosFramework.Rules.Tests/` |
| The wars' saved store | `src/PhobosFramework/WorldMap/WorldWars.cs` (`GameComponent_PhobosWars`) |
| The colony's own causes for war, the mirror of this | `ColonyWars.Causes` (`src/PhobosRadio/Services/WorldWar/ColonyWars.cs`) |
| The model for a save-key test | `tests/test_satellite_save_keys.py` |
| Seen-in-play notes and their rows | `config/test-evidence.json`, `tests/test_test_evidence.py` |
| Rules for a new Def type | `python -m phobos_modkit rimworld-def-check --root ../../..` (the gate's "Def check") |

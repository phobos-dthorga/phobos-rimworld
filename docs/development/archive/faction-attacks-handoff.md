# Hand-off: slice 1 of factions that plan their attacks, the knowledge kit (15 Dec 2026)

**The owner asked for this** (15 Dec 2026): "Create a handoff for another session to start slice 1". The session "faction attacks"
wrote the design; this hand-off is for the session that starts building it.

**Status (15 Dec 2026):** done: slice 1 is built, steps 1 to 6, in D'thorga Framework 0.700.0 and Signals and Society 0.485.0, and nothing
in play changed (no setting changed since the commit it started from). What was built, and where it differs from this hand-off, is in the
record's [slice 1 as built](../world/faction-attacks.md#slice-1-as-built-15-dec-2026). Step 7's before and after recording waits for the owner's
word. The rest of this file is kept as it was written, for the record.

## What slice 1 is, in three lines

- **One store of "who knows what, since when, and how they learned it"**, in D'thorga Framework's core, for any mod.
- **Made by moving three stores we already have onto it**: radars heard, satellite pictures, found emitters.
- **Nothing changes in play.** Every letter, message, raid and setting behaves as it does today. The player sees nothing new.

## Read this first (gotchas)

- **Only slice 1 has the go.** No plans, no reasons, no stages, no commanders, no new raid behaviour. If a step starts to change what
  a raid does, it has left this slice.
- **"No behaviour changes" is the test of every commit here.** The same letters at the same moments, the same raids going for the same
  things, the same `Seen` notes under the same keys (`radio.jammer-hunted`, `radio.emitter-hunted`, `radio.watcher-picture`), the same
  settings deciding the same things. Run `python scripts/mod-settings.py changes --since REV` against the commit you start from
  before reporting it done: it must list nothing.
- **A save names the kit's class and keys from its first commit, and they can never change after.** The kit's names are promised to
  no modder yet, but **the owner's running colony will hold them the day they install it.** Choose the component's class name and
  every Scribe key with care, prefix each `Phobos`, and pin them in a test in the commit that first saves them.
- **A found emitter is two things, and only one moves.** The hunt's **trail** (evidence growing by the hour, cooling while silent) is
  *sensing* and stays on the emitter's own comp, as FA100 says. The **fix** (this faction knows this emitter's place until this tick)
  is the *knowledge*, and is what the kit holds. Do not move the trail.
- **Two of the three stores keep references; the kit keeps plain numbers.** A satellite picture saves its faction, its map and its
  things by reference [C: `WatcherSighting.ExposeData`]. The kit keeps a faction's load ID, a thing's ID number and a tick, "so a thing
  or faction gone leaves nothing to resolve", as radars heard already do [C: `SkyHeard`]. So a reader looks a thing up by its number
  when it asks, and a number that finds nothing is simply not there. **A picture is what stood then**: keep the list as taken, and let
  the reader drop what is gone, exactly as `WatcherSightings.Fresh` does today.
- **Old saves must load with nothing lost.** Each old store keeps reading its old keys for ever, and hands what it read to the kit
  once, after the load (an idempotent conversion, as `src/AGENTS.md` asks of saves). The emitter's keys sit on things on maps, which
  load at a different moment from a game component: do the hand-over where both are loaded, and make running it twice harmless.
- **Twelve saved keys on emitters, and a picture's inner keys, are pinned by no test today** [C]. Pinning them is step 1, before any
  code moves, so the move cannot rename one by accident.
- **Static fields are not checked by the saved-fields test** [C: `tests/test_saved_fields.py` skips them]. The kit's store must be
  instance state on a saved component, never a static list. A static is fine only for what is worked out again (use `PerGame`).
- **Nothing in the kit ticks.** It is written on events (a pass, a fix, a hearing) and read when asked. The three stores' own
  sensing keeps its cost and its place: hourly for the hunt, each pass for a picture, every 250 ticks for a radar heard.
- **The order in which two patches re-aim a raid stays as it is** (`JammerHunters.Claimed`, then the picture stands aside). Gathering
  that order is FA119, and it belongs to the operations kit, not this slice.
- **Other sessions share the tree.** Take a claim for each version number and for the files you rework before touching them. On the
  day this was written the territories session held Framework version numbers.
- **Never write "untested"**, anywhere. Nothing here counts as tested until the owner says so.

## Read first

1. **The record**, [faction-attacks.md](../world/faction-attacks.md): "Read this first", [part C](../world/faction-attacks.md#part-c-what-they-know-of-you-fa21-to-fa28),
   [part L](../world/faction-attacks.md#part-l-the-knowledge-kit-fa96-to-fa104) (the kit, and the fifteen stores counted),
   [part N](../world/faction-attacks.md#part-n-moving-existing-code-onto-the-kits-fa113-to-fa120) (the move, and the risk of each store) and
   "Saves and removal". It is the design; this file says only where to begin.
2. **How a kit was gathered before**: [the satellite kit](satellite-kit.md) (SK1 to SK14, above all SK9 on saved names) and
   [frameworks to gather](frameworks-to-gather-2026-12-06.md) (GAT8: the order of a move that changes no behaviour).
3. **The rules**: [`src/AGENTS.md`](../../../src/AGENTS.md) (generic functions go to the Framework core; saves; cheap to run),
   [`src/PhobosRadio/AGENTS.md`](../../../src/PhobosRadio/AGENTS.md) (performance first), [`scripts/AGENTS.md`](../../../scripts/AGENTS.md)
   (tests, the gate, commits), and the shared `external/phobos-modkit/rules/one-place.md` (a gathered rule gets its guard in the same
   change) and `changelogs.md` before the first entry.

## The owner's answers that bind this slice

| From | The owner's words or choice | What it means here |
| --- | --- | --- |
| The hand-off request | "Create a handoff for another session to start slice 1" | The go for slice 1, and for nothing after it |
| Card 1, what to build first | "Kit first" | The knowledge kit before any plan, by moving three stores onto it |
| The first request | "in particular relation to the unique variables and functions provided by our mods" | The kit gathers what our mods already keep; it invents no new fact |
| Card on the dice (card 6) | The shaping rolls, and the ones that decide whether something happens | **Not this slice.** Opened mail's rolls stay as they are; that store does not move here |
| A standing rule, 19 Nov 2026 | "build for every game from the start" | The rule is game-free, in `Rules/`; the world side is the only part that knows RimWorld |

## The three stores, as they stand today

Read in code on 15 Dec 2026 [C]. **Read each file again before moving it**: other sessions work in the radio folders daily.

| | Radars heard | Satellite pictures | Found emitters |
| --- | --- | --- | --- |
| **Who knows what** | A faction, about one thing of ours whose radar it heard | A faction, about a home: the generators, batteries and turrets it saw under open sky | A hostile faction, about one jammer, radar or station of ours |
| **The store** | `SkyHeard`, a list on `WorldComponent_PhobosSkies` (`src/PhobosFramework/Skies/`) | `WatcherSighting`, a list on `GameComponent_PhobosWatchers` (`src/PhobosRadio/Space/Watchers.cs`, `WatcherSightings.cs`) | `EmitterHunt` (`src/PhobosRadio/Services/EmitterHunt.cs`), one on each `CompJammer`, `CompRadar` and `CompRadio` |
| **Saved as** | `PhobosSky_Heard`; inside: `faction`, `thing`, `until` (plain numbers) | `PhobosWatchSightings`; inside: `faction`, `map` (references), `taken`, `things` (references) | Four keys a comp: `Phobos{Jammer,Radar,Radio}HuntTrail`, `Phobos{Jammer,Radar,Radio}Hunter` (no "Hunt" in this one), `...HuntTold`, `...HuntFixedUntil` |
| **Written by** | `NoteHeard`, from `CarriedRadar.cs` and `CarriedRadarSorties.cs` (`src/PhobosRadio.Vehicles/`) | `Saw`, from `WatcherSightings.Look` at each pass | `JammerHunters.Look`, once an hour |
| **Read by** | `HeardLately`, in `Flight/EnemySkies.cs` (two places) | `WatcherSightings.Fresh`, then its letter line and its re-aiming of the raid | `JammerHunters`: its letter line, `AfterRaid`, `Claimed`, and `InspectLine` on three comps |
| **How it ends** | At its tick (6 hours); heard again, the tick moves on | Replaced by the same faction's newer picture of the same map; used for 5 days (`freshDays`); dropped with its map | The fix lasts `jammerFoundKnownDays` (5), or is spent by the raid that used it |
| **Settings** | `carriedRadarHeard` (on) | `betterAimedRaids` (on) gates the use, not the taking | `jammersCanBeFound` (on), `emittersCanBeFound` (off) |
| **Pinned by a test** | No | The outer key only (`tests/test_satellite_save_keys.py`) | No |
| **Risk in moving** | **Trivial**: at worst six hours of an enemy's hearing | **Low**: one place | **Medium**: on the thing itself, twelve keys, unpinned |

## A way to begin (agent's suggestion)

Each step is one commit that passes the gate and changes no behaviour. Names in *italics* are working names [A], yours to better.

1. **Pin what saves hold today.** A test in the manner of `tests/test_satellite_save_keys.py`, with a small synthetic fixture written by
   hand (never a real save): the twelve hunt keys on the three comps, a picture's four inner keys, `PhobosSky_Heard` and its three.
   No code changes. This is the safety net for everything after.
2. **The rule, game-free.** *`KnowledgeRule`* in `src/PhobosFramework/Rules/`, with tests in `tests/PhobosFramework.Rules.Tests`: a fact
   (knower, subject, way, when learned, when it ends, how sure), whether it is fresh at a tick, what a newer fact does to an older one
   of the same knower and subject (replace, or move its end on), and which facts go first when a knower holds too many. **Only what
   the three stores need**: the half-lives and stages of FA98 wait for a store that uses them.
3. **The world's side, with no caller yet.** A folder *`src/PhobosFramework/Knowledge/`*: one saved component holding one list of facts
   as plain numbers; a Def for a way of learning (*`PhobosWayOfLearningDef`*, in `mods/PhobosFramework/Defs/`) with three Defs, one for
   each store, carrying today's figures (6 hours; 5 days; 5 days); and the few questions of FA101 (does this knower know of this, since
   when and how; who knows of this thing; note this; forget this). Its saved keys pinned in step 1's test.
4. **Radars heard move first**, being the least risky. `NoteHeard` and `HeardLately` stay, by name, as thin fronts over the kit, so
   their four callers do not change. An old save's `PhobosSky_Heard` loads and is handed over once. **The code guard goes in this
   commit** (below), because this is the change that first gathers something.
5. **Satellite pictures.** `Saw`, `Sightings` and `Fresh` keep their names and answers. The picture's things become ID numbers in the
   fact's detail; `Fresh` looks them up on the map. An old save's `PhobosWatchSightings` loads and is handed over once.
6. **Found emitters: the fix only.** The trail, the hunter and "told" stay on the comp under their keys. `fixedUntil` becomes a fact in
   the kit; the comp still reads its old key from an older save and hands it over once.
7. **Measure, and close the slice**: `python scripts/perf.py` figures before and after (ask the owner first, and to save first: it
   attaches to their running game), written into the record; the record's and this hand-off's status lines; the index lines; the test
   rows (`python scripts/test-pass.py report`).

**Not in this slice, though the record's table mentions it**: the one visible line of FA26 ("known to The Cannibal Lineup since
spring"). It is the first thing a player would see of the kit. Offer it to the owner as its own small change once step 6 is in; it
needs `external/phobos-modkit/rules/words.md` read first, and a changelog entry of its own.

## The code guard

By the shared one-place rule: **in the same change that first gathers**, with a narrow pattern and every allowed copy listed with why.
Ask the repeat finder first (`python -m phobos_modkit code repeats --root ../../..`, from `external/phobos-modkit/python`), and expect
little from it: these stores repeat an idea, not lines of code, which is why they were counted by reading.

- **The rule, in one sentence** (for `config/code-guards.json`): what a faction, a town or the colony knows of something, with its date
  and how it was learned, is kept by the knowledge kit, so every mod asks one store.
- **A pattern is yours to find.** A start: a new saved class named for a sighting, a hearing or a hunt, outside the kit's folder.
  Keep it narrow; a guard that cries at every `known` field will be switched off.
- **The exceptions are the twelve stores that have not moved**, each by path with its reason. They are listed in
  [part L](../world/faction-attacks.md#part-l-the-knowledge-kit-fa96-to-fa104) of the record (stores 3, and 5 to 15). An exception that
  excuses nothing any more is listed, not failed, and taken out once its file truly has no copy.

## Choices left to you, with the agent's lean

Each is an agent's default [A]. **Where a choice would change what a save holds in a way that cannot be undone, or what a player sees,
put it to the owner** as a card in `config/decisions.json` with your lean, and carry on with what does not depend on it.

| Choice | Lean | Why |
| --- | --- | --- |
| A game component or a world component | A game component, in the core | The core always loads, so a save never names a class that can vanish (`Persistence/PartStore.cs` says why). Look at that file before writing a component of your own: a record there may already be enough |
| How a subject is named | A kind (thing, world object, tile) and a number | Plain numbers, as FA97 asks |
| How a knower is named | A faction's load ID; a town's or site's ID with its kind; the colony as its own kind | So the colony's own stores can move later (FA99) without a change to the saved shape |
| A map in a fact | Its parent world object's ID, not the map's own number | Whether a map's own number is stable enough across every way a save is loaded is not checked: **read the game's code before choosing** |
| Going back to an older build | Accept it: an older build would not see facts saved only in the kit | At worst five days of an enemy's knowledge. Say so in the changelog entry |
| Versions | Framework's middle number for the kit (new for modders); the last number where only a store moved | The shared rule. Take each number by claim first |

## What done looks like

- Three stores answer from the kit; their old names still work; no caller outside them changed.
- A save made before the slice loads with every hearing, picture and fix it held, and saves them again in the kit.
- `python scripts/check-all.py` passes, the new guard among its steps, and the commit is chained on its exit code.
- `python scripts/mod-settings.py changes --since REV` lists nothing.
- The record says, in its status line, that slice 1 is built and in which versions, and keeps the before and after figures.
- **Then stop.** Slice 2 (reasons and the account) waits for the owner's go.

## Where things are

| What | Where |
| --- | --- |
| The design | [faction-attacks.md](../world/faction-attacks.md) |
| The memory note for sessions | `faction-attacks-record` in the project's memory folder |
| Game-free rules and their tests | `src/PhobosFramework/Rules/`, `tests/PhobosFramework.Rules.Tests/` |
| Store helpers already in the core | `src/PhobosFramework/Persistence/` (`PartStore`, `PerGame`, `TickCache`, `KeptWorldPart`) |
| The emitter model the hunt reads | `src/PhobosFramework/Emitters/Emitters.cs` (GAT5) |
| Code guards | `config/code-guards.json`; how they work: `external/phobos-modkit/docs/code-guards.md` |
| Fields that need no saving | `config/saved-fields.json`, `tests/test_saved_fields.py` |
| The model for a save-key test | `tests/test_satellite_save_keys.py`, `tests/fixtures/satellite-save/` |
| What the owner's newest save holds of these stores | Six factions' pictures of the home, 450 things in all (read 15 Dec 2026). Ask `python scripts/query-save.py` again; never edit a save |

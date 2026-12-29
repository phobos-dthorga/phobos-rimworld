# Dev-mode timing and Phobos Scope (20 Dec 2026)

**Status (24 Dec 2026):** the game's part is built (D'thorga Framework 0.901.0, slice `ms-s9`; [as built](#as-built-in-the-game)). **Scope's Rust recorder for D'thorga Companion is built** (slice
`sp-s1.1`, phobos-scope 0.5.0; [as built](#as-built-phobos-scope-050)). **The owner chose route 3** (card `timing-scope-route`, 22 Dec 2026): Phobos
Scope's recorder behind PhobosTiming's present calls. Routes 1 and 2, below, were the other two options.

## Gotchas first

- **Nothing should change while ms-s6 piece 2 (the owner's timing run) is
  waiting**: a timer swapped mid-measurement would give two runs that cannot be compared.
- **The Rust toolchain is already on the owner's PC** [checked 20 Dec 2026]: `cargo 1.97.0` and `rustup 1.29.0`, the very version
  Scope pins in `rust-toolchain.toml`. Only reading captures needs it; the game and players never do.
- **Player.log is overwritten at every game start** (Unity keeps one `Player-prev.log`), so today's timing blocks are lost after two
  restarts. Comparing runs across days needs the figures kept as files.
- **Scope is public and MIT-licensed on GitHub** [checked 20 Dec 2026, `gh repo view`]. Its README still says no licence is chosen;
  that line is stale, and a fix to it belongs in phobos-scope.

## Why the question arises

phobos-modkit's `AGENTS.md` says **in-game instrumentation is Phobos Scope's**: a recorder that runs inside a game and times the
sections a mod marks belongs there, not in the kit. phobos-rimworld has its own such recorder, `PhobosTiming`
(`src/PhobosFramework/Debug/PhobosTiming.cs`), older than that rule and grown since: on 20 Dec 2026 it gained the timing block that kit
1.297.0's `timing read` turns into a cost line for each kind of machine (slice ms-s6.1, Framework 0.841.0;
[machine systems, step 4](../machines-and-chemistry/machine-systems.md#step-4-first-piece-as-built-framework-08410)). Only Ostranauts uses Scope so far
(Phobos Ostranauts Framework 0.15.0, [Scope's integration page](https://github.com/phobos-dthorga/phobos-scope/blob/main/docs/ostranauts-integration.md)).
So one game follows the rule and this one does not, with no note saying why.

## The two, side by side

From Scope's README and `docs/capture-format.md`, and `PhobosTiming.cs` as it stands [code, 20 Dec 2026].

| | PhobosTiming + kit `timing read` | Phobos Scope |
| --- | --- | --- |
| Where it runs | Framework, a static class; about 30 sections across Framework, Vehicles and Radio, named by text | A .NET Standard 2.1 recorder DLL (no game or NuGet needs), operations registered once as handles |
| Off (dev mode off) | One bool test (`Prefs.DevMode`); the scope is an empty struct | Reads no clock and allocates nothing (Scope's own checks) |
| On | Two clock reads, a dictionary lookup by text, a few additions. Not measured | Summary about 110 ns a scope over its workload, detailed about 130 ns and 66 bytes (Scope's benchmark, not a game figure) |
| What it keeps | Calls, total and worst for each label, the game ticks covered, counts of things | The same aggregates, exact in clock ticks, plus counters, context (speed, pause), metadata (versions), and in detailed mode each timed call |
| How it leaves the game | A text block in Player.log at one dev-action click | A JSON capture file, written on an export command |
| Reading it | `timing read`: a cost line a tick and a thing, against a budget | Rust CLI: validate, HTML report, CSV, **before and after comparison**, Perfetto timeline (detailed only) |
| Threads | Not thread-safe; assumes the main thread [A] | One owning thread; calls from another are refused and counted |
| Limits | None | 3,600 s a capture; 20,000 kept records; depth 64 by default |

## The three routes

### 1. Keep PhobosTiming and the kit reader (`keep-timing`)

- **Cost**: nothing. The ms-s6 work stands as built.
- **The owner gains**: nothing new. Comparing runs stays by eye, one log at a time, and blocks are lost when Player.log rolls over.
- **Toolchain**: none.
- **Owes**: a note beside the kit's rule, with the owner's reason, that RimWorld keeps its own recorder (the shared rules: a
  difference with no note is a mistake).

### 2. Write Scope's summary capture from PhobosTiming (`scope-summary-capture`)

PhobosTiming keeps timing as now, and its report also writes a Scope `summary` capture: its aggregates map field for field
(`calls`, `total_ticks`, `max_ticks`, `incomplete` 0, `clock_frequency_hz` = `Stopwatch.Frequency`), the counts become gauges, and
versions go in metadata. It would also need a wall-clock start, which it lacks today (it knows game ticks only).

- **Cost**: small, all in dev mode; the off path unchanged.
- **The owner gains**: captures kept as files and Scope's comparison; **no timeline**, since a summary capture has none.
- **Toolchain**: the installed cargo, to read captures.
- **Against it**: a **second writer of Scope's format**, kept in step with Scope by hand. Scope's validator refuses unknown fields
  and any mismatch, so every format change breaks it until someone notices. The one-place rule weighs against it.

### 3. Scope's recorder behind PhobosTiming's calls (`scope-recorder`)

The Framework ships Scope's recorder DLL, built from a pinned phobos-scope submodule, as Phobos Ostranauts does. `PhobosTiming.Measure`
keeps its name and arguments, so **none of the 30 call sites change**: it registers each label as a Scope operation the first time
and keeps the handle (the cached labels in `MachineTiming` and `VehicleTiming` can keep handles instead). The dev actions start, stop
and export a capture; "Machines: timing report" still writes today's block from the same figures, so `timing read` and the owner's
one-click answer on card `ms-s6-report` hold.

- **Cost**: off, the same bool test. On, about the same order as today [A, not measured in the game]: both read the clock twice, and
  the label lookup stays. One more DLL in the Framework's `Assemblies`, a submodule, and a poll once a frame for Scope's time limit.
- **The owner gains**: captures as files, kept past a restart; **before and after comparison** that parts "fewer calls" from "cheaper
  calls" (the question every round of [performance savings](../tools-and-code/performance-savings.md) asks); context and versions in each capture;
  and a **Perfetto timeline** of a short detailed window. One tool across Ostranauts and RimWorld, and the kit's rule kept.
- **Toolchain**: the installed cargo, to read captures. The repository's gate needs no Rust: the recorder builds with dotnet.
- **Limits to know** [Scope's format]: 20,000 kept records fill in seconds on a busy colony, so a timeline covers a few seconds
  around a hitch, while the totals run the whole capture (up to an hour). A capture must stop at a load or a new game (Scope stops
  it with `world_change`). Calls from another thread are refused and counted, where PhobosTiming would race silently.
- **Unknown**: whether RimWorld 1.7's Mono loads a .NET Standard 2.1 assembly from a mod cleanly [A]. Phobos Ostranauts packages one
  for its Unity build. A first slice would check it with the start-up check (`game-runs.py`) before anything else.

## The agent's lean [A]

**Route 3, after ms-s6's cost lines are taken.** It keeps the kit's rule without a written exception, gives the owner the two things
the log cannot (comparison across runs, and a timeline), and costs no more in dev mode than today. Route 2 gives the comparison
without the timeline, at the price of a second copy of Scope's format to keep in step. Route 1 is fair if the owner sees no use for
comparing captures: the cost lines need nothing more.

What a next game would need under route 3: nothing in Scope; an adapter of its own (start, stop, poll, export), as Ostranauts has.

## A second asker: D'thorga Companion (22 Dec 2026)

**Scope's part is built ([below](#as-built-phobos-scope-050)). The owner chose Scope's captures (card `sp-measure-format`, 22 Dec 2026).** [D'thorga Companion's own speed](../tools-and-code/companion-speed.md) wants to time how long
each of Companion's pages takes to open (its row SP1), and to compare a version with the one before. That is what Scope's captures
and comparison are for, and a file of Companion's own would be a third timing format beside PhobosTiming's log block and the
window's `timing.ts`. But Scope does not fit as it stands [checked 22 Dec 2026, phobos-scope's `docs/project-direction.md` and
`README.md`]:

- **Scope's only recorder is C#**, for a game's mod. Companion's host is Rust and its window is a web page.
- **Scope's direction says there is "no native Rust game DLL, background service"** in its present slice, and Lua adapters "wait
  for a concrete consumer". A Rust writer for a desktop program is a new kind of user, so it is a change to Scope's direction
  record, on the owner's word, not only a choice in Companion.
- **One owning thread.** Scope's contract refuses calls from another thread, and says cross-thread recording "needs a deliberate
  contract extension". Companion's host answers each request on a worker thread, several at once.
- **What would keep the format in one place** [A]: the writer lives in phobos-scope, built on its Rust library
  (`crates/phobos-scope-core`, which already owns validation), and Companion depends on it. Companion writing the JSON itself
  would be route 2's fault again: a second copy kept in step by hand.

**Chosen: the first of these.** The Scope work is slice `sp-s1.1` and comes before Companion's own part (`sp-s1.2`); it changes Scope's
direction record, now on the owner's word. The third option was a small file now and Scope later.

The card's two main routes were: **Scope's captures**, at the price of a Rust writer and a several-threads contract in phobos-scope
first; or **a small file of Companion's own**, read by a kit report, with a note beside the kit's rule saying why a desktop
program's timings are not Scope's. The agent leans to Scope's, less firmly than for the game: the comparison is exactly what a
speed round needs, but the work in Scope comes first and is not small. This choice does not wait on, or hold up, the game's route 3.

### As built (phobos-scope 0.5.0)

Slice `sp-s1.1`, 22 Dec 2026. The contract is Scope's own to state
([capture format, "Format 4 changes"](https://github.com/phobos-dthorga/phobos-scope/blob/main/docs/capture-format.md#format-4-changes));
this is what `sp-s1.2` and the game's `ms-s9` need to know.

- **`phobos_scope_core::recording`** is the recorder, in the crate that owns the format. Companion depends on the crate.
- **Any thread may measure**, each on a track lent to it for its outermost scope. A scope stays on the thread that opened it. This
  took a new capture format, 4; the C# recorder is unchanged and writes 3.
- **A page's whole opening is not a scope**, since it starts in the window and ends there while host threads work: the window's
  times go in as a gauge in `ms`, which Scope's comparison reads version against version.
- **The recorder measures its own cost**, shown on a line of its own and left out of self times. On the owner's PC, in a synthetic
  run: about 110 ns a scope, and about 1.4 microseconds with four threads doing nothing but measuring [measured 22 Dec 2026].
- **Scope's C# recorder does not state its cost yet** [A: worth adding with `ms-s9`, since the shared rule asks it of a game's meter
  first of all]. Its reports now say so.

## As built in the game

D'thorga Framework 0.901.0, 24 Dec 2026, slice `ms-s9`, on the owner's go the same day. **No call site changed.**

**How to use it.** With dev mode on, in the debug menu under D'thorga:

| Action | What it does |
| --- | --- |
| **Machines: start a timing capture (totals, 5 minutes)** | Listens for 20 seconds, then records what every section took |
| **Machines: start a timing capture (timeline, 15 seconds)** | The same, with every call kept in its order, to see what met in one slow frame |
| **Machines: stop the timing capture and keep it** | Ends it early |

Then `python scripts/timing-captures.py` lists the captures, `read` reports the newest, and `compare BEFORE AFTER` parts fewer calls from cheaper ones.

**What differs from the design, all [A]:**

- **Scope's source is compiled into the Framework**, as phobos-log is, and not shipped as a DLL of its own. So whether the game loads a .NET Standard 2.1 file from a mod
  no longer matters, and no other mod's copy can clash with ours. Scope is pinned at `external/phobos-scope` (0.5.0) and unchanged.
- **It listens before it records.** Scope wants every section's name before a capture starts, and ours are made as they are first used. After 20 seconds, over 1,000 ticks at
  normal speed, the machines' slow looks have come round. A section first seen later goes to one shared line, "other sections", so its time is not lost.
- **PhobosTiming's own sums stay**, so the log's block, `timing read` and an outside recording's cost lines (slice ms-s6) work as before, also during a capture.
- **A capture states its own cost**: a thousand empty sections are timed before it starts, and the capture carries the cost of one. The message at its end gives the share of the time.
  Scope's own C# recorder still does not state it, so a next game must do the same in its adapter.
- **It ends at a load or a new game**, since two games' figures must not mix. **Closing the game during a capture loses it.**
- **What goes in the file**: the game's version, our mods' versions, how many mods and maps, and dev mode. No save, colony or folder name.

- **Lets** two versions be compared from play. **Stops**, **changes** and **noticed by**: nothing in play, by choice. **Risk**: none.
- **Cost while no capture runs**: one comparison a frame, and one more bool test for each section.
- **What a next game would need**: an adapter of about this size (start, stop, poll, export) and its own words for speed and counts.

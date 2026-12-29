# A new-mods review tool: design (7 Dec 2026)

**Status (8 Dec 2026):** steps 1 to 7 built in phobos-modkit 1.215.0 to 1.218.0 (`mod-review`: the baseline, the diff, each mod's
rules and known problems judged as if switched on; with `--harmony` its patches and the methods ours patch too; with `--defs` its Defs
and XML patches against ours from a copy of the list in the kit's cache, how many of its Defs the patched-Defs file holds, and tie-in
hints from `config/mod-review.json`'s topic tags; the types our C# reads by name that a mod defines, and its namesakes; `record`
for a record skeleton; `scripts/mod-review.py` here), with the patch reader's gap (NF5) fixed; the
Companion plugin in D'thorga Companion 0.161.0 (it shows steps 1 to 3 so far). The topic tags are agent defaults for the owner to
revise. Step 6 differs from the plan: the patched-Defs file is written before any C# runs, so it cannot show a takeover made in C#;
namesakes (a mod's own type with the short name of one we read) are the lead for those instead, and found the VTOL framework's
`VtolVehiclePawn` and the C-130's flare dispenser, both checked by phobos-rimworld-85 on 8 Dec 2026 and not faults
(`namesakesChecked`).

**Why.** The owner adds mods every few days and asks each time for the same review: what is new or switched off since the last look,
whether it is safe for the game and our mods, and what it could tie into. The first review ([new-mods-review-2026-12-07.md](new-mods-review-2026-12-07.md))
took about twenty tool runs by hand. This design makes it one command, and a page in D'thorga Companion.

## Read this first

- **It lives in phobos-modkit, game-free** (the shared rule "build for every game from the start"): the baseline and the diff are any
  game's; what RimWorld adds is an adapter of readers the kit already has. This repository gets a thin `scripts/mod-review.py` and its data.
- **It only reads.** Workshop comments are paced (about 8 s each, as `workshop-research.py` does), and nothing is ever subscribed,
  switched on or written to the game's files.
- **The four gaps the first review hit by hand** are the core of it: nothing records what was reviewed last; the Defs, Harmony and
  known-problems checks see switched-on mods only; patched Defs cannot be told apart by mod; and nothing proposes tie-ins.

## What it does

`python -m phobos_modkit mod-review [--since last|DATE] [--write-record] [--accept]`

1. **The baseline** [A]: a file per game in the kit's cache (`modkitCachePath`): the date, and for every installed mod its package ID,
   Workshop ID, on or off, version and Steam update time. The first run seeds it from `mod_list.remember`'s `first_seen` (kit
   `mod_list.py`), or from the committed `owner-mod-list.md` here. `--accept` moves the baseline to now once the owner has read the review.
2. **The diff**: new on, new off, switched on, switched off, removed, updated (Steam's update time), using `refresh-mod-list.py`'s
   `scan()` and `inactive()` and the kit's `mod-list compare`.
3. **Health, per mod in the diff**, on and off alike:
   - its About rules judged as "the active list plus this mod" (needs, load order, incompatibilities), from `refresh-mod-list.check`;
   - known problems that **would fire if it were switched on** (today `mod_list.known_problems` fires only when every named mod is on);
   - its Workshop details and newest comments, with the uploader's last reply (`workshop_cli.resolve`, `steam-workshop report`);
   - its Harmony patches and **the methods it shares with ours**, with which prefixes may skip ours (`patches.mod_assemblies` and `refresh`
     on a separate index, so a switched-off mod can be read; `query-patches targets`). It should also flag prefixes applied by hand with
     `harmony.Patch`, which the reader misses today (it did not flag LTS Furnishing's skipping prefix);
   - **Def clashes and XML patches in both directions** with ours (the defs index built from a scratch `ModsConfig.xml` holding the active
     list plus the mods under review, with its own `--cache` and `--dump`);
   - its start-up cost from `startup-impact` once it has been loaded, and machine noise for its powered buildings (this repository's
     `machine-noise.py`, named in the config below).
4. **Patched Defs by mod**: join PatchedDefs.xml's `pdef` table to the defs index on `(def_type, def_name)`, so "what did this mod change,
   as patched" is one query; warn when the dump is older than the newest mod in the diff.
5. **Tie-in hints**: match each new mod's Def types, comps, mod extensions, thing categories, research, benches and Harmony targets
   against ours and against **topic tags** in this repository's `config/mod-review.json`, and mark mods already tied
   (`archive_cli.tied_mods`). A hint is a lead for a person to read, never a verdict.
6. **Our by-name readers**: list the types and members our code reads by name (what `check-targets.py` already reads) that a new mod
   **replaces at run time**: the gap that hid NF1 to NF3 in the first review. Start with a plain check: a type we read that exists but no
   loaded Def uses.
7. **Output**: the kit's report envelope (Markdown or JSON), and with `--write-record` a dated record skeleton in this repository's
   layout (status line, read-this-first, tables, questions, who chose what), for a session to finish.

## This repository's part

- `scripts/mod-review.py`, a thin wrapper as the other scripts are; a row in the tool table of `AGENTS.md` and `scripts/AGENTS.md`.
- `config/mod-review.json` [A]: our package-ID prefix, the topic tags (vehicles, aircraft, radio, weather, chemistry, medical, factory,
  gravships, orbit), each with the Def types, comp names and keywords that mark a mod as touching it, and the extra commands to run
  (`machine-noise.py`).
- **The orbit tag is a check the owner asked for** (29 Dec 2026: "The reading as built, plus the check in our tools", of the guard that
  holds a setting of ours while another mod contradicts it; `hard-burn-review-2026-12-29.md`, HB3). A mod that defines a planet layer,
  or whose classes or patches name one or a map in space, is hinted. **For each such mod, ask whether it keeps things at fixed places in
  orbit**: if it does, it joins `src/PhobosRadio/HeldSettings.cs` beside Hard Burn. On the day it was added it hinted Hard Burn, and of
  the 435 mods on the owner's PC ten more, the game's own Odyssey among them; "Orbit" as a word was left out, since it also caught
  orbital strikes and traders [A].
- Its cache path declared in `config/settings.json`, so the Settings page lists it.

## D'thorga Companion

An own plugin, `own-plugins/mod-review`, after `own-plugins/game-runs` [A]:

- `plugin.json` with one command (`tools/mod_review.py`, which calls the kit), a report on **Home** ("N new mods to review since <date>")
  and a page per review: the diff, a health row per mod, the tie-in hints, and an **Accept** button that moves the baseline.
- It runs by itself after a mod-list change (the Companion already keeps lists at each start), never during play's busy moments, and asks
  Steam only when the owner presses for comments.

## What a next game would need

Its mod-list reader (on/off, versions, update times) and, where the game has them, its Def and patch readers. The baseline, the diff, the
Workshop part, the comments and the record skeleton are game-free. Project Zomboid has Workshop items and Lua; its "Defs" would be its
scripts and recipes, so its adapter starts with the diff and comments only.

## Hand-off

For the building session: build kit steps 1 to 3 first (baseline, diff, health for active and switched-off mods), then the Companion
plugin, then steps 4 to 6. The first review's commands, listed in its Sources, are the test: the tool should reproduce its tables.

## Who chose what

**Owner (7 Dec 2026):** a script, possibly a Companion plugin; designed here, built by another session.
**Agent:** where it lives, the baseline file, the config, the step order and the plugin's shape, for the owner to revise.

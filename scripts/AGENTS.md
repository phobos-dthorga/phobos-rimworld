# Tools, scripts and tests

Which script answers which question, and the rules for using tools, writing scripts and tests, installing and committing. A
session reads it before using a tool, writing a script or a test, installing, or committing.

Split from the root `AGENTS.md` on 21 Nov 2026 (the owner's yes: "keep a slimmed-down AGENTS at the root"); the root's rules
apply here too. **How each tool works (its reports, flags and limits) is written once, in the kit's docs**, in
`external/phobos-modkit/docs/`: read the doc named below before a tool's first use in a session. This file keeps which script
to run, and the rules that are this repository's or the owner's own (owner's docs rewrite, 23 Nov 2026: one home per topic).

## Which script answers which question

Every script is run as `python scripts/<script>`. The third column is the kit doc in `external/phobos-modkit/docs/`.

| The question | Script | How it works |
| --- | --- | --- |
| Anything in a save: pawns, things, map grids, world, mood, what changed | `query-save.py` | `rimworld-save.md` |
| A state our rules say should never be: in a save (`query-save.py checks`) or the running game (`perf.py look-check`, ask first) | `query-save.py`, `perf.py` | `checks.md` |
| A fault in the log | `triage-log.py` | `rimworld-log.md` |
| The modders' reference site (DocFX), and which modder-facing types have no summary | `reference-site.py` | `docs/development/reference-site.md` (this repository) |
| The game closed by itself; asking Windows for full dumps | `crash-dump.py` (`setup`) | `crash-dump.md` |
| Which mod defines or patches a Def, and the Def as patched | `query-defs.py` | `rimworld-defs.md` |
| Which machines would make radio noise, and which of the four layers catches each; with `colony`, the machines standing in a save: noise by category and by type, what each antenna hears and from whom, a telescope's kelvin, strays, and what changed since an older save (`--save`, `--against`). **Run both before and after changing a noise rule**; the sums are the game's own, through `tools/NoiseReport` | `machine-noise.py` | `docs/development/archive/radio-machine-noise.md` (this repository) |
| Which joint research field each project in the owner's game falls in, by the vote and the old cascade, graded against the pinned projects (`explain NAME` for one project's votes; `--set NAME=NUMBER` to try a weight). **Run it before changing a field's words or a weight**, from the patched Defs | `joint-fields.py` | `docs/development/archive/radio-data-links.md`, DL89 (this repository) |
| How the goods families (world industry IN10, IN12) sort the owner's tradeable goods, by what placed each, what is left over, and the input table the recipes give (`--family NAME` for one family's goods, `--left 0` for every good left over). **Run it before changing a family's Def or the sort**, from the patched Defs; it runs the real rules through `tools/GoodsReport` | `goods-report.py` | `docs/development/world/world-industry.md`, "What the recipes say" (this repository) |
| The game's or another mod's code; what changed between builds | `query-code.py` (`compare`) | `rimworld-code.md`, `code.md` |
| Where another author's public source lives; cloning it | `source-repos.py` | `rimworld-sources.md` |
| What an update of the game or a tied mod changed | `assembly-archive.py compare` | `rimworld-archive.md` |
| Whether an update or an author's source touched what we patch | `upstream.py` | `rimworld-upstream.md` |
| After an update, everything at once | `update-check.py` | `rimworld-update-check.md` |
| Known problems between other authors' mods | the kit's `feeds` | `feeds.md` |
| Which mods patch a method | `query-patches.py` | `rimworld-patches.md` |
| Where the running game spends its time; a frozen game; memory over time | `perf.py` | `rimworld-perf.md` |
| What is in memory and why it is still there | `perf.py look`, `look-kind`, `look-why` | `heap-reader.md` |
| How long the game takes to start, and which mods cost it | `startup-impact.py` | `rimworld-startup.md` |
| Which active mods are ready for a game version | `version-readiness.py` | `rimworld-readiness.md` |
| The settings the owner plays with | `mod-settings.py` | `rimworld-settings.md` |
| The owner's mod list | `refresh-mod-list.py` | this file, below |
| Which mods are new, switched or updated since the last review, and whether each is safe (`accept --apply` once the owner has read it) | `mod-review.py` | `mod-review.md` |
| A mod's Workshop page and comments; a Steam collection | `workshop-research.py` | `workshop.md` |
| What updating or going back would change | `installs.py` | `installs.md` |
| The code behind a changelog entry | `changes.py` | `changes.md` |
| What happened to our mods over time | `history.py` | `history.md` |
| What D'thorga Companion's art and sound plugin would ask, show or put in (`look`, `ready`: a question as JSON on standard input) | `art/bench.py` | `docs/development/art-and-sound/art-pipeline.md` (this repository) |
| What is safely copied; copying what cannot be made again | `safe-copies.py` | `safe-copies.md` |
| The paths and settings a script reads | `settings.py` | `settings.md` |
| Whether textures need encoding | `textures.py` | `rimworld-textures.md` |
| What of ours has no sound or borrows one, and which sounds are made and not put in | `sound-audit.py` (`list`, `waiting`, `borrowed`, `unused`, `screens`) | its own opening lines; the plan is in the sound catalogue |
| Whether the game's pictures of our screens (the UI kit's gallery) are stale; taking them again, also as a night step of `art-run.py` (`take --set ui-kit --apply` starts RimWorld: the owner's word only) | `pictures.py` | `pictures.md` |
| What a window or tab of ours looks like, drawn with the game closed from the mod's own built file; words with no room, or over other words or a button. A new screen gets a scene in `tools/Previews/`, and `config/screen-previews.json` lists the files | the kit's `screen-preview` (`list`, `draw`) | `screen-preview.md` |
| Whether the game starts cleanly with our mods (GR1), and how each screen of ours looks on a copy of the owner's newest save against the accepted pictures (GR3: `screens`, `accept`, `flag`, `publish`; `take --kind screens --apply` starts RimWorld too); the largest picture the game takes and what each size holds in graphics memory (`pictures`, from `take --kind pictures --apply`, which starts RimWorld as well); starting it to check, as a night step of `art-run.py` (`take --kind startup --stale --apply` starts RimWorld: the night queue or the owner's word only) | `game-runs.py` | `game-runs.md` |
| Everything a commit needs checked (the gate) | `check-all.py` | `gate.md` |
| What the living economy's rules would have made of a save's whole past (every town's real harvests since the game began, through the real rules: booms, recessions, how often each changed), and what a changed figure would do (`--set NAME=NUMBER`, `--sweep NAME=A,B,C`, `--keep` and `--inputs` for a history changed by hand). **Run it before changing an economy figure or rule, and after**; it starts no game and reads the newest save. The figures offered as sliders on D'thorga Companion's What If page, with their steps, are in `config/replays.json`; **a figure added there is swept across its steps first**, as its ends are the range the page calls tried. The owner's kept figures are `own/` (git-ignored), laid over the install by `deploy.py` | `economy-replay.py` | `replay.md`, and `rimworld-save.md` for `climate` |
| What the sea would have done to coasters near home over a save's whole past (the lanes the game would sail, found again from the save; the wind of every past hour from the world's seed; the skipper's look through the real `SeaVoyageRule`): voyages held in port, turned back, caught out in a sea above their limit, and what a changed look, limit or sailing interval would do. `totals --set lookHours=12` sets two runs side by side, every voyage counted; `--region N` takes towns further from home where the rules' region holds none by the sea (PG23's case). **Run it before changing a sea figure or the skipper's look** | `sea-replay.py` | `replay.md`; `docs/development/world/living-region.md`, "The sea replay" (this repository) |
| What a save's World War would do fought again from its start (the save keeps where it began and where it stands, not the quadrums between): each quadrum the land worked out by the real `TerritoryRule`, the fronts weighed by `WorldWarRule.Fronts`, by distance (`byLand=0`, as now) or by land (TE17), the falls made and the war's end judged. `totals` sets the two side by side with the war as it stands; `tension` gives each pair's border part now, by facing towns and by shared edges; `land` says where the land nobody holds lies, by gap width: inside one faction's land, between two factions', fringe and deep wild. **Run it before changing a front, territory or border-tension figure**; it starts no game and reads the newest save | `war-replay.py` | `replay.md`; `docs/development/archive/territories.md`, "The war replay" (this repository) |
| How far each work built in stages is in a save, the one thing it waits for, what it still takes, and what wears and is due a refit (`query-save.py works`, read through `config/works.json`: **a new building or vehicle of ours that is built in stages gets its entry there in the same change**, and `tests/test_works_save_keys.py` holds its keys to the code); what such a work costs down to raw goods, its days at the site and at each bench, and the slowest bench (the kit's `bills list` and `bills tree`). **Run `bills tree` before and after changing a stage, a part or a bench** | `query-save.py`, the kit's `bills` | `works.md` |
| Any list our mods keep in a save, such as the letters that wait for something to come true (`query-save.py lists`, `lists waits`, read through `config/save-lists.json`: **a new list worth asking about is an entry there, never code**, and `tests/test_save_list_keys.py` holds its keys to the code) | `query-save.py` | `rimworld-save.md` |
| Which plans of attack are afoot in a save, each one's stages and what each side knows of the other (`query-save.py plans`, read through `config/operations.json`); what factions' plans would have made of a save's past (each day's pass run again by the real `AttackPlanRule`, through `tools/AttackReplay`, against the raids that really came, from UI Rethemed's record of threats where the save has it): raids a plan became, days of warning from the gathering, plans ripe in vain, the save's own plans against the rule (`totals`), and what a changed figure would do (`--set`, `--sweep`). **Run it before changing a plan figure in `AttackPlans.xml`**; it starts no game and reads the newest save | `query-save.py`, `attack-replay.py` | `plans.md`, `replay.md`; `docs/development/world/faction-attacks.md`, "The attack plan replay" (this repository) |
| The radio's HF tables, from VOACAP and NTIA's LFMF in WSL (`run`, `pack`, `show`, `ground`, `ship`) | `hf-tables.py` | `docs/development/archive/radio-hf.md` (this repository) |
| Whether a fitting, tune or upgrade node declares a grant, figure, mount or key nothing reads | the kit's `effects` (gate step "declared effects") | `effects.md` |
| What asks for each text a player reads, what looks wrong in it, and what was judged of it | the kit's `words` | `words.md` |
| Harmony targets and by-name lookups | `check-targets.py` | `rimworld-targets.md` |
| How many buttons (gizmos) our C# makes, by kind (switch, menu, window, stop, one per item), the most each host can show, before and after our tiles (`list --over N`, `host NAME`), and the switches our Defs declare (`loads`, `loads --vehicle DEF`). `game` reads the last count taken in the game (dev mode, "Command bar: count buttons"). **Run it before and after adding buttons to a vehicle or a station.** It weighs no conditions and sees no other mod's buttons: only a count in the running game is exact | `gizmo-count.py` | `docs/development/screens-and-first-steps/gizmo-crowding.md` (this repository) |
| Which mods use each folder and file of D'thorga Framework's core (`list`, `folder NAME`), who its rules are for (`rules`), and whether a file new to the core has two users (`check`, the gate's "framework homes"). `defs --part "vehicle part"` reads a part's own Defs as well: whose each Def and file is, and `--why NAME` for one. **Run `list` before and after moving code out of the core**; the homes are `config/framework-homes.json` | `framework-homes.py` | `docs/development/tools-and-code/framework-homes.md` (this repository) |
| Whether every element of our Defs fills a real field, and every class and Def it names exists (the gate's "Def check") | the kit's `rimworld-def-check` | `rimworld-def-check.md` |
| The generated tables in our docs: projects, Harmony patches, what each mod needs, each mod's settings, the player guide's fact columns (costs, power, research, recipes, defaults) | `doc-tables.py` | `doc-tables.md` |
| What the tools, builds and tests left behind | `cleanup.py` | `cleanup.md` |
| The vehicle schema checker as one file for modders, the kit's readers inside (from `external/phobos-modkit/python`: `python -m phobos_modkit bundle ../../../scripts/check-vehicle-schemas.py --python 3.9 --out FILE`); its readers (.NET metadata, load folders, inheritance, XML patches) are the kit's, so a fix to them goes there | the kit's `bundle` | `bundle.md` |

## Working with the owner

- **Tools before LLM reading, even when the tool needs work first** (owner, 7 November 2026). When an analysis (of logs, saves,
  mod Defs, assemblies, Workshop pages or anything else) can be done by a tool we already have, in phobos-modkit or `scripts/`,
  use the tool. When it could be done by one only after a fix, an update or a new feature, **make that change first and then
  run the tool**, rather than spend more tokens having an agent read the raw material for the same or much the same answer.
  Shared changes go to phobos-modkit under its own rules, then the pin moves here. Read raw material by hand only for what no
  reasonable tool change would answer, and say so in the reply. The tools, their order and their gaps are in
  `docs/development/analysis-tooling.md`.

### Saves, logs and crashes

- **Answer questions about a save with `python scripts/query-save.py`** (`thing <ID>` for everything one thing saved, such as
  a vehicle's systems and fault history), and read the raw save only for what the index does not hold.
- **Run `python scripts/query-save.py checks` over a reported save before reading it by hand** (owner's choice, 25 Nov 2026,
  after the HEMTT's 975 steel sat in four saves unnoticed): its rules are `config/checks.json`, and **a new rule that would have
  caught a fault goes there in the change that fixes it**. Live checks (`perf.py look-check`) take a snapshot: **ask first**; on the
  owner's game a snapshot has no room (error 1450), so add `--freeze` (the game stands still while it is read, 120 s at most). A
  finding is something to look at, never a test (`docs/development/archive/test-automation.md`).
- **test-pass accepts rows by itself, and that is never a pass** (kit 1.315.0; `docs/development/tools-and-code/accepting-tests.md`): **by proof**, when every
  claim a machine can check was shown, or the weaker **seen often**, with no fault noted. It is worked out at every reading, so never write or
  edit an accepted sentence by hand: `apply --apply` does. **A row it lists as taken back is a session's work, not the owner's.**
  `python scripts/test-pass.py claims --rows ID` gives the fingerprints; the session that wrote a row's claims never checks them itself.
- **A session's own rows are shown to the owner as it ends.** **`python scripts/test-pass.py brief --since REV`** (REV the
  commit the work started from) gives the short list for a session's end: at most five of its own rows, for the owner's yes or no
  in a line; write each answer with `apply --verdict ROW:passed --apply`. Every session that wrote or changed rows shows it at its end:
  the shared rule (kit 1.294.0, card rv-brief-rule).
- **`test-pass.py report` names evidence no note can fit** (kit 1.356.0): under "Evidence no note can fit", a row whose `detail` leaves out the
  thing's name every note opens with, and the detail to ask for instead (`*: WORDS`). **It should be empty: mend `config/test-evidence.json`
  when it is not.** `tests/test_test_evidence.py` refuses a bare Def name before a commit; this finds the rest once a note comes.
- **test-pass reads the saves' histories too** (`saved` in `config/test-evidence.json`): a key under `saved.` is the kit's, from a
  vehicle's event log or logbook, never a `Seen.Note`; its version comes from Framework's version ledger (0.287.0).
- **A figure a save holds is evidence through a save check's `note`** (owner's choice, 26 Nov 2026; kit 1.129.0): a key under
  `check.` is the kit's, one note per thing per save, judged by the row's `expect`. Give the rule `row`, map the key in the same
  change, and add a `fault` for what the design says is impossible. Select `{"class": "*VehiclePawn"}`, or a `def`: jets save their own vehicle class. Vehicle
  Framework saves its own parts by place (`statHandler/components/li[N]`), so say in `why` which part and as of when. **A graph
  history is read with `samples(path, min, max)`** (kit 1.130.0): take the range from the quantity's Def and name it in `why`, and
  **begin every save figure rule's `when` with `ofPlayer`** (kit 1.131.0): another faction's vehicle off a map is never updated, so its
  history can be months old. **A live check may note figures too** (kit 1.134.0), for a value only the running game holds (a derived
  field never saved); the kit keeps its notes, and a live check cannot tell whose a thing is yet, so say in `why` why only the player's
  things meet its `when`. D'thorga
  Companion 0.101.0 runs the save checks by itself on the newest save: **a finding on Home is not the owner's error to explain**.
- Read the owner's `Player.log` before assuming a reported fault is the owner's error, and **start with
  `python scripts/triage-log.py`**. Open the raw log only for what the summary cannot answer.
- **When the game closes by itself with little in its log, run `python scripts/crash-dump.py`** (owner, 9 Nov 2026). For a
  stack overflow the game's error output can name the methods a small dump cannot
  (`docs/development/archive/crash-2026-11-09-stack-overflow.md`). **A full dump names them** (owner's go-ahead, 18 Nov 2026):
  **`python scripts/crash-dump.py setup`** says whether Windows keeps full dumps of RimWorld and gives the PowerShell lines that
  ask it to; the owner runs them (or `setup --apply`) in an administrator window. **Agents never run `--apply` or `--off`.**
- **When the game shows its "unrecoverable error" dialog, the same script reads the zip it leaves** in its `Crashes` folder (owner,
  6 Dec 2026: "teach the crash tool to read that report"; kit 1.203.0). With no file named it takes the newest of those zips and
  Windows' dumps; the zip's .NET crash report names the failing thread's methods, says whether any other thread was at work, and
  lists the exceptions threads held. **Never unzip and read a crash by hand first.**

### Defs, code and other authors' source

- **Answer which mod defines or patches a Def with `python scripts/query-defs.py`** before searching mod folders by hand. The
  patched view comes from the file D'thorga Framework writes on request (dev mode: its settings or the dev action "write patched
  Defs at the next start", then a restart).
- **Read another mod's Defs as patched by default** (owner, 8 Nov 2026). `python scripts/query-defs.py patched <defName>`, from
  `PatchedDefs.xml`, is the first source for what a Def really is in the owner's game; `who` and `show` then say who defines and
  patches it and give the parent chain. Fall back to the as-written view only when the file has a blind spot, and say which: it
  is missing or older than the change in question (the report says when it may be); the Def is made in code; C# changes it at
  startup (Vanilla Expanded Framework sets its delivery spot's build category that way); inherited values are needed (the file
  is written before inheritance); or the mod was not active when it was written.
- **Answer questions about the game's or another mod's code with `python scripts/query-code.py`** (owner, 8 Nov 2026), before
  grepping a decompile or sending an agent to read one, and cite what it shows as `file:line`. It reads every tree in
  the decompiles' folder; `--in ours` narrows to our `src/`, and builds only the indexes it queries. **A `--corpus NAME=PATH` given
  replaces those trees** (kit 1.141.1), so a question about one tree builds one index. A tree not yet decompiled needs decompiling first, into
  `<the decompiles' folder>/<name>`. **That folder is the `decompiledPath` setting** (owner, 29 Dec 2026: "move the rest to K: with that
  setting"; on the owner's machine `K:\phobos-rimworld\decompiled`), else the ignored `.local/decompiled`: `python scripts/settings.py` says
  where it is, and an older record's `.local/decompiled/<name>` is `<that folder>/<name>` now. **Both tools that read decompiles read
  that setting**: `query-code.py`, and the kit's `rimworld-code` (1.357.0; D'thorga Companion's "their code"). **`compare OLD.dll NEW.dll` says what changed between two builds** (owner, 9 Nov 2026); its
  decompiles stay in the kit's cache, outside every repository. A single assembly's metadata, call graph or constants are REA's
  job only where it can read them (evaluated 9 Nov 2026: not the game's assembly, and whole-file only for small mods; an unread
  file exits as a success with zeros); the owner has it set up (`docs/development/analysis-tooling.md`).
- **Public source before a decompile** (owner, 18 Nov 2026: the original source "will be so much more rich in what it can
  offer"). Before decompiling another author's assembly, look for its public repository, GitHub first: **read
  `docs/development/third-party-sources.md`** (generated from `config/source-repos.json`), **and run `python scripts/source-repos.py
  --installed --write`, then `python scripts/doc-tables.py --write`,** when the mod is missing or unconfirmed there. **A new tie-in's
  mod is looked up in the same change**: the gate's doc tables step fails for a tied mod the register does not name. A link found by
  hand goes in its row's `notes`, which the tool keeps.
  An unconfirmed candidate may still be its source (a rename, or source with no About.xml): judge it and say so. Where one
  exists, read it at the tag or commit matching the build in play, with its commit history for what changed and why; **clone it
  with `python scripts/source-repos.py --clone`** (`--update-clones` to bring clones up to date) into `sourceClonesPath` from
  `.local/install-settings.json` (the owner chose `K:\phobos-modkit\sources`, 18 Nov 2026, as drive D: was at 2% free), where
  `query-code.py` indexes it; `git log -- <file>` there gives the author's own reason for a change. A repository that holds
  built files only (the report's "C# files" is 0: Dubs' three, Medical System Expansion 2): decompile for code, read the history
  for what changed. Decompile only when there is no public source, when it does not match the installed build, or for a quick
  check of the file the game actually loads, and say which you read.
- **Watch what the clones cost** (owner, 18 Nov 2026): every `refresh-mod-list.py` run prints their size and the drive's free
  space, and the tool refuses new clones on a short drive. **Never delete a clone, or anything else to free space, without
  first telling the owner** what is short and what their choices are, and waiting for their decision.
- **New local data goes on the drive the owner chose, never the repository's drive** (owner, 19 Nov 2026: "Just use K: from now
  on instead of D:"; D: was at 2% free). Caches, work files, clones and staging that are neither shipped nor committed take
  their folder from a key in `.local/install-settings.json` (`sourceClonesPath`; `artWorkPath` for the art tools' masks, parts
  and staging, read through `scripts/art/art_paths.py`, which still finds files made earlier in `.local/art`). A new tool that
  writes much gives itself such a key. The repository, shipped textures and committed files stay where they are.

### Updates of the game and of tied mods

- **Answer what an update of the game or of a mod we tie into changed with `python scripts/assembly-archive.py compare
  <file>`** (owner, 18 Nov 2026: Steam replaces the older build, so it could not be compared). Every `refresh-mod-list.py` run
  keeps new versions of `Assembly-CSharp.dll` and of every active mod our About.xml and LoadFolders.xml name. For a game build no
  snapshot saw, the owner can fetch it with DepotDownloader; **agents never log in to Steam**.
- **Whether an update or an author's source touched what we patch: `python scripts/upstream.py`** (owner's go-ahead, 18 Nov
  2026): `updates` against the archive, `pending` against the source clones' commits. Run it after `refresh-mod-list.py` and
  before an install; it matches by name, so **read each listed commit or diff before acting on it**.
- **It also runs each night on GitHub's own machine** (`.github/workflows/upstream-watch.yml`, the owner's go-ahead of 23 Nov
  2026, D'thorga Companion's `docs/online.md` O3): `pending` for the last 30 days, from clones made straight from
  `config/source-repos.json`, with its findings left on the `companion-results` branch, committed only when they change.
  **Never commit to that branch by hand**; the run alone writes it. Its kit version is the `kit-ref` the workflow names, not this
  repository's pin.
- **Known problems between other authors' mods are published in `feeds/known-problems.json`** (the owner's choice, 23 Nov 2026:
  "public, facts and links"; D'thorga Companion's `docs/online.md` O2), which every Companion's Mod list check warns of. **Check
  each entry as a report is checked before adding or changing it** (phobos-modkit `rules/reports.md`): against the author's
  newest public source or Workshop build, saying in `versions` what it was checked against and what was not; plain facts and
  what to do, no blame. Mark one `fixed` with the day once the author fixes it, rather than deleting it. Write it through the
  kit (`feeds index --folder feeds --name phobos-rimworld --title "Phobos RimWorld" --write`, then `feeds check --folder
  feeds`).
- **After an update, start with `python scripts/update-check.py`** (owner, 20 Nov 2026: the checks run by hand after that day's
  updates, "implemented into Companion"; D'thorga Companion's Since you last played runs it). It keeps the tied mods'
  newest builds itself before comparing (kit 1.300.0). What is ours is
  `config/update-check.json`, which check-targets.py reads too.
- **A row added to `docs/development/temporary-patches.md` gets its line in `config/temporary-patches.json`** (the members its
  fault lives in) or under its `notWatched` with the reason, in the same change; `tests/test_temporary_patches_list.py` holds
  them together. **A row the check calls `not-found` was never compared** (kit 1.337.0): correct its `mod` from the names it gives,
  or add the mod's `packageId`, which outlasts a renamed mod.
- **Answer which mods patch a method with `python scripts/query-patches.py`** (owner, 8 Nov 2026), before decompiling a mod to
  look for patches, and before adding a patch of ours, to see who else is there.

### The running game

- **Answer where the running game spends its time, and which mods cause it, with `python scripts/perf.py`** (owner, 17 Nov
  2026: "build the tool"), never by reading code alone: `record --label` while the slow moment is on screen, then `report`,
  `mod <name>` and `compare`. **Ask the owner before recording their running game, and to save first**: attaching can hitch it.
  A performance fix is checked with a recording before and after; a recording measures, never tests.
- **What else a recording answers** (kit 1.151.0; the owner's "implement all of these", 28 Nov 2026), before reading code:
  **`callers METHOD`** for which code and mods lead to a slow game or .NET method (the report's **hot spots** list them; the
  first found 35% of the main thread in vanilla `GetComp`'s lock); the report's **lock waits** for who waits and which thread
  holds the lock; **`record --alloc`** for who allocates what; its **stalls** and **over time** for hitches and work done now and
  then; **`trend`** for whether our mods grew costlier between recordings. With D'thorga Framework 0.380.0 on, a recording has
  the game's own **ticks and frames a second** and **milliseconds a tick**; compare by those, and heed its **"not like for like"**.
  **`reindex --all`** gives recordings made before 1.151.0 their tables over time (it reads files only, no asking needed).
- **Read a recording's findings first, and send the owner to the Companion** (kit 1.152.0 to 1.156.0; the owner, 28 Nov 2026:
  "relevant, compiled, condensed information"). A report opens on at most five ranked **findings** and the game's own figures;
  **`costs`** says what each mod cost in the newest recording against the earlier ones; a recording keeps **the log while
  recording** and its mods' settings prints, so `compare` says when settings changed. The owner reads all of this on D'thorga
  Companion's **Performance** page (Shift+F; Ctrl+Alt+P records from inside the game), with every mod, method and log message
  linked: point them there rather than pasting tables.
- **Find what our own code could save with `python scripts/perf.py savings`** (kit 1.174.0; the owner, 4 Dec 2026: "Yes, build the
  savings report first"), before reading code or any other table: each piece of work once, what it waits on, its file and line now, and
  whether it changed after the version recorded, so a recording from an older install still answers. **A cost kept on purpose, or there
  only with a testing setting on, gets a line in `config/performance-notes.json`**, so it is not worked out again.
- **A frozen or stuck game: `python scripts/perf.py stack`** (owner's go-ahead, 18 Nov 2026), before guessing from code.
- **Memory: start with `watch`** (owner, 19 Nov 2026), which follows the game without pausing it (`--no-counters` attaches
  nothing). Then `heap`, and **`heap-compare`** for what grew: **take three over minutes before calling it a leak**. **Ask the
  owner before each heap**, as for a recording: from kit 1.151.0 it is a Windows snapshot (a pause of about half a second, or
  `--freeze` when Windows has no room), and `heap --gcdump` the old forced collection, which pauses the game until it is done.
- **What is in memory and why it is still there: `look`, `look-kind TYPE --open` and `look-why TYPE`** (owner, 20 Nov 2026, for
  D'thorga Companion's Explorer; phobos-modkit's heap reader). Each takes a Windows snapshot that pauses the game briefly (how
  long: `external/phobos-modkit/docs/heap-reader.md`). **Ask the owner before each snapshot.** Counts include garbage not yet
  collected, so **answer "is it a leak?" with `look-why`**, never from counts alone.
- **Look before guessing** (owner, 21 Nov 2026): when a fault is about what the running game holds (a value, a cache, a thing
  that will not act) and no save or log shows it, ask the owner for a snapshot while it is happening, before reasoning from code
  alone. A snapshot shows one instant: that a value is wrong, never how it came to be.
- **Answer how long the game takes to start, and which mods cost it, with `python scripts/startup-impact.py`** (owner, 8 Nov
  2026). Start-up time varies between identical launches, so **trust only a difference that repeats**.
- **Answer which active mods are ready for a game version with `python scripts/version-readiness.py`** (`python
  scripts/workshop-research.py versions` first for the Steam tags): what each declares, never whether it works.
- **Answer what settings the owner plays with using `python scripts/mod-settings.py`** (owner, 8 Nov 2026). **Run it with a
  reported fault before asking the owner which options are on, and never read the Config folder by hand.**

### The owner's mod list and the Workshop

- **Keep `docs/development/owner-mod-list.md` up to date** (owner, 22 Oct 2026): run `python scripts/refresh-mod-list.py` (it
  only reads the game's files) before checking advice or compatibility claims against the list, and whenever the owner mentions
  changing mods; add `--online` now and then to re-read the Vanilla Expanded collection. Its suggestions are written by hand:
  when a refresh shows one taken up or stale, update them from the mods' Workshop pages and label your own reasoning.
- **Read a mod's latest player comments before suggesting it** (owner, 22 Oct 2026: a Workshop description and a recent update
  date don't show unfixed bugs), and say which picks are comment-checked. **Read them with `python scripts/workshop-research.py
  report <mod>`** (names, package IDs or Workshop IDs; its first line says what came from the cache).
- **Answer what a Steam collection holds with `python scripts/workshop-research.py collection <ID or URL>`**, the first check
  of whether another mod already does a thing. Steam's item pages refuse automated fetches, so **never curl a Workshop page**.
  `docs/development/project-direction.md` names the mods that matter to these designs.

## Builds, installation and checks

- **Answer what updating or going back would change with `python scripts/installs.py`** (owner, 18 Nov 2026: a part of
  D'thorga Companion for "updating, reversing changes, making backups", showing what each change gains or loses; the
  Companion's Mods page runs it; `docs/development/archive/mod-installs.md`). So **a changelog entry is what the owner reads before
  updating**: keep its bold opening when rewording it, and put save effects under "Save compatibility". Status also says which
  mods need a build (`python scripts/deploy.py --build-only` builds without installing, fine while the game runs).
- **Builds take the repository's build lock** (kit 1.103.0; the owner's report of 23 Nov 2026: an install failed while another
  session's gate built the same projects): deploy's build and the gate's build lane each wait while the other builds. A build run
  by hand or by an editor is not covered.
- **Answer what code is behind a changelog entry with `python scripts/changes.py`** (owner, 19 Nov 2026: a code viewer in
  D'thorga Companion "to show off all the new and shiny code associated with any particular CHANGELOG item"). Nothing new is
  asked of a changelog; it rests on the shared rule that a change and its entry go in one commit.
- **Answer what happened to our mods over time with `python scripts/history.py`** (owner, 19 Nov 2026: a timeline of "how
  updates were applied, changed, removed", to read a changelog "from a particular update-in-moment"); the Companion's Timeline
  page runs it. **A test that installs, backs up or encodes points `PHOBOS_HISTORY` and `PHOBOS_SETTINGS` into its own folder**
  (`tests/test_deploy.py` does), or it writes into the owner's real log.
- **Answer what is safely copied, and copy what cannot be made again, with `python scripts/safe-copies.py`** (owner, 21 Nov
  2026: "backup functionality for our training sets, models, etc."). What it copies is `config/safe-copies.json`; **a new set
  of art work that cannot be made again gets an entry there in the same change**. The owner's choices:
  - Copies go to K: (`safeCopiesPath`, marked private and local) and the private repository dthorga-safe-copies
    (`safeCopiesRepositoryPath`), pushed after each run.
  - **Anything made from the game's art goes to K: only**; a training counts as ours only when its manifest's hashes prove
    every picture.
  - **RimWorld's Config folder, RimSort's own files and Claude's notes about the owner are personal: K: only too** (owner, 22
    Nov 2026); the notes are the shared tools' own list (`--root external/phobos-modkit`).
  - **The saves: the newest pair of the owner's rotation, autosaves left out, five earlier copies of each on K:** (owner, 22 Nov
    2026); older copies of a save are the one thing it lets go by itself.
  - **The saves, the Config folder and RimSort's files are the game's, so they live in the shared tools' list for RimWorld**
    (kit 1.71.0, the shared rule `rules/safe-copies.md`: `--root external/phobos-modkit --game rimworld`); this repository's
    list keeps its own work.
  - **`run-all` runs every list on the owner's games list**; `art-run.py night` runs it after the last step with `--verify`, and
    the daily run (`safe-copies.py schedule`, set from D'thorga Companion) runs it too. It uses no graphics card, so it may run
    while the owner plays.
  - `let-go` removes a copy the list no longer takes only on the owner's word. **Never delete or prune any other copy without
    the owner's word**, and never touch the saves folder itself: the tool only reads it.
- **Every path a script reads goes through the shared order** (owner, 19 Nov 2026: "a central settings page where everything
  or at least, most, of these sorts of things are managed"): argument, environment, `.local/install-settings.json`, the central
  settings file, default, through `deploy.local_path` (phobos-modkit's `paths.resolve`). **A new setting of a script of ours is
  declared in `config/settings.json`**, so `python scripts/settings.py` and the Companion's Settings page list it.
- **A script the owner may wait on says how far along it is** (owner, 19 Nov 2026: progress bars with status updates): count
  its steps through phobos-modkit's `Progress` (`scripts/deploy.py`'s `Steps`), which writes only when a program asks, so a
  console sees no change. The Companion draws the bar.
- **Answer whether textures need encoding before a launch with `python scripts/textures.py`** (owner, 18 Nov 2026: "it's
  always a wild guess"). `encode --mod` writes `.dds` files into the named mods' folders, **Workshop ones included, by the
  owner's choice**, and refuses while RimWorld runs. **It and deploy then shorten the mip chains Waylith would unpack** (owner's
  choice, 20 Nov 2026: the owner's game runs on Waylith). **New art avoids it with power-of-two canvas heights, or heights with
  many factors of two** (1408 = 11 × 128 keeps six levels).
- Scale checks to the change; test rules and persistence, not static documentation. **Before committing, run `python
  scripts/check-all.py` and chain the commit on its exit code** (`python scripts/check-all.py && git commit ...`): the gate
  builds every project, runs every rule-test project and the Python tests, and checks links, mod layout, text keys, vehicle
  schemas, version copies and changelogs (owner's go-ahead, 8 Nov 2026). Its steps are in `config/gate.json`, found by glob, so
  a new project is never left out. **On the owner's PC, land finished work with one command**, in the background, from the repository's
  top (kit 1.369.0, its `docs/landing.md`; owner's go, 30 Dec 2026): `PYTHONPATH=external/phobos-modkit/python python -m phobos_modkit
  land start --by <your session's name> -F <message file> --lands "D'thorga Framework 0.1022.0" -- <your files>`. It waits in the line,
  joins your files with what `main` holds by then, runs the gate, commits, pushes and brings this checkout forward, so **write no script
  of your own for it**. Two sessions' rows in one test list: `--rows 3885-3894`. When it stops it says why: mend that here, then `land
  resume --by <your session's name>`. How our files join is `config/landing.json`: **a file that is a list many sessions add to gets a
  rule there**. The gate alone goes through `claims run "PC heavy run" --by <your session's name> -- python scripts/check-all.py`. `--only` and `--skip` narrow it while iterating; **never hand-type a loop of builds and
  tests** (one missed four of seven test projects). Read a failed step's full output, whose path the report gives, only when
  its summary is not enough.
- **The gate is kept fast** (the owner's ask of 10 Dec 2026: "Whatever is taking the longest after every commit"; kit 1.226.0). Its
  Python tests run through the kit's `python-tests`, a test file to a process and several at once, so **a test file must pass on
  its own** (`python -m unittest discover -s tests -p test_x.py`); the run lasts as long as the slowest file, so `python -m
  phobos_modkit python-tests --root ../../.. --json` (from `external/phobos-modkit/python`) names the slowest five to speed up
  first. When the reference site step runs, it reads the C# again only if that changed (`docs/development/reference-site.md`, "What the
  gate's step costs").
- **A landing of documents alone runs no build, no C# test and no check of built files** (slice sc-s16, kit 1.386.0; the owner's go of
  31 Dec 2026: "Yes please, create a session for documents-only landings too"). Each of those steps in `config/gate.json` names what it
  reads, and is left out while none of it changed since its last pass: `inputs` (files git keeps), `builtInputs` (DLLs other steps made) and
  `state` (`scripts/gate-state.py`: the .NET SDK, the other mods' DLLs, the installed game and mods). A build also names its `outputs`, so a
  DLL cleaned away, or built since from other code, is built again. **Whatever new a build, a C# test or one of those checks reads goes into
  its list in the same change**: a file left out is a fault the gate passes unseen. `tests/test_gate_inputs.py` holds the lists to the
  project files, the C# tests and the scripts. **A step that reads documents names no inputs**, and always runs. `check-all.py --fresh` runs
  everything, as GitHub does; `--verbose` names each step left out. Each checkout, and the clean copy `land` uses, remembers its own passes.
- **A gate step that opens our built DLLs goes in the stage after the builds** (28 Dec 2026), never beside them: there it met a DLL half
  replaced, and failed at random or passed without having seen it. `tests/test_gate_order.py` holds the steps we have to it, and
  holds `DebugType` in `Directory.Build.props`: set in the targets file, it made every build replace every DLL, changed or not.
- **Our Python is linted for faults by ruff** (the owner's "Yes, write the record and start the Now batch", 13 Dec 2026;
  `docs/development/archive/gate-improvements.md`, item 12): the gate's "python lint" step, with the rules in `ruff.toml`, each one a real
  fault (an undefined name, a test method defined twice, a repeated key), never style. **A finding is fixed, not excused**; a rule
  that flags right code is taken out of `ruff.toml` with the reason beside it, as B023 was. CI installs the same ruff version.
- **The commit guard enforces it** (owner's go-ahead, 18 Nov 2026): `.githooks/pre-commit` refuses a commit whose staged files
  no full, un-narrowed passing gate run saw exactly as staged. **After cloning, run `git config core.hooksPath .githooks`**;
  never pass `--no-verify`. It cannot pass a commit that stages only part of a file: when another session has uncommitted
  changes in a file you need, wait for its commit (or agree with it to commit the file together). **When the commit leaves out
  a file the gate saw, or HEAD moved since, it runs the steps marked `atCommit` again on what is staged** (kit 1.235.0; the doc
  links and the test-evidence keys today): a refusal there means the commit needs a file you have not staged. A check whose answer
  depends on which files exist reads through `phobos_modkit.gate.tree` and gets `"atCommit"` in `config/gate.json`. **A night game
  run's finding holds commits to the mod it names** (the owner's choice of 13 Dec 2026, "Block commits to that mod only"; kit
  1.236.0): fix it in a new version of that mod (the commit raising its version goes through), or accept it in
  `config/game-runs.json`'s `accepted` with its id, the mod and why, in a commit of its own.
- **Every field a saving class of ours holds is saved, or says why not** (the owner's "do all of these changes", 13 Dec 2026;
  gate review item 7): `tests/test_saved_fields.py` fails on a field of a class with ExposeData, PostExposeData or CompExposeData that
  its save never passes by `ref`. **Save it**, or, when it is worked out again after a load, **say so in its comment** ("not saved",
  "a cache", "worked out again") or mark it `[Unsaved]`; `config/saved-fields.json` holds only what the check found when it was
  written, each with why.
- **Every element of our Defs fills a real field, and every class and Def it names exists** (gate review item 8, the owner's
  "Build item 8 in the kit", 13 Dec 2026; kit 1.239.0): the gate's "Def check" step runs the kit's `rimworld-def-check` in the build
  lane, after the builds. **Fix a finding in the Def**; when it is right anyway (a Def another mod makes in code), accept it in
  `config/def-check.json` with why. With the game installed it also checks the game's classes, short class names and every Def a
  field names, through the game's and the tied mods' own files; on CI it checks our own classes only. Answer "is this element
  read?" or "does this Def exist?" with it, from `external/phobos-modkit/python`: `python -m phobos_modkit rimworld-def-check --root
  ../../..`.
- **The gate notes when GitHub's checks are red on `main`** (gate review item 10; kit 1.238.0): its advisory "GitHub checks" step.
  **A note there is for the session that sees it**: look at the failed run's link, and put main right, or tell the session whose
  push broke it, before committing more on top.
- **The projects table and the Harmony patch list in `docs/development/building.md`, and the player guide's table of what each
  mod needs, are generated by `python scripts/doc-tables.py --write`** (kit 1.107.0, the owner's docs rewrite step 3, 23 Nov
  2026), from the project files, the C# source and the mods' About.xml and LoadFolders.xml, as `config/doc-tables.json` says.
  **Run it after changing a project file, a Harmony patch or a mod's About.xml or LoadFolders.xml**, and commit the docs with the
  change: the gate's "doc tables" step fails while one is out of date. Never edit a table by hand; answer "which methods does
  this project patch?" from the list before grepping the source. Another author's mod named only by package ID gets its name
  in the config's `names`. **Every mod's settings are generated into `docs/development/settings-reference.md`** (kit 1.108.0): label, what it
  does, default, page and section, read from the settings classes, the window's drawing code and the English Keyed files. **Run it
  after adding, removing or relabelling a setting**; a fix to a label or tooltip goes in the Keyed file. The READMEs' settings
  tables for players stay hand-written (agent choice of 23 Nov 2026, owner to revise: the generated text is not yet plain enough
  for a player's page). **The modding reference's game version is generated too** (kit 1.189.0, the owner, 6 Dec 2026: "updated
  alongside our own version numbers"): the build and expansions installed on the owner's PC, in a table marked advisory, so after a
  game update the gate's "game version in the docs" step notes it, never failing, until `doc-tables.py --write` is run and committed.
  **They are held to the window, though** (kit 1.181.0, the owner's request of 5 Dec 2026): each mod's
  settings table in `config/doc-tables.json` names its README in `listedIn`, and the gate fails while the README has no row
  naming a setting the window shows, by the window's label. **A new or relabelled setting gets its README row in the same
  commit**, worded as the window words it. A new mod with settings gets its own `listedIn`.
- **The fact columns of the player guide's hand-written tables are filled from the Defs** (kit 1.183.0's `fact-cells`, the owner's
  "Go, implement all of it" of 5 Dec 2026, and "Script the rest of the hand-written tables too" of 6 Dec, kit 1.184.0): costs,
  power, research, ingredients, work, weights, sizes, ranges and settings' defaults in 39 tables, each named in
  `config/doc-tables.json` with the columns, or single cells of a "Fact | Figure" table, it fills. The table sits between `<!-- generated: table NAME -->` and
  `<!-- end generated -->`, and the rest of it (its rows, its grouping, its other columns) stays hand-written. **Run
  `python scripts/doc-tables.py --write` after changing a Def's cost, power, research, recipe or a setting's default**, and commit
  the guide with it: the gate fails while a filled cell is out of date. **Never type a fact into a filled cell**; a note of your own
  goes after `"; "` in it, and is kept. **A new row is matched by its first column's words to a Def's label**; where they differ,
  give it in the table's `rows`, or `skip` it with the reason in the commit. A thing from vanilla or another mod with no label in
  our files gets its name, with its plural, in `config/doc-names.json`. An upgrade tree's node is read as a thing of type `UpgradeNode`.
  A table whose facts are not in any Def (C# constants, figures worked out from several, prose) stays wholly hand-written; the kit's
  `docs/doc-tables.md` says how the options work.
- **Every grant, figure, mount, carried store and upgrade-node key our fittings, tunes and upgrade trees declare must be read by
  something** (the owner's choice of 27 Nov 2026, after the fittings audit: "yes, as a gate check"): the gate's "declared effects" step,
  phobos-modkit's `effects check`, by this repository's `config/effects.json`. **A new fitting or node that fails it is finished, not
  excused**: add what reads it, or, only where the name is a deliberate marker, an `accepted` entry with why. A new kind of reader (a
  Def field naming a grant or a figure) goes in the table's `readers`. Run `effects list` for the whole picture.
- **Every text a player reads can be checked** (the owner, 4 Dec 2026: "translatable strings are verified for their accuracy, notability,
  etc."; kit 1.178.0, `external/phobos-modkit/docs/words.md`): from `external/phobos-modkit/python`, `python -m phobos_modkit words list
  --root ../../..` gives the texts most worth a look, `show --id` one with the code beside it, and `judge` keeps an answer. **After adding
  or changing texts, run `words list --in mods/<Mod> --finding nobody-asks --finding names-nothing --finding avoided`** and put right what is
  ours. Judge only what you read against its code, by your session's name; `--by owner` is for the owner's own answer. A name of the
  game's, and words our texts avoid, go in `config/words.json`. **The gate's "words" step fails** (kit 1.234.0, gate review item 6) on a
  text with words to avoid, one nothing asks for, or a word twice in a row ("in in"): put it right, or, when it is right anyway, add it
  to `config/words.json`'s `accept` with its id, the finding and why.
- **Every mod of ours has one fixed ID, in `config/products.json`** (the owner's choice of 5 Dec 2026, "Yes, a fixed ID each"; kit 1.177.0,
  `external/phobos-modkit/docs/products.md`), with its folder, package ID, changelog and every name it has had. **A new mod gets an entry
  in the commit that starts it**, with how the test list writes it before a version in `inRows`; a renamed one gets its new name first in
  `names`; a merged one stays, with `mergedInto`. An ID never changes and is never shown to a player. The gate's "products" step checks it,
  and `products which WORDS` says which mod any old name, folder or package ID is.
- **A test row's number is used once**: the Python tests refuse a second row of the same number, and a row the evidence map names twice,
  since four numbers once stood for two tests each (found 5 Dec 2026). Claim new numbers before writing rows.
- **`python scripts/check-targets.py` checks what the compiler cannot** (owner, 9 Nov 2026; part of the gate): it says the
  Harmony and by-name targets still exist, never that the code still behaves. **Write a by-name tie-in so it can be read** (17
  Nov 2026, after the Mongoose crash fix had to be checked by hand): the full `"Namespace.Type:Member"` or a fixed type name
  (`OptionalMods.TypeNamed`, `TypeByName`, a string constant) in the `TargetMethod` or lookup itself, never a name put together
  from a parameter; its "worked out at run time" table lists what it still cannot read.
- **Tests leave nothing behind.** A test that makes a git repository sets `core.fsmonitor false` in it and deletes it with
  read-only handling (git's object files are read-only; `ignore_errors=True` hides the failure).
- **`python scripts/cleanup.py` lists what the tools, builds and tests left behind, with sizes and why** (owner, 11 Nov 2026:
  phobos-modkit's `cleanup`); **the owner runs `--apply`**. **Something new that a script or test of ours leaves behind gets a
  rule in `config/cleanup.json`** in the same change, never a one-off deletion.
- **The shared tools come from the pinned phobos-modkit submodule** (`external/phobos-modkit`, owner's request of 7 Nov 2026 for
  a shared repository): **after cloning, or in a new worktree, run `git submodule update --init`** before the scripts or tests.
  A fix to a shared tool goes to phobos-modkit first, under its own AGENTS.md; then move the pin here with `git -C
  external/phobos-modkit checkout <tag>` and a commit. **Never edit the submodule in place.**

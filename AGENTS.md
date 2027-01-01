# Phobos RimWorld contributor instructions

These are the standing rules for work in this repository: owner directions still in force, stated once
and in their current form. What each version delivered lives in the owning mod's
`mods/<Mod>/CHANGELOG.md`; designs, research and records live in `docs/development/`, a folder for each subject (indexed in
`docs/development/README.md`). The project started on 18 October 2026 from the owner's radio framework
design (`docs/development/radio/radio-framework-design.md`); its conventions follow Phobos Ostranauts
(`phobos-dthorga/phobos-ostranauts`), adapted to RimWorld. Keep this file to rules: when a direction is
delivered, record the delivery in the changelog or design record, and add or amend only the rule here.

**This file holds what every session needs** (owner, 21 Nov 2026: "keep a slimmed-down AGENTS at the root"). The rest lives
beside its work, in the files the next section names; a session reads the one for its work before starting it.

## Rules shared by every game

**The owner's rules for every game, mod and tool repository live once, in phobos-modkit's `rules/` folder** (owner, 19 Nov 2026: "a
central point from which global rules for all mods can be read and modified"). **Read
`external/phobos-modkit/rules/every-session.md` at the start of every session**; `CLAUDE.md` imports it. (On GitHub the folder is a
pointer to the other repository: [read the rules there](https://github.com/phobos-dthorga/phobos-modkit/blob/main/rules/every-session.md).)
This file adds what is particular to RimWorld and this repository.

- **A rule that would hold in another game's repository too does not go in this file**: it goes to phobos-modkit's `rules/`, on the
  owner's word, under that repository's rules (`external/phobos-modkit/rules/README.md` says how), and the pin then moves here.
  Where this repository must differ from a shared rule, say so beside the rule here, with the owner's reason.
- **A rule here that the shared rules now state is dropped from this file** in the commit that moves the pin, so it is never
  stated twice. The twelve rules every repository repeated moved there on 23 Nov 2026 (kit 1.105.0), and this file dropped its copies.
- `python scripts/check-all.py` checks this repository still reads them (its "shared rules" step).

## Rules kept beside their work

Seven sets of rules live in the folders they govern, so a session loads them only when it works there (owner's go-ahead,
18 Nov 2026, to cut what every session reads; four more on 21 Nov 2026). **Read the file before that work, even if no file in
its folder is open yet**: running a script does not load them.

- **Tools, scripts, tests, installs and commits**: [`scripts/AGENTS.md`](scripts/AGENTS.md). Before answering a question with
  a tool, writing a script or a test, installing, or committing.
- **C# and how a mod works**: [`src/AGENTS.md`](src/AGENTS.md). Before writing C# or designing how a mod behaves.
- **A mod's shipped files**: [`mods/AGENTS.md`](mods/AGENTS.md). Before editing a mod's Defs, language files, About,
  changelog or README.
- **Guides and records**: [`docs/AGENTS.md`](docs/AGENTS.md). Before writing a guide, a design record or a research note.
- **Art and sound**: [`assets/AGENTS.md`](assets/AGENTS.md). Before generating, picking, cutting, exporting, recording or
  shipping any picture or sound, and before touching a texture or a paint mask.
- **Vehicles and submarines**: [`src/PhobosFramework.Vehicles/AGENTS.md`](src/PhobosFramework.Vehicles/AGENTS.md). Before
  designing or changing any vehicle, upgrade tree, accessory, part or submarine mechanic, in XML or C#.
- **Radio framework**: [`src/PhobosRadio/AGENTS.md`](src/PhobosRadio/AGENTS.md): performance first, its phases and its physics rules.
- **The radio framework is open again** (owner, 23 Nov 2026: "Reopen the radio"), after its time on the back burner from 9 Nov 2026.
  **Performance is its first concern** (the owner, the same day): read its rules above before any radio work.
- **The strategic submarine is open for building, toward feature-complete** (owner, 16 Dec 2026: "I really wish to get my
  Typhoon-like submarine mod as feature-complete as soon as possible"), lifting the back burner of 20 Nov 2026 for her: later slices
  no longer wait for a separate go, and each part's open questions still become cards in `config/decisions.json`. The Seabed Crawler
  stays out of view until the owner says otherwise. The detail is in the vehicles' rules.

## Working with the owner

- Aim for maximum creative freedom (owner, carried over from Phobos Ostranauts): risks such as a mod becoming
  unsafe to remove from a save are engineering problems to report honestly and explore, never a reason
  to drop, defer or shrink a design.
- Candidly recommend simplifying, setting aside or changing direction when gameplay value, engine limits
  or maintenance cost make further work unconvincing. Never continue merely because effort was spent.
- Distinguish observed game behaviour from proposed designs and unconfirmed assumptions, and never claim compatibility nobody has confirmed
  (the shared rules: only the owner's word makes a thing tested or passed).
- **The owner runs gameplay tests.** Read the owner's `Player.log` before assuming a reported fault is the owner's error.
- **Ordinary causes before a bug hunt** (owner, 21 Nov 2026: the HEMTT nobody loaded "proceeded ahead, it was just there being too
  much work"). When colonists or vehicles are reported not doing something, first rule out a busy colony, work priorities, allowed
  areas, and forbidden or reserved things, and ask whether it got done later, before reading code for a fault.
- **New local data goes on K:, never the repository's drive** (owner, 19 Nov 2026): caches, clones and staging take their folder
  from a key in `.local/install-settings.json`. **Never delete anything to free space without first telling the owner** what
  is short and what their choices are.
- **Ask the owner before anything attaches to their running game, and to save first**: a recording, a stack or heap snapshot,
  a memory watch, a look inside. **Look before guessing** (owner, 21 Nov 2026): when a fault is about what the running game
  holds and no save or log shows it, ask for a snapshot while it is happening, before reasoning from code alone.
- **Tell the owner whenever a setting of ours is added, removed or given a new default** (owner, 10 Nov 2026: "so I can take a look at
  them or modify them as needed"), in the reply that delivers the change: the mod, the setting's label as the settings window shows it,
  what it does, its default and where to find it. `python scripts/mod-settings.py changes --since REV` lists every such change since a
  commit; run it against the commit a piece of work started from before reporting it done.
- **Tools before LLM reading, even when the tool needs work first** (owner, 7 November 2026): when a tool we have can answer
  it, use the tool; when it could after a fix or a feature, make that change first. The table below says which tool
  answers which question; `scripts/AGENTS.md` says how to use each.
- The owner plays **RimWorld 1.7** with all five DLCs and a large mod list (about 360 mods, RimSort, Combat Extended), on a
  high-end PC: treat measured performance as a best case for players. Read a mod's latest player comments before
  suggesting it.
- The owner is a licensed amateur radio operator and an applied chemist. Radio and chemistry realism
  matter; still label every approximation, authored value and gameplay simplification as such.

### Which tool answers which question

Use the tool before reading raw files; how to use each is in [`scripts/AGENTS.md`](scripts/AGENTS.md).

| The question | The tool |
| --- | --- |
| Which of the owner's answers wait to be acted on, by the record that asked (the session-start hook runs it; any session acts on them) | `python -m phobos_modkit decisions brief --root ../../..` (from `external/phobos-modkit/python`); `decisions list` for the answers |
| Whose an uncommitted change in this checkout is, which worktrees are behind, and who has or waits for the PC's one heavy run | `python -m phobos_modkit claims files --root ../../..` (same folder); `claims list` |
| Every session on this PC, what each is doing and holds, and who goes next | `python -m phobos_modkit sessions show` (same folder); `away show` says whether the owner is away and what was turned back; `sessions notices` what is worth saying once (a question the owner never answered, a landing stopped twice, a session grown long); `sessions family` which session came from which |
| How to get finished work onto `main` from here, whoever else has work in this checkout | `python -m phobos_modkit land start --by SESSION ...` (same folder): `scripts/AGENTS.md`; `land look` first shows what would go |
| Which screen notes the owner left on RimWorld's pages in D'thorga Companion (the session-start hook runs it; raise each with the owner before other work) | `python -m phobos_modkit screen-notes brief --root ../../..` (same folder); `screen-notes show ID`, then `resolve ID --how ...` once dealt with |
| How far along each design project is, slice by slice, and what each slice waits on (a go, another slice, art); whether a list in `config/designs/` reads and kept every ID | `python -m phobos_modkit design-progress list --root ../../..` (same folder), `brief`, `check`; the queue of saved handoffs, `queue-brief` and `queue-take ID --by NAME` (only when the owner says to take one). **A slice's list changes in the commit that builds it** (claim its file first), and the version's changelog names it as `slice ID` in its opening paragraph, never an item: the gate's "design progress" step holds the two together (`external/phobos-modkit/docs/design-progress.md`) |
| What the test list waits for, which rows are accepted (by proof, or seen often) and which a fault took back; the owner's verdicts; the short list for a session's end; a row's claims and their fingerprints | `python scripts/test-pass.py report`; `apply --verdict ... --apply`; `brief --since REV` or `--taken-back`; `claims --rows ID` |
| Anything in a save | `python scripts/query-save.py` |
| Whether a save, or the running game, holds a state our rules say it never should | `python scripts/query-save.py checks`; `python scripts/perf.py look-check` (ask first) |
| Whether a closed room or a resting place lost, doubled or gained anything, followed save by save; whether a round trip came back exactly | `python scripts/query-save.py places --history PATTERN` (where each place is saved: `config/place-trips.json`); `python -m phobos_modkit place-trips compare` or `runs` (from `external/phobos-modkit/python`) |
| A fault in the log | `python scripts/triage-log.py` |
| The game closed by itself | `python scripts/crash-dump.py` |
| Which mod defines or patches a Def, and the Def as patched | `python scripts/query-defs.py` |
| Which machines would make radio noise, and by which layer | `python scripts/machine-noise.py` |
| How noisy the owner's colony is, by category and by type, and what each antenna and telescope hears | `python scripts/machine-noise.py colony` (`--save NAME`, `--against OLDER`) |
| Which joint research field each project in the owner's game falls in, why, and how well the sorting does | `python scripts/joint-fields.py` (`explain NAME`, `--set`) |
| Which goods family each tradeable good falls in, why, what is left over, and what each family is made from | `python scripts/goods-report.py` (`--family NAME`, `--left 0`) |
| The game's or another mod's code | `python scripts/query-code.py` |
| Another author's public source, licence and where to report a fault | `docs/development/third-party-sources.md` first; `python scripts/source-repos.py` to look again |
| What an update of the game or a tied mod changed | `python scripts/assembly-archive.py compare` |
| Whether an update touched what we patch | `python scripts/upstream.py` |
| After an update, everything at once | `python scripts/update-check.py` |
| Which mods patch a method | `python scripts/query-patches.py` |
| What each vehicle's systems and parts are bound to, what looks wrong, and what falls below the vehicle standard | `python scripts/vehicle-bindings.py` |
| How many buttons our code puts on the command bar, by kind, and the most each host can show; the switches each loadout declares: worst case from our code. A true count of the running game's bar | `python scripts/gizmo-count.py` (`list --over 15`, `host NAME`, `loads --vehicle DEF`; `game` reads the last count, after dev mode's "Command bar: count buttons") |
| Whether a fitting, tune or upgrade node promises something nothing reads | `python -m phobos_modkit effects list --root ../../..` (from `external/phobos-modkit/python`; the gate's "declared effects") |
| Where each figure of a substance came from (measured, estimated or authored), whether an estimated one still comes out as written, and figures for a molecule nobody has measured, by two methods beside any published value. **Run `estimate` before writing an invented substance's figures; never type an estimate by hand** | `python -m phobos_modkit substance-estimate list --root ../../..`, `check` (the gate's "substances"), `estimate --smiles ... --game rimworld` (from `external/phobos-modkit/python`; the table is `config/substances.json`) |
| Which of our goods a trader can sell, and who the table says should (every new item needs a row in `config/trade-stock.json`) | `python -m phobos_modkit trade-stock list --root ../../..` (from `external/phobos-modkit/python`; the gate's "trade stock") |
| How deeply each fitting, tune and upgrade node is modelled, and which are not judged yet | `python -m phobos_modkit effects depth --root ../../..` (same folder; the table is `config/fitting-depth.json`) |
| Time, a frozen game, memory, what is inside the running game | `python scripts/perf.py` (ask first) |
| Which code and mods lead to a slow method; who waits on a lock; our mods' cost across recordings | `python scripts/perf.py callers`, its report's lock waits, `trend` |
| Where our own code could cost less, with its file and line | `python scripts/perf.py savings` |
| What each kind of our machines (and the vehicles' looks) costs a tick and for one, from any recording made with Framework 0.898.0 or newer | `python scripts/perf.py sections` (`--budget 0.05`) |
| The same from the game's own dev-mode timing; nothing attaches to the game | `python -m phobos_modkit timing read --game-log rimworld` (from `external/phobos-modkit/python`; `--budget 0.05`, `--all`), after the owner's debug-menu click "Machines: timing report" with dev mode on |
| A timing capture the game kept (dev mode's "Machines: start a timing capture"), and two of them against each other: fewer calls, or cheaper ones | `python scripts/timing-captures.py` (`read`, `compare`) |
| How long the game takes to start | `python scripts/startup-impact.py` |
| What the living economy's figures would have made of a save's whole past, and what a changed figure would | `python scripts/economy-replay.py` (`--set`, `--sweep`) |
| What the sea would have done to coasters near home over a save's past (held in port, turned back, caught out), and what a changed look or limit would | `python scripts/sea-replay.py` (`totals --set`, `--sweep`, `--region`) |
| What a save's World War would do fought again from its start, fronts by distance or by land, and each pair's border tension both ways; where the land nobody holds lies (gaps inside a faction, between two, wild) | `python scripts/war-replay.py` (`totals`, `tension`, `land`, `--set`, `--sweep`) |
| How far each work built in stages is (a hull, a power place, a radar site), what it waits for, and what wears and is due a refit | `python scripts/query-save.py works` (where each is saved: `config/works.json`) |
| What a work built in stages costs down to raw goods, its days at the site and at each bench, and the slowest bench. **Run it before and after changing a stage, a part or a bench** | `python -m phobos_modkit bills tree --root ../../.. --work NAME` (from `external/phobos-modkit/python`; `bills list` names them) |
| What waits for something to come true in a save (letters that come to something later), and any list our mods keep there | `python scripts/query-save.py lists`, `lists waits` (where each is saved: `config/save-lists.json`; a new list is an entry there) |
| Which plans of attack are afoot in a save, each one's stages, and what each side knows of the other | `python scripts/query-save.py plans` |
| What factions' plans of attack would have made of a save's past raids (how many a plan would have become, the warning a gathering gives, plans ripe in vain), and what a changed plan figure would; whether the save's own plans kept to the rule | `python scripts/attack-replay.py` (`totals --set`, `--sweep`) |
| Which mods are ready for a game version | `python scripts/version-readiness.py` |
| The settings the owner plays with | `python scripts/mod-settings.py` |
| The modders' reference site; types with no summary | `python scripts/reference-site.py` |
| The owner's mod list | `python scripts/refresh-mod-list.py` |
| Which mods are new, switched or updated since the last review, and whether each is safe | `python scripts/mod-review.py` |
| A mod's Workshop page, comments, a collection | `python scripts/workshop-research.py` |
| A mod's version, everywhere it is written | `python scripts/release.py constants` |
| A mod's Workshop page, change notes and upload state | `python scripts/workshop.py` (`status`, `show`, `notes`) |
| What a mod's in-game news and setup card will say; which uploads each news page covers | `python scripts/workshop.py welcome <Mod>`; `uploads` |
| A mod's Workshop page pictures, drawn from its `workshop/<Mod>/cards.json`; which pictures are out of date, blank tiles, versions since drawing | `python -m phobos_modkit workshop-cards draw --root ../../.. --list LIST` (`--out` to look first); `workshop-cards check --root ../../..` (from `external/phobos-modkit/python`) |
| What updating or going back would change | `python scripts/installs.py` |
| The code behind a changelog entry | `python scripts/changes.py` |
| What happened to our mods over time | `python scripts/history.py` |
| What a design's pictures would hold in graphics memory, before any is drawn or paid for, and the canvas each should have. **Every design states its picture budget with the line it prints** (HM77) | `python -m phobos_modkit picture-budget --file PLAN.json --game rimworld` (from `external/phobos-modkit/python`; the plan is a JSON list: `external/phobos-modkit/docs/picture-budget.md`) |
| Whether textures need encoding | `python scripts/textures.py` |
| What of ours has no sound or borrows one, which sounds are made and not put in, and why a thing is silent on purpose | `python scripts/sound-audit.py` (`list --state silent`, `waiting`, `screens`) |
| What a window or tab of ours looks like, drawn in seconds with the game closed; words with no room, or over other words or a button (**look before committing a change to a screen**; add a scene in `tools/Previews/` for a new one). A drawing is never proof of the game | `python -m phobos_modkit screen-preview draw --root ../../..` (from `external/phobos-modkit/python`; `--scene NAME`, `list`; the list of files is `config/screen-previews.json`) |
| Whether the game starts cleanly with our mods (GR1's start-up check); pictures of our screens on a copy of the owner's save, against the accepted ones (GR3: `standard`, `take --kind screens`, `screens`, `accept`, `flag`, `publish`); the largest picture the game takes, and what each size holds in the card's memory (`pictures`) | `python scripts/game-runs.py` |
| What is safely copied; copying trainings and models | `python scripts/safe-copies.py` |
| Harmony targets and by-name lookups | `python scripts/check-targets.py` |
| What the in-game D'thorga Guide holds: its pages, which things each page's covers lines open it at, and whether every page reads cleanly | `python -m phobos_modkit guide list --root ../../..`, `guide show PAGE`, `guide check` (from `external/phobos-modkit/python`; the gate's "in-game guide"). **`guide coverage`** names every thing with no page (a gate step too: a new building, item or window needs a covers line); `guide stale` lists pages whose code changed after them. **A page's covers lines sit at its foot**: `docs/development/screens-and-first-steps/in-game-guide.md` |
| Whether every element of our Defs fills a real field, and every class and Def it names exists | `python -m phobos_modkit rimworld-def-check --root ../../..` (from `external/phobos-modkit/python`; the gate's "Def check") |
| Which mods use each folder and file of the Framework's core, where each belongs, and whether new code went to the right mod (**new code starts in the mod it is for**: the shared rule `external/phobos-modkit/rules/libraries.md`, and `src/AGENTS.md`) | `python scripts/framework-homes.py` (`list`, `folder NAME`, `rules`; `defs --part "vehicle part"` with the part's own Defs read; `check` is the gate's "framework homes") |
| Whether a rule we keep in one place has a new copy | `python -m phobos_modkit code guards --root ../../..` (from `external/phobos-modkit/python`; the gate's "code guards") |
| Whether a text players read is true, worth saying and plain; what looks wrong in them | `python -m phobos_modkit words list --root ../../..` (same folder; a report, never a gate failure). **With the files you changed**, `--shown-by src/Thing.cs`: `external/phobos-modkit/rules/words.md` |
| Which blocks of our code repeat, and which copies have drifted apart | `python -m phobos_modkit code repeats --root ../../..` (same folder; a report, never a gate failure) |
| Which of our patches wait on another mod gaining a feature, and whether an update brought it | `python -m phobos_modkit patch-watch list --root ../../..` (same folder; the list is `config/patch-watch.json`: a patch that exists only because another mod can't say it in data gets a watch) |
| What a mod of ours is called anywhere (folder, package ID, old names), and which version is installed | `python -m phobos_modkit products list --root ../../..`, `products installed` (same folder; the gate's "products") |
| Which reader pages (the guide, the modder pages, the READMEs) have least room left in their word budget, and whether one is over | `python -m phobos_modkit doc-budget list --root ../../..` (same folder; the gate's "doc budget": `docs/AGENTS.md`) |
| Where a design record is now, by its name or any older path (code comments and changelogs keep the old ones) | `python scripts/check-doc-index.py find NAME` |
| The generated tables in our docs (projects, Harmony patches, mod needs, settings, the player guide's fact columns) | `python scripts/doc-tables.py` (`--write`) |

## Git and publication boundaries

- **The repository is public, and its mods are for public release** on the Steam Workshop (owner,
  18 October 2026). Never change the repository's visibility.
- External contributors use forks (`CONTRIBUTING.md`).
- **Work in the owner's own checkout of this repository, the base checkout, wherever possible** (owner, 14 Dec 2026: "I like to
  keep track of the changes as they happen and when it's all over the place, it becomes really hard. I know there can be situations
  where another, extraneous, repository can be called for but just try and stick to that one where you can before you do the commit
  and then push"). Edit, commit and push from it, not from a worktree (`.claude/worktrees` or one on another drive) or a second
  clone. Take one of those only when the work truly needs it, and tell the owner when you do and why.
- **Steam Workshop: agents never run a real upload, handle credentials, subscribe, announce or change an item's visibility.**
  The rest is in `mods/AGENTS.md`.
- Besides what the shared rules never commit, never commit extracted game textures or sounds. Resolve game paths from local settings
  (`.local/`) or arguments. Game-derived research material and the owner's handoff originals stay in the
  ignored `.local/`. Synthetic fixtures only in tests.
- Agents never execute other authors' mod assemblies or scripts outside the game. Read their XML, About
  files and published source; decompiling for research is fine, but the output stays in `.local/`, or in the
  folder outside every repository that the `decompiledPath` setting names, and is summarised in our own words, never committed.

## RimWorld engineering

- **Leaking and burning need no setting of their own here** (owner, 16 Dec 2026, of the tank farm: "Leak and burn, no need for a
  setting ^ ^ This is a given in the game", and "things leaking and burning are an exception in the game"). This differs from the
  shared rule that a high-risk behaviour has its own setting, off by default (`external/phobos-modkit/rules/designs.md`): in
  RimWorld, fuel that leaks and burns is part of the game, as a chemfuel stockpile burns. Other risks still follow the shared rule.
- **Another author's bug is theirs to fix** (owner, 8 Nov 2026). Patch an active project only when its errors are rather extreme in
  nature (a storm that kills the log, lost colony data); otherwise leave it to the author and, where possible, draft a report for the
  owner to post. **How a report is handled is a shared rule**, `external/phobos-modkit/rules/reports.md` (owner, 22 Nov 2026), read
  before drafting one. **If the project is abandoned, this reverses**: patch it. Judge that with
  `python scripts/workshop-research.py report <mod>` (update date, the uploader's last reply) and say what it showed.
- **RimWorld 1.7 only** (owner, 8 November 2026): never fix a 1.6-only failure. The detail is in `src/AGENTS.md`.

## Builds, installation and checks

- **The owner builds and installs every mod in D'thorga Companion** (the shared rule). Only when they ask an agent for an install:
  `scripts/deploy.py` and nothing else, with RimWorld closed. `python scripts/deploy.py --build --apply --all` builds every project
  and installs every mod; name mods instead of `--all` for one. The Companion runs the same script, which also encodes our textures
  to DDS with RimSort's todds, so RimSort's texture step is not needed for our mods. Never edit `ModsConfig.xml` or the owner's RimSort
  lists unless the owner asks, and back them up first.
- **This repository's gate is `python scripts/check-all.py`** (the shared rule: chain the commit on it, `python
  scripts/check-all.py && git commit ...`). **The commit guard enforces it**: after cloning, run `git config core.hooksPath
  .githooks`; never pass `--no-verify`. The detail is in `scripts/AGENTS.md`.
- **The shared tools come from the pinned phobos-modkit submodule** (`external/phobos-modkit`): after cloning, or in a new
  worktree, run `git submodule update --init`. A fix to a shared tool goes to phobos-modkit first; never edit the submodule
  in place.

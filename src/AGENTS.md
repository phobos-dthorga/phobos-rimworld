# C# and how a mod works

The engineering rules for every mod's code and design: shared code, Harmony, tie-ins, saves, performance, text in code, logging
and seen-in-play notes. A session reads it before writing C# or designing how a mod behaves; the vehicles and radio keep their own
rules beside their folders as well. **How the code is built** (layers, ticks, tie-ins, saves and removal):
[`docs/development/architecture.md`](../docs/development/architecture.md).

Split from the root `AGENTS.md` on 21 Nov 2026 (the owner's yes: "keep a slimmed-down AGENTS at the root"), every rule moved word
for word; the root's rules apply here too.

## Working with the owner

- **A feature with a test row notes itself when seen working** (owner, 17 Nov 2026: passes seen in play rarely reached the test list):
  a `Seen.Note("area.what", thing, detail)` where the behaviour happens (D'thorga Framework's `SeenInPlay`, behind its setting, off by
  default), and the key against its row in `config/test-evidence.json`, in the same change; `tests/test_test_evidence.py` holds the two
  together. A note says the code ran without an error, never that the result looked right: **a row it flags is "seen working, awaiting
  the owner's word"** until the owner passes or fails it (D'thorga Companion's Tests page), or test-pass accepts it, which is never a pass. **Answer what the test list is waiting for
  with `python scripts/test-pass.py report`**, and write the owner's verdicts and new sightings into it with `apply --apply` (phobos-modkit's
  test-pass; a preview without the flag), never by hand-copying them. **A verdict the owner gives in conversation** goes in the same way:
  `apply --verdict "ROW:WORD:NOTE" --apply`, WORD `passed`, `partial` (part of the row, the note saying which), `failed` or `taken-back` (never accept it without them).
- **A new test row comes with its claims, in the same commit** (owner's go, 23 Dec 2026; `docs/development/tools-and-code/accepting-tests.md`, TA1 and TA8):
  from the number `claimsFrom` names in `config/test-evidence.json`, every thing "what passes" says is a part of its own, with how it is settled:
  `{"proof": "figure" | "result" | "saved" | "absence", "evidence": [...]}`, `{"proof": "clean"}` for "no red error", or `{"owner": "look" | "sound" | "words" |
  "feel"}` for what only the owner can judge. `python scripts/test-pass.py claims --rows ID` prints the `claims` fingerprint; `read` names your
  session. **Never write your own row's `checked`**: another session reads the row and the code afresh, and signs it.
- **A figure that must hold every time goes under `must`**, and `expect` only picks which notes count. **Where the code can tell that it went
  wrong, use `Seen.Result("key", held, thing, ...)` behind `Seen.WantsResult("key", held, thing)`** (Framework 0.877.0): a result that did not
  hold is written even after a good one, and takes the row back. Read the figure back from the game, never the number just set. It works out
  `held` at every event, so it suits what happens now and then, not every tick. **A row a fault took back is a session's work**: find the
  cause; only a newer version proves it again.
- **A note carries what makes it evidence** (owner, 18 Nov 2026: `docs/development/archive/test-automation.md`): pass the thing it was seen on,
  the case (`variant`) where one feature has several (a stage, a warning level), and its figures (`values`) where the row expects an amount.
  **A note that builds its text or key at the call sits behind `Seen.Wants("key", thing)`** (or `Seen.On` for a built key), so it costs
  nothing with the setting off and only its first sighting with it on; `tests/test_seen_note_cost.py` refuses one that does not. In `config/test-evidence.json` split a row of several claims into `parts`, narrow a generic note with a `detail`
  wildcard or a case (a note puts its thing's name first, so ask for `*: WORDS`, never the bare Def name), give `expect` figures where a hollow note could pass for a real one, and add an `order` rule where the design promises
  one thing before another (a warning before a refusal). A note with nothing narrowing it stands for one row unless `shared` says why. The
  report's "figures off", "out of order" and "seen only before the row last changed" sections are faults to look into, never passes.

## Player language and localisation

- Every gizmo, command and dialog says what it did, and every refusal says why (a disabled gizmo carries
  its reason); never ship a silent success or a silent refusal. **Every new button gets its own icon in the same change**, or
  reuses a game or required-mod icon confirmed to exist; a lookup that can fail falls back to a visible icon of ours, never the
  game's red X (owner, 7 Nov 2026). A building's inspect text names the one
  thing it waits for.
- Player text is never hard-coded in C#: what code shows lives in `Languages/English/Keyed`, and a Def's labels and descriptions stay
  in its XML in English, as the game's own do, for translators to override with `DefInjected`. Stable keys prefixed `Phobos`, complete
  messages with named placeholders (`scripts/check-mod-layout.py` refuses numbered ones, a key translated in C# with no English
  entry, and a `{NAME}` a fully named call does not supply). Translate a key by its literal name (`"PhobosX_Y".Translate(...)`) so the
  check can read it; a key chosen at run time goes unchecked. A figure in a message comes from the rule or
  Def that owns it, as a placeholder, never as fixed text; never translate defNames, saved keys or
  settings keys, and never drive gameplay from translated text.

## Identifiers and branding

- Prefix new defNames, C# namespaces, translation keys and saved (Scribe) keys with `Phobos`, and keep
  them stable once saves can hold them. Renaming is presentation only: labels change, identities don't.
- **Promises to other modders** (owner, 28 Nov 2026, the Stability page `docs/modding/stability.md`): **a setting's name as XML reads it
  is stable like a saved key**, and a retired one keeps one fixed answer rather than becoming a config error ("off", or "on" where what it
  switched is now always on: `VehicleSystemsMod.RetiredFlags`, since Framework 0.977.0); **before the first public
  release a defName, class or saved key may still be renamed, only with a save conversion and a "For modders" changelog line**, frozen
  from release on; **anything marked obsolete stays until the next version that raises the first number**, which removes them all at once
  and lists them in its changelog.

## RimWorld engineering

- **Shared code lives once.** A service two of our mods use goes in the shared library mod, in the change that adds
  the second use ("A mod's own code lives in that mod", below); policy, balance, art and content stay in the content mod. One provider per Def or service, no circular dependencies. Other authors must be able
  to use a framework without our content mods. Name meaningful constants; derive displayed figures from
  the authoritative rule; extract duplication when you meet it, not later.
- **Code kept in one place is held by a code guard**: the shared rule, `external/phobos-modkit/rules/one-place.md` (moved there on the
  owner's card of 1 Dec 2026, "Yes, every repository"). This repository's guards are `config/code-guards.json`; its first record is
  `docs/development/archive/code-tidy-2026-12-01.md`.
- **A mod's own code lives in that mod; the Framework's core takes only what two of our mods use today**: the shared rule,
  `external/phobos-modkit/rules/libraries.md` (owner, 28 Dec 2026, for this repository; moved there the same day on the owner's
  card, "Yes, every repository"). **Read it before writing a mod's code.** What is RimWorld's own:
  - **The shared library here is the Framework's core** (`src/PhobosFramework`, `mods/PhobosFramework`'s root folders). The rule
    **replaces the one of 8 November 2026** ("Generic functions go to the Framework core ... When in doubt, put it in the core").
  - **Where a mod's code goes**: its rules in that mod's own `Rules/`, its comps, components, patches, windows and Defs in that
    mod's own folders.
  - **Mods that need another, here**: what only D'thorga Industry and Signals and Society use is Signals and Society's, and what
    only D'thorga Farming and the vehicle part use is the vehicle part's.
  - **What every player pays for, here**: a game, world or map component (the game makes one for every game, world or map), a
    start-up class, or a Harmony patch new to the core is listed under `shared` in `config/framework-homes.json`, saying why
    every mod needs it and what it costs when unused.
  - **What a move must keep**: a class's namespace and name. A save finds a class by its full name in any assembly
    (`GenTypes.GetTypeInAnyAssembly`), so no save then needs converting.
  - **`python scripts/framework-homes.py` answers who uses what** (`list`, `folder NAME`, `rules`), and its `check` is the
    gate's "framework homes" step: it refuses a file new to the core that one mod alone uses, or that sits in a folder
    bound for another mod. Each folder's home is in `config/framework-homes.json`; the plan for moving the code that is
    already there is [`docs/development/tools-and-code/framework-homes.md`](../docs/development/tools-and-code/framework-homes.md).
- **D'thorga Framework is that library** (owner, 4 November 2026; `mods/PhobosFramework`, `src/PhobosFramework`; how it
  works: [framework services](../docs/development/systems/framework-services.md), [gases and air](../docs/development/systems/gases-and-air.md)
  and [the health layer](../docs/development/systems/health-layer.md); its first record is
  [archived](../docs/development/archive/phobos-framework.md)). Every other Phobos RimWorld mod declares it in `modDependencies`
  (all seven, the Radio Framework since its 0.4.0) and depends on it for the shared
  helpers (optional mods by name, the load line, the display mode, rules Defs, the debug category, the
  uninstall sweep) and goes through its `PhobosGases` for any gas; never a second gas model. Existing mods
  adopt the helpers when next touched, not in a sweep.
- **Fewer, broader mods** (owner, 7 November 2026: "an absolute metric tonne of disparate mods" had become hard to maintain;
  `docs/development/archive/mod-consolidation.md`). A new feature joins the existing mod for its audience as a part, with its own section in
  that mod's settings and README, rather than becoming a mod: medical work goes in D'thorga Medical, a fix or patch for another
  author's mod goes in D'thorga Patches under that mod's `IfModActive` folder. A new mod needs a different audience or different hard
  dependencies, and says why in its design record. A merge keeps every namespace, class name, defName, language key and saved
  key, carries the player's settings over once (`SettingsImport`), and lists the replaced mods under `incompatibleWith`.
- **Every patch for another author's fault has a row in `docs/development/temporary-patches.md`** (owner, 10 Nov 2026), added in the same change: whose fault it is, what would make the patch unnecessary, how
  to check, whether the author has been told, and whether it is temporary or permanent. Temporary patches say so in their code comment and, where the fault can be detected, stand down by themselves.
- **Existing effects first, own gases when they earn it** (owner, 4 November 2026). Infer an effect from
  gases and functionality that already exist (the game's, another mod's) where they are present; add a
  gas of our own only where its value is greater than inference could give, where nothing exists to infer
  from, or on the owner's call-out, and say which in the design record. Gases are additive and per room:
  no air, oxygen, pressure or vacuum model. The framework's source-mode setting is the manual override.
- **Anything that takes water or piping has its own pipes beneath it** (owner, 9 Nov 2026: "like how the vanilla game and pretty much most other mods do"). Every cell of its footprint joins the
  network, so a pipe touching any side connects and a run passes through: a building through `CompPhobosPipeUnderlay` or the piping mod's own comp; a vehicle, like a gravship, while it is parked, taking them
  with it when it moves (`VehiclePipes`). `PipeUnderlay` lays the piping mod's own hidden pipe only where none is, never touches another pipe, and is applied at the next look, so saves convert by themselves.
  **This holds for our own gas, liquid and heated pipes too** (owner, 17 Dec 2026: "the entire underside of it is laid out with the appropriate
  piping ... You build a gas and/or liquid pipe next to the silo, it connects to the ones underneath, end of story"; the same of refineries and
  every plant, as of the vehicles before them). A plant's `<ports>` say which store joins which pipe, never where: no cell, side or flange,
  no arrows or marks showing where to connect, and every edge cell joins (`MapComponent_PhobosPipes`). Where a plant has several goods on
  one pipe, each edge joins the store whose good is on the pipe beside it.
- **What a thing of ours is built from is a parts bill, by role** (owner, 11 Nov 2026; `docs/development/archive/parts-bills.md`): a vehicle or
  a placed building lists its roles in a `PhobosBillDef`, keeps only its shell in its own `costList`, and each role is filled at start-up
  by an installed mod's part where it suits and ours otherwise, from the same table repairs use. Never swap a cost with patch folders per
  mix of mods. A new soft dependency is a substitute added to a role, with `MayRequire`.
- **UI presents, services decide.** Gizmos, inspect tabs, windows, designators and placement previews read
  state and delegate to one service call; they never mutate game state, roll chances or grant rewards.
- **XML first, C# where Defs cannot express it.** Hardware and tuning are Defs (new Def types such as
  `BandDef` and `ModeDef`; `DefModExtension`s and comps on `ThingDef`s), so other modders extend in XML.
  Prefer comps, `DefModExtension`s, `GameComponent`s and RimWorld's own extension points over Harmony.
- **Harmony, sparingly.** No Harmony reference until a feature needs a patch (Phase 1 needs none). Then
  patch only what has no extension point; prefer postfixes; a prefix that skips the original needs a
  recorded reason. Name overloads by parameter types. Each patch has a comment saying what it changes
  and why. Harmony 3 on RimWorld 1.7 rejects patches whose injected types don't match: use exact types
  for `__instance` and `__result`. **Find our patches with `typeof(OurType).Assembly`, never `Assembly.GetExecutingAssembly()`**
  (17 Nov 2026: in a constructor another mod has patched, Harmony 3.0.3.0 answers with its own assembly;
  `tests/test_no_executing_assembly.py` refuses it).
- **Optional tie-ins only** (owner rule for every Phobos mod): a feature that needs another mod switches on
  only when that mod is active, through `LoadFolders.xml` `IfModActive` folders, `MayRequire` and
  `PatchOperationFindMod` in XML, and `ModsConfig.IsActive` in C#. Never hard-reference an optional mod's
  assembly from a core assembly; put such code in a separate assembly loaded only from its `IfModActive`
  folder. A player running the mod alone sees no errors. **Vanilla Expanded Framework was the first hard
  dependency beyond our own Framework** (owner, 19 October 2026; extended to the planned medical equipment mod, 4 November 2026):
  the radio framework's feedline is a VEF pipe network, declared in `modDependencies`, and `PipeSystem.dll` is
  referenced from the installed mod with `Private=false`. It is no longer the only one: the hard dependencies each mod
  declares are generated into the player guide's table of what each mod needs
  ([getting started](../docs/player-guide/getting-started.md), `scripts/doc-tables.py`). On 24 Nov 2026 they were VEF (Radio
  Framework, Medical, Factory Additions), Vehicle Framework (Vehicles, Farming), Dubs Bad Hygiene (Water Tap), VFE Factory
  (Factory Additions) and Harmony.
  VEF is CC BY-NC-ND 4.0 with a rider that permits depending on it: never copy its DLLs, source, art or
  XML into this repository or a build, and never adapt its code (`THIRD_PARTY_NOTICES.md`).
- **VehicleRaid Framework stays optional** (owner, 9 Dec 2026, taking the agent's lean on its decision card): no mod of ours declares it
  in `modDependencies`. Every use reads it by name (`OptionalMods.VehicleRaid`, `TownVehicles`) and stands down without it, and a button
  that needs it (a town's truck) is greyed with a reason that names the missing mod, never a reason that blames the town.
- **Other Vanilla Expanded mods may become hard dependencies where one earns its place** (owner, 7 Nov 2026: they are
  stable, long-lived and of high quality), not by default, and never as a habit of adding mods. Say when one brings a DLC with it:
  Vanilla Gravship Expanded needs Odyssey, so D'thorga Medical keeps it optional and strongly recommends it.
- **Never spawn a thing from `PostSpawnSetup`** (the sling's landing fault, 12 Nov 2026). The game runs a pawn's comps before it gives the
  pawn its movement parts, and a pawn spawned beside one in that state throws, leaving both half on the map and the map undrawn. Note what
  happened and act at the next tick (`CompPhobosSling`); `tests/test_no_spawn_in_spawn_setup.py` refuses the pattern.
- **Never put a function of ours into another mod's shared hook** (the Mongoose crash, 17 Nov 2026), such as Vehicle Framework's
  `VehicleTurret.ProjectileAngleCE`. Other mods swap their own in for one shot and put back what they found; with ours left there, each
  took the other for the original and they called each other until the game closed. Patch the function the hook ends in instead
  (`TurretAimSwayCombatExtended`); `tests/test_no_shared_hook_swaps.py` refuses the pattern.
- **Derived state is never saved.** `RadioNet` and every link cache hold only what can be recomputed from
  Defs and spawned things; they save nothing, touch no VEF state during load, and recompute lazily on
  first use. Thought workers and gizmos read caches; they never compute.
- **Interfaces follow the game's own patterns** (owner, 9 Nov 2026: people spot anything out of the ordinary at once). Windows, menus and quantity controls use the game's own widgets and conventions, such as the trade window's number box and arrows for an amount, and values are not rounded where the game would not round them.
- **Vanilla precedence.** Use the game's own systems instead of parallel ones: power through power comps,
  heat into rooms through the game's temperature system, weather, research, letters, quests, factions and
  goodwill. Hook or extend them; never replace them wholesale.
- **Design for any storyteller, never for particular ones** (owner, 5 Dec 2026: "you can't design for a storyteller. You have to read for what
  a player might potentially have, which is anything"). A player's storyteller may come from any mod, with parts of its own, and some are not
  kinder after losses. Trouble paced by the storyteller is an ordinary incident any of them may pick, or a chance multiplied by
  `StoryMercy.Share()` and told to `StoryMercy.Note()`, which go by what the storyteller does. **No storyteller's name or known part decides
  anything in code, none is named in a text players read, and where nothing is known of one, no kindness of ours is added.** **The share is
  for what exists** (owner, 29 Dec 2026, card `st-story-share`: "Yes, for what exists"): trouble on the world's lines and at a crash site
  keeps it, and a new design uses an ordinary incident.
- **Never override the storyteller's choices without a strong reason** (owner, 6 Dec 2026: "the storyteller should never be overridden
  except [with] a strong exception otherwise", after Location Matters showed what doing so does to other mods;
  `docs/development/archive/location-matters-lessons.md`). When a threat comes, which kind it is, who sends it and how large it is stay the
  storyteller's. Our mods may give a threat an origin, warn of it, hold it back for that warning, and deal with what follows; the
  player's own defences may thin or turn back a raid on its way in, since that happens to the raid, not to the choice. They never
  cancel, swap, resize or add a threat to balance the game, and **a look ahead puts back what it chose** (`RaidChoices`). An exception
  needs a strong reason, the owner's word and a setting, and its design record says all three.
- **When something of ours happens is the storyteller's, unless a reason is written** (owner, 29 Dec 2026, by card, after their note on
  the card `am-enemy-town`: "The storyteller should be given appropriate agency in some respects because I feel we are taking the reigns
  in too many situations"). Where another side does something to the colony at a time nobody chose (a visit, an ask, a demand, a threat,
  a consequence that comes later), a new design makes it an ordinary incident any storyteller may pick, which can fire only while the
  facts hold. Our code says when it may happen, never when it does: no clock, countdown or chance of our own. A thing that must come at
  a set time (a warning, an answer to the player's own act, a promise with a date) says why in its design record. Existing designs
  change only when next touched. The first built this way is the favour asked back after a Mayday (`IncidentWorker_PhobosFavourAsked`).
  **Today's 32 timers, the owner's answers on them and the reason each kept one has are in `docs/development/world/storyteller-timers.md`**
  (list `st`); mail nobody asked for keeps its own draws, because the mail's one budget paces it (card `st-mail`).
- **Many hands on one task, where possible** (owner, 7 Dec 2026: "multiple pawns are to be given the ability to work on any single
  given task at a time, where possible"). Every work task our mods give colonists (building, repairing, fitting or upgrading a vehicle
  or a building, servicing, loading, refuelling and the like) lets several pawns work on the same one at once: the work left is held
  on the thing or its comp, each pawn's job takes a share of it, reservations allow more than one pawn (`maxPawns`, or a reservation
  layer per spot or per part), and materials go to it from several haulers. One pawn only where the task truly is one pair of hands
  (a single seat, a console, one tool or one place to stand) or the game itself allows one, and the code says why. The shared-work
  mechanism lives once, in D'thorga Framework's core (`ResumableWork`'s shared figure, `ManyHandsRule`). Existing tasks take this up
  when next touched, not in a sweep (the owner's choice, 7 Dec 2026); `docs/development/archive/many-hands.md` lists which still need it.
- **Cheap to run** (design principle 8). Recalculate when something changes, not every tick; cache and
  invalidate on events (hardware built or destroyed, weather, time-of-day band); use rare or long ticks.
  The owner's mod list is large, so a fraction of a millisecond per tick matters.
- **Saves.** Safe to add mid-game. Saved state lives in `GameComponent`, `WorldComponent` or
  `MapComponent` with stable Scribe keys; load older saves through idempotent conversions; never silently
  delete or relocate the player's things to enforce a new rule. Each README says whether removal is safe
  and what to do first.
- **Versions: RimWorld 1.7 only** (owner, 8 November 2026; 1.7 had led since 4 November 2026). 1.6 is a dying
  version and gets no resources: every C# project builds one target, `net10.0` against the 1.7 reference
  (Harmony 3), into `mods/<Mod>/1.7/Assemblies/`; no mod has a `1.6` folder or declares 1.6 in `supportedVersions`
  (every mod dropped it on 8 November 2026, at the owner's request); never fix a 1.6-only failure. Per-version folders through `LoadFolders.xml` (`1.7`, and `Mods/<Other>/1.7`
  for a tie-in assembly), shared XML in `Common/`; `Directory.Build.targets` turns the target into the game
  version, output folder and references (`docs/development/building.md`). Never write a polyfill type by hand.
  Prefer RimWorld's own
  wrappers (`Widgets`, `GenUI`, `ContentFinder`) over direct Unity calls; 1.7 runs Unity calls through a
  compatibility shim.
- Expose reasonable player preferences as documented mod settings; keep identities and physics rules
  stable rather than configurable. Multiplayer is out of scope until after the public beta.
- **The setup wizard changes in the same commit as the setting** (owner, 18 Dec 2026: the wizard "doesn't seem to be kept updated
  nor relevant over time"). A setting added is registered with `SetupSettings.Tick` or `Choice` and asked by a question in its mod's
  `SetupPages.xml`, or listed in `config/setup-coverage.json` under `settingsWindowOnly` with its reason; a setting removed takes
  its registration, question and entry with it; a new default or new answers raises its question's `version`, so players who saw
  it are asked again. `tests/test_setup_coverage.py` holds every saved key of every settings class to this; its
  `notYetRegistered` list is the backlog of 18 Dec 2026, which only shrinks. A setting kept to the settings window needs no registration:
  its saved key goes under `settingsWindowOnly` with its reason. The design is `docs/development/archive/welcome-kit.md`.

## Builds, installation and checks

- **Detail for chasing a fault is a Debug line** (owner, 16 Nov 2026: verbose logging): `Logger.Debug(...)`, behind `Logger.DebugEnabled` where
  the line costs anything to build. A mod's logs are static fields of its Mod class, so D'thorga Framework's settings can list a tick for each.
- **Log through the shared logger** (phobos-log, public, pinned at `external/phobos-log` and compiled into D'thorga Framework; owner, 8
  Nov 2026): `Phobos.Framework.Logging.Logs.For(mod, part)` in a static field named `Logger`, never `Log`, with its gates before a line
  that can repeat. A dev action's own answer still goes through the game's `Log`. Existing mods adopt it when next touched.

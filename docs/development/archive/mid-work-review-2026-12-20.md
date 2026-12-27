# Mid-work review (20 Dec 2026)

**Status (20 Dec 2026):** done as a narrow review; the four faults it left were fixed the same day (Signals and Society 0.526.1, Framework 0.804.5). Ten faults fixed (Framework 0.802.1, Signals and Society 0.524.1), two false alarms
of our own checks put right, and five cards on the Decisions page (`rv-` ids) for what is the owner's to choose. What it did not read is
listed at the end.

The owner's idea (20 Dec 2026): with "huge swathes of changes and additions" going in, "take a review of things in the middle of it all,
see where we are standing, see if anything needs a sudden change in how we are doing things, maybe a bit of a bug review". The agent
proposed a narrow review over a read of everything, and the owner said "go ahead with the narrow review". Tags: **[C]** read in this
repository's code, tools or the owner's files on 20 Dec 2026; **[A]** the agent's view, for the owner to revise.

## Read this first

- **The gate holds** [C]: 1,003 commits in 14 days, no failed test row, and the save code of the newest work read sound.
- **Two faults wrote one pawn into a save twice** [C]: an animal in a road party's trade stock, and passengers on a passage by sea. The
  owner's newest save (PG5) held one bison twice from the first. Both are fixed, and a save that holds such a pair is mended as it loads.
- **The other faults were small** [C]: a cargo net loaded empty, a tool renewed for too little steel, and edge cases.
- **The widest gap is between built and judged** [C]: 2,434 test rows, 82 with the owner's pass, 893 seen working by the tools.
  Of rows whose feature notes itself, about six in ten from Framework 0.600 on have never once been seen in a save.
- **Reading drifted copies finds faults cheaply** [A]: 81 families read, three faults, and ten rules worth gathering into one place.

## Where things stood [C]

| What | Figure |
| --- | --- |
| Commits in the 14 days before | 1,003 |
| Our C# | about 232,000 lines of code in 3,145 files |
| Largest file | `CompPhobosVehicleSystems.cs`, 4,089 lines; the next is 1,762 |
| Test list | 2,434 rows: 82 passed, 9 in part, 0 failed; 893 seen working |
| Rows the tools can never see (no note names them) | 489 |
| Design slices | 88; nine with a go and not built, five waiting only for a go |
| Repeated code | 812 families, about 8,900 lines; 98 drifted, 81 of them in `src/` |
| Raw world-distance calls outside `WorldPlaces.TilesApart` | 122 |
| Our mods' share of ticking, recording of 18 Dec | 14.1%, of which about 9% was the recording's own meter (below) |

## What was read, and how

| Part | How | Result |
| --- | --- | --- |
| Drifted copies | `code repeats`, then every member of the 81 families in `src/` read beside its siblings | Three faults fixed, two for the owner (cards), ten merges proposed |
| Saving and loading, Signals and Society | The files changed in ten days that save anything, read for what the saved-fields test cannot see | Sound; four small faults, three fixed |
| Saving and loading, Framework, Vehicles, Submarines | The same | Two faults that save a pawn twice and one state lost at a load, all fixed; two low ones left |
| The owner's log and newest save | `triage-log.py`, `query-save.py checks`, `test-pass.py report` | The cargo net fault; two false alarms of ours |
| The performance recording | `perf.py savings` | The largest row was the recording's own cost |

## Fixed

| Fault | Where | Found by | Version |
| --- | --- | --- | --- |
| An animal in a road party's or coaster's trade stock was saved twice, by the world and by the stock | `WorldMap/RoadParties.cs`, `Persistence/WorldPawnHolds.cs` | Save review, then the owner's save | Framework 0.802.1 |
| Passengers on a passage by sea were saved twice the same way | `WorldMap/Passage.cs` | Save review | Framework 0.802.1 |
| A dig run waiting for a driver called for one while its machine was on no map yet, so after a load nobody came | `Dig/CompPhobosDigRun.cs` | Save review | Framework 0.802.1 |
| A cargo net loaded empty, with an error at every load: its save line gave two arguments no constructor takes | `Sling/CargoNet.cs` | The owner's log | Framework 0.802.1 |
| A digging tool was renewed for whatever the nearest stack held | `Dig/RenewToolJobs.cs` | Drifted copies | Framework 0.802.1 |
| `FlyTo` kept an earlier rolling landing's flag, which every sibling order clears | `Flight/CompPhobosFlight.cs` | Drifted copies | Framework 0.802.1 |
| Notices and referrals measured distance across world layers; work by post already did not | `Services/Notices.cs`, `Referrals.cs` | Drifted copies | Signals and Society 0.524.1 |
| A client's carrier or lent person who could not get in left a generated person in the world each hour | `ClientStates.Service.cs`, `ClientCalls.cs`, `ComesHere.LetGo` | Save review | Signals and Society 0.524.1 |
| World industry's session stores were cleared at a game's first hour, not at its start | `LivingEconomy/WorldIndustry.cs` | Save review | Signals and Society 0.524.1 |
| A recon picture saved a reference to a destroyed town | `Recon/ReconPicture.cs` | Save review | Signals and Society 0.524.1 |

Three of these are on the modders' mistakes page (`docs/modding/mistakes.md`): the pawn saved twice, the container's arguments, and
the refusal that carried on.

## False alarms of our own checks, put right

- **"A closed room names no open map"** flagged the Osprey's cabin on the owner's newest save. A reference saved empty is written as
  the text `null`, which the rule read as a map. The rule now leaves that text out (`config/checks.json`). **For a next game:** the
  kit's reader could turn an empty reference into no value for every rule; until then each rule on a reference says so itself.
- **"A piston engine warns before its battery cannot start it"** flagged two notes of 8 and 12 Dec. Framework 0.705.0 already says
  "all at once" when a battery goes past its warning in one step; the order rule now starts from that version
  (`config/test-evidence.json`).
- **The per-map meter** (`GameMeterMaps`) was the largest row of the savings report, about 9% of ticking. It runs only while a tool
  records, so it is the recording's cost, not play's: noted in `config/performance-notes.json`. Our mods' share in that recording is
  then nearer 5% than 14% [A: by subtraction, not measured apart].

## Left for the owner, as cards

| Card | Question | The agent's lean [A] |
| --- | --- | --- |
| `rv-heard-saved` | Save what the colony has heard of each town's goods? Today the Ledger's Industry page is empty after every load until the quadrum's pass ends | Save it |
| `rv-distance-guard` | Hold every world-distance call to the one layer-safe helper? 122 calls measure raw | A code guard now, the calls moved as each file is next touched |
| `rv-marine-radar-land` | Should high ground hide a boat from a carried marine radar, as it hides ground contacts? | Yes |
| `rv-systems-file` | Split `CompPhobosVehicleSystems.cs` by concern, with no change in behaviour? | Yes, as partial files |
| `rv-judging-pace` | How should rows seen working reach a verdict, with building far ahead of judging? | Both: a short list each session, and seen often as its own step |
| `rv-seen-often-bar` | When should a row count as seen often? | 10 notes, 3 days, 2 saves or things, as built |
| `rv-seen-often-in-list` | Should the test list itself say seen often? | No, the report and Tests only |
| `rv-brief-rule` | Should every session end with the short list? | Yes, a shared rule for every repository |

**The heard-of goods card is answered and done** (owner, 20 Dec 2026: "Save it"): what the colony has heard of each town's goods is saved, one line a town by family key (Framework 0.803.0, Signals and Society 0.525.0).

**The distance card is answered and done** (owner, 20 Dec 2026: "Move all 122 now"): all 118 direct measures in `src/` (the 122 counted comments and the helper itself) go through `WorldPlaces.TilesApart`, `WorldPlaces.TilesOfAngle` or, in the radio framework, `SpacePath.Apart`; thirteen that fed a tick count, a fuel sum or a shown figure were given a same-layer test or the ground-beneath measure. The code guard `world-distance` excuses nothing but the helper (Framework 0.802.2, Signals and Society 0.524.2).

**The judging-pace card is answered and done** (owner, 20 Dec 2026: "Both"): phobos-modkit 1.293.0 shows a row seen working many times, on several days, from more than one save or on more than one thing as **seen often**, apart from rows seen once, in `test-pass report` and its JSON (on the owner's list that day, 270 rows seen often and 624 seen working), and adds `test-pass brief --since REV`, a short list of at most five of a session's own rows for a yes or no in a line; D'thorga Companion 0.200.0 gives Tests a Seen often shelf. A verdict is still the only pass. Three cards ask what was left open: the bar (`rv-seen-often-bar`), whether the test list says it (`rv-seen-often-in-list`), and whether every session ends with the brief (`rv-brief-rule`).

**The brief-rule card is answered and done** (owner, 20 Dec 2026: "Make the short list a shared rule for every repository"): phobos-modkit 1.294.0's `rules/every-session.md` says a session that wrote or changed rows in a repository's test list ends its last reply with `test-pass brief --since REV`, from the commit its work started from; a repository with no test list skips it. This repository's pin moved to it.

**The two seen-often cards are answered and done** (owner, 20 Dec 2026): the bar stays as built, "10 notes, 3 days, 2 saves or things" (`rv-seen-often-bar`), and the test list itself does not say seen often: "No, the report and Tests only" (`rv-seen-often-in-list`). Both keep what phobos-modkit 1.293.0 and D'thorga Companion 0.200.0 built, so nothing changed but the cards.

**The marine radar card is answered and done** (owner, 20 Dec 2026: "Yes, land hides a boat"): a boat's marine radar now puts each boat convoy within its reach through the same high-ground test (`MapComponent_PhobosRadar.Shadowed`) that coasters and the ground mast's convoys already took, from the scanner's height to the boat's, measured through `WorldPlaces.TilesApart`; no second terrain model. A boat behind a headland or an island is gone from its scope until the boat sails round [A: each boat stands at its tile's centre, so a coast is as sharp as the world's tiles] (Signals and Society 0.525.1, Framework 0.803.1 for the fitting's description; test row 2789).

**The systems-file card is answered and done** (owner, 20 Dec 2026: "Yes, into classes of their own", not the agent's lean of partial
files): `CompPhobosVehicleSystems.cs` went from 4,526 lines to about 2,440, with twelve concerns in classes of their own that the comp
holds, made when first asked as `Repairs` and `Fittings` already were: `VehicleAir`, `VehicleEngineLoads`, `VehicleAccessoryPower`,
`VehicleChargeReserve`, `VehicleLoadSwitches`, `VehicleHookUp`, `VehicleStatFactors`, `VehiclePartWatch`, `VehicleCapacityMemory`,
`VehicleServicing`, `VehicleJumpStarts` and `VehicleSystemsGizmos`, and `CompProperties_PhobosVehicleSystems` in a file of its own.
No behaviour changes. The comp keeps every saved field, every Scribe key and its save order, the lifecycle, the update, the stages and
the machine host, and a one-line forwarder for each public member, so no caller outside the file changed; the new classes are internal.
Members were moved whole, and a line-by-line comparison found every line of the old file in the new ones, changed only by the `comp.`
and class prefixes the move needed. `check-targets.py` and the code guards pass. Seventeen working fields left the comp, and their
excuses in `config/saved-fields.json` went with them (Framework 0.804.1). [A] The comp still holds the update, refusals, quantities,
parts and lifecycle (about 2,400 lines); splitting those is the next step if two sessions keep meeting in it.

**The split is finished** (the owner's request of 20 Dec 2026, the same card): `CompPhobosVehicleSystems.cs` went on from 2,456 lines
to 1,606, with eight more concerns in classes of their own, made when first asked as before: `VehicleUpdate` (the update, the engine's
state it derives, the light tier's look, the drive sample and the rest), `VehicleRefusals`, `VehicleQuantities`, `VehiclePartWear`
(parts, their wear and the repair watchdog), `VehicleConditionChanges`, `VehicleTakenKits`, `VehiclePipeUnderlays` and
`VehicleTrailerCatchUp`. No behaviour changes. The comp keeps `PostExposeData`, every saved field, Scribe key and their order, the
overrides, the explicit interface members, the stages, the `workStore` and `repairs` fields `config/checks.json` reads, and a one-line
forwarder for each member other code reads, so no caller outside the file changed. A script cut whole members out by line range; the
compiler's errors placed the `comp.` and class prefixes, and code-level `this` became `comp`. Every line of the old file but two is
found in the new ones, changed only by those prefixes and some access widened from private to internal; the two are `TowMoving` and
`catchingUpFor`, now read through `comp.TrailerCatchUp`. No name of a comp member is left bare in a new class where it could bind to a
type of the same name (the compiler caught `History`, a type as well as the comp's graphs). All 39 projects build; `check-targets.py`
and the code guards pass. Five excuses left `config/saved-fields.json` with their fields (Framework 0.804.4).

## Faults seen and not fixed [C]

**All four are done** (20 Dec 2026, a session asked to fix them; Signals and Society 0.526.1, Framework 0.804.5; test rows 2796 to
2798): each was confirmed in the code first, and each is on the modders' mistakes page. What each fix does is under its fault, here and
in the section below.

Each needs more reading than a narrow review gives, or is a choice.

- **A desk errand still queued when the game is saved is lost without a word** (`Services/RadioDeskCall.cs`, `Work/DeskErrand.cs`): the
  errand is saved only once its job starts. After a load the colonist sits at the desk and nothing is sent. The smallest fix ends the
  job with a "send it again" message.
  **Done** (Signals and Society 0.526.1) [C]: confirmed in the game's code. An ordered job queued behind one that cannot be interrupted
  has its driver made at once (`Job.TryMakePreToilReservations` caches it), the driver takes the errand, and a save writes a queued job
  without its driver. More than the smallest fix: `GameComponent_PhobosQueuedErrands` saves each queued desk job's errand by the job's
  `loadID` and hands it back in `LoadedGame`, so the errand is sent; a desk job from an older save with no errand ends at once with "no
  longer knows what to send ... Give the order again". Found beside it: `RadioDeskCall.OnTheWay` looked for a queued errand only in the
  table the driver had already emptied, so a second press could send a second word; it now reads the queued job's driver too.
- **A runner's letter still offers "Yes" after its town turned hostile or was destroyed** (`Services/WordOfMouth.cs`, beside
  `RadioRegion.cs`, which greys it). Not traced whether the request is dropped later.
  **Done** (Signals and Society 0.526.1) [C]: traced; the next hour's `LookAtCaravans` dropped it with no word. `RadioRunners.Gone`, the
  same test as that drop, greys both "Yes" answers (going, and talking them through by radio) with its reason, and `Accept` and
  `AcceptByRadio` refuse with a message too. After a load a destroyed town's reference reads as none and the letter only closes, as before.

## Worth gathering into one place [A]

From the drifted copies, most valuable first; none is a fault today, each is where the next one would come from.

**Each is a card on the Decisions page** (the owner's request of 20 Dec 2026, "make the eight code merges into cards"): `rv-merge-friendly-town`,
`rv-merge-right-click`, `rv-merge-territory-wave`, `rv-merge-def-workers`, `rv-merge-role-average`, `rv-merge-desk-menus`,
`rv-merge-tipper-refusals` and `rv-merge-repeater-site-fit`, each offering to gather it now, to set a code guard now and move the copies as
each is touched, or to leave it. [A] The agent leans to gathering five now, and leaving the territory wave, the role averages and the
repeater-site fitting until their files next change.

1. Notices, referrals and work by post: one "friendly town in reach of a home with a station" query and one pacing helper.
   **Done** (Signals and Society 0.526.2; the owner's "Gather it now"): `FriendlyTowns.InReach` and `LetterPace` in
   `Services/FriendlyTowns.cs`, used by all three, and `FriendlyTowns.OfLetter` for their town and apprentices', a fourth copy the
   repeats report found. Each keeps its own tests; work by post's same-layer test went, as the distance already refuses across
   layers. Held by the code guard `radio-friendly-town`. No change in play.
2. Five right-click providers (walk-ins, hull hatches, cabins, two talk orders): one drafted-or-not block and one "who can reach" loop.
   **Done** (Framework 0.812.1, Signals and Society 0.527.1; the owner's "Gather it now"): `FloatMenuOptionProvider_PhobosColonistOrder`
   and `ColonistOrders` in `src/PhobosFramework/UI/ColonistOrders.cs`. Counted by provider, there were seven with the drafted-or-not
   block (into and out of a walk-in, the hull hatch, into and out of a cabin, the healer and the caravan talk orders) and six with the
   reach-and-order loop (the five that move people, and boarding a hull, which keeps the vehicle work base). Held by the code guard
   `colonist-order-menu`. No change in play.
3. `TerritoryRule.CloseGaps` and `NarrowSea`: one grow-and-shrink wave.
4. Eight Defs' lazy worker getter round `DefWorkers.Make`.
   **Done** (Framework 0.812.1, Signals and Society 0.527.1, Medical 0.54.1; the owner's "Gather it now"): `DefWorkers.Made` in
   `src/PhobosFramework/Rules/DefWorkers.cs`, taking a static lambda that gives the worker its Def, so asking allocates nothing. There
   were nineteen copies, not eight; all use it. `MachineSystemDef` (already one line, no Def to give) and `PhobosMainMenuWindowDef`
   (a null worker on purpose) keep theirs, excused by name in the code guard `def-worker-getter`. No change in play.
5. Four "average a figure over a role's parts" loops in `CompPhobosVehicleSystems` and `CompPhobosMachine`.
6. Four desk menus that ask `RadioRoutes.AtDesk`, show the refusal, else order the job.
   **Done** (Signals and Society 0.526.2; the owner's "Gather it now"): `RadioDeskMenu` beside `RadioDeskCall`. The repeats
   report found five single-option copies (the rare station, contest, expedition, moonbounce and meteor scatter), and SSTV and
   the ship hails were the same in other shapes; all seven use it. Held by the code guard `radio-desk-menu`, which refuses
   `RadioRoutes.AtDesk` in the radio's Work and UI folders and its tie-ins. No change in play.
7. `CannotTip` and `CannotGrab`: five shared refusals.
   **Done** (Framework 0.812.1; the owner's "Gather it now"): `CompPhobosTipper.RigRefusal(grab)` asks still moving, crew and engine,
   an empty tank, rig control and hydraulics, in the order both asked them, each with its own words, translating only the refusal it
   returns. Held by the code guard `tipper-rig-refusal`, which refuses those six lines translated anywhere else. No change in play.
8. Data relays and mailboxes: one "caravan pays and fits a thing at a repeater site" rule.

### Guards now, the copies as touched (cards 3, 5 and 8)

The owner answered `rv-merge-territory-wave`, `rv-merge-role-average` and `rv-merge-repeater-site-fit` "A guard now, the copies as
touched" (20 Dec 2026). Each has a code guard in `config/code-guards.json` that refuses a new copy, with today's copies excused by
file until that file next changes; whoever changes one of those files gathers its copy then. No code changed. The copies were found
with `code repeats` (and the guard's own pattern, `code guards --all`). [C]

| Guard | Today's copies, excused | Where they go |
| --- | --- | --- |
| `territory-wave` | `src/PhobosFramework/Rules/TerritoryRule.cs`: `CloseGaps` (its wave at line 498) and `NarrowSea` (line 875) | One grow-and-shrink wave in `TerritoryRule`, with the territory replay run before and after |
| `role-average` | `src/PhobosFramework.Vehicles/Systems/VehiclePartWear.cs`: `PartEfficiency` and `PartHealthShare` (lines 153, 167); `src/PhobosFramework/Machines/CompPhobosMachine.cs`: `IMachineHost.PartHealthShare` and `IMachineHost.RoleEfficiency` (lines 822, 835) | One role average beside the systems model's `IMachineHost`, for vehicles and buildings alike |
| `repeater-site-fit` | `src/PhobosRadio/Services/DataRelays.cs` (`DataRelays.Fit`), `MailPlaces.cs` (`Mailboxes.Fit`), `SecondRelayRadios.cs` (`SecondRelayRadios.Fit`, the second radio; its cavity combiner already pays through the shared place) and `GroundStations.cs` (`GroundStations.Fit`, its radio) | `MastFittings.Refusal` and `MastFittings.Pay` (`src/PhobosRadio/Services/MastFittings.cs`), which the beacon, the weather station and the cavity combiner already use |

- **The repeater-site fitting has four copies, not the card's two** [C]: the finder showed `SecondRelayRadios.Fit` beside
  `DataRelays.Fit`, and the guard's pattern (a caravan's goods spent by hand, `Stacks.Spend(Carried(caravan ...`) also found
  `GroundStations.Fit`. The shared place already exists: `MastFittings`, gathered on 16 Dec 2026 (fault-read F12).
- **The two shared places for the wave and the average are not written yet**: each guard's `use` names where it will go.
- **Limit**: an exception covers its whole file, so a third wave written inside `TerritoryRule.cs`, or a fifth average inside
  `VehiclePartWear.cs` or `CompPhobosMachine.cs`, is not refused. Read the copies beside it when changing those files.

## The pawn saved twice [C]

The game writes every pawn out in the world in full, in its own list. A store of ours that held such a pawn and saved its contents in
full wrote it a second time. A load then made two pawns with one ID: an error each, and a twin for good once the second was handed back
to the world (a passage landing, or the player buying the animal).

- **Seen in the owner's save**: PG5 holds `Bison52313954` under the world's pawns and under a road party's `PhobosRoad_Stock`; the log of
  20 Dec shows its "same key has already been added" error eight times over two loads.
- **The fix** is the game's own way (its trader stock and transport pods): as a save is written, the world's pawns leave the store and
  are written by who they are. `WorldPawnHolds.Look` does it for both stores and mends a pair already saved.
- **The first load of such a save still shows the errors once**: they come before anything of ours runs. Saving again clears them.
- **Not done: a save check for it.** A rule "no thing is in a save twice" belongs in `config/checks.json` under the rule that a fault's
  check comes with its fix; the checks cannot yet count one ID across the whole save. It would need that in the kit first, for every game.

## Framework's saving: two low ones left [C]

- **A room ledger's stowage is empty between loading and the after-load step** (`Rooms/PhobosRoomLedger.cs`), for a ledger saved on 15
  or 16 Dec. No caller of ours asks in that moment.
  **Done** (Framework 0.804.5) [C]: confirmed; `Scribe_Deep` reads a missing node as null, and the holder came only at the after-load
  step. The ledger passes itself to the stowage as it loads and makes a missing one at once, in `LoadingVars`. The walk-in's stowage had
  the same window and got the same line.
- **A finished staged frame never tries again to become its vehicle** (`Buildings/StagedBuild.cs`), after a failed try or a Def that
  lost stages; and it destroys the frame before it spawns what it becomes.
  **Done** (Framework 0.804.5) [C]: confirmed on both counts. The frame now steps off the map (`DeSpawn`) while what it becomes is placed,
  and is spawned back if placing throws; only then is it destroyed. A frame standing finished with a `becomes` joins
  `StagedBuildsGivingWay` as it spawns (never acting there), and `GameComponent_PhobosStagedBuilds` tries the waiting ones at the first
  tick of a game and each game hour after, since the frame's own Def never ticks; the first failure is a log error, later ones debug
  lines. Its pane says it waits to become her.

## What it did not read

- Any code outside the drifted families and the saving code changed in ten days: most of the 232,000 lines.
- Signals and Society's older saving code (radar, jammers, joint research, the radio log), and about ten newer files skimmed only.
- Art, Defs and texts: the gate's own checks cover those.
- Nothing was run in the game. A fix here is built and gated, and waits for play like any other.

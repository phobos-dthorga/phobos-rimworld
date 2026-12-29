# Launch control: one screen for every launcher (20 Dec 2026)

**Status (30 Dec 2026):** built, ten slices of twelve: `lc-s1` to `lc-s7` and `lc-s9` to `lc-s11`, the one screen for satellites,
strikes and the boat's tubes. **Not built:** `lc-s8` (campaigns, a launch log, telemetry, a constellation helper) and `lc-s12`
(cut text reports itself), both sketches. **Waits on:** a plan and a go for each. LC86, a review of our other screens, waits for
`lc-s10` seen in play.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- "Every slice waits on a go" in the opening of 22 Dec 2026: ten slices are built.

**Where it came from:** the owner's brief of 20 Dec 2026 [O]: planned satellite launches "don't launch from the correct silo. It seems
completely random what satellite silo is chosen ... and therefore what satellite package you will end up with"; the planner "needs to
be greatly overhauled in so, so many ways because right now, it's a bit of an organizational mess", made "even more strikingly
visual"; "extend/make use of the UI Kit wherever possible/appropriate as well as any other kits"; "with the strategic submarine
design nearing completion ... we will need an interface for that, as well, within this one"; "try and look several generations
ahead"; and "let's make this a research and record purview! When it comes to implementations, create/propose new sessions".

**How to read the marks:** **[O]** the owner's words or choice; **[A]** the agent's proposal or figure, for the owner to revise;
**[code]** read in our code, in our own words, with its file; **[save]** read from the owner's save with `scripts/query-save.py`;
**[tool]** another tool's answer, named.

## Read this first

- **The planner does not pick a silo at random. The player picks blind, and nothing says so** (LC1). Every silo on a home reads the
  same in its menu, the planner never shows what a silo holds, and a new trial starts on the first silo ever built.
- **The orbit does not depend on which silo launches.** A satellite's track depends on the launch tile and the heading alone
  ([the planner's record](../archive/satellite-planner.md), SPL9), and every silo on one home stands on one tile. So a plan can name the
  home and the package, and leave the pad to the screen (LC8). This is the centre of the design.
- **Everything the screen paints or searches takes only spare time** [O] (LC38 to LC44), as the mail's map does: at most 2 ms a
  frame while the game runs, 10 ms while it is paused, kept until something changes.
- **The screen's window patches nothing on the world map**, and its short tab uses the game's own tab on the world's info pane (LC16). Eleven mods in the owner's list already patch the world interface [tool].
- **Saved names stay.** The planner's saved plans, the silo's saved load and every `Phobos.Framework.Space` name promised in
  [stability](../../modding/stability.md) keep their names; what is replaced is marked obsolete, never removed (LC14).
- **The likely cause of the wrong package: nobody chooses what a silo holds** (LC6, found while planning `lc-s1`) [code]. A silo takes
  any of the seven satellites as its "fuel", one at a time, and haulers keep it filled with whichever satellite they reach first. With
  several kinds in store, which kind lands in which silo is down to where the haulers are. An ordered launch from a silo holding
  another kind is still refused; the silo's own button launches whatever is in it.

## The owner's choices

By card in this session, 20 Dec 2026. Every option offered is listed.

| Question | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| How wide the new screen reaches | One launch screen for every launcher · Satellites, with a boat page added · Two screens that share parts | **One launch screen** | Satellite silos, strike and interceptor silos, the anti-satellite launcher and the boat's tubes are all launch points of one screen (parts B to D) |
| Where it lives | Beside the globe · A bottom-bar page · Keep a floating window · Record all, card it | **Beside the globe** | A panel at the side of the world map, with a smaller pad board reachable from the colony map (LC15, LC17) |
| A mock-up page | Yes · No, the record only | **Yes** | [The mock-up](#the-mock-up) |
| Where the screen's map comes from, once the mail's map was raised | Its own map, globe optional · Both, side by side · The game's globe only | **Both, side by side** | The panel stands beside the game's globe and carries a flat map of its own (LC18) |

Said in words, the same day [O]:

- Of the mail's map: **"I like how the globe works in Mail & Data because it only uses the resources that are *spare*."** This
  record makes it the screen's rule (LC38).
- **"Given just how nice of a feature that thing is from Mail & Data, it might be worthwhile unifying it and bundling it as (a)
  kit-forward feature(s) not only for ourselves, but for other modders."** Part E2, a slice of its own (`lc-s3`).

**A correction the agent owes** [A]: the agent first advised against a map of our own inside the panel, for its cost. The mail's
map shows that advice was wrong: painted on a budget and kept, it costs nothing at rest.

## What is there today

### The fault [code] [save]

| What | Where | What it does |
| --- | --- | --- |
| A trial starts on the first silo | `Window_SatellitePlanner.DrawTrial`, `src/PhobosRadio/Space/Window_SatellitePlanner.cs` | `new TrialSatellite(SatelliteChoices.Kinds()[0], silos[0])`: the first kind in the list, the first silo the colony built |
| Every silo reads alike | The same method's silo menu | Each row is "place: launch silo". Nine silos on one home are nine identical rows |
| The plan line names no silo | `DrawPlans`, and the trial's silo button | Both show only the home's name |
| What a silo holds is never shown | The whole planner | `CompSatelliteSilo.LoadedKind` and `CompPhobosLauncher.LoadedFitted` are read by nothing on screen but the silo's own inspect line |
| A plan keeps the kind, not the package | `SpacePlannedLaunch`, `src/PhobosFramework/Space/SpacePlans.cs` | `item`, `launcher`, heading, slot, window, order. The parts fitted to the item are not kept, so two silos holding one kind with different parts are the same to a plan |
| A mismatch waits a day, for ever | `WorldComponent_PhobosSpacePlans.WorldComponentTick` | At the window, an order whose silo holds another kind is refused with one message and moved to the same time the next day. Any hold does the same: ten minutes of lightning costs a day |

**The owner's save shows it** (Autosave-15, 20 Dec 2026) [save]: nine `PhobosRadio_LaunchSilo` stand on map 0. The one saved plan
wants a **linear satellite**, heading 135, with its order on, from silo `39620591`: the first built, **which holds a telescope**.
The linear satellites are in silos `39621161` and `42949798`. Between them the nine hold four mail satellites, two linear, two
telescopes and one geostationary.

### The mess [code]

- **Six views in one window of 820 by 680**, which covers the globe it draws on: Globe, Cover, Needs, Trial, Plans, Fleet.
- **Planning a launch crosses four of them in an order nobody is told**: Needs (add a place), Trial (kind, silo, heading, time, then
  a place, then find windows, then plan), Plans (switch the order on), and Cover to see what it did.
- **The Trial view is one column** of kind, silo, heading or slot, time, a place menu, two search buttons, up to three windows with
  two buttons each, and a list of what the trial adds, in about 600 pixels.
- **Every list is laid out by hand**, a `Rect` at a time. Of the kit, the planner uses `KitPanel`, `KitViews`, `KitText`,
  `KitRows.Edge`, `Toggle` and `ThinBar`, `KitTimeStrip` and `KitGlobe`. It uses none of `KitScroll`, `KitButtons.ActInRow`,
  `KitTiles`, `KitSteps`, `KitChoice` or `KitText.Spread`.
- **The searches run on the click**: "Choose the best heading" tries 24 headings, each over a day in 15-minute steps
  (`SpaceWindows.BestHeading`), in one frame.
- **Nothing else that launches is here.** Strike and interceptor silos (`CompPhobosLaunchBay`), the anti-satellite launcher and the
  boat's tubes (`CompPhobosLaunchTubes`) each have their own buttons and no shared view. A satellite fired from a tube takes a
  random heading (`Satellites.LaunchFromTube`; [her tubes](../archive/strategic-submarine-tubes.md#as-built), TB19).

### What there is to build on [code]

| Kit | Where | What the screen takes from it |
| --- | --- | --- |
| The UI kit | `src/PhobosFramework/Kit/`, [its guide](../../modding/ui-kit.md) | Windows, scroll, rows, tiles, steps, choices, the time strip, the waterfall, marks on the globe |
| The satellite kit | `src/PhobosFramework/Space/`, [its record](../archive/satellite-kit.md) | `SpaceTrial`, `SpaceWindows`, `SpaceCover`, `SpaceGlobe`, `SpacePlans`, the launcher part and its `LaunchBlock` reasons |
| The launch kit and bays | `src/PhobosFramework/Launch/`, [its record](../archive/launch-kit.md) | Loads as Defs (`PhobosLaunchLoadExtension`), bays, two keys, standing orders, missiles as world objects, the defence |
| The mail's map | `src/PhobosRadio/UI/MailMapPicture.cs`, `MailMap.cs`, `NearestTile.cs`; `src/PhobosFramework/Rules/FlatMapRule.cs` | The flat map painted in spare time (part E2) |
| The machine model | [one model for machines](../machines-and-chemistry/machine-systems.md) | A silo's propellant and power are already a plant's; the pad tile reads them, and adds no second model |

## The design

```mermaid
flowchart LR
    subgraph points [Launch points]
        silo[Satellite silo]
        bay[Strike or interceptor silo]
        asat[Anti-satellite launcher]
        tube[A tube on the boat]
    end
    subgraph missions [Missions]
        orbit[Orbit: package, heading or slot, home]
        strike[Strike: load, target]
        party[Landing party: chamber, shore]
    end
    points -->|each says: where it is, what it holds, why it cannot launch| board[Pad board]
    missions -->|each asks for: a package, a place to launch from, a time| match[The match]
    board --> match
    match -->|a ready point holding the package| go[Launch]
    match -->|none holds it| load[Ask haulers to load one]
    match -->|held| hold[Wait for the hold to clear]
```

### Part A. The fault and its fix (`lc-s1`)

A fix in the present planner, ahead of the new screen, so the owner's next launch goes right.

| # | Row | What it is |
| --- | --- | --- |
| LC1 | **Silos are told apart** | Each launch point of a home has a number, by the order built, and a name the player may change [O, card `lc-pad-names`]. The number shows in the planner's menu, the plan line, the window's letter and the hold message, and is drawn by the pad on the colony map while a silo is selected or the planner is open |
| LC2 | **The menu says what each silo holds** | Each row: its number, what is loaded, the parts fitted to it, and whether it can launch now, greyed with the reason when it cannot (the shared rule: what is possible stays in view) |
| LC3 | **A trial starts where it can launch** | A new trial takes the first silo that holds its kind; choosing a kind moves it to one that holds that kind, and choosing a silo sets the kind to what it holds. With none loaded, it says so and keeps the player's choice |
| LC4 | **A plan keeps the package** | The kind and the Def names of the parts fitted, saved under new keys beside the old. An older plan loads with no parts named, and matches any package of its kind, as today |
| LC5 | **A mismatch is said at once, where the player looks** | A plan whose silo holds something else shows amber on its line with "holds a telescope, wants a linear satellite", from the moment it is true, and offers the silos that do hold it. The daily message stays |
| LC6 | **Find how a wrong package went up** | Read the owner's `Player.log` for the launches and holds around it. Two ways the code allows: the silo's own Launch button, pressed after a hold, launches whatever is loaded; and a load never noted falls back to the silo's default payload (`CompPhobosLauncher.LoadedPayload`). Whatever is found gets its row in [the mistakes page](../../modding/mistakes.md). **Found while planning** [code]: see [LC6, what was found](#lc6-what-was-found); a third way, and likely the main one, is that haulers choose what each silo holds. Each launch now writes one line to the log (LC6b) |
| LC6a | **Each silo says what it takes** [O, card `lc-s1-silo-load`: in this fix] | Added while planning. A **Load** button on the silo, as a launch bay's load button already works (`CompPhobosLaunchBay.Chosen`): "any satellite" (today's behaviour, the default for every silo already built) or one kind. Haulers bring only that kind. A silo holding another kind keeps it until it launches, and the menu (LC2) says it "holds a telescope, takes linear satellites" |
| LC6b | **Each launch leaves a line in the log** [O, card `lc-s1-launch-line`: always] | Added while planning. One line in `Player.log` for each satellite launch: the home, the silo's number, what went up and its parts, whether the load was noted or the default, and whether a plan, the silo's button or something else launched it. Launches are rare, so the cost is nothing to speak of. The next wrong package can then be traced, which this one cannot be |

**The four questions.** Lets the player see which pad holds what before planning. Stops a plan silently waiting on a pad that can
never serve it. Changes planning from guessing to choosing. Noticed by: the plan's letter and messages, which now name the pad.

#### lc-s1, planned

Planned on 20 Dec 2026 by a planning session, from the code as it stood at `32305231d`, and built on 21 Dec 2026 on the owner's go of
that day; what differs from this plan is under [as built](#lc-s1-as-built). **The four `lc-s1-` cards were answered on 21 Dec 2026 in D'thorga Companion, each as leaned, with no words added** [O],
so the plan below stands as written:

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-s1-silo-load` | Yes, in this fix (lean) · No, only show what each holds · Wait for lc-s2 | **Yes, in this fix** | LC6a is built in `lc-s1`; `lc-s2`'s missions set the same chosen load |
| `lc-s1-pad-number` | Keep their numbers (lean) · Count again | **Keep their numbers** | LC1: a number is given once and saved; a new silo takes the lowest free one |
| `lc-s1-parts-match` | Exactly those parts (lean) · At least those parts · The kind alone, parts shown | **Exactly those parts** | LC4: same kind, same parts; the mismatch line says which parts differ |
| `lc-s1-launch-line` | Always (lean) · Only in dev mode · No line | **Always** | LC6b: one line for each launch, whatever the settings |

##### LC6, what was found

**The log cannot say.** The owner's `Player.log` is from a fresh start, with no launch in it, and our code writes nothing to the log when a
satellite goes up (a seen-in-play note is kept once for each kind of event, not for each launch) [tool: `triage-log.py`, all levels,
20 Dec 2026]. So the cause is read from the code, and LC6b makes the next one traceable.

**What the code allows** [code]:

| # | The way | Where | Does it fit what the owner saw? |
| --- | --- | --- | --- |
| 1 | **Haulers choose what each silo holds.** The silo's fuel filter allows all seven satellites, it holds one, and it refills itself (auto-refuel on). The game gives no way to limit a single building's fuel. Haulers bring the satellite their search reaches first | `PhobosRadio_LaunchSilo`, `mods/PhobosRadioFramework/Common/Defs/Satellites.xml`; the game's `RefuelWorkGiverUtility.FindBestFuel` | **Best fit.** "Completely random what satellite silo is chosen ... and therefore what satellite package you will end up with". The save's nine silos hold four kinds, and the first silo built holds a telescope |
| 2 | **The silo's own Launch button** launches whatever is in it, with no plan asked | `CompSatelliteSilo.CompGetGizmosExtra` | Fits if a held plan was "helped" by hand from the wrong silo, which nothing on screen warned against |
| 3 | **A load never noted reads as the plain satellite.** Our refuel patch notes the item only through `CompRefuelable.Refuel(List<Thing>)`. Fuel added any other way (dev mode's fill, another mod) is unnoted, and the silo launches its default payload | `CompPhobosLauncher.LoadedPayload` and `Launch`, `src/PhobosFramework/Space/SpaceLaunch.cs` | Possible, but rarer |
| 4 | **A plan matches by kind only.** Parts fitted to the satellite are not kept by the plan, so two linear satellites with different parts are one to it | `SpacePlannedLaunch` | A wrong *package*, if not a wrong kind |

**Not a way:** a planned launch from a silo holding another kind does not go up; it is refused and waits a day (`Refusal` in
`WorldComponent_PhobosSatellitePlans`). Way 1 goes on [the mistakes page](../../modding/mistakes.md#a-building-loaded-with-whichever-item-comes-first).

##### What it builds, file by file

Business logic in services, the window only reads and delegates (the root's rule). Kit pieces go in the Framework, the Radio's words and
its silo in the Radio.

| Row | File | What changes |
| --- | --- | --- |
| LC1 | `src/PhobosFramework/Space/SpaceLaunch.cs` | `CompPhobosLauncher` gains a **pad number** and an optional **name**. The number is given the first time the launcher is seen on its map (spawn or load): the lowest number no other launcher of that map holds. It is saved under a new key, and never changes while that launcher stands [O, card `lc-s1-pad-number`]. The name is set by a **Rename** button (the game's `Dialog_Rename`, the comp implementing `IRenameable`). `PadLabel` gives "3" or "3 · Gamma". Saved keys: `numberSaveKey` and `nameSaveKey` on the props, defaulting to `PhobosLauncherNumber` and `PhobosLauncherName`, so no older save or other mod's launcher is touched |
| LC1 | same | The number drawn over the pad on the colony map (`DrawGUIOverlay`), only while the silo is selected or the planner is open. Nothing drawn otherwise |
| LC1 | `src/PhobosRadio/Space/SatellitePlans.cs` | The plan's letter, its hold message and the gone message name the pad: "silo 3 at Amber Eyrie" |
| LC2 | new `src/PhobosRadio/Space/SiloLines.cs` (a service) | `SiloLines.Line(Building)`: number and name, what it holds and its parts, whether the load was noted or reads as the default, what it takes (LC6a), and the refusal's words if it cannot launch now. The planner's silo menu shows one row each, greyed with the reason when it cannot launch, never hidden |
| LC3 | `SatellitePlans.cs` (`SatelliteChoices`, `TrialSatellite`) | `SatelliteChoices.SiloFor(kind)`: the lowest-numbered silo holding that kind, else null. A new trial starts on a silo that holds something, with the kind it holds. `SetKind` moves the silo to one that holds that kind when there is one. `SetSilo` sets the kind to what the silo holds. With none holding the chosen kind, the trial keeps the player's choice and its silo button says "none holds this" in amber |
| LC4 | `src/PhobosFramework/Space/SpacePlans.cs` | `SpacePlannedLaunch` gains `fitted`, the Def names of the parts, saved under `protected virtual string FittedKey`, defaulting to `PhobosSpaceLaunch_Fitted`. It is a new property, so `SpaceLaunchKeys` keeps its constructor and other mods built against it still load (the [stability](../../modding/stability.md) promise). **Unknown and none are kept apart**: an older plan has no such key, loads as `null`, and matches any package of its kind, as today; a new plan for a satellite with nothing fitted saves an empty list, and matches only one with nothing fitted. A plan made while its silo does not hold its kind saves `null` too, since there are no parts to read. A new Framework function, `SpacePlans.Matches(CompPhobosLauncher, item, fitted)`, decides a match for both the refusal and the warning (LC5), and `lc-s2`'s match can reuse it. Parts must match exactly [O, card `lc-s1-parts-match`]: the same kind with the same parts, and a mismatch says which parts differ |
| LC4 | `SatellitePlans.cs` (`Plan`) | Planning from a trial saves the parts the trial's silo holds now |
| LC5 | `SiloLines.cs`, `Window_SatellitePlanner.cs` (`DrawPlans`) | `SiloLines.Mismatch(PlannedLaunch)`: null, or "silo 1 holds a telescope, wants a linear satellite". The plan's line shows it in amber, with a button for each silo that does match ("Move to silo 4"), which re-points the plan through a service call. Worked out when the Plans view is drawn, for each plan's one silo: a few plans, a few reads. The daily message stays, naming the pad |
| LC6a | `CompSatelliteSilo.cs`, a new patch in `src/PhobosRadio/Space/` | A **Load** button: "any satellite" or one kind, saved under `PhobosSiloTakes` (null is "any", which every existing silo loads as). A postfix on `RefuelWorkGiverUtility.FindBestFuel` returns nothing for a silo whose choice the found satellite is not, and searches again for the chosen kind alone. No other mod in the owner's list patches `FindBestFuel` [tool: `query-patches.py who "RefuelWorkGiverUtility.*"`: only `CanRefuel` is patched, by two Vanilla Expanded mods and Prison Labor]. Built in this slice [O, card `lc-s1-silo-load`]. **Checked in the game's code** [code]: `FindBestFuel` is private, so the patch names it by text; it takes the closest allowed item to the hauler, by the Def's filter alone. When it finds nothing, `CanRefuel` gives a reason naming every satellite in the filter, so a silo with a choice set needs its own reason, naming the kind it takes |
| LC6b | `src/PhobosRadio/Space/Satellites.cs` (`Launch`) | One `Log.Message` line for each launch, as LC6b says. The caller says why it launched, so the line can say "by plan", "by the silo's button" or "by another mod" |
| all | `mods/PhobosRadioFramework/Common/Languages/English/Keyed/` | The new words: pad labels, the menu's rows, the mismatch, the Load and Rename buttons, the "none holds this" line. The log line stays in English, since the log is for us |

**The order to build it in:** LC6b first (the log line, so the owner's next launch is traced), then LC1 and LC2 (seeing), LC6a (choosing),
LC3 and LC5 (the planner using them), LC4 last (the only save-format change, beside the old keys).

**For other modders:** the pad number and name, `SpacePlans.Matches` and `FittedKey` are kit pieces, each with a "For modders" line in the
Framework's changelog and a line in [the satellite kit's record](../archive/satellite-kit.md). `SiloLines` and the Load button are the Radio's.
**What a next game would need:** the numbering and the match are game-free; the hauler's search and the map label are RimWorld's.

**Cost** [A, to be measured by the radio's rule]: nothing new per tick. The pad number is given once per launcher. The map label is drawn
only while a silo is selected or the planner is open. The menu and the mismatch are worked out while the planner is open, for nine silos
and a few plans. The refuel postfix costs one comp lookup each time a hauler looks for fuel for any building, as our refuel prefix already
does, plus a second search only for a silo with a choice set.

**Saves:** safe to add mid-game. New keys only, beside the old: an older silo gets a number on load and takes "any satellite"; an older
plan's parts are unknown (`null`), so it matches by kind. Removing the Radio drops the keys, as the game drops any unknown key.

**Settings:** none added, removed or changed.

**Tests for the owner, once built** (each a row in the test list then): the menu shows nine numbered silos with what each holds; a new
trial starts on a silo holding its kind; a plan from a silo holding something else shows amber at once and offers the right silo; a silo
set to "linear satellite" is filled only with linear satellites; a launch writes its line in `Player.log`.

##### lc-s1, as built

Radio 0.535.0 and Framework 0.842.0, 21 Dec 2026. Test rows 2926 to 2930. The plan was checked against the code first and held; what it left open or
what was built otherwise:

- **A silo that cannot launch now is grey in the menus and says why, but may still be picked** [A, for the owner to revise]. A plan is for a
  later hour, so ten minutes of lightning now must not refuse it.
- **The number needs `drawGUIOverlay` on the silo's Def**: the game asks only such things to draw over the map. It shows on every silo while
  any one is selected, so they can be told apart.
- **Numbers are given in the order built**, by the game's thing numbers, the first time one is asked after an older save loads, and at once as
  a launcher is built. A launcher that arrives on a map with a number held there (aboard a gravship) takes a new one.
- **"Move to silo" offers only silos of the same home** [A], where the orbit stays the same. Up to four are buttons; more are one menu.
- **An empty silo also shows amber**, saying it is empty, and that it takes another kind where it does.
- **Choosing a load calls off a hauler already on the way with another kind.** A satellite already inside stays.
- **The no-fuel reason is a second postfix**, on `CanRefuel`: the game writes its own reason after `FindBestFuel` returns.
- **The mismatch is read with the Plans view**, at most every 250 ticks and after each move, not every frame.
- **A plan's parts are also unknown when the load was never noted**, since an unnoted load's parts are not known either.
- **A satellite from a boat's launch tube writes a log line too.**

**For `lc-s2`:** `SpacePlans.Matches(launcher, item, fitted)` and `Fit`; `CompPhobosLauncher.PadNumber` and `PadLabel`; the silo's chosen load is
`CompSatelliteSilo.Takes`, set by `Choose(kind)` (null: any). `SatelliteChoices.SiloFor` finds the lowest-numbered silo holding a kind.

**Not measured yet:** the cost above is reasoned; a recording with the planner open is still owed from [the planner's record](../archive/satellite-planner.md).

### Part B. One launch point, one mission (`lc-s2`)

In D'thorga Framework's core, so every launcher of ours and of other modders reaches the screen through one description.

| # | Row | What it is |
| --- | --- | --- |
| LC7 | **A launch point** | Anything that launches says five things: where it is (a tile, which may change), what it holds (an item and its fitted parts, or nothing), what it can take (its load kinds), why it cannot launch now (an ordered list of checks, each passed or not, with its words), and how to launch. The silo's launcher part, the bay and each of the boat's tubes each give this; another mod's launcher gives it by adding the part or its own class |
| LC8 | **A mission names a package and a place, never a pad** [O, card `lc-plan-binds`] | What goes (item and parts), from where (a home, or a hull), when, and what it is for. At its time the screen takes any ready point there that holds the package. All silos on a home share a tile, so the orbit is the same whichever serves. The player may still pin a mission to one pad |
| LC9 | **Mission kinds** | Orbit (heading or slot; today's planned launch), strike (a target; two keys still asked at the time), defence readiness (a bay kept loaded with interceptors), landing party (the boat's chamber). A kind is a Def with a worker, so another mod adds one in XML and a class |
| LC10 | **The match is worked out, never rolled** | Which point serves a mission follows from what each holds and whether its checks pass: the lowest-numbered ready point that holds the package. Honest data, by the shared rule |
| LC11 | **A mission may ask for its load** [O, card `lc-load-order`] | When no point there holds the package, the mission asks haulers to load the nearest free one, through the Framework's topping up, as a launch bay is kept loaded today (`PhobosTopUp_LaunchBay`), behind the same "top up machines" setting. The pad tile shows "loading for" and the mission |
| LC12 | **A hold does not cost a day** [O, card `lc-hold-retry`] | A mission held at its time (weather, power, propellant, the load on its way) goes when the hold clears, within a limit the player sets on the mission: 6 hours by default [authored]. Past it, it waits for the same time the next day, as today. Launching later only moves the passes later in the day (SPL9), so little is lost |
| LC13 | **A tube-launched satellite takes its mission's heading** [O, card `lc-tube-heading`] | The boat's satellite is an orbit mission like any other, so its heading is planned. This ends the random heading [her tubes](../archive/strategic-submarine-tubes.md#as-built) records as an exception. Fired by her own button, with no mission, it stays random, as a silo's own button does |
| LC14 | **Saves and names** | `PlannedLaunch` becomes the orbit mission, loading from its present keys; its silo becomes the pin. `SpacePlannedLaunch` and `WorldComponent_PhobosSpacePlans` stay, marked obsolete, until the next first-number version, as [stability](../../modding/stability.md) promises. The silo's saved load is untouched |

**The four questions.** Lets the player plan what goes up and from where, and leave the pad to the colony. Stops a mission
launching anything but its package. Changes a silo from the thing planned to a place a plan uses. Noticed by: haulers, who load
for a mission; the letters and messages of every launch; other mods' launchers, which appear on the board.

#### lc-s2, planned

Planned from the code as it stands, beside `lc-s1`'s plan, which it builds on [code]. **Built since** ([as built](#lc-s2-as-built)). Six questions the cards above did not settle were cards `lc-s2-*`, **answered by the owner on 21 Dec 2026**, five as the agent leaned
and one against it (`lc-s2-load-after`); [their answers](#lc-s2s-cards-answered) follow the table.

**What it takes from `lc-s1`** (from that slice's planner, 20 Dec 2026): the pad numbers (LC1), a plan's fitted parts saved under
`SpacePlannedLaunch`'s own key (LC4), the Framework's match `SpacePlans.Matches(launcher, item, fitted)`, and the per-silo chosen load
(LC6a). So `lc-s2` comes after `lc-s1`. The owner's answer to card `lc-s1-silo-load` keeps LC6a in `lc-s1`, so LC11a finds it built.
`SpacePlans.Matches` takes a launcher part, so a tube (LC7b) is matched by kind alone.

| # | Row | What it is |
| --- | --- | --- |
| LC7a | **The launch point is an interface in the Framework's core** [A] | `IPhobosLaunchPoint` in `Phobos.Framework.Launch`: its tile, its number and name (LC1), what it holds (a Def and its fitted parts' Def names), what it can take, its checks in order, and a launch for a mission. `CompPhobosLauncher` gives it, with its checks in the order `Block()` asks them (on the ground, loaded, fuelled, power, roof, weather) [code]; `CompPhobosLaunchBay` gives it, with its refusal and later its keys. `CompPhobosLaunchTubes` gives one point for each tube, from D'thorga Vehicles, since the core cannot name a vehicle |
| LC7b | **A tube holds a kind, not a package** [code] | Her tubes keep their loads as Def names and counts, so nothing fitted goes up from a tube. A mission's parts are matched only by a silo; from a tube, the kind alone matches, and the board says so |
| LC7c | **Points are found from a register, never a search** [A] | Each map keeps a list of its launch points, added as one spawns and dropped as it goes; a hull's points come from the hull itself. Nothing scans a map |
| LC8a | **A mission is saved in the Framework** [A] | `WorldComponent_PhobosMissions` keeps `PhobosMission` entries: its kind (a Def), the item and its parts, where from (a home's map, or a hull), a pin (a launch point, or none), its time, its order and its hold limit. An orbit mission adds its heading or slot. With the Radio removed, an orbit mission's item is gone, and the entry is dropped on load as the planner's are today |
| LC9a | **`lc-s2` builds the kind Def, its worker and one kind: Orbit** [O, card `lc-s2-kinds`] | `PhobosMissionKindDef` with a `MissionWorker` class: what a point must hold, what its checks add, and the launch. Strike comes with `lc-s6`, which also adds its keys at the time (card `lc-strike-missions`); the landing party with `lc-s7`. Defence readiness is a bay kept loaded already (its "keep loaded"); as a mission it waits for the board |
| LC10a | **The match, in order** | A pinned mission takes its pin or nothing. Otherwise: every point of its home or hull that holds its item with its parts (`SpacePlans.Matches`), whose checks pass, lowest number first. **Parts unknown and nothing fitted are two different things** (LC4, from `lc-s1`'s plan): a plan from before `lc-s1` has its parts unknown (null), and matches any package of its kind; an empty list matches only a package with nothing fitted. A mission saves and carries over the two apart |
| LC11a | **A silo is loaded as fuel, so a mission sets its chosen load** [code; A] | A satellite silo takes its load through its refuelable comp, which ordinary refuelling fills (`CompPhobosLauncher.LoadedPayload` reads the fuel); the Framework's topping up fills only bays (`PhobosTopUp_LaunchBay`). So LC11 sets the silo's chosen load, `lc-s1`'s LC6a, on the lowest-numbered empty silo of its home whose chosen load is "any", and refuelling brings it. A silo whose load the player chose is never changed. **Only while "Top up machines" is on** [O, card `lc-s2-load-gate`]: with it off, the mission says no pad holds its package, and the player loads by hand. **After the launch the silo keeps the mission's kind** [O, card `lc-s2-load-after`, against the lean of "back to any"], so the next satellite of that kind goes there too, and the silo's Load button shows it as any choice of the player's would be; from then on a mission treats it as the player's own choice and never changes it. A bay is asked through its own chosen load and "keep loaded" (`CompPhobosLaunchBay.Choose`), with strikes, in `lc-s6` |
| LC12a | **A hold, worked out** [A] | At its time a mission that finds no ready point notes when its hold began and its reason. Each look after (every 250 ticks) it tries the match again; past its limit it moves to the same time the next day, as today. Its message comes once as the hold begins, and once as it launches or gives up, never at every look. **The player sets the limit with a button on the plan's line** in the present planner's Plans view [O, card `lc-s2-limit-where`]: 0, 2, 6, 12 or 24 hours, 6 by default; the new screen takes it over in `lc-s5` |
| LC13a | **A heading for the tube's satellite** [code; A] | `OrbitLoads.PutUp` stays as it is, since [stability](../../modding/stability.md) keeps the kit's public names; a second hook beside it takes a heading and a slot, and an orbit mission fires a tube through it. From a hull, the mission's tile is where she is at the time, checked then; her patrol box is `lc-s7`'s (LC28). Her own button still calls the first hook, with a random heading |
| LC14a | **The carry-over** [A] | As a save loads, the Radio's planner hands each of its planned launches to the missions as an orbit mission: its kind, its parts (LC4), its heading or slot, its time and order, and its silo as the pin, then empties its own list. Its planned places stay the Radio's. `SpacePlannedLaunch`, `WorldComponent_PhobosSpacePlans` and the Radio's planned launch are marked obsolete and keep their saved names. The present planner's Plans view reads the missions until `lc-s5` replaces it. **A pin whose silo holds another kind is dropped as it carries over** [O, card `lc-s2-carry-pin`]: that plan goes by home and package, and its line says it was unpinned and why; a plan whose silo holds its package stays pinned. So the owner's plan for a linear satellite, pinned to a silo holding a telescope, goes from a silo holding a linear satellite |
| LC14b | **New public names, promised with the screen** [O, card `lc-s2-names`] | `IPhobosLaunchPoint`, `PhobosMissionKindDef`, `MissionWorker`, `PhobosMission` and the missions' component. Another mod's launcher reaches the board through them. They are promised on [the stability page](../../modding/stability.md) in `lc-s5`, once the screen uses them, as the kit map's are (card `lc-kit-map-names`) |

##### lc-s2's cards, answered

By card in D'thorga Companion, 21 Dec 2026 [O]. Every option offered is listed; the agent's lean is marked (lean).

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-s2-kinds` | Orbit alone (lean) · Orbit and strike · All four kinds at once | **Orbit alone** | LC9a as written |
| `lc-s2-load-gate` | The "Top up machines" setting (lean) · Always · The silo's own refuel switch | **The "Top up machines" setting** | LC11a: off, a mission only says no pad holds it |
| `lc-s2-load-after` | Back to "any" (lean) · Keep the mission's kind · Back to "any", unless another mission wants that kind | **Keep the mission's kind** | LC11a rewritten: the silo keeps the kind, and counts as the player's choice from then on |
| `lc-s2-limit-where` | A button on the plan's line (lean) · 6 hours for every mission · A figure in the rules | **A button on the plan's line** | LC12a: 0, 2, 6, 12 or 24 hours |
| `lc-s2-carry-pin` | Unpin it only when the silo holds something else (lean) · Keep every pin · Unpin every carried-over plan | **Unpin it only when the silo holds something else** | LC14a: the owner's own plan is unpinned as it carries over |
| `lc-s2-names` | With the screen, in lc-s5 (lean) · At once, with lc-s2 · Only when you say | **With the screen, in lc-s5** | LC14b |

**Cost** [A]: nothing with no mission. With some, the look every 250 ticks reads only missions whose time has come, and for each
the register of its home: for nine silos, nine reads of `Block()`, as the Plans view's launch already makes. The register costs a
list add as a point spawns.

**Risk and settings**: no setting of ours is added, removed or given a new default. A mission loading a silo is the low risk the
record already grades.

#### lc-s2, as built

22 Dec 2026, Framework 0.846.0 and Signals and Society 0.537.0. Rows LC7 to LC14b as planned, except where a line below says otherwise.

| Rows | Where |
| --- | --- |
| LC7, LC7a, LC7c | `src/PhobosFramework/Launch/LaunchPoints.cs`: `IPhobosLaunchPoint`, `LaunchCheck` and the register, one list a map. Silos in `Space/SpaceLaunch.cs`, bays in `Launch/CompPhobosLaunchBay.cs`, tubes in `PhobosFramework.Vehicles/Systems/CompPhobosLaunchTubes.Points.cs` |
| LC8 to LC9a, LC14 | `src/PhobosFramework/Launch/Missions.cs`: the missions, their kind Def, the orbit worker and the world component that keeps them |
| LC10 to LC12a | `src/PhobosFramework/Rules/MissionRule.cs`, free of the game and unit tested: which pad serves, when a hold begins, ends and gives up, which pad is asked |
| LC13a | `OrbitLoads.PutUpAimed`, set by the Radio (`Satellites.LaunchFromTubeAimed`) |
| LC14a | `WorldComponent_PhobosSatellitePlans` hands its launches over at its first tick, or as the planner opens |

**Agent choices, for the owner to revise** [A]:

- **A trial may start from a home or a boat.** The present planner's From menu gained "any silo at" a home, and each boat with a satellite in a
  tube; without it LC13's planned heading could not be reached before `lc-s5`. An open trial follows the boat as she sails.
- **A load is asked for up to a day before the window, and only with "Launch at the window" on.** A plan that only reminds asks for nothing.
- **A mission asks one pad only**, and no second while that one holds the kind with other parts. Two missions never count on one pad. A silo
  whose refuelling the player switched off is not asked.
- **Haulers bring only a package with the parts planned** to a silo a mission asked; without this, any package of the kind would come.
- **A plan whose silo is taken down goes to any silo of its home**, and says so once.
- **Carried over: unpinned also when the silo holds the right kind with other parts.** A pinned silo that is empty stays pinned.
- **A 24-hour limit holds straight on into the next day**, with one message a day, since the next window has come by then.
- **Bays have a number, shared with the silos of their home, and no name to give yet.** A bay takes no mission until `lc-s6` brings strikes.
- **The letter's hours stay the Radio's setting**, handed to each mission.

**For `lc-s5` and later:** `LaunchPoints.On(map)`, `Of(hull)` and `Checks()` are what the board draws; `WorldComponent_PhobosMissions` is the
timeline's list. The names are promised with that slice (LC14b).

**Not measured yet:** what the look every 250 ticks costs with plans waiting.

### Part C. The screen, beside the globe (`lc-s5`, and `lc-s6` for strikes)

| # | Row | What it is |
| --- | --- | --- |
| LC15 | **A panel at the side of the world map** [O] | Opened from a silo, a bay, a satellite, the boat, and a button on the world map. It takes the right-hand side, full height; the globe keeps the rest and stays clear of text |
| LC16 | **A window at the edge, and a short tab that opens it** [O, card `lc-panel-form`: "Both", not the agent's lean of the window alone] | **The window**: a `KitPanel` that sets its own place, with nothing patched. **The tab**: on the world's info pane, for a selected silo, satellite or boat, a short summary (what it holds or carries, its lamps, its next mission) and a button that opens the window; a `KitWorldTab`, the game's own kind of tab, so nothing is patched for it either [A for what the summary holds]. In the owner's list eleven mods patch `WorldInterface` (Combat Extended, Rim Embark, Smart Odyssey and eight aircraft mods' range rings), two the world's inspect pane's size and place (UI Rethemed) and two its gizmos (UI Rethemed, Worldbuilder) [tool: `query-patches.py who "WorldInterface.*"` and its neighbours, 20 Dec 2026]. A window of our own collides with none of them. The tab sits in the info pane UI Rethemed resizes, so its height is the kit's, kept above the pane as `KitWorldTab` already does [code] |
| LC17 | **The pad board, from the colony map too** [O, card `lc-colony-board`] | The same board in a narrow window, opened from any launch point's button without leaving the map: enough to see what is loaded, what holds, and what launches next |
| LC18 | **Two maps, side by side** [O] | The game's globe, with tracks, footprints, reach rings and the trial's ghost (`SpaceGlobe`, `KitGlobe`); and in the panel a flat map of the whole planet, the kit map of part E2, with the same marks, as a ground-track strip. A click on either selects the same thing |
| LC19 | **The pad board** | A tile for each launch point, grouped by home or hull: its number and name, what it holds with its parts, its lamps (LC20), its propellant, and the mission it serves next with its time. A click selects the point and shows its missions; a second jumps to it |
| LC20 | **Go or no-go lamps** [A] | The launcher's own checks, in the order the code asks them (`LaunchBlock`: on the ground, loaded, fuelled, power, roof, weather), each a lamp: green, amber while a hold is counting down, red. The reason is in words beside the first red one, never in a tooltip alone, and never by sound alone. A bay adds its keys; a tube adds depth, steady and fix (LC27) |
| LC21 | **One timeline** | Lanes on one strip of time from now: each mission at its time with its hold limit as a tail, each hold as a hatched span with its reason, each satellite's worn-by day, and for the chosen place its cover. One day by default; three, ten and sixty days by buttons |
| LC22 | **Orbit, as one flow** | The six views become four steps down the side (`KitSteps`): **What for** (a place and a need, or a satellite to replace), **What** (a package: the kinds the homes hold first, each with its parts and how many are loaded), **Where to** (heading or slot, with the cover it gives and one best time, the other times behind a button [O, card `lc-windows`]), **When** (the mission, its limit, its order). Cover and the fleet are the timeline and the board, no longer pages. **The present planner is replaced outright** [O, card `lc-old-planner`]: its button opens this screen, and its saved plans and planned places carry over. **Players read "Launch control"** on its button and title [O, card `lc-name`] |
| LC23 | **Strike and defence** (`lc-s6`) | Strike silos and their loads on the board; a target picked on either map shows the reach ring, the flight time and the warning the target's radar would have, all from sums already made (`BallisticRule`, `MissileCruiseRule`). Interceptor silos show ready or not and the radar they wait on. **A strike may be planned for a time, and always needs its keys turned then** [O, card `lc-strike-missions`]: even with "Two keys to launch a strike" off, a planned strike waits for one colonist at the panel, and never leaves by the clock alone |

**Keys.** Every step by the keyboard: arrows turn the heading and move the time as today, Tab moves between steps, Enter
plans, and the arrows choose a pad on the board (no number keys: the game takes 1 to 3 first, card `lc-s5-number-keys`). The owner prefers the keyboard.

**The four questions.** Lets the player see every launcher, load and plan at once, beside the world they launch over. Stops
nothing new. Changes four pages and a guess into one flow. Noticed by: nobody outside the screen; it only shows.

#### lc-s5, planned

Planned on 22 Dec 2026 by a planning session, from the code as it stood at `f4fd85502`, after `lc-s2`, `lc-s3` and `lc-s4` were built.
**Built since, on the owner's go of 22 Dec 2026** ([as built](#lc-s5-as-built)). Seven questions the earlier cards did not settle were cards `lc-s5-*`; **the owner answered all
seven on 22 Dec 2026** (table below). Six took the lean; `lc-s5-flat-map` chose the strip, and the plan below now follows it.

##### lc-s5: read this first

- **The kit map is not a strip** [code]. The mock-up drew the whole planet as a wide strip, longitude across and latitude up (LC18's
  "ground-track strip"). The kit map (`KitMapPicture`, `FlatMapRule`) draws the planet round a middle, each place at its true distance and
  direction from it (the azimuthal equidistant projection); the whole globe fits, with the far side squeezed to the rim. Centred on the
  launch home, that has two gifts: **a heading is a straight line out of the middle**, and a reach is a circle. A strip would be a second
  projection in the kit, and the code guard `flat-map-of-the-planet` refuses a second painted map. **The owner chose the strip** [O, card
  `lc-s5-flat-map`, 22 Dec 2026: "A strip, as the mock-up"]. So the strip is built **inside `KitMapPicture`, as a second layout of the one
  painted map** (longitude across, latitude up, the tiles placed by a new pure rule beside `FlatMapRule`, with tests), chosen by the caller;
  the guard then needs no change, since it refuses `FlatMapRule.Night` only outside `KitMapPicture` [A]. Tracks read as waves across it, a
  heading is no longer a straight line, and lines are cut where they cross the strip's east and west edges as they are at the torn far side.
- **420 px will not hold the screen** [code]. `KitEdgePanel` wants 420 px by default. A day's lanes take a 120 px label column
  (`KitTimeLanes.LabelWidth`), a pad tile is at least 180 px wide and 142 px tall (`KitBoard.LeastTileWidth`, `KitPadTile.Height`), so nine
  silos at two columns are five rows, about 760 px, before the map or the steps. **The panel asks for 640 px** [A, authored], three tiles
  across; the kit already never gives it more than 40% of the screen (`EdgePanelRule.MostShare`): 1,100 px of room on the owner's screen
  (3440 wide at an interface scale of 1.25), 768 at 1920, 512 at 1280. Card `lc-s5-layout`.
- **The game's speed buttons take the keys 1, 2 and 3 before any window sees them** [code]. `UIRoot_Play.UIRootOnGUI` draws the map's and
  the world's own controls (`GlobalControls`, `WorldGlobalControls`, through `GlobalControlsUtility.DoTimespeedControls` to
  `TimeControls.DoTimeControlsGUI`, which uses the key) before `windows.WindowStackOnGUI`. So `KitBoard`'s number keys can never pick the
  first three tiles: they change the game's speed instead. The Fleet tab's Board view (`lc-s4.2`) had the same fault; on the owner's answer
  to card `lc-s5-number-keys` (22 Dec 2026, "No number keys"), Framework 0.846.2 took the number keys out of `KitBoard`.
- **The arrow keys move the camera as well** (found in `lc-s4.1`). `preventCameraMotion` is read again every frame
  (`WindowStack.WindowsPreventCameraMotion`, read by `CameraDriver` and `WorldCameraDriver`) [code], so a window may set it only while the
  mouse is over it. Card `lc-s5-arrows`.
- **A silo is never selected on the world map** [code]: it is a building on a colony's map. So LC16's short tab "for a selected silo"
  sits on its home instead: any map's place with launch points on it, as the place tabs already do (`WITab_PhobosPlace`, put on every
  kind of place that holds a map at start-up) [A].
- **The present planner shows nothing at all until something is in orbit** [code]. `Window_SatellitePlanner.DrawBody` stops with "none"
  when no satellite of ours and no watcher is known, so a colony's **first** satellite cannot be tried or planned there; only the silo's own
  button launches it. The new screen opens on its pads, whatever is in orbit.
- **A lamp has no short name to show, and a tile no bar to fill** [code]. `LaunchCheck` holds an id (`NotLoaded`, `Weather`) and its
  reason, and the launch needs (`IPhobosLaunchNeeds`: propellant) say only ready or not. These names are on trial until this slice, so
  this slice adds what the board needs **before** promising them (LC14b): a label on each check, and a share for each need.

##### lc-s5's cards, asked

Asked on 22 Dec 2026 in `config/decisions.json`; **all answered by the owner the same day** and removed from the file. Every option
offered is listed; the agent's lean is marked (lean), the owner's answer in bold.

| Card | Options | What the answer does |
| --- | --- | --- |
| `lc-s5-flat-map` | Round the launch home, whole planet in view (lean) · **A strip, as the mock-up** · No flat map | LC18 below: the flat map is a strip, a second layout inside `KitMapPicture` |
| `lc-s5-layout` | **Timeline on top, then Pads or Plan a launch** (lean) · Everything in one long scroll · Everything at once, wider | LC21 and LC22 at 640 px, as written |
| `lc-s5-colony-board` | **Change with the view** (lean) · Close when its view is left · Stay as it was opened | LC17 as written below |
| `lc-s5-arrows` | **The panel's while the mouse is over it** (lean) · Always the panel's while open · Both, as the old planner | The keys paragraph below |
| `lc-s5-number-keys` | **Answered 22 Dec 2026: no number keys**; arrows and Enter (Framework 0.846.2) | The keys paragraph below |
| `lc-s5-world-button` | **In the small buttons at the world map's foot** (lean) · No button of its own · On the bottom bar after all | LC15 as written below |
| `lc-s5-one-go` | **One session, one version** (lean) · Two pieces, two sessions | The order to build it in, as written |

##### What the screen is

```mermaid
flowchart TB
    subgraph world [On the world map]
        globe[The game's globe: tracks, footprints, the trial's ghost, reach rings]
        subgraph panel [Launch control, at the right edge]
            lanes[One timeline, always at the top]
            line[The mission chosen: its line and buttons]
            views{Pads or Plan a launch}
            views --> board[The pad board, grouped by home and boat]
            views --> steps[Four steps: What for, What, Where to, When; the flat map in Where to]
        end
        tab[Short tab on a home, a satellite or a boat] -->|Open| panel
        worldbutton[A button among the world map's own] --> panel
    end
    subgraph colony [On a colony's map]
        narrow[The same window, narrow: that map's pads only]
    end
    silobutton[A launch point's button] --> narrow
    narrow <-->|the view changes| panel
```

##### What it builds, row by row

Business logic in services, the window only reads and delegates (the root's rule). What another game or mod would also need goes in the
Framework; what is satellites and words goes in the Radio.

| Row | What it builds | Where |
| --- | --- | --- |
| LC15 | **One window, `Window_LaunchControl`**, a `KitEdgePanel` at the right edge, 640 px wide [A]. Opened from: every launch point's button (silo, bay; the boat's comes with `lc-s7`), each satellite's button, the passes window's button, the short tab (LC16) and a button among the world map's own small buttons at its foot [O, card `lc-s5-world-button`]. **Players read "Launch control"** on every one [O, card `lc-name`] | new `src/PhobosRadio/Space/Window_LaunchControl.cs`; the world button through the Framework's existing hook on the game's play settings row (`TerritoryView` already adds its toggle there), made a short list other mods may add to, so no second patch is written |
| LC16 | **The short tab**, a `KitWorldTab` titled "Launch control", on a home with launch points, on a satellite of ours, and on a boat with launch tubes [A]: what it holds or carries (a home: its pads by number, each with what it holds and its worst lamp; a satellite: its kind, battery and worn-by day; a boat: her tubes' loads), its next mission with its countdown, and **Open launch control**. Nothing patched: it is put on the Defs at start-up as the place tabs are | new `src/PhobosRadio/Space/WITab_PhobosLaunchControl.cs` |
| LC17 | **The narrow board on a colony's map** [O, card `lc-colony-board`]: **the same window**, 420 px wide, showing only that map's pads, with **Plan a launch** going to the world map. **It changes with the view** [O, card `lc-s5-colony-board`]: open it on the world and step into a colony, and it becomes that colony's narrow board; back on the world, the whole panel, with the trial and the chosen mission kept. It closes only by its X | `Window_LaunchControl` (`WantedWidth` read each frame from the view; `KitEdgePanel` already places itself again when its size changes) |
| LC18 | **Both maps** [O]. The game's globe draws the same as the planner's Globe view did, while the panel is open on the world map: every track and footprint, the trial's ghost, the homes and planned places (`SpaceGlobe.Draw`, now from launch control's open window in place of `SatellitePlannerGlobe`). **The flat map** is a `KitMap` in the third step, **laid out as a strip of the whole planet**, longitude across and latitude up, the launch
home's longitude in the middle [O, card `lc-s5-flat-map`; the middle is A], drawing the same marks and lines as the globe (`KitGlobeMark`, `KitGlobeLine`): the trial's two laps and its footprint, each satellite of ours, the homes, the place chosen in step 1. **A click on a mark on either selects the same thing** (`KitGlobe.Select` with the mark's key), and the panel follows it: a home's pads, a satellite's lane | `Window_LaunchControl`; a new `LaunchControlMarks` service in `src/PhobosRadio/Space/` builds the marks and lines once every 250 ticks and on each change of the trial, for both maps; the strip itself in `src/PhobosFramework/Kit/KitMapPicture.cs`, its sums in a new pure rule in the Framework's `Rules/` with tests |
| LC19 | **The pad board**: a `KitBoard`, a group for each home and boat, a `KitPadTile` for each launch point: its number and name as the title; the satellite item's picture; **what it holds with its parts** and what it takes, as short labels; its lamps (LC20); **up to two bars**: propellant (from the launch needs' new share) and, for a boat, her tube's count; and at its foot the mission it serves next, with a `KitCountdown`. A pad a mission is pinned to while it holds another kind is drawn amber with the mismatch in words (LC5, `SiloLines.Mismatch`). **One click selects it and shows its missions on the timeline; a second jumps to it** on its map. Bays show with their keys and loads; they take no mission until `lc-s6` | new `src/PhobosRadio/Space/LaunchBoard.cs` (a service: builds the groups from `LaunchPoints.On(map)` and `Of(hull)`, every 250 ticks while drawn); the window draws |
| LC20 | **Lamps**: each launch point's own checks, in its own order (`IPhobosLaunchPoint.Checks()`), each a `KitLamp` with its label. **Amber while a mission is held on that pad and its limit still runs** [A]: the check that holds it, with "holding" and the time its limit leaves; red otherwise. A check nothing works out yet is "not modelled" (dim, never green; a boat's ice is one, `lc-s7`). The reason is in words beside the first red one, never in a tooltip alone | `LaunchBoard`; the lamp's label comes from `LaunchCheck` (below) |
| LC21 | **One timeline**: `KitTimeLanes` across the top of the panel, always in view [O, card `lc-s5-layout`]. Lanes: **Missions** (each at its time, its hold limit as a tail, each hold hatched with its reason), **the place chosen in step 1**'s cover (all our satellites together, and the trial's own beside it in pale), **one lane for each satellite of ours** (its passes over that place, its worn-by day as a mark; dead ones dim), and **others' recon satellites known to the colony** in red, with their passes over it (the planner's Globe view listed them). One day by default; three, ten and sixty days by the span buttons. **Passes over more than a day repeat the kept day** [code: every lap the settings offer, 1½, 3, 6 and 12 hours, divides a day, and the guide says each day's passes come back at the same times], so a longer span costs no more sums. A click on a mission selects it (below); on a satellite's lane, selects that satellite on the globe | new `src/PhobosRadio/Space/LaunchTimeline.cs` (a service: the lanes, every 250 ticks and on each change of the trial or the chosen place); the window draws |
| LC21 | **The mission chosen**, a block under the timeline: the plan's line as the Plans view had it (package, from where, heading or slot, time), with **Launch at the window**, **Hold up to**, **Any silo** or **Only silo N**, **Move to silo N** where it is pinned to the wrong one, and **Remove**. With none chosen, the soonest mission | `Window_LaunchControl`; every button one call to `WorldComponent_PhobosSatellitePlans` or `WorldComponent_PhobosMissions`, as today |
| LC22 | **The Orbit flow**, four steps down the left of the **Plan a launch** view (`KitSteps`): **1. What for**: every line the Needs view had (homes, ground stations, planned places with their talk and data choices, towns mail is ordered from, aircraft aloft, telescopes, each other mod's need, a home's fast downlink), each with its hours and longest gap and the trial's gain, and **Add a planned place** and **Remove**; picking one chooses the place for the timeline and step 3. **2. What**: the satellite kinds the homes and boats hold first, each with its parts and how many are loaded, then the rest greyed with "none loaded"; and **From**: any silo of a home, one silo, or a boat (the Trial view's menu). **3. Where to**: heading or slot, with **−** and **+**, its inclination, the cover it gives the chosen place, **one best time** and **Other times** behind a button [O, card `lc-windows`]; **Choose the best heading** runs `SpaceWindowSearch` on the budget, with the slow box while it is slow; the flat map. **4. When**: the time, its hold limit and its order, and **Plan it**. **Cover and the fleet are the timeline and the board, no longer pages**. Tab moves between the steps; Enter in step 4 plans | `Window_LaunchControl`; `SatelliteNeeds`, `TrialSatellite`, `SatelliteChoices` and `LaunchWindows` as they are, and the searches through `SpaceWindowSearch` (LC43, built in `lc-s3`) |
| LC22 | **The present planner goes** [O, card `lc-old-planner`]. `Window_SatellitePlanner` and `SatellitePlannerGlobe` are deleted (`Phobos.Radio.UI` is not promised to other modders); every button that opened it opens launch control; its saved plans are missions already (`lc-s2`) and its planned places stay `WorldComponent_PhobosSatellitePlans`' own. **The passes window stays** (the card's answer). The silo's pad numbers show while launch control is open (`CompSatelliteSilo.ShowsPadLabel`) | `src/PhobosRadio/Space/`; `WorldComponent_PhobosWorldCover` draws launch control's globe in place of the planner's |
| LC37 | **Every list on the kit** [O, card `lc-s4-planner-lists`]: the board, the lanes, the steps, the needs and the menus from `KitBoard`, `KitTimeLanes`, `KitSteps`, `KitScroll`, `KitRows.Row` and `KitButtons.ActInRow`, with no hand-laid list of rects | the whole window |
| LC14b, LC44 | **The names are promised** on [the stability page](../../modding/stability.md), the version that ships this slice, once launch control uses them: the kit map and budget (`KitMap`, `KitMapPicture`, `KitMapPainted`, `KitNearestTile`, `KitGlobeLine`, `KitLineKind`, `KitGlobe.Draw`, `KitBudget`, `KitSlowBox`, `SpaceWindowSearch`, `SpaceTrial.TrackAt`); the board's pieces (`KitLamps`, `KitPadTile`, `KitBoard`, `KitTimeLanes`, `KitCountdown`, `KitEdgePanel` and their records); and the launch names (`IPhobosLaunchPoint`, `IPhobosLaunchHull`, `LaunchCheck`, `LaunchPoints`, `PhobosMission`, `PhobosOrbitMission`, `PhobosMissionKindDef`, `MissionWorker`, `MissionWorker_Orbit`, `MissionStanding`, `MissionPads`, `WorldComponent_PhobosMissions`). "On trial" comes off their summaries, the guide and the satellite kit's page | `docs/modding/stability.md`, `docs/modding/ui-kit.md`, `docs/modding/satellite-kit.md`, the code's own summaries |
| LC14b | **Before they are promised, what the board found missing** [A]: `LaunchCheck` gains an optional short `Label` (with none, the kit shows its id), and `IPhobosLaunchNeeds` gains a `Share` from 0 to 1 that a launch point's propellant bar reads, with the kit's own launch needs giving theirs. Both are said in the Framework changelog's "For modders" line, as on-trial names may still change | `src/PhobosFramework/Launch/LaunchPoints.cs`, `src/PhobosFramework/Space/SpaceLaunch.cs` and the needs that implement it |

**Keys** (the owner prefers the keyboard): **while the mouse is over the panel, the arrow keys are the panel's and the
camera stands still** [O, card `lc-s5-arrows`]; with the mouse elsewhere they move the camera as usual: on the board they move the chosen pad and Enter jumps to it; in step 3 left and right turn the
heading and up and down move the time, as the planner's did. Tab moves between steps. **No number keys pick pads** [O, card
`lc-s5-number-keys`, 22 Dec 2026], since the game takes 1 to 3 first; `KitBoard` has none since Framework 0.846.2.

**What becomes of each of the six views**, so nothing the planner showed is lost:

| The planner's view | Where it is now |
| --- | --- |
| Globe (each satellite's kind, height and reach; others' recon satellites with their next pass; the tracks on the globe) | The globe as before, while the panel is open; each satellite's lane on the timeline, its kind, height and reach in its tooltip; others' recon satellites as red lanes |
| Cover (each home and ground station over a day, the gaps, the trial's bar) | The cover lane of the place chosen in step 1, and each satellite's lane over it; step 1 gives every place's hours and gap at once |
| Needs (every line, planned places, other mods' needs, fast downlinks) | Step 1, every line kept |
| Trial (kind, from, heading or slot, time, windows, best heading, what it adds) | Steps 2 to 4; the windows as one best time and **Other times**; the gain in step 1 and on the timeline |
| Plans (each mission's line and buttons) | The Missions lane, the board's tile foot, and the mission chosen under the timeline |
| Fleet (battery, worn-by day, how long after, the soonest first) | Each satellite's lane: its worn-by day as a mark, its battery and "may last N days after" in its tooltip; the tab on a satellite |

##### lc-s5: the order to build it in

The services first, game-free sums in the Framework's `Rules/` with tests where there are any (which lane a repeat falls in, the lamp's
state from a held mission); then the board and the timeline in the window, the tab and the narrow board; then the steps and the flat map (the strip layout in `KitMapPicture` first, with its rule's tests);
then the old planner removed, its buttons moved, the guide, the names promised and their "on trial" taken off. **One session, one version**
[O, card `lc-s5-one-go`], so no version ships with both screens, as the owner's answer to `lc-old-planner` asks.

##### What changes in the files

- **Language** (`mods/PhobosRadioFramework/Common/Languages/English/Keyed/PhobosRadio_Satellites.xml`): the planner's 95 `PhobosSatPlan_`
  keys either stay, where the same words are still shown (the needs lines, the plan line, the heading and slot), or go, with the view
  names; a new file `PhobosRadio_LaunchControl.xml` for the panel's own words. The Framework's lamp labels for its own checks in
  `PhobosSpace.xml` and `PhobosLaunchBay`'s file.
- **The test list**: the planner's seen-in-play keys keep their names where the same behaviour lives on (`radio.satellite-needs`,
  `-trial`, `-windows`, `-plan-added`, `radio.silo-menu`, `-mismatch`, `-plan-moved`), now noted from the new screen; the rows whose words
  name the old views (1959 to 1961: "Press **Planner**", "Cover shows a strip per satellite", "Fleet lists each battery") are answered by new
  rows for the new screen, written with it. New keys: `radio.launch-control`, `-board`, `-timeline`, `-tab`, `-narrow`, `-flat-map`.
- **The start-up screens list** (`config/game-runs.json`): `satellite-planner` becomes `launch-control`, opened through `Window_LaunchControl`.
- **The player guide**: `docs/player-guide/radio-satellites.md`'s Planner section rewritten for launch control; the lines in `radar.md`
  (the boat's satellite) and `radio-mail.md` (towns short of a pass) point at it.
- **The changelogs**: the Radio's and the Framework's, one entry each, with "For modders" lines for the promised names and the two
  additions.

##### Cost [A, to be measured by the radio's rule]

- **Closed: nothing.** The globe draws launch control's marks only while its window is open on the world map, as the planner's Globe view.
- **Open**: the board reads each shown launch point's checks every 250 ticks (nine silos: nine reads of a refuelable, a power comp, a roof
  check over the pad's cells and the weather, as the Plans view does); the timeline reads kept passes (`SatelliteSky.Track`) over one place
  for each satellite, as the Cover view did for every place; the marks are built every 250 ticks and on a change of the trial. The flat
  map paints on the budget (2 ms a frame, 10 ms paused), only while step 3 is shown. The best heading runs on the budget too.
- **The tab** reads its home's board, kept, every 250 ticks while it is open.
- **Recorded before and after** with `scripts/perf.py` on the owner's colony with the planner, then launch control, open on the world
  map over its fleet (ask first); the recording the planner's record still owes is this one.

##### lc-s5: risk, settings and saves

- **No setting of ours is added, removed or given a new default.** The panel only shows and delegates; every button calls what the
  planner's called.
- **Risk: low.** The player can lose nothing a button by hand could not; a fault shows a panel that draws wrong, behind the kit's guard.
- **Saves**: nothing new is saved. The trial and the chosen view live while the window does, as the planner's did. Missions, planned
  places, silos' loads and pad names keep their keys. Safe to add and to remove mid-game.
- **The version**: new functionality in both mods, so the Radio's and the Framework's middle numbers.

##### lc-s5: what a next game would need

The board's sums, the lanes and the lamp states are game-free in the Framework's `Rules/`; the launch point, the mission and the kit pieces
already are, as their records say. A next game draws the same panel with its own widgets, and gives its own place for a world map's button
and a tab.

##### Tests for the owner, once built

Each a row in the test list then: **Launch control** opens from a silo, a satellite, the passes window, the world map's button and a home's
tab; the panel stands clear of the alerts, letters and clock; the board shows the nine silos with what each holds, its lamps and its next
mission; a lightning hold turns one lamp amber with its time left; the timeline shows the plan with its tail and each satellite's passes;
a plan made in the four steps goes up from the right silo; on a colony's map the narrow board shows that colony's pads; the arrow keys turn
the heading with the mouse over the panel, and the camera stays still.

#### lc-s5, as built

22 Dec 2026, Framework 0.847.0 and Signals and Society 0.538.0, on the owner's go of that day ("Go ahead and build lc-s5"). Rows LC15 to
LC22, LC37, LC14b and LC44 as planned, except where a line below says otherwise. Built in a worktree on K: (`worktrees/lc-s5`), since other
sessions' half-done work in the owner's checkout broke the Radio's build there; brought back to the owner's checkout once pushed.

| Rows | Where |
| --- | --- |
| LC15, LC16, LC21 | `src/PhobosRadio/Space/Window_LaunchControl.cs`: the `KitEdgePanel`, 640 px on the world map and 420 px on a colony's map; the camera's arrow keys are held while the mouse is over it |
| LC17, LC37 | `src/PhobosRadio/Space/LaunchBoard.cs`: every launch point by place, read every 250 ticks (boats every 2,500), each a `KitPadTile` with its lamps from `LaunchControlRule.Lamp` |
| LC18 | `src/PhobosRadio/Space/LaunchTimeline.cs`: missions, the chosen place's cover, a lane for each satellite with its wear mark, and others' recon satellites in red; a kept day repeated by `LaunchControlRule.Repeat` |
| LC19, LC20 | The four steps in the window; the flat map is `KitMap` with `FlatMapLayout.Strip`, its arcs and rings from `LaunchControlMarks.ForFlatMap` |
| LC21 | `src/PhobosRadio/Space/WITab_PhobosLaunchControl.cs`: the Launch tab on a home and on a satellite of ours, and the world map's button by `KitWorldButtons` |
| LC22 | `Window_SatellitePlanner.cs` deleted; the silo's, a satellite's, a watcher's and the passes window's buttons, and the globe's draw in `WorldCoverView`, go to launch control |
| LC14b, LC44 | The names on [stability](../../modding/stability.md), with "on trial" off the code's summaries, [the UI kit](../../modding/ui-kit.md) and [the satellite kit](../../modding/satellite-kit.md) |

**Agent choices, for the owner to revise** [A]:

- **A mission is chosen by a click on the timeline's launch lane**; the arrow keys move over the board's tiles, not the missions.
- **No Launch tab on a boat yet**: her tubes show on the board. Both her tab and her own page came with [`lc-s7`](#lc-s7-as-built).
- **The What for step keeps every line the planner's Needs view had**: the fast downlink under each home (RS7) and a line for each other
  mod's need (SK10), and their seen-in-play notes.
- **The planner's words that are still shown keep their `PhobosSatPlan_` keys**; the 49 nothing shows any more are gone, and the panel's own
  are `PhobosLaunchCtl_` in `PhobosRadio_LaunchControl.xml`. Two recon letters now name launch control's timeline.
- **The test list**: rows 2948 to 2950 for the new screen; row 1959's four parts named the old views, so it says it is replaced by 2948
  and its keys are gone. Rows 1960, 1961, 2003 and 2356 keep their keys, now noted from launch control.

**Measured on 22 Dec 2026**, by the owner's recording with launch control open on the world map over the fleet: [its figures](#lc-s9-as-built).

#### lc-s6, planned

22 Dec 2026, planned from the code in the session that built it, on the owner's go of that day ("Go ahead and build lc-s6"). LC23 holds;
these rows say how. Nothing in them changed the build enough to need a card, so each choice below is the agent's, for the owner to revise.

| # | Row | What it is |
| --- | --- | --- |
| LC23a | **A strike is a mission** [A] | A kind of its own beside the orbit one: a missile, a home or one silo, a target and a time. Its letter, its hold and its asking for a load are the missions' own (LC10 to LC12) |
| LC23b | **Its keys** [O, card `lc-strike-missions`; how, A] | At its time the silo calls people to its panel: two with **Two keys to launch a strike** on, one with it off. The strike is held until they turn, never less than two hours, and past its hold it waits for the same time next day. Sleepers are woken; drafted people are never called |
| LC23c | **Aiming it** [A] | The same four steps. A target is picked on the globe or the flat map, and the screen shows the reach ring, the way, the distance, the flight time and the warning the target's own radar would have |
| LC23d | **Interceptor silos** [A] | On the board with a radar lamp and the name of the radar they fire on. They take no plan: they fire by themselves |

**The four questions.** Lets the player time a strike, or several to land together, and see beforehand who will be warned. Stops nothing
they could do before. Changes a strike from a button at a silo into a plan with people in it. Noticed by: the people called from their
beds, and, as before, whoever is struck.

#### lc-s6, as built

22 Dec 2026, Framework 0.850.0 and Signals and Society 0.539.0. Built in a worktree on K: (`worktrees/lc-s6`), since another session's
half-done Framework version was in the owner's checkout.

| Rows | Where |
| --- | --- |
| LC23a | `src/PhobosFramework.World/Launch/StrikeMissions.cs`: `PhobosStrikeMission`, `MissionWorker_Strike`, `IPhobosStrikePoint`; the kind `PhobosMission_Strike` in `Missions.xml` |
| LC23b | `TwoKeys.NeededPlanned` and `CallPlanned`; `CompPhobosLaunchBay.CallKeys` and its keys lamp |
| LC23c | The sums in `src/PhobosRadio/Space/StrikeTrial.cs` and `src/PhobosRadio/Rules/MissileWarningRule.cs`; the steps in `Window_LaunchControl.Strike.cs`; the rings and marks in `LaunchControlMarks.cs` |
| LC23d | `MissileDefence.RadarOn`, given by `RadioMissiles`; the tile in `LaunchBoard.cs` |

**Agent choices, for the owner to revise** [A]:

- **A strike that would start a war asks you when you plan it.** If the target makes peace with you after that, the plan is held at its
  time until you press **Strike anyway**.
- **A plan is dropped, with a message, when nothing is left at its target** or no other faction holds it.
- **Two strikes at one time use different silos and different people.** Two missiles in one silo's time need two silos.
- **A strike's least hold is two hours**, whatever limit is chosen, since someone has to walk there.
- **Only the target's own radar is counted for its warning**: an industrial or more advanced town with a radio, the same towns that
  report flights to us, reaching 8 tiles against an aircraft, as ours are written. A missile is far smaller, and is seen as it clears the
  horizon. High ground is left out.
- **A decoy no longer shows the act-of-war warning**, on the globe or in launch control, since it starts no war (card `tb-decoy-war`).
- **The strike and interceptor silos have the Launch control button** the satellite silo has.
- **Fixed on the way**: the four switches that could be turned on and never off ([the fault](#filters-a-fault-found-on-the-way)).

**Limits.** Nobody in the game acts on the warning yet: no other faction defends against missiles, so it is what they would have.
Other radar stations of the target's faction are not counted. A boat's tubes take a planned strike since [`lc-s7`](#lc-s7-as-built). The reach ring of a missile that reaches more than a quarter of the way round the planet is drawn round the far side.

**Cost.** Nothing with no strike planned beyond one walk over the missions list when a silo's lamps are read. A planned strike costs what
any mission does, and at its time one look over the home's people every 250 ticks until its keys are turned. While a strike's steps are on screen: one distance,
one flight followed in 400 steps and one walk over the world's places, on each change and every 250 ticks.

**What a next game would need.** `MissileWarningRule` knows no game. The rest is RimWorld's: its people, its world and its silos.

### Part D. The boat's page (`lc-s7`)

| # | Row | What it is |
| --- | --- | --- |
| LC24 | **Her tubes are pads** | Eight tiles on the board under her name, each with its load (seven cruise missiles to a tube show as seven), from `CompPhobosLaunchTubes` |
| LC25 | **A launch point that moves** | Her tile is where she is. A trial or a mission from her is worked out from where she will be at its time: her patrol box when she has one (LC28), where she is otherwise, and the screen says which |
| LC26 | **Her standing order** | Shown as a sealed letter on her page: written or not, and when; opened from her own button, never here. Its record: [her tubes](../archive/strategic-submarine-tubes.md), TB17 |
| LC27 | **Her lamps** | Beside the launcher's: depth against launch depth, holding steady, a fix worth having, the two keys, and ice above. Each is a check her rules already make or will ([her tubes](../archive/strategic-submarine-tubes.md), TB13 to TB16); those not built yet show as "not modelled yet" and never as green. **And her damage** (from the session building her hull, 20 Dec 2026; [finding and depth](../archive/submarine-finding-and-depth.md), "What is built", being hit): the water aboard against what her ballast can still lift (`HullHits.WaterKg`, `HullHits.SpareLiftKg`), whether she is holed, her damaged hull limit against launch depth (`CompPhobosSubmersible.HullLimit`), and a tube standing in a shut or flooded compartment. With too much water, or deeper than that limit, she blows her tanks and comes up by herself, which breaks a steady launch: the page warns before it happens [code, as that session reports it] |
| LC28 | **Her mission is a patrol box, or her place now** [O, card `lc-boat-patrol`: "Both"] | With no box drawn, a trial and a plan use where she is, and say so; a plan is checked again at its time. With one: "Be in this stretch of sea, at launch depth, by this time": a box drawn on either map. The screen shows her reach rings from it, the flight time to a chosen target and the warning that target would have. Sailing there is her own orders'; the mission only waits for her |
| LC29 | **Salvo order** | A strike of several tubes shows the order they fire in, decoys first, as her standing order's salvo already does (TB19) |
| LC30 | **Exposure** | After a launch her page says she was loud, and for how long her hunters may place her, from the finding sums' own figures (TB14). Nothing is rolled here |
| LC31 | **Cross-links** | [The submarine's hub](../boats-and-submarines/strategic-submarine.md) and [her tubes](../archive/strategic-submarine-tubes.md) each link here; this record needs from them the tube loads, launch depth, the fix, the keys and the standing order, all built or carded there |

**The four questions.** Lets the player command her tubes from the same screen as the silos. Stops a launch being planned from
where she will not be. Changes her from a hull with buttons to a launch site that sails. Noticed by: her hunters, through the
exposure her own rules already give.

#### lc-s7, planned

22 Dec 2026, planned from the code in the session that built it, on the owner's go of that day ("Go ahead and build lc-s7"). LC24 to LC31
hold; these rows say how. None of them changed the build enough to need a card, so each choice below is the agent's, for the owner to revise.

**Which of her slices are built** [code], as asked before starting:

| Her slice | Built? | Her lamp |
| --- | --- | --- |
| Depth (TB13, the ladder) | Yes, Framework 0.729.0 | Real, in two: at a depth to launch from, and holding steady |
| Being hit (SF18 to SF21) | Yes, Framework 0.833.0 | Real: water aboard, her hull's limit, her tube space |
| Under ice (SF15) | Yes, Framework 0.731.0 | Real. **Nothing stopped a launch under thick ice yet** (TB15): a boat at launch depth may sail on beneath it. This slice adds that check |
| Her fix (SB46, VL19) | **No** | **"Not modelled yet"**, and never green. It stops nothing |

| # | Row | What it is |
| --- | --- | --- |
| LC24a | **Several in one tube** [A] | A tile says how many its tube holds where that is more than one |
| LC25a | **Where a plan from her is worked from** [A] | One answer for satellites, strikes, both maps and her page: the middle of her patrol box where one is drawn, else where she is now. The screen names which |
| LC26a | **When her order was written** [A] | Kept from this version on. An order written before it says that its day is not known. What it says stays on her own button |
| LC27a | **Her lamps are on her page; what stops a launch is on her tubes too** [A] | Depth, holding steady, ice and keys stop a launch, so each tube shows them. The fix and her damage are on her page alone, since they stop nothing by themselves. Damage is amber while it only warns, and red once she is about to come up by herself |
| LC28a | **Her box** [A] | Two corners, clicked on the globe or on the flat map; no dragging. One box a boat, saved with her, and it must hold some sea. **With a box drawn, every plan of hers waits until she is inside it**; removing the box lets them go from wherever she is |
| LC28b | **A strike planned from her** [A] | The strike of `lc-s6` with a boat for a home. At its time two of her crew go to her panel (one with the two-keys setting off), sleepers woken, and it leaves at the next look, about six seconds later at normal speed, so there is time to switch it off |
| LC29a | **A salvo** [A] | From a boat, choose how many of the missile and how many decoys. Each is a plan of its own at one time and target; decoys leave first. The salvo sends one letter and one message, not one for each |
| LC30a | **Her exposure** [A] | From her loudest noise of the last hour: how long ago, how far a typical listener hears it, and until when anyone who heard may still know her place (an hour of noise, then the six hours a hearing at sea lasts). Never whether anybody did hear: her crew cannot know that |
| LC31a | **Ways in** [A] | A Launch tab on her caravan, the Launch control button among her own, and the world map's small button with only a boat to launch from |

**Cost, before building** [A]. Closed: nothing new, beyond two compares for a mission of hers at its look. Open on her page: her lamps every 250
ticks (one walk over her crew for the keys, one over her holed compartments), her box's outline as at most 48 short lines a frame, and one reach
ring for each kind of missile aboard. The middle of her box is found once as it is drawn or loaded. Finding her boats walks the player's pawns,
so it stays once an hour.

**Risk and settings.** No setting is added. A strike still needs people to turn keys. **New**: a launch is refused under ice thicker than her hull
breaks, with **Boats can be trapped under ice** on.

**What a next game would need.** `LongLatBoxRule` knows no game. Her lamps, her box and her exposure reach the screen through one interface
(`IPhobosLaunchBoat`), so any hull that carries launchers gives the same page.

#### lc-s7, as built

22 Dec 2026, Framework 0.852.0 and Signals and Society 0.541.0. Finished in a worktree on K: (`worktrees/lc-s7`), since another session's
half-done power lines kept the owner's checkout from building.

| Rows | Where |
| --- | --- |
| LC24, LC24a | `LaunchBoard.cs`: a tile's pill for how many a tube holds |
| LC25, LC25a, LC28a | `src/PhobosFramework.World/Launch/LaunchBoats.cs`: `PatrolBox`, `PatrolBoxes`; the sums in `Rules/LongLatBoxRule.cs` |
| LC26, LC27, LC30 | `CompPhobosLaunchTubes.Page.cs` answers as `IPhobosLaunchBoat`; `src/PhobosRadio/Space/LaunchBoatPage.cs` puts it in words |
| LC28, LC29 | `StrikeTrial.cs` plans the salvo; `TwoKeys.TurnAboard` and `MissionWorker_Strike` launch it; `MissionWorker.OrderAtOnce` puts decoys first |
| The page | `Window_LaunchControl.Boat.cs`; her box and reach on both maps in `LaunchControlMarks.cs` |
| LC31a | `WITab_PhobosLaunchControl.cs`; `LaunchPoints.ControlButton` for the button among her own |

**Agent choices, for the owner to revise** [A]:

- **Drawing a box sends her nowhere.** Sailing there is your order, and the button's words say so.
- **From a boat you choose the missile, never the tube**: whichever tube holds one launches it. At most 20 missiles and 20 decoys in one salvo.
- **Each launch of a salvo is a plan of its own**, so any one can be removed or changed alone.
- **A target within reach from the middle of her box but not from its furthest corner** is allowed, with a warning in words. Launched
  from out of reach, it would wait.
- **The page lists the next five launches** and counts the rest.

**Limits.**

- **Her fix is not modelled** (SB46), and nothing about where a missile lands depends on it yet.
- **Water aboard stands still while she is at sea on the world map**: flooding is only worked out on a map [code].
- **A boat just built may take up to an hour of the game to show**, or until launch control is opened again: the search for boats walks every
  colonist, animal and vehicle of yours.
- **The page never says that somebody heard her.** Her crew cannot know.

**Cost.** Shut: a list of boats once an hour for the world map's button, and two compares for each mission of hers at its look. On her page:
her lamps, missions and words once every 250 ticks; her box's outline built once as it changes and drawn as at most 120 short lines; a
ring for each kind of missile aboard. Checking a box for sea and finding its middle walk the globe's tiles once, as it is drawn.

**What a next game would need.** `LongLatBoxRule` knows no game. A game with its own boats gives `IPhobosLaunchBoat`'s answers.

### Part E. Kit pieces (`lc-s4`)

New pieces of the UI kit, each with a gallery sample, a line in [the guide](../../modding/ui-kit.md) and a "For modders" changelog line.

| # | Piece | What it is for |
| --- | --- | --- |
| LC32 | **A pad tile and a board** | A tile with a title, a picture, lamps, a meter and a foot line, laid in groups; the launch board, and any screen of machines |
| LC33 | **Lamps** | A row of named checks, each good, waiting or bad, the first bad one's reason in words beside it |
| LC34 | **A laned timeline** | `KitTimeStrip` grown to several lanes with marks at moments, hatched holds, a line for now, and a choice of span |
| LC35 | **A countdown** | Time to a moment in the game's own hours, which stands still while the game is paused and says "holding" with its reason |
| LC36 | **A window at the screen's edge** | A `KitPanel` that takes a side of the screen and keeps clear of the game's own panes; LC16 |
| LC37 | **The planner's lists on the kit** [O, card `lc-s4-planner-lists`: now `lc-s5`'s rule] | Every list in the new screen is built from `KitScroll`, `KitRows.Row`, `KitButtons.ActInRow`, `KitTiles` and the pieces above, with no hand-laid lists; the present planner is left alone until `lc-s5` replaces it |
| LC37a | **The Fleet tab's Board view** [O, cards `lc-s4-second-user` and `lc-s4-fleet-view`] | The vehicles' Fleet tab gains a Board view beside its list, built from the pad tile and board; a slice of its own, `lc-s4.2` |

#### lc-s4, planned

Planned on 20 Dec 2026 by a planning session, from the code as it stood at `32305231d`. **`lc-s4.1` is built** (Framework 0.843.0; [as built](#lc-s41-as-built)); `lc-s4.2` is not. The owner gave its go
the same day, to be built in a session of its own ("once you've processed them, you may go ahead but only as a new session"). **The owner answered its four cards the same day, in the planning session** ([their answers](#lc-s4-the-owners-answers)),
so no card is open; the plan below follows each answer. **It has two pieces, each built in a session of its own**: `lc-s4.1`, the five kit pieces below, then `lc-s4.2`, the Fleet
tab's Board view on them (the owner: "you are welcome to create an additional session for it").

**Read this first:**

- **Every piece only draws.** None of them reads a launcher, works a sum over frames or keeps a timer: the caller hands over what to show,
  already worked out and kept. So lc-s4 needs nothing from `lc-s2` or `lc-s3` and can be built beside them. **Two users shape the
  pieces**: launch control (`lc-s5`) and the vehicles' Fleet tab (`lc-s4.2`) [O, card `lc-s4-second-user`: "The Fleet tab too", not
  the agent's lean of the gallery only]. So a tile takes up to two bars (a silo's propellant; a vehicle's fuel and its worst part), short
  labels (a crew, "pulled by"), and the board answers the arrow keys and Enter as the Fleet tab does today (the number keys it once had were taken out in Framework 0.846.2: the game's speed buttons take 1 to 3 first).
- **The lamps need every check, and the game gives only the first** [code]. `CompPhobosLauncher.Block()` returns the first reason a
  launcher cannot go (`LaunchBlock`, `src/PhobosFramework/Space/SpaceLaunch.cs`), never the list. The list is `lc-s2`'s (LC7: "an ordered
  list of checks, each passed or not"); the lamps piece takes any such list, and its gallery sample uses made-up checks.
- **LC37 moves to `lc-s5`** [O, card `lc-s4-planner-lists`, the lean]: the present planner is replaced outright there (card `lc-old-planner`), so
  rebuilding its six hand-laid views on the kit now (92 hand-placed rects, six scroll views [code]) is work thrown away a slice later,
  in a file `lc-s1` is changing too.
- **The right edge is where the game keeps its alerts, letters and clock, and a window covers them** [code]. On the world map the alerts
  run down a column 154 px wide at the right edge (`AlertsReadout`), the letters stack up the same edge (`LetterStack.LettersOnGUI`),
  and the speed buttons and date sit in a block 250 px wide at the foot (`WorldGlobalControls`), above the bottom bar's 35 px. All of
  them are drawn before the window stack (`UIRoot_Play.UIRootOnGUI`), so a full-height window at the right edge hides them for as long
  as it stays open. **So it stands clear of them** [O, card `lc-s4-edge-clear`, the lean].
- **The owner's own game moves some of these**: UI Rethemed's bar and notifications draw the letters themselves
  (`UIRethemed.MainBar.BarControls.MapControlsOnGUI`) [tool: `query-code.py refs LettersOnGUI`, 20 Dec 2026]. The window takes its
  room from the game's own figures, so how it sits beside UI Rethemed is reasoned, not seen.
- **The new names are public, marked "on trial" until `lc-s5` uses them**, as the owner chose for lc-s3's kit names (card
  `lc-s3-names-on-trial`) [A, following that answer]; [the stability page](../../modding/stability.md) promises them then.

##### What it builds, file by file

The sums each piece needs (where a moment falls on a strip, which tiles are in view, the first bad lamp, the words for a span of time)
go in the Framework's game-free `Rules/` with tests; the pieces in `Kit/` draw (the root's rule: UI presents, services decide).

| Row | File | What it is |
| --- | --- | --- |
| LC33 | new `src/PhobosFramework/Kit/KitLamps.cs` | `KitLampState`: **Good**, **Waiting** (amber: a hold counting down), **Bad**, and **Not modelled** (dim grey, never green: LC27's "not modelled yet"). `KitLamp(Label, State, Reason)`. `KitLamps.Row(rect, lamps)` draws each lamp as a small mark and its short label, left to right, and **the first bad lamp's reason in words beside them**, on a second line when the row is narrow (`KitLamps.HeightOf(lamps, width)` says which). Each lamp's tooltip is its own reason. **A shape per state as well as a colour** [A]: filled for good, a ring for waiting, a cross for bad, a dash for not modelled, drawn in code with no new picture, so a player who cannot tell amber from green still reads it. Nothing by sound. `KitLamps.Words(lamps)` gives the same as one line, for a tile's foot or a tab |
| LC33 | new `src/PhobosFramework/Rules/LampRule.cs` | `FirstBad` and `Worst` over a list of states: the order the caller gave is the order asked, so the first bad lamp is the one the code would refuse on first |
| LC32 | new `src/PhobosFramework/Kit/KitPadTile.cs` | `KitPadTile(Title, Picture, Lamps, Meters, Pills, Foot, Tip)`: a title (the pad's number and name; a vehicle's name), a picture (a `Texture2D`, through `KitIcons` so a missing one shows our mark), its lamps (LC33), **up to two meters** (`KitTileMeter(Label, Share, Colour)`, each a `KitRows.ThinBar`, as lc-s3's slow box uses: a silo's propellant; a vehicle's fuel and its worst part), **short labels** (`KitRows.Pill`: a crew, "pulled by", "loading for"), and a foot line (what it serves next, with its countdown, LC35). `KitPadTile.Draw(rect, tile, selected)`; lit when selected, as `KitRows.Row` is. A tile too narrow for its lamps shows their worst state and the first reason only |
| LC32 | new `src/PhobosFramework/Kit/KitBoard.cs` | `KitBoardGroup(Label, Tiles)`. `KitBoard.Draw(rect, groups, scroll, selected)`: each group under a `KitRows.SectionBar` with its count, its tiles in a grid (`KitTiles.Cell`), as many columns as fit at **a tile's least width, 180 px** [A, authored], inside a `KitScroll`; only the tiles in view are drawn. Returns what happened: nothing, **selected** (one click), or **jump** (a second click on the selected tile), each with the tile's group and index; the caller does the selecting and the jumping. **Keys** [A, following LC22's keys and the Fleet tab's]: while its window is the top one, the arrow keys move the selection across and down the grid and Enter jumps, as the Fleet tab's list does today. **No number keys** (Framework 0.846.2, card `lc-s5-number-keys`): the game's speed buttons take 1 to 3 before any window sees them. A tile may follow another as its **companion** (a trailer under what pulls it): it is laid next after it, a little narrower, with a short link drawn between them |
| LC34 | new `src/PhobosFramework/Kit/KitTimeLanes.cs` | `KitLane(Label, Spans, Marks, Holds)`; `KitTimeMark(AtTick, Colour, Tip, TailToTick)` (a moment, with an optional tail: LC21's hold limit); `KitTimeHold(FromTick, ToTick, Reason)`, drawn hatched in the caution colour, its reason the tooltip and, where it fits, written in it. `KitTimeLanes.Draw(rect, lanes, fromTick, spanTicks, scroll)`: a label column at the left (120 px [A]), one strip a lane, a line for now across every lane, divisions labelled in the game's own time words (hours for a day, days beyond). **The caller gives ticks, never shares**: the piece turns them into places on the strip. **The span choice** is `KitTimeLanes.Spans` (1, 3, 10 and 60 days, LC21's buttons) and `KitTimeLanes.SpanChoice(rect, ref chosen)`, a short strip of buttons. **`KitTimeStrip` is untouched**: its six users keep it as it is, and each lane draws its spans and its line for now through it |
| LC34 | new `src/PhobosFramework/Rules/TimeLaneRule.cs` | Where a tick falls on a strip from a start and a span, clipped; which marks and holds fall in view; how many divisions and of what step a span gets. Tests in `tests/PhobosFramework.Rules.Tests` |
| LC35 | new `src/PhobosFramework/Kit/KitCountdown.cs` | `KitCountdown(TargetTick, HoldReason, HoldSinceTick, HoldUntilTick)`. **Counted in the game's ticks** (`Find.TickManager.TicksGame`), so it stands still while the game is paused with nothing extra, and its words are the game's own (`ToStringTicksToPeriod`), rounded where the game rounds. `KitCountdown.Words(countdown)`: "in 3h 20m"; at its time, "now"; with a hold, **"holding: lightning"** in the caution colour, with the time its limit leaves ("5h 20m left to go"); past the limit, the caller's words for what happens next. `KitCountdown.Draw(rect, countdown, large)`: a large form for the board's head, a line form for a tile's foot |
| LC35 | new `src/PhobosFramework/Rules/CountdownRule.cs` | Ticks left, ticks held, ticks of the limit left, and which state a countdown is in (to come, now, holding, past its limit), game-free and tested |
| LC36 | `src/PhobosFramework/Kit/KitWindow.cs` | `KitEdgePanel : KitPanel`, a window that takes a side of the screen. `Side` (right by default, LC15) and `WantedWidth` (**420 px, never more than 40% of the screen** [A, authored]). It places itself in `SetInitialSizeAndPosition` (as `PhobosListBar` already does [code]): from the top to above the bottom bar, its right edge left of the alerts' 154 px column, and its foot above the clock's block where the two meet [O, card `lc-s4-edge-clear`]. These are the game's own figures, named once in the piece. It places itself again when the screen's size or the interface scale changes. It is not dragged. Its body is the whole rect left under its title, with no inner layout assumed, so `lc-s5` can put a `KitMap` (lc-s3) in it beside lists (lc-s3's ask). `StillWanted` (true by default): a window meant only for the world map returns false off it, and closes itself |
| LC37 | none in this slice | Moved to `lc-s5` as its rule [O, card `lc-s4-planner-lists`]: every list in the new screen is built from `KitScroll`, `KitRows.Row`, `KitButtons.ActInRow`, `KitTiles` and these pieces, with no hand-laid rect lists. `src/PhobosRadio/Space/Window_SatellitePlanner.cs` is not touched by `lc-s4` |
| all | `src/PhobosFramework/Kit/KitGallery.cs` | Five samples, each drawn by the piece's public calls only, so a modder can copy one: `padboard` (two groups, five tiles, one selected, one bad, one with a companion and two meters), `lamps` (a row of six with one waiting and one bad, and a narrow row), `timelanes` (three lanes over a day: a mark with its tail, a hold, cover spans), `countdown` (to come, holding, past its limit; large and line), `edgepanel` (a picture of the screen in small: where the window stands and what it keeps clear of) |
| all | `mods/PhobosFramework/Common/Languages/English/Keyed/PhobosKit.xml` | The samples' headings and the pieces' own words: the lamp states, "now", "holding: {0}", "{0} left to go", the span buttons |
| all | `docs/modding/ui-kit.md` | Five rows in "The pieces", one line each in "What the pieces look like" (no picture until the owner's next picture run, as the guide already says of others), and one section, **"A board of machines"**: a pad board with its lamps, countdown and timeline, end to end. Kept apart from lc-s3's section "A flat map on a budget" |
| all | `mods/PhobosFramework/CHANGELOG.md` | A "For modders" line for each piece |

**The order to build it in:** the three rules with their tests first; then lamps (LC33) and the countdown (LC35), which the tile uses;
then the tile and board (LC32), the lanes (LC34), and the edge window (LC36) last, once its card is answered; the gallery samples beside
each piece.

**What a next game would need:** the lamp states, the countdown's states and the lane sums are game-free in `Rules/`. The drawing is
RimWorld's (`Widgets`, the game's time words); a next game's kit needs its own drawing of the same five pieces and the same rules.

**Cost** [A, to be measured by the radio's rule once `lc-s5` uses them]: nothing per tick, and nothing at all while no window draws them.
Each frame a board draws only its tiles in view; lamps and a countdown are a few comparisons and one subtraction; the lanes draw the
spans, marks and holds their caller kept, with a few strokes for each hold's hatching. The edge window compares the screen's size once a
frame. No piece works a sum over frames, so none needs lc-s3's `KitBudget`; a caller whose data is costly to make (the cover's passes)
makes it on the budget and hands the kept result over.

**Saves:** none. No piece saves anything; a window's place is worked out each time it opens.

**Settings:** none added, removed or changed.

**Tests for the owner, once built** (each a row in the test list then): the gallery shows the five new samples; the lamps read the same
in a screenshot turned to grey; a countdown stands still while the game is paused and moves at the game's speed; the edge sample keeps
clear of the letters and the clock.

#### lc-s4.1, as built

Built on 21 Dec 2026 (Framework 0.843.0) as planned above, with these differences, each the agent's choice [A]:

- **Two more rules**: `BoardRule` (columns, tiles in view, where the keys go) and `EdgePanelRule` (where the window stands) sit in `Rules/`
  with their tests, beside the three planned.
- **A lane's spans are given in ticks too** (`KitTimeStretch`): a `KitSpan` is a share of its strip, and the plan has the caller give ticks,
  never shares. A lane still draws them through `KitTimeStrip`.
- **The words beside the lamps** are the first refused check's; with none refused, the first waiting one's; with none waiting, the first one
  nothing works out yet. A row all good has none.
- **A tile holds its countdown itself**, after its foot words, and can be greyed over (`Dimmed`), as `lc-s4.2` asks for lost vehicles. Every
  tile is 142 px tall, so a board lines up. Short labels that do not fit are counted ("+2"), with the rest in a tooltip.
- **Divisions**: at most six, of whole hours within a day and whole days beyond: 6 hours, 1 day, 2 days and 10 days for the four spans.
- **The edge window reads how many rows of small buttons the game drew over its bar** (`WidgetRow.FinalY`, by name), since mods add to them, and
  adds up the rest of the block with the clock from the game's own figures. Where that cannot be read, it takes two rows. The game itself
  places windows again when the screen or the interface scale changes; the window looks once a frame for a change in the block.
- **The samples are in `KitGalleryBoards.cs`**, apart from the rest of the gallery.

**Found on the way [code], for `lc-s4.2` and `lc-s5`:**

- **Enter closes any window whose `closeOnAccept` is on, before the window sees the key.** `KitEdgePanel` turns it off; the Fleet tab has its own
  answer to Enter already (`OnAcceptKeyPressed`).
- **The arrow keys move the game's camera as well**, on the map and on the globe, as it reads them for itself. A window that wants them to
  itself sets `preventCameraMotion`, which also stops dragging the globe with the mouse, so `lc-s5` must choose.
- **A long row of colonists' pictures at the top of the screen may run in under the window**, which starts at the screen's top as planned.
- **Found since, while planning `lc-s5`** [code]: the game's speed buttons take the keys 1, 2 and 3 before any window is drawn
  (`UIRoot_Play.UIRootOnGUI`), so a board's number keys cannot pick its first three tiles; they change the game's speed. Read in the code, not seen; Framework 0.846.2 took the number keys out (card `lc-s5-number-keys`).

#### lc-s4.2, the Fleet tab's Board view, planned

The second piece of `lc-s4`, after `lc-s4.1`, in its own session [O: "you are welcome to create an additional session for it"]. **Built** on
21 Dec 2026; what differs from this plan is under [as built](#lc-s42-as-built).

| Row | File | What it is |
| --- | --- | --- |
| LC37a | `src/PhobosFramework.Vehicles/Presentation/MainTabWindow_PhobosFleet.cs` | **A Board view beside the list** [O, by card in the planning session: "A Board view beside the list", the lean]: a `KitViews` strip of two, **List** and **Board**, remembered until the game closes. **The list stays exactly as it is.** The board draws the same snapshot from `FleetService` (rebuilt on opening, on a refresh and a few times a game hour, as today), grouped by place as the list is |
| LC37a | same | Each vehicle a `KitPadTile`: its name as the title; its thumbnail as the picture; its status (stopped, wants a look, good) and its needs as lamps, red for what stops it and amber for what wants a look, as the list's colours already say [code]; fuel and its worst part as the two meters; its crew as a short label; what it is doing as the foot line. A trailer is its puller's companion tile. Lost vehicles, hulls and vehicles that could be claimed keep their own groups, their tiles greyed as the list greys them |
| LC37a | same | **The detail pane, the convoy and yard buttons, the yard filter and the keys work in both views**: a tile chosen is the vehicle chosen, the arrow keys move across the board, and Enter goes to it, as in the list |
| LC37a | `src/PhobosFramework.Vehicles/Service/FleetService.cs` | Nothing new to work out: the tile's parts are read from the entry the list already reads. Where a word is built for a column today, the board takes the same word |
| LC37a | `mods/PhobosFramework/Mods/VehicleFramework/Common/Languages/English/Keyed/PhobosFleet.xml` | The two view names |
| LC37a | the player guide's vehicles chapter, `docs/player-guide/` | A line for the Board view |

**Cost** [A]: as the list, since it draws the same snapshot; only the tiles in view are drawn.
**Saves:** none; the chosen view lasts until the game closes, as `KitViews` keeps every view.
**Settings:** none added, removed or changed.
**Tests for the owner, once built:** the Fleet tab offers List and Board; the board shows every vehicle the list does, grouped the same
way; a trailer sits beside what pulls it; the detail pane, the convoy buttons and the arrow keys work on the board as in the list.

#### lc-s4.2, as built

Built on 21 Dec 2026 (Framework 0.845.0) as planned above, with these differences, each the agent's choice [A]:

- **`KitPadTile` gained `DrawPicture`**: a vehicle's picture is drawn by Vehicle Framework, turrets and all, and is no single texture. The
  tile hands over its picture's rectangle, so the damage sheet also shows while the mouse rests on it, as in the list.
- **The need comes before the status among the lamps**, so the words beside them say what to do rather than "open its Dashboard".
- **What a hull or a vehicle to claim gives is in the foot line**, not a lamp: it is an offer, and no check is refused.
- **The board is always by place and always whole**: "Show as one list" is hidden there, and a place folded in the list is open on the
  board. A sort chosen in the list orders the tiles within each place. A place whose only vehicles stand with what pulls them has no heading.
- **A heading says how many need attention** after the place's name, as the list's does at its right.
- **No number keys choose a tile** (Framework 0.846.2). As first built, 1 to 9 were meant to choose a tile, but the game's speed buttons take 1 to 3
  (4 in dev mode) before any window is drawn, so those keys changed the speed instead. The arrows and Enter remain.
- **The up and down arrows take the keyboard from the search box**, so they move the choice at once, as in the list.
- **The tiles are made again only when the snapshot, a filter or the sort changes**, or a vehicle shown is destroyed.

#### lc-s4, the owner's answers

Four cards, asked by card in the planning session on 20 Dec 2026 [O]. Every option offered is listed; the agent's lean is marked (lean).

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-s4-edge-clear` | Stand clear of them (lean) · Cover them while open · The left edge instead | **Stand clear of them** | LC36: the window stands left of the alerts' column and above the clock |
| `lc-s4-planner-lists` | Make it lc-s5's rule (lean) · Keep it in lc-s4 · Do it in lc-s1 | **Make it lc-s5's rule** | LC37 moves to `lc-s5`; the old planner is left alone |
| `lc-s4-second-user` | The gallery only (lean) · The Fleet tab too · A slice of its own later | **The Fleet tab too**, not the lean | Two users shape the pieces; the Fleet tab's board is LC37a, its own piece `lc-s4.2` |
| `lc-s4-fleet-view` | A Board view beside the list (lean) · Replace the table | **A Board view beside the list** | LC37a: the list stays exactly as it is |

### Part E2. The kit map and the spare-time budget (`lc-s3`)

For us and for other modders [O]. It can be built beside `lc-s1` and `lc-s2`: it touches the mail and the kit, not the planner.

| # | Row | What it is |
| --- | --- | --- |
| LC38 | **The rule: spare time only** [O] | Whatever the screen paints or searches is done a little each frame inside a budget, kept, and done again only when what it shows has changed |
| LC39 | **The budget is a piece of its own** [A] | One budgeted worker in the kit: give it work in steps, and it runs steps until its milliseconds for this frame are spent, more while the game is paused. 2 ms and 10 ms, the mail map's authored figures. It gives its progress, for a "slow" line that appears only when the work is slow, as the mail's does |
| LC40 | **The kit map** | The mail's painted planet moves into the kit: the picture, night, drag, zoom and fit, on the budget. `FlatMapRule`, `Globe3` and `FlatMapWindow` are in the Framework's rules already; `MailMapPicture`, `NearestTile` and the hand-moving of `MailMap` move from the Radio. **The mail's window is its first user and must look the same** |
| LC41 | **One set of marks for both maps** [A] | The kit map takes the marks, arcs, rings and lines the globe takes (`KitGlobeMark`, `KitGlobe.Arc`, `Ring`, `Line`). A mod describes them once and they show on the game's globe and on the flat map |
| LC42 | **A hook for the ground** [A] | A caller may give its own colour for a tile (territory, pollution, weather, cover) in place of the biome colours. Night stays the kit's |
| LC43 | **The searches go on the budget** | The window search and "Choose the best heading" run as budgeted work, filling in as they go. Nothing on the screen works a whole search in one frame |
| LC44 | **For modders** | A gallery sample, a section of the guide, a use in the kit's example mod, and the names promised on [the stability page](../../modding/stability.md) **once the mail and launch control both use it** [O, card `lc-kit-map-names`]: so in `lc-s5`, not in `lc-s3` |

**What a next game would need:** the map's sums and the budget are game-free. The walk from a point to its tile and a tile's
colour are RimWorld's; another game gives its own.

#### lc-s3, planned

Planned on 20 Dec 2026 by a planning session, from the code as it stood at `32305231d`. Built on 21 Dec 2026 on
the owner's go of that day; what differs from this plan is under [as built](#lc-s3-as-built). **The owner answered its four `lc-s3-` cards the same day, each as leaned** ([the answers](#the-owners-answers-to-the-lc-s3-cards)), so the
plan below stands as written.

##### What was found [code]

- **The map has two users today, not one.** The mail's window (`Window_RadioMail`) and the calls window (`Window_RadioCalls`, with its
  own legend through `MailMap.OwnLegend`) both draw a `MailMap`. **Both must look the same** after the move. `NearestTile` has a third user,
  the sketch maps (`SketchMap`), which keep working from its new home.
- **Most of what the picture leans on is in the Framework already**: `FlatMapRule`, `FlatMapWindow` and `Globe3` (the sums),
  `CardArtRule` (which biome reads as dunes, snow, swamp or trees), `PhobosWidgets` and `KitRows`. What stays the Radio's: `MailPaper`
  (its disc and diamond), the mail's places and ways, and its seen-in-play keys (`radio.mail-map`, `radio.mail-map-moved`,
  `radio.mail-map-slow`, rows 1218, 1825 and 1826 of the test list).
- **The Framework already has a budgeted worker, but not one fit for a picture** (LC39). `FrameWorkQueue` runs one long job at a time
  (a blast crossing a map), 12 ms a frame by default (`SliceBudgetRule.DefaultBudgetMs`), from a game component, whether a window is open or
  not. A picture wants 2 ms (10 ms paused), only while it is drawn, and beside a blast rather than behind it. What can be shared is the
  test itself, `SliceBudgetRule.MayContinue` [card `lc-s3-budget-home`].
- **Every public name in `Phobos.Framework.Kit` is promised** on [the stability page](../../modding/stability.md), from Framework 0.475.0.
  The owner chose that the kit map's names be promised only once the mail and launch control both use it, in `lc-s5` (card
  `lc-kit-map-names`). So the new names need a stated place in between [card `lc-s3-names-on-trial`].
- **The globe's lines are drawn at once, not described** (LC41). `KitGlobe.Arc`, `Ring` and `Line` take world points and a material and draw
  there and then; only `KitGlobeMark` is a description a second map could read. One set of marks needs a description for lines too.
- **Both searches of LC43 run in one frame today**, on a button in the present planner (`Window_SatellitePlanner`, the window search and
  "Choose the best heading"). The best heading tries every 15° (`SpaceTrial.HeadingStep`), 24 headings, each with a day's search, and
  moves the shown trial to each heading as it goes. Its time on the owner's PC has not been measured.

##### The owner's answers to the lc-s3 cards

Asked and answered on 20 Dec 2026 in D'thorga Companion, with no words added [O]. Every option offered is listed; the agent's lean is
marked (lean). **All four answers were the lean.**

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-s3-budget-home` | A runner of its own, driven by the picture (lean) · A second lane of the present queue · The present queue as it is | **A runner of its own** | LC39 as written: `KitBudget`, sharing `SliceBudgetRule.MayContinue` |
| `lc-s3-names-on-trial` | Public, marked "on trial" until `lc-s5` (lean) · Inside the Framework only, opened to the Radio · Promised at once | **Public, on trial** | LC44 as written: the stability page lists them as on trial; `lc-s5` promises them |
| `lc-s3-mail-drawing` | The mail keeps its own drawing (lean) · Moved onto the shared marks now · The kit's marks gain the mail's looks | **The mail keeps its own drawing** | LC40 and LC41 as written: only the ground, the moving and the slow box move |
| `lc-s3-searches` | Built now; the new screen uses it (lean) · Built now, and the present planner switched · All of it in `lc-s5` | **Built now; the new screen uses it** | LC43 as written: the present planner keeps its one-frame call |

##### What it builds, file by file

| Row | File | What changes |
| --- | --- | --- |
| LC39 | `src/PhobosFramework/Kit/KitBudget.cs` (new) | **One budgeted worker**: a caller gives it work as steps (a function that does one step and says whether more is left), and calls `Run()` from its drawing. It takes steps until this frame's milliseconds are spent (2 ms, or 10 ms while the game is paused, the mail map's authored figures, kept as the kit's defaults and changeable per caller), using `SliceBudgetRule.MayContinue` so the "may I go on" test stays in one place. It gives `Done` (0 to 1, from the caller's own count) and `Slow`, by the mail's present rule: slow once 0.35 s have passed with more than 0.5 s still to go, and slow until done. Work nobody draws takes no time: nothing runs it [O, card `lc-s3-budget-home`] |
| LC39 | `src/PhobosFramework/Kit/KitSlowBox.cs` (new) | The "still painting" box over a picture, moved from `MailMap.Slow`: the share done, "pause the game to paint faster" while it runs, and the thin bar. Its words, and those of the map's buttons, become kit keys with the same English: the mail's nine map keys in `PhobosRadio_Post.xml` (only English exists today) |
| LC40 | `src/PhobosFramework/Kit/KitMapPicture.cs` (new, from `MailMapPicture`) | The painted planet, unchanged in look: the same width, colours, tile edges, night every 600 ticks, slide-and-stretch while moved, a new paint after 0.2 s still. Its painting runs on `KitBudget`. It tells its caller once a picture is painted (by hand, fitted, and slow or not), so the Radio keeps its three seen-in-play keys as they are |
| LC40 | `src/PhobosFramework/Kit/KitNearestTile.cs` (new, from `NearestTile`) | The tile walk, word for word, public so the sketch maps and other mods can paint with it |
| LC40 | `src/PhobosFramework/Kit/KitMap.cs` (new, from the hand-moving half of `MailMap`) | The map in a rectangle: wheel, drag (with the mail's 9-pixel start, twice the game's, for an unsteady hand), click to centre, and the foot strip's **Fit**, **closer** and **further off** buttons. `At` and `Towards` give where a tile is, so a caller draws its own marks over it. It returns where the player clicked on open ground, and the caller says whether a mark took the click first |
| LC41 | `src/PhobosFramework/Kit/KitGlobeLine.cs` (new) | **A line described once**: from, to (a tile or a point), its kind (arc, straight line, ring of so many degrees), colour and width. `KitGlobe.Draw(KitGlobeLine)` draws it on the game's globe through the present `Arc`, `Ring` and `Line`; `KitMap` draws the same on the flat map. `KitMap.Marks(...)` draws a list of `KitGlobeMark` from their `Tile` (or `At`), shape, icon, colour, size and label rule. **The present `Arc`, `Ring` and `Line` stay**, unchanged |
| LC42 | `KitMapPicture` | **A hook for the ground**: a caller may give a function from a tile to a colour, or none for the biome colours. Asked once per tile per paint, as the biome colour is now. The caller gives a number that changes when its colours do (a territory changed hands), and the picture is painted again only then. Night stays the kit's, drawn over any colour |
| LC40 | `src/PhobosRadio/UI/MailMap.cs` | **The mail's first use**: it keeps its places, ways, envelopes, bowed lines, dots for a shut stretch, jam crosses and legend, drawn over a `KitMap`, and loses its own moving and painting [O, card `lc-s3-mail-drawing`]. `Window_RadioMail` and `Window_RadioCalls` change by a line at most |
| LC40 | `src/PhobosRadio/UI/MailMapPicture.cs`, `NearestTile.cs` | Removed; `SketchMap` uses `KitNearestTile`. Neither was ever public outside the Radio (`NearestTile` is internal; `MailMapPicture` is public but in `Phobos.Radio.UI`, which the stability page does not promise) |
| LC43 | `src/PhobosFramework/Space/SpaceWindows.cs` | **The searches as steps**: `SpaceWindowSearch`, one heading a step for the best heading and one stretch of the day a step for the windows, on `KitBudget`, filling in its best-so-far as it goes. Each step sets the heading it tries and puts the trial back, so what is shown never jumps about. The one-frame `For` and `BestHeading` stay, and give the same answer: a test holds the two to that. **The present planner keeps its one-frame call**; the new screen is the stepped search's first user, in `lc-s5` [O, card `lc-s3-searches`] |
| LC44 | `src/PhobosFramework/Kit/KitGallery.cs` | A gallery sample: a small kit map of the colony's own corner of the planet, with a mark, an arc and a ring, the ground hook switched between biome and a striped test colour, and the slow box shown on demand |
| LC44 | `docs/modding/ui-kit.md` | A section, "A flat map on a budget": the budget, the map, the shared marks and lines, the ground hook, and what each costs |
| LC44 | `examples/DthorgaUiExample/` | Its page gains a small flat map with one mark of its own, so a modder copies a working use |
| LC44 | `docs/modding/stability.md` | The new names listed as **on trial until launch control uses them** (`lc-s5`), which then promises them; until then a name may change, said in the changelog's "For modders" line [O, card `lc-s3-names-on-trial`] |

**Not in this slice:** launch control's own use of the map, and the shared marks drawn by a caller on both maps at once (`lc-s5`). The mail
keeps its own looks (LC41's description is built and tried in the gallery and the example).

##### The four questions

Lets a modder, and our own screens, show a painted flat planet with their marks on it, for nothing at rest. Stops a search or a paint
taking a whole frame. Changes the mail's map from a Radio piece to a kit piece, with no change a player can see. Noticed by: nobody in the
world; the player sees the same map, the same slow box and the same words.

##### Cost, for this slice

- **The same as today for the mail and the calls windows**: the same picture size, budget and night, so a recording should show the mail
  map's lines moved from the Radio's names to the kit's, and no more. **Recorded before and after** with `scripts/perf.py` on the owner's
  colony with the mail open and moved about (ask first).
- **The gallery and the example** cost only while open.
- **The stepped searches** cost nothing in this slice: nothing calls them before `lc-s5`.

##### Risk, settings and saves

- **No setting of ours is added, removed or changed.** Nothing is saved by the map, the budget or the searches, so it is safe to add and
  remove mid-game.
- **Risk: low.** The player can lose nothing; the worst a fault does is a map that paints wrong or not at all, in a window that is open.
- **The version**: new kit pieces are new functionality, so the Framework's middle number and the Radio's middle number (its map moved
  onto them).

##### What a next game would need

The budget, the map's sums, the window and the line descriptions are game-free. The tile walk, the biome colours and the drawing calls
are RimWorld's: another game gives its own walk from a point to its tile, its own colour for a tile and its own way to draw a texture.

##### lc-s3, as built

Framework 0.844.0 and Radio 0.536.0, 21 Dec 2026. Test rows 2931 and 2932. What the plan left open, or was built otherwise [A, for the owner to
revise]:

- **The mail's map keeps its own Fit tooltip**, since it names homes and mail; the kit has plainer words of its own. So seven texts moved to the
  kit, not nine. They, and the gallery's, are in a file of their own (`PhobosKitMap.xml`).
- **The stepped searches never turn the trial**, rather than turning it and putting it back: each turn would tell the screen that the trial had
  changed. `SpaceTrial.TrackAt` works a track out on another heading with the trial left alone. A search says `Stale` once the trial has changed.
- **A step of the heading search is one heading's track or one launch time**, finer than the plan's whole heading, so that it keeps to 2 ms.
- **The one-frame searches and the stepped ones share their sums and their choice** (`LaunchWindowRule.Try`, `Pick`, `BestHeading`), and tests hold
  the two to the same answer over four skies. The planner's own call is unchanged.
- **Ground of a caller's own may give no colour for a tile**, which then keeps its biome's, so a caller may colour only what it knows of.
- **A click on open ground brings it to the middle after the marks are drawn**, a frame's difference from before at the most.
- **Lines on the flat map are cut where they cross the torn far side** of the globe (`GlobePathRule`, with tests).
- **`SketchMap` keeps its own small loop**, as the plan had it: only its tile walk moved.
- **A code guard** (`flat-map-of-the-planet`) refuses a second painted map of the planet.

**Not measured yet:** the recording before and after with the mail open, which needs the owner's word and their game.

### Part F. Later, as sketches (`lc-s8`)

| # | Row | What it is |
| --- | --- | --- |
| LC45 | **Campaigns** [A; O for when, card `lc-campaigns`: later, once the Orbit steps are seen in play] | A named goal ("talk over Amber Anchorage all day") holding its missions, with how far along it is. A satellite's worn-by day proposes its replacement into the campaign |
| LC46 | **A launch log** [A] | Every launch: when, from which pad, its heading, what it became, when it died. It feeds the timeline's past and the notice layer |
| LC47 | **Ascent telemetry on the waterfall** [A; O for when, card `lc-telemetry`: later, starting switched off] | A launch already starts telemetry for the home's stations (`LaunchTelemetry`). The screen shows it on `KitWaterfall` while the rocket climbs. Off by default, by the radio's rule for costly pictures |
| LC48 | **A constellation helper** [A] | "Cover this place N hours a day" proposes the fewest launches that give it, from the packages the colony holds, on the budget |

### Part G. Filters (`lc-s9`)

Designed on 22 Dec 2026, and built the same day on the owner's go ("I've given my answers but do everything as a new session"; [as built](#lc-s9-as-built)). The owner, the same day, with a screenshot of the flat map crowded with tracks and footprints and
the timeline holding empty lanes for DO-2 to DO-4: "We need the ability to add filters, somewhere, I'm just not sure where they would best
fit with the overall, lovely layout" [O]. Six `lc-s9-` cards asked the choices, and the owner answered
them that day: four as leaned, and **two against the lean, the place (LC50) and the chosen place (LC54)**, whose rows are rewritten here with LC51 and LC57.

#### Filters: read this first

- **The crowd is real, and much of it is dead.** The owner's save has 17 satellites of the colony's in orbit, **7 of them dead**, and 13
  recon satellites of other factions, of which the screen shows those the colony knows [save, PG7]. The timeline shows six lanes at once
  (`LanesShown`) [code], so it can scroll through nearly twenty.
- **The dead are drawn in full today** [code]. `LaunchControlMarks.ForFlatMap` and `SpaceGlobe.Draw` never ask whether a satellite is dead,
  so each dead one that circles still gets two laps of track and a footprint, only dimmer. The timeline gives it a lane that is always empty.
- **"Worn out" means dead here**, as the timeline's own label does ("DO-2 (worn out)") [code]. One whose battery is only worn still works
  in sunlight, and one back from the dead works again: neither is hidden. A dead one may come back; the filter reads its state, so it
  reappears by itself.
- **A filter changes what is drawn, never what is counted** [A]. The chosen place's cover, the hours in **What for**, the best time and the
  best heading go on counting every working satellite. Otherwise hiding one would seem to open a gap that is not there.
- **What is hidden is always said** [A]: the button reads "Show: 10 of 17", in amber while anything but the worn out is hidden.
- **No new kit piece is needed** [code]. `KitRows.Switch` is a button on or off by itself, lit while on. **Not `KitRows.Toggle`**, which
  does nothing when a lit one is pressed (see the fault below).

#### Filters: what it builds

| # | Row | What it is |
| --- | --- | --- |
| LC49 | **One filter for everything in orbit** [O, card `lc-s9-shared`] | The globe, the flat map and the timeline show the same satellites, always. So a satellite seen on one is found on the others. **The pad board has none**: it shows pads, not satellites, and a pad out of sight is a launch forgotten |
| LC50 | **Where it sits** [O, card `lc-s9-place`: "Two switches and the button", against the lean] | At the right end of the timeline's span buttons: **Worn out** and **Others'**, the two commonest, in one press, and beside them one button, **Show: 10 of 17**. It costs the layout no height. A press on the button unfolds the whole filter under that line and moves the lanes down; another press folds it away. It stays open while several are pressed. **At 420 px only the button shows** |
| LC51 | **What can be filtered** [A] | **Whose**: Ours, Others', and the Worn out. **Kind**: a switch for each kind of ours now in orbit, with its count and its colour at its edge, so the filter is also **the key to the colours**. Kinds hidden are remembered, not kinds shown, so a new kind always appears. **Place**: Faint if never over the chosen place (LC54). A switch with nothing behind it stays in view, greyed with its reason |
| LC52 | **What starts hidden** [O, card `lc-s9-start`] | The worn out, and nothing else |
| LC53 | **Tracks and footprints, for each map** [O, card `lc-s9-lines`] | Four switches: the globe's tracks and footprints, and the flat map's. They start on for the globe and **off for the flat map**, where every satellite is still a mark. **The trial, and the satellite picked, are always drawn whole on both.** The flat map also gains others' recon satellites, as the globe has, so that "Others'" means the same on both |
| LC54 | **Faint if never over the chosen place** [O, card `lc-s9-over`: "Dim the rest instead", against the lean] | Satellites that never rise over the place chosen in **What for** stay, drawn faint: their marks, tracks, footprints and lane names. Each day's passes repeat, so this is a fixed answer, read from the kept passes (`TrackOver`, null when it never rises) [code]. **A faint one is shown, so "10 of 17" counts it** [A]; the button's tooltip says how many are faint. The switch says "Faint if never over" and not the card's "Only over", since nothing leaves [A] |
| LC55 | **Never hidden** [A] | The trial, the missions' lane, the chosen place's cover lane, the homes and places, and the satellite picked, whatever the filter says. **A click on a satellite's lane picks it on the globe**: LC21 planned this and the build left it out (`LaunchTimeline.LaneThings` is filled and nothing reads it) [code], and LC53 needs it |
| LC56 | **How long it is kept** [O, card `lc-s9-kept`] | Saved with the game, so it is set once. **Show all** and **As at first** are two buttons in the filter |
| LC57 | **The narrow panel** [O, by card `lc-s9-place`, for the button alone; the rest A] | At 420 px the two quick switches are left out and the button stands beside the four span buttons, or under them where the words do not fit. The unfolded filter wraps to more lines. The same switches show, since the filter is one: the map switches act when the world is next in view |
| LC58 | **The best time in full** [A, from the `lc-s5` session's reading of the same screenshot] | The "Best time: In 18.5 h ..." line in **Where to** is cut off at 640 px, whole only in its tooltip. It takes two lines instead |

#### Filters: the placements drawn

**D was chosen.** Unfolded, it is as A's.

**A. One button by the span buttons (the lean).** Folded, the layout is as it is today:

```text
+ Launch control ------------------------------------------- X +
| [1 day] [3 days] [10 days] [60 days]        [Show: 10 of 17 v]|
| Missions       |      #---                                    |
| Amber Eyrie    | ====   ======   ====    =====                |
| DO-1           | ==          ==          ==                   |
```

Unfolded:

```text
+ Launch control ------------------------------------------- X +
| [1 day] [3 days] [10 days] [60 days]        [Show: 10 of 17 ^]|
|  Whose   [Ours 17] [Others' 4]    [Worn out 7]                |
|  Kind    [|Communications 9] [|Mail 5] [|Geostationary 3]     |
|  Place   [Faint if never over Amber Eyrie]                    |
|  Globe   [Tracks] [Footprints]   Flat map [Tracks] [Footprints]|
|                                  [Show all] [As at first]     |
| Missions       |      #---                                    |
```

At 420 px, on a colony's map:

```text
+ Launch control ------------------------ X +
| [1 day] [3 days] [10 days] [60 days]      |
|                       [Show: 10 of 17 v]  |   <- only if the words
| Missions   |    #---                      |      do not fit one line
```

**B. A row always in view**, under the span buttons. One press fewer, but 28 px gone for good, and 56 px or more at 420:

```text
| [1 day] [3 days] [10 days] [60 days]                          |
| [Ours] [Others'] [Worn out] [Over Amber Eyrie] [Kinds v]      |
| Missions       |      #---                                    |
```

**C. A strip over the flat map.** Beside the worst of the crowd, but in view only in the third step of **Plan a launch**, so neither
the globe nor the timeline could be filtered from the board or a colony's map:

```text
| Where to   | Heading 45  [-] [+]                              |
|            | Best time: in 18.5 h ...                         |
|            | [Ours] [Others'] [Worn out] [Tracks] [Footprints]|
|            | +--------------- flat map ---------------------+ |
```

**D. The two commonest beside the button.** The worn out and others' in one press; at 420 px only the button shows:

```text
| [1 day] [3 days] [10 days] [60 days] [Worn out] [Others'] [Show: 10 of 17 v]|
```

The numbers of kinds and of others' in these drawings are stand-ins; 17 and 7 are the save's.

#### Filters: what it does for the player

- **Lets them**: read one satellite's track, find the living at a glance, and learn which colour is which kind.
- **Stops them**: nothing. Every hidden thing is counted on the button and one press from view.
- **Changes how they do things**: the flat map becomes a picture of the launch being planned, with the fleet as marks round it.
- **What outside it notices**: nothing, by choice. It is a way of looking; no person, faction or letter knows of it.

#### Filters: where it goes in the code

- **The sums** (which are shown, from whose, kind, state, place and picked) are a pure rule in the Framework's `Rules/`, with tests.
- **`SpaceGlobe.Draw` gains an overload** that takes what is shown and whether tracks and footprints are drawn. The name is promised
  ([the satellite kit](../../modding/satellite-kit.md)), so the present one stays and draws everything, for other mods.
- **One service**, `LaunchControlFilter` in `src/PhobosRadio/Space/`, keeps the choice and the list of what is shown; `LaunchTimeline`,
  `LaunchControlMarks` and the globe read it. The window draws switches and passes each press to it.
- **A next game would need** its own list of what is in orbit; the rule asks only for facts about each.

#### Filters: cost, risk and saves

- **It should cost less than today**, to be measured after it too [A]; [the "before"](#lc-s9-as-built) is taken. A satellite's track on the flat map is 240 arcs. With 17 up, that is up to 4,080
  arcs drawn each frame; with the worn out hidden 2,400; as LC53 starts, at most 480 (the trial and one picked). Geostationary ones have no
  track and lower each figure.
- **The filter itself**: the list of what is shown is made again every 250 ticks and on each press, and kept between. The globe then
  draws from that list, where today it walks every world object each frame while open (`SpaceGlobe.InOrbit`) [code]. Shut, it costs nothing.
- **Risk: low.** Nothing of the player's is touched. The worst is a satellite overlooked while hidden, which the count answers.
- **Saves** (if LC56 stays as leaned): one small entry in `WorldComponent_PhobosSatellitePlans`, kinds by name, so a kind a removed mod
  took with it is passed over. Safe to add and to remove mid-game.
- **No setting of ours is added, removed or given a new default.**

#### Filters: a fault found on the way

**Four switches in launch control can be turned on and never off** [code]: a mission's **Launch at the window**, the same choice in
**When**, and a planned place's **talk** and **data**. They use `KitRows.Toggle`, which ignores a press on a lit button, for what should be
`KitRows.Switch`. Since **Launch at the window** starts on, a mission cannot be set to warn only. It is a fix of its own and need not wait
for this slice. **Fixed in Radio 0.539.0**, with `lc-s6`.

#### Filters: the cards

Asked and answered on 22 Dec 2026, with no words added [O]; the agent's lean is marked (lean).

| Card | Options | Answer [O] | Rows |
| --- | --- | --- | --- |
| `lc-s9-place` | One button by the span buttons (lean) · A row always in view · A strip over the flat map · Two switches and the button | **Two switches and the button** | LC50 |
| `lc-s9-shared` | One for globe, flat map and timeline (lean) · Each its own · One for all, the pad board too | **One for globe, flat map and timeline** | LC49 |
| `lc-s9-start` | The worn out (lean) · Nothing · The worn out and others' | **The worn out** | LC52 |
| `lc-s9-lines` | Flat map light, globe full (lean) · Both light · Both full, as today | **Flat map light, globe full** | LC53 |
| `lc-s9-over` | Those that ever rise over it (lean) · Dim the rest instead · Leave this one out | **Dim the rest instead** | LC54 |
| `lc-s9-kept` | Saved with the game (lean) · Until the game closes · Only while the window is open | **Saved with the game** | LC56 |

#### lc-s9, as built

22 Dec 2026, Framework 0.851.0 and Signals and Society 0.540.0, in the owner's own checkout, from `lc-s6`'s push.

| Rows | Where |
| --- | --- |
| LC51 to LC55, which is shown and how | `src/PhobosRadio/Space/Rules/OrbitFilterRule.cs`, with `OrbitFilterRuleTests` |
| LC49, LC52, LC56, the choice and the list | `src/PhobosRadio/Space/LaunchControlFilter.cs`, saved by `WorldComponent_PhobosSatellitePlans` |
| LC50, LC51, LC57, the switches; LC55, the click on a lane | `src/PhobosRadio/Space/Window_LaunchControl.Filter.cs` |
| LC53, LC54, what each draws | `SpaceGlobe.Draw` with a list of `SpaceGlobeLook`; `LaunchControlMarks.ForFlatMap`; `LaunchTimeline`; `KitLane.Faint` |
| LC58 | `DrawBestTime`: the whole width, and as many lines as the words need; **Choose the best heading** stands on the line of buttons under it |

**Agent choices, for the owner to revise** [A]:

- **The count is of all you know of in orbit**, yours and others'. Faint ones count as shown; so does one that is hidden but selected.
- **The worn out are the dead of either side.** Another faction's dead satellite is no longer called watching, and has no passes on the timeline.
- **"Selected" is the game's own selection on the world map.** Let go of it and the filter has its way again.
- **A click on a lane goes to the globe**, from a colony's map too, as a click on a pad goes to the pad.
- **With Ours off, the kinds are greyed**, since they are the kinds of ours.
- **Show all** shows every satellite, none faint, and leaves the tracks and footprints alone. **As at first** sets everything back.
- **A thing in orbit of another mod's** now has its lane and its mark too, where before only the globe drew it.

**Limits.** On the globe the filter governs tracks and footprints. **The satellites themselves are the game's own world objects, and stay in
view and can be clicked** whatever the filter says; hiding them would need the world map patched, which the screen does not do (LC16).

**Measured before** (the owner's recording of 22 Dec 2026 on Radio 0.538.0 or 0.539.0, 60 s at superfast, 6 frames a second, the flat map
open over the fleet; a recording measures and is not a test):

| What | Time | Share of the main thread |
| --- | --- | --- |
| The flat map's lines (`KitMap.Lines`) | 5,806 ms, about 16 ms a frame | 9.7% |
| The whole panel, those lines included | 6,798 ms | 11.3% |
| The globe's tracks and footprints (`SpaceGlobe.Draw`) | 467 ms, about 1.3 ms a frame | 0.8% |

So the flat map's lines were 85% of the panel's cost, and they are what LC53 turns off at first. **The recording after it is owed** (ask first).

**What a next game would need.** `OrbitFilterRule` knows no game: it asks five facts of each thing. The rest is RimWorld's world and window.

### Part H. Reading the screen (`lc-s10`, `lc-s11`, `lc-s12`)

Designed on 23 Dec 2026; **`lc-s10` is built** ([as built](#lc-s10-as-built)). The owner answered its nine cards the same day
([their answers](#reading-the-owners-answers-23-dec-2026)), so each later slice waits on a go alone. The owner, that day, with three
pictures of **Plan a launch** (What for, Where to, When) from their game: "I feel these three windows, particularly when used in regard
to each other, are quite confusing to the end-user, even to someone like me who is quite technical and has an intensive university
education at that. What can we do to, maybe not take away from the information that is displayed, because I love how it looks
currently, but help the end-user understand better what is there and how it works in relevance to each other and the next and
following windows?" [O]. They asked for "a research and record purview" [O], then whether the plan had the other designs and their
handoffs in mind, whether any of those must change, and to "think several generations ahead" [O].

#### Reading: read this first

- **Nothing is taken away** [O]. Every row adds a heading, a word, a key, an answer or a link. No figure, lane, button or map leaves.
- **The centre of the confusion: two different things look like one** [code]. The block under the timeline is a launch **already
  planned**; the steps under it plan a **new** one. Neither has a heading, and the last step shows the planned launch's own two
  buttons again ("Launch at the window", "Hold up to 6 h").
- **The steps hold answers and show none** [code]. A step turns green because it is earlier than the one shown, not because it was
  answered (`KitSteps.List`). The place, the satellite and the heading chosen are written nowhere on the steps.
- **Two steps disagree without a word** [code]. **Where to** says "Best time: in 9.5 h"; **When** says "Launch in 24 h". The one link
  between them is a button called "Try it".
- **No new setting and nothing new in a save** [A], but for LC78's draft, which is kept only while the game runs.
- **The words change, so every text with the old words changes with them** (LC82), found with the words tool, never by eye.
- **The words follow the display mode** [O] (LC65): Plain, Operator or Engineer, the Radio's setting that is there already
  ("Display mode", Plain by default [code]). Within one mode, one thing still has one name.
- **A kind of satellite is told by a letter and a shape, never by colour alone** [O] (LC76), so a player who mixes up letters
  still has the shape.

#### Reading: what confuses, and why

From the owner's three pictures against `src/PhobosRadio/Space/Window_LaunchControl.cs` [code], unless another file is named.

| # | What confuses | Why |
| --- | --- | --- |
| 1 | The planned launch and the new launch read as one thing, and the same two buttons stand in both | `DrawChosen` and `DrawWhen` draw the same switch and the same hold button; no band has a heading |
| 2 | Green steps with no answers on them | `KitSteps.List` (`src/PhobosFramework/Kit/KitSteps.cs`): a step before the one shown is green |
| 3 | "Best time: in 9.5 h", then "Launch in 24 h" | "Try it" (`PhobosSatPlan_UseWindow`) sets the launch time and does not say so; **When** shows the time with no word on where it came from |
| 4 | "Thehatvix: data +0 h" over "3.9 h a day covered ... this one alone 1 h" | The first figure is for the time now set, the second for the best time; neither says which. **Confirmed in the code by `lc-s10`'s build**: the first counted only the next day, in which a launch 24 h ahead has no hours left ([as built](#lc-s10-as-built)) |
| 5 | One thing with four names: window, best time, launch time, trial; and "plan" for a place and for a launch | `PhobosRadio_Satellites.xml`, `PhobosRadio_LaunchControl.xml` |
| 6 | The timeline has no key, and its two most useful lanes are out of sight | `LaunchTimeline.Read` puts **Launches** and **Over PLACE** first, in the same scroll as every satellite; six lanes show (`LanesShown`), and the picture starts at DO-13 |
| 7 | The flat map has no key, over an empty black foot | `FlatMap.Draw` passes no key; `KitMap.Draw` takes one already (the kit gallery's sample uses it) |
| 8 | The figures wanted most are cut: "Next window in ...", "Data: 24 h a day, longest gap 0 h With the ..." | The planned launch's line is cut to one line; a need's figure and the trial's share one 18 px line |
| 9 | Nothing answers "what am I looking at?" | No page of the in-game guide is about the screen, and a window has no way to open one |

#### Reading: what it builds

All [A] unless marked, for the owner to revise. The words in quotes are proposals. Rows the owner's answers of 23 Dec 2026
settled or rewrote are marked [O].

| # | Row | What it is |
| --- | --- | --- |
| LC59 | **Three bands, each named** [O, card `lc-read-top-band`: headings only, nothing folded away] | A small heading on each: "In orbit and planned, next 1 day", "Planned launch 1 of 1", "New launch (not planned yet)" |
| LC60 | **The new launch shows on the timeline** | A pale mark at its time on the **Launches** lane, labelled "new", beside its pale cover that is already there. The bottom band is then seen to feed the top |
| LC61 | **After Plan it** | The new plan becomes the one chosen in the middle band, and the steps say "Planned. It is above." |
| LC62 | **A step shows its answer** | Under each step's name, in small text: "Thehatvix (town)", "Mail satellite, silo 5", "Heading 45", "In 24 h, wait up to 6 h". Green then means answered. A new overload of `KitSteps.List`; the old one stays as it is, since the kit's names are promised |
| LC63 | **The plan as one sentence** | The last step opens with the whole plan in words, built as the planned launch's line is, above **Plan it** |
| LC64 | **Back and Next** | At the foot of each step; Next greyed with its reason ("Choose what to launch first") |
| LC65 | **One name for one thing, in the words of the display mode** [O, card `lc-read-words`; rewritten 23 Dec 2026] | The owner: "Perhaps we change the language according to whether the end-user has chosen Plain, Operator, or Engineer, in the relevant areas?" [O]. So each thing has one name **in each mode**: plain words in Plain, the trade's words in Engineer, and Operator between. Only the words that name a term change; a button that names no term reads the same in all three. The names live in LC83's one table, so no text holds a word of its own. [The word table](#reading-the-words) |
| LC66 | **A figure names its time** | "At the time set (in 24 h): data +0 h for Thehatvix", and "Best time: in 9.5 h ..." |
| LC67 | **When says where its time came from** [O, card `lc-read-best-time`] | **A new launch takes the best time by itself until the player moves it** [O]. Then "Launch in 9.5 h (the best time for Thehatvix)"; once moved, "in 24 h (the best time is in 9.5 h)" with a button that takes it back |
| LC68 | **The timeline's key** | **Launches** and **Over PLACE** stay above the scrolling lanes; a line "Passes over Thehatvix" heads the satellites; one line of key for the kinds shown, in the filter's colours (LC51); "now" at the left edge |
| LC69 | **The flat map's key** | In its foot: this launch's track, satellites by kind, homes, places that want cover |
| LC70 | **No figure is ever cut** | As LC58 did for the best time: the planned launch's line wraps; each need has a line of its own. A name may be shortened, a figure never |
| LC71 | **Two column heads in What for** | "Now" and "With this launch", over the figures |
| LC72 | **A page that explains the screen** [O, cards `lc-read-help`, `ig-window-page`] | A "?" on the panel's title opens a new page of the in-game guide, "Reading launch control"; the player guide's satellite chapter gets the same walk. No strip on first open [O]. It waits on [the guide's row](../screens-and-first-steps/in-game-guide.md#a-window-names-its-page-23-dec-2026) IG16, which every window of ours may use [O]. **The owner had not known the guide was there** [O], so the "?" carries a tip that names it ("Opens the D'thorga Guide at this screen"), and the guide's record gains [rows to make it easy to find](../screens-and-first-steps/in-game-guide.md#easy-to-find-23-dec-2026), IG17 to IG21 |
| LC73 | **The strike's steps and the boat's page too** | Every row above, in `Window_LaunchControl.Strike.cs` and `.Boat.cs`: they share the steps and the switch, so satellites alone would leave two of three flows as they are |
| LC74 | **It still fits** | A height budget at 420 px (LC17) and on a 1920 by 1080 screen, so the flat map is never squeezed out (under 80 px it is not drawn today [code]). Pictures taken at both sizes |
| LC75 | **The keys are shown** | A quiet line at the panel's foot for the step shown: "Tab: next step. Arrows: turn the heading. Enter: plan". They work today and nothing says so [code] |
| LC76 | **Never colour alone: a letter and a shape** [O, card `lc-read-colour`; rewritten 23 Dec 2026] | The owner: "Maybe both a letter for each kind and additionally a shape to further help those who are dyslexic?" [O]. Each kind of satellite has **one mark: a shape with its letter inside**, in the kind's colour. [How the mark is drawn](#reading-the-mark-of-a-kind). An amber or green edge carries a word |
| LC77 | **Larger things to press** | The 28 by 20 px "<" and ">" and the 18 px switches grow to the kit's ordinary button height |
| LC78 | **The draft survives closing the panel** | The new launch is kept while the game runs, never saved. Today it lives in the window, and closing it loses every answer [code] |
| LC79 | **A figure says why and what for** | "data +0 h" says why (already covered then, or never in view). **Talk**, **Data** and **Pictures down** each have one tip saying what the colony gains from the hours |
| LC80 | **First and empty states** | With no silo, no satellite or no place chosen, each band says the one next thing to do |
| LC81 | **One sentence at the top** | "1 launch planned, in 9 h. Thehatvix has no cover." The answer first, the detail under it |
| LC82 | **The words change everywhere at once** | In every display mode (LC65): each text takes its term from LC83's table, so a letter or an alert uses the word the screen uses. Letters, alerts, the silo's inspect text and buttons, the world tab, the satellite's pane, the passes window, both guides and first steps, found with `words list --shown-by`. Workshop pictures that show the old words are flagged by `workshop-cards check` and drawn again |
| LC83 | **A term is defined once** [O, card `lc-read-terms`: one table, read by all three] | Heading, inclination, footprint, longest gap, slot, and LC65's words: one table feeds the tips, the guide page and the display modes (Plain may leave inclination out). **Each term holds its name in each mode and one explanation** [A, from the owner's answer to `lc-read-words`]; a term's tip says its other names ("Engineers call this the launch window"), so a player who changes mode, or reads a guide written in another, is not lost. A kit piece, `KitTerms`, with no game in it. **LC65's words need the table's lookup, so that much of it is built with `lc-s10`**; the tips, the guide page's list and the rest stay in `lc-s11` |
| LC84 | **A kind of mission supplies its own answers** | Its step answers, its sentence and its key entries come from the kind's worker, with a default; the Satellite and Strike choice becomes a strip that takes a third. So another author's launcher, the anti-satellite launcher and LC45's campaigns arrive readable. **A mission at a place in orbit must keep the hour's warning** to anybody who is not an enemy: `OrbitStrikes.NeedsWarning` (Signals and Society 0.605.0, TO12 of [things in orbit](../archive/things-in-orbit.md)) |
| LC85 | **Cut text reports itself** (a sketch) | With dev mode on, the kit's text helper notes each label it had to cut, and a report lists them by window. No game in it: a next game's text helper calls the same note |
| LC86 | **Our other screens, by the same list** (a sketch, a record of its own) | The Fleet board, Mail and Data, the calls window, the Ledger, radar and the boat's own window, each read against [the checklist](#reading-the-checklist). Proposed as a session once `lc-s10` is seen in play [O, card `lc-read-review-round`] |

#### Reading: the words

LC65, rewritten on the owner's answer of 23 Dec 2026: "Perhaps we change the language according to whether the end-user has chosen
Plain, Operator, or Engineer, in the relevant areas?" [O]. English only: every language key, saved key and Def name stays.

- **The mode is the Radio's "Display mode" setting**, which is there already and is Plain by default [code: `RadioMod.cs`]. **No
  setting is added.** Today the mode changes how much working is shown; with this row it also chooses these words.
- **"In the relevant areas"** [O], as the agent reads it [A]: only a word that names a term changes with the mode. The first three
  rows below do; the last three name no term and read the same in every mode.
- **The Engineer's words are today's**, which are the trade's: a player who has learned "window" loses nothing by choosing Engineer.
- **Every word below was the agent's proposal, and the owner took the table** [O, card `lc-read-mode-words`, 23 Dec 2026: "Three
  sets, as proposed"]. A word is one cell of LC83's table, so changing one later is one line.

| The thing | Now | Plain | Operator | Engineer |
| --- | --- | --- | --- | --- |
| The time that gives the most cover | Best time; window | Best time | Best time (launch window) | Launch window |
| The switch for who launches | Launch at the window | Launch by itself | Launch by itself at the window | Launch at the window |
| When a planned launch goes | next window in 9 h | launches in 9 h | launches in 9 h, at its window | next window in 9 h |
| The launch being planned, in figures | With the trial satellite: 4 h | With this launch: 4 h | With this launch: 4 h | With the trial satellite: 4 h |
| The button that takes the best time | Try it | Use this time | Use this time | Use this time |
| A place the player wants covered | Add a planned place | Add a place to cover | Add a place to cover | Add a place to cover |
| How long a launch waits if not ready | Hold up to 6 h | Wait up to 6 h | Hold up to 6 h | Hold up to 6 h |

**Why "Try it" changes in every mode**: it sets the launch time, and "try" promises nothing. **Why "planned place" changes in every
mode**: "plan" then means a launch only. "Hold" is launch crews' own word, so Operator and Engineer keep it.

#### Reading: the mark of a kind

LC76, rewritten on the owner's answer of 23 Dec 2026 [O]. All below is the agent's proposal [A].

- **One mark for each kind: a shape with a capital letter inside**, in the kind's colour. Three signals for one fact, so any one
  of them may fail a player and two remain.
- **Where it is drawn**: at the head of the kind's lanes on the timeline, on the satellite's mark on the flat map, in both keys
  (LC68, LC69) and beside the kind's switch in the filter (LC51). The pass bars on a lane stay plain colour: at 6 px high a letter
  cannot be read, and the lane's head already says the kind.
- **Never smaller than 14 px.** Under that, the shape alone is drawn and the letter is in its tip. This is why the agent leaned to
  letters alone at first; a shape at the lane's head, not on each bar, answers it.
- **Shapes that differ in outline, not in detail**: round, square, diamond, triangle, hexagon, and after those the same five with a
  bar under them. They are told apart blurred or at a glance.
- **Letters chosen so no two kinds can be mistaken for each other**: capitals only, and never both of a pair that mirror or look
  alike (M and W, N and Z, O and Q, I and L, and none of b, d, p, q). A check in the tests holds the shipped kinds to it.
- **The letter and the shape are fields of the kind's Def**, so another author's kind brings its own; a kind with none takes the
  next free shape and the first free letter of its name. Our own kinds' letters are picked in `lc-s11`'s build and shown to the
  owner in pictures before it is committed.
- **Translation**: the letter is a language key, since "M for mail" means nothing in another language; the shape needs none.
- **Cost**: a small texture drawn where a coloured edge is drawn today.
- **Source for the reader's need**: the owner's own words [O]. No study is cited; that a shape helps where letters are confused is
  the owner's judgement and the agent's inference, not a finding we have checked.

#### Reading: the checklist

What LC85 and LC86 hold a screen to [A]. **The owner said yes to its becoming a rule for every game** [O, card
`lc-read-shared-rule`, 23 Dec 2026]. **It now lives in the shared rules** (kit 1.316.0, 23 Dec 2026):
`external/phobos-modkit/rules/designs.md`, under "A screen reads clearly", read before designing or changing any screen, and
D'thorga Companion's pages are held to it too. The rule there is the one to follow and to revise; the seven lines below are the
words it was taken from, kept so LC85 and LC86 read whole.

1. Each part of the screen has a name.
2. Every coloured picture has a key, and no meaning rests on colour alone: a shape, a letter or a word stands beside it.
3. A figure is never cut, and says its time and its unit.
4. A step shows its answer; the last step says the whole in one sentence.
5. One thing has one name, on every screen and in every letter; where a game has display modes, one name in each mode.
6. The keys that work are shown.
7. An empty screen says the next thing to do.

#### Reading: with the other designs

Checked on 23 Dec 2026 with `design-progress brief` and `queue-brief`, `decisions brief`, every unbuilt slice's `touches`, the claims
board and git's last two days [tool]. **No unbuilt slice of another design touches the screen, its timeline, the kit's steps, lanes or
map, or the guide's code, and no handoff is saved.** What changes with this record:

| Design | What changes | Why |
| --- | --- | --- |
| `lc-s8`, this record's sketch | It comes after `lc-s10`. LC45's campaign holds several new launches in the "New launch" band; LC48's helper fills the steps' answers | Else both are planned against the screen as it is today |
| [The in-game guide](../screens-and-first-steps/in-game-guide.md#a-window-names-its-page-23-dec-2026) | A new row, IG16: a window names its page, and its title draws a "?" (the owner's yes). Five more, IG17 to IG21: the guide made easy to find | A covers line names Defs only; LC72 needs a window to open its page. The owner had not known the guide existed |
| [Her tubes](../archive/strategic-submarine-tubes.md#her-tubes-on-the-launch-screen) | A line: her page takes these rows (LC73) | She shares the steps |
| [Remote mail and data](../mail-and-data/remote-mail-and-data.md#links-with-other-records) | A line: its maps and lists take the kit's key and LC70 | Its far screens are not built and stand on the same `KitMap` |
| [The satellite kit](../archive/satellite-kit.md#what-a-next-game-would-need) | A line: another mod's need keeps a line of its own under LC71's heads | Other authors' needs are drawn in **What for** |
| The setup wizard, world industry's places, world lines, signal delay | Nothing | The steps' answers are an overload the wizard need not call; the others draw on the globe, not in this panel |

**Handoffs**: each slice below lists what it touches, so `design-progress handoff` and `plan` read it as they read any slice.

#### Reading: cost

Text only. Each new line is built at the reads the screen has already (every 250 ticks, and where the trial, the place or the span
changes), and drawn as a label. LC60 adds one mark to a lane. LC78 keeps one small object while the game runs. LC85 costs nothing
with dev mode off. **The recording the planner's record still owes, with the screen open over a fleet, is asked for by `lc-s10`'s
build**, before and after (ask the owner first).

#### Reading: the slices

| Slice | Rows | Waits on |
| --- | --- | --- |
| `lc-s10`, reading the screen | LC59 to LC75, LC79 to LC82, and the lookup half of LC83 that LC65 needs | **Built 23 Dec 2026** ([as built](#lc-s10-as-built)), with IG16 |
| `lc-s11`, reach and other authors | LC76 to LC78, the rest of LC83, LC84 | **Built 23 Dec 2026** ([as built](#lc-s11-as-built)) |
| `lc-s12`, cut text reports itself (a sketch) | LC85 | `lc-s10`; its kit half is proposed to phobos-modkit |

#### Reading: the owner's answers (23 Dec 2026)

Nine cards, asked on 23 Dec 2026 and answered the same day in D'thorga Companion [O]. Every option offered is listed; the agent's
lean is marked (lean). **Six answers were the lean with no words added. Three came with the owner's own words, and each rewrote a
row.**

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-read-words` | Take the table (lean) · Take it, but keep "window" · Decide word by word | **Their own**: "Perhaps we change the language according to whether the end-user has chosen Plain, Operator, or Engineer, in the relevant areas?" | **LC65 rewritten**: a name for each mode, from LC83's table; [the word table](#reading-the-words) has a column for each. LC82 and LC83 follow. One new card, `lc-read-mode-words`, for the words themselves |
| `lc-read-best-time` | Yes, until I move it (lean) · No, keep 24 h and offer a button · No, start at "now" | **Yes, until I move it** | LC67 as leaned |
| `lc-read-top-band` | Headings only (lean) · Fold the planned launch to one line · Move planned launches to the Pads view | **Headings only** | LC59 as written; nothing is folded or moved |
| `lc-read-help` | A guide page and a ? on the title (lean) · That, and a short strip the first time · Neither | **A guide page and a ? on the title**, with: "Oh wow, there really is a Guide! I had no idea XD We gotta make it so much more obvious there's one than having to go all the way into the settings to find it. I quite like DMS Codex's approach to things when regarding this." | LC72 as leaned, and its "?" names the guide in its tip. **The guide's record gains IG17 to IG21**, [easy to find](../screens-and-first-steps/in-game-guide.md#easy-to-find-23-dec-2026), from a study of DMS Mech Codex, with three `ig-find-` cards |
| `ig-window-page` | Yes, every window may (lean) · Only Launch control · No ? on windows | **Yes, every window may** | IG16 as written, built in the UI kit with `lc-s10` |
| `lc-read-colour` | A letter for each kind (lean) · A shape for each kind · Colour as now | **A letter for each kind**, with: "Maybe both a letter for each kind and additionally a shape to further help those who are dyslexic?" | **LC76 rewritten**: [a shape with its letter inside](#reading-the-mark-of-a-kind); the checklist's second line says so |
| `lc-read-terms` | One table, read by all three (lean) · Tooltips only · Leave the terms as they are | **One table, read by all three** | LC83 as leaned; it now holds LC65's words too, and its lookup moves into `lc-s10` |
| `lc-read-review-round` | After lc-s10 is seen in play (lean) · Start it now · Not as a round | **After lc-s10 is seen in play** | LC86 as written |
| `lc-read-shared-rule` | Yes, for every game (lean) · Only here for now · Decide after lc-s10 is played | **Yes, for every game** | [The checklist](#reading-the-checklist) went to phobos-modkit's `rules/designs.md` in a session of its own there (kit 1.316.0, the same day) |

**Asked since, from these answers** (none holds a slice back):

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-read-mode-words` | Three sets, as proposed (lean) · Two sets (Operator and Engineer keep today's words) · Two sets, the other way · I will give the words myself | **Three sets, as proposed** (23 Dec 2026) | [The word table](#reading-the-words) stands as written |
| `ig-find-bar`, `ig-find-first-time`, `ig-find-tab` | In [the guide's record](../screens-and-first-steps/in-game-guide.md#easy-to-find-23-dec-2026) | All three are answered there (23 Dec 2026) | The guide's rows IG17 to IG21 |

#### lc-s10, as built

Built on 23 Dec 2026 (Framework 0.869.0, Radio 0.547.0), on the owner's card that day: "Go, build lc-s10" [O]. All of LC59 to LC75,
LC79 to LC82 and the lookup half of LC83. **No setting was added and nothing new is saved.** The parts Part H did not settle are the
agent's [A], for the owner to revise.

- **Why "data +0 h" stood over a best time that adds hours (row 4), found in the code** [code]: the "+" figure counted the next day from
  now, and the new satellite only after its launch. A launch set 24 h ahead, as a new one always was, had no hours left in that day,
  so it read +0 at every place. The best time's figure counts a whole day once it is up. **The owner's card, 23 Dec 2026: "A whole day
  once it is up"** [O]. Both now count so (`LaunchWindowRule.SteadyClock`, held by two rule tests).
- **One difference is left**: for a town or an aircraft the "+" needs home and the place in view together, and the best time looks at
  the place alone. The reason under a "+0" says so there. The timeline's pale part still shows only the next day.
- **Words** (LC65, LC83): `KitTerm` in the kit, one table in `LaunchTerms`, its texts in `PhobosRadio_LaunchTerms.xml`;
  `tests/test_launch_terms.py` holds each term to three texts with the same placeholders. "Do not wait" (Plain) is the agent's word.
  Letters from the Framework's missions serve every mod, so they say "waiting" in every mode rather than following the Radio's [A].
- **The best time taken by itself** (LC67): the search runs in every step once a place and a satellite are chosen, on the same budget. A change of
  the time alone never restarts it. Once the player moves the time, or picks one of Other times, it is theirs until **Use this time**.
- **Lanes** (LC68): four satellites' lanes show before they scroll, two on a panel under 800 px or with the filter open [authored],
  so the flat map keeps its room (LC74).
- **Why it adds nothing** (LC79) is one of three: already covered whenever it passes, never in view, or never in view of the place and
  home together.
- **IG16** needed no change in phobos-modkit: a covers line takes `window LaunchControl` as a name like any other.
- **Against [the checklist](#reading-the-checklist)**: 1 bands headed; 2 keys on the timeline and the three flat maps, with words
  (letters and shapes are `lc-s11`'s, so **some meaning still rests on colour**); 3 figures wrap; 4 answers and the sentence; 5 the
  table; 6 the keys' line; 7 a next thing to do where a band is empty.
- **Not done here**: pictures at 420 px and 1920 by 1080 (LC74) need the game run, so the fit is reasoned, not seen; and the recording
  over a fleet, before and after, is the owner's.

#### Bigger, and unloading (LC87 to LC89)

Built on 23 Dec 2026 (Framework 0.871.0, Radio 0.549.0) from the owner's words that day, with a picture of the screen: "I think the window in
general needs enlarging", "it should be possible to order the unloading of satellite launch silos, etc.", and "There should be separate buttons
for the unloading of fuel and the unloading of the satellite itself" [O]. No setting is added. The figures and the ways below are the agent's [A], for the
owner to revise.

- **LC87, bigger.** The panel wants 820 px on the world map (it was 640) and 520 px on a colony's map (420), still at most 40 % of the screen. It now stands left of
  the clock's block rather than above it (`KitEdgePanel.Tall`), so it runs down to the bar: the height was what the flat map and the board lacked. The steps'
  column is 180 px (150). This replaces the sizes in LC15 and LC17, and for this window the card `lc-s4-edge-clear`'s "above the clock".
- **LC88, the load comes out.** **Unload satellite** on the silo, and a button under the board in Pads for the pad chosen, for every launch point: a strike or
  interceptor silo and a boat's tube could already be emptied at their own buttons, one tube at a time only here. It is at once, with no
  hauler's walk, as those are. The silo's loading then stops until the player picks a load or switches it on, or haulers would put it straight back. **Its fitted parts
  come out with it** (`IPhobosFittedParts.PutBack`); its wear does not, since the game's refuelling uses the item up.
- **LC89, the fuel comes out, by its own order.** **Unload fuel** is a switch, not a press: haulers carry the flasks out by the tank farm's Empty out, and **while it is on
  nothing comes in, by hand or by pipe, and nothing launches**. It does not end by itself, as a tank's does: a silo is kept full by haulers and pipes, which would fill it
  again at once. Without D'thorga Chemistry a silo takes no propellant and has no such button.
- **The four questions.** It lets the player change their mind about a loaded silo, or take its satellite and propellant back for another pad, a sale or a move. It stops a
  silo launching while it is being unloaded. It changes planning: a wrong load costs a haul, not a launch. Outside the silo, haulers, the pipes and any plan
  kept to that pad take notice; a plan says at once that its silo is empty (LC5).
- **Risk**: low. Nothing is lost but the oxygen that boils from its flasks once they are out, 1.5 % a day.
- **Cost**: nothing while nobody unloads; one short list looked up for each joined machine as a pipe shares.

#### lc-s11, as built

Built on 23 Dec 2026 (Framework 0.873.0, Radio 0.550.0), on the owner's card that day: "Go, build lc-s11" [O]. LC76 to LC78, the rest of LC83,
and LC84. **No setting was added and nothing new is saved.** What Part H did not settle is the agent's [A], for the owner to revise.

- **The marks** (LC76) were shown to the owner as a picture before the build was committed; the answer: **"Yes, but H for the big dish"** [O].

| Mark | Kind | Mark | Kind |
| --- | --- | --- | --- |
| Round, C | communications | Round with a bar, L | linear transponder |
| Square, M | mail | Square with a bar, T | radio telescope |
| Hexagon, S | geostationary (it stands in a slot) | Hexagon with a bar, H | the big dish |
| Diamond, R | recon | Triangle, X | another faction's recon |

- **They are 18 px, not the design's 14**: in the picture a letter at 14 to 16 px was muddy, and the round and the hexagon looked alike until the
  hexagon was made flatter. Under 14 px the shape is drawn alone. `KindMarkRule` settles them; `tests/test_kind_marks.py` holds the shipped Defs to
  letters and outlines that cannot be mistaken for each other.
- **Also told without colour**: a place in What for says "needs more" or "has enough" beside its amber or green edge, and on a strike's
  map enemies are triangles, allies round and others square, with no letter.
- **Buttons** (LC77): 24 px, the kit's height, everywhere in the panel. Those under a planned launch go on to a second line where the panel is narrow; at
  520 px they would otherwise have lain over each other.
- **The draft** (LC78) is `LaunchDraft`, held unsaved by `WorldComponent_PhobosSatellitePlans`, so it goes with the game it was begun in and never reaches
  another save. It holds the step shown, the searches and "Planned. It is above." too. Once a rare tick it lets go of a launch whose home is gone.
- **The words** (LC83): nine have one explanation each, in the same table. `KitTerms` makes the tip, with what else the word is called. The guide page's
  list is held to the table by `tests/test_launch_terms.py`, which prints the row to paste: a test rather than a generator, so phobos-modkit needed no
  change. **Plain leaves the inclination out.** "Position" (Plain) and "slot" (Engineer) now follow the mode as well.
- **A kind of mission of its own** (LC84): `MissionPlanning` in the Framework, offered by the kind's `MissionWorker`. Only the loads, the third step's
  answer and its drawing must be given. **Satellite and Strike keep their own steps in the window**; they do not derive from it.
- **Against [the shared checklist](#reading-the-checklist)**: 1 as `lc-s10`; 2 marks and words beside every colour in the panel; 3 no figure is cut; 4 the
  answers are kept; 5 tips and guide from the one table; 6 another kind's steps show their keys; 7 as `lc-s10`.
- **Not known**: the marks at 18 px and the larger buttons have been seen only in a picture and in sums, not in the running game. **Nothing ships that
  uses `MissionPlanning`**, so it is compiled, never run, and is not promised to modders yet.
- **Cost**: a small picture and a letter where a coloured edge was; nothing with the panel closed but one look at the draft every 250 ticks.

### Advised against [A]

- **Dice for a launch failing.** The stuck dish already rolls (`UnfoldingDish.stuckChance`); by the shared rule it follows honest
  data when next touched, and nothing new here rolls.
- **More pages.** The screen has six views and should have fewer.
- **More physics to make launch windows matter.** In our model the time of launch only spaces a new satellite against those already
  up. The agent's view, and a disagreement with the present design: lead with heading and cover, and keep one best time. The owner chose that [O, card `lc-windows`].

## Cost

By the radio's rule, a design states its cost before it is built, and each slice is recorded before and after with
`scripts/perf.py` on the owner's colony (ask first).

- **Closed, the screen costs nothing.** Missions are looked at every 250 ticks as planned launches are today: a short walk of the
  list, and nothing with none planned.
- **The board** reads each launch point's checks every 250 ticks while open: for nine silos, nine reads of a refuelable, a power
  comp, a roof check over the pad's cells and the weather.
- **The timeline** reads kept passes (`SatelliteSky.Track`), as the Cover view does today.
- **The kit map** paints for at most 2 ms a frame, some fifteen frames, then draws one picture; night is a few hundred sums every
  600 ticks. These are the mail map's own figures [code].
- **The searches** move from one frame to the budget: the same sums, spread out.
- **Tracks on the game's globe** are as today: 240 points a satellite every 250 ticks, drawn as lines each frame, only while shown.
- **Owed still from the planner's record:** a recording with the planner open over a fleet. The owner's game now has one.

## Risk and settings

- **No setting of ours is added, removed or changed by this design.** The hold limit (LC12) is a figure on each mission.
- **A mission that asks haulers for its load** (LC11) follows the Framework's existing "top up machines" setting. Low: a satellite
  is moved into a silo, where the player can take it out again.
- **A strike mission** (LC23) puts nothing at risk that a strike by hand does not: it fires only with its keys turned at its time,
  and the owner chose that it always does [O, card `lc-strike-missions`], whatever the "Two keys to launch a strike" setting says.
  So no strike leaves by the clock alone, and the agent's grade is low, for the owner to confirm.

## Saves and removal

- **Safe to add mid-game**: missions load from the present planned launches; pad numbers are given the first time each launcher
  is seen, by the order built, and saved [O, card `lc-s1-pad-number`].
- **Removing the Radio or the Framework** leaves the missions' entries behind, which the game drops, as the planner's do today.
- **Nothing of the player's is moved or deleted** to fit a new rule: a plan pinned to a silo stays pinned.
- **A boat saves three things more** (`lc-s7`): her patrol box by its two corners, the tick her standing order was written, and her last loud noise.
  An older version drops all three.

## The slices

In `config/designs/lc.json`. Each is its own session.

| Slice | What | Rows | Waits on |
| --- | --- | --- | --- |
| `lc-s1` | The silo fix, in the present planner; built (Radio 0.535.0, Framework 0.842.0; [as built](#lc-s1-as-built)) | LC1 to LC6b | Nothing |
| `lc-s2` | Launch points and missions, in the Framework; built (Framework 0.846.0, Radio 0.537.0; [as built](#lc-s2-as-built)) | LC7 to LC14b | Nothing |
| `lc-s3` | The kit map and the spare-time budget; the mail moved onto it; built (Framework 0.844.0, Radio 0.536.0; [as built](#lc-s3-as-built)) | LC38 to LC44 | Nothing |
| `lc-s4` | The other kit pieces (`lc-s4.1`, built 21 Dec 2026, Framework 0.843.0), then the Fleet tab's Board view on them (`lc-s4.2`, built the same day, Framework 0.845.0); [its plan](#lc-s4-planned) | LC32 to LC36, LC37a | Nothing |
| `lc-s5` | The panel beside the globe and its short tab, the board, the timeline and the Orbit flow; the old planner retired; the kit map's names promised; every list on the kit (LC37); planned 22 Dec 2026 ([its plan](#lc-s5-planned)) | LC15 to LC22, LC37, LC14b, LC44 | A go; its seven `lc-s5-` cards |
| `lc-s6` | Strike and defence; [built](#lc-s6-as-built) on 22 Dec 2026 | LC23, LC23a to LC23d | Done |
| `lc-s7` | The boat's page; [built](#lc-s7-as-built) on 22 Dec 2026 | LC24 to LC31, LC24a to LC31a | Done; her fix (SB46) is still to come, and her lamp for it says so |
| `lc-s8` | Later: campaigns, the log, telemetry, the helper (a sketch) | LC45 to LC48 | The Orbit steps seen in play (`lc-s5`), then its own plan |
| `lc-s9` | Filters for what is in orbit, on the globe, the flat map and the timeline; [built](#lc-s9-as-built) on 22 Dec 2026 | LC49 to LC58 | Done |
| `lc-s10` | Reading the screen: named bands, steps that show their answers, one name for one thing in each display mode, keys, uncut figures, a guide page; designed 23 Dec 2026 ([Part H](#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12)), its cards answered the same day | LC59 to LC75, LC79 to LC82, LC83's lookup | **Built 23 Dec 2026** ([as built](#lc-s10-as-built)) |
| `lc-s11` | Reach and other authors: a letter and a shape for each kind, larger buttons, a kept draft, the rest of the table of terms, a mission kind's own answers | LC76 to LC78, LC83, LC84 | **Built 23 Dec 2026** ([as built](#lc-s11-as-built)) |
| `lc-s12` | Cut text reports itself (a sketch) | LC85 | `lc-s10`; its own plan |

`lc-s8` now comes after `lc-s10` as well, so campaigns and the helper are planned against the screen as Part H leaves it. LC86, the
review of our other screens, is a record of its own when the owner asks for it.

## The owner's answers to the cards

Fifteen cards, asked and answered on 20 Dec 2026 in D'thorga Companion, with no words added to any [O]. Every option offered is
listed; the agent's lean is marked (lean). **Thirteen answers were the lean; two were "Both"**, one of them against the lean.

| Card | Options | Answer [O] | What it changes |
| --- | --- | --- | --- |
| `lc-pad-names` | A number, and a name you may change (lean) · A number only · Radio alphabet names | **A number, and a name you may change** | LC1 as written |
| `lc-plan-binds` | The home and the package (lean) · One pad, as today · Ask on each plan | **The home and the package** | LC8 as written: a pin stays for those who want one pad |
| `lc-load-order` | Yes, behind the top-up setting (lean) · Offer it as a button · No, I load by hand | **Yes, behind the top-up setting** | LC11 as written |
| `lc-hold-retry` | Go when the hold clears, within 6 hours (lean) · The same time the next day, as today · Go whenever the hold clears | **Go when the hold clears, within 6 hours** | LC12 as written |
| `lc-tube-heading` | Yes, when it is a planned launch (lean) · Yes, and her own button asks for a heading too · No, keep it random | **Yes, when it is a planned launch** | LC13 as written; her own button stays random |
| `lc-windows` | One best time, the rest behind a button (lean) · Three windows, as today · Make windows matter more | **One best time, the rest behind a button** | LC22's third step |
| `lc-panel-form` | An ordinary window at the right edge (lean) · A tab of the world map's info pane · Both | **Both** | LC16 rewritten: the tab as a short summary with a button that opens the window. More to build in `lc-s5` than the lean |
| `lc-colony-board` | A narrow window from any launch point's button (lean) · A page on the bottom bar · Both | **A narrow window from any launch point's button** | LC17 as written; no button on the bottom bar |
| `lc-old-planner` | Replace it outright (lean) · Keep both for a version · Replace it, and fold the passes window in too | **Replace it outright** | LC22: the passes window stays its own |
| `lc-name` | Launch control (lean) · Launch board · Launches · Launch planner | **Launch control** | The button and the title |
| `lc-strike-missions` | Yes, and it always needs keys turned at its time (lean) · Yes, following the two-keys setting · No, strikes stay by hand | **Yes, and it always needs keys turned at its time** | LC23, and the risk grade: no strike leaves by the clock alone |
| `lc-boat-patrol` | A patrol box · From where she is · Both (lean) | **Both** | LC28 rewritten: a box when one is drawn, her place now otherwise, the screen saying which |
| `lc-kit-map-names` | Once the mail and launch control both use it (lean) · At once, with the slice that moves it · Only when you say | **Once the mail and launch control both use it** | LC44: the names are promised in `lc-s5`, not `lc-s3` |
| `lc-campaigns` | Later, once the Orbit steps are seen in play (lean) · Build it with the Orbit steps · No | **Later** | LC45 stays a sketch |
| `lc-telemetry` | Later, starting switched off (lean) · With the screen, starting switched off · No | **Later, starting switched off** | LC47 stays a sketch |

## The mock-up

A dark, private page with the board, the timeline, the flat map and the Orbit flow, fed by the save's nine silos, their loads and
the one plan, with the mismatch shown as LC5 would show it: <https://claude.ai/artifact/VWAR343RYWMBTqqxxcy3Vu> (private to the
owner; slug `e6d240ee-aba3-423c-b38d-8790928c83e4`). Its source is kept in the ignored `.local/`.
**What it is not**: the game. The silos, loads and plan are the save's [save]; the orbit's track is drawn by the same rule's sums
in outline; passes, cover hours and the planet's coasts are stand-ins, and the page says so on its face.

**A second page, "Reading launch control"** (`reading.html` in the same artifact and folder), walks Part H: the screen as it is
now beside the screen as proposed, with a numbered tag on each addition. Since the owner's answers of 23 Dec 2026 it has a
Plain, Operator and Engineer switch that changes the words (LC65), and each kind's shape with its letter inside (LC76). Its
names and best time are from the owner's three pictures; which kind each satellite is, and where passes fall, are stand-ins.

## Limits and unknowns

- **How the owner's wrong package went up is reasoned from the code, not seen** (LC6): nothing in play recorded it. Haulers choosing
  what each silo holds is the best fit; LC6b's log line will show the next one.
- **Homes on different tiles do give different orbits**, so a mission names its home; only pads within one home are interchangeable.
- **A boat's place at a future time is a promise, not a fact** (LC25): the screen says which it used.
- **The panel's fit beside other mods' world screens is reasoned from their patches, not seen** (LC16).
- **`lc-s1` to `lc-s7`, `lc-s9` and `lc-s10` are built**, and no figure marked [authored] has been played.
- **The panel's 640 px and its fit on smaller screens are reasoned from the kit's figures, not seen** (`lc-s5`).
- **Part H rests on three pictures from one game and a reading of the code.** Why "data +0 h" stood over a best time that adds
  hours (its row 4) is now known from the code ([as built](#lc-s10-as-built)).
- **Part H's words are in the game since `lc-s10`.** The owner chose that they follow the display mode [O]; which word each
  mode uses is the agent's table, which the owner took as proposed [O, card `lc-read-mode-words`].
- **That a shape with a letter reads on the owner's screen is seen in a picture, not in the game** (LC76), at 18 px rather than 14.

## Links

- [A satellite planner](../archive/satellite-planner.md): the present planner, SPL1 to SPL13, which this design replaces the screen of and
  keeps the sums of.
- [The satellite kit](../archive/satellite-kit.md): SK8 the launcher part, SK10 the planner's pieces; LC7 and LC14 build on them.
- [One launch kit](../archive/launch-kit.md): the looks, the weather holds and the propellant the lamps read.
- [Her tubes](../archive/strategic-submarine-tubes.md) and [the submarine's hub](../boats-and-submarines/strategic-submarine.md): part D.
- [The UI kit's round](../archive/ui-kit-2026-12-06.md) and [its guide](../../modding/ui-kit.md): parts E and E2.
- [Radio advice and relays](../radio/radio-advice-and-relays.md#relays): satellites are repeaters in orbit; this record needs nothing new
  from them, only their cover through the day, as the planner's record did.

**Linked from [the F-35B](../aircraft/vehicle-f35b.md)** (23 Dec 2026, design only): JT32: an aircraft's planned strike shows here as marks only, for timing with silos (`lc-s8`), and is never ordered from here (the owner's answer of 23 Dec 2026); a nuclear bomb of hers needs two keys (JW25); her own screens follow `lc-s11`'s letters and shapes.

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026, design only): ascent telemetry on the waterfall (`lc-s8`) is one more kind of traffic on the ledger (SI1, SI2): when `lc-s8` is built it adds a kind as data, and other factions' launches can then be heard by their telemetry. A fixed station given to this screen as an aim point shows the age of its fix (SI37, slice `si-s9`). Launch telemetry's notices come line by line today (12 kept in the owner's save); they take the gathered notice (SI61) the next time that part is worked on. No slice of list `lc` changes.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (22 Dec 2026):** `lc-s1`, the silo fix, is built (Radio 0.535.0, Framework 0.842.0; [as built](#lc-s1-as-built)); so are `lc-s3`, the kit map (Framework 0.844.0, Radio 0.536.0; [as built](#lc-s3-as-built)), and `lc-s4.1`, the UI kit's five pieces (Framework 0.843.0; [as built](#lc-s41-as-built)). `lc-s2`, launch points and missions, is built since (22 Dec 2026, Framework 0.846.0, Radio 0.537.0; [as built](#lc-s2-as-built)). `lc-s5`, the screen itself, is built too (22 Dec 2026, Framework 0.847.0, Radio 0.538.0; [as built](#lc-s5-as-built)), and the satellite planner with it is gone; `lc-s6`, strikes and defence on it, is built the same day (Framework 0.850.0, Radio 0.539.0; [as built](#lc-s6-as-built)); the later slices say below how far each is. **`lc-s11`, a mark for each kind, a kept draft and explained words, is built** (23 Dec 2026, Framework 0.873.0, Radio 0.550.0; [as built](#lc-s11-as-built)). **`lc-s9`, filters, is built** the same day (Framework 0.851.0, Radio 0.540.0; [as built](#lc-s9-as-built)), and so is **`lc-s7`, the boat's page** (Framework 0.852.0, Radio 0.541.0; [as built](#lc-s7-as-built)). **Designed on 23 Dec 2026: [Part H, reading the screen](#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12)** (LC59 to LC86, slices `lc-s10` to `lc-s12`), after the owner found Plan a launch's steps confusing taken together; **the owner answered its nine cards the same day** ([their answers](#reading-the-owners-answers-23-dec-2026)): six as leaned, and three that rewrote rows (LC65, LC72, LC76). **`lc-s10`, its first slice, is built** the same day (Framework 0.869.0, Radio 0.547.0; [as built](#lc-s10-as-built)); `lc-s11` and `lc-s12` each wait on a go. Rows LC1 to LC86, twelve slices (`lc-s1` to `lc-s12`) in
`config/designs/lc.json`. **The owner answered all fifteen cards the same day** ([their answers](#the-owners-answers-to-the-cards)), and
each slice's plan asks its own cards since. Every slice waits on a go, and each build is its own session. The first slice, `lc-s1`, is a fix for a fault the owner met in play and can go ahead of everything else.
**`lc-s1` planned the same day** ([its plan](#lc-s1-planned)): the likely cause of the wrong package was found in the code (LC6), a row
added for it (LC6a), and four `lc-s1-` cards asked; **the owner answered all four as leaned on 21 Dec 2026, and
gave the go the same day**. Built on 21 Dec 2026 (Radio 0.535.0, Framework 0.842.0).
**`lc-s2` planned the same day** ([its plan](#lc-s2-planned)): launch points as one interface, missions saved in the Framework,
a silo loaded for a mission through `lc-s1`'s chosen load, and six `lc-s2-` cards asked, answered on 21 Dec 2026, with the owner's go the same day. Built on 22 Dec 2026
(Framework 0.846.0, Radio 0.537.0; [as built](#lc-s2-as-built)).
**`lc-s3` planned the same day** ([its plan](#lc-s3-planned)): the mail's map has two users (the mail and the calls windows), the
Framework's present budgeted queue does not fit a picture, and the kit's names are all promised, so four `lc-s3-` cards were asked;
**the owner answered all four the same day, each as leaned** ([the answers](#the-owners-answers-to-the-lc-s3-cards)), and gave the go on
21 Dec 2026. Built the same day (Framework 0.844.0, Radio 0.536.0; [as built](#lc-s3-as-built)).
**`lc-s4` planned the same day** ([its plan](#lc-s4-planned)): five kit pieces shaped by two users, launch control and the Fleet tab, whose
Board view is its second piece (`lc-s4.2`); LC37 moved to `lc-s5`; four cards answered in the session. **`lc-s4.1`, the five pieces, is built**
(21 Dec 2026, Framework 0.843.0; [as built](#lc-s41-as-built)), and so is `lc-s4.2`, the Board view (the same day, Framework 0.845.0;
[as built](#lc-s42-as-built)).

# Framework services

**Status (23 Nov 2026):** living; written from the code at D'thorga Framework 0.271.0. Built: settings books and pages, the shared
logger with verbose logging, the game log keeper and error notes, the load line, long jobs over frames, the loop watch, the
Architect's sub-tabs, the colony mood file, drones called home and their wrecks taken home, the sound volume, pictures and
progress bars, rules Defs, optional mods by name, the save helpers, seen-in-play notes and the uninstall sweep. **Passed in game
by the owner:** rows 267 (settings pages), 384 (drones called home), 257 (journeys in the logbook); row 301 in part (the D'thorga
tab: Medical nested under UI Rethemed, Motor pool not). **No verdict given yet:** everything else, including rows 5 (the log
comes back), 114 (verbose logging), 230 (error notes), 303 (the loop watch), 385 (wrecks carried home) and 389 (send someone).

This page says how the Framework's shared services work now: what every D'thorga mod leans on that is not a game system of its
own. Gases, the health layer and building machinery have their own pages ([gases and air](gases-and-air.md), [the health
layer](health-layer.md), [power, top-up and machines](power-and-machines.md)). How to call each service is in [D'thorga
Framework for modders](../../framework-modding.md); how the code is laid out in general is in [How the code is
built](../architecture.md). Why it is this way is in the [decision log](../decisions/framework-services.md) and the
[records](#why-it-is-this-way).

## Read this first (gotchas)

- **Every service is generic.** Nothing here names a mod of ours or another author's, bar the tie-ins it reads by name (Vanilla
  Gravship Expanded's marker, Combat Extended's settings). A service another mod might need goes here in the change that first
  needs it.
- **The core has few Harmony patches**: the Architect's sub-tabs and the loop watch (0.205.0), each standing down by itself when it
  is not wanted, and the dispatches' options on a comms console's call (0.448.0); `building.md` lists them all. Everything else uses the game's own hooks.
- **Logs go through phobos-log**, a sibling repository compiled into this assembly: `Logs.For(mod, part)` in a static field named
  `Logger`, never `Log` (a field named `Log` hides the game's class). Each mod has one line budget, 200 warnings and 50 errors in
  ten minutes, however many parts it has.
- **The game log keeper turns the game's log back on** after its 10,000-message limit, at most 25 times a session, naming the
  loudest message each time. It changes nothing until the game has already silenced itself.
- **Error notes say where our code was on an error's path, never that it caused it.** At most 50 a session.
- **A settings book can span several Mod classes**: D'thorga Patches' tie-ins each add a page to one window; the vehicle systems
  have a book of their own that also writes a Framework setting.
- **Long jobs over frames are never saved.** A job still running at a save is forgotten on load, so every step must leave the map
  sound.
- **The loop watch only tells.** It never changes a job; it names the colonist and the thing once, then keeps quiet for a day.
- **Nothing a service keeps is saved unless named below.** Derived state is rebuilt.

## What it does

### Settings books and pages

Every D'thorga settings window is laid out as the game's own Options window: pages down the left, a search box above them that
searches every page, a tick that shows only changed settings (each marked with a dot), and a button that puts one page back to
its defaults.

- **`SettingsBook`**: one entry in the game's mod settings list. Several `Mod` classes may join one book (`SettingsBook.For(id)`,
  then `Join`); the first to join hosts it, and closing the window writes every member's file. A member may also name another Mod
  whose settings one of its pages changes, so that file is written too.
- **`SettingsPage`**: an ID, an order, a label translated when drawn (a language change shows at once) and, optionally, a test for
  whether it is listed (a tie-in's page only while its mod is active). The book remembers the page last open, for the session.
- **`SettingsList`** draws rows that each take their **default**, so the page can mark, list and reset them, and their label and
  tooltip, so search finds them: sections, ticks, radio rows (two to four options), menu rows, sliders (the game's do not round,
  so neither do ours unless told), round figures as buttons under a slider (`Figures`), notes, amber cost lines, buttons that act at
  once (a removal sweep), and rows a page draws itself.
- **A setting that needs another**: `using (list.Needs(met, label)) { ... }`. The rows inside are indented, and while `met` is false
  they are greyed, cannot be pressed, and name the other setting in their tooltips. Never hide such a row, and never leave it open to
  change to no effect (owner, 31 Dec 2026: "Split and grey"). What needs another **mod** is still not shown without it.
- **Restart**: a setting that needs a restart says so beside its label; closing the window after changing one names it. A change
  put back to its first value is forgotten.
- **The pages each mod has**: a page is one subject, and a page past about twenty rows is split. D'thorga Framework's are Start, windows and
  sound; Machines and power; The world map; Fire, gas and launches; Fields and weather; Speed and logs; Detailed logs; Testing.
- **Settings that change Defs** are read by XML patches through `PatchFlags` (`PatchOperationPhobosFlag`), and take effect at the
  next start. A **switched patch** (`SwitchedPatch`) goes in and comes out with its setting while the game runs, so a busy method
  costs nothing until asked for (first used for rain soaking the fields). `CompLookupLock` is one, on by default: it takes the lock out of
  the game's lookup of a thing's comps, for every mod, and spares the search for a comp class nothing is built on
  ([performance savings](../tools-and-code/performance-savings.md)).
- **`RememberedPart`** finds a map's or a game's component once and keeps it, for questions asked each step or shot. The game's own
  `GetComponent` walks every mod's. A service's `For(map)` goes through it.
- **`SettingsImport`** carries a player's settings across a move of folder or Mod class, once, while the mod has no file of its
  own yet (the seven-to-one merges of 7 Nov 2026 used it).
- **`DisplayMode`**: Plain, Operator or Engineer: the same reason at every depth; Plain never shows a decibel or a percentage.

### Logging

| Piece | What it does |
| --- | --- |
| `Logs.For(mod, part)` | A log per mod or part, headed as the mod in Player.log, sharing the mod's budget; `Logger.Debug` lines only while verbose |
| Verbose logging | "Verbose logging: everything", or a tick per log on the Detailed logs page; saved as the logs' keys |
| `HostLog` | Writes under our own category through the engine's logging library, so a line still reaches Player.log after the limit |
| `GameLogKeeper` | Each frame, paused or not, turns the game's log back on if it has stopped, at most 25 times a session |
| `ErrorNotes` | After an error whose trace passes through `Phobos.` code or a `PhobosDthorga.` Harmony patch, one note per kind of error |
| `LoadReport` | Every mod's one load line: "[Prefix] version loaded. On: a, b. OFF because ...: c."; one per part for mods of parts |
| `KitGuard` (the UI kit; `UiGuard` until 0.475.0, obsolete) | A tab, window or inspect text that throws is logged once in full, rests a few seconds showing one line, then tries again |

- **The loudest message** is counted from the engine's public log stream, which carries every mod's messages: one signature and
  one dictionary lookup per message. It holds 512 kinds of message; when full it drops the rarest half, so a storm that starts long
  after loading is still counted (phobos-log 1.0.2, Framework 0.860.1).
- **Error notes** read only errors, never informational lines (which on 1.7 carry a trace too). A note is queued on whichever
  thread logged the error and written on the main thread at the next frame of play, under our own category, so it never feeds
  itself; an error while a save loads is noted once the game runs. Each quotes up to 120 characters.
- **If a later 1.7 build moves the engine's logging type**, `HostLog` says so once and writes through `Verse.Log` with the
  category as a prefix.

### Long jobs and the loop watch

- **`FrameWork` and `FrameWorkQueue`**: one long job runs a slice per drawn frame, paused or not, so the game keeps responding (a
  strategic blast crossing a map). A subclass says how to start, how to take a step, when it is finished and how much of a frame
  it may use; the queue times it. Cheap while empty.
- **`RoomRebuildHold`** holds a map's room and region rebuild while a slice destroys many things, so the game rebuilds once at the
  end of the slice. It sets the game's private "working" flag by reflection.
- **The loop watch** (`LoopWatch`): a postfix on the game's `Pawn_JobTracker.StartJob` notes, for the player's colonists only, a
  job whose first target is a particular thing (by ID): a hauling job (the game's haul-to-a-cell or haul-into-a-container drivers,
  or theirs) counts as putting it away, any other as fetching it. Three fetch-and-put-away turns within two game hours is a loop:
  one message names the colonist and the thing, then that pair is quiet for a day (all authored). Trails are forgotten once quiet
  and never saved. Behind "Notice when a colonist keeps fetching and putting away the same thing", on by default; with it off, the
  patch stands down.
- **`SendNearest`**: a button that needs a person sends the nearest of the player's colonists free to go (spawned, not downed, not
  in a mental state, not drafted unless allowed, able and able to reach), with the right-click kept for choosing who goes. The
  vehicles' extinguisher was first.

### The Architect's sub-tabs

One D'thorga tab sits on the Architect's bar, in Motor pool's old place beside Vehicle Framework's tab; Motor pool, Farming,
Medical and Radio are its sub-tabs (`PhobosNestedCategoryExtension` names a parent and a button picture).

| Who draws the sub-tabs | When |
| --- | --- |
| Vanilla Gravship Expanded | While it is active: each of our sub-tabs also carries its marker, so it lists them down its side |
| Nobody | Where another mod replaces the Architect (Better Architect; Dubs Mint Menus): each sub-tab is a tab of its own there |
| D'thorga Framework | Otherwise: the parent shows a button per sub-tab, a sub-tab a button back, and a search in the parent finds what they hold |

The two patches (`MainTabWindow_Architect.CacheDesPanels` and `DesignationCategoryDef.ResolvedAllowedDesignators`) apply only
when the Framework is the one drawing. A sub-tab with nothing available yet says why when opened. A button's picture that cannot
be found is a plain white square, never the game's red X. UI Rethemed - Architect keeps a tab it already had in its saved layout,
so Motor pool may stay a tab of its own there.

### Drones called home, and wrecks taken home

A `PhobosRecallDef` names a kind of drone: a pawn sent out from a home that holds its material and running on the game's
mechanoid power cell. It names, by member, the comp, where on it the home is, the comp's own method that sends it home, and the
job it does on the way.

- **Called home in time** ("Call drones home while they can still get there", on): every 250 ticks each drone is called home once
  its power left would barely cover the walk home, padded by half again (drones walk slower than their path promises), plus its
  wait at the platform and ten seconds spare (authored). The path finder prices the walk only when a straight line stretched four
  times comes close; prices are cached and dropped as they age.
- **Wrecks taken home** ("Carry drone wrecks home", on): haulers (Hauling, priority 95, before the game's corpse hauling at 90)
  carry a drone's wreck to its own platform, or to the nearest one with room that holds the same material. The platform takes back
  what the wreck salvages to, as far as it has room; the rest is set down beside it. Nothing is made from nothing.
- The only Def today is D'thorga Patches' for The Dead Man's Switch's drones, through Fortified Features Framework's comp. A name
  that no longer fits makes the Def stand down with one warning.

### The colony mood file

At every save (with "Write a colony mood file at each save", off for new players since 0.889.0), every colonist's thoughts are written to
`PhobosSnapshots/ColonyMood.xml` in the game's save-data folder, including what the game works out live (rooms, pain, beliefs) and
a save does not hold, for phobos-modkit's mood report. It runs while the game writes its save and never touches the save.

### Sounds and volume

- **`PhobosSoundVolumeExtension`** marks a SoundDef as ours; "D'thorga sounds volume" scales every marked sound's sub-sounds from
  their authored volume (remembered, so applying again never compounds), from none to twice as loud. A sound playing takes the new
  volume at its next sample. Authored volumes are set against a comparable game sound.
- A looping sound can play while a condition holds, started and ended with it.
- "Vehicle system sounds on other mods' vehicles too" (on) is drawn on the vehicle systems' Display, sound and stories page and
  saved with the Framework.

### Pictures, progress bars and tabs

- **Dispatches** (0.448.0): what other factions send when asked. A `PhobosDispatchDef` is a kind; `DispatchOffers.For` gives its offers as
  plain data to whatever shows them; `GameComponent_PhobosDispatches` keeps the orders on their way, looks at them every 250 ticks, and has the
  first `PhobosCourierDef` that can go there bring the goods. A target is looked for on arrival, so a gravship is followed. The design is
  [dispatches](../archive/faction-dispatches.md).
- **`DispatchTalk`** (0.453.0) lays the pages out in a negotiation window: as it is for the comms console, and with the line's prices, favours and the
  reading back for a radio call (the Radio Framework's `RadioDispatchTalk`).
- **Help with a breakdown** (0.449.0) is a dispatch whose goods are worked out: each `PhobosTroubleSourceDef` says which of the player's things
  cannot go on and what they lack (`DispatchTroubles`), asked only as a call opens. The gravship's is in the core;
  the vehicles' (0.452.0) reads `VehicleStoppage`: every refusal to start, move or take off now in force, what puts each right, and the destroyed parts.
- **Somebody who comes to work** (0.454.0): a `DispatchVisit` on the order holds their `DispatchTask`s, what they brought, who they are and what they came
  in, and is looked at every 250 ticks. The first `PhobosCarrierDef` that can go there brings them. The vehicles' tasks and the helicopter are in the vehicle
  part (`VehicleTasks`, `DispatchCarrier_Aircraft`). On the road (0.456.0) there is no visitor on a map: the look itself does the work. `PlaceDanger` says whether a faction's people would be in danger at a spot.
- **`GravshipLaunchNotes`** (0.454.0) is the one patch of the window before a gravship launches; whatever should be said there registers with it.
- **`JobWait`**: a wait inside a colonist's job as the game's bar at any zoom and a job line with the time left; the share never falls (`WaitRule`).
- **`MapProgressBar`**: the game's own work bar for work with no pawn's job to carry it (a tank filling, a load tipped), drawn
  directly at the same size and colours, only at the closest zoom and never in screenshot mode. `IDrawsOwnWorkBar` marks a job
  driver that draws the game's bar itself, so D'thorga Patches' Vehicle Framework bar patch leaves it alone.
- **`FadingOverlay`**: a picture over a building that builds and fades with its state (frost on a cold store), as one long-lived
  mote tinted more or less see-through; motes are not saved, so the owner snaps it to its state after a load.
- **`TurningPart`** (0.416.1): a part that turns as it is drawn (a radar's antenna, a dish, a launcher's rails). It moves on by the time the frame took (`TurnRule`), steadily or toward
  an angle, and stands still while paused. **Never work an angle out from game ticks**: six to twelve pass between two frames at the third speed, so 8 degrees a tick was a jump of 48 to
  96. The code guard `turning-parts` refuses it.
- **`PhobosWidgets`**: the gauge, warning light, history graph, heading and tachometer every tab draws the same way.
- **`ITab_PhobosLogbook`**: any thing whose comp keeps a logbook shows it, newest first, each day once as a heading with each
  entry's hour beside its words.
- **`TabState`**, **`PhobosTabs`**, **`ThingFilterWords`** ("chunks and raw resources" for a filter) and
  **`Dialog_PhobosThingFilter`** (a filter window with choices above it).

### Rules Defs and optional mods

- **`PhobosRulesDef`**: the base of every "rules" Def, the starting values a design tunes in play. One instance; the first
  loaded wins, so another mod patches the figures in XML. Read through `Current<T>()`. Player preferences are settings, never
  rules.
- **`OptionalMods`**: mods, types, Defs and stats by name, each lookup cached; a missing one is null, never an error.
- **`CombatExtendedAmmo`** and **`SingleUseWeapons`**: Combat Extended's ammunition system and cook-off, and weapons used up when
  fired (by their verbs, never their names), read by name with no Combat Extended assembly.

### Work types new to a save

- **`PhobosWorkTypeSeedExtension`** on a WorkTypeDef (`Work/WorkTypeSeeding.cs`, Framework 0.354.0): the first time a save runs with
  the work type, each of the player's pawns starts it at its priority for the first listed work type it is able to do (rule
  `WorkTypeSeedRule`; a source the player switched off keeps it off). Once per save, by `GameComponent_PhobosWorkTypeSeeding`, which
  keeps only the names done. D'thorga Patches' Rearm and refuel is the first user ([record](../archive/rearm-and-refuel-work.md)).

### Saves and data

| Helper | What it keeps |
| --- | --- |
| `PartStore` | Data and timers for parts that load only with another mod, under the part's key, in a component that always loads |
| `Logbook` | Entries by kind (`PhobosLogEntryDef`, words in XML with named placeholders), when, where, names as written then |
| `CauseNote` | What caused a condition, when and where ("a bullet hit, 3 days ago, near Amber Anchorage"), saved with the condition |
| `Practice` | Each person's hours at each kind of thing, by load ID, so the dead and departed keep theirs |
| `ScribeHistory` | A history ring as one compact string: the one saved exception to "derived state is never saved" |
| `DeepLoad` | A second try at loading an object whose class has no parameterless constructor |
| `Charges` | Uses held by a thing (a booster pack's starts), saved with it |

### The world map, items and the environment

- **`WorldPlaces`** names places in the player's words ("near Amber Anchorage", else the biome) and real distances (a tile about
  30 km, the owner's figure); **`WorldSeasons`** says when snow comes or lifts at a tile; **`BiomeGround`** reads a tile's typical
  terrain from the game's Defs; **`TileAir`** gives a tile's height above the sea.
- **Power lines** (0.455.0, `PowerLines/`, [the record](../archive/remote-power.md)): `WorldComponent_PhobosPowerLines` holds the stretches, the caravans at work and the
  towns' contracts, and settles who gets what (`PowerFlowRule`, game-free) when something changed and once a game hour. **`CaravanTravel`** answers whether a
  caravan or a convoy stands or travels, and sends either on. From 0.457.0: **`SiteBuild`** (`WorldMap/`), a place on the world map built in stages from what caravans
  bring, for the power places and the radio's radar sites; `PowerStations` and `PowerLineDangers`.
- **World lines** (0.849.0 and 0.853.0, `WorldLines/`, [the record](../world/world-lines.md), [the guide](../../modding/world-lines.md)): anything laid from tile to tile across the world map. A kind of line is a
  `PhobosWorldLineDef` and what it does a `WorldLineWorker`; `WorldComponent_PhobosWorldLines` keeps them. A line that is part of something larger subclasses `WorldLineNet<TStretch>` and keeps itself, as `PowerLineWorks`
  does. Under it is `WorldLineWorks<TStretch>`, a caravan working by itself along it. **`CaravanMachines.Register`** says which machines a caravan has for it, `LineCrew` what they make of the work
  (`LineCrewRule`, game-free, as `WorldLineRule` is for wear and the country). `CaravanTravel.Stuck` says why a caravan on its way does not move.
- **The dangers of the air** (0.458.0, `Skies/`, [the record](../archive/faction-dispatches.md#the-way-there-and-what-is-on-it)): `SkyWay` is a way across the world map, `Skies.Along` says what threatens
  it, and `WorldComponent_PhobosSkies` holds the factions' radar stations and what the player knows of. `SkyRule` is the sum, game-free. `SkySight` (0.460.0) is where a fuller radar sum near the player's
  aircraft joins. **`CrashSites`** (0.459.0) puts the
  place where a flight came down on the world map, with its people and goods. **`StoryMercy`** (0.458.0, `Incidents/`) is the
  chosen storyteller's share in any chance of trouble that is not on its own list, as kind or unkind as that one is. **`FactionWars`** (0.461.0) says who is at war with whom: RimPacts' own list where it is, hostility elsewhere.
- **How things changed** (0.461.0, [the record](../archive/history-views.md)): `TrackLine` keeps a way on the globe as its corners, `TimeStrip` draws rows of marks over time (and since 0.462.0 an amount below them, `TimeStrip.Line`), and `WhatIsNew.Mark` puts a dot
  on a row that says something else than when the player last looked.
- **`ItemFinder`** finds a tool a job needs, on the map or aboard a caravan; **`PackedThings`** lets a list of supplies name a
  building that packs up, found packed in storage or cargo. **`PawnGear`** (0.381.0) lists a comp's kind on what a pawn wears, then
  carries in their inventory (where a Combat Extended loadout puts kit), and names who carries a thing; **`PawnCommands`** adds a
  mod's buttons to a selected pawn through the framework's comp on every pawn race (humanlike only until 0.381.1), since the game
  shows buttons for worn clothes but never for the inventory (first used by the radio's carried hand-helds); a provider that
  fails is logged once by `ProviderFaults` and the rest still draw.
- **Environment helpers**: `HeldTemperature` (a fixed temperature for things held in a cab, a pod, a fridge), `AttachedFires`
  (whether a thing larger than a cell burns, and putting it out), `LargeBlasts` (a blast's wind and heat at a thing),
  `GroundWetness` and `RainSoakedFields` ("Rain soaks open fields", off), `CompPhobosBurnWhenCold` and `CompPhobosNightLight`,
  `MapRegistry` (a per-map list of comps, kept as they spawn).
- **`CompPhobosStandbyBattery`** (0.389.0): a building's standby battery, fitted through a building upgrade that sets `standbyBattery`
  to a `PhobosBatteryChemistryDef`'s level (lead-acid 1, lithium 2), with an optional `standbySolarWatts` panel. The vehicles' house
  battery model, game-free in `StorageBatteryRule`. Its building drives it: it calls `Step` on its rare tick with its draw, whether
  it runs off the grid and whether the grid could charge it, takes `GridWatts` from the grid, and asks `Carries(mostWatts)` when the grid
  is down. First used by the radio's stations. **Since 0.440.0** the upgrade figure `standbySteadyWatts` is a source that never rests
  (`SteadySourceRule`, [radioisotope power](../archive/rtg.md)): it carries the draw first, charges with the rest, and warms the room; and a battery that cut
  out waits until a tenth above its low warning. **Since 0.441.1** that source can crack when its building is wrecked (`RadioisotopeCapsule`, shared with the
  generators); `steadyDustCells` 0 on the comp's properties is for a source that cannot.
- **`RaidHolds`** (0.383.0): one hold per raid. A mod of ours that holds a raid back for a warning (the radio's allied warning;
  later the radar) calls `RaidHolds.MarkHeld(incident, fireTick)` as it queues it. While a held raid is let go (ours from the game's
  queue, Dubs Rimatomics' from its own), `RaidHolds.Releasing` is true and nothing holds it again: our holds check it, and the
  framework skips Rimatomics' ATOM hold and stops Fortified Features Framework's radars catching its pods. Saved
  (`GameComponent_PhobosRaidHolds`, a few entries at most, each gone a day after its raid was due).

### Testing and developer tools

- **Seen-in-play notes** (`Seen.Note`, "Note features as they are seen working (for testing)", off): the first time each feature
  is seen working in a session, a line goes to `PhobosSnapshots/SeenInPlay.jsonl` and the log, for phobos-modkit's test pass and
  D'thorga Companion's Tests page. A note proves the code ran without error, never that the result looked right. "Say when a
  listed test happens (dev mode only)" adds a message when a note stands for a waiting test row.
- **The version ledger** (`GameComponent_PhobosVersionLedger`, Framework 0.287.0, no setting): at each start of a game, new or
  loaded, one line "tick|mod name|version" for every running D'thorga mod whose version changed since its last line. phobos-modkit's
  test-pass reads the lines from saves, so an event a vehicle saved names the version that recorded it, and evidence older than a
  test row's change is never fresh ([test automation](../archive/test-automation.md)). Nothing runs during play.
- **`PhobosTiming`**: a timing scope, free while nothing measures: on in dev mode, or while a tool listens (`SectionMeter`, Framework 0.898.0).
- **The game's own figures for outside tools** (`GameMeter`, Framework 0.380.0, no setting): a .NET meter, `DThorga.RimWorld`, with
  ticks and frames (counters, so a tool shows them per second), the worst frame since the last reading, the game speed, spawned
  pawns and maps. Fed from the framework's per-frame update; Microsoft's dotnet-counters reads it through the runtime's own pipe,
  and phobos-modkit's `rimworld-perf` asks for it while recording. Nothing is saved; nothing runs for it unless a tool listens.
- **The patched Defs dump** ("Write every Def with all patches applied at the next start", dev mode): a patch operation of ours
  keeps the game's patched XML document, then writes it to `PhobosPatchedDefs/PatchedDefs.xml` for phobos-modkit's Def tool.
- **The uninstall sweep** (`CleanupService`): strips every condition a mod's Defs put on pawns, then the player saves and switches
  the mod off. Every mod offers it as a settings button and a dev action that name the mod.
- **Dev actions**: "Framework: game log status", the log probes T1 to T5, "write patched Defs at the next start", and those of the
  other pages.

## How it works

```mermaid
flowchart TB
  CTOR["FrameworkMod constructor"] --> PAGES["Settings book: General, Log and reports,<br/>Detailed logs, Testing"]
  CTOR --> HP["Harmony: sub-tabs, loop watch<br/>(each stands down when unwanted)"]
  CTOR --> GLK["GameLogKeeper.Listen<br/>(engine log stream)"]
  CTOR -->|"when loading finishes"| LR["Load line; sound volume applied"]
  FRAME["Every drawn frame<br/>(paused or not)"] --> GLK
  FRAME --> NOTES["ErrorNotes: write queued notes"]
  FRAME --> FW["FrameWorkQueue: one slice"]
  JOBS["Pawn_JobTracker.StartJob"] --> LW["LoopWatch → LoopWatchRule"]
  RARE["Every 250 ticks"] --> RC["Recalls: call drones home"]
  SAVE["The game writes a save"] --> MOOD["ColonyMood.xml"]
  WG["Hauling work, priority 95"] --> WRECK["Carry a wreck home"]
```

**Per tick**: nothing of these services, beyond the loop watch's postfix when a job starts (one check of the setting and the job's
first target) and the game's own sound and condition ticking.

**Per frame**: the log keeper reads one switch; queued error notes are written; one slice of a long job runs if any is queued.

**On a rare tick** (250 ticks): drones are looked at for a call home.

**On events**: the load line once; a save writes the mood file; seen-in-play notes the first time each key is seen; a settings
window's close writes every member's file.

## Code

All under `src/PhobosFramework/` unless named.

| File | What it holds |
| --- | --- |
| `FrameworkMod.cs` | `FrameworkSettings`, the load line, the settings pages |
| `UI/SettingsBook.cs`, `SettingsImport.cs`, `DisplayMode.cs` | Books, pages, `SettingsList`, `SettingsBookMod`; settings moves; display depth |
| `Patching/PatchFlags.cs`, `Patching/SwitchedPatch.cs`, `Patching/CompLookupLock.cs` | Settings read by XML patches; a patch a setting puts in and takes out; the game's comp lookup without its lock |
| `Rules/UnextendedRule.cs`, `Persistence/RememberedPart.cs` | Which classes nothing is built on; a component found once |
| `Logging/Logs.cs`, `HostLog.cs`, `GameLogKeeper.cs`, `ErrorNotes.cs` | The logger's host, our category, the keeper, error notes |
| `Rules/GameLogRules.cs`, `Rules/ErrorAttributionRule.cs` | The revive cap; reading a trace for our code |
| `LoadReport.cs`, `Kit/KitGuard.cs` | The load line; the screen guard |
| `Work/FrameWork.cs`, `FrameWorkQueue.cs`, `RoomRebuildHold.cs`, `SendNearest.cs` | Long jobs, the rebuild hold, send someone |
| `Work/LoopWatch.cs`, `Rules/LoopWatchRule.cs` | The loop watch and its rule |
| `UI/ArchitectSubTabs.cs` | The sub-tab extension, who draws, the two patches |
| `Recall/PhobosRecallDef.cs`, `Recall/Recalls.cs`, `Rules/RecallRule.cs` | Drones called home; wrecks taken home |
| `Mood/ColonyMoodFile.cs` | The colony mood file |
| `Sounds/PhobosSounds.cs`, `Rules/SoundVolumeRule.cs` | The volume mark and setting, looping sounds, switch sounds |
| `UI/` (the rest) | Progress bars, fading pictures, widgets, the logbook tab, tab state, filters |
| `Defs/PhobosRulesDef.cs`, `OptionalMods.cs`, `CombatExtendedAmmo.cs`, `SingleUseWeapons.cs` | Rules Defs; by-name lookups |
| `Persistence/`, `Items/` | Save helpers; charges, the item finder, packed things |
| `WorldMap/`, `Environment/` | World places, seasons, ground and air; environment helpers |
| `Trade/SellerGoods.cs` (its rule for reading goods one by one, `ReadEachRule.cs`, is in Signals and Society since 0.952.0) | Reading what a town has for sale, so a broken item of any mod's costs only itself (0.945.2) |
| `Debug/`, `Uninstall/CleanupService.cs` | Seen in play, timing, the patched Defs dump, dev actions; the uninstall sweep |
| `external/phobos-log/src/` | The shared logging core, compiled into this assembly |
| `external/phobos-scope/recording/` | Phobos Scope's recorder, compiled into this assembly; `Debug/TimingCaptures` is its adapter |

## Defs and XML

The modders' types, linked to [the reference site](https://phobos-dthorga.github.io/phobos-rimworld/) (pages are
`api/<Namespace>.<Type>.html`):

- **[`PhobosNestedCategoryExtension`][r1]** on a `DesignationCategoryDef`: `parentCategory`, `iconTexPath`. The D'thorga tab is
  `PhobosDthorga` (`Architect.xml`).
- **[`PhobosRecallDef`][r2]**: `compClass`, `homeMember`, `recallMethod`, `interrupt`, `returningJobMember`, `dockTicks`,
  `recall`, `reclaimWrecks`. The wreck work and job are in `Recall.xml`.
- **[`PhobosSoundVolumeExtension`][r3]** on a `SoundDef`.
- **[`PhobosRulesDef`][r4]**: the base class of every rules Def.
- **[`PatchOperationPhobosFlag`][r5]**: XML operations applied only while a registered setting flag is on.
- **[`PhobosLogEntryDef`][r6]**: a logbook entry's kind and words.
- **C# services**: [`SettingsBook`][r7], [`FrameWorkQueue`][r8], [`OptionalMods`][r9], [`LoadReport`][r10] and the rest named
  above.

[r1]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Interface.PhobosNestedCategoryExtension.html
[r2]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Recall.PhobosRecallDef.html
[r3]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Sounds.PhobosSoundVolumeExtension.html
[r4]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Defs.PhobosRulesDef.html
[r5]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Patching.PatchOperationPhobosFlag.html
[r6]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Persistence.PhobosLogEntryDef.html
[r7]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.SettingsBook.html
[r8]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.Work.FrameWorkQueue.html
[r9]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.OptionalMods.html
[r10]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.Framework.LoadReport.html

## Settings

D'thorga Framework's settings this page covers. The full text is in the generated [settings
reference](../settings-reference.md#dthorga-framework-and-dthorga-vehicle-systems).

| Label | Default | Page, section |
| --- | --- | --- |
| Call drones home while they can still get there | On | General, Topping up |
| Carry drone wrecks home | On | General, Topping up |
| Rain soaks open fields | Off | General, Fields |
| Notice when a colonist keeps fetching and putting away the same thing | On | General, Colonists |
| Quicker checks of what things can do | On | General, Performance |
| D'thorga sounds volume | 100 % (0 to 200 %) | General, Sound |
| Vehicle system sounds on other mods' vehicles too | On | Vehicle systems: Display, sound and stories, Sound |
| Keep the game's log going after its message limit | On | Log and reports |
| Say when D'thorga code was part of an error | On | Log and reports |
| Write a colony mood file at each save | Off (settings from before 0.889.0: on) | Log and reports |
| Show gases at the mouse (dev mode); Write every Def with all patches applied at the next start (dev mode) | Off | Log and reports, Developer |
| Verbose logging: everything; Verbose: (one per log) | Off | Detailed logs |
| Note features as they are seen working (for testing) | Off | Testing |
| Say when a listed test happens (dev mode only) | Off | Testing |

The developer section shows only in dev mode. "Write every Def ..." takes effect at the next start; the rest at once.

## Saved data and removal

- **Saved with the game**: the version ledger's lines (`PhobosFramework_VersionLedger`, Framework 0.287.0); `PartStore`'s records
  by key (a record whose mod was removed is kept untouched, in case it returns);
  logbooks, cause notes, practice hours, history rings and charges with the things that own them; nothing else of these services.
- **Not saved**: long jobs, loop trails, recall prices, the sub-tabs' state, error notes, the log keeper's counts, seen-in-play's
  memory.
- **Settings**: `Mod_<Folder>_FrameworkMod.xml` in the game's `Config` folder, keys prefixed `PhobosFramework_` (verbose logs
  under `PhobosFramework_VerboseTopics`).
- **Files beside the saves**: `PhobosSnapshots/ColonyMood.xml`, `PhobosSnapshots/SeenInPlay.jsonl` and
  `PhobosPatchedDefs/PatchedDefs.xml`, in the game's save-data folder.
- **Removal**: each mod's uninstall sweep strips its conditions before the player saves and switches it off. `PartStore` keeps a
  part's data in a class that always loads, so a save never names a class that can vanish ([How the code is built, Saves and
  removal](../architecture.md#saves-and-removal)).

## Tie-ins

Every tie-in is in the [tie-in register](../tie-in-register.md).

- **Vanilla Gravship Expanded**: lists our sub-tabs from its own marker; **Better Architect** and **Dubs Mint Menus** draw the
  Architect their own way; **UI Rethemed - Architect** keeps its saved layout.
- **Fortified Features Framework** (The Dead Man's Switch's drones): called home and their wrecks taken home, through D'thorga
  Patches' Def, by name.
- **Dubs Rimatomics** and **Fortified Features Framework**: their raid holds stand down for a raid already held (`RaidHolds`), by
  name, each only while that mod is active.
- **Combat Extended**: its ammunition settings and one-use verb, by name.
- **phobos-modkit and D'thorga Companion** read the mood file, seen-in-play notes and the patched Defs dump.
- **Better Stacktraces** (remembered by the owner) is the model for error notes; no tie-in.

## Performance

- **Nothing here is measured** on its own. The game log keeper costs one signature and one dictionary lookup per message, by
  design; the probe T5 dev action can time 1,000 messages each way.
- **Shape of the cost**: the loop watch is one postfix on job start; the recall looks every 250 ticks, pricing a walk only when a
  stretched straight line comes close; the frame queue is cheap while empty; the sub-tab patches apply only when the Framework
  draws them; `KitGuard` allocates nothing a frame.

## Limits and known gaps

- **A long job's progress is lost at a save**: it is never saved, by design.
- **The loop watch tells, it does not stop**: the colonist goes on until the player changes something.
- **Sub-tabs under another Architect mod** are each a tab of their own; under UI Rethemed - Architect a tab already in its saved
  layout stays where it was.
- **Error notes count our code on the trace**, which is not the same as our code causing the error; they say so.
- **The log keeper stops after 25 revivals**, about a quarter of a million messages, to spare the disk.
- **Rules Defs: the first loaded wins.** A second mod's instance is ignored, not merged.
- **The base class for interval map components** was considered and is not built; it waits in [outstanding
  work](../outstanding-work.md).
- **The setup wizard** (Framework 0.362.0; questions since 0.571.0): on the main menu, once per install and again for what is new.
  A card per mod (`PhobosSetupPageDef`), a line per other mod loaded (`PhobosTieInDef`), a play style, then questions by topic
  (`PhobosSetupQuestionDef`, `PhobosSetupTopicDef`), each shown only with its mods and after the answers it waits on. The questions
  set settings registered by each mod with `SetupSettings`; the pathway is the game-free `SetupRule`. [Its record](../archive/welcome-kit.md#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026);
  how to write the Defs: [framework modding](../../framework-modding.md#setup-wizard-questions-framework-05710).
  **Alternate looks** are recorded and not built.

## Tests

None of these is a test in game.

- **Rule tests** (`tests/PhobosFramework.Rules.Tests`): `GameLogRulesTests`, `ErrorAttributionRuleTests`, `LoopWatchRuleTests`,
  `RecallRuleTests`, `SoundVolumeRuleTests`, `MessageLevelRuleTests`, `HistoryTests`, `PracticeRuleTests`, `SeenLineRuleTests`,
  `SelfTestTests`, `ConstructorDefaultsRuleTests`, `DefRenameRuleTests`, `ExpiringTests`, `FadeRuleTests`,
  `GroundWetnessRuleTests`, `ReadEachRuleTests`.
- **phobos-log's own tests** (`external/phobos-log/tests`): the budgets, signatures and tallies.
- **Python**: `tests/test_seen_note_cost.py`, `tests/test_test_evidence.py`, `tests/test_no_executing_assembly.py`,
  `tests/test_mod_settings_changes.py`.
- **Dev actions**: "Framework: game log status" and the log probes T1 to T5.
- **In game** ([the test list](../in-game-test-pass.md)): **passed** 257, 267, 384; **passed in part** 301; **waiting** 5, 89,
  114, 230, 303, 385, 387, 389, 443.

## Why it is this way

- **[The decision log](../decisions/framework-services.md)**: every choice, one line each, with who made it and where.
- **Archived records**, kept unchanged for their history: [settings pages](../archive/settings-pages.md), [a shared logging
  framework](../archive/logging-framework-design.md), [pick-up and put-down loops](../archive/pick-up-loops.md), [the Architect
  tab and its sub-tabs](../archive/architect-tabs.md), [the colony mood file](../archive/mood-snapshot.md), [drones called home,
  wrecks taken home](../archive/drone-recall-design.md), and, with [gases and air](gases-and-air.md) and [the health
  layer](health-layer.md), [D'thorga Framework: research and decisions](../archive/phobos-framework.md).
- **Modders' guide**: [D'thorga Framework for modders, Shared helpers](../../framework-modding.md#shared-helpers),
  [Logging](../../framework-modding.md#logging), [Tools for developers](../../framework-modding.md#tools-for-developers) and
  [Pictures, fades and progress bars](../../framework-modding.md#pictures-fades-and-progress-bars).
- **Records kept in place** (they cover services and another system, or services not built): [seen-in-play
  checks](../archive/test-automation.md#seen-in-play-checks-figures-order-parts-and-staleness-18-nov-2026), [mod consolidation](../archive/mod-consolidation.md), [sound generation](../art-and-sound/sound-generation.md), [a
  setup wizard on first load](../archive/welcome-kit.md#a-setup-wizard-on-first-load-9-nov-2026-designed-28-nov-2026), [alternate looks](../art-and-sound/alternate-looks.md).

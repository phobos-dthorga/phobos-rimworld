# The satellite kit: one satellite layer, open to other modders (10 Dec 2026)

**Status (11 Dec 2026):** SK1 to SK14 built. SK1 and SK2 (Radio Framework 0.382.1): the satellite and orbit files are gathered in `src/PhobosRadio/Space/`, held there by the `satellite-layer` code guard. SK3 and SK4 (Framework 0.593.0, Radio 0.385.0): the game-free orbit rules and the kept passes are in D'thorga Framework's `src/PhobosFramework/Space/`. SK5 and SK9 (Framework 0.596.0, Radio 0.387.0): the base for anything in orbit, which Radio's satellite derives from with every saved name kept. SK6 and SK7 (Framework 0.597.0, Radio 0.388.0): kinds of orbit are Defs, and parts are their world object's comps. SK8 (Framework 0.598.0, Radio 0.389.0): the launch call and the launcher part, which the silo is. The owner's four revisions of slice 3 (Framework 0.601.0 to 0.604.0, Radio 0.390.0 to 0.393.0): `Orbit.Launch`, a kind for each satellite item, ageing and the users register in the kit. SK10 (Framework 0.605.0 and 0.606.0, Radio 0.394.0 and 0.395.0): the planner's trial, launch windows, needs, globe, saved plans and cover page are the kit's. SK11, SK12 and SK14 (Framework 0.607.0): the modders' guide, the example mod, and the guide on the reference site. SK13 (Framework 0.608.0, the owner's word of 11 Dec 2026): the kit's names are promised on the stability page. Rows SK1 to SK14. Both rounds of the owner's cards and the build order
are in [the round's page](satellites-and-computers-2026-12-10.md).

The owner, 10 Dec 2026 [O]: **"It's probably best that given the aforementioned now *as well*, we unify our satellite layer and
create something much like the UI Kit we already have going on, not only for ourselves but other modders out there too."**

The owner's card, the same day [O]: **the orbit core goes in D'thorga Framework**, as a kit folder like the UI kit; the Radio
Framework keeps what is radio; names a save holds stay as they are.

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [C] read in code or Defs.

## Read this first

- **Nothing a player sees changes in this record.** It is a move and an opening-up. Every slice must leave satellites behaving as
  they do today; the 935 rule tests that hold the still planet's figures stay green throughout.
- **A save holds the satellite's class and Def by name.** `WorldObject_PhobosSatellite` is in `Phobos.Radio.Services` [C] and stays
  there, by name, for ever (SK9). The kit gains a base under it; the class a save names does not move.
- **Two rules were called `OrbitRule`** [C] (the space one is `SpaceSightRule` since Framework 0.593.0): `src/PhobosRadio/Physics/OrbitRule.cs` (space: slant range, horizon, footprint) and
  `src/PhobosFramework/Rules/OrbitRule.cs` (an aircraft circling). The kit's copy of the space rule takes a new name (SK3), so the
  Framework never holds two.
- **The Framework holds no content** ([mod consolidation](mod-consolidation.md)). The kit is code and Def types; every satellite,
  rocket and silo a player builds ships in a mod. The owner's card of 10 Dec 2026 settles the launcher the same way: the kit has
  the part, mods ship the buildings (SK8).
- **The pattern is the UI kit's** [C]: its own folder and namespace, a test that holds it apart
  (`tests/test_ui_kit_apart.py`), a guide for modders with a worked example the tests keep true (`docs/modding/ui-kit.md`,
  `examples/DthorgaUiExample`), names promised in `docs/modding/stability.md`, code guards. Record:
  [the UI kit](ui-kit-2026-12-06.md).

## What there is today: the census

Read from `src/` on 10 Dec 2026 [C]. "Kit" means it moves to the Framework's kit, or gains a base there; "Radio" means it stays.

| Piece | Where it is today | Goes to | Why |
| --- | --- | --- | --- |
| Slant range, horizon, elevation, footprint (`OrbitRule`) | `PhobosRadio/Physics` | Kit | Geometry; no radio in it |
| An orbit's plane, phase, the turning ground, crosslink line of sight (`SatelliteOrbitRule`) | `PhobosRadio/Physics` | Kit | Geometry |
| A pass, a day's passes over a place (`SkyPass`, `SkyTrack`) | `PhobosRadio/Physics/SkyPass.cs` | Kit | Geometry and time |
| A link's speed through a pass, a pass's take (`SkyModem`, `SkyLink`, `SkyFigures`, in the same file) | `PhobosRadio/Physics/SkyPass.cs` | Radio | Bit rate is radio; the file is split |
| Wear and life (`SatelliteLifeRule`) | `PhobosRadio/Physics` | Kit | Any satellite ages |
| Doppler, the ionosphere, sky antennas (`DopplerRule`, `IonosphereRule`, `SkyAntennaRule`, `SkyAim`) | `PhobosRadio/Physics` | Radio | Radio |
| A thing in space (`ISpaceNode`) | `PhobosRadio/Services/Satellites.cs` | Kit | The one shared idea already; 11 files use it |
| The satellite (`WorldObject_PhobosSatellite`): orbit, place, life, and relay, transponder, channels | The same file; 22 files name it | **Split**: a kit base holds orbit, place and life; Radio's class keeps its name and the radio parts | SK5, SK9 |
| What a satellite carries (`PhobosSatellitePayload`, a `DefModExtension`) | The same file | **Split**: the kit's kind and parts (SK6, SK7); Radio's extension stays as its radio part | Extension in XML |
| Launch (`Satellites.Launch`, `PutInOrbit`, `LaunchRefusal`; `CompSatelliteSilo`; the rocket) | `Satellites.cs`, `Comps/` | Kit: the call and a launcher part. Radio: its silo and rocket Defs | SK8 |
| Kept passes for a satellite and a place (`SatelliteSky.Track`) | `PhobosRadio/Services` | Kit: the cache. Radio: `Now`, `Carry`, `WhyNot` (what a link does with a pass) | SK4 |
| In view, in space, distances (`SpacePath`) | `PhobosRadio/Services` | Kit: `InSpace`, `InView`, `SlantMetres`, `HasSpaceNode`. Radio: `CrossesNow`, `LimitMHz` | Half of it is geometry |
| Homes in orbit (`OrbitalHomes`) | `PhobosRadio/Services` | Kit | A gravship's orbit is not radio; it keeps its own cache today, and joins the kit's |
| Orbital things hidden until found (`OrbitWatch`) | `PhobosRadio/Services` | Radio | It is a radar's doing |
| Passing ships worked by radio (`OrbitShips`) | `PhobosRadio/Services` | Radio | Radio |
| Who uses a satellite (`SatelliteUsers.Register`) | `PhobosRadio/Services` | Kit | The one register-a-provider hook today; it becomes the kit's |
| Reaching factions through satellites, mail, needs (`SatelliteReach`, `SatelliteMail`, `SatelliteNeeds`) | `PhobosRadio/Services` | Radio | Radio's uses |
| Plans, launch windows, trial satellites (`SatellitePlans`) | `PhobosRadio/Services` | Kit: plans and windows. Radio: a need's radio figures | SK10 |
| The passes window and the planner | `PhobosRadio/UI` | Kit: the pages that are geometry (globe, cover, launch windows). Radio adds its columns | SK10 |
| The vehicle dome and satellite paths in vehicles' radio | `PhobosRadio.Vehicles` | Radio's tie-in | Radio |
| The orbit layer in world helpers (`WorldPlaces.SameLayer`, `SkyWay`, `KitGlobe`'s arcs) | `PhobosFramework` | Already there | Used by the kit |

**What cannot be done today** [C]: a mod cannot add a satellite that is not a relay, cannot launch one without our silo, cannot ask
"when is anything of mine over this tile" without the radio, and cannot draw its own on the planner.

## The kit (SK1 to SK10)

A folder `src/PhobosFramework/Space/`, namespace `Phobos.Framework.Space` [A]. Not `Orbit`: the Framework already has an `OrbitRule`
that is about aircraft. Not `Skies`: that folder is the game's sky (flights and crash sites).

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| SK1 | **Built (Radio Framework 0.382.1).** **One folder in Radio first.** Every satellite and orbit file listed above moves into `src/PhobosRadio/Space/`, namespaces unchanged, so what is to be split is in one place. Nothing behaves differently. Built as 17 files from `Services/`, `Comps/` and `UI/` (the silo's load patch with its comp); the four game-free rules stay in `Physics/` for slice 2 to move straight to the Framework, since the rule tests compile that folder by name [A] | **Lets** the next slices be small. **Noticed by**: nobody, by choice; this row is a tidy | None | None |
| SK2 | **Built (Radio Framework 0.382.1).** **A code guard**: no new satellite or orbit code outside the folder (`config/code-guards.json`, guard `satellite-layer`; the four game-free rules in `Physics/`, the vehicles' dome and a row of the mail window are its listed exceptions) | **Stops** the layer scattering again | The gate | None |
| SK3 | **Built (Framework 0.593.0, Radio 0.385.0).** **The game-free rules move** to the kit with their tests: the space `OrbitRule` under a new name (`SpaceSightRule` [A]), `SatelliteOrbitRule`, `SkyPass` and `SkyTrack`, `SatelliteLifeRule`, the `Vec3` record. Radio's rules that use them now reference the Framework's | **Lets** any mod do orbit sums. **Noticed by**: nobody | None: the same sums | Low: a moved rule with a slip in it changes every pass. The tests move with it and must pass unchanged |
| SK4 | **Built (Framework 0.593.0, Radio 0.385.0).** **A test that holds the kit apart**, as the UI kit's does: the kit uses nothing of the Framework but its game-free rules, the world helpers it names and the log; and **nothing of radio**. Kept passes (`SatelliteSky.Track`) move here as the kit's cache, keyed as today (satellite, tile, lap), rebuilt only when a satellite is launched or ends, a place is added, or the lap setting changes | **Stops** radio creeping back in | The cache as today: a day's passes worked out once | None |
| SK5 | **Built (Framework 0.596.0, Radio 0.387.0).** **A base for anything in orbit**: `WorldObject_PhobosSpaceThing` [A], holding the orbit, the place now and at a tick, the life, and `ISpaceNode`. It ticks nothing: its place is worked out when asked, as today | **Lets** a modder's satellite, station or wreck be in a real orbit in a few lines. **Noticed by**: the planner's globe, radar that watches orbit | None new | None |
| SK6 | **Built (Framework 0.597.0, Radio 0.388.0).** **Kinds are Defs.** `PhobosSpaceKindDef` [A]: its world object class, height (low, or geostationary), lap or "the setting's", wear, icon, colour on the planner, and its parts. Never told apart by a Def's name in code | **Lets** a new kind in XML. **Stops** nothing. **Changes** how we add our own. **Noticed by**: the planner's list, the reference site's pages | A Def lookup | None |
| SK7 | **Built (Framework 0.597.0), as the game's comps; the register stays Radio's [A].** **Parts on a kind**: a kind lists parts (world object comps, the game's own way), each with its own Def data. Radio's relay is one part; a recon camera (RS1 in [recon satellites](../space/recon-satellites.md)) another; a modder's weapon or weather eye another. `SatelliteUsers.Register` becomes the kit's "who uses this" register | **Lets** two mods' parts ride one satellite. **Noticed by**: the satellite's page, which lists its parts | Comps tick only if they ask to; ours do not | None |
| SK8 | **Built (Framework 0.598.0, Radio 0.389.0).** **Launch is a call and a part.** `Space.Launch(kind, from, heading, slot, faction)` [A] and a launcher comp any building can carry (loaded payload, refusal with its reason, the launch itself). Radio's silo carries it. **The Framework ships no pad** [O, card of 10 Dec 2026: "Kit has the part, mods ship buildings"; not chosen: a plain pad in the Framework; launching stays Radio's] | **Lets** a modder launch without our silo. **Noticed by**: the launch letter, the planner | An event | None |
| SK9 | **Built in part (Radio 0.387.0): it derives from the base and keeps every name; becoming a kind waits for SK6.** **Radio's satellite becomes a kind, and keeps its name.** `WorldObject_PhobosSatellite` stays in `Phobos.Radio.Services`, now deriving from the kit's base; its Scribe keys are untouched and the base adds none under an old name. Its Def keeps its name and gains a kind. A save from before loads as before; no conversion runs | **Stops** any save breaking. **Noticed by**: nobody | None | **High if done wrongly**: every satellite in a save lost. So: a fixture save with each of the four satellite kinds, loaded by a test before and after, and `python scripts/query-save.py checks` on a copy of the owner's save |
| SK10 | **Built (Framework 0.605.0 and 0.606.0, Radio 0.394.0 and 0.395.0): slice 4A, the trial, launch windows, needs and globe; 4B, saved plans and the cover page.** **The planner's geometry pages are the kit's**: globe, cover over a day, launch windows, trial satellites, saved plans, built on the UI kit (`KitGlobe`, `KitTimeStrip`). A mod adds a column or a need through a register; Radio adds talk and data this way | **Lets** every mod's satellites show on one planner. **Stops** two planners. **Noticed by**: the planner | As today: drawn only while open | Low |

### How SK3 and SK4 were built (Framework 0.593.0, Radio 0.385.0)

- **Where the rules are** [A]: `src/PhobosFramework/Space/Rules/` (`SpaceSightRule`, `SatelliteOrbitRule`, `SatelliteLifeRule`, `SkyPass.cs` with
  `SkyPass` and `SkyTrack`), namespace `Phobos.Framework.Space`; both rule test projects compile the folder by name. `Vec3` is in the core's
  `Rules/` (`Phobos.Framework.Rules`), since the galaxy rules use it too. The Radio keeps `SkyModem`, `SkyLink` and `SkyFigures` in
  `src/PhobosRadio/Physics/SkyLink.cs`.
- **The tests moved with them, with not one expected figure edited**: `SpaceSightRuleTests` (was `OrbitRuleTests`), `SatelliteOrbitRuleTests`,
  `SatelliteLifeRuleTests`, `SkyFromOrbitTests`, and the six facts of `SkyPassTests` that test only a pass (now `SkyTrackTests`); the facts about
  what a pass carries stay in the Radio's tests.
- **The kept passes** [A]: `SpaceTracks.Kept(owner, tile, lap, sky, orbitOf)`, keyed by what the orbit belongs to, the place, the lap and the
  sky's figures, kept a day as before. An orbit is a `SpaceOrbit` (fixed direction or plane, height, when the turning began), asked only when a
  way is first worked out; the figures are a `SpaceSky` (planet radius, least elevation, a home's orbit height, grazing height), which the Radio
  fills from its rules. `SpaceTracks.Over` and `FromOrbit` work one out unkept, for the planner's trial satellite. The Radio's
  `SatelliteSky.Track`, `TrackFor` and `TrackFromOrbit` keep their names and pass through, so no caller changed.
- **Held by** `tests/test_space_kit_apart.py` (the kit uses the game, the core's rules, world helpers, kept answers and the log, nothing of the
  radio; its rules use nothing of the game) and the `space-tracks` code guard (only the kit works out a way across a sky).

### How SK5 and SK9 were built (Framework 0.596.0, Radio 0.387.0)

- **The base** is `WorldObject_PhobosSpaceThing` (abstract), with `ISpaceNode` moved beside it. It holds the orbit (`u`, `v`, the launch tick,
  when the turning began), `Direction`, `DirectionAt`, `Orbit`, `Launch(from, heading, slot)` and the look every 250 ticks that walks it to the
  tile beneath; a derived class gives `HeightMetres` and `LapTicks`, may give `Geostationary`, and does its own work in `Look()`.
- **It saves its orbit under the names it is given** (`SpaceSaveKeys`): the kit's own (`PhobosSpaceU` and so on) for anything new, and for
  the Radio's satellite the names saves already hold (`PhobosSatU`, `PhobosSatV`, `PhobosSatLaunched`, `PhobosSatTurnFrom`), in the same order.
  The class's name, namespace and Def are unchanged, so no class family or conversion is needed.
- **Its life stays the Radio's for now** [A], until Framework 0.601.0 and Radio 0.390.0, when it moved to the base [O, the owner's card of
  10 Dec 2026: "Move ageing into the kit"]. A kind's `wear` (`PhobosSpaceWear`: wear a day, the worn share, the mean days to death and to
  revival, the shadow's glow) makes it age; none, it never does. The base holds the battery and `SpaceLife`, `Worn`, `InShadow`, `Silent` and
  `WornInDays`, ages each look while `Ages`, and calls `OnDied`, `OnRevived` and `OnWornInShadow`. The Radio's satellite keeps its letters,
  words and the setting that stops ageing (its `Ages`), and saves battery and life under the names saves hold (`PhobosSatBattery`,
  `PhobosSatLife`), given to the base as two more `SpaceSaveKeys`. The five figures left the radio rules for the kinds' shared parent
  (`PhobosRadio_SpaceKindBase`), unchanged.
- **Held by** `tests/test_satellite_save_keys.py`: the class a save names is still declared and named by the Def; the satellite saves exactly
  the ten keys a save of 10 Dec 2026 held (16 satellites: FM, linear, geostationary and mail); the kit's own names are none of them; and a
  synthetic save of four kinds (FM, linear, geostationary, big dish; `tests/fixtures/satellite-save/`) holds no key the code does not read.
  The `satellite-layer` guard now also catches a Radio type built on the base outside `Space/`.

### How SK6 and SK7 were built (Framework 0.597.0, Radio 0.388.0)

- **`PhobosSpaceKindDef`** holds `worldObject` (what goes up; its class must derive from the base), `heightMetres` (0: the launching mod's
  low orbit) and `geostationary`. The base's `Kind` is virtual, and its `Geostationary` reads it. Its icon and planner colour wait for the
  planner's move (SK10), which is the first to read them [A]: no field nothing reads.
- **The Radio has one kind for each satellite item** since Radio 0.390.0 [O, the owner's card of 10 Dec 2026: "Six kind Defs, not two";
  built first as two, `PhobosRadio_SpaceKindLow` and `PhobosRadio_SpaceKindGeo`, in Radio 0.388.0 [A]]: `PhobosRadio_SpaceKindSatellite`,
  `Linear`, `Mail`, `Telescope`, `Geo` and `BigDish`. Two abstract parents (`PhobosRadio_SpaceKindLowBase`, `PhobosRadio_SpaceKindGeoBase`) hold
  each orbit's figures once, so nothing is repeated. A payload names its `kind` (none: the communications satellite's); its `heightMetres` and
  `geostationary` are gone. A satellite saves only its item, so no save changes.
- **Parts are the kind's world object's comps** (SK7): the game's own way, so a mod adds a part by patching that Def's `comps`, and each part
  keeps its Def data in its comp properties and ticks only if it asks to. No new code was needed for it.
- **`SatelliteUsers.Register` stays the Radio's** [A], until Framework 0.604.0 and Radio 0.393.0, when the register became the kit's [O, the
  owner's card of 10 Dec 2026: "Move users register to kit"]: `SpaceUsers.Register(source)` takes a source that, given a thing in orbit,
  names the places that use it (`SpaceUser`: a label, whether it is a home, a strength); `SpaceUsers.Of(thing)` gathers every source's, the
  strongest first, kept a look. The Radio is one source: its homes, far ground stations and the places added with `SatelliteUsers.AddPlaces`
  (the old `Register`, which the vehicles tie-in calls for convoys and aircraft), each a `SatelliteUsers.User` carrying its link, its margin
  the strength. The satellite's panel reads only the Radio's users, so it reads as before.

### How SK8 was built (Framework 0.598.0, Radio 0.389.0)

- **The call** is `Orbit.Launch<T>(kind, from, heading, slot, faction, prepare)` since Framework 0.601.0 [O, the owner's card of 10 Dec 2026:
  "Orbit.Launch"; built as `SpaceLaunch.Launch`; the owner first chose `Space.Launch`, which does not compile beside Unity's own `Space` type
  in nearly every file; not chosen: keeping `SpaceLaunch.Launch`]. Inside a class derived from the base, whose `Orbit` property shares the
  name, it is written in full. It makes the kind's world object, lets `prepare` set what decides its orbit, launches it and
  adds it to the world. The Radio's `PutInOrbit` goes through it.
- **The part** is `CompPhobosLauncher`: loaded as fuel, the item noted as it goes in (the Radio's load patch, moved to the kit as
  `LauncherLoadPatch`), `Block()` and `Refusal()`, and `Launch<T>`, which spends the load, puts it up and raises the rocket with its smoke.
  A payload names its kind with `PhobosSpacePayload`; the Radio's `PhobosSatellitePayload` derives from it.
- **The silo keeps its names and words**: `CompSatelliteSilo` and its properties derive from the kit's, the properties set the saved name
  `PhobosSiloLoaded`, and `Says` gives the silo's own refusals, so nothing a player reads changes. The kit's own words for any other
  launcher are in `PhobosSpace.xml`. Letters, notes and the dish that sticks stay in `Satellites.Launch`.
- **Held by** `tests/test_satellite_save_keys.py` (the silo keeps `PhobosSiloLoaded`, and the launcher saves only under its `saveKey`).

**Where a class must move after all**, the Framework already lets a saved object load as the copy of its class its own mod holds
(class families, Framework 0.309.0; `docs/modding/stability.md`) [C]. SK9 is written so that it is not needed.

### How SK10 was built, slice 4A (Framework 0.605.0, Radio 0.394.0)

Cut in two as slice 3 was [A]: 4A moves the geometry that decides what the planner shows, 4B what it keeps and lists. The planner window, its
views, words and layout stay the Radio's in 4A; only the pieces under them moved.

- **The trial** is `SpaceTrial` (abstract): heading, slot, launch time, version, plane, `DirectionAt` and `Track`, moved from `TrialSatellite`
  with no sum changed. A derived class gives the launch tile, height, lap, sky and slot reach. The Radio's `TrialSatellite` keeps its item and silo.
- **The window search** is `LaunchWindowRule`, a game-free rule moved word for word from the Radio's `LaunchWindows` (the ranking, the hour
  apart, the passes over a day, which heading beats which), held by `LaunchWindowRuleTests`; `SpaceWindows` reads the world for it. **Needs** are
  `SpaceNeeds.Register(key, serves)`: the Radio registers `PhobosRadio_Talk` (satellites that pass calls on) and `PhobosRadio_Data` (those that
  carry data), so its `LaunchWindows` is a thin wrapper and gives the same windows for the same save.
- **A thing in orbit gives its `Sky`**, and the base works its kept way over a tile by it (`TrackOver`), with the same key the Radio's
  `SatelliteSky.Track` used, which now calls it. One with no sky shows on the globe but in no window.
- **The globe** is `SpaceGlobe`: every mod's things in orbit, their tracks over two laps and footprints, and the trial, pale; the Radio's
  `LaunchControlMarks` calls it while launch control is open on the world map, and marks its places (`SatellitePlannerGlobe` did until Radio 0.538.0).
- **Kinds gain `plannerColour` and `iconPath`** [A, owed from SK6]. The Radio's six kinds take the colours the planner has always drawn (the
  HF rose's: talk green, mail blue, the telescope amber, geostationary violet) and their items' pictures. The planner reads the colour for every
  track, footprint, row and legend entry, and the icon beside each kind in the trial's menu, the one thing a player sees change.
- **The UI kit** may now be used by the satellite kit (`tests/test_space_kit_apart.py`), as the record always said the planner would be.
- **Held by** `tests/test_satellite_save_keys.py`, which now holds the plans' saved names too (the plans component, `PlannedLaunch`'s seven
  keys, `PlannedPlace`'s four), extended before anything moved. Test rows 2243 (the planner) and 2244 (the slice 3 revisions).

### How SK10 was built, slice 4B (Framework 0.606.0, Radio 0.395.0)

- **Saved plans** are `SpacePlannedLaunch` and `SpacePlannedPlace`, kept by `WorldComponent_PhobosSpacePlans<TLaunch, TPlace>`, which warns
  before a launch, launches on time through `Orbit.Launch` and drops a plan whose silo or item is gone, as the Radio's did. **Each saves only
  under the names a mod gives it** (`SpaceLaunchKeys`, `SpacePlaceKeys`, and the two list names), the pattern of `SpaceSaveKeys`: the Radio's
  `PlannedLaunch`, `PlannedPlace` and `WorldComponent_PhobosSatellitePlans` keep their names and every key, and since the lists are typed as
  the Radio's own classes a save still writes no class name for an element. The Radio's place keeps its voice and data columns itself.
  A planned launch's fields are now `item` and `launcher` (they were `kind` and `silo`): no save holds a field's name, only its key.
- **The cover page** is `SpaceCover`: a place's cover over a day by every mod's things in orbit, with or without the trial, and a need's
  (`NeedOver`), moved from the planner window with no sum changed; `SatelliteNeeds.SpansOver` forwards to it.
- **Columns** [A]: rather than a register for columns, a need now carries an optional label (`SpaceNeeds.Register(key, serves, label)`), and the
  needs page lists every need another mod registers under the Radio's talk and data, with its hours a day and longest gap. A column needs
  nothing more than a need, so one register serves both.
- **Held by** `tests/test_satellite_save_keys.py`, which now reads the plans' keys from their key records and list names, and holds that the
  kit's bases save by no fixed name. Test row 2245.

## Opened to other modders (SK11 to SK14)

| Row | What | Notes |
| --- | --- | --- |
| SK11 | **Built (Framework 0.607.0).** **A guide**, `docs/modding/satellite-kit.md`: gotchas first, a table of the pieces, a worked example quoted word for word and held true by a test, as `docs/modding/ui-kit.md` is | Linked from `docs/modding/README.md` and `docs/framework-modding.md` |
| SK12 | **Built (Framework 0.607.0).** **An example mod**, `examples/DthorgaSatelliteExample` [A]: one new kind with one part (say, a beacon that marks the tile beneath it), launched from its own small pad, referencing `PhobosFramework.dll` without shipping it | It is also the proof that the kit needs no radio |
| SK13 | **Built (Framework 0.608.0, the owner's word of 11 Dec 2026): promised from 0.608.0, the version that gives the promise, since names changed after SK8 shipped (`Orbit.Launch`).** **Names promised** in `docs/modding/stability.md` from the version that ships SK5 to SK8: public names may gain and never lose; anything replaced stays `[Obsolete]` until the next first-number version | The owner's rule for the UI kit, applied again [A] |
| SK14 | **Built (Framework 0.607.0).** **The reference site** (`scripts/reference-site.py`) gains the kit's types; the gate already fails an XML-facing type with no summary | Nothing to build beyond the summaries |

### How SK11, SK12 and SK14 were built (Framework 0.607.0)

- **The guide** is `docs/modding/satellite-kit.md`: gotchas first, a table of every piece, then the example's files whole, each marked
  with the file it is from. Listed in `docs/modding/README.md`, with a section in `docs/framework-modding.md`.
- **The example** is `examples/DthorgaSatelliteExample`, as the record proposed [A]: an orbital beacon made at a machining table, loaded
  into a beacon pad of its own as fuel, launched north-east by the pad's button on the kit's launcher part, and in orbit a kind of its own
  500 km up with one part, a world object comp that rings the ground beneath it while selected and names it. Its lap is worked out by
  Kepler's third law with Earth's figures [approximation]. It never ages (its kind has no wear) and gives no sky, so with the Radio
  loaded it shows on the planner's globe but in no cover or window. Vanilla pictures only. The gate builds it and checks its XML.
- **Held by** `tests/test_satellite_example.py`: every file the guide quotes is in the example word for word; nothing in it names the
  Radio, and its project references the Framework alone; the item, kind, world object and classes name each other; the pad takes the
  beacon as fuel; its load is saved under a name of its own; and every text is written and filled.
- **The reference site** already read the kit's code; it now lists the guide too (`config/reference-site.json`). Every type of the kit
  has its summary.

Naming, by the brand rule: the kit has no name players see. Modders read "the satellite kit of D'thorga Framework" (and the spelling
"dthorga" on any public page). Code keeps the `Phobos` prefix.

## The four questions, for the whole kit

It is plumbing, so three answers are "nothing", **on purpose**: it lets the player do nothing new, stops nothing, and changes nothing
about how they play. **What outside notices** is other authors, and through them the player: one planner, one alert style and one
set of pass times for every mod's satellites.

## Cost

Nothing is added to a tick or a frame. The kit keeps what Radio keeps today: a day's passes per satellite and place, worked out once.
**More kinds means more satellites**, and each costs its kept passes for each place that asks. The planner's cost with a large
fleet is owed a `perf.py` recording already (SPL5); it should be made before SK10 moves the pages, and again after.

## What a next game would need

The game-free rules (SK3) could serve any game with a round world. The base, the Defs, the comps and the planner are RimWorld's. If
a second game wants orbits, the rules go to phobos-modkit's shared code then, in one move, with their tests.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X38: a satellite is one of a device's ways home under the way-finder (RMD16 to RMD20), and may be pinned or forbidden.

**Added by [launch control](../space/launch-control.md)'s first slice** (Framework 0.842.0): a launcher's pad number and name (LC1), a planned launch's
parts (`SpacePlannedLaunch.fitted`, saved under `FittedKey`) and the match, `SpacePlans.Matches` and `Fit` over the game-free `PackageRule` (LC4).
The numbering (`LaunchPadRule`) and the match are game-free; the map label and the haulers' search are RimWorld's.

**Linked from [launch control](../space/launch-control.md)** (20 Dec 2026; its later slices are design only): the launcher part (SK8) becomes one kind of launch point, and a
planned launch (SK10) one kind of mission; the promised names stay, marked obsolete where replaced (LC7, LC14).

**Linked from [launch control's Part H](../space/launch-control.md#part-h-reading-the-screen-lc-s10-lc-s11-lc-s12)** (23 Dec 2026, design only): a need
another mod registers (SK10) keeps a line of its own in **What for**, never cut, under the heads "Now" and "With this launch" (LC70,
LC71); and a kind of mission is to supply its own step answers, sentence and key entries, with a default (LC84). Both add to what the
kit promises; neither renames anything.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV6 and SV39: a casting relay as a payload, and a lost stack's burst heard through this kit's beacons, never a second kind. [The beacon's plan](../other-mods/altered-carbon-plans.md#the-stack-beacon-sv-s6) (28 Dec 2026): one distress beacon for every design, SV110. **Whichever slice comes first builds it.**

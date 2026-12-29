# New mods since 23 Nov: checks, faults found and tie-ins (7 Dec 2026)

**Status (22 Dec 2026):** the C-130's and C-295's sky traffic and raids are built (Radio 0.542.0, Vehicles 0.171.0; [the Apache and Alligator](attack-helicopters.md)); its airdrops beside ours (NM3) are studied: no clash, one weighing fault of ours, four cards wait ([the C-130's hold and airdrops beside ours](c130-airdrops-beside-ours.md)). **Earlier (17 Dec 2026):** Potemkin Villager's updates of 9 and 16 Dec read ([below](#potemkin-villagers-updates-of-9-and-16-dec-read-17-dec-2026)): the Harrier's and A-10's new flares fixed (Framework 0.736.1), card c130-c295-systems answered "Both, in one slice" and built (Vehicles 0.160.0, Framework 0.737.0, Patches 0.63.0; radio sky traffic and raid presets since 22 Dec; airdrops not yet), card vsf-startup-report-dec17 waits. **Earlier (8 Dec 2026):** NF1 to NF3 built (Framework and Patches, Unreleased, 8 Dec 2026; NM2 comes with NF1, since the C-130's dispenser is the framework's); NF6 built as a log line (Patches, the same day); NF4 built the same day in each mod, the oxygen kit's wick on its own (Medical), except the 21 parts' smelt products, a question on the Decisions page (parts-smelt-back); NF5 and the NM tie-ins not built; VehicleRaid Framework studied (NM15, [below](#vehicleraid-framework-studied-nm15-8-dec-2026)). Until then (7 Dec 2026) record only: nothing built from it. Faults of ours found (NF1 to NF6) and tie-in candidates (NM1 to NM16)
are proposals for the owner; the owner's mod list was refreshed in its own commit the same day. All five of the owner's cards are
answered (8 Dec 2026, [below](#questions-for-the-owner)): the aircraft faults (NF1 to NF3) go first, then NF4, and the Companion and kit
session builds the review tool. A handoff for the sessions that build them is in `.local/handoff/2026-12-08-new-mods-fixes.md`.

**A research record.** The owner, 7 December 2026: "I have added many new mods to my Rimworld game … do not only a bunch of checks
on them to make sure everything is okay for both my game and our own mods, but also, check for any worthy tie-ins between our mods
… keep the ones which are activated and *possibly* make use of the *new ones* which are *only deactivated* right at this moment.
… This is strictly a research and record purview." The owner's cards the same day: the baseline is the last recorded list (23 Nov
2026), the list is refreshed, the open sessions are asked what they build next, and the review tool is designed but not built
([mod-review-tool.md](mod-review-tool.md)).

How to read it:

- **[tool]** was shown by one of our tools on 7 Dec 2026 (the command is named); **[code]** was read in source: ours, the source a
  mod ships in its folder, or our decompile of a mod with no public source (`.local/decompiled/VTOLSupplemental-1.7-2026-12-07`, made
  7 Dec 2026 from the installed build; it stays in `.local/` and is summarised here in our words); **[page]** is a mod's Workshop page and
  its newest comments (`scripts/workshop-research.py report`, 7 Dec 2026); **[I]** is our inference; **[A]** is the agent's choice, for
  the owner to revise.
- **NF rows** are faults of ours the review turned up. **NM rows** are tie-in proposals in the
  [cross-links record's](soft-dependency-crosslinks.md) layout: each says what it **lets** the player do, what it **stops**, and how it
  **changes** play. Kinds: **XML**, **C#** (by name), **hook**.
- Authors are named with their Workshop page; Steam only hosts their work.

## Read this first

1. **Supplemental Framework for VTOL Vehicle takes over parts of the other aircraft mods at start-up, and four fixes of ours lose
   their aim** [tool, code]. It removes the Hind's, Mongoose's, Transport Helicopters', Close Air Support's and the Prowler's own
   Harmony patches for the mechanics it carries, and swaps their components, jobs and turrets for its own types (the log: "Took over
   126 mechanic copies from older mods; 19 settings imported; 156 components, buildings, jobs and turrets now the framework's").
   Our code that reads those mods' types by name now misses:
   - **Our flare tie-in (ACM16, "one stock: his")** reads each author's `CompFlareDispenser` by name; every one of them is now the
     framework's `VTOLSupplemental.Transport.CompFlareDispenser`, so the aircraft fall back to our own magazine (NF1).
   - **Rearming keeps to one kind of ammunition** patches the Hind's and Mongoose's own rearm classes; their rearm work and job are now the
     framework's `Rotorcraft` copies (NF2).
   - **The C-130 Hercules gets neither our rearm fixes nor our aim scatter**: it runs on the framework's own fixed-wing copy, which our
     fixed lists do not name (NF3).
   - The Harrier's, Close Air Support's and the Prowler's flight, guns and rearm are **not** taken over (only their flares are), so our
     patches still reach them; the save check "each jet's guns are its own mod's copy" found nothing wrong on 6 jets [tool].
   - **Who fixes it:** a session the owner names; NF1 is one line (the framework's dispenser has the same `flares`, `Installed` and
     `flaresPerSalvo` [code]).
2. **That takeover costs about 88 seconds at every start** [tool]. `python scripts/startup-impact.py mod
   potemkinvillager.vtolsupplemental`: 88.1 s in both launches with today's list, 87.5 s of it in `VTOLSupplemental.Takeover.Run()`.
   Time to the main menu went from 130 to 187 s (6 to 7 Dec) to 208 to 223 s. Its takeover asks Harmony about every patched method in
   the game once for each mechanic it takes over [code], so a large mod list pays most. The owner can switch a takeover off in its
   settings (none are off now [tool]); that keeps the older copy, which is what our code expects, but is not measured for speed.
   **Owner (8 Dec 2026): wait a week before any report**, to see whether the mod's next update changes it.
3. **Our own mods log about 42 "Config error" lines at start** [tool: `triage-log.py`, today's log] (NF4). Most are harmless
   warnings; one changes play: `PhobosMedical_FieldOxygenKit`'s explosive counts its wick down only in `CompTick` [code], which its
   ticker never calls, so a lit kit never goes off. The fuel pump's and depot bay's messages are cosmetic: both are tanks with a
   consumption rate of 0 [tool: `query-defs.py patched`].
4. **Adaptive Vehicle Gate: a player says it "does not work with GTek's vehicles"** [page, 7 Dec 2026], and the owner runs two GTek
   vehicles. Its gates have no Vehicle Framework code [code: its DLL's names], so how vehicles path through them is the open question
   (NM8).
5. **Hatshots had a severe fault on RimWorld 1.7.5028** [page]: every pawn invisible and errors without end after a pawn with its own
   start-up injuries spawned (reports name Alpha Animals, Milira and Apex Mechanoids; the owner runs Apex Mechanoids). The author pushed
   a fix on 7 Dec 2026, the date of the installed build [tool]; make sure Steam has updated it before the next start.
6. **The switched-off mods:** VehicleRaid Framework is the riskiest to switch on (about 278 patches deep in Vehicle Framework, several on
   methods we patch); RimExodus Delta-V is an alpha that needs Launch into empty space, which declares RimWorld 1.6 only; Weathering is
   the safest and the best fit with our Weather (NM14), and the owner keeps it off (8 Dec 2026). Details in [the switched-off mods](#the-switched-off-mods).
7. **No Def of ours clashes with a new mod's, and no new mod patches our Defs** [tool: `query-defs.py sql`]. The known-problems feed
   has nothing new for this list [tool: `mod-list check --known`], and the newest save passes all 22 save checks [tool].

## What changed since 23 Nov

From `python scripts/refresh-mod-list.py` (7 Dec 2026), against the list committed on 23 Nov 2026: 383 on and 29 off then, **399 on and
34 off now**. RimWorld moved from 1.7.5014 to 1.7.5021 by its version file (the log says 1.7.5028). The mods' own rules show no missing
requirement, no load-order break and no declared incompatibility; 81 mods do not declare 1.7 (98 on 23 Nov).

| Newly on | Author | What it is |
| --- | --- | --- |
| [Ascension Megacorp](https://steamcommunity.com/sharedfiles/filedetails/?id=3678583415) | AobaKuma, Prototype-Alpha and others | A corporate faction: mechs, a debt-and-bonds trader, mining raids |
| [Automaton Turrets](https://steamcommunity.com/sharedfiles/filedetails/?id=3850838015) | SHSH554 | Seven powered turrets, one a dazzling searchlight |
| [Whereabouts](https://steamcommunity.com/sharedfiles/filedetails/?id=3840582908) | Black Phoenix | Search the world for missing colonists from the comms console |
| [Drill that asteroid! (VFE Factory patch)](https://steamcommunity.com/sharedfiles/filedetails/?id=3850701769) | Cordax | Asteroid processes for the Factory drill platform |
| [[LTS]Furnishing 1.7](https://steamcommunity.com/sharedfiles/filedetails/?id=3848880397) | Kyyndle | About 130 furnishings: 35 doors (hangar and blast doors), lights, a freezer |
| [Intimacy - Friends n' Lovers](https://steamcommunity.com/sharedfiles/filedetails/?id=3498422643) | rosaline | Relationships and intimacy (no tie-in sought) |
| [DMS Character Editor Support](https://steamcommunity.com/sharedfiles/filedetails/?id=3845313225) | lzzd | Character Editor accepts Dead Man's Switch pawns |
| [Transport Aircraft: C-130 Hercules](https://steamcommunity.com/sharedfiles/filedetails/?id=3852203901) | potemkinvillager | A 21×17 transport: hold for vehicles, airdrops, gunship, sprayer, flares |
| [Transport Helicopters](https://steamcommunity.com/sharedfiles/filedetails/?id=3847663436) | potemkinvillager | Chinook, Caracal, Griffon (**already tied in**: [transport-helicopters.md](transport-helicopters.md)) |
| [Supplemental Framework for VTOL Vehicle](https://steamcommunity.com/sharedfiles/filedetails/?id=3850384375) | potemkinvillager | The shared framework his aircraft mods move onto; the C-130 needs it |
| [Bigger Gravships](https://steamcommunity.com/sharedfiles/filedetails/?id=3522759531) | RedMattis | Settings for grav engine reach, thrusters, tanks |
| [RimThunder Functional Furniture Expanded Rework](https://steamcommunity.com/sharedfiles/filedetails/?id=3852233629) | RimThunderTeams | Garage doors, a checkpoint barrier, street lamps, a lathe |
| [Hatshots](https://steamcommunity.com/sharedfiles/filedetails/?id=3848833161) | tk421storm | Headgear flies off on a downing head hit |
| [Adaptive Vehicle Gate](https://steamcommunity.com/sharedfiles/filedetails/?id=3851653350) | chezhou9413 | Gates of any length that join from 1×1 pieces |

Ours newly on since 23 Nov: D'thorga Chemistry, D'thorga Radio Framework, D'thorga Weather.

| Newly subscribed but off | Author |
| --- | --- |
| [Location Matters](https://steamcommunity.com/sharedfiles/filedetails/?id=3840582600) (study only: [location-matters-lessons.md](location-matters-lessons.md)) | Black Phoenix |
| [Launch into empty space](https://steamcommunity.com/sharedfiles/filedetails/?id=3532333408) | siiftun1857 |
| [VehicleRaid Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3667863988) ([source](https://github.com/Gabrieel1483/VehicleRaid-Framework)) | gabrieel1482 |
| [Weathering](https://steamcommunity.com/sharedfiles/filedetails/?id=3850358035) | Jongsh |
| [RimExodus: Delta-V [ALPHA]](https://steamcommunity.com/sharedfiles/filedetails/?id=3844207954) | Laurence-042 |
| [Research Commission](https://steamcommunity.com/sharedfiles/filedetails/?id=3822832387) (switched off; our telescope tie-in to it is safe off) | Marukun |

## Health of each new mod

Comments: the newest up to 50 per page, read 7 Dec 2026 [page]. Harmony: `python scripts/query-patches.py mod <id>` [tool]. Start-up:
`startup-impact.py` [tool], two launches with this list (trust only a difference that repeats). Verdicts are [A].

| Mod | 1.7 | Harmony | Shared with ours | Players say | Start-up | Verdict |
| --- | --- | --- | --- | --- | --- | --- |
| Ascension Megacorp | yes | 15 | `Projectile.Launch` (postfix, harmless) | A map-generation config error, fixed by the author (Oct); mining raids pollute | small | Keep |
| Automaton Turrets | yes | none | none | Quiet | small | Keep |
| Whereabouts | yes | 9 | none; both add a comp to `Settlement` | Quiet; the author answers | small | Keep |
| Drill that asteroid! | yes | 3 | Pipe System `ProcessesOptions` (ours is a postfix; low risk) | No comments yet | small | Keep |
| [LTS]Furnishing 1.7 | yes | 2 | fire heat (NF5); `DoBillsCook` (both add stoves, both kept [tool]) | An older build broke pathing with other mods' doors; fixed in this build | 1.1 s | Keep |
| Intimacy | yes | 12 | none | Bugs fixed promptly by the author | small | Keep |
| DMS Character Editor Support | yes | 1 | none | Quiet | small | Keep |
| C-130 Hercules | yes | 45 | many Vehicle Framework methods; NF3 | Two comments, new today | 1.1 s | Keep; NF3 |
| Transport Helicopters | yes | 38 | `ApplyDamage`, `Projectile.Launch`, upgrade tree; already tied in | Quiet; the author answers | small | Keep |
| Supplemental Framework for VTOL Vehicle | yes | 255 | launcher, repair, damage, gizmos, destroy | One comment, new today | **88 s** | Keep (the C-130 needs it); NF1 to NF3; question 1 |
| Bigger Gravships | yes | 1 | `GenerateImpliedDefs_PreResolve` (ours too, in Factory) | Settings that sometimes do not apply; author busy | small | Keep |
| RimThunder Furniture Rework | yes | 1 | none | No comments yet | small | Keep; NM8 |
| Hatshots | yes | 4 | none | **Severe 1.7.5028 fault, fixed 7 Dec** | small | Keep once updated |
| Adaptive Vehicle Gate | yes | 13 | none of ours; path-cost transpilers beside VTOL Vehicle's and VSF's | **Not working with GTek's vehicles** (7 Dec) | small | Keep; watch NM8 |

**Radio noise:** every powered machine the new mods add is already caught by our machine-noise rules (doors, lamps, turret traverse
motors, screens) [tool: `machine-noise.py`]; only Ascension's corpse storage falls to "stray, unknown electronics".

## Faults of ours the review turned up

| # | Fault | Shown by | Where | Fix, in a line [A] |
| --- | --- | --- | --- | --- |
| NF1 | With VSF on, our "one stock: his" flares (ACM16) no longer find his dispensers on the Hind, Mongoose, Prowler, Chinook, Caracal, Griffon or C-130: each now carries the framework's dispenser, so ours are offered again beside his | [code] VSF `TypeSwap` swaps `CompFlareDispenser` for all six mods; [code] ours reads the four authors' types only | `src/PhobosFramework.Vehicles/Service/AuthorFlares.cs:42-52` | Add `VTOLSupplemental.Transport.CompFlareDispenser` (same `flares`, `Installed`, `flaresPerSalvo`). **Built 8 Dec 2026** (a fifth row in `AuthorFlares`) |
| NF2 | With VSF on, "rearming keeps to one kind of ammunition" likely no longer applies to the Hind and Mongoose: their rearm work and job become the framework's `Rotorcraft` copies, and our patches sit on the authors' classes [I] | [code] VSF `TypeSwap` (`VSF_GroundRearm`) and `Takeover` | `src/PhobosPatches.AircraftRearm/RearmOneKind.cs:30-32`; our work-giver Defs in `mods/PhobosPatches/Mods/HindHelicopter` and `MongooseHelicopter` name the authors' classes | Add the framework's `VTOLSupplemental.Rotorcraft` copy as a further entry; better, read the class each Def actually carries at start (NF6). **Built 8 Dec 2026**: a `VTOLSupplemental.Rotorcraft` entry (job `VSF_RearmVehicle`), and `AuthorGivers` copies the author's `giverClass` to our three Rearm and refuel Defs once loading is done (after the framework's takeover); the part now loads with VSF or Transport Helicopters too |
| NF3 | The C-130 gets neither our rearm fixes nor our aim scatter | [tool] its class is `VTOLSupplemental.FixedWing.VtolVehiclePawn`; [code] VSF carries `FixedWing.VtolVehicleTurret`, `FixedWing.JobDriver_RearmVehicle` and the job `VSFW_RearmVehicle` | `src/PhobosPatches.AircraftRearm/FixedWingCopies.cs:24-29`; `src/PhobosFramework.Vehicles/Service/AimScatterPatches.cs:72-74, 108-110` | Add a fourth copy (`VTOLSupplemental.FixedWing`, `VSFW_RearmVehicle`). **Built 8 Dec 2026**, with the two aim-scatter targets; VSF carries its own sortie-fuel rule too (`Patch_VsfSortieFuel17`), and ours applies the same author's sum in the picker, so the two agree |
| NF4 | About 42 config errors at start in our Defs (below) | [tool] `triage-log.py`, today's log | Framework, Vehicles, Radio, Medical, Chemistry, Farming | See the list below |
| NF5 | In a cell with [LTS]Furnishing's freezer, our fire heat is not added to temperature lookups: its prefix on `GetTemperatureForCell` returns the freezer's temperature and skips the game's method, which is the one that calls `TryGetTemperatureForCell`, where our postfix sits | [code] LTS's shipped `Source/Harmony/Harmony.cs:36-57`; [code] the game's `GenTemperature.GetTemperatureForCell` | `src/PhobosMedical/BurnsAndSmoke/Heat/FireHeatPatch.cs` | Rare (a fire inside a freezer cell); record only [A]. **Settled 30 Dec 2026, no fault as written**: the answer is for the inside of a closed box, which the room's heat, heaters and coolers never reach either, so our heat would thaw a working freezer. **A smaller fault beside it is fixed** (Medical 0.57.3): somebody fleeing a fire could choose the freezer's cell, which can be stood on, as the nearest cool place. Test row 3775 |
| NF6 | Our aircraft tie-ins list each author's types by name in four places; a framework that swaps types at start leaves them pointing at classes no vehicle carries, with no warning | [code] the four files above | `AuthorFlares`, `FixedWingCopies`, `RearmOneKind`, `AimScatterPatches` | One place that finds, at start, which class each aircraft Def actually carries, and a load report line when a listed type is present but unused [A]. **Built 8 Dec 2026, the log line only**: `AuthorGivers.ReportUnused` names each watched author class that is loaded but used by no work giver or comp; the one-place resolver is left until the rows prove awkward. Test rows 2092 to 2094 cover NF1 to NF3 |

NF4, our config errors by mod [tool]: **Built 8 Dec 2026** (the C-27J cabin sound took `onCamera`, not `MapOnly`, since it plays over the world map; the four sounds took an explicit `PrioritizeNearest`, the game's default being the newest; the kiln nulls only its own `constructEffect`; the parts' smelting waits on the owner's card).

- **D'thorga Radio Framework** (16): the three launchers, three fire-control posts, three radars, the Great Dish, the Great Bowl and four
  jammers: "impassable, player-buildable building that can be shot/seen over".
- **D'thorga Framework and Vehicles** (21): parts with `smeltProducts` but `smeltable=false` (engine assembly, drivetrain kit, electrical
  kit, transmission, turbine assembly and blades, reduction gearbox, flight computer, hydraulic actuator, electric motor, salvaged parts,
  bottoming wheel set, scrubber rack, hydrophone array, laboratory fittings, analyser bench, sonar transducer, sensor sail, laboratory hull
  section).
- **Fuel on the wrong ticker:** `PhobosVehicles_FuelPump` and `PhobosVehicles_DepotBay`, "Refuelable component set to consume fuel per
  tick, but parent tickertype is Rare". Cosmetic: both tanks have `fuelConsumptionRate` 0, and the game raises it whenever
  `consumeFuelOnlyWhenUsed` is false on a ticker other than Normal [code: `CompProperties_Refuelable.ConfigErrors`]; setting that flag
  silences it with no change in play.
- **D'thorga Medical:** `PhobosMedical_FieldOxygenKit`, "CompExplosive requires Normal ticker type". A real fault: the wick counts down
  only in `CompExplosive.CompTick` [code], so a kit whose wick is lit (by fire or a hit) never explodes.
- **D'thorga Radio Framework's open-frame buildings:** the game skips this check where `disableImpassableShotOverConfigError` is true
  [code: `Verse.ThingDef.cs:1975`], which suits masts, launchers and dishes that bullets should pass.
- **Smaller:** `PhobosCamp_Table` and `PhobosCamp_Stool` list `BuildingsFurniture` twice; `Phobos_CanvasDoor` uses stuff terrain
  affordance without stuff; `PhobosChemistry_LimeKiln` (and its frame) has a construct effect its stuff overrides; four vehicle sustainer
  sounds (`PhobosVehicleSystems_CoolantBoiling`, `KnockDiesel`, `KnockPetrol`, `TurboRush`) use PrioritizeNewest; `PhobosVehicles_C27JCabin`
  sound needs MapOnly; `PhobosFarming_FieldBin` is impassable but can be shot over.

Other authors' errors in the same log, for the owner's information (none is ours to fix): VFE - Factory's patch on a Pipe System
process and its `FindMod` for Vanilla Chemfuel Expanded; Progression: Waste's `vehicleMovementPermissions`; Automatic Hydroponics'
hemofungus processes; Combat Extended's ammo injector (two recipes); Life Support Pack's ticker; Enhanced Ideology on two Dead Man's Switch
issues; HugsLib reading a news file as Defs.

## Tie-in candidates

What the open sessions said they build next (asked 7 Dec 2026): the jammers' slice 20 with the radar jammer JAM7, then the marine
radar RMV5 ([radio-jammers.md](radio-jammers.md)); the nuclear pulse's high-burst slice ([nuclear-pulse-and-radio.md](../world/nuclear-pulse-and-radio.md));
the mail answers' rows that wait ([radio-mail-answers.md](radio-mail-answers.md)). The "Serves" column ties each row to that work.

| # | Link, and the other mod | Reads → changes | Lets · Stops · Changes | Kind | Serves | Verdict [A] |
| --- | --- | --- | --- | --- | --- | --- |
| NM1 | **The C-130 into our aircraft systems** (C-130 Hercules) | Its Def → our avionics, HF set, parts bill, flight model and radar figure, as the C-17 had ([archive/c17-globemaster.md](c17-globemaster.md)) | Lets: fly it with our systems, see it on our radar · Stops: nothing · Changes: a heavy lifter with our wear and faults | XML, C# by name | Radar jammer JAM7 (an aircraft to hide), RMV5 | **Yes, after NF3** |
| NM2 | **Its flares into our countermeasures** (C-130) | Its swapped dispenser → ACM16's one stock | Lets: its flares spent from the world map too · Stops: two stocks · Changes: nothing else | C# by name | Countermeasures | **Yes, with NF1** |
| NM3 | **Its hold and airdrops beside ours** (C-130) | Its vehicle bay and airdrop (LAPES, first listed here too, was a mistake: it has none) → our hold, [parachute airdrops](airdrop.md) and LAPES rule | Lets: our airdrop rules (wind, LAPES accidents) for its drops · Stops: double handling of cargo · Changes: airdrops by C-130 feel like ours | C# hook | Airdrops | **Studied (22 Dec 2026)**: [the C-130's hold and airdrops beside ours](c130-airdrops-beside-ours.md). The two do not clash; the inference that both change the same crew and cargo lists was wrong. Our engine model misses the weight of a vehicle in his hold (HD1). Four `hd-` cards wait. **Asked of the study:** whether his hold weighs a vehicle by our figures, as our own holds do since LL16 ([low loader](../vehicles/vehicle-low-loader.md)); by Vehicle Framework's own figure a heavy machine counts far too light. **Answer:** it does not; it uses Vehicle Framework's figure |
| NM4 | **Aircraft for vehicle contracts by letter** (C-130, Chinook, Caracal) | Vehicle class → contract kinds (MA57) | Lets: towns ask for airlift by post · Stops: nothing · Changes: a use for big transports | XML | Mail MA57 | Yes, small. **22 Dec 2026:** the C-295 and Griffon belong in it too. The Apache and Alligator do not: they have no cabin |
| NM5 | **Watch the jets move onto the framework** (VSF) | Its takeover list → our fixed lists | Lets: our fixes follow when the Harrier, CAS or Prowler lose their own copies · Stops: silent loss · Changes: nothing in play | C# (NF6) | Every aircraft fix | **Yes, as NF6** **22 Dec 2026** [C]: in Supplemental Framework's build of 22 Dec only the jets' flare loading is taken over, not their rearming. When that moves, **our three jets' Rearm and refuel copies would fall silent as the Hind's did**, so move them to `WorkGiver_FollowsAuthor` before then: XML only, in the Harrier's, Close Air Support's and the Prowler's folders of Patches |
| NM6 | **Whereabouts by radio** (Whereabouts) | Our console reach, satellites and mail → its search | Lets: search for a missing colonist from a radio set, not only the comms console; our satellites shorten its satellite fee's wait; a letter to a town can ask after them · Stops: nothing · Changes: rescue becomes a radio task | C# hook (public source shipped) | Mail, satellites | Yes, medium |
| NM7 | **Automaton Turrets cued by our radar** (Automaton Turrets) | Our fire-control net → its turrets' targets | Lets: ground turrets get warning of raids seen on radar · Stops: nothing · Changes: modest (no anti-air) | C# hook | Radar | Low [A] |
| NM8 | **Gates and hangar doors for vehicles** (Adaptive Vehicle Gate, RimThunder garage doors, LTS hangar and blast doors) | Their door kinds → our depot bays, garage, standby power and gas code | Lets: a closed hangar for our aircraft and trucks · Stops: vehicles stuck at gates · Changes: bases built round vehicles | C#, XML | Garage and fleet | **Check first**: how Vehicle Framework paths through each (the GTek report) |
| NM9 | **Bigger Gravships and our gravship dispatches** (Bigger Gravships) | Its thruster and tank settings → our dispatch reach | Lets: dispatches that know a bigger ship's reach · Stops: wrong "stuck" warnings · Changes: nothing else | none needed [I] | Dispatches, OH7 | Record only: our code reads thrusters and tanks at run time |
| NM10 | **Ascension's air strikes on our radar** (Ascension Megacorp) | Its Fortified air support → our Fortified radar | Lets: warning of its strikes · Stops: nothing · Changes: none, it already shows [I] | none | Radar | Check in play |
| NM11 | **Asteroid feedstocks for Chemistry** (Drill that asteroid!) | Its asteroid metals → our chemistry inputs | Lets: orbital mining feeds the works · Stops: nothing · Changes: a reason to mine asteroids | XML | Chemistry | Low |
| NM12 | **RimThunder's lathe into our parts bills** (RimThunder Furniture Rework) | Its lathe → our parts benches' facilities | Lets: the lathe speeds parts making · Stops: nothing · Changes: small | XML | Parts bills | Low |
| NM13 | **Street lamps with Weather** (RimThunder Furniture Rework, LTS lights) | Night-only lamps → our fog and storm states | Lets: lamps on in fog by day · Stops: nothing · Changes: small | C# hook | Weather | Low |
| NM14 | **Weathering with our Weather** (Weathering, off) | Our forecasts → its ageing (it reads the weather now, does not choose it) | Lets: a forecast of storms that age buildings faster · Stops: nothing · Changes: upkeep becomes weather-aware | none needed; a forecast line [I] | Weather slice 2 | No conflict found; **owner: Weathering stays off** (8 Dec), so this waits |
| NM15 | **VehicleRaid Framework's raiders and our air defence** (off) | Its raid vehicles → our radar, air defence, living region | Lets: raids with vehicles our defences see · Stops: nothing · Changes: much | C# | Living region, AD | **Owner: study it first** (8 Dec; its source is public) |
| NM16 | **Delta-V and orbit radio** (off) | Its ship flight → OH7, OH8 | Lets: radio between ships in orbit · Stops: nothing · Changes: much | C# | Radio from orbit | **Owner: wait** (8 Dec): an alpha needing a 1.6-only mod; it also changes the game's `Mass` stat |

No tie-in is sought with Hatshots, Intimacy or DMS Character Editor Support: none touches what our mods model [A].

### The switched-off mods

| Mod | Players say [page] | Risk to our mods | Lean [A] |
| --- | --- | --- | --- |
| Weathering | Active author; texture baking misses some mods' art; new toggles 6 Dec | Low: stat parts on benches and doors; no Harmony | Lean was switch on; **owner: leave it off** (8 Dec) |
| VehicleRaid Framework | Crashes with Yet another Optimizer (not on the owner's list); author asks for lists | High: about 278 patches deep in Vehicle Framework, sharing `CanMoveFinal`, `DisembarkPawn` and `CanLaunchWithCargoCapacity` with us | **Owner: study it first** (8 Dec; NM15) |
| RimExodus Delta-V | Alpha; active author | High: about 254 patches on gravship code we read, a `Mass` stat part, needs Launch into empty space (1.6 only) | **Owner: wait** (8 Dec; NM16) |
| Launch into empty space | Last updated Jul 2025; 1.6 only | Low alone | Off unless Delta-V |
| Location Matters | Active author, fixes landing | Studied already | Stays study-only |
| Research Commission | Active author | Our telescope tie-in to it stays and is safe off | Owner's choice |

### Ranked short list [A]

1. **NF1, NF2 and NF3 together, done the NF6 way**: the owner's 6 Dec card ("one stock: his") is broken today on six aircraft, and the
   C-130 is new and missing our fixes.
2. **NF4: the oxygen kit's wick first** (the one that changes play), then the rest as one tidy change.
3. **NM8**: check vehicles through the new gates before the owner builds a base round them.
4. **NM1 with NM2**, then NM4 (small, and the mail session named it).
5. **NM6**: Whereabouts by radio.

## VehicleRaid Framework, studied (NM15; 8 Dec 2026)

The owner's card of 8 Dec 2026: "study it first". Research and record only; nothing built.

**The owner's answer (8 Dec 2026): switch it on and build the tie-in, as a soft dependency**: [vehicleraid-tie-in.md](vehicleraid-tie-in.md), VR1 built. The agent's lean had been: switch it on to try, with no tie-in yet. Nothing of ours breaks when the two meet, as far
as code shows; one question (raiders in our vehicles) is answered only by playing. Try it on a copy of a save first, since it is
a large mod with a known crash beside Yet another Optimizer (not on the owner's list). A tie-in (our radar and air defence seeing its
raids, NM15 proper) waits until play shows how its raids arrive.

**What was read.** Its public source ([GitHub](https://github.com/Gabrieel1483/VehicleRaid-Framework), cloned to the sources folder)
ends on 29 May 2026 with 54 source files; the build in play (Workshop item 3667863988, `gabrieel1482.raidvehicleframework`, its
1.7 assembly dated 28 Nov 2026) has 479. So the source is far behind, and the findings below come from our decompile of the installed
build, `.local/decompiled/VehicleRaidFramework-1.7-2026-11-28/` [code].

| Question | Answer | Source |
| --- | --- | --- |
| How deep it patches | 189 methods named by attribute (135 prefixes, 122 postfixes, 25 finalizers, no transpilers) and 8 applied by hand, for Vanilla Vehicles Expanded's movement and its own start-up | [code] |
| Methods we patch too | 17: `CanLaunchWithCargoCapacity`, `DisembarkPawn`, `DynamicDrawPhaseAt`, `TurretRotationTick`, `FireTurret`, `VehiclePathFollower.CostToPayThisTick`, `CompVehicleTurrets.PostExposeData`, the upgrade tab's `DrawButtons`, `Pawn.Kill`, `Pawn_JobTracker.StartJob`, `Projectile.Launch`, both hit reports, `TradeDeal.TryExecute`, `IncidentWorker_Raid.TryGenerateRaidInfo`, `FactionDialogMaker.FactionDialogFor`, `BackCompatibility.GetBackCompatibleType`. `CanMoveFinal` is not among them in this build | [code], our `src/` |
| Which of those can stop ours | Three prefixes skip the original, each only in its own case: `DisembarkPawn` for its own airborne raid vehicles (it drops the pawn itself), the upgrade tab's buttons for a vehicle not the player's, and `TradeDeal.TryExecute` when a trader's vehicles are over weight (the trade is refused). Our postfix on the trade checks the result, so a refused trade counts nothing in the towns' savings | [code] `VehicleHover_DisembarkPawn_Patch`, `Patch_BlockUpgradeButtons`, `Patch_TradeDeal_TryExecuteWeight`; `src/PhobosRadio/Services/TownSavings.cs` |
| Do its raiders' vehicles get our systems | Its raid list is drawn from every vehicle Def in the game (`VRF_VehicleKindCache`), so a raid may come in one of ours, carrying our comps: wear, faults, radios. Whether our refusals to move hold up an NPC raid is not shown by code: our caravan refusal applies only off-map, and on a map it is the AI's path that decides [I] | [code] `VRF_VehicleKindCache.cs`; `src/PhobosFramework.Vehicles/Service/Patches.cs` (`CaravanRefusalPatch`) |
| Gravship fuel, airdrops, trade | Airdrops: it patches the game's `AirdropSkyfaller.SpawnThings` for its own assault drops, not our parachute drops. Trade: the weight rule above, for its traders' vehicles only. Gravships: it keeps gravship vehicles out of its disembark rule (`CrewManager.IsGravshipVehicle`) and does not touch fuel in the methods read | [code] |
| Cost per tick | Five map components, each gated: two every 300 ticks, one every 60, two only while a raid of theirs is under way. Cheap while no raid is on the map | [code] its `MapComponentTick`s |

**Gotchas if switched on:** a raid may arrive in one of our vehicles; its NPC vehicles' upgrade buttons are hidden (by design);
an over-weight trader refuses a trade with its own message.

## Potemkin Villager's updates of 9 and 16 Dec, read 17 Dec 2026

The owner asked (17 Dec 2026) where his recent updates had caught us out and which new vehicles need bringing in. Read with
`workshop-research.py details`, `assembly-archive.py snapshot` and `compare`, `upstream.py updates`, `check-targets.py` (1,437 lookups
found, none lost), his shipped source, and a decompile of Supplemental Framework's `TypeSwap.cs` kept in `.local/decompiled/`.

| Mod | Updated | What changed that touches us | Done |
| --- | --- | --- | --- |
| Harrier | 9 Dec | His own flare dispenser, missile warning and gun runs. Its flares stacked on our salvo's dodge, and our magazine sat beside his; Supplemental Framework does not take it over | **Fixed**, Framework 0.736.1: `AuthorFlares` reads it |
| Close Air Support (A-10, Su-25) | 9 Dec | The same dispenser; Supplemental Framework takes it over while its flare takeover is on, but not with it off | **Fixed** with the Harrier |
| Mongoose | 9 Dec | His own crash landing (`HeliCrash`), air-to-air targets, a reworked flare trigger (`IncomingShot`). Nothing we name changed | Nothing needed. His `CrashLandingExtension` was read for our glide and relight ([airmanship](airmanship.md), built 29 and 30 Dec 2026): his crash landing happens over a map, ours between places |
| Hind, Transport Helicopters | 9 and 8 Dec | Combat Extended overpenetration floors and flare decoys | Nothing needed |
| Prowler | 2 Dec | `Evasion.ChanceFor` one line; ours patches the Harrier's, not this one | Nothing needed |
| Supplemental Framework | 9 Dec | One line (a nozzle flame); start-up cost **grew**: 97 to 195 s a launch, 14 to 16 Dec, in `Takeover.Run` (88 s on 7 Dec) | **Report drafted** in the owner's tracker, 17 Dec 2026 (the owner's answer: "Draft the report", kept there until our mods go public, when the owner posts it): one pass over the patched methods in place of one for each of its 133 takeover targets. **No longer needed (29 Dec 2026):** his build 06l does exactly that, and his framework costs about 3.5 s a start ([his updates of 29 Dec](../other-mods/potemkinvillager-updates-2026-12-29.md), PV8) |
| C-130 and **C-295** | 16 Dec | **A new aircraft, the C-295** (a lighter transport with search-and-rescue flares and a searchlight); the C-130 still has only our cruise figure (NM1 never built) | **Built** on the owner's card c130-c295-systems ("Both, in one slice"): Vehicles 0.160.0 (loadouts), Framework 0.737.0 (the C-295's cruise, the C-130 mod's own flares read), Patches 0.63.0 (parts bills) |
| VTOL Raids | 26 Nov | Nothing since the last review | Nothing needed |

## Questions for the owner

**Asked 17 Dec 2026** (cards on the Companion's Decisions page): c130-c295-systems, answered the same day "Both, in one slice" and built; vsf-startup-report-dec17 waits.

**Answered by the owner, 8 Dec 2026** (cards on the Companion's Decisions page):

- **The VTOL framework's start-up cost: wait a week** before any report, to see whether its next update changes it (check again from
  15 Dec 2026: `python scripts/startup-impact.py mod potemkinvillager.vtolsupplemental`).
- **Weathering: leave it off** (against the agent's lean). NM14 waits with it.
- **VehicleRaid Framework: study it first** (NM15), from its public source, research and record only.
- **Delta-V and Launch into empty space: wait** (NM16).
- **Who builds: the aircraft faults first, the tool by the Companion session** (the agent's lean). NF1 to NF3 together, the NF6 way,
  then NF4; the Companion and kit session builds the review tool from `mod-review-tool.md`.

The 8 Dec cards are all answered; the two of 17 Dec wait.

## Who chose what

**Owner (7 Dec 2026):** the review's scope (new mods since 23 Nov, on and off), research and record only, the refresh, asking the open
sessions, and designing the tool rather than building it here. **Owner (8 Dec 2026):** wait a week on the start-up report, Weathering
off, VehicleRaid Framework studied first, Delta-V waits, and the aircraft faults first with the tool by the Companion session.
**Agent:** every verdict, lean and ranking, the NF and NM rows, and which findings count as faults, for the owner to revise.

## Sources

- The mods' Workshop pages, linked above, and their newest comments (read 7 Dec 2026 with `scripts/workshop-research.py report`).
- Source shipped in the mods' folders: [LTS]Furnishing (`Source/Harmony/Harmony.cs`), Whereabouts, Hatshots, Transport Helicopters.
- VehicleRaid Framework's public source: <https://github.com/Gabrieel1483/VehicleRaid-Framework> (not read line by line here).
- Supplemental Framework for VTOL Vehicle has no public source ([tool] `source-repos.py`); `Takeover.cs` and `TypeSwap.cs` were read from
  our decompile of the installed build, and its `Defs/MechanicDefs` from its folder.
- Our tools, all 7 Dec 2026: `refresh-mod-list.py`, `triage-log.py`, `query-patches.py` (`mod`, `who`, `targets`), `query-defs.py`
  (`sql`, `patched`), `startup-impact.py`, `machine-noise.py`, `mod-settings.py`, `query-save.py checks`, the kit's `mod-list check
  --known`, `source-repos.py`, `query-code.py`.

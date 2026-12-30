# Radar and sensors

**Status (8 Dec 2026):** living; written from the code at D'thorga Radio Framework 0.326.0 and D'thorga Framework 0.538.0. Built:
the radar equation, colony, carried and over-the-horizon radars, pictures, being heard, direction finding, the warning receiver,
the transponder, night sight, searchlights and landing lights. Planned rows are marked Planned in each table, with their record
and row. Passed in game rows: see the test list.

This page says how our radars and other sensors see now, so that a session working on aircraft, air defence, scouting or
electronic warfare reads one page instead of re-reading the radar records and the code. **Change this page in the same commit as
any change to the sensing it describes.** Why it is this way is in the [decision log](../decisions/radar-and-sensors.md). Radio links
(link budgets, data rates, the ledger, satellites, jamming on links) are on [radio links](radio-links.md).

## Read this first (gotchas)

- **Every radar counts 30 km a world tile** (`RadioRulesDef.radarMetresPerWorldTile`): colony stations, carried radars, enemy sites,
  over-the-horizon and passive radar. VHF/UHF radio links count 1 km a tile; see [radio links](radio-links.md#read-this-first-gotchas).
- **The sensors sit in the Radio, the flight code in the Framework.** `PhobosFramework.Vehicles` cannot reference
  `CarriedRadarPictures` or `RadarContact`; flight code that decides from a picture needs a seam the Radio registers, the way
  `SkySight.Register` and `EmitterList.Register` work (planned: UA1 in [autonomous aircraft](../aircraft/autonomous-aircraft.md)).
- **A carried radar works out its picture only when asked** (`CarriedRadarPictures.Look(vehicle)`, at most once every
  `radarLookTicks` 30). Today the scope, the world-map marks and the picture sent home ask.
- **A carried radar sees over the local map it stands or flies over** (UA3, Radio 0.334.0): `CarriedRadarPictures.OverMap` reads the
  colonies' `RadarTargets.OverMap` list and weighs each by its own sum and sector, range in cells times `metresPerCell`.
- **Built-in radars make a picture when their loadout gives figures** (UA3, Framework 0.547.0): `AvionicsFit.radarSet`, read by
  `CarriedRadars.Of` when no fitted radar stands; it works while the avionics' `radar` does, with no standby switch. The C-17, C-27J
  and Prowler carry the weather radar's figures [authored].
- **An aircraft may carry several radars and sensors** (F-35B JS7, Framework 0.939.0, Radio 0.568.0): `CarriedRadars.All` lists its radars, `AircraftSensors`
  the rest. `CarriedRadars.Of` still gives the first; ask `SeeingGround`, `Mapping` or `Shown` for the one that sees convoys, maps the ground or belongs on a screen. One picture holds what all of them find (`RadarContact.Found`: radar, heat, or told by data link).
- **A picture holds what others see too** (F-35B JS14, Radio 0.570.0): `CarriedRadarPicture.Contacts` is its own sensors' (`Own`) and what its data net tells it, with
  `RadarContact.By`. Pass on `Own`, never `Contacts`, or a contact goes round for ever.
- **A radar's power is not a constant**: ask `CarriedRadars.Watts` and `Sector`, which know whether it is turned down.
- **Carried pictures have no tracks**: no speed, heading or memory of a lost contact. Only colonies keep `RadarTracks`.
- **Is it in the air, and how high?** Always ask `OnMapFlight` (`FliesItself`, `Airborne`, `Climb`;
  `src/PhobosFramework.Vehicles/Service/OnMapFlight.cs`). It reads our flight, the other flight frameworks and VehicleRaid's hover
  craft by name. Never read another mod's hover or flight comp directly.
- **Most aircraft sensing is the player's only.** The world-map flight hooks, the warning receiver, direction finding, cruise height
  and the searchlight work for the player's aircraft; other factions' aircraft run a lighter model.

## What it does

A player meets these as: radar stations and a scope at home that see raids, drop pods and aircraft coming; radars on vehicles and
aircraft that mark contacts on the world map and send their picture home; enemy sites that hear a transmitting radar and send a
flight to look; direction finding that turns bearings into a fix; a warning receiver that hears being tracked, locked and launched
at; a transponder that answers friends; and searchlights and night sights that change what can be seen and hit at night.

## How it works

```mermaid
flowchart LR
  T[Targets: aircraft in flight, sky traffic, dispatches, missiles, shells, pods, vessels] --> E[Echo: radar equation]
  E --> H{Horizon and terrain shadow}
  H --> C[Clutter: +10 dB below 100 m or looking down]
  C --> W[Rain: ITU-R P.838-3 over a 20 km cell]
  W --> J[Jamming: burn-through on the colony picture]
  J --> D{SNR >= 21.1 dB Swerling 1}
  D -->|yes| P[Picture: contact, bearing, range, height, identity]
  P --> I[Identify: transponder at once, else after a delay]
  P --> S[Scope, world-map marks, picture home over relays]
  R[Transmitting radar] --> Heard[Enemy sites hear it: warn faction 6 h, send a look-see flight]
```

### The radar equation

| Piece | Figure or rule | Where | Status |
| --- | --- | --- | --- |
| Echo | NAWCWD TP 8347 two-way form, sections 4-3 and 4-4 | `src/PhobosFramework.World/Rules/RadarRule.cs` (`EchoDbm`) | Built |
| Target as a gain | Gσ = 10 log σ + 20 log f(MHz) − 38.54 | `RadarRule.TargetGainConstantDb` | Built |
| Seeing a target | 21.1 dB above noise for a flickering target (Swerling 1); 13.1 dB for a steady one | `RadarRule.FluctuatingTargetSnrDb`, `SteadyTargetSnrDb` | Built |
| Noise | `NoiseFloor.ThermalDbm(bandwidth, noise figure)` | `src/PhobosRadio/Physics/NoiseFloor.cs` | Built |
| Range | `DetectionRangeMetres`; the echo falls with the fourth power of distance | `RadarRule` | Built |
| Horizon | 4/3-Earth (`SeenRangeMetres`); high ground between hides a target (`MapComponent_PhobosRadar.Shadowed`, `WorldTerrain.Between`) | `RadarRule`, `MapComponent_PhobosRadar` | Built |
| Clutter | +10 dB (`radarClutterDb`) when looking down on a target or a target below 100 m; a radar that tells moving targets pays none but loses still ones | `RadarRule`, `CarriedRadars.cs` | Built |
| Rain | ITU-R P.838-3 by band; rain rate × 6 mm/h over a 20 km cell (`radarRainCellKm`); range falls as 1/40 of the dB lost; on a map only | `RadarRule.RainDbPerKm`, `RangeInRainMetres` | Built |
| Heard by a warning receiver | One-way sum (`HeardRangeMetres`) | `RadarRule` | Built |
| Jamming on the colony picture | Burn-through by the sum (`BurnThroughRule`): R = radius × factor × √(d ÷ radius), factor = ((P·G) ÷ (10 kW·30 dBi))^¼ | `src/PhobosFramework.World/Rules/BurnThroughRule.cs` | Built |
| Jamming of one radar by an aircraft's own (F-35B JS17) | Noise over the jammed radar's floor, one way, spread over 200 MHz (`RadarJamRule.RaiseDb`); 30 dB less where what it looks at is not in line with the jammer; range falls as 1/40 of the dB. A site on the world map through `SkySight.RegisterNoise`, a hostile vehicle on a map through `AirCombat.RadarSeesAt`. Only near the jammer's own frequency (12%), ahead, over the horizon; a site's is `radarMegahertz` | `src/PhobosFramework.World/Rules/RadarJamRule.cs`, `src/PhobosFramework.Vehicles/Service/AimedJamming.cs` | Built (Framework 0.943.0); on no aircraft of ours yet |
| Jamming on a carried radar | No term in its `Reach()` (as read on 8 Dec) | `CarriedRadar.cs` | Planned: see [autonomous aircraft](../aircraft/autonomous-aircraft.md) UA27 |
| World-map rain for the weather radar | `BackboneWeather.RainAt(tile)` exists; the picture's rain is null off a map | | Planned: UA11 |

### Radar sizes

`AirTrackSpec.RadarSquareMetres` (`src/PhobosFramework.Vehicles/Defs/SystemDefs.cs`) = 5 m² × (body size ÷ 1.5)⁴; no aircraft sets its
own. Worked (arithmetic): C-17 about 253 m², Osprey about 80, C-27J about 33, Hind about 16, Close Air Support's jets about 6.5 to 10,
Prowler about 8, Harrier and Mongoose about 3.8. Rules.xml: an aircraft 2 m² a body size, a person 1 m², a drop pod 2 m². Sky traffic
(`SkyTraffic.xml`): 30, 12, 6, 5, 3 and 1 m², and 0.5 m² for missiles and interceptors. **A drone's own size** (RD2, "a small drone
seen late") is planned: UA27.

### Radars

| Radar | Frequency | Peak power | Gain | Notes | Status |
| --- | --- | --- | --- | --- | --- |
| Gap-filler station | 9.4 GHz | 25 kW | 28 dBi | 3x3 | Built |
| Air-search station | 3 GHz | 100 kW | 33 dBi | 5x5 | Built |
| Long-range station | 1.3 GHz | 1 MW | 38 dBi | 9x9 | Built |
| Nose (carried) | 9.7 GHz | 3 kW | 30 dBi | 120°; also helps aim | Built |
| Weather (carried) | 9.375 GHz | 5 kW | 28 dBi | 120°; aircraft only within 15 km; shows rain on a map | Built |
| Early-warning dome (carried) | 3.1 GHz | 200 kW | 34 dBi | 360°; tells moving targets; aircraft of 16 t empty and more | Built |
| Ground surveillance mast (carried) | 9.5 GHz | 2 kW | 32 dBi | 360°; 15 m mast raised at a halt; sees moving caravans | Built |
| Marine (carried, boats) | 9.41 GHz | 10 kW | 30 dBi | 360°; 6 m up; 1 MHz, NF 5; sees vessels and aircraft; still boats count; high ground between hides a boat, by the one terrain test (`Shadowed`) | Built (RMV5, Radio 0.326.0; land hides a boat, Radio 0.525.1) |
| Nose, F-35B (built in) | 9.7 GHz | 20 kW, quiet 200 W | 36 dBi | 120°, quiet 60°; 30 kHz, NF 4; tells moving targets; sees aircraft, vehicles on the move, vessels and rain | Built; the aircraft waits for its pictures |
| Strike, AC-130U (an upgrade; `CarriedRadarKind.Strike`) | 9.3 GHz | 5 kW | 34 dBi | 240°; maps the ground: over a map it sees 120 cells through smoke and weather for her guns and follows their shells; over the world, convoys on the move; aircraft within 20 km; needs its operator | Built (Framework 0.1009.0) |
| Sea search from the air | reuse `seesVessels` on an aircraft radar | | | antenna height from the flight | The F-35B's does; others planned: UA15 |
| Air defence trackers and illuminators | 20 kW, 38 dBi; 125 kW-equivalent, 42 dBi; 600 kW, 38 dBi | | | `AirDefence/Defs/AirDefence.xml` (authored) | Built |

Carried radars: Defs in `Fittings_AvionicsKits.xml` and `Fittings_CarriedRadars.xml` (the Framework's Vehicle Framework folder); each is
a device on the vehicle (`VehicleDevices`) with on/standby (starts on standby), real amps, and wear by running hours; the antenna sits at
`VehicleDevices.PlaceOf`: on a map, or at cruise height over the tile below in flight. Station radars: `mods/PhobosRadioFramework/Radar/Defs/Radar.xml`,
upgrades (towers, plot extractor, data link, moving-target filter, watch alarm, passive radar) beside them.

### Pictures and contacts

`CarriedRadarPicture`: contacts, place, heading, rain (null off a map), the scope's scale. A `RadarContact` has key, kind (Aircraft,
Raid, Missile, Shell, Falling, Ground, Vessel), identity (Unknown, Friend, Neutral, Hostile), label, faction, bearing, range, height,
tile, an exact position where known, and age. Identity: an ally's or our own transponder answers at once; a civil one is known at first
sight; anything else is Unknown for `radarIdentifyBaseTicks` (2,500) times a share. Targets come from `RadarTargets.InFlight`
(every faction's aircraft in flight, background sky traffic, faction dispatches, IRBM missiles, Combat Extended shells, pods).

| Piece | Where | Status |
| --- | --- | --- |
| Colony picture and contacts; over a map every working radar sees the whole map | `MapComponent_PhobosRadar` (`Contacts`, `OverMap`) | Built |
| Tracks with speed, heading and lost memory | `src/PhobosRadio/Services/LivingSky/RadarTracks.cs` (colonies only) | Built |
| Tracks for carried pictures | | Planned: UA2 |
| Carried radar over a local map; pictures for built-in radars | | Planned: UA3 |
| World-map marks | `CarriedRadarMarks` | Built |
| Picture sent home over relays | `CarriedSentPicture` through `RelayNodes.BestChain`; 200 kB a picture (see [radio links](radio-links.md#data-speed)) | Built |
| Data links between vehicles, and home (F-35B JS14) | `DataLinks` over `DataLinkRule`: a narrow beam (about 126 km) and a wide link (to the horizon). Joined ones are a net and share their contacts; a net that reaches a home sends its picture at the link's speed, before any radio is tried. A silent one still hears the wide link. Looked at every 250 ticks | Built (Radio 0.570.0) |
| Picture sent up to an aircraft from home | none: a home answers on the wide link but tells it nothing yet | Planned: UA1 |
| Early warning that holds a raid (one hold a raid) | `RadarWarning`, `RaidHolds` | Built |
| Over-the-horizon radar: blind under 17 tiles, sees 17 to 100, up to a day's warning | `src/PhobosRadio/Services/OverHorizon/` | Built |
| Passive radar | `PassiveRadar.cs` | Built |
| Radar rows still research or planned | RD12, RD15, RD18 (an enemy's missiles at our radars), RD20 to RD27, RD29, RD31 (RD30 and RD34 are built) | Planned: [radar and air defence](../signals-and-defence/radar-and-air-defence.md) |

### Being heard

`CarriedRadarHearing` (every 250 ticks): enemy sites hear a transmitting carried radar, warn their faction for 6 hours (`NoteHeard`) and
send a look-see flight (`CarriedRadarSorties`, `SkySorties`). `CarriedRadarFleet` lists transmitting vehicles (kept 60 ticks), shared with
direction finding. A **data link** is heard too (JS14, Radio 0.570.0): the wide one as far as the site listens and the horizon allows, a beam only from beside it
(`DataLinkRule.HeardMetres`). A radar that **jams** is heard as one at full power (JS17, Radio 0.571.0). Enemy sites use the radio's full sums through `EnemyRadars` (`SkySight`), so terrain and clutter apply to them too.
Our jammers hide our aircraft near home from other factions' radars (`Jammers.RadarSeesThroughTiles`, JAM7). Raiders hunt our
emitters (EW15, RD17: `JammerHunters`, behind its settings). Enemy aircraft that turn away or fly low when heard (RD16's other half): Planned.

### Direction finding, the warning receiver and the transponder

| Sensor | What it does | Where | Status |
| --- | --- | --- | --- |
| Heat warning (F-35B JS10) | An aircraft with one sees engines and missile motors all round and sends nothing: distance × √heat (`SensorRule.HeatMetres`), cut by a map's weather, the horizon and high ground. Every launch at it is known by its flare (`AircraftSensors.Warned`), whatever deafens the receiver | `src/PhobosFramework.Vehicles/Sensors/AircraftSensors.cs`, `CarriedRadar.cs` (`Heat`) | Built (Framework 0.939.0, Radio 0.568.0) |
| Listening gear (F-35B JS11) | Direction finding with a set's own error and floor (`FinderPlace`): 1° and −120 dBm for the F-35B. A world fix is written into the knowledge kit (`PhobosRadio_WayListenedOut`) | `DirectionFinding.cs` | Built (Radio 0.568.0) |
| Direction finding (EW12) | Player's vehicles and aircraft in flight; every 250 ticks (offset 125); bearings within 3°; two bearings crossing at 20° or more make a fix (`DirectionFinding.MinCrossDegrees`; this page said 30° until 29 Dec 2026); kept 2 h on a map, a day over the world, never saved; a map fix lifts the fog where they cross; a world fix reveals an enemy site (`WorldComponent_PhobosSkies.Learn`), known to the colony itself since Framework 0.1002.0; it only listens | `src/PhobosRadio.Vehicles/DirectionFinding.cs`; emitters from `EmitterList.On(map)` | Built |
| Warning receiver | World map, player's flights: hears enemy sites (`SkyRule.HeardTiles`, `SkySight.HeardAloft`) and other aircraft's radars (`RadarRule.HeardRangeMetres`, `EmitterList.Overhead`); a message once per emitter; on a map `AirCombat.WarningHears` (Tracked, Locked, Launched) and the tone; a launch fires a salvo automatically | `src/PhobosFramework.Vehicles/Flight/WarningReceiver.cs`, `AirCombat.cs` | Built |
| Emission control (UA9, F-35B JS18) | Silent, or sending: radar, data links and transponder together. Three levels for a radar with a quiet mode or a wide data link, each shown with how far it sees and is heard. Quiet: radar turned down, narrow link talks, wide link listens, transponder friends only, no plots home by radio | `src/PhobosFramework.Vehicles/Service/EmissionControl.cs` | Built |
| Transponder | Friends only, or answering everyone (non-enemies hold fire; enemy radars find it at full reach); while it answers everyone, an emitter (1,090 MHz, 250 W). Told to be quiet or silent, an aircraft answers nobody but friends whatever this switch says (Framework 0.943.0) | `src/PhobosFramework.Vehicles/Service/Transponder.cs` | Built |
| Emitters | One model for every emitter (use, MHz span, watts, gain, on/standby), refreshed every 60 ticks a map, and at once when a radar building says it changed (`SendingBuildings`, Framework 0.944.0). An anti-radar missile asks it (`GroundSeekers`) | `Phobos.Framework.Emitters.Emitter`, `EmitterList` (GAT5) | Built |
| A structured threat picture for flight code | Warning receiver and direction finding only send messages and ID lists today | | Planned: UA1 |

### Light and night

| Piece | What it does | Where | Status |
| --- | --- | --- | --- |
| Searchlight | Lights the game's light grid at night, with power; aimed at a spot or person within `aimReachCells`, which needs a crew member aboard; player's aircraft; aim not saved | `src/PhobosFramework.Vehicles/Systems/Searchlight.cs`, `Presentation/SearchlightButtons.cs` (FDP9) | Built |
| Searchlight aimed by a flight computer, no crew | | | Planned: UA8 |
| Landing lights | Read by `RoughLandings.DarkUnlit` | `PhobosFitting_LandingLights` | Built |
| Night sight | An infrared camera in words; changes aim only (`AvionicsAimRule`) | avionics | Built |
| Pilot's display (F-35B JS16) | With a working heat warning, lifts the game's fog in the open 45 cells round the aircraft, by day and in the dark; fog and rain shorten it. An aircraft made to be flown by one (`needsPilotView`) makes no attack run in the dark without it | `Sensors/PilotView.cs`, `Flight/CompPhobosFlight.PilotView.cs`, `PilotViewRule` | Built (Framework 0.942.0); no aircraft ships with one yet |
| Cameras that guide guns (AC-130U, GS15 and GS16) | A camera with `guidesGuns` sees her side guns' target by night, and allows one more at once; one with `measuresDistance` puts the first shells closer | `src/PhobosFramework.Vehicles/Sensors/GunSight.cs`, `RangingRule` | Built (Framework 0.1009.0) |
| Heat camera as a sensor and picture source | | | Planned: UA8 |
| Darkness and weather | `When_Dark`, `When_Night`, `When_PoorVisibility` (night, or the weather's accuracy below a threshold; off a map only night counts) | `src/PhobosFramework.Vehicles/Schema/Conditions.cs` | Built |
| Radio landing beacon homed on by direction finding | | | Planned: UA31 |

## Code

| File | What it holds |
| --- | --- |
| `src/PhobosFramework.World/Rules/RadarRule.cs`, `BurnThroughRule.cs`, `SkyRule.cs` | The sums, shared with the Framework |
| `src/PhobosFramework.Vehicles/Service/CarriedRadars.cs`, `OnMapFlight.cs`, `Transponder.cs`, `EmissionControl.cs`, `AimedJamming.cs`, `AirCombat.cs` | Carried radar data, airborne state, identity, what it sends, jamming one radar, aircraft combat |
| `src/PhobosRadio.Vehicles/CarriedRadar.cs`, `CarriedRadarLink.cs`, `DataLinks.cs`, `CarriedRadarSorties.cs`, `AircraftRadarTargets.cs`, `DirectionFinding.cs` | Carried pictures, sending home, data links, being heard, targets, direction finding |
| `src/PhobosRadio/Services/RadarPicture.cs`, `EnemyRadars.cs`, `PassiveRadar.cs`, `RadarWarning.cs`, `LivingSky/RadarTracks.cs`, `OverHorizon/` | Colony radar, enemy radar, tracks, early warning |

## Defs and XML

`RadioRulesDef` radar figures (`Rules.xml`), `CarriedRadarExtension` (`Fittings_AvionicsKits.xml`, `Fittings_CarriedRadars.xml`), station
radars (`Radar/Defs/Radar.xml`), air defence (`AirDefence/Defs/AirDefence.xml`), sky traffic (`SkyTraffic.xml`).

## Settings

`carriedRadarHeard` (Radio, on), `samCountermeasures`, `overHorizonTownNoise`, the transponder switch, and the air-defence settings; the
full list is in the settings reference (`python scripts/mod-settings.py`).

## Saved data and removal

Pictures and bearings are worked out when asked and not saved; tracks and known sites are kept by their world components
(`WorldComponent_PhobosSkies` saves `SkyStation`s with a `known` flag).

## Tie-ins

IRBM (`RadarUtility.IsMissileDetected`), Combat Extended shells, Fortified Features Framework's tracks and sensors (read-only), The Dead
Man's Switch's air defence, VehicleRaid's hover craft (through `OnMapFlight`), Rimatomics' dish (by name). The detail is in
[radar and air defence](../signals-and-defence/radar-and-air-defence.md) and [air-defence tie-ins](../signals-and-defence/air-defence-tie-ins.md).

## Performance

Asked only when someone looks: carried pictures (30-tick throttle, cache pruned past 32), `RadarTargets.InFlight` (once a tick at most),
colony pictures. Fixed cadences: hearing and direction finding every 250 ticks, offset; `CarriedRadarFleet` 60; `EmitterList` and
`JamFields` 60 a map; the warning receiver and enemy skies 60 a player flight. Most rows still owe a `perf.py` recording.

## Limits and known gaps

The gotchas above, plus: weather does not touch world-map flight except night; nothing puts a crewed vehicle's
radar on standby when it would be wiser (a crewless aircraft goes silent by itself, UA9). Over the world, direction finding hears only
radar sites and jammers: ordinary radios are not on the emitter list. Since Radio 0.609.0 a direction-finding set writes a bearing beside each call it hears ([intercept files](../signals-and-defence/signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026));
since Radio 0.611.0 they are crossed, with a listening post's, an intercept desk's, a client town's and a satellite's pass ([where they send from](../signals-and-defence/signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)).

## Tests

`tests/PhobosFramework.Rules.Tests` (`RadarRule`, `BurnThroughRule`, `SkyRule`), `tests/PhobosRadio.Physics.Tests`; in-game rows in
[the test pass](../in-game-test-pass.md).

## Sources

The sums are ours, built on these (read 28 Nov 2026 for the radar record; its [Sources](../signals-and-defence/radar-and-air-defence.md#sources) list the rest).

- Naval Air Warfare Center Weapons Division, *Electronic Warfare and Radar Systems Engineering Handbook*, NAWCWD TP 8347, 4th
  edition, 2013 (primary): the radar equations, burn-through, horizon and radar cross-section. Copy read at
  [everyspec.com](https://everyspec.com/USN/NAVY-General/NAWCWD_TP_8347_4TH-ED_2013_55921/) (a hosting site, not the author).
- The MathWorks, ["Modeling Radar Detectability Factors"](https://www.mathworks.com/help/radar/ug/modeling-radar-detectability-factors.html)
  (vendor documentation): 13.12 dB steady and 21.14 dB Swerling 1, 90 % chance, one false alarm in a million.
- International Telecommunication Union, ["Specific attenuation model for rain for use in prediction methods", ITU-R P.838-3](https://www.itu.int/rec/R-REC-P.838-3-200503-I/en)
  (primary).
- Radar sizes from the formula above are authored; the per-body figures in Rules.xml and SkyTraffic.xml are authored from the radar
  record's secondary sources.

## Why it is this way

[Decision log](../decisions/radar-and-sensors.md); [radar and air defence](../signals-and-defence/radar-and-air-defence.md); [radar on the move](../archive/radar-on-the-move.md);
[aircraft countermeasures](../archive/aircraft-countermeasures.md); [electronic warfare](../signals-and-defence/electronic-warfare.md); [over the horizon](../archive/radio-over-the-horizon.md).

**Records kept in place:** [radar and air defence](../signals-and-defence/radar-and-air-defence.md), [radar on the move](../archive/radar-on-the-move.md),
[air-defence tie-ins](../signals-and-defence/air-defence-tie-ins.md), [aircraft countermeasures](../archive/aircraft-countermeasures.md),
[electronic warfare](../signals-and-defence/electronic-warfare.md), [radio jammers](../archive/radio-jammers.md), [over the horizon](../archive/radio-over-the-horizon.md) and
[autonomous aircraft](../aircraft/autonomous-aircraft.md).

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): RMD28 and X41: a device that sends is an emitter, heard and found like any other; the pin "stay unheard" (design only).

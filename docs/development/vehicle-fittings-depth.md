# How deep each vehicle fitting runs, and which to deepen next (6 Dec 2026)

**Status (6 Dec 2026):** the deepenings are being built in the round's order, slices 23 to 34 of [three frameworks to gather](frameworks-to-gather-2026-12-06.md)
(the owner's go for the whole round, 6 Dec 2026). **FDP3 and FDP4 are built** (FDP3: D'thorga Framework 0.485.0, Radio Framework 0.241.0,
test row 1962; FDP4: Radio Framework 0.242.0, test row 1963): see "as built" below. Not yet tested in game. FDP5 is a tool now (phobos-modkit 1.196.0, `effects depth`). FDP6 is built too (Framework 0.486.0, test row 1964), and FDP7 (Framework 0.487.0, Medical 0.48.0, test row 1965). FDP8 is built on the owner's card and pick (Framework 0.495.0, Weather 0.2.0, test row 1976). FDP9 is built (Framework 0.488.0, test row 1966), FDP10 (Framework 0.489.0, test row 1967) and FDP11 (Framework 0.490.0, Vehicles 0.141.1, test row 1968). FDP12 is built as a depth model on the owner's card (Framework 0.493.0, test row 1974). FDP13 is built (Framework 0.491.0, test row 1969). FDP14 is built as a switch between friends only and answering everyone (the owner's card of 6 Dec 2026; Framework 0.492.0, Radio Framework 0.245.0, test row 1973). Nothing in FDP is left unbuilt or unasked; most lean on
"devices on vehicles" in [three frameworks to gather](frameworks-to-gather-2026-12-06.md).

The owner, 6 Dec 2026 [O]: **"Are there any other vehicle parts/fittings/customizations/etc that need a deeper simulation in their code of
which I'm forgetting?"**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise.

## Before you start

- **Read 6 Dec 2026**: 84 fittings, 9 tunes and 159 upgrade-tree nodes. The Seabed Crawler's 8 nodes and the submarine code are left out:
  submarines are on the back burner.
- **The main finding: almost everything electronic on aircraft is a flat number**, while the colony already has full models (radar,
  jamming, the HF tuner, the weather station, medical oxygen) the vehicle versions could share. That sharing is "devices on vehicles"
  (GAT9) in [three frameworks to gather](frameworks-to-gather-2026-12-06.md).
- **The fittings audit of 27 Nov 2026** ([fittings audit](fittings-audit.md)) asked whether something reads each fitting; it found
  nothing wholly dead. This record asks **how deeply** each is read. The gate's "declared effects" check (`config/effects.json`) still
  asks only the first question.
- **Countermeasures have a record of their own**: [aircraft countermeasures](aircraft-countermeasures.md). **The radar kit has one
  too**: [radar on the move](radar-on-the-move.md).
- **The list is a tool now** (FDP5, slice 25): `config/fitting-depth.json` holds this inventory's judgements, one per fitting, tune and
  upgrade node, and `python -m phobos_modkit effects depth --root ../../..` (from `external/phobos-modkit/python`) lists every one the
  Defs hold beside its depth, with what is new and not judged yet and what was judged but is gone. The inventory below was read by hand
  from the Defs and code.

How deep: **full**, its own model with state; **partial**, some model; **flat**, a factor, an offset or a flag; **nothing**, no effect
beyond its power draw.

## The inventory

Paths are under `src/PhobosFramework.Vehicles/` unless they start with `src/` or `mods/`.

### Sensors and electronic warfare

| Fitting or node | Code | Depth | A deeper colony twin |
| --- | --- | --- | --- |
| Radar kit (`PhobosFitting_Radar`) | `Service/AirCombat.cs:52`, `Service/TurretPace.cs:49` | **flat**: gives back half the aim lost to weather and dark | **Yes**: `src/PhobosRadio/Physics/RadarRule.cs`, the colony radars. [Radar on the move](radar-on-the-move.md) |
| Osprey terrain-following radar (node `TerrainRadar`) | Only its power load (`Vehicle_Osprey.xml:1098-1107`) | **nothing** | The same radar code. Its words promise more (below) |
| Warning receiver (`warning`; the Prowler's ICAP III) | `AirCombat.cs:206`, `Flight/EnemySkies.cs:83` | **flat**: hears only The Dead Man's Switch – Expedition's events and world-map sites | The radio's one-way sum: RD16 in [radar and air defence](radar-and-air-defence.md) |
| Night sight | `TurretPace.cs:145`, `AvionicsAimRule` | **flat** aim factor | None |
| Navigation set, autopilot | `Systems_Avionics.xml:155-215`; `Service/RoughLandings.cs:62`, `Flight/Rounds.cs:252` | **flat** (speed ×0.85 and fuel ×1.15 in poor visibility without them) | None |
| ECM pod | `Service/EcmPod.cs:23`, `AirCombat.cs:169`, `:182` | **flat**: 30% misses for unmanned turrets, hit ×0.8, lock ×1.4 | **Yes**: the burn-through sum (`src/PhobosFramework/Rules/BurnThroughRule.cs`) |
| Radio jamming pod | `src/PhobosRadio.Vehicles/RadioJammerPods.cs:20` | **full**: noise in the radio's link budget | It is the radio's model |
| Busbar jammer mast | `Systems/CompPhobosGeneratorSet.cs:484-509`, `Service/JamFields.cs` | **partial**: radios by noise, radar by burn-through; the warning receiver still a flat radius (`Rules_VehicleSystems.xml:414-417`) | No colony jammer yet: [radio jammers](radio-jammers.md) |
| Osprey infrared jammer, C-27J defensive aids | `AirCombat.cs:164` | **flat**, never runs out | None. [Aircraft countermeasures](aircraft-countermeasures.md) |
| Countermeasure dispensers | `Systems/CompPhobosDispensers.cs:34`, `AirCombat.SpendSalvo` | **partial**: the magazine has state, the effect is flat | [Aircraft countermeasures](aircraft-countermeasures.md) |
| Transponder (friend or foe) | No fitting: every aircraft answers (`src/PhobosRadio.Vehicles/AircraftRadarTargets.cs:17-18`) | **flag** | — |

### Radios

| Fitting | Code | Depth | A deeper colony twin |
| --- | --- | --- | --- |
| HF sets and antennas (7) | `src/PhobosRadio.Vehicles/VehicleHf.cs`, `VehicleRadios.cs` | **full** link budget, except the tuner: a flat loss of 3 or 10 dB (`VehicleHf.cs:166`) | **Yes**: `src/PhobosRadio/Physics/TunerRule.cs` works the standing-wave loss; `radio-vehicle-hf.md` calls the vehicle figure a stand-in |
| Dual-band, marine, aviation, Morse key, repeater, slow-scan, satellite dome and flat antenna, remote control | `src/PhobosRadio.Vehicles/` | **full** | Shared with the colony |

### Lights and smoke

| Fitting or node | Code | Depth | Notes |
| --- | --- | --- | --- |
| Searchlight | `Systems/Searchlight.cs:21` | **partial**: a fixed pool a few cells ahead, never aimed | Its words promise more (below) |
| Work lamps; drill rig and survey work lights | `Systems/WorkLamps.cs:16` | **partial**: an 8-cell game light | — |
| Landing lights | Read by `RoughLandings` | **flat** | — |
| Smoke dischargers | `Service/SmokeDischargers.cs:27`, the game's smoke launcher | **partial**: smoke never hides from radar or heat sights | — |

### Armour and protection

| Fitting or node | Depth | Notes |
| --- | --- | --- |
| Armour kits (engine guards, body and cab plates, armoured cab) | **flat**: Vehicle Framework armour, carried weight | — |
| Run-flat tyres | **flat**: armour only; a flat tyre still drags (`CompPhobosVehicleSystems.cs:3014`) | Nothing lets a vehicle drive on a flat |
| Gun shield, gun ring | **flag** | — |
| Ram bar | **flat** | — |
| EMP hardening | **flat** (`Service/VehicleEmp.cs:22`) | — |
| Spall liners (Combat Extended) | **full** (`Service/Spall.cs`) | — |
| Extinguisher, engine and crew fire suppression | **full** (`Service/FireFighting.cs:28`) | — |
| Ammunition locker | **partial** (`Service/AmmoLocker.cs`) | — |

### Crew, medical and life aboard

| Fitting or node | Code | Depth | A deeper colony twin |
| --- | --- | --- | --- |
| Cabin oxygen | `Service/CruiseHeight.cs` | **partial**: lets the aircraft cruise high | **Yes**: D'thorga Medical's oxygen supply (`src/PhobosMedical/Equipment/Comps/OxygenComps.cs:37`), not used on litters |
| Litter kit, C-27J stretchers | `Litter/CompPhobosLitter.cs` | **partial**: holds and tends patients | Medical's bedside machines are not used on litters |
| Litter vitals monitor, bunk sleep accelerator | `Camp/CrewMachines.cs` | **flat** (the game's machines' own fixed figures) | The game's are as flat |
| 12-volt fridge | `Service/CampAccessories.cs` | **partial** | The cold box (`SetOut/Building_PhobosColdBox.cs`) |
| Galley, field kitchen | `SetOut/CaravanCooking.cs`, `SetOut/FieldKitchen.cs` | **full** | — |
| Crew water tank | `src/PhobosFramework.Vehicles.Hygiene/CompPhobosCrewWater.cs` | **full** | — |
| Camp kits (tents, awning, camper, bunk) | `Camp/CompPhobosCamp.cs`, `Cabins/` | **full** | — |
| Cab stereo, reading light | `LifeAboard/LifeAboard.cs:89-91` | **partial** | — |

### Power, lifting, engines and work

| Family | Depth | Notes |
| --- | --- | --- |
| House batteries, power outlet, generator set | **full** | Deeper than the game's own battery |
| Solar panel | **partial** (`Schema/Inputs.cs:650`: sky glow × open sky) | As deep as the game's solar |
| Recovery winch, cargo hooks, rescue hoist and fast rope, the tipper's grab, route kit, mech link, remote control | **full** | — |
| Auxiliary and ferry tanks | **flat** (`fuelCapacityFactor`) | Known gap: extra fuel weighs as a share of the base tank (`upgrades-and-fittings.md:350`) |
| Snorkel | **flat** (`Schema/Inputs.cs:407-423`: a light vehicle stops in a river without it) | No wading depth |
| Heavy air filter | **flat** (`airFilterPerHour` ×0.4) | — |
| Drivetrain fittings, the 9 tunes, jet engine fittings | **flat inputs to full models** | Nothing to do |
| Tanker, survey truck, drill rig, bowsers, water treatment, farming nodes; tow hitch, airdrop and parachutes | **full** | — |

**Absent altogether**: a vehicle weather kit (the colony's `src/PhobosFramework/Forecasts/CompPhobosWeatherInstrument.cs`), a mine
roller, a dozer blade, NBC filtration, a thermal sight beyond the night sight, cargo racks beyond a capacity figure.

## Words that promise more than the code does

| Fitting | Its words | What the code does |
| --- | --- | --- |
| Osprey terrain-following radar | "lets the aircraft fly low and blind, at night and in weather" (`AircraftUpgrades.xml:52-54`) | Draws power only; the node's own comment says "the node now, its effect later" (`UpgradeTree_Osprey.xml:152-154`). The audit counted it read because its load reads it |
| Searchlight | "shooters can see who stands in it" (`Fittings.xml:368`) | True only under Combat Extended (`Searchlight.cs:8-14`) |
| Busbar jammer mast | enemies inside "lose their radar" (`UpgradeTree_GeneratorSet.xml:138`) | Since RD5 a radar still sees close targets through the jamming |
| The Prowler's ICAP II and III | Their grant names are read by nothing (accepted in `config/effects.json:47-52`) | Only their radius factors work |
| Aircraft kits' amps | Sized for 24 V while aircraft run at 12 V | Left as authored on purpose by the audit (`fittings-audit.md:49-51`) |

**The owner's card (6 Dec 2026): leave the words until the behaviour is built** [O]: "Leave them until built, which they will be, and we
haven't published anything yet anyway ^ ^". Not chosen: fix the words now (the agent's lean), each saying what it does today. So each
deepening below that makes a promise true says so in its changelog, and these words stand as its promise until then.

## The fittings newer than the audit

The audit read 65 fittings on 27 Nov 2026; **19 came after it** and had their words read against the code on 6 Dec 2026 (by a reading
agent, its claims checked against the files it named). No tune and only one upgrade node (the generator set's exhaust turbo-generator,
whose words are true) came after it.

**True to their words**: the solar panel (the lithium battery's refusal to charge below freezing is not mentioned), the aviation and
dual-band radios, the Morse key (its "far beyond voice" holds against a direct voice link, not one carried over relays), the jamming pod
(its 120 kg is not mentioned), the compact HF set, the plain, tuned and wire whips, and the landing lights (their 43 A not mentioned).

| Fitting | What its words promise | What the code does | Verdict |
| --- | --- | --- | --- |
| Searchlight (`Fittings.xml:365`) | "shooters can see who stands in it"; "draws heavily on the generator" | Shooting reads light only under Combat Extended (`Searchlight.cs:12-14`); its 60 A load runs whenever it is dark, so **it drains the battery with the engines off** (`Fittings.xml:380-386`) | Over-promises; omits a cost (in the table above too) |
| Galley (`Fittings.xml:411`) | Cooks while the caravan rests, "and a boat's cooks at sea" | Cooking on the move needs the night-driving setting, off by default, and fit drivers (`CaravanCooking.cs:120-126`, `NightDriving.cs:80-86`); no path of its own for boats | Over-promises at sea (whether Vehicle Framework rests boats at sea was not checked) |
| Satellite dome (`SatelliteDome.xml:12`) | "turns … or rolls at sea" | It serves only the dual-band radio, and a boat's voice bay holds the marine radio from the factory, "in place of the dual-band set" (`MarineRadio.xml:3-5`) | Omits a condition: on a factory boat it does nothing |
| Flat satellite antenna (`FlatAntenna.xml:11`) | "Fits any vehicle" | No mount on aircraft; the same boat condition as the dome | Slight over-promise |
| **Marine radio** (`MarineRadio.xml:9`) | "The boat's radio" | It has no `kinds` limit, and every land vehicle has the mount it needs; on a truck it puts the truck's vehicle-control radio on the net, not a marine set (`VehicleRadios.cs:104-106`, `:164`, `:171`) | **A code fault, not words**: it can be fitted where it makes no sense. Reported for the owner's word; a fix to something broken |
| HF halt wire (`HfRadio.xml:282`) | "the best of the vehicle antennas" | Worse than the motorised whip on 17 m to 10 m (`HfRadio.xml:339-342` against `:350-353`) | Slight over-promise |
| HF rack, mobile and compact sets (`HfRadio.xml:14`, `:46`, `:78`) | "80 m to 10 m" | They carry 160 m too (`HfRadio.xml:129`, `:165`, `:202`); the rack and mobile sets lose 6 dB to engine noise on the move (`VehicleHf.cs:428-438`), not mentioned | Understated; omits a cost |
| Slow-scan console (`SlowScanConsole.xml:10`) | A passenger drives another vehicle from the road | The passenger needs the Remote operation work type (`OrderDuty.cs:66-67`), and it serves only crewless convoys with no working route kit (`RoadOrders.cs:169-190`) | Omits conditions |

Under the owner's card these words also stand until their behaviour is next touched, **except the marine radio**, which is a fault in
what can be fitted, not in words.

## What to deepen, in order [A]

Cheapest first: those with a colony twin, shared through "devices on vehicles" (GAT9).

| Row | Deepening | Shares | Record |
| --- | --- | --- | --- |
| FDP1 | **Countermeasures against our own SAMs**, then flares and chaff that look and work like the real thing | The one emitter model, a luring rule | [Aircraft countermeasures](aircraft-countermeasures.md) |
| FDP2 | **The radar kit and the terrain-following radar made real** | `RadarRule` (moved to the Framework, GAT6) | [Radar on the move](radar-on-the-move.md) (RMV1, RMV2) |
| FDP3 | **The warning receiver by the sum** | The radar's one-way half | RD16 in [radar and air defence](radar-and-air-defence.md). **Built**, Framework 0.485.0, row 1962 |
| FDP4 | **The HF tuner by its standing-wave loss** | `TunerRule` | `radio-vehicle-hf.md` already plans it. **Built**, Radio 0.242.0, row 1963 |
| FDP5 | **A generated list of fittings with their depth**, so the next audit is a tool, not a read | `python scripts/vehicle-bindings.py`'s report gains a depth column from `config/effects.json` [A] | **Built** as phobos-modkit 1.196.0's `effects depth`, not in vehicle-bindings: see "FDP5 as built" |
| FDP6 | **The Busbar's warning-receiver radius** by burn-through, as its radar jamming already is | `BurnThroughRule` | **Built**, Framework 0.486.0, row 1964 |
| FDP7 | **Litter oxygen** from D'thorga Medical, where it is installed | Medical's oxygen supply | **Built**, Framework 0.487.0, Medical 0.48.0, row 1965 |
| FDP8 | **A vehicle weather kit**: the colony's weather instrument carried, feeding forecasts on the move | `CompPhobosWeatherInstrument` | **Built** (Framework 0.495.0, Weather 0.2.0): see "FDP8 as built" |
| FDP9 | **An aimed searchlight**: turned by a crew member, lighting what it points at | — | **Built**, Framework 0.488.0, row 1966 |
| FDP10 | **Smoke that hides**: from radar and heat sights, not only the eye | The radar sum; the night sight | **Built**, Framework 0.489.0, row 1967 |
| FDP11 | **Run-flats that drive flat**: slower, but going | The drivetrain's rolling resistance | **Built**, Framework 0.490.0, row 1968 |
| FDP12 | **Wading depth for the snorkel**: water depth against the air intake's height | The fording rule | **Built** (Framework 0.493.0): see "FDP12 as built" |
| FDP13 | **Extra fuel weighs what it holds** | The fuel model | **Built**, Framework 0.491.0, row 1969 |
| FDP14 | **A transponder you can switch off**: an unknown contact to every radar, ours and theirs | The radar's friend-or-foe rule (RD9) | [Radar on the move](radar-on-the-move.md). **Built as friends only or answering everyone** (Framework 0.492.0, Radio 0.245.0): see "FDP14 as built" |

## The four questions

Each deepening answers them in its own record when it is designed in full. For the list as a whole: it **lets** fittings do what their
names say; **stops** a fitting being a bonus with nothing behind it; **changes** fitting choices into trade-offs (power, fuel, wear);
and **what outside notices** is each fitting's own: radars and other factions for the electronics, colonists for the lights and the
medical kit, the weather for the weather kit.

## Cost

Each row states its own cost when designed in full. A device's work runs at its colony twin's intervals and costs nothing while off
(GAT9). FDP5 is a tool, run by hand and by the gate's report, never in the game.

## FDP3 as built (slice 23, 6 Dec 2026)

D'thorga Framework 0.485.0 and Radio Framework 0.241.0; test row 1962. Not yet tested in game.

- **What it hears.** A player's aircraft in flight on the world map, with its warning receiver working, hears another faction's radar
  station or missile site within `SkyRule.HeardTiles` of it: three times how far the site looks out [authored, `SkyRule.HeardFactor`],
  never past the horizon from the aircraft's height. A site's figures carry no power, so the factor stands in for the one-way sum; any
  search radar's pulse, put through that sum, carries past the horizon, so in play **the horizon and the high ground decide**. The Radio
  Framework lends its terrain sum (`SkySight.RegisterShadow`), so a ridge between hides a site from the receiver as it hides an aircraft
  from the site.
- **Radars aboard other aircraft** are heard by the real one-way sum (`RadarRule.HeardRangeMetres`): their own watts, gain and frequency
  from the one emitter list, against the receiver's floor of -60 dBm and 0 dBi [authored, in the air-combat rules], cut at the horizon
  between the two heights.
- **What the crew is told**: a message with the compass bearing and what it is ("Iron Pact's medium-range missiles at Harrow"), and
  whether that radar can already see the aircraft by its own two-way sum. Each is told once, until it is out of hearing again; the list is
  saved with the flight. The radar never knows it was heard.
- **What it does not change**: the warnings that were already there (a site tracking, locking on and launching; The Dead Man's Switch –
  Expedition's events) are told as before. The enemy skies' own look still runs only with "Aircraft can be shot at" on; the receiver
  listens whenever there are sites in the skies or radars that fly. No setting is new: the fitting is the switch.
- **Owed**: RD16's other half, other factions' aircraft hearing ours and turning away or going low, needs enemy sorties the skies do not
  have. **perf recording owed, before and after**: by reasoning, one distance per hostile site once a second for each of the player's
  aircraft in flight with a working receiver (the high ground only for a site within hearing), and the flying radars read once every 250
  ticks for every flight together.

## FDP4 as built (slice 24, 6 Dec 2026)

Radio Framework 0.242.0; test row 1963. Not yet tested in game.

- **Each vehicle HF antenna has an SWR on each band** [authored] (`swrByBand`, `swr` for a band not listed), and what it loses on a band
  is the home station's own `TunerRule.FeedLossDb`: a few metres of matched cable (0.2 dB [A]) made lossier by the mismatch, and the
  reflected power as well where nothing tunes it out. A set with a tuner matches up to its `tunerMaxSwr` (10:1 [A], as a vehicle set's
  tuner is made for whips and wires; a home station's built-in tuner is written at 3:1). The motorised whip tunes itself at its base
  (`tunesItself`): the cable sees no mismatch and its own tuner costs 0.5 dB [A].
- **The figures, by band from 160 m to 10 m**:

  | Antenna | Behind a set with no tuner | Behind a 10:1 tuner |
  | --- | --- | --- |
  | HF whip | 7.6, 5.3, 3.7, 3.0, 2.7, 2.3, 2.0, 1.6, 1.2 dB (3.3 on average; it was a flat 3) | 0.3 to 0.8 dB, but 7.6 on 160 m, beyond the tuner |
  | HF wire aerial (aircraft) | 6.5 down to 1.2 dB (2.9 on average; it was a flat 3) | 0.3 to 0.7 dB, but 6.5 on 160 m |
  | HF halt wire, cut for 80 m | 6.5 on 160 m, 1.2 on 80 m, rising to 8.5 on 10 m (it was a flat 10) | 0.3 to 0.9 dB from 80 to 20 m; beyond the tuner on 160 m and from 17 m up |
  | Motorised HF whip | 0.7 dB everywhere (it was 0) | the same |

- **What changes in play**: behind a set with a tuner an antenna was free before; now it pays well under a decibel, and on the bands
  beyond the tuner it loses as if there were none. The convoy's way home picks the band that gets through, so the halt wire still
  does its work on 80 and 40 m. Another modder's antenna with no SWR figures keeps the flat `untunedLossDb` as before.
- **Owed**: the vehicle's Fittings tab could show the SWR band by band, as the home station's SWR meter does; not built.
  **perf recording owed, before and after**: by reasoning, a few more sums per band where an end is built, which is already only asked
  at most once a tenth of a game hour a convoy.

## FDP5 as built (slice 25, 6 Dec 2026)

phobos-modkit 1.196.0; a tool, so no mod version and no test row.

- **Where**: `effects depth`, beside the kit's declared-effects check, not in `vehicle-bindings.py` as the row first said [A changed by
  the agent]: the shared rules put a tool game-free in the kit, and the effects table already finds every fitting, tune and upgrade
  node from the Defs alone, with no game run. `vehicle-bindings.py` reads a report the game writes, so a depth column there would
  need a game start.
- **The table**: `config/effects.json` names `config/fitting-depth.json` under `depth`, and the upgrade trees' kind gives its nodes as
  subjects (`Tree/NodeKey`). The depth table holds the levels (full, partial, flat, flag, nothing) and one entry per thing, with a
  note, the code that reads it and a deeper twin where there is one. It was seeded from this record's inventory, with FDP3 and FDP4's
  changes and the carried radars of slice 11 written in.
- **What it showed on 6 Dec 2026**: 253 things (85 fittings, 9 tunes, 159 nodes); 231 judged, 22 not: the Seabed Crawler's 8 nodes
  (left out with submarines, on purpose) and 14 the inventory never read (the C-27J's defensive aids, fire tank and gun kit; the Osprey's
  second hook, armour kit, inlet barrier and three guns; the flatbed's high sides; the shower trailer's four). **Not judged yet** is
  a list for the next audit, not a fault.
- **Never fails the gate**: a depth is a person's judgement; the report keeps the list whole.

## FDP6 as built (slice 26, 6 Dec 2026)

D'thorga Framework 0.486.0; test row 1964. Not yet tested in game.

- **Inside a hostile jamming field, an aircraft's warning receiver still hears a shooter close enough**, where before it heard
  nothing: `BurnThroughRule.HeardRange`, the one-way half of the burn-through sum. A radar's pulse reaches the receiver once, falling
  as the square of its distance, against the jammer's noise, falling as the square of the jammer's; so it hears out to a factor times
  the jammer's distance (`warningReceiverBurnThrough`, 3 [authored] in the air-combat rules), linear where a radar's own echo goes
  as the square root. At the jammer itself it hears nothing; at the field's edge, three radii out.
- **Where it counts**: the dodge on a map, for the shot being dodged (`AirCombat.Evasion` with the launcher, from our own
  `AirborneEvasion`). The Harrier's and the Prowler's own dodge patches pass no launcher and keep the flat rule (heard nothing inside
  the field); so do the lure's cue, the lock time and every world-map use, where no shooter stands on the same map.
- **Any faction's**, both ways: a raider's aircraft inside the player's Busbar field hears a close shooter by the same sum.
- **perf recording owed, before and after**: by reasoning, one extra distance and a square root per shot at an aircraft inside a
  hostile field; nothing outside one.

## FDP7 as built (slice 27, 6 Dec 2026)

D'thorga Framework 0.487.0 and D'thorga Medical 0.48.0; test row 1965. Not yet tested in game.

- **A patient on a vehicle's litter breathes from its cabin oxygen**, where D'thorga Medical is installed: each pass of the litters
  (every 250 ticks, while anyone lies on one), while the cabin oxygen fitting works (fitted, fed and the engine running: the same test
  as the cruising height's, `CruiseHeight.CabinOxygen`), every patient who needs oxygen by Medical's own rule (`NeedsOxygen`, the
  bed's) is put on Medical's oxygen treatment for the pass, as a bed's oxygen supply does.
- **Neither mod references the other**: the Framework gains `CarriedCare` (in `Phobos.Framework.Health`, beside the surgery bars), a
  small registry where a carrier says what care it can give (`CarriedCareKind.Oxygen`) and a mod that owns a treatment registers how to
  give it. Medical registers `OxygenService.GiveCarried`. A next carrier (a field hospital tent, a stretcher team) or a next care (warmth,
  a drip) is a flag and a registration, not new wiring [A: agent's design].
- **No fuel**: the concentrator makes its oxygen from air, on the vehicle's power, which the fitting already draws; a bed's cylinder
  supply burns fuel, the cabin's does not [authored, as the fitting's own description says].
- **Cost**: nothing with Medical absent or nobody on a litter; otherwise one fitting check and a look at each patient's breathing per
  pass. No perf recording needed by the round's order (not marked perf).

## FDP8 as built (slice 28, 6 Dec 2026)

D'thorga Framework 0.495.0 and D'thorga Weather 0.2.0; test row 1976. **Not yet tested in game.** No setting is new.

- **The mount**: a **weather mast mount** appended last to every land loadout (the land base, electric, the generator set, the trains) and the
  boat's, after the radar mast mount of slice 21. **Not aircraft** [A]: they carry air-data instruments of their own, and a mast on an airframe
  would be odd; the owner may widen it.
- **The fitting** (`PhobosFitting_WeatherMast`, in D'thorga Weather's `Mods/VehicleFramework`, loaded with Vehicle Framework): 15 steel, 2
  components, 12 kg, 0.5 A, complex furniture research (the screen's) [A].
- **What it does**: while one of the player's vehicles with it working stands on a map, the map's weather station counts it as its
  **barometer** (`MapComponent_PhobosForecast.AddBarometerSource`, answered by `WeatherMasts.OnMap`), so a camp, a raid site or a caravan's
  stop gets the colony's forecast card. Only the barometer, as this record said: a screen wants a morning reading in the open, which a
  vehicle's box on a mast cannot give [A].
- **Its picture**: the owner's pick (try 2), a side view, so it ships as the **fitting's icon**. **Not drawn on the vehicle yet**: an overhead
  picture to lay on the vehicle would be another paid picture, owed when the owner wants one.
- **Seen in play**: `vehicles.weather-mast`.
- **Cost**: asked by the station's hourly look, and as an instrument is built or taken away: a pass over the map's spawned pawns.

### What waited, and why


**The owner's card (6 Dec 2026): "A new weather-mast mount on every loadout"**, against the agent's lean to the cabin or avionics mount
with the barometer's picture: a place of its own on each vehicle, every loadout gaining a row, and a new picture bought for the mast.
**The picture is made**: `assets/phobos-weather/requests/weather-mast-paid.json` (`gpt-image-2`, two tries, US$0.11; references our snorkel
fitting icon and D'thorga Weather's screen), offered on the Picks page. **The slice is built once it is picked** (the owner's rule: real
art before the first test, and no stand-in for a fitting's picture): the mount appended to every loadout as the hook mount is, the kit a
fitting on it in D'thorga Weather's Vehicle Framework folder, and its own test row.

Before the answer, two things wanted the owner, asked as the card `vehicle-weather-kit`:

- **What was found**: the colony's weather instruments are D'thorga Weather's, so the kit is that mod's, in a folder that loads only
  with Vehicle Framework (a tie-in, optional both ways). **On the world map nothing has weather of its own**: the game makes a map's
  weather only when the map opens. So "forecasts on the move" can only mean a vehicle standing on a map (a camp, a raid site, a
  caravan's stop) counting as that map's barometer, and giving the colony's forecast card there; a convoy on the road between tiles
  has no weather to read [observed in the game's code; a design consequence, not a choice].
- **The card asks** which mount the kit goes on and what its picture is. The agent's lean: the cabin or avionics mount most vehicles
  already have, and D'thorga Weather's own barometer picture, the same instrument, so no paid art. The other options: a new mast mount
  on every loadout with a bought picture, or leaving it.
- Once answered, the slice is built in D'thorga Weather's Vehicle Framework folder, with its own test row.

## FDP9 as built (slice 29, 6 Dec 2026)

D'thorga Framework 0.488.0; test row 1966. Not yet tested in game.

- **Two buttons on an aircraft with the searchlight fitted**: "Aim searchlight" picks a spot or a person within its reach, and
  "Searchlight ahead" turns it back. Both use the searchlight fitting's own icon. The pool stands on the spot, or follows the person
  at the searchlight's usual look (every few ticks, moving only when they reach another cell).
- **Someone must work it**: anyone aboard, alive, awake and able to use their hands. With nobody able, the button is greyed with the
  reason and the light shines ahead; it goes back to its aim when someone is.
- **Reach**: `aimReachCells` on the beam, 25 cells for the Nightsun [authored: the real one reaches about a kilometre, far past a
  map's play]. Out of reach (the aircraft flew off, the person ran), it shines ahead and keeps the aim for when they are back in reach.
  A person who dies or leaves the map ends the aim.
- **Not saved** [A: agent's choice]: the aim is an order of the moment; a loaded game shines ahead. The light itself (on, off, by
  night) is unchanged and still decided by the switch and the generator.
- **Cost**: unchanged while it shines ahead; aimed, one distance and a crew look per placement (every few ticks while lit).

## FDP10 as built (slice 30, 6 Dec 2026)

D'thorga Framework 0.489.0; test row 1967. Not yet tested in game.

- **What was there**: the game's smoke, and Vehicle Framework's turrets, treat all smoke alike: a turret's shot through any smoke has 0.7
  of its chance [observed: Vehicle Framework 1.7's `TurretShotReport.HitReportFor`], whatever its sight. An aircraft's night sight and
  radar give back its aim in the dark and the weather (`AvionicsAimRule`), with no thought of smoke.
- **Now**: a smoke discharger's grenade leaves a screen (`SmokeScreens`) that also blinds heat sights and radar: for a minute, within 5
  cells of where it landed (`SmokeRule.Screens`, both [A]), an aircraft's weapon aiming at a target inside it gets nothing back from its
  night sight in the dark or its radar in bad weather. By day in clear weather nothing changes: the eye was already spoiled by the smoke.
- **Ordinary smoke** (a fire's, a smoke grenade thrown by hand) is left as it is [A: agent's choice]: making heat sights see through it
  would weaken every smoke the player already relies on, a balance change nobody asked for.
- **Without Combat Extended** the screen needs the game's smoke still standing at the target's cell; with it, where the smoke is Combat
  Extended's own, the screen's place and minute stand for the cloud.
- **Any faction's**, both ways: a raider's truck popping smoke hides from the player's aircraft, and the player's from a raider's.
- **Words**: the discharger's description already says it hides the truck "from enemy aim", still true; no text changed.
- **Cost**: nothing while no screen stands; while one does, a distance per screen when an aircraft weapon works out its aim (once a
  second per weapon). perf recording owed, before and after.

## FDP11 as built (slice 31, 6 Dec 2026)

D'thorga Framework 0.490.0 and D'thorga Vehicles 0.141.1 (the node's words); test row 1968. Not yet tested in game.

- **What was there**: Vehicle Framework averages the parts that feed speed, so a truck with a wheel gone already limps on [observed,
  the knock-out rules' note]; the drivetrain then raises the rolling resistance by twice the share of wheels below a fifth of their
  health, so a truck on all flats rolls at three times. Run-flat tyres changed only the wheels' armour.
- **Now**: with the run-flat node fitted, a flat raises the rolling resistance by 0.4 times the share instead of 2 (`runFlatDrag` in the
  knock-out rules [A]: military inserts are rated to carry a vehicle some 50 km at about 50 km/h on a flat). All flats roll at 1.4 times,
  not 3: slower, but going. The tow forecast ("Can this pull that?") reads the same. `FlatTyreRule` holds the sum, with tests.
- **Found by its key** (`runFlatNode`, PhobosRunFlatTyres) in the vehicle's own tree, as the armoured cab is; any faction's vehicle.
- **Words**: the node's description and its explanation on our five trucks say a flat one rolls on its insert, at a fifth of the drag.
- **Only with the drivetrain model on** (its default, Full): with it off, Vehicle Framework's own averaging is all there is, with or
  without run-flats.
- **Cost**: one node lookup when the drivetrain samples a moving vehicle with a flat; nothing with none.

## FDP12 as built (slice 32, 6 Dec 2026)

D'thorga Framework 0.493.0; test row 1974. **Not yet tested in game.** No setting.

**The owner's card (6 Dec 2026): "Build the depth model anyway"**, against the agent's lean to set it aside: depth from each water terrain
against an intake height that grows with weight, ready for a mod with deeper fordable water, with no change in today's game.

- **The rule** (`WadingRule`, five tests): depth from a water terrain's path cost, so other mods' waters count: the game's shallow water
  (30) about 0.5 m and its chest-deep water (42) about 1.2 m [authored], straight between and on past them. Intake height from weight: a
  vehicle under 2,000 kg breathes at 0.45 m; from 2,000 kg at 1.25 m, growing with the cube root of its weight (16 t: 2.5 m) [authored].
- **No change in today's game**, as the card said: in the game's two rivers a light vehicle still draws water and a heavier one fords
  unaided. A mod's river of path cost 50 (about 1.7 m) would reach a 2.5 t truck but not a 10 t one. Still water is not counted, as before.
- **Where the figures bend to keep today's answers** [A]: real vehicles breathe lower than 1.25 m at 2 t (a HMMWV fords 0.76 m unaided,
  TM 9-2320-280-10), and a 1.2 m river would flood them; the old weight class let them ford it. Calibrating to real vehicles would change
  today's game, so it went to the owner as the card `wading-intake-heights`: **answered "Keep today's answers, as built"** (6 Dec 2026), so the figures stand. The snorkel is still offered below 2,000 kg only and still
  closes the intake off entirely; a mod with deeper water would also want it offered to heavier vehicles, which the same card asks.
- **Seen in play**: `vehicles.ford-depth`, the depth over the intake where water reaches it.
- **Cost**: one sum where the fording input already looked at the terrain; nothing new runs.

### What the card replaced

Before the owner's answer the agent recommended setting it aside, and asked the card `snorkel-wading-depth`:

- **What was found** [observed in our Defs and code]: our trucks keep out of all water (`DisallowTerrainWithTag="Water"` in their
  Defs); the game's fordable waters are the shallow river and the chest-deep one; and the fording rule (`Input_Fording`) already says
  what matters: a land vehicle under 2,000 kg with its engine running in a river can draw water, heavier ones ford unaided, and the
  snorkel closes the intake off. Authored depths against authored intake heights would give the same answer in every case the game has.
- **So the work buys nothing a player sees now.** The two other options on the card: a bow wave (speed through water raises it at the
  intake; players cannot set a vehicle's speed, so it reads as chance), or the depth model anyway, ready for a mod with deeper fordable
  water.

## FDP13 as built (slice 33, 6 Dec 2026)

D'thorga Framework 0.491.0; test row 1969. Not yet tested in game.

- **What was there**: the drivetrain weighed the fuel as the tank's share full times the design's full-tank mass, so a full auxiliary
  or ferry tank weighed no more than a full main tank; and the kilograms a unit weighs (read by the cruising height and the landing
  check) fell as an extra tank raised the capacity.
- **Now** (`FuelMassRule`, with tests): each unit aboard weighs the design's full-tank mass over the design's own capacity (Vehicle
  Framework's `fuelCapacity` in the Def, before any fitting or upgrade enlarges it). A ferry tank's three quarters again of fuel weighs
  three quarters again, full; the drivetrain, the hover power, the cruising height and the landing check all read it.
- **Max gross is unchanged** (the design's, with a full main tank): an aircraft with a full ferry tank and a full cabin can be over it,
  as real ferry flights often are; the tanks' cargo cost (0.85 and 0.7 of the cargo room) still stands for the tanks themselves.
- **Words**: both tanks' descriptions say that full they weigh as much more.
- **Cost**: unchanged: a multiplication where a share was.

## FDP14 as built (slice 34, 6 Dec 2026)

D'thorga Framework 0.492.0, Radio Framework 0.245.0; test row 1973. **Not yet tested in game.** No setting: a switch on each aircraft.

**The owner's card (6 Dec 2026): "Two settings: friends only, or answering everyone"**, the agent's lean, over the off switch first asked and
setting it aside. Why not the off switch, as the card's context found [observed in the code]: an ordinary transponder answers friends only
(`RadarPicture.Identify`), so a hostile radar learns nothing from ours; our own batteries never fire at anything not hostile
(`AirDefence.MayFireAt`); and the answer is what keeps an ally's mistakes rare. Switching off would only cost the player.

- **The switch** (`Transponder`, `TransponderButton`): a toggle, "Transponder answers everyone", on every one of the player's aircraft (a
  vehicle with Vehicle Framework's launcher), off as it comes, saved on the vehicle (`PhobosVehicleSystems_TransponderEveryone`). **Also in
  flight on the world map**, where the choice matters most: Vehicle Framework offers an aircraft in flight none of its comps' buttons, so a
  postfix on `AerialVehicleInFlight.GetGizmos` adds this one [A]. It borrows the radar station's picture until its own icon is drawn (queued
  for the next local night run: `assets/phobos-framework/requests/night-27-icons-ahead.json`).
- **Answering everyone, against a site that is no enemy**: it knows whose the aircraft is and never fires at it by mistake, both on the way
  (`SkyDanger_Sites`, which the prompt before a flight reads) and as it flies (`EnemySkies.Look`). Friends only, a neutral's or an ally's
  site may still take it for an enemy with the friendly-fire setting on, as before.
- **Answering everyone, against an enemy**: its radar finds the aircraft as far as it reaches, however small the aircraft is
  (`SkyRule.AnsweredSquareMetres`: never less than the 10 m² a site's reach is written for [authored: the reply is a strong one-way signal,
  so the radar's written reach stands in for its interrogator's]). Stations warn of it as far, and **the ground's clutter no longer hides it
  low** in the Radio's fuller sum (`EnemyRadars.Sees`) [A: an interrogator's reply stands clear of clutter; only an echo is lost in it].
  **The horizon and high ground still hide it**: a reply cannot pass the Earth's curve either.
- **The radar picture**: an aircraft answering everyone is known at first sight on any scope (`RadarTarget.Civil`, Radio 0.213.0's
  airliners' flag). For the player's own aircraft on the player's own scope nothing shows differently: it was a friend already.
- **Any faction's aircraft** may answer everyone (`SkyTraveller.AnswersEveryone`); only the player's has the switch, and another faction's
  keeps friends only [A]. **Not reached**: another mod's air defence (The Dead Man's Switch - Expedition's, through our tie-in) keeps its own
  rules, which know nothing of transponders.
- **Seen in play**: `vehicles.transponder-mode` (the switch, by mode), `aircraft.transponder-spared` (a site that is no enemy held its
  fire), `aircraft.transponder-found` (an enemy site found it further off than its echo alone would show).
- **Cost**: one saved bool, read where the sky sums already read the aircraft; nothing new runs.

### What the card replaced

Before the owner's answer the slice was held back and asked as the card `transponder-switch`, with the agent's lean to a different switch:

- **What was found** [observed in the code]: an ordinary transponder answers friends only (`RadarPicture.Identify`), so a hostile radar
  learns nothing from ours; our own batteries never fire at anything not hostile (`AirDefence.MayFireAt`), so our own aircraft shown
  as unknown on our scope is a label only; an ally's site fires at a stranger by mistake only with the friendly-fire setting on, and
  the answer is what keeps that rare. **Switching off would cost the player and gain nothing.**
- **The lean**: a switch between "friends only" (today's) and "answering everyone", as airliners do: then neutral and allied sites
  never fire at it by mistake, but hostile sites see it from as far as their radar reaches, whatever its size (`SkyDanger_Sites`,
  `SkyRule.ReachTiles`). A real choice, flight by flight. The other options: the off switch as first asked, or setting it aside.

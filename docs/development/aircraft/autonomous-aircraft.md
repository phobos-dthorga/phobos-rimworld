# Autonomous aircraft (8 Dec 2026)

**Status (30 Dec 2026):** partly built. **Built:** orders by radio and a lost link, fuel for home, escort and relay, scouting,
routes round threats, quiet radars, forced landings. **Not built:** guarding the home sky (UA13), search and rescue (UA14), flying
by hand and weapons (UA17, UA18), the heat camera turret (UA8), a drone (UA19), recovery (UA34, UA39), smaller rows. **Waits on:**
the owner's go; it has no slice list.

**Out of date below** (found by reading, 30 Dec 2026; mend each when you next work here, then take its line out):

- "EW9 is designed, not built" among the five gaps: the control link is built (UA4, Radio 0.333.0).
- VR6 and VR7 as next: both are built.

The owner, 8 Dec 2026: "Currently, vehicles and those supported across our mods for Rimworld have the ability to 'drive themselves'
according to certain parameters, fittings, environmental attributes, etc. and I wish to do similar for aircraft, while making use of
their increasingly realistic RADAR, direction-finding, spotlight, radio, etc. features and the like." Then: "make use of all the
realistic radio code as per the data rates, channels, dBm, satellites, effects of jamming, RADARs and their realism both current and
planned", and of every suggestion in this record: "Let's add all of your suggestions as things to implement overtime. Some might be
implemented right away, others over a few or several days." **[O]**

**How to read the marks.** **[O]** the owner's word or card. **[code: file]** read in code on 8 Dec 2026. **[S]** a source named
beside it. **[A]** an agent's default or authored figure, for the owner to revise. "Arithmetic" is ours, from the Defs. Every figure
not marked [S] is authored.

**The physics lives on two living pages**, read before any work here: [radio links](../systems/radio-links.md) (link budgets, modes,
data speeds, the ledger, bands, relays, satellites, jamming on links) and [radar and sensors](../systems/radar-and-sensors.md) (the radar
equation, radars, pictures, being heard, direction finding, the warning receiver, light). This record names their figures where a
rule turns on them, and never restates the physics in full.

## Read this first

- **Every row is to be built** [O]. None is optional, and none is dropped for cost; a cheaper form is offered instead. The
  [steps](#the-steps-a) split them into right away, over a few days, and over several days.
- **The owner's cards of 8 Dec 2026 [O]** (all in [the owner's choices](#the-owners-choices-8-dec-2026)): all four roles; both
  control tiers, as for the trucks; the trucks' weapons rule; the kit first, drones later; either radio band; delay as physics
  dictates; HF for orders only; the radio's 1 km squeeze kept; automatic flares when crewless; a lost-link loiter set per mission;
  Shooting to aim and Intellectual to fly; and all four ways to come down whole, for crewed and crewless aircraft alike.
- **The sensors sit in the Radio, the flight code in the Framework** [code]. Flight code cannot read `CarriedRadarPictures`; UA1 adds
  a seam the Radio registers, as `SkySight.Register` and `EmitterList.Register` already work.
- **Is it in the air, and how high? Ask `OnMapFlight`** (`FliesItself`, `Airborne`, `Climb`;
  `src/PhobosFramework.Vehicles/Service/OnMapFlight.cs`). It reads our flight, the other flight frameworks and VehicleRaid's hover
  craft by name. Never read another mod's hover or flight comp directly (session b9, 8 Dec 2026).
- **On-map missions need our own flight** [code: `Flight/CompPhobosFlight.cs`]: `TakeOff`, `FlyTo`, `Hold`, `Circle`, `Land` and
  `Depart`, each with its refusal, on the Osprey and on Vanilla Vehicles Expanded's Mosquito, Cherokee and Louie (behind their setting).
  Every other aircraft flies world-map missions only ([UA37](#ua37-house-rules)).
- **Five faults or gaps in today's code that this record must fix first** [code, 8 Dec 2026]:
  1. `EnemySkies` opens a yes/no box on a risky launch, which would stall an unattended one (UA5).
  2. A crewless round asks no radio link: EW9 is designed, not built (UA4).
  3. Nothing turns a round back in flight for fuel, weather or threat (UA6, UA7).
  4. Three fuel margins: 1.0 for rounds [O], 1.15 in `ReturnFlight`, 1.15 plus two tiles in `HoldStation` (UA7).
  5. ~~A carried radar never sees aircraft over a local map, and built-in radars make no picture (UA3).~~ Built: Framework 0.547.0, Radio 0.334.0.
- **Two world scales, on purpose** [O]. Radio links (VHF, UHF, microwave) count 1 km a tile; radar, HF and everything a player reads
  count 30 km. An aircraft at 3,000 m talks about 240 tiles and sees about 8 by radar. The reasons are in
  [the radio links' decision log](../decisions/radio-links.md#the-world-scale-why-vhfuhf-count-1-km-a-tile-while-everything-else-counts-30-km).
  **Do not add a second scale inside the link service.**
- **Performance first** (`src/PhobosRadio/AGENTS.md`): each step states its cost before it is built and is measured with
  `python scripts/perf.py` before and after, asking the owner first. Nothing runs every tick for a whole map.
- **Sources**: the web search for this record was stopped by the model's safeguards, so it cites only sources our records already
  cite, and marks the rest **source owed**. Never invent one.

## The owner's choices (8 Dec 2026)

| Question | The owner's choice [O] | What it sets |
| --- | --- | --- |
| Which jobs? | All four: guard the home sky, search and rescue, scout the world map, escort and relay | UA13 to UA16 |
| Who controls? | Both tiers, like the trucks: the flight computer flies set missions by itself (one radio call), and a station operator can take it hands-on with a picture link; lost link: loiter, then home | UA4, UA17 |
| Weapons? | The trucks' rule: guns fire only with an operator and a live picture link; "fire on their own" its own setting, off. Flares, jamming and evasion are automatic | UA18 |
| What flies crewless? | The kit first (the optionally piloted kit on existing aircraft), a small drone and its ground station later | UA19 |
| The control link's band | Both, the player's choice: VHF (the trucks' remote control radio) or military UHF (the aviation upgrade) | UA4 |
| Signal delay | "It should be as physics dictates. If that's an issue with the underlying code, then fix it so the simulation is more life-like" | UA24 |
| HF for crewless aircraft | "Yes, orders only or where there's other high-priority needs and ONLY where there is appropriate HF equipment available/fitted" | UA23 |
| The world scale for aircraft links | Keep the squeeze, after the facts were laid out ([why](../decisions/radio-links.md#the-world-scale-why-vhfuhf-count-1-km-a-tile-while-everything-else-counts-30-km)) | UA28 |
| Flares and chaff when crewless | Automatic when crewless; a crewed aircraft keeps its own switch | UA18 |
| Lost-link loiter | Set per mission, one game hour by default, always cut short by bingo fuel | UA4 |
| Operator's skill | Shooting for hands-on aim, Intellectual to fly and land | UA36 |
| Shot down or out of fuel | "We might need to design a new component, or change behaviours, so it comes to a restful stop instead of just outright crashing"; then all four suggestions: controlled forced landing, disable before destroy, recovery as a mission, recovery parachute and airbags | UA32, UA34, UA39, UA40 |
| Who the soft landings protect | Both crewed and crewless aircraft | UA32, UA39, UA40 |

## How it works

One mission comp on the aircraft, with one state machine for every role. The flight computer flies it; an operator may take it
hands-on while the picture link holds; the link's margin decides which.

```mermaid
stateDiagram-v2
  [*] --> Planned
  Planned --> Launch: checks pass (fuel, weather, threat policy, link)
  Launch --> Transit
  Transit --> OnTask: arrived
  OnTask --> Transit: next leg
  OnTask --> Bingo: fuel at bingo
  Transit --> Bingo: fuel at bingo
  Transit --> LostLink: control margin < 6 dB
  OnTask --> LostLink: control margin < 6 dB
  LostLink --> Transit: link back
  LostLink --> Home: loiter time out
  Bingo --> Home
  Home --> Land
  Land --> Turnaround: refuel, rearm, wear check
  Turnaround --> Planned: relaunch
  Transit --> Down: engines lost or hit
  OnTask --> Down: engines lost or hit
  Down --> [*]: forced landing, parachute or destroyed
```

### Three bands of control, from the link's margin

The bands follow from the physics on [radio links](../systems/radio-links.md#pictures): the picture is about 15 dB weaker than control on
the same path (`OtherMode`), so it always fails first.

| Control margin (arithmetic) | What the station has | What the aircraft does |
| --- | --- | --- |
| 15 dB or more | Control and a whole picture (about 158 kbit/s) | Hands-on flying and aim allowed (delay permitting, UA24) |
| About 7.5 to 15 dB | Control and a coarse picture (down to a 0.4 share); aim worsens to 0.5 (`PictureRule.Aim`) | Hands-on allowed, poorer |
| 6 to about 7.5 dB | Control only (`ControlData`, 1,200 bit/s) | Flies its mission itself; takes orders |
| Under 6 dB | Out of touch | The lost-link procedure (UA4) |

Jamming raises the floor and moves the aircraft down these bands decibel for decibel; HF data (UA23) can carry orders where nothing
else reaches.

## The rows

Each row's cost, risk and settings are gathered in [risks](#risks-and-their-settings) and [cost](#its-cost-the-radios-performance-rule).

### Foundations

| Row | What | Built on [code, 8 Dec 2026] | Notes |
| --- | --- | --- | --- |
| UA1 | **A sensor seam for flight code**: `IAircraftSenses` (contacts with bearing, range, height, identity; direction-finding fixes; warning-receiver threats as Tracked, Locked, Launched; "jammed" and by how much), registered by the Radio | `CarriedRadarPictures.Look`, `DirectionFinding`, `WarningReceiver`, `JamFields.Covering`, `BurnThroughRule.SeesThrough/HeardThrough`; the pattern of `SkySight.Register` | Without the Radio, missions fly on fuel, weather and known sites only. The picture from home up to an aircraft joins it |
| UA2 | **Tracks for carried pictures**: speed, heading and memory of a lost contact | The colony's `RadarTracks` logic, shared, not copied | Needed to shadow, intercept or avoid |
| UA3 | **A carried radar over a local map**, and pictures for built-in radars (the C-17, the Prowler) | `RadarTargets.OverMap`; a `CarriedRadarExtension` on their loadouts | The built-in radars' figures authored from the nose radar's |
| UA4 | **The control link** (takes up EW9 in [electronic warfare](../signals-and-defence/electronic-warfare.md)). A crewless aircraft asks the `VehicleControl` ledger kind (`ControlData`, 12.5 kHz, needs 6 dB, 1,200 bit/s, one channel for two vehicles, pre-empts) on **VHF or military UHF, the player's choice of radio** [O]; the picture asks `VehiclePicture` (two channels). **Lost link** [O]: climb to a safe height, loiter (per mission, one game hour by default, cut short by bingo fuel), then home; the trucks' hold, come back and carry on remain choices. A new `AutonomousFlightRule` mirrors `RemoteControlRule` | `RadioNet` ledger, `LinkBudgetService.EvaluateWorld` with the aircraft end at cruise height (`FlightRadio.PlaceOf`); `RemoteControlRule`'s states; real lost-link delays of one to eight minutes in the cases NASA studied **[S: [NASA Ames](https://ntrs.nasa.gov/api/citations/20190001648/downloads/20190001648.pdf)]**, and "Lost C2 Link" as a planned state **[S: [ICAO RPAS Concept of Operations, 2017](https://www.icao.int/sites/default/files/sp-files/safety/UA/Documents/ICAO%20RPAS%20Concept%20of%20Operations.pdf)]** | The new aircraft radio fittings (UA37) carry the data link; a VHF link shares the trucks' stations, a military UHF one reaches the geostationary satellite |
| UA5 | **Launching unattended**: the mission's threat policy (avoid, accept, refuse) replaces the yes/no box; a letter says what was decided and why | `EnemySkiesFromMap`, `EnemySkiesInFlight`, `EnemySkiesFromCaravan`, `EnemySkies.Confirm` | The box stays for a crewed launch |
| UA6 | **Routes round threats** for our aircraft, planned again in flight when the warning receiver hears a site | `Skies.Round` (used only by faction dispatches today), `Skies.Along`, `HoldStation`'s path nodes | |
| UA7 | **One bingo-fuel rule** in one place, for rounds, holds, returns and missions: home plus reserve, per mission | `RoundRule.HasFuelFor` (1.0 [O] stands for rounds), `ReturnFlight.FuelMargin` 1.15, `HoldStation.ReserveTiles` 2 | Gathers three copies into one rule (the shared rule on one place) |

### Sensors and light

| Row | What | Built on | Notes |
| --- | --- | --- | --- |
| UA8 | **A heat camera turret**: a sensor that sees people, animals and fires in the dark within its reach, and a picture source for the station; **the searchlight aimed by the flight computer** with nobody aboard | The night sight (aim only today), `Searchlight.AimAt` (needs crew today), `PictureRule` | Its picture uses the `VehiclePicture` kind; drawn on the airframe (UA37) |
| UA9 | **Emission control**: the radar and the links go quiet ("orders only on call") when heard, or on a quiet scouting mission; passive direction finding keeps listening | `VehicleDevices` standby, `CarriedRadarHearing`, `EmitterList` | Takes up the "being found" half of UA26 |
| UA10 | **The terrain-following node does something**: a lower cruise floor, under enemy radar horizons and inside their clutter | The Osprey's `TerrainRadar` (draws 20 A, nothing else), `CruiseRule`'s floor (ground + 300 m, mountains + 600 m) | Under 100 m the enemy pays +10 dB clutter (`RadarRule`), and terrain shadows it: the realistic counter |
| UA11 | **World-map rain for the weather radar**, and missions that avoid heavy rain [A] | `BackboneWeather.RainAt(tile)` | |
| UA12 | **The transponder on a crewless aircraft**: friends only by default [A] | `Transponder.cs` | |
| UA27 | **Radar sizes for drones** (RD2, "a small drone seen late"): each drone Def sets its own `RadarSquareMetres` [A], never the formula; **carried radars under jamming** get the burn-through term they lack | `AirTrackSpec.RadarSquareMetres`, `CarriedRadar.Reach()` | |

### Missions

Each mission is the one state machine above, with its own task. Each abort has a reason and one letter; never a stream.

| Row | Mission | What it does | Built on |
| --- | --- | --- | --- |
| UA13 | **Guard the home sky** | Orbits over home as a radar picket; searchlight sweeps at night that light intruders for the turrets; shadows a contact and calls it in; **scrambles on early warning**; comes home at bingo | `CompPhobosFlight.Circle`, `RadarWarning`, UA1, UA2, UA8 |
| UA14 | **Search and rescue** | Flies a search pattern over a map or a set of tiles (patterns like the IAMSAR manual's expanding square and creeping line, **source owed**); finds downed colonists, crash sites and **an emergency locator beacon** (a new emitter a crashed aircraft or a downed colonist's radio sends, found by direction finding); hovers or lands to pick up | `DirectionFinding`, `EmitterList`, the hoist, UA8 |
| UA15 | **Scout the world map** | Searches tiles with radar and direction finding; reveals sites (`WorldComponent_PhobosSkies.Learn`); sends its picture home; **sea search** with a radar that sees vessels | `CarriedSentPicture`, `CarriedRadarExtension.seesVessels` and `RadarContactKind.Vessel` (RMV5, Radio 0.326.0, session 55), UA6, UA9 |
| UA16 | **Escort and relay** | Shadows a round or a convoy; holds station as a flying relay so crewless trucks below keep their orders; warns of threats ahead | `AircraftRelaySource` (EW7), `HoldStation`, `ConvoyRadio.CarriesOrders`, `RoadOrders` |

**How long a picture takes to reach home** (arithmetic, [radio links](../systems/radio-links.md#data-speed)): a 200 kB radar picture takes
about 1,333 s at 1.2 kbit/s, 167 s at 9.6 kbit/s and 25 s at 64 kbit/s. That sets how fresh a scouting aircraft's picture is at home.

### Control and weapons

| Row | What | Built on |
| --- | --- | --- |
| UA17 | **Hands-on from a station**: a console operator flies `CompPhobosFlight`'s orders (go to, hold, circle, land) with the picture link, in the bands above. **Its delay is ready** (signal delay LT3, Framework 0.687.0, Radio 0.474.0): give the far chain's round trip from `RoundTrips.Of` to `RoundTrips.HandsOn` and put it on the `RemoteLink`; then add LT4's greyed "Fly by hand", LT3's test row and its recording | `RemoteControl`, `RemoteLink`, `PictureRule`, the radio menus' calls window |
| UA18 | **Weapons on the trucks' rule** [O]: guns fire only with an operator and a live picture link; "fire on their own" is its own setting, off. **Flares and chaff dispense automatically when crewless** [O]; a crewed aircraft keeps its own switch | `RemoteGunRule.MayFire`, `CompPhobosDispensers.AutoDispenses`, `LureRule` |
| UA29 | **The mechanitor tier**: a mech-link fitting on light aircraft [A: light only, as the trucks' bandwidth by size] | `MechLink.cs`, `MechLinkRule` |
| UA36 | **The operator** [O]: Shooting for hands-on aim, Intellectual to fly and land; the "Remote operation" work type; tiredness on long missions [A] | The trucks' operator job |

### Physics of the links

Every figure here is on [radio links](../systems/radio-links.md); the rows say what an aircraft does with it.

| Row | What | The physics |
| --- | --- | --- |
| UA23 | **Beyond the horizon**: relay chains (at most three hops, the worst decides), the flying relay, satellites, and **HF data for orders and other high-priority traffic, only where HF gear is fitted** [O]. High-priority [A]: orders, recall, position and lost-link reports, mayday. Never hands-on, never pictures | `RelayNodes.BestChain`; the geostationary satellite carries military UHF (50 W, 13 dBi, four conversations); the dome needs 2,000 kg, the flat antenna (SG12) is for smaller aircraft; a low pass lasts about 31 min at the default lap; `DataHf` 300 to 5,900 bit/s, 120 kB a message |
| UA24 | **Signal delay, as physics dictates** [O]. New physics: the time light takes on each hop (the squeeze's metres between tiles, real slant ranges to satellites), plus the time to send a frame at the mode's speed on each hop. Hands-on precision (aim, landing) falls as the round trip grows, by a curve [A, source owed: studies of remote control with delay]; past its end the flight computer lands and aims instead. **Designed in full in [signal delay](../radio/signal-delay.md)** (LT1-LT7, 14 Dec 2026) | Arithmetic: through a geostationary relay about 0.24 s one way, 0.5 s there and back; a 64-byte control frame [A] at 1,200 bit/s takes about 0.43 s to send, at every hop; between nearby tiles light takes under a millisecond. So the slow control mode, more than distance, makes hands-on flying sluggish: a real effect, and a reason to fit the faster data link |
| UA25 | **Jamming** (takes up EW22 and RD23): the picture drops about 15 dB before control under the same jamming, then control, then lost link; the letter names jamming when it raises the floor by more than 6 dB; our own protected gap (JAM5) keeps our link inside our own jamming; later, frequency hopping (EW23) and directional antennas (EW24) as data-link upgrades | `NoiseFloor.WithJammingDbm`, `NoiseService.JammingDbm`, `WorldEndJammingDbm`, `JammedCalls.Jammed`, `LinkEvaluation.JammingLimits` |
| UA26 | **Being found** (ties EW15 and RD17): the control and picture links are emitters, so enemy direction finding and sites hear them; "links quiet" is a mission choice | `EmitterList`, `CarriedRadarHearing`, `CarriedRadarSorties` |
| UA28 | **The world scale** [O]: aircraft links keep the 1 km squeeze; at 3,000 m a link reaches about 240 tiles, at 100 m about 54, so relays and satellites matter for low flight, terrain, jamming and distance beyond | `metresPerWorldTile`; the radio's horizon sum |

### Coming down, and getting home

| Row | What | Built on |
| --- | --- | --- |
| UA30 | **Turnaround**: a mission ends in land, refuel, rearm and relaunch through the existing jobs; wear by flying hours sends it to maintenance between sorties | `CargoRefuel`, the rearm work givers, `VehicleDevices` wear |
| UA31 | **Navigation aids**: a radio landing beacon building in the air band (an emitter, no ledger channel); a crewless aircraft homes on it by direction finding to land at night or in poor visibility | `EmitterList`, `DirectionFinding`, `RoughLandings` (landing lights, a lit pad) |
| UA32 | **Controlled forced landing** [O], crewed and crewless: helicopters autorotate, aeroplanes glide, to the clearest spot they can reach away from people; ditching at sea. **Built over an open map** (Framework 0.923.0, `ar-s4` of [attack runs](../archive/aircraft-attack-runs.md#what-ar-s4-built-and-how-it-differs-from-the-design)); a deep-water ditching there is a wreck. **Between places** it glides to the best place in reach (Framework 0.979.0, `am-s1` of [airmanship](../archive/airmanship.md#what-am-s1-built-and-how-it-differs)) | `WorldGlide`, `LandingSurface`, `RoughLandings` |
| UA33 | **Outages**: the game's solar flare, nuclear-pulse outages (the PU rows) and EMP drop the links and the avionics, which starts the lost-link procedure | the PU rows in [nuclear pulse and radio](../world/nuclear-pulse-and-radio.md) |
| UA34 | **Recovery as a mission** [O]: a downed aircraft stays a vehicle on its tile; a search-and-rescue mission, the recovery winch or a tow brings it home; enemies may race to strip or capture it; a data wipe (a switch) denies them its picture | The recovery winch and tow in [hitches and trailers](../systems/hitches-and-trailers.md); the sling's "a lost thing is future content" (owner, 12 Nov 2026) |
| UA35 | **Sharing the sky**: landing pads and orbit heights reserved, so two crewless aircraft never claim one spot | `FlightGroupOrders` formation rings |
| UA39 | **A recovery parachute and airbags** [O], crewed and crewless: a one-shot fitting, repacked at a bench; it deploys on a shoot-down, an empty tank or every engine lost, and the aircraft comes down damaged, not destroyed; the crew aboard are saved with it. Drawn on the airframe | Whole-aircraft parachutes on light aircraft and parachute-and-airbag recovery of drones (**source owed**) |
| UA40 | **Disable before destroy** [O], crewed and crewless: a hit that knocks out engines or rotors forces a landing (UA32); only a catastrophic hit (fire, a blown fuel tank, a missile close by) destroys outright. **Built over an open map** (Framework 0.923.0, `ar-s4`). With foam in its tanks, or a running nitrogen inerting system, no tank blows, so that cause is gone (Framework 0.977.0, [GP14 and GP15](aircraft-protection.md#what-gp-s2-built)) | The aircraft batch's "crash site only if the aircraft can no longer fly" (owner, 17 Nov 2026); Vehicle Framework's `AerialVehicleInFlight.TakeDamage` and `InitiateCrashEvent` |

### The airframes, other factions and the house rules

| Row | What | Notes |
| --- | --- | --- |
| UA19 | **A small drone and its ground control station** [O: later]: a generic name, paid art, its own radar size (UA27), launched and recovered at the station; a relay drone after it | `modern-military-vehicles.md`'s scout drone and control van (MV7); real proportions there: orders small, pictures large, line of sight about 100 nautical miles **[S: [USAF Air Combat Command, 1996, hosted by FAS](https://irp.fas.org/doddir/usaf/conops_uav/part06.htm)]** |
| UA20 | **Other factions**: their crewless scouts over our colony; their aircraft that turn away or fly low when heard (RD16's other half); VehicleRaid's fliers seen through `OnMapFlight` | `RaidVehicles.MayBring`, `PhobosRaidVehicle.FitForRaids`; VehicleRaid's planned VR6 (overheard raid chatter) is a direction-finding target |
| UA21 | **Cost**: see [below](#its-cost-the-radios-performance-rule) | |
| UA22 | **What outside notices**: see [the four questions](#the-four-questions) | |
| UA37 | **House rules** | See below |
| UA38 | **Odyssey's gravships as carriers**: a gravship launches and recovers drones; never in orbit maps | Needs a read of Odyssey's gravship landing and launch code first |

#### UA37 house rules

- **Upgrade pictures**: the data-link antenna, the satellite dome or flat antenna, the heat camera turret and the parachute pack are
  drawn on each airframe once fitted, or the row waits for its picture (the shared rule, `designs.md`). Gear inside a case (the flight
  computer, a modem) needs none.
- **Costs** in intermediate parts, with research nodes after "vehicle autonomy" (`PhobosResearch_VehicleAutonomy`).
- **Saved data and removal**: the mission comp saves its plan, state and loiter clock; removing the mod mid-mission leaves the aircraft
  as Vehicle Framework left it, landed or in flight with its old state. The first slice says how, in its as-built notes.
- **Which aircraft fly which missions**: on-map missions on our own flight only (the Osprey, and the Mosquito, Cherokee and Louie behind
  their setting); world-map missions for every aircraft with the kit. The first slice lists them by name.
- **The VTOL Supplemental Framework's takeover** (the new-mods review, NF1 to NF3) swaps Transport Helicopters' searchlight and nose optics
  for its own: check whose searchlight an autonomous Chinook uses before UA8 counts on ours.
- **Buttons stay in view, greyed with their reason** (the shared rule); one letter an event.

## The four questions

- **What it lets the player do**: keep a watch over home at night without a crew aloft; find lost colonists, crash sites and beacons
  by radio; learn the world map by radar and direction finding; carry radio cover to crewless trucks far from home; fly where no
  colonist should go, and bring the aircraft back when it fails.
- **What it stops them doing**: flying a crewless aircraft beyond its link, its fuel or its bingo; hands-on flying with no picture, or
  over a link too slow or too far for precise control; firing guns without an operator and a picture, unless they choose to.
- **How it changes the way they play**: masts, relays, satellites and HF become the roads aircraft fly on; the data link's band and
  speed become a choice; a jammer or a solar flare is a threat to every crewless aircraft at once; turnarounds, wear and recovery
  become routine work.
- **What outside notices**: enemy sites that hear our radars and links and send flights to look (UA26); factions whose raids are seen
  early; enemies who race to strip a downed aircraft (UA34); the colony through letters on launch, lost link, bingo, down and found;
  the radio net, whose channels the links take; and, as an idea for the owner [A], neutral towns that dislike being flown over and
  watched.

## Risks, and their settings

Grades are the agent's proposal until the owner confirms them (the shared rule); a setting's default follows its grade. The soft
landings (UA32, UA39, UA40) and recovery (UA34) mean an aircraft brought down is usually damaged and recoverable, with warning, which
is why scouting is graded moderate here [A].

| Behaviour | What the player can lose | Grade [A] | Its setting [A] |
| --- | --- | --- | --- |
| Crewless aircraft fly missions (guard, search and rescue, escort and relay) | An aircraft forced down or stranded; usually recoverable; warned by letters | Moderate | "Crewless aircraft fly missions", on |
| Crewless aircraft scout hostile ground | An aircraft shot down over enemy ground; recoverable if the soft landings work, a race with the enemy | Moderate | "Crewless aircraft scout hostile ground", on |
| Guns fire on their own | Rounds fired with nobody watching, a fight started early, a shot through friends | High | "Crewless aircraft guns fire on their own", off [O] |
| Enemies strip or capture a downed aircraft | Its cargo, parts, or the aircraft itself | Moderate | "Enemies go after downed aircraft", on |
| Disable before destroy | Nothing: it lowers losses; it changes how other mods' aircraft crash | Low | "Aircraft are forced down before they are destroyed", on |
| Signal delay | Hands-on precision over long links (physics) | None | No setting: physics (`dataSpeed` stays the only physics setting; confirmed by card, 14 Dec 2026) |

## Other factions

Other factions' aircraft join no radio net of ours and cost nothing here. Their crewless scouts (UA20) fly a lighter model: a world-map
flight with a radar picture that reveals our colony to their faction, which our radars see and our jammers can blind. A captured
crewless aircraft works for us once our kit and link reach it.

## Its cost (the radio's performance rule)

- **On the world map**: a mission steps on the existing 250-tick hook for the player's flights (`WorldObjectComp_PhobosFlightSystems`);
  threat and warning on its 60-tick look. One link evaluation a mission a step; sensors asked only when the mission needs them.
- **On a map**: `CompPhobosFlight`'s 60-tick step; the carried picture's 30-tick throttle; the ledger's existing pass.
- **Delay (UA24)**: one sum more per link evaluation, from figures the evaluation already has.
- **Many aircraft**: a cap on missions at once [A], and a recording with `perf.py` before and after each step, on the owner's colony,
  asking first.

## Where the code goes [A]

- **D'thorga Framework's vehicle part**: the mission comp and its planner (`src/PhobosFramework.Vehicles/Flight/Missions/`), the pure
  rules (`Rules/AutonomousFlightRule.cs`, `Rules/MissionRule.cs`, `Rules/BingoRule.cs`) with tests beside `RoundRuleTests`, the soft
  landings, recovery, the seam's interface (`IAircraftSenses`) and its null form.
- **The Radio Framework's Vehicle Framework tie-in** (`src/PhobosRadio.Vehicles`): the seam's registration, the aircraft data-link
  fittings' ledger use, HF orders, the beacons; `src/PhobosRadio/Physics/LinkDelay.cs` for delay, in the one link-budget service.
- **D'thorga Vehicles**: the fittings' nodes and their pictures on our airframes; tie-in folders for other authors' aircraft.

## The steps [A]

| When | Step | Rows | Mod | Needs |
| --- | --- | --- | --- | --- |
| Right away | 1. The seam, the bingo rule, launching unattended | UA1, UA7, UA5 | Framework, Radio | Nothing |
| Right away | 2. The control link and lost link (EW9) | UA4, UA28 | Framework, Radio | 1 |
| Right away | 3. Tracks, radar over a map, outages | UA2, UA3, UA33 | Radio, Framework | 1 |
| A few days | 4. Escort and relay | UA16, UA23 | Framework, Radio | 2 |
| A few days | 5. Sensors and light | UA8, UA9, UA10, UA11, UA12, UA27 | Framework, Radio, Vehicles | 1, 3 |
| A few days | 6. Scout the world map, routes round threats, being found | UA15, UA6, UA26 | Framework, Radio | 2, 5 |
| A few days | 7. Guard the home sky; turnaround; navigation aids | UA13, UA30, UA31, UA35 | Framework, Radio | 3, 5 |
| A few days | 8. Delay and jamming | UA24, UA25 | Radio | 2 |
| Several days | 9. Coming down whole | UA32, UA40, UA39, UA34 | Framework, Vehicles | 2 |
| Several days | 10. Search and rescue | UA14 | Framework, Radio | 5, 9 |
| Several days | 11. Hands-on from a station; the operator; weapons | UA17, UA36, UA18 | Framework, Radio | 2, 8 |
| Several days | 12. The mechanitor tier | UA29 | Framework | 2 |
| Several days | 13. The drone and its station (paid art) | UA19 | Vehicles, Framework | 2, 9 |
| Several days | 14. Other factions; Odyssey carriers | UA20, UA38 | Framework, Radio | 5, 13 |
| Every step | House rules, cost, what outside notices | UA37, UA21, UA22 | all | |

**Test rows** come with each step, short, as the owner likes them. **Settings** come with the step that brings their behaviour, and are
reported to the owner when added.

## Still open

- **The risk grades and defaults** above are the agent's [A] for the owner to confirm (the owner asked for soft landings instead of
  answering scouting's grade).
- **The delay curve** (UA24): proposed, with its sources, in [signal delay](../radio/signal-delay.md#how-the-delay-is-felt-the-curve); the owner chose its feel by card on 14 Dec 2026: mostly slower, a little less accurate, and no setting.
- **The control frame's size** (64 bytes [A]) and the data link's faster modes on aircraft.
- **A cap on missions at once** [A].
- **Whether the whole world scale is revisited** in its own record; until then, the squeeze stands [O].
- **Sources owed**: IAMSAR search patterns, whole-aircraft parachutes, parachute-and-airbag drone recovery, launch-and-recovery practice
  over satellites, delay in remote control.

## What the other sessions said (8 Dec 2026)

- **phobos-rimworld-b9** (VehicleRaid): enemy fliers are on maps; ask `OnMapFlight`; use `PhobosRaidVehicle.FitForRaids` and
  `RaidVehicles.MayBring`; next, VR6 (raid chatter overheard and jammed), VR7, VR8; open risk, test row 2098.
- **phobos-rimworld-55** (marine radar, RMV5): reuse `CarriedRadarExtension.seesVessels` and `RadarContactKind.Vessel` for sea search
  from the air; read contacts with `CarriedRadarPictures.Look`.
- **phobos-rimworld-a9** (jammers, slice 20): "being jammed" is `JammedCalls.Jammed`, `NoiseService.JammingDbm`, `JamFields.Covering`
  and `BurnThroughRule`; `Jammers.RadarSeesThroughTiles` hides our aircraft near home; bearings come from `EmitterList.On(map)`.
- **phobos-rimworld-14 and -85**: no aircraft work; `OnMapFlight` is the one reader; `HoverPilots.cs` for the hover pilots.

## Who chose what

- **Owner (8 Dec 2026)**: autonomous aircraft using the radio, radar, direction finding and searchlights; all the radio's realism;
  every row built over time.
- **Owner (8 Dec 2026), by card**: the four roles; both tiers; the trucks' weapons rule; kit first, drones later; either band; delay as
  physics dictates; HF orders only, with HF gear; the squeeze kept; automatic flares when crewless; loiter per mission, one hour by
  default; Shooting and Intellectual; all four soft landings, for crewed and crewless aircraft.
- **Agent (8 Dec 2026), for the owner to revise**: the row list and its order; the risk grades and settings; the seam's shape; the
  three control bands' reading of the margins; "high-priority" traffic for HF; the delay curve and frame size; light aircraft only for
  the mechanitor tier; tiredness; friends-only transponder; missions avoiding heavy rain; the drone's own radar size; the mission cap;
  where the code goes.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X17: an operator's console at a desk on the data network, the control link still taking its station's channel.

**Linked from [attack runs and sorties](../archive/aircraft-attack-runs.md)** (23 Dec 2026): AR36 and AR37: UA40 (disable before destroy) and UA32 (the controlled forced landing) are built over an open map by slice `ar-s4` (Framework 0.923.0), for crewed aircraft too. **Linked from [the F-35B](vehicle-f35b.md)** (23 Dec 2026, design only): UA13 and UA16 are her first air to air jobs (JA1, JA4); UA14 fetches her pilot (JK13); UA8's heat camera is her camera (JS9: built 28 Dec 2026 as a sensor any Def or fitting may list, `SensorKind.Camera`, Framework 0.940.0; UA8's own turret, its picture for the station and the computer's hand on it are not); UA19's wingmen are row JT27.

**Linked from [Altered Carbon tie-ins](../other-mods/altered-carbon-tie-ins.md#cross-links)** (27 Dec 2026, design only): SV12, SV39 and SV43: a cast body's choice when its link drops follows the remote vehicle's; the stack beacon uses this record's beacon; a mind fitted as the pilot. [The beacon's plan](../other-mods/altered-carbon-plans.md#the-stack-beacon-sv-s6) (28 Dec 2026): one distress beacon for every design, SV110. **Whichever slice comes first builds it.**

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (28 Dec 2026):** rows UA1 to UA40 designed; built: UA32 and UA40 over an open map (Framework 0.923.0, by [`ar-s4`](../archive/aircraft-attack-runs.md#what-ar-s4-built-and-how-it-differs-from-the-design)), UA7 (one bingo-fuel rule, `BingoRule`, Framework 0.539.0), UA1 (the sensor seam, `IAircraftSenses`, Framework 0.540.0 and Radio 0.329.0: radar contacts, direction finding, jamming; the warning receiver is still read through `WarningReceiver` directly) and UA5 (a crewless round refuses a leg through known fire before it leaves, `ThreatPolicyRule`, Framework 0.540.0; since 0.542.0 the risk taken is two settings, the owner's answer of 8 Dec 2026: a most-risk choice, 5% [A], and "ignore air defences", off [O]; "avoid" waits for UA6), and UA4's first slice (Framework 0.545.0, Radio 0.333.0: a crewless round keeps its leg while `FlightRadio.Of` carries orders; lost, the trucks' delay, then a hold where it is for the loiter setting, 1 h [O], cut by the hold's own bingo, then home with the round stopped [A]; the link back while it loiters resumes the leg. **As built [A]**: the link rides the aircraft's existing radios (the aviation radio on military UHF, the dual-band on VHF), no new fitting and so no new picture, and the ledger's `VehicleControl` channel is not asked yet: the owner chose to keep it on the radios it has, with no drawn data-link fitting (question card, 8 Dec 2026). No climb to a safe height (world-map flights hold one cruising height). The picture link (`VehiclePicture`) waits for a use), and UA3 (Framework 0.547.0, Radio 0.334.0: a carried radar sees over the local map by its own sum and sector; built-in radars carry figures, `AvionicsFit.radarSet`, the weather radar's for the C-17, C-27J and Prowler [A], where the record proposed the nose radar's: all three are weather or navigation sets), UA2 (Radio 0.337.0: a carried picture's speed, heading and lost contacts by the colony's rule, `RadarMotion`, shared with `RadarTracks.MotionOf`; a lost contact stays where last seen for `RadarTracks.TrailTicks` and does not coast on [A]; not yet passed through `SensedContact`: it waits for its first reader, UA16 or UA6), UA33 (Radio 0.366.0, which ends step 3: a nuclear pulse
trips the colony's aircraft in flight, overhead a struck map or within a large burst's knocked-out reach, at a running vehicle's odds
falling with distance [A]; a tripped vehicle's voice radios, radar picture and direction finding are off wherever it is, so a crewless
one's link is lost and UA4's procedure flies it; back within a day crewless, within the hour with a crew able to work a radio [A]; the
flight controls are not tripped [A], so it never falls out of the sky; the game's EMP and the pulse now reach a dual-band-only vehicle.
**The flare needed nothing**: the radio's own flare (the owner's card of 28 Nov 2026) blacks out only sunlit HF sky paths, so only an
HF-only link drops); and step 4: UA23 (Radio 0.368.0: what the row asks already stood, relay chains of at most three relays,
`maxRelayHops`, the flying relay and satellites in a flight's way home; what was missing was the crewless case, now as a crewless convoy's:
with nobody flying it, Morse and digital on HF, which carry an order whole, come before speech too faint for one. HF stays for orders only by
physics: an HF set with no automatic link needs someone aboard. Never hands-on or pictures over HF: nothing sends either yet, a rule for
UA17) and UA16 (Framework 0.567.0: an **Escort** order on an aircraft in flight, a hold whose centre follows a convoy or another aircraft
of the colony's once it moves 1.5 tiles [A], so the flying relay (EW7) carries the trucks' orders from over them with no new radio code; it
ends home when the charge leaves the world map, or on the hold's bingo; it warns, once each, of hostile or unidentified aircraft, missiles
and moving convoys its own radar sees within 4 tiles of the charge [A], through the sensor seam, UA1's first reader for contacts; an
escort with no radar, or with it off, warns of nothing, unless another aircraft tells it by data link what it sees (F-35B JS14, Framework 0.941.0: `SensedContact.By`). A player's order, like a hold, so a crewless escort's link is not judged under it,
as UA4 leaves a player's hold alone. UA2's motion still waits for a reader: the warning needs no heading. Other factions do not escort.
The relays it leans on: [radio advice and relays](../radio/radio-advice-and-relays.md#relays)); and from step 5, UA10 (Framework 0.569.0, Vehicles
0.149.0: a load marked `followsTerrain`, the Osprey's terrain radar, now a switch off by default [A], flies each leg at
`CruiseRule.TerrainFollowingMetres`, 60 m [A], over its highest ground, `CruiseLimit.Low`, under the 100 m clutter line; the speed and fuel
follow from the height as any leg's, so a propeller or jet pays and a rotor gains. Read at each leg, so a switch in flight holds from the
next. **Found while building it**: enemy air defences took a leg's height, which is over the sea, as height over the ground; every radar now
reads `AirCombat.MetresOverGround`. Night and weather at full speed still wait for their own rule. The radar still emits, for UA9 and UA26);
UA9 (Framework 0.570.0, Radio 0.371.0: `EmissionControl`, a Go quiet switch on any vehicle of the player's that carries a radar, saved per
vehicle; quiet, `CarriedRadars.Transmitting` is false, the one place the hearing sites, the scope, the emitter list and `RadarSeesAt` ask,
so the aircraft is neither heard nor sees by radar; direction finding and the warning receiver listen on. A crewless aircraft goes quiet by
itself when its warning receiver hears a hostile radar track or lock on [A], unless the player switched it back on, which then holds. **Links
are not quieted**: the control and picture links are no emitters yet, so "orders only on call" waits for UA26, which makes them so. A quiet
scouting mission is the player's switch thrown before it leaves; no mission order of its own [A]); UA27's second half and UA11's first
(Radio 0.372.0: a carried radar on a map takes `RadarJamming.ThroughMetres`, the radar stations' burn-through sum with its own power and
gain as resistance, as a cap on every reach, and its scope says so; and over the world map it takes `BackboneWeather.Falling` for the tile
beneath, the links' made-up rain from the place's yearly rainfall, where before it had none. **Not built, candidly**: UA27's drone radar
sizes wait for a drone of ours (UA19, later): any Def can already set `radarSquareMetres`, so nothing is missing for it but the drone.
UA11's "missions avoid heavy rain" waits for a rule in which rain harms or slows an aircraft; with none, avoiding it would only lengthen
the flight. Jamming over the world map, away from any map, is not modelled for a carried radar.) **UA12 already stood**: every aircraft's
transponder comes answering friends only, crewless or not (`Transponder`, FDP14), and only the player's own switch changes it. **UA8's picture is picked** (the owner, 13 Dec 2026: try 2 of the paid request `assets/phobos-framework/requests/heat-camera-paid.json`),
shipped as `HeatCamera.png` among the fitting overlays (Framework 0.633.1); the turret itself is still to build. Step 6 (the owner's yes of 10 Dec
2026 to the order UA6, UA26, UA15 and the agent's leans): UA6 (Framework 0.572.0: `ThreatRoutes`, the dispatches' own `Skies.Round`, now
with a filter so a player's aircraft weighs only known sites that are no friend's; the margin kept is each site's own missile reach, nothing
added [O]; the turn is `SkyWay.ViaTile`, flown as a two-tile flight. A crewless round chooses by `ThreatPolicyRule.Choose`: round where one
is found, its fuel allows (the straight burn made longer by the detour's share, with the rounds' margin) and it is within the risk, even when
straight would be allowed [O]; else straight within the risk; else it waits. In flight, a crewless aircraft turns when its warning receiver
first hears a site track it, toward its next place, keeping the rest of its path; a hold is left alone. A crewed aircraft's box before a
one-leg launch offers Go round as a third button. Not planned again further than one turn, and never round sites the colony does not know); UA26 (Radio 0.374.0: a crewless aircraft in flight
whose link carries orders is heard by `CarriedRadarHearing`'s own sum, the radar sites' listening reach, horizon and high ground [O: no new
figure], with its own message, the same warning and the same sortie; Go quiet makes it only listen, keeping the link [A], and a pulse-tripped
set is silent. Under the existing setting "Other factions hear our carried radars", its description widened. Not yet heard: a crewless
convoy's link on the ground, and links heard by an enemy's direction finding on a map rather than its sites); UA15 (Framework 0.573.0: a
Scout round order on an aircraft in flight, a hold whose ring is `HoldStation.ScoutRings` = 2 tiles out [A], laid in compass order round the
centre, the way home counted from the ring's far side. A crewless scout goes quiet as it is sent [O: quiet from take-off], unless the player
had kept its radar on; a crewed one keeps its radar as it was. It searches with what already stood: a direction-finding set fixes a site from
two places on the ring (`DirectionFinding`, `skies.Learn`), the warning receiver tells a bearing, and with its radar switched back on the
sea search and the picture home work as before (`CarriedSentPicture`, `seesVessels`). On turning home it says how many sites the colony came
to know while it searched, by it or anyone [A: a count of known sites, not a tally of its own fixes]. Not built: a fix that waits for the
link home before the colony knows it, and a scout ordered from the ground before take-off; it is ordered in flight, as a hold is).
**Step 6 is done.**
**Every row is to be built** over time, one slice at a
time (the owner, 8 Dec 2026). Today a crewless aircraft can only fly a round between places
([autonomous vehicles, crewless rounds](../archive/autonomous-vehicles.md#crewless-rounds-framework-03100), Framework 0.310.0).

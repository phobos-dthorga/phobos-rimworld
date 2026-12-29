# Radio links

**Status (8 Dec 2026):** living; written from the code at D'thorga Radio Framework 0.326.0 and D'thorga Framework 0.538.0. Built:
link budgets in dBm, the noise floor, modes, data speeds, the channel ledger, bands, radios, repeaters, satellites and jamming on
links. Planned rows are marked Planned in each table, with their record and row. Passed in game rows: see the test list.

This page says how a radio link is weighed now, so that a session working on anything that talks by radio (vehicles, aircraft,
mail, repeaters, jammers) reads one page instead of the forty-odd radio records. **Change this page in the same commit as any change to
the physics it describes.** Why it is this way is in the [decision log](../decisions/radio-links.md). Radar, direction finding and
the other sensors are on [radar and sensors](radar-and-sensors.md).

## Read this first (gotchas)

- **Two world scales.** VHF, UHF and microwave links count **1 km a world tile** (`RadioRulesDef.metresPerWorldTile`, a gameplay
  choice). HF, every radar, the warning receiver, descents and every distance a player reads count **30 km a tile**
  (`hfMetresPerWorldTile`, `radarMetresPerWorldTile`, `WorldScaleRule.KilometresPerTile`). Heights are always real metres. So an
  aircraft at 3,000 m has a radio horizon of about 240 km: about 240 tiles for its VHF/UHF radios, about 8 tiles for its radar. This
  is deliberate; the reasons are in the [decision log](../decisions/radio-links.md).
- **One service weighs every link**: `LinkBudgetService` (`src/PhobosRadio/Services/LinkBudgetService.cs`). A display choice changes
  only what the UI shows. A new use of the radio is a new ledger kind with its own mode, never a second system of frequencies.
- **The aircraft data links have their own sum** (`DataLinkRule` in the Framework, F-35B JS14, Radio 0.570.0), from the same free space, noise and horizon. They carry a
  radar's picture, so they count the radars' **30 km a tile**. No ledger channel, no repeater, no mode: see
  [radar and sensors](radar-and-sensors.md). An aircraft told to be quiet (JS18, Radio 0.571.0) keeps its narrow link, only listens on the wide one, and sends no plots
  home by its other radios.
- **The worse direction decides** (`LinkBudget`). A link is two-way.
- **Margin, not range, is the answer.** Margin = received power − noise floor − the mode's required signal-to-noise. 0 dB is
  marginal, 6 dB workable, 15 dB clean (`marginalDb`, `workableDb`, `cleanDb` in Rules.xml).
- **Jamming is noise.** It is power-summed into the floor, so it cuts every margin decibel for decibel once it dominates.
- **The picture is derived from control** on the same path (`OtherMode`): picture margin = control margin − about 15 dB. Pictures
  always fail before control does.
- **Signal delay is not modelled yet.** Planned as UA24 in [autonomous aircraft](../aircraft/autonomous-aircraft.md).
- **The only setting that touches physics is `dataSpeed`** (Shannon, steps or fixed). Every other figure is in the rules Defs.

## What it does

A player meets these sums as: whether a call gets through, how clean it sounds, how fast data and pictures move, how many radios a
station serves at once, whether a vehicle or aircraft can be driven or flown from a console, and when jamming cuts them off. The link
sheet (opened from a radio) shows the sum for one hop: the ground between, the deciding edge, the horizon and the margin.

## How it works

```mermaid
flowchart LR
  A[Transmitter: watts, gain, cable] --> P[Path loss: free space or plane earth, terrain edge, horizon]
  P --> R[Receiver: gain, cable]
  R --> M{Margin = received - floor - need}
  N[Noise floor: thermal + machine noise + jamming] --> M
  M -->|>= 6 dB| T[In touch: the ledger may serve it]
  M -->|0 to 6 dB| W[Marginal: voice garbled, data slow]
  M -->|< 0 dB| X[No link]
  T --> L[Channel ledger: channels per use, order, pre-emption]
  L --> D[Data speed: Shannon, steps or fixed]
```

### The sum

| Piece | Formula or figure | Where | Status |
| --- | --- | --- | --- |
| Free-space loss | 20 log d(km) + 20 log f(MHz) + 32.45 | `src/PhobosFramework.World/Rules/PathLossRule.cs` | Built |
| Plane-earth loss | 40 log d − 20 log h1·h2 (the worse of the two is used) | `src/PhobosRadio/Physics/Propagation.cs` | Built |
| Radio horizon | 4.12 (√h1 + √h2) km, heights in metres (4/3-Earth) | `PathLossRule`, `Propagation.RadioHorizonMetres` | Built |
| Past the horizon | +200 dB (`overHorizonLossDb`): no VHF/UHF link closes | `LinkBudgetService.EvaluateTiles` | Built |
| Hills between | Single knife-edge, ITU-R P.526 (`TerrainRule.LossDb`), ground from `WorldTerrain.Between` | `LinkBudgetService` | Built |
| Walls and roofs (on a map) | `ObstructionService.Walk` | `LinkBudgetService.Evaluate` | Built |
| Thermal noise | −174 dBm + 10 log B + noise figure | `src/PhobosRadio/Physics/NoiseFloor.cs` (`ThermalDbm`) | Built |
| Machine noise | Quoted in 12.5 kHz, scaled by bandwidth, power-summed | `NoiseFloor.TotalDbm`, [machine noise](../archive/radio-machine-noise.md) | Built |
| A running petrol engine | −80 dBm at 1 m (12.5 kHz, 146 MHz), clicks; not to its own cell | `Services/CarriedNoises.cs`, `src/PhobosRadio.Vehicles/IgnitionNoise.cs` | Built |
| The HF sky's noise | VOACAP's for the tile, season and hour, power-summed with thunderstorm static: −65.7 dBm at 50 km on 10 MHz, −37 dB a decade, −20 log d, gone by 290 km | `HfService.NoiseDbm`, `Physics/StormStaticRule.cs`, `Services/HfStorms.cs` ([its design](../archive/radio-machine-noise.md#thunderstorms-on-hf)) | Built |
| Jamming | Power-summed into the floor | `NoiseFloor.WithJammingDbm` | Built |
| Received power | Ptx + Gtx − Ltx − path − obstruction + Grx − Lrx | `src/PhobosRadio/Physics/LinkSheet.cs` (`LinkMath`) | Built |
| Cable | Loss scales with √f; cables 8, 4.8, 2.65, 1.45 dB per 100 m | `Physics/Coax.cs`, `Feedline.xml` | Built |
| "In touch" for data | Margin ≥ `workableDb` (6 dB) | `SpeechLines.LeastDb` | Built |
| Signal delay | Distance ÷ speed of light per hop, plus the time to send a frame at the mode's speed (frame bits ÷ bit/s), per hop | none | Planned: UA24 |

Entry points: `Evaluate` (two radios on one map, every shared band tried, best margin kept); `EvaluateWorld` → `EvaluateTiles` (two
world tiles); `EvaluateWorld(RelayNode, RelayNode)` (satellites); `EvaluateOverhead`, `EvaluateCrosslink`, `EvaluateBounce` and
`EvaluateHfWorld` (HF by ground wave or skywave through `HfService`, with atmospheric noise). `WorldLinkPath` is the link sheet's
view of one hop and is built only while a sheet is open.

Worked figures (arithmetic from the Defs, NF 8 dB): control data's floor is about −125 dBm, so margin 0 is at about −119 dBm and "in
touch" at about −113 dBm. A full-width picture's floor is about −119 dBm; its margin 0 is at about −104 dBm.

### Modes

From `mods/PhobosRadioFramework/Common/Defs/Radio/Modes.xml`. Required signal-to-noise figures carry their sources in the file;
modem shortfalls, steps and fixed speeds are authored.

| Mode | Width | Needs | Speeds (steps; fixed; top) | Status |
| --- | --- | --- | --- | --- |
| VoiceFM | 12.5 kHz | 12 dB | voice | Built |
| VoiceAM | 6 kHz | 10 dB | voice | Built |
| VoiceSSB | 2.4 kHz | 10 dB | voice | Built |
| CW | 500 Hz | 3 dB | Morse | Built |
| ControlData | 12.5 kHz | 6 dB | 1,200 bit/s only (Bell 202 packet tones; shortfall 17.6 dB) | Built |
| DataNarrow | 12.5 kHz | 0 dB | 2.4k at 0 dB to 38.4k at 24 dB; fixed 9,600; top 48k | Built |
| DataWide | 100 kHz | 0 dB | 16k at 0 dB to 256k at 24 dB; fixed 64k; top 400k | Built |
| DataHf | 2.4 kHz | −5 dB | 300 at −5 dB to 5,900 at 20 dB; fixed 600; 3 dB fading; 120 kB per message; HF only | Built |
| RadarPicture | 2.4 kHz | 10 dB | 1.2k to 9.6k (shortfall 20 dB) | Built |
| PictureVideo | 50 kHz | 15 dB | a moving picture, about 158 kbit/s whole (Shannon at 9 dB, arithmetic) | Built |
| DigitalWeak | 2.5 kHz | −21 dB | about 6 bit/s | Built |
| Ais | 25 kHz | 10 dB [A] | a ship's name, port and course, heard one way (LR53, `ShipAis.xml`) | Built |

Microwave (`mods/PhobosRadioFramework/Backbone/Defs/Microwave.xml`): 6, 10 and 24 GHz beams (10, 28 and 56 MHz channels; modems to 60,
168 and 336 Mbit/s) and 4.7 GHz troposcatter (6 Mbit/s). Radio units 0.1 W. Microwave bands are never jammed. Built.

### Data speed

`src/PhobosRadio/Physics/DataSpeed.cs`: `LimitBps` is Shannon, B log2(1 + SNR). `Bps` follows the player's `dataSpeed` choice:
Shannon less the modem's shortfall (capped at its top), its steps, or its fixed speed. `AcknowledgedBps` needs the return direction
too. `DataRoom` / `DataRoomRule`: data gets only the channels calls leave free, or the pauses between calls. Worked times
(arithmetic): a 200 kB radar picture (`radarPictureKilobytes`) takes about 1,333 s at 1.2 kbit/s, 167 s at 9.6 kbit/s and 25 s at
64 kbit/s; a 30 kB SSTV picture (`sstvKilobytes`) about 25 s at 9.6 kbit/s.

### Pictures

`src/PhobosRadio/Physics/OtherMode.cs` derives the picture's margin from the control margin with no second walk: picture = control −
10 log(50k / 12.5k) − (15 − 6) ≈ control − 15.02 dB (an approximation: the whole floor is taken to rise with bandwidth).
`Physics/PictureRule.cs`: `Served` gives the whole picture at picture margin ≥ 0; where speeds follow the signal it goes coarse down to
`pictureLeastShare` 0.4; `Aim` worsens a gun's aim to `pictureWorstAim` 0.5 at the least share; `pictureShortfallDb` 6. Worked
(arithmetic): the picture disappears below a control margin of about 7.5 dB and is whole from about 15 dB. `ServedNarrow` gives at
most half a picture through a repeater short of channels; `PictureWayRule.Best` finds a picture's way home.

### The channel ledger

`src/PhobosRadio/Physics/Channels.cs`: channels per use = ⌈mode width ÷ channel width⌉; radios per use = ⌊1 ÷ duty⌋. `Allocate`
serves lower order first; a kind that pre-empts puts off the weakest radio of the last-served kind. Channels are 25 kHz on VHF/UHF
(`channelWidthHz`) and 3 kHz on HF. `vehiclesPerOperator` 2; one operator a station. Station channels: base station 1, radio terminal
4, repeater site 4; a second repeater radio at a mast goes through a 3 dB combiner.

| Kind (`ChannelKinds.xml`) | Mode | Order | Pre-empts | Channels a use | Radios a use | Status |
| --- | --- | --- | --- | --- | --- | --- |
| VehicleControl | ControlData | 50 | yes | 1 | 2 | Built |
| VehiclePicture | PictureVideo | 60 | no | 2 | 1 | Built |
| UrgentVoice | VoiceFM | 80 | yes | 1 | 5 | Built |
| GuardVoice | VoiceFM | 90 | yes | 1 | 5 | Built |
| RoadPicture | PictureVideo | 95 | no | 2 | 1 | Built |
| LocalVoice | VoiceFM | 100 | no | 1 | 5 | Built |
| Data | DataNarrow | 200 | never served by the ledger | — | — | Built |

### Who sends what: the traffic ledger

Built (Radio 0.608.0, [its record](../signals-and-defence/signals-intelligence-slices.md#the-traffic-ledger-slice-si-s1-29-dec-2026)). `src/PhobosRadio/Traffic/`: other sides' orders, flights, caravans and ships write an **entry** as they happen
(`TrafficLedger.Write`); trade is read from the deals of world industry (`TrafficDeals`). **`TrafficLedger.Between(from, to)` answers what was on the air**, each message with its band, place, power
and protection; an ear then weighs it by `LinkBudgetService` like any other link. Kinds, protection and figures are Defs (`Traffic.xml`). A net keeps a day band and a night band for a quadrum
(`TrafficNets`), picked by `LinkBudgetService.UsualMarginDb`: the ordinary sum under a usual sky, with no storm, flare or jammer. Near ends use VHF or UHF.

### What the colony hears of it: intercept files

Built (Radio 0.609.0, [its record](../signals-and-defence/signals-intelligence-slices.md#intercept-files-slice-si-s2-30-dec-2026)). Every 250 ticks (offset 53) `Ears.Look` weighs each call against every ear: a home's station while somebody listens, near bands only; an
intercept desk while somebody sits at it, shortwave only; a listening post; a vehicle with a direction-finding set or listening gear (`VehicleEars`). A satellite files its own as its log comes down. The sum is
`LinkBudgetService.EvaluateOnBand`, the one-way link on the very band the call went on. `Intercepts` keeps one log a net, day and home: 40 calls, 100 logs, 60 days. A net has a name after five calls or one
read. Camps and raiders on the road talk too (`TrafficLive`), worked out and never saved.

**What is made of it** (Radio 0.610.0, [its record](../signals-and-defence/signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026)). `NetReadings` counts each net's calls against the hours somebody listened where it can be heard, and `NetReadingRule` says busy,
quiet, silent or new when luck alone would hardly give it. One report a day; a net that carries orders at once. The desk's watch (`ListeningDesks`, `ListeningJobs`) goes through the shortwave bands, keeps to
one, or follows a net. `TrafficNets.Forecast` says when a net can be heard, by the same sums. Numbers stations (`NumbersStations`) read out lists on shortwave, more in war and before an attack.

**Where they send from** (Radio 0.611.0, [its record](../signals-and-defence/signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)). Each ear that takes one writes its bearing beside the call, and a satellite its rough place. `PlacingRule` fits them on the
globe, and `StationPlaces` keeps the answer for each net until the next call. It names a side's town in the orders letter, and finds parties and ships on the move. `ReconFollowUps` sends a satellite there, if let.

### Bands

From `Bands.xml`. VHF 144–148 MHz; UHF 430–450; air band 117.975–137 and military UHF 225–399.975 (both through the aviation
upgrade); marine 156–162.025; HF 160, 80, 40, 30, 20, 17, 15, 12 and 10 m (25 kHz channels on VHF/UHF, 3 kHz on HF). Built.

**Marine MF** (Radio 0.457.0, [LR51](../world/living-region.md#lr51-marine-mf-as-built-radio-04570)): NAVTEX on 518 kHz and the 2 MHz marine
band on 2182 kHz, both on the HF path. **A band marked `upgradeHearsOnly` is heard, never sent, by a station that gains it by an upgrade**
(the MF receiver, which hears by a ferrite rod in its case, so its bands join the station's built-in antenna, `CompRadio.BuiltInBands`):
`RadioEndpoint.SendsOn` sends nothing there, so a two-way call on it fails by its reverse direction. Only a set with the band in its own
Def sends on it (the coast station, 1 kW, its aerial counted 30 m high). **2182 kHz's sky wave is VOACAP's; 518 kHz's is ITU-R P.1147's**,
worked out per path (`Physics/MfSkyWave.cs`), as VOACAP's is wrong below 2 MHz; 518 kHz takes only its noise from VOACAP, and stays out of
the HF forecast. The ground-wave tables reach 2,000 km for both. Built.

**VLF** (Radio 0.496.0, [submarine signals](../boats-and-submarines/submarine-signals.md#slice-1-and-2-as-built-radio-04960), VL1 to VL10): 3 to 30 kHz, path
`Vlf`, **one way and in no radio's band list**: a VLF station is its own comp (`CompVlfStation`), heard by a receiver (the `vlfReceiver`
upgrade figure on a station; a carried `VlfReceiverExtension` thing in a caravan), so the line-of-sight and HF paths never see it, and
`BandDef.Talked` keeps it out of every jammer's and noise list. **The sum is `LinkBudgetService.Vlf`** (`LinkBudgetService.Vlf.cs`,
`Physics/VlfRule.cs`): power through a ring round the planet as wide as the duct is high (1/sin(d/R), on the world's own radius at 30 km a
tile), 2.5 dB per 1,000 km, against the sky's noise by ITU-R P.372's formula with an authored Fa of 150 dB; field strengths, so the
receiving aerial cancels. **Depth below the sea** is `Physics/SignalDepthRule.cs`: free to the crossover, then sea water's loss a metre.
Modes VLF Morse (18 words a minute), FSK and MSK (modems, held to the station's aerial width, under the one data-speed setting). Each
station's reach a mode is worked once a world and kept, by the figures it sends with. **The great station** (Radio 0.497.0,
[as built](../boats-and-submarines/submarine-signals.md#slice-3-as-built-radio-04970), VL8, VL11, VL12) has two arrays, each radiating half: the Framework's
`IcingRule` ices them from the map's weather, one is heated clear at a time, and with one out of use the station sends at half power and
its reach is worked again. A station's filler choice changes only its draw. VLF stays on the air in the game's flare. Built.

### Radios

| Radio | Bands | Mode | Power | NF | Antenna | Status |
| --- | --- | --- | --- | --- | --- | --- |
| Vehicle control radio (remote control kit) | VHF | ControlData | 25 W | 8 dB | 0 dBi, 3 m | Built |
| Aviation radio | Air band, military UHF | AM | 10 W | 8 dB | 0 dBi (2 dBi skyward); asks no channel | Built |
| Dual-band | VHF, UHF | FM | 25 W | 8 dB | 3 m | Built |
| Marine | Marine | FM | 25 W | | | Built |
| HF rack, mobile, compact | HF | SSB | 100 W | 12, 10, 8 dB | | Built |
| Base station; terminal | | | 25 W; 10 W | 6; 2 dB | | Built |
| Repeater mast; repeater site | | | 25 W at 10 m; 50 W at 20 m | | | Built |
| Hand-held | | | 5 W | | | Built |
| Crewless aircraft control link | Military UHF (aviation radio), VHF (dual-band) | as the voice way home | | | | Built, first slice (UA4, Radio 0.333.0): `FlightRadio.Of`'s way home; asks no ledger channel yet |
| Narrow data link (F-35B JS14) | 15 GHz, one beam | its own sum | 2 W | 5 dB | 18 dBi, −10 dBi to the side | Built (Radio 0.570.0); on no aircraft of ours yet |
| Wide data link (F-35B JS14) | 1,060 MHz | its own sum, 100 kbit/s | 200 W | 6 dB | 3 dBi every way | Built (Radio 0.570.0); on no aircraft of ours yet |

Fittings: `mods/PhobosRadioFramework/Common/Defs/Radio/Fittings.xml` and the Vehicle Framework folder's Defs. The repeater kit adds
a duplexer and repeaters only while its vehicle stands still on the world map.

### Repeaters and the flying repeater

`RelayNodes.BestChain` (`src/PhobosRadio/Services/RelayNodes.cs`) and `Physics/RelayRule.cs`: a chain is as good as its worst hop; at
most three hops; ties broken by repeater class within `relayClassTieDb` 3; a place is leased for `relayLeaseTicks` 2,500. The flying
repeater (`src/PhobosRadio.Vehicles/AircraftRelay.cs`, `AircraftRelaySource`, EW7): a player's aircraft in flight with the repeater kit
repeaters through its dual-band radio, else its aviation radio, from cruise height (`FlightRadio.PlaceOf`). Built. More on repeaters:
[radio advice and repeaters](../radio/radio-advice-and-relays.md#relays).

### Satellites

| Piece | Figure | Where | Status |
| --- | --- | --- | --- |
| Geometry | Slant range, elevation, footprint; the ground turns under the orbit | `SpaceSightRule`, `SatelliteOrbitRule`, `SkyPass.cs`, in D'thorga Framework's satellite kit (`src/PhobosFramework/Space/Rules/`) | Built |
| Lap | 360 minutes by default (setting `satelliteLapMinutes`, presets) | `RadioMod` | Built |
| Low orbit | 400 km (`orbitHeightMetres`), mask 5° (`orbitMinElevationDegrees`) | Rules.xml | Built |
| A pass | At most about 31 min at the default lap (arithmetic, 15.4° footprint) | `SkyPass` | Built |
| Doppler | `DopplerRule` at 7.67 km/s, loss capped at 10 dB; the tracking upgrade removes it | | Built |
| Ionosphere | Lowest usable frequency follows the sky (OH4) | | Built |
| Crosslinks | The line must clear 100 km grazing height | `SatelliteOrbitRule.CrosslinkMetres` | Built |
| Low FM satellite | 5 W, 2 dBi, 1 conversation | `Satellites.xml` | Built |
| Linear | 8 conversations | `Satellites.xml` | Built |
| Geostationary (35,786 km) | UHF + military UHF, 50 W, 13 dBi, 4 conversations | `Satellites.xml` | Built |
| Big dish | 50 W, 30 dBi, 12 conversations | `Satellites.xml` | Built |
| Satellite dome on a vehicle | 9 dBi circular, NF 3, vehicles of 2,000 kg or more; flat antenna (SG12) for smaller | `PhobosRadio.Vehicles/SatelliteDome.cs` | Built |
| Satellite planner | SPL1 to SPL13 | [satellite planner](../archive/satellite-planner.md) | Built |
| Deploying satellites from orbit; space telescope | OH7, OH8 | [radio from orbit](../archive/radio-from-orbit.md) | Planned |
| Recon satellites: pictures as files, a live view | RS1 to RS24 | [recon satellites](../space/recon-satellites.md) | Built, but for the live view |
| The orbit core as a Framework kit for modders | SK1 to SK14 | [the satellite kit](../archive/satellite-kit.md) | Built |
| Delay over a satellite | about 0.24 s one way through a geostationary repeater (up and down, 35,786 km at least each way), about 0.5 s there and back (arithmetic) | none | Planned: UA24 |

### Jamming on links

| Piece | Figure or rule | Where | Status |
| --- | --- | --- | --- |
| Jammer at the antenna | P + 10 log(min(B, span) ÷ span) − free-space loss at the band's centre | `src/PhobosRadio/Physics/Jamming.cs` (`AtAntennaDbm`) | Built |
| At the receiver | + antenna gain − cable | `Jamming.AtInputDbm` | Built |
| On a map | Every jammer summed (slices, beams, the gap) | `NoiseService.JammingDbm` | Built |
| Between tiles | Map jammers plus jammers flying overhead (EW3) | `WorldEndJammingDbm` | Built |
| Calls off a map | VHF control data, reply at −90 dBm, NF 8 (EW18) | `JammedCalls.Jammed` (`Services/RadioJamming.cs`) | Built |
| Named as the cause | When jamming raises the floor by more than 6 dB (`jammingRaisesFloorDb`) | `LinkEvaluation.JammingLimits` | Built |
| Which bands a jammer covers | Bands, then slices of a band | `RadioJamming.BandsIn`, `SlicesIn` (JAM3) | Built |
| Aimed array, radar horns, over-printing, protected gap, amplifier | JAM6, JAM7, JAM10, JAM5, JAM11 | [radio jammers](../archive/radio-jammers.md) | Built (Radio 0.325.0) |
| Aircraft jamming fields | `JamFieldRule.Share`, `Blinds`, `RadarReach` (√share) | `src/PhobosFramework.Vehicles/` | Built |
| Raiders' nets jammed | A raid's net works its home town's bands; our aircraft overhead drowning every band hold it 3 h, our map's jammers drowning all where it comes in leave VehicleRaid vehicles 1 h behind, a band covered counts as drowned [simplification] (NR1 to NR3, NR5) | `Services/RaidNets.cs`, [NPC radios](../signals-and-defence/npc-radios.md) | Built (Radio 0.335.0) |
| Drones lose their link under jamming | EW22, RD23 | [electronic warfare](../signals-and-defence/electronic-warfare.md), [radar and air defence](../signals-and-defence/radar-and-air-defence.md) | Planned: UA25 |
| Frequency hopping; directional antennas against jamming | EW23, EW24 | [electronic warfare](../signals-and-defence/electronic-warfare.md) | Planned, later |

Jammer powers: heavy barrage 2,000 W and light 400 W (about 227.5 MHz wide); heavy band jammer 1,000 W and light 150 W (up to three
whole bands); aircraft pod 150 W (30–512 MHz, never HF); Prowler pods 1,000 W (64–150 and 270–500 MHz); ICAP III communications
jammer 300 W (30–500 MHz, unverified); busbar mast 400 W radiated. **Pictures drop about 15 dB before control under the same
jamming**, because both see the same density and the picture needs more.

## Code

| File | What it holds |
| --- | --- |
| `src/PhobosRadio/Services/LinkBudgetService.cs` | Every link's sum, on a map and between tiles |
| `src/PhobosRadio/Physics/` | `NoiseFloor`, `LinkSheet` (`LinkMath`, `LinkBudget`, `MarginBands`), `OtherMode`, `DataSpeed`, `Channels`, `PictureRule`, `RelayRule`, `Jamming`, `Coax`, `Amplifier`, `SkyPass`, `Propagation` |
| `src/PhobosRadio/Traffic/`, `Physics/TrafficRule.cs`, `InterceptRule.cs`, `NetReadingRule.cs`, `PlacingRule.cs` | The traffic ledger: what other sides sent, on which net and band; and what the colony's ears made of it |
| `src/PhobosFramework.World/Rules/PathLossRule.cs` | Free space and the horizon, shared with the Framework |
| `src/PhobosRadio/Services/RelayNodes.cs` | Repeater chains |
| `src/PhobosRadio/Services/RadioJamming.cs`, `NoiseService.cs`, `Jammers.cs` | Jamming |
| `src/PhobosRadio.Vehicles/FlightRadio.cs`, `AircraftRelay.cs`, `VehicleRadios.cs`, `SatelliteDome.cs` | Radios on vehicles and aircraft |
| `src/PhobosRadio.Vehicles/AirSpotting.cs`, `Rules/AirSpotRule.cs` | An aircraft marks a target for the guns its radio reaches (Radio 0.601.0) |
| `src/PhobosRadio/Services/ArtilleryMarks.cs` | Where an artillery mod's tie-in offers its guns; Combat Extended's does (`src/PhobosRadio.CombatExtended`) |

## Defs and XML

`RadioRulesDef` (`src/PhobosRadio/Defs/RadioDefs.cs`; values in `Common/Defs/Radio/Rules.xml`), `ModeDef` (`Modes.xml`),
`ChannelKindDef` (`ChannelKinds.xml`), `BandDef` (`Bands.xml`), radio fittings (`Fittings.xml`), satellites (`Satellites.xml`),
microwave (`Backbone/Defs/Microwave.xml`).

## Settings

`dataSpeed` (the only physics setting), `satelliteLapMinutes`, and the jamming settings in [radio jammers](../archive/radio-jammers.md). The full
list is in the settings reference (`python scripts/mod-settings.py`).

## Saved data and removal

The sums are worked out when asked and never saved. Satellite passes for a day are kept in `SkyTrack`; repeater leases expire. The traffic
ledger is saved: one list, `PhobosTraffic_Entries`, at most 200 entries a faction and 60 days (`python scripts/query-save.py lists traffic`).

## Tie-ins

Vehicle Framework (`src/PhobosRadio.Vehicles`), D'thorga Framework (shared rules in `src/PhobosFramework/Rules`), and the jammers
and fields on aircraft (`src/PhobosFramework.Vehicles`). **Combat Extended**: an aircraft marks for its mortars only over a link: a
station on their map, a hand-held there, or the way between tiles to a station there
([PV5](../other-mods/potemkinvillager-updates-2026-12-29.md#pv5-as-a-behaviour-marking-for-artillery-from-the-air)). A spotter on the ground
is Combat Extended's own, and asks no link (RT4 of [radio ties](../radio/radio-ties-with-other-mods.md)).

## Performance

The radio's rule is performance first (`src/PhobosRadio/AGENTS.md`): nothing runs every tick for a whole map; a sum runs when asked
or on its own cadence (jamming fields and emitters every 60 ticks a map; flying repeaters and carried radios on the 250-tick world hook).
Most rows still owe a `perf.py` recording.

## Limits and known gaps

- **No one service answers "from this tile to that one, by which way, at what speed"**: reach is spread over `HomeReach`,
  `RelayNodes.BestChain`, `DataWays`, `Backbone`, `SatelliteReach` and `HfReach`. Planned as the way-finder, RMD16 to RMD20 of
  [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md), which adds no link sum of its own; voice at a networked desk (RMD4) and
  pocket devices (RMD22, RMD27) are Planned there too, each a use of the ledger and modes above.
- No signal delay (UA24).
- Two world scales: see the gotcha and the decision log.
- Microwave is never jammed.
- **The traffic ledger records what other sides send, not what the colony sends** (our own calls wait for `si-s11`). Trade can be read back only to the start of this quadrum.

## Tests

Rule tests in `tests/PhobosRadio.Physics.Tests` and `tests/PhobosFramework.Rules.Tests`; in-game rows in
[the test pass](../in-game-test-pass.md).

## Sources

The sums are ours, built on these; each Def figure names its own source in the file, or says it is authored.

- International Telecommunication Union, [Recommendation ITU-R P.526-16, "Propagation by diffraction" (11/2025)](https://www.itu.int/dms_pubrec/itu-r/rec/p/R-REC-P.526-16-202511-I!!PDF-E.pdf)
  (primary): the single knife-edge over hills.
- C. E. Shannon, ["A Mathematical Theory of Communication" (1948)](https://people.math.harvard.edu/~ctm/home/text/others/shannon/entropy/entropy.pdf)
  (primary, hosted by Harvard's mathematics department): the data-speed limit.
- The free-space loss, plane-earth loss, 4/3-Earth horizon and thermal noise (−174 dBm/Hz) are textbook forms; the radio's records
  name the texts used ([radio framework design](../radio/radio-framework-design.md), [world coverage](../archive/radio-world-coverage.md)).
- Every "arithmetic" figure on this page is ours, from the Defs.

## Why it is this way

[Decision log](../decisions/radio-links.md); [radio framework design](../radio/radio-framework-design.md); [data links](../archive/radio-data-links.md);
[world coverage](../archive/radio-world-coverage.md); [HF](../archive/radio-hf.md); [orbit and satellites](../archive/radio-orbit-and-satellites.md);
[electronic warfare](../signals-and-defence/electronic-warfare.md); [radio jammers](../archive/radio-jammers.md).

**Records kept in place:** every `radio-*.md` record in `docs/development/`, [electronic warfare](../signals-and-defence/electronic-warfare.md),
[radio jammers](../archive/radio-jammers.md), [satellite planner](../archive/satellite-planner.md) and [autonomous aircraft](../aircraft/autonomous-aircraft.md).

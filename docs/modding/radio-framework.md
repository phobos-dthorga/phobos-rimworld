# D'thorga Radio Framework for modders

**How your own mod can add a radio, a band, an antenna or a noisy machine to D'thorga Radio Framework, with no C#.** Players start at
[the mod's README](../../mods/PhobosRadioFramework/README.md) and [the player guide](../player-guide/radio.md). The design, its
phases and its physics are in [the radio framework design](../development/radio/radio-framework-design.md).

## Defs to extend

Everything is a Def. **"The rules Def" below is the one `Phobos.Radio.RadioRulesDef`**: the tuning values, including coverage's limits.

### Bands, modes and modems

- `Phobos.Radio.BandDef` and `Phobos.Radio.ModeDef`: bands and modes.
  - A band's `shortLabel` (`20 m`) is used where its full label does not fit.
  - A band may name an `upgradeFigure`: a station or antenna then has the band only while one of its fitted upgrades sets that figure to 1 (the aviation bands, given by the aviation transceiver and aviation antennas upgrades). A radio's built-in antenna works only its own Def's bands.
  - Aircraft carry the `PhobosRadio_FittingAviation` radio, and every powered vehicle shows a `PhobosVehicleSystem_Comms` system (with Vehicle Framework).
- **A mode that carries data** has a `modem`: `shortfallDb` (how far it falls short of Shannon's limit), `topBitsPerSecond`, `fixedBitsPerSecond` and `steps` (each a `snrDb` and its `bitsPerSecond`), one set of figures for each way the player may choose to work speeds out.
  - With an `upgradeFigure` in it, an upgrade that sets that figure to 1 gives the modem to a station.
  - **A figure above Shannon's limit for the mode's `bandwidthHz` is a config error.**
  - `basicModem` on a voice mode is the modem every radio talking in it has.
- **A mode for HF mail** is a mode whose `modem` also has `hfOnly`, `fadingDb` (taken off every signal) and `largestKilobytes`. The radio uses `PhobosRadio_DataHf`; a station has it by the upgrade figure `hfModem`, and a town's radio by listing the mode in its `modems`.
- **The radar data link's modem** is the mode `radarPictureMode` names in the rules Def (`PhobosRadio_RadarPicture`). **Keep it as narrow as a voice channel**: relays pass it as speech.
  - `radarPictureKilobytes` is a whole picture's size, and `radarPictureSlowestTicks` how often the plots alone come where no picture fits.
  - `pictureShortfallDb`, `pictureLeastShare` and `pictureWorstAim` say how a remote gun's picture goes coarse.
- **Voice by the words that get through**: while the player has links run as clear as the signal is, `Phobos.Radio.Services.SpeechLines` decides what a voice line does to a request, a price, a chat and advice, from `Phobos.Radio.Physics.SpeechRule`.
  - A mode is speech when it has no `modem` and is not `keyed`.
  - The rules Def's `requestKeyWords`, `requestTimesSaid`, `urgentKeyWords` and `requestTalkTicks` are authored; `adviceShareSolid`, `radioTraderGoodwillClean` and the rest are what the clearest line gives.
  - A call option of your own (`RadioCallDialog.Register`) asks `RadioDiplomacy.Misheard(link)` and `SpeechLines.Goodwill(link, clean, console)`.
  - **Faint lines count everywhere**: `SpeechLines.LeastDb(mode, rules)` is the least a link has to spare to be in touch, 0 dB for speech while words are counted and `workableDb` for everything else, and `LinkEvaluation.InTouch` asks it.
  - Ask `LinkEvaluation.Workable`, or a convoy's `ConvoyReach.CarriesOrders`, for what must be heard whole.

### Radios, channels and fittings

- `Phobos.Radio.CompProperties_Radio`, on any apparel or building:
  - `modems` are data modems built in, and `relayOnly` marks one that passes calls on and has none.
  - `channelKind` names its kind, local voice when empty.
  - A station's `channels` is how many 25 kHz channels it brings to the ledger (`RadioRulesDef.channelWidthHz`). A mode takes as many as its `bandwidthHz` needs, and radios share one by turns as its `dutyCycle` allows.
- `Phobos.Radio.ChannelKindDef`: a kind of channel use, with a `label`, a `mode`, an `order` (lower is served first when channels are short) and `preempts` (when every station it reaches is full, it takes channels from the kinds served after it that do not pre-empt, the weakest first and no more than it needs). Kinds fill blocks of channels of their own. **Add one for a new use of the radio rather than a second system of frequencies.**
  - Ours: `PhobosRadio_KindVehicleControl` (pre-empts), `PhobosRadio_KindVehiclePicture` and `PhobosRadio_KindLocalVoice`.
  - Its colour on a station's Net tab is the mod extension `Phobos.Radio.ChannelKindLook`, a `color`; pale blue without one.
  - `PhobosRadio_KindRoadPicture` (order 95) is a road camera's picture while somebody watches it: `PictureHolds` names its station to the net, and `RelayNodes.HoldPicture` holds its channels at relays.
  - `PhobosRadio_KindData` only names and colours the channels data holds. The ledger never serves it, because data has what the calls leave (`Phobos.Radio.Services.DataChannels`: `Now` gives the room, `Note` says what was used).
- `Phobos.Radio.RadioFittingDef`: a radio fitted to something that wears none, its `radio` the comp's figures as on any radio. Ours: `PhobosRadio_FittingVehicleControl`. With Vehicle Framework, a vehicle def names one with the tie-in's `Phobos.Radio.Vehicles.VehicleRadioFitting` extension (`fitting`, and `upgradeNode`, the key of the node that fits it; empty for always fitted), and every vehicle of it is built with that radio.
- `Phobos.Radio.Services.CarriedRadios`: the net counts a radio comp on any spawned pawn of the colony that is not a person. Register an `ICarriedRadioRule` to say what yours does: `Off`, `StandingBy` (links shown, no channel asked) or `InUse`; with no rule answering it is in use.

### Antennas, amplifiers, coax and noise

- `Phobos.Radio.CompProperties_Antenna` plus `Phobos.Radio.CompProperties_FeedlinePort`, on an antenna building.
- `Phobos.Radio.CompProperties_Amplifier` (`gainDb`, `ratedOutputWatts`, `lossDb`, and `fullWasteWatts` for one that heats) plus `CompProperties_FeedlinePort` and a power comp, on an amplifier building: it counts for an antenna only when the cable path from the station passes through it.
- Three `DefModExtension`s:
  - `RadioObstructionExtension` (`lossDb` per crossing), on a stuff or building Def.
  - `RadioCoaxExtension` (`lossDbPer100m` at `referenceMHz`), on a coax Def listed in the `PhobosRadio_FeedlineNet` pipe net.
  - `RadioNoiseExtension` (`noiseDbmAt1m`, `radiusCells`, `noiseWhen` = PowerOn, Connected or Always, and `computerNoise`, true for a computer the setting *Radio terminals make radio noise* may silence), on a building Def.
- **What to give a `RadioNoiseExtension`**:
  - **Leave `radiusCells` out**: the noise is then counted to where it falls to a quiet receiver's own.
  - `noiseDbmAt1m` is the noise in **12.5 kHz**, one voice channel. Each mode hears it scaled to its own bandwidth (Morse 14 dB less, a picture 6 dB more).
  - Real equipment is limited to about -77 dBm (a home's) or -67 dBm (an industrial one's), so a level above those is a fault or a spark gap.
- **A machine with no tag** is judged by `PhobosRadio_MachineNoise` (`RadioMachineNoiseDef`, `Common/Defs/Radio/MachineNoise.xml`). Patch a rule into its `function` list, where the first match decides, or your Architect tab into `groups`.
  - A rule names a `comp`, a `thingClass` or `things` (defNames; one from a mod that is not loaded is no error).
  - It takes a `kind` (`Quiet` for a machine that makes none, as our antennas are), a `why`, `mostWatts` (holds only up to that power) and `rest`: `Mostly` (a door), `Unattended` (a bench with nobody at it) or `NoTarget` (a turret), when it counts a twentieth of its power.
- **A station's `whistleCutDb`** (`CompProperties_Radio`) is how much of computers' whistles its operator is spared; the radio terminal's is 15. An upgrade can set the same figure (the notch filter), `noiseBlankerDb` (clicks), `noiseCancellerDb` (the one loudest source at the station's antenna) and `chokeNoiseDb` (all the colony's noise, on HF, for a station with coax).
- `Common/Patches` shows how the vanilla materials and generators get theirs.

### Transmitters that get too hot

A big transmitter that sends at a lower power while it is too hot takes two comps and a system:

1. A machine comp (`Phobos.Framework.Machines.CompProperties_PhobosMachine`) with a system whose temperature is warmed by `Phobos.Radio.Input_SendingPower`, what it sends as a share of its full power.
2. In that system's hot stage, `Phobos.Radio.Effect_LowerSending`: `powerShare` (0.25) and `backBelow` (75), the temperature it must fall under before it sends at full power again.
3. `Phobos.Radio.CompProperties_SendingHeat`, after the machine comp.

**It works on an amplifier, a jammer, an ELF transmitter and a VLF station.** A comp of your own joins by implementing `Phobos.Radio.ISendingHeat` in C#. Our systems inherit from `PhobosRadio_SendingHeatBase` and set only `heatPerHour` and `coolingPerHour`; an upgrade can move either.

### Jammers

**Jammers join in C#, not XML**, through D'thorga Framework's one list of emitters:

1. Register a source once at start-up with `Phobos.Framework.Emitters.EmitterList.Register(Func<Map, IEnumerable<Emitter>>)`, or `EmitterList.RegisterWorld(Func<IEnumerable<Emitter>>)` for one in flight over the world map.
2. Make a jammer with `Emitter.Jammer(centre, jamRadius, faction, source, radioWatts, radioMHz)` or `Emitter.JammerOverhead(tile, radioWatts, radioMHz, heightMetres, source)`: where it stands, its radar reach in cells (0 for radios only), its faction, the thing it is, the watts it sends out from an omnidirectional antenna and the MHz ranges they cover (null for every band).

What to know:

- An `Emitter` also says what it does (`EmitterUse`: talks, radar, jams, listens), its antenna gain and whether it is on. **Only switched-on jammers are read as jamming**; direction-finding sets and anti-radar missiles read radars too.
- **A jammer registers once for everything**: the same list blinds radars and our vehicles' radar and warning receivers by its reach.
- The radio reads a map's list about once a second. It spreads a jammer's power evenly over the bands whose centres its ranges cover, and the noise falls off by free space with no radius.
- A source that throws is left out until the next start.
- The player can switch the radio side off with *Jamming reaches radios*.
- **A call sent off the map** can ask whether it is jammed: `Phobos.Radio.Services.JammedCalls.Jammed(map, cell, out jammingDbm)` says whether jamming at that cell drowns the far end's reply, by the rules Def's `callOutBand`, `callOutMode`, `callOutReplyDbm` and `callOutNoiseFigureDb`. One lookup in the net's last noise snapshot. The Dead Man's Switch's uplinks use it (`Mods/DeadMansSwitch`).

### Upgrades

**Upgrades** are D'thorga Framework's `Phobos.Framework.Upgrades.PhobosBuildingUpgradeDef` ([building
upgrades](../framework-modding.md#building-upgrades)): give the building `CompProperties_PhobosBuildingUpgrades` and set the
figures the radio reads. `Common/Defs/Radio/Upgrades.xml` has ours.

- **An upgrade's figure replaces the building's own and is not added to it**, so give `channels` the whole number.
- **The Upgrades window says what any antenna figure does by the sky** by itself.

| On | Figure | What it does |
| --- | --- | --- |
| An antenna | `heightMetres`, `gainDbi`, `antennaPreampDb` | The figures the radio reads. `gainDbi` replaces the gain |
| An antenna | `gainAddedDb` | Added to the gain on every band |
| An antenna | `uprightFeed` 1 | A flat wire can be fed as an upright, with a switch on it |
| An antenna | `reflectorWires` 1 | Lays wires beneath a flat wire, worth what the tile's ground makes them |
| An antenna with `CompProperties_Yagi` | `beamWidthDegrees`, `frontToBackDb`, `boomElements` | Its beam. The longer head's picture is on the comp (`longHeadTexPath`, `longHeadWidthCells`, `longPivot`), shown from five elements |
| An antenna with `Phobos.Radio.CompProperties_LinkBeam` | `linkBeamDbi` | The link beam. The comp has the beam's `halfPowerWidthDegrees` and `frontToBackDb`, and its sixteen pictures in `texFolder` (00 north, then round by east), `drawCells` across and `heightCells` up (`raisedHeightCells` once `heightMetres` is above the antenna's own) |
| A station | `noiseFigureReductionDb`, `channels` | The figures the radio reads |
| A station | `speechProcessorDb` | Taken off what the other end needs to follow this one's speech |
| A station | `diversityDb` | Taken off what this one needs, where the sky carries the signal and two of its antennas work the band |
| An amplifier or a station | `harmonicFilter` 1 | Keeps its signal out of televisions |
| A station | `standbySteadyWatts` | D'thorga Framework's: a source that never rests |

`uprightWire` on `CompProperties_Antenna` says it is an upright wire with a long wire across its top, so a taller mast makes it stronger.

**The far future's upgrades** are figures too:

- `arrayDbi` and `arrayNullDb`: a beam on every caller, and how far down noise and jammers go, on an antenna with ordinary VHF or UHF bands.
- `coldCoils` (1): on a shortened dipole. Give it `gainDbi` too.
- `preampCoolingDb`: taken off an antenna preamplifier's noise figure.
- `laserHead` (1): on a microwave dish. Its links go by light while the air lets it through ("A laser on a dish", below).
- `subpersonaOperator` (1): on a station. A subpersona keeps the radio watch when nobody does, and wakes somebody for what matters.
- **`extraWatts`**, on any of our stations, dishes or antennas: what it draws while fitted. An antenna's comes up the coax from its station.
- **A call of your own**: `RadioWatch.Hear(..., matters: true)` lets a subpersona wake somebody for it. `RadioWatch.Reaches(map, matters)` is for what no one calls in person.

### Antennas that look up, and satellites

- **An antenna that looks up** is a `CompProperties_Antenna` with `skyGainDbi`, its gain toward the sky with round (circular) waves. `gainDbi` is then what it hears along the ground, and `skyEdgeLossDb` how much less it hears at the horizon than overhead (0 for one that is turned to what it hears). **It needs open sky.**
  - A radio with an antenna of its own for the sky, as an aircraft's, takes `skyGainDbi` on `CompProperties_Radio`.
  - **`skyGainByBand`** beside `skyGainDbi` gives a band a gain of its own toward the sky, as `gainByBand` does along the ground: a dish gathers far more on 70 cm than on 2 m.
- **Hearing by height is on for every antenna**, because the mod has antennas that look up itself, unless the player's data speed is *One speed*. An upright antenna then follows ITU-R F.1336-5's pattern for its `gainDbi` (`Phobos.Radio.Physics.SkyAntennaRule`).
- `Phobos.Radio.CompProperties_SkyMount` beside the antenna turns and tilts it across the sky: `headTexPath` (a picture pointing up, turned about its middle), `headDrawSize`, `headOffset` and `degreesPerTick`. With a power comp, it needs power to hear the sky. `tickerType` Rare.
- **A head drawn as a solid thing**: `parts` in place of `headTexPath`, a list of discs and rods the game turns, tilts and lays over each other. A place is `(right, up, ahead)` of where the head turns, in cells. The satellite dish and the bounce array in `SkyGear.xml` are the examples.
  - A **Disc** has `at`, `width`, `texPath`, `backTexPath` (its picture from behind) and `frontOnly`.
  - A **Rod** has `from`, `to`, `width`, `texPath` (its top at `to`) and `shortest`, the least share of its length it is drawn at.
  - `followsBounces` points it at what the best bounce comes off.
- **Gear for the sky that is carried**:
  - `skyAtRest` beside `skyGainDbi` on a radio says that antenna is set up by hand: it counts in a caravan that has stopped, or for a wearer standing still in the open.
  - `Phobos.Radio.Services.SkyGearExtension` (`gainDbi`, `circular`, `noiseFigureDb`, and `edgeLossDb` for one that lies flat and is never turned: how much less it hears at the horizon than overhead) on an **item** makes it an antenna to point by hand, for a hand-held in the same inventory or caravan.
  - On a **vehicle fitting** that grants `RadioSatelliteDome` it makes the fitting a dome for the vehicle's dual-band radio. Give such a fitting a `Phobos.VehicleSystems.PhobosFittingPictureExtension` too, so it shows on the vehicle.
- **A satellite that carries mail**: its item's `Phobos.Radio.Services.PhobosSatellitePayload` names a `mailRadio` (a ThingDef with a radio and its `modems`) and `memoryMegabytes`; `relaysCalls` false makes it carry mail alone.
- **A satellite whose dish opens in orbit**: `dish` on `Phobos.Radio.Services.PhobosSatellitePayload`, with `stuckChance`, `opensDays` (a range) and the `transponder`, `mailRadio` and `channels` that work until it opens. **Such a satellite is also what makes a plain hand-held on its bands count at a camp.**
- **A satellite that maps the sky**: `telescope` on the same payload, with `dishMetres`, `systemNoiseK`, `shareSeen`, `hoursPerStrip`, `mostLooks` and `kilobytesPerStrip`. Its `mailRadio` and `memoryMegabytes` then serve its strips, and it carries no mail (`CarriesData` and not `CarriesMail`).
  - Looks by different telescopes add, each worth its time over its noise squared (`Phobos.Radio.Physics.SkySurveyRule`). **Half the noise is a quarter of the time**, and a quieter telescope finds clouds ours never does.
  - The names finders give are the `RulePackDef` `PhobosRadio_SkyNames` (roots `r_cloud` and `r_galaxy`, with the fact `[finder]`); points and bench time are `sky...` figures on the rules Def.
  - Dev actions: **Sky map: put a telescope in orbit**, **bring 10 strips home**, **work out every strip (selected colonist)**.
- **Every satellite**: a new satellite item **must be listed in the launch silo's `fuelFilter`**, which says what the silo can launch. C# that reads a satellite asks `WorldObject_PhobosSatellite.Transponder`, `MailRadio` and `RelayChannels`, never its payload's own.
- **A far ground station**: a world object that implements `Phobos.Radio.Services.IGroundSite` (an `IDishSite` that can hold one packed antenna with `skyGainDbi`, and says whether its satellite radio is fitted) and offers `GroundStations.ForCaravan`'s buttons hears mail satellites for any home its microwave links reach.
  - Its `Node()` is the place as a relay: calls through it to a satellite then go by the ground station's radio.
  - Any antenna of yours that looks up and can be packed will do.
- **Ships overhead**: the rules Def's `shipSet` is the radio every passing ship has, and `shipApproachMetresPerSecond`, `shipHeardLeastHours` and `shipHeardMostHours` say how early a station hears a trade ship coming. Any orbital `TraderKindDef` counts, and any `PassingShip` can be hailed.
  - **To add a subject children ask about**, patch its name into `shipTalkTopics` and add `q_<name>` and `a_<name>` lines to the rule pack `PhobosRadio_ShipTalk`.
  - Lines may use `[child]`, `[ship]`, `[crew]`, `[home]`, `[weather]`, `[land]`, and `[cargo]` behind `hasCargo==true`; `dark` and `space` are true or false.

### Radar and what flies

- **A radar's upgrades** are figures on any `PhobosBuildingUpgradeDef` for a building with our comps: `movingTargetFilter` (1), `jamSpreadDb` (how thin hopping spreads a jammer, in dB), `watchAlarm` (1, a console), `opticalTracker` and `phasedArray` (1, a fire-control radar), `readyRack` (1, a launcher) and `passiveRadar` (1, a station with a VHF antenna).
- **A radar of your own**: `towerAntennaOffset` on `CompProperties_Radar` is where its antenna turns once a tower lifts it.
  - A **fire-control radar** has `megahertz`, what it is heard on (0 for every band), and `cameraMetres`, `cameraTexPath`, `cameraDrawSize` and `cameraOffset`; the array's own picture is the upgrade's look.
  - A **launcher** has `rackOffsets`, `rackAngle`, `rackMissileDrawSize` and `rackMissilesAPlace`, where the missiles on its rack are drawn. `readyRack` doubles the `fuelCapacity` of that one launcher.
- **What a passive radar hears** is in the rules Def: `passiveRadarTownWatts`, `passiveRadarTownMastMetres`, `passiveRadarTownTiles`, `passiveRadarTownsMost` and `passiveRadarFarthestMetres`. `radarAlarmQuietTicks` is the least time between two bells.
- **What flies over the region** is a `Phobos.Radio.PhobosSkyTrafficDef`:
  - A `reason`: `Trade`, `Patrol`, `Doctor`, `Survey`, `Lost`; `Strike`, `Missile` and `Interceptor` only in an exchange between enemies, with a `commonality` of 0.
  - `regular` and `everyDays`, the tech levels that fly it, `metres`, `squareMetres`, `ticksPerTile`, `longestTiles`, `transponder`, `path` (`Level`, `Arc`, `Rise`), `radio` (a set like `PhobosRadio_PilotRadio`; none keeps silent), `unknown`, `craft` and the `heard` lines, with `{LISTENER}`, `{CRAFT}`, `{FACTION}`, `{FROM}` and `{TO}`.
  - `vehicles` names Vehicle Framework aircraft by defName: those the game has are named and seen as they are, the rest are passed over. **An aircraft of yours joins by a patch that adds it there.** From code, `SkyCrafts.Register` names them some other way.
- **A radar target of your own** (`IRadarTargetSource`) may say `Civil` (known at first sight), `Ordinary` (calls nobody and rings no bell), `Unknown` (its name until identified) and `At` (its exact place, which gives it a blip on the world map). What a home's radars saw is `RadarTracks.Of(map)`.

### Relays, data and cameras

- **Relays that send data on**: `Phobos.Radio.Services.DataWays.Between(home, far)` is the fastest way for data from a home to another home or a town, over the stations and the relays with a modem in `CompProperties_Radio.modems` (or a station's modem upgrade).
  - A relay from your own `IRelaySource` counts if its radio has one, is not `relayOnly`, and it is not a vehicle's or a satellite's.
  - A world object that implements `IDataRelaySite` can offer the **Fit data relay** button with `DataRelays.ForCaravan`; a relay post's Def names the radio it then has in `dataRadio`.
- **A road camera**: `Phobos.Radio.Physics.RoadView` paints what a camera on a road sees from a `RoadScene` (hills, ground, road, light, weather) into plain bytes, with nothing of the game in it.
  - Roads are read by the words in their Def's name: rail, asphalt, highway, glitter, concrete, stone; anything else is dirt.
  - `BackboneWeather.Falling` says what falls at a tile.
  - A relay of your own sends a convoy's picture on if it is an `IDataRelaySite`, and by microwave if it is an `IDishSite` too.
  - `PictureWayRule` finds the way through relays, and counts the channels each must have free.

### Mail

- **A kind of mail**, which goes by satellite or by data radio, is a `Phobos.Radio.SatelliteMailDef`: `requestKilobytes` and `replyKilobytes`, `answerHours`, `goodwillGain` or `goodwillCost`, `everyDays`, a picture (`iconPath` or `iconThing`), its `replies`, `repliesBySatellite` (lines that speak of one) and `books`, and a `workerClass` (a `Phobos.Radio.Services.SatelliteMailWorker`: `Refusal`, `Sent` and `Answered`). Shipped ones: `SatelliteMailLetter`, `SatelliteMailPicture` and `SatelliteMailBook`.
- **Something that can be asked of a town** is the same Def with `asked`: it stands under **Ask** instead of **Write**. Only the asking goes there, so **keep `requestKilobytes` small**.
  - `repeatDays` is how often it can be ordered to come by itself, only for one with no `goodwillCost`.
  - `perTown` counts `everyDays` for each town and not for its faction.
  - `leads` are the quests a lead is made from in a game without Odyssey (with it, the game's own quests that `givenBy` traders).
  - Shipped workers: `SatelliteMailPrices`, `SatelliteMailNews`, `SatelliteMailOpenings`, `SatelliteMailLead`.
  - If you have nothing to answer with, say so in the letter and call nothing back: the shipped lead returns the goodwill.
- **A kind of mail between the player's own homes** is the same Def with `betweenHomes`: by microwave where links join the homes, else by satellite.
  - `oneWay` means no answer comes back; `printCosts` is what printing it takes, any one of them; `sendingTakesIt` means the thing itself goes.
  - Its worker gives the things to choose from (`Choices`), makes what crosses (`Pack`), and acts when it is there (`Reached`, with `HomePrinting.Take` for a thing to print) or answered (`AnsweredHome`).
  - Shipped ones: `HomeDataLetter`, `HomeDataPicture`, `HomeDataBook`, `HomeDataLesson`, `HomeDataDrawings`.
- **A kind of mail sent from a window of its own** is the same Def with `fromItsOwnWindow`: the mail window does not offer it, and code sends it with `SatelliteMail.SendSized`, each piece of a size of its own. Its worker may act when an answer is home (`Answered` with the piece, the home and the town) and when a piece will not come back (`Lost`). Shipped one: `SatelliteMailJointResearch`.
- **What carries mail** is a `Phobos.Radio.MailRouteDef` with a `MailRouteWorker` (Radio 0.583.0; ours are in `MailRoutes.xml`). Every piece asks them in their `order`, and the first whose `Takes` says yes has it.
  - `way` is the word on its postmark. `direct` is for one that crosses in a single leg; `MailRule.AdvanceDirect` moves bits at a speed for you.
  - **Keep your `order` below 1000**: the satellite's is last, and takes whatever nothing else will.
- **What may go by mailbag** needs no code: an `asked` kind whose answer is too big for HF, or a `betweenHomes` and `oneWay` kind that is, is offered by mailbag where nothing on the air takes it. When the bag is opened, `Answered` is called for a town's and `Reached` for another home's.
- **What a kind of mail leaves in the inbox**: a worker posts with `Phobos.Framework.Mail.PhobosMail.Deliver` ([the colony's mail](../framework-modding.md#the-colonys-mail-framework-04390)), **never with a game letter**.
  - The piece has its `grade`, and its `marks`: the postmarks of the legs it has crossed, for the message's own.
  - `writes` on a `SatelliteMailDef` is a list of lines, one of which stands on the paper where what was sent has no words of its own (a picture, a book, a lesson).
  - The radio's ways (`PhobosRadio_BySatellite`, `_ByMicrowave`, `_ByDataRadio`, `_ByHF`, `_ByVoice`, `_ByHand`) are there for anyone's postmarks.
  - A mod that carries mail of its own over the radio's rules hears of each leg by `IMailPiece.Crossed`.
- **A letter that draws something on its paper**: let your kind's `PhobosMailWorker` implement `Phobos.Radio.UI.IMailDrawing`: `High` for a width, `Draw` in the paper's ink, and `Free`, called when the window shuts. `TownPrices.Sheets` has the last prices of each town for anyone who wants them.
- **A notice on the towns' boards** (Radio 0.590.0) is a `Phobos.Radio.BoardNoticeDef` in `Defs/Radio/Boards.xml`: its `section` (a `BoardSectionDef`), a `workerClass` that says who has one up and what is so, a rule pack of `words` from `r_notice`, its `topics` and `facts`, and how many days it hangs (`keepDays`). [An example with no code](mail-and-data.md#a-notice-on-the-towns-boards-radio-05900).
- **What a town's newspaper leads with and leaves out** (Radio 0.617.0) is a `Phobos.Radio.PhobosPaperSlantDef` in `Defs/Radio/TownPapers.xml`: the `memes` it goes by, its `order` among the slants (the first that fits is the town's), and the topics it `leads` with and `leavesOut`. **It never changes a fact.** What a paper says of each topic is a rule pack from `r_story`, named by the one `PhobosTownPaperRulesDef`; a happening of yours in a town (`PhobosTownEventDef`) is printed as the colony's good deed if it has a `paperLine`, with `{TOWN}` and `{COLONY}`.
- **A letter the world writes of its own accord** is a `Phobos.Radio.WorldLetterDef` in `Defs/Radio/WorldMail.xml`: who writes (`from`: Town, Met or Stranger), how likely (`weight`; 0 for one that only code sends) and how seldom (`everyDays`), a rule pack of `words` with `r_subject` and `r_letter`, its `topics` and `facts`, how long it waits for an answer (`answerDays`) and when something comes of it (`thenDays`), what it is worth (`goodwill`, `silver`, `returns`, `things`, `trueThings`, `leads`) and what is felt (`gladThought`, `sorryThought`). **A stranger's letter says where it is true** (`trueFrom`, since Radio 0.582.0): kinds of town, each with any of `leastSize`, `mostSize` (Village, Town, LargeTown, City), `times` (Good, NotHard, Hard), `withinTiles` of the home and the least `doctor` (Medical); it is true when it was handed in at one of them. `trueChance` is only for a letter that names none. **A letter nobody asked for draws on the home's share** (How busy the mail is): `WorldPost.Happened` waits for room by itself; code that sends its own asks `MailBudget.Room(home)` and sends with `MailBudget.Deliver(letter)`.
  - **New words for an old sort need no code**: add lines to its rule pack, or a Def with a shipped `workerClass` (`Phobos.Radio.Services.WorldLetterNews`, `WorldLetterRequest`, `WorldLetterSale` and the rest).
  - **One may wait for something to come true** (`waitsFor`, since Radio 0.588.0): it names a `Phobos.Radio.WorldFactDef`, and nothing is written until that is so. Then comes the letter in `thenWrites`, or its own words again, from `r_latersubject` and `r_later`. [An example with no code](mail-and-data.md#a-letter-that-waits-for-something-to-come-true-radio-05880).
  - A new sort is a `WorldLetterWorker`: `Begin` settles what it is about and tells its words, `Choices` gives the answers, `Answered`, `Due` and `Lapsed` what comes of it.
  - **A stranger's `r_letter` must not depend on whether it is true.**
  - The kind of message needs the worker `Phobos.Radio.UI.RadioMailWorld`.
  - Its tools are public, and [a whole example](mail-and-data.md#a-letter-the-world-writes-of-its-own-accord-radio-01960-its-tools-are-open-from-02270) stands in the guide to mail.
- **Sealed mail**: `Phobos.Radio.Services.CodeBooks.Between(a, b)` says whether two places share a code book, and `OnRoad` whether a caravan carries one. A message of your own that was sealed sets `PhobosMessage.isSealed`, and its paper has the red wax.
- **Places that hold mail**: a world object that implements `Phobos.Radio.Services.IMailboxSite` (a relay that says whether it has a mailbox) and offers `Mailboxes.ForCaravan`'s button can be chosen to hold the colony's mail.
  - The rules Def's `mailHolders`, `mailMostStops`, `mailHours`, `mailHolderGoodwill`, `mailDeskDb`, `mailDeskHours` and `mailboxCosts` are authored.
  - `Phobos.Radio.Physics.MailStepRule` finds the soonest way over any table of places, with nothing of the game in it.
- **A lamp for unread mail on a station of your own**: a mark of kind `MailLamp` in its `CompProperties_RadioMarks`, as the three stations in `Stations.xml` and `HF.xml` have. **The building must draw in real time** (`drawerType` `MapMeshAndRealTime`).
- **How much a recorded lesson teaches** is `BookOutcomeProperties_RecordedLesson` on `PhobosRadio_RecordedLesson`: `xpPerTick` and `studyHours`. The levels and hours of desk work are in `RadioRulesDef`: `lessonTeacherLevel`, `lessonRecordHours`, `drawingsMakerLevel`, `drawingsHours`, `dataPrintHours`.

### People away from home

- **Who is away from home**: set `Phobos.Radio.Services.LastHeard.Source` to an `IRoadSource` to say who they are. **There is one source, and the Vehicle Framework tie-in sets it** (`RoadSource`).
  - Each `RoadNow` has a `Key` that stays the same for the whole journey, the place, the people, the home its radio reaches and by which way, and `State`, which is only asked when somebody writes a report.
  - A sort of far place of your own is a function given to `FarPlaces.Register`: its lines, a mark of what is wrong (the same while the same is wrong), and the mast or post it is heard through (`FarPlaces.RelayBeside`).
- **How somebody writes home** is a `Phobos.Radio.LetterMannerDef`: `traits` it fits (none for anybody), a `commonality`, and `words`, a rule pack with their `greeting`, `mind` and `closing`.
  - The lines serve letters both ways, so they may ask only `kin` (`partner`, `family`, `friend` or `all`) and `low`, and use `[reader]` only where `kin!=all`.
  - Lines about the journey or home go in `PhobosRadio_OwnLetter`, whose facts and questions are listed at the top of `Road.xml`. **Say only what is so.**
  - [A manner can have code](mail-and-data.md#how-somebody-writes-manners-open-to-code-from-radio-02270), and so can a researcher's.
- **What another home counts** is `storesWatched` in the rules Def: a `thing`, the `least` a home would like to have, and `eachPerson` more a head. With neither, it is asked for only when it is running out. `storesFoodDays`, `overdue`, `trailPlaces`, the three `roadLetter` figures, `mailedAdviceDays` and `mailedAdviceShare` are beside it. All are authored.

### Towns

- **What a town has on the air**:
  - `SettlementRadios.EndOf(town)` is the town's own set, or null. `Talks`, `Hears`, `HasHf`, `SendsNearby` and `WorksSatellites` ask the rest.
  - **Ask `SettlementRadios.HasRadio(faction)` whether a faction can be talked to at all, and `KeepsRadio(faction)` whether its people on the road have sets**: a tribe with one town that was given a radio has the first and not the second.
  - A town's parts may be silent, so ask what it has when you need it (`EndOf`, `Talks`, `HasHf`), and **do not keep the answer for longer than an hour**.
- **A part of a town's radio** is a `Phobos.Radio.PhobosTownRadioPartDef`: `bands`, `modems`, `satellites` or `receiveOnly`, its `odds` (by tech level, a curve of people against the chance), `coastAdds`, `hillsAdds`, `lonelyAdds`, and `beliefs` (a meme and what it adds). **Give each band and modem to one part only.**
  - It has a `price` (with none, no town ever buys it), a `setLabel` and `sets`, the player's own things that bring it.
  - A `SettlementRadioKitDef` that names its `factions` is kept whole in every town, unless `<mixed>true</mixed>`; one by tech level is mixed, unless `<mixed>false</mixed>`.
- **What a town remembers**: a `Phobos.Radio.PhobosTownEventDef` adds a happening. None of these changes a town.
  - `time` is `Founding`, `FirstRadio`, `Since` or `HardYear`; `commonality` is how often it is chosen; `lines` are the ways to tell it, with `{TOWN}` and `{PERSON}`.
  - It is told only where it is true: `has` and `lacks` (towns' radio parts, with `<radio>true</radio>`), `minTechLevel`, `maxTechLevel`, `minPeople`, `maxPeople`, `temperature`, `needsCoast`, `needsHills`, `needsLonely`.
  - A `Since` with `cameOf` is what a `HardYear` did in one town.
  - **Add lines at the end and never move one**: a save keeps a line by its place.
  - **Never write a war, a death or anything with the player's colony**, and no "he" or "she" for `{PERSON}`.
  - The dev action **Towns: list their pasts** writes every town's to the log, with a star at what was told.
- **What happens to a town in play** is a `PhobosTownEventDef` with `<time>InPlay</time>`:
  - `breaks` (`None`, `One` or `All` of what it sends on), `mendFactor` (how long beside a fallen mast), `savings` (a range: a share of the next radio's price added, or below 0 the share of the savings lost) and `needsEnemy`.
  - Its `commonality` is its weight; at 0 it is never drawn, only noted by code.
  - Lines may use `{PART}` ("HF"), `{SET}` ("HF set") and `{TOWN}`, and `{PERSON}` only where it is about no one radio.
  - The figures are in `PhobosTownRadioRulesDef`.

### Joint research

- **How a town's researcher writes** is a `Phobos.Radio.JointMannerDef`: a `label`, a `commonality`, and `words`, a rule pack. The Def's summary in the source lists the round's facts (`[project]`, `[colonist]` and others) and what a line may ask about them (`trust==2`, `slow==true`).
  - **The parts it needs**: `opening`, `remark` and `closing`, with six openings and six closings for each trust; and `hello` (they write first), `quiet` (they ask whether anybody is there; it may use `[time]`) and `shut` (they close the file), three lines of each at least.
  - A line may ask, as `first==true`: `first` (they ask of their own accord), `favour` (thanks for that), `stood` and `ours` (figures that did not agree: let stand, or the colony's were right).
  - It may also ask `way==mail`, `way==voice` or `way==road` (how the round went), `elder==true`, and `hasVisitor==true` with the fact `[visitor]` (who sat with them).
  - **A line that speaks of satellites must ask `sky==true`** (it came by mail, and a satellite carried it), and one that speaks of a station or an operator `elder==false`.
  - **A line that speaks of notes or papers must ask `notes==true`**: a letter may bring no notes, only thanks.
  - `elder` keeps a manner to towns with no radio, whose researchers have no other.
  - **What a round is worth** and the rest of its figures are `jointWork`, `jointResearchGoodwillLeast`, `jointResearchGoodwill` and `jointBenchHoursADay` in `RadioRulesDef`.
  - By voice and by road they are `voiceMostWork` and `voicePointsPerHour` in `jointWork`, and `jointRoadTiles`, `jointElderMostTech` and `jointVisitorLearning`.
  - What a town does of its own accord is `disagreeChance`, `nextShare`, `favourHours`, `favourTrust`, `quietWarnDays`, `quietCloseDays`, `quietPatient` and `quietTrust` in `jointWork`, and `jointWritesDays`, `jointFavourGoodwill` and `jointQuietGoodwill`.
- **What a researcher says on the research net** is a manner's `netWords`, a rule pack with any of `goodEvening`, `hello`, `remark`, `wanted`, `answer` and `goodNight`. It may be left out: the lines anybody may say (`PhobosRadio_NetWords`) do by themselves.
  - The comment at the top of `JointNet.xml` lists the facts and questions.
  - When it is on and who is heard are `jointNetHour` (below nought for never), `jointNetEveryDays`, `jointNetTried`, `jointNetMostTowns`, `jointNetCallChance` and `jointNetLearning` in `RadioRulesDef`; what answering a call is worth is `nextShare` in `jointWork`.
- **A field of research** is a `Phobos.Radio.JointFieldDef`.
  - Its `tests` are what puts a project in it: each has any of `kinds` (`Plant`, `Food`, `Medicine`, `Drug`, `BodyPart`, `Surgery`, `Weapon`, `Turret`, `Apparel`, `Power`, `Bench`, `Floor`, `Vehicle`), `categories`, `designations` (architect tabs), `words` (the beginnings of words in a name) and a `weight`.
  - Everything a project unlocks goes by every field's tests and the highest sum wins. Only where nothing it unlocks says anything do the `words` look at the project's own name and its tab's.
  - **`projects`** pins research by name to a field, whatever it unlocks: every project of the game and its expansions is pinned, and **a mod may pin its own with a patch**.
  - A project that neither a pin nor its own unlocks place takes the field most of its neighbours in the tree are in, then its tab's where four in ten of that tab share one; the dev action marks each such project.
  - **To see where every project of your list went**, use the dev action **Joint research: log every project's field**.
  - `commonality`, `cold`, `hot`, `coast`, `hills`, `fertile` and `leastTech` say which towns are good at it; `figure` (`Curve`, `Bars`, `Scatter`), `measures` and `against` are for its papers' figures.
  - What a field adds is `fieldShare` and `interestShare` in `jointWork`.
  - **A project above every town in the world** may be shared with the towns of the most advanced factions there are, for `jointBeyondShare` of their share, in `RadioRulesDef`.
- **What a town asks for in return** is a `Phobos.Radio.JointAskDef` (`JointAsks.xml`). **A new kind of log needs no code.**
  - Its `workerClass` says what counts: `JointAskBench`, `JointAskWatch` (a log: each hour counts while a station works and any one of `things`, by defName, has power; with none listed, the station alone), `JointAskWeather`, `JointAskRadar`, `JointAskSoundings`, `JointAskPicture`, `JointAskSamples`, `JointAskCheck` (the work run again), `JointAskLesson` (something to be taught), or a `JointAskWorker` of your own. A worker's `Done` may say what came of it.
  - `fields` are those it suits, `leastHoursSaved` the least the notes must have saved for it to be asked, `patience` how many rounds still go while it waits, `kilobytes` its size on the way up, and `hours` the most a log is kept; samples use `worth`, `most` and `mostTiles`.
  - `needsRadio` keeps it to towns with a radio, and off a round that is read out.
  - `firstCommonality` is how often it is asked for when a town writes first, as `commonality` unless given.
  - **It needs four texts and two rule packs**: `words` (lines for `ask`, with `[asked]` and `[count]`) and `thanks` (lines for `thanks`, with `[gave]`, and `[helper]` and `[noted]` where a line asks for them).
  - Lines for `ask` that speak of a return, or of papers that came with the letter, must ask `first==false`, and some must be left that do not.
  - `metText` does not say how it goes to the town: the code adds that.
  - A manner's lines use `[asked]`, not `[hours]`.
  - A field's `samples` are the categories a town good at it asks for, and its `helperSkill` (`Medicine` or `Construction`) whose help by radio gets better; by how much is `helperLevels` and `helperMostLevels` in `jointWork`, and what saying no costs is `jointAskRefusedGoodwill` in `RadioRulesDef`.
- **A kind of joint paper** is a `Phobos.Radio.JointPaperKindDef` (Radio 0.583.0; ours are in `JointKinds.xml`). **One needs no code**: [an example](mail-and-data.md#a-joint-paper-of-your-own-radio-05830).
  - `writtenAt` is how far a project has come when it is written, as a part of it; `withLastWord` has it come with the town's last word instead. Each kind is written once a game for each project.
  - `words` is its rule pack, with `r_title` and `r_summary`; the comment at the top of `JointPapers.xml` lists the facts and questions. With none it shares ours, by its `stage`.
  - With a `workerClass` (a `JointPaperKindWorker`), `Due` says when it is written and `Tell` gives its words more to use. `JointPapers.Write` has one written at any time.
  - `leavesQuestion` has it ask a question that a place in this world could answer, and `thanksHelpers` has it name who helped (Radio 0.586.0). Its worker's `Prepare` gives a paper more before its words are written, and `Written` is told after.
  - Include the pack `PhobosRadio_JointPaperFigures` in your words to say what the figure shows with `[figure]`.
  - How near counts as together is `paperReachCells` in `RadioRulesDef`.
  - A paper's start and reading time, and a folder's room, are on the two things' book comps (`startPart`, `readHours`, `room`).
  - Every building of the game's bookcase class gets the **Papers** button by itself.
- **What a paper's figure is made from** is a `Phobos.Radio.JointFigureSourceDef` (Radio 0.586.0; ours are in `PaperFigures.xml`): the `fields` it serves, `measure` up the side, `against` along the foot, `counted` (what it is from; `{COUNT}` and `{HOME}` may stand in it), `figure` and `least`, the fewest measurements.
  - **A figure of people needs no code**: `Phobos.Radio.Services.FigureOfPeople` takes two numbers for each colonist, `up` and `along`. Each is a `record` (with `per`, `times` and `least`), a `skill`, a `stat`, their `age` or their `mood`.
  - A `JointFigureWorker` of your own returns the measurements. **Return only what the game really keeps.** What they show is worked out from them by a test against chance (`FigureFitRule`), and the paper's words follow it.
  - A paper keeps its figures as they were when it was written. A field with no source, or too little to show, has a sketch that says it is one.
- **A way a round goes to a town** is a `Phobos.Radio.JointWayDef` with a `JointWayWorker` (Radio 0.583.0): why it cannot go (`Refusal`), how it sets out (`SetOut`), how long it takes (`Hours`) and what is said of it.
  - `said` is what the letters ask with `way==`, so **give yours a word of its own and the manners lines for it**, or say one of ours (`mail`, `voice`, `road`) where it fits.
  - `byItself` lets rounds go by it unasked. Without it the way is the player's choice, in a menu beside the case for the road.
  - A way hands the round to one of ours (`JointJourneys.Pack`, `SetOutByVoice`) or keeps it: it sets `JointRoundStage.Going`, moves it on in `Hour`, and calls `JointJourneys.Arrived`.
- **Something a town gives back for a finished project** is a `Phobos.Radio.JointPaybackDef` with a `JointPaybackWorker` (Radio 0.583.0): `when` is `Finished` or `LastWord`, `Has` asks the town whether it has it, and `Give` gives it and returns what to say.
  - **Give only what the town really has**, and nothing for a letter being opened.

### Telescopes

- **A huge telescope** is any building with `Phobos.Radio.CompProperties_Telescope` and `tickerType` Rare: `figures` (`litMetres`, `reachDegrees`, `topMHz`, `shieldDb`, `radarWatts`, `stowsAtKmh`), `clearSquare`, `sweeps` (it turns low, so nothing tall may stand in that square) and `radarDraw`. What it hears follows from those figures (`Phobos.Radio.Physics.TelescopeRule`).
  - **Give it the place worker `Phobos.Radio.PlaceWorker_Telescope`.**
  - Beside it a `CompProperties_SkyMount` points where it listens, and `CompProperties_BowlReceiver` draws a receiver hung over a bowl.
  - With a `CompProperties_Antenna` it serves satellites too.
- **A valley of your own** is a `WorldObjectDef` on Vanilla Expanded Framework's `OutpostBase` with `Phobos.Radio.Services.PhobosValleyExtension`: the same `figures`, and `stages`, each with a `label`, a `cost`, `personDays` and a `picture`. **The code asks for the Def `PhobosRadio_ValleyTelescope`**, so patch that one.
- **An outpost whose people work out the valley's tapes**: add its defName to `astronomers` in the valley's extension. `astronomerTiles` is how near it must be.
- **A molecule of your own** is a `Phobos.Radio.SkyMoleculeDef`: its `notes` in MHz with how warm each stands in kelvin (below 0 for a dark one), its `chance` in a cloud, its `atoms` and `bonds` for the model, and `needles`, `five`, `thermometer` or `hands` where they fit. Which clouds hold it comes from the world's seed and its defName, so it moves none of the others.
- **Something else that falls** is a `Phobos.Radio.SkyFallDef`: `incidents` by defName, `namesWith` for parts of names, and `squareMetres`, what it shows a radar. A name that is not loaded is no error.
- **Something that hides on the world map and sends** is a `Phobos.Radio.SkySenderDef`: `worldObjects` by defName, a `letterLabel`, a `letterText` with `{TELESCOPE}`, `{COUNT}` and `{KM}`, and a `movedMessage` with `{TELESCOPE}`. A telescope that works draws a ring round each.
- **How fast somebody works out a tape** is the stat `PhobosRadio_TapeSpeed`, times their research speed. Give it from a gene, a trait, an expertise or gear.
- **The figures of play** are on the `Phobos.Radio.TelescopeRulesDef` `PhobosRadio_TelescopeRules`: points, hours, how many pulsars make a clock, the oven, the signal, guests. The names finders give are the `RulePackDef` `PhobosRadio_TelescopeNames` (roots `r_rock` and `r_odd`, with the fact `[finder]`).
- **Dev buttons** are on a selected telescope: **Fill tapes**, **Work out all tapes**, **Rock**, **Odd signal**, **Other mods**, **Somebody asks for hours**.

### Something that deters a war

- **A weapon or vessel of yours that makes a neighbour think twice** is a class with `Phobos.Radio.Services.IPhobosDeterrent`, added once at start-up with `Deterrents.Add(new Yours())` (Radio 0.584.0).
  - `Of(power, other)` says what it makes of one side now: `Holds`, `Found`, `Empty` or `None`, the thing it rests on, and whether its owner can tell that they know.
  - `Worry(power, other)` says how uneasy that side is, 0 to 1: the Arms part of tension.
  - Answer from facts, never by chance, and cheaply: it is asked at each quadrum's turn and twice a second while the tensions window is open. It bears on wars only, never on raids.
- **The figures** are `deterredHopeMargin` and `armsWeight` under `wars` on `RadioRulesDef`.

## Microwave dishes and bands

Both are XML only; `Phobos.Radio.Services.Backbone` finds them by what they carry.

- **A band** is a `BandDef` with `microwaveRadio`: a ThingDef that never stands on a map, with a `CompProperties_Radio` whose `bands` hold the band and whose `mode` has a `modem`. **A Def that gets this wrong is a config error.**
  - Its power and noise figure are the radio's; the antenna's gain is the dish's.
  - Rain on it is worked out from its `centreMHz`, up to 24 GHz (above that the 24 GHz figures are used).
- **A dish** is a building with `Phobos.Radio.CompProperties_MicrowaveDish`: `diameterMetres` (its gain on every band follows), `heightMetres` (its own mount's; on a mast or a post theirs counts), and `headTexPath`, `headDrawSize` and `headOffset` for the turning head, drawn facing north. **It must have a `minifiedDef`**, as caravans carry it packed.
- **A dish's upgrades** are the framework's, on a dish with `CompProperties_PhobosBuildingUpgrades`: `heightMetres` (at home only; the head then turns at `towerHeadOffset`), `microwaveWatts` in place of every ordinary band's own power, and `scatterSet` 1, which lets it work a band with `scatter`.
- **A laser on a dish**: an upgrade with `laserHead` 1, and `laserTexPath` on `CompProperties_MicrowaveDish`, a picture on the head's own canvas that is drawn over it and turns with it. The rules Def has `laserWatts`, `laserGlassMetres`, `laserSpreadMilliradians` and `laserOtherLossDb`. A link's `Light` says how it stands, and its speed is the light's while that is on.
- **A band past the horizon** is a band with `microwaveRadio` and `<scatter>true</scatter>`. Its loss is the better of the direct way and ITU-R P.617-6's, **both dishes need a `scatterSet`**, and a dish at home draws `scatterDrawWatts` more while a link is set to it.
- **A place away from a map** that holds dishes implements `Phobos.Radio.Services.IDishSite`. `TakeDish` takes the packed dish itself, and `PowersScatter` says whether it can run a troposcatter set. **One with watts to count** implements `IDishPowerSite` too: `ScatterSpareWatts` is what it has for the sets, which are fed in the order their links were put on the band.
- **The figures** are in `RadioRulesDef`: `backboneMaxHops` (12), `backboneRainMmPerRainRate` (25), `backboneRainCellKm` (10), `backboneAimHours` (1), `backboneRefitHours` (4) and `backboneDishesPerMast` (4).
- **A jammer that names no bands leaves microwave bands alone**, and no machine noise is counted on them.

## Lamps, needles and warning lights on a building

`Phobos.Radio.CompProperties_RadioMarks` lays small marks over a building's picture, without replacing the art: a transmit lamp that
lights while the transmitter is keyed, a meter needle that swings with its output, and a red warning light that flashes at night.
Our radio desk, the two amplifiers and the mast carry them.

**Gotchas first:**

- **Set `drawerType` to `MapMeshAndRealTime`.** The comp's load check refuses `MapMeshOnly`, and the game's `BuildingBase` sets
  `MapMeshOnly`, so a building made from it must override it.
- **The lamp and the needle need a station or an amplifier.** They read a `CompProperties_Radio` with `isStation` true on the same
  building, or a `CompProperties_Amplifier`. On any other building the lamp never lights and the needle rests.
- **The warning light needs nothing else, and does not check power.** It shows whenever the sky's glow is below 0.35 (dusk to dawn,
  authored), flashing on for 30 ticks in every 90 (authored).
- **Offsets are in cells from the building's centre**, x to the right and z up the screen, as the building faces north. A building
  that can be turned turns its marks with it.
- **The XML cannot change the colours**: an orange-red lamp, a near-black needle, a red light with a faint glow.

From our radio desk (`mods/PhobosRadioFramework/Common/Defs/ThingDefs/Stations.xml`), trimmed:

```xml
<ThingDef ParentName="BuildingBase">
  <defName>PhobosRadio_BaseStation</defName>
  <drawerType>MapMeshAndRealTime</drawerType>
  <!-- ... -->
  <comps>
    <li Class="Phobos.Radio.CompProperties_RadioMarks">
      <marks>
        <li><kind>TransmitLamp</kind><offset>(0.555,0,0.570)</offset><size>0.04</size></li>
        <li><kind>Needle</kind><offset>(0.621,0,0.445)</offset><length>0.13</length></li>
      </marks>
    </li>
  </comps>
</ThingDef>
```

And the mast's warning light (`Antennas.xml`, `PhobosRadio_Mast`), at its top:

```xml
<li Class="Phobos.Radio.CompProperties_RadioMarks">
  <marks>
    <li><kind>WarningLight</kind><offset>(0,0,3.16)</offset><size>0.06</size></li>
  </marks>
</li>
```

`CompProperties_RadioMarks`:

| Field | What it does (default) |
| --- | --- |
| `marks` | The marks, one `li` each (empty: nothing is drawn). |

Each mark:

| Field | What it does (default) |
| --- | --- |
| `kind` | `TransmitLamp`, `Needle` or `WarningLight` (`TransmitLamp`, the first). |
| `offset` | Where it sits, in cells from the building's centre, as `(x,0,z)` ((0,0,0)). |
| `size` | A lamp's or a light's size, in cells (0.05). The warning light's glow is drawn three times this size. |
| `length` | A needle's length from its pivot, in cells (0.1). The pivot is at `offset`. |

How the needle moves, over a sweep of 100 degrees:

- **At rest** it shows 4 % of its sweep.
- **On a keyed station** it flutters about three quarters, as a voice signal would (authored).
- **On an amplifier** it shows the amplifier's output against its `ratedOutputWatts`.

## Your guns, marked for by our aircraft

With Combat Extended, an aircraft of ours marks a target for its mortars. **Artillery of your own joins from C#**: give an `IArtilleryMarks` to `Phobos.Radio.Services.ArtilleryMarks.Register` once at
start-up. There is one at a time; the last registered is used.

| You answer | What it is for |
| --- | --- |
| `Reaches(map, tile)` | Whether a gun of the player's on that map can fire at that tile, its own among them. Asked at most once every 250 ticks for each aircraft that could mark |
| `Aim(pawn)` | How well somebody aims, to pick who marks |
| `Mark(map, target, marker, sharpness, seesHeat)` | Lays your mark and returns the thing, or null. We destroy it when the player stops, and ask for a new one after 20 seconds |
| `Icon` | The picture on the button |

Who may mark, what hides a target and the radio link are ours (`AirSpotRule`, `AirSpotting`).

## A turret worked from a radio station

`Phobos.Radio.CompProperties_RemoteTurret` makes a turret that fires only while a colonist at a radio station watches it through
its camera, and that colonist may aim it by hand. Our remote gun turret (`PhobosRadio_RemoteTurret`) is the shipped one. The comp has
no fields: naming it is all the XML it takes.

**Gotchas first:**

- **The comp does not hold fire by itself. The building's `thingClass` must be `Phobos.Radio.Building_PhobosRemoteTurret`**, a
  subclass of the game's `Building_TurretGun`. The comp alone only registers the turret with the radio net and writes its inspect
  line.
- **Under Combat Extended, use `Phobos.Radio.CombatExtended.Building_PhobosRemoteTurretCE`** instead. That class loads only with
  Combat Extended, so swap the class from a patch that loads only then, as our
  `Mods/CombatExtended/Common/Patches/RemoteTurret.xml` does.
- **It needs a way to a station.** Give it a `Phobos.Radio.CompProperties_FeedlinePort` on the `PhobosRadio_FeedlineNet` so coax can
  join it to a powered station; coax always comes first. A turret no coax reaches can use a radio of its own: a
  `Phobos.Radio.CompProperties_Radio` that is not a station, on the vehicle control kind. Without either, it never fires (unless the
  setting below is on).
- **"Watched" means a colonist works that station's console, and the turret has one of that operator's hands.** An operator has the
  rules Def's `vehiclesPerOperator` hands (2, authored); the station's driven vehicles take theirs first, then its turrets in order.
- **"Remote guns fire on their own"** is D'thorga Framework's setting, from its Vehicle Framework part. With it on, every such turret
  fires as an ordinary turret. Without Vehicle Framework there is no such setting, and the turret fires only while watched.

From `mods/PhobosRadioFramework/Common/Defs/ThingDefs/Turrets.xml`, trimmed. The radio's figures are authored [A], the control radio's:

```xml
<ThingDef ParentName="BuildingBase">
  <defName>PhobosRadio_RemoteTurret</defName>
  <thingClass>Phobos.Radio.Building_PhobosRemoteTurret</thingClass>
  <drawerType>MapMeshAndRealTime</drawerType>
  <!-- ... graphics, stats, cost ... -->
  <comps>
    <li Class="CompProperties_Power">
      <compClass>CompPowerTrader</compClass>
      <basePowerConsumption>150</basePowerConsumption>
    </li>
    <li Class="Phobos.Radio.CompProperties_FeedlinePort">
      <pipeNet>PhobosRadio_FeedlineNet</pipeNet>
    </li>
    <li Class="Phobos.Radio.CompProperties_RemoteTurret" />
    <!-- Its own radio, for a turret no coax reaches: a whip about two metres up on the mount. -->
    <li Class="Phobos.Radio.CompProperties_Radio">
      <bands>
        <li>PhobosRadio_VHF</li>
      </bands>
      <mode>PhobosRadio_ControlData</mode>
      <channelKind>PhobosRadio_KindVehicleControl</channelKind>
      <transmitPowerWatts>25</transmitPowerWatts>
      <noiseFigureDb>8</noiseFigureDb>
      <antennaGainDbi>0</antennaGainDbi>
      <antennaHeightMetres>2</antennaHeightMetres>
    </li>
  </comps>
  <building>
    <turretGunDef>PhobosRadio_RemoteTurretGun</turretGunDef>
    <turretBurstCooldownTime>2.5</turretBurstCooldownTime>
  </building>
</ThingDef>
```

- **Without enemies about, a turret's own radio stands by**: its link is worked out and shown, but it holds no channel.
- A remote gun on a vehicle is a different thing: see [Remote guns](../vehicle-features-modding.md#remote-guns).

## Advice by radio

`Phobos.Radio.RadioAdviceDef` is one kind of help a more skilled colonist can give over the radio: talking another through tending,
surgery, a vehicle repair or trade talks. The carer works at a lifted skill level while the call lasts, usually a little slower, and
learns the skill faster. Each kind is a Def, so a new one is data.

**Gotchas first:**

- **The lift is D'thorga Framework's skill lift.** `liftedStats` and `slowedStats` are lifted for the pair of `skill` and `act`. Only
  the game's own two kinds of skill factor are read (a base plus a bonus a level, and a value for each level); **a stat whose skill
  factor is another mod's own kind is left unchanged**.
- **A new `act` name works for jobs on a map.** A call opens when a colonist starts one of `jobs`, and the lift holds while that call
  is live. Lifts before a job starts (`gate`) and on the road (a convoy's tend or repair) come only where D'thorga Framework asks for
  that act by name: `Tend`, `Surgery`, `Trade` and `PhobosVehicleRepair`. A name of your own has no road or gate use unless C# asks
  for it.
- **Both people need radio touch.** On a map, the carer must be served by one of that map's stations (a worn hand-held in touch, for
  example), and the adviser must have a hand-held in touch or sit at a station's desk. The worse of the two links decides the share.
- **`fromFactions` only works for Medicine and Construction.** Another faction has a doctor and a mechanic and nobody else. It also
  needs the player's setting **Other factions' doctors and mechanics give advice by radio** to be on.
- **The load check names a missing `skill`, `act` or `actLabel`**, and an `aidShare` or `pictureShare` that is not above 0 when
  `aid` or `pictureAid` is named.

How much it lifts:

- **On the default**, the share follows the words that get through: from `adviceShareSolid` on a clear line to about two thirds of
  it on the weakest.
- **On the player's simpler two choices**, the carer closes half the gap to the adviser's level on a clean or workable link, and a
  quarter on a marginal one (the rules Def's `adviceShareSolid` 0.5 and `adviceShareMarginal` 0.25, the owner's figures).
- The aids add their shares to that, up to the whole gap, rounded down to a whole level.
- Slowed stats are multiplied by `adviceWorkSpeedFactor`, 0.77 (authored).
- A call held by Morse counts as marginal at best.

From `mods/PhobosRadioFramework/Common/Defs/Radio/Advice.xml`, trimmed:

```xml
<Phobos.Radio.RadioAdviceDef>
  <defName>PhobosRadio_AdviceTending</defName>
  <label>tending by radio</label>
  <actLabel>tending</actLabel>
  <skill>Medicine</skill>
  <act>Tend</act>
  <workType>Doctor</workType>
  <liftedStats>
    <li>MedicalTendQuality</li>
  </liftedStats>
  <slowedStats>
    <li>MedicalTendSpeed</li>
  </slowedStats>
  <jobs>
    <li>TendPatient</li>
  </jobs>
  <bookedTicks>1250</bookedTicks>
  <fromFactions>true</fromFactions>
  <aid>PhobosRadio_MedicalChest</aid>
  <aidShare>0.1667</aidShare>
  <pictureAid>PhobosRadio_SSTVKit</pictureAid>
  <pictureShare>0.1667</pictureShare>
</Phobos.Radio.RadioAdviceDef>
```

A riskier kind gets its own switch in the mod's settings. From the surgery Def in the same file:

```xml
<jobs>
  <li>DoBill</li>
</jobs>
<medicalBillsOnly>true</medicalBillsOnly>
<ownSetting>true</ownSetting>
<settingLabel>Radio advice during surgery</settingLabel>
<settingDescription>A more skilled colonist in radio touch can talk a surgeon through an operation, raising its chance of success. If the call drops part-way, the surgeon finishes at their own skill. On by default.</settingDescription>
```

`RadioAdviceDef`:

| Field | What it does (default) |
| --- | --- |
| `skill` | The skill talked through. Required (none). |
| `act` | The act lifted, by D'thorga Framework's name: `Tend`, `Surgery`, `Trade`, `PhobosVehicleRepair`, or a name of your own (see the gotchas). Required (empty). |
| `actLabel` | What the act is called in a sentence, as in "talking Mako through {0}". Required (empty). |
| `workType` | The work an adviser must have switched on in the Work tab (none: the adviser need only be capable of social work). |
| `liftedStats` | Stats whose factors for `skill` count at the lifted level while a call is live, or for the act on the road (empty). |
| `slowedStats` | Work speeds slowed while a call is live, because each step is spoken (empty). |
| `jobs` | A colonist on a map doing one of these jobs opens a call, when an adviser is free and in touch (empty). |
| `medicalBillsOnly` | For a job of bills: only bills on a person, an operation (false). |
| `trade` | The trade negotiator, while trade talks are open. The game stops while you trade, so only an adviser on a hand-held already in touch can take it, and their time is booked when the talks close (false). |
| `gate` | The lift is offered before the job starts, to a skill gate such as a repair's minimum skill, whenever an adviser could take the call (false). |
| `bookedTicks` | How long an adviser stays on the radio after helping with an act that has no job (a tend or repair on the road, the trade talks), in ticks (1250). |
| `aid` | A thing whose presence adds `aidShare` of the gap: carried by the carer, in their convoy, within 8 cells, or in the same indoor room (none). |
| `aidShare` | The share of the gap the aid adds (0). |
| `pictureAid` | A picture's aid, adding `pictureShare` only on a clean link, as noise spoils a picture long before speech (none). |
| `pictureShare` | The share of the gap the picture aid adds (0). |
| `fromFactions` | Another faction's doctor or mechanic may help by radio from one of its settlements in reach, when no colonist can (false). Medicine and Construction only. |
| `ownSetting` | The kind has its own switch in the mod's settings, on until the player turns it off (false). |
| `settingLabel` | That switch's label. Needed when `ownSetting` is true (none). |
| `settingDescription` | That switch's tooltip (none). |

Our four: tending, surgery and trade talks in `Common/Defs/Radio/Advice.xml`, and vehicle repairs (with Vehicle Framework) in
`Mods/VehicleFramework/Common/Defs/AdviceRepair.xml`. The 0.1667 shares (a sixth) are the owner's figures; booked times are
authored. The design is in [radio advice and relays](../development/radio/radio-advice-and-relays.md#radio-advice).

## Far-end radios for the world map's cover picture

`Phobos.Radio.RadioCoverKindDef` is one choice in the menu of the world map's cover picture. Select a place with a radio, pick a kind,
and the picture shows where a radio of that kind could reach it from. The picture runs on that radio's own figures: the Def only says
which radio, and what differs from it.

**Gotchas first:**

- **Name a radio, through `fitting` or `radioThing`.** A Def with neither fails its load check. A `radioThing` must carry a
  `Phobos.Radio.CompProperties_Radio`, with at least one band and a mode (or give the Def a `mode`).
- **It is a picture only.** It changes no contact.
- **Our `PhobosRadioCover_VehicleMast` has its height set in code** at start-up, from D'thorga Framework's convoy mast figure. The 10
  in its XML is that figure written out, so **a patch to it is overwritten**.
- **Our vehicle kinds and the hand-held kind load only with Vehicle Framework** (`Mods/VehicleFramework/Common/Defs/CoverKinds.xml`).
  The relay post is in `Common`.
- The choice is the player's for the session, never saved.

From `mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Defs/CoverKinds.xml`, two of the five:

```xml
<Phobos.Radio.RadioCoverKindDef>
  <defName>PhobosRadioCover_VehicleMast</defName>
  <label>vehicle radio, mast up</label>
  <description>A convoy's fitted radio on a raised mast.</description>
  <fitting>PhobosRadio_FittingVehicleControl</fitting>
  <antennaHeightMetres>10</antennaHeightMetres>
  <order>20</order>
</Phobos.Radio.RadioCoverKindDef>

<Phobos.Radio.RadioCoverKindDef>
  <defName>PhobosRadioCover_Morse</defName>
  <label>vehicle radio, by Morse</label>
  <description>A convoy's fitted radio worked with a Morse key, to a station that has one.</description>
  <fitting>PhobosRadio_FittingVehicleControl</fitting>
  <mode>PhobosRadio_CW</mode>
  <needsKey>true</needsKey>
  <order>50</order>
</Phobos.Radio.RadioCoverKindDef>
```

And a relay, which is called through rather than calling (`Common/Defs/Radio/CoverKinds.xml`):

```xml
<Phobos.Radio.RadioCoverKindDef>
  <defName>PhobosRadioCover_RelayPost</defName>
  <label>relay post</label>
  <description>A radio relay post founded on the tile, on its own mast.</description>
  <radioThing>PhobosRadio_RelayPostUnit</radioThing>
  <caller>false</caller>
  <order>40</order>
</Phobos.Radio.RadioCoverKindDef>
```

`RadioCoverKindDef`:

| Field | What it does (default) |
| --- | --- |
| `fitting` | The fitted radio it stands for, a `Phobos.Radio.RadioFittingDef` (a vehicle's) (none). |
| `radioThing` | Or the thing whose radio comp it stands for, such as a relay's radio unit (none). `fitting` wins if both are given. |
| `antennaHeightMetres` | Its aerial's height in metres where that is not the radio's own, such as a raised mast (0: the radio's own). |
| `mode` | The mode it is worked in where that is not the radio's own, such as Morse (none: the radio's own). |
| `needsKey` | The place selected counts only if one of its stations has a Morse key, as a real contact by Morse needs (false). A relay never has one. |
| `caller` | It is the one that calls (a vehicle), so the link is worked in its mode. False for a relay, which is called through and takes the mode of a convoy selected (true). |
| `order` | Its place in the menu, lowest first; ties go by defName (0). |

The `label` is what the menu and the button show. The design is in [the world coverage record](../development/archive/radio-world-coverage.md).

## The dual-band radio on vehicles

With Vehicle Framework, the dual-band radio fitting (`PhobosFitting_DualBandRadio`) passes calls on: a colonist's hand-held on a map
where no station of theirs serves them (a camp, a ruin, a fight away from home) talks to the vehicle on the same map, and the vehicle
sends the call on at once over VHF between tiles, through any relay, toward home. This is cross-band repeat, as many real dual-band
sets do. Advice by radio uses it. `Phobos.Radio.Vehicles.CompProperties_PhobosCrossBand` is only the vehicle's inspect line that
names whose calls it is passing on.

**Gotchas first:**

- **You never need to write `CompProperties_PhobosCrossBand`.** At start-up it is added to every `VehicleDef` that has D'thorga
  Framework's systems comp, `CompProperties_PhobosVehicleSystems`. Writing it yourself does no harm. It has no fields.
- **What makes the vehicle pass calls on is the fitting, not the comp.** The vehicle counts only while a fitting that grants
  `RadioCrossBand` is fitted and its load named `dualBandRadio` has power.
- **Every land vehicle with our systems already has a bay for it.** D'thorga Framework's default loadouts append a `VoiceRadioMount`
  part, the voice radio bay, which the fitting names in its `roles`. Boats have one too; submarines do not.
- **The radio's figures are fixed.** The link is worked out with `PhobosRadio_DualBandUnit`'s radio comp, whichever fitting grants
  the role: a 25 W set on VHF and UHF, on a 3 m whip, 8 dB noise figure, 0 dBi (all authored, a mobile set's).
- **Not on a home map, and not where a station serves the colonist.** The hand-held's hop is that map's own link budget, walls and
  all, and must reach at least a marginal margin; the vehicle's hop is the world's.

The fitting, from `mods/PhobosRadioFramework/Mods/VehicleFramework/Common/Defs/CrossBand.xml`, trimmed. Cost, weight, work and the
load's draw are authored:

```xml
<Phobos.VehicleSystems.PhobosVehicleFittingDef>
  <defName>PhobosFitting_DualBandRadio</defName>
  <label>dual-band radio</label>
  <roles><li>VoiceRadioMount</li></roles>
  <materials><Steel>12</Steel><ComponentIndustrial>2</ComponentIndustrial></materials>
  <kilograms>5</kilograms>
  <work>1200</work>
  <minSkill>3</minSkill>
  <researchPrerequisite>PhobosRadio_LocalRadio</researchPrerequisite>
  <grants><li>RadioCrossBand</li></grants>
  <loads>
    <li>
      <!-- About 2 A at 12 V on average (authored), half that on a 24 V vehicle. -->
      <name>dualBandRadio</name>
      <label>dual-band radio</label>
      <amps>2</amps>
      <shedOrder>4</shedOrder>
      <ampsInputs>
        <li Class="Phobos.VehicleSystems.Input_TwelveVoltShare" />
      </ampsInputs>
    </li>
  </loads>
  <feed>
    <load>dualBandRadio</load>
  </feed>
</Phobos.VehicleSystems.PhobosVehicleFittingDef>
```

To give your own vehicle the bay, see [A fitting for your own
vehicle](../vehicle-systems-modding.md#a-fitting-for-your-own-vehicle) and [Part roles](../vehicle-systems-modding.md#part-roles).

---

## A radar that sees over the horizon

Two kinds of place on the world map, founded by a caravan. Everything is in XML; [the design](../development/archive/radio-over-the-horizon.md) says where the figures come from.

- **`Phobos.Radio.OverHorizonRulesDef`** (one, `PhobosRadio_OverHorizonRules`):
  - Power and gains in dB, the nearest and farthest kilometres, the width of its quarter, how far apart the halves stand, the longest warning in hours.
  - Its noise on HF in dB: `noiseInViewDb`, `noiseElsewhereDb`, `noiseNearDb`, `noiseNearTiles`.
  - How often towns write or send dots back (`complaintDays`, `dotsDays`, 0 for never), `movesOffChance` and `movedOffHours`.
  - Its jobs: `jobChangeHours`, and for the HF bands `clearChannelDb`, `bandsHoursAhead` and `bandsMostPlaces`.
- **`Phobos.Radio.PhobosRadarSiteExtension`** on a `WorldObjectDef` whose class is `Phobos.Radio.Services.WorldObject_PhobosRadarSite`. A third kind of site, or another author's, needs only this:

| Field | What it is |
| --- | --- |
| `role` | `Sender` or `Receiver` |
| `research` | What must be finished to found it |
| `stages` | Each with `label`, `cost`, `personDays`, `skill` (Construction) and `picture` (the world map's, once it stands) |
| `stagesThatStay` | How many stages raiders leave standing (1) |
| `leastWatts`, `fullWatts`, `mostGenerators` | Its electricity, and the room for generators |
| `otherGenerators` | Generators that need nothing, by defName, beside every one with the Framework's radioisotope comp. Each must be one that can be packed up |
| `hfRadio` | A ThingDef with a radio comp it can send its picture home by; none, and it has no HF |
| `serviceComponents` | What a service takes |

**From C#:**

- **`SitePowers.Register(place => ...)`** gives a far place electricity from something of yours: return a `SitePower(label, watts)` for each source. It is asked at most once every 250 ticks for each site. One that throws is switched off with one warning.
- **`RadarTargets.Register(IRadarTargetSource)`**, as for every radar, makes a thing of yours in flight visible to this one too. Its size in square metres decides how far.
- **A convoy's crew counts as people at the site** by D'thorga Framework's `CaravanHands.All` and `CaravanTravel`.
- **A finished site takes from a [power line](../framework-modding.md#power-lines-across-the-world-map-framework-04550)** what every other source leaves it short of `fullWatts`.
- **Stages are the Framework's**: `Phobos.Framework.WorldMap.SiteStage`. The fields are the same.

## Dev actions

With dev mode on, under **Actions → Phobos Radio**:

- **The net**: log the selected pawns' sheets, log the noise at a cell, recompute the net now, and time one whole coverage pass of the selected station or antenna (it pauses the game while it runs).
- **Joint research**:
  - Gather a round's bench work at once, and finish what every round by road or by voice is doing now.
  - Write sample letters of every manner to the log, list every project's field, and make sample papers at a cell.
  - Have every town worked with ask for a kind you choose, and meet what they ask.
  - Have a town write first, have every town that waits for the colony tire of it (once to ask, once more to close the file), and have notes disagree whenever they can.
  - Have the research net now, where a town asks for somebody to work with if one could.
- **Over-the-horizon radar: both sites behind this home** (finished, with full power, looking at the nearest enemy town).
- **Tapes**: **Tapes: one from everybody** (for the selected colonists), **Tapes: fill to 240** (a test colony only, for a recording of the worst case; it fills a tape shelf where there is one with room), **Tapes: finish those playing, forget waits**, and **Tapes: rest them 10 days**.
- **Care**: **Care: break down now**, **Care: a counsellor's answer now** (for the selected colonists: a letter, a voice or a video, for now or for a bad day), **Care: look now who needs a letter**, **Care: make them low**, and **Care: log sample letters**, one in every state.
- **Friends by letter**: one now, a letter now, closer, hurry what waits, log sample letters, fill to the caps.
- **Frenemies**: two selected colonists, a note now, what two selected think, log sample notes.

With dev mode on, an over-the-horizon site has buttons of its own:

- **Every site**: finish this stage, full power, a drop raid from there, and raiders find it.
- **A sender**: worn to 50% or 20%, somebody writes of its noise, and dots sent back.
- **A receiver that changes its job**: job changed now.

## Rebuilding

```text
python scripts/deploy.py --build --apply PhobosRadioFramework   (with RimWorld closed)
```

See [building, testing and deploying](../development/building.md).

## Checks done

Each version's checks are in [the changelog](../../mods/PhobosRadioFramework/CHANGELOG.md).

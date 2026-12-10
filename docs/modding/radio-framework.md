# D'thorga Radio Framework for modders

How your own mod can add a radio, a band, an antenna or a noisy machine to D'thorga Radio Framework, with no C#. Players start at
[the mod's README](../../mods/PhobosRadioFramework/README.md) and [the player guide](../player-guide/radio.md). The design, its
phases and its physics are in [the radio framework design](../development/radio-framework-design.md). Work on the radio
resumed on 23 Nov 2026, after its pause from 9 Nov.

## Defs to extend

Everything is a Def:

- `Phobos.Radio.BandDef` and `Phobos.Radio.ModeDef`: bands and modes. A band may have a `shortLabel` (0.147.0; `20 m`), used where its full
  label does not fit. Since 0.49.0 a band may name an `upgradeFigure`: a station
  or antenna then has it only while one of its fitted upgrades sets that figure to 1 (the aviation bands, given by the aviation
  transceiver and aviation antennas upgrades); a radio's built-in antenna works only its own Def's bands. Aircraft carry the
  `PhobosRadio_FittingAviation` radio, and every powered vehicle shows a `PhobosVehicleSystem_Comms` system (with Vehicle Framework).
- **A mode that carries data** (0.142.0) has a `modem`: `shortfallDb` (how far it falls short of Shannon's limit), `topBitsPerSecond`,
  `fixedBitsPerSecond` and `steps` (each a `snrDb` and its `bitsPerSecond`), one set of figures for each way the player may choose to work speeds
  out. With an `upgradeFigure` in it, an upgrade that sets that figure to 1 gives the modem to a station. A figure above Shannon's limit for the
  mode's `bandwidthHz` is a config error. `basicModem` on a voice mode is the modem every radio talking in it has.
- **A mode for HF mail** (0.188.0) is a mode whose `modem` also has `hfOnly`, `fadingDb` (taken off every signal) and `largestKilobytes`. The radio uses `PhobosRadio_DataHf`; a station has it by the upgrade figure `hfModem`, and a town's
  radio by listing the mode in its `modems`.
- **Places that hold mail** (0.188.0): a world object that implements `Phobos.Radio.Services.IMailboxSite` (a relay that says whether it has a mailbox) and offers `Mailboxes.ForCaravan`'s button can be chosen to hold the colony's mail. The rules Def's `mailHolders`,
  `mailMostStops`, `mailHours`, `mailHolderGoodwill`, `mailDeskDb`, `mailDeskHours` and `mailboxCosts` are authored. `Phobos.Radio.Physics.MailStepRule` finds the soonest way over any table of places, with nothing of the game in it.
- **A radar's upgrades** (0.192.0) are figures on any `PhobosBuildingUpgradeDef` for a building with our comps: `movingTargetFilter` (1), `jamSpreadDb` (how thin hopping spreads a jammer, in dB), `watchAlarm` (1, a console),
  `opticalTracker` and `phasedArray` (1, a fire-control radar), `readyRack` (1, a launcher) and `passiveRadar` (1, a station with a VHF antenna).
  - **A radar of your own**: `towerAntennaOffset` on `CompProperties_Radar` is where its antenna turns once a tower lifts it. A **fire-control radar** has `cameraMetres`, `cameraTexPath`, `cameraDrawSize` and `cameraOffset`; the array's own
    picture is the upgrade's look. A **launcher** has `rackOffsets`, `rackAngle`, `rackMissileDrawSize` and `rackMissilesAPlace`, where the missiles on its rack are drawn. `readyRack` doubles the `fuelCapacity` of that one launcher.
  - **What a passive radar hears** is in the rules Def: `passiveRadarTownWatts`, `passiveRadarTownMastMetres`, `passiveRadarTownTiles`, `passiveRadarTownsMost` and `passiveRadarFarthestMetres`. `radarAlarmQuietTicks` is the least time between two bells.
- **The far future's upgrades** (0.194.0) are figures too: `arrayDbi` and `arrayNullDb` (a beam on every caller, and how far down noise and jammers go, on an antenna with ordinary VHF or UHF bands), `coldCoils` (1, a shortened dipole; give it `gainDbi` too),
  `preampCoolingDb` (off an antenna preamplifier's noise figure), `laserHead` (1, a microwave dish), `subpersonaOperator` (1, a station), and **`extraWatts`** on any of our stations, dishes or antennas: what it draws while fitted. An antenna's comes up the coax from its station.
  - **A call of your own**: `RadioWatch.Hear(..., matters: true)` lets a subpersona wake somebody for it. `RadioWatch.Reaches(map, matters)` is for what no one calls in person.
- **The radar data link's modem** (0.173.0) is the mode `radarPictureMode` names in the rules Def (`PhobosRadio_RadarPicture`): keep it as narrow as
  a voice channel, since relays pass it as speech. `radarPictureKilobytes` is a whole picture's size, and `radarPictureSlowestTicks` how often the plots
  alone come where no picture fits. `pictureShortfallDb`, `pictureLeastShare` and `pictureWorstAim` say how a remote gun's picture goes coarse.
- **Voice by the words that get through** (0.177.0): while the player has links run as clear as the signal is, `Phobos.Radio.Services.SpeechLines` decides what a voice line does to a request, a price, a
  chat and advice, from `Phobos.Radio.Physics.SpeechRule`. A mode is speech when it has no `modem` and is not `keyed`. The rules Def's `requestKeyWords`, `requestTimesSaid`, `urgentKeyWords` and
  `requestTalkTicks` are authored; `adviceShareSolid`, `radioTraderGoodwillClean` and the rest are what the clearest line gives. A call option of your own (`RadioCallDialog.Register`) asks
  `RadioDiplomacy.Misheard(link)` and `SpeechLines.Goodwill(link, clean, console)`; both took the line's name before 0.177.0. **Faint lines count everywhere** (0.178.0): `SpeechLines.LeastDb(mode, rules)` is the least a link has to spare to be in touch, 0 dB for speech
  while words are counted and `workableDb` for everything else, and `LinkEvaluation.InTouch` asks it. Ask `LinkEvaluation.Workable`, or a convoy's `ConvoyReach.CarriesOrders`, for what must be heard whole.
- **Relays that send data on** (0.174.0): `Phobos.Radio.Services.DataWays.Between(home, far)` is the fastest way for data from a home to another home or a town, over the stations and the
  relays with a modem in `CompProperties_Radio.modems` (or a station's modem upgrade). A relay from your own `IRelaySource` counts if its radio has one, is not
  `relayOnly`, and it is not a vehicle's or a satellite's. A world object that implements `IDataRelaySite` can offer the **Fit data relay** button with `DataRelays.ForCaravan`; a relay post's Def names the
  radio it then has in `dataRadio`.
- **A road camera** (0.180.0): `Phobos.Radio.Physics.RoadView` paints what a camera on a road sees from a `RoadScene` (hills, ground, road, light, weather) into plain bytes, with nothing of the game in it.
  Roads are read by the words in their Def's name: rail, asphalt, highway, glitter, concrete, stone; anything else is dirt. `BackboneWeather.Falling` says what falls at a tile. A relay of your own sends a convoy's picture on if it is an `IDataRelaySite`, and by microwave if it is an `IDishSite` too.
  `PictureWayRule` (0.181.0) finds the way through relays, and counts the channels each must have free.
- **Ships overhead** (0.182.0): the rules Def's `shipSet` is the radio every passing ship has, and `shipApproachMetresPerSecond`, `shipHeardLeastHours` and `shipHeardMostHours` say how early a station hears a
  trade ship coming. Any orbital `TraderKindDef` counts, and any `PassingShip` can be hailed. **To add a subject children ask about**, patch its name into `shipTalkTopics` and add `q_<name>` and `a_<name>` lines to the rule pack
  `PhobosRadio_ShipTalk`. Lines may use `[child]`, `[ship]`, `[crew]`, `[home]`, `[weather]`, `[land]`, and `[cargo]` behind `hasCargo==true`; `dark` and `space` are true or false.
- **A far ground station** (0.179.0): a world object that implements `Phobos.Radio.Services.IGroundSite` (an `IDishSite` that can hold one packed antenna with `skyGainDbi`, and says whether its satellite
  radio is fitted) and offers `GroundStations.ForCaravan`'s buttons hears mail satellites for any home its microwave links reach. Its `Node()` (0.181.0) is the place as a relay: calls through it to a satellite then go by the ground station's radio. Any antenna of yours that looks up and can be packed will do.
- **A kind of mail** (0.144.0), which goes by satellite or by data radio (0.175.0), is a `Phobos.Radio.SatelliteMailDef`: `requestKilobytes` and `replyKilobytes`, `answerHours`, `goodwillGain` or
  `goodwillCost`, `everyDays`, a picture (`iconPath` or `iconThing`), its `replies`, `repliesBySatellite` (0.175.0: lines that speak of one) and `books`, and a `workerClass` (a
  `Phobos.Radio.Services.SatelliteMailWorker`: `Refusal`, `Sent` and `Answered`). Shipped ones: `SatelliteMailLetter`, `SatelliteMailPicture` and
  `SatelliteMailBook`.
- **Something that can be asked of a town** (0.191.0) is the same Def with `asked`: it stands under **Ask** instead of **Write**, and only the asking goes there, so keep `requestKilobytes` small. `repeatDays` is how often it can be ordered to come by itself, only for one with no
  `goodwillCost`; `perTown` counts `everyDays` for each town and not for its faction; `leads` are the quests a lead is made from in a game without Odyssey (with it, the game's own quests that `givenBy` traders). Shipped workers: `SatelliteMailPrices`, `SatelliteMailNews`, `SatelliteMailOpenings`,
  `SatelliteMailLead`. If you have nothing to answer with, say so in the letter and call nothing back: the shipped lead returns the goodwill.
- **A letter that draws something on its paper** (0.191.0): let your kind's `PhobosMailWorker` implement `Phobos.Radio.UI.IMailDrawing`: `High` for a width, `Draw` in the paper's ink, and `Free`, called when the window shuts. `TownPrices.Sheets` has the last prices of each town for anyone who wants them.
- **A letter the world writes of its own accord** (0.196.0) is a `Phobos.Radio.WorldLetterDef` in `Defs/Radio/WorldMail.xml`: who writes (`from`: Town, Met or Stranger), how likely (`weight`; 0 for one that only code sends) and how seldom (`everyDays`), a rule pack of `words` with `r_subject` and `r_letter`, its `topics`
  and `facts`, how long it waits for an answer (`answerDays`) and when something comes of it (`thenDays`), what it is worth (`goodwill`, `silver`, `returns`, `trueChance`, `things`, `trueThings`, `leads`) and what is felt (`gladThought`, `sorryThought`). **New words for an old sort need no code**: add lines to its rule pack, or
  a Def with a shipped `workerClass` (`Phobos.Radio.Services.WorldLetterNews`, `WorldLetterRequest`, `WorldLetterSale` and the rest). A new sort is a `WorldLetterWorker`: `Begin` settles what it is about and tells its words, `Choices` gives the answers, `Answered`, `Due` and `Lapsed` what comes of it. **A stranger's `r_letter`
  must not depend on whether it is true.** The kind of message needs the worker `Phobos.Radio.UI.RadioMailWorld`. **Its tools are public since 0.227.0**, and [a whole example](mail-and-data.md#a-letter-the-world-writes-of-its-own-accord-radio-01960-its-tools-are-open-from-02270) stands in the guide to mail.
- **What a town has on the air** (0.199.0): `SettlementRadios.EndOf(town)` is the town's own set, or null. `Talks`, `Hears`, `HasHf`, `SendsNearby` and `WorksSatellites` ask the rest; `HasRadio(faction)` only says that the faction has radio somewhere. A `Phobos.Radio.PhobosTownRadioPartDef` adds a part: `bands`, `modems`, `satellites` or `receiveOnly`, its `odds` (by tech level, a curve of people against the chance), `coastAdds`, `hillsAdds`, `lonelyAdds`, and `beliefs` (a meme and what it adds). **Give each band and modem to one part only.** A `SettlementRadioKitDef` that names its `factions` is kept whole in every town, unless `<mixed>true</mixed>`; one by tech level is mixed, unless `<mixed>false</mixed>`.
- **What flies over the region** (0.213.0) is a `Phobos.Radio.PhobosSkyTrafficDef`: a `reason` (`Trade`, `Patrol`, `Doctor`, `Survey`, `Lost`; `Strike`, `Missile` and `Interceptor` only in an exchange between enemies, with a `commonality` of 0), `regular` and `everyDays`, the tech levels that fly it, `metres`, `squareMetres`, `ticksPerTile`, `longestTiles`, `transponder`, `path` (`Level`, `Arc`, `Rise`), `radio` (a set like `PhobosRadio_PilotRadio`; none keeps silent), `unknown`, `craft` and the `heard` lines, with `{LISTENER}`, `{CRAFT}`, `{FACTION}`, `{FROM}` and `{TO}`.
  `vehicles` names Vehicle Framework aircraft by defName: those the game has are named and seen as they are, the rest are passed over. **An aircraft of yours joins by a patch that adds it there.** From code, `SkyCrafts.Register` names them some other way.
  **A radar target of your own** (`IRadarTargetSource`) may say more since then: `Civil` (known at first sight), `Ordinary` (calls nobody and rings no bell), `Unknown` (its name until identified) and `At` (its exact place, which gives it a blip on the world map). What a home's radars saw is `RadarTracks.Of(map)`.
- **What a town remembers** (0.201.0): a `Phobos.Radio.PhobosTownEventDef` adds a happening. `time` is `Founding`, `FirstRadio`, `Since` or `HardYear`; `commonality` is how often it is chosen; `lines` are the ways to tell it, with `{TOWN}` and `{PERSON}`. It is told only where it is true: `has` and `lacks` (towns' radio parts, with `<radio>true</radio>`), `minTechLevel`, `maxTechLevel`, `minPeople`, `maxPeople`, `temperature`, `needsCoast`, `needsHills`, `needsLonely`. A `Since` with `cameOf` is what a `HardYear` did in one town.
  **Add lines at the end and never move one**: a save keeps a line by its place. **Never write a war, a death or anything with the player's colony**, and no "he" or "she" for `{PERSON}`. None of these changes a town. The dev action **Towns: list their pasts** writes every town's to the log, with a star at what was told.
- **What happens to a town in play** (0.208.0) is a `PhobosTownEventDef` with `<time>InPlay</time>`: `breaks` (`None`, `One` or `All` of what it sends on), `mendFactor` (how long beside a fallen mast), `savings` (a range: a share of the next radio's price added, or below 0 the share of the savings lost) and `needsEnemy`. Its `commonality` is its weight; at 0 it is never drawn, only noted by code. Lines may use `{PART}` ("HF"), `{SET}` ("HF set") and `{TOWN}`, and `{PERSON}` only where it is about no one radio. A `PhobosTownRadioPartDef` has a `price` (with none, no town ever buys it), a `setLabel` and `sets`, the player's own things that bring it. The figures are in `PhobosTownRadioRulesDef`.
  **Ask `SettlementRadios.HasRadio(faction)` whether a faction can be talked to at all, and `KeepsRadio(faction)` whether its people on the road have sets**: a tribe with one town that was given a radio has the first and not the second. A town's parts may be silent, so ask what it has when you need it (`EndOf`, `Talks`, `HasHf`), and do not keep the answer for longer than an hour.
- **Sealed mail** (0.197.0): `Phobos.Radio.Services.CodeBooks.Between(a, b)` says whether two places share a code book, and `OnRoad` whether a caravan carries one. A message of your own that was sealed sets `PhobosMessage.isSealed` (Framework 0.444.1), and its paper has the red wax.
- **What may go by mailbag** (0.197.0) needs no code: an `asked` kind whose answer is too big for HF, or a `betweenHomes` and `oneWay` kind that is, is offered by mailbag where nothing on the air takes it. When the bag is opened, `Answered` is called for a town's and `Reached` for another home's.
- **A kind of mail sent from a window of its own** (0.160.0) is the same Def with `fromItsOwnWindow`: the mail window does not offer it, and code sends it with
  `SatelliteMail.SendSized`, each piece of a size of its own. Its worker may act when an answer is home (`Answered` with the piece, the home and the town) and when a piece will not
  come back (`Lost`). Shipped one: `SatelliteMailJointResearch`.
- **What a kind of mail leaves in the inbox** (0.184.0): a worker posts with `Phobos.Framework.Mail.PhobosMail.Deliver` ([the colony's mail](../framework-modding.md#the-colonys-mail-framework-04390)), never with a game letter. The piece has its `grade`, and its
  `marks`: the postmarks of the legs it has crossed, for the message's own. `writes` on a `SatelliteMailDef` is a list of lines, one of which stands on the paper where what was sent has no words of its own (a picture, a book, a lesson).
  The radio's ways (`PhobosRadio_BySatellite`, `_ByMicrowave`, `_ByDataRadio`, `_ByHF` from 0.188.0, `_ByVoice`, `_ByHand`) are there for anyone's postmarks. A mod that carries mail of its own over the radio's rules hears of each leg by `IMailPiece.Crossed`.
- **Who is away from home** (0.189.0): set `Phobos.Radio.Services.LastHeard.Source` to an `IRoadSource` to say who they are. Each `RoadNow` has a `Key` that stays the same for the whole journey, the place, the people, the home its radio reaches and by which way, and
  `State`, which is only asked when somebody writes a report. There is one source, and the Vehicle Framework tie-in sets it (`RoadSource`). A sort of far place of your own is a function given to `FarPlaces.Register`: its lines, a mark of what is wrong (the same while the same is wrong), and the
  mast or post it is heard through (`FarPlaces.RelayBeside`).
- **How somebody writes home** (0.189.0) is a `Phobos.Radio.LetterMannerDef`: `traits` it fits (none for anybody), a `commonality`, and `words`, a rule pack with their `greeting`, `mind` and `closing`. The lines serve letters both ways, so they may ask only `kin` (`partner`, `family`, `friend` or `all`) and
  `low`, and use `[reader]` only where `kin!=all`. Lines about the journey or home go in `PhobosRadio_OwnLetter`, whose facts and questions are listed at the top of `Road.xml`. **Say only what is so.** Since 0.227.0 [a manner can have code](mail-and-data.md#how-somebody-writes-manners-open-to-code-from-radio-02270), and so can a researcher's.
- **What another home counts** (0.189.0) is `storesWatched` in the rules Def: a `thing`, the `least` a home would like to have, and `eachPerson` more a head. With neither, it is asked for only when it is running out. `storesFoodDays`, `overdue`, `trailPlaces`, the three `roadLetter`
  figures, `mailedAdviceDays` and `mailedAdviceShare` are beside it. All are authored.
- **A lamp for unread mail on a station of your own** (0.184.0): a mark of kind `MailLamp` in its `CompProperties_RadioMarks`, as the three stations in `Stations.xml` and `HF.xml` have. The building must draw in real time (`drawerType` `MapMeshAndRealTime`).
- **How a town's researcher writes** (0.160.0) is a `Phobos.Radio.JointMannerDef`: a `label`, a `commonality`, and `words`, a rule pack with their `opening`, `remark` and `closing`. The
  lines may use the round's facts (`[project]`, `[colonist]` and others) and ask about them (`trust==2`, `slow==true`); the Def's summary in the source lists both. Give six openings and six
  closings for each trust. `elder` (0.168.0) keeps a manner to towns with no radio, whose researchers have no other. A line may also ask `way==mail`, `way==voice` or `way==road` (how the round
  went), `elder==true`, and `hasVisitor==true` with the fact `[visitor]` (who sat with them). **A line that speaks of satellites must ask `sky==true`** (from 0.175.0: it came by mail, and a satellite carried it; before, `way==mail`), and one that speaks of a station or an operator
  `elder==false`. **From 0.171.0 a manner needs three parts more**: `hello` (they write first), `quiet` (they ask whether anybody is there; it may use `[time]`) and `shut` (they close the file), three lines
  of each at least. A letter may now bring no notes, only thanks, so **a line that speaks of notes or papers must ask `notes==true`**. With it come `first` (they ask of their own accord), `favour` (thanks
  for that), `stood` and `ours` (figures that did not agree: let stand, or the colony's were right). **What a round is worth** and the rest of its figures are `jointWork`, `jointResearchGoodwillLeast`, `jointResearchGoodwill` and
  `jointBenchHoursADay` in `RadioRulesDef`. By voice and by road (0.168.0) they are `voiceMostWork` and `voicePointsPerHour` in `jointWork`, and `jointRoadTiles`, `jointElderMostTech` and
  `jointVisitorLearning`. What a town does of its own accord (0.171.0) is `disagreeChance`, `nextShare`, `favourHours`, `favourTrust`, `quietWarnDays`, `quietCloseDays`, `quietPatient` and `quietTrust` in
  `jointWork`, and `jointWritesDays`, `jointFavourGoodwill` and `jointQuietGoodwill`.
- **What a researcher says on the research net** (0.176.0) is a manner's `netWords`, a rule pack with any of `goodEvening`, `hello`, `remark`, `wanted`, `answer` and `goodNight`. It may be left out: the lines
  anybody may say (`PhobosRadio_NetWords`) do by themselves. The comment at the top of `JointNet.xml` lists the facts and questions. When it is on and who is heard are `jointNetHour` (below nought for
  never), `jointNetEveryDays`, `jointNetTried`, `jointNetMostTowns`, `jointNetCallChance` and `jointNetLearning` in `RadioRulesDef`; what answering a call is worth is `nextShare` in `jointWork`.
- **A field of research** (0.161.0) is a `Phobos.Radio.JointFieldDef`. Its `tests` are what puts a project in it: each has any of `kinds` (`Plant`, `Food`, `Medicine`, `Drug`, `BodyPart`,
  `Surgery`, `Weapon`, `Turret`, `Apparel`, `Power`, `Bench`, `Floor`, `Vehicle`), `categories`, `designations` (architect tabs), `words` (the beginnings of words in a name) and a `weight`.
  Everything a project unlocks goes by every field's tests and the highest sum wins; only where nothing it unlocks says anything do the `words` look at the project's own name and its tab's.
  `commonality`, `cold`, `hot`, `coast`, `hills`, `fertile` and `leastTech` say which towns are good at it; `figure` (`Curve`, `Bars`, `Scatter`), `measures` and `against` are for its papers'
  figures. **To see where every project of your list went**, use the dev action **Joint research: log every project's field**. What a field adds is `fieldShare` and `interestShare` in `jointWork`.
  **`projects`** (0.382.0) pins research by name to a field, whatever it unlocks: every project of the game and its expansions is pinned, and a mod may pin its own with a patch. A project that
  neither a pin nor its own unlocks place takes the field most of its neighbours in the tree are in, then its tab's where four in ten of that tab share one; the dev action marks each such project.
  **A project above every town in the world** (0.382.0) may be shared with the towns of the most advanced factions there are, for `jointBeyondShare` of their share, in `RadioRulesDef`.
- **What a town asks for in return** (0.165.0) is a `Phobos.Radio.JointAskDef` (`JointAsks.xml`). Its `workerClass` says what counts: `JointAskBench`, `JointAskWatch` (a log: each hour counts
  while a station works and any one of `things`, by defName, has power; with none listed, the station alone), `JointAskWeather`, `JointAskRadar`, `JointAskSoundings`, `JointAskPicture`,
  `JointAskSamples`, or a `JointAskWorker` of your own. **A new kind of log needs no code.** `fields` are those it suits, `leastHoursSaved` the least the notes must have saved for it to be asked,
  `patience` how many rounds still go while it waits, `kilobytes` its size on the way up, and `hours` the most a log is kept; samples use `worth`, `most` and `mostTiles`. It needs four texts and
  two rule packs: `words` (lines for `ask`, with `[asked]` and `[count]`) and `thanks` (lines for `thanks`, with `[gave]`, and `[helper]` and `[noted]` where a line asks for them). A field's
  `samples` are the categories a town good at it asks for, and its `helperSkill` (`Medicine` or `Construction`) whose help by radio gets better; by how much is `helperLevels` and
  `helperMostLevels` in `jointWork`, and what saying no costs is `jointAskRefusedGoodwill` in `RadioRulesDef`.
  `needsRadio` (0.168.0) keeps it to towns with a radio, and off a round that is read out.
  `firstCommonality` (0.171.0) is how often it is asked for when a town writes first, as `commonality` unless given. Lines for `ask` that speak of a return, or of papers that came with the letter, must ask
  `first==false`, and some must be left that do not. `metText` no longer says how it goes to the town: the code adds that. Two more workers came with it: `JointAskCheck` (the work run again) and
  `JointAskLesson` (something to be taught), and a worker's `Done` may say what came of it.
  **Changed for letters:** a manner's lines use `[asked]` where they used `[hours]`.
- **What a joint paper says** (0.161.0) is the rule pack `PhobosRadio_JointPaperWords`, with `r_title` and `r_summary`; the comment at the top of `JointPapers.xml` lists its facts and questions.
  When papers are written, and how near counts as together, are `jointPaperFindingsAt`, `jointPaperMethodAt` and `paperReachCells` in `RadioRulesDef`; a paper's start and reading time, and a
  folder's room, are on the two things' book comps (`startPart`, `readHours`, `room`). Every building of the game's bookcase class gets the **Papers** button by itself.
- **A kind of mail between the player's own homes** (0.153.0) is the same Def with `betweenHomes`: by microwave where links join the homes, else by satellite. `oneWay` means no
  answer comes back; `printCosts` is what printing it takes, any one of them; `sendingTakesIt` means the thing itself goes. Its worker gives the things to choose from (`Choices`),
  makes what crosses (`Pack`), and acts when it is there (`Reached`, with `HomePrinting.Take` for a thing to print) or answered (`AnsweredHome`). Shipped ones:
  `HomeDataLetter`, `HomeDataPicture`, `HomeDataBook`, `HomeDataLesson`, `HomeDataDrawings`.
- **How much a recorded lesson teaches** is `BookOutcomeProperties_RecordedLesson` on `PhobosRadio_RecordedLesson`: `xpPerTick` and `studyHours`. The levels and hours of desk work are in
  `RadioRulesDef`: `lessonTeacherLevel`, `lessonRecordHours`, `drawingsMakerLevel`, `drawingsHours`, `dataPrintHours`.
- **A satellite that carries mail**: its item's `Phobos.Radio.Services.PhobosSatellitePayload` names a `mailRadio` (a ThingDef with a radio and its
  `modems`) and `memoryMegabytes`; `relaysCalls` false makes it carry mail alone. The silo's fuel filter lists what it can launch.
- One `Phobos.Radio.RadioRulesDef`: the tuning values, including coverage's limits.
- `Phobos.Radio.ChannelKindDef` (0.8.0): a kind of channel use, with a `label`, a `mode` and an `order` (lower is served first
  when channels are short), and `preempts` (0.9.0: when every station it reaches is full, it takes channels from the kinds
  served after it that do not pre-empt, the weakest first and no more than it needs). Kinds fill blocks of channels of their
  own and are listed apart on the station. Ours: `PhobosRadio_KindVehicleControl` (pre-empts), `PhobosRadio_KindVehiclePicture`
  and `PhobosRadio_KindLocalVoice`. Add one for a new use of the radio rather than a second system of frequencies.
  Its colour on a station's Net tab is the mod extension `Phobos.Radio.ChannelKindLook` (0.143.0), a `color`; pale blue without one.
  `PhobosRadio_KindRoadPicture` (0.181.0, order 95) is a road camera's picture while somebody watches it: `PictureHolds` names its station to the net, and `RelayNodes.HoldPicture` holds its channels at relays.
  `PhobosRadio_KindData` (0.150.0) only names and colours the channels data holds: the ledger never serves it, because data has what the calls leave
  (`Phobos.Radio.Services.DataChannels`: `Now` gives the room, `Note` says what was used).
- `Phobos.Radio.RadioFittingDef` (0.10.0): a radio fitted to something that wears none, its `radio` the comp's figures as on any
  radio. Ours: `PhobosRadio_FittingVehicleControl`. With Vehicle Framework, a vehicle def names one with the tie-in's
  `Phobos.Radio.Vehicles.VehicleRadioFitting` extension (`fitting`, and `upgradeNode`, the key of the node that fits it; empty
  for always fitted), and every vehicle of it is built with that radio.
- `Phobos.Radio.Services.CarriedRadios` (0.10.0): the net counts a radio comp on any spawned pawn of the colony that is not a
  person. Register an `ICarriedRadioRule` to say what yours does: `Off`, `StandingBy` (links shown, no channel asked) or `InUse`;
  with no rule answering it is in use.
- `Phobos.Radio.CompProperties_Radio`, on any apparel or building; its `modems` (0.142.0) are data modems built in, and `relayOnly` marks one
  that passes calls on and has none; its `channelKind` (0.8.0) names its kind, local voice when
  empty; a station's `channels` (0.7.0) is how many 25 kHz channels it
  brings to the ledger (`RadioRulesDef.channelWidthHz`); a mode takes as many as its `bandwidthHz` needs, and radios share one by
  turns as its `dutyCycle` allows.
- `Phobos.Radio.CompProperties_Antenna` plus `Phobos.Radio.CompProperties_FeedlinePort`, on an antenna building.
- **An antenna that looks up** (0.155.0) is the same comp with `skyGainDbi`, its gain toward the sky with round (circular) waves; `gainDbi` is then what it hears along the ground,
  and `skyEdgeLossDb` how much less it hears at the horizon than overhead (0 for one that is turned to what it hears). It needs open sky. **One such Def in the game switches
  hearing by height on for every antenna**, unless the player's data speed is *One speed*: an upright antenna then follows ITU-R F.1336-5's pattern for its `gainDbi`
  (`Phobos.Radio.Physics.SkyAntennaRule`). **Since 0.163.0 the mod has such antennas itself, so the rule is always on.** A radio with an antenna of its own for the sky, as an aircraft's, takes `skyGainDbi` on `CompProperties_Radio`.
- **Gear for the sky that is carried** (0.169.0). `skyAtRest` beside `skyGainDbi` on a radio says that antenna is set up by hand: it counts in a caravan that has stopped, or for a wearer standing
  still in the open. `Phobos.Radio.Services.SkyGearExtension` (`gainDbi`, `circular`, `noiseFigureDb`, and from 0.183.0 `edgeLossDb` for one that lies flat and is never turned: how much less it hears at the horizon than overhead) on an **item** makes it an antenna to point by hand, for a hand-held in the same inventory
  or caravan; on a **vehicle fitting** that grants `RadioSatelliteDome` it makes the fitting a dome for the vehicle's dual-band radio.
  Give such a fitting a `Phobos.VehicleSystems.PhobosFittingPictureExtension` too, so it shows on the vehicle.
- **A satellite whose dish opens in orbit** (0.183.0): `dish` on `Phobos.Radio.Services.PhobosSatellitePayload`, with `stuckChance`, `opensDays` (a range) and the `transponder`, `mailRadio` and `channels` that work
  until it opens. **Such a satellite is also what makes a plain hand-held on its bands count at a camp.** A new satellite item must be listed in the launch silo's `fuelFilter`. C# that reads a satellite asks
  `WorldObject_PhobosSatellite.Transponder`, `MailRadio` and `RelayChannels`, never its payload's own.
- **A satellite that maps the sky** (0.185.0): `telescope` on the same payload, with `dishMetres`, `systemNoiseK`, `shareSeen`, `hoursPerStrip`, `mostLooks` and `kilobytesPerStrip`. Its `mailRadio` and `memoryMegabytes`
  then serve its strips, and it carries no mail (`CarriesData` and not `CarriesMail`). Looks by different telescopes add, each worth its time over its noise squared (`Phobos.Radio.Physics.SkySurveyRule`). **Half the noise is
  a quarter of the time**, and a quieter telescope finds clouds ours never does. The names finders give are the `RulePackDef` `PhobosRadio_SkyNames` (roots `r_cloud` and `r_galaxy`, with the fact `[finder]`); points and bench
  time are `sky...` figures on the rules Def. Dev actions: **Sky map: put a telescope in orbit**, **bring 10 strips home**, **work out every strip (selected colonist)**.
- **A huge telescope** (0.193.0) is any building with `Phobos.Radio.CompProperties_Telescope` and `tickerType` Rare: `figures` (`litMetres`, `reachDegrees`, `topMHz`, `shieldDb`, `radarWatts`, `stowsAtKmh`), `clearSquare`, `sweeps` (it turns low, so nothing
  tall may stand in that square) and `radarDraw`. Give it the place worker `Phobos.Radio.PlaceWorker_Telescope`. What it hears follows from those figures (`Phobos.Radio.Physics.TelescopeRule`). Beside it a `CompProperties_SkyMount` points where it listens, and
  `CompProperties_BowlReceiver` draws a receiver hung over a bowl. With a `CompProperties_Antenna` it serves satellites too.
- **A valley of your own** is a `WorldObjectDef` on Vanilla Expanded Framework's `OutpostBase` with `Phobos.Radio.Services.PhobosValleyExtension`: the same `figures`, and `stages`, each with a `label`, a `cost`, `personDays` and a `picture`. **The code asks for the Def `PhobosRadio_ValleyTelescope`**, so patch that one.
- **A molecule of your own** is a `Phobos.Radio.SkyMoleculeDef`: its `notes` in MHz with how warm each stands in kelvin (below 0 for a dark one), its `chance` in a cloud, its `atoms` and `bonds` for the model, and `needles`, `five`, `thermometer` or `hands` where they fit. Which clouds hold it comes from the
  world's seed and its defName, so it moves none of the others.
- **Something else that falls** is a `Phobos.Radio.SkyFallDef`: `incidents` by defName, `namesWith` for parts of names, and `squareMetres`, what it shows a radar. A name that is not loaded is no error.
- **Something that hides on the world map and sends** (0.195.0) is a `Phobos.Radio.SkySenderDef`: `worldObjects` by defName, a `letterLabel`, a `letterText` with `{TELESCOPE}`, `{COUNT}` and `{KM}`, and a `movedMessage` with `{TELESCOPE}`. A telescope that works draws a ring round each.
- **An outpost whose people work out the valley's tapes** (0.195.0): add its defName to `astronomers` in the valley's extension. `astronomerTiles` is how near it must be.
- **How fast somebody works out a tape** (0.195.0) is the stat `PhobosRadio_TapeSpeed`, times their research speed. Give it from a gene, a trait, an expertise or gear.
- **The figures of play** are on the `Phobos.Radio.TelescopeRulesDef` `PhobosRadio_TelescopeRules`: points, hours, how many pulsars make a clock, the oven, the signal, guests. The names finders give are the `RulePackDef` `PhobosRadio_TelescopeNames` (roots `r_rock` and `r_odd`, with the fact `[finder]`).
  Dev buttons are on a selected telescope: **Fill tapes**, **Work out all tapes**, **Rock**, **Odd signal**, **Other mods**, **Somebody asks for hours**.
- `Phobos.Radio.CompProperties_SkyMount` (0.155.0) beside it turns and tilts the antenna across the sky: `headTexPath` (a picture pointing up, turned about its middle),
  `headDrawSize`, `headOffset` and `degreesPerTick`. With a power comp, it needs power to hear the sky. `tickerType` Rare.
- **A head drawn as a solid thing** (0.172.0): `parts` in place of `headTexPath`, a list of discs and rods the game turns, tilts and lays over each other. A place is `(right, up, ahead)` of where
  the head turns, in cells. A **Disc** has `at`, `width`, `texPath`, `backTexPath` (its picture from behind) and `frontOnly`; a **Rod** has `from`, `to`, `width`, `texPath` (its top at `to`) and
  `shortest`, the least share of its length it is drawn at. The satellite dish and the bounce array in `SkyGear.xml` are the examples. `followsBounces` points it at what the best bounce comes off.
- **`skyGainByBand`** (0.172.0) beside `skyGainDbi` gives a band a gain of its own toward the sky, as `gainByBand` does along the ground: a dish gathers far more on 70 cm than on 2 m.
- `Phobos.Radio.CompProperties_Amplifier` (`gainDb`, `ratedOutputWatts`, `lossDb`) plus `CompProperties_FeedlinePort` and a power
  comp, on an amplifier building (0.5.0): it counts for an antenna only when the cable path from the station passes through it.
- Three `DefModExtension`s:
  - `RadioObstructionExtension` (`lossDb` per crossing), on a stuff or building Def;
  - `RadioNoiseExtension` (`noiseDbmAt1m`, `radiusCells`, `noiseWhen` = PowerOn, Connected or Always, and `computerNoise`, true
    for a computer the setting *Radio terminals make radio noise* may silence), on a building Def. **Leave `radiusCells` out**: since 0.158.0 the
    noise is then counted to where it falls to a quiet receiver's own. Real equipment is limited to about -77 dBm (a home's) or -67 dBm (an
    industrial one's), so a level above those is a fault or a spark gap. `noiseDbmAt1m` is the noise in
    **12.5 kHz**, one voice channel; since 0.45.0 each mode hears it scaled to its own bandwidth (Morse 14 dB less, a picture 6 dB more);
  - `RadioCoaxExtension` (`lossDbPer100m` at `referenceMHz`), on a coax Def listed in the `PhobosRadio_FeedlineNet` pipe net.

**A machine with no tag** is judged by `PhobosRadio_MachineNoise` (`RadioMachineNoiseDef`, `Common/Defs/Radio/MachineNoise.xml`). Patch a rule into
its `function` list, where the first match decides, or your Architect tab into `groups`. A rule names a `comp`, a `thingClass` or `things` (defNames;
one from a mod that is not loaded is no error), and takes a `kind`, a `why` and, from 0.158.0, `mostWatts` (holds only up to that power) and `rest`:
`Mostly` (a door), `Unattended` (a bench with nobody at it) or `NoTarget` (a turret), when it counts a twentieth of its power.

**A station's `whistleCutDb`** (`CompProperties_Radio`, 0.158.0) is how much of computers' whistles its operator is spared; the radio terminal's is 15.
An upgrade can set the same figure (the notch filter), `noiseBlankerDb` (clicks), `noiseCancellerDb` (the one loudest source at the station's antenna) and
`chokeNoiseDb` (all the colony's noise, on HF, for a station with coax). An upgrade's figure replaces the building's own and is not added to it, so give `channels` the whole number.

`Common/Patches` shows how the vanilla materials and generators get theirs.

**Jammers** (0.45.0) join in C#, not XML, through D'thorga Framework's one list of emitters (since the 6 Dec 2026 round's slices 8 and
9, GAT7 and GAT5): register a source once at start-up with `Phobos.Framework.Emitters.EmitterList.Register(Func<Map, IEnumerable<Emitter>>)`,
or `EmitterList.RegisterWorld(Func<IEnumerable<Emitter>>)` for one in flight over the world map. Make a jammer with `Emitter.Jammer(centre,
jamRadius, faction, source, radioWatts, radioMHz)` or `Emitter.JammerOverhead(tile, radioWatts, radioMHz, heightMetres, source)`: where it
stands, its radar reach in cells (0 for radios only), its faction, the thing it is, the watts it sends out from an omnidirectional antenna
and the MHz ranges they cover (null for every band). An `Emitter` also says what it does (`EmitterUse`: talks, radar, jams, listens), its
antenna gain and whether it is on; only switched-on jammers are read so far. The same list blinds radars and our vehicles' radar and
warning receivers by its reach, so a jammer registers once for all of them. The radio reads a map's list about once a second, when it
takes its noise snapshot, hears each jammer from the cell under it, and spreads its power evenly over the bands whose centres its ranges
cover; its noise then falls off by free space with no radius, and enters each receiver through its antenna and cable. A source that throws
is left out until the next start. The player can switch the radio side off with *Jamming reaches radios*.

**A call sent off the map** (0.46.0) can ask whether it is jammed: `Phobos.Radio.Services.JammedCalls.Jammed(map, cell, out jammingDbm)`
says whether jamming at that cell drowns the far end's reply, by the rules Def's `callOutBand`, `callOutMode`, `callOutReplyDbm` and
`callOutNoiseFigureDb`. One lookup in the net's last noise snapshot. The Dead Man's Switch's uplinks use it (`Mods/DeadMansSwitch`).

**Upgrades** are D'thorga Framework's `Phobos.Framework.Upgrades.PhobosBuildingUpgradeDef` ([building
upgrades](../framework-modding.md#building-upgrades)): give the building `CompProperties_PhobosBuildingUpgrades` and set the
figures the radio reads, `heightMetres`, `gainDbi` and `antennaPreampDb` (0.155.0 on one that looks up, 0.167.0 on any) on an antenna and `noiseFigureReductionDb` and `channels` on a station.
**More figures for antennas (0.167.0)**: `gainAddedDb` is added to the gain on every band, where `gainDbi` replaces it; `uprightFeed` 1 lets a flat wire be fed as an upright, with a switch on
it; `reflectorWires` 1 lays wires beneath a flat wire, worth what the tile's ground makes them; `beamWidthDegrees`, `frontToBackDb` and `boomElements` are a `CompProperties_Yagi`'s beam, with
the longer head's picture on the comp (`longHeadTexPath`, `longHeadWidthCells`, `longPivot`), shown from five elements. `uprightWire` on `CompProperties_Antenna` says it is an upright wire with
a long wire across its top, so a taller mast makes it stronger. **The Upgrades window says what any of them does by the sky** by itself.
**More figures for stations (0.186.0)**: `speechProcessorDb` is taken off what the other end needs to follow this one's speech; `diversityDb` off what this one needs, where the sky carries the signal and two of its
antennas work the band; `harmonicFilter` 1, on an amplifier or a station, keeps its signal out of televisions; `standbySteadyWatts` is D'thorga Framework's, a source that never rests.
**The link beam (0.187.0)**: `linkBeamDbi` on an antenna with `Phobos.Radio.CompProperties_LinkBeam`, which has the beam's `halfPowerWidthDegrees` and `frontToBackDb`, and its sixteen pictures in
`texFolder` (00 north, then round by east), `drawCells` across and `heightCells` up (`raisedHeightCells` once `heightMetres` is above the antenna's own).
`Common/Defs/Radio/Upgrades.xml` has ours.

## Microwave dishes and bands

From 0.151.0. Both are XML only; `Phobos.Radio.Services.Backbone` finds them by what they carry.

- **A band** is a `BandDef` with `microwaveRadio`: a ThingDef that never stands on a map, with a `CompProperties_Radio` whose `bands` hold the band and whose `mode` has a `modem`.
  Its power and noise figure are the radio's; the antenna's gain is the dish's. A Def that gets this wrong is a config error. Rain on it is worked out from its `centreMHz`, up to
  24 GHz (above that the 24 GHz figures are used).
- **A dish** is a building with `Phobos.Radio.CompProperties_MicrowaveDish`: `diameterMetres` (its gain on every band follows), `heightMetres` (its own mount's; on a mast or a
  post theirs counts), and `headTexPath`, `headDrawSize` and `headOffset` for the turning head, drawn facing north. It must have a `minifiedDef`, as caravans carry it packed.
- **A dish's upgrades** (0.187.0) are the framework's, on a dish with `CompProperties_PhobosBuildingUpgrades`: `heightMetres` (at home only; the head then turns at `towerHeadOffset`), `microwaveWatts`
  in place of every ordinary band's own power, and `scatterSet` 1, which lets it work a band with `scatter`.
- **A laser on a dish** (0.194.0): an upgrade with `laserHead` 1, and `laserTexPath` on `CompProperties_MicrowaveDish`, a picture on the head's own canvas that is drawn over it and turns with it. The rules Def has `laserWatts`, `laserGlassMetres`,
  `laserSpreadMilliradians` and `laserOtherLossDb`. A link's `Light` says how it stands, and its speed is the light's while that is on.
- **A band past the horizon** (0.187.0) is a band with `microwaveRadio` and `<scatter>true</scatter>`. Its loss is the better of the direct way and ITU-R P.617-6's, both dishes need a `scatterSet`,
  and a dish at home draws `scatterDrawWatts` more while a link is set to it.
- **A place away from a map** that holds dishes implements `Phobos.Radio.Services.IDishSite`. Since 0.187.0 `TakeDish` takes the packed dish itself, and `PowersScatter` says whether it can run a troposcatter set.
- **The figures** are in `RadioRulesDef`: `backboneMaxHops` (12), `backboneRainMmPerRainRate` (25), `backboneRainCellKm` (10), `backboneAimHours` (1), `backboneRefitHours` (4) and
  `backboneDishesPerMast` (4).
- **A jammer that names no bands leaves microwave bands alone**, and no machine noise is counted on them.

## Lamps, needles and warning lights on a building

`Phobos.Radio.CompProperties_RadioMarks` lays small marks over a building's picture, without replacing the art: a transmit lamp that
lights while the transmitter is keyed, a meter needle that swings with its output, and a red warning light that flashes at night.
Our radio desk, the two amplifiers and the mast carry them.

**Gotchas first:**

- **Set `drawerType` to `MapMeshAndRealTime`.** The marks are drawn each frame, as the game's lamps are. The comp's load check
  refuses `MapMeshOnly`, and the game's `BuildingBase` sets `MapMeshOnly`, so a building made from it must override it.
- **The lamp and the needle need a station or an amplifier.** They read a `CompProperties_Radio` with `isStation` true on the same
  building, or a `CompProperties_Amplifier`. On any other building the lamp never lights and the needle rests.
- **The warning light needs nothing else.** It shows whenever the sky's glow is below 0.35 (dusk to dawn, authored), flashing on for
  30 ticks in every 90 (about 40 flashes a minute, authored). It does not check power.
- **Offsets are in cells from the building's centre**, x to the right and z up the screen, as the building faces north. A building
  that can be turned turns its marks with it.
- Colours are fixed in code (an orange-red lamp, a near-black needle, a red light with a faint glow); the XML cannot change them.

From our radio desk (`mods/PhobosRadioFramework/Common/Defs/ThingDefs/Stations.xml`), trimmed; the offsets were measured from its
picture:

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

How the needle moves: at rest it shows 4 % of its sweep. On a keyed station it flutters about three quarters, as a voice signal
would (authored). On an amplifier it shows the amplifier's output against its `ratedOutputWatts`. The sweep is 100 degrees.

## A turret worked from a radio station

`Phobos.Radio.CompProperties_RemoteTurret` makes a turret that fires only while a colonist at a radio station watches it through
its camera, and that colonist may aim it by hand. Our remote gun turret (`PhobosRadio_RemoteTurret`) is the shipped one. The comp has
no fields: naming it is all the XML it takes.

**Gotchas first:**

- **The comp does not hold fire by itself. The building's `thingClass` must be `Phobos.Radio.Building_PhobosRemoteTurret`**, a
  subclass of the game's `Building_TurretGun` that asks the comp before it looks for a target, bursts, or takes a forced target.
  The comp alone only registers the turret with the radio net and writes its inspect line.
- **Under Combat Extended, use `Phobos.Radio.CombatExtended.Building_PhobosRemoteTurretCE`** instead. That class lives in the radio's
  Combat Extended tie-in, which loads only with Combat Extended, so swap the class from a patch that loads only then, as our
  `Mods/CombatExtended/Common/Patches/RemoteTurret.xml` does.
- **It needs a way to a station.** Give it a `Phobos.Radio.CompProperties_FeedlinePort` on the `PhobosRadio_FeedlineNet` so coax can
  join it to a powered station; coax always comes first. A turret no coax reaches can use a radio of its own: a
  `Phobos.Radio.CompProperties_Radio` that is not a station, on the vehicle control kind. Without either, it never fires (unless the
  setting below is on).
- **"Watched" means a colonist works that station's console, and the turret has one of that operator's hands.** An operator has the
  rules Def's `vehiclesPerOperator` hands (2, authored); the station's driven vehicles take theirs first, then its turrets in order.
  While enemies are about, a station with turrets and nobody at its console asks for an operator.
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

`CompProperties_RemoteTurret` has no fields. The hands per operator are the rules Def's (`Phobos.Radio.RadioRulesDef`,
`vehiclesPerOperator`). Without enemies about, a turret's own radio stands by: its link is worked out and shown, but it holds no
channel. A remote gun on a vehicle is a different thing: see [Remote guns](../vehicle-features-modding.md#remote-guns).

## Advice by radio

`Phobos.Radio.RadioAdviceDef` is one kind of help a more skilled colonist can give over the radio: talking another through tending,
surgery, a vehicle repair or trade talks. The carer works at a lifted skill level while the call lasts, usually a little slower, and
learns the skill faster. Each kind is a Def, so a new one is data.

**Gotchas first:**

- **`skill`, `act` and `actLabel` are required**; the Def's load check names any that are missing.
- **The lift is D'thorga Framework's skill lift.** `liftedStats` and `slowedStats` are lifted for the pair of `skill` and `act`. A
  lifted stat counts its factors for `skill` at the lifted level, and only the game's own two kinds of skill factor are read (a base
  plus a bonus a level, and a value for each level); a stat whose skill factor is another mod's own kind is left unchanged.
- **A new `act` name works for jobs on a map.** A call opens when a colonist starts one of `jobs`, and the lift holds while that call
  is live. Lifts before a job starts (`gate`) and on the road (a convoy's tend or repair) come only where D'thorga Framework asks for
  that act by name: `Tend`, `Surgery`, `Trade` and `PhobosVehicleRepair`. A name of your own has no road or gate use unless C# asks
  for it.
- **Both people need radio touch.** On a map, the carer must be served by one of that map's stations (a worn hand-held in touch, for
  example), and the adviser must have a hand-held in touch or sit at a station's desk. The worse of the two links decides the share.
- **`fromFactions` only works for Medicine and Construction.** Another faction has a doctor and a mechanic and nobody else. It also
  needs the player's setting **Other factions' doctors and mechanics give advice by radio** to be on.
- **`aidShare` and `pictureShare` must be above 0** when `aid` or `pictureAid` is named; the load check says so.

How much it lifts: on a clean or workable link the carer closes half the gap to the adviser's level; on a marginal link a quarter
(the rules Def's `adviceShareSolid` 0.5 and `adviceShareMarginal` 0.25, the owner's figures). The aids add their shares to that, up to
the whole gap, rounded down to a whole level. From 0.177.0 this is for the player's simpler two choices; on the default the share follows the words that
get through, from `adviceShareSolid` on a clear line to about two thirds of it on the weakest. Slowed stats are multiplied by `adviceWorkSpeedFactor`, 0.77 (authored). A call held
by Morse counts as marginal at best.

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
authored. The design is in [radio advice and relays](../development/radio-advice-and-relays.md#radio-advice).

## Far-end radios for the world map's cover picture

`Phobos.Radio.RadioCoverKindDef` is one choice in the menu of the world map's cover picture. Select a place with a radio, pick a kind,
and the picture shows where a radio of that kind could reach it from. Each kind stands for a radio a real contact between tiles uses,
so the picture runs on that radio's own figures. The Def only says which radio, and what differs from it.

**Gotchas first:**

- **Name a radio, through `fitting` or `radioThing`.** A Def with neither fails its load check. A `radioThing` must carry a
  `Phobos.Radio.CompProperties_Radio`, with at least one band and a mode (or give the Def a `mode`).
- **It is a picture only.** It changes no contact; real contacts are worked out by the link budget as always.
- **Our `PhobosRadioCover_VehicleMast` has its height set in code** at start-up, from D'thorga Framework's convoy mast figure. The 10
  in its XML is that figure written out, so a patch to it is overwritten.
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

The `label` is what the menu and the button show. The design is in [the world coverage record](../development/radio-world-coverage.md).

## The dual-band radio on vehicles

With Vehicle Framework, the dual-band radio fitting (`PhobosFitting_DualBandRadio`) passes calls on: a colonist's hand-held on a map
where no station of theirs serves them (a camp, a ruin, a fight away from home) talks to the vehicle on the same map, and the vehicle
sends the call on at once over VHF between tiles, through any relay, toward home. This is cross-band repeat, as many real dual-band
sets do. Advice by radio uses it. `Phobos.Radio.Vehicles.CompProperties_PhobosCrossBand` is only the vehicle's inspect line that
names whose calls it is passing on.

**Gotchas first:**

- **You never need to write `CompProperties_PhobosCrossBand`.** At start-up it is added to every `VehicleDef` that has D'thorga
  Framework's systems comp, `CompProperties_PhobosVehicleSystems`. Writing it yourself does no harm: a Def that already has it is
  skipped. It has no fields.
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

`CompProperties_PhobosCrossBand` has no fields. To give your own vehicle the bay, see [A fitting for your own
vehicle](../vehicle-systems-modding.md#a-fitting-for-your-own-vehicle) and [Part roles](../vehicle-systems-modding.md#part-roles).

---

## A radar that sees over the horizon (Radio 0.200.0)

Two kinds of place on the world map, founded by a caravan. Everything is in XML; [the design](../development/radio-over-the-horizon.md) says where the figures come from.

- **`Phobos.Radio.OverHorizonRulesDef`** (one, `PhobosRadio_OverHorizonRules`): power and gains in dB, the nearest and farthest kilometres, the width of its quarter, how far apart the halves stand, the longest warning in hours; and from 0.202.0 its noise on HF in dB (`noiseInViewDb`, `noiseElsewhereDb`, `noiseNearDb`, `noiseNearTiles`), how often towns write or send dots back (`complaintDays`, `dotsDays`, 0 for never), `movesOffChance` and `movedOffHours`. From 0.205.0 its jobs: `jobChangeHours`, and for the HF bands `clearChannelDb`, `bandsHoursAhead` and `bandsMostPlaces`.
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
- **A convoy's crew counts as people at the site** by D'thorga Framework's `CaravanHands.All` and `CaravanTravel` (from 0.206.0; `RadarSites.Aboard` and `RadarSites.Driving` before).
- **A finished site takes from a [power line](../framework-modding.md#power-lines-across-the-world-map-framework-04550)** what every other source leaves it short of `fullWatts` (from 0.206.0).
- **Stages are the Framework's** (from 0.210.0): `Phobos.Framework.WorldMap.SiteStage`. The fields are the same.

## Dev actions

With dev mode on, under **Actions → Phobos Radio**: log the selected pawns' sheets, log the noise at a cell, recompute the net
now, and time one whole coverage pass of the selected station or antenna (it pauses the game while it runs). For joint research: gather
a round's bench work at once, write sample letters of every manner to the log, list every project's field, make sample papers
at a cell, have every town worked with ask for a kind you choose, meet what they ask, and
finish what every round by road or by voice is doing now. From 0.171.0 also: have a town write first, have every
town that waits for the colony tire of it (once to ask, once more to close the file), and have notes disagree whenever they can. From 0.176.0
also: have the research net now, where a town asks for somebody to work with if one could.
From 0.200.0 also: **Over-the-horizon radar: both sites behind this home** (finished, with full power, looking at the nearest enemy town). With dev mode on a site has buttons of its own: finish this stage, full power, a drop
raid from there, and raiders find it. From 0.202.0 a sender also has: worn to 50% or 20%, somebody writes of its noise, and dots sent back. From 0.205.0 a receiver that changes its job also has: job changed now.
From 0.221.0 also: **Tapes: one from everybody** (for the selected colonists), **Tapes: fill to 240** (a test colony only: for a recording of the worst case), **Care: break down now**, **Tapes: finish those playing,
forget waits**, and **Tapes: rest them 10 days**. **Tapes: fill to 240** fills a tape shelf where there is one with room (0.223.0). From 0.222.0 also: **Care: a counsellor's answer now** (for the selected colonists: a letter, a voice or a video, for now or for a bad day), **Care: look now who needs a letter** and **Care: make them low** (0.224.0), **Friends by letter** (0.225.0: one now, a letter now, closer, hurry what waits, log sample letters, fill to the caps), **Frenemies** (0.226.0: two selected colonists, a note now, what two selected think, log sample notes), and **Care: log sample
letters**, one in every state.

## Rebuilding

```text
python scripts/deploy.py --build --apply PhobosRadioFramework   (with RimWorld closed)
```

See [building, testing and deploying](../development/building.md).

## Checks done

- 4 and 5 Nov 2026: a native 1.7 build beside the 1.6 one, against Vanilla Expanded Framework's PipeSystem for each version; named
  placeholders in messages. Not loaded in the game on either version. (1.6 was retired on 8 Nov 2026: the mod is 1.7 only.)
- 19 Oct 2026: built with 0 warnings against RimWorld 1.6.4871 and PipeSystem 1.0.1.0; the 25 physics unit tests passed; every XML
  file parsed, and every Def reference, texture path and string key resolved; the mod folder passed `scripts/check-mod-layout.py`.
  Deployed to the owner's Mods folder.
- **Later versions' checks** are in [the changelog](../../mods/PhobosRadioFramework/CHANGELOG.md).

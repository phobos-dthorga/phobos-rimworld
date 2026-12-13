# D'thorga Framework changelog

Maintained from 4 November 2026. Draft entries record preparation, not Steam publication; nothing is published yet.

## [Unreleased]

## [0.662.1] - 2026-12-13 - Draft

No setting is new or changed.

### Fixed

- **The helpers' shuttle lands turned where it only fits that way** (the owner's answer "Make all fifteen turn", 13 Dec 2026): it lands as
  before where there is room, and otherwise lies north to south, so a gap three cells wide takes it too. It leaves facing the way it landed.
- **The fuel pump turns**: press the rotate key while placing it. Its charging cable turns with it.
- **An upgrade's picture can follow a building drawn standing up** (for modders: the new picture class
  Phobos.Framework.Buildings.Graphic_PhobosUpright). Facing east or west the picture lies on its side; facing south it is drawn as facing
  north, so it is never upside down, as the QSL wall is. Looks with turns set follow it.

### Save compatibility

- Safe both ways. Pumps already built face north and stay as they are; a shuttle already on the ground stays as it landed.

## [0.662.0] - 2026-12-13 - Draft

One setting's description is changed; its default is not (below).

### Added

- **A town's missiles can be knocked out on its map.** With D'thorga Radio Framework's batteries standing there, destroy the radar of
  the town's own battery and its missiles fire at nothing that flies past on the world map, until the town puts up another in about
  60 days, as long as a radar station takes. A letter says so, and a save keeps it.

### Changed

- **"Enemy air defences fire at your aircraft" now covers the towns' own maps too** (Gameplay settings, off by default as before). Its
  description says so: their batteries stand on those maps and fire at your aircraft in the air over them.

### Save compatibility

- Safe both ways. An older version ignores the record of knocked-out towns, and their missiles stand again at once.

## [0.661.1] - 2026-12-13 - Draft

No setting is new or changed.

### Fixed

Each of these was forgotten by a save, so a load quietly put it back. Found by the new check that every field a saving class holds
is saved (the gate review's item 7), which read 361 such fields across our mods; these were the ones a load really lost.

- **A plant's care keeps the work done on it over a load.** Care work partway through started again from nothing, and its bar with it.
- **Messages and letters keep their wait over a load**, on vehicles and on building machines: the same stage's message (6 hours) or
  letter (48 hours) could come again straight after a load, as could a slipping belt's.
- **A standby battery's warnings come once over a load**: "on battery", "low" and "freezing" were given again after loading in an
  outage, and its inspect text lost "on battery" until its next step.
- **A crew water tank says it is low once**, and a bulk store warns once of an order to take it down, not again after a load.
- **A drill rig keeps its work toward the next unit it pipes**, and its bar, over a load.
- **An aircraft over enemy skies is tested from where it last was**, not only from where it stands after a load, so a stretch flown
  just before a save is still tested against the sites below it.

### Save compatibility

- Safe both ways. A save from before loads as before; an older version ignores the new entries.

## [0.661.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A home's store can join its disks into an array** (the computers kit's CK37; your cards of 13 Dec 2026). The rack that is the
  home's store gains a Disks button: separate disks, mirrored, striped with a check, or striped only, each greyed with its reason until
  researched or while there are too few disks. The store's pane says what its disks can lose, and a mirrored or checked array fills a new
  disk by itself after a failure. [How it works](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#disk-arrays-as-built-framework-0661).

### Changed

- **A store's disk that fails now loses the files on it** (CK8; your card "Loses its files"). Until now its files only went back to
  waiting at the radio station, so a disk failure cost nothing. Separate disks lose what was on the failed one, an array that cannot
  spare a disk loses everything, and a notice of the new kind "home's store disks" says what went. A letter still waiting on an answer
  is never lost. Disks still wear only while "Parts of working machines wear" is on, and a disk taken out by hand loses nothing.

### For modders

- **A file's kind answers a lost disk**: IDataFileSource gains Lose, which deletes even a kept file unless the game still needs it
  (by default, as Drop). A computer chassis may name arraysResearch, the project that opens its store's arrays.

### Save compatibility

- Safe to add mid-game. An older save's store keeps separate disks, as before.

## [0.660.0] - 2026-12-13 - Draft

No setting is new or changed.

### For modders

- **A colony run for the tools.** The tools' game runs gain a kind, colony: with our mods alone, the game starts a new colony as its
  own dev quick test does, runs it half an in-game day at full speed, saves it, loads it again and runs an hour more, then closes
  itself. The start-up run stops at the main menu, so a fault that only a new game, a ticking map or a save and load meets went
  unseen; satellite mail's failure in every new colony (Radio Framework 0.450.1) was one. A step it could not take is logged as an
  error, and what each step took goes into the run's run.json. Players never meet it: it runs only when the game is started with
  the run argument, on a data folder of its own.

## [0.659.2] - 2026-12-13 - Draft

No setting is new or changed.

### Fixed

- **The bay trips setting's "Broken, or bay-only work" explanation reads plainly.** It said a part fitted at the bay "goes in in
  better condition", which reads as a slip; it now says the part starts in better condition. Found by the new words check in the
  gate, which fails on a word twice in a row.

## [0.659.1] - 2026-12-13 - Draft

No setting is new or changed.

### Fixed

- **The game's clock is read safely while there is no game.** Eleven places that asked the game's clock or letter stack with a check
  that could never work (the game's own shortcut fails before the check is reached when no game exists) now go through one safe
  reader. None was known to fail in play; the same mistake in the Radio Framework broke satellite mail in new colonies (Radio 0.450.1).

### For modders

- GameNow.Ticks, GameNow.TicksAbs and GameNow.Letters read the clock and letter stack, answering a default while no game exists. A
  code guard now refuses Find.TickManager?. and the like for the 23 Find getters that have no null check of their own.

## [0.659.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Computers share work by themselves** (your card of 13 Dec 2026, "Automatic"). A computer with no job of its own joins a job running on
  another computer on the same data network, adding nine tenths of its own speed at it, and leaves the moment it gets a job of its own. The
  job's pane says how many share it, and the sharer's says what it shares. Sharing comes before Help research when idle, and a sharing
  computer draws its whole power and warms its room as if the job were its own.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#shared-work-as-built-framework-0659))

### For modders

- CompPhobosComputerJobs gains Sharing, Helping and SharedRateOf; ComputerJobRule gains SharedShare and Shared.

## [0.658.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Once the move off RimPacts carries its wars, ours counts** (the move's third step, MV4 and MV5). From then on our list says who is at war
  and our World War says who holds an occupied town, even while RimPacts is still loaded, so nothing is read from two places. Before the move,
  RimPacts' lists count as they did.
- **A record of the colony's old treaties** (your card of 13 Dec 2026, "Kept as a record"): what each was, with whom, when it began and when it
  would have ended, saved as plain facts that outlive the mod that made them.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/client-states-wars-diplomacy.md#slice-4-as-built))

### For modders

- GameComponent_PhobosWars gains CarriedFromRimPacts, MarkCarriedFromRimPacts, Treaties and Record, and PhobosTreatyRecord holds one treaty.

## [0.657.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Launch trails linger in cold, wet air** (your answer of 13 Dec 2026: "Cold, humid air: longer trails"). A launch's smoke column and ground
  cloud last longer the colder and wetter the air, as an exhaust's water vapour condenses like breath on a winter morning: nothing longer at
  10 °C or warmer, up to about twice as long for hydrogen's trail at -20 °C in saturated air. Every figure is authored.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#trails-in-cold-wet-air-13-dec-2026))

## [0.656.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A machine mind's restraint, and a keeper's watch** (your cards of 13 Dec 2026, "a colonist keeps watch", like a warden). A mind fitted in a
  computer has a restraint on the machine's own readings, which falls over a month of running unwatched and warns at a half and a quarter; a
  colonist doing research sits with it for two hours and raises it by their Intellectual skill. It happens only where a mod gives its minds a
  risk: D'thorga Radio Framework's rogue persona core, behind its own setting. A computer can also be stopped for a while, and a part lost
  where it stands. For modders: MindRule, ComputerMinds and its Unrest switch.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#the-rogue-persona-core-as-built-framework-0656))

## [0.655.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A night launch lights the ground** (your answer of 13 Dec 2026: "Night glow lights ground"). At night, a launch's flame lights the
  ground round its launcher for a few seconds through the game's own light, in the flame's colour, dimming once before it goes out. By day,
  or under a roof, nothing is lit. Every figure is authored; the kit's own two launches light it too. For modders: the look's groundLight
  and groundLightTicks.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#night-glow-on-the-ground-13-dec-2026))

## [0.654.0] - 2026-12-13 - Draft

No setting is new or changed.

### Fixed

- **Factions on opposite sides of RimPacts' World War count as at war with each other**, not only its two leaders. RimPacts keeps every
  other member's side apart from its list of wars, so caravans, ships and the economy took most of the two blocs for neighbours at peace.

### Added

- **For modders: which side of RimPacts' World War a faction is on**, read by name like the rest of RimPacts, as
  FactionWars.RimPactsWorldWarSide.

## [0.653.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A mind as a computer part** (your cards of 13 Dec 2026: "A new part, Mind" and "Jobs marked for a mind"). The computers kit has a new
  part role, the mind, with its own slots in a chassis, and a kind of job can say a mind helps it: a machine with a mind fitted runs that
  work its mind's times faster. A part found rather than made can wait for research before it may be fitted, shown greyed with its reason.
  For modders: mindMultiplier and fitResearch on a part, minds on a chassis, mind on a kind of job.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#the-persona-core-analyst-as-built-framework-0653))

## [0.652.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Coasters carry real cargo** (your cards of 13 Dec 2026: "Figures, made at meeting", "Hardship first, prices later"). A coaster's hold is
  goods worth so much in food, raw goods, made goods, medicine and weapons, loaded from what her port can spare, and her panel says what she
  carries. Her goods are made from it the first time anyone trades with her, boards her or she calls at your jetty, and what she sells or buys
  there is what she carries on. A ship lost or taken costs her port what she really carried.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/living-region.md#traffic-at-sea-cargo-slice-i1-as-built-radio-04400))

### For modders

- CargoRule and CargoManifest (game-free, tested): a port's hold, a port's need, the order a ship chooses ports in, and food landed as
  recovery. SeaCargo makes goods from a manifest and counts things back into one. The road traveller's MakeGoods is a virtual, and its
  trader's GoodsMade says whether its goods exist yet. The economy gains the cause FedBySea, a quadrum's fedBySea and the figure
  seaFoodRecovery (0.5).

### Save compatibility

- Safe to add to a running game. Ships already at sea keep the ordinary stock; ships that set out afterwards carry cargo. A town's saved line
  gains one field, which an older line reads as nothing.

## [0.651.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Flames and smoke by propellant** (your answer of 13 Dec 2026: "Propellant chemistry"). What a motor burns now sets the colour of its
  flame and smoke: an aluminised solid burns white-yellow with thick white smoke, kerosene and oxygen orange with a green igniter flash and
  a dark puff as it starts, hydrogen and oxygen an almost unseen blue flame and steam, and hypergolics a pale flame with a reddish-brown
  puff. In humid air, rain or on wet ground, smoke that takes up water grows thicker. The game has no humidity, so it is judged from the
  climate's rainfall, the rain and the ground; every figure is authored. The kit's own two launches burn the solid. For modders:
  PhobosPropellantDef, and a look's propellant.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#propellants-13-dec-2026))

## [0.650.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Coasters in trouble at sea.** In a sea above what she was made for, a coaster may break down (a Pan-Pan: drifting, riding it out if the sea
  eases) or take water (a Mayday: afloat for 6 to 36 hours, less the worse the sea). A convoy of your boats on her tile can take off her crew,
  who are landed at your colony or a friendly town for their side's goodwill; stand by her, taking her crew off if she sinks; or take her in
  tow at half its pace, the line parting in too rough a sea. Bring her in and her side pays a salvage award of 15% to 50% of her hull and
  cargo. If your boats were near and did not come, and she survives, her side thinks less of you.

### Save compatibility

- Safe to add to a running game.

## [0.649.0] - 2026-12-13 - Draft

No setting is new or changed. Each computer has its own **Help research when idle** switch, which starts off.

### Added

- **Computers do jobs, one at a time** (your cards of 13 Dec 2026; the computers kit's slice 7, first step). A computer has a queue: its
  pane says what it is working on, how far along, how long is left, and why it is slow. A job short of memory runs at a quarter of its
  speed, and you are told once. Add a job and Queue (run first, or cancel) are its buttons; the first kinds of job come in the next step.
  For modders: PhobosComputerJobDef and ComputerJobWorker.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#jobs-and-research-help-as-built-framework-0649))
- **Computers can help research when idle** (your card "Standing job, when idle"). With the switch on and nothing queued, a computer
  works your current project of the industrial age or later: 100 units of work make 5 points, reckoned as a researcher's are, until
  machines have done a quarter of that project, however many help. A notice says when their share is done.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#jobs-and-research-help-as-built-framework-0649))

### Changed

- **A computer at work draws its full power** (it was always idle until now, as your answer of 12 Dec 2026 had it until jobs came). It
  draws its parts' idle third with nothing to do, and their whole draw while a job runs, so a busy machine warms its room the more and
  its heat stages come into play. The fitting window's heat and chip figures are now those at work.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#jobs-and-research-help-as-built-framework-0649))

## [0.648.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **The gale warning names the coasters out on your waters.** When a harbour board warns of a gale, the alert also names each coaster you know
  of that is at sea within 6 tiles of that colony.

### Changed

- **A town held by another side sends no boat to call.** A town captured in a World War and held against its owner sends no trading boat to your
  jetty, and a coaster out of one is not the one who calls.

### Save compatibility

- Safe to add to a running game.

## [0.647.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A rocket's booster falls away** (your answer of 13 Dec 2026: "Booster falls away"). When a booster burns out, the rocket's picture
  becomes its upper stage, its flame moves up to the joint, a ring of gas marks the parting, and the booster falls back, tumbling and
  fading. Every figure is authored. For modders: the look's stageTexPath, stageNozzleBelow, boosterTexPath, boosterSize, boosterBelow and
  boosterFallTicks, with boosterTicks.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#the-booster-falls-away-13-dec-2026))

## [0.646.0] - 2026-12-13 - Draft

No setting is new or changed. How loud each kind of report is, you choose on the mailbox's Senders page in each game.

### Added

- **One notice layer for all** (your cards of 13 Dec 2026: "One notice layer for all", under the mail). Our systems can now tell you that
  something happened in one way, and you choose how loud each kind is on the mailbox's Senders page, as for anyone who writes: open by
  itself, a letter, the lamp, a line at the top of the screen, silent, or not kept. Each kind has its row there from the game's start,
  marked with the system it comes from. Kept ones wait in a new quiet reports folder. Replies to a click and the standing alerts stay as
  they were. For modders: PhobosNoticeKindDef and PhobosNotices.Send, and a notice on the shared model's message and letter effects.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/notices.md))
- **A line at the top of the screen, as a way mail tells you**: it does not pause the game, and the letter waits in the mail with no lamp.
  A routine report of the colony's own tells you this way until you choose otherwise.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/notices.md#the-rows))

### Changed

- **The computers kit's notices go through the layer**: the home's store full, a computer part worn, slowing or failed, and computers too
  hot. Each kind can now be quietened or turned off on the Senders page; until you choose, they come as a line at the top of the screen,
  as the store's did already.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/notices.md#as-built-framework-0646))

## [0.645.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Side jets as a missile turns** (your answer of 13 Dec 2026: "Side jets while turning"). While a missile the launch kit follows swings
  round sharply, small white puffs pulse at its nose and its tail on opposite sides, as attitude jets push a nose round. Every figure is
  authored. For modders: the look's sideJetSize, sideJetTurnDegrees and sideJetEveryTicks.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#side-jets-13-dec-2026))

## [0.644.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A missile's launch look can end in a burst** (your answer of 13 Dec 2026: "A bigger burst at a hit"): a flash, a glow, fireballs that
  carry on a little the way the missile flew, dark smoke balls that drift with the wind, and sparks, under the same smoke budget as a
  launch. Every figure is authored. For modders: the look's burst fields, and LaunchKit.Burst.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#a-burst-at-a-hit-13-dec-2026))

## [0.643.0] - 2026-12-13 - Draft

No setting is new or changed. When a home's store is full now covers copies waiting to be printed too.

### Added

- **A letter can show what it brought while its size is counted elsewhere** (the computers kit's CK13). For modders: sizeKeptApart on a
  message keeps its size off the home's store, for what came with it that is a file of its own, so nothing is counted twice.

## [0.642.0] - 2026-12-13 - Draft

No setting is new or changed.

### Changed

- **Launch smoke drifts with the wind** (your answer of 13 Dec 2026: "Go with wind drift"). Every puff of a launch, the column, the ground
  cloud and a missile's trail, leans slowly downwind, further the stronger the map's wind, and hangs still in a calm. The wind is the map's
  own: with Combat Extended, its wind direction, so smoke leans the same way as its bullets and fires. How fast it drifts is authored.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#smoke-in-the-wind-13-dec-2026))

## [0.641.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **How a war grows into a World War, as rules any mod can use**: who is drawn to a side (goodwill 75 or more, or allies; a faction drawn
  to both stays out), and when a war is a World War (its two sides rule more than two in five of the world's towns), with a seven-day
  prelude. Every figure is in the radio rules Def's worldWar.

## [0.640.0] - 2026-12-13 - Draft

A setting is new: **When a home's store is full** (Options, Mod settings, D'thorga Framework, General, under Machines with working
parts; default It waits at the radio station).

### Added

- **A server rack can be its home's store** (the computers kit's slice 6, second part; your cards of 13 Dec 2026, "A mark on any rack"
  and "Read anywhere"). Its Home's store button makes it the store; a home has one. The home's files come to it from the radio station
  over the data cable, oldest first, at the speed of the cable or its slowest disk, and its room is its working disks'. Its pane says
  the room in use, the files it holds, and what any others wait for. Without a store, or while it is off, everything is kept at the
  station, as before. One store a home, not a colony, since two homes have no cable between them. For modders: IDataFile is one shape
  for every file (a key, a label, a size, a kind, when it came, whether it is kept), IDataFileSource a kind of file a mod registers
  with DataFiles.Register, and holdsStore on a chassis makes a rack a store.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md#files-and-the-homes-store-as-built-framework-0640))
- **Mail with a size is a file of its home's**, so a home's store holds its letters, voice and video answers and joint research rounds.
  A pinned letter is kept, and a letter that asks you to choose is never lost to a full store.
- **The new setting When a home's store is full** (your answer, "Offer all three as settings, in the appropriate areas"): a new file
  waits at the radio station (the default), the oldest files are deleted with a message, or the new file is lost with a message. A
  file marked to keep waits instead of being lost or deleted.
- **A dev action, Computers: make the home's store full (test)**, so the full store can be tried without filling a disk with pictures.
  It lasts until the game is loaded again.

### Changed

- **The radio's transfer and memory sums are the computers kit's** (your card, "Unify": transfers, room in a memory, files as one
  record, satellite memory as a disk). For modders: TransferRule settles a transfer when asked and gives the slowest link's speed; the
  Radio's mail by microwave uses it. StoreRule makes room, warns when nearly full and answers a new file by the store's setting; a
  recon satellite's memory and a home's store both use it. A tick's game seconds are kept once, in TransferRule. Nothing the radio does
  changes by this.

## [0.639.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **The launch kit can follow a missile in flight** (your answer of 13 Dec 2026: "A moving play"). It lights the missile at its launcher,
  then draws the flame behind it, turned along its path, and lays its smoke trail along the way it flies until the motor burns out. The
  missile keeps its own flight. Ideas learnt from watching another mod's missiles fly, in our own code and figures, all authored. For
  modders: IPhobosLaunchCarrier is a flying thing the kit follows, and LaunchKit.Follow plays it.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#the-sam-on-the-kit-13-dec-2026))

### Changed

- **Launch flames flicker a little, and smoke carries some of the rocket's speed**, so a trail stretches out behind a fast missile. The
  satellite rocket and the anti-satellite missile gain both.
- **The smoke budget counts each launch by its own smoke's life**, so short missile trails no longer use up the budget as if they were a
  rocket's, and the limit of 600 ticks on a launch look's smoke from 0.636.0 is lifted again.

## [0.638.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A World War's fronts, weariness and peace, as rules any mod can use**: how strong a town is at a front and when it falls, how a
  side wears down, how a war ends and what each side keeps. Tried on a real world first: fronts reach 40 tiles, because towns there
  lie a median 83 tiles from the nearest enemy town and the first guess of 8 found only two fronts.
- **The saved list of wars keeps what a peace needs**: each side's hardship, when a town last changed hands, how the war ended, and
  truces between its members.

## [0.637.0] - 2026-12-13 - Draft

No setting is new.

### Added

- **A data network for computers** (the computers kit's slice 6, its first part; your answers of 13 Dec 2026). Computers with a network
  card join where data cable touches them. One run of cable joins two things; where three or more share a run, a switch with power must
  stand on it; a run is at most 100 cells, then it needs a switch. A switch without power splits its runs. Each computer's pane says how
  many computers share its network, its slowest link and whether it has a way out to the wider world, or the one thing it waits for;
  each cable says how long its run is and what it touches. Worked out again only when something on it changes, so it costs nothing
  between. For modders: CompProperties_PhobosDataPort puts any building on the network (a computer, a switch or a way out),
  Building_PhobosDataCable is the cable, and DataNetRule holds the sums.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md))

### Changed

- **The gas pipes and the data cable find their runs with one shared walk** (CellGroupsRule), and speeds and sizes of data are worded
  in one place for every mod (DataWords). Nothing a player sees changes.

## [0.636.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **A launcher of the satellite kit can name a launch look**, so a rocket going up from it rises with the launch kit's flame, ground
  cloud and smoke column in place of a plain picture and a few puffs. A launcher that names none launches as before. D'thorga Radio
  Framework's launch silo is the first to use it. For modders: CompProperties_PhobosLauncher has look and bodyTexPath, and
  LaunchKit.PlayFrom plays a launch from a building, opening its hatch for a cold launch and setting off its backblast for a hot one.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md#the-satellite-rocket-on-the-kit-13-dec-2026))

### Changed

- **A launch look's smoke may live at most 600 ticks**, the longest the map's smoke budget counts, so no look can lay more smoke than the
  budget allows. A look asking for longer is refused with an error at start-up; the looks we ship are all within it.

## [0.635.0] - 2026-12-13 - Draft

No setting is new or changed.

### Added

- **Who holds a town, apart from who owns it**: one lookup for every mod of ours, reading the occupier RimPacts' World War writes in
  its own list, so all our systems agree about an occupied town. Without RimPacts it will answer from a World War of ours.
- **A saved list of wars of our own**: wars between two factions, the truces that end them, and one World War with its two blocs,
  their starting towns and the towns each holds of the other's. Once a war of ours has begun, it says who is at war, as RimPacts'
  list does while RimPacts runs. A World War sets its relations once at each end, keeping each pair's goodwill for the peace, and
  leaves alone any pair the game would not let change.

### Fixed

- **Air strikes picked their targets by a town's owner**: two places in the air war were missed when occupied towns began counting
  as their holder's, so a strike could go for a town its own side holds.

## [0.634.0] - 2026-12-13 - Draft

Two settings are new, on the General page under Missile and rocket launches: **Launch smoke** (default Normal) and **Launch backblasts hurt people** (default on).

### Added

- **One launch kit for missiles and rockets** (your answer of 12 Dec 2026: "Kit with the anti-satellite missile first"). A launch
  rises from its launcher in stages: a hot launch lights in its tube, with a flash, a ground cloud and a column of smoke lit by the
  flame near the nozzle; a cold launch throws the missile out of its silo on a charge of gas, slows, then lights above the ground with
  a ring of smoke. The flame grows as the motor comes up to thrust and the smoke trails off as the booster burns out, and nothing is
  drawn off screen. Several launches on one map follow each other by a moment, never at once. Ideas learnt from watching other mods'
  launches; all of the code, effects and figures are our own, and they are authored, not measured. D'thorga Radio Framework's
  anti-satellite missile is the first to use it. For modders: PhobosLaunchLookDef describes a launch, LaunchKit plays one, LaunchRule
  holds its sums.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/launch-kit.md))
- **Launch smoke can be set to Low, Normal or High** (your answer: Normal). It sets how many smoke puffs a launch lays and how long
  they last; when a map holds a lot of launch smoke, new launches lay less of it, and past a cap none, so a big salvo never slows the
  game. Mod settings, D'thorga Framework, General, Missile and rocket launches.
- **A hatch that slides open for a launch**: a launcher's silo shows two leaves over its shaft that slide apart as the launch begins and
  shut again a few seconds after, worked out from when they started moving, so they cost nothing while still.
- **A hot launch's backblast**: fire and hot gas reach the cells around the launcher, inside a radius shown when the launcher is
  selected. People there are burnt and stunned for a moment, less the further out they stand, and plants and filth in the inner half may catch fire; buildings are not
  harmed. Ordering a launch warns of anyone inside it first. A cold launch has none. In the same place,
  **Launch backblasts hurt people** turns the harm off (on by default) and leaves the look.

## [0.633.1] - 2026-12-13 - Draft

No setting is new.

### Changed

- **Personal effects have their own pictures**: two paid pictures of a worn leather wallet of papers, tied with a cord, picked by the
  owner, in place of the game's novel. Some people's effects show one and some the other.

### Added

- **The heat camera turret's picture**, the owner's pick, ready among the vehicle fitting overlays for when the turret is built.

## [0.633.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **A machine can be drawn by how full of parts it is**: a building that takes parts may carry a set of pictures from empty to full,
  and shows the one its fitted parts make, in place of its own picture, drawn with the map so it costs nothing a frame; its parts
  window shows the picture its orders will make. D'thorga Radio Framework's server rack is the first. For modders: the
  PhobosMachineFillLooksExtension, read by MachineFillRule.

### Changed

- **A machine notes what it does when seen in play**: fitting a part, switching itself off to save its batteries, and a warning said by
  the alert, for the test list.

## [0.632.0] - 2026-12-12 - Draft

No setting is new.

### Changed

- **A tank counts a load carried as items in whole items**: a tank's readout, its pump, bulk orders and supply runs count toxic sludge,
  fecal sludge and munitions as packs, barrels and items, not as units of liquid. For modders: a tank's load can say how much of the
  tank's room one unit takes (roomPerUnit), and the pump, leaks, venting and a blast follow that room; the Dubs septic port's
  sewagePerUnit sets how much sewage makes one unit.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/vehicle-bulk-tanker.md#as-built-loads-counted-as-items-12-dec-2026-dthorga-framework-06320-and-dthorga-vehicles-01560-drafts))

### Save compatibility

- A tank's load from an older save is converted once as it loads, by the load's savedUnitsPerUnit: nothing is lost or gained.

## [0.631.0] - 2026-12-12 - Draft

**A new setting**: "Machines slow and stop when too hot" (D'thorga Framework's settings, General, under "How fast they wear"; on by
default; the setup wizard asks it where a mod brings computers). On, a computer's chips slow themselves from 85 °C and shut it down at
100 °C, starting again by itself once they would run below 90 °C; off, it still warms its room, and never slows or stops for heat.

### Added

- **A tab for every machine of ours**: a building on the shared machine model, the wood chipper first, has a Machine tab with a card
  for each of its systems: every reading, the stage it is in, its last two days as a graph, what it waits for, and its log. The
  owner's answer of 12 Dec 2026, "a tab for every machine".
- **Buildings' machines can carry parts, set their own draw and switch off before the batteries run flat**: parts are items fitted
  by a builder, each keeping its own wear; a machine can draw what its readings say, stop while a stage says so, and, as batteries
  on its power line fall, switch itself off in turn and come back once they charge, with a button to keep it on. Nothing uses them
  until the first computers. For modders: parts by role through a kit a system's worker answers for, a generic parts window, and
  the message and letter effects for buildings as well as vehicles.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/machine-systems.md))
- **Computers and machine heat on the shared machine model**: a computer is a building on the one systems model, carrying two systems
  the Framework ships: the computer (its parts' sums: draw, work an hour, memory, room; each part's wear, warned at 80% of its life,
  slowing at 90% and failed at its whole life, as stages under the two wear settings) and heat (all it draws warms its room; its
  chips' temperature by its cooler; slowing from 85 °C, shut down at 100 °C and started again below 90 °C), with the parts fitted from
  the Machine tab's window, which shows what each part adds and the totals before it is fitted, and refuses one beside its button.
  No machine of ours uses them yet: D'thorga Radio Framework's desktop and server rack come next. For modders: any machine can carry
  the heat system (MachineHeatWorker), and a system's worker can check its own Def at load.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md))

### Changed

- **One alert for every machine**: "Machine needs seeing to" now names our buildings' machines too, when a stage stops or harms one
  or a warning stage has words for it, and when one is off to save its batteries. A vehicle's messages read as before.
- **A computer part's wear is the shared model's**: the kit's wear rule (renamed ComputerWearRule; it was PartWearRule, a name the
  vehicles' parts also use) keeps its rate, twice as fast while hot and a disk by its room only past 60 °C, and its ladder of worn,
  slowing and failed is now the computer system's stages, so both wear settings reach a computer's parts, disks included, as the
  owner chose on 12 Dec 2026 until disk arrays are built. Nothing in play used the old rule.
- **A running computer is idle until jobs come**: switched on with nothing to do, it draws its parts' idle third, so it warms its room
  a little and never gets hot enough to slow or stop; the parts window's heat and temperature are figured at that draw. The owner's
  answer of 12 Dec 2026, "Idle until jobs come"; jobs will set the real share.

## [0.630.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **The satellite kit knows whose a thing in orbit is**: another faction's satellite counts in none of the colony's cover or launch windows,
  and a mod can keep one off the planner's globe until the player knows of it. For modders: a thing in orbit now says whether it is the
  player's and whether the player knows of it, and the globe's list of what is in orbit gives only what the player knows of. Everything
  already in orbit is the player's, as before.

## [0.629.0] - 2026-12-12 - Draft

A setting covers more: **Figures only, no consequences** (Options, Mod settings, D'thorga Framework, Systems) now covers our buildings'
machines too. Its default is unchanged (off).

### Added

- **Our buildings can carry machines**: the systems vehicles run (readings that move, stages that act, a log of what happened) now run
  in our buildings too, on the building's own look, resting when it stands idle. A building's machine can slow the work done at it,
  and a builder services it once a reading has gone past a level, by the same builders' work as an upgrade. The wood chipper is the
  first (D'thorga Farming 0.16.0). For modders: a building names its systems in a machine comp, as a vehicle does, with building inputs
  for the work done at it, its power and its fuel.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/machine-systems.md))

### Changed

- **Figures only covers buildings too**: with "Figures only, no consequences" on, a building's machine shows its readings and stages,
  but never slows the work at it.
- **One stage walk and one rest for every machine**: how a vehicle's readings enter and leave their stages, and how a parked vehicle
  rests, moved into the Framework's core so buildings share them. A vehicle reads, warns and rests as before.
## [0.628.0] - 2026-12-12 - Draft

No setting of this mod is new.

### Added

- **Client states' rules for slice 2** (for D'thorga Radio Framework 0.411.0): what a client town calls for (medicine by its people, days of food),
  the protection that answered and ignored calls give, how long a rider takes, how fast a town builds its works, and what barracks and an
  immigration office add. Seven new tests.

### For modders

- In LoyaltyFacts, Answered and Ignored are now doubles, so a call fetched can count for half. PeopleLendable and Grown take an optional extra
  share.


## [0.627.0] - 2026-12-12 - Draft

A setting covers more: **Parts of working machines wear** and **How fast they wear** (Options, Mod settings, D'thorga Framework, General,
Machines with working parts) now cover vehicles too. Their defaults are unchanged (on, normal), and the section now shows with Vehicle
Framework as well.

### Changed

- **Vehicle wear follows the wear settings**: with "Parts of working machines wear" off, a vehicle's tread, brake pads, clutch, filters,
  drive and house batteries, turbine hot section, compressor and water membrane no longer wear from use, running loads wear nothing, and
  no worn part breaks down; "How fast they wear" makes all of it half or twice as fast. Damage is not wear: hits, fires, hard landings,
  oil starvation and overheating harm a vehicle as before. At the defaults nothing changes. For modders: a quantity marked wears Rises
  or Fades follows the settings in its flows and quantity effects.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/machine-systems.md))

## [0.625.0] - 2026-12-12 - Draft

No setting is new.

### Changed

- **One systems model for vehicles and buildings, its first step**: what vehicles run (their figures, the flows between them, their stages,
  the readings any machine has, the wear rule and the log of what happened) moved into the Framework's core, so our buildings can share it
  next. A vehicle reads, wears and warns as before, and every save reads as before. For modders: every Def, class name and saved key is
  unchanged; new shared bases sit beneath the vehicles' own, and a mod's own vehicle inputs, conditions and effects work as before.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/machine-systems.md))
- **Parked vehicles cost less to run**: a vehicle standing still with nothing running looks at its systems once in four times, and catches
  up the time between at the next look, so its readings may stand a few seconds behind. Anything that changes it (driving off, a service,
  a fitting, the air warming) gives it a full look at once.
  ([What was saved](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/performance-savings.md#what-one-systems-model-would-save))

## [0.624.0] - 2026-12-12 - Draft

No setting is new. Nothing a player can build changes.

### Added

- **The computers kit's first rules, and heat for any machine**: what a machine draws at the wall, the heat it gives its room at a real
  watt's scale, how hot its parts run, when it slows and stops for heat, a computer's figures from its parts, which part may be fitted
  and why not, and how parts wear, with disks following the room. The desktop and server rack that use them come later. For modders: a
  computer part and a computer chassis part on a thing, read in XML.
  ([The record](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/computers-kit.md))

## [0.623.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **The client states' rules** (for the Radio Framework 0.408.0): loyalty from its parts, what a client may give, how its people grow, its
  tiers and what a founding needs, with every figure a ballpark for tuning in play.
- For modders: a town's people can be counted by another part (a client's towns, founded by a few and grown since), its kind still the one
  drawn.

## [0.622.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **The newspaper's rules for towns** (the colony gazette, GZ9 to GZ11, for the Radio Framework 0.407.0): what a town buys and pays by
  its size, the share of its shop a caravan brings, the order in which an issue's needs and goods for sale are chosen, and an issue
  that keeps both. An issue saved before still reads.

## [0.621.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **A crew at a bill**: a work table can be worked by a crew, by its size, so a second colonist helps the one at its bill and they finish
  together in half the time. The Radio Framework's rotary press is the first. For modders: a bill crew part on a work table.
- **Bills that wait one by one**: a work table's gates can hold back one of its bills while letting others be worked; the typewriter desk
  types stencils when no issue is due. For modders: a bill gate may answer for each bill.
- **A loud machine on a work table is heard while it is worked**, with no code of its own.
- **The colony gazette's printing figures**: copies a bundle of newsprint and a tin of ink give, and a batch's size by the bill.

## [0.620.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **Items worth part of a unit of fuel**: an item may give a share of what one unit of fuel gives, so a refueller takes only as many as are
  needed. The colony gazette's old newspapers use it, a fifth of a log each. For modders: a fuel per unit part on an item.
- **The colony gazette's rules**, for the Radio Framework's newspaper: which stories make an issue and in what order, how many fit by the
  editor's skill, when a copy is old, and how long issues are kept.

## [0.619.1] - 2026-12-12 - Draft

No setting is new.

### Changed

- **Beating pulp by hand sounds as the owner picked** (the Picks page, 12 Dec 2026): try 253 of the three, in place of the stand-in.

## [0.619.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **Wood pulp, and pulp beaten by hand** (the colony gazette's paper, GZ22a, the owner's answer of 11 Dec 2026): a damp mush of wood
  fibre that paper is made from. A Beat pulp by hand bill at the crafting spot or the stonecutter's table turns 10 logs into 6 units,
  slowly. It goes mouldy in about ten days unless kept cold.
- **Drying racks dry things by the warmth of the room**: a wet thing hung on a rack dries in its own time in a mild room, faster where
  it is warm and slowly in the cold, by how much water the air can take up at that warmth; rain or snow on an unroofed rack keeps it
  wet. The rack is storage, so haulers fill it and carry off what has dried. For modders: a dries part on an item, and a drying rack
  building class.
- **A motor upgrade for hand-worked tables**: a table worked by hand at the game's own slower pace can take a motor upgrade that drives
  it at full pace while it has power, and wants no power at all without it. For modders: an upgrade motor part.
- **Water for a table's bills, with Dubs Bad Hygiene**: a table can draw water from the plumbing while it is worked, and its bills wait
  while there is none. For modders: a bill water part, and a work table that can hold its bills back.

## [0.618.1] - 2026-12-12 - Draft

No setting is new.

### Changed

- **A parked vehicle keeps its hidden pipes and conduits when its engine starts** (the owner's answer of 12 Dec 2026 on the
  Decisions page): they now go only when it drives off or is towed. Starting an engine where it stands, as Vehicles at Work does each
  time it sets a vehicle to work, no longer makes the game rebuild the power net it sits on. While the engine runs, the net still
  gives it no power: its alternator charges it, as before.
- **A light on standby stays on about ten seconds after its room empties** (the owner's answer of the same day): someone stepping out
  and back in no longer switches it off and on again.

## [0.618.0] - 2026-12-12 - Draft

No setting is new.

### Added

- **A cover on a field's soil** (for D'thorga Farming's mulch, the owner's card of 12 Dec 2026): a good spread on a field may lie
  on it as a cover. It rots by half in 40 days, turning part of itself into humus, holds back a little nitrogen while fresh and gives
  it back as it rots, and keeps dry ground moist. Where a field has no soil of ours, a full cover adds a fifth to a harvest. For
  modders: a soil good's cover and holdsNitrogen.
- **Loud machines are heard**: a machine with the new loudness part says how loud it is at a metre, and as it runs, people of yours
  asleep near it wake once it reaches them at 45 dB (the WHO's night guideline), and those awake beside it get a small bad mood,
  deafening machinery, at 85 dB (where ears need protecting). Being in another room takes off 30 dB, as a wall would; deaf people hear none of it.

## [0.617.1] - 2026-12-12 - Draft

No setting is new.

### Fixed

- **A walk between two world tiles is kept once walked** (the owner's performance recording of 10 Dec 2026): a mod asking again for the
  tiles on the straight way between the same two tiles gets the path at once, for the rest of the game. The Radio Framework's links
  between tiles use it.
- **Asking whether a kind of thing has a part costs less** (the same recording: 0.08 ms a tick): the answers are kept by the kind's
  number rather than hashed at every ask. Every mod of ours that looks for radios, belts or machines among many things gains.
- **A parked vehicle's quiet engine costs nothing to keep quiet**: its engine sounds were worked out again every tick while off, and now
  are not until it starts.
- **Held things' temperature is found faster**: the game asks every pawn's pack for a fixed temperature, and the vehicles' cargo fridge
  now finds the vehicle's systems without a search when it answers.

## [0.617.0] - 2026-12-11 - Draft

### Added

- **Upgrades on items, and up with a payload.** An item can now take building upgrades while it lies on one of your homes, fitted by a
  constructor as a building's are, and a launcher notes what was fitted to the payload loaded into it, so the thing it puts in orbit
  carries the same upgrades. The Radio Framework's recon satellite uses it for its payloads.

### Save compatibility

- Safe to add to a running game. A satellite already in orbit has nothing fitted.

## [0.616.0] - 2026-12-11 - Draft

### Added

- **An almanac keeps as many years as asked.** The almanac's rule now takes the number of years to keep, so a mod can offer it as a
  setting; the Radio Framework does.

## [0.615.0] - 2026-12-11 - Draft

### Added

- **Meet a coaster at sea.** A convoy of your boats stopped on a coaster's tile can trade with her, as caravans trade with traders on the
  road, or, where caravans may attack traders, board her. A window weighs her crew against your people able to fight: she gives up her hold
  only to twice her crew or more. Her hold goes to your convoy, her faction turns hostile, and she sails home empty, her logbook saying who
  boarded her.
- **A ship that calls may be a coaster you know.** When a trader's boat calls at your jetty and a coaster is at sea within 6 tiles, she is the
  one who comes, from her own home port and under her own name; she leaves the world map while she is with you and goes on along her lane
  afterwards. Taken, sunk or kept, she is gone from the sea.

### Save compatibility

- Safe to add to a running game.

## [0.614.0] - 2026-12-11 - Draft

### Added

- **The sea decides when coasters sail.** Before she sails, and once a day at sea, a coaster reads the worst waves ahead on her lane against
  what her side's boats are made for. Too rough, and she stays in port, or turns back if her home port is nearer; nearer the far port, she runs
  on for it. A sheltered harbour (a bay or a fjord with Odyssey) calms its own waters. Her panel and her logbook say which, with the waves and
  her limit, and each wait or turn back counts for her home port as a ship the storms kept in.

### Save compatibility

- Safe to add to a running game; a coaster already at sea reads the sea at her next look.

## [0.613.0] - 2026-12-11 - Draft

### For modders

- **A part of a thing in orbit can work once a look.** Derive a world object comp from WorldObjectComp_PhobosSpacePart and the satellite
  kit's base calls its Look every 250 ticks, after the thing's own, so a part needs no tick of its own. D'thorga Radio Framework's recon
  camera is the first.

## [0.612.0] - 2026-12-11 - Draft

### Added

- **Coasters: ships at sea on the world map.** A small trading ship can now sail from one port to another along a sea lane that keeps to open
  water and comes in at the port, drawn in her faction's colour. Click one for her name, her home port, where she is bound and the last line
  of her logbook. Coming in to the far port, she counts as trade by sea between the two towns. D'thorga Radio Framework sends them.

### Save compatibility

- Safe to add to a running game. A coaster saves her name and logbook beside the trading party's own figures; sea lanes are worked out again
  after a load and never saved.

### For modders

- **WorldObject_PhobosShip is a ship class built on the road traveller**: SeaTravellers.Send puts one on the world map along a lane from
  SeaLanes.Between, and her arrival raises SeaTrade.Arrived with both ports. Ships' names come from the PhobosSea_ShipNames rule pack, which
  another mod may add to.

## [0.611.1] - 2026-12-11 - Draft

### Fixed

- **The news window counts nothing as read in a game the tools start**, so the run that takes pictures of our screens, which now
  includes the news window, never uses up the big news waiting for you.

## [0.611.0] - 2026-12-11 - Draft

### Added

- **A News button on the main menu**, under Mods, opens every mod's news, as Read the news in D'thorga Framework's settings does.

### Changed

- **D'thorga Framework's own first news now opens by itself, once**, as big news: the news window, how it works, and where to read it
  again.
- **A new player sees each mod's newest big news too**, once the setup wizard is finished or skipped, rather than none at first.

### For modders

- **The news window's names are promised from this version**: PhobosNewsDef, PhobosNewsSection and PhobosNewsLink, their XML fields and
  what they mean (docs/modding/stability.md). NewsRule.AtStartup no longer takes a new-install flag: a new install is every mod new to
  the player.

## [0.610.0] - 2026-12-11 - Draft

### Added

- **A news window for the mods you play.** When a mod brings big news, such as a new feature or something to do before you carry on
  with a colony, it opens by itself on the main menu, once, after the setup wizard: one piece of news to a page, with Previous and Next.
  Everything waits afterwards under Read the news, beside Setup and introduction in D'thorga Framework's settings, and the new setting
  Show a mod's big news when it updates (on) turns the window off; the setup wizard asks about it beside the yellow dots. A new install shows none at first, as the setup wizard
  welcomes you.
  D'thorga Framework's own first news, written by the agent for the owner's review, waits under Read the news for now.

### For modders

- **Your mod's news, in XML with no code**: a PhobosNewsDef (Phobos.Framework.News) with a headline, version, day, sections, link
  buttons and an optional banner, else your mod's preview picture. Major news opens once; minor news waits in the archive; raise its
  revision to show it again. The guide is docs/modding/news.md, with an example mod, examples/DthorgaNewsExample. The names are not
  promised yet. The rules are NewsRule, game-free, with tests.

### Save compatibility

- Nothing is saved in a colony: what you have read is kept in D'thorga Framework's settings, so it holds across every colony.

## [0.609.0] - 2026-12-11 - Draft

### Changed

- **Trade with a calling ship's skipper counts for the port she sailed from.** When a coastal friend's boat calls at your jetty, what you
  trade with her skipper now counts for her own home town's economy, as trade by sea, rather than for the nearest town of her side. When the
  sea is too rough for her to come in, her home port's economy loses what the trip would have brought (the living economy's coastal trade
  by sea, ST1 to ST3; the Radio Framework counts it).

### For modders

- **Ports, which towns are ports** (Phobos.Framework.WorldMap): Ports.Is(town) is true for a town with sea or a lake shore beside its tile,
  the same test ships that call choose their home towns by, which now use it (cargo by sea's OnCoast too). Ports.Sheltered(town) is true
  where the tile also has a coastal landform: any coast feature whose parent sets coast sides, so Odyssey's bay, archipelago, fjord and the
  rest count without a list of names, and so do another mod's children of them. Kept for the session, never saved. A code guard holds the
  test in one place.
- **SeaTrade, the seam between ships and the economy** (Phobos.Framework.WorldMap), like RoadTravellers.Arrived: Arrived(from, to, tile,
  silver) when a ship of a port traded and sailed on (to is null for one that called at the colony), TurnedBack(from, tile, reason) when a
  ship turned back, raised only for the reason SeaTrade.TooRough, and HomePortOf(pawn), the home port of a skipper trading ashore. Ships
  that call raise the first two and set the third.
- **EconomyPlace.Partnered**, the one place a road party or a ship makes two towns partners by the same silver; by sea it also marks the
  trade as by sea and each town the other's partner by sea (EconomyPlace.seaPartners). Nothing sails between two towns yet: the coasters
  of the living region's section H (ST4) will.
- **A new economy cause, Stormbound**, last in EconomyCause, and EconomyQuadrum.bySea and stormbound, saved as the line's sixteenth field,
  with the partners by sea as its seventeenth. Each trip the sea turned back costs its port seaTurnedBackShare (a new EconomyFigures field,
  0.5) of arrivalSilver in its trade (EconomyRule.StormLoss); a quadrum where that is the largest silver change is named Stormbound.
- **CompPhobosRegistry.PortPlace**, a boat's port as its world object while it stands, and GameComponent_PhobosTownTrucks.RunOf(pawn).
- **SeaCallers.Plan and TurnedBack take the reason as a key** beside the text players read: Plan returns it as a fourth part, and TurnedBack
  takes it as a fifth argument.

### Save compatibility

- Safe to add mid-game: the economy's saved lines gain two fields older ones lack, and whether a town is a port is worked out again each
  session.

## [0.608.0] - 2026-12-11 - Draft

### For modders

- **The satellite kit's names are promised** (SK13, the owner's word of 11 Dec 2026): from this version everything in Phobos.Framework.Space
  keeps its name and meaning, with the XML names of its kinds, wear, payloads and launchers, and the names it saves under. A base may gain
  members that need not be overridden; anything replaced stays, marked obsolete, until the next first-number version. The stability page
  and the guide say so.

### Save compatibility

- Safe: nothing saved changes.

## [0.607.0] - 2026-12-11 - Draft

### For modders

- **A guide to the satellite kit, and an example mod** (SK11, SK12 and SK14): docs/modding/satellite-kit.md, gotchas first, every piece
  of the kit, and a beacon launched from a pad of its own, examples/DthorgaSatelliteExample, quoted word for word. The example names
  nothing of the Radio, which proves the kit needs no radio. The guide is on the modders' reference site, and every type of the kit
  carries its summary there. The kit's names may still change until they are promised.

### Save compatibility

- Safe: nothing saved changes.

## [0.606.0] - 2026-12-11 - Draft

### For modders

- **The satellite planner's saved plans and its cover page are the satellite kit's** (SK10, slice 4B): SpacePlannedLaunch and
  SpacePlannedPlace hold a planned launch and a watched place, and WorldComponent_PhobosSpacePlans keeps them, warns before a launch, and
  launches on time; each saves only under the names a mod gives it (SpaceLaunchKeys, SpacePlaceKeys), so a mod's saves keep their own. SpaceCover
  works out a place's cover over a day, with or without a trial, and a need's (SpaceCover.NeedOver). A need may carry a label
  (SpaceNeeds.Register), and the planner's needs page lists every other mod's need beside the Radio's. The kit's names may still change until
  they are promised.

### Fixed

- **The screens check pictures an inspect tab where it was really drawn**: it read the place the game would put the tab, which another
  mod may move (UI Rethemed's inspector tabs do), so several tabs came out cut off or shifted. A tab that was not drawn is now passed over,
  rather than taken as a picture of the map behind it. A window reaching past the screen's edge is cut at that edge, not moved, and the
  game's messages are cleared before each picture so they no longer cover a tall tab.

### Save compatibility

- Safe: nothing saved changes.

## [0.605.0] - 2026-12-10 - Draft

### For modders

- **The satellite planner's geometry is the satellite kit's** (SK10, slice 4A): a trial in the planner (SpaceTrial), the launch-window search
  (SpaceWindows, its sums the game-free LaunchWindowRule), needs a place may have of what is in orbit (SpaceNeeds.Register), and the globe's tracks
  and footprints of every mod's things in orbit (SpaceGlobe). A thing in orbit gives its Sky, and the kit works its passes out by it (TrackOver).
  Kinds gain plannerColour and iconPath. Drawn only while a planner is open on its globe, as before. The kit's names may still change until they
  are promised.

### Save compatibility

- Safe: nothing saved changes.

## [0.604.0] - 2026-12-10 - Draft

### For modders

- **Who uses a thing in orbit is the satellite kit's register now** (the owner's choice; it was the Radio's): SpaceUsers.Register adds a source,
  SpaceUsers.Of lists every source's users for a thing, the strongest first, kept for one look. A mod's user derives from SpaceUser. The kit's
  names may still change until they are promised.

### Save compatibility

- Safe: nothing saved changes.

## [0.603.0] - 2026-12-10 - Draft

### For modders

- **SupplyContractRule, supply contracts' arithmetic** (game-free, in the rules): a town's needs from its closed quadrum (medicine from hits,
  people lost, war days and a nuclear strike; lime from hits and a strike; fertiliser from a harvest's shortfall; fuel from war days), the
  one it asks for, its price by hardship, what is still owed after trade, and the recovery a delivery brings. Its figures are new fields of
  EconomyFigures: supplyMedicinePerHit 60, supplyMedicinePerPersonLost 10, supplyMedicinePerWarDay 8, supplyLimePerHit 80, supplyNuclear 400,
  supplyFuelPerWarDay 15, supplyFertiliserShare 1, supplyLeast 150, supplyMost 1000, supplyPriceLeast 0.8, supplyPriceMost 1.5,
  supplyRecovery 0.5, supplyDays 15 and supplyWarGoodwill 3.
- **A new economy cause, Supplied**, last in EconomyCause, and EconomyQuadrum.supplied, counted in a quadrum's output and saved as the line's
  fifteenth field.

## [0.602.0] - 2026-12-10 - Draft

### For modders

- **InsuranceRule, crop insurance's arithmetic** (game-free, in the rules): risk from a place's own kept harvest shares, the premium (the expected
  loss with a 0.25 margin, never below a floor), the claim on a shortfall below a line, the share a short pool pays, and the towns' quadrum of it,
  which the radio's economy and the replay tool both call. Its figures are new fields of EconomyFigures: insuranceLine 0.85, insuranceMargin
  0.25, insuranceLeastLoss 0.005, insuranceHistory 12, insuranceHistoryLeast 4 and insuranceReserveQuadrums 8.
- **EconomyPlace keeps its harvest shares and a policy**: the shares of its last quadrums, whether it is insured, a pool's reserve, what was paid in
  and out, and a quadrum's insurance silver, which counts in its output as spill does. Harvest closes a place's quadrum with no output of its own
  (the colony's tile).

### Save compatibility

- Safe: a saved line gains two fields at its end; an older line loads with no policy.

## [0.601.0] - 2026-12-10 - Draft

### For modders

- **The satellite kit's launch call is now Orbit.Launch** (the owner's choice; it was SpaceLaunch.Launch). Not Space.Launch, which Unity's own
  Space type makes ambiguous in nearly every file. Inside a class built on WorldObject_PhobosSpaceThing, write it in full, since that class
  has an Orbit of its own. The kit's names may still change until they are promised.
- **Things in orbit can age** (the owner's choice; the satellite kit's): a kind with wear (PhobosSpaceWear) has a battery that wears, may die
  once worn, and may rarely come back in sunlight only. WorldObject_PhobosSpaceThing holds it, with OnDied, OnRevived and OnWornInShadow for a
  mod's own letters, and Ages for a mod's setting. SpaceSaveKeys gains Battery and Life.

### Save compatibility

- Safe: nothing saved changes.

## [0.600.0] - 2026-12-10 - Draft

### Changed

- **A voyage by passage is drawn as a boat** (working boats, WB18): on the world map it now shows as the boat the skipper's side would sail,
  in Vehicle Framework's own picture of her, instead of the caravan marker. With D'thorga Vehicles only; without it, the caravan marker stays.
  Our own picture for it comes later.

### Save compatibility

- Safe: nothing new is saved.

## [0.599.0] - 2026-12-10 - Draft

### Added

- **Passage by sea** (working boats, WB18): a caravan at a friendly town on the coast can **Book passage**. A skipper there takes it by sea to
  another friendly coastal town, or to a coastal colony of yours, within 120 tiles of sea. The fare depends on the people, the animals, the
  weight of goods and the distance, and covers meals aboard. The voyage shows on the world map, and **the skipper waits out any sea above
  2.5 m**. Once landed, your people are a caravan again with everything they took aboard. An inland colony can use the sea with no boat, no
  harbour and no research. Skippers take no vehicles: a caravan with any is told so.

### For modders

- **New:** SeaRoutes.Between (a way over water between two places), Passages (with a Refusal hook a part can fill), and PassageRule.

### Save compatibility

- Safe to add. A voyage under way is saved with its passengers. **Removing D'thorga Framework while a voyage is under way loses the people aboard**:
  land them first.

## [0.598.0] - 2026-12-10 - Draft

### Added

- **Launching, in the satellite kit: a call and a launcher part.** Any mod can put a kind of thing in orbit with one call, and give any
  building a launcher part, loaded like fuel, that says why it cannot launch and launches. The Framework ships no launch pad; mods ship the
  buildings. Nothing in play changes, and nothing is added to a tick or a frame. Design: docs/development/satellite-kit.md, SK8.

### For modders

- **New, in Phobos.Framework.Space:** SpaceLaunch.Launch, PhobosSpacePayload (the kind an item becomes), CompPhobosLauncher with
  CompProperties_PhobosLauncher (rocket, defaultPayload, saveKey), and LaunchBlock. These names may still change until the kit's guide
  promises them.

### Save compatibility

- Safe for a game in progress: a launcher saves its load under the name its mod gives.

## [0.597.0] - 2026-12-10 - Draft

### Added

- **Kinds of orbit as Defs, in the satellite kit.** A kind says how high a thing in orbit flies, whether it stays over one point of the
  equator, and which world object goes up; parts are that world object's comps, so another mod can add one by patching its comps. Nothing
  in play changes. Design: docs/development/satellite-kit.md, SK6 and SK7.

### For modders

- **New, in Phobos.Framework.Space:** PhobosSpaceKindDef (worldObject, heightMetres, geostationary), and Kind on
  WorldObject_PhobosSpaceThing, whose Geostationary now reads it. These names may still change until the kit's guide promises them.

### Save compatibility

- Safe for a game in progress: a kind is never saved.

## [0.596.0] - 2026-12-10 - Draft

### Added

- **A base for anything in orbit, in the satellite kit.** It holds an orbit, works out where the thing is now or at any moment, and keeps it
  over the right tile, as the Radio's satellites have always done; the Radio's satellites are now built on it. Nothing in play changes, and
  nothing is added to a tick or a frame. Design: docs/development/satellite-kit.md, SK5.

### For modders

- **New, in Phobos.Framework.Space:** WorldObject_PhobosSpaceThing, the base to derive a satellite, station or wreck from, with Launch,
  Direction, DirectionAt, Orbit and a Look hook; SpaceSaveKeys, the names it saves its orbit under; and ISpaceNode, moved here from the Radio.
  These names may still change until the kit's guide promises them.

### Save compatibility

- Safe for a game in progress: the base saves nothing under names of its own for the Radio's satellites.

## [0.595.0] - 2026-12-10 - Draft

### Added

- **Ships that call** (working boats, WB48 and WB49): now and then a friendly town on the coast nearby sends a boat to trade. She sails in
  from the map's edge to a free mooring post whose berth holds her, ties up, and her skipper waits on the jetty as a trader. Her goods are
  heavy ones, steel, timber, stone blocks, chemfuel and parts, kept to what her hold carries; what you buy is put down beside him. After about a
  day he steps back aboard and she sails out. She is a real boat with her crew and fuel aboard. A colony needs a mooring post for any boat to
  call. **If no berth here holds her, no water is clear in from the edge, or the sea is rougher than she was made for, she turns back**, and a
  message and the harbourmaster's ledger say why.
- **The harbourmaster's ledger keeps the callers**: each boat that called and tied up, sailed home (with the silver her skipper took or paid),
  or turned back, with her name and town and the sea that day.

### Save compatibility

- Safe to add. A calling boat's visit is saved with the town trucks' visits; removing D'thorga Framework during one leaves her where she is.


## [0.594.0] - 2026-12-10 - Draft

### Added

- **People leaving hard times, as a rule** (PL1 to PL3, for D'thorga Radio Framework's living economy): how many leave a town in long hard
  times, by how deep and how long, where they go and when they come home, with no dice; a town that shrinks is judged as a smaller town.

### Save compatibility

- Safe. Nothing new is saved by this mod.

## [0.593.0] - 2026-12-10 - Draft

### Added

- **The satellite kit begins: orbit sums and kept passes for any mod.** The game-free orbit rules move here from the Radio Framework with their
  tests, unchanged: where a satellite is, when it passes over a place, how far away it is, and how its battery wears. A day's passes for each
  satellite and place are worked out once and kept here, as the Radio kept them. Nothing in play changes, and nothing is added to a tick or a
  frame. Design: docs/development/satellite-kit.md, SK3 and SK4.

### For modders

- **New, in the satellite kit (namespace Phobos.Framework.Space):** SpaceSightRule (the Radio's OrbitRule, renamed so the Framework never
  holds two OrbitRules), SatelliteOrbitRule, SatelliteLifeRule, SkyPass and SkyTrack, and SpaceTracks with SpaceOrbit and SpaceSky for kept
  passes. Vec3 is now in Phobos.Framework.Rules. These names may still change until the kit's guide promises them.

### Save compatibility

- Safe for a game in progress: nothing here is saved.
## [0.592.0] - 2026-12-10 - Draft

### Added

- **The harbourmaster's ledger** (working boats, WB59): a book of your harbours' days, written from what really happened. Each boat of yours
  that came in and moored or left her berth, boats left on a far shore, sea cargo taken aboard and delivered, a gale a board warned of, and a
  boat lost, with her name and port, the date and the sea that day. Open it with **Harbourmaster's ledger** on any harbour board, or on the
  Ledger's new Harbour page. One line when she comes in and one when she leaves, never more.
- **Ledger pages for modders**: any part can add a page to the colony's Ledger (the LedgerPages hook).

### Save compatibility

- Safe to add. The book is saved with the game, and each boat keeps her last berth; removing D'thorga Framework loses only the book.

## [0.591.0] - 2026-12-10 - Draft

### Added

- **A frost calendar at every home** (planting calendar, PC1 to PC3): each home learns, a day at a time, when killing frost usually ends in spring
  and returns in autumn, counted from its own midwinter. The weather station's page shows it as dates with this year's frosts against it, and,
  with D'thorga Radio Framework's living economy, an Almanac button that opens the Ledger's Almanac page. A letter says once a spring when it is
  safe to sow. How it works: the player guide's weather chapter.

### Changed

- **New setting: Say when it is safe to sow** (Weather station section, on by default): the spring letter above; off sends none.

### Save compatibility

- Safe to add mid-game: each map saves one short line, and a home starts learning from the day it loads. A whole year must pass from its
  midwinter before the calendar says anything.

## [0.590.0] - 2026-12-10 - Draft

### Added

- **Her name and port of registry** (working boats, WB58): each of your boats is registered at the first of your colonies she comes to, and
  once named, carries her name and port lettered on her stern, such as "Audeamus" over "Amber Eyrie". A harbour board's new **Register a boat
  here** button makes another colony her port. The board and the mooring post call her by name and port, and a boat of another side is out
  of her faction's home.
- **Every boat can be named**, with Vehicle Framework's own rename button, even where a boat's maker switched naming off. Vehicle Framework's
  own setting for each vehicle still decides.
- **Lettering for modders**: a small capital font of our own paints words into a picture once, to lay over art (the Lettering helper).

### Save compatibility

- Safe to add. A boat keeps her port in two saved fields; removing D'thorga Framework only loses the port and the lettering.

## [0.589.0] - 2026-12-10 - Draft

### Added

- **The basin and the way out** (working boats, WB16): placing or selecting a mooring post now also draws the nearest water its longest hull
  can turn in and her way out to the map's edge, so a jetty that pens a boat in shows it; the post says when either is missing.

### Save compatibility

- Safe. Nothing new is saved.

## [0.588.0] - 2026-12-10 - Draft

### Added

- **Cargo by sea** (working boats, WB19): a coastal town may ask your boat to fetch goods it bought from another coastal town that your boat
  can reach. Take them aboard there and bring them back; goods taken and never brought cost goodwill. Offered only while you own a boat.

### Save compatibility

- Safe to add. Finish or let run out a cargo contract before removing D'thorga Framework, as with every contract.

## [0.587.0] - 2026-12-10 - Draft

### Added

- **Boats left safely on a shore** (working boats, WB17): a convoy of boats can be left on water or a coast until its crew comes back, instead
  of vanishing after 15 to 30 days. Beside a friendly coastal town, for a small fee, the town also fills and mends them.

### Save compatibility

- Safe to add. A boat already left this way stays put if D'thorga Framework is later removed: her timer stays held.

## [0.586.0] - 2026-12-10 - Draft

### Added

- **Quicker loading at the bollards** (working boats, WB46): people carrying goods aboard a boat moored at the cast-iron or steel bollards
  walk a quarter faster, for D'thorga Vehicles 0.154.0. The post says so, and the move speed explanation names the firm berth.

### Save compatibility

- Safe. Nothing new is saved.

## [0.585.0] - 2026-12-10 - Draft

### Added

- **A quiet first hour after loading a save** (the owner's choice: a load showed nine of our messages at once). For the first in-game
  hour, messages from our mods that nobody clicked for are kept in History, under Messages, rather than shown. Then one line says
  how many came, and points to the Fleet tab when vehicles are among them; a single one is simply shown. Threats, and answers to
  your own orders, always show at once. Other mods' messages are left alone.
- **A "Vehicles need attention" alert** (the owner's choice). It lists your vehicles, at home and on the road, with each warning
  standing on them in its own words: low coolant, worn brakes, radios kept off to save the battery for the engine's start, and the
  like. Each stays listed until it is put right.

### Changed

- **Vehicle warnings no longer come as messages**: the new alert carries them for as long as they stand. Anything that stops or
  harms a vehicle (a refusal to move, damage, a forced stop) still sends its message at once as well.

### Save compatibility

- Safe. Nothing new is saved.

## [0.584.0] - 2026-12-10 - Draft

### Added

- **A Hold tab on every vehicle that carries vehicles** (the owner's ask: a HEMTT in the C-17 could be seen nowhere but one line,
  and came out only with everything else). The C-17's, the Osprey's and the C-27J's holds list each vehicle aboard with its weight,
  fuel, condition and crew; Unload on a row drives that one out behind the ramp, and Unload all empties the hold. It says that a
  held vehicle's weight counts, as it always has, though the Cargo tab does not list it. A carrier in a hangar can unload too.

### Changed

- **Our hold's Load and Unload orders moved from the bar to the Hold tab**, to free the crowded bar (the owner's choice). The C-17's
  own buttons are left as its author made them.

### Save compatibility

- Safe. Nothing new is saved.

## [0.583.0] - 2026-12-10 - Draft

### Added

- **Mooring** (working boats, WB16 and WB46): a boat stopped on a mooring post's berth that holds her is moored, for D'thorga Vehicles
  0.153.0, and the harbour board says which of your boats are. At the steel bollards a moored boat's own pipes and conduits are laid
  over the water and out to the post, so the colony's power, water and fuel reach her as they reach a parked truck.

### For modders

- **Frost forecasts as a trade, game-free.** The new ForecastTradeRule gives a station's horizon from its skill and a town's distance,
  a town's yearly fee from its size and means, the record of what was told against what came, and when a town ends it;
  ForecastSubscription is one saved line a town. EconomyQuadrum.Day takes whether the town was warned of the night's frost (a warned frost
  kills only part, by the new figure frostWarnedSaves) and returns the share the frost would have killed; EconomyPlace.Turn measures what
  the warnings saved, in silver of output (frostSavedSilver).

### Save compatibility

- Safe. Nothing new is saved.
- Frost forecasts: a town's quadrum line gains the growth its warnings saved; a line written before reads as none.

## [0.582.0] - 2026-12-10 - Draft

### Added

- **Aircraft kept off the ground can attack a town and land on open ground** (the owner's report: the C-17 Globemaster III could
  reach only camps, home and quest sites). Aircraft made never to travel the world map on the ground, among them the C-17 and
  Vanilla Vehicles Expanded's Warbird and Smuggler, may attack a hostile town, landing at its edge, in its centre or where you
  choose, and may land on open ground and wait there until they take off again. A new setting, on by default: Aircraft kept off
  the ground may attack and land.

### Fixed

- **An aircraft that cannot go somewhere says why.** A world-map destination with nothing to do there was refused with only the
  reject sound; the pointer now gives the reason (mountains or water, too soon to go back, or nothing it can do there).

### Save compatibility

- Safe. Nothing new is saved beyond the new setting.

### For modders

- **An almanac year keeps its picture.** AlmanacYear holds the world's output, its usual and its verdict for each quadrum of the year
  (an output below nought is a quadrum not measured), saved as an eleventh field of its line; AlmanacRule.Note takes the world's usual
  as a new last argument. A line saved before reads as before, with no quadrum measured.

## [0.581.0] - 2026-12-10 - Draft

### For modders

- **The living economy's rules count frost, and tell a year.** EconomyRule.FrostKill gives the share of a standing crop a day's frost
  kills, by the game's own rule (each plant's line spread from -10 to -18 C, nights 7 below the day, as figures of EconomyFigures);
  EconomyQuadrum.Day takes a day's temperatures, frost first; EconomyPlace.LearnFrost sets a quadrum's frost against the town's usual
  for that quadrum of the year; Frost is a new EconomyCause. The new, game-free AlmanacRule gathers a year a quadrum at a time, names it
  by the cause that moved the most silver, and keeps the last 20 (AlmanacYear, one saved line a year).

## [0.580.0] - 2026-12-10 - Draft

### Added

- **The sea beside any place, now and ahead** (working boats, WB1): wind and waves for the open sea or a lake beside a map, worked out
  from the world itself for any hour and never saved, for the harbour board in D'thorga Vehicles 0.152.0 and the boats to come.
- **For modders: building upgrades that fill the same place.** An upgrade can name others in its inPlaceOf list; while one of them is
  fitted it waits, saying which to take off first, and the Upgrades window lists them.

### Save compatibility

- Safe. Nothing new is saved.

## [0.579.0] - 2026-12-10 - Draft

### Added

- **For modders: the setup wizard can take pictures of itself.** Started with the setup pictures argument, the game opens the whole
  wizard at the main menu, saves a picture of each step and closes, putting back every setting the play style moved and marking
  nothing as seen. A step taller than the window shows its top part.

## [0.578.2] - 2026-12-10 - Draft

### Fixed

- **Aircraft in the air are drawn above the fog and a mountain's darkness.** An Osprey flying out over a mountain was covered in grey
  squares wherever the cells beneath had never been seen, during its own flight and Vehicle Framework's take-off and landing. Ours now
  draw above them, which also puts them above rain and snow.

## [0.578.1] - 2026-12-10 - Draft

### Fixed

- **No flood of battery messages after loading a save.** Every vehicle whose battery was low enough to keep its radios and kits off
  for the engine's start sent "...are off, to keep enough in its battery to start the engine" a moment after the save loaded, though
  nothing had changed. It now says so only when loads newly go off.

## [0.578.0] - 2026-12-10 - Draft

### Changed

- **For modders: the world's economy also turns by breadth.** The world is in hard times, or booming, when towns making a set share of its
  output are (two new figures), not only when its own sum moves, since one town's weather offsets another's. A boom is now measured
  against the usual in ordinary times, so climbing back after a disaster no longer reads as a boom.

### Save compatibility

- Safe. Nothing new is saved.

## [0.577.0] - 2026-12-10 - Draft

### Changed

- **For modders: the living economy's verdicts are calmer and fairer.** A fall now counts towards hard times only when it is at least a
  set share of the usual, a boom needs one quadrum well above the usual instead of two, the weather counts only where a real growing
  season exists, and trade can be counted over two quadrums. Each is a new figure of the economy's rules (the least fall, the least
  growing days, the quadrums trade is counted over) beside the old ones. A town's whole quadrum is now one rule call, so other tools
  run exactly what the game runs.

### Save compatibility

- Safe. A town's saved line keeps one more figure (the trade of the quadrum before last) and its growth sums to three decimal places;
  an older line loads as before.

## [0.576.0] - 2026-12-10 - Draft

### Added

- **The setup wizard asks the settings that wait for a restart.** Before a colony starts it now asks whose cargo hook and searchlight
  the Chinook, Caracal and Griffon use (with Transport Helicopters), whether the Lightning runs on batteries (with Vanilla Vehicles
  Expanded - Tier 3), and whether vehicles keep Vehicle Framework's own Health tab. Each answer starts as the setting you have.

## [0.575.0] - 2026-12-10 - Draft

### Added

- **The setup wizard asks about aircraft and crewless runs.** Under Vehicles and travel it now asks whether aircraft fly at their real
  speeds, whether enemy air defences fire at your aircraft (and, if so, how much risk one with nobody aboard takes), whether crewless
  aircraft need a radio link home and how long they circle without one, and how much radio reach a crewless supply truck needs and
  what it does out of reach. Before you start, it asks whether our windows mark what changed. Every answer is the setting you already
  had unless you change it, and only the Harsh style turns air defences on.
- **For modders: every setting the wizard offers is asked.** A setting registered for the wizard that no question names, and is not
  listed with a reason as settings-window only, now fails the checks, so no promise that the wizard offers a switch goes unkept.

## [0.574.0] - 2026-12-10 - Draft

### Changed

- **The setup wizard names only the other mods that matter.** What we found shows a line for another author's mod only where we fix a
  fault in it, change how it plays, or step back for it, rather than every tie-in, so a player is not buried in detail. Two new lines:
  Vehicles at Work's trips and The Dead Man's Switch - Expedition's air defences.

## [0.573.2] - 2026-12-10 - Draft

### Fixed

- **Loads stayed off under a running engine.** A vehicle's lights, radios, heaters and other loads put out to keep enough in the
  battery to start the engine (often on a cold reading, such as an aircraft at cruising height) stayed out for good once its engine
  ran, because a full battery never counts as charging. Now nothing is held out while the running engine's generator or a grid carries
  the loads; a generator that cannot keep up still sheds loads as before.
- **An aircraft set to airdrop said nothing when it could not drop.** With other authors' aircraft on D'thorga airdrops, a C-17 in its
  airdrop mode with nothing to drop refused every place on the world map with only a sound. It now offers one choice that says why, and
  that its mode must be point-to-point to fly there and land.

## [0.573.1] - 2026-12-10 - Draft

### Fixed

- **The Osprey's cabin no longer shakes the view.** The cabin's little map was only 3 cells wide, too narrow for the game's camera,
  which keeps 2 cells from every edge and so jumped between two places every frame. The cabin now has its own wall, one cell round it,
  and its map is never narrower than the camera needs.
- **Prisoners carried into a cabin are laid on a litter, not left by the door.** With the map's edge as its wall the game took the
  cabin for open ground, which can never be a prison cell, so a prisoner had no litter. Inside its own wall it is a room: a prisoner
  goes to a litter for prisoners, a downed enemy is captured onto one (the order now reads Capture), and a slave goes to one for
  slaves. The cabin's litters turn to prisoners' all together, as beds do in any prison cell, and only while none holds one of our
  own people; otherwise the person is set down with the reason. A drafted colonist lays them down too.

### Save compatibility

- Safe to add to a running colony. A cabin already open keeps its old shape, and still shakes and holds no prisoners, until everyone
  has left it; it then closes and opens again with its wall the next time someone goes in.

## [0.573.0] - 2026-12-10 - Draft

### Added

- **Scout round a place** (UA15). An aircraft in flight has a new Scout round button: it flies to the place you choose and circles a
  wide ring two tiles out, searching, until its fuel says turn for home. With nobody aboard it goes quiet as it is sent and searches by
  listening: a direction-finding set aboard finds an air-defence site it hears from two places on the ring and puts it on the world
  map. Switch its radar back on to search the sea and send the picture home. On turning home it says how many sites were found while
  it searched. Its button has its own picture, drawn by script.

### Save compatibility

- Safe to add to a running colony: a scout's hold saves two more values with its flight, and an older save's holds stay plain holds.

## [0.572.0] - 2026-12-10 - Draft

### Added

- **Routes round known air defences** (UA6). An aircraft flying itself with nobody aboard now takes a way round the enemy air defences
  your colony knows of, through one turning place, wherever that is clearly safer and it carries the fuel for the longer way. It does so
  even when going straight would be within the risk you allow, and waits only when no way round is safe enough. When an enemy radar tracks
  it on the way, it turns round the defences it has just learnt of. With a crew aboard, the question before a risky flight offers Go round,
  with its chance. Only sites you know of count; with "ignore air defences" on, it flies straight as before.

## [0.571.0] - 2026-12-10 - Draft

### Changed

- **The setup wizard asks questions, chosen by the mods it finds.** Each mod's page of settings is now a few plain questions,
  grouped by topic and shown only while the mods they are about are loaded; some follow from an earlier answer. A first question,
  how you like to play (Gentle, Standard or Harsh), picks a first answer to the rest, unless you have already chosen those settings.
- **What we found.** Before the questions, the wizard shows each D'thorga mod you have, then what ours does with each other author's
  mod you have loaded, one line each, folded under our mod.
- **A mod added later brings only its own questions.** The wizard opens again by itself with that mod's card, lines and questions,
  and a question changed in an update is asked again on its own; your other answers stay as they were.
- **One restart prompt** for the settings window and the wizard.

### Save compatibility

- Safe to add to a running colony: the wizard writes only settings. If you finished the first wizard, it opens once more with the
  new questions, showing the settings you already have as your answers.

### For modders

- PhobosSetupPageDef is now a mod's card only (order, version, guideUrl): its settings, presets, otherMods and moreSettings fields are
  gone. Questions are PhobosSetupQuestionDef (topic, order, version, whenMods, whenAnyMod, unlessMods, whenAnswers, and either setting
  with gentle and harsh, or answers that set registered settings), grouped by PhobosSetupTopicDef; a line about another mod is a
  PhobosTieInDef (packageIds, standsDown). How to write them: docs/framework-modding.md.
- The UI kit gains KitSteps (a step list), KitChoice (answer cards and a strip of answers) and KitRestart (the restart prompt), each
  in the kit's gallery. The PhobosFramework_SettingsRestart keys are replaced by PhobosKit_Restart keys.

## [0.570.0] - 2026-12-10 - Draft

### Added

- **Going quiet** (UA9). A vehicle with a radar has a Go quiet switch beside its radar scope, on the vehicle and on its flight. Quiet, its
  radar is off the air: enemy listening posts no longer hear it or send aircraft after it, and it sees nothing on radar. A direction finder
  and the warning receiver keep listening. A crewless aircraft goes quiet by itself when an enemy radar tracks it; switch it back on and it
  stays on the air from then on.

### Save compatibility

- Safe to add to a running colony. The quiet switch of each vehicle is saved with the game.

## [0.569.0] - 2026-12-10 - Draft

### Added

- **Terrain following** (UA10). An aircraft with a terrain-following radar switched on flies each leg about 60 m over its highest ground,
  under the height where enemy radars lose it against the hills. The thicker air low down changes its speed and fuel as any height does:
  a jet or a propeller aircraft goes slower and burns more for each tile, a helicopter burns less. Its flight readout says why it flies low.

### Fixed

- **Enemy air defences judged an aircraft's height over the sea, not over the ground.** Over high ground a plane looked higher to them
  than it was, so it was seen sooner and the ground's clutter never hid it. Every radar now reads its height over the ground beneath.

### For modders

- An electrical load's new followsTerrain marks a terrain-following radar: while it is fitted and switched on, legs are flown at
  CruiseRule.TerrainFollowingMetres over their ground (CruiseLimit.Low). AirCombat.MetresOverGround gives an aircraft's height over a
  tile's ground, for anything that asks.

## [0.568.0] - 2026-12-10 - Draft

### Added

- **Move cargo between parked vehicles** (your card of 10 Dec 2026). A parked vehicle's new Move cargo button opens a window: pick the
  other vehicle, choose goods each way, and your haulers carry them across, several at once. Each vehicle's load after the move is shown,
  and an order that would overload one is refused. Stop moving cargo calls the rest off.
- **Idle to charge** (your card of 10 Dec 2026). A switch on a parked vehicle: its engine starts when the battery runs low, or when the
  battery has switched things off, and idles until the battery is about half full. Fuel burns at idle.

### Fixed

- **Asked before a caravan leaves vehicle cargo behind** (your report of 10 Dec 2026: forming a caravan at a camp to move goods from a
  HEMTT to an Osprey lost the HEMTT's load). When a caravan forms again to leave a place, goods in a vehicle that are not ticked to go
  are set down on the ground and lost with the place. The game now names them and asks first, and points to Move cargo, since forming a
  caravan puts goods wherever there is most room rather than in the vehicle you meant.
- **A system the battery switched off says why.** A fitting held off by the charge reserve now says the battery is keeping enough charge
  to start the engine (or to stay off flat), and how to get it back, rather than only that it has no power.

### Save compatibility

- Safe to add. Idle to charge and goods waiting to be moved are saved; a save without this version starts with none.

## [0.567.0] - 2026-12-10 - Draft

### Added

- **Escort: an aircraft that follows a convoy or another aircraft** (autonomous aircraft, UA16). An aircraft flying on the world map has
  a new Escort button: choose one of your convoys or other aircraft, and it flies there and circles over it, following wherever it goes,
  until its fuel says turn for home or what it guards leaves the world map. With a repeater kit and a radio it is a flying relay over
  them, so trucks with nobody aboard keep getting their orders far from home. End escort sends it home at once. The button is greyed,
  saying why, when nothing of yours is out to escort. It borrows the Fly to picture until its own is drawn.
- **An escort warns of threats near what it guards.** With its radar switched on, it tells you once of each hostile or unknown aircraft,
  missile or moving convoy its radar sees close to its charge, and which way from it. With no radar, or with it off, it sees nothing to warn
  of.

## [0.566.0] - 2026-12-10 - Draft

### For modders

- **EconomyRule: a living economy's arithmetic, game-free** (D'thorga Radio Framework 0.367.0's living economy is its first user):
  output against an 8-quadrum trend, Boom and Recession with hysteresis, hardship for loans, spill between trading partners, a besieged
  test, and the cause of each quadrum; EconomyPlace keeps a place as one readable saved line. No dice: every figure is an input.
- **PhobosWidgets.PeriodGraph**: lines over periods (quadrums, years) instead of hours, with shaded bands that carry their word (so a
  boom and a recession are told apart without colour) and marks saying their cause; and **Sparkline** for a plain list of values.

## [0.565.0] - 2026-12-10 - Draft

### For modders

- **A battery for a carried thing: CompProperties_PhobosCarriedBattery**, with its game-free CarriedBatteryRule. The owning mod says
  when the thing is in use; the battery charges while the thing lies beside anything on a power net with power, warns at warnShare and
  will not run at floorShare, under the shared rule that stored charge is never flattened by surprise. Its figures are hoursOfUse,
  hoursToCharge, warnShare and floorShare; the Def needs tickerType Rare to charge. D'thorga Radio Framework 0.364.0's field laptop is
  its first user.

## [0.564.0] - 2026-12-09 - Draft

### For modders

- **WorldPlaces.PlayersPlace: whether a map is a place of the player's**, a home or a place their faction holds, such as Odyssey's
  camp, which the game never counts as a home. For what should work wherever the player has set up; ask the game's IsPlayerHome for what
  truly means home. D'thorga Radio Framework 0.359.1 is its first user, for radios at a camp.

## [0.563.0] - 2026-12-09 - Draft

### Added

- **Batteries are never flattened by surprise** (the owner's shared rule of 9 Dec 2026). A vehicle left with its fridge, radios, radar
  or lights on no longer runs its battery flat: as the battery falls toward being too low to start the engine, those loads switch off a
  few at a time, comforts first and lights last, each saying why on the Systems tab, with one message naming them. The engine still
  starts, and they come back on by themselves once it has charged the battery. Electric vehicles keep a fifth of their charge instead.
- **Your order still stands**: a load you switch back on while the battery is low stays on, with a warning that the battery may now run
  flat. Cabin oxygen is never switched off while anyone is aboard; you are warned instead.

### For modders

- **ChargeReserveRule, a game-free rule for any stored charge with ranked loads**: which ranks go out as a reading falls toward a floor,
  and when they come back. Vehicle loads take part through the shedOrder they already have; a new keepWhileAboard field marks life
  support. The figures are the vehicle rules Def's reserveHeadroom, reserveRecoveryMargin and reserveFloorCharge.

## [0.562.0] - 2026-12-09 - Draft

### For modders

- **A bar for a step of set length that shows from any distance**: JobWaitToils.WithDelayBar. The game's own bar for such a step
  shows only when the camera is close.

## [0.561.0] - 2026-12-09 - Draft

### Added

- **A town's vehicle may ride with its traders on the road**, with VehicleRaid Framework on: the land vehicle the town would send
  as its truck, as often as VehicleRaid says a town keeps vehicles. The party's panel names it, and in a fight with the party it
  stands parked by their goods, empty and theirs, for you to take.

### For modders

- **IRoadPartyVehicles**, set on RoadParties.Vehicles: which vehicle rides with a town's party, and parking it on a fight's map.
  The vehicles' assembly fills it. A party's vehicle is saved with it.

## [0.560.0] - 2026-12-09 - Draft

### For modders

- **LoanRule**, the arithmetic of a credit union loan: how much a town lends by trust from its own silver, daily simple interest carried
  in fractions, the total due on the day, the wait before the next loan, and how a missed loan is answered by how heavy the debt is. Every
  sum takes an economy "mood" figure, 1 for now. Used by D'thorga Radio Framework's credit union loans.

## [0.559.0] - 2026-12-09 - Draft

### Changed

- **Aircraft fly at real speeds between places** (owner, 9 Dec 2026: the Osprey felt "way, WAY, too fast"). Every aircraft crossed the
  world map at five to six times its real speed: the Osprey at about 2,650 km/h against its real 446, faster than the Harrier. Now each
  flies at its real cruising speed, a tile counting as about 30 km, so the Osprey covers about 15 tiles an hour. Each burns less fuel an
  hour to match, so its range is unchanged. Real speeds come from a table other mods can add to; an aircraft with no real figure flies at
  a fifth of its author's speed. Radio and radar reach are not affected.

### Settings

- New: Aircraft fly at real speeds between places (Aircraft section). On by default (owner's choice); off puts every aircraft back to
  its author's speed, at once.

### Save compatibility

- Safe to update mid-game. An aircraft already in flight takes its new speed from its next stretch.

## [0.558.0] - 2026-12-09 - Draft

### Added

- **Trading parties on the road can be met** (living region LR37, for the Radio Framework's traders on the ground). A caravan stopped on a
  party's tile can trade with it in the game's own trade window, or attack it: the party's faction turns hostile as for a town attacked,
  and the caravan fights the party's people, made as the game makes a trader caravan, on a map of its own. A party waits up to half a day
  for a caravan stopped with it. The sending mod says whether attacking is allowed and hears of each attack.

## [0.557.0] - 2026-12-09 - Draft

### Added

- **Vehicles too big for a dyno bay** (owner, 9 Dec 2026, for the Globemaster). A vehicle at least 20 cells long has its tunes, grade
  changes, overhauls and diagnoses done where it stands, as if parked at a dyno bay, and is never sent on a bay trip. The C-17 (29 long)
  qualifies; no truck does.

### Settings

- New: Vehicles too big for a dyno bay (Fittings section). Off, 12, 16, 20 or 30 cells or longer; default 20 (agent default).

### Save compatibility

- Safe to update mid-game.

## [0.556.0] - 2026-12-09 - Draft

### Added

- **Travellers on the ground** (for the Radio Framework's traders on the ground). A world object that walks a way from one town to another,
  drawn between tiles as it goes, hidden until its sender says the player knows of it, with its panel in the inspect pane.
- **Ways that keep to the roads.** A way between two places follows the roads wherever they go, leaving them only where it must, or the
  game's own pathfinder by choice. Each pair is worked out once and kept for the session.

### For modders

- RoadTravellers.Send puts a traveller on the map; RoadTravellers.ShowAll and WorldObject_PhobosRoadTraveller.Panel let the sender decide
  what is shown. RoadRoutes.Between gives a way, by road or by pathfinder.

## [0.555.0] - 2026-12-09 - Draft

### Added

- **Attacks on the road** (for MD17 #3 in the Radio Framework). A place on the world map where somebody's couriers hold out against
  attackers with the goods they carry. Go there within the time they can hold out and fight beside them; win while one still stands, and the
  goods still on the ground go on with them. After that time, part of the goods lies there under guard for a few days.

### For modders

- RoadAmbushes.Make puts such a place on the world map, and RoadAmbushes.Register tells its sender how it ended, by name, as
  TownTrucks does. RoadAmbushes.AttackersFor picks who attacks. WorldPlaces.FreeMiddle finds a free tile near the middle of the way
  between two places (moved from the Radio Framework's world meetings).

## [0.554.1] - 2026-12-09 - Draft

### Fixed

- **Going into a vehicle's cabin threw you straight back out.** The colonist did go through the door, but the step that follows read
  the vehicle from the order they had just finished, and failed. The game then left them standing idle inside, and an idle colonist in a
  cabin walks out, so they came straight back out (seen on the V-22 Osprey). The cabin's way in and way out now keep hold of the vehicle
  before anyone goes through.

## [0.554.0] - 2026-12-09 - Draft

### For modders

- **MarketMemoryRule**, the market that remembers (MD17, for D'thorga Radio Framework 0.345.0): whether orders have left a town short of
  a good, the price factor of its neighbours, whether deals make a regular, and a regular's discount. Game-free, with tests.

## [0.553.1] - 2026-12-09 - Draft

### Fixed

- **A town's truck greyed with the wrong reason without VehicleRaid Framework.** With Vehicle Framework but not VehicleRaid, the
  button said the town keeps no road vehicle; it now says the truck needs VehicleRaid Framework. VehicleRaid stays optional, by your
  choice of 9 Dec 2026.

## [0.553.0] - 2026-12-08 - Draft

### Added

- **A town's truck drives in, parks and goes home** (MD17, for D'thorga Radio Framework 0.343.0's ordered goods). With Vehicle Framework
  and VehicleRaid Framework, the town's own land vehicle, of those VehicleRaid says it keeps, enters at the map's edge with its crew,
  parks near where traders wait, and its driver gets out to trade beside it. When it is no longer wanted there, or its stay is over, the
  driver boards and it drives off the map. Shot up, it stays where it stopped.

### For modders

- **TownTrucks**, in Phobos.Framework.Trade: ask why a town cannot send its truck to a map, send it with a trader kind and a stay, and
  register by name how to ask whether a run of yours is still wanted. **TownVehicles.Keeps**: the vehicles a town keeps, from the
  same seeded roll as its sheet's guess.

## [0.552.0] - 2026-12-08 - Draft

### For modders

- **LedgerRule, the sums of an account at a town's credit union** (MD18, for D'thorga Radio Framework 0.342.0): the joining tie, the
  quarter's dividend rounded down, a transfer's fee by distance, what may be taken out above the joining share, the part honoured when a
  town falls, whether a statement is behind, and whole quarters due. Game-free, with tests.

### Fixed

- **A vehicle's radar no longer misses the radio's jammer check while a save loads.** Listing the radars on a map could set up a
  vehicle's systems for the first time, which asked the radio for the same list again and got an empty one. A radar whose vehicle has not
  set up its systems yet now waits for the vehicle's first moment of play, about a second.
- **The screens check no longer saves black pictures as taken.** A screen the game could not read (on night run 28, all 24 of them) is
  now passed over with the reason, so a run that saw nothing says so.

## [0.551.1] - 2026-12-08 - Draft

### Fixed

- **No more "More than 1 pipe comp in the same cell" under parked trailers and crew water tanks** (Dubs Bad Hygiene). A shower trailer's
  waste tank or water feed, or a crew water tank, could be laid on a cell where the vehicle's hidden plumbing already had a pipe, and the
  error then came back at every load. The hidden pipe now makes way for the tank, and a save that already has both is cleared the next
  time the vehicle's pipes are looked at. A pipe you built yourself is never removed.

## [0.551.0] - 2026-12-08 - Draft

### For modders

- **Rows of goods with the game's count box are shared** (TransferRows, moved from the vehicles into the Framework's core, with an optional
  column such as a price). The depot and townsfolk cargo windows use it as before, and the Radio Framework's window for ordering goods
  from towns uses it too.

## [0.550.0] - 2026-12-08 - Draft

### For modders

- **One rule for goods somebody wants** (GoodsWanted, in the Framework's core): what a trader or a town asks for and how many, made goods
  first where asked. The Radio Framework's trader calls and production orders use it, and goods ordered from towns will.

## [0.549.0] - 2026-12-08 - Draft

### Added

- **Other mods' vitals monitors count as vitals monitors** (your report of 8 Dec 2026). A new shared check takes any
  bedside facility that gives a bed what the game's monitor gives (better tending, faster immunity and safer surgery) as a vitals monitor,
  whatever its name: in your game, the wall-mounted vitals monitor and VFE Medical's vitals centre. Props that only look like one, such as
  the ancient vitals monitor, give nothing and do not count.

## [0.548.1] - 2026-12-08 - Draft

### Fixed

- **Loading a save with an aircraft whose radar is built in no longer closes the game** (your crash of 8 Dec 2026, a stack overflow
  while the map loaded). Since 0.547.0, asking whether a built-in radar was sending asked whether it was jammed or on standby, and
  both of those asked the map's radars again, without end. Whether it sends now asks only whether its radar works. As a safeguard,
  a radar or jammer list that is asked for again while it is being read answers with nothing, and says so once in the log.

## [0.548.0] - 2026-12-08 - Draft

### Added

- **Raid vehicles fall behind under our jamming** (VR6, NR5 in docs/development/npc-radios.md; your card of 8 Dec 2026). When the D'thorga Radio
  Framework finds our jammers drowning every band of a raid's radios where it comes in, VehicleRaid Framework's vehicles for that raid hold back in its
  own "hold, then assault" way for a while before going in, as if they had lost touch. The raid itself is unchanged.

## [0.547.0] - 2026-12-08 - Draft

### Added

- **An aircraft's built-in radar gives a radar picture** (UA3, the autonomous aircraft record, step 3): a loadout's avionics can now
  carry its radar's figures, so a radar built into the aircraft shows on the scope as a fitted one does, working whenever the
  aircraft's radar works. A fitted radar still comes first.

### For modders

- AvionicsFit.radarSet takes a CarriedRadarExtension's fields; CarriedRadars.BuiltIn(vehicle) reads it.

## [0.546.0] - 2026-12-08 - Draft

### Changed

- **A raid vehicle's crew count for themselves, not the vehicle** (VR13; your word of 8 Dec 2026: "Shouldn't a lost vehicle count as the
  vehicle's occupants that were present at the time, and only then, if they happened to die, or be captured"). From 0.543.0 a VehicleRaid
  raid vehicle lost counted as three of its town's fighters. Now each of its crew killed, downed or taken counts one, and a wrecked vehicle
  counts nothing by itself.

### Added

- **Raiders who go home give their town its fighter back** (your word, the same day: "they could be sent back in a prisoner exchange").
  One counted as downed or taken who later leaves alive with their own people (carried off by friends, released, ransomed or exchanged) is
  taken off the town's losses, for the raid's own people and a vehicle's crew alike. One who joins the colony stays lost.

### Save compatibility

- Safe to update: the town losses' record gains a short list of those who may yet go home, empty in an older save.

## [0.545.0] - 2026-12-08 - Draft

### Added

- **A crewless aircraft keeps its round only while its radios reach home** (UA4, the autonomous aircraft record, step 2; your cards of 8
  Dec 2026): with nobody aboard, its orders come by radio. With D'thorga Radio Framework, its radios are weighed from its cruising height
  to home, straight or through a relay mast or another aircraft with the repeater kit. When the link is lost it says so and flies on for
  a moment; then it circles where it is (a letter says so) for up to an hour, as the settings give, and its fuel can cut that short. If the
  link comes back it flies on to its stop; if not, it gives up the round and flies home (a letter says so). Two new settings, under
  Remote control: **Crewless aircraft need a radio link** (on) and **How long it circles without a link** (1 h). Without the Radio, or with
  the setting off, crewless rounds fly as before.

## [0.544.0] - 2026-12-08 - Draft

### Added

- **The marine radar is drawn on the boat** (the owner's picks of 8 Dec 2026, from the card on the radar's picture): its long scanner on
  the boat's middle line while it is fitted, and the crated part as its icon in the fitting lists.

## [0.543.0] - 2026-12-08 - Draft

### Added

- **A town's vehicles follow the town** (VR12 in docs/development/vehicleraid-tie-in.md; your answer of 8 Dec 2026, "Patch it, yes, and
  should the storyteller have a say, maybe?"). With VehicleRaid Framework, the vehicles waiting at a town or an outpost were the same for
  every town of a faction, whatever its size. Now a village keeps about half, a city up to twice, a town still weakened by beaten raids
  fewer, and a storyteller that allows little trouble just now a little fewer again (never more). Raids are untouched. Behind **Beaten
  raids weaken their town**.
- **Raid vehicles lost count against their town** (VR13): a VehicleRaid raid vehicle destroyed, downed or captured counts as about three
  of the home town's fighters lost, as its raiders do.

### For modders

- **TownVehicles** (Phobos.Framework.WorldMap): a town's vehicle share, a guess at what it keeps, and the home town of a VehicleRaid raid
  vehicle; **TownLosses.HomeOfRaid** gives a raid's home from its people.

## [0.542.0] - 2026-12-08 - Draft

### Added

- **Two settings for crewless aircraft and air defences** (UA5; your answer on the Decisions page, 8 Dec 2026): **Most risk a crewless
  aircraft takes** (1%, 5%, 10%, 25% or 50%; 5% to start) decides when an aircraft with nobody aboard flies a leg past air defences you
  know of: no more than that, it flies on and says so; more, it stays, says which sites and the chance, and flies on once the way is
  clear. **Crewless aircraft ignore air defences** (off to start) sends it regardless. Both sit under **Enemy air defences fire at your
  aircraft** in D'thorga Framework's settings. Before this, a crewless round stayed at any risk worth a word.

## [0.541.0] - 2026-12-08 - Draft

### For modders

- **A building upgrade can hide another's overlay** (hidesOverlayOf on a building upgrade Def): while it is fitted, the upgrades it
  names are not drawn, where its picture takes their place. First used by D'thorga Radio Framework 0.330.0's taller jammer mast.

## [0.540.0] - 2026-12-08 - Draft

### Added

- **Flight code can ask an aircraft's sensors** (UA1, the autonomous aircraft record, step 1): a link through which the coming crewless
  missions ask what the aircraft's own radar sees (what, whose, which way, how far and how high), whether its direction-finding set works,
  and whether a hostile jammer covers it. D'thorga Radio Framework answers it; without the Radio the answers are "nothing seen". It is
  asked only when a mission asks, so it adds no work while nothing asks. Nothing changes in play yet.

### Changed

- **An aircraft with nobody aboard no longer waits on a yes/no box before a risky launch** (UA5): the box asked before flying where
  known air defences may fire, and with nobody aboard to answer it a crewless round could stall. Now a crewless round weighs its next leg
  before it leaves: where known air defences would fire, it stays, and its inspect line and a message say which sites and the chance of
  a hit; it flies on once the way is clear. A launch with a crew aboard still asks.

## [0.539.0] - 2026-12-08 - Draft

### Changed

- **One fuel rule for every flight that must get home** (UA7, the autonomous aircraft record, step 1): a round's leg, the way home after
  a job on a tile, and holding over a tile each kept their own fuel margin. They now ask one rule, which later crewless missions will
  ask too. Every figure is as before: a round's leg needs exactly its fuel (the owner's choice), the way home 15% more, and a hold
  15% more over the way home and two tiles. Nothing changes in play.

## [0.538.0] - 2026-12-08 - Draft

### Added

- **A marine radar for boats** (RMV5, slice 22; the owner's "Build it now", 8 Dec 2026): boats get a radar scanner mount, never
  submarines, and a marine radar fitting for it, made from materials. With D'thorga Radio Framework, switched on, it sees other boats at
  sea, still or moving, and aircraft flying low, on the boat's own radar scope. Every figure is authored. Not drawn on the boat yet.

## [0.537.0] - 2026-12-08 - Draft

### Changed

- **VehicleRaid Framework's Hover Config list shows only what can fly** (the owner's screenshots and card of 8 Dec 2026, VR9): its list
  held every vehicle in the game, so our tractors, ploughs, chaser bins and trailers filled it, each marked "No hover". Ours that cannot
  fly are now left out of that list; our aircraft, the Osprey and every other author's vehicles stay. Its raids and other lists are
  unchanged. A soft dependency: without VehicleRaid Framework nothing changes.

## [0.536.0] - 2026-12-08 - Draft

### Changed

- **A vehicle waiting on a supply nobody has says where it is made** (the owner's report of 8 Dec 2026: broken windscreens
  everywhere and none re-glazed): re-glazing needs a laminated pane (or armoured panes), and none had ever been made, but nothing
  said so. A repair's waiting line now adds, for each supply not on the map, the bench that makes it ("laminated pane is made at a
  machining table"). It works for every repair, not only glass.
- **The glass-gone alert says how glass is put back**: it wrongly told you to load panes into the cargo by hand. Haulers bring them
  from your stores; it now says so, and names the chain (plastic film from chemfuel, then laminated panes, armoured panes or vision
  blocks, all at a machining table).

## [0.535.0] - 2026-12-08 - Draft

### Added

- **VehicleRaid Framework's Auto-fill leaves our work vehicles out** (the owner's choice of 8 Dec 2026; VR5 in docs/development/
  vehicleraid-tie-in.md): its Auto-fill put every vehicle in the game into every faction's raids, tribes included, so tractors,
  ploughs, trailers and tankers came with raiders. A vehicle of ours now goes in only when its Def is marked fit for raids (for
  modders: the PhobosRaidVehicle extension); other mods' vehicles are untouched, and any of ours can still be added by hand in its
  window. Without VehicleRaid Framework, nothing changes.

## [0.534.1] - 2026-12-08 - Draft

### Fixed

- **Tapes and tape wallets keep their book parts when a save loads**: their Defs left out the list of what reading them does (they
  have none), and the game's code for readable things fails on a missing list. It then dropped that part from every tape, with one
  error each in the log (44 in the owner's save). With an empty list they load whole and quietly. A gate test now holds every book
  of ours to it.

## [0.534.0] - 2026-12-08 - Draft

### Added

- **Whether a raid may bring VehicleRaid Framework's vehicles** (the owner's word of 8 Dec 2026; VR2 in docs/development/
  vehicleraid-tie-in.md): a shared reading of its settings, for the Radio Framework's warnings. With it installed, a faction it has
  vehicles set for is known to "may bring" them; without it, nothing changes.

## [0.533.0] - 2026-12-08 - Draft

### Added

- **VehicleRaid Framework's aircraft fly to our radar and air defence** (the owner's word of 8 Dec 2026; VR1 in docs/development/
  vehicleraid-tie-in.md): its raiders' aircraft and hover vehicles were taken for parked, since it marks them airborne in its own way.
  With it installed, they now show on the radar scope at their height and air defence can engage them. Nothing is needed: without it,
  nothing changes.

## [0.532.0] - 2026-12-08 - Draft

### Fixed

- **Fewer config errors at start** (NF4, the new-mods review of 7 Dec 2026): the fuel pump and depot bay tanks say they burn nothing, the
  camp table and stool are filed under furniture once, the canvas flap no longer asks for a stuff it has none of, and four engine sounds
  that run continuously use the game's mode for such sounds. Nothing in play changes.
- **One stock of flares again with Supplemental Framework for VTOL Vehicle** (NF1, the new-mods review of 7 Dec 2026): that mod swaps the
  Hind's, Mongoose's, Prowler's, Chinook's, Caracal's, Griffon's and C-130's flare dispensers for its own, which our "his stock, our world
  map" rule did not know, so our dispensers were offered again beside his. It now reads that dispenser too, so the C-130 joins the rule.
- **The C-130's guns scatter by their accuracy as the other jets' do** (NF3): its turrets are Supplemental Framework for VTOL Vehicle's
  own, now patched like the jets' copies, with Combat Extended as without.

- **A new Framework version no longer changes every mod built against it** (the owner's card of 7 Dec 2026): every assembly's own
  version is now its first number only (0.0.0.0), with the real version kept as its file and product version, so a mod whose code is
  unchanged builds to the same bytes and is no longer offered for reinstall. Every mod's assembly changes once, with this. For
  modders: read a mod's version with BuiltVersionRule.Of(assembly), never its assembly version; the test notes, the kit's pictures
  and the run harness now do.

- **Three of the UI kit gallery's titles fit their window** (seen in night 26's pictures, 6 Dec 2026): the rows, buttons and
  missing-picture titles were cut off with "...". Each is shorter now; the samples below them already show the rest. For modders.

### Added

- **Spare and salvaged vehicle parts can be smelted** (the owner's answer of 8 Dec 2026): the electric smelter has a smelt vehicle parts
  bill, giving about half a part's steel back. A new bill takes salvaged parts only, until you allow others in its filter.
- **A vehicle's info card counts crew and passengers apart** (the owner's screenshots, 8 Dec 2026), for any author's vehicles: the
  Osprey read "Crew 27" for two pilots, a crew chief and 24 passengers, and now reads Crew 3 and Passengers 24. A seat is a passenger
  seat when it works nothing and its role is named as one; hovering either row lists its seats. The inspect line for an aircraft's
  hold now reads "Vehicle hold" and says it takes vehicles, so it is not taken for the cargo limit.

- **Every vehicle gun says what it fires** (the owner's screenshots, 8 Dec 2026), for any author's vehicles. Each gun's section of
  the info card gains an Ammunition row (the calibre, such as 7.62x51mm NATO, with a link to read about it) and a Rate of fire row
  (up to so many a minute), where before both were hidden in the hover text. Every upgrade that adds a gun ends its description with
  one line for it: what it fires, the rounds it holds, its reach and its rate.

- **The booster pack, jump-start kit and vehicle parts kits can be made four at a time** (the owner's list of 8 Dec 2026): the
  engine, gas turbine, transmission, reduction gearbox, drivetrain and electrical kits each have a second bill, x4, for four times the
  work and the cost.
- **Several colonists can work on one vehicle or building job at once** (the owner's rule of 7 Dec 2026, "many hands";
  docs/development/many-hands.md): services, diagnoses, repairs with supplies, camp and trailer set-up, hitching up and sling hook-ups
  on any vehicle, upgrades and ordinary repairs on ours, and building upgrades. They share one figure of work left, so two finish in
  about half the time, and when one finishes the rest stop quietly. A small vehicle or building takes 2, a medium one 3 and a large
  one 4. New setting, Colonists on one vehicle job (Vehicles, repairs, service and fittings): by size, or one or two fewer or more.
  A service no longer takes one mechanic only.

- **The game can check itself at start-up, for the tools** (GR1, the owner's go of 6 Dec 2026; docs/development/game-runs.md):
  started with -dthorga-run=startup:FOLDER, the game loads, waits at the main menu, writes FOLDER/run.json (the game and Framework
  versions, and the mods it loaded) and closes itself; phobos-modkit's game-runs reads the log for what went wrong on the way.
  The UI kit's picture run is a kind of run too (kit-pictures), and still answers its own argument. Started without the argument,
  nothing happens, so players never meet it. For modders and the tools.
- **The game can take pictures of our screens on a copy of a save, for the tools** (GR3, the owner's go of 6 Dec 2026;
  docs/development/game-runs.md): started with -dthorga-run=screens:FOLDER, the game loads the save FOLDER/request.txt names, pauses,
  and opens each screen the request lists as a player would (selects a thing, opens its tab, a main button or a window), saving
  each as a picture, and FOLDER/screens.json says what it took and what it passed over, and why. A run now outlives the scene change
  a loaded save brings. Started without the argument, nothing happens. For modders and the tools.
- **A vehicle's hydraulic pump can be heard under its hydraulic work** (S110, 5 Dec 2026): a vehicle's Def names a Hydraulics
  sound, the work loops its hydraulics drive (hydraulicLoops) and how long the pump runs as it sets up or packs up
  (hydraulicSetUpSeconds), and the pump plays while any of that work is under way. D'thorga Vehicles' tipper, drill rig and
  survey truck use it. For other modders too.
- **A turbocharged engine is heard on boost** (the owner's pick, 5 Dec 2026): a soft rush of air over the engine while the
  turbocharger pushes hard, under the one sound volume setting. A whistle was tried first and turned down.

### Changed

- **One list of emitters, which every jammer joins** (GAT5, slice 9 of the 6 Dec 2026 round; docs/development/frameworks-to-gather-2026-12-06.md):
  anything that transmits or senses is an Emitter (Phobos.Framework.Emitters: where it stands, whose, what it does, its frequencies, watts,
  antenna gain, and on or standby) and registers once (EmitterList.Register, or RegisterWorld for one over the world map). Only jammers
  register so far (Emitter.Jammer). For modders: nothing in play changes.
- **One list of jammers for radars, radios and vehicles** (GAT7, slice 8 of the 6 Dec 2026 round; docs/development/frameworks-to-gather-2026-12-06.md):
  a jammer is one shape (since slice 9 an Emitter that jams) and registers once. The jam field shape and JamFields.Register are gone; the
  Busbar's mast and every tie-in's jammers moved over. For modders: nothing in play changes.
- **Every line of ours on the world map is drawn through the world map kit** (GAT3, slice 7 of the 6 Dec 2026 round;
  docs/development/frameworks-to-gather-2026-12-06.md): so far the power line's route while you choose it, a watch station's and a missile site's rings, an uncrewed aircraft's round with its numbered stops, and a vehicle caravan's or aircraft's range line. The kit gains a straight piece,
  the game's own ring of tiles and a place on the screen, for modders. Nothing on screen changes.
- **Three guide chapters open with a painted scene** (the owner's picks, 5 Dec 2026): power lines, help from other factions,
  and drops and rescue from the air, with a water drop on a fire lower down. Docs only.
- **A tanker's sale button has a picture of its own** (the owner's pick, 5 Dec 2026): a tap over a few coins, where it had
  borrowed the game's trade picture. Nothing else in play changes.
- **The README opens with the mod's picture** (the player docs refresh, 5 Dec 2026), the one the game's mod list shows.
  Nothing in play changes.
- **The README lists every setting** (the player docs refresh, 5 Dec 2026). Three it had missed now have rows: the Chinook and
  Caracal's cargo hook and searchlight choices (with Transport Helicopters), and **Litters collect downed enemies as prisoners**. Its
  opening and gotchas are shorter, and point to the Tested in game page instead of listing what passed. Nothing in play changes.
- **The player guide says which part takes which fitting**: the vehicle workshop chapter lists all 81 fittings, grouped by what
  they are for, with the part row to look for in Fittings and tunes (the route kit under sensor bar, the remote control kit under
  control radio bay). A test keeps every new fitting on the list. Docs only.
- **The README's links into the player guide follow its vehicle chapters**: Looking after vehicles became five chapters (vehicle systems, damage and repairs, the workshop, on the road, aircraft and sling loads). Docs only.
- **The README is slimmer**: its gotchas keep only real warnings, about half as long, and what it adds is a short list into the
  guide's chapters. The settings tables gain the 21 settings they lacked, and the README and Workshop draft name what the owner
  has passed, the dyno bay trips and the service yard among them. Nothing in play changes.
- **The fire timings in the gas rules' comments are in game minutes**: a gas pass is about 1.4 game minutes, not one, so a small fire fills a 20-cell room with carbon monoxide in about 72 game minutes, not 50. The owner chose to keep this pace (24 November 2026); nothing in play changes.

### For modders

- **A device a vehicle carries, kept once** (GAT9, slice 10 of the 6 Dec 2026 round; docs/development/frameworks-to-gather-2026-12-06.md):
  VehicleDevices says where a vehicle's device is (on its map, in flight over a world tile at its cruising height, or in a convoy at its
  mast's height), whether it works (its fitting on a standing part, its load able to run) and what it sends out, as an emitter. An
  electrical load can now wear a part while it runs: wearRole, wearSharePerHour and wearFloorShare (a quarter, below which running alone
  never wears it). No device of ours uses it yet, so nothing in play changes; the vehicle radar comes next. The guide is
  docs/vehicle-systems-modding.md, "A device a vehicle carries".

- **The world map kit** (GAT1 and GAT2, the owner's go of 6 Dec 2026; docs/modding/ui-kit.md): one way to draw on the globe, as part
  of the UI kit. Arcs, rings and lines; blips and rough patches with labels, hover cards and a click that selects them; jumps to a
  thing, a world object, a tile or a point. A mark with no world object of its own is selected through one stand-in object that
  follows it and is never saved. Nothing draws through it yet, so nothing in play changes.
- **The radar sum is in the Framework core** (GAT6, the owner's go of 6 Dec 2026; docs/development/frameworks-to-gather-2026-12-06.md):
  the two-way radar sum, rain's loss and the free-space loss under them moved from the Radio Framework into the Framework's rules, so a
  vehicle's radar can use the same sum as the colony's. Every figure is the same as before, checked by the rule tests. Nothing in play
  changes.
- **A getting-started guide for Identity cards, with an example mod** (the owner's request, 5 Dec 2026): docs/modding/identity-cards.md
  now walks from nothing to two cards of your own, step by step, and is on the modders' reference site. Its code is taken word for word
  from examples/DthorgaIdentityExample (a guild card on the usual front, and a travel pass with a front of its own), which the checks
  build, so the guide cannot go out of date unseen. Nothing in play changes.
- **The sums for a sea with wind and waves, before anything uses them**: the wind and wave height at any place and hour from the world's seed, what a boat of a given size can take, and which cell beside a boat her goods belong on. Nothing in play changes yet. The design is docs/development/working-boats.md.

### Balance

- **Field kits and vehicle parts stack to ten** (the owner's list of 8 Dec 2026): the soil test kit, jump-start kit and booster
  pack were one to a stack, and the engine assembly, gas turbine assembly, transmission, reduction gearbox, drivetrain and electrical
  kits, vehicle extinguisher and suppressant bottle five.

## [0.531.0] - 2026-12-07 - Draft

### Added

- **A vehicle contract may come from a town that writes**: with D'thorga Radio Framework, a town in reach may offer one by letter, and
  the contract is then that town's. For modders: the contract quest keeps a settlement already set on its slate.

## [0.530.0] - 2026-12-07 - Draft

### Added

- **Papers come in five readable standards** (the owner, 7 Dec 2026: marks were lost on dark paper; docs/development/readable-colours.md):
  hide, parchment, card, glossy and typing paper, each with its own ink, pen and postmark inks. The dark ones (hide, glossy) now sign
  and stamp in light inks. Every ink is held by tests to the contrast figures D'thorga Companion holds its themes to: 4.5:1 for words,
  3:1 for marks, 1.5:1 for lines.

### Fixed

- **A card's edge in its faction's colour always shows**: a colour from any mod, or a gilt edge, is darkened or lightened only as far as
  it must be to stand out from the sheet. QSL cards, Identity cards and joint research papers keep their look otherwise. For modders:
  ContrastRule and PaperRule, game-free, in Rules.

## [0.529.0] - 2026-12-07 - Draft

### Added

- **A postmark can say a hop was jammed** (for modders): it keeps how far jamming raised the noise on the hop, and the hop strip marks
  such a hop. Saves from before load as no jamming.

## [0.528.0] - 2026-12-07 - Draft

### Added

- **A forecast can take help from afar** (for modders): another mod may give it a source that sees further, such as the weather chart by
  radio, and may hear each evening's foretold low. The prevailing wind by latitude is a new game-free rule, with tests.

## [0.527.0] - 2026-12-07 - Draft

### Added

- **A rule for a board game by letter** (for modders): GameByMailRule, game-free and tested, says how a move goes by the players' skill,
  how far ahead either can get, and when the game ends. Nothing in play changes by itself.

## [0.526.0] - 2026-12-07 - Draft

The nuclear pulse's event (the owner's cards of 7 Dec 2026). No setting is new.

### Added

- **Every nuclear burst on a map is told, whatever the radiation setting** (docs/development/nuclear-pulse-and-radio.md, PU1): for
  modders, NuclearBursts.Happened, told by RadiationBursts.Burst before its dose, for D'thorga Radio Framework 0.300.0 to knock radios
  off the air. Antimatter bursts tell nothing. Nothing in play changes without the Radio Framework.

## [0.515.0] - 2026-12-07 - Draft

### Added

- **A meeting point for the fields' advice by post** (for modders): FieldAdvice, where a mod that keeps soil readings says how many
  fields were read lately and a mod that brings advice says what it adds to a harvest, so the two never reference each other; and a
  rule for spreading odds over a number of days. Nothing in play changes by itself.

## [0.514.0] - 2026-12-07 - Draft

### Added

- **A note when a colonist joins someone's job, for testing** (many hands, slice 2): with the seen-in-play setting on, a colonist who
  joins vehicle work or a building upgrade another is already doing is noted, so the test list sees shared work happen.

### Changed

- **A survey or drill rig takes as many operators as other vehicle jobs** (many hands, slice 3): everyone who could stand beside it
  could work it before. Now it is 2, 3 or 4 by the vehicle's size, moved by the setting Colonists on one vehicle job.

## [0.513.1] - 2026-12-07 - Draft

### Fixed

- **The ring's rim is a circle**: the faint outline behind the Ties tab's ring of people was drawn as a square box. It is now a circle.

## [0.513.0] - 2026-12-07 - Draft

### For modders

- **KitBands draws two columns joined by bands**, each band as thick as what it carries and each box as tall as its bands, laid out by
  BandLayoutRule; with the mouse over a box, its bands stand out.

## [0.512.0] - 2026-12-07 - Draft

### For modders

- **KitHopStrip draws a journey as a strip of hops**, each as long as it took (HopLayoutRule, with a least width), in its own colour,
  its wait drawn pale. A mail postmark gains waited, how long it waited before it left.

### Save compatibility

- A postmark saves its wait under a new key; older saves load with none.

## [0.511.0] - 2026-12-07 - Draft

### For modders

- **TieReplayRule tells how a tie stood at a past moment**, from when its letters passed: whether it had begun, the share of its letters
  passed, and whether it had gone quiet; with the seasons to stop at. D'thorga Radio Framework's Ties tab plays the seasons back by it.

## [0.510.0] - 2026-12-07 - Draft

The nuclear sky's data (the owner's cards of 7 Dec 2026). No setting is new.

### Added

- **A weapon can say how it darkens the sky for HF** (docs/development/nuclear-pulse-and-radio.md, PU8): for modders,
  PhobosSkyBlackout, a DefModExtension with its reach in km, its loss over the burst at 10 MHz, its fade time and an optional reference
  yield; and SkyBlackouts.Happened, the event a strike tells and D'thorga Radio Framework listens to. Dubs Rimatomics' strike tells it,
  scaled by its yield. Nothing in play changes without the Radio Framework.

## [0.509.0] - 2026-12-07 - Draft

### Added

- **A ring, a new piece of the UI kit**: people or places round a circle in groups, with lines across it between those that are tied;
  with the mouse over one, its lines stay and the rest fade. For modders: KitRing draws it, and RingLayoutRule places its nodes. First
  used by the Radio's Ties tab.

## [0.508.0] - 2026-12-07 - Draft

### Added

- **A promise a town makes to the colony is counted on the town's own trust**, kept or broken, whichever home it was made to (MA13 of
  radio-mail-answers.md). The colony's promises count as before.

## [0.507.0] - 2026-12-07 - Draft

Ties and promises by mail (MA13 to MA15 of radio-mail-answers.md, in the development records), for D'thorga Radio Framework 0.268.0.

### Added

- **A setting, "Promises by mail can be broken"** (Mail section, on): a promise whose day passes unkept lets people down for a few days,
  and the place trusts you a stage less. Off, it simply ends.
- **Ties between places by their letters**: how close a town and the colony, or two of the colony's homes, have grown, in four stages
  (known, familiar, trusted, close), each with what it gives in words. A long silence fades a tie a stage at a time, worked out when it is
  read, never by a tick. A new stage shows as a message, and as a Trust result under the letter that did it.
- **The ledger of promises made by mail**, looked at once a game hour: hope while a promise is open (+2), gladness when kept (+5 for 5 days),
  disappointment when broken (-4 for 5 days), each shown under the letter it answered.

### For modders

- PhobosMailTieStagesDef (PhobosMail_TieStages) holds the stages; a patch adds or changes one. MailTies.StageChanged tells a mod when a tie
  moves. A kind of promise is a PhobosMailPromiseDef with a PhobosMailPromiseWorker that says when it is kept; MailPromises.Keep keeps one
  at once from an event.

## [0.506.0] - 2026-12-07 - Draft

The reply sheet a letter's Answer opens (MA8 to MA10 and MA16 of radio-mail-answers.md, in the development records; the owner's go-ahead of 7 Dec
2026 for slices 2 to 4). No setting is new; D'thorga Radio Framework 0.267.0 gives the first replies.

### Added

- **For modders: replies to a letter** (MailReply, PhobosMailWorker.Replies, PhobosMailReplyDef): what a reply is called and says, its
  size, time and cost, what may come of it as a range ("+2 to +4 goodwill"), and what it sends. A mail kind's worker offers its own; another
  mod adds a reply to any kind in XML with a worker.
- **For modders: the reply sheet** (Dialog_MailReplies), which names the letter answered, lists its replies and sends the one pressed, with
  a way back to a page to write on.
- **For modders: what a letter names, kept as data beside its words** (MailFactsRule), so a reply can read the places and goods it named.

## [0.505.0] - 2026-12-07 - Draft

What came of a letter, kept as data, and the record of what was sent (MA11, MA12, MA40, MA44 and MA67 of radio-mail-answers.md, in the
development records; D'thorga Radio Framework 0.266.0). No setting is new.

### Added

- **For modders: what came of a letter, as data** (MailResult, PhobosMailResultDef): a kind, an amount, how many, how long, who or
  where, and when, kept with the letter and listed under it with a small mark of its kind. Goodwill, favour, mood, opinion and silver
  are defined; another mod adds its own kinds in XML. PhobosMail.AddResult adds one later and marks the letter as having something new.
- **For modders: a record of what was sent** (MailSent, PhobosMail.KeepSent): to whom, what, when, by which way, how it ended, the
  letter that answered it and what came of it. Records count among the letters kept, three to a letter, and go before any letter does.
- **For modders: a list of results to draw** (MailResultsView), and four small marks drawn in code (PhobosMarks.Dot, Diamond, Square,
  Ring).

## [0.504.1] - 2026-12-07 - Draft

D'thorga Framework's share of the mail's faults (radio-mail-answers.md in the development records, MA2, MA5 and MA7; D'thorga Radio
Framework 0.265.1). No setting is new.

### Fixed

- **A letter's Show button names its place with a capital** (MA7): a place the game names itself, such as "lump of compacted
  machinery", showed a small first letter.

### Added

- **For modders: a letter's words as they go on paper** (MailTextRule.OnPaper, MA2): the game's colour tags taken out, bold and every
  other tag kept. D'thorga Radio Framework's letters use it.
- **For modders: a Debug line when a letter comes with a hole in its words** (MA5): empty brackets, two spaces together, or a space
  before a stop, which an empty value leaves. Under Mail's detailed log, so players never see it.

## [0.504.0] - 2026-12-07 - Draft

Dubs Rimatomics' nuclear strike brought in line with InterRim Ballistic Missile's (the owner's report of 7 Dec 2026). No setting is new; D'thorga Patches 0.60.0 gives the figures.

### Added

- **A Dubs Rimatomics strike on a map brings out a base's held reserve first, then gives our radiation**: before its own blast, everyone a
  mod keeps off the map (Custom Base Framework's reserve) comes out, so the blast reaches them, and the strike gives a radiation dose by
  distance and cover and fallout on the ground, as InterRim Ballistic Missile's Mini-Nuke does. Its low yields had none, and 49 of a
  struck town's people walked out of its reserve into ground zero with bruises. Its blast and flash stay Rimatomics' own. Under the
  setting Radiation from nuclear blasts.
- **For modders: a radiation burst can scale with a weapon's yield** (referenceYield): the dose, the fallout's rate and its days grow by
  the blast's yield over the one the figures are written for.

### Fixed

- **The dose letter no longer names someone the blast after the dose destroyed outright**.

## [0.503.0] - 2026-12-06 - Draft

A mount for D'thorga Radio Framework's direction-finding set (0.262.0; EW12 in electronic-warfare.md, in the development records). No setting is new.

### Added

- **A direction finder mount on every land vehicle, boat and aircraft**: a small mount outside, for the Radio Framework's
  direction-finding set, added after a vehicle's other parts so a saved vehicle keeps its parts where they were. Not on a submarine.
  The vehicle standard lists it (VS20).

## [0.502.0] - 2026-12-06 - Draft

The pieces still owed from slice 12 (aircraft-countermeasures.md, in the development records), on the owner's card "Now" of 6 Dec 2026.
No setting is new.

### Added

- **A missile drawn off by chaff or flares is seen going for them**: over a map, a lured missile or rocket flies at the flare (a heat
  seeker, a rocket) or chaff bundle (a radar-guided one) nearest the aircraft, where it will be when the shot gets there, instead of
  at a cell beside the aircraft. Under Combat Extended it still passes through.
- **Your aircraft's warning receiver sounds a tone when a guided missile is launched at it**: soft fast pulses, as quiet as the
  letter bell, over a map you are looking at and on the world map, under the one sound volume setting. A jammed receiver stays
  quiet, and one volley gives one tone.
- **A radar can see the chaff hanging over a map**: where each cloud is, how wide it has bloomed and how dense it still is, for
  D'thorga Radio Framework's scope to draw.

## [0.501.0] - 2026-12-06 - Draft

What two sets of times share, for D'thorga Radio Framework's satellite planner. No setting is new.

### Added

- **The overlap of two sets of spans** (SpanRule.Overlap, KitTimeStrip.Overlap): the stretches both cover at once, with tests. For
  modders; nothing in play changes by itself.

## [0.500.0] - 2026-12-06 - Draft

A chair at a table, for D'thorga Radio Framework's letters to friends (PG14). No setting is new.

### Added

- **Finding a chair at a table, as the game does for a meal** (TableSeats): the nearest chair of the colonist's own, free and safe,
  with a table on one of its sides, within the game's 32 cells. For modders; nothing in play changes by itself.

## [0.499.1] - 2026-12-06 - Draft

The second hidden-buttons sweep, of right-click menus and buttons added to other mods' (the owner's rule of 6 Dec 2026: "Never hide
what is possible unless there's a strong reason for doing otherwise"). No setting is new.

### Fixed

- **Carry into a vehicle's cabin no longer vanishes when the way is blocked**: a colonist who cannot reach the vehicle, or the
  person lying down, sees the order greyed out with "No path", as the litter's carry order already did. Carrying somebody out of a
  cabin does the same.

## [0.499.0] - 2026-12-06 - Draft

Location Matters, rows LM6 and LM7 (location-matters-lessons.md in the development records), on the owner's "Go with your leans", in one
commit as they share files. Two settings are new.

### Added

- **Who may raid a colony** (LM6): a Who may raid tab on each of your colonies on the world map lists your enemies' towns whose raids
  may come there, most likely first, with each one's share of its faction's raids, its size, where it lies and any losses it still
  feels. While it is open, a line runs to each town; clicking one shows it. It reads the rule that gives each raid its home town, and
  changes nothing about raids.
- **Land shapes town sizes** (LM7): every tile's land is scored from its growing season, rain, warmth, plants, rivers, coast, roads,
  hills, caves and pollution. In a world started with the new setting Land shapes town sizes on (the default), towns on good land are
  more often big and on poor land more often small, with somewhat more or fewer people, and a town's pane says how good its land is.
  Towns another mod plans keep their size, and nothing changes in orbit.
- **Also in worlds already under way** (LM7): off by default. Turned on, the land shapes the towns of a world already being played,
  so towns the player knows may grow or shrink; turned off, their sizes are back.

### Save compatibility

- A world started before this version keeps its towns' sizes unless Also in worlds already under way is turned on. Safe to add.

## [0.498.0] - 2026-12-06 - Draft

Location Matters, rows LM4 and LM5 (location-matters-lessons.md in the development records), on the owner's "Go with your leans". No setting is new: both follow "A beaten raid weakens the town it came from".

### Added

- **Raiders shot down on their way in weaken their town** (LM4): those the Radio Framework's air defence brings down before they land
  count as losses for the town the raid set out from, as those downed, killed or captured on the ground already do.
- **For modders: the weakened towns can be read** (LM5): TownLosses.Weakened lists every town still short of fighters, with what it
  feels, when it last lost anyone and the days until it is whole; TownLosses.ShotDown counts raiders lost before they landed.

## [0.497.2] - 2026-12-06 - Draft

Buttons that vanished now stay, greyed out with their reason (the owner's rule of 6 Dec 2026: "Never hide what is possible unless
there's a strong reason for doing otherwise"). No setting is new.

### Fixed

- **Buttons that could be used later stay in view, greyed out with why** (the owner's sweep of 6 Dec 2026): Found a power place
  before its research, Plan a line before any power place stands, a town's power offer where it buys none, Refuel from cargo with
  no fuel aboard, Run engines while the convoy drives, a round's or supply run's buttons before it has stops, hooking up a trailer
  at a depot with none, unloading empty litters, founding a garage where one stands, taking out of a garage with nothing parked,
  and an on-foot caravan's medevac with no radio. Buttons for gear a vehicle lacks, for a state it is not in, and for features
  switched off in the settings stay hidden, as the owner chose.

## [0.497.1] - 2026-12-06 - Draft

A small saving found in the owner's recording of 6 Dec 2026 (08:53, two maps). No setting is new.

### Fixed

- **The night drive, the power lines, the skies, road work and caravan cooking keep their world record** once found, where each looked it up among the world's records on every call; the night drive's check alone asked about 0.03 ms a tick in that recording.

### For modders

- **KeptWorldPart** (Persistence) holds one world component, looked up once for each world loaded. A code guard (kept-world-part) refuses a new static property that asks the world for its component on every call.

## [0.497.0] - 2026-12-06 - Draft

The UI kit's waterfall takes a screen's own colours. No setting is new.

### For modders

- **KitWaterfall takes a colour ramp of yours** (a strength from 0 to 1 to a colour; the kit's own when none is given) and can be cleared (Clear). The Radio Framework's Waterfall tab now draws with it.

## [0.496.0] - 2026-12-06 - Draft

Two more picture pieces in the UI kit, for the Radio Framework's jamming console. No setting is new. The design is docs/development/frameworks-to-gather-2026-12-06.md (GAT11).

### For modders

- **A spectrum strip** (KitSpectrum, with KitSpectrumPanel, KitPeak and KitBar): a row of panels, each a stretch of frequencies with its signals as glowing peaks, a floor line and bars laid over it; one may be selected, and a click on a panel is returned.
- **A waterfall** (KitWaterfall): rows of strengths pushed a few times a second, newest at the top, from dark through blue, green and yellow to white; one picture sent to the graphics card per row.
- Both are in the gallery; their pictures for the modders' guide come with the next picture run.

## [0.495.0] - 2026-12-06 - Draft

The weather mast mount, for D'thorga Weather's weather mast. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP8).

### Added

- **A weather mast mount on every land vehicle and boat** (FDP8, slice 28 of the 6 Dec 2026 round; the owner's card "A new weather-mast mount on every loadout"), for D'thorga Weather's weather mast. While a vehicle of yours with the mast working stands on a map, the weather station there counts it as its barometer, so the forecast card appears at a camp, a stop on the road or a raid.

### For modders

- **MapComponent_PhobosForecast.AddBarometerSource** registers another kind of barometer a map may hold; HasBarometer answers for both.

## [0.494.0] - 2026-12-06 - Draft

The early-warning dome and the ground surveillance mast, with the owner's picks of their pictures. No setting is new. The design is docs/development/radar-on-the-move.md (RMV3, RMV4).

### Added

- **The early-warning dome** (RMV3, slice 21 of the 6 Dec 2026 round): a turning radar dome over the fuselage of a big transport (16 t empty and more: the C-17 and the C-27J), on the radar bay instead of the nose or weather radar. Switched on, it sees aircraft all round and far, and looks down without losing them in the ground's echo; something standing still is lost. It draws 120 A and wears its mount. Made as a part at the parts bench and fitted from it.
- **The ground surveillance mast** (RMV4): a radar on a 15 m mast for land vehicles of 3 t and more, on a new radar mast mount every land vehicle has. Switched on, the mast goes up whenever the vehicle halts and folds when it drives; up, it sees aircraft low over the hills and, with the Radio Framework, convoys and caravans moving over the land around. Its picture is the mast folded along the roof, or the radar head from above while it is up.

### For modders

- **A fitting's picture can change with a state of the fitting** (PhobosFittingPictureExtension.states, each a when and a look), and be drawn larger or smaller on chosen vehicles (FittingPicturePlace.scale).
- **CarriedRadarExtension** gains mastMetres (works only at rest, the mast up), tellsMoving and seesGround, and two kinds, EarlyWarning and GroundSurveillance. CarriedRadars.Raised and MastRaisedLook are new.

## [0.493.0] - 2026-12-06 - Draft

The snorkel's wading depth. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP12).

### Changed

- **A river's depth is weighed against a vehicle's air intake** (FDP12, slice 32 of the 6 Dec 2026 round; the owner's card "Build the depth model anyway"): the water's depth comes from how hard its ground is to wade, so other mods' rivers count, and the intake's height from the vehicle's weight. In the game's own rivers nothing changes: a light vehicle without a snorkel still draws water, and a heavier one fords unaided. A mod's deeper river can reach heavier vehicles too.

### For modders

- **WadingRule**, with tests; Input_Fording reads it, and its lowIntakeBelowKg still sets where the heavier class starts.

## [0.492.0] - 2026-12-06 - Draft

The transponder's switch. No setting is new: a switch on each aircraft. The design is docs/development/vehicle-fittings-depth.md (FDP14).

### Added

- **The transponder answers friends only, or everyone** (FDP14, slice 34 of the 6 Dec 2026 round; the owner's card "Two settings: friends only, or answering everyone"): a button on each of your aircraft, on the map and in flight on the world map. Off, as it comes, it answers only your own and your allies' radars, as before. On, as airliners fly, towns and stations that are not your enemies never fire at it by mistake, but an enemy's radar finds it as far as that radar reaches, however small it is. Hills and the horizon still hide it. The button borrows the radar station's picture until its own is drawn.

### For modders

- **SkyTraveller.AnswersEveryone** and **SeenSquareMetres**; **SkyRule.AnsweredSquareMetres**, with tests; **Transponder** and its saved flag on the vehicle; a postfix on Vehicle Framework's AerialVehicleInFlight.GetGizmos adds the one button.

## [0.491.1] - 2026-12-06 - Draft

The hook and searchlight settings name the Griffon. No setting is new.

### Changed

- **Two settings name the Griffon**: "Chinook and Caracal: whose cargo hook" and "whose searchlight" are now "Chinook, Caracal and Griffon: ...", since D'thorga Vehicles 0.142.0 brings the Griffon under them, and the hook's description gives its 2,000 kg rating. Same settings, same defaults (ours only).

## [0.491.0] - 2026-12-06 - Draft

Extra fuel weighs what it holds. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP13).

### Changed

- **Extra fuel weighs what it holds** (FDP13, slice 33 of the 6 Dec 2026 round): fuel in an auxiliary or ferry tank now weighs as much a unit as the main tank's, where a full extra tank used to weigh no more than a full main tank. A vehicle with one full is heavier, so it climbs, hovers and cruises high as a heavier vehicle does. The tanks' descriptions say so.

### For modders

- **FuelMassRule**, with tests; the drivetrain's fuel kilograms a unit come from the design's own tank capacity.

## [0.490.0] - 2026-12-06 - Draft

Run-flat tyres drive on a flat. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP11).

### Changed

- **Run-flat tyres drive flat** (FDP11, slice 31 of the 6 Dec 2026 round): a vehicle with the run-flat tyres upgrade rolls on a flat tyre with a fifth of the drag of a plain one, so a truck on all flats rolls at 1.4 times its usual resistance instead of 3: slower, but going. The tow forecast counts it too. Any faction's vehicle, with the drivetrain model on (its default).

### For modders

- **FlatTyreRule**, with tests, and the knock-out rules' runFlatNode and runFlatDrag.

## [0.489.0] - 2026-12-06 - Draft

A smoke discharger's screen hides from night sights and radar too. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP10).

### Changed

- **Smoke screens hide from night sights and radar** (FDP10, slice 30 of the 6 Dec 2026 round): for a minute after a truck's smoke dischargers fire, an aircraft aiming at anything within 5 cells of where the smoke landed gets no help from its night sight in the dark or its radar in bad weather. Any faction's trucks. Other smoke works as before.

### For modders

- **SmokeScreens** (where dischargers screened) and **SmokeRule.Screens**, with tests.

## [0.488.0] - 2026-12-06 - Draft

The searchlight can be turned onto a spot or a person. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP9).

### Added

- **The searchlight can be aimed** (FDP9, slice 29 of the 6 Dec 2026 round): an aircraft's searchlight gains two buttons, one to turn it onto a spot or a person up to 25 cells off, the other to turn it back ahead. It follows a person as they move, while someone aboard is able to work it; out of reach, or with nobody able aboard, it shines ahead until it can again. The aim is not saved.

### For modders

- **BeamSpec.aimReachCells**: how far a beam can be turned; 0, the default, for one that only shines ahead.

## [0.487.0] - 2026-12-06 - Draft

A patient on a vehicle's litter can breathe from its cabin oxygen. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP7).

### Added

- **Litter patients breathe from the cabin oxygen** (FDP7, slice 27 of the 6 Dec 2026 round): while an aircraft's cabin oxygen works, a patient on its litters who needs oxygen is given it, as in a hospital bed. It needs D'thorga Medical, which owns the oxygen treatment; without it, nothing changes.

### For modders

- **CarriedCare**, in Phobos.Framework.Health: a carrier of patients says what care it can give, and the mod that owns a treatment registers how to give it, so neither references the other.

## [0.486.0] - 2026-12-06 - Draft

A jammed warning receiver still hears a shooter close enough. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP6).

### Changed

- **A jammed warning receiver still hears a close shooter** (FDP6, slice 26 of the 6 Dec 2026 round): inside a hostile jamming field, such as a Busbar's jammer mast, an aircraft's warning receiver went deaf to everything. Now, for the dodge on a map, it still hears a shooter within three times its distance from the jammer, as a radar's pulse reaches it once and is far stronger there than the jammer's noise. Near the edge of a field it dodges about as before; near the jammer, as badly as before. Any faction's aircraft.

### For modders

- **BurnThroughRule.HeardRange** and **HeardThrough**, the one-way burn-through, with tests; **AirCombat.WarningHears** and an **AirCombat.Evasion** that takes the launcher. The air-combat rules gain warningReceiverBurnThrough.

## [0.485.0] - 2026-12-06 - Draft

An aircraft's warning receiver hears radars before they see it. No setting is new. The design is docs/development/vehicle-fittings-depth.md (FDP3) and docs/development/radar-and-air-defence.md (RD16).

### Added

- **The warning receiver hears radars before they see you** (FDP3, slice 23 of the 6 Dec 2026 round): an aircraft of yours in flight with a working warning receiver hears another faction's radar station or missile site, and the radar aboard another faction's aircraft, by the one-way sum: a radar's pulse crosses the distance once, its echo twice, so it is heard much further than it sees. A message gives the compass direction, whose it is and what, and whether it can already see the aircraft; each is told once until it is out of hearing again. The horizon from your height and the high ground between decide how far. The warnings that were already there come as before.

### For modders

- **RadarRule.HeardRangeMetres** and **RadarRule.Dbm**, **SkyRule.HeardTiles**, **SkySight.HeardAloft** and **SkySight.RegisterShadow** (a mod's terrain sum between two places at two heights), with tests. The air-combat rules gain the receiver's floor and gain (warningReceiverFloorDbm, warningReceiverGainDbi).

## [0.484.0] - 2026-12-06 - Draft

The UI kit's first picture piece, a time strip. No setting is new. The design is docs/development/frameworks-to-gather-2026-12-06.md (GAT11).

### For modders

- **KitTimeStrip and KitSpan** (GAT11, slice 15 of the 6 Dec 2026 round): a strip standing for a stretch of time, its spans in their colours, the gaps marked, divisions and a line for now, with what they cover and the longest gap; a new gallery sample. **SpanRule** in the core's Rules, with tests, does the sums, a gap over the end running into the start.

## [0.483.0] - 2026-12-06 - Draft

The Radio Framework's missile batteries meet aircraft's chaff and flares by the same rule. No setting is new here; the Radio Framework's is. The design is docs/development/aircraft-countermeasures.md (ACM14).

### For modders

- **AirTargets.ShotAt and AirTargets.Lure** (slice 13 of the 6 Dec 2026 round): another mod's air defence calls ShotAt when it launches at an aircraft, so one that dispenses by itself fires its salvo, and Lure as its missile arrives, for the chance that salvo draws a missile of a given seeker off (LureRule). Nothing filled without the vehicle part.

## [0.482.0] - 2026-12-06 - Draft

Chaff and flares that draw missiles off, by what each missile homes on, on a map and over the world map alike. One setting is new (Flares can start fires, off). The design is docs/development/aircraft-countermeasures.md (ACM9 to ACM13, ACM15, ACM18).

### Added

- **Missiles go for the flares or the chaff** (ACM10 and ACM11, slice 12 of the 6 Dec 2026 round): while a salvo is in the air, a heat-seeking missile fired at the aircraft may go for its flares and a radar-guided one for its chaff, one roll for each missile, likelier with more cartridges in the salvo and half as likely without the warning receiver's cue. A missile drawn off misses to one side. The Dead Man's Switch - Expedition's Stinger seeks heat and The Dead Man's Switch's 9M311 is drawn by chaff; another author's missile whose name says it is guided or homing counts as a heat seeker. Rockets may go for a flare too, less often (ACM12); bullets are only dodged, as before.
- **Automatic chaff and flares, a switch on each aircraft, off to start** (ACM9): on, the aircraft fires a salvo by itself whenever something is fired at it over a map, unless one is still in the air. Other factions' aircraft always do. Every aircraft with our dispensers has the salvo button and the switch (ACM15).
- **Flares can start fires, a setting, off to start** (ACM18): on, a flare that burns out over dry ground may start a fire there; never in rain or snow, under a roof, on water, or on bare rock or floors.

### Changed

- **Over the world map, each missile launched at an aircraft is drawn off or not by the same rule** (ACM13): before, every hit chance was cut to six tenths for as long as cartridges lasted. A missile drawn off sends a message and does nothing. A shot under Combat Extended starts its salvo as it reaches the aircraft.
- **A salvo's dodge bonus lasts while its flares burn**, the programme's seconds and the flares' burn together, not a fixed 10 seconds (ACM12).

### For modders

- **LureRule and SeekerKind** in the core's Rules, with tests: the chance a salvo draws a seeker off. **PhobosSeekerExtension** on a projectile's Def says what it homes on (Heat, Radar or None); PhobosSkySiteDef.seeker says it for a world-map missile site, Radar by default. MapComponent_PhobosFlares.Landed is called with each flare that burns out.

## [0.481.0] - 2026-12-06 - Draft

An aircraft's radar is a device with an on and standby switch, running costs and a weather radar beside it. No setting is new. The design is docs/development/radar-on-the-move.md (RMV1, RMV2, RMV8).

### Added

- **A weather radar for any aircraft** (RMV2, slice 11 of the 6 Dec 2026 round): fitted on the same mount as the nose radar, one or the other, for 20 steel, 5 components and 1 advanced component after microelectronics. It shows the rain where the aircraft is and aircraft close by on the Radio Framework's scope, draws 8 A, and gives no help with aim.

### Changed

- **The nose radar starts on standby, and costs to run** (RMV1 and RMV8, slice 11; the owner's words of 6 Dec 2026, that a radar left running in a parked vehicle should cost wear, fuel and battery): its load is now a switch. Switched on, it draws its 20 A as before (the battery with the engine off, the alternator and so fuel with it running), wears its mount by a fiftieth of its health in ten hours of running down to a quarter at worst, and can be heard by other factions with the Radio Framework. **On standby it is silent and sees nothing, so its help with aim in rain, fog and snow needs it switched on**; before, it always helped and always drew its power. Another faction's radar is always on. Whether ours should start on is a question for the owner (a decision card).
- **A faction that heard an aircraft's radar is ready for it**: its missile sites reach as far as when their own radar station sees it, for as long as the Radio Framework says.

### For modders

- **CarriedRadars and CarriedRadarExtension**: a fitting that grants CarriedRadar and carries the extension (kind, frequency, peak power, gain, noise figure and bandwidth, sector, mount height, a limit on aircraft, rain) is a carried radar, its feed's load its switch. WorldComponent_PhobosSkies.NoteHeard and HeardLately keep which faction heard which thing transmit, saved.

## [0.480.0] - 2026-12-06 - Draft

One flare stock on Potemkin Villager's aircraft once his own suite is fitted. No setting is new. The design is docs/development/aircraft-countermeasures.md (ACM16).

### Changed

- **His flares are the one stock where his suite is fitted** (ACM16, the owner's card of 6 Dec 2026, "One stock: his"): on the Prowler, Hind, Mongoose, Chinook, Caracal and Griffon, once his flare dispensers or Self-Protection Suite are fitted, our magazine is not offered and what it held goes back to the aircraft's cargo, our Chaff and flares button is hidden and his own stays, and over the world map (where he has no side) a missile launched at the aircraft spends one of his salvos from his count, flashing its icon. Without his suite, ours work as before. His flares on the map stay entirely his.

### For modders

- **AuthorFlares** (D'thorga Framework's vehicles part) reads his four dispensers by name, each lookup checked by check-targets; a dispenser whose members have changed is left alone, and its aircraft keeps ours.

## [0.479.0] - 2026-12-06 - Draft

Aircraft flares and chaff are bright, fall, smoke, light the ground and pop. No setting is new: they follow the Vehicle effects setting, as before. The design is docs/development/aircraft-countermeasures.md (ACM1 to ACM8).

### Changed

- **Flares and chaff worth seeing** (ACM1 to ACM8, the owner's "way too dim" of 6 Dec 2026): each flare is a small white-hot core on a warm halo, thrown out to the side, keeping some of the aircraft's speed, falling from the aircraft's height to the ground over about five seconds as it burns down, with a smoke trail on the wind. Each side's flares light the ground beneath them, about seven cells round, never under a roof. Chaff blooms into a glinting cloud that hangs and drifts for about eight seconds. Each cartridge pops as it leaves (the game's incendiary launcher's report, quieter). Once out, they live on their own, so they keep falling when the aircraft flies on or leaves the view. Over the world map, an aircraft's icon flashes when it dispenses. Our own art and code, drawn in code; nothing of another author's.

### Balance

- **A salvo is a programme of cartridges, one flare or one chaff bundle each** (ACM, the record's "one cartridge, one flare"): four over a second for most aircraft, eight over two seconds for the C-27J Spartan and the C-17, three in four of them flares. A salvo took two cartridges before, so a magazine lasts half as many salvos (a quarter as many for the two transports); another faction's aircraft is still stocked in whole salvos. The salvo button says how many it takes.

### For modders

- **A map's flares and chaff, for anything that fires them** (Framework core, Effects): MapComponent_PhobosFlares.Launch takes a FlareSalvo (where from, the drop to the ground, heading, speed and the programme) and a FlareLook (every figure of the looks), and keeps them going on its own; FlareRule in Rules holds the programme, the fall, the shrink and the chaff's bloom, with tests. PhobosGlow has a white-hot core and a soft halo of its own (DrawCore, DrawHalo). The air combat rules' cartridgesPerSalvo is gone: shortProgrammeCartridges, shortProgrammeSeconds, longProgrammeCartridges, longProgrammeSeconds, programmeFlareShare and longProgrammeVehicles replace it, and a loadout's avionics may say longProgramme. The vehicle effects rules' flaresPerSalvo and chaffSparks are gone, for the new flare and chaff figures.
- **The world map kit flashes** (KitGlobe.Flash): a brief flash at a place that may move, fading over about a second.

## [0.478.0] - 2026-12-06 - Draft

The world map kit draws its first marks: the radio's radar contacts. No setting is new. The design is docs/development/frameworks-to-gather-2026-12-06.md (GAT1, GAT2).

### For modders

- **The world map kit can follow a selected mark, and mark beside the game's own icons** (RMV13 and RMV14 in docs/development/radar-on-the-move.md): KitGlobe.Following keeps the camera on the selected mark until it is turned off or nothing is selected, with a ready picture for its button (KitGlobe.FollowIcon); a mark of shape Beside draws only its label, hover card and click, beside something the game draws itself.

## [0.477.0] - 2026-12-06 - Draft

A beaten raid weakens the town it came from, an idea from Location Matters by Black Phoenix. One setting is new, on by default. The design is docs/development/location-matters-lessons.md.

### Added

- **A beaten raid weakens the town it came from** (LM3, the owner's go of 6 Dec 2026): raiders downed, killed or taken prisoner are a loss for their raid's home town, as the game itself counts them, and the town's pane on the world map says how many and when it will be at full strength again (30 days after its last loss). Attack or visit it before then and it has fewer defenders, never fewer than half its usual. Raiders who flee got home and cost it nothing. Nothing about the raid itself changes. Setting: Other factions, "A beaten raid weakens the town it came from", on.

### For modders

- **A town's losses** (TownLosses, TownLossRule, 6 Dec 2026): any mod can read what a town still feels, and hear of each loss through TownLosses.Lost. A town's defenders are thinned by lowering the points they are made from while its map is made, so the game's own towns, Vanilla Expanded's and Custom Base Framework's all get it, each still picking its own people.

### Save compatibility

- Kept in the Framework's own record by town and person number. Safe to add mid-game; a raid that came before this version counts nothing.

## [0.476.0] - 2026-12-06 - Draft

Where a raid comes from, an idea from Location Matters by Black Phoenix. No setting is new. The design is docs/development/location-matters-lessons.md.

### Added

- **A raid's letter names the town it came from** (LM1, the owner's go of 6 Dec 2026): one of the raiding faction's towns, bigger and nearer ones more often, with how far off it is and in which direction. Nothing about the raid changes: when it comes, who sends it and how large it is stay the storyteller's.

### For modders

- **A raid's home town, and a raid's choices put back** (RaidHomes and RaidChoices, 6 Dec 2026): any mod can ask which town a raid set out from, and a mod that has the game choose a raid's faction, plan and way in early can put them back when it lets the raid go on. The compass words moved from the fallout warnings to WorldPlaces.Compass, for both.

### Save compatibility

- A raid held back for a warning saves its home town. A raid held before this version gets one when it comes. Safe to add mid-game.

## [0.475.0] - 2026-12-06 - Draft

The UI kit and a third code tidy, built over several commits; this entry grows as they land. No setting is new. The design is docs/development/ui-kit-2026-12-06.md.

### Changed

- **A vehicle's right-click work orders ask one rule of who may take them** (the owner's card, 6 Dec 2026): claiming, carrying someone to a cabin, jump-starting, purging a tank, the extinguisher, fittings and the litter go to a colonist or slave of ours under your control, with working hands. Jump-start and purge are no longer offered to someone outside the colony, and the extinguisher and fittings now need working hands, as using them does. Walking into or out of a cabin keeps its own rule.
- **The Framework's own windows and tabs are built on the UI kit** (6 Dec 2026): the weather station's page, a plant's window and its portholes, power lines, tapes, who writes, a building's upgrades, the thing filter, the list filter, the setup wizard, the papers dialog, and the Identity, logbook and tape shelf tabs. What changes on screen: one title line, one "nothing here" line and one row look (every other row faintly shaded, the selected row over that, the row under the mouse over that); **a building's upgrades now pause the game while open, as dialogs do**; a refused Fit or Remove upgrade, and a refused Ask or Offer on power lines, now **shows its reason beside the button** as well as in its tooltip; the tape shelf's tab rests and shows one line if it fails, rather than filling the log. Windows kept open while playing still stay open when the map is clicked.
- **The vehicles' windows and tabs are built on the UI kit** (6 Dec 2026): a vehicle's diagnosis, fittings and schematic, the convoy depot, cargo for a town, the bulk order and sale, a supply stop's loading list, the garage's pick list, the fleet board, and the Dashboard, Systems, Health and Schematic tabs on the map and on the world map. What changes on screen: the diagnosis and fittings windows now stay open when you click the map, as the schematic does, and the depot, cargo, bulk, loading and garage windows pause the game until they are closed. Each has its title at the top clear of the close X; the fleet board, the loading list and the world map's vehicle list shade every other row the same way; a tab is never taller than the screen above the inspect pane. The loading list, which could break without a word, now rests and says so, as the others do.

### Fixed

- **A missing picture shows a mark of ours, never the game's red X** (6 Dec 2026): seventeen buttons and overlays (the plant window's, the pipes', the upgrades button, the mail kinds, a vehicle's cabin and its cartridge, among others) fell back to the red X when their picture could not be found. They now show a dark tile with an amber frame. Nothing changes where the picture is there.

### For modders

- **Seen-in-play notes through one helper** (SeenNotes, 6 Dec 2026): the rules a note follows, which sixteen copies across our mods had each written, now in one place. Another mod can take notes the same way, with its own name and version.
- **A Def's worker through one helper** (DefWorkers, 6 Dec 2026): sixteen Defs made their worker from workerClass by hand, and their load checks differed. Now every one names a missing class, an abstract one or one with no empty constructor at load, and a Def with a default worker falls back to it rather than failing in play. Another mod's Defs can use it too.
- **A letter that asks the player something, built one way** (ChoiceLetter_PhobosOffer, 6 Dec 2026; the first piece of the D'thorga UI kit, in its own folder and namespace, Phobos.Framework.Kit): the game's own countdown, with the hours left in its title; answers that do their work and take the letter away; a refused answer greyed out with its reason; Later last; and only Close once the question is over. A question whose end can move follows it, and a letter saved before it used the countdown carries its old end over (LoadOldEnd). Another mod's letters can derive from it too.
- **The D'thorga UI kit** (6 Dec 2026; the owner's cards: in the Framework, kept apart, its names promised from this version): the screens' shared pieces in one folder and namespace, Phobos.Framework.Kit, which uses nothing else of the Framework but its game-free rules and its log, so it could become a mod of its own in one move. A window base in two kinds (KitPanel stays open while you play; KitDialog pauses and closes on a click outside) with the screen guard, a title line and a size kept on the screen; an inspector tab base (KitTab) with the guard and a height kept above the inspect pane; KitScroll (a scroll view sized by what was drawn last frame); KitText (title, "nothing here" and quiet lines); KitColours (two greys, Good, Caution, Bad); KitButtons (a refused button with its reason beside it); KitViews (a strip of views that remembers the choice per thing or per window); KitTiles (a grid of figure tiles); KitRows (the list pieces and one row look); KitIcons (picture lookups that never show the red X); and the offer letter. UiGuard, PhobosRows and TabState keep working as before and forward to the kit; they will be marked obsolete once our own screens have moved.
- **Two more kit bases: KitWorldTab and KitMainTab** (6 Dec 2026): a world map tab and a bottom-bar page built the way KitTab and KitWindow are, with the screen guard and a size kept on the screen. A map tab and a world tab that show the same thing can share one draw method with no guard of its own, as the vehicles' Dashboard, Systems and Health tabs now do: each base guards its own side. KitGuard.KeyOf names a screen for the guard the way the bases do.
- **The UI kit's gallery, and the game taking its pictures** (6 Dec 2026; the owner's cards "a gallery window" and "the game takes them, the gate checks"): every piece of the kit drawn as a sample, in a window the dev action **Framework: open the UI kit gallery** opens (Window_KitGallery; KitGallery lists the pieces). Started with -dthorga-kit-pictures=FOLDER, the game waits at the main menu, saves each piece as FOLDER/KEY.png with a pictures.json saying when, and closes itself (KitPictures); phobos-modkit's pictures take starts it and copies the pictures into docs/modding/images/kit, and the gate notes, never failing, when they are older than the kit's code.
- **A guide to the UI kit, and an example mod** (6 Dec 2026): docs/modding/ui-kit.md, with every piece of the kit and a roster on the bottom bar built from them, examples/DthorgaUiExample, quoted word for word; the stability page promises the kit's names.
- **UiGuard, PhobosRows and TabState are obsolete: use KitGuard, KitRows and KitTabState** (6 Dec 2026): they still work, forwarding to the kit, and stay until the next version that raises the first number, as docs/modding/stability.md promises. Every screen of ours now derives from a kit base, and two code guards keep it so: a window, tab, world tab or bottom-bar page of ours is a kit kind, and only a named exception sets its own pause, close or camera flags.

## [0.474.0] - 2026-12-05 - Draft

A quest that only keeps time, for D'thorga Radio Framework 0.230.0's rare stations and DX expeditions. (rows
1933 and 1938). No setting is new. The design is docs/development/radio-menus-clear.md.

### For modders

- **A quest that only keeps time** (TimedQuests): stages that count down in the Quests tab, an optional alert that jumps to a target,
  and an end, made only of the game's own quest parts, so a save holds no class of ours in it. Accepted by itself; it ends quietly
  when its time runs out, and the caller ends it as done.

## [0.473.0] - 2026-12-05 - Draft

Somebody's personal effects can be kept when their body is lost, and Anomaly's copies of a person have papers that show it. One setting is new: **Duplicates notice who they are** (General, on). The design is
docs/development/identity-keepsakes-and-duplicates.md.

### Added

- **Keep their effects, on a body** (the owner's design, 5 Dec 2026): a button on any person's body marks it, shown by a small mark
  over it. When the body is cremated, butchered, buried or destroyed any other way, one **personal effects** item drops there and
  then, with their cards in it. Nothing waits: the body goes as it would anyway. One for each person, ever, and only when asked for.
- **Keep their effects, asked for in advance**: a tick box on a colonist's Identity tab, off until ticked. If they die, their
  effects drop however their body is lost, an explosion or a fire included.
- **A bench that keeps everyone's**: a crematorium or butcher's table has a **Keep their effects** button. Every person's body its
  bills take drops its effects. Animals' bodies are not touched.
- **The personal effects item**: never stacks, never traded, worth nothing. Its own Identity tab shows the cards as they were when
  kept, the identity card muted and saying when they died. It borrows the game's novel picture until its own is made.
- **Give them to someone**: right-click with a colonist selected. Somebody close to the dead (family, a friend, a lover, a pen pal)
  gets **has something of NAME's**, +4 for 30 days.
- **Send them home**, by caravan (**Return their effects** at their town) or in transport pods given as a gift. Where the colony did
  not kill them, their people write their thanks and goodwill rises by 3, at most 10 a year from each faction. Where it did, the
  storyteller's mood for trouble chooses how it is taken: slightly appreciated (+1), coldly (nothing) or a slap in the face (-1), at
  most 3 either way a year from each faction. The owner's answer of 5 Dec 2026.
- **A copy's papers are a copy** (with Anomaly): a duplicate's identity card shows the original's land and sky, mirrored, and says
  when it was issued. A hidden fault shows as fine cracks on the picture, more as it grows (the owner's card, 5 Dec 2026).
- **Papers of their own**: a copy's Identity tab can issue it a new name and a card of its own, with **papers of my own**, +5 for 15
  days. It cannot be taken back.
- **Two moods for copies**: the original sees **its own papers on a monster** (-3 for 10 days) when a hostile copy's body is looked
  through, and the others of a set feel **lost myself** (-6 for 20 days) when one of them dies.
- **New setting: Duplicates notice who they are** (General, on, shown only with Anomaly): the copies' moods and, with the Radio
  Framework, their letters. Their cards show who is the copy either way.
- **Two dev actions**: keep selected bodies' effects now, and duplicate the selected colonist.

### For modders

- **A card kept in personal effects keeps its plain values only**: IdentityCard.Data is not kept, so a worker's Paint must work
  without it. A mark keeps the Def it shows the icon of, IdentityMark.Source; a mark without one is dropped.
- **Every card can be mirrored, cracked or muted** (IdentityCard.Mirrored, Cracks, Muted); the tab does it after Paint.
- **Duplicates.Made** is raised once for each copy of a person, the tick after, with the person copied and the copy; the Radio
  Framework uses it. Practice.CopyAll gives one person another's hours of practice.

### Save compatibility

- Safe to add to a running game. The Identity record saves five more sets of ID numbers; the effects item saves its cards. Removing
  the Framework still removes everything of ours, effects included.

## [0.472.0] - 2026-12-05 - Draft

Everybody carries a row of cards on a new Identity tab, drawn like the radio's QSL cards. No setting is new. The design is docs/development/identity-cards.md.

### Added

- **The Identity tab** on every person, body and grave: a row of cards, one shown large, and a click turns it over. The identity card shows the land they come from under the sky at the hour they were born, on their people's paper and in their favourite colour; its back says who they are, and lists their other cards.
- **A stranger's cards are read only after somebody looks through their things**: the dead, those lying hurt, prisoners and guests, by right-click or the tab's button, which sends the nearest free colonist. The owner's choice. Nothing is dropped or carried: the cards are only on the tab, also the owner's choice.
- **A letters card for each person somebody writes to**, a stamp from where the other writes from: since when, how close, how many letters. It stays when the letters end.
- **A dead stranger who wrote to one of yours is named when looked through**, in a letter; so is a prisoner, whose fate is then yours to decide. The words are agent-authored, for the owner's review.
- **Two dev actions**: Identity: read selected strangers now, and forget selected strangers were read.

### For modders

- **A card of your own** is a small Def and a worker: docs/modding/identity-cards.md. It is asked safely, like the mail's buttons.
- **The QSL cards' painter is the Framework's now** (CardArtRule, CardLandscape, CardPictures, PaperStock), moved from the radio, so any card can draw a place. QslArtRule became CardArtRule, QslStock became CardStock and QslGround became CardGround; the pictures are the same.
- **The last 100 correspondences that ended are remembered**, by number and name, for the cards.

### Save compatibility

- **Safe to add to any save.** Saves now hold whose things were looked through and the last ended correspondences; removing the mod drops them.

## [0.471.0] - 2026-12-05 - Draft

Buttons that other mods put under letters, and shelter from a worker with a fault. Nothing a player does changes.

### Changed

- **A kind of correspondence that fails rests until a save is loaded**, and no longer until the game is started again.

### For modders

- **A button under letters that are somebody else's** is a small Def with a worker: which kinds, whether it shows, why not now, and what it does.
- **Anybody's worker can be asked safely**, by one shared helper. One that throws is named once in the log with its mod and rests; one that is slow three times over is named too, in dev mode.
- **A dev action makes one kind fail**, to see that the rest goes on: Mail: make one kind fail...

### Save compatibility

- **Safe to add to any save.** Nothing new is saved.

## [0.470.0] - 2026-12-05 - Draft

What friends by letter need, for D'thorga Radio Framework 0.225.0. Nothing a player sees changes by itself.

### For modders

- **Letters between two people are handed to carriers** (IMailCarrier): the radio is one, and a note between two at the same home another. A mod can add its own, such as a pigeon.
- **A pair keeps its own facts and times**, two of the colony's people can write to each other, and one kind can become another without losing what is between the two.
- **How many there may be follows the player's choice of how busy the mail is**, for a kind that says so: docs/modding/mail-and-data.md.

### Save compatibility

- **Safe to add to any save.**

## [0.469.0] - 2026-12-05 - Draft

Kinds of writing that people take up by themselves, for D'thorga Radio Framework 0.224.0. and 1883 to 1887). The setting it keeps is shown with the radio's mail settings.

### Added

- **The window of who writes**: your people, each kind of writing they take up by themselves, what it is doing at that home, and a choice for each person or for everybody at once.

### For modders

- **A kind of correspondence can be taken up with nobody asking** (byThemselves). It gets its own switch in the settings, its own column in the window of who writes, and a look at each home once an hour, from its Def alone: docs/modding/mail-and-data.md.

### Save compatibility

- **Safe to add to any save.**

## [0.468.0] - 2026-12-05 - Draft

What keeps tapes, for D'thorga Radio Framework 0.223.0. No setting is new.

### Added

- **Tapes and tape wallets have pictures of their own**, lying about and standing in a bookcase. A tape's label is the colour of its kind.
- **The tapes window puts tapes in a shelf or a recorder you choose**: somebody is sent with them, and they stay there. **Take down** puts a tape beside its shelf, where a caravan can pack it.

### For modders

- **A shelf that holds hundreds of books at no constant cost** (Building_PhobosTapeShelf), drawn by steps of fullness: docs/modding/mail-and-data.md.
- **A fitted upgrade's picture can turn with its building** (turns, on a look).

### Save compatibility

- **Safe to add to any save.**

## [0.467.0] - 2026-12-05 - Draft

Two people who write to each other, for D'thorga Radio Framework 0.222.0. No setting is new. Nothing changes in play by itself.

### For modders

- **PhobosCorrespondenceDef keeps two people who write to each other**, in the save: how far they trust each other, how often they have exchanged something, and when something is due. A Def, and a worker if it does something new: docs/modding/mail-and-data.md.
- **StoryKindness is the kind twin of StoryMercy**: something good may be likelier after real losses, only where the storyteller eases off too, and never twice close together.

### Save compatibility

- **Safe to add to any save.**

## [0.466.0] - 2026-12-05 - Draft

Tapes and the tape wallet, for D'thorga Radio Framework 0.221.0. No setting is new.

### Added

- **Tapes.** A tape stands on any bookcase, and nobody picks it up to read. It goes stale when played often and freshens with rest, and copies of one recording share the wear.
- **A tape wallet holds 24 tapes in one place on a shelf.** It costs nothing, names itself and can be renamed, and a tape in it plays like any other.
- **A window with every tape at a home**: searched, ordered and filtered, with buttons to put tapes in a wallet, take them out, and gather all of one person's. The keyboard does everything on the list.

### Changed

- **Bookcases and stockpiles that take all the game's own books take tapes too**, once, in a game already begun. Your own changes after that stand.

### For modders

- **Tapes, tape players, screens and books that hold books** are documented in docs/modding/mail-and-data.md.

### Save compatibility

- **Safe to add to any save.**

## [0.465.1] - 2026-12-05 - Draft

Copies of letters are cleared from the mail. No setting is new.

### Fixed

- **Copies of a letter go when a save is loaded.** D'thorga Radio Framework before 0.220.1 could bring one letter dozens of times. One of each stays: a pinned one first, then one you have read. Pinned letters never go, and the game's log says how many went.

### Save compatibility

- **Safe for any save.** A mailbox without copies is left as it is.

## [0.465.0] - 2026-12-05 - Draft

Folders for the mail, for D'thorga Radio Framework 0.220.0. Nothing in play changes by itself. No setting is new.

### Changed

- **When the mailbox is full, read mail of a quiet folder goes first**, before read routine letters of the inbox. Unread and pinned mail stays, as before.

### For modders

- **PhobosMailFolderDef is a folder of the mail, in XML**: a kind of mail names its folder, and one with none is in the inbox. A quiet folder's mail tells nobody and counts in no alert or lamp.
- **PhobosMail.Deliver can be told a message is loud**, so that it tells the player even from a quiet folder; PhobosMail.UnreadIn counts a folder's unread mail.

### Save compatibility

- **Safe to add to a save.** A message's folder is read from its kind, so nothing new is saved.

## [0.464.0] - 2026-12-05 - Draft

A bar to search, order and filter any list, for D'thorga Radio Framework 0.219.0. Nothing in play changes by itself. No setting is new.

### Changed

- **MailboxRule.Matches is ListViewRule.Matches now**, as every list uses it. Nothing is released yet, so the old name is not kept.

### For modders

- **PhobosListBar is a search box, an order and grouped tick boxes over any list**, remembered with the game under the list's name. Its rows are worked out only when they, the search or the choice changed.
- **PhobosLists.AddOrder and AddFilter add an order or something to tick to a named list** of ours or of another mod.
- **ListTicks keeps tick boxes for many rows**: one, a range to a second, all that are shown.
- **PhobosMail.SetRead, SetPinned and Discard take many letters at once**, and CountOf says how many of them are pinned or unread.
- **PhobosMarks.Star is a star drawn in code**, and PhobosRows.Pill can be given its place as a rectangle.

### Save compatibility

- **Safe to add to a save.** Each list's order and ticks are new saved data, and a save without them starts every list as it was.

## [0.463.0] - 2026-12-05 - Draft

A flat map of the planet that can be moved by hand, for D'thorga Radio Framework 0.218.0. Nothing in play changes by itself. No setting is new.

### For modders

- **FlatMapWindow is the part of a flat map that is looked at**, dragged and brought closer; FlatMapRule.Through makes the map that shows what the window does, to be painted afresh.

### Fixed

- **FlatMapRule.Holding keeps every place in a wide, low picture**, up to the whole globe. It stopped at half the globe from the middle to the sides, and cut off what lay beyond to the north and south.

## [0.462.1] - 2026-12-05 - Draft

Enemies at your power lines follow the storyteller you chose. shows the new words). No setting is new and no default changed; **two descriptions on the General page say more**.

### Changed

- **Enemies cut and tap power lines as often as your storyteller allows**, with those settings on. After a cut or a tap there is as much peace as yours leaves between two large threats, and some leave none. It is less often after losses, as far as your difficulty allows for them, and a difficulty without large threats brings neither, nor does a storyteller who has sent none in the first 60 days. They had a steady pace of their own before. An enemy missile that hits a helper or an aircraft counts too, and the other way round.

## [0.462.0] - 2026-12-05 - Draft

A line under a strip of time, for D'thorga Radio Framework 0.214.0. Nothing in play changes by itself. No setting is new.

### For modders

- **TimeStrip.Line draws an amount over the same times as a strip's rows**, so a rise stands right below what caused it. Its figures may be any time apart, and a gap stays a gap.

## [0.461.1] - 2026-12-05 - Draft

The line transformer's own picture, picked by the owner. shows it). **No setting is new or changed.**

### Changed

- **The line transformer has a picture of its own**: a round green tank on a concrete slab, with a brown insulator on its lid, cooling pipes on both sides and a switch box. It was drawn by script before. The picture is AI-generated (OpenAI gpt-image-2).

## [0.461.0] - 2026-12-05 - Draft

What changed since you last looked, and the tools for showing how things went. **One setting is new, on to start**, on the General page under **Windows and tabs**: **Mark what changed since you last looked**.

### Added

- **A small yellow dot beside a row that changed since you last had its window or tab open**, with what it said before in the tooltip. It goes once you have looked. D'thorga Radio Framework's radar scope and towns' Radio tabs use it first.

### For modders

- **WhatIsNew.Mark puts that dot on a row of your own**, with one line where the row is drawn.
- **TimeStrip draws rows of marks over time**, for what happened when; an amount stays a graph.
- **TrackLine keeps the way of something that moves over the globe** as its corners only, with a short text for a save.
- **FactionWars says who is at war with whom**: by RimPacts' own list of wars where it is installed, and by hostility elsewhere.
- **DispatchWays.Out gives the way an order takes**, for whoever shows it.

## [0.460.1] - 2026-12-05 - Draft

The owner, on whether the dangers to flights follow the storyteller the player chose: "some storytellers ARE NOT kinder afterwards", and "you have to read for what a player might potentially have, which is anything". They did, but were kinder than some. No setting is new; three descriptions on the General page now say it.

### Fixed

- **Any storyteller is taken as they are, a mod's as well**: the peace after a helper or an aircraft was hit is the shortest gap yours has lately left between two large threats, and what is written of them counts until they have sent a few. One who leaves none gives none, where two days were given before. One who sends no large threats brings none of this.
- **A hard difficulty takes back the kindness after losses**, as it does for raids: on Losing is Fun only 40% of it counts, where all of it did.

### Changed

- **The dev action that lists air defences names your storyteller**, the days they leave between two, and how many gaps that goes by.

## [0.460.0] - 2026-12-05 - Draft

Enemy air defences and your own aircraft: the third of three steps. Every figure is authored by the agent, for the owner to revise. **One setting is new, off to start**, on the General page under **Flights over the world map**, shown with Vehicle Framework: **Enemy air defences fire at your aircraft**. **Air defences sometimes fire at friends by mistake** now shows with either that or the helpers' setting on, and also covers your own missile batteries.

### Added

- **Enemy missiles fire at your aircraft in flight on the world map**, with the new setting on. Warning receivers, flares, jammers, size and flying low count, and a hit does what any missile in flight does. The storyteller keeps hits from piling up.
- **You are asked before an aircraft goes** where you know of such missiles, with the chance that it is hit. A stop on the way can take it round.
- **A warning receiver that hears a radar, and a working radar at home, find sites for you** that you did not know of.
- **Your own missile batteries can take a friend for an enemy**, with the setting for mistakes on and D'thorga Radio Framework 0.212.0. The page that tells you of dangers names them, and Hold fire rules it out.

### For modders

- **A radar sum of your own** can join for the player's aircraft near a site (SkySight), and a danger of yours can show what is seen when it fires (SkyThreat.Fires).

## [0.459.0] - 2026-12-05 - Draft

A crash site to go to, where a helper was shot down: the second of three steps. Every figure is authored by the agent, for the owner to revise. **One setting is new, off to start**, on the General page under **Flights over the world map**, shown once **Help from other factions can be shot down on its way** is on: **Enemies may go after those who came down**.

### Added

- **You can be the one who comes.** Where a helper's flight came down on land, a crash site stands on the world map for about 4 days. One or two people lie there, hurt, with part of what you had asked for.
- **Each one you save is worth 10 goodwill**, or a favour with D'thorga Radio Framework. Treat their wounds where they lie, have somebody carry them to the edge of the map, or drive off with them on a vehicle's stretcher rack. Their own people do the rest.
- **Enemies may go there too**, with the new setting on: whoever fired sometimes sends people, some hours after you arrive. You are told as you get there, and the storyteller keeps it seldom after losses.

### For modders

- **Any flight may end in a crash site**: CrashSites.Make takes whose it was, where, how many people and what goods.

## [0.458.0] - 2026-12-05 - Draft

Help from other factions can be shot down on its way, on the owner's word ("Go ahead and build FD20 to FD24"): the first of three steps. Every reach, chance and time is authored by the agent, for the owner to revise. **Two settings are new, both off to start**, on the General page under **Flights over the world map**: **Help from other factions can be shot down on its way**, and under it **Air defences sometimes fire at friends by mistake**. With both off nothing changes.

### Added

- **Other factions have air defences on the world map**: missiles at some of their larger towns, reaching about 40, 90 or 150 km, and radar stations on high ground that warn them. Their enemies' flights are what they shoot at, so whom you ask for help, and from where, now matters.
- **You are told before you pay.** Whoever you ask names who may shoot at them and the chance that they are lost. Where it helps much, they offer to **go round**, which takes longer. Anybody you can ask for anything has this, at a console and by radio: supply drops, parts and mechanics, who can be lost on their way home as well.
- **If they are lost**, a letter says where, and who fired. What you paid is gone, and if you knew of the danger and sent them straight it costs 15 goodwill more.
- **You find out where the sites are**: when somebody names one, when a caravan or colony of yours is within two tiles, or when it fires. A town's missiles are then in its text, with a ring for their reach.
- **A radar station can be attacked.** Destroy its radar, and that faction's missiles around it reach less far and hit half as often, until they put up another somewhere else in about 60 days.
- **The storyteller has its say.** A loss is followed by some days without another, the chance falls for a colony that has had a bad time, and a difficulty without large threats has none of it.
- **Factions that are no enemy can shoot by mistake**, with the second setting on: a twentieth of the chance.

### For modders

- **A new kind of air defence is a Def** (PhobosSkySiteDef), and a new sort of danger to what flies a Def and a class (PhobosSkyDangerDef, SkyDanger). Skies answers for any way across the world map, and StoryMercy gives the storyteller's share for any trouble that is not an incident. They are on the dispatches page of the modders' documentation (docs/modding/dispatches.md).

## [0.457.0] - 2026-12-05 - Draft

Power lines across the world map: the second of two parts, on the owner's word. Every price, output, distance and chance is authored by the agent, for the owner to revise. **Three settings are new, all off to start**, on the General page under **Power lines**: **Fallen power lines start fires**, **Enemies cut power lines** and **Enemies tap power lines**. **Power lines wear, and storms bring them down** now also covers power places and the hum on distant radio.

### Added

- **Four places that only make power**, founded by a caravan and built in three parts: a **dam** on a river in hills (up to 12,000 W, steady), a **wind ridge** (up to 10,000 W, a third of it on average), a **geothermal field** (8,000 W, always, where the ground is hot) and a **solar field** (up to 10,000 W at noon). A power line takes what they make. Before anything is paid, the caravan is told what it would make there over a year, and what each part takes.
- **The land decides where.** Rivers, hills and flat land of the base game are enough for all four. With Odyssey, landmarks such as a windy place, a valley or a lava field are better ground. Where one cannot stand, the menu says why, and for hot ground where the nearest is.
- **They want a visit now and then.** One that nobody sees to for a month makes less and less, down to two fifths. A caravan with two components puts it right.
- **Fallen lines that start fires**, with a setting. In hot dry country a live wire on the ground burns more of the line, comes into a home it ends at, and angers a town close by. A line that carries nothing starts no fire.
- **Enemies who cut lines**, with a setting: a hostile town within 5 tiles, about once in 30 days. Now and then they pull down a power place that nobody guards instead.
- **Enemies who tap lines**, with a setting: they take part of what it carries, and nobody tells you. The window shows that the line loses more than its wire should, until a caravan goes over it.
- **Five dev actions** to try all of it quickly.

### For modders

- **A place built in stages on the world map** from what caravans bring is now a shared part, which the Radio Framework's radar sites use too. Another power place is XML alone. See docs/framework-modding.md.

## [0.456.3] - 2026-12-05 - Draft

Texts put right, found by the new check of every text a player reads. No setting is new, and nothing is saved.

### Fixed

- **"Materials to fit and tune" no longer speaks of a version number** in its tooltip, which meant nothing to a player.
- **Seven texts that nothing showed any more are gone** (refusals for brakes, a clutch, a tow and a sling that have since become warnings or
  other words), so translators have less to do. Nothing in play changes.

## [0.456.2] - 2026-12-05 - Draft

A weather screen minds a heater beside it. The small mod with the two instruments, D'thorga Weather 0.1.0, is now whole, so the weather station of 0.451.0 now shows in a game that has it, with its two settings.

### Fixed

- **A heater or a cooler near a weather screen spoils what it reads**, as a campfire, a torch or a stove does. They warm the air by another part of the game and were not noticed.

## [0.456.0] - 2026-12-05 - Draft

The mechanic another faction sends can come to a convoy on the road. **No setting is new or changed.**

### Added

- **Send a mechanic to a convoy on the road**: they meet it where it stands and do one thing after another, for the same price as anywhere else. The convoy's own text names the work in hand and the time left. If the convoy moves on first, what is done stays done, and a letter says what is left.

### For modders

- **What other factions send has a page of its own**, with a whole example of a task: docs/modding/dispatches.md. A PhobosCarrierDef can go to the road.

## [0.455.1] - 2026-12-05 - Draft

Part of the work on the constant lag in a big colony. Nothing in play changes but the time it takes. **No setting is new**: **Quicker checks of what things can do** (General page, **Performance**, on as before) now does more.

### Changed

- **Quicker checks of what things can do: a "no" no longer looks through everything a thing has**, for each feature that no mod builds on. In the owner's list of mods that is about nine in ten of the features there are, though not some of the busiest, such as power and switches, which other mods do build on. Those are asked about as before. The answers are the same for every mod.
- **Our own questions about a map are answered at once**: whether it has fallout, a room's gases, the lines for protective gear, the wind, the wetness of the ground, and who is visiting a vehicle. Each used to look through every mod's list for the map, each time.

### For modders

- **RememberedPart** (Phobos.Framework.Persistence): its Of, given a map or a game, finds your own MapComponent or GameComponent once and remembers it, safely from any thread.
- A dev action, **Framework: check the quicker comp lookups**, goes through every thing on every map and says in the log whether any would be answered otherwise than by the game.

## [0.455.0] - 2026-12-05 - Draft

Power lines across the world map: the first of two parts, on the owner's word. Every price, time, distance and chance is authored by the agent, for the owner to revise. **One setting is new**: **Power lines wear, and storms bring them down** (General page, under **Power lines**), on to start.

### Added

- **The line transformer**: a building of 2 by 2, after Batteries. It sends your home's power out along a line, or takes in what arrives. You set how much, and whether your home comes first when its batteries run low.
- **Lines you plan and then lay.** Choose where a line should go, from a transformer, a home or a caravan: the route is drawn, with what it takes, what would arrive, and whose land it passes. A caravan with the steel, on foot or in vehicles, then lays it by itself, tile after tile, and can stop and go on later.
- **Two kinds of wire, with the real loss.** Steel wire is cheap. Aluminium takes twice the metal and loses a quarter as much. Little power goes very far; much power does not.
- **What a line may feed**: another home of yours, a far place such as the Radio Framework's radar sites, and other factions' towns.
- **Towns pay by the day**, for what arrives. Agree on how much with a visit, by a radio that reaches them, or at a comms console. The silver adds up with them until a caravan fetches it, or they send it. **They come to rely on it**: cut off without notice, they are angry, and the more so the longer they have had it.
- **Asking first.** A line within 3 tiles of a neutral town wants its leave, for some silver. Built without a word, it costs 8 goodwill, once. Allies mind nothing.
- **Lines wear, and come down**, with a setting. Seldom while new, sooner with age, rain and trees. A caravan mends a fallen piece, or goes over a line to make it as good as new. Lines can be taken down again for 60% of their metal.
- **A window for all of it**: what goes into each line, what is lost, every home's transformer, the towns that buy and those that would. An alert names a line that is down and a town in the dark.
- **Four dev actions** to try it quickly.

### For modders

- **Your own far places can take power from a line**, and another wire is a few lines of XML. Whether a caravan stands or travels, and sending it on, is asked in one place for caravans on foot and convoys alike. See docs/framework-modding.md.

## [0.454.0] - 2026-12-05 - Draft

A faction can send a mechanic to something of yours that is stuck. to 1637 of the test pass). **One setting is new**: **A mechanic may land and work beside it** (General page, under **Other factions can be asked to help with a breakdown**), on to start.

### Added

- **Send a mechanic**, beside **Send the parts**, on a call for help: somebody lands near, gets out, walks over, does the work with a bar over them, and leaves. It costs 10 goodwill more. They mend breakdowns and fill the tanks of a gravship; on a vehicle or aircraft they fill the tank, replace destroyed parts, do a service that stops it, mend badly damaged parts and start a flat battery.
- **What lacks no parts, only work, can be helped too**: a flat battery, or damage that stops a vehicle.
- **They come in their faction's own helicopter**, or a shuttle, or on foot where nothing can land. The shuttle needs no expansion, and goes to a ship's open deck in orbit.
- **They are real visitors**: they can be shot, fall and be treated. If what they came in is destroyed, it costs 15 goodwill more.
- **With enemies near, the call warns you and you choose**: they land all the same for more goodwill, or only the parts come. If the enemies come later, the parts come alone and the mechanic's part of the price returns.
- **A gravship's launch window names a mechanic who is still aboard.**

### For modders

- **Work for a visitor is one class**, a DispatchTask, and a way for people to come is a PhobosCarrierDef. PlaceDanger says whether a spot is dangerous for a faction, and GravshipLaunchNotes adds a paragraph to the window before a gravship launches. See docs/framework-modding.md.

## [0.453.0] - 2026-12-05 - Draft

The ground for asking by radio (D'thorga Radio Framework 0.204.0) for what other factions send. to 1625 of the test pass). **No setting is new or changed.**

### Changed

- **The comms console's call is up to date after you ask for something**: what was just asked for is greyed out at once, with its reason.

### For modders

- **A way of asking of your own**: DispatchTalk lays the offers out in the game's negotiation window, with your prices and your lines. DispatchWorker.Misheard says what somebody on a bad line takes down instead. See docs/framework-modding.md.
- **A favour can pay for a dispatch**, and is given back through FactionThanks.GiveBack when it never arrives.

## [0.452.0] - 2026-12-05 - Draft

A faction can bring parts and fuel to a vehicle, an aircraft or a convoy that is stuck, as it does for a gravship. **No setting is new**: it goes with **Other factions can be asked to help with a breakdown** (General page), whose text now names vehicles.

### Added

- **Ask for help with a stuck vehicle or aircraft**, at any comms console: one that cannot start, move or take off. They bring what its destroyed parts cost to replace, what a service needs where that is what stops it, and half a tank of fuel for a dry one. Parts already aboard are left out, and so are parts lying on that map.
- **Help reaches a convoy on the road too**, with no map open: the goods go straight into what the convoy carries, and its people can repair there.
- **An aircraft with a tenth of a tank or less counts as out of fuel.**
- **A battery too weak to start the engine is named as beyond them**: it still needs a jump-start or a charge. With nothing else wrong there is nothing to bring, so there is no offer.

### For modders

- **A way to bring goods can go to a convoy on the road**: road on a PhobosCourierDef. See docs/framework-modding.md.
## [0.451.0] - 2026-12-05 - Draft

The weather a few days ahead, told with honest odds. It is the working half of D'thorga Weather, a small mod to come: until that mod's two instruments are there, **nothing here shows or runs in your game**. **Two settings are new**, and show only with such an instrument in the game: **Weather card** (top right to start) and **Warn of frost** (on to start), both on the General page under **Weather station**.

### Added

- **A forecast whose odds are true.** Where a barometer or a weather screen stands, the next few weathers are chosen early, by the game's own odds. The station sees them rightly up to a point, plays the days ahead two hundred times from there, and counts how often it rains: what it calls 70% comes about seven times in ten. A fire, a forced weather or a sudden cold still changes the sky at once, and the station says that nobody saw it coming. Droughts stay dry, a colony's first eight days have no storms, as ever, and taking the instruments down and setting them up again changes no weather. While something unnatural holds the sky, the station says that nobody can tell.
- **The morning's reading**: somebody who does research walks out to the weather screen once, between eight and noon. Three mornings make a full record, and a morning missed costs one.
- **The weather card**: three days as pictures with the chance of rain or snow, and tonight's low with a frost mark. A click opens the station's page.
- **The station's page**: the chances hour by hour as bands of colour, the temperature to come, the glass as a dial, and the last thirty days' forecasts against what came.
- **A frost warning the evening before**: which crops would die, about how many, and which are safe. Trees and healroot only drop their leaves, so they bring no letter.

### For modders

- **Instruments of your own, in XML**: give any building the weather instrument comp, as a barometer or as a screen. See docs/framework-modding.md.

## [0.449.0] - 2026-12-05 - Draft

A friendly faction can bring what a grounded gravship lacks. **One setting is new**: **Other factions can be asked to help with a breakdown** (General page, under **Other factions**), on to start.

### Added

- **Ask for help with a grounded gravship**, at any comms console, aboard or at home. Any faction that is not hostile, of industrial level or later, brings fuel for a short flight, or the components for a broken-down pilot console or thrusters, and your people do the work. It needs Odyssey, and nothing else.
- **The call says what is wrong and what they would bring**, less what you already have on that map, with the price and the time. What nobody can bring is named too: a blocked thruster, or a part you have not claimed.
- **It costs goodwill by what the parts are worth**: a point for each 50 silver, 5 at the least and 40 at the most, and three quarters of that from an ally. A request that would turn them into an enemy is refused.
- **It goes to the ship**, wherever it stands when they get there, in orbit too. If the ship is lost first, half the goodwill returns.

### Changed

- **Drop pods come down beside a roof, not through it**, for a supply drop as well, wherever open ground is near.

### For modders

- **Say what else can be in trouble**: a PhobosTroubleSourceDef and one class put your own ships, machines or vehicles on the call. See docs/framework-modding.md.
- **A dispatch can be priced by its goods and timed by the distance**, and can have a setting that switches it off, all in its Def.

## [0.448.0] - 2026-12-05 - Draft

What an ally sends when you ask now runs on one shared core, the ground for the rescues to come. to 1607 of the test pass). **No setting is new or changed.**

### Added

- **Supply drops without Vehicle Framework**: an ally's offer at the comms console, at the same price, by the game's drop pods.
- **Supply drops in orbit**: drop pods land on a gravship's open deck, never through a roof. With no open deck the offer is greyed out and says why.

### Fixed

- **A supply drop follows your gravship.** Flying off before it came lost both the drop and the goodwill. If they can find no place to bring it for two days, a letter says so and the goodwill returns.
- **An ally who has turned on you says that the drop is off**, in a letter; it used to just not come.

### Changed

- **A drop already on its way in your save still comes**, and the day's wait between two requests carries over.

### For modders

- **What other factions send is a Def**: PhobosDispatchDef is a kind of dispatch, with its price, its wait, its choices and its words; a new one shows on every comms console. PhobosCourierDef is a way to get there, used by every kind. A dispatch of your own can be sent from C#, between any two factions.
- **GameComponent_PhobosSupplyDrops works as before**, but GoodwillCost and ValueSilver are now read from the Def, not constants, and CooldownTicks is gone.

## [0.447.1] - 2026-12-04 - Draft

A shared way for a job to show that it is waiting, for D'thorga Radio Framework 0.200.2. Without it nothing in play changes. **No setting is new or changed.**

### For modders

- **A wait inside a job can show itself**: JobWait gives the game's bar over the colonist at any zoom, which never runs backwards, and a job line with the time left.

## [0.447.0] - 2026-12-04 - Draft

A packed radioisotope generator can say what it gives, for D'thorga Radio Framework 0.200.0's far radar sites. Without it nothing in play changes. **No setting is new or changed.**

### For modders

- **What a radioisotope generator makes now, in watts, packed or standing**: CompPhobosRadioisotope.WattsNow. 0 once its capsule is cracked.

## [0.446.0] - 2026-12-04 - Draft

Every town on the world map has a kind and a number of people, for D'thorga Radio Framework 0.199.0. Without it nothing in play changes. Every number of people is authored. **No setting is new or changed.**

### For modders

- **What a town is** (TownKinds.Of): a village, a town, a large town or a city, with how many live there. With Custom Base Framework it is the kind that mod builds (a metropolis, a vicus); without it, one drawn by the town's own number. Nothing is chosen for the other mod.
- **Kinds are Defs** (PhobosTownKindDef), and another mod that plans its towns is read by a Def too (PhobosTownPlanSourceDef).

## [0.444.1] - 2026-12-04 - Draft

A letter in the inbox remembers whether it was sealed, for D'thorga Radio Framework 0.197.0. Without it nothing in play changes. **No setting is new or changed.**

### For modders

- **A message may be sealed** (PhobosMessage.isSealed). It is saved with the letter; the radio draws the wax.

## [0.444.0] - 2026-12-04 - Draft

Vehicles keep their radios (the owner's Mongoose, flying with none, 4 December 2026). **No setting is new or changed.**

### Added

- **A fitting lost with its part is ordered again once the part is whole**: the same materials and work as the first time, and you can cancel it on the Fittings tab. A message says so. Until now it was gone for good, the radio a vehicle came with included.

### Fixed

- **Radio bays and other small bays are no longer among the first things hit under Combat Extended.** Their hit weights were the wrong way round there: radio bays, fuel and oil pumps, racks, trays and some 60 other small parts were meant to be hit rarely and were hit more than almost anything else inside. Without Combat Extended nothing changes.
- **Vehicles get back what that cost them, once and free**: the next time one of yours loads, each empty small bay gets the fitting its logbook last says was put there, or the one the vehicle came with. One you took off stays off, as far as the logbook remembers (its last 200 entries). A bay still broken gets it ordered once it is whole.

### Save compatibility

- Two new entries on each vehicle: what it lost with its parts, and whether the one-time return was done. No part moves.

### For modders

- **Leave hitWeightCE out of a part you add** unless Combat Extended should hit it less than the inverse of hitWeight. A test now holds our own to that.

## [0.442.2] - 2026-12-04 - Draft

One of the game's own slow spots, put right for the game and every mod at once. Nothing in play changes but the time taken. **One setting is new.**

### Added

- **A setting, Quicker checks of what things can do, on by default** (General, Performance). The game takes a lock each time it finds that a thing lacks a feature it asked about, and this gives the same answer without it. Alone, the question takes about 4 billionths of a second in place of 14; with two threads asking at once, 5 in place of 65. Turning it off or on takes effect at once, so the two can be compared. It stands down by itself if an update of the game no longer takes the lock.

### For modders

- **SwitchedPatch takes a transpiler** as well as a prefix and a postfix.

## [0.442.1] - 2026-12-04 - Draft

Less work for the same play, found in a recording of the owner's colony with the new savings report. Nothing in play changes. **No setting is new or changed.**

### Changed

- **Air defences look for hostile aircraft once every 15 ticks for a whole map**, not once for each turret each time it asks. Whether an aircraft is in the air is still read at every look, so one that takes off is seen at once.
- **Testing notes cost less**: with Note features as they are seen working on, asking whether a thing has been noted already no longer takes a lock.

### For modders

- **DefComp asks a thing for a comp only if its kind can have one.** Asking the game for a comp that is not there is far dearer than finding one. It finds comps that Defs list, not one given to a single thing in play.

## [0.442.0] - 2026-12-04 - Draft

What the colony's places have to say, for D'thorga Radio Framework 0.189.0 to carry. Without it nothing in play changes. to 1299, 1308 and 1310).

### Added

- **Another home's report tells of crops killed by cold or poison, and of a works in trouble**, with D'thorga Radio Framework.
- **The fleet board, a convoy's pane and that of a caravan on foot say when home last heard them**, with D'thorga Radio Framework.

### For modders

- **PhobosReports is a door any mod can hand its news through**: what has happened at a home, and what stays wrong there. The Framework's page for modders has an example.
- **A sender of the colony's own** (PhobosMail.KnowOurs) says how often they write, and a mail kind may take a thing's picture (iconThing).

## [0.441.1] - 2026-12-04 - Draft


### Changed

- **A radio station's radioisotope cell can crack too**, by the same setting as the generators. A station destroyed, or damaged below a third of its health, may leave dust in a cell or two. One still standing has lost the cell, and another can be fitted.
- **The setting is now called When a radioisotope generator or cell is broken.** Its default is still Realistic.

### For modders

- **CompProperties_PhobosStandbyBattery has steadyDustCells** (2): 0 for a steady source with no capsule to crack.

## [0.441.0] - 2026-12-04 - Draft

Radioisotope generators: power and warmth for a lifetime, with nothing to bring.

### Added

- **Four radioisotope generators**, of 150, 300, 600 and 1,200 W, in the Architect's D'thorga tab: no fuel to bring, no switch, no breakdowns and no radio noise. The guide's Getting started chapter says how they work.
- **They warm their room** winter and summer, the 300 W one as much as a heater, and weaken by 0.8% a year, as real ones do.
- **Their fuel is built in and comes back whole** when one is taken down, or destroyed with its capsule whole. Packed up and moved, one keeps its age.
- **A broken capsule can leave radioactive dust**, which harms whoever lingers in it without a gas mask (needs D'thorga Medical's radiation model).
- **A setting, When a radioisotope generator is broken** (General, Radiation): Mild, Realistic (the default) or Harsh.

### Changed

- **The settings section Radiation from blasts is now Radiation**, as it holds the new setting too.

### Compatibility and limits

- **With Dubs Rimatomics the fuel is its plutonium**, as much a watt as in its own generator; otherwise uranium, a game simplification.
- **Take the generators down before removing the mod**: they go with it, fuel and all.

## [0.440.0] - 2026-12-04 - Draft

What the radio stations' radioisotope cell needs. Nothing in play changes by itself.

### For modders

- **A building's standby battery may have a source that never rests beside it** (the upgrade figure standbySteadyWatts): it carries the building's draw first, charges the battery with the rest, and warms the room.
- **A battery that has cut out waits for some charge** before it gives power again, a tenth above its low warning.
- **CompPhobosStandbyBattery.Step takes the building's whole draw and whether it runs off the grid**, in place of the load alone; ask Carries in place of Supplies, and take GridWatts from the grid.

## [0.439.0] - 2026-12-04 - Draft

A mailbox any mod can post to.

### Added

- **The colony's mail**: one list of letters for all your homes, kept until you throw them away. D'thorga Radio Framework 0.184.0 fills it and has the window for it; with no mod that posts there, nothing of it shows.
- **A setting, Most mail kept** (General, Mail; 1,000 by default; 250, 500, 1,000 or 2,500). At the limit the oldest read routine letter goes first. One that is unread or pinned never goes to make room.
- **One alert for all unread mail**, with who wrote and what about. A click opens the mail.

### For modders

- **Any mod can post to the mail** (PhobosMail.Deliver), with kinds of message that bring their own buttons and ways of travel that give the postmarks their words. The modders' page has a section on it, The colony's mail.
- **A piece of the planet laid out flat** (FlatMapRule), for a map in a window.

## [0.438.0] - 2026-12-04 - Draft

What D'thorga Chemistry 0.1.0 needed to be whole. Without it nothing here shows.

### Added

- **Parts of working machines wear** (Options, Mod settings, D'thorga Framework, General, Machines with working parts): on by default, as the owner asked, and off for anybody who would rather not look after them.
  Off, no part wears, no catalyst ages, no adjustment drifts, and damage to a machine spares its parts. What is worn already stays so until it is mended once.
- **How fast they wear**, beside it: slow (half), normal or fast (twice).
- **Researchers keep a machine adjusted**, by themselves, once every day and a half of its work. How well depends on their Intellectual, up to level 10. A switch in the machine's window, Keep set, leaves it to you.

### For modders

- A plant may name one part as its adjustment (care), which is put right by work alone.
- With Dubs Bad Hygiene, a machine may fill a store from the plumbing (CompProperties_PhobosPlantWater).
- The modders' page for chemistry shows a reaction, a whole machine, an upgrade and a pipe's port.
- What happens at a works is noted for the test list, with Note features as they are seen working on.

## [0.436.0] - 2026-12-04 - Draft

For modders only; nothing in play changes by itself.

### For modders

- **A fitting's picture may take another fitting's places** (placesOf on PhobosFittingPictureExtension), so two that go on one mount share one list. D'thorga Radio Framework's flat satellite antenna uses it.

## [0.435.0] - 2026-12-04 - Draft

The sounds of D'thorga Chemistry's machines, which is being built. Nothing else changes in play. Not yet heard in game.

### For modders

- **A plant's sounds, as a list in its XML**: what goes on while a device works, softer the less hard it does; what comes now and then, when a device begins, as a vessel fills, when the machine cuts out, and
  when what it holds is let out. A hatch, a fire that is lit and a gas valve may each have a sound too. Wrong names are said when the game starts.

## [0.434.1] - 2026-12-04 - Draft

A depot has its own icon on the world map. Not yet seen in game.

### Fixed

- **A depot's world map icon is a red drum and a crate under a canvas roof**, where it borrowed the dashboard's fuel lamp. AI-generated on the owner's graphics card and picked by the owner on 4 December 2026.

## [0.434.0] - 2026-12-04 - Draft

The soil behind D'thorga Farming's field care, and the goods it uses.

### Added

- **Quicklime, urea and the soil test kit**: goods that D'thorga Farming uses and D'thorga Chemistry, which is being built, will make. Without Farming nothing sells or uses them.
- **Potash feeds a field** with potassium, as well as melting glass.
- **Biosolids from Dubs Bad Hygiene** hold nitrogen, phosphorus, potassium and carbon, which a field's soil counts with D'thorga Farming. What Dubs does with them is unchanged.

### For modders

- **A soil's sums** (SoilRule): acidity, humus and three plant foods through weather, lime, fertiliser, ploughing and harvest, worked out in one step over any time. Every figure is in one place and XML may
  change it.
- **Goods to spread** (PhobosSoilGoodExtension): what a gram of something gives the soil. A mod whose own work spreads them says so with one call.

### Save compatibility

Safe to add. Nothing new is saved here.

## [0.433.0] - 2026-12-04 - Draft

A machine of D'thorga Chemistry, which is being built, now shows on the map what goes on inside it. No building uses this yet.

### For modders

- **More that a plant can show on the map** (map, on the plant): an opening that glows as hot as its vessel is, by day and by night; smoke from a flue, dark while the fire is cold and pale once it is hot;
  steam; a fan that turns while its device works; frost on what is below freezing; a painted heap that rises as its vessel fills. Each may name an upgrade it shows with, or without. Each follows the
  plant's own sums, so nothing glows that is not hot.
- **Firelight** (CompPhobosPlantGlower): the game's own light, lit while the plant glows, whatever the building's electricity does.

### Save compatibility

Safe to add. Nothing new is saved.

## [0.432.0] - 2026-12-04 - Draft

A gas holder and a valve for the gas pipes of D'thorga Chemistry, which is being built. No building uses them yet.

### For modders

- **A port that takes any gas** (role Holds, with no gas named), for a holder. Empty, it takes the first gas that comes; then it is for that gas until it is empty again. No second gas can be laid to its
  other side, and it can be emptied into the open air by a button.
- **A valve in a pipe** (Building_PhobosGasValve, with the game's own switch comp). Somebody goes and turns it. Shut, it parts the pipe in two, and it joins pipes only at its two ends.
- **What a building shows on the map** (map, on the plant): first a gauge behind a clear window in its picture, as full as a vessel and in the colour of its gas.
- A plant with nothing at work in it, as a holder is, needs no window and has no button for one.

### Save compatibility

Safe to add. A valve saves how it stands; a holder saves what it holds, as every plant does.

## [0.431.0] - 2026-12-04 - Draft

What the machines of D'thorga Chemistry need to take upgrades, which is being built. No building uses it yet.

### For modders

- **An upgrade can show in a machine's live window**: a view's layer of the kind Picture draws a painted piece, and any layer may name an upgrade it shows with, or without.
- **A membrane**: a plant's mover or valve may hold back a share of what it would let through (holdsBack and heldBack, and the figure HeldBack for an upgrade to change).
- **A port may say where its painted flange ends** (flange). A short leg of pipe in the gas's colour then joins it to the pipe, so a machine's picture need not be painted to the cells.
- A wheel is drawn pale only where its layer says so.

### Changed

- The frost of a machine's window is a patch of crystals with no edge, and the air separator's pellets are drawn as charcoal.

### Save compatibility

Safe to add. Nothing new is saved.

## [0.430.0] - 2026-12-04 - Draft

For D'thorga Radio Framework 0.180.0, where home sees the road through a convoy's own camera. **Install both together.**

### Added

- **An ambush home saw through the convoy's road camera is easier to get away from.** Driving through and turning back are each 10 points likelier, besides the 10 for a warning by radio and within the same limits, and the choice says so. Without the Radio Framework
  nothing changes.

### For modders

- IConvoyReachSource has SeenFromHome, false unless a source answers it, and ConvoyRadio.SeenFromHome(convoy) asks it. AmbushRule.Chance takes watched, worth WatchedBonus.

## [0.429.0] - 2026-12-04 - Draft

For D'thorga Radio Framework 0.178.0, where faint voice lines count. **Install both together.**

### Changed

- **A vehicle with nobody aboard takes orders only over a line clear enough for them.** A faint voice line home, which the Radio Framework now counts for talk and advice, does not send it off, drive it on or turn it round. With people aboard
  a faint line does for a warning of an ambush, a medevac call or talking an airdrop in. Without the Radio Framework nothing changes.

### For modders

- ConvoyReach has Faint, and CarriesOrders (in touch, and not only faintly); ConvoyRadio.CarriesOrders(convoy) asks it beside InTouch.

### Save compatibility

Safe to add. Nothing new is saved.

## [0.428.0] - 2026-12-04 - Draft

More that a machine's window can show, for D'thorga Chemistry, which is being built. No building uses it yet.

### For modders

- **Three more kinds of layer for a machine's live picture**: Sieve (pellets that hold one gas back, its colour creeping up the bed), Pellets (a heap as high as the vessel is full) and Drips.
- **A layer's turn**, 1 or 2, makes beds and their pipes take turns; its grain sets how large its grains are drawn. A wheel behind the painting is drawn pale, as it lies in a dark opening.
- A wide space of boiling liquid has more bubbles.

### Save compatibility

Safe to add.

## [0.427.0] - 2026-12-03 - Draft

A machine's own log and its alert, for D'thorga Chemistry, which is being built. No building uses them yet.

### Added

- **What has happened to a machine** is listed at the foot of its window: the last forty changes worth a line, and the parts that were mended, newest first.
- **An alert, "Machine needs seeing to"**, for a machine that will not come right by itself: it has run out, something in it is being harmed, or a badly worn part waits for it to be let go cold. A
  machine set to off raises none, and nor does anything colonists will see to by themselves.

### For modders

- An option with off set to true says that the plant is meant to stand still with it.

### Save compatibility

Safe to add.

## [0.426.0] - 2026-12-03 - Draft

People's hands at a machine, for D'thorga Chemistry, which is being built. No building uses it yet.

### Added

- **Haulers feed a machine and empty its bin by themselves**, mechanoid lifters too. Its window has a row for each store, with a button to stop that and, where there is a choice, one for each thing
  that may be brought.
- **A fire that has gone out is lit again** by whoever does basic work, as long as it has fuel and is not set to out.
- **Builders mend a machine's worn parts**: by themselves below 50%, or at the level chosen in its window, or only when told. Mending takes the share of the part's materials that is worn. A
  catalyst is changed whole, and the old one gives some of its metal back.
- **Some parts must cool before they can be touched**, and the window says which vessel they wait for. They hold up no other part meanwhile.
- **Damage to the building lands on one of its parts.**

### Changed

- **The two builders' jobs for building upgrades also mend parts**, so in the work list they are now called bring materials for upgrades and mending, and fit upgrades and mend machines' parts.
  Upgrades are ordered, brought and fitted as before.

### For modders

- hatches, wells and services on PhobosPlantDef say where goods go in and come out, which stores fill themselves, and what mending each part takes. A part without a service is a config error.
- IBuildingWork is any piece of builders' work on a standing building: put one on the map's registry, and the two jobs do it.

### Save compatibility

Safe to add. An upgrade on order carries on.

## [0.425.0] - 2026-12-03 - Draft

Gas pipes between machines, for D'thorga Chemistry, which is being built. No building uses them yet.

### Added

- **Gas pipes that take the colour of their gas.** One pipe serves for every gas: the machines joined to it name it. A pipe or a machine that would join two gases cannot be placed there, and the
  message names both. Each machine's ports are marked while pipes or machines are placed, and while it is selected, with an arrow the way the gas goes.
- **Two machines whose ports meet need no pipe between them.** A port joined to nothing is named in the machine's pane.
- **A pipe shares its gas between the machines on it** every six game minutes, until they are as full as each other. It holds nothing, so one that is broken falls cleanly in two and lets nothing out.

### For modders

- PhobosGasDef names a gas, its colour and all that may come along in it; ports on PhobosPlantDef say which store joins which gas and where; PlaceWorker_PhobosPlantPorts goes on
  the building. Building_PhobosGasPipe is the pipe, and one whose drawerType is None lies under the floor.

### Save compatibility

Safe to add. Pipes save nothing of their own.

## [0.424.0] - 2026-12-03 - Draft

The window of a building with a plant in it, for D'thorga Chemistry, which is being built. No building uses it yet.

### Added

- **Look inside a machine at work.** A building with a plant has a button that opens it cut open: the heat glows as hot as it is, stones and liquids stand at their level, flames and
  smoke follow the fire, marks drift along the pipes as fast as the gas moves, and a worn lining shows its cracks. Beside it are the controls, each reading with its last two days, and the
  health of every part. It stands still while the game is paused.
- **A porthole onto the molecules**, opened from that window: a few dozen stand for all there are, in their true shares, faster when hotter. A ring marks each reaction, orange where it gives heat and
  blue where it takes it.

### For modders

- **A plant's live picture is XML**: a painting with its hollow spaces clear, and a view block on PhobosPlantDef that says what each space and pipe shows. A plant without one has its
  readings, controls and parts in the window all the same.

### Save compatibility

Safe to add. The window saves nothing.

## [0.423.0] - 2026-12-03 - Draft

Chemical plants become Defs a building can carry, for D'thorga Chemistry, which is being built. No building uses them yet.

### For modders

- **A whole works in XML**: PhobosSubstanceDef and PhobosReactionDef hold the published figures and where they come from, and PhobosPlantDef names a plant's vessels, devices,
  parts, controls and readings. CompProperties_PhobosPlant puts it on a building and PhobosPlantChangesExtension lets a building upgrade change its figures.
  A reaction that does not balance, or a device between vessels that are not there, is a config error in plain words.
- **Parts wear by work, by heat and by starting from cold**, and a worn part only does less: what that costs is worked out, never written.
- **A plant gives its lost heat to its room**, as the game's electric smelter does for its power, keeps its heat and contents in the save by name, rests for nothing once
  cold, and works on without electricity where a part needs none.
- **The stage and elapsed-time rules moved to the core** (StageRule, ElapsedRule, in Phobos.Framework.Rules), so buildings and vehicles share them.

## [0.422.0] - 2026-12-03 - Draft

### Added

- **A remote gun aims worse through a coarse picture.** When the radio driving a vehicle says its signal leaves the picture coarse (D'thorga Radio Framework 0.173.0), the vehicle's pane says so, and the guns an operator aims
  through it lose accuracy, at most half. Guns with a gunner aboard, and guns set to fire on their own, are not affected. Works with and without Combat Extended.

### Save compatibility

- Safe to add.

### For modders

- RemoteLink has PictureAim: what a gun aimed through the picture keeps of its accuracy, 1 unless the link's source says less.

## [0.421.0] - 2026-12-03 - Draft

The sums behind chemical works, for D'thorga Chemistry, which is being built. Nothing in play uses them yet.

### For modders

- **Chemical plants, worked out from published figures**: substances (Substance), reactions (Reaction, ReactionRule), vessels (ProcessVessel) and a whole plant of
  heaters, coolers, pumps, valves, burners and electric cells (ProcessPlant). A reaction's heat and the point where it stops are worked out from its substances, never typed in.
  Matter and energy always balance, and 47 tests hold it to that and to measured figures. Game-free, like the rest of the rules. The design and its sources:
  docs/development/building-systems.md.

## [0.420.0] - 2026-12-03 - Draft

Water for whoever lies in a bed, for D'thorga Patches 0.56.0.

### For modders

- **A building linked to a bed can give water to whoever lies in it**, from Dubs Bad Hygiene's plumbing: CompProperties_PhobosBedWater, with
  the thirst it acts below, the litres and whom it reaches. Nothing uses it without D'thorga Patches.
- CompProperties_PhobosPipeUnderlay takes onlyWithThirst, so nothing is laid while thirst is off.
- ISteadyLook: a comp looked at every 250 ticks whatever its building does with its own ticks, for a comp added to another author's building.

## [0.419.0] - 2026-12-03 - Draft

The rules for a partner who disagrees, and for one who is kept waiting (for the radio's joint research, 3 Dec 2026).

### Added

- **For modders: shared work has rules for when two sets of figures do not agree**, what running the work again gives, and how long a partner waits before they ask and before they close the file.
  D'thorga Radio Framework 0.171.0 uses them. Nothing in play changes by itself.

### Save compatibility

- Nothing is saved.

## [0.418.0] - 2026-12-03 - Draft

A mount for a satellite dome on land vehicles and boats, and fittings that are drawn on any vehicle, for D'thorga Radio Framework 0.169.0.

### Added

- **A satellite dome mount** on every land vehicle and boat with our systems, submarines and unpowered trailers left out. It stays empty until a dome is fitted.

### Save compatibility

- The mount goes after every other part, so a vehicle in a save keeps its parts and their damage as they were.

### For modders

- PhobosFittingPictureExtension on a fitting draws one small picture on any vehicle while it is fitted, turned with it, at places you give or one worked out.
- A part added last can say its lastOrder: higher numbers go after lower ones, whatever loadout they come from. Use it for a part added to a loadout that others build on.

## [0.417.0] - 2026-12-03 - Draft

The sums for work that is read out by voice (for the radio's joint research, 3 Dec 2026).

### Added

- **For modders: a round of shared work may have a limit of its own**, by what carries it, and there is a rule for how long it takes to read out. D'thorga Radio Framework 0.168.0 uses both.
  Nothing in play changes by itself.

### Save compatibility

- Nothing is saved.

## [0.416.1] - 2026-12-03 - Draft

A shared way to draw a part that turns, so that it turns smoothly (for the radio's radars and dishes).

### Added

- **For modders**: TurningPart draws a turning part on by the time each frame takes, steadily or toward an angle, at every game speed. Nothing changes in play by itself.

### Save compatibility

- Nothing is saved. Safe to add and to go back from.

## [0.416.0] - 2026-12-03 - Draft

Building upgrades that show (the owner's direction of 3 Dec 2026, on the radio's antennas).

### Added

- **The Upgrades window draws the building with each upgrade on it**, where the upgrade changes how it looks, and says what the upgrade would do to that very building where the
  building can tell. D'thorga Radio Framework's antennas use both.
- **For modders**: pictures for a building's upgrades in XML, added to the building's own or in its place; a switch that retires an upgrade without taking it from those who have it;
  and two interfaces, for a building that draws itself and for one that can say what an upgrade does. The modding guide has them.

### Save compatibility

- Safe to add and to go back from.

## [0.415.0] - 2026-12-03 - Draft

Middle ways on the road, from a look over every choice window of ours (the owner's question and yes of 3 Dec 2026).

### Added

- **Ambushers can be paid to let a convoy pass.** The ambush window has a fourth choice when people lie in wait: silver from what the convoy carries, by their strength, at least 200. They
  may refuse, and then you keep the silver and the ambush goes ahead. A convoy that cannot drive away may still pay.

### Changed

- **A delivery for a settlement's contract can be handed over in parts.** Bring what you have and the rest before time runs out; they pay once all has come. If the rest never comes they
  keep what you brought and give a part of the goodwill.

### Fixed

- **The ambush window names who lies in wait.** It called every ambush one of wild animals, raiders too.

### Compatibility and limits

- **For modders:** goodwill given for help goes through one place, which another mod may keep (D'thorga Radio Framework's favours do), and so does using up goods that lie in several stacks.

### Save compatibility

- Safe to add to a running colony. Contracts already open can be handed over in parts too.

## [0.414.0] - 2026-12-03 - Draft

The sums for what a partner asks back, and what they gain (for the radio's joint research, 3 Dec 2026).

### Added

- **For modders: the other side of work shared with a partner**: how long a log they ask for is kept so that it holds nothing up, how many pieces make a sample, and how much better their own
  people become. D'thorga Radio Framework 0.165.0 uses all three. Nothing in play changes by itself.

### Save compatibility

- Nothing is saved.

## [0.412.0] - 2026-12-03 - Draft

The sums for a partner who is better at some things than others (for the radio's joint research, 3 Dec 2026).

### Added

- **For modders: a partner's share can depend on the work**: more where they are good at it, and more again where they are interested. Beside it, a rule that chooses one or several things from
  a seed, by weight, the same way every time. D'thorga Radio Framework 0.161.0 uses both. Nothing in play changes by itself.

### Save compatibility

- Nothing is saved.

## [0.411.0] - 2026-12-03 - Draft

The sums for work shared with a partner far away (for the radio's joint research, 3 Dec 2026).

### Added

- **For modders: work shared in rounds**, as figures a Def can hold and rules that name no game: how much a partner adds, the most they do, what they ask back, and how long a
  project takes alone and together. D'thorga Radio Framework 0.160.0 is its first user. Nothing in play changes by itself.

### Save compatibility

- Nothing is saved.

## [0.410.0] - 2026-12-03 - Draft

Fitted upgrades weigh what they are made of (for the owner's word of 3 Dec 2026 that antennas can be packed up and moved).

### Changed

- **A building's fitted upgrades count in its weight.** One that can be packed up is as heavy to carry as all its parts, and its information card lists the upgrades under Mass.

### Save compatibility

- Nothing is saved. Fitted upgrades already stayed with a building that was moved.

## [0.409.0] - 2026-12-03 - Draft

A bay for the slow-scan console (the owner's word of 3 Dec 2026).

### Added

- **A slow-scan bay on every land vehicle**, for D'thorga Radio Framework 0.149.0's slow-scan console. It is added after every other part, so a vehicle in a save keeps its
  parts as they were. Boats and aircraft have none.

## [0.408.0] - 2026-12-03 - Draft

How much radio a crewless truck needs, and what happens to its supply run (the owner's two answers of 3 Dec 2026).

### Added

- **The button If the link is lost is on the world map too**, for a vehicle with a remote control kit. It says what the vehicle does there when nobody drives it by
  radio: hold, come back to where it set off, or carry on.

### Changed

- **One call is enough only for a route kit.** A truck with nobody aboard and a route kit drives to where you sent it by itself, with no radio reach asked of it on the
  way. One with only a remote control kit needs somebody at the radio until it arrives (D'thorga Radio Framework 0.148.0). Without them it stands still, and after a
  game hour follows its button.
- **A supply run sent somewhere else goes there first, then takes up its run again.** It stays there a game day and drives on to the stop it was making for. It no
  longer ends the run.
- **A crewless truck that cannot go on says why on the way too**: a broken kit, or no fuel.

### For modders

- RoadOrder says whether it needs an operator, and has Leave for when they go; its Shown is a VehiclePawn.

## [0.407.0] - 2026-12-03 - Draft

Crewless trucks go where you right-click (the owner's report of 3 Dec 2026, two trucks that would not leave a town).

### Added

- **Send a truck with nobody aboard by right-clicking on the world map.** Select one or several and right-click a place, as with any caravan. Each vehicle
  needs a working route kit or remote control kit. With D'thorga Radio Framework 0.146.0 a colonist is called to tell it by radio; without that mod the truck
  goes by itself. It says why when it cannot go, and goes once it can.
- **On the road it keeps to radio reach** by the supply runs' two settings: out of reach it holds, carries on or turns back to where it was sent from.

### Changed

- **A supply run takes your own orders.** Right-click one of its stops and it goes there now. Right-click anywhere else and the run ends, its stops kept.

### Fixed

- **Two crewless trucks stood for ever after trading**: a right-click marked them as travelling with nobody to drive, and the supply run started afterwards
  waited for that journey to end. Trucks stuck like this in a save go again by themselves: a run to its stop, others once somebody radios them.

### For modders

- IConvoyReachSource has AskOrder, with a default answer, so a radio tie-in written for an earlier version still works.

## [0.406.0] - 2026-12-03 - Draft

Work passed on to mechanoids. Nothing a player sees changes by this mod alone.

### For modders

- **A job of one work type can be offered to mechanoids of another, and to nobody else**, in XML alone: a WorkGiverDef with the class
  WorkGiver_PhobosMechWork, its own work type and priority, and a PhobosMechWork extension whose sameAs names the original work giver.
  The original decides everything else. D'thorga Patches uses it for Rimefeller's autoclaves.

## [0.405.0] - 2026-12-03 - Draft

A starved fire can flare up when its door is opened (the owner's answer of 3 Dec 2026).

### Added

- **Opening the door on a starved, hot room can make it flare up** (a backdraught): flame bursts through the doorway and burns whoever is
  there, the worse the less air was left, and further from a bigger room. A fire shut in until it has used up the air is ready to do it
  until the room cools or is aired.
- **A warning comes first**: smoke puffs round the door, its inspect text says so, and a new alert, Starved fire behind a door, takes you to
  it. Only a door that has shown its warning for about 14 game minutes can burst. **Firefighters may open one by themselves**: forbid the
  door to stop them.
- **Its own setting, on by default**: Opening the door on a starved fire can make it flare up (General, Gases). It needs Fires in closed
  rooms run out of air.

### Compatibility and limits

- **Breaking down a wall or a door does not set one off**, only opening a door.
- **Nothing is saved**: after a load the warning runs again before a door can burst.

## [0.404.0] - 2026-12-03 - Draft

Friendly towns by radio (the owner's reports and cards of 3 Dec 2026).

### Added

- **Call a friendly town from any vehicle convoy standing at it** (the owner's report: no option to trade anywhere at a town the trucks were
  simply driven to). A button on the world map calls a colonist to the radio, then opens the trade window. It works with nobody aboard, on a
  run or not, and one colonist speaks for every convoy there. Needs D'thorga Radio Framework.
- **A friendly town's people move cargo between your vehicles** (the owner's request): a new button on a convoy there, Ask the townsfolk. Pick
  any two vehicles at the town, of one convoy or two, towed trailers too, and goods go both ways in one order. It is free and takes a game hour
  a tonne, at least a quarter hour; the vehicles must stay. A depot of yours at the town can be emptied into a vehicle the same way. Someone
  aboard asks at the gate, or a colonist asks by radio.
- **They also jump-start, refuel, pump and repair** (the owner's card, "All four"). A low battery is started from the town's charger, with no
  donor, kit or booster pack. A tank is filled from fuel any of your vehicles there carries, as cargo or in a tanker. A fluid is pumped from one
  tanker to another, ten tonnes an hour. A waiting repair whose parts are aboard is done in a game hour; work for a tuning rig stays for home.
- **A supply run or an aircraft's round waits for the townsfolk** to finish before it leaves.

### Fixed

- **A truck sent back to one of its stops stays there** (the owner's report: sent back to a town three times, it turned for home each time).
  With its supply run still running, it took itself as stopped short of the stop it was making for and drove on at once. Now it has arrived,
  and it waits and works as that stop is set.
- **A changed wait counts at once.** Changing a supply run's wait while the truck stands at that stop left its stay as it was.
- **A truck with nobody aboard no longer runs its battery flat at a halt.** A crewless convoy standing on the world map runs its engine while
  its battery is below a quarter, until it is half full, and for a while when its air brakes have leaked down. Its panel says so.
- **A held truck says when its battery is flat**, rather than speaking only of radio reach.

### Changed

- **A trade stop waits a game day by default** (the owner's card, "Longer wait, then go on"), not an hour, on supply runs and aircraft rounds.
  Stops already planned keep the wait they have.
- **Goods bought by radio are shared out over the convoy's vehicles**, each by its own room, not all put in one.

## [0.403.1] - 2026-12-03 - Draft

### Changed

- **Finding the tile beneath an aircraft in flight costs next to nothing.** It measured the planet's tiles one by one until it met one near
  enough; it now steps there from where the aircraft was last. Holding station, refuelling in flight and the radio's flying relays use it.

## [0.403.0] - 2026-12-02 - Draft

Fire, smoke and bad air

### Added

- **People keep out of smoke and carbon monoxide**: nobody goes by themself to haul, work, eat or sleep where the air would harm them, and
  anyone caught in it gets out; an alert shows the places. Firefighting, rescue, care and your own orders still go in, and so does anyone
  whose mask stops it. A setting, on.
- **Fires in closed rooms run out of air**: they burn low and can go out, and an open door or vent feeds them again. A setting, on.

### Fixed

- **Vehicles at Work no longer parks in a fire**: no stopping place within 10 cells of one will do, and a place that catches fire on the way
  is changed for another. Our own gathering and supply runs keep clear too. The way there may still cross flames.
- **The smoke alarm senses Combat Extended's smoke**: it read only the game's own smoke and carbon monoxide.

### Compatibility and limits

- **Nobody keeps out of air that harms no one**: carbon monoxide and the game's own smoke count only with D'thorga Medical and its settings
  for them, Combat Extended's smoke only while its smoke effects are on.

## [0.402.1] - 2026-12-02 - Draft

### Fixed

- **The shower trailer's water heater saves fuel when plugged in, and is heard burning**: the part that does both waited for a tick the
  heater never gets, so plugged into power it burned all its chemfuel, where half was promised, and its burner was silent. Found by a new
  test, after the same fault in the radio's Yagi beam.

## [0.402.0] - 2026-12-02 - Draft

The rule behind "the nearest helper goes"

### Added

- **For modders: a shared rule for leaving work to someone nearer** (NearHelpRule and LeftToNearer), first used by D'thorga Medical
  0.42.0 for patients. It says when a far helper stands back, and for how long at most. Nothing in play changes by itself.

## [0.401.0] - 2026-12-02 - Draft

Bulk selling

### Added

- **A tanker sells its load to a town** (the owner's cards of 2 Dec 2026): Bulk sale, beside Bulk order, sells the selected compartment's
  fluid at the game's own price for the same goods, paid from the town's own silver, so a town buys no more than it can pay for. Untreated
  water fetches 75% and contaminated water 40% of the price (agent's figures). The same 15-day wait as buying covers selling. With nobody
  aboard, the colonist on the radio line negotiates.

## [0.400.2] - 2026-12-02 - Draft

### Fixed

- **A tanker's bulk order works over the radio** (the owner's report of 2 Dec 2026: "Nobody in this caravan can negotiate" with a
  colonist on the line): with nobody aboard, the colonist on the radio for its trade at that town negotiates the order, at their price,
  and the stop counts it as a trade. Before they are on the line, the button says nobody is on the radio yet.

## [0.400.1] - 2026-12-01 - Draft

### Fixed

- **A crewless supply run no longer stops on the world map as "Everyone is downed"** (the owner's report of 1 Dec 2026: a tanker with
  nobody aboard left its colony and stopped at once). Vehicle Framework counts a caravan as able to move with nobody well aboard only when
  its vehicles have no driver's seat; ours keep the seat and are driven by the route kit, or an aircraft's optionally piloted kit, so a
  caravan of only such vehicles now moves on, and a stopped one sets off again by itself.

## [0.400.0] - 2026-12-01 - Draft

Trading by radio

### Added

- **Supply runs stop at friendly towns** (the owner's cards of 1 Dec 2026): a town that is not hostile can be a stop, set to trade by
  radio (its default) or to give the truck's load as a gift. With nobody aboard, a colonist on a radio elsewhere trades for it with the
  Radio Framework; what is bought goes into the truck, and anything that does not fit waits in a depot at the town, taken back at the next
  visit. People and animals are not traded this way.
- **Crewless aircraft rounds trade by radio too**: with nobody aboard, a round's Trade stop at an ally's town is traded the same way. With
  a pilot aboard, the pilot trades as before.
- **A go-between trader for trades made away from the goods**, for any mod: the game's own trade window, with the town's stock and prices
  and a caravan's goods, for a negotiator who is not with them.

### Changed

- **A town's gift is one shared rule**, used by aircraft rounds and supply runs alike; its refusal no longer speaks of flying. Nothing
  else in play changes.

## [0.399.0] - 2026-12-01 - Draft

Split attention

### Added

- **Split attention**, a condition any of our mods may give a colonist while they do something that needs close attention beside their
  work: shown in the health tab, it slows all their work by about 15% until it ends. The radio's calls on the go are its first use
  (advising and teaching by radio while working).

### Changed

- **A shared shape for doctor work that goes to a patient** (the owner's card, "pure tidy"): any of our mods may build on it, and a bed
  machine's pass can now name who needs something first (a ventilator's tube). D'thorga Medical uses both from 0.41.0. Nothing changes in
  play.
- **The shared tick cache can list its fresh answers**, for a reader that looks over them all (the radio's cross-band vehicles, moved onto
  it in Radio 0.135.0). Nothing changes in play.
- **One search for a treatment's item** (the owner's card of 1 Dec 2026, "medicine searches"): what the doctor carries first, then the
  nearest stack they can reach and hold, never a burning or forbidden one, and the hold its check asks is the hold its job takes. D'thorga
  Medical's doses, devices and radiation medicine use it from 0.41.0. Nothing changes in play by itself.
- **One patient rule for every treatment** (the owner's card of 1 Dec 2026, "machines respect No care"): who the doctors look after,
  where the patient lies (lying, in bed, on the ground or anywhere), whether their care setting lets doctors act and whether they are
  raging, asked in one place by any of our mods. D'thorga Medical's treatments and bedside machines ask it from 0.41.0. Nothing changes
  in play by itself.
- **The vehicles' alerts share one shape** (the owner's card of 1 Dec 2026, "pure tidy"): broken glass, spent liners, cold starts, crews
  in danger, bay trips and spent fire suppression are built on one alert base in the Framework core, which any of our mods may use. Each
  keeps its own rules, such as the bay trips' home maps and twelve-line cap. Nothing changes in play.
- **One way to list a map's vehicles and a caravan's vehicles** (the owner's card, "pure tidy"): about 25 loops that each picked the vehicles
  out of a faction's pawns, and the caravan loops that each added what it tows and its towed cargo, now ask shared helpers. Each keeps its own
  side (the player's, or the vehicle's own) and its own filters. Nothing changes in play.
- **Smaller repeats in the vehicles' code are written once** (the owner's card, "pure tidy"): an aircraft's stop for fuel, a convoy's fill
  order and hold-up, an errand's "start now or call a driver", the vehicles' message shorthands (so the self-test's silence reaches them all),
  and the lists kept for one game only, which now share one reset in the Framework core. Nothing changes in play.

### Fixed

- **The game's own surgeons respect every registered reason an operation must wait** (the owner's card of 1 Dec 2026, "surgery
  bars"): any of our mods may register one, and both the game's surgeons and Triage now ask them all; before, the game's surgeons
  heard only D'thorga Medical's pressure chamber. Only the chamber registers one so far, so nothing changes in play yet.
- **A flying vehicle is never "at rest"** (the owner's card of 1 Dec 2026, from a sweep of repeated rules): hitching, recovery, the loading
  chute, servicing, the generator lead, sling loads, bulk holds, bay trips, bunks, camping and stretchers all wait until it lands, as visits
  already did. Every one of these refusals now asks one rule.
- **Prisoners are never picked to cook on the road**: road work, contracts, repairs, jump-starts and cooking now pick from the same people,
  colonists and slaves of yours (the owner's card), so a slave can also help with repairs and jump-starts.
- **A convoy resting for the night can use a garage**, as depots and repairs already allowed.
- **Hitching up a trailer or hooking a sling load stops when the vehicle moves off** (the owner's card, "jobs that don't recheck"): before,
  the colonist went on coupling while the tractor drove away; now the work stops and keeps its progress, as camping and trailer set-up
  already did. A helicopter may still hover over the load.
- **Taking food or a drink from a parked vehicle stops if the vehicle can no longer be used**: drafted, driving off, taking off, on fire or
  closed to the colony, checked each second as visits already were.
- **The vehicles' "send someone" buttons share one shape**: claiming, purging and filling a tank and jump-starting send the nearest
  colonist with working hands the same way, and tanks find their neighbours within hose reach by one rule. Nothing changes in play.
- **Answers kept a few seconds no longer outlive the game they came from** (the owner's card, "stale caches"): the medevac's answer, a
  convoy's radio reach and road channel, a stretcher patient's distance to a bed, and the vehicles colonists may visit are kept by one
  shared cache, emptied whenever a game starts or loads. Before, loading an earlier save could briefly reuse answers from the later
  timeline.
- **Tending on a stretcher follows the same doctor rule as everywhere else** (the owner's card, "core rule plus hands"): Doctor work switched
  on, awake, and working hands, which every doctor pick now asks; a colony mechanoid that doctors may tend there too.
- **A vehicle with a dry tank can run errands on its battery** (the owner's card of 1 Dec 2026, "battery errands"): a generator set with
  charge in its hybrid battery could be driven by hand on an empty tank but was refused every errand; errands now ask the battery first, as
  driving by hand does.
- **A galley cooks in a caravan, and the landing check judges world-map arrivals**: a quick lookup of a vehicle's systems found only vehicles
  on a map, so a galley never counted on the road and an aircraft's landing in thin air was never judged. Off-map callers (cooking, deck
  tents, countermeasure magazines, the landing check, armour and glass) now use one lookup that finds the vehicle anywhere.
- **The flight buttons ask the orders' own refusals** (the owner's card, "flight buttons"): each order's allowed flight states are named in one
  place, and the buttons no longer keep their own list. Land is now offered while an aircraft is still lifting off, as the order always
  allowed, and is greyed with its reason while a load hangs on the hook.
- **An aircraft in the air over a map that closes forgets its landing** (the owner's card, "flight reset"): every way out of the air now
  goes through one reset to the ground. Before, the closing map's path kept a landing spot, a rolling landing and its roll start, which a
  later flight could pick up.

### Save compatibility

- Safe to add to a save; the condition is saved with the colonist and goes by itself when nothing holds it.

## [0.398.1] - 2026-12-01 - Draft

Convoys keep their route through a bog or an ambush wait

### Fixed

- **A convoy freed from soft ground, or done waiting after turning back from an ambush, drives on by itself**: it used to lose its
  route when it stopped, so once freed it sat on the tile, still showing where it was going, until the player sent it again. The wait
  alone now holds it. Seen in the owner's save PG5, where the HEMTT convoy bogged twice on one tile on the way home.
- **A convoy sent on after a load no longer sinks again on the tile it stands on**: the first look after a load only notes its tile,
  so the ground is judged only on tiles it drives onto.

### Save compatibility

- Safe. A convoy that already lost its route in a save needs to be sent once more; after that it keeps it.

## [0.398.0] - 2026-12-01 - Draft

Whose hook and searchlight on the Chinook and Caracal

### Added

- **Two settings choose whose cargo hook and whose searchlight the Chinook and the Caracal carry** (the owner's answer of 1 December 2026: "a setting in the main menu for the player to decide. By default, we offer ours ONLY"): on the aircraft page, shown only with Transport Helicopters: Chinook & Caracal active, each Ours only (the default), Their author's only, or Both. Ours lifts vehicles; theirs carries cargo nets and a searchlight the co-pilot aims. Each takes effect at the next start.

### For modders

- **A loadout can go without a part its parent adds**: list the role in withoutRoles, and the part is taken out the save-safe way a military vehicle's civilian bays are, its place recorded so a saved vehicle keeps every other part's wear. Naming a role the loadout does not add is a config error.

### Save compatibility

- **Set down any cargo net a Chinook or Caracal is carrying before choosing Ours only** for the hook (the default): a net still hanging is lost.

## [0.397.0] - 2026-12-01 - Draft

Convoys run their engines at a halt, and trailers stay hitched coming into a map

### Added

- **A stopped convoy can run its engines on the world map**: the Run engines button idles every engine that starts, so air brakes pump up and hydraulics come up to pressure without going into the map (the owner's report of 1 Dec 2026). Fuel burns at idle; a convoy with somewhere to go sets off by itself once nothing holds it back, and the switch goes off as it moves.

### Fixed

- **A hitched trailer no longer comes off when its convoy goes into a map**: a convoy comes in at the map's edge, where the place in line behind its vehicle was off the map, so the trailer was set down unhitched. Now the vehicle is moved forward over clear ground until the trailer stands in line behind it, still hitched (the owner's report of 1 Dec 2026).

### Save compatibility

- A caravan saves whether it is running its engines; an older save loads with it off.

## [0.396.0] - 2026-12-01 - Draft

Remote driving says what is missing

### Fixed

- **A remote control kit with no power keeps its Drive from a station button**: before, the button vanished without a word while the kit's battery was flat, its load shed or its part shot away. Now it stays greyed out and says why, and the truck's inspect text says so too.

### Changed

- **A truck waiting for a station says which link is missing**: its inspect text adds why no station drives it (none can hear it, nobody at the console, the operator's hands are full, the channels are full, or jamming), the reason the lost-link letter gives, and drafting it is refused with that reason instead of the vague "not enough to operate".

### For modders

- **IRemoteControlSource.WhyNotWorking** lets a source say why the kit it carries does not work (null by default), and **Feeds.WhyNot** gives any powered fitting's reason, its part shot away included.

## [0.395.0] - 2026-11-30 - Draft

An upgrade that became a fitting is carried over

### Added

- **A vehicle keeps an upgrade that has become a fitting**: a fitting may name the upgrade nodes it replaces, and a vehicle saved
  with one of them done is given the fitting, free, at its next load, with a message saying so. One saved partway through such an
  upgrade has it called off, and what had been brought for it is set down beside the vehicle. First used for the remote control
  kit on D'thorga Vehicles' trucks (0.136.2).

### For modders

- **replacesUpgradeNodes on a fitting** lists the node keys it replaced; nothing changes while a tree still has a node by that key.

## [0.394.2] - 2026-11-30 - Draft

The chip detector lamp and the route kit have their own pictures

### Fixed

- **The chip detector's lamp has its own dashboard picture**: an oil drop with a magnet catching metal flakes, a white shape the
  Dashboard tints like the other lamps, on the engines' and rotor gearboxes' chip readings. **The route kit fitting no longer shows
  the tow hitch**, which said towing, not driving itself: it shows its roof bar of cameras and radar with the controller. Paid
  redraws picked by the owner on 30 Nov 2026. Not yet seen in game.

## [0.394.1] - 2026-11-30 - Draft

The fallout overlay toggle has its own icon

### Fixed

- **The fallout overlay toggle no longer shows the game's pollution overlay icon**: it has its own, brown ground with a drifting
  haze and a radiation trefoil, drawn on night 19 on the owner's graphics card and picked by the owner on 30 Nov 2026. Not yet seen
  in game.

## [0.394.0] - 2026-11-30 - Draft

Toggles and figure tiles

### Added

- **Two more shared pieces for our tabs and windows** (for the Radio Framework 0.98.0's link window): a set of toggles, one lit for the
  choice shown, and a figure in a small tile with its label above it. Nothing a player sees changes by itself.

## [0.393.1] - 2026-11-30 - Draft

Distances between layers of the world

### Fixed

- **Distances are measured only between places on the same layer of the world**: the game measures two tiles on the first one's
  layer, so a home in orbit and a settlement on the ground gave an error each time (or a wrong distance the other way round). A
  shared measure now counts a place on another layer as never near, and the Radio Framework 0.97.1 uses it everywhere.

## [0.393.0] - 2026-11-30 - Draft

Pieces for lists in tabs

### Added

- **Shared pieces for lists in our tabs** (for the Radio Framework 0.93.0's new Log tab): a section bar with an icon and a count,
  pills and tags, a coloured edge for a row's kind, a segmented signal meter, a thin progress bar and a framed plaque. Nothing a
  player sees changes by itself.

## [0.392.0] - 2026-11-30 - Draft

HF bays on vehicles

### Added

- **An HF radio bay and an HF antenna mount on every powered vehicle** (the owner's cards of 30 November 2026;
  [HF in vehicles](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/radio-vehicle-hf.md)): land vehicles, boats and aircraft, for the Radio Framework 0.90.0's HF sets and antennas. An aircraft's
  mount is an HF aerial mount, for a wire rather than a whip. Without the Radio Framework the bays stand empty. Row 871.

### Save compatibility

- Safe for saves: the new parts are appended after every other part, so a saved vehicle keeps its parts where they were and gains
  the two whole. Not on trailers or submarines.

## [0.391.0] - 2026-11-30 - Draft

A convoy can be in touch by digital

### Changed

- **A convoy's reach home can say it is by digital only** (for modders: ConvoyReach's Digital), for D'thorga Radio Framework 0.89.0's
  weak-signal digital: in touch, with no speech and no advice. Nothing else changes.

## [0.390.0] - 2026-11-30 - Draft

Fallout lies where the wind takes it

### Changed

- **Fallout lies on the ground, round the blast and downwind** (the owner's go-ahead of 30 November 2026, slice 1 of
  [fallout in the ground](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/ground-fallout.md)): heavy
  round ground zero, a plume drifting on the wind with hot and cool patches, little upwind, and each person dosed by the cell they
  stand on. A message names the drift. It fades by the 7:10 rule until negligible instead of stopping on a set day (the owner's card).

### Added

- **A fallout overlay among the game's own map overlays**, bottom right, on a map with fallout: each cell coloured by its rate in the
  open, with the reading under the cursor. With Dubs Rimatomics it shows once its radiation detectors are researched (the owner's
  card); its own icon is still to be drawn, so it borrows the game's pollution one.

### Save compatibility

- Fallout already lying on a map stays as it was saved, evenly over the map until its own end day.

### For modders

- PhobosRadiationBurst gains falloutPattern, and falloutDays now times only Rimatomics' sky; FalloutFields gains Lay at a cell,
  DriftIn and RateOn, and the old Lay with days is obsolete until the next major version. Dosimeter holds the Geiger research check.

## [0.389.0] - 2026-11-30 - Draft

A standby battery for buildings

### Added

- **A standby battery a building can be fitted with** (for modders: CompPhobosStandbyBattery, and PhobosBatteryChemistryDef for
  lead-acid and lithium; the owner's cards of 30 November 2026). The vehicles' house battery model, now shared: charge, the charger's
  taper, self-discharge, cut-off, lithium's cold charging, lead-acid wear and freezing, and an optional solar panel. A test holds its
  figures to the vehicles' own, so the two never drift. First used by D'thorga Radio Framework's stations; nothing changes for
  vehicles.

## [0.388.0] - 2026-11-30 - Draft

Air defence sees every aircraft, and a held raid can be thinned

### Added

- **A held raid's size can change while it waits** (for the Radio Framework's missile batteries, radar slice 4): the raid and the
  record that keeps it from being held twice change together, and a raid called off drops its record.
  and 848.

### Changed

- **Air defence is told of every hostile aircraft in the air over a map**, on our own flight or another flight mod's (the Harrier's,
  the Hind's). Before, only aircraft on our own flight were named, so InterRim Ballistic Missile's CIWS never saw the others.

## [0.387.1] - 2026-11-30 - Draft

The loading report runs again

### Fixed

- **The dev action "why is nobody loading this vehicle?" no longer fails before it prints**: it walked the map's live list of colonists while asking Vehicle Framework about each one, and that list changed under it, so it stopped with "Collection was modified" and said nothing. It now works from a copy.

## [0.387.0] - 2026-11-29 - Draft

A loop vehicle called up for a load, and the road channel's warning

### Added

- **A loop vehicle can be called up for a load** (with the Radio Framework's life on the air, RN18): a vehicle running a loop with a
  loading grab takes a call-up, one extra pick-up stop at a caller's place. Once done at the stop it is at, it drives there, lifts what
  its Gather what takes, and goes back to its loop where it left off. Its inspect line says who called it. Saved with the loop.
- **Other travellers warn a convoy of an ambush** (with the Radio Framework's road channel, RN27): when home is not in radio reach,
  another faction's caravan or town heard on the road channel counts as a warning for the ambush choice, which names them. Without the
  Radio Framework nothing changes.
- **For modders**: the convoy reach seam (IConvoyReachSource) gains RoadChannel, with a default answer of none, so an existing source
  still builds.

### Save compatibility

- Safe in a save in play: a call-up is saved with its vehicle's loop; older saves have none.

## [0.386.2] - 2026-11-29 - Draft

The tent beds have their own picture

### Fixed

- **The beds inside a deck tent showed the swag's picture**: both tent beds, the plain and the roomy, show a camp bed of their own now,
  a mattress on a low frame with a pillow, a rust-orange sleeping bag folded back and a lantern by the pillow, drawn at 2 x 2 as the
  cabin's litter is. Bought after the docs audit (G3) and picked by the owner on 29 Nov 2026. Not yet seen in game.

## [0.386.1] - 2026-11-29 - Draft

The canvas wall is drawn as canvas

### Fixed

- **The field tent's canvas wall was the game's smooth stone wall, tinted**: it is drawn as canvas now, by script, as the owner chose on
  17 Nov 2026: a canvas top with sewn seams, the hanging canvas with its folds on an open south side, and poles at its ends, corners and
  junctions, joining as the game's own walls do. Its menu icon is a short run of it. Not yet seen in game.

## [0.386.0] - 2026-11-29 - Draft

An aircraft's radar sees through jamming close in

### Changed

- **An aircraft's radar helps its aim through jamming at close targets** (the owner's cards of 28 and 29 November 2026, radar slice 3;
  [radar and air defence](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/radar-and-air-defence.md), RD5).
  Inside a hostile jam field an aircraft's radar used to be blind whatever the range. Now it still helps against a target within its
  burn-through range: as far as the field is wide at its edge, less the nearer it is to the jammer, by the square root, as the physics
  goes. Against a farther target it is jammed, as before. Outside a field, and for the warning receiver, nothing changes.

### Compatibility and limits

- A new shared rule in the core, BurnThroughRule, which the Radio Framework's radar stations use too.

## [0.385.3] - 2026-11-29 - Draft

The systems schematic's open pipes say where they go

### Fixed

- **The systems schematic's pipes no longer run to nowhere** (the owner's screenshot of the A-10, 29 November 2026): a pipe out to
  the open air ends in an arrow with its name beside it (exhaust, overboard, chimney, lamps); a jet's exhaust now leaves out of the
  back, a helicopter's out of the top; and a turning shaft joins each generator and alternator to what turns it (an aircraft's
  engine, a tank's turbine, a truck's belt). The engine's names on the cutaway sit on a dark backing, so they read over the picture,
  and a jet's first tile is called the compressor.
- For modders: a schematic pipe out to the open air can name where it goes (outLabel).

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.385.2] - 2026-11-29 - Draft

The landing lights and crew fire suppression icons

### Fixed

- **Landing lights and crew fire suppression had borrowed another's picture**: the landing lights showed the headlights', and crew
  fire suppression showed the suppressant bottle, the same as the engine's system and the refill. Each has its own now, bought after
  night 18's local tries were answered "paid solution" and picked by the owner on the Picks page. Not yet seen in game.

## [0.385.1] - 2026-11-28 - Draft

Five icons drawn for what borrowed another's

### Fixed

- **Five buttons and fittings had borrowed another's picture**: Raise the mast (the survey dish's), the searchlight (the work
  lamps'), the galley (the meal halt's), engine fire suppression (the suppressant bottle's, so the fitting and its refill looked the
  same) and the tankers' and bowsers' electric pump (the deep-cycle battery's, in D'thorga Vehicles' trees). Each has its own now,
  drawn on night 18 on the owner's graphics card and picked by the owner on 28 Nov 2026. Not yet seen in game.

## [0.385.0] - 2026-11-28 - Draft

A jamming jet's choice of radar, radios or both

### Added

- **A jamming jet chooses what its pods jam: radar, radios or both** (the owner's card of 28 November 2026, [electronic warfare](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/electronic-warfare.md),
  EW4). Radios turn the pods to the radio bands and stop their radar effects; both shares them half and half, unless a separate radio
  jammer is fitted, which then takes the radios. Without D'thorga Radio Framework every jet jams radar, as before. The first user is the
  EA-6B Prowler, through D'thorga Patches.

### For modders

- **A jam field may name the frequencies its radio watts cover**, and a fitting granting CommsJammer is a separate radio jammer.

## [0.384.0] - 2026-11-28 - Draft

An aircraft's radar size

### Added

- **Every aircraft has a radar size in square metres**, for D'thorga Radio Framework's radars (0.74.0;
  [radar and air defence](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/radar-and-air-defence.md), RD2).
  A loadout's air track may give its own; otherwise it is worked out from the size The Dead Man's Switch's air defence already reads,
  which multiplies the range a radar sees it at: a C-17 comes out at about 250 square metres, a Hind about 16, a Harrier about 4. Those
  are inferred from authored figures, not measured ones. Nothing changes in play without the Radio Framework's radars.

### Save compatibility

- Safe to update: nothing new is saved.

### Compatibility and limits

- AirTrackSpec has radarSquareMetres (0 works it out from size) and RadarSquareMetres, the figure to read.

## [0.383.1] - 2026-11-28 - Draft

A flat battery warns only as it runs down

### Fixed

- **A battery's "may soon be too weak to start" warning comes only on the way down**: a flat battery warmed back up by the day used to
  give the warning again as it climbed out of "too weak", then refuse again at night, twice a day on the owner's flat Abrams. Now the
  warning comes as the battery runs down into it, and is quiet as it recovers. Turbines and piston engines alike.
- For modders: a stage effect can be given only on the way down with the new condition When_Falling.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.383.0] - 2026-11-28 - Draft

One hold per raid

### Fixed

- **A raid is held back for a warning once, never again by another mod** (the owner's card of 28 Nov 2026, "one hold per raid";
  [radar and air defence](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/radar-and-air-defence.md),
  row RD7). Three mods can each hold a raid back to warn of it: the Radio Framework's allied warning, Dubs Rimatomics' radar with its ATOM upgrade, and Fortified Features Framework's radars,
  which take falling drop pods out of the sky for a while. Read in their code while writing that record: Rimatomics lets a held raid go
  as if the storyteller had just sent it, so the radio held it again; and when Rimatomics held a raid the radio had queued, the game
  tried it again a few minutes later, past Rimatomics, so **the same raid could arrive again and again** while an ally was in radio
  reach and an ATOM radar ran. Now the first hold counts: while a held raid is let go, the radio stands down, Rimatomics' ATOM check is
  skipped and Fortified's radars catch none of its pods.

### For modders

- **One service for raid holds**, RaidHolds (namespace Phobos.Framework.Incidents): a mod that holds a raid back for a warning calls
  its MarkHeld as it queues the raid, and checks its Releasing before holding one. Rimatomics and Fortified Features Framework are
  reached by name, each only while active.

### Save compatibility

- Safe to update. The raids held in the last day are saved (GameComponent_PhobosRaidHolds, a few entries at most).

## [0.382.0] - 2026-11-28 - Draft

The systems schematic finished: every engine's own heat, and pages for more kinds of vehicle

### Added

- **Each engine's tab on the aircraft schematic shows that engine's own heat**: engines sharing the work each run at the heat their
  own hot section needs, so a worn engine reads hotter than its sound twin, and an engine that has stopped reads cold while the
  others run. With all of them stopped, each cools as the whole does. Limits and wear still go by the whole engine set, as before.
- **A jet's schematic draws its own engine, a turbofan in section**: a fan feeding a cold bypass duct round the hot core, the
  bypass turning air-blue while the engine runs and the core coloured by its heat as the turboshaft's is. Helicopters, the
  tiltrotor and turboprops keep the turboshaft.
- For modders: the aircraft pages share an abstract parent, PhobosVehicleSchematicTurbineAircraftBase, and the turboshaft page
  (PhobosVehicleSchematic_TurbineAircraft) now serves turboshafts only, beside the new PhobosVehicleSchematic_TurbofanAircraft.
- **Boats have a systems schematic**: the engine's cutaway as a land vehicle's, its coolant cooled by sea water drawn in at the sea
  inlet, through the heat exchanger and overboard, and the engine turning the propeller through its gearbox. The legend now names
  only what the page carries.
- For modders: the piston pages share an abstract parent, PhobosVehicleSchematicPistonBase, whose coolant pipes name a "cooler"
  node each page gives (the land page's radiator, the boat's heat exchanger). Pipes and tanks can carry water, steam and a turning
  shaft (Water, Steam, Drive).
- **Electric vehicles have a systems schematic**: the traction battery feeding the drive motor, which turns the wheels; the
  converter keeping the 12-volt battery charged; the liquid loops that warm and cool the battery and cool the motor; and power in at
  the charging socket while the battery charges, switched on or not.
- For modders: a schematic pipe can flow by a condition of its own instead of the engine's running (when, judged in the system of
  the node it leaves).
- **Steam locomotives have a systems schematic, with the boiler in section**: the water stands in the boiler where the gauge glass
  reads, with steam above it, so a falling glass shows the water leaving the firebox's crown sheet; the fire burns and its smoke runs
  up the chimney while it is lit, and steam reaches the cylinders, the wheels and the turbo-generator once it is raised. The
  injector feeds the boiler from the feed water.
- For modders: a cutaway layer can be tinted by a level (tint Level: its medium below its position on the node's level, its own
  colour above), and pipes and layers can carry fire (Fire).
- For modders: the vehicle bindings report written at start-up now names the systems schematic page each design gets (empty for
  none), and the vehicle standard has a line for it, VS16: every powered land vehicle, aircraft and boat should have a page.
- **A tank with a gas turbine has a systems schematic**: the M1A2 Abrams's turbine in section, coloured by its heat as an
  aircraft's is, breathing through its big air filters, its compressed air warmed by the exhaust in the recuperator before the
  burners, and turning the tracks through its gearbox.
### Save compatibility

- Safe for saves: nothing new is saved.

## [0.381.1] - 2026-11-28 - Draft

One faulty mod never empties a person's buttons

### Fixed

- **One faulty mod never empties a person's buttons or inspect pane**: a button, inspect line or care choice another mod registers
  with the framework is now run on its own, so one that fails is logged once, naming it and its mod, and the rest still show.
  Before, one error hid every button on that person, drafting included, and repeated in the log every frame.
- **Buttons reach every kind of pawn**, not only humanlike races: a mod that makes an animal or a machine a colonist (sapient
  animals) now gets the framework's buttons on them too, the radio's carried hand-held among them. The comp does nothing for a
  pawn with no button, and the load line now reads "patient comp on N pawn races".

### Save compatibility

- Safe for saves: a pawn with no care choice set now saves nothing for it, rather than two empty lists, and older saves load
  as before.

## [0.381.0] - 2026-11-28 - Draft

Buttons for what a person carries

### Added

- **Other D'thorga mods can give a person's command bar a button, and see what they wear or carry** (for D'thorga Radio Framework
  0.67.0, whose hand-helds now work from a Combat Extended loadout). The game shows buttons only for worn clothes, never for the
  inventory; the comp the framework already puts on every humanlike race now draws such buttons too, so no mod needs a comp of its
  own on every person or a patch on the game's buttons.
- For modders: PawnCommands.Register adds a provider of buttons for a selected pawn; PawnGear.CompsOn lists a comp's kind on what a
  pawn wears, then carries, and PawnGear.CarrierOf names who carries a thing in their inventory.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.380.0] - 2026-11-28 - Draft

The game's own figures, for performance tools

### Added

- **The game publishes its ticks, frames, worst frame, speed and colony size for performance tools** (the owner's "implement all of
  these", 28 November 2026): ticks per second and frames per second can now be measured from outside the game, beside its memory
  and garbage collection figures. phobos-modkit's rimworld-perf reads them while it records. It costs a timestamp and a few numbers
  each frame, and nothing else unless a tool is listening. No setting: there is nothing to see in play.
- For modders: the figures are a .NET meter named DThorga.RimWorld (rimworld.ticks, rimworld.frames, rimworld.frame.worst,
  rimworld.speed, rimworld.pawns and rimworld.maps), which Microsoft's dotnet-counters reads with its counters option.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.379.0] - 2026-11-28 - Draft

Talk between people apart, shared with the radio

### Changed

- **The chat aboard a vehicle now goes through a shared helper**, which D'thorga Radio Framework 0.63.0 also uses for colonists talking on
  the radio by themselves. Riders still get the game's own chit-chat memories and the social log line, exactly as before.
- For modders: Phobos.Framework.Mood.TalkApart.Interact gives two people an interaction's memories and its social log line when the game's
  own chat cannot reach them (apart on a map, aboard a vehicle, by radio).

## [0.378.0] - 2026-11-28 - Draft

The systems schematic, easier to find, with orders and a turbine cutaway

### Added

- **The systems schematic is easier to find** (the owner's card of 28 November 2026: it "should be much more prominent"): a
  **Systems schematic** button on the command bar whenever one of your vehicles with a page is selected, and a **Schematic** tab beside
  the Dashboard with a live copy of the page and an **Open large** button. **A lit warning lamp on the Dashboard now opens the
  schematic** with that part outlined, where the page shows it; any other lamp opens the Systems tab as before.
- **Right-click a part on the schematic for orders**: open the Systems tab at it, ask for a service (naming the one that is due),
  field repairs, a jump-start from the battery or starter, fittings, and a diagnosis, each the work its command button already
  orders. One that cannot be given now is greyed out with the reason.
- **The aircraft schematic draws its engine as a turbine in section, with its heat along the gas path**: the compressor, the hot
  section and the turbine are each a slice of one section, and the gas runs from cold blue at the intake through amber to orange
  at the burners, cooling toward the exhaust, red at the engine's top limit; it fades as the engine cools after a stop. The fuel
  nozzle and the bearings show their flow.
- For modders: a cutaway layer can be tinted by the gas's heat at its place along the path (tint Heat, with its position), and
  scripts/art/cutaway_shapes.py holds the drawing both cutaways share.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.377.0] - 2026-11-28 - Draft

Power from a generator set's exhaust

### Added

- **A generator set can make power from its exhaust that burns no fuel**: an upgrade that adds to the new Phobos_RecoveredWatts stat
  (power from the exhaust) gives the set that much more output, and its fuel follows its output less those watts. D'thorga Vehicles'
  Busbar has the first such upgrade, an exhaust turbo-generator.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.376.0] - 2026-11-28 - Draft

The turbo-generator, and the audit's first findings

### Added

- **A steam locomotive can carry a turbo-generator**: a small steam turbine on the boiler lights the lamps and runs a fridge or an outlet,
  only while the locomotive is in steam. There is no battery, so everything electric is dark with the fire out, and nothing electric can
  ever stop the engine (the owner's answer of 28 November 2026).
- For modders: a system parameter generatorOnly makes a vehicle's loads run only while the engine turns a working generator, for electrics
  with no battery.

### Fixed

- **A tank with a gas turbine no longer shows a turbocharger**: the M1A2s carried a turbocharger system with no turbocharger, as every
  oiled engine brought one; a design with no piston engine now has none.
- **A load that draws no current needs no power**: a steam locomotive's firebox keeps the cab warm even with its turbo-generator ruined.

### Save compatibility

- Safe for saves: a saved tank's leftover turbocharger reading is simply not read.

## [0.375.0] - 2026-11-28 - Draft

The Busbar's missing fittings, and a clearer fittings window

### Added

- **Electric land vehicles take a truck's fittings**: work lamps, a winch, the remote control and route kits, a fridge, a crew water tank,
  a stereo, a cab light, a solar panel, an outlet, a roof tent and an awning, with the lamps' and winch's power draws. No auxiliary tank or
  house battery: there is no fuel, and the traction battery already is one (the owner's card of 28 November 2026).
- For modders: a fitting's alsoLoadouts names loadouts, by defName, that may take it whatever its kinds list says; a loadout of a mod that
  is not loaded is simply never matched.

### Changed

- **Litter kits go on aircraft and on vehicles built as ambulances**: the Humvee, the MaxxPro, the M113, the Land Cruiser J70 and the
  Wiesel, not every truck's cab (the owner's report of 28 November 2026, on the Busbar). A kit already fitted stays on.
- **The fittings window shows a tune waiting for its work**: its button carries the amber bar a waiting fitting has, where before only a
  small line under the row said so (the owner's report that a power tune "queued nothing").
- **A turbocharger the engine has as built is shown lit and marked Built in**, not greyed out with the reason hidden in its details.

### Save compatibility

- Safe for saves: new parts are added after each vehicle's existing ones, so a saved vehicle keeps every part's wear where it was.

## [0.374.0] - 2026-11-28 - Draft

The schematic's three parts, finished

### Added

- **A mechanic rinses a nearly blocked fuel filter in the field**: once a filter is nine tenths clogged, a mechanic drains and rinses
  it, with no supplies, which brings it back to half. The engine service still changes it outright, as before. Land vehicles and
  aircraft alike, with the "Fuel filters clog" setting on.
- **A diagnosis names each engine or gearbox with its chip light lit, and the likely cause**: a hot section past its life, low oil
  pressure, a service long overdue, a gearbox worked hard, or wear with nothing else standing out. It is the mechanic's best guess
  from the part as it stands.
- **The systems schematic draws a land vehicle's engine as a cutaway** (the owner's card of 28 November 2026): one cylinder in
  section, its block in the engine's colour, and its water jacket, oil, intake air, exhaust and fuel coloured while they flow, grey
  when not. Its pipes now meet the picture where its ports are.
- For modders: a schematic node can carry layers, white pictures each tinted by a node's tone, by a flow, or in a fixed colour,
  with an outline drawn over them; scripts/art/draw_diesel_cutaway.py draws the diesel's from one list of shapes.
- For modders: a service's restore may be marked onlyLowers, so a partial fix never makes a figure worse.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.373.0] - 2026-11-28 - Draft

The systems schematic for aircraft

### Added

- **The systems schematic draws turbine aircraft** (the owner's card of 28 November 2026): helicopters, jets and turboprops, from one
  engine to four. The engine is a row of compressor, hot section and turbine, fed by the fuel tanks, filter and pump, the oil sump and
  pump, and the air intake, with the starter, battery and generator, and the gearbox where the aircraft has a rotor drive. **A tab
  for each engine** shows that engine's own fuel pump, oil, chip detector and hot section. The inlet barrier shows where it is fitted,
  the intake separator where the aircraft has one.
- For modders: a schematic page's node can follow the chosen engine (perEngine) and be shown only while a condition holds (shownWhen,
  judged in its system), and a new condition, When_IntakeSeparator, holds while the aircraft has a separator.

### Save compatibility

- Safe for saves: nothing new is saved.

## [0.372.1] - 2026-11-28 - Draft

Turbines held at their limit, and aircraft electrics on 24 volts

### Fixed

- **An aircraft's engines no longer run past every limit on an ordinary take-off**: outside a hover, the engine's control now holds
  a turbine just inside its top rating, and the aircraft gets a little less power than it asked for. Before, a C-27J with any wear,
  or on a day warmer than 15 °C, went over every limit at each take-off, with a warning and damage to its engines; any turbine
  aircraft did on a hot enough day, and so did the engine left running with the other out. The Dashboard's turbine gauge reads
  amber while an engine is held, and says it gives less than asked. A hover beyond the engines is still the hover limit setting's,
  and its "warn only" hold now sits just inside the limit too. Found by the systems schematic's mock-up (F6).
- **Aircraft run on an aircraft's electrics, 24 volts (28 while charging)**: a 40 Ah battery and 300 A from their generators, where
  every aircraft had a car's 12 V, 45 Ah battery and 65 A alternator, so the avionics drew twice the power they were written for and
  a well-equipped transport could ask more than its generator gave. The landing lights now draw their real 43 A and the searchlight
  60 A; the rescue hoist, the work lamps and the cabin's heater, climate control, air conditioner and night heater are halved for
  the higher voltage, as fittings written for 12 V already were. A turbine start takes more from the battery: 1.5 Ah, from 0.25.
  Found by the systems schematic's mock-up (F7).

### Save compatibility

- Safe for saves: an aircraft's battery keeps its share of charge in the larger battery. Nothing new is saved.

## [0.372.0] - 2026-11-28 - Draft

The paste tap feeds colonists, and the owner's second round of cards (28 November 2026)

### Fixed

- **Colonists, prisoners and patients take paste meals from the Billy's paste tap**: the game's own food search had never offered
  it, as it counts only the game's own dispenser. Needs Vanilla Nutrient Paste Expanded for the Billy's paste kitchen, as before.

### Changed

- **A vehicle remembers one by one which of its loadout's fittings for older saves it has had**, as it does its factory fittings, so a
  fitting added to that list later reaches every vehicle already made, once. Vehicles in existing saves are not given again what they
  had.
- For modders: any building of the paste tap's class, with a power comp and an interaction cell, is offered to the game's food search
  and serves meals from its reservoir. An engineArms list whose length does not match the loadout's engine roles is a config error
  naming the loadout, and a design on which an engine role finds no part is named in the log.

### Save compatibility

- Safe for saves: each vehicle now saves which fittings for older saves it has had; a vehicle in an existing save counts the ones listed
  today as had.

## [0.371.1] - 2026-11-28 - Draft

### Fixed

- **The air-defence tie-in builds against DMS Expedition's update of 28 November 2026**: that update took the air-defence code out of
  DMS Expedition and left it only in Fortified Features Framework, which DMS Expedition requires, so the tie-in now uses it from
  there. Aircraft in flight are still tracks DMS's air defence can see and shoot at, with the same warnings and launch prompt.

## [0.371.0] - 2026-11-28 - Draft

What writing the modders' guides found, decided by the owner's cards of 28 November 2026

### Fixed

- **A looping vehicle sound tied to a condition stops when the condition ends**, and starts again when it returns; before, it could
  play on until its stage ended. No shipped sound used this.
- **The shower trailer's water heater draws power only while it heats**, not the whole time it is set out.
- **The cab stereo and reading light are among the first loads switched off** when the charging fails, with the air conditioner;
  before, they kept draining a failing battery while the heater was cut.
- **An articulated vehicle whose front half has no hitch says in the log why its rear half was not made**, and makes it on a later
  load once the hitch is back.

### Changed

- **The route kit, the uncrewed-flight kit and the mech link check their power by the same rule** as the rescue hoist, the recovery
  winch and cabin oxygen. They work as before.
- **For modders: silent XML mistakes are now config errors naming the Def**: a setting name that is no setting, an unknown engine feed
  reading, a delivery contract by category alone with no worth per unit, and a second default part grade or tune on one axis.
- **For modders: a reservoir works on any building**: standing on its own it lays its load's pipe beneath it and fills from a line
  with storage, it tops up its building's own fuel when that burns the load's item, and the upgrade picture works on any set-out
  piece. Its building must tick rarely, now a config error otherwise.
- For modders: Feeds.Works says whether a powered fitting works now; the kits' load-name constants are kept but marked obsolete.
  When_Granted is the same test as When_FittingGrants, kept so older XML loads. Setting conditions also take showOnly and
  compressorFouling. The figures-only setting stopping garage carbon monoxide is recorded as deliberate.

### Save compatibility

- Safe for saves. A reservoir standing on its own now saves the pipe laid beneath it; older saves load as before.

## [0.370.0] - 2026-11-28 - Draft

Apparel that stacks

### Added

- **Putting on apparel from a stack takes one** (the owner's report of 28 November 2026: hand-held radios one to a stack backed the factory up). The game hands a colonist the whole stack, so ten stacked radios would be worn as one; now the colonist takes one and the rest stays where it was, on the shelf, in the hopper or in the container. It works for any mod's apparel that stacks.

### Save compatibility

- Safe: nothing is saved.

## [0.369.0] - 2026-11-28 - Draft

Vehicle classes

### Added

- **Every vehicle has a class, shown on its Systems tab** (the owner's cards of 28 November 2026): military (armed as built, or built to
  military standards), armed by upgrade (civilian by design, but a gun can be mounted through its upgrades), civilian or mechanical. Rest
  the mouse on it to see what it means.
- **Armed by upgrade is a class of its own**: the L-ATV, the MaxxPro, the Humvee and our service trucks with gun kits. For now it is
  treated as civilian everywhere: these keep their civilian fittings and EMP rating, and get no factory radio. Recorded for future use.

### Changed

- **One test of whether a vehicle is armed**, where the EMP rating, the factory radios and the civilian bays each had their own copy. Who
  counts as military is unchanged: the HEMTT, the tanks, the APCs and IFVs and VVE's armoured vehicles do; the L-ATV, the MaxxPro and
  the Humvee never did. The guide and 0.368.0's entry no longer say the Humvee does.

### Save compatibility

- Safe: the class is worked out from each design at start-up and never saved.

## [0.368.1] - 2026-11-28 - Draft

The fuel heater and the solar panel in the fittings window

### Fixed

- **The fuel heater and the vehicle solar panel are offered in the fittings window** (the owner, 28 November 2026: neither was there). A
  fitting was offered only if it changed a figure the window counted, and an electrical load or solar watts did not count, so neither
  had ever been offered since it was added (0.334.0 and 0.344.0). They now count on any vehicle with electrics, and a bigger fuel tank on
  any vehicle that carries fuel.
- can now be tried.

## [0.368.0] - 2026-11-28 - Draft

Military vehicles without civilian bays

### Changed

- **Military vehicles have no stereo slot, sleeper berth, roof mount or side rail** (the vehicle standard's batch 5; the owner's cards of
  28 November 2026): a tank, an APC or the HEMTT is no camper. Military means what the factory radios already use: armed by design,
  or rated military. A truck armed only by an upgrade kit keeps them, and every vehicle keeps its solar mount and fridge bay.
- **Fittings on those bays come off into the cargo**: a stereo, cab bunk, roof tent or awning fitted there in an older save comes off the
  first time the game loads, its kit in the vehicle's cargo, with a message.
- **The schema check no longer warns of a turbine's radiator and drive belt** (for modders: a system may name optionalRoles, roles a
  vehicle may rightly lack, and notOnMilitary takes a part out of a military design). Nothing in play changes there.

### Save compatibility

- Safe for saves: each vehicle now remembers the part layout it was saved with, and one saved before this version drops the taken-out
  bays at its first load, so every other part keeps the wear it had. The log says so for each vehicle.

## [0.367.0] - 2026-11-28 - Draft

Boats' marine radio

### Changed

- **New boats leave the factory with the marine radio** (the owner's answer of 28 November 2026; with the Radio Framework 0.57.0): on
  the real marine band, in place of the dual-band set that stood in for it. A boat that already has the dual-band set keeps it.

## [0.366.0] - 2026-11-28 - Draft

Lights, searchlights, night landings and galleys

### Added

- **Every aircraft leaves the factory with landing lights** (the vehicle standard's batch 4; the owner's cards of 28 November 2026): at
  night, while the engines run, they light the ground ahead of the nose, switched on by default. They sit on a part of their own, so a hit
  can put them out until they are fitted again.
- **Every aircraft and boat has a lamp bracket**, so the work lamps a truck can carry light a parked aircraft or a boat's deck at night.
  Never on a submarine.
- **A searchlight for helicopters** (and the Osprey and the C-27J, on a new searchlight turret): switched on at night, a pool of light just
  ahead of the nose follows the aircraft as it flies over the map, hovers or taxis. People work in it as by day, and under Combat Extended
  your shooters can see who stands in it. It draws 18 amperes.
- **A galley**, a fitting that cooks for a caravan as the Billy field kitchen does, on the vehicle's own fuel, and at sea on a boat. D'thorga
  Vehicles fits it from the factory to the C-17, the C-27J and the Trawler. A field kitchen in the caravan still cooks first.
- **A part to add may be added last** (for modders: last on a loadout's part, and onlyWithRole to add it only where another role is bound),
  after every part code appends, so a saved vehicle keeps its parts where they were.

### Changed

- **Landing in the dark with no landing lights and nothing lighting the ground may come down hard**, under the Rough landings setting (on):
  the same chance as landing blind, and an autopilot does not lessen it. The setting's description says so.
- **The Vanilla Vehicles Expanded Frog, Toad and Goliath are excused from each engine's own fuel and oil** (the owner's card): fictional
  chemfuel thrusters have no oil sump, and chemfuel is not jet fuel. The vehicle standard's audit no longer lists them.

### Save compatibility

- Safe to add to a running colony: every new part is added after all the others, and the landing lights are fitted once at the first load.
- Found while building it: the radio bays of 0.356.0 and 0.359.0 were added ahead of some parts code adds after them, so the first load
  after those versions moved some parts' saved wear onto the bays, once. It has happened already in any save loaded since, so it is left as
  it is; nothing was lost.

## [0.365.1] - 2026-11-28 - Draft

Music that never stops the log

### Fixed

- **Music that never stops the log**: in a long fight the game had played all six of its battle songs recently, and the only battle
  song left, The Dead Man's Switch - AncientCorps' boss theme, weighs nothing because it plays on cue. The game drew nothing and threw
  an error every frame until the danger passed, about 4,500 in six minutes, which filled the log to its cap. Now it forgets its recent
  songs first, as it does when it finds none, and plays a song rather than nothing.

## [0.365.0] - 2026-11-28 - Draft

The fuel filter, the chip detector and the intake separator

### Added

- **A fuel filter that clogs** (the owner's answers of 28 November 2026): every fuelled vehicle's filter fills as it burns fuel, five times
  faster on stale fuel from an old depot, which is now dirty fuel. A lamp lights at half; clogged, the engine gives three quarters of its
  power and calls for an engine service, which changes the filter. New settings: **Fuel filters clog** (on) and **Blocked fuel filters
  stop engines** (off), which lets a blocked filter stop the engine.
- **Chip detectors** (the owner's answers of 28 November 2026): every engine, and each helicopter's rotor gearbox, sheds metal into
  its oil as it wears inside (low oil pressure, overheating, over-torque, running past its service or with a worn hot section). A
  **chip light** names the part before the wear breaks it; it harms nothing, and the engine service's oil change clears it until the
  wear brings it back.
- **An intake separator for turboprops and helicopters** (the owner's answers of 28 November 2026): a Dashboard switch, automatic by
  default (on over rough ground), held on or held off. On, it keeps out half the landing dust, grit and rough-ground compressor dirt
  for about 3% more asked of the engines. A fitted **inlet barrier filter** now clogs on rough ground instead, its power cost rising to
  twice until a compressor wash cleans it. New setting: **Intake separators** (on).

## [0.364.0] - 2026-11-28 - Draft

Fallout that doses, and people held off a map

### Added

- **Fallout that doses by its age and your cover**: a blast can lay fallout on a map that gives everyone there a dose every quarter
  hour, falling by the 7:10 rule, cut to half in a frame house, a tenth behind stone and almost nothing deep in rock; people who arrive
  later take it too. Dubs Rimatomics' fallout gave about 3 Gy a day in the open and nothing under any roof; its sky and plants stay.
  The Mini-Nuke and the nuclear boiler now lay it. Needs D'thorga Medical's radiation model.
- **People held off a map come out before a blast**: Custom Base Framework keeps much of a base's garrison off the map in its
  reserve, and 40 of them sat out a nuclear strike unhurt. Before a strike, or a radiation burst reaching across half the map, every
  mod listed as such a holder is asked to put its people back, and any other mod found holding people is named in the log so it can be
  listed.

## [0.363.0] - 2026-11-28 - Draft

The systems schematic

### Added

- **The systems schematic** (the owner's answers of 28 November 2026): a new Dashboard button opens a window that draws a land vehicle's
  engine systems as a flow sheet: radiator, pumps, engine, sump, turbocharger, filters, fuel tank, battery and starter, joined by pipes
  in the colour of what they carry, grey when nothing flows. Each part is green, amber or red by its reading and health; resting on one
  reads it and lights it on the vehicle, and a click opens the Systems tab there. For land vehicles with a piston engine, in Operator
  and Engineer display modes; other kinds follow. Other modders add pages in XML.
- **Flow marks on the systems schematic** (Vehicle Systems' settings, Display page; off): small marks drift along the pipes that carry
  something. Looks only.

## [0.362.0] - 2026-11-28 - Draft

The setup wizard

### Added

- **The setup wizard** (the owner's cards of 28 November 2026): on the main menu, the first time the game starts with D'thorga mods,
  a window introduces each active mod on a page of its own, with its picture, what it does and what it changes in other mods, and
  offers the choices worth making before a colony: presets first, each setting on request, and the restart-only ones gathered at the
  end. It opens again by itself only for a page that is new or changed; **Setup and introduction**, on the General page of this mod's
  settings, opens every page at any time, and **Skip setup** puts back anything changed. Any mod adds its pages in XML, so the wizard
  never needs rewriting for a new setting.
- **This mod's page and Vehicle Systems' page**: Parts for building, the gas source, standby power, rain-soaked fields and the log
  keeper; then Which vehicles and the display mode, with Lighter, Full and Harsher presets for driving, repairs, jump-starts, hovering
  and steam. Each choice is the same setting the settings window shows.

## [0.361.0] - 2026-11-27 - Draft

A supply drop can take another price

### Changed

- **An allied supply drop can be asked for at another price**, for D'thorga Radio Framework's call to a faction (0.54.0), which asks
  less over a clean line. The comms console's offer and price are unchanged.

### Save compatibility

- Safe with an existing save. Nothing new is saved.

## [0.360.0] - 2026-11-27 - Draft

Each aircraft engine's own fuel and oil

### Added

- **Every aircraft engine has its own fuel pump, oil pump and sump** (the vehicle standard's batch 3; the owner's cards of 27 November
  2026). They show on Health as parts beside each engine, and on Systems as **engine fuel feed** and **engine oil**, with each engine's
  own reading under the row on a multi-engine aircraft. A ruined fuel pump starves its engine, which stops, and a damaged one feeds it
  poorly; an engine run without oil pressure seizes in a few hours, and a hit on an engine or its oil pump drains its sump. A twin flies
  on with the other engine. An aircraft will not take off with a ruined pump, frozen fuel or an engine without oil pressure, and an
  engine service tops every sump up.
- **Jet fuel freezes at its real point**: the fuel in the tanks cools toward the air it meets, which on a long leg at cruising height
  is the cold air high up, a little warmed by the aircraft's speed. Below about -52 °C (Jet A-1 freezes from -47 °C) it no longer flows
  and every engine stops.
- **An aircraft with every engine stopped on the world map glides down** onto the ground below it and lands there, or crashes where it
  cannot land (water, impassable mountains). Before, it struggled on.
- **New setting, Fuel and oil faults stop aircraft engines** (Flight section, on): off, the readings are kept and shown but no engine
  stops or is harmed by them.

### Compatibility and limits

- Safe with a running save: aircraft already in it gain the new pumps whole and full sumps at their first load.
- On a map, an aircraft on another author's flight (the Harrier, the close air support jets, the Prowler, the Hind, the Mongoose) is not
  brought down by us when every engine stops; its own mod decides. Our own flights (the C-27J, the Osprey, the Vanilla Vehicles
  Expanded aircraft) already fall when every engine is out.
- With the cruising-height setting off, or circling, the fuel meets the ground's air, not the air at height.

## [0.359.0] - 2026-11-27 - Draft

The vehicle standard's audit, and submarines left as they were

### Added

- **Every vehicle is checked against the vehicle standard** (the owner's word of 27 November 2026): the repository's vehicle bindings
  audit now names any vehicle lacking what the standard asks of its kind. Its first run found electric vehicles without radio bays: the
  electric loadout now has the voice radio, repeater and Morse key bays.

### Fixed

- **Submarines no longer take the boats' radio bays, factory radio or Comms system**, which 0.356.0 gave them by mistake while
  submarine work is set aside. A part role or a system can now be marked not for a design that dives.

### Compatibility and limits

- A submarine that already took the factory radio keeps it on record with no bay to sit in. Safe with a running save.

## [0.358.0] - 2026-11-27 - Draft

Radiation from other nuclear and antimatter blasts

### Added

- **Radiation from other nuclear and antimatter blasts**: a weapon whose Def carries a radiation burst gives everyone nearby a dose at
  the flash, falling with distance the real way (the inverse square and the air) and cut by roofs, stone walls, rock and vehicle hulls,
  with a letter naming the player's people dosed and, for some nuclear ones, a few days of Dubs Rimatomics' fallout. Any explosive
  shell or thing with the game's explosive comp can carry one by XML; D'thorga Patches 0.47.0 gives it to the other mods' nuclear and
  antimatter weapons. Needs D'thorga Medical's radiation model. Two settings, both on: Radiation from nuclear blasts, and Radiation
  from antimatter blasts (General, Radiation from blasts). A dev action gives any burst at a cell.

### Changed

- **Shelter from a blast's dose and the dose letter moved here from D'thorga Patches' strike**, so the strike and every burst judge
  cover and tell doses the same way; nothing in play changes.

## [0.357.0] - 2026-11-27 - Draft

Hold station

### Added

- **Hold station over a place on the world map**: a new order on an aircraft in flight. It flies there and circles until the fuel left
  is what the way home needs, with a margin, then turns for home and says so; End hold sends it home at once. Refused, with the reason,
  when the fuel cannot get there and back. With D'thorga Radio Framework 0.50.0 a holding aircraft with a repeater kit is a flying
  relay.

### Compatibility and limits

- Holding burns fuel as fast as cruising (a simplification). Home is the colony nearest the place, where it lands as a caravan. Safe
  with a running save: the hold is saved with the flight.

## [0.356.0] - 2026-11-27 - Draft

Fittings from the factory, and a seam for a Comms system

### Added

- **A vehicle can leave the factory with fittings** (the vehicle standard, 27 November 2026): its loadout lists them, and each is given
  once, free, to new vehicles and to those already in a save, with a message; one the player takes off stays off. Aircraft and boats
  gain radio bays. D'thorga Radio Framework 0.49.0 uses both, and adds a Comms system that reads a vehicle's radios through a new seam
  here.

### Compatibility and limits

- For modders: two new loadout lists, factoryFittings and factoryFittingsMilitary, and a new system input, Input_Comms. Safe with a
  running save.

## [0.355.0] - 2026-11-27 - Draft

The Busbar's jammer mast has a switch

### Added

- **The Busbar's jammer mast has a Jammer button**: radar, radios, radar and radios, or off (the owner opened the radio's third phase
  on 27 November 2026). Radios sends 400 W of noise across the radio bands, heard by D'thorga Radio Framework's radios, the colony's
  own included; radar and radios is half of each, radar to about 13 cells; off draws nothing. Radios are offered only with the Radio
  Framework. A set built before keeps jamming radar.

### Compatibility and limits

- For modders, a jam field can now carry radio watts as well as a radar reach. Safe with a running save: the switch is saved with the
  set.

## [0.354.1] - 2026-11-27 - Draft

Pressing Fit shows what it did

### Fixed

- **Pressing Fit in a building's upgrades window now shows that the order went in** (the owner's report of 27 November 2026: "it
  feels like nothing has happened"). The game's confirm tick sounds, and the ordered upgrade's card lights up, is named as ordered (or
  as being taken off), says what it waits for or how far along it is, and offers Cancel the work in place of Fit.

### Save compatibility

- Safe with an existing save. Nothing is saved.

## [0.354.0] - 2026-11-27 - Draft

A work type new to a save starts switched on

### Added

- **A work type another of our mods adds to a game under way starts switched on**, for anyone already in the colony, at their
  priority for a work type the mod names (Hauling, say, or Construction for a drone that cannot haul), once per save; one switched
  off stays off. Saves 52 colonists' boxes being ticked by hand. D'thorga Patches' Rearm and refuel is the first to use it.

## [0.353.0] - 2026-11-27 - Draft

Caravans on foot in radio reach

### Added

- **A caravan on foot with a radio shows its reach home**, and offers the radio's buttons and a medevac call, as a convoy does on its
  first vehicle (for D'thorga Radio Framework's caravans by hand-held). Nothing shows on a caravan with no radio.

### Fixed

- **A caravan on foot counts as moving while it walks**, so a halt-only job such as putting up a relay mast waits for it to stop.

### Save compatibility

- Safe with an existing save. Nothing is saved.

## [0.352.0] - 2026-11-27 - Draft

One step of a leg's walk, for the radio's world map picture

### Added

- **A leg's walk between two tiles can be taken a step at a time**, for D'thorga Radio Framework's coverage picture on the world
  map, which follows many legs to one place and must take the very steps a flight's leg does. Nothing in play changes.

### Save compatibility

- Safe with an existing save. Nothing is saved.

## [0.351.0] - 2026-11-27 - Draft

The health layer knows animals and mechanoid doctors

### Added

- **The shared patient and doctor tests know the colony's animals and mechanoids**, for D'thorga Medical's care of animals and its
  mechanoid doctors: a test for the player's own animals, a doctor's Medicine level that counts a mechanoid's fixed skill, and colony
  mechanoids with Doctor work counted when an operation looks for a surgeon.

### Save compatibility

- Safe with an existing save. Nothing is saved.

## [0.350.0] - 2026-11-27 - Draft

A bay for the Morse key, and a convoy in touch by Morse

### Added

- **Every land vehicle has a small Morse key bay** for the Radio Framework's Morse key fitting, and a convoy's reach home says when it is
  by Morse only, so the radio's advice and lessons know it carries no speech. Without the Radio Framework nothing changes.

## [0.349.0] - 2026-11-27 - Draft

A tank's hose empties and fills containers that keep a load

### Added

- **A tank's hose can empty a building that keeps its load in a refuelable store**, where the load says the buildings keep it
  rather than burn it, and fills such a building to the level set on it. Each tank unit counts as a set share of an item, so
  thirty units of sludge make one wastepack. Any mod's building on the same store works without being named; a chemfuel tank
  still never drains a generator.
- **A tank's hose can empty the game's item holds and fill atomizers**: wastepacks are pumped out of a mech recharger, or
  any building that holds items the same way, and into an atomizer made for them.

## [0.348.0] - 2026-11-27 - Draft

The medevac's calls in the radio's logbook

### Added

- **A medevac's call, pick-up and arrival home are written in the radio station's logbook** (with the Radio Framework 0.38.0's Log
  tab). Without the Radio Framework nothing changes.

## [0.347.0] - 2026-11-27 - Draft

The Billy's paste shows, pipes in and travels

### Fixed

- **A trailer's paste store shows on its panel, packed or set up**: the Billy's paste tap kept its paste out of sight while packed, as
  the owner found on 27 Nov 2026, and forgot the bigger paste tank until the next set-up. It now shows beside the water tank, at its
  right size.
- **The paste tap is made as soon as its upgrade is bought**, packed in the trailer, rather than at the next set-up, so the paste kitchen
  is never bought for nothing.
- **Packed paste ages**: a packed tap's paste never spoiled on the road, because only packed pieces holding items were aged. It now
  keeps its 8 days, slower in the cold.
- **The paste line is laid beneath the Billy**: beneath the tent and the tap while set up, and beneath the trailer while packed, as its
  chemfuel and water lines already were. Before, no paste pipe showed there at all.

### Added

- **A paste line fills the paste tap**: a run of Vanilla Nutrient Paste Expanded's pipe from its vats, reaching the tent or the packed
  trailer, tops up the tap's store, ingredients and all (an agent's choice, for the owner to revise: the pipe shows, so it should carry).
- **A caravan eats from a packed paste tap**, as it does from a paste tanker, once its packs and trailers hold no food; its days of food
  count the tap's meals.

## [0.346.0] - 2026-11-27 - Draft

Three hidden readings keep their day, so the test list can check rows 28, 29 and 396

### Added

- **Engine load, a body fire and the engine's condition keep a day's history in the save**, as the readings on the Systems tab
  already do (the owner's yes of 27 Nov 2026): about 2 KB more a vehicle. The test list's checks read them: a worn engine's oil burn
  against its load (row 28), how long and how hard a fire burned (rows 29 and 396). Engineer mode graphs them too. Nothing in play
  changes.

## [0.345.0] - 2026-11-27 - Draft

The flying doctor flies: a medevac by radio

### Added

- **A convoy can call a medevac** (the owner's card of 27 November 2026: a convoy button, Call a medevac). When its radio reaches home and
  someone in it is downed, an aircraft with stretchers at that colony (the litter kit or the C-27J's), its crew aboard and with the fuel
  to fly out and back, takes off, touches down beside the convoy, takes the downed aboard, the worst bleeding first, and flies home to the
  spot it left. There the patients are set down beside it for your doctors, and the litters leave them alone for an hour. A convoy that
  has moved on is missed, and the aircraft flies home empty. Needs the Radio Framework.

### Changed

- The airdrop's way home after a drop on a tile is now shared with the medevac; nothing changes in play.

### Compatibility and limits

- The button borrows the litter's Take casualties aboard picture until its own is drawn. Safe with a running save: a medevac in flight
  is saved.

## [0.344.0] - 2026-11-27 - Draft

House power: a vehicle solar panel, a lead-acid house battery that wears, and the fittings audit's last gaps closed

### Added

- **A vehicle solar panel**, a 200-watt fitting on a mount of its own (needs solar panels): in daylight with the engine off it charges
  the house battery, or the starting battery without one, by the map's own daylight and weather, nothing under a roof. Its picture is the
  owner's pick.
- **A setting, House batteries wear** (Vehicle Systems settings, Camps; on by default): off, a lead-acid house battery never wears.

### Changed

- **A lead-acid house battery wears**: it loses capacity as it is used, faster drawn deep and faster still left run down, with a message
  below four-fifths. A battery taken off shows its wear as its condition and keeps it on the next vehicle; a new one is whole. Lithium does
  not wear.

### Fixed

- **A crew water tank taken off is drained**: before, its water stayed with the vehicle and came back with the next tank.
- **Fitting a deep-cycle battery keeps the charge, not the share**: before, a half-charged battery came up half-full of the bigger one.
- **The route kit, the mech control link and the recovery beacons draw half the amps on a 24-volt vehicle**, the same watts, as their
  figures always meant.

### Save compatibility

- Safe on an existing save. Every land vehicle gains a solar panel mount. A lead-acid house battery already fitted, and any in storage,
  starts whole.

## [0.343.0] - 2026-11-27 - Draft

Helicopters collect from depots in a folded cargo net, and a walkthrough of the supply network

### Added

- **A helicopter's round collects from a depot** (the owner's card: its own folded net): leaving a cargo net's load at a depot, the empty
  net is folded aboard; Sling: collect from the depot here fills it with as much as the hook lifts today and carries it on, or takes the
  heaviest stack without a net. Row 675.
- **The cargo net can be uninstalled and carried folded**, like a packed building.
- **A new guide page, Setting up a supply network**: a worked example from depots and supply runs to relays and helicopter rounds.

## [0.340.5] - 2026-11-27 - Draft

The Unlink from the mechanitor button's own picture

### Fixed

- **The remote control's Unlink from the mechanitor button borrowed the trailer hitch's picture**: it has its own now, drawn to
  match Link's (the same truck under the same beacon, gone grey, its signal broken), the owner's pick of 27 Nov 2026 from bought
  tries.

## [0.340.4] - 2026-11-27 - Draft

The Link to a mechanitor button's own picture

### Fixed

- **The remote control's Link to a mechanitor button showed the game's select-all-mechanoids icon**: it has its own now, the
  owner's pick of 27 Nov 2026 from bought tries. Unlink goes on borrowing until its remade tries are picked.

## [0.340.3] - 2026-11-27 - Draft

The round's Halt button, the optionally piloted kit and Pop smoke get their own pictures

### Fixed

- **The round trip's Halt button, the optionally piloted kit and the Pop smoke when hit switch had borrowed pictures**: each has
  its own now, the owner's picks of 27 Nov 2026 from bought tries. Pop smoke had shown a stand-in, its picture never having been
  drawn. Link to and unlink from a mechanitor go on borrowing while their next tries are picked.

## [0.340.2] - 2026-11-27 - Draft

Builders bring the supplies for vehicle fittings and repairs

### Fixed

- **Builders bring the supplies for a vehicle's fittings, tunes, repairs and services themselves**: these wait until their supplies are
  laid out beside the vehicle, and only haulers brought them, so construction drones such as the uca, which cannot haul, stood idle
  beside waiting fitting orders. Anyone on construction work now brings them too, as 0.302.1 did for upgrades; haulers still help, and
  a supply already on its way is no longer fetched a second time.

## [0.340.1] - 2026-11-27 - Draft

The grid's payments for a house battery and for heaters note themselves, and the README lists the freezing setting

### Fixed

- **The test list no longer shows a hooked-up vehicle with no house battery or heater as seen with the wrong figures**: the grid
  paying for a house battery's charge, and for a block heater or battery warmer, each write their own seen-in-play note, only when
  it happens (rows 647 and 648). Nothing in play changes.
- **The README's settings table lists Run-down house batteries freeze**, left out when the setting was added in 0.333.0.

## [0.340.0] - 2026-11-27 - Draft

Supply runs by air, the sling lifts nets and stacks from a hover, and no second turbo on a turbocharged engine

### Added

- **Supply runs by air** (the owner's cards: your pick, else a net; too heavy, wait and say why): in a helicopter's round, Its stops sets
  the sling at each stop: lift the nearest filled cargo net (or a thing you pick) before leaving, or leave the load at a bare tile as a
  depot. A load hanging as it lands on a map is set down without pausing the game. A gift stop keeps the sling set aboard. Row 668.
- **The sling lifts a cargo net, a packed building or a stack from a hover**, as it does a vehicle, and sets them down from the air. Row 666.

### Changed

- **The turbocharger fitting is refused on an engine turbocharged as built** (the owner's answer: refuse it there); one fitted before stays
  until it is taken off. Row 576 covers the turbocharger.

## [0.338.0] - 2026-11-27 - Draft

A vehicle driven from afar sounds its link, and fittings and buildings can have a sound of their own

### Added

- **A vehicle driven from afar gives a short data burble as it takes its control link, and a stutter into static as it loses
  it**: the owner's picks of 27 Nov 2026, never an alarm.
- **A fitting can have its own sound as it goes on** (fittedSound on a fitting's Def): the radio kits screw their coax home.
- **A building can have its own sound as it is finished** (Phobos.Framework.Sounds.CompProperties_PhobosSoundOnBuilt): only the
  player's own, never on a load.

## [0.337.1] - 2026-11-27 - Draft

The eight road work buttons get their own pictures

### Fixed

- **The road work buttons had borrowed other pictures**: Drill a water bore, Survey halt, Tip the load here, Drill a test hole, Quarry
  stone, Spread grit, Lay stone under the wheels and Hook up from the depot each have their own now, bought and picked by the owner on
  27 Nov 2026 after the night-16 local tries were answered "Paid solution".

## [0.337.0] - 2026-11-27 - Draft

Seen-in-play notes carry the figures their test rows ask for

### Added

- **A replaced part's note says what share of its health it came back at**: about a quarter when fitted in the field, about three
  fifths at a tuning rig, each under its own note, so the Tests page can check rows 1 and 36 by their figures. A part's grade note
  says its health against the ungraded part's (about 1.3 heavy-duty, 0.7 salvaged, row 9), on any part. Only with the seen-in-play
  setting on; nothing in play changes.

## [0.336.2] - 2026-11-27 - Draft

The route, round trip and lost link buttons get their own pictures

### Fixed

- **The route's Follow, Loop, Add a waypoint, Stop and Break up buttons had borrowed other pictures**: each has its own now, the
  owner's picks of 27 Nov 2026 from night 16, made locally. A running supply run's Stop button and its planner's cursor use them
  too.
- **The round trip's Plan, Fly and Waits buttons, and the remote control's If the link is lost button, had borrowed pictures too**:
  each has its own now. In Waits, the owner chose a pale clock face with dark hands, so the pin and the clock read apart at actual
  size. Halt keeps its borrowed picture until its bought tries are picked.

## [0.336.1] - 2026-11-27 - Draft

The cargo net, the road survey and the supply run buttons get their own pictures

### Fixed

- **The cargo net, the Road survey button and the supply run's Plan, Its stops and Start buttons had borrowed other pictures**: each has
  its own now, the owner's picks of 27 Nov 2026 (the net bought, the buttons made locally in night 16). Stop the run keeps the route
  kit's stop picture. The other eight road work buttons go on borrowing until their bought tries are picked.

## [0.336.0] - 2026-11-27 - Draft

Learning faster while someone helps

### Added

- **A person helped from elsewhere can learn the skill faster while the help lasts** (Phobos.Framework.Skills: Teach and StopTeaching;
  the Radio Framework's advice by radio is the first to use it). Each gain of experience in that skill is multiplied before the game's
  own learn rate, passions and daily limit apply; losses are left alone. Without the Radio Framework nothing changes.

### Compatibility and limits

- A new Harmony patch on the game's skill learning, a prefix that never skips it. While nobody is being taught it costs one count
  check each time anyone learns.

## [0.335.0] - 2026-11-27 - Draft

Supply trucks park to be loaded, the sling lifts packed buildings, stacks and a cargo net, the litter captures downed enemies, and a voice radio bay

### Added

- **A supply truck parks to be loaded at a colony** (the owner's card: your spot, else near its list): beside the things on its loading
  list, by the nearest stockpile when delivering, or where you pick (Its stops, then the stop, then Where it parks here). Row 641.
- **The litter captures a downed enemy** (EM21; the owner's card: order it, and collect them too): right-click Capture ... aboard, and
  Take casualties aboard brings them too; they become your prisoners as they are put aboard, as when your people capture one, at the same
  cost in goodwill. Row 642.
- **A new setting, Litters collect downed enemies as prisoners** (D'thorga Vehicle Systems settings, on by default): off, an enemy is
  taken only when you order it.
- **The sling lifts a packed building or a stack of anything, and a cargo net** (EM21; the owner's card): build a cargo net (Motor pool,
  after turbines; 60 cloth, 20 steel), let haulers fill it, and Lift with the sling takes it with all it holds, let out where it is set
  down. Let go in flight, a load lands as a depot. The net borrows the sling set's picture until its bought one is picked. Rows 643, 644.
- **A voice radio bay on every land vehicle**, for D'thorga Radio Framework's dual-band radio.

### Save compatibility

- Safe to add. Removing the mod mid-game: a cargo net is lost with what lies in it, so empty it first.

## [0.334.0] - 2026-11-27 - Draft

The fittings audit: an extinguisher keeps its charges, and the grid pays for heaters and the house battery's charge

### Changed

- **A vehicle extinguisher's charges now belong to its kit**: taken off, the kit keeps the charges it has left (its inspect line says
  how many) and brings them to the next vehicle. Before, an empty extinguisher moved to a vehicle that never had one came up full.
- **The colony's grid pays for a house battery's shore charge**: before, only the starting battery's charger was billed, and the house
  battery filled from nowhere.
- **A block heater and a battery warmer draw on the colony's grid while they heat**: 750 W while the engine is below 40 °C, 80 W below
  5 °C. Before, they warmed the vehicle for nothing.
- **A fuel heater draws power and keeps the fuel thin only while it runs**: from the alternator, the grid or the battery, going out
  before the battery is too low to start the engine, after which the fuel can gel. It still matters only with Fuel thickens in deep
  cold on, which its description and that setting now say.
- **The self-protection jamming pod works only while it has power**, and draws only in the air; the Prowler's improved jamming suites
  widen the jamming field only while theirs runs.

### Fixed

- **Kits holding different charges no longer stack together**, and a piece split off a stack keeps the stack's charge. Before, a
  part-used kit merged into a full stack took the stack's count.

### Save compatibility

- Safe on an existing save. An extinguisher already fitted keeps its charges; kits lying in storage count as full. A fuel heater
  already fitted now needs power to keep the fuel thin.

### Compatibility and limits

- The Prowler's improved jamming suites' descriptions, in D'thorga Vehicles, do not yet say they need power. Other gaps the audit
  found are listed in docs/development/fittings-audit.md.

## [0.333.0] - 2026-11-27 - Draft

The house battery, made honest: its charge travels with it, two on 24 volts, lead-acid and lithium

### Added

- **A lithium house battery, a second fitting for the house battery tray** (needs microelectronics): 12 kg, it gives nearly all its
  charge before it cuts the camp loads off at a tenth, and never freezes, but takes no charge below 0 °C.
- **A setting, Run-down house batteries freeze** (Vehicle Systems settings, Camps; on by default): off, a lead-acid house battery never freezes.

### Changed

- **A house battery's charge now belongs to the battery, not the vehicle**: the battery shows its charge on its inspect line, fitting
  it gives the vehicle that charge, and taking it off gives the charge back. Before, a flat battery moved to another vehicle came up
  full, and a new one fitted where a flat one had been came up flat. A fitting uses the fullest battery aboard.
- **A 24-volt vehicle takes two house batteries, wired in series**: twice the cost and weight, and both come back when taken off.
  Before, one battery gave it twice the energy it gives a 12-volt vehicle. The fittings window says why.
- **The lead-acid house battery stops the camp loads at half its charge**, not a tenth, as lead-acid batteries are spared, with its low
  warning at 60 %; **and run down in deep cold it freezes**, warning first, and is lost after about half a day. How it was chosen:
  docs/development/house-battery.md.

### Save compatibility

- Safe on an existing save. A fitted house battery keeps its charge; one lying in storage counts as full. A lead-acid house battery
  between a tenth and half charge stops its camp loads at once, until it is charged.
- A 24-volt vehicle that already carries one house battery keeps it as fitted and its weight is now counted as two; taking it off
  gives two back.

## [0.332.0] - 2026-11-27 - Draft

Supply trucks drive to the edge and load to a list, the winch drags wrecks, chunks and carcasses, and raiders' fuel counts the world rate

### Added

- **A supply truck drives to the edge of the map** before it leaves a colony, as any convoy does, with a driver or with nobody aboard;
  stopping the run halts it.
- **A loading list at a colony stop** (Its stops, then the stop, then Loading list; the owner's card: leave once loaded, or when time is
  up): your people load the listed things into it while it waits, less what it carries, and it leaves as soon as all is loaded or with
  part of it when its time is up, saying which. Set with preset buttons.
- **The recovery winch drags a wreck, a chunk of rock or slag, a crashed ship's chunk or a carcass** (EM21; the owner's card), by the
  pull it takes: a wreck weighs what its vehicle did empty, a ship's chunk 3 tonnes (the agent's figure), the rest what the game says.
  Nothing alive, and nothing dragged over another thing or a person. The button is now Winch something in.

### Fixed

- **Raiders' trucks arrived with twice the fuel for their trip burnt when their world fuel rate is halved** (our heavy trucks): the trip
  now counts Vehicle Framework's world multiplier, as its convoys burn fuel.

### Save compatibility

- Safe to add. A supply run saved mid-way carries on; a truck that was loading at a stop goes on loading.

## [0.331.0] - 2026-11-27 - Draft

An engine's sound in the air and taxiing, a cabin heard on the world map, and a fire-fighting tank filled from a tanker or plumbing

### Added

- **An engine voice may sound different in the air and taxiing** (PhobosEngineSoundExtension's aloftSound and taxiSound): once an
  aircraft on our flight is 5% of its flight height off the ground, its aloft sound plays in place of the idle and load loops, and while
  it moves on the ground under its own power, its taxi sound. A vehicle without them sounds as before. The C-27J first. Row 626.
- **An aircraft's cabin, heard on the world map** (CompProperties_PhobosFlight's cabinSound): with the world map open and the aircraft
  alone selected in flight, its cabin sound plays as if riding along; it stops when the map closes, the selection changes, it lands or
  the game is paused. When it plays is the agent's choice, for the owner to revise. Row 626.
- **A fire-fighting tank fills from a water tanker or plumbing too** (the owner's card of 26 November 2026, "a bowser or a tanker where
  those exist"): Pump water aboard draws first from Dubs Bad Hygiene's plumbing under or beside the aircraft, then from a water bowser,
  shower trailer or tanker of water parked within its own hose's reach, then from open water, each half second from whichever answers,
  so a tanker run dry hands over to the river. With Dubs Bad Hygiene, plumbing is laid under a parked aircraft with a tank fitted, as
  under every vehicle that takes water. Rows 627 and 628.

### Compatibility and limits

- **The tanker's own pump and its Load or Unload setting are not asked**: the aircraft's pump draws from it (a simplification, the
  agent's). A tanker set to unload does not push water into an aircraft by itself.
- **Water from plumbing comes in gulps of about 290 L**: towers holding less stop the pump rather than give their last litres.


## [0.330.0] - 2026-11-26 - Draft

Skill lifts: someone helping from elsewhere counts in the work

### Added

- **A person can count as more skilled for one act when someone helps them from elsewhere** (Phobos.Framework.Skills.SkillLifts; the
  Radio Framework's advice by radio is the first to use it). The help shows as a line in the stat's explanation, for tending, surgery,
  trade prices and work speeds alike. A tend on the road, with no job, is wrapped so help read for its quality is counted once it is
  done. Without the Radio Framework nothing changes.
- **A vehicle repair's minimum skill counts that help**, at home and from a convoy's repair button, whose tooltip names who helps.

### Compatibility and limits

- A new Harmony patch on the game's tending, a prefix that never skips it, beside Search and Rescue's and Colony Hospital's own.

## [0.329.0] - 2026-11-26 - Draft

Stretchers by upgrade, side guns and fire-fighting tanks, for the C-27J's hold fits

### Added

- **An upgrade node can bring stretchers** (Phobos_Litters), carried as the litter kit's are: downed people lie on them and a doctor in
  the crew tends them. The larger of the node's and the kit's count is used.
- **A side gun turns an aircraft's circles toward it** (PhobosSideGunExtension on a turret): told to circle, an aircraft with a left
  side gun circles left so the gun faces the centre (the owner's card of 26 November 2026); the circle's "go round" option says the gun
  sets the way. Row 617.
- **A roll-on fire-fighting tank** (CompPhobosFireTank, sized by Phobos_FireTankLitres): Pump water aboard sends the nearest colonist to
  fill it from open water within reach of the landed aircraft (the owner's card: "Pump from open water"); its water weighs on the
  take-off roll and the engines as cargo would. Rows 618 and 619.
- **The water drop pass**: the aircraft flies a straight line through a point and empties its tank onto a strip 3 cells wide centred
  on it, putting out fires as the helicopter's bucket does; sent elsewhere, it keeps its water. Row 619.

### Compatibility and limits

- **Filling from a water bowser, a tanker or Dubs Bad Hygiene's plumbing is not built yet**; only open water. The pump's 400 L a minute
  and its 6-cell reach are the agent's figures.
- **The two new buttons reuse our own pictures** for the same acts: the tanker's load picture for the pump, the helicopter bucket's for
  the water drop pass.


## [0.328.1] - 2026-11-26 - Draft

Litter carries no longer loop after Search and Rescue's Rescue all

### Fixed

- **Carrying someone to a vehicle's litters works alongside Search and Rescue**: after Rescue all, Search and Rescue made a colonist drop
  anyone it had marked as soon as they were lifted, because it did not know our litter carry, and another colonist was sent for them,
  round and round (seen in play, 26 Nov 2026, with strangers and the Hind). Our carry is now on its list of patient carries, as MedPod's
  and CASEVAC's are, so it leaves the carrier holding them and schedules round them. Should that ever fail, a warning says so and
  doctors leave its marked patients to it. A carrier who loses their patient now stops, instead of walking to the vehicle empty-handed.

### Compatibility and limits

- Search and Rescue has no public way to add a job, so its list is reached by name and checked after each of its updates
  (check-targets). Carrying a downed person into a walk-in cabin is not on its list yet (that job names the vehicle first, where
  Search and Rescue looks for the patient), so a marked patient may still be dropped on the way into a cabin.

## [0.328.0] - 2026-11-26 - Draft

The Fleet board on the road, crewless supply runs, and the repeater bay

### Added

- **The Fleet board shows work on the road**: a convoy's row says what each vehicle is doing (a bore, a survey halt, a quarry, stuck in
  soft ground, waiting after an ambush, spreading grit, surveying as it drives), a stuck truck asks for stone or waiting, and the detail
  pane shows the convoy's radio reach and the ground it stands on.
- **Supply runs**: a truck that can take the route kit plans a round of stops on the world map (depots, open ground, your colonies) and
  drives it again and again, with a driver aboard or, with its route kit working, with nobody. At each stop it delivers its load, fetches a
  depot's goods or only waits, as set in Its stops; at a colony it drives in at the map's edge.
- **Two new settings** (vehicle settings, Remote section): Crewless supply runs need radio reach (all the way, or to set off and at
  stops; all the way by default) and A crewless supply truck out of reach (holds, carries on or turns back; holds by default). With D'thorga
  Radio Framework only; without it, a crewless run needs no radio. How it works: docs/development/vehicle-road-work.md.
- **A repeater bay on every land vehicle**, for D'thorga Radio Framework's repeater kit.
- Every figure is the agent's, for the owner to revise; leaving a map is at once, from where the truck stands (a simplification).

### Save compatibility

- Safe to add. Removing the Framework mid-game stops any run; a truck on the world map stays as an empty convoy.

## [0.327.0] - 2026-11-26 - Draft

Protective-gear lines find their preventive by what it does

### Added

- **A protective-gear line can name stats as well as conditions for its dose before going in**: any medical drug whose condition
  raises one counts, from whatever mod made it. D'thorga Medical's toxic controlled area is the first to use it.
- **For modders: a content mod may refuse a line's dose** (ProtectionLine.DoseAllowed), as D'thorga Medical does for its dosing
  safety and reserve. Nothing changes without one.

### Save compatibility

- Safe with an existing save. Nothing new is saved.

## [0.326.0] - 2026-11-26 - Draft

Vehicles' lamps, heat shimmer and flares

### Added

- **Vehicles show their lamps** (the owner's go-ahead for slice 3, 26 November 2026): headlamps and red tail lamps while the headlights
  burn, brake lamps that flare as a vehicle slows (by day too), an aircraft's wingtip lights, beacon and strobes, and a boat's navigation
  lights. How it works: docs/development/vehicle-effects.md.
- **The recovery winch brings amber beacons**, flashing in turn while the vehicle winches or tows another vehicle; they draw 2 A from
  its electrics while they flash.
- **Turbines and jets leave heat shimmer behind them** while they run, one stream per engine, stronger as they work.
- **A countermeasure salvo over a map is seen**: flares thrown out behind in pairs, burning with white smoke trails, and a glitter of
  chaff.
- Reversing lamps are left out: vehicles never drive backwards. All of it follows the Vehicle effects setting; no new setting.

### Save compatibility

- Looks only: safe to add and to remove. The recovery winch's beacons are a new load on the fitting, worked out at each look, never saved.

## [0.325.1] - 2026-11-26 - Draft

The Low extraction button's own icon

### Fixed

- **The Low extraction (LAPES) button has its own icon**, the owner's pick of 26 November 2026: a platform sliding out under its
  extraction chute. It had shown the drop pass's icon since 0.323.0.

## [0.325.0] - 2026-11-26 - Draft

A convoy's radio reach home (with D'thorga Radio Framework)

### Added

- **A Datum can raise its boom as a radio mast at a halt** (Raise the mast), lifting the convoy's radio aerial to 10 m so it reaches
  home from further away. With D'thorga Radio Framework only; the convoy's line says whether it is in reach.
- **Home warns a convoy in radio reach of an ambush ahead**: each way out is 10 points likelier.
- **An aircraft can drop to a convoy in radio reach** (Airdrop to the convoy): the convoy talks it in, and everything dropped joins it;
  out of reach the option says why. Before, a tile with a caravan on it could not be dropped on.
  How it works: docs/development/vehicle-road-work.md.

### Save compatibility

- Safe to add. Removing the Framework mid-game lowers any raised mast.

## [0.324.0] - 2026-11-26 - Draft

Work on the road, fourth round: read ground, quarries, drop and hook, gauntlets, bogging and grit

### Added

- **A map opened on a tile a Datum read has the read ore** (the owner's answer of 26 Nov 2026 on the Decisions page): one lump of about
  the read size, once, and the map's deep ore shows without a scanner.
- **A Kelly with the RC hammer can quarry stone at a halt** (Quarry stone): chunks of the tile's rock into the Talus or the cargo, more on
  hills, until the convoy can carry no more.
- **A trailer left at a depot can be hooked up again from the world map** (Hook up from the depot), with no visit to the depot's map.
- **Driving through an ambush now costs some hits** (the owner's answer of 26 Nov 2026): three on each vehicle's outer parts, much
  lighter with armour.
- **Heavy vehicles bog on soft, wet ground on the world map**: over 12 tonnes laden, they sink a little on each swampy or very wet flat
  tile and stick in time; the convoy waits for a winch (about 1.5 hours), a tow (3) or firmer ground (24), and 10 stone chunks under the
  wheels free one at once (Lay stone under the wheels). Frozen ground and hills never bog; tracks spread the weight. A new setting,
  Heavy vehicles bog on soft ground, on.
- **A Talus can spread grit on snowy tiles** (Spread grit): 2 stone chunks a tile, and the tile is easier going for every convoy of
  yours for five days.
  Every figure is the agent's, for the owner to revise; how it works: docs/development/vehicle-road-work.md.

### Save compatibility

- Safe to add. Removing the Framework mid-game drops a convoy's wait, its sinking and the grit; a map already made keeps its ore.

## [0.323.0] - 2026-11-26 - Draft

Low extraction (LAPES): a vehicle pulled out low over a strip

### Added

- **Low extraction (LAPES) for aircraft built for it** (the owner's card of 26 November 2026, for the C-27J: on by default): press Low
  extraction in flight and pick where the load touches down and the way it slides. The aircraft lines up, comes down to 8 ft and an
  extraction chute pulls one empty vehicle out of the hold on its platform, to slide about 6 cells to a stop: no wind drift. It takes a
  heavy-drop rig and leaves a spent platform and chute to repack. Coming in off the line it goes round, twice at most; sent elsewhere,
  it calls the run off.
- **A new setting** (vehicle settings, Airdrops section): Aircraft may pull vehicles out low over a strip (LAPES), **on**. With
  Airdrop landings can hurt and damage on, the load lands hard at 1 in 10 and the aircraft strikes the ground at 1 in 100, wearing its
  landing gear. Off, the order is not offered. Row 589.

### Compatibility and limits

- **The slide's 150 ft is unconfirmed**: the one figure found is from an AI-written encyclopedia; the height is sourced, the risks are
  the agent's. How it works: docs/development/airdrop.md, LAPES. Other authors' aircraft get it with lapesKg on their airdrop extension.
- **Raids and allies keep to parachutes.** A captured C-27J can do it as yours.
- **The Low extraction button shows the drop pass's icon for now**; its own is made and waits for the owner's pick.

### Save compatibility

- Safe to add. A save made during a run keeps it; a sliding platform saved mid-slide finishes when loaded.

## [0.322.0] - 2026-11-26 - Draft

Work on the road, third round: survey halts, test holes, tipping, ambushes and wrecked trailers

### Added

- **A Datum can stop and read the ground** (Survey halt, on any Datum in a convoy): about 6 hours at the console by day says the deep
  ore under the tile and roughly how much, and with Dubs Bad Hygiene what a water bore would give. A tile reads the same every time, so
  it is read once.
- **A Kelly can prove that find with a test hole** (Drill a test hole): about 12 hours of drilling by day brings up 3 portions of the
  read ore into the Talus or the convoy's cargo, for fuel and drill-bit wear.
- **The Talus can tip its whole load into a depot** (Tip the load here) on the world map, in one press, to lighten a climb or leave a
  stock for the way back.
- **A convoy that sees an ambush coming can drive through or turn back**: the game stops and offers Stop and fight, Drive through or
  Turn back, each way out with its odds, which rise with the convoy's speed and armour; a failed roll is the game's ambush, and turning
  back waits 4 hours. Only a convoy on the move is asked.
- **A trailer on wrecked running gear can be towed, with a warning**, and is dragged at a quarter of the speed, its damaged gear wearing
  further (the owner's "warn, then allow").
- **Three new settings** (vehicle settings, Camps section): Choose how to meet an ambush (on), Trailers on wrecked gear crawl (on),
  Insects in test holes (off; on, a test hole yields 4 portions and can break into insect tunnels, as the game's deep drills can).
  Every figure is the agent's, for the owner to revise; how it works: docs/development/vehicle-road-work.md.

### Changed

- **The water bore is now one of the convoy's halt jobs**, sharing their rules: its held-up messages say "work at the halt", and the
  Kelly runs one job at a time.

### Save compatibility

- Safe to add. Bores saved with 0.317.0 to 0.321.0 load as they were. Removing the Framework mid-game drops any halt work, readings
  and a convoy's wait after turning back.

## [0.321.0] - 2026-11-26 - Draft

Vehicles' visual effects

### Added

- **Faults show as smoke in the colour of what burns** (the owner's cards of 26 November 2026): white steam from an overheating radiator,
  blue-grey from a worn turbo or engine, black from a clogged air filter, high boost or a cold start, pale smoke from hot brakes, sparks
  from shorted wiring or a seizing engine, drips from a fuel leak, a white cough from gelled fuel at the key, a flash of flame from a
  turbine's hot start, and grit when a tyre bursts. Every one was only heard, or plain grey, before. How
  it works: docs/development/vehicle-effects.md.
- **A new setting, Vehicle effects** (Effects section): Full to start, Light keeps every fault's sign but thins the rest, Off draws
  nothing. Drawn only on the map you are looking at, and never saved.
- **Moving vehicles throw up what they drive through**: exhaust that grows with the engine's work, dust, mud, snow and water spray behind
  the wheels, and ruts on soft ground that fade. Paving throws up nothing.
- **Helicopters blow up their downwash, and rough landings smoke**: a ring of dust or spray beneath a rotorcraft near the ground, gone by
  about 30 m, and tyre smoke at a rough landing.

### Save compatibility

- Looks only: safe to add and to remove.

## [0.320.0] - 2026-11-26 - Draft

The turbocharger as a part and a system

### Added

- **The turbocharger is a part of its own** (the owner's cards of 26 November 2026): every turbocharged engine, fitted or built in as on
  the medium and heavy diesels, has a turbocharger row on the Health tab and a card on the Systems tab with its boost and turbo heat. A
  vehicle without one shows neither. Hits, fire and blasts wear it, and a dead one is replaced from the repairs list. How it works: docs/development/vehicle-turbocharger.md.
- **Turbochargers wear out and fail**: low oil, dust past a clogged air filter, high boost and switching off a hot engine all wear one. A
  worn turbo smokes blue, burns oil and loses boost; a failed one takes back the power it gave and holds no power in thin air.
- **A new setting, A failing turbocharger can damage the engine** (on): a turbo that fails with the engine running takes 15% of the
  engine's health once.

### Changed

- **Boost tunes for built-in turbos**: an engine turbocharged as built can now take the low and high boost tunes, as a fitted turbo can.

### Save compatibility

- Safe to add to a save: a vehicle with a turbocharger gets the part whole, one without gets nothing it can see.

## [0.319.0] - 2026-11-26 - Draft

Smoke dischargers and the ammunition locker

### Added

- **Trucks pop smoke when hit** (the owner's cards of 26 November 2026), with D'thorga Vehicles 0.125.0's smoke dischargers: a **Pop smoke
  when hit** switch on the truck, on to start, fires them by itself when it is hit while enemies are about, then not again for 10 seconds.
  Raiders' trucks with dischargers pop smoke too, once each visit.
- **An ammunition locker holds rounds only**: its room counts for the rounds of the truck's own guns and smoke dischargers. Other cargo that
  spills past the truck's own room leaves it overloaded until taken out, and its cargo figure says why.

### Changed

- **A fixed launcher is never held as a remote gun**: smoke dischargers fire on their button or when hit, with or without a camera link.

## [0.318.0] - 2026-11-26 - Draft

The reverse-osmosis kit's machinery

### Added

- **A tank's reverse-osmosis kit treats untreated water** (the owner's idea and cards of 26 November 2026), with D'thorga Vehicles'
  upgrade: about 470 litres an hour (the US Army's Lightweight Water Purifier's 125 gallons), **a quarter run off as reject**, until all
  of a compartment's water has passed and it is clean to drink. **Treat water** switches it, on by default. Parked and on the road: a
  truck on its own electrics, a parked trailer on the grid hook-up, a trailer in tow on its towing vehicle's lead, drawing 1,500 W (the
  agent's figure).
- **Its membrane wears by the litres treated**, about 50,000 to a membrane (the agent's figure): a mechanic fits a **membrane
  cartridge**, a new item made at the vehicle parts bench, with Dubs Bad Hygiene. Pictures AI-generated (OpenAI), picked by the owner.

### Changed

- **A vehicle system can run only while an upgrade is fitted** (a system Def's needsStat), so no vehicle without the kit is asked for a
  membrane cartridge.

### Save compatibility

- Safe to add. A tank's treatment progress is saved with it; removing the mod leaves the water as it is.

## [0.317.0] - 2026-11-26 - Draft

Work on the road: a survey while driving and a water bore at a halt

### Added

- **A Datum surveys on the road** (the owner's cards of 26 November 2026): with its long-range kit and **Survey on the road** on, while
  the convoy drives, someone with Intellectual skill who is not driving reads the console, and now and then finds a lump of the ore it is
  tuned to: the game's own long-range quest, its site a few tiles from where the convoy was.
- **A Kelly drills a water bore at a halt** (Dubs Bad Hygiene only): **Drill a water bore** says the tile's rain and the litres an hour
  before anything is spent; under 250 mm a year the ground is dry. About eight hours' drilling by someone with Mining skill (by day),
  then untreated water, as from a river, pumps into the convoy's water tanks until they are full. It burns the Kelly's fuel and wears its
  drill bit (about a dozen bores to a bit); driving on ends it. Figures are the agent's.

### Save compatibility

- Safe to add. A bore in progress is lost if the mod is removed; nothing else stays behind.

## [0.316.0] - 2026-11-26 - Draft

Aeroplanes: propellers from above, chaff and flares by upgrade, and raids by parachute

### Added

- **Propellers seen from above**: an aeroplane's propellers can be drawn as a bar across each engine's nose, still while they stand and a
  blur once spun up, as a real propeller looks from above; Vehicle Framework's own overlay can only spin a flat disc. The C-27J's first.
- **Chaff and flares as an upgrade**: an aircraft's design may now carry its chaff and flare dispensers only once an upgrade fits them,
  aircraft by aircraft; until then haulers load no cartridges into it. The C-27J's defensive aids are the first.

### Fixed

- **An aeroplane with every engine out comes down**, and does not take off; before, with no hover to judge, it could fly on.
- **A raiding aeroplane always brings its raiders by parachute**: it can neither land on a raid's spot nor hover for ropes, so it no
  longer tries.

## [0.315.0] - 2026-11-26 - Draft

Rounds to allies' towns, and the round on the world map

### Added

- **A round can stop at an ally's town, to trade or to give** (the owner's cards of 26 November 2026). Click the town while planning;
  under **Its stops** choose **Trade here** (it lands beside the town and waits for you to trade, with someone aboard to talk) or **Give
  gifts here** (it hands everything aboard to the town for goodwill, then waits). A town that turns hostile is passed over.
- **The round is drawn on the world map** while the aircraft is selected there, or while you plan it: a line along each leg, each stop
  numbered, and the leg it flies next brighter.

### Changed

- **Waits at stops is now Its stops**, with the trade or gift choice for an ally's town beside each wait.

## [0.314.0] - 2026-11-26 - Draft

Lost-link letters say why

### Changed

- **A letter about a vehicle's lost link now says why**: a station's operator has left the console or has their hands full, every
  channel is in use, or no station can hear it; a follower's leader has gone, left the map or has nobody at its wheel; a loop vehicle is
  away from its loop's place; a mechanitor is down, out of range or short of bandwidth. Before, it said only that the link was lost.

## [0.311.1] - 2026-11-26 - Draft

The exhaust brake's new picture

### Changed

- **The exhaust brake fitting has a new picture** (the owner's pick of 26 November 2026): a pipe with its valve, in place of night 12's,
  which looked like the turbocharger it took as a style reference.

## [0.311.0] - 2026-11-26 - Draft

Stranded vehicles and hurt travellers

### Added

- **A settlement may ask you to bring home its broken-down vehicle or one of its hurt people** (the owner's cards of 26 November 2026),
  a new contract quest shaped like the game's own downed-refugee rescue: what waits stands at a new place on the world map. **Tow the
  vehicle** to their settlement and press **Hand over**, or **mend its wrecked part where it stands** and their people drive it home;
  **carry the casualty** in any caravan, or on an aircraft's litters, to their settlement within the usual 7 to 15 days. Only an
  industrial or better settlement has a vehicle to lose. The game's own rewards come by drop pod, and the faction is pleased.
- **While a contract runs, the vehicle or person travels as one of your own**, so it can be winched, mended, carried and taken in a
  caravan; it goes back to its people at the hand-over, or when the quest ends any other way (agent's choice: the game lets only your
  people and prisoners into a caravan).
- **A new setting, Enemies may wait at contract sites** (Crews page, Contracts): the places may hold the game's own rescue threats,
  only where the storyteller allows violent quests. People can die there, so it starts **off**.

### Save compatibility

- Safe to add. **Before removing this mod, finish or let run out every open contract**: a stranded vehicle or casualty still in your
  care would stay in your colony.

## [0.310.0] - 2026-11-26 - Draft

An aircraft flies its round with nobody aboard

### Added

- **An aircraft flies its round with nobody aboard, by an optionally piloted kit** (the owner's cards of 26 November 2026). Every aircraft
  gains a flight computer bay; the kit goes in it at the vehicle workshop after vehicle autonomy research, once the aircraft has the
  autopilot, built in or fitted. With no pilot aboard it takes off, flies each leg and lands at each stop by itself, on open ground as an
  empty caravan; with a pilot aboard, the pilot flies. With the kit unpowered or damaged, or its autopilot not working, it waits at its
  stop and says why. Its picture is borrowed until drawn.

### Changed

- **A round flies a leg on exactly the fuel it needs** (the owner's answer on the Decisions page), no longer with a sixth to spare.

## [0.309.0] - 2026-11-26 - Draft

Copies of a class load as their owner's

### Added

- **A saved object can load as the copy of its class its own mod holds** (class families, for modders). When an author splits a shared
  framework into a copy per mod, a mod registers the namespaces as one family, and each object in a save is made from the copy its
  thing's Def names, even in a save already written with the wrong one. The jets' fix in D'thorga Patches 0.45.2 is the first to use it;
  without a family registered nothing changes.

## [0.308.1] - 2026-11-26 - Draft

Contracts come from as far as trade requests

### Fixed

- **Settlements as far away as for the game's trade requests offer contracts**, 32 tiles, not 24. The shorter reach rested on the
  agent's mistaken claim that trucks travel slower than pack animals; the owner questioned it. A convoy still gets the game's time limit
  for a walking caravan, so it has time to spare.

## [0.308.0] - 2026-11-26 - Draft

Settlements hire your vehicles

### Added

- **Settlements offer contracts for your vehicles**, as quests shaped like the game's own trade requests (the owner's cards of 26
  November 2026). A nearby settlement asks for a delivery or for a truck's work there, only while you own a vehicle that can do it; a
  caravan that reaches it presses **Fulfil contract**, or **Start the work** and stays for the hours. The game's own rewards are paid
  into the caravan, the faction is pleased as for a trade request, and the truck's logbook keeps it. Each kind is XML, so other mods add
  their own; this mod brings one, a call for spare vehicle parts.
- **Work at a settlement keeps the caravan there**: the truck burns its own fuel, the best hand works at their skill's pace and learns
  as they go, the crew rests at night unless the work runs through it, and leaving or stopping keeps what is done. What holds the work
  up is said once. Figures are the agent's; the words are agent-authored, held for the owner's review.
- **A new setting, How often settlements offer contracts** (Crews page, Contracts): a slider in steps of 25% from never to 300% of the
  game's trade request rate, 100% by default (the owner's card: a slider).

### Save compatibility

- Safe to add to an existing save. **Before removing this mod, finish or let run out every open contract**: its quest holds a part of ours.

## [0.307.0] - 2026-11-26 - Draft

An aircraft flies a round between places

### Added

- **An aircraft flies a round between places by itself, with its pilot aboard** (the owner's cards of 26 November 2026). Press Plan a
  round, then click up to eight places on the world map in order, picking a landing spot on each place with a map; Fly its round sets
  it going, stop after stop and back to the first. It carries whatever colonists load, and on open ground lands as a caravan.
- **Each stop has its own wait** (an hour unless set otherwise, from none to a day): colonists unload, load and refuel it meanwhile. It
  flies on only with a pilot aboard and the fuel for the next leg with a sixth to spare; short of either, it says why once and waits.
  It never stops at an enemy's town. Every aircraft that flies on the map on our flight can do it.

### Changed

- **The setting for routes now covers rounds too**: it reads "Vehicles follow a leader, run loops and fly rounds by themselves", still on
  by default.

## [0.306.0] - 2026-11-26 - Draft

Drop zone markers, allied supply drops and the airdrop's sounds

### Added

- **Drop zone markers**: a signal panel built in the Motor pool tab, which drops aim at. Drops near it land closer together, closer
  still by day, when it puts up violet smoke for the run-in that shows the crew the wind; at night its small lights show the spot. The
  drop targeter opens on it. A raid's drop gains nothing from it. Picture AI-generated (OpenAI's image service), picked by the owner.
- **Allied supply drops**: on the comms console, an industrial-or-better ally can be asked for a supply drop of food, medicine or
  materials, about 800 silver's worth, for 15 goodwill, at most once a day. Their aircraft crosses the map a few hours later and drops
  bundles on your first marker (else the trade drop spot); an ally with no aircraft sends the bundles down from unseen.
- **The airdrop's sounds**: a canopy opening overhead, a bundle landing and a vehicle's platform landing, under the one volume setting.
  Made with generative AI (Stable Audio 3) on this PC, picked by the owner. Not yet heard in game.

## [0.305.0] - 2026-11-26 - Draft

A loop tanker fills up at the pick-up

### Added

- **A tanker fills itself at a loop's pick-up** (the owner's go of 26 November 2026). It sets up where it stands and pumps in from
  whatever its hose reaches there, as when you set it loading by hand: the pipe or pipeline under it, or a tank or vehicle beside it set
  to give the same. It fills only compartments already set to a contents. Full, it packs up and drives on at once; if what it draws from
  runs dry part way, it drives on with what it has.
- If nothing gives it anything, it says so once and keeps its pump running until its hour at the stop is up, then drives on. With the
  drop-off of 0.303.0, a tanker can now run a loop on its own from a well or tank to a tower.

## [0.303.2] - 2026-11-26 - Draft

Builders bringing upgrade materials can be seen in play

### Changed

- **Builders bringing materials for a vehicle's upgrade note themselves when seen in play**, with the seen-in-play setting on, saying
  whether the one who took the job cannot haul (a uca) or is an ordinary builder, for test row 546. Nothing else in play changes.

## [0.303.1] - 2026-11-26 - Draft

Trailers follow their hitch when a caravan forms

### Fixed

- **A trailer that is not hitched can no longer be sent in a caravan** (the owner's report of 26 November 2026). The Form caravan
  window offered it as ready, and the caravan took it from wherever it stood, however far away. Now its tile cannot be ticked and
  says to hitch it first, and any unhitched trailer something else sends stays where it is, with a message.
- **A hitched trailer is ticked with the vehicle towing it**, so the window counts its cargo room and your people load it from the
  Items tab. It still travels on its hitch, never as a caravan member, and no longer flashes "no engine" while the caravan forms.

### Save compatibility

- Safe mid-game; nothing is saved. A trailer already in a caravan as a member is set down unhitched when it arrives: hitch it again.

## [0.303.0] - 2026-11-26 - Draft

A loop tanker pumps out at the drop-off

### Added

- **A tanker pumps its load out at a loop's drop-off by itself** (the owner's word of 26 November 2026). It sets up where it stands and
  pumps into whatever its hose reaches there, as when you set it pumping by hand: plumbing or a pipeline under it, or a tank or vehicle
  beside it set to take the same. It works through each loaded compartment, and once empty it packs up and drives on at once.
- If nothing takes its load, it says so once and keeps pumping until its hour at the stop is up, in case room is made, then packs up
  and drives on. One choice is open on D'thorga Companion's Decisions page: whether it should leave at once instead. A tanker trailer is
  still left to colonists.

## [0.302.1] - 2026-11-26 - Draft

Builders bring materials for vehicle upgrades

### Fixed

- **Builders bring the materials for a vehicle's upgrade themselves**: an upgrade only starts once every material is in the
  vehicle, and only haulers brought them, so construction drones such as the uca, which cannot haul, stood idle beside waiting
  upgrades. Anyone on construction work now brings them too, as builders do for frames; haulers still help, and nothing is carried
  twice.

## [0.302.0] - 2026-11-26 - Draft

Aeroplanes on our flight

### Added

- **Our flight can carry an aeroplane, which never hovers**: an aircraft's flight can now say it cannot hover at all. It takes off
  along a strip, its roll growing with its weight up to its maximum take-off weight, refuses to go over that weight (saying how much
  to shed), lands rolling on a strip of its own length, circles where a helicopter would hold, and refuses hover drops, sling loads,
  the hoist and ropes. Nothing uses it yet: it is the first step of the C-27J Spartan.

## [0.301.2] - 2026-11-26 - Draft

The airdrop's buttons get their own pictures

### Fixed

- **The airdrop's buttons have pictures of their own**: Drop here, Drop low, Load into hold, Unload hold and Airdrop on, and the
  Parachutes storage category no longer borrows the packed parachute's picture. AI-generated (OpenAI's image service), picked by
  the owner. Not yet seen in game.

## [0.301.1] - 2026-11-26 - Draft

The jets are known again after their authors' rename

### Fixed

- **The Harrier, Close Air Support's jets and the Prowler are known as jets again.** Their authors' update of 26 November 2026 gave
  each mod its own copy of the fixed-wing flight code under its own name, so the aim scatter on their guns, and the catch-all jet
  loadout for a jet design no loadout names, found none of them. Both now name all three copies; the four jets D'thorga Vehicles
  names were never affected.

## [0.301.0] - 2026-11-26 - Draft

The last of the test list's mechanics it can see

### Added

- **Seen-in-play notes for nineteen more test rows** (the owner's word, 26 November 2026: "let's do what's left"), the last batch the
  list of rows without evidence called for: a tune ordered away from the rig, the generator set feeding the grid with or without
  anyone aboard and stopping when dry, a tank leaking in flight, low oil calling a service, a service done with kits or raw materials,
  fuel above a smaller tank coming back in containers, a held trailer set down on arrival, a tank run dry, a tanker's hose filling a
  generator, a blind take-off refused or warned of, a bowser set up, loading and unloading, a wreck falling with only its mounts left,
  an autonomous turret's drive standing by, an accessory coming back off, a tank's load spoiling, a route's follower losing and
  hearing its leader, a mechanitor's bandwidth falling short, and an older save's brakes taking their wear at each wheel. Written
  only with the seen-in-play setting on; nothing in play changes.

### Changed

- **Two notes now say which case they saw**, so each test row stands on its own case: grit striking an aircraft's engine says
  whether it was our own flight, Vehicle Framework's or a phase's grit, and a building upgrade's delivered and taken-off notes
  name the upgrade, as its fitted note already did. Nothing in play changes.

## [0.300.0] - 2026-11-26 - Draft

A turbine's compressor gets dirty, and a water wash clears it

### Added

- **A turbine's compressor gets dirty as it runs, and a mechanic washes it with water** (the owner's question of 25 November 2026 about plumbing under the jets, and four cards of 26 November). Dust and grit coat it, faster on rough ground than on paving: at worst it gives 5% less power, so it runs hotter and burns about 2% more fuel. A wash, about 20 litres of water for each engine wherever the vehicle is parked, falls due after about 50 hours of running on paving or 25 on rough ground. The setting Turbine compressors get dirty, on by default, turns it off.
- **Every turbine vehicle has plumbing beneath it when parked with its engine off**, as the wash takes water: the A-10, the Frogfoot, the Cherokee, the helicopters, the Osprey and the Abrams among them, so a pipe run joins them.

### Save compatibility

- Safe to update: turbine vehicles in a save start with clean compressors.

## [0.299.0] - 2026-11-26 - Draft

A loop truck unloads and loads itself at its stops

### Added

- **A truck that tips unloads itself at a loop's drop-off** (the owner's cards of 26 November 2026). Put the drop-off on a bulk bunker or
  a stockpile and it backs up to it and tips; on neither, it tips behind itself. It drives on as soon as it is empty.
- **A Talus with the loading grab loads itself at a loop's pick-up**: it lifts what its Gather what allows within the grab's reach, and
  drives on once loaded. Put the pick-up beside the pile.
- Storage full, or nothing in reach, it says so once and waits out the stop's hour for colonists, as before. Tankers pumping out at the
  drop-off are a later step. Two choices are open on D'thorga Companion's Decisions page: whether the grab should drive about the pick-up,
  and whether only what Gather what allows is tipped.

## [0.298.0] - 2026-11-26 - Draft

Five more mechanics the test list can see

### Added

- **Seen-in-play notes for five more test rows** (the owner's word, 26 November 2026: "let's do what's left"): a condition patched
  in the field, the tipper keeping the rest aboard when the ground behind is full, a vehicle that is no trailer hitched and towed like
  one, every shed load back on after the repair, and a tent or cabin bed slept in without being claimed. Written only with the
  seen-in-play setting on; nothing in play changes.

## [0.297.0] - 2026-11-26 - Draft

Airdrops: a softer end when Combat Extended's CIWS brings a load down, and enemy aircraft for other mods' air defence

### Added

- **A load shot down by Combat Extended's CIWS comes down alive** (the owner's ask of 26 November 2026, with D'thorga Patches 0.44.0):
  where it was hit, its canopy shredded, its people downed, a vehicle landing hard and cargo damaged, rather than everyone inside
  killed. Other skyfallers keep Combat Extended's own end.
- **Enemy aircraft over a map can be named, checked and hit** by other mods' air defence, through D'thorga Patches: InterRim
  Ballistic Missile's CIWS now fires at them.

## [0.296.1] - 2026-11-26 - Draft

Steam locomotives have plumbing beneath them

### Fixed

- **Steam locomotives lay plumbing beneath them when parked** (found while answering the owner's question of 25 November 2026 about the jets). The Frisco and the Tommy draw their boiler water from plumbing, but the check for whether a vehicle takes water read only a fixed figure of litres, and a boiler's water stop sets its litres per locomotive. So a pipe run passes under a parked locomotive now, as under every other vehicle that takes water.

## [0.296.0] - 2026-11-25 - Draft

A picture can turn with a vehicle's turret

### Added

- **A picture slot that follows a turret**: a vehicle's upgrade picture can stand where one of its turrets stands and turn with it,
  for any gun of a list (the owner's card of 25 November 2026: our code draws the gun shield, since Vehicle Framework takes no turret
  that never fires). D'thorga Vehicles' gun shield is the first.

## [0.295.0] - 2026-11-25 - Draft

Twelve more mechanics the test list can see

### Added

- **Seen-in-play notes for twelve more test rows** (the owner's choice by card, 25 November 2026, "in batches"; the second batch):
  the game's log turned back on after its limit, the drill rig leaving a Rimefeller well head, the radiation-line alert raised and a
  dose fetched before the line, a start from a generator set's service lead, a water-drop run with the fires it put out, a patient
  strapped into the litter, Vehicles at Work kept off a refused truck and Go to bay refused, an EMP stalling a vehicle (never a
  design that is never stalled), crude and chemfuel through Rimefeller's pipeline, tank to tank, and a vehicle on a route waiting
  where it is. Written only with the seen-in-play setting on; nothing in play changes.

## [0.294.0] - 2026-11-25 - Draft

Research marked on the fittings window, and tunes after their research

### Changed

- **A fitting, grade or tune your research has not reached says so on its button**: "Needs research" across its foot, as well as
  the project's name when the mouse rests on it (the owner's report of 25 November 2026: a remote control kit waiting for its
  research only looked faded, and read as ready).
- **Tunes need research** (the owner's card of 25 November 2026): every engine and gearing tune but stock after vehicle tuning, the low
  and high boost after turbines too. Going back to stock never needs any. A tune already on a vehicle stays.

## [0.293.0] - 2026-11-25 - Draft

Airdrops: braces, guided parachutes, bundles to de-rig, packers' skill, and air defence that works against them

### Added

- **Parachute ankle braces** (the owner's four follow-ups of 25 November 2026): worn under boots, made at a tailoring bench, they
  divide a jumper's injury risk by 1.84, the study's figure.
- **A guided cargo parachute** after microelectronics: made or repacked at the rigger's table, used before plain cargo parachutes,
  it steers its bundle onto the point whatever the wind.
- **Bundles land strapped in their bag**, marked for a colonist to de-rig with the game's own Open order; the cargo comes out
  beside it.
- **Packed parachutes have a quality** from the packer's Crafting skill, and a new setting, **Packers' skill decides whether
  canopies fail** (off), lets a badly packed one fail: a rough landing on the reserve, or a hard one for cargo and vehicles.
- **The hold's loading area** is drawn in cyan behind the ramp when a carrier with room is selected.
- **Their pictures**, the owner's picks.

### Fixed

- **A hold destroyed with no room for its vehicles** sends them to a depot on the world map; before, they stayed in a holder that
  was gone.
- **An aircraft over a map that is given up** carries on home, or comes down on the world map as a caravan; before, it came down on
  the map as it vanished.
- **Air defence against drops** (the owner's ask): InterRim Ballistic Missile's CIWS now has an effect on parachute loads it
  intercepts (half come down downed, the rest roughly), through D'thorga Patches; under Combat Extended a vehicle under parachutes
  takes 80 hits to bring down, and a downed load lands on the map, never off its top edge.

### Save compatibility

- Safe to add mid-game. Parachutes packed before this have no quality and never fail.

## [0.292.0] - 2026-11-25 - Draft

People use parked vehicles: a fault-read's fixes, visitors making room, chats aboard and defenders in their trucks

### Added

- **Visitors make room for a boarding order** (the owner's follow-up picks of 25 November 2026): order someone into a vehicle full of
  visitors and one climbs out, with a message; a caravan being formed counts their seats as free.
- **A chat aboard**: two or more colonists sitting in a vehicle on a map pass the time talking, with the game's own chit-chat memories
  and social log line.
- **The vehicle's logbook** has a line for the first visit of each kind in a day (the radio, a smoke, a warm-up, a nap, a meal from the
  stores), and a hungry colonist takes food from the 12-volt fridge first.
- **Defenders in their trucks**: at a hostile base you attack, a few of its people are sitting in its parked vehicles, and climb out
  when your people come near, the truck is shot, or a few hours pass. Under the setting People use parked vehicles.

### Fixed

- **Visits survive a save and load**: every visit was dropped at each load, so a napper stopped resting and a visitor rode off when the
  vehicle was driven. Found by a fault-read of 0.289.0, as were the fixes below.
- **No more in-and-out visits**: a colonist who should rest in a bed is no longer sent to sit or nap in a vehicle (a warm-up still is),
  and a visit, like the cab bunk's sleeper, is no longer put out after five idle hours.
- **A warm-up needs the heater running**, not only switched on, and hunger or tiredness brings the visitor out.
- **Visitors keep to proper seats**: never an upgraded gun seat, a reserved seat or a role they cannot fill; they climb out as an
  aircraft takes off; someone you move into the driver's seat is no longer treated as a visitor.
- **Food from the cargo** respects the hunger limits a duty sets, and is eaten from the stack it went into; no nap where a group forbids
  beds (forming a caravan); the warm-up reads the colonist's own air, as the game does.
- **Camping loose ends**: packing up takes each closed room's work; the cab bunk's sleeper may take the bunk's own seat place, and no
  longer counts twice; meals at a night camp with a closed tent no longer take the outdoor food-poisoning chance; another faction's
  hotbox roll is no longer rolled again at each load.

### Save compatibility

- Safe to add mid-game. Before removing it, take visitors out of vehicles by hand.

## [0.291.0] - 2026-11-25 - Draft

Thirteen more mechanics the test list can see

### Added

- **Seen-in-play notes for thirteen test rows that had none** (the owner's choice by card, 25 November 2026, "in batches"): a part's
  grade changed, the depot bay refuelling on its own, drill portions and piped resources, overdrive dropping out (worn or hot), a
  set-up truck refusing to move, worn tread on soft ground, a part fitted at the tuning rig, battery drive and what happens when it
  runs flat, set-up refused (no crew, engine off, on a tow), hitching a set-up vehicle refused, rain, snow and ice taking grip, and
  ammunition cooking off. They are written only with the seen-in-play setting on, and change nothing in play.

## [0.290.0] - 2026-11-25 - Draft

Quiet stages the test list can see in saves

### Added

- **A vehicle stage can be logged without being shown** (the owner's choice by card, 25 November 2026, "logged only, no lamps"): a
  stage marked logged is kept in the vehicle's event log and noted as seen in play, with no inspect line, dashboard lamp, chime or
  report tone; it still marks the vehicle's graphs, as the event log does. The night heater burning, the electric night heater
  drawing and rough ground are logged, so test rows 27, 71 and 31 can be evidenced from saves.

## [0.289.0] - 2026-11-25 - Draft

People use parked vehicles: the radio, a smoke, a warm cab, a nap and the stores, without orders

### Added

- **People use parked vehicles** (the owner's idea and four answers of 25 November 2026): colonists go to the colony's parked vehicles
  by themselves. Bored, they sit in with the radio on or join friends for a hotbox session; hurt by the cold or heat with no safe room,
  they warm up in the cab (the night heater runs for them); tired with no bed, they nap sitting up rather than on the ground. They climb
  out by themselves, and before the vehicle sets off. How it works:
  [the design](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/vehicle-parked-use.md).
- **Food and water from a parked vehicle**: when the map has nothing for them, hungry colonists eat from a vehicle's cargo, as the game
  already lets them eat from a pack animal's packs, and thirsty ones drink from its crew water tank (Dubs Bad Hygiene).
- **Open to the colony**, a switch on each vehicle (on), keeps its stores for the road; **two settings** in Cabs, camps and caravans:
  People use parked vehicles (on) and Visitors may flatten the battery (off: a visitor's radio stops at the start line).

### Fixed

- **Someone asleep in the cab bunk no longer hears the stereo, reads, snacks or smokes**: the game counts a rider as awake, so life
  aboard treated sleepers as awake.

### Save compatibility

- Safe to add mid-game. Before removing it, take visitors out of vehicles by hand, or they stay aboard as riders.

## [0.288.0] - 2026-11-25 - Draft

Parachute airdrops: people, cargo and vehicles from the air, on the wind

### Added

- **Parachute airdrops** (the owner's request and ten answers of 25 November 2026): an aircraft that can drop makes a **Drop pass**
  over a chosen point, letting go upwind so the wind carries everything onto it, or drops from where it hovers (**Drop here**, from its
  drop height or low). People jump first, then cargo in bundles of up to a tonne, then vehicles from its hold, each on its own
  parachute, drifting by the US Army's own drift formula, scaled to the map. How it works:
  [the design](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/airdrop.md).
- **Airdrops from the world map**: "Airdrop on" a map flies there, makes the pass and flies home; on a tile with no map the people
  form a caravan (cargo alone waits at a depot); "Gift by airdrop" drops cargo on a friendly settlement for goodwill.
- **Real parachutes and a rigger's table**: personnel and cargo parachutes and heavy-drop rigs, made, repacked and refurbished at a
  new rigger's table (research: vehicle parts). Every landing leaves a spent canopy or platform to carry home. The figures and
  costs are authored for the owner's review.
- **Landings can hurt**: people at the real T-11 rate (about 5 in 1,000), raised at night, in wind, with heavy kit, on first jumps
  and when dropped low; cargo and vehicles now and then land hard. Each jump goes on a person's record with a thought.
- **A hold for vehicles** (MV5): a vehicle with a hold takes another of yours aboard over its ramp (**Load into hold**, **Unload
  hold**); its crew rides in the passenger seats and its weight counts as load.
- **Wind with a direction**: Combat Extended's when it is on, else one of ours that wanders by the same rule.
- **Paratrooper raids**: under "Raiders arrive by air", an aircraft that can drop brings some raids in by parachute, upwind of open
  ground outside your turrets; with Combat Extended, a CIWS shoots at them as they come down.
- **Three settings** on the Aircraft page, Airdrops section: landings can hurt and damage (on); vehicles may drop with their crew
  inside (off, high risk); other authors' aircraft use D'thorga airdrops, the C-17 (off).
- **Its pictures**, the owner's picks of 25 November 2026: the open canopy, the cargo bundle, the drop platform under a vehicle, the
  three packed items, the spent canopy and platform, and the rigger's table with its four facings, made with a paid image service.

### Save compatibility

- Safe to add mid-game. Removing it mid-drop loses what is falling; land everything first. Parachute items left in a save become
  unknown things if the mod is removed.

## [0.287.0] - 2026-11-25 - Draft

The save says which version of each D'thorga mod was running when

### Added

- **A version ledger in each save** (the owner's choice of 25 November 2026, for testing from saves): at each start of a game, a
  line for every running D'thorga mod whose version changed, with the tick it began. The test tools read it, so an event a vehicle
  saved counts as evidence only for test rows its version could have met. Nothing runs during play; it has no setting.
  How it is used: [test automation](https://github.com/phobos-dthorga/phobos-rimworld/blob/main/docs/development/test-automation.md).

### Save compatibility

- Safe to add mid-game: the first load starts the ledger. A save keeps the few lines if the mod is removed, as it keeps every
  D'thorga Framework record.

## [0.286.2] - 2026-11-25 - Draft

A vehicle's laid-out materials stay at what its work needs

### Fixed

- **Supplies taken out of a vehicle's hold for its work are counted truly** (the owner's report of 25 November 2026). The game counts a stack that merges into one already laid out as nothing moved, so the work kept taking more: the owner's HEMTT laid out 975 steel for five fittings needing about a hundred. The countermeasure magazine's first fill from cargo and the top-up machines' deliveries are counted the same way now.
- **What a vehicle's waiting work cannot use is set down beside it**, not only once all its work is done: cancelling a fitting now sets down what only that fitting needed, even while other work still waits. The surplus already laid out in a save is set down at the vehicle's next look.
- **The Laid out for its work line adds stacks of one kind together**, so it reads "steel x976", not a long run of "steel x75".

## [0.286.1] - 2026-11-25 - Draft

An eased battery charge reaches full

### Fixed

- **A battery charge that eases off near full now reaches full** (the owner's report of 25 November 2026). The battery charging rule gains the last step: when a charger stops at the top, the eased step is taken from its full step, so the level arrives instead of creeping ever closer. D'thorga Patches' mech rechargers use it, which had left mechs waiting on full rechargers. Tested in game through the mech rechargers (owner, 25 November 2026).

## [0.286.0] - 2026-11-25 - Draft

A loop truck charges a low battery at its stops

### Changed

- **A loop truck keeps its engine running at a stop while its battery is low** (the owner's card of 25 November 2026). It still
  switches off while it waits, so colonists refuel and unload it, unless its battery is below a quarter: then the engine runs to charge
  it until it is above half, and its text says so. Both figures are authored, in the remote control rules.

## [0.285.0] - 2026-11-25 - Draft

Our own remote weapon station follows the remote-gun rule on any truck

### Added

- **A marker for a remote weapon station of ours** (for D'thorga Vehicles 0.119.0's station on the Talus and Busbar; the owner's card of
  25 November 2026, "Picture link, or the setting", one rule everywhere). A gun whose Def carries it fires only while a radio station's
  operator has the vehicle's picture, or when "Remote guns fire on their own" is on, whether or not the vehicle has the remote control
  kit; without the Radio Framework, only with the setting. Another author's gun on a vehicle without the kit is unchanged.

## [0.284.0] - 2026-11-25 - Draft

Fixes from the fault-read of 25 November 2026

### Changed

- **A vehicle you have drafted keeps its crew while it burns** (the owner's card of 25 November 2026, fault-read D11), so they can
  drive it out of the fire; they bail out once it is undrafted, or once the fire reaches the crew compartment.
- **People in a walk-in cabin drink from the crew water tank on a map too** (the owner's card, C5), as the seated riders do; they
  already ate from the cargo there.

### Fixed

- **A vehicle on a loop or in a convoy that cannot drive on waits quietly** (fault-read of 25 November 2026, A1). Out of fuel,
  waiting on set-up work or stalled, it used to ask for its engine every second, and every refusal posted a message. Now it says why
  once, waits with its engine off where colonists can refuel it, and drives on by itself once it can; its inspect text says what it
  waits for. A loop vehicle also switches its engine off while it waits at a stop, so it is refuelled and unloaded there as any parked
  vehicle (an agent default).
- **A vehicle whose control kit fails holds, and the player is told** (A4). With its power shed (a flat battery, a short) or its part
  shot away, a vehicle driven from a station, along a route or by a mechanitor stopped at once without a word, then took up its link
  again silently. Now it holds where it stands with a letter saying the kit failed, whatever was chosen for a lost link, keeps its
  buttons so it can be let go, and sends the usual letter when the kit works again. A kit taken off at the workshop still lets the
  vehicle go quietly.
- **Mechanoids come first, as promised** (A3). The linked vehicles' bandwidth was added to the figure the game also uses to allow a new
  mechanoid, a resurrection or a mech capsule, so vehicles could keep mechanoids out. Now only the bandwidth meter counts them; every
  such check sees the mechanoids alone, and the newest linked vehicle loses control when they need the room.
- **A vehicle driven from a station keeps to radio cover with a route kit fitted too** (A2): the cover was asked of the first kit
  fitted, the route's, which has none.
- **Convoys keep their limit and their order** (A5, A6). A leader joining another convoy brings its followers into the count of four,
  and they take the new leader as theirs, so no ring of vehicles can keep itself driving. A follower destroyed or leaving the map now
  closes the gap behind it, where two followers used to make for one place.
- **A loop belongs to its map** (A7): taken to another map, a loop vehicle waits there instead of driving the old map's points, and
  carries on when it is back.
- **A mechlinked vehicle left behind on a closed map frees its mechanitor's bandwidth** (A8), as it could not be reached to unlink.
- **Per-wheel brakes keep their wear on an older save** (E1): on the first load after Framework 0.250.0, every brake but the first came
  back new.
- **A tank trailer's electric pump draws power only while it pushes** (B1): it asked for its 750 W whenever it was not on Hold, full,
  empty or loading, so a shower trailer left on Load ran a tractor's battery down.
- **An emptied tank forgets its last load** (B2): a compartment drained by the showers, a caravan or a towed refuel kept its old
  quality, so clean water pumped in later read as contaminated, and pumped out marked the colony's towers contaminated.
- **Carrying someone into or out of a walk-in cabin works** (C1): the job ended as the person was lifted.
- **A deck-tent or cabin sleeper keeps their own bed** (C3): sleeping in the tent's bed gave up their bed at home.
- **Nobody can go into a hitched vehicle's deck tent** (C2), where they would have been left behind, unfed, when it drove off.
- **A cabin whose vehicle is gone sets its people down** (C4): a vehicle sold, abandoned or killed off a map left them on its inside for
  good. Each hour, such a cabin is emptied onto its last map or your home.
- **Under Combat Extended, blasts crack glass well beyond their own reach again** (D1), as without it.
- **A fire a suppression system put out does not come straight back** (D2), and **tyres smoulder after any fire is put out** (D3), the
  extinguisher's included.
- **Fires left on the map a vehicle came from no longer count** (D4) when D'thorga Patches is not installed: its crew bailed out every
  look and its work was refused.
- **Compression brakes on every heavy diesel** (E2): other authors' heavy trucks and tanks, on our class drivetrains, never had one.
- **Smaller fixes**: the Billy's paste tap no longer raises the "Need food hopper" alert (B3); a set-up shower trailer's water goes back
  into its tank when it leaves (B4); the dump valve closes when its setting is turned off (B5); road refuels keep their fractions (B6);
  food keeps its age through a pump, and a packed paste tap ages (B7); road meals record their ingredients (B8); a bed left standing
  when a caravan leaves is picked up again rather than made anew (C6); nobody asleep reads, snacks or smokes (C7); closing a cabin keeps
  the world map in view (C8); a sleeper belongs to one tent and one bunk (C9); the bunk walk checks once a second (C10); the jamming
  cache lets closed maps go (D5); cracked glass is judged once a rare tick (D6); the spall liner's label is translatable (D7); the
  start-up report's cook-off line (D8); the jamming pod's note only in the air (D9); a shot-away extinguisher bracket no longer reads
  "empty" (D10); a vehicle in the C-17's hold weighs its kilograms (E3); an aircraft does not relight its engines after a load (E4); a
  starved engine counts as out, descents regenerate whatever the fuel setting, and a thrust craft keeps its thrust fittings (E5).

### Save compatibility

- Safe on an existing save. A loop running in a save takes the map it is on as its own at its next look.
- A brake already made new by an earlier load stays new: only a first load from before 0.250.0 keeps the old wear. A colonist who lost
  their bed to a deck tent before this owns none until given one again.

## [0.283.0] - 2026-11-25 - Draft

Tank trailers' electric pump, and emptying the shower trailer's waste tank

### Added

- **Tank trailers need a powered pump to push their load out** (the owner's cards of 25 November 2026). A trailer has no engine: with
  the new Electric pump upgrade fitted (D'thorga Vehicles) it runs off the grid through a conduit touching it where it is parked, off a
  power point it has set out, or off the towing vehicle's battery (a new trailer pump line on that vehicle's Systems tab, about 60 A at
  12 volts, shed early). Without, it works by gravity: it can be filled, and emptied by a pump beside it, but pushes nothing out, and
  its pane says why. Two tanks pass a load only with a pump on one side.
- **A tank trailer may pump while packed** where its Def says so (the shower trailer): its Load, Unload and Hold buttons show while it
  stands, parked or on a hitch whose vehicle has stopped.
- **The shower trailer's waste tank is emptied four ways, set up or not.** It stays beneath the trailer whenever it is parked; plumbed
  to a colony septic tank, treatment plant or outlet it drains into them by itself (300 units an hour); an Empty at button sets when
  colonists empty it into sludge drums (10 to 75 percent, or never); and an Open dump valve button runs it onto the ground as Dubs
  Bad Hygiene's sewage, closing itself when empty.
- **A new setting, "Trailers can dump waste on the ground"**, on by default, in the Vehicle Systems settings under Cabs, camps and
  caravans. Off, the dump valve's button is hidden.

### Compatibility and limits

- **A bowser without the electric pump no longer delivers by itself**, including one already set up on Unload in a save: fit the
  upgrade and give it power. Loading needs no pump. Road top-ups from a towed bowser are unchanged (its tap fills cans by gravity).
- The pump's 750 W and the drain's 300 units an hour are authored figures. The dump valve is a button, not a colonist's job.

### Save compatibility

- Safe on an existing save. A parked shower trailer lays its waste tank at its next look; hitching takes it up with its waste aboard.

## [0.282.0] - 2026-11-25 - Draft

Mechlinked vehicles: a mechanitor drives a vehicle through their bandwidth

### Added

- **A mech control link, a fitting for any vehicle**, after the new research mechlinked vehicles, which follows basic mechtech (the
  owner's cards of 25 November 2026; Biotech). Link the vehicle to one of your mechanitors and they drive it with nobody aboard, within
  their command range, as they command mechanoids. It takes their bandwidth by its size, 1 for a light vehicle, 2 medium, 3 heavy or
  tracked, and the game's own bandwidth meter counts it. Mechanoids come first: when bandwidth runs short, the newest linked vehicle
  loses control first. Out of range, or with its mechanitor down, it does what you chose for a lost link; a mechanitor's death frees it.
- **A new setting, "Mechanitors can drive vehicles"**, on by default, in the Vehicle Systems settings under Remote control, shown only
  with Biotech.

### Compatibility and limits

- The link goes in the control radio bay, so a vehicle takes this or the Radio Framework's remote control kit, not both.
- Loaded only with Biotech. The link and its buttons borrow existing pictures until their own are drawn.

### Save compatibility

- Safe on an existing save. A linked vehicle saves its mechanitor; with the mod removed the link is forgotten and the bandwidth freed.

## [0.281.0] - 2026-11-25 - Draft

Convoys and loops: vehicles that follow a leader or run between two stops by themselves

### Added

- **A route kit, a fitting for any vehicle**, after the new research leader-follower driving (the owner's cards of 25 November 2026).
  With it a vehicle can **follow** a crewed vehicle with nobody aboard, up to four behind one leader, or **run a loop** between a
  pick-up and a drop-off you mark, waiting an hour at each for colonists to load or unload it, with waypoints if you want it to go a
  certain way. If its leader is lost it does what you chose for a lost link, hold by default, and a letter says so. A leader can be
  a truck driven from a radio station.
- **Convoys on the fleet board**: followers are listed under their leader, and the chosen vehicle's pane can add a follower, follow
  another vehicle, leave the convoy or break it up.
- **A new setting, "Vehicles follow a leader and run loops by themselves"**, on by default, in the Vehicle Systems settings under
  Remote control.
- **Every land vehicle has a sensor bar**, the part the route kit goes on.

### Changed

- **The remote control comp remembers what drives a vehicle**: a station, or its route. The "Drive from a station" button stays the
  radio's. Saves from before count as a station's.

### Compatibility and limits

- A vehicle on a loop cannot load or unload itself; colonists do it while it waits.
- The route buttons and the kit borrow existing pictures until their own are drawn.

### Save compatibility

- Safe on an existing save: the new bar is added to vehicles at the next load. A routing vehicle saves its convoy or loop.

## [0.280.1] - 2026-11-25 - Draft

Our own pictures in the walk-in cabin, the tent flap and the ECM pod

### Changed

- **The walk-in cabin has its own furniture pictures**: an olive webbing crew seat with a lap belt, a stretcher litter with a pillow
  and blanket, and a tread-plate floor hatch for the way out, in place of the base game's dining chair, hospital bed and door. The
  litter's pillow is at its head in every facing, as on the game's own beds. Made with generative AI and picked by the owner from
  two tries each (25 November 2026).
- **Billy's field tent has a canvas flap** for its door, sand-coloured with leather straps, in place of the base game's door tinted
  tan; the build menu shows the same picture. Made with generative AI, the owner's pick.
- **The ECM pod fitting has its own icon**: a box of electronics with antenna panels and radome blisters. It had none before. Made
  with generative AI, the owner's pick.

### Fixed

- **The camper bed and the swag lie the right way round**: their pillow and hood were at the foot, so a colonist slept with
  their feet on the pillow. A bed's picture now faces from head to foot as the game's own beds do, in every facing; the swag's
  bunks in cabs and cabins are fixed with it.

### Compatibility and limits

- Safe with a running save; only pictures change. No new settings.

## [0.280.0] - 2026-11-25 - Draft

Remote guns: a gun no seat works waits for the station's picture

### Added

- **A gun that no seat works, on a vehicle with the remote control kit, fires only while a radio station has the vehicle's
  picture**, so an operator can watch what it shoots at (the owner's cards of 25 November 2026). GTek's L-ATV's guns are such guns.
  A vehicle without the kit fires as its maker built it. The vehicle's text now says "orders and picture" or "orders only".
- **A new setting, "Remote guns fire on their own"**, off by default, in the Vehicle Systems settings under Remote control: on, such
  guns fire by themselves with nobody watching.
- **Every land vehicle has a control radio bay**, the part the Radio Framework's remote control kit fitting goes on.

### Compatibility and limits

- Our own remote weapon station is not built yet; the remote guns are other mods' turrets that no seat works.

### Save compatibility

- Safe on an existing save: the new bay is added to vehicles at the next load, and nothing new is saved.

## [0.279.0] - 2026-11-25 - Draft

Vehicles driven from afar keep to radio cover

### Added

- **A vehicle driven from a station prefers a way where its link holds** (the owner's go-ahead of 25 November 2026, the autonomous vehicles record's step 8). It pays more to cross ground where its stations would not reach it, so its route bends round hills, rock and thick walls when the way round is not too much longer. It never refuses an order: sent out of reach, it still goes and loses its link there. The ground covered comes from D'thorga Radio Framework 0.14.0. A setting, on by default: "Vehicles driven from afar keep to radio cover".

### Changed

- **A field run's rows are kept exact for every cost of ours**: the wider way round's stand-down while a row is driven (0.278.1) is now one rule shared with keeping to radio cover. Nothing in play changes.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.278.1] - 2026-11-24 - Draft

A field run's rows stay on their cells

### Fixed

- **A tractor working a row keeps to the row** with the wider way round on. A tractor with an implement on its hitch counts as towing, so the wider way's cost near fences and walls (0.277.0) could have drawn a long row beside a fence a cell away from it, and the implement would have worked the wrong strip. The wider way now stands down while a field run drives a row; the drive to each row's start still takes it. Found by reading the code, not in play.

## [0.278.0] - 2026-11-24 - Draft

Vehicles driven from a station: remote control with nobody aboard

### Added

- **A vehicle can be driven from a radio station with nobody at its wheel**, the third step of the remote control of vehicles the
  owner asked for on 24 November 2026. A vehicle carrying the radio's control kit gets two buttons: "Drive from a station", and what
  it does if its link is lost. Once a station has it, draft it and give it orders as usual. If the link goes, it carries on for ten
  seconds in case the link returns, then holds where it is, comes back toward its station, or finishes its last drive, as chosen for
  it (hold by default); a letter says so, and another when a station has it again. A colonist at the wheel still drives it the
  ordinary way. No vehicle carries the kit yet: the Radio Framework's dev action fits it for a session.
- **A new setting, "Remote control of vehicles by radio"**, on by default, in the Vehicle Systems settings under Remote control. Off,
  no vehicle is driven from a station, and one already driving stops where it is.

### Compatibility and limits

- **Give a vehicle a driver before it joins a caravan**: driving from a station works on the map only, so a vehicle with nobody
  aboard cannot move on the world map.
- Until a later version, no colonist needs to sit at the station: a powered station that serves the vehicle's channel is enough.
- The two buttons borrow existing icons until their own are made.

### Save compatibility

- Safe on an existing save. A vehicle with the kit saves whether it is asked to be driven, its lost-link choice and its state; with
  the mod removed they are ignored.

## [0.277.0] - 2026-11-24 - Draft

A vehicle that tows takes a wider way round

### Added

- **A vehicle towing a trailer takes a wider way round** (the owner's go-ahead of 24 November 2026, after the L-ATV stopped with "The trailer cannot follow"). It keeps away from walls, fences and rock where it can, so the trailer has room to cut the corners behind it, and each route it takes is checked for the whole line behind before it is driven. Where a trailer would run into something, the vehicle looks for another way round, up to three times; if none fits, it says so and sets off anyway. A setting, on by default: "Vehicles that tow take a wider way round". How it works is in the hitches and trailers page of the development docs.

### Compatibility and limits

- **Needs Vehicle Framework's newer path finder**, the one its 1.7 release uses. If Vehicle Framework goes back to its older path finder, towing vehicles route as before, with no errors.
- **The route check is a forecast**: a vehicle that moves into the way after the check, or a path Vehicle Framework changes on its own, can still stop the train as before.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.276.4] - 2026-11-24 - Draft

Send to yard and Take out of yard always go

### Fixed

- **Send to yard and Take out of yard are carried out whatever the bay-trip setting or the Fleet board's switch say** (the owner's card of 24 November 2026, "Your order always goes"). Before, with "Vehicles are taken to a dyno bay for repair by themselves" off, or the vehicle's "Taken to a dyno bay when it needs one" unticked, the order was quietly undone within a few seconds. Only the trips vehicles take by themselves obey them now.

### Save compatibility

- Safe on an existing save. An order now remembers that it was the player's; a trip already under way in an older save counts as automatic, as before.

## [0.276.3] - 2026-11-24 - Draft

Camp lights run on the house battery, and never strand a vehicle without one

### Fixed

- **Camp lights draw on the house battery when one is fitted**, as the fridge and power outlet do, and stop at its cut-off; before, they ran the starting battery flat in about 17 hours even with a house battery (the owner's card of 24 November 2026, "House battery, plus a floor").
- **Without a house battery, camp lights go out before the engine could no longer start**: as the battery's starting power falls to the "barely enough to start" line, the lights switch off, a message says why, and the lights themselves say so when selected. They come back once the engine (or shore power) charges the battery past that line, or a house battery is fitted. The fridge and outlet are left as they were: on the starting battery they still run it down, as the player chooses.

### Save compatibility

- Safe on an existing save: nothing new is saved, and the lights pick the right battery at their next look.

## [0.276.2] - 2026-11-24 - Draft

A trailer on a diagonal no longer stops its tractor beside a wall

### Fixed

- **A towed trailer running down a diagonal keeps going past a wall or fence it does not touch** (the owner's L-ATV and shower trailer, 24 November 2026: "The trailer cannot follow" on a clear south-east drive). A trailer takes a straight box of cells its full length, and as it settled onto a diagonal that box flipped from lying across to standing upright, reaching a cell or more past the trailer's picture into the wall. Within 15 degrees of a diagonal it may now stand either way round, keeping the way it already stands where that fits.

## [0.276.1] - 2026-11-24 - Draft

Three settings move to the cabs and camps page

### Changed

- **Walk-in cabins, Drive through the night and Hotboxing are on the Cabs, camps and caravans page** of the vehicle systems settings (the owner's choice of 24 November 2026), no longer under Flight: Walk-in cabins and Hotboxing under Cabs, Drive through the night under Camps and caravans. Their labels and defaults, and what you had set, stay as they were.

## [0.276.0] - 2026-11-24 - Draft

A vehicle part says what is still to be fitted

### Added

- **A vehicle's Health tab shows work still waiting on a part** (the owner's yes of 24 November 2026, after the A-10's port engine showed its new engine and the starboard engine nothing). In grey beside what the part carries now: "Waiting to fit", "Waiting to take off" or "Waiting for grade", until a mechanic has done it.

## [0.275.0] - 2026-11-24 - Draft

Building upgrades tell the building when they change, and cost less to read

### Added

- For other modders: **a building's comps now hear when an upgrade is fitted or taken off**, through the game's own comp signal
  (CompPhobosBuildingUpgrades.ChangedSignal), so a comp can work its figures out again at once instead of checking every tick. D'thorga
  Radio Framework's new upgrades use it.

### Changed

- **Reading an upgrade's figure no longer walks every fitted upgrade each time**: the figures are kept in a table rebuilt only when an
  upgrade changes. The answers are the same as before; nothing a player sees changes.

## [0.274.1] - 2026-11-24 - Draft

A cancelled order starts afresh

### Changed

- **Calling off an order at a vehicle forgets its unfinished work** (the owner's word of 24 November 2026: "keeping progress on cancel is maybe a bit much"). Cancelling a trailer's or a camp's set-up or pack-up, a hitch, a sling lift or a diagnosis means giving it again starts from nothing, as a cancelled building frame does. Work interrupted by a meal, sleep, a raid or a draft is still picked up where it was left.

## [0.274.0] - 2026-11-24 - Draft

Unfinished work at a vehicle is picked up where it was left

### Added

- For other modders: PhobosResumableVehicleWork, a base for Vehicle Framework work jobs that are picked up where they were left, and ResumableWork in the Framework core, which keeps any job's unfinished work by thing and offers a timed wait that resumes.

### Fixed

- **Work at a vehicle carries on from where it stopped** (the owner's report of 24 November 2026: setting up the Billy began again from nothing every time). Setting up or packing up a trailer or a camp, hitching up, the sling's hook-up, servicing, diagnosing, repairs with supplies, claiming a vehicle and purging a tank all kept their progress only while one job lasted, so a meal, sleep, a raid or a save and load lost it. The set-up step also ended by itself after about half a minute of game time, so a long set-up such as the Billy's could never finish. Now the work left stays with the vehicle, and the next person to take it up carries on.

### Save compatibility

- Safe to add mid-game. Work left unfinished is kept in the save for 20 in-game days after it was last worked on (the owner's choice), then forgotten.

## [0.273.3] - 2026-11-24 - Draft

Vehicles from older saves get their brakes at each wheel

### Fixed

- **Vehicles from saves made before 0.250.0 now gain their brakes at each wheel** (the owner's log of 23 November 2026: about 44 vehicles, from the Bradley and Abrams to the L-ATVs, warned "could not add the part" at every load). Copying the old brake's health raised a vehicle event before the vehicle had finished loading, so the first new brake failed and the rest were never made.

### Save compatibility

- At the first load after this update, each such vehicle gains its missing brakes, each as worn as the single brake it had before. Nothing else changes.

## [0.273.2] - 2026-11-24 - Draft

The game no longer closes when a cook checks the stove's bills

### Fixed

- **The game no longer closes to the desktop when someone checks a stove's bills** (the owner's two crashes of 23 November 2026, a minute or two after loading, mid-raid). A bill that needs a trailer upgrade, such as the fine paste bake, asked itself whether it was allowed, over and over, until the game ran out of room and closed with nothing in its log. The fault has been there since 0.121.0, but it could only happen at a trailer's table until 0.273.0 let that bake run on home stoves too. A new check in the gate refuses the same pattern from now on.

## [0.273.1] - 2026-11-23 - Draft

The exhaust brake gets its own icon

### Fixed

- **The exhaust brake fitting shows its own icon** (the owner's pick of 23 November 2026, night 12's vanilla look, try 11), where it borrowed the turbocharger's picture.

## [0.273.0] - 2026-11-23 - Draft

A building can hold a tank load, and meals made from meals keep their ingredients

### Added

- **A building can keep a store of a tank load** (the owner's nutrient paste batch of 23 November 2026, docs/development/vehicle-nutrient-paste.md, NP4). A tank of ours set to pump out fills the nearest such store within its hose's reach, with what the load was made from; the store spoils by the load's own days. The Billy's paste tap is the first: the game's own paste dispenser, served from its store, hand-pumped.
- **A recipe whose ingredients are meals can pass on what those meals were made from** (NP5), so paste made from human meat is never baked clean. For other modders: PhobosKeepsIngredientsExtension on the recipe.
- For other modders: a trailer-upgrade-gated recipe can also be cooked at home stoves (anywhereElse), and a set-out piece can show another picture with an upgrade (PhobosNodeGraphicExtension).

## [0.272.0] - 2026-11-23 - Draft

Work materials laid out beside the vehicle

### Changed

- **What haulers bring for a vehicle's service, repair or fitting is laid out beside it, not loaded into its cargo** (the owner's report of 23 November 2026: an A-10 refitting its engines filled its 75 kg hold with the two new engines, could take nothing more, and could barely take off). Like Vehicle Framework's own upgrades, the work keeps its materials apart: no cargo room, no weight. Supplies already in the hold that waiting work needs are taken out of it, and leftovers are set down beside the vehicle once no work waits.

### Fixed

- **A part counted in ones is one on any vehicle**: a heavier vehicle's fitting asked for more of every material, so the A-10's new engines each asked for two turbine assemblies. Only bulk materials (steel, plasteel, components) now grow with the vehicle, as upgrades already did.

### Save compatibility

- Safe to update mid-game. Supplies a vehicle already carries for its work still count, and move out of the hold at its next look.

## [0.271.0] - 2026-11-23 - Draft

Food in a tank keeps its ingredients, and a caravan eats from it

### Added

- **A tank keeps what its load was made from** (the owner's wish of 23 November 2026, docs/development/vehicle-nutrient-paste.md, NP1). Drawn from a pipe network whose stores keep ingredients (Vanilla Nutrient Paste Expanded's vats), or from items that have them, a tank takes them with the load; it hands them to the stores it fills and to items it sets down, and carries them through tank-to-tank pumping. Paste made from human meat never comes out clean.
- **A caravan eats from its vehicles' tanks** (NP2). Once its packs and trailers hold nothing anyone can eat, a hungry person eats a meal drawn from a tank holding food that is eaten as items (nutrient paste: one unit a meal, with its ingredients), through the game's own eating; the caravan's days of food count it.

## [0.270.1] - 2026-11-23 - Draft

A trailer sets up over pipes and conduits

### Fixed

- **A trailer or a camp sets up over what lies under the floor** (the owner's report of 23 November 2026: the field kitchen refused, naming underground pipes as in the way). Setting up treated every building on a cell as an obstacle, pipes and power conduits included, though the game lets you build over them. It now follows the game's own rule: only something standing on the ground blocks, and a piece that would replace what is under it is still refused, so nothing of yours is removed.

## [0.270.0] - 2026-11-23 - Draft

Night 12's vehicle sounds

### Added

- **Five vehicle sounds, the owner's picks of 23 November 2026 on the Companion's Picks page**: a drive belt squeals and slaps loose as it snaps; a clutch worn to slipping grinds as the vehicle pulls away; a fitted exhaust brake rumbles as a running diesel stops; a dyno bay's hoist hums and clunks as a mechanic starts work at a vehicle there; and a turbine lit hot by a weak battery coughs and roars. Each is levelled beside one of the game's own sounds and under the D'thorga sounds volume.

## [0.269.0] - 2026-11-23 - Draft

Rain soaks open fields

### Added

- **Rain soaks open fields, as a setting, off by default** (the owner's cards of 23 November 2026, after rain in their colony barely wet the soil). With it on, the ground wetness that rain fills within the hour reaches the soil crops grow in, outdoors only, and only ever helps them. With Dubs Bad Hygiene, its own irrigation is filled as the rain falls (its Rain irrigation option on), and Dubs dries it; without Dubs, or in its lite mode, soaked open ground is up to 1.8 times as fertile (Dubs' own default strength), falling back as the ground dries. Dubs alone needed a day or two of steady rain to soak a field. The setting is under General, Fields; it changes at once, and while it is off its patches are not in the game at all. The design is SL10 of docs/development/farming-soil.md.

### Save compatibility

- Safe to add and remove: nothing new is saved. Dubs Bad Hygiene's irrigation grid saves as before.

### Compatibility and limits

- One figure for each map, as the ground wetness is: a whole map's open fields soak and dry together. The bonus without Dubs (1.8) is in the ground wetness rules Def, patchable in XML.

## [0.268.0] - 2026-11-23 - Draft

Open vehicles: a windscreen alone, and every seat in the open

### Added

- **A windscreen alone, for an open vehicle that keeps one** (the owner's choice of 23 November 2026, for the open-top Humvee). A fourth kind of glass: the vehicle has the glass part though its cab is open, so a hit or a blast can crack or break it; it takes half as much of a cab's hits as glass all round, throws one splinter as it goes (its laminated layer holds the rest) at the open front seats, and takes one laminated pane to re-glaze. Losing it changes nothing about shelter.

### Changed

- **A ground vehicle whose author left every seat out in the open now counts as open** (the owner's rule of the same day), unless a marking on it says otherwise: no cab temperature, no Windows button and no glass of its own. Aircraft are left out, since their open seats sit under a canopy. Of the 93 designs with our systems in the owner's game, only the Humvee has every seat open, and its loadout now says so outright; the rule is for vehicles still to come.
- The glass-gone alert says that a closed cab is open now and that every driver sees less in rain, snow or fog.

## [0.267.0] - 2026-11-23 - Draft

The Logbook, by the day

### Changed

- **The Logbook tab writes each day once, as a heading, with the hour beside each entry** (the owner's choice of 23 November 2026), where every row repeated the date. The newest day comes first, an entry's words have more room, and what went wrong stays red. The world map's Logbook tab reads the same.

## [0.266.1] - 2026-11-23 - Draft

A hot part blames the fire around it, and a save loads clean

### Fixed

- **A part heated by a fire says so** (the owner's fire of 23 November 2026: a parked, burning tanker's brakes "faded badly on the descent", and a burning Su-25 was told to "ease off or land"). Brakes, gearboxes, engines, motors, traction batteries and turbines heat toward the air around them, so a fire cooks them as hard work would; while that air is hotter than any weather (100 C, authored), their messages now name the heat around the vehicle and say to put the fire out or get it clear. What the heat does is unchanged.
- **Vehicles with fittings no longer throw an error while a save loads** (seven did in the owner's log of the same day). Vehicle Framework can ask for a vehicle's speed before its parts are set up, which our fittings could not count; until they are, the figures hold the tunes alone and are worked out again once the vehicle is on the map.

## [0.266.0] - 2026-11-23 - Draft

The Health tab's figures, in columns

### Changed

- **The Health tab puts a condition's figure under the part's own health** (the owner's word of 23 November 2026: the Systems tab's changes, here too). A reading's value or a condition's severity stands in the health column, where it was written into the line, so figures read down one column; the whole vehicle's lines carry theirs at the right edge.
- **A wear row is its reading at the left and what it is coming to at the right**, in its colour, where it was one sentence cut off at the end; **a crew member's row** is who and where at the left and how they are at the right, as the stats above them.

## [0.265.2] - 2026-11-23 - Draft

A runway jet is no longer judged for a hover

### Fixed

- **A jet that cannot land vertically no longer reads cannot hover** (seen by the owner on an A-10, 23 November 2026). The runway jets share the jump jet's flight profile, whose hover is read from the jump jet's own landing gear; an aircraft is now judged for a hover only where it can ever be in one. The A-10, the Su-25 and the EA-6B Prowler lose the Lift for a hover row; the Harrier, helicopters and the Osprey keep it.

## [0.265.1] - 2026-11-23 - Draft

A hitched trailer is drawn on the hitch

### Fixed

- **A hitched trailer is drawn on the hitch** (the owner's report of 23 November 2026: behind the L-ATV, a trailer stood about a tile off it and half a cell to one side). A trailer's place snapped to whole cells, so it stood up to half a cell off along the tow and across it; it is now drawn where the tow puts it, and the short bar drawn between them ends at the trailer's drawbar eye. D'thorga Vehicles 0.113.3 and D'thorga Farming 0.7.9 fix the rest, their trailers' lengths.

## [0.265.0] - 2026-11-23 - Draft

Crew machines: a sleep accelerator in the cab bunk and at camp, a vitals monitor on the litters

### Added

- **A cab bunk with a sleep accelerator** (the owner's choice of 23 November 2026, docs/development/vehicle-crew-machines.md, CM2). A second version of the cab bunk, fitted from a packed sleep accelerator (with Ideology) or our sleep inducer (without), which haulers bring from storage. Its sleeper rests about a third faster and grows a fifth hungrier, on the road or parked, while it has power: the game's machine's 400 W in use, 39.2 A on 12 V. Taking it off gives the machine back.
- **A litter kit with a vitals monitor** (CM5). A second version of the litter kit, fitted from a packed vitals monitor: tending on the litters is 7% better while it draws power, 7.8 A on 12 V.
- **A sleep machine at camp** (CM1). A packed sleep accelerator or sleep inducer in a vehicle's cargo is camp gear: the camp order stands it at a camp bed's head, facing it. The roof tent and camper beds now take machines that speed rest. Without Ideology, the **sleep inducer** is ours, built in the Motor pool tab; its picture is the agent's pick, waiting for the owner's.
- **A building can be a material, packed** (the owner's call for generic code). A fitting, repair or service can name a machine that packs up; it is found, counted, carried and used up packed, and given back packed. For other modders: name the building in the materials list.

### Compatibility and limits

- **The camp sleep machine needs 400 W in use, more than a 12-volt outlet's 300 W**: on a light vehicle, power it from a 24-volt vehicle or a grid. The two new fittings borrow the plain bunk's and litter kit's icons until the night run makes their own.

## [0.264.0] - 2026-11-23 - Draft

One turbine card in the Systems tab

### Changed

- **The Systems tab shows one turbine card, where it showed two** (the owner's choice of 23 November 2026, after asking why). Turbine speed, flight phase, rating, what the engine also drives and the lift for a hover now stand at the foot of the Gas turbine card, in line with its readings; the temperature is no longer given twice, and Engines working shows only where Engines out does not. With the gas turbine system switched off they keep a card of their own.

## [0.263.1] - 2026-11-23 - Draft

A long figure no longer wraps out of its row

### Fixed

- **A word standing where a figure does is shown whole** (seen by the owner, 23 November 2026: the Turbine card's rating, maximum continuous, showed as maximum, a line too high). A row's lone figure now takes the room it needs, where a long one wrapped inside its column.

## [0.263.0] - 2026-11-23 - Draft

The Dashboard's tow, as rows

### Changed

- **The Dashboard tab shows what the vehicle tows as rows** (the owner's word of 23 November 2026), the same ones the Systems tab draws: the towed vehicle with its weight, the whole train in Engineer mode, and while the tow holds it back, what holds it, with the share of its speed it keeps in Operator and Engineer modes. The rest of the Dashboard is gauges, lights and switches, and stays as it is.

## [0.262.0] - 2026-11-23 - Draft

The rest of the Systems tab's cards, as rows

### Changed

- **The Turbine card and the rest of the Engine and drivetrain card read as rows** (the owner's word of 23 November 2026: all the applicable cards). Turbine speed (a bar), temperature, flight phase, rating, engines working, the extra work for bled air and the lift for a hover each take a row; so do the power left in thin air, what is towed and its weight, and the speed the vehicle is held to, with what holds it as a word beside the figure.
- **The Weapons card gives each weapon a row like the loads'**: its name, what it is doing in its colour, and how fast it works against the right edge while it is slowed. Its mount's chip sits under the name, with why it is slow and how it turns beside it.
- **A reading kept part by part lists its parts as a small table** under its row, two to a row with each part's figure at its edge, where it was one sentence; which part is seen to first stays beside the heading.

## [0.261.0] - 2026-11-23 - Draft

The Systems tab's electrical loads, with their figures in a column

### Changed

- **The Systems tab's Electrical loads card puts each running load's amps in a column of its own** (the owner's word of 23 November 2026, to match the engine's rows), against the right edge, with all that are running added up on a last row; both in Engineer mode. A load's state no longer runs off the card: it is cut short, and hovering gives it in full.

## [0.260.0] - 2026-11-23 - Draft

The Systems tab's engine figures, as rows

### Changed

- **The Systems tab's Engine and drivetrain card reads as rows, not sentences** (the owner's choice of 23 November 2026). Engine speed, load (as a bar), shaft power, fuel burned, heat to coolant and mass each take a row, and what the engine also drives is a table, biggest first, with a total.
- **Every driven load shows its own share of the fuel**, where only the alternator's was given before; a load under 0.1 kW shows a second decimal instead of reading 0 kW. An aircraft's turbine card lists its loads the same way.

## [0.259.0] - 2026-11-23 - Draft

The swag and the parts bench link like their counterparts

### Added

- **A swag takes the bedroom furniture a bedroll takes** (the owner's choice of 23 November 2026). Used at home, it links to end tables, dressers, a sleep accelerator and whatever else installed mods give the game's bedroll; its own figures stand.
- **A building linking like another can take facilities by what they do.** PhobosLinksLikeExtension gains onlyStats: only facilities that change one of the listed stats are taken, chosen by their effect, never by name (docs/framework-modding.md). Such a building now notes its first borrowed facility seen linked when it is selected, with no code of its own.

### Balance

- **The vehicle parts bench takes whatever a machining table takes** (the owner's choice of 23 November 2026). With Vanilla Furniture Expanded - Production, two machining cabinets add 10% work speed each beside it, so its best bonus rises from 27% (two tool cabinets and the inspection pit) to 47%; a machining table's best is 32%.

## [0.258.1] - 2026-11-23 - Draft

A part another system claims stays out of the engines

### Fixed

- **A part another of the vehicle's roles claims is no longer also counted among its engines** (with D'thorga Vehicles 0.113.1, the Cherokee): rolling numbered engines up into the engines keeps a part whose name says engine, but not one a loadout gives to another system.

### Changed

- **The exporters' records no longer ship in the mod's folder either** (the owner's word of 23 Nov 2026). The notes saying
  what each picture was cut from moved beside the art records, in the repository's assets folder; nothing a player sees
  changes.

## [0.258.0] - 2026-11-23 - Draft

What the first bindings report found, fixed

### Fixed

- **Every aircraft now has its fuel tanks and landing gear watched** (the first bindings report of 23 November 2026): the aircraft defaults never named them, so on the Mosquito, Louie, Mi-38 and every other aircraft without a loadout naming its own, a hit never holed the tank, side tanks could not place it, and a hard landing wore nothing. Found by name (fuel tanks and cells, landing wheels, skids and gear), never added.
- **A part a vehicle calls its engine stays with the engines** (the same report; a fault in 0.256.0): rolling numbered engines up into "the engines" had dropped the part the thruster craft call Engine; a part whose name says it is an engine now stays, and a cover never joins.

### Added

- **A part added to a design that saves already hold can go last** (late on a loadout's added part), so the parts saved before keep their places. For other mods: one flag beside eachOf.

### Changed

- **Removing the mod: one full list of steps** (the owner's docs rewrite, step 1, 23 Nov 2026). The README now points to the
  player guide's Getting started, Removing a mod, which gathers every step the copies had between them (parks and yards, garages,
  sling wrecks, lost convoys and depots, litters, extra fuel tanks, jump-start kits); the Workshop page names lost convoys, litters
  and kits too. The modding guide no longer says the Framework needs no Harmony: it has needed Harmony since 0.205.0.
- **The art and sound records no longer ship in the mod's folder** (the owner's choice of 23 Nov 2026, in the docs rewrite).
  The notes saying how each picture and sound was made moved to the repository's assets folder, so installing the mod no longer
  copies them into the game's Mods folder; the next install leaves the old copies in its backup. Nothing a player sees changes.

## [0.257.0] - 2026-11-23 - Draft

A building can link like another

### Added

- **A building can take every facility and stat another building has** (for the owner's report of 23 November 2026 that the burn unit bed gave less than a hospital bed). A Def extension, PhobosLinksLikeExtension, names a building; once every mod is loaded, the building takes every facility the named one links to, from any mod, and any stat it lacks, its own figures standing. Both sides are linked, so the facility links in play, not just shows its line. The load line counts what was taken; how to use it is in the modding guide (docs/framework-modding.md).

## [0.256.0] - 2026-11-23 - Draft

The Systems and Health tabs agree: one answer for which parts each system covers

### Fixed

- **The Systems and Health tabs now agree on which parts each system covers, and every warning shows on both** (the owner's report of 23 November 2026 that the two disagreed on many aircraft, and the owner's ask to make how they talk to each other generic, so future additions are picked up). Both read one answer (SystemParts). Numbered roles roll up into their base role, so a twin's or a four-engined aircraft's turbine covers every engine, not whichever one part a generic search took for "the engine" (sometimes a cover). The Health tab knows parts bound by code too (weapon mounts, glass, fire-fighting, the spall liner), hangs each system's warnings on the part the Systems tab lists first for it, and lists the warnings of systems with no part of their own (the cab, the driver, the flight controls) under a new Whole vehicle heading.

### Added

- **A report of what every vehicle was bound to**, written at each start beside the patched-Defs file (VehicleBindings.json), which scripts/vehicle-bindings.py audits for systems with no part, roles bound to covers or doors, and parts no system speaks for. Nothing in play changes.

## [0.255.0] - 2026-11-23 - Draft

Engines placed by their loadout where the design does not say

### Added

- **A loadout can say where each engine sits across the craft** (the owner's yes of 23 November 2026 to bringing the thruster craft in; docs/development/c17-globemaster.md, the fleet audit's follow-ups): engineArms, Engine1 first, read before the parts' own places, for designs whose engine parts each cover the whole body. Lopsided thrust and side tanks read it. For other mods: an optional list on any loadout.

## [0.254.0] - 2026-11-23 - Draft

Four engines by wing, a hold's weight, and the fleet brought in line. Two changes made together in one working tree: the C-17's needs, and the fleet audit that followed.

### Added

- **Lopsided thrust and side tanks take any number of engines** (the owner's card of 23 November 2026: four-engined aircraft by wing; docs/development/c17-globemaster.md): each engine is placed by where its part sits across the aircraft, so an outboard engine out pulls more than an inboard one, and each wing's tank feeds the engines under it; a dry side stops all of them. A twin works as before.
- **Another mod's cargo hold can count as carried weight** (the owner's card of 23 November 2026: count the hold): a loadout's heldMassComps names comps by type, and whatever each holds weighs on the engines, the climb and the fuel. The C-17's hold of vehicles is the first.
- **A twin-engined helicopter turboshaft whose emergency rating opens only with an engine out** (the fleet audit of 23 November 2026), for twins with no figures of their own; the single-engined one keeps its rating at any time.

### Fixed

- **Aircraft on Vehicle Framework's own launch are now judged for grit as they leave and reach the ground** (found in the fleet audit of 23 November 2026; a fault in 0.252.0): such an aircraft is off the map for the whole of its take-off and landing, so it was never judged at either, and instead took a small chance of grit all the time its engines were on. It is now judged once at its launch and once when it is back on the ground, and taxiing throws grit only on the move.

## [0.253.0] - 2026-11-23 - Draft

The purge button's own icon, and five new sounds.

### Changed

- **The Purge the tank button has its own icon**: a tank with its hatch open, a hose spraying clean water in and dirty liquid draining out, in place of the borrowed tank-contents icon. The owner's pick of 23 November 2026.
- **Five new sounds** (the owner's picks of 23 November 2026, from night 11's tries): the vehicle extinguisher's two bursts, in place of the game's own beating-out-a-fire sound; automatic suppression going off behind a panel, which was silent; a hose going into a tank and the tank draining, as a colonist starts to purge it; the window winder, as the windows go down; and glass cracking, as a vehicle's glass cracks. Each is levelled against the nearest game sound and follows the D'thorga sounds volume setting.

## [0.252.0] - 2026-11-23 - Draft

Per-engine realism, round two finished: engines lit in turn, grit in the intakes, and a twin's side tanks. Three changes in one commit, as they share their code.

### Added

- **An aircraft's engines start one after another** (the owner's card of 23 November 2026: game-scaled; docs/development/per-engine-realism.md, step 9): once an aircraft is told to start, each turbine engine takes about six game minutes to light (about four seconds at normal speed; a real start of half a minute would pass in under half a second of play), and it may not take off until all are running; the launch button says how many are. Aircraft whose own flight already spools up before take-off (the jets and attack helicopters on their authors' frameworks) keep their own. A setting, Aircraft engines start one after another, on by default.
- **Grit thrown up from rough ground can strike an aircraft's engines** (step 10; the owner's card: jets and helicopters): taking off, landing, taxiing, lifting off or settling on anything but a floor or water, an aircraft may take a strike that costs an engine 15 % of its health, never below the dust rule's floor. How often depends on its intakes (each loadout's intakeDebris, authored): the Prowler's low carrier intakes the most, the A-10's high nacelles, the Su-25's guarded ones and the Hind's and Black Hawk's particle separators the least. An inlet barrier keeps most of it out.
- **A twin keeps a fuel tank on each side, with a cross-feed** (step 11; the owner's card: an automatic and a manual mode): each engine burns from its own side. A holed tank leaks from one side; with the cross-feed shut that side runs dry, stops leaking and its engine stops, while the other keeps its fuel. Open, both tanks feed both engines and the leak drains them both. A button on the aircraft turns it between automatic (shut until a tank runs dry, then the crew opens it), open and shut, and shows how full each side is. For other mods: sideTanks on a twin's loadout.

### Save compatibility

- Safe. A twin loaded from an older save starts with its fuel even on both sides and its cross-feed on automatic; new save keys hold them from then on.

### Compatibility and limits

- Which side a holed tank is on is drawn at random when the leak starts: the tank part does not say which side was hit.
- Engines lit in turn reach the aircraft on our own flight and on Vehicle Framework's own launch (the Osprey, the Black Hawk, Vanilla Vehicles Expanded's); the others' own frameworks have their own spooling up, which is left as it is.

## [0.251.0] - 2026-11-23 - Draft

Hills go down as well as up.

### Added

- **Hills go down as well as up on the world map** (the owner's choices of 23 November 2026: "Both", brakes that heat and fade, and all four retarders; docs/development/world-elevation-and-descents.md). Every hilly tile used to be a climb. A caravan now climbs for the first half of a hilly tile and descends for the second, with the real slope between the two tiles' heights on top. Going down, the engine is driven: it holds the vehicle back by its friction and by everything it drives, and burns no fuel (a turbine burns its idle).
- **Brakes heat and fade on a long descent**: what the engine cannot hold, the service brakes take, and a new reading, brake temperature, rises with it and falls as they cool, faster on the move. Past about 260 degrees C they fade and the caravan slows until they can hold it; past 400 it crawls and the pads wear fast. A descent also wears the pads by the energy they take. Setting: **Brakes heat and fade on descents**, on.
- **Compression brakes and an exhaust brake**: every diesel of 250 kW or more now has a compression brake built in, holding back about its rated power at high revs, and a new fitting, the **exhaust brake**, gives other diesels about half that. The heavy-duty brakes now warm more slowly, cool faster and wear less on a descent.
- **Electric vehicles put a descent back into the pack**, and diesel-electrics brake into their resistors.

### Save compatibility

- **Safe on a running colony**: the brake temperature starts at the air's and nothing else new is saved.

### Compatibility and limits

- The exhaust brake's picture is the turbocharger's until its own is drawn. Local maps stay level; boats and aircraft are left out.

## [0.250.0] - 2026-11-23 - Draft

Per-engine realism, round two continued: a brake at each wheel, and the smaller ideas

### Added

- **A brake at each wheel** (the owner's card of 23 November 2026; docs/development/per-engine-realism.md, step 7): the brakes our loadouts add are now one part per wheel, each at its own wheel, so a hit there reaches that wheel's brake. Each wheel's brake keeps its own wear: the front axle does more of the stopping and wears about half as fast again as the rear (authored). The gauge shows the worst wheel. New pads go on the most worn axle, both sides together, one pad set an axle; with another axle past its limit, the service falls due again. Heavy-duty brakes now go on an axle as a pair, as tyres do, at 15 steel, 2 components and 3,000 work a wheel (60, 8 and 12,000 on a two-axle vehicle, against 50, 5 and 8,000 before). A design whose author drew its own brake part keeps it. For other mods: eachOf and eachLabel on a loadout's added part.
- **One-engine-out ratings open only with an engine out** (the owner's card of 23 November 2026; per-engine-realism.md, step 8): a turbine rating may be marked engineOutOnly, as a twin helicopter's contingency is, and the engine's control then allows it only while another engine is out. With both engines sound the top is the take-off rating, and asking more runs the engines past their limits. The Framework's generic helicopter turboshaft is left as it was.

### Save compatibility

- Safe, with a step at the first load: each vehicle saved with one brake part gains a brake at every other wheel, each with that part's health, and every wheel's brakes start at the vehicle's one wear figure. Heavy-duty brakes fitted before stay on the first wheel's brake; that axle gains nothing until its other wheel has them too, which the fittings window offers.

### Compatibility and limits

- The brakes still work by the wheels' brakes on average: one wrecked wheel brake no longer stops a vehicle braking at all. A hit on one wheel's brake adds wear shared by all of them, not that wheel alone. Brakes mismatched on an axle cannot be fitted, so their pull to one side is not modelled.

## [0.249.0] - 2026-11-23 - Draft

The engine's loads, the third round: four changes made together in one working tree.

### Changed

- **The air conditioner's compressor is sized to the vehicle** (the owner's go-ahead of 23 November 2026; docs/development/vehicle-engine-loads.md, the third round): it took a heavy truck's 2.6 to 5.6 kW on every vehicle, so a small car's idle fuel more than doubled with it on. It is now scaled by the engine's rated power as a stand-in for the vehicle's size: whole on a heavy truck, about three-fifths on a car, a third on a small vehicle, a fifth more on a tank.
- **An old mechanical diesel needs less electricity to run**: each engine now says how much electricity it needs against a modern electronic one, and D'thorga Vehicles 0.108.1 gives its seven mechanically injected diesels a quarter (the HMMWV, M113, Bradley, M48H, T-54, BMP-1 and Wiesel). Their alternators take less.
- **Headlights dim when the battery carries them**: with the engine off, or when the loads outrun the alternator, they burn at the battery's voltage, as halogen lamps do, about seven-tenths of their light from a full battery and a little over half from a flat one. The pool of light dims and the inspect pane says so.
- **Steering at walking pace, the air compressor and the hydraulic pump take their share**: a new "steering effort" load while turning slowly (about 1 % of the engine, less at speed), the air brakes' compressor still dragging a little with the air full, and an engine-driven hydraulic pump's own drag on the drill rig, survey truck and tipper (the tipper's waiting pump no longer asks a share of its own).

## [0.248.0] - 2026-11-23 - Draft

Per-engine realism, round two: the cards brought in line, and four smaller ideas

### Added

- **A twin jet held straight on one engine burns more fuel** (the owner's card of 23 November 2026; docs/development/per-engine-realism.md, step 5): the rudder held against the pull adds drag, so with one engine out the A-10, Su-25 and Prowler burn 7.5 % more (authored), less with one engine merely weaker. Both the world map's range and the burn on a map count it. The setting Lopsided thrust unsettles twin jets covers it too.

### Changed

- **Any system figure can now be kept part by part** (the owner's card of 23 November 2026; per-engine-realism.md, step 6), in place of the engines' own code from 0.247.0: a quantity marked perPart in its system's XML keeps one figure for each part of a role (or each engine), shares what it gains among them (engines by the work each does, wheel parts by axle, the front axle weighing more where the system says), shows the most worn part on the gauge, restores the most worn part (or its axle) at a service, and breaks it when a stage says mostWornOf. The Systems tab lists each part's figure under the reading. Hot-section life is the first to use it, as before. still covers it.

### Save compatibility

- Safe. Each engine's hot-section life saved by 0.247.0 is taken over at the first look and saved under a new key from then on.

## [0.247.0] - 2026-11-23 - Draft

Per-engine realism: a damaged engine gives less power

### Added

- **A damaged turbine engine gives part of its power, not all or nothing** (the owner's card of 23 November 2026; docs/development/per-engine-realism.md, step 1). Each engine gives its own share by its condition: about half when badly damaged, all of it when sound, nothing once it is out, as before. A shot-up aircraft climbs, cruises and hovers weaker while both engines still run, and its turbine runs hotter for the same work. A setting, Damaged turbine engines give less power, on by default (risk moderate, the agent's grade); off, each engine gives all its power until it stops, as before. The shape and figures are authored.
- **Lopsided thrust unsettles a twin jet** (per-engine realism, step 2): with one engine out, or one weaker than the other, its thrust pulls it sideways and it dodges less fire, by a figure each aircraft's loadout gives (engineOutYaw, 0 by default) times the difference between its engines. Helicopters and the Osprey are left alone: one drive shares their engines' work. No fuel cost: holding it straight is drag, which our vehicles do not model. A setting, Lopsided thrust unsettles twin jets, on by default (risk moderate, the agent's grade).
- **Tyres and heavy-duty springs go on both wheels of an axle together** (per-engine realism, step 3): ordering them on one wheel orders the other, and an axle gains nothing until both its wheels carry them, as mismatched tyres or springs pull a vehicle to one side. Brakes are one part a vehicle here, so they were never mismatched. For other mods: matchedPerAxle beside matchedSet.
- **Each engine of a twin keeps its own hot-section life** (per-engine realism, step 4): the wear the turbine works out is shared by the work each engine does, so one covering for a weak or stopped engine wears faster and a stopped one not at all. The aircraft's figure shows the most worn engine, a worn hot section's breakdowns hit that engine, and an overhaul does that engine alone, one kit each, so a twin can have one engine due and the other fresh. The Systems tab lists each engine's figure. The share by work is authored.

### Save compatibility

- Safe. A vehicle with only one wheel of an axle fitted keeps that fitting; the axle's gain waits for the other wheel. Fit it, and the axle works.
- Safe. A twin's engines each start at the hot-section figure the aircraft had; a new save key holds them from then on. Removing the mod drops them with the rest of its saved state.

## [0.246.0] - 2026-11-23 - Draft

Matched sets: both engines changed together

### Added

- **A fitting can be a matched set**, fitted to every part of its roles together (the owner's report of 23 November 2026: the A-10's new engines went on one engine at a time, and a jet with one engine stronger than the other "wouldn't fly very stable"). Ordering it on one part orders it on all of them, one job and one set of materials each; cancelling or taking it off one does all of them; a part that cannot take it refuses the whole set and says which; and it changes nothing until every part carries it. The fittings window says so in its tip, and a half-done set's row says what it waits for. For other mods: matchedSet in a fitting's XML.

### Save compatibility

- Safe. An aircraft that already had one engine done keeps it; its gain now waits for the other engine, where before it gave half.

## [0.245.0] - 2026-11-23 - Draft

Fire on vehicles, the second round: crews get out, and what a fire leaves behind

### Added

- **Your crews get out of a burning vehicle** (the owner's card of 23 November 2026, FR8 of the fire record): once a burning vehicle of yours has stopped, the people aboard climb out by themselves, as other factions' crews always have, with a message saying so. A driver taking it clear is never pulled out at the wheel, nobody gets out in the air, and a fire a suppression system puts out at once empties nothing. A dead hull that does not burn still waits for your order. New setting **Your crews get out of a burning vehicle** (Vehicle systems settings, Dangers page), on by default.
- **Leaking fuel feeds a vehicle fire** (FR4): a fire wears a vehicle's fuel tank until it leaks, and the leaking fuel of a burning vehicle now catches as a pool of fire on the ground beneath it, any faction's, with a message for yours. The pool spreads by the game's own rules, can set the vehicle alight again after an extinguisher, and reaches people and other vehicles near; each pool takes fuel from the tank. New setting **Leaking fuel feeds a vehicle fire** (Dangers page), **off by default** as a high risk.
- **Burnt tyres can light again, and burning tyres can burst** (FR11): once a fire has reached a wheeled vehicle's tyres and been put out, the rubber smoulders for about two game hours and may catch again, unless rain falls on it; and a burning tyre may burst, a small blast hurting anyone within about two cells, the tyre gone. Tracked vehicles have no tyres. Two new settings (Dangers page): **Burnt tyres can light again**, on by default, and **Burning tyres can burst**, **off by default** as a high risk.

### Changed

- **One check for a tracked design**: the fittings and the burning tyres read it from one place.

### Fixed

- **A cab with its glass gone takes a fire's heat faster** (FR12): an open cab only met the outside air faster, so in a fire it ran cooler than a sealed one. Now the fire comes in through the empty frames as freely as the air does: the cab reaches the same heat, about 40 °C above the air at full fire, nine times as fast. It follows the **Vehicles have glass** setting.

### Changed

- **A vehicle that dies burning leaves a burnt-out hull** (FR13): its name says so, and taken apart it gives half the salvaged parts an ordinary hull does, its rubber, wiring and seals gone. It follows the **Destroyed vehicles leave a hull** setting.

## [0.244.0] - 2026-11-23 - Draft

One extension for what other authors' vehicles carry

### Added

- **Other authors' vehicles can carry a spall liner** (the owner's go of 23 November 2026): a vehicle a patch marks as lined, one source per vehicle, has the spall liner with Combat Extended, born whole; it wears and is re-lined with liner panels as our trucks' liners are.
- **Other authors' armoured vehicles have armoured glass** where their loadout says ordinary glass: the same armour test that offers them fire suppression.

### Changed

- **One extension for suppression, the spall liner and the glass**: what another author's vehicle carries is marked in one place. The glass-only extension of 0.238.0, which nothing used, is folded into it.

## [0.243.1] - 2026-11-23 - Draft

A dev action to see why something is not topped up

### Added

- **Framework: why isn't this topped up?** (dev mode; the owner's report of 23 November 2026 that an aircraft's chaff and flares were never refilled): select a building, mechanoid or vehicle that should be topped up and run it; the log lists every step the game and our work giver take before a hauler brings it material, in their order, with the first that says no (the setting, what it wants, the work giver's list, forbidden or outside the hauler's allowed area, reach, material to fetch). Reads only.

## [0.243.0] - 2026-11-23 - Draft

The engine feels what it drives.

### Changed

- **The alternator loads the engine at its true size** (the owner's report of 23 November 2026, that it put no felt strain on the engine; docs/development/vehicle-engine-loads.md, the second round). It is priced at its charging voltage (14 V on a 12 V vehicle, 28 V on a 24 V one), drags a little whenever it turns, and now carries the engine's own electronics: a new standing load, "engine electronics and instruments", in place of "ignition and instruments", about 15 A on a car's engine and scaled by engine size, so a dirtbike's are a third of a car's. That standing part is counted in the vehicle author's fuel rate, so a cruise with nothing switched on burns what it did; idling, and everything switched on, costs more than before.
- **A standing engine idles faster under its loads**, as a real engine's control does: up to a fifth faster as what it drives grows (about a tenth with a heavy truck's air conditioner on), burning a little more and charging the battery better. A turbine keeps its own idle.
- **The Systems tab says what the loads cost in fuel**: the line naming what the engine drives now ends with the share of the fuel they take, and the alternator's own share.
- **Light vehicles have a small engine's alternator**, 45 A in place of a car's 65 A: the dirtbike, the Charley, the Frog and Vanilla Vehicles Expanded's Prowler.

### Fixed

- **Heating the cab takes heat from the engine**: the heater core drew warmth from coolant without cooling it. It now takes 5 kW at full heat on a car and 8 on a heavy vehicle, nothing from cold coolant and less as the cab warms, so in deep cold an idling engine with its heater on warms slowly.
- **The tipper's hydraulics burn fuel**: tipping and the loading grab heated the engine as if at half power and burned nothing. The hoist now takes about an eighth of the engine while it raises a load, the grab 8 % while it lifts and the pump 1 % while either waits; heat, engine speed and, with fuel following engine load, fuel follow that.
- **An electric vehicle's lights and electrics draw on its drive battery**: its converter fed them for nothing, though its heaters drew on the pack. It now takes what it gives them from the pack, and the fuel line names "the lights and electrics". Row 393.

### Save compatibility

- **Safe on a running colony**: nothing new is saved. A patch that set the tipper's old engine demand still loads; the figure is no longer read.

### Compatibility and limits

- The engine electronics' figure assumes a modern fuel-injected engine on every vehicle; an old mechanical diesel draws less. The figures marked authored in the record are to tune in play.

## [0.242.0] - 2026-11-23 - Draft

Buttons that send someone

### Added

- **Jump-start, Purge the tank and Claim buttons send the nearest free colonist** (the owner's choice of 23 November 2026, after the extinguisher's button did): on a vehicle that won't start, an empty tank that needs purging, and another faction's vehicle that can be claimed. The right-click still sends the colonist you choose; a button says why when nobody can go. One helper in the Framework core does the finding, for any later button whose work needs a person.

## [0.241.0] - 2026-11-23 - Draft

Fighting fires on vehicles

### Added

- **Fires on vehicles start in a place and spread** (docs/development/vehicle-fire.md, FR10; the owner's answers of 23 November 2026): in the engine bay, the crew compartment or the running gear, from the part hit just before the fire caught, and from the running gear into the engine bay and the engine bay into the crew compartment as they burn.
- **A vehicle extinguisher**: three charges, fitted in Fittings and tunes after Firefoam research. Use the extinguisher sends someone aboard, or the nearest free colonist; a right-click chooses who. A mechanic refills it at the vehicle with an extinguisher refill from the parts bench.
- **Automatic fire suppression**: an engine bay's and a crew compartment's system each put out a fire in their own part of the vehicle by themselves, once, then are spent until a mechanic recharges them with a suppressant bottle. Our trucks take them as upgrades (D'thorga Vehicles 0.107.0); another author's armoured vehicle takes them as fittings. A Fire protection spent alert names vehicles that need a recharge or a refill.
- **Three new items at the vehicle parts bench**: the vehicle extinguisher, the extinguisher refill and the suppressant bottle.

### Save compatibility

- Safe to add mid-game: every vehicle gets an extinguisher bracket and, where it can take them, its suppression parts at the next load.

## [0.240.0] - 2026-11-23 - Draft

Drones come home, and their wrecks are carried back.

### Added

- **Drones are called home while they can still get there** (the owner's report of 23 November 2026: drone bays "very rarely topped-up", and drone wrecks "littered all over the place"; docs/development/drone-recall-design.md). A drone that walks home gives its platform back the steel it was made from; one whose power cell runs flat on the way dies there and gives nothing back. In the owner's save every platform set to deploy by itself was nearly empty, and ten of ten recent wrecks had died of a flat cell, because their own mod calls them home at two hours of power however far away they are. Now a drone is also called home as soon as its power would barely cover the walk back, priced along its real path with half as much again to spare, through its own mod's call. Drafted drones are left alone. Which drones is said in data, a new PhobosRecallDef, so other mods can name theirs. Setting: **Call drones home while they can still get there**, on.
- **Drone wrecks are carried home**: haulers take a drone's wreck to its own platform, or to the nearest one with room that holds the same material, before it would go to a stockpile. The platform takes it apart and keeps what the wreck yields when butchered (25 steel for a trashpan, 30 for a uca); what does not fit is set down beside it. Setting: **Carry drone wrecks home**, on.

### Fixed

- **Topping up no longer stands back while a drone walks home**: a returning drone holds its platform for the whole walk, and haulers that asked to hold the platform too were turned away all that while. Only a mechanoid is now held while it is topped up; two haulers still never bring the same steel.

### Changed

- **Topping up brings full loads, sooner**: a hauler gathers up to a full stack from several smaller ones, as the game's own hauling to a container does, instead of the nearest single stack (17 or 20 steel at a time were seen), and the work now comes just after refuelling in hauling, where before it waited behind nearly every other hauling job.

### Save compatibility

- **Safe to add to a running colony and to remove**: nothing new is saved but a count kept by a hauler on a topping-up job. Wrecks already lying about are carried home from the first look.

### Compatibility and limits

- Why some drones died a cell or two from home with two hours of warning, and why one walked far slower than its speed, was not found; the padding is meant to cover it, and a look at the running game comes first if drones still die close to home.

## [0.238.2] - 2026-11-23 - Draft

The camp table is back.

### Fixed

- **The camp table loads again**: since it was added in 0.223.0 the game dropped the camp table at startup, with an error in the log, because the way it was marked as a place to gather and eat named something the game has no such thing as. It is now written the way the game's own tables are, so the camp sets out its table again, with its stools beside it, and people eat sitting down at it (found in the owner's log of 23 November 2026).

## [0.238.1] - 2026-11-23 - Draft

The camp's pictures and the fuel pump lose a pale rim.

### Fixed

- **The camp's pictures and the fuel pump have clean edges**: the Set up camp and Pack up camp buttons, the awning pole and roll, the roof tent and its kit, the swag and the fuel pump showed a thin pale line just outside their dark outline, most plainly on dark ground. Drawn again from the same pictures without it (the owner spotted it, 23 November 2026). The drawings themselves are unchanged.

## [0.238.0] - 2026-11-23 - Draft

Vehicles have glass

### Added

- **Every closed-cab vehicle has glass, which cracks and breaks** (the owner's answers of 22 November 2026, docs/development/vehicle-glass.md, VG1 to VG4, VG7, VG10, VG11). One part, any mod's vehicle, born whole and never counted toward the vehicle's destruction: a windscreen and windows, armoured glass once the armoured cab is fitted, or vision blocks on a tracked vehicle; another mod's design may say which in its XML, or that it has none. Hits on the cab crack it, armoured glass and vision blocks far less readily; explosions break it out to two and a half times their own radius, with or without Combat Extended; fire cracks it; and a strike breaks it well beyond where it harms anything else.
- **Glass gone, the cab is open**: within the hour it takes the weather's temperature, smoke clears from it as with the windows down, and the Windows button says there is nothing to wind up.
- **Re-glazing, never a free mend**: a mechanic re-glazes cracked or broken glass with the glass chain's goods loaded into the cargo, by the share missing: a laminated pane for the windscreen and glass panes for the side windows, armoured panes for armoured glass, vision blocks for a tank.
- **Breaking glass cuts the people behind it** (VG5, the owner's choice: with the glass, behind its own setting, on): ordinary glass throws a splinter at each person in a seat behind it when it cracks badly and two when it goes, and now and then one finds an eye; armoured glass and vision blocks throw one only when they go. Cuts, so goggles, helmets and armour stop them by the game's own rule. Seats out in the open are not behind the glass. A logbook line names who was cut.
- **The driver's view** (VG6): with cracked glass the driver slows to three quarters in the dark, rain, snow or fog, and to nine tenths otherwise; with the glass gone, to four fifths in rain, snow or fog only; a tank with its vision blocks cracked to 85 %, gone to 60 %, the driver head-out. Never a rolled crash.
- **An aircraft's canopy** (VG13): cracked or gone, a pressurised cabin holds no pressure, so above the height where people need oxygen the aircraft flies low unless the cabin oxygen fitting or the crew's oxygen sets cover everyone, as an unpressurised aircraft does.
- **Seen where it matters**: the glass's kind and state on the Health tab, an alert naming vehicles whose glass is gone, and the logbook. A setting, Vehicles' glass cracks and breaks, on by default. Dev action: Vehicle systems: crack or break the glass of selected vehicles.

### Changed

- **The spall liner and the glass share one rule**: parts mended only with their own goods are never mended for free, graded or replaced as destroyed parts, and are left out of a vehicle's overall health.

### Save compatibility

- **Safe on a running colony**: every closed-cab vehicle gains its glass whole at the next load. Removing the mod drops the part with the rest of ours.

### Compatibility and limits

- The cracked-glass pictures on our own vehicles are to be made, a pilot first. Cab air (gas and fallout through broken glass) waits for its own model.

## [0.237.1] - 2026-11-23 - Draft

The Windows down switch has its own icon.

### Changed

- **The Windows down switch has its own icon**: a cab door with its window open and smoke pouring out, in place of the plain switch picture it borrowed. Picked by the owner.

## [0.237.0] - 2026-11-23 - Draft

The glass chain

### Added

- **A real glass chain, for our vehicles' glass** (the owner's answers of 22 November 2026, docs/development/vehicle-glass.md, VG8). Crush sandstone into **glass sand** at the stonecutter's table; boil **potash** from wood at a stove (or, with Vanilla Cooking Expanded, **soda ash** from its salt and limestone); melt a **glass pane** at the game's electric smelter from seven glass sand, two potash or soda ash and two limestone blocks, as real window glass is about 72 % silica, 14 % alkali and 9 % lime. At the machining table: **plastic film** from chemfuel, **laminated panes** (two panes and a film: a windscreen), **armoured panes** (four panes and three films) and **vision blocks** (film and steel). Yields and work are authored for play; real potash takes far more wood. The vehicle glass that uses them comes next; until then they have no use. Pictures: the owner's picks.

## [0.236.1] - 2026-11-23 - Draft

Their own icons for the cab bunk, night driving, meal halts, the trailer cold box and the deck tent.

### Changed

- **Five buttons and fittings have their own icons** in place of the plain switch picture they borrowed: the cab bunk (a bunk with a folded blanket), Drive through the night (a moon over a road), Meal halts (a kettle beside a stop sign), the trailer cold box (an open cooler full of ice) and the deck tent (a tent with a lamp in its doorway). Made on our own style model and picked by the owner. The Windows down switch keeps the switch picture until its redraw is picked.

## [0.236.0] - 2026-11-22 - Draft

The limits of the camp and caravan work, followed up

### Added

- **Reading aboard teaches what the book teaches.** A rider reading a book in a vehicle now gains its skill or research, at their reading speed, as reading at home does, as well as the recreation. A book that would give a quest is read for pleasure only aboard.
- **Life aboard goes on in flight too**: people in an aircraft between places drink, read and have their treats, and hear its stereo, as on the ground. Food for a walk-in cabin's people in flight already worked. Row 364.
- **The camp tells the vehicle which side its gear is on**, so D'thorga Vehicles can draw a rolled awning on the side the camp is pitched, and a rear tent packed on the roof (D'thorga Vehicles 0.105.0). Row 366.

### Fixed

- **The window for forming a caravan counts the food in the trailers it takes.** A trailer hitched behind a chosen vehicle goes too, and its cargo's food now adds to the days of food shown. Row 365.
- **Planning a route and forming a caravan show the road's time when driving through the night is on**, as a caravan already on the road does. They have no crew to look at yet, so they show the time for a caravan with someone to take over in every vehicle. Row 365.

## [0.235.0] - 2026-11-22 - Draft

The fold-out camper, roomy or compact

### Added

- **The camper kit fits two ways too: roomy or compact** (the owner, 22 November 2026: "a roomy and non-roomy of these both too", as the deck tent). One kit; the fittings window offers **fold-out camper, compact** (as it was, 90 kg) and **fold-out camper, roomy** (110 kg, slower to fit, a little more cloth and steel), whose two double beds are comfier (90% against 80%). Taking either off gives the kit back.

## [0.234.0] - 2026-11-22 - Draft

The deck tent, roomy or light; the owner's picks for the camp pictures

### Added

- **The deck tent kit fits two ways: roomy or light** (the owner's choice of 22 November 2026, "keep both ... with slightly different qualities"). One kit, made as before; the fittings window now offers **deck tent, light** (the tent as it was, 30 kg) and **deck tent, roomy** (40 kg, slower to fit, a little more cloth and steel): its fuller canvas keeps the air 2 degrees warmer and its beds are comfier. Taking either off gives the kit back.

### Changed

- **The camp lantern's picture is the owner's pick** (the other of the two bought). The camp light's, the crew water tank kit's, the stereo kit's and the reading light kit's were picked as shipped.

## [0.233.0] - 2026-11-22 - Draft

Life aboard, and hotboxing

### Added

- **Life aboard: people riding in a vehicle now pass the time** (the owner's go of 22 November 2026). Nobody aboard a vehicle on a map could do anything before. Now, every few seconds, riders who are not driving drink from the crew water tank when thirsty (with Dubs Bad Hygiene), read a book from the cargo or their packs, or have a treat such as a cup of tea; on the road too, apart from the drink, which the caravan already gives. A driver does none of it.
- **A cab stereo and a cab reading light**, made from kits at the vehicle parts bench after vehicle electrics research and fitted in a new stereo slot and cab light mount. The stereo gives everyone aboard, the driver too, a little recreation while it plays (about 1 amp); the reading light lets riders read after dark (a third of an amp). Each has its own switch on the vehicle. Row 355.
- **Hotboxing** (designed 12 November 2026 with the owner's answers; built now with life aboard, as the owner chose). A rider whose drug policy allows a smoked drug lights up aboard: when it is scheduled, or for recreation when they are bored. In a closed cab with its windows up the others aboard get a share of the high and remember it, "hotboxed" (good) or "hotboxed against my will" (bad, for anyone against drugs, and always for a hard drug's smoke); smoke drifts from the vehicle while it lasts. A high driver drives slower and harder on the vehicle, through the driver rules already in place. Now and then another faction's driver arrives high.
- **A Windows down switch on closed-cab land vehicles.** Down, smoke clears fast and is mostly kept by whoever is smoking, but the cab's warmth or cool is lost three times as fast. Its button shows our switch picture until its own icon is made. Row 356.
- **A new setting, Hotboxing**, in the vehicle settings beside Drive through the night, **on** by default: riders may smoke aboard and share it in a closed cab. Off, nobody smokes aboard except by the game's own caravan drug schedule, and nobody shares it.

## [0.232.0] - 2026-11-22 - Draft

The crew water tank, and washing at camp

### Added

- **A crew water tank for any land vehicle, with Dubs Bad Hygiene** (the owner's go of 22 November 2026). A 120-litre tank made from a kit and fitted in a new water tank bay in the cargo space. On the road the crew drink and wash from it. Parked with the engine off it stands in the plumbing beneath the vehicle, so plumbing or a water bowser beside it fills it, and it never fills by itself. The water weighs what it holds, taken from the cargo capacity; a message says when it is down to a quarter, and the Fleet board shows it.
- **Dubs Bad Hygiene's basin and simple shower can be camp gear.** Uninstall them into a vehicle's cargo and the camp sets them out with the rest; with a crew water tank fitted, the pipes laid beneath the vehicle reach under the whole camp, so they draw from the tank. They are Dubs' own: a shower takes Dubs' 65 litres and is cold, as Dubs' showers are with no hot water tank on their pipes.

### Balance

- **The crew water tank holds 120 litres, not the 60 the design first said**: one of Dubs' showers takes 65 litres, so a 60-litre tank could never run one. Authored, for the owner to revise.

## [0.231.0] - 2026-11-22 - Draft

Camp lights

### Added

- **Two camp lights: a camp lantern and a 12-volt camp light** (the owner's choice of 22 November 2026, "both"), built in the Architect (D'thorga, Motor pool) after vehicle parts research and carried packed in a vehicle's cargo; the camp sets them out with the rest of its gear. Both light themselves at dusk and go out at dawn. The lantern burns about one chemfuel a night, only while lit, needs no vehicle and gives off a little warmth. The 12-volt light runs from its vehicle's battery, about 10 watts each, as a new switch on the vehicle, Camp lights; it goes dark when that is switched off or the battery is flat, and has no power if set down away from a camp. Their pictures are bought and still wait for the owner's pick.

## [0.230.0] - 2026-11-22 - Draft

Walk-in cabins take their vehicle's cab air and feed their people; life on the road in the logbook and the Fleet board

### Added

- **Life on the road goes in the vehicle's logbook.** Making camp, each night driven through and who was at the wheel, each change of driver, the meals cooked on the road (on the move, at a meal halt or at the night's camp), the water tanks running dry, the water heater running out of chemfuel, and the deck tent's sleepers woken by danger. A convoy's entries go in its first vehicle's logbook.
- **The Fleet board says when a convoy is camped for the night, halted for a meal or driving through the night, when a vehicle's camp is pitched, and when a convoy has less than a day of food.** The board also has its own key, in Options, Keyboard, main tabs ("toggle fleet tab"), with no key set at first, so pick one there.

### Fixed

- **A walk-in cabin is as warm or cold as its vehicle's cab.** The Osprey's cabin was held at 21 degrees whatever the weather or the cab's heater did. It now takes the temperature of the vehicle's cab, so its heater and air conditioning matter, and a cabin left with the engine off in the snow grows cold. A vehicle with no cab heating of ours keeps the 21 degrees.
- **People in a walk-in cabin eat from the vehicle's cargo.** Nobody inside could reach food, so a patient in a litter, or anyone in a long flight, went hungry. Anyone hungry inside now eats the best food in the vehicle's cargo they can eat, as a caravan's people eat from its packs.

## [0.229.0] - 2026-11-22 - Draft

Where a radiation dose goes

### Added

- **For modders: Phobos.Framework.Health.RadiationDoses**, where a source gives a whole-body radiation dose in grays, and D'thorga Medical's radiation model (0.21.0) takes it. D'thorga Patches' nuclear strike is the first source; with no model registered, or the model switched off, a source falls back to its own route. Nothing changes in play by itself.

## [0.228.0] - 2026-11-22 - Draft

Loose ends of the camps, trailers and caravans, tidied

### Fixed

- **A caravan's days of food count the food it tows.** Its people already ate from a towed trailer's cargo, but the days of food on the caravan's card, the days until it rots and the low-food warning still read only the caravan's own packs, so a caravan with a full trailer was told it was starving. They now count the towed cargo too, by the game's own sums. The window for forming a caravan still counts only what is loaded into the vehicles themselves.
- **A caravan that drives through the night shows when it really arrives.** With Drive through the night on, its time to the destination still added every night at rest, so it arrived well before the time it showed. While its own switch is on and every vehicle carries someone who can take the wheel from the driver, the time now counts the road only. Without a relief in any one vehicle, it keeps the nights, as the caravan will stop when that driver tires. Planning a route, and the window for forming a caravan, still count the nights.
- **A shower on the road is hot only while the water heater has chemfuel.** With Dubs Bad Hygiene, a caravan with the shower trailer along showered with hot water for nothing. Each shower now burns a quarter of a unit of chemfuel from the trailer's packed water heater (a full heater gives a hundred showers); a hot shower helps someone suffering from the cold, as at home. With the heater dry the showers are cold, people remember it as at home, and a message says so once. Fill the heater while it is set out.

## [0.227.0] - 2026-11-22 - Draft

The Busbar's ground jammer

### Added

- **A ground jammer for the Busbar generator set** (with D'thorga Vehicles 0.100.0, its jammer mast upgrade; the owner's choice of 22 November 2026): while the set is set up and running, the mast jams within 18 cells, and inside that field other factions' vehicles lose their radar and warning receiver, as inside the EA-6B Prowler's. It takes 800 W off the top of the generator's 2,000 W, before any service lead and the grid, and burns fuel for it; with less than that to give, the mast falls silent. Its inspect line says which. A jamming fitting widens its field too. Figures authored.

## [0.226.0] - 2026-11-22 - Draft

A self-protection jamming pod for any aircraft

### Added

- **A self-protection jamming pod for any aircraft** (the owner's choice of 22 November 2026, built on the EA-6B Prowler's jamming): a fitting on a new pod pylon on every aircraft, from steel, components and an advanced component (150 kg). It answers the radars that aim guns at the aircraft with false echoes: automated turrets miss 30 % of their shots at it on a map, on top of any dodge it already has, and air defences on the way to a place hit it 0.8 as often and take 1.4 times as long to lock on. Guns aimed by eye are not fooled. It draws 15 A while fitted. All figures authored.

### Compatibility and limits

- Its icon is still to be drawn.

## [0.225.0] - 2026-11-22 - Draft

Jamming fields blind other factions' radar

### Added

- **Jamming fields blind other factions' radar and warning receivers** (the owner's choice of 22 November 2026): inside a jamming field of a faction hostile to it, a vehicle's radar shows only noise and its warning receiver is swamped, so its aim by radar in rain and at night, its warning of attack and its dodge's warning go with them until it leaves. Night sights and autopilots are left alone, as a radar jammer would leave them; the list is a figure in the rules file. Any faction both ways: your jamming jet blinds raiders' aircraft as theirs blinds yours. The player is told once when a vehicle of theirs is jammed. The EA-6B Prowler's fields count (with D'thorga Patches); other jammers can register theirs.

## [0.224.0] - 2026-11-22 - Draft

A fitting can widen a vehicle's jamming

### Added

- **A fitting can widen a vehicle's electronic jamming** (for the EA-6B Prowler's ICAP upgrades, the owner's choice of 22 November 2026): a figure on a fitting, read while its part stands, that a jamming field multiplies by. Several such fittings multiply. Nothing uses it on its own; D'thorga Vehicles' ICAP suites and D'thorga Patches' hook on the Prowler do.

## [0.223.0] - 2026-11-22 - Draft

The camp's kitchen box, table and stools, and the tents' own pictures

### Added

- **The kitchen box, the camp table and the camp stool** (the owner's choices of 22 November 2026), built in the Architect (D'thorga, Motor pool) after vehicle parts research and carried packed in a vehicle's cargo; the camp sets them out with the rest of its gear. The kitchen box cooks what a stove cooks and, with Vanilla Brewing Expanded - Coffees and Teas, that mod's teas and coffees, burning chemfuel or wood while it cooks; its cook's spot is kept clear. The stools are set beside the table, facing it, up to four, so people sit down to eat. Packed in a caravan's cargo, the kitchen box lets its cooks make meals on the road, up to 8 each a night (the Billy makes 20, and is used first where there is one).

### Changed

- **The five tent kits, the camper bed and the camp heater have pictures of their own**, bought at the owner's word and picked by the owner, in place of our nearest pictures and the game's heater. The kits' fittings show them too.

## [0.222.0] - 2026-11-22 - Draft

Idle buildings use less power, and lights in empty rooms go dark

### Added

- **Idle buildings use less power, and lights in empty rooms go dark** (the owner's choices of 22 November 2026, in place of LightsOut and Turn It On and Off - RePowered, which took about a tenth of every tick each on the owner's colony). A workbench, research bench, television, turret, hydroponics basin, monitor or powered door draws its full power only while it is in use, and 10% of it while idle; an indoor light goes dark when no one awake is in its room and comes on when someone walks in, drawing nothing while dark. Outdoor lights and sun lamps are left alone. Buildings from other mods join in by what they are, not their names. Each map checks once a second of game time, with no work in between and no patch on the game. New settings under General, Standby power: **Idle buildings use less power** (on by default), a switch for each kind (on), **Animals turn the lights on** (off), and **Power on standby** (10%). For modders: PhobosStandbyExtension.

### Compatibility and limits

- **Standby power stands down by itself while LightsOut or Turn It On and Off - RePowered is active**, as all three would set the same buildings' power; the settings page and the load line say so. A building whose power another mod sets by its own rule is left alone.
- A workbench worked by a machine with no colonist at it would stay on standby while it works.

### Save compatibility

- Safe to add to and remove from a colony: nothing is saved, and the game sets every building's power from its Def again when a map loads.

## [0.221.0] - 2026-11-22 - Draft

Fire burns a vehicle by its size, burns more of it, and burns everyone's

### Changed

- **A fire wears a vehicle by how big it is, and wears more of it** (the owner's choices of 22 November 2026, fire on vehicles FR2 and FR3). Before, any fire on one of your vehicles wore its radiator, tyres and battery at a fixed rate however small. Now each part burns at its rate times the fire's size, never under a tenth of it while burning, and the belts, hydraulic lines, fuel tank and brakes burn too; a fire also shorts the wiring, as a hit on the battery does. One step for every vehicle in place of the wear stages the systems' Defs had. For modders: PhobosFireWearRulesDef.

### Added

- **Other factions' vehicles burn as yours do** (FR6). A raider's or a trader's burning vehicle took no harm but cook-off; now its parts wear as yours do. A new setting, **Other factions' vehicles burn as yours do**, on by default.
- **A ground fire burns a fireproof vehicle's soft parts** (FR5, the owner's "soft parts only"). About a quarter of the vehicles on a large list, tanks and trains among them, are built so fire never catches on them; a fire on the ground beneath one now wears its tyres or tracks, belts, hoses and radiator, never the rest. A new setting, **Fire underneath burns fireproof vehicles' tyres and hoses**, on by default.

### Fixed

- **Firefoam puts out a fire on a vehicle under Combat Extended** (FR9). Combat Extended's armour setting replaces Vehicle Framework's damage step for vehicles, and its replacement had no extinguishing, so foam that landed on a burning vehicle rather than on the fire's own cell put nothing out. Vehicle Framework's own extinguishing now runs, on the same terms as its EMP step (temporary patches, row 18).

## [0.220.0] - 2026-11-22 - Draft

A burning vehicle is seen to be burning

### Fixed

- **A fire on a vehicle is seen as a fire** (the owner's choice of 22 November 2026, fire on vehicles FR1). The game's own check counts a fire burning on a thing only when the thing is one cell, so for every vehicle it looked only at the ground underneath. A fire on the vehicle itself went unseen: a tanker's relief valve stayed shut in a fire on the tanker, sleepers in a cab bunk or a deck tent were not woken, and service jobs and bay trips went to a burning vehicle. All six now see a fire on the vehicle as well as under it. For modders: Phobos.Framework.Environment.AttachedFires.OnFire.

## [0.219.0] - 2026-11-22 - Draft

Camps and trailers on the road, and the kitchen box

### Added

- **The groundwork for the camp's kitchen box, table and stools** (the owner's choices of 22 November 2026; the three pieces themselves follow with their pictures). A camp now sets seats down beside a table, facing it, up to four to a table; keeps clear the spot a piece's user works from, such as a cook's; and a caravan can cook on the road at a kitchen box packed in its cargo, by the same simmer and meal-halt rules as the Billy (a Billy, where there is one, is used first). For modders: besideTable on PhobosCampGearExtension, alsoRecipesOf on PhobosCopyStoveRecipesExtension (a stove taking another bench's recipes), and PhobosCaravanCookingExtension on a packable building.

### Fixed

- **A caravan's people eat the food in its towed trailers.** A trailer on the hitch rides outside the caravan, so the game's caravan feeding never saw food in its cargo, and people went hungry beside a full one. When the caravan's own packs hold nothing a person can eat, the cargo of whatever it tows is searched, by the game's own rules for what they may eat and like best; while the packs hold food, nothing changes. The caravan's days-of-food figure still counts the packs only.
- **A towed fuel bowser refuels its caravan on the road.** Refuelling from cargo on the world map took only fuel items from the caravan's members, so a bowser on the hitch gave nothing. With a vehicle's Refuel from cargo switch on, its top-ups now come from any towed tank holding its fuel first, one litre for one unit as the bowser's hose gives on a map, then from cans; the switch's count and the caravan's reach ring include the bowser.
- **A parked Billy keeps its plumbing, and what a trailer or camp sets out lays the lines its pieces use** (the owner's report of 22 November 2026: the Billy was "exempt"). The field kitchen laid Dubs Bad Hygiene's plumbing and its hidden water tank only while set up, so a packed Billy had nothing beneath it and a water bowser beside it could not fill it; now it keeps both whenever it stands unhitched, its water going back aboard when it is hitched. And a trailer's tent and pieces, or a camp, now lay the hidden pipe of every line their pieces draw on beneath all of it, walls and floor included: the Billy's range, kettle and tent heater, the shower trailer's boiler and the camp heater refill from a chemfuel line that touches any side of their tent, by Vanilla Expanded Framework's own refilling. Any other Vanilla Expanded line works the same way (a nutrient paste tap set out, for one).
- **People in a deck tent ride with the caravan.** Forming a caravan takes a vehicle whatever is in the tent on its deck, and its people stayed in a room nobody fed on the road. Now, a moment after the vehicle leaves, they come out and ride aboard (a seat, else the cargo), counted and fed with the caravan, and what was left in the tent goes into the cargo.

## [0.218.0] - 2026-11-22 - Draft

What a large blast does to a vehicle

### Added

- **A large blast reaches a vehicle as a machine, and the people inside it** (the owner's choices of 22 November 2026, after vehicles came through a nuclear strike untouched). A blast that asks the Framework's new large-blast hook, as D'thorga Patches' strike does from 0.32.0, no longer hits a vehicle once at one spot. In the fireball the vehicle and everyone aboard are gone. Further out its weight and distance decide: a vehicle is wrecked and leaves its hull, or battered, its outer parts losing more than its inner ones; heat burns its tyres, belts, hoses and hydraulic lines by their roles; a running engine takes the pulse, and a parked one shrugs it off, as in the real tests. The people aboard are thrown about and bruised, and the blast is told what share of its radiation the hull lets through: all of it open, 0.9 in a closed vehicle under 15 tonnes, 0.7 to 40, 0.35 above. A vehicle counts as sheltered only when every cell it stands on is. Any faction's vehicle; with the vehicle systems set to show figures only, vehicles are struck as before.
- **For modders:** Phobos.Framework.Environment.LargeBlasts, a hook any blast can ask before it hits a thing (ILargeBlastTaker, LargeBlastHit, LargeBlastOutcome), and PhobosVehicleBlastRulesDef with every figure, all authored and shaped by the sources in docs/development/nuclear-strike-effects.md.

## [0.217.0] - 2026-11-22 - Draft

Tents for every vehicle

### Added

- **Tank trailers, the field kitchen and the shower trailer can camp** (the owner's choice of 22 November 2026). A trailer whose Def says its side takes camp gear gets a side rail and the camp order: fit an awning from its fittings window, load swags, unhitch it and press Set up camp, as on the camper trailer. Nothing goes on top of a tank or a kitchen. D'thorga Vehicles 0.98.0 marks the water and fuel bowsers, the Billy and the shower trailer. The camp goes on whichever side the trailer's own tent or hoses leave clear. For modders: campSide on the trailer comp and in a loadout's selector.
- **Four more tents and a camp heater** (the owner's choices of 22 November 2026). A side fly: a tarp on the side rail, slung over three rows at the rear, cheaper and lighter than the awning. A walled awning: an awning with zip-on walls, standing beside the vehicle as a closed canvas room four cells out and as long as the vehicle. A rear tent: a closed room behind the vehicle, on the roof mount or the side rail, so tank trailers and the field kitchen can carry one. A fold-out camper for the camper trailer: a closed room beside it with two double beds and a walkway. A closed tent is a real room, so beds inside are indoors, and the camp sets swags and gear out inside it first. The camp heater, built in the Architect and carried packed, is set out inside a closed tent and keeps it near 15 degrees C for about 2 chemfuel a day. Kits are made at a tailoring bench after vehicle parts research. Their pictures are our nearest existing ones until their own are made. For modders: a camp tent's walls are the trailers' canvas walls, which now may keep the roof they hold.
- **The deck tent: a walk-in room on a flat deck** (the owner's choices of 22 November 2026, using the walk-in cabin's pocket rooms as the owner suggested). A vehicle whose Def says it has a flat deck can be fitted with a deck tent on its roof mount. It stands on the deck, so it takes no ground and needs no camp set up: right-click the vehicle with a colonist to go in, and inside is a small room with two beds. Press Deck tent: nobody on the vehicle to choose up to two sleepers, who walk in at bedtime by themselves and out again when rested. Its air is the air around the vehicle, about 4 degrees C warmer in the cold and never warmed past 15. A raid, or the vehicle on fire, wakes everyone inside and sends them out. The vehicle does not move while anyone is inside, and people in the tent take no seat in the cab. It needs the Walk-in cabins setting, which is on by default. D'thorga Vehicles 0.98.0 marks the Talus tipper and the Pintle flatbed. For modders: PhobosFlatDeckExtension on a vehicle, flatDeckOnly on a fitting, whenGranted on a cabin layout, deckTent on the cabin comp, and beds (B over b) in a cabin layout.

## [0.216.0] - 2026-11-22 - Draft

Camps, berths and working trailers meet

### Added

- **A caravan that drives through the night cooks at its field kitchen** (the owner's choice of 22 November 2026). Caravan cooking ran only while a caravan rested for the night, so one driving in shifts with a Billy in tow never cooked and ate its food raw. Now its kettle simmers on the move: riders who are not driving or crewing a vehicle make half as many meals each (up to 10), for the same fuel a meal. Or select the caravan and switch on Meal halts, beside Drive through the night: it then stops for an hour each night, every cook works at the whole kitchen as at camp (up to 20 each), and it drives on by itself. A message says what was cooked, or that the kettle stayed cold because everyone aboard was driving. The Meal halts button borrows our switch icon until its own is made. For modders: onTheMoveShare and mealHaltTicks on the kitchen's caravan cooking extension.

- **A caravan's cooks reach the food in its trailers.** A towed trailer rides in its hitch and is no member of the caravan, so caravan cooking never saw raw food or fuel loaded into the Billy itself, into its packed cold box, or into another trailer in tow. The cooks now take from all of them as well as the packs, and the kitchen is found anywhere along a line of tows. Meals still join the caravan's packs.

- **A field kitchen's cold box stays cold in tow** (the owner's choice of 22 November 2026). Packed for the road, the cold box runs through the trailer's lead from the vehicle that tows it: that vehicle's Systems tab gains a trailer cold box line with its own switch (on by default), drawing the box's 100 watts, about 8 amps on a 12-volt vehicle and 4 on a 24-volt one, only while the box holds food. While it runs the food stays at 4 degrees C; switched off, shed by a failing alternator, on a flat battery or unhitched, it is only a box. The line borrows our switch icon until its own is made. For modders: towLoads in the vehicle rules Def, the condition When_TowedColdBox and the input Input_TowedColdBoxAmps.

- **Water in tow is used on the road** (with Dubs Bad Hygiene, not in its lite mode; the owner's choice of 22 November 2026). A towed water bowser, the shower trailer and a field kitchen's own tank gave a caravan nothing: Dubs gives a caravan water only from a packed water butt, bottles, rivers and rain. Now a thirsty member drinks from the caravan's tanks first, 1.5 litres a drink, with Dubs' own dirty-water check at the quality the tank remembers. While the caravan stands still, anyone below 0.3 hygiene washes: 5 litres from a basin's worth, or a 20 litre shower with the shower trailer along. Any tank holding water counts, on a vehicle driven or in tow. A message says when the tanks run empty.

- **A trailer can be a camper trailer** (the owner's yes of 22 November 2026). A trailer whose Def says its deck takes camp gear gets a tent mount and a side rail for the roof tent and the awning, and the camp order: unhitched, it pitches its own camp beside it from those and the swags in its cargo, and the truck is free to drive away. It refuses while it is on the hitch, and the hitch refuses a trailer with its camp out. D'thorga Vehicles 0.97.0 makes the Pintle flatbed one. For modders: campDeck on the trailer comp, and campDeck in a loadout's selector.

### Changed

- **With Dubs Bad Hygiene, a caravan's field kitchen now needs water: 1 litre a meal**, as its kettle takes 10 litres a batch on a map. It comes from the kitchen's own tank first, then any other tank the caravan carries. **With no water aboard the caravan's cooks make nothing**, and a message says so: fill the Billy's tank or bring a bowser before a trip.
- **The setting Field kitchens cook in a resting caravan is now called Field kitchens cook in a caravan**, since it also covers a caravan that drives through the night. Its saved value and its default (on) are unchanged.

### Fixed

- **Food in a towed trailer, and in a packed cold box, now ages.** Nothing gave it time: a trailer riding behind a vehicle in a caravan has no ticks of its own, and the pieces a trailer packs away were never ticked on a map or off it, so food there never spoiled, for nothing. Each now ages as the game ages any cargo, at the temperature where it is: the cold box in tow, a fridge and cold weather are what keep it.
- **The night heater burns for someone asleep in a parked truck's cab bunk.** It ran only at a caravan's night camp on the world map, so a colonist sleeping in the bunk of a truck parked on a map, engine off, had no heat at all: the cab met the outside air in about an hour and a half, where the bunk's own entry promised the cab's warmth. Now the heater burns for a bunk sleeper exactly as at camp: 0.4 chemfuel an hour and 2 amps on a combustion vehicle, the drive battery on an electric one. It still needs the Night heater at camp setting and the vehicle's night heater switch on; with either off the cab is as cold as before, unless the engine idles. For modders: the condition When_BunkSleeper.

### Save compatibility

- Food already riding in a towed trailer or a packed cold box starts ageing from where it stood when this version is installed; nothing is lost at once.

## [0.215.0] - 2026-11-21 - Draft

Sleeping in a parked truck's cab bunk

### Added

- **Sleep in a parked vehicle's cab bunk** (the owner's go of 21 November 2026; the last of the berths): on a vehicle with a cab bunk, press **Bunk: nobody** and choose who sleeps there. At bedtime, when the game would send them to bed, they walk to the vehicle instead, climb in and sleep in the cab's warmth while it stands still, resting as in the bunk. They climb out rested, or once their timetable turns to work, with a small good memory, **slept in the cab** (+2). A raid, a fire or feeling unwell wakes them at once and says so; a patient keeps a real bed and a doctor. Starting the vehicle with someone asleep aboard warns that they stay aboard if it drives off.

### Compatibility and limits

- The sleeper takes a passenger seat while aboard, besides the seat the bunk itself takes in a larger cab. Food and other needs carry on as for anyone riding; they climb out when rested.

## [0.214.0] - 2026-11-21 - Draft

Cab bunks, and driving through the night

### Added

- **Cab bunks** (the owner's go of 21 November 2026): a heavy wheeled vehicle (3,500 kg or more) has a new sleeper berth, where a bunk can be fitted from steel and cloth (40 kg). While the caravan travels, the most tired passenger of that vehicle sleeps in it and rests as in a bed; stopped, it is one more caravan bed. Drivers and gunners never take it. In a cab of more than two seats it takes one passenger seat's place.
- **Drive through the night**, a new setting, off by default (the owner's choice): vehicle caravans keep going at night while every vehicle has a driver rested enough to drive. When a driver tires, a rested passenger of the same vehicle who can drive takes the wheel, a message says who, and the tired one rests in a seat or the bunk. If any one vehicle has nobody to take over, the whole caravan stops for the night as before. Each caravan has its own button to stop at night as usual. Journeys take about half the time, paid for in fuel and tired crews.

### Save compatibility

- Safe to add to a save: heavy land vehicles gain a sleeper berth part, as earlier fittings' mounts were added. Each caravan's night-driving button is saved; nothing else.

### Compatibility and limits

- The arrival time shown while planning a route still counts the nights at rest, so a caravan driving through the night arrives sooner than shown.
- The bunk fitting's icon and the caravan button's picture are still to be drawn.

## [0.213.1] - 2026-11-21 - Draft

The camp's own pictures.

### Changed

- **The camp has its own pictures**: the swag, the roof tent, the awning's poles and canvas, the roof tent and awning kits, and the Set up camp and Pack up camp buttons, in place of the game's bedroll, double bedroll, lamp and cloth borrowed until now. Made on our own style model and picked by the owner. The awning's canvas is now a sand-coloured sheet with a fringe along its outer edge and the rolled bar against the vehicle.

## [0.213.0] - 2026-11-21 - Draft

Your vehicles stop setting off your own traps when you did not send them

### Added

- **Vehicles you did not send pass over your traps** (the owner's request of 21 November 2026; a setting, on by default, in the vehicle systems' Ground, weather and towing section): a vehicle of yours driving without your order never sets off a trap it rolls over. That covers trips to a dyno bay, gathering and delivery runs, a trailer being towed, a vehicle pushed by hand and vehicles heading off with a caravan. A drive you order with a right-click, a drag or a shift-click queue is as before: a trap goes off under it only now and then, as under a colonist who knows it is there. Enemy vehicles still set your traps off.

### Changed

- **No trap goes off under an aircraft in the air** is now decided in the same place as the new rule; what it does is unchanged.

### Compatibility and limits

- Where you sent a vehicle is not kept in the save: a drive you ordered before loading passes over traps until your next order to that vehicle.
- It works with any trap, other mods' included, as the aircraft rule does. Other factions' vehicles are left to the game's own rule, and a vehicle you capture follows yours.

## [0.212.0] - 2026-11-21 - Draft

A vehicle's camp: an awning, a roof tent and swags, set up beside it and packed away again

### Added

- **Set up camp beside a parked vehicle** (the owner's go of 21 November 2026): select a land vehicle and press **Set up camp**. Hover over the button first and the ground shows where everything will go. A colonist does the work, as construction. The awning rolls out over two rows along one side, the roof tent opens at the rear of that side, and the swags and bedrolls in the cargo are laid out under the awning or beside it, head to the vehicle. **Camp on the left/right** picks the side, as the driver sees it; a blocked side sends the camp to the other, and if both are blocked the button says why. A swag moved by hand goes back to that spot next time (**Forget the camp's layout** starts afresh). **Pack up camp** rolls everything back into the vehicle and waits for sleepers to get up. The vehicle will not drive off, or be towed, with its camp out.
- **The awning**, a fitting on a new side rail on every land vehicle (15 kg; kit made at a tailoring bench, after vehicle parts research): a canvas roof over the camp's two rows, on poles, drawn see-through so people beneath still show. Rain and snow stay off; it makes no room and keeps out no cold.
- **The roof tent**, a fitting on a new roof mount on every land vehicle (55 kg; kit made at the vehicle parts bench): a bed for two under its own canvas, as restful as a real bed, comfort 0.8, dry in rain. Waking in it gives **slept in a roof tent** (+4), which answers the game's "slept outside" (the owner's figure).
- **The swag**, built like a bedroll (Architect, D'thorga, Motor pool): rest 1.0, comfort 0.75, 6 kg, and a caravan bed. Waking from a fair, mild night in one with open sky overhead gives **slept under the stars** (+5, the owner's figure); not under the awning, in rain or in the cold. The game's own bedrolls in the cargo are laid out with the camp too.
- **Other factions' camps**: some of their vehicles carry an awning and a roof tent, and at their own bases some stand with their camp out and a few swags. Capture one and its camp is yours to pack.

### Save compatibility

- Safe to add to a save: every land vehicle gains a roof mount and a side rail, as the fridge bay and its fellows were added. A camp left set up when the mod is removed leaves its beds and poles as they stand.

### Compatibility and limits

- A vehicle leaving the map with its camp out, in a caravan or a flight, packs it as it goes; a bed still in use stays behind. If the vehicle is destroyed its camp stays as ordinary beds and poles, which can be taken down.
- Shooting one awning pole takes the awning's roof down while its other poles and canvas stay until packed. The camp is for land vehicles only for now, and the roof mount takes only the roof tent.
- Until their own pictures are made, the swag, roof tent, poles and kits use the game's pictures and the canvas is a plain see-through fill.

## [0.211.2] - 2026-11-21 - Draft

Two icons that showed white through a hole.

### Fixed

- **The Service button's spanner and the long gearing tune's big gear show the ground through their holes**: both had kept a patch of white there from the picture they were cut from. Nothing else in either picture changed.

## [0.211.1] - 2026-11-22 - Draft

Walk-in cabins: people in the cabin count as aboard, and share the seats' limit

### Fixed

- **People in a walk-in cabin now count as aboard.** They weighed nothing and needed no oxygen: the lift check and the cruising height counted only those in seats, so a cabin was a free second deck. Their weight now loads the engines and the lift check, and without the cabin oxygen fitting a flight with anyone in the cabin stays below the oxygen line, as with seated passengers.
- **A vehicle's passenger seats and its cabin share one limit** (the owner's yes of 22 November 2026): those seated and those in the cabin are counted together against the passenger seats, 24 on the Osprey, and the cabin holds no more than its own seats and litters. Going in when it is full is refused with the reason, and a passenger seat cannot be taken once seats and cabin are full between them. Before, an Osprey could carry 24 seated and any number in the cabin.
- **A downed colonist can be carried out of a cabin with the setting off.** The order had gone with the setting, though the setting promises that anyone inside can still leave.

### Compatibility and limits

- Things left on the cabin floor still weigh nothing to the aircraft. A crash's injuries and the short-of-breath condition at height reach those in seats, not yet those in the cabin.

## [0.211.0] - 2026-11-22 - Draft

Walk-in cabins: colonists can walk into a vehicle's cabin, on the ground or in flight

### Added

- **Walk-in cabins** (the owner's request of 22 November 2026, after the UH-60M Black Hawk's): a vehicle can have a cabin colonists walk into, to wait, eat, rest or tend the wounded, on the ground or in flight. Right-click the vehicle with colonists selected and choose **Go into the cabin**; right-click a downed colonist to **carry them in**, where they are laid on a free litter, or **out** again. Leave by right-clicking the cabin's way out, beside the vehicle wherever it has landed; refused, with the reason, while it is in the air. Built on the game's own pocket maps: the cabin is a small map made when the first person goes in and removed once nobody is inside and the vehicle is on the ground, anything left there set down beside it. Its layout follows the vehicle's fittings. On the ground, colonists with nothing to do inside walk out by themselves; patients and those at work stay. Nobody is ever stranded: the map the vehicle left stays open while anyone is in the cabin, and a lost vehicle sets everyone inside down beside its wreck. The Osprey has one (D'thorga Vehicles 0.96.0). A new setting, **Walk-in cabins**, on by default.

### Compatibility and limits

- The cabin is held at 21 degrees C; its vehicle's heater and air conditioning are not read there. Colonists in the cabin on a long flight eat only what they carry.
- **For other modders:** give a VehicleDef the comp CompProperties_PhobosVehicleCabin with its layouts, rows of characters, the first whose fittings are all fitted being used.

## [0.210.2] - 2026-11-21 - Draft

The charging cable's picture and two parts pictures of their own. **With this version every picture of the service yard is made, so it no longer needs holding back from your game.**

### Added

- **A fitted charging cable shows on the fuel pump**: a black lead coiled beside the pump, its plug in the housing with a small green light. It hangs a little past the pump's right edge, into the next cell.

### Changed

- **The heavy-duty brakes fitting has its own picture**: a slotted disc under a big orange four-piston caliper. It borrowed the brake pad set's before.
- **The clutch kit has its own picture**: a pressure plate, a clutch disc and a release bearing. It borrowed the drivetrain kit's before.

## [0.210.1] - 2026-11-21 - Draft

The fuel pump's picture. **The charging cable still has no picture: hold this version back from your game until it has one.**

### Added

- **The fuel pump has its own picture**: an old fuel pump on a small concrete base with hazard-painted corners, drawn locally with our new house style model and picked by the owner. It had none in 0.210.0.

## [0.210.0] - 2026-11-21 - Draft

The service yard: servicing, the dyno, fuel and parking in one place; and building upgrades. **The fuel pump and its charging cable have no picture yet: they are made before the first test, so hold this version back from your game until then.**

### Added

- **The service yard**: a zone marked from the motor pool tab, beside a dyno bay, with its own tool and spanner picture. Mechanics work its vehicles in 80% of the usual time (a depot bay's own pad, 70%, still wins where a vehicle stands on both). Its size is held to what its equipment allows: each dyno bay beside it allows 80 cells, each fuel pump or inspection pit 40, and a yard needs a dyno bay to be a yard at all. A drag past the allowance is cut to the cells nearest the yard and its equipment, and a message gives the yard's cells and its allowance. A piece of equipment counts for one yard only.
- **A yard that loses equipment keeps its cells**: it says it is too big by so many cells, and gives nothing until it is made smaller or equipped again. Nothing is taken from you.
- **Turns on the yard's dyno, where the vehicles stand**: the vehicles in a yard waiting for dyno work (a tune, a change of grade, a heavy overhaul, a part to replace, a diagnosis) take turns, one per dyno bay, the longest waiting first. The vehicle whose turn it is counts as at the dyno where it stands; the rest wait. A vehicle in a yard's dyno bay's reach outside the yard waits in the same line. The dyno bay's inspect pane says how its line stands.
- **The fuel pump**: a new building with its own 200 chemfuel tank, filled by haulers as the depot bay's is. Beside a yard it fills the yard's vehicles one at a time, the emptiest first, at 30 an hour, and says which vehicle runs on a fuel it does not hold.
- **Bay trips aim at a yard first**: a vehicle sent for repair looks for room in a working yard before the ground beside a dyno bay, and is driven, towed or pushed there as before. Once its work is done it stays in the yard, unless it has a depot bay of its own, which it is driven home to. When every yard is full, the vehicle that has stood in one longest with nothing left to do (an hour or more) is driven out to make room. Nothing is moved out for any other reason.
- **Building upgrades**: a building that takes upgrades has an **Upgrades** button. Its window lists each upgrade with what it does, costs and needs, and a button that says why when it cannot be pressed. Builders bring the materials and fit it under Construction; it can be taken off again for about half its materials back, and work under way can be cancelled, putting down what was brought. Upgrades are Defs, so other mods can add their own.
- **The first three upgrades**: the fuel pump's **charging cable** charges electric vehicles in the yard from the colony's power, one at a time, the flattest first, at Vehicle Framework's own charge rate, and the pump draws that power from the grid while it charges (shown on the pump as a picture once fitted); the dyno bay's **second roller set** takes two vehicles at once from its yard's line; the depot bay's **faster pump** fills at 60 an hour.
- **The Fleet board runs the yard**: vehicles in a yard are listed under it, with its cells against its allowance. Choosing one shows the yard card: who is on the dyno, who waits in turn, and what each pump is doing with its fuel left, with **Move up** (first in the dyno line), **Take out of yard**, **Go to the yard** and, on a vehicle outside any yard, **Send to yard**, which has it driven in and parked. A new filter shows only vehicles in a yard, waiting for one, or unable to get to a yard or bay.

### Compatibility and limits

- **Delete every service yard before removing the mod**: a zone the game cannot find the kind of fails to load, as with the vehicle park.
- **A yard marked on a gravship's deck is not carried by a flight**: mark it again after landing.
- The pump is filled by haulers, not by a chemfuel pipe: the depot bay it copies has no pipe either.
- A vehicle is in a yard when its centre stands on the yard's cells. A dyno turn is a labelled simplification: a real chassis dyno holds the vehicle on its rollers.
- The order of the dyno line and a Move up are kept in the save; how long a vehicle has stood idle is kept too.
- Every figure is authored and to be tuned after play: 80, 40 and 40 cells, 80% of the work, 30 and 60 an hour, an hour idle before making room, the upgrades' costs.

### Save compatibility

- Safe to add to a running colony. Fitted upgrades are saved on their buildings, which go with the mod.

## [0.209.0] - 2026-11-21 - Draft

Spall inside vehicles: what its fault-read found, put right, and what came after

### Added

- **An alert when a spall liner is spent**: Spall liner spent names each of your vehicles on a map whose fitted liner has worn through and catches nothing, until it is re-lined.
- **Spall in the vehicle's logbook**: when spall from a hit hurts someone aboard, by name, at most once an hour for each vehicle however long the fight; and when the liner wears through.
- **The vehicle self-test runs the spall liner through** (dev mode, Vehicle systems: run the self-test; Combat Extended only): on a truck made for the test and thrown away, a new liner is not fitted and leaves the truck healthy, fitting puts a whole one in, a beaten cab plate wears it, a re-line waits until a quarter is gone and is done with panels, taking it off gives back what is left, and removal leaves nothing.
- **A liner counts its own panels**: a re-line takes one for each share its upgrade names, so a larger liner (D'thorga Vehicles' Osprey, six panels) is re-lined by sixths where a truck's cab is by quarters.

### Fixed

- **A truck without a spall liner no longer reads as injured or broken.** A liner not fitted sits at nothing by design, and it had shown as a destroyed part: the truck read injured from new, the Fleet board named it the worst part in red, the damage picture painted the cab red, and the diagnosis listed it first. It is now left out of all four, and its row on the Health tab reads not fitted, in grey. A worn liner is still shown on its own row.
- **A worn liner can no longer be mended for steel.** The fittings window offered it a grade, which put it back to full for about 30 steel and no panels, and on a liner not fitted left an order nobody would ever work. The liner is no longer listed for grades.
- **One hit throws spall once.** A round that crossed the cab threw spall again when it met the far side of the cab from inside.
- **The cab's liner catches only the spall off the cab.** It had caught, and worn from, spall off any plate, the tipping body's included.
- **Taking a liner off gives back what is left of it**: its panels by the share of the liner still good, rounded down. A spent liner had come off for all four panels back.
- **Fragments that armour stops are stopped by armour's own rule.** They carried no source, so the game wrote a warning for each one a helmet or vest turned, and turned it into a fixed blow whatever its size. They now carry the small fragment the game itself throws.
- **A fuel tank holed by spall now leaks.** The game looks for a leak only when it is told a part's health changed, which the armour walk never says; it is now told once the fragments have landed.
- **Taking the liner off no longer writes "came under fire" in the vehicle's logbook.**
- **A re-line waits until a quarter of the liner is gone** (agent's default), and is listed after the services and field fixes that stop a vehicle. A panel for a scratch had sent trucks to be re-lined after every fight.
- **A liner left whole by a save from before the upgrade was fitted no longer works for free**: a liner not fitted is always nothing, whatever a save holds.
- **Spall stands down while Combat Extended's Use New Vehicle Armor is off**: everything here reads that armour walk.
- Every outer plate of every vehicle is no longer lit orange in Vehicle Framework's own Health tab, and the outer parts our loadouts add now throw spall too.

### Compatibility and limits

- One new Harmony patch: a postfix on Vehicle Framework's private health sum leaves the liner out, on vehicles that have one. The Hind's and Mongoose's postfixes on the same method act on their own aircraft only.

## [0.208.0] - 2026-11-21 - Draft

Aircraft upgrades through their service lives: engines, avionics kits, rough landings and aim by sight and weather

### Added

- **Avionics kits for any aircraft** (the owner's request of 21 November 2026, for upgrades "throughout all of their service lives"): a **navigation set**, an **autopilot**, a **night sight** and a **radar**, fitted by a mechanic like any other fitting. Each goes on a small part of its own that every aircraft now has (autopilot servos, a sensor station, a radar bay; the Harrier's own nose radar), draws its power, and is offered only to an aircraft that lacks it.
- **Engine upgrades as fittings**: a fitting can now raise a turbine's thrust and how much it keeps in hot air, offered only on the aircraft it was made for. A twin's engines each take their own, giving half the gain each. The Harrier's, the A-10's and the Su-25's are in D'thorga Vehicles.
- **Rough landings** (a new setting, on by default): an aircraft landing where its crew cannot see to land, in poor visibility with its instruments out, or with its flight controls shot about, may come down hard, four times in ten, and its landing gear takes the wear. A working autopilot halves the chance. Never harms the crew. Every kind of aircraft and landing, any faction's.
- **An aircraft's sight, night sight and radar decide how well it aims in the air** (a new setting, on by default): a basic sight misses by a quarter more, one shot out by half more; at night without a night sight, and in rain, fog or snow, every aircraft misses more, and a working radar gives back half of what the weather takes. Bombs and rockets scatter more for the same reasons. An aircraft no loadout gives a sight aims as its author made it, except at night and in bad weather.
- **A working autopilot halves the wandering** of a flight with only basic navigation at night or in fog.
- **A vehicle from an older save keeps what its loadout no longer starts with**, given once, free, when the save loads (the Harrier's night sight and radar).

- **Manual reversion**: an aircraft whose controls fall back to cables when its hydraulic boost is gone keeps seven tenths of its flight control rather than half, heavy but enough to fly home. A loadout says which aircraft have it; Close Air Support's A-10 and Su-25 do (D'thorga Vehicles 0.93.0).

### Changed

- **Another faction's aircraft may arrive refitted**: two new enemy sets give a raider's or an enemy base's aircraft a navigation set and night sight, or, from a spacer faction, every avionics kit, by chance as their trucks get theirs. And **an enemy set is now picked only from the sets with something for that vehicle**: before, an aircraft's set could be rolled for a truck, or a truck's for an aircraft, fitting nothing and leaving it bare.

### Save compatibility

- **Safe to add.** Every aircraft gains three small parts at full health when the save loads; nothing is lost.

### Compatibility and limits

- **For other modders:** fittings take loadouts, kinds, parameterFloors, thrustFactor, hotDerateFactor and cartridgeFactor; a loadout takes fittedOnOlderSaves.
- The aim reaches Vehicle Framework's turrets and the two flight frameworks' (the fixed-wing one and VTOL Vehicle), under Combat Extended too. Vehicle Framework's own aircraft fire from the ground, where nothing changes.

## [0.207.0] - 2026-11-21 - Draft

Spall inside vehicles, with Combat Extended

### Added

- **Beaten armour throws spall inside a vehicle** (the owner's choice of 21 November 2026; Combat Extended only). When a round gets through a vehicle's outer plate of rifle-proof armour or heavier, the inside of the plate breaks loose and flies at whoever sits behind it and at the parts inside: a crew member can be wounded, a fuel tank holed. How much comes from what the plate took, by Combat Extended's own armour rule, so a round that only just gets through throws the most. Thin sheet metal throws nothing. It works on every vehicle, other mods' tanks included, whoever owns them.
- **A heavy hit the plate stops can still shake a piece loose**: a shell of 30 damage or more bursting against it, or a round that came within three quarters of getting through. One piece, never a spray.
- **A spall liner catches most of it.** Where a vehicle has one (D'thorga Vehicles' trucks, as an upgrade), it stops seven tenths of the spall at full health and keeps the rest to one spot. It is a part of its own on the Health tab and wears as it catches: sound, then worn (it catches less and lets the rest spread), then spent at a quarter of its health, when it catches nothing. A vehicle without the upgrade shows it as not fitted.
- **A worn liner is re-lined with liner panels, never for free.** Load the panels into the vehicle's cargo and a mechanic re-lines it, a panel for each quarter worn; ordinary repairs, caravans and the garage leave it alone, whatever the destroyed-parts setting says.
- **Three new settings, all on by default** (Mod settings, D'thorga Framework, Dangers, Spall inside vehicles): **Beaten armour throws spall inside**; under it, **Also on other mods' vehicles** and **Heavy hits shake spall loose**. They take effect at once.

### Save compatibility

- Safe to add to a running save. Nothing new is saved: the wounds are the game's own, and a liner's health is a part's health. A truck from before this version gains its liner part at nothing, not fitted.

### Compatibility and limits

- **Without Combat Extended nothing changes**: Vehicle Framework's armour alone is a chance, not a thickness, so there is no margin to read. The load line says when spall is off and why.
- No Harmony patch: Combat Extended's armour step tells each part's reactors of every hit, and every outer plate gets a reactor of ours. A fragment on a part inside goes through Combat Extended's own part step, so that part's armour counts and its own reactors fire.
- Lined spall lands on one of the plate's cells, chosen at random: a part is not told which cell a round struck. Unlined, it reaches every cell of the plate.
- Every figure is authored, a gameplay choice: no source read gives how much a plate throws by the margin it was beaten by. Rheinmetall's spall-liner brochure gives the 87 and 17 degree cones the wide and narrow reach stand for.

## [0.205.0] - 2026-11-21 - Draft

One D'thorga tab in the Architect, with sub-tabs; colonists caught in a pick-up loop are named

### Added

- **Everything we build is in one Architect tab, D'thorga, with a sub-tab for each kind of thing** (the owner's choice of 21 November 2026): Motor pool (vehicles and their workshops), and, as each mod you have adds them, Farming, Medical and Radio. The D'thorga tab takes Motor pool's old place on the bar, beside Vehicle Framework's. The water bottle tap stays in Dubs Bad Hygiene's tab and the oxygen electrolyser and liquid oxygen store in Vanilla Gravship Expanded's vacuum tab, beside the buildings they work with.
- **With Vanilla Gravship Expanded the sub-tabs are listed down the D'thorga tab's side**, as its gravship tabs are. Without it, the D'thorga tab shows a button for each sub-tab and each sub-tab a button back, and a search from the Architect's search box still finds what the sub-tabs hold. Where another mod draws the whole Architect (Better Architect; Dubs Mint Menus without Vanilla Gravship Expanded), each sub-tab is a tab of its own there.

- **A colonist caught fetching and putting away the same thing, over and over, is named in a message** (the owner's choice of 21 November 2026, "notice and tell"). When a colonist fetches the same thing and hauls it away again three times within two in-game hours, you are told once who and what, then not again for a day: it is usually two orders that disagree, such as a colonist's sidearms and their loadout. It never stops a job.
- **A new setting, Notice when a colonist keeps fetching and putting away the same thing, on by default** (Mod settings, D'thorga Framework, General, Colonists).

### Dependencies

- **Needs Harmony**, which nearly every mod list already has: the Architect's sub-tabs and the loop watch are its first uses in the Framework's core. Loaded after Harmony.

### Compatibility and limits

- A layout change only: nothing saved, nothing built moves on the map. Safe with a running save.
- A D'thorga tab with nothing in it shows on the bar for a player with no mod of ours that builds anything.
- The sub-tab buttons of our own show only in a game without Vanilla Gravship Expanded.
- The loop watch counts the same thing by its ID and a putting away by a hauling job: a loop that swaps the item, or never hauls, is not seen.

## [0.204.0] - 2026-11-21 - Draft

Ground that stays wet after rain

### Added

- **The ground stays wet after the rain stops.** Each map now keeps one figure for how wet its open ground is: an hour of ordinary rain soaks it, and once the rain stops it dries over about ten hours on a mild sunny day, more slowly at night and in frost, faster in heat and wind. Under a roof the ground is always dry. Vehicles' grip in the open now follows the wetter of the rain falling and the wet ground, so it still drops the moment rain starts but comes back only as the ground dries, where before it came back the moment the rain stopped. An aircraft landing on sand, soil or grass that is still more than a quarter wet raises no dust and starts no fire. Any faction's vehicles are affected alike. It sits under the existing setting Rain, snow and ice take grip; no new setting. The figures are authored, shaped to agree with what Realistic Rain draws (dark ground within the first hour of rain, dry in about a day), and patchable in XML. Three dev actions say how wet the ground is, soak it and dry it.

### Save compatibility

- **Safe to add.** A map with no saved figure starts dry and catches up with the next rain. Each map saves one number.

### Compatibility and limits

- **For other modders:** MapComponent_PhobosGroundWetness.At(map, cell) gives the wetness at a cell (0 under a roof), and its rules Def, PhobosFramework_GroundWetnessRules, holds the figures. It is one figure for each map: terrain does not yet change how fast ground wets or dries.

## [0.203.0] - 2026-11-21 - Draft

Close air support: aircraft of the two flight frameworks read as flying, and a dodge for jets with flares

### Added

- **An aircraft whose own mod gives it no dodge can be given ours** (the owner's choice of 21 November 2026, for Close Air Support's A-10 and Su-25). While it is in the air over a map, a shot at it misses by a chance its loadout names, scaled by its flight controls and its warning receiver as the Harrier's dodge is, and raised for a few seconds by its **Chaff and flares** button, which it now gets. A missed shot flies on just past it. On the ground every shot hits as before, shells fired over the top are never dodged, and it works the same under Combat Extended. An aircraft whose own mod has a dodge (the Harrier, the Hind, the Mongoose) is left to it, so nothing dodges twice. Raiders' jets dodge your shots the same way.

### Fixed

- **A jet or helicopter built on another author's flight framework is now seen to fly while it flies over a map.** The fixed-wing framework (the Harrier's, and Close Air Support's A-10 and Su-25) and rabiosus's VTOL framework (the Hind's and Mongoose's) keep an aircraft on the map while it flies, and an aircraft with no loadout of its own was read from Vehicle Framework's flight flag, which is set only while leaving a map. So the A-10 and the Su-25 read as standing on the ground for the whole of a sortie, their engines' load and fuel worked out as for a parked aircraft. Two new catch-all loadouts recognise each framework by its aircraft's code class, and read its own flight state: a jet gets the fixed-wing jet's flight profile and a cruising height of 6,000 m, a helicopter the helicopter profile and a pair of turboshafts through a gearbox. A named loadout, such as the Harrier's or the Hind's, still comes first.

### Save compatibility

- **Safe.** An A-10 or Su-25 already in a save is read the new way from the next load; its parts are as before.

### Compatibility and limits

- **For other modders:** a loadout's selector can now name code classes (thingClasses), by full name, matching the class a design uses or any class it is built on.

## [0.202.0] - 2026-11-21 - Draft

Fixes from the farming fault-read: rows driven straight and once, grain that keeps time, a pivot that joins only its own halves

### Added

- **A bulk hold can load from the ground**: its **Load from the ground** button lists the loose grain and seed lying within its auger's reach, and takes in the one you choose, step by step at the auger's rate, as a farmer augers grain up from a heap. Before, a hold filled only by pouring from another hold, so grain kept in stacks and bought seed could never reach a seed drill. It never takes anything but raw plant food and raw resources in stacks, nor anything forbidden.

- **An upgrade can add grip on soft ground**: a new vehicle figure, soft ground grip, which a fitted upgrade raises on top of the tyre fittings' own (D'thorga Farming's dual rear wheels give a quarter more on the softest ground, tapering to none on firm going).
- **A grain store warns before it is taken down full** (the owner's choice of 21 November 2026). A field bin or silo marked for deconstruction while it holds grain says at once how little would be saved, 40 heaps at most, and to pour it out first. Before, the loss was named only afterwards.
- **The forecast before a tow also says what working in the ground would do.** Pointing a tractor's hitch at a plough, a cultivator or a seed drill adds a second sentence: whether it would keep its speed, be slowed or only crawl with the implement lowered, and for want of what. The entry for 0.182.0 said the forecast counted an implement's pull; it never did until now.

### Changed

- **Load from the ground takes crops and seed only** (the owner's choice of 21 November 2026): what a crop yields as its harvest, and goods their own Def marks as loose bulk, such as seed grain. As first written it took every raw resource, so a silo beside a stockpile offered to take in steel, silver and stone. Its reach now matches a pour between two holds, one cell further than before, and it no longer reaches through a wall or into fog.
- **A field machine drives through standing plants at no path cost**, so it drives its rows straight. Vehicle Framework had found the cheapest way along a row of standing crop to lie beside it, over the ground already cut. Trees are as before. Whether this holds a machine to its row is still to be seen in play.
- **A row is driven only as far as its work reaches**, so finishing a few cells at a row's end no longer drives its whole length. A run that could not reach every row now says how many still have work, where it had said every row was done.

### Fixed

- **An upgrade tree too big for its tab now scrolls.** Vehicle Framework's Upgrades tab is a fixed size with no scroll bar, so the last rows of five of our trees were never shown: the bulk tanker's (seven upgrades), the drill rig's (four), the survey truck's (three), and one each on the tipper and the generator set (heavy cab plates). A tree that runs past the tab now gets scroll bars, and its upgrades, lines and the panel describing the chosen upgrade scroll together; the panel stays in view. A tree that fits, any author's, is drawn exactly as before.
- **A gathering run that gives up on what you chose now says so, and why.** A truck finding nowhere to stand beside a pile, no way to drive to it, or its grab unable to take it passes over it for the rest of the run; once it had passed over everything it ended saying nothing more lay within reach, with no word of the piles still lying there (the Talus, 19 Nov 2026, set off and ended with nothing gathered). Its end message now counts what it gave up on under each reason, as does its testing note, and with the Vehicle drive log at Debug each pile given up on is named with its place.
- **Testing notes: a warning still standing when a vehicle's refusal comes is now noted first.** A warning in force when a save loaded (its message shows at the load, but stages worked out at a load write no note), or one already noted earlier in a session, left the next refusal looking as if it came without one, so the test list flagged the Abrams' turbine (row 69) when the game had behaved. Covers every warning before a refusal: a turbine's or piston engine's battery, the air brakes. Nothing a player sees changes.
- **An implement behind a tractor works its strip as the hitch sets it down.** The strip was worked when the tractor moved, a moment before its implement followed, so it lay where the implement had been and each row's last line was never worked.
- **Unhitching or losing an implement during a field run ends the run and says so.** Before, the run threw an error every few seconds and its Stop button was gone.
- **A row with a wall or the map's edge at its far end is worked** as far as the machines fit, and finished from its other end. A tractor stands its implement's length beyond a row's end, and the whole row had been dropped when it could not.
- **Where a tractor stands for its implement to lie on a row is worked out from the hitch itself**, for the way the row runs. It had been measured between the two where they stood before the turn, a cell out for some implements on every other row.
- **A full combine tries every place beside a bin from which its auger reaches**, and turns side-on when it already stands on one. Only the nearest place was tried, and a bin with room was given up when that place lay out of reach.
- **A full combine never empties into a seed drill's hopper.**
- **Grain in a bin, a silo or a tank ages every few seconds, by the weather and the airing then.** It had aged only when someone looked at it, taking that one moment for all the time before: a powered silo looked at during a power cut lost weeks of keeping at once, and one nobody looked at never aged.
- **A combine, chaser bin or seed drill destroyed with grain aboard spills it and names what was lost**, as a bin does. It had spilled nothing and said nothing.
- **A towed bin or drill no longer pours, or takes a pour, while its tractor drives.**
- **Grain poured from a silo lands on the silo's own side of a wall.**
- **A pour whose target is gone by the next load ends where it stood**; it had turned into a pour onto the ground. A hold leaving the map partway through a pour says so.
- **A stack partly taken up by a heap and then refused is counted right**: crowded ground had lost or doubled a little grain.
- **The threshing drum's load is the combine's alone.** Every vehicle able to do a field run had paid it, so each tractor gave 40% of its engine to a threshing drum while it ploughed or sowed.
- **An articulated vehicle's pivot joins only its own two halves.** A trailer hitched to a front half that was waiting for room stopped its rear half ever being made, and an older truck could take an orphaned rear half and never let it go.
- **A trailer, an implement or a rear half can no longer be drafted and driven off by itself.** Each says it has no engine and must be hitched.
- **An implement that is unhitched, or carried off the map, is lifted.** One lowered by hand had dragged its pull along the world map.
- **A rear half is never left at a depot, or set down unhitched, without its front half.**
- **Everything in a line of tows wears its tyres and is listed on the fleet board off the map**, not only the first vehicle behind the one that drives.
- **Brake and clutch wear no longer count an articulated vehicle's own rear half as a load behind it**: a bare one had worn them nearly twice as fast.
- **An articulated vehicle goes on bay trips**, and its winch refusal no longer asks for an unhitch that cannot be done.
- **A rear half is set down only where its whole footprint is clear.** A whole vehicle had been made, spawned wherever there was room and destroyed again at every try, with a message each time; the message now comes once in a while.
- **A rigid implement's Def no longer shows an error in dev mode**: a swing of nought, which is what holds it straight, had been refused.
- **Lighter on the game while a hold is selected**, and for every plant a combine cuts.
- **Smaller wording fixes**: a wait for a driver whose field has gone says so; an end message no longer loses the field's name; a hitch in the middle of a line reads the vehicle that drives it; a parked tractor's weight line follows what is poured into its bin.

### Save compatibility

- Safe with a running save. A pour onto the ground that was under way when the save was made ends at the next look and can be started again. New saved values start at nought in older saves.

### Compatibility and limits

- **Found by reading, not in play** (docs/development/fault-read-2026-11-21.md): none of these fixes is tested in game yet.
- A towed bin's auger still takes no engine power from anyone. An articulated vehicle cannot winch or take a recovery tow: its hitch is its pivot. A full silo taken down still saves 40 heaps at most; the warning now comes first.

## [0.201.0] - 2026-11-20 - Draft

Vehicles are taken to a dyno bay for repair, and home again, without being told

### Added

- **Vehicles are taken to a dyno bay for repair by themselves.** A land vehicle of yours with a destroyed part to replace, a serious fault, or work only a dyno bay can do is driven to a working dyno bay by a colonist doing Drive work, who then gets out. Mechanics repair it there, where a new part goes in at 60% health instead of 25%. When the work is done a colonist drives it home: to its depot bay if it has one, else a spot nearby, clear of the bay.
- **A vehicle goes only for work whose parts are in the colony**, so a wreck nobody can repair never takes a place at the bay. It stays where it is and says which part it waits for.
- **What sends a vehicle is a setting of three levels**: bay-only work alone; broken, or bay-only work (where it starts); any repair or service due.
- **Each vehicle has its own switch on the Fleet board**: select it and untick Taken to a dyno bay when it needs one. The board also says what each vehicle is doing on its trip, or what it waits for.
- **An alert names the vehicles that should go and cannot**, each with its reason: no dyno bay, none with power or room, nobody doing Drive work, a part nobody has made, a vehicle that will not drive.
- **A vehicle park**: a zone marked from the motor pool tab, with its own tool and picture. A repaired vehicle with no depot bay is driven into a park and stood wholly on it, the first in its south-west corner and the rest beside it with a gap between, so a park fills in a row. Select a park to grow it, rename it or delete it.
- **A vehicle that cannot drive is towed to the dyno bay.** A vehicle of yours fitted with the recovery winch fetches it: a colonist doing Drive work drives it over and gets out, someone who hauls couples the wreck, a driver takes the wheel again, and the wreck is towed into the bay's reach and let go, or winched the last few cells. The tow vehicle then drives back to where it stood. It never takes a wreck heavier than one and a half times its own weight.
- **With nothing free to tow it, a light vehicle is pushed to the dyno bay by hand** by colonists who haul: as many as its weight and the ground under it take, one or two for a car on firm ground, six at most. They stand beside it, never in front, and it moves a cell at a time while enough of them push. A heavy vehicle, or one whose wheels will not turn, stays, and says how many people it would take.
- **Four new settings** under Dyno bay trips in the vehicle settings: Vehicles are taken to a dyno bay for repair by themselves (on); What sends a vehicle to a dyno bay (broken, or bay-only work); A vehicle that cannot drive is towed to the dyno bay (on); Light vehicles that cannot drive are pushed to the dyno bay by hand (on).

### Save compatibility

- Safe to add to a running colony. A vehicle on no trip saves only its own switch; a trip under way is saved and carries on after a load.
- **Delete every vehicle park before removing the mod**: a zone the game cannot find the kind of fails to load.

### Compatibility and limits

- **Somebody must have Drive work**, which starts off for everyone. With Vehicles at Work on it is that mod's Drive column, as for Deliver and Gather.
- **A vehicle that cannot be driven and can be neither towed nor pushed stays where it is and says why**: no vehicle with a recovery winch free, and how many people it would take. A vehicle towed or pushed in that still will not drive when its work is done stays at the bay and says so.
- **The last cells of a tow are a simplification**: a wreck let go short of the bay's reach is winched in a cell at a time along a way found for it, corners and all, where a real winch pulls in a straight line. A pushed vehicle turns to roll along its length where it fits, and is otherwise moved as it stands. A person's steady push is 25 kgf, a ballpark.
- Aircraft, boats and trailers never go. A vehicle with anyone aboard, its engine on, set up for work, towing or towed, forbidden, burning or on an errand is left alone; nothing sets off while enemies threaten the map, and a trip under way stops and lets its driver out.
- A vehicle you parked at a dyno bay yourself is never moved; only one that was brought there leaves by itself. It gives up its place after a day in which nothing could be done, and waits a day before coming back.
- Every figure is authored: a look about every 1,000 ticks, three failed drives before a trip is given up, a day's wait after.
- A vehicle park marked on a gravship's deck is not carried by a flight, since the game carries stockpile and growing zones only: mark it again after landing. Its picture is drawn in code, a parking sign.

## [0.200.0] - 2026-11-20 - Draft

What time does to a depot: weather, stale fuel and hostile neighbours, each with its own setting

### Added

- **Depots weather** (setting on). In frost, or in a very wet climate, a depot's vehicles wear a little each day and its loose fuel cans slowly leak; fuel inside a vehicle is under cover.
- **Stored fuel goes stale** (setting on). Fuel kept in a depot for more than about three months starts to go stale, a hundredth a day, as stored petrol and diesel do. Adding fresh fuel freshens it in proportion. The depot's line says how old its fuel is.
- **Hostile neighbours find depots** (setting off). A depot within six tiles of a hostile settlement is found, sooner the closer it is (about four days a tile), and everything in it is taken; its vehicles are left empty. The depot's line says who will find it and when, from the first day. A war that hands a nearby settlement to an enemy, as RimPacts' wars do, counts too.
- **Three new settings** under Depots in the vehicle settings: Depots weather (on), Stored fuel goes stale (on), Hostile neighbours find depots (off). The owner's rule: a riskier behaviour gets its own setting, on unless its risk is high; this one can take a whole depot at once.

### Compatibility and limits

- Every figure is authored, a ballpark: six tiles, four days a tile, 0.3% of a part and half a percent of cans a day, three months' keeping, a hundredth a day after. Nothing is rolled: a share too small to make a whole unit is carried to the next day.
- Nothing happens to a depot while a caravan has its map open. RimPacts offers no way to ask who holds a tile, so its wars count only through the settlements they hand over.

## [0.199.0] - 2026-11-20 - Draft

Depots: fuel and gear left on the world map for a later trip, by road and by air

### Added

- **A stopped convoy can leave a depot.** Press Leave a depot here: tick vehicles and trailers to leave, and choose cargo to leave with the trade window's arrows (fuel cans, parts, food). A vehicle left keeps its own cargo and the fuel in its tank; anyone riding in it walks on with the convoy. The depot waits on the world map, marked with a fuel icon, for as long as it takes. The convoy must keep one vehicle of its own.
- **At a depot, a convoy can take cargo back and refuel.** Leave and take at the depot swaps cargo both ways. Refuel from the depot fills the convoy's tanks from the fuel in its crates, its vehicles' cargo and its tanks (a bowser or tanker pours into the convoy as its hose does).
- **An aircraft stops at a depot on its way.** With its Refuel from cargo on the way switch on, an aircraft on a journey that passes over or beside a depot holding its fuel, below half a tank, sets down, fills up and flies on. The switch is offered while any depot holds its fuel.
- **A caravan can visit a depot** to drive its vehicles away and pick up its crates, on a small map; anything left lying there waits for the next visit.
- **The fleet board lists depots**, each a place of its own with its vehicles; the depot's line on the world map names the fuel it holds.

### Compatibility and limits

- A depot cannot be laid on a tile with a settlement or any other place on it, or on an enemy's ground. A refuel by a standing convoy takes no time; a moving one is held up as when it refuels from its own cargo. A depot's vehicles are not ticked while they wait: nothing in them changes until batch two's pressures come.
- Removing D'thorga Framework loses every depot's contents: bring them home first.
- No new settings. The words are agent-authored, held for the owner's review.

## [0.198.0] - 2026-11-20 - Draft

The sums for charging a battery from the grid, for D'thorga Patches' mech rechargers

### Added

- **A shared rule for charging a battery from the grid** (BatteryChargeRule, for modders and our other mods): how much a battery of a given size holds, how its charging eases off as it nears full, what the charger takes from the grid to put that charge in, what it loses as heat, and how long the charge takes. Energy is conserved: what the grid gives is what the battery gains plus the heat. D'thorga Patches 0.28.0's mech rechargers are its first user. By itself it changes nothing a player sees.

### Save compatibility

- No effect on saves.

### Compatibility and limits

- Checked by 14 rule tests, which are not a game test.

## [0.197.0] - 2026-11-20 - Draft

A helicopter can lift the hull of a destroyed vehicle and carry it home

### Added

- **A helicopter's sling lifts the hull of a destroyed vehicle.** The button now reads Lift a vehicle or a hull: click a hull standing outdoors within reach and the helicopter's own crew hooks it up at once. It leaves with the helicopter, hangs under it in flight, counts its weight against the hook and the engines, and is set down where the helicopter lands, to be taken apart there for its salvaged parts. Anyone's hull can be lifted. A hull weighs what its vehicle weighed empty. The fleet board lists a hull on a hook as slung under its helicopter.

### Changed

- **Emergency release with a hull on the hook breaks the hull up.** Let go over the world map it is gone, with nothing to recover; let go over a map it lands hard and one already badly damaged breaks up.

### Compatibility and limits

- The sling's code now carries either a vehicle or a hull. Lifting a vehicle is meant to work exactly as before; it was lifted in game before this change, not since.
- A hull is hooked without a colonist, whatever the ground crew setting says: the hook-up work is given on vehicles. Only hulls are lifted, not other buildings or items.
- A hull hanging from a hook when the game is saved and loaded is not drawn under the helicopter until it next stands on a map; it is carried and set down all the same.
- Saves: a helicopter saved with a vehicle on its hook loads as before. Removing the mod with a hull on a hook loses that hull.
- No new settings. The words are agent-authored, held for the owner's review.

## [0.196.0] - 2026-11-20 - Draft

A picture that follows a vehicle's own state

### Added

- **A vehicle's picture can change with its own state**, not only with its upgrades and fittings: a part of a vehicle names a state, and its picture shows while the vehicle is in it. D'thorga Farming's turnover plough uses it to show the side that is down.

### Compatibility and limits

- Nothing changes for any vehicle that does not ask for it. No new settings.

## [0.195.0] - 2026-11-20 - Draft

Articulated vehicles: two halves joined at a pivot

### Added

- **A vehicle can be built in two halves joined at a pivot**, for D'thorga Farming's large tractor (the owner's choice of 20 November 2026: it bends on our own hitch). Built from one blueprint, the front half sets its rear half down behind it and couples it; with no room behind, it says so and tries again once the cells are clear. The rear follows within its own swing limit, its weight counting as grip (since 0.194.0), and its own hitch carries an implement or pulls a cart.
- **A coupling can be permanent**: the articulation pivot. Neither half offers an Unhitch button.

### Compatibility and limits

- Nothing uses it until D'thorga Farming's T400 is installed. A loaded save never makes a second rear half: whether the pair was put together is saved.
- The blueprint covers the front half only; leave room behind it.
- No new settings.

### Fixed

- **A vehicle carried on the gravship lands on its own spot when the ship lands turned.** A vehicle with an even length or width could come down one cell out of place, with an end over the floor's edge or in a wall, because Vehicle Framework and the game place a turned vehicle by slightly different rules. It is now put back on the cells it stood on. A patch for another author's fault; it does nothing once Vehicle Framework's rule matches the game's.
- **An aircraft's fuel upgrades now count while it flies about a map.** With **Aircraft fuel follows the engines** on (the default), an upgrade that makes an aircraft burn more, such as the Harrier's plasteel armour (15 % more fuel), was handed back on a map, so an armoured Harrier burned like a bare one there; between tiles it was already right. Now whatever changes an aircraft's fuel use in Vehicle Framework (any mod's upgrade, or your own Vehicle Framework fuel setting) changes what its engines burn on a map too, for the Harrier, Hind, Mongoose and any aircraft flying on the same rules. Ground vehicles and other aircraft already followed it and are unchanged. Nothing is read by an upgrade's name. Save compatibility: safe; nothing new is saved.
- **A field run now follows a paddock redrawn while it works.** A tractor or combine partway through a paddock kept working the cells the paddock had when it set off, so cells you took out of it (given to a neighbouring paddock, say) could still be sown, ploughed or harvested with the old paddock's crop. It now works only cells in the paddock as it stands. Found in an audit.
- **Art records no longer hold a path from the developer's PC.** The export records beside some textures named the full folder they were made in; they now name the file within the project. Nothing a player sees changes.

## [0.194.0] - 2026-11-20 - Draft

An articulated vehicle's rear half grips

### Added

- **A trailer can be marked as an articulated vehicle's driven rear half**, for D'thorga Farming's large tractor, the Thane T400 (the owner's choice of 20 November 2026: it bends on our own hitch). Its weight then counts as the vehicle's own, on driven wheels, adding grip, instead of as weight towed; the whole train weighs the same. What the rear half tows behind it is still towed. The tow forecast counts it the same way.

### Compatibility and limits

- **Nothing uses it yet**: the T400 is not built. Every trailer and tow works as before.
- No new settings.

## [0.193.0] - 2026-11-20 - Draft

A line of tows: a trailer behind a trailer

### Added

- **A vehicle on a hitch may tow in turn**, so a tractor can carry a plough and pull a cart behind it, as the owner chose for farming (both hitch points at once). Each vehicle in the line follows the one in front along its true path, and the vehicle at the front drives and pulls it all: its weight, its draught in the ground and its tow forecast count the whole line. Only a trailer or an implement joins a line; a vehicle on the recovery tow tows nothing; a line never loops; and at most three follow the vehicle that drives.
- **Hitch behind** on the vehicle in front adds to the end of its line; **Let go of** on a vehicle in the middle drops what is behind it. Each refusal says why.
- The fleet board lists every vehicle in a line under the one that drives; before, a third would have dropped off the list.
- A field run looks along the whole line for the implement that works, and lowers only that one: a cart or a second implement behind it stays lifted and drags nothing.
- For the content mods: a towed vehicle's comps are told when the hitch moves it to new cells, and an implement may be lowered by hand (D'thorga Farming's Lower button).

### Compatibility and limits

- **Nothing of ours uses a line yet**: it needs a towed vehicle with a hitch of its own, which D'thorga Farming's implements and the large tractor's rear half will have once they are built. Trailers and towing work as before.
- A line leaving the map goes with the vehicle that drives, each vehicle held by the one in front, and is meant to be set down behind it in order on arrival: worked out from the code, not yet seen. The world map's caravan lists show only the first vehicle behind.
- The most behind one vehicle (three) is an authored figure in the vehicle rules.
- No new settings.

## [0.192.0] - 2026-11-20 - Draft

Raiders arrive with the journey behind them: a raid vehicle's fuel says how far it came

### Changed

- **Another faction's vehicles arrive with the fuel their journey left them.** A raid's truck now arrives with a full tank less the fuel it burnt coming from its faction's nearest settlement, never below a fifth of a tank, in place of Vehicle Framework's random 45% to 85%. A raid from next door arrives nearly full; one from far away arrives low. It shows when you hole a tank: a leaking tank runs dry in seconds to a minute or so, sooner the emptier it came, leaving less fuel on the ground, and a raid vehicle that can no longer move is soon blown up by its own crew.

### Compatibility and limits

- Ground vehicles only. Aircraft, a faction's vehicles standing at its own settlements, and your own vehicles are left as before; so is everything with the figures-only option switched on.
- The trip's fuel uses Vehicle Framework's own speed and fuel figures over the straight distance; roads, terrain and rests are left out, a simplification. The fifth of a tank is an authored floor, so no raid arrives unable to move.
- Set once, when the vehicle first appears; a save already holding raid vehicles keeps theirs.
- No new settings.

## [0.191.1] - 2026-11-20 - Draft

Drawn icons for delivering, gathering, pouring, salvage and the last borrowed fittings

### Changed

- **Deliver, Drive back, Gather, Gather what and Pour have drawn icons** (the owner's picks of 20 November 2026), in place of the game's eject, haul and stone chunks pictures. Drive back no longer shows the depot's Go to bay arrow, which appeared twice on a truck with a bay.
- **Salvaged vehicle parts have their own picture**, a crate of used parts, instead of the drivetrain kit's.
- **Seven fittings and tunes have their own icons** instead of borrowing our nearest ones: the transmission cooler, gear-reduction starter, cab insulation, fuel heater, heavy-duty air filter, and the low, standard and high boost tunes.
- The heavy-duty brakes and the clutch kit keep their borrowed pictures until their redraws are picked.

### Compatibility and limits

- Pictures and icon paths only; no change in play. Safe with a running save.

## [0.191.0] - 2026-11-20 - Draft

Fixes from a fault-read of the field run and the bulk holds, and the field run ready for an implement behind a tractor

### Fixed

- **Fresh grain poured into a bin that had stood empty for weeks no longer spoils at once.** The bin's clock was weeks old, and the new load was aged for all of it; a bin is now brought up to date before anything is poured in, and an empty one starts its clock afresh.
- **A machine whose rows start against a wall, a river or the map's edge no longer gives up.** It starts each such row further in, where it fits, and once every row is done it drives the rows with work left from their other end, which also finishes a row a full tank had to leave.
- **A combine no longer unloads into another combine's tank.** Only bins, carts and silos take its grain.
- **A combine driving to a long cart stands side-on to it**, where its auger reaches, rather than ending up just out of reach and passing it by.
- **Pouring onto the ground lays a few heaps a moment**, not hundreds at once.
- **A destroyed bin or silo says what it lost.** It spills what fits on the ground and names the rest, which it could only lose silently before.
- Deleting a paddock while a machine waits for a driver no longer leaves a broken reference in the save.

### Added

- **A field run can be worked by an implement behind its vehicle**, such as a plough on a tractor's linkage or a drill on its drawbar: the run finds the implement on the hitch, lays its rows so the implement's strip covers them, and works the cells under the implement. Nothing uses it yet: the tractors and implements come with their pictures.
- For other modders: a field-work rule (an implement's draught by width, seed per cell, cleaned grain as seed), and Implements.Lowered, which says whether an implement on a hitch is working. A hitch's jack-knife limit of nought holds an implement straight behind, as the three-point linkage needs (shown by two new tests).

### Compatibility and limits

- Found by reading the code, not in play.

## [0.190.0] - 2026-11-20 - Draft

People in the machine: hours at the wheel make a practised driver, and a vehicle's regular driver feels its loss and its return

### Added

- **Hours at the wheel make a practised driver.** Everyone who drives or flies one of your vehicles while it moves gains practice at that kind of vehicle. A practised driver is easier on the brakes and tyres (down to 85% of a new hand's wear), and a practised pilot puts an aircraft down more gently after a hard or rolling landing (down to 60% of the wear). Half the gain comes after about 40 hours at the wheel of that kind, three quarters after 80. It never makes anyone faster. The vehicle's Systems tab shows the driver's practice, from new to it to seasoned, and each colonist's Records show their hours at the wheel.
- **A vehicle has a regular driver.** The colonist with the most hours at one vehicle, at least twelve, is its regular driver, named in the fleet board's pane. They feel it when it is destroyed (a memory of -6 for 10 days) or lost on the world map, dropped from a sling or left with a lost convoy (-4 for 8 days), and are glad when a lost vehicle is brought home again (+5 for 6 days). Each memory names the vehicle. Its logbook says when it is back home.
- **For other modders:** each person's hours of practice at any kind of thing, and the rule for what they give (Practice, PracticeRule), in the core.

### Compatibility and limits

- Every figure is authored, a believable ballpark: the hours, the gains and the moods. Practice counts only while the vehicle moves, from its slow update, so a short drive may not count at all.
- Only your own people gain practice. Other factions' drivers stay as before, and their vehicles have no regular driver.
- Switching off the driver system in the settings' list of systems also switches off the gentler wear. The memories and the hours are kept either way.
- Safe to add to a save in progress: hours start from nought.
- No new settings. The words are agent-authored, held for the owner's review.

## [0.189.0] - 2026-11-20 - Draft

What farm machines need, for any mod to use: a vehicle that works a field row by row, grain held in bulk, couplings, and the pull of an implement in the ground

### Added

- **A vehicle can work a field row by row by itself.** Given an area and an implement, it lays the area out in rows, drives each one, and its implement works the cells it passes over. When its hold is full it drives to the nearest bin or cart with room, empties, and goes back to the rows; every stop says why. D'thorga Farming's combine is the first to use it. With nobody aboard, the order calls a driver, as Deliver and Gather do.
- **Bins, carts and tanks can hold loose goods in bulk**, as one amount by weight rather than stacks. A Pour button empties one into another within reach of its auger, or onto the ground beside it as ordinary stacks. Goods keep as long as they would in the open and are lost when they spoil; a store with a fan blowing air through it keeps them longer while it has power.
- **Couplings.** A hitch can say which couplings it has (a drawbar, a pintle hook, a pick-up hitch, a ball, a three-point linkage) and a trailer which one it takes; a mismatch is refused with the reason, and an adapter fitted by upgrade joins them. Every hitch and trailer built before, ours and other mods', names none and joins anything as before (owner, 20 Nov 2026). Inspect text names a coupling where one is set.

### Changed

- **What a vehicle carries outside its cargo now weighs on its engine and on whatever tows it, whatever holds it.** Before, only a tanker's fluid did; now a grain tank's grain does too, and any other mod's store can.
- **An implement dragged through the ground loads the engine** (its draught), as rolling resistance does, and the tow forecast takes it into account. Nothing of ours drags yet; D'thorga Farming's plough will.

### Compatibility and limits

- For other modders: an implement is an IVehicleFieldWorker, a bulk store a CompPhobosBulkStore or CompPhobosBulkHold, a coupling a PhobosCouplingDef named in a PhobosCouplingsExtension, a draught an IVehicleDraught.

### Save compatibility

- Safe to add to a save. Nothing saved before changes.

## [0.188.0] - 2026-11-20 - Draft

No brakes means it cannot stop; a convoy is told when the snow comes; the gravship names a vehicle hanging over its edge; the fleet board redrawn

### Changed

- **Worn-through or wrecked brakes no longer stop a vehicle from driving.** A message says so once: it will not stop where you tell it. When it arrives it rolls on a few cells straight ahead, further the faster and heavier it is. People and animals in its way are struck; a wall, a solid piece of cover or another vehicle stops it, with damage to both. It can injure or kill. Its logbook says it could not stop. Colonists working by themselves (with Vehicles at Work) leave such a vehicle alone; your own orders, and Gather and Deliver, still go.
- **Colonists working by themselves also leave alone a vehicle with a worn-through clutch** (with Vehicles at Work).
- **The fleet board is redrawn around what each vehicle is doing and what it needs.** The list is grouped by place: each of your maps, each convoy, in flight, each garage, left parked in the wild. A heading folds its group away and says how many in it need attention. Each row says what the vehicle is doing (parked, driving, on the road and how far it has come, towing, set up and working, stranded) and the one thing it most needs. A trailer sits under what pulls it. A tick box shows only what needs attention, and a button shows one sorted list as before. The search box also looks in what a vehicle is doing and needs.
- **The fleet board has a pane beside the list for the chosen vehicle**: where it is hurt, its faults with what caused them, its journey so far, and the newest lines of its logbook. One click chooses a row; a click on the chosen row, the pane's button or Enter goes to it. The up and down arrow keys move through the list, so the page works from the keyboard.

### Added

- **A convoy is told when the snow comes or goes.** Select a convoy of yours on the world map: its inspect pane says in how many days snow reaches the ground where it is, or lifts, and the same for where it is going. Nothing is said when no change comes within 30 days.
- **The gravship's launch confirmation names vehicles standing partly off the ship's floor.** They come along, with part of each hanging over the edge; the game's own list already names those left behind.
- **The fleet board also lists what your vehicles became, and what you could take**: vehicles lying lost or wrecked on the world map, hulls waiting to be taken apart with the salvaged parts each gives, and other factions' vehicles standing unguarded that a colonist could claim. These have groups of their own at the bottom of the list. Before, a vehicle dropped from a sling or lost with its convoy was on no list at all.
- **For other modders:** the season ahead at any place on the world map, in words (WorldSeasons, WinterForecastRule), in the core.

### Compatibility and limits

- How far a vehicle rolls on and how hard it strikes are authored figures, a believable ballpark. It rolls straight ahead by the four compass directions, and only on a map: a convoy on the world map with no brakes is not affected. Other factions' vehicles never overrun.
- No new settings. The option to show figures only (no consequences) turns the overrun off, as it does every consequence.
- The fleet board is wider than it was, to make room for the pane. While it is open the arrow keys move through its list and no longer move the map behind it. It still reads the fleet only when opened, on Refresh and a few times a game hour while open, and nothing of it runs while it is closed.
- The words are agent-authored, held for the owner's review.

## [0.187.0] - 2026-11-20 - Draft

Exhaust in closed rooms, a cold-start alert, short circuits that reach a plugged-in vehicle, strangers carried to safety, water from rivers and tanks

### Added

- **Exhaust in closed rooms**, a new setting, off by default. A running engine or generator indoors fills the closed room with carbon monoxide by its real weight: about 70 g an hour at idle and twice that working hard, from a petrol car with no catalytic converter. In a closed single garage that is dangerous within about an hour and a half; doors, vents and gaps in the roof let it out. With D'thorga Medical, breathing it poisons people.
- **Vehicles won't start: an alert in a cold snap.** While one holds, or it is colder than -15 C, it names your parked vehicles that would not start now, and why.
- **A short circuit reaches a plugged-in vehicle.** When the grid shorts out, a vehicle whose hook-up lead joins it has its wiring shorted, as a hit on its battery would, and the fault says the surge came from the grid.
- **The air ambulance collects strangers.** A downed stranger who is no enemy (a refugee from a crashed pod, a hurt traveller) is carried aboard like your own people; set down, a colonist must still be told to rescue them.
- **The winch pulls another faction's abandoned vehicle**, where nobody is aboard and none of theirs stands armed nearby. It stays theirs until you claim it.
- **A helicopter's water bucket fills from a parked tank of water** (with Dubs Bad Hygiene, which brings water in tanks), as well as from open water.
- **A destroyed vehicle leaves its hull**, a new setting, on by default: yours or anyone's, where it fell, drawn as the vehicle. Taken apart, it gives **salvaged vehicle parts** worth a quarter of the vehicle, not its materials (Vehicle Framework already gives a quarter of those back where it is destroyed). A raiders' aircraft brought down still leaves nothing.
- **Salvaged parts pay for a part fitted at the salvaged grade**, at the same worth as the new materials they stand in for.
- **A lost convoy stays where it stopped**, a new setting, on by default. When the last colonist of a convoy dies on the road, its vehicles, their cargo and anyone else aboard wait on the world map as a lost convoy, and a caravan can come back for them. Each vehicle's logbook says it was left behind.
- **For other modders:** a room gas can be added by its real weight (Effect_PushGas, GasMassRule, a gas's molar mass and what its full concentration stands for), and a condition's cause can be told in its own words.

### Save compatibility

- Safe to add to a save. A hull, a lost convoy and salvaged parts are ordinary things and places of the game; a sling wreck from an earlier version loads as before. Removing D'thorga Framework takes lost convoys and salvaged parts with it: recover the convoys first.

### Compatibility and limits

- New setting: **Exhaust in closed rooms** (off), in D'thorga Framework's vehicle settings, Display, sound and stories page, Stories section.
- New settings: **Destroyed vehicles leave a hull** (on) and **Lost convoys stay where they stopped** (on), in the same section.
- A hull is the vehicle's own frame at a tenth of its health, as Vehicle Framework makes it; repairing one does not make it a vehicle again. The salvaged parts borrow the drivetrain kit's picture until they have their own.
- One exhaust figure serves every engine: diesels really idle cleaner and small generators far dirtier. A map cell is taken as holding 3 cubic metres of air, and the gas's full concentration as 1,600 ppm; both authored.
- The water bucket takes its water from the tank when the run is ordered, not at the dip: a simplification.
- The words are agent-authored, held for the owner's review.

## [0.186.0] - 2026-11-20 - Draft

A setting to quieten vehicle messages nobody asked for

### Added

- **Vehicle messages nobody asked for** (owner's choice, 20 Nov 2026), on D'thorga Vehicle Systems' Display, sound and stories page: **Every message** (the default, as before), **Only troubles** (breakdowns, fires, damage, losses and threats still show; routine news such as a fitting finished or a tank topped up does not), or **None: letters only**. Answers to your own orders always show, whatever you choose (a refusal saying why, a caution, a confirmation), and so do letters. It works on every vehicle message, those added later included, by looking at what kind of message it is and whether a click of yours caused it.
- **For other modders:** MessageLevelRule in the core's rules, game-free: which kinds of message a level hides.

### Save compatibility

- Safe to add to a save. The setting is saved with your mod settings, not in a colony.

### Compatibility and limits

- It hides only messages from D'thorga's vehicle systems. Six other mods in a large list (Block Unwanted Minutiae, the Hind and the Mongoose among them) also sit on the game's message method, each for its own messages; this leaves theirs alone.
- At Every message it costs nothing. At the other two, each vehicle message nobody asked for costs one look at where it came from: messages are rare, so this is not felt.

## [0.185.0] - 2026-11-20 - Draft

Unwise orders go ahead with a warning, and their consequences follow

### Changed

- **Cut the engines: a new button on an aircraft in the air.** Its text says plainly what follows, and then it happens: the aircraft falls where it is, everyone aboard is hurt as in a fall with no power, a load on the hook drops, and over a building, rough ground or water it is wrecked. Switching the engines off the ordinary way still lands it first, as before.
- **An overloaded lift, or a lift in a storm or high wind, is no longer refused.** Choosing the load warns first; at lift-off the hook's mount loses health by the share the load is over today's limit, plus a quarter in weather that grounds a lift. A mount strained to nothing gives way: the load drops back a few metres and the hook is gone until the mount is repaired.
- **A recovery tow heavier than the truck should take is no longer refused.** A warning says so, and the tow goes, slowly; the weight wears the truck's brakes and clutch faster, as every tow's weight already did.
- **A worn-through clutch no longer stops a vehicle.** A message says so once; the clutch still takes up a quarter of the drive, so the vehicle crawls and labours until a mechanic fits a new one.

### Added

- **Coming down hard goes in the aircraft's logbook**, and everyone aboard who walks away from it may turn up in art (a new tale).

### Compatibility and limits

- These follow the owner's choice of 20 Nov 2026, "warn, then allow": an extreme order the player gives knowingly has its full consequence. How much a hook mount loses per lift is an authored figure, not a measured one.
- The worn-through clutch slows a vehicle only with the full drivetrain model (the default); with "Drivetrain shown, speeds unchanged" it crawls at its author's speed.
- No new settings. The words are agent-authored, held for the owner's review.

## [0.184.0] - 2026-11-20 - Draft

Settings pages: search, changed only and a reset, in every D'thorga settings window

### Added

- **Every D'thorga settings window is now laid out like the game's own Options window** (owner's choice, 20 Nov 2026: the windows had become "quite the mess and rather difficult to find anything"): its pages down the left; a search box above them that searches every page, by each setting's name and tooltip; a **Changed only** tick that lists just the settings you have changed, each marked with an amber dot; and **Reset this page to defaults** at the bottom of each page, after asking. It opens on the page you used last, and you can type into the search box straight away.
- **A setting that needs a restart says so beside its name**, and closing the window after changing one lists them. At the main menu it offers to restart the game at once; in a colony it asks you to save and restart when it suits you.
- **The vehicle settings have an entry of their own, D'thorga Vehicle Systems** (owner's choice), in ten pages: Which vehicles; Systems; Engines and driving; Aircraft and sling loads; Steam and electric; Dangers and raids; Repairs, service and fittings; Cabs, camps and caravans; Display, sound and stories; and Removing. They were one scroll of some sixty rows under D'thorga Framework: vehicle systems, most of them under an Engines heading.
- **D'thorga Framework's own window has four pages**: General (gases, what things are built from, topping up, sound), Log and reports, Detailed logs, and Testing.
- **For other modders:** SettingsBook, SettingsPage, SettingsList and SettingsBookMod in the core, for a settings window of pages. Each row takes the setting's default, which gives it the changed mark, the Changed only list and the reset; several Mod classes may share one entry. The older SettingsUi helpers stay for windows not yet moved.

### Changed

- **Vehicle system sounds on other mods' vehicles too** moved from D'thorga Framework's window to D'thorga Vehicle Systems' Display, sound and stories page. Its saved value is kept.
- **Show gases at the mouse** is shown only in dev mode, the only place it worked; outside it, the tick did nothing.

### Save compatibility

- Safe to add to a save. Every setting keeps its saved value; only where it is shown has changed. Nothing new is saved in a colony.

### Compatibility and limits

- D'thorga Medical 0.19.0 and D'thorga Patches 0.27.0 move to the same pages; older versions of them keep their old windows and still work.
- D'thorga Factory Additions (two settings, shown only with Dubs Bad Hygiene, and no need of this mod) and the radio framework (on the back burner) keep their windows as they were.

## [0.183.0] - 2026-11-20 - Draft

With Vehicles at Work, colonists leave alone a vehicle that driving would wreck

### Added

- **With Vehicles at Work, its colonists no longer take out a vehicle that is boiling over, has under a tenth of its coolant or has no oil pressure** for trips or hauls of their own, and that mod's "why it won't go" line says why. Your own orders still drive it, and so do Deliver and Gather. Once a mechanic has refilled it, or it has cooled, they use it again. Found after a burnt dirt bike went on being ridden with no coolant until its head warped (owner's go-ahead, 20 Nov 2026: "implement both").
- **For other modders:** a stage that driving would wreck can say so in XML with the new effect Effect_KeepFromWorkTrips and a reason, as a refusal to move does; the vehicle's systems read it as WorkTripRefusal.

### Save compatibility

- Safe to add to a save. Nothing new is saved: the refusal is worked out from the vehicle's current readings.

### Compatibility and limits

- Without Vehicles at Work nothing changes, and with the show-only setting on it does nothing. Only the player's vehicles are held back.
- A trip already under way may still finish: that mod asks its tests before driving off.
- The three faults and the tenth of a fill are the agent's choice; overheating is left out, as it costs the engine only a little.

## [0.182.0] - 2026-11-20 - Draft

The driving a vehicle does on an errand of its own is one shared piece, ready for farm machines

### Changed

- **The gathering run, Deliver and the call for a driver now drive through one shared base that other errands can use.** Starting the engine and handing it back, ordering a drive, noticing a drive that is stuck, stopped short or interrupted by another order, and calling for a driver were written three times inside the gathering run; they are now written once. Nothing a player sees or presses changes. It is the groundwork for D'thorga Farming's harvest run, which will drive the same way (owner's choice of 19 Nov 2026 to share it in the build, and the owner's word of 20 Nov 2026 to start building).

### Save compatibility

- Safe to add to a save. A gathering run or a delivery under way when the game was saved resumes as before: every saved key is unchanged.

### Compatibility and limits

- For other modders: an errand of your own can build on the shared base (CompPhobosVehicleRun) and its rule (VehicleRunRule).
- The gathering run has not been tested in game either (check 201), so its first test also checks this change.

## [0.181.0] - 2026-11-20 - Draft

Vehicles keep their story: every fault says what caused it, a logbook remembers each vehicle's life, and a stranded convoy says so

### Added

- **Every fault on a vehicle's part says what caused it.** Under the fault on the Health tab, and in a diagnosis report, a grey line names the hit that did it (a bullet, a blast, a fire) or the reading that strained it ("coolant temperature (boiling)"), how long ago and where: "Cause: a bullet hit, 2 hours ago, at Amber Anchorage". Causes are kept on every faction's vehicles, so a captured truck's faults say why too.
- **A Logbook tab on every vehicle of yours**, on the map and on the world map: each journey with its distance in km, the fuel burnt and who drove; each repair and service with the mechanic's name; each fault with its cause; tows, winch recoveries, the day it came under fire, and the day you took it from another faction. It keeps up to 200 entries, the oldest going first. Only your own vehicles keep one; a captured vehicle's begins at its capture.
- **Journeys are reported.** A journey begins when a vehicle leaves a map in a convoy or flies off, and ends when it stands on a map again; its end goes in the logbook. One that went wrong on the way (a new fault, the convoy stranded, someone aboard hurt) also sends a letter saying how it went.
- **A Convoy stranded alert.** When a vehicle holds its convoy up on the world map (it will not move, or its tank is empty), the alert names it, says why, what the convoy carries that could fix it there, and how far home is. The choice of what to do stays yours: fix it where it stands, camp, send for parts or a tow, or leave it.
- **Colonists remember their vehicles too.** Three new records: kilometres driven (about 30 km to a stretch of the world map), vehicle repairs, and vehicles recovered with a winch. Three new tales for art: a winch recovery, a roadside repair far from home, and a long journey of 10 stretches or more.
- **For other modders:** a logbook any thing can keep, with its own tab and entry kinds written in XML; a note of what caused a condition; places on the world map in words with distances in km. All in the core, naming no vehicle.

### Changed

- **Repairs and services at a convoy's halt now use the whole convoy's cargo**, not only the broken vehicle's own: the spare parts can ride in any vehicle of the convoy, as the fuel already could.

### Save compatibility

- Safe to add to a save. Each vehicle of yours saves its logbook, the journey under way and the cause of each fault; faults from before this version have no cause line. Removing D'thorga Framework takes them with it, as it takes the rest of the vehicle systems.

### Compatibility and limits

- New setting: **Letters for troubled journeys** (on), in D'thorga Framework's vehicle systems settings, new section **Stories**. Every journey goes in the logbook either way.
- The words of the logbook, records and tales are agent-authored, held for the owner's review.

## [0.180.0] - 2026-11-20 - Draft

Chaff and flares are loaded into an aircraft's dispensers by haulers, not carried as cargo

### Added

- **An aircraft with chaff and flare dispensers has a magazine for them, and colonists doing hauling work fill it.** Cartridges sit in the dispensers, not in the cargo, so no aircraft's cargo rules stand in the way any more. A hauler carries cartridges from storage to a parked aircraft once ten or more are missing, and fills it. The pilot can still board meanwhile; an aircraft that takes off ends the trip.
- **The inspect text of your own aircraft says how many cartridges are loaded**, as Chaff and flares: X of Y cartridges loaded.
- **Enemy aircraft with dispensers carry cartridges too**: each arrives with a quarter to three-quarters of its magazine, in whole salvos. One you capture keeps what is left.
- **Topping up now covers vehicles as well as machines and mechanoids**, for any mod: a topping-up Def names a vehicle's store as it names a machine's.

### Changed

- **Salvos are fired from the dispensers' magazine.** Cartridges in an aircraft's cargo are never fired; the salvo button and the warning messages say so.
- The setting Keep machines and mechanoids topped up now also covers aircraft dispensers; its description says so. Its label and default (on) are unchanged.

### Balance

- How full a magazine can be is set by each aircraft's loadout (a fit that names none holds 30). Ten missing before a hauler walks out, and the quarter to three-quarters for enemy aircraft, are authored and held for the owner's review.
- A loaded magazine weighs on the engines as a gun's loaded rounds do, and takes no cargo room.

### Save compatibility

- Safe with a running save. **Cartridges already in an aircraft's cargo move into its dispensers once**, when it is first looked at, as many as fit; any more stay in the cargo for you to unload or keep.
- Taking our systems off a design through the settings drops its magazine, and the cartridges in it, at the next load.

### Compatibility and limits

- The fill level setting cannot lower a magazine: a magazine always fills completely. Nothing unloads a magazine yet.
- (test row 254; rows 139 and 143 now load cartridges this way).

## [0.179.0] - 2026-11-20 - Draft

The second parts pass: an electric motor, actuators for servos, and two drivetrain kits for the heaviest

### Added

- **An electric motor at the vehicle parts bench**, with its own picture (the owner's pick): 25 steel and 4 components, after vehicle parts. The depot bay stores it.
- **New parts roles** for parts bills, any mod's to use: a generator and an electric motor (an electric motor, whole), and a lighting harness (5 steel and a component) for a towed thing's lights.
- **Research can be set aside**: a research tab marked so is out of view in a colony that has put no research into it, and shows as before in one that has, in the game's research window and in Nice Research Tab. Nothing is unloaded. Any mod may mark its own tab (needs Vehicle Framework, whose part carries it). D'thorga Vehicles' submarine tab is the first.

### Changed

- **A destroyed traction motor is replaced with an electric motor**, two on a vehicle of 15 tonnes or more (it cost 40 steel and 8 components). Trains of the Rim's locomotives included. An electric vehicle's traction battery still costs its materials.
- **Other mods' aircraft's servos are replaced with a hydraulic actuator**: Vanilla Vehicles Expanded's aircraft, the Cherokee and RimArrow's helicopters (they cost 12 steel and 2 components, as a small pump). They still bleed hydraulic oil when hit.
- **A colony that still accepts raw materials pays an actuator's own steel and components** for any destroyed ram or servos, in place of the actuator, as with drive belts.
- **A built thing of 15 tonnes or more takes two drivetrain kits.**
- **The recovery winch is built round an electric motor**: a motor, 65 steel and 1 component (it was 90 steel and 5 components).

### Balance

- The motor's recipe, work, skill and worth (210) are authored, near what it is made of, and held for the owner's review (docs/development/parts-bills.md, the second pass).

### Save compatibility

- Safe with a running save. **Finish or cancel any vehicle frame being built before installing**: a frame keeps what was delivered and then asks for the new list. A recovery winch already fitted stays fitted.

### Compatibility and limits

- Replacing another author's aircraft's destroyed servos, or a locomotive's traction motor, now asks for one of our parts: a hydraulic actuator, an electric motor.
- Nice Research Tab is reached by name: if an update renames what it reaches, that part stands down and the tab shows again.

## [0.178.0] - 2026-11-19 - Draft

Aircraft and turbine parts: five new parts at the vehicle parts bench, and a turbine worth what is in it

### Added

- **Five new parts at the vehicle parts bench**, each with its own picture (the owner's picks): a **turbine blade set** (35 plasteel and an advanced component, after turbine engines), a **reduction gearbox** (60 steel, 20 plasteel, 8 components, after turbine engines), a **flight computer** (10 steel, 2 gold, 4 components and an advanced component, after vehicle parts and Fabrication), a **hydraulic actuator** (30 steel, 3 components, after vehicle parts) and a **hot-section kit** (10 plasteel, 3 components, after turbine engines). The depot bay stores them all.
- **New parts roles** for parts bills, any mod's to use: rotor blades (40 plasteel a rotor, or 45 of Rimefeller's composite), a drive shaft, flight control, a hydraulic actuator and landing gear (30 steel, 2 components and 10 chemfuel a leg).

### Changed

- **The gas turbine assembly is built around a turbine blade set**: 100 steel, 15 plasteel, 14 components, an advanced component and a blade set, worth about 1,550 (it was about 600, beside RimThunder's turbine at 2,500).
- **A turbine's hot-section overhaul uses a hot-section kit**, made from what it took before. A colony that still accepts raw materials for services pays plasteel and components as before.
- **A destroyed rotor gearbox is replaced with a reduction gearbox**, on every helicopter whose gearbox, transmission or rotor mast drives its rotors (it cost 30 steel and 4 components). Where an aircraft names only its rotor mast, the mast stands for the whole drive.
- **A destroyed avionics bay is replaced with a flight computer**, on every aircraft (it cost a little steel, by its size).

### Balance

- Recipes, work, skill and worth of the new parts are authored, each near what it is made of, and held for the owner's review (docs/development/parts-bills.md, aircraft and turbine parts).

### Save compatibility

- Safe with a running save. **Finish or cancel any vehicle frame being built before installing**: a frame keeps what was delivered and then asks for the new list. A hot-section overhaul already due waits for a kit, unless the colony still accepts raw materials.

### Compatibility and limits

- Replacing a destroyed turbine, gearbox or avionics bay on another author's aircraft now costs more: a turbine assembly worth 1,550 (or RimThunder's turbine), a reduction gearbox, a flight computer.

## [0.177.0] - 2026-11-19 - Draft

A truck with nobody aboard calls for a driver when told to Deliver or Gather

### Added

- **Deliver and Gather work with nobody aboard**: press either on a truck with no driver and it waits for one, saying so. A colonist with **Drive** work comes, takes the wheel, and the delivery or gathering starts. Press the button again (it now says **Stop waiting**) to call it off. With a driver already aboard it starts at once, as before.
- **A new work type, Drive**, for taking the wheel of a waiting vehicle. **With Vehicles at Work, it is that mod's own Drive work instead**, so there is one Drive column, and its list of who may drive each vehicle is obeyed. **Drive starts switched off for everyone**: tick it in the work tab for the colonists you want driving.
- With Vehicles at Work, its colonists no longer take a truck that is waiting for a driver on a trip of their own.
- For modders and our own later machines: any vehicle part can call for a driver the same way (the shared driver call in the vehicle systems).

### Save compatibility

- Safe with a running save. A truck waiting for a driver is saved waiting, and calls again on loading.

### Compatibility and limits

- A truck still waiting starts its work as soon as anyone is aboard to drive it, even someone you put there for another reason: press **Stop waiting** first if you want it for something else.
- If Vehicles at Work is added to or removed from a running save, the Drive column's priorities are set again by hand: the two are different work types.

## [0.176.0] - 2026-11-19 - Draft

With Vehicles at Work, a vehicle with a depot bay is parked in its bay

### Added

- **With Vehicles at Work, a depot bay is the parking place of the vehicle assigned to it.** When that mod brings a vehicle home (its Drive work returning a vehicle left idle, or a colonist bringing one back), a vehicle with a bay goes to the bay's pad instead of a parking lot, so it refuels there and is serviced faster. Only vehicles you have switched on for its trips or hauling are ever moved, as before; your own Go to bay is unchanged.
- **A bay with a vehicle counts as a parking lot**, so its Drive work also brings vehicles home on a map that has bays and no lots.
- A vehicle with a bay counts as parked properly only on its bay's pad.

### Compatibility and limits

- Without Vehicles at Work nothing changes. It names that mod's parking helpers by name and stands down by itself if they change.
- If another vehicle stands on the pad, or there is no way there, that mod parks it in a lot as before.
- It drives in as that mod drives, so it may stop facing either way; it is in the bay as long as its middle is on the pad.

## [0.175.1] - 2026-11-19 - Draft

A truck working by itself obeys worn-out brakes; a stockpile's unloading mark flies with the gravship

### Fixed

- **A truck gathering or delivering by itself now refuses to drive when its own faults forbid it**: worn-out brakes, or another fault that stops your own orders, now grey out Gather and Deliver with the same reason, and end a run under way at its next drive. Before, the errand drove it anyway, though a right-click order would not.
- **A stockpile zone keeps its "Vehicles may unload here" mark through a gravship flight.** The game remakes every stockpile aboard on landing; the mark now goes with it. Storage buildings always kept theirs.

### Balance

- **A truck working by itself gives up a stuck drive sooner**: after about 10 seconds standing still (600 ticks), not about 33, and tries the next thing or the next spot. Authored, from Vehicles at Work's much shorter wait.

### Save compatibility

- Safe with a running save. Marks set on stockpile zones with 0.175.0 are carried over once on loading.

## [0.175.0] - 2026-11-19 - Draft

Trucks unload by themselves at storage you mark: "Vehicles may unload here", and Deliver

### Added

- **"Vehicles may unload here", a new switch on every storage building and every stockpile zone**, beside "Vehicles may load from here". A truck unloading by itself makes only for storage with it on. **The bulk bunker starts with it on**; shelves, hoppers, other mods' storage and every stockpile zone start off.
- **Deliver, a new button on the Talus** (no loading grab needed): load it any way you like, press Deliver, and the driver takes the load to the nearest marked storage that takes it and has room, backs up to it tail first and tips only what that storage takes. When one is full, or takes nothing more of what is aboard, it moves on to the next. Spare parts stay aboard.
- **Drive back after delivering, a switch beside Deliver**, on to start: once a delivery is done the truck drives back to where it started, facing the way it faced, ready to be loaded again. Switched off, it stays at the last place it unloaded. Each truck keeps its own choice.
- **Gathering can unload at any marked bay**: Gather what's Unload at has a new choice, "any marked bay, nearest with room". The truck tips at the nearest marked storage with room and moves on to the next when one fills, instead of ending the run.
- One message at the end of a delivery says how many things it put down in how many stops, why it stopped, and whether it drove back.

### Save compatibility

- Safe with a running save. Bulk bunkers already built count as marked; everything else starts unmarked. The switches and the truck's choice are saved with them.

### Compatibility and limits

- A stockpile zone's switch adds one button to the zone's own buttons through a small patch (zones have no other way in). TD Enhancement Pack also adds buttons there; both only add.
- On a stockpile zone the truck tips onto the cells behind it, so some may land just outside the zone; your haulers carry them in.
- The Deliver button's picture is the game's own eject picture, and the drive-back switch reuses the depot's "go to bay" picture, until ours are drawn.

## [0.174.0] - 2026-11-19 - Draft

Weapons used up when fired are told apart from guns; switching an aircraft's engines off in the air lands it; take-offs wait for the rotors; helicopters sound their flight

### Added

- **Switching an aircraft's engines off in the air lands it**: it sets down on the nearest clear spot within about 15 cells and shuts down there, as the owner chose. Where it cannot land just then, or nowhere is clear, its engines are kept and it says why. Switching them off on a take-off roll stops the take-off where it is.
- **A take-off waits for the rotors**: once ordered, a helicopter holds on the ground until its rotors reach 85 % of their speed, saying so, then lifts or rolls. An aircraft loaded in the air, or arriving from another place, has its rotors at full.
- **The stock helicopters sound their rotors all through a flight on our own flight** (the Cherokee, Louie and Mosquito, each with its own author's rotor sound), from take-off to touch-down. A journey's start hands the sound to Vehicle Framework's own, so two are never heard at once. The Osprey keeps its own engine voice.
- **A raid's aircraft each land at their own spot**: each makes for a spot round your colony away from the spots the raid's other aircraft hold, instead of all heading for the same best spot and circling for another.
- **Aircraft sent to one spot together spread out**: select several on our flight and right-click a spot, and one flies to it while the others take places in a ring round it, spaced by their size, instead of all crowding onto one cell.
- **No hovering over a map in space**: an aircraft on our flight refuses to take off there, saying why, unless Vehicle Framework says it flies in space.
- **Nobody takes apart an aircraft in the air**: one marked for disassembly waits until it has landed. Before, Vehicle Framework's disassembly slipped past our in-air guards, so someone could take it apart while it hovered.
- **For modders: a shared rule telling weapons used up when fired from guns** (SingleUseWeapons). A grenade, a satchel charge or a one-shot rocket launcher counts as single-use from what its attack does, the game's own one-use attack or Combat Extended's, never from its name. D'thorga Patches 0.26.0 uses it so soldiers go back to their guns.

### Compatibility and limits

- Nothing changes in play by itself. Safe to add to and remove from a running save.

## [0.173.2] - 2026-11-19 - Draft

Vehicle lights come on in the dark, not only at night by the clock

### Fixed

- **Headlights and work lamps come on whenever it is dark, an eclipse or dusk included**, not only between 19:00 and 06:00 by the clock. They now read the sky's light on the vehicle's map, as the game's own sense of dark does; off the map, in a caravan, the clock still decides. Before, during an eclipse they went on waiting for dark (the owner's screenshot, 19 Nov 2026, at 17h). The same goes for other factions' headlights and for a drill rig without work lights, which now slows in an eclipse as at night.

### Compatibility and limits

- Under a thick roof at midday the sky still reads bright, so lights there wait for the evening. Navigation lights still follow the clock.

## [0.173.1] - 2026-11-19 - Draft

A cancelled journey no longer leaves a helicopter's sound playing

### Fixed

- **A journey cancelled by a new order, or ended by coming down, no longer leaves the aircraft's take-off sound playing.** The Cherokee's and Mosquito's helicopter sound started as a journey began and stopped only once the aircraft left the map, so after such a journey it went on after landing, and switching the engines off could not stop it (a reload did). This is the likeliest cause of the Cherokee's engines seeming impossible to shut off.

### Compatibility and limits

- Our flight still plays no helicopter sound of its own while flying about a map; that is a separate piece of work.

## [0.173.0] - 2026-11-19 - Draft

A helicopter's rotors turn on our own flight; landings end with the engines off; a wreck sets its cargo down safely

### Added

- **A helicopter's rotors turn on our own flight**: they spin up over a few seconds once its engines start, turn all through the flight, and run down to rest over about ten seconds after its engines stop. They turn at the full speed the aircraft's own author drew for its take-off (the Cherokee's, the Louie's, the Mosquito's). Before, Vehicle Framework turned them only in its own take-off animation, which our flight replaces, so they stood still.

### Fixed

- **A landing on our own flight ends with the engines off**, as Vehicle Framework's own landings do: after touching down, rolling in or coming down hard, the aircraft stands parked, burns no fuel and its rotors run down. Start the engines again to take off. Before, the engines ran on after landing.
- **An aircraft wrecked where it could not land no longer throws an error**: its cargo is set down on open ground beside the wreck before the wreck is made. Before, the game's own drop failed over the building or rough ground it came down on, and the aircraft stopped ticking.
- **The verbose log for "Vehicle systems" now says why an aircraft's engines could not be stopped**, after landing or in the air, so a repeat of the owner's report can be traced.

### Compatibility and limits

- The spin-up and run-down times are authored. The Osprey is unchanged: it has no rotor overlays of Vehicle Framework's kind.
- The owner's report that the Cherokee's engines could not be stopped at all was not reproduced from the save or the log: the save of 18:27 had it parked with its engines off. If it happens again, the verbose log now names the cause.

## [0.172.0] - 2026-11-19 - Draft

Gathering through a fight

### Added

- **A gathering run may keep working while enemies are about**, where its vehicle's design names the protection that allows it and that upgrade is fitted: a choice in Gather what, "When enemies come: stop / keep working", which starts on stop and is saved with the vehicle. D'thorga Vehicles' Talus is the first, with its armoured cab.

### Save compatibility

- Safe with a running save. The switch is saved with the vehicle; it starts off.

## [0.171.1] - 2026-11-19 - Draft

Traps no longer go off under aircraft in the air

### Fixed

- **A trap no longer goes off under an aircraft flying over it on our flight.** An aircraft in the air still stands on the cells beneath it, and traps took it for something walking over them: the owner's Cherokee was brought down by traps every time it flew home. Once it is down it is a vehicle on the ground, and a trap beneath it may go off as under any other.
- **An aircraft brought down onto a trap lands hard instead of being wrecked.** A trap is something a vehicle drives over; a chosen landing spot with a trap on it is still refused.

### Compatibility and limits

- VTOL Vehicle and the Harrier already keep traps from going off under their own aircraft; this does the same for ours.

## [0.171.0] - 2026-11-19 - Draft

Lights switch themselves; work lamps from a design's own upgrade; lights that wait say why

### Added

- **Headlights and work lamps switch themselves, by default.** Headlights light at night while a vehicle is driven or its engine runs, and go out once it is parked with the engine off. Work lamps light at night while it stands still with your people near it, and go out an hour after the last one leaves; with the engine off and no power cable they light only while the battery is more than half full, so it can still start. Each vehicle's headlights and work lamps buttons then mean "may switch themselves on" (on): switch one off to keep that vehicle dark. New setting **Lights switch themselves**, on by default; off, the buttons switch the lights by hand as before.

### Fixed

- **The drill rig's and survey truck's own Work lights upgrade now gives working lamps**: a work lamps button, light round the vehicle and a draw on its battery. Before, it only kept the drill at full pace at night.
- **Switched-on lights that are waiting now say what for** in the Systems tab (waiting for dark, a stop, people near or a driver), instead of "standing by". Switched-on work lamps by day, or on a moving vehicle, light nothing and draw nothing by design, and read as broken.
- **Work lamps follow their button, and go out as the vehicle sets off, at once**, not a few seconds later.

### Save compatibility

- Safe with a running save. Lamps switched off by hand before this version are not kept dark by it: with the new setting on, each vehicle's lights may switch themselves on until its button is switched off.

### Compatibility and limits

- The rules and figures (8 cells, an hour, half charge) are the agent's, for the owner to revise.
- Other factions' vehicles are unchanged: their headlights burn while they drive at night, and their work lamps never light.

## [0.170.1] - 2026-11-19 - Draft

Our own flight's six buttons have their drawn pictures

### Changed

- **Take off, Fly to, Hold here, Land here, Circle here and the circle size button have drawn pictures**, the owner's picks from a local run, in place of the plain stand-ins drawn in code.

### Compatibility and limits

- Pictures only; nothing else changes.

## [0.170.0] - 2026-11-19 - Draft

The log says when D'thorga code was part of an error

### Added

- **After an error whose trace shows D'thorga code on its path, the log says so in one line**, quoting the error's first line, naming where our code was and which D'thorga mod it belongs to, so that a report of it reaches us and not only the other mod's author. It looks for a frame of our own code and, where Better Stacktraces or Harmony adds patch lines to a trace, for a D'thorga patch on a method on the path. It says D'thorga was on the path, never that D'thorga caused the error. Once for each kind of error, at most 50 lines a session; an error while a save loads is noted once the game is running. New setting **Say when D'thorga code was part of an error**, on by default.

### Compatibility and limits

- Changes nothing in play; safe with a running save.
- It cannot see our code in a trace another mod has cut short (a mod that catches an error and throws it again starts its trace afresh), and sees our patches only where the trace carries patch lines.
- Errors only: warnings and informational lines are not read.

## [0.169.0] - 2026-11-19 - Draft

Drawn icons for fire modes and the line fittings; an aircraft's landing and fast-rope sounds

### Added

- **An aircraft on our own flight can have its own landing and fast-rope sounds,** named in its Def: the landing plays as a descent or rolling landing begins, a fast rope at the foot of the lines as each person starts down. The V-22 Osprey is the first.

### Changed

- **A gun's fire-mode buttons, the fast-rope bar, the rescue hoist and cabin oxygen have drawn icons,** the owner's picks of 19 November 2026, in place of the stand-ins drawn in code; cabin oxygen had no picture before.

## [0.168.0] - 2026-11-19 - Draft

A saved object whose class cannot be built empty can be loaded

### Added

- **For modders: a second try at loading a saved object whose class has no constructor without arguments** (DeepLoad.RetryWithEmptyArguments, with the game-free ConstructorDefaultsRule). The game cannot rebuild such an object from a save at all. Called where the game's own load has just left nothing, it builds the object through the constructor it does have, with empty values, and the object then reads its saved values as any other would. D'thorga Patches 0.25.0 uses it for a raid that could not be loaded. No change in play by itself.

### Compatibility and limits

- Nothing changes without a mod that calls it. Safe with a running save.

## [0.167.0] - 2026-11-19 - Draft

The research tab laid out so no line crosses a project

### Added

- **A vehicle's design may say where added parts sit.** The systems add a generator, battery, starter and cabin fittings to every aircraft beside its engine; a design whose engine is out on a wing can now place them in the body instead.

### Fixed

- **The D'thorga research tab is laid out so no line runs through another project.** Thirteen lines crossed other projects' boxes. Every project that needs vehicle parts now sits in the next column, the trailers' fittings and the Osprey after them, and the medical projects in their own columns at the top. Positions only: research done stays done.

### Compatibility and limits

- The layout is an agent's, for the owner to revise.

## [0.166.0] - 2026-11-19 - Draft

Our own flight: the last ten points found by the Osprey's read before testing, fixed at the owner's word

### Fixed

- **Ground fire no longer catches an aircraft in the air.**
- **With the drivetrain model set to less than full, the flight no longer judges the engines**, as the rest of the engine model does not.
- **Sent to land on a spot on the map it is on, an aircraft flies there and lands**; before, it went out over the edge and came back.
- **A rolling landing looks at its whole strip as it arrives**; blocked, it lands straight down if it can hover, or circles and says why.
- **A crash that wrecks an aircraft leaves its wreck**, as Vehicle Framework's own destruction does (a raiders' leaves none); shot down in the air, everyone aboard is hurt by the fall.
- **Anyone working on, boarding, loading or refuelling an aircraft stops as it leaves the ground.**
- **An aircraft in the air keeps flying when an upgrade is fitted or removed**; before, it could stop ticking, and so stop flying. The same for slings and litters.
- **An aircraft coming in over the edge looks along the whole edge for a place that wipes nothing.**
- **A hoist without power is wound by hand, slowly**, rather than stuck; whoever is on a line goes on living while there (needs, wounds).
- **The Cherokee and the Louie fly water drop runs again with Stock helicopters fly over the map on**, starting from the ground.

### Compatibility and limits

- Found by a read of the code before testing, not in play.

## [0.165.0] - 2026-11-19 - Draft

The Hind lifts and sets down a sling load from a hover

### Added

- **The Hind lifts a sling load from a hover too.** In the air, Lift a vehicle sends it to hover beside the load once it is hooked up, and the hook takes it; Set load down here lowers it at a chosen spot; Emergency release drops it where it hangs. It flies on its own flight as before; landed with a load still on, the load is set down beside it once it is down.

### Compatibility and limits

- The Hind's height for a release's fall is authored (up to 30 m), as its flight gives none in metres.

## [0.164.0] - 2026-11-19 - Draft

Our own flight: faults found by the Osprey's first read before testing, fixed

### Fixed

- **Someone killed aboard an aircraft in the air now leaves a body** with their gear; before, both were lost.
- **An aircraft taken off a map while in the air** (a caravan formed with it, the map removed) no longer comes back "flying" at its old place; whoever was on its ropes or hoist goes back aboard.
- **Land here can no longer be given while it is already settling onto a spot**: before, it came down where it was but stood on the new spot.
- **Spots and strips too near the map's edge are refused**, saying so; before, an aircraft could fly at one for ever, or roll at walking pace without end. A take-off roll held at the edge lifts off there, and a landing roll stops there.
- **With nobody left who can fly it, or its engines refused**, an aircraft in the air comes down once; before, the game's refusal repeated every moment while it hovered on.
- **Every departure over the map's edge no longer throws an error** as the aircraft leaves.
- **People are slowed under a hovering aircraft and its landing spot, and no longer under its old pad or its path**: the ground it leaves, lands on and hovers over is worked out again, as Vehicle Framework's own vehicles do.
- **A forced landing over trees, bushes or rubble is a hard landing that crushes the plants**, not a wreck; a wreck is over a building, another vehicle, impassable ground or deep water, as designed. A chosen landing is refused over them, saying so.
- **An aircraft is judged the moment it spawns or loads**, not up to a second later, so one that cannot hover no longer settles into a hover and falls.
- **Even-sided aircraft facing south or west** (the Mosquito, the Cherokee) have their landing spots, strips and roofs checked on the right cells.
- **Allowed at a cost, an over-limit hover now costs a sixtieth of an over-limit lift-off each second** and nothing in forward flight; before, it wore a turbine out in about ten seconds.
- **The hoist reaches the people within its reach**, behind the ramp at any height; before, it looked several cells away and never reached them.
- **Patients on an aircraft's litters stay aboard as it leaves over the edge**; before, they were set down there.
- **Nobody is set down from a rope or the hoist under a roof, in a room or in a wall**; a raid's ropes go only to open ground.
- **A raiders' aircraft that cannot hover on arrival goes back to the edge**, and its raiders walk in from there; raiders still aboard when it leaves are put down at the edge and stay in their raid; only people, awake, are flown in.
- **The player is not told to pick a spot for another faction's aircraft**, and an ally's aircraft lost is no longer good news.
- **On its way out over the edge it no longer brakes to a stop first**; a forced landing ends a journey under way; a hover low over the ground climbs to its height.
- **The hoist refuses someone the aircraft could not hover with.**
- **A tiltrotor's nacelles tip fully forward on its way out over the edge and in from it**; flying about a map, at most half way.

### Compatibility and limits

- Found by a read of the code before testing, not in play. Left for later, as worth a look: ground fire catching an aircraft in the air, the drivetrain setting not read by the hover margin, a forced landing leaving no wreck, a stalled hoist having no way out, and the Cherokee and the Louie losing water-drop runs while the stock helicopters setting is on.

## [0.163.0] - 2026-11-19 - Draft

A tiltrotor's rotors show when they spin; dust never puts an engine out

### Added

- **A gun that fires by itself can be switched on as it is fitted.** An upgrade that adds a weapon no seat works may now turn its automatic aim on at fitting; the player can turn it off again. Used by the Osprey's belly gun.

### Fixed

- **A tiltrotor's spinning rotors are drawn.** The spinning disc is a see-through picture and was drawn in a way that threw away everything under half solid, so the rotors would have vanished, all but the hub, whenever the engines ran. Damage marks on the nacelles are drawn the same way now.
- **A tiltrotor's nacelles take the vehicle's paint by their masks.** The masks were never found, so the nacelles were tinted all over.
- **A tiltrotor loaded from a save while between places keeps its rotors** when it is next drawn.
- **The spinning disc turns smoothly after long play.** After about 300 in-game days it would have turned in jumps.
- **Dust never wears an engine below 30% of its health.** It stopped at one health, far under the point where an engine counts as out, so dust alone could have put both engines out together just after a lift-off that was allowed. A badly worn engine now gives much less power until it is repaired, and no more.
- **Six seen-in-play notes for fitted upgrades can now be matched** by the test list.

### Changed

- **A take-off roll is judged for dust as it starts**, as the code always did; the record said a stopped roll was not judged.

### Compatibility and limits

- Found by a fault-read of 19 November 2026, by reading the code. The dust floor is authored. Rotors and the inlet barrier are still not drawn in the paint and upgrade windows, on a blueprint or on the world map.

## [0.162.0] - 2026-11-19 - Draft

EMP reaches vehicles under Combat Extended

### Fixed

- **An EMP now reaches vehicles under Combat Extended.** With its armour setting on, as it is by default, Combat Extended takes over a vehicle's damage with its own, which had no EMP step, so an EMP did nothing to any vehicle: no stall, no harm to the electrics, and the trucks' EMP hardening kit made no difference. Vehicle Framework's own EMP step now runs when Combat Extended skipped it. A hit held back on purpose (a hull under water, an aircraft in the air) stays held back.
- The seen-in-play note for Combat Extended's wider hit box is written even when notes are turned on partway through a session.

### Save compatibility

- Safe with a running save. Nothing new is saved.

### Compatibility and limits

- Temporary: if Combat Extended gives its vehicle damage an EMP step of its own, this would double it, so it is checked at each Combat Extended update.

## [0.161.0] - 2026-11-19 - Draft

A helicopter on our own flight lifts and sets down a sling load from a hover

### Added

- **Lift a vehicle from a hover.** A helicopter flying over the map on our own flight (the Osprey; the Cherokee, the Louie and the Mosquito with their setting on) can take a sling load without landing: press Lift a vehicle in the air, and once the load is hooked up it hovers beside it and the hook takes it.
- **Set load down here.** In the air with a load, pick a spot and which way it faces; the helicopter hovers beside it and lowers the load there.
- **Emergency release over a map.** The load falls from where it hangs and lands hard, damaged. With the release setting on, a helicopter that has to come down drops its load the same way.

### Changed

- **A load on the hook now weighs on the engines**: the hover, the cruising height between places and the ceiling count it, for every helicopter with our systems. A lift from a hover is refused if the helicopter could not hover with the load on.
- **Land here is refused while a load hangs**, saying to set it down first; over the map it flies at the slung flight's slower speed.

### Compatibility and limits

- Only for helicopters on our own flight: the Hind and helicopters on Vehicle Framework's own launch still lift as they set off and set down after landing. Hovering beside the load, rather than over it, is our simplification: the aircraft's footprint stays clear of the load's.

## [0.160.0] - 2026-11-19 - Draft

Stock helicopters may fly over the map on our own flight, behind a setting that starts off

### Added

- **New setting: Stock helicopters fly over the map** (vehicle systems, Engines and drivetrains), **off by default** (owner, 18 Nov 2026). On, a stock helicopter given our flight takes off, flies about, hovers, circles and lands on the map as the Osprey does, with the same buttons, and leaves and arrives flying. Off, it flies exactly as its author made it. One already in the air when the setting goes off finishes its flight first.
- **Its engines follow our flight while it does**: a hover asks the fitted hover figure, forward flight a little over half of it, as for the Osprey. Other helicopters sharing their figures are unchanged.

### Compatibility and limits

- Their pictures were drawn for flying straight off the map, so a hover may look a little odd. They cannot roll to take off or use ropes or a hoist. A slung load is still picked up as a helicopter leaves for another place, not from a hover on the map.

## [0.159.0] - 2026-11-19 - Draft

What the ground does to an aircraft as it lifts off and lands

### Added

- **Dust wears an aircraft's engines.** An aircraft on our own flight that lifts off or touches down on loose, dry soil or sand loses a little of each engine's health, about half a percent on wholly loose ground: roughly a hundred dusty trips wear an engine to its last health, never to a break. Landing or leaving rolling halves it, and an inlet barrier stops four fifths of it. Loose ground is read from what the terrain is, so other mods' sand and soil count too.
- **Its exhaust can set dry growth alight.** Over dry grass or bushes there is a small chance of a fire beneath it at each lift-off or touch-down, three times as likely in a heat wave.
- **Floors, rock, wet ground and snow cost nothing**, so a landing pad pays for itself. Rain falling on the map makes all ground wet.
- It works on any faction's aircraft. With verbose logging on, each case writes a debug line.

### Changed

- **The engine's wear can stop short of a break**, for wear that should never destroy a part. Shared with the engine model's list of which roles are an aircraft's engines.

### Compatibility and limits

- Every figure is authored, in the landing-surface rules file, where another mod may patch it. The figures-only setting turns it off. An aborted take-off roll and a crash that wrecks the aircraft are not judged.

## [0.158.0] - 2026-11-19 - Draft

EMP hardening by kit

### Added

- **EMP hardening a vehicle can be fitted with**: a vehicle whose EMP hardening stat is above zero takes the military EMP rating on its electrics instead of a worse one, so a pulse harms them less and stalls the engine less often. Hardening only ever helps: a part already rated lower keeps its own rating. D'thorga Vehicles' service trucks are the first to use it, through an upgrade.

### Save compatibility

- Safe with a running save. Nothing new is saved.

## [0.157.0] - 2026-11-19 - Draft

Raiders may come in by aircraft, put down near the colony, and the aircraft leaves

### Added

- **Raids by aircraft.** A raid of an industrial or better faction that attacks at once may now arrive aboard up to three of our aircraft (the Osprey, from D'thorga Vehicles), as other raids arrive in drop pods, at raids of 1,000 points and more. Each flies in over the edge and puts its raiders down by chance: on open ground beyond your turrets, down ropes close in, or landed as close as it can get. Then it flies back out the way it came. Whoever does not fit walks in from the same edge. Allies sent to help may come the same way.
- **A raiders' aircraft is never a prize** (owner, 19 Nov 2026): shot down it is wrecked, with its pilots dead or downed on the ground its raiders wreck it, and it cannot be claimed.
- **New setting: Raiders may arrive by aircraft** (vehicle systems, Engines and drivetrains), on by default. Off, no raid arrives that way.

### Compatibility and limits

- Raid points are unchanged: the aircraft is transport, as drop pods are, and does not stay to fight. VTOL Raids' own aircraft still join raids as before; the two do not share aircraft.

## [0.156.0] - 2026-11-19 - Draft

Armour kits for the service trucks

### Changed

- The seen-in-play note for Combat Extended's wider hit box names the vehicle, so each vehicle's test row reads its own note.

### Save compatibility

- Safe with a running save. Nothing new is saved.

## [0.155.0] - 2026-11-19 - Draft

Ropes and a hoist for aircraft on our own flight: people down without landing, and a rescue hoist

### Added

- **A fast-rope bar** (a new fitting). From a steady hover, **Rope down** brings the aircraft down to about 20 m and puts everyone in a passenger's or crew chief's seat down two ropes, two at a time, onto open ground behind the ramp; then it climbs back. **Stop** sends nobody more.
- **A rescue hoist** (a new fitting). From a steady hover, **Hoist** lifts someone of yours from the ground behind the ramp, or lowers someone from aboard, one at a time and about a minute a lift. A downed person goes up in the stretcher, onto a litter if the litter kit is fitted and one is free, else into the hold. It takes a person and their gear up to its rated load (272 kg, 600 lb, on the Osprey), needs someone else awake aboard to work it, and draws 200 A while its cable moves: a flat battery stalls it, with its brake holding, and says so.
- **Real consequences** (owner, 19 Nov 2026): if the aircraft has to come down or is destroyed while anyone is on a rope or the hoist, they fall from the height they were at and are hurt by it; a fall from 20 m can break bones or kill.
- **While at its lines it takes no other order**, and says why, until the last person is off a line.
- **Two new pictures** for the fittings and their buttons (stand-ins drawn in code, until generated icons are picked).

### Compatibility and limits

- Only an aircraft whose loadout offers the rope and hoist mounts can take them: the Osprey for now. The hoist's speeds come from an Army manual and a maker's page, unverified against the makers' sheets; the work height, slide speed, hook-up time and fall harm are authored. Nobody rides the hoist down to a casualty (the owner's choice). A raider's flight, the other half of this slice, is not built.

## [0.154.0] - 2026-11-19 - Draft

Armour by class: the classes themselves, a wider target under Combat Extended, and the class on the Health tab

### Added

- **Armour classes**, named by the threat each stops: skin, splinter, rifle, armour-piercing rifle, heavy machine-gun, heaviest machine-gun, autocannon and heavy autocannon. Each has its millimetres and megapascals for Combat Extended and its rating for the game without it. A vehicle of ours gives each part one class.
- **The Health tab names a part's armour class and what it stops**, in every display mode, Plain included: for example "skin armour: stops nothing aimed at it: thin sheet metal". Parts of other authors' vehicles, whose figures are no class of ours, show no such line.
- **Combat Extended shoots at an armoured vehicle's full width.** Combat Extended tests a shot against a box one cell wide at a vehicle's centre, so most shots at a three-cell truck passed by it. A vehicle of ours that states its width is now hit across all of it. This uses Combat Extended's own published list for hit boxes, ahead of its default answer, and patches nothing; other vehicles keep Combat Extended's box.
- **Parts our systems add to a vehicle (its radiator, lamp bracket and winch mount) go inside it on a vehicle armoured by class**, so each cell keeps one outer part. Under Combat Extended a shot must beat every outer part on a cell in turn, so a bracket over the nose would have stacked its armour on the truck's own. Other authors' vehicles are unchanged.

### Save compatibility

- Safe with a running save. Nothing new is saved: armour, classes and the hit box are read from the Defs.

### Compatibility and limits

- The hit box needs Combat Extended; without it the class line still shows and nothing else changes.
- Every blunt figure and every rating without Combat Extended is authored; the sharp millimetres sit just above the round each class stops, from Combat Extended's own figures.

## [0.153.0] - 2026-11-19 - Draft

Aircraft on our own flight circle, and hold by circling where they cannot hover

### Added

- **Circle here.** A new button for an aircraft on our own flight: pick a spot and it flies round it until given another order, keeping the circle on the map. Beside it, **Circles: wide, clockwise** (or whatever is chosen) opens three preset sizes, from the aircraft's tightest circle to two and a half times as wide, and the other way round. A circle under way changes at once.
- **Holding by circling.** An aircraft that cannot hover now circles where a hovering one would hold: told to hold, sent to a spot, or arriving at a landing spot whose strip is no longer clear (with a message saying why), it circles over it instead of coming down.
- **The rolling take-off is no longer only for leaving.** Too heavy to lift straight up, Take off rolls it along the strip ahead, and once up it circles on from its course until told where to go.
- **Two new buttons with their own pictures** (stand-ins drawn in code, until generated art is picked).

### Changed

- **Fly to** is open again to an aircraft that cannot hover: it circles over the spot when it gets there.
- **Hold here** works while circling: an aircraft that can hover stops and hovers; one that cannot keeps circling and says so.
- **An aircraft that comes down while circling** glides on along its course as it comes down, rather than dropping where it was.
- **Circling counts as forward flight** for the engines and fuel, and a tiltrotor's nacelles lean forward in it as in any forward flight.

### Compatibility and limits

- Aeroplanes that never hover and side-firing gun arcs, also in the design's circling slice, are not built: no aircraft of ours yet needs them. An aircraft that cannot hover still cannot be ordered down without a clear strip; it circles instead.

## [0.152.0] - 2026-11-19 - Draft

Pictures for a gun's fire modes, and a note when a gun fires

### Added

- **Fire-mode pictures.** A gun on one of our vehicles shows its single shot, burst and automatic buttons with brass cartridges: one, three, and a belt. Vehicle Framework's own pictures for them are no longer loaded on RimWorld 1.7, so these buttons showed a red cross. Stand-ins drawn in code.
- **A seen-in-play note when a gun fires**, once for each gun on each vehicle a session, with Combat Extended. For the test list; off unless its setting is on.

### Compatibility and limits

- The note covers Combat Extended's shots only.

## [0.151.0] - 2026-11-19 - Draft

Aircraft too heavy to lift straight up take off and land rolling along a strip

### Added

- **A rolling take-off.** An aircraft on our own flight that is a little too heavy to lift straight up in today's air can still leave for another place: pressing the launch button, it rolls straight ahead along a strip of clear, open ground and lifts off at its end, climbing as it flies on. The heavier it is, the longer the strip, from its shortest roll just over the hover limit to its full roll at its rolling limit. Below that limit it cannot take off at all, and the refusal says about how many kilograms to take out.
- **The strip is shown.** Select such an aircraft on the ground and the strip it would need is outlined ahead of it, green while clear and red while something blocks it. The launch button's refusal names what blocks it.
- **A rolling landing.** An aircraft that cannot hover lands rolling: told to land, it touches down at the spot and rolls on ahead to a stop, so the ground ahead of the spot must be clear too. One told to land while it could still hover, that can no longer hover when it gets there, lands rolling if the strip ahead is clear, and comes down where it is if not, as before. It costs the undercarriage the wear of a rolling landing.
- **During the roll** the strip ahead is looked at twice a second. Blocked, out of fuel or with its engines failing, it brakes to a stop and stays home; on a landing roll it stops short, braking hard, and its undercarriage is damaged.
- **Two new engine phases** for an aircraft on our own flight, the take-off roll and the landing on a strip, so its engines and fuel follow the roll.

### Changed

- **Take off** (the button that lifts straight up and hovers) refuses an aircraft that would have to roll, saying how long a strip it needs and that it can roll only when leaving for another place. Until aircraft can circle over a map, one that cannot hover has nowhere to wait.
- **Fly to** is refused while an aircraft cannot hover, for the same reason: it keeps on its way, or lands on a strip.
- **The launch button for an aircraft on our own flight** now answers on the ground too, in place of the lift check at launch: straight up, a roll along a clear strip, or why neither will do. In the air it already did.
- **The inspect line** for an aircraft on our own flight begins "Flight:" instead of "In the air:", since it now also shows a roll on the ground.

### Compatibility and limits

- The roll runs along one of four headings, the way the aircraft faces, not eight as the design says. A rolling landing turns to its heading over the spot rather than lining up from afar. An aircraft that cannot hover and has no clear strip cannot be ordered down; it waits for circling (the design's next slice). Strip lengths are authored at the map's compressed scale.

## [0.150.0] - 2026-11-19 - Draft

Upgrades that switch on an aircraft's systems: hook rating, infrared jammer, terrain radar, inlet barrier, kit weight

### Added

- **Upgrade nodes can now reach our systems.** A vehicle's upgrade can raise its cargo hook's rating, fit an infrared jammer or a terrain-following radar, put an inlet barrier on its engines (a small share of their power lost) or add an armour or weapon kit whose weight is carried as cargo, and the vehicle's systems are built again with it at once, as when a fitting comes or goes. The V-22 Osprey's tree in D'thorga Vehicles 0.72.0 is the first to use them.
- **An infrared jammer works against air defences.** Cued by the aircraft's missile warning receiver, it makes air defences hit less often, as cued flares do, and never runs out; it does not slow a radar's lock-on, which only chaff does.
- **A kit's weight counts like cargo** (owner, 19 Nov 2026): it takes its kilograms off the cargo room and the engines lift it as they would that much cargo.

### Compatibility and limits

- The terrain radar draws its power and shows, but the night-and-weather rule it would lift is not built yet (owner, 19 Nov 2026: the node now, its effect later). The inlet barrier's saving on sand wear waits for the landing-ground rule.

## [0.149.0] - 2026-11-19 - Draft

Aircraft on our own flight leave and arrive flying

### Added

- **Leaving for another place, an aircraft on our own flight flies off the map's edge.** Press the launch button and pick a place as usual, from the ground or in the air: it lifts off if it must, flies to the edge on the side of its journey and leaves from there, with no lift-off animation. The launch button works in the air, where it no longer refuses for a diagonal heading or a roof beneath. A new order on the map before it reaches the edge cancels the journey and says so. A save made on the way out keeps the journey.
- **Arriving, it comes in over the edge on the side it flew from, already flying.** Sent to a spot on a map, it flies to it and lands; if the spot is no longer clear, it holds near the edge and says why. Sent to attack a settlement or explore a site, it flies to the middle or holds near the edge, as the arrival chosen asks; where the player was to pick the spot, the landing outline opens. It comes in where nothing beneath it would be destroyed by its arrival.
- **The landing check at a journey's end stands aside for it** on a map, where its flight judges the landing as it happens; it still judges a landing as a caravan.

### Changed

- The over-limit refusal for a lift-off no longer refuses an aircraft that is already in the air.

### Save compatibility

- Safe with a running save. An aircraft saved on its way to the edge keeps its journey.

### Compatibility and limits

- A crash on arrival, and landing as a caravan, stay Vehicle Framework's own. Circling, the rolling take-off and other factions' aircraft on our flight are not built yet.

## [0.148.0] - 2026-11-19 - Draft

A tiltrotor leans its nacelles forward as it flies about the map

### Changed

- **A tiltrotor's nacelles lean forward in flight over the map.** On our own flight they tip up to half-way forward as it picks up speed, each rotor flattening and moving forward, and stand upright again in a hover and on the ground. Its rotors now spin whenever it is in the air, drafted or not. The V-22 Osprey is the first to show it.

### Compatibility and limits

- It reads our own flight's lean (0.147.0) and changes nothing in it.

## [0.147.0] - 2026-11-19 - Draft

Our own flight over the map: take off, fly, hover and land where you choose

### Added

- **Aircraft fly over the map on flight of our own.** An aircraft with it lifts straight up from where it stands, flies to any spot over walls, rivers and buildings, holds in a hover and comes straight down where you choose. Four buttons do it: **Take off**, **Fly to**, **Hold here** and **Land here** (which shows the aircraft's outline and lets you turn it); right-clicking the ground with it selected also sends it there. Each says what it did, and each refusal says why. The V-22 Osprey in D'thorga Vehicles 0.71.0 is the first to fly on it.
- **It turns smoothly and casts a shadow.** The aircraft faces the nearest of its eight headings, its picture turning smoothly between them, and is drawn over buildings, people and smoke; its shadow on the ground slides away as it climbs.
- **What the engines leave it decides what it may do.** Light enough, it hovers. Too heavy, too hot or too high for a hover but strong enough to stay up moving forward, it keeps flying and comes down on the move where it cannot hold still. Too weak for even that (an engine lost, or one left on a twin that is heavily loaded), it comes down where it is. It will not lift off too heavy to hover under the hover-limit setting's default, and the other two choices of that setting work as they do for a lift-off.
- **Running dry in the air has real consequences.** Over open ground it comes down hard: its undercarriage and an outer part are worn by how far short of a hover it was, and everyone aboard is shaken about. Over a building, impassable ground, another vehicle or deep water it is wrecked, and its people are put out alive.
- **Nothing comes and goes in the air.** Nobody boards it, steps out of it, loads or unloads it or works on it while it flies, each refused with a message; the engines cannot be stopped in the air. Blows and fire on the ground cannot reach it; shots and blasts still can, on its own parts. Its guns fire in the air as on the ground.
- **A landing spot is checked twice:** when you pick it (every cell on the map, seen, open to the sky, free of buildings and other vehicles, on ground that takes its weight) and again as it touches down. Blocked by then, it climbs back, says why and waits for a new spot.
- **Its engines follow the flight.** A hover asks the hover figure, forward flight the hover figure times the forward-flight share (0.6, authored), so a heavy aircraft on a hot, high map works harder and burns more over the map.
- **For other authors:** a vehicle gets our flight by naming the flight comp in its Def, with its speeds, climb, descent and flight height, and its flight profile's phase reader for our own flight.

### Fixed

- **A submarine destroyed while it was under took its crew with it.** Its people are now put out as it is destroyed, as any vehicle's are. Found by reading the code; not seen in play.

### Save compatibility

- Safe with a running save. An aircraft saved in the air loads in the air, where it was, facing the way it was. Nothing new is saved for any other vehicle.
- Land every aircraft before removing D'thorga Framework: one removed with it in the air is left on the cell beneath it.

### Compatibility and limits

- Leaving the map and arriving from it are still Vehicle Framework's, from the ground: land first, then launch. Flying off the map's edge, arriving in the air, a rolling take-off and circling are not built yet. The launch button is refused in the air, saying so.
- People walk beneath a hovering aircraft slowly and cannot stand there, as beneath any vehicle; a hovering aircraft clears smoke and gas beneath it, as any vehicle moving over them does. Line of sight is the ground's: a wall between a shooter and the aircraft blocks the shot.
- Other factions' aircraft do not fly on it yet: it has no orders of its own for raiders.
- The four buttons' pictures are stand-ins until their own are drawn.

## [0.146.0] - 2026-11-19 - Draft

A tiltrotor's rotors and nacelles drawn, tipping forward as it climbs away

### Added

- **Tiltrotor rotors and nacelles drawn.** A vehicle can name a tiltrotor look in its Def: its nacelles in its paint, each rotor still with the engines off and spinning when drafted, the two turning opposite ways. Through a take-off the nacelles stay upright as it rises, then tip forward as it climbs away, each rotor flattening to a line and moving forward; a landing does the reverse. A damaged nacelle shows its damage picture, and an upgrade can swap in another set of nacelle pictures. The V-22 Osprey in D'thorga Vehicles 0.70.0 is the first to use it. Its geometry is a game-free rule with its own tests.

### Compatibility and limits

- It draws through Vehicle Framework's public renderer list, with no Harmony patch. On the map the nacelles stay upright until our own flight over the map tilts them in flight. Framework 0.145.0 was left unused: our own flight, built in parallel, became 0.147.0.

## [0.144.0] - 2026-11-19 - Draft

The loading grab lifts several chunks at once, and a gathering run unloads where you choose

### Added

- **A gathering run can unload by itself.** In **Gather what**, choose a storage building or stockpile of yours under **Unload at** (only places that take something it gathers are listed). Each time its cargo is full, the truck drives there, backs up with its tail against it, tips what it gathered and goes back out; when nothing is left to gather it tips the last of its load and stops. A bulk bunker is always backed up to from its open end; a stockpile or shelf from its nearest straight side. The end message also says how many things it tipped, where, and on how many trips.
- **It tips only what it gathers:** anything else in the cargo, such as spare parts, stays aboard.
- **What ends it now also:** its unloading place full (what would not fit stays aboard, and the message says how much), no way to back up to it after five tries, or the place gone.
- **For modders:** an unloading worker for any vehicle, a marker that says which side of a storage building vehicles back up to, a way to back a vehicle up to any set of cells and to give a drive an end facing, and choices of any kind above the filter window. See vehicle-systems-modding.md, "Gathering runs".

### Changed

- **A loading grab's lift takes several things at once.** Each lift takes the nearest thing and then the same kind lying within 2 cells of it, up to the lift's 500 kg and the room aboard: a heap of granite chunks comes up about 20 a lift instead of one. A gathering run's full load of heaped chunks takes about 2.4 in-game hours of lifting instead of about 1.9 days. Scattered things still take a lift each. Worked by hand or on a run alike. Your choice of 19 November 2026.

### Save compatibility

- Safe with a running save. The lift change saves nothing new. A run's unloading place, its way back and its trip count are saved on the truck, and the tip saves that it works for a run; a truck that never unloads saves nothing new.

### Compatibility and limits

- The 2 cells are an authored figure in the vehicle rules (grabJawCells); 0 gives one stack a lift, as before.
- The truck arrives tail first by Vehicle Framework's own turn on arrival, the one its right-click with a facing gives; nothing is patched. One unloading place, not a list. At a stockpile the tip's fan may put a few things just outside it.

## [0.143.0] - 2026-11-19 - Draft

Gathering runs: a truck with a loading grab fetches loose things about the map by itself

### Added

- **Gathering runs.** A truck whose loading grab is fitted (D'thorga Vehicles' Talus) gets a **Gather** button. With someone aboard who can drive, or a vehicle that needs no driver, it starts its engine, drives to the nearest loose things you chose, stops about five cells from them, lifts what is in reach with its grab and moves on, until its cargo is full or nothing it can reach is left. One message then says how many loads and kilograms it brought from how many places, and why it stopped; an engine it started is switched off again. It stops where it is: unloading is for later.
- **Gather what**, a window with the game's own stockpile filter for what it fetches, and a choice of one of your areas to keep it in, or anywhere.
- **What a run leaves alone:** anything in a stockpile or on a shelf, anything forbidden, anything a colonist is about to carry, and anything under the fog. Forbid what you want left where it lies.
- **What ends a run:** a full cargo, nothing left it can reach, five drives in a row that reach nothing, enemies threatening the map (the engine is left running so it can move at once), the grab or engine failing, switching the engine off, any other order you give it, or Stop gathering. Its inspect line says what it is doing meanwhile.
- **For modders,** the parts are reusable: any vehicle comp can be a run's worker, the run comp takes its two filters in XML, a vehicle can drive itself on other errands through the same service, and the filter window works for anything of ours that is told what to take. See vehicle-systems-modding.md, "Gathering runs".

### Changed

- The loading grab tells a run why it stopped (full, nothing in reach, a fault, or stowed by hand) and stays quiet while it works for one; worked by hand it reports as before.

### Save compatibility

- Safe with a running save. A truck that has never gathered saves nothing new. A run going when you save carries on after loading; the list of things it gave up on is not saved, so it may try one of them once more.

### Compatibility and limits

- Driving uses the game's own go-to order, as Vehicle Framework's right-click does: nothing is patched.
- **As slow as the grab**: one stack or one chunk a lift, every 20 seconds or so, so a full load of granite chunks takes about 1.9 in-game days.
- The run's two buttons use the game's haul and stone-chunk pictures until our own are drawn.
- With Vehicles at Work, a hauler that takes the truck mid-run ends the run as another order.

## [0.142.0] - 2026-11-19 - Draft

Cabin oxygen for passengers, and a twin that loses an engine on the way limps home

### Added

- **A twin that loses an engine on the way is judged again where it is.** If the engines left still climb over the ground ahead, it flies on, lower and slower. If not, but they climb over the ground it has crossed and it can set down where it last stopped, **it turns back and lands there**, and a message says why. If neither, it struggles across, slow and thirsty, and a message says so.
- **Cabin oxygen**, a new fitting for every aircraft, on a cabin oxygen panel of its own (20 steel and 3 components; needs the vehicle electrics research). With the engine running it gives everyone aboard oxygen, passengers included, so they no longer keep the aircraft below 3,810 m. It draws 3 A and adds 15 kg. Without it, only the crew's own oxygen set covers the crew.

### Changed

- The oxygen line stays at 3,810 m, now as your decision of 19 November 2026; an aircraft whose source gives its own figure keeps it.

### Save compatibility

- Safe with a running save. Every aircraft gains a cabin oxygen panel part at its next load, as the other appended parts do. Nothing else new is saved.

### Compatibility and limits

- Today cabin oxygen changes nothing in play: only the Harrier is built to cruise above the oxygen line, and it carries no passengers. It is there for the Osprey, built to cruise at 4,600 m with troops in the back.
- A lost engine is noticed at the next look, within about four seconds at normal speed; in practice it is lost to an air defence's hit.
- A turned-back aircraft lands as a caravan where it last stopped; its old journey is dropped. It never turns back to water, steep mountains or an enemy's ground.

## [0.141.0] - 2026-11-18 - Draft

A cruising height between places, and a helicopter on station that works as hard as its load and the air ask

### Added

- **Each stretch of a flight between places is flown at a height of its own.** An aircraft climbs to the height it was built for unless its engines cannot climb that high at its weight (heavier, or with an engine lost, the ceiling falls), or someone aboard has no oxygen: a crew whose oxygen set is out, or passengers in a cabin that is not pressurised, keep it down to 3,810 m (12,500 ft). It is always raised 300 m above the highest ground on the way, 600 m over mountains.
- **A jet flown low is slower and thirstier; a helicopter forced up over mountains burns more.** At the height it was built for, an aircraft flies exactly as its author made it. The Harrier with its oxygen out comes to about 84 % of its speed and 1.19 times its fuel a tick, as the fixed figures before it did.
- **A stretch over ground higher than the aircraft can climb is refused before launch**, saying about how many kilograms lighter it must be, or that it must fly round. The destination picker prices a journey stretch by stretch, so the fuel shown and the not-enough-fuel refusal follow the heights, and its tooltip says how high a stretch is flown and why where that is not the height it was built for (in words in Plain mode, with metres and shares in Operator, and the whole working in Engineer).
- **A stretch found to be beyond the engines in flight** (an engine lost on the way) is flown, struggling, at the height the ground asks, and you are told.
- **An air defence of The Dead Man's Switch sees the aircraft at the height it is really flying.**
- **New setting: Cruising height between places** (D'thorga Framework, vehicle systems), on by default.
- **Aircraft authors can give their aircraft cruising figures in XML**: a cruise block on the loadout or the flight profile, with the height it is built to cruise at, its published ceiling, what holds it up (rotor, jet or propeller), its own oxygen line and whether its cabin is pressurised.
- **A helicopter on station or climbing away asks of its engines what its load and the air ask.** Those phases' figures now hold at the heaviest weight in sea-level air at 15 °C and move from there as the power to hover does: a light helicopter on a cool day works its engines less and burns less fuel on station, a heavy one on a hot, high map more. This is the VTOL Vehicle framework's Hind and Mongoose today.

### Changed

- The oxygen set's fixed low-flight figures (0.85 of speed, 1.2 times the fuel) now stand only where the cruising height does not govern the aircraft: its setting off, or an aircraft with no cruising figures.

### Save compatibility

- Safe with a running save. Nothing new is saved: a stretch's height is worked out when it begins, and again after a load.

### Compatibility and limits

- Only your own aircraft with the full drivetrain model and cruising figures are affected. The Harrier, the Hind and the Mongoose carry their own figures (from D'thorga Vehicles); Vehicle Framework's own helicopters and the Warbird and Smuggler carry authored ones. Thrust-lifted pods have none: their thrusters do not breathe air.
- The ceiling comes from the published one by our own fit; on one engine it reads about a quarter higher than the few published one-engine figures. The ground is read along a straight line between the stops, tile by tile.
- Not built: phases read from flight of our own over a map, and the forward-flight and rolling shares that decide whether an aircraft may hover, fly on or roll. They wait for that flight.

## [0.140.1] - 2026-11-18 - Draft

Four faults found by reading the code, before they were met in play

### Fixed

- **A slung vehicle could be set down where it did not fit.** The check for room, and the outline shown while choosing a spot, measured the vehicle the game's way, which is a cell out for a vehicle of even length facing south or west. A load set down at the north or east edge of the map could be destroyed as it landed. Both now measure it as Vehicle Framework does. The same fault was fixed for trailers in 0.120.5.
- **A slung vehicle the game refused to set down could be left in neither place.** Where the game refused without an error, the load was off the hook and not on the ground. It now goes back on the hook and the player is told, as already happened after an error.
- **A boat that was under could take the whole hit with Combat Extended active.** Combat Extended applies a hit to a vehicle itself, and whichever of the two was asked first decided the outcome. The dive's protection is now always asked first, so a hit that does not carry through water does nothing, and one that does is weakened before it lands.
- **The Health tab showed a part's armour as a percentage whatever the armour was measured in.** With Combat Extended, where armour is in millimetres of steel and megapascals, 30 mm read as 3,000%. It now uses the armour stat's own format: a percentage in the game, mm RHA and MPa with Combat Extended.

### Changed

- Cook-off asks whether Combat Extended is active when it sizes its blast, as every other blast of ours does. It only ever runs with Combat Extended's ammunition system on, so nothing changes in play.

### Save compatibility

- Safe with a running save. Nothing new is saved.

### Compatibility and limits

- Found by reading code on 18 November 2026; none of the four was seen in play.
- Checked and left alone: our blasts pick their armour scale by whether Combat Extended is active, not by its Use New Vehicle Armor setting. That is right, because the armour figures themselves are on Combat Extended's scale whenever it is active.

## [0.140.0] - 2026-11-18 - Draft

Aircraft are checked for a hover where their journey ends

### Added

- **An aircraft's landing is judged in the air where it arrives**, not only where it left. A helicopter or lifting pod flown to a higher or hotter place, or one that lost an engine on the way, may arrive too heavy to hover down. Under the default hover setting it then comes in for a rolling landing, as a real helicopter does, and its undercarriage (or, lacking one, its airframe) takes a little wear. Under "Allow it, at a cost to the engine" it lands straight down and its engines take the strain; under "warn only" a message says so.
- **The destination picker warns before launch** when the aircraft would arrive too heavy to hover in the air there, with the share of the power it would need.
- **Refuelling stops avoid such air**: under the default setting an aircraft refuelling from its cargo never sets down where it could not hover, and flies on.

### Changed

- The hover-limit setting now reads "When an aircraft is too heavy or too hot to lift off, hover onto its pad or land at a journey's end", and its default choice's description says what happens at a journey's end. Its default is unchanged.

### Balance

- A rolling landing costs one undercarriage part a twentieth of its full health, never taking it below 1 (authored).

### Save compatibility

- Safe to add mid-game. Nothing new is saved.

### Compatibility and limits

- Only the player's aircraft, and only those whose lift is checked at launch (Vehicle Framework's own helicopters and pods), with the full engine model on. A slung load is not in the hover weight.

## [0.139.1] - 2026-11-18 - Draft

One mechanic per vehicle service, and one message when repairs stall

### Fixed

- **Several mechanics could start the same vehicle service at once**, and each who found it already done said repairs had stalled: six such messages for one L-ATV in the owner's session of 18 November 2026. Vehicle Framework keeps one worker reservation per vehicle, whatever the job, so a service could join a reservation made for repairs. Now only one mechanic takes a vehicle's service at a time.
- **A mechanic who arrives to find no service ready** (another did it, or it now waits for the dyno bay or its supplies) goes off to other work quietly, instead of standing repairs down for a day.
- **Repairs stood down from a vehicle are announced once**, and anyone still servicing it stops at once.

### Compatibility and limits

- Safe with a running save.

## [0.139.0] - 2026-11-18 - Draft

Aircraft set down on a journey to refuel from the fuel they carry

### Added

- **Refuel from cargo now works for aircraft, by setting down partway.** Load the fuel an aircraft burns into its cargo and press the aircraft's **Refuel from cargo** button, on the map before launching or in flight. On a journey, whenever its tank falls to a quarter, it sets down on the land below, pours from the fuel aboard (its cargo and its riders' pockets), waits while the crew work and flies on to the same destination. A quiet message says what it poured and when it lifts off, and its inspect pane says it is on the ground.
- **A destination beyond the tank's reach can be picked** when the tank and the fuel aboard cover it: the line is white, or yellow where it would not get back, and the tooltip says how many times it will set down. In flight, the range line and the circle count the fuel aboard while the switch is on.
- **It sets down only on open land**: never on water, in impassable mountains or on a hostile faction's site. Over the sea it flies on and sets down at the first land, and says so once. A long sea crossing still needs the fuel in the tank.

### Balance

- Each stop takes the caravans' pouring time (a quarter hour for a whole tank) plus a tenth of an hour to come down and lift off (authored). The engines are off while it is down, so a stop burns nothing.

### Save compatibility

- Safe to add mid-game. A stop in progress is saved with the aircraft and carries on after a load. The switch starts off on every aircraft.

### Compatibility and limits

- Only the player's own aircraft. It sets down where it is: no landing site or map is made, and nothing attacks it while it is down (a simplification). Any aircraft may set down, a jet included, as Vehicle Framework's own world-map landings allow. Recon circling is left alone.
- Two Harmony postfixes on Vehicle Framework's destination picker; every refusal that is not about fuel stands.

## [0.138.1] - 2026-11-18 - Draft

Testing notes that cost nothing when they are off, and little when they are on

### Fixed

- **With the testing notes off (the default), no note puts any text together.** About two dozen notes built their text before checking the setting, so every player paid a little for them; the busiest were a cold box's, every few seconds while it held food, and a hand-cranked gun's. Each now checks the setting first.
- **With the testing notes on, a note already written this session costs almost nothing.** Since 0.138.0 every note call put together a name for the vehicle and the case before looking it up, many times a second with the Systems tab open; now it looks it up as a plain value, and builds text only for a note that is new.

### Compatibility and limits

- Nothing a player sees changes, and nothing is saved with a game.

## [0.138.0] - 2026-11-18 - Draft

Testing notes that say what they were seen on, which case and their figures

### Added

- **A new setting, Say when a listed test happens (dev mode only), off by default.** With the testing notes and dev mode both on, a message in the corner says the first time in a session that something on the test list has just happened, naming the row, so it can be looked at while it is on screen. It reads the test rows our install script writes into the installed mod; a copy from the Workshop has none and says nothing.

### Changed

- The testing notes (the setting Note features as they are seen working, off by default) now say which vehicle or thing they were seen on, what kind of thing it is, which case of the feature (a warning stage, a radar warning) and their figures as numbers. A note is now new once a session for each feature, case and thing, not once for each feature, so a warning and the refusal after it are both noted, and every vehicle gets its own.
- The grid hook-up's note gives its watts, the loads it carries and the charging current as figures, so a test can tell a turret on the grid from a battery being topped up.

### Compatibility and limits

- Safe with a running save; nothing here is saved with a game, and nothing changes in play with the settings off.

## [0.137.3] - 2026-11-18 - Draft

A turbine's battery warns before it strands you

### Fixed

- **A vehicle with a turbine, such as the Abrams, now warns before its battery is too weak to light it.** A turbine needs more of the battery than a piston engine, and the only warning it had was the piston engine's, which came after the turbine could no longer light. Now a message says the battery may soon be too weak to light the turbine, and that a start now may light it hot, from twice the point where it refuses. Turbine vehicles no longer get the piston engine's warning.

### Changed

- The testing notes (D'thorga Framework's seen-in-play setting, off by default) count the grid hook-up only when it draws a watt or more, and say how much goes to the vehicle's loads and how much to charging. A full battery on the grid draws about a tenth of a watt, matching what the battery loses by itself, and was noted on every parked vehicle as 0 W.

### Compatibility and limits

- Safe with a running save. The new warning's threshold is an authored figure.

## [0.137.2] - 2026-11-18 - Draft

Every vehicle's upgrades name the research they wait for

### Fixed

- **A vehicle upgrade waiting for its research now says which project, on every vehicle.** Vehicle Framework 1.7.2537 (18 November 2026) started enforcing the research named on any author's upgrades; its own button then gave a line about needing another upgrade instead. The Upgrade button's tooltip and its message now name the project, as they already did on our own vehicles. On the owner's list this reaches the Harrier: Incendiary Bombs wait for IEDs and EMP Bombs for Microelectronics Basics.
- **God mode still lets an upgrade go on without its research**, as it lets a building go up. Vehicle Framework's new check has no such pass; any upgrade the node needs must still be fitted.

### Changed

- Our own research lock on upgrades is gone, because Vehicle Framework now does the same job. Our vehicles behave exactly as before.
- The tree marker for upgrade research does nothing now and our trees no longer carry it; it still loads, for older XML.

### Compatibility and limits

- Needs Vehicle Framework 1.7.2537 or later for research on upgrades to be enforced at all; on an older Vehicle Framework the research is not checked.
- Safe with a running save. Upgrades already fitted or under way are left alone.

## [0.137.1] - 2026-11-18 - Draft

Own pictures for the last vehicle buttons drawn in code

### Changed

- **Own pictures for the vehicle buttons and fittings that were still drawn in code** (the owner's picks of 18 November 2026): the auxiliary and ferry tanks, the work lamps (now site floodlights, not headlights), the litter kit, the cold-weather family, hitch, unhitch, winch, stop winch, litter collect and unload, the service lead, the water drop, the sonar ping, the station's grab and the fire bucket.
- **The battery warmer has its own picture** instead of borrowing the deep-cycle battery's.
- How each was made is in the record beside it: most from the local image model; the service lead, sonar ping and hitch from the paid image API (about 0.33 US dollars in all).

### Compatibility and limits

- Pictures and one icon path only; no change in play. Safe with a running save.

## [0.137.0] - 2026-11-18 - Draft

Refuelling from cargo on the world map

### Added

- **Refuel from cargo.** A vehicle caravan carrying the fuel one of its vehicles burns shows a "Refuel from cargo" button for that vehicle. Switched on, that vehicle tops its tank up from the caravan's cargo whenever the tank falls to a quarter, so the caravan no
  longer halts for fuel while there are cans aboard. Each top-up holds the caravan up a little while (a quarter hour for a whole tank,
  less for less), and a quiet message says what was poured and what is left; running out of cans is said once. It takes fuel from the
  same places the game's own refuel button does: every vehicle's cargo and every pawn's.
- **The caravan's fuel line and its reach on the globe count the cans** for every vehicle switched on. Vehicles on the same fuel share
  what is carried; a vehicle left off still runs on its tank alone.

### Compatibility and limits

- **Off for every vehicle until you switch it on** (owner, 18 Nov 2026), so fuel carried to trade is never burned.
- World map only: on a map, colonists refuel vehicles as before. Aircraft top up once landed, never in flight; the ferry tank is for long
  flights.
- Your own caravans only. Other factions' caravans are left alone.
- The engine is taken to keep burning through the short stop, a small amount; the reach counts driving time, not the stops.

### Save compatibility

- Safe to add to a running colony. Each vehicle saves whether its switch is on; removing the mod loses only that.

of the test list).

## [0.136.1] - 2026-11-18 - Draft

Small fixes from the owner's look at a Harrier in flight

### Fixed

- **The Health tab shows the mass the drivetrain model drives or flies**, where the vehicle has one, in Operator and Engineer modes: a
  Harrier read "700 kg", the figure its author gave, against the 6,340 kg it flies at. The tooltip adds what it weighs as loaded now,
  with its fuel, cargo, crew and ammunition. Vehicles without the model are unchanged.
- **A wear forecast more than a year away no longer gives a date**: "Air filter: far from clogged", where it read "clogged in about 298
  years".
- **An aircraft's Systems tab and diagnosis no longer list "Fording"**, which means nothing in the air. For other modders: a reading
  marked groundOnly is left off aircraft's tabs; it still works as usual.
- The verbose note for aircraft fuel gives the amounts, not a ratio, which read "x48944" at lift-off.

### Compatibility and limits

- Parts at 99 % still show amber, by design: any damage at all reads as slightly worn, as the game's own health colours do.
- Nothing new is saved; safe to add to a running colony.

Aircraft fuel between places was passed by the owner on 18 Nov 2026 (row 187, in part).

## [0.136.0] - 2026-11-18 - Draft

How full topping up fills a machine is now your choice

### Added

- **A new setting, How full to fill them**, under Keep machines and mechanoids topped up: **Its own fill level** (the default, as
  before), **At least half full**, **At least three-quarters full** or **Full**. A higher level keeps more spare material in the
  machine and takes more out of your stockpiles. No choice ever fills a machine less than its own fill order would. An engineering
  drone bay holds 360 steel: its own level is 60, half 180, three-quarters 270.
- **For other modders**: a PhobosTopUpDef can name the comp's capacity and what it holds now (capacityMember and heldMember,
  together); without them the machine fills to its own level whatever the setting says.

### Compatibility and limits

- A haul is still one stack a trip, so filling a drone bay from empty to full takes a few trips.

## [0.135.0] - 2026-11-18 - Draft

Mechanitors top up the mechanoids that carry a store

### Added

- **A mechanitor tops up the colony's mechanoids that carry a store of material**, walking out to them as they do to repair them:
  The Dead Man's Switch's Hermit Crab and Cluster Weaver, which carry steel for the drones they send out. It is Smithing work, for
  mechanitors only, just after mech repair, and skipped while the mechanoid is fighting, burning, hostile or berserk.

### Changed

- **Topping up puts the material straight into the machine's own store.** It used the game's haul-to-container job, which puts
  things into the first store a thing has; on a mechanoid with another store that could have been the wrong one. One stack a trip.
- **The setting is now called Keep machines and mechanoids topped up** (was Haulers keep machines topped up). It covers both; its
  default (on) and its saved value are unchanged.
- **For other modders**: a PhobosTopUpDef can leave out buildings or mechanoids (buildings, mechanoids, both on by default), and its
  comp must keep a store of its own (an IThingHolder), or the Def stands down with a warning.

### Compatibility and limits

- A mechanoid that walks away is followed; one that turns hostile or berserk ends the trip, and the steel is dropped where the
  mechanitor stands.

## [0.134.0] - 2026-11-18 - Draft

Haulers keep machines topped up, and a report on why nobody loads a vehicle

### Added

- **Haulers keep machines that hold a material topped up.** Some machines hold a store, such as a drone platform's steel, and only
  offer a right-click order to fill it. Colonists doing hauling work now bring the material by themselves whenever such a machine is
  short of the level its own fill order fills it to, once it is short by enough to be worth the walk. The order by hand still works.
  Which machines are covered is said by other mods of ours in data: D'thorga Patches 0.22.0 names the drone platforms of Fortified
  Features Framework, which The Dead Man's Switch uses. With none named, the work is skipped at once.
- **A new setting, Haulers keep machines topped up** (on), in D'thorga Framework's settings. Off: such machines are filled by hand only.
- **A dev action, Vehicle systems: why is nobody loading this vehicle?** With a vehicle selected that has a cargo order nobody is
  carrying out, it writes to the log where the loading stops: the order, whether the vehicle is on the loading list, its weight
  against its limit, and how many colonists have the work switched off, may not go to it, cannot reach it, or would take the job now.
- **For other modders**: a PhobosTopUpDef names a comp class and where on it to read how much more it wants and of what; every
  building with that comp is then topped up. No code is needed. A wrong name is reported once at start-up and that Def stands down.

### Compatibility and limits

- Topping up reads other authors' comps by member name. If an update of theirs renames one, the load line and one warning say which
  Def stands down, and those machines go back to being filled by hand until the Def is put right.
- Buildings only: a store carried by something that walks (a carrier mechanoid) is not topped up.
- A machine is filled only to the level its own fill order reaches, which for a drone platform is its starting store, not its
  full capacity.

## [0.133.0] - 2026-11-18 - Draft

Trailers get our Health tab, and tyres that wear as they are towed

### Added

- **Trailers have systems of their own: their tyres.** The Billy field kitchen, the Pintle flatbed, the two bowsers and the shower
  trailer now wear their tyres while they are towed, on the map and on caravan journeys, faster off the roads, just as a vehicle's do.
  Worn tyres are named on the trailer; worn through, they can burst and damage its axles. A tyre service renews them with a tyre set.
- **A trailer shows our Health tab** (parts grouped with pips, wear lines, Mass with a value) where it showed Vehicle Framework's plain
  list, and a **Systems** tab with its tread and the tyre service. It has no Dashboard: it has no driver or engine.
- **A new checkbox, Trailers**, among the vehicle kinds in D'thorga Framework's vehicle settings (on): off, trailers go back to having
  no systems of ours, after a restart.
- **For other modders**: a loadout's selector has a trailer switch, No unless given, so a loadout claims trailers only when it says
  so. Any trailer made in XML with our trailer comp takes the trailer loadout.

### Save compatibility

- Safe in an existing save. A trailer's tyres start new. Nothing about a trailer's parts changes: its loadout adds no parts.

### Compatibility and limits

- Nothing yet stops a tow when a trailer's axles are wrecked; the trailer only says it cannot move. A trailer's tread wear lowers its
  own speed figure, which nothing reads while it is towed.
- A trailer never gets a hitch of its own, never counts as running an engine for its pumps or set-up, never lays a second set of pipes,
  and is not slowed by the dark (the vehicle towing it sees the way).

## [0.132.0] - 2026-11-18 - Draft

Thin air in high country, and aircraft that burn fuel by what their engines do

### Added

- **Thin air at height.** Every world tile has a height above the sea, and a map is as high as its tile. An engine without a
  turbocharger loses power from the sea up (about 15 per cent at 1,500 m), a turbocharged one holds its power to about 1,500 m and
  loses it more slowly above, and a gas turbine loses power all the way. Lost power tells only where power is what holds a vehicle
  back: a climb, mud, sand, a heavy tow. A helicopter needs more power to hover in thin air while its engines give less, so the lift
  check before launch and the hover margin follow the height; a jet has less thrust for a vertical landing. Radiators cool a little
  less. While it matters, the inspect pane and the Systems tab say the air is thin and how much power the engine has left.
- **Aircraft fuel follows the engines.** Flying between places, an aircraft in good order with nothing switched on burns exactly
  what its author set; a worn hot section, cabin air and electrical loads add a few per cent, and the range shown before a flight
  counts them. Over a map, flying about burns what its author set, and a lift-off, a climb and a hover burn more: a Harrier hovering
  down burns about twice what it does flying about.
- **An aircraft's Systems tab lists what its engines give besides flying**: the alternator, cabin air and, on a jet with puffer jets
  in a hover, the air for them.
- **For other modders**: an engine Def says whether it is turbocharged and to what height it holds its power; a flight profile names
  the phases its fuel rates stand for and where a flight framework keeps its own on-map fuel rate; a system's flow can read how well
  the air cools (Input_AirCooling). The thin-air rule is in the Framework's core (AirRule) for anything that breathes or flies.

### Changed

- **An aircraft idling on the ground with its pilot aboard now burns fuel**, where the Harrier, the Hind and the Mongoose burned
  none: about a quarter of the flying rate on a jet and nearer two-fifths on a helicopter. Take the pilot out when it is not needed.
- **What a gas turbine drives now heats and wears it.** On a turbine tank the alternator and anything else on the engine's ledger
  count into the turbine's work, as they already did for a piston engine's heat. On an aircraft the alternator and the bleed air do.
- **A turbine's generator is costed at a sensible speed.** It was read at the turbine's own speed times a pulley ratio, the worst
  end of the alternator's efficiency curve; it now turns at its own geared speed, so it takes a little less from the engine.
- **An aircraft engine's size is now a class figure** (authored: 250 kW a tonne for helicopter turboshafts, 1,500 for jets and
  thrusters), where an aircraft with no figure took a truck's 30 kW a tonne. It only sizes what the alternator and bleed air take
  as a share of the engines' work, which read about ten times too heavy before. Lift and thrust are unchanged.
- **The engine line's load on a turbine is the engine's whole load**: flying or driving, and what the ledger lists on top.
- **Idle fuel shares for aircraft turbines** are re-authored from published idle fuel flows now that something reads them: 0.05 for
  a jet, 0.2 for a helicopter's turboshaft (both were 0.25 and read by nothing).

### Balance

- Every figure is in the design record with its source or the word authored. The ones to watch in play: how thirsty idling on the
  ground feels, and a helicopter lifting a full load from high country.

### Compatibility and limits

- **Two new settings, both on by default**, under vehicle systems: Aircraft fuel follows the engines, and Thin air at height. Off,
  aircraft burn their authors' flat rates and every tile is treated as sea level.
- **Only the player's own vehicles are affected.** Other factions' vehicles and aircraft keep their authors' rates and lose nothing
  to thin air. Thin air takes engine power only from a vehicle with the full drivetrain model; electric vehicles and thrusters are
  not affected.
- A flight between places has no cruising height: it keeps the air of the place it left. Off the planet's surface the air reads as
  sea level.
- On a map the fuel is settled by reading what the tank lost to the game and the flight framework, then burning or handing back the
  difference, so nothing is charged twice. While a tank leaks nothing is handed back. If a flight framework's own fuel rate cannot
  be found, that aircraft's fuel on a map is left alone.
- No new Harmony patch: flying between places goes through the one patch that already carried a sling load's fuel.

### Save compatibility

- Safe to add to a running colony. Nothing new is saved.

of the test list).

## [0.131.0] - 2026-11-18 - Draft

The engine-load ledger: what the engine drives takes its power and its fuel

### Added

- **A ledger of what the engine drives besides the wheels**, worked out at each look: the alternator, the water pump, the power steering
  pump, the radiator fan (when the engine runs hot), the air-conditioner compressor (while the cab is cooled), the air brakes' compressor
  (while the air is topped up) and a tanker's engine-driven pump. What they take comes off the power left for driving, so a vehicle at
  the limit of its power (a climb, mud, a tow) is a little slower with them on, and it is burned as fuel and turned to heat with the rest.
- **The Systems tab says what the engine is driving**: the names in Operator mode, each with its kilowatts in Engineer mode.
- **A worn or damaged drive belt slips under a heavy load**: it passes only what it can carry, so the battery charges less and the
  engine cools less, and a message says so. Switching loads off stops the slipping.
- **For other modders**: a shaft load is a Def (PhobosVehicleShaftLoadDef), so a mod adds one in XML: its size as kilowatts or a share
  of rated power, how it follows engine speed, the conditions and inputs that work it, and whether the belt turns it.

### Changed

- **"Fuel use follows engine load" is now on by default** (owner, 18 Nov 2026). A vehicle with the full drivetrain model burns the
  author's rate at an ordinary cruise with nothing extra on, more under load, and about half of what it did at idle; what the engine
  drives costs fuel. A player who has switched the setting either way keeps their choice. Vehicles without the model, aircraft and
  other factions' vehicles are unchanged.
- **The alternator is charged for the electricity it makes**: what the loads draw and what the batteries are taking, and never more
  than it can give at that speed. Recharging a battery after a start now costs the engine; a winch pulling more than an idling
  alternator can give no longer does (the battery covers the rest, as before).
- **Working vehicles burn by what the engine does, while fuel follows engine load.** The Kelly drill rig's drilling takes half its
  engine (its share is now a Def figure), which burns close to 100 chemfuel a day where its fixed rate was 40, and nearly twice that in
  overdrive. The Datum survey truck burns about what it did. The Ullage tanker's engine-driven pump is a 10 kW load: pumping burns about
  14 a day, as it did, while idling without pumping now burns about 7. The Talus tipper's tipping and the Busbar generator set keep
  their fuel as it was (the generator set by the owner's decision). With the setting off, every fixed rate is as before.
- **The air conditioner's compressor is on the drive belt**: with the belt snapped the cab is no longer cooled. Its electrical load
  stays, as its blower and fans.
- **On the world map a road keeps half the country's grade and a railway a quarter** (authored), where both took all of it: a road
  through mountains is a 4 % climb, not 8 %. And a caravan's ground is read from the tile it is driving into, not the one it is leaving.

### Fixed

- The tanker's engine-driven pump cost the engine nothing above idling (the engine-loads record's check C6).

### Balance

- Sizes are authored from a heavy truck's published figures against a 400 hp engine: the fan 5 % of rated power at rated speed, the air
  compressor 1 %, the steering pump 0.75 %, the air conditioner 5.6 kW cooling a hot cab and 2.6 kW holding a cool one. The water pump's
  1 % and the tanker pump's 10 kW have no measured source. A sound belt carries 30 % of rated power (authored).

### Compatibility and limits

- Safe to add to an existing save: nothing new is saved.
- The fan's cooling is already in the radiator's figures; the ledger adds only what it costs when the engine runs hot.
- Turbine bleed air is not yet on the ledger. Altitude taking engine power, and descents with engine braking, are recorded for later.

## [0.130.0] - 2026-11-18 - Draft

The step back before engine loads: one engine picture, one fuel service, lost power as power, and three hot spots fixed

### Added

- **Vehicles say what they burn.** In Operator mode the inspect panel shows "Burning about X chemfuel a day"; in Engineer mode it also
  splits it into the engine, standing work, heaters, a leak and flying work, from what the vehicle actually burned over the last hour or so.
- **For other modders**: an engine power effect for stages (Effect_EnginePower), an input for the alternator's output
  (Input_AlternatorOutput), a fuel use on the fuel-burning effect (use: Heater, Leak and so on), and the alternator's curves and the
  load-shedding thresholds in the rules Def, where XML can patch them.

### Changed

- **A choked air filter, a warped cylinder head and a weak fuel pump now take power from the engine** instead of slowing the vehicle
  everywhere (the owner's pick, 18 Nov 2026). With the full drivetrain model the vehicle keeps its speed on a road and labours where power
  runs short: climbs, mud, towing and heavy loads. Vehicles without that model (aircraft, the simple model) are slowed by the same
  factor as before. The dashboard and the stat card still name the fault.
- **The alternator's efficiency follows its speed**: 58 % at low speed, 55 % at a road engine's cruise, falling to 45 % flat out (the
  owner's pick: Remy's typical 55 %, falling with speed), where it was 0.6 throughout. Lights, heaters and the camp loads cost the engine
  a little more power than before: a few per cent at idle, up to about a tenth at speed.
- **The electrical loads' fuel is charged at what they add**: 2.5 kilowatts of fuel power for each kilowatt at the shaft, with the engine's
  friction counted once; before, they were charged at full-power fuel, friction and all, about 15 % too much. This only matters with
  "Fuel use follows engine load" on.
- **The world map's range uses the factor the burn itself uses**: tunes, a clogged air filter and, with the fuel model on, the loads.
  Before, it counted tunes only.
- **The Engineer inspect line shows the engine's load once**, on the engine's line, where two different load figures could disagree;
  the other line keeps the electrical draw and the air.
- Under the hood: one engine picture worked out once per update (why it turns, its speed, driving's and the loads' shares); one fuel
  service every burn of ours goes through; power's units changed in one place, the game's watts still taken as real watts; the
  alternator's output curve written once in the rules Def where three systems each had a copy.

### Fixed

- **Three costs the owner's recording of 18 Nov 2026 found.** A mechanic repairing a vehicle asked every tick whether a tuning rig was near,
  and each asking walked every building the colony owns; depot bays did the same for every vehicle on every rare tick; and the game's very
  frequent question of what a vehicle holds made three component lookups each time. Rigs and bays now come from a list of their own on
  each map, the rig answer is kept for a second, and the held components are found once. Each vehicle's update also stopped allocating
  its stat-factor tables and stopped asking every stat in the game of every stage. Not yet measured after the change.

### Compatibility and limits

- Safe to add to an existing save: nothing new is saved. The fuel rates build up again over the first hour after a load.
- Bleed air on turbines (step S7) waits for the engine-load ledger it is to join.

## [0.129.1] - 2026-11-18 - Draft

Two faults in the vehicle electrics, found while reviewing engine loads

### Fixed

- **A flat battery now puts the lights out.** With the engine off and no grid nearby, headlights, work lamps and the night heater kept
  running on a battery with nothing left in it, and the night heater kept burning fuel, while the Systems tab called the same loads
  dead. Now every load, switch, weapon drive and powered fitting asks one rule: a load has power while the engine turns a working
  alternator, a grid carries it, or the battery holds charge. A battery that went flat powers things again once it holds twice the flat
  line, so a trickle charge does not flick lights on and off. A message says when the battery goes flat and which loads went out, and
  the inspect line says nothing electrical works until it is charged. Camp loads on a house battery are not affected.
- **A slow diesel-electric engine now charges its battery at idle.** The alternator turned at 2.5 times engine speed on every engine,
  so the diesel-electric shunter's alternator, idling at 450 rpm, never reached the speed it starts charging at, and gave about 71 %
  at full speed. Each engine now has its own alternator ratio: 2.5 as before, and 4 on the Framework's diesel-electric (authored),
  which gives about half at idle and 90 % at full speed.

### Compatibility and limits

- For other modders: an engine's Def may set alternatorRatio, and the engine-speed input may follow it with alternatorSpeed.
- Weapon drives read the same rule, so a working alternator now powers a turret drive on a flat battery, as a grid already did.
- Safe to add to an existing save. Found by reading the code (docs/development/vehicle-engine-loads.md, checks C1 and C4).

## [0.129.0] - 2026-11-17 - Draft

Vehicle accessories, the power budget: a 12-volt fridge, a house battery and a power outlet

### Added

- **A 12-volt fridge** (accessories Y7): made at the vehicle parts bench and fitted to a land vehicle's new fridge bay. While it has
  power it keeps the cargo food closest to spoiling cold, up to 30 kg at 4 degrees C, choosing by itself (owner's choice, 17 Nov 2026).
  It draws more in the heat, and says once if it loses power. Without a house battery it runs the starting battery down with the engine off.
- **A house battery** (Y5): a second 100 Ah battery on its own tray. The fridge and outlet draw on it alone and stop at a low-voltage
  cut-off, so the battery that starts the engine is always kept. It charges from the alternator once the starting battery is full, or from
  shore power, and shows on the Dashboard while fitted.
- **A power outlet** (Y1): switched on while the vehicle stands still, the hidden conduit beneath it powers lamps, a radio or a bench wired
  to it, up to 300 W (600 W on 24 V), giving only what they ask and never filling a colony's batteries. It runs on the battery, or the
  engine idling keeps its conduit down and carries it on fuel.
- **Accessories are kits** (owner's choice): the fridge, house battery and power inverter are made at the vehicle parts bench (vehicle
  electrics research), loaded into the cargo and fitted. Taking one off puts its kit back in the cargo (owner, 13 Nov 2026); the brackets
  and wiring are not returned. Each weighs what its kit weighs, taken from the cargo capacity, and the stat says so.
- **For other modders**: a fitting may now bring its own electrical loads, a weight in kilograms and what it gives back; a load may scale
  its amps by inputs and be a camp load; a system may run only while a fitting grants an ability.
- The kits' and switches' pictures are AI-generated with OpenAI's image API, picked by the owner (17 Nov 2026).

### Compatibility and limits

- Land vehicles only: every land vehicle gains a fridge bay, a house battery tray and an outlet panel to fit them to. No setting added.
- Safe to add to a running colony. Before removing the mod, take the accessories off to get their kits back; a vehicle keeps nothing of
  them otherwise. New test rows 178 to 180.

## [0.128.0] - 2026-11-17 - Draft

Upgrades that need any one of several, and a quieter inspect pane for vehicles

### Added

- **Upgrades that need any one of several** (owner, 17 Nov 2026, from a screenshot of the tanker's flat upgrade tree): an upgrade tree
  can now say a node needs any one of a set of others, such as a tank of any kind, and whether that one is held on while the node is
  fitted. The Upgrades tab draws each such link as a branch, and its Upgrade and Remove buttons say what to fit or take off first
  instead of doing nothing. Other factions' vehicles follow it when they come with upgrades. The bulk tanker in D'thorga Vehicles
  0.64.2 uses it. For modders: see Upgrades that need any one of several in the vehicle systems modding guide.

### Fixed

- **The vehicle inspect pane lists only readings worth a look** (owner's screenshot, 17 Nov 2026: in Engineer mode the tanker listed
  all sixteen readings in one long line). In every display mode it now names only readings at a stage worth a look, such as a freezing
  cab or gearbox, with their figures in Operator and Engineer modes, plus what the vehicle waits for, the battery and the Engineer
  summary. Every reading is still on the Dashboard and Systems tabs.

### Compatibility and limits

- Safe to add to a running colony and to remove: nothing new is saved. An upgrade already fitted without its new parent stays fitted.
  No setting added or changed. New test row 176.

## [0.127.0] - 2026-11-17 - Draft

The drill rig, the tanker and a loading chute work with storage (universal hoppers UH3, UH5 and UH13)

### Added

- **The drill rig fills storage beside it** (UH3): each portion goes into a storage building of the colony's own within 3 cells of the
  hole (authored reach) that would take it and has room, nearest first, so a rig beside a bulk bunker or a hopper feeds a line with no
  hauling. What no storage takes, or what does not fit, is set down beside the hole as before.
- **The tanker's item port fills storage touching it** (UH5): stacks pumped out as items go into a storage building of the colony's own
  under or beside the tanker, such as a hopper at the start of a belt, before being set down beside it.
- **The loading chute's workings** (UH13): a one-cell storage building that drops what it holds, a few stacks every few seconds, into the
  cargo of a standing vehicle of its own side parked across its spout, as much as the cargo has room for. With no vehicle there, a moving
  one or a full one, it holds its goods and its inspect line says what it waits for. The building itself is in D'thorga Vehicles 0.64.0.

### Compatibility and limits

- Safe to add to a running colony and to remove: nothing new is saved. Never fills or loads another faction's storage or vehicle. New
  test rows 172 to 175.

## [0.126.0] - 2026-11-17 - Draft

Field care gives way to the carry, and helicopters take casualties aboard

### Added

- **Take casualties aboard** (the owner's idea of 17 Nov 2026): a switch on any vehicle with the litter kit fitted, off to start. While it
  is on, doctors carry downed people to its litters when it is nearer than their bed, or when they have no bed, until every litter is
  taken; it then says so, and the next casualties go to bed as usual. Colonists, slaves, prisoners and guests are carried; anyone set to
  no medical care is left alone. With Search and Rescue, its field responders do this work too, ahead of carrying to a far bed, and a
  casualty bleeding towards death is treated where they lie first. Fly them home and press Unload casualties for the short carry to bed.
  It cannot be switched on while the vehicle moves or flies. Its button has a picture of its own, drawn in code like the Unload button.
- **Field care for every mod**: the shared health layer now tells a patient on the ground from one in a bed, and gives doctors a way to
  hold a patient on the ground that never stops a carrier. D'thorga Medical 0.18.0 uses it for all its doctor jobs.

### Compatibility and limits

- Safe to add to a running colony and to remove: the switch saves one value per vehicle. Priorities are agent choices, for the owner to
  revise. Other factions' vehicles never take casualties aboard: it is the player's order. A captured vehicle with the kit gets the switch.
- No settings were added or changed. New test row 171 (and row 170 for the field care, with D'thorga Medical 0.18.0).

## [0.125.0] - 2026-11-17 - Draft

The tipper fills storage, and trucks load from it (universal hoppers UH1 and UH12)

### Added

- **The tipper tips into storage** (UH1): a storage building of the colony's own inside the outlined tip area, such as a bulk bunker,
  a hopper or a shelf, now takes whatever its storage settings allow, nearest cell first. Once it is full, the rest of those things
  stay aboard and the truck says why (owner's choice, 17 Nov 2026), rather than spilling beside it. Things no storage there would take
  still go on the ground as before, so a mixed load comes off in one tip. The report says how many stacks went into storage.
- **Vehicles may load from here** (UH12): every storage building, from every mod, has this switch, off to start. With it on, a
  truck's loading grab parked within reach may lift goods out of that storage as it lifts loose things, so belts or haulers can fill a
  load-out bunker or shelf while the truck is away. Only storage of the truck's own side, and never a thing someone has already claimed
  to carry. The button reuses the loading grab's picture.

### Compatibility and limits

- Safe to add to a running colony and to remove: the switch saves one value per storage building, and nothing else is saved but a
  count for the tip's report. New test rows 167 and 168.

## [0.124.0] - 2026-11-17 - Draft

Serious work waits for the dyno bay

### Added

- **Heavy overhauls need a dyno bay** (cross-links S3): machining a badly warped cylinder head and a turbine's hot-section overhaul now wait
  until the vehicle is parked within reach of a working dyno bay. Their supplies are still loaded wherever it is, and its inspect line says
  what it is waiting for. A slightly warped head is still put right by an ordinary repair anywhere, and a worn hot section only breaks down
  more often, so nothing is stranded far from home. Other modders can mark any service so.

### Changed

- **The setting "Tunes and changes of grade need a dyno bay" is now "Tunes, changes of grade and heavy overhauls need a dyno bay"**, and
  covers the two overhauls too. Still on by default; turned off, all of them are worked anywhere.

### Compatibility and limits

- Safe to add to a running colony: a head or turbine already waiting for the work simply waits for a dyno bay. New test row 165.

## [0.123.0] - 2026-11-17 - Draft

Cross-links, round four: brakes and clutches that feel the load, shots that hole tanks and short wiring, wet brakes, dusty filters, power
steering, the cold-weather pack's new fittings, boost, and raiders who feel a hurt driver and the dark

### Added

- **A shot-through fuel tank leaks** (cross-links G11): a hit on a vehicle's own fuel tank gives it a holed fuel tank, seeping, leaking or
  pouring out, losing fuel even with the engine off until it is repaired or patched in the field. Only on a tank whose author gave it no leak
  of its own, so Vanilla Vehicles Expanded's tanks, which already leak, never leak twice.
- **A hit to the wiring kills a circuit** (G12): a hit on the battery or the alternator can short one or two of the vehicle's switched loads
  (headlights, heaters, work lamps, the air conditioner). A message names them, the Systems tab says each is dead, and a repair puts them
  right. The same circuits stay dead after a load, with nothing saved for it.
- **Brakes and clutches wear by the load** (T4): brake wear grows with everything aboard and behind the hitch (up to three times) and with
  the speed it is stopped from, so a laden or towing truck needs pads sooner. A new **clutch wear** grows a little at each take-off, more
  with a heavy load; worn, the clutch slips on a hard pull, and worn through, the vehicle will not drive until a mechanic fits a new one from
  a **clutch kit** made at the parts bench (8 steel, 1 component; on the depot bay's shelf by default).
- **Wet brakes after a ford** (G6): driving through shallow water, marsh or a river soaks the brakes, and the driver goes a little slower
  until about half an hour's driving dries them.
- **Dust clogs the air filter** (G8): while the engine runs, dust builds up in its filter, three times as fast in a desert and four times
  faster again in a sandstorm. Clogged, the engine is down on power and burns a tenth more fuel, and calls for its engine service, which
  fits a clean one. In wet country a filter lasts past its service.
- **Power steering on heavy vehicles** (G17): heavy land vehicles get a power steering pump and its own fluid. Hit, it spills its fluid; with
  the fluid low or the pump wrecked, the steering is heavy and the vehicle crawls at about 60 % speed until it is repaired and topped up
  (a top-up takes 2 chemfuel).
- **New fittings**: heavy-duty brakes (wear at 0.6), a transmission cooler (gearbox cooling 1.4), a gear-reduction starter (a cold engine
  starts on a tired battery, and each start takes less), cab insulation (the cab holds its warmth longer and the night heater burns less), a
  fuel heater (the fuel never gels), a battery warmer (on shore power the battery stays above freezing) and a heavy-duty air filter
  (clogs at 0.4 the rate). Their pictures are borrowed from our nearest icons until the next art run.
- **The cold-weather pack** now also orders the gear-reduction starter, the fuel heater and cab insulation.
- **Boost**, a third tune beside Engine and Gearing, offered only with a turbocharger fitted: low, standard and high boost. High boost gives
  a tenth more power for a quarter more heat and a tenth more fuel. Taking the turbocharger off stands the boost down.
- **Raiders feel a hurt driver and the dark**: other factions' vehicles now read their driver's state and driving in the dark, as ours do, so
  a raid with a hurt or tired driver comes in slower. Raiders burn their headlights at night, so only one with none is slowed by the dark.

### Changed

- **A driver in a mental break is passed over** when the driver's fitness is read. Vehicle Framework already lets nobody in a break drive, so
  a vehicle whose only driver breaks cannot move: cross-links G3 was its already, and is recorded so.
- **A family never fits over its own fitting**: a part that already carries one of a family's fittings is taken by it, so ordering the pack
  twice orders nothing new (with two fittings for one part, they would have swapped back and forth).
- The README no longer calls RimWorld 1.6 supported, marks the 0.107.0 and 0.108.0 notes on visible pipes as replaced by the hidden pipes of 0.108.1, and names the former medical mods as parts of D'thorga Medical. No change in play.
- The README is cut to today's gotchas, a feature list linking the player guide, the settings and links for modders; version notes live in this changelog and the modder material in the new framework modding page. No change in play.
- Comments in the Defs and code name the design records they now live in, after fifteen design records were merged into eleven on 17 November 2026. No change in play.
- The Vehicles at Work tie-in names each of its three helpers in full in its own patch, so the build checks now confirm the helpers and the patches' parameters against the installed mod, as they do for the shot-angle tie-in with Combat Extended. No change in play.

### Save compatibility

- Safe to add to a running colony. Heavy vehicles gain a power steering pump part, appended and whole; fuel tanks and cabs are found among
  each vehicle's own parts. Clutch wear, the air filter and wet brakes start new and clean.

### Compatibility and limits

- An automatic gearbox's torque converter wears like a clutch here (a simplification). A towed vehicle's own steering is not read. The
  battery warmer keeps the battery warm only while plugged in. The cab insulation goes only where the vehicle has a cab, upholstery or roof
  part to fit it to. A part takes one fitting, so the pack's deep-cycle battery and a battery warmer do not go on the same battery.
- No settings added, removed or changed. New test rows 158 to 164.

## [0.122.1] - 2026-11-17 - Draft

The litter kit needs research

### Balance

- **The litter kit needs vehicle tuning**, as every other fitting does (research-gates audit of 17 Nov 2026, the owner's pick); it needed none.
  A litter kit already fitted stays fitted.

## [0.122.0] - 2026-11-17 - Draft

A kettle that needs water, a trailer's own water, rooms that share a wall, and a heater that burns only when cold

### Added

- **A field stove's parts can hold its bills back**: the stove asks them through the game's own bill check, so a kettle without water waits and
  says why, with no Harmony. With Dubs Bad Hygiene, the kettle's batches take their water from the plumbing beneath it.
- **A trailer's own water** (with Dubs Bad Hygiene): a trailer with no tank comp keeps its water in its hidden stand-in tower while set up and
  aboard while packed, in a bigger tower while an upgrade is fitted; bowsers and plumbing fill it as any tower.
- **A heater that burns only when cold**: a generic part for any fuelled heater, burning its fuel only below a set temperature.

### Changed

- **Set-out rooms may share a wall**: a shared wall is built once, and a door in either room's wall there wins, so one room's flap opens into
  the next.

### Compatibility and limits

- New test row 156. No settings changed.

## [0.121.0] - 2026-11-17 - Draft

Working trailers set things out: canvas rooms, a power point, and the field kitchen's and shower trailer's workings

### Added

- **Set-out pieces** (the trailer base's B0.3 and B0.4, built with D'thorga Vehicles 0.59.0): a working trailer names in its Def the buildings it
  sets out beside itself when a colonist sets it up, and a canvas room of walls, a flap door and a canvas roof. Pieces go on whichever side is
  clear; each refusal says what is in the way. While packed, the pieces are held inside the trailer with their fuel, bills and contents, so nothing
  is lost and a save holds each once. The roof always comes off before its walls, so it never falls on anyone. A trailer destroyed while set up
  leaves its pieces standing. Other modders can make working trailers in XML.
- **A power point for set-out pieces**: the rig's own, set out beside the tent. Pieces that take power read it: work tables named for it work
  faster while plugged in (a part on the game's own work-speed stat), lamps light, and the draw shown at the power point follows what is working.
- **The field kitchen's workings**: a range that takes every recipe of the tables the game's cooks use (found by that list at start-up, so other
  mods' stove recipes work), a kettle offering recipes only with an upgrade fitted, and a cold box that is the game's own kind of holder (haulers
  fill it, cooks take from it) keeping its food at 4 degrees while plugged in.
- **Caravan cooking**: once a night, a resting caravan's cooks turn raw food into simple meals at a field kitchen it carries, on its own wheels
  or behind a hitch, burning the kitchen's fuel or chemfuel and wood from the packs.
- **The shower trailer's Dubs Bad Hygiene workings** (only with Dubs Bad Hygiene): a hidden stand-in water tower beneath the parked trailer, kept
  topped up from its tank, so every litre a shower or flush uses comes off the tank, and a hidden stand-in septic tank that is its waste tank,
  emptied by Dubs' own colonists or by our tanker; hidden plumbing under everything set out; and a water heater that burns half the chemfuel
  while plugged in. With Dubs' own unlimited pumping on, the stand-in never gives water back to the tank.
- **Sounds for working trailers**: a field stove's burner loop while it cooks and a one-off as a batch starts, the tent's sound as it is
  pitched and struck, a trailer's legs at a hand set-up or pack-up, and a water heater's burner while it heats; each named in the Defs.
- **New setting: "Field kitchens cook in a resting caravan"**, on by default (Mod settings, D'thorga Framework, vehicle systems list).

### Changed

- **A trailer's parts have their say in setting up and packing up**: the set-up button is greyed out with the reason when there is no room for
  the tent or someone is working inside it.
- **Two shared tank calls**, take out and put in, for parts of a trailer that use its tank.

### Compatibility and limits

- New test rows 152 to 155. The water heater's power bonus is half the chemfuel, not faster heating: Dubs' boiler cannot heat faster than its store
  fills (agent's choice for the owner's "power a bonus"). Caravan meals roll food poisoning at the cook's own chance plus the game's 2 percent for
  cooking outdoors.

### Save compatibility

- Safe to add to a running game. Pack trailers up before removing the mod: a pitched tent's walls, canvas roof and pieces would be left as
  unknown things.

## [0.120.5] - 2026-11-17 - Draft

Thirty-six faults fixed in the vehicle work of the last week, before the owner tested it: found by a read of the code at the owner's word
(docs/development/fault-read-2026-11-17.md).

### Fixed

- **Under Combat Extended, air defence can bring an aircraft down.** An interceptor's hit is now as armour-piercing as Combat Extended's own
  blasts of its size; every hit had been turned by the Harrier's armour.
- **Under Combat Extended, a weapon stops when its mount is shot out**, and raiders' crews leave a vehicle that can neither move nor fire.
  Combat Extended's damage never told Vehicle Framework that a part's health had changed.
- **A thrown track stops a tank that has a speed upgrade.** The upgrade's extra speed had been added back after the track's nothing.
- **The Dead Man's Switch sees an aircraft where it is, at its real height.** It had seen each aircraft at the start of its leg, and at a tenth
  of its cruising height for the whole of a direct flight. Passing a waypoint no longer makes every missile already in the air miss.
- **The Harrier's chaff and flares button works during an attack run and a runway approach.**
- **An autonomous turret stopped for lack of power fires again when power returns.** It had kept its target, drawing power for a drive that
  was off, and never looked for another until the game was loaded again. A flat battery on a grid that carries the vehicle's loads no
  longer stops it.
- **The grid pays for what it gives a parked vehicle, and only that.** A vehicle now charges from the grid only through the conduits laid
  beneath it, once the grid has switched them on: not beside a powered machine, not with a conduit touching only a corner, not in a brown-out.
  Nothing is billed while its engine runs, and no charge is billed while a generator set's service lead gives it.
- **Parking on the grid no longer shows a needs-power mark on every cell**, nor clicks as each comes on.
- **A trailer or towed vehicle arriving at the north or east edge of a map is no longer destroyed as it is set down.** Even-length vehicles
  facing south or west were checked against the wrong cells. The hitch and the winch use Vehicle Framework's own footprint now.
- **A towed or winched vehicle no longer turns to face its old place at every load**, nor draws itself 45 degrees off the tow.
- **A tractor arriving at a map edge is no longer stuck.** Where there is no room behind it for its trailer to follow, the trailer is set down
  beside it unhitched, and the player is told.
- **A trailer ticked in the caravan window while hitched is no longer saved twice** and lost after a load mid-journey.
- **A vehicle on the recovery tow or winch takes its pipes and conduits with it**, rather than leaving them behind and laying more on the way.
- **The winch refuses a vehicle set up for work**, as the hitch does.
- **The weight behind a tow is known again after a load mid-journey.**
- **An overloaded truck no longer reads as knocked out**, with the crew alert and the has-stopped message.
- **The tanker's electric pump runs on an empty fuel tank**, as its upgrade says.
- **Smaller:** a raider's warning receiver works before anyone looks at it; a launch from a caravan gets the air-defence warning, and every
  warning measures from where the aircraft is; a reconnaissance flight's speed is Vehicle Framework's; a loaded game no longer wakes air
  defence late; a second hit in one moment counts against oxygen; a cranked turret with no sway of its own aims worse under Combat Extended
  too; on the move is read at once for a cranked turret's aim; the salvo button's time comes from its rule; a blind salvo is reported; a
  headlight reaching past the map's edge lights the edge; the listening array draws no power off the map; a field re-fit healed to full is
  forgotten; a couple asked for on another map is called off; two rare paths that could hang the game or stop a turret are guarded.

### Balance

- Under Combat Extended a cranked turret's sway starts from at least 1 before it is widened (an authored starting value, 17 Nov 2026, for the
  owner to tune).

### Compatibility and limits

- An aircraft's height is measured from where its flight was first seen. After a load mid-route, a later leg reads as climbing near its
  start: an approximation.
- A vehicle parked where every cell already has a conduit has no hook-up of its own, so no shore power from that grid; leave a cell free.
- Vehicle Framework's own weapon gizmo can still hang the game on a weapon mounted three deep whose mount is out; none on the owner's list is.
  A report for its author is drafted in the fault-read record.
- The rules setting for how far a parked vehicle reached for shore power is gone; the conduits beneath it do that now.

## [0.120.4] - 2026-11-17 - Draft

The lights dev action names the sky

### Changed

- **Lights: what lights this place?** now says whether the cell is open to the sky and how much light the sky gives it now, and how many
  lights the map holds. The owner's glare over the market (17 Nov 2026) turned out to be daylight on snow in an open courtyard ringed by
  overhead mountain, which is dark under its rock: lamps alone bring a cell to at most 50 % in the game's sum, so readings of 93 to 99 %
  that fell as the evening came on were the sky. No change in play.

## [0.120.3] - 2026-11-17 - Draft

The lights dev action reads where each light really is

### Fixed

- **Lights: what lights this place?** missed the lights most likely to cause a glare that never goes out (the owner's first use, 17 Nov
  2026: the game called the cell 99 % lit while the action listed nothing that reached it). The game records a thing's light at the cell
  the thing stood on when it was lit and does not move it when the thing moves, so a mech, pawn or vehicle with a light of its own leaves
  that light where it stood. The action looked for lit things by where they stand now. It now reads the light grid's own records: every
  light that reaches the clicked cell, where it really is, its radius and overlight, and what lit it, flagged when that thing has moved,
  gone or been destroyed. Glowing ground and other mods' lights with no thing behind them are named too.

### Compatibility and limits

- The records are read by name through Unity's list; if the game's shape changes, the action says so in the log and lists nothing. No
  settings changed.

## [0.120.2] - 2026-11-17 - Draft

The game no longer closes by itself when a Mongoose or an Mi-24 Hind fires its rocket pods

### Fixed

- **The game closed by itself, with no error message, when a Mongoose fired its rocket pods under Combat Extended** (the owner's crash
  of 17 Nov 2026, with a raider's Mongoose; Framework 0.119.0 to 0.120.1). Our fault. Vehicle Framework keeps one shared function that
  turns a shot's sway into its angle, which Combat Extended fills in. The Mongoose Attack Helicopter and the Mi-24 Hind put their own
  function round it for each rocket and put back what they found. Since 0.119.0 the Framework put its own round it too, for
  hand-cranked turrets, and left it there. Once any vehicle's turret had fired, the two each took the other for the original and
  called each other without end, until the game ran out of room and closed. It would have happened to the player's own Mongoose and
  Hind as well.
- The Framework no longer touches that shared function. A hand-cranked turret's wider sway is now applied inside Combat Extended's own
  function, where every shot ends once whatever other mods put round it.

### Compatibility and limits

- A test now refuses any code of ours that puts a function into one of Vehicle Framework's shared Combat Extended functions.
- If Combat Extended renames its function, hand-cranked turrets aim as well as powered ones under Combat Extended and the log says so
  once at start-up; nothing else is affected.
- As before, a weapon that VTOL Vehicle fires from its own fire points (the Mongoose's gun pods) does not get the wider sway.
- Found from the crash dump, the log and both mods' code; the fault was not reproduced. No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.120.1] - 2026-11-17 - Draft

The air-defence tie-in loads; lights can be listed, and a vehicle light left behind is put out

### Fixed

- **The air-defence tie-in of 0.119.0 never loaded in the owner's game** (the owner's log, 17 Nov 2026). The game checks an assembly's
  types as it loads, and D'thorga Framework loaded before The Dead Man's Switch - Expedition, whose types the tie-in names: the game
  rejected it with "Could not load type" and the aircraft tracks, warning receivers, launch warning and closed skies did nothing.
  Nothing told a mod sorter to load the Framework after that mod. The Framework now asks to load after The Dead Man's Switch -
  Expedition, Rimefeller and Vanilla Expanded Framework, the mods its tie-in assemblies name types from. **Sort your mod list again**
  (RimSort does it) so the Framework comes after The Dead Man's Switch - Expedition.

### Added

- **A vehicle light left behind is put out.** Our headlights and work lamps are lights with no thing behind them, which the game never
  saves and cannot name. Every one now stands in a list with its vehicle; every few seconds any whose vehicle has gone from its map is
  put out, with a log line naming the vehicle. No way of leaving a light behind is known: this is a safety net, and its log line would
  say how it happened (the owner's report of 17 Nov 2026: a white glare over the market that did not go out).
- Two dev actions: **Lights: what lights this place?** (click a cell: the log lists every glowing thing within 20 cells with its mod,
  radius and colour, our vehicle lights with their vehicles, and how many lights with no thing behind them are another mod's) and
  **Lights: put out vehicle lights left behind**.

### Compatibility and limits

- A test now holds every tie-in assembly's mods to the load-after list. Whether the glare the owner saw was ours is not known: nothing
  saved near it gives light, and no vehicle stood near. No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.120.0] - 2026-11-17 - Draft

The grid powers a parked vehicle, and an unpowered autonomous turret stops

### Added

- **A parked vehicle on a powered grid runs on the grid** (owner, 17 Nov 2026: "yes, and it draws real watts"). The hidden conduit a
  vehicle with a battery lays beneath it is now a power hook-up: the grid carries the vehicle's lights, heaters and turret drives up to
  60 A and charges its battery, and the colony's grid pays for every watt (about 1.1 kW for a turret drive at 24 V, through an 85 %
  supply; authored). The battery runs down only for what is beyond 60 A, or if the grid has no power to give. The hook-up shows among
  the grid's consumers. Before, the grid only trickle-charged at 10 A, free, so a turret on a plugged-in vehicle still ran its battery flat.

### Changed

- **An autonomous turret with no power stops while nobody is aboard** (owner, 17 Nov 2026). A weapon no seat works, such as GTek's L-ATV's
  weapon station, has nobody to crank it when its battery is flat and it has no grid: it is out of action, saying why ("no power, and
  nobody aboard to turn it by hand"), until it has power again. With anyone aboard it is cranked by hand like any other turret, as before.

### Compatibility and limits

- The hidden conduits earlier versions laid under parked vehicles are swapped for the hook-up at the next look. A generator set's own
  conduits draw nothing. A turret class from another mod that answers whether it is disabled without asking Vehicle Framework's own answer
  keeps its own. No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved. **Before removing the mod**, the hook-up pieces under parked vehicles go with it, as
  the hidden conduits did: the existing removal steps in the README cover them.

## [0.119.2] - 2026-11-17 - Draft

An autonomous turret draws power while it has a target

### Fixed

- **0.119.1 read the L-ATV's turret wrongly** (the owner's correction, 17 Nov 2026: that vehicle can work by itself). GTek's Oshkosh L-ATV
  has an autonomous weapon station, which its author means to fire with nobody aboard, so no seat works it. 0.119.1 made such a turret's
  drive draw only while somebody rode in the vehicle: the gun fought for nothing when alone and drew 40 A whenever a passenger sat in the
  back. Now a weapon no seat works draws while it has a target, tracking or firing, and nothing while it stands watch with nothing in
  sight (authored: a real station's standby draw is small beside its drive's). A weapon a seat works is as in 0.119.1: its drive draws
  while a person sits there. Either way, a parked vehicle on the grid with nothing to shoot at charges.

### Compatibility and limits

- An autonomous turret whose battery is flat still reads "turned by hand" with nobody aboard to turn it: its pace is slowed, not stopped.
  Left for the owner's word. No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.119.1] - 2026-11-17 - Draft

A parked, empty vehicle's turret no longer drains its battery; aircraft systems keep going in flight

### Fixed

- **A turret drive drew on the battery with nobody aboard** (the owner's report, 17 Nov 2026: a parked L-ATV on the grid stood at 0 %
  charge with frost on its battery). Vehicle Framework counts a weapon as manned whenever no seat that works it stands empty, which is
  also true of a weapon no seat claims, so such a turret's drive drew 40 A day and night: four times the 10 A a grid gives a parked
  vehicle. The drive now draws only while a person sits in a seat that works the weapon (or, for a weapon no seat claims, while anyone is
  aboard). The frost was real chemistry, not a second fault: a flat lead-acid battery's electrolyte is nearly water and freezes a little
  below zero, while a charged one is safe far colder; once the battery charges past 40 %, the frost stops.
- **An aircraft's systems stood still while it flew on the world map** (the owner's report, 17 Nov 2026: the cab heater did not seem to
  work in aircraft). Vehicle Framework holds an aircraft in flight without ticking it, so from take-off to landing the cab kept its
  take-off temperature, the generator charged nothing, engines and a lost generator's battery clock never moved, and the whole flight was
  caught up afterwards as hours parked. The player's aircraft now get the same look in flight that a parked vehicle gets, as often.
- A battery already empty read "running down ... about 0 seconds left". It now says it is flat.
- The Systems tab listed a part twice where it fills two roles of one system (the Cherokee's servos under its hydraulics).

### Changed

- On the Systems tab, a cab heater or air conditioner standing by because climate control is doing its job says so ("left to the climate
  control, which is running") in place of "standing by", which read as broken.

### Compatibility and limits

- With systems running in flight, wear and faults can now arrive in the air as they do on the ground: an engine can overheat, a battery
  can run down with the generator lost. An aircraft whose every engine fails in flight still flies on; only a hit from air defence brings
  one down. A vehicle whose battery frost already cost its battery some health needs that repaired as usual. No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.119.0] - 2026-11-17 - Draft

Air combat: aircraft as air-defence targets, warning receivers, chaff and flares, oxygen, and cranked turrets aiming worse

### Added

- **Aircraft in flight on the world map are targets for The Dead Man's Switch - Expedition's air defence** (owner, 13 and 17 Nov 2026;
  air-defence tie-ins AD3). Its radars track every aircraft in flight, any faction's, and a defended settlement may lock on and fire. A hit
  damages the aircraft where its own hit areas put it, people in seats included, and it comes down at a crash site only if it can no
  longer fly: flight controls below the take-off floor, every engine out, or the airframe broken (the owner's choice). Low-flying aircraft
  are seen later, by that mod's own radar rules. Each aircraft's speed, heights and size on radar are set in its loadout.
- **Warning receivers** (AD2). An aircraft carrying one tells you when a radar is tracking it, when a fire-control radar locks on, and when
  a missile is launched at it, naming the place. Shot out or without power, it is silent.
- **Countermeasure cartridges and chaff and flare dispensers** (avionics A16). Make cartridges at the vehicle parts bench (ten for 10 steel
  and 20 chemfuel, after the turbines research) and load them into an aircraft's cargo. Its dispensers fire two at every missile launched
  at it: with a working warning receiver a shot hits 0.6 as often and a lock takes half as long again; without one, they fire late and a
  shot hits 0.85 as often. On a map, aircraft whose dodge chance we scale (the Harrier, through D'thorga Patches) get a **Chaff and
  flares** button for ten seconds' extra dodge; it shows the cartridges' own picture. The cartridges' picture was made with generative AI
  on the owner's PC and picked by the owner.
- **Crew oxygen and the low cruise** (avionics A14 with L3). An aircraft that cruises high (the Harrier) flies its world legs low, at 0.85
  of its speed and 1.2 times its fuel, while its oxygen set is out; the set needs its part, power, and an engine giving bleed air.
- **A launch warning** (owner, 17 Nov 2026). Before your aircraft takes off towards or across an air defence that would engage it, that
  mod's own prompt names the danger and asks you to confirm, as it does for shuttles.
- **Closed skies** (AD7). An aircraft on the map of a base whose air-defence alarm has closed its airspace is refused take-off, with the
  reason, until the alert ends.
- **Cranked turrets aim worse** (knocked out, not destroyed: T5 and T6). A powered turret cranked by hand for want of power has no
  stabiliser and no powered sights: it hits 0.6 as often on the move and 0.7 as often at night or in poor weather. Under Combat Extended
  its aim sways more instead, at most three times as much.
- For other modders: the conditions When_Airborne and When_FlightPhase and the input Input_Bleed (avionics L3); the airborne phases are a
  list in the rules Def. A registry of take-off refusals from other mods' state (LaunchChecks).
- **A setting, Crews feel thin air when oxygen fails at height** (off by default; Mod settings, D'thorga Framework, under the aircraft settings).
  On, everyone aboard an aircraft whose oxygen is shot out while it is up high gets altitude hypoxia: dull, clumsy and with poorer sight for
  a few hours, faster gone on supplied oxygen, with no lasting harm.
- **A setting, The Dead Man's Switch - Expedition's air defence sees aircraft** (on by default; same place, shown only with that mod active).
  Off, aircraft fly over every defence untouched, as before, and there is no launch warning.

### Compatibility and limits

- The air-defence tie-in loads only with Vehicle Framework and The Dead Man's Switch - Expedition, through that mod's published interface
  for other mods, with no patch into its code; the launch warning patches Vehicle Framework's two launch methods. Aircraft that VTOL
  Vehicle or the fixed-wing framework fly off the map edge by themselves take off without the warning. Hits come only on the world map:
  that mod's anti-air on a map does not see Vehicle Framework aircraft. A raider's aircraft has no warning receiver or dispensers working
  (other factions' electrics do not run), so it never answers a shot.

### Save compatibility

- Safe to add to a running game. Nothing new is saved; that mod keeps its own state for each aircraft it tracks.

## [0.118.0] - 2026-11-17 - Draft

Seen-in-play notes, for testing with D'thorga Companion

### Added

- **A setting, Note features as they are seen working (for testing)**, off by default (the owner's request, 17 Nov 2026: tests the owner
  sees pass rarely reach the test list). With it on, the first time each feature is seen working in a session, one line goes to
  PhobosSnapshots/SeenInPlay.jsonl in the RimWorld user folder and one to the log. D'thorga Companion's Tests page will show the test rows
  these lines flag as seen working, for the owner to mark passed or failed. A line says only that the feature ran without an error; only
  the owner's word passes a row.
- The vehicle systems note: a weapon stopped by its mount or slowed by damage, a hurt gunner or hand-cranking; a vehicle stopped by
  damage and a thrown track; a crew bailing out and the crew alert; a turret blown off; a field re-fit; a winch, pump or instrument
  refused for want of power; the tanker pumping on its battery; a conduit refused under a vehicle; and the Systems tab's new cards.

### Compatibility and limits

- Off, it reads one setting and does nothing else. On, about a dozen short lines a session.

### Save compatibility

- Safe to add to a running game. Nothing is saved with a game.

## [0.117.2] - 2026-11-17 - Draft

Every vehicle's weapons checked: guns on their own mounts are swung by hand

### Fixed

- **A commander's or loader's machine gun on top of a turret is swung by hand, and needs no power** (the owner's audit of every
  vehicle's weapons, 17 Nov 2026). Every weapon riding on a turret used to take the turret's drive, so these guns slowed with a flat
  battery. Seven weapons in the owner's game: the M10's and the Desert Sabre M1A2's commander's M2HB, the Roaring Tiger M1A2's two top
  guns, the M48H's top gun, the T-54's DShK and the Marshal's mounted gun. A coaxial gun, and the Bradley's TOW launcher, still go with
  their turret and share its drive.
- **The M113's M2HB is swung by hand too**, as are the MaxxPro's upgrade guns; they were read as powered turrets.
- **Aircraft no longer have a turret drive.** Rocket pods and bombs hang fixed, and a helicopter's gun runs off the engines'
  generators; nothing on an aircraft is cranked by hand any more, and the load is gone from its Systems tab (the owner agreed:
  "nobody hand-cranks a Hind").

### Compatibility and limits

- How a weapon is mounted is read from its key, its turret's name and which crew member works it, from the weapons in the owner's game.
  A weapon on another author's vehicle whose names say nothing is judged by its crew, or reads as powered when it stands alone. No
  settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.117.1] - 2026-11-17 - Draft

Unmanned weapons no longer read as cranked by hand

### Fixed

- **A weapon nobody mans no longer says it is turned by hand with no power** (the owner's screenshot of a Bradley at a full battery,
  17 Nov 2026). The turret drive draws only while someone mans the gun, and not drawing was read as having no power, so every idle
  weapon showed as slowed on the Systems tab and in the inspect panel. Now a turret is cranked by hand only when its drive is cut to
  save the battery, switched off, or the battery is flat. In a fight nothing changes: a manned gun always had its power.
- **A coaxial gun or a launcher on a turret's side now says it turns with that turret**, instead of claiming a drive of its own. It
  shares the turret's power, as before.
- **Smoke launchers fixed to a turret are no longer slowed by the turret drive**, and read as unmanned when nobody is at them instead
  of ready.

### Compatibility and limits

- No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.117.0] - 2026-11-17 - Draft

The weapons, running gear, electrical loads and crew on the Systems tab

### Added

- **The Systems tab now shows the newer systems** (the owner's question, 17 Nov 2026: "Shouldn't much of the newer systems show in,
  well, Systems?"). Until now they showed only as lines in the inspect panel. Four new cards:
  - **Weapons**: each weapon with the part it stops with (rest the mouse on it to light it up on the vehicle), whether it is ready,
    unmanned or out of action and why, how fast it works and why it is slow, and how it is turned (powered drive, cranked by hand, or
    swung by hand).
  - **Running gear**: a tank's tracks with their health, a thrown one named with the fix, and why the vehicle cannot move.
  - **Electrical loads**: every load the vehicle has (lights, heaters, the turret drive, the winch, the tanker's pump, the Crawler's
    instruments), saying whether it is running, standing by, switched off, cut to save the battery or without power. Engineer mode adds
    each one's draw in amperes. Rest the mouse on one for what it does.
  - **Crew**: a red card when people are aboard a burning vehicle or a dead hull, as the alert says.
- The **Only what needs attention** tick box leaves only weapons that are out, slow or damaged, damaged tracks, loads that are cut or
  without power, and a crew in danger.

### Compatibility and limits

- Display only: the cards read what the vehicle's systems already decide and change nothing. No settings changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.116.1] - 2026-11-17 - Draft

No conduit over a parked vehicle's own wiring

### Fixed

- **An ordinary power conduit can no longer be built over the hidden conduits beneath a parked vehicle** (the owner's report and choice,
  17 Nov 2026). The game lets an ordinary conduit replace a hidden one, so a player's conduit could take the place of a vehicle's own
  wiring, while a hidden conduit was refused. Now every kind of conduit is refused there, saying the vehicle's own wiring is here; run the
  line to the vehicle's edge and it connects. Plumbing and chemfuel pipes already behaved. Conduits beneath our buildings follow the
  game's rule as before.

### Compatibility and limits

- A placement rule added to the game's power conduit, which the hidden and waterproof conduits and Vanilla Expanded Framework's inherit.
  No settings changed.

### Save compatibility

- Safe to add to a running game. An ordinary conduit already built under a vehicle stays yours.

## [0.116.0] - 2026-11-17 - Draft

The turret blown off, field-fitted tracks, an electric tanker pump and the Crawler's instruments on the battery (the owner's answers of
17 Nov 2026 to the knocked-out record's open rows)

### Added

- **A tank's turret can be blown off when its ammunition goes up** (T8). On tanks that keep their ammunition in a rack part
  (RimThunder's), a hit on a badly damaged rack sets it off one time in four, and a cook-off blast in the vehicle three times in ten; the
  turret flies off and the crew rarely survives. It follows the ammunition cook-off setting, so it is off wherever that is off. Every
  faction's tanks.
- **A thrown track or a wrecked wheel can be re-fitted in the field** (M3). The **Patch leaks** button is now **Field repairs**: a
  mechanic also re-fits a destroyed track or wheel with a component from the cargo, back to a quarter of its health (the owner's figure),
  enough to drive home slowly. It still needs replacing properly, and until then free repair cannot heal it further, so one component never
  stands in for a whole track. The **Field fixes** setting's description now mentions it; its default is unchanged.
- **The tanker's pump can be electric** (W3, with D'thorga Vehicles 0.57.0). It runs off the engine as before; the new **electric pump**
  upgrade lets it set up and pump with the engine off, drawing about 40 amps from the battery until the battery is flat, when it waits
  and says why. Set-up still needs someone aboard to start it.
- **The Seabed Crawler's laboratories, sonar and listening array run on the battery** (W2). Each draws while it works (the
  laboratory about 25 amps while someone researches, the sonar about 30 standing by, the listening array about 5) and stops, saying why,
  when the battery is flat. When the charging fails, the laboratories are switched off first, then the sonar, the listening array last
  (the owner's order). Other factions' boats are not affected.

### Compatibility and limits

- New loads on the Systems tab: **electric pump** (a tanker with the upgrade), **laboratory**, **active sonar** and **listening array**
  (the Crawler). Their draws are authored; no published figures were read.
- The turret blown off acts only on tanks with a part named as an ammunition rack (RimThunder's), on every faction's, and only while
  ammunition cook-off is on. Field re-fitting, the pump and the instruments act on your vehicles only.
- No setting was added or given a new default; the **Field fixes** setting's description now mentions tracks and wheels, and the button
  it governs is renamed **Field repairs**.
- Still waiting, at the owner's word: the gun stabiliser and sights losing power come with the aircraft air-defence batch; smoke in a
  burning cab comes with hotboxing's cab air.

### Save compatibility

- Safe to add to a running game. A track or wheel re-fitted in the field is saved as such until it is replaced; without this version
  it simply counts as an ordinary part again.

## [0.115.0] - 2026-11-17 - Draft

Knocked out, not destroyed: weapons, tracks and crews give out before a vehicle is a wreck (the owner's build of 17 Nov 2026,
docs/development/vehicle-knocked-out-systems.md, in six steps)

### Added

- **A weapon stops when its mount is shot to pieces, and works again once repaired** (step 1: T1, T9, T10). Every turret or gun with no
  rule of its author's is tied to its mount, and stops while the mount is at or under a tenth of its health (the owner's figure). The
  mount is the vehicle's own turret part where it has one, the Harrier's pylons, or a new part: a turret ring on a ground vehicle, weapon
  pylons on an aircraft, at the gunner's seat. The weapon's button says why it is out. It works on every faction's vehicles, so you can
  silence a raider's gun without destroying the vehicle, and theirs can silence yours. An author's own rule always stands; a gun mounted
  on another stops with it; fixed smoke launchers are left alone. Weapons an upgrade adds are tied too.
- **A destroyed track stops a tank** (step 2: M2). It used to drive on at about three quarters of its speed, because the parts that feed
  speed are averaged. Wheels still average, so a truck limps on three. Every faction's tracked vehicles.
- **A vehicle that cannot move says why** (step 2: M1): "Cannot move: left track destroyed." in its inspect pane and on its speed's
  explanation, and a message when one of yours is stopped by damage (it used to be undrafted without a word).
- **Crews get out of a burning vehicle or a dead hull** (step 3: C2). Raiders', allies' and other factions' crews climb out of a vehicle
  that is on fire, or that can neither move nor fire, and fight or flee on foot, leaving it for you to claim. Your own crews are never
  ordered out: a **Crew in danger** alert lists your vehicles in that state. A towed gun or emplacement that never moves is not counted
  as knocked out for standing still.
- **Damage and a hurt gunner slow a weapon before it stops** (step 4: T2, C4). As a weapon's mount takes damage it turns, aims and
  reloads slower, down to a little over half its speed at the point where it stops. A gunner with poor sight aims slower, and one with
  hurt hands turns and reloads slower, down to half; a healthy gunner gives the weapon its full speed and no more. The inspect pane says
  which weapons are slowed and why. Every faction's weapons. Weapons in other mods' own turret classes (the Harrier's, VTOL Vehicle's,
  the BMP-1's) keep their own turning speed.
- **A powered turret needs power, and without it is cranked by hand** (step 5: T3, T4). On your vehicles a powered weapon is a new
  electrical load, the **turret drive**, drawing about 40 amps while someone mans it and shed last when the charging fails, after the
  lights. With the load shed or the battery flat the crew cranks the turret round by hand: it turns at a fifth of its speed and lays its
  gun twice as slowly, but never stops (the owner's choice). Pintle and ring-mounted machine guns are swung by hand anyway and lose
  nothing. Other factions' turrets are not affected, as their batteries do not run down (the owner's choice). The inspect pane says
  "turned by hand, no power".
- **The recovery winch runs on the battery** (step 6: W1 and W4). It is a new electrical load, drawing about 150 amps while it pulls and
  never shed. It will not start on a flat battery, and a long pull that runs the battery flat stops it, each time saying why: run the
  engine while winching. This is the first user of a single rule for what a fitting needs to work (power, the engine, or a supply such as
  hydraulic fluid), which the field kitchen's power lead and the camp accessories will use.

### Compatibility and limits

- **Every faction:** a weapon stopping or slowing with damage, a thrown track, a hurt gunner, and crews leaving a dead hull. **Your
  vehicles only:** turret power and the winch's power, as other factions' batteries do not run down (the owner's choice).
- Weapons are tied through Vehicle Framework's own part requirement and never replace an author's own rule. Three hooks scale a weapon's
  turn, aim and reload without skipping Vehicle Framework's code; other mods' own turret classes (the Harrier's, VTOL Vehicle's, the
  BMP-1's) keep their own turning speed.
- A thrown track, the hand-swung machine guns and our turret part all go by part keys (Track; M2HB, M240, topMG and the like;
  MainTurret, PhobosPylons), a hint by name, as nothing else marks them. All figures are authored, except the owner's 10 % stop line;
  they live in one rules Def, PhobosKnockOutRules, which another mod may patch.
- New loads on the Systems tab: **turret drive** (armed vehicles) and **recovery winch** (with the winch fitted).
- No settings were added or changed.

### Save compatibility

- Safe to add to a running game. The new turret ring or weapon pylons are appended to existing vehicles, whole, as every appended part
  is. Nothing new is saved; without this version, weapons work as their authors made them.

## [0.114.5] - 2026-11-16 - Draft

Empty mounting points no longer keep a wrecked vehicle standing

### Fixed

- **A vehicle is destroyed when its own working parts are gone, not after every bracket of ours is smashed too.** Vehicle Framework
  destroys a vehicle when all its parts' health together falls under 1 %, and the parts our systems add joined that sum, making every
  vehicle with our systems tougher than its author made it (about 17 % on the Highwayman under Combat Extended). Empty mounting points
  for fittings (the tank cradle, lamp bracket, winch mount, ferry tank tie-downs and hook mount) no longer count. They can still be hit
  and broken. Parts that do a job (the battery, pumps, brakes, clutch and the rest) still count, as on a real vehicle.

### Compatibility and limits

- No settings were added or changed. A vehicle without our systems is judged exactly as Vehicle Framework judges it.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.114.4] - 2026-11-16 - Draft

The cargo hook's latch sound is the owner's own pick

### Changed

- **A new sound for a helicopter's cargo hook latching onto a sling load**: a heavy latch clack with a low thud, then a short jingle
  of chain. The owner picked it from a fresh set made on 16 November 2026 (take 94 of eight clean takes), replacing the provisional
  sound of 0.101.0. It plays at the same level and volume as before. Made locally with an AI sound model (Stable Audio 3) on the
  processor; its record sits beside the file.

### Compatibility and limits

- No settings were added or changed.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.114.3] - 2026-11-16 - Draft

An aircraft's range said in words, and a circle only where there is one to draw

### Fixed

- **An aircraft in flight now says how far it can still fly in its inspect pane** on the world map: "Fuel aboard to fly about 110 more tiles." The amber circle added in 0.114.1 did not appear for the owner (16 November 2026), for two reasons read from the owner's verbose log. A helicopter's circle is real but lies far out, about 30 degrees of arc round the planet for 110 tiles, so it is off-screen at an ordinary zoom: **zoom out to see it**. And a jet with fuel for more than half way round the planet (the Harrier: about 1,280 tiles) can reach anywhere, so there is no circle to draw; 0.114.1 drew a tiny one on the far side of the globe instead. Such an aircraft now says "enough to reach anywhere on the planet" and draws none.
- **Verbose logging no longer writes an aircraft's range four times a second** while it flies: once when it is first worked out, then only when it has moved by a twentieth. The line now gives the circle's size in degrees of arc and says whether one was drawn. A selected vehicle caravan says once what was drawn for it.

### Compatibility and limits

- No settings were added or changed.
- The owner's two verbose logs of 16 November 2026 were read in full: no error or warning in either came from our mods, and the false warnings just after loading (fixed in 0.114.1) are gone in the second.
- The range line on a ground caravan has still not been seen in game by the owner; verbose logging now says how many segments it drew.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.114.2] - 2026-11-16 - Draft

Verbose logging for the drive model

### Added

- **A new verbose log, Vehicle drive** (the owner's pick of the first gap to fill, 16 November 2026). Ticked, it says when what holds a vehicle back changes (its engine's power, the ground's grip, or nothing), when its speed cap moves by a tenth, and when the clutch starts or stops slipping, with the figures behind it: gear, engine speed and load, weight and anything towed, grip, rolling resistance, slope and the driven wheels' state. A steady drive writes nothing. **Hitch and trailers** also gives each towing forecast's verdict and figures.

### Compatibility and limits

- **One setting added** (Mod settings, D'thorga Framework, Verbose logging): **Verbose: D'thorga Framework: Vehicle drive**, off by default, like the other ticks.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.114.1] - 2026-11-16 - Draft

Health bars that read as health bars, a range circle round aircraft in flight, and a tidier start after loading

### Fixed

- **Every part on the vehicle Health tab has its full health bar again** (the owner's report, 16 November 2026: the bars "appear incorrect"). 0.114.0 showed a whole part as one small square, which read as a bar almost empty. A folded row of like parts now shows **one bar split into a segment for each part**, each filled to that part's health in its colour; rest on a segment to see that part. Long part names end in an ellipsis rather than being cut off.
- **An aircraft in flight now shows how far its fuel takes it**: an amber circle round it on the world map, from Vehicle Framework's own fuel and flight-speed figures, with our factors on fuel use (a slung load, lost navigation) included. The range line had only ever been worked out for vehicle caravans on the ground, so aircraft had none (the owner's report).
- **Just after loading a save, vehicles no longer pass for a moment through "too weak to start", "oil pressure gone" and "hydraulics too low"**, which could refuse a start or light a warning for that moment. Found in the owner's first verbose log. Each vehicle now starts from the stages its true readings give.

### Changed

- **Verbose logging** says why no range line or circle is drawn for a selected caravan or aircraft, gives an aircraft's figures behind its circle, and notes when the weather changes a vehicle's grip. Another faction's vehicles no longer log a change of detail at load that was only their first reading.

### Compatibility and limits

- No settings were added or changed.
- **None of the errors in the owner's log of 16 November 2026 came from our mods**: every error and warning was read in full, traces included. The 28 that name House D'thorga are Vehicle Framework's, naming the player's faction while it loads other factions' vehicles.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.114.0] - 2026-11-16 - Draft

A tidier vehicle Health tab, and verbose logging

### Added

- **Verbose logging** (owner's request, 16 November 2026). D'thorga Framework's settings gain a **Verbose logging** block at the foot: one tick for everything, and a tick for each of our logs, named as its lines are headed in the game's log. Ticked, a log writes detail lines for chasing a fault: every vehicle system stage as it changes, breakdowns and ammunition cook-off with their figures, why a vehicle will not move and when it may again, which loadout each vehicle design took at start-up, hitching and letting go, sling hook-ups and releases, and each repair and fitting job with what it used. Works without dev mode and takes effect at once.

### Changed

- **The vehicle Health tab folds like parts into one row** (owner's pick, 16 November 2026: the list looked busy, above all on a helicopter with thirty parts). Landing wheels, engine covers, panels and the like share a row with **a small square for each part, in its health colour**. Click the row to open it; rest on a square to see that part and light it on the picture and the map. A row with a hurt part, or a part with something to say (a fitting, a condition), starts open. **A sound part shows one square instead of a full green bar**, so bars appear only where something is wrong.
- **On the world map our Health tab is labelled Vehicle**, so it reads apart from the crew's own Health tab beside it. The owner's first choice, "Vehicle health", does not fit the game's tab buttons.
- **With the engine off, an aircraft's inspect line says "control boost ready"** in place of "control boost 100% (boosted)", which read oddly beside "hydraulic pressure 0%". Wording only.
- The Framework's settings page scrolls.

### Fixed

- **A part a fraction below full health was coloured as slightly worn but written "100%"** (found by the owner on the Harrier's engine and wing tanks). Health percentages now round down and say 100% only when the part is whole, on the Health tab, the damage picture and the diagnosis.
- **The damage picture no longer paints a slightly worn part solid yellow**: slight wear is a faint tint, and real damage keeps the strong one. On the Harrier a barely worn engine had tinted most of the jet.
- **Resting on a part outlines it once**, not as a grid of boxes, one for each cell it covers.
- **A stat is listed once** on the Health tab: an aircraft's Flight Speed came twice.
- **A wear line too long for its column ends in an ellipsis** and shows whole in its tooltip, where "Hot-section life used: No change lately" was cut to "No".

### Compatibility and limits

- **Settings added** (Mod settings, D'thorga Framework, at the foot of the page): **Verbose logging: everything**, off by default; and **Verbose: (log name)** for each of our logs, each off by default. Today those are D'thorga Framework, its Bills, Screens, Vehicle systems, Vehicle stages, Vehicle repairs and fittings, Hitch and trailers and Sling loads, and one for each part of D'thorga Patches that is loaded.
- Detail lines share the logger's safety limit: each mod writes at most 400 of them every ten minutes, and says how many it held back.
- Dev mode alone no longer turns detail lines on; nothing wrote any before this version.
- D'thorga Medical, Factory Additions, the radio framework and Water Tap do not use the shared logger yet, so they have no ticks.
- Parts fold by the words in their names that say where they sit (left, right, front, rear and so on); a translation supplies its own list.

### Save compatibility

- Safe to add to a running game. Nothing new is saved.

## [0.113.0] - 2026-11-16 - Draft

The driver, the weather, the river and the ammunition: four more cross-links from round three

### Added

- **The driver matters** (cross-links G1 with G2; owner, 13 Nov 2026: gently). A new driver system on every land vehicle, boat, electric vehicle and locomotive. The person at the wheel who is hurt, drugged, half-blind, one-handed, freezing or tired drives slower: at most a tenth slower while merely tired or a little off, a fifth when impaired, three tenths at the very worst, and never a crash. A worse driver is also harder on tyres and brakes, up to a tenth more wear. It reads the game's own consciousness, sight and manipulation, so every cause the game already knows counts, and a one-eyed driver still drives near full pace. The fittest person in a driving seat counts; trailers and empty or autonomous vehicles are never slowed. A message says when the driver is impaired or tired. Switch it off with the "driver" system in the settings' list of systems.
- **Rain, snow and ice take grip** (G5; owner: on, with a setting). In the open, rain leaves the driven wheels 85 % of their grip, falling snow 75 % (gentle snow a little more), ice under the wheels 60 %; the worst one counts. Grip only limits on hills, in mud and when towing, so a laden truck or a heavy tow can crawl or stall in a blizzard that would pull through in the dry. The tow forecast reads it too. Speed in bad weather is still the game's own.
- **Rivers and the air intake, and a snorkel** (G7; owner: fording with a snorkel fitting is in). A light vehicle (under 2,000 kg) with its engine running in a river's moving water can draw water into its engine: a failure every two hours on average while it stays there, taking 30 % of the engine's health, with a warning as it enters the water. Heavier vehicles ford the game's shallow rivers unaided. **New fitting: snorkel**, offered on light piston-engined vehicles after vehicle tuning research (30 steel, 1 component, 4,000 work, Construction 3), closes the intake to the water.
- **Ammunition aboard cooks off in a fire** (G13; owner: on by default, only where Combat Extended's ammunition is in use). A burning vehicle carrying ammunition that Combat Extended itself lets cook off goes off in blasts, about every half hour at a full fire: each uses a quarter of that ammunition and grows with the mass it uses, up to the size of a mortar shell. Works on any faction's burning vehicle. Without Combat Extended, or with its ammunition system off, nothing happens and the load line says why.

### Changed

- **New pictures for the snorkel, the recovery winch and the all-terrain tyres** in the fittings window, made on the owner's own graphics card and picked by the owner (16 November 2026). The winch and tyres replace the stand-ins drawn in code in 0.103.0; the work lamps keep theirs for now.

### Compatibility and limits

- **Settings added** (Mod settings, D'thorga Framework, the engines section): **Rain, snow and ice take grip**, on by default; **Ammunition aboard can cook off in a fire**, on by default. The driver rule has no setting of its own: it is the new "driver" system in the list of systems, on by default.
- The driver and fording rules run on your own vehicles. Other factions' vehicles run the lite tier, where no system stages run, so raiders are not slowed by their drivers; weather on grip applies to any vehicle whose drive is modelled. Aircraft keep no driver system: a pilot's state belongs with the avionics.
- Weather on grip is read on a map only. On the world map, a tile's winter already counts in its going.
- The AV-8B Harrier mod's jet has its own cook-off when badly damaged; ours reads only ammunition in a vehicle's cargo, so the two do not overlap.
- For modders: Input_Driver, Input_Fording and the intakeExposure parameter on the service system are new building blocks; the weather and cook-off figures are in the rules Def.

### Save compatibility

- Safe to add to a running game. The driver system starts on existing vehicles at the next look; nothing new is saved except its values.

## [0.112.1] - 2026-11-16 - Draft

The fuel range line on the world map is drawn at last

### Fixed

- **Selecting one of your vehicle caravans on the world map now draws the line showing how far its fuel takes it** (found by the owner, 16 November 2026). It had never appeared since it was added in 0.85.0: Vehicle Framework's caravans skip the step where the game asks a caravan's add-ons to draw over it, in its 1.6 build and its 1.7 build alike. The line is now drawn by its own piece that the game updates every frame, with no patch to Vehicle Framework.

### Compatibility and limits

- No settings were added or changed.

### Save compatibility

- Safe to add to a running game. Nothing is saved.

## [0.112.0] - 2026-11-16 - Draft

A crew stays at its station while there is work, under Vehicle Framework 1.7's five-hour rule

### Added

- **A crew on station stays aboard while the station is busy.** Vehicle Framework 1.7 sends everyone out of a vehicle that has stood still for five in-game hours, unless its turrets are aiming or firing. Our stations now count as busy in the same way: a submarine while it is under (nobody can get out anyway), a vehicle carrying patients while a doctor aboard can tend them, a sonar while something hostile is within its reach, and a listening array while it hears something. When all is quiet, the crew get out after five hours as Vehicle Framework intends. It works for any faction's vehicles, raiders' boats included.

### Changed

- **Part health is shown in the game's own health colours**: red below 40 %, orange below 70 %, yellow below full, and the game's green when whole, as on a colonist's Health tab and Vehicle Framework's own. Before this our vehicle tabs, the fleet board and the diagnosis used three colours of our own.

### Compatibility and limits

- No settings were added or changed.
- Uses Vehicle Framework 1.7's own way of resetting the count; no new patches.

### Save compatibility

- Safe to add to a running game. Nothing saved changes.

## [0.111.1] - 2026-11-16 - Draft

Built for Vehicle Framework's 1.7 release of 14 November 2026

### Fixed

- **The vehicle reach ring on the world map is the right size again with Vehicle Framework 1.7.** Its 1.7 release left the older way of asking what a tile costs to cross in place but stopped it passing the caravan's speed on, so every tile counted as almost free and the ring would have filled out to its limit. The ring now asks the new way.
- **Built against the Vehicle Framework the game actually loads.** The vehicle parts were still compiled against Vehicle Framework's old 1.6 files after its 1.7 files arrived. They now follow the game's own choice, and do the same for Vanilla Furniture Expanded - Factory and InterRim Ballistic Missile when those ship 1.7.

### Dependencies

- Vehicle Framework 1.7 (1.7.2534, 14 November 2026). The vehicle parts also read its new CoreLib file, which ships with it.

### Compatibility and limits

- No settings were added or changed.
- Read from the code, not yet seen in game: Vehicle Framework 1.7 now sends everyone out of a vehicle that has stood still for five in-game hours, and lets a caravan made only of vehicles that need no driver leave with no colonist. Neither is changed here; both are listed for the owner in docs/development/dependency-audit-2026-11-16.md.

### Save compatibility

- Safe to add to a running game. Nothing saved changes.

## [0.111.0] - 2026-11-13 - Draft

Working trailers: set up by a colonist, a hitch that respects set-up, and one tank pumping into another

### Added

- **A trailer is set up and packed up by a colonist** (the working trailers' shared base, the owner's first batch of 13 November 2026). A trailer has no crew or engine, so **Set up** on one asks a colonist with construction work to come, chock it, lower its legs and run its hoses out; the work is the trailer's own (D'thorga Vehicles' bowsers take 1,500 to set up and 1,000 to pack up) and trains construction. Until the colonist comes, the inspect pane says it is waiting and the button becomes **Cancel set-up** (or **Cancel pack-up**). Packing up holds the pump at once.
- **One tank pumps into another.** With one tank set up on **Unload** and another within reach of its hose set up on **Load**, both holding the same fluid, the loading tank pumps from the other at its own pump's rate, and the giving tank's inspect pane says where its load is going. The worse water of the two is kept. The Ullage tanker fills a bowser this way, and the reverse.
- **A trailer lays its own pipes beneath it.** A trailer standing unhitched lays the hidden pipes its load uses across its footprint, as our vehicles do with their engines off, so a pipe touching any side joins it (the owner's rule for anything that takes water or piping): Dubs Bad Hygiene's plumbing under a water bowser, and a chemfuel line under a fuel bowser with Vanilla Chemfuel Expanded or Rimefeller. Hitched, it takes them up.
- **A tank can be built into a vehicle** (a tank fitting with no upgrade node), **and limited to one fluid**, which it is then set to by itself, with no purge needed between loads of the same. For modders: a tank fitting's new onlyContents list.

### Fixed

- **The hitch no longer takes a vehicle that is set up for work**, nor one a colonist is on the way to set up: it says to pack it up first. Before this it never asked, and the recovery tow could drag a set-up tanker or generator set away with its hoses or cable out. **A towed vehicle cannot be set up** either, and a towing vehicle that finds what it tows set up (from an older save) stops and says so.

### Changed

- For modders: VehiclePipes' links now take a pipe host (VehiclePipes.IHost) instead of our vehicle systems' comp, so a trailer, which has none of our systems, can hold pipes too. Our own links (power conduits, Dubs Bad Hygiene's plumbing, Vanilla Expanded Framework's pipes, Rimefeller's pipeline) are changed with it.

### Compatibility and limits

- No settings were added or changed.
- The set-out pieces, power lead and dry-goods stores of the trailer design are not built: nothing in this batch uses them, and they come with the field kitchen.

### Save compatibility

- Safe to add to a running game. A vehicle already set up and hitched in a save stays as it is, but its tractor will not drive off until it is unhitched and packed up.

## [0.110.1] - 2026-11-13 - Draft

New pictures for six of the tanker's buttons, the owner's picks

### Changed

- **Six tanker buttons have new pictures**, picked by the owner on 13 November 2026 from a fresh set drawn on the local image model: Load, Hold, Compartment, Two compartments, Three compartments and Set up. Unload, Contents, Pack up and Bulk order keep theirs. The new pictures were cleaned of leftover white by the background AI before export. The player guide's picture of the working trucks' buttons is redrawn to match.

### Save compatibility

- Pictures only: safe with any save.

## [0.110.0] - 2026-11-13 - Draft

Avionics for aircraft: flight instruments, navigation, hydraulic flight controls and turbine time limits

### Added

- **Every aircraft has avionics** (the owner's step 4 of 13 November 2026). What an aircraft carries is its avionics fit, written on its loadout: flight instruments and basic navigation on every aircraft, more on the military ones. The instruments sit on the aircraft's own instrument panel where it has one, else in an avionics bay added behind the cockpit and marked on the Health tab's damage picture. They work while that part is sound and the battery has charge. What they draw now depends on the fit (about 4 A on most aircraft, about 46 A on the Harrier) in place of a flat 15 A; full navigation, radar and the other heavy sets are switched off before the instruments when the battery is on its own.
- **No blind take-offs.** An aircraft whose flight instruments are broken or without power may not take off at night or in fog, and the launch button says why. A new setting, **Blind take-offs: warn only**, lets it take off with a warning instead.
- **Navigation keeps a flight on track.** With navigation broken or without power, or with only basic navigation at night or in fog, a flight on the world map wanders: about 15 percent slower and 15 percent thirstier. A full navigation set flies straight in anything.
- **Hydraulic flight controls.** On the aircraft with servos (the Mosquito, Louie, Cherokee, Smuggler and Warbird) and the Harrier, the flight controls work through hydraulics: shot lines leak, and with the fluid low or the pump damaged the controls are heavy, which halves flight control, so the aircraft flies slower or, if its controls are damaged too, will not take off.
- **Turbine time limits.** A gas turbine held at a rating above maximum continuous for longer than its time limit (take-off power for a few minutes, a wet hover for seconds) wears its hot section twice as fast, with a message.

### Compatibility and limits

- Off a map there is no weather, so only night counts as poor visibility on the world map.
- The fits of the Harrier, Hind and Cherokee follow secondary descriptions of the real aircraft; the rest, and every figure, are our choices. Autopilot, radar, sights, warning receivers, countermeasures and oxygen draw their power now and get their effects in later batches.
- The Hind, the Mongoose and the thrust pods have no hydraulic part, so their controls are not hydraulic yet.

### Save compatibility

- Safe to add to a running game. Saved aircraft without an instrument panel gain the avionics bay at load, as other added parts do.

## [0.109.0] - 2026-11-13 - Draft

EMP reaches vehicles; the tanker fills generators and joins Rimefeller's pipeline; a dose before a protection line

### Added

- **EMP now affects vehicles** (owner's choices of 13 November 2026). Vehicle Framework has its own EMP model, but it acts only on parts their authors rated, and no vehicle mod in the owner's list rates any, so EMP did nothing to any vehicle. The electrical parts our systems bind (battery, alternator, starter, an electric vehicle's traction battery and motor) are now rated by how well the vehicle is hardened: civilian vehicles take the full effect, armed vehicles count as military and are hardened, and steam engines are never stalled. An EMP hit can stall the vehicle for a moment and costs those parts a little health, and the battery loses about 40 percent of its charge (16 percent on a military vehicle). RimThunder's authors switched stalling off for their whole range, so its vehicles are never stalled but still take the military effect. A rating a vehicle's own author gave a part always stays, and a choice made in Vehicle Framework's own settings still wins. Raiders' vehicles are affected the same way.
- **The tanker fills generators.** Pumping chemfuel out now fills the player's generators and other buildings that burn it within reach of the hose, up to the level set on each, before it sets anything down on the ground. A building that takes only a full load at once is left to its colonists.
- **With Rimefeller, the tanker joins its pipeline.** A parked tanker set to carry crude oil or chemfuel lays Rimefeller's hidden oil pipeline beneath its whole footprint, as it lays plumbing and other pipes, so a pipeline touching any side joins it; it then pumps crude or chemfuel to and from Rimefeller's storage tanks. The pieces are taken up when it drives off or stops carrying oil.
- **A protection line can ask for a dose before going in.** A content mod's line can name a condition its colonists should be under first; a colonist going in without it takes a dose of any drug that gives it, if one is in their pockets or in reach outside the area, saying so as they go. None in reach stops nobody. D'thorga Medical's radiation line uses it for potassium iodide.

### Compatibility and limits

- One unit of crude in the tanker counts as one unit in Rimefeller's tanks; Rimefeller's code gives no rate between its oil barrels and its stored crude, so this is our choice. Chemfuel is one to one, as Rimefeller's own pipes refuel buildings.
- The EMP figures are Vehicle Framework's own (a 15 percent chance per part per hit for a civilian vehicle, 12.5 percent for a military one); which rating each class gets, and the battery's loss, are our choices.

### Save compatibility

- Safe to add to a running game. The pipeline pieces are laid only while a tanker is parked and are saved with it like its other pipes.

## [0.108.4] - 2026-11-13 - Draft

Vehicles at Work and the depot bay obey our refusals to move

### Fixed

- **Colonists using Vehicles at Work no longer drive a vehicle our systems say will not move** (found reading its code on 13 November 2026, not seen in play; fixed at the owner's word). Vehicles at Work starts its trips itself rather than through the player's orders, so it never heard a vehicle refuse to move: worn-out brakes, a job holding it set up, a boat resting on the bottom. It now leaves such a vehicle out of its trips, and a trip called off on the way says the real reason instead of blaming damage. Refusals to start the engine (a flat battery, a cold boiler) already held.
- **Go to bay refuses for the same reasons.** The depot bay's order checked only a set-up job, so a vehicle with worn-out brakes could be sent home. It now gives every refusal of ours.

### Compatibility and limits

- The Vehicles at Work part switches on only while that mod is active, finds its helpers by name, and stands down by itself if they are renamed.

## [0.108.3] - 2026-11-13 - Draft

Our plumbing joins up in the plumbing overlay

### Fixed

- **The plumbing beneath parked vehicles and our buildings now shows as a joined run in the plumbing overlay** (the owner's report of 13 November 2026 on 0.108.2: it showed as loose dashes, while player-built plumbing showed a joined grid). Dubs Bad Hygiene joins a pipe to its neighbours only where its own plumbing grid says plumbing lies, and it rebuilds that grid once a frame; a whole footprint of our pipes laid at once could be drawn before the grid knew about them, and nothing drew them again. After laying, swapping or taking up pieces, Dubs' grid is now rebuilt at once through its own call, and the cells and those around them are redrawn, so neighbouring runs join to ours too. Chemfuel pipes and power conduits already joined up and are unchanged.

## [0.108.2] - 2026-11-13 - Draft

The chemfuel line's hidden pipe beneath vehicles

### Fixed

- **Chemfuel pipes beneath parked vehicles are hidden too** (the owner's test of 13 November 2026 on 0.108.1). A hidden pipe was recognised only by a transparent colour, which Vanilla Chemfuel Expanded's hidden chemfuel pipe does not use, so the visible pipe was laid instead. A pipe built the way the game's hidden conduit and Dubs' hidden plumbing are, which nothing can target or damage, now counts as hidden too, for any mod's pipe network. Visible pieces we laid are swapped for the hidden pipe at the next look; your own pipes are never touched.

## [0.108.1] - 2026-11-13 - Draft

Pipes and conduits beneath our things are hidden again, and vehicle sounds sit in the game's mix

### Fixed

- **Pipes and conduits beneath our things are hidden again** (owner, 13 November 2026, after testing 0.108.0: "all the pipes are visible now! You need to use the Hidden versions of them, mate"). Our buildings and vehicles lay Dubs Bad Hygiene's hidden plumbing, the game's hidden power conduit and a Vanilla Expanded Framework line's transparent pipe; the connections show in the plumbing and power overlays. When they are laid, when they go and which stay are unchanged.
- **A pipe of ours taken apart gives nothing back.** A vehicle lays its pipes again every time it stops, so pipe that refunded half its steel when deconstructed could be farmed stop after stop. Your own pipes and conduits refund as before.
- **The vehicle systems' sounds were too quiet** (owner, 13 November 2026, on reference speakers against the rest of the game). Failed starts and knocking engines are 4 dB louder, and every vehicle systems sound now carries as far as the game's own sounds, so it is heard at an ordinary zoom instead of only close up (small ones, such as the warning chime and the fuel nozzle, a little less far).

### Changed

- **D'thorga sounds volume goes up to 200%** (was 150%), under Options, Mod settings, D'thorga Framework; its default stays 100%.
- For modders: the sound export check refuses a vehicle engine loop levelled at or below the game's chemfuel generator, one that fades out short of the game's own reach, and a SoundDef whose volume differs from the one its sound was levelled through.

### Save compatibility

- Safe on a running colony. The visible pipes and conduits 0.107.0 and 0.108.0 laid become hidden ones on the same cells at the next look: a building when the game loads, a vehicle when it stops, starts or is next looked at, the generator set at its next power update. Only pieces we laid are changed; your own pipes and conduits, visible or hidden, are never touched. Nothing new is saved.

### Compatibility and limits

- The game's hidden conduit is used where it exists; if a mod removes it, the ordinary conduit is laid instead. A Vanilla Expanded Framework line with no transparent pipe gets its first pipe, as before.
- A pipe of ours deconstructed refunds nothing whichever mods are installed (a Harmony prefix that only changes the leavings of pieces we laid, never skipping the game's method).

## [0.108.0] - 2026-11-13 - Draft

Pipes and conduits beneath every parked vehicle with its engine off, and the hidden pipes of older saves found and made visible

### Fixed

- **Hidden pipes laid by older versions are now found and made visible** (the owner's save of 13 November 2026: the Big Rig and the six conveyor ovens still stood on the old hidden plumbing after 0.107.0). In 0.107.0, a save from before it lost track of the pipes beneath our things while loading, so nothing could swap them and they would have stayed behind when a vehicle drove off. Now, once per building or vehicle, the old hidden pipe standing exactly on its own footprint is taken back as its own and replaced by visible pipe on the same cells.

### Changed

- **Every vehicle of ours shows its pipes and conduits whenever it is parked with its engine off** (owner, 13 November 2026: "so players are not confused"), whether or not a run touches it: plumbing if it takes water, the game's own power conduit if it has a battery, and the pipe of each Vanilla Expanded Framework line it uses (a tanker's contents, the drill rig's outlet, a chemfuel line for its fuel). They go the moment its engine starts or it moves, and come back when it stops with its engine off: laid once per stop, nothing each tick (owner: "performant that way"). Nothing is laid on water.
- A vehicle set up for work keeps the pipes its work runs through while its engine turns it (a tanker's pump, a drill rig's outlet).
- **A parked vehicle charges from a grid its conduits touch**: the conduits beneath it join any conduit run touching its side, and its battery charges from that grid as it already did from a powered building beside it (counted once).
- **The generator set** keeps its own conduits while it is set up through them, running or not, and goes by the same rule as any vehicle once packed up.
- A fuel line fills a tank only where a run of the line's own reaches the vehicle, not from the pipe it lays beneath itself.
- For modders: UnderlayRule (game-free, with tests) decides when pieces lie beneath a vehicle; PipeUnderlay.AdoptOnce; VehiclePipes links gain AfterLoad.

### Save compatibility

- Safe on a running colony. Old hidden pipes exactly beneath our buildings and vehicles are taken back once, after the first load with this version, and made visible; a player who had built hidden pipe on those very cells keeps it as visible pipe. A pipe or conduit you deconstruct still stays removed until the thing is placed afresh.

## [0.107.0] - 2026-11-13 - Draft

Pipes you can see beneath our things, and a generator set that can join the grid through conduits beneath it

### Added

- **The generator set can join the grid through power conduits beneath it** (owner, 13 November 2026). Set up now asks how: run the cable out to a cell you choose, as before, or join through conduits beneath it. The second lays the game's own power conduit under the truck, with its junction box beneath it, so any conduit touching the truck on any side is on its power. The conduits are taken up when it packs up.

- **A parked vehicle fills its tank from a fuel line touching it** (owner, 13 November 2026), with Vanilla Chemfuel Expanded: park a fuelled truck against a chemfuel pipe and it lays that line's pipe beneath it and fills from the line's tanks, 30 chemfuel an hour (authored, as the depot bay's pump), with its engine off and not set up for work. The inspect pane says what the line is doing; a message says when the tank is full. A line that refuels the vehicle's own fuel is found by what it carries, so another mod's fuel line works the same way. Only your own vehicles.
- **The depot bay already fills its tank from a chemfuel pipe touching it** with Vanilla Chemfuel Expanded: Vanilla Expanded Framework links every building with a chemfuel tank to a chemfuel line by itself, the bay included, so nothing of ours was needed. Run a chemfuel pipe to the bay and haulers no longer need to fill it.

### Changed

- **Pipes laid beneath our things are now the ordinary, visible pipe** (owner, 13 November 2026: as the game and other mods show a run), not the hidden pipe that shows only in the plumbing overlay. This covers Dubs Bad Hygiene's plumbing under the conveyor oven, the safety shower and eyewash, the electrolyser and parked vehicles that take water, and the pipe of each Vanilla Expanded Framework net under a parked tanker or drill rig.
- A laid pipe that the player removes, or that is destroyed, is not laid again while the thing stays where it is; it is laid again when the thing is placed afresh. Building your own pipe there works as usual.
- For modders: the core's PipeUnderlay now keeps where each piece was laid and swaps pieces of an older kind for the current one (Renew).

### Save compatibility

- Safe to add mid-game. Hidden plumbing and hidden pipes our things laid in an older save are swapped for visible ones on the same cells at the next look: a building when the save loads, a parked vehicle within a few seconds. Pipes the player laid are never touched.

## [0.106.1] - 2026-11-13 - Draft

Setting a vehicle up needs someone aboard and its engine running; a set-up whose engine stops stays stopped until restarted

### Fixed

- **A generator set could be set up and feed the grid with nobody aboard and its engine never started** (the owner's report of 13 November 2026). Setting up any of our working vehicles now needs **someone aboard and the engine running**: the generator set, the drill rig, the survey truck, the tanker's pump, and the tipper's tip and grab. Until then the button is greyed out and says which is missing.
- **Once set up and running, the crew may get out**: the work goes on by itself until it runs dry, the engine is switched off, or it is packed up (owner, 13 November 2026). The generator set feeds the grid only while its engine runs.
- **When the engine stops under the work** (it runs dry, or someone switches it off), the work stops, a message says so once, and it stays stopped even after refuelling **until someone aboard starts the engine again**. Packing up clears it. The generator set's battery buffer still holds the grid up meanwhile, as it does when the engine cannot run. A drill rig or survey truck working on mains power is not stopped by switching its engine off.

### Save compatibility

- A vehicle already set up in a save keeps working as it was, even with nobody aboard, until it runs dry or its engine is switched off; nothing is packed up by force. Safe to add mid-game.

## [0.106.0] - 2026-11-13 - Draft

Cross-links, round three, the owner's first batch: a dry tank hurts the fuel pump, a low-air warning, fire reaches the tyres and the battery, driving in the dark without lights is slower, and aircraft power: a generator that follows the engine, a felt engine-out, loads switched off to save a failing battery, and one flight-controls rule for every aircraft

### Added

- **Running the tank dry hurts the fuel pump** (cross-links round two, T6; owner's first batch, 13 November 2026). A vehicle that runs out of fuel with its engine running loses 5 % of its fuel pump's health (authored), and a message says so. A tank drained on purpose while parked costs nothing.
- **A low-air warning before air brakes lock** (round three, G18). A heavy truck's air pressure between 55 % and 70 % now shows "low air" and sends a message, before the brakes lock on below 55 %. Real air-braked trucks warn the driver before tank pressure falls below about half; ours sits just above our own lock-on point (authored).
- **Fire reaches the tyres and the battery** (round three, G15, extending crosslink 4). A burning vehicle now also burns its tyres (40 % of their health an hour at full fire) and its battery (30 % an hour), beside the radiator it already cooked (authored).
- **Driving in the dark without headlights is slower** (round three, G9; owner, 13 November 2026: mildly). A land vehicle driving with its headlights off over ground the game counts as dark goes at 85 % of its speed, and its warning lamp says "no lights"; lamps, lit roads and daylight cost nothing. Other factions' vehicles light up while they drive at night, so they are never slowed by it. Boats and aircraft are left out.
- For modders: Effect_DamagePart takes a one-off share; When_RanDry and Input_DarkDriving are new building blocks.
- **An aircraft's generator follows its engine** (avionics A5). A turbine's generator now gives about half its output at ground idle and all of it from cruise (authored), shared among the engines still working; before, it gave full output even at idle. Piston engines' alternators are unchanged.
- **An engine out is felt** (avionics A9). With an engine out, an aircraft flies at 0.8 of its speed (authored) and a message says so; its generator's share goes with it.
- **Loads are switched off to save a failing battery** (avionics A6 and round three G16, one rule for every vehicle). When the charging fails (the alternator or generator wrecked, or a broken drive belt) or cannot keep up while the battery runs low, switched loads go off in order with the engine running: air conditioning first, then climate control, the cab heater, the night heater, work lamps, and the lights last. Instruments and avionics are never switched off. A message says which; the Dashboard shows "saving the battery"; the inspect line names them and, while the battery runs down, says about how long it has left. They come back by themselves when the charging recovers; your switches are left as you set them. Nothing is switched off with the engine stopped, so lights left on still run the battery down.
- **One flight-controls rule for every aircraft** (avionics A8). Vehicle Framework works out a flight control figure from the parts that carry it but never uses it. Now, on every aircraft our systems run, below 35 % the aircraft cannot take off (the launch button says why), and below 70 % it flies at 0.9 of its speed (0.8 below 35 %; authored). Aircraft with no such parts read 100 % and are unaffected.
- For modders: Input_GeneratorDrive, Input_LoadShedding, Input_VehicleStat and Effect_RefuseLaunch; a load's shedOrder (0, the default, is essential); ElectricsRule (game-free, with tests).

### Balance

- **Our own vehicles' upgrades now cost what our tunes do** (owner, 13 November 2026). Their work and their steel, components and other bulk materials follow the rule that prices fittings and tunes, raised to the same scale and then by the vehicle's weight and the two presets, Time to fit and tune and Materials to fit and tune, so one setting adjusts both. The Busbar's uprated alternator goes from about 1 hour and 50 steel, 2 components to about 6 hours and 137 steel, 6 components; a Datum's powered array to about 12 hours. Parts counted in ones are never multiplied. Other authors' upgrade trees are unchanged.
- Taking one of these upgrades off refunds a share of what was paid for it, not of today's price; one bought before this version refunds from its old price.

### Changed

- The settings Time to fit and tune, Materials to fit and tune and Scale by weight now say they cover upgrades to our own vehicles too. Their defaults are unchanged.
- For modders: PhobosUpgradeCostsLikeTunes on an upgrade tree prices its nodes like fittings and tunes; FitCostRule.NodeFactor and FitCostRule.IsBulk (game-free, with tests); the dev action Vehicle systems: list upgrade prices.

### Fixed

- **The Harrier's flight-control rule no longer reaches other aircraft.** D'thorga Patches' rule refused take-off to any vehicle with a flight-control part while the Harrier mod was active, so it could ground the Frog, Toad, Smuggler, Warbird, Cherokee and Goliath. The Framework's one rule above replaces it and applies only to aircraft our systems run.

## [0.105.2] - 2026-11-13 - Draft

Fixes from the owner's test of 13 November 2026: new tyres renew the tread, and work lamps start switched off

### Fixed

- **New tyres now renew the tread** (the owner's test of 13 November 2026: a vehicle given all-terrain tyres kept its old tread wear). Fitting all-terrain or road tyres to a wheel takes away that wheel's share of the wear: two wheels of four halve it, and the whole set clears it. The vehicle keeps one wear figure for all its wheels, so this assumes the wear was even when the first wheel was done (a simplification). A vehicle given new tyres on some wheels before this version keeps its wear until the rest are fitted or it has a tyre service.

### Changed

- **Work lamps start switched off once fitted** (owner, 13 November 2026), so the player switches them on where the work is, and the work lights family no longer switches them on. Lamps already switched on keep their setting.
- For modders: a fitting Def's renews list names the wear quantities it renews on the parts it goes on, and FittingRule.WearAfterRenewing (game-free, with tests) takes each part's share.

### Compatibility and limits

- **Tested in game by the owner, 13 November 2026, on 0.105.1:** headlights light the ground (part of check 69); work lamps work (check 66), apart from starting switched on; families and tunes ordered several at once queue as they should (check 64).

## [0.105.1] - 2026-11-13 - Draft

Clean backgrounds: no white left inside the cargo hook, the sling set and other pictures

### Fixed

- White that showed where background should be is gone from 14 pictures: the cargo hook's opening, the sling set's triangle between its strops, the gaps in the gear and gearing tune pictures, the deep-cycle battery's handle, the salvaged grade's bolt holes, the vehicle parts category's gear, the block heater, and the Release, Stay down and Tip buttons. An AI that tells background from white paint found them; every change was checked by eye, and a gauge face it got wrong was left as it was.

### Save compatibility

- Safe to add to a running game: only pictures change.

### Compatibility and limits

- Each picture was checked by eye on dark ground before and after, and the owner approved the set (13 Nov 2026).

## [0.105.0] - 2026-11-12 - Draft

A vehicle's picture can follow what is fitted to it, not only its upgrades

### Added

- A picture over a vehicle can now be shown by a fitting, such as the recovery winch or the auxiliary fuel tank, as well as by an upgrade. It appears when the fitting is fitted and goes when it is taken off, checked every few seconds. D'thorga Vehicles 0.49.0 uses it for the winch on the front bumper and the long-range tank between the wheels. Modders name a fitting instead of an upgrade in a look slot of the node looks comp.

### Save compatibility

- Safe to add to a running game; nothing new is saved.

### Compatibility and limits

- A fitting's picture shows while the fitting is fitted, even if its mount is destroyed, as a destroyed part's own picture would. The check costs one comparison on each vehicle's rare tick, and only on a vehicle with such a picture.

## [0.104.0] - 2026-11-12 - Draft

Headlights that light the ground; a tow you can read, a forecast before one, and trailers that go on journeys

### Added

- **Headlights light the ground** (owner, 12 Nov 2026: make the headlights button properly work). At night, a vehicle with its headlights switched on lights the ground ahead of it with the game's own light, so the darkness penalties to work and shooting lift there. Every land vehicle and boat our vehicle systems run has them, ours and other mods' alike. Diesel and petrol vehicles shine a warm white, electric ones a cool white. The pool of light stands 5 cells past the nose with a 6-cell radius (authored; a real beam is a cone, the game's light a round pool).
- **Another faction's vehicles show their lights only while they drive** at night: a raid driving in after dark lights itself up, and the vehicles parked at a base stay dark.
- **Headlights work with the engine off** (owner, 12 Nov 2026: a rule). Switched on at night they burn whether or not the engine runs, and with the engine off they run the battery down: left on all night they can flatten it.
- **A warning before a battery is too weak to start** (owner's request): when a vehicle's starting power falls below twice the no-start line, a message in the top left says the battery may soon be too weak, and to start the engine or switch off lights and heaters. Starting power falls with the cold, so in a hard frost this comes at about a third of the charge and in mild weather lower. The 30% battery message stays.
- **The battery in words on a vehicle's inspect panel**, in every display mode: which switched loads are running it down, or that the alternator or nearby power is charging it. Operator and Engineer add the current in amperes.
- **A new setting: Headlights light the ground** (vehicle systems settings, with the other running costs), on by default. Off, headlights draw on the battery as before and give no light.
- **What a towing vehicle is towing, and what holds it back** (hitch slice 3, docs/development/vehicle-hitch-design.md): its inspect panel, the Dashboard and the Systems tab say what it tows and how heavy it is, and, while it is held back, whether the engine's power holds it to a gear, its wheels cannot grip, or it can only crawl. Operator mode adds the share of its speed it keeps, Engineer the whole train's weight.
- **"Can this pull that?"**: while choosing what to hitch, a label beside the mouse says what the tow would be like on the ground the vehicle stands on (full speed, slowed by the engine's power or the wheels' grip, a crawl, or too heavy for a recovery tow), or why it cannot be hitched; the order's message says it again. It is the drivetrain model's own answer for the vehicle's design speed on level ground, so hills and softer going on the way can make it worse: a forecast.
- **Trailers go on journeys**: a vehicle that leaves the map towing a trailer or a recovered vehicle (in a caravan, into a garage, on any journey) takes it along, with its cargo and anyone in it. The trailer's weight stays on the vehicle's engine on the world map, so the caravan's speed and fuel feel it, and the world map's line for the caravan and our vehicle lists name what it tows. When the vehicle reaches a map again, the trailer is set down behind it, still hitched; where there is no room straight behind (at the map's edge, as caravans arrive), it is set down as near as it fits and swings into line as the vehicle drives off.
- A vehicle that tows or is towed cannot be lifted on a helicopter's sling; the Lift button says to unhitch first.
- For modders: TowRule (game-free, with tests) and Powertrain.ForecastTow give the forecast; CompPhobosHitch.Outlook keeps it a second for the mouse label; CompPhobosHitch.TowedAlong names a vehicle held off the map behind another.
- For modders: any electrical load in a loadout can cast light with a beam element (radius, cells ahead, colour, brightness), and VehicleLight is the one class that places a vehicle's light; HeadlightRule is game-free, with tests.

- **Electric vehicles have a night heater of their own** (owner, 12 November 2026). The same switch and the same Night heater at camp setting as other vehicles: at a caravan's night camp it keeps the cab and the drive battery warm, so the battery gives its full power and takes charge well in the morning. It draws 2% of the drive battery's charge an hour, about a fifth of the range over a ten-hour night (authored). The cold-weather family switches it on too.
- **The generator set is a hybrid** (owner, 12 November 2026). With its battery buffer fitted, the new **Battery drive** switch moves it with the engine off: at about a third of its speed, quietly, burning no fuel, for about 300 cells on a full buffer (authored). Out of fuel, it creeps on the battery by itself, so it can limp to a tanker. When the battery is flat it says so, and stops if the tank is empty. The running engine fills the battery again.
- For modders: IVehicleBatteryDrive, for any comp that can move its vehicle on a battery; BatteryDriveRule (game-free, with tests); and the rules figures batteryDriveSpeedFactor, batteryDriveWattDaysPerCell and batteryDriveChargeWatts.
- **For testing (dev mode only):** "Vehicle systems: fit now (no materials or work)" fits a chosen family, fitting or tune on the selected vehicles at once, through the same order a mechanic's job finishes; "Vehicle systems: finish waiting fitting work now" completes whatever fitting work they wait on. Nothing changes outside dev mode.

### Changed

- The README's gotchas and the player guide now say how to make vehicle parts without a wait: bills run from the top, parts need a stockpile that takes the Vehicle parts category, and materials are best kept beside the bench. Documentation only; nothing changes in play.
- **The headlights switch is off by default now.** With the new rule, lights left on by default would flatten every parked vehicle's battery each night. A vehicle whose headlights switch was never pressed has them off; switch them on before driving at night. A switch already pressed keeps its choice.
- Aircraft navigation lights still burn only while the engines run.
- The work lamps use the same light as the headlights now. Nothing changes in play.

### Fixed

- **The fittings window's details strip no longer cuts long text off** (the owner's report of 12 November 2026). What it shows now stays there after the mouse moves away, until the mouse rests on another tune, fitting, family or grade, so you can move down to it and scroll it with the mouse wheel. The strip is a little taller too.
- A family that suits one part now reads "fits it on 1 part", not "1 parts".

### Compatibility and limits

- The battery drive needs three small patches to Vehicle Framework's fuel component (whether it burns fuel, and whether a dry vehicle may be drafted or moved), each acting only for a vehicle whose battery drive is running or can run. The distance it spends is counted in straight lines between checks a few seconds apart, so a winding creep is counted a little short.
- A beam is moved only when the vehicle reaches another cell or turns, and looked at no more than three times a second; a parked or dark vehicle costs next to nothing. Nothing is saved, so the setting and the mod can be turned off at any time.
- The headlights do not go out when the front of the vehicle is shot up: no part carries them yet.
- **Loading while hitched works as it always did** through Vehicle Framework's own cargo window: haulers walk to the trailer wherever it stands, and its new weight is counted the next time the vehicle moves.
- Whether people riding in a recovered vehicle are counted while the caravan travels (the colonist bar) is not checked, as for a slung load. A vehicle destroyed while away with something in tow loses it with it.

## [0.103.0] - 2026-11-12 - Draft

Upgrade families: a whole family of fittings in one order, the cold-weather pack, all-terrain tyres, work lights, long range and recovery

### Added

- **Families of fittings** (owner, 12 Nov 2026: a family can be ordered whole or part by part; docs/development/vehicle-upgrades-round-two.md). The fittings window has a new **Families** section above the parts. Each family's **Fit all** button orders every fitting of the family on every part of this vehicle it suits, as ordinary jobs for a mechanic, and the parts below still take each piece on its own. Resting the mouse on it lists the work, the materials and the hours; a family already on every part it suits is lit green, and one that cannot be ordered says why. Which vehicles a family suits follows from its fittings, never from a list of vehicles, and it sits beside another author's upgrade tree, never inside it.
- **The cold-weather pack**: a block heater in every engine and a deep-cycle battery, with the night heater switched on.
- **All-terrain tyres**, a new fitting for every wheeled vehicle and a family that fits them on every wheel at once: up to 35% more grip on the softest ground, fading to nothing on a firm road, so a truck bogs and spins in mud far less. They cost 5% of the speed everywhere and wear 15% faster.
- **Work lights**: a lamp bracket on every land vehicle takes the new **work lamps** fitting, and a family fits them and switches them on. While the vehicle stands still at night the lamps light the ground round it with the game's own light, about 8 cells across, so anyone working there does so at the pace of daylight, and a drill rig counts them as its work lights. They draw on the battery when the engine is off, 10 A on a light vehicle and 5 A on a heavy one.
- Pictures of their own for the all-terrain tyres, the work lamps and the cold-weather pack, drawn in code (assets/phobos-vehicles/draw_family_icons.py).
- For modders: PhobosVehicleFamilyDef (a family names fittings and the switches it turns on), the When_Granted condition, TreadRules.SoftGroundFactor (game-free, with tests) and a softGroundGrip parameter on the running gear.
- **Long range** (part 2; owner, 12 Nov 2026: aircraft too, as ferry tanks). Every fuelled land vehicle and boat has a new **auxiliary tank cradle** for the **auxiliary fuel tank**: half as much fuel again, for 15% of its cargo space. Every fuelled aircraft, helicopters and jets alike, has **ferry tank tie-downs** for the **ferry tank**: three quarters as much fuel again, for 30% of its cargo space. The **long range** family fits whichever suits the vehicle. The bigger tank is filled by the ordinary refuelling, the depot bay and the tanker, and the range on the world map grows with the fuel aboard.
- Taking an extra tank off drains whatever fuel it held above what the vehicle's own tank takes into containers beside the vehicle, with a message. A tank destroyed with its cradle loses that fuel, and a message says how much.
- Pictures of their own for the auxiliary fuel tank and the ferry tank, drawn in code; the long range family uses the auxiliary tank's.
- The fittings window says what a tank does to the vehicle's fuel tank, in the same line as every other figure.
- The self-test fits an extra tank to its test vehicle, checks the capacity rises by the tank's factor and goes back when it comes off.
- **Recovery** (part 3; owner, 12 Nov 2026: built as one piece with the hitch's recovery tow). Every land vehicle has a new **winch mount** for the **recovery winch**, and the recovery family fits it. With someone aboard, **Winch a vehicle** drags a stuck, broken or empty vehicle within 12 cells towards this one, a cell at a time, and stops beside it. The winch pulls up to 5,443 kg (12,000 lb, a common rating for a vehicle recovery winch), but never more than the winching vehicle holds on its brakes; a vehicle that rolls takes its ground's rolling resistance, one whose wheels are wrecked is dragged, and soft ground adds suction. A pull too heavy is refused with both figures, and a winch that stalls or is blocked stops and says why. **Stop winching** ends it at any time.
- **The recovery tow**: with the winch fitted, **Hitch a trailer or vehicle** also takes an ordinary land vehicle, which follows on a tow bar exactly as a trailer does, and its weight and everything in it reaches the engine. Whoever is aboard it stays aboard and cannot drive it off; the towed vehicle has its own **Unhitch** button. Refused, with the reason: aircraft and boats, a vehicle ready to drive (undraft it), one towing or winching something itself, one more than 1.5 times the tractor's weight, and another faction's until it is claimed.
- Pictures of their own for the recovery winch and the Winch and Stop winching buttons, drawn in code.
- For modders: RecoveryRule (game-free, with tests: the resistance, the pull a winch can give, its pace, a drag step and the tow limit), Powertrain.PathCostAt, and the rules figures winchRatedKgf, winchReachCells, winchTicksPerCell, winchMireAdd, recoveryMaxTowRatio, recoveryTowBarCells and recoveryJackKnifeDegrees.
- For modders: fuelCapacityFactor on a fitting (applied through Vehicle Framework's own fuel capacity offset while fitted, never saved), and FittingRule.FuelCapacityOffset, FuelAbove and WholeUnits (game-free, with tests).

### Balance

- Every figure is authored: the soft-ground grip, the tyres' speed and wear, the lamps' reach and draw, the tanks' capacity and cargo cost, the winch's rating, reach, pace and the soft ground's suction, the recovery tow's weight limit, tow bar and swing, and every material and work amount.

### Save compatibility

- Safe to add to a running colony. Every land vehicle gains a lamp bracket part when the save loads, at full health, as earlier appended parts did. The lamps' light is never saved: it is worked out again a moment after loading.
- Every land vehicle gains a winch mount on loading, at full health. A winch at work and a vehicle on the recovery tow are saved, and carry on after loading.
- Every fuelled land vehicle and boat gains an auxiliary tank cradle, and every fuelled aircraft ferry tank tie-downs, on loading, at full health. A tank's extra capacity is not saved: it is put back as each vehicle loads, before any fuel is burnt.
- **Removing the mod with an extra tank fitted**: the vehicle keeps its fuel until it next burns some, and then the tank is trimmed to its own capacity and the rest is lost. Drain it first by taking the tank off.

### Compatibility and limits

- The generator set lists its own parts, so it has no lamp bracket and takes no work lamps.
- The survey truck and the drill rig keep their own work lights upgrade; fitting the work lamps too lights them twice over and draws both loads.
- The tyres' speed and wear costs apply everywhere, not only on roads (a simplification).
- An extra tank's weight and its fuel's are counted only as the cargo space it takes, not as mass on the drivetrain (a simplification).
- A vehicle whose design sets its fuel capacity outright in Vehicle Framework's settings, rather than letting upgrades add to it, takes no extra from a tank.
- Electric vehicles carry no liquid fuel and are offered no tank.
- The winch has no ground anchors and no snatch blocks: it pulls in a straight line, by whole cells, and stops one cell short of the winching vehicle (simplifications).
- A vehicle on the recovery tow is taken as rolling freely; one whose wheels are wrecked is towed as easily as one whose wheels turn (a simplification).
- A vehicle towing another cannot take it on a journey yet: leaving the map leaves the towed vehicle where it stood, as with a trailer.

## [0.102.0] - 2026-11-12 - Draft

Helicopters that fly across the map by themselves can carry a slung load

### Added

- **A slung load works on a helicopter that flies across the map by itself**, such as the Hind (owner, 12 Nov 2026: the Hind and the Louie join the Cherokee; the hooks themselves are D'thorga Vehicles 0.46.0). Such a helicopter takes off where it stands and flies over the map rather than vanishing into the sky. The load is lifted as it sets off, **hangs under it while it flies over the map**, leaves with it at the edge, and comes down once it has **landed**, not while it is still flying in from the edge.
- If such a helicopter sets off from too far away from its load, the load is left behind and a message says so.
- For modders: OnMapFlight, which tells whether a vehicle flies on the map by itself and is in the air now, read by name from any vehicle class with a public IsAirborne (VTOL Vehicle's, and the fixed-wing framework's), so no core assembly references either.

### Changed

- **Set the load down** waits while such a helicopter is still in the air, and says so.
- The litter kit takes nobody aboard and unloads nobody while such a helicopter is in the air, and says why.
- **A water drop run cannot be flown with such a helicopter**, and the button says why: the run takes the helicopter off the map and flies it in a picture of ours, which such a helicopter's own flight does not allow for.
- The self-test lifts with a helicopter that leaves through Vehicle Framework's own launch where one is installed.

### Compatibility and limits

- Which helicopters have a cargo hook is set by D'thorga Vehicles: the Cherokee, the Louie and the Hind. The Hind's checks above read VTOL Vehicle's aircraft by name; if a later version of that mod renames them, the Hind is treated as an ordinary helicopter and its load is set down as soon as it appears at the map's edge.

## [0.101.1] - 2026-11-12 - Draft

A slung load is set down safely after landing

### Fixed

- **Setting a slung load down after landing no longer breaks the map** (the owner's test of 12 November 2026 on 0.100.0). The helicopter set its load down while the game was still placing the helicopter itself, which could stop the game partway through placing both. The map then lost its pictures and went grey, and the crew could not get out properly. The load is now set down a moment after the helicopter has landed. This is the sling's own code, so it holds for every helicopter with a cargo hook, however it comes to be on a map.
- If the game still refuses to place a load, the load goes back on the hook and a message says so, where it could be left neither on the hook nor fully on the map.
- A vehicle that is getting ready to leave with a caravan can no longer be chosen as a load, and the button says why. Lifted away, the caravan went on giving orders to a vehicle that was not there.

### Changed

- A helicopter's sling no longer does any work each tick. It is woken only for the moment after a landing.

### Save compatibility

- A save made while the map was broken by a landing loads with both vehicles placed properly, as the owner's did. Nothing needs doing to it.

## [0.101.0] - 2026-11-12 - Draft

The hitch: a vehicle tows a trailer on the map, and the trailer's weight reaches the engine. Sling loads, slice 2: weather, a slower slung flight, choosing where a load comes down, emergency release and wrecks to recover. The batch the owner started on 12 November 2026.

### Added

- **The hitch** (owner, 11 Nov 2026: our own hitch, smoother than a four-way turn; docs/development/vehicle-hitch-design.md). Select a land vehicle, press **Hitch a trailer** and pick a trailer within 8 cells: a colonist who hauls walks over and couples it, and the trailer is set straight behind the vehicle. **Unhitch**, on the vehicle or the trailer, leaves it where it stands. Every refusal says why: not a trailer, not ours, already towed, too far, the vehicle moving, a broken drawbar, no room behind.
- **The trailer stays on the map while towed** (owner, 11 Nov 2026): it blocks and is blocked, and it can be shot. It follows the hitch the way a real trailer does: its axle is dragged after the hitch, so it cuts inside a corner and straightens behind the vehicle, held within its jack-knife angle. Its picture turns smoothly between the four ways the game shows it, and a drawbar is drawn from the hitch to its front. If the trailer would run into a wall or another vehicle, the vehicle stops and says that the trailer cannot follow.
- **The tow costs what the drivetrain says**: the trailer and all it carries are rolled, speeded up and lifted with the vehicle, so a small truck with a heavy trailer drops a gear, runs hotter, burns more and crawls up hills. The trailer adds no grip; only the vehicle's own wheels pull.
- For modders: CompProperties_PhobosTrailer (any vehicle Def becomes a trailer in XML, with its two lengths and jack-knife angle), PhobosHitchPointExtension (a vehicle's own hitch point), noHitch on a loadout, and HitchRule's placing functions and plain rule.
- **Sling loads, slice 2** (docs/development/vehicle-sling-design.md). **Weather grounds a lift**: no lift in strong wind (above 150% on the game's own readout) or a thunderstorm, and the Lift button and the launch say which.
- **A slung flight is slower and thirstier**: 0.7 of the helicopter's speed and 1.3 times the fuel over the same ground (authored), and the range shown when choosing a destination is shorter to match. The world map's line on the helicopter says so.
- **Choosing where the load comes down**: when a helicopter with a load lands on the map you are looking at, the game pauses and the load's outline follows the mouse, white where it fits and red where it does not. A right-click lets the crew put it on the nearest clear ground, as before.
- **Emergency release** on the world map, with a confirmation: the load falls and lies below as a **wreck** (owner, 12 Nov 2026). Send a caravan to **Recover** it: a small map is made with the wreck on it, damaged by the fall, to repair, drive, tow or lift home. A wreck left lying there waits for the next visit.
- **A crash drops the load**: a helicopter that comes down out of fuel or shot down drops what it carries beside the wreckage, and it lands hard.
- **A drop's damage** (authored): nothing from 2 m or less, rising to every part ruined from 40 m; a release in cruise falls 30 m, a load in a crash 15 m. Every part keeps a sliver of health, so a fall never destroys the vehicle outright. People riding in it are hurt.
- **The hook latch sound**, when a colonist hooks a load up (or the helicopter takes it itself): made on the processor at the owner's word, and the **agent's provisional pick, for the owner to confirm**.
- The sling's **Emergency release** button uses its picture picked by the owner on 11 November 2026.
- **The generator set's service lead** (owner, 12 Nov 2026: a batch 3 signature; docs/development/vehicle-upgrades-round-two.md). With the lead fitted (D'thorga Vehicles) and the set set up and running, **Run the service lead** plugs it into one of your vehicles within 6 cells. It charges that vehicle's battery through the same shore-power charging as a grid, and gives it a start at once if its battery is too flat to start, with no donor, kit or booster pack. It takes 300 W before the camp's grid does, so the camp gets less and the set works harder. It comes out by itself, with a message, if the set packs up or either vehicle moves off.
- **The tipper's loading grab** (owner, 12 Nov 2026: a batch 3 signature). With the grab fitted (D'thorga Vehicles), a driver aboard and the truck stopped, **Work the grab** lifts loose things lying within 4 cells into the cargo through Vehicle Framework's own cargo call: a lift every 20 game seconds, up to 500 kg each, paced by the hydraulic fluid. Things in a stockpile or on a shelf, forbidden things, corpses and packed buildings are left. It stops by itself when nothing is left in reach or the cargo is full, and says how much came aboard. The truck cannot tip while the grab is out. The reach shows as a blue outline while the tipper is selected.
- Both buttons have pictures of their own, drawn in code (assets/phobos-vehicles/draw_signature_icons.py), which also serve as their upgrades' pictures.
- For modders: the stats Phobos_ServiceLeadReach and Phobos_GrabLift, GeneratorRule.StepWithLead and GrabRule.CountForLift (game-free, with tests), CompPhobosVehicleSystems.ReceiveLeadStart, and the rules figures serviceLeadWatts, grabReachCells and grabSecondsPerLift.
- **The water bucket** (owner, 12 Nov 2026: a batch 3 signature; docs/development/vehicle-upgrades-round-two.md). A helicopter with a cargo hook and a **fire bucket** aboard (made at the vehicle parts bench, never used up) gets **Water drop**: click a fire within 50 cells and it lifts off, flies to the nearest open water, fills the bucket, empties it over the fire and comes back down where it stood. The water (3,000 litres, less if the hook cannot lift that much on a hot day) puts out every fire on the open cells it covers, about 3 cells across, and the fires burning on people and things there. The run burns the helicopter's own fuel, can be selected while it flies and says what it is doing, and keeps to the sling's weather rule. Every refusal says why: no bucket, a load on the hook, no crew, a roof, no water in reach, too little fuel, nothing burning.
- **The litter kit** (owner, 12 Nov 2026: a batch 3 signature): fitted to a vehicle's cabin in the fittings window (the Cherokee's upholstery), it carries 4 downed people on litters. Right-click a downed person with a colonist selected: **Carry to a litter aboard...** names each vehicle with a free litter, and the colonist straps them in. While the vehicle stands, anyone in its crew who can doctor tends them every 1,250 ticks, as a caravan's doctor would, with the best medicine its cargo holds that the patient's care allows. In flight nothing ages, as for passengers. **Unload casualties** sets them down beside it. The kit's frames take a fifth of the cargo space.
- Pictures of their own, drawn in code (assets/phobos-vehicles/draw_ambulance_icons.py): the Water drop and Unload casualties buttons, the fire bucket and the litter kit.
- For modders: WaterDropRule (game-free, with tests), the stand-in PhobosWaterRun, CompPhobosLitter (any loadout that names a Cabin role gets litters), the fitting abilities Litter and the rules figures waterBucketLitres, waterDropLitresPerCell, waterDropReachCells, waterDropCellsPerTick, waterDropClimbSeconds, waterDropDipSeconds, waterDropPourSeconds and litterSlots.

### Changed

- New setting under **Vehicle systems, Towing: Vehicles without the drivetrain model can tow** (off by default). On, every other land vehicle can tow too, on a plain rule: it keeps its own weight's share of its speed. With the drivetrain model on display only, our vehicles also tow on the plain rule.
- Three new settings under **Vehicle systems, Sling loads**, all on by default: **Weather can ground a lift**, **Slung loads fly slower and burn more**, and **Emergency release and drops** (off: no release, and a crash keeps the load to be set down beside the wreckage).

### Compatibility and limits

- A vehicle that leaves the map (a journey, a launch) leaves its trailer behind and says so: towing on the world map is not built yet (it is from 0.104.0).
- The vehicle's path does not plan for the trailer: a tight turn by a wall stops it, and the player takes a wider way round or unhitches.
- The trailer's place snaps to whole cells, smoothed by Vehicle Framework's own glide, so the gap at the hitch varies by up to half a cell; the drawn drawbar stretches over it.
- Loading cargo onto a trailer is not stopped while it is hitched.
- Other factions' vehicles can carry a hitch, but no raid brings a trailer yet. A trailer whose vehicle is destroyed stays where it stood.
- Sling: there is no stand-in of our own that hovers over the load or takes orders in mid-air, by the agent's choice (the design record says why): Leave the load before take-off, the set-down choice on landing and Emergency release on the world map stand in for it. The load still slides in under the helicopter during take-off.
- The service lead and the loading grab have no picture on the truck's body: the lead is drawn as a line while the set is selected, and no crane picture exists for the tipper yet.
- Sling: release is on the world map only. A wreck lands on the nearest tile with no other place on it.
- Water bucket: the run flies at one height and speed with no wind drift, cannot be turned back once it is in the air, and misses roofed cells. Closing the map while a run is in the air loses the helicopter with it. With Cherokee Sling active the Cherokee has no hook of ours, so no bucket either.
- Litter kit: people on the litters are not fed while they wait, and their weight does not count against the cargo. Whether the colonist bar counts them while the vehicle flies is unchecked. A vehicle destroyed in flight takes them with it. Anything that takes the vehicle off the map other than a flight (a caravan) sets them down first. A doctor on the ground cannot tend them aboard: unload them first.

### Save compatibility

- Safe to update mid-game. A hitch saves its trailer and the trailer's heading; nothing else.
- A generator set saves which vehicle its service lead runs to; a tipper saves whether its grab is out and what it has lifted.
- A sling saves whether its helicopter is coming down in a crash. A wreck is a world place that saves its vehicle; **removing the mod while a wreck lies on the world map loses that vehicle**: recover it first.
- A water drop run saves its helicopter and where it is in its circuit; litters save who lies on them. **Removing the mod while a run is in the air, or with people on litters, loses them**: let the run land and unload the litters first.

## [0.100.0] - 2026-11-12 - Draft

Progress bars on vehicle work, damage that shows on vehicles, and pictures that fade with a building's state. The owner's asks of 12 November 2026.

### Added

- **Progress bars** (owner: "there needs to be progress bars in many areas, where appropriate"), the game's own bar in its own colours: servicing, diagnosing and repairing a vehicle with supplies; hooking a load to a sling; drilling at the drill rig (each portion, each unit of deepchem, or the whole oil well); surveying (towards the time by which a find is certain, so it can finish early); a tanker's tank while its pump runs (the tank filling or emptying); and a tipper's load while it tips. Like the game's own, the bar shows at the closest zoom.
- **Damage that shows on vehicles**: a vehicle can show damage pictures while a part is below a share of its health. D'thorga Vehicles' trucks and the Seabed Crawler use it.
- **Pictures that ride on a moving part**: a part that swings out when a vehicle sets up can carry pictures of its upgrades, swinging with it.
- For modders: CompProperties_PhobosDamageLooks, extras on a set-up moving part, StepProgress on rig work, Progress on a rig side job, MapProgressBar and FadingOverlay for drawing over things, the rule FadeRule, and the marker IDrawsOwnWorkBar.

### Compatibility and limits

- Vehicle Framework's own repairs and upgrades get their bar from D'thorga Patches 0.17.0, not from this mod.
- The bars are drawn only where a figure says how far the work has got; jobs that end in moments, and the set-up swing, have none.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.99.0] - 2026-11-12 - Draft

A slung vehicle can now be seen. The owner lifted a vehicle with the Cherokee and it vanished without a word: it was aboard, but nothing drew it, listed it or said so. **Take-off and the world map tested in game by the owner (12 Nov 2026).**

### Fixed

- **A lifted vehicle no longer seems to vanish.** While the helicopter takes off and lands, the vehicle is drawn below it on two strops. During the spool-up it stays where it stood; as the helicopter climbs, it is drawn in under it and leaves with it.
- **Lift-off says what happened**: a message names the helicopter, the load and its weight, and says it will be set down beside the helicopter where it lands. Before, a successful lift said nothing.
- **The world map shows the load.** The helicopter in flight says what it carries and how heavy it is, and the slung vehicle is listed after the helicopter in the passengers tab, with anyone riding in it, and in our Health, Dashboard and Systems tabs. The fleet board lists it too; before, a slung vehicle was missing from the board until it was set down.
- A hook that cannot take the vehicle at lift-off puts it back where it stood and says so, where the vehicle could have been lost.

### Added

- **Set the load down**: a button on a landed helicopter whose load is still on the hook because there was no clear ground when it landed. Before, the load stayed on the hook until the next flight.

### Compatibility and limits

- The picture is a first one: the helicopter does not yet hover over its load before lifting, so a load parked some way off is drawn sliding in under it as it climbs, and on landing it is drawn under the helicopter until it is set down beside it. Hovering over the load, and choosing where it comes down, are the next slice of sling loads.
- The load is drawn each frame only while a helicopter that carries one is taking off or landing on the map in view. Three small additions to Vehicle Framework's own code do this and the passengers tab's list; each does nothing for an aircraft with no load.
- A convoy that holds a helicopter with a load says what it carries, but Vehicle Framework's own convoy tabs do not list the slung vehicle.

### Save compatibility

- Safe to update mid-game, and with a vehicle on a sling. Nothing new is saved.

## [0.98.0] - 2026-11-12 - Draft

Pictures that change with a vehicle's upgrades, and a fan that cools a parked engine, for D'thorga Vehicles' new art of 12 November 2026.

### Added

- **A vehicle's picture can change with its upgrades**: a fan, a mast or a tipping body shows its stock picture until an upgrade replaces it, and changes the moment the upgrade is fitted or taken off. Before, an upgrade could only add a picture on top, never take the stock one away.
- **A parked engine can be given a fan.** A radiator cools less standing still than on the move; a vehicle upgrade can now make up the difference. Nothing has it by default, so every vehicle cools as before.
- For modders: the comp CompProperties_PhobosNodeLooks (slots of pictures, each shown by the node fitted, with an optional stock picture), the stat Phobos_StoppedAirflow, and stoppedBonusStat on the Input_Moving system input.
- For modders: the drivetrain model takes a towed mass (rolled, speeded up and lifted with the vehicle, adding no grip), and a game-free rule for how a towed trailer follows its hitch. Groundwork for the hitch; nothing uses them yet.

### Compatibility and limits

- The changing pictures are drawn as the game draws a vehicle's upgrades and set-up look; nothing new happens each tick. They are chosen again when an upgrade is fitted or removed and whenever the vehicle appears on a map.
- The check that keeps generated art from copying the game's (an art tool, not part of the mod) now compares only where something is drawn; a picture that is mostly empty space no longer looks like every sprite with empty corners.

### Save compatibility

- Safe to update mid-game. Nothing new is saved: the pictures are chosen from the upgrades a vehicle already has.

## [0.97.0] - 2026-11-11 - Draft

Claiming other factions' vehicles, warmth from the generator set's exhaust, and a store that keeps optional parts out of the save. The owner's decisions of 11 November 2026.

### Added

- **Claim another faction's vehicle.** Select a colonist and right-click a vehicle that is not yours: if nobody is aboard and none of its owners' armed people stand within 12 cells, the colonist works on it, from about half an hour for a small car to six hours at most for the biggest, and it becomes yours. Taking a vehicle from a faction that is not hostile costs 30 goodwill with it, and the order says so before you give it. A machine faction's vehicles cannot be claimed. Once yours, the sling can lift it. The figures are authored, in the rules Def.
- **Exhaust heat recovery for the generator set.** With D'thorga Vehicles' new heat exchanger fitted, a set that is making power warms the room its cable end stands in, more as more power is drawn, until the room reaches 21 C, the game's own heater's target. Its heat per watt is the game's heater's. Outdoors the heat is wasted, and the inspect pane says which.
- For modders: a part store in the core. A part of a mod that loads only with another mod keeps its saved data and its timer there, so a save never names a class that can vanish when that other mod is removed. A component that used to hold such data can retire itself once loading ends.

### Compatibility and limits

- D'thorga Patches 0.16.8 moves its IRBM and RimPacts parts onto the store, and D'thorga Vehicles 0.42.0 adds the heat exchanger. Each needs this version.
- Vehicle Framework has a claim rule of its own, but no vehicle is claimable through the game's Claim order, so ours is the only way.

### Save compatibility

- Safe to update mid-game. The store is a new saved component; nothing is removed.

## [0.96.1] - 2026-11-11 - Draft

Other factions' vehicles, from an audit of the vehicle code against the owner's new rule that every vehicle mechanic is designed with them in mind (owner, 11 November 2026).

### Fixed

- **Another faction's aircraft is never refused lift-off by your hover setting.** With "refuse the pad, use the runway" chosen, a raider's or visitor's aircraft too heavy or too hot to lift could be refused, which could strand it. Only your own aircraft are refused now, as only your own vehicles refuse to start.
- **You are no longer told when another faction's aircraft strains its engines.** A raider's aircraft lifting off past its limits is still worn by it, but the message about it, and the hover-beyond message, are for your own aircraft only.
- **A depot bay no longer saves a vehicle that was destroyed.** Its assignment kept the wreck, which the next load could not find; it now lets go when saving. From the general code audit of 11 November 2026.
- **Deployed kit belongs to the vehicle that deployed it.** A generator set's cable end and a drill rig's power point were always given to you; they now take the vehicle's faction. Only your own vehicles deploy today, so nothing changes in play yet.

### Changed

- **Other factions' vehicles always run the simpler model** (owner, 11 November 2026). The setting "Every faction's vehicles run the full model" is removed; a saved choice to turn it on is ignored.
- **A vehicle you capture starts on your settings from that moment.** It used to catch up to a day of wear, cooling and battery drain for the time it was another faction's, when nothing in it ran.

### Save compatibility

- Safe to update mid-game. Nothing new is saved.

## [0.96.0] - 2026-11-11 - Draft

Tooltips that explain, and a turbine's limits in plain words. Asked for by the owner on 11 November 2026 from a screenshot of the Cherokee's Systems tab.

### Fixed

- **A turbine's two limit readings no longer look like temperatures below zero.** A cold turbine read "-750C" and "-825C": they are how far it is from its limits. They now read "750C below" and, past a limit, "20C over". Their names are shorter too, so they are no longer cut off: "Continuous limit" and "Highest limit".

### Added

- **A reading's tooltip says what it is and what moves it**, in a sentence or two, where it used to repeat the name and figure on the row. All 47 readings have one: for the coolant, that it needs coolant, a water pump, a belt and a sound radiator, and what cold and boiling over do. The name, figure and stage are still shown where the row had to cut them short. On the Systems tab, and under each gauge's and warning light's own line on the Dashboard.
- **A part's tooltip says what the part does and what losing it costs**: a drive belt turns the water pump and the alternator, so a snapped one overheats the engine and stops the battery charging. On the Systems tab's part strip and on the Health tab, for the 20 kinds of part the systems use; hull and armour have none.
- The texts are agent-authored, each checked against what the reading or part does in its Def, and held for the owner's review.
- For modders: a quantity of a PhobosVehicleSystemDef takes a description, and a PhobosVehiclePartSupplyDef takes a description (one kind of part) or roleNotes (several).

## [0.95.0] - 2026-11-11 - Draft

Parts bills: what a built thing is made of, by role. Asked for by the owner on 11 November 2026, to bring every vehicle's build cost in line with the tanker's, and made generic at the owner's question so a later mod's placed buildings use it too.

### Added

- **Parts bills, in the core.** A built thing can list what it needs by role (an engine, a fuel tank, a pump) and how many. When the game starts, each role is filled by another mod's part where that mod is installed and the part suits the thing's size, and by our own part or materials otherwise, and the result becomes the thing's build cost. It works for anything the player builds: a placed building as much as a vehicle.
- **A setting, "Parts for building"**: other mods' parts where installed (the default), or always our own. A change takes effect the next time the game starts.
- A dev action, "Framework: list every parts bill": each built thing, its whole cost, and each role with what filled it and whose part that is.
- **Vehicles take parts bills.** A vehicle's bill reads its size from the vehicle's empty weight, so a heavier vehicle takes a heavier engine, and may fill the ingredients of its upgrade-tree nodes from the same roles. The table that prices repairs now also fills builds, so a build and a repair agree on which part suits a vehicle.
- New roles for a build: fuel tank, suspension, wiring, exhaust and frame casting. Ours is steel (an exhaust is 40, as Vanilla Vehicles Expanded's is) and components, or one of our kits for the whole build; RimThunder's fuel tank and heavy casting and Vanilla Vehicles Expanded's fuel tank, suspension, wiring and exhaust are taken where installed.
- Two roles from a materials mod and a job's own mod: a hose set (20 chemfuel, or Rimefeller's synthylene where installed) and an oxygen store (20 steel, or Vanilla Gravship Expanded's oxygen canisters where installed). The design record lists every item read on the owner's list, and why each was taken or left: The Dead Man's Switch's chipsets, for one, are worth 1,000 to 2,000 silver each and were left.
- **The depot bay is built from parts**: beside its 80 steel and 3 components it now asks for a fuel tank (RimThunder's or Vanilla Vehicles Expanded's where installed, else 30 steel and 1 component) and a fuel pump (12 steel and 2 components). It is the first placed building on a parts bill.
- The dev action "Vehicle systems: run the self-test" reads every parts bill: each has a cost, its first item is unchanged, every role came to something, and working it out again gives the same cost.
- For modders: Phobos.VehicleSystems.PhobosVehicleBillDef (a bill aimed at a vehicle's blueprint, with nodes by key). A node's parts are an addition to a vehicle already built, so ours is each part's materials and never a kit for a whole vehicle.
- For modders: Phobos.Framework.Bills.PhobosRoleSupplyDef (what fills a role, with other mods' parts listed under MayRequire) and PhobosBillDef (a target, an optional size, and its parts written as the game writes a cost), both usable in XML alone; PartsBills.Resolve for code with more to fill; the game-free BuildBillRule. The design record parts-bills.md has an example for a placed building.

### Changed

- **Our engine assembly scales with the vehicle's weight**: one under 4 tonnes, two from 4 to 15, three from 15, at the weights where RimThunder's light, medium and heavy engines take over. This applies to builds and to repairs, so replacing a destroyed engine on a truck of ours now asks for two engine assemblies (or the materials of two, at your share), where it asked for one.
- **The drivetrain kit is dearer and says what it is**: 120 steel and 8 components (was 90 and 6), 6,000 work (was 5,000), worth 480 (was 380). It is the axles, suspension and wheels of a whole vehicle; the gearbox and the fuel tank are their own parts. Authored, held for the owner's review.
- For a build with none of the parts mods, one drivetrain kit covers a vehicle's wheels and suspension and one electrical kit its alternator, batteries, wiring and radiator. A repair still charges each part's own materials.
- **Vanilla Vehicles Expanded's parts follow what its own heavy vehicles do**, in place of the 6-tonne limit: one engine block under 6 tonnes, two up to 15, three above; its transmission, wheels and suspension up to 15 tonnes; its alternator, battery, radiator, fuel tank and exhaust on any vehicle. This applies to repairs as well as builds, so a repair on a heavier vehicle now also accepts them. Authored, held for the owner's review.

### Compatibility and limits

- A thing with no bill is never touched, and no other author's thing has one.
- A frame already being built keeps what was delivered and then asks for the new list. Finish or cancel frames before installing a version that changes a bill.
- Another mod that reads build costs in its own start-up code may read them before the bills are applied. None on the owner's list is known to.
- An item made at a bench cannot take a bill: the game writes its recipe from its cost before the bills are applied.

## [0.94.2] - 2026-11-11 - Draft

### Changed

- **A depot bay's parking pad is shorter and sits right against the bay**: 3 by 6 cells, where it was 3 by 10 starting a cell out. A vehicle counts as in the bay when its middle stands on the pad, as before, and "Go to bay" now parks it nose to the bay, so a short truck stops close in and a long tanker still counts. Asked for by the owner from a screenshot of the pad outline while placing a bay.

### Save compatibility

- Safe. A vehicle already parked in a bay stays counted if its middle is within six cells of the bay; one parked further out needs "Go to bay" once.

## [0.94.1] - 2026-11-11 - Draft

### Fixed

- **Part names on the Systems tab and the Health tab no longer show a code name in front.** A part read "WaterPump: Water pump" or "Starter: Starter motor"; it now reads "Water pump" and "Starter motor", as the battery and the radiator already did. Seen in the owner's screenshot of the L-ATV's Systems tab.

## [0.94.0] - 2026-11-11 - Draft

Four over-arching passes on the vehicle work (owner, 11 November 2026: asked for while testing).

### Changed

- **The same screens cost less to draw.** A hauler looking for a sling load to hook up reads a short list of waiting loads, where it walked every pawn on the map for every vehicle on it. A selected vehicle's "Fittings and tunes" button and a selected dyno bay's list are worked out twice a second, not sixty times. The fittings window builds its rows when something changes, and a choice's details only while the mouse rests on it. The Systems tab builds a row's tooltip only under the mouse and measures its names once. The damage picture and the diagnosis report make nothing new each frame. Nothing looks or behaves differently.
- The fittings window, the Systems tab and the fleet board are timed, so the dev timing report shows what each costs.
- **The Health tab and the diagnosis report take the Systems tab's cards**: each group of parts, each system's readings, the faults and the last-day graphs sit in a card with a shaded heading and a dot in the colour of the worst thing in it. What they show is unchanged.

### Added

- **A guard on our vehicle screens.** If a tab, a window or an inspect line of ours fails, it is logged once in full, shows one line in its place ("This could not be shown just now...") and tries again every few seconds. Before, the game logged such a fault on every frame, about sixty a second, which uses up its 10,000 log messages in under three minutes and silences the log. Guarded: the Systems, Dashboard and Health tabs on a map and on the world map, the fittings and tunes window, the diagnosis report, the fleet board, the bulk order window, the damage picture beside the mouse, and the inspect lines of a sling, a dyno bay and a vehicle caravan.
- A dev action, "Vehicle systems: test the screen guard on the Systems tab", shows it at work without a real fault.
- For modders: Phobos.Framework.Interface.UiGuard (Resting, Report, Fallback), and the game-free FaultLatch.
- For modders: the pieces built inside single screens this week are in PhobosWidgets for any mod to use: CardHeader and CardEnd, WrappedLine, ChoiceButton with ChoiceWidth, and DetailsStrip.
- **The dev action "Vehicle systems: run the self-test" checks much more.** On every vehicle: no part holds more than its full health. On its throwaway vehicle: what a fitting costs against the weight rule and the presets, graph marks, the fifteen days of wear and its trend, that every part sits in exactly one row of the fittings window with only wheels sharing one, and that a diagnosis lists every part, reads as text and can be saved. New: **a sling lift**, on a helicopter and a light vehicle stood on clear open ground near a colonist and destroyed afterwards: the hook and sling set refusals, today's capacity, choosing, the hook-up, the lift, that the game can find the held load, and the set-down. It says why it skips anything it cannot run.

### Compatibility and limits

- The guard covers D'thorga Framework's own screens. Our other mods take it up when each is next touched. Buttons (gizmos) are not guarded: the game builds them one at a time.
- The self-test covers nothing drawn (tabs, windows, the range on the world map) and does not load a report back from a save. Its sling lift runs the lift and the set-down themselves, not a flight.

## [0.93.0] - 2026-11-11 - Draft

The Systems tab is readable (owner, 11 November 2026: with every graph and line of text open at once, nothing could be told apart).

### Changed

- **Each reading is one tidy row**: its picture, its name, its bar with the figure in it, its stage word in the stage's colour, and a small line of its last day. **Click a row to open its full graph and what is moving it; click again to close.** Nothing is open until asked for.
- **Each system is a card** with a shaded heading and a dot in the colour of the worst thing in it: green, amber or red.
- **What moves a reading is said in plain words**: "cooling toward 18C", "holding at 599C", "rising", "falling", "steady". Engineer mode adds the figures in brackets, a share as a percentage an hour and a temperature in degrees an hour.
- **A system's parts are a strip of small bars** on one line, not a row each. Hovering one still lights it up on the vehicle.

### Added

- **"Only what needs attention"**, a tick box at the top: it hides every reading that is running normally and every part at full health. On a healthy vehicle it says "Nothing needs attention."

### Compatibility and limits

- Operator shows the rows and what opens from them; Engineer adds the hidden readings and the figures. A fourth display mode between them was considered and not added: opening a row gives that middle level without every screen of every mod having to answer for another mode.
- Which rows are open is kept per vehicle while its tab stays open, not saved.

## [0.92.1] - 2026-11-11 - Draft

Faults in what an aircraft's readings say, from the owner's screenshots of the Harrier (11 November 2026).

### Fixed

- **A turbine's Engineer line no longer says "engine 0 kW, fuel 0 kW, heat 0 kW".** Those figures are a piston drivetrain's. A turbine now says its load against maximum continuous and the rating it runs at.
- **The two loads in the inspect text agree.** "Engine load" lagged a change of flight phase or gear by a few seconds, so it could read 100% beside "Load 50%". It now follows every sample.
- **Ratings read in plain words**: "maximum continuous", "take-off", "short lift, dry", in place of the Defs' own names such as MaxContinuous. A rating another mod adds without a label is shown with its name split into words.
- **The hover line says what it means**: "Lift for a hover: 85% of what it needs at this weight, cannot hover", in place of "Hover margin 85%: Cannot hover", which read as plenty to spare.
- **The Systems tab's raw figures have names and units** (Engineer): the turbine against its continuous and its highest limit, in degrees over or under, in place of two lines both called "Turbine temperature" with a bare number; "Engines out 0" in place of "Engines 0"; and switches such as the night heater, the battery heater and the heater and cooler draws read "on" or "off", not 0 or 1.
- **A graph of hours since a service is scaled to what was recorded**, with a day as its least span, in place of 0 to 100,000, where the line lay flat on the floor.

### Compatibility and limits

- The job line "Idle" under an aircraft that is on station is the game's own line for a vehicle with no order, not a reading of ours; and a turbine reads over its continuous limit for a short while after a take-off at full power, as it should.
- For modders: a quantity's detailLabel and the units CelsiusOffset and OnOff; a turbine rating's label.

## [0.92.0] - 2026-11-11 - Draft

Sling loads, slice 1: a helicopter lifts a vehicle and carries it (owner, 11 November 2026: an airlift of our own, with our own flavour).

### Added

- **A cargo hook**, a new fitting for a helicopter whose loadout rates one (the Cherokee first): 120 steel, 8 components and about 8 hours of a mechanic's work, Construction 7, after turbines research. It goes on a hook mount the loadout adds under the belly, and is lost with it.
- **A sling set**, made at the vehicle parts bench (80 cloth, 40 steel): strops, a swivel and a spreader bar. A helicopter must carry one to lift, and keeps it.
- **Lift a vehicle**: a helicopter with a hook and a sling set picks a vehicle of ours parked outdoors within 25 cells. The button and the choice say why not when they cannot: no hook, no sling set, too far, under a roof, moving, or too heavy today.
- **Real weights**: a load is the vehicle empty, its cargo, the people aboard and a tank's load, against the hook's rated load (the Cherokee 11,800 kg, a CH-47F's centre hook). A hot day lifts less: 1% for each degree above 15 °C, at most 30% (authored, from the FAA's account of air thinning with heat).
- **A ground crew hooks it up**: a colonist who hauls walks to the load and fits the strops, about half an hour's work; the launch waits for it, and the launch button says so.
- **The load flies with the helicopter**: it leaves the map when the helicopter takes off through Vehicle Framework's own launch, with its cargo, fuel and people, and is set down on clear open ground beside the helicopter wherever it lands (or when it leaves a caravan onto a map). The launch is refused while the load has moved away or is too heavy.
- Two settings under a new "Sling loads" heading: "Hot days lift less" and "A ground crew hooks the load up", both on.
- For modders: a loadout's sling (its rated load in kilograms, and mods it stands down for), a fitting's grants (here CargoHook), and the game-free SlingRule.

### Compatibility and limits

- Slice 1 rides on Vehicle Framework's own take-off and landing, so the load is not drawn under the helicopter in flight, and it is set down beside the helicopter rather than where the player chooses. A selectable slung flight, choosing the spot, weather limits, the slower and thirstier slung flight and emergency release are slice 2.
- With Yaroslav's Cherokee Sling active, ours stands down on the Cherokee: no hook mount and no sling there, so the two never offer two airlifts on one aircraft.
- One Harmony postfix lets the game find a slung vehicle and its people while they are held by the sling, and another adds the sling's reasons to Vehicle Framework's launch check; neither skips the original.

### Save compatibility

- Safe on an existing save: a helicopter gains its hook mount when the save loads. A load in flight is saved with the helicopter.

## [0.91.0] - 2026-11-11 - Draft

Fittings and tunes are earned (owner, 11 November 2026: "I want these upgrades and tunes to feel earned. That's how I felt upgrading the L-ATV; accomplished.").

### Balance

- **Fitting and tuning take a day's work or more.** On a 5-tonne vehicle a turbocharger is about 12 hours for a builder of normal speed (was about 1), a Power tune about 10 (was under 1), a change of final drive about 10, an uprated radiator 5. Going back to stock takes 4 to 6 hours.
- **They take about two and a half times the materials**: a turbocharger 100 steel and 10 components (was 40 and 4), a Power tune 5 components (was 2). Road tyres take chemfuel for their rubber instead of a component, and a change of final drive is a new gear set, 50 steel and 2 components.

### Added

- **A bigger vehicle costs more to fit and tune.** Materials grow with the vehicle's weight against a 5-tonne one, and time a little more slowly: a light buggy pays half the materials, a 20-tonne truck twice, held between half and three times.
- **Three settings** in the vehicle systems settings, under the repairs heading: "Time to fit and tune" (Quick, Shorter, Standard, Long), "Materials to fit and tune" (Light, about the old costs; Standard; Heavy), and "Bigger vehicles cost more to fit and tune" (on). A change re-prices work already waiting.
- The fittings window's details strip says how many hours each job takes on this vehicle, and its materials are this vehicle's.

### Save compatibility

- Safe on an existing save. Work already ordered takes the new cost and time when a mechanic starts it; nothing already fitted changes.

## [0.90.1] - 2026-11-11 - Draft

The fittings window's tooltips no longer cover its lines (owner, 11 November 2026).

### Fixed

- **A details strip along the foot of the fittings window** shows what the mouse rests on (a tune's, fitting's or grade's name, materials, description, what it changes and the skill it needs), in place of a tooltip that covered the "If chosen" line under the row. With nothing under the mouse it says how to see it. The window is a little taller to make room.

## [0.90.0] - 2026-11-11 - Draft

Tuning is easier to find (owner, 11 November 2026: "make the ability to tune your vehicles so, so, much more obvious").

### Added

- **Right-click a vehicle** with a colonist selected: "Fittings and tunes..." opens its window, and when work waits, "Do the waiting work on the L-ATV" gives that colonist the job at once, as the game prioritises any task. When it cannot be done yet, the menu says why (what it waits for, or that this colonist does not do construction).
- **A dyno bay lists the vehicles in its reach**: its "Vehicles in reach" button opens any of them, and its inspect text names them and how much work waits.
- **A "Fittings and tunes" button on a vehicle's command bar** while a dyno bay is in reach, so it appears where tuning can happen; with the dyno bay requirement switched off it is always there. The Dashboard's button stays.

### Save compatibility

- Safe on an existing save: only new ways into the same window.

## [0.89.1] - 2026-11-11 - Draft

Two faults in the fittings window from the owner's screenshot (11 November 2026).

### Fixed

- **A choice without a picture is as wide as its word.** The standard grade's name was broken across its square button ("Standa / rd"); "none", and any fitting or grade another mod adds without a picture, now get a button that fits.
- **A long line under a row wraps, and the row grows to fit it.** Lines such as "If chosen: Power tune: engine power ×1.15, fuel burned ×1.15, engine heat at full load ×1.2" ran off the window and over the next row.

## [0.89.0] - 2026-11-11 - Draft

Axles in the fittings window (owner, 11 November 2026: "Group the 4-wheels into axles").

### Added

- **The wheels are grouped into axles**: a front axle, a rear axle, and numbered axles between them on a longer vehicle. Rest the mouse on an axle's name to see its wheels.
- **A choice on an axle is ordered for each of its wheels**, and lit only when every wheel has it. A grade's cost says it is for each wheel; the waiting line says how many wheels the work is on, and Cancel cancels them all.
- An axle's line counts each wheel's share, so heavy-duty springs on one axle of two show half the full effect, as on the vehicle. An axle with only some wheels fitted says how many.

### Compatibility and limits

- Wheels are grouped by where their hit areas sit along the vehicle. A vehicle whose wheels have no hit areas of their own, or which make no pairs, keeps one row per wheel. A track pair is one group.

### Save compatibility

- Safe on an existing save: only what the window shows changes, and orders are still saved per wheel.

## [0.88.0] - 2026-11-11 - Draft

The fittings window shows how the choices work together (owner, 11 November 2026: "when you select one of the options from the top, it should show its changes in the options below too, and borrow modules from those").

### Added

- **Every part's fittings and grades are picture buttons**, the tune row's look: the one the part has is lit green, work already ordered shows an amber bar, and one that cannot be chosen yet is dimmed with its reason in the tooltip. "None" takes a fitting off. A part with more choices than fit across keeps the menus.
- **The engine and gearbox rows say what they give together**: their fitting and the tune that lands on them, such as "Power tune + turbocharger: engine power ×1.38, fuel burned ×1.27". Other parts show their own fitting's line; only the engine and gearbox carry a tune's changes, so the window stays quiet.
- **Resting the mouse on a choice previews it**, in a pale blue line beginning "If chosen": a tune above shows its effect on the tune row and on the engine or gearbox row below, and a fitting or "none" shows what its row would give.

### Changed

- The figures the window shows and the figures the vehicle gets now come from one rule, so the two cannot disagree.

### Save compatibility

- Safe on an existing save: only what the window shows changes.

## [0.87.0] - 2026-11-11 - Draft

Pictures for fittings, tunes and part grades (owner, 11 November 2026: slice 4 of the next four, with the owner's picks of 16 pictures).

### Added

- **Every fitting, tune and part grade has a picture**: the eight fittings, the engine tunes as a dial whose needle moves, the gearing as a pair of gears, and salvaged and heavy-duty parts.
- **The fittings window shows tunes as picture buttons**, the one the vehicle runs on lit with a green bar, as the Dashboard lights a switch. Each part shows its fitting's and grade's pictures, and the fitting and grade menus show them too.
- **A line says what a fitting or tune changes**, under the tune row and under a fitted part, taken from its own figures: "engine power ×1.2, fuel burned ×1.1", or in Plain mode "engine power up, fuel burned up". The tooltips say it too.
- **The Health tab looks more like the game's health card**: a hurt part's name in its health colour, and its fitting's and grade's pictures at the end of the name.

### Changed

- Five fittings' figures gained a player's name (radiator cooling, oil burned, charging current, battery capacity, tyre wear), so the new line can name them.

### Compatibility and limits

- The pictures were made with OpenAI's image model (US$1.74 for 32 attempts) and picked by the owner; each one's record sits beside it. A fitting, tune or grade from another mod without a picture shows as words, as before.

### Save compatibility

- Safe on an existing save: only what is shown changes.

## [0.86.0] - 2026-11-11 - Draft

Wear trends (owner, 11 November 2026: slice 3 of the next four).

### Added

- **A Wear block on the Health tab.** The slow readings (tread, brakes, battery health on an electric vehicle, hours since the last service, a turbine's hot section) each say when they will reach their next stage worth a look, such as "Tread: worn in about 4 days", amber when it is under two days away; "worn now" once there; "no change lately" when the vehicle has stood. In Operator and Engineer a small line beside each shows its last fifteen days.
- The estimate follows the rate since the last service or new part, which set wear back, over the calendar with idle days included: drive harder or less and the date moves. It needs six hours of a rise before it guesses.
- For modders: a quantity's wearTrend flag keeps it hourly for fifteen days and gives it a row; TrendRule is the game-free projection.
- The dev action that fills the history with a test curve fills the fifteen days too, rising and reset halfway, so the block shows at once.

### Save compatibility

- Safe on an existing save: the fifteen days start empty and fill an hour at a time, saved with the vehicle (about 700 bytes per slow reading). Until a few hours are recorded the rows say "no change lately".

## [0.85.0] - 2026-11-11 - Draft

The range on the world map (owner, 11 November 2026: slice 2 of the next four).

### Added

- **A vehicle caravan's reach on the fuel aboard**, outlined in amber on the globe while the caravan is selected. It follows the ground: the same costs Vehicle Framework uses to move the caravan (terrain, hills, winter, roads and the slowest vehicle's speed), so it reaches further along a road and less far into the mountains. The fuel burns only while the caravan moves, so rest stops do not shorten it. The vehicle that would run dry first sets the reach, and fittings and tunes that change what an engine burns change it too.
- The caravan's inspect text says how long the fuel aboard lasts on the move.

### Compatibility and limits

- The reach is worked out when the caravan is selected, and again only when its tile, its fuel (to a hundredth of the tank) or its speed changes. A very large reach may take a moment the first time, and a search stops at 12,000 tiles, short of the true edge.
- It is an estimate: it does not count refuelling on the way, and assumes the caravan drives the cheapest way to each tile. Only caravans on the world map show it, not a vehicle parked on a map.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.84.0] - 2026-11-11 - Draft

Marks on the graphs, and more from the damage picture (owner, 11 November 2026: slice 1 of the next four).

### Added

- **Marks on the history graphs.** A small dot above a graph marks what happened to the vehicle: a reading entering a warning stage (boiling, flat, low), a service, a new fault on a part, a jump-start. Rest the mouse on a dot to read what it was and how long ago. The Systems tab's graphs show the marks for their own reading and system; a diagnosis report keeps the marks of its last day, as they were.
- **Click a part on the damage picture** in the Health tab or a report to mark its row and scroll to it; click it again to clear. In the Health tab the part also stays lit on the map.
- **The fleet board shows the damage picture** while the mouse rests on a vehicle's picture, in place of the row's text tooltip.

### Compatibility and limits

- Only the player's vehicles keep marks: up to 64 over 15 days each, the same event within an hour counting once. Warning stages a load works out again are not marked.
- The marks use the game's own graph marks: a dot with a tooltip, not a caption on the graph.

### Save compatibility

- Safe on an existing save: a vehicle starts with no marks, and the list is saved with it. A report written before this version has no marks.

## [0.83.2] - 2026-11-11 - Draft

The history graphs, after the owner's next screenshots and a look through the game's frame profiler (11 November 2026).

### Changed

- **Graphs sit on a dark panel**, the same ground as the gauges, instead of the game's grey-violet one, which washed out the coloured lines. Faint lines mark the hours and the values; the blue grid is gone.
- **Graphs cost less to draw.** A day's line is drawn from at most 96 averaged points instead of 240, and only when the screen is painted, not on every mouse movement. The owner's profiler showed the Systems tab at about a millisecond a frame with its graphs open; that cost is only paid while the tab is open.

### Save compatibility

- Safe on an existing save: only drawing changes.

## [0.83.1] - 2026-11-11 - Draft

Two faults the owner's screenshots of the diagnosis report showed (11 November 2026).

### Fixed

- **A part we add to a vehicle no longer loads with more than its full health.** Vehicle Framework gives parts back their health by their place in its list, so an added part could take a neighbour's: the owner's L-ATV showed its drive belt at 300% and its fuel pump at 150%. Added parts now take the health saved for them by name; one the save never held is fitted new at full health; none is ever above its maximum. An existing save is corrected when it loads.
- **The history graphs draw a clean line.** The report's last-day graphs and the Systems tab's graphs no longer put a dot on every sample, which made a day's line look like beaded rope. Where the pointer rests, the label now reads the hour and the value with its unit, instead of an x and a stray 0.

### Save compatibility

- Safe on an existing save. An added part above its maximum is brought down to it at the next load, and nothing else changes.

## [0.83.0] - 2026-11-11 - Draft

A tune's figures, for those who want them (owner, 11 November 2026).

### Added

- **In the Engineer display mode, a tune's tooltip in the fittings and tunes window lists what it changes on that vehicle**: the final drive ratio as built and with the tune (a tall final drive multiplies it by 0.85, a short one by 1.2), engine power, fuel burned and engine heat at full load, each as the factor the game applies. With fuel following the engine model, a gearing tune's fuel is said to be worked out by the model, since that is what happens. Plain and Operator show the tooltip as before.
- For modders: a parameter factor on a tune or fitting may carry a label, which the figures use; a factor without one is left out of them.

### Changed

- The description and README carry the spelling dthorga beside D'thorga, so a search without the apostrophe finds the mod, and the description says it is community-created by House D'thorga.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.82.1] - 2026-11-11 - Draft

Tunes and the tuning rig take the trade's own words (owner, 11 November 2026, with D'thorga Vehicles 0.39.1's vehicle names).

### Changed

- The tuning rig is now the **dyno bay**: its name, description, research text, refusals, the Diagnose button's text and the diagnosis letter. Its setting reads "Tunes and changes of grade need a dyno bay", with the same default (on).
- The balanced tune is now the **stock tune**, and long, standard and short gearing are now a **tall, stock and short final drive**. What each one does is unchanged.

### Save compatibility

- Safe on an existing save: only names changed. Built rigs, chosen tunes and the setting carry over.

## [0.82.0] - 2026-11-11 - Draft

Vehicles at work make their own sounds (owner, 11 November 2026: phase 2 of the sound catalogue; the owner took every one of the agent's shortlist picks).

### Added

- **Our vehicles' work sounds as it happens**, with D'thorga Vehicles 0.39.0: a rig or a truck setting up and packing up, drilling, the survey console, its array and dish, a find, the tanker's hoses, pump, relief valve, leaks and purges, the tipper's rams, load and tailgate, and a submarine diving, surfacing, settling and lifting off. Loops start and stop with the work; a rig that has a drilling sound of its own keeps the game's drill dust but not the game's drill sound.
- **Under the water, only your own crew hears their boat**: settling, lifting off, the hull's creaks, the air scrubber, the laboratory and a contact play only for the player's boats, so they never give a hidden enemy boat away. Diving and surfacing are seen anyway and play for any boat.
- For modders: PhobosVehicleSoundsExtension on a VehicleDef names a vehicle's work sounds by key, each with an optional upgrade node for a take that plays only while that upgrade is fitted (the first that applies plays). The keys the comps use are listed on the class. VehicleWorkSounds plays them, and SoundsElsewhere tells whether another active mod already sounds something, so a sound of ours can stand down rather than double it.

### Compatibility and limits

- A sound only plays when a VehicleDef names one, so other mods' vehicles running our systems stay as quiet in their work as before.
- The sonar ping and the spotted ping never sound twice at once: both are the same sound, and the game plays one copy of a sound started in the same moment (this corrects a note in 0.81.0).

### Save compatibility

- Safe on an existing save: nothing new is saved. Loops pick up again from the vehicle's state after a load.

## [0.81.0] - 2026-11-11 - Draft

Sonar for any boat in the water (owner, 11 November 2026: your own ping finds everything in range but gives your boat away; an enemy's ping is heard, with its bearing, even without sonar of your own).

### Added

- **An active sonar set** for any vehicle in the water, fitted through its upgrades: a Sonar ping button. A ping finds everything hostile in the water within reach, moving or keeping still, and every boat under the water however quiet, though one resting on the bottom only from half as far. Boats it finds are followed, as when spotted. A message says how many were found and where; for a few seconds the ring it reached and a line to each find show while the boat is selected.
- **Every ping gives its boat away**: a boat under the water is followed for a minute after it pings, and anyone in the water hears the ping from twice its reach. The player's boats are told the direction it came from, with or without a set of their own.
- **Boats of other factions use their sets too**: one under the water pings now and then while something hostile to it is within reach, so a hunting boat can be heard coming.
- A new stat, sonar range, fed by the set's own part, so damage there shortens it. The set needs someone awake aboard, and 30 seconds between pings.
- For modders: CompProperties_PhobosSonar (cooldown, reach for a boat on the bottom, how far the ping is heard, how long it gives a boat away, the chance another crew pings, its sound and button picture), the stat Phobos_SonarRange, the game-free SonarRule, and CompassText for any sensor that names a direction.

### Changed

- The listening array names directions through the same shared helper as the sonar; what it says is unchanged.

### Compatibility and limits

- Sonar does not lift the fog of war: a line into the fog gives a direction only. It finds only what is hostile to the boat, and nothing on the world map.
- Its sound is the same ping as being spotted, and both can play together when a boat that was not yet followed pings while under.

### Save compatibility

- Safe on an existing save: nothing new is saved. After a load the set is ready again and a boat is no longer given away.

## [0.79.1] - 2026-11-11 - Draft

Pictures of their own for things that borrowed another's (owner, 11 November 2026: picked from the presentation record's batch A).

### Changed

- The Diagnose button shows a clipboard and magnifying glass instead of the tuning rig.
- The jump-start button from a caravan shows a pair of jump leads instead of the kit or booster pack; its label still says which is used.
- The tyre set, brake pad set, engine service kit and drive belt each have a picture of their own instead of another part's.
- The vehicle parts storage category has an icon of its own, a gear and spanner.

### Compatibility and limits

- The pictures were made with OpenAI's image model and picked by the owner; each one's record sits beside it. The diagnosis letter keeps the game's own letter picture.

### Save compatibility

- Safe on an existing save: only pictures change.

## [0.79.0] - 2026-11-11 - Draft

The vehicle screens show more at a glance (owner, 11 November 2026: two or three slices from the presentation record while they slept).

### Added

- **The Health tab shows the damage sheet**: the vehicle's picture seen from above, with every hurt part's cells tinted green, amber or red, in its own column on the left. Hover the picture and the part's row lights, and the part lights on the vehicle on the map, as hovering its row already did; hover a row and its cells are outlined on the picture. The tab is wider to make room (910 pixels on a map, 1080 on the world map's tab); a narrower tab leaves the picture out.
- **The fleet board shows each vehicle's picture** beside its name, its fuel and its worst part as small gauges (fuel amber below a quarter of a tank), and its state as the dashboard's check-engine lamp, green, amber or red. The row's tooltip says what the lamp means.
- **A small line of the last day under each Dashboard gauge**, for those who read figures (Operator and Engineer): a climbing coolant or a falling battery is seen before its gauge turns red. It shows the trend only; its tooltip points to the Systems tab's full graph. A gauge that shows what is left (tread) has its line the same way up.
- For modders: PhobosWidgets.Sparkline draws a bare line of a history ring, thinned to 48 averaged segments; VehiclePicture draws a vehicle Def's picture in any rect, facing north or as the Def likes to be shown.

### Compatibility and limits

- The pictures are Vehicle Framework's own, drawn through its interface for pictures; if that fails, the screens carry on without them and the log says so once. Thumbnails use each design's default paint, not a vehicle's own pattern.
- The fleet board's rows are taller (40 pixels instead of 28), so fewer fit without scrolling.
- The Dashboard tab is 18 pixels taller to fit the lines.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.78.0] - 2026-11-11 - Draft

A diagnosis becomes a report you can look at (owner, 11 November 2026: steps one and two of the presentation record, with its first graph and the damage sheet).

### Added

- **The diagnosis letter opens as a report window.** On the left, the vehicle's own picture seen from above with every hurt part's cells tinted by its health, green to amber to red, like a hire car's damage diagram; who looked it over and when, its rated power and its tunes; Jump to and Close. On the right, the parts worst first with a health bar each, the readings grouped under their system with the dashboard's warning pictures and colours, and the faults. Hover a part's row and its cells are outlined on the picture; hover the picture and the part's row lights.
- **The last day of the gauges** in the report, for those who read figures (Operator and Engineer display modes): one graph of the temperatures, in your temperature unit, and one of the levels as their gauges read them, each line in its own colour with a small legend. It shows how the vehicle was treated, not only where it stands now.
- The report is taken once, when the mechanic finishes, and saved with the letter, so opening it again later (from the letter stack or the archive) shows what was found on the day.
- For modders: PhobosWidgets.HistoryGraphs draws several lines over the same hours on one graph; Letter_PhobosReport and the LetterDef PhobosVehicleSystems_DiagnosisReport carry a saved report to a window of its own.

### Changed

- **The letter's text is coloured as the tabs are**: section titles in the game's heading colour, each part's health by its share, a reading's stage and a fault amber or red by how bad it is, and readings listed under their system's name. In the Plain display mode it stays words only, as before.

### Compatibility and limits

- The picture is Vehicle Framework's own, drawn through its interface for pictures; if that ever fails, the report shows the tinted cells without the picture and writes one warning to the log. Where a part's cells sit on the picture is worked out from the vehicle's size and drawn size, so a vehicle drawn much larger than its footprint, or off-centre, may show its cells slightly off. Not yet seen in game.
- Graphs need a day's recording to fill: a vehicle diagnosed soon after loading an older save shows a short line, or none.
- No new pictures yet: the letter keeps the game's own letter picture. The batch of new button and item pictures waits for the owner's picks.

### Save compatibility

- Safe on an existing save. Diagnosis letters received before this version open as before, as text. Going back to an older version with a report letter in the save would most likely drop that letter with an error. - 2026-11-11 - Draft

A tidier diagnosis. **Diagnose tested in game by the owner, 11 November 2026, on 0.73.0 to 0.77.0: the letter arrives and lists every part and reading.**

### Fixed

- **A diagnosis no longer lists the systems' inner workings as readings.** Its letter showed "Fuel: 0%" (the switch for fuel thickening in the cold, not the tank), "Night heater: 0" twice, "Fire: 0%" and "Ground: 0". Hidden readings now appear only when they have something to say, such as "enough to start".

### Save compatibility

- Safe on an existing save.

## [0.76.0] - 2026-11-11 - Draft

Engine sounds that follow the engine (owner, 10 and 11 November 2026).

### Added

- **An engine sound that follows rpm and load**, for any vehicle whose Def names one: an idling loop and a labouring loop, blended by the engine's load (accessories included, and a rig working while parked), and pitched by its rpm, so it rises as it revs and drops at each gear change. Readings glide rather than jump. Played by our systems instead of a Vehicle Framework event loop, which nothing can change while it plays; the game maps the values onto pitch and volume every frame, as its own wind turbine maps its output. D'thorga Vehicles' seven vehicles use it.
- For modders: PhobosEngineSoundExtension on a vehicle's Def (idleSound, loadSound, the pitch range, fallback engine speeds, and silentWhileWorking for a vehicle whose work has its own running sound); each loop's SoundDef maps PhobosEnginePitch and PhobosEngineLoad; SustainedSound.SetParam sets any mapped value.

### Compatibility and limits

- Only vehicles whose Def names an engine sound use it: other mods' vehicles keep their authors' engine sounds. Pitch runs from 0.9 at idle to 1.35 at rated speed (authored), as a loop pitched further starts to sound like tape played fast. Not yet heard in game.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.77.0] - 2026-11-11 - Draft

The tuning rig reaches aircraft, and gear taken off at a protective-gear line is no longer forbidden (owner's reports, 11 November 2026).

### Fixed

- **Gear a colonist takes off on the way out of a radiation controlled area (or any protective-gear line) is no longer forbidden.** The game's own job for taking clothes off drops them forbidden unless it hauls them itself, so every suit lay forbidden where it was dropped and no hauler would touch it. It is now freed as soon as it is down, and haulers put it away as with anything else. It is not hauled by the colonist who wore it, who could otherwise carry it back across the line to a store inside.

### Changed

- **A tuning rig reaches further, and reaches aircraft.** It counts a vehicle within 5 cells of its edge (it was 3), measured to the vehicle as it is drawn, wings and rotor included, not only the cells it stands on. A helicopter is drawn far wider than its body, so a rig placed clear of the rotor was always out of reach. This applies to tunes, grade changes, diagnoses and the better fit of new parts.

### Balance

- The 5 cells are authored.

### Save compatibility

- Safe on an existing save.

## [0.75.0] - 2026-11-10 - Draft

The vehicle systems' sounds: the generic library (owner, 10 November 2026).

### Added

- **Vehicles now sound like what is happening to them**, on any vehicle running our systems: a **tyre bursting** when one fails, **coolant boiling** while it boils, an **engine knocking** while the oil pressure is gone and it runs (a diesel or a petrol knock), **worn brakes squealing** as they stop, the **air compressor** charging after each stop on air brakes, a boiler's **safety valve** blowing off, a traction battery **venting** in a runaway, the **fuel nozzle** when refuelled (by a pawn or a depot bay), and a soft sound for **cargo** put aboard or taken off.
- **Turning the key on the dashboard when it will not start** sounds like why: solenoid clicks for a flat battery or a dead starter, a crank that dies for a fuel fault (diesel or petrol).
- **A soft warning chime** when a red lamp lights on one of your vehicles, once, at most one every ten seconds a vehicle. Amber lamps stay silent.
- **The jump-start kit and the booster pack** clamp on audibly.
- **The dashboard's switches click**, as their buttons already did.
- **Setting: Vehicle system sounds on other mods' vehicles too** (on), in D'thorga Framework's settings, below D'thorga sounds volume. Off: only D'thorga's own vehicles play these. Other mods' engines, doors and weapons always keep their authors' sounds.
- For modders: Effect_Sound and Effect_SoundLoop name a sound in any stage or event, with a petrol take and an engine-running condition; Effect_RefuseDraft and Effect_Breakdown take an optional sound; an engine's fuel (diesel or petrol) in its drivetrain; a stage's Severe rule, shared by the red lamp and the chime.

### Changed

- The light petrol drivetrain now says it burns petrol; nothing but its sounds reads it yet.

### Compatibility and limits

- All the sounds were made with generative AI (Stable Audio 3 Small SFX, run on the owner's PC), taken from the agent's measured shortlist by the owner, and levelled against comparable game sounds; the records beside the sound files say how. A failed start sounds only from the dashboard's key: Vehicle Framework greys its own button out instead. A one-shot sound waits ten seconds after a vehicle spawns or a save loads, so a save with a burst tyre does not replay the burst. Not yet heard in game.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.74.1] - 2026-11-10 - Draft

The inspection pit's own picture.

### Changed

- The inspection pit has its own picture, the owner's pick of two (a concrete pit with steps, a drain, a work lamp and a parts lift), in place of the depot bay's borrowed one.

### Save compatibility

- Safe on an existing save.

## [0.74.0] - 2026-11-10 - Draft

Service kits (owner, 10 November 2026).

### Added

- **Four service kits made at the vehicle parts bench**: a tyre set, a brake pad set, an engine service kit and a drive belt, each from exactly what its service took before. A vehicle's new tyres or tracks, new brakes and engine service now need the kit loaded aboard, and a snapped drive belt needs a new belt. Caravans carry kits; the colony keeps a stock.
- **This colony: services take raw materials instead of kits** (vehicle systems settings, shown while a game is running, saved with the colony). On, services take the steel, components and chemfuel the kits are made of, as before. A colony begun before kits existed starts with it on, so nothing already due is held up; a new colony starts with it off.
- The depot bay's shelf takes the four kits by default.

### Balance

- The kits cost exactly the materials their services took before; making them takes a crafter's work (Crafting 3) at the parts bench. Work, mass and value are authored.

### Save compatibility

- Safe on an existing save: it loads with raw materials still accepted. Switch it off in the settings once you have kits.

### Compatibility and limits

- The kits' pictures are our other parts', placeholders.
- Traders do not stock kits yet; they can be sold to them.
- An electric vehicle's motor service has no kit and takes its component as before.

## [0.73.0] - 2026-11-10 - Draft

Deeper vehicle chains and a tuning rig that does a job (owner, 10 November 2026).

### Added

- **Hydraulic work runs on its fluid.** The drill rig, the survey truck and the tipper now carry hydraulics: a hit on their lines bleeds the fluid, and drilling, surveying and tipping slow with it, then stop with a message saying why. A mechanic's hydraulic top-up brings them back.
- **A drive belt** on every land vehicle with liquid cooling. It turns the water pump and the alternator, so a worn or snapped belt makes the engine run hot and the battery stop charging together. It can snap on its own now and then, more often when the service is overdue. A new one is 4 chemfuel.
- **Worn tyres lose grip**: worn tread holds less in mud and soft sand, so a worn truck bogs or spins sooner. On a road it hardly shows.
- **Diagnose** (a button on any vehicle once you have a tuning rig): a mechanic looks the vehicle over at a working rig and a letter reports every part, its grade and fitting, the tunes, every reading and every fault. Worth doing to a captured or bought vehicle.
- **Parts fitted at the tuning rig are fitted properly**: a destroyed part replaced within reach of a working rig comes back at 60% health instead of 25%, for less work. Replacing parts in the field works as before.
- **Inspection pit** (motor pool tab): placed beside the vehicle parts bench, it makes the bench work 15% faster. Its picture is a placeholder.

### Balance

- All new figures are authored for play: the hydraulics stop below a fifth of their supply; the belt snaps on average every 4,000 running hours when fresh, 1,500 when a service is due and 400 when it is overdue; grip falls to 0.85 at worn tread, 0.7 worn through and 0.5 bald; a diagnosis is 1,500 ticks of work; a part at the rig comes back at 60% for 0.7 of the work; the pit gives 15%.

### Save compatibility

- Safe on an existing save. Existing drill rigs, survey trucks and tippers gain hydraulics with full fluid; land vehicles gain a drive belt in good order; the survey truck gains a set of hydraulic lines. A diagnosis asked for is saved with the vehicle.

### Compatibility and limits

- Boats have no drive belt yet.
- The hydraulic pace follows the fluid only; a damaged pump already slows the work through the vehicle's own work rate.
- The shared helper for health words moved; the Health tab reads the same.

## [0.72.1] - 2026-11-10 - Draft

A protective-gear line no longer stalls the game (owner's report, 10 November 2026, with the profiler). **The owner's profiler shows the stall gone.**

### Fixed

- **A colonist stopped at a protective-gear line stalled the whole game.** When a colonist with no gear in reach was turned back, their job ended and the game searched for their next one at once, inside the step itself; the colonist was left mid-step, so the same step was tried, refused and re-planned every tick, at tens of milliseconds a tick, for as long as their route led through the area. The owner's profiler charged 38% of every frame to it. Now a turned-back colonist whose route only crosses the area stops short and waits a few seconds before looking for other work, as a colonist does when a path fails, and the pawn is stopped properly whenever a line ends or interrupts their job.
- **A colonist sent for gear three times in an hour who is still unprotected at the line is turned back**, so gear that will not go on cannot keep them fetching it.

### Compatibility and limits

- Only pawns the player controls are ever checked at a line; pawns of other factions, and every pawn on a map without a line, cost a field read, as before.
- Checked by the owner in game with the profiler on the same colony: D'thorga Medical's patches fell from 38% of every frame to 0.14%, and the step patch no longer shows among the costly ones.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.72.0] - 2026-11-10 - Draft

A listening array for vehicles in the water, and diving puts out a fire (owner, 10 November 2026).

### Added

- **Listening array** for any vehicle in the water that has one fitted. It quietly hears hostile movement: in the water across its whole range, on land across half of it, and other boats under the water by their noise. It hears half as far on the move, and only as well as the best ears aboard among those awake.
- Its inspect line gives how many are moving, and the nearest one's distance and compass bearing. On a boat that is under, it warns when the nearest is close enough to spot it.
- One message comes when movement is first heard, and again only after a quiet spell. While the vehicle is selected, a ring shows the range, with a line to each place it heard something. A line into the fog gives a bearing and lifts no fog.
- **A boat under the water that is heard is spotted**, as if seen, so it shows as a dark shape and can be fired on. It makes no sound itself and never gives its own boat away.
- **Diving puts out a fire**: once a burning submersible is fully under, the fire on it goes out, and the player is told.
- For modders: a listening range stat to put in a vehicle's stats and its array part's categories, the listening comp, and a helper that puts out the fires burning on any thing.

### Compatibility and limits

- Every figure is authored for play: a hydrophone's real range depends on the sea and the sound, and real hydrophones hear little from land. It hears nothing on the world map, works on the surface too, and does not hear neutral or friendly movement. Crews with no hearing, such as mechanoids, cannot listen.

### Save compatibility

- Safe on an existing save: nothing new is saved.

## [0.71.0] - 2026-11-10 - Draft

The first D'thorga sounds, and one volume setting for them all (owner, 10 November 2026).

### Added

- **A switch click** on vehicles' physical switches: lights, heaters and other electrical loads, the rig's overdrive and the survey truck's long-range mode. A switch turned off clicks a little lower. Orders and requests, such as asking for a service, keep the game's own tick.
- **Setting: D'thorga sounds volume** (100%), in D'thorga Framework's settings, after the gas source choices. It scales every D'thorga sound, in every D'thorga mod, from silent (0%) to half as loud again (150%), at once. At 100% each sound sits at the level of a comparable sound of the game's own, and the game's volume sliders still apply on top.
- For modders: a mod extension that puts a SoundDef under the volume setting, a helper that plays a loop while a condition holds, a call that gives a toggle the switch click, and two new fields: a running sound for the generator truck and a spotted sound for submersibles.

### Compatibility and limits

- The click was made with generative AI (Stable Audio 3 Small SFX, run on the owner's PC) and picked by the owner, then levelled against the game's own toggle tick; the record beside the sound file says how. Not yet heard in game.

### Save compatibility

- Safe on an existing save: nothing new is saved, and the setting lives with the mod's other settings.

## [0.70.0] - 2026-11-10 - Draft

The last vehicle crosslinks and a protection alert, in one batch (owner, 10 November 2026).

### Added

- **Cold oil makes a hard start**: a cold engine's thick oil takes more of the battery to turn, so starting power falls with the oil's temperature and a cold start drains more. The wear of a cold start now follows the oil too, so it counts on air-cooled and jet engines as well.
- **Block heater** (Fittings and tunes, vehicle electrics research): parked beside a powered building with the engine off, it keeps the engine warm, so cold mornings start easily and the cab heater works at once. 15 steel and 2 components.
- **Accessories load the engine**: lights, heaters and climate control take power from the engine through the alternator, so the engine runs a little warmer for them, and burns a little more when fuel follows engine load. A light truck's lights and heater cost about 1% of its engine.
- **Rough ground wears tyres and tracks**: up to three times as fast in mud, marsh, soft sand or deep snow as on a road, and the running gear slowly loses health there. Roads save repairs.
- **Settings: Accessories load the engine** (on) **and Rough ground wears tyres and suspension** (on), in D'thorga Framework's settings, vehicle systems, below Low oil calls for a service.
- **Alert: Unprotected behind the line.** Lists the colony's people, animals, prisoners, slaves and guests standing behind a protective-gear line, such as a radiation controlled area, without enough protection; clicking it jumps to them. Animals, prisoners, guests and drafted colonists cross the line as they are, so this is how you find them.
- For modders: an input reading the ground's path cost under a vehicle, and a voltage figure on the electrical system.

### Fixed

- The night heater pulled a hot engine just parked toward 40 degrees C faster than it would cool by itself. Both heaters now have a thermostat, full below 35 degrees C and off at 40.

### Balance

- All new figures are authored for play: 60% starting power from oil at -20 degrees C, an alternator efficiency of 0.6, tread wear 1.2 times on soil, 2.5 in mud and 3 at worst, 1% of the running gear's health an hour on the roughest ground, and the block heater's cost.

### Save compatibility

- Safe on an existing save: nothing new is saved.

### Compatibility and limits

- Accessories change fuel only with the setting fuel use that follows engine load on; otherwise they cost heat alone. Vehicles whose engine power is unknown to the drivetrain are not charged.
- Shore power for the block heater is free from the grid, as battery charging there already is: a gameplay simplification.
- No vehicle has a separate suspension part, so rough ground wears the wheels or tracks part.
- The cost of links 5 and 6 per vehicle has not been measured in game; both run in the occasional update, never every tick.

## [0.69.0] - 2026-11-10 - Draft

A burning vehicle cooks its systems (owner, 10 November 2026: crosslink 4).

### Added

- **Fire on a vehicle heats the engine's coolant and cooks its radiator.** A fire put out within an in-game hour leaves the engine hot but undamaged, with a radiator to repair; one left to burn for about two hours boils the engine over.
- **Fire heats the cab**: within the hour it is stifling, and the crew suffer as they would.
- **Fire heats an electric vehicle's battery pack**: warm after an hour, and in thermal runaway after about three.
- **Fire heats the oil of an engine with no coolant**, such as a jet's turbine, so an aircraft that flew on fire lands with hot oil.
- A hull under water does not burn.
- For modders: a new input reads how fiercely the vehicle burns, and a new condition asks whether the vehicle has a quantity at all.

### Balance

- All new figures are authored for play: fire heat of 180 degrees an hour into coolant, 80 into the cab, 60 into a turbine's oil and 30 into a battery pack at full size, and half the radiator's health an hour while it burns. Heat alone could not tell a short fire from a long one, so the cooking radiator is what makes a long fire worse.

### Save compatibility

- Safe on an existing save: nothing new is saved.

### Compatibility and limits

- Only fires attached to the vehicle count; a vehicle parked beside a fire warms only through the air around it, as before.

## [0.68.0] - 2026-11-10 - Draft

A worn engine shows its wear (owner, 10 November 2026: crosslink 3).

### Added

- **A worn engine burns more oil**: up to twice as much at 40% health and below, so you can read a tired engine from its oil before it fails.
- **A worn engine runs warmer**: up to a fifth more heat into its coolant, enough to show "running hot" when worked hard on a hot day.
- **Setting: Low oil calls for a service** (on by default; D'thorga Framework's settings, vehicle systems, beside the night heater). An engine's service falls due as soon as its oil is below 60%, so a mechanic tops it up, and a worn engine is serviced sooner. Off: burned oil only lowers the level until the next service.
- For modders: a service can name further reasons it falls due (a list on the service, each a quantity of any system with an optional setting), and a new input reads a part's health rather than its efficiency.

### Changed

- The night heater setting's description now says it warms the engine too (the change came in 0.67.0).

### Balance

- All new figures are authored for play: twice the oil burn and a fifth more heat at 40% engine health, and the 60% oil line. A quarter more heat was tried first and reached "overheating" on a 35 degree day in the rule tests, so it was cut.

### Save compatibility

- Safe on an existing save: nothing new is saved. A vehicle already below 60% oil asks for a service at the first look.

### Compatibility and limits

- A leaking cracked sump also brings its vehicle back for a service whenever the oil falls below 60%, which costs a service's supplies each time until the sump is repaired.

## [0.67.0] - 2026-11-10 - Draft

Vehicle systems talk to each other more (owner, 10 November 2026: crosslinks 1, 2 and 8).

### Added

- **The night heater keeps the engine warm too**, on every vehicle with liquid cooling, open or closed. Through a night's camp the coolant stays above 20 degrees C down to about -40 outside, so the morning start no longer wears the engine. The oil warms with it. Its fuel is burned once, as before.
- **The cab heater runs off the engine's heat.** It gives no warmth until the engine has warmed up (from 30 degrees C coolant, full at 60), none once the coolant is gone, and less with a damaged water pump. Climate control heats the same way. Electric vehicles, steam locomotives and jet aircraft keep their heaters as before.

### Fixed

- A vehicle system switched off in the mod settings went on lending its last readings to the others, and went on applying its last stage: a cab system switched off while its night heater burned kept burning fuel. Both now stop with it.

### Balance

- All new figures are authored for play: the engine heater pulls the coolant toward 40 degrees C at 2 an hour, and the heater core works from 30 to 60 degrees C coolant.

### Save compatibility

- Safe on an existing save: nothing new is saved.

### Compatibility and limits

- An air-cooled engine has no coolant in the systems and is not warmed by the night heater.
- The night heater still runs only at a caravan's night camp, with its setting on. A block heater for vehicles parked at home is proposed, not built.

## [0.66.3] - 2026-11-10 - Draft

A fix from the owner's test.

### Fixed

- **The dev action "Vehicle systems: hit a part" now hits.** It looked for the part's cells in a list that is empty for most parts, so it skipped every vehicle without a word. Each part now offers two hits: straight onto the part, which always takes health off, and as a shot at the part's cells, which goes the way gunfire does and may be stopped by armour or an outer part. Each hit says on screen and in the log what it did, including when the part was untouched. Dev mode only.

### Compatibility and limits

- **Tested in game by the owner, 10 November 2026, on 0.66.2:** a damaged oil pump wears the engine down over time, and a damaged gearbox slows the vehicle.

## [0.66.2] - 2026-11-10 - Draft

Storage categories (owner, 10 November 2026).

### Changed

- Vehicle parts, kits, booster packs and jump-start kits have a storage category of their own, **vehicle parts**, inside Manufactured, so a shelf can be set for them in one click. Its icon borrows the engine assembly's picture for now.

### Save compatibility

- Safe on an existing save: shelves and stockpiles keep accepting exactly what they did, because a storage filter remembers items, not categories. A new shelf set to the parent category takes these too.

## [0.66.1] - 2026-11-10 - Draft

A fix from the owner's test.

### Fixed

- **The dev menu no longer throws an error on "Vehicle systems: hit a part"**, nor on setting a quantity, giving a part condition, toggling a load or spawning a submersible. The game builds such a menu once, the first time it is opened, so opened with nothing selected it had nothing in it and failed, and opened with one vehicle selected it kept that vehicle's parts for every later one. Each now offers its choices for whatever is selected at the moment of the click, and says to select a vehicle when nothing suitable is. Dev mode only.

## [0.66.0] - 2026-11-10 - Draft

Research that can only be done aboard (owner, 10 November 2026).

### Added

- Research projects can be marked as aboard-only. Choosing one in the research window gives it a slot of its own: the benches carry on with the colony's project, and scientists seated in a laboratory aboard a vehicle work on the aboard-only one. The research window shows both in progress, and either can be stopped there. A laboratory too basic for the aboard-only project helps with the colony's project instead. Research done this way counts exactly as the game counts research at a bench: the storyteller's research speed, the project's cost for the colony's tech level, and each scientist's record.

### Save compatibility

- Safe to add mid-game. The save gains the chosen aboard-only project, if any. If the framework is removed, that choice is forgotten; progress already made stays with the project.

### Compatibility and limits

- Vanilla Gravship Expanded patches the same three research methods for its own gravship projects; each acts only on projects it has marked, so they should leave each other alone.
- With Nice Research Tab, an aboard-only project at the head of its queue holds that queue until it is finished, because the queue waits on whatever counts as current. Choose aboard-only projects directly rather than queueing them ahead of others. Read from its code.
- A colony with no research bench at all cannot choose any project in the research window, aboard-only ones included.

## [0.65.0] - 2026-11-10 - Draft

Laboratories carried by vehicles, for the Seabed Crawler's research vessel (owner, 10 November 2026).

### Added

- A laboratory any vehicle can carry. Colonists in its scientist's seats who can do research, have an Intellectual skill of 7 or more and are on a work shift carry on the colony's current project, as at a bench: their research speed times the laboratory's, and half that while the vehicle moves. They learn at a bench's rate either way. It works on a map and in a caravan on the world map. A basic laboratory takes any project that needs no particular bench; an advanced one would also stand in for a hi-tech bench. The vehicle's inspect panel says who is at work and on what, or why nobody is.
- Two vehicle stats for it, laboratory speed and laboratory grade, shown only on vehicles that have them.

### Save compatibility

- Safe to add mid-game. The laboratory saves nothing of its own; the seats are saved by Vehicle Framework with the upgrade that adds them.

### Compatibility and limits

- Research only aboard, and projects that only a laboratory at sea can do, are not built yet. Research done aboard counts for the player's own vehicles only.

## [0.64.0] - 2026-11-10 - Draft

A colony mood file for the mood report, at the owner's yes of 10 November 2026.

### Added

- A new setting, Write a colony mood file at each save, on by default. At every save it writes every colonist's, slave's and prisoner's thoughts, as the game adds them up, with each one's mood and break thresholds, to PhobosSnapshots/ColonyMood.xml in the RimWorld user folder. A save holds only remembered thoughts; this lets the mood report name bedrooms, pain, cold and beliefs as well.

### Save compatibility

- Safe to add mid-game. The save gains one empty entry for the writer, as it holds the framework's other parts; removing the framework is as before. The file itself sits outside the save.

### Compatibility and limits

- Pawns away from a map (in caravans) are left out. If writing the file fails, one warning says so and the save goes ahead.

## [0.63.0] - 2026-11-10 - Draft

Protective-gear lines, for the owner's radiation control in D'thorga Medical.

### Added

- The dashboard's warning lights show pictures (a tyre, a battery, an oil can, a thermometer and the rest), lit in the warning's colour, where they showed a word before; the word is in the light's tooltip. The ignition button shows a key.
- Protective-gear lines for other mods to use: a kind of line names what protects (a stat worn gear raises) and how much is enough; a sign can close off the room it faces, and an area can be painted. Colonists about to cross without enough protection stop, fetch the fewest, nearest items that bring them up to it, put them on and carry on with what they were doing; on the way out they take that gear off just outside. With no gear in reach they turn back, say so once and keep clear for an hour. Drafted colonists cross as they are. Gear is judged by what it does, never by its name.

### Changed

- Vehicle buttons have painted icons in the game's look, picked by the owner, in place of the drawings made in code: service, headlights, the heaters and air conditioner, climate control, field fix, caravan repair, fittings, dive, surface, stay down, settle, the depot bay and station buttons, and the tanker's buttons, where the bulk order now shows a stack of silver coins beside the tank. The load switch keeps its drawing.
- The Workshop preview is a new picture, a mechanic at an open engine at dusk, with the name added by script, from the owner's picks of 10 November 2026. No change in play.

### Fixed

- **Nobody ever worked the vehicle parts bench**, whatever their skills: it had shipped without the work entry that sends colonists to a bench's bills. Its bills are now done under Smithing, like the machining table's. Reported by the owner.

### Save compatibility

- Safe to add to an existing save. Painted lines and the gear put on at a line are saved with the map; a kind of line whose mod is removed is forgotten at the next load.

### Compatibility and limits

- The core still needs no Harmony: D'thorga Medical's patches call it. Only a crossing is checked, so a colonist already inside unprotected stays so.

## [0.62.1] - 2026-11-10 - Draft

From the owner's test of the research tree.

### Fixed

- The message when an upgrade is waiting for research no longer capitalises the project's name in the middle of a sentence.

### Compatibility and limits

- **Tested in game by the owner, 10 November 2026:** an upgrade waiting for its research refuses and names the project (0.61.0).

## [0.62.0] - 2026-11-10 - Draft

For the Seabed Crawler, from the owner's go of 10 November 2026.

### Added

- Boats with bottoming gear can settle on the bottom: half the air and charge, far harder to find, and no moving until they lift off. Damaged gear refuses and says which part.
- A new figure for how quickly a crew's air turns stale, which an upgrade can lower.

### Save compatibility

- Safe to add. Nothing changes for a vehicle without the gear.

### Compatibility and limits

- Settling works on a map only, not for a caravan on the world map.

## [0.61.0] - 2026-11-10 - Draft

The research tree, at the owner's request (docs/development/research-tree.md). Every cost is authored, a gameplay choice to tune in play.

### Added

- A D'thorga research tab, with seven projects for vehicle parts, workshops and fittings. Vehicle parts, the parts bench, tuning rig, depot bay, booster packs, turbines and the fittings that had research now use them.
- With other mods active, some projects also ask for those mods' research.
- Research for our own vehicles' upgrades now counts. An upgrade still waiting for its research says which project it needs. Other authors' vehicles are unchanged.

### Save compatibility

- Safe on an existing save. The first time a colony loads this version, each new project is finished for free if the research it replaces was already done, so you keep everything you could build. This happens once per project. Upgrades already fitted or under way stay.
- If this mod is removed, the first load logs a one-time error for each of its research projects, and the next save is clean.

### Compatibility and limits

- Another mod that rearranges the research screen may move these projects.

## [0.60.0] - 2026-11-10 - Draft

From the owner's decision on staying down (10 November 2026).

### Added

- A boat ordered to stay down can now be lost with all hands. Once nobody aboard can work it, the order cannot be changed, the boat will not come up by itself, and a letter says so.

### Changed

- Stay down no longer lets a crew that passes out bring the boat up: they die there. A boat without the order still comes up by itself when it loses everyone who can work it.

### Save compatibility

- Safe to add. The new saved value has a default.

### Compatibility and limits

- Nothing can raise a lost boat yet. Equipment for recovering one is planned.

## [0.59.0] - 2026-11-10 - Draft

From the owner's answers on submarines (10 November 2026).

### Added

- Being found: a boat under the water can now be spotted by anyone hostile who is near, awake and has a clear line to it. Moving makes that easier; fog, rain and darkness make it harder. A boat seen going down is followed under, and a blast that hurts it gives it away.
- A spotted boat shows as a dark shape and can be aimed at by anyone whose weapon can reach it. Unspotted, it shows nothing, except a faint mark at the middle of a boat of yours so that you can find it. Watchers lose it about 30 seconds after they last spotted it, and you are told both ways.
- Stay down: a button that keeps a boat under after its air and charge run out, off by default. The crew then breathes stale air, a new condition that gets steadily worse and clears in fresh air. If nobody aboard can work the boat, it comes up by itself.
- A design can now choose to dive in chest-deep water and, on the world map, in rivers, as a midget boat would.
- For testing, in dev mode: an action that has a selected submersible spotted at once.

### Changed

- A boat now comes up by itself if it loses everyone who can work it, whatever else is happening.

### Save compatibility

- Safe to add. The new saved values have defaults, and no existing vehicle has the comp except the test hull.

### Compatibility and limits

- Watching applies only on a map; a caravan under the water is still simply out of reach. Combat Extended's guns are judged by their default shell, not the one loaded. A hostile boat, when there is one, could still be clicked while unseen.

## [0.58.0] - 2026-11-09 - Draft

From the owner's request for a framework for submarines (9 November 2026).

### Added

- Submersibles: any boat can be made to dive with one comp and two stats in its XML. A boat over deep water can dive and surface with a short delay, and says why when it will not.
- Under the water a boat is drawn as a dark shape, nothing picks it as a target, only explosions reach it and at half strength by default, most of its guns hold fire, and nobody can get out.
- A reserve of air and charge runs down while under, three times as fast on the move by default, and refills on the surface. A boat that runs out, reaches shallow water or has its ballast or pressure hull badly damaged comes up and says why.
- A caravan made up wholly of submersibles can dive as one over water tiles, and is then no target for ambushes, demands or meetings.
- For testing, in dev mode: an action that places a crewed submersible on the map and one that nearly empties its reserve.

### Save compatibility

- Safe to add to an existing save. Nothing changes for a vehicle without the new comp, and no existing vehicle has it.

### Compatibility and limits

- A boat under the water still claims its cells and leaves a wake, fuel burns as usual, and a submerged caravan is not stopped from visiting a settlement.

## [0.57.1] - 2026-11-09 - Draft

From the owner's Harrier, which came down on fire short of home.

### Fixed

- A holed fuel tank goes on leaking for the whole of a flight, at the rate its damage sets, so it can run an aircraft dry before it gets home. Before, the leak and the vehicle's systems stopped partway through a flight, up to six in-game hours after take-off.

### Save compatibility

- Safe on an existing save. An aircraft already asleep in flight when you load stays that way until it lands.

## [0.57.0] - 2026-11-09 - Draft

From the owner's rule of 9 November 2026: anything that takes water or piping has its own pipes beneath it.

### Added

- A parked vehicle that takes on water joins any plumbing it stands on or against, across its whole footprint, so a pipe touching any side connects and a run passes under it. It takes those pipes with it when it drives off, as a gravship does. A tanker or a rig does the same with the pipes of a fluid it carries or pumps.
- For modders: a comp that gives any building its own plumbing beneath it, and a shared piece that keeps track of what a thing has laid.

### Save compatibility

- Safe on an existing save, which converts by itself at the next load. Pipes already there are left alone. If this mod is removed later, what it laid stays as ordinary hidden pipe.

## [0.56.0] - 2026-11-09 - Draft

From the owner's idea of a dashboard to interact with (9 November 2026).

### Added

- The Dashboard has an engine key that starts and stops the engine, and carries the vehicle's own working buttons (set up, pack up, overdrive and the like).
- A check-engine warning under half engine health, red under a quarter.
- Any warning can show as a tinted picture and open the Systems tab when clicked. The pictures are not made yet, so warnings still show in words and the key uses the plain switch picture.

### Save compatibility

- Safe on an existing save.

## [0.55.0] - 2026-11-09 - Draft

From the owner's request to refresh every vehicle's parts (9 November 2026). The figures are authored.

### Added

- Every combustion land vehicle gets a water pump, whose damage leaves the radiator less coolant to cool and spills some.
- Every combustion vehicle gets a fuel pump. A damaged one costs a quarter of its speed, and a ruined one will not let the engine start until it is repaired.

### Save compatibility

- Safe on an existing save: vehicles gain the two parts undamaged at the next load.

## [0.54.0] - 2026-11-09 - Draft

From the owner's question about the survey truck (9 November 2026).

### Changed

- A vehicle that is set up can have its engine started. It still cannot be driven until it packs up, and Go to bay says so. A vehicle no longer has to be switched off to set up or tip, only stopped.

### Fixed

- Working a vehicle hard while it stands now heats its engine as it should when the drivetrain model is on. Overdrive made no heat there, so its overheating cut-out could not trip.

### Balance

- With a driver holding the engine on, set-up work is charged only the fuel it burns above idling, so nothing pays twice.

### Save compatibility

- Safe on an existing save.

## [0.53.0] - 2026-11-09 - Draft

From the owner's screenshots of two shot-up raider vehicles (9 November 2026). The figures are authored, the owner agreed them.

### Added

- A cracked sump: a hit on an engine can leave it leaking oil, even parked, at one of three rates. A field patch slows it and a repair stops it.
- A new oil pressure stage: with nothing reaching the bearings a running engine seizes in about five hours, and says so.

### Fixed

- Six Vanilla Vehicles Expanded designs (Traveller, Bang Bus, Highwayman, Bunsen, Roadkill, Scytheman) treated a suspension or a gearbox as their engine, so hits on the real engine went unnoticed and overheating wore the wrong part. Parts we add around the engine now sit where the engine is.
- Another faction's vehicle no longer tells you to park it beside water for a top-up.

### Balance

- Hits on a radiator, an oil pump or an engine now cost coolant and oil by the share of the part's health lost, not by points, so big and small vehicles agree. A wrecked radiator empties the system; a wrecked engine and pump leave under a third of the oil.
- Boiling over now kills any engine in about seven hours, where a big one used to last days.

### Save compatibility

- Safe on an existing save. The six vehicles above find their real engine at the next load, and damage already taken stays as it is.

### Compatibility and limits

- Other factions' vehicles still do not evolve after a hit, to save time each tick: a raider's holed radiator shows the hit but does not go on draining, unless the full model is set for every faction.

## [0.52.0] - 2026-11-09 - Draft

### Added

- A setting for which picture a working truck's power point uses, the smaller socket by default. A matter of looks only.

### Changed

- The vehicle parts bench, tuning rig, depot bay, cable end, power point, vehicle parts, jump-start kit and booster pack have proper pictures, replacing the stand-ins drawn in code. Generated with OpenAI's image API, recorded beside the textures.

## [0.51.0] - 2026-11-09 - Draft

### Added

- A vehicle's parts can now swing out flat about a hinge when it sets up, each as its own picture, in step with the facing. Before it sets up it checks both sides for walls, buildings and other vehicles, uses the clearer one, and refuses with a reason if neither is clear, so a part does not draw through them. D'thorga Vehicles' survey truck is the first to use it. **Tested in game by the owner, 9 November 2026, on this version: the survey truck's boom works well.**

## [0.50.0] - 2026-11-09 - Draft

### Added

- Overdrive for working vehicles: a toggle, with its own icon, that runs the work faster for more fuel, full engine load and wear on the working parts, and stops itself before it wrecks one. D'thorga Vehicles' survey truck and drill rig are the first to use it.

## [0.49.1] - 2026-11-09 - Draft

### Balance

- A drill rig that drills faster than a deep drill now meets insects sooner in the same measure, so the risk for each portion of ore is the game's own (owner's decision). The deepchem head raises deepchem at ten times a pumpjack's pace.

## [0.49.0] - 2026-11-09 - Draft

### Added

- What a tipping truck needs: a button that tips a vehicle's whole cargo into a half-circle behind it. D'thorga Vehicles' tipper truck is the first to use it.

## [0.48.0] - 2026-11-09 - Draft

### Added

- Ways for other mods' tie-ins to add work to a drill rig and readouts to a survey truck, and the first two of them: Rimefeller oil wells and Dubs Bad Hygiene groundwater.

## [0.47.0] - 2026-11-09 - Draft

### Added

- What a drill rig needs to raise a liquid: a buffer on the rig, a way for a tanker to load from it and a way for a pipe to take from it. D'thorga Vehicles' deepchem head is the first to use them.

## [0.46.1] - 2026-11-09 - Draft

### Added

- A shared rule for which kind of ammunition a magazine may take, used by D'thorga Patches for the Harrier. Nothing changes in play from this alone.

## [0.46.0] - 2026-11-09 - Draft

### Added

- What working vehicles need: a shared job for a colonist to work a set-up vehicle, a power point that makes one a real load on a grid, and a medium diesel drivetrain. D'thorga Vehicles' survey truck and drill rig are the first to use them.
- While a survey truck is set up, placing a deep drill shows the ore it found, as with a ground-penetrating scanner.

### Changed

- A vehicle turning its engine for work with nobody driving now runs its alternator at the right speed. The generator set benefits too.
- The set-up code shared by the tanker and the generator set now also draws their set-up look and finds their fittings a clear cell. They should behave as before.

## [0.45.0] - 2026-11-09 - Draft

### Added

- A depot bay, on the motor pool tab: a home for one vehicle with a fuel tank and pump, a shelf for its parts and an outlined parking pad. A button on the vehicle sends it home, and it switches off when it arrives. On the pad it refuels with nobody attending, on chemfuel and while the bay has power, and mechanics need 70 percent of the usual work. It only moves when you tell it to.

### Save compatibility

- Safe to add to a running colony.

## [0.44.0] - 2026-11-09 - Draft

### Added

- What a generator vehicle needs: a cable end that puts its power on your grid, figures for output, reach and a battery buffer, and a road diesel-electric drivetrain. D'thorga Vehicles' generator set is the first to use them.

### Changed

- The bulk tanker's set-up code is now shared with other vehicles that set up. It should behave exactly as before, and its saved state is unchanged.

## [0.43.0] - 2026-11-09 - Draft

### Added

- A new Architect tab, motor pool, beside the Vehicles tab, holding our stations and our vehicles.
- A vehicle parts bench (research Machining). Every vehicle part, jump-start kit and booster pack is now made there and only there, so they no longer lengthen the machining table's list. A bill already on a machining table goes on working until you remove it.
- A tuning rig (research Machining). A tune, or a change of grade on a working part, now waits until the vehicle is parked within 3 cells of a powered rig, and says so. The reach is outlined while you place or select it. Fittings and replacing a destroyed part need no rig. A setting, on by default, turns the rule off. The self-test checks that a tune waits.

### Save compatibility

- Safe to add to a running colony. A tune or refit already ordered waits for a rig until you build one or turn the setting off.

### Compatibility and limits

- The bench and rig pictures are stand-ins drawn in code.

## [0.42.1] - 2026-11-09 - Draft

### Changed

- The vehicle self-test, the cost measurement and the check after a load write to the log only when something is wrong. A passing result stays in its window, because the game's log puts a stack trace under every line and a routine result looked like a fault.

## [0.42.0] - 2026-11-09 - Draft

### Added

- A vehicle self-test for dev mode: reads every vehicle you have, then exercises fittings, tunes, part replacement and grades on a throwaway vehicle, and opens a pass or fail report. Every load in dev mode also checks your vehicles by itself. **Tested in game by the owner, 9 November 2026: 76 passed, 0 failed, 0 skipped.** That covers the service calls on a throwaway vehicle.
- A measurement for dev mode of what the vehicle model costs over an in-game hour or day, with a verdict against its budget. **Tested in game by the owner, 9 November 2026: within budget.**

## [0.41.1] - 2026-11-09 - Draft

### Fixed

- A room that merged with another or was split while gas was being added could keep its gas undiluted, or leave the cut-off half with none.
- A vent standing beside a room, but not opening into it, no longer drains that room as if open to the outdoors.
- After a large job finishes, the shared work queue no longer holds on to the game that queued it.

## [0.41.0] - 2026-11-09 - Draft

### Added

- Part grades. Salvaged parts are cheap, frail and fault-prone and cannot hold a fitting; heavy-duty parts cost more, take more punishment and shrug off faults. Choose one from the new Grade button in the Fittings and tunes window, for a destroyed part before it is replaced or as a refit of a working part, which uses up the old one.

### Balance

- Salvaged: 70 percent of the cost and health, faults from hits 1.5 times as bad. Heavy-duty: 175 percent of the cost, 130 percent of the health, faults from hits 0.6 times as bad, needs Machining and Construction 6. All authored, to be tuned in play.

### Save compatibility

- Safe to add to a running game. A part's grade is saved by part, and its health is put back after every load.

### Compatibility and limits

- A substitute part from another mod only ever stands in for a standard part.

## [0.40.5] - 2026-11-09 - Draft

### Fixed

- Loading a game within a session no longer keeps the previous game's vehicles in memory.

## [0.40.4] - 2026-11-09 - Draft

### Fixed

- A fitting or tune whose mod was removed could stop that vehicle loading, the same way the black map did: it is now dropped early enough.
- Cancelling an order, or losing its part, while a mechanic was working stood down every repair on that vehicle for a day, or finished another job on the first one's time. A job now does the work it set out to do, and stops quietly if that work has gone.
- Mechanoids were refused every fitting and tune: they now count at their fixed skill, as the game counts them.
- Engine heat from a turbocharger or a tune also heated the gearbox.
- Tunes and the turbocharger are no longer offered where they could do nothing or only cost: boats, aircraft, and gearing with no gears for it to change.
- Fittings are not offered for a system the vehicle does not have, such as a radiator fitting on a tank with no coolant.
- Long gearing now saves fuel and short gearing costs a little, where it had no effect on fuel by default.
- A fitting is lost with a part destroyed in a garage, and work on a part destroyed moments before it finished no longer uses up the materials.

## [0.40.3] - 2026-11-09 - Draft

### Fixed

- Taking more vehicles out of a garage than the caravan has free people to drive is refused and says why. Before, the whole convoy could not move until they were parked again.
- A tanker left set up with no tank by an earlier version is freed when the game loads.
- A damaged pump can move large containers again: a step smaller than one item moves one, where it used to report a full tank or nothing at all.
- The last of the room in a water tower now fills, where it used to read as full.
- Founding a garage checks that the convoy paying for it carries the cost. Another caravan on the tile could satisfy the check, and the convoy then paid only what it had.

### Balance

- A pump too slow to move one whole item in a step runs a little ahead of its rate: an authored simplification.

## [0.40.2] - 2026-11-09 - Draft

### Fixed

- Loading a save made before 0.40.0 left every vehicle unable to spawn, and the map black behind the interface: the fittings lists were null on an older save at the moment Vehicle Framework first asked for the vehicle's stats. Found by the owner in play, 9 November 2026. Do not save a game loaded on 0.40.0 or 0.40.1; load it again on 0.40.2 and it is whole. **Tested in game by the owner, 9 November 2026: the save loads and works again.**

## [0.40.1] - 2026-11-09 - Draft

### Fixed

- A garage could lose up to its whole founding cost from its repair stock when a lone caravan joined it: it is paid for once now, garages already built included.
- A tanker pumping into a pipe network lost its load when the only tanks with room were marked for transfer, and could gain a little when pumping from a net others were drawing on: it now counts what really moved.
- Taking the tank off a tanker that was set up left it unable to move, with no way to pack up.
- With two or more tankers in a caravan, only the first could be given a bulk order: each tanker now has its own buttons, named.
- A bulk order could fill a holed or burst tank and lose the load the moment it was paid for: it is refused now, as the pump refuses.
- A tank holding a fluid whose mod has been removed no longer breaks its menus, and a pump set going on an empty compartment says why it is not running.

## [0.40.0] - 2026-11-09 - Draft

### Added

- Fittings and tunes for vehicles, from any mod, through a new button on the Dashboard. A fitting goes on one part, one to a part, and is lost if that part is destroyed. The first set: uprated radiator, oil cooler, turbocharger, heavy-duty alternator, deep-cycle battery, heavy-duty springs and road tyres.
- Engine tunes (economy, balanced, power) and gearing (long, standard, short), set by a mechanic. Tunes apply to piston engines; gearing needs a gearbox.
- Demanding work names a minimum Construction skill: a mechanic below it is refused and told why, and one at or above it always succeeds.
- Vehicles of other factions may be found with a set of fittings and tunes suited to their tech level, and keep them if captured. A setting turns this off.

### Changed

- A caravan's repair button uses the best mechanic aboard.

### Fixed

- A tank's damage marks follow the health of their part. Vehicle Framework never reads a part requirement written on an overlay, so the tank now draws them itself.

### Balance

- Every figure for fittings and tunes is authored and is to be tuned in play. A 25 percent chance of a set on another faction's vehicle.

### Save compatibility

- Safe to add to a running game. Fittings and tunes are saved by part, and the uninstall sweep clears them.

### Compatibility and limits

- Part grades are designed and not built: they wait for a destroyed part to be seen being replaced correctly in game.
- Other factions' vehicles run the light model, so fittings that change stats act at once, and engine power and tunes only matter once a vehicle is captured.
- Long gearing cannot make a vehicle faster than it was built to go.

## [0.39.1] - 2026-11-09 - Draft

A watchdog on vehicle repairs, at the owner's request (9 November 2026): a long repair and a stuck one look alike.

### Added

- A mechanic whose work on a vehicle has got nowhere for an in-game hour now stops, and a message says so. Repairs to that vehicle wait a day before being tried again, and its inspect line says that is why. This covers services, fitting parts, field fixes and the ordinary free repair.

### Compatibility and limits

- A long repair that is making progress is never stopped, however long it takes. Only work that has stopped moving counts.
- The wait is not saved, so loading a game lets repairs try again at once.

## [0.39.0] - 2026-11-09 - Draft

The bulk order gets the game's own controls (owner, 9 November 2026).

### Changed

- A bulk order now opens a small window with the number box and arrows of the game's trade window, the live price and a Buy button, in place of three preset amounts.

## [0.38.1] - 2026-11-09 - Draft

Bugs found by reviewing the vehicle repair code before it was tested.

### Fixed

- A service or repair that needed more than about 2,000 ticks of a mechanic's time could never finish: the mechanic worked, stopped and started again for ever, and no supplies were used. This also affected existing services, such as a hot-section overhaul.
- Saving and loading while such a job was under way would have finished it at once.
- A vehicle worn only by overheating, low oil or a breakdown was not picked up for repair until something actually shot it.
- One part nobody had made stopped everything else a vehicle was waiting for from being hauled to it.
- A newly fitted part kept the old part's conditions. It now starts clean.
- A radiator repaired to full in a garage could keep leaking after a save and load.
- The request to patch leaks stayed on after the leaks had gone, so the next leak was patched unasked.
- Another faction's vehicle ran a full update when hit. It now counts the hit and nothing more, as the lighter model is meant to.
- A part that plays two roles counted a hit for only the first.
- A vehicle in a caravan or garage no longer says it is waiting for a patch nobody asked for.
- Shared logging core 1.0.1: a rare odd line could make the count of repeating messages throw.

### Compatibility and limits

- Our errors now go to the log under our own name, so the game's setting that pauses or opens the log on an error does not react to them. The line is still written.

## [0.38.0] - 2026-11-09 - Draft

Bulk buying, for D'thorga Vehicles 0.16.0 (owner, 9 November 2026). Design: docs/development/vehicle-bulk-tanker.md.

### Added

- A tanker in a caravan at a settlement can buy a fluid in bulk straight into its tank, a quarter, half or all of the room left, paying with the caravan's silver. The price is the game's own, with the caravan's best negotiator; what a settlement sells follows what its traders deal in.
- A settlement cannot sell the same fluid in bulk again for 15 days.

### Compatibility and limits

- It works beside the trade window and does not change it. It only buys, and only fluids that exist as items, so nothing is sold that travels only by pipe.

## [0.37.0] - 2026-11-09 - Draft

Tank compartments, for D'thorga Vehicles 0.15.0 (owner, 9 November 2026). Design: docs/development/vehicle-bulk-tanker.md.

### Added

- A tank can be divided into compartments, each with its own fluid. They share the tank's capacity equally and share its temperature. The pump serves one compartment at a time, chosen with a button.
- A new setting, on by default: a tank holds one kind of fluid until its compartment upgrades are fitted. Off, every liquid tank has its compartments free.
- Food is kept apart from everything else. A fluid counts as food if its item has a nutrition value; a modder can whitelist or blacklist any fluid in XML. The contents menu says why a choice is refused.

### Fixed

- A tank that leaked or vented dry no longer forgets what it held, so it still asks to be purged.
- A tanker leaving the map no longer keeps its hoses drawn.

## [0.36.0] - 2026-11-09 - Draft

What a badly damaged vehicle costs, and a parts framework of our own (owner, 9 November 2026). Design: docs/development/vehicle-health-design.md.

### Added

- A destroyed part now needs replacing before ordinary free repair can continue. The supplies are hauled to the vehicle's cargo and a mechanic fits them; the part comes back at a quarter of its health. Damaged parts are still mended free. A setting turns this off.
- Settings for the price: replacing an engine or transmission costs 100% of the whole part by default, any other part 50% of its materials. Either can be anywhere from nothing upward.
- Our own parts, which always exist: an engine assembly, a gas turbine assembly and a transmission, made at the machining table. Other mods' matching parts are accepted instead only where they make sense: a RimThunder engine by the vehicle's weight, Vanilla Vehicles Expanded's car parts only on car-sized vehicles.
- A danger clock on the Health tab: how long a leak or a short has before the level reaches the next bad stage, worked out from what the level is really doing.
- A badly warped cylinder head now needs its own job, with steel and components; a slightly warped one is still cleared by repairing the engine.
- Field fixes: a colonist can patch a leak or a short with a component, away from any base. The patch halves it, once, and never repairs the part. A button on the vehicle asks for it.
- In a caravan at a halt, a button per vehicle does these repairs, at once and from its own cargo.
- For modders, in XML: what each part role costs and which substitutes it takes, and conditions that need a job of their own or can be patched. The guide is docs/vehicle-systems-modding.md, Parts and repairs.
- Shared, in the core: Rules/CostShareRule and Rules/DangerClockRule (tested).

### Compatibility and limits

- Every player's vehicle from any mod is affected, and a vehicle whose engine is destroyed cannot move until it has a new one. Have parts made before you need them, or turn the setting off.
- The garage skips destroyed parts and charges nothing for them. It cannot fit new ones, so that vehicle has to go home first.
- The danger clock is an estimate, and says about.
- All the labels and every figure are agent-authored, held for the owner's review.

### Save compatibility

- Safe on a running colony. A part already destroyed in a saved game will now wait for supplies.

## [0.35.0] - 2026-11-09 - Draft

More that a tank's contents can do, for D'thorga Vehicles 0.13.0 (owner, 9 November 2026).

### Added

- A fluid can now detonate when its tank is hit, explode as something other than flame, reach further when it does, light itself when spilled, pollute the ground, and say what happened to it when its clock runs out. A blast has a cap, so one truck cannot erase the map.
- A tanker can pump out a Dubs Bad Hygiene septic tank.

### Fixed

- A tank of something moved in whole items could never be emptied once a leak left less than one item in it.

## [0.34.0] - 2026-11-08 - Draft

Bulk tanks on vehicles, for D'thorga Vehicles' bulk tanker (owner, 8 November 2026). Design: docs/development/vehicle-bulk-tanker.md.

### Added

- A bulk tank any vehicle can carry, with the tank fitted through the vehicle's upgrade tree. Anyone can add a fluid in XML: what tank it needs, its weight, whether it freezes, thickens, spoils or vents, and where it can be pumped.
- Set up a tanker, then load or unload it: from pipes of Vanilla Expanded Framework's networks, from Dubs Bad Hygiene's plumbing, from stacks on the ground, or into another vehicle's fuel tank. It cannot move while set up.
- A tank's contents warm and cool slowly with the air. Water freezes and cannot be pumped; fuel can thicken and pump slowly; food spoils completely on a clock; gas vents in a fire or great heat, and a vessel whose relief valve is too damaged bursts.
- A damaged tank leaks, and a destroyed one bursts. An empty tank must be purged, by a colonist, before it can carry something else.
- A new setting, on by default: a flammable load explodes when its tank is destroyed, more violently the fuller it is.

### Compatibility and limits

- Taking a tank off with a load in it spills the load: Vehicle Framework gives no way to refuse that job.
- Only a Vehicle Framework vehicle can have a tank. The pipe port needs Vanilla Expanded Framework, the plumbing port Dubs Bad Hygiene; neither is required.

## [0.33.0] - 2026-11-08 - Draft

The shared logger, and what coolant is made of (owner, 8 November 2026). Design: docs/development/logging-framework-design.md.

### Added

- Shared, in the core: the shared logging core (phobos-log 1.0.0, compiled in) and Logging/Logs, a log per mod or part under the mod's own category in Player.log, with lines that can repeat written once or at most so often, and one budget of lines per mod.

### Changed

- This mod's lines, and the load line of every D'thorga mod, are written under the mod's own category in Player.log instead of the game's. Quote them the same way.
- With Dubs Bad Hygiene, a coolant top-up is 10 litres of water from plumbing beside the vehicle and no chemfuel. Without it, the top-up takes 3 chemfuel in place of the water, as oil does; water is no longer free for it. The Harrier's injection water and a boiler's feed water are unchanged.

### Fixed

- A line written very early in loading, before the engine's log is ready, now goes through the game's own log instead of failing.

### Compatibility and limits

- A dev action's own answer still goes through the game's log, so it shows in the usual place.

## [0.32.0] - 2026-11-08 - Draft

Two ways of handling a large fleet, at the owner's request (8 November 2026).

### Added

- With Vehicle Framework: the fleet board, a button on the bottom bar listing every vehicle you own wherever it is (on a map, in a convoy, in flight, in a garage or left parked), with fuel, worst part, condition and crew. Sort by any column, search by name or place, click a vehicle to go to it. A setting hides the button.
- A letter before a vehicle left parked in the wild is lost, naming the vehicles and how long is left, once per parked group. Three days ahead by default; a setting changes that or turns it off.

### Compatibility and limits

- The button's icon reuses the vehicle service picture until art is picked. The board costs nothing while closed and rebuilds its list a few times a game hour while open.

### Save compatibility

- Safe to add to and remove from a save. It saves only which parked groups have been warned about.

## [0.31.0] - 2026-11-08 - Draft

The vehicle garage's rules and code, at the owner's request (8 November 2026). The garage itself is a Def in D'thorga Vehicles.

### Added

- With Vehicle Framework and Vanilla Expanded Framework: a garage class for the outposts system, holding vehicles with no time limit, and repairing them every few days from steel and components in its stores.
- A button on every vehicle convoy to set up a garage where it stands, and buttons at a garage to park a convoy and to take vehicles out.
- The world-map Health, Dashboard and Systems tabs show the vehicles a garage holds. Other mods' world objects can join in by implementing the new vehicle holder interface.
- A game-free rule for bays and for what one repair cycle can spend, with tests.

### Compatibility and limits

- Loads only while Vehicle Framework and Vanilla Expanded Framework are both active. A garage parks a whole convoy at a time; aircraft are refused. Parked vehicles are frozen, so fuel, batteries and conditions hold still; repairs mend parts only, and conditions still need on-map service.

### Save compatibility

- Safe to add to a save. **Before removing it, take every vehicle out of every garage**: a garage and the vehicles in it go with the mod.

## [0.30.0] - 2026-11-08 - Draft

For D'thorga Patches 0.14.2. No change in play.

### Added

- Shared, in the core: Rules/DefRenameRule, a table of renamed item Defs that gives their current names, their recipes' and the load IDs a save refers to them by (tested).

### Changed

- Dates in this mod's records that were written a day ahead now read 8 November 2026. Text only; nothing in game changes.

## [0.29.1] - 2026-11-08 - Draft

Temperatures that stayed at the air's, from the owner's test of the Cherokee and the M1A2 Abrams (8 November 2026).

### Fixed

- Oil in an engine with no coolant (every gas turbine, so the Abrams and every aircraft) followed the air even with the engine running. It now runs from 55 degrees C idling to 95 at full load, and falls back to the air once the engine is off. The figures are authored.
- A gearbox stayed near the air's temperature however far it was driven: its heat was tuned for the old load figure, and the drivetrain model's real loads are far lower on a light cruise. It now warms on any drive and most at full load, and a little while standing with the engine running.
- A turbine's temperature dropped to the air's the moment the engine stopped. It now cools with the metal, about half the gap in a quarter of an hour and near the air in two hours. Its limits and wear are unchanged, and still follow the engine's work.

### Save compatibility

- Safe on a running colony. A turbine's temperature begins at the air's on the first load, then is saved.

### Compatibility and limits

- Vehicle Framework does not tick a vehicle during a world-map flight, so temperatures are caught up on landing, as if the time had passed at what the engine is doing then.

## [0.29.0] - 2026-11-08 - Draft

Part conditions: the third slice of the vehicle health work (owner, 8 November 2026), after a read of Vehicle Framework's development branch for 1.7. Design: docs/development/vehicle-health-design.md.

### Added

- Vehicle parts can have conditions, as a body part has an injury: a severity with stages, under the part on the Health tab. A vehicle part's health is still the one health figure; a condition says what it cannot, such as a radiator that goes on leaking after the shot.
- Three to begin with (labels and figures agent-authored, held for the owner's review): a holed radiator, which leaks coolant faster the worse it is, from shot and shrapnel; a shorted battery, which drains itself, from the same; and a warped cylinder head, from boiling over, which makes the engine run hotter and, when bad, slower. All three go when the part is repaired to full health.
- For modders, in XML: a condition Def; part-hit rules that give a condition and that name the kinds of damage they count; an effect that gives a condition from a system's stage; services that clear conditions. The guide is docs/vehicle-systems-modding.md, Part conditions.
- A dev action that gives the selected vehicle's part any condition at any severity.
- Shared, in the core: Rules/SeverityRule, a severity that hits add to, that fades, and that a repair to full clears (tested).

### Changed

- The systems' refusals, stat factors and their explanations now read one list of the stages in force, so a condition's stage acts exactly as a system's does.

### Save compatibility

- Safe to add to a running colony. Conditions are saved by part key; one whose part has gone is dropped with a line in the log. The uninstall sweep clears them with everything else.

### Compatibility and limits

- Vehicle Framework's development branch for 1.7 adds hand brakes that scratch every wheel when a vehicle brakes (on by default in its settings); the shipped conditions ignore scratches, and none of them is on wheels. Its own wheel wear will come on top of the tread wear here when that version ships: not yet decided, recorded in the design.
- Another faction's vehicles get conditions from hits too, but on the light tier they only advance while one of their parts is being hit.

## [0.28.0] - 2026-11-08 - Draft

The game's log kept going past its message limit (owner, 8 November 2026). Design: docs/development/logging-framework-design.md.

### Added

- A setting, Keep the game's log going after its message limit (on). RimWorld stops all logging, Player.log included, once a session has written 10,000 messages, and only loading a save turns it back on; one other mod's repeating error filled it within minutes in two of the owner's sessions. With the setting on, the log is turned back on through the game's own call when that happens, at most 25 times a session, and one line names the message that filled it and how often it came. It changes nothing until the game has stopped its log; no Harmony.
- Dev actions for the probes in the design record: game log status (the loudest messages so far), one line through the framework's own log category (T2), a flood past the limit (T1, and T4 with the setting on), a minute's count of the log stream by category (T3), and a timing of 1,000 messages each way (T5).
- Shared, in the core: the game's log categories through the engine (Logging/HostLog, falling back to the game's own log if a later build moves them), message signatures and a bounded tally (Rules/GameLogRules), and Rules/TickThrottle, "at most once per so many ticks", which D'thorga Patches 0.14.1 uses (tested).

### Compatibility and limits

- Turning the log back on replaces Ludeon's anti-spam limit with a bounded one; the setting turns it off. Player.log can grow larger in a session with a repeating error; phobos-modkit's log triage reads a large log into a short summary.
- Lines under the framework's own category still reach Player.log after the game's limit (read from the 1.7 engine); they also count toward it.
- Nothing saved changes; the counting lives in memory only.

## [0.27.0] - 2026-11-08 - Draft

A file of every Def with all patches applied, for mod developers (owner's go-ahead, 8 November 2026). **Tested in game:** the owner wrote one on 8 November 2026 (72.8 MB, 335 mods) and phobos-modkit's Def tool read it.

### Added

- A dev-mode setting, Write every Def with all patches applied at the next start, and a dev action that asks for the same. At the next start, once the game has loaded, every Def is written as it stands after every mod's XML patches (before inheritance) to PhobosPatchedDefs/PatchedDefs.xml in the RimWorld user folder, and the request turns itself off. phobos-modkit's Def tool reads the file to show a Def as patched and what the patches changed.

### Compatibility and limits

- It does nothing unless asked: a patch operation of this mod's hands the game's combined XML to the writer only while the request is on, and changes nothing. With the request on, the game's XML is kept in memory a little longer than usual and writing takes a few seconds; the file runs to a few hundred megabytes with a large mod list.
- The file holds other authors' Defs: it stays in the player's own RimWorld folder.
- A mod that applies patches its own way, outside the game's patch list, may change Defs after the file's snapshot; the log line says when the patched XML was not seen at all.

## [0.26.0] - 2026-11-08 - Draft

The Health tab: the second slice of the vehicle health work (owner, 8 November 2026). Design: docs/development/vehicle-health-design.md.

### Added

- A Health tab of this mod's own on every vehicle with systems, in Vehicle Framework's place, laid out like a colonist's: on the left the vehicle's speed, strength and the rest, each with a tooltip naming the parts it is made from and what this mod's systems do to it; what the vehicle waits for; the crew with the game's own word for each. On the right every part, grouped outside and inside and by what it does, with its health, how well it works and (in Operator and Engineer mode) its armour, and under each part what already ails it: the stages of the systems that read it (coolant running hot under the engine, worn tread under a wheel, a flat battery that will not start), a fuel leak, or destroyed. Hovering a part lights it on the vehicle; clicking a condition opens the Systems tab at it. On the world map too, on caravans and aircraft in flight.
- A setting, Keep Vehicle Framework's own Health tab (off; needs a restart).
- Dev actions: open the Health tab, rebuild the health view; the tab-state log counts its views.

### Changed

- The Systems and Health tabs share one way of lighting a part on the vehicle.

### Compatibility and limits

- Vehicle Framework's own health panel still appears in its caravan manifest's details window; the two lay the parts out differently.
- No part icons until Vehicle Framework ships for 1.7 (their drawing helpers pass Unity types a 1.7 build cannot use), and the stat rows are drawn by this mod from Vehicle Framework's figures for the same reason.
- The tab rebuilds its rows only when a hit, a repair or a systems update says something changed, and draws them without building text in between.

## [0.25.0] - 2026-11-08 - Draft

Measurement and the lite tier for other factions' vehicles: the first slice of the vehicle health work (owner, 8 November 2026). Design: docs/development/vehicle-health-design.md.

### Added

- A setting, Every faction's vehicles run the full model (off by default).
- Dev actions: a timing report (how long the vehicle systems took, by kind of work, with how many vehicles run full, lite or off), reset timing, and log the tier of the selected vehicles. Dev mode must be on while the work runs for it to be timed.
- Shared, in the core: the detail tier rule (tested) and a timing accumulator any Phobos mod can wrap work in, free outside dev mode.

### Changed

- Other factions' vehicles on your map no longer run the full systems model every rare tick: they take hits and keep what they are given, but nothing in them heats, wears or runs down on its own. Until now every raider's vehicle cost what yours did. Off the map they run nothing. A captured vehicle wakes to the full model on its next update from its saved values.

### Compatibility and limits

- Nothing saved changes; the tier is worked out afresh each time. Hits on another faction's vehicle are still counted, so a captured vehicle's systems remember them.

## [0.24.0] - 2026-11-08 - Draft

Bleed air (owner, 8 November 2026). Design: docs/development/vehicle-turbine-design.md.

### Added

- Bleed air from gas turbines. In a hover the Harrier's puffer jets take about 3% more of its engine's work, up to half as much again in strong wind; cockpit heat or climate control takes half a per cent on every turbine aircraft. The engine holds its thrust by working harder, so it runs hotter, wears its hot section a little faster and has a little less hover margin; only past its limits does the hover suffer. NASA measured the Harrier's reaction control bleed in hover (Borchers and colleagues, 1994).
- Engineer mode shows the bleed on the Systems tab's turbine line.
- For modders: reactionControlBleed, gustBleedFactor and cabinBleed on a flight profile.

### Balance

- A heavy Harrier on a hot, windy day has slightly less margin to hover than before.

## [0.23.0] - 2026-11-08 - Draft

The vehicle tabs on the world map (owner, 8 November 2026). Design: docs/development/vehicle-tabs-design.md.

### Added

- The Dashboard and Systems tabs on a vehicle caravan and on an aircraft in flight, beside Vehicle Framework's own: the systems keep running off the map, and now you can see them there. With several vehicles, a list down the left chooses which one the tab shows, each with a light (green; amber when something is notable; red when it will not move) and what it waits for in its tooltip. The switches work from there, and a service asked for there is done once the vehicle is on a map.
- Shared, in the core: opening a world inspector tab from code.

### Changed

- The map tabs and the world tabs draw through the same code, so they always show the same thing.

## [0.22.0] - 2026-11-08 - Draft

Automatic climate control (owner, 8 November 2026). Design: docs/development/vehicle-world-map-design.md.

### Added

- Automatic climate control on vehicles built with it: a switch, on by default, that holds the cab near 21 degrees by heating below 20 and cooling above 22 while the engine runs, so a mild day no longer leaves the cab at 10 degrees. The manual heater and air conditioner stand down while it runs. Fitted by the vehicle (D'thorga Vehicles marks modern ones), its loadout, or any spacer-tech design.
- Every closed cab has climate control (setting, off by default): a blanket option for players who want it on every vehicle.
- On electric vehicles it draws on the traction battery, as the heater does.
- For modders: available on an electrical load (whether the vehicle has it fitted, so its switch shows), climateControl on a loadout's cabin block and on PhobosVehicleCabinExtension, and When_ClimateControl.

## [0.21.2] - 2026-11-08 - Draft

From the owner's test of the Harrier (8 November 2026).

### Fixed

- Aircraft and boats had no cab heater, so a closed cockpit or cabin could only cool and froze in the cold even in flight. Aircraft now heat it with air bled from the engines, boats with the engine's heat, below 5 degrees while the engine runs, with a switch as land vehicles have. A parked vehicle with its engine off still follows the weather, as before.

## [0.21.1] - 2026-11-08 - Draft

From the owner's test of the Harrier (8 November 2026).

### Fixed

- A vehicle with two services due at once (an engine service and a hot-section overhaul) asked only for the first service's first missing supply, so the second waited unseen behind it. Haulers now fetch everything every due service lacks, the inspect line and the Dashboard list it all (Waiting for supplies for an engine service and a hot-section overhaul: chemfuel x9, component x4, plasteel x10), and a mechanic starts whichever service already has its supplies aboard.
- Shared, in the core: the rule that adds several jobs' needs against what is in stock, with tests.

## [0.21.0] - 2026-11-08 - Draft

For D'thorga Medical 0.8.0's caustic gas.

### Added

- Shared, in the core: a condition component that leaves a lasting condition on the same body part when it heals, by the worst it reached (D'thorga Medical's scarred cornea), with its rule and tests. It leaves nothing on a part that has gone or been replaced, after death, or during the uninstall sweep.

## [0.20.0] - 2026-11-08 - Draft

Electric vehicles (owner, 8 November 2026). Design: docs/development/vehicle-electric-design.md.

### Added

- Systems for every electric land vehicle Vehicle Framework runs: a traction battery whose temperature sets its power and how fast it charges (slow when cold or hot, none when overheating), which wears with age and heat and holds less charge as it does, until new battery modules are fitted; an electric drive whose motor heats with work, more when damaged; 12 V electrics charged by a converter whenever the vehicle is on, so jump-starts still work; brakes that wear a third as fast; and a cab whose heater and air conditioner cost range.
- Battery fires (setting, off by default, with a warning): a traction battery in thermal runaway bursts into flame.
- The Lightning runs on batteries (setting, off by default, needs a restart): with D'thorga Vehicles, Vanilla Vehicles Expanded's Lightning becomes an electric van to try these systems.
- Dev action: log charging.
- For modders: Effect_ChargeFactor, Effect_LimitCharge, When_Charging, and ofCapacity on Effect_ConsumeFuel. The brakes' wear figures are parameters. Shared, in the core: PatchOperationPhobosFlag, an XML patch that applies only while a registered setting is on.

### Compatibility and limits

- Charging speed follows the battery through a postfix on Vehicle Framework's charge rate, which has no extension point.
- Electric vehicles get no night heater yet; its fuel is counted in chemfuel.
- None of the owner's vehicles is electric without the Lightning setting.

### Save compatibility

- Safe to add. Electric vehicles already built gain the new parts on load, as every retrofit does.

## [0.19.0] - 2026-11-08 - Draft

Kerb masses and the tabs after the owner's first look in game (8 November 2026). Design: docs/development/vehicle-real-figures-design.md.

### Added

- Empty mass (kg) in Vehicle Framework's settings window for every vehicle with systems: the weight cargo, passengers, hills and soft ground are worked against, filled with the vehicle's own figure.
- For modders: PhobosVehicleFiguresExtension gives one vehicle its own empty mass and, where a class rule would be far off, its engine power; it wins over loadouts and the 12 kg per Mass rule. remainingLabel on a quantity makes the tabs' gauges show what is left.

### Changed

- The tabs' tread and brake gauges show what is left (Tread 100% when new), as the battery and oil gauges do (owner's choice). The inspect line still gives the wear.
- The Systems tab no longer repeats a part's name after its role (Battery, not Battery: Battery), and leaves out a system with nothing to show, such as fuel in the cold while its setting is off.

### Compatibility and limits

- Loadouts still pick a vehicle's class (light, medium, heavy) by Vehicle Framework's Mass, not by the empty mass.

### Save compatibility

- Safe to add. The tuning field is saved in Vehicle Framework's own settings file, not in saves.

## [0.18.0] - 2026-11-08 - Draft

The follow-ups to the world map and the tabs (owner's go, 8 November 2026). Design: docs/development/vehicle-world-map-design.md.

### Added

- Booster packs: craft one at a machining table or fabrication bench after researching batteries. A colonist carries it to a vehicle whose battery is too flat to start and jump-starts it with no second vehicle and no jump-start kit. It holds 4 starts, shown in its inspect pane, gains a start back every 2 hours in the cargo of a vehicle whose engine runs, and a bill at a machining table recharges it fully. Caravans with a charged pack aboard get the same jump-start.
- The ground on the world map: a caravan's engines now work against the tile's ground as well as its hills. Each biome's own typical terrain (sand in a desert, soil in a forest), its difficulty (swamps and jungle) and the game's winter snow set how hard the going is; a road is firm whatever the land around it. Laden or underpowered vehicles slow on heavy ground and the caravan's explanation names them.
- Cab moods: people aboard a closed cab are glad of a warm cab in the cold or a cool one in the heat, and unhappy in a cab too cold or too hot for them, by their own comfortable range. A setting, Passengers feel the cab (on), turns them off.
- With RimHUD: a Vehicle value for RimHUD's pawn display, added in its layout editor, showing which vehicle a person is aboard and in what role; the tooltip gives the fuel, the cab and what the vehicle waits for, and a click selects the vehicle.
- Dev actions: give a booster pack (full, one start left, flat), log cab comfort; the caravan log now shows the tile's ground and each passenger's cab comfort.
- Shared, in the Framework's core: a component for things that hold a few uses (with a recharging recipe filter), the shelter comfort rule, the biome ground reader and item finders that take a condition, for every Phobos mod.

### Changed

- A jump-start from a booster pack, crafted or assumed by the setting, no longer needs a jump-start kit: the pack has its own clamps. The kit is still needed for leads from another vehicle.
- Refusals now name both ways out: another vehicle with the leads, or a booster pack with a start left.

### Fixed

- A jump-start that fetched a jump-start kit ended the moment the colonist picked it up, and fetching it raised an error (both from 0.16.0, found reading the code; never seen in game).

### Compatibility and limits

- The world-map ground adds to Vehicle Framework's own travel times per biome rather than replacing them: the biome's difficulty slows the whole caravan there, and the ground here works the engines. Ice is treated by its path cost, so it reads as heavy going rather than slippery and easy rolling.
- The recharge bill makes a fresh pack from the part-used one, so its hit points come back full: a small repair, judged not worth code.
- RimHUD's value is read by RimHUD through its published custom widget interface (api version 1); nothing here references RimHUD's code.
- Cab moods are small beside the game's own (3 for a warm or cool cab, minus 2 or 5 for a cold or hot one), authored.

### Save compatibility

- Safe to add to a running colony. Booster packs save their starts left. Removing the Framework drops kits and packs with an error line each.

## [0.17.0] - 2026-11-08 - Draft

The vehicle tabs (owner, 8 November 2026). Design: docs/development/vehicle-tabs-design.md.

### Added

- Two inspector tabs on every vehicle with systems, beside Vehicle Framework's own. **Dashboard**: does anything need me now? A gauge for each quantity that matters (battery, coolant, oil, tyres, brakes, steam, the turbine's hot section, the cab), a warning light for every notable stage (red when it refuses or damages), the one thing the vehicle waits for, the switches and the service button; in Operator and Engineer mode the tachometer and gear, or the turbine's speed. A gauge click opens the Systems tab at that system.
- **Systems**: what exactly is going on. Every quantity with its figure, stage and bar; each role's parts with their health, lighting the part up on the vehicle when hovered; the drivetrain's gear, speed, load and what holds it back; the turbine's rating and engines. In Engineer mode the last day's graph of each quantity, the flows an hour, kilowatts, mass and the hover margin. Hidden in Plain mode.
- The last day of each quantity is kept and saved for the graphs (the owner's exception to "nothing derived is saved": a few kilobytes per vehicle).
- Dev actions: fill history with a test curve, open the Dashboard tab, open the Systems tab, log tab state.
- Shared, in the Framework's core: a history ring and its save codec, the gauge, warning light, graph, section and tachometer widgets, and per-thing tab state, for every Phobos mod's tabs.
- For modders: showOnDashboard on a quantity. The schema check reads it.

### Compatibility and limits

- The tabs are ordinary inspector tabs: RimHUD draws them in its own tab strip unchanged (Vehicle Framework already hands the vehicle pane back from RimHUD). Vehicle Framework 1.7 may order its Def resolution differently; the tabs are added where its Upgrades tab is.
- The Systems tab shows each part's name and health in its own green, amber and red, without Vehicle Framework's part icons: Vehicle Framework ships only a 1.6 build, whose drawing helpers can't be called from a 1.7 build. To revisit when it ships for 1.7.
- For modders: the core's UI helpers are in the Phobos.Framework.Interface namespace (folder UI), because a namespace named UI would hide the game's own UI class.

### Save compatibility

- Safe to add to a running colony: graphs start empty and fill over the first day. Each vehicle's save gains the history strings.

## [0.16.0] - 2026-11-08 - Draft

The world map: caravans, the cab's climate, the night heater and jump-starts, from the owner's decisions of 8 November 2026. Design: docs/development/vehicle-world-map-design.md.

### Added

- A closed cab has its own temperature, and everyone aboard feels it instead of the weather, on maps and in caravans: the game's own cold, heat and comfort rules apply to it. The cab drifts toward the outside and toward what the heater or the new air conditioner holds while the engine runs. Open vehicles (motorcycles, an open boat) shelter nobody.
- A night heater (a setting, off by default): with the engine off at a caravan's night camp, a vehicle whose night heater is switched on burns a little fuel to keep its cab warm. Switch it on before leaving.
- Caravans move as their slowest vehicle: a laden truck held back by its engine or the ground slows the whole caravan, and the caravan's explanation says which vehicle.
- A vehicle that will not move (a flat battery, worn brakes, a cold boiler) stops its caravan, and the caravan's inspect text says why.
- A jump-start kit, the leads a jump-start needs: crafted at a machining table or a fabrication bench, never used up. With the setting Jump-start leads must be crafted (on by default) a jump-start on the map fetches one from stock and a caravan needs one aboard, each refusal saying so.
- The setting Every vehicle carries a booster pack (off by default): a jump-start then needs no other vehicle, on the map or in a caravan.
- Caravan jump-starts: a button on the caravan jump-starts a vehicle of it from another vehicle in the caravan (or its booster pack), with the reason when it cannot.
- Dev actions: toggle a load, give a jump-start kit, flatten the battery, log caravan state and set caravan cap (both on the world map).
- Shared, in the Framework's core: the held-temperature registry any mod can give its holders a temperature through, and a finder for a tool in stock or aboard a caravan.
- For modders: a loadout's cabin block and a vehicle's cabin extension; the conditions When_CaravanResting and When_LoadActive; a fuel effect's rate from a parameter; the caravan comp. The schema check reads them.

### Changed

- A jump-start on the map now needs a jump-start kit unless the setting says the leads are free (in 0.10.0 they were).
- With the load-dependent fuel setting on, a caravan's fuel correction follows Vehicle Framework's own world-map rate (with each vehicle's world multiplier) instead of the map rate; it was wrong by that multiplier.

### Compatibility and limits

- Patches the game's held-temperature lookup (a postfix: the game's own answers stand), Vehicle Framework's caravan ticks-per-move and its vehicles' world-map movement check, and adds a comp to its vehicle caravan world object by XML.
- The cab's figures are authored; the night heater's fuel is approximate. Biome is not yet read for a caravan's drivetrain.

### Save compatibility

- Safe to add to a running colony: cabs start at the outside temperature; the new settings start at their defaults. The caravan comp joins saved caravans on load.

## [0.15.0] - 2026-11-08 - Draft

Combat Extended corrections for the vehicle systems, from a reading of CE's vehicle code on 8 November 2026.

### Fixed

- Under Combat Extended the parts the systems add were hit far more often than meant: CE sorts parts the opposite way to Vehicle Framework, so a low hit weight meant hit more. Each added part's weight is now inverted under CE, or set by its own CE weight.
- A part hit now counts the health the part lost, not the shot's damage. Under CE a rifle round the armour stopped used to drain coolant, oil or charge as if it had gone through, sometimes twice.
- A boiler explosion now carries an armour penetration on the scale in use (about 24 MPa under CE for its 60 damage, as CE's own blasts of that size); before, armoured things took nothing from it under CE.
- A loaded turret's ammunition mass now counts the shots per item, as Vehicle Framework does.

### Added

- For modders: hitWeightCE on an added part; armorPenetration on the explosion effect; dev actions to hit a selected part through the damage model in use, to log the systems' memory of part health, and to explode a boiler now (destructive, with a confirmation). The schema check reads hitWeightCE.
- Shared, in the Framework's core: the Combat Extended rules (hit weights, blast penetration) and dev-selection helpers, for every Phobos mod.

### Compatibility and limits

- Read from CE's vehicle compatibility code and Defs; whether Vehicle Framework fires a part's reactor before or after CE writes its health is unverified, and the systems tolerate both.

## [0.14.0] - 2026-11-08 - Draft

The owner's answers on steam locomotives, 8 November 2026.

### Added

- Setting: **boiler explosions**, off by default, with a warning in the settings window. On, a boiler without a fusible plug whose water falls below the firebox crown with the fire lit explodes, wrecking the boiler and hurting what stands near, with a letter. Boilers with a plug still only vent.
- Setting: **realistic feed water**, off by default. Off, a water stop draws a tenth of a locomotive's real tender or tank capacity; on, the real figure.
- A damaged boiler raises steam more slowly.
- For modders: an explosion effect, a condition on a system parameter, and a service's scaled water figure with the setting that restores the real one. The schema check reads them.

### Save compatibility

- Safe to add to a running colony. The two settings are new and start off.

## [0.13.0] - 2026-11-08 - Draft

Steam boilers: part 3 of the owner's approved proposals of 8 November 2026. Design: docs/development/vehicle-steam-design.md.

### Added

- A boiler system for steam locomotives: hours to raise steam from cold (a cold engine refuses to move and says why), safety valves blowing off at the top, a water glass the injector keeps up from the tender or tanks, and a water stop to refill them, drawing only the shortfall (from Dubs Bad Hygiene's water towers when that mod is active, otherwise free).
- A fusible plug: let the water fall below the firebox crown with the fire lit and it melts, venting the boiler, with a letter; the engine cannot steam until a mechanic fits a new one.
- For modders: the boiler and fusible plug systems; a service's water from a system parameter and for the shortfall only; the Steam loadout kind. The schema check reads them.

### Compatibility and limits

- Boiler explosions, priming and water treatment are not modelled. The rates are authored inside the researched ranges and labelled.

### Save compatibility

- Safe to add to a running colony: steam locomotives start cold with full feed water.

## [0.12.0] - 2026-11-08 - Draft

Power and lift, part 1 of the owner's approved proposals of 8 November 2026. Design:
docs/development/vehicle-power-and-lift-design.md.

### Added

- Any number of engines (up to eight): each one out takes its share of output.
- Helicopters' rotor drives: the main transmission and rotor masts take only so much power. Lift is the smaller of what the engines give and what the drive takes; asked for more, the drive is over-torqued and wears, and a damaged drive takes less.
- Thrust-lifted craft: lift as a multiple of the craft's full weight on every thruster, so each thruster lost takes lift away.
- A lift-off check for aircraft that launch through Vehicle Framework itself (its helicopters and pods): too heavy for the day's heat or with engines out, they follow the hover-limit setting, now worded to cover lift-off. Refused, the launch button says why: unload, repair the engines, or wait for cooler air. Allowed at a cost, the engines wear at lift-off.
- Diesel-electric locomotives: no gearbox, the engine runs at the power asked of it, the traction motors pull hardest at a standstill and heat when pulled past their continuous rating, running hot and then burning their windings until they cool.
- Steel wheels on rails roll and grip as rails do, whatever the ground beneath.
- For modders: Engine1 to Engine8 roles; the RotorDrive and TractionMotor roles with their systems; the turbine block's transmission limit and lift-to-weight; the Thruster engine kind; a real engine's rated power in kW; the DieselElectric transmission with its tractive efforts; fixed rolling resistance and grip; the lift check on flight profiles and two new profiles for Vehicle Framework's own helicopters and pods; a part finder taking several key hints; new inputs for over-torque and traction load. The schema check reads them all.

### Compatibility and limits

- Patches Vehicle Framework's launch check (the same method its launch button asks) to add the lift-off refusal, and listens for its launch event.
- The pods' lift figures and the traction motors' heating are authored. The Huey's and the Mangusta's drive limits come from published figures; where none was found, the limit is authored and labelled.

### Save compatibility

- Safe to add to a running colony. Vehicles named by D'thorga Vehicles gain the rotor drive or traction motor systems; nothing the model works out is saved.

## [0.11.0] - 2026-11-08 - Draft

The drivetrain and gas-turbine designs (records of 8 November 2026), built with the owner's four answers of 8 November 2026.
Designs: docs/development/vehicle-drivetrain-design.md and docs/development/vehicle-turbine-design.md.

### Added

- Vehicle systems: an engine and drivetrain for every land vehicle and boat. Vehicles pick a gear, run at an engine speed and work harder with cargo, passengers, ammunition, hills, sand, mud and snow. A light vehicle gets a petrol engine; medium and heavy ones a diesel; tracked ones (found by their track parts) a tracked diesel; boats a propeller.
- A vehicle slows where its engine runs out of power or its wheels run out of grip, and crawls on at no less than 15% of its speed with "Wheels spinning" rather than stopping (owner's choice). Vehicle Framework's own speeds and path planning are untouched.
- The engine's heat into its coolant follows the fuel it burns; the alternator gives nothing below its cut-in speed and about half at idle, so lights left on at idle slowly drain the battery; oil pressure and the radiator's fan follow engine speed.
- Gas turbines: aircraft and the M1A2 tanks of D'thorga Vehicles run a turbine model with spool speed, turbine temperature, time-limited ratings and an allowance for hot days. Run past its limits a turbine wears its hot section and then takes damage; a worn hot section breaks down until a mechanic overhauls it. A weak battery gives a hot start (wear and a message) or none at all (the draft is refused with the reason); a jump-start gives a clean start.
- Aircraft phases (idling, taxiing, take-off, attack run, vertical landing, cruising) set the engines' work, read from the flight frameworks by name: the Harrier's fixed-wing framework, the VTOL Vehicle framework of the Hind and the Mongoose, and Vehicle Framework's own launch state for any other aircraft.
- Twin engines: a loadout can bind two engines; with one out, the other carries the load on its emergency rating and runs hot.
- Water injection (the Harrier): a tank that lets the engine run its wet rating for a short, hard hover, refilled by a mechanic.
- A coolant top-up is its own service now, due once the coolant is down to 60%: 3 chemfuel for the glycol, and water. With Dubs Bad Hygiene, vehicles take water from a plumbing pipe beside or under the parked vehicle with a water tower on it, and wait for one; without it, water is free (owner's choice).
- Inspect text: Plain shows only "Engine labouring" or "Wheels spinning"; Operator adds the gear and engine speed, or a turbine's speed and temperature and the flight phase; Engineer adds load, engine, fuel and heat in kW and how far the vehicle is held back.
- Settings: the drivetrain off, shown only, or full (default full); fuel use that follows engine load (off by default: authors' fuel figures stand, owner's choice); and what happens when a jump jet is too heavy or the day too hot to hover onto its pad: use the runway (default), allow it with the engine run past its limits, or warn only (owner's choice).
- For modders: drivetrain and flight profile Defs, loadout fields for both (with per-loadout overrides), a rank that breaks ties between equal loadouts, a part-key suffix selector, a service's water in litres, new inputs (engine speed, engine heat, drive power, turbine readings), a water source any mod can register, and a hover check a flight mod can ask. The schema check reads all of them.

### Changed

- The engine service no longer tops up the coolant (the coolant top-up does), and its chemfuel drops from 12 to 9.
- The default loadouts gain a medium land vehicle (Vehicle Framework mass 120 to 350, 12 V electrics with a diesel), a tracked vehicle and a clutch part on land vehicles.

### Compatibility and limits

- Patches Vehicle Framework's path follower to apply the speed cap, before Vanilla Vehicles Expanded's own patch there; nothing else about movement changes.
- The figures are authored or secondary and labelled in the Defs: kerb mass is Vehicle Framework's mass times 12 kg unless a loadout gives a real one; turbine temperature limits are placeholders. Engine sound, an APU for the M1A2 and a skid-steer turning cost wait (Vehicle Framework's turning events are not yet released).
- The Dubs Bad Hygiene water part is its own assembly, loaded only with both mods active.

### Save compatibility

- Safe to add to a running colony. Nothing the drivetrain or turbine works out is saved; vehicles gain a clutch part, and the turbine and water systems where their loadouts name them, as in 0.9.0. The removal button still applies before removing the mod.

## [0.10.0] - 2026-11-08 - Draft

The owner's follow-ups of 8 November 2026.

### Added

- Vehicle systems: jump-starting. Select a colonist and right-click a vehicle whose battery is too low to start: another of your vehicles within 8 cells, with a charged battery or its engine running, lends it enough to start. The donor loses the same charge unless its engine runs. Every refusal says why (no donor near, nowhere to stand).
- Vehicle systems: per-vehicle tuning in Vehicle Framework's own settings window: battery capacity, alternator output, starter draw, engine heat, radiator cooling, thermostat, oil use, tyre wear, gearbox heat and the air brakes' compressor and leak. Each starts at the vehicle's own figure.
- For modders: a system may declare a jump-start (which quantity, raised to what, from donors within what reach); the schema check reads it.

### Balance

- New tyres or track pads take 10 chemfuel as well, a stand-in for the rubber (owner, 8 November 2026).
- The flat-battery refusal now names the jump-start first.

### Compatibility and limits

- RimWorld 1.7 only: the 1.6 build, its load folder and 1.6 in the About file are gone (owner, 8 November 2026: 1.6 is a dying version). Players on 1.6 keep the last version that had it.

## [0.9.0] - 2026-11-08 - Draft

The owner's vehicle systems (8 November 2026): real systems for every Vehicle Framework vehicle, as a generic service any mod can
extend in XML. Built overnight while the owner slept, phases A to C of the design. Design:
docs/development/vehicle-systems-design.md.

### Added

- With Vehicle Framework active, on RimWorld 1.7: a battery and alternator, coolant and oil, the engine's hours and a service, tyres or tracks, brakes and a gearbox on every vehicle that fits, found by what the vehicle runs on and whether it drives, floats or flies. Air brakes and hydraulics are ready for named vehicles.
- A flat or frozen battery, a broken starter, gelled fuel (a setting), worn-through brakes or air brakes still held on stop a vehicle starting or driving, and the button or order says why and what to do.
- Overheating, low oil, worn tyres and overdue services damage parts, slow the vehicle or make parts fail; steam rises from a hot engine; a letter tells you when an engine boils over.
- Mechanics service vehicles: haulers load the supplies into the vehicle's cargo, then a constructor does the work. A spanner button asks for a service now.
- Switches for headlights and the cab heater; a parked vehicle beside a powered conduit or battery trickle-charges.
- An idling engine warms the room it stands in.
- Each vehicle's inspect text shows its systems by display mode: Plain names only what needs a look.
- Settings: which vehicles (all or only D'thorga ones, per mod, per kind), each system on or off, figures only, cold fuel, display mode, and a button that removes the added parts from a colony before the mod is removed.
- For modders: system, loadout and rules Defs, with input, condition and effect classes any mod can add to; a schema check that runs without the game (scripts/check-vehicle-schemas.py); a guide (docs/vehicle-systems-modding.md); dev actions to log a vehicle's systems, set a quantity, ask for a service and remove the parts.

### Compatibility and limits

- RimWorld 1.7 only (owner, 8 November 2026). Vehicle Framework's Steam build is for 1.6 and the 1.7 game loads it; the part is built against that and may need a rebuild when Vehicle Framework releases 1.7.
- Under Combat Extended, the added parts take the engine's cells and armour so shots can reach them.
- Aircraft get the electrical system and the service only; electric vehicles get nothing yet.
- Patches one Vehicle Framework method to add the parts and comp before Vehicle Framework resolves each design, and its save code, to drop or add parts a design has lost or gained.

### Save compatibility

- Safe to add to a running colony: vehicles gain the parts at full health and the systems start from the vehicle's surroundings.
- Switching vehicles or systems off in the settings is safe: saved vehicles drop the parts their design no longer has.
- **Removing D'thorga Framework or Vehicle Framework from such a colony needs the removal button first**, then a save. Without it, saved vehicles may fail to load (read from Vehicle Framework's code, not seen in game).

## [0.8.1] - 2026-11-07 - Draft

Found in the owner's log of 7 November 2026: 7,662 errors in one session.

### Fixed

- The frame-work queue: when a loaded game empties the queue, a job whose map has gone could throw while being named in the log, which left the queue full and threw again on every frame. Every log line now names a job through a label that cannot throw, and the queue is emptied even when a drop fails.

## [0.8.0] - 2026-11-07 - Draft

Made with D'thorga Medical 0.7.0, its first user. No change in play on its own.

### Added

- For modders: a per-person choice's icon, its menu and its label with the current option, from the choices registry, so every place that offers the choice draws the same thing. The pawn's own button now uses them.
- For modders: a condition oxygen helps can say how much faster it heals on supplied oxygen, and a treatment how much better than a mask it is; the treatment calls one shared method to heal. Permanent conditions never heal.
- For modders: reading another mod's setting by name, from its static settings holder, even when a source generator hides the field inside a longer name.

## [0.7.1] - 2026-11-07 - Draft

Owner's report: many settings seemed to have gone missing since the merge. **Tested in game: the owner reports every setting back (7 November 2026).**

### Fixed

- Long settings windows (D'thorga Medical's, and D'thorga Patches' since 0.8.0) lost their later settings off-screen. Past its first height the game's settings list starts a new column to the right, which in a scrolling page sits out of sight and makes the page measure itself shorter, so more settings disappeared each moment. The page now keeps one column and scrolls. No setting was lost: every choice was saved and carried over, and shows again with this fix.

## [0.7.0] - 2026-11-07 - Draft

Made with D'thorga Patches 0.8.0, its first user. No change in play on its own.

### Added

- For modders: a work queue that runs a long job a slice per drawn frame, paused or not, within a time budget, so the game keeps responding. A job says how to start, how to take one step and when it is done; identical jobs queued behind one another can fold into one.
- For modders: a hold on a map's room and region rebuild while a slice destroys many things, released and rebuilt once at the end of the slice.
- For modders: a cost warning under a setting, in amber, and a labelled button that opens a menu of choices.

### Save compatibility

- Adds one game component that saves nothing. A save made with it logs one line about a missing class if the framework is later removed.

## [0.6.0] - 2026-11-07 - Draft

Made with the merge of seven D'thorga mods into two (owner's decision, 7 November 2026), as the pieces both merged mods needed. No change in play.

### Added

- For modders: a one-time settings import. A mod that changes its folder or its Mod class reads the settings file its old self left, once, so a player's choices carry over. D'thorga Medical and D'thorga Patches use it.
- For modders: section headings and a scrolling page for settings windows longer than the screen. D'thorga Medical's one window, with a section per part, uses them.
- For modders: a load line can name the part of a mod it reports, for a mod made of several parts that logs one line per part.

### Compatibility and limits

- The shared build rules now stop any project's assembly being copied beside another mod's. A copy of this framework's assembly had shipped inside D'thorga Medical Equipment since 0.5.0.

## [0.5.0] - 2026-11-07 - Draft


### Added

- A Dubs Bad Hygiene tie-in, loaded only while that mod is active: the one shared way the D'thorga mods draw water from its plumbing,
  from a pipe under a building or against its side. Moved from D'thorga Factory Additions, whose machines and D'thorga Medical
  Equipment's oxygen electrolyser now both use it.

### Compatibility and limits

- Loads after Dubs Bad Hygiene when both are present. Without it nothing changes and nothing is logged.

## [0.4.2] - 2026-11-07 - Draft

No change in play.

### Added

- For modders: one shared check of who counts as a patient (one of the colony's people with a flesh body, and lying down: downed or
  in bed), so each treatment mod stops writing its own. A mod's own version had let a vehicle be checked as a patient.

## [0.4.1] - 2026-11-07 - Draft

A fix from the owner's game. **The owner reports the error gone in game (7 November 2026, on 0.4.1).**

### Fixed

- Selecting a dead colonist's corpse threw an error and showed it in the inspect pane instead of the corpse's details (seen in the
  owner's game on 0.3.1, 7 November 2026). The per-person care comp had also reached the corpse; it now shows nothing there, and is
  added only to things that are pawns. The error was in display code only: it could not hurt or kill anyone.

## [0.4.0] - 2026-11-07 - Draft


### Added

- Surgery bars for modders: a mod registers what stops surgeons operating on a patient for now, with the reason in the game's words,
  and a mod that queues operations asks whether a patient is barred and why. D'thorga Medical Equipment registers its hyperbaric
  chamber; D'thorga Triage is to read it. Nothing is saved.
- A Workshop preview picture: a generated background the owner picked (7 November 2026), with the name added by script. No change in play.

## [0.3.1] - 2026-11-06 - Draft

### Fixed

- The care-choice button (D'thorga Triage's "Doctors may operate") showed the game's red error cross: it asked for a texture the
  game does not have. It now shows the game's industrial medicine icon, as the medical care menu does. Seen in game by the owner,
  6 November 2026.

- The load line said "0 care choices registered": it is written before other mods register theirs. It now names only the comp.

### Added

- A care choice can name its own icon (iconPath on PatientPreference); a missing one falls back to the medicine icon.

### Compatibility and limits

- The owner reports the gas layer and supplied oxygen working in game through Burns and Smoke and Medical Equipment, 5 November
  2026.
- README corrected: removal prints a line per missing map component (up to three per map), and the care choices are saved too.

## [0.3.0] - 2026-11-06 - Draft

The health layer the medical mods share, built for D'thorga Triage and adopted by Emergency Dosing 0.3.1 and Medical Equipment
0.2.2.

### Added

- A health layer for mods whose doctors act on their own: who the doctors look after and under what care (colonist, slave,
  prisoner, guest), how dangerous a condition is and how long a patient has (from the game's own life-threatening stages, death
  clocks, lethal severities and bleeding), which doctors could operate and how well, a per-map patient cache, and a lapsing
  treatment condition. Emergency Dosing and Medical Equipment now read these from here instead of their own copies.
- Per-person care choices: every humanlike pawn carries a small comp that saves the choices D'thorga medical mods register, and
  shows a button per choice on colonists, slaves, prisoners and guests. On its own the framework registers none.
- Dev action: Framework: log care choices of selected pawns.

### Save compatibility

- The comp saves only the choices a player sets, as plain fields on the pawn; a save loads without the framework with no line
  about them. Nothing else new is saved.

## [0.2.2] - 2026-11-05 - Draft

No change in play.

### Changed

- Moved into the gas rules Def, at the same values: the resistance that counts as sealed air without Combat Extended, and how enclosed
  a roofed cell is in a room that counts as outdoors.

## [0.2.1] - 2026-11-05 - Draft

### Fixed

- With Combat Extended, a gas mask stopped carbon monoxide. The sealed-headgear test read the smoke sensitivity stat, and
  Combat Extended's gas masks lower it to 0 with the same offset its power and recon helmets use. The figure is now rebuilt
  from the worn items that carry no gas-mask tag, so a filter mask passes carbon monoxide as the README always said and a
  sealed helmet still stops it. Found by reading the owner's save PG19 of 5 November 2026 against the code.

## [0.2.0] - 2026-11-05 - Draft

### Added

- Supplied oxygen, for medical mods: one condition marks a pawn as breathing supplied oxygen, and another marks a condition as one
  oxygen helps, so a mod can ask about either without depending on the mod behind it. It is a treatment, not a gas in the room.

### Changed

- The description now carries the disclaimer in the wording Ludeon's EULA requires. It said only that the mod is not official and not endorsed. No behaviour change.

## [0.1.1] - 2026-11-04 - Draft

### Fixed

- The load report threw at startup ("Could not execute post-long-event action") because the Combat Extended smoke check read
  the tick manager before any game existed, and took D'thorga Burns and Smoke's load line down with it. The check now reads
  the setting directly outside a game. Seen in the owner's Player.log on 4 November 2026.

## [0.1.0] - 2026-11-04 - Draft

The owner's shared framework, started for D'thorga Burns and Smoke and recorded as a future idea on 22 October 2026.

### Added

- The gas layer. One way for a mod to read what a pawn breathes: smoke from Combat Extended's own smoke inhalation condition
  while that runs (its masks, sleep and breathing capacity included), otherwise the game's own smoke at the cell through the
  pawn's toxic environment resistance or a gas-mask tag; tox gas, rot stink and deadlife dust from the game's grid.
- Fires fill roofed rooms with the game's own smoke whenever Combat Extended's smoke is not in use, so burning buildings are
  smoky without it, with the game's own spread through open doors, slower fading under a roof, and its aim and sight penalties.
- The framework's own additive room gases: one mixture per room that exists only while something adds it, exchanged through
  open and closed doors and switched-on vents at the game's own door and vent rates, vented through roof gaps and doors to
  the outdoors, fading at each gas's half-life, emptied by vacuum, kept across wall changes through the cells it covered, and
  saved as cells. No air, oxygen or pressure model.
- Carbon monoxide as the first own gas: fires add it to their roofed room; it ignores filter masks and lingers for hours.
- The owner's rule as a setting, "Where gases come from": Automatic reuses existing gases and effects and uses the
  framework's own where nothing else carries one; Always own and Never override it. A gas Def can pin itself to own.
- An XML-only emitter comp, a dev-mode overlay and two dev actions.
- Shared helpers: optional mods and Defs by name, the one-line load report, the Plain, Operator and Engineer display mode and
  its settings radio, a rules-Def base whose first instance wins, the D'thorga debug category, and a cleanup service that
  removes a mod's conditions from every pawn before the mod is switched off.

### Dependencies

- None. Combat Extended is reached by name only (its setting, condition and stat names); no other mod's assembly is referenced.
- Built twice: against the 1.7.4998 reference on .NET 10, which leads, and against the 1.6 reference; the game loads its own
  version's folder (1.7/Assemblies or 1.6/Assemblies).

### Save compatibility

- Safe to add mid-game. Saves hold the room gas as cells; a save without the framework loads with no gas. Safe to remove once
  the mods that depend on it are gone; the next load prints one harmless line about a missing map component.

### Compatibility and limits

- Gas does not travel with a gravship. Rooms are found through regions and vents through a room's adjacent things on 1.7;
  not yet confirmed in play. Humanoid Alien Races and other flesh races use the same giver sets and get the same gases.
- Game-free rules pass 17 unit tests.

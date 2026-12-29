# Recon satellites (10 Dec 2026)

**Status (30 Dec 2026):** built, but for the live view. **Built:** camera, heat, radar and listening payloads, pictures as files,
the fast downlink, reading and work-up, others' satellites, the dazzler and the missile (RS1 to RS12, RS19 to RS24, some in part).
**Not built:** the watch and the live view (RS13 to RS18); marks sent on by mail, crosslinks, cloud and smoke. **Waits on:** a
recording first, then a go.

The owner, 10 Dec 2026 [O]: **"I want to implement our very own recon satellites which will take inspiration from IRBM's own type of
satellite in both code and ideas. Ours though will hook-in to our realistic radio and signals sim and take part of the data, bitrate,
video-feed, etc. layers and so much more, and maybe even the living world sim too."**

Markers: [O] the owner's words or choice; [A] the agent's default, for the owner to revise; [C] read in code or Defs; [S] a figure
from a named source; [authored] a gameplay figure of ours; [unverified] from memory, to be checked against its source before it ships.

## Read this first

- **IRBM has no licence and no public source** [C]. Ideas and behaviour only, in our own words. Never its code, structure, names
  (`SatelliteRegistry`, `WorldObject_Satellite`, `IRBM_ObservedArea`, `IRBM_ReconSatellite_Object`) or art.
- **IRBM's "recon" is a way to keep one tile loaded as a live map** [C]. It tells the player nothing by itself, its orbit is only
  drawn, and it costs nothing to keep. Ours starts from the other end: **a picture is a file that must come down a real link.**
- **The owner chose both** [O]: dated pictures as data, and a live view on top, with a sign on screen when the link is poor (RS17).
- **A live map costs about as much as a second colony map**, every tick, for as long as it is open. That is why it is the top tier,
  capped (RS16), behind its own setting (RS18), and measured before it is built.
- **A picture of a place no map is loaded for cannot show people.** It shows what the world holds there: the town, its size and
  state, caravans and convoys, flights, sieges, fires. That is honest data from the world, the living region and the economy, never a
  roll.
- **The satellite itself comes from [the satellite kit](../archive/satellite-kit.md)** (rows SK5 to SK9). This record adds what it carries.
- Built pieces this leans on are in the Radio Framework and are not repeated here: orbits and passes
  ([the satellite planner](../archive/satellite-planner.md)), speeds and transfers ([data over the radio](../archive/radio-data-links.md), DL1, DL2, DL10),
  pictures by link speed (`Physics/PictureRule.cs`), the painted road camera (`Physics/RoadView.cs`), relays
  ([radio advice and relays](../radio/radio-advice-and-relays.md#relays)).

## What IRBM does, in our own words

InterRim Ballistic Missile (`kazepsi.irbm`, Workshop 3682304832, by Psionic Zephyr; RimWorld 1.6 only, last updated 30 Jun 2026).
Read from its Defs and from a decompile of its installed build kept in the ignored `.local/` [C]; nothing of it is copied here.

| What it does [C] | What we take | What we do differently |
| --- | --- | --- |
| The recon satellite is a missile warhead, assembled with a missile body at a silo and launched from the silo's queue | A satellite is a payload on a rocket; our silo already works this way (the owner, 30 Nov 2026: "missile silos similar to that of IRBM") | Nothing |
| Once launched it is a world object that stays over the silo's own tile; the orbit on screen is only drawn | A world object the player can select | Ours has a real orbit and real passes (built); what it can see follows where it is |
| "Observe" on any tile makes a player-owned map parent there, generates the map and keeps it loaded; "Stop observation" lets it go | The live view (RS14), and an observed place that removes itself once nobody watches (RS15) | The view needs a satellite overhead and a link fast enough for moving pictures; it is the top tier, not the whole of recon |
| It keeps the map by refusing the game's own map removal while a tile is observed; a player reports maps kept after their place was removed | The fault, as a warning | **We never stop the game removing a map.** Our observed place holds its map the way a camp does, and lets go by itself |
| A count of watchers per tile, in a world component | The idea of one small list of what is watched, saved | Ours is the kit's (SK), and derived state is never saved |
| It lasts until shot down or scrapped; no cost, wear or fuel | Being shot down (RS23) | Ours wears and dies like our other satellites (RS24) |
| A faction that owns one can aim missiles at the player's map unseen; an alert lists hostile ones; a letter when one is launched | Others' satellites matter, and the player is told (RS19 to RS21) | The player can hide from a pass and read its times (RS22); the whole behaviour has a setting |
| Four kinds share one class and are told apart by their Def's name | Nothing | Kinds are Defs with parts (SK6, SK7) |

## What a recon satellite carries (RS1 to RS4)

A payload is a part on the satellite's kind (SK7). One satellite may carry more than one, at a cost in weight and power [A].
Real-world figures are named so the authored ones have a scale; **each is [unverified] here and must be checked against its named
source before a figure ships.**

| Row | Payload | Real scale | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- | --- |
| RS1 | **Built in part (Radio 0.398.0).** **Camera** (seen light). Works by day, through clear sky. Two settings [authored]: a wide look (a strip of tiles either side of the track, coarse) and a close look (one tile, sharp) | The European Space Agency's Sentinel-2 images a strip about 290 km wide at 10 m a pixel; the US Geological Survey's Landsat 8 about 185 km at 30 m [unverified] | **Lets** the player see what is at a far tile without going. **Stops** nothing. **Changes** scouting: plan a look for the next daylight pass. **Noticed by**: the world map's marks, the towns' pages, a letter when a tasked picture arrives | One picture made when the satellite crosses the tile: a read of the world objects at that tile. Nothing a tick | None |
| RS2 | **Built (Radio 0.402.0).** **Infra-red**. Works at night; sees heat: fires, running generators and furnaces, crowds, engines | Landsat 8's thermal bands are 100 m a pixel [unverified] | **Lets** night looks, and finding a hidden camp by its heat. **Stops** a raid camp hiding in the dark. **Changes** what "lights out" means. **Noticed by**: marks, the fire alerts of [fire, smoke and bad air](../archive/fire-smoke-and-bad-air.md) | As RS1 | None |
| RS3 | **Built in part (Radio 0.402.0)**: not heard by radar warning gear, nor spoilt by jammers. **Radar imaging**. Works through cloud and at night. It transmits, so radar warning gear hears it, and a jammer on its band spoils it | Sentinel-1 is a radar on about 5.4 GHz with a strip about 250 km wide [unverified] | **Lets** looks in any weather, and finding metal (vehicles, ships). **Stops** weather hiding a convoy. **Changes** the jammer's worth: it now hides things from the sky. **Noticed by**: radar warning receivers under the track, jammers ([radio jammers](../archive/radio-jammers.md)) | As RS1, plus one emitter in the emitter list while it images | Low |
| RS4 | **Built (Radio 0.402.0)**; its calls feed direction finding since Radio 0.611.0 ([where they send from](../signals-and-defence/signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)). **Signals listening**. Takes no picture: it logs who transmits under its track, on which band, how strongly | No single source; the practice is public knowledge, the figures [authored] | **Lets** the player map who is on the air, and feeds direction finding (EW12 in [electronic warfare](../signals-and-defence/electronic-warfare.md)). **Stops** a station that transmits staying unknown. **Changes** radio silence from a mood into a tactic. **Noticed by**: the spectrum views, the world map's marks | A read of the emitter list under the footprint, once a pass | None |

**What dims a picture**, all honest data [A]: night (RS1 sees nothing; RS2 does), cloud and rain from D'thorga Weather where it is
installed (RS1 and RS2 lose the tile; RS3 does not), smoke over the tile, the sun's height, and how far off the track the tile lies
(coarser towards the edge of the strip).

## A picture is a file (RS5 to RS8)

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| RS5 | **Built (Radio 0.398.0)**, the signals log with RS4. **A picture has a size.** [authored] a wide look, about 20 MB a tile; a close look, about 200 MB; a signals log, about 2 MB a pass; a small "quick look" of any picture, about 0.5 MB, sent first | **Lets** the player choose between many coarse pictures and a few sharp ones. **Stops** every tile being watched sharply. **Changes** tasking into a budget. **Noticed by**: the satellite's page, the disks (CK14 in [the computers kit](../mail-and-data/computers-kit.md)) | A number on a record | None |
| RS6 | **Built (Radio 0.398.0).** **It waits on board.** The satellite has a memory [authored: 2 GB]; when it is full, the oldest untasked pictures go first, and the page says so before it happens | **Lets** a satellite image the far side of the world and bring it home later. **Stops** endless tasking between downloads. **Changes** where a ground station is worth building. **Noticed by**: the satellite's page ("memory 81% full, next download in 2 h") | A list on the satellite, changed when a picture is made or sent | Low: a picture can be lost unseen. The page and one alert warn before it |
| RS7 | **Built (Radio 0.398.0; the microwave downlink in Radio 0.410.0).** **It comes down on a pass.** The download runs at the link's real speed through the pass (`SkyFigures.Carry`, `FinishAfter`, built) and carries on over the next pass. A recon satellite's own fast downlink [authored: a microwave band, the built dishes] needs a dish that tracks; a small antenna gets only quick looks | **Lets** a better dish, a second ground station or a far one earn more pictures a day. **Stops** an instant picture. **Changes** the ground station from a mail post into the colony's eye. **Noticed by**: the passes window's take, the planner's needs (SPL6), the station's pane | Settled when a pass starts, ends or the link changes; a pass's take is already worked out once and kept (SPL3) | None |
| RS8 | **Built in part (Radio 0.398.0)**: far ground stations, not crosslinks. **Relays carry it.** By crosslink to a satellite that is over a ground station, or down to a friend's far ground station and on by data link, as mail does today | **Lets** a constellation deliver in minutes, not hours. **Stops** nothing. **Changes** what a geostationary relay is for. **Noticed by**: the link sheet's hops | The existing way-finding, when a download is started | None |

## From picture to knowledge (RS9 to RS12)

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| RS9 | **Built (Radio 0.398.0).** **Reading by eye.** A colonist at a desk with the picture reads it: slow, and finds only the plain things (a town, a big camp, a fire). Skill is Intellectual [A] | **Lets** recon work with no computer at all. **Stops** nothing. **Changes** nothing yet. **Noticed by**: a work type's bill, the reader's record | One job | None |
| RS10 | **Working it up on a machine.** A job for a computer (CK10): a picture needs processing work and memory by its size, and a graphics part does it several times faster. The machine finds more: counts, vehicles, **what changed since the last picture of that tile** | **Lets** a colony with a server watch a region, not a tile. **Stops** a small machine keeping up with a busy satellite. **Changes** computers from furniture into the bottleneck. **Noticed by**: the machine's queue, the report | A job settled when it starts, ends or its machine changes | None |
| RS11 | **Built in part (Radio 0.398.0)**: not sent on by mail. **Dated marks.** What a picture found goes on the world map as marks with their age, fading as they go stale, the way radar reports by mail do (MA24, built) on the world map kit (`KitGlobe`). A mark can be sent on by mail as a survey package (MD10 in [mail and data connections](../mail-and-data/mail-and-data-connections.md)) | **Lets** the player act on old news knowingly. **Stops** an old picture passing for a live one. **Changes** how raids, convoys and sieges are met. **Noticed by**: the world map, friends by mail | Marks drawn while they last; none saved beyond the list | None |
| RS12 | **Built (Radio 0.398.0).** **What is known of towns.** A worked-up picture of a town counts as having heard of it for [the living economy](../world/living-economy.md): its "known" gate (`GameComponent_PhobosEconomy.Known`, the place's `heardTo`) is met by the picture's date, as it is by the radio today. Hardship and siege show as what they are | **Lets** the player follow a town that will not talk. **Stops** nothing. **Changes** who needs to be on speaking terms. **Noticed by**: the town's page, the almanac | One field set when the report is made | None |

**Maybe the living world too** [O]: yes, by these three doors [A]. RS11 shows the region's ground traffic and flights (LR6, LR32 to
LR38 in [a living region](../world/living-region.md)); RS12 feeds the economy; RS4 hears the region's radios. The region decides what is
there; the satellite only decides whether the player knows. LR7 already says it: "what you have set up decides what you see."

## The watch and the live view (RS13 to RS18)

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| RS13 | **The watch.** While a satellite is over a tile and its link holds, a window shows that tile as a painted picture renewed as fast as the link carries one (`PictureRule.RefreshTicks`), made from what the world holds there, as the road camera's view is. **No map is loaded** | **Lets** the player watch a convoy arrive or a siege turn. **Stops** nothing. **Changes** a pass into something worth being awake for. **Noticed by**: the window, marks made from it | One painted frame each renewal while the window is open; nothing when shut | None |
| RS14 | **The live view.** The top-tier satellite [authored: its own research and a costly payload] can hold a tile as a real, loaded map the player looks at, for as long as it is overhead with a link that carries moving pictures [authored: the built camera figure, 250 kbit/s]. It holds its channels while watched, as the road camera's picture does (the owner's card of 4 Dec 2026) | **Lets** the player see people and aim what they have. **Stops** the link's channels being used for anything else meanwhile. **Changes** a strike from a guess into a decision. **Noticed by**: the place under watch (RS21, for a faction that can tell) | **A whole map's ticking**, about a second colony, while open. Measured on the owner's colony before it is built | Moderate: it slows the game while open |
| RS15 | **The watched place lets go by itself.** A player-owned map parent that holds its map only while a watch is open on it, and is removed by the game's own rule once it is not: no pawns of ours, no buildings of ours, nothing on its way. **Nothing of ours stops the game removing a map** | **Stops** the leak IRBM's players report | A check on the place's own rare tick | Low |
| RS16 | **How many at once is a setting: 1, 2 or 4, default one** [O, card of 10 Dec 2026; the agent leaned to one, fixed]. Opening one past the number closes the oldest, and says so | **Lets** each player decide what their PC can carry. **Stops** a player loading five maps without having chosen to | None | None |
| RS17 | **A poor link looks poor** [O]: "overlay distortion and/or someway on the screen that lets the player know what they are seeing, is old or bad information, if the link is not up to par". Three honest signs [A]. **Age**: the view renews only as fast as the link carries frames, and a stamp says how old the frame is; between frames a live map's people are shown where they were, greyed. **Noise**: grain and torn lines grow as the link's margin falls below clean. **Blocks**: under the least share worth sending (`PictureRule.Served`), patches hold the last picture. At a clean link there is nothing over the view | **Lets** the player judge what they see. **Stops** old or broken news passing for fresh. **Changes** the worth of a better dish. **Noticed by**: the screen itself | One layer over the view a frame: a few drawn quads from one small texture kept between frames. The age and the margin are read when the link is settled, not each frame | None. It starts on; a costly look would start off, and this is not one |
| RS18 | **Its own setting.** "Live satellite views" [A], on by default at moderate risk; off leaves the watch (RS13) as the top tier | The shared rule on riskier behaviours | None | None |

**On the bad-link picture's honesty:** showing people "where they were" on a live map means hiding their true place between frames.
That is the point, and it is the costlier half: it needs a drawn copy of each pawn's last-sent place. If the recording shows it
costs too much, the cheaper form [A] is the age stamp, the noise and the blocks over a live map, with a plain line: "picture 14 s old".

## Others' satellites (RS19 to RS24)

| Row | What | The four questions | Cost | Risk |
| --- | --- | --- | --- | --- |
| RS19 | **Towns and factions launch their own**, where their kit allows it (a town's radio kit already may hold a satellite part: LR1). Dated, from the living region, never a roll | **Lets** the world be watched as well as watching. **Changes** nothing by itself. **Noticed by**: the planner's globe, radar that watches orbit (RD33) | A satellite is one world object; its passes are kept a day | None |
| RS20 | **What a watcher does with it** [O, card of 10 Dec 2026: "Better-aimed raids, setting on"]: a hostile faction that imaged the colony in daylight within the last days sends raids and strikes better aimed (at what it saw, not at what is there now) | **Stops** the player being safe unseen. **Changes** where valuables stand under an open sky. **Noticed by**: the raid's letter ("they knew where the generators were") | A stored summary a faction, made when its picture would be | Moderate: better-aimed harm, warned and counterable. Its own setting, on by default |
| RS21 | **The player is told.** An alert while a known hostile recon satellite is overhead; its pass times in the planner; unknown ones stay unknown until radar finds them (`OrbitWatch`, RD33, built) | **Lets** the player plan around a pass. **Noticed by**: the alert, the planner | The kept passes | None |
| RS22 | **Hiding from a pass.** Under a roof, under smoke, in darkness (from RS1), with engines and generators cold (from RS2), radios quiet (from RS4), a jammer running (against RS3). Each is the payload's own rule run the other way; nothing new is invented | **Lets** the player deny a picture. **Stops** nothing. **Changes** the colony's day around a pass. **Noticed by**: the watcher's picture | The same read as the picture | None |
| RS23 | **Shooting one down**, as an optional tie-in: IRBM's anti-satellite missile and our own air defence where a weapon reaches orbit ([air defence tie-ins](../signals-and-defence/air-defence-tie-ins.md), AD6). Never needed for recon to work | **Lets** the player end a watch. **Noticed by**: its owner, as an act of war | An event | High for the owner of the satellite; the weapon is another mod's |
| RS24 | **A recon satellite wears and ends** as ours do (`SatelliteLifeRule`, setting `satellitesAge`, built), and its close looks use a little manoeuvring fuel [authored] when it is turned off its track | **Stops** one launch serving for ever. **Changes** recon into upkeep. **Noticed by**: the planner's fleet wear (SPL10) | None new | Low, and warned |

## How the first slice was built

Slice 4 of [the round's build order](../archive/satellites-and-computers-2026-12-10.md#one-build-order-for-the-sessions-that-build), 11 Dec 2026: Radio
Framework 0.398.0 and Framework 0.613.0. What differs from the rows above, and the choices made in building it:

- **The recon satellite is the Radio's satellite with a camera part** [A], not a world object of its own: its kind
  (`PhobosRadio_SpaceKindRecon`) names a world object Def of its own, `PhobosRadio_ReconSatelliteInOrbit`, of the same class
  (`WorldObject_PhobosSatellite`), whose one part is the camera (`WorldObjectComp_ReconCamera`). So passes, the sky link, ageing, the planner and
  the silo are what every satellite of ours already has, and the camera is the kit's first part, as SK7 meant parts to be.
- **The kit gained one piece** (Framework 0.613.0): `WorldObjectComp_PhobosSpacePart`, a part whose `Look` the kit's base calls each look, so a part
  needs no tick of its own.
- **The download is the telescope's, shared** [A]: the loop that sends a satellite's data down over the last look (home stations, then far ground
  stations by microwave) moved into `SatelliteSky.SendDown`, and the telescope and the camera both use it, with the same channel count
  (`DataChannels.BeginLook`, so neither clears the other's). The recon satellite's downlink is the mail satellite's bands and modems with an 8 dBi
  antenna [authored]; **the microwave downlink and the tracking dish of RS7 are not built**. At 64 to 400 kbit/s a ten-minute pass carries about 5 to
  30 MB, so a pass brings one wide look at best, and a close look takes several.
- **What dims a picture (RS1)**: night (the game's sun glow under 0.3 [A]), the sun's height and how far off the track a tile lies. **Cloud and
  smoke are not read yet**: D'thorga Weather has no world-scale cloud to ask, and smoke exists only on loaded maps.
- **What a picture holds** [A]: the world's objects at the tile when it is taken (towns, ruins, camps and other sites, wrecks, road fights and
  ambushes, caravans, road travellers, coasters and boat voyages), with a town's siege and hard times from the living economy (hardship of 1.15 or
  more [authored]). Never the player's own homes.
- **A wide look is taken of a place with something on it** [A], at most once in 12 hours [authored] whatever took or holds the last one, so one town
  does not fill the memory lap after lap. A close look is taken of the place asked for, things there or not.
- **The figures of `ReconRule`** [authored]: a close look four times as sharp as a wide one; a quick look a quarter; the strip's edge keeps half
  the detail, the lowest sun half; plainness 4 for a town, 2 a camp or ruin, 1.5 a fight, 1 a convoy, 0.75 a wreck; a reader by eye needs 1; a
  siege shows from sharpness 1, hard times from 2; reading takes a quarter of an hour, an hour or two. RS5's sizes and RS6's 2 GB are as the rows
  give them. The strip is two tiles either side [authored].
- **Reading by eye** is Research work at a research bench, after the sky's strips (priority 103 [A]); whole pictures before quick looks, oldest
  first. One mark a place, the newest picture's; it shows two days at full strength, then fades to a quarter and is forgotten at 60 days [authored].
- **The economy's "known" gate (RS12)** is met at the quadrum the picture was taken in, counted back from now by whole quadrums (an approximation
  at a quadrum's turn).
- **Not built here**: sending a mark on by mail as a survey package (RS11, MD10); crosslinks to another satellite (RS8); cloud and smoke (RS1).

**The owner's answers on the slice's cards, 11 Dec 2026** [O]:

- **Add a microwave downlink**: the UHF downlink with an 8 dBi antenna stays only until RS7's microwave downlink and tracking dish are built,
  so pictures come down faster. The camera part, its own world object Def and the 2 GB memory stay.
- **The picture figures stay, as one of three to choose from** ("Offer the ability to choose from all three, maybe?"): built the same day,
  in Radio Framework 0.399.0, each satellite's **Sweep** button picks narrow and rare (1 tile, 24 hours), standard (2 tiles, 12 hours, the default) or broad and often
  (4 tiles, 6 hours); saved with the camera part as `PhobosReconSweep`. A choice for each satellite in orbit, not a mod setting [A], so a
  player can fly one of each. No pictures under a sun glow of 0.3 in any.
- **Reading and marks stay**: any research bench, no power; marks fresh 2 days, gone at 60; hard times from 1.15. **"This should tie in with
  our later servers idea too, for automated readings and the like"**: once the computers kit's servers exist, a server reads pictures
  without a colonist (a reader that is not by eye, with its own sharpness need).
- **Next: the other payloads** (RS2 to RS4, RS13 to RS24), before RS10's live view.

**Cost, as built**: nothing a tick. Each 250 ticks, for each recon satellite at work, one walk over the world's objects with a few sums each, and a
picture for each place it crosses; the download only with pictures aboard and over a home or a far ground station, through the telescope's own
path. Marks are drawn only while the world map is shown, one a place read. The memory alert is settled at each look.

**What a next game would need**: `ReconRule` is game-free. A next game needs its own reader of what stands at a place, its own link to bring a
file down, and its own way to mark a place on its map.

## How the other payloads were built

Slice 8 of [the round's build order](../archive/satellites-and-computers-2026-12-10.md#one-build-order-for-the-sessions-that-build), 11 Dec 2026: Radio
Framework 0.402.0 and Framework 0.617.0. What differs from the rows above, and the choices made in building it:

- **The payloads are upgrades of the recon satellite, fitted before launch** [O, the owner's card of 11 Dec 2026: "Upgrade the existing one", over
  three new satellites, the agent's lean, and two payloads a satellite]. Each is a `PhobosBuildingUpgradeDef` on the recon satellite item, with its
  own research: infra-red imaging (1,800), signals listening (1,500), imaging radar (3,000, after radar) [authored]. A constructor fits it while the
  item lies on a home; it adds what it is made of to the item's weight. Power aboard is not counted [simplification].
- **The kit gained what that needs** (Framework 0.617.0): building upgrades on an item (an unowned item on a player's home counts as the player's),
  a launcher noting what was fitted to the item it is loaded with (the game's refuel uses the item up), and a thing in orbit keeping that list
  (`Fitted`, `Has`, `Grants`), each saved under a name of its own.
- **Its picture changes with what is fitted** [O: "One try each" of the paid service, 11 Dec 2026]: three tries, one for each payload, the radar's
  shown first, then the infra-red camera's, then the receiver's; they wait on the Picks page.
- **Each payload takes its own pictures**, deduplicated by sense, so carrying more fills the memory faster; the Sweep narrows all of them.
  **The player switches each on or off** (Radio Framework 0.403.0) [O, the owner's card of 12 Dec 2026: "The player picks which are on", over the
  agent's lean of each taking its own with no switch, and one picture a place a pass]: a button for each sense, the camera's included, shown when
  the satellite carries more than its camera, with that payload's picture. One switched off takes nothing and keeps nothing; switched on again,
  it starts at the next place it passes. A close look asked for is taken by the first switched on that can: the camera by day, else infra-red,
  else radar [O, the same day's card, as built].
- **The figures** [authored]: heat half the camera's detail and half its sizes (10 MB wide, 100 MB close, 0.25 MB quick); radar three quarters its
  detail and twice its sizes (40, 400, 0.5); both take pictures day and night. Plainness by sense: in heat a town 4, a camp or fight 3, a convoy
  1.5, a wreck 0.5, a ruin 0.25; to radar a town 4, a ruin or wreck 2, a fight 1.5, a camp 1, a convoy 3 with vehicles or boats and 0.5 without.
  Hard times show in light and heat, never to radar. A radar picture takes half as long again to read.
- **What counts as metal** is read from the thing [A]: a coaster, a boat voyage, a road party with a vehicle riding along, a caravan with a vehicle.
- **Signals listening (RS4)** [A]: a log of a quarter of a megabyte **for each place heard** (RS5's 2 MB a pass, cut by place so the marks and the
  reading work as for pictures), each place again after six hours, eight tiles either side. What is heard is worked out, never rolled: a town's own
  set, or the set a camp's or a party's faction carries, sending its power through 0 dBi toward the satellite [authored], over the slant range and
  free space (`ReconRule.HeardDbm`), logged above -120 dBm, clear from -110, strong from -95 [authored]. Bands above HF only [simplification: from
  orbit most HF turns back off the sky]. A set that sends is heard on any pass [simplification: no schedule of its calls is kept]; one that only
  listens is not. A town heard counts as heard of for the economy (RS12) [O, the owner's card of 12 Dec 2026, as built]. Never the player's own.
- **Marks** are kept for each place and sense; the map draws one patch a place, in the colour of the newest, and its card lists every sense's.
- **Not built here**: radar warning receivers hearing the radar, and jammers spoiling it (RS3): nothing over the world map listens for a radar yet,
  and no jammer there works its band; both come with others' satellites (RS22, slice 11). The signals log does not yet feed direction finding (EW12).
  Cloud is still not read (RS1). The microwave downlink (RS7) is the next piece.

**Cost, as built**: nothing a tick. Each look, one walk over the world's objects shared by every sense the satellite carries, then a few sums for each
place in each sense's strip; a listen sums one free-space loss for each band of a station in its strip, after the six-hour wait is checked. Marks by
place are gathered again only when the marks change.

**What a next game would need**: as for the first slice; the senses' rules (`ReconRule`) are game-free, and a next game reads its own transmitters.

## How the fast downlink was built

Radio Framework 0.410.0, on the owner's card of 11 Dec 2026 ("Add a microwave downlink"). The UHF downlink stays, for homes without the gear.

**The three questions.** It **lets** a home with a satellite dish and an X-band receiver bring down a recon satellite's whole memory in a pass or
two, so close looks and the watch of RS13 become practical. It **stops** nothing a player had: without the gear, pictures come down by 70 cm as
before. It **changes** the ground station from a mail post that catches a few pictures a pass into the colony's eye, and gives the satellite dish
and a station's upgrade a reason beyond mail. **Noticed by**: the satellite's inspect text (which station hears it, how much a pass brings, or what
is missing), the pictures' letters coming sooner, and the world map's line between the satellite and the home while data crosses. The passes
window and the planner show it since Radio 0.418.0 (below).

- **A band for satellites alone** [A]: `PhobosRadio_XBand`, 8,025 to 8,400 MHz, the Earth exploration-satellite service's space-to-Earth band in
  the ITU Radio Regulations [to the agent's knowledge, unverified]. A new `BandDef.skyOnly` keeps it to a hop to or from a satellite: no call along
  the ground, to a home in orbit or off the moon ever uses it, so a station given it never calls another on it.
- **On the ground, an upgrade on the station and one on the dish** [O: "A dish upgrade as well", the owner's answer on the Decisions page,
  12 Dec 2026; Radio 0.410.0 had the dish work X-band as it stood]: the **X-band receiver** (a base station or radio terminal, after Recon satellites
  research; gear in the case, so no picture) gives the station the band and its modem, as the aviation transceiver gives the air bands. Since Radio
  0.412.0 the 3 m satellite dish has the band only with its **X-band feed** upgrade (the same research), at 45 dBi [authored: a 3 m dish at 8.2 GHz
  with an aperture efficiency of 55 % gives 45.6 dBi]. The feed is drawn on the dish's turning head, a ribbed horn with its converter in place of the
  plain feed (one paid picture, on the Picks page), and the upgrades' window now draws the head too (`CompSkyMount` as an `IPhobosUpgradePicture`, a
  head part's `with` and `without`), so the feed is seen before it is paid for.
- **The passes window and the planner** [O: "Yes, in a later slice", the same day], built in Radio 0.418.0: a home's card in the passes window
  adds a row for the fast downlink beside the 70 cm take [A: one row of two tiles, "Fast down" for the card's pass, then "Fast down now" while it is
  up or "Fast down in a day"; the tile's tip names the station], or a note of what the home lacks. Sorting by the most carried takes the more of the
  two. The planner's needs view gives each home one more line while a satellite with a fast downlink is in orbit [A]: about how much all of them bring
  in a day and by which station, or what the home lacks, in the caution colour. **Cost**: nothing new a frame. Both windows read their figures when
  they read afresh (every 250 ticks while open), from `SatelliteSky.Downlink`, whose link is kept a look and whose pass is summed once.
- **Converted down at the feed** [A]: a new `BandDef.coaxMHz` says the frequency a band travels down the coax at. X-band's is 1,200 MHz [authored],
  as a downconverter at the feed gives it, so 20 m of the plain coax loses about 4.6 dB instead of about 12. Every coax loss goes through it
  (`FeedlineService`, the coax view).
- **A second radio aboard, for down only** [A]: the payload's new `downlinkRadio` (`PhobosRadio_SatelliteReconDownlinkX`): X-band, 5 W into 6 dBi
  [authored, near small imaging satellites' figures to the agent's knowledge]. The mail radio and every mail, telescope and planner path are
  untouched. `SatelliteSky.SendDown`, shared by the camera and the telescope, now also asks `SatelliteSky.Downlink` and sends by whichever carries
  more over the look. The receiver serves nothing else, so it takes no channel from the station (as a far ground station's channels serve
  nothing else). Satellites already in orbit have it, since it is read from their payload's Def.
- **The modem** [A]: `PhobosRadio_DataXBand`, 40 MHz wide, steps 30, 70, 95 and 125 Mbit/s at 2, 8, 11 and 14 dB, in the shape of DVB-S2's
  thresholds [to the agent's knowledge, unverified; speeds and shortfall authored]. A new `RadioModem.bands` keeps a modem to the bands it names,
  so it never runs on military UHF, whose 175 MHz would otherwise hold it.
- **What it carries** [agent's arithmetic, from the figures above]: a base station (noise figure 6 dB) on 20 m of coax hears about −75 dBm
  overhead at 400 km, 12.6 dB above the noise in 40 MHz: 95 Mbit/s. It falls to the lowest step near 12° up and carries nothing lower. The dish's
  antenna preamp adds about 9 dB. A good pass brings a few gigabytes, more than the 2 GB memory holds. Doppler costs nearly nothing: its shift is
  small beside 40 MHz. Rain is not counted on X-band [simplification: a few dB in a downpour at 8 GHz].
- **Cost** [A, for the owner's measure]: nothing for a satellite with no downlink radio. For a recon satellite, one link budget for each station of
  each home once a look (250 ticks), kept; a pass is summed once, as for the mail radio.

## Where the code would go

- **Radio Framework** (content and what is radio): the payload Defs, the pictures' workers, the download, the watch, the live view.
  A folder of its own, `src/PhobosRadio/Recon/` [A].
- **Framework, the satellite kit**: the kind, the payload part's base, the passes (SK rows).
- **Framework, the UI kit**: the bad-link layer as a kit piece (`KitFeed` [A]) so the road camera, the radar picture and a modder's
  screen can use it; the watch window on `KitPanel`; marks on `KitGlobe`.
- **Game-free rules with tests**: a picture's size and what it finds (`ReconRule` [A]); what dims it; the bad-link look's three
  figures from a margin and an age.
- **Tie-ins**: Weather (cloud), IRBM (shooting down, and reading its satellites as watchers), each optional and in its own assembly
  where another mod's types are named; the [tie-in register](../tie-in-register.md) gains its rows when they are built.

## What a next game would need

The rules are game-free: sizes, what dims a picture, the look of a poor link. A next game needs its own "what is at this place"
reader and its own way to draw over a view.

## How others' satellites were built

Radio Framework 0.413.0 and Framework 0.630.0, the first slice of RS19 to RS24 (the owner's word of 12 Dec 2026: "go ahead with RS19 to RS24").

**The four questions.** It **lets** the world watch the colony as the colony watches it, and gives the planner and orbit radar something to find.
It **stops** nothing yet: a hostile satellite only watches until RS20 is built. It **changes** what the player thinks of the sky over a home.
**Noticed by**: a letter at each launch, the planner's globe, the alert while a hostile one is overhead, and orbit radar finding one (RD33).
**Cost**: once a day, a sum for each faction of a high enough level over its towns that work satellites; the satellite itself is the kit's look
every 250 ticks; the alert reads one list kept for 250 ticks.

- **Their own world object, not ours** [A]: `WorldObject_PhobosWatcherSatellite`, on the satellite kit's orbit, with the faction set at launch
  (`Orbit.Launch`'s `faction`, unused till now). Every path that treats a satellite as the colony's (relays, mail, pictures, passes window,
  call signs, letters) asks for the Radio's own class, so none of them can take theirs by mistake. The kit learned whose a thing is
  (`Ours`, `KnownToPlayer`): the colony's cover and launch windows count only its own, and the globe draws only what the player knows of.
- **When a faction launches, from the living region, never a roll** [A, every figure authored]: a faction of the industrial level or higher
  saves from its towns that work satellites (LR1's satellite part, or its main station; a besieged town saves nothing), 6 silver a person a
  year, through the towns' own savings rule (`TownChangeRule.Saved`). At 4000 silver it launches from its oldest such town, while it has fewer
  working ones up than its level allows (industrial 1, spacer and above 2). The heading follows from the faction and its count of launches.
  The living economy's output does not weigh it yet; a later slice could.
- **What the player is told** [A]: a letter at launch, threat-coloured for a hostile faction, only when the player knows of it; with
  "Orbital objects are found only by radar" on (RD33), it is unknown until a surveillance radar finds it, at its own place and height
  (`OrbitWatch` now watches another faction's kit satellites as well as Odyssey's orbit). An alert while a known hostile one is over a home,
  high enough to see it (RS21). The planner's globe lists known ones below the colony's own, in red, with their next pass; their tracks are drawn.
- **Wear** (RS24, in part): their kind is a low orbit like ours and wears as ours do, while "Satellites age" is on; one gone dead makes room
  for the next launch. Close looks off the track and their fuel are not built.
- **A setting**, "Other factions launch recon satellites", on [A: the design's "the whole behaviour has a setting"]. Off: no more go up.
- **What a watcher does with it** (RS20, Radio 0.414.0) [O: the owner's card of 10 Dec 2026, "Better-aimed raids, a setting, on"]: at each pass
  over a home of the player's by day (once a pass; none again within two hours [authored]), it pictures the colony's generators, batteries and
  turrets [A: what a raid would go for, and what a camera from orbit tells apart] under the open sky, and keeps the newest picture of each home
  for each faction. A raid the storyteller sends from that faction, hostile, within five days [authored] of the picture, goes first for what
  was seen and still stands, through the jammer hunt's lord (`LordJob_PhobosForJammer`, now for several things at once, moving on at half
  their health together [authored]), and then on with the game's whole assault. Only raiders sent to assault the colony are turned; a siege
  or any other plan keeps its own, and a raid a jammer hunt has claimed goes for the jammer. The raid letter ends with a line saying they
  knew. A message at each picture says how much was seen and hidden, when the player knows of the satellite. Setting "Hostile satellites
  aim raids", on. Strikes are not aimed by it yet: we have no strike of others' to aim. **Since Radio 0.573.0 a great work pictured while it was
  built is gone for before all of these**, for up to three hours [O, card `yd-raid-first`]
  ([as built](../archive/strategic-submarine-yard.md#as-built-raiders-go-for-her-first-for-a-while-28-dec-2026)).
- **Hiding from a pass** (RS22, for their camera): the camera's own rules run the other way. Nothing is pictured below the least light (the
  game's sun glow of 0.3, RS1's figure); a roofed cell, or smoke thicker than a quarter of the game's blind smoke [authored], hides what
  stands there. Their satellites carry only the camera, so cold engines, quiet radios and a running jammer (against RS2 to RS4) wait for
  others' satellites carrying those payloads.
- **Cost of RS20 and RS22**: at each daytime pass of another faction's satellite over a home, one look over the colony's buildings on
  that map (the game's own list) and a roof and smoke read for each generator, battery or turret; a raid reads one short list.
- **Fuel for turning off the track** (RS24, Radio 0.415.0) [A, figures authored]: a close look asked of a place beyond every strip, but within
  six tiles of the track (three times the camera's strip), is taken by turning the satellite, at the sharpness of a strip's edge
  [simplification]; each turn uses one of twenty in its life, spent only once a picture is taken. Out of fuel, it pictures only along its
  track, as before. The inspect text counts what is left; the planner's fleet view does not show it yet. Others' satellites take no close looks.
- **Ending a watch (RS23)** [O: the owner's answers of 12 Dec 2026, "Both: the dazzler first, the missile later", and for the dazzler
  "Automatic while powered"]. **The dazzler** (Radio 0.416.0): a 2x2 building after its own research (recon satellites and laser links)
  [A]. While powered and under the open sky, a known hostile faction's recon satellite over its home takes no picture of the home that pass;
  it draws 150 W waiting and 6 kW while a hostile one is overhead [authored]. It aims only at what the colony knows of (RD33's setting), and
  starts no war [O]. One paid picture. Cost: every 250 ticks a read of the kept list of satellites overhead; at each daytime pass a look
  over the colony's buildings for a ready dazzler. **The missile**: a later slice, its shape chosen by the owner's cards of 12 Dec 2026 [O]:
  - **Hostile owners only**: it fires only at a known satellite of a faction already hostile to the player, so no goodwill is lost (the war
    is already on). A friendly or neutral faction's satellite can only be dazzled. **Since Signals and Society 0.605.0 the same launcher also strikes
    places in orbit that Hard Burn puts there** ([things in orbit](../archive/things-in-orbit.md#piece-3-as-built)); there, anybody not hostile is asked about and warned first.
  - **A launcher and missiles**: a launcher building loaded with missiles the colony crafts, one missile a shot, at a high-end parts cost
    [figures to come, authored]. The launcher stays and is reloaded.
  - **The player orders each shot**: a button on the launcher lists the known hostile satellites within its reach on their next pass. It
    never fires by itself.
  - **One paid picture, high quality, for the launcher building**, and **the missile item has its own paid picture** too (the owner, the
    same day: "Yes, it does") [A: one high-quality try, as for the launcher].
  - **The launch learns from DMS's** [O, the same day: "I FUCKING LOVE how their missiles launch"]: **our own effects only**, no tie-in to
    Fortified's; **hot launch at first, a cold launch from a silo by the launcher's upgrade**. It is to be the first user of
    [one launch kit](../archive/launch-kit.md) for all our missiles and rockets (the owner's wish to unify them). The silo upgrade is drawn on the
    launcher, so it needs its own picture.
  - As with the dazzler, the satellite must be known (RD33). A destroyed satellite frees its faction to launch again out of its savings
    (`GameComponent_PhobosWatchers`). IRBM's anti-satellite missile is an idea only: never its code, names or art.
- **The feed's picture, again** (Radio 0.417.0) [O: the owner turned down the first, one medium-quality try, "does not do the dish in
  question, justice"]: a second round of three high-quality tries (US$0.654), a cream-capped horn on a steel plate where the struts meet,
  drawn at 0.6 cells. The owner picked try 2 and kept tries 1 and 3 as variants [O: "Tries #1 <-> #3, for many different variants"]: a
  sky part's new `variants`, one to each building by its id.
- **An idea of the owner's for a later round** [O, 12 Dec 2026: "The dish everything sits on could be a basis for other things too"]: the
  steel mounting plate at the focus as a shared base, so other feed-end gear (another band's feed, the preamp or the cooler) is drawn on it.
- **The missile, as built** (Radio Framework 0.421.0) [C]: research `PhobosRadio_SatelliteMissile` (3,000, after recon satellites);
  the missile is crafted at the fabrication bench (plasteel 40, steel 60, six industrial and two spacer components, chemfuel 150, 24,000
  work, crafting 8) [authored]; the launcher is 3x3, not under a roof, 200 W, and holds one missile, loaded by haulers. Its button lists
  every known hostile satellite, each choice it cannot take greyed with its reason (in reach now, at its next pass, too high, never over
  this home) [A: every button stays in view]; the reach is 1,000 km [authored, about the reach of the real SC-19 class, roughly 865 km
  (Secure World Foundation)]. "Now" needs the pass to last at least the missile's flight (600 ticks) [authored] (`InterceptRule`). No roll:
  a missile fired in reach always hits [O: honest data, not dice]. The shot is kept by `GameComponent_PhobosWatchers`, which destroys the
  satellite when it arrives and sends a letter. The silo upgrade (`PhobosRadio_UpgradeMissileSilo`) swaps the picture and gives the cold
  launch. Four paid pictures, one high-quality try each (US$0.82 in all).
- **Still open**: nothing of RS23. The passes window and planner show the fast downlink since Radio 0.418.0.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X25: RS17's distortion on a poor link applies to every screen, a desk's and a device's alike.

**Linked from [the F-35B's signature and sensors](../aircraft/vehicle-f35b-signature-sensors.md)** (23 Dec 2026; JS9 built 28 Dec 2026, Signals and Society 0.569.0): an aircraft's camera takes close pictures of what it passes, brings them home itself and hands them to this record's picture chain, read at the same desks (`AircraftPictures`); JS13: the satellite kit is to gain a navigation constellation, in a record of its own (the owner's answer of 23 Dec 2026, card `f35-navigation`).

**Linked from [signals intelligence](../signals-and-defence/signals-intelligence.md)** (29 Dec 2026; **all three are built since 30 Dec 2026**, Radio 0.609.0 and 0.611.0, with a satellite that follows up what is heard, [as built](../signals-and-defence/signals-intelligence-slices.md#where-they-send-from-slice-si-s4-30-dec-2026)): RS4's log is the first intercept file, and nothing reads it yet. Three things are planned there, none built: its log follows a ledger of real traffic, where today it takes every station as transmitting all the time (SI1); the log joins direction finding (SI9, slice `si-s4`); and picture fusion gains the signals layer (SI12). **How RS9's and RS10's readings are told has changed** (SI56 to SI60, slice `si-nf-s1`, built 29 Dec 2026, Radio 0.591.0): a reading that finds nothing new says nothing, and the rest come as one line and one report a batch. In the owner's save, 850 of 1,002 kept messages were work-ups, and 585 of those said nothing had changed. The work-ups stay automatic, as the owner chose on 13 Dec 2026; only the telling changed, and what counts as a change: things are compared across every sense at a place, and only a picture sharp enough to have shown a thing says it is gone.

## Status until 30 Dec 2026

The opening as it stood before the records were sorted, kept for its history and its links.

**Status (12 Dec 2026):** the first slice is built (Radio Framework 0.398.0, Framework 0.613.0): RS1's camera, RS5 to RS7, RS9, RS11 and RS12,
with RS1, RS7, RS8 and RS11 in part ([how it was built](#how-the-first-slice-was-built)); each satellite can choose its sweep (Radio Framework 0.399.0).
**RS10, the work-up on a computer, is built** (Radio Framework 0.436.0; [as built](../mail-and-data/computers-kit.md#the-recon-work-up-as-built-radio-framework-0436)).
**What the pictures found is told in one gathered report** since Radio Framework 0.591.0 ([signals intelligence](../signals-and-defence/signals-intelligence.md), Part 0).
**The other payloads are built** (Radio Framework 0.402.0, Framework 0.617.0): RS2 and RS4, and RS3 in part, as upgrades fitted to the recon satellite
before launch ([how they were built](#how-the-other-payloads-were-built)), each switched on or off by the player (Radio Framework 0.403.0).
**The fast downlink is built** (Radio Framework 0.410.0): RS7's microwave downlink and tracking dish, on X-band ([how it was built](#how-the-fast-downlink-was-built)).
**Others' satellites are built in part** (Radio Framework 0.413.0 and 0.414.0, Framework 0.630.0): RS19 to RS21, and RS22 for their camera
([how they were built](#how-others-satellites-were-built)). **RS24 is built**: wear by the kind, and fuel for close looks off the track (Radio Framework 0.415.0). **RS23's dazzler is built** (Radio Framework 0.416.0), and its missile (Radio Framework 0.421.0, with the [launch kit](../archive/launch-kit.md)). Not built: RS13 to RS18 (RS10 is built, as the line above says; corrected 29 Dec 2026). Rows RS1
to RS24. Both rounds of the owner's cards and the build order are in [the round's page](../archive/satellites-and-computers-2026-12-10.md).

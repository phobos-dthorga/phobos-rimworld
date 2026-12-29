# Radios in everyday life, and the radar on the net (1 Dec 2026)

**Status (1 Dec 2026):** built overnight in Radio Framework 0.126.0 to 0.131.0: every row of "work at the desk", "gear and surroundings"
and "radar and radio together" except **RR4** (talked down in bad weather), which waits for our own flight. Recreation (RE1 to RE6) is
recorded only, on the owner's word. [As built](#as-built).

The owner, 1 Dec 2026: "I want to work on more emergent gameplay involving our current radio functionality, things like pawns
interacting with radios available to them either in their gear or environs whether it's for recreation or other uses. I want some
spontaneity without me having to do all the manual, ordering around", and "I would also like for pawns to take-up radio stations and
terminals likewise which at the moment, sit empty, unless manually ordered". Then, after the agent's ideas: "what about integrating any of
this with the RADAR functionality?", and the go: **"Let's implement all of the following while I get some sleep, as far as you can proceed
without me: Ideas: work at the desk; Ideas: gear and surroundings; Ideas: radar and radio together. Just make sure to document everything
too, including the 'Ideas: recreation'"** [O]. Questions go to D'thorga Companion's Decisions page.

Every figure here is the agent's, authored [A], unless marked [O]. This record follows the radio's rules (`src/PhobosRadio/AGENTS.md`):
every row states its cost before it is built; nothing runs every tick for a whole map; it builds on
[life on the air](radio-life-on-the-air.md), [the radar record](../signals-and-defence/radar-and-air-defence.md) and
[relays](../radio/radio-advice-and-relays.md#relays).

## Read this first

- **Why desks sat empty** [C]: Radio watch was not ticked for colonists already in a colony when it came (Radio 0.73.0), and a watcher
  leaves once anyone with a hand-held in touch is listening; the only radio pastime (a chat with a radio friend) needs a friendly settlement
  with radio in reach; every other use of a desk is started by an event or by the player; a terminal fills only with a vehicle or turret
  to drive.
- **Recreation is recorded, not built** [O]: RE1 to RE6 wait for the owner's word. RE1 is built since 30 Dec 2026, at a desk only (Radio 0.610.0, [the intercept desk](../signals-and-defence/signals-intelligence-slices.md#the-intercept-desk-slice-si-s3-30-dec-2026)).
- **No new buildings or buttons** [A]: everything here uses the game's and our own desks, scopes, hand-helds and jobs, so nothing waits
  for art. A row that would need a picture says so.

## Ideas: recreation (recorded only)

**RE2 and RE6 are taken up** in the design of [a radio station for music and talk](../radio/radio-broadcast-station.md#b-listening) (4 Dec 2026), which would give them something to listen to.

| # | Idea | What the player sees | Cost | Risk |
| --- | --- | --- | --- | --- |
| RE1 | **Scanning the bands** (shortwave listening) | A colonist turns the dial for fun at a desk or on a hand-held; no radio friend needed. They log what they hear (beacons, rare stations, an expedition, a weather bulletin) and now and then find something: a listener card, a station new to the Log, an overheard caravan. HF desks hear most | A joy giver, asked only when the game seeks recreation for a colonist; reads lists already kept (beacons, rare stations, the HF outlook) | None |
| RE2 | **A receiver in the rec room** | A cheap shortwave receiver to build, recreation furniture like the television: music, news and the trade net from settlements in reach; social in a group; quiet when the bands close | A building with the game's watch-building recreation; **needs a picture** (the GPU queue) | None |
| RE3 | **The band is open** (RN36) | When the HF forecast shows a rare opening, radio lovers drop their recreation to chase far contacts, cards and awards | Once a game hour against the forecast, which is kept an hour | None |
| RE4 | **Morse practice** | A colonist practises at a station with a Morse key; better, cleaner Morse over time; the key's tap heard nearby | A joy giver; a skill-like record of practice | None |
| RE5 | **Kids playing radio** (Biotech) | Two children with hand-helds play "radio" across the base: play, a little learning | The game's child play, asked by its own pace | None |
| RE6 | **The radio for company** | A colonist working alone far out with a hand-held in touch has it murmuring: a small mood lift for lone work | A thought worker reading the net's cache | None |

## Ideas: work at the desk

| # | Idea | Built as | Cost | Risk, setting |
| --- | --- | --- | --- | --- |
| RE7 | **Radio watch that runs itself** | Once per colonist (remembered in the save, so an untick stays), Radio watch and Radar watch are ticked at the lowest priority for every free colonist able to do them. At night (22:00 to 06:00) a night owl with the work takes the watch over others | Once a game hour, a walk over the home maps' free colonists not yet seen; the night rule reads one trait per colonist when the work is asked | Low (some time at the desk). **"Everyone keeps radio and radar watch"**, on |
| RE8 | **The morning band report** | At 07:00 whoever listens at a map with an HF station logs the day's HF outlook in plain words: each band open, how far and which way, or closed | Once a game day a map: the forecast, already kept an hour | None |
| RE9 | **Listening to the region** | Whoever is on watch overhears other people's business, now and then (about every 6 days [A]): a settlement in reach calling its allies for help (if they are ours too, a request to send someone in person, as a runner brings), or a trader caravan setting out (a choice to ask it to call here instead) | One roll a game hour while someone listens; the reach list kept an hour | Low. Rides on **neighbours' calls** |
| RE10 | **Tinkering** (RN23) | A colonist who loves the radio (a callsign, Crafting not disabled) spends some recreation tuning a station: re-tuning the aerial, resealing connectors. The station gains a little (+1 dB [A]) for three days, shown in its pane | A joy giver; the station keeps one tick count; the gain is read where the station's ends are made, when the net recomputes | None |
| RE11 | **Keeping the logbook** | A desk job while QSL cards wait: an hour sorting them, after which the next friendly visit brings every card waiting | The bureau's own count, read when work is asked | None |
| RE12 | **Net control in a fight** | While hostiles are on a home map, a colonist with Radio watch goes to a station's desk as net control: sightings are called again when a group moves to another side, and a relayed call for help is passed on at once | The sightings' own look, every 250 ticks, only while hostiles are on the map | Low (a colonist at a desk in a fight). Rides on **Colonists take cover on a sighting** |

## Ideas: gear and surroundings

| # | Idea | Built as | Cost | Risk, setting |
| --- | --- | --- | --- | --- |
| RE13 | **A radio for the sick** | A colonist in a medical bed with no hand-held of their own: a colonist with Doctor work brings one from storage into their pack, so company through the night (RN9) and calls for help reach them | A work giver, asked at the game's own pace; one look for a stored hand-held | None |
| RE14 | **Found radios** | Ruins on a map may hold an old hand-held, battered, once per map (25% [A]). Whoever first takes it up reads its last log: an item stash's place, as the game's own opportunity quest | Once per map, when it is first looked at; a comp on hand-helds that ticks never | None |
| RE15 | **Campfire radio** | A caravan resting at night with a radio and two or more colonists gathers round it: a mood memory for the night | Once a game hour, the caravans | None |
| RE16 | **The Elmer** | A colonist new to the air on a radio chat or watch, with a colonist with a callsign in touch (desk or hand-held), learns twice as fast towards their own callsign, with a little Social; the mentor keeps a good memory | Read when hours on the air are counted | None |
| RE17 | **Radio hogs** | A colonist whose chat could not get a channel while an abrasive colonist held it thinks less of the hog | Read when a chat fails for want of a channel | Low (opinion only) |

## Ideas: radar and radio together

| # | Idea | Built as | Cost | Risk, setting |
| --- | --- | --- | --- | --- |
| RR1 | **Radar watch that runs itself** | RE7's ticking and night owls, for Radar watch; and **the radar alarm**: a raid the radar holds with nobody at a scope wakes the on-call colonist (asleep, Radar watch highest), as the radio's selective call does, with the game's broken-sleep memory | Once a held raid, one walk over the colonists | Low (lost sleep). Rides on RE7's setting |
| RR2 | **The radar calls it on the net** | When the radar holds a raid, whoever listens (scope, desk, hand-held) puts it on the net as urgent traffic: who, how many if known, which side, how long. When it lands, a second call; colonists in touch who do not fight take cover by the standing order, as for a sighting | Once a held raid, and once when it lands | Low. Rides on **Colonists take cover on a sighting** |
| RR3 | **"We saw them coming"** | When a held raid lands, those who heard the radar's call keep a good memory; colonists outdoors with no radio in touch are caught unawares | Once a raid landing, a walk over the map's colonists | Low (mood) |
| RR4 | **Talked down in bad weather** | An aircraft of ours landing on a home map in fog, rain or darkness with a colonist at a radar scope: the scope's operator talks the pilot down, a Log line and a good memory for both | **Not built**: our own flight (MV1) is not built, and Vehicle Framework's landing has no hook of ours yet | (none) |
| RR5 | **The last track** | Something falls on a home map (a transport pod crash, a ship chunk, an aircraft down) while a radar works: the Log and a message give where, from the radar's track; a downed person there is called in as a call for help, so the standing order sends help | Read when the radar's picture of the map is worked out | Low. Rides on **Colonists go to a call for help** |
| RR6 | **Watching the sky** | At night, a curious colonist (Intellectual not disabled) sits at a scope as recreation, following our satellites over: a good memory, a line in the Log | A joy giver, asked at the game's own pace, at night, with a satellite of ours up | None |
| RR7 | **Training on the scope** | A colonist on radar watch with a colonist of better Intellectual also at a console learns faster, and the colony's identification follows the better of them | Read on watch, once every 250 ticks | None |
| RR8 | **Weather on the net** | A warning of weather coming (calls ahead, RN28) is put on the net; when a flashstorm, toxic fallout or volcanic winter begins, colonists in touch who are outdoors and free go in (the take-cover job). **RD28's weather radar itself is not built** | Once a warning, and once a start | Low. Rides on **Neighbours and strangers call ahead** |
| RR9 | **Spotters when the radar is blind** | With no working radar, a colonist on a hill (a cell of the map's high ground) or a roof-free spot with a hand-held in touch reports raiders from twice as far as the ground sighting (RN17) | The sightings' own look | Low |
| RR10 | **"Turkey!"** | A green radar operator (Intellectual 5 or less) on watch now and then logs a flock of birds as a contact, then corrects it: "Turkey." At most once a day | Once a game hour per map with someone on radar watch | None |
| RR11 | **The track that should not be there** (Anomaly) | At night a contact closes on the colony on the scope; the watcher calls it, and nothing arrives. Rides on **Strange signals at night** (off) | One roll a night, with RN43's | Low (mood) |
| RR12 | **The radar is noisy** | A running radar's pulses are machine noise: clicks the noise blanker cuts | Checked against the machine-noise layers: see its status | None |

## As built

### Radio Framework 0.126.0: RE7, RR1, RR2, RR3

- **RE7 and RR1** (`Services/WatchRoster.cs`): a colonist is "seen" once, whether or not a work was ticked, so a colonist who cannot do
  either is not looked at again; night is the night company's hours (22:00 to 06:00), and a night owl must be awake, up and free with
  the work ticked. The radar's work is looked up by name, since the radar's Defs load with its pictures.
- **RR1's alarm, RR2 and RR3** (`Services/RadarOnTheNet.cs`), from the radar warnings' own look (every 250 ticks), once a held raid and once
  as it lands: the held raid saves whether it was announced and called, and who heard. Who calls: the colonist at a scope, else whoever
  listens to the radio (a desk first). With nobody, the radar's own letter still comes, as before. "Heard" is everyone awake in touch by
  kit (station or cross-band vehicle) at the first call. Test rows 920 and 921.

### Radio Framework 0.127.0: RE8, RE13, RE15, RE16, RE17

- **RE8** (`RadioBandReport`): a band is open when the forecast's rose opens it to any distance on any bearing; its farthest bearing
  names the way. Nobody listening, nothing is logged.
- **RE13** (`Work/BringRadio.cs`): a Doctor work giver (after tending, priority 20 in the type); a patient is one the game says should
  rest for their health and is in bed. The hand-held goes into their pack, which counts as worn (Radio 0.67.0).
- **RE15** (`RadioCampfire`): a caravan stopped at night (the night company's hours at its tile), once a game day each.
- **RE16** (`RadioOperators.Credit`): an over's two people are each other's company; the newcomer's hours are doubled and bring 200
  Social an hour [A]. Calls at a desk are not overs and count as before.
- **RE17** (`RadioHogs`, `RadioTalk`): a colonist in touch who is waiting for a channel (the net's "busy") and passes the chat roll a
  lone worker would; the grudge is the game's social memory, once a day for the same hog. Test rows 922 to 925.

### Radio Framework 0.128.0: RR5, RR6, RR7, RR10, RR11, RR12

- **RR5** (`RadarLastTrack`): read every 250 ticks from the radar warnings' look; a thing falling is one of the game's skyfallers (the
  radar's own list); "alone" means the only one to land on that map in that look [A], so a raid's pods (several at once) give no
  message. A downed colonist within 6 cells calls for help as one alone would.
- **RR6** (`Work/SkyWatch.cs`): the game's telescope recreation, at night (22:00 to 06:00), with a satellite of the player's in orbit, at
  a free radar console; Research work not disabled.
- **RR7** (`JobDriver_RadarWatch`): a better watcher (Intellectual) on radar watch at the same time doubles the other's learning [A].
- **RR10** (`RadarTurkey`): 15% an hour [A] with a watcher of Intellectual 5 or less at a scope, once a game day a map.
- **RR11**: a `RadioStrangeSignalDef` kind, GhostTrack, offered only where a radar watches; nothing arrives, as the record chose.
- **RR12**: the noise layers' function rule for our radar comp, first in the list: clicks, "a radar's pulses". Test rows 926 to 931.

### Radio Framework 0.129.0: RE12, RR8, RR9

- **RE12** (`RadioUrgent`, `RadioWatch.WantsWatcher`): "in a fight" is any active threat to the colony on the map; net control is the
  first colonist at a desk; a moved group is called again at most every 250 ticks [A]. Rides on Colonists take cover on a sighting.
- **RR8** (`RadioWeatherNet`): the conditions are a list in the rules Def (flashstorm, toxic fallout, volcanic winter, Biotech's
  noxious haze); a condition already running at the first look after a load is not called. Going in uses the take-cover job, for anyone
  in touch, outdoors and free (not only those who do not fight).
- **RR9** (`RadioUrgent.FirstToSee`): a spotter is drafted, standing still and outdoors; "the radar is blind" is no working radar on the
  map (a jammed one still counts as working). Test rows 932 to 934.

### Radio Framework 0.130.0: RE10, RE11

- **RE10** (`Work/Tinker.cs`, `CompRadio.TuneUp`): a recreation of its own kind (radio tinkering) for a colonist with a callsign and
  Crafting not disabled, at the nearest free desk of a station not already tuned; the gain is added at every antenna of that station
  (`RadioEndpoint.TunedDb`, read in `GainOn`), so every link from it and the link sheet show it. The station saves until when and who.
- **RE11** (`RadioQsl`): the bureau's delivery was split into gathering and placing, so a visitor's delivery is as before and the post by
  drop pod sends the same things. The job is Radio watch work (priority 50 in the type), offered while anything waits and the logbook
  was not kept within a day. Test rows 935 and 936.

### Radio Framework 0.131.0: RE9, RE14; RR4 not built

- **RE9** (`RadioRegion`; **since Radio 0.610.0 nothing is rolled**: it answers calls really sent and heard, [as built](../signals-and-defence/signals-intelligence-slices.md#heard-not-rolled-si-s35-re9)): help heard by radio is the runner's request (`ChoiceLetter_PhobosRunner.SetOverheard`), answered the same way;
  a diverted trader is the radio's own trader order, with the usual chance a hostile listener waylays it, at no goodwill and no cooldown
  (the caravan was going somewhere anyway [A]). Rides on Neighbours ask for help. Since 0.159.0 the request may be answered by radio too
  ([help by radio](radio-help-and-favours.md)).
- **RE14** (`RadioFoundRadios`): "ruins" are eight or more impassable buildings of no faction (walls, mostly) [A]; the radio is the rules'
  field set (the VHF hand-held), forbidden, beside one; read when it is worn, carried or in the pack of a free colonist, checked hourly.
  The quest is the game's `OpportunitySite_ItemStash`; without it, only the Log.
- **RR4, talked down in bad weather: not built.** Our own flight (MV1) is not built, and Vehicle Framework's landing has no hook of
  ours: it waits for MV1 or a read of how an aircraft lands, and then for RD29. Test rows 937 and 938.

## Who chose what

- **Owner [O]:** the scope and its words; build the three groups overnight, record recreation; questions to the Decisions page; GPU
  requests to the owner's queue, paid art recorded for the morning.
- **Agent [A]:** every row's shape, figure and setting; building in batches; no new buildings or buttons tonight.

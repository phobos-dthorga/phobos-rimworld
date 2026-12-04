# D'thorga Radio Framework

Radio that works like radio: every contact is decided by a real link budget, and doubling the distance costs 6 dB. This is **Phase
1**: local VHF and UHF on one map, with a first step beyond it from 0.21.0: a convoy's reach home on the world map.

One of House D'thorga's mods (also spelt dthorga).

Version 0.226.0, built 5 December 2026 for House D'thorga. **Not yet tested in game.** It was built and deployed on 19 October
2026, but the Def loading, the coax net, the gizmos and the mood have not been seen running.

## Read this first (gotchas)

- **Not yet tested in game.** The owner has not passed any of it yet: it builds and installs, but its buildings, its coax network,
  its buttons and its mood have not been seen running in a colony.
- **Two stations, from 0.5.0**: the radio base station (25 W, a built-in whip) and the **radio terminal** (10 W, a very quiet
  receiver, a weak stub, and **its own computer noise**, which the setting *Radio terminals make radio noise* turns off).
  **Linear amplifiers only help antennas whose coax passes through them.**
- **Needs D'thorga Framework and Vanilla Expanded Framework.** The coax is Vanilla Expanded Framework's pipe network; the upgrades
  are D'thorga Framework's. Load it after Core, the DLCs, Harmony, Vanilla Expanded Framework and D'thorga Framework; its About
  file asks for that order, so RimSort sorts it for you. Harmony comes with D'thorga Framework.
- **RimWorld 1.7 only.**
- **From 0.115.0 every powered machine makes radio noise**, not only generators, batteries and the terminal: solar panels and lamps a
  steady hiss, workbenches and heaters clicks, consoles whistles. **Site antennas away from the workshop and the solar field**: a
  selected antenna names its noisiest neighbour (0.158.0). Or narrow which machines count with *Which machines make radio noise*.
- **From 0.117.0 machine noise depends on the band** (ITU-R P.372's slope): **about 36 dB worse on 40 m than on 2 m**, and HF links
  hear it at the station's antenna. Put HF antennas well away from machinery, fit a noise blanker for engines and motors (it does
  nothing against solar panels' hiss), or turn on *Gentler machine noise on HF*.
- **On the world map (from 0.21.0) a tile counts as 1 km for radio**, a gameplay choice: a convoy with a working radio on any vehicle (from 0.138.1 the
  dual-band, marine and aviation radios too) reaches a home
  station with a mast antenna from about 20 tiles, 26 with a Datum's mast up. Needs D'thorga Framework's vehicles.
- **An aircraft in flight has the same, from 0.139.0**: its way home by any radio aboard, the Radio button and **Call a faction**, from its height.
- **A parked vehicle with an HF set or a dual-band radio calls factions too, from 0.139.0**, by whoever is aboard or stands at it: your radio in a
  power cut.
- **Relays, from 0.22.0**: a halted convoy or a vehicle at a depot with the **repeater kit**, or a relay mast, passes calls on, up to two
  relays; hilltops reach further. **From 0.24.0** a relay has two channels (five convoys talking, or two driven trucks), a colony's base
  station relays with the **repeater** upgrade, and a **radio relay post** can be founded from Create outpost (needs an outposts mod).
- **Decide before you start a colony: Metres per map cell** (default 1, from 0.5 to 30). It changes every distance and coax loss,
  so changing it in a running colony changes which radios reach each other.
- **HF (0.62.0, by the sky from 0.64.0)**: an HF station reaches far settlements when a band is open, by the hour, the season and the
  sun's cycle; along the ground a tile or two. The HF tables add about 3.3 MB to the mod.
- **HF reaches every faction with radio, across the planet (0.137.0)**, so expect more radio traffic, some of it about places too far
  to help. Every call uses the best of all your antennas, and the call menu says why a faction cannot be called. Where speech is too
  weak, a **Morse key** on the HF station and a colonist with a callsign carry the whole call.
- **An HF antenna carries one call at a time (0.138.0)**: a contest on your only beam keeps far calls off it until it ends.
- **Solar flares (0.72.0)**: radio stations keep working through the game's flare, but HF by the sky is blacked out on the sunlit
  side until it passes.
- **From 0.73.0 a call is heard only while someone listens**: a neighbour asking for help (and from 0.74.0 an ally's raid warning)
  is missed when nobody is at a station's desk and no awake colonist has a hand-held in touch. **Tick Radio watch for someone**, keep
  hand-helds in touch (repeaters and relays help), or fit the **selective call** upgrade, which wakes whoever sleeps with Radio watch
  highest. Radio watch is not ticked for colonists already in a save. The station's pane says who is listening.
- **The hand-held is worn on the belt slot**, so a colonist can't wear a shield belt and a hand-held together. **From 0.67.0 one
  carried in the inventory works as a worn one** (a Combat Extended loadout puts it there): wear it or carry it, not both needed.
- **Channels, from 0.7.0**: each station serves as many radios as its channels hold (the desk 5, the terminal 20 or 40 with its second software radio, five to a
  25 kHz channel for voice). Past that, a colonist in touch reads **net busy** and gets no "in touch" mood: add a station or a
  second transceiver. **From 0.8.0** the station lists each kind of use apart (local voice for now), with the room left for it. **From 0.9.0**
  the ledger knows two kinds for vehicles driven from a station, whose orders can take a channel from talk. **From 0.10.0**,
  with Vehicle Framework, a vehicle can carry a radio that joins the net and shows its link; **from 0.11.0**, with D'thorga
  Framework's remote control, a station drives it with nobody aboard; **from 0.12.0** a colonist assigned to **Remote operation**
  must work the station (two vehicles each), and D'thorga Vehicles' service trucks take the kit after **remote vehicle control**.
- **The upgrades are experimental**: the desk, the whip and the mast each have an **Upgrades** button.
- **Antennas (0.154.0), stations and amplifiers (0.156.0) pack up and move with their upgrades.** Run coax to the new spot, and let an upgrade being fitted finish first, or that work
  is cancelled. Radar does not pack up.
- **Safe to add to a running colony.**
- **Safe to remove once you deconstruct every radio building and drop every hand-held.** The first load afterwards shows one
  harmless "could not find class" error. **With Vanilla Achievements Expanded**, our eight achievements leave empty cards in the save. Every mod's steps are in [Removing a
  mod](../../docs/player-guide/getting-started.md#removing-a-mod).

## What it adds

How to build, read the signal and try it out are in the player guide's [Radio chapter](../../docs/player-guide/radio.md); the
figures are here.

- **Hand-held radios**, VHF and UHF, a **base station** with a built-in whip, **coax feedline**, and **whip and mast antennas**,
  after the **Local radio** research.
- **A station you can move (0.154.0, 0.156.0)**: every antenna, station and amplifier packs up with its upgrades, for a quieter spot, a camp or a gravship
  ([the guide](../../docs/player-guide/radio.md#moving-a-station-or-an-antenna)).
- **A radio terminal**, **linear amplifiers** of 100 W and 400 W for the coax, and a **full-size ground-plane** (0.5.0), after
  **Software radio**, **Linear amplifiers** and **High-power amplifiers**.
- **A remote gun turret** (0.18.0), after **Remote turrets**: a .50 on a pedestal, connected to a station by coax or, from 0.20.0, in its own radio's reach, firing while a colonist
  at the station's console watches it ([the guide](../../docs/player-guide/radio.md#what-to-build)). With Combat Extended (0.19.0) it
  fires .50 BMG from a magazine colonists reload.
- **A link budget for every contact**, both directions, the worse one deciding: workable, faint or no contact.
- **What a colonist sees**: a Radio button with signal bars and the reason, the station's **Net** tab, coverage painted on the map
  when the station or an antenna is selected, and a line from a selected colonist to the antenna they use.
- **Signs of life (0.6.0)**: the link-budget window draws the budget as steps; the desk and amplifiers light a lamp and swing a
  needle while sending; the mast flashes a red light at night; the coax glows with its signal while its station is selected; the
  radio terminal has a **Waterfall** tab (the desk too, with the setting *Show the waterfall on the radio desk*, off by default).
- **An "In touch with home" mood** for a colonist whose radio reaches a base station.
- **Jamming (0.45.0)**: a jammer switched to radios (the Busbar's jammer mast, with D'thorga Vehicles) drowns every radio for a long
  way around, **your own included**; Morse and a radio close to its station hold out longest. **From 0.46.0, with The Dead Man's
  Switch**, it also stops an enemy base's reinforcement uplink and fire support uplink calling for help when the alarm trips
  ([the guide](../../docs/player-guide/radar.md#jamming)).
- **HF in vehicles (0.90.0, with Vehicle Framework)**: three **HF sets** for a vehicle's HF radio bay and four **HF antennas** for
  its antenna mount, so a convoy far beyond its ordinary radio's reach still gets home, and passes a hand-held's call on
  ([the guide](../../docs/player-guide/radio-hf.md#hf-in-a-vehicle)).
- **Radios in every vehicle (0.49.0, with Vehicle Framework)**: a **Comms** system on every powered vehicle's Systems tab (radio fitted?
  in touch?), radio bays on aircraft and boats, and radios from the factory: an **aviation radio** in every aircraft, a **dual-band radio**
  in military vehicles, and (0.57.0) a **marine radio** in every new boat, on the **marine band**: a station needs the **marine
  transceiver** and a mast's **marine antenna** to hear boats ([the guide](../../docs/player-guide/radio-convoys.md#aircraft-and-boats)). Aircraft talk on the **air band and military UHF**: a station needs the **aviation transceiver** and a
  mast's **aviation antennas** to hear them ([the guide](../../docs/player-guide/radio-convoys.md#aircraft-and-boats)).
- **Advice by radio (0.23.0)**: a more skilled colonist in touch talks another through tending, an operation, a vehicle repair or
  trade talks, at home or from a convoy in reach: half the skill gap closed, less as words are lost on a weak link, a little slower
  ([the guide](../../docs/player-guide/radio-people.md#advice-by-radio)). A **numbered medical chest** closes a sixth more for medicine.
  **From 0.26.0** the carer learns the skill half again as fast while talked through, and when none of your colonists can help, an
  allied or neutral faction's doctor in radio reach may (its mechanic too, for vehicle repairs, from 0.27.0): allies free once a day,
  neutral factions for 3 goodwill.
- **A radio friend (0.29.0)**: a colonist with a radio chats as recreation with a named friend at another faction's settlement in reach,
  for a mood lift that grows with the friendship and a little goodwill ([the guide](../../docs/player-guide/radio-people.md#a-radio-friend)).
- **School of the Air (0.35.0, needs Biotech)**: children learn at radio school, at a station's desk or on a hand-held, and take
  lessons from a teacher in radio touch, even one away with a convoy ([the guide](../../docs/player-guide/radio-people.md#school-of-the-air)).
- **Neighbours ask for yours (0.36.0)**: now and then a friendly neighbour in radio reach asks for your best doctor or mechanic on the
  radio for an hour, for 5 goodwill ([the guide](../../docs/player-guide/radio-towns.md#when-a-town-asks-for-help)). From 0.159.0 a town that
  asks for someone to come can be **talked through it by radio** instead, and a faction at 100 goodwill **owes you a free trader caravan**
  for your help ([favours](../../docs/player-guide/radio-towns.md#favours-owed-to-you)).
- **The station logbook (0.38.0)**: a Log tab on the station with radio friends, settlements in reach, every call, and QSL cards
  drawn in each faction's colours; awards for sets of cards lift the mood of those who work the radio
  ([the guide](../../docs/player-guide/radio-log.md)).
- **DX expeditions (0.118.0)**: about once a year, announced days ahead, a far expedition on the air for days on every HF band;
  right-click an HF station with a colonist to call it through the pile-up, for a card, an award and a happy operator.
- **Radio contests (0.119.0)**: announced a few days ahead; enter from an HF station's right-click menu for a score, a placing and a
  framed certificate, or leave it be and hear busier bands.
- **A person as a relay (0.120.0)**: a colonist whose radio can't reach home in an emergency is heard by one who can, who passes the
  call for help or the sighting on, a little slower and sometimes garbled.
- **The regional net (0.121.0)**: two neighbours who cannot hear each other but both reach your station ask you to pass traffic on,
  for goodwill from both.
- **The trade net (0.122.0)**: each evening the settlements in reach say what they have plenty of and what they need, in the
  station's Log.
- **Guests and prisoners (0.123.0)**: guests call home from a station's desk for a little goodwill; with a setting (off), a prisoner who
  gets hold of a radio can call their people through your repeater.
- **Strange signals at night (0.124.0, Anomaly only)**: with a setting (off), a colonist listening at night may hear a numbers station,
  a voice on a dead band, or a call from one who died.
- **Everyday radio (0.127.0)**: a morning HF band report; doctors bring radios to the sick; campfire radio on the road; newcomers learn
  faster from those with callsigns; abrasive colonists hog the channel.
- **Watch that runs itself, and the radar on the net (0.126.0)**: everyone keeps radio and radar watch at low priority; the radar alarm
  wakes a watcher; held raids are called on the net, and their landing sends non-fighters to cover.
- **Net control, spotters and weather on the net (0.129.0)**: a desk is kept in a fight and moving raiders are called again; drafted
  spotters see further when the radar is blind; storms and fallout are called on the net and people come in.
- **The radar in everyday life (0.128.0)**: the last track of something falling; watching the sky for fun; training on the scope;
  a green operator's turkey; the radar's own noise; with Anomaly, a track that should not be there.
- **The region and found radios (0.131.0)**: overheard calls for help and traders you can divert; old hand-helds in ruins whose last log
  leads to a stash.
- **Tinkering and the logbook (0.130.0)**: radio lovers tune stations up (+1 dB for three days); a kept logbook brings QSL cards by drop
  pod when no visitors come.
- **Data links (0.142.0)**: the link sheet shows how fast data would run each way, by the signal and the modems at both ends; a data modem and a
  wide data modem are station upgrades. From 0.173.0 **pictures go by that speed too**: swaps between two data modems, how fresh another colony's radar
  picture is, and how well a remote gun aims through its camera on a weak signal. From 0.174.0 **relays can send data on** (a caravan fits a data relay
  at a relay mast or a relay post), and your own homes send each other books, lessons and letters by data radio. From 0.175.0 **towns in reach take mail and joint research
  the same way**, with no satellite. From 0.177.0 **speech follows the signal too**: the link sheet says how many words in 100 get through, and advice, calls, prices and mishearing go by that. From 0.178.0 **every radio that carries speech is in touch over a faint line too**, so each reaches further, with words lost at the edge; Morse, digital and orders to a vehicle with nobody aboard want a good line.
- **Crewless trucks by radio (0.136.0, 0.146.0, 0.148.0)**, with Vehicle Framework: colonists trade at friendly towns for trucks with nobody aboard, and send them on their way, on a
  hand-held where they stand if a station carries it on. One without a route kit
  is driven by radio until it arrives, at a station or by a passenger in a convoy with the **slow-scan console** (0.149.0).
- **Satellite mail (0.144.0)**: a mail satellite takes letters, picture swaps and requests for scanned books to towns round the world and brings the answers
  back; a transfer pauses when it sets and goes on at its next pass. **What is aboard when a satellite dies is lost.** The passes window shows each
  satellite crossing your sky and what the pass carries. From 0.150.0 mail uses the channels your calls leave free, or the pauses between them; **calls
  always come first**.
- **An inbox for all of it (0.184.0)**: everything that comes by mail is kept, on paper, with its stamp, its postmarks and the way it came. Four grades of urgency decide what goes on the air first and how a letter makes itself known: by itself,
  as a letter at the side, or by one alert and an amber lamp on your stations. Choose otherwise for each sender, or block them
  ([the guide](../../docs/player-guide/radio-mail.md#the-inbox)).
- **The mail's map moves (0.218.0)**: click empty ground, drag, or use the wheel or the buttons under it; **Fit** puts it back ([the guide](../../docs/player-guide/radio-mail.md#the-inbox)).
- **Every list can be searched, ordered and filtered (0.219.0)**: one bar over the mail's lists, Compare prices, joint research, the Log, both albums and the papers. Each list remembers its choice with your game, and **many letters can be ticked and dealt with at once**
  ([the guide](../../docs/player-guide/radio-mail.md#search-order-and-filter-any-list)).
- **A quiet Care folder (0.220.0)**: what a far doctor writes back about a patient waits in its own folder beside the inbox, with no lamp or alert unless it is grave ([the guide](../../docs/player-guide/care-and-tapes.md#the-care-folder)).
- **Tapes for a bad day (0.221.0)**: colonists record a tape for each other, and it is played in a breakdown, over the listener's own radio where they wear one, so that nobody has to go near. A wallet holds 24 tapes in one place on a shelf ([the guide](../../docs/player-guide/care-and-tapes.md#tapes-for-a-bad-day)).
- **A counsellor by mail (0.222.0)**: write about somebody who is low, broken down or unconscious, to a friendly town or your other home. The same person answers each time, by letter, voice or video, whichever your link brings in time, and their words may end a breakdown ([the guide](../../docs/player-guide/care-and-tapes.md#somebodys-troubles-to-a-counsellor)). **One new setting**: the most a counsellor sends back.
- **A tape shelf, a tape recorder and its camera (0.223.0)**: the shelf keeps 240 tapes or wallets on two cells, and looks as full as it is. The recorder records and plays with no radio and no power, and keeps four tapes by somebody's bed. With its camera, what is recorded has pictures ([the guide](../../docs/player-guide/care-and-tapes.md#the-shelf-the-recorder-and-its-camera)).
- **People look after each other by mail (0.224.0)**: somebody low writes to a counsellor for themself, a friend or a doctor writes for one who has broken down, and a doctor sends the readings of a patient in danger. Tapes play by themselves in a breakdown, and people record them for each other in their own time. A setting turns it off, and each person has a choice of their own ([the guide](../../docs/player-guide/care-and-tapes.md#what-they-do-by-themselves)).
- **Friends by letter (0.225.0)**: in their own time your people write to radio friends, visitors, family, their own at another home, or a stranger. The letters tell what really happened to them. Out of it come moods, small gifts, visits, quarrels, love by the game's own rules, and once in a long while somebody who asks to live with you. You read along in a quiet Personal folder ([the guide](../../docs/player-guide/friends-by-letter.md)).
- **Frenemies (0.226.0)**: two who think both well and badly of each other tease each other with notes, with no radio needed at one home. When one lies hurt, the other fetches them and complains later ([the guide](../../docs/player-guide/friends-by-letter.md#frenemies)).
- **Mail across the planet by HF (0.188.0)**: with an **HF modem**, letters and pictures cross the world with no satellite and no relays, whenever a band opens. Friendly towns, your other homes and **mailboxes** on your masts and posts hold mail
  until it can go on. **Nothing over 120 kB goes by HF, and a station connects by itself only at the four hours you set**; somebody on radio watch is sooner
  ([the guide](../../docs/player-guide/radio-mail.md#by-hf-across-the-planet)).
- **Your own people by mail (0.189.0)**: who is away is marked on the mail's map where you last heard them, with their trail, and **one that is overdue opens a message by itself**. Convoys report from a halt, your other homes tell what runs low, and far places say when something is wrong.
  People who are apart write to each other in their own manner. A far doctor can advise on one patient by letter. **It needs a radio with whoever is away, and a way for mail between homes**
  ([the guide](../../docs/player-guide/radio-mail.md#your-own-people-by-mail)).
- **Ask a town for something by mail (0.191.0)**: its prices, its news, a week of HF openings, a lead with a sketch map, or a book. Once, or every few days by itself. Prices from several towns stand side by side. **The scanned book has moved from Write to Ask, and a lead costs 8 goodwill**
  ([the guide](../../docs/player-guide/radio-mail.md#ask-a-town-for-something)).
- **The world writes to you (0.196.0)**: towns with news, requests, quarrels and invitations; people you healed, freed or traded with, weeks later; a colonist's family; and strangers. **Most strangers are having you on, a few are not, and their letters read the same. An answer counts when it gets there**
  ([the guide](../../docs/player-guide/radio-mail.md#the-world-writes-to-you)).
- **Towns of their own (0.199.0)**: each town has its own mix of radios, by its size, land and beliefs, and a **Radio** tab on the world map that fills in as you hear it
  ([the guide](../../docs/player-guide/radio-towns.md#which-radios-a-town-has)). **In a colony from before, the towns you have worked keep all they had.**
- **What towns remember (0.201.0)**: each town has a past, told one thing at a time by visitors, friends on the radio, calls and your own people there, and kept on its **Radio** tab. It often says why they have the radios they have ([the guide](../../docs/player-guide/radio-towns.md#what-a-town-remembers)).
- **Towns that change (0.208.0)**: masts fall and are mended, towns save up for their next radio, and your trade and gifts help them along. Bring a set to a town that lacks it, a tribal one too. A town that another mod hands to new owners still answers, differently
  ([the guide](../../docs/player-guide/radio-towns.md#towns-that-change)). **Two new settings**: how often they change by themselves (Sometimes at first), and following towns that change hands (on).
- **Code books, meetings and mailbags (0.197.0)**: write a code book at a station, carry it to a town or another home, and what goes between you is **sealed**, with red wax. A town may ask to be met half-way to trade. What is too big for the air goes **by mailbag**, with a caravan.
  **Two dangers are there if you want them, and off at first**: enemies who read plain reports, and letters that are not from whom they say ([the guide](../../docs/player-guide/radio-mail.md#sealed-letters-and-false-ones)).
- **What flies over the region (0.213.0)**: other factions' trade flights, patrols, doctors and lost pilots, for your radar to see and an air band radio to hear. Some come by timetable, and you are told when one does not. Two factions at war exchange missiles now and then, **never at you**, and each tells it its own way
  ([the guide](../../docs/player-guide/radar.md#what-flies-over-your-part-of-the-world)). **Two new settings**: how much flies (Some at first), and the exchanges (on).
- **A town's years (0.214.0)**: a strip of time on its Radio tab, with its silences, its sets, its owners and what you did for it, and its savings as a line below
  ([the guide](../../docs/player-guide/radio-towns.md#towns-that-change)).
- **How well you heard everybody (0.215.0)**: the last 15 days of each settlement in reach, each microwave link and each caravan's radio as a small picture, and HF by the hour of the day as it really was
  ([the guide](../../docs/player-guide/radio-log.md#how-well-you-heard-them)).
- **Earlier price lists (0.216.0)**: click a thing in the price list for what each town asked, paid and had on its last 12 lists
  ([the guide](../../docs/player-guide/radio-mail.md#ask-a-town-for-something)).
- **The log at a glance (0.217.0)**: a strip of time above a station's log, a row for each kind of entry; a click goes to the line ([the guide](../../docs/player-guide/radio-log.md)).
- **The radar remembers (0.213.0)**: trails on the scope and the world map, the last day wound back with a slider, and a strip of the last 15 days with a question mark where a regular flight did not come
  ([the guide](../../docs/player-guide/radar.md#looking-back)).
- **A radar that sees over the horizon (0.200.0)**: two far sites, founded by caravans and fed by radioisotope generators, that see aircraft, pods and shuttles **17 to 100 tiles away** on one side and warn of drop and air raids **up to a day ahead**.
  **It sees nothing nearer than 17 tiles**, so it watches over a home best from behind it ([the guide](../../docs/player-guide/radar.md#seeing-over-the-horizon)).
  A [power line](../../docs/player-guide/power-lines.md) from home can run its sites, and **carries data too (0.210.0)**: mail, and the radar's picture. Left alone for years, it hums on HF.
  **Its noise (0.202.0)**: let it send on any frequency and it sees its best, while HF buzzes with it far away. Friends complain, some send dots back, and rust makes it worse.
  **Its job (0.205.0)**: the air, or the HF bands. On the bands it shows which are truly open today, to whom and for how long, and your HF there is 3 dB better; **meanwhile it warns of no raids**.
- **The far future (0.194.0)**, behind spacer research: a ring of antennas that beams at everyone, coils that lose nothing, a cooled preamplifier, microwave links on light, and **a small machine mind that keeps the radio watch while everyone sleeps**.
  What stands at an antenna takes its power up the coax. **Light stops in rain, snow, fog and smoke**, and the link falls back by itself ([the guide](../../docs/player-guide/radio-people.md#radio-watch)).
- **Radar upgrades (0.192.0)**: a camera and hopping against jammers, a rack of missiles beside each launcher, a bell on the radar console, and **passive radar**, which sees a raid coming by a town's broadcast with no radar at all.
  Towers and phased arrays are now drawn on the radars that have them. **Passive radar is deaf beside your machines**: give it an antenna well away from them ([the guide](../../docs/player-guide/radar.md)).
- **Research together with friendly towns (0.160.0)**: share a project by mail (satellite, or data radio from 0.175.0) with a town's named researcher. They add to the bench work your
  people do and write letters as they go; in return they ask for something small (from 0.165.0 also a log, a picture or samples). Works with any mod's bench research
  ([the guide](../../docs/player-guide/joint-research.md)). From 0.161.0 each town is good at two or three fields and helps more with those, and
  you write **papers** together, to print, shelve, read and keep in folders. **What becomes of a folder becomes of the papers in it.**
  From 0.165.0 that faction's doctor or mechanic by radio gets better too, after a project in their field finished together.
  From 0.168.0 it needs no satellite: a colonist who stays in the town can read the papers out over the caravan's radio, or a case of papers goes by road. So **tribes and medieval
  towns** can take part. **A case can be lost on the road**; your own bench work never is.
  From 0.171.0 towns also write to you first, and their figures may disagree with yours. **A town kept waiting for 15 days asks if you are still there, and closes the file 10 days later**:
  3 goodwill and a little trust lost, and no work (setting: **Towns close the file if you go quiet**).
  From 0.176.0 the towns also hold a weekly **research net** at 21:00, where you hear what each is working on and who wants a partner. **Somebody must be listening at a radio; nobody is woken for it.**
- **Microwave links (0.152.0)**: dishes aimed at each other join your homes, relay masts and relay posts, at up to 336 Mbit/s. Calls cross
  them clearly, and up to twelve links in a row count as one hop. **Rain slows the fast bands and can cut them.** One dish serves one other dish, so a place in the
  middle needs two.
- **Road cameras (0.180.0)**: see the road ahead of a convoy through its own camera, live. **The vehicle needs the remote control kit or a slow-scan console**, and the picture a clear signal home, or a way through relays with a data relay, microwave links or satellites (0.181.0). **While you watch, it holds its channels.**
- **Far ground stations (0.179.0)**: fit a relay mast or post with one of your sky antennas, and satellite mail goes up and comes down there too, clear of your machines' noise. From 0.181.0 calls through satellites go by it as well.
  **It must be joined to a home by microwave links.**
- **Data between your own homes (0.153.0)**: copies of books, recorded lessons, drawings of a masterwork, letters and pictures, by microwave at once or by mail
  satellite. What arrives as data is printed by Radio watch work, with cloth or wood.
- **Antennas for the sky (0.163.0)**: two sky antennas, and two tracking beams that turn and tilt to follow your satellites. **Masts hear poorly overhead, and only a
  tracking beam or a satellite dish holds a geostationary satellite**, unless **How fast a data link runs** is on **One speed**.
- **Ships passing overhead (0.182.0)**: hail a trade ship from your own station, with no comms console, and hear one coming up to 6 hours early with a tracking beam. With Biotech, children can ask the crew questions, once for each ship.
  **Trading needs a powered orbital trade beacon, and the early word somebody listening at a radio** ([the guide](../../docs/player-guide/radio-satellites.md#ships-passing-overhead)).
- **The big-dish satellite (0.183.0)**: the late game's satellite. **A plain UHF hand-held reaches it** from a third of the world, with nothing to point, in a caravan or at a camp in the open. About one launch in ten its dish
  sticks for some days. A **flat satellite antenna** serves it from any vehicle with a dual-band radio ([the guide](../../docs/player-guide/radio-satellites.md#your-first-satellite)).
- **A radio telescope in orbit (0.185.0)**: maps the galaxy by its hydrogen, strip by strip. Every world has a galaxy of its own, with arms, clouds nobody has listed, and names your finders give. **It needs a station with a data
  modem and a researcher at a powered research bench**; each strip gives a few research points ([the guide](../../docs/player-guide/radio-telescopes.md#a-telescope-in-orbit)).
- **Huge radio telescopes (0.193.0)**: a dish of 13 m, a bowl in the ground, and a whole valley on its own world tile. They find pulsars, molecules between the stars and other galaxies, and **their radar sees a meteorite hours or days before
  it lands, and where**. Each tape gives research, and a first of its kind finishes half of the project in hand. **Build one far from your machines, and have a researcher and a powered research bench**
  ([the guide](../../docs/player-guide/radio-telescopes.md)). **They work with twelve other mods (0.195.0)** where you have them: [what each adds](../../docs/player-guide/radio-telescopes.md#with-other-mods).
- **The satellite dish and the bounce array (0.172.0)**: a 3 m dish, the strongest antenna on 70 cm, and four long beams on one mount for bouncing signals off things in orbit, on 2 m only.
- **Satellites on the road (0.169.0 and 0.170.0)**: a satellite manpack, a satellite dome for vehicles and boats, and a hand-pointed beam for a hand-held. **The manpack and the beam
  work only at rest, and home needs a tracking beam to meet them at a geostationary satellite** ([the guide](../../docs/player-guide/radio-satellites.md#on-the-road)).
- **SSTV pictures (0.133.0)**: swap pictures with radio friends and settlements: their place or portrait, yours or a shot of your colony,
  spoiled by a weak link; an album, and prints to frame.
- **Orbit bounce (0.132.0)**: with the digital interface and good kit, bounce off asteroids, stations and your satellites to reach far
  settlements and your other colonies: contacts, cards, requests and the radar's data link.
- **Pirate and propaganda stations (0.134.0, Ideology only)**: foreign stations wear at your people's certainty in the evening; jam them,
  drown them out, or find a pirate station and take it.
- **Calling other factions on the radio (0.53.0)**: right-click a radio station with a colonist selected to call a faction your radio
  reaches: a trader caravan (sooner from a near settlement, cheaper on a clean line), military aid, or a check-in. A weak line can
  mishear, takes longer and costs more; hostile listeners may ambush the trader. Allies in reach warn of raids. **Two settings, both on.** The console is untouched.
- **Radio watch and standing orders (0.73.0)**: a colonist with **Radio watch** work keeps watch at the desk while nobody else is
  listening; the **selective call** upgrade wakes the one on call. A station's **Standing orders** button lets whoever is listening
  answer neighbours at once (on) and ask an allied trader in once a day when the colony's silver is over an amount you set (off).
- **Acting on what is heard (0.76.0)**: a colonist alone with a hand-held who is downed, bleeding badly or under attack **calls for
  help**; whoever is listening hears it, and the nearest colonist who can doctor goes to carry them to a bed or tend them. A colonist who
  sees raiders or manhunting animals arrive **calls it in** (how many, who, which side), and those in touch who do not fight take cover
  indoors. Both go before chatter on a busy station. Colonists earn a **callsign of their own** at about 12 hours on the air, and the
  Assign tab's **Carry radio** column has a colonist keep a hand-held in their pack. **Two settings and two standing orders, all on.**
- **Seats at the radio (0.51.0)**: the base station has a seat in front of it and the terminal two; put a chair there. **A station built
  earlier may have something standing on its new seat**: its pane says so; clear the spot or move the station. A call at the desk now
  takes a channel, as a hand-held does.
- **The path home from the side, a relay planner, full relays marked (0.48.0)**: a caravan's **Radio** button on the world map shows
  each hop home in side view with the ground that decides; the Radio coverage menu gains a **planner** for a new relay mast or post;
  a relay with every channel in use is marked in pink.
- **Caravans on foot call home by hand-held (0.44.0)**: a hand-held worn or packed in the caravan reaches a station about 12 tiles
  off on flat ground, more from hills and through relays; in reach, its colonists feel in touch and it can take airdrops and a
  medevac. Needs Vehicle Framework.
- **Radio coverage on the world map (0.42.0)**: select a colony with a station, a relay mast, a relay post or a convoy with a radio,
  press **Radio coverage** and pick the far-end radio; the globe is coloured by signal to spare. From 0.43.0 **Home, through
  relays** paints everywhere a call could get home from. **Off until you pick one**
  ([the guide](../../docs/player-guide/radio-convoys.md#how-far-it-reaches)).
- **High ground blocks radio between tiles (0.41.0)**: hills and mountains on the way between a convoy and home cost signal. **A
  convoy that reached home over hills before may not now**; a higher aerial, a relay on the high ground or a way round gets through
  ([the guide](../../docs/player-guide/radio-convoys.md#how-far-it-reaches)).
- **The Morse key (0.40.0)**: a station upgrade and a vehicle fitting that keep a convoy in touch by Morse three to four times as far as
  voice, with advice at a quarter of the gap ([the guide](../../docs/player-guide/radio-hf.md#morse)).
- **HF radio (0.62.0)**, after **HF radio**: an HF station (100 W, SSB voice; 40 m and 20 m, with 80 m, 15 m and 10 m from 0.88.0 30 m, 17 m and 12 m from 0.108.0, and 160 m from 0.111.0),
  dipoles for each band (three kinds on 160, 80, 40 and 20 m; flat and inverted V on the others; fan wires from 0.88.0), an inverted L for 160 m and 80 m and a manpack (its whip far weaker on the low bands, from 0.113.0). Between tiles HF goes by the ground wave over each end's ground (ITU-R P.368, by NTIA's LF/MF model), with the
  sky's noise by the sun's cycle, season and hour (VOACAP's predictions). **Masts (0.64.0)**: a dipole's Upgrades button raises
  it on a telescopic mast (15 m) or a lattice tower (25 m). **From 0.167.0** the Upgrades window draws each upgrade on the antenna and says what it would do near and far.
- **Upgrades** for the desk and the antennas, fitted by builders.

| Thing | Where | What it is |
| --- | --- | --- |
| Hand-held radio (VHF) and (UHF) | Machining table, 20 steel + 1 component | 5 W, worn on the belt, ten to a stack. VHF reaches further outdoors; UHF copes better with walls |
| Satellite manpack (0.170.0) | Machining table, 50 steel + 5 components, after software radio | 20 W on 70 cm, 7 kg; 12 dBi toward the sky, at rest only |
| Hand-pointed beam (0.169.0) | Machining table, 20 steel, after local radio | 10 dBi toward the sky for a VHF or UHF hand-held, at rest and with both hands free |
| Satellite dome (0.170.0) | Fitting, 40 steel + 4 components, after software radio | 9 dBi toward the sky for a vehicle's dual-band radio, on the move; 30 kg, 5 A; vehicles of 2,000 kg and up |
| Flat satellite antenna (0.183.0) | Fitting, 15 steel + 2 components, after software radio | 3 dBi straight up for a vehicle's dual-band radio, on the move; 6 kg, 1 A; any vehicle. Too weak for an ordinary geostationary satellite |
| Radio base station | Architect → D'thorga → Radio, 100 steel + 3 components | 2 × 2, needs power (60 W idle, more while in use), both bands, built-in whip, 25 W |
| Coax feedline | Architect → D'thorga → Radio, 2 steel per cell | Laid like power conduit, from the station to an antenna. Runs under walls |
| Low-loss coax (0.157.0) | Architect → D'thorga → Radio, 4 steel per cell | 4.8 dB per 100 m at 146 MHz. Lay it straight over old coax |
| Half-inch hardline (0.157.0) | Architect → D'thorga → Radio, 6 steel per cell, after linear amplifiers | 2.65 dB per 100 m at 146 MHz |
| Heavy hardline (0.157.0) | Architect → D'thorga → Radio, 10 steel per cell, after high-power amplifiers | 1.45 dB per 100 m at 146 MHz |
| Compact ground-plane (the whip) | Architect → D'thorga → Radio, 15 steel | 1 × 1, 3 m high, no gain |
| Full-size ground-plane (0.5.0) | Architect → D'thorga → Radio, 25 steel | 1 × 1, 3 m high, about 2 dBi: a full quarter-wave radiator |
| Mast antenna | Architect → D'thorga → Radio, 60 steel + 1 component | 1 × 1, 10 m high, 3 dBi. Sees over walls |
| Radio terminal (0.5.0) | Architect → D'thorga → Radio, 120 steel + 6 components + 1 advanced component | 3 × 2, 150 W, 10 W out, a 2 dB receiver, a weak stub antenna (about −5 dBi at 1 m); its computer is noisy to antennas within a few cells, and it tunes beside other computers' whistles (15 dB off them, 0.158.0) |
| Linear amplifier (0.5.0) | Architect → D'thorga → Radio, 40 steel + 2 components | 1 × 1, in the coax: ten times what the station sends, up to 100 W; 20 W on standby, more while sending; 0.5 dB lost on receive |
| Numbered medical chest (0.23.0) | Drug lab, 20 steel + 15 cloth + 1 medicine | An item: carried, in a convoy or kept nearby, it lets advice by radio close a sixth more of the skill gap for medicine. Never used up |
| Slow-scan camera kit (0.39.0) | Machining table, 15 steel + 3 components | An item: at hand, it lets advice by radio close a sixth more of the gap on a clean link, for tending, surgery and vehicle repairs. Never used up |
| Trap vertical (0.97.0) | Architect → D'thorga → Radio, 45 steel + 2 components, after HF radio | 1 × 1, about 8 m, every HF band (0 dBi, −3 on 80 m), upright: a real ground wave; SWR 1.3 to 2.4, matched by the HF station's tuner |
| Yagi beam (0.109.0) | Architect → D'thorga → Radio, 220 steel + 5 components, after HF radio | 1 × 1, an 18 m lattice tower; 20, 17, 15, 12 and 10 m; about 7 dBi where it points, 3 dB down at 33° off, 20 dB down behind; its rotator turns it to the latest or weakest far call, or sweeps |
| Long wire (0.97.0) | Architect → D'thorga → Radio, 30 steel + 3 components, after HF radio | 15 × 1, an automatic tuner on a post to a 10 m pole, every HF band at −3 dBi; its own tuner matches it, for 0.5 dB |
| Heavy linear amplifier (0.5.0) | Architect → D'thorga → Radio, 80 steel + 4 components + 1 advanced component | The same, up to 400 W; 40 W on standby, four times the draw and heat while sending |

**What decides a link**, with its figures:

- **Distance**, by the inverse-square law: doubling it costs 6 dB.
- **Walls and closed doors on the straight line**, by material (wood least, plasteel most), only where that line is below 2.5 m.
- **Natural rock**, 30 dB a cell, whatever the heights.
- **The roof over each antenna**: a built roof a little, thin mountain roof a lot, overhead mountain almost everything.
- **Coax length**: 8 dB per 100 m on VHF, more on UHF, less on HF; 4.8, 2.65 or 1.45 dB with the three heavier cables (0.157.0).
- **Your own machines** raise the noise near them, weaker with distance and through the antenna's own cable, as signals are. From 0.115.0 every powered machine counts, by what the radio knows of it: its own figures (generators, batteries,
  the terminal and a dozen large machines from Rimatomics and The Dead Man's Switch), else what it does, else its build menu, else its
  power alone at a low level. Its noise grows with the power it uses now (twice the power, 3 dB more), and its reach with its noise,
  3 to 60 cells. Its level is set from the limits for real equipment (47 CFR 15.109) since 0.158.0: 1 kW is about -87 dBm at 1 m in a
  voice channel on 2 m. Doors, empty benches and idle turrets count a twentieth of their power; a machine under half its hit points is
  up to 12 dB louder (both authored). Machines close together are counted as one, so a big colony costs no more to work out. Selecting a machine shows its
  noise at the foot of its inspect pane.

**Coverage** counts every door as closed and takes the better of the VHF and UHF hand-helds on each spot. It costs nothing until
something is selected; then it works for 1.5 ms of each frame, and again only when a wall, roof, antenna or noise source changes.
**The line on the map** follows the colonist about once a second, for up to 6 selected colonists.

| Upgrade | Fits | What it changes | Cost |
| --- | --- | --- | --- |
| Receive preamplifier | Radio desk | Its receiver from 6 dB to 3 dB of noise: hears faint hand-helds better where it is quiet | 10 steel, 1 component |
| Taller pole | Whip | 3 m to 5 m: clears more walls | 20 steel |
| Antenna preamplifier (0.167.0; sky antennas 0.163.0) | Both ground-planes, mast; sky antennas, tracking beams, satellite dish and bounce array | A long cable costs nothing on receive; sending is unchanged; nothing gained beside a loud machine | 10 steel, 2 components |
| Telescopic mast, lattice tower (0.64.0) | Dipoles, inverted L; the telescopic one the long wire too (0.167.0) | 15 m or 25 m; what that does is worked out for the antenna in the window | 30 steel, or 200 and 2 components; twice that for two masts |
| Upright feed (0.167.0) | 160 m and 80 m dipoles, flat and V | 0 dBi as an upright on its own band, low and far, 3 dB more of the colony's noise; a switch changes it back | 30 steel, 2 components |
| Reflector wires (0.167.0) | 160 m and 80 m dipoles, flat and V | 0.2 dB (wet) to 1.9 dB (dry) more straight up | 40 steel |
| Capacity hats (0.167.0) | Shortened dipoles | 1.5 dB | 10 steel |
| Full radial field (0.167.0) | Trap vertical, inverted L | 2.5 dB on every band | 40 steel |
| Counterpoise wires (0.167.0) | Long wire | 1.5 dB on every band | 15 steel |
| Taller tower (0.167.0) | Yagi beam | 18 m to 27 m | 120 steel, 1 component |
| Longer boom (0.167.0) | Yagi beam | 7 dBi to 9, 66° wide to 52°, 20 dB less behind to 25 | 80 steel, 2 components |
| Fan wires (0.88.0; 30, 17, 15 and 12 m 0.167.0) | Flat and V dipoles, 80 m to 12 m | The higher bands too, 0.5 dB below a dipole of their own | 5 to 30 steel |
| Mast extension | Mast | 10 m to 15 m: clears walls for longer | 40 steel |
| Longer collinear | Mast | 3 dBi to 6 dBi of gain (approximate): about twice the signal both ways | 20 steel, 1 component |
| Link beam (0.187.0) | Mast | 10.5 dBi toward one place you aim it at: 7.5 dB more than the mast alone, 4.5 more than with the longer collinear; every other way as before | 20 steel, 1 component |
| Dish tower (0.187.0) | Both microwave dishes | 6 m or 8 m to 20 m up; counts at home only | 120 steel, 1 component |
| One-watt dish radio (0.187.0) | Both microwave dishes | 0.1 W to 1 W, 10 dB, on every band | 10 steel, 3 components |
| Troposcatter set (0.187.0) | Large microwave dish | Links past the horizon, about 120 tiles on flat ground, up to 6 Mbit/s; both dishes need one; 1,000 W more; homes and relay posts. After high-power amplifiers | 60 steel, 8 components, 2 advanced components |
| Adaptive array (0.194.0) | Mast | 10 dBi toward everyone it talks to on 2 m and 70 cm, and 10 dB less noise and jamming; nothing toward satellites. 150 W up the coax. After adaptive arrays | 80 steel, 8 components, 3 advanced components |
| Superconducting coils (0.194.0) | The four shortened dipoles | As good as a full-size dipole; capacity hats then add nothing. 80 W up the coax. After superconducting radio | 20 steel, 10 gold, 2 advanced components |
| Preamplifier cooler (0.194.0) | The six antennas that look up, after the antenna preamplifier | About 2 dB more on 70 cm toward a quiet sky, half a decibel on 2 m. 80 W up the coax. After superconducting radio | 15 steel, 2 components, 1 advanced component |
| Laser head (0.194.0) | Both microwave dishes | Up to 10 Gbit/s in clear air, with one at both ends; in rain, snow, fog, sand or smoke the link is as it was. 60 W. After laser links | 15 steel, 3 components, 2 advanced components |
| Subpersona operator (0.194.0) | Radio desk, terminal, HF station | Keeps radio watch by itself; wakes somebody only for danger or a call for help. 60 W. After subpersona operators | 10 steel, 4 components, 3 advanced components |
| Frequency agility (0.192.0) | Radars, fire-control radars | Sees about 1.4 times as far through a jammer | 30 steel, 6 components, 1 advanced component |
| Moving-target filter (0.192.0) | Radars | An aircraft below 100 m is seen as well as one in clear sky; little flies that low | 20 steel, 5 components |
| Watch alarm (0.192.0) | Radar console | A bell for an unknown aircraft, missile or shell with nobody at the scope | 10 steel, 1 component |
| Optical tracker (0.192.0) | Fire-control radars | A camera that tracks through any jamming to 3.4, 12.5 or 17.5 km; blind in rain, snow and fog | 40 steel, 5 components, 1 advanced component |
| Ready rack (0.192.0) | Missile launchers | Twice the missiles held, half the time between launches | 100 steel, 2 components |
| Passive radar (0.192.0) | Radio terminal | Sees aircraft and drops to about 100 km by a town's broadcast, sending nothing; needs a VHF antenna away from the machines | 20 steel, 6 components, 1 advanced component |
| Morse key (0.40.0; HF station 0.86.0; terminal 0.164.0) | Radio desk, HF station, terminal | Keeps a convoy in touch by Morse far beyond voice; the HF manpack has a key of its own | 8 steel, 1 component |
| Second transceiver (HF station 0.86.0) | Radio desk, HF station | A second channel | 20 steel, 2 components |
| Second software radio (0.164.0) | Radio terminal | Eight channels instead of four. After software radio | 10 steel, 3 components |
| ALE controller (0.86.0) | HF station | A call nobody hears wakes the colonist on call | 10 steel, 2 components |
| Noise blanker (0.86.0) | Radio desk, terminal, HF station | From 0.117.0: the colony's machines' **clicks** (engines, motors, thermostats) 20 dB quieter to its receiver; not a steady hiss (solar panels, lamps), not whistles (computers), not the sky's noise, not jamming. Before, 6 dB off all of it | 5 steel, 1 component |
| Noise canceller (0.164.0) | Radio desk, terminal, HF station | The one loudest machine at the station's antenna (with those of its kind right beside it) 20 dB quieter, whatever its kind; little help among many equal ones | 10 steel, 3 components |
| Notch filter (0.164.0) | Radio desk, HF station | Computers' **whistles** 15 dB quieter; nothing against clicks or hiss | 5 steel, 1 component |
| Lead-acid station battery (0.87.0) | Radio desk, terminal, HF station | Runs the station through a power cut (about 7.5 hours on HF) until half its charge; wears, and freezes run down in the cold | 20 steel, 1 component |
| Lithium station battery (0.87.0) | Radio desk, terminal, HF station | About 13.5 hours on HF, down to a tenth; never wears or freezes, but takes no charge below 0 °C. After Microelectronics | 10 steel, 4 components |
| Cross-band link (0.141.0) | Radio desk, terminal | Passes the calls of the hand-helds it serves to every station of yours on the map, not only those in its room | 15 steel, 2 components |
| Digital interface (0.89.0) | HF station, terminal; the desk after the all-mode transceiver | Weak-signal digital: about 31 dB further than speech, short messages only (in touch, requests, the logbook) | 10 steel, 3 components |
| HF modem (0.188.0) | HF station, terminal; the desk after the all-mode transceiver | Letters and pictures by HF across the planet, up to 120 kB, at the four hours you set. After HF data | 15 steel, 3 components |
| All-mode transceiver (0.89.0) | Radio desk | Single sideband and Morse on VHF and UHF; the desk then takes a digital interface | 40 steel, 6 components |
| Beacon monitor (0.89.0) | HF station, terminal, desk | Hears the planet's beacon chain (0.112.0): each beacon on 20 to 10 m with the weakest of its 100 to 0.1 W dashes heard; on the lower bands the towns each is open to; keeps the clock right for digital (else 3 dB worse) | 10 steel, 2 components |
| Ferrite chokes (0.89.0) | HF station, terminal, desk | Stops RF from a near antenna locking up the digital computer at 100 W or more; from 0.164.0 also 3 dB less of the colony's noise on HF, along its coax | 5 steel |
| Station solar panel (0.87.0) | Radio desk, terminal, HF station | 200 W charging the station's battery by day, with no grid. After Solar panels | 15 steel, 1 component |
| Radioisotope cell (0.186.0) | Radio desk, terminal, HF station | 70 W day and night, for good: a desk needs nothing else; the HF station and the terminal need a battery beside it. Warms its room. After Fabrication | 15 plasteel, 40 uranium (7 plutonium with Dubs Rimatomics), 2 components |
| Speech processor (0.186.0) | HF station | Its speech is 3 dB easier to follow at the far end; nothing for Morse or digital | 5 steel, 1 component |
| Diversity reception (0.186.0) | HF station, after its second transceiver | Hears a band on two antennas at once, 3 dB easier; needs two antennas that work that band | 10 steel, 2 components |
| Harmonic filter (0.186.0) | Both linear amplifiers, HF station | Strong signals no longer spoil nearby television; every amplifier on the way needs its own | 10 steel, 1 component |

An upgrade can be taken off again for about half its materials back.

## Settings

In **Options > Mod settings > D'thorga Radio Framework**, laid out like the other D'thorga mods' settings: pages down the left
(General, Colonists on the air, Stations and noise, Calling other people, World map pictures, Radar), a search box over every page, a
**Changed only** tick, and a button that puts one page back to its defaults.

| Setting | What it does | Default |
| --- | --- | --- |
| Metres per map cell | What one map cell measures. **Decide before you start a colony**: changing it later changes every distance and coax loss, so links that worked may stop. 1 m matches the furniture, about 26 m matches walking speed | 1 (0.5 to 30) |
| "In touch with home" mood | A small mood bonus for a free colonist wearing a hand-held with a working link to a base station. Off keeps the radios a pure readout | On |
| Strange signals at night | **Anomaly only.** Now and then at 02:00 a colonist listening hears something that should not be there: a numbers station, a voice on a band the night has closed, a call from a radio operator who died. More often as the monolith wakes. Mood only | Off |
| Colonists talk on the radio by themselves | Colonists with a hand-held in touch chat across the map now and then (most often when working alone), call someone close who is away in a caravan in the evening, and keep a colonist in bed company through the night. A colonist's hand-held lights the station's lamp only while they really talk. Off, the radio is quiet as before | On |
| Everyone keeps radio and radar watch | Ticks Radio watch and Radar watch once, at the lowest priority, for every colonist able to do them, those already in the colony too; an untick stays. At night a night owl takes the watch | On |
| Pirate and propaganda stations | **Ideology only.** Factions of another ideoligion broadcast in the evening, and colonists in touch who hear them slowly lose certainty, the unsure most. Jam it, drown it out with your own broadcast evening, or find a pirate station with a beam antenna and raid it | On |
| Colonists go to a call for help | When a colonist alone is downed or bleeding badly and calls for help on their hand-held, whoever hears it sends the nearest colonist who can doctor, who puts their work aside to carry them to a bed or tend them. The one sent may walk into whatever hurt the first. A station's standing orders must allow it too | On |
| Colonists take cover on a sighting | When a colonist with a hand-held sees raiders or manhunting animals arrive and calls it in, everyone in touch who does not fight (cannot do violence, or carries no weapon) and is outdoors goes indoors for about an hour, or until the threat is gone. A station's standing orders must allow it too | On |
| A roll call twice a day | At 08:00 and 20:00 the colonist on watch calls your caravans: each that answers gives its position for the Log and its people feel checked in; one with a radio that does not answer is listed as **not heard from** with its last report. Allies in reach check in at the same time; with nobody on watch, an ally due a check-in loses 1 goodwill | On |
| Prisoners can call their people | A prisoner from a hostile faction who gets hold of a hand-held (worn since capture, or loose in their room) may call for rescue, only if their set reaches one of your stations with the repeater upgrade and that repeater's relays reach a settlement of theirs. Their people come for them; you are warned only if someone is listening | Off |
| Colonists call a loop vehicle for a load | A colonist with a hand-held, working far from a loop vehicle's drop-off with several loose stacks around them, calls the vehicle on the radio: it drives over once done at its stop, lifts what it gathers there and goes back to its loop. Needs Vehicle Framework and a loop vehicle with a loading grab | On |
| Display mode | How much of the working to show: **Plain** (bars and a reason), **Operator** (adds the band and the margin) or **Engineer** (every term). The outcome is the same in each | Plain |
| Other factions' doctors and mechanics give advice by radio | When none of your colonists can help, a doctor or mechanic at another faction's settlement in radio reach talks your colonist through tending, an operation or a vehicle repair: allies free once a day, a neutral faction for 3 goodwill a call, never below 0 | On |
| Neighbours ask for help (by radio, or by runner) | About once a fortnight, a friendly neighbour in radio reach asks by letter for your best doctor or mechanic on the radio for an hour. Yes earns 5 goodwill once the hour is done; no costs nothing. A town your radio cannot reach, within 12 tiles, may send a runner instead: say yes and send someone good enough to that town as a caravan within ten days, for 12 goodwill, or talk them through it by radio once you can reach them | On |
| Travellers and neighbours warn of raids in person | When no radar or radio warned of a raid, visitors on your map, or a nearby town your radio cannot reach, may have seen the raiders: about one time in three they warn you, and the raid comes half as much later as a radio warning gives | On |
| Raiders' radios can be overheard | Raiders from a faction that keeps radios talk as they come: with someone on watch and a station that hears them, the raid is held back about two hours with a warning (how many and which side on a good line, only that something comes on a poor one). Raiders dropping from orbit are left to radar | On |
| Far factions call you | How often a faction far across the planet calls your HF station with news, a trader for nothing or a request for help: never, or about every 5, 10 or 20 days | 10 days |
| Call hostile factions | Hostile factions with a radio can be called, to ask for peace or pay their raiders to leave; silver is paid only if they agree | On |
| Dare hostile factions to attack | Adds a choice on those calls that brings a raid from them within a day | Off |
| Neighbours and strangers call ahead | A neighbour in reach warns of a cold snap, heat wave, fallout, flashstorm or solar flare 2 to 6 hours ahead (a flare also by your own HF station), and a stranger coming to the colony calls first; someone must be listening. The event is only later, never different | On |
| Radio advice during surgery | A more skilled colonist in radio touch can talk a surgeon through an operation, raising its chance of success; a dropped call leaves the surgeon at their own skill | On |
| Which machines make radio noise | How far the radio guesses: **only machines it knows by name**, **and machines by what they do** (solar panels, lamps, workbenches, heaters, turrets, consoles), **and machines by their build menu**, or **every powered machine**, the rest counted by power alone at a low level. A narrower choice makes a busy colony quieter to its radios | Every powered machine |
| Gentler machine noise on HF | Machines are far noisier on HF than on VHF and UHF (about 36 dB on 40 m, as measured in real towns); on, that difference is halved | Off |
| Over-the-horizon radar fills HF with noise | An over-the-horizon radar of yours has a switch: on clear channels it sees a little less; on any frequency it sees its best and makes far HF calls and mail harder, for others and **for you**, and people may complain. Off, nobody hears it, there is no switch and it sees its best | On |
| Jamming reaches radios | A jammer switched to radios (the Busbar's jammer mast, with D'thorga Vehicles) drowns every radio for a long way around, **your own included**: talk, remote-driven vehicles and radio-linked turrets fail, while a radio close to its station, a strong one or Morse gets through. Off, jammers blind radar only | On |
| Strong signals spoil nearby television | While a station sends 100 W or more, a colonist watching a television within 15 cells of one of its antennas gets a small mood hit | On |
| Station batteries wear | A lead-acid station battery slowly loses what it holds when drawn deep or left run down, with a message when it is worn. Lithium does not wear | On |
| Run-down station batteries freeze | A lead-acid station battery left run down in a freezing room freezes, cracks over about half a day and is lost, with a warning as it starts | On |
| The comms console needs radio reach | On, the comms console lists only the factions your stations reach by radio (through relays and, with HF, by the sky) | Off |
| Rain weakens microwave links (0.151.0) | Rain over either end slows a link, and on the higher bands can cut it until it stops: 6 GHz hardly notices, 24 GHz most. Off, every link runs as if dry | On |
| Strangers write to you (0.196.0) | Now and then somebody you have never heard of writes: a prince with silver to move, a seller of oil for the knees, a parent whose child is ill. Most of it is nonsense, some is true, and it reads the same. Off, only towns, family and people you have met write | On |
| How much towns' radios differ (0.199.0) | Alike: every town of a faction has the same. Mixed: small towns lack a good deal, cities little. Very mixed: more lack something. A faction's main town has everything, and what you use is never taken away | Mixed |
| All towns' radios known from the start (0.199.0) | Every town's Radio tab shows all it has. Off, it fills in as you hear and are told | Off |
| Enemies may read plain mail (0.197.0) | An enemy town whose radio hears a plain report from the road or from another home may act on it: an ambush, or a raid on a home with few people. The letter says which report it was. Microwave and what goes by hand are never overheard; a code book seals the rest | Off |
| False letters (0.197.0) | Some of the letters that ask you to meet a town's people half-way are an enemy's, who waits there. Each has something wrong with it that you can see. Off, every one is true | Off |
| The most a counsellor sends back (0.222.0) | A letter (2 kB), their voice (90 kB) or a video (22 MB). A counsellor sends the best your link brings in time, up to this. A better one helps more and takes longer to cross | A video |
| People look after each other by mail (0.224.0) | Your people write for help for themselves and each other, play tapes in a breakdown, and record them in their own time. At most one letter an hour is written at each home, and one of a sort every 5 days for each person. What each person may do is chosen in the mail window: the Care folder, **Who writes** | On |
| The lowest goodwill they may spend down to (0.224.0) | Down to 0, 20, 40 or 60, or never any. For the letters they write by themselves; a faction that is not your ally asks 3 for an answer. What you send yourself is not held to it | Down to 20 |
| People make friends by letter (0.225.0) | Your people find somebody to write to, and are written to. It costs no goodwill. What each person may do is chosen in the mail window: the Personal folder, **Who writes** | On |
| People have their frenemies (0.226.0) | Two who think both well and badly of each other leave each other notes, about every 3 days. One each at most | On |
| How busy the mail is (0.225.0) | Quiet (about half as many friends), Normal, or Lively (about twice as many). Choose Quiet on a slower computer | Normal |
| Show microwave links and data on the world map (0.151.0) | A beam along each link: blue at full speed, amber as rain slows it, broken red while down, with lights running along it while it carries a call. From 0.174.0 also a thin green line where mail crosses by data radio, from 0.179.0 up to a satellite while its mail crosses, from 0.180.0 where a road camera's picture crosses, and from 0.188.0 a thin amber line where mail crosses by HF | On |
| Show the grey line on the world map | The day and night edge round the globe while your colony is selected; HF often opens along it at dawn and dusk | Off |
| Show HF skip zones on the world map | A ring round your colony for each HF band, where the sky first brings it back down this hour | Off |
| Show a solar flare's reach on the world map | During a solar flare, amber rings over the sunlit half of the planet, where HF is blacked out | Off |
| Radar warns of drop and air raids | When a radar station sees a drop-pod or air raid coming, the raid arrives later, by how far out the radar saw it (about an hour and a half for an air-search radar, up to 4 hours for the best, and up to a day for one that sees over the horizon), and a letter warns of it, unknown at first and identified partway through. Raids that walk in are not held. Off, raids come as usual and the radars still show what they see. | On |
| Time for a satellite to go round the planet | How long each of your satellites takes for one lap: 1½ hours as in real life (passes of about ten minutes), 3, 6 or 12 hours. Longer laps give longer passes | 6 hours |
| Other factions' flights (0.213.0) | How many aircraft of other factions fly over your part of the world: none, few, some or many. A radar sees them and an air band radio hears their pilots. They attack nobody | Some |
| Enemies of each other exchange missiles (0.213.0) | About every eight days two factions at war send a few missiles or an air strike at one another's towns, never at you. A town that is hit may lose a radio for some days and ask for medicine. None is wiped out or changes hands | On |
| Satellites age | Satellite batteries wear out over about a year: a worn one goes quiet over the night side, one may go silent for good, and very rarely one comes back working in sunlight only. A big dish may stick for some days after launch. Off: satellites never age, and dishes open at once | On |
| How fast a data link runs | How the link sheet's data speeds are worked out: **as clear as the signal is** (smoothly, by Shannon's limit less what a modem falls short of it), **in steps** (each modem shifts between a few speeds), or **one speed** (a link carries data at it, or none). The first also covers picture swaps, other colonies' radar pictures, remote guns' cameras and, from 0.177.0, speech by the words that get through, faint lines included; the other two leave those simple | As clear as the signal is |
| Research from huge telescopes | How much a tape and a find help the project in hand. **Strong**: 100 points a tape, and a first of its kind finishes half of the project, to 2,000 points. **A trickle**: a quarter of that. **None**: finds, and no points | Strong |
| Telescope radar sees what falls | While a huge telescope's radar watches, meteorites and other things that fall are held back until their warning has run. Off, they fall without a word | On |
| Answering a signal from the stars may bring visitors | Some days after the colony answers a signal that is not natural, somebody may come, **friendly or not**; the letter warns before you answer. Off, nobody ever comes | On |
| Telescope radar makes your gravship easier to find | **Only with Vanilla Gravship Expanded - Chapter 2.** While a huge telescope's radar watches, the ship's visibility rises each hour. Off, a telescope's radar never gives it away | On |
| DX expeditions a year | How often a radio expedition goes on the air from a far place for a few days, announced by a letter days ahead: none, 1, 2 or 4 a year | 1 |
| Contest weekends a year | How often a radio contest runs, announced a few days ahead: none, 2, 4 or 8 a year | 4 |
| Contests crowd the HF bands | While a contest runs, its bands carry about 3 dB more noise, so far calls on them are harder that weekend | On |
| Our station's callsign | The callsign on every QSL card the colony receives: letters, digits and a stroke (VK3ABC/P), up to ten. Empty works one out from the colony's place on the planet | Empty |

## More

- [The player guide's Radio chapter](../../docs/player-guide/radio.md): building, reading the signal, a short try-out, and what is
  tested in game.
- [The changelog](CHANGELOG.md): what changed in each version.
- [For modders](../../docs/modding/radio-framework.md): radios, bands, antennas and noisy machines in XML, the dev actions, and
  the checks done.

Community-created content. Portions of the materials used to create this content/mod are trademarks and/or copyrighted works of
Ludeon Studios Inc. All rights reserved by Ludeon. This content/mod is not official and is not endorsed by Ludeon.

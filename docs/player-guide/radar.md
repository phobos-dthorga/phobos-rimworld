# Radar, missiles and jamming

**A radar sees drop pods and aircraft long before they land, and holds the raid back so that you have time to prepare.** Missile batteries shoot at what it sees; jammers blind it. Part of D'thorga Signals and Society.
[Back to Radio](radio.md).

![A radar dish on its tower at night, two colonists watching and a green screen glowing in a hut](banners/radar.png)

## Read this first (gotchas)

- **Any roof over a radar, a launcher or a dish stops it.** An alert says so.
- **Raids that walk in are seen only by a radar with the moving-target filter**, and not far out: see [raiders on foot](#raiders-on-foot).
- **The radar console needs no cable.** It sees every working radar on its map.
- **A launcher obeys only the fire-control radar of its own size**, on its own map and within its ring. Without one it never fires, and an alert says so.
- **A battery fires only at what the radar has identified as hostile.** Give somebody **Radar watch**.
- **Put jammers off while your own trucks or aircraft are out.** They drown your radios too.
- **A declared air defence zone may fire at a neutral's aircraft that says nothing** and comes at your home, which costs goodwill. Keep somebody on **radio watch** while it is declared, or turn off **Air defence zones fire at silent flights**.

## Your first radar

1. Research **radar** (after local radio).
2. Build a station **under open sky**, with power. A hill or a tower lets it see further.
3. Build a **radar console** indoors. Press **Scope** to look.
4. **Radar watch** is a work of its own, and starts ticked for everyone once at the lowest priority.

<!-- generated: table first-radar -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Power column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Station | Size | Sees a ten-pod drop | Warning | Power |
| --- | --- | --- | --- | --- |
| **Gap-filler radar** | 3 x 3 | about 14 km | about 20 minutes | 600 W |
| **Air-search radar** | 5 x 5 | about 71 km | about an hour and a half | 2,000 W |
| **Long-range warning radar** (research long-range radar) | 9 x 9 | about 300 km | up to four hours | 6,000 W |
<!-- end generated -->

**When a raid comes by air:**

- A letter says how many (a range), from which side and how long until it lands. A second says who they are.
- The alert **Inbound** counts down, and **whoever listens calls it on the net**, so those who do not fight take cover.
- People who heard it feel **ready** (+3); those caught outdoors without a radio **caught unawares** (-2).

**The scope**: north is up, rings are kilometres. **Yellow unknown, blue friend, white neutral, red hostile.** **Over the colony** shows aircraft and falling pods over your map. It also shows pods and shuttles crossing the world.

- **Nobody need sit there.** The radar warns by itself, only slower to say who. Somebody with a good Intellectual skill is quicker, and learns faster beside a better one.
- **The last track**: something that falls alone is followed down, and a message says where.
- **Rain shortens a small radar's reach** and hardly touches the large one. Snow does not. A hostile jammer blinds it beyond a certain range, shorter the nearer the jammer.
- **Radars make noise on the radio**, which a noise blanker cuts.

Setting: **Radar warns of raids**, on. Off, raids come as usual.

### Raiders on foot

**Fit the moving-target filter and the radar also warns of raids that walk in**, by how far out it sees people. It counts them and says from which side, never who
they are. It needs no radio on their side, so it sees tribes too.

| Radar with the filter | On low ground | From high ground |
| --- | --- | --- |
| Gap-filler | under half an hour | the same: its power stops it |
| Air-search | about an hour | up to about two |
| Long-range | an hour to an hour and a half | up to about three and a half, 4 at most |

Radio hears raiders much farther out: [who warns you first](help-from-other-factions.md#who-warns-you-of-a-raid-on-foot).

### Upgrades

**See every one, with pictures, in [the catalogue](signals-upgrades.md).**

| Upgrade | What it does |
| --- | --- |
| **Lattice tower**, **tall tower** | Sees further. Aircraft climb over a tall one, and no low run is flown through it. The window says how much, at that very station |
| **Automatic plot extractor** | Identifies as a skilled watch would |
| **Frequency agility** | Sees 1.4 times as far through a jammer. Fire-control radars take it too |
| **Moving-target filter** | Sees aircraft below 100 m, and **warns of [raiders on foot](#raiders-on-foot)** |
| **Radar data link** | Shares its picture with another colony your stations reach |
| **Watch alarm** (on the console) | Wakes whoever has Radar watch highest for an unidentified aircraft, missile or shell. **Held raids ring without it** |

**A picture from another colony is as fresh as its link**: every 3 minutes over clean VHF, 23 over weak HF, half a minute between data modems, all but live by microwave, hourly by a bounce. Between two pictures a contact stands still and fades.

### Passive radar

**Seeing with no radar at all.** Fit it to a **radio terminal**, after the radar research. It listens for other people's broadcasts coming back off aircraft, out to about 100 km, and **no radar jammer touches it**.

- **It needs a broadcast**: a town with a radio within 12 tiles, friend or enemy, or your own evening programme from another station.
- **It needs a quiet VHF antenna** that hears all round, well away from your machines. Its pane says what the noise costs it.
- It sees a drop's carrier far off, and a low air raid only near a town.

## What flies over your part of the world

**Other factions fly: trade, patrols, doctors, survey flights, and now and then somebody who is lost.** They land nowhere near you and attack nobody.

| You have | You notice |
| --- | --- |
| **A radar** | Each flight near you, as far as its height allows |
| **An [air band radio](radio-convoys.md#aircraft-and-boats)** and somebody listening | Their pilots, within about 40 tiles |
| **Both** | Who it is, where from and where to |

- **Some come again and again.** After three sightings you know a flight by its route. **When it does not come, you are told.**
- **A lost pilot** may ask the way. Somebody at a radio talks them home, for goodwill. **A radar that sees them makes it certain.**
- **Two factions at war** may send missiles or an air strike at each other's towns, **never at you**. A town that is hit may ask for **5 medicine of any kind within 10 days**, as a gift.

**Settings** (Signals and Society settings, Radar and air defence, The sky over the region): **Other factions' flights** (Some at first) and **Enemies of each other exchange missiles** (on).

## Traders on the ground

**Trading parties travel between the towns near your colony, along the roads.** Each is on the world map, but **you see one only once you
know of it**:

| You have | You find out |
| --- | --- |
| **A radio station** and somebody listening | Parties whose town keeps a radio, within about 40 tiles, as your stations hear them |
| **A radar** | Parties within **3 tiles** of that home |
| **People nearby** (a home or a caravan) | Parties passing within **1 tile** |

- **Click one** for whose it is, where it comes from and goes to, why, and how you know of it.
- **They attack nobody.**
- **With world industry on, each carries real goods**: its panel says what, and what it offers you leans the same way. Goods for a
  trade deal that are lost on the road are missed where they were going.
- **A hurt town sends nobody** for a while.
- **A town held by another side** (captured in a war) **trades with nobody**, by road or by sea. The radio log names who holds it.

**To meet one, stop a caravan on its tile.** The party waits up to half a day for you. Your caravan gets two buttons:

| Button | What happens |
| --- | --- |
| **Trade** | The game's own trade window, with their goods |
| **Attack** | **Their faction becomes hostile at once**, as if you had attacked one of their towns, and your caravan fights the party's people for what they carry. **Their allies hear of it on the radio** and each think 10 worse of you |

**Some towns have a weekly run** to another town:

- Once your people have found two of its parties, **the radio log tells you the run is known**. From then on **it tells you the week
  it does not come**, and why, when the run is back, and when it stops for good.
- **A run between towns with a trade deal lasts as long as the deal.**

**Settings** (Signals and Society settings, Radar and air defence, The sky over the region):

- **Traders on the ground**: Few at first, up to three at once.
- **Show every trader on the ground and at sea**: off.
- **Traders take the game's own way**: off, so they keep to the roads.
- **Caravans may attack traders on the ground or board them at sea**: on. Off takes the Attack and Board buttons away.

## Coasters at sea

**Small trading ships sail between the ports near your colony** (towns on a coast or a lake shore, within about 30 tiles of a home), each to
another port up to 25 tiles away. Like the traders on the ground, **you see one only once you know of it**:

| You have | You find out |
| --- | --- |
| **A radar** at home | Coasters within its reach over the sea (a mast on the coast sees farthest) |
| **A marine radar** on a boat of yours, transmitting | Coasters on its scope |
| **A radio station** and somebody listening | Coasters whose port keeps a radio, heard on the marine channel |
| **An AIS receiver** on a station (after its marine transceiver, with the marine antenna on its mast) | Every coaster within its reach, by name, with **no radar and nobody listening** |
| **People nearby** (a home on the coast or a caravan) | Coasters within **1 tile** |

- **A coaster your AIS receiver hears is named from the start** on the world map and the scope, never "unknown vessel", with her port and
  where she is bound. **A ship that keeps her AIS switched off** is found only by a radar or an eye.
- **Click one** for her name, her home port, where she is bound and why, and the last line of her logbook.
- **They attack nobody.**
- **A ship that calls at your jetty may be one of them** ([the harbour](harbour.md#ships-that-call)).
- **Two ports with no sea lane between them** (more than 60 tiles of water, or none) send no coasters to each other.
- **A port held by another side** sends no coasters and receives none.

**To meet one, stop a convoy of your boats on her tile while she is out on the water.** **A ship in port cannot be boarded.** You get two buttons:

| Button | What happens |
| --- | --- |
| **Trade** | The game's own trade window, with her hold |
| **Board her** | A window shows her crew (as many as her side's boats carry) against your people able to fight. **Her crew give up only to twice their number or more**; with fewer, the window says how many it takes. If they give up, **her hold is yours**, her faction becomes hostile at once, **their allies hear of it on the radio**, and she sails home empty |

**The sea decides when they sail.** Her panel says why, with the waves and her limit.

- **Too rough ahead** for what her side's boats are made for, and she **stays in port**. Her home port's card on the Ledger counts it.
- **Caught out**, she **turns back** if home is nearer, or **runs on** for the far port.
- A sheltered harbour (a bay or a fjord) is calmer in its own waters.

**Each coaster carries real cargo**: food, raw goods, made goods, medicine and weapons, loaded from what her port can spare. Her panel
says what.

- **Trade with her at sea, board her, or let her call at your jetty: the goods you see are her hold.**
- **After a poor harvest a port has little food to send**, and a port in hard times loads less.
- **She sails for the port that needs her most**: one in hard times, or one whose harvest failed. Food landed there helps it recover.
- **A ship lost or taken costs her port what she really carried**, and a salvage award is on what was really aboard.

**A coaster can get into trouble in a storm**, when your storyteller chooses, and only in a sea that is really above what she was made for.
You hear her call on the marine channel (or see her from the shore), in a letter:

- **Pan-Pan**: broken down and drifting. Nobody is in danger yet, and she rides it out if the sea eases.
- **Mayday**: taking water. In that sea she stays afloat for **6 to 36 hours**, less the worse it is; her panel counts it down.

**A convoy of your boats on her tile** (in a sea its boats were made for) gets three buttons:

| Button | What happens | Her side |
| --- | --- | --- |
| **Take off her crew** | They ride with you and are landed when the convoy next stops at your colony or a friendly town | Thinks **5 better of you for each, 20 at most** |
| **Stand by her** | If she sinks, you take her crew off first | Thinks **10** better of you if she rides it out |
| **Take her in tow** | Your convoy moves at **half its pace**, and the line parts if the sea gets too rough for either boat. Bring her into your colony or a friendly port. A sinking ship still sinks in tow, but your convoy takes her crew off | **Pays a salvage award of 15% to 50%** of her hull and cargo, more for a worse sea and for reaching her within a day |

**If your boats were within 3 tiles, could have come, and didn't**, and she survives, her crew tell: her side thinks **10 worse** of you.

**Settings** (Signals and Society settings, Radar and air defence, The sky over the region): **Coasters at sea** (Few at first: up to two at once), and **Show every trader on the
ground and at sea** (off), shared with the traders on the ground.

## Looking back on the scope

- **A trail** behind each contact is its last three hours.
- **The slider below the scope winds the sky back, up to a day.** The world map shows the same moment.
- **The strip at the bottom is the last 15 days**: regular flights, with a **?** where one did not come, then other aircraft, missiles and raids. Click a mark of the last day to go back to it.
- **Only what your radars saw is there.** A day without power is a gap.
- **A small yellow dot** beside a row means it changed since you last looked. D'thorga Framework's setting **Mark what changed since you last looked** turns it off.

## Missile batteries

**Research surface-to-air missiles** (after radar). A battery is three things, all **under open sky** with power:

1. **A radar station**, which finds the targets.
2. **A fire-control radar**, which guides the missiles: **one target at a time**, two with the **second tracker**, four with the **phased-array antenna**.
3. **Launchers of the same system** within its ring: **25 cells** for short-range, **30** for medium-range, **40** for long-range.

**A short-range radar cannot guide a medium-range launcher, nor any other mix.** While you place either one, the rings and links show:
**green** reaches, **red** is too far. Planned ones count, so you can lay out a whole battery at once. A launcher with no radar says why it
cannot fire, and what to build.

**To put launchers wherever you like, fit buried launch cables** to the fire-control radar (**Upgrades** on the radar). It then reaches
its launchers and gun turrets anywhere on its map. **Every map needs its own battery**: cables do not reach another colony, and firing at
aircraft and pods overhead needs a radar station on that same map.

Make **missiles** at the fabrication bench. Colonists haul them to the launcher.

**Keep people clear of the launchers.** A launch burns and briefly stuns anyone within the ring drawn while the launcher is selected
(3, 4 or 5 cells by its size), and may set grass alight close by. Batteries fire by themselves in a raid, so keep paths and stockpiles
out of the ring. The setting **Launch backblasts hurt people** (D'thorga Framework, Fire, gas and launches) turns it off.

<!-- generated: table air-defence-systems -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: cells in the rows Short-range, Medium-range, Long-range. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| System | Reaches | Height | Holds | Fires at |
| --- | --- | --- | --- | --- |
| **Short-range** | 400 m to 6.8 km | Up to 3 km | 4 | Aircraft and pods **over the colony**; air raids in their last kilometres |
| **Medium-range** | 1.5 to 25 km | 60 m to 13.7 km | 3 | Drop and air raids **on their way in** |
| **Long-range** | 7 to 35 km | 450 m to 27 km | 1 | A drop's carrier on its way in; never a low air raid |
<!-- end generated -->

- **Only the short-range system fires over the colony itself.** The others thin out a raid while the radar holds it. Cut down far enough, it turns back.
- **A pod that is hit still lands**, with everyone inside downed.
- **Pods that fall with no warning are not fired on**, unless you turn on **Air defence fires at unidentified contacts**. Friends and neutrals are never fired at on purpose, outside an [air defence zone](#air-defence-zones).
- **Hold fire** stops its launchers. Use it when a friend flies in, if [mistakes](help-from-other-factions.md#your-own-missiles) are on.
- **Gun turrets within a fire-control radar's ring aim better** at aircraft and falling pods; with buried launch cables, all on the map.
- **Raiders' aircraft fire chaff and flares at your launches**, with D'thorga Framework's vehicles. Flares may draw off a short-range
  missile, chaff a medium- or long-range one. Chaff shows on the scope as flickering speckles. **Chaff and flares can draw your
  missiles off** turns it off.

| Upgrade | What it does |
| --- | --- |
| **Buried launch cables** (fire-control radar) | Reaches its launchers and gun turrets anywhere on its map |
| **Ready rack** (launcher) | Holds twice as many missiles, and half the time between launches |
| **Optical tracker** (fire-control radar) | Follows a target when jammed, to 3.4, 12.5 or 17.5 km. **Rain, snow and fog blind it** |

The figures are approximate, after the Rapier, the Hawk and the S-75.

## Air defence zones

**Claim the sky round your home.**

1. Select a radio station with an **aviation transceiver** and press **Air defence zone**. A station with no guard frequency shows the
   button greyed, and says why.
2. Press **Declare a zone** in its window.
3. **Keep somebody on radio watch** (or a subpersona) while it is declared.

- **Where it reaches:** land your colony and its client states hold, and a band **4 tiles** round your homes and client towns, wherever
  your radars see. On the world map it is a blue ring round the home.
- **Aircraft call in.** Every aircraft of a faction that is no enemy of yours calls your station on the guard frequency as it comes in.
  With nobody on radio watch the call goes unheard, and the aircraft counts as unknown.
- **Friends file a flight plan.** Help you asked for files one as it sets out, so your batteries know it with nobody on watch. The
  window lists the plans filed.
- **An aircraft that says nothing**: unknown and coming at one of your homes, or an enemy's warplane, and a battery in reach fires one
  missile at it. Unknown and harmless, it is only logged. A shot at a faction that is no enemy of yours costs **15 goodwill** with it,
  hit or miss. **Air defence zones fire at silent flights** (Signals and Society, Air defence) turns the firing off.
- **Some resent it.** Each season, factions whose aircraft crossed it lose **2 goodwill** with you, never your allies or client states.
  The faction that likes you least then flies through without calling, to defy it; the window names it.
- **The window** shows the zone's scope, every aircraft of the last day coloured by what it did (green called or known, pale unheard,
  amber silent, red an enemy or fired on), the plans and a log. Hover a blip or a row for who it was.

### Enemies who pretend to be someone else

**An enemy's air raid may call your station on the guard frequency as another faction's flight**, as your radar first sees it; so may
an enemy's scout over your zone. Tribal and medieval factions never do. **Whoever keeps radio watch judges it**:

- **They see through it if their Social reaches the bar**: 6 against an industrial enemy, 10 against a spacer one, 14 against an
  ultra-tech one. **4 more** when the faction claimed really has a flight plan due with you; **2 less** for each of the moving-target
  filter, the plot extractor and the optical tracker at that home.
- **Believed**: your batteries hold their fire, and the radar names the raid only once it is four fifths of the way in.
- **Seen through**: it is named at once, and the faction it pretended to be thinks less of the raider and trusts you more.
- **A subpersona only logs it, unconfirmed**, and nobody listening means nobody heard it: the radar then identifies the raid as usual.
- **Enemies may bluff your air defence** (Signals and Society, Air defence) turns it off.

## Silos: our own missile, and a missile defence

| Silo | Research | What it does |
| --- | --- | --- |
| **Strike silo** | Medium-range missiles, after the anti-satellite missile | You launch its missile at a town or camp |
| **Interceptor silo** | Missile defence, after medium-range missiles and long-range air defence | **Fires by itself** at a hostile missile coming down |

- **Both are in the Radio menu, hold one missile each, and need power and the open sky.** Craft their missiles at the fabrication
  bench. Both throw their missile out cold, so nobody nearby is burnt.
- **Two buttons**: **Keep loaded: ...** picks which missile, and **Keep it loaded** is the switch: while on, haulers bring that one whenever
  the silo is empty. **Take the missile out** sets it down beside the silo.
- **Launch smoke** (D'thorga Framework, Fire, gas and launches) applies as to every launch. **Launch backblasts hurt people** does not: these have none.

**To strike:**

1. At the strike silo press **"Launch at a place"** and pick a town or camp on the world map: **any faction's**, within the missile's
   reach. Over each tile the pointer says why not, or how far and how long. A camp can be struck only while your people have its map open.
2. **Striking a faction you are not at war with may start a war**: when the missile lands they become your enemy, if they
   [can tell that it was yours](missile-boat-and-the-world.md#after-a-strike). The pointer warns you.
3. **Everybody who hears that it was yours trusts you less.** The faction struck: 15 less for a plain warhead, 40 for a nuclear one. Every other faction you
   have met: a fifth of that. **Your first nuclear strike costs 20 more with all of them.**
4. **Two keys** (setting **Two keys to launch a strike**, D'thorga Framework, Fire, gas and launches, on by default): pressing Fire calls the two
   nearest colonists who are awake, calm and willing to do violence. The missile goes once both have turned their keys; **Stand down**
   calls it off. With the setting off, a strike fires on your order alone.

- **A submarine fires only with two such people aboard.**
- **Plan a strike for a time** in [launch control](radio-satellites.md#planning-a-strike): it shows how far, how long, and how much warning
  the target would have. **It never leaves by itself**: people are called to turn their keys, and with the two keys off **a strike
  planned for a time still needs** your order.
- **Flight time**: about 7 minutes plus 2.3 for each 1,000 km, game time. You can follow it on the world map, and your radar sees it climb.

**What each missile does:**

- **The high-explosive warhead** bursts in the middle of an open map: the game's bomb damage out to 8 cells. **Under thick rock roof it
  bursts on the mountain** and hurts nothing below. **A town with no map open loses 4 of its people**, which thins its defenders for a
  while, and the town remembers being struck.
- **Other warheads** (research: Special warheads, then High-altitude burst, then Nuclear warhead), each its own missile for the same silo:

  | Missile | What it does | By sums, no map open |
  | --- | --- | --- |
  | **Penetrator missile** | Drives through thick rock roof and bursts below it: a smaller blast, 4.9 cells. Reaches 2,500 km | 3 people lost |
  | **Submunition missile** | 24 small blasts spread evenly over a ring about 36 cells across; each is stopped by thick rock over the spot it falls on | 6 people lost |
  | **High-burst missile** | Bursts far overhead and hurts nobody. Its pulse knocks radios off the air on that map, silences towns and relays across the region for days, and the sky soaks up long-range radio for hours. Needs 40 uranium | Nobody lost; the town's radios go quiet |
  | **Nuclear missile** | Bursts on the ground in the middle. Its fireball takes everything within about 12 cells and every roof over it, a mountain's too. Its blast reaches about 45 cells and its heat about 120, starting fires and burning people in the open; mountain rock further out shelters those under it. The map's radios go off the air, and fallout lies downwind (with D'thorga Medical, people take its dose). Any open map on a tile beside it feels its heat, with fallout drifting in. Needs 120 uranium | By the setting **What our nuclear warhead does to a town you cannot see**: 40 people lost (the default), the town destroyed, or a ruin left for a caravan to salvage through its fallout |
- **Cruise missile** (research: Cruise missiles): a 450 kg warhead (a 5.9-cell blast; 3 people lost by sums) that flies about 50 m up at
  880 km an hour, to 2,500 km. **It takes hours, not minutes**, and a radar sees it only once it comes over that radar's horizon, close
  in, so a defence has little time to answer it. A strike silo holds one; **a submarine's tube holds seven**.
- **Decoy missile** (research: Special warheads): it carries nothing, but **a radar and a missile defence take it for a missile** and
  spend interceptors on it. **Fire it first** and it draws them from the missiles behind. It comes down harmlessly and **starts no war**,
  but a faction not at war with you **loses 15 goodwill** with you where it lands. No other faction defends against missiles, so it
  matters only against a defence of ours.

**A submarine's tubes take more than missiles.** Load any of these from her hold with **Load tubes from the hold**:

- **Tube-launched satellite** (research: communications satellites and medium-range missiles): **Launch from a tube** and choose it.
  It goes straight up over where she is, on the surface or at launch depth, and works as a silo's communications satellite does.
  That button sends it a random way; to choose, plan it from the boat in [launch control](radio-satellites.md#planning-a-launch).
- **Lockout chamber** (made at a machining table, no research): it stays in its tube and gives her **Land a party**, the **only way
  anyone leaves her while she is under**. Hold her steady at **periscope depth** (it works at 40 m or shallower); **4 people go out
  each half-hour cycle** and swim to the nearest ground within about **50 cells**. **Whoever has her helm stays aboard.** **Take a party
  aboard** brings her people within those 50 cells back the same way, on the same cycle.

**The interceptor silo fires by itself:**

- **At a hostile missile coming down within 200 km**, **only once a radar of the colony holds it**, and only if more of its flight is
  left than the interceptor's 2 game minutes.
- **Build radar first**: without one it never fires, and its inspect line says so.
- **Two silos send two at one warhead.** A warhead engaged is always stopped, and a letter says so.
- **Who fires at you**: no other faction fires these missiles. **With InterRim Ballistic Missile, its warheads are met too**:
  an enemy's missile coming down near your colony is engaged by the same rules, once your radar holds it, and never lands. That mod's
  own anti-air missiles keep working beside ours, and whichever reaches it first takes it out.
- **To try the defence**, in development mode: "Missiles: a hostile missile at this colony" sends one from the nearest hostile town;
  "Missiles: a hostile decoy and missile at this colony" sends both together, the decoy first.

## Seeing over the horizon

**A radar that bounces its beam off the sky.** It sees aircraft, pods and shuttles **17 to 100 tiles away** on one side, and warns of drop and air raids **up to a day ahead**.

- **It is two places away from home**, a **sender** and a **receiver**, 3 to 6 tiles apart. Caravans build them.
- **It sees nothing nearer than 17 tiles.** Stand the receiver **about 17 tiles behind your home, looking over it**, and raids are followed almost to your door.
- **It looks one way for good.** You choose when you found the receiver; the menu says how many enemy towns lie there. Its info box gives the bearing.
- **It never sees raiders on foot.**
- **The sky decides how far it sees.** Dusk is best; summer noon and the sun's quiet years are poor; a solar flare shuts it by day.

**To build one:**

1. Research **over-the-horizon radar** (4,000 points), after long-range radar and HF radio.
2. Stop a caravan on open land and press **Found a radar site**. The window says what every stage takes before you pay.
3. **Leave people there.** Each of three stages is about 2 days' work for three; the last two need **Construction 6**. Bring more with **Hand over materials**. A drill rig, an excavator or a helicopter with them speeds it up, for its fuel.
4. **Bring electricity**: packed **radioisotope generators** (ours or Rimatomics') with **Set up a generator**, or a [power line](power-lines.md) from home.
5. Have a working **radar console** at home.

| | The sender | The receiver |
| --- | --- | --- |
| 1. Camp, clearing and ground wires | 150 steel, 8 components | 150 steel, 8 components |
| 2. Masts | 600 steel, 10 components | 500 steel, 10 components |
| 3. The set | 200 steel, 25 components, 6 advanced | 100 steel, 15 components, 4 advanced |
| Electricity | **1,000 W at least, 3,600 W at its best** | **500 W** |
| Room for generators | 12 | 6 |

- **Its picture comes home** by the fastest there is: microwave, data radio, a power line, or the **HF set it has by itself** (home then needs an HF station with the HF modem). With no way home, the scope keeps the last for 12 hours.
- **A raid seen far out** comes with a letter that says whether this radar will follow it in, or lose it and when.
- **It runs by itself.** People on the receiver's tile identify contacts twice as fast.
- **With Repeater masts and radar sites wear and can be raided** on (it starts **off**), a site wears out in about a year unless somebody stays or services it (2 components), and the storyteller may send raiders from a hostile town within 12 tiles to take its generators, dishes and masts.
- **With Vanilla Outposts Expanded: Power Grid**, such an outpost that feeds no home can power it.

### Its job: the air, or the HF bands

**It does one thing at a time.** Use **Radar's job** at the receiver, a console, or beside its line on the scope. A change takes an hour.

| Job | What you get | What you give up |
| --- | --- | --- |
| **The air** (as it starts) | Far aircraft and early raid warnings | |
| **The HF bands** | The true HF sky for the next 12 hours, and HF 3 dB better through it | **All far warnings.** Ordinary radars go on |

- **Give it the bands for 3 or 6 hours** and it goes back by itself.
- **Read it on the HF bands tab**, under **The true sky, by radar**. **Filled: speech. Outlined: only Morse.** The number is for how many hours yet; a grey **+3** opens in three hours.
- **Only places whose way goes through the sky it looks at** are there. Select the receiver to see that sky in blue.

### Its noise on HF

**You choose who pays for what it sees.** Use **Any frequency** at the sender or receiver.

| Any frequency | What the radar sees | Who hears it |
| --- | --- | --- |
| **Off** (as it starts) | A little less | Only HF sets within 3 tiles of the sender |
| **On** | Its best | Everybody on the bands it uses: **12 dB more noise on the side it looks at, 4 dB elsewhere**. Yours too |

- **12 dB makes far voice calls fail** and HF mail slow. Morse often still gets through. The **HF bands** tab marks the bands and lets you hear it.
- **Towns that hear it write.** Promise to keep to clear channels, which turns it off and pleases them, or say no. **They mind a broken promise.**
- **If sites can wear**, a rusty one leaks noise even when off. A service or people there cure it.

Setting: **Over-the-horizon radar fills HF with noise**, on. Off, nobody ever hears it and it sees its best.

## Finding things in orbit

**Needs Odyssey, and its first two settings are off until you turn them on** (mod settings, Space page).

- **Orbital objects are found only by radar**: asteroids, stations and wrecks stay hidden until found. Research **space surveillance** and fit the upgrade to a **long-range radar**. It finds what circles within about 30 tiles of overhead, a station further off and a ship only from nearer.
  **In a colony under way, this hides everything not yet found.**
- **Orbital objects show only while a radar covers them.**

Your own things, places you have a map on and quest sites always show. **With Hard Burn**, so do the places you were told of (a contract's site, a captain's rock, colonists adrift in a lifeboat), and what a ship of yours has found up there counts as found. Select a place in orbit to read **who holds it**.

**The same radar also finds what Hard Burn still hides** up there, once an hour: wrecks, outposts, trading posts. Setting: **Radar on the ground finds hidden places in orbit**, on.

## Jamming

**A jammer switched to radios floods the bands with noise for a long way around, yours as well.**

| Jammer | How to switch it to radios | What it covers |
| --- | --- | --- |
| The Busbar generator set's **jammer mast** | Its **Jammer** button ([the generator set](generator-set.md)) | Every band |
| A **radio jamming pod** on an aircraft, in place of the self-protection pod | Its own switch, **off** at first. Only in the air | VHF and UHF, never HF |
| The **EA-6B Prowler** (with D'thorga Patches) | Its **Jams** button. On radios alone, its turret, shield and power jamming stops; the **ICAP III** suite keeps radar at full strength beside radios | 2 m, the air band, 70 cm |
| A **barrage jammer** or a **band jammer**, buildings of your own (below) | Its **Send noise** button, or the jamming console | Every band, or up to three bands you pick |

### Jammers you build

**Four buildings, in the Radio tab**: a barrage jammer and a band jammer, each heavy-duty or light, and a **jamming console** to set them.

<!-- generated: table jammers -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Power column, the Research column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Building | Sends | Covers | Power | Research |
| --- | --- | --- | --- | --- |
| **Heavy barrage jammer** | 2,000 W | every band | 5,000 W | Microelectronics, High-power amplifiers |
| **Light barrage jammer** | 400 W | every band | 1,000 W | Microelectronics |
| **Heavy band jammer** | 1,000 W | up to three bands you pick | 2,600 W | Software radio, High-power amplifiers |
| **Light band jammer** | 150 W | up to three bands you pick | 400 W | Software radio |
| **Jamming console** | nothing | sets every jammer on its map | 150 W | Microelectronics |
<!-- end generated -->

- **Fewer bands, denser noise.** A barrage spreads its watts over every band. A light band jammer on the 2 m band alone drowns radios
  there further than a heavy barrage does.
- **Leave the band you talk on alone**, or move your talk to another: your own radios are drowned too in what a jammer covers.
- **Each starts on standby**, silent and drawing a tenth of its power.
- **It heats while it sends.** At 95 °C it falls to a **quarter of its power** until it is below 75 °C, then goes back up by itself: heavy barrage after about 8 hours from cold, the
  light band jammer after about 20. A cooler day, a rest on standby or the **jammer cooling** upgrade holds it off. An **amplifier stage** heats it twice as fast.
- **Allies take offence.** A friendly or neutral town whose radios you drown (its nearby radios within about a tile, its shortwave much
  further) writes to you, and a message warns you, after 6 hours; then its faction thinks less of you, a point every 6 hours, never below zero.

**The console**: press **Open console** on the desk. It shows every band (your stations as green peaks, each jammer as a red bar, amber
for allied towns drowned), a **waterfall** of the band you pick, your jammers, and **who is drowned**.

| Key | What it does |
| --- | --- |
| Left and right | Pick a band |
| Up and down | Pick a jammer |
| **Space** | Jams or frees the band |
| **Enter** | Sends or stands by |
| **S** | With the spot exciter: puts all the jammer's noise into one narrow slice of the band shown |
| **Shift with left or right** | Moves the slice |
| **Shift with up or down** | Widens or narrows the slice |
| **F** | With the follower's receiver: **Follow** |

- **A spot, with the spot exciter.** Fit a band jammer with the **spot exciter** (its Upgrades button), then press **S** at the console,
  or use the buttons under the jammer. A slice one channel wide drowns radios much further away than the whole band would, but only
  those whose channels sit in it.
- **Place in band** on a station moves its channels within their band: away from an enemy's spot, or away from your own, so the colony
  keeps talking on the band you jam.
- **Pirate stations have a band of their own** (with Ideology): the 2 m band when their town is near, otherwise 80 m or 40 m. The console
  shows them as red peaks. To spare your colonists, jam where the peak is.
- **A jammer that follows them**: fit a band jammer with the **follower's receiver** too (after the spot exciter), pick its bands, and
  press **Follow** under it at the console. Once an hour it listens across those bands and puts its spot on a pirate or propaganda
  station on the air there. **It needs power, not sending**, to listen.
- **Some stations hop** across their band (every spacer faction's, some industrial ones'): the waterfall shows a staircase. **A spot that
  stays put drowns only a small share of a hopper. A follower moves with its hops** and drowns all of it.
- **Your jammer can be found.** A hostile town in reach that can listen takes bearings on it while it sends: about 6 hours in, a
  message warns you; about 18 in, they know where it is, and the next raid they send makes for the jammer first. **Switch it off and
  their bearing fades.** The inspect pane says who has a bearing on it.
- **Your radars and stations can be found too**, with **Enemies hunt our running radars and stations** on: a radar within a day or so,
  a station that only talks now and then in days. **Short bursts** on a radar make it ten times slower to find, but it sees only during
  its bursts, so warnings come later.
- **Frequency hopping** (research after Software radio, then a station upgrade): enemies who do not hop their own radios can no longer
  overhear that station, so they cannot ambush a trader you ask for by radio or read the mail it sends, and they take twice as long to find it.

Settings: **Allies resent our jamming**, on; **Other factions find our jammers**, on; **Enemies hunt our running radars and stations**, off.

- **What fails, in order**: a remote vehicle's picture (its guns fall silent), speech, then its control link. **Morse lasts longest.** A turret joined **by coax** is untouched.
- **What still gets through**: a radio close to its station, or nearer it than the jammer is, and a strong one.
- **Jamming has no edge.** It falls off with distance, and walls do not shield from it.
- **Calls between places fail too**, from a map with a jammer on, or under an aircraft with its pod on. A repeater outside it is the way round.
- **How to tell**: the radio's reason reads **jamming drowns the signal**.
- **With The Dead Man's Switch**, jam the call: at its bases an uplink cannot call reinforcements or mortar fire while a Busbar's mast is on radios. **The call goes out once jamming stops**, so destroy the uplink or keep on.

Setting: **Jamming reaches radios**, on. Off, jammers blind radar only.

### Finding who sends

**A direction-finding set on a vehicle shows which way each radar, jammer and transmitter of other people lies.** Fit it at the vehicle
workshop (its own mount, on any vehicle, boat or aircraft; Software radio research). It starts on standby: switch it on with its load's
switch. **The EA-6B Prowler needs no set**: its own receivers do it, three times as exactly.

- **Two bearings fix a place.** Two vehicles with sets, apart, or one that drives a leg and listens again. Where the lines cross well,
  the fog on the map lifts round that spot, with a message. The set is a few degrees off, so the spot may be a little out.
- **Across the world**: on an aircraft, a convoy or a truck at home, it finds other factions' **hidden radar sites**. Two bearings from
  different places put the site on the world map.
- **Every fix is written down** in your mail: what, where, on what band, when, and how far the spot may be off (a few degrees out at a
  long range is a wide spot; a square cut is the best). **Send it on to them** offers the note to a friendly town within 10 world tiles
  of the place that knows you (+2 goodwill).
- **Select the vehicle to see its bearings** as orange lines on the map.
- **It only listens.** Nothing can hear it.

## With other mods

InterRim Ballistic Missile's enemy missiles and Combat Extended's long-range shells show on the scope and warn you by letter. Fortified Features Framework's missiles and radars, and a Rimatomics radar dish, are listed too.

### Aboard a ship, with Hard Burn

With Hard Burn, a radar or jammer of yours built aboard a gravship counts in its fights in space.

| Built aboard | Counts as | Worth | Heats the ship by |
| --- | --- | --- | --- |
| **Gap-filler radar** | A sensor | 6 km further | 0.15 MW |
| **Air-search radar** | A sensor | 14 km further | 0.5 MW |
| **Long-range warning radar** | A sensor | 28 km further | 1.5 MW |
| **Light band jammer** | Countermeasures | 0.3 | 0.16 MW |
| **Light barrage jammer** | Countermeasures | 0.4 | 0.4 MW |
| **Heavy band jammer** | Countermeasures | 0.7 | 1.04 MW |
| **Heavy barrage jammer** | Countermeasures | 1.0 | 2 MW |

- **Keep every radar aboard powered in a fight.** Hard Burn averages a ship's sensors, so one without power, or damaged, pulls the others down.
- **A jammer aboard counts, draws its full power and heats the ship while its power is on**, on standby too. Switch its power off to stop it.
- Hard Burn counts no more than 1.5 of countermeasures for one ship, so one heavy barrage jammer and one light one are nearly all it can use.
- An over-the-horizon radar and a fire-control radar add nothing: one looks by the sky above it, the other only guides missiles.

## Different from vanilla

| With RimWorld | Here |
| --- | --- |
| You learn of drop pods as they arrive | A radar tells you minutes to hours before, with a side and a count |
| A turret shoots at any enemy in its range | A missile battery shoots only at what the radar has identified as hostile, with a fire-control radar of its own size |
| A roof keeps a machine safe from the weather | A roof over a radar, a launcher or a dish stops it |

<!-- guide covers: PhobosRadio_Radar* -->
<!-- guide covers: PhobosRadio_FireControl*, PhobosRadio_Launcher*, PhobosRadio_Missile* at missile-batteries -->
<!-- guide covers: PhobosRadio_BarrageJammer*, PhobosRadio_BandJammer*, PhobosRadio_JammerConsole at jammers-you-build -->
<!-- guide covers: PhobosRadio_RadarSiteHf, PhobosRadio_OverTheHorizonRadar at seeing-over-the-horizon -->
<!-- guide covers: PhobosRadio_PenetratorMissile, PhobosRadio_SubmunitionMissile, PhobosRadio_HighBurstMissile, PhobosRadio_NuclearMissile, PhobosRadio_DecoyMissile, PhobosRadio_Interceptor, PhobosRadio_TubeSatellite at silos-our-own-missile-and-a-missile-defence -->
<!-- guide covers: PhobosSky_WatchRadar at what-flies-over-your-part-of-the-world -->
<!-- guide covers: PhobosRadio_AirDefence, PhobosRadio_MediumAirDefence, PhobosRadio_LongAirDefence, PhobosRadio_PhasedArray, PhobosRadio_TrackPrediction at missile-batteries -->
<!-- guide covers: PhobosRadio_LongRangeRadar at its-job-the-air-or-the-hf-bands -->
<!-- guide covers: PhobosRadio_SpaceSurveillance at finding-things-in-orbit -->
<!-- guide covers: PhobosRadio_FrequencyHopping at jamming -->
<!-- guide covers: PhobosRadio_StrikeMissile, PhobosRadio_CruiseMissile, PhobosRadio_NuclearWarhead, PhobosRadio_SpecialWarheads, PhobosRadio_HighBurst at silos-our-own-missile-and-a-missile-defence -->

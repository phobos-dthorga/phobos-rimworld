# Satellites and orbit

**Launch satellites that pass on calls and mail round the world, hail trade ships from your own station, and bounce signals off what circles overhead.** Part of D'thorga Signals and Society. No DLC is needed unless it says so.
[Back to Radio](radio.md).

## Read this first (gotchas)

- **A tall mast hears worst straight overhead.** Build one antenna for the ground and one for the sky, on the same coax.
- **A geostationary satellite needs a tracking beam or a dish at home**, not a mast, a whip or a sky antenna.
- **A satellite must be over both ends at that moment.** Press **Show passes**.
- **The planet turns under a satellite**: its path moves west each lap and repeats each day, so a place sees it a few times a day, not every lap. Unbroken cover takes several. A place nearer a pole than its orbit tilts never sees it.
- **Satellites age**, and what one holds when its battery fails is lost (a setting, on).
- **Without power or under a roof**, a beam or dish hears next to nothing.

## Your first satellite

1. Research **communications satellites** (after HF radio and advanced fabrication).
2. Build a **satellite launch silo** (3 x 3, power, **open sky**) and a [sky antenna](#antennas-for-the-sky) on your station's coax.
3. Make a satellite at the **fabrication bench**. Colonists load it into the silo.
   - **With several kinds in store, tell each silo what it takes.** Press **Load** on the silo and pick a satellite: colonists then
     bring only that kind. On **any satellite**, as every silo starts, they bring whichever is nearest to them.
   - **A satellite with upgrades still in its queue is not loaded.** Finish them, or take them out of the queue; the silo says when it waits for this.
   - One already inside stays until it is launched or unloaded.
   - **Unload satellite** on the silo takes it out and sets it down beside it, with everything fitted to it. Colonists then
     load nothing there until you pick a load again under **Load**, or switch automatic refuelling back on.
   - **Unload fuel** is a button of its own, where the rocket needs propellant (with [D'thorga Chemistry](chemistry.md)). Haulers carry the
     flasks out. **While it is on, nothing comes in and nothing launches from that silo.** Switch it off to fill it again.
   - Select several silos to unload them all with one press.
4. Press **Launch satellite**. A lap takes 6 hours at first (mod settings, Space page, Satellites: 1½, 3, 6 or 12). Each lap its path over the ground is further west, and each day the passes come back at the same times.

**Select it on the world map** to see whom it hears now and when it next passes your homes. **Show passes** lists them all.

**Each silo has a number**, given as it is built and kept as long as it stands. **Name this pad** puts a name beside it. Select a silo, or
open launch control, and the numbers show over the silos on the map.

### Launch control

**Launch control** is one panel for every pad and silo, and every launch you plan. Open it
with **Launch control** on a satellite, a silo or the passes window, with **the launch button among the small buttons at the foot of the
world map**, or from a home's **Launch** tab on the world map.

- **It stands at the right of the screen**, left of the clock and as tall as the screen allows: wide on the world map, narrower on a colony's map, and it changes as you switch. **While the
  mouse is over it, the arrow keys are the panel's**, not the camera's.
- **On top, a timeline of the coming days** (1, 3, 10 or 60): your planned launches, each with how long it may be held; the hours a
  satellite is over the chosen place; and a lane for each satellite, marked with **the day its battery will be worn**. Launch its
  replacement before then. Other factions' satellites you know of have lanes too, in red. On the world map, each satellite's track for its
  next two laps and its footprint now are drawn on the globe.
- **Choose which satellites you see** at the right of the day buttons. **Show: 10 of 17** says how many are drawn on the
  globe, the flat map and the timeline; it is amber while a satellite that still works is hidden. Press it for every choice, and hold the
  mouse over any of them to read what it does.
  - **Worn-out satellites are hidden at first.** One that starts to work again comes back by itself.
  - **Each kind has its mark beside it**: a shape with a letter in it, the same as on the timeline and the flat map
    ([all the marks](reading-launch-control.md#the-marks-of-the-satellites)).
  - **Faint if never over** your chosen place leaves the satellites that never pass over it in view, but faint.
  - **The flat map starts without tracks and footprints**, apart from the launch you are planning. Switch them on under **Flat map**.
  - **It never changes the hours of cover or the best times.** Those always count every satellite of yours that works.
  - The satellites themselves always stay on the globe. Your choices are saved with the game; **As at first** sets them back.
- **Click a satellite's lane** to select it on the globe. Its track and footprint are then drawn on both maps, whatever you have hidden.
- **Click a planned launch** on the timeline to change it: **Launch by itself** on or off, **Wait up to 6 h** (0, 2, 6, 12 or 24 hours),
  which silo it is kept to, or remove it.
- **Pads**: every silo, and every launch tube of a boat, as a tile grouped by place. Each has lights for being placed,
  loaded, fuelled, powered and under open sky, with the first problem in words; what it holds, or **empty**; and the time to its next launch.
  **Click a pad to unload it**: under the board are **Unload satellite** (or **Take out its load**, for a missile or a boat's tube) and **Unload fuel**.
- **The weather can hold a satellite's launch**: lightning over the map, a flashstorm's too, and for 30 minutes after it; wind over 30 knots; or a hard frost.
- **Strike and interceptor silos are there too.** An interceptor silo's tile names the radar it fires on, and says **no
  radar** when nothing watches your sky. It fires by itself, so there is nothing to plan.
- **Boat**: a page for [a boat with launch tubes](strategic-submarine.md#her-page-in-launch-control), while you have one.
- **The Launch tab** on the world map lists a home's pads, or a boat's tubes, with their worst light and the time to the next launch. A satellite's tab gives
  its battery and about how many days until it wears out.

### Planning a launch

**New to the screen?** Press the **?** on its title, or read [Reading launch control](reading-launch-control.md). The names here are those of
the Plain display mode; the other modes' names are listed there.

On the world map, choose **Plan a launch** in launch control (on a colony's map, press **Plan on the world map**). Four steps, in order;
**Tab** moves to the next.

1. **What for**: what each settlement and ground station gets over the next day, talk and data apart, with the longest gaps, and what
   it would get with this launch. Click one to plan for it. **Add a place to cover** on the world map for somewhere you mean to settle or reach, and tick what it will need.
   - **Towns you order mail from**, where no ground link reaches them, and **your aircraft in flight** count only the hours one
     satellite sees both them and home. Add a town as a place to cover to see it too.
   - **Each radio telescope in orbit** shows the hours it passes over a home or a ground station to send what it hears, and how many
     days its memory lasts without one.
   - **Pictures down**: the hours a day a [recon satellite](#recon-pictures) passes over each place to send its pictures, and each home's
     [fast downlink](#the-fast-downlink).
2. **What**: the kind of satellite, with how many are loaded, and where it goes from. It starts from **any silo at** your home with one;
   pick one silo under **From** to keep it to that one, or **a boat** with a tube-launched satellite aboard. The menu says what each silo
   holds and takes; one that cannot launch now is grey and says why, and you can still plan from it.
3. **Where to**: the heading (the arrow keys turn it), or for a **geostationary** satellite its position, up to 60 degrees east or west of its
   silo. It says what the launch adds at the time set, and why where it adds nothing. **The best time** for the chosen place is the time of day when a launch fills the most of its gaps between your other satellites;
   **Other times** lists the next best, each with the hours **this one alone** would cover there. **Choose the best heading** tries them all.
   The flat map below is a strip of the whole planet, with this launch's track drawn pale.
   - **A place already covered all day says so**, naming any satellite that never sets there. A launch adds no hours there, so the times are
     ranked by the new satellite's own hours instead.
   - **A place the satellite can never see says so.** A geostationary one stands still in the sky, so no launch time helps: it names the
     nearest position that works, and **Move it there** takes it there. Places near the poles may have none.
4. **When**: the launch time, how long it may wait, and **Launch by itself**. **A new launch takes the best time until you move it**;
   **Use this time** takes the best time back. **Plan it** puts it on the timeline. **Nothing is
   launched before then.** A launch not planned yet waits as you left it when you close launch control, until you quit or load a game.

**At its time:**

- A letter comes before its time. With **Launch by itself** on, **it launches by itself** from the lowest-numbered silo there that
  holds the satellite you planned, with the same parts fitted.
- **Nothing holds one? Colonists bring it**, up to a day before, to the lowest-numbered empty silo that takes any satellite. **Keep machines
  and mechanoids topped up** must be on in the Framework's settings. That silo keeps the choice; one you set yourself is never changed.
- **Kept waiting by weather, power, propellant or a missing satellite, it goes as soon as that clears**, within the wait you set. Past it, the plan waits
  for the same time tomorrow.
- **A plan kept to a silo that holds something else turns amber** and says what is in there. **Move to silo 4** (or whichever holds the right
  one) puts it right; the satellite's path does not change, since every silo of a home launches from the same place.

### Planning a strike

With a [strike silo](radar.md#silos-our-own-missile-and-a-missile-defence) or a [boat with launch tubes](strategic-submarine.md#her-tubes), the first step offers **Satellite** or **Strike**.

1. **What for**: choose **Strike**.
2. **What**: the missile, with how far it reaches and how many are loaded, and which silo or boat it goes from. From a boat, also how many
   missiles and decoys leave together.
3. **Where to**: click a town or camp on the flat map, or **Choose on the globe**. The ring is how far the missile reaches. You see the
   distance, when it lands, and **how long before that their radar sees it**. Only industrial or more advanced towns with a radio have one.
4. **When**: the time, and how long it may wait. **Plan it** asks first if the strike may start a war.

- **It never leaves by itself.** At its time people are called to the silo to turn their launch keys: two, or one with **Two keys to
  launch a strike** off. Sleepers are woken; drafted people are not called. **Keep someone fit and undrafted at home.**
- **It waits for them for as long as you set**, at least 2 hours. After that it waits for the same time the next day.
- **Stand down** at the silo stops it and keeps the plan. Click the plan on the timeline to change or remove it.
- **If the target makes peace with you first**, the strike waits until you press **Strike anyway**.
- **From a submarine**, people aboard turn the keys, and decoys leave ahead of the missiles. [Her page](strategic-submarine.md#her-page-in-launch-control)
  has her patrol box and what leaves her next. Her own buttons still launch at once.

**While a satellite is over two stations, they talk through it**, however far apart. That includes a convoy beyond every horizon, and [a call to a far town](radio-people.md#calling-other-factions). Satellites in sight of each other pass calls on.

### Which satellite to launch

| Satellite | Channels | What it is for |
| --- | --- | --- |
| **Communications** (the first) | 1, shared by up to five calls | A start |
| **Linear-transponder** | 8 | Many calls at once, and [road pictures](radio-convoys.md#road-cameras) |
| **Mail** | None | Carries [mail](radio-mail.md#by-satellite) in its memory |
| **Geostationary** (its own research) | 4 | **Always up** for about a third of the world. Calls, mail, and **aircraft in flight with their own radio**. Too far for a hand-held |
| **Big-dish** (research **unfolding dishes**) | 12 | Geostationary, and **a plain UHF hand-held reaches it**, with nothing to point. 250 plasteel, 60 gold, 16 components, 12 advanced, 900 chemfuel, Crafting 14. **One launch in ten, its dish sticks** for 3 to 15 days |
| **Radio telescope** | None | [Maps the galaxy](radio-telescopes.md#a-telescope-in-orbit) |
| **Recon** (its own research) | None | [Pictures the world](#recon-pictures) along its track by day; [payloads](#payloads-heat-radar-and-listening) for night, metal and radios |

- **Batteries last about a year.** A worn satellite is quiet over the night side, and may go silent for good. Launch another in time.
- **Satellite tracking** (an upgrade for the desk and terminal) keeps the whole pass clean; without it a satellite low in the sky is a few decibels worse.

## Recon pictures

**A recon satellite pictures what lies along its track by day, and the pictures come home as files over the radio.** Research **recon
satellites** (after communications satellites), make one at the fabrication bench and launch it from the silo.

- **It pictures by day only**, a strip about two tiles either side of its track: towns, camps, ruins, convoys, ships at sea and
  fights. It never shows people. A place is pictured again only after half a day.
- **Its Sweep button chooses how widely it looks**: narrow and rare (1 tile either side, a place again after a day), standard (2 tiles,
  half a day) or broad and often (4 tiles, a quarter of a day). Narrow keeps the memory for close looks; broad marks more of the world
  but fills the memory faster.
- **Each picture is a file in its memory** (2 GB): a wide look is about 20 MB, a close look about 200 MB. **It comes down only over a home
  whose station has a data modem** (or a far ground station), at the link's real speed: a small **quick look** of each picture (0.5 MB)
  first, then the whole. A good pass brings down about one wide look and many quick looks, or, with the fast downlink below, all of them.
- **All your recon satellites' buttons are in [the survey desk](prospecting.md#satellites)**, and a button there chooses which satellites the map shows.
- **It can map the ground of a whole area** for ore and coal, strip by strip: [the desk's Send page](prospecting.md#send).
- **Ask for a close look**: select the satellite, press **Ask for a close look** and pick a place on the world map. It is taken on the next
  daylight pass over it and **a letter says when it is home**. A close look takes several passes to come down, or one by the fast downlink.
- **When the memory is nearly full**, its page and an alert say so: the next picture nobody asked for pushes out the oldest such one,
  unseen. A close look you asked for is never pushed out.
- **A researcher reads each picture at a research bench** (Research work, Intellectual): a quarter of an hour for a quick look, an hour for
  a wide look, two for a close one. By eye, a quick look shows towns; a wide look camps, convoys and a town under siege too; only a close
  look shows a wreck, or whether a town is in hard times.
- **A computer works up pictures on the home's store by itself** ([computers](computers.md#jobs-and-research-help)): it finds more than
  the eye in a coarse picture. **Neural picture analysis** and **picture fusion** (research) let it find more again.
- **What is new comes as one line and one report**, when the computers have finished, or after six hours if they are still busy. The
  report has a line for each place: what is new, what is gone, and what was seen there for the first time. Its button takes you there.
- **No report means nothing has changed**, also after a close look you asked for. The place's mark shows when it was last pictured.
- **A blurry picture never calls anything gone.** Only a picture sharp enough to have shown a thing can say that it has left.
- **What cannot wait never does**: a group heading for your home, or a town gathering for an attack, is a letter at once.
- **What was read goes on the world map as a mark with its age**, fading over two months; hover over it, or click it, for what was seen
  and when. A town in a picture counts as heard of for [the living economy](radio-towns.md#good-times-and-hard-times-the-living-economy) from the picture's date.

### The fast downlink

- **A recon satellite also sends its pictures down on X-band**, hundreds of times faster than on 70 cm. To hear it you need **a satellite dish with the X-band feed**
  upgrade and, on its coax, **a base station or radio terminal with the X-band receiver** upgrade (both after Recon satellites research).
- **With both, its memory empties in a pass or two.** Without them, pictures still come down on 70 cm, a few a pass.
- **The satellite's inspect text says which station hears it** and about how much a pass brings, or what your home is missing.
- **The passes window shows it beside the 70 cm take**: a home's card adds **Fast down** (this pass) and **Fast down in a day** (or
  **Fast down now** while it is up), or says what the home lacks. Launch control's **What for** step shows each home's fast downlink for a day,
  so you can see where a dish would pay.
- **X-band only ever links a station with a satellite**: the receiver never carries a call, and the station keeps its other bands as before.

### Turning off the track

- **A close look of a place up to six tiles off a recon satellite's track is taken by turning the satellite**, on the next daylight pass near it.
- **Each turn uses fuel**: twenty turns in a satellite's life. Its inspect text says how many are left; a place on the track costs none.

### Other factions' satellites

- **Factions of the industrial level or higher launch recon satellites of their own**, once their towns that work satellites have saved
  enough. A letter says when one goes up.
- **Launch control's timeline shows the ones you know of** in red, below your own, with their passes over the chosen place.
- **An alert says while a hostile one is over a home of yours.**
- **By day it pictures your generators, batteries and turrets under the open sky**, and a message says how many it saw and how many were
  hidden. **A raid from that faction within five days goes for those first**, and its letter says so.
- **It pictures a [great hull in an open dry dock](strategic-submarine.md#who-learns-that-you-are-building-her) too**, and its faction then knows what
  you are building. If they are hostile, **their next raid within five days goes for her before anything else**, for up to three hours.
- **It pictures strike silos, and a finished submarine at her berth.** Its faction then
  [knows you have them](missile-boat-and-the-world.md#who-knows-of-her), and does not forget.
- **To hide from a pass**: roof them over, or smoke them; nothing is pictured at night. Launch control's timeline gives each pass's time.
- **The satellite dazzler** (research: Satellite dazzler) blinds a hostile satellite you know of as it passes over its home, so it takes no
  picture. It needs power and the open sky: 150 W waiting, 6 kW during a pass. **It leaves alone a faction that
  [checks your launchers under a treaty](missile-boat-and-the-world.md#a-treaty-that-limits-launchers)**, unless you tell it otherwise.
- **The anti-satellite missile** (research: Anti-satellite missile) **destroys a hostile satellite for good**; its faction must then save up
  for another. Craft missiles at the fabrication bench and build the launcher from the Radio menu, under the open sky; haulers load one
  missile. **Press "Fire at a satellite"** and pick one: it fires at once if the satellite is over this home with time to reach it, or
  waits for its next pass. One too high (above 1,000 km) or never over this home is greyed out. "Hold fire" stands it down. It needs
  power, and only satellites of hostile factions can be picked.
- **With Hard Burn, the same launcher strikes outposts, stations and wrecks in orbit** ("Fire at something in orbit"). It reaches 1,000 km, and
  a long-range radar with space surveillance must see the place. A greyed line says why it cannot be struck.
  - **An enemy's place, or a wreck, is struck at once.** One hit breaks up a wreck, an outpost or a trading post; a station takes two.
  - **Anybody else is warned first**: you are asked, a station with an aviation transceiver calls them, and the missile leaves an hour later.
    **It starts a war with them, and hurts trade in orbit.** "Call it off" costs 10 goodwill.
  - **With Vanilla Gravship Expanded - Chapter 2**, it also strikes the warplatforms and ships that come after your gravship. Order it while they are
    still on their way, and the missile leaves when they come. One seldom ends the attack.
  - Settings (Space page): **Missiles may strike places in orbit**, on; **Everyone hears of a strike on a peaceful place in orbit**, off.
- **Keep people clear of the launcher**: its missile lights in the tube and burns and stuns anyone within the ring drawn when it is
  selected. **The missile silo upgrade** (Upgrades) throws the missile out cold, so it harms no one. The settings **Launch smoke** and
  **Launch backblasts hurt people** are D'thorga Framework's, on its Fire, gas and launches page.
- **The setting "Hostile satellites aim raids"** (Satellites, on by default) turns the aiming off; they then only watch.
- **With "Orbital objects are found only by radar" on**, you learn of one only when a surveillance radar finds it.
- **The setting "Other factions launch recon satellites"** (Satellites, on by default) stops new launches.

### Payloads: heat, radar and listening

**Fit them before launch: once a satellite is in orbit, what it carries is fixed.** Research each one (after recon satellites), then select
a recon satellite **lying in a stockpile on one of your homes** and press **Upgrades**. A constructor brings the parts and fits it. A
satellite may carry all three, and its picture shows the radar first, then the infra-red camera, then the receiver.
**See every one, with pictures, in [the catalogue](signals-upgrades.md).**

| Payload | Research | What it does |
| --- | --- | --- |
| **Infra-red camera** | infra-red imaging | Pictures **by night as well as by day**, half as sharp as the camera. Fires, hearths and camps stand out; people on the move less so; a cold ruin or an old wreck hardly at all. Shows a town's hard times by its cold hearths |
| **Imaging radar** | imaging radar (needs radar) | Pictures **by night as well as by day**. Walls and metal stand out: towns, ruins, wrecks, and **vehicles, ships and boats**, where people on foot barely show. Never shows hard times. Its pictures are twice the camera's size and take half as long again to read |
| **Signals receiver** | signals listening | Takes no pictures. Day and night it **logs each town, camp or party on the move whose radio it hears**, eight tiles either side of its track, on which bands (VHF and up; not HF) and how strongly. A log is small and takes a quarter of an hour to read. A town heard counts as heard of |

- **Each payload takes its own pictures**, so a satellite carrying more **fills its memory faster**: the Sweep button narrows all of them.
- **A Use button for each payload switches it on or off**, the camera's too; they show once a satellite carries more than its camera. One
  switched off takes no pictures or logs and leaves the memory to the others; switched on again, it starts at the next place it passes.
- **A close look you ask for** is taken by the camera by day; in the dark, by the infra-red camera or the radar if one is fitted and switched on.
- **A place keeps a mark for each kind of picture**, each with its own date; the patch on the map takes the colour of the newest.

## Antennas for the sky

**All six are in the radio tab and pack up as other antennas do.** A station uses whichever antenna is best for each call.

<!-- generated: table satellite-antennas -->
<!-- Filled from the files by `python scripts/doc-tables.py --write`: the Needs column. Write the rest by hand; in a filled cell, words after "; " are kept. -->
| Antenna | Needs | Good for |
| --- | --- | --- |
| **Sky antenna** | Local radio; no power | Every low satellite high in the sky. Very cheap |
| **Large sky antenna** | Local radio; no power | Low satellites from soon after they rise: more mail in each pass |
| **Tracking beam** (2 x 2, 30 W) | Software radio | Follows each satellite from horizon to horizon. **Just holds a geostationary one** |
| **Heavy tracking beam** (3 x 3, 60 W) | Communications satellites | A geostationary one with strength to spare, and [bounces](#bouncing-off-objects-in-orbit). **The one to have if it must do both bands** |
| **Satellite dish** (3 x 3, 60 W) | Communications satellites | **The best on 70 cm**: geostationary cleanly, with no amplifier; the most mail in each pass |
| **Bounce array** (3 x 3, 80 W) | Communications satellites | **The best on 2 m, and nothing on 70 cm** |
<!-- end generated -->

- **Along the ground they reach very little.** A whip on a short pole does a little of both.
- **With the light beam, keep the cable short**, or fit an antenna preamplifier and an amplifier.
- **The antenna preamplifier** boosts what arrives before the cable weakens it, so the antenna can stand far from your machines. It takes the place of the desk's own, and gains nothing beside a loud machine. **Fit the dish one.**
- **The preamplifier cooler** (spacer research **superconducting radio**; 80 W): 2 dB more on 70 cm. Hardly worth having on 2 m.
- **They follow the satellite that carries your mail first**, then the highest.
- **To have every antenna alike**, set **How fast a data link runs** to **One speed**. Data gets simpler and slower too.

## On the road

**A traveller with the right antenna calls home by satellite, from far beyond any mast.** Nothing to press: the caravan's line says when home is in reach. **Home must reach the satellite too.**

| What | For | Works | Reaches a geostationary one |
| --- | --- | --- | --- |
| **Satellite manpack** (50 steel, 5 components; software radio) | Anyone on foot; worn or packed | **Only at rest** | **Yes** |
| **Hand-pointed beam** (20 steel; local radio) | A hand-held, VHF or UHF | **Only at rest, with both hands free** | No: low satellites only |
| **A plain UHF hand-held** | Anybody | In the open | **Only the big-dish satellite** |
| **Flat satellite antenna** (15 steel, 2 components; software radio) | Any land vehicle or boat **with a dual-band radio** | On the move. 1 A | **Only the big-dish satellite** |
| **Satellite dome** (40 steel, 4 components; software radio) | Land vehicles and boats of 2,000 kg and up **with a dual-band radio** | On the move. 5 A | **Yes** |

- **The dome and the flat antenna go on the satellite dome mount** in [Fittings and tunes](vehicle-workshop.md).
- **At a camp**, somebody with a manpack in the open reaches home by themselves. **A roof overhead stops it.** Their Radio button says what it waits for.

## Ships passing overhead

**Your own station hails a trade ship, with no comms console.**

1. Have a **powered orbital trade beacon** with your goods and silver round it.
2. **Right-click the station** with a good negotiator: **Hail a ship**, then **Hail** and the ship's name. From a hand-held, use its **Radio calls**.
3. The trade window opens after a few seconds, or longer on a weak line.

**The station needs an antenna on 2 m or 70 cm.** Select it while a ship is there: it says whether the ship is in reach.

**A better antenna hears one before it comes**, and the letter says **what kind of trader it is**. A mast usually does not; a sky antenna gives 1 to 3 hours, a tracking beam 3 to 6, a heavy one 6. **Somebody must be listening.**

- **The first contact with each ship** brings a QSL card and an award.
- **Children can talk to the crew** (needs Biotech), once for each ship, for an hour. The one who asks learns a great deal, **others in the same room half as much**. It needs no beacon.

## Bouncing off objects in orbit

**A station can bounce its signal off something overhead and reach the far side of the world.** So little comes back that you need a lot of signal.

- **You need** the **digital interface**, a band of VHF or up, and strength: the **400 W heavy amplifier** and a short cable, with a **tracking beam** or better. The **bounce array** is built for it. The Yagi does not help.
- **You bounce off** asteroids, stations and wrecks (with **Odyssey**; they stay put), or your own satellites (short passes, and only with very good kit). Both ends must see it at least 5° up.
- **The station's pane says when one is open**, and off what. Right-click it: **Work a bounce**. An hour, then a contact with a far town, a QSL card of its own and an award.
- **While it is open** you can also ask a faction there for a trader, aid or a check-in. Homes of yours that share one count as linked.

## A home in orbit

**Needs Odyssey.** A home on an orbital platform and the ground beneath it talk **straight up through open space**. It must stand at least 5° above the horizon.

- **VHF and UHF work**, and HF only on **20 m and up**.
- **It circles the planet** as a satellite does (a setting, on), so it talks with the ground only while it passes over. Select it on the world map to see its next pass.
- **With Hard Burn it stays still**, over the place it parked, whatever that setting says: Hard Burn's stations and fights lie at fixed places beside it.
- It calls factions on the ground beneath it, and convoys there reach it. Far HF stations are heard only on the ground.

<!-- guide covers: PhobosRadio_Satellite*, PhobosRadio_LaunchSilo, PhobosRadio_RocketTelemetryRadio, PhobosRadio_GeoSatellites -->
<!-- guide covers: PhobosRadio_SatelliteRecon*, PhobosRadio_ReconSatellites at recon-pictures -->
<!-- guide covers: PhobosRadio_TrackingBeam*, PhobosRadio_AdaptiveArrays at antennas-for-the-sky -->
<!-- guide covers: PhobosRadio_SkyAntenna*, PhobosRadio_BounceArray, PhobosRadio_SatelliteDish at antennas-for-the-sky -->
<!-- guide covers: PhobosRadio_SatelliteManpack, PhobosRadio_HandBeam at on-the-road -->
<!-- guide covers: PhobosRadio_SatelliteDazzler, PhobosRadio_SatelliteMissile, PhobosRadio_SatelliteMissileLauncher at other-factions-satellites -->
<!-- guide covers: PhobosRadio_BigDishSatellites, PhobosRadio_LaserLinks at which-satellite-to-launch -->
<!-- guide covers: PhobosRadio_ReconHeat, PhobosRadio_ReconRadar, PhobosRadio_ReconSignals at payloads-heat-radar-and-listening -->

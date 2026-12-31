# Convoys and remote driving

**Vehicles that drive with nobody at the wheel: by radio from a station, behind a leader, on a loop, on a supply run, or linked to a
mechanitor.** Part of D'thorga Framework, with D'thorga Signals and Society for driving by radio. [Back to vehicles on the
road](vehicles-on-the-road.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#vehicles-on-the-road), for vehicles on the road.
- **Each needs a fitting from the vehicle workshop**: the **remote control kit** (radio), the **route kit** (convoys, loops, supply
  runs), or the **mech control link** (Biotech). A vehicle takes a radio kit or a mech link, not both. Each draws a little on the
  battery.
- **Someone must work the station**: turn on **Remote operation** for a colonist in the Work tab. When they leave to eat or sleep, the
  vehicle loses its link.
- **Choose what a vehicle does if its link is lost**: **hold** (the default), **come back** or **carry on**.
- **Give a radio-driven vehicle a driver before it joins a caravan**: it cannot be driven from a station on the world map.
- **The leader of a convoy needs someone at its wheel**, or a station driving it.

## Driven from a station

**With D'thorga Signals and Society, a vehicle with the remote control kit is driven from a radio station with nobody aboard.** Fit the
kit at the vehicle workshop (**Fittings and tunes**), after **remote vehicle control** research. On the five service trucks it puts a
whip antenna on the cab.

1. **Press Drive from a station** and wait for a station to reach it.
2. **Draft it and give it orders as usual.** It holds a control channel at that station; **turn the button off to park it** and free
   the channel.

- **An operator drives two at once**; a third waits for another station's operator.
- **If it will not go, read its inspect text**: no station hears it, nobody at the console, channels full, jamming, a flat battery,
  the kit shot away.
- **Lost link**: it waits ten seconds, then holds, comes back or carries on, and a letter tells you.
- **It keeps to radio cover where it can**, routing round hills, rock and thick walls when the way round is not much longer. It never
  refuses an order. **Vehicles driven from afar keep to radio cover** turns this off.
- **Guns that no seat works** (the L-ATV's, our [remote weapon station](truck-armour.md#on-the-ring-instead-of-a-gun)) **fire only
  while the station has the vehicle's picture**: drafted and in good reach. "A coarse picture" means a weak signal: the guns aim worse,
  down to half as well. **Remote guns fire on their own** (off) lets them fire unwatched.
- **Remote control of vehicles by radio** turns it all off.

## Convoys and loops

**A vehicle with the route kit drives itself without a radio.** Fit it after **leader-follower driving** research.

- **Follow**: press **Follow** and choose a vehicle. It joins the end of that convoy, **at most four behind one leader**.
- **Run a loop**: press **Run a loop**, choose the **pick-up**, then the **drop-off**. It drives back and forth, **waiting an hour at
  each stop** for colonists to load or unload. **Add a waypoint** to make it go a certain way.
- **A tipper tips itself at the drop-off** (on a bunker or stockpile), and **a Talus with the loading grab loads itself at the
  pick-up**, by its **Gather what**. Done, it drives on; otherwise it waits its hour.
- **A tanker pumps itself out at the drop-off** into the pipe under it or a tank beside it set to **Load**, and **fills itself at the
  pick-up** into compartments set to a contents. A tanker trailer still needs colonists.
- **If the leader is lost**, a follower does what you chose for a lost link, and a letter tells you.
- **The fleet board** lists followers under their leader, and can add a follower, leave a convoy or break it up.

### An aircraft's round

**An aircraft with its pilot aboard flies a round between places by itself.**

1. Press **Plan a round**. Where it stands is the first stop; click up to eight places on the world map, with a **landing spot** on each
   place that has a map; right-click when done.
2. **Fly its round.** At each stop it waits (an hour, or **Waits at stops**) to be unloaded, loaded and **refuelled**, then flies on if
   it has the fuel for the next leg.

- **It never stops at an enemy's town.** At an ally's town it **trades** or **gives** its load; with nobody aboard, it trades by radio.
- **A helicopter with a sling set** also slings at each stop: **lift the nearest filled cargo net here**, **leave its load here** (a
  depot on open ground; the empty net is folded aboard), or **collect from the depot here**. A load too heavy for the hook today makes
  it wait and say so.
- **With nobody aboard**: fit the **optionally piloted kit** (after **vehicle autonomy**; it needs the **autopilot** first).

**A worked example of the whole network**: [setting up a supply network](supply-network.md). **Vehicles follow a leader, run loops and
fly rounds by themselves** turns it all off.

## Finding the way in the dark

**A caravan off a road after sunset can lose its way**, everyone's as well as yours: up to 15% slower on open ground (desert, tundra, ice),
half that elsewhere. Its pane says so while it lasts, and its arrival time counts it.

- **Nothing is lost by day, along a road or river, or on ground your caravans crossed in the last year.**
- **A caravan in touch with home by radio, with a telescope's pulsar clock running, never loses its way.**
- **Nor does one whose radio hears a repeater mast's radio beacon** ([fit one](supply-network.md) with a generator left at the mast).
- **Turn it off** with **Travellers can lose their way in the dark** in D'thorga Framework's settings.

## Supply runs

**A truck that takes the route kit can run supplies on its own.** **Plan a supply run** (on the map or the world map) and pick its
stops: **depots**, **open ground**, **friendly towns** or **your colonies**. In **Its stops**, set each to **deliver its load**, **fetch
the depot's goods** or **only wait**, and how long; a town stop **trades by radio**, **gives its load as a gift** or waits. **Start the
run** and it goes round and round.

- **With a driver aboard, the driver drives. With nobody aboard, its route kit does.**
- **With D'thorga Signals and Society, a crewless run needs radio reach**: **all the way** (the default; repeaters stretch it) or only **to set
  off and at stops**. Out of reach it **holds**, **carries on** or **turns back**.
- **At a colony, give a stop a loading list** (**Its stops**, the stop, **Loading list**): your people carry those things to it. It leaves
  once all is loaded, or with part when its wait is up, and says which. **Where it parks here** picks its spot.
- **At a friendly town with nobody aboard, it trades by radio**: your best negotiator in reach takes the call and a letter opens the
  trade window. What you sell comes out of the truck; what you buy goes in, and what does not fit waits in a **depot at the town**
  ([trading by radio](radio-people.md#trading-by-radio)).
- **Driven by hand to one of its own stops, it waits there** as that stop is set (a town stop a game day).
- **With nobody aboard it looks after its battery**: on the world map it runs its engine below a quarter until half full.
- **Any convoy at a friendly town can call it**: select it and press **Call**, with the town's name.

## Sending a truck with nobody aboard

**Select it on the world map and right-click where it should go**, as any caravan. Several can go together.

- **Each needs a working route kit or remote control kit**, fuel, and some battery.
- **With a route kit, one radio call is enough** (with D'thorga Signals and Society), and it drives the whole way. Anyone free makes the
  call, on their hand-held, from a caravan's radio or at a station.
- **With only a remote control kit, somebody drives it by radio until it arrives**: a colonist with **Remote operation**, at **a station
  in reach**, or **riding in a convoy** whose vehicle has the **slow-scan console** and a voice radio with a clean signal to the truck
  ([the slow-scan console](radio-convoys.md#the-slow-scan-console)). The driver cannot do it: bring a second person.
- **If nobody drives it any more**, it stands, then after a game hour does what **If the link is lost** says.
- **If it cannot go, a message and its panel say why**, and it goes as soon as that changes.
- **On a supply run**: right-click one of its stops and the run goes there now; anywhere else, it goes there, stays a day, and takes up
  its run again. Stop the run to keep it there.
- **Without D'thorga Signals and Society**, or with its setting off, a truck with a route kit goes by itself; with it, only in radio
  reach of home.
- **Trucks with nobody aboard in a convoy that has people** still wait for drivers.

## Mechlinked vehicles (Biotech)

**A mechanitor can drive a vehicle with nobody aboard.** Research **mechlinked vehicles** (after basic mechtech) and fit the **mech
control link**.

1. **Press Link to a mechanitor** and choose one.
2. **Draft the vehicle and give it orders**, within the mechanitor's command range.

- **It takes bandwidth by size**: 1 light, 2 medium, 3 heavy or tracked. **Mechanoids come first**: short of bandwidth, the newest
  linked vehicle loses control.
- **Out of range or with the mechanitor down**, it does what you chose for a lost link. If the mechanitor dies, it is freed and stops.

<!-- guide covers: PhobosResearch_MechVehicleLink at mechlinked-vehicles-biotech -->
<!-- guide covers: PhobosResearch_VehicleAutonomy at convoys-and-loops -->
<!-- guide covers: PhobosRadio_RemoteVehicles at driven-from-a-station -->

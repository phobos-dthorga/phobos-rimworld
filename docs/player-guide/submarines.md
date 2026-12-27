# Submarines

Two boats of ours. The **Fathom seabed crawler**, from **D'thorga Vehicles**, is a small submarine, set aside for now: bare, it can
dive, hide and come home; its upgrades let it rest on the bottom, listen, ping, and carry a laboratory. The **strategic submarine**,
from **D'thorga Submarines**, is a great missile boat, still being built out. The diving, spotting, listening and sonar come from
**D'thorga Framework** and work for any mod's diving boat. [Back to the guide](README.md).

![A small yellow crawler submarine on the seabed with its lamps on, fish above](banners/submarines.png)

![The Fathom as built, the F1-S sensor refit with bottoming wheels, listening array and sonar dome, and the F1-L laboratory refit](images/crawler-refits.png)

## The five-minute version

**Steps 1 to 4 are the Fathom's, and wait while she is set aside**: nobody can build her or her upgrade parts for now. Step 3 works
on a boat you already have.

1. Research **submersible hull** on the **D'thorga: Submarines** tab, after **vehicle parts** and Batteries.
2. Build it in shallow water: 4 by 9 cells.
3. Press **Dive** over deep water. **Surface** brings it up.
4. Research each upgrade and make its part at the vehicle parts bench: bottoming wheels, the listening array, the sonar set, the
   laboratories.
5. On the strategic submarine, put strike missiles in her hold, press **Load tubes from the hold**, then **Launch from a tube**.

**What bites**: **the Fathom is not on the build menu for now.** **Stay down** left on kills the crew. **Every sonar ping gives
your boat away** for a minute.

## Read this first (gotchas)

- **Set aside for now**: **the Fathom is not on the build menu**, and its upgrade parts are made at no bench. **The D'thorga:
  Submarines research tab shows only in a colony that has already put research into it.** **A boat already built keeps working**,
  as this page describes.
- **Once she is back on the build menu, research submersible hull** on the **D'thorga: Submarines** tab (after **vehicle parts** and Batteries). Each upgrade has its own
  research and its own part from the vehicle parts bench.
- **Build it in shallow water.** It is 4 by 9 cells. **A Crawler built at the old size, 3 by 8, keeps its old shape**: destroy it
  in dev mode and build a fresh one.
- **Stay down kills the crew if you leave it on.** Past the end of the air, the crew breathes stale air. You can call it off while
  anyone aboard can still work the boat; **after that the order stands and the boat is lost.**
- **The laboratories, the sonar set and the listening array run on the boat's battery.** Each stops, saying why, when the battery is
  flat. If the charging fails, the laboratories go off first, then the sonar, and the listening array last
  ([when the charging fails](vehicle-systems.md#when-the-charging-fails)).
- **Every sonar ping gives your boat away** for a minute.

## Diving and surfacing

![Submarine buttons and upgrades: dive, surface, settle on bottom, stay down, sonar ping, bottoming wheels, air scrubber, listening array, sonar set, wet laboratory, advanced laboratory, sensor refit and laboratory refit](images/submarine-buttons-and-upgrades.png)

- **Press Dive.** It needs deep water under its whole hull, enough crew, sound ballast tanks and pressure hull, and some air and
  charge in reserve. A refusal says which is missing. **Surface** brings it up.
- **Under the water nobody can aim at it until it is spotted.** Only explosions reach it, most guns hold fire, and nobody can get
  out.
- **The reserve** of air and charge runs down while under, faster on the move, and refills on the surface.
- **The boat comes up by itself** if the reserve runs out, the water gets shallow, a vital part is badly damaged, or nobody aboard
  can work it (unless it was ordered to stay down).
- **Diving puts out a fire**, once a burning boat is fully under.
- **A caravan of nothing but submersibles can dive together** over water tiles on the world map, and is then safe from ambushes,
  demands and meetings.

### Being spotted

- **Anyone hostile, near and with a clear line can spot it**: more easily when it moves, less easily in fog, rain or dark.
- **Dive out of sight**: a boat seen going down is followed.
- **A spotted boat shows as a dark shape** and can be shelled. Unspotted, your own boat shows only as a faint mark at its middle.
- **A soft ping sounds at the hull** when watchers spot it, with a message.

### Resting on the bottom

- **Bottoming wheels** (research **seabed running gear**): press **Settle on bottom**. It uses half the air and charge and is far
  harder to find. **It must lift off before it can move.**
- **An air scrubber** (research **air purification**) gives six more hours under, and a crew told to stay down past empty suffers
  more slowly.
- **Under the water, you hear only your own boats.** A hidden enemy boat makes no sound you can hear, so its noise never gives it
  away.

## Listening and sonar

| | Listening array | Sonar set |
| --- | --- | --- |
| Research | Hydrophones | Active sonar, after hydrophones |
| What it finds | Hostile **movement**: in the water across its whole range, on land at half; something standing still not at all | **Everything hostile in the water** within its reach, moving or still, and every boat under the water |
| Range | 40 cells still, 20 on the move | 60 cells; a boat resting on the bottom only from half as far |
| Gives you away? | **Never** | **Yes**: your boat is followed for a minute, and anyone in the water hears the ping from twice its reach |
| Use | Always on; one message when movement is first heard | Press **Sonar ping**: 30 seconds between pings, someone awake aboard |

- **The inspect pane** says how many are moving, how far away and in which direction the nearest is, and **warns when the nearest is
  close enough to spot your boat**.
- **Select the boat** to see its range as a ring, with a line to each contact, fog or not.
- **Another boat under the water that you hear or ping is spotted**, so it can be fired on.
- **Enemy boats dive too**, and ping now and then while they hunt. **Your boats are told the direction of any ping they hear**,
  with or without a set.
- **It hears only as well as the best ears aboard among those awake.** Damage to the hydrophones at the bow, or the transducer
  under it, shortens the range.
- Neither works on the world map.

## Research at sea

- **The wet laboratory** (research **marine science**) adds two scientist's seats. **Put colonists with Intellectual 7 or more in
  them**, awake and on a work shift. They carry on the colony's current research project, if it needs no particular bench: three
  quarters of a simple research bench's speed while still, half that on the move.
- **The advanced laboratory** comes after it and is made from one analyser bench. It takes anything a hi-tech research bench can,
  at a hi-tech bench's speed.
- **The boat's inspect pane says who is at work, or why nobody is.** Research goes on in a caravan on the world map too.
- **Advanced marine science can only be researched at sea.** Choose it in the research tab as usual: the benches at home keep
  working on the colony's own project, and both show as in progress. **With Nice Research Tab, choose it directly** rather than
  queueing it ahead of others, or the queue waits for it.

## Her tubes

The strategic submarine carries **eight tubes**, loaded from her hold. (So does the measuring hull, a plain hull of her size that only
development mode makes, for testing.)

1. **Put strike missiles in her hold**: any warhead, made at the fabrication bench (research from D'thorga Signals and Society).
2. Press **Load tubes from the hold**. **Empty tubes into the hold** takes them back out.
3. Press **Launch from a tube** and pick a town or camp on the world map, as a strike silo does: any faction's, within the
   missile's reach. With more than one kind of missile aboard, it asks which to fire first. It works on a map and from the world
   map while she travels.

- **A faction you are not at war with becomes your enemy when the missile lands.**
- **She launches only on the surface or at launch depth (50 m)**, holding steady: deep, or while changing depth, the button is greyed
  and says why.
- **Every launch is loud**: listeners nearby can hear where she is.
- **She cannot launch under ice too thick for her to break**, with **Boats can be trapped under ice** on. Her tubes say so.
- What the missile does when it lands, and the missile defence, are in [radar and air defence](radar.md#silos-our-own-missile-and-a-missile-defence).

**Standing order** (her button, on a map or at sea) is the sealed order she carries for a silent home. It opens only once her crew
has heard nothing from home by radio for 3 days (home's ELF bell and long-wave traffic, with D'thorga Signals and Society). A letter
tells you when she opens it; when she hears home again it is sealed once more. Choose one:

| Order | What she does |
| --- | --- |
| **Retaliate** | You name a town or camp on the world map as you write it (**load a strike missile first**). She fires everything she can at it, through the same tubes, depth and two keys as by hand, and keeps trying each hour until she can |
| **Hold fire** | She waits at sea for word |
| **The captain's judgement** | Whoever has her helm decides. A kind captain, or one low enough to break, holds fire; one with bloodlust or a psychopath fires on the named place, if you named one; any other captain puts her under an ally |
| **Put herself under an ally** | Once at sea on the world map, she sails to the nearest allied town by the sea and waits there, still yours. With no ally in reach she holds fire |

### Her page in launch control

With D'thorga Signals and Society, press **Launch control** among her buttons and choose **Boat** on the world map. Her tubes are also under
**Pads**, and her caravan has a **Launch** tab.

- **Her lights** say whether she can launch, and why not: her depth, holding steady, people to turn the launch keys, ice above. Others only warn:
  water aboard, how deep her damaged hull still goes, and the space her tubes stand in. **Her position** always says it is not modelled yet.
- **A patrol box** is the stretch of sea she is to launch from. Press **Draw box on the globe** or **Draw box on this map**, then click two
  opposite corners. **Her planned launches then wait until she is inside it.** Drawing it does not send her there: **sail her yourself.**
  Without a box, launches leave from wherever she is at the time.
- **Plan a strike from her** in [Plan a launch](radio-satellites.md#planning-a-strike): choose **Strike**, then her under **From**, then how many
  missiles and decoys. **Decoys leave first.** At the time, two people aboard turn their launch keys (one with **Two keys to launch a strike** off).
- The page also lists **what leaves her next**, in order, and **her sealed standing order** with the day it was written. What the order
  says is only on her own button.
- **After a loud noise**, such as a launch, the page says how long anyone who heard it may still know where she was. It cannot say whether anyone did.

## Building her in stages

**Not on a build menu yet**: she waits for her research. In development mode, a drained dry dock's gate (D'thorga Vehicles) has the
button **DEV: Lay down strategic submarine on the blocks**, which lays her frame right behind the gate.

- **Five stages, one after another**: laying down, her pressure hulls, her outer hull with the sail and tubes, her fixed pieces
  inside, and her machinery. The inspect pane names the stage and the one thing it waits for: its goods, or its builders.
- **Goods first, then work.** Haulers bring each stage's steel, plasteel and components; once all of it is there, **up to twelve
  builders** work on her at once, from Construction 6 for the first stage and 8 after it. A builder called away loses nothing.
- **A hit undoes only some of the stage being worked on**, never a finished stage, and she cannot be destroyed. The lost work is
  built again as stage work, not repaired as a building. Steel does not burn.
- **The dock will not flood while her frame lies in it**: she would sink. Taking her down gives back what was brought for the stage under
  way, and part of what the finished stages used.
- **How long**: ten builders of middling skill take about two quadrums for the whole boat, benches included. The setting **Submarine
  build work** halves or doubles it.
- **Once the fourth stage stands she becomes the strategic submarine**, her own boat, lying in the drained dock where the frame was.
  Name her, go aboard and fit her out there while builders put her machinery in. **The dock will not flood until that is done.** Her **Upgrades** tab has **Larger ballast
  tanks** (40 tonnes more before she is too heavy to dive), **Larger sea-water exchangers** (more cooling, so her generators are held back
  less) and **Rafted machinery** ([below](#how-far-off-she-is-heard)).
- **The name you give your first boat becomes her class's**: name her Audeamus and she and every sister, other factions' included, read
  "Audeamus-class submarine". Until then both read "strategic submarine". Rename her while she is yours and the class follows; once she is
  lost, the class keeps her name. A sister you take from another faction never names the class.
- **Her sister boat** is another hull of her class, with every figure, room, tube and depth of hers. Tell them apart by the names you
  give them. No dock of yours builds her: other factions do (below). In development mode she is **PhobosSubmarines_SisterBoat** in
  **Vehicle systems: spawn a submersible**.

### Her sea trials

**Once afloat she is fitting out, not yet in commission.** Her inspect pane lists what her trials still ask for:

- **A dive to each of her depths**: periscope, launch and deep. The deepest needs deep sea.
- **24 hours below, in all**, with her plant running and air enough for everyone aboard. **A generator that burns fuel runs only with her
  snorkel up**, so spend them at periscope depth.
- **Weight, level, power, cooling and air all good at once** while she is below.

A letter comes when all three are done. She can fight and launch before that.

## Her window

**Press Her window** on her, or on her sister once she is yours, to run her without going aboard. It shows:

- **Each room drawn from end to end**, with a dot for each person aboard. Point at a compartment for its name and who is in it.
- **Her rooms**, each open, closed with everything kept, or not yet opened, with a **Look inside** button for each.
- **How she stands**: her weight, trim, list, power, heat and air as gauges.

## How far off she is heard

**Her generators are the loudest thing aboard.** They burn fuel, so they run only at the surface or with her snorkel up: **she is
easiest to find while she charges.**

- **Going slower does not quieten them**, nor does lying on the bottom or closing their room. Use **Rig for quiet**, or fit **Rafted
  machinery**: listeners then hear them about a tenth as far away.
- **Rig for quiet** holds her to a creep and stops her generators, presses, computers and other loud machines. They start again when you
  lift it. What you had switched off stays off.
- **If her batteries are low, her generators run on**, and a message says so. They stop once she has charged to about half.
- **A machine you switch on again by hand runs on.** So do the few generators with no switch: her window counts them.
- **Her caravan's text at sea** says how far off she can be heard, and whether most of it is her machines. **Her window** sets her machines
  against her own way through the water.
- **Her own noise deafens her listening array** too.

## When she is holed, and lost

**Hulls can flood and be lost below their depth** is on by default. **She can be lost with everyone aboard.**

- **A hit on her pressure hull holes a compartment.** Water comes in faster the deeper she is. Mending closes the hole; her pumps clear the water.
- **Watertight doors** shut a compartment off. Whoever is in it when it fills drowns.
- **Too heavy or too deep, she blows her tanks** and comes up by herself.
- **Far too heavy, she goes down in an hour.** Get everyone into dry compartments and shut the doors, or pump her out.
- **Far below what her damaged hull bears, she breaks up** and nobody lives. A sound hull reaches any bottom whole.
- **Destroyed on the surface, she stays afloat for up to five hours.** Press **Abandon ship** on a map: everyone aboard is put ashore. Shallow water
  or mending saves her.
- **Her wreck lies on the world map.** Press **Muster** on it to see who is alive in which compartment. **Nobody can reach them yet**: they wait.
- **With the setting off** nothing floods, and she is left disabled instead of lost, with her crew safe.

## Other factions' boats

- **Every industrial faction with a town on a coast keeps her sister**, moored at its largest coast town. Tribes and medieval factions
  never do. She never sails or fires yet.
- **Attack that town and she lies in the water near it**, with nobody aboard. A town with no water wide enough for her has her out at sea.
- **Beat everyone armed on the map and claim her** as any vehicle. A message says she is yours. Her faction builds another in about 120 days.
- **She is as good as the yards that built her**: a richer or more advanced faction's boat is a little quieter, a poorer one's a little
  louder. Her inspect pane says whose yards built her, and she keeps it when she is yours.

## The two refits

**Choose one: they exclude each other**, and each gives the hull a different picture. To change your mind, remove one in the
Upgrades tab and fit the other.

| Refit | Research | Gives | Costs |
| --- | --- | --- | --- |
| **F1-S sensor refit** | Faired sensor sail, after active sonar | The listening array hears 20 cells further, the sonar reaches 30 further | It carries 200 less |
| **F1-L laboratory refit** | Laboratory hull section, after advanced marine science; needs the advanced laboratory fitted | A third scientist's seat and faster research | A little slower in the water |

Radar, a manipulator arm and a seabed drill are designed and drawn, and not built yet.

## The X-1 test hull

**Not a finished vehicle, and it cannot be built.** In dev mode, **Vehicle systems: spawn a submersible** places one, crewed, for
trying out diving, in deep or chest-deep water. It wears the Crawler's bare hull and is the Crawler's size, 4 by 9 cells.

## Where to read more

What changed in each version is in [D'thorga Vehicles' changelog](../../mods/PhobosVehicles/CHANGELOG.md).

<!-- guide covers: Phobos_SubmarineTestHull at the-x-1-test-hull -->

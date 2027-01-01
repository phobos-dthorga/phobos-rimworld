# Submarines

How a submarine dives, hides, listens and pings, whichever boat she is. The one to build today is the great missile boat of **D'thorga
Submarines**, with a chapter of her own: [the strategic submarine](strategic-submarine.md). The small **Fathom seabed crawler** of
**D'thorga Vehicles** is set aside for now. The diving, spotting, listening and sonar come from **D'thorga Framework** and work for any
mod's diving boat. [Back to the guide](README.md).

![A small yellow crawler submarine on the seabed with its lamps on, fish above](banners/submarines.png)

![The Fathom as built, the F1-S sensor refit with bottoming wheels, listening array and sonar dome, and the F1-L laboratory refit](images/crawler-refits.png)

## The five-minute version

1. **Get a boat**: [build or buy the strategic submarine](strategic-submarine.md). The Fathom cannot be built for now.
2. Take her over deep water, out of everybody's sight, and press **Dive**. **Surface** brings her up.
3. A boat with several depths has **Depth** and **Speed** buttons: deep and slow is quiet.
4. **Listen first, ping last.** The listening array is always on and gives nothing away.

**What bites**: **Stay down** left on kills the crew. **Every sonar ping gives your boat away** for a minute. **Thick sea ice** can
trap her under it.

## Read this first (gotchas)

- **Set aside for now**: **the Fathom is not on the build menu**, and its upgrade parts are made at no bench. **Her research tab,
  D'thorga: Seabed, shows only in a colony that has already put research into it.** **A boat already built keeps working**,
  as this page describes.
- **A Crawler built at the old size, 3 by 8, keeps its old shape**: destroy it
  in dev mode and build a fresh one.
- **Stay down kills the crew if you leave it on.** Past the end of the air, the crew breathes stale air. You can call it off while
  anyone aboard can still work the boat; **after that the order stands and the boat is lost.**
- **The laboratories, the sonar set and the listening array run on the boat's battery.** Each stops, saying why, when the battery is
  flat. If the charging fails, the laboratories go off first, then the sonar, and the listening array last
  ([when the charging fails](vehicle-systems.md#when-the-charging-fails)).
- **Every sonar ping gives your boat away** for a minute.
- **Under thick sea ice she cannot come up**, raise a mast or launch, unless her hull can break it.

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

### Depths and speed

A boat with a ladder of depths, as the strategic submarine, has two more buttons:

| Depth | What she can do there |
| --- | --- |
| **On the surface** | Everything; everybody can see her |
| **Periscope depth**, 18 m | Masts up: she breathes, charges and uses her radio |
| **Launch depth**, 50 m | Launch from her tubes |
| **Deep**, 200 m | Hide. She can neither send nor launch |

- **Depth** is greyed with its reason where she cannot go: the sea is too shallow, or her hull is damaged. A damaged hull rises by itself to
  a depth it can bear.
- **Speed** is a slider from creep to her best. **It shows how far off she would be heard at each speed**, on a map and on the world map.
- **Loud moments carry far**: blowing her tanks, breaking ice, launching and pinging are heard much further off for an hour. Move away after one.

### At sea on the world map

- **Boats hear one another at sea.** Your crew is told when their array hears a vessel, and in which direction, but not how far off.
- **Two bearings from different places fix a vessel**, if they cross at a fair angle within six hours. Move, listen again, and you know where she is.
- **Others hear you the same way, and nobody tells your crew.** Her caravan's text says how far off she could be heard now.
- **Sea ice**: her caravan's text shows the ice overhead. It grows through the winter and thaws again. On the surface she stops at the edge of ice
  too thick for her. **Boats can be trapped under ice** (D'thorga Vehicle Systems' settings, Dangers; on) turns this off.

### Being spotted

- **Anyone hostile, near and with a clear line can spot it**: more easily when it moves, less easily in fog, rain or dark. There is no luck
  in it: each look adds to how exposed it is, and looks that find nothing let that fade.
- **Dive out of sight**: a boat seen going down is followed.
- **A spotted boat shows as a dark shape** and can be shelled. Unspotted, your own boat shows only as a faint mark at its middle.
- **Your crew is told only when a crew could know**: somebody watched it go down, it is hit, or a ping finds it. Watchers who slowly make it
  out, and boats that only listen, tell you nothing.

### Resting on the bottom

- **Bottoming wheels** (research **seabed running gear**): press **Settle on bottom**. It uses half the air and charge and is far
  harder to find. **It must lift off before it can move.**
- **An air scrubber** (research **air purification**) gives six more hours under, and a crew told to stay down past empty suffers
  more slowly.
- **Under the water, you hear only your own boats.** A hidden enemy boat makes no sound you can hear, so its noise never gives it
  away.
- **The strategic submarine has sounds of her own**: her tanks as she goes down, a low hum while she is rigged for quiet, a hatch
  before a launch, and her plant and sonar when you look inside. All are soft, and each has something to see.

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
- **Enemy boats dive too**, and ping once they have held something hostile within reach for about half a minute. **Your boats are told the direction of any ping they hear**,
  with or without a set.
- **It hears only as well as the best ears aboard among those awake.** Damage to the hydrophones at the bow, or the transducer
  under it, shortens the range.
- **On the world map** the listening array gives directions ([above](#at-sea-on-the-world-map)); a ping works only on a map.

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

## The Fathom, while she is set aside

Nobody can build her or her upgrade parts for now. A boat you already have works as this page says. Once she is back:

1. Research **submersible hull** on the **D'thorga: Seabed** tab, after **vehicle parts** and Batteries.
2. Build her in shallow water: 4 by 9 cells.
3. Research each upgrade and make its part at the vehicle parts bench: bottoming wheels, the listening array, the sonar set, the
   laboratories.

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
<!-- guide covers: Phobos_SeabedCrawler at read-this-first-gotchas -->
<!-- guide covers: PhobosVehicles_BottomingWheelSet, PhobosVehicles_ScrubberRack, PhobosResearch_AirPurification, PhobosResearch_SeabedRunningGear at resting-on-the-bottom -->
<!-- guide covers: PhobosVehicles_HydrophoneArray, PhobosVehicles_SonarTransducer, PhobosResearch_ActiveSonar, PhobosResearch_Hydrophones at listening-and-sonar -->
<!-- guide covers: PhobosVehicles_LaboratoryFittings, PhobosVehicles_AnalyserBench, PhobosResearch_MarineScience, PhobosResearch_AdvancedMarineScience at research-at-sea -->
<!-- guide covers: PhobosVehicles_SensorSail, PhobosVehicles_LaboratoryHullSection, PhobosResearch_LaboratoryRefit, PhobosResearch_SensorRefit at the-two-refits -->
<!-- guide covers: PhobosResearch_SubmersibleHull -->

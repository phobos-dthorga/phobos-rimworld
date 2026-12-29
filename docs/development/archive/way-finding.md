# Way-finding: convoys and aircraft that know where they are (15 Dec 2026)

**Status (15 Dec 2026):** slices 1 and 2 built. Slice 1 (WF1 to WF6, WF12), in Framework 0.715.0 and Signals and Society 0.493.0
([as built](#as-built-slice-1)): the loss, roads and rivers, known ground, and the pulsar clock folded in. Slice 2 (the beacon, WF8 to WF10),
in Signals and Society 0.495.0 ([as built](#as-built-slice-2-the-beacon)). Slice 3 (aircraft, WF7, WF11) is next, with the owner's go. Asked for by the owner's card `rc-beacon` ("Build way-finding first", [rtg-carried.md](rtg-carried.md), RC12). The
owner answered all six cards the same day ([their answers](#the-owners-answers)).

Labels: [O] the owner's choice, [A] an agent default for the owner to revise, [S] from a source named beside it, [C] read in our code.

## Read this first

- **Nothing here is a roll of the dice.** A convoy loses time only when the game's own data says it cannot see its way and has nothing
  to steer by: the sun at that tile and hour, the roads and rivers on the map, the tiles the colony has crossed. The same trip on the
  same night loses the same time.
- **Off a map the game holds no weather** [C: `When_PoorVisibility`, `BackboneWeather`], only climate. So **darkness is the only poor
  visibility on the world map**, as our aircraft already accept. Fog and snowstorms far from home are left out rather than invented
  (the shared rule: honest data, not dice).
- **Vanilla caravans already stop from 22:00 to 06:00** when anyone aboard needs sleep [C: `Caravan.NightResting`]. So the loss
  touches mostly the dark hours before 22:00 and after sunset in winter, convoys that drive through the night (our setting, off by
  default [C: `NightDriving`]), and the long polar night. It is a small, local loss, never a wall.
- **Two of our models already do part of this, and fold into it** rather than staying beside it:
  - **Aircraft** with only basic navigation fly at ×0.85 and burn ×1.15 fuel in poor visibility [C: `Systems_Avionics.xml`, "the
    track still wanders"].
  - **The pulsar clock** makes a caravan in radio touch with home go 6% faster [C: `PulsarClock`, `clockCaravanShare`], "so they go
    straighter". That is way-finding seen from the other side: once a lost convoy can lose time, the clock becomes one of the things
    that take the loss away, and stops being a bonus in daylight on a road, where nobody was lost.

## The real thing

- **Desert convoys crossed open ground by dead reckoning.** The Long Range Desert Group steered by Bagnold's sun compass, distance
  from the vehicle's odometer and time, from a known start ([National Army Museum: the sun compass](https://nam.ac.uk/explore/sun-compass);
  [Wikipedia: Long Range Desert Group](https://en.wikipedia.com/wiki/Long_Range_Desert_Group)). With no sun and no stars there was
  only the magnetic compass and time; the error grew with every mile until a fix. **No source read gives a figure** for that error, so
  the loss below is authored.
- **A road or a river is its own way**: nobody gets lost following one at night; they go slower to see it, which the drivetrain and
  headlights already model on a map.
- **Beacons were built where nothing else marked the way.** The Soviet Union powered about a thousand uncrewed lighthouses and radio
  beacons along its Arctic coast with RTGs, most of them Beta-M units ([Wikipedia: Beta-M](https://en.wikipedia.org/wiki/Beta-M);
  counts differ between sources [unverified]). Aircraft homed on non-directional beacons with a radio direction finder for decades
  before satellite navigation.

## The four questions

- **What it lets the player do**: put a beacon at a relay mast so convoys and aircraft keep their way in the dark across open ground;
  plan night drives by roads, rivers and ground already crossed; make the pulsar clock, a navigation set and a radio home worth more
  where the way is hard.
- **What it stops them doing**: driving a convoy at full pace across trackless ground in the dark with nothing to steer by.
- **How it changes the way they do things**: routes by road or along a river at night, by ground the colony knows, or within a
  beacon's reach; masts placed to mark a route, not only to pass calls.
- **What outside notices**: the convoy's logbook (once a night); the arrival estimate, which counts the loss honestly; the caravan's pane,
  which says what holds it back. **Other factions' caravans lose their way too** [O: card `wf-who`, "Everyone's"], so they arrive a little
  later at night; their own known ground is not kept, so only roads, rivers and daylight help them [A].

## The rows

### The rule

| Row | What | Detail |
| --- | --- | --- |
| WF1 | **One rule: how sure of its way a traveller is** (game-free, tested) | From 0 (lost) to 1 (sure). The loss of pace is `MaxLoss × dark × (1 − sure) × ground`. `MaxLoss` is **15%** [A], the aircraft's figure, so one number holds for both |
| WF2 | **Dark, from the sun** | The sun's glow at that tile and hour, as the game works it out for any tile (`GenCelestial.CelestialSunGlow(PlanetTile, ticksAbs)`) [C]: 0 in daylight, 1 in full dark, between at dusk. It covers the polar night by itself |
| WF3 | **Ground: how much the land shows the way** [A] | Featureless ground counts in full (desert, extreme desert, tundra, ice sheet, sea ice); everything else at half, as hills and trees give landmarks even at night. Card `wf-ground` |

### What makes a traveller sure (each sets `sure` to 1 for that step; the best one counts)

| Row | Source | Detail |
| --- | --- | --- |
| WF4 | **A road or a river along the step** | The step from tile to tile follows one [C: the world's road and river links] |
| WF5 | **Ground the colony has crossed** | A tile any caravan or vehicle of the player's has entered before. Kept as one bit per tile, saved [A]. Card `wf-known-way` |
| WF6 | **The pulsar clock with a radio home** | As now [C: `PulsarClock.Guides`]; its 6% bonus becomes this. Card `wf-clock` |
| WF7 | **A navigation set aboard** (aircraft) | Full navigation working (0.6 or more) [C: the avionics' `navigationFull`]. The aircraft's own effects then read this rule rather than their own condition, with the autopilot halving the loss as now |
| WF8 | **A beacon in reach** (RC12) | Below |

### The beacon (RC12 of rtg-carried.md)

| Row | What | Detail |
| --- | --- | --- |
| WF9 | **A radio beacon for a relay mast**, fitted by a caravan, run by a generator left there | As the weather station [C: `MastGenerators`]: a kit, and a few watts from the mast's generators. Kit and watts [A]: 20 steel, 2 components; 25 W, about a small non-directional beacon's power [unverified] |
| WF10 | **Its reach** | A traveller within reach is sure. Reach is by our radio physics from the mast to a radio aboard (any radio a colonist carries, or the vehicle's or aircraft's own), cached each hour per traveller as the pulsar clock is [C: `TickCache`]. Without a radio aboard a beacon gives nothing. Card `wf-beacon-reach` |
| WF11 | **Aircraft with basic navigation home on it** | Basic navigation is "compass and radio aids" [C: avionics]: within a beacon's reach it counts as full. Night landings are left as they are: our rough landings read the crew's instruments, not the way |

### Who and what

| Row | What | Detail |
| --- | --- | --- |
| WF12 | **Where it is applied** | In the cost of each step (vanilla's and Vehicle Framework's step cost, with the hour of that step), not in the caravan's overall pace, so the arrival estimate and our night-drive estimate [C: `NightDrivingArrival.Straight`] count it tile by tile with no extra code. The pace explanation names the loss once |

## Risk and its setting

**Graded low** [A]: the player loses hours, never things or people, sees it in the arrival time before setting off, and can avoid it by
road, river, known ground, a beacon or daylight. By the shared rule a low risk still has its own setting, **on by default**: **"Travellers
can lose their way in the dark"**. Card `wf-go` asks for the grade and the default with the go.

## Cost

Asked first, as the radio rules want performance first.

- **Each step**: the sun's glow (one call), a road and river look-up, one bit of known ground, and the cached answer for the clock and
  beacons. No list is walked per step [A].
- **Each hour, per moving traveller of the player's**: whether a beacon is in reach, by the radio physics, cached as the pulsar clock
  is.
- **Known ground**: one bit per world tile, about 37 KB for a world of 300,000 tiles, set once a tile is entered.
- Measured once built, by `scripts/perf.py`, with the owner's go for a recording.

## Slices, in the order the owner chose

1. **The rule, convoys and known ground** (WF1 to WF6, WF12): the loss and what takes it away, with the pulsar clock folded in.
2. **The beacon** (WF8 to WF10): the mast fitting, for convoys.
3. **Aircraft** (WF7, WF11): the avionics read the rule, and basic navigation homes on a beacon.

What a next game would need: the rule is game-free (`WayRule` in the Framework's rules); a game supplies its own dark, ground and
sources.

## As built: slice 1

Framework 0.715.0 and Signals and Society 0.493.0, 15 Dec 2026. What the built code does, and where it differs from the rows above.

- **The rule** [C: `WayRule`, with its tests]: the loss of a step is `maxLoss × (1 − sun glow) × ground` when nothing makes the traveller
  sure; the step then takes `1 / (1 − loss)` as long. **15% at most** [A], the whole on open ground (desert, extreme desert, tundra, ice sheet,
  sea ice [A]) and half elsewhere [O: card `wf-ground`]. Figures in the rules Def `PhobosFramework_WayFinding`, so another mod may patch them.
- **Where it is put** [C: `WayFinding`, `WayFindingCaravanStep`, `WayFindingConvoyStep`]: on the cost of each step, in vanilla's
  `Caravan_PathFollower.CostToMove(Caravan, …)` and in Vehicle Framework's two step costs (by vehicles and by vehicle kinds, which every
  other overload ends in). So the game's arrival estimates, Vehicle Framework's planner and our night-drive estimate all count it, tile by
  tile, at the hour each step would start. **Limit**: vanilla's route planner with no caravan yet uses a cost of its own and shows no loss.
  A step Vehicle Framework works out by vehicle kinds (planning, forming) has no convoy yet, so it counts the player's known ground [A].
- **What makes a step sure**: daylight (sun glow 1); a road or river linking the two tiles; for the player's caravans, **ground crossed within
  a game year** [O: card `wf-known-way`, "fading after a year unvisited"] (`KnownGround`: two bytes a surface tile, about 600 KB for a large
  world, saved; set every 250 ticks where a caravan of the colony's stands and where its homes are); and any **sure source** a mod adds
  (`WayFinding.AddSureSource`, asked once a game hour per caravan).
- **The pulsar clock is folded in** [O: card `wf-clock`]: its flat 6% faster pace is gone; a caravan it guides (a colonist in it reaching
  home by radio, with a telescope's clock running) is sure of its way instead (`PulsarClockWay`). So it helps only where a caravan would be
  lost, and no longer speeds a caravan along a road by day.
- **What notices** (the fourth question): the caravan's pane, "Finding its way in the dark: 15% slower", while the step it is on loses pace;
  a convoy's logbook, "Felt our way in the dark", once a night when its pane is looked at [A]; the arrival time.
- **A setting, Travellers can lose their way in the dark**, on [O: card `wf-go`], in D'thorga Framework's settings, Territory section [A].
  Off, nobody loses their way and known ground is not marked.
- **Cost** [not measured]: each step, one sun-glow sum and a look along two tiles' roads and rivers; in full day nothing more. Every 250
  ticks, one write per player caravan and home. Measured once the owner records, by `scripts/perf.py`.
- **Seen in play**: `world.lost-way`; `radio.pulsar-clock` (caravan) when the clock makes a caravan sure.

## As built: slice 2, the beacon

Signals and Society 0.495.0, 15 Dec 2026. Written by the relay-to-repeater session and finished by the rtg-carried session.

- **The fitting** [C: `MastBeacons`, beside the weather station's `MastGenerators`]: **Fit a radio beacon** on a caravan at a repeater mast
  of the colony's, taking **20 steel and 2 components** [A] from what it carries; not offered at a radar site, whose generators run the
  radar. Saved on the mast (`PhobosRadio_RelayBeacon`); it counts as one more fitting at a service.
- **Its power**: **25 W** [A] from the mast's generators. It runs only while they give enough for every extra fitted (the weather station's
  5 W first, so a small generator keeps the weather station and lets the beacon fall silent). Its watts come out of what the amplifiers get,
  as the weather station's do. The mast's pane says "A radio beacon sends its call sign" or "stands silent", with the watts.
- **Its reach** [O: card `wf-beacon-reach`, "By our radio physics, to a radio aboard"]: the link budget from the mast's own radio and
  antenna to each radio aboard (`RadioDuties.CaravanEnds`: what colonists carry, and a vehicle's own set through the vehicles tie-in), one
  way, at the beacon's power instead of the radio's (`10·log10(25 W / the radio's power)` added to the margin), with ground, distance, noise
  and jamming at the radio counted. Heard when the margin is above "no contact". Masts are looked at only within **60 tiles** [A], before
  any budget is worked out. **Simplification** [A]: measured as the mast's speech at the beacon's power; a real beacon's narrow tone would
  carry a little further.
- **What it gives**: a sure source (`MastBeaconWay`) for the colony's caravans, foot and vehicle alike, asked once a game hour per caravan
  and only while the step would be lost. Other factions' caravans are left out [A]: their radios are not followed hour by hour.
- **Cost** [not measured]: once a game hour, one walk over the world's objects for the running beacons; then once a game hour per lost
  caravan of the colony's, one link per beacon within 60 tiles per radio aboard, stopping at the first heard. Nothing each tick.
- **Seen in play**: `radio.mast-beacon`, case `fitted` when one is fitted and `caravan` when it makes a caravan sure.
- **No new setting**: it answers to **Travellers can lose their way in the dark**, as the rest of way-finding does.

## The owner's answers

All six on 15 Dec 2026, by card. **The first option in each list was the agent's lean.**

| Card | Question | Options | Answer [O] |
| --- | --- | --- |
| `wf-go` | Build way-finding, in what order, and with the setting on? | Three slices in order, setting on · All at once, setting on · Slices, setting off · Not yet | **Three slices in order, setting on** |
| `wf-known-way` | Does ground the colony has crossed stay known? | Yes, for good · Yes, fading after a year unvisited · No: roads, rivers and aids only | **Yes, fading after a year unvisited** |
| `wf-ground` | Does the land itself matter? | Open ground in full, the rest at half · All ground alike · Open ground only | **Open ground in full, the rest at half** |
| `wf-clock` | The pulsar clock's 6% bonus becomes "sure of its way": it then helps only where a convoy would be lost. Is that right? | Yes, fold it in · Keep the bonus as well | **Yes, fold it in** |
| `wf-who` | Do other factions' caravans lose their way too? | Ours only · Everyone's, so traders and raiders arrive later at night | **Everyone's** |
| `wf-beacon-reach` | How far does a beacon reach? | By our radio physics, to a radio aboard · A fixed number of tiles | **By our radio physics, to a radio aboard**: for slice 2 |

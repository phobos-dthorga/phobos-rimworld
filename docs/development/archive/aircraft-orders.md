# Aircraft orders: missions, the take-off line, coming home dry, turning on the spot, stands (9 Dec 2026)

**Status (24 Dec 2026):** `ao-s1` is built (Framework 0.891.0): turning on the spot, coming home, coming home dry and aircraft stands, AO3 to AO5
([what was built and what differs](#what-ao-s1-built)). `ao-s2` is built (Framework 0.892.0): Fly a
mission, here and across the world, AO1 and AO6 ([its section](#what-ao-s2-built)). `ao-s3` is built (Framework 0.893.0): Taxi
to the start, AO2 ([its section](#what-ao-s3-built)). The owner's three mission answers are built (Framework 0.897.0:
[what they changed](#the-mission-answers)). No question is open. Since Framework 0.922.0 a mission over another place shows its reach, asks how long to keep fuel for
and circles a point you pick ([attack runs and sorties](aircraft-attack-runs.md#what-ar-s3-built-and-how-it-differs-from-the-design)).

## The owner's choices (9 Dec 2026, by card in the Companion)

- **Coming onto a stand** [O]: VTOLs and helicopters set down on it; fixed-wing aircraft land on the strip and taxi over.
- **Come home dry** [O]: on by default for each armed aircraft.
- **Turn on the spot** [O]: aircraft only.
- **Fly a mission** [O]: **both at once**, this map and the world in one slice (not the agent's lean of this map first).

**24 Dec 2026, four cards about `ao-s1`:**

- **A stand costs** [O]: work only, as built (offered: a little dye or steel; work only with no research).
- **A quarter turn on the spot** [O]: one second, and half a second more for each cell of length, as built (offered: twice as fast, twice as slow).
- **Out of ammunition over somebody else's place** [O]: it comes home at once, as built (offered: circle and ask; only over your own places).
- **The stand's paint** [O]: a picture made on the owner's PC (offered: the script's paint, a paid picture). It is in the graphics card's queue for the night
  of 24 Dec 2026 (`n45-stand-marking`), and the script's paint stays until the owner picks one. The outline stays the script's, since it is a plain line
  drawn to each aircraft's size.

**24 Dec 2026, three cards about missions** (built in Framework 0.897.0):

- **A mission over a town that is not your enemy** [O]: **allowed after a warning** that it makes them your enemy (not the agent's lean, which was to refuse it; also
  offered: only while its map is open).
- **Fuel kept for the way home** [O]: as built, 15% more, two tiles and a minute of flying (offered: more in hand; less).
- **An aircraft that must roll** [O]: **one press does both**: it taxis, takes off and goes, and stopping it ends the mission (offered: two presses; ask when it is not
  lined up).

The owner, 9 Dec 2026: the Osprey and our related code "need the ability to do the following: Sortie, Line up, Return when munitions
are spent, Turn 90 degrees, Parking spot (maybe?)", studying the third-party VTOL mods' code, with "original wording when it comes to
our own implementation of these so it doesn't look like we are doing a 1-on-1 copy", our own graphics (the owner's GPU, next overnight
run), and "genericize these where you can and put them into Framework". **[O]**

**How to read the marks.** **[O]** the owner's word or card. **[code: file]** read in code on 9 Dec 2026. **[A]** an agent's default,
for the owner to revise.

## Read this first

- **Our names are our own** [A]: **Fly a mission** (their "Sortie"), **Taxi to the start** (their "Line up"), **Come home dry** (their
  "return to base when bombs are gone"), **Turn on the spot** (their quarter-turn) and **Aircraft stand** (their parking spot; "stand"
  is the word real airfields use). No label, key, class name or texture of theirs is reused.
- **Everything goes into D'thorga Framework, on our own flight** (`CompPhobosFlight`) [A]: so it works on the Osprey and on every
  aircraft that flies on our flight code (Vanilla Vehicles Expanded's Mosquito, Cherokee and Louie behind their setting), and on any
  faction's aircraft. Nothing is Osprey-only except its Defs.
- **We do not touch Potemkin's jets** (Harrier, Close Air Support, Prowler): they already have all five of their own. Our AircraftRearm
  patches (`SortieOverHome`, `SortieFuel`) stay as they are.
- **What we studied** [code: `.local/decompiled/AV8BHarrier-1.7-2026-11-26`, Potemkin's Harrier]: the behaviour lives in its
  `VtolVehiclePawn` and `VtolFlightController`, not in `VtolVehicleTurret` (that class only aims guns). Summarised in our words under
  each row; none of its code is copied, and the decompile stays in `.local/`.
- **Most of the pieces already exist under other names** [code]: `Land(cell, Rot4)`, `Circle`, `Depart`, `FlightJourneys.Enter`,
  `ReturnFlight.Home`, `BingoRule`, the footprint checks `FlightRules.SpotRefusal` and `StripRefusal`, and the depot bays' assignment.
  The new work is mostly orders and gizmos that join them up.

## The rows

### AO1. Fly a mission

**How the Harrier does it:** the order picks a map on the world, flies there through Vehicle Framework's launcher, comes in at the
edge, and circles or makes attack runs until told to go home, or until fuel or bombs run out. It checks fuel for the trip out, the
trip back, an hour over the target and a tenth of the tank in reserve.

**Ours [A]:** one order, "Fly a mission", with a target that is either a place on this map or a tile on the world.
- **On this map**: take off, fly to the cell, circle it (`Circle`, the orbit size the player set) with the gunners free to fire, and
  come home to the aircraft's stand (AO5), or to where it took off, when called back, at bingo (`BingoRule`) or dry (AO3).
- **On the world**: `Depart` with a new "mission" arrival intent through `FlightJourneys.Enter`: arrive circling, not landing (as our
  `HoldStation` does), and come home by `ReturnFlight.Home` on the same three triggers. The fuel check reuses `BingoRule`'s margins,
  never a second copy.
- One "Come home" button ends either kind.

### AO2. Taxi to the start

**How the Harrier does it:** a button, greyed out while no take-off point is found, taxis the jet to the end of a marked runway. It
turns first if the runway is well off the nose, then snaps the jet square to the runway's heading.

**Ours [A]:** for any aircraft of ours that needs a rolling take-off (`TakeoffRoll`, which today needs the nose already on the strip).
The button finds the nearest strip that fits (`StripRefusal`, `StripCells`) and the start of it, drives there, and ends facing down it
(a turn on the spot, AO4, if it arrives the wrong way). Greyed out, with the reason, when no strip fits. The Osprey only needs it when
it is too heavy to lift straight up, so the button shows for it too.

### AO3. Come home dry

**How the Harrier does it:** while flying, every half second, it looks at its main weapons. Once they have had ammunition and now
none has any, it heads home, or lands at once if it is already over home. A per-jet toggle, on by default.

**Ours [A]:** a toggle on each armed aircraft, "Come home dry". On the flight comp's rare tick, read the turrets that count as
weapons: every turret with ammunition except those a Def marks as not counting (smoke, flares). The list is data, a small extension
on the turret Def, never names in C#. Once any of them held rounds and now none does, call the same "Come home" as AO1. A letter
says why it came back. The same watch serves crewless rounds (`CompPhobosRound`), so the autonomous aircraft record's missions use it too.

### AO4. Turn on the spot

**How the Harrier does it:** a button on the ground. Left-click turns clockwise and right-click turns anticlockwise. It checks the
new footprint is clear, lifts the jet off the ground grid, sets the new facing and puts it back.

**Ours [A]:** "Turn on the spot", left for clockwise and right for anticlockwise (keyboard: the button's hotkey, then Shift for the
other way, for the owner's keyboard-first play). Refused with its reason when the turned footprint is blocked or off the map
(`FlightRules.SpotRefusal` with the new `Rot4`). Only on the ground, with engines able to taxi. A tiltrotor or helicopter could turn
in the air, but the turn takes time either way: a quarter turn costs ticks by the aircraft's size [A], not an instant snap.

### AO5. Aircraft stand

**How the Harrier does it:** a parking-spot building, with one jet assigned to each. A button assigns or clears it and shows the
footprint. After landing at home the jet taxis to its spot, faces the spot's way and shuts down.

**Ours [A]:** an **Aircraft stand**, a floor marking with a facing, built from the Architect's D'thorga tab. Its size follows the
aircraft assigned to it: the stand draws that aircraft's footprint. One aircraft per stand, assigned from either side (the stand's
button or the aircraft's), on the depot bays' pattern (`CompPhobosDepotBay.SetAssigned`, `ParkingCell`), moved into one shared
"assigned place" helper so the bays and stands share it. Coming home, a VTOL or helicopter sets down on its stand directly; a
fixed-wing aircraft lands on the strip and taxis there [O]. Every "come home" (AO1, AO3, bingo, crewless rounds)
aims for the stand first.

### AO6. Other factions

The design rule for vehicles [O, 11 Nov 2026]: a raider's aircraft on our flight comes home dry too, which for a raider means it
leaves the map when its guns are empty; an aircraft standing at a base we attack sits on its stand if that base has one; a captured
aircraft keeps its stand empty until assigned. Costs one look per aircraft on the rare tick.

## The four questions

- **What it lets the player do:** send an aircraft to work over a place and have it come back by itself; park a fleet neatly; square
  an aircraft up for take-off or a tight hangar.
- **What it stops them doing:** nothing new is taken away. Turning is refused where the footprint is blocked.
- **How it changes the way they play:** air support becomes a standing order rather than hand-flying each pass; airfields get a layout.
- **What outside the aircraft notices:** a letter when an aircraft comes home dry or at bingo; raiders leave when dry; the stand is a
  building others see on the map. The radio's sky traffic already hears aircraft coming and going.

## Risk

- **Fly a mission** puts the aircraft and its crew over danger, but only on the player's order: no setting of its own.
- **Come home dry** lowers risk; on by default [O].
- **Turn on the spot** and **stands**: no risk.

## Pictures (our own, for the owner's GPU, next overnight run)

Four button icons (Fly a mission, Taxi to the start, Come home dry, Turn on the spot left and right as one picture mirrored) and the
stand's floor marking (a painted outline and a facing arrow, tinted, so one texture fits every size). The art rules in
`assets/AGENTS.md` apply.

**The four icons are picked and shipped** (the owner's picks of night 35, 16 Dec 2026, Framework 0.734.1), waiting for their orders:
`Phobos/VehicleSystems/Flight/FlyMission` (try 3511), `Flight/Taxi` (3515), `Flight/ComeHomeDry` (3518) and `Flight/TurnOnSpot` (3524),
in D'thorga Framework's Vehicle Framework part. The stand's floor marking is still to be asked.

## Order of building [A]

1. AO4 Turn on the spot (smallest, and AO2 and AO5 need it).
2. AO3 Come home dry, with the "Come home" order it shares with AO1.
3. AO5 Aircraft stand, with the shared assigned-place helper.
4. AO1 Fly a mission, this map and the world together [O].
5. AO2 Taxi to the start.
6. AO6 checked across all of them.

## What ao-s1 built

Framework 0.891.0, 24 Dec 2026. Code: `Flight/CompPhobosFlight.Home.cs`, `AircraftStands.cs`, `AircraftOrderGizmos.cs`, `AircraftWeapons.cs`,
`Systems/AssignedPlaces.cs`, and the game-free `Rules/AircraftOrderRules.cs` and the core's `Rules/ClearGroundRule.cs`. All figures are [A].

- **One way home for every reason.** In order: the stand on this map; the stand at another colony; where it last took off from; the nearest colony.
  Holding, scouting, escorts, airdrops and a round's first stop go through the same landing, so they reach the stand too.
- **"Where it took off from" is a home of the player's when it has left one.** A landing in the field does not become its home.
- **One that can hover** sets down on the spot, or the nearest clear ground within 25 cells. **One that cannot** takes the strip it left by, or, with a
  stand, the clear strip that ends nearest it, then taxis. A blocked way down is planned again four times; then it holds and says so.
- **A stand is paint** (one cell, no edifice, no materials), so everything rolls, walks and lands over it, and it may lie under a roof for one that taxis in. A roofed
  stand is therefore no spot to set down on: one that can hover lands beside it and taxis in.
- **Dry** is looked at every 250 ticks. Rounds in the hold that a gun takes count as not dry, since its crew loads them. An attack run or a drop is finished
  first. One sent up empty never runs dry.
- **A turn on the spot** takes 60 ticks and 30 for each cell of its longest side, and waits at its end while anyone stands on its new cells.
- **Differs from the design:** the switch reads "Come home when out of ammunition", as "dry" says nothing to most players. The button is one with a right-click, not a
  left and a right one. The stand sits on the motor pool's menu, beside the depot bay.

## What ao-s2 built

Framework 0.892.0, 24 Dec 2026. Code: `Flight/Missions.cs`, `Flight/CompPhobosFlight.Mission.cs` and the game-free `Rules/MissionRule.cs`. All figures are [A].

- **One button, two choices**: over this map, or over another place. On the world map the same button and Come home are on the flight itself.
- **A mission is a standing order.** Another circle, a flight to a point or an attack run does not end it; landing, coming home or leaving for elsewhere does.
- **Another place** is reached through Vehicle Framework's own attack arrival, so a town's anger, the letter and the map it opens are the game's. It then circles
  the middle. A place whose map is closed is asked about each time, as the card `ar-map-opens` says.
- **Refused**, each with its reason: an empty tile (Hold station does that), a town that is not an enemy (allowed after a warning since 0.897.0), a place on another layer, one that is on its guard, too little fuel.
- **Fuel for home** is `BingoRule.Hold` for the world's share, the cells to the edge or the landing, and 60 seconds of flight. It is looked at once a second.
  An attack run is ended by it, since one flown again and again would burn the way home.
- **For the sortie's slice** (`ar-s3`): time over the target (AR30) goes into `MissionRule.LeastOverTargetSeconds`' place, and the reach rings (AR29) read `MissionFuelRefusal`'s sum.

**Other factions (AO6), checked across the orders:**

| Order | A raid on us | At a base we attack | Captured |
| --- | --- | --- | --- |
| Come home dry | A raiders' aircraft carries people: it goes as soon as they are out, guns empty or not. None of ours stays to fight, so there is nothing to call off | Stands on the ground | Works, on at first |
| Stands | None of theirs | No base is built with aircraft of ours on it, so none has a stand. A stand answers only its own faction's aircraft | Has no stand until you give it one |
| Turn, taxi, missions | Not used | Not used | Work |

**Not built:** a raiders' gunship that stays and fights, which would leave when dry. None exists yet; `DryWatchRule` is ready for it.

## What ao-s3 built

Framework 0.893.0, 24 Dec 2026. Code: `Flight/CompPhobosFlight.Taxi.cs`, on `ClearGroundRule` and the taxi of `ao-s1`.

- **The strip is as long as it needs now** (`RollNeed`), and the nearest by where it starts, its own heading first between two as near. Up to 12 are tried for a way over the ground.
- **At the start it squares up and keeps its engines running.** It says if something has come onto the strip meanwhile.
- **Differs from the design:** the button is not greyed for want of a strip until a press has looked for one. That look reads the whole map, too much for a button drawn every
  frame. A look that found none greys it, with the length needed, for 1,200 ticks.
- **Other factions** do not use it; a captured aircraft does.

## The mission answers

Framework 0.897.0, 24 Dec 2026: the owner's three cards above. Figures are unchanged.

- **One press.** One that must roll, and has no clear strip ahead or its engines off, goes by Taxi to the start and sets out from there. The roof of its stand and engines
  switched off are no bar, since the taxi sees to both. At the strip it waits for its last engine to light. [A]
- **The place, the fuel and the strip are looked at again as it sets out.** Whatever has changed is said, and the mission is off. It does not look for a second strip. [A]
- **Any other order on the way calls the mission off**, said in a message.
- **The question about opening a place comes before the taxi.** The one about air defences on the way is asked at take-off, as for every flight. [A]
- **A town that is not an enemy**: the cursor and the question both say who it makes an enemy of. It happens as the aircraft arrives, through the game's own attack. A
  town whose map is open already is not attacked by arriving, so it is not asked about.
- **Other factions** do not use missions. **A captured aircraft** does.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X17: orders given from a desk on the data network.

**Linked from [attack runs and sorties](aircraft-attack-runs.md)** (23 Dec 2026, design only): AR28 to AR34: the sortie stands on AO1 and adds no second order; AO3 reads stores as it reads turrets (JW15); AO2 and AO5 are the jet's strip and stand. These rows now have a design list, `config/designs/ao.json` (`ao-s1` to `ao-s3`), so other slices can wait on them. **Two corrections to what this record says of potemkinvillager's Sortie**, from his builds of 15 to 19 Dec 2026: his fuel rule asks for 3,600 ticks over the target, which his text calls a minute, not an hour; and his sortie now opens a place that has no map yet.

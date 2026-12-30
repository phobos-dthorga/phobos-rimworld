# Flight

**Status (30 Dec 2026):** living; written from the code at D'thorga Framework 0.1007.4, Vehicles 0.200.0 and Patches 0.70.0.
Built: our own flight over a map (hovering, flight on wings, circling, rolling take-off and landing, attack runs, ropes and
hoist, raiders by air), stores and the load screen, coming down when hurt, height as armour, leaving and arriving in flight,
missions and coming home, cruising height, lift-off limits, the sling, refuelling on a journey, avionics, aim, dodging,
countermeasures, jamming and the air-defence tie-in. **Passed in game by the owner:** rows 49, 55, 147, 187, 199, 201, 254, 282,
299 and 402; rows 57, 140, 197 and 2201 in part. **Accepted, seen often:** 200, 233, 405, 1771 and 2202. **No verdict given
yet:** the other rows under [Tests](#tests), attack runs, stores, coming down and height as armour among them. Rows 3341 and
3600 have a fault standing against them.

This page says how aircraft fly and fight now. Why they are this way is in the [decision log](../decisions/flight.md) and the
[archived records](#why-it-is-this-way). Engines, turbines and the fuel ledger are on [engines and
drivetrains](engines-and-drivetrain.md); how the vehicle code is laid out is in [How the code is built](../architecture.md).

## Read this first (gotchas)

- **An aircraft stays an ordinary Vehicle Framework vehicle of its own class.** Our flight moves it by setting its position and
  heading from a saved true centre, and draws it through one postfix on `VehicleDrawTracker.DrawPos`. No class of ours is ever
  the vehicle's, so nothing of ours is named in a save as its type.
- **Our flight is opt-in per Def.** A `CompProperties_PhobosFlight` on the VehicleDef turns it on. It ships on the V-22 Osprey,
  the C-27J Spartan and the AC-130U Spooky II; on the C-17 for drop passes only (`onlyInDrops`); and on Vanilla Vehicles
  Expanded's Mosquito, Cherokee and Louie behind "Stock helicopters fly over the map" (off). With that setting off, those three
  fly as Vehicle Framework made them.
- **The F-35B is not in the game yet.** What she needs of flight (wings between hovers, the short roll, the load screen, every
  kind of attack run) is built and works for any aircraft whose Def asks for it. Several kinds of run have no aircraft to fly
  them today, so only the dev actions' test stores show them.
- **Every other aircraft flies on its own author's code.** The Harrier (its fixed-wing framework); the Hind, Mongoose, Chinook,
  Caracal, Griffon, Apache, Ka-52 and SuperCobra (rabiosus's VTOL framework); Close Air Support's jets, the Prowler, the C-17, the
  C-130 and C-295, the UH-60 and RimArrow's helicopters. We read their flight phase and airborne state by member name, and scale
  their figures; we never fly, aim or fire for them.
- **An aeroplane cannot stop in the air** (`canHover` false: the C-27J, the AC-130U). It goes only where its nose points, so every
  order becomes a way made of turns and straights. Anything on our flight that cannot hover just now flies the same way.
- **One that flies on its wings between hovers is judged differently** (`wingBorne`): its margin says only whether it
  can hover. Too heavy for that it flies on; only its engines, its fuel, its crew or damage bring it down.
- **One figure runs our flight: the hover margin** (1 means just enough lift). At 1 or more it hovers. Down to
  `forwardFlightShare` (0.6) it can only fly forward. Below that it comes down. Leaving the ground is judged by take-off way,
  each with its own strip. The margin comes from the engine model.
- **Damage brings an aircraft down over a map too** ("Aircraft can be shot down over a map", on): flight controls under 0.35 or
  an airframe under its share, besides engines, fuel and crew. It then glides, or falls with nobody to steer it, and slides to a
  stop. With the setting off, or the engines cut by order, it falls where it is.
- **Where it is drawn is not always where it is**: worn controls and gusts swing it (`DrawnCenter`), and a weapon's limits are
  held to that. Its saved true centre stays on the course.
- **The margin exists only with the drivetrain on Full.** Below Full it reads as "can hover" everywhere, so no flight limit
  applies, not even every engine lost. Only an empty tank, a lost crew, or broken controls or airframe brings an aircraft down
  then.
- **The hover-limit setting reshapes the thresholds.** "Refuse it" (the default) applies them. "Allow it, at a cost" lets an
  aircraft hover past them and strains its engines. "Warn only" never brings it down for margin. With every engine out it comes
  down whatever the setting.
- **What an attack run's preview draws is what it hits.** The preview, the order and the firing read the same functions, and
  nothing is rolled. A change to one that skips the others breaks that promise.
- **Height as armour needs Combat Extended**, whose weapons have ranges to match. Without it, height takes nothing from a gun.
- **Tiers.** Our flight, rough landings, the dodge, jamming and the dispensers work for any faction's aircraft. The cruising
  height, refuel stops, the landing check and the lift-off refusal are the player's only. Another faction's aircraft runs the lite
  tier on a map (its systems do not evolve; they move only with hits).
- **A capability "works" at 0.6 or more.** Each avionics capability is a quantity on one system, `PhobosVehicleSystem_Avionics`:
  the loadout's figure × its part's efficiency × the battery's charge. Inside a hostile jamming field, radar and warning receiver
  read as not working whatever their health.
- **Countermeasures are a magazine, never cargo.** Cartridges in the cargo are never fired; haulers top the magazine up.
- **Two dodges, never both.** Ours (`mapEvasion`) is set only on the A-10 and Su-25, whose mod has none. The Harrier's and the
  Prowler's own dodges are scaled by a postfix. The Hind's, Mongoose's, Chinook's and Caracal's are left alone.
- **Turning the engines off in the air lands the aircraft**; the separate **Cut engines** button drops it as a fall, with no
  glide.
- **What a raiders' aircraft leaves follows from how it came down** (`RaiderDownRule`, AR47, never a roll): smashed, nothing;
  burning or broken, a hull; whole, its own people wreck it if any near is fit to, and if none is it can be claimed. With its
  crew lost on the ground it is scuttled, and leaves a hull.
- **Almost everything is derived.** Speed, margin, cruise legs, salvo windows, jam fields and tracks are worked out again after a
  load. What is saved is listed under [Saved data](#saved-data-and-removal).
- **Every figure is authored unless the XML or code names a source.** Real figures (the Osprey's weights, the hoist's rating, the
  cruise clearances, the dispensers' loads) carry their source beside them in the Def or rule.

## What it does

### Which aircraft fly how

| Aircraft | Flies on | Profile | What we add |
| --- | --- | --- | --- |
| V-22 Osprey (ours) | Our flight | Its own | Everything on this page: hook, ropes, hoist, guns that take a run, upgrades |
| C-27J Spartan (ours) | Our flight, on wings | Its own | Hold and ramp, airdrops, LAPES, ramp bombs, a side gun, a fire tank |
| AC-130U Spooky II (ours) | Our flight, on wings | Its own | Up to three side guns that share targets and find the range, and sensors that guide them; warning, flares and jammers of its own; no ramp bombs |
| Mosquito, Cherokee, Louie (Vanilla Vehicles Expanded) | Ours with the setting, else Vehicle Framework | StockRotorcraft | Hooks on the Cherokee and Louie |
| Frog, Toad, Goliath (Vanilla Vehicles Expanded) | Vehicle Framework | StockThrustLift | Lift by thruster; lopsided thrust on fuel |
| Harrier | Its fixed-wing framework | FixedWingJet | Avionics, dodge scaling, salvo, parts bill |
| Hind, Mongoose | rabiosus's VTOL framework | Helicopter | Avionics; a hook and hover lift on the Hind |
| Chinook, Caracal, Griffon (Transport Helicopters) | rabiosus's VTOL framework | Helicopter | Avionics, hooks, hover lift, bills; whose hook is a setting |
| AH-64 Apache, Ka-52, AH-1W SuperCobra (Attack Helicopters) | rabiosus's VTOL framework | Helicopter | Avionics, hover lift, bills |
| A-10, Su-25 (Close Air Support) | Their framework | FixedWingJet | Avionics, our dodge, parts, bills, handling |
| EA-6B Prowler | Its framework | FixedWingJet | ICAP fittings, jamming fields, dodge scaling |
| C-130 Hercules, C-295 | Their author's flight | FixedWingJet | Avionics, bills; our wind on their drops (a setting) |
| C-17 Globemaster III | Vehicle Framework; ours for a drop pass | StockAircraft | Four engines by wing; its hold counts as weight |
| UH-60M Black Hawk; RimArrow's Ka-27 and Mi-38 | Vehicle Framework | StockRotorcraft | Hooks, avionics, bills |

### Taking off

- **The Take off button** works on the ground only. It is refused, with the reason, with the engines off (not drafted), short of
  crew, with an empty tank, under a roof, on a space map, by a system's launch refusal (blind take-off, controls), or by another
  mod's launch check (a closed sky).
- **Three ways, one rule** (`TakeoffWayRule`): straight up, a short roll with its lift helping, and a runway roll on its
  wings alone. The button takes the usual one; its right-click list and its text give each way's strip, fuel or reason.
- **Straight up** at margin 1 or more. Otherwise it rolls if one of its ways allows it, or is refused with the weight to shed
  ("lighten by N kg"): by the 2/3 power of weight for a rotor, by weight itself for thrust and for an aeroplane's roll.
- **A tiltrotor's short roll** goes by its rolling share: the profile's, or, for one lifted by thrust with none given, its hover
  limit in standard air over its most weight. The most weight at take-off (`maxTakeoffKilograms`) holds for every aircraft that
  states one.
- **An aeroplane's roll** grows with its weight between the two lengths its Def gives: 12 to 35 cells for the C-27J, 20 to 55
  for the AC-130U (authored from published figures). Rough ground does for both.
- **The afterburner** is a `forwardOnly` rating a phase opens, never the hover. It is opened for a runway roll whose strip is
  too short without it, and for a dash between tiles, unless the pilot's switch says never.
- **Engines light one after another** ("Aircraft engines start one after another", on), a few seconds each, and it may not go
  until all of them run.
- **The climb** takes `climbSeconds` (6 s) to `flightHeightMetres` (60 m by default; Louie 50, Mosquito 40). It waits until the
  rotors reach 85 % of full speed, VTOL Vehicle's own figure. All of these are authored.

### Flying on a map

- **Orders**: Fly to, Hold here, Land here, Circle (three sizes, either way), Attack run, and Cut engines. A right-click on the
  ground while airborne is a Fly to. Several aircraft ordered to one cell in one frame spread into rings of 6, 12 and so on.
  Which flight states take which order is one table, `FlightStates`.
- **Speed in a hover-and-go** (authored): 6 cells a second top, 1.5 cells a second², 45° a second turn by default; the Osprey 7
  cells a second and 35°. Stock helicopters get at least 4 cells a second. An aircraft that can hover brakes to arrive at rest,
  and slows to a quarter in a turn of 90° or more.
- **Holding**: it stops where its speed carries it. One that cannot hover circles instead and says so.
- **Judging it once a second** (staggered by ID): its engines, controls, airframe, fuel and crew. One that can only fly forward
  and is hovering, settling or working lines comes down where it is, unless it was built to fly on its wings: that one lowers
  its nose and flies on. Moving, an aircraft flies on. What happens then is under [Coming down over a
  map](#coming-down-over-a-map).
- **Undrafting in the air** lands it at the nearest clear spot within 15 cells (authored), or keeps the engines running and says
  why when there is none.
- **Drawn** on the skyfaller layer at eight headings, with a shadow offset by a quarter of its height (1.5 m a cell, authored).
  People beneath a hover or line work are slowed; an aircraft passing over slows nobody.
- **Rotors** spin up over 6 s and down over 10 s. The Osprey's nacelles tilt with forward speed, drawn by
  `CompPhobosTiltrotor`; this is presentation only.

### Flight on wings

`CompPhobosFlight.Wings.cs` and `WingFlightRule`. It holds for whatever cannot hover at that moment: an aeroplane always, a
tiltrotor too heavy to hover, a jet built to fly on its wings between hovers, and a raiders' aircraft as much as yours.

- **It goes where its nose points.** The turn eases in and out, so there are no corners. A point to fly to is one turn and a
  straight; a circle is a way onto its edge. Ways are laid at 1.15 × its tightest turn. One over the map is taken first, and its
  centre may pass the map's edge for some seconds.
- **After a roll** it climbs straight ahead to 0.35 of its height before it turns, sooner with the edge within 40 cells.
- **Landing on a strip**: a way onto the line, a straight final with the height coming off, a flare over the last 12 cells, and
  light braking at first. Close in, it goes round if it is over 0.8 of a cell aside, over 4° off or over 0.15 of its height too
  high, or if something stands on the strip. It gives up after 3 go-rounds for a blocked strip or 6 in all, then circles and
  says so.
- **"Land here"** shows the strip and the way in, and turns by quarters.
- **Turns at one strip** (`StripQueueRule`): the one with no engine first, then the one low on fuel, then in the order asked. A
  strip counts as busy for 30 s after an aircraft stops on it.
- **Drawn** leaning up to 35° into a turn, which narrows the picture, and 12 % larger at full height. `FlightLook` changes Vehicle
  Framework's own drawing for it; nothing is added to a save.

| Figure (authored from published ones) | C-27J | AC-130U | Osprey on its wings |
| --- | --- | --- | --- |
| Top speed, cells a second | 9 | 7.2 | 7 |
| Turn, degrees a second; seconds to ease in | 17; 1.2 | 13; 1.5 | 28; 1 |
| Climb to full height, seconds | 12 | 15 | 6 |
| Most weight, kg | 32,500 | 70,300 | Its own, below |
| Landing roll, cells | 25 | 35 | As it rolls off |
| Circles, cells | 28, 36, 45 | 34, 46, 58 | Its own three |
| Final: speed, cells, least cells | 6, 45, 20 | 5, 50, 24 | 4.6, 30, 14 |

### Landing, rolling and forced landings

- **A landing spot** is refused off the map or in the edge band, fogged, roofed, built on, claimed by another vehicle, or not
  standable. A trap refuses only an ordered landing. At touch-down the spot is checked again; blocked, the aircraft climbs back.
- **Every landing of the player's aircraft** ends with brakes on and engines off. Raiders keep their engines running.
- **A tiltrotor's rolling take-off** needs a strip along one of four headings: from just under 1 to the full strip at the
  rolling share (9, 13, 17, 20 cells at 0.97, 0.94, 0.91, 0.886; an authored line). The Osprey's runs 5 to 20 cells on rough
  ground. The strip is outlined green or red ahead of a grounded aircraft that must roll. Lift-off is at 0.6 × top speed at the
  strip's end.
- **A normal roll-in** wears the undercarriage 5 %.
- **The Osprey's rolling share** is sourced: 52,600 lb of rolling weight against 57,000 lb gross, 0.886.
- **Coming home too heavy to land straight down** (`CompPhobosFlight.Heavy.cs`, `HeavyLandingRule`): the player is told on the
  way, with what each answer costs: land rolling, circle until enough fuel is burnt, dump it (the Osprey, 15 units a second), or
  let go of what hangs outside. With no answer it rolls in where a strip is clear, and else circles.
- **Hot exhaust burns or breaks a laid floor** beneath an aircraft whose Def names its exhausts (`HotExhaust.cs`). None in the
  game does yet: it is the F-35B's. A floor marked heat-proof takes none of it.
- **A forced landing** is what engines cut by order end in, and every fall with "Aircraft can be shot down over a map" off. It
  falls over 3 s. On open ground, undercarriage and airframe wear twice, 0.1 to 0.6 of a part's health by the shortfall, and
  each person aboard takes 2 to 10 blunt (authored). Over a building, roof, impassable ground, deep water or another vehicle,
  Vehicle Framework destroys it to a hull; cargo is set down first within 12 cells.
- **Destroyed in the air**, everyone aboard takes the fall harm of its height.

### Coming down over a map

`CompPhobosFlight.Emergency.cs`, `SlideGround.cs`, `EmergencySigns.cs`; `ForcedLandingRule` and `HurtFlightRule`. "Aircraft can
be shot down over a map" (on). It holds for any side's aircraft on our flight. Every figure is authored.

- **What brings it down**: flight controls under 0.35, an airframe that no longer holds, every engine out, an empty tank, or
  nobody left to fly it. A letter tells the player, since there are only seconds to act.
- **With somebody at the controls it glides**, to the least bad ground they can reach: 14 cells along for each of height at 62
  m/s on wings, 4 at 30 m/s on rotors, unless its Def says otherwise (the AC-130U 13 at 80). The player may choose other ground
  until it is below 0.08 of its height.
- **With nobody to steer it, it falls** where it is, and every part loses half its health.
- **It slides to a stop.** The ground, trees, walls and people in its way take its energy, at 40 kg for each hit point. Every
  part loses a twentieth to about a fifth of its health, and more for what it hit. With over 0.6 of its energy spent on walls it
  is a wreck.
- **Spilt fuel may burn**: 15 units one time in ten, 100 one time in two.
- **Hurt, it flies worse before it comes down.** Its speed and turn follow the cube root of the power left. Worn controls swing
  it up to 2 cells off its line and a gale 0.6 more, and it fires only while inside a weapon's limits. A sign on its bar says
  Hurt, Coming down or Down, with the reasons in its tip.
- **A letter the first time somebody aims at one** says what may happen to it.
- **A shot at one crossing the shooter's view is harder**, halved at 8 cells a second (`CrossingShots.cs`). Under Combat
  Extended nothing is added, since it already works out the lead.

### Ropes and the hoist

- **Two fittings, any aircraft**: the fast-rope bar and the rescue hoist. They work from a steady hover at a 20 m work height
  (authored from the US Army's 90 ft rope less a margin; unverified). Every other order is refused while lines are out.
- **Ropes**: two riders at a time slide down at 4 m a second (the V-22 guide's two points; the speed authored).
- **Hoist**: rated 272 kg (600 lb, the V-22 guide); 0.7 m a second loaded and 1.2 empty (Army manual, Breeze-Eastern). It needs
  power, a second person aboard, room or a free litter, and the hover must hold with the person aboard. Unpowered it is wound by
  hand at 0.15 of its speed (authored).
- **A fall** from a line harms 2 points a metre above 1.5 m, in three blows (authored).

### Leaving and arriving

- **Leaving**: Vehicle Framework's launch is replaced for an aircraft on our flight. It takes off (or rolls), flies to the edge on
  the bearing of the journey's first tile, and hands over to Vehicle Framework's world flight there. A landing spot on the same
  map is flown to directly.
- **Arriving**: it comes in over the edge on the bearing it came from, at full height and speed, at the nearest place along the
  whole edge that wipes nothing out. Then it lands at the picked cell, or holds 12 cells in (centre, edge or targeted landing,
  which opens the landing targeter).

### Cruising height between tiles

- **Per leg** ("Cruising height between places", on), for the player's aircraft: the floor is the higher of ground + 300 m and
  mountains + 600 m (14 CFR 91.177). The oxygen line is 3,810 m (14 CFR 91.211), or the aircraft's own (the Osprey's 3,050 m).
  The ceiling is the published one scaled by weight to the 1.5 power and by the engines' share. 11,000 m is the top.
- **The height flown** is the design height, cut to the ceiling and the oxygen line, raised to the floor. A floor above the
  ceiling refuses the leg, with the kilograms to shed or "fly round".
- **What height does** (the air's density by the International Standard Atmosphere): a rotorcraft burns √(ρdesign/ρflown) more
  fuel at the same speed; a jet burns √(ρflown/ρdesign) and flies faster as the air thins; a propeller follows at a quarter power.
  The exponents are authored. Height is the one thing allowed to move an aircraft's speed and fuel through the air.
- **Oxygen**: everyone of flesh aboard needs it above the line, unless the cabin is pressurised (canopy intact), a cabin oxygen
  fitting works, or the crew are on a working oxygen set with no passengers. Walk-in cabin occupants count as passengers.
- **An engine lost on a leg** (looked at every 250 ticks): fly on, turn back to the stop it left, or struggle on.
- **Figures**: the Osprey 4,600 m design and 7,620 m ceiling; shared profiles 1,000 / 4,500 m (rotor) and 3,000 / 8,000 m
  (propeller), authored.

### How fast between places

`WorldSpeeds.cs`, `WorldFlightSpeedRule`, `PhobosAircraftCruiseDef`; "Aircraft fly at real speeds between places" (on).

- **Each aircraft crosses the world map at its real cruising speed**, a tile counting as about 30 km. The Osprey cruises at 446
  km/h.
- **One with no row in the table** has its author's speed divided by 3 (the listed ones were about that much too fast).
- **An upgrade that makes it faster adds the share its author meant** (`WorldSpeeds.WithUpgrades`, `RealSpeedOnUpgradesTab`;
  Framework 0.1007.4): Vehicle Framework adds an upgrade's amount last, so it is scaled by the same share as the speed. The
  SuperCobra's Viper Upgrade adds 10% and the Chinook's Block II 9%, and the Upgrades tab says what is added.
- **Its range stays its author's**: the fuel a tile takes is scaled by the same share. With the setting off, the authors'
  figures go back.

### No engine between places

Framework 0.979.0 ([airmanship](../archive/airmanship.md#what-am-s1-built-and-how-it-differs), AM1, AM2 and AM9), for the
player's aircraft with "Fuel and oil faults stop aircraft engines" on.

- **With every engine out, or the tank down to its last drops, it glides** (`WorldGlide`): to a home with a map, else a town
  that is not hostile, else the smoothest open land, the nearer of two alike. Barren country and an enemy's ground come last,
  before a crash. Its reach is its height over that place's ground times its glide figure, and higher ground on the way blocks
  it (`GlideRule`).
- **The glide is the flight's arrival action** (`ArrivalAction_PhobosGlide`), so Vehicle Framework saves it and flies it there.
  It holds where it was last pointed from and how high it was; the height now is worked out from the distance come.
- **The player may send it elsewhere in reach** ("Choose where to land"). Every other order is greyed with the reason.
- **It lands as a caravan, or over the map** of a home when it flies on our flight: in over the edge, already coming down
  (`FlightArrival.EnterGliding`).
- **Open land costs it by how rough it is** (`RoughGrounds`, `RoughGroundRule`; behind the setting "Rough landings"): hills,
  marsh and trees each add, a road or rotors halve it. The landing gear always wears; on rough land every part loses up to three
  tenths, and people are hurt. No chance in it, and the words beside the pointer say it first. A town's ground counts as flat.
- **Nowhere in reach, it comes down where it is** and crashes through Vehicle Framework. That waits for the world component's
  tick: a crash inside the flight's own tick leaves the rest of that tick with no aircraft.
- **Shot down with only its engines gone, it glides**; with its controls or airframe gone, it crashes.
- **It calls for help** (Framework 0.982.0, AM3): `AircraftDistress` hands a Mayday, its calling off and a Pan-Pan to one
  registered listener, Signals and Society's `AircraftMayday`. What the listener says of a Mayday goes into the glide's own
  letter. With no listener nothing is looked at.
- **The last drops**: Vehicle Framework crashes an aircraft whose tank is empty, so the glide begins just before that, burns
  nothing, and tops a leaking tank up to a hundredth of a unit.

### Cold fuel between places

Framework 0.988.0 ([airmanship](../archive/airmanship.md#what-am-s3-built-and-how-it-differs), AM5 and AM6), under the same
setting and "Cruising height between places".

- **At -40 °C it flies lower** (`ColdFuel`, `ColdFuelRule`): a kilometre at a time, to the first height where the air ahead is
  warmer than that, never below the ground's clearance. At the lowest it may fly it flies faster too (`CruiseSpec.fastShare`),
  for the square of the speed in fuel (authored). It climbs back with 2 °C to spare.
- **It turns for land** only when the fuel would stop flowing (-52 °C) before it arrives at any height, once in a flight. On a
  hold it leaves its station.
- **Without the fuel to fly lower it flies on** and says so. Fuel in the hold counts where it may set down to pour it in.
- **`CruiseHeight` flies it**: the height is one more cap on the leg (`CruiseLimit.Warmer`). What the flight does is saved with
  it (`ColdFlight`).
- **The destination picker foresees it** (`ColdFuel.Warning`), with the same sums from the fuel as it is now.

### Relighting between places

Framework 0.989.0 ([airmanship](../archive/airmanship.md#what-am-s4-built-and-how-it-differs), AM7 and AM8), under the same
setting and "Stopped engines must be relit in the air".

- **An engine that stopped between places for want of fuel stays stopped until it is relit** (`EngineRelights`, one kept by each
  vehicle's comp; `EngineStop.Relight`), whatever gives it fuel again. A ruined engine is repaired instead. Engines that stop
  over a map run again as they always have, and on the ground it is all forgotten.
- **What a relight needs** (`RelightRule`): fuel at the engine; below 6,000 m over the sea for a jet
  (`CruiseSpec.relightMetres`), at any height for a propeller or rotors; and something to turn it: the air through it on wings,
  on rotors another running engine or a battery at a quarter of its starting power. Then three minutes for each engine of a jet,
  half a minute for a propeller's or a rotor's, one after another. No chance in it, and it takes nothing from the battery
  (authored).
- **An aircraft still flying goes lower for it**: one more cap on the leg (`CruiseLimit.Relight`), as long as an engine with
  fuel waits.
- **The journey is held as the glide begins** (`HeldJourneys`, saved with the flight) and taken up when the engines running can
  lift it over the way (`FlightWay`), its fuel lasts and does not freeze again (`ColdFuel.Lasts`). Another order from the player
  gives it up. Attacks, strafing runs, holds and circles are never taken up by themselves.
- **The journey is taken up with the relight setting off too**, once an engine runs again.

### Lift-off limits, rotor drives and thrust pods

- **Too heavy or too hot to lift off**: for the player's aircraft that Vehicle Framework launches, the lift-off check refuses the
  launch under "Refuse it". Aircraft on our flight answer it themselves. Past the limit under "Allow", a launch costs 0.1 of
  hot-section life, or 8 engine health without a turbine system (authored).
- **What a hover is judged against** is the most the aircraft may weigh (`Powertrain.MaxGrossKg`): a published take-off weight
  on eleven real helicopters and the Osprey, each helicopter with a hover figure from its own rotor ([the
  figures](../archive/vehicle-real-figures-design.md#helicopters-at-their-real-weights-30-dec-2026)).
- **A rotor drive** caps lift power at the main gearbox's `transmissionLimit` × its parts' condition (at least 0.05). Shipped:
  0.9 on most, Mongoose 0.8, Louie 0.86 (0.9 where unsourced, authored).
- **Thrust-lifted pods** (Frog, Toad, Goliath) lift by `liftToWeightAtMaxGross` (1.5, 1.4, 1.2; authored); each thruster out takes
  its share of lift.
- **Thin air** ("Thin air at height") lowers lift with the tile's air pressure. Between tiles an aircraft keeps the air of the
  tile it left; the landing check at a journey's end reads the destination's temperature and pressure.
- **The landing check** at a journey's end (the player's lift-checked aircraft): refused, it lands rolling with 5 % gear wear;
  allowed, one strain; warn, a message.

### The sling

- **Any vehicle whose loadout has a `sling` block** gets the hook comp; it works with a fitted cargo hook and a sling set
  aboard. Rated: the Cherokee 11,800 kg, Chinook 11,793, Ka-27 and Mi-38 5,000, Caracal 4,750, Osprey 4,536, UH-60 4,082, Hind
  2,400, Griffon 2,000 and Louie 1,814. Ours stands down on the Cherokee when Cherokee Sling is installed.
- **Capacity** falls 1 % for each °C above 15 °C, at most 30 % ("Hot days lift less"; authored).
- **A load** is refused if it is the aircraft itself, another aircraft, beyond 25 cells, roofed, moving, under a lord, hitched,
  or too heavy to hover with. **Overload and weather are warnings**: the lift goes ahead and strains the hook mount by the
  overload share, plus 0.25 in bad weather.
- **Slung flight** is 0.7 of speed on the map and between tiles, and burns 1.3 × fuel a tile (authored).
- **The load is drawn whole** (`CarriedLooks.Draw`, Framework 0.898.1): its fittings, its arm drawn in, its damage. **People
  inside it** live on while the helicopter is on a map, and get down after 12,500 ticks of it standing there (`HeldRiders`);
  between tiles they wait as the pilot does.
- **From a hover** (our flight, or a VTOL-framework helicopter: the Hind, Chinook, Caracal, Griffon) the aircraft flies to
  beside the load and hooks it, sets it down from the air, or releases it. A drop does nothing at 2 m or less and destroys the
  load at 40 m or more; a release from cruise is from 30 m, a crash drop from 15 m. Released over the world map, the load
  becomes a wreck site a caravan can recover.
- **A destroyed vehicle's hull can hang too**, and weighs what its vehicle weighs empty (`Powertrain.KerbOf`, the one place that
  figure is read, for a winch as for a hook).
- **The water bucket**: 3,000 litres, 100 a cell, 50-cell reach (authored).

### Refuelling on a journey

- **"Refuel from cargo"**, a switch on the aircraft: every 250 ticks in flight, below half a tank with a depot of ours on the
  tile, it stops there. Otherwise at a quarter tank with fuel aboard it sets down on open land (never water, impassable ground,
  space or a hostile site, nor where it could not hover under "Refuse it"), pours, and waits a quarter hour a tank plus 0.1 hour.
- **The picker** allows journeys that the fuel aboard covers. Caravans do the same on the road; that belongs to the world map.
- **No pouring in the air.**

### Raiders by air

- **"Raiders may arrive by aircraft"** (on) adds an air-assault arrival to attack-now raids: weight 0 at 1,000 points or less,
  0.1 at 1,500, 0.3 at 4,000 (authored). Only aircraft with the raider extension take part: the Osprey and the C-27J, Industrial
  and up. The AC-130U has none, on purpose.
- **They come only from a town that has the aircraft** at home and in reach. One shot down is lost to its town.
- **Up to three aircraft**, crewed by two of the faction's people not in the raid, with a full tank.
- **Where they land**: past the turrets (half the time), roping in close (0.3), or simply close (0.2). Spots are 6 to 60 cells
  from the colony's middle and kept apart. The C-27J lets its raiders out by parachute instead. Once unloaded it leaves by its
  way in; raiders still aboard are set down at the edge to walk in, and the crew go home.

### Avionics

- **Nine capabilities** in a loadout's fit: attitude, navigation (none, basic, full), autopilot, radar, sight (none, basic, full),
  night sight, warning receiver, countermeasures and oxygen, with `cruisesHigh`. Every aircraft has attitude and basic navigation.
- **Power** at 24 V (authored amps: radar 20, full navigation 6, autopilot 4 …), in two loads: the essentials stay on the battery;
  `missionAvionics` (autopilot, radar, night sight, the full fits' extra) is shed fourth.
- **Parts**: the instruments sit on an `Avionics` part (the aircraft's own, a dashboard, or an appended avionics bay). Every
  aircraft also gets small mounts for the kits (autopilot servos, a sensor station, a radar bay) and a pod pylon.
- **Blind take-offs** (A1): attitude below 0.6 in poor visibility (night, or weather accuracy below 0.8) refuses the launch;
  "Blind take-offs: warn only" turns it into a warning.
- **Navigation** (A2, A3): lost, or only basic in poor visibility, gives 0.85 speed and 1.15 fuel; a working autopilot halves
  that. A full set flies straight.
- **Rough landings** (A4, "Rough landings", on): a 0.4 chance on a landing the crew cannot see to make, or with flight controls
  below 0.5; halved with an autopilot. A hard landing wears the gear by 0.3 of its full health.
- **Controls** (A7 to A9): hydraulic boost below 0.4 halves flight control (0.7 with manual reversion, by loadout on the two
  close-support jets and the AC-130U, and by the C-27J's upgrade Cable controls, `Phobos_ManualReversion`; after the A-10A
  manual's "adequate for safe return"); flight controls below 0.35 refuse the launch; an engine out gives 0.8 speed.
- **Oxygen** (A14): an aircraft that cruises high with its oxygen out flies low, at 0.85 speed and 1.2 fuel where the cruising
  height does not govern. "Crews feel thin air when oxygen fails at height" (off) gives hypoxia when a hit knocks it out.
- **Four avionics kits** fit any aircraft (navigation set, autopilot, night sight, radar), each raising one figure and adding its
  own load. A kit is offered only where the built figure is lower.

### Aim, dodging and countermeasures

- **Aim by sight, dark and weather** ("Sights and weather affect an aircraft's aim", on), in the air on a map: a basic sight 0.8,
  none or out 0.667, dark without a night sight × 0.7, poor visibility a further × 0.7 of which a working radar gives back half.
  An aircraft with no sight in its fit keeps its author's aim. The factor scales the turret's accuracy, widens a bomb's or
  rocket's miss radius for one shot, and under Combat Extended widens the flight frameworks' sway. All figures authored.
- **The dodge**: the author's chance × flight control × (0.75 without a working warning receiver) + the salvo's bonus, capped at
  the higher of 0.85 and the author's chance, then × the lopsided-thrust factor.
- **Our dodge** (A-10 0.26, Su-25 0.35, scaled from the Harrier author's 0.40 by top speed): a vanilla shot it dodges is re-aimed
  past the footprint; a Combat Extended shot passes through, one roll per shot and aircraft.
- **A salvo** ("Chaff and flares") is a short programme, one flare or chaff bundle a cartridge, three in four of them flares: 4
  in a second, or 8 in two for the C-27J, the C-17 and the Osprey. Every aircraft with dispensers of ours has the button, in the air. Shot
  at, it fires by itself: always for another faction's, and for yours by the switch "Automatic chaff and flares", which starts
  off.
- **What a salvo does** (`LureRule`, `Seekers`) while its flares burn, about 5 s: each flare draws off a heat seeker 0.35 of the
  time and a rocket 0.15, each chaff bundle a radar-guided missile 0.3; half as often fired late, by eye. So three flares draw
  off 73 heat seekers in
  100. What is drawn off is seen going for the flare. A bullet never is, but an aircraft that dodges gets 0.25 more while it
       lasts. An open afterburner outshines flares, and heat hidden at the exhausts helps them (all authored).
- **One stock of flares** (`AuthorFlares`): where potemkinvillager's own suite is fitted, his flares are the aircraft's one
  stock. Our button and magazine stand aside, and what the magazine held goes back to the cargo.
- **How plainly she shows** (`AircraftSignature`): her size to a radar and her heat, asked in one place. What hangs outside and
  an open bay add to it. **What she sends** (`EmissionControl`): as switched, quiet, or nothing at all.
- **Sensors** (`AircraftSensors`) beside the fit's: a second radar, a heat warning all round, a launch warner, direction
  finding, a camera and a narrow data link. A launch warner answers for a deaf receiver.
- **Lopsided thrust** ("Lopsided thrust unsettles twin jets", on): asymmetry from each engine's output and arm; dodge × (1 − yaw ×
  asymmetry) and fuel × (1 + yaw × 0.5 × asymmetry), authored. On the C-17 and the thrust pods it moves fuel only.
- **The magazine** holds the fit's cartridges (A-10 240, Su-25 and Hind 128, C-17, C-130 and Chinook 120, Apache, Ka-52 and
  SuperCobra 72, Osprey, C-27J, C-295, UH-60, Prowler, Harrier and Caracal 60, Griffon 48) × the fittings' factor. Cartridges are made
  ten at a time at the parts bench (10 steel, 20 chemfuel). Haulers top up once ten are missing. Another faction's aircraft is
  stocked once with 25 to 75 %. The loaded weight counts as mass.
- **The ECM pod** (any aircraft, on its pylon): an unmanned turret's shot misses 30 % of the time, combined with any dodge.

### Height as armour

"Height protects aircraft from guns (Combat Extended)" (on), and only with Combat Extended. `HeightReach`, `HeightReachRule`,
`HeightBursts`, `OthersAloft`. It is the same both ways and for every side.

- **A gun must reach the straight line up.** A weapon hits an aircraft in the air over a map, or the ground from one, only if
  its range covers that line, at 1.5 m to the cell. At 60 m (40 cells) a 55-cell rifle keeps 37.7 cells along the ground, 62
  keeps 47.4 and 75 keeps 63.4. Lower down it keeps more.
- **Where it is read**: one postfix on `Verb.OutOfRange` holds every hand weapon and building's gun to it, one on
  `VehicleTurret.InRange` every vehicle's, and Attack Helicopters' guns through D'thorga Patches.
- **Nobody goes after an aircraft their weapon could never reach.** A shot meant for something else, from a weapon that cannot
  reach her, passes beneath.
- **Each circle and ring says what reaches it**, so a height and a distance can be chosen by what the enemy carries.
- **Aircraft on another author's flight** count as 60 m up at full climb (`OthersAloft`, looked over once a second while
  something asks).
- **A burst on the ground does not reach her**, nor do its fragments, nor a lobbed shell meant for something else. A burst that
  went off at her does, and so does one whose radius covers the line.
- **A turret that is only a lamp is no gun** (`HeightReach.OnlyLights`): height takes nothing from it.
- **What an aircraft is hit through** is armour on its parts, as on any vehicle: crew plates, titanium tubs, engine guards,
  safer tanks, fire bottles, cable controls and heat suppressors are upgrades of the C-27J; the Osprey and the AC-130U have most of
  them or come with them ([their record](../aircraft/aircraft-protection.md)).

### Attack runs

A straight pass along a line the player lays on the map. `CompPhobosFlight.AttackRun.cs`, `AttackRuns.cs`, `AttackRunRule`,
`ReleaseRule`. A run lies over ordinary flight and is never a flight state of its own. Only the player's aircraft fly them.

- **Laying it**: press **Run: (weapon)**, then press and drag on the map to point it. The arrows move it, the rotate keys turn
  it 15°, Enter orders it and Escape leaves. Shift and a press on a target lays it on that target, which it follows until her
  last turn. The switch at the bottom right shows the runs being flown.
- **The way in** is a turn, a straight and a turn, the shortest path between two headings (L. E. Dubins, 1957), at 1.2 × her
  tightest turn. It stays inside the map unless that costs a full circle more; past the edge nothing can reach her or be
  reached.
- **She fires only on the line**: within the kind's degrees and cells of it. Otherwise that shot is held and stays aboard. Your
  own people on the line are counted and warned of, never asked about.
- **Ending**: she goes round again if told to, then back to her circle. Bingo fuel (judged each second, 60 s kept in hand), an
  empty weapon, breaking off or another order ends it. Several aircraft fly one run in turn, with a gap.
- **What falls is worked out, not rolled**: from its height with no drag (2.5 s from 30 m). A 3 m wall shades the ground behind
  it. A bomb goes through a thin roof, a bomblet stops on any roof, and nothing reaches beneath a mountain.
- **In the dark without a working night sight** every kind but two lands wider, by the last column.

| Kind | Height | What it lays | Wider in the dark, cells |
| --- | --- | --- | --- |
| Gun line | 15 m | Guns aimed 18 cells ahead, over at most 40 cells and 120 rounds a pass; within 4° and 1 cell | 1 |
| Rockets | 25 m | Pairs 4 cells apart, from 45 cells away, at most 28 | 2 |
| Bombs | 30 m | Pairs 3 to 14 cells apart, at most 24 | 3 |
| Fire bombs | 15 m | Strips of fire, at most 8; rain, snow and wet ground shorten them | 2 |
| Fuel drums | 60 m | Pallets over the ramp, up to 3 cells wide of the mark, at most 12 | 3 |
| Cluster bombs | 60 m | An oval of bomblets, at most 6 | 4 |
| Guided bombs | 60 m | From 45 cells away onto at most 4 targets, by a laser light or the navigation signal | 3, for want of a signal |
| Anti-radar missile | 60 m | From 70 cells away onto what transmits, at most 2; a silent one is lost | none |
| Heavy bomb | Her own | One bomb of tonnes from the ramp; see below | none |

Every figure in the table is authored; each kind is a `PhobosAttackRunKindDef` in `AttackRuns.xml`, flown at 0.8 of her top speed.

- **What takes a run today**: the Osprey's belly minigun and nose gun, and what the C-27J drops from her ramp (very large bombs,
  fuel drums, fire bombs, cluster bombs). Rockets, rows of plain bombs, guided bombs and the anti-radar missile wait for the
  F-35B; dev actions fit test ones to any aircraft on our flight.
- **The C-27J's side gun is not a run.** It is a 30 mm cannon out of the left door (`SideGuns.cs`): told to circle, she always
  turns left, so the gun faces the centre and fires on what is inside the circle.
- **The AC-130U's three side guns share a fire control** (`PhobosSharedTargetTurret`, `SideGunRule`): one target for each sensor seat
  with somebody able in it, two at most. Heavy guns pick heavy things and work together; the light one picks people. A target the
  player gives counts, and the one held longest gives way. The time between a hand-loaded gun's shots goes by the hands at it. Their
  rounds stand in racks inside her, which a fire can set off (`CookOff.cs`).
- **What a strike did** is told only as far as somebody saw it (`StrikeReports.cs`): from the aircraft within 80 cells, from the
  ground within 40.
- **Bombs in the air belong to the map** (`StoresInAir.cs`), not to the aircraft that let them go, and are saved with it.

### Very large bombs

`HeavyRuns.cs`, `HeavyDropRule`, `LargeBurstRule`, `LargeBursts.xml`; "Aircraft may drop very large bombs" (on). Three for the
C-27J's hold: the M121, the BLU-82 and the MOAB. Their cases are made empty, filled aboard by haulers, then fuzed.

- **It falls as from 1,830 m**: 26 s in truth, 13 s on the map. She lets go upwind, by the wind read at her last turn, so the
  only miss is the wind changing after. The MOAB steers itself.
- **The burst has three zones**, by how many cells from its middle things are flattened, hurt or only hear it: 15, 26 and 39 for
  the M121; 26, 45 and 68 for the BLU-82; 30, 52 and 78 for the MOAB. The first zones of the first two are the real clearings
  those bombs made (150 ft and 260 ft across); the rest are authored.
- **Set off on the ground** it reaches 0.7 as far and leaves a crater.
- **People's ears ring** for up to a day. Who runs from it is worked out, never rolled.

### Stores and the load screen

`src/PhobosFramework.Vehicles/Stores/`. A store is what hangs beneath an aircraft or lies in its bay: a bomb, a pod, a missile,
a pallet.

- **An aircraft lists its stations in XML** (`CompProperties_PhobosStores`): each with its place (open or bay), the classes it
  takes, the most it carries, the part above it and the upgrade it needs. Eleven classes ship (`Stores.xml`), each with a letter
  mark.
- **Only the C-27J has a station today**: "hold and ramp", 10,000 kg, once the Bomb cradle upgrade is in. It takes very large
  bombs, pallets of fuel drums, and up to 12 fire bombs or 12 cluster bombs. The other aircraft on our flight carry an empty
  comp, for the dev tests.
- **The load screen** (**Stores...**) has four parts: the stations, the stores in stock, this flight (its take-off way, reach,
  landing at home with the stores used or kept, and how it looks to radar), and saved loads. What is chosen is a draft until
  ordered.
- **Colonists do the loading**: hauling takes off what is in the way and brings the rest, several at once; fuzing is crafting
  work. A store is the very item that was carried out, and weighs on the aircraft from the moment it is on.
- **Letting go**: the open stations first, in pairs from both sides, then the bays, whose doors open first and show plainly to
  radar while open.
- **In trouble** she may drop what hangs outside. It falls unarmed and is lost.
- **A hit on the part above** reaches the stores by their hit points. Beside a wreck, whole ones lie about to be picked up.
- **Drawn beneath the wing**; nothing in it ticks.

### Air defence and jamming

- **The Dead Man's Switch - Expedition** ("…'s air defence sees aircraft", on, shown only with it): every flying aircraft on the
  world map is a track, at its cruising height, climbing and descending over 1.5 tiles at each end.
- **Warnings** (AD2): "tracked", "locked on" and "launched", each at most once an hour; a launch always.
- **Countermeasures** (A16): each launch at the aircraft fires one salvo automatically, late "by eye" if the receiver is out.
  The missile then has the salvo's chance above of being drawn off, for 2,500 ticks. Chaff on the cue makes a lock take 1.5 × as
  long. An infrared jammer makes hits 0.6 as likely with no
  cartridges, while its load has power; the ECM pod, or radar jammers of the aircraft's own, add × 0.8, and × 1.4 to the lock.
- **A hit in flight**: 60 damage in four blows on the aircraft's own hit areas. It comes down only with flight control below 0.35,
  every engine out, or body integrity below 0.2, through Vehicle Framework's crash event.
- **A closed sky** (AD7): a map whose alert reports its airspace blocked refuses take-off. **The launch warning** asks DMS's
  prompt before the player's flights leave.
- **Jamming fields**: the Prowler's jammer (its radius × 1.10 or 1.25 with ICAP II or III) and our Busbar generator set's mast
  blind a hostile faction's radar and warning receivers inside them, never their own side's.
- **InterRim Ballistic Missile has no tie-in with aircraft.** Its close-in weapons shooting Combat Extended's shells is an air
  defence patch of D'thorga Patches, not flight.

### The aircraft in the fold

| Aircraft | Avionics beyond the basics | Dodge | Parts and bill | Enemy fits; handling |
| --- | --- | --- | --- | --- |
| V-22 Osprey | Full nav, autopilot, warning, CM, oxygen | none | Its own bill | Its tree: second hook, armour, IR jammer, terrain radar, inlet barrier |
| C-27J Spartan | Full nav, autopilot, radar, warning, oxygen; CM by an upgrade | none | Its own bill | Its tree: gun kit, bomb cradle, armour, aids |
| AC-130U Spooky II | Full nav, autopilot, radar, warning, CM, oxygen, its own radar and infrared jammers | none | Its own bill | Its tree: four side guns, one in place of two, two sensors, a fire-control console, wing bombs, ramp missiles, engine kit, engine guards, glazing |
| UH-60M | Full nav, autopilot, warning, CM | none | 2 engines, 2 rotor drives … | Generic refits |
| C-17 | Full nav, autopilot, radar, warning, CM, oxygen | none | 4 engines, 4 alternators … | Generic refits |
| C-130, C-295 | Full nav, autopilot, radar, warning, CM, oxygen | none | 4 or 2 engines …; bills | Generic refits |
| A-10, Su-25 | Basic nav, full sight, warning, CM, oxygen | ours | Six parts each; bills | A-10C, late Su-25; "Realistic handling" off |
| EA-6B Prowler | Basic nav, radar, basic sight, warning, CM, oxygen | author's, scaled | Five parts; bill | ICAP II, III; "Realistic handling" off |
| Harrier | Full nav, autopilot, full sight, warning, CM, oxygen | author's, scaled | Ten parts; bill | Harrier Plus |
| Hind, Mongoose | Full nav, full sight, warning (+ CM, autopilot; night sight) | their own | none of ours | — |
| Apache, Ka-52 | Full nav, autopilot, full sight, night sight, radar, warning; CM by an upgrade | their own | Bills | Generic refits |
| SuperCobra | Full nav, full sight, night sight, warning; CM by an upgrade | its own | Its bill | Generic refits |
| Chinook, Caracal, Griffon | Full nav, autopilot, warning; CM with their author's suite | their own | Engines, rotor drives …; bills | Generic refits |

- **The jets start as their early versions**: the Harrier as a day-attack AV-8B, the A-10A, the first Su-25, the 1976 ICAP
  Prowler. A Harrier from an older save gets its night sight and radar once, free. Upgrades come as our fittings beside the
  authors' trees.
- **Generic enemy refits** for any aircraft: a night refit (Industrial and up) and a full refit (Spacer and up), rolled at 0.25.
- **"Realistic handling"** (D'thorga Patches, off, needs a restart) brings the A-10's and Su-25's speeds to their real figures.
  The Prowler's equals its author's today.

### Munitions

Under Combat Extended, the aircraft's stores weigh what the real ones do (D'thorga Patches): RBK-250 273 kg, CBU-87 430 kg, HARM
360 kg, the ALQ-99 pod 431 kg, Shturm 46.5 kg, Hellfire 45 kg, beside the Mk. 82's 227 kg. A turret's loaded rounds count in the
aircraft's mass, so a loaded A-10 or Prowler weighs what its stores really do. Rearming takes one kind at a time for the Harrier,
Hind, Mongoose, Close Air Support and Prowler (a temporary patch). Their recipes and prices belong to [aircraft
munitions](../archive/aircraft-munitions.md).

### Parachute airdrops and the hold

An aircraft whose Def carries `PhobosAirdropExtension` drops by parachute: the Osprey, the C-27J, and other authors' behind
settings ([the design](../archive/airdrop.md)).

- **A drop pass** on our flight (`CompPhobosFlight.Drop.cs`): a straight line through the release point upwind of the target,
  people, then bundles, then vehicles, then on out. It is laid and pointed as an attack run is (`PlacedPass.cs`).
- **A hover drop**, and from the world map `ArrivalAction_PhobosAirdrop` (a map, an empty tile as a caravan or depot, a gift).
- **Each load** is a `PhobosParachuteFaller`, a skyfaller and active transporter whose ground cell moves along its drift while
  its drawn height falls, so Combat Extended's CIWS leads and hits it as it does a drop pod. Drift is the US Army's D = K × A ×
  V at a fifth of its real length (`ParachuteRule`), on the map's wind (`PhobosWind`: Combat Extended's, else ours).
- **LAPES** (`CompPhobosFlight.Lapes.cs`, on): the C-27J flies a few feet over a clear strip and an extraction parachute pulls a
  vehicle out of the ramp. Off the line by over 20° or 2 cells she goes round, twice at most.
- **The hold** (`CompPhobosHold`) carries vehicles off the map behind a ramp.
- **The C-17** flies our pass only (`onlyInDrops`) and only with its setting on. `AuthorDrops` puts our wind and landing risks
  on the C-130's and C-295's own map drops, behind a setting that is off ([our rules on his
  drops](../archive/c130-airdrops-beside-ours.md#our-rules-on-his-drops)).
- **Water over a fire** (`FireTank.cs`, `CompPhobosFlight.Water.cs`): the C-27J's fire tank, 7,950 litres at 100 a cell, three
  cells wide, on a pass of the same kind.

### Coming home, stands and turning on the spot

`CompPhobosFlight.Home.cs` ([the design](../archive/aircraft-orders.md)). `AircraftHome.PlaceFor` picks the place and `SpotOn`
the spot; every way home lands through `ReturnFlight.Landing`, whose `ArrivalAction_PhobosComeHome` arrives as
`ArrivalIntent.Home`. **Any new way home goes through these two.** `homeBound` marks the order under way; every other order
clears it (`CancelDeparture`). After touchdown `HomeAndDown` taxis on to the stand with `VehicleAutoDrive`. While it taxis or
turns the comp ticks on the ground (`GroundBusy`), looking every 15 ticks. Strips are found by `StripsNear`, which reads every
cell of the map once: for an order, never for a frame. **Taxi to the start** (`CompPhobosFlight.Taxi.cs`) uses it too, and
remembers a look that found none.

**Missions** (`Missions.cs`, `CompPhobosFlight.Mission.cs`): `onMission` is a standing order that only a landing, coming home or
a journey ends. `ArrivalAction_PhobosMission` is Vehicle Framework's attack arrival, marked before the aircraft comes in over
the edge. `MissionLook` begins the circle and judges the fuel for home (`MissionRule`) once a second. **One that must roll taxis
first**: `MissionNeedsTaxi` decides, `TaxiForMission` keeps the errand in `waitingCell` or `waitingPlace`, and `SetOutFromStart`
flies it from the strip. Every way a taxi can end early goes through `EndTaxi`, which drops the errand and says so.

**Sorties** (`Sorties.cs`, `SortieRings.cs`, `SortieRule`): a mission to another place, picked on the world map with three rings
round the aircraft. Inside the whole line it fights for the hours chosen and comes home, inside the dashed one it gets there and
home, inside the dotted one only there. It keeps fuel for the hours chosen (2 at first, 1 at least; an hour of the game is about
42 s of flight) and 60 s more. Over a place that is open the player picks the point it circles; opening an enemy town attacks
it. A run begun is flown out before it turns for home if that takes no more than half the reserve.

### Other errands

| What | Where |
| --- | --- |
| Rounds between places, with a crew or none | `Rounds.cs`; how much risk one with no crew takes is a setting |
| Holding a station, scouting round a tile, escorting a flight or convoy | `HoldStation.cs`, `EscortWatch.cs` |
| Going round air defences you know of | `ThreatRoutes.cs` |
| Other factions' air defences firing at your aircraft | `EnemySkies.cs`; its own setting, off |
| Being called on the guard frequency, and bluffing | `GuardBluff.cs` |
| What the warning receiver hears, before the radar sees her | `WarningReceiver.cs`; a radar's pulse goes one way to her and two ways back |
| Which sensors see what | `AircraftSenses.cs`, the one seam every sensor is read through |
| Aircraft that keep off the ground: attacking and landing at a place | `AircraftDestinations.cs`, a setting, on |
| Buying one, its flight to you, and visiting aircraft | `Sales/`, `CompPhobosFlight.Delivery.cs`, `CompPhobosFlight.Visit.cs` |
| Firing over walls from the air | `FlightSight.cs` |
| Looking from the aircraft, the camera and the pilot's view | `CompPhobosFlight.Camera.cs`, `CompPhobosFlight.PilotView.cs` |

## How it works

```mermaid
flowchart TD
  A["Take off button,<br/>or Vehicle Framework's launch"] --> B{"Ground refusal"}
  B -->|refused| R["Message"]
  B -->|ok| C{"Take-off way:<br/>margin, weight and strip"}
  C -->|straight up| D["Lifting off:<br/>rotors to 85 %"]
  C -->|rolls| E["Take-off roll:<br/>strip checked every 30 ticks"]
  D --> F["In the air: hover, moving, circling;<br/>on its wings where it cannot hover"]
  E --> F
  F <--> AR["Attack run laid over the flight:<br/>onto the line, let go, round again"]
  AR --> SA["Stores in the air,<br/>held by the map"]
  F --> G["Judge every 60 ticks: engines,<br/>controls, airframe, fuel, crew"]
  G -->|cannot stay up| H["Coming down:<br/>glides if steered, else falls"]
  H --> P["Slides to a stop: hurt, or a wreck"]
  F --> K["Land: settle, or onto a strip<br/>in turn, going round if need be"]
  F --> L["Ropes or hoist<br/>at work height"]
  F --> M["Fly to the edge;<br/>hand over to world flight"]
  M --> S["World legs: cruising height,<br/>refuel stops, landing check, DMS tracks"]
  S --> T["Arrival over the edge, flying"]
  T --> F
  AV["Avionics fit, kits, jam fields"] --> W{"Works at 0.6"}
  W --> A1["Launch refusals, speed and fuel"]
  W --> AIM["Aim factor, dodge, salvo,<br/>countermeasure factors"]
```

**Per tick, airborne only** (`CompPhobosFlight.CompTick`): rotors and flight sound, Vehicle Framework's pather held still, the
engines, the state's step (with the run over it, if one is flown) and the hover's path cost. **Every 30 ticks**: a raider's
think and the sling's flight think (offset 15). **Every 60 ticks**: the judge, staggered by ID. The comp ticks only while it
must: in the air, while a raiders' aircraft unloads, while it taxis or turns, or while rotors turn on the ground. **A map ticks
the stores falling over it** (`MapComponent_PhobosAttackRuns`) and does nothing while none are.

**Every rare tick** (250 ticks): the vehicle systems update (the avionics quantities with them) and rough landings are watched.

**On the world map**, for the player's aircraft (`WorldObjectComp_PhobosFlightSystems`): every 250 ticks the systems update,
then the glide's look, the refuel look and the cruising-height look; every tick the refuel hold while set down, and in flight
whether the tank is on its last drops.

**On events**: Vehicle Framework's launch event strains an over-limit lift-off and arms the sling; DMS's events give warnings, the
automatic salvo and hits; every projectile launched at a vehicle meets the dodge once.

**Every flight patch asks `FlightRegistry.Any` first**, one dictionary count, and returns while nothing of ours flies.

## Code

All under `src/PhobosFramework.Vehicles/` unless named.

| File | What it holds |
| --- | --- |
| `src/PhobosFramework/Rules/FlightPathRule.cs`, `RollRule.cs`, `OrbitRule.cs` | Speed, thresholds, forced-landing wear; rolling shares and strips; circles |
| `src/PhobosFramework.Vehicles/Rules/CruiseRule.cs`, `LineRule.cs`, `RaidLandingRule.cs` | Floor, ceiling, oxygen and factors; ropes, hoist and falls; raid spots |
| `src/PhobosFramework.Vehicles/Rules/SlingRule.cs`, `WaterDropRule.cs` | Hook capacity, weather, strain, slung flight, drops; the bucket |
| `Rules/RotorRule.cs`, `TiltrotorRule.cs`, `LandingSurfaceRule.cs`, `PhaseReachRule.cs`, `FormationRule.cs` | Rotor spin, nacelles, dust, phases, rings |
| `Rules/AvionicsRule.cs`, `AirCombatRule.cs`, `JamFieldRule.cs` | Fit values and amps; aim, dodge, countermeasures, lopsided thrust; fields |
| `Flight/CompPhobosFlight.cs` (and `.Lines`, `.Raider`, `.Rotors`) | The flight comp: states, orders, ticks, lines, a raider's flight, rotors |
| `Flight/CompPhobosFlight.Home.cs`, `.Taxi.cs`, `ReturnFlight.cs`, `AircraftStands.cs` | Coming home, taxi and turning; stands and where home is |
| `Flight/AircraftOrderGizmos.cs`, `AircraftWeapons.cs` | The orders' buttons; what is left to fire |
| `Flight/CompPhobosFlight.Wings.cs`, `.Leaving.cs`, `FlightLook.cs`; `Rules/WingFlightRule.cs` | Flight on wings; the lean |
| `Flight/CompPhobosFlight.StripTurn.cs`; `Rules/StripQueueRule.cs` | Turns at a strip |
| `Flight/CompPhobosFlight.Emergency.cs`, `SlideGround.cs`, `EmergencySigns.cs`, `CrossingShots.cs` | Coming down over a map; its signs; shots at one crossing |
| `Rules/HurtFlightRule.cs`, `RaiderDownRule.cs` | Flying hurt; what a raiders' aircraft leaves |
| `src/PhobosFramework/Rules/AttackRunRule.cs` (with `GunLineRule`), `ForcedLandingRule.cs` | The way onto a line, who is on it; the glide and the slide |
| `Flight/CompPhobosFlight.AttackRun.cs`, `.Release.cs`, `AttackRuns.cs` | The run, letting go, its layout and preview |
| `Flight/AttackRunPlacer.cs`, `PlacedPass.cs`, `RunGizmos.cs`, `RunPlans.cs` | The placer, its buttons, the runs shown |
| `Flight/RunWeapons.cs`, `RunGuns.cs`, `TargetGuidance.cs`; `Rules/ReleaseRule.cs` | Its weapons; lights and seekers; where a store falls |
| `Flight/StoresInAir.cs`, `DudBomblets.cs`, `StrikeReports.cs` | What falls, what is left lying, what was seen |
| `Flight/HeavyRuns.cs`; `Rules/HeavyDropRule.cs`, `LargeBurstRule.cs` | Very large bombs |
| `Stores/CompPhobosStores.cs` and its parts, `StoreDefs.cs`, `BombFilling.cs`, `GunPod.cs` | Stations, letting go, harm; filling and fuzing; gun pods |
| `Stores/StoresDesk.cs`, `Window_PhobosStores.cs`, `StoreLoads.cs`, `StoreJobs.cs` | The load screen, saved loads, loading |
| `Flight/HeightReach.cs`, `HeightBursts.cs`, `OthersAloft.cs`; `Rules/HeightReachRule.cs` | Height as armour |
| `Flight/CompPhobosFlight.Heavy.cs`, `HotExhaust.cs`, `SideGuns.cs` | Coming home too heavy; worn floors; side guns and what they share |
| `Flight/CompPhobosFlight.Drop.cs`, `.Lapes.cs`, `.Water.cs`, `FireTank.cs` | Passes with a load |
| `src/PhobosFramework.World/Rules/TakeoffWayRule.cs`, `TakeoffRule.cs`, `HeavyLandingRule.cs` | Ways off the ground; landing heavy |
| `src/PhobosFramework.World/Rules/StoresFlightRule.cs`, `HungStoresRule.cs` | What stores do to a flight |
| `Flight/Missions.cs`, `CompPhobosFlight.Mission.cs`; `Rules/MissionRule.cs` | Where a mission may go and sending it; the standing order; its fuel |
| `Flight/Sorties.cs`, `SortieRings.cs`, `CompPhobosFlight.Sortie.cs`; `Rules/SortieRule.cs` | Missions to another place, and the rings |
| `Flight/FlightSupport.cs`, `FlightJourneys.cs`, `FlightPatches.cs` | Registry, buttons, inspect text, strip; leaving and arriving; the map patches |
| `Flight/RaiderFlight.cs`, `FlightGroupOrders.cs`, `LandingSurface.cs` | Air assault; group spread; dust and grass fires |
| `Service/OnMapFlight.cs`, `HoverLimits.cs`, `LandingCheck.cs`, `RoughLandings.cs` | Others' airborne state; lift limits; journey's end |
| `Service/CruiseHeight.cs`, `CruiseHeightPatches.cs`, `CargoRefuel.cs`, `FlightCargoReachPatches.cs` | Cruise legs; refuel stops; reach |
| `Flight/WorldGlide.cs`, `WorldGlideControls.cs`; `Rules/GlideRule.cs` | No engine between places; its button and greyed orders; reach, height and pick |
| `Flight/RoughGrounds.cs`; `Rules/RoughGroundRule.cs`; `Systems/EngineStops.cs` | What the land costs; why an engine is out |
| `Flight/ColdFuel.cs`, `HeldJourney.cs`, `FlightWay.cs`; `Rules/ColdFuelRule.cs`, `RelightRule.cs` | Cold fuel; a journey held and taken up; relighting |
| `Flight/WorldSpeeds.cs`; `Rules/WorldFlightSpeedRule.cs` | Real speeds between places |
| `Service/AirCombat.cs`, `AirborneEvasion.cs`, `AimScatterPatches.cs`, `JamFields.cs`, `EcmPod.cs` | Works, dodge, aim, fields, pod |
| `Service/AuthorFlares.cs`, `Seekers.cs`; `src/PhobosFramework/Rules/LureRule.cs`, `FlareRule.cs` | Whose flares count; what a shot homes on; what they draw |
| `Service/AircraftSignature.cs`, `EmissionControl.cs`; `src/PhobosFramework/Rules/SignatureRule.cs` | How she shows, and what she sends |
| `Sensors/` | What she sees with |
| `Sling/` (`CompPhobosSling.cs`, `HoverPilots.cs`, `SlingJobs.cs`, `SlingWreck.cs`, `WaterDrop.cs`, `SlingPatches.cs`) | The hook |
| `Systems/CompPhobosDispensers.cs`, `AircraftUpgrades.cs`, `CompPhobosTiltrotor.cs` | The magazine; upgrade hooks; nacelles |
| `Defs/PowertrainDefs.cs` (flight profile, phases, cruise, readers), `AirCombatDefs.cs`, `LandingSurfaceDefs.cs` | The Defs |
| `src/PhobosFramework.Vehicles.Dmse/` (`AircraftTrack.cs`, `AirDefenceTieIn.cs`) | The DMS tie-in, loaded only with DMS Expedition |
| `src/PhobosPatches.Harrier/`, `PhobosPatches.Prowler/`, `PhobosPatches.CloseAirSupport/`, `PhobosPatches.AircraftRearm/` | Authors' aircraft |

## Defs and XML

The modders' types, linked to [the reference site](https://phobos-dthorga.github.io/phobos-rimworld/):

- **[`CompProperties_PhobosFlight`][f1]**: speed, acceleration, turn, climb, descent and fall seconds, its glide,
  `flightHeightMetres`, roll lengths, `needsBuiltFloor`, `liftOffSpeedShare`, circling, `workHeightMetres`, ropes and hoist,
  `onlyWithStockSetting`, `flightSound`, rotor speeds. `ConfigErrors` refuses non-positive speeds and times, roll lengths out of
  order, a work height above the flight height and a circle tighter than speed over turn rate. An aeroplane's say `canHover`
  false and give its wing turn, ease, approach, landing roll and most weight. Shipped on seven Defs: three of ours, the C-17
  (`onlyInDrops`) and three stock ones.
- **[`PhobosVehicleFlightProfileDef`][f2]**: `reader`, `phases` ([`FlightPhaseSpec`][f3]), `hoverPowerAtMaxGross`,
  `liftCheckAtLaunch`, bleeds, world and map fuel phases, `mapFuelRateMember`, `cruise` ([`CruiseSpec`][f4]: design and ceiling
  metres, `lift`, `oxygenLineMetres`, `pressurised`), `forwardFlightShare`, `rollingShare`. Eight shipped: FixedWingJet,
  Helicopter, StockAircraft, StockRotorcraft, StockThrustLift, and the Osprey's, the C-27J's and the AC-130U's.
- **Phase readers**: `PhaseReader_OwnFlight` and [`PhaseReader_Members`][f5], whose `PhaseRule`s name a comp, a dotted member and
  a value; a missing member matches nothing.
- **[`PhobosRaiderAircraftExtension`][f6]**: `minTechLevel`, `weight`; on the Osprey and the C-27J. The arrival mode is
  `PhobosAirAssault`.
- **[`PhobosAttackRunKindDef`][f15]**: a run's height, share of speed, limits off the line, spacing, most let go and shape. Nine
  ship in `AttackRuns.xml`. A turret's Def names its kind with [`PhobosAttackRunExtension`][f16], and what is dropped or fired
  says how it falls and bursts with [`PhobosStoreExtension`][f17].
- **[`CompProperties_PhobosStores`][f18]**: an aircraft's stations, its bay doors and their size. [`PhobosStoreClassDef`][f19]
  is a class of store; an item says which it is with [`PhobosCarriedStoreExtension`][f20].
- **[`PhobosSideGunExtension`][f21]**: a turret fixed to one side, which sets the way she circles.
- **[`PhobosAircraftCruiseDef`][f22]**: real cruising speeds by aircraft; other modders may add rows of their own.
- **[`CompProperties_PhobosFireTank`][f23]**, and [`PhobosHeatProofFloorExtension`][f24] on a floor that hot exhaust does not
  wear.
- **[`PhobosLandingSurfaceRulesDef`][f7]**: dust wear (0.5 % an event, floor 30 %), barrier, grass-fire chance (4 %, × 3 in a heat
  wave).
- **[`CompProperties_PhobosTiltrotor`][f8]** and **[`CompProperties_PhobosSling`][f9]** (added by code where a loadout has a
  `sling`).
- **[`AvionicsFit`][f10]** on a loadout (`avionics`), with [`AirTrackSpec`][f11] (`speed`, `cruiseMetres`, `lowCruiseMetres`,
  `size`), `countermeasureCartridges`, `countermeasuresByUpgrade`, `sensors`, `cruisesHigh` and `mapEvasion`.
- **[`PhobosAirCombatRulesDef`][f12]**: every air-combat figure, first loaded wins; it has no `ConfigErrors`.
- **Loadout fields**: `engineOutYaw`, `engineArms`, `heldMassComps`, `fittedOnOlderSaves`, `sling`. Fittings carry
  `parameterFloors`, `cartridgeFactor` and `jamRadiusFactor`; fit sets ([`PhobosVehicleFitSetDef`][f13]) give other factions'
  aircraft their kits.
- **[`PhobosVehicleRulesDef`][f14]** holds the sling, refuel and water-drop figures and `jammedQuantities`.
- **Systems**: `PhobosVehicleSystem_Avionics` and `_FlightHydraulics` (`Systems_Avionics.xml`), the flight controls
  (`Systems_FlightControls.xml`). The cartridge, its recipe, the hypoxia condition and the top-up Def are in `AirCombat.xml`.

`python scripts/check-vehicle-schemas.py` reads the Defs offline; `python scripts/query-defs.py` shows a loadout as patched.

[f1]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.CompProperties_PhobosFlight.html
[f2]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosVehicleFlightProfileDef.html
[f3]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.FlightPhaseSpec.html
[f4]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.CruiseSpec.html
[f5]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhaseReader_Members.html
[f6]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosRaiderAircraftExtension.html
[f7]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosLandingSurfaceRulesDef.html
[f8]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.CompProperties_PhobosTiltrotor.html
[f9]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.CompProperties_PhobosSling.html
[f10]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.AvionicsFit.html
[f11]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.AirTrackSpec.html
[f12]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosAirCombatRulesDef.html
[f13]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosVehicleFitSetDef.html
[f14]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosVehicleRulesDef.html
[f15]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosAttackRunKindDef.html
[f16]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosAttackRunExtension.html
[f17]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosStoreExtension.html
[f18]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.CompProperties_PhobosStores.html
[f19]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosStoreClassDef.html
[f20]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosCarriedStoreExtension.html
[f21]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosSideGunExtension.html
[f22]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosAircraftCruiseDef.html
[f23]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.CompProperties_PhobosFireTank.html
[f24]: https://phobos-dthorga.github.io/phobos-rimworld/api/Phobos.VehicleSystems.PhobosHeatProofFloorExtension.html

## Settings

D'thorga Framework's are in its vehicle systems settings, page "Aircraft and sling loads" unless named. The full text is in the
generated [settings reference](../settings-reference.md#dthorga-framework-and-dthorga-vehicle-systems); D'thorga Patches' are
[there too](../settings-reference.md#dthorga-patches).

| Label | Default | Section |
| --- | --- | --- |
| When an aircraft is too heavy or too hot to lift off, hover onto its pad or land at a journey's end | Refuse it: use the runway, or lighten it | Flight |
| Stock helicopters fly over the map | Off | Flight |
| Cruising height between places | On | Flight |
| Aircraft fuel follows the engines | On | Flight |
| Aircraft fly at real speeds between places | On | Flight |
| Aircraft can be shot down over a map | On | Flight |
| Aircraft may drop very large bombs | On | Flight |
| Some cluster bomblets fail to go off (about 1 in 20) | Off | Flight |
| Flares can start fires | Off | Flight |
| Stopped engines must be relit in the air | On | Flight |
| Aircraft engines start one after another; Damaged turbine engines give less power | On | Flight |
| Turbine compressors get dirty; Intake separators | On | Flight |
| Aircraft kept off the ground may attack and land | On | Flight |
| Chinook, Caracal and Griffon: whose cargo hook; whose searchlight | Ours only | Flight |
| Rough landings | On | Flight |
| Blind take-offs: warn only | Off | Flight |
| Crews feel thin air when oxygen fails at height | Off | Flight |
| Height protects aircraft from guns (Combat Extended) | On | Flight |
| Sights and weather affect an aircraft's aim | On | Flight |
| Lopsided thrust unsettles twin jets | On | Flight |
| Fuel and oil faults stop aircraft engines | On | Flight |
| The Dead Man's Switch - Expedition's air defence sees aircraft | On (shown only with it) | Flight |
| Hot days lift less; A ground crew hooks the load up; Weather can ground a lift | On | Sling loads |
| Slung loads fly slower and burn more; Emergency release and drops | On | Sling loads |
| Airdrop landings can hurt and damage; Aircraft may pull vehicles out low over a strip (LAPES) | On | Airdrops |
| Vehicles may drop with their crew inside; Packers' skill decides whether canopies fail | Off | Airdrops |
| Other authors' aircraft use D'thorga airdrops (the C-17, C-130 and C-295) | Off | Airdrops |
| The C-130's and C-295's own drops follow D'thorga's wind and landings | Off | Airdrops |
| Raiders may arrive by aircraft | On | Dangers and raids, Other factions |
| Thin air at height | On | Engines and driving, Fuel and power |
| Realistic handling (Close Air Support; EA-6B Prowler) | Off, needs a restart | D'thorga Patches |

"How engines and drivetrains work" below Full turns every flight limit off (see the gotchas). "Figures only, no consequences"
stops raiders by air and the limits' consequences. People slowed beneath a hover have no setting.

## Saved data and removal

- **The flight comp** saves under `PhobosFlight_*`: state, true centre and heading, climb, target, the way it is flying on its
  wings, landing cell and facing with its go-rounds and its place in a strip's queue, the departure's nodes and arrival, the
  roll, the circle, engines cut, the attack run (`PhobosFlight_AttackRun`, whole), the glide and the slide of one coming down,
  the mission and the way home, the line work (with anyone held on a line, deep) and the raider's plan.
- **Stores** save under `PhobosStores_*` (each station with its items, deep, and the bay doors), a gun pod's rounds under
  `PhobosGunPod_*` and a large bomb's filling and fuze under `PhobosBomb_*`.
- **What is falling belongs to the map**: `PhobosAttackRuns_*` (stores in the air, what is still to burst or burn, strikes still
  being looked at). Floors worn by exhaust are the map's too (`PhobosWornFloors_*`).
- **Between places**: rounds under `PhobosRound_*`, a held station under `PhobosHold_*`, cold fuel under `PhobosCold_*`, a
  journey held by a glide under `PhobosJourney_*`.
- **A glide between places** saves under `PhobosGlide_*`, in the flight's arrival action. Taking the mod out mid-glide leaves
  the flight with no arrival action (inferred), so land first.
- **The sling** saves under `PhobosSling_*`: the held load (deep), hook state, the drop cell and the approaches.
- **The hub** saves `PhobosVehicleSystems_RefuelFromCargo`, `_LandedRefuelUntil`, `_ArrivingFromWorld` and `_ArrivalFuelSet`.
- **The magazine** saves `PhobosDispensers_Magazine` (real cartridges, deep), `_Automatic` and `_Settled`; the fittings save
  `PhobosVehicleSystems_FitSetRolled` and `_OlderSaveFitsSettled`.
- **World objects of ours**: the sling wreck site (`PhobosSlingWreck_*`) and the water run (`PhobosWaterRun_*`).
- **Derived, never saved**: speed, margin, cruise legs, phases, avionics readings, salvo windows, warning cooldowns, jam fields,
  tracks, lopsided thrust, how far it swings off its line, and what a gun reaches at its height.
- **Older saves**: cargo cartridges move into the magazine once; a Harrier gets its night sight and radar once.
- **Removal** (inferred from the code): an aircraft of ours goes with its Defs. A Vanilla Vehicles Expanded helicopter saved in
  the air on our flight loads as a grounded vehicle beneath its centre; anyone on a line or hanging on the hook is lost with the
  comp's data; cartridges and the hypoxia condition lose their Defs. The general sweep is in [How the code is built, Saves and
  removal](../architecture.md#saves-and-removal).

## Tie-ins

Every tie-in is in the [tie-in register](../tie-in-register.md).

- **Vehicle Framework** (required): Harmony on its launch, arrival, world flight speed and fuel, the destination picker, the last
  node of a flight path, the crash event, drawing, boarding and turret firing; its launch and ignition events; some private fields
  read by name.
- **Vanilla Vehicles Expanded and Tier 3**: our flight on the Mosquito, Cherokee and Louie (a setting), stock profiles, hooks.
- **rabiosus's VTOL framework** (Hind, Mongoose, Chinook, Caracal, Griffon, Apache, Ka-52, SuperCobra): flight state, airborne
  state and the hover pilot, by name.
- **Transport Helicopters and Attack Helicopters** (potemkinvillager's): loadouts, parts, bills, and our dispensers' stat added
  to their own flare nodes by an XML patch; where those are fitted their flares are the one stock. Flare loading is offered
  under Rearm and refuel. Their guns are held to height by D'thorga Patches.
- **The C-130 Hercules and C-295**: loadouts and bills; airdrops of ours, and our wind on their author's drops, each a setting.
- **The Harrier's framework**: phase by `CompHarrier.landingPhase`, `FlightState` and taxiing; pad landings gated by the hover
  limit from D'thorga Patches; dodge scaled and the salvo registered.
- **Close Air Support, the EA-6B Prowler, the C-17 and the UH-60** (z3nt3's): loadouts, parts, bills, realistic handling, the
  Prowler's jammer read through its public methods and its ICAP radius by a postfix, the C-17's hold comp by type name.
- **The Dead Man's Switch - Expedition**: an optional assembly; our flights as tracks, its events, the closed sky and the launch
  prompt.
- **Combat Extended**: the dodge's collision postfix, height as armour (which needs it), blast penetration for hits in flight, the
  frameworks' sway, its ammunition in the guns that fly a run, real munition weights.
- **Cherokee Sling**: our hook stands down on the Cherokee.
- **Other mods' launch checks** are honoured before our take-off.

## Performance

- **No figure for flight is recorded yet.** The timed labels are "vehicle rare tick / in flight", "aircraft refuel from cargo",
  "aircraft cruising height", "aircraft cold fuel", "aircraft enemy skies" and "aircraft warning receiver"
  (`Service/CaravanComp.cs`); nothing in `Flight/`, `Stores/` or `Sling/` is timed.
- **Shape of the cost**: a ticking comp only while airborne; the judge every 60 ticks; thinks every 30; one dictionary count in
  every patch while nothing flies; ground on a leg cached per tile pair (256 entries); a leg worked once per next tile; member
  readers cached per type; jam fields re-read every 60 ticks a map; DMS tracks once a tick; one dodge roll per projectile.
- **Worked once, not each tick**: a way on wings when the order is given, the best glide as an aircraft starts down, a run's
  layout when it is laid or its line moves. A map with nothing falling over it returns at once, and stores hanging on an
  aircraft tick nothing.
- **The budget** is the vehicle model's ([How the code is built](../architecture.md#how-things-run)).

## Limits and known gaps

- **Below Full drivetrain, no flight limit applies**, every engine out included (inferred from the code).
- **The AC-130U's guns never pick a wall by themselves.**
- **Most kinds of attack run have no aircraft yet** (see the gotchas), and no other faction's aircraft flies one.
- **The landing check judges only lift-checked aircraft**: never those on rabiosus's framework, nor the Harrier.
- **A blocked strip** sends an aircraft round, then into a circle; it never looks for another strip by itself.
- **VTOL Vehicle's airborne state is read under two names** (`IsAirborne` and `IsFlying`); not checked against the installed mod.
- **A raiders' aircraft lifts off without the rolling check**; one that cannot hover comes down at the next judge.
- **Night counts twice in aim**: night is also poor visibility, so without a night sight the factor is 0.49 (inferred).
- **The Chinook's, Caracal's and Griffon's hook and searchlight are ours or their author's by two settings** (ours only by
  default); with **Both**, nothing stops both hooks being used at once.
- **IRBM's radars never see our aircraft**, and DMS's blockades stay blind to them.
- **The refuel stop** uses the tile nearest the drawn position, so it may be a tile off.
- **Not built**: A13 (radar strike warning), A15 (cold cockpit), A17 (ejection), L4 (turbine oil feed); AD1, AD4 to AD6 and AD8
  to AD13; pouring fuel in the air; an attack helicopter of ours. **Partly built**: the F-35B, whose Def waits for her engine
  sounds.

## Tests

The first two run outside the game; what the game itself has shown is in the third.

- **Rule tests**, `tests/PhobosFramework.Rules.Tests`: `FlightPathRuleTests`, `RollRuleTests`, `OrbitRuleTests`,
  `AttackRunRuleTests`, `ForcedLandingRuleTests`, `TakeoffRuleTests`, `TakeoffWayRuleTests`, `StoresFlightRuleTests`,
  `HungStoresRuleTests`, `LureRuleTests`, `FlareRuleTests`, `SignatureRuleTests`, `BurnThroughRuleTests`, `ParachuteRuleTests`,
  `CruiseRuleTests`, `LineRuleTests`, `RaidLandingRuleTests`, `SlingRuleTests`, `WaterDropRuleTests`, `CargoFuelRuleTests`,
  `TravelReachRuleTests`, `AirRuleTests`. `tests/PhobosFramework.Vehicles.Rules.Tests`: `RotorRuleTests`, `TiltrotorRuleTests`,
  `LandingSurfaceRuleTests`, `PhaseReachRuleTests`, `ArrivalFuelRuleTests`, `FormationRuleTests`, `ReachRuleTests`,
  `TurbineAirAndFuelTests`, `AirCombatRuleTests`, `AvionicsRuleTests`, `AvionicsEffectsTests`, `JamFieldRuleTests`,
  `LopsidedThrustTests`, `ServiceLifeUpgradeTests`, `WingFlightRuleTests`, `StripQueueRuleTests`, `HurtFlightRuleTests`,
  `RaiderDownRuleTests`, `ReleaseRuleTests`, `HeavyDropRuleTests`, `LargeBurstRuleTests`, `HeavyLandingRuleTests`,
  `HeightReachRuleTests`, `SortieRuleTests`, `MissionRuleTests`, `LapesRuleTests`, `GlideRuleTests`, `RoughGroundRuleTests`,
  `ColdFuelRuleTests`, `RelightRuleTests`, `ThreatPolicyRuleTests`, `TakeoffWeightRuleTests`, `WorldFlightSpeedRuleTests`.
- **Python**: `tests/test_no_spawn_in_spawn_setup.py`, `tests/test_vehicle_set_down_footprint.py`,
  `tests/test_check_vehicle_schemas.py`, `tests/test_tie_in_load_order.py`, `tests/test_flight_state_phases.py`,
  `tests/test_attack_run_kinds.py`, `tests/test_aircraft_art.py`.
- **In game** ([test list](../in-game-test-pass.md)): **passed** 49, 55, 147, 187, 199, 201, 254, 282, 299, 402; **passed in
  part** 57, 140, 197, 2201; **accepted, seen often** 200, 233, 405, 1771, 2202; **a fault stands against** 3341 and 3600; **no
  verdict given yet**, by part:

| Part | Rows |
| --- | --- |
| Hover, circling, rolling, lines, raiders | 193, 198, 202 to 213, 220, 226, 235 to 240 |
| Avionics, sling and lift | 22, 60, 63, 77 to 79, 99 to 102, 113, 139, 141 to 146 |
| Cruising, journeys, munitions, air defence | 242 to 244, 259, 278, 286, 289, 306, 307, 313, 314, 342 to 345, 380, 381, 409, 420 to 422, 429, 431 |
| Chaff, flares and warnings | 563, 604, 1952, 1953, 1957, 1958, 2005, 2092, 2456, 3241, 3245, 3318 |
| Helicopters in the fold | 906, 907, 1954, 3496 to 3499 |
| Raiders' aircraft and their towns | 2784, 2785, 3307, 3316 |
| Attack runs, guns and drop passes | 3034 to 3039, 3060 to 3065, 3200 to 3209, 3317 |
| Orders, home and missions; sorties | 3120 to 3132; 3210 to 3214 |
| Coming down over a map | 3300 to 3306, 3308 to 3311 |
| Protection | 3404 to 3406, 3408 to 3415, 3606, 3607, 3610 to 3613, 3620 to 3624, 3764 to 3767, 3776, 3777 |
| Turns at a strip; stores drawn | 3487 to 3492; 3700 |
| Cold fuel and relighting | 3550 to 3566 |
| Weights in a hover | 3570 to 3573 |
| Height as armour | 3601 to 3605, 3761 to 3763, 3768 to 3770 |

## Why it is this way

- **[The decision log](../decisions/flight.md)**: every choice, one line each, with who made it and where.
- **Attack runs, stores and wings**: [attack runs and sorties](../archive/aircraft-attack-runs.md), [an aeroplane's
  flight](../archive/aeroplane-flight.md), [bombs from the ramp](../aircraft/ramp-bombs.md), [the
  F-35B](../aircraft/vehicle-f35b.md) and [her stores](../aircraft/vehicle-f35b-stores.md) and [signature and
  sensors](../aircraft/vehicle-f35b-signature-sensors.md).
- **Height, armour and flares**: [an aircraft's protection](../aircraft/aircraft-protection.md),
  [countermeasures](../archive/aircraft-countermeasures.md).
- **Orders and journeys**: [orders, home and missions](../archive/aircraft-orders.md), [airmanship](../archive/airmanship.md),
  [aircraft with no crew](../aircraft/autonomous-aircraft.md), [aircraft kept off the
  ground](../archive/aircraft-destinations.md).
- **Our aeroplanes**: [the C-27J](../archive/vehicle-c27j.md), [the AC-130U](../aircraft/vehicle-ac130u.md),
  [airdrops](../archive/airdrop.md).
- **Archived records**, kept unchanged for their history: [our own flight over the
  map](../archive/vehicle-flight-over-the-map.md), [avionics](../archive/vehicle-avionics.md), [sling
  loads](../archive/vehicle-sling-design.md), [power and lift](../archive/vehicle-power-and-lift-design.md), [Close Air
  Support's jets](../archive/close-air-support-jets.md), [the EA-6B Prowler](../archive/ea6b-prowler.md), [the UH-60M Black
  Hawk](../archive/uh60-blackhawk.md), [the C-17](../archive/c17-globemaster.md), [the Chinook and
  Caracal](../archive/transport-helicopters.md), [attack helicopters](../archive/attack-helicopters.md), and, with [upgrades and
  fittings](upgrades-and-fittings.md), [aircraft service-life upgrades](../archive/aircraft-service-life-upgrades.md).
- **Records kept in place** (they cover flight and another system): [thin air, turbines and aircraft
  fuel](../archive/vehicle-altitude-and-turbines.md), [refuelling from cargo](../archive/vehicle-cargo-refuel.md), [air-defence
  tie-ins](../signals-and-defence/air-defence-tie-ins.md), [modern military aircraft and
  vehicles](../archive/modern-military-vehicles.md), [the V-22 Osprey](../archive/vehicle-osprey.md), [aircraft
  munitions](../archive/aircraft-munitions.md).

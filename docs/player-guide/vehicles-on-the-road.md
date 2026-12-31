# Vehicles on the road

**Driving on a map: grip, drivers, the dark, rivers, hills, fuel and thin air, towing and winching.** It works on **every Vehicle
Framework vehicle from any mod**, with D'thorga Framework. [Back to the guide](README.md).

![A line of trucks on a muddy track in the rain, the last one hauling a stuck truck out](banners/vehicles-on-the-road.png)

| Also on the road | Page |
| --- | --- |
| Vehicles driven by radio, convoys that follow a leader, loops, rounds and supply runs | [Convoys and remote driving](convoys-and-remote.md) |
| Journeys on the world map: reach, depots, contracts, work on the road, ambushes | [Journeys](journeys.md) |
| The fleet board, parks, trips to the dyno bay and the service yard | [The fleet and the service yard](fleet-and-yard.md) |
| Aircraft | [Aircraft and sling loads](aircraft-and-sling-loads.md) |
| Tents, berths, the kitchen and life aboard | [Camping and life on the road](camping.md) |

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#vehicles-on-the-road), for this chapter.
- **Loaded vehicles slow on soft ground.** A heavy truck in sand, mud or snow labours, and **crawls with "Wheels spinning"** where it
  has no grip (never below 15% of its speed). **Drivetrain shown, speeds unchanged** keeps every vehicle at its author's speeds.
- **Rain, snow and ice take grip, and the ground stays wet after rain**: about ten hours to dry on a mild sunny day, longer at night or
  in frost. Under a roof the ground is always dry. **Rain, snow and ice take grip** turns it off.
- **High country takes engine power** from engines without a turbocharger, gas turbines and helicopters. **Thin air at height** turns
  it off.
- **Give somebody Drive work.** It starts off for everyone (the Work tab's **Drive** column). Without it, nothing is driven to the
  dyno bay or home.
- **A vehicle parked in the wild is lost after a while**: a letter warns three days ahead. Bring it home, or leave it at a garage or
  a depot.

## Ground and grip

- **Deserts are sand, swamps mud, jungle undergrowth, and winter adds snow. A road is firm whatever the land.**
- **Grip only matters where grip holds a vehicle back**: hills, mud and towing. A laden truck may crawl or stall in a blizzard or on
  ice that it would pull through in the dry. **All-terrain tyres help** (a family in the fittings window).
- **Light vehicles and rivers**: a car, buggy or light utility vehicle under 2 tonnes, engine running in a river, can draw water into
  its engine. The **Vehicles need attention** alert warns while it is in the water. **A short crossing is a small risk; driving along
  a river is a large one.** Fit a **snorkel**. Heavier vehicles ford shallow rivers.
- **Wet brakes**: after water, a vehicle is a little slower until a short drive dries them.
- **In the dark, with headlights off, a land vehicle goes at 85%**, and its warning lamp says **no lights**. Lamps and lit roads count
  as light. Lights switch themselves by default ([headlights](vehicle-systems.md#headlights-and-work-lamps)).

## Who drives

**A driver who is hurt, drugged, half-blind, one-handed, freezing or tired drives slower**, and wears tyres and brakes a little
faster. Nothing is ever crashed for it. The Systems tab shows how fit the driver is.

| Driver | Speed lost |
| --- | --- |
| Merely tired, or a little off | Up to a tenth |
| Impaired | A fifth |
| At the very worst | Three tenths |
| One eye | Near full pace still |
| Breaking down mentally | Cannot drive until it passes |

- **Practice makes a gentler driver, never a faster one.** Hours at the wheel of one kind of vehicle make a colonist easier on its
  brakes and tyres, and a practised pilot lands more gently. **Keep the same people on the same vehicles.**
- **A vehicle's regular driver** is whoever has driven it most. They are upset when it is destroyed or lost, and glad when a lost one
  comes home.
- **Raiders' drivers count too**: a hurt or tired driver, or no headlights at night, brings a raid in slower.

## Traps and raiders

- **Your traps leave alone the vehicles you did not send**: one driving itself (to the dyno bay, gathering, delivering, towed, pushed
  or leaving with a caravan) rolls over them. **A drive you order sets one off now and then: keep your own driving clear of trap
  lines.** Enemy vehicles still set them off. Setting: **Vehicles you did not send pass over your traps** (on).
- **Raiders arrive with the fuel their journey left them**: from far away with tanks low. **Hole a raid truck's fuel tank** and it
  leaks until dry. **A stranded raid truck is soon blown up by its own crew: keep clear.**

## Hills and brakes

**On the world map hills go up, then down**: a caravan climbs the first half of a hilly tile and descends the second.

- **Going down, the engine holds the vehicle back** and burns no fuel (a turbine burns its idle). What it cannot hold, the brakes take,
  and **that heats them**: watch **brake temperature** on the Systems tab.

| Brake temperature | What happens |
| --- | --- |
| Past about 260 °C | The **Vehicles need attention** alert says they are fading, and the caravan slows |
| Past 400 °C | It crawls down, and the pads wear fast |

- **What helps**: a lighter load; **heavy-duty brakes**; an **exhaust brake** (a diesel fitting that holds back about half the
  engine's power); the **compression brake** every diesel of 250 kW or more has.
- **Electric vehicles put a descent back into the pack.**
- **Brakes heat and fade on descents** turns the heat off; descents still wear the pads.

## Fuel, and what the engine drives

With **Fuel use follows engine load** on (the default), a vehicle with the full drivetrain model burns for what its engine does.
**Switch it off** for flat rates.

- **At an ordinary cruise it burns its author's rate.** Climbing, towing and soft ground burn more; an empty run on a road less.
  **Idling burns a quarter.**
- **Whatever the engine drives costs fuel and a little power** (the table below). A tanker's pump takes 10 kW.
- **You feel it most standing still**: an idling heavy truck with its air conditioner on burns a third to two-thirds more. On a road
  the same loads are a few per cent. **On a climb or in mud, switching loads off gets a little speed back.**
- **A worn drive belt slips under a heavy load**: the battery charges less and the engine cools less. Have the belt replaced.
- **Working vehicles burn by the work**: a drill rig drilling takes half its engine.
- **The Systems tab lists what the engine drives** (Operator and Engineer modes), biggest first. **The inspect pane says about how much
  fuel the vehicle burns a day.**

| What | When it works | What it takes |
| --- | --- | --- |
| **Alternator** | Always | A few tenths of a kW for the engine alone; about half a kW more for lights and a heater |
| **Air-conditioner compressor** | While the cab is cooled | Heavy truck: 2.6 kW holding a cool cab, up to 5.6 kW cooling a hot one; a car three-fifths of that |
| **Radiator fan** | When the engine runs hot | A lot at high revs, almost nothing at idle |
| **Air brakes' compressor** (heavy trucks) | While the air tops up after stops | About 1% of the engine |

### Refuelling from a chemfuel pipe

With **Vanilla Chemfuel Expanded**, park a vehicle against a chemfuel pipe and **switch its engine off**: it fills from the line's
tanks, **30 chemfuel an hour**, and a message says when it is full. **The depot bay** fills its own tank from a pipe touching it.

## Thin air in high country

**The higher a place, the thinner its air**, and an engine that breathes it has less to give. The world map's terrain tab shows each
tile's elevation.

| Height | No turbocharger | Turbocharged | Gas turbine |
| --- | --- | --- | --- |
| 500 m | 95% | All | 94% |
| 1,000 m | 89% | All | 89% |
| 1,500 m | 85% | All | 83% |
| 2,500 m | 75% | 89% | 74% |
| 4,000 m | 63% | 74% | 61% |

- **You only feel it where power holds the vehicle back**: a climb, mud, sand, a heavy tow. On a road it keeps its speed.
- **Trucks, modern tanks and locomotives have a turbocharger**; the HMMWV, M113, T-54 and BMP-1 do not. **Fitting one** gives the same
  hold.
- **The inspect pane says "The air is thin up here"** and how much power is left. Electric vehicles and other factions' are not
  affected.
- **Helicopters also need more power to hover**: [thin air and hot days](aircraft-and-sling-loads.md#thin-air-and-hot-days).

## Towing a trailer

Any land vehicle can tow a trailer such as the [Pintle flatbed](trailers.md#pintle-flatbed-trailer).

1. **Press Hitch a trailer** and pick one with its drawbar within 8 cells of the hitch; a colonist couples it. **Unhitch** lets it go. **Before you hitch, read the
   label beside the mouse**: it forecasts the tow on the ground where the vehicle stands (full speed, slowed, a crawl, too heavy)
   or says why it cannot hitch. Hills and mud on the way can make it worse.
2. **Load a hitched trailer as any vehicle**; haulers walk to it wherever it stands.
3. **Hitch first, then form the caravan.** A trailer that is not hitched never leaves with one. In the Form caravan window a hitched
   trailer is ticked with its vehicle, and its cargo room counts. It goes with its vehicle, cargo and all, and is set down behind
   it on arrival.

- **A towing vehicle takes a wider way round**, keeping off walls, fences and rock, and checks each route for its trailer. **If the
  trailer would still hit something, it stops and says so**: choose a more open way, or unhitch. **Vehicles that tow take a wider way
  round** (Towing settings, on) turns the wider way off.
- **The engine pulls the trailer and load too**: lower gears, more heat, more fuel. The trailer adds no grip. The inspect panel,
  Dashboard and Systems tab say what holds it back.
- **Only vehicles the drivetrain model works out can tow**, unless you turn on **Vehicles without the drivetrain model can tow**.
- **Anyone left in a towed vehicle travels with the convoy**: they eat, sleep and count with everyone else. They get down by
  themselves once the towing vehicle has stood on a map for about five hours.
- **A trailer's tyres wear like a vehicle's.** A **tyre set** and a constructor renew them; worn-through tyres can burst and damage
  the axles.
- **A towing or towed vehicle cannot be slung**, and **a set-up trailer or vehicle cannot be hitched**.
- **A trailer on wrecked gear can still be towed**, after a warning: the vehicle crawls at a quarter of its speed and the gear wears
  further. **Trailers on wrecked gear crawl** (Vehicle Systems settings, Cabs, camps and caravans; on) turns the crawl off.

## Recovering a stuck vehicle

1. **Fit the recovery winch** (the **Recovery** family in the fittings window) to a land vehicle.
2. **Park on firm ground and run the engine.** The winch runs on the battery (about 150 amps), and pulls up to 5,443 kg, but
   **never more than your vehicle holds on its brakes**. Deep mud and wrecked wheels make a pull far harder. A refusal says both
   figures.
3. **Press Winch something in** and pick a stuck, broken or empty vehicle within 12 cells, or **a wreck, a chunk of rock, a crashed
   ship's chunk or a carcass**. **Someone must be aboard.** It drags it a cell at a time and stops beside you. **Stop winching** ends it.
4. **Then tow it home**: with the winch fitted, **Hitch a trailer or vehicle** takes an ordinary land vehicle. **Undraft it first.**
   Up to 1.5 times your vehicle's weight is a fair tow; heavier goes slowly with a warning and wears brakes and clutch fast.

**Another faction's vehicle can be winched** when nobody is aboard and none of theirs stands armed nearby. **Claim it before
towing it home** ([other factions' vehicles](vehicle-damage-and-repairs.md#other-factions-vehicles)).

How it works underneath: [engines and drivetrain](../development/systems/engines-and-drivetrain.md),
[hitches and trailers](../development/systems/hitches-and-trailers.md).

## Different from vanilla

| With Vehicle Framework alone | Here |
| --- | --- |
| A loaded vehicle is as fast as an empty one | A load slows it on soft ground, and it may spin its wheels |
| Rain is only weather | Rain, snow and ice take grip, and open ground stays wet about ten hours after rain |
| A vehicle left in the wild is there when you come back | It is lost after a while, with a letter three days ahead |


# The fleet and the service yard

**Where your vehicles stand at home, how they get to the dyno bay without you driving each one, and the fleet board that lists them
all.** Part of D'thorga Framework. The buildings themselves (dyno bay, depot bay, fuel pump) are in [the vehicle
workshop](vehicle-workshop.md#the-workshop-buildings). [Back to vehicles on the road](vehicles-on-the-road.md).

## Read this first (gotchas)

- **What the owner has seen working** is listed on [Tested in game](tested-in-game.md#vehicles-on-the-road), for vehicles on the road.
- **Give somebody Drive work.** It starts off for everyone (the Work tab's **Drive** column). With nobody on it, vehicles that need
  the dyno bay wait where they are.
- **Fit a recovery winch to one sturdy truck** and leave it parked with nobody aboard: it tows what cannot drive to the bay.
- **A park or yard on a gravship's deck is not carried by a flight**: mark it again after landing.
- **Chain vehicles down before a gravship fights or lands badly**: a loose one slides and [can kill](#vehicles-aboard-a-gravship).
- **Before removing D'thorga Framework, delete every vehicle park and service yard.**

## The fleet board

**The fleet button** on the bottom bar lists every vehicle you own, wherever it is, grouped by place.

- **Each row** shows the vehicle, what it is doing, the one thing it most needs, its fuel and its worst part. A trailer sits under
  what pulls it; followers under their leader. A vehicle in an aircraft's hold or on a trailer's deck is listed too, as **aboard** it.
- **At the bottom**: vehicles lost on the world map, hulls waiting to be taken apart, and other factions' vehicles standing unguarded
  that you could claim. Depots are listed too.
- **Choose a row** (a click, or the arrow keys) and the pane shows where it is hurt, its faults and their causes, its regular driver
  and its newest logbook lines. **Enter** goes to it.
- **List or Board**, at the top right: the board shows the same vehicles as tiles, with lamps for the status and for what each needs, and
  bars for its fuel and its worst part. A trailer comes straight after what pulls it. On the board all four arrow keys move the choice, and
  the keys 1 to 9 choose one of the first nine tiles.
- **Only what needs attention** hides the rest.
- **A key for it**: Options, Keyboard, main tabs, "toggle fleet tab". None is set at first.

## Vehicle parks

**A vehicle park is a zone**: in the D'thorga tab's **Motor pool**, press **Vehicle park** and mark open ground. **Keep it one vehicle
deep beside a road**, so nothing is boxed in. Vehicles fill it from its south-west corner, with a gap between them.

## Trips to the dyno bay

**A land vehicle of yours that needs the dyno bay is taken there by itself**, repaired, and put away.

- **What goes**: a destroyed part to replace, a serious fault, or work only the dyno bay can do. **What sends a vehicle to a dyno bay**
  has three levels; routine servicing is done where the vehicle stands unless you choose "any repair".
- **Only when its parts are in the colony.** Otherwise it says which part it waits for.
- **The trip**: a colonist drives it into the bay's reach and gets out; mechanics and haulers do the rest.
- **Afterwards** it goes to a [service yard](#the-service-yard) with room, or its own depot bay; else a vehicle park; else a clear spot
  nearby.
- **Left alone**: a vehicle with anyone aboard, its engine on, set up for work, towing or towed, or on an errand. **Nothing sets off
  while enemies threaten the map.**
- **Aircraft, boats and trailers never go**: build a dyno bay beside the pad for aircraft.
- **The alert "Vehicles waiting for a dyno bay"** names each that should go and cannot, and why.
- **To keep one out**: on the fleet board, untick **Taken to a dyno bay when it needs one**. To stop them all: **Vehicles are taken to a
  dyno bay for repair by themselves**, under **Dyno bay trips**.

**A vehicle that cannot be driven is towed** by one of yours with the **recovery winch**, which drives back to where it stood after.
It never takes a wreck over one and a half times its own weight. **With no tow vehicle free, a light one is pushed by hand**, by one
or two colonists on firm ground, six at most on soft. A heavy one, or one whose wheels will not turn, stays, and says how many it
would take. The tow and the push each have a setting under **Dyno bay trips**.

## The service yard

**One place where vehicles are serviced, tuned, fuelled and parked**, so a fleet stops shuttling between a park and the dyno bay.

1. **Mark it beside a dyno bay**: in the **Motor pool**, press **Service yard** and drag ground touching one. A yard needs a dyno bay
   beside it.
2. **Its size is capped by its equipment.** A drag past the cap is cut to the nearest cells; **Expand service yard** grows it after you
   build more.

| Equipment beside the yard | Cells it allows |
| --- | --- |
| Each dyno bay | 80 |
| Each fuel pump | 40 more |
| Each inspection pit | 40 more |

**What it gives:**

- **Mechanics work its vehicles in 80% of the usual time** (70% on a vehicle's own depot bay pad).
- **Vehicles waiting for dyno work take turns where they stand**, one per dyno bay, the longest waiting first.
- **Its fuel pumps fill the yard's vehicles** one at a time, the emptiest first; a pump with a **charging cable** charges electric ones.
- **Bay trips go to a yard first**, and stay there unless the vehicle has a depot bay of its own. When every yard is full, the vehicle
  that has stood longest with nothing to do (an hour or more) is driven out.

**Run it from the fleet board**: the yard card shows who is on the dyno, who waits, and each pump's work, with **Move up**, **Take out
of yard** and **Go to the yard**. **Send to yard** on a vehicle outside has it driven in. **Both orders always go**, even with dyno
trips switched off.

- **Lose equipment and the yard keeps its cells**, but gives nothing until you make it smaller or build again.

How it works underneath: [stations, the yard and depots](../development/systems/stations-yard-and-depots.md).

## Vehicles aboard a gravship

**Needs Odyssey.** A vehicle parked on a gravship's deck is loose until your people chain it down.

1. **Park it wholly on the deck**, standing still, with nothing hitched to it.
2. **Select it and press Chain down.** Colonists with Construction work do it by hand. It costs only the work.
   **For all at once**, press **Chain down everything loose** on the pilot console.
3. **To use it again, press Unchain**: half the work. Until then it cannot drive, be towed, be lifted, take off or join a caravan. You can still
   load, repair, board and fire it.

**A loose vehicle slides when the ship is jolted**: by the game's own crash landing, near the thruster that dug in, and, with **Hard Burn**, by a hard
burn or a collision. It hits people and machines in its way with its full weight, and a wall, a door or another vehicle stops it.

- **Even a small car can kill.** **No wall breaks from one slide**, so the hull stays shut.
- **Park it against a wall**: it has no room to gather speed.
- **You are warned**: an alert names loose vehicles while a fight is on, and the launch window lists them. **Click the alert** to chain them all.
- **Hard Burn's bulkheads stay open on a vehicle** that stands in the doorway, so air escapes. Park clear.
- **To leave this out**: Options, Mod settings, D'thorga Framework's vehicle settings, **Dangers and raids**, "Loose vehicles slide on a ship's deck".

<!-- guide covers: PhobosFleetBoard at the-fleet-board -->

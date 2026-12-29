# The Hold tab

**Status (10 Dec 2026):** built whole in D'thorga Framework 0.584.0: the tab, unloading one vehicle at a time from any hold (ours and the
C-17's), and our hold's Load and Unload orders moved off the bar into it.

## What was asked

The owner, 10 Dec 2026, after a HEMTT carried in the C-17 Globemaster III seemed lost. It was in the C-17's hold all along, and came out
with the C-17's own **Unload cargo**. That hold showed only as one line in the inspect pane, never in the Cargo tab, and could be emptied
only all at once. The owner asked for a way to unload large cargo such as vehicles one at a time. On the question card the same day they
chose "a whole new Tab for this kind of purpose, because the Gizmos are becoming quite crowded". They also chose to move both of our hold's
bar buttons into it ("Move both"), and to leave the C-17's own buttons as their author made them ("Leave them"). They also asked whether a
held vehicle's weight counts: it does (below).

## What it does

- **A Hold tab** on every vehicle design with a hold, added at start-up (`VehicleSystems`): ours (`CompPhobosHold`: the Osprey, the
  C-27J), and any other mod's comp named by the design's airdrop extension (`holdComps`) or loadout (`heldMassComps`), read by name. Today
  that is the C-17's `CompC17Airlifter`, and the C-130's and C-295's `CompVehicleBay` (22 Dec 2026). It shows only for the player's vehicles.
- It lists each vehicle aboard: its picture, name, weight, fuel, condition and crew aboard, with an **Unload** button on each row. Across
  the top are **Unload all** and, for our own hold, **Load a vehicle** (which starts the same pick-a-vehicle-behind-the-ramp order the bar
  button gave). A refused button is greyed, with its reason beside it.
- **Unloading** (`VehicleHolds.PutOut`): the vehicle drives out behind the ramp, facing away, onto the nearest clear spot within 20 cells.
  Roofed ground will do, so a carrier in a hangar can unload; a slung load set down from the air still needs open sky. If no spot is
  found, the vehicle stays aboard and a message says so. **Never in the air, by any mod's flight** (Framework 0.854.1).
- **A trailer's deck** (Framework 0.905.0) uses the same tab in its own words. Its load goes up and comes down the ramps one at a time, and a
  greyed button gives the deck's own reasons ([the low loader](../vehicles/vehicle-low-loader.md)).
- **The lists** (Framework 0.905.0): the fleet board, a caravan's Vehicles tab and the list of upgrade queues show what a hold or a deck carries,
  as "aboard" its carrier.
- **The weight**: a held vehicle already counted. Our hold is a carried load (`IVehicleCarriedLoad`), and the C-17's hold is weighed
  through its loadout's `heldMassComps` (Framework 0.254.0), so a laden carrier cannot climb as high, and burns more where that brings it down. Vehicle Framework's "Mass
  carried" in the Cargo tab counts only the cargo itself, so the tab says the weight counts.
- The C-17's own buttons (Mode, Load inside, Unload cargo) are untouched. Its Unload cargo still empties everything at once, people and
  goods too.

## The four questions

- **What it lets the player do**: see what is in any vehicle hold in one place, and put out one vehicle while the rest stay aboard, for
  example a truck dropped at one stop and the next carried on.
- **What it stops them doing**: nothing. Our hold's orders moved from the bar to the tab; none were removed.
- **How it changes the way they do things**: loading and unloading our hold starts from the Hold tab rather than the bar, which loses two
  buttons.
- **What outside the thing itself notices**: nothing new, by choice. It is an order screen; the vehicles put out are ordinary vehicles on
  the map.

## Risk and setting

No setting (agent's grade: no risk). Nothing can be lost: a vehicle with no room stays aboard, and it is told.

## Other factions' vehicles

The tab shows only for the player's vehicles (it belongs to someone else otherwise), so a raider's carrier or one standing at a base shows
no tab. A captured carrier becomes the player's and shows it, with whatever it holds. The C-17's own rules for a destroyed hold are its
author's; ours puts the vehicles out beside the wreck, as before.

## For a next game

Nothing game-free here: it is RimWorld's inspect tab over Vehicle Framework's vehicles.

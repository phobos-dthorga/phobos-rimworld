# The charge reserve: batteries never flattened by surprise

**Status (9 Dec 2026):** built in D'thorga Framework 0.563.0 and D'thorga Vehicles 0.148.0; test row 2160. It applies the owner's shared
design rule of the same day, "Stored charge is never flattened by surprise" (phobos-modkit `rules/designs.md`).

## Why

The owner's V-22 Osprey was parked with its fridge, direction-finding set, radar and more switched on, and its battery ran flat: nothing
worked and the engine could not start. Load shedding existed already (cross-links G16), but only with the engine running and the alternator
failing; a parked vehicle's loads ran the battery down "by the player's choice", guarded only for the loads that opted in with
`startReserve` (the fuel heater and the camp lights).

## What it does

- **One rule, game-free**: `ChargeReserveRule` in D'thorga Framework's core (`src/PhobosFramework/Rules`, tests in
  `tests/PhobosFramework.Rules.Tests`). Given a reading, a floor worth keeping, a band above it and the loads' ranks, it says how many ranks
  are out: rank 1 at the top of the band, the last rank before the floor. Out stays out until the store charges back a margin past where it
  went out. It knows nothing of vehicles, so a building's battery, or another game, can use it as it is.
- **Vehicles**: every load with a `shedOrder` of 1 or more on the starting battery takes part, parked, or running with its generator
  lost. **While a grid or the running engine's working generator carries the loads, neither reserve holds anything** (Framework
  0.573.2, `ElectricsRule.SupplyCarries`): the battery is not running flat then, and a load put out on a cold reading had stayed out
  for good, since a full battery never reads as charging (the owner's C-17 in flight, 10 Dec 2026). A generator that cannot keep up
  is the alternator shedding's to answer. The reading is the
  starting power, and the floor the top of its "barely enough to start" stage (the same line `startReserve` uses); electrics with no starter
  that refuses a start read the charge against `reserveFloorCharge`. Camp loads on a house battery keep their own cut-off.
- **Shown and said**: the Systems tab reads "off to keep enough to start the engine" (or "off to keep the battery from running flat"), and
  the existing message names the loads once.
- **The player's order stands**: switching a held load on keeps it on until the reserve lets go, with a warning. Not saved: after a load
  the reserve may hold it again (agent's choice, erring toward the battery).
- **Life support**: a load marked `keepWhileAboard` (cabin oxygen) is never put out while anyone is aboard; a warning says so.

Figures, all authored (agent's proposals, the owner to set): band 0.3 of the starting power, recovery margin 0.05, floor charge 0.2.
Seven loads that had rank 0 but are not essential were given ranks (agent's choice): the Osprey's terrain radar and infrared jammer and the
C-27J's jammer (3, with the other avionics), the survey truck's array and console (3), and the survey truck's and drill rig's work lights (5).

## The four questions

- **Lets the player**: leave a vehicle parked with its gear on and come back to one that starts.
- **Stops them**: draining a vehicle flat by forgetting a switch, unless they order a load back on.
- **Changes how they play**: a long stay parked now quietly loses its comforts first; running the engine or fitting a house battery
  brings them back.
- **What outside notices**: the player, through the message and the Systems tab. Other factions' vehicles run no loads (their electrics
  are on the light tier), so the reserve does nothing on a raider's or a base's vehicle, and a captured one takes part once it is ours.

Risk: it lowers the risk of losing a vehicle to a flat battery, so it has no setting of its own.

## For a next game, and for buildings here

A caller needs a reading on any scale, a floor on the same scale and ranked loads: that is all `ChargeReserveRule` asks. Our RimWorld
buildings draw on the game's own power net, whose batteries are not ours to model; a building of ours with its own modelled battery
would call the rule the same way.

**Linked from [mail and data from anywhere](../mail-and-data/remote-mail-and-data.md#cross-links)** (14 Dec 2026, design only): X49: a device's charge follows the same rule, and it charges aboard a vehicle.

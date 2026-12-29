# How each system works now

Living pages, one a system, written fresh from the code and kept current by every change that alters the system. Why a system
is the way it is lives in its [decision log](../decisions/README.md) and in the [archived records](../archive/README.md).

- [Engines and drivetrains](engines-and-drivetrain.md) (23 Nov 2026): engine kinds, gears and the speed cap, loads, fuel,
  starting, failure, thin air and descents. Living; the pilot.
- [Flight](flight.md) (30 Dec 2026): our own flight over a map, hovering or on wings, coming down when hurt, attack runs, stores
  and the load screen, height as armour, chaff and flares, leaving and arriving, missions and coming home, cruising height,
  lift-off limits, the sling, refuelling on a journey, avionics, jamming and the aircraft in the fold. Living.
- [Vehicle damage](vehicle-damage.md) (23 Nov 2026): conditions, the Health tab, repairs, knock-outs, spall, glass, armour,
  fire, blasts and EMP. Living.
- [Upgrades and fittings](upgrades-and-fittings.md) (23 Nov 2026): fittings, tunes, part grades, families, upgrade trees and
  their prices, the dyno bay, parts and parts bills. Living.
- [Camping and life aboard](camping-and-life-aboard.md) (23 Nov 2026): accessories and the power budget, the camp, deck tents,
  bunks, driving through the night, caravan cooking, walk-in cabins, life aboard, hotboxing and the cab. Living.
- [Hitches and trailers](hitches-and-trailers.md) (23 Nov 2026): the hitch, couplings, chains, trailers and their set-up, towing
  on the map and the world map, the recovery winch and tow, and pushing by hand. Living.
- [Stations, yard and depots](stations-yard-and-depots.md) (23 Nov 2026): the motor pool's stations, depot bays, building
  upgrades, the service yard, bay trips, the park, the fleet board, the garage, depots, chutes and unloading bays. Living.
- [Gases and air](gases-and-air.md) (23 Nov 2026): the Framework's gas layer, carbon monoxide, fire smoke, masks, supplied oxygen
  and protective-gear lines. Living.
- [The health layer and care](health-layer.md) (23 Nov 2026): patients, condition danger, care choices, surgery bars, field care,
  lapsing treatments, lasting conditions and the radiation-dose door. Living.
- [Power, top-up and machines](power-and-machines.md) (23 Nov 2026): standby power, topping up, parts bills for buildings, the
  research tab, pipes and conduits beneath, linking like another building, building over, bulk holds. Living.
- [Framework services](framework-services.md) (23 Nov 2026): settings books, logging, long jobs and the loop watch, the
  Architect's sub-tabs, the mood file, drone recall, sound volume, pictures and bars, rules Defs and save helpers. Living.
- [Injuries and care](medical-injuries-and-care.md) (23 Nov 2026): D'thorga Medical's burns, burn shock, airways, eschar, smoke,
  carbon monoxide, fire heat, acid, caustic gas, emergency dosing, self-medication and triage with its tags. Living.
- [Medical equipment](medical-equipment.md) (23 Nov 2026): D'thorga Medical's bedside oxygen, the oxygen chain, the hyperbaric
  chamber, the burn unit bed, breathing devices, the nebuliser, surgery aids, the gas alarm and the safety shower. Living.
- [Radiation](medical-radiation.md) (23 Nov 2026): D'thorga Medical's dose in grays and its repair, radiation sickness, care and
  the presets, the doctor's estimate, medicines, worn shielding, fallout dust, late effects, Rimatomics' doses and the strike's
  dose. Living.
- [Farming](farming.md) (30 Dec 2026): D'thorga Farming's paddocks, the field run, the combine and its fronts, bins and the
  silo, crop classes, the Thane tractors, the plough, cultivators and drill, seed, field care and the soil, the wood chipper, the
  pulp vat, and the Agricultural Frame's hay. Living.
- [Chemistry](chemistry.md) (30 Dec 2026): D'thorga Chemistry's machines and their sums, the first chain, the oil stills, tanks
  and their leaks, a pipe for each good, the heated line and the invented substances. Living.
- [Radio links](radio-links.md) (8 Dec 2026): link budgets in dBm, the noise floor, modes and data speeds, the channel ledger,
  bands and radios, relays, satellites, jamming on links, and the two world scales. Living.
- [Radar and sensors](radar-and-sensors.md) (8 Dec 2026): the radar equation, radar sizes, station and carried radars, pictures
  and tracks, being heard, direction finding, the warning receiver, the transponder, searchlights and night sight. Living.
- [Factory Additions](factory.md) (24 Nov 2026): what D'thorga Factory Additions adds to VFE Factory: the belt switch, stuck
  belts, the output guard, bill repair, the fabrication bay's generated bills, the deep hopper, new bills and piped water. Living.
- [Patches](patches.md) (24 Nov 2026): D'thorga Patches' tie-ins by kind: fixes for other authors' faults, fixes our design
  needs, the aircraft in the fold, munitions at real weight, other additions and the IRBM strike. Living.
- [Medical save bridge](medical-save-bridge.md) (24 Nov 2026): D'thorga Medical's bridge for colonies saved before More Injuries
  or another mod that adds body parts: the gate, re-numbering, class upgrades, the wipe held, the report and the question. Living.

## The template

1. Title, then `**Status (date):**` in one line: what is built, and which test-list rows the owner has passed.
2. `## Read this first (gotchas)`, then `## What it does` (what a player meets, as mechanism) and `## How it works` (data
   flow in Mermaid, the per-tick and per-rare-tick path, where the numbers come from).
3. `## Code` (file, what it holds), `## Defs and XML` (each type linked to the reference site), `## Settings` (labels and
   defaults; link the settings reference), `## Saved data and removal`, `## Tie-ins`, `## Performance` (measured, with source).
4. `## Limits and known gaps`, `## Tests` (rule tests, Python tests, test-list rows), `## Why it is this way` (links only),
   ending with a **Records kept in place** line: the records still in `docs/development/` that cover part of this system.
5. No dated history and no "the owner said" outside the Status line and the decision log; real-world figures keep their
   sources, and authored values and simplifications say so.
6. Prose lines stay within 130 characters; table lines may run to 160.

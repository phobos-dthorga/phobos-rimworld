# Development and research

Contributor instructions, research, designs and records. Dated records keep their original scope; they don't promise current
behaviour, and each opens with its status. For using the mods, start at the [player guide](../player-guide/README.md).

**Every entry is one line** (`scripts/check-doc-index.py` refuses more): the record, its date, what it is, and its status.
**Built** or **partly built** means in a mod; the owner's verdicts are in the [test list](in-game-test-pass.md). **Record only** means
research or design with nothing built, and **living** means kept current by every change. Finished records are in [the archive](archive/README.md).

## Start here

- [Project direction](project-direction.md): intent, the owner's game, decisions with who made them, and open checks. Living.
- [Building, testing and deploying](building.md): every C# project, the gate, what runs on GitHub, deploying to the game. Living.
- [How the code is built](architecture.md) (23 Nov 2026): layers, ticks, tie-ins, saves and removal, settings, tests. Living.
- [How each system works now](systems/README.md) (23 Nov 2026): living pages written from the code, and their template. Living.
- [Decision logs](decisions/README.md) (23 Nov 2026): every decision of a system, one row each, with who made it. Living.
- [Every setting of every mod](settings-reference.md) (23 Nov 2026): generated from the code and language files; for contributors. Living.
- [The modders' reference site](reference-site.md) (23 Nov 2026): the DocFX site of the Framework's types, with XML examples; published; built by the gate.
- [Analysis tooling](analysis-tooling.md) (7 Nov 2026): the tools for logs, saves, Defs, assemblies and the Workshop. Living.
- [Writing READMEs and in-game text](player-language.md): plain words for players with no radio, engineering or coding knowledge. Living.

## Status and trackers

- [Outstanding work](outstanding-work.md) (from 7 Nov 2026): every open item, the owner's decision and its status; done rows at the end. Living.
- [In-game test pass](in-game-test-pass.md) (from 8 Nov 2026): the checks for the owner's next session, and what passes. Living.
- [Seen-in-play checks](seen-in-play-checks.md) (18 Nov 2026): figures, order, parts and staleness for test notes. Built.
- [Test automation](test-automation.md) (25 and 26 Nov 2026): checks, saved histories and figures as evidence. Built.
- [Gate and CI improvements](gate-improvements.md) (13 Dec 2026): why CI failed after the gate passed, what reaches play, 12 checks. First batch built.
- [Patches for other authors' faults](temporary-patches.md) (10 Nov 2026): each such patch, temporary or permanent, and how to retire it. Living.
- [Where our mods keep the clock](storyteller-timers.md) (29 Dec 2026): 32 timers a storyteller could own. Six cards answered, list `st`; none built.
- [Tie-ins with other mods](tie-in-register.md) (13 Nov 2026): every tie-in folder and C# tie-in, by our mod. Living.
- [Other authors' mods and where their source is](third-party-sources.md) (22 Dec 2026): most used first, with licences; generated. Living.

## D'thorga Framework (core)

- [Gases and air](systems/gases-and-air.md) (23 Nov 2026): how room gases, masks, supplied oxygen and gear lines work now. Living.
- [Power, top-up and machines](systems/power-and-machines.md) (23 Nov 2026): how standby power, topping up, bills, research and pipes beneath work now. Living.
- [Framework services](systems/framework-services.md) (23 Nov 2026): how settings, logging, the loop watch, sub-tabs, recall and the rest work now. Living.
- [The health layer and care](systems/health-layer.md) (23 Nov 2026): how patients, condition danger, care choices and field care work now. Living.
- [A setup wizard on first load](first-load-setup-wizard.md) (9 Nov 2026): introduces our mods and sets them up. Round two, 10 Dec (0.571.0).
- [The news window](mod-news.md) (11 Dec 2026): a mod's big news on the main menu once, an archive, open to every modder in XML; NW1 to NW9. Built (0.610.0).
- [The welcome kit](welcome-kit.md) (14 Dec 2026): News, setup cards, a new colony's page and first steps, kept current by script. Built, with a modders' guide.
- [The in-game guide](in-game-guide.md) (15 Dec 2026): our player guide inside RimWorld, opened from a selected thing; IG1-IG21. Slices 1, 5 and 6 built.
- [Fewer buttons on the bar](gizmo-crowding.md) (15 Dec 2026): our gizmos folded into family folders, reasons in view; GB1-GB8. GB7 built; the rest waits.
- [The colony gazette](colony-gazette.md) (11 Dec 2026): newspapers from what really happened, GZ1 to GZ31. Slices 1 to 4b built.
- [Alternate looks](alternate-looks.md) (19 Nov 2026): good unused pictures as choosable looks; skins and customisation. Record only.
- [Readable colours](readable-colours.md) (7 Dec 2026): the contrast rule (WCAG 2.2) and five paper standards held to it; RC1 to RC5. RC1 to RC4 built.

## Vehicles

- [The vehicle standard](vehicle-standard.md) (27 Nov 2026): what each kind shows on Systems, Fittings and Health; VS1 to VS12. Partly built.
### Systems and health

- [Vehicle systems](vehicle-systems-design.md) (8 Nov 2026): the schema-driven service for electrical, coolant, oil and more. Built.
- [How our vehicle features look](vehicle-presentation-design.md) (11 Nov 2026): the diagnosis report, fleet board, icons and graphs. Partly built.
- [A live systems schematic](vehicle-schematic.md) (28 Nov 2026): a page of pipes and cutaways, SC1 to SC12, with a mock-up. Partly built.
- [Vehicle damage](systems/vehicle-damage.md) (23 Nov 2026): how vehicles are hurt, knocked out, burned and mended now. Living.

### Power, drivetrain and aircraft

- [Engines and drivetrains](systems/engines-and-drivetrain.md) (23 Nov 2026): how engines, gears, loads and fuel work now. Living.
- [Flight](systems/flight.md) (23 Nov 2026): how aircraft fly, lift, refuel, see, dodge and jam now. Living.
- [Attack runs and sorties](aircraft-attack-runs.md) (23 Dec 2026): a run for each kind of weapon, the sortie, shoot-downs; AR1 to AR48. All built but ar-s6.
- [The F-35B Lightning II](vehicle-f35b.md) (23 Dec 2026): our multirole jet, the hub; JT1 to JT32, MV11. s1 to s6 built, her body waits for a pick.
- [The F-35B's weapons and stores](vehicle-f35b-stores.md) (23 Dec 2026): stations, stores, nuclear bomb, load screen; JW1 to JW30. f35-s3 built, pictures wait.
- [The F-35B's signature and sensors](vehicle-f35b-signature-sensors.md) (23 Dec 2026): JS1 to JS24. All built but JS20 to JS23, which have a go.
- [The F-35B against aircraft](vehicle-f35b-air-to-air.md) (23 Dec 2026): who she fights, how a meeting is settled; JA1 to JA14. Designed, not built.
- [Keeping the F-35B](vehicle-f35b-keeping.md) (23 Dec 2026): pad, ramp, shelter, upkeep, skin, pilot, wreck, buying; JK1 to JK24. JK15, 19, 21, 23 built.
- [Parachute airdrops](airdrop.md) (25 Nov 2026): people, cargo and vehicles by parachute on the wind; the vehicle hold; the C-17's study.
- [Aeroplanes that fly like aeroplanes](aeroplane-flight.md) (29 Dec 2026): turns, circles, take-off, landing, busy strips; PF1 to PF13. All four slices built.
- [Bombs from the ramp](ramp-bombs.md) (29 Dec 2026): the C-27J drops the M121, BLU-82 and MOAB, rows, fire and drums; RB1 to RB34. All built but rb-s4.2.
- [The C-27J Spartan](vehicle-c27j.md) (26 Nov 2026): our first aeroplane: a vehicle hold, drops, LAPES and its fits. Built (Vehicles 0.123.0 to 0.128.0).
- [Protection for our aircraft](aircraft-protection.md) (29 Dec 2026): armour, safer tanks, height as armour; GP1 to GP26. Partly built.
- [The AC-130U Spooky II](vehicle-ac130u.md) (29 Dec 2026): our own gunship; GS1 to GS36. Flies unarmed (Vehicles 0.193.0); guns next.
- [Working boats](working-boats.md) (3 Dec 2026): waves, salvage, passage, harbours, a large workboat. Slice 1 built; the rest design.
- [Working boats, rest of slice 2a hand-off](working-boats-2a-rest-handoff.md) (10 Dec 2026): WB51, WB4, WB5, WB9, WB12, WB24, WB52. Not started.
- [Buildings that turn, second sweep](buildings-turn-2026-12-17.md) (17 Dec 2026): 43 more turn; 33 wait, most on a card.
- [Air zones hand-off](air-zones-handoff.md) (15 Dec 2026): after zones and enemy bluffs; codebooks and numbers stations wait for the owner's go.
- [The world map and the cab](vehicle-world-map-design.md) (8 Nov 2026): caravans, cab climate, booster packs, ground and cab moods. Built.
- [Real figures for named vehicles](vehicle-real-figures-design.md) (8 Nov 2026): power, weights, gearboxes; class by empty mass; helicopters' weights. Built.

### Upgrades and cross-links

- [Upgrades and fittings](systems/upgrades-and-fittings.md) (23 Nov 2026): how fittings, tunes, grades, trees and parts work now. Living.
- [Vehicle upgrades, round two](vehicle-upgrades-round-two.md) (11 Nov 2026): every vehicle's tree, signature features, shared families. Partly built.
- [Vehicle cross-links](vehicle-crosslinks.md) (9 to 13 Nov 2026): three rounds of links between systems, crew, weather and damage. Built, bar engine braking.
- [Thin air, turbines, aircraft fuel](vehicle-altitude-and-turbines.md) (18 Nov 2026): altitude, turbine gaps, fuel by flight phase.

### Utility vehicles, stations and trailers

- [Utility vehicles](utility-vehicles-design.md) (8 Nov 2026): the family's hub: principles, parts model, catalogue, art plan, a link to each vehicle. Built.
- [The bulk tanker](vehicle-bulk-tanker.md) (8 Nov 2026): the Ullage tanker's design, fluids, compartments and bulk buying. Built.
- [The survey truck](vehicle-survey-truck.md) (9 Nov 2026): a ground-penetrating scanner on wheels. Built; its boom owner-tested.
- [The mobile drill rig](vehicle-drill-rig.md) (9 Nov 2026): drills the game's deep resource grid at its own rates. Built.
- [The tipper hauler](vehicle-tipper-hauler.md) (9 Nov 2026): a high-capacity body and one tip job. Built.
- [Militarised service vehicles](vehicle-militarised-service-vehicles.md) (19 Nov 2026): armour kits, guns and smoke for the trucks. Partly built.
- [The mobile generator set](vehicle-generator-set.md) (9 Nov 2026): the Busbar, feeding a camp's grid when parked. Built; size and look owner-tested.
- [Stations, yard and depots](systems/stations-yard-and-depots.md) (23 Nov 2026): how stations, the yard, bay trips, depots and the garage work now. Living.
- [Working trailers](vehicle-trailers.md) (13 Nov 2026): the shared base, the bowsers and a catalogue of nineteen trailers. Partly built.
- [Hitches and trailers](systems/hitches-and-trailers.md) (23 Nov 2026): how hitching, couplings, trailers, towing and recovery work now. Living.
- [The field kitchen trailer](vehicle-field-kitchen.md) (13 Nov 2026): Billy, the owner's kitchen on wheels. Built; enemy bases and locker not.
- [The prisoner transport trailer](vehicle-prisoner-transport.md) (13 Nov 2026): Stockade, the owner's cage trailer. Record only.
- [Camping and life aboard](systems/camping-and-life-aboard.md) (23 Nov 2026): how camps, berths, cabins, the cab and life aboard work now. Living.
- [Crew machines](vehicle-crew-machines.md) (23 Nov 2026): sleep and medical machines on vehicles, CM1 to CM5. Partly built.
- [Nutrient paste on vehicles](vehicle-nutrient-paste.md) (23 Nov 2026): paste in tanks, on pipes, on the road, NP1 to NP5. Built (Framework 0.273.0).

### Farming

- [Farming](systems/farming.md) (24 Nov 2026): how paddocks, the combine, bins, tractors, implements and seed work now. Living.
- [Farm machines](farming-machines.md) (19 Nov 2026): D'thorga Farming's hub: every machine and its figures. Batches one and two built.
- [Farms on other tiles](farming-remote-farms.md) (19 Nov 2026): a ledger farm the player can open and watch; 29 hazards. Record only.
- [Soil rules](farming-soil.md) (19 Nov 2026): field care is built (Farming 0.9.0); Realistic, weeds and moisture are records.
- [Farming batch one](farming-batch-one.md) (19 Nov 2026): build design for paddocks, combine, chaser bin, bins; art plan. Built: Farming 0.1.0 to 0.3.3.
- [Farming batch two](farming-batch-two.md) (20 Nov 2026): tractors, the linkage, plough, cultivator, drill and seed. Built (Farming 0.4.0 to 0.7.1).
- [Farm production](farming-production.md) (3 Dec 2026): the mill, the oil press, feed and our own crops, FP1 to FP17. Design only.

### Submarines and long range

- [The submersibles framework](submarine-framework.md) (9 Nov 2026): diving, the reserve, and what still reaches a hull. Built.
- [The strategic submarine](strategic-submarine.md) (15 Dec 2026): a missile boat with rooms that close; hub, SB1-SB74. Being built.
- [Rooms that close](rooms-that-close.md) (15 Dec 2026): rooms held as a ledger off any map, RL1 to RL11. Built: the Osprey's cabin closes.
- [Her hull and her rooms](strategic-submarine-hull.md) (16 Dec 2026): the submarine's Part B, SH1-SH29. Built: plan, rooms, berth, her quiet.
- [Other factions' boats](strategic-submarine-other-boats.md) (20 Dec 2026): the submarine's Part J, OB1-OB14. Who keeps one and her berth built.
- [Her plant, air, water and food](strategic-submarine-plant.md) (16 Dec 2026): the submarine's Parts C and D, SP1-SP20. Built.
- [Her tubes, our missile and a missile defence](strategic-submarine-tubes.md) (17 Dec 2026): Part H and SB62, TB1-TB27. Built.
- [Her yard: building her, keeping her, and the tools](strategic-submarine-yard.md) (17 Dec 2026): Part L, YD1-YD34. Built; pictures of her stages to come.
- [Buying her whole](strategic-submarine-order.md) (29 Dec 2026): Part M, SO1-SO29: one bought or ordered. s1 to s4 built; s5 a sketch; three cards wait.
- [Her people](strategic-submarine-people.md) (18 Dec 2026): the submarine's Part E, PE1-PE36: watches, comforts, daylight, mail, sickness. Built.
- [Loss, escape and raising her](strategic-submarine-loss.md) (18 Dec 2026): Part K, LS1-LS34: loss, escape, rescue, the wreck. LS1-LS9 built, the rest not.
- [What the world makes of her](strategic-submarine-world.md) (18 Dec 2026): WM1-WM38. All built: knowledge, deterrence, treaties, water, ports, strikes.
- [Depth, being found and being hit](submarine-finding-and-depth.md) (15 Dec 2026): Part F: depth ladder, finding by sums. Built.
- [Signals and knowing where she is](submarine-signals.md) (15 Dec 2026): Part G: VLF, ELF, her fix; VL1 to VL20. Slices 1 to 3 built; the rest on cards.
- [Places that sleep](places-that-sleep.md) (16 Dec 2026): far camps and second maps rest or sleep; PS1-PS16. Slices 1 and 2 built (rest, settling up).
- [Walk-in machines and a generator hall](walk-in-machines.md) (15 Dec 2026): machines you walk into, the generator hall first. Built (Framework 0.723.0).
- [The Seabed Crawler](vehicle-seabed-crawler.md) (10 Nov 2026): Fathom, the research submarine: upgrades, sonar, labs and its picture. Built.
- [Striking another map](cross-map-strikes.md) (11 Nov 2026): DMS Expedition's lost shells and rules for our cross-map weapons. Record only.
- [Air-defence tie-ins](air-defence-tie-ins.md) (13 Nov 2026): IRBM's and The Dead Man's Switch's radars against our aircraft. Partly built.
- [Unique military vehicles and submarines](military-vehicles-research.md) (9 Nov 2026): real vehicles no mod covers yet. Record only.
- [Railcars](vehicle-railcars.md) (22 Nov 2026): a loadout for Trains of the Rim's wagons, so they can take fittings. Set aside by the owner; nothing built.
- [Modern military aircraft and vehicles](modern-military-vehicles.md) (18 Nov 2026): the Osprey, armed candidates, crewless fits. Record only.
- [The V-22 Osprey](vehicle-osprey.md) (18 Nov 2026): our first aircraft: figures, parts, guns, upgrades, art plan. Built, and flown by the owner.

### Tie-ins and contracts

- [Soft-dependency cross-links](soft-dependency-crosslinks.md) (13 Nov 2026): new tie-ins with mods on the owner's list, SD1 to SD47. Partly built.
- [Vehicles at Work](vehicles-at-work-tie-ins.md) (19 Nov 2026): what we gain from it and learn from it, VW1 to VW7. VW1 to VW3 built; two faults fixed.
- [The authors' override contract](vehicle-author-overrides.md) (13 Nov 2026): what another author can set for their vehicles. Record only.
- [Hard Burn: what it means for us](hard-burn-review-2026-12-29.md) (29 Dec 2026): HB1 to HB16, list `hb`; hb-s1 to hb-s4 done, no card waits.
- [Things in orbit](things-in-orbit.md) (29 Dec 2026): one list for our radar and missile (RD33, RD34); TO1 to TO18. Built.
- [Secured aboard](secured-aboard.md) (29 Dec 2026): chains for vehicles on a ship, and machines that feel a hit; SA1 to SA18. Built.
- [potemkinvillager's updates](potemkinvillager-updates-2026-12-29.md) (29 Dec 2026): PV1 to PV9; PV9 open. Four cards answered; list `pv` built.
- [New mods since 23 Nov](new-mods-review-2026-12-07.md) (7 Dec 2026): checks on 20 new mods, six faults of ours (NF1 to NF6), tie-ins NM1 to NM16. Record only.
- [VehicleRaid Framework tie-in](vehicleraid-tie-in.md) (8 Dec 2026): VehicleRaid with our radar, towns and radios (NM15). VR1-VR15 built but VR8.
- [Altered Carbon 2 tie-ins](altered-carbon-tie-ins.md) (27 Dec 2026): minds on our links, bodies as machines; SV1 to SV83. Checks done, six picks to plan.
- [Altered Carbon 2: the plans](altered-carbon-plans.md) (28 Dec 2026): the owner's picks, slice by slice; SV84 to SV138. Five have a go, none is built.
- [D'thorga Genomes](genomes.md) (29 Dec 2026): a new mod: genomes read, kept, sent and written, and a House's line. Design only; checks done, cards answered.
- [Raiders' and other people's radios](npc-radios.md) (8 Dec 2026): raids' nets from their towns, and our jamming. NR1-NR3, NR5 built.
- [NPC radio uses and evidence](npc-radio-uses-and-evidence.md) (8 Dec 2026): roles, cross-mod uses and visible consequences. The trader call built.
- [Trade price mods](trade-price-mods.md) (8 and 17 Dec 2026): price and stock mods, their order, where EC8 and EC9 go. Research only.
- [VTE banking study](vte-banking-study.md) (8 Dec 2026): accounts, loans, contracts and wanted notices for MD17/MD18. Research only.

### Research and figures

- [Vehicle Framework mechanics](vehicle-framework-mechanics.md) (8 Nov 2026): its parts, ticking, fuel, settings and saves, from source. Research.
- [Vehicle simulation references](vehicle-references.md) (8 Nov 2026): the study library behind the vehicle designs. Research.
- [World elevation and descents](world-elevation-and-descents.md) (18 Nov 2026): tile heights measured; descents, altitude, radio line of sight. Research.
- [Animating our vehicles](vehicle-animation-research.md) (9 Nov 2026): what can move, and where motion helps. Partly built; the boom owner-tested.
- [Emergent play around the vehicles](vehicle-emergent-play.md) (20 Nov 2026): where unplanned stories could come from; three audits, EM1 to EM45. Partly built.
- [The road paver](vehicle-road-paver.md) (17 Dec 2026): an asphalt paver for Rails and Roads' road crews on the world map. Design only.
- [The Fossor excavator](vehicle-excavator.md) (18 Dec 2026): quarrying, digging, demolition and earthworks. F0 to F4 and its sounds built.
- [The low loader trailer](vehicle-low-loader.md) (19 Dec 2026): carries the Fossor held off the map, so its tracks wear nothing. Its Framework half is built.
- [Working machines' shared systems](vehicle-working-machines.md) (18 Dec 2026): hydraulics, tool wear, balance, tracks. All but tracks built (0.784.0).
- [Weight on the move](vehicle-weight-and-movement.md) (18 Dec 2026): a study of Vehicle Physics, and load, grip and corners felt on the grid. Design only.

## D'thorga Medical

Five mods until 7 November 2026; each record keeps its own mod's name and scope.

- [Injuries and care](systems/medical-injuries-and-care.md) (23 Nov 2026): how burns, smoke, caustic gas, dosing and triage work now. Living.
- [Medical equipment](systems/medical-equipment.md) (23 Nov 2026): how the oxygen, beds, devices, alarm and showers work now. Living.
- [Radiation](systems/medical-radiation.md) (23 Nov 2026): how the dose, radiation sickness, care, late effects, dust and Rimatomics' doses work now. Living.
- [Medical save bridge, how it works](systems/medical-save-bridge.md) (24 Nov 2026): the bridge for colonies saved before More Injuries, now. Living.
- [Medical save bridge](archive/medical-save-bridge.md) (3 Nov 2026): why adding More Injuries beside MSE2 wiped wounds, and the bridge. Archived.
- [Ventilation and hydrogen](ventilation-and-hydrogen.md) (7 Nov 2026): the electrolyser's hydrogen, vents, and workstation gases. Record only.
- [Vaccines and prevention](vaccines-and-prevention.md) (7 Nov 2026): doctors preventing disease in healthy pawns. Record only.
- [Medical care, round two](medical-care-round-two.md) (27 Nov 2026): pain strength, disease classes, animals, a vaccine. Slices 1 to 3 and 5 built; 4 waits.
- [Fire, smoke and bad air](fire-smoke-and-bad-air.md) (2 Dec 2026): keeping out of smoke, starving fires, flare-ups, animals, parking. Built Framework 0.405.0.

## New ground

- [D'thorga Chemistry](chemistry.md) (3 Dec 2026): lime and urea, plumes in the ground, clean-up, CH1 to CH39. Slice 1 built (0.1.0); later slices wait.
- [The fine chemicals works](chemistry-fine-chemicals.md) (24 Dec 2026): neutroamine, the medicines and dealings with them, FC1 to FC62. fc-s1 built.
- [Huge machines and process machinery](huge-machines-and-process-machinery.md) (30 Dec 2026): Huge pictures, heat, cell hall, furnaces: HM1-HM74. Design only.
- [Fractional distillation](fractional-distillation.md) (13 Dec 2026): crude oil's cuts for rocket fuel, gas, asphalt and hydrogen. FD1 to FD4 built.
- [The tank farm](tank-farm.md) (16 Dec 2026): Chemistry's tanks, cold sphere and bulk silo. TF1 to TF8 built; plants join pipes at any edge.
- [Building systems](building-systems.md) (3 Dec 2026): works with parts, heat and real reactions. Built (Framework 0.438.0, Chemistry 0.1.0).
- [One systems model for vehicles and buildings](machine-systems.md) (11 Dec 2026): MS1-MS20. Built, but the measuring (ms-s6) and two sketches.
- [Damage marks](damage-marks.md) (17 Dec 2026): one damage-mark model for buildings and vehicles. Batches 1 to 3 built; batch 4 (machine parts) waits.
- [The weather station](weather-station.md) (3 Dec 2026): forecasts with honest odds, frost warnings, WX1 to WX17. Slice 1 and WX6 built.
- [Listening to the ground](ground-listening.md) (5 Dec 2026): seismographs; insects heard digging, far bombs felt, GL1 to GL15. Design only.

## D'thorga Patches

- [Patches](systems/patches.md) (24 Nov 2026): how each tie-in patch works now, temporary and permanent, by kind. Living.
- [Nuclear strikes, vehicles and people](nuclear-strike-effects.md) (22 Nov 2026): vehicles in a strike; the real effects; NK1 to NK27. Partly built.
- [A nuclear burst's pulse and sky](nuclear-pulse-and-radio.md) (7 Dec 2026): radios, towns, mail, data out a while; PU1-PU20. Sky, map, world built.
- [Fallout in the ground](ground-fallout.md) (29 Nov 2026): fallout with a place, downwind and patchy, fading slowly. Slice 1 built; the rest proposed.

## Factory Additions and Water Tap

- [Factory Additions](systems/factory.md) (24 Nov 2026): how belts, the output guard, bill repair, generated bills and piped water work now. Living.
- [Universal hoppers](universal-hoppers.md) (17 Nov 2026): who reads a hopper, the bulk bunker, belts to vehicles, UH1 to UH16. Partly built.
- [Water tap](water-tap.md) (4 Nov 2026): Dubs Bad Hygiene's bottles and water quality, and the split-stack fix. Built.

## Radio

- [D'thorga Radio Framework: design](radio-framework-design.md) (18 Oct 2026): the owner's design, a snapshot of the living doc. Phase 1 built.
- [Radio links](systems/radio-links.md) (8 Dec 2026): how link budgets, modes, data, the ledger, relays, satellites and jamming work now. Living.
- [Radar and sensors](systems/radar-and-sensors.md) (8 Dec 2026): how radars, pictures, direction finding, warning and light work now. Living.
- [Radio reference checks](radio-reference-checks.md) (18 Oct 2026): each reference figure checked against its source. Research.
- [Autonomous vehicles by radio](autonomous-vehicles.md) (24 Nov 2026): crewless trucks driven and traded for by radio. Every step built.
- [Autonomous aircraft](autonomous-aircraft.md) (8 Dec 2026): crewless missions by radio, radar and direction finding, UA1-UA40. Mostly built.
- [Signal delay](signal-delay.md) (14 Dec 2026): light and frame time on every link, LT1-LT8. LT1-LT3, LT5, LT7 built; LT8 (other planets) not designed.
- [Airmanship](airmanship.md) (14 Dec 2026): crews who act on cold fuel, glide in, relight low down and call Mayday, AM1-AM11. All built.
- [World travel speeds](world-travel-speeds.md) (9 Dec 2026): land vehicles and boats at real speeds by road, ground, grade and load, WT1-WT9. Record only.
- [The fleet on the air](radio-fleet-ideas.md) (1 Dec 2026): ideas after trading by radio (beacons, eavesdropping, convoys, route advice). Ideas only.
- [Radio visuals](radio-visuals.md) (23 Nov 2026): twenty ways to show the link budget as pictures; coverage, ray line and side view built. Partly built.
- [Radio advice and relays](radio-advice-and-relays.md) (26 Nov 2026): advice by radio, the Elmer, other factions' doctors, relays. Partly built.
- [Radio cover on the world map](radio-world-coverage.md) (27 Nov 2026): high ground between tiles blocks signal; cover pictures, owner's cards. Partly built.
- [HF: the radio's Phase 2](radio-hf.md) (27 Nov 2026): skywave, NVIS, band conditions and kit. Slices 1 and 2 built (0.62.0, 0.64.0).
- [The radio's upgrades, reassessed](radio-upgrades-review.md) (3 Dec 2026): 34 upgrades. All six slices built (to 0.194.0); RU24 and RU32-RU34 left.
- [A generator that works where it is carried](rtg-carried.md) (15 Dec 2026): RTGs in vehicles, at masts, in caravans; RC1-RC24. Built but for RC16.
- [Way-finding](way-finding.md) (15 Dec 2026): convoys and aircraft lose time in the dark with nothing to steer by; a mast beacon; WF1-WF12. Slices 1, 2 built.
- [Radio stations](radio-stations.md) (24 Nov 2026): the radio desk, a radio terminal and amplifier, and upgrades. Partly built.
- [Radio ties with other mods' things](radio-ties-with-other-mods.md) (27 Nov 2026): radio-like things in other mods, RT1 to RT18. RT9, and RT4 in part, built.
- [Electronic warfare](electronic-warfare.md) (27 Nov 2026): jamming as radio noise for every aircraft and vehicle, EW1 to EW25. Slices 1 to 4 built.
- [Every machine is radio noise](radio-machine-noise.md) (30 Nov 2026): machine, engine and storm noise on the radio; most parts built.
- [The over-the-horizon radar](radio-over-the-horizon.md) (4 Dec 2026): two far sites that see 17 to 100 tiles off; OH1 to OH16. Slices 1 to 4 built.
- [World lines](world-lines.md) (22 Dec 2026): one kit for all that is laid across the world map; WL1 to WL29. Slices 1 to 5 and 8 built.
- [Radar and air defence](radar-and-air-defence.md) (28 Nov 2026): radar, our own SAM sites, countermeasures, RD1 to RD36. Slices 1 to 4 built.
- [Air defence zones and identification](air-zones-and-identification.md) (15 Dec 2026): zones and enemy bluffs built; codebooks designed.
- [Numbers stations](numbers-stations.md) (15 Dec 2026): factions' HF numbers broadcasts, logs, pads, your own station; NS1 to NS10. Design.
- [Signals intelligence](signals-intelligence.md) (29 Dec 2026): keeping, reading and using what is heard; SI1 to SI63. `si-nf-s1` to `si-s4` built.
- [The traffic ledger](signals-intelligence-ledger.md) (30 Dec 2026): slice `si-s1`, who sends what over the air; SI1, SI2, SI35. Built.
- [Intercept files](signals-intelligence-files.md) (30 Dec 2026): slice `si-s2`, what your radios overhear; raiders' radios. Built.
- [The intercept desk](signals-intelligence-desk.md) (30 Dec 2026): slice `si-s3`, the listening watch, busy and silent nets, numbers stations. Built.
- [Where they send from](signals-intelligence-places.md) (30 Dec 2026): slice `si-s4`, bearings crossed, satellites that follow up, fox hunts. Built.
- [The analyser bench in the wider world](analyser-bench.md) (29 Nov 2026): the Crawler's lab part made, sold and used in colonies and vehicles. Design.
- [Life on the air](radio-life-on-the-air.md) (28 Nov 2026): colonists who talk and act on the radio by themselves, RN1 to RN43; slices 1 to 6 built.
- [Everyday radio and the radar on the net](radio-everyday-and-radar.md) (1 Dec 2026): RE1 to RE17, RR1 to RR12; built save RR4; RE1 to RE6 recorded.
- [Meteor scatter](radio-meteor-scatter.md) (13 Dec 2026): VHF off meteor trails, the world's showers; MS1 to MS3 built (0.455.0), MS4 and MS5 wait.
- [Sharing a relay mast](relay-mast-sharing.md) (6 Dec 2026): a second relay radio and a busy mast's costs. Built (Radio 0.250.0), bar Strengthen the mast.
- [The UI kit, and a third code tidy](ui-kit-2026-12-06.md) (6 Dec 2026): the kit opened to modders, every screen on it.
- [Three frameworks to gather](frameworks-to-gather-2026-12-06.md) (6 Dec 2026): map kit, emitters, vehicle devices; GAT1 to GAT14. Built but GAT14, a design.
- [Radio from a home in orbit](radio-from-orbit.md) (6 Dec 2026): mail from orbit, live ionosphere, circling home; OH1-OH10. Built but OH7 and OH8.
- [Satellites and computers: the round](satellites-and-computers-2026-12-10.md) (10 Dec 2026): both rounds of cards, one build order. Most slices built.
- [Recon satellites](recon-satellites.md) (10 Dec 2026): pictures as files down a real link; RS1 to RS24. Built to the dazzler (Radio 0.416.0).
- [The satellite kit](satellite-kit.md) (10 Dec 2026): the orbit core in the Framework, open to modders; SK1 to SK14, all built; names promised.
- [Launch control](launch-control.md) (20 Dec 2026): one screen for every launcher; LC1 to LC86. Built: `lc-s1` to `lc-s7`, `lc-s9` to `lc-s11`.
- [One notice layer for all](notices.md) (13 Dec 2026): one way to tell the player, loudness per kind on Senders; NT1 to NT8. NT1 to NT6 built (0.646.0).
- [The computers kit, and heat for any machine](computers-kit.md) (10 Dec 2026): CK1 to CK39, MH1 to MH8. Built to shared work (Framework 0.659.0).
- [The game running itself](game-runs.md) (6 Dec 2026): start-up checks, screen pictures and speed, overnight; GR1 to GR8. GR1 to GR4 built.
- [Radio on the go](radio-on-the-go.md) (1 Dec 2026): hand-held calls while working, and one route for every call. Built (0.135.0, 0.141.0), bar OG11.
- [Data over the radio](radio-data-links.md) (3 Dec 2026): speeds, satellites, microwave, joint research (DL1 to DL81). Built: slices 1 to 7, J1-J5.
- [The hydrogen line](radio-hydrogen-line.md) (3 Dec 2026): radio astronomy, HL1 to HL20. Built, a telescope in orbit too (0.185.0).
- [Radio mail](radio-mail.md) (4 Dec 2026): inbox, postmarks, mail that waits and crosses by HF. All six slices built (0.197.0), but ML24.
- [Mail and data from anywhere](remote-mail-and-data.md) (14 Dec 2026): networked desk, patient records, far devices; RMD1-29, X1-53. Slice 1 built (0.467.0).
- [A laptop, a pocket terminal and a phone](radio-pocket-computers.md) (4 Dec 2026): mail, text, cells, letters. Letters' faults built; devices design only.
- [A radio station for music and talk](radio-broadcast-station.md) (4 Dec 2026): hosts, tapes, fans, crews, towns; BR1 to BR49. Design only.
- [Care, friends and frenemies by mail](radio-care-mail.md) (5 Dec 2026): therapy, tapes, pen pals; CL1-CL44. Built whole (0.227.0); six pictures wait.
- [Research, letters and payback](research-letters-and-payback.md) (29 Dec 2026): RW1-RW61. Built: `rw-s1` to `rw-s5`; `rw-s6` waits for the owner.
- [A living region](living-region.md) (4 Dec 2026): towns' radios, air, crossfire, traffic by land and sea. Slices 1, 2, 4, G, H, I1 built.
- [A living economy](living-economy.md) (9 Dec 2026): booms and recessions from honest data, RimPacts set by ours, graphs, shares. Slice 1 built (10 Dec).
- [The living economy: five new directions](living-economy-next.md) (10 Dec 2026): five directions; frost loss and the whole almanac built.
- [World industry](world-industry.md) (17 Dec 2026): halls, mines and towns that act for themselves; IN1 to IN54. Slices 1 to 3 built, 4 part built.
- [World industry slice 2, "Goods matter"](world-industry-slice-2.md) (18 Dec 2026): prices, stock, loads and trips by goods, six pieces. Built whole.
- [World industry slice 3, "Towns act"](world-industry-slice-3.md) (18 Dec 2026): the initiative kit and halls in towns. Built whole (Industry 0.2.0).
- [World industry slice 4, "Places"](world-industry-slice-4.md) (18 Dec 2026): mines, farms, mills, yards and smoke; all nine pieces built, pictures to come.
- [Our goods at the world's traders](trade-stock.md) (14 Dec 2026): who sells each good; tags, traders, our merchants. Slices 1 to 5 built.
- [Client states, wars and diplomacy](client-states-wars-diplomacy.md) (12 Dec 2026): replacing RimPacts. Slices 1-4, 6 and 7's step 1 built.
- [A home with a client state](settling-people-with-clients.md) (15 Dec 2026): refugees and your own people settle at its towns, NC1 to NC12, answered. Design.
- [Territories of ours](territories.md) (15 Dec 2026): faction land, TE1 to TE19. Built: part (a) 0.695.0, TE17 0.718.0, TE18 0.786.0, TE19 0.791.0.
- [Factions that plan their attacks](faction-attacks.md) (15 Dec 2026): attacks with a reason and stages; FA1 to FA124. Slices 1 to 6 and 9 built.
- [Mail that answers back](radio-mail-answers.md) (7 Dec 2026): replies, results, Sent, new kinds, ties; MA1 to MA68. Slices 0 to 4 and left-out replies built.
- [Mail and data connections](mail-and-data-connections.md) (8 Dec 2026): ideas beside built mail and NPC radio. MD3, then MD17, chosen; nothing built.

## Art and sound

- [Art pipeline](art-pipeline.md) (17 Nov 2026): how a picture reaches a mod today, its routes and steps; the first art design as history. Living.
- [Dense Workshop pages](workshop-dense-pages.md) (8 Dec 2026): picture layouts and the page queue. Built, the Companion's Pictures tab too.
- [Art backlog](art-backlog.md) (6 Nov 2026): every texture and preview the mods ship or still need. Living.
- [Art automation and medical equipment](art-automation-and-medical-equipment.md) (4 Nov 2026): split on 17 Nov; links to both halves. Stub.
- [Background clean-up](background-cleanup.md) (12 Nov 2026): the background AI that clears white from our pictures. Built.
- [Vehicle paint masks](vehicle-paint-masks.md) (16 Nov 2026): paint by region, repaired by parts, the fleck checker; overlay fit idea. Built.
- [Drawn patterns](drawn-patterns.md) (19 Dec 2026): repeating surfaces drawn by script, coloured from AI. Built, her floors in the mod.
- [Paid image generation](paid-image-generation-rules.md) (8 Nov 2026): the rules for every picture bought from the OpenAI API. Living.
- [Sound generation](sound-generation.md) (10 Nov 2026): local sounds with Stable Audio 3, ffmpeg and the listening page. Built.
- [Sound catalogue](sound-catalogue.md) (10 Nov 2026): every sound we need, with IDs; 117 ship. Partly built.
- [Sound LoRA pilot](sound-lora-pilot.md) (20 Dec 2026): a private LoRA for our sound model, for two aircraft. Five sounds ship; a second training is chosen.

## The owner's game and tools

- [The owner's mod list](owner-mod-list.md): every mod the owner has on, with suggestions; written by `refresh-mod-list.py`. Living.
- [A new-mods review tool](mod-review-tool.md) (7 Dec 2026): one command and a Companion page for each new batch of mods. Built (kit 1.218.0).
- [Design progress](design-progress.md) (18 Dec 2026): each record's slices, designed to seen in play, and how a list is kept. Built. Living.
- [The fittings catalogue](fittings-catalogue.md) (27 Dec 2026): every fitting, tune and upgrade in the guide, from the Defs; FG1-FG9. Slices 1 to 4 built.
- [Tests that accept themselves](accepting-tests.md) (23 Dec 2026): by proof, or seen often with no fault; TA1 to TA9. Built, but the rest of ta-s6.
- [D'thorga Companion's own speed](companion-speed.md) (22 Dec 2026): SP1-SP30. Slices 1 to 5 built; the start (sp-s6) waits for a go.
- [D'thorga Companion: seven things that built up](companion-seven-things.md) (23 Dec 2026): CG1-CG42. Built, but for the cg-s7 sketch.
- [RimWorld modding reference](rimworld-modding-reference.md) (18 Oct 2026): versions, About.xml, load folders, Ludeon's EULA. Reference.
- [Mod installs](mod-installs.md) (18 Nov 2026): updates, going back, backups, builds and textures; Companion's Mods page.
- [Finding: patch XML kept in memory](patch-xml-kept-alive-2026-11-21.md) (21 Nov 2026): 453 MB held via VEF's settings code. Found; nothing changed.
- [Performance savings](performance-savings.md) (18 Dec 2026): four rounds and the game's lock. Rounds one to three built, some in part; round four listed.
- [What the Framework costs when unused](framework-cost-when-unused.md) (24 Dec 2026): start, ticks, saves, surprises. Measured; one of four slices built.
- [A home for every piece of the Framework's code](framework-homes.md) (28 Dec 2026): who uses the core. World part built; three cards wait.
- [Dev-mode timing and Phobos Scope](timing-and-phobos-scope.md) (20 Dec 2026): Scope's recorder kept captures as files. Built.
- [Third-party libraries](third-party-libraries-2026-12-06.md) (6 Dec 2026): NTIA P.528, FT8 and SSTV shapes, SSIM, chemistry, Companion. Partly built.

## Archive

- [The archive](archive/README.md): finished and overtaken records, moved unchanged, by system; old paths in changelogs still name them.

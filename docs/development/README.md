# Development and research

Contributor instructions, research, designs and records. Dated records keep their original scope; they don't promise current
behaviour, and each opens with its status. For using the mods, start at the [player guide](../player-guide/README.md).

**Every entry is one line** (`scripts/check-doc-index.py` refuses more): the record, its date, what it is, and its status.
**Built** or **partly built** means in a mod, not tested in game unless the record says the owner tested it; **record only** means
research or design with nothing built; **living** means kept current by every change; **archived** means resolved or overtaken.

## Start here

- [Project direction](project-direction.md): intent, the owner's game, decisions with who made them, and open checks. Living.
- [Building, testing and deploying](building.md): every C# project, the gate, what runs on GitHub, deploying to the game. Living.
- [How the code is built](architecture.md) (23 Nov 2026): layers, ticks, tie-ins, saves and removal, settings, tests. Living.
- [How each system works now](systems/README.md) (23 Nov 2026): living pages written from the code, and their template. Living.
- [Decision logs](decisions/README.md) (23 Nov 2026): every decision of a system, one row each, with who made it. Living.
- [Every setting of every mod](settings-reference.md) (23 Nov 2026): generated from the code and language files; for contributors. Living.
- [The modders' reference site](reference-site.md) (23 Nov 2026): the DocFX site of the Framework's types, with XML examples; published; built by the gate.
- [What writing the modding guides found](guide-audit-decisions.md) (28 Nov 2026): 16 findings, the owner's card answers.
- [Analysis tooling](analysis-tooling.md) (7 Nov 2026): the tools for logs, saves, Defs, assemblies and the Workshop. Living.
- [Writing READMEs and in-game text](player-language.md): plain words for players with no radio, engineering or coding knowledge. Living.
- [Documentation audit](docs-audit-2026-11-17.md) (17 Nov 2026): the checklist for cleaning up these documents, in the owner's order. Living.

## Status and trackers

- [Outstanding work](outstanding-work.md) (from 7 Nov 2026): every open item, the owner's decision and its status; done rows at the end. Living.
- [In-game test pass](in-game-test-pass.md) (from 8 Nov 2026): the checks for the owner's next session, and what passes. Living.
- [Seen-in-play checks](seen-in-play-checks.md) (18 Nov 2026): figures, order, parts and staleness for test notes. Built, untested in game.
- [Test automation](test-automation.md) (25 and 26 Nov 2026): checks, saved histories and figures as evidence. Built, untested in game.
- [Mid-work review](mid-work-review-2026-12-20.md) (20 Dec 2026): drifted copies, new save code, the owner's log and save; ten faults fixed. Done.
- [Gate and CI improvements](gate-improvements.md) (13 Dec 2026): why CI failed after the gate passed, what reaches play, 12 checks. First batch built.
- [Rows still without evidence](test-automation-rows.md) (25 Nov 2026): 188 waiting rows sorted by what would stand for them. Record only.
- [Patches for other authors' faults](temporary-patches.md) (10 Nov 2026): each such patch, temporary or permanent, and how to retire it. Living.
- [Tie-ins with other mods](tie-in-register.md) (13 Nov 2026): every tie-in folder and C# tie-in, by our mod. Living.
- [Other authors' mods and where their source is](third-party-sources.md) (22 Dec 2026): most used first, with licences; generated. Living.
- [Dependency audit](dependency-audit-2026-11-16.md) (16 Nov 2026): what the mods we build on changed during the owner's break. Decisions answered.
- [Dependency audit, VF 1.7.2537](dependency-audit-2026-11-18.md) (18 Nov 2026): VF now enforces upgrade research; nothing of ours breaks. One proposal open.
- [Fault-read of the untested vehicle work](fault-read-2026-11-17.md) (17 Nov 2026): 36 faults in untested vehicle code. Fixed in Framework 0.120.5, untested.
- [Fault-read of the Osprey's first batch](fault-read-2026-11-19.md) (19 Nov 2026): 30 faults in the Osprey, flight and armour work. Part fixed, untested.
- [Fault-read of the untested work since 21 Nov](fault-read-2026-11-25.md) (25 Nov 2026): 51 faults in six areas. Fixed, untested.
- [Fault-read of the work since 14 Dec](fault-read-2026-12-16.md) (16 Dec 2026): 95 faults in seven areas and the log. None fixed yet.
- [Fault-read of D'thorga Farming](fault-read-2026-11-21.md) (21 Nov 2026): 66 faults in farming batches one and two. Fixed, untested; five left open.
- [Mod consolidation](mod-consolidation.md) (7 Nov 2026): eleven mods into six, how identities and settings were kept. Done.

## D'thorga Framework (core)

- [Gases and air](systems/gases-and-air.md) (23 Nov 2026): how room gases, masks, supplied oxygen and gear lines work now. Living.
- [Power, top-up and machines](systems/power-and-machines.md) (23 Nov 2026): how standby power, topping up, bills, research and pipes beneath work now. Living.
- [Framework services](systems/framework-services.md) (23 Nov 2026): how settings, logging, the loop watch, sub-tabs, recall and the rest work now. Living.
- [The health layer and care](systems/health-layer.md) (23 Nov 2026): how patients, condition danger, care choices and field care work now. Living.
- [Research gates audit](research-gates-audit-2026-11-17.md) (17 Nov 2026): what is gated and what is not; proposals R1 to R9. Built, bar R5 and R7.
- [A setup wizard on first load](first-load-setup-wizard.md) (9 Nov 2026): introduces our mods and sets them up. Round two, 10 Dec (0.571.0).
- [The news window](mod-news.md) (11 Dec 2026): a mod's big news on the main menu once, an archive, open to every modder in XML; NW1 to NW9. Built (0.610.0).
- [The welcome kit](welcome-kit.md) (14 Dec 2026): News, setup cards, a new colony's page and first steps, kept current by script. Built, with a modders' guide.
- [The in-game guide](in-game-guide.md) (15 Dec 2026): our player guide inside RimWorld, opened from a selected thing; IG1-IG21. Slices 1, 5 and 6 built.
- [Fewer buttons on the bar](gizmo-crowding.md) (15 Dec 2026): our gizmos folded into family folders, reasons in view; GB1-GB8. Record only; cards answered.
- [The colony gazette](colony-gazette.md) (11 Dec 2026): newspapers from what really happened, GZ1 to GZ31. Slices 1 to 4b built.
- [Alternate looks](alternate-looks.md) (19 Nov 2026): good unused pictures as choosable looks; skins and customisation. Record only.
- [Readable colours](readable-colours.md) (7 Dec 2026): the contrast rule (WCAG 2.2) and five paper standards held to it; RC1 to RC5. RC1 to RC4 built.
- [Identity](identity-cards.md) (5 Dec 2026): a tab of cards for every person, strangers too, drawn like QSL cards; ID1 to ID16.
- [Many hands on one task](many-hands.md) (7 Dec 2026): several colonists share one vehicle or building job; every task of ours sorted. Slices 1-3 built.
- [Identity: keepsakes and duplicates](identity-keepsakes-and-duplicates.md) (5 Dec 2026): effects kept on request; Anomaly's duplicates. All built, untested.

## Vehicles

- [The vehicle standard](vehicle-standard.md) (27 Nov 2026): what each kind shows on Systems, Fittings and Health; VS1 to VS12. Partly built.
### Systems and health

- [The charge reserve](charge-reserve.md) (9 Dec 2026): loads switch off in order before a battery runs flat, keeping the start. Built.
- [Vehicle systems](vehicle-systems-design.md) (8 Nov 2026): the schema-driven service for electrical, coolant, oil and more. Built.
- [The vehicle tabs](vehicle-tabs-design.md) (8 Nov 2026): the Dashboard, Systems and Health tabs and their history graphs. Built.
- [How our vehicle features look](vehicle-presentation-design.md) (11 Nov 2026): the diagnosis report, fleet board, icons and graphs. Partly built.
- [A live systems schematic](vehicle-schematic.md) (28 Nov 2026): a page of pipes and cutaways, SC1 to SC12, with a mock-up. Partly built.
- [A fuel filter that clogs](vehicle-fuel-filter.md) (28 Nov 2026): clogging by fuel burned and dirty fuel, FF1 to FF7. Built.
- [A chip detector](vehicle-chip-detector.md) (28 Nov 2026): a lamp for metal in the oil, before a breakdown, CD1 to CD7. Built.
- [An intake separator](vehicle-inlet-separator.md) (28 Nov 2026): a turbine aircraft's dust switch; the barrier clogs, IS1 to IS6. Built.
- [Other factions' vehicles: an audit](vehicle-other-factions-audit.md) (11 Nov 2026): every player-faction check against the owner's rule. Built.
- [Headlights that light the ground](vehicle-headlights.md) (12 Nov 2026): a beam of the game's own light ahead of every vehicle. Built.
- [Vehicle damage](systems/vehicle-damage.md) (23 Nov 2026): how vehicles are hurt, knocked out, burned and mended now. Living.

### Power, drivetrain and aircraft

- [Engines and drivetrains](systems/engines-and-drivetrain.md) (23 Nov 2026): how engines, gears, loads and fuel work now. Living.
- [Flight](systems/flight.md) (23 Nov 2026): how aircraft fly, lift, refuel, see, dodge and jam now. Living.
- [Attack runs and sorties](aircraft-attack-runs.md) (23 Dec 2026): a run for each kind of weapon, the sortie, shoot-downs; AR1 to AR46. Designed, not built.
- [The F-35B Lightning II](vehicle-f35b.md) (23 Dec 2026): our multirole jet, the hub; JT1 to JT32, tracker row MV11. Designed, not built.
- [The F-35B's weapons and stores](vehicle-f35b-stores.md) (23 Dec 2026): stations, stores, nuclear bomb, load screen; JW1 to JW30. Designed, not built.
- [The F-35B's signature and sensors](vehicle-f35b-signature-sensors.md) (23 Dec 2026): radar signature, sensors, jamming; JS1 to JS19. Designed, not built.
- [The F-35B against aircraft](vehicle-f35b-air-to-air.md) (23 Dec 2026): who she fights, how a meeting is settled; JA1 to JA14. Designed, not built.
- [Keeping the F-35B](vehicle-f35b-keeping.md) (23 Dec 2026): pad, ramp, shelter, upkeep, skin, pilot, wreck, buying one; JK1 to JK23. Designed, not built.
- [Parachute airdrops](airdrop.md) (25 Nov 2026): people, cargo and vehicles by parachute on the wind; the vehicle hold; the C-17's study.
- [The Chinook and Caracal](transport-helicopters.md) (1 Dec 2026): two transport helicopters in the fold; real engines, hooks, bills.
- [The Apache and Alligator](attack-helicopters.md) (22 Dec 2026): two attack helicopters in the fold; every third-party vehicle checked. Built.
- [The C-130's hold and airdrops beside ours](c130-airdrops-beside-ours.md) (22 Dec 2026): weight, world-map drops, and our wind on their own. Built.
- [The Hold tab](vehicle-hold-tab.md) (10 Dec 2026): every vehicle hold in one tab, unloaded one vehicle at a time. Built.
- [Aircraft destinations](aircraft-destinations.md) (10 Dec 2026): attack and land-here for the C-17 and kin; every refusal says why. Built.
- [The C-27J Spartan](vehicle-c27j.md) (26 Nov 2026): our first aeroplane: a vehicle hold, drops, LAPES and four fits. Designed.
- [Working boats](working-boats.md) (3 Dec 2026): waves, salvage, passage, harbours, a large workboat. Slice 1 built; the rest design.
- [Working boats hand-off](working-boats-handoff.md) (10 Dec 2026): the rest of slice 1, in order; done, all four built (Framework 0.586.0 to 0.589.0).
- [Working boats slice 2a hand-off](working-boats-2a-handoff.md) (10 Dec 2026): slice 2a from her name (WB58); done as far as passage (Framework 0.600.0).
- [Working boats, rest of slice 2a hand-off](working-boats-2a-rest-handoff.md) (10 Dec 2026): WB51, WB4, WB5, WB9, WB12, WB24, WB52; not started.
- [Buildings that cannot turn hand-off](buildings-turn-handoff.md) (13 Dec 2026): the owner's "Make all fifteen turn"; done but the harbour board's sides.
- [Buildings that turn, second sweep](buildings-turn-2026-12-17.md) (17 Dec 2026): 43 more turn; 33 wait, most on a card.
- [Signal delay hand-off](signal-delay-handoff.md) (14 Dec 2026): LT1 and LT2, working out the delay and showing it, changing no outcome; not started.
- [Air zones hand-off](air-zones-handoff.md) (15 Dec 2026): after zones and enemy bluffs; codebooks and numbers stations wait for the owner's go.
- [The world map and the cab](vehicle-world-map-design.md) (8 Nov 2026): caravans, cab climate, booster packs, ground and cab moods. Built.
- [Real figures for named vehicles](vehicle-real-figures-design.md) (8 Nov 2026): power, weights, gearboxes; kerb mass; class by empty mass. Built.

### Upgrades and cross-links

- [Upgrades and fittings](systems/upgrades-and-fittings.md) (23 Nov 2026): how fittings, tunes, grades, trees and parts work now. Living.
- [Vehicle upgrades, round two](vehicle-upgrades-round-two.md) (11 Nov 2026): every vehicle's tree, signature features, shared families. Partly built.
- [Vehicle cross-links](vehicle-crosslinks.md) (9 to 13 Nov 2026): three rounds of links between systems, crew, weather and damage. Built, bar engine braking.
- [Refuelling from cargo](vehicle-cargo-refuel.md) (18 Nov 2026): caravans top up from their cans; aircraft set down on the way.
- [Thin air, turbines, aircraft fuel](vehicle-altitude-and-turbines.md) (18 Nov 2026): altitude, turbine gaps, fuel by flight phase.

### Utility vehicles, stations and trailers

- [Utility vehicles](utility-vehicles-design.md) (8 Nov 2026): the family's hub: principles, parts model, catalogue, art plan, a link to each vehicle. Built.
- [The bulk tanker](vehicle-bulk-tanker.md) (8 Nov 2026): the Ullage tanker's design, fluids, compartments and bulk buying. Built.
- [The survey truck](vehicle-survey-truck.md) (9 Nov 2026): a ground-penetrating scanner on wheels. Built; its boom owner-tested.
- [The mobile drill rig](vehicle-drill-rig.md) (9 Nov 2026): drills the game's deep resource grid at its own rates. Built.
- [The tipper hauler](vehicle-tipper-hauler.md) (9 Nov 2026): a high-capacity body and one tip job. Built.
- [Gathering runs](vehicle-gathering-runs.md) (19 Nov 2026): a vehicle fetching loose things by itself, by filter; the Talus first. Built.
- [Militarised service vehicles](vehicle-militarised-service-vehicles.md) (19 Nov 2026): armour kits, guns and smoke for the five trucks. Design only.
- [The mobile generator set](vehicle-generator-set.md) (9 Nov 2026): the Busbar, feeding a camp's grid when parked. Built; size and look owner-tested.
- [Stations, yard and depots](systems/stations-yard-and-depots.md) (23 Nov 2026): how stations, the yard, bay trips, depots and the garage work now. Living.
- [Working trailers](vehicle-trailers.md) (13 Nov 2026): the shared base, the bowsers and a catalogue of nineteen trailers. Partly built.
- [Hitches and trailers](systems/hitches-and-trailers.md) (23 Nov 2026): how hitching, couplings, trailers, towing and recovery work now. Living.
- [The field kitchen trailer](vehicle-field-kitchen.md) (13 Nov 2026): Billy, the owner's kitchen on wheels. Built; enemy bases and locker not.
- [The prisoner transport trailer](vehicle-prisoner-transport.md) (13 Nov 2026): Stockade, the owner's cage trailer. Record only.
- [Camping and life aboard](systems/camping-and-life-aboard.md) (23 Nov 2026): how camps, berths, cabins, the cab and life aboard work now. Living.
- [The house battery, made honest](house-battery.md) (27 Nov 2026): charge with the battery, two on 24 V, lead-acid and lithium, frost.
- [The fittings audit](fittings-audit.md) (27 Nov 2026): which fittings' promises were only partly modelled; four fixed.
- [How deep each vehicle fitting runs](vehicle-fittings-depth.md) (6 Dec 2026): flat, partial or full, and what to deepen next; FDP1 to FDP14. Research.
- [Aircraft countermeasures](aircraft-countermeasures.md) (6 Dec 2026): flares and chaff that look and work like the real thing; ACM1 to ACM18. Research.
- [Crew machines](vehicle-crew-machines.md) (23 Nov 2026): sleep and medical machines on vehicles, CM1 to CM5. Partly built.
- [Nutrient paste on vehicles](vehicle-nutrient-paste.md) (23 Nov 2026): paste in tanks, on pipes, on the road, NP1 to NP5. Record only.
- [People use parked vehicles](vehicle-parked-use.md) (25 Nov 2026): colonists use a parked vehicle by themselves.

### Farming

- [Farming](systems/farming.md) (24 Nov 2026): how paddocks, the combine, bins, tractors, implements and seed work now. Living.
- [Farm machines](farming-machines.md) (19 Nov 2026): D'thorga Farming: paddocks, tractors, drills, harvesters, sprayers. Record only.
- [Farms on other tiles](farming-remote-farms.md) (19 Nov 2026): a ledger farm the player can open and watch; 29 hazards. Record only.
- [Soil rules](farming-soil.md) (19 Nov 2026): field care is built (Farming 0.9.0); Realistic, weeds and moisture are records.
- [Farming batch one](farming-batch-one.md) (19 Nov 2026): build design for paddocks, combine, chaser bin, bins; art plan. Built: Farming 0.1.0 to 0.3.3.
- [Farming batch two](farming-batch-two.md) (20 Nov 2026): build design for tractors, the linkage, plough, cultivator, drill and seed. Record only.
- [Tractor recordings](farming-tractor-recordings.md) (20 Nov 2026): openly licensed tractor recordings by size. Research only.
- [Farm production](farming-production.md) (3 Dec 2026): the mill, the oil press, feed and our own crops, FP1 to FP17. Design only.

### Submarines and long range

- [The submersibles framework](submarine-framework.md) (9 Nov 2026): diving, the reserve, and what still reaches a hull. Built.
- [The strategic submarine](strategic-submarine.md) (15 Dec 2026): a missile boat with rooms that close; hub, SB1-SB74. Open for building; SB2-SB4 built.
- [Rooms that close](rooms-that-close.md) (15 Dec 2026): rooms held as a ledger off any map, RL1 to RL11. Steps 1, 2, 3 and 6 built: the Osprey's cabin closes.
- [Her hull and her rooms](strategic-submarine-hull.md) (16 Dec 2026): the submarine's Part B, SH1-SH29. Measuring hull built (Submarines 0.1.0).
- [Other factions' boats](strategic-submarine-other-boats.md) (20 Dec 2026): the submarine's Part J, OB1-OB14. Who keeps one and her berth built.
- [Her plant, air, water and food](strategic-submarine-plant.md) (16 Dec 2026): the submarine's Parts C and D, SP1-SP20. Built (Framework 0.734.0); SB27 waits.
- [Her tubes, our missile and a missile defence](strategic-submarine-tubes.md) (17 Dec 2026): Part H and SB62, TB1-TB27. Silos, defence and her tubes built.
- [Her yard: building her, keeping her, and the tools](strategic-submarine-yard.md) (17 Dec 2026): Part L, YD1-YD34. Dock, four stages built.
- [Her people](strategic-submarine-people.md) (18 Dec 2026): the submarine's Part E, PE1-PE36: watches, comforts, daylight, mail, sickness. Design, answered.
- [Loss, escape and raising her](strategic-submarine-loss.md) (18 Dec 2026): Part K, LS1-LS34: loss, escape, rescue, the wreck. Design, answered.
- [What the world makes of her](strategic-submarine-world.md) (18 Dec 2026): Part I, WM1-WM38: deterrence, treaties, ports, strikes. Design; eight cards.
- [Strategic submarine hand-off](strategic-submarine-handoff.md) (15 Dec 2026): starting rooms that close; steps 1 and 2 built, step 3 waits for CB0.
- [Depth, being found and being hit](submarine-finding-and-depth.md) (15 Dec 2026): Part F: depth ladder, finding by sums. Built (0.729.0); the rest has cards.
- [Signals and knowing where she is](submarine-signals.md) (15 Dec 2026): Part G: VLF, ELF, her fix; VL1 to VL20. Slices 1 to 3 built; the rest on cards.
- [Places that sleep](places-that-sleep.md) (16 Dec 2026): far camps and second maps rest or sleep; PS1-PS16. Slices 1 and 2 built (rest, settling up).
- [Walk-in machines and a generator hall](walk-in-machines.md) (15 Dec 2026): steps 1 to 3 built (Framework 0.723.0).
- [The Seabed Crawler](vehicle-seabed-crawler.md) (10 Nov 2026): Fathom, the research submarine: upgrades, sonar, labs and its picture. Built.
- [Striking another map](cross-map-strikes.md) (11 Nov 2026): DMS Expedition's lost shells and rules for our cross-map weapons. Record only.
- [Air-defence tie-ins](air-defence-tie-ins.md) (13 Nov 2026): IRBM's and The Dead Man's Switch's radars against our aircraft. Partly built.
- [Unique military vehicles and submarines](military-vehicles-research.md) (9 Nov 2026): real vehicles no mod covers yet. Record only.
- [Per-engine realism](per-engine-realism.md) (23 Nov 2026): power by engine health, yaw, matched axles, wear per engine. Step 1 built, untested.
- [Compressor wash](compressor-wash.md) (26 Nov 2026): a turbine's compressor fouls as it runs and a water wash clears it.
- [The turbocharger as a part and a system](vehicle-turbocharger.md) (26 Nov 2026): its part, readings, wear and failure.
- [Vehicles' visual effects](vehicle-effects.md) (26 Nov 2026): faults' signs, exhaust, dust, ruts, downwash. Slice 1 built, untested.
- [More effects](more-effects.md) (20 Dec 2026): signs for warning sounds, building lamps, wakes, aircraft and vehicles round two. Design only.
- [Railcars](vehicle-railcars.md) (22 Nov 2026): a loadout for Trains of the Rim's wagons, so they can take fittings. Set aside by the owner; nothing built.
- [Modern military aircraft and vehicles](modern-military-vehicles.md) (18 Nov 2026): the Osprey, armed candidates, crewless fits. Record only.
- [The V-22 Osprey](vehicle-osprey.md) (18 Nov 2026): our first aircraft: figures, parts, guns, upgrades, art plan. Record only.

### Tie-ins and contracts

- [Soft-dependency cross-links](soft-dependency-crosslinks.md) (13 Nov 2026): new tie-ins with mods on the owner's list, SD1 to SD47. Partly built.
- [Vehicles at Work](vehicles-at-work-tie-ins.md) (19 Nov 2026): what we gain from it and learn from it, VW1 to VW7. VW1 to VW3 built; two faults fixed.
- [The authors' override contract](vehicle-author-overrides.md) (13 Nov 2026): what another author can set for their vehicles. Record only.
- [What four new mods teach us](four-mods-study-2026-11-21.md) (21 Nov 2026): Farm and Ranch, Moving Parts, Realistic Rain; LM1 to LM11. LM1, LM2 building.
- [Mods we tie into without 1.7](mods-without-1.7-2026-12-22.md) (22 Dec 2026): who still looks after the 14, and forks. One card open.
- [New mods since 23 Nov](new-mods-review-2026-12-07.md) (7 Dec 2026): checks on 20 new mods, six faults of ours (NF1 to NF6), tie-ins NM1 to NM16. Record only.
- [Bug hunt, 11 to 14 Dec](bug-hunt-2026-12-14.md) (14 Dec 2026): 21 faults fixed, ten questions for the owner. Record only.
- [VehicleRaid Framework tie-in](vehicleraid-tie-in.md) (8 Dec 2026): VehicleRaid with our radar, towns and radios (NM15). VR1-VR15 built but VR8.
- [Raiders' and other people's radios](npc-radios.md) (8 Dec 2026): raids' nets from their towns, and our jamming. NR1-NR3, NR5 built.
- [NPC radio uses and evidence](npc-radio-uses-and-evidence.md) (8 Dec 2026): roles, cross-mod uses and visible consequences. Trader call 1a built.
- [Trade price mods](trade-price-mods.md) (8 and 17 Dec 2026): price and stock mods, their order, where EC8 and EC9 go. Research only.
- [Settlement stock](settlement-stock-study.md) (8 Dec 2026): restocking, held goods and the trade window for MD17. Research only.
- [VTE banking study](vte-banking-study.md) (8 Dec 2026): accounts, loans, contracts and wanted notices for MD17/MD18. Research only.
- [Claude: NPC radio handoff](npc-radio-claude-handoff.md) (8 Dec 2026): scope, proposed slices and implementation boundaries. Record only.

### Research and figures

- [Vehicle Framework mechanics](vehicle-framework-mechanics.md) (8 Nov 2026): its parts, ticking, fuel, settings and saves, from source. Research.
- [Vehicle figures](vehicle-figures-research.md) (8 Nov 2026): sourced engine, gearbox and weight figures for named vehicles. Research.
- [Steam and diesel-electric](steam-and-diesel-electric-research.md) (8 Nov 2026): boilers, shunters' ratings, engine-out precedents. Research.
- [Vehicle simulation references](vehicle-references.md) (8 Nov 2026): the study library behind the vehicle designs. Research.
- [World elevation and descents](world-elevation-and-descents.md) (18 Nov 2026): tile heights measured; descents, altitude, radio line of sight. Research.
- [Animating our vehicles](vehicle-animation-research.md) (9 Nov 2026): what can move, and where motion helps. Partly built; the boom owner-tested.
- [Emergent play around the vehicles](vehicle-emergent-play.md) (20 Nov 2026): where unplanned stories could come from; three audits, EM1 to EM45. Partly built.
- [Contracts](vehicle-contracts.md) (26 Nov 2026): settlements hire the player's trucks through the quest window; EM45 with EM9. Built.
- [Work on the road](vehicle-road-work.md) (26 Nov 2026): surveys, bores, RO kit, test holes, tipping, ambushes, wrecked trailers. Built.
- [The road paver](vehicle-road-paver.md) (17 Dec 2026): an asphalt paver for Rails and Roads' road crews on the world map. Design only.
- [The Fossor excavator](vehicle-excavator.md) (18 Dec 2026): quarrying, digging, demolition and earthworks; five machines beside it. F0 built (0.784.0).
- [The low loader trailer](vehicle-low-loader.md) (19 Dec 2026): carries the Fossor held off the map, so its tracks wear nothing. Design only.
- [Working machines' shared systems](vehicle-working-machines.md) (18 Dec 2026): hydraulics, tool wear, balance, tracks. All but tracks built (0.784.0).
- [Weight on the move](vehicle-weight-and-movement.md) (18 Dec 2026): a study of Vehicle Physics, and load, grip and corners felt on the grid. Design only.
- [Traps and vehicles](vehicle-traps.md) (21 Nov 2026): your vehicles pass over your traps when you did not send them; a setting. Built 0.213.0, untested.

## D'thorga Medical

Five mods until 7 November 2026; each record keeps its own mod's name and scope.

- [Injuries and care](systems/medical-injuries-and-care.md) (23 Nov 2026): how burns, smoke, caustic gas, dosing and triage work now. Living.
- [Medical equipment](systems/medical-equipment.md) (23 Nov 2026): how the oxygen, beds, devices, alarm and showers work now. Living.
- [Radiation](systems/medical-radiation.md) (23 Nov 2026): how the dose, radiation sickness, care, late effects, dust and Rimatomics' doses work now. Living.
- [Medical save bridge, how it works](systems/medical-save-bridge.md) (24 Nov 2026): the bridge for colonies saved before More Injuries, now. Living.
- [Medical save bridge](archive/medical-save-bridge.md) (3 Nov 2026): why adding More Injuries beside MSE2 wiped wounds, and the bridge. Archived.
- [Ventilation and hydrogen](ventilation-and-hydrogen.md) (7 Nov 2026): the electrolyser's hydrogen, vents, and workstation gases. Record only.
- [Vaccines and prevention](vaccines-and-prevention.md) (7 Nov 2026): doctors preventing disease in healthy pawns. Record only.
- [Care needs](medical-care-needs.md) (26 Nov 2026): every medical item given or taken by rule, by need; the owner's answers. Built 0.28.0 to 0.32.0.
- [Medical care, round two](medical-care-round-two.md) (27 Nov 2026): pain strength, disease classes, animals, a vaccine, spreading disease; cards. Record only.
- [Fire, smoke and bad air](fire-smoke-and-bad-air.md) (2 Dec 2026): keeping out of smoke, starving fires, flare-ups, animals, parking. Built Framework 0.405.0.
- [The nearest helper goes](nearest-helper-goes.md) (2 Dec 2026): far colonists leave a patient to someone nearer. Built Medical 0.42.0.
- [Doctors replace missing body parts](triage-replacement-parts.md) (1 Dec 2026): Triage fits parts from stock by grade and belief. Built 0.40.0.

## New ground

- [D'thorga Chemistry](chemistry.md) (3 Dec 2026): lime and urea, plumes in the ground, clean-up, CH1 to CH39. Slice 1 built (0.1.0), untested.
- [Fractional distillation](fractional-distillation.md) (13 Dec 2026): crude oil's cuts for rocket fuel, gas, asphalt and hydrogen. FD1 to FD4 built.
- [The tank farm](tank-farm.md) (16 Dec 2026): Chemistry's tanks, cold sphere and bulk silo. TF1 to TF8 built; plants join pipes at any edge.
- [Building systems](building-systems.md) (3 Dec 2026): works with parts, heat and real reactions. Built (Framework 0.438.0), untested.
- [One systems model for vehicles and buildings](machine-systems.md) (11 Dec 2026): MS1-MS20. Part built; slice 5 built, breakdowns by use have their go.
- [One pipe model for vehicles and buildings](pipe-undersides.md) (18 Dec 2026): machines clear pipes; tankers join; no load error. Slices 1-4 built.
- [Damage marks](damage-marks.md) (17 Dec 2026): one damage-mark model for buildings and vehicles. Batches 1 to 3 built; batch 4 (machine parts) waits.
- [The weather station](weather-station.md) (3 Dec 2026): forecasts with honest odds, frost warnings, WX1 to WX17. Slice 1 built (0.1.0), untested.
- [Listening to the ground](ground-listening.md) (5 Dec 2026): seismographs; insects heard digging, far bombs felt, GL1 to GL15. Design only.

## D'thorga Patches

- [Patches](systems/patches.md) (24 Nov 2026): how each tie-in patch works now, temporary and permanent, by kind. Living.
- [Nuclear strikes, vehicles and people](nuclear-strike-effects.md) (22 Nov 2026): vehicles in a strike; the real effects; NK1 to NK27. Partly built, untested.
- [Radiation from other nuclear and antimatter weapons](radiation-bursts.md) (27 Nov 2026): IRBM, Legion, antigrain, boiler, Rimatomics.
- [A nuclear burst's pulse and sky](nuclear-pulse-and-radio.md) (7 Dec 2026): radios, towns, mail, data out a while; PU1-PU20. Sky, map, world built.
- [Fallout in the ground](ground-fallout.md) (29 Nov 2026): fallout with a place, downwind and patchy, fading slowly. Slice 1 built, untested.
- [Soldiers keep their guns](soldiers-keep-their-guns.md) (19 Nov 2026): why soldiers fought with grenades under CE, and the fix.
- [Rearm and refuel](rearm-and-refuel-work.md) (27 Nov 2026): a work type of its own for rearming and refuelling, ucas included.

## Factory Additions and Water Tap

- [Factory Additions](systems/factory.md) (24 Nov 2026): how belts, the output guard, bill repair, generated bills and piped water work now. Living.
- [Universal hoppers](universal-hoppers.md) (17 Nov 2026): who reads a hopper, the bulk bunker, belts to vehicles, UH1 to UH16. Partly built.
- [Water tap](water-tap.md) (4 Nov 2026): Dubs Bad Hygiene's bottles and water quality, and the split-stack fix. Built.
- [Water in bed](bed-water.md) (3 Dec 2026): nutrient paste drippers and feeding tubes give water from Dubs' plumbing.

## Radio

- [D'thorga Radio Framework: design](radio-framework-design.md) (18 Oct 2026): the owner's design, a snapshot of the living doc. Phase 1 built.
- [Radio links](systems/radio-links.md) (8 Dec 2026): how link budgets, modes, data, the ledger, relays, satellites and jamming work now. Living.
- [Radar and sensors](systems/radar-and-sensors.md) (8 Dec 2026): how radars, pictures, direction finding, warning and light work now. Living.
- [Radio reference checks](radio-reference-checks.md) (18 Oct 2026): each reference figure checked against its source. Research.
- [Map scale research](map-scale-research.md) (19 Oct 2026): what a cell and a world tile measure, and why 1 m per cell. Research.
- [Help by radio, and favours owed](radio-help-and-favours.md) (3 Dec 2026): a third answer to a town, and free traders. Built, not yet tested.
- [The radio at a friendly town](town-help-by-radio.md) (3 Dec 2026): calls, cargo, fuel and repairs by townsfolk.
- [Autonomous vehicles by radio](autonomous-vehicles.md) (24 Nov 2026): crewless trucks driven and traded for by radio. Steps 1-9 and 11 built; 10 designed.
- [Autonomous aircraft](autonomous-aircraft.md) (8 Dec 2026): crewless aircraft on missions by radio, radar and direction finding, UA1-UA40. Record only.
- [Signal delay](signal-delay.md) (14 Dec 2026): light and frame time on every link, felt only by hands-on aim and landing, gently, LT1-LT7. Record only.
- [Airmanship](airmanship.md) (14 Dec 2026): crews who act on cold fuel, glide to a landing, relight low down and call Mayday, AM1-AM9. Record only.
- [Aircraft orders](aircraft-orders.md) (9 Dec 2026): fly a mission, taxi to the start, come home dry, turn on the spot, aircraft stands, AO1-AO6. Record only.
- [World travel speeds](world-travel-speeds.md) (9 Dec 2026): land vehicles and boats at real speeds by road, ground, grade and load, WT1-WT9. Record only.
- [The fleet on the air](radio-fleet-ideas.md) (1 Dec 2026): ideas after trading by radio (beacons, eavesdropping, convoys, route advice). Ideas only.
- [Radio visuals](radio-visuals.md) (23 Nov 2026): twenty ways to show the link budget as pictures; coverage, ray line and side view built. Partly built.
- [Radio advice and relays](radio-advice-and-relays.md) (26 Nov 2026): advice by radio, the Elmer, other factions' doctors, relays. Partly built.
- [Radio friends, School of the Air, medevac](radio-friends-school-medevac.md) (27 Nov 2026): four radio features, owner's cards. Built.
- [Logbook, QSL cards, SSTV, Morse](radio-logbook-qsl-sstv-morse.md) (27 Nov 2026): four more radio features, owner's cards. Being built.
- [Radio cover on the world map](radio-world-coverage.md) (27 Nov 2026): high ground between tiles blocks signal; cover pictures, owner's cards. Partly built.
- [The radio as the comms console](radio-comms-console.md) (27 Nov 2026): four shapes, six benefits, five downsides. Design only.
- [Radio: what to look at first](radio-first-look.md) (27 Nov 2026): five checks first, then rows 699 to 731 as met in play. Guide.
- [QSL cards, worked out](radio-qsl-cards.md) (28 Nov 2026): callsigns, grid locators, notes; a drawn front and back. Built (0.58.0, 0.59.0).
- [QSL cards in play](radio-qsl-in-play.md) (28 Nov 2026): cards as books, the bureau, the wall, awards, rare stations. Designed.
- [HF: the radio's Phase 2](radio-hf.md) (27 Nov 2026): skywave, NVIS, band conditions and kit. Slice 1 built (0.62.0); skywave next.
- [Contests and DX expeditions](radio-contests-and-expeditions.md) (1 Dec 2026): the owner's five cards; DX expeditions (0.118.0) and contests (0.119.0) built.
- [HF station upgrades, new antennas and three more bands](radio-hf-upgrades.md) (30 Nov 2026): the owner's 12 cards; slice A built (0.86.0), B to G designed.
- [Radio to orbit and satellites](radio-orbit-and-satellites.md) (30 Nov 2026): links to orbit (0.100.0), satellites and crosslinks (0.101.0).
- [Talking to orbit: gear](radio-orbit-gear.md) (3 Dec 2026): sky antennas, sets, satellites. All five slices built (0.163.0 to 0.183.0), untested.
- [The radio's upgrades, reassessed](radio-upgrades-review.md) (3 Dec 2026): 34 upgrades. All six slices built (to 0.194.0), untested.
- [Radioisotope power](rtg.md) (4 Dec 2026): the radio stations' 70 W cell (Radio 0.186.0) and four generators of our own (Framework 0.441.0), built.
- [A generator that works where it is carried](rtg-carried.md) (15 Dec 2026): RTGs in vehicles, at masts, in caravans; RC1-RC24. Built but for RC16.
- [Way-finding](way-finding.md) (15 Dec 2026): convoys and aircraft lose time in the dark with nothing to steer by; a mast beacon; WF1-WF12. Slices 1, 2 built.
- [Carried RTG hand-off](rtg-carried-handoff.md) (15 Dec 2026): for the session that builds RC1 to RC15; where things are, gotchas; done.
- [HF in vehicles](radio-vehicle-hf.md) (30 Nov 2026): the owner's 4 cards; sets, antennas and bays built (Radio 0.90.0), slice 2 designed.
- [Radio stations](radio-stations.md) (24 Nov 2026): the radio desk, a radio terminal and amplifier, and upgrades. Partly built.
- [Radio ties with other mods' things](radio-ties-with-other-mods.md) (27 Nov 2026): radio-like things in the game and mod list, RT1 to RT18. Research.
- [HF across the planet](radio-hf-planet.md) (2 Dec 2026): every faction by HF, Morse, main stations, regular calls, parleys. Built (0.138.0).
- [Every radio counts](radio-everywhere.md) (3 Dec 2026): vehicles, aircraft and satellites on the radio, RV1 to RV6, all built.
- [Electronic warfare](electronic-warfare.md) (27 Nov 2026): jamming as radio noise for every aircraft and vehicle, EW1 to EW25. Slices 1 to 4 built, untested.
- [Every machine is radio noise](radio-machine-noise.md) (30 Nov 2026): the owner's four layers of machine noise. MN1, MN2, MN4 to MN8 built, untested.
- [The over-the-horizon radar](radio-over-the-horizon.md) (4 Dec 2026): two far sites that see 17 to 100 tiles off; OH1 to OH16. Slices 1 to 4 built.
- [World lines](world-lines.md) (22 Dec 2026): one kit for all that is laid across the world map; WL1 to WL21. Slices 1 and 2 built (Framework 0.853.0).
- [Power for far places](remote-power.md) (4 Dec 2026): power lines and power places, RP1 to RP12. All built (Framework 0.457.0), untested.
- [Radar and air defence](radar-and-air-defence.md) (28 Nov 2026): radar, our own SAM sites, countermeasures, RD1 to RD36 (RD35, RD36 built). Research.
- [Air defence zones and identification](air-zones-and-identification.md) (15 Dec 2026): zones and enemy bluffs built; codebooks designed.
- [Numbers stations](numbers-stations.md) (15 Dec 2026): factions' HF numbers broadcasts, logs, pads, your own station; NS1 to NS10. Design.
- [The analyser bench in the wider world](analyser-bench.md) (29 Nov 2026): the Crawler's lab part made, sold and used in colonies and vehicles. Design.
- [Life on the air](radio-life-on-the-air.md) (28 Nov 2026): colonists who talk and act on the radio by themselves, RN1 to RN43; slices 1 to 6 built.
- [Everyday radio and the radar on the net](radio-everyday-and-radar.md) (1 Dec 2026): RE1 to RE17, RR1 to RR12; built save RR4; RE1 to RE6 recorded.
- [Orbit bounce, SSTV, propaganda](radio-eme-sstv-propaganda.md) (1 Dec 2026): the owner's three of 1 Dec; all built (0.132.0 to 0.134.0).
- [Meteor scatter](radio-meteor-scatter.md) (13 Dec 2026): VHF off meteor trails, the world's showers; MS1 to MS3 built (0.455.0), MS4 and MS5 wait.
- [Code tidy, vehicles and Framework](code-tidy-2026-12-01.md) (1 Dec 2026): ten repeated rules and the owner's cards; first group built.
- [Sharing a relay mast](relay-mast-sharing.md) (6 Dec 2026): a second relay radio and a busy mast's costs. Built (Radio 0.250.0), bar Strengthen the mast.
- [Hidden buttons sweep](hidden-buttons-sweep-2026-12-06.md) (6 Dec 2026): every hidden button, greyed out or kept hidden on the owner's cards.
- [The UI kit, and a third code tidy](ui-kit-2026-12-06.md) (6 Dec 2026): the kit opened to modders, every screen on it.
- [Three frameworks to gather](frameworks-to-gather-2026-12-06.md) (6 Dec 2026): map kit, emitters, vehicle devices, radar realism; GAT1 to GAT14. Research.
- [Radar on the move](radar-on-the-move.md) (6 Dec 2026): radars carried by vehicles, and every contact clickable on the world map; RMV1 to RMV16. Research.
- [Radio jammers](radio-jammers.md) (6 Dec 2026): jammer buildings from barrage to a slice of a band, their console; JAM1 to JAM12. Research.
- [A satellite planner](satellite-planner.md) (6 Dec 2026): the planet turns under orbits; needs, cover, launch windows; SPL1 to SPL13. Research.
- [Radio from a home in orbit](radio-from-orbit.md) (6 Dec 2026): mail from orbit, live ionosphere, circling home; OH1-OH10. Built but OH7 and OH8.
- [Satellites and computers: the round](satellites-and-computers-2026-12-10.md) (10 Dec 2026): both rounds of cards, one build order. Research.
- [One launch kit](launch-kit.md) (12 Dec 2026): one look and drawer for every missile and rocket, learning from DMS's launches; LK1-LK10. Built.
- [Recon satellites](recon-satellites.md) (10 Dec 2026): pictures as files down a real link; RS1 to RS24. Built to the dazzler (Radio 0.416.0).
- [The satellite kit](satellite-kit.md) (10 Dec 2026): the orbit core in the Framework, open to modders; SK1 to SK14, all built; names promised.
- [Launch control](launch-control.md) (20 Dec 2026): one screen for every launcher; LC1 to LC86. Built: `lc-s1` to `lc-s7`, `lc-s9` to `lc-s11`.
- [One notice layer for all](notices.md) (13 Dec 2026): one way to tell the player, loudness per kind on Senders; NT1 to NT6. Built (Framework 0.646.0).
- [The computers kit, and heat for any machine](computers-kit.md) (10 Dec 2026): CK1 to CK39, MH1 to MH8. Built to shared work (Framework 0.659.0).
- [The computers kit's figures against the real world](computers-kit-sources.md) (12 Dec 2026): the figures against named sources. Research note.
- [The game running itself](game-runs.md) (6 Dec 2026): start-up checks, text fit, screen pictures and speed, overnight; GR1 to GR8. Design.
- [Radio on the go](radio-on-the-go.md) (1 Dec 2026): hand-held calls while working, and one route for every call (OG1 to OG11); building in 0.135.0.
- [Data over the radio](radio-data-links.md) (3 Dec 2026): speeds, satellites, microwave, joint research (DL1 to DL81). Built: slices 1 to 7, J1-J5.
- [The hydrogen line](radio-hydrogen-line.md) (3 Dec 2026): radio astronomy, HL1 to HL20. A telescope in orbit built (0.185.0), untested.
- [Huge radio telescopes](radio-huge-telescopes.md) (4 Dec 2026): a dish, a bowl, a valley off the map; HT1 to HT17. Built (0.193.0; ties 0.195.0), untested.
- [Radio mail](radio-mail.md) (4 Dec 2026): inbox, postmarks, mail that waits and crosses by HF. All 6 slices built (0.197.0), untested.
- [Mail and data from anywhere](remote-mail-and-data.md) (14 Dec 2026): networked desk, patient records, far devices; RMD1-29, X1-50. Slice 1 built (0.467.0).
- [A laptop, a pocket terminal and a phone](radio-pocket-computers.md) (4 Dec 2026): mail, text, cells, letters. Letters' faults built; devices design only.
- [A radio station for music and talk](radio-broadcast-station.md) (4 Dec 2026): hosts, tapes, fans, crews, towns; BR1 to BR49. Design only.
- [Care, friends and frenemies by mail](radio-care-mail.md) (5 Dec 2026): therapy, tapes, pen pals; CL1-CL44. Built whole (0.227.0), untested.
- [Dispatches](faction-dispatches.md) (5 Dec 2026): help from other factions, and dangers on its way; FD1 to FD24. All built, untested.
- [A living region](living-region.md) (4 Dec 2026): towns' radios, air, crossfire, traffic by land and sea. Slices 1, 2, 4, G, H, I1 built.
- [Coast station hand-off](coast-station-handoff.md) (13 Dec 2026): slice I2 of traffic at sea (LR51 to LR56, LR66); steps 1 to 4 built, LR66 next.
- [LR66 weather radar hand-off](lr66-weather-radar-handoff.md) (14 Dec 2026): step 5, a weather radar warning ships at sea; built (Radio 0.469.0).
- [A living economy](living-economy.md) (9 Dec 2026): booms and recessions from honest data, RimPacts set by ours, graphs, shares. Slice 1 built (10 Dec).
- [The living economy: five new directions](living-economy-next.md) (10 Dec 2026): five directions; frost loss and the whole almanac built.
- [World industry](world-industry.md) (17 Dec 2026): halls, mines and towns that act for themselves; IN1 to IN54. Slice 1 built; the rest waits.
- [World industry slice 2, "Goods matter"](world-industry-slice-2.md) (18 Dec 2026): prices, stock, loads and trips by goods, six pieces. Piece 1 built.
- [World industry slice 3, "Towns act"](world-industry-slice-3.md) (18 Dec 2026): the initiative kit and halls in towns. Built whole (Industry 0.2.0).
- [World industry slice 4, "Places"](world-industry-slice-4.md) (18 Dec 2026): mines, farms, mills, yards and smoke; pieces 1 to 3 of 9 built.
- [Our goods at the world's traders](trade-stock.md) (14 Dec 2026): who sells each good; tags, traders, our merchants. Slices 1 to 5 built.
- [Trade merchants hand-off](trade-merchants-handoff.md) (15 Dec 2026): slice 5 of trade stock, our three merchants; done 15 Dec 2026.
- [Client states, wars and diplomacy](client-states-wars-diplomacy.md) (12 Dec 2026): replacing RimPacts. Slices 1-4, 6 (to step 5) and 7's step 1 built.
- [Wars of ours hand-off](wars-of-ours-handoff.md) (14 Dec 2026): building slice 6 (WA1 to WA13) in six steps; steps 1-5 built, WA11 moved to diplomacy.
- [Diplomacy hand-off](diplomacy-handoff.md) (15 Dec 2026): slice 7's step 1 (WA11, trust, five treaties, the page). Built (Radio 0.480.0).
- [A home with a client state](settling-people-with-clients.md) (15 Dec 2026): refugees and your own people settle at its towns, NC1 to NC12, answered. Design.
- [Territories of ours](territories.md) (15 Dec 2026): faction land, TE1 to TE19. Built: part (a) 0.695.0, TE17 0.718.0, TE18 0.786.0, TE19 0.791.0.
- [Territories hand-off](territories-handoff.md) (15 Dec 2026): for the session that builds territories; where things are, gotchas. Part (a) built.
- [Factions that plan their attacks](faction-attacks.md) (15 Dec 2026): attacks with a reason and stages; FA1 to FA124. Slices 1 to 6 and 9 built.
- [How long a raid warning lasts](raid-warnings.md) (23 Dec 2026): a ladder of warnings for raids on foot, RH1 to RH18. Built (Radio 0.546.0).
- [Faction attacks hand-off](faction-attacks-handoff.md) (15 Dec 2026): for the session that starts slice 1, the knowledge kit; done.
- [Faction attacks, slice 2 hand-off](faction-attacks-slice-2-handoff.md) (15 Dec 2026): slice 2's first half, a raid's cause in its letter; done.
- [Faction attacks, slice 3 hand-off](faction-attacks-slice-3-handoff.md) (15 Dec 2026): the rest of slice 3, steps 2 to 5; built, as far as the cards allow.
- [Faction attacks, slice 4 hand-off](faction-attacks-slice-4-handoff.md) (19 Dec 2026): slice fa-s4, motor pools, the way in and means lost; built.
- [How things changed](history-views.md) (5 Dec 2026): trails, rewind, strips of time, what is new; HV1 to HV7. HV1, HV2, HV6 built, untested.
- [Location Matters: what we learn](location-matters-lessons.md) (6 Dec 2026): raid home towns, their losses, news of them; LM1-LM7, LM11 built, untested.
- [Radio menus made clear](radio-menus-clear.md) (5 Dec 2026): rare stations as quests, short menus, a calls window; MC1-MC16 built, untested.
- [Mail that answers back](radio-mail-answers.md) (7 Dec 2026): replies, results, Sent, new kinds, ties; MA1 to MA68. Slices 0 to 4 and left-out replies built.
- [Mail and data connections](mail-and-data-connections.md) (8 Dec 2026): ideas beside built mail and NPC radio. MD3, then MD17, chosen; nothing built.

## Art and sound

- [Art pipeline](art-pipeline.md) (17 Nov 2026): how a picture reaches a mod today, its routes and steps; the first art design as history. Living.
- [Image routes research](image-routes-research.md) (19 Oct to 8 Nov 2026): first routes, view-angle models, paid services compared. Research.
- [Docs and pictures audit](docs-pictures-audit.md) (28 Nov 2026): pictures, diagrams and icons the docs and game lack; night 18 queued. Proposals open.
- [Player docs refresh](docs-refresh.md) (5 Dec 2026): new hero and guide pictures, art ahead of features, shorter guides. Radio and vehicles split.
- [Dense Workshop pages](workshop-dense-pages.md) (8 Dec 2026): picture layouts and the page queue. Draft cards drawn; Companion tab chosen, not built.
- [Art backlog](art-backlog.md) (6 Nov 2026): every texture and preview the mods ship or still need. Living.
- [Art backups hand-off](art-backups-handoff.md) (21 Nov 2026): "safe copies" of training sets and style models. Built: kit 1.66.0, Companion 0.42.0.
- [Art automation and medical equipment](art-automation-and-medical-equipment.md) (4 Nov 2026): split on 17 Nov; links to both halves. Stub.
- [Background clean-up](background-cleanup.md) (12 Nov 2026): the background AI that clears white from our pictures. Built.
- [Vehicle paint masks](vehicle-paint-masks.md) (16 Nov 2026): paint by region, repaired by parts, the fleck checker; overlay fit idea. Built.
- [Drawn patterns](drawn-patterns.md) (19 Dec 2026): floors and other repeating surfaces drawn by script, coloured from AI, for every game. Design.
- [Paid image generation](paid-image-generation-rules.md) (8 Nov 2026): the rules for every picture bought from the OpenAI API. Living.
- [Sound generation](sound-generation.md) (10 Nov 2026): local sounds with Stable Audio 3, ffmpeg and the listening page. Built.
- [Sound catalogue](sound-catalogue.md) (10 Nov 2026): every sound we need, with IDs; 117 ship. Partly built.
- [Sound LoRA pilot](sound-lora-pilot.md) (20 Dec 2026): a private LoRA for our sound model, for two aircraft. Trained; waits for the owner's ears.

## The owner's game and tools

- [The owner's mod list](owner-mod-list.md): every mod the owner has on, with suggestions; written by `refresh-mod-list.py`. Living.
- [A new-mods review tool](mod-review-tool.md) (7 Dec 2026): one command and a Companion page for each new batch of mods. Design.
- [Design progress](design-progress.md) (18 Dec 2026): each record's slices, designed to seen in play. dp-s1 built (kit 1.283.0); dp-s2 to dp-s5 not yet.
- [Tests that accept themselves](accepting-tests.md) (23 Dec 2026): by proof, or seen often with no fault; TA1 to TA9. Design; waits for its go.
- [Design handoffs](design-handoffs.md) (19 Dec 2026): a Hand off prompt per slice, and which slices can run together. Design only; cards answered.
- [D'thorga Companion's own speed](companion-speed.md) (22 Dec 2026): SP1-SP26. Built up to SP19 but for start-up and later; ready runs planned.
- [RimWorld modding reference](rimworld-modding-reference.md) (18 Oct 2026): versions, About.xml, load folders, Ludeon's EULA. Reference.
- [Mod installs](mod-installs.md) (18 Nov 2026): updates, going back, backups, builds and textures; Companion's Mods page.
- [The AGENTS.md split](agents-split-2026-11-21.md) (21 Nov 2026): where each of the 99 rules went; the root 56 to 14 KB. Built.
- [Smoke run on a lean profile](smoke-run-design.md) (18 Nov 2026): our mods alone on the quick-test map, spawned and ticked before an install. Design.
- [Finding: patch XML kept in memory](patch-xml-kept-alive-2026-11-21.md) (21 Nov 2026): 453 MB held via VEF's settings code. Found; nothing changed.
- [Performance savings](performance-savings.md) (18 Dec 2026): four rounds and the game's lock. Rounds one to three built, some in part; round four listed.
- [Dev-mode timing and Phobos Scope](timing-and-phobos-scope.md) (20 Dec 2026): Scope's recorder chosen, after ms-s6. Design.
- [Desktop front end for the Phobos tools](tools-desktop-research.md) (9 Nov 2026): the research behind D'thorga Companion. Research.
- [Third-party libraries](third-party-libraries-2026-12-06.md) (6 Dec 2026): NTIA P.528, FT8 and SSTV shapes, SSIM, chemistry, Companion. Chosen, not built.

## Archive

- [The archive](archive/README.md) (23 Nov 2026): records moved unchanged, by system; old paths in changelogs still name them.
- [Vehicle drivetrain and engine speed](archive/vehicle-drivetrain-design.md) (8 Nov 2026): rpm and gears worked back from Vehicle Framework's speed. Archived.
- [Gas turbines](archive/vehicle-turbine-design.md) (8 Nov 2026): turboshaft helicopters, the Harrier's engine and the tank turbine. Archived.
- [Steam boilers](archive/vehicle-steam-design.md) (8 Nov 2026): raising steam, safety valves and the fusible plug for Trains of the Rim. Archived.
- [Electric vehicles](archive/vehicle-electric-design.md) (8 Nov 2026): traction batteries, the electric drive and charging. Archived.
- [Engine loads](archive/vehicle-engine-loads.md) (18 Nov 2026): a top-down review, and one ledger of what the engine drives. Archived.
- [Power and lift](archive/vehicle-power-and-lift-design.md) (8 Nov 2026): many engines, rotor drives, thrust pods and diesel-electric. Archived.
- [Avionics for every aircraft](archive/vehicle-avionics.md) (13 Nov 2026): instruments, navigation, sensors and the avionics fit. Archived.
- [Sling loads](archive/vehicle-sling-design.md) (11 Nov 2026): a helicopter carries a vehicle under it. Archived.
- [Our own flight over the map](archive/vehicle-flight-over-the-map.md) (18 Nov 2026): hover, circling, rolling take-off, cruising height. Archived.
- [UH-60M Black Hawk](archive/uh60-blackhawk.md) (22 Nov 2026): z3nt3's Black Hawk in the fold; a judgement of the mod. Archived.
- [C-17 Globemaster III](archive/c17-globemaster.md) (23 Nov 2026): z3nt3's C-17 in the fold; four engines by wing; its hold's weight. Archived.
- [Close Air Support's A-10 and Su-25](archive/close-air-support-jets.md) (21 Nov 2026): both jets in the fold, our own dodge. Archived.
- [EA-6B Prowler](archive/ea6b-prowler.md) (22 Nov 2026): the jamming jet in the fold, ICAP upgrades; ECM ideas, steps 2 to 4. Archived.
- [A pawn-like health model for vehicles](archive/vehicle-health-design.md) (8 Nov 2026): conditions on Vehicle Framework's parts, slices 0 to 3. Archived.
- [Knocked out, not destroyed](archive/vehicle-knocked-out-systems.md) (16 Nov 2026): weapons, tracks, working gear and crew lost before a wreck. Archived.
- [Armour for our armed vehicles](archive/vehicle-armour.md) (18 Nov 2026): classes by the threat stopped; Combat Extended first. Archived.
- [Spall inside our vehicles](archive/vehicle-spall.md) (21 Nov 2026): debris from a beaten plate, and spall liners; Combat Extended only. Archived.
- [Glass on our vehicles](archive/vehicle-glass.md) (22 Nov 2026): glass as a tracked part, and what follows when it breaks; VG1 to VG14. Archived.
- [Fire on vehicles](archive/vehicle-fire.md) (22 Nov 2026): what burns a vehicle today, a fault in our fire checks; FR1 to FR14. Archived.
- [Fires on vehicles that never go out](archive/vehicle-framework-fires.md) (10 Nov 2026): Vehicle Framework's stuck fires and the fix. Archived.
- [Vehicle tuning and upgrades](archive/vehicle-tuning-and-upgrades.md) (9 Nov 2026): fittings, engine tunes and part grades for any vehicle. Archived.
- [Aircraft service-life upgrades](archive/aircraft-service-life-upgrades.md) (21 Nov 2026): engines, avionics kits, early fits. Archived.
- [Vehicle accessories](archive/vehicle-accessories.md) (13 Nov 2026): a parked vehicle as the heart of a camp, Y1 to Y23, berths. Archived.
- [Hotboxing](archive/vehicle-hotboxing.md) (12 Nov 2026): smoking in a vehicle's cab. Archived.
- [Walk-in cabins](archive/vehicle-cabins.md) (22 Nov 2026): a vehicle's cabin as a small pocket map; the Osprey first. Archived.
- [The hitch and the generic trailer](archive/vehicle-hitch-design.md) (11 Nov 2026): our own hitch, a trailer any vehicle tows, RimThunder's way. Archived.
- [Vehicle stations](archive/vehicle-stations.md) (8 to 9 Nov 2026): the parts bench, tuning rig, motor pool tab, depot bays and the garage. Archived.
- [Service yard](archive/vehicle-service-yard.md) (20 Nov 2026): servicing, dyno, fuel and parking in one capped zone; building upgrades. Archived.
- [Bay trips](archive/vehicle-bay-trips.md) (20 Nov 2026): vehicles driven, towed or pushed to a dyno bay for repair by themselves. Archived.
- [Depots and forward fuel points](archive/vehicle-depots.md) (20 Nov 2026): fuel left on the world map for later trips; DP1 to DP10. Archived.
- [Radiation control line](archive/radiation-control-line.md) (10 Nov 2026): where colonists suit up for Rimatomics' radiation. Archived.
- [D'thorga Framework: research and decisions](archive/phobos-framework.md) (4 Nov 2026): room gases, supplied oxygen and the health layer. Archived.
- [Standby power](archive/standby-power.md) (22 Nov 2026): idle buildings draw 10%, empty rooms go dark; in place of LightsOut and Turn It On and Off. Archived.
- [Topping up machines](archive/top-up-design.md) (18 Nov 2026): haulers refill machines that hold a material, named in data. Archived.
- [Parts bills](archive/parts-bills.md) (11 Nov 2026): what a built thing is made of, by role, filled by installed mods' parts or ours. Archived.
- [Pipes and conduits beneath our things](archive/network-underlays.md) (13 Nov 2026): hidden pipes under our buildings and parked vehicles. Archived.
- [The D'thorga research tree](archive/research-tree.md) (10 Nov 2026): the research tab, its projects and the grant for older colonies. Archived.
- [Our Architect tab and its sub-tabs](archive/architect-tabs.md) (21 Nov 2026): one D'thorga tab with sub-tabs. Archived.
- [Pick-up and put-down loops](archive/pick-up-loops.md) (21 Nov 2026): the loop watch names a colonist caught in one. Archived.
- [Drones called home, wrecks taken home](archive/drone-recall-design.md) (23 Nov 2026): recall by the walk home; wrecks back to a platform. Archived.
- [A shared logging framework](archive/logging-framework-design.md) (8 Nov 2026): the 10,000-message cap, phobos-log and verbose logging. Archived.
- [Colony mood file](archive/mood-snapshot.md) (10 Nov 2026): every colonist's thoughts written at each save for the mood report. Archived.
- [Settings pages](archive/settings-pages.md) (20 Nov 2026): every settings window as pages with search, changed only and reset; the settings audit. Archived.
- [Burns and smoke](archive/burns-and-smoke.md) (4 Nov 2026): burns, burn shock, airway burns, carbon monoxide and fire heat. Archived.
- [Caustic gas](archive/caustic-gas.md) (5 Nov 2026): the game's tox gas on eyes, lungs and skin, slow by default. Archived.
- [Emergency dosing](archive/emergency-dosing.md) (5 Nov 2026): doctors giving painkillers and sedatives by themselves, by effect. Archived.
- [Triage](archive/triage.md) (6 Nov 2026): queueing life-saving surgery, classing conditions by effect. Archived.
- [Medical equipment](archive/medical-equipment.md) (5 Nov 2026): bedside oxygen and the burn unit bed. Archived.
- [Medical equipment, second set](archive/medical-equipment-2.md) (7 Nov 2026): the ventilator, steriliser and six more. Archived.
- [A radiation model of our own](archive/radiation-model.md) (22 Nov 2026): dose, radiation sickness, care, late effects; RM1 to RM16. Archived.
- [VFE Factory additions](archive/vfe-factory-additions.md) (28 Oct 2026): factory bills, the output guard, piped water, endless mince. Archived.
- [VFE Factory conveyors and hoppers](archive/vfe-factory-conveyors.md) (28 Oct 2026): what belts pull from and push to; switches, stuck belts. Archived.
- [Vehicle patches](archive/vehicle-patches.md) (2 Nov 2026): the Harrier's costs, rearming and disassembly; bombs, castings, Spaceship Turret Hull. Archived.
- [Aircraft munitions](archive/aircraft-munitions.md) (23 Nov 2026): the aircraft's bombs, missiles and pod at real weight, priced like the Mk. 82. Archived.
- [Missile patches](archive/missile-patches.md) (7 Nov 2026): IRBM's strategic warhead hang and our strike model. Archived.
- [RimPacts patches](archive/rimpacts-patches.md) (2 Nov 2026): the Harrier's load fix, sorties over battles, struck towns' assaults, empty vehicles. Archived.
- [Visit Settlements patches](archive/visit-settlements-patches.md) (8 Nov 2026): a battle map closed under the player, food drops every tick. Archived.
- [Mech rechargers that draw real power](archive/mech-recharging-real-power.md) (20 Nov 2026): rechargers draw by the mech's size; off by default. Archived.
- [Code audit: saves and cost per tick](code-audit-2026-11-11.md) (11 Nov 2026): one save fault, fixed in Framework 0.96.1. Archived.
- [Crash record: stack overflow](crash-2026-11-09-stack-overflow.md) (9 Nov 2026): Prison Labor's loop, fixed by its author. Archived.
- [RimWorld 1.7 readiness](rimworld-1.7-readiness.md) (24 Oct 2026): the mod list before the move to 1.7. Archived.

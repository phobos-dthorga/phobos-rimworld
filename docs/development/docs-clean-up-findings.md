# Lines that looked wrong in the documentation clean-up of 23 Dec 2026

**Status (23 Dec 2026):** a work list; no line here has been checked against the code or changed. 107 rows.

While the pages were tightened ([the clean-up](docs-clean-up.md)), these places were noticed where a page disagrees with itself or
with another page, or says something a reader could not follow. Each was left exactly as written.

## Read this first

- **Check the code or the Defs before changing a line**: the page may be right and its neighbour wrong.
- **Take a row out when it is dealt with**, in the commit that fixes it or finds it was right after all.
- **Pages named without a folder are chapters of `docs/player-guide/`.** Section names are as they stood before the clean-up; a
  few moved inside their page.

## Player guide (65)

| Page | Where | What looks wrong |
| --- | --- | --- |
| `bulk-tanker.md` | What it carries | The row says prometheum needs the pressure vessel; the whole-items table gives "FSX or prometheum" counts for the three liquid tanks only |
| `bulk-tanker.md` | How to use it; What it carries | The pressure vessel needs Vanilla Gravship Expanded, so prometheum (Combat Extended) would need both mods; the page does not say so |
| `bulk-tanker.md` | What it carries | The Rimefeller paragraph says park "with its engine off"; step 4 says Set up needs someone aboard and the engine running |
| `bulk-tanker.md` | Reverse-osmosis kit | "about 62 A beside the electric pump": unclear what the 62 A is measured against |
| `trailers.md` | Upgrades; Power for the pump | The reverse-osmosis kit can draw from "the lead of the vehicle towing it", but a bowser must be unhitched to set up, and the power section gives the towing vehicle's battery to the shower trailer only |
| `generator-set.md` | The jammer mast | The Radios row says "400 W of noise"; the section says jamming takes 800 W of output |
| `field-kitchen.md` | Read this first | No "Tested in game" line, unlike its sister pages |
| `radio-mail.md` | The world writes to you | "Said yes and nobody came: -3" does not say goodwill or mood |
| `radio-mail.md` | The world writes to you; Promises | A town short of something is answered two ways with different rewards (Hand over: 7 goodwill and a fifth over worth; Send: +3 goodwill); the page does not say how they relate |
| `radio-mail.md` | Answer a letter | "Another home needs a doctor": +3 has "for 5 days"; -3 and +1 have no length |
| `radio-mail.md` | Answer a letter; The world writes to you | "pen friend" in one, "pen pal" in the other |
| `radio-mail.md` | Towns write to you | Hiring vehicles: "the contracts setting at 0%" does not name the setting |
| `radio-mail.md` | Between your own homes | **Researchers read copied schematics at work** is placed "in the settings (Data links)"; **How fast a data link runs** is placed "mod settings, Radar page, Data links" |
| `radio-mail.md` | Which way does mail go | The satellite row lacks the gotcha's exception: satellites do not reach a home in orbit |
| `client-states.md` | Loyalty | The Protection row says "Clients do not call yet"; "Calls for help" describes clients calling |
| `client-states.md` | Loyalty; What you can ask | "Below 20 a client gives nothing" against "nothing at 20 or below": they differ at exactly 20 |
| `client-states.md`, `radio-people.md` | How a war ends; Calling other factions | client-states says peace at the radio desk "comes in a later version"; radio-people lists **Ask for peace**, up to 2,000 silver, today |
| `client-states.md` | Calls for help | "at most once a month": the game has no month; the page counts in quadrums elsewhere |
| `client-states.md` | Taken in battle | "Without a client ... a beaten town is razed" beside "Hold it for your side, even with no client" in a world war |
| `client-states.md` | Moving off RimPacts | "the immigration bureau" here, "Immigration office" under Works in its towns |
| `client-states.md` | Treaties and trust | "Your trust in them" has figures, but nothing says what it changes |
| `submarines.md` | Opening; Read this first | The first gotcha says the Fathom is set aside and not on the build menu; the next two say to research and build it. The opening never names D'thorga Submarines or the strategic submarine, though half the page is hers |
| `submarines.md` | Her tubes | "the measuring hull" is named once and never explained |
| `harbour.md` | The harbour board | "The sea does not slow or harm boats yet" against Passage by sea (the skipper waits out a sea above 2.5 m), Sea forecasts (a coaster caught out loses a quarter of her cargo) and Ships that call (a boat turns back) |
| `aircraft-and-sling-loads.md` | Hulls, packed buildings, stacks and cargo nets | "Do not release a hull in flight: it breaks up" against the last bullet: these loads, let go in flight, fall as a depot a caravan can collect from |
| `journeys.md`, `aircraft-and-sling-loads.md` | Depots step 3; Refuelling on the way | **Refuel from cargo on the way** in one, **Refuel *aircraft* from cargo** in the other |
| `journeys.md`, `vehicles-on-the-road.md` | Settings | Three settings are placed under "Camps" (**Heavy vehicles bog on soft ground**, **Choose how to meet an ambush**, **Trailers on wrecked gear crawl**): possibly the wrong settings page |
| `computers.md` | Jobs and research help (persona core) | "Making it rarer ... and the research itself" does not say which research: the **Persona restraints** project, or a colonist at the core |
| `computers.md` | The same | "**Calling mechanoids** through the radio, or **escaping** through it: the core is then dead" does not say whether the core also dies after calling mechanoids |
| `patches-aircraft.md` | Gotchas; Hovering onto its pad; Sorties | The gotcha says a Harrier "takes off only from a beacon runway"; hovering has it hover onto a pad, and Sorties offers "land" on an open map |
| `patches-aircraft.md` | Sorties | The line "Read from the code, not seen in play" was taken out under the no-"untested" rule: say if it should come back |
| `power-lines.md` | Which wire | The ELF aerial wire has "a second cable on the same poles"; the next bullet says "Only one wire fits between two tiles" |
| `radio.md` | Gotchas; Channels, and the station's tabs | The message is **Radio: net busy** in one, **net busy** in the other |
| `radio-hf.md`, `radar.md` | The coast station; Coasters at sea | "Ships' distress calls come later" against a coaster's Pan-Pan and Mayday heard on the marine channel |
| `radar.md` | Silos | Both silos "throw their missile out cold, so nobody nearby is burnt", yet **Launch backblasts hurt people** applies "as to every launch" |
| `radar.md` | Silos | Two buttons named **Keep loaded** and **Keep it loaded**, the second said to switch the first off: possibly a slip in one name |
| `radar.md` | Settings lines | One section places its settings under "Radar, under The sky over the region"; two others say "Radio, under The sky over the region" |
| `radar.md` | Looking back | A subsection of "Coasters at sea", but about the radar scope's history |
| `radar.md` | Jammers you build | "a friendly or neutral town whose radios you drown ... is warned of after 6 hours" does not say who is warned |
| `radio-convoys.md` | Calling a loop vehicle for a load | "with 4 or more loose stacks it gathers round them" reads as a broken sentence |
| `weather.md` | The station's page | "The frost calendar (from D'thorga Framework 0.591.0)" carries a version a reader does not need |
| `vehicle-systems.md` | Gotcha 3; When the charging fails; Headlights and work lamps | The gotcha says a parked vehicle switches lights, radios and comforts off before the battery is too low to start; later sections say "With the engine stopped nothing is switched off" and lights left on all night can flatten it |
| `vehicle-systems.md` | What wears out and what fixes it | The table names "the **cold fuel** setting"; elsewhere it is **Fuel thickens in deep cold** |
| `vehicle-systems.md` | The three tabs | Says three tabs of ours, but the page also describes **Schematic**, **Logbook** and Fittings tabs |
| `vehicle-systems.md`, `vehicle-workshop.md`, `vehicle-damage-and-repairs.md` | Chapter table; openings; links | Link texts say "vehicles on the road" and "aircraft and sling loads" for things now on `fleet-and-yard.md` and `air-drops-and-rescue.md` |
| `vehicle-workshop.md` | How the work is done | "What haulers bring is laid out beside the vehicle, not loaded into it" against "An upgrade starts once all its materials are in the vehicle" |
| `vehicle-workshop.md` | Living aboard; Families | The **Work lamps** row links "In the dark" to `vehicles-on-the-road.md#ground-and-grip`; Families sends the reader to `vehicle-systems.md#headlights-and-work-lamps` |
| `vehicle-workshop.md` | Fittings; Working with nobody aboard | The **Optionally piloted kit** links to `#an-aircrafts-round` in one place and `#convoys-and-loops` in the other |
| `vehicle-damage-and-repairs.md`, `vehicle-workshop.md` | Armour; Families | "All five service trucks" against four of our own trucks named |
| `getting-started.md` | Removing a mod | The table has no row for **D'thorga Farming** or **D'thorga Submarines**, though "What each mod needs" lists both |
| `getting-started.md` | Research | The **D'thorga: Submarines** tab is "set aside for now", while the needs table lists D'thorga Submarines as a mod |
| `getting-started.md` | Removing a mod, D'thorga Framework | "whatever is left in them goes with the mod" does not say which of the listed things it covers; the tightened page reads it as steps 1 to 5 |
| `camping.md` | Camping | The flatbed's mount is **tent mount** in the tents table and **roof mount** in two bullets |
| `camping.md` | Settings | The settings page is "Cabs, camps and caravans" in two places and "Vehicle Systems settings, Camps" in two others |
| `camping.md` | Camping | "every land vehicle has" a side rail and a roof mount, yet military vehicles have neither |
| `camping.md` | Crew water tank; Food and water | A shower is **65 litres** at camp and **20** on the road with the shower trailer; the page does not say why |
| `help-from-other-factions.md` | A supply drop from an ally | The link reads "aircraft and sling loads" but points to `air-drops-and-rescue.md` |
| `help-from-other-factions.md` | Meeting a raid on the road | **Enemies plan their raids** is called the default, but has no row in the page's settings table |
| `farming.md` | Read this first | "Build it away from bedrooms, or with a wall between" sits under the pulp vat's plumbing, but reads as the wood chipper's noise advice |
| `chemistry.md` | The heated asphalt tank; pipe | One D'thorga Framework setting is named **Heaters in heated tanks** in one place and **Heaters in heated tanks and pipes** in the other |
| `chemistry.md` | Rocket propellants | A launch is "40 kg of rocket kerosene and 100 kg of liquid oxygen" in one place and "40 flasks ... and 100" in another; the page never says a flask is 1 kg |
| `chemistry.md` | The crude column | The table's 28 kg of kerosene and 139 blocks of asphalt a day do not say which firing they are for |
| `chemistry.md` | The liquid pipe | The **heavy cut pipe** is the only liquid pipe with no machine named as its source |
| `factory.md` | New bills | "Glitterworld medicine needs five input hoppers", but its bill lists four ingredients and the next sentence speaks of "the fourth ingredient" |
| `factory.md` | Piped water and food poisoning | "Both options are under ... D'thorga Factory Additions", but the page names only one option |

## Modder pages (23)

| Page | Where | What looks wrong |
| --- | --- | --- |
| `docs/modding/radio-framework.md` | Defs to extend, "An antenna that looks up" | Hearing by height is on "unless the player's data speed is *One speed*", then "the rule is always on" |
| `docs/modding/radio-framework.md` | "How a town's researcher writes" | "With it come `first`, `favour`, `stood` and `ours`" does not say whether these are rule-pack parts or facts a line may ask |
| `docs/modding/radio-framework.md` | Rebuilding | Tells the reader to run `scripts/deploy.py`; fine for a modder, but the rules say the owner builds in D'thorga Companion |
| `docs/modding/radio-framework.md` | Far future's upgrades | `subpersonaOperator` and `laserHead` have no line on what they do |
| `docs/modding/world-lines.md` | gotchas | "needs a `mendCost`, for the same reason", but the bullet before gives a different reason |
| `docs/vehicle-features-modding.md` | "What D'thorga Framework adds by itself" against "Rounds between places" | The table gives `CompProperties_PhobosRound` to any flying vehicle not `onlyInDrops`; the section adds "when the aircraft has a loadout" |
| `docs/vehicle-features-modding.md` | Depot bay, Dyno bay, Service yard fuel pump | `PhobosVehicles_DepotBay` and `PhobosVehicles_FuelPump` ship in D'thorga Framework's folder, while the page warns `PhobosVehicles_...` names belong to D'thorga Vehicles |
| `docs/vehicle-features-modding.md` | `onlyWithStockSetting` | One field name answers to two different player settings (airdrops; stock helicopters over the map) |
| `docs/modding/medical.md` | Medical equipment | "A bedside machine's pass ... up to two" against `maxPatients` default 1 elsewhere; both are called bedside machines |
| `docs/modding/medical.md` | Carbon monoxide half-life | 5.3 hours in one table, 5.33 in another, both "about 320 minutes" |
| `docs/modding/medical.md` | Burns and smoke, worked case | "heads for stage 1 untreated", where every other mention names the stages |
| `docs/modding/medical.md` | A sound while an operation is under way | The example is said to come from `Buildings_Nebuliser.xml`, but is described as the anaesthesia machine's |
| `docs/modding/medical.md` | Safety showers | `eyewashLitres` 22.7 against "about 1.5 litres a minute for 15 minutes" (22.5) |
| `docs/modding/mail-and-data.md` | When something goes wrong against Tapes | A worker that throws "rests until a save is loaded again"; a tapes giver that throws is "not asked again" |
| `docs/framework-modding.md` | Radiation bursts, `falloutPattern` row | No default in brackets, unlike every other row |
| `docs/framework-modding.md` | Standby power | "no shipped Def uses the extension yet" may have aged |
| `docs/framework-modding.md` | Shared helpers, `Environment/HeldTemperature` | "the mod that holds the Harmony reference" names no mod, though the core now carries Harmony |
| `docs/vehicle-systems-modding.md` | Schematic pages | "Our one page, `PhobosVehicleSchematic_PistonLand`" is followed by land and boat piston pages and turboshaft and turbofan pages |
| `docs/vehicle-systems-modding.md` | Loadout fields, `fittedOnOlderSaves` | An added entry reaches a vehicle "once, whether it fitted or found no room", yet "a vehicle with no bay for it gets it once a bay is added" |
| `docs/vehicle-systems-modding.md` | Aircraft loadout's name | `PhobosVehicleLoadoutAircraft` under Avionics, `PhobosVehicleLoadout_Aircraft` in the Grit table |
| `docs/vehicle-systems-modding.md` | Loadout fields, `noHitch` | "A trailer gets none anyway. The shipped trailer loadout sets it." |
| `docs/vehicle-systems-modding.md` | Shaft loads table, `inputs` row | Its link text is "Inputs" but its target is `#a-system-of-your-own` |
| `docs/vehicle-systems-modding.md` | Dev action names | Short names in "Dev actions", long names elsewhere; "give a part condition" and "fit now" are not in the Dev actions list |

## Mod READMEs (7)

| Page | Where | What looks wrong |
| --- | --- | --- |
| `mods/PhobosVehicles/README.md` | gotchas, removal | The scrap list leaves out the Fossor excavator, the Billy field kitchen and the C-27J Spartan, which the page says the mod adds |
| `mods/PhobosVehicles/README.md` | Other mods' vehicles | The helicopter mod is named two ways ("Chinook & Caracal" and "Chinook, Caracal & Griffon") |
| `mods/PhobosVehicles/README.md` | Other mods' vehicles | The Apache and Alligator row says "Climate control", but the climate control row does not list them |
| `mods/PhobosVehicles/README.md` | Other mods' vehicles | The BMP-1 family is in the row of vehicles given real figures, and the same row says its figures wait for anyone with a copy; the M1A2s and the Humvee each appear in two rows |
| `mods/PhobosPatches/README.md` | gotchas | The half-built frames to finish or cancel leave out the Griffon, C-295, A-10 and Su-25, which "What it adds" lists |
| `mods/PhobosPatches/README.md` | opening against "What it adds" | The opening names no Griffon or C-295; "What it adds" has both. The guide's `patches.md` lists Dubs Rimatomics' nuke and RimMarket's convoy help; the README has neither |
| `mods/PhobosChemistry/README.md` | What it adds | The upgrade table has six upgrades; the gotchas name two more (the kiln's oil burner, the crude column's taller column) |

## D'thorga Companion's pages (12)

These are in the phobos-companion repository, listed here so the whole list is in one place.

| Page | Where | What looks wrong |
| --- | --- | --- |
| Companion `docs/plugins.md` | "What it asks for, and what that does" | The table has rows for `changes` and `money` but none for `ai`, which two other pages name |
| Companion `docs/plugins.md` | Slice 2, agent's choices | "five minutes a run" reads as every run, while a job runs for its plan's `minutes`, up to 1440 |
| Companion plugin pages | The button's name | **Look at a plugin file** in one page, **Look at a plugin file…** in two |
| Companion `docs/publishing-plugins.md` and `docs/plugins.md` | Signing and publishing | Two ways to sign and publish, with different folders and signer, neither naming the other |
| Companion `docs/plugins.md` and `publishing-plugins.md` | The plugin key | One page said the key "is still to be made"; the other says only signing is missing |
| Companion `docs/plugin-abilities.md` | Slice 7 | An Atlas layer "stays until the Companion closes" in one place; "a press reads it, another takes it away" in another |
| Companion `docs/plugin-abilities.md` | Title | "four more abilities", while the page now holds a fifth |
| Companion `docs/architecture.md` | Top of page | Its `path:line` pointers are "as of 0.69.2", but it describes work up to 0.214.0; the line numbers and counts (129 commands, 41 host modules, 38 page folders, 34 specs, 60 test files) are likely stale |
| Companion `docs/architecture.md` | Folder map | "`companion-core`'s 13 modules", yet the page names well over 13; "41 host modules ... one Rust test file per host module" against "40 host test files" |
| Companion `docs/architecture.md` | Where state lives | `plugins/installed.json` has two rows with different writers and guards |
| Companion `docs/architecture.md` | "Changes and the code viewer" | Its table also holds Updates, System activity and Setup |
| Companion `docs/architecture.md` | Explorer | Names the kit's tool (`rimworld-perf look-serve`), while the gotchas say a page never names a game's tool |
